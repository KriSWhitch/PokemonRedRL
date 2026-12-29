using MessagePack;
using PokemonRedRL.Core.Services;
using PokemonRedRL.DAL.Models;
using PokemonRedRL.Models.Experience;
using Xunit;

namespace PokemonRedRL.Vision.Tests;

public sealed class ProgressRewardSafetyTests
{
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
            CreateQualifiedObservation(1, [], isContinuous: false) with { EvidenceGeneration = 2 },
            initial.NextLedger);
        var resumed = evaluator.Evaluate(
            CreateQualifiedObservation(2, ["badge_1"], isContinuous: true) with { EvidenceGeneration = 2 },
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
        bool isContinuous) =>
        new(
            "s22-test-playthrough",
            ProgressRewardCommitProtocol.RomSha256,
            ProgressRewardCommitProtocol.ReadMapId,
            ProgressRewardCommitProtocol.RewardCatalogVersion,
            "synthetic_source",
            EvidenceGeneration: 1,
            sequence,
            achievements,
            isContinuous);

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
