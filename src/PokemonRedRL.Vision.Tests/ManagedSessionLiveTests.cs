using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PokemonRedRL.ControlPanel.Models;
using PokemonRedRL.ControlPanel.Services;
using PokemonRedRL.Vision;
using Xunit;
using Xunit.Abstractions;

namespace PokemonRedRL.Vision.Tests;

/// <summary>
/// Drives the real windowless host with temporary copies of the local ROM, save and State.
/// Runs only when S23_HOST_DIR names a Build-ManagedHost.ps1 bundle; otherwise returns at once.
/// </summary>
public sealed class ManagedSessionLiveTests(ITestOutputHelper output) : IDisposable
{
    private readonly string? _hostDirectory = Environment.GetEnvironmentVariable("S23_HOST_DIR");
    private readonly string _work = Path.Combine(Path.GetTempPath(), "s23-live-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task TwoSlotsLoadExactInputsWithoutWindowsAndProtectOriginals()
    {
        if (_hostDirectory is null) return;
        var profile = Profile(slots: 2);
        var sources = Directory.GetFiles(RepositoryFile("src", "data", "roms"));
        var before = sources.Concat([profile.RomPath, profile.StatePath!, profile.BatterySavePath!])
            .ToDictionary(path => path, Hash);
        using var windows = new WindowSampler();

        var results = await ManagedSessionLauncher.StartAsync(profile, null, CancellationToken.None);
        var pids = new List<int>();
        try
        {
            foreach (var log in Directory.GetFiles(profile.RuntimeRoot, "diagnostics.log", SearchOption.AllDirectories))
                output.WriteLine(File.ReadAllText(log));
            Assert.All(results, result => Assert.Null(result.Error));
            Assert.Equal(2, results.Count);
            var sessions = results.Select(result => result.Session!).ToList();
            pids.AddRange(sessions.Select(session => session.ProcessId));
            windows.Watch(pids);
            Assert.Equal(2, pids.Distinct().Count());
            Assert.NotEqual(sessions[0].SlotDirectory, sessions[1].SlotDirectory);

            foreach (var session in sessions)
            {
                using var frames = new ManagedFrameProvider(session.FramePipeName);
                var first = frames.Capture();
                Assert.True(first.Success, first.Error);
                Assert.Equal((160, 144), (first.Frame!.Width, first.Frame.Height));
                Assert.True(Colors(first.Frame) >= 2, "The frame is blank.");

                using var client = new TcpClient();
                await client.ConnectAsync(IPAddress.Loopback, session.Port);
                var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.ASCII);
                await stream.WriteAsync("get_state\n"u8.ToArray());
                var state = await reader.ReadLineAsync();
                output.WriteLine($"slot {session.Index} state {state}");
                // The selected State places the player here; a fresh boot would not.
                using (var json = JsonDocument.Parse(state!))
                    Assert.Equal((3, 6), (json.RootElement.GetProperty("x").GetInt32(),
                        json.RootElement.GetProperty("y").GetInt32()));

                // Start opens the in-game menu, so accepted input must change the picture.
                foreach (var button in new[] { "ButtonStart", "ButtonDown" })
                {
                    await stream.WriteAsync(Encoding.ASCII.GetBytes(button + "\n"));
                    Assert.Equal("OK", await reader.ReadLineAsync());
                    await Task.Delay(700);
                }
                var later = frames.Capture();
                Assert.True(later.Success, later.Error);
                Assert.False(later.Frame!.Rgb.Span.SequenceEqual(first.Frame.Rgb.Span), "Input did not change the frame.");
                SaveBitmap(later.Frame, $"slot-{session.Index}.bmp");

                var diagnostics = Path.Combine(session.SlotDirectory, "diagnostics.log");
                Assert.Contains("ready pid=", File.ReadAllText(diagnostics));
                Assert.ThrowsAny<IOException>(() =>
                    File.WriteAllText(Path.Combine(session.SlotDirectory, ManagedSessionInputs.Bridge), "x"));
            }
        }
        finally
        {
            foreach (var result in results)
                if (result.Session is not null) await result.Session.DisposeAsync();
        }

        Assert.All(pids, pid => Assert.False(IsRunning(pid)));
        foreach (var result in results)
            Assert.Empty(ManagedProcessGuard.ListenerOwners(result.Port)!);
        Assert.All(before, pair => Assert.Equal(pair.Value, Hash(pair.Key)));
        output.WriteLine($"window samples={windows.Samples} owned windows={windows.Found}");
        Assert.True(windows.Samples > 50);
        Assert.Equal(0, windows.Found);
    }

