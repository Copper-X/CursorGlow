# CursorGlow

Turn your Windows mouse cursor into a ChatGPT-style cursor — rounded pointer with a soft glow, now with custom colors and optional halo.

Built with Codex (GPT-6 Luna) and Trae (Kimi K3.2 Flash).

## Download

Download **CursorGlow-Setup.exe** from [Releases](https://github.com/Copper-X/CursorGlow/releases/latest).

## 介绍与使用

黑色圆角指针加柔和光晕，支持自定义鼠标颜色、光晕颜色、关闭光晕、尺寸调节和开机自启。

下载并运行 `CursorGlow-Setup.exe` 即可安装。安装时可选中文或 English，软件首次打开默认使用安装时选择的语言，安装位置可自由选择。

使用：打开后调好选项，点 **启用光标 / 应用设置**。左键点托盘图标打开设置；右键托盘图标选 **退出 CursorGlow** 可彻底退出并恢复原光标。

## 开发分工

- **Codex（GPT-6 Luna）**：初版代码——光标与光晕绘制、光标备份恢复、初始界面与托盘交互、初版开机自启、编译脚本和图标素材。
- **Trae（Kimi K3.2 Flash）**：后续改动——开机自启修复、鼠标与光晕颜色自定义、可关闭光晕、去掉右下角退出按钮、双语安装包与安装语言默认逻辑、打包发布。

![预览](preview.png)

## Build

Run `./Build.ps1` to build `CursorGlow.exe`. To build the installer, install Inno Setup 6 and run `ISCC.exe installer.iss`.
