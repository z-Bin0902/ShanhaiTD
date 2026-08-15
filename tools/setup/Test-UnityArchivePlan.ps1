[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $ArchivePath,

    [Parameter(Mandatory = $true)]
    [string] $ComponentId,

    [string] $ManifestPath = '',

    [string] $InstallScriptPath = '',

    [switch] $AsJson
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$scriptDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
if ([string]::IsNullOrWhiteSpace($ManifestPath)) {
    $ManifestPath = Join-Path $scriptDirectory 'unity-6000.3.21f1-windows-x64.json'
}
if ([string]::IsNullOrWhiteSpace($InstallScriptPath)) {
    $InstallScriptPath = Join-Path $scriptDirectory 'Install-UnityAndroidModules.ps1'
}

foreach ($requiredPath in @($ArchivePath, $ManifestPath, $InstallScriptPath)) {
    if (-not (Test-Path -LiteralPath $requiredPath -PathType Leaf)) {
        throw "Required preflight input is missing: $requiredPath"
    }
}

$manifest = Get-Content -LiteralPath $ManifestPath -Raw | ConvertFrom-Json
$component = @($manifest.components | Where-Object { [string]$_.id -eq $ComponentId })
if ($component.Count -ne 1) {
    throw "Manifest must contain exactly one component '$ComponentId'."
}
$component = $component[0]

$archiveItem = Get-Item -LiteralPath $ArchivePath -Force
if (($archiveItem.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
    throw "Archive must not be a reparse point: $ArchivePath"
}
if ([long]$archiveItem.Length -ne [long]$component.size) {
    throw "Archive size mismatch for ${ComponentId}: expected $($component.size), got $($archiveItem.Length)."
}

$hashAlgorithm = [string]$component.hashAlgorithm
if ($hashAlgorithm -eq 'None') {
    throw "Archive preflight requires a pinned hash for $ComponentId."
}
$expectedHash = (([string]$component.hash) -replace '[^0-9A-Fa-f]', '').ToUpperInvariant()
$actualHash = (Get-FileHash -LiteralPath $archiveItem.FullName -Algorithm $hashAlgorithm).Hash
if ($actualHash -ne $expectedHash) {
    throw "Archive hash mismatch for ${ComponentId}: expected $expectedHash, got $actualHash."
}

$tokens = $null
$parseErrors = $null
$installAst = [System.Management.Automation.Language.Parser]::ParseFile(
    $InstallScriptPath,
    [ref]$tokens,
    [ref]$parseErrors
)
if ($parseErrors.Count -ne 0) {
    throw "Install script has $($parseErrors.Count) parse error(s)."
}

$limitAssignments = @($installAst.FindAll({
    param($node)
    $node -is [System.Management.Automation.Language.AssignmentStatementAst] -and
        $node.Left.Extent.Text -eq '$ExpandedSizeLimits'
}, $true))
if ($limitAssignments.Count -ne 1) {
    throw 'Could not load the unique $ExpandedSizeLimits policy from the install script.'
}
Invoke-Expression $limitAssignments[0].Extent.Text

$requiredFunctions = @(
    'Get-ZipMetadata',
    'Assert-ArchiveHasFile',
    'Assert-SingleArchiveRoot',
    'Get-ArchiveInstallPlan'
)
foreach ($functionName in $requiredFunctions) {
    $definitions = @($installAst.FindAll({
        param($node)
        $node -is [System.Management.Automation.Language.FunctionDefinitionAst] -and
            $node.Name -eq $functionName
    }, $true))
    if ($definitions.Count -ne 1) {
        throw "Could not load the unique function '$functionName' from the install script."
    }
    Invoke-Expression $definitions[0].Extent.Text
}

$records = @(Get-ZipMetadata -ArchivePath $archiveItem.FullName -ComponentId $ComponentId)
$plan = Get-ArchiveInstallPlan -ComponentId $ComponentId -Records $records
$files = @($records | Where-Object { -not $_.IsDirectory })
$roots = @($records | ForEach-Object { $_.Top } | Sort-Object -Unique)

$result = [pscustomobject]@{
    ComponentId = $ComponentId
    ArchivePath = $archiveItem.FullName
    Size = [long]$archiveItem.Length
    HashAlgorithm = $hashAlgorithm
    Hash = $actualHash
    Entries = $records.Count
    Files = $files.Count
    ExpandedBytes = [long](($files | Measure-Object -Property Length -Sum).Sum)
    Roots = $roots
    IsMarker = [bool]$plan.IsMarker
    Prefix = [string]$plan.Prefix
    Target = [string]$plan.Target
}

if ($AsJson) {
    $result | ConvertTo-Json -Depth 5
} else {
    $result
}
