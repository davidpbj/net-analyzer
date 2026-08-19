import { useState, useMemo } from 'react';
import { ChevronRight, ChevronDown, ArrowUp, ArrowDown } from 'lucide-react';
import type { ProcessTrafficSummary, ConnectionSnapshot } from '../types/telemetry';
import { formatBytes } from '../lib/format';

type SortField = 'name' | 'pid' | 'conns' | 'sent' | 'recv' | 'total';
type SortDir = 'asc' | 'desc';

interface ProcessTreeProps {
  processSummaries: ProcessTrafficSummary[];
  connections: ConnectionSnapshot[];
  etwActive: boolean;
  onSelectConnection: (conn: ConnectionSnapshot) => void;
}

export function ProcessTree({ processSummaries, connections, etwActive, onSelectConnection }: ProcessTreeProps) {
  const [expandedPids, setExpandedPids] = useState<Set<number>>(new Set());
  const [sortField, setSortField] = useState<SortField>('total');
  const [sortDir, setSortDir] = useState<SortDir>('desc');

  const togglePid = (pid: number) => {
    setExpandedPids(prev => {
      const next = new Set(prev);
      if (next.has(pid)) next.delete(pid);
      else next.add(pid);
      return next;
    });
  };

  const handleSort = (field: SortField) => {
    if (sortField === field) {
      setSortDir(prev => prev === 'desc' ? 'asc' : 'desc');
    } else {
      setSortField(field);
      setSortDir(field === 'name' ? 'asc' : 'desc');
    }
  };

  const sortedProcesses = useMemo(() => {
    const sorted = [...processSummaries].sort((a, b) => {
      let cmp = 0;
      switch (sortField) {
        case 'name':
          cmp = a.processName.localeCompare(b.processName);
          break;
        case 'pid':
          cmp = a.pid - b.pid;
          break;
        case 'conns':
          cmp = a.connectionCount - b.connectionCount;
          break;
        case 'sent':
          cmp = a.bytesSent - b.bytesSent;
          break;
        case 'recv':
          cmp = a.bytesRecv - b.bytesRecv;
          break;
        case 'total':
          cmp = (a.bytesSent + a.bytesRecv) - (b.bytesSent + b.bytesRecv);
          break;
      }
      return sortDir === 'desc' ? -cmp : cmp;
    });
    return sorted;
  }, [processSummaries, sortField, sortDir]);

  const SortIcon = ({ field }: { field: SortField }) => {
    if (sortField !== field) return <span className="sort-icon muted">⇅</span>;
    return sortDir === 'desc'
      ? <ArrowDown size={12} className="sort-icon active" />
      : <ArrowUp size={12} className="sort-icon active" />;
  };

  return (
    <div className="process-tree-section">
      <h2 className="section-title">Processes</h2>
      <div className="process-tree">
        <div className="process-tree-header">
          <div className="pt-col pt-sortable" style={{ flex: 2 }} onClick={() => handleSort('name')}>
            Process <SortIcon field="name" />
          </div>
          <div className="pt-col pt-sortable" style={{ width: 60 }} onClick={() => handleSort('pid')}>
            PID <SortIcon field="pid" />
          </div>
          <div className="pt-col pt-sortable" style={{ width: 60 }} onClick={() => handleSort('conns')}>
            Conns <SortIcon field="conns" />
          </div>
          {etwActive && (
            <>
              <div className="pt-col pt-sortable" style={{ width: 90 }} onClick={() => handleSort('sent')}>
                Sent <SortIcon field="sent" />
              </div>
              <div className="pt-col pt-sortable" style={{ width: 90 }} onClick={() => handleSort('recv')}>
                Recv <SortIcon field="recv" />
              </div>
            </>
          )}
        </div>
        {sortedProcesses.map((proc) => {
          const isExpanded = expandedPids.has(proc.pid);
          const procConnections = isExpanded
            ? connections.filter(c => c.pid === proc.pid)
            : [];

          return (
            <div key={`${proc.processName}-${proc.pid}`} className="process-group">
              <div
                className="process-row"
                onClick={() => togglePid(proc.pid)}
              >
                <div className="pt-col" style={{ flex: 2 }}>
                  <span className="expand-icon">
                    {isExpanded ? <ChevronDown size={14} /> : <ChevronRight size={14} />}
                  </span>
                  <span className="process-name-label">{proc.processName}</span>
                </div>
                <div className="pt-col mono" style={{ width: 60 }}>{proc.pid}</div>
                <div className="pt-col mono" style={{ width: 60 }}>{proc.connectionCount}</div>
                {etwActive && (
                  <>
                    <div className="pt-col mono" style={{ width: 90 }}>{formatBytes(proc.bytesSent)}</div>
                    <div className="pt-col mono" style={{ width: 90 }}>{formatBytes(proc.bytesRecv)}</div>
                  </>
                )}
              </div>
              {isExpanded && procConnections.length > 0 && (
                <div className="process-connections">
                  {procConnections.map(conn => (
                    <div 
                      key={conn.id} 
                      className="process-conn-row clickable"
                      onClick={(e) => { e.stopPropagation(); onSelectConnection(conn); }}
                      title="Click for IP details"
                    >
                      <div className="pt-col" style={{ flex: 2, paddingLeft: 28 }}>
                        <span className={`protocol-badge ${conn.protocol.toLowerCase()}`}>{conn.protocol}</span>
                        <span className="conn-detail">
                          {conn.localAddr}:{conn.localPort} → {conn.remoteAddr}:{conn.remotePort}
                        </span>
                      </div>
                      <div className="pt-col" style={{ width: 60 }}>
                        <span className={`state-badge ${conn.state.toLowerCase()}`}>{conn.state}</span>
                      </div>
                      <div className="pt-col" style={{ width: 60 }}>
                        <span className={`direction-badge ${conn.direction.toLowerCase()}`}>{conn.direction}</span>
                      </div>
                      {etwActive && (
                        <>
                          <div className="pt-col mono" style={{ width: 90 }}>{formatBytes(conn.bytesSent)}</div>
                          <div className="pt-col mono" style={{ width: 90 }}>{formatBytes(conn.bytesRecv)}</div>
                        </>
                      )}
                    </div>
                  ))}
                </div>
              )}
            </div>
          );
        })}
      </div>
    </div>
  );
}
