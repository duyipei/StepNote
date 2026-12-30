<p align="center">
  <strong>简体中文</strong> &nbsp; · &nbsp; <a href="README.en.md">English</a>
  &nbsp; &nbsp; / &nbsp; &nbsp;
  <a href="docs/guide.md">使用手册</a> &nbsp; · &nbsp;
  <a href="https://github.com/shark6438/StepNote/releases">版本下载</a> &nbsp; · &nbsp;
  <a href="https://github.com/shark6438/StepNote/issues">反馈问题</a>
</p>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/cover-zh-dark.png">
  <img width="100%" src="docs/assets/cover-zh.png" alt="StepNote 步骤贴：把教程变成 Windows 置顶清单。图中正在筛选本月数据，两个子步骤已完成一个。">
</picture>

<p align="center">
  <a href="https://github.com/shark6438/StepNote/releases/latest/download/StepNote-Setup.exe"><img src="docs/assets/install-zh.png" width="196" alt="下载 Windows 安装版"></a>
  &nbsp;
  <a href="https://github.com/shark6438/StepNote/releases/latest/download/StepNote.exe"><img src="docs/assets/portable-zh.png" width="196" alt="下载单文件便携版"></a>
</p>

<p align="center">
  <a href="https://github.com/shark6438/StepNote/releases/latest"><img src="https://img.shields.io/github/v/release/shark6438/StepNote?label=StepNote&amp;color=36694f" alt="最新版本"></a>
  <a href="https://github.com/shark6438/StepNote/actions/workflows/ci.yml"><img src="https://github.com/shark6438/StepNote/actions/workflows/ci.yml/badge.svg" alt="CI"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-667963" alt="MIT"></a>
  &nbsp; Windows 10 / 11 · x64
</p>

**StepNote 是一张可以勾选的桌面便笺。** 把教程或 AI 回复贴进来，清单就浮在你正在操作的软件旁边。临时去开会，回来还能接着上次那一步做。

