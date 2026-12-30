using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace KKMobile.UnityBuildExporter
{
    public static class AssetBundlePreparation
    {
        public static void Build(BuildTarget target, string bundlesOutputPath, Action<BuildTarget> buildBundles)
        {
            // 清除上一次的平台产物，再让项目的资源构建器生成当前平台的 Bundle 和索引。
            DeleteDirectoryIfPresent(bundlesOutputPath);
            DeleteDirectoryIfPresent(Path.Combine(Application.streamingAssetsPath, "AssetBundles"));
            AssetDatabase.Refresh();
            AssetDatabase.RemoveUnusedAssetBundleNames();
            AssetDatabase.Refresh();
            buildBundles(target);
        }

        private static void DeleteDirectoryIfPresent(string path)
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, true);
            }
        }
    }
}
