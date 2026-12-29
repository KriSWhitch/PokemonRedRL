using System.IO;
using System.Security.Cryptography;
using PokemonRedRL.ControlPanel.Models;

namespace PokemonRedRL.ControlPanel.Services;

public sealed record ManagedFile(string RelativePath, ManagedInputSnapshot Snapshot, bool Locked);

/// <summary>
/// One immutable capture of the host bundle, reviewed scripts and selected data, so every slot of
/// a start receives identical bytes and the originals are only ever read.
/// </summary>
public sealed class ManagedSessionInputs
{
    public const string HostExecutable = @"bin\s23-managed-host.exe";
    public const string HostLua = @"bin\lua54.dll";
    public const string Bridge = @"scripts\mgba_socket.lua";
    public const string Rom = @"data\rom.gb";
    public const string State = @"data\state.ss1";
    public const string Save = @"data\save.sav";

    private const int MaximumScriptBytes = 1024 * 1024;
    private const int MaximumBinaryBytes = 64 * 1024 * 1024;

    // SHA-256 of the reproducible tools\s23-native\Build-ManagedHost.ps1 outputs.
    private static readonly (string Source, string Target, string Sha256)[] HostFiles =
    [
        ("s23-managed-host.exe", HostExecutable, "5CBAE4A90BDD7A3AB4585589EBF367D4FD099195E33733740049052CCE9739C8"),
        ("lua54.dll", HostLua, "CD5DAA23B57D44C836A5BA1CFFAF29A428B1C9BFCF0AC4184FEEE33939BCC4B7")
    ];

    // The bridge and every module it can require. Text hashes are over LF line endings.
    private const string BridgeSha256 = "412F613B7C451E17640D99E19BF83156F7DA820336BDDB9BE43795BF7F3B2B5B";
    private static readonly (string Path, string Sha256)[] BridgeDependencies =
    [
        (@"lua\socket.lua", "A92AE132CE092DC5B8E164CCBC7C737F987B8BBBD481B531DB9B64D6C2BE4E11"),
        (@"lua\lunajson.lua", "86DAD283B5D0E038244EC28E4329F9A9E8D9A3EAD2C80D2BC72D2B089A6DA309"),
        (@"lua\lunajson\decoder.lua", "5257C567492E7C0203AE1A463313FCE6B8D082DB093A4AA841CCEC8DEC164546"),
        (@"lua\lunajson\encoder.lua", "0399135BD58597F224B922F92CBED917957B0657AD14FEA4E16C980B9C1B93D6"),
        (@"lua\lunajson\sax.lua", "E3C2CC1FBA0086D5E873A7AC4C27F5A4134BCD1BA61FFC339AAF50CB7541157D"),
        (@"lua\socket\core.dll", "75128A63668432E47537B1834249012B38E2CD1146F5BD3697B674C209C1ED9A")
    ];

    public IReadOnlyList<ManagedFile> Files { get; }

    private ManagedSessionInputs(IReadOnlyList<ManagedFile> files) => Files = files;

    public bool Has(string relativePath) => Files.Any(file => file.RelativePath == relativePath);

    public static ManagedSessionInputs Capture(ManagedStartupProfile profile, string hostDirectory)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var files = new List<ManagedFile>();
        foreach (var (source, target, sha256) in HostFiles)
        {
            var snapshot = Read(Path.Combine(hostDirectory, source), MaximumBinaryBytes, "host");
            Require(snapshot, sha256, $"Host file {source} is not the reviewed build.");
            files.Add(new(target, snapshot, true));
        }

        if (profile.ScriptPaths.Count != 1)
            throw new ManagedStartupException("inputs", "Select exactly the reviewed mgba_socket.lua bridge script.");
        var bridgePath = Path.GetFullPath(profile.ScriptPaths[0]);
        var bridge = ReadText(bridgePath);
        Require(bridge, BridgeSha256, "The selected script is not the reviewed bridge version.");
        files.Add(new(Bridge, bridge, true));

        var libraryRoot = Path.GetDirectoryName(Path.GetDirectoryName(bridgePath))
            ?? throw new ManagedStartupException("inputs", "The bridge script has no library directory.");
        foreach (var (path, sha256) in BridgeDependencies)
        {
            var source = Path.Combine(libraryRoot, path);
            var snapshot = path.EndsWith(".lua", StringComparison.Ordinal)
                ? ReadText(source)
                : Read(source, MaximumBinaryBytes, "dependency");
            Require(snapshot, sha256, $"Bridge dependency {path} is not the reviewed version.");
            files.Add(new(path, snapshot, true));
        }

        var rom = Read(profile.RomPath, 8 * 1024 * 1024, "ROM");
        files.Add(new(Rom, rom, true));
        if (profile.StatePath is not null)
            files.Add(new(State, Read(profile.StatePath, 4 * 1024 * 1024, "State"), true));
        if (profile.BatterySavePath is not null)
        {
            var save = Read(profile.BatterySavePath, 32816, "battery save");
            if (save.Length < 32768)
                throw new ManagedStartupException("inputs", "The battery save is shorter than 32 KiB.");
            files.Add(new(Save, save, false));
        }
        return new ManagedSessionInputs(files);
    }

    private static void Require(ManagedInputSnapshot snapshot, string sha256, string message)
    {
        if (!string.Equals(snapshot.Sha256, sha256, StringComparison.Ordinal))
            throw new ManagedStartupException("inputs", message);
    }

    private static ManagedInputSnapshot Read(string path, int maximumBytes, string what)
    {
        try
        {
            return ManagedInputSnapshot.Capture(path, maximumBytes);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException
                                          or ArgumentException or NotSupportedException)
        {
            throw new ManagedStartupException("inputs", $"Cannot read the selected {what}: {error.Message}");
        }
    }

    private static ManagedInputSnapshot ReadText(string path) =>
        Read(path, MaximumScriptBytes, "script").WithLineFeeds();
}

public sealed class ManagedStartupException(string stage, string message) : Exception(message)
{
    public string Stage { get; } = stage;
}
