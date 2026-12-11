#Requires -Version 5.1
<#
.SYNOPSIS
    本地工程校验入口: 清单 + 版本一致性 + 进程等待隔离自检 + 内容资产/Resources 卫生 + Roslyn 静态编译 + 可选 Unity 测试与出包。

.DESCRIPTION
    默认执行五项不启动编辑器的秒级静态门禁:
      1. 校验 Packages/manifest.json 可解析，包含必需包且不含已移除的 13 个冗余包；
      2. 校验 ProjectBootstrap.cs, ProjectSettings.asset, Build-P0Android.ps1 与 Deploy-LatestP0ToDevice.ps1 四处版本身份一致；
      3. 校验进程等待辅助函数仅等待直接子进程句柄，不被常驻后台孙进程阻塞且准确传递非 0 退出码；
      4. 校验章节/可玩关卡/默认数值表 ScriptableObject 资产、背景引用与 Resources 目录 .meta 完整性；
      5. 使用 Unity 自带的 NetCoreRuntime + Roslyn 编译器按依赖顺序静态编译全部 8 个运行时程序集。

    可选的 Unity 批处理门禁:
      -ValidateContent  : 调用 ContentTools.ValidateLevels 执行跨字段内容校验 (-executeMethod 需带 -quit)；
      -RunEditModeTests : 运行 EditMode 测试 (严禁带 -quit，并解析 NUnit XML 断言 total > 0 且 failed == 0)；
      -RunPlayModeTests : 运行 PlayMode 测试 (严禁带 -quit，并解析 NUnit XML 断言 total > 0 且 failed == 0)；
      -BuildAndroid     : 执行 Android 开发包构建；
      -StrictResources  : 若 Resources 下仍残留 .bytes 离线烘焙源则直接报错失败。

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File tools\ci\Test-Project.ps1

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File tools\ci\Test-Project.ps1 -StrictResources -ValidateContent -RunEditModeTests -RunPlayModeTests
#>
[CmdletBinding()]
param(
    [string] $UnityPath,
    [switch] $ValidateContent,
    [switch] $RunEditModeTests,
    [switch] $RunPlayModeTests,
    [switch] $BuildAndroid,
    [switch] $StrictResources,
    [string] $ReportDirectory
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$workspaceRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..')).TrimEnd('\')
$projectPath = Join-Path $workspaceRoot 'game'
$manifestPath = Join-Path $projectPath 'Packages\manifest.json'
$resourcesRoot = Join-Path $projectPath 'Assets\_Game\Resources'
$scriptAssemblies = Join-Path $projectPath 'Library\ScriptAssemblies'

if (-not $ReportDirectory) {
    $ReportDirectory = Join-Path $workspaceRoot 'artifacts\ci'
}

$RemovedPackages = @(
    'com.unity.2d.animation', 'com.unity.2d.aseprite', 'com.unity.2d.psdimporter',
    'com.unity.2d.spriteshape', 'com.unity.2d.tilemap', 'com.unity.2d.tilemap.extras',
    'com.unity.2d.tooling', 'com.unity.ai.assistant', 'com.unity.ai.inference',
    'com.unity.collab-proxy', 'com.unity.multiplayer.center', 'com.unity.timeline',
    'com.unity.visualscripting'
)

function Write-Step {
    param([string] $Message)
    Write-Host "== $Message" -ForegroundColor Cyan
}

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

function Invoke-DirectProcess {
    param(
        [Parameter(Mandatory = $true)]
        [string] $FilePath,

        [string[]] $ArgumentList = @(),

        [string] $RawArguments = $null,

        [switch] $Quiet
    )

    # 切勿使用 Start-Process -Wait: Windows PowerShell 5.1 的 -Wait 会创建 Win32 Job Object 并等待
    # 全部后代子进程结束，导致 Unity 6 拉起的 VBCSCompiler.exe / Gradle java.exe / UnityPackageManager.exe
    # 后台守护进程阻塞外层脚本。直接对所启动进程自身的句柄调用 WaitForExit() 可在 Unity 退出瞬间立即返回。
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $FilePath
    if ($PSBoundParameters.ContainsKey('RawArguments')) {
        $psi.Arguments = $RawArguments
    } else {
        $psi.Arguments = (@($ArgumentList | ForEach-Object { Format-NativeArgument ([string]$_) }) -join ' ')
    }
    $psi.WorkingDirectory = $workspaceRoot
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true
    $psi.WindowStyle = [System.Diagnostics.ProcessWindowStyle]::Hidden
    $psi.RedirectStandardInput = $false
    $psi.RedirectStandardOutput = $false
    $psi.RedirectStandardError = $false

    $process = [System.Diagnostics.Process]::Start($psi)
    if ($null -eq $process) {
        throw "无法启动进程: $FilePath"
    }

    try {
        if (-not $Quiet) {
            Write-Host ("   已启动进程 PID={0}，仅等待该进程自身退出..." -f $process.Id)
        }
        $process.WaitForExit()
        $process.Refresh()
        return [int]$process.ExitCode
    } finally {
        $process.Dispose()
    }
}

function Test-ProcessWaitIsolation {
    Write-Step '进程等待隔离自检 (防止后台孙守护进程阻塞与退出码丢失)'
    $cmdExe = Join-Path $env:SystemRoot 'System32\cmd.exe'
    if (-not (Test-Path -LiteralPath $cmdExe -PathType Leaf)) {
        Write-Warning '未检测到 System32\cmd.exe，跳过进程等待隔离自检。'
        return
    }

    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    $okCode = Invoke-DirectProcess -FilePath $cmdExe `
        -RawArguments '/d /c "start /b ping -n 7 127.0.0.1 >nul 2>&1 & exit /b 0"' `
        -Quiet
    $sw.Stop()

    if ($okCode -ne 0) {
        throw "进程等待自检期望退出码 0，实际为 $okCode"
    }
    if ($sw.Elapsed.TotalSeconds -ge 4.5) {
        throw ("进程等待被后台孙进程阻塞 (耗时 {0:F2}s >= 4.5s)，请检查等待逻辑！" -f $sw.Elapsed.TotalSeconds)
    }

    $failCode = Invoke-DirectProcess -FilePath $cmdExe -ArgumentList @('/d', '/c', 'exit', '/b', '19') -Quiet
    if ($failCode -ne 19) {
        throw "进程等待自检未能准确透传非零退出码 (期望 19，实际 $failCode)"
    }

    Write-Host ("   直接进程等待在 {0:F2}s 内立即返回 (未受后台守护孙进程阻塞)，非零退出码透传正常。" -f $sw.Elapsed.TotalSeconds)
}

function Resolve-UnityEditor {
    if ($UnityPath) {
        if (Test-Path -LiteralPath $UnityPath -PathType Leaf) { return $UnityPath }
        throw "指定的 Unity 可执行文件不存在: $UnityPath"
    }

    if ($env:UNITY_EDITOR -and (Test-Path -LiteralPath $env:UNITY_EDITOR -PathType Leaf)) {
        return $env:UNITY_EDITOR
    }

    $candidates = @(
        'C:\Program Files\Unity\Hub\Editor\6000.3.21f1\Editor\Unity.exe'
    )
    foreach ($candidate in $candidates) {
        if (Test-Path -LiteralPath $candidate -PathType Leaf) { return $candidate }
    }

    $hubRoot = 'C:\Program Files\Unity\Hub\Editor'
    if (Test-Path -LiteralPath $hubRoot -PathType Container) {
        $latest = Get-ChildItem -LiteralPath $hubRoot -Directory |
            Sort-Object Name -Descending |
            ForEach-Object { Join-Path $_.FullName 'Editor\Unity.exe' } |
            Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } |
            Select-Object -First 1
        if ($latest) { return $latest }
    }

    throw '找不到 Unity。请传 -UnityPath 或设置环境变量 UNITY_EDITOR。'
}

