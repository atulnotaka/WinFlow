<#
.SYNOPSIS
    WinFlow - Apple Shortcuts-style custom Windows notifications and micro-automations.
.EXAMPLE
    .\src\winflow.ps1 list
    .\src\winflow.ps1 run eye-break-20-20-20
    .\src\winflow.ps1 notify -Title "Hello" -Message "Task complete!"
    .\src\winflow.ps1 register
#>

[CmdletBinding()]
param(
    [Parameter(Position = 0)]
    [ValidateSet("list", "run", "notify", "register", "unregister", "help")]
    [string]$Command = "help",

    [Parameter(Position = 1)]
    [string]$Target,

    [string]$Title,
    [string]$Message,
    [string]$Category = "shortcut",
    [string]$Sound = "Default",
    [switch]$DryRun
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$RepoRoot = Split-Path -Parent $PSScriptRoot
$RecipesDir = Join-Path $RepoRoot "recipes"
$IconPath = Join-Path $RepoRoot "assets\winflow.png"
$WinFlowAppId = "WinFlow.App"
$FallbackAppId = "{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}\WindowsPowerShell\v1.0\powershell.exe"
$AumidRegPath = "HKCU:\Software\Classes\AppUserModelId\$WinFlowAppId"

function Register-WinFlowAppId {
    try {
        if (-not (Test-Path $AumidRegPath)) {
            New-Item -Path $AumidRegPath -Force | Out-Null
        }
        Set-ItemProperty -Path $AumidRegPath -Name "DisplayName" -Value "WinFlow" -Type String
        Set-ItemProperty -Path $AumidRegPath -Name "ShowInSettings" -Value 1 -Type DWord
        if (Test-Path $IconPath) {
            Set-ItemProperty -Path $AumidRegPath -Name "IconUri" -Value $IconPath -Type String
        }
        return $true
    }
    catch {
        return $false
    }
}

function Unregister-WinFlowAppId {
    if (Test-Path $AumidRegPath) {
        Remove-Item -Path $AumidRegPath -Recurse -Force
        Write-Output "Unregistered WinFlow Windows notification identity."
    }
    else {
        Write-Output "WinFlow notification identity was not registered."
    }
}

function Get-BatteryStatusText {
    try {
        $battery = Get-CimInstance -ClassName Win32_Battery -ErrorAction Stop | Select-Object -First 1
        if ($null -ne $battery -and $null -ne $battery.EstimatedChargeRemaining) {
            return "$($battery.EstimatedChargeRemaining)%"
        }
    }
    catch {
        # Desktop PCs or restricted environments may not expose Win32_Battery.
    }
    return "N/A"
}

function Expand-WinFlowPlaceholders {
    param([string]$Text)

    if ([string]::IsNullOrEmpty($Text)) {
        return $Text
    }

    $now = Get-Date
    $replacements = @{
        "{user}"     = $env:USERNAME
        "{computer}" = $env:COMPUTERNAME
        "{time}"     = $now.ToString("HH:mm")
        "{date}"     = $now.ToString("yyyy-MM-dd")
        "{battery}"  = (Get-BatteryStatusText)
    }

    $result = $Text
    foreach ($key in $replacements.Keys) {
        if ($result.Contains($key)) {
            $result = $result.Replace($key, $replacements[$key])
        }
    }
    return $result
}

function Build-ToastXmlString {
    param(
        [string]$ToastTitle,
        [string]$ToastMessage,
        [string]$ToastCategory = "shortcut",
        [string]$ToastSound = "Default",
        [array]$Actions = @()
    )

    $escapedTitle = [System.Security.SecurityElement]::Escape($ToastTitle)
    $escapedMessage = [System.Security.SecurityElement]::Escape($ToastMessage)
    $escapedAttribution = [System.Security.SecurityElement]::Escape("WinFlow · $ToastCategory")

    $logoXml = ""
    if (Test-Path $IconPath) {
        $escapedIconUri = [System.Security.SecurityElement]::Escape(([System.Uri]$IconPath).AbsoluteUri)
        $logoXml = "<image placement=`"appLogoOverride`" hint-crop=`"circle`" src=`"$escapedIconUri`" />"
    }

    $actionsXml = ""
    if ($Actions.Count -gt 0) {
        $actionElements = foreach ($item in $Actions) {
            $label = [System.Security.SecurityElement]::Escape([string]$item.label)
            $arg = [System.Security.SecurityElement]::Escape([string]$item.action)
            "<action content=`"$label`" arguments=`"$arg`" activationType=`"background`" />"
        }
        $actionsXml = "<actions>$($actionElements -join '')</actions>"
    }

    $audioXml = if ($ToastSound -eq "Silent") {
        '<audio silent="true" />'
    }
    else {
        '<audio src="ms-winsoundevent:Notification.Default" />'
    }

    return @"
<toast>
  <visual>
    <binding template="ToastGeneric">
      $logoXml
      <text>$escapedTitle</text>
      <text>$escapedMessage</text>
      <text placement="attribution">$escapedAttribution</text>
    </binding>
  </visual>
  $audioXml
  $actionsXml
</toast>
"@
}

function Send-WinFlowToast {
    param(
        [Parameter(Mandatory = $true)][string]$ToastTitle,
        [Parameter(Mandatory = $true)][string]$ToastMessage,
        [string]$ToastCategory = "shortcut",
        [string]$ToastSound = "Default",
        [array]$Actions = @(),
        [switch]$PreviewOnly
    )

    $resolvedTitle = Expand-WinFlowPlaceholders -Text $ToastTitle
    $resolvedMessage = Expand-WinFlowPlaceholders -Text $ToastMessage
    $xmlString = Build-ToastXmlString `
        -ToastTitle $resolvedTitle `
        -ToastMessage $resolvedMessage `
        -ToastCategory $ToastCategory `
        -ToastSound $ToastSound `
        -Actions $Actions

    if ($PreviewOnly) {
        Write-Output "[DryRun] AppId:   $WinFlowAppId"
        Write-Output "[DryRun] Title:   $resolvedTitle"
        Write-Output "[DryRun] Message: $resolvedMessage"
        Write-Output "[DryRun] Sound:   $ToastSound"
        return
    }

    $activeAppId = if (Register-WinFlowAppId) { $WinFlowAppId } else { $FallbackAppId }

    [Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications, ContentType = WindowsRuntime] | Out-Null
    [Windows.Data.Xml.Dom.XmlDocument, Windows.Data.Xml.Dom.XmlDocument, ContentType = WindowsRuntime] | Out-Null

    $xmlDoc = New-Object Windows.Data.Xml.Dom.XmlDocument
    $xmlDoc.LoadXml($xmlString)

    $toast = New-Object Windows.UI.Notifications.ToastNotification $xmlDoc
    $notifier = [Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier($activeAppId)
    $notifier.Show($toast)

    Write-Output "Notification sent ($activeAppId): $resolvedTitle"
}

function Show-RecipeList {
    if (-not (Test-Path $RecipesDir)) {
        Write-Warning "Recipes directory not found: $RecipesDir"
        return
    }

    $files = Get-ChildItem -Path $RecipesDir -Filter "*.json" | Sort-Object Name
    if ($files.Count -eq 0) {
        Write-Output "No recipes found in $RecipesDir."
        return
    }

    Write-Output "Available WinFlow Recipes:"
    Write-Output "--------------------------"
    foreach ($file in $files) {
        $recipe = Get-Content -Path $file.FullName -Raw | ConvertFrom-Json
        $cat = if ($recipe.PSObject.Properties["category"]) { $recipe.category } else { "general" }
        Write-Output ("  {0,-24} [{1}] {2}" -f $recipe.name, $cat, $recipe.title)
    }
}

function Invoke-Recipe {
    param(
        [string]$RecipeTarget,
        [switch]$PreviewOnly
    )

    if ([string]::IsNullOrWhiteSpace($RecipeTarget)) {
        throw "Please specify a recipe name or path. Run '.\src\winflow.ps1 list' to see available recipes."
    }

    $candidatePath = if (Test-Path $RecipeTarget) {
        $RecipeTarget
    }
    else {
        $cleanName = $RecipeTarget -replace '\.json$', ''
        Join-Path $RecipesDir "$cleanName.json"
    }

    if (-not (Test-Path $candidatePath)) {
        throw "Recipe not found: $RecipeTarget"
    }

    $recipe = Get-Content -Path $candidatePath -Raw | ConvertFrom-Json
    $recipeCategory = if ($recipe.PSObject.Properties["category"] -and $recipe.category) { [string]$recipe.category } else { "shortcut" }
    $recipeSound = if ($recipe.PSObject.Properties["sound"] -and $recipe.sound) { [string]$recipe.sound } else { "Default" }
    $recipeActions = if ($recipe.PSObject.Properties["actions"] -and $recipe.actions) { @($recipe.actions) } else { @() }

    Send-WinFlowToast `
        -ToastTitle ([string]$recipe.title) `
        -ToastMessage ([string]$recipe.message) `
        -ToastCategory $recipeCategory `
        -ToastSound $recipeSound `
        -Actions $recipeActions `
        -PreviewOnly:$PreviewOnly
}

function Show-Help {
    Write-Output @"
WinFlow - Custom Windows Notifications & Shortcut Recipes

Usage:
  powershell -ExecutionPolicy Bypass -File .\src\winflow.ps1 list
  powershell -ExecutionPolicy Bypass -File .\src\winflow.ps1 run <recipe-name> [-DryRun]
  powershell -ExecutionPolicy Bypass -File .\src\winflow.ps1 notify -Title "<title>" -Message "<message>" [-Sound Default|Silent] [-DryRun]
  powershell -ExecutionPolicy Bypass -File .\src\winflow.ps1 register
  powershell -ExecutionPolicy Bypass -File .\src\winflow.ps1 unregister
  powershell -ExecutionPolicy Bypass -File .\src\winflow.ps1 help
"@
}

switch ($Command) {
    "list" {
        Show-RecipeList
    }
    "run" {
        Invoke-Recipe -RecipeTarget $Target -PreviewOnly:$DryRun
    }
    "notify" {
        if ([string]::IsNullOrWhiteSpace($Title) -or [string]::IsNullOrWhiteSpace($Message)) {
            throw "Both -Title and -Message are required for 'notify'."
        }
        Send-WinFlowToast -ToastTitle $Title -ToastMessage $Message -ToastCategory $Category -ToastSound $Sound -PreviewOnly:$DryRun
    }
    "register" {
        if (Register-WinFlowAppId) {
            Write-Output "Registered WinFlow Windows notification identity ($WinFlowAppId)."
        }
        else {
            throw "Failed to register WinFlow Windows notification identity."
        }
    }
    "unregister" {
        Unregister-WinFlowAppId
    }
    default {
        Show-Help
    }
}
