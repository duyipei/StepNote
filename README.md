<div align="center">

# StepNote · 步骤贴

**把教程放在手边，做完一步，勾掉一步。**

Windows 桌面浮窗 · Markdown 代码高亮 · 本地保存

[**下载 Windows x64 版**](https://github.com/Shark6438/StepNote/releases/latest/download/StepNote.exe)　·　[使用手册](docs/guide.md)　·　[English](README.en.md)　·　[反馈问题](https://github.com/Shark6438/StepNote/issues)

<img src="docs/assets/tour.gif" width="100%" alt="StepNote 演示：呼出浮窗，粘贴月报教程，勾选第一步，切换极简模式，完成任务，再从模板开始一次新的月报">

[查看静态图](docs/assets/tour.png)　·　[版本记录](CHANGELOG.md)　·　[从源码构建](docs/build.md)

</div>

## 让说明跟着工作走

照着一段长回复配置环境时，你可能刚切回终端，就忘了接下来要复制哪条命令。按 <kbd>Alt</kbd> + <kbd>Q</kbd> 把 StepNote 放在终端旁边，粘贴整段回复。命令可以单独复制，步骤可以逐项勾选。想提前看看第三步？翻过去就好，第二步依然留着。

**窗口挡住了按钮？** 按 <kbd>Alt</kbd> + <kbd>W</kbd>。浮窗变淡，鼠标直接操作下面的软件。再按一次，回来继续编辑。

<table>
<tr>
<td width="50%" valign="top">

### 读代码，也读说明

带语言标记的 Markdown 代码块会分色显示。复制按钮只复制代码，不会执行命令。

<img src="docs/assets/code.png" alt="在同一篇教程里查看 Bash 和 Python 代码高亮" width="100%">

</td>
<td width="50%" valign="top">

### 留下常用的流程

常做的工作存成模板，每次从零开始。临时想法和截图放进备忘录，按标题或正文搜索。

<img src="docs/assets/memos.png" alt="置顶备忘录和按最近编辑排列的笔记目录" width="100%">

</td>
</tr>
</table>

## 试一遍

1. 从 [Releases](https://github.com/Shark6438/StepNote/releases/latest) 下载 `StepNote.exe`，放到常用目录后双击启动。适用于 Windows 10 / 11 x64，已包含 .NET 运行环境。当前版本未做数字签名。
2. 复制下面的示例，单击浮窗正文，按 <kbd>Ctrl</kbd> + <kbd>V</kbd>。在「步骤」模式下，你会看到三个勾选框。
3. 勾选第一步，切到「极简」，用左右箭头翻步。切回全文，进度仍然是 1/3。

```markdown
1. 打开销售明细表
确认日期和金额列。
2. 筛选本月数据
检查首尾日期，排除跨月记录。
3. 导出工作簿
另存为新文件，保留原始数据。
```

没有编号的长文可以切换到「段落」阅读。需要重新分步时，调整换行再切回来。识别使用本地规则，复杂列表可能需要手动修正，改写过的步骤可能需要重新勾选。

## 常用快捷键

| 范围 | 按键 | 动作 |
| --- | --- | --- |
| 全局 | <kbd>Alt</kbd> + <kbd>Q</kbd> | 显示或隐藏浮窗 |
| 全局 | <kbd>Alt</kbd> + <kbd>W</kbd> | 开关鼠标穿透 |
| 窗口内 | <kbd>Ctrl</kbd> + <kbd>N</kbd> / <kbd>M</kbd> | 新建步骤 / 备忘录 |
| 窗口内 | <kbd>Ctrl</kbd> + <kbd>O</kbd> | 打开目录 |
| 编辑时 | <kbd>Ctrl</kbd> + <kbd>Enter</kbd> | 在光标处分步或分段 |

全局按键有冲突时，从托盘右键菜单打开「快捷键设置」。穿透后忘记快捷键，双击托盘图标就能恢复操作。

## 数据放在哪里？

StepNote 使用本机 SQLite 数据库，路径为 `%LOCALAPPDATA%\StepNote\StepNote.db`。应用不持续监听剪贴板，只有主动按下粘贴快捷键才读取内容。无需账号、云同步或 AI 密钥。仅含网页链接的图片不会自动下载，可以另贴一张截图。

数据库没有额外加密。备份前先从托盘退出，再复制整个数据目录。提交问题时，请用示例文字替换真实的账号、日志和业务截图。

---

[详细使用说明](docs/guide.md) · [构建与验证](docs/build.md) · [第三方组件](third-party/README.md) · [MIT 许可证](LICENSE)
