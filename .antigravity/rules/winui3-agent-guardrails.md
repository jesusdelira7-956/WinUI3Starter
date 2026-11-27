---
trigger: always_on
description: Antigravity 2.0 strict engineering guardrails for WinUI 3 + Windows App SDK 2.7+ projects
globs: ["**/*.xaml", "**/*.cs", "**/*.csproj", "**/scripts/*.ps1"]
---

# WinUI 3 & WinApp CLI Agent Guardrails (Antigravity 2.0)

## 1. Grounding Before Code Generation (Zero API Hallucination)
- **NEVER** guess WinUI 3 XAML namespaces, properties, or Windows App SDK APIs from WPF or UWP training priors.
- Before authoring or refactoring any XAML control or WinRT call, execute:
  - `winapp find-ui "<control-or-pattern>"` to pull verified XAML/C# from WinUI 3 Gallery and Windows Community Toolkit.
  - `winapp find-api "<NamespaceOrType>"` to verify exact method signatures against installed SDK metadata.

## 2. Native AOT & Zero-Allocation Discipline
- **BAN `{Binding}`:** Always use compiled `{x:Bind ...}` with explicit `x:DataType` on every `DataTemplate` and `Page`/`Window`.
- **BAN `Visibility="Collapsed"` for Heavy Subtrees:** Use `x:Load="{x:Bind IsOpen, Mode=OneWay}"` on secondary drawers, modals, and error banners to eliminate upfront C++/WinRT peer heap allocations. Place `x:Load` inside a `Page` or `UserControl` (never directly under `<Window>`, which is not a `FrameworkElement` and lacks `FindName`).
- **Virtualization Integrity:** Never place `ListView` or `GridView` inside an outer `ScrollViewer` or a `Grid.Row` with `Height="Auto"`. `ItemsRepeater` has no built-in scroller and requires a bounded `ScrollViewer` / `ScrollView` constrained inside a `*`-sized layout slot (never `Height="Auto"` or inside a `StackPanel`).
- **AOT Compatibility:** Do not introduce `System.Reflection`, `Newtonsoft.Json`, or dynamic `ExpandoObject`. Use `System.Text.Json` source generators (`[JsonSerializable]`) and `CommunityToolkit.Mvvm` source-generated `[ObservableProperty]` / `[RelayCommand]`.

## 3. Windowing, Focus & Identity Safety
- All top-level `Window` instances **must** attach `NativeWindowBridge` to enforce DPI-aware `WM_GETMINMAXINFO` limits, `WM_DPICHANGED` drag-region updates, titlebar theme synchronization, and initial keyboard focus.
- Guard any API requiring MSIX package identity (`ApplicationData`, `ToastNotificationManager`, `LanguageModel`) behind `CrashAndLifecycleGuard.HasPackageIdentity`.

## 4. Cross-Platform & Verification Loop
- **OS Gate:** `winapp.exe` and `msbuild` require Windows 11 with Developer Mode enabled. If executing on Linux or macOS, restrict agent operations to static XAML/C# analysis, `dotnet restore` validation, and queueing verification for a Windows runner—never attempt to execute `winapp` under Wine/Linux.
- **Definition of Done:** Every UI task on Windows must pass `.\scripts\verify-winui.ps1` (Release win-x64 AOT build + `winapp ui search` / `winapp ui get-focused` / `winapp ui screenshot` automation checks + `winapp perf analyze` trace check).
