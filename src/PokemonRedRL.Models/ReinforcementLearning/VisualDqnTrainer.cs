using PokemonRedRL.Models.Configuration;
using PokemonRedRL.Models.Experience;
using PokemonRedRL.Models.Interfaces;
using PokemonRedRL.Models.Services;
using PokemonRedRL.Utils.Enums;
using StackExchange.Redis;
using TorchSharp;
using static TorchSharp.torch;
using static TorchSharp.torch.nn;

namespace PokemonRedRL.Models.ReinforcementLearning;

public sealed class VisualDqnTrainer : IDisposable
{
    private const int DefaultBatchSize = 32;
    private const int TargetSyncInterval = 500;
    private const float Gamma = 0.99f;
    private readonly VisualPokeDQN _model;
    private readonly VisualPokeDQN _targetModel;
    private readonly optim.Optimizer _optimizer;
    private readonly torch.Device _device;
    private readonly IVisualExperienceRepository _replay;
    private readonly ParameterServer _parameterServer;
    private readonly string _modelKey;
    private readonly int _batchSize;
    private int _trainStepCount;
    private bool _disposed;

    public int TrainStepCount => _trainStepCount;
    public float? LastTrainingLoss { get; private set; }

    public VisualDqnTrainer(IVisualExperienceRepository replay, ParameterServer parameterServer,
        RedisConfig redisConfig, int batchSize = DefaultBatchSize, torch.Device? device = null)
    {
        ArgumentNullException.ThrowIfNull(replay);
        ArgumentNullException.ThrowIfNull(parameterServer);
        ArgumentNullException.ThrowIfNull(redisConfig);
        if (batchSize < 1)
            throw new ArgumentOutOfRangeException(nameof(batchSize));

        _replay = replay;
        _parameterServer = parameterServer;
        _batchSize = batchSize;
        _device = device ?? torch.CPU;
        _modelKey = $"{redisConfig.KeyPrefix}s11:visual:v1:model:state_dict";
        _model = new VisualPokeDQN().to(_device);
        _targetModel = new VisualPokeDQN().to(_device);
        CopyWeights(_model, _targetModel);
        _optimizer = optim.Adam(_model.parameters(), 0.0001);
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
            var qValues = _model.Forward(frames, actions, mask, useNoise: !evaluation);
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

        if (++_trainStepCount % TargetSyncInterval == 0)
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
            var nextActions = _model.Forward(next.Frames, next.Actions, next.Mask, useNoise: true).argmax(1);
            var nextValues = _targetModel.Forward(next.Frames, next.Actions, next.Mask, useNoise: false)
                .gather(1, nextActions.unsqueeze(-1)).squeeze(-1);
            targets = (rewards + Gamma * nextValues).MoveToOuterDisposeScope();
        }

        var currentValues = _model.Forward(current.Frames, current.Actions, current.Mask, useNoise: true)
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
    }
}
