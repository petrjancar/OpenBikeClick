<#
.SYNOPSIS
    Fails when an assembly's line coverage is below the minimum.

.DESCRIPTION
    Reads the Summary.json written by ReportGenerator (report type JsonSummary) and checks
    the line coverage of one assembly. An assembly with no coverable lines, or a missing
    summary file, passes with a warning: there is nothing to measure yet.

    Exit code 0 when the gate passes, 1 when it fails.

.EXAMPLE
    pwsh .github/scripts/check-coverage.ps1 -SummaryPath coverage/Summary.json
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string] $SummaryPath,

    [string] $Assembly = 'OpenBikeClick.Core',

    [ValidateRange(0, 100)]
    [double] $MinimumLineCoverage = 80
)

$ErrorActionPreference = 'Stop'

function Write-Result([string] $Level, [string] $Message) {
    # GitHub Actions turns ::warning:: and ::error:: lines into annotations.
    if ($env:GITHUB_ACTIONS -eq 'true') {
        Write-Host "::${Level}::$Message"
    }
    else {
        Write-Host "$($Level.ToUpperInvariant()): $Message"
    }
}

if (-not (Test-Path -LiteralPath $SummaryPath)) {
    Write-Result 'warning' "Coverage summary '$SummaryPath' not found; no coverage to check."
    exit 0
}

$summary = Get-Content -LiteralPath $SummaryPath -Raw | ConvertFrom-Json
$entry = @($summary.coverage.assemblies) | Where-Object { $_.name -eq $Assembly } | Select-Object -First 1

if ($null -eq $entry -or [int] $entry.coverablelines -eq 0) {
    Write-Result 'warning' "$Assembly has no coverable lines; the coverage gate has nothing to check."
    exit 0
}

$coverage = [math]::Round(100.0 * [int] $entry.coveredlines / [int] $entry.coverablelines, 2)
$message = "$Assembly line coverage is $coverage % ($($entry.coveredlines) of $($entry.coverablelines) lines); minimum is $MinimumLineCoverage %."

if ($coverage -lt $MinimumLineCoverage) {
    Write-Result 'error' $message
    exit 1
}

Write-Host "OK: $message"
exit 0