本地分步不需要账号或密钥。想把一句目标拆成具体操作，可以在 [v2.2.0](https://github.com/shark6438/StepNote/releases/tag/v2.2.0) 里接入自己的 AI 服务。

## 先试一次，粘贴这段就行

启动 StepNote，按 <kbd>Alt</kbd> + <kbd>Q</kbd> 呼出浮窗。用 <kbd>Ctrl</kbd> + <kbd>N</kbd> 新建步骤草稿，把下面这段复制进去。

```text
1. 打开销售明细表
确认日期和金额列。
2. 筛选本月数据
   1. 选择日期范围
   2. 核对首尾日期
3. 导出工作簿
另存为新文件，保留原始数据。
```

你会得到首图里的 **3 个主步骤和 2 个子步骤**。勾掉第一步，再点右箭头看看第三步。进度仍是 **1/3**，翻看后面的内容不会替你打勾。

<details>
<summary><strong>几件事挤成了一步，怎么改？</strong></summary>

切到「段落」，把每个动作另起一行，加上 `1.`、`2.` 等编号，再切回「步骤」。也可以把鼠标移到某一行，点右侧的六点菜单，选择「标记为步骤」。按 <kbd>Tab</kbd> 降为子步骤，按 <kbd>Shift</kbd> + <kbd>Tab</kbd> 升回主步骤。当前支持一层子步骤。

</details>

## 浮窗挡住了「导出」？直接点过去

按 <kbd>Alt</kbd> + <kbd>W</kbd> 开启鼠标穿透。浮窗变淡，说明还在眼前，点击会落到下方应用。再按一次，就能继续勾选或拖动。

![穿透演示：浮窗遮住示例工作簿的导出按钮，按 Alt + W 后点击导出，再恢复浮窗操作](docs/assets/click-through.gif)

> 演示中的导出窗口是示例。StepNote 不会代你操作其他应用。忘了穿透快捷键时，双击托盘图标即可恢复。

## 有了教程就整理，只有目标就补全

在「… → AI 设置」添加服务并启用 AI。新建清单时，**勾选「使用 AI 分步」只影响这一份草稿**。不勾选就用本地规则，下一份草稿会回到你设置的默认值。

| 你手上有什么 | 选择 | StepNote 会做什么 |
| --- | --- | --- |
| 已经编好号的教程 | 本地分步 | 识别编号、标题和缩进。文字、截图和代码留在本机。 |
| 一整段没有换行的操作说明 | AI · 整理原文 | 按原文整理主步骤与子步骤，要求模型不添加任务。 |
| 一句话，例如「周五开一次远程例会」 | AI · 补全步骤 | 让模型建议需要做的事，例如确认时间、创建会议链接。 |

### 只想拆细其中一步

把鼠标移到「准备团队会议」上，点击右侧的 **✧**，或从六点菜单选「AI 细化」。补一句「两位同事远程参加」，预览时只勾选你想加的建议。

![单步细化示例：补充远程参会情况，过滤重复的预订会议室，选择创建会议链接和测试设备](docs/assets/refine.png)

上图用模拟回答展示选择过程。已有的两项保留，新增两项从未完成开始。**原本完成了 1 项，添加后进度就是 1/4。** 同名重复项在本地过滤，意思相近的建议由你取舍。

<details>
<summary><strong>连接服务、控制发送范围、查看原文与恢复上一版</strong></summary>

| 初次连接 | 每次粘贴前 |
| :---: | :---: |
| <img src="docs/assets/ai-settings.png" width="350" alt="管理多套服务并选择默认模式"> | <img src="docs/assets/draft-ai.png" width="288" alt="在新草稿里单独启用 AI 并指定模式"> |

1. 选择 DeepSeek、OpenAI、通义千问，或填写兼容接口。支持 OpenAI Chat Completions 和使用 Bearer 令牌的 Anthropic Messages 兼容服务。可以保存多套配置，切换当前服务。
2. 核对接收地址后填写自己的 API Key。「测试连接」会用内置示例发起请求，可能消耗额度。AI 和粘贴自动分析默认都关闭。
3. 新建清单时只发送本次提交的文字。细化时默认只发选中的步骤和补充文字，勾选「同时参考当前清单的其他步骤」才附带其他步骤的文字。图片和附件留在本机。
4. 模型可能遗漏细节。打开「… → 查看原文」核对或重新分析。确认替换前会显示预览，替换后可以恢复上一个版本及其勾选进度。新建时分析失败，可以重试或使用本地分步。

[完整配置说明](docs/guide.md#ai-智能分步) · [查看原文界面](docs/assets/ai-source.png)

</details>

## 把每天重复的事存成模板

把每月都要跑的流程点一下 **☆**，下次到「目录 → 收藏模板」点「开始」。新任务从零开始，上个月的记录还在。临时要记一个型号或一张截图，用 <kbd>Ctrl</kbd> + <kbd>M</kbd> 新建备忘录。

| 跟着命令操作 | 找回随手记下的内容 |
| :---: | :---: |
| <img src="docs/assets/code.png" width="352" alt="分步展示的 Bash 和 Python 代码，带语法高亮和整块复制"> | <img src="docs/assets/memos.png" width="352" alt="带有置顶、最近编辑和搜索框的备忘录目录"> |
| 支持 Markdown、语法高亮和整块复制。复制不会执行代码。 | 标题和正文都能搜索。输入关键词后按回车打开第一条结果。 |

## 留在桌面上的样子，由你选

点右下角「极简」，只看当前一步。需要腾地方时，点顶部向右的箭头，把浮窗收到屏幕边缘。四套主题都可以在「… → 切换主题」里直接试。

![极简窗口的四种主题，从左上到右下依次为石墨白、松叶绿、暖纸陶红、深炭灰](docs/assets/themes.png)

## 下载与常用快捷键

**[安装版](https://github.com/shark6438/StepNote/releases/latest/download/StepNote-Setup.exe)** 适合日常使用，安装到当前用户目录。**[便携版](https://github.com/shark6438/StepNote/releases/latest/download/StepNote.exe)** 是单个 EXE，双击即可运行。两者都自带运行环境，共用同一 Windows 用户的本机数据。

| 快捷键 | 操作 | 快捷键 | 操作 |
| --- | --- | --- | --- |
| `Alt + Q` | 呼出或隐藏 | `Alt + W` | 切换鼠标穿透 |
| `Ctrl + N` | 新建步骤 | `Ctrl + M` | 新建备忘录 |
| `Ctrl + O` | 打开目录 | `Ctrl + Enter` | 在光标处分步或分段 |

<details>
<summary><strong>下载校验、开机自启和本地备份</strong></summary>

- 程序尚未签名，Windows 可能显示 SmartScreen 提示。请从 [GitHub Releases](https://github.com/shark6438/StepNote/releases/latest) 下载，并对照同一版本的 [SHA256SUMS.txt](https://github.com/shark6438/StepNote/releases/latest/download/SHA256SUMS.txt) 核对文件。
- 右键托盘图标可设置「开机自动启动」或更改全局快捷键。点减号只会隐藏浮窗，退出请使用托盘菜单。
- 笔记、原文、上一版和图片保存在 `%LOCALAPPDATA%\StepNote\StepNote.db`。数据库没有额外加密。备份前从托盘退出，再复制整个数据目录。
- API Key 单独保存在 Windows 凭据管理器。换电脑需要重新输入。使用第三方服务前，请先确认待发送的内容适合分享。

</details>

---

[使用手册](docs/guide.md) · [更新日志](CHANGELOG.md) · [源码构建](docs/build.md) · [架构](docs/architecture.md) · [参与贡献](CONTRIBUTING.md) · [安全反馈](SECURITY.md) · [MIT 许可](LICENSE)
