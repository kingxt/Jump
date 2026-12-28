using BlazeRush.Core;
using BlazeRush.Configs;
using NUnit.Framework;
using System.Reflection;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class HammerTests
    {
        static void Set(BlazePhysicsEngine game,string name,object value) =>
            typeof(BlazePhysicsEngine).GetProperty(name).SetValue(game,value);

        static BlazePhysicsEngine Approach(int meters=2200)
        {
            var game=new BlazePhysicsEngine(ConfigLoader.Load().physicsConstants);
            game.ResetEndless();
            // Place the streamed pools in the same coordinate frame as a live
            // climb; an unre-based 5400 m teleport would rewind empty pools.
            int offset=meters>=4800 ? ClimbRoute.RebaseU/10 : 0;
            Set(game,"OffsetMeters",offset);
            Set(game,"PosU",new Vector2(180,ClimbRoute.StartY+(meters-offset)*10-230));
            game.StepFixed();
            Assert.IsTrue(game.ShowHammerApproach);
            return game;
        }

        static void Give(BlazePhysicsEngine game,RuneKind kind) =>
            typeof(BlazePhysicsEngine).GetMethod("ActivateRune",BindingFlags.Instance|BindingFlags.NonPublic)
                .Invoke(game,new object[]{kind,game.PosU});

        static void Touch(BlazePhysicsEngine game)
        {
            Set(game,"PosU",game.Hammer.Head);
            Set(game,"VelU",Vector2.zero);
            game.StepFixed();
        }

        [TestCase(2200)]
        [TestCase(3800)]
        [TestCase(5400)]
        public void ChainIsSafeAndBothWallHitsMatchCliffs(int meters)
        {
            var game=Approach(meters);
            var hammer=game.Hammer;
            var start=hammer.Head;
            int walls=0;
            game.OnActionEvent+=(evt,p,side)=>{
                if(evt!=RunnerActionEvent.HammerWallImpact) return;
                ClimbRoute.Bounds(p.y,out float l,out float r);
                Assert.AreEqual(side<0 ? l : r,p.x,.1f);
                Assert.AreEqual(RockHammer.Radius,Vector2.Distance(p,hammer.Head),.25f);
                Assert.AreEqual(walls==0 ? 1 : -1,side);
                walls++;
            };
            for(int i=0;i<RockHammer.PeriodTicks;i++)
            {
                Set(game,"PosU",Vector2.Lerp(hammer.Pivot,hammer.Head,.52f));
                Set(game,"VelU",Vector2.zero);
                Set(game,"ChaserYU",hammer.Pivot.y-850);
                game.StepFixed();
                Assert.AreEqual(0,hammer.ProtectionTicks);
                Assert.AreEqual(RockHammer.Length,Vector2.Distance(hammer.Head,hammer.Pivot),.01f);
            }
            Assert.AreEqual(2,walls);
            Assert.AreEqual(start,hammer.Head);
            Assert.AreEqual(2.8f,RockHammer.PeriodTicks*BlazePhysicsEngine.FIXED_DT,.0001f);
        }

        [Test]
        public void HitClearsComboKeepsShieldAndAllowsImmediateCordRescue()
        {
            var game=Approach();
            Give(game,RuneKind.Guard);
            Set(game,"RocketStack",2);
            Set(game,"TotalPerfectCombo",5);
            Set(game,"ArmorPierceTimer",.5f);
            Touch(game);
            Assert.AreEqual(RunState.Playing,game.State);
            Assert.AreEqual(0,game.RocketStack);
            Assert.AreEqual(0,game.TotalPerfectCombo);
            Assert.AreEqual(0,game.ArmorPierceTimer);
            Assert.Less(game.VelU.y,0);
            Assert.Greater(game.VelU.x*game.Hammer.Direction,0);
            Assert.IsTrue(game.Guarded);
            Assert.AreEqual(120,game.Hammer.ProtectionTicks);
            var mid=game.PosU+new Vector2(6,-10);
            Assert.IsTrue(game.SetOrUpdateCord(mid-Vector2.right*47,mid+Vector2.right*47).IsActive);
            for(int i=0;i<30 && game.VelU.y<=0;i++) game.StepFixed();
            Assert.Greater(game.VelU.y,0);
            Assert.IsTrue(game.Guarded);
        }

        [Test]
        public void ProtectionLastsOneSecondThenAllowsAnotherHit()
        {
            var game=Approach();
            Touch(game);
            for(int i=1;i<120;i++)
            {
                Touch(game);
                Assert.AreEqual(120-i,game.Hammer.ProtectionTicks);
            }
            Touch(game);
            Assert.AreEqual(120,game.Hammer.ProtectionTicks);
        }

        [TestCase("JetWingTimer")]
        [TestCase("OverdriveTimer")]
        [TestCase("Breaker")]
        public void RushAndBreakerSmashOnce(string source)
        {
            var game=Approach();
            if(source=="Breaker") Give(game,RuneKind.Breaker);
            else Set(game,source,1f);
            int count=0;
            game.OnActionEvent+=(evt,p,n)=>{if(evt==RunnerActionEvent.HammerSmashed) count++;};
            Touch(game);
            Touch(game);
            Assert.AreEqual(1,count);
            Assert.IsTrue(game.Hammer.Smashed);
            Assert.IsFalse(game.ShowHammerApproach);
            Assert.AreEqual(0,game.Hammer.ProtectionTicks);
            game.ResetEndless();
            Assert.IsFalse(game.Hammer.Active || game.Hammer.Smashed);
        }

        [Test]
        public void AutomaticClimbFindsClearHammerEncountersAcrossRebase()
        {
            var game=new BlazePhysicsEngine(ConfigLoader.Load().physicsConstants);
            game.ResetEndless();
            int next=2200;
            for(int i=0;i<15000 && game.PeakMeters<5500;i++)
            {
                if(game.VelU.y<-70 && !game.ActiveCord.IsActive && !game.IsInvincibleRush)
                {
                    var mid=game.PosU-Vector2.up*8;
                    game.SetOrUpdateCord(mid-Vector2.right*40,mid+Vector2.right*40);
                }
                game.StepFixed();
                if(!game.Hammer.Active || game.PeakMeters<next-20) continue;
                float y=game.Hammer.Pivot.y-RockHammer.Length;
                Assert.AreEqual(next,ClimbRoute.Meters(y,game.OffsetMeters));
                Assert.IsFalse(game.RockPlates.Exists(g=>!g.IsSmashed && g.Y>=y-500 && g.Y<y+500));
                Assert.IsFalse(game.Crystals.Exists(c=>Mathf.Abs(c.PosU.y-y)<70));
                next+=1600;
            }
            Assert.AreEqual(7000,next);
            Assert.Greater(game.OffsetMeters,0);
        }
    }
}
