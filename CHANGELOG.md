# Changelog

All notable changes to **WinUI3Starter — Antigravity Control Center** will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.2.0] - 2026-11-27

### Added
- **Interactive Service Lifecycle Actions (`ServiceLifecycleManager`):** Added **Open** (launches `http://127.0.0.1:<port>/` in browser via `Launcher.LaunchUriAsync`), **Copy URL**, **Start**, **Restart**, and safe **Stop** controls on service cards, guarded by explicit confirmation `ContentDialog` prompts with optional process-tree force termination and protected system-PID blocking.
- **Native TCP Process Ownership & `0.0.0.0` LAN Exposure Detector (`TcpProcessInspector`):** Calls Win32 `iphlpapi.dll` `GetExtendedTcpTable` via `[LibraryImport]` + `unsafe` pointers (zero reflection) to show live `ProcessName`, `PID`, process RAM, and bind IP per listening port, raising an amber `LAN` warning badge and Security Policy alert whenever a service binds beyond `127.0.0.1`.
- **Custom Service Profiles (`services.json`) & In-App Editor (`ServiceConfigStore`):** Added **`+ Add Service`** and **`Edit`** `ContentDialog` forms backed by `services.json` (`WorkstationJsonContext` source-generated JSON) for custom ports, health paths, launch commands, arguments, working directories, and service removal.
- **Live AI Model Readout (`LocalServiceProbe`):** Parses `/api/tags` (Ollama) and `/v1/models` (LM Studio) via AOT-safe DTOs to surface loaded model counts and names right on service cards.
- **Upgraded `x:Load` Runtime Diagnostics Drawer:** Unifies physical MSIX `ApplicationData.Current.LocalFolder` resolution in `CrashAndLifecycleGuard.GetAppDataRoot()`, displays live app RAM & uptime and polling state, saves clean unescaped UTF-8 `snapshot-latest.json` + timestamped archives, computes **Delta vs Previous Snapshot** diffs, renders an inline JSON preview, copies Markdown diagnostic reports, and opens Snapshots or Crash Logs directly in Explorer.

### Changed
- Expanded `MainWindow` default dimensions to `1160 × 740` (`MinWidth = 820`, `MinHeight = 540`) and updated `scripts/verify-winui.ps1` to verify `AddServiceButton`, `ExportSnapshotButton` invocation, and `x:Load` Diagnostics controls.

## [1.0.1] - 2026-11-27

### Added
- **Emerald-Green Active Status Pills (`StatusBrushHelper`):** Highlights `Online` and `Online (TCP)` service badges in green (`#4ADE80` text/rim over translucent emerald fill) while preserving zero-allocation `[ThreadStatic]` brush caching and `{x:Bind}`.
- **Automated GitHub Release Packaging (`ci-winui.yml`):** Automatically packages `WinUI3Starter-win-x64-aot.zip` and `SHA256SUMS.txt` and publishes a GitHub Release on `v*` tag pushes.

### Fixed
- **CsWinRT1032 Native AOT Compatibility:** Replaced compiler-synthesized collection expressions in `LocalServiceProbe.GetCanonicalEndpoints()` and `NativeWindowBridge.UpdateDragRectangles()` with concrete arrays for clean CI builds.
- **GitHub Actions Node 24 Readiness:** Upgraded `actions/checkout` to `@v6` and `actions/setup-dotnet` to `@v5`.

## [1.0.0] - 2026-11-27

### Added
- **Native AOT WinUI 3 Control Center (`net10.0-windows10.0.26100.0`, `win-x64`):**
  - Full `PublishAot=true`, `CsWinRTAotOptimizerEnabled=true`, `EnableTrimAnalyzer=true`, and `TreatWarningsAsErrors=true` configuration.
  - Zero-reflection `System.Text.Json` source generation (`WorkstationJsonContext`) for JSON diagnostic snapshot exports.
  - Explicit `ObservableObject.SetProperty` + `IAsyncRelayCommand` MVVM layer (`ControlCenterViewModel`, `ServiceNodeViewModel`).
- **Loopback Service Health & Host Telemetry (`LocalServiceProbe`):**
  - Monitors 8 standard local AI & developer loopback (`127.0.0.1`) endpoints (`:11434` Ollama, `:1234` LM Studio, `:8080` Open WebUI, `:8188` ComfyUI, `:8000` Local API, `:5173` Vite, `:3000` Node/Next.js, `:5432` PostgreSQL).
  - Enforces `150ms` TCP connect + `250ms` HTTP probe timeouts to avoid SYN retry stalls on closed local ports.
  - Samples host RAM cleanly via AOT-safe `[LibraryImport]` `GlobalMemoryStatusEx`.
- **Hardened Windowing, Lifecycle & Single-Instance Guard:**
  - `NativeWindowBridge`: DPI-scaled `WM_GETMINMAXINFO` bounds, `WM_DPICHANGED` drag-rectangle recalculation (clearing stale drag rects when collapsed), titlebar theme synchronization, and deterministic initial keyboard focus.
  - `Program.cs`: Single-instance activation via `AppInstance.FindOrRegisterForKey` restoring and focusing the active window on duplicate launches.
  - Minimized/hidden polling throttle (`DispatcherQueueTimer` + `Window.VisibilityChanged` + `AppWindow.Changed`) pausing probes when minimized or hidden.
  - `CrashAndLifecycleGuard`: Unhandled exception logging and `HasPackageIdentity` detection.
- **Midnight Glass UI, Custom Icon & Interactive Help:**
  - Midnight-navy glass UI with cyan-to-indigo accents, custom circular brand logo, Fluent `.ico`/MSIX assets, `x:Load` deferred **Runtime Diagnostics** drawer, and `x:Load` **How to Use** guide.
- **Autonomous Verification Suite (`tasks.ps1` & `scripts/verify-winui.ps1`):**
  - Automated `lint`, `build`, `publish`, and `WinApp CLI` UI Automation + ETW performance verification gates (`winapp ui invoke`, `set-value`, `search`, `screenshot`, `perf analyze`).
