using System.Diagnostics;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Security.AccessControl;
using System.Security.Principal;

namespace PokemonRedRL.Core.Emulator;

// Experimental only: this process and its output cannot authorize progress.
internal sealed class ExperimentalDiagnosticHost : IAsyncDisposable
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(5);
    private readonly Process _process;
    private readonly ExperimentalRomCopy? _romCopy;
    private readonly string _executablePath;
    private readonly string _executableSha256;
    private readonly ExperimentalActionChannel _channel;
    private bool _disposed;

    private ExperimentalDiagnosticHost(
        Process process, ExperimentalRomCopy? romCopy, string executablePath, string executableSha256)
    {
        _process = process;
        _romCopy = romCopy;
        _executablePath = executablePath;
        _executableSha256 = executableSha256;
        _channel = new ExperimentalActionChannel(process.StandardInput.BaseStream,
            process.StandardOutput.BaseStream, 1, Deadline, KillOwnedProcess);
    }

    internal static Task<ExperimentalDiagnosticHost> StartSyntheticAsync(
        string executable, CancellationToken token = default) => StartAsync(executable, null, null, token);

    internal static Task<ExperimentalDiagnosticHost> StartWithRomAsync(
        string executable, string romPath, string isolatedDirectory, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(romPath);
        ArgumentException.ThrowIfNullOrEmpty(isolatedDirectory);
        return StartAsync(executable, romPath, isolatedDirectory, token);
    }

    private static async Task<ExperimentalDiagnosticHost> StartAsync(
        string executable, string? romPath, string? isolatedDirectory, CancellationToken token)
    {
        ArgumentException.ThrowIfNullOrEmpty(executable);
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("The diagnostic host requires Windows.");
        if (!Path.IsPathFullyQualified(executable)) throw new ArgumentException("An absolute host path is required.", nameof(executable));
        var executablePath = Path.GetFullPath(executable);
        ExperimentalRomCopy? romCopy = null;
        FileStream? executableGuard = null;
        Process? process = null;
        try
        {
            if ((File.GetAttributes(executablePath) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidOperationException("The diagnostic executable cannot be a reparse point.");
            executableGuard = new FileStream(executablePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            if ((File.GetAttributes(executablePath) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidOperationException("The diagnostic executable cannot be a reparse point.");
            var executableHash = Convert.ToHexString(
                await SHA256.HashDataAsync(executableGuard, token).ConfigureAwait(false));
            executableGuard.Position = 0;

            if (romPath is not null)
                romCopy = await ExperimentalRomCopy.CreateAsync(romPath, isolatedDirectory!, token).ConfigureAwait(false);

            var start = new ProcessStartInfo(executablePath)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true
            };
            start.ArgumentList.Add(romCopy is null ? "--synthetic" : "--rom");
            if (romCopy is not null) start.ArgumentList.Add(romCopy.Path);
            process = Process.Start(start) ?? throw new InvalidOperationException("Diagnostic host did not start.");
            using var timeout = new CancellationTokenSource(Deadline);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, timeout.Token);
            try
            {
                var ready = await ExperimentalActionChannel.ReadLineAsync(process.StandardOutput.BaseStream, linked.Token)
                    .ConfigureAwait(false);
                if (ready != "S29-READY 3") throw new InvalidDataException("Invalid diagnostic host greeting.");
                var loadedPath = process.MainModule?.FileName ??
                    throw new InvalidDataException("Cannot identify the loaded diagnostic executable.");
                if (!Path.GetFullPath(loadedPath).Equals(executablePath, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("The loaded diagnostic executable path does not match the requested image.");
            }
            catch (OperationCanceledException exception) when (timeout.IsCancellationRequested && !token.IsCancellationRequested)
            {
                throw new TimeoutException("Diagnostic host startup timed out.", exception);
            }
            executableGuard.Dispose();
            executableGuard = null;
            var host = new ExperimentalDiagnosticHost(process, romCopy, executablePath, executableHash);
            process = null;
            romCopy = null;
            return host;
        }
        catch
        {
            var processStopped = process is null;
            try
            {
                if (process is not null)
                {
                    if (!process.HasExited) process.Kill(entireProcessTree: true);
                    await process.WaitForExitAsync().WaitAsync(Deadline).ConfigureAwait(false);
                    processStopped = true;
                }
            }
            finally
            {
                process?.Dispose();
                executableGuard?.Dispose();
                if (processStopped) romCopy?.Dispose();
            }
            throw;
        }
    }

    [SupportedOSPlatform("windows")]
    internal static void EnsurePrivateDirectory(string path)
    {
        if (!Path.IsPathFullyQualified(path))
            throw new ArgumentException("An absolute isolated directory is required.", nameof(path));
        using var identity = WindowsIdentity.GetCurrent();
        var user = identity.User ?? throw new InvalidOperationException("The current Windows user SID is unavailable.");
        var system = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
        var administrators = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
        var trustedInstaller = (SecurityIdentifier)new NTAccount("NT SERVICE", "TrustedInstaller")
            .Translate(typeof(SecurityIdentifier));
        var destructive = FileSystemRights.Delete | FileSystemRights.DeleteSubdirectoriesAndFiles |
            FileSystemRights.ChangePermissions | FileSystemRights.TakeOwnership;
        var current = new DirectoryInfo(path);
        var target = true;
        while (current is not null)
        {
            if (!current.Exists || (current.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new InvalidOperationException("The isolated directory path must exist without reparse points.");
            var security = current.GetAccessControl(AccessControlSections.Owner | AccessControlSections.Access);
            var owner = security.GetOwner(typeof(SecurityIdentifier));
            if (owner is not SecurityIdentifier ownerSid ||
                !(ownerSid.Equals(user) || ownerSid.Equals(system) ||
                    ownerSid.Equals(administrators) || ownerSid.Equals(trustedInstaller)))
                throw new UnauthorizedAccessException("The isolated directory path has an untrusted owner.");
            var rules = security.GetAccessRules(true, true, typeof(SecurityIdentifier));
            foreach (FileSystemAccessRule rule in rules)
            {
                if (rule.AccessControlType != AccessControlType.Allow ||
                    (rule.PropagationFlags & PropagationFlags.InheritOnly) != 0) continue;
                var sid = (SecurityIdentifier)rule.IdentityReference;
                if (sid.Equals(user) || sid.Equals(system) ||
                    sid.Equals(administrators) || sid.Equals(trustedInstaller)) continue;
                if (target || (rule.FileSystemRights & destructive) != 0)
                    throw new UnauthorizedAccessException("The isolated directory is not private.");
            }
            target = false;
            current = current.Parent;
        }
    }

    internal Task<ExperimentalActionDiagnostic> SendAsync(
        ulong actionId, byte key, int frames, CancellationToken token = default) =>
        _channel.SendAsync(actionId, key, frames, token);

    internal bool HasExited => _process.HasExited;
    internal string ObservedExecutablePath => _executablePath;
    internal string ObservedExecutableSha256 => _executableSha256;

    private void KillOwnedProcess()
    {
        if (!_process.HasExited) _process.Kill(entireProcessTree: true);
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        _channel.Dispose();
        try
        {
            KillOwnedProcess();
            await _process.WaitForExitAsync().WaitAsync(Deadline).ConfigureAwait(false);
        }
        finally
        {
            _process.Dispose();
        }
        _romCopy?.Dispose();
    }
}

internal sealed class ExperimentalRomCopy : IDisposable
{
    internal const int MaximumRomBytes = 8 * 1024 * 1024;

    private readonly FileStream _guard;

    private ExperimentalRomCopy(string path, string sha256, FileStream guard)
    {
        Path = path;
        Sha256 = sha256;
        _guard = guard;
    }

    internal string Path { get; }
    internal string Sha256 { get; }

    internal static async Task<ExperimentalRomCopy> CreateAsync(
        string sourcePath, string isolatedDirectory, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(sourcePath);
        ArgumentException.ThrowIfNullOrEmpty(isolatedDirectory);
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("The diagnostic ROM copy requires Windows.");

        ExperimentalDiagnosticHost.EnsurePrivateDirectory(isolatedDirectory);
        var copyPath = System.IO.Path.Combine(
            isolatedDirectory, $"PokemonRedRL-S29-{Guid.NewGuid():N}.gb");
        var created = false;
        FileStream? guard = null;
        try
        {
            string sourceSha256;
            await using (var source = new FileStream(
                sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (source.Length == 0) throw new InvalidDataException("The diagnostic ROM is empty.");
                if (source.Length > MaximumRomBytes)
                    throw new InvalidDataException("ROM exceeds the diagnostic size limit.");

                await using var destination = new FileStream(
                    copyPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                created = true;
                using var sourceHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                var buffer = new byte[65536];
                long total = 0;
                int count;
                while ((count = await source.ReadAsync(buffer, token).ConfigureAwait(false)) != 0)
                {
                    total += count;
                    if (total > MaximumRomBytes)
                        throw new InvalidDataException("ROM exceeds the diagnostic size limit.");
                    sourceHash.AppendData(buffer, 0, count);
                    await destination.WriteAsync(buffer.AsMemory(0, count), token).ConfigureAwait(false);
                }
                destination.Flush(flushToDisk: true);
                sourceSha256 = Convert.ToHexString(sourceHash.GetHashAndReset());
            }

            guard = new FileStream(copyPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            var copySha256 = Convert.ToHexString(
                await SHA256.HashDataAsync(guard, token).ConfigureAwait(false));
            if (!CryptographicOperations.FixedTimeEquals(
                    Convert.FromHexString(sourceSha256), Convert.FromHexString(copySha256)))
                throw new IOException("The isolated diagnostic ROM copy does not match the source bytes read.");
            guard.Position = 0;
            return new ExperimentalRomCopy(copyPath, copySha256, guard);
        }
        catch
        {
            guard?.Dispose();
            if (created) File.Delete(copyPath);
            throw;
        }
    }

    public void Dispose()
    {
        try
        {
            _guard.Dispose();
        }
        finally
        {
            File.Delete(Path);
        }
    }
}
