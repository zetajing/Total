# Windows x64 的托管依赖和本机库由 SDK 选择，避免手工挑 DLL 漏掉运行时依赖。
param([string]$OutputDirectory)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (!$OutputDirectory) {
    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
    $OutputDirectory = Join-Path $root "artifacts/InduLink-$stamp"
}

function Write-ModuleImports($folder) {
    $lines = @('<Project>', '  <ItemGroup>')
    foreach ($file in Get-ChildItem $folder -File -Filter '*.dll') {
        $name = $file.Name
        try {
            $assembly = [Reflection.AssemblyName]::GetAssemblyName($file.FullName)
            $lines += '    <Reference Include="' + $assembly.Name + '">'
            $lines += '      <HintPath>$(MSBuildThisFileDirectory)' + $name + '</HintPath>'
            $lines += '      <Private>true</Private>'
            $lines += '    </Reference>'
        }
        catch [BadImageFormatException] {
            # SQL Server 等驱动有本机库，作为文件复制，不能当托管程序集引用。
            $lines += '    <Content Include="$(MSBuildThisFileDirectory)' + $name + '">'
            $lines += '      <Link>' + $name + '</Link>'
            $lines += '      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>'
            $lines += '    </Content>'
        }
    }
    $lines += @('  </ItemGroup>', '</Project>')
    $lines | Set-Content (Join-Path $folder 'InduLink.props') -Encoding UTF8
}

function Publish-Module($project, $destination) {
    $source = Join-Path $root "$project/$project.csproj"
    Write-Host "Publishing $project"
    dotnet publish $source -c Release -r win-x64 --self-contained false -v:q `
        -p:NuGetAudit=false -p:DebugType=None -o $destination
    if ($LASTEXITCODE) { throw "Publish failed: $project" }
    if (!(Test-Path (Join-Path $destination "$project.dll"))) { throw "Missing $project.dll" }
    Write-ModuleImports $destination
}

# 每次发布使用新目录，避免旧版本的依赖残留或覆盖用户修改的文件。
$output = New-Item -ItemType Directory -Path $OutputDirectory
$modules = Join-Path $output.FullName 'modules'
# 发布清单显式列出，避免扫描仓库时把 Demo 或内部测试库误装进去。
$projects = @(
    'InduLink.Abstractions', 'InduLink.Core', 'InduLink.Runtime', 'InduLink.Transport',
    'InduLink.Protocols.Modbus', 'InduLink.Protocols.S7', 'InduLink.Protocols.Mc',
    'InduLink.Protocols.Ads', 'InduLink.Protocols.Ads.Router', 'InduLink.Protocols.OpcUa',
    'InduLink.Protocols.Mqtt', 'InduLink.Protocols.Redis', 'InduLink.Protocols.Socket',
    'InduLink.FileTransfer.Ftp', 'InduLink.Mes.Http', 'InduLink.Web', 'InduLink.Gateway',
    'InduLink.Storage', 'InduLink.Storage.MySql', 'InduLink'
)
foreach ($project in $projects) {
    $name = $project -replace '^InduLink\.(Protocols\.)?', ''
    Publish-Module $project (Join-Path $modules $name)
}

Copy-Item (Join-Path $PSScriptRoot 'DLL-README.md') $output.FullName
Write-Host "Output: $($output.FullName)"
