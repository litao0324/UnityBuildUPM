# Unity 构建导出器两阶段实施计划

首批 Jenkins 隔离验收覆盖 **ArrowOut 和 HexaSort 的 Android、iOS**。第一阶段抽离 Unity 导出代码，用现有 Jenkins 管线证明行为一致。第二阶段让 Jenkins 读取 Unity 的结构化导出结果。两阶段独立提交、验收和回滚。Traffic、Mahjong 和 Mahjong Match 也已在项目测试分支接入 UPM。

## 第一阶段 · 抽离 UPM 包，沿用现有管线

- 导出器位于 `UnityBuildUPM` 仓库，包名为 `com.kkmobile.unity-build-exporter`，首版面向 Unity `2022.3.62f2`。接入项目在 `Packages/manifest.json` 中固定 Git 发布标签，`packages-lock.json` 固定该标签解析出的提交。[仓库说明](../README.md)列出了 HTTPS 和 SSH 引用方式。
- 共享 Editor 包负责命令行参数解析、构造 `BuildPlayerOptions`、调用 Unity 导出 API、复制平台文件。游戏仓库通过适配器接入各自的版本与环境规则、AssetBundle 构建，以及 Gradle 和 Xcode 后处理。现有 `[PostProcessBuild]` 的执行时机和顺序沿用原实现。
- 先接 ArrowOut，验收后接 HexaSort。继续使用 `BuildExportor.ExportAndroid`、`BuildExportor.ExportIos`、原命令行参数、导出路径、版本文件和 `Env.txt` 格式。HexaSort 同时保留 `ExportIosLocal` 和自定义导出路径。各游戏按平台基线在本地仓库建立候选分支，Jenkins 用测试入口明确配置的仓库地址直接检出候选分支。打包逻辑和 `@isolated` 工作区沿用 `unity-ci@v0.6.0-test.12`。[现有隔离验收基线](https://github.com/litao0324/UnityBuildJenkins/blob/507bf695ad2f218d71a3d342510db86935bca3b4/docs/compatibility-acceptance.md#L148)

### iOS Build 号的现有写入流程

- **Unity 导出前。** Jenkins 把当次作业的 `BUILD_ID` 作为 `-versionCode` 传给 `BuildExportor.ExportIos`。ArrowOut（`b158a79b`）和 HexaSort（`3ab80884c`）的 `SetBuildConfig` 都在导出前写入 `PlayerSettings.iOS.buildNumber`，关闭 `IS_CUSTOM_VERSION` 时也照常写入。[Jenkins 参数来源](https://github.com/litao0324/UnityBuildJenkins/blob/507bf695ad2f218d71a3d342510db86935bca3b4/vars/unityCompatibility.groovy#L20)
- **Xcode 归档前。** Jenkins 将同一 `BUILD_ID` 作为 `AutoBuild.sh` 的第二个参数。两款游戏的脚本都用 `PlistBuddy` 将该值写入 `proj.ios/Info.plist` 的 `CFBundleVersion`，再调用 `xcodebuild archive`。ArrowOut 归档一次，按开关导出一到两个 IPA。HexaSort 开启商店包时先归档 App Store，再单独归档 Ad Hoc，两次写入同一个 Build 号。[脚本调用](https://github.com/litao0324/UnityBuildJenkins/blob/507bf695ad2f218d71a3d342510db86935bca3b4/vars/compatibilityIos.groovy#L65)
- **现有 IPA 对照。** 读取正式基线四个 IPA 内主应用的 `Info.plist`，ArrowOut #141 的 Ad Hoc 和 App Store 均为 `1.1.1 (141)`，HexaSort #1735 的两包均为 `1.5.7 (1735)`。[正式构建基线](https://github.com/litao0324/UnityBuildJenkins/blob/507bf695ad2f218d71a3d342510db86935bca3b4/docs/compatibility-acceptance.md#L3)

## 第二阶段 · 用 JSON 交接导出结果

- **清单内容。** 新版 UPM 包支持成对传入 `-exportManifest <绝对路径>` 和 `-exportManifestId <本次导出 ID>`。`unity-export.json` 包含 `schemaVersion`（初始值 `1`）、`exportId`、平台、相对 Unity 工程根目录的导出路径、实际版本名、Build 号及前后端环境。Android 从导出的 `launcher/build.gradle` 读取版本名和版本号。iOS 从导出工程主应用的 `Info.plist` 读取 `CFBundleShortVersionString` 和 `CFBundleVersion`。项目适配器按本次构建实际使用的设置记录环境。
- **每次导出使用独立清单。** Jenkins 在当前构建的输出目录内为每次 Unity 调用创建全新的子目录和唯一 `exportId`，同一构建内重试也分配新目录和 ID。启动 Unity 前确认目标清单文件尚未存在。Unity 确认 `BuildReport` 成功、项目后处理和平台文件复制完成后，先在同目录写完整临时文件，再原子重命名为 `unity-export.json`。
- **校验后进入打包。** 在 Jenkins 项目 YAML 中新增 `unity.metadata: manifest`。启用后，Jenkins 只在 Unity 成功退出后读取本次调用指定的文件，校验 `schemaVersion`、`exportId`、平台、必填字段及导出目录。导出路径须为相对路径，解析实际路径（含符号链接）后须位于当前 Unity 工程内，并指向作业配置预期的目录。iOS 还须确认清单记录的 `CFBundleVersion` 等于当次 `BUILD_ID`，随后继续把该 `BUILD_ID` 传给 `AutoBuild.sh`。Unity 失败、清单缺失或任一检查失败时，作业在导出阶段失败。省略该 YAML 配置的作业继续使用原有读取方式，新版 UPM 包兼容原命令行。[现有导出和读取逻辑](https://github.com/litao0324/UnityBuildJenkins/blob/507bf695ad2f218d71a3d342510db86935bca3b4/vars/unityCompatibility.groovy#L138)

## 验收与回滚

下表列出四个隔离作业的验收范围。第一阶段沿用 `v0.6.0-test.12` 的打包逻辑，已验证的场景复用既有记录，针对接入 UPM 的候选分支补齐验收证据。第二阶段使用固定的候选共享库标签检验清单交接。

| 测试作业 | 两阶段均须覆盖的场景和结果 |
| --- | --- |
| `ArrowOut_Test` | 默认参数和自定义版本及环境各跑一轮，两轮均生成 APK 和 AAB。 |
| `ArrowOut_iOS_Test` | `BUILD_APPSTORE=false` 时只导出 Ad Hoc。`true` 时从一次 Xcode 归档导出 Ad Hoc 和 App Store。 |
| `HexaSort_Test` | 默认参数和自定义版本及环境各跑一轮，两轮均生成 APK 和 AAB。使用替身覆盖 NAS 成功归档和 NAS 失败时阶段 `FAILURE`、整单 `UNSTABLE`。 |
| `HexaSort_iOS_Test` | `BUILD_APPSTORE=false` 时只归档和导出 Ad Hoc。`true` 时按 App Store、Ad Hoc 顺序分别归档和导出。 |

- **两阶段共同检查。** 对照原流程核对包名、包标识、版本、Build 号、签名与交付调用。逐个读取 iOS IPA 内主应用的 `CFBundleVersion` 并与该次运行的 `BUILD_ID` 对照。打包使用隔离 profile，交付验收使用 `android-delivery-test` 或 `ios-delivery-test` 记录 FileTool、TestFlight、NAS、Firebase 和通知调用。HexaSort NAS 失败场景传入 `nasFailure: true`。
- **第二阶段补验清单内容。** 关闭版本覆盖时，版本名取导出工程实际值，Android 版本号也取工程实际值，iOS Build 号仍等于 `BUILD_ID`。两款游戏的 Android 自定义场景覆盖前端选 `Prod`、后台输入 `Sandbox`，清单和产物记录均应为 `Prod / Prod`。
- **第二阶段补验失败行为。** 覆盖 Unity 导出失败、清单缺失或损坏、`exportId` 或平台不符、路径不匹配或越出工程目录，以及 iOS Build 号不符。防串用分别验证旧清单留在上次位置和被误放到本次位置。前一种情况模拟当前 Unity 成功退出但未写出新清单，后一种在当前 Unity 启动后放入旧清单，以验证 Jenkins 拒绝不匹配的 `exportId`。所有失败场景均须在导出阶段终止，并跳过打包和分发。
- **通过标准和回滚。** 每阶段以四个作业的全部适用场景达到预期为准。记录游戏提交、UPM 提交、共享库标签和各场景的 Jenkins 构建编号。第二阶段回滚时，恢复原共享库入口及作业的旧读取配置，新版 UPM 可继续接受旧调用。第一阶段按游戏回退适配器、包引用和锁文件的同一笔提交。正式作业切换另列验收批次。

### 第一阶段本地验收记录

本地 UPM 提交 `1dd76c1cb60139f1728239650e73648035058ecf` 已由 Unity `2022.3.62f2` 在空工程中从 Git 解析并编译。定向验证覆盖旧命令行参数、平台文件复制和覆盖。ArrowOut 候选提交 `7563f4f6e87e0f9996801bbbc2e44e2feeab90e0` 在 `unity-ci@v0.6.0-test.12` 的隔离交付记录模式下通过以下四个场景。

| 场景 | 构建 | 已核对 |
| --- | --- | --- |
| ArrowOut Android 默认 | ArrowOut_Test #16 | APK、AAB 均为 `1.1.5 (1150)`，环境 `Sandbox / Sandbox`。 |
| ArrowOut Android 自定义 | ArrowOut_Test #17 | APK、AAB 均为 `2.0.7 (2097)`，环境 `Prod / Prod`。 |
| ArrowOut iOS 关闭商店包 | ArrowOut_iOS_Test #11 | 一次归档，仅导出 Ad Hoc IPA `1.1.5 (11)`。 |
| ArrowOut iOS 开启商店包 | ArrowOut_iOS_Test #12 | 一次归档，导出 Ad Hoc 与 App Store IPA，均为 `1.1.5 (12)`。 |

四个场景的包标识、签名证书和交付参数均已核对。iOS 另外核对了分发描述文件和符号上传跳过记录。

HexaSort 的 Android 候选分支 `codex/unity-build-exporter-stage1`（`c5c0d5d254776c3bc4c202c71c1e0ac8cfe37b97`）基于 `CI_MASTER`，iOS 候选分支 `codex/unity-build-exporter-stage1-ios`（`b769d53d276f86b3abe51068dee87aed0e3be1f2`）基于已有 iOS 构建记录的 `3ab80884c`。两者固定同一 UPM 提交。当前 `CI_MASTER` 缺少 OxSDK 要求的 `Assets/StreamingAssets/iOS/ad_sdk_config.json`，因此 iOS 使用已验收的源码基线。配置缺失见 Jenkins 作业 `HexaSort_iOS_Test` 第 6 次构建。

Jenkins 本地验收配置提交 `f2104e55d9f3e1b65b93e33b7a8ba3124c420d2e` 基于 `v0.6.0-test.12`，仅新增两个显式使用构建节点本地只读 Git 镜像的作业配置。Android 默认打包、NAS 失败和 iOS 单包场景复用既有记录。候选提交补验 Android 自定义打包及 NAS 成功，以及 iOS 开启商店包时的两次归档。[HexaSort 既有验收记录](https://github.com/litao0324/UnityBuildJenkins/blob/507bf695ad2f218d71a3d342510db86935bca3b4/docs/compatibility-acceptance.md#L119)

| 场景 | 构建 | 已核对 |
| --- | --- | --- |
| HexaSort Android 自定义 | HexaSort_Test #9 | APK、AAB 均为 `2.0.7 (2097)`，环境 `Prod / Prod`。核对了正式基线签名、Firebase 测试路径、交付调用和模拟 NAS 结果的文件名、大小及 SHA-256。 |
| HexaSort iOS 开启商店包 | HexaSort_iOS_Test #7 | App Store 和 Ad Hoc 各归档一次，两份 IPA 都为 `1.5.7 (7)`。包标识、签名证书、分发描述文件和隔离交付调用均通过核对。 |

第一阶段本地验收通过。HexaSort 的两个通过记录都从测试配置声明的仓库地址直接检出各自的候选分支。四个隔离工作区的 Git 配置已检查，Jenkins 正式和测试作业配置均与验收前的快照一致。

### 第一阶段的远端测试记录

当时 ArrowOut 的 `JenkinsBuild_Test` 指向 `44839ab4`，HexaSort 指向 `3a1668b45`。Jenkins 直接从项目的 GitHub 仓库检出测试分支。两个历史提交通过构建节点的本地 Git 仓库引用 UPM `1dd76c1`。

已清理本次工作的本地候选副本、测试工作区中的旧候选引用和包探测缓存，保留本地 UPM 源码及既有验收记录。HexaSort 远端测试分支基于当前 `CI_MASTER`，仍缺少 `Assets/StreamingAssets/iOS/ad_sdk_config.json`。iOS 的第一阶段通过记录来自此前的 iOS 候选分支。

| `JenkinsBuild_Test` 构建 | 结果 |
| --- | --- |
| ArrowOut Android（`ArrowOut_Test` #18） | 通过。APK 和 AAB 均为 `1.1.5 (1150)`，签名已核验。 |
| ArrowOut iOS（`ArrowOut_iOS_Test` #13） | 通过。Ad Hoc 和 App Store IPA 均为 `1.1.5 (13)`，签名和分发描述文件已核验。 |
| HexaSort Android（`HexaSort_Test` #10） | 通过。APK 和 AAB 均为 `1.5.7 (1574)`，签名已核验。 |

三个作业均有直接从项目 GitHub 仓库检出 `JenkinsBuild_Test` 的记录，使用隔离打包模式，并归档了产物。

### 当前测试入口

- 五个项目的 `JenkinsBuild_Test` 统一使用 Git 发布标签 `v0.1.0`。该版本包含共享构建准备、两位 `Env.txt` 和导出清单。发布及项目升级方式见[仓库说明](../README.md#引用包)。
- ArrowOut 与 HexaSort 的清单验收需选择已接入导出器的源码，并在隔离入口传入 `metadata: 'manifest'` 或通过项目 YAML 启用清单。选择分支不会自动启用清单。验收记录应包含共享库版本、项目提交、UPM 锁定的提交以及 Jenkins 构建编号。
- HexaSort 当前测试分支的 iOS 验收仍需要项目提供适用于当前 OxSDK 的 `Assets/StreamingAssets/iOS/ad_sdk_config.json`。Mahjong 的实际 Editor 为 `6000.3.30f1`，需按该版本验证项目依赖解析。Jenkins 节点和第二台开发机的无缓存拉包也需单独留存结果。
