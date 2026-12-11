<#
.SYNOPSIS
    Builds the installer, artifacts/OpenBikeClick-<version>-setup.exe.

.DESCRIPTION
    Publishes the app with the given version, X.Y.Z for a release or a Semantic Versioning
    pre-release such as X.Y.Z-dev.57 for any other build, collects the licence texts and compiles
    OpenBikeClick.iss. Needs Inno Setup 6.3 or newer:
    winget install JRSoftware.InnoSetup

.EXAMPLE
    pwsh installer/build-installer.ps1 -Version 1.2.3

.EXAMPLE
    pwsh installer/build-installer.ps1 -Version 1.2.3-dev.57
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(-[0-9A-Za-z-]+(\.[0-9A-Za-z-]+)*)?\z', ErrorMessage = "'{0}' is not a version. Use X.Y.Z, or a pre-release such as X.Y.Z-dev.57.")]
    [string] $Version
)

$ErrorActionPreference = 'Stop'

# Windows version fields take only numbers: X.Y.Z without the pre-release label.
$prefix, $suffix = $Version -split '-', 2

$root = Split-Path $PSScriptRoot -Parent
$artifacts = Join-Path $root 'artifacts'
$publish = Join-Path $artifacts 'publish'
$licencePage = Join-Path $artifacts 'licence-page.txt'
$setup = Join-Path $artifacts "OpenBikeClick-$Version-setup.exe"

# The newest installation wins; Inno Setup installs per user or for all users.
$compiler = @(
    (Get-Command ISCC.exe -ErrorAction SilentlyContinue).Source
    "$env:LOCALAPPDATA\Programs", $env:ProgramFiles, ${env:ProgramFiles(x86)} |
        ForEach-Object { Get-ChildItem -Path (Join-Path $_ 'Inno Setup *\ISCC.exe') -ErrorAction SilentlyContinue } |
        Sort-Object { $_.Directory.Name } -Descending | ForEach-Object FullName
) | Where-Object { $_ } | Select-Object -First 1
if (-not $compiler) {
    throw 'Inno Setup was not found. Install it with: winget install JRSoftware.InnoSetup'
}

foreach ($old in $publish, $setup) {
    if (Test-Path -LiteralPath $old) {
        Remove-Item -LiteralPath $old -Recurse -Force
    }
}

dotnet publish (Join-Path $root 'src/OpenBikeClick.App') -c Release "-p:VersionPrefix=$prefix" "-p:VersionSuffix=$suffix" -o $publish
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

& (Join-Path $PSScriptRoot 'collect-licences.ps1') -PublishDir $publish -LicencePage $licencePage

Write-Host "Compiling with $compiler"
& $compiler /Qp "/DAppVersion=$Version" "/DFileVersion=$prefix" "/DPublishDir=$publish" "/DLicencePage=$licencePage" "/O$artifacts" (Join-Path $PSScriptRoot 'OpenBikeClick.iss')
if ($LASTEXITCODE -ne 0) {
    throw "Inno Setup failed with exit code $LASTEXITCODE."
}

Write-Host "Built $setup ($([math]::Round((Get-Item -LiteralPath $setup).Length / 1MB, 1)) MB)"
