using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    public class KaneRunnerView : MonoBehaviour
    {
        [Header("External Humanoid 3D FBX Slot (Optional)")]
        public GameObject humanoidModelPrefab;
        public Animator characterAnimator;

        private static readonly int HashIsFalling = Animator.StringToHash("IsFalling");
        private static readonly int HashSpeedY = Animator.StringToHash("SpeedY");
        private static readonly int HashFlipGood = Animator.StringToHash("FlipGood");
        private static readonly int HashSpinPerfect = Animator.StringToHash("SpinPerfect");
        private static readonly int HashWallKick = Animator.StringToHash("WallKick");
        private static readonly int HashIsJetWing = Animator.StringToHash("IsJetWing");

        private GameObject model;
        private FireSwallowMotion motion;
        private Animator originalAnimator;
        public RunnerId Current { get; private set; }

        public void InitializeView()
        {
            if (!model) SelectRunner(HeightRecords.DefaultRunner);
        }

        public void SelectRunner(RunnerId runner)
        {
            string prefabName;
            switch (runner)
            {
                case RunnerId.Dongdong: prefabName="DongdongCloudHopper"; break;
                case RunnerId.Saku: prefabName="SakuMoonCrow"; break;
                case RunnerId.Mio: prefabName="MioEchoBat"; break;
                default: runner=RunnerId.Kane; prefabName="KaneFireSwallow"; break;
            }
            if (model && runner == Current) return;
            if (!model) originalAnimator = characterAnimator;

            var prefab = Resources.Load<GameObject>(prefabName);
            if (!prefab && runner != RunnerId.Kane)
            {
                SelectRunner(RunnerId.Kane);
                return;
            }
            bool external = runner == RunnerId.Kane && humanoidModelPrefab && humanoidModelPrefab != prefab;
            if (model)
            {
                model.SetActive(false);
                if (Application.isPlaying) Destroy(model);
                else DestroyImmediate(model);
            }

            Current = runner;
            model = Instantiate(external ? humanoidModelPrefab : prefab, transform, false);
            model.transform.localPosition = Vector3.zero;
            characterAnimator = runner == RunnerId.Kane ? originalAnimator : null;
            if (external && !characterAnimator) characterAnimator = model.GetComponentInChildren<Animator>();
            motion = external ? null : new FireSwallowMotion(model.GetComponent<SkinnedMeshRenderer>(), runner);
        }

        // The bundled skins have one renderer on the root. External FBX rigs
        // keep their original layers and use the main camera as before.
        internal GameObject PreviewModel => motion != null ? model : null;

        public void Preview(Vector3 worldPos, float dt)
        {
            transform.position = worldPos;
            motion?.Preview(dt);
        }

        public static Material CreateSafeLitMaterial(Color albedo, float metallic = 0.1f, float smoothness = 0.45f, Color? emission = null)
        {
            // The rig is created after loading. Reference a packaged shader instead of
            // a primitive's default material, whose shader may be stripped on iOS.
            var shader = Resources.Load<Shader>("KaneLit");
            if (!shader || !shader.isSupported)
            {
                Debug.LogError("KaneLit unavailable on " + SystemInfo.graphicsDeviceType + ". Using flat colors.");
                return new Material(Shader.Find("Sprites/Default")) { color = albedo };
            }

            var material = new Material(shader) { color = albedo };
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            material.SetColor("_EmissionColor", emission ?? Color.black);
            return material;
        }

        public void TriggerAction(RunnerActionEvent evt)
        {
            if (characterAnimator != null)
            {
                switch (evt)
                {
                    case RunnerActionEvent.BounceGood: characterAnimator.SetTrigger(HashFlipGood); break;
                    case RunnerActionEvent.BouncePerfect: characterAnimator.SetTrigger(HashSpinPerfect); break;
                    case RunnerActionEvent.WallKickLeft:
                    case RunnerActionEvent.WallRunEnded:
                    case RunnerActionEvent.WallKickRight: characterAnimator.SetTrigger(HashWallKick); break;
                }
            }

            motion?.Trigger(evt);
        }

        public void ResetPose() => motion?.Reset();
        public void CaptureCoinBody(CoinContact body) => motion?.CaptureCoinBody(body, transform);

        public void SyncFrame(Vector3 worldPos, Vector2 velU, bool isArmorPiercing, bool isInvincibleRush, float dt,
            bool showcase = false, bool onCord = false, float load = 0, int wallInward = 0, float wallDistance = 0,
            int jetInward = 0, GravityVortex vortex = null)
        {
            transform.position = worldPos;

            if (characterAnimator != null)
            {
                characterAnimator.SetBool(HashIsFalling, velU.y < 0f);
                characterAnimator.SetFloat(HashSpeedY, velU.y);
                characterAnimator.SetBool(HashIsJetWing, isInvincibleRush);
            }

            motion?.Sample(velU, isArmorPiercing, isInvincibleRush, dt, showcase, onCord, load,wallInward,wallDistance,jetInward,vortex);
        }
    }
}
