#Requires -Version 7.0
[CmdletBinding()]
param([string] $StartAt = 'ShanhaiTD.Core')

$ErrorActionPreference = 'Stop'
$workspace = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$project = Join-Path $workspace 'game'
$output = Join-Path $workspace 'artifacts/test-results/m0-static'
$editorData = 'C:/Program Files/Unity/Hub/Editor/6000.3.21f1/Editor/Data'
$runtime = Join-Path $editorData 'NetCoreRuntime/dotnet.exe'
$compiler = Join-Path $editorData 'DotNetSdkRoslyn/csc.dll'
$cache = Join-Path $project 'Library/Bee/artifacts/1300b0aE.dag'

# This checks current C# using the locally generated Unity reference lists. It does
# not run the Unity importer, lifecycle, renderer or Test Runner, and is not a build.
$assemblies = [ordered]@{
    'ShanhaiTD.Core' = 'Core'
    'ShanhaiTD.Content' = 'Content'
    'ShanhaiTD.Battle' = 'Battle'
    'ShanhaiTD.Meta' = 'Meta'
    'ShanhaiTD.Presentation' = 'Presentation'
    'ShanhaiTD.UI' = 'UI'
    'ShanhaiTD.Runtime' = 'Runtime'
    'ShanhaiTD.Editor' = 'Editor'
    'ShanhaiTD.Foundation.EditModeTests' = 'Tests/EditMode'
    'ShanhaiTD.PlayModeTests' = 'Tests/PlayMode'
}
[IO.Directory]::CreateDirectory($output) | Out-Null
Push-Location $project
try {
    $started = $false
    foreach ($entry in $assemblies.GetEnumerator()) {
        if ($entry.Key -eq $StartAt) { $started = $true }
        if (!$started) { continue }
        $response = Join-Path $cache ($entry.Key + '.rsp')
        if (!(Test-Path -LiteralPath $response)) { throw "Missing Unity reference list: $response" }
        $arguments = [Collections.Generic.List[string]]::new()
        foreach ($line in Get-Content -LiteralPath $response) {
            if ($line -match '^-(out|refout):' -or $line -match '^"Assets/.*\.cs"$') { continue }
            $updated = $line
            if ($line -match '^-r:".*[/\\](ShanhaiTD\.[^/\\"]+?)(?:\.ref)?\.dll"$') {
                $dependency = $Matches[1] -replace '\.ref$', ''
                $dependencyPath = Join-Path $output ($dependency + '.dll')
                if (!(Test-Path -LiteralPath $dependencyPath)) { throw "Dependency not compiled: $dependency" }
                $updated = '-r:"' + $dependencyPath.Replace('\', '/') + '"'
            }
            $arguments.Add($updated)
        }
        $arguments.Add('-out:"' + (Join-Path $output ($entry.Key + '.dll')).Replace('\', '/') + '"')
        foreach ($source in Get-ChildItem -LiteralPath (Join-Path $project ('Assets/_Game/' + $entry.Value)) -Filter '*.cs' -Recurse) {
            $arguments.Add('"' + $source.FullName.Replace('\', '/') + '"')
        }
        $responseOutput = Join-Path $output ($entry.Key + '.rsp')
        Set-Content -LiteralPath $responseOutput -Value $arguments -Encoding utf8
        & $runtime $compiler ('@' + $responseOutput)
        if ($LASTEXITCODE -ne 0) { throw "Static C# compile failed: $($entry.Key)" }
        Write-Output "Compiled current source: $($entry.Key)"
    }
} finally { Pop-Location }
