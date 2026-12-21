# 参与贡献

感谢你愿意改进 StepNote。请先搜索现有 issue 和拉取请求，避免重复工作；较大的功能或破坏性改动建议先开 issue 讨论方案。

## 开发环境

- Windows 10 / 11 x64
- .NET 9 SDK
- 可选：Inno Setup 6+（只在本地生成安装包时需要）

在仓库根目录执行：

    dotnet restore StepNote.sln
    dotnet build StepNote.sln -c Release
    dotnet test tests/StepNote.Tests/StepNote.Tests.csproj -c Release

测试宿主在低权限或受限目录下可能无法启动；遇到权限错误时，将测试输出目录复制到普通用户目录或 `%TEMP%` 再运行。桌面验证和安装包构建见[构建说明](docs/build.md)。

## 改动流程

1. 从 `main` 创建分支，提交信息尽量说明“改了什么、为什么改”。
2. 遵循[架构说明](docs/architecture.md)的分层：规则放 `Core`，持久化放 `Data`，系统能力放 `Platform`，界面放 `UI`。新增功能先在对应层写清职责，避免把逻辑堆进 `PanelWindow.cs`。
3. 为用户可见的行为补充或更新单元测试；涉及窗口、托盘、启动项、穿透等功能时更新 `Verify/Verify.cs`。
4. 添加依赖前请先开 issue 说明必要性；新第三方组件需要更新 `third-party/README.md`。
5. 更新文档：用户可见变化写入 `CHANGELOG.md` 和 `docs/guide.md`，构建或流程变化同步 `docs/build.md`。
6. 执行完整构建、单元测试和桌面验证：

       dotnet test tests/StepNote.Tests/StepNote.Tests.csproj -c Release
       powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify.ps1 -Exe .\dist\StepNote.exe

   没有交互桌面时请在拉取请求中说明未运行桌面验证。

## 代码风格

- 使用仓库现有的 C# / WPF 风格，启用可空引用类型，避免引入新的全局可变状态。
- 不提交 `bin/`、`obj/`、`dist/`、`verify-run/`、`verification-data/`、日志或本地数据库。
- 不提交签名证书、令牌或任何个人数据。
- 界面文本使用简体中文；面向开发者的文档可中英混排，但需保持术语一致。

## 提交拉取请求

请填写拉取请求模板，说明改动、验证方式和相关 issue。维护者可能会要求补充测试或拆分范围。参与本项目即表示同意遵守[行为准则](CODE_OF_CONDUCT.md)。

## 安全问题

不要通过公开 issue 报告漏洞，请按[安全策略](SECURITY.md)私下联系维护者。
