using PokemonRedRL.Models.Experience;

namespace PokemonRedRL.Models.Interfaces;

public interface IVisualExperienceRepository
{
    Task AddAsync(VisualExperienceV1 experience, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<VisualExperienceV1>> SampleAsync(int count, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<VisualExperienceV1>> SamplePrioritizedAsync(int count, CancellationToken cancellationToken = default);
    Task UpdatePrioritiesAsync(IEnumerable<VisualExperienceV1> experiences,
        CancellationToken cancellationToken = default);
    Task<long> GetMemoryUsageBytesAsync(CancellationToken cancellationToken = default);
}
