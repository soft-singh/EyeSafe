# Shared helpers, dot-sourced by the other scripts. Works with Windows PowerShell 5.1 and later.

$ErrorActionPreference = 'Stop'

$RepoRoot    = Split-Path -Parent $PSScriptRoot
$VersionPath = 'Sources/Directory.Build.props'
$VersionFile = Join-Path $RepoRoot $VersionPath
$PublishDir  = Join-Path $RepoRoot 'Publish'

function Write-Step([string] $Text) {
    Write-Host ''
    Write-Host "== $Text" -ForegroundColor Cyan
}

# Runs a program and stops the script when it fails.
function Invoke-Tool([string] $Name, [string[]] $Arguments) {
    & $Name $Arguments | Out-Host
    if ($LASTEXITCODE -ne 0) {
        throw "'$Name $($Arguments -join ' ')' failed with exit code $LASTEXITCODE."
    }
}

function Get-AppVersion {
    $match = [regex]::Match([IO.File]::ReadAllText($VersionFile), '<EyeSafeVersion>(\d+\.\d+)</EyeSafeVersion>')
    if (-not $match.Success) { throw "No <EyeSafeVersion> found in $VersionFile." }
    return [version] $match.Groups[1].Value
}

function Set-AppVersion([version] $Version) {
    $text = [IO.File]::ReadAllText($VersionFile)
    $text = $text -replace '<EyeSafeVersion>.*?</EyeSafeVersion>', "<EyeSafeVersion>$Version</EyeSafeVersion>"
    [IO.File]::WriteAllText($VersionFile, $text)
}

# Runs the script body, reports the result and keeps the window open.
function Invoke-Main([scriptblock] $Body, [bool] $NoPause) {
    $code = 0
    Push-Location $RepoRoot
    try {
        & $Body
    }
    catch {
        $code = 1
        Write-Host ''
        Write-Host "FAILED: $($_.Exception.Message)" -ForegroundColor Red
    }
    finally {
        Pop-Location
    }

    if (-not $NoPause) {
        Write-Host ''
        Write-Host 'Press any key to exit...'
        try { [void] [Console]::ReadKey($true) } catch { }   # No keyboard when input is redirected.
    }

    exit $code
}
