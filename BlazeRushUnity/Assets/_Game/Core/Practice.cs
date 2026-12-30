using UnityEngine;

namespace BlazeRush.Core
{
    public enum PracticeLesson { Off, Catch, Short, Tilt, Echo, Perfect, Wings, Complete }

    public partial class BlazePhysicsEngine
    {
        public PracticeLesson Lesson { get; private set; }
        public bool Practicing => Lesson != PracticeLesson.Off;
        public bool WaitingForStroke { get; private set; }
        public Vector2 GuideCenter => PosU - Vector2.up * 90;
        public Vector2 GuideHalf
        {
            get
            {
                switch (Lesson)
                {
                    case PracticeLesson.Catch: return new Vector2(77, 0);
                    case PracticeLesson.Short: return new Vector2(40, 0);
                    case PracticeLesson.Tilt: return new Vector2(56, -11);
                    case PracticeLesson.Echo: return new Vector2(56, 16);
                    default: return new Vector2(62, 0);
                }
            }
        }

        public void ResetPractice()
        {
            ResetEndless();
            Lesson = PracticeLesson.Catch;
            Spirit.DisableForRun();
            Vortex.DisableForRun();
            Echo.DisableForRun();
            RockPlates.Clear();
            Crystals.Clear();
        }

        // Let the player trace the guide at their own pace. The first four
        // strokes teach shape. Only the final exercise shows a gold target.
        public bool TryPracticeStroke(Vector2 a, Vector2 b)
        {
            if (!WaitingForStroke) return false;
            ClearCord();
            if (a.x > b.x) (a, b) = (b, a);
            Vector2 line = b-a, center = GuideCenter;
            if (line.x < Consts.minCordLengthU || a.x > center.x || b.x < center.x) return false;
            float y = Mathf.Lerp(a.y, b.y, (center.x-a.x)/line.x);
            if (Mathf.Abs(y-center.y) > 70) return false;
            float slope = line.y/line.x;
            if (Lesson == PracticeLesson.Tilt || Lesson == PracticeLesson.Echo)
            {
                if (slope * Mathf.Sign(GuideHalf.y) < Mathf.Tan(EchoCord.MinTilt*Mathf.Deg2Rad)) return false;
            }
            else if (Mathf.Abs(slope) > .32f) return false;
            if (Lesson == PracticeLesson.Short && line.magnitude > 120) return false;
            if (Lesson == PracticeLesson.Perfect && Mathf.Abs((a.x+b.x)*.5f-center.x) > 22) return false;

            // Snap the accepted gesture to the visible guide, like paired
            // rivets. Compression, reflection and the full rush use real physics.
            SetOrUpdateCord(center-GuideHalf, center+GuideHalf);
            WaitingForStroke = false;
            return true;
        }

        void AdvanceLesson()
        {
            switch (Lesson)
            {
                case PracticeLesson.Catch: Lesson=PracticeLesson.Short; break;
                case PracticeLesson.Short: Lesson=PracticeLesson.Tilt; break;
                case PracticeLesson.Tilt:
                    Lesson=PracticeLesson.Echo;
                    Echo.Reset(true);
                    break;
                case PracticeLesson.Echo:
                    // Wait for the automatic second rebound before teaching aim.
                    if (!Echo.Returning) Lesson=PracticeLesson.Perfect;
                    break;
                case PracticeLesson.Perfect:
                    if (JetWingTimer > 0) Lesson=PracticeLesson.Wings;
                    break;
            }
        }

        void CheckPracticeApex()
        {
            if (OnCord || VelU.y > 0 || Echo.Returning || ActiveCord.IsActive) return;
            PrevPosU = PosU;
            VelU = Vector2.zero;
            if (Lesson == PracticeLesson.Wings) Lesson=PracticeLesson.Complete;
            else WaitingForStroke=true;
        }
    }
}
