using PokemonRedRL.Models.Experience;

namespace PokemonRedRL.Models.Interfaces;

public interface IVisualTrainingCheckpointStore
{
    void Create(VisualTrainingCheckpointMetadata metadata, VisualTrainingCheckpointState state);
    void Save(VisualTrainingCheckpointMetadata metadata, VisualTrainingCheckpointState state);
    VisualTrainingCheckpoint Load(VisualTrainingCheckpointMetadata expectedMetadata);
}
