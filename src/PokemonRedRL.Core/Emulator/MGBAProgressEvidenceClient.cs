using System.Buffers.Binary;
using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using PokemonRedRL.Core.Helpers;
using PokemonRedRL.Core.Interfaces;
using PokemonRedRL.DAL.Models;
using PokemonRedRL.Utils.Helpers;

namespace PokemonRedRL.Core.Emulator;

public sealed class MGBAProgressEvidenceClient : IProgressEvidenceClient
{
    private readonly SocketProtocol _protocol;
    private readonly ProgressEvidenceSerializer _serializer;
    private readonly string? _trustedBuildId;
    private readonly IProgressEvidenceRuntimeSession? _runtimeSession;
    private string? _lastSourceId;
    private ulong _lastGeneration;
    private ulong _lastSequence;

    public MGBAProgressEvidenceClient(SocketProtocol protocol, ProgressEvidenceSerializer serializer)
        : this(protocol, serializer, (string?)null)
    {
    }

    public MGBAProgressEvidenceClient(
        SocketProtocol protocol,
        ProgressEvidenceSerializer serializer,
        ProgressEvidenceRuntimeAttestor runtimeAttestor)
        : this(protocol, serializer, ProgressEvidenceRuntimeAttestor.ExpectedProducerBuildId,
            new ProgressEvidenceRuntimeSessionAdapter(runtimeAttestor))
    {
    }

    internal MGBAProgressEvidenceClient(
        SocketProtocol protocol, ProgressEvidenceSerializer serializer, string? trustedBuildId)
        : this(protocol, serializer, trustedBuildId, null)
    {
    }

    internal MGBAProgressEvidenceClient(
        SocketProtocol protocol,
        ProgressEvidenceSerializer serializer,
        string? trustedBuildId,
        IProgressEvidenceRuntimeSession? runtimeSession)
    {
        _protocol = protocol;
        _serializer = serializer;
        _trustedBuildId = trustedBuildId;
        _runtimeSession = runtimeSession;
    }

    public async Task<ProgressEvidenceResult> ReadProgressEvidenceAsync(CancellationToken cancellationToken = default)
    {
        string? requestId = null;
        var expectedSessionId = _runtimeSession?.SessionId;
        try
        {
            return await _protocol.ExchangeAsync(() =>
            {
                requestId = Guid.NewGuid().ToString("N");
                return JsonSerializer.Serialize(new
                {
                    version = 1,
                    request_id = requestId,
                    kind = "evidence",
                    payload = new
                    {
                        schema = ProgressEvidenceSerializer.SchemaId,
                        read_map_id = ProgressEvidenceCatalog.ReadMapId
                    }
                });
            }, response =>
            {
                ValidateRuntimeSession(expectedSessionId, requireAcceptedConnection: true);
                return ValidateResponse(response, requestId!);
            }, () => ValidateRuntimeSession(expectedSessionId, requireAcceptedConnection: false),
                cancellationToken).ConfigureAwait(false);
        }
        catch (ProgressEvidenceRuntimeAttestationException exception)
        {
            return new ProgressEvidenceResult(ProgressEvidenceOutcome.Unsupported, Reason: exception.Reason);
        }
    }

    private void ValidateRuntimeSession(Guid? expectedSessionId, bool requireAcceptedConnection)
    {
        if (_runtimeSession is null)
            return;
        if (expectedSessionId is null || _runtimeSession.SessionId != expectedSessionId)
            throw new ProgressEvidenceRuntimeAttestationException("lifecycle_unverified");

        var reason = _runtimeSession.Validate(_protocol.ConnectedClient, requireAcceptedConnection);
        if (reason is not null)
            throw new ProgressEvidenceRuntimeAttestationException(reason);
        if (_runtimeSession.SessionId != expectedSessionId)
            throw new ProgressEvidenceRuntimeAttestationException("lifecycle_unverified");
    }

