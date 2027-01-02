using MessagePack;
using System.Text.Json;
using PokemonRedRL.Core.Services;
using PokemonRedRL.DAL.Models;
using PokemonRedRL.Models.Experience;
using Xunit;

namespace PokemonRedRL.Vision.Tests;

public sealed class ProgressRewardSafetyTests
{
    private static readonly Guid TestSessionId = new("11111111-1111-1111-1111-111111111111");

    [Fact]
    public void LegacyGameStateSignalsNeverProduceProgressReward()
    {
        var calculator = new RewardCalculatorService();

        Assert.Equal(0f, calculator.CalculateReward(new GameState { MapId = 1, X = 1, Y = 1 }, true));
        Assert.Equal(0f, calculator.CalculateReward(new GameState { Badges = 1 }, false));
        Assert.Equal(0f, calculator.CalculateReward(new GameState { Money = 10_000 }, false));
        Assert.Equal(0f, calculator.CalculateReward(new GameState { PartyLevels = [10, 20] }, false));
        Assert.Equal(0f, calculator.CalculateReward(
            new GameState { BattleWon = true, InTrainerBattle = true }, false));
    }

    [Fact]
    public void LegacyReplayWithoutRewardVersionDeserializesAsUnknownAndIsNotTrainable()
    {
        var legacy = new LegacyModelExperience
        {
            Id = Guid.NewGuid(),
            Weight = 1,
            StateBytes = [],
            Action = 0,
            Reward = 1,
            NextStateBytes = [],
            Done = true
        };

        var serialized = MessagePackSerializer.Serialize(legacy);
        var restored = MessagePackSerializer.Deserialize<ModelExperience>(serialized);

        Assert.Equal(RewardContractVersion.Unknown, restored.RewardContractVersion);
        Assert.False(TrainingExperiencePolicy.IsEligible(restored));
    }

    [Fact]
    public void OrdinaryTrainingAcceptsOnlyExplicitDisabledZeroExperiences()
    {
        var disabledZero = new ModelExperience
        {
            RewardContractVersion = RewardContractVersion.DisabledZero,
            Reward = 0,
            Done = false
        };
        var invalidDisabledZero = new ModelExperience
        {
            RewardContractVersion = RewardContractVersion.DisabledZero,
            Reward = 1,
            Done = false
        };
        var terminalDisabledZero = new ModelExperience
        {
            RewardContractVersion = RewardContractVersion.DisabledZero,
            Reward = 0,
            Done = true
        };
        var qualified = new ModelExperience
        {
            RewardContractVersion = RewardContractVersion.QualifiedProgressV1,
            Reward = 1,
            Done = true
        };

        Assert.True(TrainingExperiencePolicy.IsEligible(disabledZero));
        Assert.False(TrainingExperiencePolicy.IsEligible(invalidDisabledZero));
        Assert.False(TrainingExperiencePolicy.IsEligible(terminalDisabledZero));
        Assert.False(TrainingExperiencePolicy.IsEligible(qualified));
        Assert.Equal(new[] { disabledZero }, TrainingExperiencePolicy.FilterForTraining(
            [disabledZero, invalidDisabledZero, terminalDisabledZero, qualified]));
    }

    [Fact]
    public void RewardEvaluatorUsesUnpaidBaselineAndPaysEachQualifiedAchievementOnce()
    {
        var evaluator = new ProgressRewardEvaluator();
        var baseline = evaluator.Evaluate(CreateQualifiedObservation(1, [], isContinuous: false), null);
        var next = evaluator.Evaluate(
            CreateQualifiedObservation(2, ["badge_1", "event_got_starter"], isContinuous: true),
            baseline.NextLedger);
        var duplicate = evaluator.Evaluate(
            CreateQualifiedObservation(2, ["badge_1", "event_got_starter"], isContinuous: true),
            next.NextLedger);

        Assert.Equal(0f, baseline.Reward);
        Assert.Empty(baseline.NewlyClaimedAchievementIds);
        Assert.True(baseline.RequiresCommit);
        Assert.Equal(2f, next.Reward);
        Assert.False(next.Done);
        Assert.Equal(2, next.NewlyClaimedAchievementIds.Count);
        Assert.True(duplicate.IsDuplicate);
        Assert.Equal(0f, duplicate.Reward);
        Assert.False(duplicate.RequiresCommit);
    }

