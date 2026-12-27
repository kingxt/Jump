using BlazeRush.Core;
using BlazeRush.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class FireSwallowTests
    {
        [Test]
        public void BundledRigCanDeployAndResetWithoutMovingPhysicsRoot()
        {
            var host = new GameObject("Kane test");
            try
            {
                var view = host.AddComponent<KaneRunnerView>();
                view.humanoidModelPrefab = Resources.Load<GameObject>("KaneFireSwallow");
                Assert.IsNotNull(view.humanoidModelPrefab);
                view.InitializeView();
                view.InitializeView();
                var skins = host.GetComponentsInChildren<SkinnedMeshRenderer>();
                Assert.AreEqual(1, skins.Length);
                var skin = skins[0];
                Assert.AreEqual("BlazeRush/FireSwallow", skin.sharedMaterial.shader.name);
                Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(skin.sharedMaterial.shader));
                Assert.AreEqual(skin.bones.Length, skin.sharedMesh.bindposes.Length);
                var wing = System.Array.Find(skin.bones, b => b.name == "WingL");
                Vector3 pos = new Vector3(1, 16, 0);
                void Frame(float dt, bool rush) => view.SyncFrame(pos, Vector2.up*810, false, rush, dt);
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
