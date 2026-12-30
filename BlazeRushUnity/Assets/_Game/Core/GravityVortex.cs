using UnityEngine;

namespace BlazeRush.Core
{
    // The highlighted arc, orbit and tap judgement share one 120 Hz clock.
    public sealed class GravityVortex
    {
        public const int FirstMeters=138, SecondMeters=900, ThirdMeters=1396, RepeatMeters=2571;
        const int Interval=ClimbRoute.CycleU/10;
        const int GoldTick=96, EndTick=126, ExitTick=144, FadeTicks=102;
        public const float GoldStart=GoldTick*BlazePhysicsEngine.FIXED_DT;
        public const float GoldEnd=EndTick*BlazePhysicsEngine.FIXED_DT;
        public const float Duration=ExitTick*BlazePhysicsEngine.FIXED_DT;
        public const float PerfectRise=800;
        enum Phase { Dormant, Waiting, Orbit, Exit }
        Phase phase;
        bool disabled,passingThrough;
        int ticks,lastUsed;
        Vector2 entry;

        public bool Active => phase!=Phase.Dormant;
        public bool Ready => phase==Phase.Waiting;
        public bool Orbiting => phase==Phase.Orbit;
        public bool Released => phase==Phase.Exit;
        public bool InGold => Orbiting && ticks>=GoldTick && ticks<EndTick;
        public bool Perfect { get; private set; }
        public int Side { get; private set; }
        public int Meters { get; private set; }
        public float Age => ticks*BlazePhysicsEngine.FIXED_DT;
        public float Radius { get; private set; }
        public Vector2 Center { get; private set; }
        public Vector2 ReleasePoint { get; private set; }

        // At the middle of the arc both mirrored paths are heading up.
        public Vector2 Point(float seconds)
        {
            float a=(seconds-(GoldStart+GoldEnd)*.5f)*(2*Mathf.PI/Duration);
            return Center+new Vector2(-Side*Mathf.Cos(a),Mathf.Sin(a))*Radius;
        }

        internal void Reset(bool endless)
        {
            disabled=!endless;
            phase=Phase.Dormant;
            Perfect=passingThrough=false;
            ticks=lastUsed=Meters=Side=0;
            Center=ReleasePoint=entry=default;
            Radius=0;
        }

        public void DisableForRun() => Reset(false);

        internal void Rebase(Vector2 delta)
        {
            if(!Active) return;
            Center-=delta;
            ReleasePoint-=delta;
            entry-=delta;
        }

        static int SideAt(int m) => m==FirstMeters || m==SecondMeters ||
            (m>=RepeatMeters && ((m-RepeatMeters)/Interval)%2==1) ? 1 : -1;

        // Send the existing five coins down the open lane beside the ring.
        internal static int CoinLane(int meters)
        {
            if(meters==SecondMeters-30) return -1;
            if(meters==ThirdMeters-6) return 1;
            int start=meters+21;
            return start>=RepeatMeters && (start-RepeatMeters)%Interval==0 ? -SideAt(start) : 0;
        }

        void Place(int meters,float y)
        {
            Meters=meters;
            Side=SideAt(meters);
            ClimbRoute.Bounds(y,out float l,out float r);
            Radius=Mathf.Clamp(.17f*(r-l),29,54);
            // Sample the entire outer half circle once, including the
            // runner's collision radius. A rock spur must not kick us out.
            float outside=Radius+BlazePhysicsEngine.RUNNER_RADIUS_U+3;
            float limit=float.MaxValue;
            for(int i=-18;i<=18;i++)
            {
                float dy=outside*i/18;
                ClimbRoute.Bounds(y+dy,out l,out r);
                float dx=Mathf.Sqrt(Mathf.Max(0,outside*outside-dy*dy));
                limit=Mathf.Min(limit,(Side>0?r:-l)-dx);
            }
            Center=new Vector2(Side*limit,y);
            phase=Phase.Waiting;
            ticks=0;
            Perfect=passingThrough=false;
        }

        internal void Locate(float y,int offset,float lava,bool openingEcho)
        {
            if(disabled || Orbiting) return;
            if(Released)
            {
                if(++ticks<FadeTicks) return;
                phase=Phase.Dormant;
                Perfect=false;
            }
            int h=ClimbRoute.Meters(y,offset);
            int m=h<SecondMeters-100 ? FirstMeters : h<ThirdMeters-100 ? SecondMeters :
                h<RepeatMeters-100 ? ThirdMeters : RepeatMeters+((h+100-RepeatMeters)/Interval)*Interval;
            // Leave the opening free of tap timing unless the player already
            // completed the purple rebound. The 900 m ring is available to all.
            if (m==FirstMeters && !openingEcho) return;
            if(m<=lastUsed || Mathf.Abs(h-m)>90)
            {
                phase=Phase.Dormant;
                return;
            }
            if(!Ready || m!=Meters) Place(m,ClimbRoute.StartY+(m-offset)*10);
            if(lava>=SafeLavaY)
            {
                lastUsed=m;
                phase=Phase.Dormant;
            }
        }

