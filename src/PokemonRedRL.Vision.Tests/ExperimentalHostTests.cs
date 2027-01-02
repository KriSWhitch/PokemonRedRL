using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;
using PokemonRedRL.Core.Emulator;
using Xunit;

namespace PokemonRedRL.Vision.Tests;

public sealed class ExperimentalHostTests
{
    [Fact]
    public async Task DiagnosticChannelMatchesActionsAndRejectsReplay()
    {
        const string wire = """{"version":3,"status":"settled_unqualified","epoch":7,"action_id":1,"release_frame":2,"settled_frame":3,"capture_status":"unsupported","capture_frame":3,"read_map_id":"pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1"}""" + "\n";
        using var output = new MemoryStream(Encoding.UTF8.GetBytes(wire));
        using var input = new MemoryStream();
        var invalidations = 0;
        using var channel = new ExperimentalActionChannel(input, output, 7, TimeSpan.FromSeconds(1),
            () => ++invalidations);

        var result = await channel.SendAsync(1, 1, 2);

        Assert.Equal(3UL, result.SettledFrame);
        Assert.Equal(3UL, result.CaptureFrame);
        var command = Encoding.ASCII.GetString(input.ToArray());
        Assert.StartsWith("A 1 1 2 ", command);
        Assert.InRange(int.Parse(command["A 1 1 2 ".Length..].Trim()), 1, 1000);
        await Assert.ThrowsAsync<ArgumentException>(() => channel.SendAsync(1, 1, 2));
        Assert.Equal(0, invalidations);
    }

    [Fact]
    public async Task DiagnosticChannelInvalidatesOnMismatchedResponse()
    {
        const string wire = """{"version":3,"status":"settled_unqualified","epoch":8,"action_id":1,"release_frame":2,"settled_frame":3,"capture_status":"unsupported","capture_frame":3,"read_map_id":"pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1"}""" + "\n";
        using var output = new MemoryStream(Encoding.UTF8.GetBytes(wire));
        using var input = new MemoryStream();
        var invalidations = 0;
        using var channel = new ExperimentalActionChannel(input, output, 7, TimeSpan.FromSeconds(1),
            () => ++invalidations);

        await Assert.ThrowsAsync<InvalidDataException>(() => channel.SendAsync(1, 1, 2));
        await Assert.ThrowsAsync<ObjectDisposedException>(() => channel.SendAsync(2, 1, 2));
        Assert.Equal(1, invalidations);
    }

    [Fact]
    public async Task DiagnosticChannelRejectsNonAdvancingFrames()
    {
        const string first = """{"version":3,"status":"settled_unqualified","epoch":7,"action_id":1,"release_frame":2,"settled_frame":3,"capture_status":"unsupported","capture_frame":3,"read_map_id":"pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1"}""";
        const string stale = """{"version":3,"status":"settled_unqualified","epoch":7,"action_id":2,"release_frame":2,"settled_frame":3,"capture_status":"unsupported","capture_frame":3,"read_map_id":"pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1"}""";
        using var output = new MemoryStream(Encoding.UTF8.GetBytes(first + "\n" + stale + "\n"));
        using var input = new MemoryStream();
        var invalidations = 0;
        using var channel = new ExperimentalActionChannel(input, output, 7, TimeSpan.FromSeconds(1),
            () => ++invalidations);

        await channel.SendAsync(1, 1, 2);
        await Assert.ThrowsAsync<InvalidDataException>(() => channel.SendAsync(2, 1, 2));
        Assert.Equal(1, invalidations);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(6)]
    public async Task DiagnosticChannelRejectsUnexpectedFrameDelta(int releaseFrame)
    {
        const string first = """{"version":3,"status":"settled_unqualified","epoch":7,"action_id":1,"release_frame":2,"settled_frame":3,"capture_status":"unsupported","capture_frame":3,"read_map_id":"pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1"}""";
        var second = $$"""{"version":3,"status":"settled_unqualified","epoch":7,"action_id":2,"release_frame":{{releaseFrame}},"settled_frame":{{releaseFrame + 1}},"capture_status":"unsupported","capture_frame":{{releaseFrame + 1}},"read_map_id":"pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1"}""";
        using var output = new MemoryStream(Encoding.UTF8.GetBytes(first + "\n" + second + "\n"));
        using var input = new MemoryStream();
        var invalidations = 0;
        using var channel = new ExperimentalActionChannel(input, output, 7, TimeSpan.FromSeconds(1),
            () => ++invalidations);

        await channel.SendAsync(1, 1, 2);
        await Assert.ThrowsAsync<InvalidDataException>(() => channel.SendAsync(2, 1, 2));
        Assert.Equal(1, invalidations);
    }

