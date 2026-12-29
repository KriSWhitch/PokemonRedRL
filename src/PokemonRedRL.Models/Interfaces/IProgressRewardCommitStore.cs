using PokemonRedRL.Models.Experience;

namespace PokemonRedRL.Models.Interfaces;

public interface IProgressRewardCommitStore
{
    Task<ProgressRewardCommitResult> CommitProgressRewardAsync(ProgressRewardCommitRequest request);
    Task<ProgressRewardLedgerSnapshot?> LoadProgressRewardLedgerAsync(string playthroughId);
    Task<List<ModelExperience>> SampleCommittedProgressAsync(string playthroughId, int count);
}
