<#
.SYNOPSIS
    Deletes build leftovers and the obsolete files listed in ObsoleteFiles.txt.
.DESCRIPTION
    Build leftovers are the bin, obj and TestResults folders below Sources and the .vs folder.
    The Publish folder and files tracked by Git are never touched.
.PARAMETER NoPause
    Do not wait for a key at the end.
#>
param([switch] $NoPause)

. (Join-Path $PSScriptRoot 'Common.ps1')

Invoke-Main -NoPause $NoPause {
    Write-Step 'Removing obsolete files'
    $rootPrefix = [IO.Path]::GetFullPath($RepoRoot) + [IO.Path]::DirectorySeparatorChar

    $targets = @()
    $targets += Get-ChildItem -LiteralPath (Join-Path $RepoRoot 'Sources') -Directory -Recurse -Force |
        Where-Object { @('bin', 'obj', 'TestResults') -contains $_.Name } |
        ForEach-Object { $_.FullName }
    $targets += Join-Path $RepoRoot '.vs'
    $targets += Get-Content -LiteralPath (Join-Path $PSScriptRoot 'ObsoleteFiles.txt') |
        ForEach-Object { $_.Trim() } |
        Where-Object { $_ -and -not $_.StartsWith('#') } |
        ForEach-Object { [IO.Path]::GetFullPath((Join-Path $RepoRoot $_)) }

    $removed = 0
    foreach ($target in $targets) {
        # Guards against a wrong line in the list, such as ".." or "Sources".
        if (-not $target.StartsWith($rootPrefix)) {
            Write-Warning "Skipped, outside the project: $target"
            continue
        }
        if (-not (Test-Path -LiteralPath $target)) { continue }

        $relative = $target.Substring($rootPrefix.Length)
        if (Get-Command git -ErrorAction SilentlyContinue) {
            $tracked = @(& git ls-files -- $relative)
            if ($LASTEXITCODE -ne 0 -or $tracked.Count -gt 0) {
                Write-Warning "Skipped, still tracked by Git: $relative"
                continue
            }
        }

        Remove-Item -LiteralPath $target -Recurse -Force
        Write-Host "Deleted $relative"
        $removed++
    }

    Write-Host ''
    Write-Host "Done. Removed $removed item(s)." -ForegroundColor Green
}
