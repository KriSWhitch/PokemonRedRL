namespace PokemonRedRL.Models.Experience;

public sealed record QualifiedProgressObservation(
    string PlaythroughId,
    string RomSha256,
    string ReadMapId,
    string RewardCatalogVersion,
    string EvidenceSourceId,
    ulong EvidenceGeneration,
    ulong EvidenceSequence,
    IReadOnlyList<string> AchievementIds,
    bool IsContinuous);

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
        var done = observed.Contains(ProgressRewardCommitProtocol.CompletionAchievementId);

        if (currentLedger is null)
        {
            return new ProgressRewardEvaluation(
                CreateSnapshot(observation, version: 1, observed),
                [],
                0f,
                done,
                RequiresCommit: true,
                IsDuplicate: false);
        }

        var sameGeneration = currentLedger.LastEvidenceSourceId == observation.EvidenceSourceId
            && currentLedger.LastEvidenceGeneration == observation.EvidenceGeneration;
        if (sameGeneration && observation.EvidenceSequence == currentLedger.LastEvidenceSequence)
        {
            return new ProgressRewardEvaluation(
                currentLedger,
                [],
                0f,
                done,
                RequiresCommit: false,
                IsDuplicate: true);
        }
        if (sameGeneration && observation.EvidenceSequence < currentLedger.LastEvidenceSequence)
            throw new InvalidDataException("Progress evidence sequence is stale.");
        if (observation.IsContinuous && !sameGeneration)
            throw new InvalidDataException("Continuous progress evidence changed source or generation.");

        var previous = currentLedger.AchievementIds.ToHashSet(StringComparer.Ordinal);
        var newlyObserved = observed.Except(previous, StringComparer.Ordinal)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();
        var canAward = observation.IsContinuous && sameGeneration;
        var nextAchievements = previous.Union(observed, StringComparer.Ordinal)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();

        if (newlyObserved.Length == 0)
        {
            if (!sameGeneration)
            {
                return new ProgressRewardEvaluation(
                    CreateSnapshot(observation, currentLedger.Version + 1, nextAchievements),
                    [],
                    0f,
                    done,
                    RequiresCommit: true,
                    IsDuplicate: false);
            }

            return new ProgressRewardEvaluation(
                currentLedger,
                [],
                0f,
                done,
                RequiresCommit: false,
                IsDuplicate: false);
        }

        return new ProgressRewardEvaluation(
            CreateSnapshot(observation, currentLedger.Version + 1, nextAchievements),
            canAward ? newlyObserved : [],
            canAward ? newlyObserved.Length : 0f,
            done,
            RequiresCommit: true,
            IsDuplicate: false);
    }

    private static ProgressRewardLedgerSnapshot CreateSnapshot(
        QualifiedProgressObservation observation,
        long version,
        IEnumerable<string> achievements) =>
        new(
            observation.PlaythroughId,
            observation.RomSha256,
            observation.ReadMapId,
            observation.RewardCatalogVersion,
            version,
            achievements.OrderBy(id => id, StringComparer.Ordinal).ToArray(),
            BaselineEstablished: true,
            LastEvidenceSourceId: observation.EvidenceSourceId,
            LastEvidenceGeneration: observation.EvidenceGeneration,
            LastEvidenceSequence: observation.EvidenceSequence);

    private static void ValidateObservation(QualifiedProgressObservation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);
        if (!ProgressRewardCommitProtocol.IsSafeIdentifier(observation.PlaythroughId)
            || !ProgressRewardCommitProtocol.IsSafeIdentifier(observation.EvidenceSourceId)
            || observation.EvidenceGeneration == 0
            || observation.EvidenceSequence == 0
            || observation.AchievementIds is null
            || observation.AchievementIds.Count > 10
            || observation.AchievementIds.Distinct(StringComparer.Ordinal).Count()
                != observation.AchievementIds.Count
            || observation.AchievementIds.Any(id => !ProgressRewardCommitProtocol.IsSupportedAchievement(id))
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
    }
}
