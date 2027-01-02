using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using PokemonRedRL.Core.Emulator;
using PokemonRedRL.Core.Helpers;
using PokemonRedRL.Core.Interfaces;
using PokemonRedRL.DAL.Models;
using PokemonRedRL.Utils.Helpers;
using Xunit;

namespace PokemonRedRL.Vision.Tests;

public sealed class ProgressEvidenceTests
{
    private const string RequestId = "0123456789abcdef0123456789abcdef";
    private const string SourceId = "abcdef0123456789abcdef0123456789";
    private const string SupportedRomSha256 = "5ca7ba01642a3b27b0cc0b5349b52792795b62d3ed977e98a09390659af96b7b";
    private const string FixtureBuildId = "mgba-s10-evidence-v1+c65e8a3d4666b0ea68a01578232452f31b185332";
    private const string ReadMapId = "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1";

    [Fact]
    public void ExperimentalActionDiagnosticRequiresMatchingOrderedIdentity()
    {
        const string wire = """{"version":3,"status":"settled_unqualified","epoch":7,"action_id":1,"release_frame":2,"settled_frame":3,"capture_status":"unsupported","capture_frame":3,"read_map_id":"pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1"}""";
        var result = ExperimentalActionDiagnostic.Parse(wire, 7, 1);
        Assert.Equal(2UL, result.ReleaseFrame);
        Assert.Equal(3UL, result.SettledFrame);
        Assert.Equal(3UL, result.CaptureFrame);

        Assert.Throws<InvalidDataException>(() => ExperimentalActionDiagnostic.Parse(wire, 8, 1));
        Assert.Throws<InvalidDataException>(() => ExperimentalActionDiagnostic.Parse(wire, 7, 2));
        Assert.Throws<InvalidDataException>(() => ExperimentalActionDiagnostic.Parse(wire.Replace("\"settled_frame\":3", "\"settled_frame\":2"), 7, 1));
        Assert.Throws<InvalidDataException>(() => ExperimentalActionDiagnostic.Parse(wire.Replace("\"epoch\":7,", ""), 7, 1));
        Assert.Throws<InvalidDataException>(() => ExperimentalActionDiagnostic.Parse(wire.Replace("\"epoch\":7,", "\"epoch\":7,\"epoch\":7,"), 7, 1));
        Assert.Throws<InvalidDataException>(() => ExperimentalActionDiagnostic.Parse(wire.Replace("settled_unqualified", "available"), 7, 1));
        Assert.Throws<InvalidDataException>(() => ExperimentalActionDiagnostic.Parse(wire.Replace("\"epoch\":7", "\"epoch\":\"7\""), 7, 1));
        Assert.Throws<InvalidDataException>(() => ExperimentalActionDiagnostic.Parse(wire.Replace("\"version\":3", "\"version\":2"), 7, 1));
        Assert.Throws<InvalidDataException>(() => ExperimentalActionDiagnostic.Parse(wire.Replace("\"capture_frame\":3", "\"capture_frame\":4"), 7, 1));
        Assert.Throws<InvalidDataException>(() => ExperimentalActionDiagnostic.Parse(wire.Replace("capture_status\":\"unsupported", "capture_status\":\"available"), 7, 1));
        Assert.Throws<InvalidDataException>(() => ExperimentalActionDiagnostic.Parse(wire.Replace(ExperimentalActionDiagnostic.ExpectedReadMapId, "unknown-read-map"), 7, 1));
        Assert.Throws<InvalidDataException>(() => ExperimentalActionDiagnostic.Parse(wire.Replace("}", ",\"extra\":0}"), 7, 1));
        Assert.Throws<InvalidDataException>(() => ExperimentalActionDiagnostic.Parse("{", 7, 1));
    }

    [Fact]
    public void SerializerAcceptsPresentZeroAndFalseValues()
    {
        var serializer = new ProgressEvidenceSerializer();

        var result = serializer.Deserialize(CreateResponse(RequestId), RequestId);

        var valid = Assert.IsType<ProgressEvidencePayload.Valid>(result);
        Assert.Equal((byte)0, valid.Sample.Facts.BadgesMask);
        Assert.Equal((byte)0, valid.Sample.Facts.HallOfFameTeamCount);
        Assert.False(valid.Sample.Facts.EventGotStarter);
        Assert.False(valid.Sample.Facts.EventGotPokedex);
        Assert.False(valid.Sample.Facts.EventBeatChampionRival);
        Assert.False(valid.Sample.Facts.PostCreditsReturn);
    }

    [Fact]
    public void SerializerRejectsUnknownDuplicateAndMalformedFields()
    {
        var serializer = new ProgressEvidenceSerializer();
        var valid = CreateResponse(RequestId);
        var missingFact = valid.Replace(",\"post_credits_return\":false", "", StringComparison.Ordinal);
        var wrongBoolean = valid.Replace("\"event_got_starter\":false", "\"event_got_starter\":0", StringComparison.Ordinal);
        var nullBoolean = valid.Replace("\"event_got_starter\":false", "\"event_got_starter\":null", StringComparison.Ordinal);
        var outOfRangeByte = valid.Replace("\"badges_mask\":0", "\"badges_mask\":256", StringComparison.Ordinal);
        var negativeByte = valid.Replace("\"badges_mask\":0", "\"badges_mask\":-1", StringComparison.Ordinal);
        var wrongCorrelation = valid.Replace(RequestId, "ffffffffffffffffffffffffffffffff", StringComparison.Ordinal);
        var unknownRoot = valid.Replace("\"version\":1", "\"version\":1,\"extra\":0", StringComparison.Ordinal);
        var unsupportedVersion = valid.Replace("\"version\":1", "\"version\":2", StringComparison.Ordinal);
        const string duplicateStatus =
            "{\"version\":1,\"request_id\":\"0123456789abcdef0123456789abcdef\",\"kind\":\"evidence\"," +
            "\"payload\":{\"schema\":\"mgba.progress-evidence.v1\",\"status\":\"valid\",\"status\":\"valid\"}}";

        foreach (var invalid in new[]
                 {
                     missingFact, wrongBoolean, nullBoolean, outOfRangeByte, negativeByte, wrongCorrelation,
                     unknownRoot, unsupportedVersion, duplicateStatus
                 })
            Assert.ThrowsAny<InvalidDataException>(() => serializer.Deserialize(invalid, RequestId));
    }

