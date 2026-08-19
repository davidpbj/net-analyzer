import { useEffect, useState } from 'react';
import { X, Globe, Server, MapPin, Building2, Wifi, Clock, ExternalLink } from 'lucide-react';
import type { ConnectionSnapshot, IpInfo } from '../types/telemetry';
import { formatBytes } from '../lib/format';

interface ConnectionDetailModalProps {
  connection: ConnectionSnapshot | null;
  onClose: () => void;
}

function countryFlag(code: string): string {
  if (!code || code.length !== 2) return '🌐';
  return code
    .toUpperCase()
    .split('')
    .map(c => String.fromCodePoint(0x1F1E6 - 65 + c.charCodeAt(0)))
    .join('');
}

export function ConnectionDetailModal({ connection, onClose }: ConnectionDetailModalProps) {
  const [ipInfo, setIpInfo] = useState<IpInfo | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!connection) {
      setIpInfo(null);
      return;
    }

    const remoteIp = connection.remoteAddr;
    if (!remoteIp || remoteIp === '0.0.0.0' || remoteIp === '*' || remoteIp === '::') {
      setIpInfo(null);
      return;
    }

    setLoading(true);
    setError(null);

    fetch(`/api/ip-info/${encodeURIComponent(remoteIp)}`)
      .then(res => {
        if (!res.ok) throw new Error(`HTTP ${res.status}`);
        return res.json();
      })
      .then((data: IpInfo) => {
        setIpInfo(data);
        setLoading(false);
      })
      .catch(err => {
        setError(err.message);
        setLoading(false);
      });
  }, [connection?.remoteAddr]);

  if (!connection) return null;

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal-panel" onClick={e => e.stopPropagation()}>
        <div className="modal-header">
          <h3>Connection Details</h3>
          <button className="modal-close" onClick={onClose}>
            <X size={18} />
          </button>
        </div>

        <div className="modal-body">
          {/* Connection Info */}
          <div className="detail-section">
            <h4 className="detail-section-title">Connection</h4>
            <div className="detail-grid">
              <div className="detail-row">
                <span className="detail-label">Process</span>
                <span className="detail-value">{connection.processName} (PID: {connection.pid})</span>
              </div>
              {connection.processPath && (
                <div className="detail-row">
                  <span className="detail-label">Path</span>
                  <span className="detail-value detail-path">{connection.processPath}</span>
                </div>
              )}
              <div className="detail-row">
                <span className="detail-label">Protocol</span>
                <span className="detail-value">
                  <span className={`protocol-badge ${connection.protocol.toLowerCase()}`}>{connection.protocol}</span>
                </span>
              </div>
              <div className="detail-row">
                <span className="detail-label">Local</span>
                <span className="detail-value mono">{connection.localAddr}:{connection.localPort}</span>
              </div>
              <div className="detail-row">
                <span className="detail-label">Remote</span>
                <span className="detail-value mono">{connection.remoteAddr}:{connection.remotePort}</span>
              </div>
              <div className="detail-row">
                <span className="detail-label">State</span>
                <span className="detail-value">
                  <span className={`state-badge ${connection.state.toLowerCase()}`}>{connection.state}</span>
                </span>
              </div>
              <div className="detail-row">
                <span className="detail-label">Direction</span>
                <span className="detail-value">
                  <span className={`direction-badge ${connection.direction.toLowerCase()}`}>{connection.direction}</span>
                </span>
              </div>
              <div className="detail-row">
                <span className="detail-label">Sent</span>
                <span className="detail-value mono">{formatBytes(connection.bytesSent)}</span>
              </div>
              <div className="detail-row">
                <span className="detail-label">Received</span>
                <span className="detail-value mono">{formatBytes(connection.bytesRecv)}</span>
              </div>
            </div>
          </div>

          {/* IP Info */}
          <div className="detail-section">
            <h4 className="detail-section-title">
              <Globe size={14} /> Remote IP Intelligence
            </h4>
            {loading && <div className="detail-loading">Looking up {connection.remoteAddr}...</div>}
            {error && <div className="detail-error">Lookup failed: {error}</div>}
            {ipInfo && (
              <div className="detail-grid">
                {ipInfo.isPrivate ? (
                  <div className="detail-row">
                    <span className="detail-label">Network</span>
                    <span className="detail-value">🏠 Private / Local Network</span>
                  </div>
                ) : (
                  <>
                    {ipInfo.hostname && (
                      <div className="detail-row">
                        <span className="detail-label"><Server size={12} /> Hostname</span>
                        <span className="detail-value">{ipInfo.hostname}</span>
                      </div>
                    )}
                    {ipInfo.org && (
                      <div className="detail-row">
                        <span className="detail-label"><Building2 size={12} /> Organization</span>
                        <span className="detail-value">{ipInfo.org}</span>
                      </div>
                    )}
                    {ipInfo.isp && (
                      <div className="detail-row">
                        <span className="detail-label"><Wifi size={12} /> ISP</span>
                        <span className="detail-value">{ipInfo.isp}</span>
                      </div>
                    )}
                    {ipInfo.asNumber && (
                      <div className="detail-row">
                        <span className="detail-label">AS</span>
                        <span className="detail-value mono">{ipInfo.asNumber}</span>
                      </div>
                    )}
                    {ipInfo.country && (
                      <div className="detail-row">
                        <span className="detail-label"><MapPin size={12} /> Location</span>
                        <span className="detail-value">
                          {countryFlag(ipInfo.countryCode)}{' '}
                          {[ipInfo.city, ipInfo.region, ipInfo.country].filter(Boolean).join(', ')}
                        </span>
                      </div>
                    )}
                    {ipInfo.timezone && (
                      <div className="detail-row">
                        <span className="detail-label"><Clock size={12} /> Timezone</span>
                        <span className="detail-value">{ipInfo.timezone}</span>
                      </div>
                    )}
                    {ipInfo.lat !== 0 && ipInfo.lon !== 0 && (
                      <div className="detail-row">
                        <span className="detail-label">Coordinates</span>
                        <span className="detail-value mono">
                          {ipInfo.lat.toFixed(4)}, {ipInfo.lon.toFixed(4)}
                          <a
                            href={`https://www.google.com/maps?q=${ipInfo.lat},${ipInfo.lon}`}
                            target="_blank"
                            rel="noopener noreferrer"
                            className="map-link"
                            title="Open in Google Maps"
                          >
                            <ExternalLink size={12} />
                          </a>
                        </span>
                      </div>
                    )}
                  </>
                )}
              </div>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}