    [Fact]
    public async Task SelectedBatterySaveIsWhatTheGameContinuesFrom()
    {
        if (_hostDirectory is null) return;
        var profile = Profile(slots: 1);
        profile.StatePath = null;
        // pokemon_red.sav holds no game; this one is a valid Gen 1 save.
        File.Copy(RepositoryFile("src", "data", "roms", "Pokemon Red.sav"), profile.BatterySavePath!, overwrite: true);
        // Gen 1 SRAM bank 1 stores the saved map position at these offsets.
        var save = File.ReadAllBytes(profile.BatterySavePath!);
        var expected = (X: (int)save[0x260E], Y: (int)save[0x260D]);
        Assert.NotEqual((0, 0), expected);

        var result = Assert.Single(await ManagedSessionLauncher.StartAsync(profile, null, CancellationToken.None));
        Assert.Null(result.Error);
        await using var session = result.Session!;
        using var client = new TcpClient();
        await client.ConnectAsync(IPAddress.Loopback, session.Port);
        var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII);

        // Title screen, CONTINUE, confirmation: only a loaded save reaches the stored position this way.
        var position = (X: 0, Y: 0);
        for (var press = 0; press < 80 && position != expected; press++)
        {
            await stream.WriteAsync(Encoding.ASCII.GetBytes(press % 2 == 0 ? "ButtonStart\n" : "ButtonA\n"));
            Assert.Equal("OK", await reader.ReadLineAsync());
            await Task.Delay(500);
            await stream.WriteAsync("get_state\n"u8.ToArray());
            using var json = JsonDocument.Parse((await reader.ReadLineAsync())!);
            position = (json.RootElement.GetProperty("x").GetInt32(), json.RootElement.GetProperty("y").GetInt32());
        }