    [Fact]
    public void RewardEvaluatorCapsTenDistinctAchievementsAndDoesNotInferCompletionFromBadges()
    {
        var evaluator = new ProgressRewardEvaluator();
        var baseline = evaluator.Evaluate(CreateQualifiedObservation(1, [], isContinuous: false), null);
        var allBadges = Enumerable.Range(1, 8).Select(index => $"badge_{index}").ToArray();
        var badgeResult = evaluator.Evaluate(
            CreateQualifiedObservation(2, allBadges, isContinuous: true),
            baseline.NextLedger);
        var allAchievements = allBadges.Concat(["event_got_starter", "post_credits_return"]).ToArray();
        var finalResult = evaluator.Evaluate(
            CreateQualifiedObservation(3, allAchievements, isContinuous: true),
            badgeResult.NextLedger);

        Assert.Equal(8f, badgeResult.Reward);
        Assert.False(badgeResult.Done);
        Assert.Equal(2f, finalResult.Reward);
        Assert.True(finalResult.Done);
        Assert.Equal(10, finalResult.NextLedger.AchievementIds.Count);
    }

    [Fact]
    public void RewardEvaluatorMarksNewProgressAsBaselineAfterDiscontinuity()
    {
        var evaluator = new ProgressRewardEvaluator();
        var baseline = evaluator.Evaluate(CreateQualifiedObservation(1, [], isContinuous: false), null);
        var discontinuous = evaluator.Evaluate(
            CreateQualifiedObservation(2, ["badge_1"], isContinuous: false),
            baseline.NextLedger);
        var resumed = evaluator.Evaluate(
            CreateQualifiedObservation(3, ["badge_1"], isContinuous: true),
            discontinuous.NextLedger);

        Assert.Equal(0f, discontinuous.Reward);
        Assert.True(discontinuous.RequiresCommit);
        Assert.Equal(0f, resumed.Reward);
        Assert.Empty(resumed.NewlyClaimedAchievementIds);
    }

    [Fact]
    public void RewardEvaluatorDoesNotTerminateForBaselineOrDiscontinuousCompletion()
    {
        var evaluator = new ProgressRewardEvaluator();
        var completedBaseline = evaluator.Evaluate(
            CreateQualifiedObservation(1, ["post_credits_return"], isContinuous: false), null);
        var afterBaseline = evaluator.Evaluate(
            CreateQualifiedObservation(2, ["post_credits_return"], isContinuous: true),
            completedBaseline.NextLedger);
        var emptyBaseline = evaluator.Evaluate(
            CreateQualifiedObservation(1, [], isContinuous: false), null);
        var interrupted = evaluator.Evaluate(
            CreateQualifiedObservation(2, ["post_credits_return"], isContinuous: false),
            emptyBaseline.NextLedger);
        var afterInterrupt = evaluator.Evaluate(
            CreateQualifiedObservation(3, ["post_credits_return"], isContinuous: true),
            interrupted.NextLedger);

        Assert.False(completedBaseline.Done);
        Assert.False(afterBaseline.Done);
        Assert.False(interrupted.Done);
        Assert.False(afterInterrupt.Done);
        Assert.Equal(0f, interrupted.Reward);
    }

    [Fact]
    public void RewardEvaluatorTerminatesOnlyForNewContinuousCompletion()
    {
        var evaluator = new ProgressRewardEvaluator();
        var baseline = evaluator.Evaluate(CreateQualifiedObservation(1, [], isContinuous: false), null);
        var completion = CreateQualifiedObservation(2, ["post_credits_return"], isContinuous: true);
        var earned = evaluator.Evaluate(completion, baseline.NextLedger);
        var duplicate = evaluator.Evaluate(completion, earned.NextLedger);
        var repeated = evaluator.Evaluate(
            CreateQualifiedObservation(3, ["post_credits_return"], isContinuous: true),
            earned.NextLedger);

        Assert.True(earned.Done);
        Assert.Equal(1f, earned.Reward);
        Assert.False(duplicate.Done);
        Assert.False(repeated.Done);
        Assert.Equal(0f, repeated.Reward);
    }

