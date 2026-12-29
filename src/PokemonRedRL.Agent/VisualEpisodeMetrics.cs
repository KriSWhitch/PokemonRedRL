using PokemonRedRL.DAL.Models;

namespace PokemonRedRL.Agent;

public sealed record VisualEpisodeMetrics(
    string EvidenceStatus,
    IReadOnlyList<string> BadgeIds,
    IReadOnlyList<string> CandidateMilestoneIds,
    bool CandidateCompletionObserved,
    bool CompletionVerified,
    float ProgressRewardTotal,
    string NoveltyStatus,
    int TrainerStepCount,
    float? LastTrainingLoss);

public static class VisualEpisodeMetricsFactory
{
    public static VisualEpisodeMetrics Create(
        ProgressEvidenceResult evidence, int trainingSteps, float? lastTrainingLoss)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        if (trainingSteps < 0)
            throw new ArgumentOutOfRangeException(nameof(trainingSteps));
        if (lastTrainingLoss is { } loss && !float.IsFinite(loss))
            throw new ArgumentOutOfRangeException(nameof(lastTrainingLoss));

        var badges = Array.Empty<string>();
        var milestones = Array.Empty<string>();
        var candidateCompletion = false;
        var status = evidence.Outcome.ToString().ToLowerInvariant();
        if (evidence.Outcome == ProgressEvidenceOutcome.Available)
        {
            var facts = evidence.Sample?.Facts ??
                        throw new InvalidDataException("Available progress evidence has no facts.");
            status = "candidate-unqualified";
            badges = Enumerable.Range(0, 8)
                .Where(index => (facts.BadgesMask & (1 << index)) != 0)
                .Select(index => $"badge_{index + 1}")
                .ToArray();
            milestones = new[]
                {
                    facts.EventGotStarter ? "event_got_starter" : null,
                    facts.PostCreditsReturn ? "post_credits_return" : null
                }
                .Where(id => id is not null)
                .Select(id => id!)
                .ToArray();
            candidateCompletion = facts.PostCreditsReturn;
        }

        return new VisualEpisodeMetrics(
            status,
            badges,
            milestones,
            candidateCompletion,
            CompletionVerified: false,
            ProgressRewardTotal: 0f,
            NoveltyStatus: "disabled",
            trainingSteps,
            lastTrainingLoss);
    }
}
