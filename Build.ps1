param([string]$OutputName = 'CursorGlow.exe')
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path -LiteralPath $compiler)) { throw '.NET Framework C# compiler was not found.' }
$source = Join-Path $PSScriptRoot 'CursorGlow.cs'
$overlay = Join-Path $PSScriptRoot 'GlowOverlay.cs'
$form = Join-Path $PSScriptRoot 'GlowForm.cs'
$startup = Join-Path $PSScriptRoot 'StartupSettings.cs'
$icon = Join-Path $PSScriptRoot 'CursorGlow.ico'
if (-not (Test-Path -LiteralPath $icon)) { throw 'CursorGlow.ico was not found.' }
$output = Join-Path $PSScriptRoot $OutputName
$buildId = [Guid]::NewGuid().ToString('N')
$temporary = Join-Path $PSScriptRoot "CursorGlow-build-$buildId.exe"
$backup = Join-Path $PSScriptRoot "CursorGlow-build-$buildId.bak"
try {
    & $compiler /nologo /codepage:65001 /target:winexe /optimize+ "/win32icon:$icon" "/resource:$icon,CursorGlow.ico" /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Xml.dll "/out:$temporary" $source $overlay $form $startup
    if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
    if ([System.IO.File]::Exists($output)) {
        [System.IO.File]::Replace($temporary, $output, $backup)
    } else {
        [System.IO.File]::Move($temporary, $output)
    }
} finally {
    foreach ($path in @($temporary, $backup)) {
        if ([System.IO.File]::Exists($path)) {
            try { Remove-Item -LiteralPath $path } catch { Write-Warning "Could not remove $path" }
        }
    }
}
try {
    if (-not ('CursorGlowShellRefresh' -as [type])) {
        Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class CursorGlowShellRefresh {
    [DllImport("shell32.dll", CharSet=CharSet.Unicode)]
    public static extern void SHChangeNotify(int eventId, uint flags, string path, IntPtr other);
}
'@
    }
    [CursorGlowShellRefresh]::SHChangeNotify(0x2000, 0x0005, $output, [IntPtr]::Zero)
    [CursorGlowShellRefresh]::SHChangeNotify(0x2000, 0x0005, $icon, [IntPtr]::Zero)
} catch {
    Write-Warning 'The files were built, but Explorer could not be notified to refresh their icons.'
}
Write-Output "Built $output"
