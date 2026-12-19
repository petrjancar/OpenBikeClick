<#
.SYNOPSIS
    Installs, reinstalls and uninstalls OpenBikeClick silently and checks the result.

.DESCRIPTION
    Meant for CI. Refuses to run when OpenBikeClick is installed or has saved data for this
    user, because the check would remove that installation.

    Exit code 0 when everything passes, 1 otherwise.

.EXAMPLE
    pwsh installer/test-installer.ps1 -Setup artifacts/OpenBikeClick-1.2.3-setup.exe -Version 1.2.3
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string] $Setup,

    [Parameter(Mandatory)]
    [string] $Version
)

$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot -Parent
$timeout = [timespan]::FromMinutes(3)

function Get-SourceValue([string] $Path, [string] $Pattern) {
    $match = [regex]::Match((Get-Content -LiteralPath (Join-Path $root $Path) -Raw), $Pattern)
    if (-not $match.Success) {
        throw "'$Pattern' was not found in $Path."
    }

    $match.Groups[1].Value
}

# Read from the sources, so a renamed id or mutex in only one of them fails the check.
$appId = Get-SourceValue 'installer/OpenBikeClick.iss' '(?m)^AppId=\{(\{[0-9A-F-]+\})'
$mutexName = Get-SourceValue 'src/OpenBikeClick.App/Program.cs' 'RunningMutexName = "([^"]+)"'

$setupPath = (Resolve-Path -LiteralPath $Setup).Path
$installDir = Join-Path $env:LOCALAPPDATA 'Programs\OpenBikeClick'
$exe = Join-Path $installDir 'OpenBikeClick.exe'
$uninstaller = Join-Path $installDir 'unins000.exe'
$shortcut = Join-Path ([Environment]::GetFolderPath('Programs')) 'OpenBikeClick.lnk'
$dataDir = Join-Path $env:LOCALAPPDATA 'OpenBikeClick'
$marker = Join-Path $dataDir 'installer-check.txt'
# "Start with Windows": the command Windows runs, and its note that the user turned it on or off.
$startupKeys = @(
    Get-SourceValue 'src/OpenBikeClick.App/RegistryStartupEntry.cs' 'RunKey = @"([^"]+)"'
    Get-SourceValue 'src/OpenBikeClick.App/RegistryStartupEntry.cs' 'ApprovalKey = @"([^"]+)"'
) | ForEach-Object { "HKCU:\$_" }
$startupName = Get-SourceValue 'src/OpenBikeClick.App/RegistryStartupEntry.cs' 'ValueName = "([^"]+)"'
$uninstallKeys = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall'

function Get-AppEntry {
    @(Get-ChildItem -Path $uninstallKeys -ErrorAction SilentlyContinue |
            ForEach-Object { Get-ItemProperty -LiteralPath $_.PSPath } |
            Where-Object { $_.PSChildName -eq "${appId}_is1" -or $_.DisplayName -like 'OpenBikeClick*' })
}

function Get-StartupValue {
    # One string per value: the pipeline would take the binary value apart into its bytes.
    @(foreach ($key in $startupKeys) {
            $value = (Get-Item -LiteralPath $key -ErrorAction SilentlyContinue)?.GetValue($startupName)
            if ($null -ne $value) {
                $value -join ','
            }
        })
}

function Assert([bool] $Condition, [string] $What) {
    if (-not $Condition) {
        throw "Failed: $What"
    }

    Write-Host "  ok: $What"
}

# Runs the installer or uninstaller without any window and returns its exit code.
function Invoke-Silently([string] $Path) {
    $process = Start-Process -FilePath $Path -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART' -PassThru
    if (-not $process.WaitForExit($timeout)) {
        $process.Kill($true)
        throw "$(Split-Path $Path -Leaf) did not finish within $($timeout.TotalMinutes) minutes."
    }

    $process.ExitCode
}

