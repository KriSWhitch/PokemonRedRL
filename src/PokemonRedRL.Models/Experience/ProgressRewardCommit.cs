using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MessagePack;

namespace PokemonRedRL.Models.Experience;

public sealed record ProgressRewardLedgerSnapshot(
    string PlaythroughId,
    string RomSha256,
    string ReadMapId,
    string RewardCatalogVersion,
    long Version,
    IReadOnlyList<string> AchievementIds,
    bool BaselineEstablished,
    string LastEvidenceSourceId = "",
    ulong LastEvidenceGeneration = 0,
    ulong LastEvidenceSequence = 0);

public sealed record ProgressRewardCommitRequest(
    ProgressRewardLedgerSnapshot? ExpectedLedger,
    ProgressRewardLedgerSnapshot NextLedger,
    string EvidenceSourceId,
    ulong EvidenceGeneration,
    ulong EvidenceSequence,
    ModelExperience Experience);

public enum ProgressRewardCommitStatus
{
    Committed,
    AlreadyCommitted,
    Conflict
}

public sealed record ProgressRewardCommitResult(string CommitId, ProgressRewardCommitStatus Status);

public sealed class ProgressRewardCommitUncertainException : Exception
{
    public string CommitId { get; }

    public ProgressRewardCommitUncertainException(string commitId, Exception? innerException = null)
        : base($"Progress reward commit '{commitId}' could not be reconciled safely.", innerException)
    {
        CommitId = commitId;
    }
}

[MessagePackObject]
public sealed class ProgressRewardCommitRecord
{
    [Key(0)] public string CommitId { get; set; } = "";
    [Key(1)] public string PlaythroughId { get; set; } = "";
    [Key(2)] public string EvidenceSourceId { get; set; } = "";
    [Key(3)] public ulong EvidenceGeneration { get; set; }
    [Key(4)] public ulong EvidenceSequence { get; set; }
    [Key(5)] public long LedgerVersion { get; set; }
    [Key(6)] public byte[] ExperiencePayload { get; set; } = [];
}

public static class ProgressRewardCommitProtocol
{
    public const string RewardCatalogVersion = "pokemon-red-progress-v1";
    public const string RomSha256 = "5ca7ba01642a3b27b0cc0b5349b52792795b62d3ed977e98a09390659af96b7b";
    public const string ReadMapId = "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1";
    public const string CompletionAchievementId = "post_credits_return";

    public static string CreateCommitId(ProgressRewardCommitRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return CreateCommitId(
            request.NextLedger.PlaythroughId,
            request.EvidenceSourceId,
            request.EvidenceGeneration,
            request.EvidenceSequence);
    }

