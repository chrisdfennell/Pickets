# Translating Pickets

Choose **Settings → General → Language**, then quit and reopen Pickets. Minimizing it to the tray
keeps the same session. A new installation follows the Windows display language. Existing settings
keep English (US) until you choose a language.

The bundled translations cover the main window, tray, fences, dialogs, system monitors and
screen-reader labels. If a text reads wrong in your language, please open an issue or correct it in
`Pickets/Resources/Strings.<culture>.resx`. Windows shell menus, release notes and messages from other software may use other languages.
Switching languages leaves saved names, paths and rule targets alone.

Translate the built-in Desktop fence with `Desktop_Label`. Pickets shows 桌面 in Chinese and Bureau in French.
If a fence in the current layout already has that name, even a closed one, the built-in fence
keeps the label Desktop. The same label fills the placeholders in the sort button and prompts.
Choosing this fence from the rules menu saves `Desktop`. Typing 桌面 saves that name as typed.

Use `Import_Apps`, `Import_Documents` and `Import_System` for fences created by Auto-Import. Use the same
terms in Home, Welcome and the import summary. Only a newly created group gets an `AutoImportId`.
If its translation is taken, the group shows its English name. Choosing it from the rules menu
still saves the English name. Renaming it removes the ID. Auto-Import reuses older fences without
marking them, even if their names match exactly.

## Add a language

1. Copy [Strings.resx](../Pickets/Resources/Strings.resx) to the same directory as
   `Strings.<culture>.resx`. Use a .NET culture name, for example `Strings.fr.resx` for French.
2. Set `Language_Name` to the language's own name, for example `Français`. Translate the other
   `<value>` elements you know. Delete each untranslated `<data>` element in your copy. Missing
   strings fall back to the parent language and then US English. Leave the headers and keys alone.
3. Keep every numbered placeholder such as `{0}`. You can move it to suit the sentence. Use
   `&amp;` for an ampersand and `&lt;` for a less-than sign. Save the file as UTF-8.
4. Run `dotnet test tests/Pickets.Tests -c Release --filter FullyQualifiedName~LocalizationTests`.
   The build finds the new file automatically. Check the menu, restart, and look for clipped text
   in both themes at the smallest window size.

For a test run on Windows with separate settings and desktop files, use a new PowerShell window.

```powershell
$env:PICKETS_SANDBOX = Join-Path $env:TEMP ("Pickets-" + [guid]::NewGuid())
dotnet run --project Pickets -c Release
```

## Dates and keys

Use `{0:g}` for a date with a time and `{0:m}` for a day, so they follow the Windows regional settings.
Write Ctrl, Alt, Shift and Win as Pickets shows them. The switch time of a profile only knows the English
word `weekdays`.

## Add a message

Add a meaningful key and US English text to the neutral catalog first. Include the text for every
bundled language in the same change: a test names each one that is missing (APP-131). A language you add
later can start out partial. Use
`Text="{controls:Tr Nav_Settings}"` in the main window, `Loc.Get("Tray_Restore")` in C# or
`Loc.Format("App_Version", version)` for a complete sentence with an argument. Explain arguments
in a resource comment. Include accessible names and hints. Keep stored identifiers, file paths
and names supplied by the user out of the catalog.

## The website

The [website](https://pickets.win/) has a page in every bundled language.
[site/index.html](../site/index.html) is the English page and the template; the other languages' texts are in
`site-text/<culture>.json`. The translated pages are written when the site is published and aren't in the repository.

- In a text, `{0}` and `{1}` stand for the shortcuts, file names or commands of the English sentence, and
  `<0>words</0>` puts its first link or bold part around your words. Keep each one once, in any order.
- Use the names the app shows in that language, for example for Quick Look and the settings.
- `date_format` and `time_format` are .NET date formats for the download counts.
- A new text on the page needs a `data-t` name and that text in every language. A new language also needs its link in
  both language lists and an `hreflang` line on the page, and its link in the list in `site/privacy.html`.

To see the pages, build them into a copy (the pictures come from `Pickets/Docs`):

```powershell
Copy-Item site $env:TEMP\pickets-site -Recurse
pwsh tools/build-site.ps1 -Site $env:TEMP\pickets-site
```