foreach ($existing in $installDir, $dataDir, $shortcut) {
    if (Test-Path -LiteralPath $existing) {
        throw "OpenBikeClick is or was used by this Windows user ($existing exists). The check would remove it; run it in CI or in a clean Windows account."
    }
}
if ((Get-AppEntry).Count -gt 0) {
    throw 'OpenBikeClick is installed for this Windows user. The check would remove it; run it in CI or in a clean Windows account.'
}
if ((Get-StartupValue).Count -gt 0) {
    throw 'OpenBikeClick starts with Windows for this user. The check would change that; run it in CI or in a clean Windows account.'
}

Write-Host '1. Install'
Assert ((Invoke-Silently $setupPath) -eq 0) 'the installer succeeds'
Assert ((Get-Item -LiteralPath $exe).VersionInfo.ProductVersion -match "^$([regex]::Escape($Version))(\+|$)") "the app has version $Version"
Assert (Test-Path -LiteralPath $shortcut) 'the Start menu shortcut exists'
$target = (New-Object -ComObject WScript.Shell).CreateShortcut($shortcut).TargetPath
Assert ($target -eq $exe) 'the shortcut starts the app'
$entries = Get-AppEntry
Assert ($entries.Count -eq 1 -and $entries[0].DisplayVersion -eq $Version) "Windows lists the app once, with version $Version"
foreach ($file in 'LICENSE.txt', 'THIRD-PARTY-NOTICES.txt', 'licences') {
    Assert (Test-Path -LiteralPath (Join-Path $installDir $file)) "$file is installed"
}
Assert ((Get-StartupValue).Count -eq 0) 'Windows does not start the app'

Write-Host '2. Install again over it'
New-Item -ItemType Directory -Path $dataDir | Out-Null
Set-Content -LiteralPath $marker -Value 'kept'
foreach ($key in $startupKeys) {
    if (-not (Test-Path -LiteralPath $key)) {
        New-Item -Path $key -Force | Out-Null
    }
}
Set-ItemProperty -LiteralPath $startupKeys[0] -Name $startupName -Value "`"$exe`" --startup"
Set-ItemProperty -LiteralPath $startupKeys[1] -Name $startupName -Value ([byte[]] (2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0)) -Type Binary
$startup = Get-StartupValue
Assert ((Invoke-Silently $setupPath) -eq 0) 'the installer succeeds'
Assert ((Get-AppEntry).Count -eq 1) 'Windows still lists the app once'
Assert (Test-Path -LiteralPath $marker) 'the settings folder is kept'
Assert ($startup.Count -eq 2 -and (Get-StartupValue) -join '|' -eq ($startup -join '|')) 'Windows still starts the app as before'

Write-Host '3. Install and uninstall while the app is running'
$before = (Get-Item -LiteralPath $uninstaller).LastWriteTimeUtc
$running = [Threading.Mutex]::new($false, $mutexName)
try {
    Assert ((Invoke-Silently $setupPath) -ne 0) 'the installer stops'
    Assert ((Invoke-Silently $uninstaller) -ne 0) 'the uninstaller stops'
}
finally {
    $running.Dispose()
}
Assert ((Test-Path -LiteralPath $exe) -and (Get-Item -LiteralPath $uninstaller).LastWriteTimeUtc -eq $before) 'the installed app is unchanged'

Write-Host '4. Uninstall'
Assert ((Invoke-Silently $uninstaller) -eq 0) 'the uninstaller succeeds'
# The uninstaller removes itself from a helper process that may outlive it for a moment.
$deadline = [DateTime]::UtcNow.AddSeconds(30)
while ((Test-Path -LiteralPath $installDir) -and [DateTime]::UtcNow -lt $deadline) {
    Start-Sleep -Milliseconds 500
}
Assert (-not (Test-Path -LiteralPath $installDir)) 'the app folder is gone'
Assert (-not (Test-Path -LiteralPath $shortcut)) 'the Start menu shortcut is gone'
Assert ((Get-AppEntry).Count -eq 0) 'Windows no longer lists the app'
Assert ((Get-StartupValue).Count -eq 0) 'Windows no longer starts the app'
Assert (Test-Path -LiteralPath $marker) 'the settings folder is kept'
Remove-Item -LiteralPath $dataDir -Recurse -Force

Write-Host "The installer of version $Version passes."
