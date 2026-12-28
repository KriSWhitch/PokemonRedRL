using System.Text.Json;
using PokemonRedRL.DAL.Models;

namespace PokemonRedRL.Utils.Helpers;

public sealed class ProgressEvidenceSerializer
{
    public const string SchemaId = "mgba.progress-evidence.v1";

    private static readonly HashSet<string> Reasons = new(StringComparer.Ordinal)
    {
        "capture_busy",
        "core_not_ready",
        "generation_exhausted",
        "hash_failure",
        "image_unavailable",
        "lifecycle_unverified",
        "mutation_in_progress",
        "owner_thread_unavailable",
        "sequence_exhausted",
        "unsupported_build",
        "unsupported_read_map",
        "unsupported_rom"
    };

    public ProgressEvidencePayload Deserialize(string json, string expectedRequestId)
    {
        ArgumentException.ThrowIfNullOrEmpty(json);
        ArgumentException.ThrowIfNullOrEmpty(expectedRequestId);

        using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 8 });
        var root = document.RootElement;
        RequireFields(root, "version", "request_id", "kind", "payload");

        if (!root.GetProperty("version").TryGetInt32(out var version) || version != 1
            || RequireString(root.GetProperty("request_id"), "request_id", 32) != expectedRequestId
            || RequireString(root.GetProperty("kind"), "kind", 16) != "evidence")
            throw new InvalidDataException("The evidence response is not correlated v1.");

        var payload = root.GetProperty("payload");
        if (payload.ValueKind != JsonValueKind.Object
            || !payload.TryGetProperty("schema", out var schemaElement)
            || !payload.TryGetProperty("status", out var statusElement)
            || RequireString(schemaElement, "schema", 64) != SchemaId)
            throw new InvalidDataException("The evidence schema is unsupported.");

        var status = RequireString(statusElement, "status", 16);
        if (status is "unavailable" or "unsupported")
        {
            RequireFields(payload, "schema", "status", "reason");
            var reason = RequireString(payload.GetProperty("reason"), "reason", 64);
            if (!Reasons.Contains(reason))
                throw new InvalidDataException("The evidence response contains an unknown reason.");
            return status == "unavailable"
                ? new ProgressEvidencePayload.Unavailable(reason)
                : new ProgressEvidencePayload.Unsupported(reason);
        }

        if (status != "valid")
            throw new InvalidDataException("The evidence response has an invalid status.");

        RequireFields(payload, "schema", "status", "producer_build_id", "source_id", "generation",
            "sequence", "rom_size", "rom_sha256", "read_map_id", "facts");

        var sourceId = RequireString(payload.GetProperty("source_id"), "source_id", 32);
        if (sourceId.Length != 32 || !IsLowerHex(sourceId))
            throw new InvalidDataException("The source ID must be 32 lowercase hexadecimal characters.");

        var generation = RequirePositiveUInt64(payload.GetProperty("generation"), "generation");
        var sequence = RequirePositiveUInt64(payload.GetProperty("sequence"), "sequence");
        var romSize = payload.GetProperty("rom_size");
        if (romSize.ValueKind != JsonValueKind.Number || !romSize.TryGetInt32(out var imageSize)
            || imageSize is < 1 or > 16_777_216)
            throw new InvalidDataException("The ROM size is outside the evidence schema range.");

        var romSha256 = RequireString(payload.GetProperty("rom_sha256"), "rom_sha256", 64);
        if (romSha256.Length != 64 || !IsLowerHex(romSha256))
            throw new InvalidDataException("The ROM SHA-256 must be 64 lowercase hexadecimal characters.");

        var factsElement = payload.GetProperty("facts");
        RequireFields(factsElement, "badges_mask", "hof_team_count", "event_got_starter", "event_got_pokedex",
            "event_beat_champion_rival", "post_credits_return");
        var facts = new ProgressEvidenceFacts(
            RequireByte(factsElement.GetProperty("badges_mask"), "badges_mask"),
            RequireByte(factsElement.GetProperty("hof_team_count"), "hof_team_count"),
            RequireBoolean(factsElement.GetProperty("event_got_starter"), "event_got_starter"),
            RequireBoolean(factsElement.GetProperty("event_got_pokedex"), "event_got_pokedex"),
            RequireBoolean(factsElement.GetProperty("event_beat_champion_rival"), "event_beat_champion_rival"),
            RequireBoolean(factsElement.GetProperty("post_credits_return"), "post_credits_return"));

        var sample = new ProgressEvidenceSample(
            RequireString(payload.GetProperty("producer_build_id"), "producer_build_id", 128),
            sourceId,
            generation,
            sequence,
            imageSize,
            romSha256,
            RequireString(payload.GetProperty("read_map_id"), "read_map_id", 128),
            facts);

        return new ProgressEvidencePayload.Valid(sample);
    }

    private static void RequireFields(JsonElement element, params string[] fields)
    {
        if (element.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Expected a JSON object.");

        var required = fields.ToHashSet(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
            if (!required.Remove(property.Name))
                throw new InvalidDataException("Unexpected or duplicate evidence property.");
        if (required.Count != 0)
            throw new InvalidDataException("A required evidence property is missing.");
    }

    private static string RequireString(JsonElement element, string name, int maximumLength)
    {
        if (element.ValueKind != JsonValueKind.String || element.GetString() is not { } value
            || value.Length is 0 || value.Length > maximumLength || value.Any(char.IsControl))
            throw new InvalidDataException($"Evidence field '{name}' must be a bounded non-empty string.");
        return value;
    }

    private static ulong RequirePositiveUInt64(JsonElement element, string name)
    {
        if (element.ValueKind != JsonValueKind.Number || !element.TryGetUInt64(out var value) || value == 0)
            throw new InvalidDataException($"Evidence field '{name}' must be a positive unsigned integer.");
        return value;
    }

    private static byte RequireByte(JsonElement element, string name)
    {
        if (element.ValueKind != JsonValueKind.Number || !element.TryGetByte(out var value))
            throw new InvalidDataException($"Evidence field '{name}' must be an unsigned byte.");
        return value;
    }

    private static bool RequireBoolean(JsonElement element, string name) =>
        element.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => throw new InvalidDataException($"Evidence field '{name}' must be Boolean.")
        };

    private static bool IsLowerHex(string value) =>
        value.All(character => character is >= '0' and <= '9' or >= 'a' and <= 'f');
}
