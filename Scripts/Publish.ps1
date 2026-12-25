<#
.SYNOPSIS
    Compiles EyeSafe into the Publish folder without Visual Studio.
.DESCRIPTION
    Every successful build raises the minor version (1.4 -> 1.5), or the major version with
    -Major (1.4 -> 2.0). A failed build leaves the version and the previous output untouched.
.PARAMETER Major
    Raise the major version instead of the minor version.
.PARAMETER NoPause
    Do not wait for a key at the end.
#>
param([switch] $Major, [switch] $NoPause)

. (Join-Path $PSScriptRoot 'Common.ps1')

# Closes an EyeSafe that runs from the Publish folder, because Windows locks a running exe.
function Stop-PublishedApp {
    $exe = Join-Path $PublishDir 'EyeSafe.exe'
    $running = @(Get-Process -Name 'EyeSafe' -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe })
    foreach ($process in $running) {
        Write-Host 'Closing the running EyeSafe...'
        $process | Stop-Process -Force
        [void] $process.WaitForExit(5000)
    }
    return $running.Count -gt 0
}

Invoke-Main -NoPause $NoPause {
    Write-Step 'Checking the .NET SDK'
    $sdk = $null
    if (Get-Command dotnet -ErrorAction SilentlyContinue) {
        $sdk = & dotnet --list-sdks | Where-Object { [int] ($_ -split '\.')[0] -ge 9 } | Select-Object -Last 1
    }
    if (-not $sdk) {
        throw 'The .NET 9 SDK (or later) is required. Install it with: winget install Microsoft.DotNet.SDK.9'
    }
    Write-Host "Using $sdk"

    $old = Get-AppVersion
    $new = if ($Major) { [version] "$($old.Major + 1).0" } else { [version] "$($old.Major).$($old.Minor + 1)" }
    $staging = Join-Path $RepoRoot 'Sources/EyeSafe/obj/publish'

    Write-Step "Compiling EyeSafe $new (previous version: $old)"
    Set-AppVersion $new
    try {
        if (Test-Path -LiteralPath $staging) { Remove-Item -LiteralPath $staging -Recurse -Force }
        Invoke-Tool 'dotnet' @(
            'publish', 'Sources/EyeSafe/EyeSafe.csproj', '--nologo',
            '--configuration', 'Release', '--runtime', 'win-x64', '--self-contained', 'true',
            '-p:PublishSingleFile=true', '-p:IncludeNativeLibrariesForSelfExtract=true',
            '-p:EnableCompressionInSingleFile=true', '-p:DebugType=none',
            '--output', $staging)

        Write-Step 'Copying to the Publish folder'
        $wasRunning = Stop-PublishedApp
        [void] (New-Item -ItemType Directory -Path $PublishDir -Force)
        Get-ChildItem -LiteralPath $PublishDir -Force | Where-Object { $_.Name -ne '.gitkeep' } |
            Remove-Item -Recurse -Force
        Copy-Item -Path (Join-Path $staging '*') -Destination $PublishDir -Recurse
    }
    catch {
        Set-AppVersion $old
        throw
    }

    if ($wasRunning) {
        Write-Host 'Starting the new EyeSafe...'
        Start-Process -FilePath (Join-Path $PublishDir 'EyeSafe.exe') -ArgumentList '--silent'
    }

    Write-Host ''
    Write-Host "EyeSafe $new is ready in $PublishDir" -ForegroundColor Green
}
