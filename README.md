# ⚡ Net Analyzer

A high-performance, open-source network observability tool for Windows. Monitor every TCP/UDP connection on your machine in real-time — see which process is talking to what, how much data is flowing, and in which direction.

**Architecture**: .NET 9 agent + React dashboard served on `localhost`. One executable, zero cloud dependencies.

## Features

- **Real-time connection monitoring** — Every TCP/UDP socket with PID, process name, and full path
- **NIC throughput metrics** — Per-adapter download/upload rates with utilization percentages
- **ETW traffic attribution** — Per-connection byte counts via `Microsoft-Windows-TCPIP` (requires Admin)
- **Direction detection** — Inbound vs. Outbound classification from ETW events
- **Throughput chart** — Live area chart showing bandwidth over time
- **Process tree** — Grouped view of connections per process with aggregated traffic
- **Light/dark theme** — Toggle with OS preference detection and localStorage persistence
- **Virtualized table** — Handles thousands of connections without UI lag
- **Graceful degradation** — Works without Admin (NIC + socket data), shows what's missing

## Quick Start

### Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) or later
- [Node.js 22+](https://nodejs.org/) (for building the web UI)

### Build & Run

```powershell
git clone https://github.com/your-username/net-analyzer.git
cd net-analyzer

# Build the React frontend
cd src\web-ui
npm install
npm run build
cd ..\..

# Run the agent
dotnet run --project src\NetAnalyzer.Agent
```

Your browser will auto-open to `http://localhost:9400`.

### Run with ETW (Admin mode)

For per-connection traffic attribution and direction detection, run from an **elevated PowerShell**:

```powershell
# Right-click PowerShell → "Run as Administrator"
cd net-analyzer
dotnet run --project src\NetAnalyzer.Agent
```

## Architecture

```
┌─────────────────────────────────────────────┐
│  .NET 9 Agent (BackgroundServices)          │
│  ┌──────────┐ ┌──────────┐ ┌──────────────┐│
│  │ NIC      │ │ Socket   │ │ ETW Traffic  ││
│  │ Monitor  │ │ Enumer.  │ │ Monitor*     ││
│  └────┬─────┘ └────┬─────┘ └──────┬───────┘│
│       └────────┬────┘──────────────┘        │
│           ┌────▼────┐                       │
│           │  State  │  ConcurrentDictionary  │
│           │  Cache  │  (thread-safe)         │
│           └────┬────┘                       │
│           ┌────▼────┐                       │
│           │ Kestrel │  WebSocket @ /ws       │
│           │  :9400  │  Static files (React)  │
│           └─────────┘                       │
└─────────────────────────────────────────────┘
            │ WebSocket (JSON, 10 FPS)
┌───────────▼─────────────────────────────────┐
│  React Dashboard (Browser)                   │
│  ┌──────┐ ┌───────┐ ┌──────┐ ┌───────────┐ │
│  │Cards │ │Chart  │ │ NIC  │ │Connections│ │
│  │      │ │       │ │Adapt.│ │  Table    │ │
│  └──────┘ └───────┘ └──────┘ └───────────┘ │
└─────────────────────────────────────────────┘
  * ETW Monitor requires Administrator
```

## Project Structure

```
net-analyzer/
├── src/
│   ├── NetAnalyzer.Agent/          # .NET 9 backend
│   │   ├── Interop/                # Windows API P/Invoke
│   │   ├── Services/               # Background data collectors
│   │   ├── State/                  # Thread-safe models + cache
│   │   └── Web/                    # WebSocket endpoint
│   └── web-ui/                     # React + TypeScript + Vite
│       └── src/
│           ├── components/         # Dashboard, Table, Chart, ProcessTree
│           ├── hooks/              # WebSocket + theme hooks
│           ├── types/              # TypeScript interfaces
│           └── lib/                # Formatting utilities
├── LICENSE                         # MIT
└── README.md
```

## Configuration

Edit `src/NetAnalyzer.Agent/appsettings.json`:

```json
{
  "Agent": {
    "Port": 9400,
    "OpenBrowser": true
  }
}
```

Or use command-line flags:

```powershell
dotnet run --project src\NetAnalyzer.Agent -- --no-browser
```

## Windows APIs Used

| API | Purpose | Privilege |
|-----|---------|-----------|
| `GetIfTable2` (IP Helper) | NIC throughput metrics | User |
| `GetExtendedTcpTable` (IP Helper) | TCP socket → PID mapping | User |
| `GetExtendedUdpTable` (IP Helper) | UDP socket → PID mapping | User |
| `Microsoft-Windows-TCPIP` (ETW) | Per-packet byte counts + direction | Admin |

## Roadmap

- [ ] Historical data persistence (SQLite)
- [ ] Alerting rules (threshold-based notifications)
- [ ] Multi-server aggregation
- [ ] Export to CSV/JSON
- [ ] macOS support (`libproc` / `nettop`)

## License

[MIT](LICENSE) — Free and open source.
