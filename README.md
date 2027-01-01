<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/cover-zh-dark.png">
  <img src="docs/assets/cover-zh.png" width="100%" alt="StepNote 步骤贴 · 把教程变成浮窗清单，做一步，勾一步。">
</picture>

<p align="center">
  <strong>简体中文</strong> &nbsp; / &nbsp; <a href="README.en.md">English</a>
  &nbsp; · &nbsp; <a href="https://github.com/shark6438/StepNote/releases/latest">最新版本</a>
  &nbsp; · &nbsp; <a href="docs/guide.md">使用手册</a>
  &nbsp; · &nbsp; <a href="https://github.com/shark6438/StepNote/issues">反馈问题</a>
  &nbsp; · &nbsp; <a href="LICENSE">MIT</a>
</p>

**StepNote 把教程或 AI 回复拆成可勾选的步骤，置顶在你正在用的软件旁边。** 浮窗挡住按钮时，鼠标可以直接穿过去。中途离开，回来还能从上次的进度继续。本地分步无需账号或密钥。

## 安装

Windows 10 / 11 x64 · 自带 .NET 运行环境 · 两种版本共用本机笔记

<p align="center">
  <a href="https://github.com/shark6438/StepNote/releases/latest/download/StepNote-Setup.exe"><img width="196" src="docs/assets/install-zh.png" alt="下载 Windows 安装版"></a>
  &nbsp;
  <a href="https://github.com/shark6438/StepNote/releases/latest/download/StepNote.exe"><img width="196" src="docs/assets/portable-zh.png" alt="下载单文件便携版"></a>
</p>

![StepNote 使用演示：粘贴教程、自动分步、勾选、翻步、切到极简窗口，再从模板开始新任务。](docs/assets/walkthrough-zh.gif)

<p align="center"><sub>13 秒看完一次操作 &nbsp; · &nbsp; <a href="docs/assets/example-zh.png">查看静态图</a> &nbsp; · &nbsp; <a href="https://github.com/shark6438/StepNote/releases/latest/download/SHA256SUMS.txt">SHA-256</a> &nbsp; · &nbsp; <a href="https://github.com/shark6438/StepNote/releases">全部版本</a></sub></p>

