using System.Buffers.Binary;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace PokemonRedRL.ControlPanel.Services;

/// <summary>Job object that terminates the hosts when the ControlPanel process goes away.</summary>
internal static class ManagedProcessGuard
{
    private const uint KillOnJobClose = 0x2000;
    private const int ExtendedLimitInformation = 9;
    private const int TcpTableOwnerPidListener = 3;
    private const uint AddressFamilyInterNetwork = 2;
    private const uint AddressFamilyInterNetworkV6 = 23;

    private static readonly Lazy<SafeFileHandle> Job = new(CreateJob);

    public static void Assign(Process process)
    {
        if (!AssignProcessToJobObject(Job.Value, process.SafeHandle))
            throw new Win32Exception(Marshal.GetLastPInvokeError(), "Cannot take ownership of the host process.");
    }

    private static SafeFileHandle CreateJob()
    {
        var job = CreateJobObject(IntPtr.Zero, null);
        var limits = new ExtendedLimits { Basic = { LimitFlags = KillOnJobClose } };
        if (job.IsInvalid || !SetInformationJobObject(job, ExtendedLimitInformation, ref limits,
                (uint)Marshal.SizeOf<ExtendedLimits>()))
            throw new Win32Exception(Marshal.GetLastPInvokeError(), "Cannot create the host job object.");
        return job;
    }

    /// <summary>Process IDs of every IPv4 or IPv6 listener on the port; null if the table is unavailable.</summary>
    public static IReadOnlyList<int>? ListenerOwners(int port)
    {
        // Row layouts: MIB_TCPROW_OWNER_PID (port +8, pid +20); MIB_TCP6ROW_OWNER_PID (port +20, pid +52).
        var v4 = ReadOwners(port, AddressFamilyInterNetwork, 24, 8, 20);
        var v6 = ReadOwners(port, AddressFamilyInterNetworkV6, 56, 20, 52);
        return v4 is null || v6 is null ? null : [.. v4, .. v6];
    }

    private static List<int>? ReadOwners(int port, uint family, int rowSize, int portOffset, int processOffset)
    {
        for (var attempt = 0; attempt < 4; attempt++)
        {
            uint size = 0;
            _ = GetExtendedTcpTable(IntPtr.Zero, ref size, false, family, TcpTableOwnerPidListener, 0);
            if (size < sizeof(uint)) return null;
            var buffer = Marshal.AllocHGlobal(checked((int)size));
            try
            {
                if (GetExtendedTcpTable(buffer, ref size, false, family, TcpTableOwnerPidListener, 0) != 0)
                    continue;
                var count = Marshal.ReadInt32(buffer);
                if (count < 0 || count > (size - sizeof(uint)) / rowSize) return null;
                var owners = new List<int>();
                for (var index = 0; index < count; index++)
                {
                    var row = IntPtr.Add(buffer, sizeof(uint) + index * rowSize);
                    var rowPort = BinaryPrimitives.ReverseEndianness(unchecked((ushort)Marshal.ReadInt32(row, portOffset)));
                    if (rowPort == port) owners.Add(Marshal.ReadInt32(row, processOffset));
                }
                return owners;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
        return null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BasicLimits
    {
        public long PerProcessUserTimeLimit;
        public long PerJobUserTimeLimit;
        public uint LimitFlags;
        public nuint MinimumWorkingSetSize;
        public nuint MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public nuint Affinity;
        public uint PriorityClass;
        public uint SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ExtendedLimits
    {
        public BasicLimits Basic;
        public ulong ReadOperations, WriteOperations, OtherOperations, ReadTransfers, WriteTransfers, OtherTransfers;
        public nuint ProcessMemoryLimit;
        public nuint JobMemoryLimit;
        public nuint PeakProcessMemoryUsed;
        public nuint PeakJobMemoryUsed;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateJobObject(IntPtr attributes, string? name);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetInformationJobObject(SafeFileHandle job, int informationClass,
        ref ExtendedLimits information, uint length);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AssignProcessToJobObject(SafeFileHandle job, SafeProcessHandle process);

    [DllImport("iphlpapi.dll")]
    private static extern uint GetExtendedTcpTable(IntPtr table, ref uint size,
        [MarshalAs(UnmanagedType.Bool)] bool order, uint addressFamily, int tableClass, uint reserved);
}
