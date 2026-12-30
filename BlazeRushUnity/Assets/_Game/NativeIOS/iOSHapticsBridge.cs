using System.Runtime.InteropServices;
using UnityEngine;

namespace BlazeRush.NativeIOS
{
    public enum HapticPreset
    {
        CordTensionTick = 0,
        GoodBounce = 1,
        PerfectArmorSmash = 2,
        JetWingRoar = 3,
        GuardianHeartbeat = 4,
        CordCompression = 5
    }

    /// <summary>
    /// Native haptic presets for iOS and Android.
    /// </summary>
    public static class iOSHapticsBridge
    {
        public static bool HapticsEnabled = true;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void _BlazePrepareHaptics();

        [DllImport("__Internal")]
        private static extern void _BlazePlayHapticPreset(int presetId);
#endif

        public static void Prepare()
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (HapticsEnabled) _BlazePrepareHaptics();
#endif
        }

        public static void Play(HapticPreset preset)
        {
            if (!HapticsEnabled) return;

#if UNITY_IOS && !UNITY_EDITOR
            // Calls native Plugins/iOS/HapticsBridge.mm when built to Xcode,
            // or falls back to Handheld.Vibrate if native plugin isn't linked yet.
            try
            {
                _BlazePlayHapticPreset((int)preset);
            }
            catch
            {
                if (preset == HapticPreset.PerfectArmorSmash || preset == HapticPreset.JetWingRoar)
                    Handheld.Vibrate();
            }
#elif UNITY_ANDROID && !UNITY_EDITOR
            AndroidPlatform.Feedback(preset == HapticPreset.PerfectArmorSmash || preset == HapticPreset.JetWingRoar);
#endif
        }
    }
}
