using static TorchSharp.torch;

namespace PokemonRedRL.Models.Interfaces;

public interface IParameterServer
{
    Task<Dictionary<string, Tensor>?> PullStateDict(string key);
    void PushStateDict(Dictionary<string, Tensor> stateDict, string key);
}
