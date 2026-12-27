<#
.SYNOPSIS
    Writes the website's translated pages: <Site>/<culture>/index.html for every site-text/<culture>.json
    (REL-070..REL-074).

.DESCRIPTION
    site/index.html is the English page and also the template. An element with data-t="id" gets the text called id
    from the language's file, and data-t-alt="id", data-t-aria-label="id" and data-t-content="id" do the same for an
    attribute. In a text, {0}, {1}... stand for the shortcuts (<kbd>) and file names or commands (<code>) of the
    English element, in their English order, and <0>words</0>, <1>words</1>... put its links and bold parts around
    the translated words. So shortcuts, commands and addresses are only written once, in the English page.

    pages.yml runs this when it publishes the site; the translated pages aren't kept in the repository. A missing or
    unknown text, or a placeholder left out or used twice, stops the script with an error that names the language
    and the text.

.EXAMPLE
    Copy-Item site $env:TEMP\pickets-site -Recurse
    pwsh tools/build-site.ps1 -Site $env:TEMP\pickets-site
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Site,
    [string]$TextFolder = (Join-Path $PSScriptRoot '../site-text')
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

# Texts the page itself doesn't use: download-stats.ps1 reads them, and in_english follows links to the privacy policy.
$otherTexts = 'stats', 'stats_table', 'stats_version', 'stats_released', 'stats_downloads', 'date_format', 'time_format', 'in_english'

$template = Get-Content -Raw -LiteralPath (Join-Path $Site 'index.html')

function Encode([string]$s) { $s.Replace('&', '&amp;').Replace('<', '&lt;').Replace('>', '&gt;').Replace('"', '&quot;') }

function Get-Text([string]$id) {
    if (-not $texts.ContainsKey($id) -or [string]::IsNullOrWhiteSpace($texts[$id])) { throw "$culture has no text '$id'." }
    [void]$used.Add($id)
    Encode $texts[$id]
}

# The translated text of an element, with the shortcuts, code, links and bold parts of its English content put in.
function Get-Translated([string]$id, [string]$english) {
    $text = Get-Text $id
    $n = 0
    foreach ($m in [regex]::Matches($english, '(?s)<kbd>.*?</kbd>(?:\+<kbd>.*?</kbd>)*|<code>.*?</code>')) {
        if ([regex]::Matches($text, "\{$n\}").Count -ne 1) { throw "${culture}: '$id' needs {$n} once, for $($m.Value)." }
        $text = $text.Replace("{$n}", $m.Value)
        $n++
    }
    $n = 0
    foreach ($m in [regex]::Matches($english, '(?s)(<(a|strong)\b[^>]*>).*?</\2>')) {
        $words = [regex]::Matches($text, "&lt;$n&gt;(.+?)&lt;/$n&gt;")
        if ($words.Count -ne 1) { throw "${culture}: '$id' needs <$n>words</$n> once, for $($m.Groups[1].Value)." }
        $text = $text.Replace($words[0].Value, $m.Groups[1].Value + $words[0].Groups[1].Value + "</$($m.Groups[2].Value)>")
        $n++
    }
    if ($text -match '\{\d+\}|&lt;|&gt;') { throw "${culture}: '$id' has a placeholder the English text doesn't have: $($texts[$id])" }
    $text
}

foreach ($file in Get-ChildItem -LiteralPath $TextFolder -Filter '*.json' | Sort-Object Name) {
    $culture = $file.BaseName
    $texts = Get-Content -Raw -LiteralPath $file.FullName | ConvertFrom-Json -AsHashtable
    $used = [System.Collections.Generic.HashSet[string]]::new([string[]]$otherTexts)
    foreach ($id in $otherTexts) { [void](Get-Text $id) }

    # Attributes first: the element's own data-t must still be there afterward.
    $page = [regex]::Replace($template, '<[a-z][^>]*? data-t-[^>]*>', {
        param($tag)
        $t = $tag.Value
        foreach ($m in [regex]::Matches($t, ' data-t-([a-z-]+)="(\w+)"')) {
            $value = Get-Text $m.Groups[2].Value
            $t = [regex]::Replace($t.Replace($m.Value, ''), "(?<= $($m.Groups[1].Value)="")[^""]*", { $value })
        }
        $t
    })
    $page = [regex]::Replace($page, '(?s)<([a-z][a-z0-9]*)\b([^>]*?) data-t="(\w+)"([^>]*)>(.*?)</\1>', {
        param($m)
        $g = $m.Groups
        "<$($g[1].Value)$($g[2].Value)$($g[4].Value)>$(Get-Translated $g[3].Value $g[5].Value)</$($g[1].Value)>"
    })
    $unknown = @($texts.Keys | Where-Object { -not $used.Contains($_) })
    if ($unknown) { throw "$culture has texts the page doesn't use: $($unknown -join ', ')." }

    # The page sits one folder down, and the language lists mark it instead of the English page.
    $page = [regex]::Replace($page, '(?<= (?:href|src|poster)=")(?!https?:|#|\./)', '../')
    $page = [regex]::Replace($page, '(?<= srcset=")[^"]*', { param($m) [regex]::Replace($m.Value, '(?<=^|,\s*)(?=\S)', '../') })
    $page = $page.Replace('<a href="./" lang="en" hreflang="en" aria-current="page">', '<a href="../" lang="en" hreflang="en">')
    $link = "<a href=""../$culture/"" lang=""$culture"" hreflang=""$culture"">"
    $name = [regex]::Match($page, [regex]::Escape($link) + '([^<]+)</a>')
    if (-not $name.Success) { throw "site/index.html doesn't list $culture." }
    $page = $page.Replace($link, "<a href=""./"" lang=""$culture"" hreflang=""$culture"" aria-current=""page"">")
    $page = [regex]::Replace($page, '(?<=<span class="lang-now">)[^<]*', $name.Groups[1].Value)
    $page = $page.Replace('<html lang="en">', "<html lang=""$culture"">")
    $page = [regex]::Replace($page, '(?<=<(?:link rel="canonical" href|meta property="og:url" content)="[^"]*)(?=")', "$culture/")

    # The privacy policy is in English only, and every link to it says so.
    $page = [regex]::Replace($page, '(<a\b[^>]* href="\.\./privacy\.html")([^>]*>[^<]*)', "`$1 hreflang=""en""`$2$(Encode $texts['in_english'])")

    $folder = Join-Path $Site $culture
    [void](New-Item -ItemType Directory -Force $folder)
    [System.IO.File]::WriteAllText((Join-Path (Resolve-Path -LiteralPath $folder).ProviderPath 'index.html'), $page, [System.Text.UTF8Encoding]::new($false))
    Write-Host "$culture/index.html"
}
