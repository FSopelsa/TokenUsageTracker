# Responsive widget layout

Date: 2026-12-02

Status: implemented and merged into `main` on 2026-12-02 (`1305f48`)

## Intent

Let the widget fit beside other windows while keeping the remaining usage for Codex and Claude readable at a glance. Shrink the widget directly from either Full or Compact view.

## Approaches

- **Resize from either view (chosen).** Fit providers side by side at wide sizes, stack them as the window narrows, and show rings at the smallest sizes. This gives either starting view access to the full size range in one drag. Keep the existing button as a shortcut between remembered Full and Compact sizes.
- **Resize within Compact only.** Keep the Full size limits and add stacking and rings inside Compact. This keeps the two views more distinct and adds a button press before the window can reach its smallest size.

## Layout

- **Wide.** In Both mode, put Codex on the left and Claude on the right. Each group shows the 5-hour and weekly windows. Keep the current Full details and Compact summary where they fit.
- **Narrow.** Put Codex above Claude. Give each provider one heading and keep its two labelled percentages and bars when there is room.
- **Smallest.** Replace each visible bar with a ring around the remaining percentage. In narrow Both mode, keep two identifiable provider rows with two rings each. In single-provider mode, use one row with two rings. Give each ring a tooltip on hover and keyboard focus with provider, window, remaining usage, and the available reset or status text. Keep the existing usage colours. Show missing or stale values as a muted dash with an empty ring, distinct from a real 0%.
- **Sizing proposal.** Aim for about **128 × 92 Windows logical pixels** in Both mode, down from the first mockup’s 143 × 102. Reduce card padding, row gaps, and header size first. Use the smallest dimensions that pass readability and fit checks, including at 100% in each ring. The exact breakpoints follow the space the content needs. Width controls provider placement. Width and height together determine whether there is room for the bars. Resizing leaves the other dimension under the user’s control.
- Preserve menu access, dragging the widget by its header, and resizing with the mouse or keyboard. Keep settings compatible with existing saved sizes. Usage collection, calculations, notifications, and taskbar behaviour are outside this change.

## Verification

Extend the Windows layout checks with sample readings for both providers and each single-provider mode. Cover resizing down and back up from Full and Compact, both minimum sizes, wide-but-short and narrow-but-tall windows, accessible ring details, and empty and full rings. Check that controls and percentages fit at the minimum. Use fake readings as in the existing tests.
