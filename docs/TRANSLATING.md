# Translating Pickets

Choose **Settings → General → Language**, then quit and reopen Pickets. Minimizing it to the tray
keeps the same session. A new installation follows the Windows display language. Existing settings
keep English (US) until you choose a language.

The bundled translations cover the main window, tray, fences, dialogs, system monitors and
screen-reader labels. If a text reads wrong in your language, please open an issue or correct it in
`Pickets/Resources/Strings.<culture>.resx`. Windows shell menus, release notes and messages from other software may use other languages.
Switching languages leaves existing names, paths and rule targets alone. Pickets still uses the
names Desktop, Apps, Documents and System when sorting items.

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
