using System.Text;
using System.Text.Json;

namespace PokemonRedRL.Core.Emulator;

// Diagnostic-only: matching peer-supplied values do not establish runtime attestation.
internal readonly record struct ExperimentalActionDiagnostic(
    ulong ReleaseFrame, ulong SettledFrame, ulong CaptureFrame, string ReadMapId)
{
    internal const string ExpectedReadMapId = "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1";

    internal static ExperimentalActionDiagnostic Parse(string json, ulong expectedEpoch, ulong expectedActionId)
    {
        if (string.IsNullOrEmpty(json) || json.Length > 1024 || Encoding.UTF8.GetByteCount(json) > 1024 ||
            expectedEpoch == 0 || expectedActionId == 0)
            throw new InvalidDataException("Invalid experimental action diagnostic.");

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                throw new InvalidDataException("Action diagnostic must be an object.");
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in root.EnumerateObject())
            {
                if (!names.Add(property.Name) || property.Name is not
                    ("version" or "status" or "epoch" or "action_id" or "release_frame" or "settled_frame" or
                     "capture_status" or "capture_frame" or "read_map_id"))
                    throw new InvalidDataException("Unknown or duplicate action diagnostic field.");
            }

            if (names.Count != 9 || Number(root, "version") != 3 ||
                root.GetProperty("status").ValueKind != JsonValueKind.String ||
                root.GetProperty("status").GetString() != "settled_unqualified" ||
                root.GetProperty("capture_status").ValueKind != JsonValueKind.String ||
                root.GetProperty("capture_status").GetString() != "unsupported" ||
                root.GetProperty("read_map_id").ValueKind != JsonValueKind.String ||
                root.GetProperty("read_map_id").GetString() != ExpectedReadMapId ||
                Number(root, "epoch") != expectedEpoch || Number(root, "action_id") != expectedActionId)
                throw new InvalidDataException("Action diagnostic identity, capture refusal or read-map is invalid.");

            var release = Number(root, "release_frame");
            var settled = Number(root, "settled_frame");
            var captured = Number(root, "capture_frame");
            if (release == ulong.MaxValue || settled != release + 1)
                throw new InvalidDataException("Action diagnostic frame ordering is invalid.");
            if (captured != settled)
                throw new InvalidDataException("Capture refusal is not correlated to the settled frame.");
            return new ExperimentalActionDiagnostic(release, settled, captured, ExpectedReadMapId);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("Malformed action diagnostic.", exception);
        }
    }

    private static ulong Number(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Number ||
            !value.TryGetUInt64(out var number))
            throw new InvalidDataException("Action diagnostic number is invalid.");
        return number;
    }
}
