using System;
using BlazeRush.Core;
using BlazeRush.Configs;
using UnityEngine;
using NUnit.Framework;

namespace BlazeRush.Tests
{
    public class ClimbTests : Phase1PhysicsVerificationTests
    {
        [Test]
        public void RunnerUsesPackagedShaderWithEmissionAndArmorColors()
        {
            var shader = Resources.Load<Shader>("KaneLit");
            Assert.IsNotNull(shader);
            Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(shader));
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                return;

            var vest = new Color(.82f,.30f,.10f);
            var glow = new Color(.2f,1.4f,1.8f);
            var mat = Gameplay.KaneRunnerView.CreateSafeLitMaterial(vest,.18f,.52f,glow);
            try
            {
                Assert.AreSame(shader, mat.shader);
                Assert.AreEqual(vest, mat.color);
                Assert.AreEqual(glow, mat.GetColor("_EmissionColor"));
                Assert.AreEqual(.18f, mat.GetFloat("_Metallic"));
                Assert.AreEqual(.52f, mat.GetFloat("_Smoothness"));
            }
            finally { UnityEngine.Object.DestroyImmediate(mat); }
        }

        private static BlazePhysicsEngine Start()
        {
            var game = new BlazePhysicsEngine(new PhysicsConstants());
            game.ResetEndless();
            return game;
        }

        private static void AutoPlay(BlazePhysicsEngine game)
        {
            if (game.VelU.y < -70 && !game.ActiveCord.IsActive && !game.IsInvincibleRush)
            {
                var center = game.PosU - new Vector2(0, 8);
                game.SetOrUpdateCord(center - Vector2.right * 40, center + Vector2.right * 40);
            }
            game.StepFixed();
        }

        [Test]
        public void InfiniteStreamRebasesWithoutScoringTwice()
        {
            var game = Start();
            for (int i = 0; i < 120 * 300 && game.PeakMeters < 18000; i++)
            {
                int last = game.PeakMeters;
                AutoPlay(game);
                Assert.AreEqual(RunState.Playing, game.State, "failed at " + last);
                Assert.That(game.PeakMeters - last, Is.InRange(0,2));
                if (i % 120 == 0)
                {
                    Assert.IsTrue(game.InFurnace, "lost furnace at " + game.PeakMeters);
                    Assert.AreEqual(30,game.Crystals.Count);
                    Assert.AreEqual(4,game.RockPlates.Count);
                    Assert.IsTrue(game.Crystals.Exists(c => c.PosU.y > game.PosU.y + 800));
                    Assert.IsTrue(game.RockPlates.Exists(g => g.Y > game.PosU.y + 800));
                }
            }
            Assert.GreaterOrEqual(game.PeakMeters, 18000);
            game.ResetEndless();
            Assert.AreEqual(0,game.PeakMeters);
            Assert.AreEqual(0,game.OffsetMeters);
            Assert.AreEqual(0,game.OverdriveGauge);
            Assert.AreEqual(0,game.RocketStack);
        }

        [Test]
        public void NoRefillDuringRushAndManualCatchRequired()
        {
            var game = Start();
            for (int i=0; i<120*40 && !(game.IsInvincibleRush && game.OverdriveGauge >= 100); i++)
                AutoPlay(game);
            Assert.IsTrue(game.IsInvincibleRush);
            Assert.IsFalse(game.TryTriggerOverdrive());
            while (game.IsInvincibleRush) game.StepFixed();
            Assert.IsFalse(game.TryTriggerOverdrive());
            for(int i=0;i<240 && !game.CanBoost;i++) AutoPlay(game);
            Assert.IsTrue(game.TryTriggerOverdrive());
            for(int i=0;i<290;i++) game.StepFixed();
            Assert.AreEqual(0, game.OverdriveGauge);
        }

        [Test]
        public void DeathKeepsApexAndRetryClearsIt()
        {
            var game = Start();
            for(int i=0;i<400;i++) game.StepFixed();
            Assert.AreEqual(RunState.DefeatedByChaser,game.State);
            Assert.AreEqual(9,game.PeakMeters);
            Assert.AreEqual(842, ClimbRoute.Meters(8689,0));
            Assert.IsFalse(game.RestartCheckpoint());
        }

        [Test]
        public void WeeklyBestRejectsOldAndDuplicateRuns()
        {
            var records = new HeightRecords();
            int sun = HeightChallenge.WeekOf(new DateTime(2027,1,3));
            int mon = HeightChallenge.WeekOf(new DateTime(2027,1,4));
            Assert.AreEqual(20261228,sun);
            records.Record(sun,sun,873);
            records.Record(sun,sun,842);
            records.Record(sun,sun,873);
            Assert.AreEqual(873,records.weekly);
            records.Record(sun,mon,900);
            Assert.AreEqual(0,records.weekly);
            Assert.AreEqual(900,records.best);
            var goal = new HeightChallenge(mon,850);
            Assert.IsTrue(HeightChallenge.TryRead("Climb!\n"+goal.Link,out var copy));
            Assert.AreEqual(9,copy.ToBeat(842));
            Assert.AreEqual(1,copy.ToBeat(850));
            Assert.AreEqual(0,copy.ToBeat(851));
            Assert.IsFalse(HeightChallenge.TryRead(goal.Link+"1/a",out _));
        }

        [Test]
        public void AllAdventureStagesHaveAReachableSummit()
        {
            var config = ConfigLoader.LoadFromStreamingAssets();
            Assert.AreEqual(24,config.levels.Count);
            foreach(var level in config.levels)
            {
                var game = new BlazePhysicsEngine(config.physicsConstants);
                game.ResetForLevel(level);
                for (int i=0; i<120*120 && game.State==RunState.Playing; i++) AutoPlay(game);
                Assert.AreEqual(RunState.StageCleared, game.State, "stage "+level.id+" at "+game.PeakMeters);
                Assert.AreEqual(0, game.OffsetMeters);
            }
        }

        [Test]
        public void CheckpointIsAdventureOnly()
        {
            var config=ConfigLoader.LoadFromStreamingAssets();
            var game=new BlazePhysicsEngine(config.physicsConstants);
            game.ResetForLevel(config.levels[8]);
            for(int i=0;i<120*80 && !game.CheckpointReached;i++) AutoPlay(game);
            for(int i=0;i<120*10;i++) game.StepFixed();
            Assert.IsTrue(game.RestartCheckpoint());
            Assert.AreEqual(game.Level.midCheckpointY,game.PosU.y);
            game.ResetEndless();
            Assert.IsFalse(game.CheckpointReached);
        }

        [TestCase(0,180,160)]
        [TestCase(300,165,190)]
        [TestCase(800,150,230)]
        [TestCase(1600,140,280)]
        [TestCase(2400,130,310)]
        [TestCase(8000,130,380)]
        [TestCase(16000,130,380)]
        public void BandLimits(int height, int length, int speed)
        {
            Assert.AreEqual(length, ClimbRoute.CordLimit(height));
            Assert.AreEqual(speed, ClimbRoute.ChaseSpeed(height));
        }
    }
}
