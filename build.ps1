Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"

$RepoRoot = $PSScriptRoot
$DistDir = Join-Path $RepoRoot "dist"
$PackageDir = Join-Path $DistDir "WinFlow"
$SourceFile = Join-Path $RepoRoot "src\WinFlowApp.cs"
$IconFile = Join-Path $RepoRoot "assets\winflow.ico"
$OutputExe = Join-Path $PackageDir "WinFlow.exe"
$ZipPath = Join-Path $DistDir "WinFlow-windows.zip"

$cscPath = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $cscPath)) {
    throw "C# compiler not found at $cscPath"
}

if (Test-Path $DistDir) {
    Stop-Process -Name "WinFlow" -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 300
    Remove-Item -Path $DistDir -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $PackageDir | Out-Null

Write-Output "Compiling WinFlow.exe..."
& $cscPath `
    /nologo `
    /target:winexe `
    /optimize+ `
    /win32icon:"$IconFile" `
    /reference:System.dll `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    /reference:System.Web.Extensions.dll `
    /out:"$OutputExe" `
    "$SourceFile"

if ($LASTEXITCODE -ne 0 -or -not (Test-Path $OutputExe)) {
    throw "Build failed."
}

Copy-Item -Path (Join-Path $RepoRoot "recipes") -Destination (Join-Path $PackageDir "recipes") -Recurse
Copy-Item -Path (Join-Path $RepoRoot "assets") -Destination (Join-Path $PackageDir "assets") -Recurse
New-Item -ItemType Directory -Force -Path (Join-Path $PackageDir "src") | Out-Null
Copy-Item -Path (Join-Path $RepoRoot "src\winflow.ps1") -Destination (Join-Path $PackageDir "src\winflow.ps1")
Copy-Item -Path (Join-Path $RepoRoot "README.md") -Destination (Join-Path $PackageDir "README.md")
Copy-Item -Path (Join-Path $RepoRoot "LICENSE") -Destination (Join-Path $PackageDir "LICENSE")
Copy-Item -Path (Join-Path $RepoRoot "install.ps1") -Destination (Join-Path $PackageDir "install.ps1")

Compress-Archive -Path "$PackageDir\*" -DestinationPath $ZipPath -Force
Write-Output "Build complete:"
Write-Output "  Executable: $OutputExe"
Write-Output "  Archive:    $ZipPath"
