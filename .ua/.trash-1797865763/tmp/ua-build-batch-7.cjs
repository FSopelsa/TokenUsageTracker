const fs = require("fs");
const S = "file:src/TokenUsageTracker/";
const nodes = [
  { id: "document:.omni/project.md", type: "document", name: "project.md", filePath: ".omni/project.md",
    summary: "Project profile card with front-matter title and status, a product summary, unique selling points, links to the README, AGENTS.md and design specs, and a key-files map pointing readers to MainWindow.xaml.cs as the starting point.",
    tags: ["documentation", "overview", "project-profile", "onboarding"], complexity: "simple" },
  { id: "document:.projectmem/issues/0001-responsive-both-view-can-clip-stacked-bars-near.md", type: "document", name: "0001-responsive-both-view-can-clip-stacked-bars-near.md", filePath: ".projectmem/issues/0001-responsive-both-view-can-clip-stacked-bars-near.md",
    summary: "Project-memory issue record (#0001) logging that the responsive Both view could clip stacked bars near 190 x 150, the attempt that reserved height for two-line metric headings, and the fix that picks rings below 170 px and shows the footer at 210 px or above.",
    tags: ["documentation", "issue-log", "responsive-layout", "bug-fix"], complexity: "simple" },
  { id: "document:.projectmem/issues/0002-ring-details-reuse-one-decimal-bar-text-causing.md", type: "document", name: "0002-ring-details-reuse-one-decimal-bar-text-causing.md", filePath: ".projectmem/issues/0002-ring-details-reuse-one-decimal-bar-text-causing.md",
    summary: "Project-memory issue record (#0002) logging that ring tooltips and accessibility text reused one-decimal bar text so 99.96 percent showed as 100 percent, and the fix that formats the underlying remaining percentage independently.",
    tags: ["documentation", "issue-log", "accessibility", "bug-fix"], complexity: "simple" },
  { id: "file:NuGet.Config", type: "file", name: "NuGet.Config", filePath: "NuGet.Config",
    summary: "NuGet configuration that clears all inherited package sources and restores only from nuget.org, keeping builds reproducible and cloud network access limited to api.nuget.org.",
    tags: ["configuration", "build-system", "package-management", "security"], complexity: "simple",
    languageNotes: "The <clear /> element removes machine-level and user-level feeds, so restore cannot pull from an unexpected source." },
  { id: "document:docs/cloud-environment.md", type: "document", name: "cloud-environment.md", filePath: "docs/cloud-environment.md",
    summary: "Guide to configuring a Claude Code cloud environment for the repo: paste scripts/cloud-setup.sh as the setup script, use Trusted network access, add no secrets, set .NET telemetry variables, and run the usage checks and a Windows-targeted WindowChecks build on Linux.",
    tags: ["documentation", "cloud-environment", "development", "security"], complexity: "simple" },
  { id: "document:docs/superpowers/plans/2026-11-13-codex-and-claude-together-plan.md", type: "document", name: "2026-11-13-codex-and-claude-together-plan.md", filePath: "docs/superpowers/plans/2026-11-13-codex-and-claude-together-plan.md",
    summary: "19-task implementation plan for showing Codex and Claude Code together in a Both view, with full draft code for settings, colour palettes, taskbar and tray badges, Claude transcript reading, resume notices, task lists, window layout, usage and window checks, README and AGENTS.md updates, CI and merge.",
    tags: ["documentation", "implementation-plan", "multi-provider", "design"], complexity: "complex",
    languageNotes: "Each task embeds the exact replacement C# or XAML for its file plus a verify step, so the plan doubles as a reviewed diff." },
  { id: "document:docs/superpowers/plans/2026-12-02-responsive-widget-layout.md", type: "document", name: "2026-12-02-responsive-widget-layout.md", filePath: "docs/superpowers/plans/2026-12-02-responsive-widget-layout.md",
    summary: "Two-task implementation plan for the responsive widget layout: reflow Codex and Claude provider groups into a shared grid that stacks when narrow, then add UsageRing percentage rings and lower minimum sizes to 128 x 92 (Both) and 128 x 60 (single provider), with WindowChecks assertions.",
    tags: ["documentation", "implementation-plan", "responsive-layout", "wpf"], complexity: "moderate" },
  { id: "file:scripts/Build.ps1", type: "file", name: "Build.ps1", filePath: "scripts/Build.ps1",
    summary: "Build script that checks for the .NET SDK and a running widget, runs the UsageChecks and WindowChecks suites, then publishes TokenUsageTracker as a self-contained single-file executable for win-x64 or win-arm64 into dist/.",
    tags: ["build-system", "script", "entry-point", "deployment"], complexity: "simple",
    languageNotes: "Uses a ValidateSet param attribute to restrict the runtime identifier and checks $LASTEXITCODE after each native dotnet call because $ErrorActionPreference does not stop on native command failures." },
  { id: "file:scripts/cloud-setup.sh", type: "file", name: "cloud-setup.sh", filePath: "scripts/cloud-setup.sh",
    summary: "Bash setup script for the Claude cloud environment that installs dotnet-sdk-10.0 from Ubuntu's signed archive only when no 10.x SDK is present, with .NET telemetry and logo opt-outs set.",
    tags: ["script", "cloud-environment", "setup", "build-system"], complexity: "simple",
    languageNotes: "set -euo pipefail plus an idempotent SDK check makes the script safe to rerun." },
];
const E = [];
const add = (s, t, type, w) => E.push({ source: s, target: t, type, direction: "forward", weight: w });
const doc = (s, t) => add(s, t, "documents", 0.5), rel = (s, t) => add(s, t, "related", 0.5);
const omni = "document:.omni/project.md";
["MainWindow.xaml.cs","App.xaml.cs","UsageReader.cs","CodexClient.cs","ClaudeUsage.cs","ResumeController.cs","ClaudeTranscripts.cs"].forEach(f => doc(omni, S + f));
doc(omni, "file:scripts/Build.ps1");
["document:README.md","document:AGENTS.md","document:docs/cloud-environment.md",
 "document:docs/superpowers/specs/2026-10-22-live-usage-auto-resume-design.md",
 "document:docs/superpowers/specs/2026-11-03-claude-cache-and-pace-design.md",
 "document:docs/superpowers/specs/2026-11-13-codex-and-claude-together-design.md",
 "document:docs/superpowers/specs/2026-12-02-responsive-widget-layout-design.md"].forEach(t => rel(omni, t));
