# 编译 Markdown 中的完整示例。只构建临时项目，不启动任何示例。
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$workspace = Join-Path ([IO.Path]::GetTempPath()) ('InduLinkDocs-' + [guid]::NewGuid())
$projects = @()

function Get-ExampleBlocks([string]$file) {
    $content = Get-Content (Join-Path $root "docs/$file.md") -Raw -Encoding UTF8
    $blocks = [regex]::Matches($content, '(?ms)^```csharp\r?\n(.*?)^```\s*$')
    foreach ($block in $blocks) {
        $block.Groups[1].Value
    }
}

function New-ExampleProject([string]$name, [string]$module, [string]$code, [string]$extra = '') {
    if (!$code) { throw "Missing example: $name" }
    $directory = Join-Path $workspace $name
    New-Item $directory -ItemType Directory | Out-Null
    $reference = Join-Path $root "$module/$module.csproj"
    if (!(Test-Path $reference)) { throw "Missing reference: $reference" }
    $reference = [Security.SecurityElement]::Escape($reference)
    $target = 'net8.0'
    $forms = 'false'
    if ($name -eq 'Panel') {
        $target = 'net8.0-windows'
        $forms = 'true'
        # 仅补齐设计器生成的字段和入口，不运行界面。
        @'
namespace S7Panel;
partial class Form1
{
    private System.Windows.Forms.TextBox txtHost = new();
    private System.Windows.Forms.Button btnStart = new(), btnStop = new();
    private System.Windows.Forms.Label lblState = new();
    private System.Windows.Forms.Timer refreshTimer = new();
    private void InitializeComponent() { }
    private static void Main() { }
}
'@ | Set-Content "$directory/Designer.cs" -Encoding UTF8
    }
    $project = Join-Path $directory "$name.csproj"
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>$target</TargetFramework>
    <UseWindowsForms>$forms</UseWindowsForms>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="$reference" />
  </ItemGroup>
</Project>
"@ | Set-Content $project -Encoding UTF8
    Set-Content "$directory/Program.cs" $code -Encoding UTF8
    if ($extra) { Set-Content "$directory/PlcMonitor.cs" $extra -Encoding UTF8 }
    return $project
}

New-Item $workspace -ItemType Directory | Out-Null
Push-Location $workspace
try {
    $protocols = @(Get-ExampleBlocks 'protocol-console')
    $modules = 'Modbus','Modbus','S7','Mc','OpcUa','Mqtt','Redis'
    if ($protocols.Count -ne $modules.Count) { throw 'Check protocol-console.md example list' }
    for ($i = 0; $i -lt $modules.Count; $i++) {
        $module = $modules[$i]
        $projects += New-ExampleProject "$module$i" "InduLink.Protocols.$module" $protocols[$i]
    }
    $ads = @(Get-ExampleBlocks 'protocols' | Where-Object { $_.Contains('ADS_TARGET_AMS_NET_ID') })
    if ($ads.Count -ne 1) { throw 'Check ADS console example' }
    $projects += New-ExampleProject Ads InduLink.Protocols.Ads $ads[0]
    $polling = @(Get-ExampleBlocks 'polling')
    if ($polling.Count -ne 4) { throw 'Check polling.md example list' }
    $projects += New-ExampleProject Single InduLink.Protocols.S7 $polling[0]
    $projects += New-ExampleProject Polling InduLink.Protocols.S7 $polling[2] $polling[1]
    $projects += New-ExampleProject Panel InduLink.Protocols.S7 $polling[3] $polling[1]

    # 新手册每个完整代码块前声明示例名和引用模块。
    $manual = Get-Content "$root/docs/sdk-recipes.md" -Raw -Encoding UTF8
    $examples = [regex]::Matches($manual, '(?ms)^<!-- example: ([\w]+) ([\w.]+) -->\s*```csharp\r?\n(.*?)^```\s*$')
    if (!$examples.Count -or $examples.Count -ne [regex]::Matches($manual, '(?m)^```csharp').Count) {
        throw 'Missing example marker in sdk-recipes.md'
    }
    foreach ($example in $examples) {
        $projects += New-ExampleProject $example.Groups[1].Value $example.Groups[2].Value $example.Groups[3].Value
    }

    dotnet new sln -n Examples
    if ($LASTEXITCODE) { throw 'Failed to create solution' }
    dotnet sln add @projects
    if ($LASTEXITCODE) { throw 'Failed to add examples' }
    dotnet build -c Release --nologo -v:q
    if ($LASTEXITCODE) { throw 'Example compilation failed' }
    Write-Host "Compiled $($projects.Count) examples."
}
finally {
    Pop-Location
    $resolved = (Resolve-Path -LiteralPath $workspace).Path
    if ($resolved -eq $workspace -and (Split-Path $resolved -Leaf) -match '^InduLinkDocs-[0-9a-f-]{36}$') {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
