#Requires -Version 7.0
[CmdletBinding()]
param([switch]$Check)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$source = Join-Path $root '.github/skills'
$target = Join-Path $root '.claude/skills'
function Get-SkillFiles([string]$Directory) {
    $files = [System.Collections.Generic.Dictionary[string,string]]::new([System.StringComparer]::Ordinal)
    if (Test-Path -LiteralPath $Directory -PathType Container) {
        foreach ($folder in Get-ChildItem -LiteralPath $Directory -Directory -Force) {
            $path = Join-Path $folder.FullName 'SKILL.md'
            if (Test-Path -LiteralPath $path -PathType Leaf) {
                $files.Add("$($folder.Name)/SKILL.md", $path)
            }
        }
    }
    return ,$files
}
try {
    $expected = Get-SkillFiles $source
    $actual = Get-SkillFiles $target
    if ($expected.Count -eq 0) { throw 'No canonical skills found; refusing to synchronize.' }
    $problems = @()
    foreach ($key in $actual.Keys) {
        if (-not $expected.ContainsKey($key)) { $problems += "Stale mirror: $key (review and remove manually)" }
    }
    foreach ($key in $expected.Keys) {
        $destination = Join-Path $target $key
        $different = -not $actual.ContainsKey($key)
        if (-not $different) {
            $different = (Get-FileHash -LiteralPath $expected[$key] -Algorithm SHA256).Hash -ne (Get-FileHash -LiteralPath $actual[$key] -Algorithm SHA256).Hash
        }
        if ($different) {
            if ($Check) { $problems += "Missing or different mirror: $key" }
            else {
                [System.IO.Directory]::CreateDirectory((Split-Path -Parent $destination)) | Out-Null
                Copy-Item -LiteralPath $expected[$key] -Destination $destination -Force
                Write-Host "Updated: $key"
            }
        }
    }
    if ($problems.Count -gt 0) { throw ($problems -join [Environment]::NewLine) }
    Write-Host 'Skill mirrors OK'
    exit 0
} catch {
    [Console]::Error.WriteLine($_.Exception.Message)
    exit 1
}
