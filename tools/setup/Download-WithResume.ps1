[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $Uri,

    [Parameter(Mandatory = $true)]
    [string] $Destination,

    [Parameter(Mandatory = $true)]
    [ValidateRange(1, [long]::MaxValue)]
    [long] $ExpectedSize,

    [ValidateRange(1, 16)]
    [int] $Connections = 8,

    [string] $Proxy = 'http://127.0.0.1:10808',

    [ValidateSet('None', 'MD5', 'SHA1', 'SHA256', 'SHA384')]
    [string] $HashAlgorithm = 'None',

    [string] $ExpectedHash = '',

    [switch] $KeepParts
)

$ErrorActionPreference = 'Stop'

function Get-NormalizedHash {
    param([string] $Value)

    return ($Value -replace '[^0-9A-Fa-f]', '').ToUpperInvariant()
}

function Assert-DestinationIsSafe {
    param([string] $Path)

    if (-not [System.IO.Path]::IsPathRooted($Path)) {
        throw 'Destination must be an absolute path.'
    }

    $fullPath = [System.IO.Path]::GetFullPath($Path)
    $rootPath = [System.IO.Path]::GetPathRoot($fullPath)
    if ($fullPath -eq $rootPath -or [string]::IsNullOrWhiteSpace([System.IO.Path]::GetFileName($fullPath))) {
        throw 'Destination must name a file, not a drive or directory root.'
    }

    return $fullPath
}

function Test-CompletedFile {
    param(
        [string] $Path,
        [long] $Size,
        [string] $Algorithm,
        [string] $Hash
    )

    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        return $false
    }

    if ((Get-Item -LiteralPath $Path).Length -ne $Size) {
        return $false
    }

    if ($Algorithm -eq 'None') {
        return $true
    }

    if ([string]::IsNullOrWhiteSpace($Hash)) {
        throw "ExpectedHash is required when HashAlgorithm is $Algorithm."
    }

    $actualHash = (Get-FileHash -LiteralPath $Path -Algorithm $Algorithm).Hash
    return $actualHash -eq (Get-NormalizedHash $Hash)
}

