using PokemonRedRL.Core.Interfaces;
using PokemonRedRL.DAL.Models;

namespace PokemonRedRL.Core.Services;

public class RewardCalculatorService : IRewardCalculatorService
{
    public float CalculateReward(GameState currentState, bool isNewLocation) => 0f;
}