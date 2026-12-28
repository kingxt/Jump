using UnityEngine;

namespace BlazeRush.Core
{
    public enum BoulderPhase { Dormant, Warning, Detaching, Falling, Shattered, Splash }

    // One encounter, driven only by 120 Hz physics ticks. The lane is fixed by
    // the course, including through the bends. It never follows the runner.
    public sealed class FallingBoulder
    {
        public const int FirstU=12500, RepeatU=30000, IntervalU=2*ClimbRoute.CycleU;
        public const int WarningTicks=144, DetachTicks=42, ProtectionDuration=120;
        public const float TriggerDistance=680, InitialSpeed=120, Acceleration=450, TerminalSpeed=600;
        public BoulderPhase Phase { get; private set; }
        public int Meters { get; private set; }
        public int Side { get; private set; }
        public int Ticks { get; private set; }
        public int ProtectionTicks { get; private set; }
        public float Radius { get; private set; }
        public float Speed { get; private set; }
        public float Angle { get; private set; }
        public Vector2 Seat { get; private set; }
        public Vector2 Center { get; private set; }
        public bool Attached => Phase==BoulderPhase.Warning || Phase==BoulderPhase.Detaching;
        public bool Active => Phase!=BoulderPhase.Dormant;
        public float Age => Ticks*BlazePhysicsEngine.FIXED_DT;
        // The cliff effects run continuously across phase changes. Impact
        // must not restart the glow when the rock breaks or lands in lava.
        public float EncounterAge => encounterTicks*BlazePhysicsEngine.FIXED_DT;
        public float DetachedAge => detachedTicks*BlazePhysicsEngine.FIXED_DT;
        int encounterTicks,detachedTicks;
        bool canSteer,passed;

        internal static bool ReplacesHammer(int h) => h>=RepeatU && (h-RepeatU)%IntervalU==0;

        // Two stream cycles are subtracted at a rebase. Use absolute metres
        // for handedness so that the next boulder still changes sides.
        static int SideAt(int meters) => meters==FirstU/10 || ((meters-RepeatU/10)/(IntervalU/10))%2!=0 ? -1 : 1;

        internal static int SafeLane(int h,int offset)
        {
            if(h==FirstU-600 || h==FirstU-200) return -SideAt(FirstU/10);
            if(ReplacesHammer(h+500)) return -SideAt(offset+(h+500)/10);
            if(ReplacesHammer(h+100)) return -SideAt(offset+(h+100)/10);
            return 0;
        }

        internal void Reset()
        {
            Phase=BoulderPhase.Dormant;
            Meters=Ticks=ProtectionTicks=0;
            encounterTicks=detachedTicks=0;
            Speed=Angle=Radius=0;
            Seat=Center=default;
            canSteer=passed=false;
        }

        void Enter(BoulderPhase phase)
        {
            Phase=phase;
            Ticks=0;
        }

        // Follow the cliff at a distance, smoothing over the short rock spurs.
        // Even at the tightest part of a bend the far half is left open.
        float LaneX(float y)
        {
            ClimbRoute.Bounds(y,out float l,out float r);
            float margin=Mathf.Min(.5f*(r-l)-Radius,Mathf.Max(Radius+3,.22f*(r-l)));
            return Side<0 ? l+margin : r-margin;
        }

        float DropX(float y)
        {
            const float step=50; // Divides the floating origin shift.
            float row=Mathf.Floor(y/step)*step;
            float x=Mathf.Lerp(LaneX(row),LaneX(row+step),(y-row)/step);
            ClimbRoute.Bounds(y,out float l,out float r);
            float mid=(l+r)*.5f;
            return Side<0 ? Mathf.Clamp(x,l+Radius,mid-Radius) : Mathf.Clamp(x,mid+Radius,r-Radius);
        }

