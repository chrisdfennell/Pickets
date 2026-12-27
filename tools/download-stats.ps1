<#
.SYNOPSIS
    Writes GitHub's release download counts into the Download section of a page of the website (REL-064..REL-067, REL-073).

.DESCRIPTION
    pages.yml runs this when it publishes the site: it reads the release list that
    `gh api --paginate --slurp repos/<owner>/<repo>/releases` wrote (an array of pages, or a plain array of
    releases) and replaces what is between <!-- downloads:start --> and <!-- downloads:end --> in the page with
    the total and a collapsed per-version table. The numbers become part of the page, so visitors' browsers load
    nothing for them. Anything unexpected stops the script with an error and leaves the page as it was, so the
    workflow publishes nothing rather than a page without counts.

    The page's <html lang> decides the language: English, or the texts, dates and numbers of site-text/<lang>.json.

.EXAMPLE
    gh api --paginate --slurp "repos/chrisdfennell/Pickets/releases?per_page=100" > releases.json
    pwsh tools/download-stats.ps1 -Releases releases.json -Html site/index.html
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Releases,
    [Parameter(Mandatory)][string]$Html,
    # When the counts were taken; tests pass a fixed time.
    [DateTimeOffset]$Now = [DateTimeOffset]::UtcNow
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$inv = [Globalization.CultureInfo]::InvariantCulture
$startMarker = '<!-- downloads:start -->'
$endMarker = '<!-- downloads:end -->'

$page = Get-Content -Raw -LiteralPath $Html
$lang = [regex]::Match($page, '<html[^>]* lang="([^"]+)"').Groups[1].Value
$english = $lang -in '', 'en'
if ($english) {
    $culture = $inv
    $text = @{ date_format = 'MMM d, yyyy'; time_format = "MMM d, yyyy 'at' HH:mm 'UTC'"; stats_table = 'Downloads per version'
               stats_version = 'Version'; stats_released = 'Released'; stats_downloads = 'Downloads' }
}
else {
    $culture = [Globalization.CultureInfo]::GetCultureInfo($lang)
    $text = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot "../site-text/$lang.json") | ConvertFrom-Json -AsHashtable
}

function Format-Count([long]$n) { $n.ToString('N0', $culture) }
function Format-Day([DateTimeOffset]$d) { $d.UtcDateTime.ToString($text.date_format, $culture) }
function Format-Time([DateTimeOffset]$d) { $d.UtcDateTime.ToString($text.time_format, $culture) }
function Encode([string]$s) { [System.Net.WebUtility]::HtmlEncode($s) }
function Add-Up($values) { [long]$sum = 0; foreach ($v in $values) { $sum += [long]$v }; $sum }

function Get-Releases($node) {
    # --slurp gives an array of pages, each an array of releases; a plain array is one page.
    foreach ($item in $node) {
        if ($item -is [System.Array]) { Get-Releases $item }
        elseif ($item -is [System.Management.Automation.PSCustomObject] -and $item.PSObject.Properties['tag_name']) { $item }
        else { throw "Not a GitHub release: $($item | ConvertTo-Json -Compress -Depth 3)" }
    }
}

function Get-Published($value) {
    # ConvertFrom-Json may already have turned the ISO date into a DateTime.
    if ($value -is [DateTime]) { return [DateTimeOffset]$value.ToUniversalTime() }
    return [DateTimeOffset]::Parse([string]$value, $inv, [Globalization.DateTimeStyles]::AssumeUniversal)
}

$json = Get-Content -Raw -LiteralPath $Releases
$data = $json | ConvertFrom-Json -NoEnumerate
if ($data -isnot [System.Array]) { throw "The release list isn't a JSON array: $($json.Substring(0, [Math]::Min(200, $json.Length)))" }

$rows = @(
    Get-Releases $data | Where-Object { -not $_.draft } | ForEach-Object {
        $assets = if ($_.PSObject.Properties['assets'] -and $_.assets) { @($_.assets) } else { @() }
        [pscustomobject]@{
            Tag       = [string]$_.tag_name
            Published = Get-Published $_.published_at
            Downloads = Add-Up ($assets | ForEach-Object { $_.download_count })
        }
    } | Sort-Object -Property Published -Descending -Stable
)
$total = Add-Up ($rows | ForEach-Object { $_.Downloads })
$totalText = if ($total -eq 1) { '1 download in total' } else { "$(Format-Count $total) downloads in total" }
$sentence = if ($english) {
    "<strong>$totalText</strong>. Counted on $(Format-Time $Now) from GitHub's counts of release downloads, which include updates Pickets installs itself and installs through winget."
}
else {
    (Encode $text.stats).Replace('&lt;0&gt;', '<strong>').Replace('&lt;/0&gt;', '</strong>').Replace('{0}', (Format-Count $total)).Replace('{1}', (Format-Time $Now))
}

$lines = [System.Collections.Generic.List[string]]::new()
$lines.Add('<div class="downloads">')
$lines.Add("  <p>$sentence</p>")
$lines.Add('  <details>')
$lines.Add("    <summary>$(Encode $text.stats_table)</summary>")
$lines.Add('    <table>')
$lines.Add("      <thead><tr><th scope=""col"">$(Encode $text.stats_version)</th><th scope=""col"">$(Encode $text.stats_released)</th><th scope=""col"">$(Encode $text.stats_downloads)</th></tr></thead>")
$lines.Add('      <tbody>')
foreach ($r in $rows) {
    $lines.Add("        <tr><td>$(Encode $r.Tag)</td><td>$(Format-Day $r.Published)</td><td>$(Format-Count $r.Downloads)</td></tr>")
}
$lines.Add('      </tbody>')
$lines.Add('    </table>')
$lines.Add('  </details>')
$lines.Add('</div>')

$start = $page.IndexOf($startMarker, [StringComparison]::Ordinal)
$end = $page.IndexOf($endMarker, [StringComparison]::Ordinal)
if ($start -lt 0 -or $end -lt $start -or
    $page.IndexOf($startMarker, $start + 1, [StringComparison]::Ordinal) -ge 0 -or
    $page.IndexOf($endMarker, $end + 1, [StringComparison]::Ordinal) -ge 0) {
    throw "$Html needs exactly one '$startMarker' followed by one '$endMarker'."
}
$nl = if ($page.Contains("`r`n")) { "`r`n" } else { "`n" }
$block = $nl + ($lines -join $nl) + $nl
$page = $page.Substring(0, $start + $startMarker.Length) + $block + $page.Substring($end)
[System.IO.File]::WriteAllText((Resolve-Path -LiteralPath $Html).ProviderPath, $page, [System.Text.UTF8Encoding]::new($false))
Write-Host "$totalText over $($rows.Count) releases."
