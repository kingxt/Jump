using System.IO;
using BlazeRush.Gameplay;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
#endif

namespace BlazeRush.Core
{
    /// <summary>
    /// Zero-setup bootstrapper & CLI iOS Xcode Exporter:
    /// 1. Pressing Play in ANY scene automatically mounts Level01SessionController.
    /// 2. Provides CLI batchmode build method `BlazeRush.Core.BlazeRushAutoBootstrap.BuildIOSFromCLI`
    ///    so Unity 6 can headlessly export the complete Metal Xcode iOS project!
    /// </summary>
    public static class BlazeRushAutoBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureSessionControllerOnPlay()
        {
            if (Object.FindFirstObjectByType<Level01SessionController>() == null &&
                Object.FindFirstObjectByType<ClimbSession>() == null)
            {
                GameObject host = new GameObject("BlazeRush_Phase1_Level01Host");
                host.AddComponent<Level01SessionController>();
            }
        }

#if UNITY_EDITOR
        [MenuItem("BlazeRush/Create Game Scene If Missing")]
        public static string CreatePhase1SceneAsset()
        {
            const string scenePath = "Assets/_Game/Scenes/Phase1_Level01_Kane.unity";
            if (File.Exists(scenePath)) return scenePath;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Additive);
            GameObject host = new GameObject("BlazeRush_Phase1_Level01Host");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<Level01SessionController>();

            Directory.CreateDirectory("Assets/_Game/Scenes");

            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log($"[BlazeRush] Saved Phase 1 Scene to {scenePath}.");
            return scenePath;
        }

        [MenuItem("BlazeRush/Export iOS Xcode Project")]
        public static void BuildIOSFromCLI()
        {
            const string scenePath = "Assets/_Game/Scenes/Phase1_Level01_Kane.unity";
            if (!File.Exists(scenePath)) CreatePhase1SceneAsset();

            PlayerSettings.companyName = "KingxtGames";
            PlayerSettings.productName = "赤焰冲顶";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, "com.kingxt.blazerush");
            PlayerSettings.SplashScreen.show = false; // Unity 6 Personal free splash removal!
            PlayerSettings.iOS.targetOSVersionString = "16.0";
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            PlayerSettings.iOS.appleDeveloperTeamID = "R5245LWLW9";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            string outputXcodeDir = System.Environment.GetEnvironmentVariable("BLAZE_IOS_OUTPUT");
            if (string.IsNullOrWhiteSpace(outputXcodeDir))
                outputXcodeDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../BlazeRushUnity_iOSBuild_v3"));
            Directory.CreateDirectory(outputXcodeDir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = outputXcodeDir,
                target = BuildTarget.iOS,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[BlazeRush] iOS Build Failed: {report.summary.result}");
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
            else
            {
                Debug.Log($"[BlazeRush] iOS Xcode Project exported successfully to: {outputXcodeDir}");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
        }
#endif
    }
}
