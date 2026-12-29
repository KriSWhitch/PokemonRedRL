using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace PokemonRedRL.ControlPanel.Services;

public sealed record ManagedFrame(ulong Sequence, byte[] Rgb);

/// <summary>Detects a core that stopped rendering while its host still answers with the last image.</summary>
public sealed class FrameFreshness(TimeSpan limit)
{
    private ulong _sequence;
    private TimeSpan? _advancedAt;

    public bool IsStale(ulong sequence, TimeSpan now)
    {
        if (_advancedAt is { } advanced && sequence == _sequence) return now - advanced > limit;
        _sequence = sequence;
        _advancedAt = now;
        return false;
    }
}

/// <summary>
/// Owns one windowless emulator host: its isolated working copy, process, frame source and the
/// per-slot pipe that relays frames to a visual agent.
/// </summary>
public sealed class ManagedEmulatorSession : IAsyncDisposable
{
    public const int Width = 160;
    public const int Height = 144;
    private const int FrameBytes = Width * Height * 3;
    private const int HeaderBytes = 16;

    // Serialises process creation so one host never inherits another host's pipe handle.
    private static readonly object LaunchGate = new();
    private static readonly TimeSpan FrameTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(5);

    private readonly List<FileStream> _locks = [];
    private readonly ConcurrentQueue<string> _diagnostics = new();
    private readonly SemaphoreSlim _frameGate = new(1, 1);
    private readonly CancellationTokenSource _lifetime = new();
    private Process? _process;
    private AnonymousPipeServerStream? _frames;
    private Task _relay = Task.CompletedTask;
    private int _disposed;

    private ManagedEmulatorSession(int index, int port, string slotDirectory)
    {
        Index = index;
        Port = port;
        SlotDirectory = slotDirectory;
        FramePipeName = "s23-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
    }

    public int Index { get; }
    public int Port { get; }
    public int ProcessId { get; private set; }
    public string SlotDirectory { get; }
    public string FramePipeName { get; }
    public bool IsAlive => _disposed == 0 && _process is { HasExited: false };
    public Task Exited { get; private set; } = Task.CompletedTask;

    public static async Task<ManagedEmulatorSession> StartAsync(ManagedSessionInputs inputs, string slotDirectory,
        int index, int port, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var session = new ManagedEmulatorSession(index, port, Path.GetFullPath(slotDirectory));
        var stage = "preparing";
        try
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(timeout);
            try
            {
                session.Prepare(inputs);
                RequireFreePort(port);
                stage = "loading";
                await session.LaunchAsync(inputs, deadline.Token);
                stage = "verifying";
                await session.VerifyAsync(deadline.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new ManagedStartupException(stage, $"Startup did not finish within {timeout.TotalSeconds:0} s.");
            }
            session._relay = session.RelayFramesAsync(session._lifetime.Token);
            session.Record($"ready pid={session.ProcessId} port={port}");
            session.WriteDiagnostics();
            return session;
        }
        catch (Exception error)
        {
            session.Record($"failed stage={stage}: {error.Message}");
            await session.DisposeAsync();
            if (error is OperationCanceledException or ManagedStartupException) throw;
            if (error is IOException or UnauthorizedAccessException or InvalidOperationException
                or SocketException or System.ComponentModel.Win32Exception)
                throw new ManagedStartupException(stage, error.Message);
            throw;
        }
    }

