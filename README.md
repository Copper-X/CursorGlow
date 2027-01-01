# CursorGlow

A standalone, customizable version of the ChatGPT-inspired computer-control cursor. Set it up on your own Windows PC to enjoy a black pointer with a soft blue glow.

Built with Codex and GPT-6 Luna.

## 中文介绍

将 ChatGPT 操控电脑时的光标样式单独做成 Windows 小工具。你可以在自己的电脑上设置光标大小，使用带蓝色光晕的鼠标指针。

使用 Codex 和 GPT-6 Luna 制作。


## 中文使用说明

双击 **CursorGlow.exe** 打开程序。右上角的 **语言** 菜单可切换简体中文和 English，选择会自动保存。

新版 100% 对应旧版 80%，箭头约 17 × 18 像素。滑块范围为 50%–150%，上下各可调整 50 个百分点。箭头和光晕同步缩放。

CursorGlow（光晕光标）的程序、任务栏、托盘和文件图标使用同一款白底蓝色光晕箭头。

悬停在文字上或拖动鼠标时，光晕会自动隐藏，方便看清文字选区。回到普通指针后光晕恢复。

点击 **启用光标** 后，程序会先备份原光标设置，再显示蓝色光晕。程序会留在系统托盘。打开托盘图标即可恢复原光标或退出。

点击窗口右上角的 × 会隐藏窗口，任务栏不再显示应用按钮，光晕继续运行。左键单击系统托盘图标可打开设置，右键单击可打开菜单。要彻底关闭程序，请点击窗口内的 **退出** 或使用托盘菜单。

勾选 **开机自动启动并启用光标** 后，程序会在登录 Windows 时后台启动，并使用保存的尺寸和链接选项。取消勾选即可移除启动快捷方式。此选项默认关闭。

如果之前已启用旧版，请先退出旧版，再打开新版并点击 **应用尺寸**。

如果程序意外关闭，重新打开后点击 **恢复原光标**。启用前不会更改光标设置。

## English instructions

A Windows utility based on the supplied screenshot. It combines a small rounded black pointer, a white outline, and a diffuse blue halo.

The new 100% equals the previous 80%, with an approximately 17 × 18 pixel arrow. The 50%–150% slider scales both the pointer and halo symmetrically around 100%.

## Use

1. Open **CursorGlow.exe**.
2. Select **Enable cursor** when you want to activate it. Your previous cursor settings are backed up first.
3. The utility stays in the notification area while the halo is active. Open its tray icon to restore the previous cursor or exit.

Closing the utility after enabling it restores the saved cursor settings. If the utility closes unexpectedly, reopen it and select **Restore previous** to recover the backup.

The window's × button hides it from the taskbar and leaves the utility running in the notification area. Left-click the tray icon to open settings or right-click for the menu. Use **Exit** or the tray menu to quit and restore its cursor settings.

Enable **Start with Windows and enable cursor** to launch in the background at sign-in with the saved cursor size and link preference. Uncheck it to remove the per-user Startup shortcut. It is off by default.

The normal pointer and, optionally, the link pointer are changed. Text and resize cursors retain their Windows shapes. Some applications use their own cursors. The halo requires the utility to be running.

The halo hides over text and while a mouse button is held, so selection highlights remain visible.

No settings change when the utility is opened. The cursor and backup are stored in the current user's local application data folder.

## Preview

![Rendered cursor preview](preview.png)

## Build

Run `./Build.ps1` in PowerShell to compile the source using the Windows .NET Framework C# compiler. The executable is already included.

The optional `--render-test <folder>` and `--validate <folder>` commands generate a preview and check Windows cursor loading and hidden overlay initialization without applying settings.
