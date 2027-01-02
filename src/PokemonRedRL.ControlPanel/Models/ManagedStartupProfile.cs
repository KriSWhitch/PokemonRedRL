using System.Text.Json.Serialization;

namespace PokemonRedRL.ControlPanel.Models;

public sealed class ManagedStartupProfile
{
    [JsonRequired]
    public int Version { get; set; } = 1;
    [JsonRequired]
    public bool Enabled { get; set; }
    public string RomPath { get; set; } = string.Empty;
    public string? StatePath { get; set; }
    public string? BatterySavePath { get; set; }
    public List<string> ScriptPaths { get; set; } = [];
    public int SlotCount { get; set; } = 1;
    public int BasePort { get; set; } = 12345;
    public string RuntimeRoot { get; set; } = string.Empty;
    public string? HostDirectory { get; set; }
}
