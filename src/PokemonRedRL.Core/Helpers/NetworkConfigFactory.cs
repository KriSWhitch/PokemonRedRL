using PokemonRedRL.Core.Emulator;

namespace PokemonRedRL.Core.Helpers;

public class NetworkConfigFactory
{
    private readonly int _basePort;
    private readonly int _maxAttempts;
    private readonly string _host;
    private int _currentPort;
    private readonly object _portLock = new();

    public NetworkConfigFactory(string host = "127.0.0.1", int basePort = 12345, int maxAttempts = 60)
    {
        _host = host;
        _basePort = basePort;
        _maxAttempts = maxAttempts;
        _currentPort = basePort - 1;
    }

    public NetworkConfig Create()
    {
        lock (_portLock)
        {
            int attempts = 0;
            while (attempts++ < _maxAttempts)
            {
                _currentPort = (_currentPort + 1) % (_basePort + _maxAttempts);
                if (IsEmulatorReady(_currentPort))
                {
                    return new NetworkConfig
                    {
                        Host = _host,
                        Port = _currentPort,
                        TimeoutMs = 5000,
                        MaxRetries = 5
                    };
                }
            }
            throw new InvalidOperationException($"No active mGBA instances found in range {_basePort}-{_currentPort}");
        }
    }

    private bool IsEmulatorReady(int port)
    {
        try
        {
            var config = new NetworkConfig
            {
                Host = _host,
                Port = port,
                TimeoutMs = 500,
                MaxRetries = 1,
                RetryDelayMs = 0
            };
            using var connection = new ConnectionManager(config);
            return new SocketProtocol(connection, config).SendCommand("ping") == "pong";
        }
        catch
        {
            return false;
        }
    }
}