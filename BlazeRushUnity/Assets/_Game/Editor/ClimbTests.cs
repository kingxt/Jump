using System;
using System.Reflection;
using BlazeRush.Core;
using BlazeRush.Configs;
using UnityEngine;
using NUnit.Framework;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;
#endif

namespace BlazeRush.Tests
{
    public class ClimbTests : Phase1PhysicsVerificationTests
    {
        [Test]
        public void EachRunnerHasDistinctFullLengthWingAndNitroMixes()
        {
            var settings=ConfigLoader.Load().physicsConstants;
            var clips=new System.Collections.Generic.HashSet<AudioClip>();
            void CheckMix(AudioClip clip,string path,float duration)
            {
                Assert.IsNotNull(clip,path);
                Assert.AreSame(Resources.Load<AudioClip>(path),clip,path);
                Assert.IsTrue(clips.Add(clip),path);
                Assert.AreEqual(duration,clip.length,.002f,path);
                Assert.AreEqual(2,clip.channels,path);
                Assert.AreEqual(48000,clip.frequency,path);
                Assert.IsTrue(clip.preloadAudioData,path);
                Assert.AreEqual(AudioClipLoadType.DecompressOnLoad,clip.loadType,path);
            }
            for(int i=0;i<Gameplay.RunnerRoster.Count;i++)
            {
                var runner=Gameplay.RunnerRoster.At(i);
                CheckMix(runner.LoadWingRush(),$"Wings/{runner.Id}",settings.jetWingSupernovaDurationSec);
                CheckMix(runner.LoadNitro(),$"Nitro/{runner.Id}",settings.overdriveDurationSec);
            }
        }

        [TestCase("NitroJet")]
        [TestCase("WingRush")]
        public void RushAudioMatchesConfiguredDuration(string name)
        {
            var settings=ConfigLoader.Load().physicsConstants;
            var clip=Resources.Load<AudioClip>(name);
            Assert.IsNotNull(clip);
            float seconds=name=="NitroJet" ? settings.overdriveDurationSec : settings.jetWingSupernovaDurationSec;
            Assert.AreEqual(seconds,clip.length,.002f);
            Assert.IsTrue(clip.preloadAudioData);
            Assert.AreEqual(AudioClipLoadType.DecompressOnLoad,clip.loadType);
        }

        [Test]
        public void MusicLoopUsesCompleteBarsAndStaysCompressed()
        {
            var track=Resources.Load<AudioClip>("MagmaRise");
            Assert.IsNotNull(track);
            Assert.AreEqual(AudioClipLoadType.CompressedInMemory,track.loadType);
            Assert.AreEqual(2,track.channels);
            const float barSeconds=4*60f/128;
            float bars=track.length/barSeconds;
            Assert.GreaterOrEqual(bars,4);
            Assert.AreEqual(Mathf.Round(bars),bars,.001f);
        }

        [Test]
        public void RunnerUsesPackagedShaderWithEmissionAndArmorColors()
        {
            var shader = Resources.Load<Shader>("KaneLit");
            Assert.IsNotNull(shader);
            Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(shader));
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                return;

            var vest = new Color(.82f,.30f,.10f);
            var glow = new Color(.2f,1.4f,1.8f);
            var mat = Gameplay.KaneRunnerView.CreateSafeLitMaterial(vest,.18f,.52f,glow);
            try
            {
                Assert.AreSame(shader, mat.shader);
                Assert.AreEqual(vest, mat.color);
                Assert.AreEqual(glow, mat.GetColor("_EmissionColor"));
                Assert.AreEqual(.18f, mat.GetFloat("_Metallic"));
                Assert.AreEqual(.52f, mat.GetFloat("_Smoothness"));
            }
            finally { UnityEngine.Object.DestroyImmediate(mat); }
        }

        private static BlazePhysicsEngine Start()
        {
            var game = new BlazePhysicsEngine(new PhysicsConstants());
            game.ResetEndless();
            return game;
        }

