import type { AdapterSnapshot } from '../types/telemetry';
import { formatBytesPerSec, formatSpeed, formatPercent } from '../lib/format';

interface AdaptersPanelProps {
  adapters: AdapterSnapshot[];
}

export function AdaptersPanel({ adapters }: AdaptersPanelProps) {
  if (adapters.length === 0) {
    return <div className="empty-state">No active network adapters detected</div>;
  }

  return (
    <div className="adapters-panel">
      <h2 className="section-title">Network Adapters</h2>
      <div className="adapters-grid">
        {adapters.map((adapter) => (
          <div key={adapter.index} className="adapter-card">
            <div className="adapter-header">
              <span className="adapter-name" title={adapter.description}>{adapter.name}</span>
              <span className={`adapter-status ${adapter.operStatus.toLowerCase()}`}>
                {adapter.operStatus}
              </span>
            </div>
            <div className="adapter-metrics">
              <div className="metric-row">
                <span className="metric-label">↓ In</span>
                <span className="metric-value">{formatBytesPerSec(adapter.inRate)}</span>
                <div className="utilization-bar">
                  <div className="utilization-fill rx" style={{ width: `${Math.min(adapter.rxUtil, 100)}%` }} />
                </div>
                <span className="metric-pct">{formatPercent(adapter.rxUtil)}</span>
              </div>
              <div className="metric-row">
                <span className="metric-label">↑ Out</span>
                <span className="metric-value">{formatBytesPerSec(adapter.outRate)}</span>
                <div className="utilization-bar">
                  <div className="utilization-fill tx" style={{ width: `${Math.min(adapter.txUtil, 100)}%` }} />
                </div>
                <span className="metric-pct">{formatPercent(adapter.txUtil)}</span>
              </div>
              <div className="adapter-speed">
                Link: {formatSpeed(adapter.rxSpeed)} / {formatSpeed(adapter.txSpeed)}
              </div>
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}
