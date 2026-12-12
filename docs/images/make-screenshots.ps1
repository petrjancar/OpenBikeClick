<#
.SYNOPSIS
    Captures the window of the running OpenBikeClick as screenshot-light.png or screenshot-dark.png.

.DESCRIPTION
    The README shows these pictures. Start the app, connect the controller and MyWhoosh, open the
    Status page, then run this once with Windows in light mode and once in dark mode
    (CONTRIBUTING.md, Screenshots).

    The script brings the window to the front and renders it alone, so nothing behind it shows,
    with Windows 11's rounded corners and a transparent outside. It does not start, move or resize
    the app, and it changes no Windows setting.

    The capture code follows docs/images/make-screenshots.ps1 of WinParted
    (https://github.com/petrjancar/WinParted, MIT licence, Copyright (c) 2026 petrjancar).

.EXAMPLE
    pwsh docs/images/make-screenshots.ps1 -Theme light
#>
[CmdletBinding()]
param(
    # The Windows app mode the picture is taken in; it must match the current setting.
    [Parameter(Mandatory)]
    [ValidateSet('light', 'dark')]
    [string] $Theme,

    # Where to write the picture. Defaults to this folder; use another one for trials.
    [string] $OutDir = $PSScriptRoot
)

$ErrorActionPreference = 'Stop'

# The app follows "Choose your app mode"; 1 or no value means light.
$personalize = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize'
$light = (Get-ItemProperty -Path $personalize -Name AppsUseLightTheme -ErrorAction SilentlyContinue).AppsUseLightTheme
$current = if ($light -eq 0) { 'dark' } else { 'light' }
if ($current -ne $Theme) {
    throw "Windows apps are in $current mode, not $Theme. Change it in Settings, Personalization, Colors, 'Choose your app mode', wait until OpenBikeClick follows, and run this again."
}

$app = Get-Process -Name OpenBikeClick -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowHandle -ne 0 } | Select-Object -First 1
if (-not $app) {
    throw 'OpenBikeClick is not running. Start it, connect the controller and MyWhoosh, open the Status page, and run this again.'
}

Add-Type -AssemblyName System.Drawing
Add-Type @"
using System; using System.Runtime.InteropServices;
public static class ScreenshotWin32 {
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr v);
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT r, int s);
}
"@
# Per-monitor DPI awareness v2, so sizes are in real pixels.
[ScreenshotWin32]::SetProcessDpiAwarenessContext([IntPtr](-4)) | Out-Null

$h = $app.MainWindowHandle
if ([ScreenshotWin32]::IsIconic($h)) {
    throw 'The OpenBikeClick window is minimized. Restore it and run this again.'
}

# An inactive window draws a plain background instead of Mica.
[ScreenshotWin32]::SetForegroundWindow($h) | Out-Null
Start-Sleep -Milliseconds 800

# Render the window itself (PW_RENDERFULLCONTENT), then crop to the visible frame (DWMWA_EXTENDED_FRAME_BOUNDS).
$win = New-Object ScreenshotWin32+RECT
[ScreenshotWin32]::GetWindowRect($h, [ref]$win) | Out-Null
$vis = New-Object ScreenshotWin32+RECT
[ScreenshotWin32]::DwmGetWindowAttribute($h, 9, [ref]$vis, 16) | Out-Null
$full = New-Object System.Drawing.Bitmap ($win.R - $win.L), ($win.B - $win.T)
$graphics = [System.Drawing.Graphics]::FromImage($full)
$hdc = $graphics.GetHdc()
[ScreenshotWin32]::PrintWindow($h, $hdc, 2) | Out-Null
$graphics.ReleaseHdc($hdc)
$graphics.Dispose()
$x = $vis.L - $win.L; $y = $vis.T - $win.T; $w = $vis.R - $vis.L; $height = $vis.B - $vis.T

# PrintWindow leaves the window border unpainted (black): trim it.
function Test-Black($Color) { $Color.R -lt 8 -and $Color.G -lt 8 -and $Color.B -lt 8 }
$midX = $x + [int]($w / 2); $midY = $y + [int]($height / 2)
while (Test-Black $full.GetPixel($x, $midY)) { $x++; $w-- }
while (Test-Black $full.GetPixel($x + $w - 1, $midY)) { $w-- }
while (Test-Black $full.GetPixel($midX, $y)) { $y++; $height-- }
while (Test-Black $full.GetPixel($midX, $y + $height - 1)) { $height-- }

# Copy into a shape with Windows 11's rounded corners (8 px at 100 %), transparent outside.
$d = 2 * [int][Math]::Round(8 * [ScreenshotWin32]::GetDpiForWindow($h) / 96.0)
$path = New-Object System.Drawing.Drawing2D.GraphicsPath
$path.AddArc(0, 0, $d, $d, 180, 90); $path.AddArc($w - $d, 0, $d, $d, 270, 90)
$path.AddArc($w - $d, $height - $d, $d, $d, 0, 90); $path.AddArc(0, $height - $d, $d, $d, 90, 90)
$picture = New-Object System.Drawing.Bitmap $w, $height, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$graphics = [System.Drawing.Graphics]::FromImage($picture)
$graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$graphics.FillPath((New-Object System.Drawing.TextureBrush $full, (New-Object System.Drawing.Rectangle $x, $y, $w, $height)), $path)
$graphics.Dispose()
$full.Dispose()

$out = Join-Path $OutDir "screenshot-$Theme.png"
$picture.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)
$picture.Dispose()
Write-Host "Wrote $out ($w x $height). Check it before committing: it may show the controller's Bluetooth address or the network address of MyWhoosh's PC."
