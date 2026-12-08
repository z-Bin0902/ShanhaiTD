#Requires -Version 5.1

[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# Compatibility entry point only. The historical implementation below pins an old
# APK hash/version; always delegate to the manifest-verified latest deployment chain
# so invoking this familiar script can never reinstall a stale P0 package.
$latestDeployScript = Join-Path $PSScriptRoot 'Deploy-LatestP0ToDevice.ps1'
if (-not (Test-Path -LiteralPath $latestDeployScript -PathType Leaf)) {
    throw "最新安全部署脚本不存在：$latestDeployScript"
}
& $latestDeployScript
exit $LASTEXITCODE

$workspaceRoot = [System.IO.Path]::GetFullPath('E:\War_With_Nan').TrimEnd('\')
$expectedScriptPath = Join-Path $workspaceRoot 'tools\android\Deploy-P0ToDevice.ps1'
$currentScriptPath = [System.IO.Path]::GetFullPath($MyInvocation.MyCommand.Path)

$unityEditorRoot = 'C:\Program Files\Unity\Hub\Editor\6000.3.21f1\Editor'
$androidPlayerRoot = Join-Path $unityEditorRoot 'Data\PlaybackEngines\AndroidPlayer'
$adbPath = Join-Path $androidPlayerRoot 'SDK\platform-tools\adb.exe'
$apksignerPath = Join-Path $androidPlayerRoot 'SDK\build-tools\36.0.0\apksigner.bat'
$apksignerJarPath = Join-Path $androidPlayerRoot 'SDK\build-tools\36.0.0\lib\apksigner.jar'
$javaHome = Join-Path $androidPlayerRoot 'OpenJDK'
$javaPath = Join-Path $javaHome 'bin\java.exe'

$artifactDirectory = Join-Path $workspaceRoot 'artifacts\android'
$apkPath = Join-Path $artifactDirectory 'ShanhaiTD-P0-0.0.1.apk'
$expectedApkSha256 = '597528D36AC685C623728D451600362DC5C5FF809D8B804B2884A215FFEB21FA'
$deviceInfoPath = Join-Path $artifactDirectory 'device-info.txt'
$packageName = 'com.shanhaitd.prototype'
$activityName = 'com.unity3d.player.UnityPlayerGameActivity'
$componentName = "$packageName/$activityName"
$expectedVersionCode = '1'
$expectedVersionName = '0.0.1-p0'
$processProbeDelaySeconds = 3
$screenshotPath = Join-Path $artifactDirectory (
    'p0-smoke-{0}.png' -f [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ')
)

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

function Assert-PlainDirectory {
    param(
        [Parameter(Mandatory = $true)]
        [string] $Path,

        [Parameter(Mandatory = $true)]
        [string] $Description
    )

    if (-not (Test-Path -LiteralPath $Path -PathType Container)) {
        throw "$Description 不存在：$Path"
    }

    $item = Get-Item -LiteralPath $Path -Force
    if (($item.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
        throw "$Description 不能是链接或重解析点：$Path"
    }
}

function ConvertTo-SafeCommandDetail {
    param(
        [string[]] $Lines,
        [string[]] $RedactValues = @()
    )

    $detail = (@($Lines) -join [System.Environment]::NewLine).Trim()
    foreach ($value in @($RedactValues)) {
        if (-not [string]::IsNullOrWhiteSpace($value)) {
            $detail = $detail.Replace($value, '[设备标识已隐藏 ]')
        }
    }
    $detail = [System.Text.RegularExpressions.Regex]::Replace(
        $detail,
        '[\x00-\x08\x0B\x0C\x0E-\x1F\x7F]',
        ''
    )
    if ($detail.Length -gt 1200) {
        $detail = $detail.Substring(0, 1200) + '...'
    }
    return $detail
}

function Invoke-CheckedNative {
    param(
        [Parameter(Mandatory = $true)]
        [string] $FilePath,

        [Parameter(Mandatory = $true)]
        [string[]] $Arguments,

        [Parameter(Mandatory = $true)]
        [string] $FailureMessage,

        [string[]] $RedactValues = @(),

        [switch] $SuppressFailureOutput
    )

    # Windows PowerShell 5.1 can promote ordinary native stderr (for example
    # ADB's first-run daemon notice) to a terminating NativeCommandError when
    # the script-wide preference is Stop. Capture it as process output and let
    # the native exit code remain the authority.
    $savedErrorActionPreference = $ErrorActionPreference
    try {
        $ErrorActionPreference = 'Continue'
        $nativeOutput = @(& $FilePath @Arguments 2>&1 | ForEach-Object { [string]$_ })
        $exitCode = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $savedErrorActionPreference
    }
    if ($null -eq $exitCode) {
        throw "$FailureMessage（未能取得程序退出码）"
    }
    if ([int]$exitCode -ne 0) {
        $message = "$FailureMessage（退出码 $exitCode）"
        if (-not $SuppressFailureOutput) {
            $detail = ConvertTo-SafeCommandDetail -Lines $nativeOutput -RedactValues $RedactValues
            if (-not [string]::IsNullOrWhiteSpace($detail)) {
                $message += [System.Environment]::NewLine + $detail
            }
        }
        throw $message
    }

    return [pscustomobject]@{
        ExitCode = [int]$exitCode
        Lines = [string[]]$nativeOutput
    }
}

function Get-SingleReadyDevice {
    param(
        [Parameter(Mandatory = $true)]
        [string] $LockedAdbPath
    )

    $result = Invoke-CheckedNative `
        -FilePath $LockedAdbPath `
        -Arguments @('devices') `
        -FailureMessage '无法读取 Android 设备列表。请重新连接手机后再试' `
        -SuppressFailureOutput

    $headerFound = $false
    $devices = New-Object 'System.Collections.Generic.List[object]'
    foreach ($line in @($result.Lines)) {
        $trimmed = $line.Trim()
        if ($trimmed -match '^List of devices attached\s*$') {
            $headerFound = $true
            continue
        }
        if (-not $headerFound -or [string]::IsNullOrWhiteSpace($trimmed)) {
            continue
        }

        $match = [System.Text.RegularExpressions.Regex]::Match(
            $trimmed,
            '^(?<serial>\S+)\s+(?<state>\S+)(?:\s+.*)?$'
        )
        if (-not $match.Success) {
            throw 'Android 设备列表格式异常。为避免装到错误设备，操作已停止。'
        }
        $devices.Add([pscustomobject]@{
            Serial = $match.Groups['serial'].Value
            State = $match.Groups['state'].Value.ToLowerInvariant()
        })
    }

    if (-not $headerFound) {
        throw '无法识别 Android 设备列表。请关闭其他 ADB 工具后重试。'
    }
    if ($devices.Count -eq 0) {
        throw '未检测到手机。请用数据线连接并解锁手机，确认已开启「 USB 调试」，然后重新运行。'
    }
    if ($devices.Count -ne 1) {
        throw '检测到多台 Android 设备或模拟器。请只保留要安装的小米手机，然后重新运行。'
    }

    $device = $devices[0]
    switch ($device.State) {
        'device' {
            return $device
        }
        'unauthorized' {
            throw '手机已连接，但尚未授权 USB 调试。请解锁手机，在授权弹窗中点「允许」，然后重新运行。'
        }
        'offline' {
            throw '手机连接状态为 offline。请拔插数据线并保持手机解锁，必要时关闭再开启 USB 调试，然后重新运行。'
        }
        default {
            throw "手机当前不在可安装状态（$($device.State)）。请恢复正常 USB 调试连接后重试。"
        }
    }
}

function Get-DeviceProperty {
    param(
        [Parameter(Mandatory = $true)]
        [string] $LockedAdbPath,

        [Parameter(Mandatory = $true)]
        [string] $DeviceSerial,

        [Parameter(Mandatory = $true)]
        [string] $PropertyName
    )

    $result = Invoke-CheckedNative `
        -FilePath $LockedAdbPath `
        -Arguments @('-s', $DeviceSerial, 'shell', 'getprop', $PropertyName) `
        -FailureMessage "读取手机属性 $PropertyName 失败" `
        -RedactValues @($DeviceSerial)

    $value = (@($result.Lines) | ForEach-Object { $_.Trim() }) -join ' '
    $value = $value.Replace($DeviceSerial, '[已隐藏 ]')
    $value = [System.Text.RegularExpressions.Regex]::Replace(
        $value,
        '[\x00-\x1F\x7F]',
        ''
    ).Trim()
    if ([string]::IsNullOrWhiteSpace($value)) {
        return '(设备未报告)'
    }
    if ($value.Length -gt 200) {
        return $value.Substring(0, 200) + '...'
    }
    return $value
}

function Get-InstalledPackageInfo {
    param(
        [Parameter(Mandatory = $true)]
        [string] $LockedAdbPath,

        [Parameter(Mandatory = $true)]
        [string] $DeviceSerial,

        [Parameter(Mandatory = $true)]
        [string] $ExpectedPackageName,

        [Parameter(Mandatory = $true)]
        [string] $ExpectedVersionCode,

        [Parameter(Mandatory = $true)]
        [string] $ExpectedVersionName
    )

    $result = Invoke-CheckedNative `
        -FilePath $LockedAdbPath `
        -Arguments @('-s', $DeviceSerial, 'shell', 'dumpsys', 'package', $ExpectedPackageName) `
        -FailureMessage '安装已返回成功，但无法读取已安装包信息' `
        -RedactValues @($DeviceSerial)

    $packageText = @($result.Lines) -join "`n"
    $escapedPackageName = [System.Text.RegularExpressions.Regex]::Escape($ExpectedPackageName)
    if ($packageText -notmatch "(?m)^\s*Package\s+\[$escapedPackageName\]") {
        throw "安装后核验失败：系统未报告预期包名 $ExpectedPackageName。"
    }

    $versionCodeMatch = [System.Text.RegularExpressions.Regex]::Match(
        $packageText,
        '(?m)^\s*versionCode=(?<value>\d+)(?:\s|$)'
    )
    $versionNameMatch = [System.Text.RegularExpressions.Regex]::Match(
        $packageText,
        '(?m)^\s*versionName=(?<value>[^\r\n]+?)\s*$'
    )
    if (-not $versionCodeMatch.Success -or -not $versionNameMatch.Success) {
        throw '安装后核验失败：无法从系统包信息中读取版本号。'
    }

    $actualVersionCode = $versionCodeMatch.Groups['value'].Value.Trim()
    $actualVersionName = $versionNameMatch.Groups['value'].Value.Trim()
    if (-not $actualVersionCode.Equals($ExpectedVersionCode, [System.StringComparison]::Ordinal) -or
        -not $actualVersionName.Equals($ExpectedVersionName, [System.StringComparison]::Ordinal)) {
        throw (
            '安装后核验失败：设备上的版本为 {0} ({1})，预期为 {2} ({3})。' -f
            $actualVersionName,
            $actualVersionCode,
            $ExpectedVersionName,
            $ExpectedVersionCode
        )
    }

    return [pscustomobject]@{
        PackageName = $ExpectedPackageName
        VersionCode = $actualVersionCode
        VersionName = $actualVersionName
    }
}

function Test-PackageProcess {
    param(
        [Parameter(Mandatory = $true)]
        [string] $LockedAdbPath,

        [Parameter(Mandatory = $true)]
        [string] $DeviceSerial,

        [Parameter(Mandatory = $true)]
        [string] $ExpectedPackageName
    )

    $savedErrorActionPreference = $ErrorActionPreference
    try {
        $ErrorActionPreference = 'Continue'
        $nativeOutput = @(
            & $LockedAdbPath -s $DeviceSerial shell pidof $ExpectedPackageName 2>&1 |
                ForEach-Object { [string]$_ }
        )
        $nativeExitCode = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $savedErrorActionPreference
    }
    if ($null -eq $nativeExitCode -or [int]$nativeExitCode -ne 0) {
        return $false
    }

    $processIds = (@($nativeOutput) -join ' ').Trim()
    return $processIds -match '^\d+(?:\s+\d+)*$'
}

function Get-RecentPackageCrashStatus {
    param(
        [Parameter(Mandatory = $true)]
        [string] $LockedAdbPath,

        [Parameter(Mandatory = $true)]
        [string] $DeviceSerial,

        [Parameter(Mandatory = $true)]
        [string] $ExpectedPackageName
    )

    # 只读取最近的日志，不清空任何 logcat 缓冲区；其他应用的行不会被保存或显示。
    $result = Invoke-CheckedNative `
        -FilePath $LockedAdbPath `
        -Arguments @(
            '-s', $DeviceSerial, 'logcat', '-d', '-v', 'threadtime',
            '-b', 'main', '-b', 'system', '-b', 'crash', '-t', '1200',
            'AndroidRuntime:E', 'ActivityManager:E', '*:S'
        ) `
        -FailureMessage '无法完成该游戏包的最近崩溃日志筛查' `
        -RedactValues @($DeviceSerial)

    $lines = [string[]]@($result.Lines)
    $escapedPackageName = [System.Text.RegularExpressions.Regex]::Escape($ExpectedPackageName)
    $fatalFound = $false
    $anrFound = $false

    for ($index = 0; $index -lt $lines.Length; $index++) {
        $line = $lines[$index]
        if ($line -match "(?i)\bANR\s+in\s+$escapedPackageName(?:\s|:|$)") {
            $anrFound = $true
        }

        if ($line -match '(?i)FATAL EXCEPTION') {
            $scanEnd = [Math]::Min($lines.Length - 1, $index + 8)
            for ($scanIndex = $index; $scanIndex -le $scanEnd; $scanIndex++) {
                if ($lines[$scanIndex] -match "(?i)\bProcess:\s*$escapedPackageName(?:\s|,|:|$)") {
                    $fatalFound = $true
                    break
                }
            }
        }
    }

    return [pscustomobject]@{
        FatalException = $fatalFound
        Anr = $anrFound
        HasCrash = ($fatalFound -or $anrFound)
    }
}

function Save-DeviceScreenshot {
    param(
        [Parameter(Mandatory = $true)]
        [string] $LockedAdbPath,

        [Parameter(Mandatory = $true)]
        [string] $DeviceSerial,

        [Parameter(Mandatory = $true)]
        [string] $OutputPath
    )

    if ($DeviceSerial -notmatch '^[A-Za-z0-9._:-]+$') {
        throw '设备标识包含无法安全传给截图工具的字符。'
    }
    if (Test-Path -LiteralPath $OutputPath) {
        throw "截图目标已存在，为避免覆盖已停止截图：$OutputPath"
    }

    $startInfo = New-Object System.Diagnostics.ProcessStartInfo
    $startInfo.FileName = $LockedAdbPath
    $startInfo.Arguments = "-s $DeviceSerial exec-out screencap -p"
    $startInfo.UseShellExecute = $false
    $startInfo.CreateNoWindow = $true
    $startInfo.RedirectStandardOutput = $true
    $startInfo.RedirectStandardError = $true

    $process = New-Object System.Diagnostics.Process
    $process.StartInfo = $startInfo
    $fileStream = $null
    try {
        if (-not $process.Start()) {
            throw '无法启动只读截图命令。'
        }

        $fileStream = [System.IO.File]::Open(
            $OutputPath,
            [System.IO.FileMode]::CreateNew,
            [System.IO.FileAccess]::Write,
            [System.IO.FileShare]::None
        )
        $copyTask = $process.StandardOutput.BaseStream.CopyToAsync($fileStream)
        $errorTask = $process.StandardError.ReadToEndAsync()

        if (-not $process.WaitForExit(15000)) {
            try {
                $process.Kill()
                [void]$process.WaitForExit(2000)
            } catch {
                # 只终止本机截图客户端；不向手机发送删除、清数据或卸载命令。
            }
            throw '只读截图命令超时。'
        }

        [void]$copyTask.GetAwaiter().GetResult()
        $standardError = $errorTask.GetAwaiter().GetResult()
        $fileStream.Flush()
        if ($process.ExitCode -ne 0) {
            $safeError = ConvertTo-SafeCommandDetail `
                -Lines @([string]$standardError) `
                -RedactValues @($DeviceSerial)
            throw "只读截图命令失败（退出码 $($process.ExitCode)）：$safeError"
        }
    } catch {
        if ($null -ne $fileStream) {
            $fileStream.Dispose()
            $fileStream = $null
        }
        try {
            if (-not $process.HasExited) {
                $process.Kill()
                [void]$process.WaitForExit(2000)
            }
        } catch {
            # 进程可能尚未启动或已经结束；仍只处理本机截图客户端。
        }
        if (Test-Path -LiteralPath $OutputPath -PathType Leaf) {
            Remove-Item -LiteralPath $OutputPath -Force -ErrorAction SilentlyContinue
        }
        throw
    } finally {
        if ($null -ne $fileStream) {
            $fileStream.Dispose()
        }
        $process.Dispose()
    }

    $pngStream = $null
    try {
        $pngStream = [System.IO.File]::OpenRead($OutputPath)
        if ($pngStream.Length -le 8) {
            throw '截图文件为空或不完整。'
        }
        $signature = New-Object byte[] 8
        if ($pngStream.Read($signature, 0, 8) -ne 8) {
            throw '无法读取截图文件签名。'
        }
        $expectedSignature = [byte[]](137, 80, 78, 71, 13, 10, 26, 10)
        for ($index = 0; $index -lt $expectedSignature.Length; $index++) {
            if ($signature[$index] -ne $expectedSignature[$index]) {
                throw '截图结果不是有效的 PNG 文件。'
            }
        }
    } catch {
        if ($null -ne $pngStream) {
            $pngStream.Dispose()
            $pngStream = $null
        }
        Remove-Item -LiteralPath $OutputPath -Force -ErrorAction SilentlyContinue
        throw
    } finally {
        if ($null -ne $pngStream) {
            $pngStream.Dispose()
        }
    }
}

$savedJavaHome = [System.Environment]::GetEnvironmentVariable('JAVA_HOME', 'Process')
$exitCode = 0
try {
    if (-not $currentScriptPath.Equals(
            [System.IO.Path]::GetFullPath($expectedScriptPath),
            [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "脚本位置异常。请从固定位置运行：$expectedScriptPath"
    }

    Assert-PlainDirectory -Path $workspaceRoot -Description '工作区'
    Assert-PlainDirectory -Path (Join-Path $workspaceRoot 'artifacts') -Description '构建产物目录'
    Assert-PlainDirectory -Path $artifactDirectory -Description 'Android 构建产物目录'
    if (Test-Path -LiteralPath $deviceInfoPath) {
        if (-not (Test-Path -LiteralPath $deviceInfoPath -PathType Leaf)) {
            throw "设备报告路径不是普通文件：$deviceInfoPath"
        }
        $existingReport = Get-Item -LiteralPath $deviceInfoPath -Force
        if (($existingReport.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
            throw "设备报告不能是链接或重解析点：$deviceInfoPath"
        }
    }
    Assert-PlainFile -Path $apkPath -Description '固定 P0 APK'
    Assert-PlainFile -Path $adbPath -Description 'Unity 6000.3.21f1 内置 ADB'
    Assert-PlainFile -Path $apksignerPath -Description 'Unity 6000.3.21f1 内置 APK 验签工具'
    Assert-PlainFile -Path $apksignerJarPath -Description 'Unity 6000.3.21f1 内置 APK 验签组件'
    Assert-PlainFile -Path $javaPath -Description 'Unity 6000.3.21f1 内置 Java'

    $actualApkSha256 = (Get-FileHash -Algorithm SHA256 -LiteralPath $apkPath).Hash
    if (-not $actualApkSha256.Equals(
            $expectedApkSha256,
            [System.StringComparison]::OrdinalIgnoreCase)) {
        throw '固定 P0 APK 的 SHA-256 与已验证构建不一致，未对手机执行任何安装。'
    }

    Write-Host '[1/9] 检查固定 Android 工具...' -ForegroundColor Cyan
    $adbVersion = Invoke-CheckedNative `
        -FilePath $adbPath `
        -Arguments @('version') `
        -FailureMessage 'Unity 内置 ADB 无法运行'
    $adbVersionText = @($adbVersion.Lines) -join "`n"
    if ($adbVersionText -notmatch '(?m)^Version 36\.0\.0(?:-[0-9]+)?\s*$') {
        throw 'ADB 版本不是已锁定的 36.0.0。为避免混用工具，操作已停止。'
    }

    Write-Host '[2/9] 验证 APK 签名...' -ForegroundColor Cyan
    $env:JAVA_HOME = $javaHome
    $signatureCheck = Invoke-CheckedNative `
        -FilePath $apksignerPath `
        -Arguments @('verify', '--verbose', $apkPath) `
        -FailureMessage 'APK 签名验证失败，未对手机执行任何安装'
    if ($signatureCheck.ExitCode -ne 0) {
        throw 'APK 签名验证失败，未对手机执行任何安装。'
    }

    Write-Host '[3/9] 检查手机连接和授权...' -ForegroundColor Cyan
    $device = Get-SingleReadyDevice -LockedAdbPath $adbPath

    Write-Host '[4/9] 读取非敏感设备信息...' -ForegroundColor Cyan
    $properties = [ordered]@{
        'Manufacturer' = Get-DeviceProperty -LockedAdbPath $adbPath -DeviceSerial $device.Serial -PropertyName 'ro.product.manufacturer'
        'Model' = Get-DeviceProperty -LockedAdbPath $adbPath -DeviceSerial $device.Serial -PropertyName 'ro.product.model'
        'Android version' = Get-DeviceProperty -LockedAdbPath $adbPath -DeviceSerial $device.Serial -PropertyName 'ro.build.version.release'
        'API level' = Get-DeviceProperty -LockedAdbPath $adbPath -DeviceSerial $device.Serial -PropertyName 'ro.build.version.sdk'
        'Security patch' = Get-DeviceProperty -LockedAdbPath $adbPath -DeviceSerial $device.Serial -PropertyName 'ro.build.version.security_patch'
        'Primary ABI' = Get-DeviceProperty -LockedAdbPath $adbPath -DeviceSerial $device.Serial -PropertyName 'ro.product.cpu.abi'
        'Verified Boot state' = Get-DeviceProperty -LockedAdbPath $adbPath -DeviceSerial $device.Serial -PropertyName 'ro.boot.verifiedbootstate'
        'Flash locked' = Get-DeviceProperty -LockedAdbPath $adbPath -DeviceSerial $device.Serial -PropertyName 'ro.boot.flash.locked'
        'VBMeta device state' = Get-DeviceProperty -LockedAdbPath $adbPath -DeviceSerial $device.Serial -PropertyName 'ro.boot.vbmeta.device_state'
        'Verity mode' = Get-DeviceProperty -LockedAdbPath $adbPath -DeviceSerial $device.Serial -PropertyName 'ro.boot.veritymode'
    }

    $reportLines = New-Object 'System.Collections.Generic.List[string]'
    $reportLines.Add('Shanhai TD P0 - Android device read-only report')
    $reportLines.Add("Generated at (UTC): $([DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ'))")
    $reportLines.Add('Serial number / Android ID: NOT COLLECTED')
    $reportLines.Add('')
    foreach ($entry in $properties.GetEnumerator()) {
        $reportLines.Add("$($entry.Key): $($entry.Value)")
    }
    Set-Content -LiteralPath $deviceInfoPath -Value $reportLines.ToArray() -Encoding UTF8
    if (-not (Test-Path -LiteralPath $deviceInfoPath -PathType Leaf) -or
        (Get-Item -LiteralPath $deviceInfoPath).Length -le 0) {
        throw '设备信息报告写入失败，未执行安装。'
    }

    Write-Host '[5/9] 再次确认唯一设备并安装 P0...' -ForegroundColor Cyan
    $confirmedDevice = Get-SingleReadyDevice -LockedAdbPath $adbPath
    if (-not $confirmedDevice.Serial.Equals(
            $device.Serial,
            [System.StringComparison]::Ordinal)) {
        throw '检查过程中连接的设备发生了变化。为避免装到错误设备，操作已停止。'
    }

    $installResult = Invoke-CheckedNative `
        -FilePath $adbPath `
        -Arguments @('-s', $device.Serial, 'install', '-r', $apkPath) `
        -FailureMessage 'APK 安装失败；没有卸载旧版本，也没有清除手机数据' `
        -RedactValues @($device.Serial)
    $installText = @($installResult.Lines) -join "`n"
    if ($installText -notmatch '(?im)^Success\s*$') {
        throw 'ADB 未确认安装成功；没有继续启动游戏。'
    }

    Write-Host '[6/9] 核验设备上的包名与版本...' -ForegroundColor Cyan
    $installedPackage = Get-InstalledPackageInfo `
        -LockedAdbPath $adbPath `
        -DeviceSerial $device.Serial `
        -ExpectedPackageName $packageName `
        -ExpectedVersionCode $expectedVersionCode `
        -ExpectedVersionName $expectedVersionName
    Assert-PlainFile -Path $deviceInfoPath -Description '设备信息报告'
    Add-Content -LiteralPath $deviceInfoPath -Encoding UTF8 -Value @(
        '',
        "Installed package: $($installedPackage.PackageName)",
        "Installed version: $($installedPackage.VersionName)",
        "Installed version code: $($installedPackage.VersionCode)"
    )

    Write-Host '[7/9] 启动游戏...' -ForegroundColor Cyan
    $launchResult = Invoke-CheckedNative `
        -FilePath $adbPath `
        -Arguments @('-s', $device.Serial, 'shell', 'am', 'start', '-n', $componentName) `
        -FailureMessage '游戏已安装，但自动启动失败；可在手机桌面手动打开' `
        -RedactValues @($device.Serial)
    $launchText = @($launchResult.Lines) -join "`n"
    if ($launchText -match '(?im)^(Error|Exception):') {
        throw '游戏已安装，但系统没有确认成功启动；可在手机桌面手动打开。'
    }

    Write-Host '[8/9] 检查进程与该包最近的严重错误...' -ForegroundColor Cyan
    Start-Sleep -Seconds $processProbeDelaySeconds
    $processAlive = Test-PackageProcess `
        -LockedAdbPath $adbPath `
        -DeviceSerial $device.Serial `
        -ExpectedPackageName $packageName
    $crashStatus = Get-RecentPackageCrashStatus `
        -LockedAdbPath $adbPath `
        -DeviceSerial $device.Serial `
        -ExpectedPackageName $packageName

    Assert-PlainFile -Path $deviceInfoPath -Description '设备信息报告'
    Add-Content -LiteralPath $deviceInfoPath -Encoding UTF8 -Value @(
        "Process alive after $processProbeDelaySeconds seconds: $(if ($processAlive) { 'yes' } else { 'no' })",
        "Recent package FATAL EXCEPTION: $(if ($crashStatus.FatalException) { 'DETECTED' } else { 'none detected' })",
        "Recent package ANR: $(if ($crashStatus.Anr) { 'DETECTED' } else { 'none detected' })"
    )

    Write-Host '[9/9] 保存当前屏幕截图（不写入手机存储）...' -ForegroundColor Cyan
    $screenshotSaved = $false
    try {
        Save-DeviceScreenshot `
            -LockedAdbPath $adbPath `
            -DeviceSerial $device.Serial `
            -OutputPath $screenshotPath
        $screenshotSaved = $true
        Add-Content -LiteralPath $deviceInfoPath -Encoding UTF8 -Value "Screenshot: $screenshotPath"
    } catch {
        Write-Warning "游戏核心冒烟检查已继续，但截图未保存：$($_.Exception.Message)"
        Add-Content -LiteralPath $deviceInfoPath -Encoding UTF8 -Value 'Screenshot: not saved'
    }

    if (-not $processAlive) {
        throw '游戏已启动，但等待 3 秒后未检测到该包进程仍在运行。'
    }
    if ($crashStatus.HasCrash) {
        throw '在最近日志中检测到该游戏包相关的 FATAL EXCEPTION 或 ANR。'
    }

    Write-Host ''
    Write-Host '完成： P0 已安装、包版本已核验，且启动后进程保持运行。' -ForegroundColor Green
    Write-Host "设备报告：$deviceInfoPath"
    if ($screenshotSaved) {
        Write-Host "屏幕截图：$screenshotPath"
    }
} catch {
    $exitCode = 1
    Write-Host ''
    Write-Host "操作已安全停止：$($_.Exception.Message)" -ForegroundColor Red
} finally {
    if ($null -eq $savedJavaHome) {
        Remove-Item Env:JAVA_HOME -ErrorAction SilentlyContinue
    } else {
        $env:JAVA_HOME = $savedJavaHome
    }
}

exit $exitCode
