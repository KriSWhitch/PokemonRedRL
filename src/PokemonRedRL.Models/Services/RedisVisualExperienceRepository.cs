using System.Diagnostics;
using System.Globalization;
using MessagePack;
using PokemonRedRL.Models.Configuration;
using PokemonRedRL.Models.Experience;
using PokemonRedRL.Models.Interfaces;
using StackExchange.Redis;

namespace PokemonRedRL.Models.Services;

public sealed class RedisVisualExperienceRepository : IVisualExperienceRepository, IDisposable
{
    private const int ScanPageSize = 256;
    private const int MaximumBatchSize = 4096;
    private static readonly TimeSpan LockLease = TimeSpan.FromSeconds(30);
    private readonly IDatabase _database;
    private readonly long _budgetBytes;
    private readonly string _streamKey;
    private readonly string _prioritySetKey;
    private readonly string _priorityValuesKey;
    private readonly string _statusKey;
    private readonly string _lockKey;
    private readonly SemaphoreSlim _localGate = new(1, 1);

    public RedisVisualExperienceRepository(ConnectionMultiplexer redis, RedisConfig config,
        VisualReplaySettings settings)
    {
        ArgumentNullException.ThrowIfNull(redis);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(settings);
        if (!ProgressRewardCommitProtocol.IsSafeKeyPrefix(config.KeyPrefix))
            throw new ArgumentException("Redis key prefix is malformed.", nameof(config));
        if (settings.BudgetBytes <= 0)
            throw new ArgumentOutOfRangeException(nameof(settings), "Visual replay budget must be positive.");

        _database = redis.GetDatabase();
        _budgetBytes = settings.BudgetBytes;
        var prefix = $"{config.KeyPrefix}s11:visual:v1:";
        _streamKey = $"{prefix}experiences";
        _prioritySetKey = $"{prefix}priorities";
        _priorityValuesKey = $"{prefix}priority-values";
        _statusKey = $"{prefix}status";
        _lockKey = $"{prefix}write-lock";
    }

    public async Task AddAsync(VisualExperienceV1 experience, CancellationToken cancellationToken = default)
    {
        EnsureEligible(experience);
        var payload = MessagePackSerializer.Serialize(experience);
        var priority = experience.Priority;

        await WithWriteLockAsync(async () =>
        {
            await EnsureIndexReadyAsync();
            await _database.StringSetAsync(_statusKey, "updating");
            var id = await _database.StreamAddAsync(_streamKey, [new NameValueEntry("data", payload)]);
            if (id.IsNullOrEmpty)
                throw new InvalidDataException("Redis did not return an ID for the visual replay entry.");

            var idText = id.ToString();
            await _database.HashSetAsync(_priorityValuesKey, idText,
                priority.ToString("R", CultureInfo.InvariantCulture));
            await _database.SortedSetAddAsync(_prioritySetKey, idText, priority);
            await TrimToBudgetAsync();
            await _database.StringSetAsync(_statusKey, "ready");

            if (await _database.SortedSetScoreAsync(_prioritySetKey, idText) is null)
                throw new InvalidOperationException(
                    "The visual replay budget cannot retain one experience; increase S11_REPLAY_BUDGET_BYTES.");
            experience.StreamId = idText;
        }, cancellationToken);
    }

    public async Task<IReadOnlyList<VisualExperienceV1>> SampleAsync(int count,
        CancellationToken cancellationToken = default)
    {
        ValidateBatchSize(count);
        return await WithWriteLockAsync(async () =>
        {
            await EnsureIndexReadyAsync();
            cancellationToken.ThrowIfCancellationRequested();
            var ids = await _database.SortedSetRandomMembersAsync(_prioritySetKey, count);
            return await ReadEligibleExperiencesAsync(ids, cancellationToken);
        }, cancellationToken);
    }

    public async Task<IReadOnlyList<VisualExperienceV1>> SamplePrioritizedAsync(int count,
        CancellationToken cancellationToken = default)
    {
        ValidateBatchSize(count);
        return await WithWriteLockAsync(async () =>
        {
            await EnsureIndexReadyAsync();
            cancellationToken.ThrowIfCancellationRequested();
            var poolSize = Math.Min(MaximumBatchSize, checked(count * 4));
            var candidates = await _database.SortedSetRangeByScoreWithScoresAsync(
                _prioritySetKey, order: Order.Descending, take: poolSize);
            var selected = ChooseWeighted(candidates, count);
            return await ReadEligibleExperiencesAsync(selected, cancellationToken);
        }, cancellationToken);
    }

