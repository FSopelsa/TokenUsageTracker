# Token Usage Tracker for Windows

A small desktop widget that shows the remaining usage in your Codex plan, your Claude plan, or both side by side, including reset times for the current and weekly windows.

![Preview of Token Usage Tracker](docs/preview.png)

The percentages shown in this preview are illustrative. Codex usage comes from the installed Codex executable, with labelled local snapshots as a fallback. Claude usage comes from the latest Claude Code status-line snapshot.

## Features

- Draggable window with an optional always-on-top setting.
- Switch between the full layout and a shorter, two-column compact layout; the selected layout is remembered.
- Remaining usage and reset countdowns for both reported plan windows.
- A pace forecast on the reset line ("empty ~15:40") when your average pace since the window opened would run out before the reset.
- For Claude Code, a prompt-cache countdown and the tokens the next prompt re-caches once the cache goes cold.
- Select **Codex**, **Claude Code**, or **Codex and Claude Code** in Options; the selected provider is remembered.
- Optional automatic continuation of Codex tasks interrupted by a usage limit, with saved **Codex Desktop** or **CLI** target settings.
- A notification when a Claude Code session stopped by a usage limit can continue, with its resume command ready to paste.
- Notification-area icon, remembered position, and refresh every 15 seconds.
- Uses existing Codex and Claude Code sign-ins; no API key required.

## Requirements

- Windows 10 or 11 on x64. An ARM64 build is possible; see below.
- For Codex usage: an installed Codex executable and a ChatGPT sign-in.
- For Claude Code usage: a Claude Code subscription sign-in. Claude Code reports plan limits only after its first reply.
- To build from source only: the .NET 10 SDK.

## Installation

### Download a build

The GitHub Actions workflow builds a portable `win-x64` executable on each push, pull request, or manual workflow run. After a successful run, download `TokenUsageTracker-win-x64` from the workflow's **Artifacts** section and extract it. Run `TokenUsageTracker.exe` on Windows 10 or 11 x64. An installed .NET runtime is not required.

Actions artifacts are build outputs; they are not GitHub Releases.

### Build from source

Clone the repository and run `Launch.cmd`. If `dist/TokenUsageTracker.exe` does not exist yet, the script runs the usage checks and window checks, publishes the widget, then starts it. Building requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and an internet connection to download Microsoft's runtime packs. The resulting portable executable is written to `dist/TokenUsageTracker.exe`.

After pulling source changes, quit the running widget, run `Build.cmd`, then run `Launch.cmd`.

