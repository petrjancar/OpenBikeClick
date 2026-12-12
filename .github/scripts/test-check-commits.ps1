<#
.SYNOPSIS
    Checks check-commits.ps1 on headers, pull request titles and a scratch repository.

.DESCRIPTION
    Exit code 0 when every check passes, 1 otherwise. Runs in CI (build-test) and needs only Git.

.EXAMPLE
    pwsh .github/scripts/test-check-commits.ps1
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$script = Join-Path $PSScriptRoot 'check-commits.ps1'
$scratch = Join-Path ([IO.Path]::GetTempPath()) "check-commits-test-$([guid]::NewGuid().ToString('N'))"
$failures = 0
$dependabot = 'dependabot[bot] <49699333+dependabot[bot]@users.noreply.github.com>'

function Invoke-Git {
    git -c user.name=test -c user.email=test@example.invalid -c init.defaultBranch=main @args 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "git $args failed with exit code $LASTEXITCODE."
    }
}

# Runs check-commits.ps1 in this session, like a workflow step does.
function Test-Case([string] $Name, [hashtable] $Arguments, [int] $ExitCode, [string] $Output = '*') {
    $output = & $script @Arguments 6>&1 | ForEach-Object { "$_" }
    $exit = $LASTEXITCODE
    $text = ($output -join "`n").Trim()
    if ($exit -eq $ExitCode -and $text -like $Output) {
        Write-Host "  ok: $Name"
    }
    else {
        Write-Host "  FAILED: $Name (exit code $exit, output '$text')"
        $script:failures++
    }
}

# A valid header of exactly the given length.
function New-Header([int] $Length) {
    $prefix = 'chore(deps): bump '
    $prefix + ('x' * ($Length - $prefix.Length))
}

Write-Host 'Commit headers'
Test-Case 'a valid header passes' @{ Header = 'feat(obc-server): add tcp server' } 0
Test-Case 'an unknown type fails' @{ Header = 'feature: add tcp server' } 1 "*type 'feature'*"
Test-Case 'an upper-case description fails' @{ Header = 'fix: Add tcp server' } 1 '*lowercase letter*'
Test-Case 'a final period fails' @{ Header = 'fix: add tcp server.' } 1 '*period*'
Test-Case 'a missing type fails' @{ Header = 'add tcp server' } 1 '*not in the form*'
Test-Case '72 characters pass' @{ Header = (New-Header 72) } 0
Test-Case '73 characters fail' @{ Header = (New-Header 73) } 1 '*73 characters, the maximum is 72*'

Write-Host 'Pull request titles'
Test-Case '64 characters pass' @{ Title = (New-Header 64) } 0
Test-Case '65 characters fail' @{ Title = (New-Header 65) } 1 '*65 characters, the maximum is 64*'
Test-Case 'a long title by Dependabot passes' @{ Title = (New-Header 95); Author = 'dependabot[bot]' } 0
Test-Case 'a long title by someone else fails' @{ Title = (New-Header 95); Author = 'someone' } 1 '*95 characters*'
Test-Case 'Dependabot still needs a lowercase description' @{ Title = 'chore(deps): Bump the test group'; Author = 'dependabot[bot]' } 1 '*lowercase letter*'

New-Item -ItemType Directory -Path $scratch | Out-Null
Push-Location $scratch
try {
    Invoke-Git init -q
    Invoke-Git commit -q --allow-empty -m 'chore: start'
    $base = git rev-parse HEAD

    Write-Host 'Commit ranges'
    Invoke-Git commit -q --allow-empty -m 'feat(obc-server): add tcp server'
    Test-Case 'valid commits pass' @{ Base = $base; Head = 'HEAD' } 0 '*1 commit(s)*'

    Invoke-Git commit -q --allow-empty -m (New-Header 73)
    Test-Case 'a long header fails' @{ Base = $base; Head = 'HEAD' } 1 '*73 characters, the maximum is 72*'

    Invoke-Git reset -q --hard HEAD~1
    Invoke-Git commit -q --allow-empty --author $dependabot -m (New-Header 95)
    Test-Case 'a long header by Dependabot passes' @{ Base = $base; Head = 'HEAD' } 0 '*2 commit(s)*'

    Invoke-Git commit -q --allow-empty --author $dependabot -m 'chore(deps): Bump the test group'
    Test-Case 'Dependabot still needs a lowercase description' @{ Base = $base; Head = 'HEAD' } 1 '*lowercase letter*'

    Invoke-Git reset -q --hard HEAD~2
    Invoke-Git switch -q -c side
    Invoke-Git commit -q --allow-empty -m 'fix: side change'
    Invoke-Git switch -q main
    Invoke-Git merge -q --no-ff -m 'chore: merge side' side
    Test-Case 'a merge commit fails' @{ Base = $base; Head = 'HEAD' } 1 '*is a merge commit*'
}
finally {
    Pop-Location
    Remove-Item -LiteralPath $scratch -Recurse -Force -ErrorAction SilentlyContinue
}

if ($failures -gt 0) {
    Write-Host "$failures check(s) of check-commits.ps1 failed."
    exit 1
}

Write-Host 'check-commits.ps1 passes.'
# Otherwise the caller sees the exit code of the last failing case in $LASTEXITCODE, and a workflow step fails.
exit 0
