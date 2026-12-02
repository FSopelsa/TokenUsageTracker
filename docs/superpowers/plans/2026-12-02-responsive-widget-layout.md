# Responsive Widget Layout Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Let either Full or Compact view resize to stacked providers and then to percentage rings.

**Architecture:** Keep the existing provider reading flow and size settings. Reposition the provider groups and choose bar or ring presentation in `MainWindow.UpdateResponsiveLayout()`. Populate both presentations from the same `MainWindow.ShowWindow(...)` call.

**Tech Stack:** WPF, C#, .NET 10 for Windows, Windows layout checks.

**Spec:** `docs/superpowers/specs/2026-12-02-responsive-widget-layout-design.md`

## Global Constraints

- Use the existing WPF project and dependencies.
- Keep size settings and defaults compatible. Full and Compact still remember separate sizes.
- Use fake readings as in the existing tests. Leave usage collection, calculations, notifications, and taskbar behaviour outside this change.
- Keep menus, header dragging, mouse resize, and keyboard resize available.
- Follow the repository's `Agent` and `Why` trailer convention if making an implementation commit.

## Review Focus

- An old saved size still restores and lays out without clipping. Task 1 checks both default Both sizes and the old Compact minimum.
- A one-axis resize does not change the other dimension. Task 1 checks width-only stacking. Task 2 checks height-only ring mode.
- Shrinking and growing across a breakpoint retains the latest readings. Task 2 checks both directions from Full and Compact.
- True 0%, 100%, stale data, and missing data remain distinguishable. Task 2 checks all four cases with fake readings.
- At minimum size, the menu, view toggle, resize handle, and ring details remain accessible. Task 2 checks bounds and keyboard focus.

---

### Task 1: Reflow provider groups

**Files**

- Modify `src/TokenUsageTracker/MainWindow.xaml` and `src/TokenUsageTracker/MainWindow.xaml.cs`.
- Test in `tests/WindowChecks/Program.cs`.

**Interfaces**

- Keep `UpdateResponsiveLayout()`, `SetCompact(bool compact, bool save)`, and `ResizeWindow(double horizontal, double vertical)`.
- Put the existing bar controls in named `CodexGroup` and `ClaudeBlock` containers inside a shared provider grid. Keep the existing per-window control names for rendering and tests.

- [x] Add bounds assertions to the existing Both checks. At widths of 440 in Full and 432 in Compact, both groups start on the same row and `CodexGroup.Right <= ClaudeBlock.Left`. Drag to width 320 with zero vertical change, then assert `CodexGroup.Bottom <= ClaudeBlock.Top` and the height is unchanged. Check the same grouping and fit at the old 300 × 160 Compact minimum.
- [x] Run `dotnet run --project tests/WindowChecks/WindowChecks.csproj --configuration Release`. Expect the provider placement assertions to fail against the current layout.
- [x] Move both groups onto the shared grid. Start with a minimum width of 360 logical pixels for provider columns. Use one heading per provider. Give both groups room for two labelled bars with no label/value collision. Use the existing view setting for reset details and task controls when there is room. Replace tests for repeated provider prefixes with tests for the group headings.
- [x] Run the window checks again. Verify both default sizes and the sampled narrow sizes fit. Check that the existing single-provider and taskbar assertions still pass.

### Task 2: Add rings and lower the minimum size

**Files**

- Create `src/TokenUsageTracker/UsageRing.cs`.
- Modify `src/TokenUsageTracker/MainWindow.xaml`, `src/TokenUsageTracker/MainWindow.xaml.cs`, `tests/WindowChecks/Program.cs`, and the resize and Both sections of `README.md`.

**Interfaces**

- `UsageRing.SetReading(double? remaining, Brush numberBrush, Brush arcBrush, string details)` sets ring content and the accessible description. A null value paints an empty track with a muted dash. The ring is focusable and uses the same tooltip for hover and keyboard focus.
- Extend the private `Cell` record with `UsageRing Ring`. `ShowWindow(...)` supplies the existing colours, a usable remaining percentage, and details specific to that window. Use the existing reset and forecast strings where available.
- Name the four ring controls `PrimaryRing`, `SecondaryRing`, `ClaudePrimaryRing`, and `ClaudeSecondaryRing`.

- [x] Extend the existing render helper to check whichever controls are visible. Starting in each view, drag Both to 128 × 92 and each single-provider mode to 128 × 60. Assert that the expected rings, view toggle, menu, and resize handle fit. Test a 430 × 92 Both window for horizontally grouped rings and a 210 × 220 Both window for stacked bars. Verify changing only height leaves width intact. Increase space again and confirm that the original bar readings return.
- [x] Exercise each ring state through the existing fake-reading path. Assert that 100% draws a complete arc, 0% draws an empty track and displays `0%`, and expired, stale, or missing data displays a dash with an appropriate detail message. Check that the tooltip and accessible description identify provider and window and expose the exact available reading and reset information. Confirm Tab navigation reaches the rings and the resize handle at minimum size. Use the handle's arrow keys to grow the window.
- [x] Run the window checks. Expect the new minimum, presentation, or ring assertions to fail before the feature is present.
- [x] Implement a roughly 30-pixel ring with a background track and clockwise fill using WPF drawing primitives. Handle 100% as a full circle. Start with 10-pixel text. Use whole percentages inside the ring, rounded down as on the tray, with the exact reading in its tooltip. Reuse the existing per-provider bar and warning colours.
- [x] Show the rings when the width or height cannot fit the bar layout. Use 128 × 92 as the Both minimum and 128 × 60 for a single provider, subject to fit checks. Trim card margins, padding, group gaps, and header dimensions in ring view. Keep the grouped provider names visible in Both. For tall windows, keep the controls together near the top. For wide short Both windows, reuse the provider columns.
- [x] Run both verification commands below. Inspect the minimum and wide-short screenshots in `.build/`, including all four rings, and check full-width details return when the widget grows. Adjust the provisional sizes if content clips. Document the verified sizes and behaviour in `README.md`, then run `git diff --check`.

```powershell
dotnet run --project tests/WindowChecks/WindowChecks.csproj --configuration Release
dotnet run --project tests/UsageChecks/UsageChecks.csproj --configuration Release
```

Baseline after pulling remote `main` at `4fa8174`: 287 window checks and 176 usage checks passed.