    [Fact]
    public void SerializerRejectsUnsupportedSchemaAndHostFreshnessMetadata()
    {
        var valid = CreateResponse(RequestId);
        var unsupportedSchema = valid.Replace(
            ProgressEvidenceSerializer.SchemaId, "mgba.progress-evidence.v0", StringComparison.Ordinal);
        var hostTime = valid.Replace(
            "\"facts\":{", "\"host_time_ms\":1234567890,\"facts\":{", StringComparison.Ordinal);
        var frameId = valid.Replace(
            "\"facts\":{", "\"frame_id\":9007199254740993,\"facts\":{", StringComparison.Ordinal);

        foreach (var invalid in new[] { unsupportedSchema, hostTime, frameId })
            Assert.ThrowsAny<InvalidDataException>(() =>
                new ProgressEvidenceSerializer().Deserialize(invalid, RequestId));
    }

    [Fact]
    public void SerializerRejectsEveryMissingRequiredEnvelopePayloadAndFactField()
    {
        var serializer = new ProgressEvidenceSerializer();
        var response = CreateResponse(RequestId);

        foreach (var field in new[] { "version", "request_id", "kind", "payload" })
        {
            var root = JsonNode.Parse(response)!.AsObject();
            root.Remove(field);
            Assert.ThrowsAny<InvalidDataException>(() => serializer.Deserialize(root.ToJsonString(), RequestId));
        }

        foreach (var field in new[]
                 {
                     "schema", "status", "producer_build_id", "source_id", "generation", "sequence", "rom_size",
                     "rom_sha256", "read_map_id", "facts"
                 })
        {
            var root = JsonNode.Parse(response)!.AsObject();
            root["payload"]!.AsObject().Remove(field);
            Assert.ThrowsAny<InvalidDataException>(() => serializer.Deserialize(root.ToJsonString(), RequestId));
        }

        foreach (var field in new[]
                 {
                     "badges_mask", "hof_team_count", "event_got_starter", "event_got_pokedex",
                     "event_beat_champion_rival", "post_credits_return"
                 })
        {
            var root = JsonNode.Parse(response)!.AsObject();
            root["payload"]!["facts"]!.AsObject().Remove(field);
            Assert.ThrowsAny<InvalidDataException>(() => serializer.Deserialize(root.ToJsonString(), RequestId));
        }
    }

    [Fact]
    public void SerializerRejectsNullAndMalformedDocuments()
    {
        var serializer = new ProgressEvidenceSerializer();

        Assert.Throws<ArgumentException>(() => serializer.Deserialize("", RequestId));
        Assert.Throws<InvalidDataException>(() => serializer.Deserialize("null", RequestId));
        Assert.ThrowsAny<JsonException>(() => serializer.Deserialize("{", RequestId));
    }

    [Fact]
    public void SerializerRejectsInvalidSourceAndOrderingMetadata()
    {
        var valid = CreateResponse(RequestId);
        var invalidSource = valid.Replace($"\"source_id\":\"{SourceId}\"", "\"source_id\":\"not-hex\"", StringComparison.Ordinal);
        var zeroGeneration = valid.Replace("\"generation\":1", "\"generation\":0", StringComparison.Ordinal);
        var zeroSequence = valid.Replace("\"sequence\":1", "\"sequence\":0", StringComparison.Ordinal);
        var oversizedImage = valid.Replace("\"rom_size\":1048576", "\"rom_size\":16777217", StringComparison.Ordinal);
        var uppercaseHash = valid.Replace(SupportedRomSha256, SupportedRomSha256.ToUpperInvariant(), StringComparison.Ordinal);

        foreach (var invalid in new[] { invalidSource, zeroGeneration, zeroSequence, oversizedImage, uppercaseHash })
            Assert.Throws<InvalidDataException>(() => new ProgressEvidenceSerializer().Deserialize(invalid, RequestId));
    }

    [Fact]
    public void SerializerPreservesTrueAndNonzeroEvidenceValues()
    {
        var result = new ProgressEvidenceSerializer().Deserialize(
            CreateResponse(RequestId, badgesMask: 0xA5, hofTeamCount: 3, eventGotStarter: true,
                eventGotPokedex: true, eventBeatChampionRival: true, postCreditsReturn: true),
            RequestId);

        var valid = Assert.IsType<ProgressEvidencePayload.Valid>(result);
        Assert.Equal((byte)0xA5, valid.Sample.Facts.BadgesMask);
        Assert.Equal((byte)3, valid.Sample.Facts.HallOfFameTeamCount);
        Assert.True(valid.Sample.Facts.EventGotStarter);
        Assert.True(valid.Sample.Facts.EventGotPokedex);
        Assert.True(valid.Sample.Facts.EventBeatChampionRival);
        Assert.True(valid.Sample.Facts.PostCreditsReturn);
    }

    [Fact]
    public void BadgeMaskDecoderMapsAllByteValuesToPinnedRedIdentities()
    {
        (int Bit, PokemonRedBadge Badge)[] definitions =
        [
            (0, PokemonRedBadge.Boulder),
            (1, PokemonRedBadge.Cascade),
            (2, PokemonRedBadge.Thunder),
            (3, PokemonRedBadge.Rainbow),
            (4, PokemonRedBadge.Soul),
            (5, PokemonRedBadge.Marsh),
            (6, PokemonRedBadge.Volcano),
            (7, PokemonRedBadge.Earth)
        ];

        for (var value = 0; value <= byte.MaxValue; value++)
        {
            var mask = (byte)value;
            var expected = definitions
                .Where(definition => (mask & (1 << definition.Bit)) != 0)
                .Select(definition => definition.Badge)
                .ToArray();

            Assert.Equal(expected, BadgeMaskDecoder.Decode(mask));
        }
    }

