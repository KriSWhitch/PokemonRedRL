using System.Diagnostics;
using System.Globalization;
using MessagePack;
using Microsoft.Extensions.Logging.Abstractions;
using PokemonRedRL.Agent;
using PokemonRedRL.Core.Emulator;
using PokemonRedRL.Core.Helpers;
using PokemonRedRL.Core.Interfaces;
using PokemonRedRL.DAL.Models;
using PokemonRedRL.Models.Configuration;
using PokemonRedRL.Models.Experience;
using PokemonRedRL.Models.Interfaces;
using PokemonRedRL.Models.Services;
using PokemonRedRL.Models.ReinforcementLearning;
using PokemonRedRL.Utils.Enums;
using PokemonRedRL.Utils.Helpers;
using PokemonRedRL.Vision;
using StackExchange.Redis;
using TorchSharp;
using Xunit;
using Xunit.Abstractions;

namespace PokemonRedRL.Vision.Tests;

public sealed class RedisVisualExperienceRepositoryTests
{
    private const int VisualAgentUpdatesPerWorker = 50;
    private const long SoakPrivateBytesLimit = 1_000_000_000;
    private const long SoakPrivateGrowthLimit = 384_000_000;
    private const long SoakFinalPrivateGrowthLimit = 352_000_000;
    private const long SoakManagedBytesLimit = 64L * 1024 * 1024;
    private const long SoakFinalManagedGrowthLimit = 16L * 1024 * 1024;

    private readonly ITestOutputHelper _output;

    public RedisVisualExperienceRepositoryTests(ITestOutputHelper output) => _output = output;

    [RedisIntegrationFact]
    public async Task ConcurrentWritesStayWithinConfiguredByteBudget()
    {
        var port = GetRedisPort();
        var prefix = CreatePrefix();
        const int clientCount = 10;
        var connections = ConnectIndependentClients(port, clientCount);
        var repositories = connections
            .Select(connection => new RedisVisualExperienceRepository(connection,
                new RedisConfig { KeyPrefix = prefix }, new VisualReplaySettings(90_000)))
            .ToArray();
        var database = connections[0].GetDatabase();
        var payloadBytes = MessagePackSerializer.Serialize(CreateExperience(0)).Length;

        try
        {
            await repositories[0].AddAsync(CreateExperience(0));
            var oneRecordBytes = await repositories[0].GetMemoryUsageBytesAsync();
            await Task.WhenAll(Enumerable.Range(1, 15)
                .Select(index => repositories[index % repositories.Length].AddAsync(CreateExperience((byte)index))));

            var totalBytes = await repositories[0].GetMemoryUsageBytesAsync();
            var retainedCount = await database.StreamLengthAsync($"{prefix}s11:visual:v1:experiences");
            var priorityCount = await database.SortedSetLengthAsync($"{prefix}s11:visual:v1:priorities");
            var priorityValueCount = await database.HashLengthAsync($"{prefix}s11:visual:v1:priority-values");
            Assert.InRange(totalBytes, 1, 90_000);
            Assert.InRange(retainedCount, 1, 16);
            Assert.Equal(retainedCount, priorityCount);
            Assert.Equal(retainedCount, priorityValueCount);
            Assert.NotEmpty(await repositories[0].SampleAsync(128));
            _output.WriteLine(
                "S11 replay measurement: Redis Stack; test-only budget=90000 bytes; serialized-payload={0} bytes; first-record-key-memory={1} bytes; retained={2}; final-key-memory={3} bytes; average={4:F1} bytes/retained-record; 10 independent Redis connections/repositories in one process (not 10 OS processes or agent runtimes); attempted=16 records.",
                payloadBytes, oneRecordBytes, retainedCount, totalBytes, (double)totalBytes / retainedCount);
        }
        finally
        {
            foreach (var repository in repositories)
                repository.Dispose();
            try
            {
                await DeletePrefixAsync(database, prefix);
            }
            finally
            {
                foreach (var connection in connections)
                    connection.Dispose();
            }
        }
    }

    [RedisIntegrationFact]
    public async Task SamplingWaitsForConcurrentReplayMutation()
    {
        var port = GetRedisPort();
        var prefix = CreatePrefix();
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port},connectTimeout=3000");
        var database = connection.GetDatabase();
        using var repository = new RedisVisualExperienceRepository(connection,
            new RedisConfig { KeyPrefix = prefix }, new VisualReplaySettings(200_000));
        var streamKey = $"{prefix}s11:visual:v1:experiences";
        var priorityKey = $"{prefix}s11:visual:v1:priorities";
        var priorityValuesKey = $"{prefix}s11:visual:v1:priority-values";
        var lockKey = $"{prefix}s11:visual:v1:write-lock";

