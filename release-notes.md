# Fedatather v0.3

Everything new since v0.2. Fedatather is still one portable folder with no installer: `Fedatather.exe` (395 KB) plus
the two WebView2 DLLs, about 1.25 MiB in total.

## New

- **Tablet sizes.** A new tablet button opens an 845 × 1024 portrait window; click again to turn it to 1126 × 768
  landscape. Split screen works in both: three pages side by side in landscape, two stacked in portrait.
- **Record the window as a GIF.** The circle button records only the Fedatather window, not whatever overlaps it.
  It takes one frame every 2 seconds by default; you can change that to 1 or 5 seconds in **Settings › Recording**.
  Recordings longer than a minute are saved as numbered one-minute parts.
- **Web to Markdown.** The **M↓** button saves the current page as a `.md` file, or as a ZIP with its pictures.
- **Bookmarks.** One book icon with **Work**, **Life** and **Others** groups and your own folders inside them. Saved
  web apps use the same bookmarks.
- **Black and white.** The half-filled circle (or **Ctrl+Shift+G**) turns the whole window grey, including pages,
  tabs and the terminal. Fedatather remembers the choice.
- **Settings › Web apps.** Change a saved app's window size and whether it starts pinned on top.

## Changed

- **The phone window is now 429 × 844** (it was 500 × 900), and every size shrinks proportionally to fit smaller
  displays. Phone and tablet each remember where you put them.
- **Links in saved web apps now open as a new tab in the main Fedatather window**, which is started if it isn't
  running. They used to open in your default browser.
- Web apps can now be fixed to tablet portrait or tablet landscape, as well as phone or full screen.
- When display scaling leaves too little room, the phone toolbar puts its buttons on another row instead of hiding
  them.

## Good to know

- The GIF format allows only a limited set of colours, so photos and gradients lose some colour detail in recordings.
- Bookmarks are stored as plain text in `%LOCALAPPDATA%\Fedatather\bookmarks.json`, next to the other settings files.
- Requirements are the same as before: Windows 10 or 11 (x64) with the Edge WebView2 Runtime, which Windows already
  includes.
