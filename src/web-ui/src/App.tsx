import { useState } from 'react';
import { useAgentSocket } from './hooks/useAgentSocket';
import { useTheme } from './hooks/useTheme';
import { Dashboard } from './components/Dashboard';
import { AdaptersPanel } from './components/AdaptersPanel';
import { ConnectionsTable } from './components/ConnectionsTable';
import { ThroughputChart } from './components/ThroughputChart';
import { ProcessTree } from './components/ProcessTree';
import { ConnectionDetailModal } from './components/ConnectionDetailModal';
import type { ConnectionSnapshot } from './types/telemetry';
import { Loader, WifiOff, ShieldAlert, Sun, Moon } from 'lucide-react';

function App() {
  const { snapshot, connected, error } = useAgentSocket();
  const { theme, toggleTheme, isDark } = useTheme();
  const [selectedConnection, setSelectedConnection] = useState<ConnectionSnapshot | null>(null);

  return (
    <div className="app">
      <header className="app-header">
        <div className="header-left">
          <h1 className="app-title">⚡ Net Analyzer</h1>
          <span className="app-version">v0.1.0</span>
        </div>
        <div className="header-right">
          <button className="theme-toggle" onClick={toggleTheme} title={`Switch to ${isDark ? 'light' : 'dark'} mode`}>
            {isDark ? <Sun size={16} /> : <Moon size={16} />}
          </button>
          {snapshot && (
            <div className={`etw-status ${snapshot.etwActive ? 'active' : 'inactive'}`}>
              {snapshot.etwActive ? 'ETW Active' : 'ETW Off'}
            </div>
          )}
          <div className={`connection-status ${connected ? 'connected' : 'disconnected'}`}>
            <span className="status-dot" />
            {connected ? 'Live' : 'Disconnected'}
          </div>
        </div>
      </header>

      <main className="app-main">
        {!snapshot ? (
          <div className="loading-state">
            {error ? (
              <>
                <WifiOff size={48} />
                <h2>Cannot connect to agent</h2>
                <p>Make sure the Net Analyzer agent is running on this machine.</p>
                <p className="error-detail">{error}</p>
              </>
            ) : (
              <>
                <Loader size={48} className="spinner" />
                <h2>Connecting to agent...</h2>
              </>
            )}
          </div>
        ) : (
          <>
            {!snapshot.isElevated && (
              <div className="elevation-banner">
                <ShieldAlert size={16} />
                <span>
                  Running without Administrator privileges. Per-connection traffic attribution and direction
                  detection are disabled. <strong>Run as Administrator</strong> for full functionality.
                </span>
              </div>
            )}
            <Dashboard snapshot={snapshot} />
            <ThroughputChart history={snapshot.throughputHistory} />
            <AdaptersPanel adapters={snapshot.adapters} />
            <ProcessTree
              processSummaries={snapshot.processSummaries}
              connections={snapshot.connections}
              etwActive={snapshot.etwActive}
              onSelectConnection={setSelectedConnection}
            />
            <ConnectionsTable connections={snapshot.connections} />
          </>
        )}
        <ConnectionDetailModal
          connection={selectedConnection}
          onClose={() => setSelectedConnection(null)}
        />
      </main>

      <footer className="app-footer">
        <span>Net Analyzer — Open Source Network Observability</span>
      </footer>
    </div>
  );
}

export default App;
