using PokemonRedRL.DAL.Models;
using System.Text.Json.Serialization;

namespace PokemonRedRL.Models.Experience;

[method: JsonConstructor]
public sealed record QualifiedProgressObservation(
    string PlaythroughId,
    string RomSha256,
    string ReadMapId,
    string RewardCatalogVersion,
    string EvidenceSourceId,
    ulong EvidenceGeneration,
    ulong EvidenceSequence,
    IReadOnlyList<string> AchievementIds,
    bool IsContinuous)
{
    public ProgressEvidenceSample? Evidence { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? EvidenceSessionId { get; init; }

    public QualifiedProgressObservation(
        string PlaythroughId,
        string RomSha256,
        string ReadMapId,
        string RewardCatalogVersion,
        string EvidenceSourceId,
        ulong EvidenceGeneration,
        ulong EvidenceSequence,
        IReadOnlyList<string> AchievementIds,
        bool IsContinuous,
        ProgressEvidenceSample? Evidence = null,
        Guid? EvidenceSessionId = null)
        : this(PlaythroughId, RomSha256, ReadMapId, RewardCatalogVersion, EvidenceSourceId,
            EvidenceGeneration, EvidenceSequence, AchievementIds, IsContinuous)
    {
        this.Evidence = Evidence;
        this.EvidenceSessionId = EvidenceSessionId;
    }
}

public sealed record ProgressRewardEvaluation(
    ProgressRewardLedgerSnapshot NextLedger,
    IReadOnlyList<string> NewlyClaimedAchievementIds,
    float Reward,
    bool Done,
    bool RequiresCommit,
    bool IsDuplicate);

public sealed class ProgressRewardEvaluator
{
    public ProgressRewardEvaluation Evaluate(
        QualifiedProgressObservation observation,
        ProgressRewardLedgerSnapshot? currentLedger)
    {
        ValidateObservation(observation);
        if (currentLedger is not null)
            ValidateLedgerCompatibility(observation, currentLedger);

        var observed = observation.AchievementIds
            .ToHashSet(StringComparer.Ordinal);

        if (currentLedger is null)
        {
            if (observation.IsContinuous)
                throw new InvalidDataException("An initial progress observation cannot be continuous.");
            return new ProgressRewardEvaluation(
                CreateSnapshot(observation, version: 1, observed),
                [],
                0f,
                Done: false,
                RequiresCommit: true,
                IsDuplicate: false);
        }

        var sameSource = currentLedger.LastEvidenceSourceId == observation.EvidenceSourceId;
        if (sameSource && observation.EvidenceGeneration < currentLedger.LastEvidenceGeneration)
            throw new InvalidDataException("Progress evidence generation is stale.");

        var sameGeneration = sameSource
            && currentLedger.LastEvidenceGeneration == observation.EvidenceGeneration;
        if (sameGeneration && observation.EvidenceSequence == currentLedger.LastEvidenceSequence)
        {
            var last = currentLedger.LastObservation;
            if (last is null
                || last.Evidence != observation.Evidence
                || last.EvidenceSessionId != observation.EvidenceSessionId
                || last.IsContinuous != observation.IsContinuous
                || !observed.SetEquals(last.AchievementIds))
                throw new InvalidDataException("Duplicate progress evidence conflicts with the ledger.");

            return new ProgressRewardEvaluation(
                currentLedger,
                [],
                0f,
                Done: false,
                RequiresCommit: false,
                IsDuplicate: true);
        }
        if (sameSource && observation.EvidenceSequence <= currentLedger.LastEvidenceSequence)
            throw new InvalidDataException("Progress evidence sequence is stale.");
        if (observation.IsContinuous
            && currentLedger.LastObservation?.EvidenceSessionId != observation.EvidenceSessionId)
            throw new InvalidDataException("Historical progress evidence requires an unpaid baseline.");
        if (observation.IsContinuous && !sameGeneration)
            throw new InvalidDataException("Continuous progress evidence changed source or generation.");
        if (observation.IsContinuous
            && (currentLedger.LastEvidenceSequence == ulong.MaxValue
                || observation.EvidenceSequence != currentLedger.LastEvidenceSequence + 1))
            throw new InvalidDataException("Continuous progress evidence has a sequence gap.");

        var previous = currentLedger.AchievementIds.ToHashSet(StringComparer.Ordinal);
        var newlyObserved = observed.Except(previous, StringComparer.Ordinal)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();
        var canAward = observation.IsContinuous && sameGeneration;
        var nextAchievements = previous.Union(observed, StringComparer.Ordinal)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();

        return new ProgressRewardEvaluation(
            CreateSnapshot(observation, currentLedger.Version + 1, nextAchievements),
            canAward ? newlyObserved : [],
            canAward ? newlyObserved.Length : 0f,
            canAward && newlyObserved.Contains(ProgressRewardCommitProtocol.CompletionAchievementId),
            RequiresCommit: true,
            IsDuplicate: false);
    }

    private static ProgressRewardLedgerSnapshot CreateSnapshot(
        QualifiedProgressObservation observation,
        long version,
        IEnumerable<string> achievements)
    {
        return new ProgressRewardLedgerSnapshot(
            observation.PlaythroughId,
            observation.RomSha256,
            observation.ReadMapId,
            observation.RewardCatalogVersion,
            version,
            achievements.OrderBy(id => id, StringComparer.Ordinal).ToArray(),
            BaselineEstablished: true)
        {
            LastEvidenceSourceId = observation.EvidenceSourceId,
            LastEvidenceGeneration = observation.EvidenceGeneration,
            LastEvidenceSequence = observation.EvidenceSequence,
            LastObservation = observation with
            {
                AchievementIds = observation.AchievementIds.OrderBy(id => id, StringComparer.Ordinal).ToArray()
            }
        };
    }

    private static void ValidateObservation(QualifiedProgressObservation observation, bool allowLegacySession = false)
    {
        ArgumentNullException.ThrowIfNull(observation);
        if (!ProgressRewardCommitProtocol.IsSafeIdentifier(observation.PlaythroughId)
            || !ProgressRewardCommitProtocol.IsSafeIdentifier(observation.EvidenceSourceId)
            || observation.EvidenceGeneration == 0
            || observation.EvidenceSequence == 0
            || observation.EvidenceSessionId == Guid.Empty
            || (!allowLegacySession && observation.EvidenceSessionId is null)
            || observation.AchievementIds is null
            || observation.AchievementIds.Count > 10
            || observation.AchievementIds.Distinct(StringComparer.Ordinal).Count()
                != observation.AchievementIds.Count
            || observation.AchievementIds.Any(id => !ProgressRewardCommitProtocol.IsSupportedAchievement(id))
            || observation.Evidence is not { } sample
            || string.IsNullOrWhiteSpace(sample.ProducerBuildId)
            || sample.ProducerBuildId.Length > 256
            || sample.Facts is null
            || sample.SourceId != observation.EvidenceSourceId
            || sample.Generation != observation.EvidenceGeneration
            || sample.Sequence != observation.EvidenceSequence
            || sample.RomSize != 1_048_576
            || sample.RomSha256 != observation.RomSha256
            || sample.ReadMapId != observation.ReadMapId
            || !observation.AchievementIds.ToHashSet(StringComparer.Ordinal)
                .SetEquals(sample.Facts.GetCandidateAchievementIds())
            || observation.RomSha256 != ProgressRewardCommitProtocol.RomSha256
            || observation.ReadMapId != ProgressRewardCommitProtocol.ReadMapId
            || observation.RewardCatalogVersion != ProgressRewardCommitProtocol.RewardCatalogVersion)
            throw new InvalidDataException("Progress observation is unsupported or malformed.");
    }

    private static void ValidateLedgerCompatibility(
        QualifiedProgressObservation observation,
        ProgressRewardLedgerSnapshot ledger)
    {
        if (!ledger.BaselineEstablished
            || ledger.Version < 1
            || ledger.AchievementIds is null
            || ledger.AchievementIds.Count > 10
            || ledger.AchievementIds.Distinct(StringComparer.Ordinal).Count() != ledger.AchievementIds.Count
            || ledger.AchievementIds.Any(id => !ProgressRewardCommitProtocol.IsSupportedAchievement(id))
            || ledger.PlaythroughId != observation.PlaythroughId
            || ledger.RomSha256 != observation.RomSha256
            || ledger.ReadMapId != observation.ReadMapId
            || ledger.RewardCatalogVersion != observation.RewardCatalogVersion)
            throw new InvalidDataException("Progress reward ledger is incompatible with the qualified observation.");
        ValidateStoredObservation(ledger);
    }

    internal static void ValidateStoredObservation(ProgressRewardLedgerSnapshot ledger)
    {
        if (ledger.LastObservation is not { } last)
            return;

        ValidateObservation(last, allowLegacySession: true);
        if (last.PlaythroughId != ledger.PlaythroughId
            || last.RomSha256 != ledger.RomSha256
            || last.ReadMapId != ledger.ReadMapId
            || last.RewardCatalogVersion != ledger.RewardCatalogVersion
            || last.EvidenceSourceId != ledger.LastEvidenceSourceId
            || last.EvidenceGeneration != ledger.LastEvidenceGeneration
            || last.EvidenceSequence != ledger.LastEvidenceSequence
            || ledger.AchievementIds is null
            || !ledger.AchievementIds.SequenceEqual(
                ledger.AchievementIds.OrderBy(id => id, StringComparer.Ordinal), StringComparer.Ordinal)
            || !last.AchievementIds.SequenceEqual(
                last.AchievementIds.OrderBy(id => id, StringComparer.Ordinal), StringComparer.Ordinal)
            || last.AchievementIds.Any(id => !ledger.AchievementIds.Contains(id, StringComparer.Ordinal)))
            throw new InvalidDataException("Stored progress observation does not match the ledger.");
    }
}