        internal float SafeLavaY => Center.y-Radius-BlazePhysicsEngine.LavaFootOffset-8;

        internal bool TryEnter(Vector2 from,Vector2 to,bool rushing)
        {
            if(!Ready) return false;
            // A rush ending inside the ring still gets a clean exit.
            if(passingThrough)
            {
                passingThrough=(to-Center).sqrMagnitude<=Radius*Radius;
                return false;
            }
            if(Mathf.Abs(to.y-Center.y)>Radius+32) return false;
            var delta=to-from;
            float t=Mathf.Clamp01(Vector2.Dot(Center-from,delta)/Mathf.Max(.0001f,delta.sqrMagnitude));
            Vector2 p=from+t*delta;
            // Skimming the glow along the cliff should not steal a jump.
            if((p-Center).sqrMagnitude>Radius*Radius) return false;
            if(rushing) { passingThrough=true; return false; }
            ClimbRoute.Bounds(p.y,out float l,out float r);
            if((p.x-(l+r)*.5f)*Side<10) return false;
            phase=Phase.Orbit;
            lastUsed=Meters;
            ticks=0;
            entry=to;
            return true;
        }

        internal Vector2 Advance(out bool gold,out bool auto)
        {
            ticks++;
            gold=ticks==GoldTick;
            auto=ticks>=ExitTick;
            // Ease from the exact contact point onto the rotating rim.
            return Vector2.Lerp(entry,Point(Age),Mathf.SmoothStep(0,1,Age/.20f));
        }

        internal Vector2 Release(Vector2 p,float gravity)
        {
            Perfect=InGold;
            bool early=ticks<GoldTick;
            bool auto=ticks>=ExitTick;
            phase=Phase.Exit;
            ReleasePoint=p;
            ticks=0;
            // Pick a free lane at the apex. The power jump stays on its
            // own side of an upcoming divider instead of hitting the pillar.
            float rise=Perfect ? PerfectRise : auto ? 300 : early ? 310 : 345;
            float vy=Mathf.Sqrt(2*gravity*rise);
            float top=p.y+rise;
            ClimbRoute.Bounds(top,out float l,out float r);
            if(ClimbRoute.Fork(top))
            {
                if(Side<0) r=178;
                else l=222;
            }
            float x=Mathf.Lerp(l,r,early ? .5f-.28f*Side : .5f);
            const float dt=BlazePhysicsEngine.FIXED_DT,drag=BlazePhysicsEngine.AirDrag;
            float travel=dt*drag*(1-Mathf.Pow(drag,vy/(gravity*dt)))/(1-drag);
            float vx=(x-p.x)/travel;
            if(early) vx=-Side*Mathf.Clamp(-Side*vx,115,275);
            return new Vector2(Mathf.Clamp(vx,-275,275),vy);
        }
    }

    public partial class BlazePhysicsEngine
    {
        public GravityVortex Vortex { get; }=new GravityVortex();
        public bool ShowVortexApproach => Vortex.Ready && Vortex.Meters<=GravityVortex.SecondMeters &&
            !IsInvincibleRush && !Echo.Active && !OnCord && PosU.y>=Vortex.Center.y-320 && PosU.y<Vortex.Center.y+60;

        void EnterVortex(Vector2 p,bool rushing)
        {
            if(OnCord || WallRunning || Geyser.Lifting || Echo.Active ||
                !Vortex.TryEnter(PrevPosU,p,rushing || IsInvincibleRush)) return;
            ClearCord();
            chargedTarget=null;
            VelU=Vector2.zero;
            OnActionEvent?.Invoke(RunnerActionEvent.VortexEntered,p,Vortex.Side);
        }

        void StepVortex(ref Vector2 p)
        {
            p=Vortex.Advance(out bool gold,out bool auto);
            VelU=(p-PosU)/FIXED_DT;
            if(gold) OnActionEvent?.Invoke(RunnerActionEvent.VortexGold,p,Vortex.Side);
            if(auto) ReleaseVortex(p);
        }

        void ReleaseVortex(Vector2 p)
        {
            VelU=Vortex.Release(p,Consts.gravityU);
            OnActionEvent?.Invoke(RunnerActionEvent.VortexReleased,p,Vortex.Perfect?1:0);
        }

        public bool TryReleaseVortex()
        {
            if(!Vortex.Orbiting || State!=RunState.Playing) return false;
            ReleaseVortex(PosU);
            return true;
        }
    }
}
