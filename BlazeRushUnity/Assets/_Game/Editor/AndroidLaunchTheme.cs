#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;

namespace BlazeRush.Editor
{
    public sealed class AndroidLaunchTheme : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string unityLibrary)
        {
            // The launcher module owns the adaptive icon. Inherit Unity's GameActivity
            // theme so the system splash and the window behind it share one color.
            string values = Path.Combine(unityLibrary, "..", "launcher", "src", "main", "res", "values");
            Directory.CreateDirectory(values);
            File.WriteAllText(Path.Combine(values, "blaze_launch.xml"), @"<resources>
    <color name=""blaze_launch_background"">#FFFFFF</color>
    <style name=""BlazeLaunchTheme"" parent=""BaseUnityGameActivityTheme"">
        <item name=""android:windowBackground"">@color/blaze_launch_background</item>
        <item name=""android:windowSplashScreenBackground"">@color/blaze_launch_background</item>
        <item name=""android:windowSplashScreenIconBackgroundColor"">@color/blaze_launch_background</item>
        <item name=""android:windowSplashScreenAnimatedIcon"">@mipmap/app_icon</item>
    </style>
</resources>
");
        }
    }
}
#endif
