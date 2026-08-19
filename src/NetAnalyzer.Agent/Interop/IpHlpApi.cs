using System.Runtime.InteropServices;

namespace NetAnalyzer.Agent.Interop;

internal static class IpHlpApi
{
    [DllImport("iphlpapi.dll", SetLastError = true)]
    internal static extern int GetIfTable2(out IntPtr pIfTable);

    [DllImport("iphlpapi.dll", SetLastError = true)]
    internal static extern void FreeMibTable(IntPtr plpNetTable);

    [DllImport("iphlpapi.dll", SetLastError = true)]
    internal static extern int GetExtendedTcpTable(
        IntPtr pTcpTable,
        ref int pdwSize,
        [MarshalAs(UnmanagedType.Bool)] bool bOrder,
        int ulAf, // AF_INET = 2, AF_INET6 = 23
        TcpTableClass tableClass,
        int reserved = 0);

    [DllImport("iphlpapi.dll", SetLastError = true)]
    internal static extern int GetExtendedUdpTable(
        IntPtr pUdpTable,
        ref int pdwSize,
        [MarshalAs(UnmanagedType.Bool)] bool bOrder,
        int ulAf,
        UdpTableClass tableClass,
        int reserved = 0);

    internal const int AF_INET = 2;
    internal const int ERROR_INSUFFICIENT_BUFFER = 122;
    internal const int NO_ERROR = 0;
}

internal enum TcpTableClass
{
    TCP_TABLE_BASIC_LISTENER,
    TCP_TABLE_BASIC_CONNECTIONS,
    TCP_TABLE_BASIC_ALL,
    TCP_TABLE_OWNER_PID_LISTENER,
    TCP_TABLE_OWNER_PID_CONNECTIONS,
    TCP_TABLE_OWNER_PID_ALL,
    TCP_TABLE_OWNER_MODULE_LISTENER,
    TCP_TABLE_OWNER_MODULE_CONNECTIONS,
    TCP_TABLE_OWNER_MODULE_ALL
}

internal enum UdpTableClass
{
    UDP_TABLE_BASIC,
    UDP_TABLE_OWNER_PID,
    UDP_TABLE_OWNER_MODULE
}
