# StepNote

**Keep the instructions beside the work.** Paste a tutorial into a floating Windows window, check off steps as you go, and resume later.

[Download for Windows x64](https://github.com/Shark6438/StepNote/releases/latest/download/StepNote.exe) · [简体中文](README.md) · [Build from source](docs/build.md)

![A checklist is pasted, followed in compact mode, completed and reused as a fresh task](docs/assets/tour.gif)

## Try it

1. Run `StepNote.exe` on Windows 10 or 11 x64. The package includes the .NET runtime. The interface is in Simplified Chinese.
2. Press **Alt + Q** to show or hide the window. Use **Ctrl + V** to paste a numbered list or screenshot into the editor.
3. Choose **步骤** for checkboxes or **段落** for continuous text. Moving between steps leaves completion unchanged. **极简** shows the current step in a compact window.
4. Press **Alt + W** to click through the window. Press it again or double-click the tray icon to return to editing.

## Keep a workflow

Use the star to save a reusable template. Open the library with **Ctrl + O**, then choose **开始** to start a fresh run with independent progress. **Ctrl + M** opens a memo. Code blocks support local syntax highlighting and copying, without executing commands.

## Local data

StepNote stores notes and images in `%LOCALAPPDATA%\StepNote\StepNote.db`. The database is not encrypted by the application. Quit from the tray before backing up the folder. StepNote reads the clipboard on paste, does not monitor it continuously, and does not require a cloud account or model API.

[Third-party notices](third-party/README.md) · [MIT License](LICENSE) · [Report an issue](https://github.com/Shark6438/StepNote/issues)

