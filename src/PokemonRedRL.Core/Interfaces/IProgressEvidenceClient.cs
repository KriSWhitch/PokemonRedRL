using PokemonRedRL.DAL.Models;

namespace PokemonRedRL.Core.Interfaces;

public interface IProgressEvidenceClient
{
    Task<ProgressEvidenceResult> ReadProgressEvidenceAsync(CancellationToken cancellationToken = default);
}
