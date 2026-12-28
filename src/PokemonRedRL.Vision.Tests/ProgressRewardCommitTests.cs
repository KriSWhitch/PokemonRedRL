using MessagePack;
using PokemonRedRL.Models.Experience;
using PokemonRedRL.Models.Configuration;
using PokemonRedRL.Models.Services;
using StackExchange.Redis;
using Xunit;

namespace PokemonRedRL.Vision.Tests;

public sealed class ProgressRewardCommitTests
{
    [RedisIntegrationFact]
    public async Task CommitStoresLedgerAndExperienceTogetherAndRetriesIdempotently()
    {
        var port = GetIsolatedRedisPort();
        var keyPrefix = CreateKeyPrefix();
        var playthroughId = $"s22test_{Guid.NewGuid():N}";
        var key = ProgressRewardCommitProtocol.CreateLedgerKey(playthroughId, keyPrefix);
        using var repository = new RedisExperienceRepository(new RedisConfig
            { Host = "127.0.0.1", Port = port, KeyPrefix = keyPrefix });
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port}");
        var database = connection.GetDatabase();

        try
        {
            var request = CreateRequest(playthroughId, null, [], 1, 0, false);
            var first = await repository.CommitProgressRewardAsync(request);
            var retry = await repository.CommitProgressRewardAsync(request);

            Assert.Equal(ProgressRewardCommitStatus.Committed, first.Status);
            Assert.Equal(ProgressRewardCommitStatus.AlreadyCommitted, retry.Status);
            Assert.Equal(first.CommitId, retry.CommitId);

            var fields = await database.HashGetAllAsync(key);
            Assert.Contains(fields, field => field.Name == "ledger");
            Assert.Contains(fields, field => field.Name == "ledgerVersion" && field.Value == "1");
            Assert.Contains(fields, field => field.Name == $"commit:{first.CommitId}");

            var sampled = await repository.SampleCommittedProgressAsync(playthroughId, 10);
            var experience = Assert.Single(sampled);
            Assert.Equal(RewardContractVersion.QualifiedProgressV1, experience.RewardContractVersion);
            Assert.Equal(0f, experience.Reward);
        }
        finally
        {
            await database.KeyDeleteAsync(key);
        }
    }

    [RedisIntegrationFact]
    public async Task ConcurrentClaimsFromSameLedgerVersionCannotBothCommit()
    {
        var port = GetIsolatedRedisPort();
        var keyPrefix = CreateKeyPrefix();
        var playthroughId = $"s22test_{Guid.NewGuid():N}";
        var key = ProgressRewardCommitProtocol.CreateLedgerKey(playthroughId, keyPrefix);
        using var repository = new RedisExperienceRepository(new RedisConfig
            { Host = "127.0.0.1", Port = port, KeyPrefix = keyPrefix });
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port}");
        var database = connection.GetDatabase();

        try
        {
            var baseline = CreateRequest(playthroughId, null, [], 1, 0, false);
            Assert.Equal(
                ProgressRewardCommitStatus.Committed,
                (await repository.CommitProgressRewardAsync(baseline)).Status);

            var expected = baseline.NextLedger;
            var firstClaim = CreateRequest(playthroughId, expected, ["badge_1"], 2, 1, false);
            var competingClaim = CreateRequest(playthroughId, expected, ["badge_2"], 3, 1, false);
            var results = await Task.WhenAll(
                repository.CommitProgressRewardAsync(firstClaim),
                repository.CommitProgressRewardAsync(competingClaim));

            Assert.Single(results, result => result.Status == ProgressRewardCommitStatus.Committed);
            Assert.Single(results, result => result.Status == ProgressRewardCommitStatus.Conflict);
            Assert.Equal("2", await database.HashGetAsync(key, "ledgerVersion"));
            Assert.Equal(2, (await repository.SampleCommittedProgressAsync(playthroughId, 10)).Count);
        }
        finally
        {
            await database.KeyDeleteAsync(key);
        }
    }

    [RedisIntegrationFact]
    public async Task LedgerCanBeReloadedForTheSamePlaythroughAfterRepositoryRestart()
    {
        var port = GetIsolatedRedisPort();
        var keyPrefix = CreateKeyPrefix();
        var playthroughId = $"s22test_{Guid.NewGuid():N}";
        var key = ProgressRewardCommitProtocol.CreateLedgerKey(playthroughId, keyPrefix);
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port}");
        var database = connection.GetDatabase();

        try
        {
            using (var firstRepository = new RedisExperienceRepository(new RedisConfig
                { Host = "127.0.0.1", Port = port, KeyPrefix = keyPrefix }))
            {
                var baseline = CreateRequest(playthroughId, null, [], 1, 0, false);
                Assert.Equal(
                    ProgressRewardCommitStatus.Committed,
                    (await firstRepository.CommitProgressRewardAsync(baseline)).Status);
            }

            using var resumedRepository = new RedisExperienceRepository(new RedisConfig
                { Host = "127.0.0.1", Port = port, KeyPrefix = keyPrefix });
            var restoredLedger = await resumedRepository.LoadProgressRewardLedgerAsync(playthroughId);
            Assert.NotNull(restoredLedger);
            Assert.Equal(1, restoredLedger.Version);
            Assert.Empty(restoredLedger.AchievementIds);

            var next = CreateRequest(playthroughId, restoredLedger, ["badge_1"], 2, 1, false);
            Assert.Equal(
                ProgressRewardCommitStatus.Committed,
                (await resumedRepository.CommitProgressRewardAsync(next)).Status);

            var reloaded = await resumedRepository.LoadProgressRewardLedgerAsync(playthroughId);
            Assert.NotNull(reloaded);
            Assert.Contains("badge_1", reloaded.AchievementIds);
            Assert.Equal(2, reloaded.Version);

            await database.HashSetAsync(key, "catalogVersion", "unsupported-catalog");
            await Assert.ThrowsAsync<InvalidDataException>(
                () => resumedRepository.LoadProgressRewardLedgerAsync(playthroughId));
        }
        finally
        {
            await database.KeyDeleteAsync(key);
        }
    }

    [RedisIntegrationFact]
    public async Task LostCommitResponseIsReconciledFromTheSameDeterministicCommit()
    {
        var port = GetIsolatedRedisPort();
        var keyPrefix = CreateKeyPrefix();
        var playthroughId = $"s22test_{Guid.NewGuid():N}";
        var key = ProgressRewardCommitProtocol.CreateLedgerKey(playthroughId, keyPrefix);
        using var repository = new LostResponseRedisExperienceRepository(new RedisConfig
            { Host = "127.0.0.1", Port = port, KeyPrefix = keyPrefix });
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port}");
        var database = connection.GetDatabase();

        try
        {
            var request = CreateRequest(playthroughId, null, [], 1, 0, false);
            var result = await repository.CommitProgressRewardAsync(request);

            Assert.Equal(ProgressRewardCommitStatus.AlreadyCommitted, result.Status);
            Assert.Equal(1, await database.HashGetAsync(key, "ledgerVersion"));
            Assert.Single(await repository.SampleCommittedProgressAsync(playthroughId, 10));
        }
        finally
        {
            await database.KeyDeleteAsync(key);
        }
    }

    [RedisIntegrationFact]
    public async Task RandomAndPrioritizedSamplingExcludeLegacyReplayWithoutRewritingIt()
    {
        var port = GetIsolatedRedisPort();
        var keyPrefix = CreateKeyPrefix();
        using var repository = new RedisExperienceRepository(new RedisConfig
            { Host = "127.0.0.1", Port = port, KeyPrefix = keyPrefix });
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port}");
        var database = connection.GetDatabase();
        var legacyId = Guid.NewGuid();
        var legacyPayload = MessagePackSerializer.Serialize(
            new ProgressRewardSafetyTests.LegacyModelExperience
            {
                Id = legacyId,
                Weight = 1,
                StateBytes = [1],
                Action = 0,
                Reward = 2,
                NextStateBytes = [2],
                Done = false
            });
        var accepted = new ModelExperience
        {
            StateBytes = [3],
            NextStateBytes = [4],
            Reward = 0,
            Done = false,
            RewardContractVersion = RewardContractVersion.DisabledZero
        };

        try
        {
            await database.StreamAddAsync($"{keyPrefix}exp:stream",
            [
                new NameValueEntry("id", legacyId.ToString()),
                new NameValueEntry("data", legacyPayload),
                new NameValueEntry("priority", 1f)
            ]);
            await database.SortedSetAddAsync($"{keyPrefix}exp:priorities", legacyId.ToString(), 1f);
            await repository.AddAsync(accepted);

            var randomSample = await repository.SampleAsync(10);
            var prioritizedSample = await repository.SamplePrioritizedAsync(10);
            var streamEntries = await database.StreamRangeAsync($"{keyPrefix}exp:stream");
            var storedLegacyEntry = Assert.Single(
                streamEntries, entry => entry["id"] == legacyId.ToString());
            var storedLegacyPayload = (byte[]?)storedLegacyEntry["data"]
                ?? throw new InvalidDataException("Stored legacy experience payload is missing.");

            Assert.Equal(new[] { accepted.Id }, randomSample.Select(experience => experience.Id));
            Assert.Equal(new[] { accepted.Id }, prioritizedSample.Select(experience => experience.Id));
            Assert.Equal(legacyPayload, storedLegacyPayload);
        }
        finally
        {
            await database.KeyDeleteAsync($"{keyPrefix}exp:stream");
            await database.KeyDeleteAsync($"{keyPrefix}exp:priorities");
        }
    }

    [RedisIntegrationFact]
    public async Task CommitRejectsWrongRedisKeyTypeBeforeAnyLedgerMutation()
    {
        var port = GetIsolatedRedisPort();
        var keyPrefix = CreateKeyPrefix();
        var playthroughId = $"s22test_{Guid.NewGuid():N}";
        var key = ProgressRewardCommitProtocol.CreateLedgerKey(playthroughId, keyPrefix);
        using var repository = new RedisExperienceRepository(new RedisConfig
            { Host = "127.0.0.1", Port = port, KeyPrefix = keyPrefix });
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port}");
        var database = connection.GetDatabase();

        try
        {
            await database.StringSetAsync(key, "protected");
            var request = CreateRequest(playthroughId, null, [], 1, 0, false);

            await Assert.ThrowsAsync<RedisServerException>(
                () => repository.CommitProgressRewardAsync(request));

            Assert.Equal("protected", await database.StringGetAsync(key));
        }
        finally
        {
            await database.KeyDeleteAsync(key);
        }
    }

    [Fact]
    public void InvalidProgressRewardCommitIsRejectedBeforeRedisAccess()
    {
        var request = CreateRequest($"s22test_{Guid.NewGuid():N}", null, [], 1, 1, false);
        request.Experience.Reward = 1f;

        Assert.Throws<InvalidDataException>(() => ProgressRewardCommitProtocol.Validate(request));
    }

    private static int GetIsolatedRedisPort()
    {
        var value = Environment.GetEnvironmentVariable("S22_TEST_REDIS_PORT");
        if (int.TryParse(value, out var port) && port is > 0 and <= 65535)
            return port;
        throw new InvalidOperationException(
            "Set S22_TEST_REDIS_PORT only while an isolated disposable Redis instance is running.");
    }

    private static string CreateKeyPrefix() => $"s22-test-{Guid.NewGuid():N}:";

    public sealed class RedisIntegrationFactAttribute : FactAttribute
    {
        public RedisIntegrationFactAttribute()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("S22_TEST_REDIS_PORT")))
                Skip = "Set S22_TEST_REDIS_PORT only while an isolated disposable Redis instance is running.";
        }
    }

    private static ProgressRewardCommitRequest CreateRequest(
        string playthroughId,
        ProgressRewardLedgerSnapshot? expected,
        IReadOnlyList<string> achievements,
        ulong sequence,
        float reward,
        bool done)
    {
        var next = new ProgressRewardLedgerSnapshot(
            playthroughId,
            ProgressRewardCommitProtocol.RomSha256,
            ProgressRewardCommitProtocol.ReadMapId,
            ProgressRewardCommitProtocol.RewardCatalogVersion,
            (expected?.Version ?? 0) + 1,
            achievements,
            BaselineEstablished: true,
            LastEvidenceSourceId: "synthetic_source",
            LastEvidenceGeneration: 1,
            LastEvidenceSequence: sequence);
        var experience = new ModelExperience
        {
            StateBytes = [1],
            NextStateBytes = [2],
            Reward = reward,
            Done = done,
            RewardContractVersion = RewardContractVersion.QualifiedProgressV1
        };
        return new ProgressRewardCommitRequest(
            expected,
            next,
            EvidenceSourceId: "synthetic_source",
            EvidenceGeneration: 1,
            EvidenceSequence: sequence,
            experience);
    }

    private sealed class LostResponseRedisExperienceRepository(RedisConfig config)
        : RedisExperienceRepository(config)
    {
        private bool _loseResponse = true;

        protected override async Task<RedisResult> ExecuteProgressCommitAsync(
            RedisKey ledgerKey,
            RedisValue[] values)
        {
            var result = await base.ExecuteProgressCommitAsync(ledgerKey, values);
            if (_loseResponse)
            {
                _loseResponse = false;
                throw new RedisTimeoutException(
                    CommandFlags.None,
                    "Simulated response loss after Redis committed.",
                    CommandStatus.Sent);
            }

            return result;
        }
    }
}
