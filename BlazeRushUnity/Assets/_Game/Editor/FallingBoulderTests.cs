using System.Reflection;
using BlazeRush.Configs;
using BlazeRush.Core;
using NUnit.Framework;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class FallingBoulderTests
    {
        const float SeatY=ClimbRoute.StartY+FallingBoulder.FirstU;
        static void Set(BlazePhysicsEngine g,string name,object value) =>
            typeof(BlazePhysicsEngine).GetProperty(name).SetValue(g,value);

        static void Place(BlazePhysicsEngine g,Vector2 p,Vector2 v=default)
        {
            Set(g,"PosU",p);
            Set(g,"VelU",v);
            g.StepFixed();
        }

        static void Give(BlazePhysicsEngine g,RuneKind kind) =>
            typeof(BlazePhysicsEngine).GetMethod("ActivateRune",BindingFlags.Instance|BindingFlags.NonPublic)
                .Invoke(g,new object[]{kind,g.PosU});

        static BlazePhysicsEngine Approach()
        {
            var g=new BlazePhysicsEngine(ConfigLoader.Load().physicsConstants);
            g.ResetEndless();
            Set(g,"ChaserYU",SeatY-1760);
            for(int i=0;i<48;i++) Place(g,new Vector2(160,SeatY-720));
            Assert.IsFalse(g.Boulder.Active);
            Place(g,new Vector2(180,SeatY-675));
            Assert.IsTrue(g.ShowBoulderApproach);
            return g;
        }

        static void Wait(BlazePhysicsEngine g,int ticks)
        {
            for(int i=0;i<ticks;i++) Place(g,new Vector2(220,SeatY-400));
        }

        [Test]
        public void WarningWaitsForNextDrawOpportunityAndPeelIsHarmless()
        {
            var g=Approach();
            var b=g.Boulder;
            int releases=0;
            g.OnActionEvent+=(e,p,n)=>{if(e==RunnerActionEvent.BoulderRelease) releases++;};
            for(int i=0;i<165;i++)
                Place(g,new Vector2(215,SeatY-390),Vector2.up*260);
            Assert.AreEqual(BoulderPhase.Warning,b.Phase);
            Wait(g,1);
            Assert.AreEqual(BoulderPhase.Detaching,b.Phase);
            for(int i=0;i<41;i++) Place(g,b.Center);
            Assert.AreEqual(BoulderPhase.Detaching,b.Phase);
            Place(g,b.Center);
            Assert.AreEqual(BoulderPhase.Falling,b.Phase);
            for(int i=0;i<20;i++) Place(g,b.Center);
            Assert.AreEqual(BoulderPhase.Falling,b.Phase,"A jump already past the rock must be safe.");
            Assert.AreEqual(1,releases);
        }

        [Test]
        public void FallingSpeedIsCappedAndTrajectoryIgnoresPlayerLane()
        {
            var a=Approach();
            var b=Approach();
            Wait(a,143);
            Wait(b,143);
            Assert.AreEqual(BoulderPhase.Warning,a.Boulder.Phase);
            Wait(a,43);
            Wait(b,43);
            var rock=a.Boulder;
            Assert.AreEqual(BoulderPhase.Falling,rock.Phase);
            Assert.AreEqual(120,rock.Speed);
            Assert.IsFalse(a.ShowBoulderApproach);
            for(int i=1;i<=134;i++)
            {
                Place(a,new Vector2(168,SeatY-655));
                Place(b,new Vector2(225,SeatY-655));
                Assert.AreEqual(rock.Center,b.Boulder.Center);
                Assert.AreEqual(Mathf.Min(600f,120f+i*450f/120),rock.Speed,.01f);
                ClimbRoute.Bounds(rock.Center.y,out float l,out float r);
                Assert.LessOrEqual(rock.Center.x+rock.Radius,(l+r)*.5f+.01f);
            }
            Assert.AreEqual(600,rock.Speed);
        }

        [Test]
        public void PerfectCatchIsNotArmourAndAHitAllowsImmediateRecovery()
        {
            var g=Approach();
            Wait(g,187);
            Give(g,RuneKind.Guard);
            Set(g,"RocketStack",2);
            Set(g,"TotalPerfectCombo",4);
            Set(g,"ArmorPierceTimer",.75f);
            int hits=0;
            g.OnActionEvent+=(e,p,n)=>{if(e==RunnerActionEvent.BoulderHit) hits++;};
            Place(g,g.Boulder.Center,Vector2.up*970);
            Assert.AreEqual(BoulderPhase.Shattered,g.Boulder.Phase);
            Assert.AreEqual(1,hits);
            Assert.AreEqual(120,g.Boulder.ProtectionTicks);
            Assert.AreEqual(0,g.TotalPerfectCombo);
            Assert.AreEqual(0,g.RocketStack);
            Assert.IsTrue(g.Guarded);
            Assert.Greater(g.VelU.x,0);
            Assert.Less(g.VelU.y,0);
            var mid=g.PosU+new Vector2(8,-12);
            Assert.IsTrue(g.SetOrUpdateCord(mid-Vector2.right*48,mid+Vector2.right*48).IsActive);
            for(int i=0;i<30;i++) g.StepFixed();
            Assert.Greater(g.VelU.y,0);
            Assert.AreEqual(90,g.Boulder.ProtectionTicks);
            Wait(g,89);
            Assert.AreEqual(1,g.Boulder.ProtectionTicks);
            Wait(g,1);
            Assert.AreEqual(0,g.Boulder.ProtectionTicks);
            Assert.AreEqual(1,hits);
            Assert.IsFalse(g.Boulder.Active);
            Assert.AreEqual(RunState.Playing,g.State);
        }

        [TestCase("JetWingTimer")]
        [TestCase("OverdriveTimer")]
        [TestCase("Breaker")]
        public void ProtectedContactShattersOnceWithoutConsumingCombo(string kind)
        {
            var g=Approach();
            Wait(g,192);
            Set(g,"RocketStack",2);
            if(kind=="Breaker") Give(g,RuneKind.Breaker);
            else Set(g,kind,1f);
            int smashes=0;
            g.OnActionEvent+=(e,p,n)=>{if(e==RunnerActionEvent.BoulderSmashed) smashes++;};
            Place(g,g.Boulder.Center,Vector2.up*600);
            Assert.Greater(g.VelU.y,0);
            Place(g,g.Boulder.Center);
            Assert.AreEqual(1,smashes);
            Assert.AreEqual(2,g.RocketStack);
            Assert.AreEqual(0,g.Boulder.ProtectionTicks);
            Assert.AreEqual(BoulderPhase.Shattered,g.Boulder.Phase);
        }

        [Test]
        public void DodgeEndsAtTheActualLavaSurfaceWithoutResettingCombo()
        {
            var g=Approach();
            Wait(g,186);
            int splashes=0;
            Set(g,"TotalPerfectCombo",3);
            g.OnActionEvent+=(evt,p,n)=>{
                if(evt!=RunnerActionEvent.BoulderSplash) return;
                Assert.AreEqual(g.ChaserYU,p.y);
                Assert.Greater(g.Boulder.DetachedAge,0,"Splash must not reset the cliff's fade.");
                splashes++;
            };
            for(int i=0;i<360;i++) Place(g,new Vector2(288,SeatY-70));
            Assert.AreEqual(1,splashes);
            Assert.AreEqual(3,g.TotalPerfectCombo);
            Assert.IsFalse(g.Boulder.Active);
            g.ResetForLevel(ConfigLoader.Load().levels[0]);
            Place(g,new Vector2(175,SeatY-390));
            Assert.IsFalse(g.Boulder.Active);
            Assert.AreEqual(0,g.Boulder.Meters);
        }

        [Test]
        public void EndlessCourseAlternatesWithHammerAndReusesTenSafeCoins()
        {
            var g=new BlazePhysicsEngine(ConfigLoader.Load().physicsConstants);
            g.ResetEndless();
            int next=1250,side=-1;
            bool checkedTrail=false;
            for(int i=0;i<24000 && next<=7800;i++)
            {
                if(g.VelU.y<-70 && !g.ActiveCord.IsActive && !g.IsInvincibleRush)
                {
                    var mid=g.PosU-Vector2.up*8;
                    g.SetOrUpdateCord(mid-Vector2.right*40,mid+Vector2.right*40);
                }
                g.StepFixed();
                // Inspect the original layout before a rush or magnet can
                // pull the first two coins away from their spawn positions.
                if(!checkedTrail && g.PeakMeters>=next-84)
                {
                    float seat=ClimbRoute.StartY+(next-g.OffsetMeters)*10;
                    int coins=0;
                    foreach(var c in g.Crystals)
                    {
                        float delta=seat-c.PosU.y;
                        if(delta>610 || delta< -60) continue;
                        ClimbRoute.Bounds(c.PosU.y,out float l,out float r);
                        Assert.Greater(side*((l+r)*.5f-c.PosU.x),(r-l)*.22f);
                        coins++;
                    }
                    Assert.AreEqual(10,coins,$"At {next} m");
                    checkedTrail=true;
                }
                if(g.PeakMeters<next-66) continue;
                var b=g.Boulder;
                Assert.AreEqual(next,b.Meters);
                Assert.AreEqual(side,b.Side);
                Assert.IsTrue(b.Active);
                Assert.IsFalse(g.Hammer.Active);
                Assert.AreEqual(next,ClimbRoute.Meters(b.Seat.y,g.OffsetMeters));
                Assert.IsFalse(g.RockPlates.Exists(p=>!p.IsSmashed && Mathf.Abs(p.Y-b.Seat.y)<700));
                checkedTrail=false;
                next=next==1250 ? 3000 : next+1600;
                side=-side;
            }
            Assert.AreEqual(9400,next);
            Assert.Greater(g.OffsetMeters,0);
        }
    }
}