**[安装版](https://github.com/shark6438/StepNote/releases/latest/download/StepNote-Setup.exe)** 适合每天使用。运行 `StepNote-Setup.exe`，安装到当前用户目录，无需管理员权限。**[便携版](https://github.com/shark6438/StepNote/releases/latest/download/StepNote.exe)** 只有一个 EXE，放到常用目录，双击即可运行。

**想登录后自动启动？** 在安装向导的「Additional tasks」勾选 **Start StepNote in the system tray when I sign in**。首次安装默认不勾选。安装后也可以右键托盘图标切换「开机自动启动」。登录后按 <kbd>Alt</kbd> + <kbd>Q</kbd> 呼出浮窗。[启动延迟与排查](docs/guide.md#登录自启与更新)

<details>
<summary>安装、升级、卸载与下载校验</summary>

- 安装版会添加开始菜单快捷方式，桌面快捷方式可选。便携版不注册卸载信息。
- 升级前右键托盘图标退出，再运行新版安装程序或替换便携版。两个版本都读取同一 Windows 用户的本机数据库。
- 在 Windows「设置 → 应用」卸载安装版时，会移除程序、快捷方式和仍指向该副本的登录启动项，保留本机数据。
- 程序尚未签名，Windows 可能显示 SmartScreen 提示。请从 [GitHub Releases](https://github.com/shark6438/StepNote/releases/latest) 下载，在 PowerShell 运行 `Get-FileHash .\StepNote-Setup.exe -Algorithm SHA256`，对照同一版本的 [SHA256SUMS.txt](https://github.com/shark6438/StepNote/releases/latest/download/SHA256SUMS.txt)。便携版请将文件名换成 `StepNote.exe`。

</details>

[分步与纠错](#分步与纠错)　·　[鼠标穿透](#鼠标穿透)　·　[AI 分步](#ai-分步)　·　[日常工作](#日常工作)　·　[工具对比](#工具对比)　·　[快捷键](#快捷键)

## 分步与纠错

**按 <kbd>Alt</kbd> + <kbd>Q</kbd> 呼出浮窗，按 <kbd>Ctrl</kbd> + <kbd>V</kbd> 粘贴。** StepNote 会在本机识别编号、步骤标题和项目符号，把说明、代码和截图留在对应的步骤旁边。

<details>
<summary><strong>复制这段月报教程，试试 3 个主步骤和 2 个子步骤</strong></summary>

按 <kbd>Ctrl</kbd> + <kbd>N</kbd> 新建草稿，选择「步骤」，粘贴下面的文字。

```text
1. 打开销售明细表
确认日期和金额列。
2. 筛选本月数据
   1. 选择日期范围
   2. 核对首尾日期
3. 导出工作簿
另存为新文件，保留原始数据。
```

勾选第一步，再点右箭头看第二步。标题旁的 **2/3** 表示你在看哪一步，进度条旁的 **1/3** 表示你做完了几步。清单有 2 到 12 步时，还能直接点击进度条的某一段跳转。

</details>

**三个动作只出现一个勾选框？** 例如「打开文件，筛选本月数据，导出工作簿」写在同一行，程序可能把它当作一步。切到「段落」，给每个动作换行、加编号，再切回「步骤」。

![从一行原文到三个可勾选的步骤，中间在段落模式里换行并编号](docs/assets/repair-zh.png)

- **少拆或多拆了一行**　悬停后点右侧的六点菜单，选择「标记为步骤」或「取消步骤标记 / 并入上一段」。按住六点图标还能拖动排序。
- **主步骤下面还有小步骤**　带缩进的编号和项目符号可以形成一层子步骤。用 <kbd>Tab</kbd> 降级，<kbd>Shift</kbd> + <kbd>Tab</kbd> 升级。点主步骤右侧的进度箭头，或双击主步骤空白处，只看这一组。按 <kbd>Esc</kbd> 返回。

## 鼠标穿透

浮窗正好挡住了「导出」。按一次 <kbd>Alt</kbd> + <kbd>W</kbd>，浮窗变淡，再点原来的位置，就能把点击交给下方应用。**再按一次，恢复勾选、编辑和拖动。**

![鼠标穿透示意动图。开启后鼠标点到下方窗口的导出按钮，随后显示已导出](docs/assets/click-through.gif)

示例中的导出窗口用于演示。StepNote 不会代你执行操作。穿透时无法拖动浮窗，忘记快捷键可以双击托盘图标恢复。

## AI 分步

**[v2.2.0 新增](https://github.com/shark6438/StepNote/releases/tag/v2.2.0)**　先在「… → AI 设置」添加服务并启用。新建草稿时，粘贴按钮上方的「使用 AI 分步」让你决定这一次是否发送文字。下次新建会回到设置中的默认值。

| 你准备粘贴什么 | 选择 | 得到什么 |
| --- | --- | --- |
| 已经编好号的教程 | 不勾选 | 按本地规则分步，不发送文字 |
| 一整段没有编号的操作说明 | 整理原文 | 要求模型按原文分组，不额外添加任务 |
| 「周五开一次远程例会」 | 补全步骤 | 让模型建议准备事项，例如确认时间、创建会议链接 |

### 做到一半，只想把某一步拆细

鼠标移到「准备团队会议」上，点击右侧的 **✧** 或在六点菜单选择「AI 细化」。补一句「两位同事远程参加」，再从预览中挑选需要的操作。

![单步细化：已有两项，过滤重复的预订会议室，选中创建链接和测试设备](docs/assets/refine.png)

示例使用模拟回答。StepNote 在本机过滤完全重复的子步骤。原来两项已完成一项，选中两条建议后，进度变为 **1/4**。已有的勾选一直保留。

<details>
<summary><strong>接入服务、控制发送范围和恢复上一版</strong></summary>

| 配置服务 | 本次草稿 |
| :---: | :---: |
| <img src="docs/assets/ai-settings.png" width="337" alt="选择当前服务与默认分析模式"> | <img src="docs/assets/draft-ai.png" width="279" alt="单独开启本次 AI 分步并选择模式"> |

1. 预设 DeepSeek、OpenAI、通义千问，也支持 OpenAI Chat Completions 和使用 Bearer 令牌的 Anthropic Messages 兼容接口。核对地址，填写自己的 API Key 和模型名称，可保存并切换多套配置。
2. AI 和粘贴自动分析默认关闭。「测试连接」只发送内置示例，可能消耗额度。勾选 AI 分步后，往空白步骤草稿正文粘贴文字才会自动发送。图片、附件和其他笔记留在本机。
3. 单步细化默认只发该步骤和补充内容。只有勾选「同时参考当前清单的其他步骤」才附带其他步骤的文字。等待期间修改了正文，会先让你预览。
4. 模型可能遗漏细节。点击「… → 查看原文」核对或重新分析。确认替换后可以恢复上一版的编辑与勾选进度。新建时请求失败，可重试或使用本地分步。

[完整设置说明](docs/guide.md#ai-智能分步) · [查看原文界面](docs/assets/ai-source.png)

</details>

## 日常工作

**让命令和说明待在一起。** Markdown 支持标题、引用、列表和代码块。标注语言后可以查看语法高亮，点「复制」取走整块代码。StepNote 只复制，不执行。

![深炭灰主题下的命令清单与暖纸陶红主题下的备忘录目录](docs/assets/tools-zh.png)

**下月再做一次。** 点击底栏的 **☆** 收藏流程，按 <kbd>Ctrl</kbd> + <kbd>O</kbd> 打开目录，在「收藏模板」里点「开始」。每次运行各有一份进度，上个月的记录仍在。

**临时记下一个地址、一张截图。** 按 <kbd>Ctrl</kbd> + <kbd>M</kbd> 打开备忘录。常用项可以置顶，搜索同时匹配标题和正文，按回车打开第一条结果。[代码示例](docs/assets/code.png) · [备忘录目录](docs/assets/memos.png)

### 加上截止日期，到点提醒

笔记和单个步骤都可以带截止日期。点标题下方的日期位置，或在「… → 设置截止日期」选择预设（今天 18:00、明天 09:00、下周一 09:00 等），也可以直接输入「3月5日 18:00」「明天下午3点」。到点前，Windows 通知中心会弹出提醒；点通知即可回到对应笔记。目录会把有截止日期的笔记排在前面，并按时间先后排列。

需要和系统日历一起用时时，打开「提醒与日历」：

- **提醒**：到点时，StepNote 会在屏幕右下角弹出自己的提醒窗（始终置顶），显示到期内容，可点「知道了」或「打开笔记」；面板隐藏时还会补一个托盘气泡。可选提前 10 分钟 / 30 分钟 / 1 小时 / 3 小时 / 1 天提醒，并选择提醒一次或每次启动重新提醒。
- **复制全部截止日期**：内容是标准日历数据，粘贴到 **Windows 日历**（Outlook）即可生成日程。
- **导出 .ics 文件**：双击即可导入，或在任何日历应用里导入。程序也会在 `%LOCALAPPDATA%\StepNote\StepNote-截止日期.ics` 维持一份当前版本的日历文件，便于添加到日历。


### 只留当前一步，或者收到屏幕边缘

点「极简」缩成一小张提示。需要更多空间时，点顶部向右的箭头贴边，点边缘标签展开，也可以按住标签拖回工作区。在「… → 切换主题」选择配色和字体，重启仍然生效。

![四套极简窗口，分别是石墨白、松叶绿、暖纸陶红和深炭灰](docs/assets/themes.png)

## 工具对比

如果你经常在教程和操作窗口之间来回切换，StepNote 可以把「粘贴说明 → 逐步勾选 → 点到浮窗下面」放在同一块屏幕上。

| 使用场景 | **StepNote** | [Windows 便笺](https://support.microsoft.com/en-us/windows/apps/stickynotes/get-started-with-sticky-notes) | [Tinta](https://github.com/oipoistar/tinta) | [PinNotes](https://github.com/AleenaTahir1/Pin-Notes) |
| --- | --- | --- | --- | --- |
| 主要用途 | 跟着教程操作 | 随手记和跨设备查看 | Markdown / Mermaid 阅读编辑 | 桌面置顶便笺 |
| 保持置顶 | 支持 | 独立版不支持 | [支持](https://github.com/oipoistar/tinta/blob/master/CHANGELOG.md) | 支持 |
| 如何得到清单 | 粘贴编号、标题或项目符号 | 手动列出 | 打开含 `- [ ]` 的任务列表 | 编写 Markdown 待办 |
| 自动拆分普通说明 | 支持 | — | — | — |
| 穿透到下方应用 | `Alt + W` | — | — | — |
| 保存方式 | 本地 SQLite | 可用微软账户同步 | 本地文件 | 本机或 Obsidian 同步 |

<sub>依据各项目公开说明整理。「—」表示未找到对应操作的文档。Windows 便笺一栏指独立应用，[OneNote 的弹出便笺](https://techcommunity.microsoft.com/blog/microsoft_365blog/onenote%E2%80%99s-new-sticky-notes-feature-for-windows-receives-update/4240339)支持置顶。</sub>

**什么时候不必用 StepNote？** 只记几行、还要在手机上查看，可以用 Windows 便笺。已有排版完整的 Markdown 文档，专用阅读器更合适。只想把一张待办贴在桌角，置顶便笺就够了。

## 快捷键

![Alt Q 呼出或隐藏，Alt W 穿透，Ctrl N 新建步骤，Ctrl M 新建备忘录，Ctrl O 打开目录，Ctrl Enter 在光标处分步](docs/assets/keys-zh.png)

<kbd>Alt</kbd> + <kbd>Q</kbd> 和 <kbd>Alt</kbd> + <kbd>W</kbd> 是全局快捷键。遇到冲突，右键托盘图标打开「快捷键设置」。浮窗内按 <kbd>Ctrl</kbd> + <kbd>V</kbd> 粘贴文字或截图，按 <kbd>Ctrl</kbd> + <kbd>S</kbd> 立即保存。

<details>
<summary><strong>查看文字版快捷键与托盘操作</strong></summary>

| 快捷键 | 操作 | 快捷键 | 操作 |
| --- | --- | --- | --- |
| `Alt + Q` | 呼出或隐藏 | `Alt + W` | 切换鼠标穿透 |
| `Ctrl + N` | 新建步骤 | `Ctrl + M` | 新建备忘录 |
| `Ctrl + O` | 打开或关闭目录 | `Ctrl + Enter` | 在光标处分步或分段 |
| `Enter` | 在步骤行添加下一步 | `Shift + Enter` | 步骤内换行 |
| `Tab` | 降为子步骤 | `Shift + Tab` | 升为主步骤 |

- 勾选「开机自动启动」后，登录 Windows 时静默驻留托盘，无需管理员权限。也可从菜单打开登录启动目录。
- 点「检查更新…」会查询 GitHub 最新版本。有新版时，可选择打开下载页。
- 窗口右上角的减号只会隐藏浮窗。要完全关闭，请在托盘菜单点「退出 StepNote」。

</details>

## 本地数据与开发

笔记、图片、模板、原文和进度保存在 `%LOCALAPPDATA%\StepNote\StepNote.db`。数据库没有额外加密。**备份前先从托盘退出，再复制整个数据目录。** 只有主动粘贴时才读取剪贴板。

API Key 单独保存在本机 Windows 凭据管理器。换电脑需要重新填写。发送前请核对服务地址和文字内容，取消请求无法撤回已发送的内容。

项目使用 .NET 9、WPF 和 SQLite。源码按 `App`、`Core`、`Data`、`Platform`、`Services`、`UI` 和 `Verify` 分层。[从源码构建](docs/build.md) · [架构与扩展](docs/architecture.md) · [持续集成](https://github.com/shark6438/StepNote/actions/workflows/ci.yml)

<details>
<summary>旧版演示存档</summary>

[19 秒完整演示](docs/assets/tour.gif) · [粘贴前后对照](docs/assets/auto-split.png) · [手动纠错](docs/assets/split-repair.png) · [穿透开关对照](docs/assets/pass-through.png)

</details>

---

[使用手册](docs/guide.md) · [版本记录](CHANGELOG.md) · [贡献指南](CONTRIBUTING.md) · [行为准则](CODE_OF_CONDUCT.md) · [第三方组件](third-party/README.md) · [安全反馈](SECURITY.md) · [MIT 许可证](LICENSE)
