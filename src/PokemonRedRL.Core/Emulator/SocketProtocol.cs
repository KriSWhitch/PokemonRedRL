using System.Buffers;
using System.Net.Sockets;
using System.Text;
using PokemonRedRL.Core.Helpers;

namespace PokemonRedRL.Core.Emulator;

public class SocketProtocol
{
    public const int MaximumCommandBytes = 1024;
    public const int MaximumResponseBytes = 65536;
    private static readonly UTF8Encoding WireEncoding = new(false, true);
    private readonly ConnectionManager _connection;
    private readonly NetworkConfig _config;
    private readonly Func<NetworkStream, ReadOnlyMemory<byte>, CancellationToken, ValueTask> _write;
    internal TcpClient ConnectedClient => _connection.ConnectedClient;

    public SocketProtocol(ConnectionManager connection, NetworkConfig config)
        : this(connection, config, static (stream, bytes, token) => stream.WriteAsync(bytes, token))
    {
    }

    internal SocketProtocol(ConnectionManager connection, NetworkConfig config,
        Func<NetworkStream, ReadOnlyMemory<byte>, CancellationToken, ValueTask> write)
    {
        _connection = connection;
        _config = config;
        _write = write;
    }

    public string SendCommand(string command) => SendCommandAsync(command).GetAwaiter().GetResult();

    public Task<string> SendCommandAsync(string command, CancellationToken cancellationToken = default) =>
        ExchangeAsync(() => command, static response => response, null, cancellationToken);

    internal async Task<T> ExchangeAsync<T>(Func<string> createCommand, Func<string, T> validateResponse,
        Action? beforeWrite, CancellationToken cancellationToken)
    {
        using var timeout = _connection.CreateTimeout(_config.TimeoutMs);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken, timeout.Token, _connection.LifetimeToken);
        var ownsConnection = false;
        try
        {
            cancellation.Token.ThrowIfCancellationRequested();
            var command = createCommand();
            ArgumentException.ThrowIfNullOrEmpty(command);
            if (command.Length >= MaximumCommandBytes || command.Contains('\n') || command.Contains('\r'))
                throw new ArgumentException("The command must fit one bounded LF-terminated line.", nameof(command));

            var commandBytes = WireEncoding.GetBytes(command + "\n");
            if (commandBytes.Length > MaximumCommandBytes)
                throw new ArgumentException("The encoded command exceeds the byte limit.", nameof(command));

            await _connection.Ownership.WaitAsync(cancellation.Token).ConfigureAwait(false);
            ownsConnection = true;
            await _connection.EnsureConnectedAsync(cancellation.Token).ConfigureAwait(false);
            var stream = _connection.TransportStream;
            if (stream.DataAvailable)
                throw new InvalidDataException("Unsolicited bytes preceded the request.");

            cancellation.Token.ThrowIfCancellationRequested();
            beforeWrite?.Invoke();
            await _write(stream, commandBytes, cancellation.Token).ConfigureAwait(false);
            var response = await ReadLineAsync(stream, cancellation.Token).ConfigureAwait(false);
            var result = validateResponse(response);
            cancellation.Token.ThrowIfCancellationRequested();
            return result;
        }
        catch (OperationCanceledException exception) when (timeout.IsCancellationRequested &&
            !cancellationToken.IsCancellationRequested && !_connection.LifetimeToken.IsCancellationRequested)
        {
            if (ownsConnection) _connection.Invalidate();
            throw new TimeoutException("The whole-operation deadline expired.", exception);
        }
        catch
        {
            if (ownsConnection) _connection.Invalidate();
            throw;
        }
        finally
        {
            if (ownsConnection) _connection.Ownership.Release();
        }
    }

    internal static async Task<string> ReadLineAsync(Stream stream, CancellationToken cancellationToken)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(MaximumResponseBytes);
        try
        {
            var used = 0;
            while (used < MaximumResponseBytes)
            {
                var count = await stream.ReadAsync(buffer.AsMemory(used, MaximumResponseBytes - used), cancellationToken)
                    .ConfigureAwait(false);
                if (count == 0) throw new EndOfStreamException("The peer closed before a complete response line.");

                var newline = Array.IndexOf(buffer, (byte)'\n', used, count);
                used += count;
                if (newline < 0) continue;
                if (newline != used - 1 || Array.IndexOf(buffer, (byte)'\r', 0, newline) >= 0)
                    throw new InvalidDataException("The response contains extra or malformed framing bytes.");

                try
                {
                    return WireEncoding.GetString(buffer, 0, newline);
                }
                catch (DecoderFallbackException exception)
                {
                    throw new InvalidDataException("The response is not valid UTF-8.", exception);
                }
            }
            throw new InvalidDataException("The response exceeds the LF-inclusive byte limit.");
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }
}