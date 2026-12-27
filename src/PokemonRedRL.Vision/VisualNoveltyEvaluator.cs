namespace PokemonRedRL.Vision;

public sealed class VisualNoveltyEvaluator
{
    private readonly IFrameProvider _frameProvider;
    private readonly VisualNoveltySession _session;

    public VisualNoveltyEvaluator(IFrameProvider frameProvider, VisualNoveltySession session)
    {
        _frameProvider = frameProvider ?? throw new ArgumentNullException(nameof(frameProvider));
        _session = session ?? throw new ArgumentNullException(nameof(session));
    }

    public VisualNoveltyResult Evaluate(VisualNoveltyRequest request, out FrameCapture? capture,
        CancellationToken cancellationToken = default)
    {
        var rejection = _session.TryBeginDecision(request, out var lease);
        if (rejection is not null)
        {
            capture = null;
            return rejection;
        }

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            capture = _frameProvider.Capture(cancellationToken);
            return _session.CompleteDecision(lease!, capture, cancellationToken);
        }
        finally
        {
            _session.CancelDecision(lease!);
        }
    }
}
