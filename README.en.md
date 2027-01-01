<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/cover-en-dark.png">
  <img src="docs/assets/cover-en.png" width="100%" alt="StepNote · Turn a guide into a floating checklist for Windows.">
</picture>

<p align="center">
  <a href="README.md">简体中文</a> &nbsp; / &nbsp; <strong>English</strong>
  &nbsp; · &nbsp; <a href="https://github.com/shark6438/StepNote/releases/latest">Latest release</a>
  &nbsp; · &nbsp; <a href="docs/guide.md">Guide (中文)</a>
  &nbsp; · &nbsp; <a href="https://github.com/shark6438/StepNote/issues">Feedback</a>
  &nbsp; · &nbsp; <a href="LICENSE">MIT</a>
</p>

**StepNote keeps the next step in sight while you work.** Paste a tutorial or an AI reply into an always-on-top window. Check off each action, click through to the app underneath, and resume where you stopped. Local splitting works without an account or API key.

## Install

Windows 10 / 11 x64 · Includes the .NET runtime · Simplified Chinese interface

<p align="center">
  <a href="https://github.com/shark6438/StepNote/releases/latest/download/StepNote-Setup.exe"><img width="196" src="docs/assets/install-en.png" alt="Download Windows installer"></a>
  &nbsp;
  <a href="https://github.com/shark6438/StepNote/releases/latest/download/StepNote.exe"><img width="196" src="docs/assets/portable-en.png" alt="Download single-file portable build"></a>
</p>

![StepNote walkthrough. Paste a guide, check a step, read ahead, switch to compact mode and start a fresh run.](docs/assets/walkthrough-en.gif)

<p align="center"><sub>13-second tour &nbsp; · &nbsp; <a href="docs/assets/example-en.png">Still frame</a> &nbsp; · &nbsp; <a href="https://github.com/shark6438/StepNote/releases/latest/download/SHA256SUMS.txt">SHA-256</a> &nbsp; · &nbsp; <a href="https://github.com/shark6438/StepNote/releases">All versions</a></sub></p>

