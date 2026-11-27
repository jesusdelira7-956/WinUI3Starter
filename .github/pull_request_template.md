## Summary of Changes
Provide a brief summary of the changes made, the motivation behind them, and what problems they resolve.

Fixes #(issue number if applicable)

## Type of Change
- [ ] 🐛 Bug fix (non-breaking change fixing an issue)
- [ ] ✨ New feature or service probe enhancement
- [ ] 🛡️ Security / Native AOT hardening improvement
- [ ] ⚡ Performance or UI virtualization optimization
- [ ] 📝 Documentation update or community standard file
- [ ] 🔧 Build / CI / WinApp verification script improvement

## Verification & Testing Checklist
- [ ] Ran `pwsh -File ./tasks.ps1 lint` (passed with 0 guardrail violations).
- [ ] Ran `pwsh -File ./tasks.ps1 build` (0 warnings, 0 errors with `TreatWarningsAsErrors=true`).
- [ ] Ran `pwsh -File ./tasks.ps1 publish` (Native AOT binary linked cleanly).
- [ ] Ran `pwsh -File ./tasks.ps1 verify` on Windows 11 (`winapp ui` checks + `winapp perf analyze` passed).
- [ ] Verified `{x:Bind}` and `x:Load` rules (no `{Binding}` or `System.Reflection` introduced).
- [ ] Relevant documentation (`README.md`, `CHANGELOG.md`) updated where applicable.
