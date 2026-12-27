using UnityEngine;

namespace BlazeRush.Core
{
    // One pendulum per repeating shaft. Only its head is solid.
    public sealed class RockHammer
    {
        public const int FirstU=22000, PeriodTicks=336; // 2.8 s at 120 Hz
        public const float Radius=32, Length=148;
        public bool Active { get; private set; }
        public Vector2 Pivot { get; private set; }
        public Vector2 Head { get; private set; }
        public float Angle { get; private set; }
        public float ImpactTime { get; private set; }
        public Vector2 Impact { get; private set; }
        public int ImpactSide { get; private set; }
        public float SmashTime { get; private set; }
        public bool Smashed => SmashTime>=0;
        public int ProtectionTicks { get; private set; }
        public int Direction => tick>0 && tick<=PeriodTicks/2 ? 1 : -1;
        int tick, encounter;
        float leftAngle,rightAngle;
        Vector2 leftContact,rightContact;

        internal void Reset()
        {
            Active=false;
            tick=encounter=ProtectionTicks=0;
            ImpactTime=SmashTime=-1;
        }

        Vector2 At(float angle) => Pivot+Length*new Vector2(Mathf.Sin(angle),-Mathf.Cos(angle));

        // Fit the whole rim to the jagged cliff once on entry. Save the actual
        // contact point rather than emitting sparks at the centre of the ball.
        float Limit(int side,out Vector2 contact)
        {
            float lo=0,hi=Mathf.PI*.5f;
            contact=default;
            for(int pass=0;pass<13;pass++)
            {
                float angle=(lo+hi)*.5f;
                Vector2 p=At(side*angle);
                float gap=float.MaxValue;
                for(int dy=-30;dy<=30;dy+=3)
                {
                    ClimbRoute.Bounds(p.y+dy,out float l,out float r);
                    float x=side<0 ? l : r;
                    float d=side*(x-p.x)-Mathf.Sqrt(Radius*Radius-dy*dy);
                    if(d>=gap) continue;
                    gap=d;
                    contact=new Vector2(x,p.y+dy);
                }
                if(gap>0) lo=angle;
                else hi=angle;
            }
            return side*lo;
        }

        internal void Advance(float runnerY,int offset,float time,out Vector2 previous,out bool struckWall)
        {
            previous=Head;
            struckWall=false;
            if(ProtectionTicks>0) ProtectionTicks--;
            tick=(tick+1)%PeriodTicks;
            int index=Mathf.RoundToInt((runnerY-ClimbRoute.StartY-FirstU)/ClimbRoute.CycleU);
            float y=ClimbRoute.StartY+FirstU+index*ClimbRoute.CycleU;
            Active=index>=0 && Mathf.Abs(runnerY-y)<1100;
            if(!Active) return;
            int meters=ClimbRoute.Meters(y,offset);
            bool entering=meters!=encounter;
            if(entering)
            {
                encounter=meters;
                ClimbRoute.Bounds(y,out float l,out float r);
                Pivot=new Vector2((l+r)*.5f,y+Length);
                leftAngle=Limit(-1,out leftContact);
                rightAngle=Limit(1,out rightContact);
                ImpactTime=SmashTime=-1;
            }
            if(Smashed) return;
            Angle=Mathf.Lerp(leftAngle,rightAngle,.5f-.5f*Mathf.Cos(tick*(2*Mathf.PI/PeriodTicks)));
            Head=At(Angle);
            if(entering) previous=Head;
            if(tick!=0 && tick!=PeriodTicks/2) return;
            struckWall=true;
            ImpactTime=time;
            ImpactSide=Direction;
            Impact=Direction<0 ? leftContact : rightContact;
        }

        internal void Smash(float time) => SmashTime=time;
        internal void Protect() => ProtectionTicks=120;
    }

    public partial class BlazePhysicsEngine
    {
        public RockHammer Hammer { get; }=new RockHammer();
        public bool ShowHammerApproach => Hammer.Active && !Hammer.Smashed && !IsInvincibleRush &&
            TimedRune!=RuneKind.Breaker && Hammer.ProtectionTicks==0 &&
            Hammer.Pivot.y-PosU.y>RockHammer.Length && Hammer.Pivot.y-PosU.y<RockHammer.Length+560;

        void StepHammer(Vector2 candidate)
        {
            Hammer.Advance(PosU.y,OffsetMeters,ElapsedSec,out var previous,out bool wall);
            if(!Hammer.Active || Hammer.Smashed) return;
            if(wall) OnActionEvent?.Invoke(RunnerActionEvent.HammerWallImpact,Hammer.Impact,Hammer.ImpactSide);
            bool breaks=IsInvincibleRush || TimedRune==RuneKind.Breaker;
            if(!breaks && Hammer.ProtectionTicks>0) return;
            // Sweep both moving bodies against the same pose as coin collection.
            if(!CoinBody.Touches(previous-PosU,Hammer.Head-candidate,1,RockHammer.Radius-1)) return;
            if(breaks)
            {
                Hammer.Smash(ElapsedSec);
                OnActionEvent?.Invoke(RunnerActionEvent.HammerSmashed,Hammer.Head,Hammer.Direction);
                return;
            }
            Hammer.Protect();
            RocketStack=TotalPerfectCombo=0;
            ArmorPierceTimer=0;
            chargedTarget=null;
            // A cord already drawn below the runner can still save them.
            if(OnCord)
            {
                OnCord=false;
                CordLoad=0;
                contact=default;
                ActiveCord=default;
            }
            VelU=new Vector2(135*Hammer.Direction,-190);
            OnActionEvent?.Invoke(RunnerActionEvent.HammerHit,candidate,Hammer.Direction);
        }
    }
}
