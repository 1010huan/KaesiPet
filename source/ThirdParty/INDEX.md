# 随包组件与第三方通知

引擎基线为 MateEngine `Public-Release-X3.3.0`，提交 `fb33b3e5f8636365c2dec48f88626394cf4bb33c`。每份许可保留原作者署名。下表可离线查看文件，来源链接仅供查证。运行包的 `说明/第三方组件与版本.txt` 记录实际文件名、版本资源、长度与摘要。许可和版本取证范围如下。

- `NAudio.Core` 和 `NAudio.Wasapi` 使用 NAudio 2.2.1。`Newtonsoft.Json` 对应 Json.NET 13.0.3。`VRM`、`VRM10`、`UniGLTF`、`UniHumanoid`、`VrmLib`、SpringBone 与 MToon 属于 UniVRM 0.128.3 相关包，保留总许可及各子库通知。
- `undream.llmunity.Runtime` 来自 LLMUnity 2.5.1。应用在此程序集上调整提示、保存和运行后端。USearch 相关库另附 Apache 2.0 许可。`LLMUnity-Third-Party` 是上游完整通知，提到的可选模型不等于实际打包内容。随包量化模型为 Llama 3.2 3B Instruct Q4_K_M。Meta 许可和五个 llama.cpp 后端的通知位于运行包的 StreamingAssets 下。`MateEngine-original-NOTICE` 中的 Qwen 引用属于上游历史记录。
- `com.rlabrecque.steamworks.net` 对应 2024.8.0。MIT 通知适用于 C# 封装。两份 `steam_api64.dll` 为 Valve 原生组件，单独适用原生许可。`Steamworks.NET.txt` 提供封装库基线说明。实际 DLL 版本与其不同，请查看运行包版本清单。有关原生 SDK 的说明见 [Valve 开发文档](https://partner.steamgames.com/doc/sdk/api)。
- `Kirurobo.UniWindowController` 与 LibUniWinC 对应 0.9.6。uWindowCapture 对应 1.1.0。DiscordRPC 的 Unity 封装和 C# 库分别保留通知。StandaloneFileBrowser 所用 Ookii.Dialogs 的版本资源为 1.0.0.0，署名 Sven Groot 2009。附作者原版 ZIP 内 `license.txt`，从 Windows-1252 转为 UTF-8，未更改文字。Unity 构建产物与作者 ZIP 的 DLL 摘要不同。
- Vulkan Loader 的版本资源为 1.3.283.0。Mono 通知取自 Unity 维护的 Mono 源码仓库，Novell.Directory.Ldap 保留其 AssemblyInfo.cs 开头的 MIT 许可。它们是归属参考，不能据此推断所有二进制的精确构建提交。Unity Player、原生库、字体和素材仍按各自适用条款使用。
- 同时保留基线工程中的 Liberation Sans、EmojiOne 及相关着色器和编辑工具的通知，便于追溯。此举不代表所有上游示例、字体和工具均已编入运行包，也不表示已经取得任何新增权利。

## 文件与来源

