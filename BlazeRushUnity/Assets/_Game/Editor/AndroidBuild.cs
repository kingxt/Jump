using System.IO;
using BlazeRush.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BlazeRush.Editor
{
    public static class AndroidBuild
    {
        [MenuItem("BlazeRush/Build Android APK")]
        public static void BuildApk()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                throw new BuildFailedException("Install Android Build Support, SDK & NDK Tools and OpenJDK in Unity Hub.");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Switch to Android in Build Profiles or pass -buildTarget Android.");

            string scene = BlazeRushAutoBootstrap.CreatePhase1SceneAsset();
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/Android/BlazeRush.apk"));
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            bool bundle = EditorUserBuildSettings.buildAppBundle;
            bool export = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            // Use only the Input System on Android, keeping the editor and iOS settings intact.
            using var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var input = settings.FindProperty("activeInputHandler");
            int originalInput = input.intValue;
            try
            {
                input.intValue = 1;
                settings.ApplyModifiedPropertiesWithoutUndo();
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { scene },
                    locationPathName = output,
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException($"Android build failed: {report.summary.result}");
                Debug.Log($"[BlazeRush] Android APK: {output}");
            }
            finally
            {
                settings.Update();
                settings.FindProperty("activeInputHandler").intValue = originalInput;
                settings.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                EditorUserBuildSettings.exportAsGoogleAndroidProject = export;
                EditorUserBuildSettings.buildAppBundle = bundle;
            }
        }
    }
}
