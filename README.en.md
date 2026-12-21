# StepNote

**Paste a tutorial and turn it into a checklist you can follow.**

StepNote is a floating Windows guide for the instructions beside your work. Paste an AI answer or a numbered procedure, check off each action, and return to the saved progress later.

[![CI](https://github.com/shark6438/StepNote/actions/workflows/ci.yml/badge.svg)](https://github.com/shark6438/StepNote/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

[**Download the Windows installer**](https://github.com/shark6438/StepNote/releases/latest/download/StepNote-Setup.exe) · [Portable exe](https://github.com/shark6438/StepNote/releases/latest/download/StepNote.exe) · [简体中文](README.md) · [Build from source](docs/build.md)

![Paste a checklist, follow it in compact mode, and reuse it as a new run](docs/assets/tour.gif)

## Paste once, then work through the steps

Press **Alt + Q** to show StepNote. Select **步骤** (Steps) and press **Ctrl + V**. Local rules recognize numbered instructions, step headings, and bullets. You can move between steps without changing their completion status.

![One pasted instruction list becomes three checkable steps in StepNote](docs/assets/auto-split.png)

### When the split needs a correction

“Open the sales workbook, filter this month, then save as a new workbook” is a single line, so it can become one checkbox. Select **段落** (Paragraph), put each action on a numbered line, then switch back to **步骤**. To promote an individual line, hover over it, open its row menu, and choose **标记为步骤** (Mark as a step).

![Actual StepNote screenshots showing an instruction on one line, editing it into numbered lines, and three checkboxes after switching modes](docs/assets/split-repair.png)

## Click a covered button without moving the guide

When the floating guide covers a button, press **Alt + W**. StepNote stays visible and fades so you can click the button in the app underneath. Press it again to edit or check steps.

The window cannot be dragged while click-through is on; turn it off first to move StepNote.

The example export window shows the result of clicking the same spot with click-through off and on.

![Windows demo showing the same spot in both modes and the click reaching the underlying app only with click-through enabled](docs/assets/pass-through.png)

## How it compares with desktop notes

| App | Main use | Always on top | Auto-split pasted instructions into steps | Click through to apps below | What you must do first | Where data lives |
| --- | --- | --- | --- | --- | --- | --- |
| **StepNote** | Follow procedures with saved progress | Yes | Yes, for numbered steps, step headings, and bullets | Yes, **Alt + W** | Paste as-is | Local SQLite, no account |
| [Microsoft Sticky Notes](https://support.microsoft.com/en-us/windows/apps/stickynotes/get-started-with-sticky-notes) | Quick notes, pictures, and account sync | No in the standalone app | No, you write the `- ` list yourself | No | Format the text into a list | Synced to a Microsoft account by default |
| [Tinta](https://github.com/oipoistar/tinta) | Markdown / Mermaid viewer and editor with task lists | Yes, [see changelog](https://github.com/oipoistar/tinta/blob/master/CHANGELOG.md) | No, you add `- [ ]` task items yourself | No | Save to a file and add task items | Local files |
| [PinNotes](https://github.com/AleenaTahir1/Pin-Notes) | Pinned notes, Markdown checkboxes, and Obsidian sync | Yes | No, you write the list yourself | No | Format the text into a list | Local files or Obsidian sync |

"No" means the app does not offer that way of working, so you complete the step by hand.

### When you do not need StepNote

- For a few quick lines or a glance from your phone, Windows Sticky Notes is easier.
- To read and organise a Markdown document you already have, a dedicated Markdown reader is more focused.
- To park a to-do list in the corner of the screen, a pinned-notes app is enough.

StepNote is for the other case: the instructions are still an unformatted wall of text, and the software is waiting for your next action.

Tables reflect each project's public documentation. The Sticky Notes row refers to the standalone app. Microsoft also offers a [separate Sticky Notes experience in OneNote](https://techcommunity.microsoft.com/blog/microsoft_365blog/onenote%E2%80%99s-new-sticky-notes-feature-for-windows-receives-update/4240339) with pinned pop-out notes.

## Download and run

Supported on **Windows 10 or 11 x64**. The release includes the .NET runtime, is unsigned, and ships with a Simplified Chinese interface.

- **Installer (recommended)**: run `StepNote-Setup.exe`. It installs per user without administrator rights, adds a Start menu shortcut and an optional desktop shortcut, and can be uninstalled from Windows Settings. Uninstalling removes the app, its shortcuts, and a logon entry that still points to this copy, while keeping your local data.
- **Portable exe**: download `StepNote.exe`, put it anywhere, and run it. Nothing is registered with the uninstaller.

Both builds share the same local data, and every release includes `SHA256SUMS.txt`. [All releases](https://github.com/shark6438/StepNote/releases/latest)

Use **Ctrl + O** for the library and **Ctrl + M** for a memo. Use the star to save a template and **开始** (Start) to create a new run with independent progress. Markdown code blocks support local syntax highlighting and copying.

The tray menu can enable **开机自动启动** (start at logon, stored under the current user's Run key, no admin rights) and **检查更新…** (check the latest GitHub release and open its download page).

Notes, progress, and images are stored in `%LOCALAPPDATA%\StepNote\StepNote.db`. The app reads the clipboard when you paste. Quit from the tray before backing up the data directory.

[中文使用手册](docs/guide.md) · [Architecture](docs/architecture.md) · [Contributing](CONTRIBUTING.md) · [Code of Conduct](CODE_OF_CONDUCT.md) · [Third-party notices](third-party/README.md) · [MIT License](LICENSE) · [Report an issue](https://github.com/shark6438/StepNote/issues)
