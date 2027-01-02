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
    private Stream? _publicStream;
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

    public Stream Stream
    {
        get
        {
            lock (_resourceLock)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                return _publicStream ?? throw new InvalidOperationException("The connection is not open.");
            }
        }
    }

    internal NetworkStream TransportStream
    {
        get
        {
            lock (_resourceLock)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                return _stream ?? throw new InvalidOperationException("The connection is not open.");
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
                    _publicStream = new ConnectionStream(_stream);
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
            _publicStream = null;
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

    private sealed class ConnectionStream(Stream inner) : Stream
    {
        public override bool CanRead => inner.CanRead;
        public override bool CanSeek => false;
        public override bool CanWrite => inner.CanWrite;
        public override bool CanTimeout => inner.CanTimeout;
        public override long Length => throw new NotSupportedException();
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override int ReadTimeout
        {
            get => inner.ReadTimeout;
            set => inner.ReadTimeout = value;
        }

        public override int WriteTimeout
        {
            get => inner.WriteTimeout;
            set => inner.WriteTimeout = value;
        }

        public override void Flush() => inner.Flush();
        public override Task FlushAsync(CancellationToken cancellationToken) => inner.FlushAsync(cancellationToken);
        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);
        public override int Read(Span<byte> buffer) => inner.Read(buffer);
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            inner.ReadAsync(buffer, cancellationToken);
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            inner.ReadAsync(buffer, offset, count, cancellationToken);
        public override void Write(byte[] buffer, int offset, int count) => inner.Write(buffer, offset, count);
        public override void Write(ReadOnlySpan<byte> buffer) => inner.Write(buffer);
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) =>
            inner.WriteAsync(buffer, cancellationToken);
        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            inner.WriteAsync(buffer, offset, count, cancellationToken);
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                inner.Dispose();
            base.Dispose(disposing);
        }

        public override async ValueTask DisposeAsync()
        {
            await inner.DisposeAsync().ConfigureAwait(false);
            await base.DisposeAsync().ConfigureAwait(false);
        }
    }
}