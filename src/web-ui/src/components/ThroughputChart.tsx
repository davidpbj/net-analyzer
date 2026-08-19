import { AreaChart, Area, XAxis, YAxis, CartesianGrid, Tooltip, ResponsiveContainer, Legend } from 'recharts';
import type { ThroughputSample } from '../types/telemetry';
import { formatBytesPerSec } from '../lib/format';
import { useTheme } from '../hooks/useTheme';

interface ThroughputChartProps {
  history: ThroughputSample[];
}

function formatTime(timestamp: number): string {
  const date = new Date(timestamp);
  return date.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit', second: '2-digit' });
}

function CustomTooltip({ active, payload, label }: any) {
  if (!active || !payload?.length) return null;
  return (
    <div className="chart-tooltip">
      <div className="chart-tooltip-time">{formatTime(label)}</div>
      <div className="chart-tooltip-row download">
        <span>↓ Download:</span>
        <span>{formatBytesPerSec(payload[0]?.value ?? 0)}</span>
      </div>
      <div className="chart-tooltip-row upload">
        <span>↑ Upload:</span>
        <span>{formatBytesPerSec(payload[1]?.value ?? 0)}</span>
      </div>
    </div>
  );
}

export function ThroughputChart({ history }: ThroughputChartProps) {
  const { isDark } = useTheme();

  if (history.length < 2) {
    return (
      <div className="chart-section">
        <h2 className="section-title">Throughput</h2>
        <div className="chart-placeholder">
          Collecting data... Chart will appear after a few seconds.
        </div>
      </div>
    );
  }

  return (
    <div className="chart-section">
      <h2 className="section-title">Throughput Over Time</h2>
      <div className="chart-container">
        <ResponsiveContainer width="100%" height={200}>
          <AreaChart data={history} margin={{ top: 5, right: 20, left: 10, bottom: 5 }}>
            <defs>
              <linearGradient id="gradIn" x1="0" y1="0" x2="0" y2="1">
                <stop offset="5%" stopColor="#22c55e" stopOpacity={0.3} />
                <stop offset="95%" stopColor="#22c55e" stopOpacity={0} />
              </linearGradient>
              <linearGradient id="gradOut" x1="0" y1="0" x2="0" y2="1">
                <stop offset="5%" stopColor="#3b82f6" stopOpacity={0.3} />
                <stop offset="95%" stopColor="#3b82f6" stopOpacity={0} />
              </linearGradient>
            </defs>
            <CartesianGrid strokeDasharray="3 3" stroke={isDark ? '#334155' : '#e2e8f0'} />
            <XAxis
              dataKey="t"
              tickFormatter={formatTime}
              stroke={isDark ? '#64748b' : '#cbd5e1'}
              fontSize={11}
              tick={{ fill: isDark ? '#64748b' : '#94a3b8' }}
              interval="preserveStartEnd"
            />
            <YAxis
              tickFormatter={(v) => formatBytesPerSec(v)}
              stroke={isDark ? '#64748b' : '#cbd5e1'}
              fontSize={11}
              tick={{ fill: isDark ? '#64748b' : '#94a3b8' }}
              width={70}
            />
            <Tooltip content={<CustomTooltip />} />
            <Legend
              formatter={(value) => <span style={{ color: '#94a3b8', fontSize: '0.8rem' }}>{value}</span>}
            />
            <Area
              type="monotone"
              dataKey="inRate"
              name="↓ Download"
              stroke="#22c55e"
              fill="url(#gradIn)"
              strokeWidth={2}
              dot={false}
              isAnimationActive={false}
            />
            <Area
              type="monotone"
              dataKey="outRate"
              name="↑ Upload"
              stroke="#3b82f6"
              fill="url(#gradOut)"
              strokeWidth={2}
              dot={false}
              isAnimationActive={false}
            />
          </AreaChart>
        </ResponsiveContainer>
      </div>
    </div>
  );
}
