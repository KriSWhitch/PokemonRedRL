using System.Net.Sockets;
using PokemonRedRL.Core.Helpers;

namespace PokemonRedRL.Core.Emulator;

public class ConnectionManager : IDisposable
{
    private readonly NetworkConfig _config;
    private readonly TimeProvider _timeProvider;
    private readonly object _resourceLock = new();
    private readonly CancellationTokenSource _lifetime = new();
    private readonly CancellationToken _lifetimeToken;
    private TcpClient? _client;
    private NetworkStream? _stream;
    private bool _disposed;

    internal SemaphoreSlim Ownership { get; } = new(1, 1);
    internal CancellationToken LifetimeToken => _lifetimeToken;
    internal TcpClient ConnectedClient
    {
        get
        {
            lock (_resourceLock)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                return _client ?? throw new InvalidOperationException("The connection is not open.");
            }
        }
    }

    public NetworkStream Stream
    {
        get
        {
            lock (_resourceLock)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                return _stream ?? throw new InvalidOperationException("The connection is not open.");
            }
        }
        set
        {
            lock (_resourceLock)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                _stream = value;
            }
        }
    }

    public ConnectionManager(NetworkConfig config, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(config.TimeoutMs);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(config.MaxRetries);
        ArgumentOutOfRangeException.ThrowIfNegative(config.RetryDelayMs);
        _config = config;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _lifetimeToken = _lifetime.Token;
    }

    internal CancellationTokenSource CreateTimeout(int timeoutMs) =>
        new(TimeSpan.FromMilliseconds(Math.Min(timeoutMs, 5000)), _timeProvider);

    public void EnsureConnected() => ConnectAsync().GetAwaiter().GetResult();

    private async Task ConnectAsync()
    {
        using var timeout = CreateTimeout(_config.TimeoutMs);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token, LifetimeToken);
        var ownsConnection = false;
        try
        {
            await Ownership.WaitAsync(cancellation.Token).ConfigureAwait(false);
            ownsConnection = true;
            await EnsureConnectedAsync(cancellation.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException exception) when (timeout.IsCancellationRequested && !LifetimeToken.IsCancellationRequested)
        {
            if (ownsConnection) Invalidate();
            throw new TimeoutException("The connection deadline expired.", exception);
        }
        catch
        {
            if (ownsConnection) Invalidate();
            throw;
        }
        finally
        {
            if (ownsConnection) Ownership.Release();
        }
    }

    internal async Task EnsureConnectedAsync(CancellationToken cancellationToken)
    {
        lock (_resourceLock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_client?.Connected == true && _stream is not null) return;
        }

        Invalidate();
        for (var attempt = 0; attempt < _config.MaxRetries; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            TcpClient? candidate = new();
            try
            {
                await candidate.ConnectAsync(_config.Host, _config.Port, cancellationToken).ConfigureAwait(false);
                lock (_resourceLock)
                {
                    ObjectDisposedException.ThrowIf(_disposed, this);
                    cancellationToken.ThrowIfCancellationRequested();
                    _stream = candidate.GetStream();
                    _client = candidate;
                    candidate = null;
                }
                return;
            }
            catch (SocketException) when (attempt + 1 < _config.MaxRetries)
            {
            }
            finally
            {
                candidate?.Dispose();
            }

            await Task.Delay(TimeSpan.FromMilliseconds(_config.RetryDelayMs), _timeProvider, cancellationToken)
                .ConfigureAwait(false);
        }
    }

    internal void Invalidate()
    {
        lock (_resourceLock)
        {
            _stream?.Dispose();
            _client?.Dispose();
            _stream = null;
            _client = null;
        }
    }

    public void Dispose()
    {
        lock (_resourceLock)
        {
            if (_disposed) return;
            _disposed = true;
        }
        _lifetime.Cancel();
        Invalidate();
        _lifetime.Dispose();
    }
}