    [Theory]
    [InlineData("unavailable", "core_not_ready", "Unavailable")]
    [InlineData("unsupported", "unsupported_rom", "Unsupported")]
    public async Task ClientPreservesExplicitNonValidOutcomes(string status, string reason, string expected)
    {
        var results = await RunClientAsync(1, (_, requestId) => CreateStatusResponse(requestId, status, reason));

        Assert.Equal(expected, results[0].Outcome.ToString());
        Assert.Null(results[0].Sample);
        Assert.Equal(reason, results[0].Reason);
    }

    [Fact]
    public async Task EnvironmentConsumerPreservesValidZeroEvidence()
    {
        var expected = new ProgressEvidenceResult(
            ProgressEvidenceOutcome.Available,
            new ProgressEvidenceSample(
                FixtureBuildId, SourceId, 1, 1, 1_048_576, SupportedRomSha256, ReadMapId,
                new ProgressEvidenceFacts(0, 0, false, false, false, false)),
            Continuity: ProgressEvidenceContinuity.Initial);
        var consumer = new EnvironmentProgressEvidenceConsumer(
            new StubProgressEvidenceClient(_ => Task.FromResult(expected)));

        var actual = await consumer.ReadAsync();

        Assert.Same(expected, actual);
        Assert.Equal((byte)0, actual.Sample!.Facts.BadgesMask);
        Assert.Equal((byte)0, actual.Sample.Facts.HallOfFameTeamCount);
        Assert.False(actual.Sample.Facts.EventGotStarter);
        Assert.False(actual.Sample.Facts.PostCreditsReturn);
    }

    [Theory]
    [InlineData(ProgressEvidenceOutcome.Unavailable, "image_unavailable")]
    [InlineData(ProgressEvidenceOutcome.Unsupported, "unsupported_build")]
    [InlineData(ProgressEvidenceOutcome.Duplicate, "duplicate_sequence")]
    [InlineData(ProgressEvidenceOutcome.Stale, "stale_sequence")]
    public async Task EnvironmentConsumerDoesNotPromoteNonAvailableOutcomes(
        ProgressEvidenceOutcome outcome, string reason)
    {
        var expected = new ProgressEvidenceResult(outcome, Reason: reason);
        var consumer = new EnvironmentProgressEvidenceConsumer(
            new StubProgressEvidenceClient(_ => Task.FromResult(expected)));

        var actual = await consumer.ReadAsync();

        Assert.Same(expected, actual);
        Assert.Equal(outcome, actual.Outcome);
        Assert.Null(actual.Sample);
        Assert.Equal(reason, actual.Reason);
    }

    [Fact]
    public async Task EnvironmentConsumerDoesNotConvertInvalidEvidenceIntoAResult()
    {
        var failure = new InvalidDataException("Malformed evidence fixture.");
        var consumer = new EnvironmentProgressEvidenceConsumer(
            new StubProgressEvidenceClient(_ => Task.FromException<ProgressEvidenceResult>(failure)));

        var actual = await Assert.ThrowsAsync<InvalidDataException>(() => consumer.ReadAsync());

        Assert.Same(failure, actual);
    }

    [Fact]
    public async Task EnvironmentConsumerComposesWithOnlyTheEvidenceClient()
    {
        var expected = new ProgressEvidenceResult(ProgressEvidenceOutcome.Unsupported, Reason: "unsupported_build");
        var services = new ServiceCollection();
        services.AddSingleton<IProgressEvidenceClient>(
            new StubProgressEvidenceClient(_ => Task.FromResult(expected)));
        services.AddScoped<EnvironmentProgressEvidenceConsumer>();

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        using var scope = provider.CreateScope();

        var consumer = scope.ServiceProvider.GetRequiredService<EnvironmentProgressEvidenceConsumer>();

        Assert.Same(expected, await consumer.ReadAsync());
    }

    [Fact]
    public async Task EnvironmentConsumerReadsTheManagedClientOverLoopback()
    {
        var results = await RunClientAsync(
            1,
            (_, requestId) => CreateResponse(requestId),
            throughEnvironmentConsumer: true);

        var result = Assert.Single(results);
        Assert.Equal(ProgressEvidenceOutcome.Available, result.Outcome);
        var sample = Assert.IsType<ProgressEvidenceSample>(result.Sample);
        Assert.Equal((byte)0, sample.Facts.BadgesMask);
        Assert.False(sample.Facts.EventGotStarter);
    }

    [Fact]
    public async Task ClientRejectsUnverifiedPrototypeBuild()
    {
        var results = await RunClientAsync(1, (_, requestId) => CreateResponse(requestId), authorizeFixture: false);

        Assert.Equal(ProgressEvidenceOutcome.Unsupported, results[0].Outcome);
        Assert.Equal("unsupported_build", results[0].Reason);
        Assert.Null(results[0].Sample);
    }

    [Fact]
    public async Task ClientValidatesCatalogAndTracksSourceContinuity()
    {
        var sequences = new ulong[] { 1, 2, 4, 5 };
        var generations = new ulong[] { 1, 1, 1, 2 };
        var results = await RunClientAsync(sequences.Length,
            (index, requestId) => CreateResponse(requestId, sequence: sequences[index], generation: generations[index]));

        Assert.Equal(ProgressEvidenceOutcome.Available, results[0].Outcome);
        Assert.Equal(ProgressEvidenceContinuity.Initial, results[0].Continuity);
        Assert.Equal(ProgressEvidenceContinuity.Continuous, results[1].Continuity);
        Assert.Equal(ProgressEvidenceContinuity.SequenceGap, results[2].Continuity);
        Assert.Equal(ProgressEvidenceContinuity.GenerationChanged, results[3].Continuity);
        Assert.All(results, result => Assert.NotNull(result.Sample));
    }

