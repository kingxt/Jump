using System;
using BlazeRush.Core;
using BlazeRush.Configs;
using UnityEngine;
using NUnit.Framework;

namespace BlazeRush.Tests
{
    public class ClimbTests : Phase1PhysicsVerificationTests
    {
        [TestCase("NitroJet")]
        [TestCase("WingRush")]
        public void RushAudioMatchesConfiguredDuration(string name)
        {
            var settings=ConfigLoader.LoadFromStreamingAssets().physicsConstants;
            var clip=Resources.Load<AudioClip>(name);
            Assert.IsNotNull(clip);
            float seconds=name=="NitroJet" ? settings.overdriveDurationSec : settings.jetWingSupernovaDurationSec;
            Assert.AreEqual(seconds,clip.length,.002f);
            Assert.IsTrue(clip.preloadAudioData);
            Assert.AreEqual(AudioClipLoadType.DecompressOnLoad,clip.loadType);
        }

        [Test]
        public void MusicLoopUsesCompleteBarsAndStaysCompressed()
        {
            var track=Resources.Load<AudioClip>("MagmaRise");
            Assert.IsNotNull(track);
            Assert.AreEqual(AudioClipLoadType.CompressedInMemory,track.loadType);
            Assert.AreEqual(2,track.channels);
            const float barSeconds=4*60f/128;
            float bars=track.length/barSeconds;
            Assert.GreaterOrEqual(bars,4);
            Assert.AreEqual(Mathf.Round(bars),bars,.001f);
        }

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