    private ProgressEvidenceResult ValidateResponse(string response, string requestId)
    {
        var payload = _serializer.Deserialize(response, requestId);
        if (payload is ProgressEvidencePayload.Unavailable unavailable)
            return new ProgressEvidenceResult(ProgressEvidenceOutcome.Unavailable, Reason: unavailable.Reason);
        if (payload is ProgressEvidencePayload.Unsupported unsupported)
            return new ProgressEvidenceResult(ProgressEvidenceOutcome.Unsupported, Reason: unsupported.Reason);
        if (payload is not ProgressEvidencePayload.Valid valid)
            throw new InvalidDataException("The evidence response has an unsupported payload type.");

        var sample = valid.Sample;
        if (_trustedBuildId is null || sample.ProducerBuildId != _trustedBuildId)
            return new ProgressEvidenceResult(ProgressEvidenceOutcome.Unsupported, Reason: "unsupported_build");
        if (sample.ReadMapId != ProgressEvidenceCatalog.ReadMapId)
            return new ProgressEvidenceResult(ProgressEvidenceOutcome.Unsupported, Reason: "unsupported_read_map");
        if (sample.RomSize != ProgressEvidenceCatalog.RomSize
            || sample.RomSha256 != ProgressEvidenceCatalog.RomSha256)
            return new ProgressEvidenceResult(ProgressEvidenceOutcome.Unsupported, Reason: "unsupported_rom");

        var rejection = ClassifyRejection(sample);
        if (rejection is not null)
            return rejection;

        var continuity = ClassifyContinuity(sample);
        _lastSourceId = sample.SourceId;
        _lastGeneration = sample.Generation;
        _lastSequence = sample.Sequence;
        return new ProgressEvidenceResult(ProgressEvidenceOutcome.Available, sample, Continuity: continuity);
    }

    private ProgressEvidenceResult? ClassifyRejection(ProgressEvidenceSample sample)
    {
        if (_lastSourceId is null || sample.SourceId != _lastSourceId)
            return null;
        if (sample.Sequence == _lastSequence)
            return new ProgressEvidenceResult(ProgressEvidenceOutcome.Duplicate, Reason: "duplicate_sequence");
        if (sample.Sequence < _lastSequence || sample.Generation < _lastGeneration)
            return new ProgressEvidenceResult(ProgressEvidenceOutcome.Stale, Reason: "stale_sequence");
        return null;
    }

    private ProgressEvidenceContinuity ClassifyContinuity(ProgressEvidenceSample sample)
    {
        if (_lastSourceId is null)
            return ProgressEvidenceContinuity.Initial;
        if (sample.SourceId != _lastSourceId)
            return ProgressEvidenceContinuity.SourceChanged;
        if (sample.Generation > _lastGeneration)
            return ProgressEvidenceContinuity.GenerationChanged;
        return _lastSequence != ulong.MaxValue && sample.Sequence == _lastSequence + 1
            ? ProgressEvidenceContinuity.Continuous
            : ProgressEvidenceContinuity.SequenceGap;
    }
}

internal interface IProgressEvidenceRuntimeSession
{
    Guid SessionId { get; }
    string? Validate(TcpClient client, bool requireAcceptedConnection);
}

internal readonly record struct RuntimeProcessIdentity(
    int ProcessId,
    long StartTimeUtcTicks,
    string ExecutablePath,
    string ExecutableSha256);

public sealed class ProgressEvidenceRuntimeAttestor
{
    internal const string ExpectedProducerBuildId =
        "mgba-s10-evidence-v1+c65e8a3d4666b0ea68a01578232452f31b185332";
    internal const string ExpectedExecutableSha256 =
        "D2B39EF6F8B6D8990F1DA1209A629C35230417B3DCDC99F108EE7C3143753785";

    private const uint ErrorInsufficientBuffer = 122;
    private const uint AddressFamilyInterNetwork = 2;
    private const uint TcpTableOwnerPidAll = 5;
    internal const uint TcpStateListen = 2;
    internal const uint TcpStateEstablished = 5;
    private readonly NetworkConfig _config;
    private readonly Func<TcpClient, bool, int?> _ownerResolver;
    private readonly Func<int, RuntimeProcessIdentity?> _processResolver;
    private readonly Func<bool> _isWindows;
    private readonly string _expectedExecutableSha256;
    private readonly object _gate = new();
    private RuntimeProcessIdentity? _binding;
    private TcpClient? _boundClient;
    private Socket? _boundSocket;
    private string? _rejectionReason;

