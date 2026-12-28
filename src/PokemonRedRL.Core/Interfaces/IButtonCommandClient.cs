using PokemonRedRL.DAL.Models;
using PokemonRedRL.Utils.Enums;

namespace PokemonRedRL.Core.Interfaces;

public interface IButtonCommandClient
{
    Task<ButtonCommandResult> SendButtonCommandAsync(Buttons button, CancellationToken cancellationToken = default);
}