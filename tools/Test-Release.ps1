# 校验打包内容本身，确保未借用仓库项目引用或旧的编译结果。
param([Parameter(Mandatory)][string]$OutputDirectory)

$ErrorActionPreference = 'Stop'
$release = (Resolve-Path $OutputDirectory).Path
$work = Join-Path $release ("check-" + [Guid]::NewGuid().ToString("N"))
foreach ($line in Get-Content "$release/SHA256.txt") {
    $hash, $file = $line -split '  ', 2
    $actual = Get-FileHash (Join-Path $release $file)
    if ($actual.Hash -ne $hash) { throw "Hash mismatch: $file" }
}

Expand-Archive "$release/DLL.zip" "$work/dll"
Expand-Archive "$release/WinForms.zip" "$work/samples"
$projects = @()
foreach ($zip in Get-ChildItem "$work/samples" -Filter '*.zip') {
    $name = $zip.BaseName
    $folder = Join-Path $work $name
    Expand-Archive $zip.FullName $folder
    $projects += Join-Path $folder "$name.csproj"
}

# 用独立的空项目检查每个分类的引用，包含没有窗体的存储、路由等扩展。
foreach ($module in Get-ChildItem "$work/dll/modules" -Directory) {
    $name = "Check." + $module.Name
    $folder = New-Item -ItemType Directory -Path (Join-Path $work $name)
    $path = Join-Path $folder.FullName "$name.csproj"
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <PlatformTarget>x64</PlatformTarget>
  </PropertyGroup>
  <Import Project="../dll/modules/$($module.Name)/InduLink.props" />
</Project>
"@ | Set-Content $path -Encoding UTF8
    $projects += $path
}

dotnet new sln --name Verify --output $work
if ($LASTEXITCODE) { throw 'Solution creation failed' }
$solution = Get-ChildItem $work -Filter 'Verify.sln*'
dotnet sln $solution.FullName add $projects --in-root
if ($LASTEXITCODE) { throw 'Adding projects failed' }
dotnet build $solution.FullName -c Release -t:Rebuild -p:NuGetAudit=false -v:q
if ($LASTEXITCODE) { throw 'Release verification failed' }
$sni = Join-Path $work 'Check.Storage/bin/Release/net8.0/sni.dll'
if (!(Test-Path $sni)) { throw 'Missing SQL Server native runtime' }
Write-Host "Verified $($projects.Count) projects in $work"
