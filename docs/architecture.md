# 架构说明

StepNote 是一个单进程 WPF 桌面应用，使用本地 SQLite 存储数据，不依赖服务端。源码以命名空间 `StepNote` 下的目录分层组织，目标是让新增规则、存储能力或界面部分时能明确改哪一层。

## 依赖方向

```
App ──> UI ──> Core
 │       ├──> Data ──> Core
 │       ├──> Platform
 │       └──> Services
 └──> Verify ──> 上述各层
```

- `Core` 不引用 WPF、数据库或注册表，可直接单元测试。
- `Data` 只负责持久化，不包含界面逻辑。
- `Platform` 封装 Windows 系统调用（P/Invoke、全局热键、HKCU 启动项）。
- `Services` 封装外部网络请求，例如 GitHub 最新版本检查。
- `UI` 负责交互与显示；`Verify` 只在 `--verify` 动作中运行。
- 测试项目只能访问公开类型和通过 `InternalsVisibleTo` 暴露的内部实现，不启动真实窗口。

## 目录职责

### App

- `Program.cs`：入口。解析 `--verify`、`--tray`、`--remove-startup`，单实例互斥锁，初始化 SQLite provider，创建主窗口或托盘。
- `AppPaths.cs`：本机数据目录 `%LOCALAPPDATA%\StepNote`，验证模式使用当前目录下独立数据库。
- `AppInfo.cs`：版本号、仓库地址和发行页链接。

### Core

- `Models.cs`：`Part`、`Note`、`Prefs` 等核心数据结构及序列化。
- `Import.cs`：步骤拆分、Markdown / HTML 粘贴导入、代码块围栏、shell 命令合并等本地规则。

新增导入规则时优先改这里，并在 `tests/StepNote.Tests/ImportTests.cs` 添加不依赖界面的样例测试。

`Ai.cs` 定义不含密钥的配置、两级清单校验、子步骤去重和单版恢复。原文与上一版随 Note 保存，不递归保存历史。

### Data

- `Store.cs`：SQLite 架构与读写，保存笔记、图片、模板、备忘录、设置和执行记录。

### Platform

- `Native.cs`：窗口句柄、点击穿透、跨进程唤回等原生调用。
- `HotkeyRegistration.cs`：全局快捷键注册与释放。
- `StartupRegistration.cs`：当前用户登录自启项。`RunKeyPath`、`ValueName`、`TrayArgument` 为常量；`IsEnabled` 仅当启动项精确指向当前可执行文件时为真；`RepairStaleEntry` 只在旧目标文件不存在时修复，避免便携版接管已安装版启动项；`ParseExecutablePath` 兼容手工编辑的历史格式。

- `AiCredentials.cs` 使用 Windows 通用凭据。凭据目标包含配置 ID 和服务协议、完整端点的摘要。

### Services

- `UpdateChecker.cs`：请求 GitHub 最新发行版，解析标签并比较版本。网络失败由调用方提示，不阻塞主流程。

- `AiClient.cs` 发送兼容 Chat Completions 或 Messages 的请求，禁用自动重定向。验证完成标记和返回结构后才构建步骤。

### UI

- `PanelWindow.cs`：窗口组合与事件路由；其余文件以 partial 方式拆分职责。
- 界面样式集中在 `Theme.xaml`，由 `Program.cs` 加载。`Appearance.cs` 定义四套配色、阅读字体和主题菜单，启动时读取 `Prefs.Theme`。切换时更新绑定的画刷与动态字体资源，保留原编辑器和撤销历史。共享按钮和图标在 `Controls.cs`，空白页在 `Welcome.cs`。
- `Editor.cs` 负责编辑、粘贴、勾选和步骤排序。`StepRows.cs` 根据排版后的行坐标绘制当前步骤背景和连接线。
- `Library.cs`：保存、检索、模板和任务。
- `DirectoryView.cs`：目录分栏、备忘录、搜索、置顶和复制。
- `Layout.cs` / `Frame.cs` / `Details.cs`：窗口布局、缩放、贴边、极简模式和外观。
- `Navigation.cs` / `ParagraphNavigation.cs` / `Modes.cs`：翻步、段落导航、步骤与段落切换、自动分步。
- `MarkdownView.cs` / `Syntax.cs`：Markdown 预览、代码高亮、整块复制。
- `TrayIcon.cs`：托盘图标和菜单；菜单项的显示与禁用状态在这里集中处理。

- `AiControls.cs` 提供适配主题的弹窗控件。`AiSettings.cs` 管理服务。`AiFlow.cs` 检查目标笔记、编辑版本、取消状态和当前服务。`AiReview.cs` 处理输入、预览和选择。

### Verify

- `Verify.cs`：`StepNote.exe --verify` 的桌面断言，包括导入、导航、窗口行为、启动项临时注册表、版本比较和截图输出。它使用 `verification-data` 下的随机独立数据库。

- `VerifyAi.cs` 用独立测试库和模拟响应验证分步、取消、去重、恢复、界面尺寸和四套主题。测试过程不向模型发送笔记。

## 扩展功能时的建议

1. 明确改动属于哪一层：纯规则进 `Core`，持久化进 `Data`，系统能力进 `Platform`，外部请求进 `Services`，交互进 `UI` 的对应 partial。
2. 新规则先写单元测试；涉及窗口、托盘或注册表改动时同步更新 `Verify/Verify.cs` 的断言。
3. 新增系统集成时提供独立、可清理的测试入口，例如注册表测试使用临时子键；不要测试真实用户启动项。
4. 主窗口 `PanelWindow` 如果继续变大，优先新建职责清晰的 partial 文件（例如按功能命名），不要在已有文件里混入无关逻辑。
5. 新依赖需要先在 issue 中说明用途和替代方案，并更新 `third-party/README.md`。
6. 完成改动后运行构建、测试和 `scripts/verify.ps1`，具体命令见[构建说明](build.md)。
