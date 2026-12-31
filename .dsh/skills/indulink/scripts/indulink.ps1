param(
    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]]$Arguments
)

$ErrorActionPreference = 'Stop'
# 仓库根目录：.dsh/skills/indulink/scripts -> 上溯 4 层。
$repo_root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..')).Path
$project = Join-Path $repo_root 'InduLink.Cli\InduLink.Cli.csproj'
$dll = Join-Path $repo_root 'InduLink.Cli\bin\Release\net8.0\InduLink.Cli.dll'

# 控制台统一 UTF-8，避免中文设备名和点位名乱码。
$OutputEncoding = [Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)

# 增量构建；成功时不输出构建日志，保证 stdout 只有 CLI 的 JSON 或文本。
$build_output = & dotnet build $project -c Release --nologo -v:q 2>&1
if ($LASTEXITCODE -ne 0) {
    $build_output | ForEach-Object { [Console]::Error.WriteLine($_) }
    exit $LASTEXITCODE
}

if ($null -eq $Arguments) { $Arguments = @() }
& dotnet $dll @Arguments
exit $LASTEXITCODE
