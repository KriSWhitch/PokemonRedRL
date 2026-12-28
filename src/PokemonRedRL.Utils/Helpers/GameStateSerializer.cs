using System.Text.Json;
using PokemonRedRL.DAL.Models;

namespace PokemonRedRL.Utils.Helpers;

public class GameStateSerializer
{
    private static readonly string[] RequiredFields =
    [
        "hp", "map", "x", "y", "direction", "badges", "money",
        "in_battle", "in_trainer_battle", "battle_won", "party"
    ];

    private static readonly string[] PokemonStatFields =
    [
        "species", "level", "status", "current_hp", "max_hp",
        "attack", "defense", "speed", "special"
    ];

    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true
    };

    public GameStateResponse Deserialize(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true });
            ValidateResponse(document.RootElement);
            return JsonSerializer.Deserialize<GameStateResponse>(json, _options)
                   ?? throw new FormatException("Invalid JSON: state payload is null.");
        }
        catch (JsonException ex)
        {
            throw new FormatException($"Invalid JSON: {ex.Message}");
        }
    }

    private static void ValidateResponse(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
            throw new FormatException("Invalid JSON: expected a game-state object.");

        RejectDuplicateProperties(root);
        foreach (var field in RequiredFields)
            if (!TryGetProperty(root, field, out _))
                throw new FormatException($"Invalid JSON: required game-state field '{field}' is missing.");

        foreach (var field in new[] { "hp", "map", "x", "y", "direction", "badges", "money" })
            RequireInt32(root, field);
        RequireBoolean(root, "in_battle");
        RequireBoolean(root, "in_trainer_battle");
        RequireBoolean(root, "battle_won");

        var party = GetProperty(root, "party");
        if (party.ValueKind != JsonValueKind.Array || party.GetArrayLength() != 6)
            throw new FormatException("Invalid JSON: party must contain exactly six entries.");

        foreach (var pokemon in party.EnumerateArray())
        {
            if (pokemon.ValueKind != JsonValueKind.Object)
                throw new FormatException("Invalid JSON: party entries must be objects.");
            RejectDuplicateProperties(pokemon);
            var exists = RequireBoolean(pokemon, "exists");
            foreach (var field in PokemonStatFields)
            {
                if (TryGetProperty(pokemon, field, out var value))
                {
                    if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out _))
                        throw new FormatException($"Invalid JSON: party field '{field}' must be an integer.");
                }
                else if (exists)
                {
                    throw new FormatException($"Invalid JSON: existing party member is missing '{field}'.");
                }
            }
        }
    }

    private static void RequireInt32(JsonElement parent, string name)
    {
        var value = GetProperty(parent, name);
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out _))
            throw new FormatException($"Invalid JSON: field '{name}' must be an integer.");
    }

    private static bool RequireBoolean(JsonElement parent, string name)
    {
        var value = GetProperty(parent, name);
        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => throw new FormatException($"Invalid JSON: field '{name}' must be Boolean.")
        };
    }

    private static JsonElement GetProperty(JsonElement parent, string name) =>
        TryGetProperty(parent, name, out var value)
            ? value
            : throw new FormatException($"Invalid JSON: required field '{name}' is missing.");

    private static bool TryGetProperty(JsonElement parent, string name, out JsonElement value)
    {
        foreach (var property in parent.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static void RejectDuplicateProperties(JsonElement element)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var property in element.EnumerateObject())
            if (!names.Add(property.Name))
                throw new FormatException($"Invalid JSON: duplicate field '{property.Name}'.");
    }
}
