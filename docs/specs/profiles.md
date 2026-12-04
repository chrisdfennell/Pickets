# Desktop profiles (PROF)
Named sets of fences, such as Work and Home, that the user switches between from the Home page, the tray,
Ctrl+Alt+P or on a schedule. Each profile keeps its own fences; only the active one's fences are on screen.

## What a profile is
- **PROF-001** config.json keeps the profiles under `Profiles` (each with `Name`, `Fences`, `SwitchAt` and
  `WeekdaysOnly`) and the name of the one on screen under `ActiveProfile`; the active profile's fences are the
  top-level `Fences`. Until the first profile is made, `Profiles` is empty and `ActiveProfile` is null.
- **PROF-002** The active profile is the one whose name matches `ActiveProfile` ignoring case; when none matches,
  no profile is active.
- **PROF-003** The profile button on the Home page reads the active profile's name followed by `  ▾`, or
  `Profiles  ▾` while there is no active profile.
- **PROF-004** With no profiles, the profile button's tooltip is "Keep several fence arrangements, like Work and
  Home, and switch between them"; with profiles it is "Switch between your fence arrangements", followed by
  " (Ctrl+Alt+P goes to the next one)" (the profile shortcut as set) while global shortcuts are on.

## Making profiles
- **PROF-010** With no profiles, the profile menu offers "Make a profile…". It first asks "Name your current
  fences" with "Main" suggested; that profile holds the fences on screen and becomes the active one.
- **PROF-011** It then asks "New profile", suggesting "Work" when one profile exists and "Profile N" (N = the
  number of profiles plus one) otherwise; with profiles, the menu item reads "New profile…" and starts at this
  second question.
- **PROF-012** A new profile starts as a copy of the fences on screen and becomes the active one, and Pickets says
  "“<name>” starts as a copy of your current fences. Arrange it the way you want; switching profiles keeps each
  one's fences."
- **PROF-013** Canceling the second question after naming the first profile still keeps (and saves) the first
  profile.
- **PROF-014** Names are trimmed; an empty name is ignored. A name another profile already has (ignoring case)
  shows "There's already a profile called “<name>”." and adds or renames nothing; the profile being renamed doesn't
  count, so it can take its own name in another letter case ("work" to "Work").

## Switching
- **PROF-020** The profile menu lists every profile by name, the active one checked. Clicking one switches to it.
- **PROF-021** Switching stores the fences on screen in the profile being left, shows the target profile's fences
  instead, sets `ActiveProfile` to the target's name and saves. Choosing the profile that is already active does
  nothing.
- **PROF-022** The tray menu has a "Profiles" submenu, rebuilt each time it opens: every profile (the active one
  checked; clicking one switches to it), a separator when there are profiles, and "New profile…". [manual]
- **PROF-023** The profile shortcut (`Options.ProfileHotkey`, "Ctrl+Alt+P" by default) switches to the next
  profile in list order, wrapping from the last to the first; with fewer than two profiles it does nothing.
  [manual]
- **PROF-024** The default profile shortcut is "Ctrl+Alt+P".
- **PROF-025** In the profile menu, a scheduled profile shows "switches <when>" (PROF-047) at the right of its name.
  [manual]

## Rename and delete
- **PROF-030** With an active profile, the menu offers "Rename “<active>”…" (the question "Rename profile" with the
  current name suggested). The new name goes through the checks of PROF-014, and `ActiveProfile` follows it.
- **PROF-031** The "Delete" submenu lists only the profiles that aren't on screen ("<name>…"); it is left out when
  there is no other profile. The profile on screen can't be deleted.
- **PROF-032** Deleting asks "Delete the profile “<name>” and its fence arrangement?" with "Nothing on your desktop
  is deleted."; OK removes the profile and its fences from config.json, Cancel keeps it.

## Schedule
- **PROF-040** "Switch automatically" lists every profile as "<name>…", with " (<when>)" after the name when it is
  scheduled. Choosing one asks "Switch to “<name>” automatically", prefilled with its time and " weekdays" when it
  only switches on weekdays.
- **PROF-041** The first word of the answer is the time: 24-hour `h:mm` or `hh:mm`, stored in `SwitchAt` as
  `HH:mm` (9:00 is stored as 09:00). The answer containing "weekday" in any case sets `WeekdaysOnly`.
- **PROF-042** An empty answer clears the profile's time and weekdays flag. An answer whose first word isn't a time
  shows "“<word>” isn't a time. Use 24-hour time like 9:00 or 17:30." and changes nothing.
- **PROF-043** A time parses with spaces around it; empty text, times of 24:00 or later and other formats (such as
  `9am`) don't parse, and a profile with such a `SwitchAt` never switches.
- **PROF-044** Every 30 seconds Pickets switches to a profile whose time passed after the previous check and up to
  now. The first check counts from when Pickets started: times that passed while it wasn't running don't count.
- **PROF-045** A due profile that is already active is not switched to again.
- **PROF-046** A profile that switches only on weekdays doesn't switch on Saturday or Sunday.
- **PROF-047** When several times passed since the last check (the PC slept), the latest one wins; a span over
  midnight counts the times on both days. The description of a schedule is "at 9:00" (hours without a leading
  zero) and "at 9:00 on weekdays", or empty when there is none.
- **PROF-048** A scheduled switch shows the tray balloon "Switched to your “<name>” fences." for 3 seconds.
  [manual]
