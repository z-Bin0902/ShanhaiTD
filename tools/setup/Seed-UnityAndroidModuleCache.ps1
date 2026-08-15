#Requires -Version 5.1
#Requires -RunAsAdministrator

<#
.SYNOPSIS
Safely seeds Unity's Android module cache from verified preflight archives.

.DESCRIPTION
This script is deliberately version- and path-locked. It reads the adjacent
Unity component manifest, requires it to match twelve baked-in trust anchors,
and copies only complete, cryptographically verified ZIP packages from the
workspace preflight directory into the fixed Unity AndroidPlayer cache.

Existing cache files are verified and never overwritten or removed. Each new
file is copied to a unique temporary file in the destination directory,
verified again, and atomically renamed without replacement. The preflight
source is never moved, changed, or deleted. The Unity marker ZIP has no trusted
hash and is intentionally not seeded.
#>

[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$ExpectedEditorVersion = '6000.3.21f1'
$ExpectedChangeset = 'c02631ffc030'
$ExpectedWorkspaceRoot = 'E:\War_With_Nan'
$ExpectedSourceRoot = 'E:\War_With_Nan\artifacts\setup\preflight'
$ExpectedManifestPath = 'E:\War_With_Nan\tools\setup\unity-6000.3.21f1-windows-x64.json'
$ExpectedUnityPath = 'C:\Program Files\Unity\Hub\Editor\6000.3.21f1'
$ExpectedAndroidPlayerRoot = 'C:\Program Files\Unity\Hub\Editor\6000.3.21f1\Editor\Data\PlaybackEngines\AndroidPlayer'
$ExpectedTargetRoot = 'C:\Program Files\Unity\Hub\Editor\6000.3.21f1\Editor\Data\PlaybackEngines\AndroidPlayer\.codex-module-cache'

# These twelve constants are the trust anchor. The editable JSON must agree
# exactly before any preflight archive or existing cache file is trusted.
$TrustedComponents = [ordered]@{
    'editor' = [pscustomobject]@{
        FileName = 'UnitySetup64-6000.3.21f1.exe'
        Url = 'https://download.unity3d.com/download_unity/c02631ffc030/Windows64EditorInstaller/UnitySetup64-6000.3.21f1.exe'
        Size = [long]4092408560
        HashAlgorithm = 'MD5'
        Hash = '0b7e4574fd3acc06b5306ed6cc72078a'
        InstallKind = 'silentExe'
    }
    'android' = [pscustomobject]@{
        FileName = 'UnitySetup-Android-Support-for-Editor-6000.3.21f1.exe'
        Url = 'https://download.unity3d.com/download_unity/c02631ffc030/TargetSupportInstaller/UnitySetup-Android-Support-for-Editor-6000.3.21f1.exe'
        Size = [long]1543783160
        HashAlgorithm = 'MD5'
        Hash = 'bb328edd0579f29abd704d12b5405f22'
        InstallKind = 'silentExe'
    }
    'android-open-jdk-17.0.18+8' = [pscustomobject]@{
        FileName = 'jdk17.0.18-8_15e8817d1f5db6db3571ebe7430ef37f7fa8e60e8ff6f3e18ca1cb4c29f78774.zip'
        Url = 'https://download.unity3d.com/download_unity/open-jdk/open-jdk-win-x64/jdk17.0.18-8_15e8817d1f5db6db3571ebe7430ef37f7fa8e60e8ff6f3e18ca1cb4c29f78774.zip'
        Size = [long]118110508
        HashAlgorithm = 'SHA256'
        Hash = '15e8817d1f5db6db3571ebe7430ef37f7fa8e60e8ff6f3e18ca1cb4c29f78774'
        InstallKind = 'zip'
    }
    'android-sdk-ndk-tools' = [pscustomobject]@{
        FileName = '1_5312bb398affd0d94b90d3780976e1a162aa91944ef6bb40c8feb10ad6cc360d.zip'
        Url = 'https://download.unity3d.com/download_unity/android-sdk-tools/1_5312bb398affd0d94b90d3780976e1a162aa91944ef6bb40c8feb10ad6cc360d.zip'
        Size = [long]166
        HashAlgorithm = 'None'
        Hash = ''
        InstallKind = 'zip'
    }
    'android-ndk-r27c' = [pscustomobject]@{
        FileName = 'android-ndk-r27c-windows.zip'
        Url = 'https://dl.google.com/android/repository/android-ndk-r27c-windows.zip'
        Size = [long]781511249
        HashAlgorithm = 'SHA1'
        Hash = 'ac5f7762764b1f15341094e148ad4f847d050c38'
        InstallKind = 'zip'
    }
    'cmake-3.22.1' = [pscustomobject]@{
        FileName = 'cmake-3.22.1-windows.zip'
        Url = 'https://dl.google.com/android/repository/cmake-3.22.1-windows.zip'
        Size = [long]16116742
        HashAlgorithm = 'SHA1'
        Hash = '292778f32a7d5183e1c49c7897b870653f2d2c1b'
        InstallKind = 'zip'
    }
    'android-sdk-build-tools-36.0.0' = [pscustomobject]@{
        FileName = 'build-tools_r36_windows.zip'
        Url = 'https://dl.google.com/android/repository/build-tools_r36_windows.zip'
        Size = [long]58699878
        HashAlgorithm = 'SHA1'
        Hash = 'f16ccffd34de8790dede813a6c7d8e2c11a27b50'
        InstallKind = 'zip'
    }
    'android-sdk-platform-tools-36.0.0' = [pscustomobject]@{
        FileName = 'platform-tools_r36.0.0-win.zip'
        Url = 'https://dl.google.com/android/repository/platform-tools_r36.0.0-win.zip'
        Size = [long]7138784
        HashAlgorithm = 'SHA1'
        Hash = '18bb505f9fbfbdf1e44fca4d794e74e01b63d30e'
        InstallKind = 'zip'
    }
    'android-sdk-platforms-34' = [pscustomobject]@{
        FileName = 'platform-34-ext7_r02.zip'
        Url = 'https://dl.google.com/android/repository/platform-34-ext7_r02.zip'
        Size = [long]63180079
        HashAlgorithm = 'SHA1'
        Hash = 'f09b07da8aea238a81b71d6fedb815e13aa13e58'
        InstallKind = 'zip'
    }
    'android-sdk-platforms-35' = [pscustomobject]@{
        FileName = 'platform-35_r01.zip'
        Url = 'https://dl.google.com/android/repository/platform-35_r01.zip'
        Size = [long]64281654
        HashAlgorithm = 'SHA1'
        Hash = 'c84ed39cecaeec13bc06c67639fcf86734013d98'
        InstallKind = 'zip'
    }
    'android-sdk-platforms-36' = [pscustomobject]@{
        FileName = 'platform-36_r02.zip'
        Url = 'https://dl.google.com/android/repository/platform-36_r02.zip'
        Size = [long]65878410
        HashAlgorithm = 'SHA1'
        Hash = '2c1a80dd4d9f7d0e6dd336ec603d9b5c55a6f576'
        InstallKind = 'zip'
    }
    'android-sdk-command-line-tools-16.0' = [pscustomobject]@{
        FileName = 'commandlinetools-win-12266719_latest.zip'
        Url = 'https://dl.google.com/android/repository/commandlinetools-win-12266719_latest.zip'
        Size = [long]143481958
        HashAlgorithm = 'SHA384'
        Hash = 'dc7eaad109a2bea0f2afcf30f4bf00b183bdc86b78d70fceaff258a9c95163665b0a1de4760b8abb201060ce89c3259e'
        InstallKind = 'zip'
    }
}

function Get-AbsolutePath {
    param([Parameter(Mandatory = $true)][string] $Path)

    if (-not [System.IO.Path]::IsPathRooted($Path)) {
        $Path = Join-Path (Get-Location).Path $Path
    }

    return [System.IO.Path]::GetFullPath($Path).TrimEnd('\')
}

function Assert-ExactPath {
    param(
        [Parameter(Mandatory = $true)][string] $Path,
        [Parameter(Mandatory = $true)][string] $Expected
    )

    $fullPath = Get-AbsolutePath $Path
    $fullExpected = Get-AbsolutePath $Expected
    if (-not $fullPath.Equals($fullExpected, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Path is not the locked expected path '$fullExpected': $fullPath"
    }
    return $fullPath
}

function Assert-PathIsWithin {
    param(
        [Parameter(Mandatory = $true)][string] $Path,
        [Parameter(Mandatory = $true)][string] $Root,
        [switch] $AllowRoot
    )

    $fullPath = Get-AbsolutePath $Path
    $fullRoot = Get-AbsolutePath $Root
    if ($AllowRoot -and $fullPath.Equals($fullRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
        return $fullPath
    }

    $prefix = $fullRoot + [System.IO.Path]::DirectorySeparatorChar
    if (-not $fullPath.StartsWith($prefix, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Unsafe path outside the locked root '$fullRoot': $fullPath"
    }
    return $fullPath
}

function Assert-NoExistingReparsePoint {
    param(
        [Parameter(Mandatory = $true)][string] $Path,
        [Parameter(Mandatory = $true)][string] $StopAt
    )

    $current = Get-AbsolutePath $Path
    $stop = Get-AbsolutePath $StopAt
    [void](Assert-PathIsWithin -Path $current -Root $stop -AllowRoot)

    while ($true) {
        $item = Get-Item -LiteralPath $current -Force -ErrorAction SilentlyContinue
        if ($null -ne $item -and
            ($item.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
            throw "Reparse points are not allowed in a locked cache path: $current"
        }

        if ($current.Equals($stop, [System.StringComparison]::OrdinalIgnoreCase)) {
            break
        }

        $parent = Split-Path -Parent $current
        if ([string]::IsNullOrWhiteSpace($parent) -or $parent -eq $current) {
            throw "Could not reach locked root '$stop' while checking '$Path'."
        }
        $current = $parent.TrimEnd('\')
    }
}

function Assert-Administrator {
    $identity = [System.Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = New-Object System.Security.Principal.WindowsPrincipal($identity)
    $administrator = [System.Security.Principal.WindowsBuiltInRole]::Administrator
    if (-not $principal.IsInRole($administrator)) {
        throw 'Cache seeding requires an elevated PowerShell window (Run as administrator).'
    }
}

function Get-NormalizedHash {
    param([AllowEmptyString()][string] $Value)

    return ($Value -replace '[^0-9A-Fa-f]', '').ToUpperInvariant()
}

function Get-ManifestComponent {
    param(
        [Parameter(Mandatory = $true)] $Manifest,
        [Parameter(Mandatory = $true)][string] $Id
    )

    $matches = @($Manifest.components | Where-Object { [string]$_.id -eq $Id })
    if ($matches.Count -ne 1) {
        throw "Manifest must contain exactly one component named '$Id'."
    }
    return $matches[0]
}

function Assert-TrustedManifest {
    param([Parameter(Mandatory = $true)] $Manifest)

    if ([string]$Manifest.editorVersion -ne $ExpectedEditorVersion) {
        throw "Manifest editorVersion must be $ExpectedEditorVersion."
    }
    if ([string]$Manifest.changeset -ne $ExpectedChangeset) {
        throw "Manifest changeset must be $ExpectedChangeset."
    }
    if ([string]$Manifest.platform -ne 'WINDOWS' -or
        [string]$Manifest.architecture -ne 'X86_64') {
        throw 'Manifest must target WINDOWS/X86_64.'
    }

    $manifestUnityPath = Get-AbsolutePath ([string]$Manifest.defaultInstallPath)
    if (-not $manifestUnityPath.Equals($ExpectedUnityPath, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Manifest install path is not the locked Unity path: $manifestUnityPath"
    }

    $components = @($Manifest.components)
    if ($components.Count -ne $TrustedComponents.Count) {
        throw "Manifest component count mismatch. Expected $($TrustedComponents.Count), got $($components.Count)."
    }

    $ids = @($components | ForEach-Object { [string]$_.id })
    if (@($ids | Sort-Object -Unique).Count -ne $ids.Count) {
        throw 'Manifest contains duplicate component IDs.'
    }

    foreach ($id in $TrustedComponents.Keys) {
        $component = Get-ManifestComponent -Manifest $Manifest -Id $id
        $trusted = $TrustedComponents[$id]
        foreach ($property in @('FileName', 'Url', 'HashAlgorithm', 'InstallKind')) {
            $manifestProperty = switch ($property) {
                'FileName' { [string]$component.fileName }
                'Url' { [string]$component.url }
                'HashAlgorithm' { [string]$component.hashAlgorithm }
                'InstallKind' { [string]$component.installKind }
            }
            if (-not $manifestProperty.Equals([string]$trusted.$property, [System.StringComparison]::Ordinal)) {
                throw "Manifest trust check failed for $id.$property."
            }
        }

        if ([long]$component.size -ne [long]$trusted.Size) {
            throw "Manifest trust check failed for $id.size."
        }
        if (-not ([string]$component.hash).Equals(
                [string]$trusted.Hash,
                [System.StringComparison]::OrdinalIgnoreCase)) {
            throw "Manifest trust check failed for $id.hash."
        }

        $fileName = [string]$trusted.FileName
        if ([System.IO.Path]::GetFileName($fileName) -ne $fileName -or
            $fileName.IndexOfAny([System.IO.Path]::GetInvalidFileNameChars()) -ge 0) {
            throw "Trusted component '$id' does not have a safe leaf filename."
        }
        if ([string]$trusted.InstallKind -eq 'zip' -and
            -not $fileName.EndsWith('.zip', [System.StringComparison]::OrdinalIgnoreCase)) {
            throw "Trusted ZIP component '$id' does not have a .zip filename."
        }
    }
}

function Assert-VerifiedZip {
    param(
        [Parameter(Mandatory = $true)] $Trusted,
        [Parameter(Mandatory = $true)][string] $Path,
        [Parameter(Mandatory = $true)][string] $LockedRoot
    )

    $fullPath = Assert-PathIsWithin -Path $Path -Root $LockedRoot
    Assert-NoExistingReparsePoint -Path $fullPath -StopAt $LockedRoot

    $item = Get-Item -LiteralPath $fullPath -Force -ErrorAction SilentlyContinue
    if ($null -eq $item -or $item.PSIsContainer) {
        throw "Required ZIP file is missing or is not a file: $fullPath"
    }
    if (($item.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
        throw "ZIP file must not be a reparse point: $fullPath"
    }
    if ([long]$item.Length -ne [long]$Trusted.Size) {
        throw "Size mismatch for $fullPath. Expected $($Trusted.Size), got $($item.Length)."
    }

    $algorithm = [string]$Trusted.HashAlgorithm
    $expectedHash = Get-NormalizedHash ([string]$Trusted.Hash)
    if ($algorithm -eq 'None' -or [string]::IsNullOrWhiteSpace($expectedHash)) {
        throw "A cryptographic hash is required before seeding $($Trusted.FileName)."
    }
    $actualHash = (Get-FileHash -LiteralPath $fullPath -Algorithm $algorithm).Hash
    if ($actualHash -ne $expectedHash) {
        throw "Hash mismatch for $fullPath. Expected $expectedHash, got $actualHash."
    }
}

function Copy-VerifiedZipAtomically {
    param(
        [Parameter(Mandatory = $true)] $Trusted,
        [Parameter(Mandatory = $true)][string] $SourcePath,
        [Parameter(Mandatory = $true)][string] $TargetPath,
        [Parameter(Mandatory = $true)][string] $SourceRoot,
        [Parameter(Mandatory = $true)][string] $TargetRoot
    )

    $source = Assert-PathIsWithin -Path $SourcePath -Root $SourceRoot
    $target = Assert-PathIsWithin -Path $TargetPath -Root $TargetRoot
    Assert-VerifiedZip -Trusted $Trusted -Path $source -LockedRoot $SourceRoot

    $targetItem = Get-Item -LiteralPath $target -Force -ErrorAction SilentlyContinue
    if ($null -ne $targetItem) {
        Assert-VerifiedZip -Trusted $Trusted -Path $target -LockedRoot $TargetRoot
        Write-Output "Cache already contains a verified archive: $($Trusted.FileName)"
        return
    }

    $temporaryId = [Guid]::NewGuid().ToString('N')
    $temporaryLeaf = ".seed-$temporaryId.tmp"
    $temporaryPath = Assert-PathIsWithin -Path (Join-Path $TargetRoot $temporaryLeaf) -Root $TargetRoot
    try {
        Assert-NoExistingReparsePoint -Path $source -StopAt $SourceRoot
        Assert-NoExistingReparsePoint -Path $target -StopAt $TargetRoot
        Assert-NoExistingReparsePoint -Path $temporaryPath -StopAt $TargetRoot

        if ($null -ne (Get-Item -LiteralPath $target -Force -ErrorAction SilentlyContinue)) {
            throw "Cache target appeared before copying; refusing to overwrite it: $target"
        }

        [System.IO.File]::Copy($source, $temporaryPath, $false)
        Assert-VerifiedZip -Trusted $Trusted -Path $temporaryPath -LockedRoot $TargetRoot

        Assert-NoExistingReparsePoint -Path $TargetRoot -StopAt $ExpectedAndroidPlayerRoot
        if ($null -ne (Get-Item -LiteralPath $target -Force -ErrorAction SilentlyContinue)) {
            throw "Cache target appeared during copying; refusing to overwrite it: $target"
        }

        # File.Move on the same directory is an atomic rename and, on the .NET
        # Framework used by Windows PowerShell 5.1, refuses an existing target.
        [System.IO.File]::Move($temporaryPath, $target)
        Assert-VerifiedZip -Trusted $Trusted -Path $target -LockedRoot $TargetRoot
        Write-Output "Seeded verified archive: $($Trusted.FileName)"
    } finally {
        $temporaryItem = Get-Item -LiteralPath $temporaryPath -Force -ErrorAction SilentlyContinue
        if ($null -ne $temporaryItem) {
            $cleanupParent = Get-AbsolutePath (Split-Path -Parent $temporaryPath)
            $cleanupLeaf = Split-Path -Leaf $temporaryPath
            if (-not $cleanupParent.Equals($TargetRoot, [System.StringComparison]::OrdinalIgnoreCase) -or
                $cleanupLeaf -ne $temporaryLeaf -or
                $cleanupLeaf -notmatch '^\.seed-[0-9a-f]{32}\.tmp$') {
                throw "Refusing cleanup because the target is not this copy's exact temporary file: $temporaryPath"
            }
            [void](Assert-PathIsWithin -Path $temporaryPath -Root $TargetRoot)
            Assert-NoExistingReparsePoint -Path $temporaryPath -StopAt $TargetRoot
            if ($temporaryItem.PSIsContainer -or
                ($temporaryItem.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
                throw "Refusing cleanup because the temporary path is not a regular file: $temporaryPath"
            }
            Remove-Item -LiteralPath $temporaryPath -Force
        }
    }
}

Assert-Administrator

$WorkspaceRoot = Assert-ExactPath -Path $ExpectedWorkspaceRoot -Expected $ExpectedWorkspaceRoot
$SourceRoot = Assert-ExactPath -Path $ExpectedSourceRoot -Expected $ExpectedSourceRoot
$ManifestPath = Assert-ExactPath -Path $ExpectedManifestPath -Expected $ExpectedManifestPath
$UnityPath = Assert-ExactPath -Path $ExpectedUnityPath -Expected $ExpectedUnityPath
$AndroidPlayerRoot = Assert-ExactPath -Path $ExpectedAndroidPlayerRoot -Expected $ExpectedAndroidPlayerRoot
$TargetRoot = Assert-ExactPath -Path $ExpectedTargetRoot -Expected $ExpectedTargetRoot

[void](Assert-PathIsWithin -Path $SourceRoot -Root $WorkspaceRoot)
[void](Assert-PathIsWithin -Path $ManifestPath -Root $WorkspaceRoot)
[void](Assert-PathIsWithin -Path $AndroidPlayerRoot -Root $UnityPath)
[void](Assert-PathIsWithin -Path $TargetRoot -Root $AndroidPlayerRoot)

if (-not (Test-Path -LiteralPath $ManifestPath -PathType Leaf)) {
    throw "Trusted Unity component manifest is missing: $ManifestPath"
}
Assert-NoExistingReparsePoint -Path $ManifestPath -StopAt $WorkspaceRoot
$manifest = Get-Content -LiteralPath $ManifestPath -Raw | ConvertFrom-Json
Assert-TrustedManifest -Manifest $manifest

$sourceRootItem = Get-Item -LiteralPath $SourceRoot -Force -ErrorAction SilentlyContinue
if ($null -eq $sourceRootItem) {
    Write-Output "Preflight source directory is absent; cache seeding skipped: $SourceRoot"
    return
}
if (-not $sourceRootItem.PSIsContainer) {
    throw "Preflight source root is not a directory: $SourceRoot"
}
Assert-NoExistingReparsePoint -Path $SourceRoot -StopAt $WorkspaceRoot

$androidPlayerItem = Get-Item -LiteralPath $AndroidPlayerRoot -Force -ErrorAction SilentlyContinue
if ($null -eq $androidPlayerItem) {
    Write-Output "Unity AndroidPlayer is absent; cache seeding skipped until Android Support exists: $AndroidPlayerRoot"
    return
}
if (-not $androidPlayerItem.PSIsContainer) {
    throw "Locked AndroidPlayer root is not a directory: $AndroidPlayerRoot"
}
Assert-NoExistingReparsePoint -Path $AndroidPlayerRoot -StopAt $UnityPath
Assert-NoExistingReparsePoint -Path $TargetRoot -StopAt $AndroidPlayerRoot

$targetRootItem = Get-Item -LiteralPath $TargetRoot -Force -ErrorAction SilentlyContinue
if ($null -eq $targetRootItem) {
    New-Item -ItemType Directory -Path $TargetRoot | Out-Null
} elseif (-not $targetRootItem.PSIsContainer) {
    throw "Locked cache root is not a directory: $TargetRoot"
}
Assert-NoExistingReparsePoint -Path $TargetRoot -StopAt $AndroidPlayerRoot

foreach ($id in $TrustedComponents.Keys) {
    $trusted = $TrustedComponents[$id]
    if ([string]$trusted.InstallKind -ne 'zip') {
        continue
    }

    if ([string]$trusted.HashAlgorithm -eq 'None') {
        if ($id -ne 'android-sdk-ndk-tools') {
            throw "Only the fixed Android SDK/NDK marker may omit a cryptographic hash: $id"
        }
        Write-Output "Skipped unhashed Unity marker archive: $($trusted.FileName)"
        continue
    }
    if ([string]::IsNullOrWhiteSpace([string]$trusted.Hash)) {
        throw "Trusted ZIP component '$id' has no cryptographic hash."
    }

    $sourcePath = Assert-PathIsWithin -Path (Join-Path $SourceRoot ([string]$trusted.FileName)) -Root $SourceRoot
    $targetPath = Assert-PathIsWithin -Path (Join-Path $TargetRoot ([string]$trusted.FileName)) -Root $TargetRoot

    $sourceItem = Get-Item -LiteralPath $sourcePath -Force -ErrorAction SilentlyContinue
    if ($null -ne $sourceItem) {
        if ($sourceItem.PSIsContainer) {
            throw "Preflight archive path is not a file: $sourcePath"
        }
        Assert-VerifiedZip -Trusted $trusted -Path $sourcePath -LockedRoot $SourceRoot
    }

    $targetItem = Get-Item -LiteralPath $targetPath -Force -ErrorAction SilentlyContinue
    if ($null -ne $targetItem) {
        Assert-VerifiedZip -Trusted $trusted -Path $targetPath -LockedRoot $TargetRoot
        Write-Output "Cache already contains a verified archive: $($trusted.FileName)"
        continue
    }

    if ($null -eq $sourceItem) {
        Write-Output "Preflight archive is absent; skipped: $($trusted.FileName)"
        continue
    }

    Copy-VerifiedZipAtomically `
        -Trusted $trusted `
        -SourcePath $sourcePath `
        -TargetPath $targetPath `
        -SourceRoot $SourceRoot `
        -TargetRoot $TargetRoot
}

Write-Output 'Unity Android module cache seeding completed.'
