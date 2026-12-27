using BlazeRush.Core;
using BlazeRush.Configs;
using NUnit.Framework;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class CordSpringTests
    {
        static BlazePhysicsEngine Catch(float length, float offset=0, float slope=0, float speed=430)
        {
            var g = new BlazePhysicsEngine(new PhysicsConstants());
            g.ResetEndless();
            for(int i=0;i<250 && g.VelU.y>-speed;i++) g.StepFixed();
            var center=g.PosU+new Vector2(offset,-15);
            var half=new Vector2(1,slope).normalized*(length*.5f);
            g.SetOrUpdateCord(center+half,center-half);
            for(int i=0;i<48 && !g.OnCord;i++) g.StepFixed();
            Assert.IsTrue(g.OnCord);
            return g;
        }

        static int Release(BlazePhysicsEngine g)
        {
            int steps=0;
            while(g.OnCord && steps<32) { g.StepFixed(); steps++; }
            Assert.IsFalse(g.OnCord);
            Assert.IsFalse(g.ActiveCord.IsActive);
            Assert.Greater(g.VelU.y,0);
            return steps;
        }

        [TestCase(44,5)]
        [TestCase(100,8)]
        [TestCase(180,10)]
        public void OnlyTheGoldSpanBuildsWingCombo(float length,float half)
        {
            var config=ConfigLoader.LoadFromStreamingAssets().physicsConstants;
            Assert.AreEqual(half,Mathf.Clamp(length*config.sweetSpotRatio,
                config.sweetSpotMinHalfWidthU,config.sweetSpotMaxHalfWidthU),.001f);
            var center=Catch(length,half-.2f);
            Assert.AreEqual(half,center.ActiveCord.SweetHalfWidthU,.001f);
            Release(center);
            Assert.AreEqual(1,center.RocketStack);
            var outside=Catch(length,-half-.2f);
            Release(outside);
            Assert.AreEqual(0,outside.RocketStack);
        }

        [Test]
        public void ThirdLandingOutsideGoldBreaksTheWingStreak()
        {
            var game=new BlazePhysicsEngine(ConfigLoader.LoadFromStreamingAssets().physicsConstants);
            game.ResetEndless();
            for(int hit=0;hit<3;hit++)
            {
                for(int i=0;i<300 && game.VelU.y>-100;i++) game.StepFixed();
                // A 15u error on a 120u cord used to be inside the perfect zone.
                var center=game.PosU+new Vector2(hit==2?15:0,-15);
                var span=Vector2.right*60;
                game.SetOrUpdateCord(center-span,center+span);
                for(int i=0;i<48 && !game.OnCord;i++) game.StepFixed();
                Assert.IsTrue(game.OnCord);
                Release(game);
                Assert.AreEqual(hit==2?0:hit+1,game.RocketStack);
            }
            Assert.AreEqual(2,game.MaxComboInRun);
            Assert.AreEqual(0,game.JetWingTimer);
        }

        [Test]
        public void CompressionLocksAnchorsThenLaunchesOnce()
        {
            var g=Catch(140);
            int bounces=0;
            g.OnActionEvent+=(action,_,__)=>{ if(action==RunnerActionEvent.BouncePerfect) bounces++; };
            var band=g.ActiveCord;
            float peakLoad=0;
            bool lifting=false;
            for(int i=0;g.OnCord && i<30;i++)
            {
                g.SetOrUpdateCord(Vector2.zero,Vector2.right*100);
                Assert.AreEqual(band.PointA,g.ActiveCord.PointA);
                Assert.AreEqual(band.PointB,g.ActiveCord.PointB);
                Assert.IsFalse(g.TryTriggerOverdrive());
                Assert.AreEqual(0,bounces);
                Assert.AreEqual(g.CordContact.y-g.CordDepth*g.CordLoad,g.PosU.y,.001f);
                peakLoad=Mathf.Max(peakLoad,g.CordLoad);
                lifting|=g.VelU.y>0;
                g.StepFixed();
            }
            Assert.IsTrue(lifting);
            Assert.Greater(peakLoad,.98f);
            for (int i=0;i<25;i++) g.StepFixed();
            Assert.AreEqual(1,bounces);
            Assert.AreEqual(1,g.RocketStack);
        }

        [Test]
        public void FastOrCentralHitsStretchFurtherAndShortBandsRecoverSooner()
        {
            var slow=Catch(160,speed:140);
            var fast=Catch(160,speed:710);
            var edge=Catch(160,59,speed:710);
            var tight=Catch(55,speed:710);
            Assert.Greater(fast.CordDepth,slow.CordDepth);
            Assert.Greater(fast.CordDepth,edge.CordDepth);
            Assert.Greater(fast.CordDepth,tight.CordDepth);
            Assert.Less(Release(tight),Release(fast));
            Release(edge);
            Assert.Greater(fast.VelU.y,edge.VelU.y);
            Assert.Greater(tight.VelU.y,fast.VelU.y);
        }

        [Test]
        public void TiltTransfersMomentumAndResetClearsContact()
        {
            var right=Catch(135,0,-.4f);
            var left=Catch(135,0,.4f);
            Release(right); Release(left);
            Assert.Greater(right.VelU.x,0);
            Assert.AreEqual(-left.VelU.x,right.VelU.x,.01f);
            var reset=Catch(120);
            reset.ResetEndless();
            Assert.IsFalse(reset.OnCord || reset.ActiveCord.IsActive);
            Assert.AreEqual(0,reset.CordLoad);
            Assert.IsFalse(SweptSegmentCCD.TrySweepCord(Vector2.zero,Vector2.up*2,Vector2.up*20,
                reset.SetOrUpdateCord(new Vector2(-50,1),new Vector2(50,1)),out _));
        }
    }
}