    public Guid SessionId { get; } = Guid.NewGuid();

    public ProgressEvidenceRuntimeAttestor(NetworkConfig config)
        : this(config, ResolveOwningProcessId, ReadProcessIdentity, ExpectedExecutableSha256,
            OperatingSystem.IsWindows)
    {
    }

    internal ProgressEvidenceRuntimeAttestor(
        NetworkConfig config,
        Func<TcpClient, bool, int?> ownerResolver,
        Func<int, RuntimeProcessIdentity?> processResolver,
        string expectedExecutableSha256,
        Func<bool>? isWindows = null)
    {
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _ownerResolver = ownerResolver ?? throw new ArgumentNullException(nameof(ownerResolver));
        _processResolver = processResolver ?? throw new ArgumentNullException(nameof(processResolver));
        _expectedExecutableSha256 = expectedExecutableSha256;
        _isWindows = isWindows ?? OperatingSystem.IsWindows;
    }

    internal string? Validate(TcpClient client, bool requireAcceptedConnection)
    {
        lock (_gate)
        {
            if (_rejectionReason is not null)
                return _rejectionReason;

            if (!_isWindows()
                || !IPAddress.TryParse(_config.Host, out var configuredAddress)
                || !configuredAddress.Equals(IPAddress.Loopback)
                || _config.Port is < 1 or > 65535)
                return Reject("lifecycle_unverified");

            if (client.Client.LocalEndPoint is not IPEndPoint local
                || client.Client.RemoteEndPoint is not IPEndPoint remote
                || !TryNormalizeIPv4Address(local.Address, out var localAddress)
                || !TryNormalizeIPv4Address(remote.Address, out var remoteAddress)
                || !IPAddress.IsLoopback(localAddress)
                || !IPAddress.IsLoopback(remoteAddress)
                || remote.Port != _config.Port)
                return Reject("lifecycle_unverified");

            var processId = _ownerResolver(client, requireAcceptedConnection);
            if (processId is null or <= 0)
                return Reject("lifecycle_unverified");

            var identity = _processResolver(processId.Value);
            if (identity is null
                || identity.Value.ProcessId != processId.Value
                || !Path.IsPathFullyQualified(identity.Value.ExecutablePath))
                return Reject("lifecycle_unverified");

            if (!string.Equals(identity.Value.ExecutableSha256, _expectedExecutableSha256,
                    StringComparison.OrdinalIgnoreCase))
                return Reject("unsupported_build");

            if (_binding is null)
            {
                if (requireAcceptedConnection)
                    return Reject("lifecycle_unverified");
                _binding = identity;
                _boundClient = client;
                _boundSocket = client.Client;
                return null;
            }

            var bound = _binding.Value;
            if (!ReferenceEquals(client, _boundClient)
                || !ReferenceEquals(client.Client, _boundSocket)
                || identity.Value.ProcessId != bound.ProcessId
                || identity.Value.StartTimeUtcTicks != bound.StartTimeUtcTicks
                || !string.Equals(identity.Value.ExecutablePath, bound.ExecutablePath,
                    StringComparison.OrdinalIgnoreCase)
                || !string.Equals(identity.Value.ExecutableSha256, bound.ExecutableSha256,
                    StringComparison.OrdinalIgnoreCase))
                return Reject("lifecycle_unverified");

            return null;
        }
    }

    private string Reject(string reason)
    {
        _rejectionReason = reason;
        _binding = null;
        _boundClient = null;
        _boundSocket = null;
        return reason;
    }

