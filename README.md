# KKMobile Unity Build Exporter

Unity 2022.3.62f2 的 Editor 包，用于导出 Android Gradle 和 iOS Xcode 工程。游戏可通过自己的导出入口调用 `ProjectExporter.Export`，传入导出目录、平台文件目录、版本及环境设置回调和资源构建回调。

查看 [ArrowOut 构建时序图](#arrowout-构建时序图)，了解 Jenkins 如何调用导出器、校验导出结果并生成安装包。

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

发布新版时更新 `package.json` 的版本并创建对应的新标签。项目升级只需将 URL 后的标签换为目标版本，再由 Unity 刷新 `packages-lock.json`。将清单和锁文件一同提交，锁文件中的 `hash` 记录标签实际解析到的提交。已发布的标签应固定在发布时的提交。

使用私有仓库时，开发机和 Jenkins 节点上运行 Unity 的账号均需具备仓库的读取权限。HTTPS 使用预先配置的 Git 凭据，SSH 使用有权限的密钥。

两阶段实施方案、验收记录和回滚步骤见[计划书](Documentation~/PLAN.md)。

## ArrowOut 构建时序图

图中以 UPM `v0.1.0` 和 [Jenkins 共享库 `9860628`](https://github.com/litao0324/UnityBuildJenkins/tree/98606286df0c6dac9304a4341ef2e5f8a35f67e5) 为例。隔离构建选择 `JenkinsBuild_Test` 分支或显式指定 `metadata: 'manifest'` 时，Jenkins 会校验本次导出的 `unity-export.json`。清单缺失或校验失败会终止构建。只有未启用清单时，Jenkins 才直接读取导出工程和 `Env.txt`。

iOS 默认运行项目的 `AutoBuild.sh`，也可在隔离构建中选择共享脚本 `build-ios.sh`。图中列出了两条路径及不同 profile 的归档和交付行为。

[查看高清 PNG](Documentation~/ArrowOut-构建时序图.png) · [编辑用 SVG 源文件](Documentation~/ArrowOut-构建时序图.svg)

![ArrowOut 构建时序图，展示 Jenkins 选择配置、Unity 导出与清单校验、Android 和 iOS 打包及交付流程](Documentation~/ArrowOut-构建时序图.png)
