# 卡俄斯桌宠 Windows x64 改版源码 · 修订版 50

卡俄斯出自《战双帕弥什》，角色形象版权归库洛游戏所有。本桌宠是由 1010浣 制作的非官方免费二创作品，禁止商用和盈利。

**Built with Llama** · 非官方、非商业改版。黑衣 Q2 作者为 1010浣。MateEngine 版权所有者为 Johnson Jason（Shiny）及贡献者。改版代码沿用随附 `LICENSE.md` 的许可，第三方组件、模型、字体和其他美术依各自授权使用。

## 交付范围

`KaesiPet-Source.zip` 包含定制源码、程序集修改脚本、构建脚本和许可通知。`KaesiPet-Win64.zip` 包含可运行成品和重建所需的获准资源。构建会编译定制部分，并将修改应用到固定版本的原版 Windows 运行时。单独下载两棵源码树无法重建此次发行件。没有验证从完整 Unity 工程重编后逐字节相同。

| 输入 | 获取与校验 |
| --- | --- |
| 引擎基线 | [MateEngine Public-Release-X3.3.0](https://github.com/shinyflvre/Mate-Engine/tree/81070656239a80683f28630d8891ef0d3b6b5537)，提交 `81070656239a80683f28630d8891ef0d3b6b5537`，原版 Unity 6000.2.6f2 |
| Windows 原始运行时 | [发布页](https://github.com/shinyflvre/Mate-Engine/releases/tag/Public-Release-X3.3.0) 的 `Public.Release.X3.3.0-HOTFIX-1.zip`，SHA-256 为 `BE7F41F0882DBA35AFE46D508D20D6D73BC188DC5884D7A5287CF956287A360C` |
| 配套文件 | 解压本次运行包得到干净的 `KaesiPet`。其中 `说明/构建输入校验.txt` 列出 18 个输入文件的相对位置及 SHA-256，包括 8 个说明、图标、设置和角色文件，以及 10 个图集、毛线球资源、配置、角色提示和模型文件 |
| 可选辅助程序 | `GameList.exe` 和 `ChaosGamePad.exe` 只在源码与文件摘要均匹配时原样复制。二者的核对值写在 `Build.ps1`，不匹配或缺失时按附带代码编译。它们不属于上述 19 个必要输入 |
| 本地模型 | [Llama 3.2 3B Instruct Q4_K_M](https://huggingface.co/hugging-quants/Llama-3.2-3B-Instruct-Q4_K_M-GGUF)，SHA-256 为 `C55A83BFB6396799337853CA69918A0B9BBB2917621078C34570BC17D20FD7A1`。许可详见 `Notice.txt` 和运行包的 StreamingAssets |

## r50 运行库与启动权限

公开版不附带运行库安装程序。启动器在系统目录检查本地聊天所需的 DLL。缺失时仅显示提示，用户仍可继续运行桌宠。手动获取 [Microsoft Visual C++ v14 x64 运行库](https://aka.ms/vc14/vc_redist.x64.exe) 后，请按微软提示安装并重启桌宠。启动器不会自动下载、打开链接或运行安装包。

聊天界面监测引擎失败标志及加载时间，日期使用系统本地公历，位置跟随当前显示器工作区。本次换机联动修订保留原按键助手。普通权限启动时，启动器会先尝试在当前用户的兼容设置中为启动器及引擎写入 RUNASADMIN，再申请管理员权限。取消请求会退出，兼容设置可能保留。此行为与游戏模式开关独立。

## 离线重建

使用 Windows x64、PowerShell 7、.NET Framework 4.8、Unity 6000.5.0f1 编辑器内的 Mono 及 Mono.Cecil、Python 3.11 或更高版本和 UnityPy 1.25.4。新版编辑器在此处仅提供编译工具。联网准备输入及依赖后，执行 `Build.ps1` 无需联网。可提前在构建环境运行 `python -m pip install UnityPy==1.25.4`。

先独立核对发布者提供的 `SHA256.txt` 和两个 ZIP。外部摘要须来自可信发布渠道，包内清单只用于校验各文件的一致性。将压缩包解压到新目录，避免选用日常桌宠目录。以下命令从解压后的 `source` 执行，原始 ZIP 和 `KaesiPet` 应在 `source` 的上一级。请按实际位置修改 Unity 参数，提供一个尚不存在的输出目录。

```powershell
$ErrorActionPreference = 'Stop'
$assets = (Resolve-Path -LiteralPath '../KaesiPet').Path
$entries = Get-Content -LiteralPath (Join-Path $assets '说明/构建输入校验.txt') -Encoding UTF8
if ($entries.Count -ne 18) { throw '构建资源数量异常' }
$seen = @{}
foreach ($line in $entries) {
    if ($line -cnotmatch '^([A-F0-9]{64})  ([^:\\]+)$') { throw '校验行格式错误' }
    $expected = $Matches[1]
    $file = [IO.Path]::GetFullPath((Join-Path $assets $Matches[2]))
    if (!$file.StartsWith($assets + '\', [StringComparison]::OrdinalIgnoreCase) -or $seen.ContainsKey($file)) { throw '路径重复或超出运行包' }
    $seen.Add($file,$true)
    if ((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $expected) { throw "资源不符 $file" }
}
./Build.ps1 -StockZip '../Public.Release.X3.3.0-HOTFIX-1.zip' -Assets $assets -Destination '../Rebuild' -UnityEditor 'D:\Unity\6000.5.0f1\Editor'
```

原始运行时会解压到系统临时目录中单独创建的子目录。只打包 `Rebuild` 的经过核查的成品。请勿将原始压缩包、临时解压目录、上游默认角色或用户的个人数据添加到交付物。

需要验证从源码重编辅助程序时，使用另一个临时输入目录，仅按上述清单保留各文件的原相对路径，再将 `-Assets` 指向新目录并更换输出路径。脚本找不到两个可选 EXE 时将编译它们。不要替换正在使用的辅助程序。比较版本清单时，编译时间、模块 ID 等可能改变摘要，需另行验证行为。

## 代码导览

- `Launcher.cs` 处理单实例、配置、角色卡更新和异常恢复。`ChatClear.cs` 与 `KaesiDialogue.cs` 负责历史记录、剧情触发、上文修正和本地问答。
- `ChaosPose.cs` 与 `ChaosMusic.cs` 处理互动、菜单、时钟、游戏面板和音乐检测。手动添加入口由独立的 GameAdd.cs 文件选择器提供。两份原有游戏辅助程序的源码见 `GameList.cs`、`ChaosGamePad.cs`。
- `StartImport.cs`、`Gate.cs`、`Adapt.cs`、`ChaosForms.cs`、`FormRig.cs` 和 `SafeStorage.cs` 处理本机皮肤与安全保存。`StartImport.cs` 编译为「导入卡俄斯皮肤.exe」，调用 `MateEngine_Q/KaesiSkinWindow.exe`。后者由 `Gate.cs`、`Adapt.cs` 和 `SafeStorage.cs` 编译，校验用户主动选取的单个原始 PMX 及其配套文件。
- `DataPatch.ps1` 调整设置重置、表情映射和存储调用。`Ui44Patch.ps1` 修正 `Assembly-CSharp.dll` 的周闹钟计算和托盘文案，并修改 `Kirurobo.UniWindowController.dll` 的 `UpdateClickThrough`，通过 `ChaosPose.ClockWindowHit` 识别时钟区域，保留其他区域的窗口穿透偏好。组件署名和 MIT 原文见 [UniWindowController 0.9.6](ThirdParty/UniWindowController-0.9.6.txt)。
- `strip.py` 针对上述固定版本移除上游默认角色，保留加载外部角色所需的组件模板，写入初始提示。Q2 的缩略图来源路径在打包副本中匿名化。模型署名、许可和图像像素保持原样。
- `Integrate.ps1`、`MusicHooks.ps1`、`ReleasePatch.ps1` 和 `CompatPatch.ps1` 完成引擎接入。`LlmPatch.ps1` 设置推理后端、聊天历史保存及日志行为。
- `ReleaseNotices.ps1` 验证 `ThirdParty/SHA256.txt` 和清单中各项，把通知复制到成品，并按原始 ZIP 与实际输出生成二进制版本清单和重建输入摘要。基线或许可更新时应复核来源、组件版本和清单。保留文件换行格式，避免自动换行转换改变摘要。

## 对应源码和许可

本版本在 [r50](https://github.com/1010huan/KaesiPet/tree/r50) 发布。引擎基线固定在官方发行标签所指向的提交。早期第三方通知索引引用的是上游历史中的 fb33b3e5f8636365c2dec48f88626394cf4bb33c，两棵树的 C# 文件一致。保留原第三方通知及其摘要。定制代码和修改脚本与 [发行页](https://github.com/1010huan/KaesiPet/releases/tag/r50) 的源码包对应。用 Git 克隆后可执行 git submodule update --init 获取固定版本的上游源码。

本改版代码遵循原 MateEngine Pro License v2.1。请保留全部署名、通知和许可，并遵循其中关于对应源码、非商业使用与分发渠道的条款。角色、贴图与第三方组件各按其授权使用。黑衣 Q2 仅获准由作者随本桌宠提供，不得单独提取或分发。

## 修订版 49 的回归检查

- 「手动添加」使用系统选择框，支持多选，不运行游戏，不自动切换模式。它与名单管理器共享排他锁，合并路径并原子替换 Games.txt，保留既有项。自动和手动模式每秒检查名单时间戳，只有名单变化才刷新识别。确认取消、重复添加、移除、禁用和重启。
- 分开验证游戏识别、助手连接和真实按键响应。自动和手动模式共用识别规则。手动模式下道具常驻，助手仍按实际前台游戏决定是否联动。
- 独立版 FF14 只匹配主程序，Steam 库遵循 Steam 选项。WeGame 增加库路径、鸣潮和洛克王国的主程序路径组合，以及游戏目录附近的 rail_files 标记。最多检查五级目录中的指定文件是否存在，不枚举文件。确认大厅、启动器、通用 Client 名称和安装程序不触发。
- 游戏菜单只保留最近 30 秒匹配时的助手连接状态，切换模式会重置。提示不核验实体按键，不新增按键读取、记录和权限请求。检查标记与顶行气泡间距和极限屏幕位置。

- 右键首页的「退出桌宠」单独占一行，使用 `ChaosBubbles.png` 的第 16 行。检查启动期间的短菜单、动作全部可用的完整菜单和桌面四角。退出入口与「更多」、游戏页和形态页的槽位分开，避免切页误触。点击「返回」后，在 Windows 双击间隔内忽略落在同一位置的退出点击。重新右键打开首页时可立即退出。
- 点击退出和设置页的退出按钮共用 `QuitPet()`。先写入待保存的漫步选项，再请求 Unity 正常退出。检查引擎和启动器均退出，下一次启动可以读取设置。

- 在本地模型生成期间编辑下一条消息，等自然结束后续写。测试末尾、中间和部分选中三种情况。仅在自然完成且编辑框已有焦点时跳过二次激活。
- 检查复合问句的本地日期与星期、拒谈话题后的新问题、餐叉中译英和中译法，以及红心分步输入与粘贴的一致性。
- `Ui44Patch.ps1` 给 UniWindow 的每个拖动组件单独记录窗口尺寸。窗口改变大小时按比例更新抓取偏移和拖动目标。以不同显示缩放往返拖动，再测同屏和贴窗坐姿。
- 用空文件、普通文本和仅含 PMX 标记的无效文件确认三种提示。导入仍要求原版文件。

- 用空白测试账户验证聊天加载、说明展开与收起、打开全文、停止生成和超时。只有完整问答会写入历史。下一轮可以继续发送，原有草稿优先保留。
- `Integrate.ps1` 在聊天输入框使用 `KaesiChatInput`，仅对该子类允许代理对通过旧字体检查。表情在界面上显示为简码，发送后还原为 Unicode。其他输入框沿用原始字符校验。
- `Ui44Patch.ps1` 在原重置回调保存后同步五项漫步设置。新建闹钟和计时器使用中文默认名。测试重置请用独立配置，确认不会改动自定义角色卡和皮肤。
- 已安装的原版角色卡按完整文件哈希迁移。自行编辑过的非空卡保留。缺少运行库时仍由用户决定是否安装。
