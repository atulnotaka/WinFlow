Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$InstallDir = Join-Path $env:LOCALAPPDATA "WinFlow"
$SourceDir = if (Test-Path (Join-Path $PSScriptRoot "dist\WinFlow\WinFlow.exe")) {
    Join-Path $PSScriptRoot "dist\WinFlow"
}
else {
    $PSScriptRoot
}

$ExeSource = Join-Path $SourceDir "WinFlow.exe"
if (-not (Test-Path $ExeSource)) {
    throw "WinFlow.exe not found in $SourceDir. Run .\build.ps1 first."
}

New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null
Copy-Item -Path "$SourceDir\*" -Destination $InstallDir -Recurse -Force

$TargetExe = Join-Path $InstallDir "WinFlow.exe"
$StartMenuDir = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs"
$ShortcutPath = Join-Path $StartMenuDir "WinFlow.lnk"

$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($ShortcutPath)
$shortcut.TargetPath = $TargetExe
$shortcut.WorkingDirectory = $InstallDir
$shortcut.Description = "WinFlow — Windows Shortcuts & Custom Notifications"
$ico = Join-Path $InstallDir "assets\winflow.ico"
if (Test-Path $ico) {
    $shortcut.IconLocation = $ico
}
$shortcut.Save()

Write-Output "WinFlow installed to: $InstallDir"
Write-Output "Start Menu shortcut created: $ShortcutPath"
Start-Process -FilePath $TargetExe