    [Fact]
    public async Task ClientRejectsDuplicateAndUnsupportedImage()
    {
        var duplicateResults = await RunClientAsync(2, (_, requestId) => CreateResponse(requestId, sequence: 1));
        Assert.Equal(ProgressEvidenceOutcome.Available, duplicateResults[0].Outcome);
        Assert.Equal(ProgressEvidenceOutcome.Duplicate, duplicateResults[1].Outcome);
        Assert.Null(duplicateResults[1].Sample);

        var unsupportedResults = await RunClientAsync(1,
            (_, requestId) => CreateResponse(requestId, romSha256: new string('0', 64)));
        Assert.Equal(ProgressEvidenceOutcome.Unsupported, unsupportedResults[0].Outcome);
        Assert.Equal("unsupported_rom", unsupportedResults[0].Reason);
        Assert.Null(unsupportedResults[0].Sample);

        var wrongSizeResults = await RunClientAsync(1,
            (_, requestId) => CreateResponse(requestId, romSize: 1_048_575));
        Assert.Equal(ProgressEvidenceOutcome.Unsupported, wrongSizeResults[0].Outcome);
        Assert.Equal("unsupported_rom", wrongSizeResults[0].Reason);
        Assert.Null(wrongSizeResults[0].Sample);
    }

    [Fact]
    public async Task ClientRejectsUnsupportedBuildAndReadMap()
    {
        var buildResults = await RunClientAsync(1,
            (_, requestId) => CreateResponse(requestId, producerBuildId: "unverified-build"));
        Assert.Equal(ProgressEvidenceOutcome.Unsupported, buildResults[0].Outcome);
        Assert.Equal("unsupported_build", buildResults[0].Reason);
        Assert.Null(buildResults[0].Sample);

        var readMapResults = await RunClientAsync(1,
            (_, requestId) => CreateResponse(requestId, readMapId: "unverified-read-map"));
        Assert.Equal(ProgressEvidenceOutcome.Unsupported, readMapResults[0].Outcome);
        Assert.Equal("unsupported_read_map", readMapResults[0].Reason);
        Assert.Null(readMapResults[0].Sample);
    }

    [Fact]
    public async Task ClientRejectsStaleOrderingAndReportsSourceChanges()
    {
        var staleSequence = await RunClientAsync(2, (index, requestId) =>
            CreateResponse(requestId, sequence: index == 0 ? 2UL : 1UL));
        Assert.Equal(ProgressEvidenceOutcome.Available, staleSequence[0].Outcome);
        Assert.Equal(ProgressEvidenceOutcome.Stale, staleSequence[1].Outcome);
        Assert.Null(staleSequence[1].Sample);

        var staleGeneration = await RunClientAsync(2, (index, requestId) =>
            CreateResponse(requestId, sequence: (ulong)index + 1, generation: index == 0 ? 2UL : 1UL));
        Assert.Equal(ProgressEvidenceOutcome.Stale, staleGeneration[1].Outcome);
        Assert.Null(staleGeneration[1].Sample);

        var sourceChanged = await RunClientAsync(2, (index, requestId) =>
            CreateResponse(requestId, sequence: 1, sourceId: index == 0 ? SourceId : RequestId));
        Assert.Equal(ProgressEvidenceOutcome.Available, sourceChanged[1].Outcome);
        Assert.Equal(ProgressEvidenceContinuity.SourceChanged, sourceChanged[1].Continuity);
        Assert.Equal(RequestId, sourceChanged[1].Sample?.SourceId);
    }

    [Fact]
    public async Task ClientPreservesSourceContinuityAcrossSocketReconnect()
    {
        using var guard = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var server = Task.Run(async () =>
        {
            using (var peer = await listener.AcceptTcpClientAsync(guard.Token))
            {
                var stream = peer.GetStream();
                var firstId = GetRequestId(await ReadLineAsync(stream, guard.Token));
                await stream.WriteAsync(Encoding.UTF8.GetBytes(CreateResponse(firstId, sequence: 1) + "\n"),
                    guard.Token);
                _ = await ReadLineAsync(stream, guard.Token);
            }

            using var reconnectedPeer = await listener.AcceptTcpClientAsync(guard.Token);
            var reconnectedId = GetRequestId(await ReadLineAsync(reconnectedPeer.GetStream(), guard.Token));
            await reconnectedPeer.GetStream().WriteAsync(
                Encoding.UTF8.GetBytes(CreateResponse(reconnectedId, sequence: 3) + "\n"), guard.Token);
        }, guard.Token);

        var config = new NetworkConfig
        {
            Host = "127.0.0.1",
            Port = ((IPEndPoint)listener.LocalEndpoint).Port,
            MaxRetries = 1,
            TimeoutMs = 5000
        };
        using var connection = new ConnectionManager(config);
        var client = new MGBAProgressEvidenceClient(new SocketProtocol(connection, config),
            new ProgressEvidenceSerializer(), FixtureBuildId);

        var first = await client.ReadProgressEvidenceAsync(guard.Token);
        Assert.Equal(ProgressEvidenceOutcome.Available, first.Outcome);

        await Assert.ThrowsAsync<EndOfStreamException>(
            () => client.ReadProgressEvidenceAsync(guard.Token));

        var afterReconnect = await client.ReadProgressEvidenceAsync(guard.Token);
        await server.WaitAsync(guard.Token);

        Assert.Equal(ProgressEvidenceOutcome.Available, afterReconnect.Outcome);
        Assert.Equal(ProgressEvidenceContinuity.SequenceGap, afterReconnect.Continuity);
        Assert.Equal((ulong)3, afterReconnect.Sample?.Sequence);
    }

