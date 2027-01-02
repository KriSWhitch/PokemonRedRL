using MessagePack;
using PokemonRedRL.Models.Configuration;
using PokemonRedRL.Models.Experience;
using PokemonRedRL.Models.Interfaces;
using StackExchange.Redis;

namespace PokemonRedRL.Models.Services;

public class RedisExperienceRepository : IExperienceRepository, IProgressRewardCommitStore, IDisposable
{
    private const string MainStreamSuffix = "exp:stream";
    private const string PrioritySetSuffix = "exp:priorities";
    private const string PROGRESS_COMMIT_SCRIPT = """
        local keyType = redis.call('TYPE', KEYS[1]).ok
        if keyType ~= 'none' and keyType ~= 'hash' then
            return redis.error_reply('ledger_wrong_type')
        end

        local metadataFields = {'playthroughId', 'romSha256', 'readMapId', 'catalogVersion'}
        local metadataCount = 0
        for i = 1, 4 do
            local value = redis.call('HGET', KEYS[1], metadataFields[i])
            if value then
                metadataCount = metadataCount + 1
                if value ~= ARGV[i] then
                    return redis.error_reply('ledger_metadata_conflict')
                end
            end
        end
        if metadataCount ~= 0 and metadataCount ~= 4 then
            return redis.error_reply('ledger_metadata_incomplete')
        end

        local ledger = redis.call('HGET', KEYS[1], 'ledger')
        local ledgerVersion = redis.call('HGET', KEYS[1], 'ledgerVersion')
        if (metadataCount == 0 and (ledger or ledgerVersion))
            or (metadataCount == 4 and (not ledger or not ledgerVersion)) then
            return redis.error_reply('ledger_state_inconsistent')
        end

        if redis.call('HGET', KEYS[1], ARGV[12]) then
            return redis.error_reply('commit_format_conflict')
        end
        local existingCommit = redis.call('HGET', KEYS[1], ARGV[9])
        if existingCommit then
            if existingCommit == ARGV[10] then
                return 2
            end
            return redis.error_reply('commit_id_conflict')
        end
        if ARGV[11] == '1' then
            return redis.error_reply('historical_commit_not_found')
        end

        local expectedVersion = tonumber(ARGV[5])
        if metadataCount == 0 then
            if expectedVersion ~= 0 or ARGV[8] ~= '' then
                return 0
            end
        else
            if tonumber(ledgerVersion) ~= expectedVersion or ledger ~= ARGV[8] then
                return 0
            end
        end

        redis.call(
            'HSET', KEYS[1],
            'playthroughId', ARGV[1],
            'romSha256', ARGV[2],
            'readMapId', ARGV[3],
            'catalogVersion', ARGV[4],
            'ledgerVersion', ARGV[6],
            'ledger', ARGV[7],
            ARGV[9], ARGV[10])
        return 1
        """;
    private readonly ConnectionMultiplexer _redis;
    private readonly IDatabase _db;
    private readonly RedisConfig _config;
    private readonly string _mainStream;
    private readonly string _prioritySet;

    public RedisExperienceRepository(RedisConfig config)
    {
        if (!ProgressRewardCommitProtocol.IsSafeKeyPrefix(config.KeyPrefix))
            throw new ArgumentException("Redis key prefix is malformed.", nameof(config));

        _config = config;
        _mainStream = $"{config.KeyPrefix}{MainStreamSuffix}";
        _prioritySet = $"{config.KeyPrefix}{PrioritySetSuffix}";

        var options = new ConfigurationOptions
        {
            EndPoints = { $"{config.Host}:{config.Port}" },
            AsyncTimeout = 60_000, // 60 секунд
            SyncTimeout = 30_000,
            ConnectTimeout = 10_000,
            AbortOnConnectFail = false,
            ConnectRetry = 5,
            KeepAlive = 180, // Поддержка долгих соединений
            ClientName = "PokemonRedRL"
        };

        _redis = ConnectionMultiplexer.Connect(options);
        _db = _redis.GetDatabase();
    }

    public async Task AddAsync(ModelExperience exp)
    {
        try
        {
            TrainingExperiencePolicy.EnsureEligible([exp]);

            // Сохраняем в Stream с автоматическим ID
            var fields = new NameValueEntry[]
            {
            new("id", exp.Id.ToString()),
            new("data", MessagePackSerializer.Serialize(exp)),
            new("priority", exp.Weight)
            };
            await _db.StreamAddAsync(_mainStream, fields, messageId: "*");

            // Сохраняем приоритет в Sorted Set
            await _db.SortedSetAddAsync(_prioritySet, exp.Id.ToString(), exp.Weight);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            throw;
        }
    }

