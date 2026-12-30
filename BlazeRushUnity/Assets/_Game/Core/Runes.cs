using UnityEngine;

namespace BlazeRush.Core
{
    public enum RuneKind { None, Gold, Magnet, Guard, Thunder, Breaker, Flame }

    // Absolute metres and a private PRNG keep the weekly course independent of
    // the runner, missed pickups, frame rate and visual effects.
    public struct RuneCourse
    {
        public int Meters { get; private set; }
        public RuneKind Primary { get; private set; }
        public RuneKind Alternate { get; private set; }
        uint state;
        int index;
        static readonly int[] Weights={0,30,25,10,15,15,5};

        public RuneCourse(int week) : this()
        {
            state=(uint)week+1;
            Meters=580;
            Primary=RuneKind.Magnet;
        }

        int Roll(int limit)
        {
            state^=state<<13;
            state^=state>>17;
            state^=state<<5;
            return (int)(state%(uint)limit);
        }

        RuneKind Choose(RuneKind extra)
        {
            int total=0;
            RuneKind pick=RuneKind.None;
            for(int i=1;i<Weights.Length;i++)
            {
                var kind=(RuneKind)i;
                if(kind==Primary || kind==Alternate || kind==extra) continue;
                total+=Weights[i];
                if(Roll(total)<Weights[i]) pick=kind;
            }
            return pick;
        }

        // Empty pockets between coin trails. At 260 m into the repeating
        // canyon the fork is already open, so offer one stone in each lane.
        static bool Pocket(int m)
        {
            // Move the two pockets near the hammer into the vacated shelf approach.
            if(m>=1600 && m%800==538) return true;
            if(m>=1600 && m%800>=570 && m%800<=630) return false;
            int slot=m%200;
            if(slot!=18 && slot!=60 && slot!=180) return false;
            if(m<1600) return m<950 || m>1080;
            int phase=m%800;
            return (phase<210 || phase>350 || phase==260) && (phase<400 || phase>520);
        }

        public void Advance()
        {
            int min=Meters+(Meters<1500 ? 500 : Meters<3000 ? 450 : 400);
            int count=0;
            for(int m=min;m<=min+200;m++)
                if(Pocket(m) && Roll(++count)==0) Meters=m;
            index++;
            RuneKind next;
            if(index==1) next=Roll(2)==0 ? RuneKind.Thunder : RuneKind.Guard;
            else if(index==2) next=Primary==RuneKind.Thunder ? RuneKind.Guard : RuneKind.Thunder;
            else if(index==3) next=RuneKind.Gold;
            else next=Choose(RuneKind.None);
            // The third pocket can be a fork. Offer the familiar magnet there
            // so neither lane preempts the gold introduction at pocket four.
            Alternate=Meters>=1600 && Meters%800==260
                ? (index==2 ? RuneKind.Magnet : Choose(next)) : RuneKind.None;
            Primary=next;
        }
    }

    public partial class BlazePhysicsEngine
    {
        public float RuneBurstTime { get; private set; }
        public Vector2 RuneBurstPosition { get; private set; }
        public RuneKind RuneBurstKind { get; private set; }
        public bool RuneRescueBurst { get; private set; }

        void Burst(RuneKind kind,Vector2 pos,bool rescue)
        {
            RuneBurstKind=kind;
            RuneBurstPosition=pos;
            RuneBurstTime=ElapsedSec;
            RuneRescueBurst=rescue;
            OnActionEvent?.Invoke(rescue ? RunnerActionEvent.GuardBroken : RunnerActionEvent.RuneTaken,pos,(int)kind);
        }

        RuneCourse course;
        int runeTicks,retreatTicks;
        const int RetreatSteps=54;
        public RuneKind TimedRune { get; private set; }
        public float RuneSeconds => runeTicks*FIXED_DT;
        public static int RuneDuration(RuneKind kind) =>
            kind==RuneKind.Gold || kind==RuneKind.Breaker ? 10 : 8;
        public bool Guarded { get; private set; }
        public int GuardsUsed { get; private set; }
        public int RuneMeters => course.Meters;
        public float RuneY => ClimbRoute.StartY+(course.Meters-OffsetMeters)*10f+
            3*Mathf.Sin(ElapsedSec*3);
        public RuneKind RuneAt(int lane)
        {
            RuneKind kind=lane==0 ? course.Primary : course.Alternate;
            return kind==RuneKind.Guard && (Guarded || GuardsUsed>=2) ? RuneKind.None : kind;
        }

        public Vector2 RunePosition(int lane)
        {
            float y=RuneY;
            GetCorridorBounds(y,out float l,out float r);
            float x=course.Alternate==RuneKind.None ? (l+r)*.5f :
                lane==0 ? (l+178)*.5f : (222+r)*.5f;
            return new Vector2(x,y);
        }

        void ResetRunes(int week)
        {
            RuneRescueBurst=false;
            RuneBurstTime=-10;
            course=Endless ? new RuneCourse(week) : default;
            TimedRune=RuneKind.None;
            GuardsUsed=runeTicks=retreatTicks=0;
            Guarded=false;
        }

        void CheckRunes()
        {
            float y=RuneY;
            if(y+32<ChaserYU) { course.Advance(); return; }
            if(Mathf.Abs(y-PosU.y)>110) return;
            for(int lane=0;lane<2;lane++)
            {
                RuneKind kind=RuneAt(lane);
                if(kind==RuneKind.None) continue;
                var pos=RunePosition(lane);
                if(!CoinBody.Touches(pos-PrevPosU,pos-PosU,1,26)) continue;
                course.Advance();
                ActivateRune(kind,pos);
                return;
            }
        }

        void ActivateRune(RuneKind kind,Vector2 pos)
        {
            if(kind==RuneKind.Guard)
            {
                if(Guarded || GuardsUsed>=2) return;
                Guarded=true;
            }
            else
            {
                TimedRune=kind;
                runeTicks=RuneDuration(kind)*120;
            }
            Burst(kind,pos,false);
        }

        void Rescue()
        {
            Guarded=false;
            GuardsUsed++;
            LaunchFromLava();
            // Clear the surface even if a low ceiling immediately deflects us.
            ChaserYU=PosU.y-LavaFootOffset-1;
            retreatTicks=RetreatSteps;
            Burst(RuneKind.Guard,PosU,true);
        }

        void PullCoin(FlameCrystalItem coin)
        {
            Vector2 delta=PosU-coin.PosU;
            if(IsInvincibleRush)
            {
                if(delta.sqrMagnitude<=140*140)
                    coin.PosU=Vector2.MoveTowards(coin.PosU,PosU,2800*FIXED_DT);
                return;
            }
            if(TimedRune!=RuneKind.Magnet || delta.sqrMagnitude>108*108) return;
            if((IsFork(coin.PosU.y) || IsFork(PosU.y)) && (coin.PosU.x<200)!=(PosU.x<200)) return;
            float distance=delta.magnitude;
            if(distance<1) { coin.PosU=PosU; return; }
            Vector2 arc=new Vector2(-delta.y,delta.x)*.32f;
            coin.PosU+=Vector2.ClampMagnitude(delta+arc,1750*FIXED_DT);
        }
    }
}
