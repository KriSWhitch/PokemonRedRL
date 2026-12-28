using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Channels;
using PokemonRedRL.ControlPanel.Services;
using PokemonRedRL.Core.Emulator;
using PokemonRedRL.Core.Helpers;
using PokemonRedRL.DAL.Models;
using PokemonRedRL.Utils.Enums;
using PokemonRedRL.Utils.Helpers;
using Xunit;

namespace PokemonRedRL.Vision.Tests;

public sealed class SocketProtocolTests
{
    private static readonly TimeSpan Guard = TimeSpan.FromSeconds(5);
    private const string EvidenceReadMapId = "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1";

    [LuaIntegrationTheory]
    [Trait("Category", "LuaIntegration")]
    [InlineData(Buttons.ButtonA, "none", "Accepted", 1)]
    [InlineData(Buttons.ButtonB, "none", "Accepted", 1)]
    [InlineData(Buttons.ButtonSelect, "none", "Accepted", 1)]
    [InlineData(Buttons.ButtonStart, "none", "Accepted", 1)]
    [InlineData(Buttons.ButtonRight, "none", "Accepted", 1)]
    [InlineData(Buttons.ButtonLeft, "none", "Accepted", 1)]
    [InlineData(Buttons.ButtonUp, "none", "Accepted", 1)]
    [InlineData(Buttons.ButtonDown, "none", "Accepted", 1)]
    [InlineData(Buttons.ButtonA, "unsupported_version", "Rejected", 0)]
    [InlineData(Buttons.ButtonA, "unsupported_button", "Rejected", 0)]
    [InlineData(Buttons.ButtonA, "extra_null", "Rejected", 0)]
    [InlineData(Buttons.ButtonA, "bad_id", "Unknown", 0)]
    [InlineData(Buttons.ButtonA, "lost_ack", "Unknown", 1)]
    public async Task ActionCrossLanguageRoundTrip(Buttons button, string fault, string outcome, int enqueues)
    {
        using var guard = new CancellationTokenSource(Guard);
        var sourceDirectory = TestSourceDirectory();
        var start = new ProcessStartInfo
        {
            FileName = Environment.GetEnvironmentVariable("POKEMONREDRL_TEST_LUA")!,
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false), StandardOutputEncoding = Encoding.UTF8
        };
        start.ArgumentList.Add(Path.Combine(sourceDirectory, "LuaBridgeTransportTests.lua"));
        start.ArgumentList.Add(Path.GetFullPath(Path.Combine(sourceDirectory, "../mGBA-0.10.5-win64/scripts/mgba_socket.lua")));
        start.ArgumentList.Add("--stdio");
        using var process = new Process { StartInfo = start };
        Assert.True(process.Start());
        var stderr = process.StandardError.ReadToEndAsync();
        try
        {
            Assert.Equal("READY", await process.StandardOutput.ReadLineAsync(guard.Token));
            var observedEnqueues = -1;
            var observedKeyCalls = -1;
            await using var peer = new LoopbackPeer(async (command, stream, token) =>
            {
                var request = JsonNode.Parse(command)!;
                if (fault == "unsupported_version") request["version"] = 2;
                if (fault == "unsupported_button") request["payload"]!["button"] = "ButtonAB";
                if (fault == "extra_null") request["payload"]!["extra"] = null;
                if (fault == "bad_id") request["request_id"] = "wrong";
                await process.StandardInput.WriteLineAsync(JsonSerializer.Serialize(new
                {
                    wire = (fault is "none" or "lost_ack" ? command : request.ToJsonString()) + "\n",
                    lost_ack = fault == "lost_ack"
                }).AsMemory(), token);
                await process.StandardInput.FlushAsync(token);
                var line = await process.StandardOutput.ReadLineAsync(token);
                Assert.NotNull(line);
                using var observed = JsonDocument.Parse(line);
                observedEnqueues = observed.RootElement.GetProperty("enqueues").GetInt32();
                observedKeyCalls = observed.RootElement.GetProperty("key_calls").GetInt32();
                Assert.Equal(fault is "lost_ack" or "bad_id", observed.RootElement.GetProperty("closed").GetBoolean());
                var wire = Encoding.UTF8.GetBytes(observed.RootElement.GetProperty("wire").GetString()!);
                foreach (var value in wire) await stream.WriteAsync(new byte[] { value }, token);
            });
            var config = peer.Config;
            using var connection = new ConnectionManager(config);
            var client = new MGBAEmulatorClient(config, new SocketProtocol(connection, config), new GameStateSerializer());

            var result = await client.SendButtonCommandAsync(button, guard.Token).WaitAsync(guard.Token);

            await peer.Completion.WaitAsync(guard.Token);
            Assert.Equal(outcome, result.Outcome.ToString());
            Assert.Equal(enqueues, observedEnqueues);
            Assert.Equal(enqueues * 2, observedKeyCalls);
            Assert.Equal(1, peer.RequestCount);
            if (outcome == "Rejected")
                Assert.Equal(fault == "extra_null" ? "invalid_request" : fault, result.Error);
            if (outcome == "Unknown")
                Assert.Throws<InvalidOperationException>(() => { _ = connection.Stream; });
            await process.WaitForExitAsync(guard.Token);
            Assert.Equal(0, process.ExitCode);
            Assert.Equal("", await stderr.WaitAsync(guard.Token));
        }
        finally
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync().WaitAsync(Guard);
        }
    }

    [LuaIntegrationFact]
    [Trait("Category", "LuaIntegration")]
    public async Task EvidenceCrossLanguageRoundTrip()
    {
        using var guard = new CancellationTokenSource(Guard);
        var sourceDirectory = TestSourceDirectory();
        var start = new ProcessStartInfo
        {
            FileName = Environment.GetEnvironmentVariable("POKEMONREDRL_TEST_LUA")!,
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false), StandardOutputEncoding = Encoding.UTF8
        };
        start.ArgumentList.Add(Path.Combine(sourceDirectory, "LuaBridgeTransportTests.lua"));
        start.ArgumentList.Add(Path.GetFullPath(Path.Combine(sourceDirectory, "../mGBA-0.10.5-win64/scripts/mgba_socket.lua")));
        start.ArgumentList.Add("--stdio");
        using var process = new Process { StartInfo = start };
        Assert.True(process.Start());
        var stderr = process.StandardError.ReadToEndAsync();
        try
        {
            Assert.Equal("READY", await process.StandardOutput.ReadLineAsync(guard.Token));
            var nativePayload = CreateNativeEvidencePayload();
            var observedEvidenceCalls = 0;
            var observedReadMapId = "";
            var observedBudgetMs = 0;
            await using var peer = new LoopbackPeer(async (command, stream, token) =>
            {
                using var request = JsonDocument.Parse(command);
                var root = request.RootElement;
                Assert.Equal("evidence", root.GetProperty("kind").GetString());
                Assert.Equal(EvidenceReadMapId,
                    root.GetProperty("payload").GetProperty("read_map_id").GetString());
                await process.StandardInput.WriteLineAsync(JsonSerializer.Serialize(new
                {
                    wire = command + "\n",
                    native_payload = nativePayload
                }).AsMemory(), token);
                await process.StandardInput.FlushAsync(token);
                var line = await process.StandardOutput.ReadLineAsync(token);
                Assert.NotNull(line);
                using var observed = JsonDocument.Parse(line);
                var result = observed.RootElement;
                Assert.False(result.GetProperty("closed").GetBoolean());
                observedEvidenceCalls = result.GetProperty("evidence_calls").GetInt32();
                observedReadMapId = result.GetProperty("evidence_read_map_id").GetString()!;
                observedBudgetMs = result.GetProperty("evidence_budget_ms").GetInt32();
                Assert.Equal(0, result.GetProperty("enqueues").GetInt32());
                Assert.Equal(0, result.GetProperty("key_calls").GetInt32());
                var wire = Encoding.UTF8.GetBytes(result.GetProperty("wire").GetString()!);
                foreach (var value in wire) await stream.WriteAsync(new byte[] { value }, token);
            });
            var config = peer.Config;
            using var connection = new ConnectionManager(config);
            var client = new MGBAProgressEvidenceClient(
                new SocketProtocol(connection, config), new ProgressEvidenceSerializer(),
                "mgba-s10-evidence-v1+c65e8a3d4666b0ea68a01578232452f31b185332");

            var evidence = await client.ReadProgressEvidenceAsync(guard.Token).WaitAsync(guard.Token);

            await peer.Completion.WaitAsync(guard.Token);
            Assert.Equal(ProgressEvidenceOutcome.Available, evidence.Outcome);
            Assert.Equal(ProgressEvidenceContinuity.Initial, evidence.Continuity);
            Assert.NotNull(evidence.Sample);
            Assert.Equal("0123456789abcdef0123456789abcdef", evidence.Sample.SourceId);
            Assert.Equal((byte)5, evidence.Sample.Facts.BadgesMask);
            Assert.Equal((byte)0, evidence.Sample.Facts.HallOfFameTeamCount);
            Assert.True(evidence.Sample.Facts.EventGotStarter);
            Assert.True(evidence.Sample.Facts.EventGotPokedex);
            Assert.False(evidence.Sample.Facts.EventBeatChampionRival);
            Assert.False(evidence.Sample.Facts.PostCreditsReturn);
            Assert.Equal(EvidenceReadMapId, observedReadMapId);
            Assert.InRange(observedBudgetMs, 1, 5000);
            Assert.Equal(1, observedEvidenceCalls);
            Assert.Equal(1, peer.RequestCount);
            await process.WaitForExitAsync(guard.Token);
            Assert.Equal(0, process.ExitCode);
            Assert.Equal("", await stderr.WaitAsync(guard.Token));
        }
        finally
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync().WaitAsync(Guard);
        }
    }

    [Fact]
    public void GameStateSerializerBindsActualLuaSnakeCaseFields()
    {
        const string response = """
            {
              "hp":47,"map":12,"x":8,"y":19,"direction":3,"badges":173,"money":12345,
              "in_battle":true,"in_trainer_battle":true,"battle_won":true,
              "party":[
                {"species":25,"level":42,"status":3,"current_hp":45,"max_hp":50,"attack":61,"defense":55,"speed":90,"special":100,"exists":true},
                {"exists":false},{"exists":false},{"exists":false},{"exists":false},{"exists":false}
              ]
            }
            """;

        var state = new GameStateSerializer().Deserialize(response);

        Assert.Equal(47, state.Hp);
        Assert.Equal(12, state.Map);
        Assert.Equal(8, state.X);
        Assert.Equal(19, state.Y);
        Assert.Equal(3, state.Direction);
        Assert.Equal(173, state.Badges);
        Assert.Equal(12345, state.Money);
        Assert.True(state.InBattle);
        Assert.True(state.InTrainerBattle);
        Assert.True(state.BattleWon);
        Assert.Equal(6, state.Party.Count);
        var pokemon = state.Party[0];
        Assert.Equal(25, pokemon.Species);
        Assert.Equal(42, pokemon.Level);
        Assert.Equal(3, pokemon.Status);
        Assert.Equal(45, pokemon.CurrentHp);
        Assert.Equal(50, pokemon.MaxHp);
        Assert.Equal(61, pokemon.Attack);
        Assert.Equal(55, pokemon.Defense);
        Assert.Equal(90, pokemon.Speed);
        Assert.Equal(100, pokemon.Special);
        Assert.True(pokemon.Exists);
    }

    [Fact]
    public void GameStateSerializerPreservesExplicitLuaZeroAndFalseValues()
    {
        const string response = """
            {
              "hp":0,"map":0,"x":0,"y":0,"direction":0,"badges":0,"money":0,
              "in_battle":false,"in_trainer_battle":false,"battle_won":false,
              "party":[{"exists":false},{"exists":false},{"exists":false},
                {"exists":false},{"exists":false},{"exists":false}]
            }
            """;

        var state = new GameStateSerializer().Deserialize(response);

        Assert.Equal(0, state.Hp);
        Assert.Equal(0, state.Badges);
        Assert.False(state.InBattle);
        Assert.False(state.InTrainerBattle);
        Assert.False(state.BattleWon);
        Assert.Equal(6, state.Party.Count);
        var pokemon = state.Party[0];
        Assert.False(pokemon.Exists);
    }

    [Fact]
    public void GameStateSerializerRejectsInvalidOrIncompleteLuaResponses()
    {
        const string response = """
            {
              "hp":47,"map":12,"x":8,"y":19,"direction":3,"badges":173,"money":12345,
              "in_battle":true,"in_trainer_battle":true,"battle_won":true,
              "party":[
                {"species":25,"level":42,"status":3,"current_hp":45,"max_hp":50,"attack":61,"defense":55,"speed":90,"special":100,"exists":true},
                {"exists":false},{"exists":false},{"exists":false},{"exists":false},{"exists":false}
              ]
            }
            """;
        var serializer = new GameStateSerializer();

        foreach (var invalid in new[] { "", "null", "{", "{}", "{\"error\":\"data_corruption\"}" })
            Assert.Throws<FormatException>(() => serializer.Deserialize(invalid));

        foreach (var field in new[]
                 {
                     "hp", "map", "x", "y", "direction", "badges", "money", "in_battle",
                     "in_trainer_battle", "battle_won", "party"
                 })
        {
            var missing = JsonNode.Parse(response)!.AsObject();
            missing.Remove(field);
            Assert.Throws<FormatException>(() => serializer.Deserialize(missing.ToJsonString()));
        }

        foreach (var field in new[]
                 {
                     "exists", "species", "level", "status", "current_hp", "max_hp", "attack", "defense",
                     "speed", "special"
                 })
        {
            var missing = JsonNode.Parse(response)!.AsObject();
            missing["party"]![0]!.AsObject().Remove(field);
            Assert.Throws<FormatException>(() => serializer.Deserialize(missing.ToJsonString()));
        }

        var nullBoolean = JsonNode.Parse(response)!.AsObject();
        nullBoolean["in_trainer_battle"] = null;
        Assert.Throws<FormatException>(() => serializer.Deserialize(nullBoolean.ToJsonString()));

        var wrongBoolean = JsonNode.Parse(response)!.AsObject();
        wrongBoolean["in_battle"] = 1;
        Assert.Throws<FormatException>(() => serializer.Deserialize(wrongBoolean.ToJsonString()));

        var wrongIntegerType = JsonNode.Parse(response)!.AsObject();
        wrongIntegerType["hp"] = "47";
        Assert.Throws<FormatException>(() => serializer.Deserialize(wrongIntegerType.ToJsonString()));

        var outOfRangeInteger = JsonNode.Parse(response)!.AsObject();
        outOfRangeInteger["badges"] = (long)int.MaxValue + 1;
        Assert.Throws<FormatException>(() => serializer.Deserialize(outOfRangeInteger.ToJsonString()));

        var nullParty = JsonNode.Parse(response)!.AsObject();
        nullParty["party"] = null;
        Assert.Throws<FormatException>(() => serializer.Deserialize(nullParty.ToJsonString()));
    }

    private static string CreateNativeEvidencePayload() => JsonSerializer.Serialize(new
    {
        schema = ProgressEvidenceSerializer.SchemaId,
        status = "valid",
        producer_build_id = "mgba-s10-evidence-v1+c65e8a3d4666b0ea68a01578232452f31b185332",
        source_id = "0123456789abcdef0123456789abcdef",
        generation = 1UL,
        sequence = 1UL,
        rom_size = 1_048_576,
        rom_sha256 = "5ca7ba01642a3b27b0cc0b5349b52792795b62d3ed977e98a09390659af96b7b",
        read_map_id = EvidenceReadMapId,
        facts = new
        {
            badges_mask = 5,
            hof_team_count = 0,
            event_got_starter = true,
            event_got_pokedex = true,
            event_beat_champion_rival = false,
            post_credits_return = false
        }
    });

    private static string TestSourceDirectory([CallerFilePath] string sourceFile = "") =>
        Path.GetDirectoryName(sourceFile)!;

    public sealed class LuaIntegrationTheoryAttribute : TheoryAttribute
    {
        public LuaIntegrationTheoryAttribute()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("POKEMONREDRL_TEST_LUA")))
                Skip = "Set POKEMONREDRL_TEST_LUA to a local Lua 5.4 executable for the required cross-language gate.";
        }
    }

    public sealed class LuaIntegrationFactAttribute : FactAttribute
    {
        public LuaIntegrationFactAttribute()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("POKEMONREDRL_TEST_LUA")))
                Skip = "Set POKEMONREDRL_TEST_LUA to a local Lua 5.4 executable for the required cross-language gate.";
        }
    }

    [Theory]
    [InlineData(0, "io")]
    [InlineData(1, "io")]
    [InlineData(16, "io")]
    [InlineData(-1, "io")]
    [InlineData(16, "cancelled")]
    [InlineData(16, "deadline")]
    public async Task ActionPartialWriteIsUnknownAndNeverResent(int prefixLength, string failure)
    {
        using var guard = new CancellationTokenSource(Guard);
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var config = new NetworkConfig
        {
            Port = ((IPEndPoint)listener.LocalEndpoint).Port, MaxRetries = 1
        };
        var received = Task.Run(async () =>
        {
            using var peer = await listener.AcceptTcpClientAsync(guard.Token);
            using var bytes = new MemoryStream();
            await peer.GetStream().CopyToAsync(bytes, guard.Token);
            return bytes.ToArray();
        });
        var clock = new ManualClock();
        using var connection = new ConnectionManager(config, clock);
        using var cancellation = new CancellationTokenSource();
        byte[] expected = [];
        var writes = 0;
        var protocol = new SocketProtocol(connection, config, async (stream, bytes, token) =>
        {
            writes++;
            var count = prefixLength < 0 ? bytes.Length - 1 : prefixLength;
            expected = bytes[..count].ToArray();
            await stream.WriteAsync(bytes[..count], token);
            if (failure == "cancelled") await cancellation.CancelAsync();
            if (failure == "deadline") clock.Advance(TimeSpan.FromSeconds(5));
            token.ThrowIfCancellationRequested();
            throw new IOException("Controlled write failure after a possible prefix.");
        });
        var client = new MGBAEmulatorClient(config, protocol, new GameStateSerializer());

        var result = await client.SendButtonCommandAsync(Buttons.ButtonA, cancellation.Token).WaitAsync(Guard);

        Assert.Equal("Unknown", result.Outcome.ToString());
        Assert.Equal(failure == "io" ? "transport_failure" : failure, result.Error);
        Assert.NotNull(result.RequestId);
        Assert.Equal(expected, await received.WaitAsync(Guard));
        Assert.DoesNotContain((byte)'\n', expected);
        Assert.Equal(1, writes);
        Assert.False(listener.Pending());
        Assert.Throws<InvalidOperationException>(() => { _ = connection.Stream; });
    }

    [Fact]
    public async Task ActionAcceptsOnlyCorrelatedV1EnqueueAcknowledgement()
    {
        var reply = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var peer = new LoopbackPeer(async (stream, token) =>
            await stream.WriteAsync(Encoding.UTF8.GetBytes(await reply.Task.WaitAsync(token)), token));
        var config = peer.Config;
        using var connection = new ConnectionManager(config);
        var client = new MGBAEmulatorClient(config, new SocketProtocol(connection, config), new GameStateSerializer());
        var operation = client.SendButtonCommandAsync(Buttons.ButtonA);
        using var request = JsonDocument.Parse(await peer.Request.WaitAsync(Guard));
        var root = request.RootElement;
        Assert.Equal(1, root.GetProperty("version").GetInt32());
        Assert.Equal("action", root.GetProperty("kind").GetString());
        Assert.Equal("ButtonA", root.GetProperty("payload").GetProperty("button").GetString());
        var requestId = root.GetProperty("request_id").GetString();
        Assert.Equal(32, requestId!.Length);
        reply.SetResult(JsonSerializer.Serialize(new
        {
            version = 1, request_id = requestId, kind = "action", payload = new { outcome = "accepted" }
        }) + "\n");
        var result = await operation.WaitAsync(Guard);
        Assert.Equal("Accepted", result.Outcome.ToString());
        Assert.Equal(requestId, result.RequestId);
        Assert.Equal(1, peer.RequestCount);
    }

    [Theory]
    [InlineData("{\"version\":1,\"request_id\":\"ID\",\"kind\":\"action\",\"payload\":{\"outcome\":\"rejected\",\"error\":\"unsupported_version\"}}", "Rejected")]
    [InlineData("{\"version\":2,\"request_id\":\"ID\",\"kind\":\"action\",\"payload\":{\"outcome\":\"accepted\"}}", "Unknown")]
    [InlineData("{\"version\":1,\"request_id\":\"wrong\",\"kind\":\"action\",\"payload\":{\"outcome\":\"accepted\"}}", "Unknown")]
    [InlineData("{\"version\":1,\"request_id\":\"ID\",\"kind\":\"progress\",\"payload\":{\"outcome\":\"accepted\"}}", "Unknown")]
    [InlineData("{\"version\":1,\"request_id\":\"ID\",\"kind\":\"action\",\"payload\":{\"outcome\":\"accepted\",\"error\":\"failure\"}}", "Unknown")]
    [InlineData("{\"version\":1,\"request_id\":\"ID\",\"kind\":\"action\",\"payload\":{\"outcome\":\"rejected\"}}", "Unknown")]
    [InlineData("{\"version\":1,\"request_id\":\"ID\",\"kind\":\"action\",\"payload\":{\"outcome\":\"rejected\",\"error\":null}}", "Unknown")]
    [InlineData("{\"version\":1,\"request_id\":\"ID\",\"kind\":\"action\",\"payload\":{\"outcome\":\"rejected\",\"error\":\"\"}}", "Unknown")]
    [InlineData("{\"version\":1,\"request_id\":\"ID\",\"kind\":\"action\",\"payload\":{\"outcome\":\"unknown\"}}", "Unknown")]
    [InlineData("{\"version\":1,\"request_id\":\"ID\",\"kind\":\"action\",\"payload\":{\"outcome\":true}}", "Unknown")]
    [InlineData("{\"version\":\"1\",\"request_id\":\"ID\",\"kind\":\"action\",\"payload\":{\"outcome\":\"accepted\"}}", "Unknown")]
    [InlineData("{\"version\":1,\"request_id\":null,\"kind\":\"action\",\"payload\":{\"outcome\":\"accepted\"}}", "Unknown")]
    [InlineData("{\"version\":1,\"kind\":\"action\",\"payload\":{\"outcome\":\"accepted\"}}", "Unknown")]
    [InlineData("{\"version\":1,\"request_id\":\"ID\",\"request_id\":\"ID\",\"kind\":\"action\",\"payload\":{\"outcome\":\"accepted\"}}", "Unknown")]
    [InlineData("{\"version\":1,\"request_id\":\"ID\",\"kind\":\"action\",\"payload\":{\"outcome\":\"accepted\",\"outcome\":\"accepted\"}}", "Unknown")]
    [InlineData("{\"version\":1,\"request_id\":\"ID\",\"kind\":\"action\",\"payload\":null}", "Unknown")]
    [InlineData("{\"version\":1,\"request_id\":\"ID\",\"kind\":\"action\",\"payload\":{}}", "Unknown")]
    [InlineData("{\"version\":1,\"request_id\":\"ID\",\"kind\":\"action\",\"payload\":{\"outcome\":\"accepted\"},\"extra\":true}", "Unknown")]
    [InlineData("null", "Unknown")]
    [InlineData("{}", "Unknown")]
    [InlineData("[]", "Unknown")]
    [InlineData("{", "Unknown")]
    [InlineData("OK", "Unknown")]
    [InlineData("UNKNOWN_COMMAND", "Unknown")]
    public async Task ActionValidatesReplyWithoutFallbackOrResend(string response, string expected)
    {
        var reply = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var peer = new LoopbackPeer(async (stream, token) =>
            await stream.WriteAsync(Encoding.UTF8.GetBytes(await reply.Task.WaitAsync(token)), token));
        var config = peer.Config;
        using var connection = new ConnectionManager(config);
        var client = new MGBAEmulatorClient(config, new SocketProtocol(connection, config), new GameStateSerializer());
        var operation = client.SendButtonCommandAsync(Buttons.ButtonStart);
        using var request = JsonDocument.Parse(await peer.Request.WaitAsync(Guard));
        var requestId = request.RootElement.GetProperty("request_id").GetString()!;
        reply.SetResult(response.Replace("ID", requestId, StringComparison.Ordinal) + "\n");
        var result = await operation.WaitAsync(Guard);
        Assert.Equal(expected, result.Outcome.ToString());
        Assert.Equal(expected == "Rejected" ? "unsupported_version" : "invalid_response", result.Error);
        Assert.Equal(1, peer.RequestCount);
        if (expected == "Unknown") Assert.Throws<InvalidOperationException>(() => { _ = connection.Stream; });
    }

    [Theory]
    [InlineData(true, 1, "cancelled")]
    [InlineData(false, 3, "invalid_request")]
    [InlineData(false, 1, "transport_failure")]
    public async Task ActionNotSentBeforeSubmission(bool cancelled, int button, string expectedError)
    {
        var config = new NetworkConfig { Port = 0, MaxRetries = 1 };
        using var connection = new ConnectionManager(config);
        var client = new MGBAEmulatorClient(config, new SocketProtocol(connection, config), new GameStateSerializer());
        var result = await client.SendButtonCommandAsync((Buttons)button, new CancellationToken(cancelled));
        Assert.Equal("NotSent", result.Outcome.ToString());
        Assert.Equal(expectedError, result.Error);
        Assert.Throws<InvalidOperationException>(() => { _ = connection.Stream; });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ActionUnknownAfterSubmissionOnCancellationOrDeadline(bool deadline)
    {
        await using var peer = new LoopbackPeer((_, token) => Task.Delay(Timeout.InfiniteTimeSpan, token));
        var clock = new ManualClock();
        var config = peer.Config;
        using var connection = new ConnectionManager(config, clock);
        using var cancellation = new CancellationTokenSource();
        var client = new MGBAEmulatorClient(config, new SocketProtocol(connection, config), new GameStateSerializer());
        var operation = client.SendButtonCommandAsync(Buttons.ButtonA, cancellation.Token);
        await peer.Request.WaitAsync(Guard);
        if (deadline) clock.Advance(TimeSpan.FromSeconds(5));
        else await cancellation.CancelAsync();
        var result = await operation.WaitAsync(Guard);
        Assert.Equal("Unknown", result.Outcome.ToString());
        Assert.Equal(deadline ? "deadline" : "cancelled", result.Error);
        Assert.Equal(1, peer.RequestCount);
        Assert.Throws<InvalidOperationException>(() => { _ = connection.Stream; });
    }

    [Fact]
    public async Task ActionEofAfterSendIsUnknownWithoutResend()
    {
        await using var peer = new LoopbackPeer((_, _) => Task.CompletedTask);
        var config = peer.Config;
        using var connection = new ConnectionManager(config);
        var result = await new MGBAEmulatorClient(config, new SocketProtocol(connection, config), new GameStateSerializer())
            .SendButtonCommandAsync(Buttons.ButtonB).WaitAsync(Guard);
        Assert.Equal("Unknown", result.Outcome.ToString());
        Assert.Equal(1, peer.RequestCount);
        Assert.Throws<InvalidOperationException>(() => { _ = connection.Stream; });
    }

    [Fact]
    public async Task ActionCancelledWaiterIsNotSentAndPreservesLegacyOwner()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var peer = new LoopbackPeer(async (stream, token) =>
        {
            await release.Task.WaitAsync(token);
            await stream.WriteAsync(Encoding.UTF8.GetBytes("pong\n"), token);
        });
        var config = peer.Config;
        using var connection = new ConnectionManager(config);
        var protocol = new SocketProtocol(connection, config);
        var owner = protocol.SendCommandAsync("ping");
        await peer.Request.WaitAsync(Guard);
        using var cancellation = new CancellationTokenSource();
        var waiter = new MGBAEmulatorClient(config, protocol, new GameStateSerializer())
            .SendButtonCommandAsync(Buttons.ButtonA, cancellation.Token);
        await cancellation.CancelAsync();
        Assert.Equal("NotSent", (await waiter.WaitAsync(Guard)).Outcome.ToString());
        release.SetResult();
        Assert.Equal("pong", await owner.WaitAsync(Guard));
        Assert.Equal(1, peer.RequestCount);
    }

    [Fact]
    public async Task ActionOldAcknowledgementCannotConfirmNewRequestAfterReconnect()
    {
        var replies = new[]
        {
            new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously),
            new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously)
        };
        var index = 0;
        await using var peer = new LoopbackPeer(async (stream, token) =>
            await stream.WriteAsync(Encoding.UTF8.GetBytes(await replies[index++].Task.WaitAsync(token)), token), 2);
        var config = peer.Config;
        using var connection = new ConnectionManager(config);
        var client = new MGBAEmulatorClient(config, new SocketProtocol(connection, config), new GameStateSerializer());
        var first = client.SendButtonCommandAsync(Buttons.ButtonA);
        using var firstRequest = JsonDocument.Parse(await peer.ReadRequestAsync().WaitAsync(Guard));
        var oldId = firstRequest.RootElement.GetProperty("request_id").GetString();
        replies[0].SetResult("OK\n");
        Assert.Equal("Unknown", (await first.WaitAsync(Guard)).Outcome.ToString());
        var second = client.SendButtonCommandAsync(Buttons.ButtonA);
        using var nextRequest = JsonDocument.Parse(await peer.ReadRequestAsync().WaitAsync(Guard));
        Assert.NotEqual(oldId, nextRequest.RootElement.GetProperty("request_id").GetString());
        replies[1].SetResult(JsonSerializer.Serialize(new
        {
            version = 1, request_id = oldId, kind = "action", payload = new { outcome = "accepted" }
        }) + "\n");
        Assert.Equal("Unknown", (await second.WaitAsync(Guard)).Outcome.ToString());
        Assert.Equal(2, peer.RequestCount);
        Assert.Throws<InvalidOperationException>(() => { _ = connection.Stream; });
    }

    public static TheoryData<byte[][], string> ValidFrames => new()
    {
        { [Encoding.UTF8.GetBytes("pong\n")], "pong" },
        { [Encoding.UTF8.GetBytes("p"), Encoding.UTF8.GetBytes("o"), Encoding.UTF8.GetBytes("ng\n")], "pong" },
        { [new byte[] { 0xC3 }, new byte[] { 0xA9, 10 }], "\u00e9" },
        { [Encoding.UTF8.GetBytes(" pong \n")], " pong " },
        { [Encoding.UTF8.GetBytes("\n")], "" },
        { [Encoding.UTF8.GetBytes(new string('a', 65535) + "\n")], new string('a', 65535) }
    };

    public static TheoryData<byte[], Type> InvalidFrames => new()
    {
        { Encoding.UTF8.GetBytes("pong"), typeof(EndOfStreamException) },
        { [], typeof(EndOfStreamException) },
        { Encoding.UTF8.GetBytes("pong\nextra\n"), typeof(InvalidDataException) },
        { Encoding.UTF8.GetBytes("pong\r\n"), typeof(InvalidDataException) },
        { new byte[] { 0xC3, 10 }, typeof(InvalidDataException) },
        { new byte[] { 0xFF, 10 }, typeof(InvalidDataException) },
        { Encoding.UTF8.GetBytes(new string('a', 65536) + "\n"), typeof(InvalidDataException) }
    };

    public static TheoryData<string> InvalidCommands => new()
    {
        "", "ping\nget_state", "ping\r", new string('a', 1024), new string('\u00e9', 512)
    };

    [Theory]
    [MemberData(nameof(ValidFrames))]
    public async Task ReadsBoundedUtf8Fragments(byte[][] chunks, string expected)
    {
        using var stream = new FragmentStream(chunks);
        Assert.Equal(expected, await SocketProtocol.ReadLineAsync(stream, CancellationToken.None));
    }

    [Theory]
    [MemberData(nameof(InvalidFrames))]
    public async Task RejectsInvalidFrames(byte[] payload, Type exceptionType)
    {
        using var stream = new FragmentStream([payload]);
        await Assert.ThrowsAsync(exceptionType, () => SocketProtocol.ReadLineAsync(stream, CancellationToken.None));
    }

    [Theory]
    [MemberData(nameof(InvalidCommands))]
    public async Task RejectsInvalidCommandsBeforeConnecting(string command)
    {
        var config = new NetworkConfig { Port = 0, MaxRetries = 1 };
        using var connection = new ConnectionManager(config);
        var protocol = new SocketProtocol(connection, config);
        await Assert.ThrowsAnyAsync<ArgumentException>(() => protocol.SendCommandAsync(command));
    }

    [Fact]
    public async Task RejectsInvalidUtf16BeforeConnecting()
    {
        var command = new string((char)0xD800, 1);
        Assert.Throws<EncoderFallbackException>(() => new UTF8Encoding(false, true).GetBytes(command));
        var config = new NetworkConfig { Port = 0, MaxRetries = 1 };
        using var connection = new ConnectionManager(config);
        await Assert.ThrowsAsync<EncoderFallbackException>(() =>
            new SocketProtocol(connection, config).SendCommandAsync(command));
    }

    [Fact]
    public async Task AcceptsExactUtf8CommandByteLimit()
    {
        await using var peer = new LoopbackPeer((stream, token) =>
            stream.WriteAsync(Encoding.UTF8.GetBytes("pong\n"), token).AsTask());
        var config = peer.Config;
        using var connection = new ConnectionManager(config);
        var command = new string('\u00e9', 511) + "a";

        Assert.Equal("pong", await new SocketProtocol(connection, config).SendCommandAsync(command).WaitAsync(Guard));
        Assert.Equal(command, await peer.Request.WaitAsync(Guard));
        Assert.Equal(1024, Encoding.UTF8.GetByteCount(command + "\n"));
        await peer.Completion.WaitAsync(Guard);
    }

    [Fact]
    public async Task EofInvalidatesAndNextRequestReconnectsWithoutResending()
    {
        var responseCount = 0;
        await using var peer = new LoopbackPeer(async (stream, token) =>
        {
            if (Interlocked.Increment(ref responseCount) == 1) return;
            await stream.WriteAsync(Encoding.UTF8.GetBytes("pong\n"), token);
        }, connections: 2);
        var config = peer.Config;
        using var connection = new ConnectionManager(config);
        var protocol = new SocketProtocol(connection, config);

        await Assert.ThrowsAsync<EndOfStreamException>(() => protocol.SendCommandAsync("first")).WaitAsync(Guard);
        Assert.Equal(1, peer.RequestCount);
        Assert.Throws<InvalidOperationException>(() => { _ = connection.Stream; });
        Assert.Equal("pong", await protocol.SendCommandAsync("second").WaitAsync(Guard));
        await peer.Completion.WaitAsync(Guard);
        Assert.Equal(2, peer.RequestCount);
    }

    [Fact]
    public async Task PreCancelledRequestDoesNotConnect()
    {
        var config = new NetworkConfig { Port = 0, MaxRetries = 1 };
        using var connection = new ConnectionManager(config);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new SocketProtocol(connection, config).SendCommandAsync("ping", new CancellationToken(true)));
    }

    [Fact]
    public async Task CancellationAfterSendInvalidatesConnection()
    {
        await using var peer = new LoopbackPeer((_, token) => Task.Delay(Timeout.InfiniteTimeSpan, token));
        var config = peer.Config;
        using var connection = new ConnectionManager(config);
        using var cancellation = new CancellationTokenSource();
        var operation = new SocketProtocol(connection, config).SendCommandAsync("ping", cancellation.Token);
        await peer.Request.WaitAsync(Guard);
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => operation).WaitAsync(Guard);
        Assert.Throws<InvalidOperationException>(() => { _ = connection.Stream; });
        Assert.Equal(1, peer.RequestCount);
    }

    [Fact]
    public async Task DeadlineDoesNotRenewAfterPartialReplies()
    {
        var firstPart = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var continueReply = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondPart = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var peer = new LoopbackPeer(async (stream, token) =>
        {
            await stream.WriteAsync(Encoding.UTF8.GetBytes("p"), token);
            firstPart.SetResult();
            await continueReply.Task.WaitAsync(token);
            await stream.WriteAsync(Encoding.UTF8.GetBytes("o"), token);
            secondPart.SetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
        });
        var clock = new ManualClock();
        var config = peer.Config;
        using var connection = new ConnectionManager(config, clock);
        var operation = new SocketProtocol(connection, config).SendCommandAsync("ping");
        await firstPart.Task.WaitAsync(Guard);
        clock.Advance(TimeSpan.FromSeconds(4));
        continueReply.SetResult();
        await secondPart.Task.WaitAsync(Guard);
        clock.Advance(TimeSpan.FromSeconds(1));

        await Assert.ThrowsAsync<TimeoutException>(() => operation).WaitAsync(Guard);
        Assert.Equal(1, peer.RequestCount);
        Assert.Throws<InvalidOperationException>(() => { _ = connection.Stream; });
    }

    [Fact]
    public async Task DeadlineIncludesOwnershipAdmissionAcrossProtocolInstances()
    {
        await using var peer = new LoopbackPeer((_, token) => Task.Delay(Timeout.InfiniteTimeSpan, token));
        var clock = new ManualClock();
        var config = peer.Config;
        using var connection = new ConnectionManager(config, clock);
        var first = new SocketProtocol(connection, config).SendCommandAsync("first");
        await peer.Request.WaitAsync(Guard);
        var second = new SocketProtocol(connection, config).SendCommandAsync("second");
        clock.Advance(TimeSpan.FromSeconds(5));

        await Assert.ThrowsAsync<TimeoutException>(() => first).WaitAsync(Guard);
        await Assert.ThrowsAsync<TimeoutException>(() => second).WaitAsync(Guard);
        Assert.Equal(1, peer.RequestCount);
    }

    [Fact]
    public async Task CancelledWaiterDoesNotInvalidateActiveOwner()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var peer = new LoopbackPeer(async (stream, token) =>
        {
            await release.Task.WaitAsync(token);
            await stream.WriteAsync(Encoding.UTF8.GetBytes("pong\n"), token);
        });
        var config = peer.Config;
        using var connection = new ConnectionManager(config);
        var first = new SocketProtocol(connection, config).SendCommandAsync("first");
        await peer.Request.WaitAsync(Guard);
        using var cancellation = new CancellationTokenSource();
        var second = new SocketProtocol(connection, config).SendCommandAsync("second", cancellation.Token);
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => second).WaitAsync(Guard);
        release.SetResult();
        Assert.Equal("pong", await first.WaitAsync(Guard));
        Assert.Equal(1, peer.RequestCount);
        await peer.Completion.WaitAsync(Guard);
    }

    [Fact]
    public async Task DeadlineIncludesRetryDelay()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        var clock = new ManualClock();
        var config = new NetworkConfig { Port = port, MaxRetries = 60, RetryDelayMs = 4000 };
        using var connection = new ConnectionManager(config, clock);
        var operation = new SocketProtocol(connection, config).SendCommandAsync("ping");
        await clock.RetryScheduled.Task.WaitAsync(Guard);
        clock.Advance(TimeSpan.FromSeconds(5));

        await Assert.ThrowsAsync<TimeoutException>(() => operation).WaitAsync(Guard);
        Assert.Throws<InvalidOperationException>(() => { _ = connection.Stream; });
    }

    [Theory]
    [InlineData(250)]
    [InlineData(60000)]
    public async Task DeadlineUsesShorterConfigurationOrFiveSecondCap(int timeoutMs)
    {
        await using var peer = new LoopbackPeer((_, token) => Task.Delay(Timeout.InfiniteTimeSpan, token));
        var clock = new ManualClock();
        var config = new NetworkConfig { Port = peer.Config.Port, MaxRetries = 1, TimeoutMs = timeoutMs };
        using var connection = new ConnectionManager(config, clock);
        var operation = new SocketProtocol(connection, config).SendCommandAsync("ping");
        await peer.Request.WaitAsync(Guard);
        clock.Advance(TimeSpan.FromMilliseconds(Math.Min(timeoutMs, 5000) - 1));
        Assert.False(operation.IsCompleted);
        clock.Advance(TimeSpan.FromMilliseconds(1));

        await Assert.ThrowsAsync<TimeoutException>(() => operation).WaitAsync(Guard);
        Assert.Throws<InvalidOperationException>(() => { _ = connection.Stream; });
        Assert.Equal(1, peer.RequestCount);
    }

    [Fact]
    public async Task DisposalCancelsOwnerAndWaiterWithoutAnotherWrite()
    {
        await using var peer = new LoopbackPeer((_, token) => Task.Delay(Timeout.InfiniteTimeSpan, token));
        var config = peer.Config;
        using var connection = new ConnectionManager(config);
        var first = new SocketProtocol(connection, config).SendCommandAsync("first");
        await peer.Request.WaitAsync(Guard);
        var second = new SocketProtocol(connection, config).SendCommandAsync("second");
        connection.Dispose();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first).WaitAsync(Guard);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => second).WaitAsync(Guard);
        Assert.Throws<ObjectDisposedException>(() => { _ = connection.Stream; });
        Assert.Equal(1, peer.RequestCount);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ManagementDeadlineBoundsSilentPeer(bool controlPanel)
    {
        await using var peer = new LoopbackPeer((_, token) => Task.Delay(Timeout.InfiniteTimeSpan, token));
        var operation = controlPanel
            ? new EmulatorPingProbe().IsReadyAsync(peer.Config.Port, TimeSpan.FromMilliseconds(100))
            : Task.Run(() =>
            {
                Assert.Throws<InvalidOperationException>(() =>
                    new NetworkConfigFactory(basePort: peer.Config.Port, maxAttempts: 1).Create());
                return false;
            });

        Assert.False(await operation.WaitAsync(TimeSpan.FromSeconds(2)));
        Assert.Equal(1, peer.RequestCount);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ManagementRejectsPongWithoutTerminator(bool controlPanel)
    {
        await using var peer = new LoopbackPeer((stream, token) =>
            stream.WriteAsync(Encoding.UTF8.GetBytes("pong"), token).AsTask());
        if (controlPanel)
            Assert.False(await new EmulatorPingProbe().IsReadyAsync(peer.Config.Port, Guard).WaitAsync(Guard));
        else
            await Assert.ThrowsAsync<InvalidOperationException>(() => Task.Run(() =>
                new NetworkConfigFactory(basePort: peer.Config.Port, maxAttempts: 1).Create())).WaitAsync(Guard);
        await peer.Completion.WaitAsync(Guard);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ManagementAcceptsFragmentedPong(bool controlPanel)
    {
        await using var peer = new LoopbackPeer(async (stream, token) =>
        {
            foreach (var value in Encoding.UTF8.GetBytes("pong\n"))
                await stream.WriteAsync(new byte[] { value }, token);
        });
        if (controlPanel)
            Assert.True(await new EmulatorPingProbe().IsReadyAsync(peer.Config.Port, Guard).WaitAsync(Guard));
        else
            Assert.Equal(peer.Config.Port, (await Task.Run(() =>
                new NetworkConfigFactory(basePort: peer.Config.Port, maxAttempts: 1).Create()).WaitAsync(Guard)).Port);
        await peer.Completion.WaitAsync(Guard);
    }

    [Fact]
    public async Task RejectsCoalescedExtraResponseLine()
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var server = Task.Run(async () =>
        {
            using var peer = await listener.AcceptTcpClientAsync(cancellation.Token);
            var stream = peer.GetStream();
            var buffer = new byte[1];
            while (await stream.ReadAsync(buffer, cancellation.Token) != 0)
            {
                if (buffer[0] == (byte)'\n')
                {
                    await stream.WriteAsync(Encoding.UTF8.GetBytes("pong\nsurplus\n"), cancellation.Token);
                    return;
                }
            }
        }, cancellation.Token);
        var config = new NetworkConfig { Port = port, MaxRetries = 1, TimeoutMs = 500 };
        using var connection = new ConnectionManager(config);
        var protocol = new SocketProtocol(connection, config);

        try
        {
            await Assert.ThrowsAsync<InvalidDataException>(async () =>
                await Task.Run(() => protocol.SendCommand("ping"), cancellation.Token)
                    .WaitAsync(cancellation.Token));
            await server.WaitAsync(cancellation.Token);
        }
        finally
        {
            await cancellation.CancelAsync();
            listener.Stop();
            await server.WaitAsync(TimeSpan.FromSeconds(1));
        }
    }

    private sealed class LoopbackPeer : IAsyncDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource _cancellation = new(Guard);
        private readonly TaskCompletionSource<string> _request = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly Channel<string> _requests;
        private int _requestCount;
        public NetworkConfig Config { get; }
        public Task Completion { get; }
        public Task<string> Request => _request.Task;
        public int RequestCount => Volatile.Read(ref _requestCount);
        public Task<string> ReadRequestAsync() => _requests.Reader.ReadAsync(_cancellation.Token).AsTask();

        public LoopbackPeer(Func<NetworkStream, CancellationToken, Task> handler, int connections = 1)
            : this((_, stream, token) => handler(stream, token), connections)
        {
        }

        public LoopbackPeer(Func<string, NetworkStream, CancellationToken, Task> handler, int connections = 1)
        {
            _requests = Channel.CreateBounded<string>(connections);
            _listener.Start();
            Config = new NetworkConfig { Port = ((IPEndPoint)_listener.LocalEndpoint).Port, MaxRetries = 1 };
            Completion = Task.Run(async () =>
            {
                for (var index = 0; index < connections; index++)
                {
                    using var peer = await _listener.AcceptTcpClientAsync(_cancellation.Token);
                    peer.NoDelay = true;
                    var stream = peer.GetStream();
                    using var bytes = new MemoryStream();
                    var buffer = new byte[1];
                    while (bytes.Length < 1024)
                    {
                        await stream.ReadExactlyAsync(buffer, _cancellation.Token);
                        if (buffer[0] == 10) break;
                        bytes.WriteByte(buffer[0]);
                    }
                    Interlocked.Increment(ref _requestCount);
                    var command = Encoding.UTF8.GetString(bytes.ToArray());
                    _request.TrySetResult(command);
                    if (!_requests.Writer.TryWrite(command)) throw new InvalidOperationException("Test request queue overflow.");
                    await handler(command, stream, _cancellation.Token);
                }
            });
        }

        public async ValueTask DisposeAsync()
        {
            await _cancellation.CancelAsync();
            _listener.Stop();
            try { await Completion.WaitAsync(Guard); }
            catch (OperationCanceledException) when (_cancellation.IsCancellationRequested) { }
            catch (SocketException) when (_cancellation.IsCancellationRequested) { }
            catch (IOException) when (_cancellation.IsCancellationRequested) { }
            _cancellation.Dispose();
        }
    }

    private sealed class FragmentStream(byte[][] chunks) : Stream
    {
        private readonly Queue<byte[]> _chunks = new(chunks);
        private int _offset;
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_chunks.Count == 0) return ValueTask.FromResult(0);
            var chunk = _chunks.Peek();
            var count = Math.Min(buffer.Length, chunk.Length - _offset);
            chunk.AsMemory(_offset, count).CopyTo(buffer);
            _offset += count;
            if (_offset == chunk.Length) { _chunks.Dequeue(); _offset = 0; }
            return ValueTask.FromResult(count);
        }
        public override void Flush() => throw new NotSupportedException();
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
    }

    private sealed class ManualClock : TimeProvider
    {
        private readonly object _gate = new();
        private readonly List<ManualTimer> _timers = [];
        private long _ticks;
        public TaskCompletionSource RetryScheduled { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => Interlocked.Read(ref _ticks);
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new ManualTimer(this, callback, state);
            lock (_gate) { _timers.Add(timer); timer.Change(dueTime, period); }
            if (dueTime == TimeSpan.FromSeconds(4)) RetryScheduled.TrySetResult();
            return timer;
        }
        public void Advance(TimeSpan elapsed)
        {
            ManualTimer[] ready;
            lock (_gate)
            {
                _ticks += elapsed.Ticks;
                ready = _timers.Where(timer => timer.Due <= _ticks).ToArray();
                foreach (var timer in ready) timer.Due = long.MaxValue;
            }
            foreach (var timer in ready) timer.Fire();
        }
        private sealed class ManualTimer(ManualClock clock, TimerCallback callback, object? state) : ITimer
        {
            private bool _disposed;
            public long Due { get; set; } = long.MaxValue;
            public bool Change(TimeSpan dueTime, TimeSpan period)
            {
                lock (clock._gate)
                {
                    if (_disposed) return false;
                    if (period != Timeout.InfiniteTimeSpan) throw new NotSupportedException();
                    Due = dueTime == Timeout.InfiniteTimeSpan ? long.MaxValue : clock._ticks + dueTime.Ticks;
                    return true;
                }
            }
            public void Fire() { if (!_disposed) callback(state); }
            public void Dispose() { lock (clock._gate) { _disposed = true; Due = long.MaxValue; } }
            public ValueTask DisposeAsync() { Dispose(); return ValueTask.CompletedTask; }
        }
    }
}