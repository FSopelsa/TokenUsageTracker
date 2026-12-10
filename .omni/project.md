---
title: "Token Usage Tracker"
subtitle: "Windows widget for remaining Codex and Claude Code plan usage"
status: "Active"
---

## Summary
Token Usage Tracker is a small Windows desktop widget (WPF, .NET 10) that shows how much of a Codex plan, a Claude Code plan, or both is left, with reset times for the 5-hour and weekly windows. It is for people with a ChatGPT (Codex) or Claude subscription on Windows 10 or 11 x64 who want to see their remaining allowance without opening the usage dashboards. It uses the sign-ins already on the machine and needs no API key.

## USP
- Shows remaining subscription allowance, not API dollar cost, and keeps Codex and Claude Code side by side in one widget.
- Reads Codex through its own app-server protocol and Claude Code through a status-line bridge. It never opens `auth.json` or Claude credentials.
- Adds a pace forecast ("empty ~15:40") when the average pace would run out before the reset.
- Can resume Codex tasks interrupted by a usage limit once included usage is confirmed. It is off by default.
- Shows the reading as a number in the notification area and on the taskbar, and as rings when the window is small.

## More information
- [README](README.md): features, install, usage, Claude setup, privacy and the limits of the data.
- [AGENTS.md](AGENTS.md): build and test commands, file map, and rules for AI agents working in the repo.
- [Cloud environment](docs/cloud-environment.md): which checks run on Linux cloud sessions and which need Windows.
- [Live usage auto-resume design](docs/superpowers/specs/2026-10-22-live-usage-auto-resume-design.md): how interrupted Codex tasks are detected and resumed.
- [Claude cache and pace design](docs/superpowers/specs/2026-11-03-claude-cache-and-pace-design.md): the Claude prompt-cache countdown and pace forecast.
- [Codex and Claude together design](docs/superpowers/specs/2026-11-13-codex-and-claude-together-design.md): the Both-provider layout and data flow.
- [Responsive layout design](docs/superpowers/specs/2026-12-02-responsive-widget-layout-design.md): how the widget resizes between full, compact and ring layouts.

## Key files
- `src/TokenUsageTracker/MainWindow.xaml.cs`: the main window, refresh loop, provider switching and tray icons. Start here.
- `src/TokenUsageTracker/App.xaml.cs`: startup, single-instance handling, and the `--claude-statusline` entry point.
- `src/TokenUsageTracker/UsageReader.cs`: reads Codex session logs and holds the usage window types and pace forecast.
- `src/TokenUsageTracker/CodexClient.cs`: JSON-RPC client for the Codex app-server, covering usage reads and Codex Desktop resume.
- `src/TokenUsageTracker/ClaudeUsage.cs`: the Claude status-line bridge, its merge rules, and setup of Claude's `settings.json`.
- `src/TokenUsageTracker/ResumeController.cs`: auto-resume, as described in AGENTS.md.
- `src/TokenUsageTracker/ClaudeTranscripts.cs`: reads Claude Code transcripts for the task list and usage-limit interruptions.
- `scripts/Build.ps1`: runs the usage checks and window checks, then publishes the portable executable to `dist/`.
- `tests/UsageChecks/Program.cs`: the no-GUI checks, which use temp fixtures and a fake Codex process.
- `tests/WindowChecks/Program.cs`: the WPF and WinForms layout checks, which write screenshots to `.build/`.