const respPlan = "document:docs/superpowers/plans/2026-12-02-responsive-widget-layout.md";
const i1 = "document:.projectmem/issues/0001-responsive-both-view-can-clip-stacked-bars-near.md";
doc(i1, S + "MainWindow.xaml.cs"); rel(i1, respPlan);
const i2 = "document:.projectmem/issues/0002-ring-details-reuse-one-decimal-bar-text-causing.md";
doc(i2, S + "MainWindow.xaml.cs"); doc(i2, S + "UsageRing.cs"); rel(i2, respPlan);
add("file:NuGet.Config", "config:src/TokenUsageTracker/TokenUsageTracker.csproj", "configures", 0.6);
const cloud = "document:docs/cloud-environment.md";
doc(cloud, "file:scripts/cloud-setup.sh"); doc(cloud, "file:scripts/Build.ps1"); doc(cloud, "pipeline:.github/workflows/windows.yml"); rel(cloud, "file:NuGet.Config");
const both = "document:docs/superpowers/plans/2026-11-13-codex-and-claude-together-plan.md";
["WidgetSettings.cs","UsageColors.cs","TaskbarReading.cs","TaskHistory.cs","ClaudeTranscripts.cs","ClaudeResumeNotices.cs","TrayBadge.cs","MainWindow.xaml","MainWindow.Tasks.cs","MainWindow.xaml.cs"].forEach(f => doc(both, S + f));
["document:docs/superpowers/specs/2026-11-13-codex-and-claude-together-design.md","document:README.md","document:AGENTS.md","pipeline:.github/workflows/windows.yml"].forEach(t => rel(both, t));
["MainWindow.xaml","MainWindow.xaml.cs","UsageRing.cs"].forEach(f => doc(respPlan, S + f));
rel(respPlan, "document:docs/superpowers/specs/2026-12-02-responsive-widget-layout-design.md"); rel(respPlan, "document:README.md");
add("file:scripts/Build.ps1", "config:src/TokenUsageTracker/TokenUsageTracker.csproj", "depends_on", 0.6);
fs.writeFileSync(".ua/intermediate/batch-7.json", JSON.stringify({ nodes, edges: E }, null, 2));
