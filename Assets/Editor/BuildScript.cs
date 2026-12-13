#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArcherGame.EditorTools
{
    /// <summary>
    /// Сборка Android из командной строки (GitHub Actions / GameCI):
    ///   -executeMethod ArcherGame.EditorTools.BuildScript.BuildAndroid
    /// Параметры (аргументы -androidExportType/-androidVersionCode/-androidKeystoreName/... либо переменные окружения
    /// BUILD_AAB, BUILD_VERSION_CODE, KEYSTORE_PATH, KEYSTORE_PASS, KEY_ALIAS, KEY_PASS).
    /// Пустая сцена Main.unity создаётся автоматически — Bootstrap собирает всю игру кодом.
    /// </summary>
    public static class BuildScript
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("ArcherGame/Prepare Project Settings")]
        public static void PrepareSettings()
        {
            EnsureScene();

            PlayerSettings.companyName = "ArcherStudio";
            PlayerSettings.productName = "Archer Hunt";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.archerstudio.archerhunt");
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.gpuSkinning = true;

            // Старый Input Manager: проект использует Input.GetAxis / Input.touches
            try
            {
                var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
                if (assets != null && assets.Length > 0)
                {
                    var so = new SerializedObject(assets[0]);
                    var prop = so.FindProperty("activeInputHandler");
                    if (prop != null) { prop.intValue = 0; so.ApplyModifiedProperties(); }
                }
            }
            catch (Exception e) { Debug.LogWarning("Input handler not set: " + e.Message); }
            QualitySettings.vSyncCount = 0;
            AssetDatabase.SaveAssets();
        }

        static void EnsureScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        /// <summary>Параметр из командной строки (-name value) либо из переменной окружения NAME.</summary>
        static string Arg(string name, string env = null)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], "-" + name, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return env != null ? Environment.GetEnvironmentVariable(env) : null;
        }

        public static void BuildAndroid()
        {
            PrepareSettings();

            string exportType = Arg("androidExportType", "BUILD_AAB");
            bool aab = exportType == "androidAppBundle" || exportType == "1";
            EditorUserBuildSettings.buildAppBundle = aab;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;

            string vc = Arg("androidVersionCode", "BUILD_VERSION_CODE");
            if (int.TryParse(vc, out int code)) PlayerSettings.Android.bundleVersionCode = code;

            string ks = Arg("androidKeystoreName", "KEYSTORE_PATH");
            if (!string.IsNullOrEmpty(ks) && File.Exists(ks))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ks;
                PlayerSettings.Android.keystorePass = Arg("androidKeystorePass", "KEYSTORE_PASS");
                PlayerSettings.Android.keyaliasName = Arg("androidKeyaliasName", "KEY_ALIAS");
                PlayerSettings.Android.keyaliasPass = Arg("androidKeyaliasPass", "KEY_PASS");
            }

            string outDir = "Builds/Android";
            Directory.CreateDirectory(outDir);
            string outPath = Path.Combine(outDir, aab ? "ArcherHunt.aab" : "ArcherHunt.apk");

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outPath,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError("Build failed: " + report.summary.result);
                EditorApplication.Exit(1);
                return;
            }
            Debug.Log("Build OK: " + outPath + " (" + (report.summary.totalSize / 1048576) + " MB)");
        }
    }
}
#endif
