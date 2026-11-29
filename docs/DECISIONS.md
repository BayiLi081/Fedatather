# Decisions

One line per accepted, rejected or removed feature, and per budget change. Newest first.
Rejections matter most: they keep the same idea from being proposed again.

Format: `- YYYY-MM-DD — ACCEPTED | REJECTED | REMOVED | BUDGET — what — why`

## Log

- 2026-11-25 — ACCEPTED — window widths +10% (phone 429 × 844, tablet 845 × 1024, landscape 1126 × 768);
  tablet portrait splits into two rows like phone, landscape keeps three columns; saved web apps open links as
  a new tab in the main Fedatather window (started if none runs) instead of the default browser — user request.

- 2026-11-23 — ACCEPTED — dedicated tablet button: first click portrait 768 × 1024, next clicks turn it between
  portrait and landscape 1024 × 768; the size button / F11 now toggle phone ↔ full screen; "Tablet landscape
  (fixed)" for web apps — user approved after the cost analysis (one more title-row button, a fourth size).
  Landscape also gives split screen usable ~340 px panes. Portrait and landscape share one remembered position.
- 2026-11-23 — ACCEPTED — GIF interval setting (Settings › Recording: 1, 2 or 5 s; default 2 s, was 0.5 s) —
  2 fps recordings were too large; user approved the setting despite the "one good default" principle. Three
  fixed choices only, no free-form value.
- 2026-11-23 — ACCEPTED — 390 × 844 phone and 768 × 1024 tablet windows, fitted proportionally to the screen,
  plus browser-window GIF recording at 0.5-second intervals in sequentially numbered one-minute parts — user approved the minimal proposal and waived
  the two-week wait; revises the founding two-size decision. Reuse size controls, add one recording control,
  use existing framework assemblies only, and retain the 450 KB / 10,000-line budgets.

- 2026-11-18 — ACCEPTED — editable saved web-app window mode and pinned state in Settings — directly corrects
  occasional launch presets without making URLs, names, icons or other web-app fields configurable.
- 2026-11-16 — BUDGET — exe ≤ 450 KB, source ≤ 10,000 lines (`src/*.cs` + `src/scripts/*`) — set just above
  the current 415 KB / ~9,200 lines, leaving room for fixes but not for a large new feature.

## Founding decisions (already true in the code)

- ACCEPTED — WebView2 from Windows instead of bundled Chromium — keeps the app around 1.2 MiB with no installer.
- ACCEPTED — Two window sizes only (phone, full screen) — no free resizing logic or layout options.
- ACCEPTED — Five live tabs, older ones fold — bounded memory, no tab-management features needed.
- ACCEPTED — Desktop user agent always — one rendering path to test.
- REJECTED — Extensions / add-on API — turns a small app into a platform.
- REJECTED — Accounts and sync — needs a server, conflicts with local-only data.
