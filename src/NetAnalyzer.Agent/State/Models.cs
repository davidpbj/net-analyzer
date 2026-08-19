using System.Text.Json.Serialization;

namespace NetAnalyzer.Agent.State;

public sealed class AdapterSnapshot
{
    [JsonPropertyName("index")]
    public uint InterfaceIndex { get; set; }
    
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";
    
    [JsonPropertyName("description")]
    public string Description { get; set; } = "";
    
    [JsonPropertyName("operStatus")]
    public string OperStatus { get; set; } = "Unknown";
    
    [JsonPropertyName("inBytes")]
    public ulong InOctets { get; set; }
    
    [JsonPropertyName("outBytes")]
    public ulong OutOctets { get; set; }
    
    [JsonPropertyName("inRate")]
    public double InBytesPerSec { get; set; }
    
    [JsonPropertyName("outRate")]
    public double OutBytesPerSec { get; set; }
    
    [JsonPropertyName("txSpeed")]
    public long TransmitLinkSpeed { get; set; }
    
    [JsonPropertyName("rxSpeed")]
    public long ReceiveLinkSpeed { get; set; }
    
    [JsonPropertyName("txUtil")]
    public double TransmitUtilization { get; set; }
    
    [JsonPropertyName("rxUtil")]
    public double ReceiveUtilization { get; set; }
}

public sealed class ConnectionSnapshot
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";
    
    [JsonPropertyName("protocol")]
    public string Protocol { get; set; } = "TCP";
    
    [JsonPropertyName("localAddr")]
    public string LocalAddress { get; set; } = "";
    
    [JsonPropertyName("localPort")]
    public ushort LocalPort { get; set; }
    
    [JsonPropertyName("remoteAddr")]
    public string RemoteAddress { get; set; } = "";
    
    [JsonPropertyName("remotePort")]
    public ushort RemotePort { get; set; }
    
    [JsonPropertyName("state")]
    public string State { get; set; } = "";
    
    [JsonPropertyName("pid")]
    public uint Pid { get; set; }
    
    [JsonPropertyName("processName")]
    public string ProcessName { get; set; } = "";
    
    [JsonPropertyName("processPath")]
    public string ProcessPath { get; set; } = "";
    
    [JsonPropertyName("direction")]
    public string Direction { get; set; } = "Unknown"; // "Inbound", "Outbound", "Unknown"
    
    [JsonPropertyName("bytesSent")]
    public long BytesSent { get; set; }
    
    [JsonPropertyName("bytesRecv")]
    public long BytesReceived { get; set; }
}

public sealed class ThroughputSample
{
    [JsonPropertyName("t")]
    public long Timestamp { get; set; }
    
    [JsonPropertyName("inRate")]
    public double InBytesPerSec { get; set; }
    
    [JsonPropertyName("outRate")]
    public double OutBytesPerSec { get; set; }
}

public sealed class ProcessTrafficSummary
{
    [JsonPropertyName("processName")]
    public string ProcessName { get; set; } = "";
    
    [JsonPropertyName("pid")]
    public uint Pid { get; set; }
    
    [JsonPropertyName("connectionCount")]
    public int ConnectionCount { get; set; }
    
    [JsonPropertyName("bytesSent")]
    public long BytesSent { get; set; }
    
    [JsonPropertyName("bytesRecv")]
    public long BytesReceived { get; set; }
}

public sealed class SystemSnapshot
{
    [JsonPropertyName("timestamp")]
    public long Timestamp { get; set; }
    
    [JsonPropertyName("adapters")]
    public List<AdapterSnapshot> Adapters { get; set; } = [];
    
    [JsonPropertyName("connections")]
    public List<ConnectionSnapshot> Connections { get; set; } = [];
    
    [JsonPropertyName("totalInRate")]
    public double TotalInBytesPerSec { get; set; }
    
    [JsonPropertyName("totalOutRate")]
    public double TotalOutBytesPerSec { get; set; }
    
    [JsonPropertyName("tcpCount")]
    public int TcpConnectionCount { get; set; }
    
    [JsonPropertyName("udpCount")]
    public int UdpEndpointCount { get; set; }
    
    [JsonPropertyName("throughputHistory")]
    public List<ThroughputSample> ThroughputHistory { get; set; } = [];
    
    [JsonPropertyName("processSummaries")]
    public List<ProcessTrafficSummary> ProcessSummaries { get; set; } = [];
    
    [JsonPropertyName("isElevated")]
    public bool IsElevated { get; set; }
    
    [JsonPropertyName("etwActive")]
    public bool EtwActive { get; set; }
}