    public static string CreateCommitId(
        string playthroughId,
        string evidenceSourceId,
        ulong evidenceGeneration,
        ulong evidenceSequence)
    {
        var identity = string.Join(
            '\n',
            playthroughId,
            evidenceSourceId,
            evidenceGeneration.ToString(System.Globalization.CultureInfo.InvariantCulture),
            evidenceSequence.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
    }

    public static string CreateLedgerKey(string playthroughId, string keyPrefix = "")
    {
        if (!IsSafeIdentifier(playthroughId))
            throw new InvalidDataException("Playthrough ID is missing or malformed.");
        if (!IsSafeKeyPrefix(keyPrefix))
            throw new InvalidDataException("Progress reward Redis key prefix is malformed.");

        return $"{keyPrefix}progress:ledger:{playthroughId}";
    }

    public static string SerializeLedger(ProgressRewardLedgerSnapshot snapshot) =>
        JsonSerializer.Serialize(snapshot);

    public static ModelExperience CreateCommittedExperience(
        ProgressRewardCommitRequest request,
        string commitId)
    {
        var idBytes = SHA256.HashData(Encoding.UTF8.GetBytes(commitId));
        var id = new Guid(idBytes.AsSpan(0, 16));
        if (id == Guid.Empty) id = new Guid("00000000-0000-0000-0000-000000000001");

        return new ModelExperience
        {
            Id = id,
            Weight = request.Experience.Weight,
            StateBytes = request.Experience.StateBytes.ToArray(),
            Action = request.Experience.Action,
            Reward = request.Experience.Reward,
            NextStateBytes = request.Experience.NextStateBytes.ToArray(),
            Done = request.Experience.Done,
            RewardContractVersion = RewardContractVersion.QualifiedProgressV1
        };
    }

    public static void Validate(ProgressRewardCommitRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.NextLedger);
        ArgumentNullException.ThrowIfNull(request.Experience);

        var next = request.NextLedger;
        if (!IsSafeIdentifier(next.PlaythroughId)
            || !IsSafeIdentifier(request.EvidenceSourceId)
            || request.EvidenceGeneration == 0
            || request.EvidenceSequence == 0
            || next.LastEvidenceSourceId != request.EvidenceSourceId
            || next.LastEvidenceGeneration != request.EvidenceGeneration
            || next.LastEvidenceSequence != request.EvidenceSequence)
            throw new InvalidDataException("Progress reward commit identity is missing or malformed.");

        if (!string.Equals(next.RomSha256, RomSha256, StringComparison.Ordinal)
            || !string.Equals(next.ReadMapId, ReadMapId, StringComparison.Ordinal)
            || !string.Equals(next.RewardCatalogVersion, RewardCatalogVersion, StringComparison.Ordinal))
            throw new InvalidDataException("Progress reward commit uses an unsupported ROM, read-map, or catalog.");

        if (!next.BaselineEstablished
            || next.Version < 1
            || !HasValidAchievements(next.AchievementIds))
            throw new InvalidDataException("Progress reward ledger snapshot is invalid.");

        var expectedVersion = request.ExpectedLedger?.Version ?? 0;
        if (next.Version != expectedVersion + 1)
            throw new InvalidDataException("Progress reward ledger version must advance exactly once.");

        if (request.ExpectedLedger is { } expected)
        {
            if (!expected.BaselineEstablished
                || expected.Version < 1
                || !HasValidAchievements(expected.AchievementIds)
                || expected.PlaythroughId != next.PlaythroughId
                || expected.RomSha256 != next.RomSha256
                || expected.ReadMapId != next.ReadMapId
                || expected.RewardCatalogVersion != next.RewardCatalogVersion
                || expected.AchievementIds.Any(id => !next.AchievementIds.Contains(id, StringComparer.Ordinal)))
                throw new InvalidDataException("Progress reward ledger metadata or claims are incompatible.");
        }

        var newlyClaimed = request.ExpectedLedger is null
            ? 0
            : next.AchievementIds.Count(id =>
                !request.ExpectedLedger.AchievementIds.Contains(id, StringComparer.Ordinal));
        var experience = request.Experience;
        if (experience.RewardContractVersion != RewardContractVersion.QualifiedProgressV1
            || !float.IsFinite(experience.Reward)
            || (request.ExpectedLedger is null && experience.Reward != 0f)
            || (request.ExpectedLedger is not null
                && experience.Reward != 0f
                && experience.Reward != newlyClaimed)
            || (experience.Done
                && !next.AchievementIds.Contains(CompletionAchievementId, StringComparer.Ordinal))
            || !float.IsFinite(experience.Weight)
            || experience.Weight <= 0f
            || experience.StateBytes is null
            || experience.NextStateBytes is null)
            throw new InvalidDataException("Progress experience does not match the validated ledger transition.");
    }

    public static bool IsSupportedAchievement(string id) =>
        id == "event_got_starter"
        || id == CompletionAchievementId
        || Enumerable.Range(1, 8).Any(index => id == $"badge_{index}");

    public static bool IsSafeIdentifier(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && value.Length <= 128
        && value.All(character =>
            character is >= 'a' and <= 'z'
            or >= 'A' and <= 'Z'
            or >= '0' and <= '9'
            or '_' or '-');

    public static bool IsSafeKeyPrefix(string? value) =>
        value is not null
        && value.All(character =>
            character is >= 'a' and <= 'z'
            or >= 'A' and <= 'Z'
            or >= '0' and <= '9'
            or '_' or '-' or ':');

    private static bool HasValidAchievements(IReadOnlyList<string>? achievements) =>
        achievements is not null
        && achievements.Count <= 10
        && achievements.Distinct(StringComparer.Ordinal).Count() == achievements.Count
        && achievements.All(IsSupportedAchievement);
}
