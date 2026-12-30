using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif
using UnityEngine;

namespace KKMobile.UnityBuildExporter
{
    internal static class ExportManifest
    {
        [Serializable]
        private sealed class Receipt
        {
            public int schemaVersion = 1;
            public string exportId;
            public string platform;
            public string exportPath;
            public string versionName;
            public string buildNumber;
            public string environment;
            public string network;
        }

        internal static void ValidateDestination(string manifestPath)
        {
            if (!Path.IsPathFullyQualified(manifestPath))
            {
                throw new ArgumentException("-exportManifest requires an absolute file path.");
            }

            if (File.Exists(manifestPath) || Directory.Exists(manifestPath))
            {
                throw new IOException($"The export manifest destination already exists: {manifestPath}");
            }

            if (!Directory.Exists(Path.GetDirectoryName(manifestPath)))
            {
                throw new DirectoryNotFoundException($"The export manifest directory does not exist: {manifestPath}");
            }
        }

        internal static void Write(BuildTarget target, string exportPath, string manifestPath, string exportId)
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string fullExportPath = Path.GetFullPath(exportPath);
            string relativeExportPath = Path.GetRelativePath(projectRoot, fullExportPath).Replace('\\', '/');
            if (Path.IsPathRooted(relativeExportPath) || relativeExportPath == "." || relativeExportPath == ".." ||
                relativeExportPath.StartsWith("../", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("The exported project must be inside the Unity project directory.");
            }

            bool android = target == BuildTarget.Android;
            var (versionName, buildNumber) = android ? ReadAndroidVersion(fullExportPath) : ReadIosVersion(fullExportPath);
            if (string.IsNullOrWhiteSpace(versionName) || string.IsNullOrWhiteSpace(buildNumber))
            {
                throw new InvalidDataException($"The exported project is missing a version or build number: {fullExportPath}");
            }

            BuildEnvironmentFile.Read(out bool isProduction, out bool isProductionBackend);
            var receipt = new Receipt
            {
                exportId = exportId,
                platform = android ? "android" : "ios",
                exportPath = relativeExportPath,
                versionName = versionName,
                buildNumber = buildNumber,
                environment = isProduction ? "Prod" : "Sandbox",
                network = isProductionBackend ? "Prod" : "Sandbox"
            };

            // 临时文件和清单位于同一目录。完整写入之后才改名，且保留任何意外出现的目标文件。
            string temporaryPath = Path.Combine(Path.GetDirectoryName(manifestPath), $".unity-export-{Guid.NewGuid():N}.tmp");
            try
            {
                File.WriteAllText(temporaryPath, JsonUtility.ToJson(receipt, prettyPrint: true));
                File.Move(temporaryPath, manifestPath);
            }
            finally
            {
                File.Delete(temporaryPath);
            }
        }

        private static (string, string) ReadAndroidVersion(string exportPath)
        {
            string gradle = File.ReadAllText(Path.Combine(exportPath, "launcher", "build.gradle"));
            var version = Regex.Match(gradle, @"(?m)^[ \t]*versionName[ \t]+(?<quote>['""])(?<value>[^'""\r\n]+)\k<quote>(?=[ \t]*;?[ \t]*(?://|\r?$))");
            var buildNumber = Regex.Match(gradle, @"(?m)^[ \t]*versionCode[ \t]+(?<value>[0-9]+)(?=[ \t]*(?:;|//|\r?$))");
            return (version.Groups["value"].Value, buildNumber.Groups["value"].Value);
        }

        private static (string, string) ReadIosVersion(string exportPath)
        {
#if UNITY_IOS
            var plist = new PlistDocument();
            plist.ReadFromFile(Path.Combine(exportPath, "Info.plist"));
            plist.root.values.TryGetValue("CFBundleShortVersionString", out var version);
            plist.root.values.TryGetValue("CFBundleVersion", out var buildNumber);
            return (version?.AsString(), buildNumber?.AsString());
#else
            throw new InvalidOperationException("Writing an iOS export manifest requires Unity's iOS build target.");
#endif
        }
    }
}