    [Fact]
    public void RewardEvaluatorRejectsEvidenceOlderThanAnUnchangedObservation()
    {
        var evaluator = new ProgressRewardEvaluator();
        var baseline = evaluator.Evaluate(CreateQualifiedObservation(1, [], isContinuous: false), null);
        var unchanged = evaluator.Evaluate(
            CreateQualifiedObservation(5, [], isContinuous: false), baseline.NextLedger);

        Assert.True(unchanged.RequiresCommit);
        Assert.Equal((ulong)5, unchanged.NextLedger.LastEvidenceSequence);
        Assert.Throws<InvalidDataException>(() => evaluator.Evaluate(
            CreateQualifiedObservation(3, ["badge_1"], isContinuous: true), unchanged.NextLedger));
    }

    [Fact]
    public void RewardEvaluatorRejectsDuplicateSequenceWithUnseenAchievement()
    {
        var evaluator = new ProgressRewardEvaluator();
        var baseline = evaluator.Evaluate(CreateQualifiedObservation(1, [], isContinuous: false), null);
        var first = evaluator.Evaluate(
            CreateQualifiedObservation(2, ["badge_1"], isContinuous: true), baseline.NextLedger);

        Assert.Throws<InvalidDataException>(() => evaluator.Evaluate(
            CreateQualifiedObservation(2, ["badge_1", "badge_2"], isContinuous: true), first.NextLedger));
    }

    [Fact]
    public void RewardEvaluatorRejectsDuplicateWithDifferentPreviouslySeenAchievements()
    {
        var evaluator = new ProgressRewardEvaluator();
        var baseline = evaluator.Evaluate(CreateQualifiedObservation(1, ["badge_1"], false), null);
        var latest = evaluator.Evaluate(
            CreateQualifiedObservation(2, ["badge_1", "badge_2"], true), baseline.NextLedger);

        Assert.Throws<InvalidDataException>(() => evaluator.Evaluate(
            CreateQualifiedObservation(2, ["badge_1"], true), latest.NextLedger));
    }

    [Fact]
    public void RewardEvaluatorRejectsDuplicateWithDifferentRawFactsOrContinuity()
    {
        var evaluator = new ProgressRewardEvaluator();
        var observation = CreateQualifiedObservation(1, ["badge_1"], false);
        var baseline = evaluator.Evaluate(observation, null);
        var altered = observation with
        {
            Evidence = observation.Evidence! with
            {
                Facts = observation.Evidence.Facts with { EventGotPokedex = true }
            }
        };

        Assert.True(evaluator.Evaluate(observation, baseline.NextLedger).IsDuplicate);
        Assert.Throws<InvalidDataException>(() => evaluator.Evaluate(altered, baseline.NextLedger));
        Assert.Throws<InvalidDataException>(() => evaluator.Evaluate(
            observation with { IsContinuous = true }, baseline.NextLedger));
    }