    public async Task<ProgressRewardCommitResult> CommitProgressRewardAsync(
        ProgressRewardCommitRequest request)
    {
        ProgressRewardCommitProtocol.Validate(request, allowHistoricalRetry: true);
        var historicalRetryOnly = ProgressRewardCommitProtocol.RequiresHistoricalRetry(request);
        var commitId = ProgressRewardCommitProtocol.CreateCommitId(request);
        var commitField = $"commit:{commitId}";
        var ledgerKey = (RedisKey)ProgressRewardCommitProtocol.CreateLedgerKey(
            request.NextLedger.PlaythroughId, _config.KeyPrefix);
        var committedExperience = ProgressRewardCommitProtocol.CreateCommittedExperience(request, commitId);
        var expectedLedgerJson = request.ExpectedLedger is null
            ? ""
            : ProgressRewardCommitProtocol.SerializeLedger(request.ExpectedLedger);
        var nextLedgerJson = ProgressRewardCommitProtocol.SerializeLedger(request.NextLedger);
        var record = new ProgressRewardCommitRecord
        {
            CommitId = commitId,
            PlaythroughId = request.NextLedger.PlaythroughId,
            EvidenceSourceId = request.EvidenceSourceId,
            EvidenceGeneration = request.EvidenceGeneration,
            EvidenceSequence = request.EvidenceSequence,
            LedgerVersion = request.NextLedger.Version,
            ExperiencePayload = MessagePackSerializer.Serialize(committedExperience),
            ExpectedLedgerJson = expectedLedgerJson,
            NextLedgerJson = nextLedgerJson
        };
        var payload = MessagePackSerializer.Serialize(record);
        var values = new RedisValue[]
        {
            request.NextLedger.PlaythroughId,
            request.NextLedger.RomSha256,
            request.NextLedger.ReadMapId,
            request.NextLedger.RewardCatalogVersion,
            (request.ExpectedLedger?.Version ?? 0).ToString(System.Globalization.CultureInfo.InvariantCulture),
            request.NextLedger.Version.ToString(System.Globalization.CultureInfo.InvariantCulture),
            nextLedgerJson,
            expectedLedgerJson,
            commitField,
            payload,
            historicalRetryOnly ? "1" : "0",
            $"visual-v1:commit:{commitId}"
        };

        try
        {
            return MakeCommitResult(commitId, await ExecuteProgressCommitAsync(ledgerKey, values));
        }
        catch (Exception exception) when (exception is RedisTimeoutException or RedisConnectionException)
        {
            return await ReconcileProgressCommitAsync(
                ledgerKey, commitField, payload, request.ExpectedLedger, commitId, values, exception, true);
        }
    }

