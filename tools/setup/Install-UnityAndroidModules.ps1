#Requires -Version 5.1

<#
.SYNOPSIS
Installs and verifies the Android toolchain for Unity 6000.3.21f1 on Windows.

.DESCRIPTION
This installer is deliberately version- and path-locked. It reads the adjacent
Unity component manifest, cross-checks it against baked-in release metadata,
verifies every downloaded artifact, stages every ZIP in the same-volume fixed
C:\Program Files\Unity\.unity-stage\<GUID> root, and only then moves complete
package directories into their final AndroidPlayer locations.

The Android Support EXE is never downloaded by this script. It must already be
present at AndroidSupportInstallerPath. Missing ZIP packages are downloaded by
Download-WithResume.ps1 into AndroidPlayer\.codex-module-cache.

Existing valid packages are left untouched. An existing invalid final package
causes a hard failure; it is never replaced or deleted. Cleanup can target only
the current run's exact GUID staging directory. VerifyOnly performs no writes,
downloads, installer launches, or cleanup and does not require cached installers.

.PARAMETER AndroidSupportInstallerPath
Path to the already-downloaded Unity Android Support installer. When omitted,
the Unity local cache for 6000.3.21f1 is used.

.PARAMETER Proxy
HTTP proxy passed only to the child download process. Use an empty string for
no proxy. No machine or user proxy setting is changed.

.PARAMETER VerifyOnly
Checks the manifest, editor identity, installed Android Support module, and
JDK/NDK/SDK layout without changing the machine or requiring cached installers.
#>