    [Fact]
    public void HistoricalLedgerConstructorAndDeconstructorRemainAvailable()
    {
        Type[] parameters =
        [
            typeof(string), typeof(string), typeof(string), typeof(string), typeof(long),
            typeof(IReadOnlyList<string>), typeof(bool), typeof(string), typeof(ulong), typeof(ulong)
        ];
        var type = typeof(ProgressRewardLedgerSnapshot);
        var constructor = type.GetConstructor(parameters);
        var deconstruct = type.GetMethod("Deconstruct", parameters.Select(t => t.MakeByRefType()).ToArray());
        Assert.NotNull(constructor);
        Assert.NotNull(deconstruct);

        var achievements = new[] { "badge_1" };
        object[] expected = ["playthrough", "rom", "map", "catalog", 1L, achievements, true, "source", 2UL, 3UL];
        var ledger = constructor.Invoke(expected);
        var actual = new object?[expected.Length];
        deconstruct.Invoke(ledger, actual);
        Assert.Equal(expected, actual);

        var skippedOptionalArguments = new ProgressRewardLedgerSnapshot(
            "playthrough", "rom", "map", "catalog", 1, achievements, true, LastEvidenceSequence: 3);
        Assert.Equal("", skippedOptionalArguments.LastEvidenceSourceId);
        Assert.Equal(0UL, skippedOptionalArguments.LastEvidenceGeneration);
        Assert.Equal(3UL, skippedOptionalArguments.LastEvidenceSequence);
    }

    [Fact]
    public void HistoricalLedgerRequiresUnpaidBaselineAndRetainsLegacyJson()
    {
        var evaluator = new ProgressRewardEvaluator();
        var initial = evaluator.Evaluate(CreateQualifiedObservation(1, ["badge_1"], false), null);
        var legacy = initial.NextLedger with { LastObservation = null };
        var json = ProgressRewardCommitProtocol.SerializeLedger(legacy);
        var restored = JsonSerializer.Deserialize<ProgressRewardLedgerSnapshot>(json)!;

        Assert.DoesNotContain("LastObservation", json);
        Assert.Equal(json, ProgressRewardCommitProtocol.SerializeLedger(restored));
        Assert.Throws<InvalidDataException>(() => evaluator.Evaluate(
            CreateQualifiedObservation(1, ["badge_1"], false), restored));
        Assert.Throws<InvalidDataException>(() => evaluator.Evaluate(
            CreateQualifiedObservation(2, ["badge_1", "badge_2"], true), restored));
        var baseline = evaluator.Evaluate(
            CreateQualifiedObservation(2, ["badge_1", "badge_2"], false), restored);
        var subsequent = evaluator.Evaluate(
            CreateQualifiedObservation(3, ["badge_1", "badge_2", "badge_3"], true), baseline.NextLedger);
        Assert.Equal(0f, baseline.Reward);
        Assert.False(baseline.Done);
        Assert.Equal(1f, subsequent.Reward);
    }

    [Fact]
    public void RewardEvaluatorRejectsMalformedObservationAndLedgerBindings()
    {
        var evaluator = new ProgressRewardEvaluator();
        var observation = CreateQualifiedObservation(1, ["badge_1"], false);
        var baseline = evaluator.Evaluate(observation, null);
        var mismatched = observation with { Evidence = observation.Evidence! with { Sequence = 2 } };
        var corrupted = baseline.NextLedger with { LastEvidenceSequence = 2 };

        Assert.Throws<InvalidDataException>(() => evaluator.Evaluate(mismatched, null));
        Assert.Throws<InvalidDataException>(() => evaluator.Evaluate(
            CreateQualifiedObservation(3, ["badge_1"], false), corrupted));
    }

    [Fact]
    public void RewardEvaluatorRejectsAchievementsAbsentFromEvidenceFacts()
    {
        var evaluator = new ProgressRewardEvaluator();
        var baseline = evaluator.Evaluate(CreateQualifiedObservation(1, [], false), null);
        var claimed = CreateQualifiedObservation(2, ["post_credits_return"], true);
        claimed = claimed with
        {
            Evidence = claimed.Evidence! with
            {
                Facts = claimed.Evidence.Facts with { PostCreditsReturn = false }
            }
        };

        Assert.Throws<InvalidDataException>(() => evaluator.Evaluate(claimed, baseline.NextLedger));
    }

