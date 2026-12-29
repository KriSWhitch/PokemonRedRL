using System.IO;
using System.Security.Cryptography;

namespace PokemonRedRL.ControlPanel.Services;

public sealed class ManagedInputSnapshot
{
    private readonly byte[] _bytes;

    public int Length => _bytes.Length;
    public string Sha256 { get; }

    private ManagedInputSnapshot(byte[] bytes)
    {
        _bytes = bytes;
        Sha256 = Convert.ToHexString(SHA256.HashData(bytes));
    }

    public static ManagedInputSnapshot Capture(string path, int maximumBytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentOutOfRangeException.ThrowIfNegative(maximumBytes);
        using var source = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var length = source.Length;
        if (length > maximumBytes)
            throw new InvalidDataException("Selected input exceeds its size limit.");
        var bytes = new byte[checked((int)length)];
        source.ReadExactly(bytes);
        if (source.ReadByte() != -1)
            throw new InvalidDataException("Selected input changed while reading.");
        return new ManagedInputSnapshot(bytes);
    }

    /// <summary>Returns a copy with CRLF converted to LF, so checkout settings do not change script identity.</summary>
    public ManagedInputSnapshot WithLineFeeds()
    {
        var normalized = new List<byte>(_bytes.Length);
        for (var index = 0; index < _bytes.Length; index++)
        {
            if (_bytes[index] == '\r' && index + 1 < _bytes.Length && _bytes[index + 1] == '\n') continue;
            normalized.Add(_bytes[index]);
        }
        return new ManagedInputSnapshot(normalized.ToArray());
    }

    public void WriteTo(Stream destination)
    {
        ArgumentNullException.ThrowIfNull(destination);
        destination.Write(_bytes);
    }
}