        internal void Advance(float y,int offset,bool steering)
        {
            if(ProtectionTicks>0) ProtectionTicks--;
            if(!Active)
            {
                float local=y-ClimbRoute.StartY;
                int h=local<(FirstU+RepeatU)*.5f ? FirstU :
                    RepeatU+Mathf.RoundToInt((local-RepeatU)/IntervalU)*IntervalU;
                if(local<h-TriggerDistance || local>h || offset+h/10<=Meters) return;
                Meters=offset+h/10;
                Side=SideAt(Meters);
                float top=ClimbRoute.StartY+h;
                ClimbRoute.Bounds(top,out float l,out float r);
                Radius=(r-l)*.16f;
                Seat=Center=new Vector2((Side<0 ? l : r)-Side*Radius*.38f,top);
                encounterTicks=detachedTicks=0;
                Speed=Angle=0;
                canSteer=passed=false;
                Enter(BoulderPhase.Warning);
                return;
            }

            Ticks++;
            encounterTicks++;
            if(!Attached) detachedTicks++;
            const float dt=BlazePhysicsEngine.FIXED_DT;
            switch(Phase)
            {
                case BoulderPhase.Warning:
                    // Hold the rock if a long jump or a geyser has not yet
                    // given the runner a descent on which to draw a new cord.
                    canSteer|=steering;
                    if(Ticks>=WarningTicks && (canSteer || y>Seat.y))
                        Enter(BoulderPhase.Detaching);
                    break;
                case BoulderPhase.Detaching:
                    float t=Mathf.SmoothStep(0,1,Ticks/(float)DetachTicks);
                    Center=Vector2.Lerp(Seat,new Vector2(DropX(Seat.y-9),Seat.y-9),t);
                    Angle=-Side*.32f*t;
                    if(Ticks<DetachTicks) break;
                    // Do not turn a harmless overlap into damage on release.
                    passed=y>=Center.y-Radius-36;
                    Speed=InitialSpeed;
                    Enter(BoulderPhase.Falling);
                    break;
                case BoulderPhase.Falling:
                    Speed=Mathf.Min(TerminalSpeed,Speed+Acceleration*dt);
                    float fall=Speed*dt;
                    Center=new Vector2(DropX(Center.y-fall),Center.y-fall);
                    Angle-=Side*fall*.47f/Radius;
                    break;
                case BoulderPhase.Shattered:
                case BoulderPhase.Splash:
                    if(Ticks>=90) Enter(BoulderPhase.Dormant);
                    break;
            }
        }

        internal bool Dangerous => Phase==BoulderPhase.Falling && !passed && ProtectionTicks==0;

        internal void Break(bool hit)
        {
            if(hit) ProtectionTicks=ProtectionDuration;
            Enter(BoulderPhase.Shattered);
        }

        internal bool Land(float lava)
        {
            if(Phase!=BoulderPhase.Falling || Center.y-Radius>lava) return false;
            Center=new Vector2(Center.x,lava);
            Enter(BoulderPhase.Splash);
            return true;
        }

        internal void Rebase(Vector2 delta)
        {
            Seat-=delta;
            Center-=delta;
        }
    }

    public partial class BlazePhysicsEngine
    {
        public FallingBoulder Boulder { get; }=new FallingBoulder();
        public bool ShowBoulderApproach => Boulder.Attached && !IsInvincibleRush &&
            TimedRune!=RuneKind.Breaker && PosU.y<Boulder.Seat.y-Boulder.Radius;

        void StepBoulder(Vector2 candidate)
        {
            var b=Boulder;
            var previous=b.Center;
            b.Advance(candidate.y,OffsetMeters,!OnCord && !WallRunning && !IsInvincibleRush &&
                !Geyser.Lifting && VelU.y<=0);
            if(!b.Active) return;
            if(b.Ticks==0)
            {
                if(b.Phase==BoulderPhase.Warning)
                {
                    previous=b.Center;
                    OnActionEvent?.Invoke(RunnerActionEvent.BoulderWarning,b.Seat,b.Side);
                }
                if(b.Phase==BoulderPhase.Detaching)
                    OnActionEvent?.Invoke(RunnerActionEvent.BoulderRelease,b.Seat,b.Side);
            }
            bool smash=IsInvincibleRush || TimedRune==RuneKind.Breaker;
            if(!b.Dangerous && !(smash && (b.Attached || b.Phase==BoulderPhase.Falling))) return;
            // Only the solid basalt core collides. The glow and chips are harmless.
            if(!CoinBody.Touches(previous-PosU,b.Center-candidate,1,b.Radius*.94f)) return;
            b.Break(!smash);
            if(!smash) KnockBack(-b.Side);
            OnActionEvent?.Invoke(smash ? RunnerActionEvent.BoulderSmashed : RunnerActionEvent.BoulderHit,
                b.Center,-b.Side);
        }
    }
}
