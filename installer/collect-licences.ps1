<#
.SYNOPSIS
    Collects the licence texts of everything the published app ships.

.DESCRIPTION
    Reads OpenBikeClick.deps.json in the publish folder and finds every NuGet package and
    runtime pack it names in the local NuGet cache. Writes into the publish folder:
      LICENSE.txt              the licence of OpenBikeClick
      THIRD-PARTY-NOTICES.txt  every component with its version, licence and licence text
      licences\<package>\      the licence and notice files of the component
    and, outside of it, the text of the installer's licence page: the licence of OpenBikeClick
    followed by the Windows App SDK terms, which users of the app have to accept.

    Fails when a component has a licence the project does not allow (AGENTS.md, Licences) or
    no licence text to ship.

.EXAMPLE
    pwsh installer/collect-licences.ps1 -PublishDir artifacts/publish -LicencePage artifacts/licence-page.txt
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string] $PublishDir,

    [Parameter(Mandatory)]
    [string] $LicencePage
)

$ErrorActionPreference = 'Stop'

$AllowedExpressions = 'MIT', 'BSD-2-Clause', 'BSD-3-Clause', 'Apache-2.0'

# Microsoft platform SDKs, allowed under their own terms (docs/poc-spec.md, deviation D-6).
$PlatformSdks = 'Microsoft.WindowsAppSDK.*', 'Microsoft.Web.WebView2', 'Microsoft.Windows.SDK.NET.Ref'

# Packages of the .NET project ship no licence file of their own; the runtime pack holds the same MIT text.
$RuntimePack = 'Microsoft.NETCore.App.Runtime.win-x64'
$DotNetRepository = '^https://github\.com/dotnet/'

$root = Split-Path $PSScriptRoot -Parent
$cache = (dotnet nuget locals global-packages --list) -replace '^global-packages:\s*', ''
if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $cache)) {
    throw "The NuGet cache was not found ('$cache')."
}

$libraries = (Get-Content -LiteralPath (Join-Path $PublishDir 'OpenBikeClick.deps.json') -Raw | ConvertFrom-Json -AsHashtable).libraries
$components = foreach ($key in $libraries.Keys | Sort-Object) {
    if ($libraries[$key].type -notin 'package', 'runtimepack') {
        continue
    }

    $name, $version = $key -split '/', 2
    $name = $name -replace '^runtimepack\.', ''
    $folder = Join-Path $cache $name.ToLowerInvariant() $version
    $nuspec = Join-Path $folder "$($name.ToLowerInvariant()).nuspec"
    if (-not (Test-Path -LiteralPath $nuspec)) {
        throw "$name $version is shipped with the app, but is not in the NuGet cache, so its licence is unknown."
    }

    $metadata = ([xml](Get-Content -LiteralPath $nuspec -Raw)).package.metadata
    $files = @(Get-ChildItem -LiteralPath $folder -File | Where-Object Name -Match 'licen[cs]e|notice')
    $expression = if ($metadata.license.type -eq 'expression') { $metadata.license.InnerText }
    $isPlatformSdk = @($PlatformSdks | Where-Object { $name -like $_ }).Count -gt 0
    $hasLicenceText = @($files | Where-Object Name -Match 'licen[cs]e').Count -gt 0

    if ($isPlatformSdk) {
        $licence = 'Microsoft terms, see the text'
        $text = if ($hasLicenceText) { "licences\$name" } else { $metadata.licenseUrl }
    }
    elseif ($expression -in $AllowedExpressions) {
        $licence = $expression
        $text = if ($hasLicenceText) { "licences\$name" }
        elseif ($expression -eq 'MIT' -and $metadata.repository.url -match $DotNetRepository) { "licences\$RuntimePack" }
    }
    else {
        throw "$name $version is shipped with the app, but its licence is not allowed or not stated ('$($metadata.license.InnerText)' $($metadata.licenseUrl)). See Licences in AGENTS.md."
    }

    if (-not $text) {
        throw "$name $version is shipped with the app, but has no licence text to ship with it."
    }

    [pscustomobject]@{ Name = $name; Version = $version; Licence = $licence; Text = $text; Files = $files; Folder = $folder }
}

$licences = Join-Path $PublishDir 'licences'
if (Test-Path -LiteralPath $licences) {
    Remove-Item -LiteralPath $licences -Recurse -Force
}

foreach ($component in $components | Where-Object { $_.Files.Count -gt 0 }) {
    $target = New-Item -ItemType Directory -Force (Join-Path $licences $component.Name)
    $component.Files | Copy-Item -Destination $target
}

Copy-Item -LiteralPath (Join-Path $root 'LICENSE') -Destination (Join-Path $PublishDir 'LICENSE.txt')

$notices = @(
    'OpenBikeClick includes the third-party components below. Each is used under its own licence.'
    'Paths are relative to this file.'
    foreach ($component in $components) {
        ''
        "$($component.Name) $($component.Version)"
        "  Licence: $($component.Licence)"
        "  Text:    $($component.Text)"
    }
)
Set-Content -LiteralPath (Join-Path $PublishDir 'THIRD-PARTY-NOTICES.txt') -Value $notices -Encoding utf8BOM

$windowsAppSdkTerms = @(
    $components | Where-Object Name -Like 'Microsoft.WindowsAppSDK.*' |
        ForEach-Object { (Get-Content -LiteralPath (Join-Path $_.Folder 'license.txt') -Raw).Trim() } |
        Select-Object -Unique
)
if ($windowsAppSdkTerms.Count -eq 0) {
    throw 'The Windows App SDK terms for the licence page were not found.'
}

$page = @(
    'OPENBIKECLICK'
    ''
    (Get-Content -LiteralPath (Join-Path $root 'LICENSE') -Raw).Trim()
    ''
    '________________________________________'
    ''
    'MICROSOFT COMPONENTS'
    ''
    'OpenBikeClick includes the Microsoft Windows App SDK. It is not covered by the licence above, but by the terms below.'
    ''
    $windowsAppSdkTerms -join "`r`n`r`n"
)
Set-Content -LiteralPath $LicencePage -Value $page -Encoding utf8BOM

Write-Host "Licences of $(@($components).Count) components collected."
