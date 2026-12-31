#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BlazeRush
{
    internal static class AndroidPlatform
    {
#if ENABLE_INPUT_SYSTEM
        // Input System alone doesn't send pointer events to IMGUI. Use the
        // primary touch for both drawing and buttons, in the same pixel space.
        private static int consumedFrame = -1;

        public static bool ButtonTouch(Rect rect, bool release)
        {
            if (Event.current.type != EventType.Repaint || consumedFrame == Time.frameCount)
                return false;
            var touch = Touchscreen.current?.primaryTouch;
            if (touch == null || touch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled)
                return false;
            if (release ? !Gameplay.PrimaryTouchInput.Released : !touch.press.isPressed)
                return false;

            var start = touch.startPosition.ReadValue();
            var end = touch.position.ReadValue();
            start.y = Screen.height - start.y;
            end.y = Screen.height - end.y;
            if (!rect.Contains(start) || !rect.Contains(end)) return false;
            if (release) consumedFrame = Time.frameCount;
            return true;
        }
#endif

        private static AndroidJavaObject Activity
        {
            get
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                return player.GetStatic<AndroidJavaObject>("currentActivity");
            }
        }

        private static readonly AndroidJavaClass Bridge = new AndroidJavaClass("com.jzzz.blazerush.BlazeAndroid");

        public static void BindSession(string name) => Bridge.CallStatic("bindSession", name);

        public static bool Share(string message, string title, string path)
        {
            using var activity = Activity;
            return activity != null && Bridge.CallStatic<bool>("share", activity, message, title, path ?? "");
        }

        public static void Feedback(bool strong)
        {
            using var activity = Activity;
            if (activity != null) Bridge.CallStatic("feedback", activity, strong);
        }

        public static void Background()
        {
            using var activity = Activity;
            activity?.Call<bool>("moveTaskToBack", true);
        }
    }
}
#endif
