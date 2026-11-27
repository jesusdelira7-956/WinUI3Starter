# WinUI3Starter — Antigravity Control Center Instructions

## Target Platform Baseline
- **OS:** Windows 11 (`Build 26100+` / 24H2+)
- **Architecture:** `win-x64` (`.NET 10`, Windows App SDK `2.7.0`, Native AOT)

## Mandatory Rules & Skills
- Project rules live in `.agents/rules/winui3-agent-guardrails.md` and `.antigravity/rules/winui3-agent-guardrails.md`.
- Reusable WinUI 3 + WinApp CLI skill lives in `.agents/skills/winui3-winapp-workflow/SKILL.md` (invoke via `/winui3-winapp-workflow`).
- **Cross-Platform Guard:** On Linux/macOS hosts, run static linting (`pwsh -File ./tasks.ps1 lint`) and `dotnet restore` only. Execute `pwsh -File ./tasks.ps1 verify` on Windows 11 with Developer Mode enabled.
