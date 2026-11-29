# Scope

Fedatather is a featherweight Windows browser for everyday reading and quick grabs. It stays small on purpose.
Every proposed feature is checked against this page first.

## What it is

- A thin shell around the WebView2 engine that already ships with Windows. No bundled Chromium, no installer.
- Four fixed window sizes (phone, tablet portrait and landscape, full screen), a few live tabs, split screen, pin on top.
- A handful of one-click tools for things done many times a day: save a site as an app, grab images and tables,
  page to Markdown, a silent window-to-GIF recorder (one frame every 1, 2 or 5 seconds), translate or ask AI about a selection, saved passwords, clear browsing data, a terminal.

## What it is not

- **Not an extension platform.** No add-on API, no user scripts, no plugin loader.
- **Not a sync service.** No accounts, no cloud, no telemetry. Data stays on this machine.
- **Not a Chrome or Edge replacement.** If a task needs a full browser, use one.
- **Not configurable for its own sake.** No themes, no layout options, no toggles for things that should just
  have one good default.
- **Not a toolkit for everything.** If Windows, the website itself or another small app already does it well,
  Fedatather doesn't.

## Principles

1. **One good default beats an option.** Each setting doubles the states to test.
2. **Fix and simplify before adding.** Deleting a feature is a valid release.
3. **Real pain only.** A feature needs a moment when its absence actually got in the way during real use.
   "It would be nice" or "it's easy to add" is not enough.
4. **Stay inside the budgets** in [`tools/Check-Budget.ps1`](../tools/Check-Budget.ps1). Raising one is a
   deliberate decision, recorded in [DECISIONS.md](DECISIONS.md).

## How a feature gets in

1. Write it in [IDEAS.md](IDEAS.md) with today's date and the real moment that prompted it.
2. Wait at least **two weeks**. If it still matters, write a one-paragraph case: problem, how often,
   smallest version, cost (lines, exe size, new settings), and what it could replace.
3. Accept or reject it in [DECISIONS.md](DECISIONS.md) with the reason. Only then write code.

Bug fixes, simplifications and removals skip this process.

## Pruning

At each release, list the features you haven't used since the last one. Remove or merge at least one of them,
or write down in DECISIONS.md why each one stays.
