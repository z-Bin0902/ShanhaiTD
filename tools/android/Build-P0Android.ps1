#Requires -Version 5.1

[CmdletBinding()]
param(
    [switch] $BatchMode,
    [switch] $Incremental
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$workspaceRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..')).TrimEnd('\')
$expectedScriptPath = Join-Path $workspaceRoot 'tools\android\Build-P0Android.ps1'
$currentScriptPath = [System.IO.Path]::GetFullPath($MyInvocation.MyCommand.Path)
$commonScriptPath = Join-Path $workspaceRoot 'tools\android\BuildManifest.Common.ps1'
$projectPath = Join-Path $workspaceRoot 'game'
$artifactDirectory = Join-Path $workspaceRoot 'artifacts\android'

# 版本身份必须与 game/Assets/_Game/Editor/ProjectBootstrap.cs 的
# BundleVersion / BundleVersionCode / BuildFileName 保持一致。
$versionName = '1.0.0'
$versionCode = '100'
$apkFileName = 'ShanhaiTD-v1.0.0.apk'
$apkPath = Join-Path $artifactDirectory $apkFileName
$manifestPath = Join-Path $artifactDirectory 'ShanhaiTD-P0-latest.json'
$buildLogPath = Join-Path $artifactDirectory 'build-latest.log'

$unityVersion = '6000.3.21f1'
$unityPath = if ($env:UNITY_EDITOR) { $env:UNITY_EDITOR } else {
    "C:\Program Files\Unity\Hub\Editor\$unityVersion\Editor\Unity.exe"
}
$androidPlayerRoot = Join-Path (Split-Path -Parent $unityPath) 'Data\PlaybackEngines\AndroidPlayer'
$aapt2Path = Join-Path $androidPlayerRoot 'SDK\build-tools\36.0.0\aapt2.exe'
$apksignerPath = Join-Path $androidPlayerRoot 'SDK\build-tools\36.0.0\apksigner.bat'
$executeMethod = 'ShanhaiTD.Editor.ProjectBootstrap.BuildAndroidDevelopment'
$savedJavaHome = [System.Environment]::GetEnvironmentVariable('JAVA_HOME', 'Process')

function Format-NativeArgument {
    param([AllowEmptyString()][string] $Value)
    if ([string]::IsNullOrEmpty($Value)) {
        return '""'
    }
    if ($Value -notmatch '[\s"]') {
        return $Value
    }
    $escaped = $Value -replace '(\\*)"', '$1$1\"'
    $escaped = $escaped -replace '(\\+)$', '$1$1'
    return '"' + $escaped + '"'
}

function Invoke-UnityProcess {
    param(
        [Parameter(Mandatory = $true)]
        [string] $FilePath,

        [Parameter(Mandatory = $true)]
        [string[]] $ArgumentList
    )

    # 切勿使用 Start-Process -Wait: Windows PowerShell 5.1 的 -Wait 会创建 Win32 Job Object 并等待
    # 全部后代子进程结束；Unity 6 构建 Android 时拉起的 Gradle 守护进程 (java.exe), Roslyn 编译服务
    # (VBCSCompiler.exe) 或 ADB 守护进程常驻后台，会导致 Unity.exe 已退出 (ExitCode = 0) 后脚本仍挂起。
    # 直接通过 System.Diagnostics.Process 启动且不重定向标准流，仅等待该 Unity.exe 进程句柄本身结束。
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $FilePath
    $psi.Arguments = (@($ArgumentList | ForEach-Object { Format-NativeArgument ([string]$_) }) -join ' ')
    $psi.WorkingDirectory = $workspaceRoot
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true
    $psi.WindowStyle = [System.Diagnostics.ProcessWindowStyle]::Hidden
    $psi.RedirectStandardInput = $false
    $psi.RedirectStandardOutput = $false
    $psi.RedirectStandardError = $false

    $process = [System.Diagnostics.Process]::Start($psi)
    if ($null -eq $process) {
        throw "无法启动 Unity 进程: $FilePath"
    }

    try {
        Write-Host ("   已启动 Unity (PID={0})，等待该编辑器进程完成..." -f $process.Id)
        $process.WaitForExit()
        $process.Refresh()
        return [int]$process.ExitCode
    } finally {
        $process.Dispose()
    }
}

function Invoke-UnityStep {
    param([string] $Method, [string] $LogPath)
    $logDir = Split-Path -Parent $LogPath
    if ($logDir -and -not (Test-Path -LiteralPath $logDir -PathType Container)) {
        New-Item -ItemType Directory -Force -Path $logDir | Out-Null
    }
    $unityArguments = @('-quit', '-projectPath', $projectPath, '-buildTarget', 'Android',
        '-executeMethod', $Method, '-logFile', $LogPath)
    if ($BatchMode) { $unityArguments = @('-batchmode') + $unityArguments }
    $unityExitCode = Invoke-UnityProcess -FilePath $unityPath -ArgumentList $unityArguments
    if ($unityExitCode -ne 0) {
        $hint = ''
        if (Test-Path -LiteralPath $LogPath -PathType Leaf) {
            $errLines = @(Select-String -LiteralPath $LogPath -Pattern 'error CS|Exception:|Aborting batchmode|BuildFailedException' |
                Select-Object -Last 8 | ForEach-Object { $_.Line.Trim() })
            if ($errLines.Count -gt 0) {
                $hint = [System.Environment]::NewLine + ($errLines -join [System.Environment]::NewLine)
            }
        }
        throw "Unity 退出码 $unityExitCode，详见 $LogPath$hint"
    }
}

function Assert-PlainFile {
    param(
        [Parameter(Mandatory = $true)]
        [string] $Path,

        [Parameter(Mandatory = $true)]
        [string] $Description
    )

    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw "$Description 不存在: $Path"
    }
    $item = Get-Item -LiteralPath $Path -Force
    if (($item.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
        throw "$Description 不能是链接或重解析点: $Path"
    }
    if ([long]$item.Length -le 0) {
        throw "$Description 是空文件: $Path"
    }
}

function Invoke-CheckedNative {
    param(
        [Parameter(Mandatory = $true)]
        [string] $FilePath,

        [Parameter(Mandatory = $true)]
        [string[]] $Arguments,

        [Parameter(Mandatory = $true)]
        [string] $FailureMessage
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
        if ($detail.Length -gt 1600) {
            $detail = $detail.Substring(0, 1600) + '...'
        }
        throw "$FailureMessage (退出码 $nativeExitCode)$([System.Environment]::NewLine)$detail"
    }
    return [string[]]$output
}

function New-BuildManifest {
    param(
        [Parameter(Mandatory = $true)]
        [string] $Status,

        [Parameter(Mandatory = $true)]
        [object] $SourceState,

        [string] $Failure = ''
    )

    return [ordered]@{
        schemaVersion = 1
        status = $Status
        buildTarget = 'Android'
        artifactKind = 'apk'
        artifactRelativePath = "artifacts/android/$apkFileName"
        apkSha256 = ''
        signingCertificateSha256 = ''
        apkSizeBytes = 0
        packageName = ''
        versionName = ''
        versionCode = ''
        launchActivity = ''
        unityVersion = $unityVersion
        gitCommit = $SourceState.Commit
        sourceDirty = [bool]$SourceState.Dirty
        sourceFingerprintSha256 = $SourceState.FingerprintSha256
        sourceFileCount = [int]$SourceState.FileCount
        generatedAtUtc = [DateTime]::UtcNow.ToString('o')
        failure = $Failure
    }
}

$exitCode = 0
$sourceState = $null
try {
    if (-not $currentScriptPath.Equals(
            [System.IO.Path]::GetFullPath($expectedScriptPath),
            [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "脚本位置异常。请从固定位置运行: $expectedScriptPath"
    }

    Assert-PlainFile -Path $commonScriptPath -Description '构建清单公共脚本'
    Assert-PlainFile -Path $unityPath -Description "Unity $unityVersion"
    Assert-PlainFile -Path $aapt2Path -Description 'Unity Android aapt2'
    Assert-PlainFile -Path $apksignerPath -Description 'Unity Android APK 验签工具'
    . $commonScriptPath

    $env:JAVA_HOME = Join-Path $androidPlayerRoot 'OpenJDK'
    & git -C $workspaceRoot diff --check
    if ($LASTEXITCODE -ne 0) { throw '工作树存在空白错误，未开始构建。' }

    # Unity 6.3's incremental Gradle step can pack data.unity3d twice, which turns an
    # 83 MB development APK into 130 MB without changing a single asset. Start from a
    # clean Gradle project unless the caller explicitly accepts an incremental build.
    if (-not $Incremental) {
        $gradleProject = Join-Path $projectPath 'Library\Bee\Android\Prj\IL2CPP\Gradle'
        if (Test-Path -LiteralPath $gradleProject) {
            Write-Host '[0/5] 清理 Gradle 中间工程 (避免重复打包 data.unity3d)...' -ForegroundColor Cyan
            Remove-Item -LiteralPath $gradleProject -Recurse -Force -ErrorAction SilentlyContinue
        }
    }

    # Complete deterministic editor normalization BEFORE locking the source identity.
    Invoke-UnityStep -Method 'ShanhaiTD.Editor.ProjectBootstrap.PrepareAndroidBuild' `
        -LogPath (Join-Path $artifactDirectory 'prepare-build.log')

    $sourceState = Get-WorkspaceSourceState -WorkspaceRoot $workspaceRoot
    $buildSourceFingerprint = $sourceState.FingerprintSha256
    Write-AtomicJsonFile -Path $manifestPath -Value (
        New-BuildManifest -Status 'building' -SourceState $sourceState
    )

    Write-Host '[1/5] 启动 Unity Android 构建...' -ForegroundColor Cyan
    $buildStartedAt = [DateTime]::UtcNow
    Invoke-UnityStep -Method $executeMethod -LogPath $buildLogPath

    Write-Host '[2/5] 核验 APK 文件与签名...' -ForegroundColor Cyan
    Assert-PlainFile -Path $apkPath -Description 'Android APK'
    if ((Get-Item -LiteralPath $apkPath).LastWriteTimeUtc -lt $buildStartedAt -or
        (Get-Content -LiteralPath $buildLogPath -Raw) -notmatch ('\[Build\] Android development APK created:.*' + [regex]::Escape($apkFileName))) {
        throw '缺少本次新构建的 APK 和成功日志，拒绝复用旧产物。'
    }
    $signatureText = @(Invoke-CheckedNative `
        -FilePath $apksignerPath `
        -Arguments @('verify', '--verbose', '--print-certs', $apkPath) `
        -FailureMessage '新 APK 的签名验证失败') -join "`n"
    $certificate = [regex]::Match($signatureText, 'Signer #1 certificate SHA-256 digest:\s*([a-fA-F0-9]{64})')
    if (!$certificate.Success) { throw '无法提取 APK 签名证书 SHA-256。' }

    Write-Host '[3/5] 从 APK 读取包名与版本...' -ForegroundColor Cyan
    $badgingLines = Invoke-CheckedNative `
        -FilePath $aapt2Path `
        -Arguments @('dump', 'badging', $apkPath) `
        -FailureMessage '无法读取新 APK 的清单信息'
    $badgingText = @($badgingLines) -join "`n"
    $packageMatch = [System.Text.RegularExpressions.Regex]::Match(
        $badgingText,
        "(?m)^package: name='(?<package>[^']+)' versionCode='(?<code>[^']+)' versionName='(?<name>[^']+)'"
    )
    $activityMatch = [System.Text.RegularExpressions.Regex]::Match(
        $badgingText,
        "(?m)^launchable-activity: name='(?<activity>[^']+)'"
    )
    if (-not $packageMatch.Success -or -not $activityMatch.Success) {
        throw '新 APK 缺少可核验的包名、版本号或启动 Activity。'
    }
    if ($packageMatch.Groups['package'].Value -ne 'com.shanhaitd.prototype' -or
        $packageMatch.Groups['name'].Value -ne $versionName -or
        $packageMatch.Groups['code'].Value -ne $versionCode) {
        throw "新 APK 身份不正确: $($packageMatch.Value) (期望 $versionName / $versionCode)"
    }

    Write-Host '[4/5] 计算 APK 与当前源码指纹...' -ForegroundColor Cyan
    $sourceState = Get-WorkspaceSourceState -WorkspaceRoot $workspaceRoot
    if ($sourceState.FingerprintSha256 -ne $buildSourceFingerprint) {
        throw '构建期间源码或资源发生变化，已拒绝把不确定产物标记为 latest。'
    }
    $apkItem = Get-Item -LiteralPath $apkPath -Force
    $apkSha256 = (Get-FileHash -LiteralPath $apkPath -Algorithm SHA256).Hash.ToUpperInvariant()

    $manifest = New-BuildManifest -Status 'succeeded' -SourceState $sourceState
    $manifest.apkSha256 = $apkSha256
    $manifest.signingCertificateSha256 = $certificate.Groups[1].Value.ToUpperInvariant()
    $manifest.apkSizeBytes = [long]$apkItem.Length
    $manifest.packageName = $packageMatch.Groups['package'].Value
    $manifest.versionName = $packageMatch.Groups['name'].Value
    $manifest.versionCode = $packageMatch.Groups['code'].Value
    $manifest.launchActivity = $activityMatch.Groups['activity'].Value
    $manifest.generatedAtUtc = [DateTime]::UtcNow.ToString('o')

    Write-Host '[5/5] 原子写入最新构建清单...' -ForegroundColor Cyan
    Write-AtomicJsonFile -Path $manifestPath -Value $manifest

    Write-Host ''
    Write-Host '完成: 新 APK、签名、版本和源码身份均已写入最新构建清单。' -ForegroundColor Green
    Write-Host "APK: $apkPath"
    Write-Host "清单: $manifestPath"
    Write-Host "SHA-256: $apkSha256"
} catch {
    $exitCode = 1
    $failure = $_.Exception.Message
    if ($null -ne $sourceState -and (Get-Command Write-AtomicJsonFile -ErrorAction SilentlyContinue)) {
        try {
            $failedManifest = New-BuildManifest `
                -Status 'failed' `
                -SourceState $sourceState `
                -Failure $failure
            Write-AtomicJsonFile -Path $manifestPath -Value $failedManifest
        } catch {
            Write-Warning "构建失败清单也未能写入: $($_.Exception.Message)"
        }
    }
    Write-Host ''
    Write-Host "构建已停止: $failure" -ForegroundColor Red
} finally {
    if ($null -eq $savedJavaHome) { Remove-Item Env:JAVA_HOME -ErrorAction SilentlyContinue }
    else { $env:JAVA_HOME = $savedJavaHome }
}

exit $exitCode