    [Fact]
    public void RewardEvaluatorRequiresUnpaidBaselineAfterEvidenceSessionChanges()
    {
        var evaluator = new ProgressRewardEvaluator();
        var baseline = evaluator.Evaluate(CreateQualifiedObservation(1, [], false), null);
        var restarted = CreateQualifiedObservation(2, ["badge_1"], true) with
        {
            EvidenceSessionId = Guid.NewGuid()
        };
        Assert.Throws<InvalidDataException>(() => evaluator.Evaluate(restarted, baseline.NextLedger));
        var rebaseline = evaluator.Evaluate(restarted with { IsContinuous = false }, baseline.NextLedger);
        Assert.Equal(0f, rebaseline.Reward);
        var next = CreateQualifiedObservation(3, ["badge_1", "badge_2"], true) with
        {
            EvidenceSessionId = restarted.EvidenceSessionId
        };
        Assert.Equal(1f, evaluator.Evaluate(next, rebaseline.NextLedger).Reward);
    }

    [Fact]
    public void RewardEvaluatorRejectsContinuousInitialObservation()
    {
        var evaluator = new ProgressRewardEvaluator();
        Assert.Throws<InvalidDataException>(() =>
            evaluator.Evaluate(CreateQualifiedObservation(1, [], true), null));
    }

    [Fact]
    public void SessionlessStoredObservationRequiresUnpaidBaselineAndKeepsItsJson()
    {
        var evaluator = new ProgressRewardEvaluator();
        var first = CreateQualifiedObservation(1, ["badge_1"], false);
        var current = evaluator.Evaluate(first, null).NextLedger;
        var historical = current with
        {
            LastObservation = current.LastObservation! with { EvidenceSessionId = null }
        };
        var json = ProgressRewardCommitProtocol.SerializeLedger(historical);
        var restored = JsonSerializer.Deserialize<ProgressRewardLedgerSnapshot>(json)!;

        Assert.DoesNotContain("EvidenceSessionId", json);
        Assert.Equal(json, ProgressRewardCommitProtocol.SerializeLedger(restored));
        Assert.Throws<InvalidDataException>(() => evaluator.Evaluate(first, restored));
        Assert.Throws<InvalidDataException>(() => evaluator.Evaluate(
            CreateQualifiedObservation(2, ["badge_1", "badge_2"], true), restored));
        var baseline = evaluator.Evaluate(CreateQualifiedObservation(2, ["badge_1", "badge_2"], false), restored);
        Assert.Equal(0f, baseline.Reward);
        Assert.Throws<InvalidDataException>(() => evaluator.Evaluate(
            first with { EvidenceSessionId = Guid.Empty }, null));
    }

    [Fact]
    public void RewardEvaluatorRejectsEarlierGenerationFromSameSource()
    {
        var evaluator = new ProgressRewardEvaluator();
        var baseline = evaluator.Evaluate(
            WithGeneration(CreateQualifiedObservation(1, [], isContinuous: false), 2), null);
        var older = CreateQualifiedObservation(2, [], isContinuous: false);

        Assert.Throws<InvalidDataException>(() => evaluator.Evaluate(older, baseline.NextLedger));
        var newSource = evaluator.Evaluate(older with
        {
            EvidenceSourceId = "new_source",
            Evidence = older.Evidence! with { SourceId = "new_source" }
        }, baseline.NextLedger);
        Assert.Equal(0f, newSource.Reward);
        Assert.True(newSource.RequiresCommit);
    }

    [Fact]
    public void RewardEvaluatorRejectsContinuousClaimAcrossSequenceGap()
    {
        var evaluator = new ProgressRewardEvaluator();
        var baseline = evaluator.Evaluate(CreateQualifiedObservation(1, [], isContinuous: false), null);
        var skipped = CreateQualifiedObservation(3, ["badge_1"], isContinuous: true);

        Assert.Throws<InvalidDataException>(() => evaluator.Evaluate(skipped, baseline.NextLedger));
        var discontinuity = evaluator.Evaluate(skipped with { IsContinuous = false }, baseline.NextLedger);
        Assert.Equal(0f, discontinuity.Reward);
        Assert.False(discontinuity.Done);
    }

