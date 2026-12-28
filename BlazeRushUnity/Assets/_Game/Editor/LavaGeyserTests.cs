using System.Reflection;
using BlazeRush.Configs;
using BlazeRush.Core;
using NUnit.Framework;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class LavaGeyserTests
    {
        const float Y=ClimbRoute.StartY+LavaGeyser.FirstU;

        static void Set(BlazePhysicsEngine g,string key,object value) =>
            typeof(BlazePhysicsEngine).GetProperty(key).SetValue(g,value);

        static void StepAt(BlazePhysicsEngine g,Vector2 p,Vector2 v=default)
        {
            Set(g,"PosU",p);
            Set(g,"VelU",v);
            g.StepFixed();
        }

        static BlazePhysicsEngine Approach(int meter=730)
        {
            var g=new BlazePhysicsEngine(ConfigLoader.Load().physicsConstants);
            g.ResetEndless();
            float y=ClimbRoute.StartY+10*meter;
            Set(g,"ChaserYU",y-1200);
            // Let the normal streaming pools populate the test window.
            for(int i=0;i<65;i++) StepAt(g,new Vector2(180,y-340));
            Assert.IsTrue(g.Geyser.Active);
            Assert.AreEqual(-1,g.Geyser.Ticks);
            return g;
        }

        static void WaitForJet(BlazePhysicsEngine g,int ticks=100)
        {
            var p=g.Geyser.Path.Mouth-Vector2.up*120;
            for(int i=0;i<ticks;i++) StepAt(g,p);
        }

        [Test]
        public void OneWarningAndOnePressureWavePerVent()
        {
            var g=Approach();
            int warnings=0,bursts=0;
            g.OnActionEvent+=(e,p,n)=>{
                if(e==RunnerActionEvent.GeyserWarmup) warnings++;
                if(e==RunnerActionEvent.GeyserErupt) bursts++;
            };
            Assert.IsTrue(g.ShowGeyserApproach);
            WaitForJet(g,72);
            Assert.AreEqual(1,warnings);
            Assert.IsFalse(g.Geyser.Erupting);
            StepAt(g,g.Geyser.Path.At(250));
            Assert.AreEqual(1,bursts);
            Assert.IsFalse(g.Geyser.Lifting,"pressure must reach the player first");
            Assert.IsFalse(g.ShowGeyserApproach);
            WaitForJet(g,215);
            Assert.IsTrue(g.Geyser.Erupting);
            StepAt(g,g.Geyser.Path.At(75),Vector2.down*300);
            Assert.IsFalse(g.Geyser.Erupting || g.Geyser.Lifting);
            Assert.Less(g.VelU.y,-300);
            WaitForJet(g,90);
            Assert.AreEqual(1,warnings);
            Assert.AreEqual(1,bursts);
            g.ResetEndless();
            Assert.IsFalse(g.Geyser.Active || g.Geyser.Lifting);
            Assert.AreEqual(-1,g.Geyser.Ticks);
        }

        [TestCase(730)]
        [TestCase(1350)]
        [TestCase(2110)]
        [TestCase(2910)]
        [TestCase(3710)]
        public void FallingRunnerIsCaughtAndCoastsWithComboIntact(int meter)
        {
            var g=Approach(meter);
            WaitForJet(g);
            Set(g,"RocketStack",2);
            Set(g,"TotalPerfectCombo",5);
            var jet=g.Geyser.Path;
            int catches=0;
            g.OnActionEvent+=(e,p,n)=>{if(e==RunnerActionEvent.GeyserLift) catches++;};
            StepAt(g,jet.At(12),Vector2.down*900);
            Assert.IsTrue(g.Geyser.Lifting);
            Assert.Greater(g.VelU.y,0);
            for(int i=0;i<170 && g.VelU.y>0;i++) g.StepFixed();
            Assert.AreEqual(1,catches);
            Assert.That(g.PeakMeters-meter,Is.InRange(54,64));
            Assert.IsFalse(g.Geyser.Lifting || g.IsInvincibleRush);
            Assert.AreEqual(2,g.RocketStack);
            Assert.AreEqual(5,g.TotalPerfectCombo);
            Assert.AreEqual(RunState.Playing,g.State);
            Assert.IsTrue(g.Geyser.Spent);
            StepAt(g,jet.At(200),Vector2.down*140);
            Assert.Less(g.VelU.y,-140);
            Assert.AreEqual(1,catches);
        }

        [Test]
        public void MissingTheJetLeavesControlAndGaugeUntouched()
        {
            var g=Approach();
            WaitForJet(g);
            Set(g,"OverdriveGauge",100f);
            var jet=g.Geyser.Path;
            StepAt(g,jet.At(120)+Vector2.right*80,Vector2.down*160);
            Assert.IsFalse(g.Geyser.Spent || g.Geyser.Lifting);
            Assert.Less(g.VelU.y,-160);
            StepAt(g,jet.At(120),Vector2.down*100);
            Assert.IsTrue(g.Geyser.Lifting);
            Assert.IsTrue(g.TryTriggerOverdrive());
            g.StepFixed();
            Assert.IsFalse(g.Geyser.Lifting);
            Assert.AreEqual(2000,g.VelU.y);
        }

        [Test]
        public void CrossingAngleAndGrazingAffectTimeInJet()
        {
            int Ride(float offset,float speed)
            {
                var g=Approach();
                WaitForJet(g);
                var p=g.Geyser.Path.At(75);
                StepAt(g,p+Vector2.right*offset,new Vector2(speed,-200));
                int ticks=0;
                while(g.Geyser.Lifting && ticks<100) { ticks++; g.StepFixed(); }
                return ticks;
            }
            int direct=Ride(0,120),across=Ride(0,480),graze=Ride(21,480);
            Assert.Greater(direct,55);
            Assert.That(across,Is.InRange(3,direct-1));
            Assert.That(graze,Is.InRange(1,across-1));
            Assert.AreEqual(0,Ride(60,0));
        }

        [TestCase("JetWingTimer",2200)]
        [TestCase("OverdriveTimer",2000)]
        public void FullRushKeepsPriority(string timer,float speed)
        {
            var g=Approach();
            WaitForJet(g);
            Set(g,timer,1f);
            StepAt(g,g.Geyser.Path.At(100));
            Assert.IsFalse(g.Geyser.Lifting);
            Assert.AreEqual(speed,g.VelU.y);
        }

        [Test]
        public void AngledCordStillWorksAndAdventureHasNoVents()
        {
            var g=Approach();
            WaitForJet(g);
            var p=g.Geyser.Path.At(150);
            Set(g,"PosU",p+Vector2.up*4);
            var arm=new Vector2(60,9);
            g.SetOrUpdateCord(p-arm,p+arm);
            StepAt(g,g.PosU,Vector2.down*670);
            Assert.IsTrue(g.OnCord);
            Assert.IsFalse(g.Geyser.Lifting);
            g.ResetForLevel(ConfigLoader.Load().levels[0]);
            StepAt(g,new Vector2(180,Y));
            Assert.IsFalse(g.Geyser.Active || g.Geyser.Lifting || g.ShowGeyserApproach);
        }

        [Test]
        public void MirroredJetsKeepFiveCoinsAndClearAirAcrossRebases()
        {
            var g=new BlazePhysicsEngine(ConfigLoader.Load().physicsConstants);
            g.ResetEndless();
            int next=730,inward=1;
            for(int i=0;i<20000 && next<=6110;i++)
            {
                if(g.VelU.y<-70 && !g.ActiveCord.IsActive && !g.IsInvincibleRush)
                {
                    var mid=g.PosU-Vector2.up*8;
                    g.SetOrUpdateCord(mid-Vector2.right*40,mid+Vector2.right*40);
                }
                g.StepFixed();
                if(g.PeakMeters<next-45) continue;
                Assert.IsTrue(g.Geyser.Active);
                Assert.AreEqual(next,g.Geyser.Meters);
                var jet=g.Geyser.Path;
                Assert.AreEqual(inward,jet.Inward);
                Assert.AreEqual(next,ClimbRoute.Meters(jet.Mouth.y,g.OffsetMeters));
                Assert.IsFalse(g.RockPlates.Exists(p=>!p.IsSmashed &&
                    p.Y>=jet.Mouth.y-150 && p.Y<=jet.Mouth.y+700));
                for(int h=0;h<=450;h+=5)
                {
                    var p=jet.At(h);
                    ClimbRoute.Bounds(p.y,out float l,out float r);
                    Assert.That(p.x,Is.InRange(l+jet.Radius(h),r-jet.Radius(h)));
                    Assert.IsFalse(g.IsFork(p.y) || WallRunZone.At(p.y).Contains(p.y));
                }
                int count=0;
                foreach(var coin in g.Crystals)
                {
                    float h=coin.PosU.y-jet.Mouth.y;
                    if(h<0 || h>380) continue;
                    Assert.AreEqual(jet.At(h).x,coin.PosU.x,.01f);
                    count++;
                }
                Assert.AreEqual(5,count);
                next=next==730 ? 1350 : next==1350 ? 2110 : next+800;
                inward=-inward;
            }
            Assert.AreEqual(6910,next);
            Assert.Greater(g.OffsetMeters,0);
        }
    }
}
