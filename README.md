# KKMobile Unity Build Exporter

Unity 2022.3.62f2 的 Editor 包，用于导出 Android Gradle 和 iOS Xcode 工程。游戏通过自己的导出入口调用 `ProjectExporter.Export`，传入导出目录、平台文件目录、版本及环境设置回调和资源构建回调。项目仍负责自己的 Unity 构建后处理。

游戏仓库可以在 `Packages/manifest.json` 中使用 HTTPS 或 SSH Git URL，通过 `#<提交 SHA>` 或 `#<Git 标签>` 指定包版本。将 Unity 生成的 `packages-lock.json` 与清单一同提交。

例如，`https://github.com/litao0324/UnityBuildUPM.git#1dd76c1cb60139f1728239650e73648035058ecf` 使用 HTTPS 并固定到指定提交。

使用私有仓库时，开发机和 Jenkins 节点上运行 Unity 的账号均需具备仓库的读取权限。HTTPS 使用预先配置的 Git 凭据，SSH 使用有权限的密钥。

两阶段实施方案、验收记录和回滚步骤见[计划书](Documentation~/PLAN.md)。