    [Theory]
    [InlineData(4UL)]
    [InlineData(5UL)]
    public void RewardEvaluatorRejectsNonAdvancingSequenceAcrossNewGeneration(ulong sequence)
    {
        var evaluator = new ProgressRewardEvaluator();
        var baseline = evaluator.Evaluate(CreateQualifiedObservation(5, [], isContinuous: false), null);
        var reloaded = WithGeneration(CreateQualifiedObservation(sequence, [], isContinuous: false), 2);

        Assert.Throws<InvalidDataException>(() => evaluator.Evaluate(reloaded, baseline.NextLedger));
    }

    [Fact]
    public void RewardEvaluatorRejectsAnIncompatiblePlaythroughResume()
    {
        var evaluator = new ProgressRewardEvaluator();
        var baseline = evaluator.Evaluate(CreateQualifiedObservation(1, [], isContinuous: false), null);
        var differentPlaythrough = CreateQualifiedObservation(2, ["badge_1"], isContinuous: true) with
        {
            PlaythroughId = "another-playthrough"
        };

        Assert.Throws<InvalidDataException>(
            () => evaluator.Evaluate(differentPlaythrough, baseline.NextLedger));
    }

    [Fact]
    public void RewardEvaluatorPersistsAnEmptyDiscontinuityBaselineBeforeResumingAwards()
    {
        var evaluator = new ProgressRewardEvaluator();
        var initial = evaluator.Evaluate(
            CreateQualifiedObservation(1, [], isContinuous: false),
            null);
        var reloaded = evaluator.Evaluate(
            WithGeneration(CreateQualifiedObservation(2, [], isContinuous: false), 2),
            initial.NextLedger);
        var resumed = evaluator.Evaluate(
            WithGeneration(CreateQualifiedObservation(3, ["badge_1"], isContinuous: true), 2),
            reloaded.NextLedger);

        Assert.True(reloaded.RequiresCommit);
        Assert.Equal(0f, reloaded.Reward);
        Assert.Equal((ulong)2, reloaded.NextLedger.LastEvidenceGeneration);
        Assert.Equal(1f, resumed.Reward);
        Assert.Contains("badge_1", resumed.NewlyClaimedAchievementIds);
    }

    private static QualifiedProgressObservation CreateQualifiedObservation(
        ulong sequence,
        IReadOnlyList<string> achievements,
        bool isContinuous)
    {
        var badgeMask = (byte)Enumerable.Range(1, 8)
            .Where(index => achievements.Contains($"badge_{index}"))
            .Sum(index => 1 << (index - 1));
        return new(
            "s22-test-playthrough",
            ProgressRewardCommitProtocol.RomSha256,
            ProgressRewardCommitProtocol.ReadMapId,
            ProgressRewardCommitProtocol.RewardCatalogVersion,
            "synthetic_source",
            EvidenceGeneration: 1,
            sequence,
            achievements,
            isContinuous,
            new ProgressEvidenceSample(
                "synthetic_build",
                "synthetic_source",
                1,
                sequence,
                1_048_576,
                ProgressRewardCommitProtocol.RomSha256,
                ProgressRewardCommitProtocol.ReadMapId,
                new ProgressEvidenceFacts(
                    badgeMask, 0, achievements.Contains("event_got_starter"), false, false,
                    achievements.Contains("post_credits_return"))))
        {
            EvidenceSessionId = TestSessionId
        };
    }

    private static QualifiedProgressObservation WithGeneration(
        QualifiedProgressObservation observation, ulong generation) =>
        observation with
        {
            EvidenceGeneration = generation,
            Evidence = observation.Evidence! with { Generation = generation }
        };

    [MessagePackObject]
    public sealed class LegacyModelExperience
    {
        [Key(0)] public Guid Id { get; set; }
        [Key(1)] public float Weight { get; set; }
        [Key(2)] public byte[] StateBytes { get; set; } = [];
        [Key(3)] public int Action { get; set; }
        [Key(4)] public float Reward { get; set; }
        [Key(5)] public byte[] NextStateBytes { get; set; } = [];
        [Key(6)] public bool Done { get; set; }
    }
}