    internal async Task<ProgressRewardCommitResult> CommitCandidateVisualProgressAsync(
        VisualProgressAdmission admission, VisualProgressRewardCommitRequest request)
    {
        ArgumentNullException.ThrowIfNull(admission);
        ArgumentNullException.ThrowIfNull(request);
        VisualProgressRewardCommitProtocol.Validate(request);
        var next = System.Text.Json.JsonSerializer.Deserialize<ProgressRewardLedgerSnapshot>(
            ProgressRewardCommitProtocol.SerializeLedger(request.NextLedger))
            ?? throw new InvalidDataException("Candidate next ledger is malformed.");
        var expected = request.ExpectedLedger is null
            ? null
            : System.Text.Json.JsonSerializer.Deserialize<ProgressRewardLedgerSnapshot>(
                ProgressRewardCommitProtocol.SerializeLedger(request.ExpectedLedger))
                ?? throw new InvalidDataException("Candidate expected ledger is malformed.");
        var visualPayload = MessagePackSerializer.Serialize(request.Experience);
        var visualSnapshot = MessagePackSerializer.Deserialize<VisualExperienceV1>(visualPayload)
            ?? throw new InvalidDataException("Candidate visual experience is malformed.");
        request = request with { ExpectedLedger = expected, NextLedger = next, Experience = visualSnapshot };
        var validated = VisualProgressRewardCommitProtocol.Validate(request);
        var commitId = ProgressRewardCommitProtocol.CreateCommitId(validated);
        var commitField = $"visual-v1:commit:{commitId}";
        var ledgerKey = (RedisKey)ProgressRewardCommitProtocol.CreateLedgerKey(
            request.NextLedger.PlaythroughId, _config.KeyPrefix);
        var expectedLedgerJson = request.ExpectedLedger is null
            ? ""
            : ProgressRewardCommitProtocol.SerializeLedger(request.ExpectedLedger);
        var nextLedgerJson = ProgressRewardCommitProtocol.SerializeLedger(request.NextLedger);
        var record = new ProgressRewardCommitRecord
        {
            CommitId = commitId,
            PlaythroughId = request.NextLedger.PlaythroughId,
            EvidenceSourceId = request.EvidenceSourceId,
            EvidenceGeneration = request.EvidenceGeneration,
            EvidenceSequence = request.EvidenceSequence,
            LedgerVersion = request.NextLedger.Version,
            ExperiencePayload = visualPayload,
            ExpectedLedgerJson = expectedLedgerJson,
            NextLedgerJson = nextLedgerJson
        };
        var payload = MessagePackSerializer.Serialize(record);
        var values = new RedisValue[]
        {
            request.NextLedger.PlaythroughId,
            request.NextLedger.RomSha256,
            request.NextLedger.ReadMapId,
            request.NextLedger.RewardCatalogVersion,
            (request.ExpectedLedger?.Version ?? 0).ToString(System.Globalization.CultureInfo.InvariantCulture),
            request.NextLedger.Version.ToString(System.Globalization.CultureInfo.InvariantCulture),
            nextLedgerJson,
            expectedLedgerJson,
            commitField,
            payload,
            "0",
            $"commit:{commitId}"
        };
        try
        {
            return MakeCommitResult(commitId, await ExecuteProgressCommitAsync(ledgerKey, values));
        }
        catch (Exception exception) when (exception is RedisTimeoutException or RedisConnectionException)
        {
            return await ReconcileProgressCommitAsync(
                ledgerKey, commitField, payload, request.ExpectedLedger, commitId, values, exception, true);
        }
    }

    public async Task<List<ModelExperience>> SampleCommittedProgressAsync(string playthroughId, int count)
    {
        if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
        if (count == 0) return [];

        var entries = await _db.HashGetAllAsync(
            ProgressRewardCommitProtocol.CreateLedgerKey(playthroughId, _config.KeyPrefix));
        if (entries.Length == 0) return [];

        var ledger = DeserializeProgressRewardLedger(playthroughId, entries);
        if (ledger is null) return [];
        var ledgerVersion = ledger.Version;

        return entries
            .Where(entry => entry.Name.ToString().StartsWith("commit:", StringComparison.Ordinal))
            .Select(entry =>
            {
                var payloadBytes = (byte[]?)entry.Value
                    ?? throw new InvalidDataException("Progress reward commit record is missing.");
                var record = MessagePackSerializer.Deserialize<ProgressRewardCommitRecord>(payloadBytes)
                    ?? throw new InvalidDataException("Progress reward commit record is malformed.");
                if (entry.Name != $"commit:{record.CommitId}"
                    || record.PlaythroughId != playthroughId
                    || record.LedgerVersion > ledgerVersion
                    || record.CommitId != ProgressRewardCommitProtocol.CreateCommitId(
                        playthroughId,
                        record.EvidenceSourceId,
                        record.EvidenceGeneration,
                        record.EvidenceSequence))
                    throw new InvalidDataException("Progress reward commit record identity is inconsistent.");

                var experience = MessagePackSerializer.Deserialize<ModelExperience>(record.ExperiencePayload)
                    ?? throw new InvalidDataException("Progress reward experience is malformed.");
                if (experience.RewardContractVersion != RewardContractVersion.QualifiedProgressV1
                    || !float.IsFinite(experience.Reward)
                    || experience.Reward is < 0f or > 10f)
                    throw new InvalidDataException("Progress reward commit contains an unsupported experience.");
                return (record.LedgerVersion, Experience: experience);
            })
            .OrderByDescending(item => item.LedgerVersion)
            .Take(count)
            .Select(item => item.Experience)
            .ToList();
    }

    public async Task<ProgressRewardLedgerSnapshot?> LoadProgressRewardLedgerAsync(string playthroughId)
    {
        var entries = await _db.HashGetAllAsync(
            ProgressRewardCommitProtocol.CreateLedgerKey(playthroughId, _config.KeyPrefix));
        return DeserializeProgressRewardLedger(playthroughId, entries);
    }