        private static BrittleRockPlate PlaceStone(BlazePhysicsEngine game,float y)
        {
            var stone=game.RockPlates[0];
            stone.Y=y;
            stone.GapCenterX=60;
            stone.GapHalfWidth=36;
            return stone;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void NonRushNeedsTwoSeparateHitsAndRewardsOnlyOnce(bool perfect)
        {
            var game=Start();
            var stone=PlaceStone(game,perfect ? 470 : 370);
            int cracks=0,breaks=0;
            game.OnActionEvent+=(evt,pos,value)=>{
                if(evt==RunnerActionEvent.BrittleRockBlocked) cracks++;
                if(evt==RunnerActionEvent.BrittleRockSmashed) breaks++;
            };
            for(int i=0;i<200 && cracks==0;i++) AutoPlay(game);
            Assert.AreEqual(1,cracks);
            Assert.AreEqual(perfect,game.ArmorPierceTimer>0);
            Assert.IsTrue(stone.IsCracked);
            Assert.IsFalse(stone.IsSmashed);
            Assert.Less(game.VelU.y,0);
            Assert.AreEqual(0,game.CrystalsCollected);
            Assert.AreEqual(0,breaks);
            for(int i=0;i<12;i++) game.StepFixed();
            Assert.IsFalse(stone.IsSmashed);
            for(int i=0;i<160 && breaks==0;i++) AutoPlay(game);
            Assert.AreEqual(1,breaks);
            Assert.IsTrue(stone.IsSmashed);
            Assert.IsTrue(stone.IsCracked, "The detached rock must retain its fractures.");
            Assert.Greater(game.VelU.y,0);
            Assert.AreEqual(5,game.CrystalsCollected);
            Assert.AreEqual(10,game.OverdriveGauge);
            for(int i=0;i<200;i++) game.StepFixed();
            Assert.AreEqual(1,cracks);
            Assert.AreEqual(1,breaks);
            game.ResetEndless();
            Assert.IsFalse(stone.IsCracked || stone.IsSmashed);
            Assert.Less(stone.ImpactTime,0);
        }

        [Test]
        public void GapAndDescentDoNotCrackStone()
        {
            var game=Start();
            var stone=PlaceStone(game,370);
            stone.GapCenterX=180;
            while(game.VelU.y>0) game.StepFixed();
            Assert.Greater(game.PosU.y,stone.Y-BrittleRockPlate.ContactOffset);
            stone.GapCenterX=60;
            for(int i=0;i<40;i++) game.StepFixed();
            Assert.Less(game.PosU.y,stone.Y-BrittleRockPlate.ContactOffset);
            Assert.Less(stone.ImpactTime,0);
        }

        [Test]
        public void WingRushBreaksFreshStoneOnFirstContact()
        {
            var game=Start();
            for(int i=0;i<1300 && !game.IsInvincibleRush;i++) AutoPlay(game);
            Assert.Greater(game.JetWingTimer,0);
            var stone=PlaceStone(game,game.PosU.y+140);
            for(int i=0;i<10;i++) game.StepFixed();
            Assert.IsTrue(stone.IsSmashed);
            Assert.IsFalse(stone.IsCracked);
            Assert.Greater(game.VelU.y,0);
        }

        [Test]
        public void NitroBreaksFreshStoneWithoutRefillingBoost()
        {
            var game=Start();
            for(int i=0;i<6000 && !game.CanBoost;i++) AutoPlay(game);
            Assert.IsTrue(game.TryTriggerOverdrive());
            var stone=new BrittleRockPlate { Y=game.PosU.y+120, GapCenterX=0, GapHalfWidth=5 };
            game.RockPlates.Add(stone);
            for(int i=0;i<10;i++) game.StepFixed();
            Assert.IsTrue(stone.IsSmashed);
            Assert.IsFalse(stone.IsCracked);
            Assert.AreEqual(0,game.OverdriveGauge);
        }

        [Test]
        public void MovingGapKeepsDamageUntilItsShelfIsRecycled()
        {
            var game=Start();
            var stone=game.RockPlates[0];
            float oldY=stone.Y;
            stone.Moving=true;
            stone.Hit(180,game.ElapsedSec,false);
            float oldX=stone.GapCenterX;
            game.StepFixed();
            Assert.AreNotEqual(oldX,stone.GapCenterX);
            Assert.IsTrue(stone.IsCracked);
            for(int i=0;i<2400 && stone.Y==oldY;i++) AutoPlay(game);
            Assert.Greater(stone.Y,oldY);
            Assert.IsFalse(stone.IsCracked || stone.IsSmashed);
            Assert.Less(stone.ImpactTime,0);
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
                    Assert.AreEqual(10*BlazePhysicsEngine.CoinsPerTrail,game.Crystals.Count);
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
        public void DoubleTapRequiresTwoShortReleasesAndNeverConsumesADrag()
        {
            var tap=new BoostTap();
            Vector2 p=new Vector2(150,300);
            tap.Begin(p,0);
            Assert.IsFalse(tap.Sample(p,.06f,true));
            tap.Begin(p,.15f);
            Assert.IsFalse(tap.Sample(p+Vector2.right*66,.19f,false));
            Assert.IsFalse(tap.Sample(p,.21f,true));
            tap.Begin(p,.28f);
            Assert.IsFalse(tap.Sample(p,.34f,true));
            tap.Begin(p,.45f);
            Assert.IsTrue(tap.Sample(p+Vector2.up*2,.53f,true));
            tap.Begin(p,.6f);
            Assert.IsFalse(tap.Sample(p,.65f,true));
            tap.Begin(p,1.1f);
            Assert.IsFalse(tap.Sample(p,1.2f,true));
        }

        [Test]
        public void AStrokeStartingOnTheMeterIsNotABoost()
        {
            var tap=new BoostTap();
            var p=new Vector2(150,62);
            tap.Begin(p,0,true);
            Assert.IsFalse(tap.Sample(p+Vector2.right*75,.12f,true,true));
            tap.Begin(p,.3f,true);
            Assert.IsTrue(tap.Sample(p,.37f,true,true));
        }

        [Test]
        public void NearMissDoesNotMoveCoinOrAwardFuel()
        {
            var game=Start();
            game.Crystals.Clear();
            Vector2 start=game.PosU+new Vector2(26,32);
            var coin=new FlameCrystalItem { PosU=start };
            game.Crystals.Add(coin);
            for(int i=0;i<24;i++) game.StepFixed();
            Assert.Greater(game.PosU.y,start.y);
            Assert.AreEqual(start,coin.PosU);
            Assert.IsFalse(coin.Collected);
            Assert.AreEqual(0,game.CrystalsCollected);
            Assert.AreEqual(0,game.OverdriveGauge);
        }

        [Test]
        public void ContactUsesSpinningRimAndSweepsFastCrossings()
        {
            var body=new CoinContact();
            body.Add(Vector2.zero,6);
            Vector2 edge=new Vector2(16,0);
            Assert.IsTrue(body.Touches(edge,edge,CoinContact.WidthScale(0,0)));
            Assert.IsFalse(body.Touches(edge,edge,CoinContact.WidthScale(200,0)));
            Vector2 glow=new Vector2(20,0);
            Assert.IsFalse(body.Touches(glow,glow,1));
            Assert.IsTrue(body.Touches(Vector2.up*20,Vector2.down*20,1));
        }

        [Test]
        public void RushPullsCoinBeforeAwardingIt()
        {
            var game=Start();
            game.Crystals.Clear();
            for(int i=0;i<50;i++) game.Crystals.Add(new FlameCrystalItem { PosU=game.PosU });
            game.StepFixed();
            Assert.IsTrue(game.TryTriggerOverdrive());
            Vector2 start=game.PosU+new Vector2(100,60);
            var coin=new FlameCrystalItem { PosU=start };
            game.Crystals.Add(coin);
            game.StepFixed();
            Assert.Less(coin.PosU.x,start.x);
            Assert.IsFalse(coin.Collected);
            Assert.AreEqual(50,game.CrystalsCollected);
            for(int i=0;i<12;i++) game.StepFixed();
            Assert.IsTrue(coin.Collected);
            Assert.AreEqual(51,game.CrystalsCollected);
            Assert.AreEqual(0,game.OverdriveGauge);
        }

        [Test]
        public void EachCoinChargesOnceAndExcessDoesNotStack()
        {
            var game=Start();
            int awarded=0;
            game.OnActionEvent+=(evt,pos,count)=>{
                if(evt==RunnerActionEvent.CoinsCollected) awarded+=count;
            };
            // Keep the test independent of the size of the recycled trail pool.
            game.Crystals.Clear();
            for(int i=1;i<=51;i++)
            {
                game.Crystals.Add(new FlameCrystalItem { PosU=game.PosU });
                game.StepFixed();
                Assert.AreEqual(Mathf.Min(100,i*2),game.OverdriveGauge);
                Assert.AreEqual(i>=50,game.CanBoost);
            }
            Assert.AreEqual(51,awarded);
            Assert.IsTrue(game.TryTriggerOverdrive());
            game.Crystals.Add(new FlameCrystalItem { PosU=game.PosU });
            game.StepFixed();
            Assert.AreEqual(52,awarded);
            Assert.AreEqual(0,game.OverdriveGauge);
            Assert.IsFalse(game.TryTriggerOverdrive());
        }

        [Test]
        public void FullMeterStaysLitThroughCordCompression()
        {
            var game=Start();
            for(int i=0;i<50;i++)
                game.Crystals.Add(new FlameCrystalItem { PosU=game.PosU });
            game.StepFixed();
            for(int i=0;i<240 && !game.OnCord;i++) AutoPlay(game);
            Assert.IsTrue(game.OnCord);
            Assert.IsTrue(game.BoostReady);
            Assert.IsFalse(game.TryTriggerOverdrive());
            for(int i=0;i<60 && game.OnCord;i++) game.StepFixed();
            Assert.IsTrue(game.CanBoost);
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
            int impacts=0;
            game.OnActionEvent+=(evt,pos,value)=>{
                if(evt==RunnerActionEvent.LavaImpact) impacts++;
            };
            for(int i=0;i<400;i++)
            {
                if(game.State==RunState.Playing) Assert.Greater(game.FloorClearance,0);
                game.StepFixed();
            }
            Assert.AreEqual(1,impacts);
            Assert.AreEqual(RunState.FellIntoLava,game.State);
            Assert.LessOrEqual(game.FloorClearance,0);
            Assert.IsFalse(game.TryTriggerOverdrive());
            Assert.IsFalse(game.SetOrUpdateCord(Vector2.zero, Vector2.right*100).IsActive);
            Assert.AreEqual(9,game.PeakMeters);
            Assert.AreEqual(842, ClimbRoute.Meters(8689,0));
            Assert.IsFalse(game.RestartCheckpoint());
            game.ResetEndless();
            Assert.AreEqual(0,game.PeakMeters);
            Assert.AreEqual(RunState.Playing,game.State);
            Assert.Greater(game.FloorClearance,0);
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
