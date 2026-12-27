using BlazeRush.Core;
using BlazeRush.Configs;
using BlazeRush.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class WallRunTests
    {
        // Start at zero with ordinary, slightly off-centre catches. Aim a
        // perfect sloping launch at the chosen face without teleporting.
        static BlazePhysicsEngine Approach(int start, int inward)
        {
            var game=new BlazePhysicsEngine(ConfigLoader.LoadFromStreamingAssets().physicsConstants);
            game.ResetEndless();
            for(int i=0;i<5000 && !game.WallRunning && game.PeakMeters<start+100;i++)
            {
                if(game.VelU.y<-70 && !game.ActiveCord.IsActive && !game.IsInvincibleRush)
                {
                    bool aim=game.PeakMeters>=start-25;
                    var half=aim ? new Vector2(55,35*inward) : Vector2.right*53;
                    var mid=game.PosU+new Vector2(aim ? 0:22,-8);
                    game.SetOrUpdateCord(mid-half,mid+half);
                }
                game.StepFixed();
            }
            Assert.AreEqual(RunState.Playing,game.State);
            Assert.AreEqual(inward,game.WallInward,"Expected a wall catch at "+start+" m, peak="+game.PeakMeters);
            Assert.IsFalse(game.OnCord || game.ActiveCord.IsActive);
            return game;
        }

        [TestCase(180,1)]
        [TestCase(565,-1)]
        public void WallFollowsTheProfileThenLaunchesOnce(int start,int inward)
        {
            var game=Approach(start,inward);
            var zone=WallRunZone.At(game.PosU.y);
            int combo=game.RocketStack, steps=0, exits=0;
            Assert.Greater(combo,0);
            game.OnActionEvent+=(evt,p,n)=>{
                if(evt==RunnerActionEvent.WallFootstep) steps++;
                if(evt==RunnerActionEvent.WallRunEnded) exits++;
            };
            for(int i=0;i<200 && game.WallRunning;i++)
            {
                game.GetCorridorBounds(game.PosU.y,out float l,out float r);
                Assert.AreEqual(zone.Lane(l,r),game.PosU.x,.01f);
                Assert.AreEqual(750,game.VelU.y);
                Assert.IsFalse(game.SetOrUpdateCord(game.PosU,game.PosU+Vector2.right*80).IsActive);
                game.StepFixed();
            }
            Assert.IsFalse(game.WallRunning);
            Assert.AreEqual(1,exits);
            Assert.Greater(steps,2);
            Assert.AreEqual(zone.End,game.PosU.y,.01f);
            Assert.Greater(inward*game.VelU.x,0);
            Assert.AreEqual(combo,game.RocketStack);
            Assert.IsFalse(game.TryWallJump());
            for(int i=0;i<130 && game.VelU.y>0;i++) game.StepFixed();
            Assert.AreEqual(400,game.PosU.y-zone.End,7);
            Assert.AreEqual(1,exits);
        }

        [Test]
        public void EarlyTapLeavesImmediatelyAndResetReleasesWall()
        {
            var game=Approach(180,1);
            for(int i=0;i<20;i++) game.StepFixed();
            float y=game.PosU.y;
            Assert.IsTrue(game.TryWallJump());
            Assert.IsFalse(game.TryWallJump());
            Assert.Greater(game.VelU.x,0);
            Assert.Greater(game.VelU.y,1000);
            Assert.AreEqual(y,game.PosU.y);
            Assert.IsTrue(game.SetOrUpdateCord(game.PosU,game.PosU+Vector2.right*100).IsActive);
            game=Approach(180,1);
            game.ResetEndless();
            Assert.IsFalse(game.WallRunning || game.TryWallJump());
            Assert.AreEqual(0,game.WallDistance);
        }

        [TestCase(RunnerId.Kane)]
        [TestCase(RunnerId.Mio)]
        public void WallPoseAlternatesFeetAndCollectsOnlyItsFiveCoins(RunnerId id)
        {
            var host=new GameObject("Wall stride test");
            try
            {
                var view=host.AddComponent<KaneRunnerView>();
                view.SelectRunner(id);
                host.transform.localScale=Vector3.one*1.374f;
                var skin=host.GetComponentInChildren<SkinnedMeshRenderer>();
                var thigh=System.Array.Find(skin.bones,b=>b.name=="ThighR");
                var game=Approach(180,1);
                int before=game.CrystalsCollected;
                float fuel=game.OverdriveGauge;
                view.TriggerAction(RunnerActionEvent.WallRunStarted);
                Quaternion pose=Quaternion.identity;
                for(int i=0;i<200 && game.WallRunning;i++)
                {
                    view.SyncFrame(ConfigLoader.LogicalToWorld(game.PosU),game.VelU,false,false,
                        BlazePhysicsEngine.FIXED_DT,false,false,0,game.WallInward,game.WallDistance);
                    view.CaptureCoinBody(game.CoinBody);
                    if(i==8) pose=thigh.localRotation;
                    if(i==24) Assert.Greater(Quaternion.Angle(pose,thigh.localRotation),50);
                    game.StepFixed();
                }
                Assert.AreEqual(5,game.CrystalsCollected-before);
                Assert.AreEqual(Mathf.Min(100,fuel+10),game.OverdriveGauge);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void RushIgnoresWallAndAdventureKeepsItsLayout()
        {
            var game=new BlazePhysicsEngine(new PhysicsConstants());
            game.ResetEndless();
            game.Crystals.Clear();
            for(int i=0;i<50;i++) game.Crystals.Add(new FlameCrystalItem { PosU=game.PosU });
            game.StepFixed();
            Assert.IsTrue(game.TryTriggerOverdrive());
            for(int i=0;i<200;i++)
            {
                game.StepFixed();
                Assert.IsFalse(game.WallRunning);
            }
            Assert.Greater(game.PeakMeters,280);
            game.ResetForLevel(ConfigLoader.LoadFromStreamingAssets().levels[0]);
            Assert.IsFalse(game.ShowWallApproach || game.TryWallJump());
        }

        [Test]
        public void ZonesRepeatAtTheRebaseAndAvoidRivetsForksAndShelves()
        {
            for(int h=24000;h<32000;h+=10)
            {
                float y=ClimbRoute.StartY+h;
                var zone=WallRunZone.At(y);
                var repeat=WallRunZone.At(y+ClimbRoute.CycleU);
                Assert.AreEqual(zone.Start+ClimbRoute.CycleU,repeat.Start);
                Assert.AreEqual(zone.Inward,repeat.Inward);
                if(zone.Contains(y)) Assert.IsFalse(ClimbRoute.Fork(y));
            }
            var game=Approach(180,1);
            foreach(var gate in game.RockPlates)
            {
                if(!gate.IsSmashed) Assert.IsFalse(WallRunZone.At(gate.Y).Contains(gate.Y));
                if(gate.HasRivets) Assert.IsFalse(WallRunZone.At(gate.LeftRivet.y).Contains(gate.LeftRivet.y));
            }
        }
    }
}