    private static ProgressRewardLedgerSnapshot? DeserializeProgressRewardLedger(
        string playthroughId,
        HashEntry[] entries)
    {
        if (entries.Length == 0) return null;

        var fields = entries.ToDictionary(entry => entry.Name.ToString(), entry => entry.Value);
        if (!fields.TryGetValue("playthroughId", out var storedPlaythrough)
            || !fields.TryGetValue("romSha256", out var storedRom)
            || !fields.TryGetValue("readMapId", out var storedReadMap)
            || !fields.TryGetValue("catalogVersion", out var storedCatalog)
            || !fields.TryGetValue("ledger", out var ledgerValue)
            || !fields.TryGetValue("ledgerVersion", out var versionValue)
            || storedPlaythrough != playthroughId
            || storedRom != ProgressRewardCommitProtocol.RomSha256
            || storedReadMap != ProgressRewardCommitProtocol.ReadMapId
            || storedCatalog != ProgressRewardCommitProtocol.RewardCatalogVersion)
            throw new InvalidDataException("Progress reward ledger metadata is incomplete or incompatible.");

        var ledger = System.Text.Json.JsonSerializer.Deserialize<ProgressRewardLedgerSnapshot>(ledgerValue.ToString())
            ?? throw new InvalidDataException("Progress reward ledger snapshot is malformed.");
        if (!long.TryParse(versionValue.ToString(), out var ledgerVersion)
            || ledger.Version != ledgerVersion
            || ledger.PlaythroughId != playthroughId
            || ledger.RomSha256 != storedRom
            || ledger.ReadMapId != storedReadMap
            || ledger.RewardCatalogVersion != storedCatalog
            || !ledger.BaselineEstablished
            || ledger.Version < 1
            || ledger.AchievementIds is null
            || ledger.AchievementIds.Count > 10
            || ledger.AchievementIds.Distinct(StringComparer.Ordinal).Count() != ledger.AchievementIds.Count
            || ledger.AchievementIds.Any(id => !ProgressRewardCommitProtocol.IsSupportedAchievement(id)))
            throw new InvalidDataException("Progress reward ledger version is inconsistent.");

        ProgressRewardEvaluator.ValidateStoredObservation(ledger);
        return ledger;
    }

    protected virtual Task<RedisResult> ExecuteProgressCommitAsync(RedisKey ledgerKey, RedisValue[] values) =>
        _db.ScriptEvaluateAsync(PROGRESS_COMMIT_SCRIPT, [ledgerKey], values);

    private static ProgressRewardCommitResult MakeCommitResult(string commitId, RedisResult result) =>
        (int)result switch
        {
            1 => new ProgressRewardCommitResult(commitId, ProgressRewardCommitStatus.Committed),
            2 => new ProgressRewardCommitResult(commitId, ProgressRewardCommitStatus.AlreadyCommitted),
            0 => new ProgressRewardCommitResult(commitId, ProgressRewardCommitStatus.Conflict),
            _ => throw new InvalidDataException("Redis returned an unknown progress reward commit status.")
        };

    private async Task<ProgressRewardCommitResult> ReconcileProgressCommitAsync(
        RedisKey ledgerKey,
        RedisValue commitField,
        RedisValue payload,
        ProgressRewardLedgerSnapshot? expectedLedger,
        string commitId,
        RedisValue[] values,
        Exception cause,
        bool allowRetry)
    {
        RedisValue storedCommit;
        bool stateUnchanged;
        try
        {
            var storedFormats = await _db.HashGetAsync(ledgerKey, [commitField, values[11]]);
            if (storedFormats[1].HasValue)
                throw new InvalidDataException("Progress evidence identity exists in another commit format.");
            storedCommit = storedFormats[0];
            stateUnchanged = storedCommit.HasValue
                ? false
                : await LedgerMatchesExpectedAsync(ledgerKey, expectedLedger);
        }
        catch (Exception exception) when (exception is RedisTimeoutException or RedisConnectionException)
        {
            throw new ProgressRewardCommitUncertainException(
                commitId, new AggregateException(cause, exception));
        }

        if (storedCommit.HasValue)
        {
            if (storedCommit == payload)
                return new ProgressRewardCommitResult(commitId, ProgressRewardCommitStatus.AlreadyCommitted);

            throw new InvalidDataException("Deterministic progress reward commit ID contains different data.");
        }

        if (stateUnchanged && allowRetry)
        {
            try
            {
                return MakeCommitResult(commitId, await ExecuteProgressCommitAsync(ledgerKey, values));
            }
            catch (Exception exception) when (exception is RedisTimeoutException or RedisConnectionException)
            {
                return await ReconcileProgressCommitAsync(
                    ledgerKey, commitField, payload, expectedLedger, commitId, values,
                    new AggregateException(cause, exception), false);
            }
        }

        throw new ProgressRewardCommitUncertainException(commitId, cause);
    }

