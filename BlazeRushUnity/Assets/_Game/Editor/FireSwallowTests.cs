using BlazeRush.Core;
using BlazeRush.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class FireSwallowTests
    {
        [TestCase(RunnerActionEvent.BrittleRockBlocked)]
        [TestCase(RunnerActionEvent.BrittleRockSmashed)]
        [TestCase(RunnerActionEvent.BoulderHit)]
        [TestCase(RunnerActionEvent.BoulderSmashed)]
        [TestCase(RunnerActionEvent.HammerHit)]
        [TestCase(RunnerActionEvent.HammerSmashed)]
        [TestCase(RunnerActionEvent.CrystalHit)]
        [TestCase(RunnerActionEvent.CrystalShattered)]
        public void SakuSweepsBladeAcrossObstacleAndRecovers(RunnerActionEvent impact)
        {
            var host=new GameObject("Moon Crow cut");
            try
            {
                var view=host.AddComponent<KaneRunnerView>();
                view.SelectRunner(RunnerId.Saku);
                var skin=host.GetComponentInChildren<SkinnedMeshRenderer>();
                var hand=System.Array.Find(skin.bones,b=>b.name=="HandR");
                void Frame(float dt)=>view.SyncFrame(Vector3.zero,Vector2.up*810,false,false,dt);
                Frame(.02f);
                var rest=hand.localRotation;
                view.TriggerAction(impact);
                Frame(.05f);
                Assert.Greater(view.Slash.fade,.9f);
                Assert.Less(view.Slash.radius.x,0);
                var start=hand.rotation;
                Frame(0);
                Assert.AreEqual(start,hand.rotation);
                Frame(.055f);
                Assert.Greater(view.Slash.radius.x,0);
                Assert.Greater(Quaternion.Angle(start,hand.rotation),90);
                Frame(.4f);
                Assert.Zero(view.Slash.fade);
                Assert.Less(Quaternion.Angle(rest,hand.localRotation),.1f);
                view.TriggerAction(impact);
                Frame(.06f);
                Assert.Greater(view.Slash.fade,0);
                view.ResetPose();
                Assert.Zero(view.Slash.fade);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void BladeIgnoresWarningsAndDoesNotFollowRunnerSwitch()
        {
            var host=new GameObject("Moon Crow warnings");
            try
            {
                var view=host.AddComponent<KaneRunnerView>();
                void Check(RunnerActionEvent action)
                {
                    view.TriggerAction(action);
                    view.SyncFrame(Vector3.zero,Vector2.up*810,false,false,.06f);
                    Assert.Zero(view.Slash.fade);
                }
                view.SelectRunner(RunnerId.Saku);
                Check(RunnerActionEvent.BoulderWarning);
                Check(RunnerActionEvent.HammerWallImpact);
                Check(RunnerActionEvent.CrystalBurst);
                Check(RunnerActionEvent.BouncePerfect);
                view.SelectRunner(RunnerId.Mio);
                Check(RunnerActionEvent.BrittleRockSmashed);
                Check(RunnerActionEvent.BoulderHit);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void AkariLanternFollowsPerfectStepsWithoutCountingNitro()
        {
            var host=new GameObject("Lantern");
            try
            {
                var view=host.AddComponent<KaneRunnerView>();
                view.SelectRunner(RunnerId.Akari);
                var bones=host.GetComponentInChildren<SkinnedMeshRenderer>().bones;
                Transform Joint(string name)=>System.Array.Find(bones,b=>b.name==name);
                void Check(int n)
                {
                    for(int i=0;i<3;i++) Assert.AreEqual(i<n,Joint("Lamp"+i).localScale.x>.9f);
                }
                void Frame(int combo,bool jet=false,bool nitro=false) =>
                    view.SyncFrame(Vector3.zero,Vector2.up*100, false, jet||nitro,.25f,rocketStack:combo,jetWing:jet);
                view.Preview(Vector3.zero,1);
                Check(3);
                Frame(0); Check(0);
                Frame(1); Check(1);
                Frame(2,false,true); Check(2);
                Assert.Less(Joint("WingL").localScale.x,.01f);
                Frame(0,true); Check(3);
                Assert.Greater(Joint("WingL").localScale.x,.98f);
                view.ResetPose();
                Check(0);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [TestCase(RunnerId.Kane)]
        [TestCase(RunnerId.Mio)]
        [TestCase(RunnerId.Saku)]
        [TestCase(RunnerId.Dongdong)]
        [TestCase(RunnerId.Akari)]
        public void OpeningPoseDoesNotLiftTheBodyAfterTheApex(RunnerId id)
        {
            var host=new GameObject("Opening fall");
            try
            {
                var view=host.AddComponent<KaneRunnerView>();
                view.SelectRunner(id);
                var hips=host.GetComponentInChildren<SkinnedMeshRenderer>().rootBone;
                var game=new BlazePhysicsEngine(new Configs.PhysicsConstants());
                game.ResetEndless();
                // Hold the root fixed to isolate the pose from the camera and gravity.
                void Step()
                {
                    game.StepFixed();
                    view.SyncFrame(Vector3.zero,game.VelU,false,false,BlazePhysicsEngine.FIXED_DT);
                }
                while(game.VelU.y>0) Step();
                float apex=hips.localPosition.y;
                for(int i=0;i<48;i++)
                {
                    Step();
                    Assert.LessOrEqual(hips.localPosition.y,apex+.02f);
                }
                Assert.AreEqual(.45f,hips.localPosition.y,.01f);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void SakuClosesHandAfterPreviewAndCanSwitchBack()
        {
            var host=new GameObject("Moon Crow test");
            try
            {
                var view=host.AddComponent<KaneRunnerView>();
                view.SelectRunner(RunnerId.Saku);
                var skin=host.GetComponentInChildren<SkinnedMeshRenderer>();
                var fingers=System.Array.Find(skin.bones,b=>b.name=="SealFingers");
                var sash=System.Array.Find(skin.bones,b=>b.name=="Scarf0_0");
                Assert.AreEqual("Hips",sash.parent.name);
                var closed=fingers.localRotation;
                view.Preview(Vector3.zero,1.35f);
                Assert.Greater(Quaternion.Angle(closed,fingers.localRotation),60);
                view.SyncFrame(Vector3.zero,Vector2.up*810,false,false,1f/60);
                Assert.Less(Quaternion.Angle(closed,fingers.localRotation),.01f);
                view.SelectRunner(RunnerId.Mio);
                view.SelectRunner((RunnerId)999);
                Assert.AreEqual(RunnerId.Kane,view.Current);
                Assert.AreEqual(1,host.GetComponentsInChildren<SkinnedMeshRenderer>().Length);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void HopperEarsAndTailMoveAndPerfectPuffsReset()
        {
            var host=new GameObject("Cloud Hopper test");
            try
            {
                var view=host.AddComponent<KaneRunnerView>();
                view.SelectRunner(RunnerId.Dongdong);
                var bones=host.GetComponentInChildren<SkinnedMeshRenderer>().bones;
                Transform Joint(string name) => System.Array.Find(bones,b=>b.name==name);
                var tip=Joint("TailTip");
                Assert.AreEqual("Tail",tip.parent.name);
                view.Preview(Vector3.zero,1.3f);
                var curl=tip.localRotation;
                Assert.Greater(Quaternion.Angle(Joint("EarL").localRotation,Joint("EarR").localRotation),5);
                void Step() => view.SyncFrame(Vector3.zero,Vector2.up*810,false,false,1f/60);
                Step();
                Assert.Greater(Quaternion.Angle(curl,tip.localRotation),5);
                view.TriggerAction(RunnerActionEvent.BouncePerfect);
                for(int i=0;i<6;i++) Step();
                Assert.Greater(Joint("PuffL").localScale.x,.9f);
                view.ResetPose();
                Step();
                Assert.Less(Joint("PuffL").localScale.x,.01f);
                Assert.Less(Joint("PuffR").localScale.x,.01f);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [TestCase("AkariGoldfishLantern","GoldfishLanternFace")]
        [TestCase("DongdongCloudHopper","CloudHopperFace")]
        [TestCase("SakuMoonCrow","MoonCrowFace")]
        [TestCase("MioEchoBat","EchoBatFace")]
        [TestCase("KaneFireSwallow","FireSwallowFace")]
        public void PortraitLayerAndFaceMapAreBundled(string model,string face)
        {
            Assert.GreaterOrEqual(LayerMask.NameToLayer("RunnerPreview"),8);
            var skin=Resources.Load<GameObject>(model).GetComponent<SkinnedMeshRenderer>();
            var texture=(Texture2D)skin.sharedMaterial.GetTexture("_FaceMap");
            Assert.IsNotNull(texture);
            Assert.AreEqual(face,texture.name);
            Assert.Greater(texture.mipmapCount,1);
            var uv=new System.Collections.Generic.List<Vector3>();
            skin.sharedMesh.GetUVs(0,uv);
            Assert.AreEqual(skin.sharedMesh.vertexCount,uv.Count);
            Assert.IsTrue(uv.Exists(p=>p.z>.99f));
            var weights=skin.sharedMesh.boneWeights;
            var bones=skin.bones;
            for(int i=0;i<uv.Count;i++)
            {
                if(uv[i].z<=0) continue;
                Assert.AreEqual("Head",bones[weights[i].boneIndex0].name);
                Assert.That(uv[i].x,Is.InRange(0f,1f));
                Assert.That(uv[i].y,Is.InRange(0f,1f));
            }
        }

        [TestCase(RunnerId.Kane)]
        [TestCase(RunnerId.Mio)]
        [TestCase(RunnerId.Saku)]
        [TestCase(RunnerId.Dongdong)]
        [TestCase(RunnerId.Akari)]
        public void CoinContactFollowsTheVisiblePose(RunnerId id)
        {
            var host=new GameObject("Kane contact test");
            try
            {
                host.transform.localScale=Vector3.one*1.374f;
                var view=host.AddComponent<KaneRunnerView>();
                view.SelectRunner(id);
                var body=new CoinContact();
                var bones=host.GetComponentInChildren<SkinnedMeshRenderer>().bones;
                var head=System.Array.Find(bones,b=>b.name=="Head");
                var hand=System.Array.Find(bones,b=>b.name=="HandL");
                Vector3 root=new Vector3(-1,10,0);
                Vector2 Offset(Transform joint) => (joint.position-root)*Configs.ConfigLoader.WORLD_TO_U;
                view.SyncFrame(root,Vector2.down*400,false,false,1f/60);
                view.CaptureCoinBody(body);
                Vector2 above=Offset(head),side=Offset(hand);
                Assert.IsTrue(body.Touches(above,above,1));
                Assert.IsTrue(body.Touches(side,side,1));
                Vector2 miss=new Vector2(32,0);
                Assert.IsFalse(body.Touches(miss,miss,1));
                view.TriggerAction(RunnerActionEvent.BounceGood);
                for(int i=0;i<16;i++) view.SyncFrame(root,Vector2.up*810,false,false,1f/60);
                view.CaptureCoinBody(body);
                Assert.IsFalse(body.Touches(above,above,1));
                Assert.IsTrue(body.Touches(Offset(head),Offset(head),1));
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void NewAndLegacySavesWithoutRunnerStartWithMio()
        {
            var records = new HeightRecords();
            Assert.AreEqual(RunnerId.Mio,records.runner);
            JsonUtility.FromJsonOverwrite("{\"best\":82,\"opened\":5}",records);
            Assert.AreEqual(RunnerId.Mio,records.runner);
            var host = new GameObject("Default runner");
            try
            {
                var view = host.AddComponent<KaneRunnerView>();
                view.InitializeView();
                Assert.AreEqual(RunnerId.Mio,view.Current);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [TestCase(RunnerId.Kane)]
        [TestCase(RunnerId.Mio)]
        [TestCase(RunnerId.Saku)]
        [TestCase(RunnerId.Dongdong)]
        [TestCase(RunnerId.Akari)]
        public void RunnerChoiceSurvivesSaveAndWeekChange(RunnerId id)
        {
            var records = new HeightRecords { best=82, opened=5, runner=id };
            var loaded = new HeightRecords();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(records),loaded);
            loaded.Refresh(987);
            Assert.AreEqual(id,loaded.runner);
            Assert.AreEqual(82,loaded.best);
            Assert.AreEqual(5,loaded.opened);
        }

        [TestCase(RunnerId.Kane)]
        [TestCase(RunnerId.Mio)]
        [TestCase(RunnerId.Saku)]
        [TestCase(RunnerId.Dongdong)]
        [TestCase(RunnerId.Akari)]
        public void BundledRigCanDeployAndResetWithoutMovingPhysicsRoot(RunnerId id)
        {
            var host = new GameObject("Kane test");
            try
            {
                var view = host.AddComponent<KaneRunnerView>();
                view.humanoidModelPrefab = Resources.Load<GameObject>("KaneFireSwallow");
                Assert.IsNotNull(view.humanoidModelPrefab);
                view.SelectRunner(RunnerId.Mio);
                view.SelectRunner(RunnerId.Kane);
                view.SelectRunner(id);
                view.InitializeView();
                view.Preview(Vector3.zero,.25f);
                var skins = host.GetComponentsInChildren<SkinnedMeshRenderer>();
                Assert.AreEqual(1, skins.Length);
                var skin = skins[0];
                Assert.AreEqual(id == RunnerId.Akari ? "GoldfishLantern" : id == RunnerId.Dongdong ? "CloudHopper" :
                    id == RunnerId.Saku ? "MoonCrow" : id == RunnerId.Mio ? "EchoBat" : "FireSwallow",skin.sharedMesh.name);
                Assert.AreEqual("BlazeRush/FireSwallow", skin.sharedMaterial.shader.name);
                Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(skin.sharedMaterial.shader));
                Assert.AreEqual(skin.bones.Length, skin.sharedMesh.bindposes.Length);
                var wing = System.Array.Find(skin.bones, b => b.name == "WingL");
                Vector3 pos = new Vector3(1, 16, 0);
                void Frame(float dt, bool rush) => view.SyncFrame(pos, Vector2.up*810, false, rush, dt, jetWing:rush);
                Frame(.016f, false);
                var launch = skin.rootBone.localRotation;
                Assert.Less(wing.localScale.x,.01f);
                view.TriggerAction(RunnerActionEvent.BounceGood);
                for(int i=0; i<16; i++) Frame(1f/60, false);
                var tuck = skin.rootBone.localRotation;
                Assert.Greater(Quaternion.Angle(launch,tuck),130);
                Frame(0,false);
                Assert.AreEqual(tuck,skin.rootBone.localRotation);
                view.TriggerAction(RunnerActionEvent.JetWingTriggered);
                for(int i=0; i<15; i++) Frame(1f/60, true);
                Assert.Greater(wing.localScale.x,.98f);
                view.ResetPose();
                Frame(.016f,false);
                Assert.Less(wing.localScale.x,.01f);
                Assert.Less(Quaternion.Angle(launch,skin.rootBone.localRotation),.02f);
                Assert.AreEqual(pos,host.transform.position);
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}
