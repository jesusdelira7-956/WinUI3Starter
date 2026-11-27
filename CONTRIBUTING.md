# Contributing to WinUI3Starter — Antigravity Control Center

Thank you for your interest in improving **WinUI3Starter — Antigravity Control Center**! We welcome community contributions, bug reports, and enhancements from Windows developers of all skill levels.

---

## Core Project Tenets

Before contributing, please keep our core architectural guardrails in mind:

1. **Native AOT & Zero-Allocation Discipline:**
   - Use compiled `{x:Bind}` exclusively with explicit `x:DataType` (never `{Binding}`).
   - Use `x:Load` on secondary drawers and panels instead of `Visibility="Collapsed"` to avoid upfront C++/WinRT peer heap allocations (placed inside a `Page` or `UserControl`, never directly under `<Window>`).
   - Never introduce `System.Reflection`, `Newtonsoft.Json`, or dynamic `ExpandoObject`; use `System.Text.Json` source generation (`[JsonSerializable]`) and `[LibraryImport]` P/Invoke.
2. **Loopback-Only Security Boundary:**
   - All default service probes must strictly target `127.0.0.1` loopback with bounded timeouts (`<= 250ms`) and pause when the window is minimized or hidden.
3. **Ground Before Coding:**
   - Use `winapp find-ui "<control>"` and `winapp find-api "<Type>"` against installed Windows App SDK metadata before introducing new controls or WinRT APIs.

---

## How Can I Contribute?

### Reporting Bugs
- Search existing [Issues](https://github.com/jesusdelira7-956/WinUI3Starter/issues) to see if the issue has already been reported.
- Open a new issue using the **Bug Report Template** with your Windows 11 build, .NET SDK version, and steps to reproduce.

### Suggesting Enhancements
- Open an issue using the **Feature Request Template** describing the workflow friction and how your proposal fits the Native AOT architecture.

---

## Local Development Workflow

### 1. Clone & Restore
```powershell
git clone https://github.com/jesusdelira7-956/WinUI3Starter.git
cd WinUI3Starter
dotnet restore .\src\WinUI3Starter.csproj -r win-x64
```

### 2. Build, Publish & Verify
Before opening a pull request on Windows 11 (with Developer Mode enabled and `WinApp CLI` installed):

```powershell
# 1. Static XAML/C# guardrail check
pwsh -File ./tasks.ps1 lint

# 2. Release win-x64 build (TreatWarningsAsErrors + AOT/Trim analyzers)
pwsh -File ./tasks.ps1 build

# 3. Native AOT standalone binary publish
pwsh -File ./tasks.ps1 publish

# 4. Full WinApp CLI UI Automation + ETW perf verification
pwsh -File ./tasks.ps1 verify
```

---

## Pull Request Guidelines

1. Create a descriptive branch from `main`:
   ```bash
   git checkout -b feat/your-feature-name
   ```
2. Keep commits atomic and formatted using Conventional Commits (`feat:`, `fix:`, `docs:`, `ci:`, `chore:`).
3. Ensure `pwsh -File ./tasks.ps1 lint`, `build`, `publish`, and `verify` pass cleanly with `0` warnings.
4. Submit your pull request to `main` with a clear summary and verification notes.
