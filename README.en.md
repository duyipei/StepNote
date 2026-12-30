<p align="center">
  <a href="README.md">简体中文</a> &nbsp; · &nbsp; <strong>English</strong>
  &nbsp; &nbsp; / &nbsp; &nbsp;
  <a href="docs/guide.md">Guide (中文)</a> &nbsp; · &nbsp;
  <a href="https://github.com/shark6438/StepNote/releases">Releases</a> &nbsp; · &nbsp;
  <a href="https://github.com/shark6438/StepNote/issues">Feedback</a>
</p>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/cover-en-dark.png">
  <img width="100%" src="docs/assets/cover-en.png" alt="StepNote for Windows. Turn a guide into a floating checklist with nested steps and saved progress.">
</picture>

<p align="center">
  <a href="https://github.com/shark6438/StepNote/releases/latest/download/StepNote-Setup.exe"><img src="docs/assets/install-en.png" width="196" alt="Download the Windows installer"></a>
  &nbsp;
  <a href="https://github.com/shark6438/StepNote/releases/latest/download/StepNote.exe"><img src="docs/assets/portable-en.png" width="196" alt="Download the portable executable"></a>
</p>

<p align="center">
  <a href="https://github.com/shark6438/StepNote/releases/latest"><img src="https://img.shields.io/github/v/release/shark6438/StepNote?label=StepNote&amp;color=36694f" alt="Latest release"></a>
  <a href="https://github.com/shark6438/StepNote/actions/workflows/ci.yml"><img src="https://github.com/shark6438/StepNote/actions/workflows/ci.yml/badge.svg" alt="CI"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-667963" alt="MIT"></a>
  &nbsp; Windows 10 / 11 · x64
</p>

**StepNote turns instructions into a checklist that floats over your Windows apps.** Paste a tutorial or an AI reply, work through it at your own pace, and pick up where you left off.

