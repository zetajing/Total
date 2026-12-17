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

function Get-DirectCalls([string]$file, [string[]]$blocks) {
    # 复用展开示例的参数签名，给单行调用补齐变量和命名空间。
    # 每个调用放在独立命名空间，防止其他代码块的 using 掩盖缺失引用。
    $index = 0
    $namespace = ''
    foreach ($line in (Get-Content $file -Encoding UTF8)) {
        if ($line -match '^命名空间 `([\w.]+)`') {
            $namespace = $Matches[1]
            continue
        }
        if ($line -notmatch '^\*\*直接调用\*\*\s+`(.+)`$') { continue }
        $call = $Matches[1]
        if (!$namespace -or $index -ge $blocks.Count) { throw "Invalid direct call: $file" }
        $header = ($blocks[$index] -split '\r?\n    \{', 2)[0]
        if ($call.Contains('await ')) {
            $header = $header.Replace('    public static ', '    public static async ')
        }
        $statement = $call -replace '^var result = ', 'return '
        $index++
        "namespace DirectCall$index {`nusing $namespace;`n$header`n    {`n        $statement`n    }`n}`n}"
    }
    if ($index -ne $blocks.Count) { throw "Missing direct call: $file" }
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
    $outputType = 'Exe'
    if ($name.StartsWith('Api_')) {
        $outputType = 'Library'
    }
    if ($name -in 'Panel', 'MonitorPanel') {
        $target = 'net8.0-windows'
        $forms = 'true'
    }
    if ($name -eq 'Panel') {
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
    <OutputType>$outputType</OutputType>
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
    $manual += "`n" + (Get-Content "$root/docs/api/practice.md" -Raw -Encoding UTF8)
    $manual += "`n" + (Get-Content "$root/docs/api/tcp-messages.md" -Raw -Encoding UTF8)
    foreach ($number in 1..8) {
        $manual += "`n" + (Get-Content "$root/docs/api/device-guide/0$number.md" -Raw -Encoding UTF8)
    }
    $examples = [regex]::Matches($manual, '(?ms)^<!-- example: ([\w]+) ([\w.]+) -->\s*```csharp\r?\n(.*?)^```\s*$')
    if (!$examples.Count -or $examples.Count -ne [regex]::Matches($manual, '(?m)^```csharp').Count) {
        throw 'Missing example marker in sdk-recipes.md or API manuals'
    }
    foreach ($example in $examples) {
        $projects += New-ExampleProject $example.Groups[1].Value $example.Groups[2].Value $example.Groups[3].Value
    }

    $panel = @(Get-ExampleBlocks 'api/winforms')
    if ($panel.Count -ne 3) { throw 'Check multi-device WinForms example' }
    $projects += New-ExampleProject MonitorPanel InduLink $panel[0]
    Set-Content "$workspace/MonitorPanel/Form1.Designer.cs" $panel[1] -Encoding UTF8
    Set-Content "$workspace/MonitorPanel/Form1.cs" $panel[2] -Encoding UTF8

    $programCount = $projects.Count
    $methodCount = 0
    # 每个程序集单独编译，避免聚合引用掩盖缺失的依赖。
    $index = Get-Content "$root/docs/api/README.md" -Encoding UTF8
    $modules = @{}
    foreach ($line in $index) {
        if ($line -notmatch '^\| \[(InduLink[.A-Za-z0-9]*)\]\(([\w-]+\.md)\) \| (\d+) \|') {
            continue
        }
        $module = $Matches[1]
        $modules.Add($module, $Matches[2])
        $expected = [int]$Matches[3]
        $file = Get-Item (Join-Path "$root/docs/api" $modules[$module])
        $title = Get-Content $file.FullName -Encoding UTF8 -TotalCount 1
        if ($title -ne "# $module 方法参考") { throw "Check API title: $module" }
        $blocks = @(Get-ExampleBlocks "api/$($file.BaseName)")
        $headings = @(Select-String -Path $file.FullName -Pattern '^### ' -Encoding UTF8)
        if (!$blocks.Count -or $blocks.Count -ne $headings.Count -or $blocks.Count -ne $expected) {
            throw "Check method examples: $module"
        }
        $methodCount += $blocks.Count
        $projects += New-ExampleProject "Api_$module" $module ($blocks -join "`n")
        $calls = Get-DirectCalls $file.FullName $blocks
        Set-Content "$workspace/Api_$module/DirectCalls.cs" $calls -Encoding UTF8
    }
    $pages = @(Get-ChildItem "$root/docs/api/*.md" | Where-Object {
        (Get-Content $_.FullName -Encoding UTF8 -TotalCount 1) -like '# InduLink* 方法参考'
    })
    if (!$methodCount -or $pages.Count -ne $modules.Count) {
        throw 'Check API inventory in docs/api/README.md.'
    }
    dotnet new sln -n Examples
    if ($LASTEXITCODE) { throw 'Failed to create solution' }
    dotnet sln add @projects
    if ($LASTEXITCODE) { throw 'Failed to add examples' }
    dotnet build -c Release --nologo -v:q
    if ($LASTEXITCODE) { throw 'Example compilation failed' }
    Write-Host "Compiled $programCount programs and $methodCount API examples."
}
finally {
    Pop-Location
    $resolved = (Resolve-Path -LiteralPath $workspace).Path
    if ($resolved -eq $workspace -and (Split-Path $resolved -Leaf) -match '^InduLinkDocs-[0-9a-f-]{36}$') {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
