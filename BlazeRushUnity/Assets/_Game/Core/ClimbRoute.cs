using UnityEngine;

namespace BlazeRush.Core
{
    // All distances inside the simulation are in u. An 800 m cycle is exactly 8000 u.
    public static class ClimbRoute
    {
        public const int Version = 3;
        public const int StartY = 260;
        public const int CycleU = 8000;
        public static int Band(int meters) =>
            meters < 300 ? 0 : meters < 800 ? 1 : meters < 1600 ? 2 : meters < 2400 ? 3 : 4;
        public static int CordLimit(int meters) => 180 - 15 * Mathf.Min(2, Band(meters))
            - 10 * Mathf.Max(0, Band(meters) - 2);

        public static int ChaseSpeed(int meters)
        {
            if (meters < 300) return 160;
            if (meters < 800) return 190;
            if (meters < 1600) return 230;
            if (meters < 2400) return 280;
            return 310 + Mathf.Min(7, (meters - 2400) / 800) * 10;
        }

        public static int Meters(float y, int offset) =>
            Mathf.Max(0, offset + Mathf.FloorToInt((y - StartY) / 10f));

        // Sample geometry by position, not by progress: revisiting a ledge must not reshape it.
        public static void Bounds(float y, out float left, out float right)
        {
            float h = y - StartY;
            float half = 162, center = 180;
            if (h >= 24000)
            {
                float phase = h % CycleU;
                half = 88 + 64 * Window(phase, 1800, 3800) + 45 * Window(phase, 5800, 8000);
                center += 48 * Mathf.Sin(phase * (Mathf.PI / 1000)) * Window(phase, 3800, 5800);
            }
            else if (h >= 16000)
            {
                float phase = h - 16000;
                half = 94 + 58 * Window(phase, 1800, 3800) + 35 * Window(phase, 4300, 6800);
                half += 6 * (1 - Mathf.Clamp01(phase / 300)) - 6 * Mathf.Clamp01((phase - 7600) / 400);
            }
            else if (h >= 8000)
            {
                center += 57 * Mathf.Sin((h - 8000) * (Mathf.PI / 1000));
                half = 105 - 7 * Mathf.Sin((h - 8000) * (Mathf.PI / 1600)) * Mathf.Clamp01((h-8000)/400);
                half = Mathf.Lerp(half, 100, Mathf.Clamp01((h - 15600) / 400));
            }
            else if (h >= 3000)
            {
                half -= 57 * Mathf.Clamp01((h - 3000) / 800);
                center += 46 * Mathf.Sin((h-3000) * (Mathf.PI / 1250)) * Window(h, 3400, 7800);
            }
            left = center - half;
            right = center + half;
        }

        private static float Window(float x, float start, float end) =>
            Mathf.Clamp01(Mathf.Min(x - start, end - x) / 450);

        public static bool Fork(float y) => y - StartY >= 16000 &&
            (y - StartY) % CycleU >= 2250 && (y - StartY) % CycleU < 3350;

        public static float Wind(float y)
        {
            float h = y - StartY;
            if (h < 16000 || h % CycleU >= 1500) return 0;
            return h % CycleU < 750 ? 350 : -350;
        }
    }
}
