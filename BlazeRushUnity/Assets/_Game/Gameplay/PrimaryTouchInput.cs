#if ENABLE_INPUT_SYSTEM
using UnityEngine;
using UnityEngine.InputSystem;

namespace BlazeRush.Gameplay
{
    public static class PrimaryTouchInput
    {
        // Input System 1.8 button snapshots miss a press and release in one
        // update. An action records both edges even when the finger is up.
        static readonly InputAction Press = new InputAction(type: InputActionType.Button,
            binding: "<Touchscreen>/primaryTouch/press");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Enable() => Press.Enable();
        public static void Disable() => Press.Disable();

        public static bool Pressed => Press.WasPressedThisFrame();
        public static bool Released => Press.WasReleasedThisFrame();
    }
}
#endif
