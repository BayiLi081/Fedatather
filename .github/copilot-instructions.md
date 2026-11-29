# Copilot instructions

The full rules for coding agents are in `AGENTS.md` at the repo root. Read and follow it; it wins over this file.
The rules below are the essentials, repeated here in case `AGENTS.md` isn't loaded.

- This project values staying small over having features. See `docs/SCOPE.md`.
- Never add features, settings, toolbar buttons, shortcuts, files or dependencies that weren't asked for.
- When asked for a new feature, don't write code first. Reply with: the problem and how often it happens,
  the smallest version, the cost (lines, exe size, new settings/UI, dependencies), any conflict with
  `docs/SCOPE.md` or a rejection in `docs/DECISIONS.md`, and your recommendation. Wait for an explicit go-ahead.
  When working unattended on an issue, write that analysis instead of implementing a new feature.
- Your own feature ideas go in `docs/IDEAS.md`, not in code.
- `tools/Check-Budget.ps1` (run by `build.ps1`) caps exe size and source lines. Never raise a budget unless the
  user explicitly says so; remove or simplify code instead.
- Bug fixes, simplifications and removals don't need this check.
- C# 5 only (`/langversion:5`): no string interpolation, `=>` members, `?.`, or `nameof`.