    private async Task<bool> LedgerMatchesExpectedAsync(
        RedisKey ledgerKey,
        ProgressRewardLedgerSnapshot? expectedLedger)
    {
        var keyType = await _db.KeyTypeAsync(ledgerKey);
        if (expectedLedger is null)
            return keyType == RedisType.None;
        if (keyType != RedisType.Hash) return false;

        var values = await _db.HashGetAsync(
            ledgerKey,
            ["playthroughId", "romSha256", "readMapId", "catalogVersion", "ledgerVersion", "ledger"]);
        return values[0] == expectedLedger.PlaythroughId
            && values[1] == expectedLedger.RomSha256
            && values[2] == expectedLedger.ReadMapId
            && values[3] == expectedLedger.RewardCatalogVersion
            && values[4] == expectedLedger.Version.ToString(System.Globalization.CultureInfo.InvariantCulture)
            && values[5] == ProgressRewardCommitProtocol.SerializeLedger(expectedLedger);
    }

    public async Task<List<ModelExperience>> SamplePrioritizedAsync(int count)
    {
        try
        {
            if (count <= 0) return new List<ModelExperience>();

            var byId = (await ReadTrainableExperiencesAsync(_config.MaxStreamLength))
                .GroupBy(experience => experience.Id)
                .ToDictionary(group => group.Key, group => group.First());
            var result = new List<ModelExperience>(count);
            const int pageSize = 500;
            long skip = 0;

            while (result.Count < count)
            {
                var ids = await _db.SortedSetRangeByScoreAsync(
                    _prioritySet,
                    start: 0.5,
                    stop: double.PositiveInfinity,
                    exclude: Exclude.None,
                    order: Order.Descending,
                    skip: skip,
                    take: pageSize);

                if (ids.Length == 0) break;

                foreach (var id in ids)
                {
                    if (Guid.TryParse(id.ToString(), out var experienceId)
                        && byId.TryGetValue(experienceId, out var experience))
                    {
                        result.Add(experience);
                        if (result.Count == count) break;
                    }
                }

                skip += ids.Length;
                if (ids.Length < pageSize) break;
            }

            return result;
        }
        catch (RedisServerException ex) when (ex.Message.Contains("unknown command"))
        {
            return await SampleAsync(count);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            throw;
        }
    }

    public async Task<List<ModelExperience>> SampleAsync(int count = -1)
    {
        try
        {
            var limit = count == -1 ? _config.BatchSize : Math.Max(0, count);
            return await ReadTrainableExperiencesAsync(limit);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"SampleAsync error: {ex}");
            throw;
        }
    }

    private async Task<List<ModelExperience>> ReadTrainableExperiencesAsync(int limit)
    {
        var result = new List<ModelExperience>(Math.Max(0, limit));
        if (limit <= 0) return result;

        const int pageSize = 500;
        RedisValue upperBound = "+";
        var firstPage = true;

        while (result.Count < limit)
        {
            var page = await _db.StreamRangeAsync(
                _mainStream,
                minId: "-",
                maxId: upperBound,
                count: pageSize,
                messageOrder: Order.Descending);

            if (page.Length == 0) break;

            var startIndex = !firstPage && page[0].Id == upperBound ? 1 : 0;
            for (var index = startIndex; index < page.Length && result.Count < limit; index++)
            {
                var experience = MessagePackSerializer.Deserialize<ModelExperience>(page[index]["data"]);
                if (TrainingExperiencePolicy.IsEligible(experience))
                    result.Add(experience);
            }

            if (page.Length < pageSize) break;

            var nextUpperBound = page[^1].Id;
            if (nextUpperBound == upperBound) break;
            upperBound = nextUpperBound;
            firstPage = false;
        }

        return result;
    }

    public async Task UpdatePrioritiesAsync(Dictionary<Guid, float> updates)
    {
        var transaction = _db.CreateTransaction();

        try
        {
            foreach (var (id, priority) in updates)
            {
                // Добавляем команду в транзакцию БЕЗ await
                _ = transaction.SortedSetAddAsync(
                    _prioritySet,
                    id.ToString(),
                    priority,
                    When.Always, // Всегда перезаписывать
                    CommandFlags.FireAndForget
                );
            }

            // Выполняем транзакцию
            bool committed = await transaction.ExecuteAsync();

            if (!committed)
            {
                Console.WriteLine("Транзакция не выполнена. Возможно, конфликт изменений.");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка обновления приоритетов: {ex.Message}");
        }
    }

    public void Dispose() => _redis?.Dispose();
}