    public async Task UpdatePrioritiesAsync(IEnumerable<VisualExperienceV1> experiences,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(experiences);
        var updates = experiences.ToArray();
        if (updates.Length > MaximumBatchSize)
            throw new ArgumentOutOfRangeException(nameof(experiences), $"Priority batch cannot exceed {MaximumBatchSize}.");
        foreach (var experience in updates)
        {
            EnsureEligible(experience);
            if (string.IsNullOrWhiteSpace(experience.StreamId) ||
                !float.IsFinite(experience.Priority) || experience.Priority <= 0f)
                throw new InvalidDataException("A visual replay priority update has an invalid ID or priority.");
        }

        await WithWriteLockAsync(async () =>
        {
            await EnsureIndexReadyAsync();
            await _database.StringSetAsync(_statusKey, "updating");
            foreach (var experience in updates)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var entry = await ReadStreamEntryAsync(experience.StreamId);
                if (entry is null)
                {
                    // A sampled item may be evicted while its batch is being trained.
                    await _database.SortedSetRemoveAsync(_prioritySetKey, experience.StreamId);
                    await _database.HashDeleteAsync(_priorityValuesKey, experience.StreamId);
                    continue;
                }
                var score = experience.Priority;
                await _database.HashSetAsync(_priorityValuesKey, experience.StreamId,
                    score.ToString("R", CultureInfo.InvariantCulture));
                await _database.SortedSetAddAsync(_prioritySetKey, experience.StreamId, score);
            }
            await TrimToBudgetAsync();
            await _database.StringSetAsync(_statusKey, "ready");
        }, cancellationToken);
    }

    public async Task<long> GetMemoryUsageBytesAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var total = 0L;
        foreach (var key in new[] { _streamKey, _prioritySetKey, _priorityValuesKey, _statusKey, _lockKey })
        {
            var result = await _database.ExecuteAsync("MEMORY", "USAGE", key);
            if (!result.IsNull)
                total = checked(total + (long)result);
        }
        return total;
    }

    private async Task EnsureIndexReadyAsync()
    {
        await EnsureKeyTypesAsync();
        if (await _database.StringGetAsync(_statusKey) == "ready")
            return;

        await _database.StringSetAsync(_statusKey, "rebuilding");
        await _database.KeyDeleteAsync(_prioritySetKey);
        RedisValue minimumId = "-";
        while (true)
        {
            var page = await _database.StreamRangeAsync(_streamKey, minimumId, "+",
                ScanPageSize, Order.Ascending);
            if (page.Length == 0)
                break;

            var priorityEntries = new List<SortedSetEntry>(page.Length);
            var missingPriorities = new List<HashEntry>();
            foreach (var entry in page)
            {
                var payload = (byte[]?)entry["data"];
                if (payload is null)
                    continue;
                var experience = MessagePackSerializer.Deserialize<VisualExperienceV1>(payload);
                if (!VisualExperiencePolicy.IsEligible(experience))
                    continue;

                var id = entry.Id.ToString();
                var stored = await _database.HashGetAsync(_priorityValuesKey, id);
                var priority = ParsePriority(stored) ?? experience.Priority;
                if (!float.IsFinite(priority) || priority <= 0f)
                    continue;
                priorityEntries.Add(new SortedSetEntry(id, priority));
                if (stored.IsNull)
                    missingPriorities.Add(new HashEntry(id,
                        priority.ToString("R", CultureInfo.InvariantCulture)));
            }

            if (missingPriorities.Count > 0)
                await _database.HashSetAsync(_priorityValuesKey, missingPriorities.ToArray());
            if (priorityEntries.Count > 0)
                await _database.SortedSetAddAsync(_prioritySetKey, priorityEntries.ToArray());

            minimumId = $"({page[^1].Id}";
            if (page.Length < ScanPageSize)
                break;
        }

        await TrimToBudgetAsync();
        await _database.StringSetAsync(_statusKey, "ready");
    }

    private async Task<IReadOnlyList<VisualExperienceV1>> ReadEligibleExperiencesAsync(
        RedisValue[] ids, CancellationToken cancellationToken)
    {
        var result = new List<VisualExperienceV1>(ids.Length);
        foreach (var id in ids)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var entry = await ReadStreamEntryAsync(id.ToString());
            if (entry is null)
                continue;
            var payload = (byte[]?)entry.Value["data"];
            if (payload is null)
                throw new InvalidDataException($"Visual replay entry '{id}' has no payload.");
            var experience = MessagePackSerializer.Deserialize<VisualExperienceV1>(payload);
            if (!VisualExperiencePolicy.IsEligible(experience))
                continue;
            experience.StreamId = id.ToString();
            var storedPriority = await _database.HashGetAsync(_priorityValuesKey, id.ToString());
            experience.Priority = ParsePriority(storedPriority) ?? experience.Priority;
            result.Add(experience);
        }
        return result;
    }

    private async Task<StreamEntry?> ReadStreamEntryAsync(string id)
    {
        var entries = await _database.StreamRangeAsync(_streamKey, id, id, 1);
        return entries.Length == 0 ? null : entries[0];
    }

    private async Task TrimToBudgetAsync()
    {
        while (await GetMemoryUsageBytesAsync() > _budgetBytes)
        {
            var oldest = await _database.StreamRangeAsync(_streamKey, count: 1, messageOrder: Order.Ascending);
            if (oldest.Length == 0)
                throw new InvalidOperationException(
                    "S11_REPLAY_BUDGET_BYTES is smaller than the visual replay index overhead.");

            var id = oldest[0].Id.ToString();
            await _database.SortedSetRemoveAsync(_prioritySetKey, id);
            await _database.HashDeleteAsync(_priorityValuesKey, id);
            await _database.StreamDeleteAsync(_streamKey, [oldest[0].Id]);
        }
    }

    private async Task EnsureKeyTypesAsync()
    {
        var expected = new[]
        {
            (_streamKey, RedisType.Stream),
            (_prioritySetKey, RedisType.SortedSet),
            (_priorityValuesKey, RedisType.Hash),
            (_statusKey, RedisType.String)
        };
        foreach (var (key, type) in expected)
        {
            var actual = await _database.KeyTypeAsync(key);
            if (actual != RedisType.None && actual != type)
                throw new InvalidDataException(
                    $"Visual replay key '{key}' has type {actual}; expected {type}. No key was modified.");
        }
    }

    private Task WithWriteLockAsync(Func<Task> action, CancellationToken cancellationToken) =>
        WithWriteLockAsync(async () =>
        {
            await action();
            return true;
        }, cancellationToken);

    private async Task<T> WithWriteLockAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken)
    {
        await _localGate.WaitAsync(cancellationToken);
        try
        {
            var token = Guid.NewGuid().ToString("N");
            var timeout = Stopwatch.StartNew();
            while (!await _database.LockTakeAsync(_lockKey, token, LockLease))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (timeout.Elapsed >= TimeSpan.FromSeconds(10))
                    throw new TimeoutException("Timed out waiting for the visual replay Redis write lock.");
                await Task.Delay(20, cancellationToken);
            }

            try
            {
                var result = await action();
                if (await _database.LockQueryAsync(_lockKey) != token)
                    throw new TimeoutException("The visual replay Redis lock expired before the operation completed.");
                return result;
            }
            finally
            {
                await _database.LockReleaseAsync(_lockKey, token);
            }
        }
        finally
        {
            _localGate.Release();
        }
    }

    private static RedisValue[] ChooseWeighted(SortedSetEntry[] candidates, int count)
    {
        var remaining = candidates
            .Where(candidate => double.IsFinite(candidate.Score) && candidate.Score > 0)
            .Select(candidate => (candidate.Element, Weight: candidate.Score))
            .ToList();
        var selected = new List<RedisValue>(Math.Min(count, remaining.Count));
        while (selected.Count < count && remaining.Count > 0)
        {
            var total = remaining.Sum(candidate => candidate.Weight);
            var choice = Random.Shared.NextDouble() * total;
            var index = 0;
            while (index < remaining.Count - 1 && choice >= remaining[index].Weight)
            {
                choice -= remaining[index].Weight;
                index++;
            }
            selected.Add(remaining[index].Element);
            remaining.RemoveAt(index);
        }
        return selected.ToArray();
    }

    private static float? ParsePriority(RedisValue value)
    {
        return float.TryParse(value.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture,
            out var priority) && float.IsFinite(priority) && priority > 0f
            ? priority
            : null;
    }

    private static void EnsureEligible(VisualExperienceV1 experience)
    {
        ArgumentNullException.ThrowIfNull(experience);
        if (!VisualExperiencePolicy.IsEligible(experience))
            throw new InvalidDataException("Visual replay accepts only valid VisualExperienceV1 DisabledZero experiences.");
    }

    private static void ValidateBatchSize(int count)
    {
        if (count is < 1 or > MaximumBatchSize)
            throw new ArgumentOutOfRangeException(nameof(count), $"Batch size must be 1..{MaximumBatchSize}.");
    }

    public void Dispose() => _localGate.Dispose();
}