Local splitting works without an account or API key. [Version 2.2.0](https://github.com/shark6438/StepNote/releases/tag/v2.2.0) also lets you connect a model of your choice. The app interface is in Simplified Chinese. The guide below includes the labels you’ll see on screen.

## Try it with a real task

Launch StepNote. Press <kbd>Alt</kbd> + <kbd>Q</kbd> to show the window, then <kbd>Ctrl</kbd> + <kbd>N</kbd> for a new checklist. Paste this example with <kbd>Ctrl</kbd> + <kbd>V</kbd>.

```text
1. Open the sales sheet
Check the date and amount columns.
2. Filter this month’s sales
   1. Set the date range
   2. Verify the first and last dates
3. Export the workbook
Save a copy to keep the original intact.
```

You’ll get **three main steps and two subtasks**, just like the cover. Check off step one and skip ahead to step three. The counter still says **1/3**. You can read ahead without changing your progress.

<details>
<summary><strong>Did several actions end up in one step?</strong></summary>

Switch to 段落 (Paragraph), put each action on its own numbered line, then switch back to 步骤 (Steps). You can also hover over a line and open its six-dot menu to mark it as a step. Use <kbd>Tab</kbd> to indent a step and <kbd>Shift</kbd> + <kbd>Tab</kbd> to promote it. StepNote supports one level of subtasks.

</details>

## Click through the checklist

If the window covers the **Export** button, press <kbd>Alt</kbd> + <kbd>W</kbd>. The checklist fades and the app underneath receives your click. Press the shortcut again to edit or check off a step.

![Example export screen with StepNote on top. Alt + W lets the click reach Export, then restores normal interaction.](docs/assets/click-through.gif)

> The animation uses a sample export window. You control the app underneath. Double-click the StepNote tray icon to get back to edit mode if you forget the shortcut.

## Start with a guide or just a goal

Open **… → AI 设置** (AI settings) to add a service and enable AI. In a new draft, the **使用 AI 分步** checkbox controls the next paste for that draft. Each new draft starts with your saved preference.

| What you have | Pick | What happens |
| --- | --- | --- |
| A numbered tutorial | Local splitting | StepNote recognizes headings, lists and indentation on your PC. |
| A dense paragraph of instructions | 整理原文 · Organize | The model is asked to group the actions you supplied without adding tasks. |
| A goal like “Run a hybrid team meeting on Friday” | 补全步骤 · Expand | The model can suggest missing actions, such as creating a meeting link. |

### Break down a single step

Hover over a main step and click the **✧** icon, or choose **AI 细化** from its six-dot menu. Add context like “Two people are joining remotely.” Review the suggestions and choose what to add.

![The refinement dialog takes extra context and shows a preview with one duplicate filtered out and two suggestions selected](docs/assets/refine.png)

This example uses a simulated response. One of the two existing subtasks is complete. Adding two more leaves **one of four complete**. StepNote filters exact duplicates locally. You decide whether similar suggestions are useful.

<details>
<summary><strong>Connect a model, control what gets sent, or recover a previous version</strong></summary>

| Choose a service | Choose a mode for this draft |
| :---: | :---: |
| <img src="docs/assets/ai-settings.png" width="350" alt="AI profiles and default analysis mode"> | <img src="docs/assets/draft-ai.png" width="288" alt="AI opt-in and mode selection in a new checklist"> |

1. Choose DeepSeek, OpenAI or Qwen. You can also enter an OpenAI Chat Completions endpoint or a compatible Anthropic Messages endpoint that accepts a Bearer token. Save several profiles and switch between them.
2. Check the destination before entering your API key. 测试连接 (Test connection) sends a built-in example and may incur a charge. Both AI and automatic analysis on paste are off by default.
3. New checklists send the text you submit. Refinement sends the selected step and your extra instructions. You can include the text of the other steps by checking the context box. Images and attachments stay on your device.
4. Review model output against the original under **… → 查看原文**. You can analyze it again and preview the result before replacing the list. Restore the previous version to recover your edits and checkmarks. If a new request fails, retry or use local splitting.

[Configuration guide in Chinese](docs/guide.md#ai-智能分步) · [View original text](docs/assets/ai-source.png)

</details>

## Run the same checklist again

Click the **☆** to save a monthly routine as a template. Open the library with <kbd>Ctrl</kbd> + <kbd>O</kbd>, find 收藏模板 (Templates) and click 开始 (Start). Each run has its own progress. Use <kbd>Ctrl</kbd> + <kbd>M</kbd> for a quick memo or a screenshot.

| Follow a technical guide | Find a note later |
| :---: | :---: |
| <img src="docs/assets/code.png" width="352" alt="Bash and Python blocks with syntax highlighting and copy controls"> | <img src="docs/assets/memos.png" width="352" alt="Library with a search field, pinned notes and recent edits"> |
| Keep Markdown and code next to the relevant step. Copying a block never runs it. | Search titles and note text. Press Enter to open the first match. |

## Make room for your work

Click 极简 (Compact) to show only the current step. Use the arrow in the top bar to tuck the window against the edge of the screen. Choose **… → 切换主题** to switch themes.

![Compact mode in Graphite, Pine, Terracotta and Charcoal](docs/assets/themes.png)

## Downloads and shortcuts

The **[installer](https://github.com/shark6438/StepNote/releases/latest/download/StepNote-Setup.exe)** sets up StepNote for your Windows user. The **[portable build](https://github.com/shark6438/StepNote/releases/latest/download/StepNote.exe)** runs from a single EXE. Both include the runtime and share local data under the same Windows account.

| Shortcut | Action | Shortcut | Action |
| --- | --- | --- | --- |
| `Alt + Q` | Show or hide | `Alt + W` | Toggle click-through |
| `Ctrl + N` | New checklist | `Ctrl + M` | New memo |
| `Ctrl + O` | Open library | `Ctrl + Enter` | Split at the caret |

<details>
<summary><strong>Verify a download, launch at sign-in, or back up your data</strong></summary>

- The executables are unsigned. Windows SmartScreen may show a warning. Download from [GitHub Releases](https://github.com/shark6438/StepNote/releases/latest) and compare the file’s SHA-256 hash with [SHA256SUMS.txt](https://github.com/shark6438/StepNote/releases/latest/download/SHA256SUMS.txt) for the same version.
- Right-click the tray icon to set global shortcuts or launch at sign-in. The minus button hides the panel. Use the tray menu to quit.
- StepNote stores notes, originals, previous versions and images in `%LOCALAPPDATA%\StepNote\StepNote.db`. The database has no additional encryption. Quit from the tray before copying the whole data directory.
- Windows Credential Manager stores API keys separately. Re-enter them on a new PC. Check what you’re sharing before sending text to a provider.

</details>

---

[Guide (中文)](docs/guide.md) · [Changelog](CHANGELOG.md) · [Build](docs/build.md) · [Architecture](docs/architecture.md) · [Contribute](CONTRIBUTING.md) · [Security](SECURITY.md) · [MIT License](LICENSE)
