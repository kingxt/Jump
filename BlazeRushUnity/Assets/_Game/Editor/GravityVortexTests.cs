using BlazeRush.Configs;
using BlazeRush.Core;
using NUnit.Framework;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class GravityVortexTests
    {
        static void Set(BlazePhysicsEngine g,string name,object value) =>
            typeof(BlazePhysicsEngine).GetProperty(name).SetValue(g,value);

        static void Place(BlazePhysicsEngine g,Vector2 p,float speed=0)
        {
            Set(g,"PosU",p);
            Set(g,"VelU",Vector2.up*speed);
        }

        static BlazePhysicsEngine Approach(int meters=GravityVortex.SecondMeters)
        {
            var g=new BlazePhysicsEngine(ConfigLoader.Load().physicsConstants);
            g.ResetEndless();
            // One coin cluster per step lets the stream and floating origin
            // advance normally. Cross the rim from outside on the next tick.
            for(int h=20;h<meters-12;h+=40)
            {
                Place(g,new Vector2(180,ClimbRoute.StartY+10*(h-g.OffsetMeters)));
                g.StepFixed();
            }
            var v=g.Vortex;
            Assert.IsTrue(v.Ready);
            Assert.AreEqual(meters,v.Meters);
            Assert.AreEqual(meters,ClimbRoute.Meters(v.Center.y,g.OffsetMeters));
            Place(g,v.Center-Vector2.up*(v.Radius+9),1350);
            return g;
        }

        [TestCase(95,310)]
        [TestCase(96,800)]
        [TestCase(125,800)]
        [TestCase(126,345)]
        [TestCase(144,300)]
        public void GoldWindowIsExactlyThirtyTicksAndTimeoutReleasesOnce(int tick,int rise)
        {
            var g=Approach();
            var v=g.Vortex;
            Set(g,"RocketStack",2);
            Set(g,"TotalPerfectCombo",5);
            int flashes=0,releases=0,goldTicks=0;
            g.OnActionEvent+=(e,p,n)=>{
                if(e==RunnerActionEvent.VortexGold) flashes++;
                if(e==RunnerActionEvent.VortexReleased) releases++;
            };
            g.StepFixed();
            for(int i=1;i<=tick;i++)
            {
                Assert.IsTrue(v.Orbiting);
                g.StepFixed();
                if(v.InGold) goldTicks++;
            }
            Assert.AreEqual(Mathf.Clamp(tick-95,0,30),goldTicks);
            Assert.AreEqual(tick<96?0:1,flashes);
            Assert.AreEqual(tick<144,g.TryReleaseVortex());
            Assert.IsFalse(g.TryReleaseVortex());
            Assert.IsTrue(v.Released);
            Assert.AreEqual(1,releases);
            Assert.AreEqual(rise==800,v.Perfect);
            Assert.AreEqual(rise,g.VelU.y*g.VelU.y/(2*g.Consts.gravityU),.01f);
            Assert.AreEqual(2,g.RocketStack);
            Assert.AreEqual(5,g.TotalPerfectCombo);
        }

        [TestCase(900,1)]
        [TestCase(1396,-1)]
        [TestCase(2571,-1)]
        [TestCase(3371,1)]
        [TestCase(4171,-1)]
        [TestCase(4971,1)]
        public void EarlyTapFollowsInwardTangentAcrossMirrorsAndRebase(int meters,int side)
        {
            var g=Approach(meters);
            Assert.AreEqual(side,g.Vortex.Side);
            if(meters>=4800) Assert.AreEqual(1600,g.OffsetMeters);
            g.StepFixed();
            for(int i=0;i<90;i++) g.StepFixed();
            Assert.Less(g.VelU.x*side,0);
            Assert.IsTrue(g.TryReleaseVortex());
            Assert.Less(g.VelU.x*side,0);
            Assert.Greater(g.VelU.y,0);
        }

        [Test]
        public void OrbitClearsOldCordAndAllowsNewDrawOnlyAfterExit()
        {
            var g=Approach();
            Set(g,"OverdriveGauge",100f);
            bool Draw() => g.SetOrUpdateCord(g.PosU+new Vector2(-40,-30),g.PosU+new Vector2(40,-30)).IsActive;
            Assert.IsTrue(Draw());
            g.StepFixed();
            Assert.IsTrue(g.Vortex.Orbiting);
            Assert.IsFalse(g.ActiveCord.IsActive || Draw() || g.TryTriggerOverdrive());
            Assert.IsTrue(g.TryReleaseVortex());
            Assert.IsTrue(Draw());
            g.ClearCord();
            for(int i=0;i<110;i++) g.StepFixed();
            Place(g,g.Vortex.Center);
            g.StepFixed();
            Assert.IsFalse(g.Vortex.Active,"A spent ring must not catch a second descent.");
        }

        [Test]
        public void NearLavaEntrySurvivesTheLowestArcAndAutomaticExit()
        {
            var g=Approach();
            Set(g,"ChaserYU",g.PosU.y-BlazePhysicsEngine.LavaFootOffset-1);
            g.StepFixed();
            Assert.IsTrue(g.Vortex.Orbiting);
            for(int i=0;i<144;i++)
            {
                g.StepFixed();
                Assert.Greater(g.FloorClearance,0);
            }
            Assert.IsTrue(g.Vortex.Released);
            Assert.AreEqual(RunState.Playing,g.State);
        }

        [Test]
        public void CenterLaneAndNitroBothBypassCapture()
        {
            var g=Approach();
            var center=g.Vortex.Center;
            Place(g,new Vector2(180,center.y),500);
            g.StepFixed();
            Assert.IsTrue(g.Vortex.Ready);
            Place(g,center-Vector2.up*70);
            Set(g,"OverdriveGauge",100f);
            Assert.IsTrue(g.TryTriggerOverdrive());
            for(int i=0;i<10;i++) g.StepFixed();
            Assert.IsTrue(g.Vortex.Ready);
            Assert.AreEqual(g.Consts.overdriveSpeedU,g.VelU.y);
        }

        [Test]
        public void RushEndingInsideRingCanCoastOut()
        {
            var g=Approach();
            Place(g,g.Vortex.Center-Vector2.up*18);
            Set(g,"JetWingTimer",BlazePhysicsEngine.FIXED_DT);
            for(int i=0;i<24;i++)
            {
                g.StepFixed();
                Assert.IsTrue(g.Vortex.Ready);
            }
            Assert.Greater(g.PosU.y,g.Vortex.Center.y+g.Vortex.Radius);
        }

        [Test]
        public void SkimmingTheGlowDoesNotCapture()
        {
            var g=Approach();
            var v=g.Vortex;
            Place(g,v.Center+Vector2.right*(v.Radius+1));
            g.StepFixed();
            Assert.IsTrue(v.Ready);
        }

        [Test]
        public void FirstRingIsAnEchoRewardAndGoldExitClearsTwoHundredMeters()
        {
            var g=new BlazePhysicsEngine(ConfigLoader.Load().physicsConstants);
            g.ResetEndless();
            int strokes=0;
            for(int i=0;i<720 && !g.Vortex.Orbiting;i++)
            {
                if(g.VelU.y<0 && !g.OnCord && !g.ActiveCord.IsActive && strokes<2)
                {
                    var mid=g.PosU-Vector2.up*100;
                    var half=strokes++==0 ? new Vector2(60,0) : new Vector2(59.4f,-8.35f);
                    g.SetOrUpdateCord(mid-half,mid+half);
                }
                g.StepFixed();
                if(g.Echo.SecondTime<0) Assert.IsFalse(g.Vortex.Active);
            }
            Assert.AreEqual(2,strokes);
            Assert.Greater(g.Echo.SecondTime,0);
            Assert.AreEqual(138,g.Vortex.Meters);
            Assert.IsTrue(g.Vortex.Orbiting);
            for(int i=0;i<111;i++) g.StepFixed();
            Assert.IsTrue(g.TryReleaseVortex());
            Assert.IsTrue(g.Vortex.Perfect);
            for(int i=0;i<150 && g.VelU.y>0;i++) g.StepFixed();
            Assert.That(g.PeakMeters,Is.InRange(211,224));
        }

        [Test]
        public void PracticeAndAdventureStayDisabledUntilNextEndlessRun()
        {
            var g=Approach();
            var center=g.Vortex.Center;
            g.Vortex.DisableForRun();
            g.StepFixed();
            Assert.IsFalse(g.Vortex.Active);
            g.ResetForLevel(ConfigLoader.Load().levels[0]);
            Place(g,center);
            g.StepFixed();
            Assert.IsFalse(g.Vortex.Active);
            g.ResetEndless();
            Place(g,center);
            g.StepFixed();
            Assert.IsTrue(g.Vortex.Orbiting);
        }
    }
}