    [Fact]
    public async Task RuntimeAttestorRejectsARealLoopbackPeerWithAnUnpinnedExecutable()
    {
        using var transport = await OpenLoopbackConnectionAsync();
        var config = new NetworkConfig
        {
            Host = "127.0.0.1",
            Port = ((IPEndPoint)transport.Listener.LocalEndpoint).Port
        };
        var attestor = new ProgressEvidenceRuntimeAttestor(config);

        Assert.Equal("unsupported_build", attestor.Validate(transport.Client, requireAcceptedConnection: false));
    }

    [Fact]
    public async Task RuntimeAttestorVerifiesTheRealListenerAndAcceptedSocketOwner()
    {
        using var transport = await OpenLoopbackConnectionAsync();
        var currentProcessIdentity = ProgressEvidenceRuntimeAttestor.ReadProcessIdentity(Environment.ProcessId);
        Assert.NotNull(currentProcessIdentity);
        var config = new NetworkConfig
        {
            Host = "127.0.0.1",
            Port = ((IPEndPoint)transport.Listener.LocalEndpoint).Port
        };
        var attestor = new ProgressEvidenceRuntimeAttestor(
            config,
            ProgressEvidenceRuntimeAttestor.ResolveOwningProcessId,
            ProgressEvidenceRuntimeAttestor.ReadProcessIdentity,
            currentProcessIdentity.Value.ExecutableSha256,
            OperatingSystem.IsWindows);

        Assert.Null(attestor.Validate(transport.Client, requireAcceptedConnection: false));
        Assert.Null(attestor.Validate(transport.Client, requireAcceptedConnection: true));
    }

    [Fact]
    public async Task RuntimeAttestorVerifiesMappedIpv4ListenerAndAcceptedSocketOwner()
    {
        if (!OperatingSystem.IsWindows())
            return;

        using var transport = await OpenLoopbackConnectionAsync(mappedIpv4: true);
        var local = Assert.IsType<IPEndPoint>(transport.Client.Client.LocalEndPoint);
        var remote = Assert.IsType<IPEndPoint>(transport.Client.Client.RemoteEndPoint);
        Assert.True(local.Address.IsIPv4MappedToIPv6);
        Assert.True(remote.Address.IsIPv4MappedToIPv6);

        var currentProcessIdentity = ProgressEvidenceRuntimeAttestor.ReadProcessIdentity(Environment.ProcessId);
        Assert.NotNull(currentProcessIdentity);
        var config = new NetworkConfig
        {
            Host = "127.0.0.1",
            Port = ((IPEndPoint)transport.Listener.LocalEndpoint).Port
        };
        var attestor = new ProgressEvidenceRuntimeAttestor(
            config,
            ProgressEvidenceRuntimeAttestor.ResolveOwningProcessId,
            ProgressEvidenceRuntimeAttestor.ReadProcessIdentity,
            currentProcessIdentity.Value.ExecutableSha256,
            OperatingSystem.IsWindows);

        Assert.Null(attestor.Validate(transport.Client, requireAcceptedConnection: false));
        Assert.Null(attestor.Validate(transport.Client, requireAcceptedConnection: true));
    }

    [Fact]
    public void RuntimeAttestorNormalizesOnlyIpv4AndMappedIpv4Addresses()
    {
        Assert.True(ProgressEvidenceRuntimeAttestor.TryNormalizeIPv4Address(IPAddress.Loopback, out var ipv4));
        Assert.Equal(IPAddress.Loopback, ipv4);

        Assert.True(ProgressEvidenceRuntimeAttestor.TryNormalizeIPv4Address(
            IPAddress.Loopback.MapToIPv6(), out var mappedIpv4));
        Assert.Equal(IPAddress.Loopback, mappedIpv4);

        Assert.False(ProgressEvidenceRuntimeAttestor.TryNormalizeIPv4Address(IPAddress.IPv6Loopback, out _));
        Assert.False(ProgressEvidenceRuntimeAttestor.TryNormalizeIPv4Address(
            IPAddress.Parse("2001:db8::1"), out _));
    }

    [Fact]
    public void RuntimeAttestorMatchesEquivalentOwnerTuplesAndRejectsMismatches()
    {
        const int ownerPid = 123;
        const int clientPort = 54321;
        const int serverPort = 23458;
        var nativeLocal = new IPEndPoint(IPAddress.Loopback, clientPort);
        var nativeRemote = new IPEndPoint(IPAddress.Loopback, serverPort);
        var mappedLocal = new IPEndPoint(IPAddress.Loopback.MapToIPv6(), clientPort);
        var mappedRemote = new IPEndPoint(IPAddress.Loopback.MapToIPv6(), serverPort);
        var acceptedRow = new ProgressEvidenceRuntimeAttestor.TcpOwnerRow(
            ProgressEvidenceRuntimeAttestor.TcpStateEstablished,
            IPAddress.Loopback,
            serverPort,
            IPAddress.Loopback,
            clientPort,
            ownerPid);

        Assert.Equal(ownerPid, ProgressEvidenceRuntimeAttestor.ResolveOwnerFromRows(
            [acceptedRow], nativeLocal, nativeRemote, requireAcceptedConnection: true));
        Assert.Equal(ownerPid, ProgressEvidenceRuntimeAttestor.ResolveOwnerFromRows(
            [acceptedRow], mappedLocal, mappedRemote, requireAcceptedConnection: true));

        Assert.Null(ProgressEvidenceRuntimeAttestor.ResolveOwnerFromRows(
            [acceptedRow with { LocalPort = serverPort + 1 }], mappedLocal, mappedRemote,
            requireAcceptedConnection: true));
        Assert.Null(ProgressEvidenceRuntimeAttestor.ResolveOwnerFromRows(
            [acceptedRow with { RemotePort = clientPort + 1 }], mappedLocal, mappedRemote,
            requireAcceptedConnection: true));
        Assert.Null(ProgressEvidenceRuntimeAttestor.ResolveOwnerFromRows(
            [acceptedRow with { LocalAddress = IPAddress.Parse("127.0.0.2") }], mappedLocal, mappedRemote,
            requireAcceptedConnection: true));
        Assert.Null(ProgressEvidenceRuntimeAttestor.ResolveOwnerFromRows(
            [acceptedRow with { RemoteAddress = IPAddress.Parse("127.0.0.2") }], mappedLocal, mappedRemote,
            requireAcceptedConnection: true));
        Assert.Null(ProgressEvidenceRuntimeAttestor.ResolveOwnerFromRows(
            [acceptedRow, acceptedRow with { ProcessId = ownerPid + 1 }], mappedLocal, mappedRemote,
            requireAcceptedConnection: true));
        Assert.Null(ProgressEvidenceRuntimeAttestor.ResolveOwnerFromRows(
            [acceptedRow],
            new IPEndPoint(IPAddress.IPv6Loopback, clientPort),
            new IPEndPoint(IPAddress.IPv6Loopback, serverPort),
            requireAcceptedConnection: true));

        var listenerRow = new ProgressEvidenceRuntimeAttestor.TcpOwnerRow(
            ProgressEvidenceRuntimeAttestor.TcpStateListen,
            IPAddress.Any,
            serverPort,
            IPAddress.Any,
            0,
            ownerPid);
        Assert.Equal(ownerPid, ProgressEvidenceRuntimeAttestor.ResolveOwnerFromRows(
            [listenerRow], mappedLocal, mappedRemote, requireAcceptedConnection: false));
        Assert.Null(ProgressEvidenceRuntimeAttestor.ResolveOwnerFromRows(
            [listenerRow with { LocalPort = serverPort + 1 }], mappedLocal, mappedRemote,
            requireAcceptedConnection: false));
    }

