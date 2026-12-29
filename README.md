# 卡俄斯桌宠 · KaesiPet

**[下载 Windows 64 位版](https://github.com/1010huan/KaesiPet/releases/download/r50/KaesiPet-Win64.zip)**　·　[发行页与校验文件](https://github.com/1010huan/KaesiPet/releases/tag/r50)　·　[微软 VC++ x64 运行库官方下载](https://aka.ms/vc14/vc_redist.x64.exe)　·　[反馈问题](https://github.com/1010huan/KaesiPet/issues)

![趴在红色毛线球上的卡俄斯](docs/KaesiPet.jpg)

> 你好啊，我！今天要一起打战双吗？

卡俄斯会在桌面上散步，凑到屏幕前和你打招呼。打开游戏模式，她就会掏出红色键盘和鼠标，跟你一起操作卡俄斯。

## 第一次见面

1. 下载 **KaesiPet-Win64.zip**（约 1.95 GiB）。GitHub 自动生成的 Source code 仅供查看源码。
2. 在资源管理器中选择「全部解压」，打开 KaesiPet 文件夹，双击 **启动卡俄斯.exe**。请保留文件夹内的其他文件。
3. **右键卡俄斯**打开气泡菜单。点击头顶上方可展开时钟。在菜单首页最下方点「退出桌宠」即可关闭。

**聊天提示缺少运行库时**，请从微软官方下载 [Microsoft Visual C++ v14 Redistributable x64](https://aka.ms/vc14/vc_redist.x64.exe)，核对发布者为 Microsoft Corporation，手动安装后重新打开桌宠。已正常运行无需重复安装。桌宠不捆绑、不自动下载或安装运行库。

> [!IMPORTANT]
> 为兼容以管理员身份运行的游戏，启动器会尝试为当前用户保存启动器和引擎的「以管理员身份运行」兼容设置。即使游戏模式关闭，普通权限启动也会请求 Windows 管理员确认。取消后桌宠不会启动，已写入的兼容设置可能保留。请先确认来源和校验值，再决定是否运行。

## 一起试试

| 想做什么 | 怎么操作 |
| --- | --- |
| 陪你玩游戏 | 右键 → 游戏模式，选自动或手动。识别不到时，点「手动添加」选择实际游戏程序，或从「游戏名单 → 运行窗口」添加。 |
| 安静工作 | 在「更多」里调节散步频率、速度和方向，打开防打扰让她避开鼠标。 |
| 摸摸脸 | 进入大屏后按住脸部，看看这次会出现什么表情。松开恢复。 |
| 一起休息 | 点「休息」，她会挑一颗毛线球或马卡龙。 |
| 一起听歌 | 打开随乐跳舞，在音乐播放时刷新并添加播放器。 |
| 聊聊天 | 打开「更多 → 聊天」，可以问她「你是我吗？」或试试「931206」。首次加载本地模型需要一点时间。 |

**长大后的卡俄斯**需另行从[模之屋原页](https://www.aplaybox.com/details/model/HLj8xY6Yv1d7)获取。完整解压并保留 tex 文件夹，在「更多 → 形态转换」中选择 PMX 文件。详见[形态转换说明](docs/形态转换说明.md)。运行包仅附默认黑衣 Q2。

## 运行与隐私

- 建议使用 Windows 10 22H2 或 Windows 11 64 位，预留 6 GB 磁盘空间。本地聊天建议 16 GB 内存，同时运行大型游戏建议 32 GB。配置为估算值。
- 游戏模式首次启动默认关闭。开启时会读取前台进程、游戏键位和鼠标状态以驱动动作。输入私密信息前请关闭游戏模式。无需关闭游戏保护。
- 聊天使用本地模型，生成内容可能有误。对话历史在本机以明文保存，可在聊天页清空。反馈时请遮挡账号和个人信息，别直接提交存档或完整日志。
- [详细使用说明](docs/使用说明.txt)包含配置、更新、存档和排查方法。反馈时请注明版本号、系统版本、复现步骤和现象。

## 源码与署名

本版由 **1010浣** 制作。卡俄斯出自《战双帕弥什》，**角色形象版权归库洛游戏所有。本桌宠是非官方免费二创作品，禁止商用和盈利。** 默认黑衣 Q2 由 1010浣 制作，仅供在本桌宠中使用，请勿单独提取、再配布或销售模型与贴图。

- 引擎基于 [MateEngine X3.3.0 Hotfix 1](https://github.com/shinyflvre/Mate-Engine/releases/tag/Public-Release-X3.3.0)，© 2025 Johnson Jason（Shiny）及贡献者。原引擎界面、字体、音效和动作等资源署名 Shiny。
- [定制代码和构建说明](source/README.md) · [固定版本的上游源码](https://github.com/shinyflvre/Mate-Engine/tree/81070656239a80683f28630d8891ef0d3b6b5537) · [校验值](SHA256.txt)。本仓库通过 Git 子模块引用上游，配合本版修改脚本和发行包中的构建资源进行重建。
- 引擎和改版代码沿用 [MateEngine Pro License v2.1](LICENSE.md)。第三方组件与美术各自适用其许可，见[署名声明](source/Notice.txt)及[第三方通知](source/ThirdParty/INDEX.md)。
- **Built with Llama** · Llama 3.2 is licensed under the Llama 3.2 Community License, Copyright © Meta Platforms, Inc. All Rights Reserved.

