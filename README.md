# 网速三明治 · NetSandwich

<img src="assets/logo.png" width="80" alt="网速三明治 Logo">

Windows 11 任务栏实时网速工具。**上行速度在网络图标正上方，下行速度在正下方**，每秒刷新。读数围绕现有网络图标显示，方便随时看一眼上传和下载速度。

![Windows 11 任务栏上的网速三明治](assets/taskbar-preview.png)

**[下载安装包](https://github.com/thinkxyzer-commits/NetSandwich/releases/latest/download/NetSandwich-Setup.exe)** · [查看所有版本](https://github.com/thinkxyzer-commits/NetSandwich/releases)

## 安装与使用

1. 下载并双击 `NetSandwich-Setup.exe`。安装针对当前 Windows 用户进行。安装完成时可以选择启动，也可以之后从开始菜单打开 **NetSandwich**。
2. 在任务栏右下角找到系统网络图标。上排是上行，下排是下行。读数里的 `B`、`K`、`M`、`G` 分别表示 B/s、KB/s、MB/s、GB/s。例如，`74K` 表示 74 KB/s。
3. **右键点击网速数字**，可以查看更精确的网速、切换「登录时启动」或退出。登录时启动默认关闭。
4. 要卸载，先退出程序，再打开 **设置 → 应用 → 已安装的应用**，找到 **NetSandwich** 并选择卸载。

安装包未签名。Windows 可能显示 SmartScreen 提示。Release 中的 `SHA256SUMS.txt` 可用于核对下载文件。

## 兼容性

首版在一台中文 Windows 11 x64 电脑上验证了安装、运行和卸载。程序通过任务栏的辅助功能树识别中文或英文的网络图标。不同的系统版本、显示语言、缩放和网络状态可能影响能否找到图标或是否有足够的显示空间。

网速来自活动网卡的流量计数。某些虚拟网卡可能使部分流量被重复计入。如果你遇到定位或读数问题，欢迎在 [Issues](https://github.com/thinkxyzer-commits/NetSandwich/issues) 提交 Windows 版本、显示语言、缩放比例和问题描述。

## 从源码构建

在 Windows 11 x64 上安装 Inno Setup 6，在仓库目录运行：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

安装包生成在 `dist\NetSandwich-Setup.exe`。传入 `-AppOnly` 可只编译应用。

项目采用 [MIT 许可证](LICENSE)。

## English

NetSandwich shows live upload above the Windows 11 network icon and download below it. [Download the installer](https://github.com/thinkxyzer-commits/NetSandwich/releases/latest/download/NetSandwich-Setup.exe), run it, then open **NetSandwich** from Start. A reading such as `74K` means 74 KB/s.

Right-click either reading for detailed rates, sign-in startup, or exit. To uninstall, exit NetSandwich and remove it from **Settings → Apps → Installed apps**. The initial release was tested on one Chinese-language Windows 11 x64 PC. The installer is unsigned.

