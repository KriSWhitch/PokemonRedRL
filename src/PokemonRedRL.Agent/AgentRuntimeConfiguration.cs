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