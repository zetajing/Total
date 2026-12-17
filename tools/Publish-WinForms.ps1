param([Parameter(Mandatory)][string]$OutputDirectory)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$release = (Resolve-Path $OutputDirectory).Path
$samples = Join-Path $root 'samples'
$modules = Join-Path $release 'modules'
$examples = New-Item -ItemType Directory -Path (Join-Path $release 'examples')
$packages = New-Item -ItemType Directory -Path (Join-Path $release 'packages')

function Export-Example($project) {
    $name = $project.BaseName
    $target = New-Item -ItemType Directory -Path (Join-Path $examples.FullName $name)
    [xml]$xml = Get-Content -LiteralPath $project.FullName -Raw
    $reference = $xml.Project.ItemGroup.ProjectReference.Include
    $module = [IO.Path]::GetFileNameWithoutExtension($reference) -replace '^InduLink\.(Protocols\.)?', ''
    Write-Host "$name -> $module"
    Copy-Item (Join-Path $modules $module) (Join-Path $target.FullName 'lib') -Recurse
    Copy-Item (Join-Path $project.DirectoryName '*.cs') $target.FullName
    if ($xml.Project.ItemGroup.Compile) {
        # 从项目声明的共享目录复制，TCP 收发示例和原有单点示例使用不同窗体。
        $shared = Join-Path $project.DirectoryName $xml.Project.ItemGroup.Compile.Include
        Copy-Item $shared $target.FullName
    }

    # 将共享源码直接放进示例，解压后无需 SDK 源码。
    $path = Join-Path $target.FullName $project.Name
    $import = $xml.CreateElement('Import')
    $import.SetAttribute('Project','lib/InduLink.props')
    $null = $xml.Project.ReplaceChild($import, $xml.Project.ItemGroup)
    $platform = $xml.CreateElement('PlatformTarget')
    $platform.InnerText = 'x64'
    $null = $xml.Project.PropertyGroup.AppendChild($platform)
    $xml.Save($path)

    dotnet build $path -c Release -v:q -p:NuGetAudit=false
    if ($LASTEXITCODE) { throw "Build failed: $name" }
    $files = Get-ChildItem $target.FullName -Exclude 'obj'
    Compress-Archive -LiteralPath $files.FullName -DestinationPath "$($packages.FullName)/$name.zip"
}

foreach ($project in Get-ChildItem "$samples/*WinForms/*.csproj") {
    Export-Example $project
}
Copy-Item (Join-Path $samples 'README.md') $release
Compress-Archive -LiteralPath $modules,"$release/DLL-README.md" -DestinationPath "$release/DLL.zip"
Compress-Archive -Path "$release/packages/*.zip","$release/README.md" -DestinationPath "$release/WinForms.zip"
Get-FileHash "$release/*.zip","$release/packages/*.zip" | ForEach-Object {
    $relative = [IO.Path]::GetRelativePath($release, $_.Path)
    "$($_.Hash)  $relative"
} | Set-Content "$release/SHA256.txt" -Encoding UTF8
