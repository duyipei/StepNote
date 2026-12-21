# StepNote

**Paste a tutorial and turn it into a checklist you can follow.**

StepNote is a floating Windows guide for the instructions beside your work. Paste an AI answer or a numbered procedure, check off each action, and return to the saved progress later.

[**Download for Windows x64**](https://github.com/shark6438/StepNote/releases/latest/download/StepNote.exe) · [简体中文](README.md) · [Build from source](docs/build.md)

![One pasted instruction list becomes three checkable steps in StepNote](docs/assets/auto-split.png)

## Paste once, then work through the steps

Press **Alt + Q** to show StepNote. Select **步骤** (Steps) and press **Ctrl + V**. Local rules recognize numbered instructions, step headings, and bullets. You can move between steps without changing their completion status.

### When the split needs a correction

“Open the sales workbook, filter this month, then save as a new workbook” is a single line, so it can become one checkbox. Select **段落** (Paragraph), put each action on a numbered line, then switch back to **步骤**. To promote an individual line, hover over it, open its row menu, and choose **标记为步骤** (Mark as a step).

![Actual StepNote screenshots showing an instruction on one line, editing it into numbered lines, and three checkboxes after switching modes](docs/assets/split-repair.png)

## Click a covered button without moving the guide

When the floating guide covers a button, press **Alt + W**. StepNote stays visible and fades so you can click the button in the app underneath. Press it again to edit or check steps.

The example export window shows the result of clicking the same spot with click-through off and on.

![Windows demo showing the same spot in both modes and the click reaching the underlying app only with click-through enabled](docs/assets/pass-through.png)

## How it compares with desktop notes

| App | Main use | Always on top | Auto-split pasted instructions into steps | Click through to apps below |
| --- | --- | --- | --- | --- |
| **StepNote** | Follow procedures with saved progress | Yes | Yes, for common list formats | Yes, **Alt + W** |
| [Microsoft Sticky Notes](https://support.microsoft.com/en-us/windows/apps/stickynotes/get-started-with-sticky-notes) | Quick notes, pictures, and account sync | No in the standalone app | Not documented | Not documented |
| [Tinta](https://github.com/oipoistar/tinta) | Markdown / Mermaid viewer and editor with task lists | Yes, [see changelog](https://github.com/oipoistar/tinta/blob/master/CHANGELOG.md) | Not documented | Not documented |
| [PinNotes](https://github.com/AleenaTahir1/Pin-Notes) | Pinned notes, Markdown checkboxes, and Obsidian sync | Yes | Not documented | Not documented |

“Not documented” means the feature could not be confirmed in the linked documentation. The Sticky Notes row refers to the standalone app. Microsoft also offers a [separate Sticky Notes experience in OneNote](https://techcommunity.microsoft.com/blog/microsoft_365blog/onenote%E2%80%99s-new-sticky-notes-feature-for-windows-receives-update/4240339) with pinned pop-out notes.

<details>
<summary>Watch the complete checklist tour</summary>

![Paste a checklist, follow it in compact mode, and reuse it as a new run](docs/assets/tour.gif)

</details>

## Download and run

Download and run `StepNote.exe` on **Windows 10 or 11 x64**. It includes the .NET runtime. The interface is in Simplified Chinese. The release is unsigned. [Downloads](https://github.com/shark6438/StepNote/releases/latest)

Use **Ctrl + O** for the library and **Ctrl + M** for a memo. Use the star to save a template and **开始** (Start) to create a new run with independent progress. Markdown code blocks support local syntax highlighting and copying.

Notes, progress, and images are stored in `%LOCALAPPDATA%\StepNote\StepNote.db`. The app reads the clipboard when you paste. Quit from the tray before backing up the data directory.

[中文使用手册](docs/guide.md) · [Third-party notices](third-party/README.md) · [MIT License](LICENSE) · [Report an issue](https://github.com/shark6438/StepNote/issues)
