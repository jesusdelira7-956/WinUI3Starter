---
name: winui3-winapp-workflow
description: Build, ground, inspect, and profile Native AOT WinUI 3 applications on Windows 11 (Build 26100+) using WinApp CLI (winapp find-ui, find-api, run, ui, perf). Use whenever creating or modifying WinUI 3 XAML views, windowing bridges, or Windows App SDK features.
---

# WinUI 3 + WinApp CLI Autonomous Workflow

## Goal
Deliver zero-bloat, Native AOT-compatible WinUI 3 features grounded against real Windows App SDK metadata and verified via `WinApp CLI` UI Automation (`winapp ui inspect`, `search`, `get-focused`, `invoke`, `set-value`, `screenshot`) and ETW performance gates (`winapp perf analyze`).

## Step-by-Step Execution Protocol
1. **Ground Controls & APIs First:**
   - Run `winapp find-ui "<control>"` before writing XAML controls.
   - Run `winapp find-api "<Type>"` before calling Windows App SDK / WinRT APIs.
2. **Enforce AOT & Memory Hygiene:**
   - Use `{x:Bind}` exclusively (never `{Binding}`).
   - Use `x:Load` instead of `Visibility="Collapsed"` for deferred panels/drawers (inside a `Page` or `UserControl`, never directly under `<Window>`).
   - Keep `ListView`/`GridView` out of outer `ScrollViewer`s and keep `ItemsRepeater` + its `ScrollViewer` inside a `*`-sized slot.
   - Attach `NativeWindowBridge` to every `Window` for DPI-scaled `WM_GETMINMAXINFO`, `WM_DPICHANGED` drag-region recalculation, theme-synced titlebar buttons, and deterministic initial keyboard focus.
3. **Verify:**
   - On Windows 11 (`Build 26100+`): run `pwsh -File ./tasks.ps1 verify` (runs Release `win-x64` build, `winapp run`, `winapp ui` interactive checks, and `winapp perf analyze`).
   - On Linux/macOS: run `pwsh -File ./tasks.ps1 lint` and `pwsh -File ./tasks.ps1 build` (restore check).

## Constraints
- Never add reflection-based serializers or unapproved NuGet dependencies.
- Never invoke `winapp.exe` on non-Windows hosts.
