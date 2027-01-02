using MessagePack;
using PokemonRedRL.DAL.Models;
using PokemonRedRL.Models.Experience;
using PokemonRedRL.Models.Configuration;
using PokemonRedRL.Models.Services;
using StackExchange.Redis;
using Xunit;

namespace PokemonRedRL.Vision.Tests;

[GeneratedMessagePackResolver]
internal partial class VisionTestsMessagePackResolver
{
}

public sealed class ProgressRewardCommitTests
{
    private static readonly Guid TestSessionId = new("11111111-1111-1111-1111-111111111111");

    [Fact]
    public void CandidateVisualCommitRejectsInvalidShapeWithoutRelaxingReplayAdmission()
    {
        Assert.Null(typeof(VisualProgressAdmission).GetConstructor(Type.EmptyTypes));
        var legacy = CreateRequest($"s29test_{Guid.NewGuid():N}", null, [], 1, 0, false);
        var visual = CreateVisualRequest(legacy);
        VisualProgressRewardCommitProtocol.Validate(visual);
        Assert.False(VisualExperiencePolicy.IsEligible(visual.Experience));

        visual.Experience.StateFrames = [1];
        Assert.Throws<InvalidDataException>(() => VisualProgressRewardCommitProtocol.Validate(visual));
    }

    [Theory]
    [InlineData(1f, false)]
    [InlineData(0f, true)]
    public void CandidateVisualCommitRejectsPaidOrTerminalBaseline(float reward, bool done)
    {
        var legacy = CreateRequest($"s29test_{Guid.NewGuid():N}", null, [], 1, reward, done);
        var visual = CreateVisualRequest(legacy);
        Assert.Throws<InvalidDataException>(() => VisualProgressRewardCommitProtocol.Validate(visual));
        Assert.False(VisualExperiencePolicy.IsEligible(visual.Experience));
    }