    [Fact]
    public async Task DiagnosticChannelAcceptsExactMultiFrameDelta()
    {
        const string first = """{"version":3,"status":"settled_unqualified","epoch":7,"action_id":1,"release_frame":2,"settled_frame":3,"capture_status":"unsupported","capture_frame":3,"read_map_id":"pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1"}""";
        const string second = """{"version":3,"status":"settled_unqualified","epoch":7,"action_id":2,"release_frame":5,"settled_frame":6,"capture_status":"unsupported","capture_frame":6,"read_map_id":"pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1"}""";
        using var output = new MemoryStream(Encoding.UTF8.GetBytes(first + "\n" + second + "\n"));
        using var input = new MemoryStream();
        using var channel = new ExperimentalActionChannel(input, output, 7, TimeSpan.FromSeconds(1),
            () => throw new InvalidOperationException("Unexpected invalidation."));

        await channel.SendAsync(1, 1, 2);
        Assert.Equal(6UL, (await channel.SendAsync(2, 1, 2)).SettledFrame);
    }

    [Fact]
    public async Task DiagnosticChannelDoesNotSendWhenFramesCannotSettle()
    {
        const string first = """{"version":3,"status":"settled_unqualified","epoch":7,"action_id":1,"release_frame":18446744073709551613,"settled_frame":18446744073709551614,"capture_status":"unsupported","capture_frame":18446744073709551614,"read_map_id":"pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1"}""" + "\n";
        using var output = new MemoryStream(Encoding.UTF8.GetBytes(first));
        using var input = new MemoryStream();
        var invalidations = 0;
        using var channel = new ExperimentalActionChannel(input, output, 7, TimeSpan.FromSeconds(1),
            () => ++invalidations);

        await channel.SendAsync(1, 1, 1);
        var written = input.Length;
        await Assert.ThrowsAsync<InvalidDataException>(() => channel.SendAsync(2, 1, 1));
        Assert.Equal(written, input.Length);
        Assert.Equal(1, invalidations);
    }

    [Fact]
    public async Task DiagnosticChannelTimesOutAndInvalidates()
    {
        using var output = new BlockingReadStream();
        using var input = new MemoryStream();
        var invalidations = 0;
        using var channel = new ExperimentalActionChannel(input, output, 7, TimeSpan.FromMilliseconds(250),
            () => ++invalidations);

        await Assert.ThrowsAsync<TimeoutException>(() => channel.SendAsync(1, 1, 2));
        Assert.Equal(1, invalidations);
    }

