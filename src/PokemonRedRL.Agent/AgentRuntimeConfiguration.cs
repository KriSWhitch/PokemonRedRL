using Microsoft.Extensions.Configuration;
using PokemonRedRL.Vision;

namespace PokemonRedRL.Agent;

public enum VisionRuntimeMode
{
    Normal,
    Diagnostics,
    NoveltyEvaluator,
    VisualLearning
}

public sealed record VisualTrainingCheckpointOptions(string CheckpointId, bool Resume, int AgentIndex);

public static class AgentRuntimeConfiguration
{
    public static ConfigurationRoot Load(string[] args, string? baseDirectory = null, string? workingDirectory = null)
    {
        baseDirectory = Path.GetFullPath(baseDirectory ?? AppContext.BaseDirectory);
        workingDirectory = Path.GetFullPath(workingDirectory ?? Environment.CurrentDirectory);
        var environment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? "Production";
        var builder = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(baseDirectory, "appsettings.json"), optional: true)
            .AddJsonFile(Path.Combine(baseDirectory, $"appsettings.{environment}.json"), optional: true);
        if (!string.Equals(baseDirectory, workingDirectory, StringComparison.OrdinalIgnoreCase))
        {
            builder.AddJsonFile(Path.Combine(workingDirectory, "appsettings.json"), optional: true)
                .AddJsonFile(Path.Combine(workingDirectory, $"appsettings.{environment}.json"), optional: true);
        }
        return (ConfigurationRoot)builder.AddEnvironmentVariables().AddCommandLine(args).Build();
    }

    public static bool IsDiagnostic(IConfiguration configuration)
        => ResolveVisionMode(configuration) == VisionRuntimeMode.Diagnostics;

    public static VisionRuntimeMode ResolveVisionMode(IConfiguration configuration)
    {
        var enabled = configuration.GetValue<bool>("Vision:Enabled");
        var diagnostic = configuration.GetValue<bool>("vision-diagnostics");
        var noveltyEvaluator = configuration.GetValue<bool>("vision-novelty-evaluator");
        if (diagnostic && noveltyEvaluator)
            throw new InvalidOperationException("Choose either vision-diagnostics or vision-novelty-evaluator, not both.");
        if ((diagnostic || noveltyEvaluator) && !enabled)
            throw new InvalidOperationException("Vision tools require Vision.Enabled=true (--Vision:Enabled true).");
        if (diagnostic)
            return VisionRuntimeMode.Diagnostics;
        if (noveltyEvaluator)
            return VisionRuntimeMode.NoveltyEvaluator;
        if (enabled)
            return VisionRuntimeMode.VisualLearning;
        return VisionRuntimeMode.Normal;
    }

    public static VisualTrainingCheckpointOptions? ParseCheckpointOptions(
        string[] args, VisionRuntimeMode mode, int agentIndex)
    {
        string? checkpointId = null;
        var resume = false;
        for (var index = 0; index < args.Length; index++)
        {
            if (string.Equals(args[index], "--checkpoint-id", StringComparison.OrdinalIgnoreCase))
            {
                if (checkpointId is not null || index + 1 >= args.Length)
                    throw new InvalidOperationException("--checkpoint-id requires one unique value.");
                checkpointId = args[++index];
            }
            else if (string.Equals(args[index], "--resume", StringComparison.OrdinalIgnoreCase))
            {
                if (resume)
                    throw new InvalidOperationException("--resume may be specified only once.");
                resume = true;
            }
        }

        if (checkpointId is null)
        {
            if (resume)
                throw new InvalidOperationException("--resume requires --checkpoint-id.");
            return null;
        }

        if (mode != VisionRuntimeMode.VisualLearning)
            throw new InvalidOperationException("Training checkpoints are available only in visual-learning mode.");
        if (string.IsNullOrWhiteSpace(checkpointId)
            || checkpointId.Length > 128
            || !checkpointId.All(character =>
                character is >= 'a' and <= 'z'
                or >= 'A' and <= 'Z'
                or >= '0' and <= '9'
                or '_' or '-'))
            throw new InvalidOperationException("--checkpoint-id may contain only letters, digits, hyphens, or underscores.");
        if (agentIndex < 0)
            throw new InvalidOperationException("Visual-learning agent index must be non-negative.");

        return new VisualTrainingCheckpointOptions(checkpointId, resume, agentIndex);
    }

    public static FrameBinding LoadVisualFrameBinding(IConfiguration configuration,
        string host, int? port, int agentIndex)
    {
        if (!port.HasValue)
            throw new InvalidOperationException("Visual learning requires an explicit emulator --port.");
        var manifestPath = configuration["Vision:ManifestPath"];
        if (string.IsNullOrWhiteSpace(manifestPath))
            throw new InvalidOperationException("Vision:ManifestPath must identify the S9 run manifest.");

        var region = new FrameRegion(
            RequireViewportCoordinate(configuration, "Vision:Viewport:X"),
            RequireViewportCoordinate(configuration, "Vision:Viewport:Y"),
            RequireViewportCoordinate(configuration, "Vision:Viewport:Width"),
            RequireViewportCoordinate(configuration, "Vision:Viewport:Height"));
        return FrameBinding.Load(manifestPath, agentIndex, host, port.Value, region);
    }

    private static int RequireViewportCoordinate(IConfiguration configuration, string key)
    {
        if (!int.TryParse(configuration[key], out var value))
            throw new InvalidOperationException($"{key} must be an integer.");
        return value;
    }
}