# Fedatather: rules for coding agents

These rules apply to every coding agent working in this repo (Claude Code, Codex, GitHub Copilot, and others).
This file is the single source; `CLAUDE.md` and `.github/copilot-instructions.md` point here.

Fedatather is a featherweight Windows browser on WebView2. C# 5 (.NET Framework 4.x `csc`, no NuGet beyond the
WebView2 SDK), WinForms, page scripts in `src/scripts/` embedded as resources.

- Build: `powershell -ExecutionPolicy Bypass -File .\build.ps1` (also runs the size budget check)
- Tests: `powershell -ExecutionPolicy Bypass -File .\tests\run.ps1`
- Budget check alone: `powershell -ExecutionPolicy Bypass -File .\tools\Check-Budget.ps1`

## Feature discipline (most important rule)

This project values staying small over having features. Read `docs/SCOPE.md` before adding anything.

- **Never add what wasn't asked for:** no extra features, settings, toggles, toolbar buttons, shortcuts,
  menu items, files or dependencies "while you're here". No speculative options or config flags.
- **New feature requested → argue first, code later.** Before writing any code, reply with:
  1. the problem it solves and how often it actually happens,
  2. the smallest version that solves it (and whether an existing feature could be extended instead),
  3. the cost: rough lines added, exe size, new settings/UI, new dependencies,
  4. any conflict with the "What it is not" list in `docs/SCOPE.md`, and whether `docs/DECISIONS.md` already
     rejected it,
  5. your honest recommendation, including "don't build it" or "park it in docs/IDEAS.md".
  Then wait for an explicit go-ahead. If you are running unattended (for example assigned an issue or task with
  no one to ask), don't implement a new feature: write this analysis as your result, or add the idea to
  `docs/IDEAS.md`, and stop.
- **Feature ideas you have yourself** go into `docs/IDEAS.md` as a suggestion to the user, never into code.
- **Accepted, rejected or removed features** get a line in `docs/DECISIONS.md`.
- **Budgets:** `tools/Check-Budget.ps1` caps exe size and source lines. Never raise a budget to make a change fit
  unless the user explicitly says so; prefer removing or simplifying code. Report the budget output after building.
- **Prefer subtraction:** when fixing or changing something, look for code that can be deleted or merged.
- Bug fixes, simplifications and removals don't need the feature check above.

## Code conventions

- C# language version 5 (`/langversion:5`): no string interpolation, `=>` members, `?.`, or `nameof`.
- No new assembly references or third-party code without an accepted entry in `docs/DECISIONS.md`.
- User-visible features are documented in README.md; keep it in sync, and remove docs for removed features.
