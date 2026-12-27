using System.Text.Json;
using PokemonRedRL.Vision;
using Xunit;

namespace PokemonRedRL.Vision.Tests;

public class VisualNoveltyTests
{
    private static readonly Guid Owner = Guid.Parse("f1a72b0b-43fb-4e77-a901-8724e6f3ee2f");

    [Theory]
    [InlineData(0UL)]
    [InlineData(0x0123456789ABCDEFUL)]
    [InlineData(0xFFFFFFFFFFFFFFFFUL)]
    public void SignatureMatchesExactCenterSampledHash(ulong expected)
    {
        Assert.Equal(expected, VisualNoveltySignature.Compute(CreateFrame(expected)));
        Assert.Equal(expected, VisualNoveltySignature.Compute(CreateScaledFrame(expected)));
    }

    [Fact]
    public void SignatureUsesIntegerLumaAndZeroForEqualNeighbors()
    {
        var pixels = new byte[9 * 8 * 3];
        SetPixel(pixels, 9, 0, 0, 255, 0, 0);
        SetPixel(pixels, 9, 1, 0, 0, 128, 0);
        SetPixel(pixels, 9, 2, 0, 0, 0, 255);

        Assert.Equal(0b111UL, VisualNoveltySignature.Compute(
            new Frame(9, 8, pixels, "luma-fixture", DateTimeOffset.UnixEpoch)));
    }

    [Fact]
    public void StableNoveltyPaysOnceAndFamiliarScenesDoNotPayAgain()
    {
        var session = new VisualNoveltySession(Owner, "run-1");

        Assert.Equal(VisualNoveltyStatus.Unstable, Observe(session, 1, CreateFrame(0)).Status);
        Assert.Equal(VisualNoveltyStatus.Unstable, Observe(session, 2, CreateFrame(0)).Status);
        var baseline = Observe(session, 3, CreateFrame(0));
        Assert.Equal(VisualNoveltyStatus.Priming, baseline.Status);
        Assert.Equal(0, baseline.Credits);
        Assert.Equal(256, baseline.RemainingCredits);

        Assert.Equal(VisualNoveltyStatus.Unstable, Observe(session, 4, CreateFrame(ulong.MaxValue)).Status);
        Assert.Equal(VisualNoveltyStatus.Unstable, Observe(session, 5, CreateFrame(ulong.MaxValue)).Status);
        var novel = Observe(session, 6, CreateFrame(ulong.MaxValue));
        Assert.Equal(VisualNoveltyStatus.Awarded, novel.Status);
        Assert.Equal(1, novel.Credits);
        Assert.Equal(255, novel.RemainingCredits);

        Assert.Equal(VisualNoveltyStatus.Unstable, Observe(session, 7, CreateFrame(ulong.MaxValue)).Status);
        Assert.Equal(VisualNoveltyStatus.Unstable, Observe(session, 8, CreateFrame(ulong.MaxValue)).Status);
        var repeated = Observe(session, 9, CreateFrame(ulong.MaxValue));
        Assert.Equal(VisualNoveltyStatus.Familiar, repeated.Status);
        Assert.Equal(0, repeated.Credits);

        Assert.Equal(VisualNoveltyStatus.Unstable, Observe(session, 10, CreateFrame(0)).Status);
        Assert.Equal(VisualNoveltyStatus.Unstable, Observe(session, 11, CreateFrame(0)).Status);
        Assert.Equal(VisualNoveltyStatus.Familiar, Observe(session, 12, CreateFrame(0)).Status);
    }

    [Fact]
    public void CandidateUsesFixedAnchorAndRestartsWhenOutsideStabilityThreshold()
    {
        var session = new VisualNoveltySession(Owner, "run-1");
        Observe(session, 1, CreateFrame(0));
        Observe(session, 2, CreateFrame(0));
        Observe(session, 3, CreateFrame(0));

        Observe(session, 4, CreateFrame(ulong.MaxValue));
        Observe(session, 5, CreateFrame(ulong.MaxValue - 1));
        var drifted = Observe(session, 6, CreateFrame(0xFFFFFFFFFFFFFFF0));
        Assert.Equal(VisualNoveltyStatus.Unstable, drifted.Status);
        Assert.Equal(0, drifted.Credits);

        Assert.Equal(VisualNoveltyStatus.Unstable,
            Observe(session, 7, CreateFrame(0xFFFFFFFFFFFFFFF0)).Status);
        Assert.Equal(VisualNoveltyStatus.Awarded,
            Observe(session, 8, CreateFrame(0xFFFFFFFFFFFFFFF0)).Status);
    }

