using System.Reflection;
using BlazeRush.Configs;
using BlazeRush.Core;
using NUnit.Framework;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class BurstCrystalTests
    {
        static void Set(BlazePhysicsEngine game,string name,object value) =>
            typeof(BlazePhysicsEngine).GetProperty(name).SetValue(game,value);

        static void Give(BlazePhysicsEngine game,RuneKind kind) =>
            typeof(BlazePhysicsEngine).GetMethod("ActivateRune",BindingFlags.Instance|BindingFlags.NonPublic)
                .Invoke(game,new object[]{kind,game.PosU});

        static void At(BlazePhysicsEngine game,Vector2 p)
        {
            Set(game,"PosU",p);
            Set(game,"VelU",Vector2.zero);
            game.StepFixed();
        }

        static BlazePhysicsEngine Approach()
        {
            var game=new BlazePhysicsEngine(ConfigLoader.LoadFromStreamingAssets().physicsConstants);
            game.ResetEndless();
            At(game,new Vector2(180,ClimbRoute.StartY+BurstCrystal.FirstU-440));
            Assert.IsTrue(game.ShowCrystalApproach);
            Assert.AreEqual(-1,game.Crystal.Ticks);
            return game;
        }

        [Test]
        public void FuseHasThreePulsesAndOneHitThenAllowsImmediateRecovery()
        {
            var g=Approach();
            Give(g,RuneKind.Guard);
            int pulses=0,bursts=0,hits=0;
            g.OnActionEvent+=(evt,p,n)=>{
                if(evt==RunnerActionEvent.CrystalPulse) pulses++;
                if(evt==RunnerActionEvent.CrystalBurst) bursts++;
                if(evt==RunnerActionEvent.CrystalHit) hits++;
            };
            Set(g,"RocketStack",2);
            Set(g,"TotalPerfectCombo",5);
            for(int i=0;i<72;i++)
            {
                At(g,g.Crystal.Center);
                Assert.IsTrue(g.Crystal.Warning);
                Assert.AreEqual(0,hits);
            }
            At(g,g.Crystal.Center);
            Assert.AreEqual(3,pulses);
            Assert.AreEqual(1,hits);
            Assert.AreEqual(0,g.RocketStack);
            Assert.AreEqual(0,g.TotalPerfectCombo);
            Assert.Less(g.VelU.y,0);
            Assert.Less(g.VelU.x*g.Crystal.Side,0);
            Assert.IsTrue(g.Guarded);
            var mid=g.PosU+new Vector2(6,-10);
            Assert.IsTrue(g.SetOrUpdateCord(mid-Vector2.right*46,mid+Vector2.right*46).IsActive);
            for(int i=0;i<30 && g.VelU.y<=0;i++) g.StepFixed();
            Assert.Greater(g.VelU.y,0);
            for(int i=0;i<105;i++) At(g,g.Crystal.Center);
            Assert.AreEqual(1,hits);
            Assert.AreEqual(1,bursts);
            Assert.AreEqual(RunState.Playing,g.State);
            g.ResetEndless();
            Assert.IsFalse(g.Crystal.Active || g.Crystal.Hit);
        }

        [TestCase(89,true)]
        [TestCase(90,false)]
        public void SafeLaneAndLastBlastTick(int entry,bool hit)
        {
            var g=Approach();
            Vector2 p=g.Crystal.Center;
            g.CoinBody.Add(Vector2.zero,8);
            for(int i=0;i<entry;i++) At(g,p+Vector2.right*(BurstCrystal.Radius+10));
            Assert.IsFalse(g.Crystal.Hit);
            At(g,p+Vector2.right*(BurstCrystal.Radius+6));
            Assert.AreEqual(hit,g.Crystal.Hit);
        }

        [TestCase("JetWingTimer")]
        [TestCase("OverdriveTimer")]
        [TestCase("Breaker")]
        public void BreakingTheCoreCancelsTheBlast(string source)
        {
            var g=Approach();
            int shatters=0;
            g.OnActionEvent+=(evt,p,n)=>{
                if(evt==RunnerActionEvent.CrystalShattered) shatters++;
                Assert.AreNotEqual(RunnerActionEvent.CrystalBurst,evt);
            };
            if(source=="Breaker") Give(g,RuneKind.Breaker);
            else Set(g,source,.25f);
            At(g,g.Crystal.Center-Vector2.up*45);
            Assert.IsFalse(g.Crystal.Shattered);
            for(int i=0;i<100;i++) At(g,g.Crystal.Center);
            Assert.AreEqual(1,shatters);
            Assert.IsTrue(g.Crystal.Shattered);
            Assert.IsFalse(g.Crystal.Hit);
        }

        [Test]
        public void AlternatingCoinLanesSurviveWorldRebase()
        {
            var g=new BlazePhysicsEngine(ConfigLoader.LoadFromStreamingAssets().physicsConstants);
            g.ResetEndless();
            int next=1500,side=-1;
            for(int tick=0;tick<18000 && next<=5500;tick++)
            {
                if(g.VelU.y<-70 && !g.ActiveCord.IsActive && !g.IsInvincibleRush)
                {
                    var mid=g.PosU-Vector2.up*8;
                    g.SetOrUpdateCord(mid-Vector2.right*40,mid+Vector2.right*40);
                }
                g.StepFixed();
                if(g.PeakMeters<next-52) continue;
                Assert.IsTrue(g.Crystal.Active);
                Assert.AreEqual(next,g.Crystal.Meters);
                Assert.AreEqual(side,g.Crystal.Side);
                Vector2 p=g.Crystal.Center;
                Assert.IsFalse(ClimbRoute.Fork(p.y) || WallRunZone.At(p.y).Contains(p.y));
                Assert.IsFalse(g.RockPlates.Exists(gate=>!gate.IsSmashed && Mathf.Abs(gate.Y-p.y)<410));
                int coins=0;
                foreach(var c in g.Crystals)
                {
                    if(Mathf.Abs(c.PosU.y-p.y)>80) continue;
                    Assert.Greater((p.x-c.PosU.x)*side,BurstCrystal.Radius+20);
                    coins++;
                }
                Assert.AreEqual(5,coins);
                side=-side;
                next+=800;
            }
            Assert.AreEqual(6300,next);
            Assert.Greater(g.OffsetMeters,0);
        }
    }
}
