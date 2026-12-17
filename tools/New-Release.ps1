#Requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Tag,
    [string]$OutputDirectory,
    [switch]$CheckOnly
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
[xml]$props = Get-Content "$root/Directory.Build.props" -Raw
$version = [string]$props.Project.PropertyGroup.VersionPrefix
if ($version -cnotmatch '^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$' -or $Tag -cne "v$version") {
    throw "Tag $Tag must match v$version (vMAJOR.MINOR.PATCH)"
}
$changes = Get-Content "$root/CHANGELOG.md" -Raw -Encoding UTF8
$section = [regex]::Match($changes, '(?ms)^## ([^\r\n]+)\r?\n(.*?)(?=^## |\z)')
$notes = $section.Groups[2].Value.Trim()
if ($section.Groups[1].Value.Trim() -cne $version -or !$notes) {
    throw "First CHANGELOG.md section must be ## $version with release notes"
}
Write-Host "Validated $Tag"
if ($CheckOnly) { return }
if (!$OutputDirectory) { $OutputDirectory = "$root/artifacts/release-$Tag" }
$work = [IO.Path]::GetFullPath($OutputDirectory, $PWD.Path)
if (Test-Path -LiteralPath $work) { throw "Choose an unused directory: $work" }

& "$PSScriptRoot/Publish-Modules.ps1" -OutputDirectory $work
& "$PSScriptRoot/Publish-WinForms.ps1" -OutputDirectory $work
& "$PSScriptRoot/Test-Release.ps1" -OutputDirectory $work

# 不把内部校验目录和独立示例的哈希写入面向用户的校验清单。
$assets = New-Item -ItemType Directory -Path "$work/assets"
foreach ($file in 'DLL.zip','WinForms.zip') { Copy-Item "$work/$file" $assets.FullName }
$modules = Get-ChildItem "$work/modules" -Directory
foreach ($module in $modules) {
    $assembly = Get-ChildItem $module.FullName -Filter 'InduLink*.dll'
    if (!$assembly) { throw "Empty module: $module" }
    foreach ($dll in $assembly) {
        $actual = $dll.VersionInfo.FileVersion
        if ($actual -ne "$version.0") { throw "Unexpected DLL version $actual in $dll" }
    }
}
Compress-Archive -LiteralPath "$root/docs","$root/README.md","$root/CHANGELOG.md","$root/tools/DLL-README.md" `
    -DestinationPath "$assets/Documentation.zip"
Get-ChildItem $assets.FullName -Filter '*.zip' | Sort-Object Name | ForEach-Object {
    $hash = (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $($_.Name)"
} | Set-Content "$assets/SHA256.txt" -Encoding ascii
$notes | Set-Content "$work/notes.md" -Encoding utf8NoBOM
Write-Host "Verified release assets: $assets"
