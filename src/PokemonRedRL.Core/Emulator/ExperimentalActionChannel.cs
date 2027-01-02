using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace PokemonRedRL.Core.Emulator;

// Diagnostics only: neither the process nor the peer's epoch is an attestation.
internal sealed class ExperimentalActionChannel : IDisposable
{
    private const int MaximumResponseBytes = 1024;
    private readonly Stream _input;
    private readonly Stream _output;
    private readonly ulong _epoch;
    private readonly TimeSpan _timeout;
    private readonly Action _invalidate;
    private readonly SemaphoreSlim _ownership = new(1, 1);
    private ulong _lastActionId;
    private ulong? _lastSettledFrame;
    private volatile bool _closed;

    internal ExperimentalActionChannel(Stream input, Stream output, ulong epoch, TimeSpan timeout, Action invalidate)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(invalidate);
        if (epoch == 0 || timeout < TimeSpan.FromMilliseconds(1) || timeout > TimeSpan.FromSeconds(5))
            throw new ArgumentOutOfRangeException(nameof(timeout));
        _input = input;
        _output = output;
        _epoch = epoch;
        _timeout = timeout;
        _invalidate = invalidate;
    }

    internal async Task<ExperimentalActionDiagnostic> SendAsync(
        ulong actionId, byte key, int frames, CancellationToken cancellationToken = default)
    {
        if (actionId == 0 || key == 0 || key > 128 || (key & (key - 1)) != 0 || frames is < 1 or > 60)
            throw new ArgumentException("Invalid diagnostic action.");
        using var deadline = new CancellationTokenSource(_timeout);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token);
        var elapsed = Stopwatch.StartNew();
        var acquired = false;
        var started = false;
        try
        {
            await _ownership.WaitAsync(linked.Token).ConfigureAwait(false);
            acquired = true;
            ObjectDisposedException.ThrowIf(_closed, this);
            if (actionId <= _lastActionId)
                throw new ArgumentException("Diagnostic action IDs must increase.", nameof(actionId));
            linked.Token.ThrowIfCancellationRequested();
            if (_lastSettledFrame is { } last && last > ulong.MaxValue - (ulong)frames - 1)
            {
                Invalidate();
                throw new InvalidDataException("Diagnostic frames cannot settle without overflow.");
            }
            var remaining = (int)Math.Floor((_timeout - elapsed.Elapsed).TotalMilliseconds);
            if (remaining < 1) throw new TimeoutException("Diagnostic action deadline expired.");
            var command = string.Create(CultureInfo.InvariantCulture, $"A {actionId} {key} {frames} {remaining}\n");
            _lastActionId = actionId;
            started = true;
            await _input.WriteAsync(Encoding.ASCII.GetBytes(command), linked.Token).ConfigureAwait(false);
            await _input.FlushAsync(linked.Token).ConfigureAwait(false);
            var response = await ReadLineAsync(_output, linked.Token).ConfigureAwait(false);
            var result = ExperimentalActionDiagnostic.Parse(response, _epoch, actionId);
            linked.Token.ThrowIfCancellationRequested();
            if (_lastSettledFrame is { } previous && result.ReleaseFrame != previous + (ulong)frames)
                throw new InvalidDataException("Diagnostic frame progression is inconsistent.");
            _lastSettledFrame = result.SettledFrame;
            return result;
        }
        catch (OperationCanceledException exception) when (deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            if (started) Invalidate();
            throw new TimeoutException("Diagnostic action deadline expired.", exception);
        }
        catch
        {
            if (started) Invalidate();
            throw;
        }
        finally
        {
            if (acquired) _ownership.Release();
        }
    }

    internal static async Task<string> ReadLineAsync(Stream stream, CancellationToken token)
    {
        var buffer = new byte[MaximumResponseBytes];
        var one = new byte[1];
        for (var used = 0; used < buffer.Length; ++used)
        {
            if (await stream.ReadAsync(one, token).ConfigureAwait(false) == 0)
                throw new EndOfStreamException("Diagnostic host closed before its response.");
            if (one[0] == '\n') return Encoding.ASCII.GetString(buffer, 0, used);
            if (one[0] == 13 || one[0] > 127)
                throw new InvalidDataException("Malformed diagnostic response.");
            buffer[used] = one[0];
        }
        throw new InvalidDataException("Diagnostic response exceeds its bound.");
    }

    private void Invalidate()
    {
        _closed = true;
        _invalidate();
    }

    public void Dispose() => _closed = true;
}
