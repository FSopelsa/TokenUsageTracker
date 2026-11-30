# Agent notes: TokenUsageTracker

A Windows WPF widget (`src/TokenUsageTracker`, `net10.0-windows`) that shows remaining plan usage for Codex or Claude Code. `README.md` describes the user-facing behaviour.

## Build and test

- Full Windows build: `Build.cmd`. It runs `scripts/Build.ps1`: usage checks, window checks, then a portable publish to `dist/`. Quit a running widget first, or the build stops.
- Usage checks (no GUI, runs on any .NET 10 SDK): `dotnet run --project tests/UsageChecks/UsageChecks.csproj --configuration Release`. They use temp fixtures and a fake Codex process. The `--live`, `--live-rpc` and `--live-history` flags read the real local Codex data, so run them only when the user asks.
- Window checks (Windows only, WPF and WinForms): `dotnet run --project tests/WindowChecks/WindowChecks.csproj --configuration Release`. Screenshots go to `.build/`.
- Compile check without a Windows machine: `dotnet build src/TokenUsageTracker/TokenUsageTracker.csproj -p:EnableWindowsTargeting=true`. This type-checks the WPF code but does not run it.

## Where things live

- Codex: `CodexClient.cs` (app-server JSON-RPC: `account/read`, `account/rateLimits/read`, and the Desktop proxy socket), `UsageReader.cs` (session logs), `ResumeController.cs` (auto-resume), `TaskHistory.cs` (local task ranking).
- Claude Code: `ClaudeUsage.cs` is the status-line bridge. It writes `usage-widget/usage.json` under `CLAUDE_CONFIG_DIR` (default `~/.claude`) and sets a `statusLine` in the user's Claude `settings.json`.
- Claude Code transcripts: `ClaudeTranscripts.cs` reads `projects/**/*.jsonl` for the Claude task list and usage-limit interruptions; `ClaudeResumeNotices.cs` decides when an interrupted session can continue (notify only, never runs `claude`).
- Both tools: `WidgetSettings.Provider` is `Codex`, `Claude` or `Both`; `UsageColors.cs` holds the warning and Claude palettes. Window checks replace the `readLive`, `notices` and `notifyResume` fields so they never start Codex, touch real state or show notifications.
- UI: `MainWindow.xaml`, `MainWindow*.cs`.
- Taskbar and Start: `TaskbarReading.cs` (which number and colour to show; covered by the usage checks), `TrayBadge.cs` (draws the number icon), `WindowsShell.cs` (Start menu shortcut, `HKCU\...\Run` sign-in entry). Window checks must not call `WindowsShell` setters, because they change the real Start menu and registry.
- Design notes: `docs/superpowers/specs/`.
- `.projectmem/` is generated memory for AI sessions and is partly stale. The code and `README.md` are authoritative.

## Rules

- Never open `auth.json` or Claude credentials. The widget does not read them either.
- Do not commit usage logs or local settings. `.gitignore` covers them.
- Tests must not start model tasks or spend credits. The checks use fakes.

## Claude status-line contract

Claude Code includes `rate_limits` only for subscribers, and only after the first reply. A window is present only until its reset time. A status-line update with no usable window must not clear the last reading. An explicit `rate_limits_available: false` (API key, Bedrock, Vertex) does clear it. The logic is in `ClaudeUsage.Capture`.

## For agents working here

Codex: at the start of a session, run `git omni arrive --agent codex` once. It prints what changed in this repo since you last looked, or nothing if nothing did. If the command fails, carry on.

When you commit, end the message with these two trailer lines, together in its last paragraph, so the next agent knows who changed what and why:

    Agent: <your tool, and your role if you have one>
    Why: <the reason for the change, in one line>

## To-do list

This project's shared to-do list is `TODO.md`, one task per line as `- [ ] task`. When you finish a task on it, tick it as `- [x]`. Add work you find but won't do now. Commit the list with the change it belongs to.

## Sending work to the owner's PC

To hand a task to an agent on the owner's PC, push a branch named `omni/orders/<short-id>` to origin. If your git access only lets you push `claude/*` branches, push one of those instead. The branch's newest commit adds `order.md`, saying what to do and how, and ends its message with:

    Omni-To: Claude Code
    Omni-Status: open

Use `Omni-To: Codex` for Codex. To ask a read-only question about another of the owner's projects, also add `Omni-Ask: <that project's folder name>`. Commit any code the order needs on the same branch. The owner approves the order on their PC. The result comes back on the same branch as `report.md`, in a commit with `Omni-Status: done`.
