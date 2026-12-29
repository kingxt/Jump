using BlazeRush.Configs;
using BlazeRush.Core;
using NUnit.Framework;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class FireSpiritTests
    {
        static void Set(BlazePhysicsEngine g,string name,object value) =>
            typeof(BlazePhysicsEngine).GetProperty(name).SetValue(g,value);

        static void StepAt(BlazePhysicsEngine g,Vector2 p,float speed=0)
        {
            Set(g,"PosU",p);
            Set(g,"VelU",Vector2.up*speed);
            g.StepFixed();
        }

        static BlazePhysicsEngine Approach(int meters=366,int side=-1)
        {
            var g=new BlazePhysicsEngine(ConfigLoader.Load().physicsConstants);
            g.ResetEndless();
            int offset=meters>=4800 ? ClimbRoute.RebaseU/10 : 0;
            Set(g,"OffsetMeters",offset);
            var p=new Vector2(side<0?140:270,ClimbRoute.StartY+(meters-offset)*10-150);
            Set(g,"ChaserYU",p.y-1100);
            // Let the real stream populate its recycled gates below the trigger.
            for(int i=0;i<100;i++) StepAt(g,p);
            Assert.IsFalse(g.Spirit.Active);
            Set(g,"ChaserYU",p.y-1090);
            StepAt(g,p+Vector2.up*11);
            Assert.IsTrue(g.Spirit.Flying);
            Assert.AreEqual(meters,g.Spirit.Meters);
            Assert.AreEqual(meters,ClimbRoute.Meters(g.Spirit.Origin.y,offset));
            return g;
        }

        [TestCase(366,-1)]
        [TestCase(1885,1)]
        [TestCase(2685,-1)]
        [TestCase(5085,1)]
        public void FlightKeepsItsForkLaneAndPassesThroughStreamedGap(int meters,int side)
        {
            var g=Approach(meters,side);
            var s=g.Spirit;
            float gateY=s.Origin.y+(meters==366?840:650);
            var gate=g.RockPlates.Find(p=>p.Y==gateY);
            Assert.IsNotNull(gate);
            Assert.IsFalse(gate.IsSmashed);
            Assert.AreEqual(meters!=366,gate.Moving);
            var spectator=new Vector2(side<0?270:140,g.PosU.y);
            int divider=0,opening=0;
            float minX=float.MaxValue,maxX=float.MinValue;
            for(int i=0;i<600 && s.Flying;i++)
            {
                StepAt(g,spectator);
                if(g.IsFork(s.Center.y))
                {
                    divider++;
                    Assert.Greater((s.Center.x-200)*side,22+FireSpirit.Radius);
                }
                if(Mathf.Abs(s.Center.y-gate.Y)>28) continue;
                opening++;
                Assert.Less(Mathf.Abs(s.Center.x-gate.GapCenterX)+FireSpirit.Radius,gate.GapHalfWidth);
                minX=Mathf.Min(minX,s.Center.x);
                maxX=Mathf.Max(maxX,s.Center.x);
            }
            Assert.AreEqual(meters!=366,divider>0);
            Assert.Greater(opening,5);
            if(gate.Moving) Assert.Greater(maxX-minX,.1f);
            Assert.IsTrue(s.Escaping);
            Assert.AreEqual(1200,s.Center.y-s.Origin.y,.01f);
            Assert.AreEqual(RunState.Playing,g.State);
        }

        [Test]
        public void EscapeDoesNotPenalizeOrRespawnAndNewRunResetsTheEncounter()
        {
            var g=Approach();
            var p=g.PosU;
            Set(g,"RocketStack",2);
            Set(g,"TotalPerfectCombo",5);
            int events=0;
            g.OnActionEvent+=(e,_,n)=>{
                if(e==RunnerActionEvent.SpiritAppeared || e==RunnerActionEvent.SpiritCaught) events++;
            };
            for(int i=0;i<660;i++) StepAt(g,p);
            Assert.AreEqual(0,events);
            Assert.IsFalse(g.Spirit.Active);
            Assert.AreEqual(RunState.Playing,g.State);
            Assert.AreEqual(2,g.RocketStack);
            Assert.AreEqual(5,g.TotalPerfectCombo);
            Assert.AreEqual(-g.Consts.gravityU*BlazePhysicsEngine.FIXED_DT,g.VelU.y,.01f);
            g.ResetEndless();
            g.Spirit.DisableForRun();
            StepAt(g,p);
            Assert.IsFalse(g.Spirit.Active);
            g.ResetEndless();
            StepAt(g,p);
            Assert.IsTrue(g.Spirit.Flying);
            Assert.AreEqual(1,events);
            g.ResetForLevel(ConfigLoader.Load().levels[0]);
            StepAt(g,p);
            Assert.IsFalse(g.Spirit.Active);
            Assert.AreEqual(0,g.Spirit.Meters);
        }

        static BlazePhysicsEngine InFlight()
        {
            var g=Approach();
            var p=g.PosU;
            for(int i=0;i<54;i++) StepAt(g,p);
            return g;
        }

        [Test]
        public void OnlyVisibleBodyContactGrantsOneExtraSeventyMetres()
        {
            var g=InFlight();
            int catches=0;
            g.OnActionEvent+=(e,_,n)=>{if(e==RunnerActionEvent.SpiritCaught) catches++;};
            var body=Vector2.up*42;
            g.CoinBody.Add(body,4);
            StepAt(g,g.Spirit.Center);
            Assert.IsTrue(g.Spirit.Flying,"The root overlapped but the displayed pose missed.");
            float gravity=g.Consts.gravityU;
            float loss=gravity*BlazePhysicsEngine.FIXED_DT;
            StepAt(g,g.Spirit.Center-body,300+loss);
            Assert.IsTrue(g.Spirit.Caught);
            Assert.AreEqual(700,(g.VelU.y*g.VelU.y-300*300)/(2*gravity),.01f);
            float launch=g.VelU.y;
            g.StepFixed();
            Assert.AreEqual(launch-loss,g.VelU.y,.01f);
            Assert.AreEqual(1,catches);
        }

        [TestCase("JetWingTimer",2200,600)]
        [TestCase("OverdriveTimer",2000,620)]
        public void LiftOutlastsCatchEffectAndWaitsForRushExit(string timer,float rush,float exit)
        {
            var g=InFlight();
            Set(g,timer,1f);
            StepAt(g,g.Spirit.Center-Vector2.up*14);
            Assert.IsTrue(g.Spirit.Caught);
            Assert.AreEqual(rush,g.VelU.y);
            for(int i=0;i<125 && g.IsInvincibleRush;i++)
            {
                g.StepFixed();
                if(g.IsInvincibleRush) Assert.AreEqual(rush,g.VelU.y);
            }
            Assert.IsFalse(g.IsInvincibleRush || g.Spirit.Active);
            float launch=Mathf.Sqrt(exit*exit+2*g.Consts.gravityU*700);
            Assert.AreEqual(launch,g.VelU.y,.01f);
            g.StepFixed();
            Assert.AreEqual(launch-g.Consts.gravityU*BlazePhysicsEngine.FIXED_DT,g.VelU.y,.01f);
        }

        [TestCase(450,true)]
        [TestCase(550,false)]
        public void OnlyTheSpiritGateCanBePierced(int meters,bool breakThrough)
        {
            var g=InFlight();
            StepAt(g,g.Spirit.Center);
            Assert.IsTrue(g.Spirit.Caught);
            var gate=g.RockPlates.Find(p=>p.Y==ClimbRoute.StartY+meters*10);
            Assert.IsNotNull(gate);
            Assert.IsFalse(gate.IsSmashed || gate.IsCracked);
            // Approach the solid stone directly, without consuming the lift on another slab.
            StepAt(g,new Vector2(145,gate.Y-BrittleRockPlate.ContactOffset-2),900);
            Assert.AreEqual(breakThrough,gate.IsSmashed);
            Assert.AreEqual(!breakThrough,gate.IsCracked);
        }
    }
}
