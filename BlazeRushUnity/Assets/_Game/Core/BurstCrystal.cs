using UnityEngine;

namespace BlazeRush.Core
{
    // One fuse per encounter. Its clock advances only on gameplay ticks.
    public sealed class BurstCrystal
    {
        public const int FirstU=15000, FuseTicks=72, BlastTicks=18;
        public const float Radius=60, CoreRadius=19, TriggerDistance=410;
        public bool Active { get; private set; }
        public int Meters { get; private set; }
        public Vector2 Center { get; private set; }
        public int Side { get; private set; }
        public int Ticks { get; private set; }
        public bool Shattered { get; private set; }
        public bool Hit { get; private set; }
        public bool Warning => Active && Ticks>=0 && Ticks<FuseTicks;
        public bool Dangerous => Active && !Shattered && !Hit && Ticks>=FuseTicks && Ticks<FuseTicks+BlastTicks;

        // The world rebase spans two encounters, so the lane parity is stable.
        static int SideAt(int height) => ((height-FirstU)/ClimbRoute.CycleU)%2==0 ? -1 : 1;

        internal static int SafeLane(int trailHeight,out bool crossesCrystal)
        {
            // Two existing trails lead into and through the opposite lane.
            int relative=trailHeight-FirstU;
            int phase=(relative+300)%ClimbRoute.CycleU;
            crossesCrystal=phase==400;
            if(relative < -300 || (phase!=0 && !crossesCrystal)) return 0;
            return -SideAt(trailHeight+300-phase);
        }

        internal void Reset()
        {
            Active=Shattered=Hit=false;
            Meters=0;
            Ticks=-1;
        }

        internal void Advance(float y,int offset)
        {
            int index=Mathf.RoundToInt((y-ClimbRoute.StartY-FirstU)/ClimbRoute.CycleU);
            float baseY=ClimbRoute.StartY+FirstU+index*ClimbRoute.CycleU;
            Active=index>=0 && Mathf.Abs(baseY-y)<900;
            if(!Active) return;
            int meters=ClimbRoute.Meters(baseY,offset);
            if(meters!=Meters)
            {
                Ticks=-1;
                Shattered=Hit=false;
                Meters=meters;
                Side=SideAt(FirstU+index*ClimbRoute.CycleU);
                ClimbRoute.Bounds(baseY,out float l,out float r);
                Center=new Vector2(Mathf.Lerp(l,r,.5f+.26f*Side),baseY);
            }
            if(Ticks<0 && y<baseY-TriggerDistance) return;
            Ticks++;
        }

        internal void Shatter()
        {
            Shattered=true;
            Ticks=FuseTicks;
        }

        internal void MarkHit() => Hit=true;
    }

    public partial class BlazePhysicsEngine
    {
        public BurstCrystal Crystal { get; }=new BurstCrystal();
        public bool ShowCrystalApproach => Crystal.Active && Crystal.Ticks<BurstCrystal.FuseTicks &&
            !IsInvincibleRush && TimedRune!=RuneKind.Breaker &&
            Crystal.Center.y-PosU.y<560 && PosU.y<Crystal.Center.y+BurstCrystal.Radius;

        void StepCrystal(Vector2 candidate)
        {
            Crystal.Advance(candidate.y,OffsetMeters);
            if(!Crystal.Active || Crystal.Shattered || Crystal.Hit || Crystal.Ticks<0) return;
            var p=Crystal.Center;
            bool protectedRun=IsInvincibleRush || TimedRune==RuneKind.Breaker;
            if(protectedRun && Crystal.Ticks<=BurstCrystal.FuseTicks &&
                CoinBody.Touches(p-PosU,p-candidate,1,BurstCrystal.CoreRadius))
            {
                Crystal.Shatter();
                OnActionEvent?.Invoke(RunnerActionEvent.CrystalShattered,p,0);
                return;
            }
            if(Crystal.Ticks==0 || Crystal.Ticks==36 || Crystal.Ticks==60)
                OnActionEvent?.Invoke(RunnerActionEvent.CrystalPulse,p,Crystal.Ticks);
            if(Crystal.Ticks==BurstCrystal.FuseTicks)
                OnActionEvent?.Invoke(RunnerActionEvent.CrystalBurst,p,0);
            // The core is harmless until detonation. No lingering damage from debris.
            if(!Crystal.Dangerous || protectedRun || Boulder.ProtectionTicks>0 ||
                !CoinBody.Touches(p-PosU,p-candidate,1,BurstCrystal.Radius)) return;
            Crystal.MarkHit();
            KnockBack(-Crystal.Side);
            OnActionEvent?.Invoke(RunnerActionEvent.CrystalHit,candidate,-Crystal.Side);
        }
    }
}
