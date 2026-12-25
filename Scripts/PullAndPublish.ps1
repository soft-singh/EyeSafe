<#
.SYNOPSIS
    Pulls main from GitHub, publishes, commits the new version, tags it, pushes, and cleans up.
.PARAMETER Major
    Raise the major version instead of the minor version.
.PARAMETER NoPause
    Do not wait for a key at the end.
#>
param([switch] $Major, [switch] $NoPause)

. (Join-Path $PSScriptRoot 'Common.ps1')

# Runs another script of this folder in its own process.
function Invoke-Script([string] $Name, [string[]] $Arguments) {
    $shell = if ($PSVersionTable.PSEdition -eq 'Core') { 'pwsh' } else { 'powershell.exe' }
    $file = Join-Path $PSScriptRoot $Name
    Invoke-Tool $shell (@('-NoLogo', '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $file, '-NoPause') + $Arguments)
}

Invoke-Main -NoPause $NoPause {
    if (-not (Get-Command git -ErrorAction SilentlyContinue)) {
        throw 'Git is required. Install it with: winget install Git.Git'
    }

    Write-Step 'Pulling from GitHub'
    $branch = & git rev-parse --abbrev-ref HEAD
    if ($branch -ne 'main') { throw "Switch to the main branch first (currently on '$branch')." }

    # Publish.ps1 on its own leaves the version file changed. That is expected; anything else is not.
    $changes = @(& git status --porcelain --untracked-files=no -- . ":(exclude)$VersionPath")
    if ($changes.Count -gt 0) {
        throw "Commit or undo your local changes first:`n$($changes -join "`n")"
    }
    $localVersion = Get-AppVersion
    Invoke-Tool 'git' @('checkout', '--quiet', 'HEAD', '--', $VersionPath)

    Invoke-Tool 'git' @('pull', '--ff-only', '--tags', 'origin', 'main')

    # Continue from the highest version known, so a version number is never used twice.
    $current = Get-AppVersion
    $highest = $current
    $tagged = & git tag --list 'v*' | Where-Object { $_ -match '^v\d+\.\d+$' } | ForEach-Object { [version] $_.Substring(1) }
    foreach ($version in @($localVersion) + @($tagged)) {
        if ($version -gt $highest) { $highest = $version }
    }
    if ($highest -ne $current) { Set-AppVersion $highest }

    $publishArguments = @()
    if ($Major) { $publishArguments = @('-Major') }
    Invoke-Script 'Publish.ps1' $publishArguments

    $version = Get-AppVersion
    Write-Step "Tagging v$version and pushing"
    Invoke-Tool 'git' @('commit', '--message', "Release $version", '--', $VersionPath)
    Invoke-Tool 'git' @('tag', '--annotate', "v$version", '--message', "EyeSafe $version")
    Invoke-Tool 'git' @('push', '--atomic', 'origin', 'main', "v$version")

    Invoke-Script 'RemoveObsoleteFiles.ps1' @()

    Write-Host ''
    Write-Host "EyeSafe $version is published and pushed." -ForegroundColor Green
}