function Test-Manifest {
    Write-Step 'manifest.json'
    if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf)) {
        throw "缺少 $manifestPath"
    }

    $manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
    $names = @($manifest.dependencies.PSObject.Properties.Name)
    if ($names.Count -eq 0) { throw 'manifest.json 没有任何依赖。' }

    $violations = @($names | Where-Object { $RemovedPackages -contains $_ })
    if ($violations.Count -gt 0) {
        throw "manifest.json 仍包含已决定移除的包: $($violations -join ', ')"
    }

    foreach ($required in @(
        'com.unity.2d.sprite',
        'com.unity.render-pipelines.universal',
        'com.unity.ugui',
        'com.unity.inputsystem',
        'com.unity.test-framework'
    )) {
        if (-not ($names -contains $required)) { throw "manifest.json 缺少必需包: $required" }
    }

    Write-Host ("   {0} 个依赖，必需包齐全且未包含已移除包。" -f $names.Count)
}

function Test-VersionIdentity {
    Write-Step '版本身份一致性 (Bootstrap / ProjectSettings / BuildScript / DeployScript)'
    $bootstrapPath = Join-Path $projectPath 'Assets\_Game\Editor\ProjectBootstrap.cs'
    $settingsPath = Join-Path $projectPath 'ProjectSettings\ProjectSettings.asset'
    $buildScriptPath = Join-Path $workspaceRoot 'tools\android\Build-P0Android.ps1'
    $deployScriptPath = Join-Path $workspaceRoot 'tools\android\Deploy-LatestP0ToDevice.ps1'

    foreach ($file in @($bootstrapPath, $settingsPath, $buildScriptPath, $deployScriptPath)) {
        if (-not (Test-Path -LiteralPath $file -PathType Leaf)) {
            throw "缺少版本核对文件: $file"
        }
    }

    $bootstrapText = Get-Content -LiteralPath $bootstrapPath -Raw -Encoding UTF8
    $settingsText = Get-Content -LiteralPath $settingsPath -Raw -Encoding UTF8
    $buildScriptText = Get-Content -LiteralPath $buildScriptPath -Raw -Encoding UTF8

    if ($bootstrapText -notmatch 'BundleVersion\s*=\s*"([^"]+)"') { throw '无法从 ProjectBootstrap.cs 解析 BundleVersion' }
    $bootVersion = $Matches[1]
    if ($bootstrapText -notmatch 'BundleVersionCode\s*=\s*(\d+)') { throw '无法从 ProjectBootstrap.cs 解析 BundleVersionCode' }
    $bootCode = $Matches[1]
    if ($bootstrapText -notmatch 'BuildFileName\s*=\s*"([^"]+)"') { throw '无法从 ProjectBootstrap.cs 解析 BuildFileName' }
    $bootApk = $Matches[1]

    if ($settingsText -notmatch '(?m)^\s*bundleVersion:\s*(\S+)\s*$') { throw '无法从 ProjectSettings.asset 解析 bundleVersion' }
    $settingsVersion = $Matches[1]
    if ($settingsText -notmatch '(?m)^\s*AndroidBundleVersionCode:\s*(\d+)\s*$') { throw '无法从 ProjectSettings.asset 解析 AndroidBundleVersionCode' }
    $settingsCode = $Matches[1]

    if ($buildScriptText -notmatch "\`$versionName\s*=\s*'([^']+)'") { throw '无法从 Build-P0Android.ps1 解析 $versionName' }
    $scriptVersion = $Matches[1]
    if ($buildScriptText -notmatch "\`$versionCode\s*=\s*'([^']+)'") { throw '无法从 Build-P0Android.ps1 解析 $versionCode' }
    $scriptCode = $Matches[1]
    if ($buildScriptText -notmatch "\`$apkFileName\s*=\s*'([^']+)'") { throw '无法从 Build-P0Android.ps1 解析 $apkFileName' }
    $scriptApk = $Matches[1]

    if ($bootVersion -ne $settingsVersion -or $bootVersion -ne $scriptVersion) {
        throw "bundleVersion 不一致: Bootstrap=$bootVersion, ProjectSettings=$settingsVersion, BuildScript=$scriptVersion"
    }
    if ($bootCode -ne $settingsCode -or $bootCode -ne $scriptCode) {
        throw "versionCode 不一致: Bootstrap=$bootCode, ProjectSettings=$settingsCode, BuildScript=$scriptCode"
    }

    $deployScriptText = Get-Content -LiteralPath $deployScriptPath -Raw -Encoding UTF8
    if ($deployScriptText -notmatch "\`$expectedVersionName\s*=\s*'([^']+)'") { throw '无法从 Deploy-LatestP0ToDevice.ps1 解析 $expectedVersionName' }
    $deployVersion = $Matches[1]
    if ($deployScriptText -notmatch "\`$expectedVersionCode\s*=\s*'([^']+)'") { throw '无法从 Deploy-LatestP0ToDevice.ps1 解析 $expectedVersionCode' }
    $deployCode = $Matches[1]
    if ($deployScriptText -notmatch "\`$expectedApkRelativePath\s*=\s*'artifacts/android/([^']+)'") { throw '无法从 Deploy-LatestP0ToDevice.ps1 解析 $expectedApkRelativePath' }
    $deployApk = $Matches[1]

    if ($bootVersion -ne $deployVersion -or $bootCode -ne $deployCode) {
        throw "部署脚本版本不一致: Bootstrap=$bootVersion($bootCode), DeployScript=$deployVersion($deployCode)"
    }
    if ($bootApk -ne $scriptApk -or $bootApk -ne $deployApk) {
        throw "APK 文件名不一致: Bootstrap=$bootApk, BuildScript=$scriptApk, DeployScript=$deployApk"
    }

    Write-Host ("   版本身份一致: {0} (code {1}) -> {2}" -f $bootVersion, $bootCode, $bootApk)
}