        try
        {
            foreach (var prioritized in new[] { false, true })
            {
                var evicted = CreateExperience(1);
                var retained = CreateExperience(2);
                await repository.AddAsync(evicted);
                await repository.AddAsync(retained);

                var token = Guid.NewGuid().ToString("N");
                Assert.True(await database.LockTakeAsync(lockKey, token, TimeSpan.FromSeconds(30)));
                Task<IReadOnlyList<VisualExperienceV1>> sampling;
                try
                {
                    await database.StreamDeleteAsync(streamKey, [evicted.StreamId]);
                    sampling = prioritized ? repository.SamplePrioritizedAsync(2) : repository.SampleAsync(2);
                    Assert.NotSame(sampling, await Task.WhenAny(sampling, Task.Delay(1_000)));
                    await database.SortedSetRemoveAsync(priorityKey, evicted.StreamId);
                    await database.HashDeleteAsync(priorityValuesKey, evicted.StreamId);
                }
                finally
                {
                    await database.LockReleaseAsync(lockKey, token);
                }

                var result = await sampling;
                Assert.Contains(result, item => item.StreamId == retained.StreamId);
                Assert.DoesNotContain(result, item => item.StreamId == evicted.StreamId);
                await database.StreamDeleteAsync(streamKey, [retained.StreamId]);
                await database.SortedSetRemoveAsync(priorityKey, retained.StreamId);
                await database.HashDeleteAsync(priorityValuesKey, retained.StreamId);
            }
        }
        finally
        {
            await DeletePrefixAsync(database, prefix);
        }
    }

    [RedisIntegrationFact]
    public async Task SamplingFailsIfReplayLockIsLostBeforeCompletion()
    {
        var port = GetRedisPort();
        var prefix = CreatePrefix();
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port},connectTimeout=3000");
        using var observer = ConnectionMultiplexer.Connect($"127.0.0.1:{port},connectTimeout=3000");
        var database = observer.GetDatabase();
        using var repository = new RedisVisualExperienceRepository(connection,
            new RedisConfig { KeyPrefix = prefix }, new VisualReplaySettings(2_000_000));
        var lockKey = $"{prefix}s11:visual:v1:write-lock";

        try
        {
            foreach (var value in Enumerable.Range(0, 32))
                await repository.AddAsync(CreateExperience((byte)value));

            var sampling = repository.SamplePrioritizedAsync(32);
            while (!sampling.IsCompleted && (await database.StringGetAsync(lockKey)).IsNull)
                await Task.Yield();

            Assert.False(sampling.IsCompleted, "Sampling completed before the test could replace its lock.");
            await database.StringSetAsync(lockKey, "replacement-owner", TimeSpan.FromSeconds(30));
            await Assert.ThrowsAsync<TimeoutException>(() => sampling);
        }
        finally
        {
            await DeletePrefixAsync(database, prefix);
        }
    }

    [RedisIntegrationFact]
    public async Task PriorityUpdateIgnoresSampleEvictedByConcurrentReplayWrites()
    {
        var port = GetRedisPort();
        var prefix = CreatePrefix();
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port},connectTimeout=3000");
        var database = connection.GetDatabase();
        using var repository = new RedisVisualExperienceRepository(connection,
            new RedisConfig { KeyPrefix = prefix }, new VisualReplaySettings(50_000));
        var streamKey = $"{prefix}s11:visual:v1:experiences";
        var prioritySetKey = $"{prefix}s11:visual:v1:priorities";
        var priorityValuesKey = $"{prefix}s11:visual:v1:priority-values";

        try
        {
            await repository.AddAsync(CreateExperience(1));
            var sampled = Assert.Single(await repository.SampleAsync(1));
            var evictedId = sampled.StreamId;

            await repository.AddAsync(CreateExperience(2));
            Assert.Empty(await database.StreamRangeAsync(streamKey, evictedId, evictedId, 1));
            Assert.Null(await database.SortedSetScoreAsync(prioritySetKey, evictedId));
            Assert.False(await database.HashExistsAsync(priorityValuesKey, evictedId));

            sampled.Priority = 2f;
            await repository.UpdatePrioritiesAsync([sampled]);

            Assert.Null(await database.SortedSetScoreAsync(prioritySetKey, evictedId));
            Assert.False(await database.HashExistsAsync(priorityValuesKey, evictedId));
            Assert.Equal("ready", (await database.StringGetAsync($"{prefix}s11:visual:v1:status")).ToString());
        }
        finally
        {
            await DeletePrefixAsync(database, prefix);
        }
    }

    [RedisIntegrationFact]
    public async Task TenIndependentProcessesKeepSharedReplayWithinTestBudget()
    {
        var port = GetRedisPort();
        var prefix = CreatePrefix();
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port},connectTimeout=3000");
        var database = connection.GetDatabase();

        try
        {
            var workerTasks = Enumerable.Range(0, 10)
                .Select(worker => RunReplayWorkerAsync(port, prefix, worker));
            await Task.WhenAll(workerTasks);

            using var repository = new RedisVisualExperienceRepository(connection,
                new RedisConfig { KeyPrefix = prefix }, new VisualReplaySettings(90_000));
            var totalBytes = await repository.GetMemoryUsageBytesAsync();
            var retainedCount = await database.StreamLengthAsync($"{prefix}s11:visual:v1:experiences");
            var priorityCount = await database.SortedSetLengthAsync($"{prefix}s11:visual:v1:priorities");
            var priorityValueCount = await database.HashLengthAsync($"{prefix}s11:visual:v1:priority-values");

            Assert.InRange(totalBytes, 1, 90_000);
            Assert.InRange(retainedCount, 1, 40);
            Assert.Equal(retainedCount, priorityCount);
            Assert.Equal(retainedCount, priorityValueCount);
            Assert.NotEmpty(await repository.SampleAsync(128));
            _output.WriteLine(
                "S11 replay process stress: Redis Stack; test-only budget=90000 bytes; 10 independent OS writer processes; 4 writes/process; retained={0}; final-key-memory={1} bytes; this is not full agent runtime or deployment capacity.",
                retainedCount, totalBytes);
        }
        finally
        {
            await DeletePrefixAsync(database, prefix);
        }
    }

    [RedisExtendedIntegrationFact]
    public async Task TenIndependentAgentProcessesTrainAgainstSharedReplayWithinTestBudget()
    {
        var port = GetRedisPort();
        var prefix = CreatePrefix();
        const long budgetBytes = 2_000_000;
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port},connectTimeout=3000");
        var database = connection.GetDatabase();
        using var repository = new RedisVisualExperienceRepository(connection,
            new RedisConfig { KeyPrefix = prefix }, new VisualReplaySettings(budgetBytes));

        try
        {
            foreach (var value in Enumerable.Range(0, 64))
                await repository.AddAsync(CreateExperience((byte)value));

            var stopwatch = Stopwatch.StartNew();
            await Task.WhenAll(Enumerable.Range(0, 10)
                .Select(worker => RunVisualAgentWorkerAsync(port, prefix, worker)));
            stopwatch.Stop();

            var totalBytes = await repository.GetMemoryUsageBytesAsync();
            var retainedCount = await database.StreamLengthAsync($"{prefix}s11:visual:v1:experiences");
            var priorityCount = await database.SortedSetLengthAsync($"{prefix}s11:visual:v1:priorities");
            var priorityValueCount = await database.HashLengthAsync($"{prefix}s11:visual:v1:priority-values");
            Assert.InRange(totalBytes, 1, budgetBytes);
            Assert.InRange(retainedCount, 42, 64);
            Assert.Equal(retainedCount, priorityCount);
            Assert.Equal(retainedCount, priorityValueCount);
            _output.WriteLine(
                "S11 synthetic 10-agent workload: disposable Redis Stack; candidate scenario budget={0} bytes; 10 independent OS processes each appended {1} transitions and completed {1} CPU visual DQN minibatch updates of 32 against shared replay; 64 seed transitions plus {2} worker transitions offered; retained={3}; final-key-memory={4} bytes; elapsed={5:F1}s. No emulator loop, production capacity, or sustained throughput is implied.",
                budgetBytes, VisualAgentUpdatesPerWorker, 10 * VisualAgentUpdatesPerWorker,
                retainedCount, totalBytes, stopwatch.Elapsed.TotalSeconds);
        }
        finally
        {
            await DeletePrefixAsync(database, prefix);
        }
    }

    [RedisExtendedIntegrationFact]
    public async Task RepeatedTrainerCreationTrainingAndDisposalSoak()
    {
        const int iterations = 1_000;
        var port = GetRedisPort();
        var prefix = CreatePrefix();
        var config = new RedisConfig { KeyPrefix = prefix };
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port},connectTimeout=3000");
        var database = connection.GetDatabase();
        using var repository = new RedisVisualExperienceRepository(connection, config,
            new VisualReplaySettings(1_000_000));
        var parameterServer = new ParameterServer(connection);
        var observation = CreateVisualObservation();
        var checkpoints = new List<(int Iteration, long PrivateBytes, long ManagedBytes)>();

        try
        {
            foreach (var value in Enumerable.Range(0, 4))
                await repository.AddAsync(CreateExperience((byte)value));

            using (var syncTrainer = new VisualDqnTrainer(repository, parameterServer, config,
                       batchSize: 1, device: torch.CPU))
            {
                for (var update = 0; update < 500; update++)
                    Assert.True(await syncTrainer.TrainFromReplayAsync());
                Assert.Equal(500, syncTrainer.TrainStepCount);
            }
            Assert.False((await database.StringGetAsync($"{prefix}s11:visual:v1:model:state_dict")).IsNull);

            using (var warmupTrainer = new VisualDqnTrainer(repository, parameterServer, config,
                       batchSize: 1, device: torch.CPU))
            {
                warmupTrainer.SelectAction(observation, evaluation: true);
                Assert.True(await warmupTrainer.TrainFromReplayAsync());
            }

            using var process = Process.GetCurrentProcess();
            CollectAndRecord(0);
            var stopwatch = Stopwatch.StartNew();
            for (var iteration = 1; iteration <= iterations; iteration++)
            {
                var trainer = new VisualDqnTrainer(repository, parameterServer, config,
                    batchSize: 1, device: torch.CPU);
                trainer.SelectAction(observation, evaluation: true);
                Assert.True(await trainer.TrainFromReplayAsync());
                trainer.Dispose();
                Assert.Throws<ObjectDisposedException>(
                    () => trainer.SelectAction(observation, evaluation: true));

                if (iteration % 100 == 0)
                    CollectAndRecord(iteration);
            }
            stopwatch.Stop();

            _output.WriteLine(
                "S11 trainer resource soak: {0} sequential CPU trainer create/evaluate/train/dispose cycles; elapsed={1:F1}s; process private bytes by checkpoint={2}; managed bytes by checkpoint={3}. Test-only guardrails: private peak <= 1000000000 B, peak growth <= 384000000 B, final growth <= 352000000 B; post-GC managed peak <= 64 MiB and final growth <= 16 MiB. Not a production leak threshold or long-duration agent soak.",
                iterations, stopwatch.Elapsed.TotalSeconds,
                string.Join(",", checkpoints.Select(point => $"{point.Iteration}:{point.PrivateBytes}")),
                string.Join(",", checkpoints.Select(point => $"{point.Iteration}:{point.ManagedBytes}")));

            var baseline = checkpoints[0];
            var final = checkpoints[^1];
            var peakPrivateBytes = checkpoints.Max(point => point.PrivateBytes);
            var peakPrivateGrowth = Math.Max(0, peakPrivateBytes - baseline.PrivateBytes);
            var finalPrivateGrowth = Math.Max(0, final.PrivateBytes - baseline.PrivateBytes);
            var peakManagedBytes = checkpoints.Max(point => point.ManagedBytes);

            Assert.InRange(peakPrivateBytes, 0L, SoakPrivateBytesLimit);
            Assert.InRange(peakPrivateGrowth, 0L, SoakPrivateGrowthLimit);
            Assert.InRange(finalPrivateGrowth, 0L, SoakFinalPrivateGrowthLimit);
            Assert.InRange(peakManagedBytes, 0L, SoakManagedBytesLimit);
            Assert.True(final.ManagedBytes <= baseline.ManagedBytes + SoakFinalManagedGrowthLimit,
                $"Final post-GC managed memory grew by {final.ManagedBytes - baseline.ManagedBytes} bytes.");

            void CollectAndRecord(int iteration)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                process.Refresh();
                checkpoints.Add((iteration, process.PrivateMemorySize64, GC.GetTotalMemory(forceFullCollection: true)));
            }
        }
        finally
        {
            await DeletePrefixAsync(database, prefix);
        }
    }

    [LiveMGBASmokeFact]
    public async Task IsolatedLiveMGBASmokeExecutesOneDisabledZeroUpdateWithoutProgressRead()
    {
        var redisPort = GetRedisPort();
        var prefix = CreatePrefix();
        var processId = GetRequiredIntEnvironmentVariable("S11_TEST_MGBA_PID");
        var windowHandle = GetRequiredLongEnvironmentVariable("S11_TEST_MGBA_WINDOW_HANDLE");
        var emulatorPort = GetRequiredIntEnvironmentVariable("S11_TEST_MGBA_PORT");
        var viewport = GetRequiredViewport();
        var network = new NetworkConfig
        {
            Host = "127.0.0.1",
            Port = emulatorPort,
            TimeoutMs = 5_000,
            MaxRetries = 1,
            RetryDelayMs = 0
        };
        var redisConfig = new RedisConfig { KeyPrefix = prefix };
        using var redis = ConnectionMultiplexer.Connect($"127.0.0.1:{redisPort},connectTimeout=3000");
        using var repository = new RedisVisualExperienceRepository(redis, redisConfig,
            new VisualReplaySettings(2_000_000));
        var database = redis.GetDatabase();
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var stoppingRepository = new CancelAfterFirstPriorityUpdateRepository(repository, cancellation);
        var progressClient = new ForbiddenProgressEvidenceClient();
        using var emulatorConnection = new ConnectionManager(network);
        var protocol = new SocketProtocol(emulatorConnection, network);
        var countedEmulator = new CountingEmulatorClient(
            new MGBAEmulatorClient(network, protocol, new GameStateSerializer()));
        using var frameProvider = new WindowFrameProvider(
            new FrameBinding("s11-isolated-smoke", 0, "127.0.0.1", emulatorPort,
                processId, windowHandle, viewport),
            new Win32CaptureBackend());
        using var preprocessor = new VisionPreprocessorService();
        using var trainer = new VisualDqnTrainer(stoppingRepository, new ParameterServer(redis), redisConfig,
            device: torch.CPU);
        var state = new VisualAgentState(preprocessor);
        var progressConsumer = new EnvironmentProgressEvidenceConsumer(progressClient);
        var agent = new VisualExplorationAgent(countedEmulator, frameProvider, state, stoppingRepository,
            trainer, progressConsumer, NullLogger<VisualExplorationAgent>.Instance);

        try
        {
            var preflight = frameProvider.Capture();
            Assert.True(preflight.Success, preflight.Error);

            for (var index = 0; index < 31; index++)
                await repository.AddAsync(CreateExperience((byte)index));

            await agent.RunEpisodeAsync(cancellation);

            Assert.Equal(1, countedEmulator.ActionCount);
            Assert.Equal(0, countedEmulator.GameStateReadCount);
            Assert.Equal(1, stoppingRepository.AddCount);
            Assert.Equal(1, stoppingRepository.PriorityUpdateCount);
            Assert.Equal(1, trainer.TrainStepCount);
            Assert.Equal(0, progressClient.ReadCount);
            Assert.Equal(32, await database.StreamLengthAsync($"{prefix}s11:visual:v1:experiences"));

            var liveExperience = Assert.IsType<VisualExperienceV1>(stoppingRepository.LastAddedExperience);
            Assert.Equal(RewardContractVersion.DisabledZero, liveExperience.RewardContractVersion);
            Assert.Equal(0f, liveExperience.Reward);
            Assert.False(liveExperience.Done);
            Assert.Equal(VisualExperiencePolicy.FrameCount * VisualExperiencePolicy.FrameSize,
                liveExperience.StateFrames.Length);
            Assert.Equal(VisualExperiencePolicy.FrameSize, liveExperience.NextFrame.Length);
            Assert.InRange(await repository.GetMemoryUsageBytesAsync(), 1, 2_000_000);
            _output.WriteLine(
                "S11 isolated live mGBA smoke: one policy-selected action; one visual DisabledZero nonterminal transition; one CPU batch update; no GameState or progress-evidence reads; replay remained within the test-only 2000000-byte budget.");
        }
        finally
        {
            cancellation.Cancel();
            await DeletePrefixAsync(database, prefix);
        }
    }

    [RedisProcessWorkerFact]
    public async Task IndependentProcessReplayWriter()
    {
        var port = GetRedisPort();
        var prefix = Environment.GetEnvironmentVariable("S11_TEST_REDIS_PROCESS_PREFIX")
                     ?? throw new InvalidOperationException("Process worker prefix is required.");
        if (!int.TryParse(Environment.GetEnvironmentVariable("S11_TEST_REDIS_PROCESS_INDEX"),
                NumberStyles.None, CultureInfo.InvariantCulture, out var workerIndex) ||
            workerIndex is < 0 or >= 10)
            throw new InvalidOperationException("Process worker index must be between 0 and 9.");

        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port},connectTimeout=3000");
        using var repository = new RedisVisualExperienceRepository(connection,
            new RedisConfig { KeyPrefix = prefix }, new VisualReplaySettings(90_000));
        for (var write = 0; write < 4; write++)
            await repository.AddAsync(CreateExperience((byte)(workerIndex * 4 + write)));
    }

    [RedisVisualAgentWorkerFact]
    public async Task IndependentProcessVisualAgentWorker()
    {
        var port = GetRedisPort();
        var prefix = Environment.GetEnvironmentVariable("S11_TEST_REDIS_PROCESS_PREFIX")
                     ?? throw new InvalidOperationException("Process worker prefix is required.");
        if (!int.TryParse(Environment.GetEnvironmentVariable("S11_TEST_REDIS_PROCESS_INDEX"),
                NumberStyles.None, CultureInfo.InvariantCulture, out var workerIndex) ||
            workerIndex is < 0 or >= 10)
            throw new InvalidOperationException("Process worker index must be between 0 and 9.");

        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port},connectTimeout=3000");
        var config = new RedisConfig { KeyPrefix = prefix };
        using var repository = new RedisVisualExperienceRepository(connection, config,
            new VisualReplaySettings(2_000_000));
        using var trainer = new VisualDqnTrainer(repository, new ParameterServer(connection), config,
            batchSize: 32, device: torch.CPU);

        var action = trainer.SelectAction(CreateVisualObservation(), evaluation: true);
        if ((int)action is < 0 or >= VisualExperiencePolicy.ActionCount)
            throw new InvalidOperationException($"Worker {workerIndex} selected an unsupported action.");
        for (var update = 0; update < VisualAgentUpdatesPerWorker; update++)
        {
            await repository.AddAsync(CreateExperience((byte)(workerIndex * VisualAgentUpdatesPerWorker + update)));
            if (!await trainer.TrainFromReplayAsync() || trainer.TrainStepCount != update + 1)
                throw new InvalidOperationException(
                    $"Worker {workerIndex} did not complete learner update {update + 1}.");
        }
    }

    [RedisIntegrationFact]
    public async Task RebuildFiltersUnknownSchemaAndLeavesLegacyKeysAndPayloadUnchanged()
    {
        var port = GetRedisPort();
        var prefix = CreatePrefix();
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port},connectTimeout=3000");
        var config = new RedisConfig { KeyPrefix = prefix };
        var database = connection.GetDatabase();
        var validKey = $"{prefix}s11:visual:v1:experiences";
        var priorityKey = $"{prefix}s11:visual:v1:priorities";
        var statusKey = $"{prefix}s11:visual:v1:status";
        var legacyStreamKey = $"{prefix}exp:stream";
        var legacyModelKey = $"{prefix}model:state_dict";

        try
        {
            await database.StringSetAsync(legacyStreamKey, "legacy-stream");
            await database.StringSetAsync(legacyModelKey, "legacy-model");
            using (var repository = new RedisVisualExperienceRepository(connection, config,
                       new VisualReplaySettings(1_000_000)))
                await repository.AddAsync(CreateExperience(3));

            var unknownPayload = MessagePackSerializer.Serialize(new VisualExperienceV1
            {
                SchemaVersion = 2,
                StateFrames = new byte[4 * VisualExperiencePolicy.FrameSize],
                NextFrame = new byte[VisualExperiencePolicy.FrameSize],
                ActionHistory = [0, 0, 0, 0],
                RewardContractVersion = RewardContractVersion.DisabledZero,
                Priority = 1f
            });
            var unknownId = await database.StreamAddAsync(validKey, [new NameValueEntry("data", unknownPayload)]);
            await database.HashSetAsync($"{prefix}s11:visual:v1:priority-values", unknownId.ToString(), "1");
            await database.SortedSetAddAsync(priorityKey, unknownId.ToString(), 1);
            await database.KeyDeleteAsync(priorityKey);
            await database.KeyDeleteAsync(statusKey);

            using var restarted = new RedisVisualExperienceRepository(connection, config,
                new VisualReplaySettings(1_000_000));
            var sampled = await restarted.SampleAsync(64);
            var unknownEntry = Assert.Single(await database.StreamRangeAsync(validKey, unknownId, unknownId));

            Assert.Single(sampled);
            Assert.True(VisualExperiencePolicy.IsEligible(sampled[0]));
            Assert.Equal(unknownPayload, (byte[]?)unknownEntry["data"]);
            Assert.Equal("legacy-stream", await database.StringGetAsync(legacyStreamKey));
            Assert.Equal("legacy-model", await database.StringGetAsync(legacyModelKey));
        }
        finally
        {
            await DeletePrefixAsync(database, prefix);
        }
    }

    [RedisIntegrationFact]
    public async Task WrongTypeNamespaceCollisionFailsWithoutChangingTheKey()
    {
        var port = GetRedisPort();
        var prefix = CreatePrefix();
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port},connectTimeout=3000");
        var database = connection.GetDatabase();
        var streamKey = $"{prefix}s11:visual:v1:experiences";
        try
        {
            await database.StringSetAsync(streamKey, "preserve-me");
            using var repository = new RedisVisualExperienceRepository(connection,
                new RedisConfig { KeyPrefix = prefix }, new VisualReplaySettings(1_000_000));

            await Assert.ThrowsAsync<InvalidDataException>(() => repository.AddAsync(CreateExperience(1)));

            Assert.Equal("preserve-me", await database.StringGetAsync(streamKey));
        }
        finally
        {
            await DeletePrefixAsync(database, prefix);
        }
    }

    [RedisIntegrationFact]
    public async Task TrainerEvaluatesWithoutReplayMutationAndPerformsDoubleDqnUpdate()
    {
        var port = GetRedisPort();
        var prefix = CreatePrefix();
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port},connectTimeout=3000");
        var config = new RedisConfig { KeyPrefix = prefix };
        var database = connection.GetDatabase();
        using var repository = new RedisVisualExperienceRepository(connection, config,
            new VisualReplaySettings(1_000_000));
        using var trainer = new VisualDqnTrainer(repository, new ParameterServer(connection), config,
            batchSize: 4);
        var deviceField = typeof(VisualDqnTrainer).GetField("_device",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Assert.NotNull(deviceField);
        Assert.Equal(torch.CPU, Assert.IsType<torch.Device>(deviceField.GetValue(trainer)));

        try
        {
            var snapshot = new VisualObservationSnapshot(
                new byte[4 * VisualExperiencePolicy.FrameSize], [0, 0, 0, 0], 0);
            var beforeEvaluation = await repository.GetMemoryUsageBytesAsync();
            var firstAction = trainer.SelectAction(snapshot, evaluation: true);
            var secondAction = trainer.SelectAction(snapshot, evaluation: true);

            Assert.Equal(firstAction, secondAction);
            Assert.Equal(0, trainer.TrainStepCount);
            Assert.Equal(beforeEvaluation, await repository.GetMemoryUsageBytesAsync());

            await Task.WhenAll(Enumerable.Range(0, 4)
                .Select(index => repository.AddAsync(CreateExperience((byte)index))));
            Assert.True(await trainer.TrainFromReplayAsync());
            Assert.Equal(1, trainer.TrainStepCount);
            Assert.NotEmpty(await repository.SamplePrioritizedAsync(4));
            Assert.True((await database.StringGetAsync($"{prefix}s11:visual:v1:model:state_dict")).IsNull);
        }
        finally
        {
            await DeletePrefixAsync(database, prefix);
        }
    }

    [Fact]
    public void DeterministicActorActionIsInvariantToEnvironmentOnlyPerturbations()
    {
        var config = new RedisConfig();
        using var trainer = new VisualDqnTrainer(
            new NeverUsedVisualExperienceRepository(), new NeverUsedParameterServer(), config,
            batchSize: 4, device: torch.CPU, randomSeed: 7);
        var environments = new[] { CreateEnvironmentFixture(0), CreateEnvironmentFixture(1) };
        var observations = new[] { CreateVisualObservation(), CreateVisualObservation() };

        AssertEnvironmentFixturesDiffer(environments[0], environments[1]);
        Assert.Equal(observations[0].Frames, observations[1].Frames);
        Assert.Equal(observations[0].ActionHistory, observations[1].ActionHistory);
        Assert.Equal(observations[0].ActionValidityMask, observations[1].ActionValidityMask);

        var reports = environments.Select(environment =>
            VisualEpisodeMetricsFactory.Create(environment.Progress, 0, null)).ToArray();
        Assert.NotEqual(reports[0].BadgeIds, reports[1].BadgeIds);
        Assert.All(reports, report => Assert.Equal(0f, report.ProgressRewardTotal));
        Assert.All(reports, report => Assert.False(report.CompletionVerified));

        var experiences = environments.Select((environment, index) =>
        {
            var experience = CreateExperience((byte)index);
            experience.Reward = environment.Reward;
            experience.Done = environment.Reward > 0;
            return experience;
        }).ToArray();
        Assert.True(VisualExperiencePolicy.IsEligible(experiences[0]));
        Assert.False(VisualExperiencePolicy.IsEligible(experiences[1]));

        var actions = observations
            .Select(observation => trainer.SelectAction(observation, evaluation: true))
            .ToArray();
        Assert.Equal(actions[0], actions[1]);
    }

    private static VisualExperienceV1 CreateExperience(byte value) => new()
    {
        StateFrames = Enumerable.Repeat(value, 4 * VisualExperiencePolicy.FrameSize).ToArray(),
        NextFrame = Enumerable.Repeat(value, VisualExperiencePolicy.FrameSize).ToArray(),
        ActionHistory = [0, 0, 0, 0],
        ActionValidityMask = 0,
        Action = ActionType.Up,
        Reward = 0,
        Done = false,
        RewardContractVersion = RewardContractVersion.DisabledZero,
        Priority = 1f
    };

    private static VisualObservationSnapshot CreateVisualObservation()
    {
        using var preprocessor = new VisionPreprocessorService();
        var state = new VisualAgentState(preprocessor);
        VisualObservationSnapshot? observation = null;
        foreach (var value in new byte[] { 13, 65, 131, 255 })
        {
            var pixels = new byte[84 * 84 * 3];
            Array.Fill(pixels, value);
            var frame = new Frame(84, 84, pixels, "fixed-test-source", DateTimeOffset.UnixEpoch);
            observation = state.Observe(new FrameCapture(frame, null));
        }

        return observation ?? throw new InvalidOperationException("Synthetic visual history was not ready.");
    }

    private static EnvironmentFixture CreateEnvironmentFixture(int variant)
    {
        var value = variant == 0 ? 0 : byte.MaxValue;
        var gameState = new GameStateResponse
        {
            Hp = value,
            Map = value,
            X = value,
            Y = value,
            Badges = value,
            Money = value,
            Direction = value,
            Party =
            [
                new PokemonData
                {
                    Species = value,
                    Level = value,
                    Status = value,
                    CurrentHp = value,
                    MaxHp = value,
                    Attack = value,
                    Defense = value,
                    Speed = value,
                    Special = value,
                    Exists = variant != 0
                }
            ],
            InBattle = variant != 0,
            InTrainerBattle = variant != 0,
            BattleWon = variant != 0
        };
        var facts = new ProgressEvidenceFacts(
            (byte)value,
            (byte)value,
            variant != 0,
            variant != 0,
            variant != 0,
            variant != 0);
        var progress = new ProgressEvidenceResult(
            ProgressEvidenceOutcome.Available,
            new ProgressEvidenceSample(
                $"test-build-{variant}", $"test-source-{variant}", (ulong)(variant + 1),
                (ulong)(variant + 1), variant + 1, $"test-rom-{variant}", $"test-map-{variant}", facts));
        var ledger = new ProgressRewardLedgerSnapshot(
            $"test-playthrough-{variant}", $"test-rom-{variant}", $"test-map-{variant}",
            $"test-catalog-{variant}", variant,
            variant == 0 ? Array.Empty<string>() : new[] { "badge_1" },
            variant != 0, $"test-source-{variant}", (ulong)(variant + 1), (ulong)(variant + 1));
        return new EnvironmentFixture(gameState, progress, ledger, variant == 0 ? 0f : 8f);
    }

    private static void AssertEnvironmentFixturesDiffer(EnvironmentFixture first, EnvironmentFixture second)
    {
        Assert.NotEqual(first.GameState.Hp, second.GameState.Hp);
        Assert.NotEqual(first.GameState.Map, second.GameState.Map);
        Assert.NotEqual(first.GameState.X, second.GameState.X);
        Assert.NotEqual(first.GameState.Y, second.GameState.Y);
        Assert.NotEqual(first.GameState.Badges, second.GameState.Badges);
        Assert.NotEqual(first.GameState.Money, second.GameState.Money);
        Assert.NotEqual(first.GameState.Direction, second.GameState.Direction);
        Assert.NotEqual(first.GameState.Party[0].Species, second.GameState.Party[0].Species);
        Assert.NotEqual(first.GameState.Party[0].Level, second.GameState.Party[0].Level);
        Assert.NotEqual(first.GameState.Party[0].Status, second.GameState.Party[0].Status);
        Assert.NotEqual(first.GameState.Party[0].CurrentHp, second.GameState.Party[0].CurrentHp);
        Assert.NotEqual(first.GameState.Party[0].MaxHp, second.GameState.Party[0].MaxHp);
        Assert.NotEqual(first.GameState.Party[0].Attack, second.GameState.Party[0].Attack);
        Assert.NotEqual(first.GameState.Party[0].Defense, second.GameState.Party[0].Defense);
        Assert.NotEqual(first.GameState.Party[0].Speed, second.GameState.Party[0].Speed);
        Assert.NotEqual(first.GameState.Party[0].Special, second.GameState.Party[0].Special);
        Assert.NotEqual(first.GameState.Party[0].Exists, second.GameState.Party[0].Exists);
        Assert.NotEqual(first.GameState.InBattle, second.GameState.InBattle);
        Assert.NotEqual(first.GameState.InTrainerBattle, second.GameState.InTrainerBattle);
        Assert.NotEqual(first.GameState.BattleWon, second.GameState.BattleWon);
        var firstFacts = first.Progress.Sample!.Facts;
        var secondFacts = second.Progress.Sample!.Facts;
        Assert.NotEqual(firstFacts.BadgesMask, secondFacts.BadgesMask);
        Assert.NotEqual(firstFacts.HallOfFameTeamCount, secondFacts.HallOfFameTeamCount);
        Assert.NotEqual(firstFacts.EventGotStarter, secondFacts.EventGotStarter);
        Assert.NotEqual(firstFacts.EventGotPokedex, secondFacts.EventGotPokedex);
        Assert.NotEqual(firstFacts.EventBeatChampionRival, secondFacts.EventBeatChampionRival);
        Assert.NotEqual(firstFacts.PostCreditsReturn, secondFacts.PostCreditsReturn);
        var firstSample = first.Progress.Sample;
        var secondSample = second.Progress.Sample;
        Assert.NotEqual(firstSample.ProducerBuildId, secondSample.ProducerBuildId);
        Assert.NotEqual(firstSample.SourceId, secondSample.SourceId);
        Assert.NotEqual(firstSample.Generation, secondSample.Generation);
        Assert.NotEqual(firstSample.Sequence, secondSample.Sequence);
        Assert.NotEqual(firstSample.RomSize, secondSample.RomSize);
        Assert.NotEqual(firstSample.RomSha256, secondSample.RomSha256);
        Assert.NotEqual(firstSample.ReadMapId, secondSample.ReadMapId);
        Assert.NotEqual(first.Ledger.PlaythroughId, second.Ledger.PlaythroughId);
        Assert.NotEqual(first.Ledger.RomSha256, second.Ledger.RomSha256);
        Assert.NotEqual(first.Ledger.ReadMapId, second.Ledger.ReadMapId);
        Assert.NotEqual(first.Ledger.RewardCatalogVersion, second.Ledger.RewardCatalogVersion);
        Assert.NotEqual(first.Ledger.Version, second.Ledger.Version);
        Assert.NotEqual(first.Ledger.AchievementIds.Count, second.Ledger.AchievementIds.Count);
        Assert.NotEqual(first.Ledger.BaselineEstablished, second.Ledger.BaselineEstablished);
        Assert.NotEqual(first.Ledger.LastEvidenceSourceId, second.Ledger.LastEvidenceSourceId);
        Assert.NotEqual(first.Ledger.LastEvidenceGeneration, second.Ledger.LastEvidenceGeneration);
        Assert.NotEqual(first.Ledger.LastEvidenceSequence, second.Ledger.LastEvidenceSequence);
        Assert.NotEqual(first.Ledger, second.Ledger);
        Assert.NotEqual(first.Reward, second.Reward);
    }

    private sealed class NeverUsedVisualExperienceRepository : IVisualExperienceRepository
    {
        public Task AddAsync(VisualExperienceV1 experience, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Actor evaluation must not access replay.");

        public Task<IReadOnlyList<VisualExperienceV1>> SampleAsync(
            int count, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Actor evaluation must not access replay.");

        public Task<IReadOnlyList<VisualExperienceV1>> SamplePrioritizedAsync(
            int count, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Actor evaluation must not access replay.");

        public Task UpdatePrioritiesAsync(
            IEnumerable<VisualExperienceV1> experiences, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Actor evaluation must not access replay.");

        public Task<long> GetMemoryUsageBytesAsync(CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Actor evaluation must not access replay.");
    }

    private sealed class NeverUsedParameterServer : IParameterServer
    {
        public Task<Dictionary<string, torch.Tensor>?> PullStateDict(string key) =>
            throw new InvalidOperationException("Actor evaluation must not access the parameter server.");

        public void PushStateDict(Dictionary<string, torch.Tensor> stateDict, string key) =>
            throw new InvalidOperationException("Actor evaluation must not access the parameter server.");
    }

    private sealed record EnvironmentFixture(
        GameStateResponse GameState,
        ProgressEvidenceResult Progress,
        ProgressRewardLedgerSnapshot Ledger,
        float Reward);

    private static int GetRedisPort()
    {
        var value = Environment.GetEnvironmentVariable("S11_TEST_REDIS_PORT");
        if (int.TryParse(value, out var port) && port is > 0 and <= 65535)
            return port;
        throw new InvalidOperationException(
            "Set S11_TEST_REDIS_PORT only while an isolated disposable Redis instance is running.");
    }

    private static ConnectionMultiplexer[] ConnectIndependentClients(int port, int count)
    {
        var connections = new List<ConnectionMultiplexer>(count);
        try
        {
            for (var index = 0; index < count; index++)
                connections.Add(ConnectionMultiplexer.Connect($"127.0.0.1:{port},connectTimeout=3000"));
            return connections.ToArray();
        }
        catch
        {
            foreach (var connection in connections)
                connection.Dispose();
            throw;
        }
    }

    private static async Task RunReplayWorkerAsync(int port, string prefix, int workerIndex)
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        startInfo.ArgumentList.Add("vstest");
        startInfo.ArgumentList.Add(typeof(RedisVisualExperienceRepositoryTests).Assembly.Location);
        startInfo.ArgumentList.Add(
            "--TestCaseFilter:FullyQualifiedName~RedisVisualExperienceRepositoryTests.IndependentProcessReplayWriter");
        startInfo.Environment["S11_TEST_REDIS_PORT"] = port.ToString(CultureInfo.InvariantCulture);
        startInfo.Environment["S11_TEST_REDIS_PROCESS_WORKER"] = "1";
        startInfo.Environment["S11_TEST_REDIS_PROCESS_PREFIX"] = prefix;
        startInfo.Environment["S11_TEST_REDIS_PROCESS_INDEX"] = workerIndex.ToString(CultureInfo.InvariantCulture);

        using var process = Process.Start(startInfo)
                            ?? throw new InvalidOperationException("Could not start Redis replay worker process.");
        var standardOutput = process.StandardOutput.ReadToEndAsync();
        var standardError = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
            throw new TimeoutException("A Redis replay worker process exceeded its 60-second limit.");
        }

        var output = await standardOutput;
        var error = await standardError;
        if (process.ExitCode != 0)
            throw new InvalidOperationException(
                $"Redis replay worker {workerIndex} failed with exit code {process.ExitCode}: {error}{output}");
    }

    private static async Task RunVisualAgentWorkerAsync(int port, string prefix, int workerIndex)
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        startInfo.ArgumentList.Add("vstest");
        startInfo.ArgumentList.Add(typeof(RedisVisualExperienceRepositoryTests).Assembly.Location);
        startInfo.ArgumentList.Add(
            "--TestCaseFilter:FullyQualifiedName~RedisVisualExperienceRepositoryTests.IndependentProcessVisualAgentWorker");
        startInfo.Environment["S11_TEST_REDIS_PORT"] = port.ToString(CultureInfo.InvariantCulture);
        startInfo.Environment["S11_TEST_REDIS_PROCESS_WORKER"] = "visual-agent";
        startInfo.Environment["S11_TEST_REDIS_PROCESS_PREFIX"] = prefix;
        startInfo.Environment["S11_TEST_REDIS_PROCESS_INDEX"] = workerIndex.ToString(CultureInfo.InvariantCulture);

        using var process = Process.Start(startInfo)
                            ?? throw new InvalidOperationException("Could not start visual agent worker process.");
        var standardOutput = process.StandardOutput.ReadToEndAsync();
        var standardError = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(120));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
            throw new TimeoutException($"Visual agent worker {workerIndex} exceeded its 120-second limit.");
        }

        var output = await standardOutput;
        var error = await standardError;
        if (process.ExitCode != 0)
            throw new InvalidOperationException(
                $"Visual agent worker {workerIndex} failed with exit code {process.ExitCode}: {error}{output}");
    }

    private static string CreatePrefix() => $"s11-test-{Guid.NewGuid():N}:";

    private static int GetRequiredIntEnvironmentVariable(string name) =>
        int.TryParse(Environment.GetEnvironmentVariable(name), NumberStyles.Integer,
            CultureInfo.InvariantCulture, out var value) && value > 0
            ? value
            : throw new InvalidOperationException($"Set {name} to a positive integer for the isolated live mGBA smoke.");

    private static long GetRequiredLongEnvironmentVariable(string name) =>
        long.TryParse(Environment.GetEnvironmentVariable(name), NumberStyles.Integer,
            CultureInfo.InvariantCulture, out var value) && value > 0
            ? value
            : throw new InvalidOperationException($"Set {name} to a positive integer for the isolated live mGBA smoke.");

    private static FrameRegion GetRequiredViewport()
    {
        var parts = (Environment.GetEnvironmentVariable("S11_TEST_MGBA_VIEWPORT") ?? string.Empty)
            .Split(',', StringSplitOptions.TrimEntries);
        if (parts.Length != 4 || !parts.All(part => int.TryParse(part, NumberStyles.Integer,
                CultureInfo.InvariantCulture, out _)))
            throw new InvalidOperationException(
                "Set S11_TEST_MGBA_VIEWPORT as x,y,width,height in physical client pixels.");
        var values = parts.Select(part => int.Parse(part, CultureInfo.InvariantCulture)).ToArray();
        return new FrameRegion(values[0], values[1], values[2], values[3]);
    }

    private static async Task DeletePrefixAsync(IDatabase database, string prefix)
    {
        var server = database.Multiplexer.GetServer(database.Multiplexer.GetEndPoints()[0]);
        var keys = server.Keys(database.Database, $"{prefix}*").ToArray();
        if (keys.Length > 0)
            await database.KeyDeleteAsync(keys);
    }

    public sealed class RedisIntegrationFactAttribute : FactAttribute
    {
        public RedisIntegrationFactAttribute()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("S11_TEST_REDIS_PORT")))
                Skip = "Set S11_TEST_REDIS_PORT only while an isolated disposable Redis instance is running.";
        }
    }

    public sealed class RedisProcessWorkerFactAttribute : FactAttribute
    {
        public RedisProcessWorkerFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("S11_TEST_REDIS_PROCESS_WORKER") != "1")
                Skip = "This test runs only as a child worker of the isolated Redis process-stress test.";
        }
    }

    public sealed class RedisVisualAgentWorkerFactAttribute : FactAttribute
    {
        public RedisVisualAgentWorkerFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("S11_TEST_REDIS_PROCESS_WORKER") != "visual-agent")
                Skip = "This test runs only as a child worker of the isolated S11 visual-agent workload.";
        }
    }

    public sealed class RedisExtendedIntegrationFactAttribute : FactAttribute
    {
        public RedisExtendedIntegrationFactAttribute()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("S11_TEST_REDIS_PORT")))
                Skip = "Set S11_TEST_REDIS_PORT only while an isolated disposable Redis instance is running.";
            else if (Environment.GetEnvironmentVariable("S11_RUN_EXTENDED_TESTS") != "1")
                Skip = "Set S11_RUN_EXTENDED_TESTS=1 to run bounded S11 resource/workload tests against disposable Redis.";
        }
    }

    public sealed class LiveMGBASmokeFactAttribute : FactAttribute
    {
        public LiveMGBASmokeFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("S11_RUN_LIVE_MGBA") != "1")
                Skip = "Set S11_RUN_LIVE_MGBA=1 only after explicitly approving an isolated one-step smoke.";
            else if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("S11_TEST_REDIS_PORT")))
                Skip = "Set S11_TEST_REDIS_PORT only while an isolated disposable Redis instance is running.";
        }
    }

    private sealed class CancelAfterFirstPriorityUpdateRepository(
        IVisualExperienceRepository inner,
        CancellationTokenSource cancellation) : IVisualExperienceRepository
    {
        public int AddCount { get; private set; }
        public int PriorityUpdateCount { get; private set; }
        public VisualExperienceV1? LastAddedExperience { get; private set; }

        public async Task AddAsync(VisualExperienceV1 experience, CancellationToken cancellationToken = default)
        {
            await inner.AddAsync(experience, cancellationToken);
            LastAddedExperience = experience;
            AddCount++;
        }

        public Task<IReadOnlyList<VisualExperienceV1>> SampleAsync(int count,
            CancellationToken cancellationToken = default) => inner.SampleAsync(count, cancellationToken);

        public Task<IReadOnlyList<VisualExperienceV1>> SamplePrioritizedAsync(int count,
            CancellationToken cancellationToken = default) => inner.SamplePrioritizedAsync(count, cancellationToken);

        public async Task UpdatePrioritiesAsync(IEnumerable<VisualExperienceV1> experiences,
            CancellationToken cancellationToken = default)
        {
            await inner.UpdatePrioritiesAsync(experiences, cancellationToken);
            PriorityUpdateCount++;
            cancellation.Cancel();
        }

        public Task<long> GetMemoryUsageBytesAsync(CancellationToken cancellationToken = default) =>
            inner.GetMemoryUsageBytesAsync(cancellationToken);
    }

    private sealed class CountingEmulatorClient(IEmulatorClient inner) : IEmulatorClient
    {
        public int CurrentPort => inner.CurrentPort;
        public int ActionCount { get; private set; }
        public int GameStateReadCount { get; private set; }

        public GameStateResponse GetGameState()
        {
            GameStateReadCount++;
            throw new InvalidOperationException("The visual smoke must not read RAM-backed game state.");
        }

        public void SendButtonCommand(Buttons button)
        {
            inner.SendButtonCommand(button);
            ActionCount++;
        }
    }

    private sealed class ForbiddenProgressEvidenceClient : IProgressEvidenceClient
    {
        public int ReadCount { get; private set; }

        public Task<ProgressEvidenceResult> ReadProgressEvidenceAsync(
            CancellationToken cancellationToken = default)
        {
            ReadCount++;
            throw new InvalidOperationException("The one-step smoke must not read S10 progress evidence.");
        }
    }
}
