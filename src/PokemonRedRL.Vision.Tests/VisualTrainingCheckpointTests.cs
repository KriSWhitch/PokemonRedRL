using PokemonRedRL.Agent;
using PokemonRedRL.Models.Configuration;
using PokemonRedRL.Models.Experience;
using PokemonRedRL.Models.Interfaces;
using PokemonRedRL.Models.ReinforcementLearning;
using PokemonRedRL.Models.Services;
using PokemonRedRL.Utils.Enums;
using TorchSharp;
using Xunit;

namespace PokemonRedRL.Vision.Tests;

public sealed class VisualTrainingCheckpointTests
{
    [Fact]
    public void FileStoreRoundTripsStateAndRejectsDifferentAgentIdentity()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new FileVisualTrainingCheckpointStore(new RedisConfig { CheckpointsDir = directory });
            var metadata = CreateMetadata("pilot", agentIndex: 2);
            var state = CreateState();

            store.Create(metadata, state);
            var restored = store.Load(metadata);

            Assert.Equal(metadata, restored.Metadata);
            Assert.Equal(state.ModelState, restored.State.ModelState);
            Assert.Equal(state.TargetModelState, restored.State.TargetModelState);
            Assert.Equal(state.OptimizerState, restored.State.OptimizerState);
            Assert.Equal(state.RandomGeneratorState, restored.State.RandomGeneratorState);
            Assert.Equal(state.TrainStepCount, restored.State.TrainStepCount);
            Assert.Equal(state.LastTrainingLoss, restored.State.LastTrainingLoss);
            Assert.Throws<InvalidDataException>(() => store.Load(metadata with { AgentIndex = 3 }));
            Assert.Throws<IOException>(() => store.Create(metadata, CreateState()));
            Assert.Single(Directory.GetFiles(directory));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void UntrainedCpuTrainerCanCreateAndResumeItsInitialCheckpoint()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var config = new RedisConfig { CheckpointsDir = directory };
            var replay = new FixedVisualExperienceRepository(CreateExperience());
            var parameterServer = new NullParameterServer();
            using var original = new VisualDqnTrainer(
                replay, parameterServer, config, batchSize: 1, randomSeed: 7);
            var metadata = original.CreateCheckpointMetadata("fresh", agentIndex: 0);
            var store = new FileVisualTrainingCheckpointStore(config);
            store.Create(metadata, original.CaptureCheckpointState());
            var checkpoint = store.Load(metadata);

            using var resumed = new VisualDqnTrainer(
                replay, parameterServer, config, batchSize: 1, randomSeed: 9);
            resumed.RestoreCheckpointState(checkpoint.State);

            Assert.Equal(0, resumed.TrainStepCount);
            Assert.Null(resumed.LastTrainingLoss);
            Assert.Equal(
                original.SelectAction(CreateObservation(), evaluation: true),
                resumed.SelectAction(CreateObservation(), evaluation: true));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void FileStoreRejectsCorruptionAndDoesNotReplaceTheSelectedCheckpoint()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new FileVisualTrainingCheckpointStore(new RedisConfig { CheckpointsDir = directory });
            var metadata = CreateMetadata("pilot", agentIndex: 0);
            store.Create(metadata, CreateState());
            var path = Directory.GetFiles(directory).Single();
            var corrupted = File.ReadAllBytes(path);
            corrupted[corrupted.Length / 2] ^= 0x40;
            File.WriteAllBytes(path, corrupted);

            Assert.Throws<InvalidDataException>(() => store.Load(metadata));
            Assert.Throws<InvalidDataException>(() => store.Save(metadata, CreateState()));
            Assert.Equal(corrupted, File.ReadAllBytes(path));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void FileStoreRejectsUnsupportedObservationActionRewardAndLedgerVersions()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new FileVisualTrainingCheckpointStore(new RedisConfig { CheckpointsDir = directory });
            var metadata = CreateMetadata("contracts", agentIndex: 0);
            store.Create(metadata, CreateState());
            var path = Directory.GetFiles(directory).Single();
            var original = File.ReadAllBytes(path);
            VisualTrainingCheckpointMetadata[] incompatible =
            [
                metadata with { SchemaVersion = 2 },
                metadata with { ObservationVersion = 2 },
                metadata with { ActionSetVersion = 2 },
                metadata with { RewardContractVersion = "QualifiedProgressV1" },
                metadata with { RewardCatalogVersion = "unknown-catalog" },
                metadata with { LedgerMode = "RewardEnabled", PlaythroughId = "new-playthrough" }
            ];

            Assert.All(incompatible,
                candidate => Assert.Throws<InvalidDataException>(() => store.Load(candidate)));
            Assert.Equal(original, File.ReadAllBytes(path));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task RestorePreservesOptimizerAndNoiseForTheNextUpdate()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var replay = new FixedVisualExperienceRepository(CreateExperience());
            var parameterServer = new NullParameterServer();
            var config = new RedisConfig { CheckpointsDir = directory };
            using var uninterrupted = new VisualDqnTrainer(
                replay, parameterServer, config, batchSize: 1, randomSeed: 111);
            Assert.True(await uninterrupted.TrainFromReplayAsync());

            var metadata = uninterrupted.CreateCheckpointMetadata("resume-test", agentIndex: 0);
            var store = new FileVisualTrainingCheckpointStore(config);
            store.Create(metadata, uninterrupted.CaptureCheckpointState());
            var checkpoint = store.Load(metadata);

