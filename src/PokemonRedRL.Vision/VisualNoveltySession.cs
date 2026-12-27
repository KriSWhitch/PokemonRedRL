using System.Text.Json.Serialization;

namespace PokemonRedRL.Vision;

public sealed record VisualNoveltySettings(
    int StableObservationCount = 3,
    int CandidateMaxDistance = 3,
    int FamiliarMaxDistance = 6,
    int MaxRunCredits = 256,
    int MaxSeenScenes = 4096)
{
    public const string ContractVersion = "visual-novelty-session-v1";
    public const int MaxStepCredits = 1;

    internal void Validate()
    {
        if (StableObservationCount is < 2 or > 1024)
            throw new ArgumentOutOfRangeException(nameof(StableObservationCount));
        if (CandidateMaxDistance is < 0 or > 64)
            throw new ArgumentOutOfRangeException(nameof(CandidateMaxDistance));
        if (FamiliarMaxDistance is < 0 or > 64)
            throw new ArgumentOutOfRangeException(nameof(FamiliarMaxDistance));
        if (MaxRunCredits <= 0)
            throw new ArgumentOutOfRangeException(nameof(MaxRunCredits));
        if (MaxSeenScenes <= 0)
            throw new ArgumentOutOfRangeException(nameof(MaxSeenScenes));
    }
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum VisualNoveltyStatus
{
    Rejected,
    Unavailable,
    InvalidObservation,
    Discontinuity,
    Unstable,
    Priming,
    Familiar,
    Awarded,
    SuppressedByBudget,
    SuppressedByCapacity
}

public sealed record VisualNoveltyRequest(Guid OwnerId, string RunId, long EpisodeId, long DecisionId);

public sealed class VisualNoveltyDecisionLease
{
    internal VisualNoveltyDecisionLease(VisualNoveltyRequest request) => Request = request;

    internal VisualNoveltyRequest Request { get; }
}

public sealed record VisualNoveltyResult(
    Guid OwnerId,
    string RunId,
    long EpisodeId,
    long DecisionId,
    string ContractVersion,
    string SignatureVersion,
    VisualNoveltySettings Settings,
    VisualNoveltyStatus Status,
    string Reason,
    int Credits,
    int RemainingCredits,
    int SeenScenes);

public sealed class VisualNoveltySession
{
    private readonly object _gate = new();
    private readonly HashSet<ulong> _seen = [];
    private VisualNoveltyDecisionLease? _pending;
    private long _lastDecisionId;
    private long? _lastEpisodeId;
    private ulong? _candidateAnchor;
    private int _candidateObservations;
    private bool _needsPrime = true;
    private string? _sourceIdentity;
    private int? _width;
    private int? _height;
    private int _spentCredits;

    public Guid OwnerId { get; }
    public string RunId { get; }
    public VisualNoveltySettings Settings { get; }

    public VisualNoveltySession(Guid ownerId, string runId, VisualNoveltySettings? settings = null)
    {
        if (ownerId == Guid.Empty) throw new ArgumentException("A non-empty owner ID is required.", nameof(ownerId));
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);
        OwnerId = ownerId;
        RunId = runId;
        Settings = settings ?? new VisualNoveltySettings();
        Settings.Validate();
    }

    public int SeenSceneCount
    {
        get { lock (_gate) return _seen.Count; }
    }

    public int SpentCredits
    {
        get { lock (_gate) return _spentCredits; }
    }

    public VisualNoveltyResult? TryBeginDecision(VisualNoveltyRequest request,
        out VisualNoveltyDecisionLease? lease)
    {
        ArgumentNullException.ThrowIfNull(request);
        lock (_gate)
        {
            lease = null;
            if (request.OwnerId != OwnerId)
                return Result(request, VisualNoveltyStatus.Rejected, "wrong-owner");
            if (!string.Equals(request.RunId, RunId, StringComparison.Ordinal))
                return Result(request, VisualNoveltyStatus.Rejected, "wrong-run");
            if (request.EpisodeId < 0 || request.DecisionId <= 0)
                return Result(request, VisualNoveltyStatus.Rejected, "invalid-identifiers");
            if (_pending is not null)
                return Result(request, VisualNoveltyStatus.Rejected, "decision-in-flight");
            if (request.DecisionId <= _lastDecisionId)
                return Result(request, VisualNoveltyStatus.Rejected, "duplicate-or-stale-decision");
            if (_lastEpisodeId.HasValue && request.EpisodeId < _lastEpisodeId.Value)
                return Result(request, VisualNoveltyStatus.Rejected, "stale-episode");

            lease = new VisualNoveltyDecisionLease(request);
            _pending = lease;
            return null;
        }
    }

    public VisualNoveltyResult CompleteDecision(VisualNoveltyDecisionLease lease, FrameCapture? capture,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(lease);
        lock (_gate)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!ReferenceEquals(_pending, lease))
                return Result(lease.Request, VisualNoveltyStatus.Rejected, "invalid-decision-lease");

            var request = lease.Request;
            if (capture is null || (capture.Frame is null && capture.Error is null) ||
                (capture.Frame is not null && capture.Error is not null))
            {
                CommitRequest(request);
                ResetCandidate(needsPrime: true);
                return Result(request, VisualNoveltyStatus.InvalidObservation, "invalid-capture-result");
            }

            if (!capture.Success)
            {
                CommitRequest(request);
                ResetCandidate(needsPrime: true);
                return Result(request, VisualNoveltyStatus.Unavailable, capture.Error!);
            }

            var frame = capture.Frame!;
            var signature = VisualNoveltySignature.Compute(frame);
            var episodeChanged = _lastEpisodeId.HasValue && request.EpisodeId != _lastEpisodeId.Value;
            var sourceChanged = _sourceIdentity is not null &&
                !string.Equals(_sourceIdentity, frame.SourceIdentity, StringComparison.Ordinal);
            var geometryChanged = _width.HasValue && (_width != frame.Width || _height != frame.Height);

            CommitRequest(request);
            _sourceIdentity = frame.SourceIdentity;
            _width = frame.Width;
            _height = frame.Height;

            if (episodeChanged || sourceChanged || geometryChanged)
            {
                _needsPrime = true;
                SetCandidate(signature);
                return Result(request, VisualNoveltyStatus.Discontinuity,
                    episodeChanged ? "episode-changed" : sourceChanged ? "source-changed" : "geometry-changed");
            }

            return ProcessCandidate(request, signature);
        }
    }

    public bool CancelDecision(VisualNoveltyDecisionLease lease)
    {
        ArgumentNullException.ThrowIfNull(lease);
        lock (_gate)
        {
            if (!ReferenceEquals(_pending, lease))
                return false;
            _pending = null;
            return true;
        }
    }

    private VisualNoveltyResult ProcessCandidate(VisualNoveltyRequest request, ulong signature)
    {
        if (!_candidateAnchor.HasValue)
        {
            SetCandidate(signature);
            return Result(request, VisualNoveltyStatus.Unstable, "candidate-started");
        }

        if (VisualNoveltySignature.Distance(_candidateAnchor.Value, signature) >
            Settings.CandidateMaxDistance)
        {
            SetCandidate(signature);
            return Result(request, VisualNoveltyStatus.Unstable, "candidate-anchor-exceeded");
        }

        _candidateObservations++;
        if (_candidateObservations < Settings.StableObservationCount)
            return Result(request, VisualNoveltyStatus.Unstable, "candidate-not-yet-stable");

        var stableSignature = _candidateAnchor.Value;
        ResetCandidate(needsPrime: _needsPrime);
        var familiar = _seen.Any(seen =>
            VisualNoveltySignature.Distance(seen, stableSignature) <= Settings.FamiliarMaxDistance);

        if (_needsPrime)
        {
            _needsPrime = false;
            if (familiar)
                return Result(request, VisualNoveltyStatus.Priming, "baseline-primed-with-known-scene");
            if (_seen.Count >= Settings.MaxSeenScenes)
                return Result(request, VisualNoveltyStatus.SuppressedByCapacity, "scene-history-capacity-exhausted");
            _seen.Add(stableSignature);
            return Result(request, VisualNoveltyStatus.Priming, "unpaid-baseline-recorded");
        }

        if (familiar)
            return Result(request, VisualNoveltyStatus.Familiar, "signature-matches-retained-scene");
        if (_spentCredits >= Settings.MaxRunCredits)
            return Result(request, VisualNoveltyStatus.SuppressedByBudget, "run-credit-budget-exhausted");
        if (_seen.Count >= Settings.MaxSeenScenes)
            return Result(request, VisualNoveltyStatus.SuppressedByCapacity, "scene-history-capacity-exhausted");

        _seen.Add(stableSignature);
        _spentCredits += VisualNoveltySettings.MaxStepCredits;
        return Result(request, VisualNoveltyStatus.Awarded, "stable-unfamiliar-signature");
    }

    private void CommitRequest(VisualNoveltyRequest request)
    {
        _lastDecisionId = request.DecisionId;
        _lastEpisodeId = request.EpisodeId;
        _pending = null;
    }

    private void SetCandidate(ulong signature)
    {
        _candidateAnchor = signature;
        _candidateObservations = 1;
    }

    private void ResetCandidate(bool needsPrime)
    {
        _candidateAnchor = null;
        _candidateObservations = 0;
        _needsPrime = needsPrime;
    }

    private VisualNoveltyResult Result(VisualNoveltyRequest request, VisualNoveltyStatus status, string reason) =>
        new(request.OwnerId, request.RunId, request.EpisodeId, request.DecisionId,
            VisualNoveltySettings.ContractVersion,
            VisualNoveltySignature.Version, Settings, status, reason,
            status == VisualNoveltyStatus.Awarded ? VisualNoveltySettings.MaxStepCredits : 0,
            Settings.MaxRunCredits - _spentCredits, _seen.Count);
}
