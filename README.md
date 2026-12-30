# KKMobile Unity Build Exporter

Unity 2022.3.62f2 的 Editor 包，用于导出 Android Gradle 和 iOS Xcode 工程。游戏通过自己的导出入口调用 `ProjectExporter.Export`，传入导出目录、平台文件目录、版本及环境设置回调和资源构建回调。项目仍负责自己的 Unity 构建后处理。

游戏仓库在 `Packages/manifest.json` 中使用 SSH Git URL 并固定包提交 SHA。一同提交 Unity 生成的 `packages-lock.json`。开发机和 Jenkins 节点均需要读取该私有仓库的 Git 权限。
