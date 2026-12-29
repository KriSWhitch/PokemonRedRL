using TorchSharp;
using TorchSharp.Modules;
using static TorchSharp.torch;
using static TorchSharp.torch.nn;

namespace PokemonRedRL.Models.ReinforcementLearning;

public sealed class VisualPokeDQN : Module
{
    private readonly Sequential _visualEncoder;
    private readonly Embedding _actionEmbedding;
    private readonly FactorizedNoisyLinear _shared;
    private readonly FactorizedNoisyLinear _value;
    private readonly FactorizedNoisyLinear _advantage;

    public VisualPokeDQN() : base("VisualPokeDQN")
    {
        _visualEncoder = Sequential(
            Conv2d(4, 32, 8, stride: 4),
            ReLU(),
            Conv2d(32, 64, 4, stride: 2),
            ReLU(),
            Conv2d(64, 64, 3, stride: 1),
            ReLU(),
            Flatten(),
            Linear(64 * 7 * 7, 512),
            ReLU());
        _actionEmbedding = Embedding(6, 16);
        _shared = new FactorizedNoisyLinear(512 + (4 * 16) + 4, 256);
        _value = new FactorizedNoisyLinear(256, 1);
        _advantage = new FactorizedNoisyLinear(256, 6);
        RegisterComponents();
    }

    public Tensor Forward(Tensor frames, Tensor actionHistory, Tensor actionMask, bool useNoise,
        torch.Generator? generator = null)
    {
        var visual = _visualEncoder.forward(frames);
        var embeddedActions = _actionEmbedding.forward(actionHistory)
            .mul(actionMask.to_type(ScalarType.Float32).unsqueeze(-1))
            .flatten(1);
        var features = cat(new[]
        {
            visual,
            embeddedActions,
            actionMask.to_type(ScalarType.Float32)
        }, 1);
        var shared = functional.relu(_shared.Forward(features, useNoise, generator));
        var value = _value.Forward(shared, useNoise, generator);
        var advantage = _advantage.Forward(shared, useNoise, generator);
        return value + advantage - advantage.mean(new long[] { 1 }, keepdim: true);
    }
}

internal sealed class FactorizedNoisyLinear : Module
{
    private readonly Linear _mean;
    private readonly Linear _sigma;
    private readonly int _inputSize;
    private readonly int _outputSize;

    public FactorizedNoisyLinear(int inputSize, int outputSize) : base("FactorizedNoisyLinear")
    {
        _inputSize = inputSize;
        _outputSize = outputSize;
        _mean = Linear(inputSize, outputSize);
        _sigma = Linear(inputSize, outputSize);
        RegisterComponents();
    }

    public Tensor Forward(Tensor input, bool useNoise, torch.Generator? generator)
    {
        var mean = _mean.forward(input);
        if (!useNoise)
            return mean;

        var inputNoise = Factorize(randn(new long[] { _inputSize }, device: input.device, generator: generator));
        var outputNoise = Factorize(randn(new long[] { _outputSize }, device: input.device, generator: generator));
        var noise = _sigma.forward(input.mul(inputNoise.unsqueeze(0)))
            .mul(outputNoise.unsqueeze(0))
            .mul(0.017f);
        return mean + noise;
    }

    private static Tensor Factorize(Tensor noise) => sign(noise).mul(abs(noise).sqrt());
}