- [DiscordRPC-CSharp.txt](DiscordRPC-CSharp.txt) · [原件](https://raw.githubusercontent.com/Lachee/discord-rpc-csharp/933f22ff9b2417be04a7c71eca2de66ebd6d4ef7/LICENSE)
- [DiscordRPC-Unity-1.1.1.txt](DiscordRPC-Unity-1.1.1.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/DiscordRPC/LICENSE)
- [EmojiOne-Attribution.txt](EmojiOne-Attribution.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/MATE%20ENGINE%20-%20Packages/TextMesh%20Pro/Sprites/EmojiOne%20Attribution.txt)
- [Json.NET-13.0.3.txt](Json.NET-13.0.3.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/Packages/Newtonsoft.Json.13.0.3/LICENSE.md)
- [Kage-BRP.txt](Kage-BRP.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/MATE%20ENGINE%20-%20Shaders/kage-master/kage-master/kage-BRP/LICENSE)
- [LLMUnity-2.5.1.txt](LLMUnity-2.5.1.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/LLMUnity/LICENSE.md)
- [LLMUnity-Third-Party.txt](LLMUnity-Third-Party.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/LLMUnity/Third%20Party%20Notices.md)
- [LiberationSans-OFL.txt](LiberationSans-OFL.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/MATE%20ENGINE%20-%20Packages/TextMesh%20Pro/Fonts/LiberationSans%20-%20OFL.txt)
- [MToon.txt](MToon.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/MATE%20ENGINE%20-%20Packages/VRM/MToon/LICENSE)
- [MateEngine-original-NOTICE.txt](MateEngine-original-NOTICE.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/NOTICE.txt)
- [NAudio-2.2.1.txt](NAudio-2.2.1.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/Packages/NAudio.2.2.1/license.txt)
- [Novell.Directory.Ldap.txt](Novell.Directory.Ldap.txt) · [原件](https://raw.githubusercontent.com/Unity-Technologies/mono/4b21e5d607ddff5f77c71f2896d6f6ce61f6ea5f/mcs/class/Novell.Directory.Ldap/Novell.Directory.Ldap/AssemblyInfo.cs)
- [Ookii.Dialogs-2009.txt](Ookii.Dialogs-2009.txt) · [原件](https://www.ookii.org/Content/software/Ookii.Dialogs.zip)
- [PoiTexturePacker.txt](PoiTexturePacker.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/MATE%20ENGINE%20-%20Shaders/com.poiyomi.toon-9.2.79/_PoiyomiShaders/Scripts/poi-tools/Editor/PoiTexturePacker/LICENSE.txt)
- [Poiyomi-9.2.79.txt](Poiyomi-9.2.79.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/MATE%20ENGINE%20-%20Shaders/com.poiyomi.toon-9.2.79/LICENSE)
- [Poiyomi-LIL.txt](Poiyomi-LIL.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/MATE%20ENGINE%20-%20Shaders/com.poiyomi.toon-9.2.79/_PoiyomiShaders/ThirdPartyLicenses/LIL_LICENSE.txt)
- [Poiyomi-LTCGI.txt](Poiyomi-LTCGI.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/MATE%20ENGINE%20-%20Shaders/com.poiyomi.toon-9.2.79/_PoiyomiShaders/ThirdPartyLicenses/LTCGI_LICENSE.txt)
- [Poiyomi-RED_SIM.txt](Poiyomi-RED_SIM.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/MATE%20ENGINE%20-%20Shaders/com.poiyomi.toon-9.2.79/_PoiyomiShaders/ThirdPartyLicenses/RED_SIM_LICENSE.txt)
- [Poiyomi-SILENT.txt](Poiyomi-SILENT.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/MATE%20ENGINE%20-%20Shaders/com.poiyomi.toon-9.2.79/_PoiyomiShaders/ThirdPartyLicenses/SILENT_LICENSE.txt)
- [Poiyomi-UZUMORE.txt](Poiyomi-UZUMORE.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/MATE%20ENGINE%20-%20Shaders/com.poiyomi.toon-9.2.79/_PoiyomiShaders/ThirdPartyLicenses/UZUMORE_LICENSE.txt)
- [Steamworks.NET-2024.8.0.txt](Steamworks.NET-2024.8.0.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/MATE%20ENGINE%20-%20Packages/com.rlabrecque.steamworks.net/LICENSE.md)
- [ThryEditor.txt](ThryEditor.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/MATE%20ENGINE%20-%20Shaders/com.poiyomi.toon-9.2.79/_PoiyomiShaders/Scripts/ThryEditor/LICENSE)
- [USearch.txt](USearch.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/LLMUnity/Runtime/RAG/usearch/LICENSE)
- [UniGLTF-0.128.3.txt](UniGLTF-0.128.3.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/MATE%20ENGINE%20-%20Packages/UniGLTF/LICENSE.md)
- [UniVRM-v0.128.3.txt](UniVRM-v0.128.3.txt) · [原件](https://raw.githubusercontent.com/vrm-c/UniVRM/v0.128.3/LICENSE.txt)
- [UniWindowController-0.9.6.txt](UniWindowController-0.9.6.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/MATE%20ENGINE%20-%20Packages/Kirurobo/UniWindowController/LICENSE.md)
- [Unity-Mono.txt](Unity-Mono.txt) · [原件](https://raw.githubusercontent.com/Unity-Technologies/mono/4b21e5d607ddff5f77c71f2896d6f6ce61f6ea5f/LICENSE)
- [UnityStandaloneFileBrowser.txt](UnityStandaloneFileBrowser.txt) · [原件](https://raw.githubusercontent.com/gkngkc/UnityStandaloneFileBrowser/04a5d49ed2545556da8a7192e86c69bd47641f10/LICENSE.txt)
- [VRM-0.128.3.txt](VRM-0.128.3.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/MATE%20ENGINE%20-%20Packages/VRM/LICENSE.md)
- [Vulkan-Loader-v1.3.283.txt](Vulkan-Loader-v1.3.283.txt) · [原件](https://raw.githubusercontent.com/KhronosGroup/Vulkan-Loader/v1.3.283/LICENSE.txt)
- [lilToon-1.8.5.txt](lilToon-1.8.5.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/MATE%20ENGINE%20-%20Shaders/jp.lilxyzw.liltoon-1.8.5/LICENSE)
- [lilToon-Third-Party.txt](lilToon-Third-Party.txt) · [原件](https://github.com/shinyflvre/Mate-Engine/blob/fb33b3e5f8636365c2dec48f88626394cf4bb33c/Assets/MATE%20ENGINE%20-%20Shaders/jp.lilxyzw.liltoon-1.8.5/Third%20Party%20Notices.md)
- [uWindowCapture-v1.1.0.txt](uWindowCapture-v1.1.0.txt) · [原件](https://raw.githubusercontent.com/hecomi/uWindowCapture/v1.1.0/LICENSE.md)