function Move-FailedDownloadArtifacts {
    param(
        [string] $FinalPath,
        [string] $Reason
    )

    $finalFullPath = [System.IO.Path]::GetFullPath($FinalPath)
    $parentPath = [System.IO.Path]::GetDirectoryName($finalFullPath)
    $parentPrefix = $parentPath.TrimEnd('\') + '\'
    $leafName = [System.IO.Path]::GetFileName($finalFullPath)
    $timestamp = [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ')
    $suffix = [Guid]::NewGuid().ToString('N').Substring(0, 8)
    $quarantinePath = Join-Path $parentPath "$leafName.rejected.$timestamp.$suffix"
    New-Item -ItemType Directory -Path $quarantinePath | Out-Null

    $artifactPaths = New-Object 'System.Collections.Generic.List[string]'
    for ($partIndex = 0; $partIndex -lt 16; $partIndex++) {
        $partPath = "$finalFullPath.part.$('{0:D2}' -f $partIndex)"
        foreach ($suffixPath in @(
            '',
            '.curl-error.log',
            '.next',
            '.next.headers',
            '.next.state.json',
            '.next.state.json.tmp',
            '.next.legacy-probe',
            '.next.legacy-probe.headers',
            '.next.legacy-probe.curl-error.log'
        )) {
            $artifactPaths.Add("$partPath$suffixPath")
        }
    }
    $artifactPaths.Add("$finalFullPath.assembling")

    $movedArtifacts = New-Object 'System.Collections.Generic.List[string]'
    foreach ($artifactPath in $artifactPaths) {
        $artifactFullPath = [System.IO.Path]::GetFullPath($artifactPath)
        if (-not $artifactFullPath.StartsWith($parentPrefix, [System.StringComparison]::OrdinalIgnoreCase) -or
            $artifactFullPath -eq $finalFullPath) {
            throw "Unsafe quarantine artifact path: $artifactFullPath"
        }

        if (Test-Path -LiteralPath $artifactFullPath -PathType Leaf) {
            $quarantineDestination = Join-Path $quarantinePath ([System.IO.Path]::GetFileName($artifactFullPath))
            Move-Item -LiteralPath $artifactFullPath -Destination $quarantineDestination
            $movedArtifacts.Add([System.IO.Path]::GetFileName($artifactFullPath))
        }
    }

    $manifest = [ordered]@{
        version = 1
        quarantinedAtUtc = [DateTime]::UtcNow.ToString('o')
        destination = $finalFullPath
        reason = $Reason
        artifacts = @($movedArtifacts)
    }
    $manifestJson = $manifest | ConvertTo-Json -Depth 3
    $utf8WithoutBom = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText(
        (Join-Path $quarantinePath 'quarantine.json'),
        $manifestJson,
        $utf8WithoutBom
    )

    return $quarantinePath
}

$Destination = Assert-DestinationIsSafe $Destination
$destinationDirectory = Split-Path -Parent $Destination
New-Item -ItemType Directory -Force -Path $destinationDirectory | Out-Null

$CurlPath = 'C:\Windows\System32\curl.exe'
if (-not (Test-Path -LiteralPath $CurlPath -PathType Leaf)) {
    throw "Required Windows curl executable is missing: $CurlPath"
}

$curlItem = Get-Item -LiteralPath $CurlPath -Force
if (($curlItem.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
    throw "Windows curl executable must not be a reparse point: $CurlPath"
}

$curlSignature = Get-AuthenticodeSignature -LiteralPath $CurlPath
if ($curlSignature.Status -ne [System.Management.Automation.SignatureStatus]::Valid -or
    $null -eq $curlSignature.SignerCertificate -or
    $curlSignature.SignerCertificate.Subject -notmatch '(?:^|,\s*)O=Microsoft Corporation(?:,|$)') {
    throw "Windows curl executable does not have a valid Microsoft signature: $CurlPath"
}

$sourceUriValue = $null
if (-not [System.Uri]::TryCreate($Uri, [System.UriKind]::Absolute, [ref]$sourceUriValue) -or
    $sourceUriValue.Scheme -ne [System.Uri]::UriSchemeHttps) {
    throw 'Uri must be an absolute HTTPS URL.'
}

if (Test-CompletedFile $Destination $ExpectedSize $HashAlgorithm $ExpectedHash) {
    Write-Output "Already complete and verified: $Destination"
    return
}

$lockPath = "$Destination.download.lock"
try {
    $downloadLock = [System.IO.File]::Open(
        $lockPath,
        [System.IO.FileMode]::OpenOrCreate,
        [System.IO.FileAccess]::ReadWrite,
        [System.IO.FileShare]::None
    )
} catch {
    throw "Another downloader is already using this destination: $Destination"
}

try {
    # Recheck after taking the lock so two processes cannot both start assembly.
    if (Test-CompletedFile $Destination $ExpectedSize $HashAlgorithm $ExpectedHash) {
        Write-Output "Already complete and verified: $Destination"
        return
    }

    if (Test-Path -LiteralPath $Destination) {
        throw "Destination already exists but is incomplete or failed verification: $Destination"
    }

    $chunkSize = [long][Math]::Ceiling($ExpectedSize / [double]$Connections)
$workerScript = {
    param(
        [string] $PartPath,
        [long] $SegmentStart,
        [long] $SegmentEnd,
        [long] $TotalSize,
        [string] $SourceUri,
        [string] $ProxyUrl,
        [string] $CurlExePath
    )

    $ErrorActionPreference = 'Stop'
    $expectedPartSize = [long]($SegmentEnd - $SegmentStart + 1)
    $temporaryPath = "$PartPath.next"
    $statePath = "$temporaryPath.state.json"
    $stateTemporaryPath = "$statePath.tmp"
    $headerPath = "$temporaryPath.headers"
    $errorLogPath = "$PartPath.curl-error.log"

    function Invoke-CurlWithoutNativeTermination {
        param([string[]] $Arguments, [string] $ErrorPath)

        $previousErrorActionPreference = $ErrorActionPreference
        $nativePreferenceVariable = Get-Variable -Name PSNativeCommandUseErrorActionPreference -ErrorAction SilentlyContinue
        $previousNativePreference = if ($null -ne $nativePreferenceVariable) {
            $nativePreferenceVariable.Value
        } else {
            $null
        }

        $exitCode = 1
        $exceptionMessage = ''
        try {
            $ErrorActionPreference = 'Continue'
            if ($null -ne $nativePreferenceVariable) {
                $PSNativeCommandUseErrorActionPreference = $false
            }

            & $CurlExePath @Arguments 2>> $ErrorPath
            $exitCode = $LASTEXITCODE
        } catch {
            # A native stderr record can become a terminating NativeCommandError in
            # some PowerShell configurations. Preserve curl's output, then reconcile it.
            $exceptionMessage = $_.Exception.Message
            if ($null -ne $LASTEXITCODE) {
                $exitCode = $LASTEXITCODE
            }
        } finally {
            $ErrorActionPreference = $previousErrorActionPreference
            if ($null -ne $nativePreferenceVariable) {
                $PSNativeCommandUseErrorActionPreference = $previousNativePreference
            }
        }

        return [PSCustomObject]@{
            ExitCode = [int]$exitCode
            ExceptionMessage = $exceptionMessage
        }
    }

    function Write-ResumeState {
        param([hashtable] $State)

        if (Test-Path -LiteralPath $stateTemporaryPath) {
            Remove-Item -LiteralPath $stateTemporaryPath -Force
        }

        $json = $State | ConvertTo-Json -Compress
        $utf8WithoutBom = New-Object System.Text.UTF8Encoding($false)
        [System.IO.File]::WriteAllText($stateTemporaryPath, $json, $utf8WithoutBom)
        [System.IO.File]::Move($stateTemporaryPath, $statePath)
    }

    function Read-ResumeState {
        if (-not (Test-Path -LiteralPath $statePath -PathType Leaf)) {
            return $null
        }

        return (Get-Content -LiteralPath $statePath -Raw | ConvertFrom-Json)
    }

    function Get-ValidatedRangeHeader {
        param(
            [string] $Path,
            [long] $RequestedStart,
            [long] $RequestedEnd,
            [long] $ExpectedTotal
        )

        if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
            throw "Missing response headers for preserved payload: $Path"
        }

        $headerText = [System.IO.File]::ReadAllText($Path)
        $statusMatches = [regex]::Matches($headerText, '(?im)^HTTP/\S+\s+([0-9]{3})\b')
        if ($statusMatches.Count -eq 0) {
            throw "No HTTP status was recorded in $Path"
        }

        $statusCode = [int]$statusMatches[$statusMatches.Count - 1].Groups[1].Value
        if ($statusCode -ne 206) {
            throw "Server returned HTTP $statusCode instead of 206 for range $RequestedStart-$RequestedEnd."
        }

        $rangeMatches = [regex]::Matches(
            $headerText,
            '(?im)^Content-Range\s*:\s*bytes\s+([0-9]+)-([0-9]+)/([0-9]+|\*)\s*\r?$'
        )
        if ($rangeMatches.Count -eq 0) {
            throw "HTTP 206 response did not include Content-Range in $Path"
        }

        $rangeMatch = $rangeMatches[$rangeMatches.Count - 1]
        $actualStart = [long]$rangeMatch.Groups[1].Value
        $actualEnd = [long]$rangeMatch.Groups[2].Value
        $actualTotalText = $rangeMatch.Groups[3].Value
        if ($actualStart -ne $RequestedStart -or $actualEnd -lt $actualStart -or $actualEnd -gt $RequestedEnd) {
            throw "Unexpected Content-Range bytes $actualStart-$actualEnd for request $RequestedStart-$RequestedEnd."
        }

        if ($actualTotalText -eq '*' -or [long]$actualTotalText -ne $ExpectedTotal) {
            throw "Unexpected Content-Range total '$actualTotalText'; expected $ExpectedTotal."
        }

        return [PSCustomObject]@{
            Start = $actualStart
            End = $actualEnd
            Length = [long]($actualEnd - $actualStart + 1)
        }
    }

    function Test-FileSectionsEqual {
        param(
            [string] $LeftPath,
            [long] $LeftOffset,
            [string] $RightPath,
            [long] $RightOffset,
            [long] $Count
        )

        if ($Count -eq 0) {
            return $true
        }

        $leftStream = [System.IO.File]::OpenRead($LeftPath)
        $rightStream = [System.IO.File]::OpenRead($RightPath)
        try {
            [void]$leftStream.Seek($LeftOffset, [System.IO.SeekOrigin]::Begin)
            [void]$rightStream.Seek($RightOffset, [System.IO.SeekOrigin]::Begin)
            $leftBuffer = New-Object byte[] 65536
            $rightBuffer = New-Object byte[] 65536
            $remaining = [long]$Count
            while ($remaining -gt 0) {
                $wanted = [int][Math]::Min($leftBuffer.Length, $remaining)
                $leftRead = $leftStream.Read($leftBuffer, 0, $wanted)
                $rightRead = $rightStream.Read($rightBuffer, 0, $wanted)
                if ($leftRead -ne $wanted -or $rightRead -ne $wanted) {
                    return $false
                }

                for ($byteIndex = 0; $byteIndex -lt $wanted; $byteIndex++) {
                    if ($leftBuffer[$byteIndex] -ne $rightBuffer[$byteIndex]) {
                        return $false
                    }
                }
                $remaining -= $wanted
            }

            return $true
        } finally {
            $leftStream.Dispose()
            $rightStream.Dispose()
        }
    }

    function Convert-LegacyPendingPayload {
        $legacyLength = [long](Get-Item -LiteralPath $temporaryPath).Length
        if ($legacyLength -eq 0) {
            Remove-Item -LiteralPath $temporaryPath -Force
            return
        }

        $partLengthBefore = [long](Get-Item -LiteralPath $PartPath).Length
        $requestStart = [long]($SegmentStart + $partLengthBefore)
        if ($partLengthBefore -gt $expectedPartSize -or $legacyLength -gt ($expectedPartSize - $partLengthBefore)) {
            throw "Legacy pending payload is outside its segment and was preserved: $temporaryPath"
        }

        # The old downloader did not retain response headers. Verify a small prefix
        # against a fresh, validated 206 range before adopting those bytes.
        $probeLength = [long][Math]::Min($legacyLength, 65536)
        $probeEnd = [long]($requestStart + $probeLength - 1)
        $probePath = "$temporaryPath.legacy-probe"
        $probeHeaderPath = "$probePath.headers"
        $probeErrorPath = "$probePath.curl-error.log"
        $verified = $false
        $lastProbeError = ''

        for ($probeAttempt = 1; $probeAttempt -le 5 -and -not $verified; $probeAttempt++) {
            foreach ($probeArtifact in @($probePath, $probeHeaderPath)) {
                if (Test-Path -LiteralPath $probeArtifact) {
                    Remove-Item -LiteralPath $probeArtifact -Force
                }
            }

            $probeArguments = @(
                '--location',
                '--fail',
                '--silent',
                '--show-error',
                '--connect-timeout', '20',
                '--proto', '=https',
                '--proto-redir', '=https',
                '--range', "$requestStart-$probeEnd",
                '--output', $probePath,
                '--dump-header', $probeHeaderPath
            )
            if (-not [string]::IsNullOrWhiteSpace($ProxyUrl)) {
                $probeArguments += @('--proxy', $ProxyUrl)
            }
            $probeArguments += $SourceUri

            $probeResult = Invoke-CurlWithoutNativeTermination $probeArguments $probeErrorPath
            try {
                $null = Get-ValidatedRangeHeader $probeHeaderPath $requestStart $probeEnd $TotalSize
                if ($probeResult.ExitCode -ne 0) {
                    throw "curl exited with $($probeResult.ExitCode)"
                }
                if (-not (Test-Path -LiteralPath $probePath -PathType Leaf) -or
                    [long](Get-Item -LiteralPath $probePath).Length -ne $probeLength) {
                    throw 'Legacy verification probe was incomplete.'
                }
                if (-not (Test-FileSectionsEqual $temporaryPath 0 $probePath 0 $probeLength)) {
                    throw 'Legacy payload prefix does not match the requested remote range.'
                }
                $verified = $true
            } catch {
                $lastProbeError = $_.Exception.Message
                if ($probeAttempt -lt 5) {
                    Start-Sleep -Seconds 2
                }
            }
        }

        foreach ($probeArtifact in @($probePath, $probeHeaderPath, $probeErrorPath)) {
            if (Test-Path -LiteralPath $probeArtifact) {
                Remove-Item -LiteralPath $probeArtifact -Force
            }
        }

        if (-not $verified) {
            throw "Could not validate legacy pending bytes; they were preserved at $temporaryPath. $lastProbeError"
        }

        $legacyHash = (Get-FileHash -LiteralPath $temporaryPath -Algorithm SHA256).Hash
        Write-ResumeState @{
            Version = 2
            Uri = $SourceUri
            SegmentStart = $SegmentStart
            SegmentEnd = $SegmentEnd
            TotalSize = $TotalSize
            PartLengthBefore = $partLengthBefore
            RequestStart = $requestStart
            RequestEnd = $SegmentEnd
            LegacyValidated = $true
            PayloadLengthAtValidation = $legacyLength
            PayloadSha256 = $legacyHash
        }
    }

    function Complete-PendingPayload {
        if (-not (Test-Path -LiteralPath $temporaryPath -PathType Leaf)) {
            # A request can be interrupted before curl creates its output file.
            foreach ($artifact in @($headerPath, $statePath, $stateTemporaryPath)) {
                if (Test-Path -LiteralPath $artifact) {
                    Remove-Item -LiteralPath $artifact -Force
                }
            }
            return [long]0
        }

        $payloadLength = [long](Get-Item -LiteralPath $temporaryPath).Length
        if ($payloadLength -eq 0) {
            foreach ($artifact in @($temporaryPath, $headerPath, $statePath, $stateTemporaryPath)) {
                if (Test-Path -LiteralPath $artifact) {
                    Remove-Item -LiteralPath $artifact -Force
                }
            }
            return [long]0
        }

        if (-not (Test-Path -LiteralPath $statePath -PathType Leaf)) {
            Convert-LegacyPendingPayload
        }

        $state = Read-ResumeState
        if ($null -eq $state -or [int]$state.Version -ne 2) {
            throw "Invalid resume state; pending bytes were preserved: $statePath"
        }

        $partLengthBefore = [long]$state.PartLengthBefore
        $requestStart = [long]$state.RequestStart
        $requestEnd = [long]$state.RequestEnd
        if ([string]$state.Uri -ne $SourceUri -or
            [long]$state.SegmentStart -ne $SegmentStart -or
            [long]$state.SegmentEnd -ne $SegmentEnd -or
            [long]$state.TotalSize -ne $TotalSize -or
            $requestStart -ne ($SegmentStart + $partLengthBefore) -or
            $requestEnd -ne $SegmentEnd) {
            throw "Resume state does not match this download; pending bytes were preserved: $temporaryPath"
        }

        $legacyValidated = ($state.PSObject.Properties.Name -contains 'LegacyValidated') -and [bool]$state.LegacyValidated
        if ($legacyValidated) {
            if ([long]$state.PayloadLengthAtValidation -ne $payloadLength -or
                (Get-FileHash -LiteralPath $temporaryPath -Algorithm SHA256).Hash -ne [string]$state.PayloadSha256) {
                throw "Validated legacy payload changed; pending bytes were preserved: $temporaryPath"
            }
        } else {
            $range = Get-ValidatedRangeHeader $headerPath $requestStart $requestEnd $TotalSize
            if ($payloadLength -gt $range.Length) {
                throw "Payload exceeds Content-Range; pending bytes were preserved: $temporaryPath"
            }
        }

        if ($payloadLength -gt ($expectedPartSize - $partLengthBefore)) {
            throw "Pending payload exceeds its segment; bytes were preserved: $temporaryPath"
        }

        $currentPartLength = [long](Get-Item -LiteralPath $PartPath).Length
        $alreadyCopied = [long]($currentPartLength - $partLengthBefore)
        if ($alreadyCopied -lt 0 -or $alreadyCopied -gt $payloadLength) {
            throw "Part length is inconsistent with resume state; pending bytes were preserved: $temporaryPath"
        }

        if ($alreadyCopied -gt 0 -and
            -not (Test-FileSectionsEqual $PartPath $partLengthBefore $temporaryPath 0 $alreadyCopied)) {
            throw "Part tail does not match pending payload; bytes were preserved: $temporaryPath"
        }

        if ($alreadyCopied -lt $payloadLength) {
            $sourceStream = [System.IO.File]::OpenRead($temporaryPath)
            $destinationStream = [System.IO.File]::Open(
                $PartPath,
                [System.IO.FileMode]::Append,
                [System.IO.FileAccess]::Write,
                [System.IO.FileShare]::Read
            )
            try {
                [void]$sourceStream.Seek($alreadyCopied, [System.IO.SeekOrigin]::Begin)
                $copyBuffer = New-Object byte[] 1048576
                $remaining = [long]($payloadLength - $alreadyCopied)
                while ($remaining -gt 0) {
                    $wanted = [int][Math]::Min($copyBuffer.Length, $remaining)
                    $read = $sourceStream.Read($copyBuffer, 0, $wanted)
                    if ($read -le 0) {
                        throw "Unexpected end of pending payload: $temporaryPath"
                    }
                    $destinationStream.Write($copyBuffer, 0, $read)
                    $remaining -= $read
                }
                $destinationStream.Flush($true)
            } finally {
                $sourceStream.Dispose()
                $destinationStream.Dispose()
            }
        }

        $finalPartLength = [long](Get-Item -LiteralPath $PartPath).Length
        if ($finalPartLength -ne ($partLengthBefore + $payloadLength)) {
            throw "Could not durably append pending payload: $temporaryPath"
        }

        # Delete the staging payload only after every byte is present in the durable
        # part file. If cleanup is interrupted, the state makes the operation idempotent.
        foreach ($artifact in @($temporaryPath, $headerPath, $statePath, $stateTemporaryPath)) {
            if (Test-Path -LiteralPath $artifact) {
                Remove-Item -LiteralPath $artifact -Force
            }
        }
        return $payloadLength
    }

    if (Test-Path -LiteralPath $stateTemporaryPath) {
        Remove-Item -LiteralPath $stateTemporaryPath -Force
    }

    if (-not (Test-Path -LiteralPath $PartPath)) {
        New-Item -ItemType File -Path $PartPath | Out-Null
    }

    for ($attempt = 1; $attempt -le 100; $attempt++) {
        # Reconcile data left by a killed process before issuing another request.
        $recoveredSize = Complete-PendingPayload
        $currentSize = [long](Get-Item -LiteralPath $PartPath).Length
        if ($currentSize -eq $expectedPartSize) {
            if (Test-Path -LiteralPath $errorLogPath) {
                Remove-Item -LiteralPath $errorLogPath -Force
            }
            Write-Output "complete|$PartPath|$currentSize"
            return
        }

        if ($currentSize -gt $expectedPartSize) {
            throw "Part is larger than expected: $PartPath"
        }

        $nextByte = [long]($SegmentStart + $currentSize)
        Write-ResumeState @{
            Version = 2
            Uri = $SourceUri
            SegmentStart = $SegmentStart
            SegmentEnd = $SegmentEnd
            TotalSize = $TotalSize
            PartLengthBefore = $currentSize
            RequestStart = $nextByte
            RequestEnd = $SegmentEnd
            LegacyValidated = $false
        }

        $curlArguments = @(
            '--location',
            '--fail',
            '--silent',
            '--show-error',
            '--connect-timeout', '20',
            '--proto', '=https',
            '--proto-redir', '=https',
            '--range', "$nextByte-$SegmentEnd",
            '--output', $temporaryPath,
            '--dump-header', $headerPath
        )

        if (-not [string]::IsNullOrWhiteSpace($ProxyUrl)) {
            $curlArguments += @('--proxy', $ProxyUrl)
        }

        $curlArguments += $SourceUri
        $curlResult = Invoke-CurlWithoutNativeTermination $curlArguments $errorLogPath
        $receivedSize = Complete-PendingPayload

        if ($curlResult.ExitCode -ne 0) {
            Write-Output "resume|$PartPath|attempt=$attempt|recovered=$recoveredSize|added=$receivedSize|exit=$($curlResult.ExitCode)"
            Start-Sleep -Seconds 2
        }
    }

    throw "Too many resume attempts: $PartPath"
}

$jobs = @()
$partRecords = @()
for ($index = 0; $index -lt $Connections; $index++) {
    $segmentStart = [long]($index * $chunkSize)
    if ($segmentStart -ge $ExpectedSize) {
        break
    }

    $segmentEnd = [long][Math]::Min($ExpectedSize - 1, $segmentStart + $chunkSize - 1)
    $partPath = "$Destination.part.$('{0:D2}' -f $index)"
    $partRecords += [PSCustomObject]@{
        Path = $partPath
        ExpectedSize = [long]($segmentEnd - $segmentStart + 1)
    }
    $jobs += Start-Job -ScriptBlock $workerScript -ArgumentList @(
        $partPath,
        $segmentStart,
        $segmentEnd,
        $ExpectedSize,
        $Uri,
        $Proxy,
        $CurlPath
    )
}

try {
    do {
        Start-Sleep -Seconds 15
        $downloadedSize = [long]0
        foreach ($partRecord in $partRecords) {
            if (Test-Path -LiteralPath $partRecord.Path) {
                $downloadedSize += (Get-Item -LiteralPath $partRecord.Path).Length
            }

            $nextPath = "$($partRecord.Path).next"
            if (Test-Path -LiteralPath $nextPath) {
                $downloadedSize += (Get-Item -LiteralPath $nextPath).Length
            }
        }

        $percent = [Math]::Round(($downloadedSize / [double]$ExpectedSize) * 100, 1)
        Write-Output ("Downloaded {0}% ({1:N0}/{2:N0} bytes)" -f $percent, $downloadedSize, $ExpectedSize)
        $activeJobs = @($jobs | Where-Object { $_.State -in @('Running', 'NotStarted') }).Count
    } while ($activeJobs -gt 0)

    Wait-Job -Job $jobs | Out-Null
    Receive-Job -Job $jobs -ErrorAction Continue | Write-Output
    $failedJobs = @($jobs | Where-Object { $_.State -ne 'Completed' })
    if ($failedJobs.Count -gt 0) {
        throw "One or more download workers failed: $($failedJobs.Id -join ', ')"
    }
} finally {
    $jobs | Where-Object { $_.State -in @('Running', 'NotStarted') } | Stop-Job -ErrorAction SilentlyContinue
    $jobs | Remove-Job -Force -ErrorAction SilentlyContinue
}

$assemblingPath = "$Destination.assembling"

foreach ($partRecord in $partRecords) {
    $actualPartSize = (Get-Item -LiteralPath $partRecord.Path).Length
    if ($actualPartSize -ne $partRecord.ExpectedSize) {
        $failureReason = "Part size mismatch: $($partRecord.Path); expected $($partRecord.ExpectedSize), got $actualPartSize."
        $quarantinePath = Move-FailedDownloadArtifacts -FinalPath $Destination -Reason $failureReason
        throw "$failureReason Invalid artifacts were quarantined at $quarantinePath"
    }
}

if (Test-Path -LiteralPath $assemblingPath) {
    Remove-Item -LiteralPath $assemblingPath -Force
}

$outputStream = [System.IO.File]::Create($assemblingPath)
try {
    foreach ($partRecord in $partRecords) {
        $inputStream = [System.IO.File]::OpenRead($partRecord.Path)
        try {
            $inputStream.CopyTo($outputStream)
        } finally {
            $inputStream.Dispose()
        }
    }
} finally {
    $outputStream.Dispose()
}

if ((Get-Item -LiteralPath $assemblingPath).Length -ne $ExpectedSize) {
    $actualAssembledSize = [long](Get-Item -LiteralPath $assemblingPath).Length
    $failureReason = "Assembled file size mismatch: expected $ExpectedSize, got $actualAssembledSize."
    $quarantinePath = Move-FailedDownloadArtifacts -FinalPath $Destination -Reason $failureReason
    throw "$failureReason Invalid artifacts were quarantined at $quarantinePath"
}

if ($HashAlgorithm -ne 'None') {
    if ([string]::IsNullOrWhiteSpace($ExpectedHash)) {
        throw "ExpectedHash is required when HashAlgorithm is $HashAlgorithm."
    }

    $actualHash = (Get-FileHash -LiteralPath $assemblingPath -Algorithm $HashAlgorithm).Hash
    $normalizedExpectedHash = Get-NormalizedHash $ExpectedHash
    if ($actualHash -ne $normalizedExpectedHash) {
        $failureReason = "Hash mismatch for assembled download. Expected $normalizedExpectedHash, got $actualHash."
        $quarantinePath = Move-FailedDownloadArtifacts -FinalPath $Destination -Reason $failureReason
        throw "$failureReason Invalid artifacts were quarantined at $quarantinePath"
    }
}

Move-Item -LiteralPath $assemblingPath -Destination $Destination

if (-not $KeepParts) {
    foreach ($partRecord in $partRecords) {
        Remove-Item -LiteralPath $partRecord.Path -Force
        $errorLogPath = "$($partRecord.Path).curl-error.log"
        if (Test-Path -LiteralPath $errorLogPath) {
            Remove-Item -LiteralPath $errorLogPath -Force
        }
    }
}

Write-Output "Completed and verified: $Destination"
} finally {
    if ($null -ne $downloadLock) {
        $downloadLock.Dispose()
    }
}
