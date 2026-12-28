#if UNITY_EDITOR && UNITY_IOS
using System.IO;
using BlazeRush.Gameplay;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace BlazeRush.EditorTools
{
    /// <summary>
    /// Automatically links CoreHaptics, enables 120Hz ProMotion, and properly attaches
    /// UIWindowScene via UnitySceneDelegate for Xcode 27 / iOS 27 SDK (preventing black screen!).
    /// </summary>
    public static class IOS27ScenePostProcessor
    {
        // Unity 6000.0.0f1 uses ln -sF with the directory itself as destination.
        // macOS can replace that directory with a symlink to Libraries.
        static string FixGameAssemblyLinks(string project)
        {
            const string original = @"mkdir -p ""$CONFIGURATION_TEMP_DIR/artifacts/arm64/buildstate/""
ln -sF ""$PROJECT_DIR/Il2CppOutputProject"" ""$CONFIGURATION_TEMP_DIR/artifacts/arm64/buildstate""
ln -sF ""$PROJECT_DIR/Libraries"" ""$CONFIGURATION_TEMP_DIR/artifacts/arm64/buildstate""";
            const string replacement = @"buildstate=""${CONFIGURATION_TEMP_DIR:?}/artifacts/arm64/buildstate""
if [ -L ""$buildstate"" ]; then
    /bin/unlink ""$buildstate"" || exit 1
fi
mkdir -p ""$buildstate"" || exit 1
for name in Il2CppOutputProject Libraries; do
    /bin/ln -sfn ""$PROJECT_DIR/$name"" ""$buildstate/$name"" || exit 1
done";

            // Shell scripts are stored as quoted, escaped strings in project.pbxproj.
            string Encode(string script) => script.Replace("\r\n", "\n")
                .Replace("\"", "\\\"").Replace("\n", "\\n");
            return project.Replace(Encode(original), Encode(replacement));
        }

        static void AddDisplayNames(PBXProject pbx, string main, string root)
        {
            // Unity's test target already has its own InfoPlist.strings variant group.
            // Copy the app's localization folders directly into the main bundle.
            foreach (string locale in PanelText.SupportedLocales)
            {
                string folder = locale + ".lproj";
                string title = PanelText.Load(locale).gameTitle;
                Directory.CreateDirectory(Path.Combine(root, folder));
                File.WriteAllText(Path.Combine(root, folder, "InfoPlist.strings"),
                    $"\"CFBundleDisplayName\" = \"{title}\";\n\"CFBundleName\" = \"{title}\";\n");
                pbx.AddKnownRegion(locale);
                if (string.IsNullOrEmpty(pbx.FindFileGuidByProjectPath(folder)))
                    pbx.AddFileToBuild(main, pbx.AddFolderReference(folder, folder, PBXSourceTree.Source));
            }
        }

        [PostProcessBuild(999)]
        public static void OnPostProcessBuild(BuildTarget target, string pathToBuiltProject)
        {
            if (target != BuildTarget.iOS) return;

            // Unity's default portrait storyboards already use full-screen aspect fill.
            // Keep their constraints and replace the placeholder images on every export.
            string launchArt = Path.Combine(UnityEngine.Application.dataPath, "_Game/Launch/Mio.png");
            File.Copy(launchArt, Path.Combine(pathToBuiltProject, "LaunchScreen-iPhonePortrait.png"), true);
            File.Copy(launchArt, Path.Combine(pathToBuiltProject, "LaunchScreen-iPad.png"), true);

            // 1. Link CoreHaptics.framework into UnityFramework target
            string pbxPath = PBXProject.GetPBXProjectPath(pathToBuiltProject);
            var pbx = new PBXProject();
            pbx.ReadFromFile(pbxPath);
            string ufwGuid = pbx.GetUnityFrameworkTargetGuid();
            pbx.AddFrameworkToProject(ufwGuid, "CoreHaptics.framework", true);
            pbx.AddFrameworkToProject(ufwGuid, "GameKit.framework", false);
            pbx.AddFrameworkToProject(ufwGuid, "LinkPresentation.framework", false);
            // GameKit runs in UnityFramework, but the app owns the signed entitlement.
            string main = pbx.GetUnityMainTargetGuid();
            AddDisplayNames(pbx, main, pathToBuiltProject);
            const string gameCategory = "public.app-category.arcade-games";
            // Recheck export compliance if a future SDK adds its own encryption.
            const bool usesNonExemptEncryption = false;
            pbx.SetBuildProperty(main, "INFOPLIST_KEY_LSApplicationCategoryType", gameCategory);
            pbx.SetBuildProperty(main, "INFOPLIST_KEY_ITSAppUsesNonExemptEncryption",
                usesNonExemptEncryption ? "YES" : "NO");
            string entitlements = pbx.GetBuildPropertyForAnyConfig(main,"CODE_SIGN_ENTITLEMENTS");
            if(string.IsNullOrEmpty(entitlements)) entitlements = "BlazeRush.entitlements";
            string file = Path.Combine(pathToBuiltProject,entitlements);
            var caps = new PlistDocument();
            if(File.Exists(file)) caps.ReadFromFile(file);
            caps.root.SetBoolean("com.apple.developer.game-center", true);
            caps.WriteToFile(file);
            pbx.AddCapability(main, PBXCapabilityType.GameCenter, entitlements);
            pbx.SetBuildProperty(main,"CODE_SIGN_ENTITLEMENTS",entitlements);
            File.WriteAllText(pbxPath, FixGameAssemblyLinks(pbx.WriteToString()));

            // 2. Update Info.plist
            string plistPath = Path.Combine(pathToBuiltProject, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            // Unity supplies a physical Info.plist, so set the bundle values directly too.
            plist.root.SetString("LSApplicationCategoryType", gameCategory);
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", usesNonExemptEncryption);
            plist.root.SetBoolean("CADisableMinimumFrameDuration", true);
            plist.root.SetBoolean("CADisableMinimumFrameDurationOnPhone", true);

            plist.root.SetString("NSGKFriendListUsageDescription","Show friends’ scores on the weekly leaderboard.");
            PlistElementDict manifest = plist.root.CreateDict("UIApplicationSceneManifest");
            manifest.SetBoolean("UIApplicationSupportsMultipleScenes", false);
            PlistElementDict configs = manifest.CreateDict("UISceneConfigurations");
            PlistElementArray appRole = configs.CreateArray("UIWindowSceneSessionRoleApplication");
            PlistElementDict defCfg = appRole.AddDict();
            defCfg.SetString("UISceneConfigurationName", "Default Configuration");
            defCfg.SetString("UISceneDelegateClassName", "UnitySceneDelegate");
            plist.WriteToFile(plistPath);

            // 3. Patch Classes/UnityAppController.mm so UIWindow ALWAYS binds to UIWindowScene (even when Unattached during willConnectToSession!)
            string appCtrlPath = Path.Combine(pathToBuiltProject, "Classes/UnityAppController.mm");
            if (File.Exists(appCtrlPath))
            {
                string src = File.ReadAllText(appCtrlPath);
                if (!src.Contains("UnitySceneDelegate"))
                {
                    // Allow pickStartupWindowScene to pick Unattached UIWindowScene during scene:willConnectToSession:
                    src = src.Replace(
                        "return foregroundScene ? foregroundScene : backgroundScene;",
                        "if (foregroundScene) return foregroundScene;\n    if (backgroundScene) return backgroundScene;\n    for (UIScene* s in scenes) { if ([s isKindOfClass:[UIWindowScene class]]) return (UIWindowScene*)s; }\n    return nil;"
                    );

                    // Defer initUnityWithApplication from didFinishLaunching until scene:willConnectToSession: attaches UIWindowScene!
                    src = src.Replace(
                        "[self initUnityWithApplication: application];\n    return YES;",
                        "// Deferred to UnitySceneDelegate scene:willConnectToSession: under UIScene lifecycle\n    return YES;\n}\n\n" +
                        "- (UISceneConfiguration*)application:(UIApplication*)application configurationForConnectingSceneSession:(UISceneSession*)connectingSceneSession options:(UISceneConnectionOptions*)options\n{\n" +
                        "    UISceneConfiguration* config = [[UISceneConfiguration alloc] initWithName:@\"Default Configuration\" sessionRole:connectingSceneSession.role];\n" +
                        "    config.delegateClass = NSClassFromString(@\"UnitySceneDelegate\");\n" +
                        "    return config;"
                    );

                    src += "\n@interface UnitySceneDelegate : UIResponder <UIWindowSceneDelegate>\n@property (nonatomic, strong) UIWindow *window;\n@end\n" +
                           "@implementation UnitySceneDelegate\n" +
                           "- (void)scene:(UIScene *)scene willConnectToSession:(UISceneSession *)session options:(UISceneConnectionOptions *)connectionOptions {\n" +
                           "    UnityAppController *ctrl = GetAppController();\n" +
                           "    [ctrl initUnityWithApplication:[UIApplication sharedApplication]];\n" +
                           "    if ([scene isKindOfClass:[UIWindowScene class]] && ctrl.window != nil) {\n" +
                           "        ctrl.window.windowScene = (UIWindowScene *)scene;\n" +
                           "        [ctrl.window makeKeyAndVisible];\n" +
                           "    }\n" +
                           "    self.window = ctrl.window;\n" +
                           "}\n" +
                           "- (void)sceneDidBecomeActive:(UIScene *)scene { [GetAppController() applicationDidBecomeActive:[UIApplication sharedApplication]]; }\n" +
                           "- (void)sceneWillResignActive:(UIScene *)scene { [GetAppController() applicationWillResignActive:[UIApplication sharedApplication]]; }\n" +
                           "- (void)sceneWillEnterForeground:(UIScene *)scene { [GetAppController() applicationWillEnterForeground:[UIApplication sharedApplication]]; }\n" +
                           "- (void)sceneDidEnterBackground:(UIScene *)scene { [GetAppController() applicationDidEnterBackground:[UIApplication sharedApplication]]; }\n" +
                           "@end\n";
                    File.WriteAllText(appCtrlPath, src);
                }
            }
        }
    }
}
#endif
