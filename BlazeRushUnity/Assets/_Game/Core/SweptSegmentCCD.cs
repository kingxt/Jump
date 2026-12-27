using UnityEngine;

namespace BlazeRush.Core
{
    public struct PlasmaCordSegment
    {
        public bool IsActive;
        public BrittleRockPlate RivetGate; // Only the paired gate can be broken by this launch.
        public Vector2 PointA;     // Left endpoint in logical u (PointA.x <= PointB.x)
        public Vector2 PointB;     // Right endpoint in logical u
        public float LengthU;      // Clamped [44, L_max]
        public float SweetHalfWidthU; // Same span for rendering and perfect contact.
        public float TiltDeg;      // Positive when right end is lower -> bounces rightward
    }

    public struct CordHitResult
    {
        public bool Hit;
        public Vector2 HitPointU;
        public float TimeFraction; // t in [0, 1] within the 1/120s step
        public bool IsPerfect;     // Sweet spot bullseye hit!
        public float DistFromMidU;
    }

    /// <summary>
    /// Frame-rate independent Swept Segment Continuous Collision Detection (CCD).
    /// Prevents tunneling even at 2,200 u/s Supernova speed or 1,150 u/s terminal fall.
    /// </summary>
    public static class SweptSegmentCCD
    {
        public const float EDGE_FORGIVENESS_U = 10f;

        public static bool TrySweepCord(
            Vector2 prevPosU,
            Vector2 nextPosU,
            Vector2 velocityU,
            PlasmaCordSegment cord,
            out CordHitResult result)
        {
            result = default;
            if (!cord.IsActive) return false;

            // Only catch character when descending or moving downward relative to upward normal
            if (velocityU.y >= 0f) return false;

            Vector2 chord = cord.PointB - cord.PointA;
            float len = chord.magnitude;
            if (len < 1e-3f || velocityU.y * chord.x >= velocityU.x * chord.y) return false;

            Vector2 dir = chord / len;
            // Extend endpoints by 10u edge forgiveness per PRD Section 05
            Vector2 extA = cord.PointA - dir * EDGE_FORGIVENESS_U;
            Vector2 extB = cord.PointB + dir * EDGE_FORGIVENESS_U;

            if (!SegmentIntersection(prevPosU, nextPosU, extA, extB, out float t, out Vector2 hitPt))
            {
                return false;
            }

            Vector2 mid = (cord.PointA + cord.PointB) * 0.5f;
            float distFromMid = Vector2.Distance(hitPt, mid);

            result = new CordHitResult
            {
                Hit = true,
                HitPointU = hitPt,
                TimeFraction = t,
                DistFromMidU = distFromMid,
                IsPerfect = cord.RivetGate == null && distFromMid <= cord.SweetHalfWidthU
            };
            return true;
        }

        public static bool SegmentIntersection(
            Vector2 p1, Vector2 p2,
            Vector2 q1, Vector2 q2,
            out float t, out Vector2 intersection)
        {
            t = 0f;
            intersection = Vector2.zero;

            Vector2 r = p2 - p1;
            Vector2 s = q2 - q1;
            float rxs = r.x * s.y - r.y * s.x;
            if (Mathf.Abs(rxs) < 1e-5f) return false;

            Vector2 qp = q1 - p1;
            float tVal = (qp.x * s.y - qp.y * s.x) / rxs;
            float uVal = (qp.x * r.y - qp.y * r.x) / rxs;

            if (tVal >= 0f && tVal <= 1f && uVal >= 0f && uVal <= 1f)
            {
                t = tVal;
                intersection = p1 + tVal * r;
                return true;
            }
            return false;
        }
    }
}
