# CursorGlow

A customizable Windows cursor utility inspired by the ChatGPT computer-control cursor: a rounded pointer with an optional soft glow halo.

把 ChatGPT 操控电脑时的光标样式做成 Windows 小工具：圆角指针（颜色可自定义），搭配可自定义颜色、可关闭的光晕。

## Download / 下载安装

Download **CursorGlow-Setup.exe** from [GitHub Releases](https://github.com/Copper-X/CursorGlow/releases/latest).

从 [GitHub Releases](https://github.com/Copper-X/CursorGlow/releases/latest) 下载 **CursorGlow-Setup.exe**。

- Setup wizard supports **English** and **中文（简体）**. The language chosen during setup becomes the app's default language on first launch.
- You can choose any installation directory (e.g. `D:\Apps\CursorGlow`). Administrator (UAC) permission is requested during installation.
- Creates a Start Menu shortcut and an optional Desktop shortcut. Uninstalls cleanly from **Settings → Apps** (listed as **CursorGlow**).
- 安装向导支持中文和英文，首次打开软件时默认使用安装时选择的语言。
- 安装位置可自由选择（包括非系统盘），安装时会请求一次管理员权限。
- 自动创建开始菜单快捷方式，可选桌面快捷方式；卸载列表中只显示 **CursorGlow**。

## Features / 功能

- Custom cursor color and glow color with live preview and a reset button; defaults to black pointer and blue glow.
- Optional glow halo (**开启光晕**): turn it off to apply only the custom cursor.
- Size slider from 50% to 150%, optional custom arrow on links, and startup-at-login support.
- Halo hides automatically over text cursors or while mouse buttons are held.
- Original cursor settings are backed up and can be restored via **Restore previous** or by exiting the app.

![Preview](preview.png)

## Usage / 使用方法

1. Launch CursorGlow, pick size and colors, and decide whether to enable the glow.
2. Click **启用光标 / Enable cursor** (or **应用设置 / Apply settings**). The app applies settings and stays in the system tray.
3. Left-click the tray icon to reopen the settings window. 点击 **恢复原光标 / Restore previous** to undo cursor changes.
4. To **quit completely and restore your original cursor**, right-click the tray icon and choose **退出 CursorGlow / Exit CursorGlow**. Clicking the window's `×` only hides it to the tray.

## Who Built What / 开发分工说明

### Codex（GPT-6 Luna）完成的部分

项目初始版本（Git 初始提交 `58cfb37` 及最初的说明文档提交）由 **Codex 的 GPT-6 Luna** 编写，主要包括：

- **核心光标与光晕绘制**：多分辨率 `.cur` 光标生成与热点坐标（`CursorArt` 类）、圆角黑色指针矢量轮廓、分层透明置顶窗口光晕（`GlowOverlay.cs`）、文字输入或鼠标按住拖动时自动隐藏光晕。
- **Windows 光标设置与备份恢复**：修改与备份注册表光标项、恢复原光标、异常回滚保护（`CursorSettings` 初版）。
- **原始界面与托盘交互**：初版 WinForms 设置窗口、中英双语切换、尺寸调节（50%–150%）、链接箭头开关、托盘图标与右键菜单（初版 `GlowForm.cs`）。
- **初版开机自启与构建工具**：初版开机启动快捷方式逻辑与 `--startup` 启动参数（`StartupSettings.cs` 初版）、编译脚本 `Build.ps1`、图标生成脚本 `make_icon.py`、图标资源与初版 `preview.png`、初版使用说明文档。

### Trae（Kimi K3.2 Flash）完成的部分

在初版基础上的后续功能增强、问题修复、安装包制作与发布由 **Trae 的 Kimi K3.2 Flash** 完成：

- **修复开机自启点不上**：启动文件夹残留指向旧目录的同名快捷方式时原代码会抛错并取消勾选，改为允许更新同名快捷方式（`StartupSettings.cs`）。
- **自定义鼠标与光晕颜色**：鼠标填充色、光晕颜色自由调色、浅色鼠标自动切换深色描边、颜色记忆与按颜色命名光标文件避免缓存、预览区实时刷新与“重置”按钮（`CursorGlow.cs`、`GlowOverlay.cs`、`GlowForm.cs`、`StartupSettings.cs`）。
- **光晕开关**：新增“开启光晕”勾选项并持久化保存，关闭后不创建光晕层、预览同步隐藏，开机自启同样遵循该设置。
- **去掉右下角“退出”按钮**：简化窗口底部布局，退出功能保留在托盘右键菜单中。
- **Windows 安装包（`installer.iss`）**：
  - 支持安装界面中英文切换（新增 Inno Setup 语言文件 `ChineseSimplified.isl`），并让安装语言决定软件默认语言。
  - 支持用户自由选择安装目录（管理员权限安装）。
  - 卸载列表名称固定为纯 `CursorGlow`（去掉版本号和“所有用户”后缀）。
- **发布整理**：更新本 README 的分工说明与使用说明、发布 GitHub Release 及安装包附件。

> 第三方文件说明：`ChineseSimplified.isl` 是 Inno Setup 官方仓库附带的简体中文社区翻译文件，版权归其原作者/译者所有，在此仅用于生成中文安装向导。

## Build from Source / 从源码构建

Requirements: Windows, .NET Framework 4.x (included in Windows), and [Inno Setup 6](https://jrsoftware.org/isinfo.php) if building the installer.

### 1. Build the executable（生成单文件程序）

```powershell
powershell -ExecutionPolicy Bypass -File ./Build.ps1
```

Outputs `CursorGlow.exe` in this folder.

### 2. Build the installer（生成安装包）

After building `CursorGlow.exe`, keep `installer.iss` and `ChineseSimplified.isl` in the same folder and run:

```powershell
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" .\installer.iss
```

(If Inno Setup was installed per-user, its compiler is at `%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe`.)

Outputs `CursorGlow-Setup.exe`.
