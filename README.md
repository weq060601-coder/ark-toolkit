# 方舟全能工具箱 · ARK Toolkit

《方舟：生存飞升》Steam Windows x64 版的中文选装工具。六个组件默认全部关闭，勾选需要的项目，再按顺序进入各自的管理界面。仅打开工具箱不会安装插件、启动游戏或修改存档。

**[下载 ARK-Toolkit.exe · v1.0.0-beta.1](https://github.com/weq060601-coder/ark-toolkit/releases/download/v1.0.0-beta.1/ARK-Toolkit.exe)**　[发布记录和 SHA-256](https://github.com/weq060601-coder/ark-toolkit/releases/tag/v1.0.0-beta.1)

![工具箱示例，使用模拟路径和选中状态](preview.png)

## 怎么用

1. 备份重要存档，完全退出方舟，等 Steam 不再写入游戏文件。需要 Windows 10 / 11 x64 及 .NET Framework 4.8。下载一个 EXE 即可，程序未签名。
2. 双击打开，勾选任意一项或多项。顶部路径仅供参考，各组件会独立检测安装位置。文件提示只代表发现了相关文件，无法证明功能运行正常。
3. 默认把所选独立工具解到工具箱旁的 `ARK-Tools-1.0.0-beta.1`。如下载目录在系统盘，可点「更改解包位置」换到其他可写目录。请选自己的空文件夹，避免与游戏目录或其他脚本混用。
4. 点「开始选装」，确认清单。每一项都能单独决定是否安装、还原或退出。关闭当前子工具后，可继续或取消余下步骤。取消不会撤销已经完成的操作。去云去雾通过工具箱直接管理，单独确认后才写入。
5. 安装结果以各工具提示为准。缺少某项依赖或遇到文件冲突时，可跳过该项继续。大部分工具无需常驻，存档管理器的自动备份功能需要后台监视程序。

## 可选组件

| 组件 | 适用范围及注意事项 |
| --- | --- |
| [存档管理器 1.2.0](https://github.com/weq060601-coder/ark-ascended-save-manager) | Steam 单机，按地图备份、管理保留策略和回档。启用时会注册计划任务。默认备份在游戏目录下的 `Save Backups\Auto Backups`，已有配置优先。运行安装器会使用 Windows 临时目录。 |
| [MapLite 1.1.0](https://github.com/weq060601-coder/ark-maplite) | 从本地资源生成清晰底图。增删 DLC 后重新扫描。会备份并移走可识别的旧 ASAMapTexture。单机实测地图为仙境，其他地图支持情况见原项目。 |
| [自动去云去雾](main.lua) | 仅单机，需事先配置兼容的 UE4SS。启用后进入地图执行 `r.fog 0` 和 `r.volumetricCloud 0`。脚本在 `ShooterGame\Saved\ARKSaveManager.map` 写本地地图状态，供存档管理器识别。可独立选装。 |
| [DLSS 帧生成 1.0.0 Beta 1](https://github.com/weq060601-coder/ark-dlssg) | 仅离线单机，面向 RTX 20 / 30，需要兼容驱动和硬件加速 GPU 计划。由安装器另行下载、校验约 86 MiB 的 [dlssg_for_sm86 0.4.2](https://github.com/sdli1995/dlssg_for_sm86/releases/tag/0.4.2)。工具箱不附带其 DLL。 |
| [PvE 抓取修复 1.0.0 Beta 1](https://github.com/weq060601-coder/ark-nondedicated-pve-fix) | 仅私人非专用房主，修改 `ArkAscended.exe` 后原签名将失效。只支持已识别的版本，房主还要启用 PvE 和飞行抓取。 |
| [ArkPatch 实验版](https://github.com/weq060601-coder/ArkPatch/tree/4723071cb1b349d8687866753ad2400c943a7935) | 从公开源码编译。需默认用户或系统路径下的 Python 3.13 x64，Steam 已登录。直接改写游戏文件及安装记录，存在重新下载风险。先还原补丁，再单独执行更新。详见原项目的限制和中断恢复步骤。 |

**模式切换**　打开多个管理界面只表示依次管理这些工具。请勿把离线单机组件用于联机或反作弊环境。进入私人联机前先移除单机专用组件。进入受保护模式前请还原主程序并移除不适用的第三方插件和加载器。工具箱不会自动切换模式。

**磁盘占用**　解包位置只决定工具文件存放位置。ArkPatch 的缓存、恢复材料和日志默认在 `%LOCALAPPDATA%\ArkPatch`，通常位于系统盘。可在首次使用前设置环境变量 `ARKPATCH_BACKUPS` 将备份指向 Steam 库外的本地目录，缓存位置不随之改变。

## 如何停用或还原

- 存档管理器请在已安装的管理器中进入「设置与更新」停用任务。保留备份库和游戏存档。
- 地图、DLSS 和 PvE 修复可重新勾选后在对应窗口卸载或还原。预先存在的第三方文件可能需要按原安装方法移除。
- 去云去雾重新勾选可停用。只对内容匹配的脚本切换 `enabled.txt` 标记，保留脚本及其他 Mod。若手工配置过 UE4SS 的 mods.txt，请自行核对启用状态。工具箱不安装或移除 UE4SS。
- ArkPatch 运行中或发生中断时保留恢复材料，按原项目说明恢复。仅删除工具箱及其解包目录不会撤销已经安装的组件或已完成的更新。

## 从源码构建

在 Windows PowerShell 中运行 `.\Build.ps1`。脚本按固定版本下载五个公开项目的文件，校验 SHA-256，编译 ArkPatch 和工具箱，并运行隔离测试。可预先将对应文件放入 `inputs` 后运行 `.\Build.ps1 -Offline`。输出为 `dist\ARK-Toolkit.exe`，测试文件在 `work`。

测试覆盖 64 种选择清单、组件提取及重复校验、冲突保护和模拟目录中的天气插件开关。未测试所有组合的游戏内兼容性。仅包含上述六项，不包含中文字体、汉化包、旧版地图脚本或游戏存档。

组件分别保留原项目的许可和声明。MapLite 目录含完整 Source.zip，包含 GPL 解码器对应的源码、许可和构建说明。ArkPatch 目录保留源码与说明。独立社区工具，与游戏开发商、Valve 和 NVIDIA 无隶属关系。