    internal static int? ResolveOwningProcessId(TcpClient client, bool requireAcceptedConnection)
    {
        if (client.Client.LocalEndPoint is not IPEndPoint clientLocal
            || client.Client.RemoteEndPoint is not IPEndPoint clientRemote)
            return null;

        var rows = ReadTcpRows();
        if (rows is null)
            return null;

        return ResolveOwnerFromRows(rows, clientLocal, clientRemote, requireAcceptedConnection);
    }

    internal static int? ResolveOwnerFromRows(
        IEnumerable<TcpOwnerRow> rows,
        IPEndPoint clientLocal,
        IPEndPoint clientRemote,
        bool requireAcceptedConnection)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (!TryNormalizeIPv4Address(clientLocal.Address, out var clientLocalAddress)
            || !TryNormalizeIPv4Address(clientRemote.Address, out var clientRemoteAddress)
            || !IPAddress.IsLoopback(clientLocalAddress)
            || !IPAddress.IsLoopback(clientRemoteAddress))
            return null;

        var matchingRows = rows.Where(row =>
        {
            if (!TryNormalizeIPv4Address(row.LocalAddress, out var rowLocalAddress))
                return false;

            if (requireAcceptedConnection)
            {
                return row.State == TcpStateEstablished
                    && TryNormalizeIPv4Address(row.RemoteAddress, out var rowRemoteAddress)
                    && rowLocalAddress.Equals(clientRemoteAddress)
                    && row.LocalPort == clientRemote.Port
                    && rowRemoteAddress.Equals(clientLocalAddress)
                    && row.RemotePort == clientLocal.Port;
            }

            return row.State == TcpStateListen
                && row.LocalPort == clientRemote.Port
                && (rowLocalAddress.Equals(IPAddress.Any) || rowLocalAddress.Equals(clientRemoteAddress));
        }).Select(row => row.ProcessId).Distinct().ToArray();

