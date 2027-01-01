# By hand, in a throwaway virtual machine

The tests use a stand-in Explorer. These steps show what a real one does. Use a virtual machine with a snapshot (Windows
10 22H2, then Windows 11), never a PC somebody works on. Windows Sandbox fits every step
that needs no restart or sign-out of Windows.

Done in Windows Sandbox (Windows 11 build 26100) on 2026-12-31: steps 1, 3, 4, 5, 8, 9 and 10 (restarting Explorer, not
Windows), 12 and 13 pass; step 2 passes for the click, F5, wallpaper, icon size and resolution. **Still to do:** 6, 7, 11, display
scale, sleep and wake, and Windows 10.

Prepare: fill the desktop with 80 shortcuts and the Public Desktop with 35 (PowerShell as administrator), then take a
snapshot.

```powershell
$shell = New-Object -ComObject WScript.Shell
foreach ($i in 1..115) {
  $folder = if ($i -le 80) { [Environment]::GetFolderPath('Desktop') } else { [Environment]::GetFolderPath('CommonDesktopDirectory') }
  $link = $shell.CreateShortcut("$folder\Item $i.lnk"); $link.TargetPath = "$env:windir\System32\notepad.exe"; $link.Save()
}
```

The setting, after each step: `(Get-ItemProperty HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced).HideIcons`.
With this version it is never 1 unless you turn the icons off in Explorer yourself.

1. Start Pickets, Auto-import the desktop. The icons go, the setting stays 0.
2. Click the desktop, press F5, change the wallpaper, the icon size, the display scale and the resolution, sleep and wake.
   **The icons stay hidden** after each. If one brings them back, note which: they'd show behind the fences until
   the next start (`DesktopIcons.KeepHidden` only follows a new icon window).
3. Quit from the tray: the icons are back at once.
4. Start again. `taskkill /IM Pickets.exe /F`: the icons stay hidden. Run `Pickets.exe --show-icons`: they're back, setting 0.
5. Start again. Restart Explorer in Task Manager: the icons show for a moment, then they're hidden again. Kill Pickets, restart
   Explorer: they show.
6. Start again, kill Pickets, restart Windows: the icons show. The same with the machine switched off hard.
7. Start again, kill Pickets, delete its folder, sign out and in: the icons show.
8. Turn the icons off in Explorer (View → Show desktop icons) without Pickets. Start Pickets, Auto-import, quit: still off.
9. Back to the snapshot. Install 1.19.1, Auto-import, kill it, restart: the desktop is empty (the bug). Start this
   version and quit it: the icons are back, also after a restart. Then the same, but set `HideIcons` to 0 by hand and
   restart Explorer before starting this version (the state in issue #48).
10. The same as 9, with `--show-icons` instead of starting Pickets.
11. With "Start with Windows" on, restart: the icons may flash once, then they're hidden.
12. Freeze Pickets (Process Explorer → Suspend) for longer than 30 seconds: suspending also stops the watch, so the icons
    stay hidden; `--show-icons` says the copy is stuck and brings them back. Resume: Pickets works again.
13. Make six fences and sort all 115 items into them, ten times. In Task Manager's Details, Pickets' thread count
    stays about the same.
