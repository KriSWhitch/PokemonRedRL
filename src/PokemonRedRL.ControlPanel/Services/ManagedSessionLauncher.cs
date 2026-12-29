using System.IO;
using PokemonRedRL.ControlPanel.Models;

namespace PokemonRedRL.ControlPanel.Services;

public sealed record ManagedSlotResult(int Index, int Port, ManagedEmulatorSession? Session, string? Error);

public static class ManagedSessionLauncher
{
    public static readonly TimeSpan SlotTimeout = TimeSpan.FromSeconds(30);

    public static string DefaultHostDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PokemonRedRL", "s23-host");

    /// <summary>
    /// Starts every slot of an enabled profile. Input errors fail the whole start; a slot failure
    /// is reported for that slot only. Cancellation stops the slots that were already started.
    /// </summary>
    public static async Task<IReadOnlyList<ManagedSlotResult>> StartAsync(ManagedStartupProfile profile,
        IProgress<(int Index, string Status)>? progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (!profile.Enabled)
            throw new ManagedStartupException("profile", "The startup profile is not enabled.");
        var results = new List<ManagedSlotResult>();
        try
        {
            var inputs = await Task.Run(() => ManagedSessionInputs.Capture(profile,
                string.IsNullOrWhiteSpace(profile.HostDirectory) ? DefaultHostDirectory : profile.HostDirectory),
                cancellationToken);
            var runDirectory = CreateRunDirectory(profile.RuntimeRoot);
            for (var index = 0; index < profile.SlotCount; index++)
            {
                var port = profile.BasePort + index;
                progress?.Report((index, "loading"));
                try
                {
                    var session = await ManagedEmulatorSession.StartAsync(inputs,
                        Path.Combine(runDirectory, $"slot-{index}"), index, port, SlotTimeout, cancellationToken);
                    results.Add(new(index, port, session, null));
                    progress?.Report((index, "ready"));
                }
                catch (ManagedStartupException error)
                {
                    results.Add(new(index, port, null, $"{error.Stage}: {error.Message}"));
                    progress?.Report((index, "failed"));
                }
            }
            return results;
        }
        catch
        {
            foreach (var result in results)
                if (result.Session is not null) await result.Session.DisposeAsync();
            throw;
        }
    }

    private static string CreateRunDirectory(string runtimeRoot)
    {
        try
        {
            if (!Path.IsPathFullyQualified(runtimeRoot) || runtimeRoot.StartsWith(@"\\", StringComparison.Ordinal))
                throw new ManagedStartupException("preparing", "The run directory must be a local absolute path.");
            var root = Path.GetFullPath(runtimeRoot);
            for (var directory = new DirectoryInfo(root); directory is not null; directory = directory.Parent)
            {
                if (directory.Exists && directory.Attributes.HasFlag(FileAttributes.ReparsePoint))
                    throw new ManagedStartupException("preparing", "The run directory must not use junctions or links.");
            }
            var run = Path.Combine(root, $"managed-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}");
            Directory.CreateDirectory(run);
            return run;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException
                                          or NotSupportedException)
        {
            throw new ManagedStartupException("preparing", $"Cannot create the run directory: {error.Message}");
        }
    }
}