    [Fact]
    public async Task RuntimeAttestorRejectsConfiguredPortMismatch()
    {
        using var transport = await OpenLoopbackConnectionAsync();
        var listenerPort = ((IPEndPoint)transport.Listener.LocalEndpoint).Port;
        var config = new NetworkConfig { Host = "127.0.0.1", Port = listenerPort == 65535 ? 1 : listenerPort + 1 };
        var attestor = new ProgressEvidenceRuntimeAttestor(
            config,
            (_, _) => 123,
            pid => new RuntimeProcessIdentity(pid, 456, Path.GetFullPath("mgba-sdl.exe"), "aabb"),
            "aabb",
            static () => true);
        Assert.Equal("lifecycle_unverified", attestor.Validate(transport.Client, requireAcceptedConnection: false));
    }

    [Fact]
    public async Task RuntimeAttestorRejectsOwnerIdentityWithWrongPid()
    {
        using var transport = await OpenLoopbackConnectionAsync();
        var config = new NetworkConfig
        {
            Host = "127.0.0.1",
            Port = ((IPEndPoint)transport.Listener.LocalEndpoint).Port
        };
        var attestor = new ProgressEvidenceRuntimeAttestor(
            config,
            (_, _) => 123,
            _ => new RuntimeProcessIdentity(124, 456, Path.GetFullPath("mgba-sdl.exe"), "aabb"),
            "aabb",
            static () => true);

        Assert.Equal("lifecycle_unverified", attestor.Validate(transport.Client, requireAcceptedConnection: false));
    }

    [Fact]
    public async Task RuntimeAttestorBindsOwnerPidAndProcessLifetimeAcrossConnectionPhases()
    {
        using var transport = await OpenLoopbackConnectionAsync();
        const string pinnedHash = "aabb";
        const int ownerPid = 123;
        var identity = new RuntimeProcessIdentity(
            ownerPid, 456, Path.GetFullPath("mgba-sdl.exe"), pinnedHash);
        var config = new NetworkConfig
        {
            Host = "127.0.0.1",
            Port = ((IPEndPoint)transport.Listener.LocalEndpoint).Port
        };
        var attestor = new ProgressEvidenceRuntimeAttestor(
            config,
            (_, _) => ownerPid,
            pid => pid == ownerPid ? identity : null,
            pinnedHash,
            static () => true);
        var sessionId = attestor.SessionId;

        Assert.Null(attestor.Validate(transport.Client, requireAcceptedConnection: false));
        Assert.Null(attestor.Validate(transport.Client, requireAcceptedConnection: true));
        Assert.Equal(sessionId, attestor.SessionId);
    }

    [Fact]
    public async Task RuntimeAttestorRejectsReconnectionEvenToSameProcess()
    {
        using var transport = await OpenLoopbackConnectionAsync();
        var config = new NetworkConfig
        {
            Host = "127.0.0.1",
            Port = ((IPEndPoint)transport.Listener.LocalEndpoint).Port
        };
        ProgressEvidenceRuntimeAttestor NewAttestor() => new(
            config,
            (_, _) => 123,
            pid => new RuntimeProcessIdentity(pid, 456, Path.GetFullPath("mgba-sdl.exe"), "aabb"),
            "aabb",
            static () => true);
        var attestor = NewAttestor();
        Assert.Null(attestor.Validate(transport.Client, requireAcceptedConnection: false));
        Assert.Null(attestor.Validate(transport.Client, requireAcceptedConnection: true));

        using var reconnected = new TcpClient();
        using var guard = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await reconnected.ConnectAsync(IPAddress.Loopback, config.Port, guard.Token);
        using var peer = await transport.Listener.AcceptTcpClientAsync(guard.Token);

        Assert.Equal("lifecycle_unverified", attestor.Validate(reconnected, requireAcceptedConnection: false));
        Assert.Equal("lifecycle_unverified", attestor.Validate(transport.Client, requireAcceptedConnection: true));

        var freshAttestor = NewAttestor();
        Assert.NotEqual(attestor.SessionId, freshAttestor.SessionId);
        Assert.Null(freshAttestor.Validate(reconnected, requireAcceptedConnection: false));
        Assert.Null(freshAttestor.Validate(reconnected, requireAcceptedConnection: true));
    }

