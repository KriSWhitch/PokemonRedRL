using PokemonRedRL.Models.Experience;
using PokemonRedRL.Models.Configuration;
using MessagePack;
using PokemonRedRL.Models.ReinforcementLearning;
using PokemonRedRL.DAL.Models;
using PokemonRedRL.Agent;
using PokemonRedRL.Utils.Enums;
using TorchSharp;
using Xunit;

namespace PokemonRedRL.Vision.Tests;

public class VisualExperienceTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1.5")]
    public void ReplayBudgetMustBePositiveInteger(string? value)
    {
        Assert.Throws<InvalidOperationException>(() => VisualReplaySettings.Parse(value));
    }

    [Fact]
    public void ReplayBudgetParsesAsPositiveBytes()
    {
        Assert.Equal(1024, VisualReplaySettings.Parse("1024").BudgetBytes);
    }

    [Fact]
    public void VisualExperienceV1AcceptsOnlyTheDisabledZeroContract()
    {
        var experience = CreateExperience();

        Assert.True(VisualExperiencePolicy.IsEligible(experience));
        experience.Done = true;
        Assert.False(VisualExperiencePolicy.IsEligible(experience));
        experience.Done = false;
        experience.Reward = 1f;
        Assert.False(VisualExperiencePolicy.IsEligible(experience));
        experience.Reward = 0f;
        experience.ActionSetVersion++;
        Assert.False(VisualExperiencePolicy.IsEligible(experience));
    }

    [Fact]
    public void VisualExperienceV1RejectsEveryUnsupportedVersion()
    {
        var schema = CreateExperience();
        schema.SchemaVersion = 2;
        var observation = CreateExperience();
        observation.ObservationVersion = 2;
        var actionSet = CreateExperience();
        actionSet.ActionSetVersion = 2;
        var reward = CreateExperience();
        reward.RewardContractVersion = (RewardContractVersion)byte.MaxValue;

        Assert.False(VisualExperiencePolicy.IsEligible(null));
        Assert.All(new[] { schema, observation, actionSet, reward },
            experience => Assert.False(VisualExperiencePolicy.IsEligible(experience)));
    }

    [Fact]
    public void VisualExperienceV1RejectsMalformedShapeAndActions()
    {
        var experience = CreateExperience();
        experience.StateFrames = new byte[1];
        Assert.False(VisualExperiencePolicy.IsEligible(experience));

        experience = CreateExperience();
        experience.ActionHistory[0] = 6;
        Assert.False(VisualExperiencePolicy.IsEligible(experience));

        experience = CreateExperience();
        experience.Action = (ActionType)6;
        Assert.False(VisualExperiencePolicy.IsEligible(experience));

        experience = CreateExperience();
        experience.ActionValidityMask = 0b0101;
        Assert.False(VisualExperiencePolicy.IsEligible(experience));
    }

    [Fact]
    public void VisualExperienceV1RejectsNonzeroPaddingAndReservedActionMaskBits()
    {
        var padded = CreateExperience();
        padded.ActionValidityMask = 0b0011;
        padded.ActionHistory = [1, 2, 0, 0];
        Assert.True(VisualExperiencePolicy.IsEligible(padded));

        padded.ActionHistory[2] = 1;
        Assert.False(VisualExperiencePolicy.IsEligible(padded));

        var reservedBit = CreateExperience();
        reservedBit.ActionValidityMask = 0b1_0000;
        Assert.False(VisualExperiencePolicy.IsEligible(reservedBit));
    }

    [Fact]
    public void NextObservationShiftsFramesAndAppendsActionChronologically()
    {
        var experience = CreateExperience();
        for (var index = 0; index < VisualExperiencePolicy.FrameCount; index++)
            Array.Fill(experience.StateFrames,
                (byte)(index + 1), index * VisualExperiencePolicy.FrameSize, VisualExperiencePolicy.FrameSize);
        Array.Fill(experience.NextFrame, (byte)5);
        experience.ActionHistory = [1, 2, 3, 4];
        experience.ActionValidityMask = 0b1111;
        experience.Action = ActionType.B;

        var next = VisualExperiencePolicy.CreateNextObservation(experience);

        Assert.Equal(
            new byte[] { 2, 3, 4, 5 },
            Enumerable.Range(0, VisualExperiencePolicy.FrameCount)
                .Select(index => next.Frames[index * VisualExperiencePolicy.FrameSize]).ToArray());
        Assert.Equal(new byte[] { 2, 3, 4, (byte)ActionType.B }, next.ActionHistory);
        Assert.Equal(0b1111, next.ActionValidityMask);
    }

    [Fact]
    public void VisualExperienceRoundTripsWithoutRedisStreamIdentity()
    {
        var experience = CreateExperience();
        experience.StreamId = "1740000000000-1";

        var serialized = MessagePackSerializer.Serialize(experience);
        var restored = MessagePackSerializer.Deserialize<VisualExperienceV1>(serialized);

        Assert.True(VisualExperiencePolicy.IsEligible(restored));
        Assert.Equal(string.Empty, restored.StreamId);
    }

    [Fact]
    public void ActorInputAndSerializedReplayContractsExposeOnlyApprovedFields()
    {
        var observationProperties = typeof(VisualObservationSnapshot)
            .GetProperties()
            .Select(property => property.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(new[] { "ActionHistory", "ActionValidityMask", "Frames" }, observationProperties);

        var selectAction = typeof(VisualDqnTrainer).GetMethod(nameof(VisualDqnTrainer.SelectAction));
        Assert.NotNull(selectAction);
        Assert.Equal(typeof(VisualObservationSnapshot), selectAction!.GetParameters()[0].ParameterType);

        var replayProperties = typeof(VisualExperienceV1)
            .GetProperties()
            .Select(property => property.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(new[]
        {
            "Action", "ActionHistory", "ActionSetVersion", "ActionValidityMask", "Done", "NextFrame",
            "ObservationVersion", "Priority", "Reward", "RewardContractVersion", "SchemaVersion",
            "StateFrames", "StreamId"
        }, replayProperties);
    }

    private static VisualExperienceV1 CreateExperience() => new()
    {
        StateFrames = new byte[4 * 84 * 84],
        NextFrame = new byte[84 * 84],
        ActionHistory = [0, 1, 2, 3],
        ActionValidityMask = 0b1111,
        Action = ActionType.A,
        RewardContractVersion = RewardContractVersion.DisabledZero,
        Reward = 0,
        Done = false
    };
}

public class VisualPokeDqnTests
{
    [Fact]
    public void EvaluationProducesSixDeterministicActionValues()
    {
        using var model = new VisualPokeDQN();
        using var scope = torch.NewDisposeScope();
        var frames = torch.zeros(new long[] { 1, 4, 84, 84 });
        var actions = torch.zeros(new long[] { 1, 4 }, dtype: torch.ScalarType.Int64);
        var mask = torch.zeros(new long[] { 1, 4 });

        var first = model.Forward(frames, actions, mask, useNoise: false);
        var second = model.Forward(frames, actions, mask, useNoise: false);

        Assert.Equal(new long[] { 1, 6 }, first.shape);
        Assert.Equal(first.data<float>().ToArray().Select(BitConverter.SingleToInt32Bits),
            second.data<float>().ToArray().Select(BitConverter.SingleToInt32Bits));
    }

    public class VisualEpisodeMetricsTests
    {
        [Fact]
        public void AvailableCandidateProgressIsReportedSeparatelyWithoutRewardOrVerifiedCompletion()
        {
            var sample = new ProgressEvidenceSample(
                "test-build", "test-source", 1, 1, 1, "test-rom", "test-map",
                new ProgressEvidenceFacts(0b1000_0001, 0, true, false, false, true));

            var report = VisualEpisodeMetricsFactory.Create(
                new ProgressEvidenceResult(ProgressEvidenceOutcome.Available, sample),
                trainingSteps: 7, lastTrainingLoss: 0.25f);

            Assert.Equal("candidate-unqualified", report.EvidenceStatus);
            Assert.Equal(new[] { "badge_1", "badge_8" }, report.BadgeIds);
            Assert.Equal(new[] { "event_got_starter", "post_credits_return" }, report.CandidateMilestoneIds);
            Assert.True(report.CandidateCompletionObserved);
            Assert.False(report.CompletionVerified);
            Assert.Equal(0f, report.ProgressRewardTotal);
            Assert.Equal("disabled", report.NoveltyStatus);
            Assert.Equal(7, report.TrainerStepCount);
            Assert.Equal(0.25f, report.LastTrainingLoss);
        }

        [Theory]
        [InlineData(ProgressEvidenceOutcome.Unavailable)]
        [InlineData(ProgressEvidenceOutcome.Unsupported)]
        public void UnavailableEvidenceDoesNotInventProgressMetrics(ProgressEvidenceOutcome outcome)
        {
            var report = VisualEpisodeMetricsFactory.Create(new ProgressEvidenceResult(outcome), 0, null);

            Assert.Equal(outcome.ToString().ToLowerInvariant(), report.EvidenceStatus);
            Assert.Empty(report.BadgeIds);
            Assert.Empty(report.CandidateMilestoneIds);
            Assert.False(report.CandidateCompletionObserved);
            Assert.False(report.CompletionVerified);
            Assert.Equal(0f, report.ProgressRewardTotal);
            Assert.Equal("disabled", report.NoveltyStatus);
        }
    }

    [Fact]
    public void TrainingStepHasFiniteLossAndChangesModelParameters()
    {
        using var model = new VisualPokeDQN();
        using var optimizer = torch.optim.Adam(model.parameters(), 0.0001);
        using var scope = torch.NewDisposeScope();
        var frames = torch.rand(new long[] { 2, 4, 84, 84 });
        var actions = torch.tensor(new long[,] { { 0, 1, 2, 3 }, { 3, 2, 1, 0 } });
        var mask = torch.ones(new long[] { 2, 4 });
        var before = model.parameters()
            .Select(parameter => parameter.data<float>().ToArray()).ToArray();

        var values = model.Forward(frames, actions, mask, useNoise: true);
        var loss = values.square().mean();
        var lossValue = loss.item<float>();
        loss.backward();
        optimizer.step();
        var after = model.parameters()
            .Select(parameter => parameter.data<float>().ToArray()).ToArray();

        Assert.True(float.IsFinite(lossValue));
        Assert.Contains(before.Zip(after), pair =>
            pair.First.Zip(pair.Second).Any(weights => weights.First != weights.Second));
    }
}