    [Fact]
    public void CandidateAndFamiliarityThresholdsAreInclusive()
    {
        var session = new VisualNoveltySession(Owner, "run-1");
        Prime(session, 1, 0);

        Observe(session, 4, CreateFrame(ulong.MaxValue));
        Observe(session, 5, CreateFrame(ulong.MaxValue ^ 0b111));
        var stableAtDistanceThree = Observe(session, 6, CreateFrame(ulong.MaxValue ^ 0b111));
        Assert.Equal(VisualNoveltyStatus.Awarded, stableAtDistanceThree.Status);

        var thresholdSession = new VisualNoveltySession(Owner, "run-1");
        Prime(thresholdSession, 1, 0);
        Assert.Equal(VisualNoveltyStatus.Familiar, ObserveStable(thresholdSession, 4, 0b11_1111).Status);
        Assert.Equal(VisualNoveltyStatus.Awarded, ObserveStable(thresholdSession, 7, 0b111_1111).Status);
    }

    [Fact]
    public void RunBudgetAndSceneCapacityAreHardNonEvictingLimits()
    {
        var settings = new VisualNoveltySettings(MaxRunCredits: 1, MaxSeenScenes: 2);
        var session = new VisualNoveltySession(Owner, "run-1", settings);
        Prime(session, 1, 0);
        Assert.Equal(VisualNoveltyStatus.Awarded, ObserveStable(session, 4, ulong.MaxValue).Status);
        Assert.Equal(VisualNoveltyStatus.SuppressedByBudget, ObserveStable(session, 7, 0xAAAAAAAAAAAAAAAA).Status);
        Assert.Equal(2, session.SeenSceneCount);
        Assert.Equal(1, session.SpentCredits);

        var capacitySession = new VisualNoveltySession(Owner, "run-1",
            new VisualNoveltySettings(MaxRunCredits: 10, MaxSeenScenes: 1));
        Prime(capacitySession, 1, 0);
        var suppressed = ObserveStable(capacitySession, 4, ulong.MaxValue);
        Assert.Equal(VisualNoveltyStatus.SuppressedByCapacity, suppressed.Status);
        Assert.Equal(0, suppressed.Credits);
        Assert.Equal(1, capacitySession.SeenSceneCount);
        Assert.Equal(0, capacitySession.SpentCredits);
    }

    [Fact]
    public void EpisodeAndCaptureRecoveryRequireUnpaidRepriming()
    {
        var session = new VisualNoveltySession(Owner, "run-1");
        Prime(session, 1, 0);
        Assert.Equal(VisualNoveltyStatus.Awarded, ObserveStable(session, 4, ulong.MaxValue).Status);

        var changedEpisode = Observe(session, 7, CreateFrame(0xAAAAAAAAAAAAAAAA), episode: 1);
        Assert.Equal(VisualNoveltyStatus.Discontinuity, changedEpisode.Status);
        Observe(session, 8, CreateFrame(0xAAAAAAAAAAAAAAAA), episode: 1);
        var episodeBaseline = Observe(session, 9, CreateFrame(0xAAAAAAAAAAAAAAAA), episode: 1);
        Assert.Equal(VisualNoveltyStatus.Priming, episodeBaseline.Status);
        Assert.Equal(0, episodeBaseline.Credits);

        var unavailable = Observe(session, 10, FrameCapture.Unavailable("capture lost"), episode: 1);
        Assert.Equal(VisualNoveltyStatus.Unavailable, unavailable.Status);
        Observe(session, 11, CreateFrame(0x5555555555555555), episode: 1);
        Observe(session, 12, CreateFrame(0x5555555555555555), episode: 1);
        var recoveryBaseline = Observe(session, 13, CreateFrame(0x5555555555555555), episode: 1);
        Assert.Equal(VisualNoveltyStatus.Priming, recoveryBaseline.Status);
        Assert.Equal(0, recoveryBaseline.Credits);
        Assert.Equal(255, recoveryBaseline.RemainingCredits);
    }

    [Fact]
    public void SourceAndGeometryChangesAreReportedAndReprimedWithoutPayout()
    {
        var session = new VisualNoveltySession(Owner, "run-1");
        Prime(session, 1, 0);
        Assert.Equal(VisualNoveltyStatus.Awarded, ObserveStable(session, 4, ulong.MaxValue).Status);

        var changedSource = Observe(session, 7, CreateFrame(0xAAAAAAAAAAAAAAAA, "source-2"));
        Assert.Equal(VisualNoveltyStatus.Discontinuity, changedSource.Status);
        Observe(session, 8, CreateFrame(0xAAAAAAAAAAAAAAAA, "source-2"));
        var sourceBaseline = Observe(session, 9, CreateFrame(0xAAAAAAAAAAAAAAAA, "source-2"));
        Assert.Equal(VisualNoveltyStatus.Priming, sourceBaseline.Status);
        Assert.Equal(0, sourceBaseline.Credits);

        var changedGeometry = Observe(session, 10, CreateScaledFrame(0x5555555555555555, "source-2"));
        Assert.Equal(VisualNoveltyStatus.Discontinuity, changedGeometry.Status);
        Observe(session, 11, CreateScaledFrame(0x5555555555555555, "source-2"));
        var geometryBaseline = Observe(session, 12, CreateScaledFrame(0x5555555555555555, "source-2"));
        Assert.Equal(VisualNoveltyStatus.Priming, geometryBaseline.Status);
        Assert.Equal(0, geometryBaseline.Credits);
        Assert.Equal(255, geometryBaseline.RemainingCredits);
        Assert.Equal(4, session.SeenSceneCount);
    }

