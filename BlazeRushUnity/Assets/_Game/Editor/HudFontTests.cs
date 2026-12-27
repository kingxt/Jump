using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class HudFontTests
    {
        [TestCase("BlazeHUD")]
        [TestCase("BlazeHUDBold")]
        public void HudFontEmbedsChineseLatinAndScoreGlyphs(string resource)
        {
            var font = Resources.Load<Font>(resource);
            Assert.IsNotNull(font);
            var importer = (TrueTypeFontImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(font));
            Assert.IsTrue(importer.includeFontData);
            Assert.IsTrue(font.dynamic);
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;

            const string labels = "赤焰冲顶开始攀登练习画线在脚下横划拉出弹索踩中金色区域弹得更高" +
                "跳过练习，正式开局本周排行个人最佳高度好友挑战氮气炎晶继续暂停结算" +
                "BLAZERUSH0123456789m%/#·…";
            foreach (int size in new[] { 36, 56, 140 })
            {
                font.RequestCharactersInTexture(labels, size, FontStyle.Normal);
                foreach (char ch in labels)
                {
                    Assert.IsTrue(font.GetCharacterInfo(ch, out var glyph, size, FontStyle.Normal),
                        $"{resource} missing {ch} at {size}px");
                    Assert.Greater(glyph.glyphWidth, 0, $"{resource} blank {ch}");
                }
            }
        }
    }
}
