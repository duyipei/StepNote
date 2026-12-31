# 构建 StepNote

在 Windows x64 上使用 .NET 9 SDK。首次还原依赖需要 NuGet 网络连接。仓库根目录包含解决方案 `StepNote.sln`。

## 常用命令

    dotnet restore StepNote.sln
    dotnet build StepNote.sln -c Release
    dotnet test tests/StepNote.Tests/StepNote.Tests.csproj -c Release
    dotnet publish src/StepNote/StepNote.csproj -c Release -p:DebugType=None -p:DebugSymbols=false -o dist

运行 `dist\StepNote.exe`。Windows 系统的 `winsqlite3.dll` 提供 SQLite 引擎。

如果需要在受限目录（例如低完整性进程、沙箱或某些同步盘目录）中运行单元测试、桌面验证或安装包，请先把 `tests\StepNote.Tests\bin\Release\net9.0-windows`、`dist\StepNote.exe` 或 `dist\StepNote-Setup.exe` 复制到普通用户目录或 `%TEMP%` 再执行。测试宿主、单文件程序和安装器需要正常权限来启动子进程、解压运行组件和读写当前用户的注册表启动项。

## 目录分层

源码按职责分为七层，依赖方向见[架构说明](architecture.md)：

- `src/StepNote/App`：进程入口、命令行参数（`--verify`、`--tray`、`--remove-startup`）、路径与版本信息。
- `src/StepNote/Core`：数据模型、Markdown / HTML / 纯文本导入和自动分步规则，不依赖 UI 与数据库。
- `src/StepNote/Data`：SQLite 数据库、笔记、图片、模板和执行记录读写。
- `src/StepNote/Platform`：窗口原生调用、全局热键、当前用户登录自启注册表。
- `src/StepNote/Services`：GitHub 版本检查和版本比较等外部服务。
- `src/StepNote/UI`：WPF 浮窗及其 partial 文件（编辑、目录、布局、导航、Markdown、代码高亮）、托盘图标和快捷键对话框。
- `src/StepNote/Verify`：独立的桌面验证，覆盖数据库、导入、导航、穿透和托盘相关断言。

测试项目位于 `tests/StepNote.Tests`，覆盖导入规则、版本检查和启动项注册表读写（使用独立测试键，不触碰真实 `Run` 项）。

## 回归验证

先关闭正在运行的 StepNote，以便验证默认热键是否空闲。在可写的测试文件夹执行：

    powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -Exe .\dist\StepNote.exe

脚本会在当前目录建立独立的 `verify-run` 工作目录，短暂打开测试窗口，需正常的交互桌面。使用工作目录内 `verification-data` 下的独立数据库和模拟粘贴事件，不修改系统剪贴板。退出码 0 且生成 `verify.log` 表示断言通过，成功时还输出若干界面截图；失败时检查同目录的 `failure.txt`。

原生命中测试检查 `WindowFromPoint` 返回的窗口句柄，不自动驱动第三方应用或真实点击；不同电脑仍需人工检查窗口缩放、热键冲突、DPI 缩放及剪贴板格式。日常人工检查清单见[贡献指南](../CONTRIBUTING.md)。

## 发布和安装包

版本号在 `src/StepNote/StepNote.csproj` 的 `Version` 中，发布前同步更新 `CHANGELOG.md`。安装包通过 [Inno Setup](https://jrsoftware.org/isinfo.php) 6 或更高版本编译（可用 `winget install JRSoftware.InnoSetup` 安装）。

本地一次完成测试、发布、安装包和校验文件：

    powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\build-release.ps1 -Version 2.2.1

脚本会检查参数版本与 csproj 一致，运行单元测试，发布单文件便携版到 `dist\StepNote.exe`，调用 `installer\StepNote.iss` 生成 `dist\StepNote-Setup.exe`，并写入 `dist\SHA256SUMS.txt`。可选参数：

- `-SkipTests`：跳过单元测试。
- `-SkipInstaller`：只生成便携版和校验文件。
- `-VerifyDesktop`：把便携版复制到临时普通权限目录后运行 `scripts\verify.ps1`。

安装包按当前用户安装到 `{localappdata}\Programs\StepNote`，无需管理员权限；卸载时调用 `StepNote.exe --remove-startup`，仅当登录启动项仍指向该副本时删除它，不删除用户数据。

## CI 与自动发布

- `.github/workflows/ci.yml` 在推送到 `main`、拉取请求和手动触发时运行还原、构建、单元测试和单文件发布，并上传保留 7 天的便携版构建产物。
- `.github/workflows/release.yml` 在推送 `v*` 标签时运行。它安装 Inno Setup，执行 `scripts/build-release.ps1`，生成便携版、安装包和 `SHA256SUMS.txt`，再用 `GITHUB_TOKEN` 创建或更新对应 GitHub Release。

发布新版本的步骤：更新 `Version` 与 `CHANGELOG.md`，提交并推送，然后 `git tag vX.Y.Z && git push origin vX.Y.Z`，最后在 GitHub Actions 查看 Release 工作流结果。
