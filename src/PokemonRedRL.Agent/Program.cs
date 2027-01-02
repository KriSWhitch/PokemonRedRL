using System;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PokemonRedRL.Core.Emulator;
using PokemonRedRL.Core.Helpers;
using PokemonRedRL.Core.Interfaces;
using PokemonRedRL.Core.Services;
using PokemonRedRL.Models.Configuration;
using PokemonRedRL.Models.Interfaces;
using PokemonRedRL.Models.ReinforcementLearning;
using PokemonRedRL.Models.Services;
using PokemonRedRL.Utils.Helpers;
using PokemonRedRL.Vision;
using StackExchange.Redis;

namespace PokemonRedRL.Agent;

internal class Program
{
    private static async Task Main(string[] args)
    {
        using var configuration = AgentRuntimeConfiguration.Load(args);
        var explicitPort = ParseIntArg(args, "--port") ?? configuration.GetValue<int?>("port");
        var explicitHost = ParseStringArg(args, "--host") ?? configuration["host"] ?? "127.0.0.1";
        var agentIndex = ParseIntArg(args, "--agent-index") ?? configuration.GetValue<int?>("agent-index") ?? 0;
        if (configuration.GetValue<bool>("emulator-probe"))
        {
            Environment.ExitCode = await ProbeEmulatorAsync(explicitHost, explicitPort);
            return;
        }
        var visionMode = VisionRuntimeMode.Normal;
        FrameBinding? visualBinding = null;
        VisualReplaySettings? replaySettings = null;
        VisualTrainingCheckpointOptions? checkpointOptions = null;
        try
        {
            visionMode = AgentRuntimeConfiguration.ResolveVisionMode(configuration);
            checkpointOptions = AgentRuntimeConfiguration.ParseCheckpointOptions(args, visionMode, agentIndex);
            if (visionMode == VisionRuntimeMode.Diagnostics)
            {
                Environment.ExitCode = await VisionDiagnostics.RunAsync(configuration);
                return;
            }
            if (visionMode == VisionRuntimeMode.NoveltyEvaluator)
            {
                Environment.ExitCode = await VisionDiagnostics.RunNoveltyEvaluatorAsync(configuration);
                return;
            }
            if (visionMode == VisionRuntimeMode.VisualLearning)
            {
                if (!OperatingSystem.IsWindows())
                    throw new PlatformNotSupportedException("Visual learning requires the Windows S9 window capture backend.");
                if (string.IsNullOrWhiteSpace(configuration["Vision:ManagedFramePipe"]))
                    visualBinding = AgentRuntimeConfiguration.LoadVisualFrameBinding(
                        configuration, explicitHost, explicitPort, agentIndex);
                else if (!explicitPort.HasValue)
                    throw new InvalidOperationException("Visual learning requires an explicit emulator --port.");
                replaySettings = VisualReplaySettings.Parse(configuration["S11_REPLAY_BUDGET_BYTES"]);
            }
        }
        catch (Exception error) when (error is InvalidOperationException or ArgumentException or IOException or
            System.Text.Json.JsonException or FormatException or PlatformNotSupportedException or KeyNotFoundException or
            InvalidDataException)
        {
            Console.Error.WriteLine($"Vision startup failed: {error.Message}");
            Environment.ExitCode = 2;
            return;
        }

        // Настройка хоста с DI
        var host = Host.CreateDefaultBuilder(args)
            .ConfigureAppConfiguration((_, builder) => builder.AddConfiguration(configuration))
            .ConfigureServices(services =>
            {
                services.AddLogging(logging =>
                {
                    logging.AddConsole();
                    logging.AddDebug();
                    logging.SetMinimumLevel(LogLevel.Debug);
                });

                services.AddSingleton<NetworkConfigFactory>(_ => new NetworkConfigFactory(host: explicitHost));
                services.AddSingleton<ParameterServer>();
                services.AddSingleton<IParameterServer>(provider =>
                    provider.GetRequiredService<ParameterServer>());
                services.AddSingleton<RedisConfig>(new RedisConfig());
                services.AddSingleton<ConnectionMultiplexer>(provider =>
                    ConnectionMultiplexer.Connect(
                        Environment.GetEnvironmentVariable("REDIS_CONNECTION") ?? "localhost:6379"));
                if (visionMode != VisionRuntimeMode.VisualLearning)
                {
                    services.AddSingleton<AdaptiveLRScheduler>(provider =>
                    {
                        var paramServer = provider.GetRequiredService<ParameterServer>();
                        return new AdaptiveLRScheduler(
                            baseLR: 0.001f,
                            windowSize: 20,
                            paramServer: paramServer
                        );
                    });
                    services.AddHostedService<RedisMaintenanceService>();
                }

                if (explicitPort.HasValue)
                {
                    services.AddScoped<NetworkConfig>(_ => new NetworkConfig
                    {
                        Host = explicitHost,
                        Port = explicitPort.Value,
                        TimeoutMs = 5000,
                        MaxRetries = 5
                    });
                }
                else
                {
                    services.AddScoped<NetworkConfig>(provider =>
                        provider.GetRequiredService<NetworkConfigFactory>().Create()
                    );
                }
                services.AddScoped<ConnectionManager>();
                services.AddScoped<SocketProtocol>();
                services.AddScoped<GameStateSerializer>();
                services.AddScoped<ProgressEvidenceSerializer>();
                services.AddScoped<ProgressEvidenceRuntimeAttestor>(provider =>
                    new ProgressEvidenceRuntimeAttestor(provider.GetRequiredService<NetworkConfig>()));
                services.AddScoped<IEmulatorClient, MGBAEmulatorClient>();
                services.AddScoped<IButtonCommandClient, MGBAEmulatorClient>();
                services.AddScoped<IProgressEvidenceClient, MGBAProgressEvidenceClient>();
                services.AddScoped<EnvironmentProgressEvidenceConsumer>();
                if (visionMode == VisionRuntimeMode.VisualLearning)
                {
                    services.AddSingleton(replaySettings!);
                    if (visualBinding is null)
                    {
                        services.AddScoped<IFrameProvider>(_ =>
                            new ManagedFrameProvider(configuration["Vision:ManagedFramePipe"]!));
                    }
                    else
                    {
                        services.AddScoped<IWindowCaptureBackend, Win32CaptureBackend>();
                        services.AddScoped<IFrameProvider>(provider =>
                            new WindowFrameProvider(visualBinding,
                                provider.GetRequiredService<IWindowCaptureBackend>()));
                    }
                    services.AddScoped<IVisionPreprocessorService, VisionPreprocessorService>();
                    services.AddScoped<VisualAgentState>();
                    services.AddSingleton<RedisVisualExperienceRepository>();
                    services.AddSingleton<IVisualExperienceRepository>(
                        provider => provider.GetRequiredService<RedisVisualExperienceRepository>());
                    services.AddScoped<VisualDqnTrainer>();
                    services.AddSingleton<IVisualTrainingCheckpointStore>(
                        provider => new FileVisualTrainingCheckpointStore(
                            provider.GetRequiredService<RedisConfig>()));
                    if (checkpointOptions is not null)
                        services.AddSingleton(checkpointOptions);
                    services.AddScoped<VisualExplorationAgent>();
                }
                else
                {
                    services.AddScoped<ExplorationAgent>();
                    services.AddScoped<IRewardCalculatorService, RewardCalculatorService>();
                    services.AddScoped<IStatePreprocessorService, StatePreprocessorService>();
                    services.AddSingleton<RedisExperienceRepository>();
                    services.AddSingleton<IExperienceRepository>(
                        provider => provider.GetRequiredService<RedisExperienceRepository>());
                    services.AddSingleton<IProgressRewardCommitStore>(
                        provider => provider.GetRequiredService<RedisExperienceRepository>());
                }
            })
        .Build();

        if (visionMode != VisionRuntimeMode.VisualLearning)
        {
            using var scope = host.Services.CreateScope();
            var lrScheduler = scope.ServiceProvider.GetRequiredService<AdaptiveLRScheduler>();
            await lrScheduler.LoadStateAsync();
        }

        if (explicitPort.HasValue)
        {
            if (visionMode == VisionRuntimeMode.VisualLearning)
                await RunSingleVisualAgentAsync(host, agentIndex, explicitPort.Value);
            else
                await RunSingleAgentAsync(host, agentIndex, explicitPort.Value);
            return;
        }

        await RunLegacyMultiAgentAsync(host);
    }