    [Fact]
    public async Task RuntimeAttestorRejectsSocketReplacementOnSameClient()
    {
        using var transport = await OpenLoopbackConnectionAsync();
        var config = new NetworkConfig
        {
            Host = "127.0.0.1",
            Port = ((IPEndPoint)transport.Listener.LocalEndpoint).Port
        };
        var attestor = new ProgressEvidenceRuntimeAttestor(
            config,
            (_, _) => 123,
            pid => new RuntimeProcessIdentity(pid, 456, Path.GetFullPath("mgba-sdl.exe"), "aabb"),
            "aabb",
            static () => true);
        Assert.Null(attestor.Validate(transport.Client, requireAcceptedConnection: false));

        using var originalSocket = transport.Client.Client;
        using var replacement = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        using var guard = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await replacement.ConnectAsync(IPAddress.Loopback, config.Port, guard.Token);
        using var peer = await transport.Listener.AcceptTcpClientAsync(guard.Token);
        transport.Client.Client = replacement;

        Assert.Equal("lifecycle_unverified", attestor.Validate(transport.Client, requireAcceptedConnection: false));
        transport.Client.Client = originalSocket;
        Assert.Equal("lifecycle_unverified", attestor.Validate(transport.Client, requireAcceptedConnection: true));
    }

    [Fact]
    public async Task ConnectionManagerDoesNotExposeTheMutableTransportSocket()
    {
        using var owner = await OpenLoopbackConnectionAsync();
        using var manager = new ConnectionManager(new NetworkConfig
        {
            Host = "127.0.0.1",
            Port = ((IPEndPoint)owner.Listener.LocalEndpoint).Port,
            MaxRetries = 1,
            TimeoutMs = 5000
        });
        manager.EnsureConnected();
        using var peer = await owner.Listener.AcceptTcpClientAsync();
        var publicStream = manager.Stream;

        Assert.IsNotType<NetworkStream>(publicStream);
        Assert.DoesNotContain(publicStream.GetType().GetProperties(), property => property.Name == "Socket");

        var expected = new byte[] { 1, 2, 3 };
        await publicStream.WriteAsync(expected);
        var received = new byte[expected.Length];
        await peer.GetStream().ReadExactlyAsync(received);
        Assert.Equal(expected, received);
    }

    [Fact]
    public async Task RuntimeAttestorRejectsChangedOwnerPidAndProcessRestart()
    {
        using var transport = await OpenLoopbackConnectionAsync();
        const string pinnedHash = "aabb";
        var config = new NetworkConfig
        {
            Host = "127.0.0.1",
            Port = ((IPEndPoint)transport.Listener.LocalEndpoint).Port
        };
        var wrongOwner = new ProgressEvidenceRuntimeAttestor(
            config,
            (_, accepted) => accepted ? 124 : 123,
            pid => new RuntimeProcessIdentity(pid, 456, Path.GetFullPath("mgba-sdl.exe"), pinnedHash),
            pinnedHash,
            static () => true);
        Assert.Null(wrongOwner.Validate(transport.Client, requireAcceptedConnection: false));
        Assert.Equal("lifecycle_unverified",
            wrongOwner.Validate(transport.Client, requireAcceptedConnection: true));

        var identityReads = 0;
        var restartedProcess = new ProgressEvidenceRuntimeAttestor(
            config,
            (_, _) => 123,
            pid => new RuntimeProcessIdentity(
                pid, ++identityReads == 1 ? 456 : 789, Path.GetFullPath("mgba-sdl.exe"), pinnedHash),
            pinnedHash,
            static () => true);
        Assert.Null(restartedProcess.Validate(transport.Client, requireAcceptedConnection: false));
        Assert.Equal("lifecycle_unverified",
            restartedProcess.Validate(transport.Client, requireAcceptedConnection: true));
    }

    [Fact]
    public async Task ClientRejectsEvidenceWhenRuntimeSessionChangesDuringExchange()
    {
        using var guard = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var server = Task.Run(async () =>
        {
            using var peer = await listener.AcceptTcpClientAsync(guard.Token);
            var stream = peer.GetStream();
            var requestId = GetRequestId(await ReadLineAsync(stream, guard.Token));
            await stream.WriteAsync(Encoding.UTF8.GetBytes(CreateResponse(requestId) + "\n"), guard.Token);
        }, guard.Token);

        var config = new NetworkConfig
        {
            Host = "127.0.0.1",
            Port = ((IPEndPoint)listener.LocalEndpoint).Port,
            MaxRetries = 1,
            TimeoutMs = 5000
        };
        using var connection = new ConnectionManager(config);
        var session = new MutableRuntimeSession();
        var client = new MGBAProgressEvidenceClient(
            new SocketProtocol(connection, config),
            new ProgressEvidenceSerializer(),
            FixtureBuildId,
            session);

        var result = await client.ReadProgressEvidenceAsync(guard.Token);
        await server.WaitAsync(guard.Token);

        Assert.Equal(ProgressEvidenceOutcome.Unsupported, result.Outcome);
        Assert.Equal("lifecycle_unverified", result.Reason);
    }