function Test-ContentAndResources {
    Write-Step '内容资产与 Resources 目录卫生'
    if (-not (Test-Path -LiteralPath $resourcesRoot -PathType Container)) {
        throw "缺少 Resources 目录: $resourcesRoot"
    }

    $chapterPath = Join-Path $resourcesRoot 'Content\Chapters\chapter.south-01.asset'
    if (-not (Test-Path -LiteralPath $chapterPath -PathType Leaf)) {
        throw "缺少默认章节资产: $chapterPath"
    }

    $balancePath = Join-Path $resourcesRoot 'Content\Balance\balance.default.asset'
    if (-not (Test-Path -LiteralPath $balancePath -PathType Leaf)) {
        throw "缺少默认数值表资产: $balancePath"
    }

    $chapterLines = Get-Content -LiteralPath $chapterPath -Encoding UTF8
    $currentLevelId = $null
    $playableIds = New-Object System.Collections.Generic.List[string]
    foreach ($line in $chapterLines) {
        if ($line -match '^\s*-\s*levelId:\s*(\S+)\s*$') {
            $currentLevelId = $Matches[1]
            continue
        }
        if ($null -ne $currentLevelId -and $line -match '^\s*isPlayable:\s*(\d+)\s*$') {
            if ($Matches[1] -eq '1') {
                $playableIds.Add($currentLevelId) | Out-Null
            }
            $currentLevelId = $null
        }
    }

    if ($playableIds.Count -eq 0) {
        throw "章节资产 $chapterPath 未声明任何可玩节点 (isPlayable: 1)。"
    }

    foreach ($levelId in $playableIds) {
        $levelAssetPath = Join-Path $resourcesRoot ("Content\Levels\{0}.asset" -f $levelId)
        if (-not (Test-Path -LiteralPath $levelAssetPath -PathType Leaf)) {
            throw "章节可玩节点 '$levelId' 缺少对应的关卡资产: $levelAssetPath"
        }

        $levelText = Get-Content -LiteralPath $levelAssetPath -Raw -Encoding UTF8
        if ($levelText -match '(?m)^\s*backgroundResource:\s*(\S+)\s*$') {
            $bgRel = $Matches[1].Replace('/', '\')
            $bgParent = Split-Path -Parent (Join-Path $resourcesRoot $bgRel)
            $bgLeaf = Split-Path -Leaf $bgRel
            $bgMatches = @()
            if (Test-Path -LiteralPath $bgParent -PathType Container) {
                $bgMatches = @(Get-ChildItem -LiteralPath $bgParent -File |
                    Where-Object { $_.Extension -ne '.meta' -and [System.IO.Path]::GetFileNameWithoutExtension($_.Name) -eq $bgLeaf })
            }
            if ($bgMatches.Count -eq 0) {
                throw "关卡 '$levelId' 引用的背景资源在 Resources 下不存在: $($Matches[1])"
            }
        }
    }

    $allEntries = @(Get-ChildItem -LiteralPath $resourcesRoot -Recurse -Force)
    $orphanMetas = New-Object System.Collections.Generic.List[string]
    $missingMetas = New-Object System.Collections.Generic.List[string]
    $offlineBytes = New-Object System.Collections.Generic.List[string]
    $assetFileCount = 0
    $assetTotalBytes = [long]0

    foreach ($entry in $allEntries) {
        if ($entry.Extension -eq '.meta') {
            $targetPath = $entry.FullName.Substring(0, $entry.FullName.Length - 5)
            if (-not (Test-Path -LiteralPath $targetPath)) {
                $orphanMetas.Add($entry.FullName) | Out-Null
            }
            continue
        }

        $expectedMeta = $entry.FullName + '.meta'
        if (-not (Test-Path -LiteralPath $expectedMeta -PathType Leaf)) {
            $missingMetas.Add($entry.FullName) | Out-Null
        }

        if (-not $entry.PSIsContainer) {
            $assetFileCount++
            $assetTotalBytes += [long]$entry.Length
            if ($entry.Extension -eq '.bytes') {
                $offlineBytes.Add($entry.FullName) | Out-Null
            }
        }
    }

    if ($orphanMetas.Count -gt 0) {
        throw "Resources 存在孤立 .meta 文件: $($orphanMetas -join '; ')"
    }
    if ($missingMetas.Count -gt 0) {
        throw "Resources 存在缺失 .meta 的资产或目录: $($missingMetas -join '; ')"
    }
    if ($offlineBytes.Count -gt 0) {
        $msg = "Resources 下仍包含离线烘焙源 .bytes 文件 (将被无条件打进 APK): $($offlineBytes -join '; ')。请运行 tools\ci\Move-UnusedResources.ps1 归档。"
        if ($StrictResources) {
            throw $msg
        }
        Write-Warning $msg
    }

    $sizeMb = [Math]::Round($assetTotalBytes / 1MB, 2)
    Write-Host ("   章节可玩关卡 {0} 个已核对；Resources 共 {1} 个文件 ({2} MB)，.meta 完整。" -f $playableIds.Count, $assetFileCount, $sizeMb)
}

function Invoke-StaticCompile {
    Write-Step '静态编译 (Unity Roslyn)'
    $unity = Resolve-UnityEditor
    $editorRoot = Split-Path -Parent $unity
    $dataRoot = Join-Path $editorRoot 'Data'
    $csc = Join-Path $dataRoot 'DotNetSdkRoslyn\csc.dll'
    if (-not (Test-Path -LiteralPath $csc -PathType Leaf)) {
        Write-Warning "未找到 Roslyn ($csc)，跳过静态编译。"
        return
    }

    $bundledDotnet = Join-Path $dataRoot 'NetCoreRuntime\dotnet.exe'
    $dotnet = if (Test-Path -LiteralPath $bundledDotnet -PathType Leaf) {
        $bundledDotnet
    } else {
        $cmd = Get-Command dotnet -ErrorAction SilentlyContinue
        if ($cmd) { $cmd.Source } else { $null }
    }
    if (-not $dotnet) {
        Write-Warning '未找到 Unity 内置或系统 dotnet，跳过静态编译。'
        return
    }

    $netstandard = Join-Path $dataRoot 'NetStandard\ref\2.1.0\netstandard.dll'
    if (-not (Test-Path -LiteralPath $netstandard -PathType Leaf)) { throw "缺少 netstandard 引用: $netstandard" }

    $references = New-Object System.Collections.Generic.List[string]
    $references.Add($netstandard) | Out-Null
    Get-ChildItem -LiteralPath (Join-Path $dataRoot 'Managed\UnityEngine') -Filter '*.dll' |
        ForEach-Object { $references.Add($_.FullName) | Out-Null }

    foreach ($optional in 'UnityEngine.UI.dll', 'Unity.InputSystem.dll') {
        $candidate = Join-Path $scriptAssemblies $optional
        if (Test-Path -LiteralPath $candidate -PathType Leaf) { $references.Add($candidate) | Out-Null }
    }

    $domains = @(
        @{ Name = 'Core';              Path = 'Assets\_Game\Core';             Refs = @() },
        @{ Name = 'Runtime';           Path = 'Assets\_Game\Runtime';          Refs = @() },
        @{ Name = 'Content';           Path = 'Assets\_Game\Content';          Refs = @('Core') },
        @{ Name = 'Battle';            Path = 'Assets\_Game\Battle';           Refs = @('Core', 'Content') },
        @{ Name = 'Meta';              Path = 'Assets\_Game\Meta';             Refs = @('Core', 'Content') },
        @{ Name = 'Content.Authoring'; Path = 'Assets\_Game\ContentAuthoring'; Refs = @('Core', 'Content') },
        @{ Name = 'Presentation';      Path = 'Assets\_Game\Presentation';     Refs = @('Core', 'Content', 'Battle') },
        @{ Name = 'UI';                Path = 'Assets\_Game\UI';               Refs = @('Core', 'Content', 'Content.Authoring', 'Battle', 'Meta', 'Presentation') }
    )

    $outDirectory = Join-Path $ReportDirectory 'static-compile'
    New-Item -ItemType Directory -Force -Path $outDirectory | Out-Null

    foreach ($domain in $domains) {
        $sourceDirectory = Join-Path $projectPath $domain.Path
        $sources = @(Get-ChildItem -LiteralPath $sourceDirectory -Filter '*.cs' -File | ForEach-Object { $_.FullName })
        if ($sources.Count -eq 0) { continue }

        $assemblyReferences = New-Object System.Collections.Generic.List[string]
        foreach ($reference in $references) { $assemblyReferences.Add($reference) | Out-Null }
        foreach ($dependency in $domain.Refs) {
            $assemblyReferences.Add((Join-Path $outDirectory "ShanhaiTD.$dependency.dll")) | Out-Null
        }

        $output = Join-Path $outDirectory "ShanhaiTD.$($domain.Name).dll"
        $arguments = @($csc, '/nologo', '/target:library', '/langversion:9.0', '/nostdlib+', "/out:$output", '/warn:0') +
            ($assemblyReferences | ForEach-Object { "/reference:$_" }) + $sources

        $result = & $dotnet @arguments 2>&1
        $exitCode = $LASTEXITCODE
        if ($exitCode -ne 0) {
            ($result | Select-Object -Last 40) | ForEach-Object { Write-Host $_ }
            throw "静态编译失败: ShanhaiTD.$($domain.Name) (退出码 $exitCode)"
        }

        Write-Host ("   ShanhaiTD.{0,-17} {1,3} 个源文件" -f $domain.Name, $sources.Count)
    }
}

function Invoke-ContentValidation {
    Write-Step 'Unity 跨字段内容校验 (ContentTools.ValidateLevels)'
    $unity = Resolve-UnityEditor
    New-Item -ItemType Directory -Force -Path $ReportDirectory | Out-Null
    $log = Join-Path $ReportDirectory 'validate-levels-latest.log'
    if (Test-Path -LiteralPath $log -PathType Leaf) {
        Remove-Item -LiteralPath $log -Force
    }

    $arguments = @(
        '-batchmode', '-quit', '-projectPath', $projectPath,
        '-executeMethod', 'ShanhaiTD.Editor.ContentTools.ValidateLevels',
        '-logFile', $log
    )
    $unityExitCode = Invoke-DirectProcess -FilePath $unity -ArgumentList $arguments
    if ($unityExitCode -ne 0) {
        throw "ContentTools.ValidateLevels 校验失败 (退出码 $unityExitCode)，日志: $log"
    }
    if (-not (Test-Path -LiteralPath $log -PathType Leaf)) {
        throw "ContentTools.ValidateLevels 未生成日志文件: $log"
    }
    $logText = Get-Content -LiteralPath $log -Raw -Encoding UTF8
    if ($logText -notmatch '\[Content\]\s+\d+\s+level\(s\)\s+validated,\s+no problems found\.') {
        throw "ContentTools.ValidateLevels 日志未出现通过标记，请检查: $log"
    }
    Write-Host "   跨字段内容校验通过，日志: $log"
}

function Invoke-UnityTests {
    param(
        [Parameter(Mandatory = $true)]
        [ValidateSet('EditMode', 'PlayMode')]
        [string] $TestPlatform
    )

    Write-Step "$TestPlatform 测试"
    $unity = Resolve-UnityEditor
    New-Item -ItemType Directory -Force -Path $ReportDirectory | Out-Null
    $slug = $TestPlatform.ToLowerInvariant()
    $results = Join-Path $ReportDirectory "$slug-latest.xml"
    $log = Join-Path $ReportDirectory "$slug-latest.log"

    if (Test-Path -LiteralPath $results -PathType Leaf) {
        Remove-Item -LiteralPath $results -Force
    }

    # 严禁在此处传入 -quit: Unity 6 下 -runTests 搭配 -quit 会在测试启动前直接退出并返回 0 (假绿)。
    $arguments = @(
        '-batchmode', '-projectPath', $projectPath,
        '-runTests', '-testPlatform', $TestPlatform,
        '-testResults', $results, '-logFile', $log
    )
    $unityExitCode = Invoke-DirectProcess -FilePath $unity -ArgumentList $arguments
    if ($unityExitCode -ne 0) {
        throw "$TestPlatform 测试失败 (退出码 $unityExitCode)，日志: $log"
    }
    if (-not (Test-Path -LiteralPath $results -PathType Leaf)) {
        throw "$TestPlatform 测试进程返回 0，但未产出结果 XML (可能被提前终止)，日志: $log"
    }

    [xml]$xml = Get-Content -LiteralPath $results -Raw -Encoding UTF8
    $run = $xml.'test-run'
    if ($null -eq $run) {
        throw "$TestPlatform 测试报告格式异常 (缺少 test-run 节点): $results"
    }

    $total = [int]$run.total
    $passed = [int]$run.passed
    $failed = [int]$run.failed
    $skipped = [int]$run.skipped
    $inconclusive = [int]$run.inconclusive

    if ($total -le 0) {
        throw "$TestPlatform 测试未执行任何用例 (total=$total)，拒绝判定为通过: $results"
    }
    if ($failed -gt 0) {
        throw "$TestPlatform 存在失败用例 (failed=$failed / total=$total)，报告: $results"
    }

    Write-Host ("   {0} 通过: {1}/{2} (跳过 {3}，未决 {4}) | 报告: {5}" -f $TestPlatform, $passed, $total, $skipped, $inconclusive, $results)
}

function Invoke-AndroidBuild {
    Write-Step 'Android 开发包'
    $unity = Resolve-AndroidCapableUnity
    $log = Join-Path $ReportDirectory 'android-build-latest.log'
    New-Item -ItemType Directory -Force -Path $ReportDirectory | Out-Null
    $arguments = @(
        '-quit', '-batchmode', '-projectPath', $projectPath, '-buildTarget', 'Android',
        '-executeMethod', 'ShanhaiTD.Editor.ProjectBootstrap.BuildAndroidDevelopment',
        '-logFile', $log
    )
    $unityExitCode = Invoke-DirectProcess -FilePath $unity -ArgumentList $arguments
    if ($unityExitCode -ne 0) { throw "Android 构建失败 (退出码 $unityExitCode)，日志: $log" }
    Write-Host "   日志: $log"
}

function Resolve-AndroidCapableUnity {
    $unity = Resolve-UnityEditor
    $playerRoot = Join-Path (Split-Path -Parent $unity) 'Data\PlaybackEngines\AndroidPlayer'
    if (-not (Test-Path -LiteralPath $playerRoot -PathType Container)) {
        throw "该 Unity 未安装 Android 播放器模块: $playerRoot"
    }
    return $unity
}

Test-Manifest
Test-VersionIdentity
Test-ProcessWaitIsolation
Test-ContentAndResources
Invoke-StaticCompile

if ($ValidateContent) { Invoke-ContentValidation }
if ($RunEditModeTests) { Invoke-UnityTests -TestPlatform 'EditMode' }
if ($RunPlayModeTests) { Invoke-UnityTests -TestPlatform 'PlayMode' }
if ($BuildAndroid) { Invoke-AndroidBuild }

Write-Host ''
Write-Host '全部校验通过。' -ForegroundColor Green
