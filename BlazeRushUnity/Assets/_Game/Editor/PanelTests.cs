using System.Reflection;
using BlazeRush.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class PanelTests
    {
        [TestCase(SystemLanguage.ChineseSimplified,"zh-Hans")]
        [TestCase(SystemLanguage.ChineseTraditional,"zh-Hans")]
        [TestCase(SystemLanguage.English,"en")]
        [TestCase(SystemLanguage.French,"en")]
        public void LocaleFollowsAvailableTranslations(SystemLanguage language,string expected)
        {
            Assert.AreEqual(expected,PanelText.Locale(language));
        }

        [TestCase("en")]
        [TestCase("zh-Hans")]
        public void PanelCopyAndTypefacesAreComplete(string locale)
        {
            var raw=Resources.Load<TextAsset>("Locales/"+locale);
            Assert.IsNotNull(raw);
            var text=JsonUtility.FromJson<PanelText>(raw.text);
            var fields=typeof(PanelText).GetFields(BindingFlags.Public|BindingFlags.Instance);
            var english=PanelText.Load("en");
            foreach(var field in fields)
            {
                var value=(string)field.GetValue(text);
                Assert.IsNotEmpty(value,locale+" "+field.Name);
                foreach(string slot in new[]{"{0}","{1}","{2}"})
                    Assert.AreEqual(((string)field.GetValue(english)).Contains(slot),value.Contains(slot),field.Name);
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
        public void LocalizedTitlesMatchTheLauncherAndChallengeMessages()
        {
            var english=PanelText.Load("en");
            var chinese=PanelText.Load("zh-Hans");
            Assert.AreEqual("Cinderhop",english.gameTitle);
            Assert.AreEqual(english.gameTitle,UnityEditor.PlayerSettings.productName);
            Assert.AreEqual(english.gameTitle,chinese.strapline);
            Assert.AreEqual("赤焰冲顶",chinese.gameTitle);
            StringAssert.StartsWith(english.gameTitle,english.shareMessage);
            StringAssert.StartsWith(chinese.gameTitle,chinese.shareMessage);
        }

        [Test]
        public void MissingLocaleFallsBackToEnglish()
        {
            Assert.AreEqual("Start climb",PanelText.Load("missing").start);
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
                "Icon-characters","Icon-zoom","Portrait-Kane","Portrait-Mio","Portrait-Saku","Portrait-Dongdong","Icon-play","Icon-retry","Icon-coin","Icon-share","Icon-home"})
                Assert.IsNotNull(Resources.Load<Texture2D>("Panels/"+layer),layer);
        }
    }
}
