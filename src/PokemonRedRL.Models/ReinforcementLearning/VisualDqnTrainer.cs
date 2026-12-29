using PokemonRedRL.Models.Configuration;
using PokemonRedRL.Models.Experience;
using PokemonRedRL.Models.Interfaces;
using PokemonRedRL.Models.Services;
using PokemonRedRL.Utils.Enums;
using TorchSharp;
using TorchSharp.Modules;
using System.Security.Cryptography;
using static TorchSharp.torch;
using static TorchSharp.torch.nn;

namespace PokemonRedRL.Models.ReinforcementLearning;

public sealed class VisualDqnTrainer : IDisposable
{
    private const int DefaultBatchSize = 32;
    private const int TargetSyncInterval = 500;
    private const float Gamma = 0.99f;
    private VisualPokeDQN _model;
    private VisualPokeDQN _targetModel;
    private Adam _optimizer;
    private torch.Generator _randomGenerator;
    private readonly torch.Device _device;
    private readonly IVisualExperienceRepository _replay;
    private readonly IParameterServer _parameterServer;
    private readonly string _modelKey;
    private readonly int _batchSize;
    private readonly double _learningRate;
    private readonly double _discountFactor;
    private readonly int _targetSyncInterval;
    private int _trainStepCount;
    private bool _disposed;

    public int TrainStepCount => _trainStepCount;
    public float? LastTrainingLoss { get; private set; }

    public VisualDqnTrainer(IVisualExperienceRepository replay, IParameterServer parameterServer,
        RedisConfig redisConfig, int batchSize = DefaultBatchSize, torch.Device? device = null,
        ulong? randomSeed = null)
    {
        ArgumentNullException.ThrowIfNull(replay);
        ArgumentNullException.ThrowIfNull(parameterServer);
        ArgumentNullException.ThrowIfNull(redisConfig);
        if (batchSize < 1)
            throw new ArgumentOutOfRangeException(nameof(batchSize));

        _replay = replay;
        _parameterServer = parameterServer;
        _batchSize = batchSize;
        _learningRate = 0.0001;
        _discountFactor = Gamma;
        _targetSyncInterval = TargetSyncInterval;
        _device = device ?? torch.CPU;
        _modelKey = $"{redisConfig.KeyPrefix}s11:visual:v1:model:state_dict";
        _model = new VisualPokeDQN().to(_device);
        _targetModel = new VisualPokeDQN().to(_device);
        CopyWeights(_model, _targetModel);
        _optimizer = optim.Adam(_model.parameters(), _learningRate);
        _randomGenerator = new torch.Generator(
            randomSeed ?? unchecked((ulong)RandomNumberGenerator.GetInt32(int.MaxValue)), _device);
    }

    public ActionType SelectAction(VisualObservationSnapshot observation, bool evaluation = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(observation);
        ValidateObservation(observation);

        using var scope = NewDisposeScope();
        var (frames, actions, mask) = CreateObservationTensors(observation);
        using (no_grad())
        {
            var qValues = _model.Forward(frames, actions, mask, useNoise: !evaluation,
                generator: _randomGenerator);
            return (ActionType)qValues.argmax().item<long>();
        }
    }

    public async Task<bool> TrainFromReplayAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        LastTrainingLoss = null;
        var uniformCount = Math.Max(1, _batchSize / 4);
        var uniform = await _replay.SampleAsync(uniformCount, cancellationToken);
        var prioritized = await _replay.SamplePrioritizedAsync(_batchSize, cancellationToken);
        var batch = uniform.Concat(prioritized)
            .Where(VisualExperiencePolicy.IsEligible)
            .DistinctBy(experience => experience.StreamId)
            .Take(_batchSize)
            .ToList();
        if (batch.Count < _batchSize)
            return false;

        var training = TrainStep(batch);
        LastTrainingLoss = training.Loss;
        for (var index = 0; index < batch.Count; index++)
            batch[index].Priority = Math.Max(training.TdErrors[index] + 1e-5f, 1e-5f);
        await _replay.UpdatePrioritiesAsync(batch, cancellationToken);

