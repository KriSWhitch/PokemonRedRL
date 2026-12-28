using System.Net.Sockets;
using System.Text.Json;
using PokemonRedRL.Core.Helpers;
using PokemonRedRL.Core.Interfaces;
using PokemonRedRL.DAL.Models;
using PokemonRedRL.Utils.Enums;
using PokemonRedRL.Utils.Helpers;

namespace PokemonRedRL.Core.Emulator;

public class MGBAEmulatorClient : IEmulatorClient, IButtonCommandClient
{
    private readonly SocketProtocol _protocol;
    private readonly GameStateSerializer _serializer;
    public int CurrentPort { get; }

    public MGBAEmulatorClient(
        NetworkConfig config,
        SocketProtocol protocol,
        GameStateSerializer serializer)
    {
        _protocol = protocol;
        _serializer = serializer;

        CurrentPort = config.Port;
    }

    public GameStateResponse GetGameState()
    {
        string response = _protocol.SendCommand("get_state");
        return _serializer.Deserialize(response);
    }

    public void SendButtonCommand(Buttons button)
    {
        _protocol.SendCommand(button.ToString());
    }

    public async Task<ButtonCommandResult> SendButtonCommandAsync(Buttons button, CancellationToken cancellationToken = default)
    {
        string? requestId = null;
        var submissionStarted = false;
        try
        {
            return await _protocol.ExchangeAsync(() =>
            {
                if (!Enum.IsDefined(button)) throw new ArgumentException("Unsupported button.", nameof(button));
                requestId = Guid.NewGuid().ToString("N");
                return JsonSerializer.Serialize(new
                {
                    version = 1, request_id = requestId, kind = "action", payload = new { button = button.ToString() }
                });
            }, response => ParseActionResponse(response, requestId!), () => submissionStarted = true,
                cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or SocketException or TimeoutException
            or OperationCanceledException or InvalidOperationException or ArgumentException or JsonException)
        {
            var error = exception switch
            {
                OperationCanceledException => "cancelled",
                TimeoutException => "deadline",
                InvalidDataException or JsonException => "invalid_response",
                ArgumentException => "invalid_request",
                _ => "transport_failure"
            };
            return new ButtonCommandResult(submissionStarted ? ButtonCommandOutcome.Unknown : ButtonCommandOutcome.NotSent,
                requestId, error);
        }
    }

    private static ButtonCommandResult ParseActionResponse(string response, string requestId)
    {
        using var document = JsonDocument.Parse(response, new JsonDocumentOptions { MaxDepth = 8 });
        var root = document.RootElement;
        RequireFields(root, "version", "request_id", "kind", "payload");
        if (root.GetProperty("version").ValueKind != JsonValueKind.Number
            || !root.GetProperty("version").TryGetInt32(out var version) || version != 1
            || root.GetProperty("request_id").ValueKind != JsonValueKind.String
            || root.GetProperty("request_id").GetString() != requestId
            || root.GetProperty("kind").ValueKind != JsonValueKind.String
            || root.GetProperty("kind").GetString() != "action")
            throw new InvalidDataException("The action response is not correlated v1.");

        var payload = root.GetProperty("payload");
        if (payload.ValueKind != JsonValueKind.Object || !payload.TryGetProperty("outcome", out var outcome)
            || outcome.ValueKind != JsonValueKind.String)
            throw new InvalidDataException("The action response has no outcome.");
        if (outcome.GetString() == "accepted")
        {
            RequireFields(payload, "outcome");
            return new ButtonCommandResult(ButtonCommandOutcome.Accepted, requestId);
        }
        if (outcome.GetString() == "rejected")
        {
            RequireFields(payload, "outcome", "error");
            var error = payload.GetProperty("error");
            if (error.ValueKind == JsonValueKind.String && error.GetString() is { Length: > 0 and <= 64 } code
                && code.All(character => char.IsAsciiLetterOrDigit(character) || character == '_'))
                return new ButtonCommandResult(ButtonCommandOutcome.Rejected, requestId, code);
        }
        throw new InvalidDataException("The action response contains an invalid outcome.");
    }

    private static void RequireFields(JsonElement element, params string[] fields)
    {
        if (element.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Expected a JSON object.");
        var remaining = fields.ToHashSet(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
            if (!remaining.Remove(property.Name)) throw new InvalidDataException("Unexpected or duplicate property.");
        if (remaining.Count != 0) throw new InvalidDataException("A required property is missing.");
    }
}