#Requires -Version 5.1
#Requires -RunAsAdministrator

[CmdletBinding()]
param(
    [string] $Proxy = 'http://127.0.0.1:10808',

    [ValidateRange(1, 16)]
    [int] $Connections = 8,

    [string] $LogPath = 'E:\War_With_Nan\artifacts\setup\unity-android-install.log'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$workspaceRoot = [System.IO.Path]::GetFullPath('E:\War_With_Nan').TrimEnd('\')
$allowedLogRoot = [System.IO.Path]::GetFullPath(
    (Join-Path $workspaceRoot 'artifacts\setup')
).TrimEnd('\')
$resolvedLogPath = [System.IO.Path]::GetFullPath($LogPath)
$allowedPrefix = $allowedLogRoot + [System.IO.Path]::DirectorySeparatorChar
if (-not $resolvedLogPath.StartsWith(
        $allowedPrefix,
        [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "LogPath must be a file below '$allowedLogRoot'."
}

$logDirectory = Split-Path -Parent $resolvedLogPath
if (-not (Test-Path -LiteralPath $logDirectory)) {
    New-Item -ItemType Directory -Path $logDirectory -Force | Out-Null
}

$cacheSeederPath = Join-Path $PSScriptRoot 'Seed-UnityAndroidModuleCache.ps1'
if (-not (Test-Path -LiteralPath $cacheSeederPath -PathType Leaf)) {
    throw "Android module cache seeder is missing: $cacheSeederPath"
}

$installerPath = Join-Path $PSScriptRoot 'Install-UnityAndroidModules.ps1'
if (-not (Test-Path -LiteralPath $installerPath -PathType Leaf)) {
    throw "Android module installer is missing: $installerPath"
}

$transcriptStarted = $false
$processExitCode = 0
try {
    Start-Transcript -LiteralPath $resolvedLogPath -Append -Force | Out-Null
    $transcriptStarted = $true

    & $cacheSeederPath
    & $installerPath -Proxy $Proxy -Connections $Connections
    Write-Output 'Elevated Android module installation completed successfully.'
} catch {
    $processExitCode = 1
    Write-Error $_
} finally {
    if ($transcriptStarted) {
        Stop-Transcript | Out-Null
    }
}

exit $processExitCode
