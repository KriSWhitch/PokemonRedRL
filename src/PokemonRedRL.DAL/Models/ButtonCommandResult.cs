namespace PokemonRedRL.DAL.Models;

public enum ButtonCommandOutcome
{
    NotSent,
    Rejected,
    Accepted,
    Unknown
}

public sealed record ButtonCommandResult(ButtonCommandOutcome Outcome, string? RequestId, string? Error = null);