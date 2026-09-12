#Requires -Version 5.1

Set-StrictMode -Version Latest

function Get-WorkspaceSourceState {
    param(
        [Parameter(Mandatory = $true)]
        [string] $WorkspaceRoot
    )

    $resolvedRoot = [System.IO.Path]::GetFullPath($WorkspaceRoot).TrimEnd('\')
    $gitOutput = @(& git -C $resolvedRoot rev-parse --verify HEAD 2>&1 | ForEach-Object { [string]$_ })
    if ($LASTEXITCODE -ne 0) {
        throw "无法读取 Git 提交：$(@($gitOutput) -join ' ')"
    }
    $commit = (@($gitOutput) -join '').Trim()
    if ($commit -notmatch '^[0-9a-fA-F]{40}$') {
        throw "Git 提交格式异常：$commit"
    }

    $statusLines = @(
        & git -C $resolvedRoot -c core.quotepath=false status `
            --porcelain=v1 --untracked-files=all 2>&1 |
            ForEach-Object { [string]$_ }
    )
    if ($LASTEXITCODE -ne 0) {
        throw "无法读取 Git 工作树状态：$(@($statusLines) -join ' ')"
    }

    $pathLines = @(
        & git -C $resolvedRoot -c core.quotepath=false ls-files `
            --cached --others --exclude-standard 2>&1 |
            ForEach-Object { [string]$_ }
    )
    if ($LASTEXITCODE -ne 0) {
        throw "无法枚举构建源码：$(@($pathLines) -join ' ')"
    }

    $paths = @($pathLines | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
    [Array]::Sort($paths, [System.StringComparer]::Ordinal)

    $fingerprintLines = New-Object 'System.Collections.Generic.List[string]'
    foreach ($relativePath in $paths) {
        $normalizedRelativePath = $relativePath.Replace('\', '/')
        $fullPath = [System.IO.Path]::GetFullPath(
            (Join-Path $resolvedRoot $relativePath)
        )
        $requiredPrefix = $resolvedRoot + [System.IO.Path]::DirectorySeparatorChar
        if (-not $fullPath.StartsWith(
                $requiredPrefix,
                [System.StringComparison]::OrdinalIgnoreCase)) {
            throw "Git 返回了工作区外路径：$relativePath"
        }

        if (Test-Path -LiteralPath $fullPath -PathType Leaf) {
            $fileHash = (Get-FileHash -LiteralPath $fullPath -Algorithm SHA256).Hash.ToUpperInvariant()
            $fingerprintLines.Add("$normalizedRelativePath`t$fileHash")
        } else {
            $fingerprintLines.Add("$normalizedRelativePath`tMISSING")
        }
    }

    $fingerprintText = @($fingerprintLines) -join "`n"
    $sha256 = [System.Security.Cryptography.SHA256]::Create()
    try {
        $fingerprintBytes = [System.Text.Encoding]::UTF8.GetBytes($fingerprintText)
        $fingerprintHashBytes = $sha256.ComputeHash($fingerprintBytes)
    } finally {
        $sha256.Dispose()
    }
    $fingerprint = ([System.BitConverter]::ToString($fingerprintHashBytes)).Replace('-', '')

    return [pscustomobject]@{
        Commit = $commit.ToLowerInvariant()
        Dirty = ($statusLines.Count -gt 0)
        FingerprintSha256 = $fingerprint
        FileCount = $paths.Count
    }
}

function Write-AtomicJsonFile {
    param(
        [Parameter(Mandatory = $true)]
        [string] $Path,

        [Parameter(Mandatory = $true)]
        [object] $Value
    )

    $fullPath = [System.IO.Path]::GetFullPath($Path)
    $directory = [System.IO.Path]::GetDirectoryName($fullPath)
    if ([string]::IsNullOrWhiteSpace($directory)) {
        throw "JSON 目标路径无效：$Path"
    }
    [System.IO.Directory]::CreateDirectory($directory)

    $temporaryPath = Join-Path $directory (
        '.{0}.{1}.tmp' -f [System.IO.Path]::GetFileName($fullPath), [Guid]::NewGuid().ToString('N')
    )
    try {
        $json = $Value | ConvertTo-Json -Depth 8
        Set-Content -LiteralPath $temporaryPath -Value $json -Encoding UTF8
        Move-Item -LiteralPath $temporaryPath -Destination $fullPath -Force
    } finally {
        if (Test-Path -LiteralPath $temporaryPath -PathType Leaf) {
            Remove-Item -LiteralPath $temporaryPath -Force -ErrorAction SilentlyContinue
        }
    }
}
