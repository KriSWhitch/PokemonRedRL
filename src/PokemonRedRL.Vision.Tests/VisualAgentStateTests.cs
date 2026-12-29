using PokemonRedRL.Agent;
using PokemonRedRL.Models.Experience;
using PokemonRedRL.Utils.Enums;
using PokemonRedRL.Vision;
using Xunit;

namespace PokemonRedRL.Vision.Tests;

public class VisualAgentStateTests
{
    private static FrameCapture Capture(byte value, string identity = "source", int width = 84, int height = 84)
    {
        var pixels = new byte[width * height * 3];
        Array.Fill(pixels, value);
        return new FrameCapture(new Frame(width, height, pixels, identity, DateTimeOffset.UtcNow), null);
    }

    [Fact]
    public void BuildsFourFrameWindowFromUniqueCaptureChronology()
    {
        using var preprocessor = new VisionPreprocessorService();
        var state = new VisualAgentState(preprocessor);

        Assert.Null(state.Observe(Capture(0)));
        Assert.Null(state.Observe(Capture(64)));
        Assert.Null(state.Observe(Capture(128)));
        var ready = state.Observe(Capture(255));

        Assert.NotNull(ready);
        Assert.Equal(4 * 84 * 84, ready.Frames.Length);
        Assert.Equal(4, ready.ActionHistory.Length);
        Assert.Equal(0, ready.ActionValidityMask);
        Assert.Equal(4, state.Snapshot()!.Frames.Length / (84 * 84));
    }

    [Fact]
    public void QuantizedCaptureFramesStayWithinOneOver255OfNormalizedPixels()
    {
        using var preprocessor = new VisionPreprocessorService();
        var state = new VisualAgentState(preprocessor);
        byte[] sourceValues = [13, 65, 131, 255];

        VisualObservationSnapshot? ready = null;
        foreach (var value in sourceValues)
            ready = state.Observe(Capture(value));

        Assert.NotNull(ready);
        for (var index = 0; index < sourceValues.Length; index++)
        {
            var expected = sourceValues[index] / 255f * 2f - 1f;
            var actual = ready.Frames[index * 84 * 84] / 127.5f - 1f;
            Assert.InRange(Math.Abs(actual - expected), 0f, 1f / 255f);
        }
    }

    [Fact]
    public void FrameAndActionHistoryIsIsolatedBetweenAgentStates()
    {
        using var firstPreprocessor = new VisionPreprocessorService();
        using var secondPreprocessor = new VisionPreprocessorService();
        var first = new VisualAgentState(firstPreprocessor);
        var second = new VisualAgentState(secondPreprocessor);
        for (var index = 0; index < 4; index++)
        {
            first.Observe(Capture((byte)(index + 10)));
            second.Observe(Capture((byte)(index + 20)));
        }
        first.RecordAction(ActionType.A);

        Assert.Equal(0b0001, first.Snapshot()!.ActionValidityMask);
        Assert.Equal(0, second.Snapshot()!.ActionValidityMask);
        Assert.NotEqual(first.Snapshot()!.Frames[0], second.Snapshot()!.Frames[0]);
    }

    [Fact]
    public void EpisodeResetClearsFrameAndActionHistory()
    {
        using var preprocessor = new VisionPreprocessorService();
        var state = new VisualAgentState(preprocessor);
        for (var index = 0; index < 4; index++)
            state.Observe(Capture((byte)(index * 50)));
        state.RecordAction(ActionType.A);

        state.Reset();

        Assert.Null(state.Snapshot());
        Assert.Null(state.Observe(Capture(200)));
        Assert.Null(state.Observe(Capture(210)));
        Assert.Null(state.Observe(Capture(220)));
        var ready = state.Observe(Capture(230));
        Assert.NotNull(ready);
        Assert.Equal(0, ready.ActionValidityMask);
    }

    [Fact]
    public void CaptureFailureAndSourceChangeResetFrameAndActionHistory()
    {
        using var preprocessor = new VisionPreprocessorService();
        var state = new VisualAgentState(preprocessor);
        for (var index = 0; index < 4; index++)
            state.Observe(Capture((byte)(index * 50)));
        state.RecordAction(ActionType.A);

        Assert.Null(state.Observe(FrameCapture.Unavailable("capture unavailable")));
        Assert.Null(state.Snapshot());

        for (var index = 0; index < 4; index++)
            state.Observe(Capture((byte)(index * 50)));
        Assert.Null(state.Observe(Capture(200, "replacement")));
        Assert.Null(state.Snapshot());
    }

    [Fact]
    public void ActionHistoryKeepsLastFourValidActionsAndMarksValidity()
    {
        using var preprocessor = new VisionPreprocessorService();
        var state = new VisualAgentState(preprocessor);
        for (var index = 0; index < 4; index++)
            state.Observe(Capture((byte)(index * 50)));

        state.RecordAction(ActionType.Up);
        state.RecordAction(ActionType.Left);
        var partial = state.Snapshot()!;
        Assert.Equal(new byte[] { 0, 2, 0, 0 }, partial.ActionHistory);
        Assert.Equal(0b0011, partial.ActionValidityMask);

        state.RecordAction(ActionType.Down);
        state.RecordAction(ActionType.Right);
        state.RecordAction(ActionType.B);
        var full = state.Snapshot()!;
        Assert.Equal(new byte[] { 2, 1, 3, 5 }, full.ActionHistory);
        Assert.Equal(0b1111, full.ActionValidityMask);
    }
}