    [Fact]
    public async Task DiagnosticChannelSerializesConcurrentActions()
    {
        using var output = new ControlledReadStream();
        using var input = new CountingWriteStream();
        using var channel = new ExperimentalActionChannel(input, output, 7, TimeSpan.FromSeconds(5),
            () => throw new InvalidOperationException("Unexpected invalidation."));
        var first = channel.SendAsync(1, 1, 2);
        await output.ReadStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));
        var second = channel.SendAsync(2, 2, 1);
        Assert.Equal(1, input.WriteCount);
        output.Enqueue("""{"version":3,"status":"settled_unqualified","epoch":7,"action_id":1,"release_frame":2,"settled_frame":3,"capture_status":"unsupported","capture_frame":3,"read_map_id":"pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1"}""" + "\n");
        await first;
        await input.SecondWrite.Task.WaitAsync(TimeSpan.FromSeconds(2));
        output.Enqueue("""{"version":3,"status":"settled_unqualified","epoch":7,"action_id":2,"release_frame":4,"settled_frame":5,"capture_status":"unsupported","capture_frame":5,"read_map_id":"pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1"}""" + "\n");
        Assert.Equal(5UL, (await second).SettledFrame);
        Assert.Equal(2, input.WriteCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("bad\r\n")]
    public async Task DiagnosticChannelInvalidatesOnBrokenFraming(string response)
    {
        using var output = new MemoryStream(Encoding.ASCII.GetBytes(response));
        using var input = new MemoryStream();
        var invalidations = 0;
        using var channel = new ExperimentalActionChannel(input, output, 7, TimeSpan.FromSeconds(1),
            () => ++invalidations);

        if (response.Length == 0)
            await Assert.ThrowsAsync<EndOfStreamException>(() => channel.SendAsync(1, 1, 1));
        else
            await Assert.ThrowsAsync<InvalidDataException>(() => channel.SendAsync(1, 1, 1));
        Assert.Equal(1, invalidations);
    }

    [Fact]
    public async Task DiagnosticChannelInvalidatesOnCancellationAfterWrite()
    {
        using var output = new ControlledReadStream();
        using var input = new MemoryStream();
        var invalidations = 0;
        using var channel = new ExperimentalActionChannel(input, output, 7, TimeSpan.FromSeconds(5),
            () => ++invalidations);
        using var cancellation = new CancellationTokenSource();
        var pending = channel.SendAsync(1, 1, 1, cancellation.Token);
        await output.ReadStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
        Assert.Equal(1, invalidations);
    }

    [PrivateWorkspaceFact]
    public async Task StartFailureDoesNotAlterSourceRom()
    {
        var directory = Environment.GetEnvironmentVariable("S29_TEST_PRIVATE_DIR")!;
        var source = Path.Combine(directory, $"S29-test-{Guid.NewGuid():N}.gb");
        var missingExecutable = Path.Combine(directory, $"S29-missing-{Guid.NewGuid():N}.exe");
        var original = new byte[] { 1, 2, 3 };
        var existingCopies = Directory.GetFiles(directory, "PokemonRedRL-S29-*.gb")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var created = false;
        try
        {
            await using (var file = new FileStream(source, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                created = true;
                await file.WriteAsync(original);
            }
            await Assert.ThrowsAsync<FileNotFoundException>(
                () => ExperimentalDiagnosticHost.StartWithRomAsync(missingExecutable, source, directory));
            Assert.Equal(original, await File.ReadAllBytesAsync(source));
            Assert.Equal(existingCopies, Directory.GetFiles(directory, "PokemonRedRL-S29-*.gb")
                .ToHashSet(StringComparer.OrdinalIgnoreCase));
        }
        finally
        {
            if (created) File.Delete(source);
        }
    }

    [PrivateWorkspaceFact]
    public async Task RomCopyIsHashVerifiedLockedAndDeletedAfterUse()
    {
        var directory = Environment.GetEnvironmentVariable("S29_TEST_PRIVATE_DIR")!;
        var source = Path.Combine(directory, $"S29-test-{Guid.NewGuid():N}.gb");
        var original = Enumerable.Range(0, 4096).Select(value => (byte)(value % 251)).ToArray();
        var expectedHash = Convert.ToHexString(SHA256.HashData(original));
        string? copyPath = null;
        try
        {
            await File.WriteAllBytesAsync(source, original);
            using (var copy = await ExperimentalRomCopy.CreateAsync(source, directory))
            {
                copyPath = copy.Path;
                Assert.Equal(expectedHash, copy.Sha256);
                Assert.Equal(original, await File.ReadAllBytesAsync(copy.Path));
                Assert.Equal(expectedHash, Convert.ToHexString(await HashFileAsync(source)));
                Assert.ThrowsAny<IOException>(() =>
                {
                    using var _ = new FileStream(copy.Path, FileMode.Open, FileAccess.Write, FileShare.ReadWrite);
                });
            }

            Assert.NotNull(copyPath);
            Assert.False(File.Exists(copyPath));
            Assert.Equal(expectedHash, Convert.ToHexString(await HashFileAsync(source)));
        }
        finally
        {
            if (File.Exists(source)) File.Delete(source);
        }
    }

    [UnsafeWorkspaceFact]
    public async Task HostRefusesNonPrivateCopyDirectory()
    {
        var source = Path.Combine(Environment.GetEnvironmentVariable("S29_TEST_PRIVATE_DIR")!,
            $"S29-test-{Guid.NewGuid():N}.gb");
        var created = false;
        try
        {
            await using (var file = new FileStream(source, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                created = true;
                await file.WriteAsync(new byte[] { 1, 2, 3 });
            }
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                ExperimentalDiagnosticHost.StartWithRomAsync(
                    Environment.GetEnvironmentVariable("S29_TEST_DIAGNOSTIC_HOST")!,
                    source, Environment.GetEnvironmentVariable("S29_TEST_UNSAFE_DIR")!));
            Assert.Equal(new byte[] { 1, 2, 3 }, await File.ReadAllBytesAsync(source));
        }
        finally
        {
            if (created) File.Delete(source);
        }
    }

    [DiagnosticHostFact]
    public async Task SupervisedSyntheticHostRunsBoundedDiagnostic()
    {
        var executable = Environment.GetEnvironmentVariable("S29_TEST_DIAGNOSTIC_HOST")!;
        string expectedHash;
        await using (var executableStream = new FileStream(executable, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            expectedHash = Convert.ToHexString(await SHA256.HashDataAsync(executableStream));
        }
        await using var host = await ExperimentalDiagnosticHost.StartSyntheticAsync(executable);
        Assert.Equal(Path.GetFullPath(executable), host.ObservedExecutablePath);
        Assert.Equal(expectedHash, host.ObservedExecutableSha256);

        var first = await host.SendAsync(1, 1, 2);
        var second = await host.SendAsync(2, 2, 1);

        Assert.True(second.ReleaseFrame > first.SettledFrame);
        Assert.Equal(second.ReleaseFrame + 1, second.SettledFrame);
    }

    [RomDiagnosticHostFact]
    public async Task SupervisedHostUsesCopyWithoutChangingRom()
    {
        var executable = Environment.GetEnvironmentVariable("S29_TEST_DIAGNOSTIC_HOST")!;
        var rom = Environment.GetEnvironmentVariable("S29_TEST_ROM")!;
        var directory = Environment.GetEnvironmentVariable("S29_TEST_PRIVATE_DIR")!;
        var before = await HashFileAsync(rom);
        await using (var host = await ExperimentalDiagnosticHost.StartWithRomAsync(executable, rom, directory))
        {
            var result = await host.SendAsync(1, 1, 1);
            Assert.Equal(result.ReleaseFrame + 1, result.SettledFrame);
        }
        Assert.Equal(before, await HashFileAsync(rom));
    }

    private static async Task<byte[]> HashFileAsync(string path)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return await SHA256.HashDataAsync(stream);
    }

    [StallHostFact]
    public async Task SupervisedHostTerminatesAfterActionTimeout()
    {
        await using var host = await ExperimentalDiagnosticHost.StartSyntheticAsync(
            Environment.GetEnvironmentVariable("S29_TEST_STALL_HOST")!);

        await Assert.ThrowsAsync<TimeoutException>(() => host.SendAsync(1, 1, 2));
        using var guard = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!host.HasExited)
            await Task.Delay(10, guard.Token);
        Assert.True(host.HasExited);
    }

    [DiagnosticHostFact]
    public async Task NativeHostRefusesReplayedActionWithoutAnotherResponse()
    {
        var executable = Environment.GetEnvironmentVariable("S29_TEST_DIAGNOSTIC_HOST")!;
        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            StandardInputEncoding = new UTF8Encoding(false)
        };
        start.ArgumentList.Add("--synthetic");
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Diagnostic host did not start.");
        using var guard = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            Assert.Equal("S29-READY 3", await process.StandardOutput.ReadLineAsync(guard.Token));
            await process.StandardInput.WriteAsync("A 1 1 1 5000\n".AsMemory(), guard.Token);
            await process.StandardInput.FlushAsync(guard.Token);
            var first = await process.StandardOutput.ReadLineAsync(guard.Token);
            Assert.NotNull(first);
            ExperimentalActionDiagnostic.Parse(first, 1, 1);
            await process.StandardInput.WriteAsync("A 1 1 1 5000\n".AsMemory(), guard.Token);
            await process.StandardInput.FlushAsync(guard.Token);
            await process.WaitForExitAsync(guard.Token);
            Assert.Equal(12, process.ExitCode);
            Assert.Null(await process.StandardOutput.ReadLineAsync(guard.Token));
        }
        finally
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));
        }
    }

    public sealed class DiagnosticHostFactAttribute : FactAttribute
    {
        public DiagnosticHostFactAttribute()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("S29_TEST_DIAGNOSTIC_HOST")))
                Skip = "Set S29_TEST_DIAGNOSTIC_HOST to an isolated experimental host executable.";
        }
    }

    public sealed class StallHostFactAttribute : FactAttribute
    {
        public StallHostFactAttribute()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("S29_TEST_STALL_HOST")))
                Skip = "Set S29_TEST_STALL_HOST to the isolated diagnostic stall fixture.";
        }
    }

    public sealed class RomDiagnosticHostFactAttribute : FactAttribute
    {
        public RomDiagnosticHostFactAttribute()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("S29_TEST_DIAGNOSTIC_HOST")) ||
                string.IsNullOrEmpty(Environment.GetEnvironmentVariable("S29_TEST_ROM")) ||
                string.IsNullOrEmpty(Environment.GetEnvironmentVariable("S29_TEST_PRIVATE_DIR")))
                Skip = "Set S29_TEST_DIAGNOSTIC_HOST, S29_TEST_ROM and S29_TEST_PRIVATE_DIR for an isolated diagnostic smoke.";
        }
    }

    public sealed class PrivateWorkspaceFactAttribute : FactAttribute
    {
        public PrivateWorkspaceFactAttribute()
        {
            if (!OperatingSystem.IsWindows() ||
                string.IsNullOrEmpty(Environment.GetEnvironmentVariable("S29_TEST_PRIVATE_DIR")))
                Skip = "Set S29_TEST_PRIVATE_DIR to a private Windows workspace.";
        }
    }

    public sealed class UnsafeWorkspaceFactAttribute : FactAttribute
    {
        public UnsafeWorkspaceFactAttribute()
        {
            if (!OperatingSystem.IsWindows() ||
                string.IsNullOrEmpty(Environment.GetEnvironmentVariable("S29_TEST_PRIVATE_DIR")) ||
                string.IsNullOrEmpty(Environment.GetEnvironmentVariable("S29_TEST_UNSAFE_DIR")))
                Skip = "Set S29_TEST_PRIVATE_DIR and S29_TEST_UNSAFE_DIR for ACL refusal verification.";
        }
    }

    private sealed class BlockingReadStream : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() => throw new NotSupportedException();
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return 0;
        }
    }

    private sealed class ControlledReadStream : Stream
    {
        private readonly Channel<byte> _bytes = Channel.CreateUnbounded<byte>();
        public TaskCompletionSource<bool> ReadStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public void Enqueue(string value)
        {
            foreach (var item in Encoding.ASCII.GetBytes(value))
                Assert.True(_bytes.Writer.TryWrite(item));
        }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() => throw new NotSupportedException();
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            ReadStarted.TrySetResult(true);
            var value = await _bytes.Reader.ReadAsync(cancellationToken);
            buffer.Span[0] = value;
            return 1;
        }
    }

    private sealed class CountingWriteStream : MemoryStream
    {
        private int _writeCount;
        public int WriteCount => Volatile.Read(ref _writeCount);
        public TaskCompletionSource<bool> SecondWrite { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await base.WriteAsync(buffer, cancellationToken);
            if (Interlocked.Increment(ref _writeCount) == 2) SecondWrite.TrySetResult(true);
        }
    }
}
