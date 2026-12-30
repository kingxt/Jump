using System.Reflection;
using BlazeRush.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class PanelTests
    {
        [TestCase(SystemLanguage.ChineseSimplified,"zh-Hans")]
        [TestCase(SystemLanguage.ChineseTraditional,"zh-Hant")]
        [TestCase(SystemLanguage.English,"en")]
        [TestCase(SystemLanguage.French,"fr")]
        [TestCase(SystemLanguage.Japanese,"ja")]
        [TestCase(SystemLanguage.Korean,"ko")]
        [TestCase(SystemLanguage.Spanish,"es")]
        [TestCase(SystemLanguage.Portuguese,"pt")]
        [TestCase(SystemLanguage.German,"de")]
        [TestCase(SystemLanguage.Italian,"it")]
        [TestCase(SystemLanguage.Russian,"ru")]
        [TestCase(SystemLanguage.Turkish,"tr")]
        [TestCase(SystemLanguage.Indonesian,"id")]
        [TestCase(SystemLanguage.Vietnamese,"vi")]
        [TestCase(SystemLanguage.Polish,"pl")]
        [TestCase(SystemLanguage.Dutch,"nl")]
        [TestCase(SystemLanguage.Chinese,"zh-Hans")]
        [TestCase(SystemLanguage.Unknown,"en")]
        public void LocaleFollowsAvailableTranslations(SystemLanguage language,string expected)
        {
            Assert.AreEqual(expected,PanelText.Locale(language));
        }

        [TestCase("zh-TW", "zh-Hant")]
        [TestCase("zh_HK", "zh-Hant")]
        [TestCase("zh-Hans-HK", "zh-Hans")]
        [TestCase("zh-Hant-US", "zh-Hant")]
        [TestCase("zh-CN", "zh-Hans")]
        [TestCase("es-MX", "es")]
        [TestCase("pt-BR", "pt")]
        [TestCase("in-ID", "id")]
        [TestCase("ja-JP", "ja")]
        [TestCase("unknown", "en")]
        [TestCase(null, "en")]
        public void NativeLanguageTagsRespectScriptAndRegion(string tag,string expected)
        {
            Assert.AreEqual(expected,PanelText.LocaleForTag(tag));
        }

        [TestCaseSource(typeof(PanelText), nameof(PanelText.SupportedLocales))]
        public void PanelCopyAndTypefacesAreComplete(string locale)
        {
            var raw=Resources.Load<TextAsset>("Locales/"+locale);
            Assert.IsNotNull(raw);
            var text=JsonUtility.FromJson<PanelText>(raw.text);
            var fields=typeof(PanelText).GetFields(BindingFlags.Public|BindingFlags.Instance);
            var english=PanelText.Load("en");
            StringAssert.StartsWith(text.gameTitle,text.shareMessage);
            foreach(var field in fields)
            {
                var value=(string)field.GetValue(text);
                Assert.IsNotEmpty(value,locale+" "+field.Name);
                foreach(string slot in new[]{"{0}","{1}","{2}"})
                    Assert.AreEqual(((string)field.GetValue(english)).Split(new[]{slot},System.StringSplitOptions.None).Length,
                        value.Split(new[]{slot},System.StringSplitOptions.None).Length,field.Name);
                Assert.DoesNotThrow(()=>string.Format(value,1234,5,6));
            }
            foreach(string name in new[]{text.regularFont,text.boldFont})
            {
                var font=Resources.Load<Font>(name);
                Assert.IsNotNull(font,name);
                foreach(var field in fields)
                {
                    if(field.Name.EndsWith("Font")) continue;
                    foreach(char ch in string.Format((string)field.GetValue(text),1234,5,6))
                        Assert.IsTrue(font.HasCharacter(ch),$"{locale} {field.Name}: {name} missing {ch}");
                }
            }
        }

        [Test]
        public void LocalizedTitlesMatchTheLauncherAndScoreMessages()
        {
            var english=PanelText.Load("en");
            var chinese=PanelText.Load("zh-Hans");
            Assert.AreEqual("Cinderhop",english.gameTitle);
            Assert.AreEqual(english.gameTitle,UnityEditor.PlayerSettings.productName);
            Assert.AreEqual(english.gameTitle,chinese.strapline);
            Assert.AreEqual("赤焰冲顶",chinese.gameTitle);
            Assert.AreEqual("赤焰衝頂",PanelText.Load("zh-Hant").gameTitle);
            StringAssert.StartsWith(english.gameTitle,english.shareMessage);
            StringAssert.StartsWith(chinese.gameTitle,chinese.shareMessage);
        }

        [TestCase("zh-Hans", "privacy-zh-Hans.html")]
        [TestCase("zh-Hant", "privacy-zh-Hant.html")]
        [TestCase("en", "privacy.html")]
        [TestCase("ko", "privacy.html")]
        [TestCase("../", "privacy.html")]
        public void PrivacyPolicyUsesPublishedPages(string locale, string page)
        {
            Assert.AreEqual("https://redonote.com/cinderhop/" + page, PanelText.PrivacyUrl(locale));
        }

        [Test]
        public void MissingLocaleFallsBackToEnglish()
        {
            Assert.AreEqual("Start climb",PanelText.Load("missing").start);
        }

        [Test]
        public void ScoreCardUsesTheLauncherIconAndOriginalArtwork()
        {
            var brand=Resources.Load<Material>("ShareBrand");
            Assert.IsNotNull(brand);
            Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(brand.shader));
            Assert.AreEqual("Assets/_Game/AppIcons/Mio.png",
                UnityEditor.AssetDatabase.GetAssetPath(brand.GetTexture("_Icon")));
            Assert.AreEqual("Assets/_Game/Launch/Mio.png",
                UnityEditor.AssetDatabase.GetAssetPath(brand.GetTexture("_Art")));
        }

        [TestCaseSource(typeof(PanelText), nameof(PanelText.SupportedLocales))]
        public void ShareCardRendersLocalizedScoreWithoutInvite(string locale)
        {
            var copy=PanelText.Load(locale);
            const int score=100000000;
            string message=string.Format(copy.shareMessage,score);
            StringAssert.Contains(score.ToString(),message);
            StringAssert.DoesNotContain("://",message);
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var previous=RenderTexture.active;
            var decoded=new Texture2D(2,2);
            try
            {
                foreach(bool weekly in new[]{false,true})
                {
                    var jpg=ScoreCard.Render(copy,weekly?score:1285,weekly);
                    Assert.AreSame(previous,RenderTexture.active);
                    Assert.IsTrue(decoded.LoadImage(jpg));
                    Assert.AreEqual(1080,decoded.width);
                    Assert.AreEqual(1440,decoded.height);
                    // Sample the interior of the brand icon and the illustration.
                    Assert.Greater(decoded.GetPixelBilinear(.18f,.89f).maxColorComponent,.1f);
                    Assert.Greater(decoded.GetPixelBilinear(.56f,.72f).maxColorComponent,.1f);
                }
            }
            finally { Object.DestroyImmediate(decoded); }
        }

        [Test]
        public void ButtonClickIsAShortPreloadedSound()
        {
            var clip=Resources.Load<AudioClip>("ButtonClick");
            Assert.IsNotNull(clip);
            Assert.IsTrue(clip.preloadAudioData);
            Assert.AreEqual(AudioClipLoadType.DecompressOnLoad,clip.loadType);
            Assert.AreEqual(1,clip.channels);
            Assert.That(clip.length,Is.InRange(.02f,.15f));
            var samples=new float[clip.samples];
            Assert.IsTrue(clip.GetData(samples,0));
            float peak=0;
            foreach(float sample in samples) peak=Mathf.Max(peak,Mathf.Abs(sample));
            Assert.That(peak,Is.InRange(.1f,.95f));
        }

        [TestCase("Hud-Height",146,54)]
        [TestCase("Hud-Coins",112,44)]
        [TestCase("Hud-Combo",91,28)]
        [TestCase("Hud-Charge",28,19)]
        [TestCase("Hud-Pause",50,50)]
        [TestCase("Button-Page",48,38)]
        public void RunHudLayersRetainThreeSamplesPerUnit(string layer,int width,int height)
        {
            var texture=Resources.Load<Texture2D>("Panels/"+layer);
            Assert.IsNotNull(texture,layer);
            Assert.AreEqual(width*3,texture.width);
            Assert.AreEqual(height*3,texture.height);
        }

        [Test]
        public void PanelLayersAreStandaloneTextures()
        {
            foreach(string layer in new[]{"Frame-Home","Frame-Pause","Frame-Result","Button-Primary",
                "Button-Secondary","Button-Tile","Heading","Divider","LogoWings","Spark","ToggleOn",
                "ToggleOff","Fade","Veil","Icon-swords","Icon-cup","Icon-peak","Icon-pen","Icon-music",
                "Icon-characters","Icon-zoom","Portrait-Kane","Portrait-Mio","Portrait-Saku","Portrait-Dongdong","Portrait-Akari","Icon-play","Icon-retry","Icon-coin","Icon-share","Icon-home"})
                Assert.IsNotNull(Resources.Load<Texture2D>("Panels/"+layer),layer);
        }
    }
}