        if (++_trainStepCount % _targetSyncInterval == 0)
        {
            CopyWeights(_model, _targetModel);
            await SyncGlobalModelAsync();
        }
        return true;
    }

    private (float[] TdErrors, float Loss) TrainStep(IReadOnlyList<VisualExperienceV1> batch)
    {
        VisualExperiencePolicy.EnsureEligible(batch);
        _model.train();
        using var scope = NewDisposeScope();
        var current = CreateBatchTensors(batch, next: false);
        var next = CreateBatchTensors(batch, next: true);
        var actions = tensor(batch.Select(experience => (long)experience.Action).ToArray(),
            dtype: ScalarType.Int64, device: _device).unsqueeze(-1);
        var rewards = tensor(batch.Select(experience => experience.Reward).ToArray(),
            dtype: ScalarType.Float32, device: _device);

        Tensor targets;
        using (no_grad())
        {
            var nextActions = _model.Forward(next.Frames, next.Actions, next.Mask,
                useNoise: true, generator: _randomGenerator).argmax(1);
            var nextValues = _targetModel.Forward(next.Frames, next.Actions, next.Mask, useNoise: false)
                .gather(1, nextActions.unsqueeze(-1)).squeeze(-1);
            targets = (rewards + Gamma * nextValues).MoveToOuterDisposeScope();
        }

        var currentValues = _model.Forward(current.Frames, current.Actions, current.Mask,
                useNoise: true, generator: _randomGenerator)
            .gather(1, actions).squeeze(-1);
        var tdErrors = (targets - currentValues.detach()).abs().data<float>().ToArray();
        var loss = functional.smooth_l1_loss(currentValues, targets);
        var lossValue = loss.item<float>();
        if (!float.IsFinite(lossValue))
            throw new InvalidDataException("Visual DQN produced a non-finite training loss.");
        _optimizer.zero_grad();
        loss.backward();
        torch.nn.utils.clip_grad_norm_(_model.parameters(), 10.0);
        _optimizer.step();
        return (tdErrors, lossValue);
    }

    private (Tensor Frames, Tensor Actions, Tensor Mask) CreateBatchTensors(
        IReadOnlyList<VisualExperienceV1> batch, bool next)
    {
        var frameValues = new float[batch.Count * VisualExperiencePolicy.FrameCount *
                                    VisualExperiencePolicy.FrameSize];
        var actionValues = new long[batch.Count * VisualExperiencePolicy.FrameCount];
        var maskValues = new float[actionValues.Length];
        for (var batchIndex = 0; batchIndex < batch.Count; batchIndex++)
        {
            var experience = batch[batchIndex];
            var frameOffset = batchIndex * VisualExperiencePolicy.FrameCount * VisualExperiencePolicy.FrameSize;
            var sourceFrames = experience.StateFrames;
            if (!next)
            {
                CopyNormalized(sourceFrames, frameValues, frameOffset);
                FillActionHistory(experience.ActionHistory, experience.ActionValidityMask,
                    actionValues, maskValues, batchIndex * 4);
            }
            else
            {
                var nextObservation = VisualExperiencePolicy.CreateNextObservation(experience);
                CopyNormalized(nextObservation.Frames, frameValues, frameOffset);
                FillActionHistory(nextObservation.ActionHistory, nextObservation.ActionValidityMask,
                    actionValues, maskValues, batchIndex * 4);
            }
        }

        var frames = tensor(frameValues, dtype: ScalarType.Float32, device: _device)
            .reshape(batch.Count, VisualExperiencePolicy.FrameCount, 84, 84);
        var actions = tensor(actionValues, dtype: ScalarType.Int64, device: _device)
            .reshape(batch.Count, VisualExperiencePolicy.FrameCount);
        var mask = tensor(maskValues, dtype: ScalarType.Float32, device: _device)
            .reshape(batch.Count, VisualExperiencePolicy.FrameCount);
        return (frames, actions, mask);
    }

    private static void FillActionHistory(byte[] history, byte validity, long[] actions,
        float[] mask, int offset)
    {
        for (var index = 0; index < VisualExperiencePolicy.FrameCount; index++)
        {
            actions[offset + index] = history[index];
            mask[offset + index] = (validity & (1 << index)) == 0 ? 0f : 1f;
        }
    }

    private (Tensor Frames, Tensor Actions, Tensor Mask) CreateObservationTensors(
        VisualObservationSnapshot observation)
    {
        var frameValues = observation.Frames.Select(value => value / 127.5f - 1f).ToArray();
        var actionValues = observation.ActionHistory.Select(value => (long)value).ToArray();
        var maskValues = Enumerable.Range(0, 4)
            .Select(index => (observation.ActionValidityMask & (1 << index)) == 0 ? 0f : 1f)
            .ToArray();
        return (
            tensor(frameValues, dtype: ScalarType.Float32, device: _device).reshape(1, 4, 84, 84),
            tensor(actionValues, dtype: ScalarType.Int64, device: _device).reshape(1, 4),
            tensor(maskValues, dtype: ScalarType.Float32, device: _device).reshape(1, 4));
    }

    private static void CopyNormalized(byte[] source, float[] target, int offset) =>
        CopyNormalized(source.AsSpan(), target, offset);

    private static void CopyNormalized(ReadOnlySpan<byte> source, float[] target, int offset)
    {
        for (var index = 0; index < source.Length; index++)
            target[offset + index] = source[index] / 127.5f - 1f;
    }

    private async Task SyncGlobalModelAsync()
    {
        var global = await _parameterServer.PullStateDict(_modelKey);
        if (global is not null)
        {
            try
            {
                _model.load_state_dict(global);
                _targetModel.load_state_dict(global);
            }
            finally
            {
                foreach (var tensorValue in global.Values)
                    tensorValue.Dispose();
            }
        }

        var state = _model.state_dict();
        _parameterServer.PushStateDict(state, _modelKey);
    }

    private static void CopyWeights(VisualPokeDQN source, VisualPokeDQN target)
    {
        var state = source.state_dict();
        target.load_state_dict(state);
    }

    public VisualTrainingCheckpointMetadata CreateCheckpointMetadata(string checkpointId, int agentIndex)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!IsCpuDevice(_device))
            throw new InvalidOperationException("Visual training checkpoints support CPU trainers only.");
        return VisualTrainingCheckpointMetadata.CreateCurrent(
            checkpointId, agentIndex, _batchSize, _learningRate, _discountFactor, _targetSyncInterval);
    }

    public VisualTrainingCheckpointState CaptureCheckpointState()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!IsCpuDevice(_device))
            throw new InvalidOperationException("Visual training checkpoints support CPU trainers only.");
        return new VisualTrainingCheckpointState(
            SerializeModelState(_model),
            SerializeModelState(_targetModel),
            SerializeOptimizerState(_optimizer),
            SerializeGeneratorState(_randomGenerator),
            _trainStepCount,
            LastTrainingLoss);
    }

    public void RestoreCheckpointState(VisualTrainingCheckpointState state)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(state);
        if (!IsCpuDevice(_device))
            throw new InvalidOperationException("Visual training checkpoints support CPU trainers only.");
        if (state.TrainStepCount < 0
            || state.LastTrainingLoss is { } loss && !float.IsFinite(loss))
            throw new InvalidDataException("Checkpoint trainer counters are invalid.");

        VisualPokeDQN? candidateModel = null;
        VisualPokeDQN? candidateTarget = null;
        Adam? candidateOptimizer = null;
        torch.Generator? candidateGenerator = null;
        var committed = false;
        try
        {
            candidateModel = new VisualPokeDQN().to(_device);
            candidateTarget = new VisualPokeDQN().to(_device);
            RestoreModelState(candidateModel, state.ModelState);
            RestoreModelState(candidateTarget, state.TargetModelState);
            candidateOptimizer = optim.Adam(candidateModel.parameters(), _learningRate);
            RestoreOptimizerState(candidateOptimizer, state.OptimizerState);
            candidateGenerator = new torch.Generator(0, _device);
            RestoreGeneratorState(candidateGenerator, state.RandomGeneratorState);

            var oldModel = _model;
            var oldTarget = _targetModel;
            var oldOptimizer = _optimizer;
            var oldGenerator = _randomGenerator;
            _model = candidateModel;
            _targetModel = candidateTarget;
            _optimizer = candidateOptimizer;
            _randomGenerator = candidateGenerator;
            _trainStepCount = state.TrainStepCount;
            LastTrainingLoss = state.LastTrainingLoss;
            committed = true;

            oldOptimizer.Dispose();
            oldModel.Dispose();
            oldTarget.Dispose();
            oldGenerator.Dispose();
        }
        catch (EndOfStreamException error)
        {
            throw new InvalidDataException("Checkpoint training state is truncated.", error);
        }
        finally
        {
            if (!committed)
            {
                candidateOptimizer?.Dispose();
                candidateModel?.Dispose();
                candidateTarget?.Dispose();
                candidateGenerator?.Dispose();
            }
        }
    }

    private static bool IsCpuDevice(torch.Device device) =>
        string.Equals(device.ToString(), torch.CPU.ToString(), StringComparison.OrdinalIgnoreCase);

    private static byte[] SerializeModelState(VisualPokeDQN model)
    {
        var state = model.state_dict();
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(state.Count);
        foreach (var (name, tensorValue) in state.OrderBy(item => item.Key, StringComparer.Ordinal))
        {
            writer.Write(name);
            tensorValue.Save(writer);
        }
        return stream.ToArray();
    }

    private static void RestoreModelState(VisualPokeDQN model, byte[] payload)
    {
        using var stream = new MemoryStream(payload, writable: false);
        using var reader = new BinaryReader(stream);
        var count = reader.ReadInt32();
        if (count is < 1 or > 256)
            throw new InvalidDataException("Checkpoint model state has an invalid tensor count.");

        var loaded = new Dictionary<string, Tensor>(count, StringComparer.Ordinal);
        try
        {
            for (var index = 0; index < count; index++)
            {
                var name = reader.ReadString();
                if (string.IsNullOrWhiteSpace(name) || loaded.ContainsKey(name))
                    throw new InvalidDataException("Checkpoint model state contains an invalid tensor name.");
                loaded.Add(name, Tensor.Load(reader));
            }
            if (stream.Position != stream.Length)
                throw new InvalidDataException("Checkpoint model state contains trailing data.");

            var expected = model.state_dict();
            if (loaded.Count != expected.Count
                || expected.Any(pair =>
                    !loaded.TryGetValue(pair.Key, out var value)
                    || !pair.Value.shape.SequenceEqual(value.shape)
                    || pair.Value.dtype != value.dtype
                    || !string.Equals(value.device.ToString(), torch.CPU.ToString(),
                        StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("Checkpoint model tensors do not match the trainer architecture.");

            var (missing, unexpected) = model.load_state_dict(loaded, strict: true);
            if (missing.Count != 0 || unexpected.Count != 0)
                throw new InvalidDataException("Checkpoint model state is incomplete.");
        }
        catch (EndOfStreamException error)
        {
            throw new InvalidDataException("Checkpoint model state is truncated.", error);
        }
        finally
        {
            foreach (var tensorValue in loaded.Values)
                tensorValue.Dispose();
        }
    }

    private static byte[] SerializeOptimizerState(Adam optimizer)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
            optimizer.save_state_dict(writer);
        return stream.ToArray();
    }

    private static void RestoreOptimizerState(Adam optimizer, byte[] payload)
    {
        using var stream = new MemoryStream(payload, writable: false);
        using var reader = new BinaryReader(stream);
        optimizer.load_state_dict(reader);
        if (stream.Position != stream.Length)
            throw new InvalidDataException("Checkpoint optimizer state contains trailing data.");
    }

    private static byte[] SerializeGeneratorState(torch.Generator generator)
    {
        using var state = generator.get_state();
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        state.Save(writer);
        return stream.ToArray();
    }

    private static void RestoreGeneratorState(torch.Generator generator, byte[] payload)
    {
        using var stream = new MemoryStream(payload, writable: false);
        using var reader = new BinaryReader(stream);
        using var state = Tensor.Load(reader);
        if (stream.Position != stream.Length)
            throw new InvalidDataException("Checkpoint random generator state contains trailing data.");
        generator.set_state(state);
    }

    private static void ValidateObservation(VisualObservationSnapshot observation)
    {
        if (observation.Frames.Length != VisualExperiencePolicy.FrameCount * VisualExperiencePolicy.FrameSize ||
            observation.ActionHistory.Length != VisualExperiencePolicy.FrameCount ||
            (observation.ActionValidityMask & 0b1111_0000) != 0 ||
            (observation.ActionValidityMask & (observation.ActionValidityMask + 1)) != 0)
            throw new InvalidDataException("Visual observation has an unsupported shape or validity mask.");
        for (var index = 0; index < 4; index++)
        {
            if (observation.ActionHistory[index] >= VisualExperiencePolicy.ActionCount)
                throw new InvalidDataException("Visual observation contains an unknown action.");
            if ((observation.ActionValidityMask & (1 << index)) == 0 && observation.ActionHistory[index] != 0)
                throw new InvalidDataException("Invalid action-history slots must be zero.");
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        _optimizer.Dispose();
        _model.Dispose();
        _targetModel.Dispose();
        _randomGenerator.Dispose();
    }
}
