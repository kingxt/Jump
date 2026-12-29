using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class HudFontTests
    {
        [Test]
        public void BlazeDigitsHasTabularNumeralsAndHudUnits()
        {
            var font = Resources.Load<Font>("BlazeDigits");
            Assert.IsNotNull(font);
            var importer = (TrueTypeFontImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(font));
            Assert.IsTrue(importer.includeFontData);
            Assert.IsTrue(font.dynamic);
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;

            const string glyphs = "0123456789 ms%./#";
            foreach (int size in new[] { 14, 38, 52, 150 })
            {
                font.RequestCharactersInTexture(glyphs, size, FontStyle.Normal);
                int digitWidth = 0;
                foreach (char ch in glyphs)
                {
                    Assert.IsTrue(font.GetCharacterInfo(ch, out var glyph, size, FontStyle.Normal),
                        $"Missing {ch} at {size}px");
                    Assert.Greater(glyph.advance, 0);
                    if (ch != ' ') Assert.Greater(glyph.glyphWidth, 0, $"Blank {ch} at {size}px");
                    if (ch == '0') digitWidth = glyph.advance;
                    if (char.IsDigit(ch)) Assert.AreEqual(digitWidth, glyph.advance, $"Uneven {ch} at {size}px");
                }
            }
        }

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

            const string labels = "赤焰冲顶隐私政策开始攀登练习画线在脚下横划拉出弹索踩中金色区域弹得更高" +
                "跳过练习，正式开局本周排行个人最佳高度好友挑战氮气炎晶继续暂停结算坠入熔岩逼近！氮气满！双击屏幕冲刺再接一次翼装岩石裂开了，再顶一次！碎岩" +
                "朔月鸦咚踏云龙猫黄金符文双倍金币引力自动吸附守护盾雷霆破岩烈焰追上火灵，强力弹射！Cinderhop0123456789m%/#·…";
            const string vortex="靠近漩涡，金弧亮时轻点甩出现在点！完美甩出！";
            foreach (int size in new[] { 36, 56, 140 })
            {
                font.RequestCharactersInTexture(labels+vortex, size, FontStyle.Normal);
                foreach (char ch in labels+vortex)
                {
                    Assert.IsTrue(font.GetCharacterInfo(ch, out var glyph, size, FontStyle.Normal),
                        $"{resource} missing {ch} at {size}px");
                    Assert.Greater(glyph.glyphWidth, 0, $"{resource} blank {ch}");
                }
            }
        }
    }
}
