export interface AdapterSnapshot {
  index: number;
  name: string;
  description: string;
  operStatus: string;
  inBytes: number;
  outBytes: number;
  inRate: number;
  outRate: number;
  txSpeed: number;
  rxSpeed: number;
  txUtil: number;
  rxUtil: number;
}

export interface ConnectionSnapshot {
  id: string;
  protocol: string;
  localAddr: string;
  localPort: number;
  remoteAddr: string;
  remotePort: number;
  state: string;
  pid: number;
  processName: string;
  processPath: string;
  direction: string; // "Inbound", "Outbound", "Listening", "Unknown"
  bytesSent: number;
  bytesRecv: number;
}

export interface ThroughputSample {
  t: number;
  inRate: number;
  outRate: number;
}

export interface ProcessTrafficSummary {
  processName: string;
  pid: number;
  connectionCount: number;
  bytesSent: number;
  bytesRecv: number;
}

export interface SystemSnapshot {
  timestamp: number;
  adapters: AdapterSnapshot[];
  connections: ConnectionSnapshot[];
  totalInRate: number;
  totalOutRate: number;
  tcpCount: number;
  udpCount: number;
  throughputHistory: ThroughputSample[];
  processSummaries: ProcessTrafficSummary[];
  isElevated: boolean;
  etwActive: boolean;
}

export interface IpInfo {
  ip: string;
  hostname: string;
  country: string;
  countryCode: string;
  city: string;
  region: string;
  isp: string;
  org: string;
  asNumber: string;
  lat: number;
  lon: number;
  timezone: string;
  isPrivate: boolean;
}
