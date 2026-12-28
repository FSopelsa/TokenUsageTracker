# projectmem - TokenUsageTracker

_Last updated: 2026-12-28_

## Project purpose
A small desktop widget that shows the remaining usage in your Codex plan, including reset times for the current and weekly windows.

## Recent issues
- [DONE] #0002 Ring details reuse one-decimal bar text, causing a 99.96 percent remaining reading to appear as 100 percent in the tooltip and accessibility description. [src/TokenUsageTracker/MainWindow.xaml.cs] (fixed)
- [DONE] #0001 Responsive Both view can clip stacked bars near 190 × 150 if the ring breakpoint ignores two-line metric headings. [src/TokenUsageTracker/MainWindow.xaml.cs] (fixed)

## Decisions
- In either Full or Compact view, resize Both mode from side-by-side providers to stacked providers, then usage rings at the smallest sizes. Keep the existing size toggle as a shortcut. [src/TokenUsageTracker/MainWindow.xaml]

## Notes
- New feature: Add percentage rings at the widget minimum size [src/TokenUsageTracker/MainWindow.xaml.cs]
- Merge: Merge responsive usage widget layout
- Merge: Merge branch 'main' of https://github.com/FSopelsa/TokenUsageTracker

## Key files
- `src/TokenUsageTracker/MainWindow.xaml.cs`
- `src/TokenUsageTracker/MainWindow.xaml`
- `tests/WindowChecks/Program.cs`
- `src/TokenUsageTracker/UsageRing.cs`
- `docs/superpowers/plans/2026-12-02-responsive-widget-layout.md`
- `README.md`
- `//github.com`

## Open questions
- None logged yet.
