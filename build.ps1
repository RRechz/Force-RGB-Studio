$ErrorActionPreference = "Stop"
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$dist = Join-Path $dir "dist"
New-Item -ItemType Directory -Force -Path $dist | Out-Null

$appOut = Join-Path $dist "ForceRgbStudio.exe"
$legacyOut = Join-Path $dir "GamePowerRgbStudio.exe"
$setupOut = Join-Path $dist "ForceRgbStudio-Setup.exe"
$icoPath = Join-Path $dir "app.ico"

# 1. Build single-file standalone ForceRgbStudio.exe with embedded fonts & Win32 icon
& $csc /nologo /target:winexe /optimize+ /win32icon:$icoPath /out:$appOut `
  /r:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.dll" `
  /r:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Core.dll" `
  /r:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Drawing.dll" `
  /r:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Windows.Forms.dll" `
  /r:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Web.Extensions.dll" `
  /r:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Runtime.dll" `
  /r:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Runtime.InteropServices.WindowsRuntime.dll" `
  /r:"C:\Windows\System32\WinMetadata\Windows.Devices.winmd" `
  /r:"C:\Windows\System32\WinMetadata\Windows.Foundation.winmd" `
  /r:"C:\Windows\System32\WinMetadata\Windows.Storage.winmd" `
  /resource:"$(Join-Path $dir 'fonts\Inter.ttf'),Inter.ttf" `
  /resource:"$(Join-Path $dir 'fonts\InstrumentSerif-Italic.ttf'),InstrumentSerif-Italic.ttf" `
  /resource:"$(Join-Path $dir 'fonts\JetBrainsMono.ttf'),JetBrainsMono.ttf" `
  (Join-Path $dir "Localization.cs") `
  (Join-Path $dir "KeyLinkerBle.cs") `
  (Join-Path $dir "Engines.cs") `
  (Join-Path $dir "GameReactions.cs") `
  (Join-Path $dir "Ecosystem.cs") `
  (Join-Path $dir "Updater.cs") `
  (Join-Path $dir "AppConfig.cs") `
  (Join-Path $dir "CustomControls.cs") `
  (Join-Path $dir "MainForm.cs") `
  (Join-Path $dir "Program.cs")

Copy-Item $appOut $legacyOut -Force

# 2. Build single-file Windows Installer (ForceRgbStudio-Setup.exe) embedding ForceRgbStudio.exe & Win32 icon
& $csc /nologo /target:winexe /optimize+ /win32icon:$icoPath /out:$setupOut `
  /r:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.dll" `
  /r:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Core.dll" `
  /r:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Drawing.dll" `
  /r:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Windows.Forms.dll" `
  /r:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\Microsoft.CSharp.dll" `
  /resource:"$appOut,ForceRgbStudio.exe" `
  (Join-Path $dir "Installer.cs")

Write-Host "Build succeeded:"
Write-Host "  Portable EXE : $appOut"
Write-Host "  Windows Setup: $setupOut"
