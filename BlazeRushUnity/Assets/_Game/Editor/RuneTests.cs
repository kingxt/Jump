using BlazeRush.Core;
using BlazeRush.Configs;
using BlazeRush.Gameplay;
using NUnit.Framework;
using System.Reflection;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class RuneTests
    {
        static BlazePhysicsEngine Game()
        {
            var g=new BlazePhysicsEngine(ConfigLoader.Load().physicsConstants);
            g.ResetForLevel(null,20261221);
            return g;
        }

        // Inject only the pickup, leaving all subsequent gameplay at 120 Hz.
        static void Give(BlazePhysicsEngine g,RuneKind kind)
        {
            typeof(BlazePhysicsEngine).GetMethod("ActivateRune",BindingFlags.Instance|BindingFlags.NonPublic)
                .Invoke(g,new object[]{kind,g.PosU});
        }

        static void Step(BlazePhysicsEngine g)
        {
            if(g.VelU.y<-70 && !g.ActiveCord.IsActive && !g.IsInvincibleRush)
            {
                var center=g.PosU-Vector2.up*8;
                g.SetOrUpdateCord(center-Vector2.right*40,center+Vector2.right*40);
            }
            g.StepFixed();
        }

        [Test]
        public void OpeningPocketsShowMagnetThenBothUtilityRunesBeforeGold()
        {
            bool guardFirst=false,thunderFirst=false,split=false;
            var monday=new System.DateTime(2026,12,28,9,0,0,System.DateTimeKind.Utc);
            for(int week=0;week<104;week++)
            {
                var course=new RuneCourse(HeightChallenge.WeekOf(monday.AddDays(week*7)));
                Assert.AreEqual(580,course.Meters);
                Assert.AreEqual(RuneKind.Magnet,course.Primary);
                Assert.AreEqual(RuneKind.None,course.Alternate);
                course.Advance();
                RuneKind second=course.Primary;
                guardFirst|=second==RuneKind.Guard;
                thunderFirst|=second==RuneKind.Thunder;
                Assert.IsTrue(second==RuneKind.Guard || second==RuneKind.Thunder);
                Assert.AreEqual(RuneKind.None,course.Alternate);
                course.Advance();
                Assert.AreEqual(second==RuneKind.Guard ? RuneKind.Thunder : RuneKind.Guard,course.Primary);
                if(course.Alternate!=RuneKind.None)
                {
                    split=true;
                    Assert.AreEqual(RuneKind.Magnet,course.Alternate);
                }
                course.Advance();
                Assert.AreEqual(RuneKind.Gold,course.Primary);
            }
            Assert.IsTrue(guardFirst && thunderFirst && split);
        }

        [Test]
        public void WeeklyLayoutAvoidsStonesAndRepeatsAcrossDevices()
        {
            int seen=0,choices=0;
            for(int seed=0;seed<30;seed++)
            {
                var a=new RuneCourse(20261221+seed);
                var b=a;
                for(int i=0;i<80;i++)
                {
                    int m=a.Meters;
                    int local=m;
                    while(local>=4800) local-=1600;
                    float y=ClimbRoute.StartY+10*local;
                    Assert.IsFalse(WallRunZone.At(y).Contains(y));
                    Assert.AreEqual(ClimbRoute.Fork(y),a.Alternate!=RuneKind.None);
                    Assert.AreNotEqual(a.Primary,a.Alternate);
                    Assert.GreaterOrEqual(Mathf.Abs(m%100-50),10);
                    Assert.GreaterOrEqual(Mathf.Abs(m%200-114),12);
                    var last=a;
                    a.Advance(); b.Advance();
                    int min=m<1500?500:m<3000?450:400;
                    Assert.That(a.Meters-m,Is.InRange(min,min+200));
                    Assert.AreEqual(a.Meters,b.Meters);
                    Assert.AreEqual(a.Primary,b.Primary);
                    Assert.AreEqual(a.Alternate,b.Alternate);
                    Assert.IsFalse(a.Primary==last.Primary || a.Primary==last.Alternate);
                    if(a.Alternate!=RuneKind.None)
                    {
                        choices++;
                        Assert.IsFalse(a.Alternate==last.Primary || a.Alternate==last.Alternate);
                    }
                    seen|=1<<(int)a.Primary;
                }
            }
            Assert.Greater(choices,0);
            Assert.AreEqual(126,seen);
        }

        [Test]
        public void AChoiceConsumesBothStonesWithoutRerollingTheNextPocket()
        {
            var row=new RuneCourse(20261221);
            for(int i=0;i<100 && row.Alternate==RuneKind.None;i++) row.Advance();
            Assert.AreNotEqual(RuneKind.None,row.Alternate);
            var next=row;
            next.Advance();
            for(int lane=0;lane<2;lane++)
            {
                var g=Game();
                typeof(BlazePhysicsEngine).GetField("course",BindingFlags.Instance|BindingFlags.NonPublic)
                    .SetValue(g,row);
                var p=g.RunePosition(lane);
                Assert.IsTrue(lane==0 ? p.x<178 : p.x>222);
                typeof(BlazePhysicsEngine).GetProperty("PosU").SetValue(g,p);
                int hits=0;
                g.OnActionEvent+=(e,pos,n)=>{ if(e==RunnerActionEvent.RuneTaken) hits++; };
                for(int i=0;i<8;i++) g.StepFixed();
                Assert.AreEqual(1,hits);
                Assert.AreEqual(lane==0 ? row.Primary : row.Alternate,g.RuneBurstKind);
                Assert.AreEqual(next.Meters,g.RuneMeters);
                Assert.AreEqual(next.Primary,g.RuneAt(0));
            }
        }

        [Test]
        public void FirstMagnetCanBeCollectedFromSpawn()
        {
            var g=Game();
            int hits=0;
            g.OnActionEvent+=(e,p,n)=>{ if(e==RunnerActionEvent.RuneTaken) hits++; };
            for(int i=0;i<5000 && g.PeakMeters<620;i++) Step(g);
            Assert.AreEqual(1,hits);
            Assert.AreEqual(RuneKind.Magnet,g.TimedRune);
            Assert.Greater(g.RuneMeters,580);
        }

        [Test]
        public void OneCoinAndOneStoneDoubleTheirValueButNotTheirFuel()
        {
            var g=Game();
            foreach(var c in g.Crystals) c.Collected=true;
            Give(g,RuneKind.Gold);
            g.Crystals.Add(new FlameCrystalItem {PosU=g.PosU});
            var plate=g.RockPlates[0];
            plate.Y=g.PosU.y+80;
            plate.Hit(180,0,false);
            for(int i=0;i<25;i++) g.StepFixed();
            Assert.IsTrue(plate.IsSmashed);
            Assert.AreEqual(12,g.CrystalsCollected);
            Assert.AreEqual(12,g.OverdriveGauge);
        }

        [Test]
        public void MagnetMovesThenCollectsAndThunderReplacesIt()
        {
            var g=Game();
            Give(g,RuneKind.Magnet);
            var near=new FlameCrystalItem{PosU=g.PosU+Vector2.right*87};
            var far=new FlameCrystalItem{PosU=g.PosU+Vector2.left*118};
            g.Crystals.Add(near);g.Crystals.Add(far);
            g.StepFixed();
            Assert.IsFalse(near.Collected);
            Assert.Less(near.PosU.x,g.PosU.x+87);
            Assert.AreEqual(g.PosU.x-118,far.PosU.x);
            for(int i=0;i<15;i++) g.StepFixed();
            Assert.IsTrue(near.Collected);
            Assert.AreEqual(2,g.OverdriveGauge);
            Give(g,RuneKind.Thunder);
            g.Crystals.Add(new FlameCrystalItem{PosU=g.PosU});
            g.StepFixed();
            Assert.AreEqual(6,g.OverdriveGauge);
            Assert.AreEqual(2,g.CrystalsCollected);
            for(int i=0;i<24;i++) g.Crystals.Add(new FlameCrystalItem{PosU=g.PosU});
            g.StepFixed();
            Assert.IsTrue(g.TryTriggerOverdrive());
            g.Crystals.Add(new FlameCrystalItem{PosU=g.PosU});
            g.StepFixed();
            Assert.AreEqual(0,g.OverdriveGauge);
        }

        [Test]
        public void GuardCoexistsWithBuffAndSavesTwiceAtMost()
        {
            var g=Game();
            Give(g,RuneKind.Gold);
            for(int save=1;save<=2;save++)
            {
                Give(g,RuneKind.Guard);
                Give(g,RuneKind.Guard);
                Assert.IsTrue(g.Guarded);
                for(int i=0;i<500 && g.Guarded;i++) g.StepFixed();
                Assert.IsFalse(g.Guarded);
                Assert.AreEqual(save,g.GuardsUsed);
                Assert.AreEqual(RunState.Playing,g.State);
                Assert.Greater(g.FloorClearance,0);
                Assert.Greater(g.VelU.y,0);
                float surface=g.ChaserYU;
                for(int i=0;i<24;i++) g.StepFixed();
                Assert.Less(g.ChaserYU,surface);
                Assert.Greater(g.FloorClearance,200);
                Assert.AreEqual(RuneKind.Gold,g.TimedRune);
            }
            Give(g,RuneKind.Guard);
            Assert.IsFalse(g.Guarded);
            for(int i=0;i<600 && g.State==RunState.Playing;i++) g.StepFixed();
            Assert.AreEqual(RunState.FellIntoLava,g.State);
            g.ResetEndless();
            Assert.AreEqual(0,g.GuardsUsed);
            Assert.AreEqual(RuneKind.None,g.TimedRune);
        }

        [Test]
        public void BreakerAndFlameRespectTheExistingCordRules()
        {
            var g=Game();
            Give(g,RuneKind.Breaker);
            var gate=g.RockPlates[0];
            gate.Y=g.PosU.y+80;
            for(int i=0;i<25;i++)g.StepFixed();
            Assert.IsTrue(gate.IsSmashed);
            float Height(bool flame,bool rivets)
            {
                var run=Game();
                if(flame) Give(run,RuneKind.Flame);
                for(int i=0;i<60 && run.VelU.y>0;i++) run.StepFixed();
                if(rivets)
                {
                    var p=run.RockPlates[0];
                    p.Y=ClimbRoute.StartY+BrittleRockPlate.RivetDrop;
                    run.SetOrUpdateCord(p.LeftRivet,p.RightRivet);
                }
                else run.SetOrUpdateCord(new Vector2(152,260),new Vector2(264,260));
                for(int i=0;i<350;i++)run.StepFixed();
                return run.PeakMeters;
            }
            Assert.AreEqual(1.5f,Height(true,false)/Height(false,false),.04f);
            Assert.AreEqual(Height(true,true),Height(false,true));
        }

        [TestCase(RuneKind.Gold,10)]
        [TestCase(RuneKind.Magnet,8)]
        public void BuffExpiresAndAdventureHasNoRunes(RuneKind kind,int seconds)
        {
            var g=Game();
            Give(g,kind);
            // Off-centre catches avoid triggering wings and picking up the
            // real 580 m magnet while timing this isolated effect.
            for(int i=0;i<seconds*120-1;i++)
            {
                if(g.VelU.y<-70 && !g.ActiveCord.IsActive)
                {
                    var mid=g.PosU+new Vector2(22,-8);
                    g.SetOrUpdateCord(mid-Vector2.right*53,mid+Vector2.right*53);
                }
                g.StepFixed();
            }
            Assert.Less(g.PeakMeters,580);
            Assert.AreEqual(kind,g.TimedRune);
            Step(g);
            Assert.AreEqual(RuneKind.None,g.TimedRune);
            Give(g,RuneKind.Guard);
            g.ResetForLevel(ConfigLoader.Load().levels[0]);
            Assert.IsFalse(g.Guarded);
            Assert.AreEqual(RuneKind.None,g.RuneAt(0));
        }

        [Test]
        public void WorldAndHudShareTheSixRuneIcons()
        {
            var tex=Resources.Load<Texture2D>("Panels/RuneAtlas");
            Assert.AreEqual(576,tex.width);
            Assert.AreEqual(384,tex.height);
            for(int i=1;i<=6;i++)
            {
                Rect r=ClimbArena.RuneUV((RuneKind)i);
                Assert.AreEqual(192,Mathf.RoundToInt(tex.width*r.width));
                Assert.AreEqual(192,Mathf.RoundToInt(tex.height*r.height));
            }
        }
    }
}
