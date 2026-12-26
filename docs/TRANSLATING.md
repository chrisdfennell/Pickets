# Translating Pickets

Choose **Settings → General → Language**, then quit and reopen Pickets. Minimizing it to the tray
keeps the same session. A new installation follows the Windows display language. Existing settings
keep English (US) until you choose a language.

Simplified Chinese currently covers the sidebar, Settings heading and General section, version label
and Restore Pickets command. The rest of the app is still in English.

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

## Add a message

Add a meaningful key and US English text to the neutral catalog first. Use
`Text="{controls:Tr Nav_Settings}"` in the main window, `Loc.Get("Tray_Restore")` in C# or
`Loc.Format("App_Version", version)` for a complete sentence with an argument. Explain arguments
in a resource comment. Include accessible names and hints. Keep stored identifiers, file paths
and names supplied by the user out of the catalog.