        output.WriteLine($"saved={expected} reached={position}");
        Assert.Equal(expected, position);
    }

    [Fact]
    public void FrameSequenceThatStopsAdvancingIsStale()
    {
        var freshness = new FrameFreshness(TimeSpan.FromSeconds(1));

        Assert.False(freshness.IsStale(0, TimeSpan.Zero));
        Assert.False(freshness.IsStale(0, TimeSpan.FromMilliseconds(900)));
        Assert.True(freshness.IsStale(0, TimeSpan.FromMilliseconds(1100)));
        Assert.False(freshness.IsStale(1, TimeSpan.FromMilliseconds(1200)));
    }

    [Fact]
    public async Task NonAsciiRunDirectoryLoadsBridgeModules()
    {
        if (_hostDirectory is null) return;
        var profile = Profile(slots: 1, runs: "Пользователь ü 试");

        var result = Assert.Single(await ManagedSessionLauncher.StartAsync(profile, null, CancellationToken.None));

        Assert.Null(result.Error);
        await result.Session!.DisposeAsync();
    }

    [Theory]
    [InlineData("truncated", "missing_end_chunk|truncated_chunk")]
    [InlineData("crc", "chunk_crc_mismatch")]
    [InlineData("payload", "corrupt_state_chunk")]
    [InlineData("rom", "rom_crc_mismatch")]
    [InlineData("notpng", "not_png_state")]
    public async Task BadStateNeverBecomesReady(string damage, string reasons)
    {
        if (_hostDirectory is null) return;
        var profile = Profile(slots: 1);
        Damage(profile, damage);

        var result = Assert.Single(await ManagedSessionLauncher.StartAsync(profile, null, CancellationToken.None));

        output.WriteLine(result.Error);
        Assert.Null(result.Session);
        Assert.Contains(reasons.Split('|'), reason => result.Error!.Contains("reason=" + reason));
        Assert.Empty(ManagedProcessGuard.ListenerOwners(result.Port)!);
    }

    [Fact]
    public async Task UnreviewedInputsAndOccupiedPortFailExplicitly()
    {
        if (_hostDirectory is null) return;

        var changedScript = Profile(slots: 1);
        File.AppendAllText(changedScript.ScriptPaths[0], "\n-- changed\n");
        var error = await Assert.ThrowsAsync<ManagedStartupException>(() =>
            ManagedSessionLauncher.StartAsync(changedScript, null, CancellationToken.None));
        Assert.Contains("not the reviewed bridge", error.Message);

        var missing = Profile(slots: 1);
        File.Delete(missing.StatePath!);
        error = await Assert.ThrowsAsync<ManagedStartupException>(() =>
            ManagedSessionLauncher.StartAsync(missing, null, CancellationToken.None));
        Assert.Contains("State", error.Message);

        var junction = Profile(slots: 1);
        var link = junction.RuntimeRoot + "-link";
        Directory.CreateDirectory(junction.RuntimeRoot);
        using (var mklink = Process.Start(new ProcessStartInfo("cmd.exe", ["/c", "mklink", "/J", link, junction.RuntimeRoot])
               { CreateNoWindow = true })!)
            await mklink.WaitForExitAsync();
        Assert.True(Directory.Exists(link));
        junction.RuntimeRoot = link;
        try
        {
            error = await Assert.ThrowsAsync<ManagedStartupException>(() =>
                ManagedSessionLauncher.StartAsync(junction, null, CancellationToken.None));
            Assert.Contains("junctions", error.Message);
        }
        finally
        {
            Directory.Delete(link);
        }

        var disabled = Profile(slots: 1);
        disabled.Enabled = false;
        await Assert.ThrowsAsync<ManagedStartupException>(() =>
            ManagedSessionLauncher.StartAsync(disabled, null, CancellationToken.None));

        var occupied = Profile(slots: 2);
        var listener = new TcpListener(IPAddress.Loopback, occupied.BasePort);
        listener.Start();
        try
        {
            var results = await ManagedSessionLauncher.StartAsync(occupied, null, CancellationToken.None);
            Assert.Null(results[0].Session);
            Assert.Contains("already in use", results[0].Error);
            Assert.NotNull(results[1].Session);
            await results[1].Session!.DisposeAsync();
        }
        finally
        {
            listener.Stop();
        }
    }

    [Fact]
    public async Task TimeoutCancellationAndHostLossAreBoundedAndCleanedUp()
    {
        if (_hostDirectory is null) return;
        var profile = Profile(slots: 1);
        var inputs = ManagedSessionInputs.Capture(profile, _hostDirectory);

        await Assert.ThrowsAsync<ManagedStartupException>(() => ManagedEmulatorSession.StartAsync(inputs,
            Path.Combine(_work, "timeout"), 0, profile.BasePort, TimeSpan.FromMilliseconds(30), CancellationToken.None));
        using (var cancelled = new CancellationTokenSource(TimeSpan.FromMilliseconds(60)))
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ManagedEmulatorSession.StartAsync(inputs,
                Path.Combine(_work, "cancel"), 0, profile.BasePort, TimeSpan.FromSeconds(30), cancelled.Token));
        Assert.Empty(ManagedProcessGuard.ListenerOwners(profile.BasePort)!);

        await using var session = await ManagedEmulatorSession.StartAsync(inputs,
            Path.Combine(_work, "killed"), 0, profile.BasePort, TimeSpan.FromSeconds(30), CancellationToken.None);
        using var frames = new ManagedFrameProvider(session.FramePipeName);
        Assert.True(frames.Capture().Success);
        using (var process = Process.GetProcessById(session.ProcessId))
        {
            process.Kill();
            await process.WaitForExitAsync();
        }
        Assert.False(frames.Capture().Success);
        await Assert.ThrowsAsync<IOException>(() => session.CaptureAsync());

        // Restarting on the same port produces a new owned process.
        await using var restarted = await ManagedEmulatorSession.StartAsync(inputs,
            Path.Combine(_work, "restarted"), 0, profile.BasePort, TimeSpan.FromSeconds(30), CancellationToken.None);
        Assert.NotEqual(session.ProcessId, restarted.ProcessId);
    }

    private ManagedStartupProfile Profile(int slots, string runs = "runs")
    {
        var directory = Path.Combine(_work, Guid.NewGuid().ToString("N"));
        var scripts = Path.Combine(directory, "scripts");
        Directory.CreateDirectory(Path.Combine(directory, "lua", "lunajson"));
        Directory.CreateDirectory(Path.Combine(directory, "lua", "socket"));
        Directory.CreateDirectory(scripts);
        var mgba = RepositoryFile("src", "mGBA-0.10.5-win64");
        foreach (var relative in new[]
                 {
                     @"scripts\mgba_socket.lua", @"lua\socket.lua", @"lua\lunajson.lua", @"lua\lunajson\decoder.lua",
                     @"lua\lunajson\encoder.lua", @"lua\lunajson\sax.lua", @"lua\socket\core.dll"
                 })
            File.Copy(Path.Combine(mgba, relative), Path.Combine(directory, relative));
        string Copy(string name)
        {
            var target = Path.Combine(directory, name);
            File.Copy(RepositoryFile("src", "data", "roms", name), target);
            return target;
        }
        return new ManagedStartupProfile
        {
            Enabled = true,
            RomPath = Copy("pokemon_red.gb"),
            StatePath = Copy("pokemon_red.ss1"),
            BatterySavePath = Copy("pokemon_red.sav"),
            ScriptPaths = [Path.Combine(scripts, "mgba_socket.lua")],
            SlotCount = slots,
            BasePort = FreePorts(slots),
            RuntimeRoot = Path.Combine(directory, runs),
            HostDirectory = _hostDirectory
        };
    }

    private static void Damage(ManagedStartupProfile profile, string damage)
    {
        var data = File.ReadAllBytes(profile.StatePath!);
        if (damage == "truncated") data = data[..^20];
        else if (damage == "notpng") data[0] = 0;
        else if (damage == "rom")
        {
            var rom = File.ReadAllBytes(profile.RomPath);
            rom[^1] ^= 1;
            File.WriteAllBytes(profile.RomPath, rom);
        }
        else
        {
            var position = 8;
            while (Encoding.ASCII.GetString(data, position + 4, 4) != "gbAs")
                position += 12 + BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(position));
            var length = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(position));
            data[position + 8 + length / 2] ^= 0x55;
            if (damage == "payload")
                BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(position + 8 + length),
                    Crc32(data.AsSpan(position + 4, length + 4)));
        }
        File.WriteAllBytes(profile.StatePath!, data);
    }

    private static uint Crc32(ReadOnlySpan<byte> data)
    {
        var crc = uint.MaxValue;
        foreach (var value in data)
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++) crc = (crc >> 1) ^ (0xEDB88320u & (uint)-(int)(crc & 1));
        }
        return ~crc;
    }

    private void SaveBitmap(Frame frame, string name)
    {
        var target = Environment.GetEnvironmentVariable("S23_EVIDENCE_DIR");
        if (target is null) return;
        var header = new byte[54];
        "BM"u8.CopyTo(header);
        var pixels = new byte[frame.Width * frame.Height * 3];
        var rgb = frame.Rgb.Span;
        for (var index = 0; index < pixels.Length; index += 3)
            (pixels[index], pixels[index + 1], pixels[index + 2]) = (rgb[index + 2], rgb[index + 1], rgb[index]);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(2), header.Length + pixels.Length);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(10), header.Length);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(14), 40);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(18), frame.Width);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(22), -frame.Height);
        BinaryPrimitives.WriteInt16LittleEndian(header.AsSpan(26), 1);
        BinaryPrimitives.WriteInt16LittleEndian(header.AsSpan(28), 24);
        using var stream = File.Create(Path.Combine(target, name));
        stream.Write(header);
        stream.Write(pixels);
    }

    private static int Colors(Frame frame)
    {
        var colors = new HashSet<(byte, byte, byte)>();
        var rgb = frame.Rgb.Span;
        for (var index = 0; index < rgb.Length; index += 3) colors.Add((rgb[index], rgb[index + 1], rgb[index + 2]));
        return colors.Count;
    }

    private static int FreePorts(int count)
    {
        while (true)
        {
            var port = RandomNumberGenerator.GetInt32(20000, 40000);
            if (Enumerable.Range(port, count).All(value => ManagedProcessGuard.ListenerOwners(value) is { Count: 0 }))
                return port;
        }
    }

    private static bool IsRunning(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return !process.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));

    private static string RepositoryFile(params string[] parts)
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine([directory.FullName, .. parts]);
            if (File.Exists(candidate) || Directory.Exists(candidate)) return candidate;
        }
        throw new FileNotFoundException(string.Join('\\', parts));
    }

    public void Dispose()
    {
        if (Directory.Exists(_work)) Directory.Delete(_work, recursive: true);
    }

    /// <summary>Polls every top-level window for ownership by any s23 host, from before startup.</summary>
    private sealed class WindowSampler : IDisposable
    {
        private readonly CancellationTokenSource _stop = new();
        private readonly HashSet<int> _watched = [];
        private readonly Thread _thread;

        public int Samples { get; private set; }
        public int Found { get; private set; }

        public WindowSampler()
        {
            _thread = new Thread(Run) { IsBackground = true };
            _thread.Start();
        }

        public void Watch(IEnumerable<int> processIds)
        {
            lock (_watched) _watched.UnionWith(processIds);
        }

        private void Run()
        {
            while (!_stop.IsCancellationRequested)
            {
                var hosts = Process.GetProcessesByName("s23-managed-host");
                var ids = hosts.Select(host => host.Id).ToHashSet();
                foreach (var host in hosts) host.Dispose();
                lock (_watched) ids.UnionWith(_watched);
                EnumWindows((window, _) =>
                {
                    _ = GetWindowThreadProcessId(window, out var owner);
                    if (ids.Contains(owner)) Found++;
                    return true;
                }, IntPtr.Zero);
                if (ids.Count > 0) Samples++;
                Thread.Sleep(20);
            }
        }

        public void Dispose()
        {
            _stop.Cancel();
            _thread.Join();
            _stop.Dispose();
        }

        private delegate bool WindowCallback(IntPtr window, IntPtr parameter);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(WindowCallback callback, IntPtr parameter);

        [DllImport("user32.dll")]
        private static extern int GetWindowThreadProcessId(IntPtr window, out int processId);
    }
}
