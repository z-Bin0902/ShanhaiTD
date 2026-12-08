#Requires -Version 5.1

[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$workspaceRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..')).TrimEnd('\')
$expectedScriptPath = Join-Path $workspaceRoot 'tools\android\Deploy-LatestP0ToDevice.ps1'
$currentScriptPath = [System.IO.Path]::GetFullPath($MyInvocation.MyCommand.Path)
$commonScriptPath = Join-Path $workspaceRoot 'tools\android\BuildManifest.Common.ps1'
$artifactDirectory = Join-Path $workspaceRoot 'artifacts\android'
$manifestPath = Join-Path $artifactDirectory 'ShanhaiTD-P0-latest.json'
$deviceReportPath = Join-Path $artifactDirectory 'device-info-latest.txt'

# 与 ProjectBootstrap.cs 和 Build-P0Android.ps1 保持同一份版本身份。
$expectedVersionName = '0.0.11-p17'
$expectedVersionCode = '17'
$expectedApkRelativePath = 'artifacts/android/ShanhaiTD-p17-0.0.11.apk'

$unityEditorRoot = if ($env:UNITY_EDITOR) { Split-Path -Parent $env:UNITY_EDITOR } else {
    'C:\Program Files\Unity\Hub\Editor\6000.3.21f1\Editor'
}
$androidPlayerRoot = Join-Path $unityEditorRoot 'Data\PlaybackEngines\AndroidPlayer'
$adbPath = Join-Path $androidPlayerRoot 'SDK\platform-tools\adb.exe'
$aapt2Path = Join-Path $androidPlayerRoot 'SDK\build-tools\36.0.0\aapt2.exe'
$apksignerPath = Join-Path $androidPlayerRoot 'SDK\build-tools\36.0.0\apksigner.bat'
$javaHome = Join-Path $androidPlayerRoot 'OpenJDK'
$javaPath = Join-Path $javaHome 'bin\java.exe'

function Assert-PlainFile {
    param(
        [Parameter(Mandatory = $true)]
        [string] $Path,

        [Parameter(Mandatory = $true)]
        [string] $Description
    )

    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw "$Description 不存在：$Path"
    }
    $item = Get-Item -LiteralPath $Path -Force
    if (($item.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
        throw "$Description 不能是链接或重解析点：$Path"
    }
    if ([long]$item.Length -le 0) {
        throw "$Description 是空文件：$Path"
    }
}

function Get-RequiredManifestString {
    param(
        [Parameter(Mandatory = $true)]
        [object] $Manifest,

        [Parameter(Mandatory = $true)]
        [string] $PropertyName
    )

    $property = $Manifest.PSObject.Properties[$PropertyName]
    if ($null -eq $property) {
        throw "最新构建清单缺少字段：$PropertyName"
    }
    $value = [string]$property.Value
    if ([string]::IsNullOrWhiteSpace($value)) {
        throw "最新构建清单字段为空：$PropertyName"
    }
    return $value.Trim()
}

function Invoke-CheckedNative {
    param(
        [Parameter(Mandatory = $true)]
        [string] $FilePath,

        [Parameter(Mandatory = $true)]
        [string[]] $Arguments,

        [Parameter(Mandatory = $true)]
        [string] $FailureMessage,

        [string[]] $RedactValues = @()
    )

    $savedErrorActionPreference = $ErrorActionPreference
    try {
        $ErrorActionPreference = 'Continue'
        $output = @(& $FilePath @Arguments 2>&1 | ForEach-Object { [string]$_ })
        $nativeExitCode = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $savedErrorActionPreference
    }

    if ($null -eq $nativeExitCode -or [int]$nativeExitCode -ne 0) {
        $detail = (@($output) -join [System.Environment]::NewLine).Trim()
        foreach ($value in @($RedactValues)) {
            if (-not [string]::IsNullOrWhiteSpace($value)) {
                $detail = $detail.Replace($value, '[设备标识已隐藏 ]')
            }
        }
        if ($detail.Length -gt 1200) {
            $detail = $detail.Substring(0, 1200) + '...'
        }
        throw "$FailureMessage（退出码 $nativeExitCode）$([System.Environment]::NewLine)$detail"
    }

    return [string[]]$output
}

function Get-SingleReadyDevice {
    param(
        [Parameter(Mandatory = $true)]
        [string] $LockedAdbPath
    )

    $lines = Invoke-CheckedNative `
        -FilePath $LockedAdbPath `
        -Arguments @('devices') `
        -FailureMessage '无法读取 Android 设备列表'

    $devices = New-Object 'System.Collections.Generic.List[object]'
    foreach ($line in $lines) {
        $match = [System.Text.RegularExpressions.Regex]::Match(
            $line.Trim(),
            '^(?<serial>\S+)\s+(?<state>device|unauthorized|offline)(?:\s+.*)?$'
        )
        if ($match.Success) {
            $devices.Add([pscustomobject]@{
                Serial = $match.Groups['serial'].Value
                State = $match.Groups['state'].Value
            })
        }
    }

    if ($devices.Count -eq 0) {
        throw '未检测到手机。请连接并解锁手机，开启 USB 调试并允许当前电脑。'
    }
    if ($devices.Count -ne 1) {
        throw '检测到多台设备或模拟器。为避免装错设备，请只保留目标手机。'
    }
    if ($devices[0].State -ne 'device') {
        throw "手机当前状态为 $($devices[0].State)，请在手机上完成 USB 调试授权后重试。"
    }
    if ($devices[0].Serial -like 'emulator-*') { throw '本轮验收需要已授权实体手机，不能安装到模拟器。' }
    return $devices[0]
}

$savedJavaHome = [System.Environment]::GetEnvironmentVariable('JAVA_HOME', 'Process')
$exitCode = 0
try {
    if (-not $currentScriptPath.Equals(
            [System.IO.Path]::GetFullPath($expectedScriptPath),
            [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "脚本位置异常。请从固定位置运行：$expectedScriptPath"
    }

    Assert-PlainFile -Path $commonScriptPath -Description '构建清单公共脚本'
    Assert-PlainFile -Path $manifestPath -Description '最新 Android 构建清单'
    Assert-PlainFile -Path $adbPath -Description 'Unity 内置 ADB'
    Assert-PlainFile -Path $aapt2Path -Description 'Unity 内置 aapt2'
    Assert-PlainFile -Path $apksignerPath -Description 'Unity 内置 APK 验签工具'
    Assert-PlainFile -Path $javaPath -Description 'Unity 内置 Java'
    . $commonScriptPath

    Write-Host '[1/8] 读取并验证最新构建清单...' -ForegroundColor Cyan
    $manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
    if ([int]$manifest.schemaVersion -ne 1) {
        throw "不支持的构建清单版本：$($manifest.schemaVersion)"
    }
    if ((Get-RequiredManifestString -Manifest $manifest -PropertyName 'status') -ne 'succeeded') {
        $failure = [string]$manifest.failure
        if ([string]::IsNullOrWhiteSpace($failure)) {
            $failure = '上一次构建没有成功完成'
        }
        throw "最新构建不可部署：$failure"
    }
    if ((Get-RequiredManifestString -Manifest $manifest -PropertyName 'buildTarget') -ne 'Android' -or
        (Get-RequiredManifestString -Manifest $manifest -PropertyName 'artifactKind') -ne 'apk') {
        throw '最新构建清单不是 Android APK。'
    }

    $artifactRelativePath = Get-RequiredManifestString `
        -Manifest $manifest `
        -PropertyName 'artifactRelativePath'
    if ([System.IO.Path]::IsPathRooted($artifactRelativePath)) {
        throw '构建清单中的 APK 路径必须是工作区相对路径。'
    }
    $apkPath = [System.IO.Path]::GetFullPath((Join-Path $workspaceRoot $artifactRelativePath))
    $artifactPrefix = [System.IO.Path]::GetFullPath($artifactDirectory).TrimEnd('\') + '\'
    if (-not $apkPath.StartsWith(
            $artifactPrefix,
            [System.StringComparison]::OrdinalIgnoreCase)) {
        throw '构建清单中的 APK 不在固定 Android 产物目录内。'
    }
    Assert-PlainFile -Path $apkPath -Description '清单指定的 Android APK'

    $expectedApkSha256 = Get-RequiredManifestString `
        -Manifest $manifest `
        -PropertyName 'apkSha256'
    if ($expectedApkSha256 -notmatch '^[0-9a-fA-F]{64}$') {
        throw '构建清单中的 APK SHA-256 格式无效。'
    }
    $packageName = Get-RequiredManifestString -Manifest $manifest -PropertyName 'packageName'
    $versionCode = Get-RequiredManifestString -Manifest $manifest -PropertyName 'versionCode'
    $versionName = Get-RequiredManifestString -Manifest $manifest -PropertyName 'versionName'
    $activityName = Get-RequiredManifestString -Manifest $manifest -PropertyName 'launchActivity'
    if ($packageName -ne 'com.shanhaitd.prototype' -or $versionName -ne $expectedVersionName -or
        $versionCode -ne $expectedVersionCode -or $artifactRelativePath -ne $expectedApkRelativePath) {
        throw "本轮只允许部署 $expectedVersionName / $expectedVersionCode（$expectedApkRelativePath），旧版本不可部署。"
    }
    if ($packageName -notmatch '^[A-Za-z0-9_.]+$' -or
        $activityName -notmatch '^[A-Za-z0-9_.$]+$' -or
        $versionCode -notmatch '^\d+$') {
        throw '构建清单中的包名、 Activity 或版本码格式无效。'
    }

    Write-Host '[2/8] 核对当前源码与构建时源码...' -ForegroundColor Cyan
    $currentSourceState = Get-WorkspaceSourceState -WorkspaceRoot $workspaceRoot
    $manifestCommit = Get-RequiredManifestString -Manifest $manifest -PropertyName 'gitCommit'
    $manifestFingerprint = Get-RequiredManifestString `
        -Manifest $manifest `
        -PropertyName 'sourceFingerprintSha256'
    if (-not $currentSourceState.Commit.Equals(
            $manifestCommit,
            [System.StringComparison]::OrdinalIgnoreCase) -or
        -not $currentSourceState.FingerprintSha256.Equals(
            $manifestFingerprint,
            [System.StringComparison]::OrdinalIgnoreCase)) {
        throw (
            '当前代码或资源已在 APK 构建后发生变化。为避免误装旧包，请先运行 ' +
            'tools\android\Build-P0Android.ps1。'
        )
    }

    Write-Host '[3/8] 核对 APK 哈希、签名与内部版本...' -ForegroundColor Cyan
    $actualApkSha256 = (Get-FileHash -LiteralPath $apkPath -Algorithm SHA256).Hash
    if (-not $actualApkSha256.Equals(
            $expectedApkSha256,
            [System.StringComparison]::OrdinalIgnoreCase)) {
        throw 'APK SHA-256 与最新构建清单不一致，未执行安装。'
    }
    $env:JAVA_HOME = $javaHome
    $signatureText = @(Invoke-CheckedNative `
        -FilePath $apksignerPath `
        -Arguments @('verify', '--verbose', '--print-certs', $apkPath) `
        -FailureMessage 'APK 签名验证失败，未执行安装') -join "`n"
    $certificate = [regex]::Match($signatureText, 'Signer #1 certificate SHA-256 digest:\s*([a-fA-F0-9]{64})')
    $expectedCertificate = Get-RequiredManifestString -Manifest $manifest -PropertyName 'signingCertificateSha256'
    if (!$certificate.Success -or $certificate.Groups[1].Value -ine $expectedCertificate) {
        throw '签名证书与构建清单不一致，未执行安装。'
    }

    $badgingText = @(
        Invoke-CheckedNative `
            -FilePath $aapt2Path `
            -Arguments @('dump', 'badging', $apkPath) `
            -FailureMessage '无法读取 APK 内部清单'
    ) -join "`n"
    $packagePattern = "(?m)^package: name='$([Regex]::Escape($packageName))' " +
        "versionCode='$([Regex]::Escape($versionCode))' " +
        "versionName='$([Regex]::Escape($versionName))'"
    $activityPattern = "(?m)^launchable-activity: name='$([Regex]::Escape($activityName))'"
    if ($badgingText -notmatch $packagePattern -or $badgingText -notmatch $activityPattern) {
        throw 'APK 内部包名、版本或启动 Activity 与最新构建清单不一致。'
    }

    Write-Host '[4/8] 确认唯一已授权手机...' -ForegroundColor Cyan
    $device = Get-SingleReadyDevice -LockedAdbPath $adbPath
    $emulatorFlag = @(Invoke-CheckedNative -FilePath $adbPath `
        -Arguments @('-s', $device.Serial, 'shell', 'getprop', 'ro.kernel.qemu') `
        -FailureMessage '无法验证实体手机' -RedactValues @($device.Serial)) -join ''
    if ($emulatorFlag.Trim() -eq '1') { throw '本轮只允许安装到实体手机。' }

    Write-Host '[5/8] 安装最新已验证 APK...' -ForegroundColor Cyan
    $installText = @(
        Invoke-CheckedNative `
            -FilePath $adbPath `
            -Arguments @('-s', $device.Serial, 'install', '-r', $apkPath) `
            -FailureMessage 'APK 安装失败；没有卸载旧版本，也没有清除手机数据' `
            -RedactValues @($device.Serial)
    ) -join "`n"
    if ($installText -notmatch '(?im)^Success\s*$') {
        throw 'ADB 未确认安装成功，未继续启动游戏。'
    }

    Write-Host '[6/8] 核验手机上的包名与版本...' -ForegroundColor Cyan
    $packageText = @(
        Invoke-CheckedNative `
            -FilePath $adbPath `
            -Arguments @('-s', $device.Serial, 'shell', 'dumpsys', 'package', $packageName) `
            -FailureMessage '安装成功，但无法核验手机上的包版本' `
            -RedactValues @($device.Serial)
    ) -join "`n"
    $escapedPackage = [Regex]::Escape($packageName)
    $escapedVersionCode = [Regex]::Escape($versionCode)
    $escapedVersionName = [Regex]::Escape($versionName)
    if ($packageText -notmatch "(?m)^\s*Package\s+\[$escapedPackage\]" -or
        $packageText -notmatch "(?m)^\s*versionCode=$escapedVersionCode(?:\s|$)" -or
        $packageText -notmatch "(?m)^\s*versionName=$escapedVersionName\s*$") {
        throw '手机上的包名或版本与最新构建清单不一致。'
    }

    Write-Host '[7/8] 启动游戏...' -ForegroundColor Cyan
    $deviceLogStart = (@(Invoke-CheckedNative -FilePath $adbPath `
        -Arguments @('-s', $device.Serial, 'shell', 'date', '+%m-%d_%H:%M:%S.000') `
        -FailureMessage '无法记录手机启动日志起点' -RedactValues @($device.Serial)) -join '').Trim().Replace('_', ' ')
    if ($deviceLogStart -notmatch '^\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.000$') { throw '手机日志时间格式无效。' }
    $componentName = "$packageName/$activityName"
    Invoke-CheckedNative `
        -FilePath $adbPath `
        -Arguments @('-s', $device.Serial, 'shell', 'am', 'start', '-n', $componentName) `
        -FailureMessage '游戏已安装，但自动启动失败' `
        -RedactValues @($device.Serial) | Out-Null

    Write-Host '[8/8] 确认启动后进程保持运行...' -ForegroundColor Cyan
    Start-Sleep -Seconds 10
    $pidText = @(
        Invoke-CheckedNative `
            -FilePath $adbPath `
            -Arguments @('-s', $device.Serial, 'shell', 'pidof', $packageName) `
            -FailureMessage '游戏已启动，但 10 秒后没有检测到运行进程' `
            -RedactValues @($device.Serial)
    ) -join ' '
    if ($pidText.Trim() -notmatch '^\d+(?:\s+\d+)*$') {
        throw '游戏进程返回值异常，无法确认启动成功。'
    }

    $startupLogs = @(Invoke-CheckedNative -FilePath $adbPath `
        -Arguments @('-s', $device.Serial, 'logcat', '-d', '-v', 'threadtime', '-T', $deviceLogStart) `
        -FailureMessage '无法读取启动后 logcat' -RedactValues @($device.Serial))
    $pidPattern = ($pidText.Trim() -split '\s+' | ForEach-Object { [regex]::Escape($_) }) -join '|'
    $appLogs = @($startupLogs | Where-Object { $_ -match $escapedPackage -or $_ -match "^\S+\s+\S+\s+(?:$pidPattern)\s+" })
    $logPath = Join-Path $artifactDirectory 'p7-startup-logcat.txt'
    Set-Content -LiteralPath $logPath -Value $appLogs -Encoding UTF8
    $critical = @($appLogs | Where-Object { $_ -match 'FATAL|Fatal signal|ANR|am_crash|am_anr|NullReferenceException|MissingReferenceException|DllNotFoundException|Missing offline|Missing atlas frame|Unable to load|Failed to load|Could not load' })
    if ($critical.Count -gt 0) { throw "启动日志存在崩溃、 ANR 或关键资源错误，详见 $logPath" }

    $report = @(
        'Shanhai TD - latest verified Android deployment',
        "Generated at (UTC): $([DateTime]::UtcNow.ToString('o'))",
        'Serial number / Android ID: NOT COLLECTED',
        "Build manifest: $manifestPath",
        "Git commit: $manifestCommit",
        "Source dirty: $([bool]$manifest.sourceDirty)",
        "Source fingerprint: $manifestFingerprint",
        "APK: $apkPath",
        "APK SHA-256: $expectedApkSha256",
        "Installed package: $packageName",
        "Installed version: $versionName",
        "Installed version code: $versionCode",
        'Process alive after 10 seconds: yes',
        "Signing certificate SHA-256: $expectedCertificate",
        "Startup logcat: $logPath",
        'Startup crash / FATAL / ANR / critical resource errors: none detected'
    )
    Set-Content -LiteralPath $deviceReportPath -Value $report -Encoding UTF8

    Write-Host ''
    Write-Host '完成：最新源码对应的 APK 已安装，设备版本和运行进程均已核验。' -ForegroundColor Green
    Write-Host "部署报告：$deviceReportPath"
} catch {
    $exitCode = 1
    Write-Host ''
    Write-Host "部署已安全停止：$($_.Exception.Message)" -ForegroundColor Red
} finally {
    if ($null -eq $savedJavaHome) {
        Remove-Item Env:JAVA_HOME -ErrorAction SilentlyContinue
    } else {
        $env:JAVA_HOME = $savedJavaHome
    }
}

exit $exitCode
