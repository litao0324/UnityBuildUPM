#if UNITY_IOS
using System;
using System.IO;
using UnityEditor.iOS.Xcode;
using UnityEngine;

namespace KKMobile.UnityBuildExporter
{
    public static class IosXcodePostprocessor
    {
        // 项目在原回调中传入 Unity-iPhone 主 target 的签名和链接参数。
        public static void ApplyMainProjectSettings(
            string exportPath,
            string teamId,
            string signingStyle,
            Action<PBXProject, string> applyLinkerFlags,
            string signingIdentity = null,
            string provisioningProfile = null)
        {
            string projectPath = PBXProject.GetPBXProjectPath(exportPath);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);

            string mainTarget = project.GetUnityMainTargetGuid();
            string frameworkTarget = project.GetUnityFrameworkTargetGuid();
            SetFrameworkMarketingVersion(project, frameworkTarget);
            AddFrameworkCleanupPhase(project, mainTarget);

            project.SetBuildProperty(project.ProjectGuid(), "ALWAYS_EMBED_SWIFT_STANDARD_LIBRARIES", "NO");
            project.SetBuildProperty(frameworkTarget, "ALWAYS_EMBED_SWIFT_STANDARD_LIBRARIES", "NO");
            project.SetBuildProperty(mainTarget, "ALWAYS_EMBED_SWIFT_STANDARD_LIBRARIES", "YES");
            applyLinkerFlags(project, mainTarget);

            project.SetTeamId(mainTarget, teamId);
            project.SetBuildProperty(mainTarget, "CODE_SIGN_STYLE", signingStyle);
            project.SetBuildProperty(mainTarget, "DEVELOPMENT_TEAM", teamId);
            if (signingStyle == "Manual")
            {
                project.SetBuildProperty(mainTarget, "CODE_SIGN_IDENTITY", signingIdentity);
                project.SetBuildProperty(mainTarget, "PROVISIONING_PROFILE_SPECIFIER", provisioningProfile);
                project.SetBuildProperty(mainTarget, "CODE_SIGN_IDENTITY[sdk=iphoneos*]", signingIdentity);
                project.SetBuildProperty(mainTarget, "PROVISIONING_PROFILE_SPECIFIER[config=Release]", provisioningProfile);
                project.SetBuildProperty(mainTarget, "CODE_SIGN_IDENTITY[config=Release]", signingIdentity);
            }

            project.WriteToFile(projectPath);
            AddEncryptionDeclarationIfMissing(exportPath);
        }

        // 供后续回调写入 UnityFramework 版本和项目约定的 Info.plist 值。
        public static void ApplyFrameworkVersionAndPlist(string exportPath, string cameraUsageDescription = null)
        {
            string projectPath = PBXProject.GetPBXProjectPath(exportPath);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);
            SetFrameworkMarketingVersion(project, project.GetUnityFrameworkTargetGuid());
            project.WriteToFile(projectPath);

            string plistPath = Path.Combine(exportPath, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetString("UIUserInterfaceStyle", "Dark");
            if (cameraUsageDescription != null)
            {
                plist.root.SetString("NSCameraUsageDescription", cameraUsageDescription);
            }

            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            plist.WriteToFile(plistPath);
        }

        private static void SetFrameworkMarketingVersion(PBXProject project, string frameworkTarget)
        {
            project.SetBuildProperty(frameworkTarget, "MARKETING_VERSION", "1.0.0");
        }

        private static void AddFrameworkCleanupPhase(PBXProject project, string mainTarget)
        {
            // 清理 UnityFramework 内嵌的 Frameworks 目录，避免 TestFlight 拒绝包含嵌套框架的包。
            const string scriptName = "Delete File Run Script";
            const string shellPath = "/bin/sh";
            const string script = "cd \"${CONFIGURATION_BUILD_DIR}/${UNLOCALIZED_RESOURCES_FOLDER_PATH}/Frameworks/UnityFramework.framework/\"\n" +
                                  "if [[ -d \"Frameworks\" ]];\n" +
                                  "then rm -fr Frameworks\n" +
                                  "fi";

            if (!string.IsNullOrEmpty(project.GetShellScriptBuildPhaseForTarget(mainTarget, scriptName, shellPath, script)))
            {
                Debug.Log("!!!Repeatedly adding Delete File Run Script!!!");
                return;
            }

            project.AddShellScriptBuildPhase(mainTarget, scriptName, shellPath, script);
            Debug.Log("add delete sh success");
        }

        private static void AddEncryptionDeclarationIfMissing(string exportPath)
        {
            const string key = "ITSAppUsesNonExemptEncryption";
            string plistPath = Path.Combine(exportPath, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);

            if (plist.root.values.ContainsKey(key))
            {
                Debug.Log("ITSAppUsesNonExemptEncryption 已存在，无需修改");
                return;
            }

            // 默认顺序回调沿用已有字符串类型，顺序 80 的回调按项目原规则写入布尔值。
            plist.root.SetString(key, "false");
            File.WriteAllText(plistPath, plist.WriteToString());
            Debug.Log("ITSAppUsesNonExemptEncryption 键已添加到 Info.plist");
        }
    }
}
#endif
