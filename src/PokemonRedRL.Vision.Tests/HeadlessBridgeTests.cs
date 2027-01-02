using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using PokemonRedRL.Agent;
using PokemonRedRL.Core.Emulator;
using PokemonRedRL.Core.Helpers;
using PokemonRedRL.DAL.Models;
using PokemonRedRL.Utils.Helpers;
using Xunit;

namespace PokemonRedRL.Vision.Tests;

public sealed class HeadlessBridgeTests
{
    [HeadlessBridgeFact]
    public async Task ManagedClientReceivesUnsupportedEvidenceFromHeadlessBridge()
    {
        var config = Configuration();
        using var connection = new ConnectionManager(config);
        var client = new MGBAProgressEvidenceClient(new SocketProtocol(connection, config), new ProgressEvidenceSerializer());

        var result = await client.ReadProgressEvidenceAsync();

        Assert.Equal(ProgressEvidenceOutcome.Unsupported, result.Outcome);
        Assert.Equal("unsupported_build", result.Reason);
    }

    [HeadlessBridgeFact]
    public async Task InvalidActionIsRejectedWithMatchingRequestId()
    {
        var config = Configuration();
        using var client = new TcpClient();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await client.ConnectAsync(config.Host, config.Port, timeout.Token);
        using var reader = new StreamReader(client.GetStream(), Encoding.UTF8, leaveOpen: true);
        using var writer = new StreamWriter(client.GetStream(), new UTF8Encoding(false), leaveOpen: true)
        {
            AutoFlush = true,
            NewLine = "\n"
        };
        const string requestId = "0123456789abcdef0123456789abcdef";
        await writer.WriteLineAsync(
            """{"version":1,"request_id":"0123456789abcdef0123456789abcdef","kind":"action","payload":{"button":"invalid"}}""".AsMemory(),
            timeout.Token);
        var response = await reader.ReadLineAsync(timeout.Token);
        Assert.NotNull(response);
        using var json = JsonDocument.Parse(response);
        Assert.Equal(requestId, json.RootElement.GetProperty("request_id").GetString());
        var payload = json.RootElement.GetProperty("payload");
        Assert.Equal("rejected", payload.GetProperty("outcome").GetString());
        Assert.Equal("unsupported_button", payload.GetProperty("error").GetString());
    }

    [HeadlessBridgeFact]
    public async Task AgentProbeExitsWithoutRedisOrTraining()
    {
        var config = Configuration();
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        start.ArgumentList.Add(typeof(AgentRuntimeConfiguration).Assembly.Location);
        foreach (var argument in new[] { "--emulator-probe", "true", "--host", config.Host, "--port", config.Port.ToString() })
            start.ArgumentList.Add(argument);
        start.Environment["REDIS_CONNECTION"] = "127.0.0.1:1,connectTimeout=100,abortConnect=true";
        using var process = Process.Start(start)!;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var output = process.StandardOutput.ReadToEndAsync(timeout.Token);
        var errors = process.StandardError.ReadToEndAsync(timeout.Token);
        try
        {
            await process.WaitForExitAsync(timeout.Token);
            Assert.Equal(0, process.ExitCode);
            Assert.Contains("Unsupported: unsupported_build", await output);
            Assert.DoesNotContain("RedisConnectionException", await errors);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync();
            }
        }
    }

    private static NetworkConfig Configuration() => new()
    {
        Host = Environment.GetEnvironmentVariable("S16_TEST_HOST") ?? "127.0.0.1",
        Port = int.Parse(Environment.GetEnvironmentVariable("S16_TEST_PORT")!),
        TimeoutMs = 5000,
        MaxRetries = 1
    };

    public sealed class HeadlessBridgeFactAttribute : FactAttribute
    {
        public HeadlessBridgeFactAttribute()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("S16_TEST_PORT")))
                Skip = "Set S16_TEST_PORT only for an isolated headless bridge.";
        }
    }
}
