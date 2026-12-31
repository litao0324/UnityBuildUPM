# KKMobile Unity Build Exporter

Unity 2022.3.62f2 的 Editor 包，用于导出 Android Gradle 和 iOS Xcode 工程。游戏可通过自己的导出入口调用 `ProjectExporter.Export`，传入导出目录、平台文件目录、版本及环境设置回调和资源构建回调。

查看 [Unity 通用构建时序图](#unity-通用构建时序图)，了解 Jenkins、游戏项目和 UPM 如何协作完成 Android 与 iOS 构建。

## 导出准备

- `ProjectBuildSettings.Apply` 写入 Unity 版本设置，在入口场景调用项目传入的 `TestManager` 字段更新方法，再保存场景。导出和 Inspector 共用 `BuildEnvironmentFile`，`Env.txt` 第一位是前端、第二位是后台，`0` 为 Sandbox、`1` 为 Prod。关闭版本及环境覆盖时，iOS Build 号仍从命令行写入。
- `AssetBundlePreparation.Build` 清理旧的 AssetBundle 输出和 StreamingAssets 中的 Bundle，刷新资源库并移除未使用的 Bundle 名。项目传入原有的输出路径和 ResKit 构建方法。
- Traffic 在版本及环境回调中生成 Excel 数据并设置 IL2CPP。两个麻将项目在资源构建后、iOS 导出前关闭 CocoaPods 静态链接。HexaSort 本地 iOS 入口共用参数及设置写入，继续使用自定义路径和原有的失败退出规则。

## 构建后处理

- 项目的默认顺序 `[PostProcessBuild]` 调用 `AndroidGradlePostprocessor.Process`，清理 `launcher/build` 并设置 Gradle Wrapper 8.13。ArrowOut、HexaSort 和两个麻将项目还启用通知库的 `minifyEnabled false` 修补。
- iOS 在同一个默认顺序回调调用 `IosXcodePostprocessor.ApplyMainProjectSettings`。项目传入 Team ID、签名方式和修改链接参数的回调。手动签名还传入证书名称和描述文件名称。包处理 UnityFramework 版本、Swift 库嵌入、清理脚本和缺省的加密声明。
- HexaSort 和 Traffic 在各自的 `[PostProcessBuild(80)]` 调用 `IosXcodePostprocessor.ApplyFrameworkVersionAndPlist`，继续设置 UnityFramework 版本、深色界面及布尔型加密声明。Traffic 另外传入原相机用途说明。

## 导出结果清单

标准 `ProjectExporter.Export` 入口支持成对传入 `-exportManifest <绝对文件路径>` 和 `-exportManifestId <本次导出 ID>`。调用方须先建立清单所在目录，每次导出使用新文件路径和 ID。Unity 在成功完成导出、项目回调及平台文件复制后，读取生成工程的版本及 `Env.txt`，再写入 `unity-export.json`。清单中的 `exportPath` 相对于 Unity 工程根目录。省略两个参数时沿用原导出行为。

## 引用包

本地联调时，项目可以在 `Packages/manifest.json` 中使用从 `Packages/` 指向 UPM 源码目录的 `file:` 相对路径。[Unity Package Manager 文档](https://docs.unity3d.com/2022.3/Documentation/Manual/upm-localpath.html)

游戏仓库在 `Packages/manifest.json` 中通过 Git 标签选定发布版本，例如 `https://github.com/litao0324/UnityBuildUPM.git#v0.1.0`。也可使用相同标签的 SSH URL。

发布新版时更新 `package.json` 的版本并创建对应的新标签。项目升级只需将 URL 后的标签换为目标版本，再由 Unity 刷新 `packages-lock.json`。将清单和锁文件一同提交，锁文件中的 `hash` 记录标签实际解析到的提交。后续发布应保持已有标签不变。

`v0.1.0` 标签此次从 `42c3ec6` 移至文档更新提交，导出器代码和包版本未变。已有项目的锁文件可能仍指向原提交，核对实际依赖时请查看锁文件中的 `hash`。

使用私有仓库时，开发机和 Jenkins 节点上运行 Unity 的账号均需具备仓库的读取权限。HTTPS 使用预先配置的 Git 凭据，SSH 使用有权限的密钥。

两阶段实施方案、验收记录和回滚步骤见[计划书](Documentation~/PLAN.md)。

## Unity 通用构建时序图

下图适用于通过 [Jenkins 共享库 `1853adf`](https://github.com/litao0324/UnityBuildJenkins/tree/1853adf6765ae3d1906dd13e1a609ccf30bc22d9) 调用 UPM `v0.1.0` 标准导出入口的项目。每次构建只执行目标平台对应的流程。

| 参与方 | 共用流程 | 项目可配置的部分 |
| --- | --- | --- |
| Jenkins | 检出源码、启动 Unity、读取构建信息、调用原生工具 | 作业配置、源码分支、执行方式、归档及交付渠道 |
| 游戏项目 | 从 `unity.method` 指定的入口调用 `ProjectExporter.Export` | 实现 `applySettings` 和 `buildAssetBundles`，按需传入 `preparePlayer` 并注册平台后处理回调 |
| UPM | 解析参数、按顺序调用项目回调、切换平台、导出工程并按需写入清单 | 由项目传入目标平台、导出路径和平台文件目录，导出路径须与作业配置一致 |

**导出清单**由 Jenkins 配置控制，分支名只用于选择游戏源码。在项目 YAML 的 `unity` 下设置 `metadata: manifest` 会对正式和隔离构建生效。仅需单独验收时，可在隔离入口传入 `metadata: 'manifest'`。启用后，`unity-export.json` 缺失或校验失败会终止构建。两处均未配置时，Jenkins 直接读取导出工程和 `Env.txt`。

**iOS 打包**默认使用 `legacy`，由项目配置和脚本决定归档次数与导出顺序。`shared` 使用共享脚本 `build-ios.sh`，从一次归档中导出所需的 IPA。两种方式都生成 Ad Hoc 包，只有 profile 允许且开启 `BUILD_APPSTORE` 时才额外生成 App Store 包。

[查看高清 PNG](Documentation~/Unity-通用构建时序图.png) · [下载可编辑的 SVG 源文件](Documentation~/Unity-通用构建时序图.svg)

![Unity 通用构建时序图，展示 Jenkins 调度、项目回调、UPM 导出与清单校验、Android 和 iOS 打包及交付流程](Documentation~/Unity-通用构建时序图.png)
