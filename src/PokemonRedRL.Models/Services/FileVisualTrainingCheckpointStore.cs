using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using PokemonRedRL.Models.Configuration;
using PokemonRedRL.Models.Experience;
using PokemonRedRL.Models.Interfaces;

namespace PokemonRedRL.Models.Services;

public sealed class FileVisualTrainingCheckpointStore : IVisualTrainingCheckpointStore
{
    private static readonly byte[] Magic = "PRVS13CP"u8.ToArray();
    private const int MaximumFileBytes = 256 * 1024 * 1024;
    private const int MaximumSectionBytes = 64 * 1024 * 1024;
    private const int MaximumMetadataBytes = 1024 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };
    private readonly string _directory;

    public FileVisualTrainingCheckpointStore(RedisConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        _directory = Path.GetFullPath(config.CheckpointsDir);
    }

    public void Create(VisualTrainingCheckpointMetadata metadata, VisualTrainingCheckpointState state)
    {
        ValidateMetadata(metadata);
        ValidateState(state);
        WriteAtomically(metadata, state, overwrite: false);
    }

    public void Save(VisualTrainingCheckpointMetadata metadata, VisualTrainingCheckpointState state)
    {
        ValidateMetadata(metadata);
        ValidateState(state);
        _ = Load(metadata);
        WriteAtomically(metadata, state, overwrite: true);
    }

    public VisualTrainingCheckpoint Load(VisualTrainingCheckpointMetadata expectedMetadata)
    {
        ValidateMetadata(expectedMetadata);
        var path = GetPath(expectedMetadata.CheckpointId);
        RejectReparsePoint(path);
        var file = new FileInfo(path);
        if (!file.Exists)
            throw new FileNotFoundException("The selected visual training checkpoint does not exist.", path);
        if (file.Length > MaximumFileBytes)
            throw new InvalidDataException("Visual training checkpoint exceeds the maximum file size.");

        var checkpoint = Decode(File.ReadAllBytes(path));
        if (checkpoint.Metadata != expectedMetadata)
            throw new InvalidDataException("Visual training checkpoint metadata is incompatible.");
        return checkpoint;
    }

    private void WriteAtomically(
        VisualTrainingCheckpointMetadata metadata,
        VisualTrainingCheckpointState state,
        bool overwrite)
    {
        Directory.CreateDirectory(_directory);
        var destination = GetPath(metadata.CheckpointId);
        RejectReparsePoint(destination);
        if (overwrite)
        {
            var existing = Decode(ReadBoundedFile(destination));
            if (existing.Metadata != metadata)
                throw new InvalidDataException("Refusing to replace a checkpoint with a different identity.");
        }

        var temporary = Path.Combine(_directory, $".{metadata.CheckpointId}.{Guid.NewGuid():N}.tmp");
        try
        {
            var bytes = Encode(new VisualTrainingCheckpoint(
                metadata, DateTimeOffset.UtcNow, state));
            using (var stream = new FileStream(
                       temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                       64 * 1024, FileOptions.WriteThrough))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporary, destination, overwrite);
        }
        finally
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
    }

    private byte[] ReadBoundedFile(string path)
    {
        RejectReparsePoint(path);
        var file = new FileInfo(path);
        if (!file.Exists)
            throw new FileNotFoundException("The selected visual training checkpoint does not exist.", path);
        if (file.Length > MaximumFileBytes)
            throw new InvalidDataException("Visual training checkpoint exceeds the maximum file size.");
        return File.ReadAllBytes(path);
    }

    private string GetPath(string checkpointId)
    {
        if (!IsSafeCheckpointId(checkpointId))
            throw new InvalidDataException("Checkpoint ID must contain only letters, digits, hyphens, or underscores.");

        var directory = _directory.EndsWith(Path.DirectorySeparatorChar)
            ? _directory
            : _directory + Path.DirectorySeparatorChar;
        var path = Path.GetFullPath(Path.Combine(_directory, $"{checkpointId}.visual-checkpoint"));
        if (!path.StartsWith(directory, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Checkpoint path escaped the configured checkpoint directory.");
        return path;
    }

    private static void RejectReparsePoint(string path)
    {
        if (File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("Checkpoint files cannot be symbolic links or reparse points.");
    }

    private static bool IsSafeCheckpointId(string? checkpointId) =>
        !string.IsNullOrWhiteSpace(checkpointId)
        && checkpointId.Length <= 128
        && checkpointId.All(character =>
            character is >= 'a' and <= 'z'
            or >= 'A' and <= 'Z'
            or >= '0' and <= '9'
            or '_' or '-');

    private static void ValidateMetadata(VisualTrainingCheckpointMetadata metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        if (!IsSafeCheckpointId(metadata.CheckpointId)
            || metadata.AgentIndex < 0
            || metadata.FormatVersion != 1
            || metadata.ArchitectureId != "visual-poke-dqn.v1"
            || metadata.SchemaVersion != 1
            || metadata.ObservationVersion != 1
            || metadata.ActionSetVersion != 1
            || metadata.RewardContractVersion != "DisabledZero"
            || metadata.ReplayContractVersion != "s11-visual.v1"
            || metadata.RewardCatalogVersion != ProgressRewardCommitProtocol.RewardCatalogVersion
            || metadata.LedgerMode != "NotApplicable"
            || metadata.PlaythroughId is not null
            || metadata.RomSha256 is not null
            || metadata.ReadMapId is not null
            || metadata.LedgerVersion is not null
            || metadata.Device != "cpu"
            || string.IsNullOrWhiteSpace(metadata.TorchSharpVersion)
            || string.IsNullOrWhiteSpace(metadata.LibTorchVersion)
            || metadata.Optimizer != "Adam"
            || !double.IsFinite(metadata.LearningRate)
            || metadata.LearningRate <= 0
            || metadata.BatchSize < 1
            || !double.IsFinite(metadata.DiscountFactor)
            || metadata.DiscountFactor is < 0 or > 1
            || metadata.TargetSyncInterval < 1)
            throw new InvalidDataException("Visual training checkpoint has unsupported or malformed metadata.");
    }

    private static void ValidateState(VisualTrainingCheckpointState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var sections = new[]
        {
            state.ModelState, state.TargetModelState, state.OptimizerState, state.RandomGeneratorState
        };
        if (sections.Any(section => section is null || section.Length > MaximumSectionBytes)
            || state.TrainStepCount < 0
            || state.LastTrainingLoss is { } loss && !float.IsFinite(loss))
            throw new InvalidDataException("Visual training checkpoint contains an invalid state section.");
    }

    private static byte[] Encode(VisualTrainingCheckpoint checkpoint)
    {
        var metadata = JsonSerializer.SerializeToUtf8Bytes(
            new CheckpointHeader(checkpoint.Metadata, checkpoint.SavedAtUtc,
                checkpoint.State.TrainStepCount, checkpoint.State.LastTrainingLoss),
            JsonOptions);
        if (metadata.Length > MaximumMetadataBytes)
            throw new InvalidDataException("Visual training checkpoint metadata is too large.");

        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(Magic);
            writer.Write(metadata.Length);
            writer.Write(metadata);
            WriteSection(writer, checkpoint.State.ModelState);
            WriteSection(writer, checkpoint.State.TargetModelState);
            WriteSection(writer, checkpoint.State.OptimizerState);
            WriteSection(writer, checkpoint.State.RandomGeneratorState);
        }

        var content = stream.ToArray();
        var digest = SHA256.HashData(content);
        if (content.Length + digest.Length > MaximumFileBytes)
            throw new InvalidDataException("Visual training checkpoint exceeds the maximum file size.");
        return [.. content, .. digest];
    }

    private static VisualTrainingCheckpoint Decode(byte[] bytes)
    {
        if (bytes.Length < Magic.Length + sizeof(int) + 32 || bytes.Length > MaximumFileBytes)
            throw new InvalidDataException("Visual training checkpoint has an invalid size.");

        var content = bytes.AsSpan(0, bytes.Length - 32);
        var expectedDigest = bytes.AsSpan(bytes.Length - 32, 32);
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(content), expectedDigest))
            throw new InvalidDataException("Visual training checkpoint integrity check failed.");

        try
        {
            using var stream = new MemoryStream(content.ToArray(), writable: false);
            using var reader = new BinaryReader(stream);
            if (!reader.ReadBytes(Magic.Length).AsSpan().SequenceEqual(Magic))
                throw new InvalidDataException("Visual training checkpoint has an unknown file signature.");

            var metadataLength = reader.ReadInt32();
            if (metadataLength is < 1 or > MaximumMetadataBytes || metadataLength > stream.Length - stream.Position)
                throw new InvalidDataException("Visual training checkpoint metadata length is invalid.");
            var header = JsonSerializer.Deserialize<CheckpointHeader>(
                reader.ReadBytes(metadataLength), JsonOptions)
                ?? throw new InvalidDataException("Visual training checkpoint metadata is missing.");

            var model = ReadSection(reader);
            var target = ReadSection(reader);
            var optimizer = ReadSection(reader);
            var generator = ReadSection(reader);
            if (stream.Position != stream.Length)
                throw new InvalidDataException("Visual training checkpoint contains trailing data.");

            var state = new VisualTrainingCheckpointState(
                model, target, optimizer, generator,
                header.TrainStepCount, header.LastTrainingLoss);
            ValidateState(state);
            var checkpoint = new VisualTrainingCheckpoint(header.Metadata, header.SavedAtUtc, state);
            ValidateMetadata(checkpoint.Metadata);
            return checkpoint;
        }
        catch (EndOfStreamException error)
        {
            throw new InvalidDataException("Visual training checkpoint is truncated.", error);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("Visual training checkpoint metadata is malformed.", error);
        }
    }

    private static void WriteSection(BinaryWriter writer, byte[] section)
    {
        writer.Write(section.Length);
        writer.Write(section);
    }

    private static byte[] ReadSection(BinaryReader reader)
    {
        var length = reader.ReadInt32();
        if (length is < 0 or > MaximumSectionBytes || length > reader.BaseStream.Length - reader.BaseStream.Position)
            throw new InvalidDataException("Visual training checkpoint section length is invalid.");
        return reader.ReadBytes(length);
    }

    private sealed record CheckpointHeader(
        VisualTrainingCheckpointMetadata Metadata,
        DateTimeOffset SavedAtUtc,
        int TrainStepCount,
        float? LastTrainingLoss);
}