    [Fact]
    public void OwnershipStalenessUnavailableAndCancellationAreTransactional()
    {
        var session = new VisualNoveltySession(Owner, "run-1");
        var wrongOwner = Begin(session, 1, Guid.NewGuid());
        Assert.Equal(VisualNoveltyStatus.Rejected, wrongOwner.Status);
        Assert.Equal("wrong-owner", wrongOwner.Reason);

        var request = Request(1);
        Assert.Null(session.TryBeginDecision(request, out var lease));
        Assert.NotNull(lease);
        var concurrent = session.TryBeginDecision(Request(2), out _);
        Assert.Equal("decision-in-flight", concurrent!.Reason);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => session.CompleteDecision(lease!,
            new FrameCapture(CreateFrame(ulong.MaxValue), null), cancellation.Token));
        Assert.True(session.CancelDecision(lease!));
        Assert.Equal(0, session.SeenSceneCount);
        Assert.Equal(0, session.SpentCredits);

        Assert.Equal(VisualNoveltyStatus.Unavailable,
            Complete(session, Request(1), FrameCapture.Unavailable("window unavailable")).Status);
        var retry = session.TryBeginDecision(Request(1), out _);
        Assert.Equal("duplicate-or-stale-decision", retry!.Reason);

        var invalid = session.TryBeginDecision(Request(2), out var invalidLease);
        Assert.Null(invalid);
        Assert.Equal(VisualNoveltyStatus.InvalidObservation,
            session.CompleteDecision(invalidLease!, new FrameCapture(null, null)).Status);
        Assert.Equal(0, session.SeenSceneCount);
        Assert.Equal(0, session.SpentCredits);
    }

    [Fact]
    public void EvaluatorRejectsDuplicatesBeforeCaptureAndFakeConsumerAppliesOneCredit()
    {
        var frames = Enumerable.Range(0, 3).Select(_ => new FrameCapture(CreateFrame(0), null))
            .Concat(Enumerable.Range(0, 3).Select(_ => new FrameCapture(CreateFrame(ulong.MaxValue), null)));
        using var provider = new SequenceFrameProvider(frames);
        var session = new VisualNoveltySession(Owner, "run-1");
        var evaluator = new VisualNoveltyEvaluator(provider, session);
        var consumer = new FakeCreditConsumer();

        VisualNoveltyResult? latest = null;
        for (var decisionId = 1; decisionId <= 6; decisionId++)
        {
            latest = evaluator.Evaluate(Request(decisionId), out _);
            consumer.Apply(latest);
        }

        var duplicate = evaluator.Evaluate(Request(6), out var duplicateCapture);
        consumer.Apply(duplicate);
        var wrongOwner = evaluator.Evaluate(new VisualNoveltyRequest(Guid.NewGuid(), "run-1", 0, 7),
            out var wrongOwnerCapture);
        consumer.Apply(wrongOwner);

        Assert.Null(duplicateCapture);
        Assert.Null(wrongOwnerCapture);
        Assert.Equal(6, provider.CaptureCount);
        Assert.Equal(1, consumer.AppliedCredits);
        Assert.Equal(1, consumer.ApplicationCount);
        Assert.Equal(VisualNoveltySettings.ContractVersion, duplicate.ContractVersion);
        Assert.Equal(VisualNoveltySignature.Version, duplicate.SignatureVersion);
        Assert.Contains("\"Status\":\"Awarded\"", JsonSerializer.Serialize(latest));
    }

    [Fact]
    public void WrongRunAndOutOfOrderEpisodesAreRejectedWithoutMutation()
    {
        var session = new VisualNoveltySession(Owner, "run-1");
        Assert.Equal("wrong-run", Begin(session, 1, Owner, runId: "run-2").Reason);
        Assert.Equal("invalid-identifiers", Begin(session, 0, Owner).Reason);

        Prime(session, 1, 0);
        Observe(session, 4, CreateFrame(0), episode: 2);
        var stale = Begin(session, 5, Owner, episode: 1);
        Assert.Equal("stale-episode", stale.Reason);
        Assert.Equal(1, session.SeenSceneCount);
        Assert.Equal(0, session.SpentCredits);
    }

    [Fact]
    public void InvalidSettingsAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new VisualNoveltySession(Owner, "run-1", new VisualNoveltySettings(MaxRunCredits: 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new VisualNoveltySession(Owner, "run-1", new VisualNoveltySettings(MaxSeenScenes: 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new VisualNoveltySession(Owner, "run-1", new VisualNoveltySettings(CandidateMaxDistance: 65)));
    }

    private static void Prime(VisualNoveltySession session, long firstDecision, ulong hash)
    {
        Observe(session, firstDecision, CreateFrame(hash));
        Observe(session, firstDecision + 1, CreateFrame(hash));
        Assert.Equal(VisualNoveltyStatus.Priming,
            Observe(session, firstDecision + 2, CreateFrame(hash)).Status);
    }

    private static VisualNoveltyResult ObserveStable(VisualNoveltySession session, long firstDecision, ulong hash)
    {
        Observe(session, firstDecision, CreateFrame(hash));
        Observe(session, firstDecision + 1, CreateFrame(hash));
        return Observe(session, firstDecision + 2, CreateFrame(hash));
    }

    private static VisualNoveltyResult Observe(VisualNoveltySession session, long decisionId, Frame frame,
        long episode = 0) =>
        Complete(session, Request(decisionId, episode), new FrameCapture(frame, null));

    private static VisualNoveltyResult Observe(VisualNoveltySession session, long decisionId, FrameCapture capture,
        long episode = 0) => Complete(session, Request(decisionId, episode), capture);

    private static VisualNoveltyResult Complete(VisualNoveltySession session, VisualNoveltyRequest request,
        FrameCapture capture)
    {
        Assert.Null(session.TryBeginDecision(request, out var lease));
        return session.CompleteDecision(lease!, capture);
    }

    private static VisualNoveltyResult Begin(VisualNoveltySession session, long decisionId, Guid owner,
        string runId = "run-1", long episode = 0)
    {
        var result = session.TryBeginDecision(new VisualNoveltyRequest(owner, runId, episode, decisionId), out _);
        return result!;
    }

    private static VisualNoveltyRequest Request(long decisionId, long episode = 0) =>
        new(Owner, "run-1", episode, decisionId);

    private static Frame CreateFrame(ulong hash, string source = "source-1") =>
        CreateSampledFrame(hash, 9, 8, source);

    private static Frame CreateScaledFrame(ulong hash, string source = "source-1") =>
        CreateSampledFrame(hash, 18, 16, source);

    private static Frame CreateSampledFrame(ulong hash, int width, int height, string source)
    {
        var pixels = new byte[width * height * 3];
        for (var y = 0; y < 8; y++)
        {
            var value = 128;
            for (var x = 0; x < 9; x++)
            {
                var startX = x * width / 9;
                var endX = (x + 1) * width / 9;
                var startY = y * height / 8;
                var endY = (y + 1) * height / 8;
                for (var py = startY; py < endY; py++)
                for (var px = startX; px < endX; px++)
                {
                    var offset = (py * width + px) * 3;
                    pixels[offset] = (byte)value;
                    pixels[offset + 1] = (byte)value;
                    pixels[offset + 2] = (byte)value;
                }

                if (x < 8)
                    value += ((hash >> (y * 8 + x)) & 1) != 0 ? -1 : 1;
            }
        }
        return new Frame(width, height, pixels, source, DateTimeOffset.UnixEpoch);
    }

    private static void SetPixel(byte[] pixels, int width, int x, int y, byte red, byte green, byte blue)
    {
        var offset = (y * width + x) * 3;
        pixels[offset] = red;
        pixels[offset + 1] = green;
        pixels[offset + 2] = blue;
    }

    private sealed class FakeCreditConsumer
    {
        private readonly HashSet<(Guid OwnerId, string RunId, long DecisionId)> _applied = [];

        public int AppliedCredits { get; private set; }
        public int ApplicationCount => _applied.Count;

        public void Apply(VisualNoveltyResult result)
        {
            if (result.Credits == 0) return;
            var key = (result.OwnerId, result.RunId, result.DecisionId);
            if (!_applied.Add(key))
                throw new InvalidOperationException("A decision credit was applied more than once.");
            AppliedCredits += result.Credits;
        }
    }

    private sealed class SequenceFrameProvider(IEnumerable<FrameCapture> frames) : IFrameProvider
    {
        private readonly IEnumerator<FrameCapture> _frames = frames.GetEnumerator();

        public int CaptureCount { get; private set; }

        public FrameCapture Capture(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CaptureCount++;
            if (!_frames.MoveNext())
                throw new InvalidOperationException("No fixture frame remains.");
            return _frames.Current;
        }

        public void Dispose() => _frames.Dispose();
    }
}
