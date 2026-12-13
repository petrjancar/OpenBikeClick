<#
.SYNOPSIS
    Checks get-version.ps1 against a scratch repository with a bare remote.

.DESCRIPTION
    Exit code 0 when every check passes, 1 otherwise. Runs in CI (build-test) and needs only Git.

.EXAMPLE
    pwsh .github/scripts/test-get-version.ps1
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$script = Join-Path $PSScriptRoot 'get-version.ps1'
$scratch = Join-Path ([IO.Path]::GetTempPath()) "get-version-test-$([guid]::NewGuid().ToString('N'))"
$project = Join-Path $scratch 'App.csproj'
$failures = 0

function Invoke-Git {
    git -c user.name=test -c user.email=test@example.invalid -c init.defaultBranch=main -c advice.detachedHead=false @args 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "git $args failed with exit code $LASTEXITCODE."
    }
}

# Runs get-version.ps1 in the work repository, in this session, like a workflow step does.
function Invoke-GetVersion([hashtable] $Arguments) {
    $output = & $script -Project $project @Arguments 6>&1 | ForEach-Object { "$_" }
    [pscustomobject]@{ Output = ($output -join "`n").Trim(); ExitCode = $LASTEXITCODE }
}

function Test-Case([string] $Name, [hashtable] $Arguments, [int] $ExitCode, [string] $Output) {
    $result = Invoke-GetVersion $Arguments
    if ($result.ExitCode -eq $ExitCode -and $result.Output -like $Output) {
        Write-Host "  ok: $Name"
    }
    else {
        Write-Host "  FAILED: $Name (exit code $($result.ExitCode), output '$($result.Output)')"
        $script:failures++
    }
}

New-Item -ItemType Directory -Path $scratch | Out-Null
try {
    Set-Content -LiteralPath $project -Value '<Project><PropertyGroup><VersionPrefix>1.2.3</VersionPrefix></PropertyGroup></Project>'
    Invoke-Git init -q --bare (Join-Path $scratch 'remote.git')
    $work = Join-Path $scratch 'work'
    Invoke-Git init -q $work
    Push-Location $work
    try {
        Invoke-Git remote add origin ../remote.git
        Invoke-Git commit -q --allow-empty -m 'older commit'
        $older = git rev-parse HEAD
        Invoke-Git commit -q --allow-empty -m 'built commit'
        Invoke-Git push -q origin HEAD:refs/heads/main

        Write-Host 'Without a tag'
        Test-Case 'prints the version' @{} 0 '1.2.3'

        Write-Host 'Only a pre-release tagged, on another commit'
        Invoke-Git tag -a v1.2.3-beta.1 -m v1.2.3-beta.1 $older
        Invoke-Git push -q origin v1.2.3-beta.1
        Test-Case 'a pre-release is not the release' @{} 0 '1.2.3'

        Write-Host 'Tag on another commit'
        Invoke-Git tag -a v1.2.3 -m v1.2.3 $older
        Invoke-Git push -q origin v1.2.3
        Test-Case 'asks to raise the version' @{} 1 '*Version 1.2.3 is already released*'

        Write-Host 'Annotated tag on the built commit'
        Invoke-Git push -q origin :refs/tags/v1.2.3
        Invoke-Git tag -d v1.2.3
        Invoke-Git tag -a v1.2.3 -m v1.2.3
        Invoke-Git push -q origin v1.2.3
        Test-Case 'prints the version' @{} 0 '1.2.3'

        Write-Host 'Lightweight tag on the built commit'
        Invoke-Git push -q origin :refs/tags/v1.2.3
        Invoke-Git tag -d v1.2.3
        Invoke-Git tag v1.2.3
        Invoke-Git push -q origin v1.2.3
        Test-Case 'prints the version' @{} 0 '1.2.3'

        Write-Host 'Release tags'
        Test-Case 'v1.2.3 is accepted' @{ Tag = 'v1.2.3' } 0 '1.2.3'
        Test-Case 'v1.2.4 differs from the project' @{ Tag = 'v1.2.4' } 1 '*differs from the version 1.2.3*'
        Test-Case 'v1.2 is malformed' @{ Tag = 'v1.2' } 1 '*not a release version*'

        Write-Host 'Pre-release tags'
        Test-Case 'v1.2.3-beta.1 is accepted' @{ Tag = 'v1.2.3-beta.1' } 0 '1.2.3-beta.1'
        Test-Case 'v1.2.3-beta.12 is accepted' @{ Tag = 'v1.2.3-beta.12' } 0 '1.2.3-beta.12'
        Test-Case 'v1.2.4-beta.1 differs from the project' @{ Tag = 'v1.2.4-beta.1' } 1 '*differs from the version 1.2.3*'
        Test-Case 'v1.2.3-beta is malformed' @{ Tag = 'v1.2.3-beta' } 1 '*not a release version*vX.Y.Z-beta.N*'
        Test-Case 'v1.2.3-beta.01 is malformed' @{ Tag = 'v1.2.3-beta.01' } 1 '*not a release version*'
        Test-Case 'v1.2.3-rc.1 is malformed' @{ Tag = 'v1.2.3-rc.1' } 1 '*not a release version*'
        Test-Case 'v1.2.3-beta.1+5 is malformed' @{ Tag = 'v1.2.3-beta.1+5' } 1 '*not a release version*'
    }
    finally {
        Pop-Location
    }
}
finally {
    Remove-Item -LiteralPath $scratch -Recurse -Force -ErrorAction SilentlyContinue
}

if ($failures -gt 0) {
    Write-Host "$failures check(s) of get-version.ps1 failed."
    exit 1
}

Write-Host 'get-version.ps1 passes.'
# Otherwise the caller sees the exit code of the last failing case in $LASTEXITCODE, and a workflow step fails.
exit 0
