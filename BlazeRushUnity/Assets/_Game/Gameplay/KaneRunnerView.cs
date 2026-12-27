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

        private Transform _visualRoot;
        private FireSwallowMotion motion;

        public void InitializeView()
        {
            if (_visualRoot != null) return;

            GameObject rootObj = new GameObject("Kane_3D_Root");
            _visualRoot = rootObj.transform;
            _visualRoot.SetParent(transform, false);

            var prefab = Resources.Load<GameObject>("KaneFireSwallow");
            if (humanoidModelPrefab != null && humanoidModelPrefab != prefab)
            {
                GameObject inst = Instantiate(humanoidModelPrefab, _visualRoot);
                inst.transform.localPosition = Vector3.zero;
                if (characterAnimator == null)
                    characterAnimator = inst.GetComponentInChildren<Animator>();
            }
            else
            {
                var model = Instantiate(prefab, _visualRoot, false);
                motion = new FireSwallowMotion(model.GetComponent<SkinnedMeshRenderer>());
            }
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
                    case RunnerActionEvent.WallKickRight: characterAnimator.SetTrigger(HashWallKick); break;
                }
            }

            motion?.Trigger(evt);
        }

        public void ResetPose() => motion?.Reset();
        public void CaptureCoinBody(CoinContact body) => motion?.CaptureCoinBody(body, transform);

        public void SyncFrame(Vector3 worldPos, Vector2 velU, bool isArmorPiercing, bool isInvincibleRush, float dt, bool showcase = false, bool onCord = false, float load = 0)
        {
            transform.position = worldPos;

            if (characterAnimator != null)
            {
                characterAnimator.SetBool(HashIsFalling, velU.y < 0f);
                characterAnimator.SetFloat(HashSpeedY, velU.y);
                characterAnimator.SetBool(HashIsJetWing, isInvincibleRush);
            }

            motion?.Sample(velU, isArmorPiercing, isInvincibleRush, dt, showcase, onCord, load);
        }
    }
}
