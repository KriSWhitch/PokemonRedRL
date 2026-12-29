using System.IO.Pipes;

namespace PokemonRedRL.Vision;

/// <summary>Reads game-only frames of one managed emulator slot from the ControlPanel's frame pipe.</summary>
public sealed class ManagedFrameProvider : IFrameProvider
{
    private const int Width = 160;
    private const int Height = 144;
    private const int FrameBytes = Width * Height * 3;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan StaleAfter = TimeSpan.FromSeconds(1);

    private readonly string _pipeName;
    private NamedPipeClientStream? _pipe;
    private ulong _sequence;
    private DateTimeOffset _advancedAt;
    private bool _disposed;

    public ManagedFrameProvider(string pipeName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pipeName);
        _pipeName = pipeName;
    }

    public FrameCapture Capture(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            return CaptureAsync(cancellationToken).GetAwaiter().GetResult();
        }
        catch (Exception error) when (error is IOException or TimeoutException or UnauthorizedAccessException
                                          || error is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            Disconnect();
            return FrameCapture.Unavailable($"Managed frame source unavailable: {error.Message}");
        }
        catch (OperationCanceledException)
        {
            Disconnect();
            throw;
        }
    }

    private async Task<FrameCapture> CaptureAsync(CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(Timeout);
        if (_pipe is null)
        {
            _pipe = new NamedPipeClientStream(".", _pipeName, PipeDirection.InOut,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            await _pipe.ConnectAsync(deadline.Token).ConfigureAwait(false);
            _sequence = 0;
        }
        await _pipe.WriteAsync("F"u8.ToArray(), deadline.Token).ConfigureAwait(false);
        var header = new byte[16];
        await _pipe.ReadExactlyAsync(header, deadline.Token).ConfigureAwait(false);
        if (!header.AsSpan(0, 4).SequenceEqual("S23F"u8) || BitConverter.ToInt32(header, 4) != FrameBytes)
            throw new IOException("Malformed frame header.");
        var rgb = new byte[FrameBytes];
        await _pipe.ReadExactlyAsync(rgb, deadline.Token).ConfigureAwait(false);

        var sequence = BitConverter.ToUInt64(header, 8);
        var now = DateTimeOffset.UtcNow;
        if (sequence == 0 || sequence < _sequence) throw new IOException("Frame sequence went backwards.");
        if (sequence > _sequence)
        {
            _sequence = sequence;
            _advancedAt = now;
        }
        else if (now - _advancedAt > StaleAfter)
        {
            return FrameCapture.Unavailable("Managed frame source is stale; the emulator stopped advancing.");
        }
        return new FrameCapture(new Frame(Width, Height, rgb, $"managed:{_pipeName}", now), null);
    }

    private void Disconnect()
    {
        _pipe?.Dispose();
        _pipe = null;
    }

    public void Dispose()
    {
        _disposed = true;
        Disconnect();
    }
}
