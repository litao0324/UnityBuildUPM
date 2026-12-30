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

            applySettings(ExportArguments.ReadCommandLine());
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

            if (target == BuildTarget.Android)
            {
                EditorUserBuildSettings.exportAsGoogleAndroidProject = true;
                if (BuildPipeline.BuildPlayer(build).summary.result != BuildResult.Succeeded)
                {
                    EditorApplication.Exit(1);
                    return;
                }
            }
            else if (BuildPipeline.BuildCanBeAppended(target, exportPath) == CanAppendBuild.Yes)
            {
                BuildPipeline.BuildPlayer(
                    build.scenes, exportPath, target, BuildOptions.AcceptExternalModificationsToPlayer);
            }
            else
            {
                BuildPipeline.BuildPlayer(build);
            }

            CopyPlatformFiles(platformFilesPath, exportPath);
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