        return matchingRows.Length == 1 && matchingRows[0] > 0 ? matchingRows[0] : null;
    }

    internal static bool TryNormalizeIPv4Address(IPAddress address, out IPAddress normalizedAddress)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            normalizedAddress = address;
            return true;
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6 && address.IsIPv4MappedToIPv6)
        {
            normalizedAddress = address.MapToIPv4();
            return true;
        }

        normalizedAddress = IPAddress.None;
        return false;
    }

    internal static RuntimeProcessIdentity? ReadProcessIdentity(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            var startTimeUtcTicks = process.StartTime.ToUniversalTime().Ticks;
            var executablePath = process.MainModule?.FileName;
            if (string.IsNullOrWhiteSpace(executablePath))
                return null;

            using var executable = File.OpenRead(executablePath);
            var hash = Convert.ToHexString(SHA256.HashData(executable));
            if (process.HasExited)
                return null;
            return new RuntimeProcessIdentity(
                process.Id,
                startTimeUtcTicks,
                Path.GetFullPath(executablePath),
                hash);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException
                                          or Win32Exception or IOException or UnauthorizedAccessException
                                          or NotSupportedException)
        {
            return null;
        }
    }

    private static TcpOwnerRow[]? ReadTcpRows()
    {
        for (var attempt = 0; attempt < 2; attempt++)
        {
            uint size = 0;
            var result = GetExtendedTcpTable(IntPtr.Zero, ref size, true, AddressFamilyInterNetwork,
                TcpTableOwnerPidAll, 0);
            if (result != ErrorInsufficientBuffer && result != 0 || size < sizeof(uint))
                return null;

            var buffer = Marshal.AllocHGlobal(checked((int)size));
            try
            {
                result = GetExtendedTcpTable(buffer, ref size, true, AddressFamilyInterNetwork,
                    TcpTableOwnerPidAll, 0);
                if (result == ErrorInsufficientBuffer)
                    continue;
                if (result != 0 || size < sizeof(uint))
                    return null;

                var count = unchecked((uint)Marshal.ReadInt32(buffer));
                var rowSize = Marshal.SizeOf<MibTcpRowOwnerPid>();
                if (count > (size - sizeof(uint)) / rowSize)
                    return null;

                var rows = new TcpOwnerRow[checked((int)count)];
                for (var index = 0; index < rows.Length; index++)
                {
                    var offset = IntPtr.Add(buffer, sizeof(uint) + checked(index * rowSize));
                    var row = Marshal.PtrToStructure<MibTcpRowOwnerPid>(offset);
                    rows[index] = new TcpOwnerRow(
                        row.State,
                        new IPAddress(BitConverter.GetBytes(row.LocalAddress)),
                        DecodePort(row.LocalPort),
                        new IPAddress(BitConverter.GetBytes(row.RemoteAddress)),
                        DecodePort(row.RemotePort),
                        checked((int)row.OwningProcessId));
                }
                return rows;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
        return null;
    }

    private static int DecodePort(uint port) =>
        BinaryPrimitives.ReverseEndianness(unchecked((ushort)(port & 0xFFFF)));

    [DllImport("iphlpapi.dll", SetLastError = false)]
    private static extern uint GetExtendedTcpTable(
        IntPtr tcpTable,
        ref uint size,
        [MarshalAs(UnmanagedType.Bool)] bool order,
        uint addressFamily,
        uint tableClass,
        uint reserved);

    [StructLayout(LayoutKind.Sequential)]
    private struct MibTcpRowOwnerPid
    {
        public uint State;
        public uint LocalAddress;
        public uint LocalPort;
        public uint RemoteAddress;
        public uint RemotePort;
        public uint OwningProcessId;
    }

    internal readonly record struct TcpOwnerRow(
        uint State,
        IPAddress LocalAddress,
        int LocalPort,
        IPAddress RemoteAddress,
        int RemotePort,
        int ProcessId);
}

internal sealed class ProgressEvidenceRuntimeSessionAdapter(ProgressEvidenceRuntimeAttestor attestor)
    : IProgressEvidenceRuntimeSession
{
    public Guid SessionId => attestor.SessionId;
    public string? Validate(TcpClient client, bool requireAcceptedConnection) =>
        attestor.Validate(client, requireAcceptedConnection);
}

internal sealed class ProgressEvidenceRuntimeAttestationException(string reason) : Exception(reason)
{
    public string Reason { get; } = reason;
}

public sealed class EnvironmentProgressEvidenceConsumer
{
    private readonly IProgressEvidenceClient _client;

    public EnvironmentProgressEvidenceConsumer(IProgressEvidenceClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    public Task<ProgressEvidenceResult> ReadAsync(CancellationToken cancellationToken = default) =>
        _client.ReadProgressEvidenceAsync(cancellationToken);
}

internal static class ProgressEvidenceCatalog
{
    public const string ReadMapId =
        "pret-pokered-red-171e2c204f9c1ff8e577ca387a4bbb009e130843-v1";
    public const int RomSize = 1_048_576;
    public const string RomSha256 =
        "5ca7ba01642a3b27b0cc0b5349b52792795b62d3ed977e98a09390659af96b7b";
}

internal enum PokemonRedBadge
{
    Boulder,
    Cascade,
    Thunder,
    Rainbow,
    Soul,
    Marsh,
    Volcano,
    Earth
}

internal static class BadgeMaskDecoder
{
    public static PokemonRedBadge[] Decode(byte mask)
    {
        var badges = new List<PokemonRedBadge>(8);
        if ((mask & (1 << 0)) != 0) badges.Add(PokemonRedBadge.Boulder);
        if ((mask & (1 << 1)) != 0) badges.Add(PokemonRedBadge.Cascade);
        if ((mask & (1 << 2)) != 0) badges.Add(PokemonRedBadge.Thunder);
        if ((mask & (1 << 3)) != 0) badges.Add(PokemonRedBadge.Rainbow);
        if ((mask & (1 << 4)) != 0) badges.Add(PokemonRedBadge.Soul);
        if ((mask & (1 << 5)) != 0) badges.Add(PokemonRedBadge.Marsh);
        if ((mask & (1 << 6)) != 0) badges.Add(PokemonRedBadge.Volcano);
        if ((mask & (1 << 7)) != 0) badges.Add(PokemonRedBadge.Earth);
        return badges.ToArray();
    }
}
