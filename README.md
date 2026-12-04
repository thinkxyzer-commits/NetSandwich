# 网速三明治 · NetSandwich

Windows 11 的任务栏网速小工具。上行在网络图标上方，下行在下方，每秒刷新。右键点击读数可查看更精确的网速、设置登录时启动或退出。

<img src="assets/logo.png" alt="NetSandwich 标志" width="96">

![网络图标上方显示上行，下方显示下行](assets/taskbar-preview.png)

## 安装

打开本仓库的 **Releases**，下载 `NetSandwich-Setup.exe` 并双击。程序为当前用户安装。安装后也可以从开始菜单打开，或在 Windows 的「已安装的应用」中卸载。登录时启动默认关闭。

首版在一台中文 Windows 11 x64 电脑上验证。应用通过 Windows 任务栏的辅助功能树定位网络图标，首版识别中文和英文标签。不同系统版本、网络状态、缩放或其他显示语言可能影响显示位置或是否显示。读数是活动网卡的累计流量差值，虚拟网卡可能重复计入流量。

## 从源码构建

在 Windows 11 上安装 Inno Setup 6，然后在项目目录运行：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

安装包位于 `dist\NetSandwich-Setup.exe`。如只需编译程序，传入 `-AppOnly`。安装包可用 `Get-FileHash -Algorithm SHA256` 校验。

按 MIT 许可证开源。详见 [LICENSE](LICENSE)。

## English

NetSandwich shows live upload above the Windows 11 network icon and download below it. Get `NetSandwich-Setup.exe` from Releases. Right-click a reading for details, startup settings, or to quit. The initial release was tested on one Chinese-language Windows 11 x64 PC. The icon lookup supports Chinese and English labels.

