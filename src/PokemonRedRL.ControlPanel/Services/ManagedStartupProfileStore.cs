using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using PokemonRedRL.ControlPanel.Models;

namespace PokemonRedRL.ControlPanel.Services;

public static class ManagedStartupProfileStore
{
    private const int MaximumProfileBytes = 65536;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    public static ManagedStartupProfile Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length > MaximumProfileBytes)
            throw new InvalidDataException("Startup profile exceeds the size limit.");
        var data = new byte[checked((int)stream.Length)];
        stream.ReadExactly(data);
        if (stream.ReadByte() != -1)
            throw new InvalidDataException("Startup profile changed while reading.");
        return Parse(data);
    }

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PokemonRedRL",
        "managed-startup.json");

    /// <summary>Atomically replaces the operator's profile, keeping the previous one as <c>.bak</c>.</summary>
    public static void Save(string path, ManagedStartupProfile profile)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var full = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        if (!File.Exists(full))
        {
            SaveNew(full, profile);
            return;
        }
        var next = full + "." + Guid.NewGuid().ToString("N") + ".next";
        SaveNew(next, profile);
        try
        {
            File.Replace(next, full, full + ".bak");
        }
        finally
        {
            if (File.Exists(next)) File.Delete(next);
        }
    }

    public static void SaveNew(string path, ManagedStartupProfile profile)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(profile);
        var data = JsonSerializer.SerializeToUtf8Bytes(profile, JsonOptions);
        if (data.Length > MaximumProfileBytes)
            throw new InvalidDataException("Startup profile exceeds the size limit.");
        _ = Parse(data);

        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        var createdTemporary = false;
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                createdTemporary = true;
                stream.Write(data);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, path, overwrite: false);
            createdTemporary = false;
        }
        finally
        {
            if (createdTemporary && File.Exists(temporary)) File.Delete(temporary);
        }
    }

    private static ManagedStartupProfile Parse(ReadOnlySpan<byte> data)
    {
        using var document = JsonDocument.Parse(data.ToArray());
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Startup profile must be an object.");
        var properties = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in document.RootElement.EnumerateObject())
        {
            if (!properties.Add(property.Name))
                throw new InvalidDataException($"Duplicate startup profile field: {property.Name}.");
        }
        var profile = JsonSerializer.Deserialize<ManagedStartupProfile>(data, JsonOptions)
            ?? throw new InvalidDataException("Startup profile cannot be null.");
        if (profile.Version != 1)
            throw new InvalidDataException("Unsupported startup profile version.");
        if (profile.SlotCount is < 1 or > 50 || profile.BasePort is < 1 or > 65535 ||
            (long)profile.BasePort + profile.SlotCount - 1 > 65535)
            throw new InvalidDataException("Invalid startup profile slot count or port range.");
        if (profile.ScriptPaths is null ||
            profile.ScriptPaths.Any(string.IsNullOrWhiteSpace) ||
            profile.ScriptPaths.Distinct(StringComparer.OrdinalIgnoreCase).Count() != profile.ScriptPaths.Count)
            throw new InvalidDataException("Invalid or duplicate startup profile script paths.");
        if (profile.Enabled &&
            (string.IsNullOrWhiteSpace(profile.RomPath) || string.IsNullOrWhiteSpace(profile.RuntimeRoot) ||
             profile.ScriptPaths.Count == 0 ||
             (profile.StatePath is not null && string.IsNullOrWhiteSpace(profile.StatePath)) ||
             (profile.BatterySavePath is not null && string.IsNullOrWhiteSpace(profile.BatterySavePath))))
            throw new InvalidDataException("Enabled startup profile is missing required selections.");
        return profile;
    }
}
