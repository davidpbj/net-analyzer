import { useRef, useState, useMemo } from 'react';
import { useVirtualizer } from '@tanstack/react-virtual';
import type { ConnectionSnapshot } from '../types/telemetry';

interface ConnectionsTableProps {
  connections: ConnectionSnapshot[];
}

type SortField = 'processName' | 'pid' | 'protocol' | 'state' | 'localPort' | 'remoteAddr' | 'remotePort';
type SortDir = 'asc' | 'desc';

export function ConnectionsTable({ connections }: ConnectionsTableProps) {
  const parentRef = useRef<HTMLDivElement>(null);
  const [filter, setFilter] = useState('');
  const [protocolFilter, setProtocolFilter] = useState<'all' | 'TCP' | 'UDP'>('all');
  const [sortField, setSortField] = useState<SortField>('processName');
  const [sortDir, setSortDir] = useState<SortDir>('asc');

  const filtered = useMemo(() => {
    let result = connections;

    if (protocolFilter !== 'all') {
      result = result.filter(c => c.protocol === protocolFilter);
    }

    if (filter) {
      const lower = filter.toLowerCase();
      result = result.filter(c =>
        c.processName.toLowerCase().includes(lower) ||
        c.localAddr.includes(lower) ||
        c.remoteAddr.includes(lower) ||
        c.localPort.toString().includes(lower) ||
        c.remotePort.toString().includes(lower) ||
        c.pid.toString().includes(lower) ||
        (c.direction && c.direction.toLowerCase().includes(lower))
      );
    }

    result = [...result].sort((a, b) => {
      let cmp = 0;
      switch (sortField) {
        case 'processName': cmp = a.processName.localeCompare(b.processName); break;
        case 'pid': cmp = a.pid - b.pid; break;
        case 'protocol': cmp = a.protocol.localeCompare(b.protocol); break;
        case 'state': cmp = a.state.localeCompare(b.state); break;
        case 'localPort': cmp = a.localPort - b.localPort; break;
        case 'remoteAddr': cmp = a.remoteAddr.localeCompare(b.remoteAddr); break;
        case 'remotePort': cmp = a.remotePort - b.remotePort; break;
      }
      return sortDir === 'asc' ? cmp : -cmp;
    });

    return result;
  }, [connections, filter, protocolFilter, sortField, sortDir]);

  const rowVirtualizer = useVirtualizer({
    count: filtered.length,
    getScrollElement: () => parentRef.current,
    estimateSize: () => 32,
    overscan: 20,
  });

  const handleSort = (field: SortField) => {
    if (sortField === field) {
      setSortDir(d => d === 'asc' ? 'desc' : 'asc');
    } else {
      setSortField(field);
      setSortDir('asc');
    }
  };

  const sortIndicator = (field: SortField) =>
    sortField === field ? (sortDir === 'asc' ? ' ▲' : ' ▼') : '';

  return (
    <div className="connections-section">
      <div className="connections-header">
        <h2 className="section-title">Connections</h2>
        <div className="connections-controls">
          <input
            type="text"
            className="filter-input"
            placeholder="Filter by process, address, port..."
            value={filter}
            onChange={e => setFilter(e.target.value)}
          />
          <select
            className="protocol-select"
            value={protocolFilter}
            onChange={e => setProtocolFilter(e.target.value as 'all' | 'TCP' | 'UDP')}
          >
            <option value="all">All Protocols</option>
            <option value="TCP">TCP</option>
            <option value="UDP">UDP</option>
          </select>
          <span className="connections-count">{filtered.length.toLocaleString()} connections</span>
        </div>
      </div>

      <div className="table-container">
        <div className="table-header">
          <div className="th" style={{width: 150}} onClick={() => handleSort('processName')}>Process{sortIndicator('processName')}</div>
          <div className="th" style={{width: 60}} onClick={() => handleSort('pid')}>PID{sortIndicator('pid')}</div>
          <div className="th" style={{width: 50}} onClick={() => handleSort('protocol')}>Proto{sortIndicator('protocol')}</div>
          <div className="th" style={{width: 160}}>Local Address</div>
          <div className="th" style={{width: 60}} onClick={() => handleSort('localPort')}>L.Port{sortIndicator('localPort')}</div>
          <div className="th" style={{width: 160}} onClick={() => handleSort('remoteAddr')}>Remote Address{sortIndicator('remoteAddr')}</div>
          <div className="th" style={{width: 60}} onClick={() => handleSort('remotePort')}>R.Port{sortIndicator('remotePort')}</div>
          <div className="th" style={{width: 100}} onClick={() => handleSort('state')}>State{sortIndicator('state')}</div>
          <div className="th" style={{width: 80}}>Direction</div>
        </div>

        <div ref={parentRef} className="table-body">
          <div
            style={{
              height: `${rowVirtualizer.getTotalSize()}px`,
              width: '100%',
              position: 'relative',
            }}
          >
            {rowVirtualizer.getVirtualItems().map((virtualRow) => {
              const conn = filtered[virtualRow.index];
              return (
                <div
                  key={conn.id}
                  className={`table-row ${virtualRow.index % 2 === 0 ? 'even' : 'odd'}`}
                  style={{
                    position: 'absolute',
                    top: 0,
                    left: 0,
                    width: '100%',
                    height: `${virtualRow.size}px`,
                    transform: `translateY(${virtualRow.start}px)`,
                  }}
                >
                  <div className="td" style={{width: 150}} title={conn.processPath}>{conn.processName}</div>
                  <div className="td" style={{width: 60}}>{conn.pid}</div>
                  <div className="td" style={{width: 50}}>
                    <span className={`protocol-badge ${conn.protocol.toLowerCase()}`}>{conn.protocol}</span>
                  </div>
                  <div className="td mono" style={{width: 160}}>{conn.localAddr}</div>
                  <div className="td mono" style={{width: 60}}>{conn.localPort}</div>
                  <div className="td mono" style={{width: 160}}>{conn.remoteAddr}</div>
                  <div className="td mono" style={{width: 60}}>{conn.remotePort}</div>
                  <div className="td" style={{width: 100}}>
                    <span className={`state-badge ${conn.state.toLowerCase()}`}>{conn.state}</span>
                  </div>
                  <div className="td" style={{width: 80}}>
                    <span className={`direction-badge ${conn.direction.toLowerCase()}`}>{conn.direction}</span>
                  </div>
                </div>
              );
            })}
          </div>
        </div>
      </div>
    </div>
  );
}
