using System.Globalization;

namespace PokemonRedRL.Models.Configuration;

public sealed record VisualReplaySettings(long BudgetBytes)
{
    public static VisualReplaySettings Parse(string? budgetValue)
    {
        if (!long.TryParse(budgetValue, NumberStyles.None, CultureInfo.InvariantCulture, out var budget) ||
            budget <= 0)
            throw new InvalidOperationException("S11_REPLAY_BUDGET_BYTES must be a positive integer.");
        return new VisualReplaySettings(budget);
    }
}