[CmdletBinding()]
param(
    [string] $ManifestPath = '',

    [string] $AndroidSupportInstallerPath = '',

    [string] $Proxy = 'http://127.0.0.1:10808',

    [ValidateRange(1, 16)]
    [int] $Connections = 8,

    [switch] $VerifyOnly
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# Windows PowerShell 5.1 evaluates parameter default expressions before it
# exposes $PSScriptRoot. Resolve the adjacent manifest only after the param
# block so direct and wrapper-based invocations behave identically.
if ([string]::IsNullOrWhiteSpace($ManifestPath)) {
    $ManifestPath = Join-Path $PSScriptRoot 'unity-6000.3.21f1-windows-x64.json'
}

$ExpectedEditorVersion = '6000.3.21f1'
$ExpectedChangeset = 'c02631ffc030'
$ExpectedUnityPath = 'C:\Program Files\Unity\Hub\Editor\6000.3.21f1'
$ExpectedUnityProductVersion = '6000.3.21f1_c02631ffc030'
$ExpectedStagingOwnerRoot = 'C:\Program Files\Unity'
$ExpectedStagingParent = 'C:\Program Files\Unity\.unity-stage'
$WindowsPowerShellPath = 'C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe'
$MaxWindowsPathLength = 259
$DownloaderPath = Join-Path $PSScriptRoot 'Download-WithResume.ps1'
$ExecutableArchiveComponents = @('android-open-jdk-17.0.18+8')

if ($null -eq ('UnityAndroidInstaller.NativeDirectoryIdentity' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace UnityAndroidInstaller
{
    public static class NativeDirectoryIdentity
    {
        private const uint FileShareRead = 0x00000001;
        private const uint FileShareWrite = 0x00000002;
        private const uint FileShareDelete = 0x00000004;
        private const uint OpenExisting = 3;
        private const uint FileAttributeDirectory = 0x00000010;
        private const uint FileAttributeReparsePoint = 0x00000400;
        private const uint FileFlagOpenReparsePoint = 0x00200000;
        private const uint FileFlagBackupSemantics = 0x02000000;

        [StructLayout(LayoutKind.Sequential)]
        private struct ByHandleFileInformation
        {
            public uint FileAttributes;
            public System.Runtime.InteropServices.ComTypes.FILETIME CreationTime;
            public System.Runtime.InteropServices.ComTypes.FILETIME LastAccessTime;
            public System.Runtime.InteropServices.ComTypes.FILETIME LastWriteTime;
            public uint VolumeSerialNumber;
            public uint FileSizeHigh;
            public uint FileSizeLow;
            public uint NumberOfLinks;
            public uint FileIndexHigh;
            public uint FileIndexLow;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint GetShortPathNameW(
            string longPath,
            StringBuilder shortPath,
            uint bufferLength);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern SafeFileHandle CreateFileW(
            string fileName,
            uint desiredAccess,
            uint shareMode,
            IntPtr securityAttributes,
            uint creationDisposition,
            uint flagsAndAttributes,
            IntPtr templateFile);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetFileInformationByHandle(
            SafeFileHandle file,
            out ByHandleFileInformation information);

        public static string GetShortPath(string longPath)
        {
            if (String.IsNullOrWhiteSpace(longPath))
                throw new ArgumentException("A non-empty directory path is required.", "longPath");

            var buffer = new StringBuilder(32768);
            uint written = GetShortPathNameW(longPath, buffer, (uint)buffer.Capacity);
            if (written == 0)
                throw new Win32Exception(
                    Marshal.GetLastWin32Error(),
                    "GetShortPathNameW failed for '" + longPath + "'.");
            if (written >= buffer.Capacity)
                throw new InvalidOperationException("The short path exceeded the fixed native buffer.");
            return buffer.ToString();
        }

        public static string GetIdentity(string path)
        {
            using (SafeFileHandle handle = CreateFileW(
                path,
                0,
                FileShareRead | FileShareWrite | FileShareDelete,
                IntPtr.Zero,
                OpenExisting,
                FileFlagBackupSemantics | FileFlagOpenReparsePoint,
                IntPtr.Zero))
            {
                if (handle.IsInvalid)
                    throw new Win32Exception(
                        Marshal.GetLastWin32Error(),
                        "Could not open directory identity for '" + path + "'.");

                ByHandleFileInformation information;
                if (!GetFileInformationByHandle(handle, out information))
                    throw new Win32Exception(
                        Marshal.GetLastWin32Error(),
                        "Could not read directory identity for '" + path + "'.");
                if ((information.FileAttributes & FileAttributeDirectory) == 0)
                    throw new InvalidOperationException("Path is not a directory: " + path);
                if ((information.FileAttributes & FileAttributeReparsePoint) != 0)
                    throw new InvalidOperationException("Directory identity is a reparse point: " + path);

                return String.Format(
                    "{0:X8}:{1:X8}:{2:X8}",
                    information.VolumeSerialNumber,
                    information.FileIndexHigh,
                    information.FileIndexLow);
            }
        }
    }
}
'@
}

# These constants are the trust anchor. The editable JSON must agree exactly
# before any installer or archive is used.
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

$PackageOrder = @(
    'android-sdk-ndk-tools',
    'android-open-jdk-17.0.18+8',
    'android-ndk-r27c',
    'cmake-3.22.1',
    'android-sdk-build-tools-36.0.0',
    'android-sdk-platform-tools-36.0.0',
    'android-sdk-platforms-34',
    'android-sdk-platforms-35',
    'android-sdk-platforms-36',
    'android-sdk-command-line-tools-16.0'
)

$ExpandedSizeLimits = @{
    'android-sdk-ndk-tools' = [long]1024
    'android-open-jdk-17.0.18+8' = [long](1GB)
    'android-ndk-r27c' = [long](8GB)
    'cmake-3.22.1' = [long](512MB)
    'android-sdk-build-tools-36.0.0' = [long](1GB)
    'android-sdk-platform-tools-36.0.0' = [long](512MB)
    'android-sdk-platforms-34' = [long](1GB)
    'android-sdk-platforms-35' = [long](1GB)
    'android-sdk-platforms-36' = [long](1GB)
    'android-sdk-command-line-tools-16.0' = [long](2GB)
}

function Get-NormalizedHash {
    param([AllowEmptyString()][string] $Value)

    return ($Value -replace '[^0-9A-Fa-f]', '').ToUpperInvariant()
}

function Get-AbsolutePath {
    param([Parameter(Mandatory = $true)][string] $Path)

    if (-not [System.IO.Path]::IsPathRooted($Path)) {
        $Path = Join-Path (Get-Location).Path $Path
    }

    return [System.IO.Path]::GetFullPath($Path).TrimEnd('\')
}

function Assert-PreservedAbsoluteIoPath {
    param([Parameter(Mandatory = $true)][string] $Path)

    if ([string]::IsNullOrWhiteSpace($Path)) {
        throw 'A non-empty I/O path is required.'
    }

    # Do not call Path.GetFullPath here. Windows PowerShell/.NET Framework can
    # expand an existing 8.3 alias back to its long spelling, defeating the
    # MAX_PATH-safe access path that this helper deliberately preserves.
    $candidate = $Path.Replace('/', '\')
    if ($candidate -notmatch '^[A-Za-z]:\\') {
        throw "Only an absolute DOS drive path is allowed for preserved I/O: $Path"
    }
    $candidate = $candidate.TrimEnd('\')
    $segments = $candidate.Substring(3).Split('\')
    foreach ($segment in $segments) {
        if ([string]::IsNullOrWhiteSpace($segment) -or
            $segment -eq '.' -or
            $segment -eq '..' -or
            $segment -match '[<>:"|?*]') {
            throw "Unsafe preserved I/O path segment '$segment' in: $Path"
        }
    }

    return $candidate
}

function Join-PreservedAbsoluteIoPath {
    param(
        [Parameter(Mandatory = $true)][string] $Root,
        [Parameter(Mandatory = $true)][string] $RelativePath
    )

    $preservedRoot = Assert-PreservedAbsoluteIoPath -Path $Root
    if ([System.IO.Path]::IsPathRooted($RelativePath)) {
        throw "A preserved I/O suffix must be relative: $RelativePath"
    }

    $relative = $RelativePath.Replace('/', '\').Trim('\')
    if ([string]::IsNullOrWhiteSpace($relative)) {
        throw 'A non-empty preserved I/O suffix is required.'
    }
    foreach ($segment in $relative.Split('\')) {
        if ([string]::IsNullOrWhiteSpace($segment) -or
            $segment -eq '.' -or
            $segment -eq '..' -or
            $segment -match '[<>:"|?*]') {
            throw "Unsafe preserved I/O suffix segment '$segment' in: $RelativePath"
        }
    }

    $combined = [System.IO.Path]::Combine($preservedRoot, $relative)
    $lockedPrefix = $preservedRoot + '\'
    if (-not $combined.StartsWith($lockedPrefix, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Preserved I/O path escaped its verified root: $combined"
    }
    return $combined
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

function Assert-SameVolume {
    param(
        [Parameter(Mandatory = $true)][string] $FirstPath,
        [Parameter(Mandatory = $true)][string] $SecondPath
    )

    $firstRoot = [System.IO.Path]::GetPathRoot((Get-AbsolutePath $FirstPath))
    $secondRoot = [System.IO.Path]::GetPathRoot((Get-AbsolutePath $SecondPath))
    if ([string]::IsNullOrWhiteSpace($firstRoot) -or [string]::IsNullOrWhiteSpace($secondRoot) -or
        -not $firstRoot.Equals($secondRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Paths must be on the same volume: '$FirstPath' and '$SecondPath'."
    }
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
        if (Test-Path -LiteralPath $current) {
            $item = Get-Item -LiteralPath $current -Force
            if (($item.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
                throw "Reparse points are not allowed in an install target: $current"
            }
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

function Assert-SameDirectoryIdentity {
    param(
        [Parameter(Mandatory = $true)][string] $FirstPath,
        [Parameter(Mandatory = $true)][string] $SecondPath
    )

    foreach ($path in @($FirstPath, $SecondPath)) {
        if (-not (Test-Path -LiteralPath $path -PathType Container)) {
            throw "Directory identity path is missing: $path"
        }
    }

    $firstIdentity = [UnityAndroidInstaller.NativeDirectoryIdentity]::GetIdentity($FirstPath)
    $secondIdentity = [UnityAndroidInstaller.NativeDirectoryIdentity]::GetIdentity($SecondPath)
    if (-not $firstIdentity.Equals($secondIdentity, [System.StringComparison]::Ordinal)) {
        throw "Directory aliases do not identify the same directory: '$FirstPath' and '$SecondPath'."
    }
}

function Get-VerifiedShortDirectoryPath {
    param(
        [Parameter(Mandatory = $true)][string] $LongPath,
        [Parameter(Mandatory = $true)][string] $LockedRoot
    )

    $long = Assert-PathIsWithin -Path $LongPath -Root $LockedRoot
    if (-not (Test-Path -LiteralPath $long -PathType Container)) {
        throw "A short alias can only be resolved for an existing directory: $long"
    }
    Assert-NoExistingReparsePoint -Path $long -StopAt $LockedRoot

    $short = Assert-PreservedAbsoluteIoPath -Path (
        [UnityAndroidInstaller.NativeDirectoryIdentity]::GetShortPath($long)
    )
    $longVolume = [System.IO.Path]::GetPathRoot($long)
    $shortVolume = [System.IO.Path]::GetPathRoot($short)
    if ([string]::IsNullOrWhiteSpace($shortVolume) -or
        -not $shortVolume.Equals($longVolume, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Short directory alias is not on the locked directory's volume: $short"
    }

    Assert-SameDirectoryIdentity -FirstPath $long -SecondPath $short
    Assert-NoExistingReparsePoint -Path $long -StopAt $LockedRoot
    return $short
}

function Assert-Administrator {
    $identity = [System.Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = New-Object System.Security.Principal.WindowsPrincipal($identity)
    $administrator = [System.Security.Principal.WindowsBuiltInRole]::Administrator
    if (-not $principal.IsInRole($administrator)) {
        throw 'Installation requires an elevated PowerShell window (Run as administrator).'
    }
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
    if ([string]$Manifest.platform -ne 'WINDOWS' -or [string]$Manifest.architecture -ne 'X86_64') {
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
        if (-not ([string]$component.hash).Equals([string]$trusted.Hash, [System.StringComparison]::OrdinalIgnoreCase)) {
            throw "Manifest trust check failed for $id.hash."
        }
    }
}

function Assert-VerifiedArtifact {
    param(
        [Parameter(Mandatory = $true)] $Component,
        [Parameter(Mandatory = $true)][string] $Path,
        [switch] $RequireUnitySignature
    )

    $fullPath = Get-AbsolutePath $Path
    if (-not (Test-Path -LiteralPath $fullPath -PathType Leaf)) {
        throw "Required artifact is missing: $fullPath"
    }

    $item = Get-Item -LiteralPath $fullPath -Force
    if (($item.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
        throw "Artifact must not be a reparse point: $fullPath"
    }
    if ([long]$item.Length -ne [long]$Component.size) {
        throw "Size mismatch for $fullPath. Expected $($Component.size), got $($item.Length)."
    }

    $algorithm = [string]$Component.hashAlgorithm
    if ($algorithm -ne 'None') {
        $expectedHash = Get-NormalizedHash ([string]$Component.hash)
        if ([string]::IsNullOrWhiteSpace($expectedHash)) {
            throw "Manifest hash is empty for $($Component.id)."
        }
        $actualHash = (Get-FileHash -LiteralPath $fullPath -Algorithm $algorithm).Hash
        if ($actualHash -ne $expectedHash) {
            throw "Hash mismatch for $fullPath. Expected $expectedHash, got $actualHash."
        }
    } else {
        Write-Warning "Only the declared byte count can be checked for $($Component.id); no approved hash is present."
    }

    if ($RequireUnitySignature) {
        $signature = Get-AuthenticodeSignature -LiteralPath $fullPath
        if ($signature.Status -ne [System.Management.Automation.SignatureStatus]::Valid) {
            throw "Authenticode signature is not valid for ${fullPath}: $($signature.StatusMessage)"
        }
        if ($null -eq $signature.SignerCertificate -or
            $signature.SignerCertificate.Subject -notmatch '(?i)Unity Technologies') {
            throw "Artifact is not signed by Unity Technologies: $fullPath"
        }
    }

    if ($algorithm -eq 'None') {
        Write-Output "Size-checked artifact without a trusted hash: $($Component.id)"
    } else {
        Write-Output "Verified artifact: $($Component.id)"
    }
}

function Assert-UnityEditorIdentity {
    param([Parameter(Mandatory = $true)][string] $UnityPath)

    $unityExe = Join-Path $UnityPath 'Editor\Unity.exe'
    if (-not (Test-Path -LiteralPath $unityExe -PathType Leaf)) {
        throw "Unity editor is missing at the locked path: $unityExe"
    }
    $productVersion = (Get-Item -LiteralPath $unityExe).VersionInfo.ProductVersion
    if ([string]$productVersion -ne $ExpectedUnityProductVersion) {
        throw "Unexpected Unity editor identity. Expected $ExpectedUnityProductVersion, got $productVersion."
    }
}

function Test-AndroidSupportBase {
    param([Parameter(Mandatory = $true)][string] $AndroidPlayerRoot)

    $required = @(
        'UnityEditor.Android.Extensions.dll',
        'Tools',
        'Variations'
    )
    foreach ($relativePath in $required) {
        if (-not (Test-Path -LiteralPath (Join-Path $AndroidPlayerRoot $relativePath))) {
            return $false
        }
    }
    return $true
}

function Get-ZipMetadata {
    param(
        [Parameter(Mandatory = $true)][string] $ArchivePath,
        [Parameter(Mandatory = $true)][string] $ComponentId
    )

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [System.IO.Compression.ZipFile]::OpenRead($ArchivePath)
    try {
        $records = New-Object System.Collections.Generic.List[object]
        $seen = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
        [long]$expandedBytes = 0

        foreach ($entry in $archive.Entries) {
            $name = ([string]$entry.FullName).Replace('\', '/')
            if ([string]::IsNullOrWhiteSpace($name) -or $name.StartsWith('/') -or
                $name -match '^[A-Za-z]:' -or $name.Contains(':') -or $name.Contains('//')) {
                throw "Unsafe ZIP entry name in ${ArchivePath}: '$name'"
            }

            $isDirectory = $name.EndsWith('/')
            $trimmed = $name.TrimEnd('/')
            $segments = @($trimmed.Split('/'))
            if ($segments.Count -eq 0) {
                throw "Empty ZIP path in $ArchivePath."
            }
            foreach ($segment in $segments) {
                if ([string]::IsNullOrWhiteSpace($segment) -or $segment -eq '.' -or $segment -eq '..' -or
                    $segment.EndsWith('.') -or $segment.EndsWith(' ') -or $segment -match '[<>:"|?*\x00-\x1F]') {
                    throw "Unsafe ZIP path segment '$segment' in $ArchivePath."
                }
                $deviceName = [System.IO.Path]::GetFileNameWithoutExtension($segment)
                if ($deviceName -match '^(?i:CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])$') {
                    throw "Reserved Windows device name in ZIP package: $segment"
                }
            }

            if (-not $seen.Add($trimmed)) {
                throw "Duplicate case-insensitive ZIP path in ${ArchivePath}: $trimmed"
            }

            $externalBytes = [System.BitConverter]::GetBytes([int]$entry.ExternalAttributes)
            $externalUnsigned = [System.BitConverter]::ToUInt32($externalBytes, 0)
            $unixType = ($externalUnsigned -shr 16) -band 0xF000
            $dosAttributes = $externalUnsigned -band 0xFFFF
            if ($unixType -eq 0xA000 -or
                ($dosAttributes -band [uint32][System.IO.FileAttributes]::ReparsePoint) -ne 0) {
                throw "Links and reparse points are not allowed in ZIP packages: $name"
            }

            $expandedBytes += [long]$entry.Length
            if ($expandedBytes -gt [long]$ExpandedSizeLimits[$ComponentId]) {
                throw "Expanded size limit exceeded for $ComponentId."
            }

            $records.Add([pscustomobject]@{
                Name = $trimmed
                IsDirectory = $isDirectory
                Length = [long]$entry.Length
                Top = $segments[0]
            })
        }

        if ($records.Count -eq 0) {
            throw "ZIP archive is empty: $ArchivePath"
        }
        # Windows PowerShell 5.1 throws "Argument types do not match" when a
        # generic List[object] is wrapped directly in @(...). Convert it
        # explicitly so single-entry marker archives work as well as packages.
        return $records.ToArray()
    } finally {
        $archive.Dispose()
    }
}

function Assert-ArchiveHasFile {
    param(
        [Parameter(Mandatory = $true)][object[]] $Records,
        [Parameter(Mandatory = $true)][string] $Path
    )

    $match = @($Records | Where-Object {
        -not $_.IsDirectory -and $_.Name.Equals($Path, [System.StringComparison]::OrdinalIgnoreCase)
    })
    if ($match.Count -ne 1) {
        throw "Archive must contain exactly one file '$Path'."
    }
}

function Assert-SingleArchiveRoot {
    param(
        [Parameter(Mandatory = $true)][object[]] $Records,
        [Parameter(Mandatory = $true)][string] $Root
    )

    $topNames = @($Records | ForEach-Object { $_.Top } | Sort-Object -Unique)
    if ($topNames.Count -ne 1 -or
        -not $topNames[0].Equals($Root, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Unexpected archive root. Expected only '$Root'; found '$($topNames -join ', ')'."
    }
}

function Get-ArchiveInstallPlan {
    param(
        [Parameter(Mandatory = $true)][string] $ComponentId,
        [Parameter(Mandatory = $true)][object[]] $Records
    )

    switch ($ComponentId) {
        'android-sdk-ndk-tools' {
            if ($Records.Count -ne 1 -or -not $Records[0].IsDirectory -or
                $Records[0].Length -ne 0 -or $Records[0].Name.Contains('/')) {
                throw 'The Unity SDK/NDK parent marker must be one empty top-level directory entry.'
            }
            return [pscustomobject]@{ IsMarker = $true; Prefix = ''; Target = '' }
        }
        'android-open-jdk-17.0.18+8' {
            $topNames = @($Records | ForEach-Object { $_.Top } | Sort-Object -Unique)
            $allowedTopNames = @('bin', 'conf', 'include', 'jmods', 'legal', 'lib', 'NOTICE', 'release')
            $unexpected = @($topNames | Where-Object { $_ -notin $allowedTopNames })
            if ($unexpected.Count -ne 0) {
                throw "Unexpected OpenJDK archive root(s): $($unexpected -join ', ')"
            }
            Assert-ArchiveHasFile -Records $Records -Path 'bin/java.exe'
            Assert-ArchiveHasFile -Records $Records -Path 'bin/javac.exe'
            Assert-ArchiveHasFile -Records $Records -Path 'bin/jar.exe'
            Assert-ArchiveHasFile -Records $Records -Path 'release'
            return [pscustomobject]@{ IsMarker = $false; Prefix = ''; Target = 'OpenJDK' }
        }
        'android-ndk-r27c' {
            Assert-SingleArchiveRoot -Records $Records -Root 'android-ndk-r27c'
            Assert-ArchiveHasFile -Records $Records -Path 'android-ndk-r27c/source.properties'
            Assert-ArchiveHasFile -Records $Records -Path 'android-ndk-r27c/ndk-build.cmd'
            Assert-ArchiveHasFile -Records $Records -Path 'android-ndk-r27c/toolchains/llvm/prebuilt/windows-x86_64/bin/clang.exe'
            return [pscustomobject]@{ IsMarker = $false; Prefix = 'android-ndk-r27c'; Target = 'NDK' }
        }
        'cmake-3.22.1' {
            $topNames = @($Records | ForEach-Object { $_.Top } | Sort-Object -Unique)
            $allowedTopNames = @('bin', 'doc', 'share', 'source.properties')
            $unexpected = @($topNames | Where-Object { $_ -notin $allowedTopNames })
            $missing = @($allowedTopNames | Where-Object { $_ -notin $topNames })
            if ($unexpected.Count -ne 0 -or $missing.Count -ne 0) {
                throw "Unexpected CMake archive roots. Missing: '$($missing -join ', ')'; unexpected: '$($unexpected -join ', ')'."
            }
            foreach ($directoryName in @('bin', 'doc', 'share')) {
                $directoryRecords = @($Records | Where-Object {
                    $_.Name.Equals($directoryName, [System.StringComparison]::OrdinalIgnoreCase)
                })
                if ($directoryRecords.Count -ne 1 -or -not $directoryRecords[0].IsDirectory) {
                    throw "CMake archive root '$directoryName' must be one explicit directory entry."
                }
            }
            Assert-ArchiveHasFile -Records $Records -Path 'bin/cmake.exe'
            Assert-ArchiveHasFile -Records $Records -Path 'source.properties'
            return [pscustomobject]@{ IsMarker = $false; Prefix = ''; Target = 'SDK\cmake\3.22.1' }
        }
        'android-sdk-build-tools-36.0.0' {
            Assert-SingleArchiveRoot -Records $Records -Root 'android-16'
            Assert-ArchiveHasFile -Records $Records -Path 'android-16/aapt2.exe'
            Assert-ArchiveHasFile -Records $Records -Path 'android-16/d8.bat'
            Assert-ArchiveHasFile -Records $Records -Path 'android-16/apksigner.bat'
            Assert-ArchiveHasFile -Records $Records -Path 'android-16/zipalign.exe'
            Assert-ArchiveHasFile -Records $Records -Path 'android-16/source.properties'
            return [pscustomobject]@{ IsMarker = $false; Prefix = 'android-16'; Target = 'SDK\build-tools\36.0.0' }
        }
        'android-sdk-platform-tools-36.0.0' {
            Assert-SingleArchiveRoot -Records $Records -Root 'platform-tools'
            Assert-ArchiveHasFile -Records $Records -Path 'platform-tools/adb.exe'
            Assert-ArchiveHasFile -Records $Records -Path 'platform-tools/source.properties'
            return [pscustomobject]@{ IsMarker = $false; Prefix = 'platform-tools'; Target = 'SDK\platform-tools' }
        }
        'android-sdk-platforms-34' {
            Assert-SingleArchiveRoot -Records $Records -Root 'android-34'
            Assert-ArchiveHasFile -Records $Records -Path 'android-34/android.jar'
            Assert-ArchiveHasFile -Records $Records -Path 'android-34/source.properties'
            return [pscustomobject]@{ IsMarker = $false; Prefix = 'android-34'; Target = 'SDK\platforms\android-34' }
        }
        'android-sdk-platforms-35' {
            Assert-SingleArchiveRoot -Records $Records -Root 'android-35'
            Assert-ArchiveHasFile -Records $Records -Path 'android-35/android.jar'
            Assert-ArchiveHasFile -Records $Records -Path 'android-35/source.properties'
            return [pscustomobject]@{ IsMarker = $false; Prefix = 'android-35'; Target = 'SDK\platforms\android-35' }
        }
        'android-sdk-platforms-36' {
            Assert-SingleArchiveRoot -Records $Records -Root 'android-36'
            Assert-ArchiveHasFile -Records $Records -Path 'android-36/android.jar'
            Assert-ArchiveHasFile -Records $Records -Path 'android-36/source.properties'
            return [pscustomobject]@{ IsMarker = $false; Prefix = 'android-36'; Target = 'SDK\platforms\android-36' }
        }
        'android-sdk-command-line-tools-16.0' {
            Assert-SingleArchiveRoot -Records $Records -Root 'cmdline-tools'
            Assert-ArchiveHasFile -Records $Records -Path 'cmdline-tools/bin/sdkmanager.bat'
            Assert-ArchiveHasFile -Records $Records -Path 'cmdline-tools/source.properties'
            return [pscustomobject]@{ IsMarker = $false; Prefix = 'cmdline-tools'; Target = 'SDK\cmdline-tools\16.0' }
        }
        default {
            throw "No archive layout policy exists for component '$ComponentId'."
        }
    }
}

function Assert-ArchivePathLengths {
    param(
        [Parameter(Mandatory = $true)][object[]] $Records,
        [Parameter(Mandatory = $true)][string] $ExtractionRoot,
        [AllowEmptyString()][string] $PayloadPrefix,
        [Parameter(Mandatory = $true)][string] $FinalTarget,
        [AllowEmptyString()][string] $FinalIoTarget = '',
        [Parameter(Mandatory = $true)][string] $LockedStagingRoot,
        [Parameter(Mandatory = $true)][string] $LockedFinalRoot
    )

    $extraction = Assert-PathIsWithin -Path $ExtractionRoot -Root $LockedStagingRoot
    $final = Assert-PathIsWithin -Path $FinalTarget -Root $LockedFinalRoot
    $finalIo = if ([string]::IsNullOrWhiteSpace($FinalIoTarget)) {
        $final
    } else {
        Assert-PreservedAbsoluteIoPath -Path $FinalIoTarget
    }
    Assert-SameVolume -FirstPath $extraction -SecondPath $final
    Assert-SameVolume -FirstPath $final -SecondPath $finalIo

    $prefix = ([string]$PayloadPrefix).Replace('\', '/').Trim('/')
    foreach ($record in $Records) {
        $archiveRelative = ([string]$record.Name).Replace('/', '\')
        $stagedPath = Assert-PathIsWithin -Path (Join-Path $extraction $archiveRelative) -Root $extraction
        if ($stagedPath.Length -gt $MaxWindowsPathLength) {
            throw "ZIP entry would exceed $MaxWindowsPathLength characters while staging: $stagedPath"
        }

        $normalizedName = ([string]$record.Name).Replace('\', '/')
        if ([string]::IsNullOrWhiteSpace($prefix)) {
            $finalRelative = $normalizedName
        } elseif ($normalizedName.Equals($prefix, [System.StringComparison]::OrdinalIgnoreCase)) {
            $finalRelative = ''
        } elseif ($normalizedName.StartsWith(
            $prefix + '/',
            [System.StringComparison]::OrdinalIgnoreCase
        )) {
            $finalRelative = $normalizedName.Substring($prefix.Length + 1)
        } else {
            throw "ZIP entry is outside its validated payload root '$prefix': $normalizedName"
        }

        $finalPath = if ([string]::IsNullOrWhiteSpace($finalRelative)) {
            Assert-PathIsWithin -Path $final -Root $LockedFinalRoot
        } else {
            Assert-PathIsWithin -Path (
                Join-Path $final ($finalRelative.Replace('/', '\'))
            ) -Root $final -AllowRoot
        }
        $finalIoPath = if ([string]::IsNullOrWhiteSpace($finalRelative)) {
            $finalIo
        } else {
            Join-PreservedAbsoluteIoPath `
                -Root $finalIo `
                -RelativePath ($finalRelative.Replace('/', '\'))
        }
        if ($finalIoPath.Length -gt $MaxWindowsPathLength) {
            throw "ZIP entry would exceed $MaxWindowsPathLength characters through its verified final I/O path: $finalIoPath (locked path: $finalPath)"
        }
    }
}

function Expand-SafeZip {
    param(
        [Parameter(Mandatory = $true)][string] $ArchivePath,
        [Parameter(Mandatory = $true)][string] $DestinationRoot,
        [Parameter(Mandatory = $true)][string] $LockedRoot
    )

    $destination = Assert-PathIsWithin -Path $DestinationRoot -Root $LockedRoot
    Assert-NoExistingReparsePoint -Path (Split-Path -Parent $destination) -StopAt $LockedRoot
    if (Test-Path -LiteralPath $destination) {
        throw "Unique extraction destination already exists: $destination"
    }
    New-Item -ItemType Directory -Path $destination | Out-Null

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [System.IO.Compression.ZipFile]::OpenRead($ArchivePath)
    try {
        foreach ($entry in $archive.Entries) {
            $entryName = ([string]$entry.FullName).Replace('/', '\').TrimEnd('\')
            $target = Assert-PathIsWithin -Path (Join-Path $destination $entryName) -Root $destination
            $isDirectory = ([string]$entry.FullName).EndsWith('/') -or ([string]$entry.FullName).EndsWith('\')

            if ($isDirectory) {
                if (-not (Test-Path -LiteralPath $target)) {
                    New-Item -ItemType Directory -Path $target | Out-Null
                }
                continue
            }

            $parent = Split-Path -Parent $target
            if (-not (Test-Path -LiteralPath $parent)) {
                New-Item -ItemType Directory -Path $parent -Force | Out-Null
            }

            $inputStream = $entry.Open()
            try {
                $outputStream = [System.IO.File]::Open(
                    $target,
                    [System.IO.FileMode]::CreateNew,
                    [System.IO.FileAccess]::Write,
                    [System.IO.FileShare]::None
                )
                try {
                    $inputStream.CopyTo($outputStream)
                } finally {
                    $outputStream.Dispose()
                }
            } finally {
                $inputStream.Dispose()
            }

            if ((Get-Item -LiteralPath $target).Length -ne [long]$entry.Length) {
                throw "Extracted length mismatch: $target"
            }
        }
    } finally {
        $archive.Dispose()
    }
}

function Read-SourceProperties {
    param([Parameter(Mandatory = $true)][string] $Path)

    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw "Required properties file is missing: $Path"
    }
    $properties = @{}
    foreach ($line in Get-Content -LiteralPath $Path) {
        $trimmed = $line.Trim()
        if ($trimmed.Length -eq 0 -or $trimmed.StartsWith('#') -or -not $trimmed.Contains('=')) {
            continue
        }
        $separatorIndex = $trimmed.IndexOf('=')
        $propertyName = $trimmed.Substring(0, $separatorIndex).Trim()
        $propertyValue = $trimmed.Substring($separatorIndex + 1).Trim()
        $properties[$propertyName] = $propertyValue
    }
    return $properties
}

function Assert-PropertyValue {
    param(
        [Parameter(Mandatory = $true)][string] $PropertiesPath,
        [Parameter(Mandatory = $true)][string] $Name,
        [Parameter(Mandatory = $true)][string] $ExpectedValue
    )

    $properties = Read-SourceProperties -Path $PropertiesPath
    if (-not $properties.ContainsKey($Name) -or [string]$properties[$Name] -ne $ExpectedValue) {
        $actual = if ($properties.ContainsKey($Name)) { [string]$properties[$Name] } else { '<missing>' }
        throw "Unexpected $Name in $PropertiesPath. Expected '$ExpectedValue', got '$actual'."
    }
}

function Assert-InstalledPackage {
    param(
        [Parameter(Mandatory = $true)][string] $ComponentId,
        [Parameter(Mandatory = $true)][string] $Root
    )

    if (-not (Test-Path -LiteralPath $Root -PathType Container)) {
        throw "Installed package directory is missing for ${ComponentId}: $Root"
    }

    switch ($ComponentId) {
        'android-open-jdk-17.0.18+8' {
            foreach ($relative in @('bin\java.exe', 'bin\javac.exe', 'bin\jar.exe', 'release')) {
                if (-not (Test-Path -LiteralPath (Join-Path $Root $relative) -PathType Leaf)) {
                    throw "OpenJDK file is missing: $relative"
                }
            }
            $releaseText = Get-Content -LiteralPath (Join-Path $Root 'release') -Raw
            if ($releaseText -notmatch '(?m)^JAVA_VERSION="17\.0\.18"\s*$') {
                throw 'OpenJDK release file does not declare JAVA_VERSION="17.0.18".'
            }
        }
        'android-ndk-r27c' {
            foreach ($relative in @(
                'ndk-build.cmd',
                'source.properties',
                'toolchains\llvm\prebuilt\windows-x86_64\bin\clang.exe'
            )) {
                if (-not (Test-Path -LiteralPath (Join-Path $Root $relative) -PathType Leaf)) {
                    throw "NDK file is missing: $relative"
                }
            }
            Assert-PropertyValue -PropertiesPath (Join-Path $Root 'source.properties') -Name 'Pkg.Revision' -ExpectedValue '27.2.12479018'
        }
        'cmake-3.22.1' {
            foreach ($relative in @('bin\cmake.exe', 'source.properties')) {
                if (-not (Test-Path -LiteralPath (Join-Path $Root $relative) -PathType Leaf)) {
                    throw "CMake file is missing: $relative"
                }
            }
            Assert-PropertyValue -PropertiesPath (Join-Path $Root 'source.properties') -Name 'Pkg.Revision' -ExpectedValue '3.22.1'
        }
        'android-sdk-build-tools-36.0.0' {
            foreach ($relative in @(
                'aapt2.exe',
                'd8.bat',
                'apksigner.bat',
                'zipalign.exe',
                'source.properties'
            )) {
                if (-not (Test-Path -LiteralPath (Join-Path $Root $relative) -PathType Leaf)) {
                    throw "Build Tools file is missing: $relative"
                }
            }
            Assert-PropertyValue -PropertiesPath (Join-Path $Root 'source.properties') -Name 'Pkg.Revision' -ExpectedValue '36.0.0'
        }
        'android-sdk-platform-tools-36.0.0' {
            foreach ($relative in @('adb.exe', 'fastboot.exe', 'source.properties')) {
                if (-not (Test-Path -LiteralPath (Join-Path $Root $relative) -PathType Leaf)) {
                    throw "Platform Tools file is missing: $relative"
                }
            }
            Assert-PropertyValue -PropertiesPath (Join-Path $Root 'source.properties') -Name 'Pkg.Revision' -ExpectedValue '36.0.0'
        }
        'android-sdk-platforms-34' {
            foreach ($relative in @('android.jar', 'source.properties')) {
                if (-not (Test-Path -LiteralPath (Join-Path $Root $relative) -PathType Leaf)) {
                    throw "Android API 34 file is missing: $relative"
                }
            }
            Assert-PropertyValue -PropertiesPath (Join-Path $Root 'source.properties') -Name 'AndroidVersion.ApiLevel' -ExpectedValue '34'
            Assert-PropertyValue -PropertiesPath (Join-Path $Root 'source.properties') -Name 'AndroidVersion.ExtensionLevel' -ExpectedValue '7'
            Assert-PropertyValue -PropertiesPath (Join-Path $Root 'source.properties') -Name 'Platform.Version' -ExpectedValue '14'
            Assert-PropertyValue -PropertiesPath (Join-Path $Root 'source.properties') -Name 'Pkg.Revision' -ExpectedValue '2'
        }
        'android-sdk-platforms-35' {
            foreach ($relative in @('android.jar', 'source.properties')) {
                if (-not (Test-Path -LiteralPath (Join-Path $Root $relative) -PathType Leaf)) {
                    throw "Android API 35 file is missing: $relative"
                }
            }
            Assert-PropertyValue -PropertiesPath (Join-Path $Root 'source.properties') -Name 'AndroidVersion.ApiLevel' -ExpectedValue '35'
            Assert-PropertyValue -PropertiesPath (Join-Path $Root 'source.properties') -Name 'Platform.Version' -ExpectedValue '15'
            Assert-PropertyValue -PropertiesPath (Join-Path $Root 'source.properties') -Name 'Pkg.Revision' -ExpectedValue '1'
        }
        'android-sdk-platforms-36' {
            foreach ($relative in @('android.jar', 'source.properties')) {
                if (-not (Test-Path -LiteralPath (Join-Path $Root $relative) -PathType Leaf)) {
                    throw "Android API 36 file is missing: $relative"
                }
            }
            Assert-PropertyValue -PropertiesPath (Join-Path $Root 'source.properties') -Name 'AndroidVersion.ApiLevel' -ExpectedValue '36'
            Assert-PropertyValue -PropertiesPath (Join-Path $Root 'source.properties') -Name 'Platform.Version' -ExpectedValue '16'
            Assert-PropertyValue -PropertiesPath (Join-Path $Root 'source.properties') -Name 'Pkg.Revision' -ExpectedValue '2'
        }
        'android-sdk-command-line-tools-16.0' {
            foreach ($relative in @('bin\sdkmanager.bat', 'source.properties')) {
                if (-not (Test-Path -LiteralPath (Join-Path $Root $relative) -PathType Leaf)) {
                    throw "Command-line Tools file is missing: $relative"
                }
            }
            Assert-PropertyValue -PropertiesPath (Join-Path $Root 'source.properties') -Name 'Pkg.Revision' -ExpectedValue '16.0'
        }
        default {
            throw "No installed-layout policy exists for component '$ComponentId'."
        }
    }
}

function Invoke-VerifiedDownload {
    param(
        [Parameter(Mandatory = $true)] $Component,
        [Parameter(Mandatory = $true)][string] $Destination,
        [Parameter(Mandatory = $true)][string] $CacheRoot
    )

    $destinationPath = Assert-PathIsWithin -Path $Destination -Root $CacheRoot
    if (Test-Path -LiteralPath $destinationPath) {
        try {
            Assert-VerifiedArtifact -Component $Component -Path $destinationPath |
                ForEach-Object { Write-Host $_ }
            return $destinationPath
        } catch {
            $quarantineName = '{0}.invalid.{1}.{2}' -f (
                [System.IO.Path]::GetFileName($destinationPath),
                [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssZ'),
                [Guid]::NewGuid().ToString('N')
            )
            $quarantinePath = Assert-PathIsWithin -Path (Join-Path $CacheRoot $quarantineName) -Root $CacheRoot
            Move-Item -LiteralPath $destinationPath -Destination $quarantinePath
            Write-Warning "Invalid cached artifact was preserved as: $quarantinePath"
        }
    }

    if ([System.IntPtr]::Size -ne 8) {
        throw 'Downloads require a 64-bit Windows PowerShell host so System32 is not redirected.'
    }
    $powerShellExe = $WindowsPowerShellPath
    if (-not (Test-Path -LiteralPath $powerShellExe -PathType Leaf)) {
        throw "Windows PowerShell executable is unavailable: $powerShellExe"
    }
    $powerShellItem = Get-Item -LiteralPath $powerShellExe -Force
    if (($powerShellItem.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
        throw "Windows PowerShell executable must not be a reparse point: $powerShellExe"
    }

    $editionOutput = @(& $powerShellExe `
        -NoProfile `
        -NonInteractive `
        -Command '[Console]::Out.Write($PSVersionTable.PSEdition)')
    $editionExitCode = $LASTEXITCODE
    $edition = ($editionOutput -join '').Trim()
    if ($editionExitCode -ne 0 -or $edition -ne 'Desktop') {
        throw "Required child host is Windows PowerShell Desktop; detected '$edition' (exit $editionExitCode)."
    }

    $proxyArgument = if ([string]::IsNullOrWhiteSpace($Proxy)) { ' ' } else { $Proxy }
    $arguments = @(
        '-NoProfile',
        '-NonInteractive',
        '-ExecutionPolicy', 'Bypass',
        '-File', $DownloaderPath,
        '-Uri', [string]$Component.url,
        '-Destination', $destinationPath,
        '-ExpectedSize', [string]$Component.size,
        '-Connections', [string]$Connections,
        '-Proxy', $proxyArgument,
        '-HashAlgorithm', [string]$Component.hashAlgorithm
    )
    if ([string]$Component.hashAlgorithm -ne 'None') {
        $arguments += @('-ExpectedHash', [string]$Component.hash)
    }

    & $powerShellExe @arguments | ForEach-Object { Write-Host $_ }
    if ($LASTEXITCODE -ne 0) {
        throw "Downloader failed for $($Component.id) with exit code $LASTEXITCODE."
    }

    Assert-VerifiedArtifact -Component $Component -Path $destinationPath |
        ForEach-Object { Write-Host $_ }
    if ([string]$Component.hashAlgorithm -eq 'None') {
        $observedSha256 = (Get-FileHash -LiteralPath $destinationPath -Algorithm SHA256).Hash
        Write-Host "Observed SHA256 (not declared by the release manifest) for $($Component.id): $observedSha256"
    }
    return $destinationPath
}

$manifestFullPath = Get-AbsolutePath $ManifestPath
if (-not (Test-Path -LiteralPath $manifestFullPath -PathType Leaf)) {
    throw "Manifest is missing: $manifestFullPath"
}

$manifest = Get-Content -LiteralPath $manifestFullPath -Raw | ConvertFrom-Json
Assert-TrustedManifest -Manifest $manifest

$UnityPath = Get-AbsolutePath $ExpectedUnityPath
$AndroidPlayerRoot = Assert-PathIsWithin -Path (Join-Path $UnityPath 'Editor\Data\PlaybackEngines\AndroidPlayer') -Root $UnityPath
$StagingOwnerRoot = Get-AbsolutePath $ExpectedStagingOwnerRoot
$StagingParent = Assert-PathIsWithin -Path $ExpectedStagingParent -Root $StagingOwnerRoot
$PackageCacheRoot = Assert-PathIsWithin -Path (Join-Path $AndroidPlayerRoot '.codex-module-cache') -Root $AndroidPlayerRoot

Assert-UnityEditorIdentity -UnityPath $UnityPath
Assert-NoExistingReparsePoint -Path $AndroidPlayerRoot -StopAt $UnityPath

if ($VerifyOnly) {
    if (-not (Test-AndroidSupportBase -AndroidPlayerRoot $AndroidPlayerRoot)) {
        throw "Unity Android Support is not completely installed at: $AndroidPlayerRoot"
    }
    Assert-NoExistingReparsePoint -Path $AndroidPlayerRoot -StopAt $UnityPath

    foreach ($componentId in $PackageOrder) {
        if ($componentId -eq 'android-sdk-ndk-tools') {
            continue
        }
        $component = Get-ManifestComponent -Manifest $manifest -Id $componentId
        $targetRelative = switch ($componentId) {
            'android-open-jdk-17.0.18+8' { 'OpenJDK' }
            'android-ndk-r27c' { 'NDK' }
            'cmake-3.22.1' { 'SDK\cmake\3.22.1' }
            'android-sdk-build-tools-36.0.0' { 'SDK\build-tools\36.0.0' }
            'android-sdk-platform-tools-36.0.0' { 'SDK\platform-tools' }
            'android-sdk-platforms-34' { 'SDK\platforms\android-34' }
            'android-sdk-platforms-35' { 'SDK\platforms\android-35' }
            'android-sdk-platforms-36' { 'SDK\platforms\android-36' }
            'android-sdk-command-line-tools-16.0' { 'SDK\cmdline-tools\16.0' }
        }
        $target = Assert-PathIsWithin -Path (Join-Path $AndroidPlayerRoot $targetRelative) -Root $AndroidPlayerRoot
        Assert-NoExistingReparsePoint -Path $target -StopAt $AndroidPlayerRoot
        Assert-InstalledPackage -ComponentId $componentId -Root $target

        $cachedArchive = Join-Path $PackageCacheRoot ([string]$component.fileName)
        if (Test-Path -LiteralPath $cachedArchive -PathType Leaf) {
            Assert-VerifiedArtifact -Component $component -Path $cachedArchive
        } else {
            Write-Warning "Archive cache is absent; installed layout was verified without re-hashing its source archive: $($component.fileName)"
        }
    }

    Write-Output "Verification complete: Unity $ExpectedEditorVersion Android toolchain is installed."
    return
}

# Never install an archive containing executables when its trusted metadata has
# only a byte count. OpenJDK is pinned to the content identifier in Unity's
# official filename; the release manifest integrity field itself is empty, so
# the downloader must independently reproduce that SHA-256 before extraction.
foreach ($componentId in $ExecutableArchiveComponents) {
    $component = Get-ManifestComponent -Manifest $manifest -Id $componentId
    if ([string]$component.hashAlgorithm -eq 'None' -or
        [string]::IsNullOrWhiteSpace([string]$component.hash)) {
        throw "Installation blocked: executable component '$componentId' has no approved cryptographic hash."
    }
}

if (-not (Test-Path -LiteralPath $DownloaderPath -PathType Leaf)) {
    throw "Downloader helper is missing: $DownloaderPath"
}

$androidComponent = Get-ManifestComponent -Manifest $manifest -Id 'android'
if ([string]::IsNullOrWhiteSpace($AndroidSupportInstallerPath)) {
    $AndroidSupportInstallerPath = Join-Path (
        [System.Environment]::GetFolderPath([System.Environment+SpecialFolder]::LocalApplicationData)
    ) "Unity\cache\$ExpectedEditorVersion\$($androidComponent.fileName)"
}
$AndroidSupportInstallerPath = Get-AbsolutePath $AndroidSupportInstallerPath
Assert-VerifiedArtifact -Component $androidComponent -Path $AndroidSupportInstallerPath -RequireUnitySignature

Assert-Administrator

if (-not (Test-AndroidSupportBase -AndroidPlayerRoot $AndroidPlayerRoot)) {
    Write-Output 'Installing verified Unity Android Support...'
    # NSIS requires /D= to be the final token and does not accept quotes around
    # that value. Because it is last, the remainder of the command line is the
    # destination even though Program Files contains a space.
    $silentArguments = "/S /D=$UnityPath"
    $process = Start-Process -FilePath $AndroidSupportInstallerPath `
        -ArgumentList $silentArguments `
        -PassThru `
        -Wait `
        -WindowStyle Hidden
    if ($process.ExitCode -ne 0) {
        throw "Unity Android Support installer failed with exit code $($process.ExitCode)."
    }
}

if (-not (Test-AndroidSupportBase -AndroidPlayerRoot $AndroidPlayerRoot)) {
    throw "Unity Android Support did not produce the expected layout: $AndroidPlayerRoot"
}
Assert-NoExistingReparsePoint -Path $AndroidPlayerRoot -StopAt $UnityPath

Assert-SameVolume -FirstPath $StagingParent -SecondPath $AndroidPlayerRoot
Assert-NoExistingReparsePoint -Path $StagingParent -StopAt $StagingOwnerRoot
if (-not (Test-Path -LiteralPath $StagingParent)) {
    New-Item -ItemType Directory -Path $StagingParent | Out-Null
}
Assert-NoExistingReparsePoint -Path $StagingParent -StopAt $StagingOwnerRoot

if (-not (Test-Path -LiteralPath $PackageCacheRoot)) {
    New-Item -ItemType Directory -Path $PackageCacheRoot | Out-Null
}
Assert-NoExistingReparsePoint -Path $PackageCacheRoot -StopAt $AndroidPlayerRoot

$runId = [Guid]::NewGuid().ToString('N')
$RunStagingRoot = Assert-PathIsWithin -Path (Join-Path $StagingParent $runId) -Root $StagingParent
while (Test-Path -LiteralPath $RunStagingRoot) {
    $runId = [Guid]::NewGuid().ToString('N')
    $RunStagingRoot = Assert-PathIsWithin -Path (Join-Path $StagingParent $runId) -Root $StagingParent
}
Assert-SameVolume -FirstPath $RunStagingRoot -SecondPath $AndroidPlayerRoot
New-Item -ItemType Directory -Path $RunStagingRoot | Out-Null
Assert-NoExistingReparsePoint -Path $RunStagingRoot -StopAt $StagingParent

$packageStageNumber = 0
try {
    foreach ($componentId in $PackageOrder) {
        $component = Get-ManifestComponent -Manifest $manifest -Id $componentId

        if ($componentId -ne 'android-sdk-ndk-tools') {
            $knownTargetRelative = switch ($componentId) {
                'android-open-jdk-17.0.18+8' { 'OpenJDK' }
                'android-ndk-r27c' { 'NDK' }
                'cmake-3.22.1' { 'SDK\cmake\3.22.1' }
                'android-sdk-build-tools-36.0.0' { 'SDK\build-tools\36.0.0' }
                'android-sdk-platform-tools-36.0.0' { 'SDK\platform-tools' }
                'android-sdk-platforms-34' { 'SDK\platforms\android-34' }
                'android-sdk-platforms-35' { 'SDK\platforms\android-35' }
                'android-sdk-platforms-36' { 'SDK\platforms\android-36' }
                'android-sdk-command-line-tools-16.0' { 'SDK\cmdline-tools\16.0' }
            }
            $knownTarget = Assert-PathIsWithin -Path (Join-Path $AndroidPlayerRoot $knownTargetRelative) -Root $AndroidPlayerRoot
            Assert-NoExistingReparsePoint -Path $knownTarget -StopAt $AndroidPlayerRoot
            if (Test-Path -LiteralPath $knownTarget) {
                Assert-InstalledPackage -ComponentId $componentId -Root $knownTarget
                Write-Output "Already installed and valid: $componentId"
                continue
            }
        }

        $archivePath = Assert-PathIsWithin -Path (
            Join-Path $PackageCacheRoot ([string]$component.fileName)
        ) -Root $PackageCacheRoot
        $archivePath = Invoke-VerifiedDownload -Component $component -Destination $archivePath -CacheRoot $PackageCacheRoot
        $records = Get-ZipMetadata -ArchivePath $archivePath -ComponentId $componentId
        $plan = Get-ArchiveInstallPlan -ComponentId $componentId -Records $records

        if ($plan.IsMarker) {
            Write-Output 'Validated Unity Android SDK/NDK parent marker archive.'
            continue
        }

        $packageStagingRoot = Assert-PathIsWithin -Path (
            Join-Path $RunStagingRoot ('p{0:x}' -f $packageStageNumber)
        ) -Root $RunStagingRoot
        $packageStageNumber++
        $extractionRoot = $packageStagingRoot
        $target = Assert-PathIsWithin -Path (Join-Path $AndroidPlayerRoot ([string]$plan.Target)) -Root $AndroidPlayerRoot
        Assert-NoExistingReparsePoint -Path $target -StopAt $AndroidPlayerRoot
        Assert-SameVolume -FirstPath $extractionRoot -SecondPath $target

        $targetIo = $target
        $shortSdkRoot = ''
        if ($componentId -eq 'android-sdk-command-line-tools-16.0') {
            $sdkRoot = Assert-PathIsWithin -Path (Join-Path $AndroidPlayerRoot 'SDK') -Root $AndroidPlayerRoot
            $shortSdkRoot = Get-VerifiedShortDirectoryPath -LongPath $sdkRoot -LockedRoot $AndroidPlayerRoot
            $targetIo = Join-PreservedAbsoluteIoPath `
                -Root $shortSdkRoot `
                -RelativePath 'cmdline-tools\16.0'
        }
        Assert-ArchivePathLengths `
            -Records $records `
            -ExtractionRoot $extractionRoot `
            -PayloadPrefix ([string]$plan.Prefix) `
            -FinalTarget $target `
            -FinalIoTarget $targetIo `
            -LockedStagingRoot $RunStagingRoot `
            -LockedFinalRoot $AndroidPlayerRoot
        Expand-SafeZip -ArchivePath $archivePath -DestinationRoot $extractionRoot -LockedRoot $RunStagingRoot

        $source = if ([string]::IsNullOrWhiteSpace([string]$plan.Prefix)) {
            $extractionRoot
        } else {
            Assert-PathIsWithin -Path (Join-Path $extractionRoot ([string]$plan.Prefix)) -Root $extractionRoot
        }
        Assert-InstalledPackage -ComponentId $componentId -Root $source

        if ((Test-Path -LiteralPath $target) -or
            (-not $targetIo.Equals($target, [System.StringComparison]::OrdinalIgnoreCase) -and
                (Test-Path -LiteralPath $targetIo))) {
            throw "Final target appeared during installation; refusing to overwrite it: $target"
        }
        $targetParent = Split-Path -Parent $target
        if (-not (Test-Path -LiteralPath $targetParent)) {
            New-Item -ItemType Directory -Path $targetParent -Force | Out-Null
        }
        Assert-NoExistingReparsePoint -Path $targetParent -StopAt $AndroidPlayerRoot
        # Publish atomically on the already-verified same volume. Unlike the
        # PowerShell provider, Directory.Move refuses if the destination appears
        # between the existence check above and this call.
        $publishTarget = $target
        if ($componentId -eq 'android-sdk-command-line-tools-16.0') {
            $sdkRoot = Assert-PathIsWithin -Path (Join-Path $AndroidPlayerRoot 'SDK') -Root $AndroidPlayerRoot
            $refreshedShortSdkRoot = Get-VerifiedShortDirectoryPath -LongPath $sdkRoot -LockedRoot $AndroidPlayerRoot
            if (-not $refreshedShortSdkRoot.Equals($shortSdkRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
                throw "The verified SDK short alias changed during installation: $refreshedShortSdkRoot"
            }
            $publishTarget = Join-PreservedAbsoluteIoPath `
                -Root $refreshedShortSdkRoot `
                -RelativePath 'cmdline-tools\16.0'
        }
        [System.IO.Directory]::Move($source, $publishTarget)
        if (-not $publishTarget.Equals($target, [System.StringComparison]::OrdinalIgnoreCase)) {
            Assert-SameDirectoryIdentity -FirstPath $target -SecondPath $publishTarget
        }
        Assert-InstalledPackage -ComponentId $componentId -Root $target
        Write-Output "Installed and verified: $componentId"
    }
} finally {
    # Only this invocation's exact GUID directory may be removed. The shared
    # staging parent and any sibling runs are never cleanup targets.
    if (Test-Path -LiteralPath $RunStagingRoot) {
        $cleanupParent = Get-AbsolutePath (Split-Path -Parent $RunStagingRoot)
        $cleanupLeaf = Split-Path -Leaf $RunStagingRoot
        if (-not $cleanupParent.Equals($StagingParent, [System.StringComparison]::OrdinalIgnoreCase) -or
            $cleanupLeaf -ne $runId -or $cleanupLeaf -notmatch '^[0-9a-f]{32}$') {
            throw "Refusing cleanup because the staging target is not this run's exact GUID directory: $RunStagingRoot"
        }
        [void](Assert-PathIsWithin -Path $RunStagingRoot -Root $StagingParent)
        Assert-SameVolume -FirstPath $RunStagingRoot -SecondPath $AndroidPlayerRoot
        Assert-NoExistingReparsePoint -Path $RunStagingRoot -StopAt $StagingParent
        Remove-Item -LiteralPath $RunStagingRoot -Recurse -Force
    }
}

Write-Output "Installation complete: Unity $ExpectedEditorVersion Android toolchain is ready."
