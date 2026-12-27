using System.Collections.Generic;
using UnityEngine;

namespace BlazeRush.Core
{
    // The opaque rim occupies 44 pixels of the 64 pixel half-texture.
    // The rest of the sprite is light, not collectible metal.
    public sealed class CoinContact
    {
        public const float SpriteHalfSize = 17f;
        public const float RimFraction = 44f / 64f;
        const float Radius = SpriteHalfSize * RimFraction;
        public static float WidthScale(float y, float time) =>
            .76f + .24f * Mathf.Cos(time * 3.2f + y * (Mathf.PI / 200));

        // Project the last displayed pose relative to the physics root. Reuse it
        // across fixed steps, even when the camera scrolls or the track rebases.
        readonly List<(Vector2 center, float radius)> body = new List<(Vector2, float)>(32);
        public void Clear() => body.Clear();
        public void Add(Vector2 center, float radius) => body.Add((center, radius));

        public bool Touches(Vector2 from, Vector2 to, float widthScale,float pickupRadius=Radius)
        {
            // Headless runs and custom models without a Kane rig use the torso.
            if (body.Count == 0) return Overlaps(from, to, 6f, widthScale,pickupRadius);
            foreach (var part in body)
                if (Overlaps(from - part.center, to - part.center, part.radius, widthScale,pickupRadius))
                    return true;
            return false;
        }

        static bool Overlaps(Vector2 from, Vector2 to, float radius, float widthScale,float pickupRadius)
        {
            // Sweep the relative motion through the spinning coin's ellipse.
            // At rush speed the coin and runner can cross in a single step.
            Vector2 scale = new Vector2(1f / (radius + pickupRadius * widthScale), 1f / (radius + pickupRadius));
            Vector2 start = Vector2.Scale(from, scale);
            Vector2 delta = Vector2.Scale(to - from, scale);
            float t = Mathf.Clamp01(-Vector2.Dot(start, delta) / Mathf.Max(1e-8f, delta.sqrMagnitude));
            return (start + delta * t).sqrMagnitude <= 1f;
        }
    }
}
