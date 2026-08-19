using System.Net;
using System.Runtime.InteropServices;

namespace NetAnalyzer.Agent.Interop;

[StructLayout(LayoutKind.Sequential)]
internal struct MIB_IFTABLE2
{
    public uint NumEntries;
    // Followed by MIB_IF_ROW2[] - we read these manually via pointer arithmetic
}

// MIB_IF_ROW2 is a large struct (~1352 bytes). We define the fields we need.
// We use explicit layout to pick the fields we care about.
[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct MIB_IF_ROW2
{
    public long InterfaceLuid;           // NET_LUID (union, 8 bytes)
    public uint InterfaceIndex;          // 4 bytes
    public Guid InterfaceGuid;           // 16 bytes
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 257)]
    public string Alias;                 // WCHAR[257] = 514 bytes
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 257)]
    public string Description;           // WCHAR[257] = 514 bytes
    public uint PhysicalAddressLength;   // 4 bytes
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
    public byte[] PhysicalAddress;       // 32 bytes
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
    public byte[] PermanentPhysicalAddress; // 32 bytes
    public uint Mtu;                     // 4 bytes
    public uint Type;                    // IFTYPE, 4 bytes
    public int TunnelType;               // TUNNEL_TYPE, 4 bytes
    public int MediaType;                // NDIS_MEDIUM, 4 bytes
    public int PhysicalMediumType;       // NDIS_PHYSICAL_MEDIUM, 4 bytes
    public int AccessType;               // NET_IF_ACCESS_TYPE, 4 bytes
    public int DirectionType;            // NET_IF_DIRECTION_TYPE, 4 bytes
    public byte InterfaceAndOperStatusFlags; // 1 byte  
    public byte Padding1;
    public byte Padding2;
    public byte Padding3;
    public int OperStatus;               // IF_OPER_STATUS, 4 bytes
    public int AdminStatus;              // NET_IF_ADMIN_STATUS, 4 bytes
    public int MediaConnectState;        // NET_IF_MEDIA_CONNECT_STATE, 4 bytes
    public Guid NetworkGuid;             // 16 bytes
    public int ConnectionType;           // NET_IF_CONNECTION_TYPE, 4 bytes
    public long TransmitLinkSpeed;       // ULONG64, 8 bytes
    public long ReceiveLinkSpeed;        // ULONG64, 8 bytes
    public ulong InOctets;               // ULONG64
    public ulong InUcastPkts;
    public ulong InNUcastPkts;
    public ulong InDiscards;
    public ulong InErrors;
    public ulong InUnknownProtos;
    public ulong InUcastOctets;
    public ulong InMulticastOctets;
    public ulong InBroadcastOctets;
    public ulong OutOctets;              // ULONG64 - this is what we need
    public ulong OutUcastPkts;
    public ulong OutNUcastPkts;
    public ulong OutDiscards;
    public ulong OutErrors;
    public ulong OutUcastOctets;
    public ulong OutMulticastOctets;
    public ulong OutBroadcastOctets;
    public ulong OutQLen;
}

[StructLayout(LayoutKind.Sequential)]
internal struct MIB_TCPROW_OWNER_PID
{
    public uint State;
    public uint LocalAddr;
    public uint LocalPort;  // Network byte order
    public uint RemoteAddr;
    public uint RemotePort; // Network byte order
    public uint OwningPid;
}

[StructLayout(LayoutKind.Sequential)]
internal struct MIB_UDPROW_OWNER_PID
{
    public uint LocalAddr;
    public uint LocalPort;  // Network byte order
    public uint OwningPid;
}

internal enum TcpState
{
    CLOSED = 1,
    LISTENING = 2,
    SYN_SENT = 3,
    SYN_RCVD = 4,
    ESTABLISHED = 5,
    FIN_WAIT1 = 6,
    FIN_WAIT2 = 7,
    CLOSE_WAIT = 8,
    CLOSING = 9,
    LAST_ACK = 10,
    TIME_WAIT = 11,
    DELETE_TCB = 12
}

internal static class NativeHelpers
{
    // Convert network byte order port to host byte order
    public static ushort ConvertPort(uint networkOrderPort)
    {
        return (ushort)IPAddress.NetworkToHostOrder((short)(networkOrderPort & 0xFFFF));
    }

    // Convert uint IP to string
    public static string ConvertIpAddress(uint addr)
    {
        return new IPAddress(addr).ToString();
    }
}
