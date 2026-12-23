# 圣巢指针 Silk Cursors

受《空洞骑士》和《丝之歌》启发的 Windows 鼠标主题。包含小骑士、大黄蜂、蕾丝和谢尔玛。每个角色有 16 种指针状态，支持常规选择、文字输入、链接、缩放和后台运行等场景。

## 安装与使用

1. 从 [v1.1.1 发布页](https://github.com/LeonisK/SilkCursors/releases/tag/v1.1.1) 下载 MSI。也可以下载含安装说明的分享版 ZIP。
2. 安装后，从开始菜单打开「圣巢指针」。在状态格里试用，选好角色和大小后点「应用到桌面」。
3. 角色已启用时，直接点击小、中、大即可调整桌面指针。点击「恢复原指针」可还原更改。

安装范围为当前 Windows 用户。主程序无需后台常驻。支持 Windows 10 / 11，需 .NET Framework 4.7.2 或更高版本。v1.1.1 已在 Windows 11 25H2 实测，安装包未签名。

![Windows 11 上实测的三档指针尺寸](docs/cursor-sizes.png)

## 构建

从 Windows PowerShell 运行下面的命令。脚本使用 Windows 自带的 .NET Framework C# 编译器、Windows Installer 和 MakeCab，生成桌面程序、离线试用页和 MSI 安装包。构建使用仓库随附的指针资源，不需要原始参考图片。

```powershell
.\build.ps1
```

## 贡献者

- [LeonisK](https://github.com/LeonisK) 发起并维护项目。
- <a href="https://github.com/apps/chatgpt-codex-connector"><img src="https://avatars.githubusercontent.com/in/1144995?v=4" width="24" height="24" alt="Codex"> OpenAI Codex</a> 协助实现桌面程序、制作安装包和验证 Windows 指针效果。

这是非官方同人项目。角色及相关知识产权归各自权利人。
