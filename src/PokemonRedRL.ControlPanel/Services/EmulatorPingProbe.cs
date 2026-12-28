using PokemonRedRL.Core.Emulator;
using PokemonRedRL.Core.Helpers;

namespace PokemonRedRL.ControlPanel.Services;

/// <summary>
/// Probes a specific TCP port for a live mGBA bridge instance using the same
/// "ping\n" -&gt; "pong" handshake as <c>PokemonRedRL.Core.Helpers.NetworkConfigFactory</c>.
/// Unlike that factory, this probes one *known* port at a time (the port pre-assigned to a
/// manifest slot) rather than scanning a range — manual-attach mode requires the user to make
/// each mGBA instance listen on its slot's assigned port, so there is no ambiguity to resolve here.
/// </summary>
public interface IEmulatorPingProbe
{
    Task<bool> IsReadyAsync(int port, TimeSpan timeout);
}

public class EmulatorPingProbe : IEmulatorPingProbe
{
    public async Task<bool> IsReadyAsync(int port, TimeSpan timeout)
    {
        try
        {
            if (timeout <= TimeSpan.Zero) return false;
            using var cancellation = new CancellationTokenSource(
                timeout < TimeSpan.FromSeconds(5) ? timeout : TimeSpan.FromSeconds(5));
            var config = new NetworkConfig { Port = port, MaxRetries = 1 };
            using var connection = new ConnectionManager(config);
            return await new SocketProtocol(connection, config).SendCommandAsync("ping", cancellation.Token)
                .ConfigureAwait(false) == "pong";
        }
        catch
        {
            return false;
        }
    }
}
