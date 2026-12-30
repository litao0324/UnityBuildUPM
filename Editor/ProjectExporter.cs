using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace KKMobile.UnityBuildExporter
{
    public static class ProjectExporter
    {
        public static void Export(
            BuildTarget target,
            string exportPath,
            string platformFilesPath,
            Action<ExportArguments> applySettings,
            Action<BuildTarget> buildAssetBundles,
            Action preparePlayer = null)
        {
            BuildTargetGroup targetGroup;
            switch (target)
            {
                case BuildTarget.Android:
                    targetGroup = BuildTargetGroup.Android;
                    break;
                case BuildTarget.iOS:
                    targetGroup = BuildTargetGroup.iOS;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(target), target, "Unsupported export target.");
            }

            var arguments = ExportArguments.ReadCommandLine();
            bool writeManifest = arguments.ExportManifestPath != null;
            if (writeManifest)
            {
                ExportManifest.ValidateDestination(arguments.ExportManifestPath);
            }

            applySettings(arguments);
            EditorUserBuildSettings.SwitchActiveBuildTarget(targetGroup, target);
            buildAssetBundles(target);
            preparePlayer?.Invoke();
            PlayerSettings.SplashScreen.showUnityLogo = false;

            var build = new BuildPlayerOptions
            {
                scenes = Array.ConvertAll(EditorBuildSettings.scenes, scene => scene.path),
                options = target == BuildTarget.Android ? BuildOptions.CompressWithLz4 : BuildOptions.None,
                target = target,
                locationPathName = exportPath
            };

            BuildReport report;
            if (target == BuildTarget.Android)
            {
                EditorUserBuildSettings.exportAsGoogleAndroidProject = true;
                report = BuildPipeline.BuildPlayer(build);
            }
            else if (BuildPipeline.BuildCanBeAppended(target, exportPath) == CanAppendBuild.Yes)
            {
                report = BuildPipeline.BuildPlayer(
                    build.scenes, exportPath, target, BuildOptions.AcceptExternalModificationsToPlayer);
            }
            else
            {
                report = BuildPipeline.BuildPlayer(build);
            }

            // 旧入口沿用原退出规则。启用清单时，两端均要求 Unity 明确报告导出成功。
            if ((target == BuildTarget.Android || writeManifest) && report?.summary.result != BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
                return;
            }

            CopyPlatformFiles(platformFilesPath, exportPath);
            if (writeManifest)
            {
                ExportManifest.Write(target, exportPath, arguments.ExportManifestPath, arguments.ExportManifestId);
            }
        }

        private static void CopyPlatformFiles(string sourcePath, string targetPath)
        {
            if (!Directory.Exists(sourcePath))
            {
                return;
            }

            foreach (string directory in Directory.GetDirectories(sourcePath, "*", SearchOption.AllDirectories))
            {
                Directory.CreateDirectory(Path.Combine(targetPath, Path.GetRelativePath(sourcePath, directory)));
            }

            foreach (string file in Directory.GetFiles(sourcePath, "*.*", SearchOption.AllDirectories))
            {
                File.Copy(file, Path.Combine(targetPath, Path.GetRelativePath(sourcePath, file)), true);
            }
        }
    }
}
