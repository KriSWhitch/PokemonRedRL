namespace PokemonRedRL.DAL.Models;

public sealed record ProgressEvidenceFacts(
    byte BadgesMask,
    byte HallOfFameTeamCount,
    bool EventGotStarter,
    bool EventGotPokedex,
    bool EventBeatChampionRival,
    bool PostCreditsReturn)
{
    public IReadOnlyList<string> GetCandidateAchievementIds()
    {
        var achievements = new List<string>();
        for (var index = 0; index < 8; index++)
            if ((BadgesMask & (1 << index)) != 0)
                achievements.Add($"badge_{index + 1}");
        if (EventGotStarter)
            achievements.Add("event_got_starter");
        if (PostCreditsReturn)
            achievements.Add("post_credits_return");
        return achievements;
    }
}

public sealed record ProgressEvidenceSample(
    string ProducerBuildId,
    string SourceId,
    ulong Generation,
    ulong Sequence,
    int RomSize,
    string RomSha256,
    string ReadMapId,
    ProgressEvidenceFacts Facts);

public abstract record ProgressEvidencePayload
{
    public sealed record Valid(ProgressEvidenceSample Sample) : ProgressEvidencePayload;
    public sealed record Unavailable(string Reason) : ProgressEvidencePayload;
    public sealed record Unsupported(string Reason) : ProgressEvidencePayload;
}

public enum ProgressEvidenceOutcome
{
    Available,
    Unavailable,
    Unsupported,
    Duplicate,
    Stale
}

public enum ProgressEvidenceContinuity
{
    Initial,
    Continuous,
    SourceChanged,
    GenerationChanged,
    SequenceGap
}

public sealed record ProgressEvidenceResult(
    ProgressEvidenceOutcome Outcome,
    ProgressEvidenceSample? Sample = null,
    string? Reason = null,
    ProgressEvidenceContinuity? Continuity = null);
