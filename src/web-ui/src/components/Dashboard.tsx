import { Activity, ArrowDown, ArrowUp, Network, Wifi } from 'lucide-react';
import type { SystemSnapshot } from '../types/telemetry';
import { formatBytesPerSec } from '../lib/format';

interface DashboardProps {
  snapshot: SystemSnapshot;
}

export function Dashboard({ snapshot }: DashboardProps) {
  return (
    <div className="dashboard">
      <div className="stat-card">
        <div className="stat-icon download">
          <ArrowDown size={20} />
        </div>
        <div className="stat-content">
          <div className="stat-label">Download</div>
          <div className="stat-value">{formatBytesPerSec(snapshot.totalInRate)}</div>
        </div>
      </div>

      <div className="stat-card">
        <div className="stat-icon upload">
          <ArrowUp size={20} />
        </div>
        <div className="stat-content">
          <div className="stat-label">Upload</div>
          <div className="stat-value">{formatBytesPerSec(snapshot.totalOutRate)}</div>
        </div>
      </div>

      <div className="stat-card">
        <div className="stat-icon connections">
          <Network size={20} />
        </div>
        <div className="stat-content">
          <div className="stat-label">TCP Connections</div>
          <div className="stat-value">{snapshot.tcpCount.toLocaleString()}</div>
        </div>
      </div>

      <div className="stat-card">
        <div className="stat-icon endpoints">
          <Activity size={20} />
        </div>
        <div className="stat-content">
          <div className="stat-label">UDP Endpoints</div>
          <div className="stat-value">{snapshot.udpCount.toLocaleString()}</div>
        </div>
      </div>

      <div className="stat-card">
        <div className="stat-icon adapters">
          <Wifi size={20} />
        </div>
        <div className="stat-content">
          <div className="stat-label">Active Adapters</div>
          <div className="stat-value">{snapshot.adapters.length}</div>
        </div>
      </div>
    </div>
  );
}
