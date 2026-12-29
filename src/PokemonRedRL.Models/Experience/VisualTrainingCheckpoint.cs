using PokemonRedRL.Utils.Enums;
using TorchSharp;
using static TorchSharp.torch;

namespace PokemonRedRL.Models.Experience;

public sealed record VisualTrainingCheckpointMetadata(
    int FormatVersion,
    string CheckpointId,
    int AgentIndex,
    string ArchitectureId,
    int SchemaVersion,
    int ObservationVersion,
    int ActionSetVersion,
    string RewardContractVersion,
    string ReplayContractVersion,
    string RewardCatalogVersion,
    string LedgerMode,
    string? PlaythroughId,
    string? RomSha256,
    string? ReadMapId,
    long? LedgerVersion,
    string Device,
    string TorchSharpVersion,
    string LibTorchVersion,
    string Optimizer,
    double LearningRate,
    int BatchSize,
    double DiscountFactor,
    int TargetSyncInterval)
{
    public static VisualTrainingCheckpointMetadata CreateCurrent(
        string checkpointId,
        int agentIndex,
        int batchSize,
        double learningRate,
        double discountFactor,
        int targetSyncInterval) =>
        new(
            FormatVersion: 1,
            CheckpointId: checkpointId,
            AgentIndex: agentIndex,
            ArchitectureId: "visual-poke-dqn.v1",
            SchemaVersion: 1,
            ObservationVersion: 1,
            ActionSetVersion: 1,
            RewardContractVersion: global::PokemonRedRL.Models.Experience.RewardContractVersion.DisabledZero.ToString(),
            ReplayContractVersion: "s11-visual.v1",
            RewardCatalogVersion: ProgressRewardCommitProtocol.RewardCatalogVersion,
            LedgerMode: "NotApplicable",
            PlaythroughId: null,
            RomSha256: null,
            ReadMapId: null,
            LedgerVersion: null,
            Device: "cpu",
            TorchSharpVersion: typeof(torch).Assembly.GetName().Version?.ToString()
                ?? throw new InvalidOperationException("TorchSharp assembly version is unavailable."),
            LibTorchVersion: torch.__version__,
            Optimizer: "Adam",
            LearningRate: learningRate,
            BatchSize: batchSize,
            DiscountFactor: discountFactor,
            TargetSyncInterval: targetSyncInterval);
}

public sealed record VisualTrainingCheckpointState(
    byte[] ModelState,
    byte[] TargetModelState,
    byte[] OptimizerState,
    byte[] RandomGeneratorState,
    int TrainStepCount,
    float? LastTrainingLoss);

public sealed record VisualTrainingCheckpoint(
    VisualTrainingCheckpointMetadata Metadata,
    DateTimeOffset SavedAtUtc,
    VisualTrainingCheckpointState State);