The build script also supports Windows ARM64:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Build.ps1 -Runtime win-arm64
```

## Quick start

1. Run `TokenUsageTracker.exe`. The widget starts with **Codex** selected and reads usage from your installed Codex.
2. To show Claude Code, select **⋯ → Usage provider → Claude Code** (or **Codex and Claude Code**). Then select **Set up Claude usage…** and send a prompt in Claude Code. See [Claude Code setup on Windows](#claude-code-setup-on-windows).
3. Press **F5** to refresh. The widget also refreshes every 15 seconds.

## Using the widget

- Drag the header to move the widget. Its position is remembered on that device.
- Use the **↕** button in the header to switch between full-size and compact layouts.
- Drag the bottom-right corner to resize the widget, or Tab to the resize handle and use the arrow keys. Full and compact layouts remember separate sizes. With one provider, either layout can shrink to 128 × 60 Windows logical pixels.
- At the smallest sizes, each usage window shows a percentage inside a ring. Hover over the ring or focus it with Tab to see the usage window, remaining percentage, and reset details.
- At small sizes, auto-resume and always-on-top controls remain available in **⋯ Options**. Hover over the card for usage source and recovery details when the footer is hidden.
- Use the crosshair button to toggle **Always on top**.
- Enable **Auto-resume** in the header to watch for new usage-limit interruptions. Choose **Resume target → Codex Desktop** or **Terminal / CLI** in the options menu.
- Select **⋯** or right-click the widget to refresh, open the Codex usage dashboard, choose a data folder, hide to the notification area, or quit.
- Press **F5** to refresh usage or **Esc** to hide. Double-click the notification-area icon to show the widget again.

### Codex and Claude Code together

Select **⋯ → Usage provider → Codex and Claude Code** to see both tools in one widget. Codex and Claude sit side by side in wide windows. As the window narrows, Codex moves above Claude. Each provider keeps its 5-hour and weekly usage together.

- The percentage text always shows the warning level: green above 25%, amber at 25% or less, red at 10% or less.
- Codex bars and rings use the warning colours. Claude bars and rings use mint, orange, and rose for the same levels.
- Full-size mode shows reset times and pace forecasts when there is room. At the smallest sizes, four rings show the remaining percentages and a dash marks an unavailable reading.
- The footer shows how recent each tool's reading is. If one tool cannot be read, the other keeps its numbers.
- Both mode remembers its sizes separately from the single-provider layouts. Either view can shrink to 128 × 92 Windows logical pixels.

### Taskbar and Start

Windows 11 does not let apps draw their own content in the taskbar or Start menu. Instead, the widget uses the parts Windows provides:

- **Notification-area icon:** shows the remaining percentage as a coloured number: green above 25%, amber at 25% or less, red at 10% or less. The number is the lower of the two windows, rounded down. Hover for both windows and the reading's age. With no usable reading, it shows the app icon. With both tools shown there are two icons: Codex as a rounded square and Claude as a circle in its own shades. Windows decides the order of tray icons, so the shape tells them apart.
- **Taskbar button:** shows the same reading as a progress bar (green, yellow, red) with the number as an overlay badge. With both tools shown, it follows whichever tool has less room left. The widget has a taskbar button by default. Turn it off with **⋯ → Taskbar and Start → Show on taskbar**. Hiding the widget with **Esc** removes the button until you show it again.
- **Start menu:** **⋯ → Taskbar and Start → Start menu shortcut** creates a Start menu shortcut for this copy of the widget. Windows does not let apps pin themselves. To pin it, open Start, right-click **Token Usage Tracker**, and choose **Pin to Start** or **Pin to taskbar**. You can also right-click the running widget's taskbar button and choose **Pin to taskbar**.
- **Start with Windows:** **⋯ → Taskbar and Start → Start with Windows** starts the widget when you sign in. It adds an entry under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. You can also turn it off in Task Manager under **Startup apps**.

Launching the widget again, for example from Start or a pinned button, shows the running widget instead of starting a second one. The Start menu shortcut and the sign-in entry point to the executable's current location. After you move the executable, select both items again.

## Automatic continuation

Auto-resume is **off by default**. While enabled, the widget watches root chats in the selected Codex data folder for structured usage-limit failures. When Codex confirms that included usage is available, it sends a continuation to the exact interrupted chat. Weekly limits also block recovery; an elapsed countdown alone never starts work. Older Codex versions that do not report `ordinaryUsageAllowed` can display usage but cannot authorize automatic recovery.

**Codex Desktop** requires a running shared app-server with its control socket at `<CODEX_HOME>\app-server-control\app-server-control.sock`, a loaded idle chat, and support for the queue APIs. The widget verifies that a turn actually starts. Installations without this connection show **Desktop connection unavailable**; selecting Desktop never silently runs the chat through the CLI.

**CLI** uses `codex exec resume` with the recorded chat UUID, workspace, model, approval policy, and supported sandbox settings. It does not select the most recent chat or enable permission bypasses. Noninteractive CLI runs cannot answer approval requests; incompatible permissions or providers require manual continuation. CLI recovery currently supports the OpenAI provider with recorded `read-only` or `workspace-write` sandbox policies.

The widget must remain running, including in the notification area. It does not install a scheduled task or service. Disabling auto-resume or changing its target clears pending recovery. Already-dispatched work is not interrupted. A newer user message, cancellation, changed account, or subsequent task activity prevents an old failure from resuming. Spawned agents and failures predating activation are excluded.

Recovery state survives widget restarts. If a crash makes delivery uncertain, the widget requests manual attention instead of sending another continuation. Check the affected chat before disabling and re-enabling recovery.

## Task history in full-size mode

Open **5h tasks ▾** or **Weekly tasks ▾** for local Codex or Claude Code prompts ranked by recorded tokens. With both tools shown, the list has a Codex group and a Claude Code group, each estimated against its own tool's window. Hover for a summary; click for the original prompt, recorded completion, model, token breakdown, tool activity and linked agent subtasks. Prompts stay local; task names are shortened from the prompt without an extra model request.

The lists use the reported reset time and window length. If those are unavailable or expired, they show a labelled rolling five-hour/seven-day lookback. Tasks crossing a boundary include only responses recorded inside that window. Cached input is included in input tokens, and reasoning is included in output tokens; neither is counted twice. Older logs use differences between cumulative counters. A task without token records is shown with an unknown cost.

**Percentage points are estimates**, calculated as a task's token share among local tasks multiplied by reported window usage. Codex does not provide an exact per-task quota charge or fixed subscription token budget. Model weights, caching, other devices/accounts and missing local sessions can make this allocation inaccurate. These are not API prices.

Claude Code tasks come from the transcripts under `%USERPROFILE%\.claude\projects` (or `CLAUDE_CONFIG_DIR`). A task is one prompt and the replies that follow it, including the subagents it started. Input counts fresh input, cache writes and cache reads; the details window shows cache reads separately. Cache reads may count less toward Claude limits than other tokens, so estimates for long-context tasks can be too high.

## Claude Code setup on Windows

1. Open **⋯ Options → Usage provider → Claude Code**.
2. Select **Set up Claude usage…**. This adds a status-line command to the user-level Claude settings. Use the widget's final location before setup; run setup again if you move the executable. If you set up Claude usage before the widget was renamed from `CodexUsageWidget.exe` to `TokenUsageTracker.exe`, run setup again from the new executable.
3. Open Claude Code, sign in with an eligible subscription, and wait for a response. The widget rereads the reported five-hour and weekly allowances every 15 seconds; **F5** rereads immediately.

Claude Code's [documented status-line data](https://code.claude.com/docs/en/statusline) supplies `rate_limits.five_hour` and `rate_limits.seven_day` for supported subscriptions after a response. These are subscription allowances, separate from context tokens or API dollar costs. An API key or gateway spend limit alone does not provide these subscription windows. Update Claude Code if your version does not report them.

The widget labels Claude readings **Claude Code snapshot**. The timestamp is when the bridge received the data, not the time of a fresh account request; a session that has not responded yet keeps the last reading, and a lower value for the same window from an idle session is ignored because usage within a window only rises. Closed Claude Code sessions cannot update it. A passed reset becomes unknown until Claude reports a new window. Missing windows never imply a full allowance. Claude Desktop alone does not supply this bridge's updates.

Setup honors `CLAUDE_CONFIG_DIR`, defaulting to `%USERPROFILE%\.claude`. It preserves unrelated settings, backs up the original `settings.json` to `settings.json.usage-widget.bak`, and leaves existing custom status lines untouched. It also sets the status line's `refreshInterval` to 60 seconds (an interval you already set is kept), because Claude Code otherwise stops updating the status line while a session waits on background subagents. If you set up Claude usage with an earlier version, run **Set up Claude usage…** again to add it. Project settings, managed policy, workspace trust, or disabled custom hooks can prevent the user-level bridge from running.

If you already have a custom status line, forward the original JSON to the widget from that script and discard its output. Read stdin once and reuse that input for your existing renderer. For example, in a PowerShell status-line script:

```powershell
$raw = [Console]::In.ReadToEnd()
$raw | & 'C:\path\to\TokenUsageTracker.exe' --claude-statusline | Out-Null
$data = $raw | ConvertFrom-Json
# Keep your existing rendering here, using $data.
```

The bridge stores only allowance percentages, reset times, the prompt cache's expiry time and re-cache token count, and a receipt timestamp in `<CLAUDE_CONFIG_DIR>\usage-widget\usage.json`. It does not store session metadata or read Claude credentials. Multiple Claude Code sessions share this local snapshot: a window with a new reset time replaces the stored one, and a partial limits update clears any window it does not report. Updates without any usable windows keep the previous reading, shown with its age, unless Claude explicitly reports subscription limits unavailable. The prompt cache shown belongs to the most recently updated session that supplied cache data. The cache line requires Claude Code v2.1.251 or later; in compact mode it appears in the card tooltip. If the widget was moved since setup, the status line points to the older copy and the widget asks you to run **Set up Claude usage…** again. To disconnect, remove the widget's `statusLine` entry, or restore your previous status-line value from the backup while keeping later unrelated settings edits.

Claude support does not start work on its own. Selecting Claude alone pauses Codex recovery and clears its pending queue; returning to Codex or to both tools reapplies your saved auto-resume preference and watches for new interruptions.

### Continuing a Claude Code session after a usage limit

When a usage limit stops a Claude Code session, the widget notices the error at the end of that session's transcript. Once the limit has reset, it shows a Windows notification that names the task and its folder. Click the notification to copy a PowerShell command that opens the folder and runs `claude --resume <session>`, then paste it into a terminal.

- The notification waits until every window that was full has reset, or until Claude Code reports room in a newer reading. A countdown alone never triggers it.
- Each interruption is announced once. A new prompt in that session cancels the notice.
- **⋯ → Claude sessions to resume** lists the sessions that can continue, with **Copy resume command** and **Dismiss**.
- Turn notices off with **⋯ → Notify when Claude can continue**. Interruptions from before you turned them on are ignored.

The widget never runs Claude Code itself. Recognising the usage-limit error relies on its wording in the transcript, which has not been confirmed against a real example yet.

## Usage data and privacy

Live usage requires an installed Codex executable and an existing ChatGPT sign-in. The widget discovers native CLI executables on `PATH`, in the standard Codex Desktop installation, or in an npm installation. Codex handles authentication and account requests through its [app-server protocol](https://learn.chatgpt.com/docs/app-server).

By default, local session records come from `%USERPROFILE%\.codex\sessions`. The widget honors `CODEX_HOME`; **Choose Codex data folder** selects another Codex home for both live reads and session monitoring. Settings and recovery metadata stay in `%LOCALAPPDATA%\TokenUsageTracker`, outside the repository. An existing `%LOCALAPPDATA%\CodexUsageWidget` folder from before the rename is moved there on first launch. Recovery stores chat and turn identifiers, workspace and execution settings, and a hashed account identifier; it does not copy chat transcripts or credentials. Claude notices store only session and error identifiers in `claude-resume.json` in the same folder. Claude Code transcripts are read locally for task lists and notices and are never copied or sent anywhere; the widget does not open Claude credentials.

The widget does not open `auth.json` or collect authentication tokens. Codex makes the authenticated network requests. With auto-resume enabled, Codex may execute work in the interrupted task's workspace. The dashboard opens in a browser only when selected.

Usage refreshes every 15 seconds. Failed live reads display **Last live reading** or **Local snapshot**, with the error in the tooltip. Cached readings never authorize recovery. After a reported reset passes, the display waits for a new reading instead of assuming the allowance has reset.

The [Codex usage dashboard](https://chatgpt.com/codex/settings/usage) is available for comparison. Codex protocol and session formats may change; unsupported records remain unscheduled. Automatic continuation watches local Desktop/CLI root chats, rather than cloud tasks or chats without local session records.

## Development

Run the local usage checks:

```powershell
dotnet run --project tests/UsageChecks/UsageChecks.csproj --configuration Release
```

These checks use temporary fixtures and a fake Codex process; they do not start model tasks. They also run on Linux; see [docs/cloud-environment.md](docs/cloud-environment.md) for Claude cloud sessions. Add `-- --live-rpc` to also verify a real read-only account usage query against the installed Codex.

Check resizing, provider switching, and Claude snapshot display, and render the minimum layouts on Windows without showing the window or starting account queries or task recovery:

```powershell
dotnet run --project tests/WindowChecks/WindowChecks.csproj --configuration Release
```

Layout screenshots are written to `.build/`.

Build and publish the portable executable. The script runs both check suites first and stops if the widget is running. Use `-Runtime win-arm64` for ARM64.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Build.ps1
```

The widget shows remaining plan usage; it does not estimate API dollar costs. Pace forecasts extrapolate the average pace since the window opened and are not a quota guarantee. This independent project is not affiliated with OpenAI or Anthropic.
