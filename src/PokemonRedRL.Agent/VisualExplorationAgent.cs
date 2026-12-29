using Microsoft.Extensions.Logging;
using PokemonRedRL.Core.Emulator;
using PokemonRedRL.Core.Helpers;
using PokemonRedRL.Core.Interfaces;
using PokemonRedRL.Models.Experience;
using PokemonRedRL.Models.Interfaces;
using PokemonRedRL.Models.ReinforcementLearning;
using PokemonRedRL.Utils.Enums;
using PokemonRedRL.Vision;

namespace PokemonRedRL.Agent;

public sealed class VisualExplorationAgent
{
    private const int MaximumEpisodeSteps = 10_000;
    private static readonly TimeSpan ActionInterval = TimeSpan.FromMilliseconds(250);
    private readonly IEmulatorClient _emulator;
    private readonly IFrameProvider _frameProvider;
    private readonly VisualAgentState _state;
    private readonly IVisualExperienceRepository _replay;
    private readonly VisualDqnTrainer _trainer;
    private readonly EnvironmentProgressEvidenceConsumer _progressEvidence;
    private readonly ILogger<VisualExplorationAgent> _logger;
    private bool _captureUnavailableLogged;

    public VisualExplorationAgent(IEmulatorClient emulator, IFrameProvider frameProvider,
        VisualAgentState state, IVisualExperienceRepository replay, VisualDqnTrainer trainer,
        EnvironmentProgressEvidenceConsumer progressEvidence, ILogger<VisualExplorationAgent> logger)
    {
        _emulator = emulator;
        _frameProvider = frameProvider;
        _state = state;
        _replay = replay;
        _trainer = trainer;
        _progressEvidence = progressEvidence;
        _logger = logger;
    }

    public async Task RunEpisodeAsync(CancellationTokenSource cancellation)
    {
        ArgumentNullException.ThrowIfNull(cancellation);
        var token = cancellation.Token;
        var observation = await WaitForObservationAsync(token);

        for (var step = 0; step < MaximumEpisodeSteps && !token.IsCancellationRequested; step++)
        {
            var action = _trainer.SelectAction(observation);
            ActionExecutor.ExecuteAction(_emulator, action);
            _state.RecordAction(action);
            await Task.Delay(ActionInterval, token);

            var nextObservation = _state.Observe(Capture(token));
            if (nextObservation is null)
            {
                observation = await WaitForObservationAsync(token);
                continue;
            }

            var experience = new VisualExperienceV1
            {
                StateFrames = observation.Frames,
                NextFrame = nextObservation.Frames.AsSpan(
                    (VisualExperiencePolicy.FrameCount - 1) * VisualExperiencePolicy.FrameSize,
                    VisualExperiencePolicy.FrameSize).ToArray(),
                ActionHistory = observation.ActionHistory,
                ActionValidityMask = observation.ActionValidityMask,
                Action = action,
                Reward = 0f,
                Done = false,
                RewardContractVersion = RewardContractVersion.DisabledZero
            };
            await _replay.AddAsync(experience, token);
            if (await _trainer.TrainFromReplayAsync(token))
            {
                var loss = _trainer.LastTrainingLoss ??
                           throw new InvalidOperationException("A completed visual training step has no loss.");
                _logger.LogDebug("Visual learner step {Step} loss {Loss:F6}",
                    _trainer.TrainStepCount, loss);
            }
            observation = nextObservation;
        }

        if (!token.IsCancellationRequested)
        {
            var evidence = await _progressEvidence.ReadAsync(token);
            var metrics = VisualEpisodeMetricsFactory.Create(
                evidence, _trainer.TrainStepCount, _trainer.LastTrainingLoss);
            _logger.LogInformation("Visual episode metrics {@Metrics}", metrics);
        }

        _state.Reset();
        _logger.LogInformation(
            "Visual episode ended after {StepLimit} steps; reward and terminal labels remain disabled.",
            MaximumEpisodeSteps);
    }

    private async Task<VisualObservationSnapshot> WaitForObservationAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var observation = _state.Observe(Capture(cancellationToken));
            if (observation is not null)
                return observation;
            await Task.Delay(ActionInterval, cancellationToken);
        }
    }

    private FrameCapture Capture(CancellationToken cancellationToken)
    {
        var capture = _frameProvider.Capture(cancellationToken);
        if (!capture.Success && !_captureUnavailableLogged)
        {
            _logger.LogWarning("Visual capture unavailable; pausing without RAM fallback: {Error}", capture.Error);
            _captureUnavailableLogged = true;
        }
        else if (capture.Success && _captureUnavailableLogged)
        {
            _logger.LogInformation("Visual capture recovered; collecting a new temporal window.");
            _captureUnavailableLogged = false;
        }
        return capture;
    }
}
