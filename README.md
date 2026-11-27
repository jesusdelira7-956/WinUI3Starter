<div align="center">

<img src="src/Assets/JesseInTheLabLogo.png" alt="Antigravity Control Center — Jesse In The Lab" width="140" />

# ⚡ Antigravity Control Center — WinUI 3 Native AOT Starter (v1.2.0)

**Hardened Native AOT WinUI 3 • `127.0.0.1` Local AI & Dev Service Lifecycle Manager • Win32 TCP PID & `0.0.0.0` Guard • `x:Load` Runtime Diagnostics • `WinApp CLI` Automated UIA/ETW Gate**

[![Latest Release](https://img.shields.io/github/v/release/jesusdelira7-956/WinUI3Starter?style=for-the-badge&label=Release&color=00D4FF)](https://github.com/jesusdelira7-956/WinUI3Starter/releases/latest)
[![Buy Me A Coffee](https://img.shields.io/badge/☕_Buy_Me_A_Coffee-Support_Development-FFDD00?style=for-the-badge&logo=buy-me-a-coffee&logoColor=black)](https://buymeacoffee.com/JesseInTheLab)

[![CI Build & Native AOT](https://img.shields.io/github/actions/workflow/status/jesusdelira7-956/WinUI3Starter/ci-winui.yml?style=flat-square&label=WinUI%203%20AOT%20CI)](https://github.com/jesusdelira7-956/WinUI3Starter/actions)
[![.NET 10 Native AOT](https://img.shields.io/badge/.NET%2010-Native%20AOT%20Ready-6366F1?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![Windows App SDK 2.7](https://img.shields.io/badge/Windows%20App%20SDK-2.7.0-0078D6?style=flat-square&logo=windows)](https://learn.microsoft.com/windows/apps/windows-app-sdk/)
[![Platform: Windows 11 win-x64](https://img.shields.io/badge/Platform-Windows%2011%20(win--x64)-0078D6?style=flat-square&logo=windows)](https://microsoft.com)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue?style=flat-square)](LICENSE)

</div>

---

A production-hardened **Windows 11 WinUI 3 + .NET 10 Native AOT** desktop application and starter architecture. Built as **Antigravity Control Center**, it combines a midnight-navy frosted glass UI with real-time `127.0.0.1` loopback health probing for local AI and developer services, live host memory telemetry, single-instance activation, `x:Load` deferred diagnostics, and an automated `WinApp CLI` UI Automation + ETW performance verification pipeline.

> [!NOTE]
> **Our Mission:** Provide a zero-bloat, Native AOT-ready WinUI 3 blueprint and local AI/dev control center with strict `{x:Bind}` / `x:Load` memory hygiene, safe loopback probing, and deterministic automated UI & ETW verification — **100% Free, Transparent, & Open-Source.**

---

## ⚡ Why WinUI3Starter Instead of a Blank WinUI 3 Template?

| Capability | Blank WinUI 3 Template | ⚡ WinUI3Starter (v1.2.0) |
| :--- | :---: | :---: |
| **Native AOT & Trim Hygiene** | Manual setup, `{Binding}` pitfalls | **`PublishAot=true` + `TreatWarningsAsErrors`**, 100% `{x:Bind}` + `WorkstationJsonContext` source-gen JSON |
| **Deferred Memory Allocation** | `Visibility="Collapsed"` allocates upfront | **`x:Load` Deferred Subtrees** for Runtime Diagnostics & Help views (`0` peer allocations until opened) |
| **Win32 Windowing & Titlebar** | Manual HWND subclassing | **`NativeWindowBridge`**: DPI `WM_GETMINMAXINFO`, `WM_DPICHANGED` drag-region updates, theme sync, initial focus |
| **Single-Instance & Lifecycle** | Spawns duplicate windows | **`AppInstance.FindOrRegisterForKey`** foreground redirection + `CrashAndLifecycleGuard` identity guard |
| **Service Lifecycle & Security** | None | **TCP PID Ownership (`GetExtendedTcpTable`), `0.0.0.0` LAN warning, Open/Copy/Start/Restart/Stop, `services.json`, AI model readout** |
| **Automated UI & Perf Gates** | Manual click-testing | **`WinApp CLI` Verification Gate** (`winapp run`, `ui invoke`/`set-value`/`search`/`screenshot`, `perf analyze`) |

---

## ☕ Support the Project

If this starter or control center saves you hours configuring Native AOT WinUI 3 and WinApp CLI verification, consider supporting future development:

[![Buy Me A Coffee](https://img.buymeacoffee.com/button-api/?text=Buy%20me%20a%20coffee&emoji=☕&slug=JesseInTheLab&button_colour=FFDD00&font_colour=000000&font_family=Inter&outline_colour=000000&coffee_colour=ffffff)](https://buymeacoffee.com/JesseInTheLab)

👉 **[buymeacoffee.com/JesseInTheLab](https://buymeacoffee.com/JesseInTheLab)**

---

## 🖥️ Live UI Preview

<div align="center">
  <img src="docs/screenshot-overview.png" alt="Antigravity Control Center — Overview" width="49%" />
  <img src="docs/screenshot-help.png" alt="Antigravity Control Center — Built-in Help & Guide" width="49%" />
</div>

---

## 🚀 Quick Start & Build Options

### Prerequisites
- **Windows 11** (`Build 26100+` recommended) with **Developer Mode** enabled (`Settings > System > For developers > Developer Mode`)
- **.NET 10 SDK** (`winget install Microsoft.DotNet.SDK.10`)
- **WinApp CLI (`0.8.0+`)** (`winget install Microsoft.winappcli --source winget`) — required for `tasks.ps1 run` and `tasks.ps1 verify`
- **Visual Studio 2022 Build Tools (`VCTools` workload)** — required only for native AOT linking via `tasks.ps1 publish`

### Option 1: Clone & Launch with Full MSIX Identity
```powershell
git clone https://github.com/jesusdelira7-956/WinUI3Starter.git
cd WinUI3Starter
pwsh -File ./tasks.ps1 run
```
Registers the development MSIX manifest and launches **Antigravity Control Center** with full Windows Package Identity (and pins cleanly in your Start Menu).

### Option 2: Compile a Standalone Native AOT Executable (`.exe`)
```powershell
pwsh -File ./tasks.ps1 publish
```
Outputs the natively compiled `win-x64` binary to `src\bin\x64\Release\net10.0-windows10.0.26100.0\win-x64\publish\WinUI3Starter.exe`. Launching the `.exe` directly safely runs in **Unpackaged Mode** via `CrashAndLifecycleGuard.HasPackageIdentity`.

### Option 3: Run Full Build + UI Automation + ETW Verification
```powershell
pwsh -File ./tasks.ps1 lint     # Static guardrail check (bans {Binding})
pwsh -File ./tasks.ps1 build    # Release win-x64 build with AOT & trim analyzers
pwsh -File ./tasks.ps1 verify   # Build + launch + UIA interactive checks + ETW perf trace
```

---

## ✨ Key Features

- **📡 Local AI & Developer Service Manager (`127.0.0.1` Only):**
  Probes monitored endpoints in parallel with strict `150ms` TCP connect + `250ms` HTTP timeouts (preventing closed-port SYN retry stalls), and automatically pauses the 15-second `DispatcherQueueTimer` when the window is minimized or hidden:

  | Service | Port | Category | Health Endpoint |
  | :--- | :---: | :--- | :--- |
  | **Ollama Local Inference** | `:11434` | `Local AI` | `http://127.0.0.1:11434/api/tags` |
  | **LM Studio Server** | `:1234` | `Local AI` | `http://127.0.0.1:1234/v1/models` |
  | **Open WebUI** | `:8080` | `Local AI` | `http://127.0.0.1:8080/health` |
  | **ComfyUI Studio** | `:8188` | `Creative` | `http://127.0.0.1:8188/` |
  | **Local API Backend** | `:8000` | `Backend` | `http://127.0.0.1:8000/health` |
  | **Vite Dev Server** | `:5173` | `Frontend` | `http://127.0.0.1:5173/` |
  | **Next.js / Node Dev Server** | `:3000` | `Frontend` | `http://127.0.0.1:3000/` |
  | **PostgreSQL Local** | `:5432` | `Database` | `127.0.0.1:5432` (TCP) |

- **🧭 One-Click Service Lifecycle, PID Ownership & `0.0.0.0` Guard:**
  - **Open in Browser & Copy URL:** Launch online HTTP dashboards cleanly in your default browser (`http://127.0.0.1` only) or copy any endpoint URL to the clipboard.
  - **Native TCP Owner Lookup (`iphlpapi.dll` `GetExtendedTcpTable`):** Resolves owning `ProcessName`, `PID`, process RAM, and bind IP for each listening port without spawning subprocesses, flagging an amber **`LAN 0.0.0.0`** warning badge if a service listens beyond loopback.
  - **Start / Restart / Stop Controls + `services.json`:** Stop or restart non-system processes with explicit confirmation dialogs (optional process-tree force close), customize launch commands or add/remove custom ports via **`+ Add Service`** / **`Edit`** stored in `services.json`.
  - **Live AI Model Readout:** Parses `/api/tags` (Ollama) and `/v1/models` (LM Studio) via AOT source-generated JSON to display loaded model counts and active model names on service cards.
- **🪟 Hardened Win32 + WinUI 3 Window Bridge (`NativeWindowBridge`):**
  Forwards `WM_GETMINMAXINFO` before enforcing DPI-scaled `MinWidth`/`MinHeight` bounds, updates `TitleBar.SetDragRectangles` on `WM_DPICHANGED` (and clears drag rects when collapsed so titlebar buttons remain clickable), syncs caption button contrast with theme, and focuses the search bar on first activation.
- **🔒 Single-Instance Guard (`Program.cs`):**
  Uses `Microsoft.Windows.AppLifecycle.AppInstance.FindOrRegisterForKey` so clicking a pinned taskbar icon or shortcut restores and focuses the running instance instead of spawning duplicate pollers.
- **⚡ `x:Load` Runtime Diagnostics, Snapshot Diff & Explorer Links:**
  The **Inspector** drawer stays unallocated at startup (`x:Load=False`), displays MSIX Package Identity, live app RAM/uptime, and polling state, exports clean UTF-8 snapshots (`snapshot-latest.json` + timestamped archives) with delta diffing against the previous capture, renders an inline JSON preview, copies Markdown diagnostic reports, and opens Snapshots or Crash Logs directly in Explorer.
- **📖 Built-In `Help & Guide` View:**
  Deferred via `x:Load` and accessible from the titlebar **Help** button or left navigation footer, documenting every control, service port, and CLI task inside the app.

---

## 📂 Repository Structure

```text
WinUI3Starter/
├── .agents/
│   ├── rules/winui3-agent-guardrails.md    # Always-on WinUI 3 + Native AOT rules
│   └── skills/winui3-winapp-workflow/      # Ground-build-verify skill (/winui3-winapp-workflow)
├── .antigravity/rules/                     # Mirrored Antigravity project rules
├── .github/
│   ├── ISSUE_TEMPLATE/                     # Bug report & feature request templates
│   ├── workflows/ci-winui.yml              # GitHub Actions Windows Native AOT CI
│   ├── FUNDING.yml                         # GitHub Sponsors / Buy Me A Coffee config
│   └── pull_request_template.md            # PR checklist
├── docs/                                   # Verified screenshots for README
├── scripts/
│   └── verify-winui.ps1                    # Automated WinApp CLI UIA + ETW verification gate
├── src/
│   ├── Assets/                             # AppIcon.ico, MSIX PNGs, brand logo & backdrop
│   ├── Infrastructure/
│   │   ├── Diagnostics/CrashAndLifecycleGuard.cs
│   │   └── Windowing/NativeWindowBridge.cs
│   ├── Models/ServiceModels.cs             # Endpoint records, TCP ownership DTOs & System.Text.Json context
│   ├── Services/
│   │   ├── LocalServiceProbe.cs            # Loopback TCP/HTTP prober, AI model readout & GlobalMemoryStatusEx
│   │   ├── TcpProcessInspector.cs          # Win32 iphlpapi.dll GetExtendedTcpTable PID & 0.0.0.0 detector
│   │   ├── ServiceConfigStore.cs           # Persistent services.json & snapshot reader/writer
│   │   └── ServiceLifecycleManager.cs      # Browser launch, clipboard, Explorer & safe Stop/Start/Restart
│   ├── ViewModels/                         # Source-free AOT-clean ObservableObject ViewModels
│   ├── Views/                              # MainWindow shell + MainPage & Help view
│   ├── App.xaml / App.xaml.cs
│   ├── Program.cs                          # Single-instance AppInstance activation entry point
│   ├── Package.appxmanifest                # Desktop MSIX manifest
│   ├── app.manifest                        # PerMonitorV2 DPI + SegmentHeap manifest
│   └── WinUI3Starter.csproj                # net10.0-windows10.0.26100.0 Native AOT project
├── AGENTS.md                               # Agent workspace baseline instructions
├── CHANGELOG.md                            # Release history
├── CODE_OF_CONDUCT.md                      # Community standards
├── CONTRIBUTING.md                         # Contributor guide & Native AOT checklist
├── LICENSE                                 # MIT License
├── Makefile                                # Task shortcuts
├── README.md                               # Project documentation
├── SECURITY.md                             # Security policy & vulnerability reporting
└── tasks.ps1                               # Unified task runner (run/build/publish/verify/lint)
```

---

## 📜 License & Privacy Notice

Released under the [MIT License](LICENSE). Free to use, modify, and share across personal and commercial Windows 11 projects.

> **Privacy & Anti-Solicitation Notice:** Automated scraping of maintainer contact details, unsolicited third-party "trust index" or badge-farming outreach, and commercial email solicitations regarding this repository are unwelcome. All legitimate inquiries and bug reports belong exclusively in **GitHub Issues**. Please respect developer privacy.
