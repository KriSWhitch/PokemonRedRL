using PokemonRedRL.Models.Experience;
using PokemonRedRL.Utils.Enums;
using PokemonRedRL.Vision;
using TorchSharp;

namespace PokemonRedRL.Agent;

public sealed class VisualAgentState
{
    private readonly IVisionPreprocessorService _preprocessor;
    private readonly Queue<byte[]> _frames = new(VisualExperiencePolicy.FrameCount);
    private readonly byte[] _actions = new byte[VisualExperiencePolicy.FrameCount];
    private string? _sourceIdentity;
    private (int Width, int Height) _dimensions;
    private int _actionCount;
    private byte _actionValidityMask;

    public VisualAgentState(IVisionPreprocessorService preprocessor) =>
        _preprocessor = preprocessor;

    public VisualObservationSnapshot? Observe(FrameCapture capture)
    {
        if (!capture.Success)
        {
            Reset();
            return null;
        }

        var frame = capture.Frame!;
        if (_sourceIdentity != frame.SourceIdentity || _dimensions != (frame.Width, frame.Height))
        {
            ClearHistory();
            _preprocessor.Reset();
        }

        using var stack = _preprocessor.Process(capture);
        _sourceIdentity = frame.SourceIdentity;
        _dimensions = (frame.Width, frame.Height);
        if (stack is null)
            return null;

        var shape = stack.shape;
        if (shape.Length != 3 || shape[0] != 2 || shape[1] != 84 || shape[2] != 84)
        {
            Reset();
            throw new InvalidDataException("Vision preprocessor returned an unexpected frame stack shape.");
        }

        var values = stack.data<float>().ToArray();
        var previousFrame = Quantize(values.AsSpan(0, VisualExperiencePolicy.FrameSize));
        var newestFrame = Quantize(values.AsSpan(VisualExperiencePolicy.FrameSize, VisualExperiencePolicy.FrameSize));

        if (_frames.Count > 0 && !_frames.Last().AsSpan().SequenceEqual(previousFrame))
            ClearHistory();

        if (_frames.Count == 0)
            _frames.Enqueue(previousFrame);
        _frames.Enqueue(newestFrame);
        while (_frames.Count > VisualExperiencePolicy.FrameCount)
            _frames.Dequeue();

        return Snapshot();
    }

    public void RecordAction(ActionType action)
    {
        if (_frames.Count != VisualExperiencePolicy.FrameCount)
            throw new InvalidOperationException("Cannot record an action before visual history is ready.");
        if ((uint)action >= VisualExperiencePolicy.ActionCount)
            throw new ArgumentOutOfRangeException(nameof(action));

        if (_actionCount < VisualExperiencePolicy.FrameCount)
        {
            _actions[_actionCount] = (byte)action;
            _actionValidityMask |= (byte)(1 << _actionCount);
            _actionCount++;
            return;
        }

        Array.Copy(_actions, 1, _actions, 0, VisualExperiencePolicy.FrameCount - 1);
        _actions[^1] = (byte)action;
    }

    public VisualObservationSnapshot? Snapshot()
    {
        if (_frames.Count != VisualExperiencePolicy.FrameCount)
            return null;

        var frames = new byte[VisualExperiencePolicy.FrameCount * VisualExperiencePolicy.FrameSize];
        var offset = 0;
        foreach (var frame in _frames)
        {
            frame.CopyTo(frames, offset);
            offset += frame.Length;
        }

        return new VisualObservationSnapshot(frames, (byte[])_actions.Clone(), _actionValidityMask);
    }

    public void Reset()
    {
        ClearHistory();
        _sourceIdentity = null;
        _dimensions = default;
        _preprocessor.Reset();
    }

    private void ClearHistory()
    {
        _frames.Clear();
        Array.Clear(_actions);
        _actionCount = 0;
        _actionValidityMask = 0;
    }

    private static byte[] Quantize(Span<float> values)
    {
        var result = new byte[values.Length];
        for (var index = 0; index < values.Length; index++)
        {
            var scaled = Math.Clamp((values[index] + 1f) * 127.5f, 0f, 255f);
            result[index] = (byte)MathF.Round(scaled, MidpointRounding.AwayFromZero);
        }
        return result;
    }
}