Choose the **[installer](https://github.com/shark6438/StepNote/releases/latest/download/StepNote-Setup.exe)** for a Start menu entry and optional desktop shortcut. It installs for the current user without administrator rights. Or run the **[portable EXE](https://github.com/shark6438/StepNote/releases/latest/download/StepNote.exe)** from any folder. Both builds use the same notes under your Windows account.

**Want StepNote to start at sign-in?** Under Additional tasks, select **Start StepNote in the system tray when I sign in**. This is off by default on a new installation. You can change it later from the tray menu (开机自动启动). Press <kbd>Alt</kbd> + <kbd>Q</kbd> to open the panel.

<details>
<summary>Verify a download, upgrade or uninstall</summary>

- The executables are unsigned. Windows SmartScreen may show a warning. Download from [GitHub Releases](https://github.com/shark6438/StepNote/releases/latest). Run `Get-FileHash .\StepNote-Setup.exe -Algorithm SHA256` in PowerShell and compare it with [SHA256SUMS.txt](https://github.com/shark6438/StepNote/releases/latest/download/SHA256SUMS.txt) from the same release. Use `StepNote.exe` for the portable build.
- Quit from the tray before running an updated installer or replacing the portable EXE.
- Uninstalling through Windows Settings removes the program, shortcuts and any sign-in entry still pointing to that installation. Local data stays on your PC. The portable build creates no uninstaller entry.

</details>

[First checklist](#first-checklist)　·　[Click-through](#click-through)　·　[Optional AI](#optional-ai)　·　[Everyday use](#everyday-use)　·　[Comparison](#comparison)　·　[Shortcuts](#shortcuts)

## First checklist

Press <kbd>Alt</kbd> + <kbd>Q</kbd> to show the window and <kbd>Ctrl</kbd> + <kbd>V</kbd> to paste. StepNote recognizes numbered instructions, step headings and bullets locally. Explanations, code and screenshots stay beside the task.

<details>
<summary><strong>Try a monthly report with three steps and two subtasks</strong></summary>

Press <kbd>Ctrl</kbd> + <kbd>N</kbd> for a new draft. Choose 步骤 (Steps) and paste this example.

```text
1. Open the sales sheet
Check the date and amount columns.
2. Filter sales by month
   1. Set the date range
   2. Verify the first and last dates
3. Export the workbook
Save a copy to keep the original intact.
```

Check off step one and move to step two. **2/3** beside the title shows your reading position. **1/3** beside the progress bar shows what you finished. On lists of 2 to 12 steps, click a segment to jump directly to a step.

</details>

**Did three actions become one checkbox?** A single line like “Open the file, filter the dates, export the sheet” can be read as one step. Choose 段落 (Paragraph), put each action on its own numbered line and switch back to 步骤.

![One long instruction becomes three checkboxes after numbering the lines in Paragraph mode](docs/assets/repair-en.png)

- **Fix one line.** Hover over it and open the six-dot menu. Choose 标记为步骤 to make a step, or 取消步骤标记 / 并入上一段 to turn it back into text. Drag the handle to reorder.
- **Group related actions.** StepNote keeps one level of indented subtasks. Press <kbd>Tab</kbd> to indent or <kbd>Shift</kbd> + <kbd>Tab</kbd> to promote. Click the counter beside a parent step or double-click its empty space to focus on the group. Press <kbd>Esc</kbd> to return.

## Click-through

When the panel covers **Export**, press <kbd>Alt</kbd> + <kbd>W</kbd>. The guide fades. Click the same spot to reach the button underneath. Press the shortcut again to edit, check off a step or drag the panel.

![Alt + W lets the click reach the Export button underneath the floating checklist](docs/assets/click-through.gif)

The demo uses a sample export window. You control the app underneath. To exit click-through without the shortcut, double-click the StepNote tray icon.

## Optional AI

**[New in v2.2.0](https://github.com/shark6438/StepNote/releases/tag/v2.2.0)**　Add a service under **… → AI 设置** (AI settings) and enable AI. The 使用 AI 分步 checkbox above Paste controls the current draft. New drafts start with your saved preference.

| What you have | Choose | What happens |
| --- | --- | --- |
| Numbered instructions | Leave AI unchecked | Local rules split the text on your PC |
| A paragraph full of instructions | 整理原文 · Organize | The model is asked to group the actions you supplied without adding tasks |
| A goal like “Run a hybrid meeting on Friday” | 补全步骤 · Expand | The model can suggest missing actions, such as creating a video link |

### Break down a single step

Hover over a main step and click **✧**, or choose **AI 细化** from the row menu. Add context such as “Two people will join remotely.” Pick the suggestions you want to keep.

![Refine a meeting task, skip a duplicate, then select a meeting link and equipment check](docs/assets/refine.png)

This example uses a simulated response. StepNote filters exact duplicates locally. If one of two subtasks is checked, adding two suggestions gives you **one of four complete**. Existing checkmarks stay in place.

<details>
<summary><strong>Connect a service, control what gets sent and restore an earlier version</strong></summary>

| Set up a service | Choose a mode for this draft |
| :---: | :---: |
| <img src="docs/assets/ai-settings.png" width="337" alt="Service profiles and default mode"> | <img src="docs/assets/draft-ai.png" width="279" alt="AI opt-in for a new checklist"> |

1. Choose DeepSeek, OpenAI or Qwen. You can also use an OpenAI Chat Completions endpoint or an Anthropic Messages endpoint that accepts Bearer tokens. Verify the address before entering your own API key. You can save several profiles.
2. AI and automatic analysis on paste are off by default. 测试连接 (Test connection) sends a built-in sample and may incur a charge. With AI checked, pasting text into a blank checklist sends that text to the selected service. Images, attachments and other notes stay local.
3. Refinement sends the selected step and any extra instructions. Select the context checkbox to include the other steps. Edits made while waiting for a response trigger a preview before replacement.
4. Models can miss details. Open **… → 查看原文** to check or reanalyze the original. Preview the result before replacing the current list. You can restore the previous version and its progress. If a new request fails, retry or use local splitting.

[Setup guide in Chinese](docs/guide.md#ai-智能分步) · [View original text](docs/assets/ai-source.png)

</details>

## Everyday use

**Keep commands with the instructions.** StepNote renders Markdown headings, quotes, lists and fenced code. Language labels enable syntax highlighting. Click 复制 to copy an entire block. Copying never runs a command.

![A code checklist in Charcoal and the memo library in Terracotta](docs/assets/tools-en.png)

**Start next month’s report.** Click **☆** to save a template. Open the library with <kbd>Ctrl</kbd> + <kbd>O</kbd> and choose 开始 (Start) under 收藏模板 (Templates). Each run has its own progress.

**Keep a screenshot or a quick note.** Press <kbd>Ctrl</kbd> + <kbd>M</kbd> for a memo. Pin it or search by title and content. Press Enter to open the first match. [Code example](docs/assets/code.png) · [Memo library](docs/assets/memos.png)

### Add a due date and get reminded

Checklists and single steps can both carry a due date. Click the date line under the title, or use **… → 设置截止日期** (Set due date) for presets such as today 18:00, tomorrow 09:00 or next Monday 09:00 — or type a phrase like `3月5日 18:00` or `明天下午3点`. Before the deadline, StepNote posts a Windows notification; clicking it reopens that checklist. The library lists notes with a deadline first, nearest first.

**提醒与日历** (Reminders and calendar) brings the deadline into Windows Calendar and Outlook:

- **Reminders**: when a deadline is due, StepNote raises its own always-on-top reminder in the bottom-right corner, with 知道了 (Got it) and 打开笔记 (Open note) buttons; the tray balloon is added when the panel is hidden. Choose at the due time, or 10 minutes / 30 minutes / 1 hour / 3 hours / 1 day before, and whether a reminder fires once ever or again at each start.
- **复制全部截止日期** (Copy all deadlines): standard calendar data that pastes into **Windows Calendar** / Outlook as appointments.
- **导出 .ics 文件** (Export .ics): double-click to import, or import into any calendar app. The app also keeps a current copy at `%LOCALAPPDATA%\StepNote\StepNote-截止日期.ics`.

### Keep one step visible or tuck it away

Choose 极简 (Compact) for the current step. Click the top bar’s right arrow to dock at the screen edge. Click the edge tab to expand or drag it back into your workspace. Pick a theme under **… → 切换主题**. Your choice persists across restarts.

![Compact mode in Graphite, Pine, Terracotta and Charcoal](docs/assets/themes.png)

## Comparison

StepNote suits a particular workflow. Paste unformatted instructions, work through them in a floating panel and click the app behind it.

| Workflow | **StepNote** | [Sticky Notes](https://support.microsoft.com/en-us/windows/apps/stickynotes/get-started-with-sticky-notes) | [Tinta](https://github.com/oipoistar/tinta) | [PinNotes](https://github.com/AleenaTahir1/Pin-Notes) |
| --- | --- | --- | --- | --- |
| Primary use | Follow a guide | Quick notes and sync | Markdown and Mermaid | Pinned notes |
| Always on top | Yes | No, standalone | [Yes](https://github.com/oipoistar/tinta/blob/master/CHANGELOG.md) | Yes |
| Start a list | Paste instructions | Write a list | Open a file with `- [ ]` tasks | Write Markdown tasks |
| Split plain instructions | Yes | — | — | — |
| Click through to another app | `Alt + W` | — | — | — |
| Data | Local SQLite | Microsoft account sync available | Local files | Local or Obsidian sync |

<sub>Based on the linked project documentation. A dash means we found no documented equivalent. The Sticky Notes column covers the standalone app. [OneNote’s pop-out notes](https://techcommunity.microsoft.com/blog/microsoft_365blog/onenote%E2%80%99s-new-sticky-notes-feature-for-windows-receives-update/4240339) can stay on top.</sub>

**When another tool fits better.** For a quick reminder you can read on your phone, consider Sticky Notes. For reading a finished Markdown document, try a dedicated reader. For a short to-do list in the corner of your desktop, a pinned note may be enough.

## Shortcuts

![Alt Q to show or hide, Alt W for click-through, Ctrl N for a list, Ctrl M for a memo, Ctrl O for the library and Ctrl Enter to split](docs/assets/keys-en.png)

<kbd>Alt</kbd> + <kbd>Q</kbd> and <kbd>Alt</kbd> + <kbd>W</kbd> work across apps. To change conflicting shortcuts, right-click the tray icon and choose 快捷键设置. Inside StepNote, press <kbd>Ctrl</kbd> + <kbd>V</kbd> to paste text or screenshots and <kbd>Ctrl</kbd> + <kbd>S</kbd> to save immediately.

<details>
<summary><strong>Keyboard reference and tray controls</strong></summary>

| Shortcut | Action | Shortcut | Action |
| --- | --- | --- | --- |
| `Alt + Q` | Show or hide | `Alt + W` | Toggle click-through |
| `Ctrl + N` | New checklist | `Ctrl + M` | New memo |
| `Ctrl + O` | Toggle library | `Ctrl + Enter` | Split at the caret |
| `Enter` | Add the next step | `Shift + Enter` | New line within a step |
| `Tab` | Indent a step | `Shift + Tab` | Promote a subtask |

- 开机自动启动 starts the app in the tray at sign-in. If Windows delays or disables it, choose Windows 启动应用设置… to check your Startup apps.
- 检查更新… checks GitHub for a newer release and offers to open the download page.
- The minus button hides the panel. Choose 退出 StepNote in the tray menu to quit.

</details>

## Local data and development

Notes, images, templates, originals and progress live in `%LOCALAPPDATA%\StepNote\StepNote.db`. The database has no additional encryption. **Quit from the tray before copying the entire data directory.** The app reads the clipboard when you paste.

Windows Credential Manager stores API keys separately. You’ll need to re-enter them on another PC. Check the destination and text before sharing. Canceling a request cannot recall data already sent.

StepNote uses .NET 9, WPF and SQLite. The code is organized into `App`, `Core`, `Data`, `Platform`, `Services`, `UI` and `Verify`. [Build from source](docs/build.md) · [Architecture](docs/architecture.md) · [CI](https://github.com/shark6438/StepNote/actions/workflows/ci.yml)

<details>
<summary>Earlier interface demos</summary>

[19-second tour](docs/assets/tour.gif) · [Before and after pasting](docs/assets/auto-split.png) · [Fix the split](docs/assets/split-repair.png) · [Click-through on and off](docs/assets/pass-through.png)

</details>

---

[Guide (中文)](docs/guide.md) · [Changelog](CHANGELOG.md) · [Contribute](CONTRIBUTING.md) · [Code of conduct](CODE_OF_CONDUCT.md) · [Third-party notices](third-party/README.md) · [Security](SECURITY.md) · [MIT license](LICENSE)
