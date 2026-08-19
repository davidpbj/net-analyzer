# Net Analyzer — Final Project Walkthrough

![Net Analyzer Favicon](C:/Users/Admin/.gemini/antigravity/brain/e914e5e4-d68c-45d2-b2d4-a9d21a5dff37/favicon_embed.jpg)

## Overview

**Net Analyzer** is a high-performance, open-source network observability tool for Windows. It monitors every TCP/UDP connection on a machine in real-time — showing which process is talking to what, how much data is flowing, in which direction, and where the remote IP is located geographically.

**Architecture**: .NET 9 agent + React dashboard. One process, zero cloud dependencies, served on `localhost:9400`.

## Project Stats

| Metric | Value |
|--------|-------|
| **Source Files** | 28 |
| **Lines of Code** | 3,052 |
| **Backend** | 15 files, 1,230 lines (C#) |
| **Frontend** | 13 files, 1,822 lines (TSX/TS/CSS) |
| **Dependencies** | .NET 9 SDK, Node.js 22+, TraceEvent NuGet |
| **License** | MIT |

## Project Location

```
C:\Users\Admin\.gemini\antigravity\scratch\net-analyzer\
```

---

## Architecture

```mermaid
graph TB
    subgraph Agent[".NET 9 Agent (BackgroundServices)"]
        NIC["NIC Monitor<br/>GetIfTable2<br/>2s polling"]
        SOCK["Socket Enumerator<br/>GetExtendedTcpTable<br/>GetExtendedUdpTable<br/>1.5s polling"]
        ETW["ETW Traffic Monitor<br/>Kernel NetworkTCPIP<br/>Real-time events"]
        PROC["Process Resolver<br/>PID → Name/Path<br/>10s TTL cache"]
        CACHE["StateCache<br/>ConcurrentDictionary<br/>Thread-safe snapshots"]
        IPLOOKUP["IP Lookup Service<br/>ip-api.com + DNS<br/>In-memory cache"]
    end

    subgraph Server["Kestrel :9400"]
        WS["WebSocket /ws<br/>JSON @ 10 FPS"]
        STATIC["Static Files<br/>React SPA"]
        API["REST /api/ip-info"]
    end

    subgraph UI["React Dashboard (Browser)"]
        CARDS["Summary Cards"]
        CHART["Throughput Chart"]
        ADAPTERS["NIC Adapters"]
        PTREE["Process Tree<br/>Sortable columns"]
        TABLE["Connections Table<br/>Virtualized + Filterable"]
        MODAL["Connection Detail Modal<br/>IP Intelligence"]
        THEME["Theme Toggle<br/>Light / Dark"]
    end

    NIC --> CACHE
    SOCK --> CACHE
    ETW --> CACHE
    SOCK --> PROC
    CACHE --> WS
    IPLOOKUP --> API
    WS --> UI
    API --> MODAL
```

---

## Features Built

### Phase 1 — Core Agent + Minimal UI

| Feature | Implementation | Details |
|---------|---------------|---------|
| NIC throughput | [`NicMonitorService.cs`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/Services/NicMonitorService.cs) | Polls `GetIfTable2` every 2s, computes delta bytes/sec and link utilization % |
| Socket enumeration | [`SocketEnumerator.cs`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/Services/SocketEnumerator.cs) | `GetExtendedTcpTable` + `GetExtendedUdpTable` with PID owner mapping |
| Process resolution | [`ProcessResolver.cs`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/Services/ProcessResolver.cs) | PID → process name + full path, 10s TTL dictionary cache |
| P/Invoke interop | [`IpHlpApi.cs`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/Interop/IpHlpApi.cs) + [`NativeStructs.cs`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/Interop/NativeStructs.cs) | Managed wrappers for Windows IP Helper APIs |
| State management | [`StateCache.cs`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/State/StateCache.cs) | `ConcurrentDictionary`-based thread-safe cache with snapshot generation |
| WebSocket push | [`WebSocketHandler.cs`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/Web/WebSocketHandler.cs) | JSON snapshots at 100ms intervals to all connected clients |
| Dashboard cards | [`Dashboard.tsx`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/web-ui/src/components/Dashboard.tsx) | Download, Upload, TCP, UDP, Adapters summary |
| Connections table | [`ConnectionsTable.tsx`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/web-ui/src/components/ConnectionsTable.tsx) | TanStack Virtual, sortable columns, text filter, colored badges |
| Adapter cards | [`AdaptersPanel.tsx`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/web-ui/src/components/AdaptersPanel.tsx) | Per-NIC utilization progress bars |
| WebSocket hook | [`useAgentSocket.ts`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/web-ui/src/hooks/useAgentSocket.ts) | Auto-reconnect with exponential backoff |

---

### Phase 2 — Deep Instrumentation

| Feature | Implementation | Details |
|---------|---------------|---------|
| ETW traffic monitor | [`EtwTrafficMonitor.cs`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/Services/EtwTrafficMonitor.cs) | Kernel `NetworkTCPIP` provider with strongly-typed event handlers |
| Per-connection bytes | `TcpIpSend` / `TcpIpRecv` events | Tracks sent/received bytes per connection using ETW `.size` field |
| Direction detection | `TcpIpConnect` / `TcpIpAccept` events | Outbound (connect) vs Inbound (accept) classification |
| IPv6 support | `TcpIpSendIPV6` / `TcpIpRecvIPV6` etc. | Full IPv6 event coverage |
| Throughput chart | [`ThroughputChart.tsx`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/web-ui/src/components/ThroughputChart.tsx) | Recharts `AreaChart` with gradient fills, theme-aware colors |
| Process tree | [`ProcessTree.tsx`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/web-ui/src/components/ProcessTree.tsx) | Expandable process → connections view, sortable columns |
| Elevation handling | [`Program.cs`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/Program.cs) | Console banner + UI banner when not elevated |
| Throughput history | `StateCache` ring buffer | 120 samples (~4 minutes at 2s intervals) |

> [!IMPORTANT]
> ETW requires **Administrator** privileges. Without elevation, the agent still works (NIC + socket data) but Sent/Received/Direction columns will show defaults.

---

### Phase 3 — Polish & Release

| Feature | Implementation | Details |
|---------|---------------|---------|
| Light/dark theme | [`useTheme.ts`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/web-ui/src/hooks/useTheme.ts) | OS preference detection + localStorage persistence |
| Theme toggle | Sun/Moon button in header | Smooth CSS transitions, all components theme-aware |
| README | [`README.md`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/README.md) | Architecture diagram, quick start, config, API reference, roadmap |
| License | [`LICENSE`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/LICENSE) | MIT |
| CI/CD | [`.github/workflows/build.yml`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/.github/workflows/build.yml) | GitHub Actions: build + self-contained single-file release on tags |
| Build script | [`build.ps1`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/build.ps1) | One-command frontend + backend build with `-Publish` flag |
| Git config | [`.gitignore`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/.gitignore) | Excludes bin, obj, node_modules, build output |

---

### Post-Phase 3 Enhancements

| Feature | Implementation | Details |
|---------|---------------|---------|
| IP lookup API | [`IpLookupService.cs`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/Services/IpLookupService.cs) | Reverse DNS + ip-api.com geolocation, in-memory cache, rate-limited |
| Connection detail modal | [`ConnectionDetailModal.tsx`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/web-ui/src/components/ConnectionDetailModal.tsx) | Slide-out panel: hostname, org, ISP, AS, country flag, city, coords, Google Maps link |
| Sortable processes | Updated `ProcessTree.tsx` | Click-to-sort headers with direction indicators, default: most active on top |
| Favicon | [`public/favicon.jpg`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/web-ui/public/favicon.jpg) | Custom lightning bolt + network nodes icon |
| ETW kernel fix | Rewritten `EtwTrafficMonitor.cs` | Switched from dynamic event parsing to `KernelTraceEventParser` strongly-typed events |

---

## Complete File Inventory

### Root Files
| File | Purpose |
|------|---------|
| [`NetAnalyzer.sln`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/NetAnalyzer.sln) | .NET solution file |
| [`README.md`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/README.md) | Project documentation |
| [`LICENSE`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/LICENSE) | MIT license |
| [`build.ps1`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/build.ps1) | Build automation script |
| [`.gitignore`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/.gitignore) | Git exclusions |
| [`build.yml`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/.github/workflows/build.yml) | GitHub Actions CI/CD |

### Backend — `src/NetAnalyzer.Agent/` (15 files, 1,230 lines)

| File | Layer | Purpose |
|------|-------|---------|
| [`Program.cs`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/Program.cs) | Entry | Kestrel config, DI, WebSocket, auto-browser, elevation check |
| [`NetAnalyzer.Agent.csproj`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/NetAnalyzer.Agent.csproj) | Config | .NET 9 Web SDK, win-x64, TraceEvent package |
| [`appsettings.json`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/appsettings.json) | Config | Port 9400, OpenBrowser flag |
| [`IpHlpApi.cs`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/Interop/IpHlpApi.cs) | Interop | P/Invoke: GetIfTable2, GetExtendedTcpTable, GetExtendedUdpTable |
| [`NativeStructs.cs`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/Interop/NativeStructs.cs) | Interop | MIB_IF_ROW2, TCP/UDP row structs, TcpState enum |
| [`Models.cs`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/State/Models.cs) | State | AdapterSnapshot, ConnectionSnapshot, SystemSnapshot, ThroughputSample, ProcessTrafficSummary |
| [`StateCache.cs`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/State/StateCache.cs) | State | ConcurrentDictionary cache, throughput ring buffer, traffic counters |
| [`NicMonitorService.cs`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/Services/NicMonitorService.cs) | Service | NIC polling BackgroundService |
| [`SocketEnumerator.cs`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/Services/SocketEnumerator.cs) | Service | TCP/UDP socket scanner BackgroundService |
| [`ProcessResolver.cs`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/Services/ProcessResolver.cs) | Service | PID → process name/path resolver |
| [`EtwTrafficMonitor.cs`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/Services/EtwTrafficMonitor.cs) | Service | ETW kernel provider consumer (requires Admin) |
| [`IpLookupService.cs`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/Services/IpLookupService.cs) | Service | IP → hostname/geo/org resolver (ip-api.com + DNS) |
| [`WebSocketHandler.cs`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/NetAnalyzer.Agent/Web/WebSocketHandler.cs) | Web | WebSocket endpoint handler |

### Frontend — `src/web-ui/src/` (13 files, 1,822 lines)

| File | Layer | Purpose |
|------|-------|---------|
| [`main.tsx`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/web-ui/src/main.tsx) | Entry | React root mount |
| [`App.tsx`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/web-ui/src/App.tsx) | Layout | Main app shell, header, theme toggle, ETW status, elevation banner |
| [`Dashboard.tsx`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/web-ui/src/components/Dashboard.tsx) | Component | Summary stat cards (download, upload, TCP, UDP, adapters) |
| [`ThroughputChart.tsx`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/web-ui/src/components/ThroughputChart.tsx) | Component | Recharts AreaChart with download/upload history |
| [`AdaptersPanel.tsx`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/web-ui/src/components/AdaptersPanel.tsx) | Component | NIC adapter cards with utilization bars |
| [`ProcessTree.tsx`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/web-ui/src/components/ProcessTree.tsx) | Component | Sortable, expandable process → connections tree |
| [`ConnectionsTable.tsx`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/web-ui/src/components/ConnectionsTable.tsx) | Component | Virtualized, sortable, filterable connections grid |
| [`ConnectionDetailModal.tsx`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/web-ui/src/components/ConnectionDetailModal.tsx) | Component | Slide-out IP intelligence panel |
| [`useAgentSocket.ts`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/web-ui/src/hooks/useAgentSocket.ts) | Hook | WebSocket with auto-reconnect + exponential backoff |
| [`useTheme.ts`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/web-ui/src/hooks/useTheme.ts) | Hook | Theme persistence (localStorage + OS preference) |
| [`telemetry.ts`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/web-ui/src/types/telemetry.ts) | Types | TypeScript interfaces matching backend models |
| [`format.ts`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/web-ui/src/lib/format.ts) | Util | formatBytes, formatBytesPerSec, formatSpeed, formatPercent |
| [`index.css`](file:///C:/Users/Admin/.gemini/antigravity/scratch/net-analyzer/src/web-ui/src/index.css) | Styles | Dark + light theme CSS (980 lines) |

---

## Windows APIs Used

| API | DLL | Purpose | Privilege |
|-----|-----|---------|-----------|
| `GetIfTable2` | `iphlpapi.dll` | NIC adapter metrics (throughput, link speed, media type) | User |
| `GetExtendedTcpTable` | `iphlpapi.dll` | TCP socket → PID mapping with connection state | User |
| `GetExtendedUdpTable` | `iphlpapi.dll` | UDP socket → PID mapping | User |
| `KernelTraceEventParser.NetworkTCPIP` | ETW Kernel | Per-packet byte counts, direction detection | **Admin** |

---

## Data Flow

```
Every 2 seconds:
  GetIfTable2 → NicMonitorService → StateCache.UpdateAdapters()
                                   → StateCache.RecordThroughputSample()

Every 1.5 seconds:
  GetExtendedTcpTable + UdpTable → SocketEnumerator → ProcessResolver
                                                     → StateCache.ReplaceConnections()

Real-time (ETW, when elevated):
  Kernel TcpIpSend/Recv → EtwTrafficMonitor → StateCache.UpdateTrafficCounters()
  Kernel Connect/Accept → EtwTrafficMonitor → StateCache.SetConnectionDirection()

Every 100ms:
  StateCache.GetSnapshot() → WebSocketHandler → JSON → Browser
                                                      → useAgentSocket hook
                                                      → React components re-render
```

---

## Graceful Degradation

| Mode | What Works | What's Missing |
|------|-----------|----------------|
| **Admin** | NIC metrics + Sockets + ETW traffic + Direction | — Full functionality |
| **Non-Admin** | NIC metrics + Sockets | Per-connection bytes, direction (banner shown) |

---

## Build & Run

```powershell
cd C:\Users\Admin\.gemini\antigravity\scratch\net-analyzer

# Quick run (backend only, frontend already built in wwwroot):
dotnet run --project src\NetAnalyzer.Agent --no-restore

# Full rebuild (frontend + backend):
.\build.ps1

# Self-contained single-file executable:
.\build.ps1 -Publish
# Output: publish\NetAnalyzer.Agent.exe
```

---

## Verification Results

| Check | Result |
|-------|--------|
| Backend build | ✅ 0 errors (8 CA1416 platform warnings — expected for Windows-only app) |
| Frontend build | ✅ 13.8 KB CSS, 646 KB JS |
| Agent launch | ✅ All 3 services start correctly |
| Dashboard serves | ✅ HTTP 200 at localhost:9400 |
| WebSocket streaming | ✅ 10 FPS JSON snapshots with real connection data |
| ETW graceful fallback | ✅ Banner + warning when not elevated |
| Process resolution | ✅ Full paths for Chrome, Brave, Steam, Spotify, etc. |
| Theme toggle | ✅ Persists across sessions |
| IP lookup | ✅ Reverse DNS + geolocation for public IPs |
| Connection modal | ✅ Slide-out panel with country flag, org, ISP, coords |
| Favicon | ✅ Custom icon in browser tab |

---

## Git Setup (ready to push)

```powershell
cd C:\Users\Admin\.gemini\antigravity\scratch\net-analyzer
git init
git add .
git commit -m "v0.1.0: Initial release — Net Analyzer"
git remote add origin https://github.com/<your-username>/net-analyzer.git
git push -u origin main
```

Tag a release to trigger the CI/CD pipeline:
```powershell
git tag v0.1.0
git push --tags
# GitHub Actions will build and create a release with the single-file exe
```

---

## Future Roadmap

| Feature | Priority | Complexity |
|---------|----------|------------|
| Historical data persistence (SQLite) | Medium | Medium |
| Alerting rules (threshold notifications) | Medium | Medium |
| Export to CSV/JSON | Low | Easy |
| Multi-server aggregation | Low | High |
| macOS support (`libproc` / `nettop`) | Low | High |
| DNS query logging | Medium | Medium |
| Bandwidth throttling / kill connection | Low | Medium |