    [RedisIntegrationFact]
    public async Task CandidateVisualCommitRetriesExactlyAndRejectsChangedPayload()
    {
        var port = GetIsolatedRedisPort();
        var prefix = CreateKeyPrefix();
        var id = $"s29test_{Guid.NewGuid():N}";
        var key = ProgressRewardCommitProtocol.CreateLedgerKey(id, prefix);
        using var repository = new LostResponseRedisExperienceRepository(new RedisConfig
            { Host = "127.0.0.1", Port = port, KeyPrefix = prefix });
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port}");
        var database = connection.GetDatabase();
        var request = CreateVisualRequest(CreateRequest(id, null, [], 1, 0, false));
        var admission = CreateSyntheticVisualAdmission();
        try
        {
            await Assert.ThrowsAsync<ArgumentNullException>(
                () => repository.CommitCandidateVisualProgressAsync(null!, request));
            var result = await repository.CommitCandidateVisualProgressAsync(admission, request);
            Assert.Equal(ProgressRewardCommitStatus.AlreadyCommitted, result.Status);
            Assert.Equal(ProgressRewardCommitStatus.AlreadyCommitted,
                (await repository.CommitCandidateVisualProgressAsync(admission, request)).Status);
            Assert.Equal(1, (long)await database.HashGetAsync(key, "ledgerVersion"));
            Assert.Equal(7, await database.HashLengthAsync(key));

            var later = CreateVisualRequest(CreateRequest(id, request.NextLedger, ["badge_1"], 2, 1, false));
            Assert.Equal(ProgressRewardCommitStatus.Committed,
                (await repository.CommitCandidateVisualProgressAsync(admission, later)).Status);
            Assert.Equal(ProgressRewardCommitStatus.AlreadyCommitted,
                (await repository.CommitCandidateVisualProgressAsync(admission, request)).Status);
            var field = $"visual-v1:commit:{result.CommitId}";
            var payload = (byte[]?)await database.HashGetAsync(key, field);
            Assert.NotNull(payload);
            var record = MessagePackSerializer.Deserialize<ProgressRewardCommitRecord>(payload);
            var storedVisual = MessagePackSerializer.Deserialize<VisualExperienceV1>(record.ExperiencePayload);
            Assert.False(VisualExperiencePolicy.IsEligible(storedVisual));
            Assert.Equal(2, (long)await database.HashGetAsync(key, "ledgerVersion"));

            request.Experience.NextFrame[0] = 1;
            await Assert.ThrowsAsync<RedisServerException>(
                () => repository.CommitCandidateVisualProgressAsync(admission, request));
            Assert.False(VisualExperiencePolicy.IsEligible(request.Experience));
        }
        finally
        {
            await database.KeyDeleteAsync(key);
        }
    }

    [RedisIntegrationTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CandidateVisualAndLegacyCannotCommitTheSameEvidenceIdentity(bool visualFirst)
    {
        var port = GetIsolatedRedisPort();
        var prefix = CreateKeyPrefix();
        var id = $"s29test_{Guid.NewGuid():N}";
        var key = ProgressRewardCommitProtocol.CreateLedgerKey(id, prefix);
        using var repository = new RedisExperienceRepository(new RedisConfig
            { Host = "127.0.0.1", Port = port, KeyPrefix = prefix });
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port}");
        var database = connection.GetDatabase();
        var legacy = CreateRequest(id, null, [], 1, 0, false);
        var visual = CreateVisualRequest(legacy);
        try
        {
            if (visualFirst)
            {
                Assert.Equal(ProgressRewardCommitStatus.Committed,
                    (await repository.CommitCandidateVisualProgressAsync(
                        CreateSyntheticVisualAdmission(), visual)).Status);
                await Assert.ThrowsAsync<RedisServerException>(() => repository.CommitProgressRewardAsync(legacy));
                Assert.Empty(await repository.SampleCommittedProgressAsync(id, 10));
            }
            else
            {
                Assert.Equal(ProgressRewardCommitStatus.Committed,
                    (await repository.CommitProgressRewardAsync(legacy)).Status);
                await Assert.ThrowsAsync<RedisServerException>(
                    () => repository.CommitCandidateVisualProgressAsync(CreateSyntheticVisualAdmission(), visual));
                Assert.Single(await repository.SampleCommittedProgressAsync(id, 10));
            }
        }
        finally
        {
            await database.KeyDeleteAsync(key);
        }
    }

    private static VisualProgressAdmission CreateSyntheticVisualAdmission() =>
        (VisualProgressAdmission)Activator.CreateInstance(typeof(VisualProgressAdmission), nonPublic: true)!;

    private static VisualProgressRewardCommitRequest CreateVisualRequest(ProgressRewardCommitRequest legacy) =>
        new(legacy.ExpectedLedger, legacy.NextLedger, legacy.EvidenceSourceId,
            legacy.EvidenceGeneration, legacy.EvidenceSequence, new VisualExperienceV1
            {
                StateFrames = new byte[VisualExperiencePolicy.FrameCount * VisualExperiencePolicy.FrameSize],
                NextFrame = new byte[VisualExperiencePolicy.FrameSize],
                ActionHistory = new byte[VisualExperiencePolicy.FrameCount],
                Reward = legacy.Experience.Reward,
                Done = legacy.Experience.Done,
                RewardContractVersion = RewardContractVersion.QualifiedProgressV1
            });

    [Theory]
    [InlineData("badge_1", false)]
    [InlineData("post_credits_return", true)]
    public void CommitRejectsClaimsNotPresentInLastObservation(string achievement, bool done)
    {
        var playthroughId = $"s22test_{Guid.NewGuid():N}";
        var baseline = CreateRequest(playthroughId, null, [], 1, 0, false).NextLedger;
        var observation = new QualifiedProgressObservation(
            playthroughId, ProgressRewardCommitProtocol.RomSha256, ProgressRewardCommitProtocol.ReadMapId,
            ProgressRewardCommitProtocol.RewardCatalogVersion, "synthetic_source", 1, 2, [], true,
            new ProgressEvidenceSample("synthetic_build", "synthetic_source", 1, 2, 1_048_576,
                ProgressRewardCommitProtocol.RomSha256, ProgressRewardCommitProtocol.ReadMapId,
                new ProgressEvidenceFacts(0, 0, false, false, false, false)), TestSessionId);
        var request = CreateRequest(playthroughId, baseline, [achievement], 2, 1, done);
        request = request with { NextLedger = request.NextLedger with { LastObservation = observation } };

        Assert.Throws<InvalidDataException>(() => ProgressRewardCommitProtocol.Validate(request));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void CommitRejectsPaymentWithoutQualifiedContinuousBaseline(bool legacy, bool continuous)
    {
        var playthroughId = $"s22test_{Guid.NewGuid():N}";
        QualifiedProgressObservation Observe(ulong sequence, IReadOnlyList<string> achievements, bool isContinuous) =>
            new(playthroughId, ProgressRewardCommitProtocol.RomSha256, ProgressRewardCommitProtocol.ReadMapId,
                ProgressRewardCommitProtocol.RewardCatalogVersion, "synthetic_source", 1, sequence,
                achievements, isContinuous,
                new ProgressEvidenceSample("synthetic_build", "synthetic_source", 1, sequence, 1_048_576,
                    ProgressRewardCommitProtocol.RomSha256, ProgressRewardCommitProtocol.ReadMapId,
                    new ProgressEvidenceFacts(achievements.Count == 0 ? (byte)0 : (byte)1,
                        0, false, false, false, false)), TestSessionId);
        var evaluator = new ProgressRewardEvaluator();
        var baseline = evaluator.Evaluate(Observe(1, [], false), null).NextLedger;
        if (legacy)
            baseline = baseline with { LastObservation = null };
        var request = CreateRequest(playthroughId, baseline, ["badge_1"], 2, 1, false);
        request = request with { NextLedger = request.NextLedger with
        {
            LastObservation = Observe(2, ["badge_1"], continuous)
        }};

        Assert.Throws<InvalidDataException>(() => ProgressRewardCommitProtocol.Validate(request));
    }

    [Theory]
    [InlineData("badge_1", false)]
    [InlineData("post_credits_return", true)]
    public void CommitRejectsUnprovenLegacyPayment(string achievement, bool done)
    {
        var id = $"s22test_{Guid.NewGuid():N}";
        var baseline = CreateRequest(id, null, [], 1, 0, false, legacy: true).NextLedger;
        var legacy = CreateRequest(id, baseline, [achievement], 2, 1, done, legacy: true);
        Assert.Throws<InvalidDataException>(() => ProgressRewardCommitProtocol.Validate(legacy));
    }

    [Fact]
    public void CommitRejectsUnprovenLegacyUnpaidMutation()
    {
        var id = $"s22test_{Guid.NewGuid():N}";
        var baseline = CreateRequest(id, null, [], 1, 0, false, legacy: true).NextLedger;
        var legacy = CreateRequest(id, baseline, ["badge_1"], 2, 0, false, legacy: true);
        Assert.Throws<InvalidDataException>(() => ProgressRewardCommitProtocol.Validate(legacy));
    }

    [Fact]
    public void CommitRejectsNoncanonicalNewFormatAchievements()
    {
        var id = $"s22test_{Guid.NewGuid():N}";
        var request = CreateRequest(id, null, ["badge_1", "badge_2"], 1, 0, false);
        var unsorted = request with { NextLedger = request.NextLedger with
        {
            LastObservation = request.NextLedger.LastObservation! with
                { AchievementIds = ["badge_2", "badge_1"] }
        }};
        Assert.Throws<InvalidDataException>(() => ProgressRewardCommitProtocol.Validate(unsorted));
    }

    [Fact]
    public void CommitRejectsPaidClaimAcrossEvidenceSessions()
    {
        var id = $"s22test_{Guid.NewGuid():N}";
        var baseline = CreateRequest(id, null, [], 1, 0, false).NextLedger;
        var request = CreateRequest(id, baseline, ["badge_1"], 2, 1, false);
        request = request with { NextLedger = request.NextLedger with
        {
            LastObservation = request.NextLedger.LastObservation! with { EvidenceSessionId = Guid.NewGuid() }
        }};
        Assert.Throws<InvalidDataException>(() => ProgressRewardCommitProtocol.Validate(request));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CommitRejectsUnpaidFalseContinuity(bool sourceChanged)
    {
        var id = $"s22test_{Guid.NewGuid():N}";
        var baseline = CreateRequest(id, null, [], 1, 0, false).NextLedger;
        var request = CreateRequest(id, baseline, [], sourceChanged ? 2UL : 3UL, 0, false);
        var observation = request.NextLedger.LastObservation! with { IsContinuous = true };
        if (sourceChanged)
        {
            observation = observation with
            {
                EvidenceSourceId = "new_source",
                Evidence = observation.Evidence! with { SourceId = "new_source" }
            };
            request = request with { EvidenceSourceId = "new_source" };
        }
        request = request with { NextLedger = request.NextLedger with
        {
            LastEvidenceSourceId = observation.EvidenceSourceId,
            LastObservation = observation
        }};
        Assert.Throws<InvalidDataException>(() => ProgressRewardCommitProtocol.Validate(request));
    }

    [RedisIntegrationFact]
    public async Task EvaluatorAndLedgerPersistFreshObservationsWithoutRepeatPayouts()
    {
        var port = GetIsolatedRedisPort();
        var keyPrefix = CreateKeyPrefix();
        var playthroughId = $"s22test_{Guid.NewGuid():N}";
        var key = ProgressRewardCommitProtocol.CreateLedgerKey(playthroughId, keyPrefix);
        using var repository = new RedisExperienceRepository(new RedisConfig
            { Host = "127.0.0.1", Port = port, KeyPrefix = keyPrefix });
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port}");
        var evaluator = new ProgressRewardEvaluator();

        QualifiedProgressObservation Observe(ulong sequence, IReadOnlyList<string> achievements, bool continuous) =>
            new(playthroughId, ProgressRewardCommitProtocol.RomSha256, ProgressRewardCommitProtocol.ReadMapId,
                ProgressRewardCommitProtocol.RewardCatalogVersion, "synthetic_source", 1, sequence,
                achievements, continuous,
                new ProgressEvidenceSample("synthetic_build", "synthetic_source", 1, sequence, 1_048_576,
                    ProgressRewardCommitProtocol.RomSha256, ProgressRewardCommitProtocol.ReadMapId,
                    new ProgressEvidenceFacts(
                        (byte)Enumerable.Range(1, 8).Where(index => achievements.Contains($"badge_{index}"))
                            .Sum(index => 1 << (index - 1)),
                        0, achievements.Contains("event_got_starter"), false, false,
                        achievements.Contains("post_credits_return"))), TestSessionId);

        async Task<ProgressRewardEvaluation> CommitAsync(
            QualifiedProgressObservation observation, ProgressRewardLedgerSnapshot? ledger)
        {
            var evaluation = evaluator.Evaluate(observation, ledger);
            Assert.True(evaluation.RequiresCommit);
            var request = new ProgressRewardCommitRequest(
                ledger, evaluation.NextLedger, observation.EvidenceSourceId,
                observation.EvidenceGeneration, observation.EvidenceSequence,
                new ModelExperience
                {
                    Weight = 1,
                    StateBytes = [1],
                    NextStateBytes = [2],
                    Reward = evaluation.Reward,
                    Done = evaluation.Done,
                    RewardContractVersion = RewardContractVersion.QualifiedProgressV1
                });
            Assert.Equal(ProgressRewardCommitStatus.Committed,
                (await repository.CommitProgressRewardAsync(request)).Status);
            return evaluation;
        }

        try
        {
            var baseline = await CommitAsync(Observe(1, [], false), null);
            var earned = await CommitAsync(Observe(2, ["badge_1"], true), baseline.NextLedger);
            var unchanged = await CommitAsync(Observe(5, ["badge_1"], false), earned.NextLedger);
            var stored = await repository.LoadProgressRewardLedgerAsync(playthroughId);

            Assert.Equal(0f, baseline.Reward);
            Assert.Equal(1f, earned.Reward);
            Assert.Equal(0f, unchanged.Reward);
            Assert.NotNull(stored);
            Assert.Equal((ulong)5, stored.LastEvidenceSequence);
            Assert.True(evaluator.Evaluate(Observe(5, ["badge_1"], false), stored).IsDuplicate);
            var conflicting = Observe(5, ["badge_1"], false);
            conflicting = conflicting with
            {
                Evidence = conflicting.Evidence! with
                {
                    Facts = conflicting.Evidence.Facts with { EventGotPokedex = true }
                }
            };
            Assert.Throws<InvalidDataException>(() => evaluator.Evaluate(conflicting, stored));
            Assert.Throws<InvalidDataException>(() =>
                evaluator.Evaluate(Observe(3, ["badge_1", "badge_2"], true), stored));
            Assert.Equal(3, (await repository.SampleCommittedProgressAsync(playthroughId, 10)).Count);
        }
        finally
        {
            await connection.GetDatabase().KeyDeleteAsync(key);
        }
    }

    [RedisIntegrationFact]
    public async Task HistoricalLedgerMigratesWithUnpaidBaselineAndRetainsRetryIdentity()
    {
        var port = GetIsolatedRedisPort();
        var prefix = CreateKeyPrefix();
        var playthroughId = $"s22test_{Guid.NewGuid():N}";
        var key = ProgressRewardCommitProtocol.CreateLedgerKey(playthroughId, prefix);
        using var repository = new RedisExperienceRepository(new RedisConfig
            { Host = "127.0.0.1", Port = port, KeyPrefix = prefix });
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port}");
        var evaluator = new ProgressRewardEvaluator();

        QualifiedProgressObservation Observe(ulong sequence, byte badges, string[] achievements, bool continuous) =>
            new(playthroughId, ProgressRewardCommitProtocol.RomSha256, ProgressRewardCommitProtocol.ReadMapId,
                ProgressRewardCommitProtocol.RewardCatalogVersion, "synthetic_source", 1, sequence,
                achievements, continuous,
                new ProgressEvidenceSample("synthetic_build", "synthetic_source", 1, sequence, 1_048_576,
                    ProgressRewardCommitProtocol.RomSha256, ProgressRewardCommitProtocol.ReadMapId,
                    new ProgressEvidenceFacts(badges, 0, false, false, false, false)), TestSessionId);

        async Task<ProgressRewardEvaluation> CommitObservation(
            QualifiedProgressObservation observation, ProgressRewardLedgerSnapshot expected)
        {
            var evaluation = evaluator.Evaluate(observation, expected);
            var request = new ProgressRewardCommitRequest(expected, evaluation.NextLedger,
                observation.EvidenceSourceId, observation.EvidenceGeneration, observation.EvidenceSequence,
                new ModelExperience
                {
                    Weight = 1, StateBytes = [1], NextStateBytes = [2], Reward = evaluation.Reward,
                    Done = evaluation.Done, RewardContractVersion = RewardContractVersion.QualifiedProgressV1
                });
            Assert.Equal(ProgressRewardCommitStatus.Committed,
                (await repository.CommitProgressRewardAsync(request)).Status);
            return evaluation;
        }

        try
        {
            var historical = CreateRequest(playthroughId, null, [], 1, 0, false, legacy: true);
            await SeedHistoricalCommit(connection.GetDatabase(), key, historical);
            var stored = await repository.LoadProgressRewardLedgerAsync(playthroughId);
            Assert.NotNull(stored);
            var baseline = await CommitObservation(Observe(2, 1, ["badge_1"], false), stored);
            var resumed = await CommitObservation(Observe(3, 3, ["badge_1", "badge_2"], true), baseline.NextLedger);
            Assert.Equal(0f, baseline.Reward);
            Assert.Equal(1f, resumed.Reward);
            Assert.Equal(ProgressRewardCommitStatus.AlreadyCommitted,
                (await repository.CommitProgressRewardAsync(historical)).Status);
        }
        finally
        {
            await connection.GetDatabase().KeyDeleteAsync(key);
        }
    }

    [RedisIntegrationFact]
    public async Task HistoricalPaidCommitCanOnlyBeRetriedWhenAlreadyRecorded()
    {
        var port = GetIsolatedRedisPort();
        var prefix = CreateKeyPrefix();
        var playthroughId = $"s22test_{Guid.NewGuid():N}";
        var key = ProgressRewardCommitProtocol.CreateLedgerKey(playthroughId, prefix);
        using var repository = new RedisExperienceRepository(new RedisConfig
            { Host = "127.0.0.1", Port = port, KeyPrefix = prefix });
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port}");
        var db = connection.GetDatabase();

        try
        {
            var baseline = CreateRequest(playthroughId, null, [], 1, 0, false, legacy: true);
            await SeedHistoricalCommit(db, key, baseline);
            Assert.Equal(ProgressRewardCommitStatus.AlreadyCommitted,
                (await repository.CommitProgressRewardAsync(baseline)).Status);
            var unpaid = CreateRequest(playthroughId, baseline.NextLedger, ["badge_1"], 2, 0, false, legacy: true);
            await Assert.ThrowsAsync<RedisServerException>(() => repository.CommitProgressRewardAsync(unpaid));
            var historical = CreateRequest(playthroughId, baseline.NextLedger, ["badge_1"], 2, 1, false, legacy: true);
            await Assert.ThrowsAsync<RedisServerException>(() => repository.CommitProgressRewardAsync(historical));
            Assert.Equal("1", await db.HashGetAsync(key, "ledgerVersion"));

            var id = ProgressRewardCommitProtocol.CreateCommitId(historical);
            var record = new ProgressRewardCommitRecord
            {
                CommitId = id,
                PlaythroughId = playthroughId,
                EvidenceSourceId = historical.EvidenceSourceId,
                EvidenceGeneration = historical.EvidenceGeneration,
                EvidenceSequence = historical.EvidenceSequence,
                LedgerVersion = historical.NextLedger.Version,
                ExperiencePayload = MessagePackSerializer.Serialize(
                    ProgressRewardCommitProtocol.CreateCommittedExperience(historical, id)),
                ExpectedLedgerJson = ProgressRewardCommitProtocol.SerializeLedger(baseline.NextLedger),
                NextLedgerJson = ProgressRewardCommitProtocol.SerializeLedger(historical.NextLedger)
            };
            await db.HashSetAsync(key,
            [
                new HashEntry("ledgerVersion", "2"),
                new HashEntry("ledger", record.NextLedgerJson),
                new HashEntry($"commit:{id}", MessagePackSerializer.Serialize(record))
            ]);

            Assert.Equal(ProgressRewardCommitStatus.AlreadyCommitted,
                (await repository.CommitProgressRewardAsync(historical)).Status);
            var conflicting = historical with { Experience = new ModelExperience
            {
                Weight = 1, StateBytes = [9], NextStateBytes = [2], Reward = 1,
                RewardContractVersion = RewardContractVersion.QualifiedProgressV1
            }};
            await Assert.ThrowsAsync<RedisServerException>(() => repository.CommitProgressRewardAsync(conflicting));
            Assert.Equal("2", await db.HashGetAsync(key, "ledgerVersion"));
        }
        finally
        {
            await db.KeyDeleteAsync(key);
        }
    }

    [RedisIntegrationFact]
    public async Task SessionlessHistoricalObservationAllowsExactRetryAndUnpaidMigration()
    {
        var port = GetIsolatedRedisPort();
        var prefix = CreateKeyPrefix();
        var playthroughId = $"s22test_{Guid.NewGuid():N}";
        var key = ProgressRewardCommitProtocol.CreateLedgerKey(playthroughId, prefix);
        using var repository = new RedisExperienceRepository(new RedisConfig
            { Host = "127.0.0.1", Port = port, KeyPrefix = prefix });
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port}");

        try
        {
            var original = CreateRequest(playthroughId, null, [], 1, 0, false);
            var historical = original with { NextLedger = original.NextLedger with
            {
                LastObservation = original.NextLedger.LastObservation! with { EvidenceSessionId = null }
            }};
            await SeedHistoricalCommit(connection.GetDatabase(), key, historical);
            Assert.Equal(ProgressRewardCommitStatus.AlreadyCommitted,
                (await repository.CommitProgressRewardAsync(historical)).Status);
            var oldPayment = CreateRequest(playthroughId, historical.NextLedger, ["badge_1"], 2, 1, false);
            oldPayment = oldPayment with { NextLedger = oldPayment.NextLedger with
            {
                LastObservation = oldPayment.NextLedger.LastObservation! with { EvidenceSessionId = null }
            }};
            await SeedHistoricalCommit(connection.GetDatabase(), key, oldPayment);
            Assert.Equal(ProgressRewardCommitStatus.AlreadyCommitted,
                (await repository.CommitProgressRewardAsync(oldPayment)).Status);
            var stored = await repository.LoadProgressRewardLedgerAsync(playthroughId);
            Assert.NotNull(stored);
            var evaluator = new ProgressRewardEvaluator();
            var newObservation = CreateRequest(playthroughId, stored, ["badge_1", "badge_2"], 3, 0, false)
                .NextLedger.LastObservation! with { IsContinuous = false };
            var evaluation = evaluator.Evaluate(newObservation, stored);
            var migration = CreateRequest(playthroughId, stored, ["badge_1", "badge_2"], 3, 0, false) with
            {
                NextLedger = evaluation.NextLedger
            };
            Assert.Equal(0f, evaluation.Reward);
            Assert.Equal(ProgressRewardCommitStatus.Committed,
                (await repository.CommitProgressRewardAsync(migration)).Status);
            Assert.Equal(ProgressRewardCommitStatus.AlreadyCommitted,
                (await repository.CommitProgressRewardAsync(historical)).Status);
            Assert.Equal(ProgressRewardCommitStatus.AlreadyCommitted,
                (await repository.CommitProgressRewardAsync(oldPayment)).Status);
        }
        finally
        {
            await connection.GetDatabase().KeyDeleteAsync(key);
        }
    }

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
            var later = CreateRequest(playthroughId, request.NextLedger, ["badge_1"], 2, 1, false);
            Assert.Equal(ProgressRewardCommitStatus.Committed,
                (await repository.CommitProgressRewardAsync(later)).Status);
            Assert.Equal(ProgressRewardCommitStatus.AlreadyCommitted,
                (await repository.CommitProgressRewardAsync(request)).Status);

            var fields = await database.HashGetAllAsync(key);
            Assert.Contains(fields, field => field.Name == "ledger");
            Assert.Contains(fields, field => field.Name == "ledgerVersion" && field.Value == "2");
            Assert.Contains(fields, field => field.Name == $"commit:{first.CommitId}");

            var sampled = await repository.SampleCommittedProgressAsync(playthroughId, 10);
            Assert.Equal(2, sampled.Count);
            Assert.All(sampled, experience =>
                Assert.Equal(RewardContractVersion.QualifiedProgressV1, experience.RewardContractVersion));
            Assert.Contains(sampled, experience => experience.Reward == 0f);
        }
        finally
        {
            await database.KeyDeleteAsync(key);
        }
    }

    [RedisIntegrationFact]
    public async Task CommitRejectsSameEvidenceIdentityWithDifferentLedger()
    {
        var port = GetIsolatedRedisPort();
        var keyPrefix = CreateKeyPrefix();
        var playthroughId = $"s22test_{Guid.NewGuid():N}";
        var key = ProgressRewardCommitProtocol.CreateLedgerKey(playthroughId, keyPrefix);
        using var repository = new RedisExperienceRepository(new RedisConfig
            { Host = "127.0.0.1", Port = port, KeyPrefix = keyPrefix });
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port}");

        try
        {
            var first = CreateRequest(playthroughId, null, ["badge_1"], 1, 0, false);
            var conflicting = CreateRequest(playthroughId, null, ["badge_2"], 1, 0, false);
            Assert.Equal(ProgressRewardCommitStatus.Committed,
                (await repository.CommitProgressRewardAsync(first)).Status);

            await Assert.ThrowsAsync<RedisServerException>(
                () => repository.CommitProgressRewardAsync(conflicting));
            var stored = await repository.LoadProgressRewardLedgerAsync(playthroughId);
            Assert.NotNull(stored);
            Assert.Equal(new[] { "badge_1" }, stored.AchievementIds);
        }
        finally
        {
            await connection.GetDatabase().KeyDeleteAsync(key);
        }
    }

    [RedisIntegrationFact]
    public async Task LegacyCommitRemainsReadableButCannotConfirmNewFormatRetry()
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
            var result = await repository.CommitProgressRewardAsync(request);
            var field = $"commit:{result.CommitId}";
            var bytes = (byte[])(await database.HashGetAsync(key, field))!;
            var record = MessagePackSerializer.Deserialize<ProgressRewardCommitRecord>(bytes);
            var legacy = new LegacyProgressRewardCommitRecord
            {
                CommitId = record.CommitId,
                PlaythroughId = record.PlaythroughId,
                EvidenceSourceId = record.EvidenceSourceId,
                EvidenceGeneration = record.EvidenceGeneration,
                EvidenceSequence = record.EvidenceSequence,
                LedgerVersion = record.LedgerVersion,
                ExperiencePayload = record.ExperiencePayload
            };
            var legacyBytes = MessagePackSerializer.Serialize(legacy);
            await database.HashSetAsync(key, field, legacyBytes);

            Assert.Single(await repository.SampleCommittedProgressAsync(playthroughId, 10));
            await Assert.ThrowsAsync<RedisServerException>(
                () => repository.CommitProgressRewardAsync(request));
            Assert.Equal(legacyBytes, (byte[])(await database.HashGetAsync(key, field))!);
        }
        finally
        {
            await database.KeyDeleteAsync(key);
        }
    }

    [RedisIntegrationFact]
    public async Task CommitRejectsSameEvidenceIdentityWithDifferentExpectedLedger()
    {
        var port = GetIsolatedRedisPort();
        var keyPrefix = CreateKeyPrefix();
        var playthroughId = $"s22test_{Guid.NewGuid():N}";
        var key = ProgressRewardCommitProtocol.CreateLedgerKey(playthroughId, keyPrefix);
        using var repository = new RedisExperienceRepository(new RedisConfig
            { Host = "127.0.0.1", Port = port, KeyPrefix = keyPrefix });
        using var connection = ConnectionMultiplexer.Connect($"127.0.0.1:{port}");

        try
        {
            var baseline = CreateRequest(playthroughId, null, ["badge_1"], 1, 0, false);
            await repository.CommitProgressRewardAsync(baseline);
            var claim = CreateRequest(playthroughId, baseline.NextLedger, ["badge_1", "badge_3"], 2, 1, false);
            await repository.CommitProgressRewardAsync(claim);
            var alternativeBaseline = CreateRequest(playthroughId, null, ["badge_3"], 1, 0, false).NextLedger;
            var conflicting = claim with
            {
                ExpectedLedger = alternativeBaseline
            };

            await Assert.ThrowsAsync<RedisServerException>(
                () => repository.CommitProgressRewardAsync(conflicting));
            var stored = await repository.LoadProgressRewardLedgerAsync(playthroughId);
            Assert.NotNull(stored);
            Assert.Equal(new[] { "badge_1", "badge_3" }, stored.AchievementIds);
        }
        finally
        {
            await connection.GetDatabase().KeyDeleteAsync(key);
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
            var competingClaim = CreateRequest(playthroughId, expected, ["badge_2"], 3, 0, false);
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

            var invalid = reloaded with
            {
                LastObservation = reloaded.LastObservation! with { EvidenceSequence = 99 }
            };
            await database.HashSetAsync(key, "ledger", ProgressRewardCommitProtocol.SerializeLedger(invalid));
            await Assert.ThrowsAsync<InvalidDataException>(
                () => resumedRepository.LoadProgressRewardLedgerAsync(playthroughId));
            await database.HashSetAsync(key, "ledger", ProgressRewardCommitProtocol.SerializeLedger(reloaded));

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

    [Fact]
    public void TerminalCommitRequiresNewlyRewardedCompletionInSameGeneration()
    {
        var id = $"s22test_{Guid.NewGuid():N}";
        var baselineCompletion = CreateRequest(id, null, ["post_credits_return"], 1, 0, true);
        var baseline = CreateRequest(id, null, [], 1, 0, false).NextLedger;
        var completed = CreateRequest(id, baseline, ["post_credits_return"], 2, 1, true);
        var repeated = CreateRequest(id, completed.NextLedger, ["post_credits_return"], 3, 0, true);
        var reloaded = CreateRequest(id, baseline, ["post_credits_return"], 2, 1, true) with
        {
            EvidenceGeneration = 2,
            NextLedger = completed.NextLedger with { LastEvidenceGeneration = 2 }
        };

        Assert.Throws<InvalidDataException>(() => ProgressRewardCommitProtocol.Validate(baselineCompletion));
        Assert.Throws<InvalidDataException>(() => ProgressRewardCommitProtocol.Validate(repeated));
        Assert.Throws<InvalidDataException>(() => ProgressRewardCommitProtocol.Validate(reloaded));
        ProgressRewardCommitProtocol.Validate(completed);
    }

    [Fact]
    public void CommitRejectsStaleOrCrossGenerationAwards()
    {
        var id = $"s22test_{Guid.NewGuid():N}";
        var baseline = CreateRequest(id, null, [], 5, 0, false).NextLedger;
        var stale = CreateRequest(id, baseline, ["badge_1"], 4, 1, false);
        var changedGeneration = CreateRequest(id, baseline, ["badge_1"], 1, 1, false) with
        {
            EvidenceGeneration = 2,
            NextLedger = CreateRequest(id, baseline, ["badge_1"], 1, 1, false).NextLedger with
                { LastEvidenceGeneration = 2 }
        };

        Assert.Throws<InvalidDataException>(() => ProgressRewardCommitProtocol.Validate(stale));
        Assert.Throws<InvalidDataException>(() => ProgressRewardCommitProtocol.Validate(changedGeneration));
    }

    [Fact]
    public void CommitRejectsEarlierGenerationFromSameSourceEvenWithoutReward()
    {
        var id = $"s22test_{Guid.NewGuid():N}";
        var baseline = CreateRequest(id, null, [], 1, 0, false, legacy: true).NextLedger with
            { LastEvidenceGeneration = 2 };
        var older = CreateRequest(id, baseline, [], 2, 0, false, legacy: true);
        var newSourceObservation = CreateRequest(id, baseline, [], 2, 0, false).NextLedger.LastObservation!;
        var newSource = older with
        {
            EvidenceSourceId = "new_source",
            NextLedger = older.NextLedger with
            {
                LastEvidenceSourceId = "new_source",
                LastObservation = newSourceObservation with
                {
                    EvidenceSourceId = "new_source",
                    IsContinuous = false,
                    Evidence = newSourceObservation.Evidence! with { SourceId = "new_source" }
                }
            }
        };

        Assert.Throws<InvalidDataException>(() => ProgressRewardCommitProtocol.Validate(older));
        ProgressRewardCommitProtocol.Validate(newSource);
    }

    [Fact]
    public void CommitRejectsRewardAcrossSequenceGap()
    {
        var id = $"s22test_{Guid.NewGuid():N}";
        var baseline = CreateRequest(id, null, [], 1, 0, false).NextLedger;
        var skipped = CreateRequest(id, baseline, ["badge_1"], 3, 1, false);
        var unpaid = CreateRequest(id, baseline, ["badge_1"], 3, 0, false);

        Assert.Throws<InvalidDataException>(() => ProgressRewardCommitProtocol.Validate(skipped));
        ProgressRewardCommitProtocol.Validate(unpaid);
    }

    [Theory]
    [InlineData(4UL)]
    [InlineData(5UL)]
    public void CommitRejectsNonAdvancingSequenceAcrossNewGeneration(ulong sequence)
    {
        var id = $"s22test_{Guid.NewGuid():N}";
        var baseline = CreateRequest(id, null, [], 5, 0, false).NextLedger;
        var request = CreateRequest(id, baseline, [], sequence, 0, false);
        var reloaded = request with
        {
            EvidenceGeneration = 2,
            NextLedger = request.NextLedger with { LastEvidenceGeneration = 2 }
        };

        Assert.Throws<InvalidDataException>(() => ProgressRewardCommitProtocol.Validate(reloaded));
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

    [MessagePackObject]
    public sealed class LegacyProgressRewardCommitRecord
    {
        [Key(0)] public string CommitId { get; set; } = "";
        [Key(1)] public string PlaythroughId { get; set; } = "";
        [Key(2)] public string EvidenceSourceId { get; set; } = "";
        [Key(3)] public ulong EvidenceGeneration { get; set; }
        [Key(4)] public ulong EvidenceSequence { get; set; }
        [Key(5)] public long LedgerVersion { get; set; }
        [Key(6)] public byte[] ExperiencePayload { get; set; } = [];
    }

    public sealed class RedisIntegrationFactAttribute : FactAttribute
    {
        public RedisIntegrationFactAttribute()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("S22_TEST_REDIS_PORT")))
                Skip = "Set S22_TEST_REDIS_PORT only while an isolated disposable Redis instance is running.";
        }
    }

    public sealed class RedisIntegrationTheoryAttribute : TheoryAttribute
    {
        public RedisIntegrationTheoryAttribute()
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
        bool done,
        bool legacy = false)
    {
        var ordered = achievements.OrderBy(id => id, StringComparer.Ordinal).ToArray();
        var mask = (byte)Enumerable.Range(1, 8)
            .Where(index => ordered.Contains($"badge_{index}"))
            .Sum(index => 1 << (index - 1));
        var evidence = new ProgressEvidenceSample("synthetic_build", "synthetic_source", 1, sequence, 1_048_576,
            ProgressRewardCommitProtocol.RomSha256, ProgressRewardCommitProtocol.ReadMapId,
            new ProgressEvidenceFacts(mask, 0, ordered.Contains("event_got_starter"), false, false,
                ordered.Contains("post_credits_return")));
        var observation = legacy ? null : new QualifiedProgressObservation(
            playthroughId, ProgressRewardCommitProtocol.RomSha256, ProgressRewardCommitProtocol.ReadMapId,
            ProgressRewardCommitProtocol.RewardCatalogVersion, "synthetic_source", 1, sequence, ordered,
            expected is not null && expected.LastEvidenceSequence != ulong.MaxValue
                && sequence == expected.LastEvidenceSequence + 1,
            evidence)
        {
            EvidenceSessionId = TestSessionId
        };
        var next = new ProgressRewardLedgerSnapshot(
            playthroughId,
            ProgressRewardCommitProtocol.RomSha256,
            ProgressRewardCommitProtocol.ReadMapId,
            ProgressRewardCommitProtocol.RewardCatalogVersion,
            (expected?.Version ?? 0) + 1,
            ordered,
            BaselineEstablished: true)
        {
            LastEvidenceSourceId = "synthetic_source",
            LastEvidenceGeneration = 1,
            LastEvidenceSequence = sequence,
            LastObservation = observation
        };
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

    private static async Task SeedHistoricalCommit(
        IDatabase database, RedisKey key, ProgressRewardCommitRequest request)
    {
        var id = ProgressRewardCommitProtocol.CreateCommitId(request);
        var record = new ProgressRewardCommitRecord
        {
            CommitId = id,
            PlaythroughId = request.NextLedger.PlaythroughId,
            EvidenceSourceId = request.EvidenceSourceId,
            EvidenceGeneration = request.EvidenceGeneration,
            EvidenceSequence = request.EvidenceSequence,
            LedgerVersion = request.NextLedger.Version,
            ExperiencePayload = MessagePackSerializer.Serialize(
                ProgressRewardCommitProtocol.CreateCommittedExperience(request, id)),
            ExpectedLedgerJson = request.ExpectedLedger is null
                ? "" : ProgressRewardCommitProtocol.SerializeLedger(request.ExpectedLedger),
            NextLedgerJson = ProgressRewardCommitProtocol.SerializeLedger(request.NextLedger)
        };
        await database.HashSetAsync(key,
        [
            new HashEntry("playthroughId", request.NextLedger.PlaythroughId),
            new HashEntry("romSha256", request.NextLedger.RomSha256),
            new HashEntry("readMapId", request.NextLedger.ReadMapId),
            new HashEntry("catalogVersion", request.NextLedger.RewardCatalogVersion),
            new HashEntry("ledgerVersion", request.NextLedger.Version),
            new HashEntry("ledger", record.NextLedgerJson),
            new HashEntry($"commit:{id}", MessagePackSerializer.Serialize(record))
        ]);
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
