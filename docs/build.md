# 构建 StepNote

在 Windows x64 上使用 .NET 9 SDK。在仓库根目录执行以下命令。首次还原依赖需要 NuGet 网络连接。

    Set-Location src/StepNote
    dotnet restore
    dotnet publish -c Release --no-restore -p:DebugType=None -o publish

运行 publish\StepNote.exe。Windows 系统的 winsqlite3.dll 提供 SQLite 引擎。

## 文件

- Desktop.cs 包含主入口、托盘、全局热键、透明和穿透逻辑。普通模式完全不透明，穿透时自动淡化。
- Frame.cs 包含八向缩放、尺寸预设和勾选框样式。Layout.cs 包含浮窗、工具栏和显示模式。
- Editor.cs 实现编辑、粘贴、勾选和排序。
- Data.cs 定义数据模型、导入规则和本地数据库读写。
- Library.cs 负责保存、检索、模板和任务。
- Verify.cs 运行独立的桌面验证。

## 回归验证

先关闭正在运行的 StepNote，以便验证默认热键是否空闲。在可写的测试文件夹执行下列 PowerShell 命令，将路径改成发布文件的实际路径。

    $p = Start-Process -FilePath .\publish\StepNote.exe -ArgumentList '--verify' -Wait -PassThru
    $p.ExitCode
    Get-Content verify.log

测试会短暂打开测试窗口，需正常的交互桌面。使用工作目录内 verification-data 下的独立数据库和模拟粘贴事件，不修改系统剪贴板。退出码 0 表示断言通过。成功时生成 verify.log 和 test.png，失败时检查 failure.txt。原生命中测试检查 WindowFromPoint 返回的窗口句柄，未自动驱动第三方应用或真实点击。不同电脑仍需检查窗口缩放、热键冲突、DPI 缩放及剪贴板格式。

DirectoryView.cs 实现目录分栏、备忘录、搜索、置顶和内容复制。测试另外输出目录和编辑页截图。
Navigation.cs 提供全文定位、极简导航、按行分步和勾选状态显示。
Modes.cs 负责每份笔记的步骤 / 段落切换、原文与进度恢复以及自动分步。
ParagraphNavigation.cs 负责段落导航和 Ctrl+Enter 分段。使用 --tray 启动到托盘。
MarkdownView.cs 使用 Markdig 和 WPF 原生控件作本地 Markdown 预览。
Details.cs 内容为矢量图标、标题栏和窗口边栏外观。
Syntax.cs 使用 AvalonEdit 编辑代码，提供本地语法高亮。