    private static async Task<int> ProbeEmulatorAsync(string host, int? port)
    {
        if (string.IsNullOrWhiteSpace(host) || port is not (> 0 and <= 65535))
        {
            Console.Error.WriteLine("Emulator probe requires an explicit valid --port and host.");
            return 2;
        }

        var config = new NetworkConfig { Host = host, Port = port.Value, TimeoutMs = 5000, MaxRetries = 1 };
        using var connection = new ConnectionManager(config);
        var client = new MGBAProgressEvidenceClient(new SocketProtocol(connection, config), new ProgressEvidenceSerializer());
        try
        {
            var result = await client.ReadProgressEvidenceAsync();
            Console.WriteLine($"Emulator probe: {result.Outcome}: {result.Reason ?? "none"}");
            return 0;
        }
        catch (Exception error) when (error is IOException or SocketException or TimeoutException or
            InvalidOperationException or JsonException or OperationCanceledException)
        {
            Console.Error.WriteLine($"Emulator probe failed: {error.Message}");
            return 2;
        }
    }

    private static int? ParseIntArg(string[] args, string name)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase)
                && int.TryParse(args[i + 1], out var value))
            {
                return value;
            }
        }
        return null;
    }

    private static string? ParseStringArg(string[] args, string name)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1];
            }
        }
        return null;
    }

    // Single-process, single-agent mode (control panel: one process per emulator slot).
    private static async Task RunSingleAgentAsync(IHost host, int agentIndex, int port)
    {
        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

        using var agentScope = host.Services.CreateScope();
        var agent = agentScope.ServiceProvider.GetRequiredService<ExplorationAgent>();

        Console.WriteLine($"Agent {agentIndex} initialized on port {port} (single-agent mode)");

        try
        {
            while (!cts.Token.IsCancellationRequested)
            {
                Console.WriteLine($"Agent {agentIndex} starting new episode");
                await agent.RunEpisodeAsync(cts);
            }
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine($"Agent {agentIndex} stopped gracefully");
        }
        finally
        {
            if (agent is IDisposable disposable)
                disposable.Dispose();
        }
    }

    private static async Task RunSingleVisualAgentAsync(IHost host, int agentIndex, int port)
    {
        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

        using var agentScope = host.Services.CreateScope();
        var agent = agentScope.ServiceProvider.GetRequiredService<VisualExplorationAgent>();
        Console.WriteLine($"Visual agent {agentIndex} initialized on port {port}");

        try
        {
            agent.InitializeCheckpoint();
            while (!cts.Token.IsCancellationRequested)
            {
                Console.WriteLine($"Visual agent {agentIndex} starting a new episode");
                await agent.RunEpisodeAsync(cts);
            }
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine($"Visual agent {agentIndex} stopped gracefully");
        }
        finally
        {
            if (cts.IsCancellationRequested)
                agent.SaveCheckpoint();
        }
    }

    // Legacy behavior: one process internally running NUMBER_OF_AGENTS agents, ports discovered
    // via NetworkConfigFactory scanning. Kept for manual/dev use outside the control panel.
    private static async Task RunLegacyMultiAgentAsync(IHost host)
    {
        const int NUMBER_OF_AGENTS = 10;


        // Оптимальное количество потоков (можно настроить под вашу систему)
        var maxDegreeOfParallelism = Environment.ProcessorCount * 2;

        // Создаем специальный планировщик для контроля потоков
        var taskScheduler = new ConcurrentExclusiveSchedulerPair(
            TaskScheduler.Default,
            maxConcurrencyLevel: maxDegreeOfParallelism).ConcurrentScheduler;

        var agents = new List<ExplorationAgent>();
        var agentTasks = new List<Task>();

        // Создаем отдельный CancellationTokenSource для управления выполнением
        var cts = new CancellationTokenSource();

        try
        {
            // 1. Инициализация агентов с балансировкой
            for (int i = 0; i < NUMBER_OF_AGENTS; i++)
            {
                using var agentScope = host.Services.CreateScope();
                var agent = agentScope.ServiceProvider.GetRequiredService<ExplorationAgent>();
                agents.Add(agent);

                Console.WriteLine($"Agent {i + 1} initialized");

                // 2. Немедленный запуск задачи для агента
                var agentTask = Task.Factory.StartNew(async () =>
                {
                    try
                    {
                        while (!cts.Token.IsCancellationRequested)
                        {
                            Console.WriteLine($"Agent {agent.GetHashCode()} starting new episode");
                            await agent.RunEpisodeAsync(cts);
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        // Корректная обработка отмены
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Agent error: {ex.Message}");
                    }
                }, cts.Token, TaskCreationOptions.LongRunning, taskScheduler).Unwrap();

                agentTasks.Add(agentTask);
            }

            // 3. Ожидание завершения по внешнему условию
            // (например, можно добавить проверку времени или другой критерий)
            await Task.Delay(Timeout.InfiniteTimeSpan, cts.Token);
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("All agents stopped gracefully");
        }
        finally
        {
            // 4. Корректное завершение работы
            cts.Cancel();
            await Task.WhenAll(agentTasks).ConfigureAwait(false);

            foreach (var agent in agents)
            {
                if (agent is IDisposable disposable)
                    disposable.Dispose();
            }
        }
    }
}