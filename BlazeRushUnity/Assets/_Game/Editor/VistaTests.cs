using BlazeRush.Gameplay;
using BlazeRush.Core;
using BlazeRush.Configs;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class VistaTests
    {
        [TestCase("NitroCrest",108,182)]
        [TestCase("NitroCells",40,120)]
        [TestCase("NitroGlow",80,80)]
        [TestCase("ClimbPlate",128,38)]
        public void HudArtworkKeepsItsAspectRatioAndAlpha(string key,int width,int height)
        {
            var image=Resources.Load<Texture2D>(key);
            Assert.IsNotNull(image);
            Assert.AreEqual(width*4,image.width);
            Assert.AreEqual(height*4,image.height);
            var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(image));
            Assert.AreEqual(TextureImporterNPOTScale.None,importer.npotScale);
            Assert.IsTrue(importer.alphaIsTransparency);
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void SlopedCordLeadsToOneKickAndARealSecondAscent(int direction)
        {
            var game = new BlazePhysicsEngine(new PhysicsConstants());
            game.ResetEndless();
            int hits=0;
            game.OnActionEvent+=(evt,pos,param)=>
            {
                if (evt!=RunnerActionEvent.WallKickLeft && evt!=RunnerActionEvent.WallKickRight) return;
                hits++;
                Assert.AreEqual(direction>0 ? RunnerActionEvent.WallKickRight : RunnerActionEvent.WallKickLeft,evt);
                game.GetCorridorBounds(pos.y,out var l,out var r);
                Assert.AreEqual(direction>0 ? r : l,pos.x+direction*BlazePhysicsEngine.RUNNER_RADIUS_U,.01);
            };
            while(game.VelU.y>=-45) game.StepFixed();
            var center=game.PosU-Vector2.up*27;
            var span=new Vector2(63,-direction*29);
            game.SetOrUpdateCord(center-span,center+span);
            for(int i=0;i<240 && hits==0;i++) game.StepFixed();
            Assert.AreEqual(1,hits);
            Assert.Greater(game.VelU.y,550);
            Assert.Less(game.VelU.x*direction,-100);
            Vector2 contact=game.PosU;
            for(int i=0;i<36;i++) game.StepFixed();
            Assert.Greater(game.PosU.y,contact.y+95);
            Assert.AreEqual(1,hits);
            Assert.AreEqual(1,game.RocketStack);
            for(int i=0;i<1200 && game.State==RunState.Playing;i++) game.StepFixed();
            Assert.AreEqual(RunState.FellIntoLava,game.State);
        }

        [Test]
        public void AdventureUsesFurnaceOnlyInChapterOne()
        {
            var config=ConfigLoader.LoadFromStreamingAssets();
            var game=new BlazePhysicsEngine(config.physicsConstants);
            foreach(var level in config.levels)
            {
                game.ResetForLevel(level);
                Assert.AreEqual(level.chapter==1,game.InFurnace);
                Assert.AreEqual(level.chapter==1?1:0,ClimbArena.FurnaceWeight(game));
            }
        }

        [TestCase(1,RunState.FellIntoLava)]
        [TestCase(9,RunState.DefeatedByChaser)]
        [TestCase(17,RunState.DefeatedByChaser)]
        public void MissedCatchUsesTheCurrentChapterHazard(int level,RunState outcome)
        {
            var config=ConfigLoader.LoadFromStreamingAssets();
            var game=new BlazePhysicsEngine(config.physicsConstants);
            game.ResetForLevel(config.levels[level-1]);
            for(int i=0;i<500 && game.State==RunState.Playing;i++) game.StepFixed();
            Assert.AreEqual(outcome,game.State);
            Assert.LessOrEqual(game.FloorClearance,0);
        }

        [Test]
        public void CliffProfilesAreIndependentAndSurviveRebasing()
        {
            float minL=360,maxL=0,minR=360,maxR=0;
            for (int y=260; y<3000; y+=ClimbRoute.CliffStep)
            {
                ClimbRoute.Bounds(y,out float l,out float r);
                minL=Mathf.Min(l,minL); maxL=Mathf.Max(l,maxL);
                minR=Mathf.Min(r,minR); maxR=Mathf.Max(r,maxR);
            }
            Assert.Greater(maxL-minL,24);
            Assert.Greater(maxR-minR,24);
            for(float y=24260; y<24260+ClimbRoute.RebaseU; y+=2.5f)
            {
                ClimbRoute.Bounds(y,out float l,out float r);
                ClimbRoute.Bounds(y+ClimbRoute.RebaseU,out float nextL,out float nextR);
                Assert.AreEqual(l,nextL,.01);
                Assert.AreEqual(r,nextR,.01);
                Assert.Greater(r-l,140);
            }
        }

        [Test]
        public void WallMarksStayOnOneRowPerScreenAcrossOriginShifts()
        {
            foreach(float spacing in new[]{732.8f,896f,989.28f})
            {
                float y=spacing*.5f;
                Assert.AreEqual(y,ClimbArena.WallMarkerY(y,0,spacing),.01f);
                Assert.AreEqual(y,ClimbArena.WallMarkerY(y+spacing*.49f,0,spacing),.01f);
                Assert.AreEqual(y+spacing,ClimbArena.WallMarkerY(y+spacing*.51f,0,spacing),.01f);
                for(float camera=48000;camera<50000;camera+=17)
                {
                    float marker=ClimbArena.WallMarkerY(camera,0,spacing);
                    Assert.LessOrEqual(Mathf.Abs(camera-marker),spacing*.5f+.01f);
                    float shifted=ClimbArena.WallMarkerY(camera-ClimbRoute.RebaseU,ClimbRoute.RebaseU/10,spacing);
                    Assert.AreEqual(marker,shifted+ClimbRoute.RebaseU,.01f);
                }
            }
        }

        [Test]
        public void FurnaceUsesOnlyTheProceduralWallMaterial()
        {
            Assert.IsNull(Resources.Load<Texture2D>("DragonFurnace"));
            var walls=Resources.Load<Shader>("Furnace");
            Assert.IsNotNull(walls);
            Assert.AreEqual(-1,walls.FindPropertyIndex("_Relief"));
            Assert.GreaterOrEqual(walls.FindPropertyIndex("_Noise"),0);
        }

        [Test]
        public void PortraitVistasAreReadyForMobile()
        {
            foreach (string name in new[]{"ThunderPass","StarSpire"})
            {
                var tex=Resources.Load<Texture2D>(name);
                Assert.IsNotNull(tex,name);
                Assert.AreEqual(TextureWrapMode.Clamp,tex.wrapMode);
                Assert.That((float)tex.height/tex.width,Is.InRange(2f,2.3f));
                Assert.IsFalse(tex.isReadable);
                Debug.Log($"{name} {tex.width}x{tex.height} {tex.format}");
            }
            foreach (string name in new[]{"ClimbVista","ClimbStone","Furnace","BlazeHeat","ClimbCoin"})
            {
                var shader=Resources.Load<Shader>(name);
                Assert.IsNotNull(shader,name);
                Assert.IsFalse(ShaderUtil.ShaderHasError(shader),name);
            }
        }
    }
}