    private static async Task<LoopbackConnection> OpenLoopbackConnectionAsync(bool mappedIpv4 = false)
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var client = new TcpClient(mappedIpv4 ? AddressFamily.InterNetworkV6 : AddressFamily.InterNetwork);
        if (mappedIpv4)
            client.Client.DualMode = true;
        TcpClient? peer = null;
        var transferred = false;
        try
        {
            var endpoint = (IPEndPoint)listener.LocalEndpoint;
            var connectEndpoint = mappedIpv4
                ? new IPEndPoint(endpoint.Address.MapToIPv6(), endpoint.Port)
                : endpoint;
            var connect = client.ConnectAsync(connectEndpoint);
            peer = await listener.AcceptTcpClientAsync();
            await connect;
            var result = new LoopbackConnection(listener, client, peer);
            transferred = true;
            return result;
        }
        finally
        {
            if (!transferred)
            {
                client.Dispose();
                peer?.Dispose();
                listener.Stop();
            }
        }
    }

    private static string GetRequestId(string request)
    {
        using var document = JsonDocument.Parse(request);
        return document.RootElement.GetProperty("request_id").GetString()!;
    }

    private static string CreateResponse(
        string requestId,
        ulong sequence = 1,
        ulong generation = 1,
        string sourceId = SourceId,
        string romSha256 = SupportedRomSha256,
        int romSize = 1_048_576,
        string producerBuildId = FixtureBuildId,
        string readMapId = ReadMapId,
        byte badgesMask = 0,
        byte hofTeamCount = 0,
        bool eventGotStarter = false,
        bool eventGotPokedex = false,
        bool eventBeatChampionRival = false,
        bool postCreditsReturn = false)
    {
        return JsonSerializer.Serialize(new
        {
            version = 1,
            request_id = requestId,
            kind = "evidence",
            payload = new
            {
                schema = ProgressEvidenceSerializer.SchemaId,
                status = "valid",
                producer_build_id = producerBuildId,
                source_id = sourceId,
                generation,
                sequence,
                rom_size = romSize,
                rom_sha256 = romSha256,
                read_map_id = readMapId,
                facts = new
                {
                    badges_mask = badgesMask,
                    hof_team_count = hofTeamCount,
                    event_got_starter = eventGotStarter,
                    event_got_pokedex = eventGotPokedex,
                    event_beat_champion_rival = eventBeatChampionRival,
                    post_credits_return = postCreditsReturn
                }
            }
        });
    }

    private static string CreateStatusResponse(string requestId, string status, string reason) =>
        JsonSerializer.Serialize(new
        {
            version = 1,
            request_id = requestId,
            kind = "evidence",
            payload = new { schema = ProgressEvidenceSerializer.SchemaId, status, reason }
        });

    private static async Task<ProgressEvidenceResult[]> RunClientAsync(
        int requestCount,
        Func<int, string, string> createResponse,
        bool authorizeFixture = true,
        bool throughEnvironmentConsumer = false)
    {
        using var guard = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var server = Task.Run(async () =>
        {
            using var peer = await listener.AcceptTcpClientAsync(guard.Token);
            var stream = peer.GetStream();
            for (var index = 0; index < requestCount; index++)
            {
                var requestLine = await ReadLineAsync(stream, guard.Token);
                using var request = JsonDocument.Parse(requestLine);
                var root = request.RootElement;
                Assert.Equal(1, root.GetProperty("version").GetInt32());
                Assert.Equal("evidence", root.GetProperty("kind").GetString());
                Assert.Equal(ProgressEvidenceSerializer.SchemaId,
                    root.GetProperty("payload").GetProperty("schema").GetString());
                Assert.Equal(ReadMapId,
                    root.GetProperty("payload").GetProperty("read_map_id").GetString());
                var requestId = root.GetProperty("request_id").GetString()!;
                var response = Encoding.UTF8.GetBytes(createResponse(index, requestId) + "\n");
                await stream.WriteAsync(response, guard.Token);
            }
        }, guard.Token);

        var config = new NetworkConfig
        {
            Host = "127.0.0.1",
            Port = ((IPEndPoint)listener.LocalEndpoint).Port,
            MaxRetries = 1,
            TimeoutMs = 5000
        };
        using var connection = new ConnectionManager(config);
        var protocol = new SocketProtocol(connection, config);
        var serializer = new ProgressEvidenceSerializer();
        var client = authorizeFixture
            ? new MGBAProgressEvidenceClient(protocol, serializer, FixtureBuildId)
            : new MGBAProgressEvidenceClient(protocol, serializer);
        var consumer = throughEnvironmentConsumer ? new EnvironmentProgressEvidenceConsumer(client) : null;
        var results = new ProgressEvidenceResult[requestCount];
        for (var index = 0; index < requestCount; index++)
            results[index] = consumer is null
                ? await client.ReadProgressEvidenceAsync(guard.Token)
                : await consumer.ReadAsync(guard.Token);
        await server.WaitAsync(guard.Token);
        return results;
    }

    private static async Task<string> ReadLineAsync(NetworkStream stream, CancellationToken cancellationToken)
    {
        var bytes = new byte[SocketProtocol.MaximumCommandBytes];
        var length = 0;
        while (length < bytes.Length)
        {
            var count = await stream.ReadAsync(bytes.AsMemory(length, 1), cancellationToken);
            if (count == 0)
                throw new EndOfStreamException("The client closed before sending a complete request.");
            if (bytes[length++] == (byte)'\n')
                return Encoding.UTF8.GetString(bytes, 0, length - 1);
        }
        throw new InvalidDataException("The client request exceeded its line limit.");
    }

    private sealed class StubProgressEvidenceClient(
        Func<CancellationToken, Task<ProgressEvidenceResult>> read) : IProgressEvidenceClient
    {
        public Task<ProgressEvidenceResult> ReadProgressEvidenceAsync(CancellationToken cancellationToken = default) =>
            read(cancellationToken);
    }

    private sealed class LoopbackConnection(
        TcpListener listener,
        TcpClient client,
        TcpClient peer) : IDisposable
    {
        public TcpListener Listener { get; } = listener;
        public TcpClient Client { get; } = client;

        public void Dispose()
        {
            Client.Dispose();
            peer.Dispose();
            Listener.Stop();
        }
    }

    private sealed class MutableRuntimeSession : IProgressEvidenceRuntimeSession
    {
        public Guid SessionId { get; private set; } = Guid.NewGuid();

        public string? Validate(TcpClient client, bool requireAcceptedConnection)
        {
            if (requireAcceptedConnection)
                SessionId = Guid.NewGuid();
            return null;
        }
    }

}
