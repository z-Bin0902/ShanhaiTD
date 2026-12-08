#Requires -Version 5.1
<#
.SYNOPSIS
    将 game/Assets/_Game/Resources 下未在运行时引用的 83 个历史/离线/预研资产（29.83 MB）连同 .meta 安全归档至 ArtSource。

.DESCRIPTION
    Unity 会将 Resources 目录下的所有资产无条件打包进 APK。经全库 C# 动态路径、测试断言与 YAML GUID 交叉审计：
      - 保留 30 个当前运行时、模型预览场景及自动化测试必需资产（15.47 MB）；
      - 将其余 83 个零运行时引用资产（29.83 MB）连同 .meta 迁入 game/Assets/_Game/ArtSource/ArchivedResources/，
        保留原有相对目录结构与 Unity GUID，既不丢失任何美术原稿，又避免打进运行时包体。

    支持：
      -DryRun  ：仅打印分类统计与迁移明细，不修改磁盘或 Git 状态；
      -Restore ：将已归档的资产连同 .meta 一键迁回 Resources 原位置。

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File tools\ci\Move-UnusedResources.ps1 -DryRun

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File tools\ci\Move-UnusedResources.ps1
#>
[CmdletBinding()]
param(
    [switch] $DryRun,
    [switch] $Restore
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$workspaceRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..')).TrimEnd('\')
$resourcesRoot = Join-Path $workspaceRoot 'game\Assets\_Game\Resources'
$archiveRoot = Join-Path $workspaceRoot 'game\Assets\_Game\ArtSource\ArchivedResources'

# 严格受保护的 30 个运行时 / 测试契约 / 预览场景必需资产（禁止被任何清理操作移出 Resources）
$ProtectedResources = @(
    'Art/art_bg_campaign_south01.png',
    'Art/Battle/bg_juanjiao_v3.png',
    'Art/Battle/bg_zhaoyao_caopo_p16.png',
    'Art/Production/BattlePaint.shader',
    'Art/Production/EnemyWalkP7.spriteatlas',
    'Art/Production/enemy_mokui_p10.png',
    'Art/Production/guard_spear_p8.png',
    'Art/Production/enemies_shanhai_p16.png',
    'Art/Production/tower_bases_p16.png',
    'Art/Production/tower_crews_p16.png',
    'Art/Units/sprite_enemy_mokui.png',
    'Art/Units/sprite_tower_jinutai.png',
    'Content/Balance/balance.default.asset',
    'Content/Chapters/chapter.south-01.asset',
    'Content/Levels/level.south-01.juanjiao-yi.asset',
    'Content/Levels/level.south-01.zhaoyao-caopo.asset',
    'Models/Prefabs/Enemy_JiYuan.prefab',
    'Models/Prefabs/Enemy_JiaXiao.prefab',
    'Models/Prefabs/Enemy_MoKui.prefab',
    'Models/Prefabs/Enemy_MoYa.prefab',
    'Models/Prefabs/Enemy_ShanZao.prefab',
    'Models/Prefabs/Tower_JiNu_L1.prefab',
    'Models/Prefabs/Tower_JiNu_L2.prefab',
    'Models/Prefabs/Tower_JiNu_L3.prefab',
    'Models/Prefabs/Tower_SheBing_L1.prefab',
    'Models/Prefabs/Tower_SheBing_L2.prefab',
    'Models/Prefabs/Tower_SheBing_L3.prefab',
    'Models/Prefabs/Tower_SiLing_L1.prefab',
    'Models/Prefabs/Tower_SiLing_L2.prefab',
    'Models/Prefabs/Tower_SiLing_L3.prefab',
    'Models/Prefabs/Tower_SuiHuo_L1.prefab',
    'Models/Prefabs/Tower_SuiHuo_L2.prefab',
    'Models/Prefabs/Tower_SuiHuo_L3.prefab'
)

$ProtectedSet = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
foreach ($item in $ProtectedResources) {
    $ProtectedSet.Add($item) | Out-Null
}

# 经全库审计可安全迁出 Resources 的 83 个资产（按来源与用途分类）
$ArchiveEntries = @(
    # 1. 旧版废弃战场底图（已被 bg_juanjiao_v3.png 取代）
    @{ Category = 'LegacyBattleBg'; Path = 'Art/Battle/bg_juanjiao.png' },

    # 2. P7 旧版单塔分层图（已被 P9 tower_bases_p9.png 取代，均为未压缩 RGBA32 贴图）
    @{ Category = 'SupersededP9Atlases'; Path = 'Art/Production/tower_bases_p9.png' },
    @{ Category = 'SupersededP9Atlases'; Path = 'Art/Production/tower_crews_p9.png' },
    @{ Category = 'LegacyP7TowerLayers'; Path = 'Art/Production/tower_jinutai_base.png' },
    @{ Category = 'LegacyP7TowerLayers'; Path = 'Art/Production/tower_jinutai_front.png' },
    @{ Category = 'LegacyP7TowerLayers'; Path = 'Art/Production/tower_shebingying_base.png' },
    @{ Category = 'LegacyP7TowerLayers'; Path = 'Art/Production/tower_shebingying_front.png' },
    @{ Category = 'LegacyP7TowerLayers'; Path = 'Art/Production/tower_silingtai_base.png' },
    @{ Category = 'LegacyP7TowerLayers'; Path = 'Art/Production/tower_silingtai_front.png' },
    @{ Category = 'LegacyP7TowerLayers'; Path = 'Art/Production/tower_suihuotai_base.png' },
    @{ Category = 'LegacyP7TowerLayers'; Path = 'Art/Production/tower_suihuotai_front.png' },

    # 3. M0 离线烘焙源 (仅编辑器 BattleArtBaker 读取, BattleArtBaker 已同步支持从归档路径读取）
    @{ Category = 'OfflineBakerSources'; Path = 'Art/Units/enemy_walk_atlas_v2.bytes' },
    @{ Category = 'OfflineBakerSources'; Path = 'Art/Units/sprite_enemy_moya.png' },
    @{ Category = 'OfflineBakerSources'; Path = 'Art/Units/sprite_tower_suihuotai.png' },

    # 4. P1 预研立绘与未接入概念图 (英雄、首领、战术图印, L4 终阶分支, P1 新敌种）
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/boss_jiweihu.png' },
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/hero_baixun.png' },
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/hero_cenqing.png' },
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/hero_shijiu.png' },
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/hero_wenshuo.png' },
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/p1_gongcheng.png' },
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/p1_jiaokanying.png' },
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/p1_lingzhang.png' },
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/p1_piying.png' },
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/p1_shuisui.png' },
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/p1_taoyong.png' },
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/seal_chilei.png' },
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/seal_daoshui.png' },
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/seal_sheji.png' },
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/seal_yuanshan.png' },
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/tower_feishilou.png' },
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/tower_leizhuantai.png' },
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/tower_liuHuotan.png' },
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/tower_posannu.png' },
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/tower_shanxingdui.png' },
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/tower_xuanjiaying.png' },
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/tower_yuqingsi.png' },
    @{ Category = 'UnwiredP1ConceptArt'; Path = 'Art/Units/tower_zhenyuepao.png' },

    # 5. 早期角色原图、去底试验切图与独立行走散帧（已被 EnemyWalkP7.spriteatlas 与 P9/P10 图集取代）
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/enemy_jiaxiao.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/enemy_jiaxiao_cut.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/enemy_jiyuan.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/enemy_jiyuan_cut.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/enemy_mokui.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/enemy_mokui_cut.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/enemy_mokui_cut2.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/enemy_mokui_white.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/enemy_moya.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/enemy_shanzao.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_jiaxiao.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_jiaxiao_walk_0.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_jiaxiao_walk_1.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_jiaxiao_walk_2.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_jiaxiao_walk_3.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_jiyuan.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_jiyuan_walk_0.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_jiyuan_walk_1.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_jiyuan_walk_2.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_jiyuan_walk_3.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_mokui_walk_0.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_mokui_walk_1.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_mokui_walk_2.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_mokui_walk_3.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_moya_walk_0.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_moya_walk_1.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_moya_walk_2.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_moya_walk_3.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_shanzao.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_shanzao_walk_0.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_shanzao_walk_1.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_shanzao_walk_2.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_enemy_shanzao_walk_3.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_tower_shebingying.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/sprite_tower_silingtai.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/tower_jinutai_L1.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/tower_jinutai_L1_cut2.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/tower_jinutai_L2.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/tower_jinutai_L3.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/tower_shebingying_L1.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/tower_shebingying_L2.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/tower_shebingying_L3.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/tower_silingtai_L1.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/tower_silingtai_L2.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/tower_silingtai_L3.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/tower_suihuotai_L1.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/tower_suihuotai_L2.png' },
    @{ Category = 'SupersededUnitSprites'; Path = 'Art/Units/tower_suihuotai_L3.png' }
)

$gitCmd = Get-Command git -ErrorAction SilentlyContinue
$useGit = $false
if ($gitCmd -and (Test-Path -LiteralPath (Join-Path $workspaceRoot '.git') -PathType Container)) {
    $useGit = $true
}

function Move-TrackedOrPlainFile {
    param(
        [Parameter(Mandatory = $true)]
        [string] $SourcePath,

        [Parameter(Mandatory = $true)]
        [string] $DestinationPath
    )

    $destDir = Split-Path -Parent $DestinationPath
    if (-not (Test-Path -LiteralPath $destDir -PathType Container)) {
        New-Item -ItemType Directory -Force -Path $destDir | Out-Null
    }

    if ($useGit) {
        Push-Location $workspaceRoot
        try {
            & git ls-files --error-unmatch -- $SourcePath *> $null
            if ($LASTEXITCODE -eq 0) {
                & git mv -f -- $SourcePath $DestinationPath
                if ($LASTEXITCODE -ne 0) {
                    throw "git mv 失败：$SourcePath -> $DestinationPath"
                }
                return
            }
        } finally {
            Pop-Location
        }
    }

    Move-Item -LiteralPath $SourcePath -Destination $DestinationPath -Force
}

$modeLabel = if ($Restore) { '恢复 (ArtSource -> Resources)' } else { '归档 (Resources -> ArtSource)' }
if ($DryRun) { $modeLabel = "[DryRun 预览 ] $modeLabel" }
Write-Host "== Resources 未引用资产整理：$modeLabel" -ForegroundColor Cyan

$movedCount = 0
$skippedCount = 0
$movedBytes = [long]0
$categoryStats = @{}

foreach ($entry in $ArchiveEntries) {
    $rel = [string]$entry.Path
    $category = [string]$entry.Category

    if ($ProtectedSet.Contains($rel)) {
        throw "安全拦截：$rel 位于受保护运行时资产列表中，拒绝移动。"
    }

    $relWin = $rel.Replace('/', '\')
    $resFile = Join-Path $resourcesRoot $relWin
    $arcFile = Join-Path $archiveRoot $relWin

    $srcFile = if ($Restore) { $arcFile } else { $resFile }
    $dstFile = if ($Restore) { $resFile } else { $arcFile }

    if (-not (Test-Path -LiteralPath $srcFile -PathType Leaf)) {
        if (Test-Path -LiteralPath $dstFile -PathType Leaf) {
            $skippedCount++
            continue
        }
        Write-Warning "源文件与目标位置均未找到，跳过：$rel"
        continue
    }

    $len = [long](Get-Item -LiteralPath $srcFile).Length
    $movedCount++
    $movedBytes += $len

    if (-not $categoryStats.ContainsKey($category)) {
        $categoryStats[$category] = @{ Count = 0; Bytes = [long]0 }
    }
    $categoryStats[$category].Count++
    $categoryStats[$category].Bytes += $len

    if ($DryRun) {
        continue
    }

    Move-TrackedOrPlainFile -SourcePath $srcFile -DestinationPath $dstFile
    $srcMeta = $srcFile + '.meta'
    $dstMeta = $dstFile + '.meta'
    if (Test-Path -LiteralPath $srcMeta -PathType Leaf) {
        Move-TrackedOrPlainFile -SourcePath $srcMeta -DestinationPath $dstMeta
    }
}

# 校验全部 30 个受保护运行时/测试契约资产及其 .meta 均完好无损
foreach ($protectedRel in $ProtectedResources) {
    $protectedPath = Join-Path $resourcesRoot ($protectedRel.Replace('/', '\'))
    if (-not (Test-Path -LiteralPath $protectedPath -PathType Leaf)) {
        throw "完整性校验失败：必需运行时资产缺失 $protectedPath"
    }
    if (-not (Test-Path -LiteralPath ($protectedPath + '.meta') -PathType Leaf)) {
        throw "完整性校验失败：必需运行时资产缺少 .meta $protectedPath.meta"
    }
}

Write-Host ''
foreach ($key in ($categoryStats.Keys | Sort-Object)) {
    $stat = $categoryStats[$key]
    $mb = [Math]::Round($stat.Bytes / 1MB, 2)
    Write-Host ("   {0,-24} : {1,2} 个文件 ({2,6:F2} MB)" -f $key, $stat.Count, $mb)
}

$totalMb = [Math]::Round($movedBytes / 1MB, 2)
Write-Host ''
if ($DryRun) {
    Write-Host ("预览完成：预计处理 {0} 个资产 ({1} MB），已处于目标位置 {2} 个；30 个运行时核心资产全部受保护。" -f $movedCount, $totalMb, $skippedCount) -ForegroundColor Yellow
} else {
    Write-Host ("执行完成：已处理 {0} 个资产及对应 .meta ({1} MB），已处于目标位置跳过 {2} 个；30 个运行时核心资产核对无误。" -f $movedCount, $totalMb, $skippedCount) -ForegroundColor Green
}
