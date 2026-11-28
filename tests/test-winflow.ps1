Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$RepoRoot = Split-Path -Parent $PSScriptRoot
$WinFlowScript = Join-Path $RepoRoot "src\winflow.ps1"
$RecipesDir = Join-Path $RepoRoot "recipes"

Write-Output "1. Validating recipe JSON files..."
$recipeFiles = Get-ChildItem -Path $RecipesDir -Filter "*.json"
if ($recipeFiles.Count -eq 0) {
    throw "No recipe JSON files found in $RecipesDir"
}

foreach ($file in $recipeFiles) {
    $data = Get-Content -Path $file.FullName -Raw | ConvertFrom-Json
    foreach ($field in @("name", "title", "message")) {
        if (-not $data.PSObject.Properties[$field] -or [string]::IsNullOrWhiteSpace([string]$data.$field)) {
            throw "Recipe '$($file.Name)' is missing required field '$field'."
        }
    }
    $expectedName = [System.IO.Path]::GetFileNameWithoutExtension($file.Name)
    if ($data.name -ne $expectedName) {
        throw "Recipe '$($file.Name)' has name '$($data.name)', expected '$expectedName'."
    }
}
Write-Output "   Validated $($recipeFiles.Count) recipes."

Write-Output "2. Testing 'winflow.ps1 list'..."
$listOutput = (& $WinFlowScript list) -join "`n"
if ($listOutput -notmatch "eye-break-20-20-20") {
    throw "'winflow.ps1 list' did not include expected recipe 'eye-break-20-20-20'."
}

Write-Output "3. Testing 'winflow.ps1 run <recipe> -DryRun'..."
foreach ($file in $recipeFiles) {
    $name = [System.IO.Path]::GetFileNameWithoutExtension($file.Name)
    $runOutput = (& $WinFlowScript run $name -DryRun) -join "`n"
    if ($runOutput -notmatch "\[DryRun\] Title:") {
        throw "'winflow.ps1 run $name -DryRun' did not produce expected DryRun output."
    }
}

Write-Output "4. Testing 'winflow.ps1 notify -DryRun'..."
$notifyOutput = (& $WinFlowScript notify -Title "Test Title" -Message "Hello {user}" -DryRun) -join "`n"
if ($notifyOutput -notmatch "\[DryRun\] Title:\s+Test Title" -or $notifyOutput -match "\{user\}") {
    throw "'winflow.ps1 notify -DryRun' failed placeholder expansion."
}

Write-Output "All WinFlow tests passed!"
