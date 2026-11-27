# Security Policy

The **WinUI3Starter — Antigravity Control Center** project treats Native AOT memory safety, loopback confinement, and user trust as top priorities.

---

## Supported Versions

| Version | Supported | Security Maintenance Status |
| :--- | :--- | :--- |
| **v1.0.x** | :white_check_mark: Yes | Current release (Active maintenance & security fixes) |

---

## Reporting a Vulnerability

> [!IMPORTANT]
> **Do NOT disclose security vulnerabilities publicly in open GitHub issues, pull requests, or forum discussions.**

### How to Report
1. Use [GitHub Private Vulnerability Reporting](https://github.com/jesusdelira7-956/WinUI3Starter/security/advisories/new) if enabled on the repository.
2. Otherwise, contact the maintainer through repository administrative channels.

### What to Include
- Clear description of the vulnerability and potential impact.
- Step-by-step reproduction instructions or minimal proof-of-concept.
- Affected Windows 11 build, `.NET` SDK version, and execution mode (MSIX packaged vs. unpackaged `.exe`).

### Response SLA
- **Initial Acknowledgment:** Within 48 hours.
- **Triage & Status Update:** Within 5 business days.
- **Fix & Coordinated Disclosure:** Patched and verified before publishing advisory notes.

---

## Core Security Invariants

1. **Strict Loopback Confinement (`127.0.0.1`):** `LocalServiceProbe` explicitly rejects non-loopback hostnames and enforces short bounded TCP (`150ms`) and HTTP (`250ms`) timeouts with proxy/redirect disabled.
2. **Zero-Reflection Native AOT:** Serialization uses compile-time `System.Text.Json` source generation (`WorkstationJsonContext`), and Win32 interop uses `[LibraryImport]` + `unsafe` blittable structs.
3. **MSIX Package Identity Guard:** Packaged-only WinRT APIs are gated behind `CrashAndLifecycleGuard.HasPackageIdentity` so unpackaged `.exe` runs never crash.
4. **Single-Instance Isolation:** `AppInstance.FindOrRegisterForKey` routes secondary launches cleanly back to the existing window instead of spawning duplicate background pollers.

---

## Privacy & Anti-Solicitation Policy

> **Notice:** Automated repository scraping, third-party "trust index" badge-farming, contact email harvesting, and unsolicited commercial outreach regarding this repository are unwelcome. All legitimate security disclosures, questions, and collaboration belong exclusively in **GitHub Issues** or **GitHub Security Advisories**. Please respect developer privacy.
