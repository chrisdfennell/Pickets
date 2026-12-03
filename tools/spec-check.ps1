# The spec check, the same one CI runs: every requirement in docs/specs is named by a test (or tagged
# [manual]/[todo]), the specs parse, and everything people read is in American English.
#   pwsh tools/spec-check.ps1            strict: exit 1 on anything untested or any problem
#   pwsh tools/spec-check.ps1 -Report    list only, exit 0
# The checker lives in DTM-Mods/.github (ci/spec_coverage.py); it's downloaded into .dtm-ci/ (git-ignored)
# and the cached copy is used when offline (after 3 tries, 5 seconds apart, so a blip doesn't count: REL-054).
param([switch]$Report)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dir = Join-Path $root '.dtm-ci'
New-Item -ItemType Directory -Force $dir | Out-Null
foreach ($f in 'spec_coverage.py', 'american_english.py') {
    $dest = Join-Path $dir $f
    $downloaded = $false
    $failure = $null
    for ($attempt = 1; $attempt -le 3 -and -not $downloaded; $attempt++) {
        if ($attempt -gt 1) { Start-Sleep -Seconds 5 }
        try {
            Invoke-WebRequest -UseBasicParsing -TimeoutSec 15 "https://raw.githubusercontent.com/DTM-Mods/.github/main/ci/$f" -OutFile "$dest.tmp"
            Move-Item -Force "$dest.tmp" $dest
            $downloaded = $true
        } catch { $failure = $_ }
    }
    if (-not $downloaded) {
        if (-not (Test-Path $dest)) { throw "Can't download $f and there's no cached copy: $failure" }
        Write-Warning "Offline: using the cached $f"
    }
}
$checkerArgs = @()
if (-not $Report) { $checkerArgs += '--strict' }
Push-Location $root
try {
    python (Join-Path $dir 'spec_coverage.py') @checkerArgs
    $specExit = $LASTEXITCODE
    # The app's own text, comments and tests are American English too (REL-053), as CI checks.
    $sources = @(git ls-files -- 'Pickets/*.cs' 'Pickets/*.xaml' 'Pickets.Installer/*.wxs' 'site/*.html' 'tests/*.cs')
    if ($sources.Count -eq 0) { Write-Error "No source files found to check for American English."; exit 1 }
    python (Join-Path $dir 'american_english.py') @sources
    $englishExit = $LASTEXITCODE
    if ($Report) { exit 0 }
    exit ([Math]::Max($specExit, $englishExit))
} finally { Pop-Location }
