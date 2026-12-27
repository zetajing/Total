# InduLink 版本与发布

## 准备版本

正式版本采用主版本、次版本、补丁版本三段数字。破坏兼容性时提升主版本，兼容的新功能提升次版本，兼容修复提升补丁版本。版本以根目录 Directory.Build.props 的 VersionPrefix 为准。程序集由 .NET SDK 生成文件版本，1.0.0 对应 1.0.0.0。

1. 在准备发布的分支更新 Directory.Build.props，在 CHANGELOG.md 顶部添加对应版本的二级标题和本次变更。按实际影响说明兼容性和升级步骤。
2. 在 Windows x64 安装 PowerShell 7 和 .NET 8 SDK，打开仓库根目录。下方命令读取当前版本，避免重复手填标签。
3. 检查改动，提交并推送到目标分支，确认分支 CI 成功。检查工作区干净、当前提交正确、版本高于全部已发布的正式版，最后才推送标签。不要重复使用、删除或移动已发布标签。

```powershell
[xml]$props = Get-Content ./Directory.Build.props -Raw
$tag = 'v' + $props.Project.PropertyGroup.VersionPrefix
./tools/New-Release.ps1 -Tag $tag -CheckOnly
git status -sb
git log -1 --oneline
git tag -a $tag -m "InduLink $tag"
if ($LASTEXITCODE) { throw '创建标签失败' }
git push origin "refs/tags/$tag"
```

## 触发与权限

- 所有分支推送都会编译和测试。仅 master 分支推送会打包并发布开发预览版。其他分支推送、面向 master 的拉取请求和手动运行均跳过发布包制作和发布。
- 仅推送 v 开头的标签会触发正式发布。必须严格匹配 vX.Y.Z、版本号与更新记录。不支持使用预发布后缀发布正式版。
- Windows 构建 SDK、应用、Demo 和 Snap7，Linux 使用临时 MySQL、SQL Server 做集成测试。独立 Windows 打包任务还会验证文档示例、解压重建、DLL 版本和哈希。真实设备测试不属于此发布流程。
- 三个测试任务和打包任务全部成功后，独立发布任务使用内置 GITHUB_TOKEN 的 contents: write 权限。它只读取已验证的构建产物，不运行仓库中的构建代码。建议限制 v* 标签创建权限，仅允许发布维护者操作。
- 任务检查版本递增，创建草稿并上传附件，再回读并核对哈希，最后公开并检查 latest。维护者可在 [Actions](https://github.com/zetajing/Total/actions) 查看日志，在 [Releases](https://github.com/zetajing/Total/releases) 选择旧版本。

## 开发预览版

推送到 master（包括合并开发分支）后，三组测试和打包校验全部成功才会自动更新[开发预览版](https://github.com/zetajing/Total/releases/tag/dev-latest)。工作流按运行编号防止旧构建覆盖新版。仅移动 dev-latest 标签，正式标签保持不变。预览版标记为 Pre-release，正式版保留 Latest。

预览版沿用当前基础版本号。追溯具体构建时请保存发布页上的提交号和 SHA256.txt。附件分批更新，下载期间如遇校验失败，请等发布任务结束后重新下载整套文件。若上传中断，先检查 Actions 日志，再重跑失败的发布任务。

## 发布附件

| 文件 | 用途 |
| --- | --- |
| DLL.zip | Windows x64 分类 DLL、依赖和引用说明 |
| WinForms.zip | 单独示例包、编译程序、源码和专题手册 |
| Documentation.zip | docs、首页、版本记录和 DLL 使用说明。指向仓库源码的链接需在对应版本源码目录里打开。 |
| SHA256.txt | 上述三个压缩包的 SHA-256 |

下载四个文件并放入同一目录后执行以下校验。

```powershell
$ErrorActionPreference = 'Stop'
foreach ($line in Get-Content ./SHA256.txt) {
    $expected, $name = $line -split '  ', 2
    if ((Get-FileHash -LiteralPath $name -Algorithm SHA256).Hash -ne $expected) {
        throw "校验失败 $name"
    }
    Write-Host "通过 $name"
}
```

## 本地预演和失败处理

执行以下命令只在本机编译、打包和校验。选择未使用过的短路径，避免 Windows 路径过长。可上传的附件位于输出目录下的 assets，notes.md 为发布说明。

```powershell
./tools/Test-DocExamples.ps1
[xml]$props = Get-Content ./Directory.Build.props -Raw
$tag = 'v' + $props.Project.PropertyGroup.VersionPrefix
./tools/New-Release.ps1 -Tag $tag -OutputDirectory "artifacts/check-$(Get-Date -Format yyyyMMddHHmmss)"
```

临时网络或运行器失败时，先检查 Actions 日志和 Releases 列表。无草稿时可重跑失败任务。若有同名未发布草稿，先核对所属提交和附件，确认是本次失败遗留后由维护者清理草稿，保留 Git 标签，再重跑。已公开的版本不覆盖。代码或包内容需要修正时使用新补丁版本。