    private void Prepare(ManagedSessionInputs inputs)
    {
        // The slot must be new; reusing a directory could mix in another run's sidecars.
        if (Path.Exists(SlotDirectory))
            throw new ManagedStartupException("preparing", "The slot directory already exists.");
        Directory.CreateDirectory(SlotDirectory);
        foreach (var file in inputs.Files)
        {
            var target = Path.Combine(SlotDirectory, file.RelativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            using (var stream = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                file.Snapshot.WriteTo(stream);
            Record($"input {file.RelativePath} sha256={file.Snapshot.Sha256}");
            if (!file.Locked) continue;

            // Held for the whole session: nothing can replace the bytes between this check and the load.
            var held = new FileStream(target, FileMode.Open, FileAccess.Read, FileShare.Read);
            _locks.Add(held);
            if (Convert.ToHexString(SHA256.HashData(held)) != file.Snapshot.Sha256)
                throw new ManagedStartupException("preparing", $"Working copy {file.RelativePath} changed.");
        }
    }

    private async Task LaunchAsync(ManagedSessionInputs inputs, CancellationToken cancellationToken)
    {
        string At(string relative) => Path.Combine(SlotDirectory, relative);

        var start = new ProcessStartInfo(At(ManagedSessionInputs.HostExecutable))
        {
            WorkingDirectory = SlotDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (var name in start.Environment.Keys.Where(key => key.StartsWith("LUA_", StringComparison.OrdinalIgnoreCase)).ToList())
            start.Environment.Remove(name);

        lock (LaunchGate)
        {
            _frames = new AnonymousPipeServerStream(PipeDirection.In, HandleInheritability.Inheritable);
            void Add(string name, string value)
            {
                start.ArgumentList.Add(name);
                start.ArgumentList.Add(value);
            }
            Add("--rom", At(ManagedSessionInputs.Rom));
            Add("--script", At(ManagedSessionInputs.Bridge));
            Add("--port", Port.ToString(CultureInfo.InvariantCulture));
            Add("--frame-handle", _frames.GetClientHandleAsString());
            if (inputs.Has(ManagedSessionInputs.State)) Add("--state", At(ManagedSessionInputs.State));
            if (inputs.Has(ManagedSessionInputs.Save)) Add("--save", At(ManagedSessionInputs.Save));
            _process = Process.Start(start) ?? throw new InvalidOperationException("The host did not start.");
            _frames.DisposeLocalCopyOfClientHandle();
        }

        var process = _process;
        ManagedProcessGuard.Assign(process);
        ProcessId = process.Id;
        Exited = process.WaitForExitAsync(CancellationToken.None);
        process.ErrorDataReceived += (_, e) => { if (e.Data is not null) Record("host " + e.Data); };
        process.BeginErrorReadLine();

        while (await process.StandardOutput.ReadLineAsync(cancellationToken) is { } line)
        {
            if (!line.StartsWith("S23 ", StringComparison.Ordinal))
            {
                Record("host " + line);
                continue;
            }
            Record(line);
            if (line.StartsWith($"S23 ready width={Width} height={Height} port={Port}", StringComparison.Ordinal))
            {
                _ = DrainOutputAsync(process);
                return;
            }
            throw new ManagedStartupException("loading", "The host rejected startup: " + line[4..]);
        }
        throw new ManagedStartupException("loading", "The host exited before it was ready.");
    }

    private async Task DrainOutputAsync(Process process)
    {
        try
        {
            while (await process.StandardOutput.ReadLineAsync() is { } line) Record("host " + line);
        }
        catch (Exception error) when (error is IOException or ObjectDisposedException or InvalidOperationException)
        {
        }
    }

    private async Task VerifyAsync(CancellationToken cancellationToken)
    {
        RequireOwnedListener();
        using (var client = new TcpClient())
        {
            await client.ConnectAsync(IPAddress.Loopback, Port, cancellationToken);
            var stream = client.GetStream();
            await stream.WriteAsync("ping\n"u8.ToArray(), cancellationToken);
            using var reader = new StreamReader(stream, Encoding.ASCII);
            if (await reader.ReadLineAsync(cancellationToken) != "pong")
                throw new ManagedStartupException("verifying", "The bridge did not answer the readiness check.");
            await stream.WriteAsync("disconnect\n"u8.ToArray(), cancellationToken);
            if (await reader.ReadLineAsync(cancellationToken) != "BYE")
                throw new ManagedStartupException("verifying", "The bridge did not close the readiness check.");
        }
        var first = await CaptureAsync(cancellationToken);
        Record($"frame sequence={first.Sequence}");
        RequireOwnedListener();
    }

    private void RequireOwnedListener()
    {
        var owners = ManagedProcessGuard.ListenerOwners(Port);
        if (owners is not [var owner] || owner != ProcessId || !IsAlive)
            throw new ManagedStartupException("verifying", $"Port {Port} is not exclusively owned by this host.");
    }

    private static void RequireFreePort(int port)
    {
        if (ManagedProcessGuard.ListenerOwners(port) is not { Count: 0 })
            throw new ManagedStartupException("preparing", $"Port {port} is already in use or cannot be checked.");
    }

    public async Task<ManagedFrame> CaptureAsync(CancellationToken cancellationToken = default)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _lifetime.Token);
        await _frameGate.WaitAsync(deadline.Token);
        try
        {
            if (!IsAlive || _frames is null) throw new IOException("The emulator host is not running.");
            var packet = new byte[HeaderBytes + FrameBytes];
            try
            {
                await _process!.StandardInput.WriteAsync("frame\n".AsMemory(), deadline.Token);
                await _process.StandardInput.FlushAsync(deadline.Token);
                // Anonymous pipe reads are not cancellable, so bound them by ending the host.
                await Task.Run(() => _frames.ReadExactly(packet), CancellationToken.None)
                    .WaitAsync(FrameTimeout, deadline.Token);
            }
            catch (Exception error) when (error is TimeoutException or OperationCanceledException or IOException)
            {
                // A partially read frame cannot be resynchronised.
                Kill();
                if (error is OperationCanceledException) throw;
                throw new IOException("The emulator host stopped delivering frames.", error);
            }
            if (!packet.AsSpan(0, 4).SequenceEqual("S23F"u8) || BitConverter.ToInt32(packet, 4) != FrameBytes)
            {
                Kill();
                throw new IOException("The emulator host sent a malformed frame.");
            }
            return new ManagedFrame(BitConverter.ToUInt64(packet, 8), packet[HeaderBytes..]);
        }
        finally
        {
            _frameGate.Release();
        }
    }

    private async Task RelayFramesAsync(CancellationToken cancellationToken)
    {
        var request = new byte[1];
        while (!cancellationToken.IsCancellationRequested && IsAlive)
        {
            try
            {
                await using var server = new NamedPipeServerStream(FramePipeName, PipeDirection.InOut, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await server.WaitForConnectionAsync(cancellationToken);
                while (await server.ReadAsync(request, cancellationToken) == 1 && request[0] == (byte)'F')
                {
                    var frame = await CaptureAsync(cancellationToken);
                    var header = new byte[HeaderBytes];
                    "S23F"u8.CopyTo(header);
                    BitConverter.TryWriteBytes(header.AsSpan(4), frame.Rgb.Length);
                    BitConverter.TryWriteBytes(header.AsSpan(8), frame.Sequence);
                    await server.WriteAsync(header, cancellationToken);
                    await server.WriteAsync(frame.Rgb, cancellationToken);
                }
            }
            catch (IOException)
            {
                // The agent disconnected, or the host failed; the loop condition decides.
                await Task.Delay(100, CancellationToken.None);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private void Kill()
    {
        try
        {
            if (_process is { HasExited: false }) _process.Kill();
        }
        catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            Record("kill: " + error.Message);
        }
    }

    private void Record(string line)
    {
        _diagnostics.Enqueue($"{DateTime.UtcNow:O} slot={Index} {line}");
        while (_diagnostics.Count > 200) _diagnostics.TryDequeue(out _);
    }

    private void WriteDiagnostics()
    {
        try
        {
            if (Directory.Exists(SlotDirectory))
                File.WriteAllLines(Path.Combine(SlotDirectory, "diagnostics.log"), _diagnostics);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Record("diagnostics not saved: " + error.Message);
        }
    }

    /// <summary>Stops only the owned host; working copies (including in-game saves) are retained.</summary>
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        await _lifetime.CancelAsync();
        if (_process is { } process)
        {
            try
            {
                if (!process.HasExited)
                {
                    await process.StandardInput.WriteAsync("stop\n");
                    process.StandardInput.Close();
                    await process.WaitForExitAsync().WaitAsync(StopTimeout);
                }
            }
            catch (Exception error) when (error is IOException or TimeoutException or InvalidOperationException
                                              or ObjectDisposedException)
            {
                Record("stop: " + error.Message);
            }
            Kill();
            if (ProcessId != 0 && process.HasExited) Record($"exit code={process.ExitCode}");
        }
        await _relay;
        _process?.Dispose();
        _frames?.Dispose();
        foreach (var held in _locks) held.Dispose();
        WriteDiagnostics();
    }
}