        private static void WithBandView(Action<Gameplay.ElasticBandView,Mesh> check)
        {
            var host=new GameObject("Band test");
            try
            {
                var view=host.AddComponent<Gameplay.ElasticBandView>();
                // EditMode does not run MonoBehaviour.Awake.
                view.GetType().GetMethod("Awake",BindingFlags.Instance|BindingFlags.NonPublic)
                    .Invoke(view,null);
                check(view,host.GetComponent<MeshFilter>().sharedMesh);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host.GetComponent<MeshFilter>()?.sharedMesh);
                UnityEngine.Object.DestroyImmediate(host.GetComponent<MeshRenderer>()?.sharedMaterial);
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void BandWarmsOnceWithoutLeavingAStroke()
        {
            var game=Start();
            WithBandView((view,mesh)=>
            {
                view.Draw(game,0,0,false,default,default);
                Assert.Greater(mesh.triangles.Length,0);
                Assert.IsTrue(mesh.bounds.Contains(game.PosU));
                Assert.IsTrue(System.Array.TrueForAll(mesh.colors32,c=>c.a==0));
                Assert.AreEqual(default(Gameplay.ElasticBandView.Footprint),view.VisibleSpan);
                Assert.IsFalse(game.ActiveCord.IsActive);

                view.Draw(game,0,0,false,default,default);
                Assert.AreEqual(0,mesh.vertexCount);
                view.Clear();
                view.Draw(game,0,0,false,default,default);
                Assert.AreEqual(0,mesh.vertexCount);

                var tip=game.PosU+Vector2.right*5;
                view.Draw(game,0,0,true,game.PosU,tip);
                Assert.AreEqual(tip,view.VisibleSpan.end);
                Assert.IsTrue(System.Array.Exists(mesh.colors32,c=>c.a>0));

                tip=game.PosU+Vector2.right*80;
                game.SetOrUpdateCord(game.PosU,tip);
                view.Draw(game,0,0,true,game.PosU,tip);
                Assert.AreEqual(tip,view.VisibleSpan.end);
                Assert.AreEqual(1,view.VisibleSpan.alpha);
            });
        }

        [Test]
        public void StraightBandKeepsGoldSpanAndBendsAtContact()
        {
            var game=Start();
            for(int i=0;i<250 && game.VelU.y>-300;i++) game.StepFixed();
            var center=game.PosU-Vector2.up*15;
            var half=new Vector2(60,12);
            var cord=game.SetOrUpdateCord(center-half,center+half);
            WithBandView((view,mesh)=>
            {
                view.Draw(game,0,1,false,default,default);
                int straightVertices=mesh.vertexCount;
                var colors=mesh.colors32;
                var points=mesh.vertices;
                // Project the orange edge of the gold strip along the tilted cord.
                int first=Array.FindIndex(colors,c=>c.r==255 && c.g==117 && c.b==14);
                int last=Array.FindLastIndex(colors,c=>c.r==255 && c.g==117 && c.b==14);
                Assert.GreaterOrEqual(first,0);
                Assert.Greater(last,first);
                Assert.AreEqual(-cord.SweetHalfWidthU,Vector2.Dot((Vector2)points[first]-center,half.normalized),.001f);
                Assert.AreEqual(cord.SweetHalfWidthU,Vector2.Dot((Vector2)points[last]-center,half.normalized),.001f);

                for(int i=0;i<48 && game.CordLoad<.5f;i++) game.StepFixed();
                Assert.IsTrue(game.OnCord);
                view.Draw(game,0,1,false,default,default);
                Assert.Greater(mesh.vertexCount,straightVertices);
                Assert.Greater(view.VisibleSpan.sag,0);
                Assert.AreEqual(game.CordContact.y-game.PosU.y,view.VisibleSpan.sag,.001f);
            });
        }

        private static void AutoPlay(BlazePhysicsEngine game)
        {
            if (game.VelU.y < -70 && !game.ActiveCord.IsActive && !game.IsInvincibleRush)
            {
                var center = game.PosU - new Vector2(0, 8);
                game.SetOrUpdateCord(center - Vector2.right * 40, center + Vector2.right * 40);
            }
            game.StepFixed();
        }

        // Bring the first streamed pair under the opening jump so the full
        // sweep, spring compression, ascent and stone impact run at 120 Hz.
        private static BrittleRockPlate LowRivets(BlazePhysicsEngine game)
        {
            var gate=game.RockPlates[0];
            Assert.IsTrue(gate.HasRivets);
            gate.Y=ClimbRoute.StartY+BrittleRockPlate.RivetDrop;
            // Isolate the stone payout from the five coins on the launch path.
            foreach(var coin in game.Crystals) coin.Collected=true;
            for(int i=0;i<60 && game.VelU.y>0;i++) game.StepFixed();
            return gate;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TwinSwipeSnapsInEitherDirectionAndLaunchesOnce(bool reverse)
        {
            var game=Start();
            var gate=LowRivets(game);
            var a=gate.LeftRivet+new Vector2(-55,8);
            var b=gate.RightRivet+new Vector2(75,-6);
            var band=game.SetOrUpdateCord(reverse?b:a,reverse?a:b);
            Assert.AreSame(gate,band.RivetGate);
            Assert.AreEqual(gate.LeftRivet,band.PointA);
            Assert.AreEqual(gate.RightRivet,band.PointB);
            Assert.AreEqual(0,game.CrystalsCollected);
            int breaks=0,loads=0;
            game.OnActionEvent+=(evt,pos,n)=>{
                if(evt==RunnerActionEvent.BrittleRockSmashed) breaks++;
                if(evt==RunnerActionEvent.CordLoaded) loads++;
            };
            for(int i=0;i<300;i++) game.StepFixed();
            Assert.IsTrue(gate.IsSmashed);
            Assert.IsFalse(gate.IsCracked || gate.HasRivets || game.ActiveCord.IsActive);
            Assert.AreEqual(1,breaks);
            Assert.AreEqual(1,loads);
            Assert.AreEqual(5,game.CrystalsCollected);
            Assert.AreEqual(10,game.OverdriveGauge);
            Assert.AreEqual(0,game.RocketStack);
            game.ResetEndless();
            Assert.IsNull(game.ActiveCord.RivetGate);
            Assert.IsTrue(game.RockPlates[0].HasRivets);
        }

        [Test]
        public void FirstPairIsReachableBeforeCrackingTheRealGate()
        {
            var game=Start();
            var gate=game.RockPlates[0];
            Assert.AreEqual(314,ClimbRoute.Meters(gate.LeftRivet.y,0));
            foreach(var coin in game.Crystals)
                Assert.GreaterOrEqual(Mathf.Abs(coin.PosU.y-gate.LeftRivet.y),56);
            Assert.AreEqual(350,ClimbRoute.Meters(gate.Y,0));
            for(int i=0;i<3000 && game.PosU.y<gate.LeftRivet.y+30;i++)
            {
                if(game.VelU.y < -70 && !game.ActiveCord.IsActive)
                {
                    var mid=game.PosU+new Vector2(22,-8);
                    game.SetOrUpdateCord(mid-Vector2.right*53,mid+Vector2.right*53);
                }
                game.StepFixed();
            }
            Assert.AreEqual(RunState.Playing,game.State);
            Assert.AreSame(gate,game.SetOrUpdateCord(gate.RightRivet,gate.LeftRivet).RivetGate);
            for(int i=0;i<240 && !gate.IsSmashed;i++) game.StepFixed();
            Assert.IsTrue(gate.IsSmashed && !gate.IsCracked);
        }

        [Test]
        public void TiltedPairPreservesTwoPerfectCatchesWithoutTriggeringWings()
        {
            var game=Start();
            for(int i=0;i<600 && game.RocketStack<2;i++) AutoPlay(game);
            Assert.AreEqual(2,game.RocketStack);
            var gate=game.RockPlates[2];
            Assert.AreNotEqual(gate.LeftRivet.y,gate.RightRivet.y);
            for(int i=0;i<200 && game.VelU.y>0;i++) game.StepFixed();
            gate.Y=game.PosU.y+100;
            var a=gate.LeftRivet;
            var b=gate.RightRivet;
            var cord=game.SetOrUpdateCord(a+Vector2.up*7,b-Vector2.up*6);
            Assert.AreSame(gate,cord.RivetGate);
            Assert.AreEqual(a,cord.PointA);
            Assert.AreEqual(b,cord.PointB);
            for(int i=0;i<200 && !gate.IsSmashed;i++) game.StepFixed();
            Assert.IsTrue(gate.IsSmashed && !gate.IsCracked);
            Assert.AreEqual(2,game.RocketStack);
            Assert.IsFalse(game.IsInvincibleRush);
        }

        [Test]
        public void TwinLaunchTriplesHeightNotVelocityAndCannotBreakTheNextStone()
        {
            float Rise(bool charge)
            {
                var game=Start();
                var gate=LowRivets(game);
                var a=gate.LeftRivet;
                var b=gate.RightRivet;
                if(!charge)
                {
                    // Equal length but deliberately land outside the perfect zone.
                    a.x+=28;
                    b.x+=28;
                    gate.IsSmashed=true;
                }
                game.SetOrUpdateCord(a,b);
                for(int i=0;i<200 && game.ActiveCord.IsActive;i++) game.StepFixed();
                Assert.IsFalse(game.ActiveCord.IsActive);
                for(int i=0;i<200 && game.VelU.y>0;i++) game.StepFixed();
                return game.PosU.y-a.y;
            }
            Assert.AreEqual(3f,Rise(true)/Rise(false),.03f);

            var game=Start();
            var first=LowRivets(game);
            var next=game.RockPlates[1];
            next.Y=first.Y+160;
            next.GapCenterX=0;
            game.SetOrUpdateCord(first.LeftRivet,first.RightRivet);
            for(int i=0;i<150 && !next.IsCracked;i++) game.StepFixed();
            Assert.IsTrue(first.IsSmashed && next.IsCracked && !next.IsSmashed);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void MissedRivetsStillCatchAndOnlyCrackTheGate(int touched)
        {
            var game=Start();
            var gate=LowRivets(game);
            Vector2 a=gate.LeftRivet;
            Vector2 b=gate.RightRivet;
            game.SetOrUpdateCord(a,b);
            var miss=touched==1 ? game.SetOrUpdateCord(a,b-Vector2.right*35) :
                game.SetOrUpdateCord(a+Vector2.up*22,b+Vector2.up*22);
            Assert.IsTrue(miss.IsActive);
            Assert.IsNull(miss.RivetGate);
            for(int i=0;i<160 && !gate.IsCracked;i++) game.StepFixed();
            Assert.IsTrue(gate.IsCracked && !gate.IsSmashed);
            Assert.AreEqual(0,game.CrystalsCollected);
            for(int i=0;i<160 && !gate.IsSmashed;i++) AutoPlay(game);
            Assert.IsTrue(gate.IsSmashed);
            Assert.AreEqual(5,game.CrystalsCollected);
        }

        private static BrittleRockPlate PlaceStone(BlazePhysicsEngine game,float y)
        {
            var stone=game.RockPlates[0];
            stone.Y=y;
            stone.GapCenterX=60;
            stone.GapHalfWidth=36;
            return stone;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void NonRushNeedsTwoSeparateHitsAndRewardsOnlyOnce(bool perfect)
        {
            var game=Start();
            var stone=PlaceStone(game,perfect ? 470 : 370);
            int cracks=0,breaks=0;
            game.OnActionEvent+=(evt,pos,value)=>{
                if(evt==RunnerActionEvent.BrittleRockBlocked) cracks++;
                if(evt==RunnerActionEvent.BrittleRockSmashed) breaks++;
            };
            for(int i=0;i<200 && cracks==0;i++) AutoPlay(game);
            Assert.AreEqual(1,cracks);
            Assert.AreEqual(perfect,game.ArmorPierceTimer>0);
            Assert.IsTrue(stone.IsCracked);
            Assert.IsFalse(stone.IsSmashed);
            Assert.Less(game.VelU.y,0);
            Assert.AreEqual(0,game.CrystalsCollected);
            Assert.AreEqual(0,breaks);
            for(int i=0;i<12;i++) game.StepFixed();
            Assert.IsFalse(stone.IsSmashed);
            for(int i=0;i<160 && breaks==0;i++) AutoPlay(game);
            Assert.AreEqual(1,breaks);
            Assert.IsTrue(stone.IsSmashed);
            Assert.IsTrue(stone.IsCracked, "The detached rock must retain its fractures.");
            Assert.Greater(game.VelU.y,0);
            Assert.AreEqual(5,game.CrystalsCollected);
            Assert.AreEqual(10,game.OverdriveGauge);
            for(int i=0;i<200;i++) game.StepFixed();
            Assert.AreEqual(1,cracks);
            Assert.AreEqual(1,breaks);
            game.ResetEndless();
            Assert.IsFalse(stone.IsCracked || stone.IsSmashed);
            Assert.Less(stone.ImpactTime,0);
        }

        [Test]
        public void GapAndDescentDoNotCrackStone()
        {
            var game=Start();
            var stone=PlaceStone(game,370);
            stone.GapCenterX=180;
            while(game.VelU.y>0) game.StepFixed();
            Assert.Greater(game.PosU.y,stone.Y-BrittleRockPlate.ContactOffset);
            stone.GapCenterX=60;
            for(int i=0;i<40;i++) game.StepFixed();
            Assert.Less(game.PosU.y,stone.Y-BrittleRockPlate.ContactOffset);
            Assert.Less(stone.ImpactTime,0);
        }

        [Test]
        public void WingRushBreaksFreshStoneOnFirstContact()
        {
            var game=Start();
            for(int i=0;i<1300 && !game.IsInvincibleRush;i++) AutoPlay(game);
            Assert.Greater(game.JetWingTimer,0);
            var stone=PlaceStone(game,game.PosU.y+140);
            for(int i=0;i<10;i++) game.StepFixed();
            Assert.IsTrue(stone.IsSmashed);
            Assert.IsFalse(stone.IsCracked);
            Assert.Greater(game.VelU.y,0);
        }

        [Test]
        public void NitroBreaksFreshStoneWithoutRefillingBoost()
        {
            var game=Start();
            for(int i=0;i<6000 && !game.CanBoost;i++) AutoPlay(game);
            Assert.IsTrue(game.TryTriggerOverdrive());
            var stone=new BrittleRockPlate { Y=game.PosU.y+120, GapCenterX=0, GapHalfWidth=5 };
            game.RockPlates.Add(stone);
            for(int i=0;i<10;i++) game.StepFixed();
            Assert.IsTrue(stone.IsSmashed);
            Assert.IsFalse(stone.IsCracked);
            Assert.AreEqual(0,game.OverdriveGauge);
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void MovingGapKeepsDamageUntilItsShelfIsRecycled(int side)
        {
            var game=Start();
            var stone=game.RockPlates[1];
            float oldY=stone.Y;
            stone.Moving=true;
            game.StepFixed();
            float oldX=stone.GapCenterX;
            float hitX=oldX+side*(stone.GapHalfWidth+12);
            stone.Hit(hitX,game.ElapsedSec,false);
            for(int i=0;i<24;i++) game.StepFixed();
            Assert.AreNotEqual(oldX,stone.GapCenterX);
            Assert.IsTrue(stone.IsCracked);
            Assert.AreEqual(hitX-oldX,stone.CrackOffset,.001f);
            Assert.AreEqual(hitX,stone.ImpactX,"The first chips must not follow the sliding rock.");
            float secondX=stone.GapCenterX-stone.GapHalfWidth-8;
            stone.Hit(secondX,game.ElapsedSec,false);
            Assert.IsTrue(stone.IsSmashed);
            Assert.AreEqual(secondX,stone.ImpactX);
            Assert.AreEqual(hitX-oldX,stone.CrackOffset,.001f,"The second impact must not move the first fracture.");
            for(int i=0;i<2400 && stone.Y==oldY;i++) AutoPlay(game);
            Assert.Greater(stone.Y,oldY);
            Assert.IsFalse(stone.IsCracked || stone.IsSmashed);
            Assert.AreEqual(0,stone.CrackOffset);
            Assert.Less(stone.ImpactTime,0);
        }

        [Test]
        public void InfiniteStreamRebasesWithoutScoringTwice()
        {
            var game = Start();
            for (int i = 0; i < 120 * 300 && game.PeakMeters < 18000; i++)
            {
                int last = game.PeakMeters;
                AutoPlay(game);
                Assert.AreEqual(RunState.Playing, game.State, "failed at " + last);
                Assert.That(game.PeakMeters - last, Is.InRange(0,2));
                if (i % 120 == 0)
                {
                    Assert.IsTrue(game.InFurnace, "lost furnace at " + game.PeakMeters);
                    Assert.AreEqual(10*BlazePhysicsEngine.CoinsPerTrail,game.Crystals.Count);
                    Assert.AreEqual(4,game.RockPlates.Count);
                    foreach(var gate in game.RockPlates)
                    {
                        if(!gate.HasRivets) continue;
                        Assert.IsFalse(game.IsFork(gate.LeftRivet.y) || gate.Moving);
                        Assert.LessOrEqual(Vector2.Distance(gate.LeftRivet,gate.RightRivet),game.CordLimit);
                        game.GetCorridorBounds(gate.LeftRivet.y,out float left,out _);
                        game.GetCorridorBounds(gate.RightRivet.y,out _,out float right);
                        Assert.Greater(gate.LeftRivet.x-left,BrittleRockPlate.RivetRadius);
                        Assert.Greater(right-gate.RightRivet.x,BrittleRockPlate.RivetRadius);
                    }
                    Assert.IsTrue(game.Crystals.Exists(c => c.PosU.y > game.PosU.y + 800));
                    Assert.IsTrue(game.RockPlates.Exists(g => g.Y > game.PosU.y + 800));
                }
            }
            Assert.GreaterOrEqual(game.PeakMeters, 18000);
            game.ResetEndless();
            Assert.AreEqual(0,game.PeakMeters);
            Assert.AreEqual(0,game.OffsetMeters);
            Assert.AreEqual(0,game.OverdriveGauge);
            Assert.AreEqual(0,game.RocketStack);
        }

        [Test]
        public void DoubleTapRequiresTwoShortReleasesAndNeverConsumesADrag()
        {
            var tap=new BoostTap();
            Vector2 p=new Vector2(150,300);
            tap.Begin(p,0);
            Assert.IsFalse(tap.Sample(p,.06f,true));
            tap.Begin(p,.15f);
            Assert.IsFalse(tap.Sample(p+Vector2.right*66,.19f,false));
            Assert.IsFalse(tap.Sample(p,.21f,true));
            tap.Begin(p,.28f);
            Assert.IsFalse(tap.Sample(p,.34f,true));
            tap.Begin(p,.45f);
            Assert.IsTrue(tap.Sample(p+Vector2.up*2,.53f,true));
            tap.Begin(p,.6f);
            Assert.IsFalse(tap.Sample(p,.65f,true));
            tap.Begin(p,1.1f);
            Assert.IsFalse(tap.Sample(p,1.2f,true));
        }

        [Test]
        public void AStrokeStartingOnTheMeterIsNotABoost()
        {
            var tap=new BoostTap();
            var p=new Vector2(150,62);
            tap.Begin(p,0,true);
            Assert.IsFalse(tap.Sample(p+Vector2.right*75,.12f,true,true));
            tap.Begin(p,.3f,true);
            Assert.IsTrue(tap.Sample(p,.37f,true,true));
        }

#if ENABLE_INPUT_SYSTEM
        [Test]
        public void FastDoubleTapDuringFreeFallBoostsButFastSwipeDoesNot()
        {
            var game=Start();
            for(int i=0;i<50;i++) game.Crystals.Add(new FlameCrystalItem { PosU=game.PosU });
            for(int i=0;i<180 && game.VelU.y>=0;i++) game.StepFixed();
            Assert.Less(game.VelU.y,0);
            Assert.IsTrue(game.CanBoost);

            var host=new GameObject("Nitro input test");
            var screen=InputSystem.AddDevice<Touchscreen>();
            var original=InputSystem.settings;
            var settings=UnityEngine.Object.Instantiate(original);
            try
            {
                // Editor-only updates process touch positions but skip actions.
                settings.SetInternalFeatureFlag("RUN_PLAYER_UPDATES_IN_EDIT_MODE",true);
                InputSystem.settings=settings;
                Gameplay.PrimaryTouchInput.Enable();
                var session=host.AddComponent<Gameplay.ClimbSession>();
                var camera=host.AddComponent<Camera>();
                camera.orthographic=true;
                camera.orthographicSize=6.4f;
                camera.transform.position=Vector3.back*13;
                camera.pixelRect=new Rect(0,0,360,640);
                const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
                var type=session.GetType();
                type.GetField("_engine",flags).SetValue(session,game);
                type.GetField("_mainCam",flags).SetValue(session,camera);
                type.GetField("U",flags).SetValue(session,1f);
                var handle=type.GetMethod("HandlePointerInput",flags);
                var point=new Vector2(180,320);
                void Flick(int id,Vector2 start)
                {
                    InputSystem.QueueStateEvent(screen,new TouchState { touchId=id,phase=TouchPhase.Began,position=start });
                    InputSystem.QueueStateEvent(screen,new TouchState { touchId=id,phase=TouchPhase.Ended,position=point });
                    InputSystem.Update();
                    handle.Invoke(session,null);
                }
                Flick(1,point);
                Flick(2,point-Vector2.right*80);
                Assert.IsTrue(game.ActiveCord.IsActive);
                Flick(3,point);
                Assert.IsFalse(game.IsInvincibleRush);
                Flick(4,point);
                Assert.Greater(game.OverdriveTimer,0);
                Assert.Greater(game.VelU.y,0);
                Assert.AreEqual(0,game.OverdriveGauge);
                Assert.IsFalse(game.ActiveCord.IsActive);
            }
            finally
            {
                Gameplay.PrimaryTouchInput.Disable();
                InputSystem.settings=original;
                UnityEngine.Object.DestroyImmediate(settings);
                InputSystem.RemoveDevice(screen);
                UnityEngine.Object.DestroyImmediate(host);
            }
        }
#endif

        [Test]
        public void NearMissDoesNotMoveCoinOrAwardFuel()
        {
            var game=Start();
            game.Crystals.Clear();
            Vector2 start=game.PosU+new Vector2(26,32);
            var coin=new FlameCrystalItem { PosU=start };
            game.Crystals.Add(coin);
            for(int i=0;i<24;i++) game.StepFixed();
            Assert.Greater(game.PosU.y,start.y);
            Assert.AreEqual(start,coin.PosU);
            Assert.IsFalse(coin.Collected);
            Assert.AreEqual(0,game.CrystalsCollected);
            Assert.AreEqual(0,game.OverdriveGauge);
        }

        [Test]
        public void ContactUsesSpinningRimAndSweepsFastCrossings()
        {
            var body=new CoinContact();
            body.Add(Vector2.zero,6);
            Vector2 edge=new Vector2(16,0);
            Assert.IsTrue(body.Touches(edge,edge,CoinContact.WidthScale(0,0)));
            Assert.IsFalse(body.Touches(edge,edge,CoinContact.WidthScale(200,0)));
            Vector2 glow=new Vector2(20,0);
            Assert.IsFalse(body.Touches(glow,glow,1));
            Assert.IsTrue(body.Touches(Vector2.up*20,Vector2.down*20,1));
        }

        [Test]
        public void RushPullsCoinBeforeAwardingIt()
        {
            var game=Start();
            game.Crystals.Clear();
            for(int i=0;i<50;i++) game.Crystals.Add(new FlameCrystalItem { PosU=game.PosU });
            game.StepFixed();
            Assert.IsTrue(game.TryTriggerOverdrive());
            Vector2 start=game.PosU+new Vector2(100,60);
            var coin=new FlameCrystalItem { PosU=start };
            game.Crystals.Add(coin);
            game.StepFixed();
            Assert.Less(coin.PosU.x,start.x);
            Assert.IsFalse(coin.Collected);
            Assert.AreEqual(50,game.CrystalsCollected);
            for(int i=0;i<12;i++) game.StepFixed();
            Assert.IsTrue(coin.Collected);
            Assert.AreEqual(51,game.CrystalsCollected);
            Assert.AreEqual(0,game.OverdriveGauge);
        }

        [Test]
        public void EachCoinChargesOnceAndExcessDoesNotStack()
        {
            var game=Start();
            int awarded=0;
            game.OnActionEvent+=(evt,pos,count)=>{
                if(evt==RunnerActionEvent.CoinsCollected) awarded+=count;
            };
            // Keep the test independent of the size of the recycled trail pool.
            game.Crystals.Clear();
            for(int i=1;i<=51;i++)
            {
                game.Crystals.Add(new FlameCrystalItem { PosU=game.PosU });
                game.StepFixed();
                Assert.AreEqual(Mathf.Min(100,i*2),game.OverdriveGauge);
                Assert.AreEqual(i>=50,game.CanBoost);
            }
            Assert.AreEqual(51,awarded);
            Assert.IsTrue(game.TryTriggerOverdrive());
            game.Crystals.Add(new FlameCrystalItem { PosU=game.PosU });
            game.StepFixed();
            Assert.AreEqual(52,awarded);
            Assert.AreEqual(0,game.OverdriveGauge);
            Assert.IsFalse(game.TryTriggerOverdrive());
        }

        [Test]
        public void FullMeterStaysLitThroughCordCompression()
        {
            var game=Start();
            for(int i=0;i<50;i++)
                game.Crystals.Add(new FlameCrystalItem { PosU=game.PosU });
            game.StepFixed();
            for(int i=0;i<240 && !game.OnCord;i++) AutoPlay(game);
            Assert.IsTrue(game.OnCord);
            Assert.IsTrue(game.BoostReady);
            Assert.IsFalse(game.TryTriggerOverdrive());
            for(int i=0;i<60 && game.OnCord;i++) game.StepFixed();
            Assert.IsTrue(game.CanBoost);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FullNitroWorksAfterWingsWithoutAnotherCatch(bool falling)
        {
            var game = Start();
            for(int i=0;i<50;i++) game.Crystals.Add(new FlameCrystalItem { PosU=game.PosU });
            for(int i=0;i<120*10 && !game.IsInvincibleRush;i++) AutoPlay(game);
            Assert.Greater(game.JetWingTimer,0);
            Assert.AreEqual(100,game.OverdriveGauge);
            Assert.IsFalse(game.TryTriggerOverdrive());
            for(int i=0;i<360 && game.IsInvincibleRush;i++) game.StepFixed();
            if(falling)
            {
                for(int i=0;i<120 && game.VelU.y>=0;i++) game.StepFixed();
                Assert.Less(game.VelU.y,0);
            }
            else Assert.Greater(game.VelU.y,0);
            Assert.AreEqual(100,game.OverdriveGauge);
            Assert.IsTrue(game.CanBoost);
            Assert.IsTrue(game.TryTriggerOverdrive());
            Assert.AreEqual(game.Consts.overdriveSpeedU,game.VelU.y);
            for(int i=0;i<290;i++) game.StepFixed();
            Assert.AreEqual(0, game.OverdriveGauge);
        }

        [Test]
        public void DeathKeepsApexAndRetryClearsIt()
        {
            var game = Start();
            int impacts=0;
            game.OnActionEvent+=(evt,pos,value)=>{
                if(evt==RunnerActionEvent.LavaImpact) impacts++;
            };
            for(int i=0;i<400;i++)
            {
                if(game.State==RunState.Playing) Assert.Greater(game.FloorClearance,0);
                game.StepFixed();
            }
            Assert.AreEqual(1,impacts);
            Assert.AreEqual(RunState.FellIntoLava,game.State);
            Assert.LessOrEqual(game.FloorClearance,0);
            Assert.IsFalse(game.TryTriggerOverdrive());
            Assert.IsFalse(game.SetOrUpdateCord(Vector2.zero, Vector2.right*100).IsActive);
            Assert.AreEqual(9,game.PeakMeters);
            Assert.AreEqual(842, ClimbRoute.Meters(8689,0));
            Assert.IsFalse(game.RestartCheckpoint());
            game.ResetEndless();
            Assert.AreEqual(0,game.PeakMeters);
            Assert.AreEqual(RunState.Playing,game.State);
            Assert.Greater(game.FloorClearance,0);
        }

        [Test]
        public void WeeklyBoardKeepsItsAppStoreConnectIdentifierAcrossCourseUpdates()
        {
            Assert.AreEqual("com.jzzz.blazerush.height.v12",HeightChallenge.LeaderboardID);
        }

        [Test]
        public void WeeklyBoardPreservesOpeningDayAndResetsAtNineUtc()
        {
            var start = new DateTime(2026,12,28,9,0,0,DateTimeKind.Utc);
            Assert.AreEqual(20261228,HeightChallenge.WeekOf(start.Date));
            Assert.AreEqual(20261228,HeightChallenge.WeekOf(start));
            Assert.AreEqual(20261228,HeightChallenge.WeekOf(start.AddDays(7).AddSeconds(-1)));
            Assert.AreEqual(20270104,HeightChallenge.WeekOf(start.AddDays(7)));
            Assert.AreEqual(20270111,HeightChallenge.WeekOf(start.AddDays(14)));
        }

        [Test]
        public void WeeklyBestRejectsOldAndDuplicateRuns()
        {
            var records = new HeightRecords();
            int sun = HeightChallenge.WeekOf(new DateTime(2027,1,3));
            int mon = HeightChallenge.WeekOf(new DateTime(2027,1,4,9,0,0,DateTimeKind.Utc));
            Assert.AreEqual(20261228,sun);
            records.Record(sun,sun,873);
            records.Record(sun,sun,842);
            records.Record(sun,sun,873);
            Assert.AreEqual(873,records.weekly);
            records.Record(sun,mon,900);
            Assert.AreEqual(0,records.weekly);
            Assert.AreEqual(900,records.best);
        }

        [Test]
        public void GameCenterKeepsPendingScoresWithTheirPlayerAcrossRestarts()
        {
            const int week = 20261228;
            var records = new HeightRecords();
            records.Record(week,week,250);
            records.SelectPlayer("A");
            Assert.AreEqual(250,records.PendingScore);
            records.ConfirmScore(250,0); // GameKit may not yet return the submitted entry.
            Assert.AreEqual(0,records.PendingScore);
            records.Record(week,week,310);
            records.SelectPlayer("B");
            Assert.AreEqual(0,records.weekly);
            Assert.AreEqual(0,records.confirmed);
            records.ConfirmScore(0,275);
            records = JsonUtility.FromJson<HeightRecords>(JsonUtility.ToJson(records));
            records.SelectPlayer("A");
            Assert.AreEqual(310,records.PendingScore);
            Assert.AreEqual(250,records.confirmed);
            records.SelectPlayer("");
            Assert.AreEqual(0,records.weekly);
            records.Record(week,week,90);
            records.SelectPlayer("B");
            Assert.AreEqual(275,records.weekly);
            Assert.AreEqual(0,records.PendingScore);
            records.Refresh(20270104);
            records.SelectPlayer("A");
            Assert.AreEqual(0,records.weekly);
            Assert.AreEqual(0,records.confirmed);
            Assert.AreEqual(310,records.best);
        }

        [Test]
        public void GameCenterResponseDoesNotLoseANewerRun()
        {
            var records = new HeightRecords();
            records.SelectPlayer("A");
            records.Record(20261228,20261228,320);
            records.ConfirmScore(210,180);
            Assert.AreEqual(320,records.PendingScore);
            records.ConfirmScore(320,400);
            Assert.AreEqual(400,records.best);
            Assert.AreEqual(400,records.weekly);
            Assert.AreEqual(0,records.PendingScore);
        }

        [Test]
        public void AllAdventureStagesHaveAReachableSummit()
        {
            var config = ConfigLoader.Load();
            Assert.AreEqual(24,config.levels.Count);
            foreach(var level in config.levels)
            {
                var game = new BlazePhysicsEngine(config.physicsConstants);
                game.ResetForLevel(level);
                for (int i=0; i<120*120 && game.State==RunState.Playing; i++) AutoPlay(game);
                Assert.AreEqual(RunState.StageCleared, game.State, "stage "+level.id+" at "+game.PeakMeters);
                Assert.AreEqual(0, game.OffsetMeters);
            }
        }

        [Test]
        public void CheckpointIsAdventureOnly()
        {
            var config=ConfigLoader.Load();
            var game=new BlazePhysicsEngine(config.physicsConstants);
            game.ResetForLevel(config.levels[8]);
            for(int i=0;i<120*80 && !game.CheckpointReached;i++) AutoPlay(game);
            for(int i=0;i<120*10;i++) game.StepFixed();
            Assert.IsTrue(game.RestartCheckpoint());
            Assert.AreEqual(game.Level.midCheckpointY,game.PosU.y);
            game.ResetEndless();
            Assert.IsFalse(game.CheckpointReached);
        }

        [TestCase(0,180,120)]
        [TestCase(50,180,130)]
        [TestCase(100,180,140)]
        [TestCase(200,180,150)]
        [TestCase(300,165,160)]
        [TestCase(550,165,175)]
        [TestCase(800,150,190)]
        [TestCase(1200,150,205)]
        [TestCase(1600,140,220)]
        [TestCase(1675,140,220)]
        [TestCase(1750,140,220)]
        [TestCase(2075,140,245)]
        [TestCase(2400,130,270)]
        [TestCase(2800,130,290)]
        [TestCase(3200,130,310)]
        [TestCase(4000,130,325)]
        [TestCase(4800,130,340)]
        [TestCase(6400,130,360)]
        [TestCase(8000,130,380)]
        [TestCase(16000,130,380)]
        public void BandLimits(int height, int length, int speed)
        {
            Assert.AreEqual(length, ClimbRoute.CordLimit(height));
            Assert.AreEqual(speed, ClimbRoute.ChaseSpeed(height), .001f);
        }

        [Test]
        public void OpeningAllowsLongOrdinaryCatchesToReachFirstGoal()
        {
            var game=Start();
            for(int i=0;i<120*16 && game.PeakMeters<100;i++)
            {
                if(game.VelU.y<0 && !game.ActiveCord.IsActive)
                {
                    var center=game.PosU+new Vector2(16,-140);
                    game.SetOrUpdateCord(center-Vector2.right*90,center+Vector2.right*90);
                }
                game.StepFixed();
                Assert.AreEqual(0,game.MaxComboInRun);
                Assert.IsFalse(game.Vortex.Active);
            }
            Assert.AreEqual(RunState.Playing,game.State);
            Assert.GreaterOrEqual(game.PeakMeters,100);
        }

        [Test]
        public void IntroductoryPickupsAndFirstWindHaveSpaceBeforeTheNextGate()
        {
            var game=Start();
            int checkedGates=0;
            for(int i=0;i<120*45 && game.PeakMeters<1900;i++)
            {
                AutoPlay(game);
                foreach(var gate in game.RockPlates)
                {
                    int m=ClimbRoute.Meters(gate.Y,game.OffsetMeters);
                    if(m<650 || m>1750 || m%100!=50) continue;
                    int bit=1<<((m-650)/100);
                    if((checkedGates&bit)!=0) continue;
                    checkedGates|=bit;
                    if(m==650 || m==950 || m==1650 || m==1750)
                        Assert.IsTrue(gate.IsSmashed,"Crowded introduction at "+m);
                    if(m==850 || m==1150 || m==1550)
                        Assert.IsFalse(gate.IsSmashed,"Missing obstacle at "+m);
                }
            }
            Assert.AreEqual((1<<12)-1,checkedGates);
        }

        [Test]
        public void RegionCurrentsAndCoinTrailsSurviveOriginShifts()
        {
            float Wind(int m,int offset=0) => ClimbRoute.Wind(ClimbRoute.StartY+10*(m-offset),offset);
            Assert.AreEqual(280,Wind(1600));
            Assert.AreEqual(-280,Wind(1675));
            Assert.AreEqual(0,Wind(1750));
            Assert.AreEqual(280,Wind(2400));
            Assert.AreEqual(-280,Wind(2475));
            Assert.AreEqual(350,Wind(3259));
            Assert.AreEqual(0,Wind(3260));
            Assert.AreEqual(-350,Wind(3290));
            Assert.AreEqual(300,Wind(6400));
            Assert.AreEqual(-300,Wind(6450));
            Assert.AreEqual(300,Wind(6500));
            Assert.AreEqual(-300,Wind(7200));
            for(int m=6400;m<=7350;m++)
                Assert.AreEqual(Wind(m),Wind(m,3200));
            var game=Start();
            int forks=0;
            for(int i=0;i<120*165 && game.PeakMeters<9000;i++)
            {
                AutoPlay(game);
                int fork=1825+800*forks;
                if(game.PeakMeters<fork-80) continue;
                bool right=forks<2 || forks%2==1;
                int count=0, approach=0;
                foreach(var coin in game.Crystals)
                {
                    int m=ClimbRoute.Meters(coin.PosU.y,game.OffsetMeters);
                    if(m>=fork-35 && m<fork-15)
                    {
                        game.GetCorridorBounds(coin.PosU.y,out float l,out float r);
                        Assert.AreEqual(right,coin.PosU.x>(l+r)*.5f,"Approach at "+m);
                        approach++;
                    }
                    if(m<fork || m>=fork+110) continue;
                    Assert.IsTrue(right?coin.PosU.x>222:coin.PosU.x<178,"Coin at "+m);
                    count++;
                }
                Assert.AreEqual(5,approach,"Approach to "+fork);
                Assert.AreEqual(15,count,"Fork at "+fork);
                forks++;
            }
            Assert.GreaterOrEqual(forks,9);
        }

        [Test]
        public void LavaPaceRisesGraduallyThroughEveryBand()
        {
            float previous = ClimbRoute.ChaseSpeed(0);
            for (int m = 1; m <= 8001; m++)
            {
                float speed = ClimbRoute.ChaseSpeed(m);
                float maxChange = m<=100 ? .201f : m<=300 ? .101f : .077f;
                Assert.That(speed - previous, Is.InRange(0f, maxChange), "Height " + m);
                previous = speed;
            }
        }
    }
}
