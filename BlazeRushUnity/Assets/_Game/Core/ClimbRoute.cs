using UnityEngine;

namespace BlazeRush.Core
{
    // All distances inside the simulation are in u. An 800 m cycle is exactly 8000 u.
    public static class ClimbRoute
    {
        public const int Version = 13;
        public const int LayerMeters = 3000;
        public const int StartY = 260;
        public const int CycleU = 8000;
        // Preserve the left/right wall sequence as the world origin shifts.
        public const int RebaseU = 2 * CycleU;
        public const int CliffStep = 10;
        static readonly Vector2[] cliffs = BuildCliffs();

        // Precompute asymmetric, angular rock spurs. Every wavelength divides
        // the rebase distance, so a world shift cannot change a contact point.
        static Vector2[] BuildCliffs()
        {
            var rows = new Vector2[CycleU / CliffStep];
            for (int i = 0; i < rows.Length; i++)
                rows[i] = new Vector2(Spur(i, 37), Spur(i, 1739));
            return rows;
        }

        static float Spur(int i, int seed)
        {
            // A broken ledge has a steep underside and a longer sloping top.
            int sector = i / 20;
            float lip = i % 20 - (8 + 5 * Sample(seed+sector+347));
            float ledge = Mathf.Clamp01(1 - Mathf.Max(-lip*.56f, lip*.16f));
            return 17 * Ridge(i+11, 20, seed) + 12 * Ridge(i+3, 8, seed+97) +
                7 * Ridge(i, 4, seed+293) + 4 * Ridge(i, 1, seed+613) +
                (16 + 5 * Sample(seed+sector+710)) * ledge - 3;
        }

        static float Ridge(int i, int span, int seed)
        {
            int count = CycleU / CliffStep / span;
            int k = i / span;
            return Mathf.LerpUnclamped(Sample(seed + k % count), Sample(seed + (k+1) % count),
                (i % span) / (float)span);
        }

        static float Sample(int key)
        {
            uint n = unchecked((uint)key * 747796405u + 2891336453u);
            n = unchecked(((n >> (int)((n >> 28) + 4)) ^ n) * 277803737u);
            return ((n >> 22) ^ n) * (2f / uint.MaxValue) - 1;
        }

        public static void ShapeCliffs(float y, ref float left, ref float right)
        {
            float row = y / CliffStep;
            int k = Mathf.FloorToInt(row);
            int i = (k % cliffs.Length + cliffs.Length) % cliffs.Length;
            var spur = Vector2.LerpUnclamped(cliffs[i], cliffs[(i+1) % cliffs.Length], row-k);
            // Project farther in the open shaft, reserving room in choke points.
            float open = Mathf.InverseLerp(185, 320, right-left);
            float relief = .34f + .66f*open;
            left = Mathf.Max(5, left + 9*open + relief*spur.x);
            right = Mathf.Min(355, right - 9*open - relief*spur.y);
        }

        public static int Band(int meters) =>
            meters < 300 ? 0 : meters < 800 ? 1 : meters < 1600 ? 2 : meters < 2400 ? 3 : 4;
        public static int CordLimit(int meters) => 180 - 15 * Mathf.Min(2, Band(meters))
            - 10 * Mathf.Max(0, Band(meters) - 2);

        // Peak height in metres, lava speed in u/s. Hold the pace through the
        // first crosswind so that learning the reversal costs no extra speed.
        public static float ChaseSpeed(int meters)
        {
            if (meters < 100) return Mathf.Lerp(120f, 140f, meters / 100f);
            if (meters < 300) return Mathf.Lerp(140f, 160f, (meters - 100) / 200f);
            if (meters < 800) return Mathf.Lerp(160f, 190f, (meters - 300) / 500f);
            if (meters < 1600) return Mathf.Lerp(190f, 220f, (meters - 800) / 800f);
            if (meters < 1750) return 220f;
            if (meters < 2400) return Mathf.Lerp(220f, 270f, (meters - 1750) / 650f);
            if (meters < 3200) return Mathf.Lerp(270f, 310f, (meters - 2400) / 800f);
            if (meters < 4800) return Mathf.Lerp(310f, 340f, (meters - 3200) / 1600f);
            return Mathf.Lerp(340f, 380f, (meters - 4800) / 3200f);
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
            ShapeCliffs(y, ref left, ref right);
            // Ease only the runnable side into a continuous obsidian surface.
            // Rendering, shoe contact, coins and collision use the same profile.
            var zone = WallRunZone.At(y);
            if (zone.Inward == 0) return;
            float distance = Mathf.Min(y-zone.Start,zone.End-y);
            if (distance <= -70) return;
            float blend = Mathf.SmoothStep(0,1,1+distance/70);
            float inset = 9+3*Mathf.Sin((y-zone.Start)*.016f);
            if (zone.Inward>0) left = Mathf.Lerp(left,center-half+inset,blend);
            else right = Mathf.Lerp(right,center+half-inset,blend);
        }

        private static float Window(float x, float start, float end) =>
            Mathf.Clamp01(Mathf.Min(x - start, end - x) / 450);

        public static bool Fork(float y) => y - StartY >= 16000 &&
            (y - StartY) % CycleU >= 2250 && (y - StartY) % CycleU < 3350;

        // The first forks reward the right lane. In the deeper regions the
        // lead-in trail and all three fork trails change sides together.
        public static int CoinLane(int meters) =>
            meters < LayerMeters || (meters / (CycleU / 10)) % 2 == 1 ? 1 : -1;

        public static float Wind(float y, int offsetMeters=0)
        {
            float h = y - StartY;
            if (h < 16000 || h % CycleU >= 1500) return 0;
            float phase = h % CycleU;
            int meters = Meters(y,offsetMeters);
            // In rock, leave a still pocket before reversing. Ocean currents
            // change twice at lower strength, mirroring on the next climb.
            if (meters >= LayerMeters*2)
            {
                int side = (meters / (CycleU/10)) % 2 == 0 ? 1 : -1;
                return side * (phase >= 500 && phase < 1000 ? -300 : 300);
            }
            if (meters >= LayerMeters && phase >= 600 && phase < 900) return 0;
            int strength = meters < LayerMeters ? 280 : 350;
            return phase < 750 ? strength : -strength;
        }
    }
}
