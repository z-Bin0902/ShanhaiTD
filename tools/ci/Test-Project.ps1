#Requires -Version 5.1
<#
.SYNOPSIS
    本地校验入口：静态编译 + 可选的 Unity 测试与出包。

.DESCRIPTION
    这个脚本取代「文档里写了但不存在」的 CI：
      1. 校验 Packages/manifest.json 可解析，且不引用已移除的包；
      2. 用 Unity 自带的 Roslyn 编译器，对运行时代码做一次不启动编辑器的静态编译；
      3. 可选：以 -batchmode 跑 EditMode 测试；
      4. 可选：以 -executeMethod 走一次 Android 开发包构建。

    所有路径都从脚本位置推导，不再写死 E:\War_With_Nan 或 Unity 安装盘符。
    Unity 路径解析顺序：-UnityPath 参数 > 环境变量 UNITY_EDITOR > Hub 默认位置的 6000.3.21f1。

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File tools\ci\Test-Project.ps1

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File tools\ci\Test-Project.ps1 -RunEditModeTests

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File tools\ci\Test-Project.ps1 -BuildAndroid
#>
[CmdletBinding()]
param(
    [string] $UnityPath,
    [switch] $RunEditModeTests,
    [switch] $BuildAndroid,
    [string] $ReportDirectory
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$workspaceRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..')).TrimEnd('\')
$projectPath = Join-Path $workspaceRoot 'game'
$manifestPath = Join-Path $projectPath 'Packages\manifest.json'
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

function Resolve-UnityEditor {
    if ($UnityPath) {
        if (Test-Path -LiteralPath $UnityPath -PathType Leaf) { return $UnityPath }
        throw "指定的 Unity 可执行文件不存在：$UnityPath"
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

    $manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
    $names = @($manifest.dependencies.PSObject.Properties.Name)
    if ($names.Count -eq 0) { throw 'manifest.json 没有任何依赖。' }

    $violations = @($names | Where-Object { $RemovedPackages -contains $_ })
    if ($violations.Count -gt 0) {
        throw "manifest.json 仍包含已决定移除的包：$($violations -join ', ')"
    }

    foreach ($required in @('com.unity.render-pipelines.universal', 'com.unity.ugui', 'com.unity.inputsystem', 'com.unity.test-framework')) {
        if (-not ($names -contains $required)) { throw "manifest.json 缺少必需包：$required" }
    }

    Write-Host ("   {0} 个依赖，未包含已移除包。" -f $names.Count)
}

function Invoke-StaticCompile {
    Write-Step '静态编译（Unity Roslyn）'
    $unity = Resolve-UnityEditor
    $editorRoot = Split-Path -Parent $unity
    $dataRoot = Join-Path $editorRoot 'Data'
    $csc = Join-Path $dataRoot 'DotNetSdkRoslyn\csc.dll'
    if (-not (Test-Path -LiteralPath $csc -PathType Leaf)) {
        Write-Warning "未找到 Roslyn（$csc），跳过静态编译。"
        return
    }

    $dotnet = (Get-Command dotnet -ErrorAction SilentlyContinue).Source
    if (-not $dotnet) {
        Write-Warning '未找到 dotnet，跳过静态编译。'
        return
    }

    $netstandard = Join-Path $dataRoot 'NetStandard\ref\2.1.0\netstandard.dll'
    if (-not (Test-Path -LiteralPath $netstandard -PathType Leaf)) { throw "缺少 netstandard 引用：$netstandard" }

    $references = New-Object System.Collections.Generic.List[string]
    $references.Add($netstandard) | Out-Null
    Get-ChildItem -LiteralPath (Join-Path $dataRoot 'Managed\UnityEngine') -Filter '*.dll' |
        ForEach-Object { $references.Add($_.FullName) | Out-Null }

    foreach ($optional in 'UnityEngine.UI.dll', 'Unity.InputSystem.dll') {
        $candidate = Join-Path $scriptAssemblies $optional
        if (Test-Path -LiteralPath $candidate -PathType Leaf) { $references.Add($candidate) | Out-Null }
    }

    $domains = @(
        @{ Name = 'Core';        Path = 'Assets\_Game\Core';        Refs = @() },
        @{ Name = 'Content';     Path = 'Assets\_Game\Content';     Refs = @('Core') },
        @{ Name = 'Battle';      Path = 'Assets\_Game\Battle';      Refs = @('Core', 'Content') },
        @{ Name = 'Meta';        Path = 'Assets\_Game\Meta';        Refs = @('Core', 'Content') },
        @{ Name = 'Content.Authoring'; Path = 'Assets\_Game\ContentAuthoring'; Refs = @('Core', 'Content') },
        @{ Name = 'Presentation';Path = 'Assets\_Game\Presentation';Refs = @('Core', 'Content', 'Battle') },
        @{ Name = 'UI';          Path = 'Assets\_Game\UI';          Refs = @('Core', 'Content', 'Content.Authoring', 'Battle', 'Meta', 'Presentation') }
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
            throw "静态编译失败：ShanhaiTD.$($domain.Name)（退出码 $exitCode）"
        }

        Write-Host ("   ShanhaiTD.{0,-13} {1,3} 个源文件" -f $domain.Name, $sources.Count)
    }
}

function Invoke-EditModeTests {
    Write-Step 'EditMode 测试'
    $unity = Resolve-UnityEditor
    New-Item -ItemType Directory -Force -Path $ReportDirectory | Out-Null
    $results = Join-Path $ReportDirectory 'editmode-latest.xml'
    $log = Join-Path $ReportDirectory 'editmode-latest.log'
    $arguments = @(
        '-quit', '-batchmode', '-projectPath', $projectPath,
        '-runTests', '-testPlatform', 'EditMode',
        '-testResults', $results, '-logFile', $log
    )
    $process = Start-Process -FilePath $unity -ArgumentList $arguments -Wait -PassThru
    if ($process.ExitCode -ne 0) { throw "EditMode 测试失败（退出码 $($process.ExitCode)），日志：$log" }
    Write-Host "   报告：$results"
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
    $process = Start-Process -FilePath $unity -ArgumentList $arguments -Wait -PassThru
    if ($process.ExitCode -ne 0) { throw "Android 构建失败（退出码 $($process.ExitCode)），日志：$log" }
    Write-Host "   日志：$log"
}

function Resolve-AndroidCapableUnity {
    $unity = Resolve-UnityEditor
    $playerRoot = Join-Path (Split-Path -Parent $unity) 'Data\PlaybackEngines\AndroidPlayer'
    if (-not (Test-Path -LiteralPath $playerRoot -PathType Container)) {
        throw "该 Unity 未安装 Android 播放器模块：$playerRoot"
    }
    return $unity
}

Test-Manifest
Invoke-StaticCompile

if ($RunEditModeTests) { Invoke-EditModeTests }
if ($BuildAndroid) { Invoke-AndroidBuild }

Write-Host ''
Write-Host '全部校验通过。' -ForegroundColor Green
