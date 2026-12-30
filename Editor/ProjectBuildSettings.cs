using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KKMobile.UnityBuildExporter
{
    public static class ProjectBuildSettings
    {
        private const string EntryScenePath = "Assets/MainGame/Scene/EnterScene.unity";
        private const string EnvironmentObjectName = "TestManager";

        public static void Apply<T>(ExportArguments settings, Action<T, bool, bool> setEnvironment)
            where T : Component
        {
            // Jenkins 的 iOS Build 号独立于版本和环境覆盖开关。
#if UNITY_IOS
            PlayerSettings.iOS.buildNumber = settings.VersionCode.ToString();
#endif
            if (!settings.OverrideVersionAndEnvironment)
            {
                return;
            }

            PlayerSettings.bundleVersion = settings.VersionName;
#if UNITY_ANDROID
            PlayerSettings.Android.bundleVersionCode = settings.VersionCode;
#endif

            var scene = EditorSceneManager.OpenScene(EntryScenePath);
            var environmentObject = GameObject.Find(EnvironmentObjectName);
            if (environmentObject == null || !environmentObject.TryGetComponent<T>(out var environment))
            {
                return;
            }

            // 先保存场景，再按现有 Jenkins 格式记录应用和后台环境。
            setEnvironment(environment, settings.IsProduction, settings.IsProductionBackend);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveOpenScenes();

            BuildEnvironmentFile.Write(settings.IsProduction, settings.IsProductionBackend);
        }
    }
}
