[![Downloads](https://chrisdfennell.github.io/img/badges/pickets.svg)](https://github.com/chrisdfennell/Pickets/releases)
[![.NET 8](https://chrisdfennell.github.io/img/badges/pickets-net.svg)](https://dotnet.microsoft.com/download/dotnet/8.0)
![WPF](https://chrisdfennell.github.io/img/badges/pickets-wpf.svg)
![Windows 10 and 11](https://chrisdfennell.github.io/img/badges/pickets-windows.svg)
![x64 and ARM64](https://chrisdfennell.github.io/img/badges/pickets-arch.svg)
[![MIT license](https://chrisdfennell.github.io/img/badges/pickets-license.svg)](LICENSE)
[![Newest release](https://chrisdfennell.github.io/img/badges/pickets-release.svg)](https://github.com/chrisdfennell/Pickets/releases)
[![GitHub stars](https://chrisdfennell.github.io/img/badges/pickets-stars-small.svg)](https://github.com/chrisdfennell/Pickets/stargazers)
[![Open issues](https://chrisdfennell.github.io/img/badges/pickets-issues.svg)](https://github.com/chrisdfennell/Pickets/issues)

# Pickets

*Formerly **OpenFences**.* A free, open-source alternative to Stardock Fences.

**Website:** [pickets.win](https://pickets.win/) · [Privacy policy](https://pickets.win/privacy.html) · [Download](https://github.com/chrisdfennell/Pickets/releases/latest)

Pickets organizes your Windows desktop into movable, resizable **fences**. Your real desktop items show up as tiles inside fences. Nothing is copied or moved and no shortcuts are created: a fence only decides where each desktop item appears, and quitting Pickets brings your normal desktop back. Until you put items in a fence (or let Auto-Import do it), Pickets leaves your desktop alone.

![Pickets in action: fences with tabs, rolling a fence up, searching every fence, Quick Look, a live system monitor with a tile added and a warning color, picture and video backgrounds, and light and dark](Pickets/Docs/pickets-tour.gif "Pickets in action")

> Not affiliated with or endorsed by Stardock. “Fences” is a trademark of its respective owner. Pickets is an independent project, written from scratch in C#.

---

## 📦 Install

Requires Windows 10 or 11. No .NET installation is needed.

- **Installer (recommended):** from the [latest release](https://github.com/chrisdfennell/Pickets/releases/latest), pick one:
  - **Just for you:** `Pickets-x64-user.msi` (most PCs) or `Pickets-arm64-user.msi` (ARM devices such as Snapdragon laptops). No admin prompt, now or for updates. Installs to `%LocalAppData%\Programs\Pickets`.
  - **For everyone on this PC:** `Pickets-x64.msi` or `Pickets-arm64.msi`. Windows asks for admin permission when installing and updating. Installs to `C:\Program Files\Pickets`.
  - To switch kinds, uninstall the one you have, then install the other: your fences and settings stay.
- **Portable:** `Pickets-x64-portable.exe` or `Pickets-arm64-portable.exe`, a single file: put it anywhere and run it.
- **winget:** `winget install chrisdfennell.Pickets` installs Pickets for everyone on this PC (the for-everyone installer, so Windows asks for admin permission); `winget upgrade chrisdfennell.Pickets` updates it, as does Pickets itself.

After that, Pickets checks GitHub for new versions and installs them when you say so.

**Upgrading from OpenFences?** Install Pickets over it (or accept the update OpenFences offers). Your fences, settings and saved layouts move over automatically the first time Pickets starts. Start it once from the Start menu after the update; older versions can't restart the app under its new name.

---

## ✨ Features

### Organize

- **Fences hold your real desktop items.** Each desktop item shows in exactly one fence; anything not in another fence lives in the **Desktop** fence.
- **Tabs inside fences.** Split a busy fence into tabs (fence menu → **Add tab…**). Click a tab or press **Ctrl+Tab** to switch, drag tiles onto a tab to move them, right-click a tab to rename or delete it.
- **Folder portals.** A fence that shows any folder live, including on USB drives and network shares: if the folder can't be reached it shows as unavailable and comes back by itself once it can. Double-click a subfolder to browse into it (with a back button and breadcrumbs); point it at another folder with **Change folder…** or by dropping a folder on it. **Filter…** narrows it to certain files (`.pdf`, `screenshot*`) and/or what changed recently, for a "Recent downloads" or "This week's screenshots" fence.
- **Recent files.** One click on the Home page adds a fence of the files you opened lately, newest first.
- **Auto-Import.** One click sorts your desktop into **Apps**, **Documents** and **System** fences. Fences created this way show their names in your language unless the name is taken. Existing fences keep their names. Rename an imported fence to give it a name that stays the same in every language.
- **Auto-organize rules.** New desktop files go straight to the right fence, by type (apps, folders, file extensions), name (`invoice*`), age (not changed in 30 days) or size (larger than 100 MB), and the Desktop fence can be re-sorted on demand.
- **Drag tiles anywhere.** Onto another fence to move them, within a fence to arrange your own order, or into Explorer, email or any app as real files. Files dragged in from elsewhere can be moved onto the desktop or added as a shortcut.
- **Move to fence.** Right-click tiles → **Move to fence…** (another fence, or one of its tabs) or **Move to new fence**, which creates a fence right beside the current one holding the selection.
- **Select across fences.** Left-drag on empty desktop to lasso items in several fences; Ctrl+click and rubber-band selection work inside a fence.
- **Undo.** **Ctrl+Z** in a fence undoes the last organizing step: moving or rearranging tiles, **Remove from fence**, tab changes, a deleted fence, Auto-Import. The tray menu's **Undo** says what it will undo. Up to 30 steps per session; files sent to the Recycle Bin come back from there.
- **Close or delete.** ✕ closes a fence and it stays closed (it keeps its items) until you reopen it from the Pickets window; **Delete Fence…** removes it and its items go back to the Desktop fence. Nothing on your disk is deleted either way.

### Find and open

- **Fences in front of your windows.** **Ctrl+Alt+Space** brings every fence above your open apps, so you can use them without minimizing anything. Click another window or press Esc and they go back.
- **Open all.** The fence menu's **Open all** opens everything in a fence (or tab) at once, e.g. a "Work" fence that starts your work apps. **Close all** is the other half: it closes the running apps the fence starts, the same as clicking each window's X, so apps still ask to save your work.
- **Search every fence.** **Ctrl+Alt+F** searches every fence and tab: matches are listed (Enter opens one), fences come to the front and everything else fades out.
- **Quick Look.** Press **Space** on a tile for a large preview: pictures, video and audio with sound, text and code, or file details. Arrow keys step through the fence; Enter opens.
- **The real Windows right-click menu.** Open with, Send to, Properties and menu entries other apps add, plus **Remove from fence**. **Rename** (or F2) renames the actual file, and it stays in its fence, as do files renamed in Explorer or saved by apps such as Office.
- **Keyboard friendly.** Arrow keys, Home/End and type-a-letter move through a fence; Space previews, Enter opens, Delete recycles, F2 renames, Esc clears the selection, Backspace goes up a folder in a portal.

### Watch your PC

![A system monitor fence with CPU, memory, GPU, per-core, network, disk activity, drive space and battery tiles, next to a compact list-view monitor](Pickets/Docs/screenshot-monitor.webp "System monitor fences")

- **System monitor fences.** Live readings on your desktop, as tiles with a graph of the last few minutes: **CPU**, **CPU cores** (a bar for each core), **memory**, **GPU**, **disk space** for any drive, **disk activity** (read and write speed), **network** speed, **network info** (connection name and IP address), **battery** and a **clock**.
- **Make it yours.** Add, remove, rename and reorder tiles, and turn any tile's graph off: from the fence menu (**Add tile**, **Edit tiles…**), by right-clicking a tile, or in **Settings → System monitor**. Switch a monitor to a compact list with **View → List**, change the tile size, or give it a color, glass or a background like any fence.
- **Warning colors.** Readings turn amber, then red, when the CPU, GPU or memory is busy, a drive is nearly full or the battery is low.
- **One click to the details.** Double-click a tile (or press Enter) to open Task Manager, the drive in Explorer, or the matching Windows settings.
- **Local and public IP.** Network info shows your local address, and your public one too if you turn on **Show public IP** (Settings → System monitor, or the tile's right-click menu). That's the one reading that comes from outside your PC: Pickets asks Cloudflare's icanhazip.com, which sees your address. It's off until you turn it on, and then asks only when your connection changes or every 15 minutes.
- **Light on your PC.** Readings come from Windows itself (no extra software, no admin rights) every 1 to 10 seconds, as you choose. A monitor only reads what its tiles show; rolled up, it only keeps its graphs up to date, and it reads nothing at all while it's hidden or closed, while the PC is locked, or while a fullscreen app or game is in front.
- **Add one** from the Home page, the tray, **Settings → System monitor**, or by right-dragging a box on the desktop.

### Make it yours

- **Language.** Choose **Settings → General → Language**, then quit and reopen Pickets. Besides English, Pickets speaks [26 languages](docs/TRANSLATING.md): Chinese (Simplified and Traditional), Czech, Danish, Dutch, Finnish, French (France and Canada), German, Hungarian, Indonesian, Italian, Japanese, Korean, Norwegian, Polish, Portuguese (Portugal and Brazil), Romanian, Russian, Spanish (Spain and Latin America), Swedish, Turkish, Ukrainian and Vietnamese. The built-in Desktop fence shows its name in your language unless another fence already has that name.
- **Light or dark.** Pickets follows Windows' light or dark app mode, or pick one in Settings. The Pickets window, menus, dialogs and fences all switch; fences keep any color you gave them, with text that stays readable.
- **Style each fence.** Colors (presets or any custom color), title size, transparency, **frosted glass**, or a **picture or looping video background** (fill, fit or stretch, optional darkening, sound on or off per video).
- **Thumbnails.** Pictures and videos show a preview instead of a generic icon; file extensions can be hidden. Hover a tile for its full name, type, size, date and folder.
- **Icons or a list.** Fence menu → **View → List** shows one compact row per item with its size and date, handy for long fences and portals.
- **Left or centered.** Fence menu → **Alignment → Centered** puts a fence's icons in the middle when they don't fill its width.
- **Size things quickly.** **Ctrl + mouse wheel** over a fence changes its icon size; **Fit to contents** (fence menu) sizes the fence to its tiles, and **Keep fitted to contents** makes it grow and shrink with them. Rolled-up fences show how many items they hold.
- **Roll up and peek.** Double-click a title to roll a fence up; rest the mouse on it (or drag files over it) to open it until you move away.
- **Snap and align.** Fences snap to screen edges and to each other while you move or resize them, with an optional grid. Hold **Alt** to move freely. Lock a fence to stop accidental moves.
- **Stacks.** Fences snapped one under another stay together: rolling one up pulls the ones below it up. Dragging a title bar moves just that fence; **Alt**-drag moves the whole stack (or turn on **Drag the whole stack** in Settings to swap the two). Turn on **One open fence per stack** for an accordion that keeps a tall column compact.

### Stays out of your way

- **One home for everything.** The Pickets window lists every fence with its state (shown, rolled up, closed) and buttons to open, close, locate or delete it, plus quick actions, a **Settings** page with simple switches, and About. It hides to the system tray and reopens where you left it.
- **Start with Windows.** Turn it on in **Settings → General** to show your fences and tray icon when you sign in. **Start silently** keeps the main window hidden. It's on by default when you first enable startup. If you used **Start with Windows** before upgrading, the window still opens at sign-in until you turn on **Start silently**. You can always open the window from the Start menu or by double-clicking the tray icon.
- **Still there on Show desktop.** Press **Win+D** (or click the far corner of the taskbar) and your fences stay on the desktop instead of disappearing with your windows.
- **Global shortcuts.** **Ctrl+Alt+H** hides or shows all fences from anywhere; all four shortcuts (hide or show, search, fences in front, next profile) can be changed in Settings.
- **Multi-monitor aware.** Each fence remembers where you put it for every monitor setup (docked, undocked, projector) and is never left off-screen.
- **Desktop profiles.** Keep several fence arrangements, such as Work and Home, and switch from the Home page, the tray, **Ctrl+Alt+P**, or automatically at a time of day.
- **Layouts you can undo.** Save and restore whole layouts; one is saved automatically before big changes such as Auto-Import. **Export** and **Import** move your fences and rules to another PC.
- **Sharp on every monitor.** Fences and windows render at each monitor's own scaling, so a 150% laptop next to a 100% monitor looks crisp on both.
- **Updates itself.** Checks GitHub shortly after it starts and once a day, shows what's new and installs on request, keeping your fences. Just-for-you installs update without an admin prompt; for-everyone installs show one Windows permission prompt. Can be turned off.
- **Safe settings.** Saved continuously with a backup copy that's restored automatically if the file is ever damaged.
- **Accessible.** Press **F1** for every keyboard shortcut. Screen readers such as Narrator read each fence and tile (with its position and whether it's selected), **F6** moves between fences, and rolling up, switching tabs and undo are announced. Under a Windows high-contrast theme, fences, menus and the Pickets window use the theme's own colors.

---

## 📷 Screenshots

![Fences on the desktop: Apps, a Documents fence with Work and Personal tabs, System, a Projects folder portal, a rolled-up Archive fence, a Recent files fence in list view and a PC system monitor](Pickets/Docs/screenshot-desktop.webp "Fences on the desktop")

![The Pickets window: quick actions, desktop profiles and every fence with its state](Pickets/Docs/screenshot-app.webp "The Pickets window")

![The Pickets window in the light theme](Pickets/Docs/screenshot-app-light.webp "Light theme")

![Settings → System monitor: update interval, graph length, units, warning colors and the tile editor](Pickets/Docs/screenshot-monitor-settings.webp "Settings: System monitor")

![Quick Look previewing a picture from a fence](Pickets/Docs/screenshot-quicklook.webp "Quick Look")

![Ctrl+Alt+F search: matching items are listed and everything else fades out](Pickets/Docs/screenshot-search.webp "Search every fence")

![The first-run welcome](Pickets/Docs/screenshot-welcome.webp "Welcome")

<sub>Screenshots are rendered from the real UI with demo content by `tools/Screenshots` (`dotnet run --project tools/Screenshots -- Pickets/Docs`); the tour and the backgrounds clip are recorded by `tools/DemoVideo` (`dotnet run --project tools/DemoVideo -- Pickets/Docs`, needs ffmpeg).</sub>

---

## 🚀 Using Pickets

- **Create a fence:** right-drag a rectangle on empty desktop (right-dragging one of Windows' own icons stays Explorer's), or **New fence** on the Pickets window's Home page. The right-drag menu can also put a **folder portal** or a **system monitor** in that box.
- **Watch your PC:** **System monitor** on the Home page. Right-click a tile to rename, move or remove it, or use **Add tile** in the fence menu; **Settings → System monitor** has the full tile editor, how often it updates, graph length, speeds in bits and warning colors.
- **Fill it:** drag tiles in from other fences, drop files from Explorer, or use **Auto-import desktop** on the Home page.
- **Fence options:** right-click a fence's title bar (or click ✎) to rename it, sort, change icon size, add a tab, set a color, background, transparency or title size, lock it, or delete it.
- **Find something:** **Ctrl+Alt+F**, type, Enter. Or select a tile and press **Space** to preview it.
- **Use fences while apps are open:** **Ctrl+Alt+Space**; click another window or press Esc when you're done.
- **Hide or show all fences:** **Ctrl+Alt+H**, or double-click empty desktop if that's turned on in Settings.
- **Reopen a closed fence:** open the Pickets window; closed fences are listed on Home with an **Open** button.
- **Save or restore a layout:** **Settings → Layouts**. To move to another PC: **Export…** there, then **Import…** on the new PC.
- **Switch between Work and Home fences:** the profile button at the top of the Home page (**Make a profile…** the first time), or **Ctrl+Alt+P**.
- **Rules for new files:** **Settings → Organizing → Edit rules…**.
- **Start over:** **Settings → Start over → Delete all fences…** gives you your normal desktop back (the current layout is saved first).
- **Bring back the window:** double-click the tray icon, or start Pickets again.
- **See every shortcut:** press **F1** in a fence or in the Pickets window.
- **Desktop icons missing?** Quit or end Pickets, then use Start menu → **Pickets - Restore desktop icons**, or press **Win+R** and run `Pickets.exe --show-icons` with the full path of your Pickets.exe (`--restore-icons` does the same). Without Pickets: right-click empty desktop → **View → Show desktop icons**; if it's already ticked, click it twice. Your files are still in your Desktop folder either way. Exiting Pickets normally brings back the icons it hid, and from the version after 1.19.1 on they also come back by themselves the next time you sign in.
- **Report a problem:** **About → Copy diagnostics** copies your version, Windows, monitors, settings and recent errors (with your user and PC names replaced) to paste into an [issue](https://github.com/chrisdfennell/Pickets/issues).

---

## 📁 Where things go

- **Your files:** they stay where they are. Fences don't copy or move them.
- **App:** `%LocalAppData%\Programs\Pickets\` (installed just for you), `C:\Program Files\Pickets\` (installed for everyone), or wherever you put the portable exe.
- **Settings and fences:** `%AppData%\Pickets\config.json` (previous version kept as `config.json.bak`).
- **Saved layouts:** `%AppData%\Pickets\layouts\`
- **Error log:** `%AppData%\Pickets\error.log`
- **Coming from OpenFences:** `%AppData%\OpenFences` is moved to `%AppData%\Pickets` on first start.
- **Uninstall:** quit Pickets (your desktop icons reappear), uninstall it from Windows Settings, and optionally delete `%AppData%\Pickets`.

Pickets collects no personal data and has no telemetry; see the [privacy policy](https://pickets.win/privacy.html).

---

## 🔧 Build and run

You need Windows 10/11 and the [.NET 8 SDK](https://dotnet.microsoft.com/download) (Visual Studio 2022 with the ".NET desktop development" workload is optional).

```bash
dotnet build
dotnet run --project Pickets/Pickets.csproj
dotnet test tests/Pickets.Tests
dotnet test tests/Pickets.UiTests   # opens real windows for a few seconds
```

**Try a build next to your installed Pickets:** set `PICKETS_SANDBOX` to a folder and start it. That copy keeps its settings in `<folder>\AppData`, treats `<folder>\Desktop` as the desktop, and leaves your real desktop, shortcuts and startup setting alone:

```powershell
$env:PICKETS_SANDBOX = "$env:TEMP\PicketsSandbox"; dotnet run --project Pickets/Pickets.csproj
```

In Visual Studio, open `Pickets.sln`, set **Pickets** as the startup project and press F5. The MSI installer is built with WiX (`Pickets.Installer`); CI builds it for x64 and ARM64 on every push and pull request, and publishes it with every tagged release.

---

## 🧰 Tech

- .NET 8 and WPF, with a little WinForms for the tray icon.
- Windows Shell integration: the real context menu (`IContextMenu`), thumbnails (`IShellItemImageFactory`), icons (`SHGetFileInfo`), shortcuts (`WScript.Shell`).
- Win32: desktop-layer placement and stacking, `RegisterHotKey` for global shortcuts, accent-policy blur for frosted glass.
- No third-party packages in the app; tests use xUnit.

---

## 🧭 Roadmap (ideas)

- Different fences per virtual desktop
- Sticky-note fences
- Add more languages

Ideas and votes are welcome in [issues](https://github.com/chrisdfennell/Pickets/issues).

---

## ⚠️ Known limitations

- Z-order on the desktop can vary by Windows build; fences are kept in the desktop layer behind normal windows (search and Locate bring them to the front briefly).
- A folder portal whose folder is missing or on a disconnected drive shows as *(unavailable)* until it can be reached again (checked every few seconds), or until you point it at another folder with **Change folder…**.
- A global shortcut that another app already uses can't be registered; Settings flags it so you can pick another.
- System monitor GPU, CPU cores and disk activity tiles read Windows' performance counters. Where those are turned off or missing (some virtual machines, older graphics drivers), the tiles are grayed out in **Add tile** and left off the monitor. Temperatures and fan speeds aren't shown: Windows only offers them through hardware drivers that need admin rights.
- Background videos need Windows' codecs: MP4 and WMV work out of the box; MKV and WebM may need the free extensions from the Microsoft Store. Animated GIFs show their first frame.

---

## 🤝 Contributing

PRs and issues welcome! If you're proposing a new feature, please include a quick mock or description of the UI.

- Pickets is spec-driven, with [GitHub Spec Kit](https://github.com/github/spec-kit): what it does is written down as numbered requirements in [docs/specs](docs/specs/README.md), and the tests name the requirement they check. Every change gets a feature folder in `specs/` (spec, plan, tasks) and starts with the requirement, then a test that names it, then the code. The rules are in the [constitution](.specify/memory/constitution.md).
- Fork and create a feature branch.
- Make sure `dotnet build`, `dotnet test tests/Pickets.Tests` and `pwsh tools/spec-check.ps1` pass (CI runs the tests and the spec check on every push).
- Open a PR with a clear summary, and screenshots if the UI changes.
- Maintainers: see [docs/RELEASING.md](docs/RELEASING.md) for releases, code signing and winget.

---

## 📝 License

MIT © Christopher Fennell

---

## 🙏 Credits and trademarks

- Built with .NET, WPF and the Windows Shell APIs.
- Not affiliated with Stardock. “Fences” is a trademark of its respective owner.
