using Microsoft.Extensions.Configuration;

namespace PokemonRedRL.Agent;

public enum VisionRuntimeMode
{
    Normal,
    Diagnostics,
    NoveltyEvaluator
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
            throw new InvalidOperationException("Vision learning is not available until S11; use --vision-diagnostics true.");
        return VisionRuntimeMode.Normal;
    }
}