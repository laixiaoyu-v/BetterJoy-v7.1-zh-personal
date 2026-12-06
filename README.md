<p align="center">
  <img src="title.png" alt="BetterJoy">
</p>

# BetterJoy v7.1 中文个人修改版

这是基于 [Davidobot/BetterJoy v7.1](https://github.com/Davidobot/BetterJoy/tree/v7.1) 的非官方个人 Fork。修改主要源于个人使用中的想法，由 AI 协助编写、整理和验证。原项目由 David Khachaturov 及其贡献者开发。

BetterJoy 让任天堂 Switch Pro 手柄、Joy-Con 和 Switch SNES 手柄可在 Windows 上作为虚拟手柄使用，支持 XInput、可选的 DualShock 4 输出，以及供模拟器接收的 UDP 体感数据。它也支持把陀螺仪映射到摇杆或鼠标，以及映射截图、HOME、SL、SR 等按键。

## 本次修改

- **基于官方 v7.1 源码**：此仓库以官方 `v7.1` 标签（`5e3d6ac4f426ba4b48bf42afb014811ab5cc6b3a`）为起点，采用 v7.1 默认配置，不包含个人按键映射、校准或设备记录。
- **简体中文界面**：翻译主窗口、设置、按键映射、第三方手柄窗口和常用日志。设置文件中的键名和格式保持兼容。
- **可拖动缩放的主窗口**：默认窗口外框约为 290 × 359 像素（Windows 100% 显示缩放）；可拖动边缘或四角调整宽高，并在下次启动时恢复上次大小和设置栏展开状态。紧凑状态保留四个手柄位及「定位」、操作区、可滚动日志和页脚；展开设置时保留主界面宽高，设置列表可独立滚动。
- **四种陀螺仪输出模式**：可切换「左摇杆」「右摇杆」「鼠标」「关闭」，无需重启。每种模式独立保存特殊按键和陀螺仪触发键映射；首次使用继承原有映射，之后互不覆盖。切换时保存当前映射并释放此前由映射按住的键，避免卡键。
- **两套摇杆灵敏度**：在陀螺仪输出模式下方切换「手柄一 / 手柄二」，分别保存横向和纵向灵敏度，并即时应用到连接中的手柄。首次使用时两套配置从默认值 40.0 / 10.0 初始化。

## 界面截图

![紧凑主窗口与展开的设置栏，显示陀螺仪模式和摇杆灵敏度配置](screenshot.png)

截图为隔离测试目录中的界面预览，不含个人设备记录；发布包使用通用默认配置。

## 下载与运行

当前正式版为 **v1.1**。可在 [最新 Release](https://github.com/laixiaoyu-v/BetterJoy-v7.1-zh-personal/releases/latest) 下载 x64 / x86 应用包；也可直接下载仓库中的[双架构应用包](build/BetterJoy-v7.1-zh-apps-x64-x86.zip)。解压后按 Windows 系统架构运行 `x64` 或 `x86` 文件夹中的 `BetterJoyForCemu.exe`。源码和构建说明均在本仓库中。[官方 BetterJoy v7.1](https://github.com/Davidobot/BetterJoy/releases/tag/v7.1) 提供原版。

1. 将所选架构的完整程序目录解压到可写目录。Windows 需要安装 .NET Framework 4.6.1 或更新的兼容 4.x 运行时；默认配置会启用 UDP 体感服务器和 XInput 输出，不包含个人按键映射、校准或设备记录。
2. 若要启用虚拟 Xbox 360 或 DualShock 4 手柄，先按 [`Drivers/README.txt`](BetterJoyForCemu/Drivers/README.txt) 安装 ViGEmBus：64 位 Windows 对应 `Drivers\ViGEmBusSetup_x64.msi`，32 位对应 `Drivers\ViGEmBusSetup_x86.msi`。已安装的可直接使用。
3. 关闭其他 BetterJoy 实例，双击 `BetterJoyForCemu.exe`，然后连接手柄。蓝牙连接时，长按手柄上的同步键至指示灯闪烁，再到 Windows 的蓝牙设置中配对；支持 USB 的手柄也可用数据线连接。
4. 游戏里选择 **XInput / Xbox 360 手柄**。需要独立的体感数据时，在支持 DSU（Cemuhook 协议）的客户端内添加 `127.0.0.1:26760`，并选中相应手柄。

HidGuardian 是上游的可选驱动，默认关闭；仅在需要处理物理手柄与虚拟手柄同时被游戏识别的情况时，参阅 [上游 Wiki](https://github.com/Davidobot/BetterJoy/wiki) 和驱动说明。

## 使用方法

### 缩放窗口与设置

- 把鼠标移到窗口边缘或四角，出现双向箭头后按住左键拖动。以 Windows 100% 显示缩放为例，默认窗口约为 **290 × 359 像素**；收起设置时可调整到约 **290 × 270 至 444 × 476 像素**，展开时约为 **660 × 270 至 814 × 476 像素**（含标题栏）。尺寸和设置栏展开状态会保存在本机配置中。
- 点 **`>`** 展开设置，点 **`<`** 收起。修改普通设置后点下方「应用」，程序会重新启动；切换陀螺仪模式时不用点这个按钮。
- 勾选「托盘启动」可在下次启动时隐藏窗口；双击系统托盘的 BetterJoy 图标可恢复窗口。

### 陀螺仪与按键映射

1. 在 `>` → **陀螺仪输出模式** 中选择：

   | 模式 | 效果 |
   | --- | --- |
   | 左摇杆 | 用陀螺仪驱动虚拟手柄的左摇杆 |
   | 右摇杆 | 用陀螺仪驱动虚拟手柄的右摇杆 |
   | 鼠标 | 用陀螺仪移动 Windows 光标，可另设「光标回中」 |
   | 关闭 | 停止体感转摇杆或鼠标，保留本档的按键映射；UDP 体感服务器仍由自己的开关控制 |

2. 在该选项下方选择 **手柄一** 或 **手柄二**，分别设置「体感摇杆横向灵敏度」和「体感摇杆纵向灵敏度」。两套值各自保存；切换时会保存当前值并立即应用目标配置。

3. 打开 **按键映射**。标题会显示正在编辑的模式。在要设置的那一行，**左键**点击后按键盘键或鼠标键，**右键**点击从手柄按键菜单选择，**中键**点击恢复该项上游默认值。
4. 例如，想按住 Pro 手柄的 ZL（虚拟 Xbox 的 LT）才启用体感，可在「启用陀螺仪」右键选择 `SHOULDER_2`，并在设置栏勾选「按住手柄键启用体感」后点「应用」。取消勾选并应用后，可按一次手柄键切换。未设置触发键时，所选模式的体感输出持续启用。
5. 点击映射窗口的「应用」或「确定」保存这一档，切换模式也会保存离开的一档。映射保存在 `BetterJoyForCemu.exe.Config` 的 `gyroMappings` 节；两套摇杆灵敏度单独保存在 `gyroStickSensitivityProfiles` 节。

### 定位、第三方手柄与校准

- 点已连接手柄下方的「定位」，对应手柄会短暂震动。点 Joy-Con 图标可合并或拆分左右手柄。
- 未自动识别的兼容手柄可从「添加手柄」中选中设备、移到右侧，指定 Pro 或左／右 Joy-Con 类型后应用。
- 若需重新校准，先在设置中勾选「显示自动校准按钮」并应用；只连接一个要校准的手柄，点「自动校准」，按日志提示将手柄平放并保持静止。

### 从旧版迁移

1. 退出旧版，并备份它的整个目录。将新版解压或构建到单独目录。
2. 如果要保留旧版按键、托盘设置和校准，复制旧目录中的 `settings`。要使用已保存的体感校准值，还需在新版中启用「显示自动校准按钮」并应用。如有自定义手柄，也复制 `3rdPartyControllers`；若旧记录缺少设备序列号而无法识别，请在「添加手柄」中重新登记。
3. 从 v6.4 迁移时请使用新版 `BetterJoyForCemu.exe.Config`，再在界面中恢复需要的普通设置。首次启用一个尚无映射的模式时，程序会读取 `settings` 中的旧映射。如果旧安装已是兼容的 v7.1 个人版，可复制当时使用的 `BetterJoyForCemu.exe.Config` 来保留四档映射。

更多设备兼容性、模拟器设置和故障排查见 [BetterJoy 上游 Wiki](https://github.com/Davidobot/BetterJoy/wiki)。

## 从源码构建

项目沿用上游 `BetterJoy.sln` 和 .NET Framework 4.6.1。Windows 上需要 Visual Studio（或 Visual Studio Build Tools）、**.NET 桌面开发**工作负载和 [.NET Framework 4.6.1 Developer Pack](https://dotnet.microsoft.com/zh-cn/download/dotnet-framework/net461)。

### Visual Studio

打开 `BetterJoy.sln`，在解决方案上右键「还原 NuGet 程序包」，选择 **Release / x64**，再执行「生成解决方案」。32 位 Windows 选择 **x86**。

### 命令行

在 Visual Studio 开发人员命令提示符内进入仓库根目录（确保已安装 [NuGet CLI](https://learn.microsoft.com/zh-cn/nuget/install-nuget-client-tools)）：

```powershell
nuget restore .\BetterJoy.sln
msbuild .\BetterJoy.sln -t:Rebuild -p:Configuration=Release -p:Platform=x64
```

输出在 `BetterJoyForCemu\bin\x64\Release\`（32 位在 `bin\x86\Release\`）。运行或打包时请使用该目录的完整输出，包含配置模板、依赖和 `LICENSE`。`settings`、`3rdPartyControllers` 和程序运行后的本地配置属于用户数据，提交源码时请勿包含。

## 版权与许可

原项目版权：**Copyright (c) 2018 David Khachaturov**。BetterJoy 及本 Fork 的源代码改动采用 MIT 许可证；仓库保留完整的上游 [`LICENSE`](LICENSE)，其中也有原有第三方组件声明。随附驱动、库和图标适用各自的许可和署名要求。

## 致谢

- 感谢 [David Khachaturov（Davidobot）](https://github.com/Davidobot) 和 BetterJoy 上游的所有贡献者。[向原作者捐赠](https://www.paypal.me/DavidKhachaturov/5)。
- 感谢 [rajkosto](https://github.com/rajkosto) 的 [ScpToolkit](https://github.com/rajkosto/ScpToolkit)（UDP 体感服务）、[mfosse](https://github.com/mfosse/JoyCon-Driver) 和 [Looking-Glass](https://github.com/Looking-Glass/JoyconLib) 的 Joy-Con 工作。
- 感谢 [nefarius](https://github.com/ViGEm/ViGEmBus) 的 ViGEm 项目、[epigramx](https://github.com/epigramx) 的 WiimoteHook 和安装脚本、[MTCKC](https://github.com/MTCKC/ProconXInput) 的实现参考，以及 [dekuNukem](https://github.com/dekuNukem/Nintendo_Switch_Reverse_Engineering) 的 SPI 校准和 IMU 文档。
- 图标（经上游修改）：[Switch Pro Controller](https://thenounproject.com/term/nintendo-switch/930119/)、[Switch Detachable Controller Left](https://thenounproject.com/remsing/uploads/?i=930115) 和 [Switch Detachable Controller Right](https://thenounproject.com/remsing/uploads/?i=930121) 由 Chad Remsing 创作；[Super Nintendo Controller](https://thenounproject.com/themizarkshow/collection/vectogram/?i=193592) 由 Mark Davis 创作，并由 [Amy Alexander](https://www.linkedin.com/in/-amy-alexander/) 修改。原图来自 [The Noun Project](https://thenounproject.com/)。
