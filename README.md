# ⚡ Net Analyzer

A high-performance, open-source network observability tool for Windows. Monitor every TCP/UDP connection on your machine in real-time — see which process is talking to what, how much data is flowing, and in which direction.

**Architecture**: .NET 9 agent + React dashboard served on `localhost`. One executable, zero cloud dependencies.

**Repository**: [github.com/davidpbj/net-analyzer](https://github.com/davidpbj/net-analyzer)

## Features

- **Real-time connection monitoring** — Every TCP/UDP socket with PID, process name, and full path
- **NIC throughput metrics** — Per-adapter download/upload rates with utilization percentages
- **ETW traffic attribution** — Per-connection byte counts via Windows kernel ETW provider (requires Admin)
- **Direction detection** — Inbound vs. Outbound classification from ETW Connect/Accept events
- **IP intelligence** — Click any connection to see hostname, organization, ISP, geolocation, and Google Maps link
- **Throughput chart** — Live area chart showing bandwidth over time
- **Process tree** — Sortable, expandable grouped view of connections per process with aggregated traffic
- **Light/dark theme** — Toggle with OS preference detection and localStorage persistence
- **Virtualized table** — Handles thousands of connections without UI lag
- **Graceful degradation** — Works without Admin (NIC + socket data), shows what's missing

## Quick Start

### Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) or later
- [Node.js 22+](https://nodejs.org/) (for building the web UI)
- [Git](https://git-scm.com/download/win) (for cloning the repo)

### Clone, Build & Run

```powershell
git clone https://github.com/davidpbj/net-analyzer.git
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

### One-Command Build

Use the build script for convenience:

```powershell
# Standard build (frontend + backend)
.\build.ps1

# Create a self-contained single-file .exe
.\build.ps1 -Publish
# Output: publish\NetAnalyzer.Agent.exe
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
│           │  :9400  │  REST API + Static     │
│           └─────────┘                       │
└─────────────────────────────────────────────┘
            │ WebSocket (JSON, 10 FPS)
┌───────────▼─────────────────────────────────┐
│  React Dashboard (Browser)                   │
│  ┌──────┐ ┌───────┐ ┌──────┐ ┌───────────┐ │
│  │Cards │ │Chart  │ │ NIC  │ │Connections│ │
│  │      │ │       │ │Adapt.│ │  Table    │ │
│  └──────┘ └───────┘ └──────┘ └───────────┘ │
│  ┌────────────┐  ┌────────────────────────┐ │
│  │Process Tree│  │Connection Detail Modal │ │
│  │(sortable)  │  │(IP intelligence)       │ │
│  └────────────┘  └────────────────────────┘ │
└─────────────────────────────────────────────┘
  * ETW Monitor requires Administrator
```

## Project Structure

```
net-analyzer/
├── .github/
│   └── workflows/
│       └── build.yml               # CI/CD: build + release
├── src/
│   ├── NetAnalyzer.Agent/           # .NET 9 backend
│   │   ├── Interop/                 # Windows API P/Invoke
│   │   │   ├── IpHlpApi.cs         # GetIfTable2, GetExtendedTcp/UdpTable
│   │   │   └── NativeStructs.cs    # MIB_IF_ROW2, TCP/UDP row structs
│   │   ├── Services/               # Background data collectors
│   │   │   ├── NicMonitorService.cs # NIC throughput polling
│   │   │   ├── SocketEnumerator.cs  # TCP/UDP socket scanning
│   │   │   ├── ProcessResolver.cs   # PID → process name/path
│   │   │   ├── EtwTrafficMonitor.cs # ETW kernel traffic capture
│   │   │   └── IpLookupService.cs   # IP → hostname/geo/org
│   │   ├── State/                   # Thread-safe models + cache
│   │   │   ├── Models.cs           # Data transfer objects
│   │   │   └── StateCache.cs       # ConcurrentDictionary cache
│   │   ├── Web/
│   │   │   └── WebSocketHandler.cs  # WebSocket push endpoint
│   │   └── Program.cs              # Entry point + DI
│   └── web-ui/                      # React + TypeScript + Vite
│       └── src/
│           ├── components/
│           │   ├── Dashboard.tsx         # Summary stat cards
│           │   ├── ThroughputChart.tsx   # Real-time area chart
│           │   ├── AdaptersPanel.tsx     # NIC adapter cards
│           │   ├── ProcessTree.tsx       # Sortable process tree
│           │   ├── ConnectionsTable.tsx  # Virtualized connections grid
│           │   └── ConnectionDetailModal.tsx  # IP intelligence panel
│           ├── hooks/
│           │   ├── useAgentSocket.ts     # WebSocket auto-reconnect
│           │   └── useTheme.ts          # Light/dark theme
│           ├── types/
│           │   └── telemetry.ts         # TypeScript interfaces
│           └── lib/
│               └── format.ts            # Formatting utilities
├── build.ps1                        # One-command build script
├── LICENSE                          # MIT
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
| `KernelTraceEventParser.NetworkTCPIP` (ETW) | Per-packet byte counts + direction | Admin |

## Development

### Making Changes

After editing code, rebuild and test:

```powershell
# Rebuild frontend (if you changed React/CSS/TypeScript files)
cd src\web-ui
npm run build
cd ..\..

# Run the agent to test
dotnet run --project src\NetAnalyzer.Agent
```

### Pushing Changes to GitHub

```powershell
# See what changed
git status

# Stage all changes
git add .

# Commit with a descriptive message
git commit -m "Add feature X / Fix bug Y"

# Push to GitHub
git push
```

### Creating a Release

Tag a version to trigger the CI/CD pipeline, which builds a self-contained `.exe` and creates a GitHub Release:

```powershell
# Tag the release
git tag v0.1.0

# Push the tag
git push --tags
```

Then go to the **Releases** page on GitHub to find the downloadable build artifact.

### GitHub Authentication

This project uses HTTPS for Git operations. GitHub requires a **Personal Access Token (PAT)** instead of a password:

1. Go to [GitHub Token Settings](https://github.com/settings/tokens)
2. **Generate new token (classic)** → check `repo` and `workflow` scopes
3. When Git prompts for a password, paste the token instead

Windows stores the token in **Credential Manager** (`git:https://github.com`), so you only enter it once. If your token expires, generate a new one and update it in Credential Manager (Start → search "Credential Manager" → Windows Credentials).

> **Firewall note**: Git needs outbound access to `github.com` on port 443 (HTTPS). If you use Windows Firewall Control, allow `git.exe` when prompted.

## Roadmap

- [ ] Historical data persistence (SQLite)
- [ ] Alerting rules (threshold-based notifications)
- [ ] Multi-server aggregation
- [ ] Export to CSV/JSON
- [ ] macOS support (`libproc` / `nettop`)

## License

[MIT](LICENSE) — Free and open source.