            Assert.True(await uninterrupted.TrainFromReplayAsync());
            var expectedLoss = uninterrupted.LastTrainingLoss;

            using var resumed = new VisualDqnTrainer(
                replay, parameterServer, config, batchSize: 1, randomSeed: 999);
            resumed.RestoreCheckpointState(checkpoint.State);
            Assert.Equal(1, resumed.TrainStepCount);
            Assert.True(await resumed.TrainFromReplayAsync());

            Assert.Equal(expectedLoss, resumed.LastTrainingLoss);
            Assert.Equal(uninterrupted.TrainStepCount, resumed.TrainStepCount);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void InvalidTrainerPayloadDoesNotMutateTheLiveModel()
    {
        var config = new RedisConfig();
        using var trainer = new VisualDqnTrainer(
            new FixedVisualExperienceRepository(CreateExperience()),
            new NullParameterServer(), config, batchSize: 1, randomSeed: 10);
        var observation = CreateObservation();
        var before = trainer.SelectAction(observation, evaluation: true);
        var invalid = trainer.CaptureCheckpointState() with { ModelState = [0, 1, 2] };

        Assert.Throws<InvalidDataException>(() => trainer.RestoreCheckpointState(invalid));

        Assert.Equal(before, trainer.SelectAction(observation, evaluation: true));
    }

    [Fact]
    public void CheckpointCliOptionsRequireAnExplicitVisualRunIdentity()
    {
        Assert.Throws<InvalidOperationException>(() =>
            AgentRuntimeConfiguration.ParseCheckpointOptions(["--resume"], VisionRuntimeMode.VisualLearning, 0));
        Assert.Throws<InvalidOperationException>(() =>
            AgentRuntimeConfiguration.ParseCheckpointOptions(
                ["--checkpoint-id", "../legacy"], VisionRuntimeMode.VisualLearning, 0));
        Assert.Throws<InvalidOperationException>(() =>
            AgentRuntimeConfiguration.ParseCheckpointOptions(
                ["--checkpoint-id", "pilot"], VisionRuntimeMode.Normal, 0));

        var options = AgentRuntimeConfiguration.ParseCheckpointOptions(
            ["--checkpoint-id", "pilot-01", "--resume"], VisionRuntimeMode.VisualLearning, 2);

        Assert.Equal(new VisualTrainingCheckpointOptions("pilot-01", true, 2), options);
    }

    private static VisualTrainingCheckpointMetadata CreateMetadata(string id, int agentIndex) =>
        VisualTrainingCheckpointMetadata.CreateCurrent(
            id, agentIndex, batchSize: 1, learningRate: 0.0001, discountFactor: 0.99, targetSyncInterval: 500);

    private static VisualTrainingCheckpointState CreateState() =>
        new([1, 2], [3, 4], [5, 6], [7, 8], 12, 0.25f);

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"pokemonredrl-s13-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    private static VisualObservationSnapshot CreateObservation() =>
        new(new byte[VisualExperiencePolicy.FrameCount * VisualExperiencePolicy.FrameSize],
            new byte[VisualExperiencePolicy.FrameCount], 0);

    private static VisualExperienceV1 CreateExperience() => new()
    {
        StateFrames = new byte[VisualExperiencePolicy.FrameCount * VisualExperiencePolicy.FrameSize],
        NextFrame = new byte[VisualExperiencePolicy.FrameSize],
        ActionHistory = new byte[VisualExperiencePolicy.FrameCount],
        ActionValidityMask = 0,
        Action = ActionType.A,
        Reward = 0,
        Done = false,
        RewardContractVersion = RewardContractVersion.DisabledZero
    };

    private sealed class NullParameterServer : IParameterServer
    {
        public Task<Dictionary<string, torch.Tensor>?> PullStateDict(string key) => Task.FromResult<Dictionary<string, torch.Tensor>?>(null);
        public void PushStateDict(Dictionary<string, torch.Tensor> stateDict, string key) =>
            throw new InvalidOperationException("Checkpoint tests must not publish global model state.");
    }

    private sealed class FixedVisualExperienceRepository(VisualExperienceV1 experience)
        : IVisualExperienceRepository
    {
        public Task AddAsync(VisualExperienceV1 value, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<IReadOnlyList<VisualExperienceV1>> SampleAsync(
            int count, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<VisualExperienceV1>>([CloneExperience()]);

        public Task<IReadOnlyList<VisualExperienceV1>> SamplePrioritizedAsync(
            int count, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<VisualExperienceV1>>([CloneExperience()]);

        public Task UpdatePrioritiesAsync(IEnumerable<VisualExperienceV1> experiences,
            CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<long> GetMemoryUsageBytesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(0L);

        private VisualExperienceV1 CloneExperience() => new()
        {
            SchemaVersion = experience.SchemaVersion,
            ObservationVersion = experience.ObservationVersion,
            ActionSetVersion = experience.ActionSetVersion,
            RewardContractVersion = experience.RewardContractVersion,
            StateFrames = (byte[])experience.StateFrames.Clone(),
            NextFrame = (byte[])experience.NextFrame.Clone(),
            ActionHistory = (byte[])experience.ActionHistory.Clone(),
            ActionValidityMask = experience.ActionValidityMask,
            Action = experience.Action,
            Reward = experience.Reward,
            Done = experience.Done,
            Priority = experience.Priority,
            StreamId = "training-sample"
        };
    }
}
