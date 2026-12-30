using BlazeRush.Configs;
using BlazeRush.Core;
using NUnit.Framework;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class EchoCordTests
    {
        static void Set(BlazePhysicsEngine g,string name,object value) =>
            typeof(BlazePhysicsEngine).GetProperty(name).SetValue(g,value);

        static BlazePhysicsEngine Drop(float x=96,float y=1180)
        {
            var g=new BlazePhysicsEngine(ConfigLoader.Load().physicsConstants);
            g.ResetEndless();
            Set(g,"PosU",new Vector2(x,y));
            Set(g,"VelU",Vector2.zero);
            Set(g,"ChaserYU",y-453);
            return g;
        }

        static void Launch(BlazePhysicsEngine g)
        {
            g.SetOrUpdateCord(new Vector2(64,965),new Vector2(160,935));
            for(int i=0;i<100 && !g.Echo.Returning;i++) g.StepFixed();
            Assert.IsTrue(g.Echo.Returning);
        }

        // Reproduce the approved stroke in both directions. Only the initial
        // drop and the first drag are scripted. Both springs use real CCD.
        [TestCase(1,false)]
        [TestCase(-1,false)]
        [TestCase(1,true)]
        public void OneStrokeCompressesTwiceAndReturnsAcrossShaft(int side,bool withVortex)
        {
            Vector2 P(float x,float y) => new Vector2(180+side*(x-180),y);
            var g=Drop(P(96,0).x);
            // The higher return can now reach the first vortex before its apex.
            if(!withVortex) g.Vortex.DisableForRun();
            int loaded=0,launched=0,walls=0;
            g.OnActionEvent+=(evt,p,n)=>{
                if(evt==RunnerActionEvent.WallKickLeft || evt==RunnerActionEvent.WallKickRight) walls++;
                if(evt==RunnerActionEvent.CordLoaded)
                {
                    Assert.AreEqual(loaded==1,g.Echo.Returning);
                    Assert.Less(g.VelU.y,0);
                    loaded++;
                }
                if(evt==RunnerActionEvent.BounceGood || evt==RunnerActionEvent.BouncePerfect)
                {
                    Assert.AreEqual(launched==1,g.Echo.Returning);
                    launched++;
                }
            };
            float firstLoad=0,secondLoad=0,firstRise=0,secondRise=0;
            for(int i=0;i<420;i++)
            {
                if(i>=13 && i<=47)
                {
                    float u=Mathf.SmoothStep(0,1,Mathf.InverseLerp(13,47,i));
                    g.SetOrUpdateCord(P(64,965),Vector2.Lerp(P(64,965),P(160,935),u));
                }
                if(i==47)
                {
                    Assert.IsTrue(g.Echo.Armed);
                    var m=g.Echo.Mirror;
                    Assert.AreEqual(P(200,1165),side>0?m.PointA:m.PointB);
                    Assert.AreEqual(P(296,1195),side>0?m.PointB:m.PointA);
                }
                int previous=launched;
                g.StepFixed();
                if(g.Echo.Returning) secondLoad=Mathf.Max(secondLoad,g.CordLoad);
                else firstLoad=Mathf.Max(firstLoad,g.CordLoad);
                if(previous!=launched) Assert.Greater(g.VelU.x*side*(launched==1?1:-1),100);
                if(launched==1) firstRise=Mathf.Max(firstRise,g.PosU.y-g.Echo.FirstPoint.y);
                if(launched==2)
                {
                    secondRise=Mathf.Max(secondRise,g.PosU.y-g.Echo.SecondPoint.y);
                    if(g.VelU.y<=0) break;
                }
            }
            Assert.AreEqual(2,loaded);
            Assert.AreEqual(2,launched);
            Assert.AreEqual(0,walls);
            Assert.Greater(firstLoad,.9f);
            Assert.Greater(secondLoad,.9f);
            Assert.AreEqual(1.22f,g.Echo.SecondTime-g.Echo.FirstTime,.03f);
            // Both cords have the same length and the manual catch is off-centre.
            Assert.AreEqual(0,g.TotalPerfectCombo);
            Assert.LessOrEqual(g.VelU.y,0);
            Assert.IsFalse(g.ActiveCord.IsActive || g.Echo.Active);
            Assert.AreEqual(withVortex,g.Vortex.Orbiting);
            if(withVortex)
            {
                Assert.AreEqual(GravityVortex.FirstMeters,g.Vortex.Meters);
                Assert.IsTrue(g.TryReleaseVortex());
                Assert.Greater(g.VelU.y,0);
            }
            else Assert.AreEqual(2f,secondRise/firstRise,.03f);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void OnlyManualCatchCountsTowardsWing(int stack)
        {
            var g=Drop(180,1050);
            Set(g,"RocketStack",stack);
            Set(g,"TotalPerfectCombo",stack);
            g.SetOrUpdateCord(new Vector2(132,965),new Vector2(228,935));
            for(int i=0;i<410 && g.Echo.Active;i++) g.StepFixed();
            Assert.IsTrue(g.Echo.Spent);
            Assert.AreEqual(stack+1,g.TotalPerfectCombo);
            Assert.AreEqual((stack+1)%3,g.RocketStack);
            Assert.AreEqual(stack==2,g.IsInvincibleRush);
            Assert.AreEqual(stack<2,g.Echo.SecondTime>0);
            Assert.IsFalse(g.Echo.Active || g.ActiveCord.IsActive);
        }

        [Test]
        public void OpeningRunReachesEchoWithOneOrdinaryBounce()
        {
            var g=new BlazePhysicsEngine(ConfigLoader.Load().physicsConstants);
            g.ResetEndless();
            for(int i=0;i<80 && g.VelU.y>=0;i++) g.StepFixed();
            var mid=g.PosU-Vector2.up*15;
            g.SetOrUpdateCord(mid-Vector2.right*40,mid+Vector2.right*40);
            Assert.IsFalse(g.Echo.Active);
            for(int i=0;i<260 && !(g.ShowEchoApproach && g.VelU.y<0);i++) g.StepFixed();
            Assert.IsTrue(g.ShowEchoApproach);
            mid=g.PosU-Vector2.up*45;
            var arm=new Vector2(48,-15);
            g.SetOrUpdateCord(mid-arm,mid+arm);
            Assert.IsTrue(g.Echo.Armed);
            for(int i=0;i<420 && g.Echo.Active;i++) g.StepFixed();
            Assert.Greater(g.Echo.SecondTime,0);
            Assert.AreEqual(RunState.Playing,g.State);
        }

        [Test]
        public void ShortTapKeepsVioletButNewStrokeTakesOverWithoutChaining()
        {
            var g=Drop();
            Launch(g);
            var m=g.ActiveCord;
            g.SetOrUpdateCord(g.PosU,g.PosU+Vector2.right);
            Assert.AreEqual(m.PointA,g.ActiveCord.PointA);
            Assert.IsTrue(g.Echo.Returning);
            var a=new Vector2(64,965);
            g.SetOrUpdateCord(a,new Vector2(160,935));
            Assert.AreEqual(a,g.ActiveCord.PointA);
            Assert.IsFalse(g.Echo.Active);
            Assert.IsTrue(g.Echo.Spent);
            g.ResetEndless();
            Assert.IsFalse(g.Echo.Active || g.Echo.Spent || g.ActiveCord.IsActive);
            Assert.Less(g.Echo.FirstTime,0);
        }

        [Test]
        public void UndershootClearsReturnAndAllowsRescue()
        {
            var g=Drop();
            g.SetOrUpdateCord(new Vector2(64,955),new Vector2(160,945));
            for(int i=0;i<360 && g.Echo.Active;i++) g.StepFixed();
            Assert.Greater(g.Echo.FirstTime,0);
            Assert.Less(g.Echo.SecondTime,0);
            Assert.IsFalse(g.ActiveCord.IsActive || g.Echo.Active);
            Assert.Less(g.VelU.y,0);
            var mid=g.PosU-Vector2.up*35;
            g.SetOrUpdateCord(mid-Vector2.right*60,mid+Vector2.right*60);
            for(int i=0;i<35;i++) g.StepFixed();
            Assert.Greater(g.VelU.y,0);
            Assert.AreEqual(RunState.Playing,g.State);
        }

        [Test]
        public void FastLavaCanOvertakeReturnAndPlayerCanRedrawAboveIt()
        {
            const float y=ClimbRoute.StartY+31240;
            var g=Drop(180,y+100);
            g.SetOrUpdateCord(new Vector2(132,y+15),new Vector2(228,y-15));
            for(int i=0;i<410 && g.Echo.Active;i++) g.StepFixed();
            Assert.Greater(g.Echo.FirstTime,0);
            Assert.Less(g.Echo.SecondTime,0);
            Assert.IsFalse(g.ActiveCord.IsActive);
            Assert.Greater(g.ChaserYU+BlazePhysicsEngine.LavaFootOffset,y+230);
            Assert.AreEqual(RunState.Playing,g.State);
            var mid=g.PosU-Vector2.up*25;
            g.SetOrUpdateCord(mid-Vector2.right*60,mid+Vector2.right*60);
            for(int i=0;i<35;i++) g.StepFixed();
            Assert.AreEqual(RunState.Playing,g.State);
            Assert.Greater(g.VelU.y,0);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void LavaImpactClearsEchoEvenWithGuard(bool guard)
        {
            var g=Drop();
            Launch(g);
            Set(g,"Guarded",guard);
            Set(g,"ChaserYU",g.PosU.y);
            g.StepFixed();
            Assert.IsFalse(g.Echo.Active || g.ActiveCord.IsActive);
            Assert.AreEqual(guard?RunState.Playing:RunState.FellIntoLava,g.State);
            Assert.AreEqual(guard?1:0,g.GuardsUsed);
        }

        [Test]
        public void NitroCancelsReturn()
        {
            var g=Drop();
            Launch(g);
            Set(g,"OverdriveGauge",100f);
            Assert.IsTrue(g.TryTriggerOverdrive());
            Assert.IsFalse(g.ActiveCord.IsActive || g.Echo.Active);
        }

        [Test]
        public void FlatLineOutsideZonePracticeAndAdventureRemainOrdinary()
        {
            var g=Drop();
            void Draw(float y,float rise)
            {
                var c=g.SetOrUpdateCord(new Vector2(64,y+rise),new Vector2(160,y-rise));
                Assert.IsTrue(c.IsActive);
                Assert.IsFalse(g.Echo.Active);
            }
            Draw(950,0);
            Draw(950,3);
            Draw(709,15);
            Draw(1251,15);
            g.Echo.DisableForRun();
            Draw(950,15);
            g.ResetForLevel(ConfigLoader.Load().levels[0]);
            Set(g,"PosU",new Vector2(96,1180));
            Draw(950,15);
        }

        [TestCase(45)]
        [TestCase(99)]
        [TestCase(872)]
        [TestCase(1772)]
        [TestCase(3124)]
        [TestCase(3924)]
        [TestCase(4724)]
        [TestCase(5524)]
        public void ReturnFitsCliffsAndSurvivesRepeatingRoute(int meters)
        {
            int offset=meters>=4800?ClimbRoute.RebaseU/10:0;
            float y=ClimbRoute.StartY+(meters-offset)*10;
            var g=Drop(180,y+100);
            Set(g,"OffsetMeters",offset);
            Set(g,"PeakMeters",meters);
            // Start with space for a full perfect jump. The close-lava
            // case is covered separately above, with the same chase speed.
            Set(g,"ChaserYU",y-900f);
            g.StepFixed();
            Assert.IsTrue(g.ShowEchoApproach);
            var c=g.SetOrUpdateCord(new Vector2(132,y+15),new Vector2(228,y-15));
            Assert.IsTrue(g.Echo.Armed);
            var m=g.Echo.Mirror;
            Assert.AreEqual(-c.TiltDeg,m.TiltDeg,.01f);
            Assert.AreEqual(y+230,(m.PointA.y+m.PointB.y)*.5f,.01f);
            ClimbRoute.Bounds(m.PointA.y,out float left,out _);
            ClimbRoute.Bounds(m.PointB.y,out _,out float right);
            Assert.GreaterOrEqual(m.PointA.x,left+7.99f);
            Assert.LessOrEqual(m.PointB.x,right-7.99f);
            for(int i=0;i<410 && g.Echo.Active;i++) g.StepFixed();
            Assert.Greater(g.Echo.SecondTime,0);
            Assert.IsTrue(g.Echo.Spent);
            Assert.AreEqual(meters<=99?69:meters,g.Echo.Meters);
        }
    }
}
