using System;
using System.IO;

namespace KKMobile.UnityBuildExporter
{
    public static class AndroidGradlePostprocessor
    {
        private const string GradleDistribution =
            "distributionUrl=https\\://services.gradle.org/distributions/gradle-8.13-bin.zip";

        // 导出目录可被重复使用，先清理 launcher 的构建产物，再修补生成的 Gradle 文件。
        public static void Process(string exportPath, bool disableNotificationMinification = false)
        {
            string launcherBuildDir = Path.Combine(exportPath, "launcher/build");
            if (Directory.Exists(launcherBuildDir))
            {
                Directory.Delete(launcherBuildDir, true);
            }

            ReplaceFirstMatchingLine(
                Path.Combine(exportPath, "gradle/wrapper/gradle-wrapper.properties"),
                line => line.StartsWith("distributionUrl="), GradleDistribution);

            if (disableNotificationMinification)
            {
                ReplaceFirstMatchingLine(
                    Path.Combine(exportPath, "unityLibrary/mobilenotifications.androidlib/build.gradle"),
                    line => line.Contains("minifyEnabled"), "minifyEnabled false");
            }
        }

        private static void ReplaceFirstMatchingLine(string filePath, Predicate<string> matches, string replacement)
        {
            if (!File.Exists(filePath))
            {
                return;
            }

            string[] lines = File.ReadAllLines(filePath);
            int index = Array.FindIndex(lines, matches);
            if (index >= 0)
            {
                lines[index] = replacement;
            }

            File.WriteAllLines(filePath, lines);
        }
    }
}
