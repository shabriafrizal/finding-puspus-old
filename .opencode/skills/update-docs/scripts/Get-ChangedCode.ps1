<#
.SYNOPSIS
    Lists changed C# files under Assets/ and suggests which Docs/ files to update.

.DESCRIPTION
    Helper for the update-docs skill. Compares the working tree (or staged changes)
    against a git ref and reports added/modified/deleted/renamed .cs files under
    Assets/, grouped by change kind, plus the candidate documentation targets from
    references/doc-map.md.

    Exit code is always 0; "no changes" is printed as a normal message.

.PARAMETER SinceRef
    Git ref to diff against. Defaults to HEAD.

.PARAMETER Staged
    When set, only staged changes are considered (git diff --cached).

.EXAMPLE
    pwsh .opencode/skills/update-docs/scripts/Get-ChangedCode.ps1
    pwsh .opencode/skills/update-docs/scripts/Get-ChangedCode.ps1 -Staged
    pwsh .opencode/skills/update-docs/scripts/Get-ChangedCode.ps1 -SinceRef origin/main
#>
param(
    [string]$SinceRef = "HEAD",
    [switch]$Staged
)

$ErrorActionPreference = "Stop"

function Test-Git {
    try {
        git rev-parse --is-inside-work-tree 2>$null | Out-Null
        return $LASTEXITCODE -eq 0
    } catch {
        return $false
    }
}

if (-not (Test-Git)) {
    Write-Host "ERROR: not inside a git repository (or git not available)." -ForegroundColor Red
    Write-Host "Fall back to listing .cs files manually and reading recent changes yourself."
    exit 0
}

# ---------------------------------------------------------------------------
# Collect changes: [ { Status, Path, OldPath } ]
# ---------------------------------------------------------------------------
$changes = New-Object System.Collections.Generic.List[object]

if ($Staged) {
    $lines = @(git diff --cached --name-status -M -- "Assets/*.cs" 2>$null)
} else {
    $lines = @(git diff --name-status -M $SinceRef -- "Assets/*.cs" 2>$null)
    $lines += @(git diff --name-status -M -- "Assets/*.cs" 2>$null)
}

foreach ($line in $lines) {
    if ([string]::IsNullOrWhiteSpace($line)) { continue }
    $parts = $line -split "`t"
    $status = $parts[0]
    $entry = [pscustomobject]@{
        Status  = $status.Substring(0, 1)   # A M D R C T
        Path    = ($parts[-1] -replace '/', '\')
        OldPath = if ($parts.Count -gt 2) { ($parts[1] -replace '/', '\') } else { $null }
    }
    $changes.Add($entry)
}

# Untracked files (only relevant in working-tree mode).
if (-not $Staged) {
    $untracked = @(git ls-files --others --exclude-standard -- "Assets/*.cs" 2>$null)
    foreach ($path in $untracked) {
        if ([string]::IsNullOrWhiteSpace($path)) { continue }
        $changes.Add([pscustomobject]@{
            Status  = "A"
            Path    = ($path -replace '/', '\')
            OldPath = $null
        })
    }
}

# De-duplicate (same path can appear in staged+unstaged views).
$changes = $changes | Sort-Object Path -Unique

if ($changes.Count -eq 0) {
    if ($Staged) { $scope = "staged" } else { $scope = "vs $SinceRef + working tree" }
    Write-Host "No C# changes under Assets/ ($scope)." -ForegroundColor Green
    Write-Host "Documentation is up to date; no changelog entry needed."
    exit 0
}

# ---------------------------------------------------------------------------
# Report
# ---------------------------------------------------------------------------
$label = @{ A = "ADDED"; M = "MODIFIED"; D = "DELETED"; R = "RENAMED"; C = "COPIED"; T = "TYPE-CHANGED" }

Write-Host ""
Write-Host "Changed C# files under Assets/:" -ForegroundColor Cyan
foreach ($c in ($changes | Sort-Object Status, Path)) {
    $tag = $label[$c.Status]; if (-not $tag) { $tag = $c.Status }
    if ($c.OldPath) {
        Write-Host ("  [{0}] {1} -> {2}" -f $tag, $c.OldPath, $c.Path)
    } else {
        Write-Host ("  [{0}] {1}" -f $tag, $c.Path)
    }
}

# ---------------------------------------------------------------------------
# Suggest doc targets from the doc map
# ---------------------------------------------------------------------------
$docMapPath = Join-Path $PSScriptRoot "..\references\doc-map.md"
$mapRows = @()
if (Test-Path $docMapPath) {
    foreach ($line in (Get-Content $docMapPath)) {
        if ($line -match '^\|\s*`(?<code>[^`]+)`\s*\|\s*(?<docs>[^|]+)\|') {
            $mapRows += [pscustomobject]@{
                Code = $Matches.code.Trim()
                Docs = $Matches.docs.Trim()
            }
        }
    }
}

$suggested = New-Object System.Collections.Generic.HashSet[string]
foreach ($c in $changes) {
    $norm = ($c.Path -replace '\\', '/')
    foreach ($row in $mapRows) {
        $pattern = [regex]::Escape($row.Code).Replace('\*', '.*')
        if ($norm -match "^$pattern" -or $row.Code -like "*$norm*") {
            foreach ($doc in ($row.Docs -split ',')) {
                $d = $doc.Trim().Trim('`')
                if ($d -eq 'API') { $d = 'Docs/09-api-reference.md' }
                elseif ($d -notlike 'Docs/*' -and $d -ne 'root README') { $d = "Docs/$d" }
                if ($d -eq 'root README') { $d = 'README.md' }
                [void]$suggested.Add($d)
            }
        }
    }
}
# The API reference is always a candidate for any code change.
[void]$suggested.Add('Docs/09-api-reference.md')

Write-Host ""
Write-Host "Suggested documentation targets (verify with references/doc-map.md):" -ForegroundColor Cyan
foreach ($doc in ($suggested | Sort-Object)) {
    Write-Host "  - $doc"
}
Write-Host ""
Write-Host "Next: read the changed code, update the docs, then prepend an entry to Docs/DOCUMENTATION_CHANGELOG.md."
