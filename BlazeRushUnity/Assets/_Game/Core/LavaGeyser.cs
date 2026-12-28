using UnityEngine;

namespace BlazeRush.Core
{
    // One axis shared by the flow, the ribbon mesh and all five coins.
    public readonly struct GeyserPath
    {
        public const float Height=450;
        public readonly Vector2 Mouth;
        public readonly int Inward;
        public readonly float Slope;
        readonly float radius;

        internal GeyserPath(int height,int inward)
        {
            Inward=inward;
            float y=ClimbRoute.StartY+height;
            ClimbRoute.Bounds(y,out float l,out float r);
            // Set the throat far enough inboard to clear the ledge at the bend.
            float inset=height==LavaGeyser.SecondU ? 40 : 32;
            Mouth=new Vector2((inward>0 ? l : r)+inward*inset,y);
            radius=.175f*(r-l);
            ClimbRoute.Bounds(y+Height,out float topL,out float topR);
            // Keep the upper fringe out of the opposite lane in wide bends.
            Slope=Mathf.Clamp(((topL+topR)*.5f-Mouth.x)/Height,-.20f,.20f);
        }

        public Vector2 At(float rise) => Mouth+new Vector2(Slope*rise,rise);
        public float Radius(float rise) => Mathf.Lerp(16,radius,Mathf.Min(rise/130,(Height-rise)/130));
    }

    public sealed class LavaGeyser
    {
        public const int FirstU=7300, SecondU=13500, RepeatU=21100;
        public const int WarmupTicks=72, FlowTicks=216;
        public const float TriggerDistance=220;
        public bool Active { get; private set; }
        public int Meters { get; private set; }
        public GeyserPath Path { get; private set; }
        public int Ticks { get; private set; }
        public bool Lifting { get; private set; }
        public int ReleaseTick { get; private set; }
        public bool Spent => ReleaseTick>=0;
        public bool Erupting => Active && Ticks>=WarmupTicks && Ticks<WarmupTicks+FlowTicks;
        // A pressure front travels up the shaft. Nothing can lift ahead of it.
        public float Reach => GeyserPath.Height*Mathf.Clamp01((Ticks-WarmupTicks+1)/23f);

        // The initial two vents replace shelves. Later vents use the open
        // stretch after the wall run, 90 m below the pendulum.
        internal static bool ReplacesGate(int h) => h==FirstU+200 || h==SecondU;
        static GeyserPath PathAt(int h)
        {
            int side=h==FirstU ? 1 : h==SecondU ? -1 :
                ((h-RepeatU)/ClimbRoute.CycleU)%2==0 ? 1 : -1;
            return new GeyserPath(h,side);
        }

        internal static bool TryTrail(int h,out GeyserPath path,out float rise)
        {
            bool first=h==FirstU+200;
            bool found=ReplacesGate(h) || (h>=RepeatU && (h-RepeatU)%ClimbRoute.CycleU==0);
            path=found ? PathAt(first ? FirstU : h) : default;
            rise=first ? 200 : 60;
            return found;
        }

        internal void Reset()
        {
            Active=Lifting=false;
            Meters=0;
            Ticks=ReleaseTick=-1;
            Path=default;
        }

        internal void Advance(float y,int offset)
        {
            int local=Mathf.RoundToInt(y-ClimbRoute.StartY);
            int h=local<(FirstU+SecondU)/2 ? FirstU : local<(SecondU+RepeatU)/2 ? SecondU :
                RepeatU+Mathf.RoundToInt((local-RepeatU)/(float)ClimbRoute.CycleU)*ClimbRoute.CycleU;
            Active=local>=h-900 && local<=h+GeyserPath.Height+900;
            if(!Active) { Lifting=false; return; }
            int meters=offset+h/10;
            if(Meters!=meters)
            {
                Meters=meters;
                Path=PathAt(h);
                Ticks=ReleaseTick=-1;
                Lifting=false;
            }
            if(Ticks<0 && y<Path.Mouth.y-TriggerDistance) return;
            if(Ticks<WarmupTicks+FlowTicks+30) Ticks++;
        }

        internal Vector2 Lift(Vector2 p,Vector2 velocity,bool free)
        {
            float rise=p.y-Path.Mouth.y;
            float dx=Path.At(rise).x-p.x;
            float edge=Mathf.Abs(dx)/Path.Radius(rise);
            if(Spent || !Erupting || !free || rise<0 || rise>Reach || edge>1)
            {
                // Do not catch a second time as the player falls back through
                // the tip. A miss or a rush through an unused vent costs nothing.
                if(Lifting) ReleaseTick=Ticks;
                Lifting=false;
                return velocity;
            }
            Lifting=true;
            // Maintain upward speed against gravity, never brake a faster jump.
            // At the core 660 u/s gives ~15.5 m of coasting above the 45 m jet.
            float core=1-edge*edge;
            float up=Mathf.Max(velocity.y,Mathf.Lerp(510,660,core));
            // Gentle entrainment, not a rail. A steep crossing carries the
            // player out the far side, whereas a centred entry follows the jet.
            float aim=Path.Slope*up+dx*4.5f;
            float vx=Mathf.Lerp(velocity.x,aim,(.55f+5*core)*BlazePhysicsEngine.FIXED_DT);
            return new Vector2(vx,up);
        }
    }

    public partial class BlazePhysicsEngine
    {
        public LavaGeyser Geyser { get; }=new LavaGeyser();
        public bool ShowGeyserApproach => Geyser.Active && Geyser.Meters==LavaGeyser.FirstU/10 &&
            Geyser.Ticks<LavaGeyser.WarmupTicks && Geyser.Path.Mouth.y-PosU.y<480 && !IsInvincibleRush;

        void StepGeyser(Vector2 p)
        {
            Geyser.Advance(p.y,OffsetMeters);
            if(!Geyser.Active) return;
            if(Geyser.Ticks==0)
                OnActionEvent?.Invoke(RunnerActionEvent.GeyserWarmup,Geyser.Path.Mouth,0);
            if(Geyser.Ticks==LavaGeyser.WarmupTicks)
                OnActionEvent?.Invoke(RunnerActionEvent.GeyserErupt,Geyser.Path.Mouth,0);
            bool wasLifting=Geyser.Lifting;
            VelU=Geyser.Lift(p,VelU,!OnCord && !WallRunning && !IsInvincibleRush);
            if(!wasLifting && Geyser.Lifting)
                OnActionEvent?.Invoke(RunnerActionEvent.GeyserLift,p,Geyser.Path.Inward);
        }
    }
}
