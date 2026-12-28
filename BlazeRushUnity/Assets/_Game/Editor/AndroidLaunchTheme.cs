#if UNITY_ANDROID
using System.IO;
using System.Text;
using System.Xml;
using BlazeRush.Gameplay;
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
            string launcher = Path.Combine(unityLibrary, "..", "launcher", "src", "main");
            string values = Path.Combine(launcher, "res", "values");
            // Gradle drops localeConfig from library manifests. Put the Android 13+
            // language picker and its resource on the application module.
            string manifestPath = Path.Combine(launcher, "AndroidManifest.xml");
            var manifest = new XmlDocument();
            manifest.Load(manifestPath);
            var app = (XmlElement)manifest.SelectSingleNode("/manifest/application");
            app.SetAttribute("localeConfig", "http://schemas.android.com/apk/res/android", "@xml/blaze_locales");
            manifest.Save(manifestPath);
            string xml = Path.Combine(launcher, "res", "xml");
            Directory.CreateDirectory(xml);
            var languages = new StringBuilder(@"<locale-config xmlns:android=""http://schemas.android.com/apk/res/android"">");
            foreach (string locale in PanelText.SupportedLocales)
                languages.AppendLine().Append($"    <locale android:name=\"{locale}\" />");
            languages.AppendLine().AppendLine("</locale-config>");
            File.WriteAllText(Path.Combine(xml, "blaze_locales.xml"), languages.ToString());

            // Restrict the share URI to generated score cards on either cache volume.
            string libraryXml = Path.Combine(unityLibrary, "src", "main", "res", "xml");
            Directory.CreateDirectory(libraryXml);
            File.WriteAllText(Path.Combine(libraryXml, "blaze_score_paths.xml"), @"<paths>
    <cache-path name=""internal"" path=""score-cards/"" />
    <external-cache-path name=""external"" path=""score-cards/"" />
</paths>
");
            // Unity generates the default app_name from PlayerSettings.productName.
            // Android treats unqualified zh as Simplified Chinese during script matching.
            foreach (string qualifier in new[] { "-zh", "-b+zh+Hant" })
            {
                string title = PanelText.Load(qualifier == "-zh" ? "zh-Hans" : "zh-Hant").gameTitle;
                string folder = values + qualifier;
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, "blaze_name.xml"),
                    $"<resources><string name=\"app_name\">{title}</string></resources>\n");
            }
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
