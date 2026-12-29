using UnityEngine;

namespace BlazeRush.Core
{
    // A hand-drawn launch and one reflected return share one collision slot.
    // The violet preview cannot intercept the runner on the first descent.
    public sealed class EchoCord
    {
        public const float RiseU=230, MinTilt=5;
        const int LoopStart=3124, Interval=ClimbRoute.CycleU/10;
        public int Meters { get; private set; }
        public float BaseY { get; private set; }
        public bool InZone { get; private set; }
        public bool Armed { get; private set; }
        public bool Returning { get; private set; }
        public bool Active => Armed || Returning;
        public bool Spent => Meters>0 && Meters<=lastUsed;
        public PlasmaCordSegment Mirror { get; private set; }
        public float FirstTime { get; private set; }
        public float SecondTime { get; private set; }
        public Vector2 FirstPoint { get; private set; }
        public Vector2 SecondPoint { get; private set; }
        int lastUsed;
        bool disabled;

        // Only use open stretches. Keep the echo below the next rivets,
        // the entrance to the fork and the start of the crosswind.
        float Bottom => BaseY-(Meters==69 ? 240 : 120);
        float Top => BaseY+(Meters==69 ? 300 : 120);
        internal bool CanDraw(float y) => InZone && !Spent && y>=Bottom && y<=Top+190;

        internal void Reset(bool endless)
        {
            Cancel();
            disabled=!endless;
            Meters=lastUsed=0;
            BaseY=0;
            InZone=false;
            FirstTime=SecondTime=-1;
            FirstPoint=SecondPoint=default;
        }

        public void DisableForRun() => Reset(false);

        internal void Locate(float y,int offset)
        {
            if(disabled || Active) return;
            float local=(y-ClimbRoute.StartY)*.1f;
            int h=local<450 ? 69 : local<1300 ? 872 : local<2450 ? 1772 :
                LoopStart+Mathf.Max(0,Mathf.RoundToInt((local-LoopStart)/Interval))*Interval;
            int absolute=h+offset;
            if(absolute!=Meters)
            {
                Meters=absolute;
                BaseY=ClimbRoute.StartY+h*10;
                FirstTime=SecondTime=-1;
            }
            InZone=y>=BaseY-720 && y<=BaseY+1150;
        }

        internal void Preview(PlasmaCordSegment cord,float y,int offset)
        {
            Cancel();
            Locate(y,offset);
            var mid=(cord.PointA+cord.PointB)*.5f;
            if(!InZone || Spent || cord.RivetGate!=null || Mathf.Abs(cord.TiltDeg)+.01f<MinTilt ||
                mid.y<Bottom || mid.y>Top) return;

            // Reflect in the shaft, with a lateral offset for a stroke near
            // the middle. The endpoints are fixed once the stroke is finished.
            float upper=mid.y+RiseU;
            Vector2 half=mid-cord.PointA;
            half.y=-half.y;
            ClimbRoute.Bounds(mid.y,out float startL,out float startR);
            ClimbRoute.Bounds(upper,out float endL,out float endR);
            // Centre the opening demonstration on the screen. Follow the
            // local centreline on the curved, narrower parts of the course.
            float origin=Meters==69 ? 180 : (startL+startR)*.5f;
            float axis=Meters==69 ? 180 : (endL+endR)*.5f;
            float side=Mathf.Sign(cord.TiltDeg);
            float reach=Mathf.Max(side*(origin-mid.x),Mathf.Min(60,(endR-endL)*.22f));
            float x=axis+side*reach;
            // Keep the caps clear even when the longest cord spans a bend.
            float left=endL,right=endR;
            for(int k=-1;k<=1;k+=2)
            {
                ClimbRoute.Bounds(upper+k*half.y,out float l,out float r);
                left=Mathf.Max(left,l);
                right=Mathf.Min(right,r);
            }
            float scale=Mathf.Min(1,(right-left-16)/(2*half.x));
            half*=scale;
            cord.LengthU*=scale;
            float min=left+8+half.x,max=right-8-half.x;
            Vector2 center=new Vector2(Mathf.Clamp(x,min,max),upper);
            cord.PointA=center-half;
            cord.PointB=center+half;
            cord.TiltDeg=-cord.TiltDeg;
            Mirror=cord;
            Armed=true;
        }

        // Limit overshoot at take-off, especially on a perfect catch. There
        // is no steering in flight and a shallow or outward launch can miss.
        internal float LimitTravel(Vector2 point,float vx,float vy,float gravity)
        {
            float side=-Mathf.Sign(Mirror.TiltDeg);
            Vector2 center=(Mirror.PointA+Mirror.PointB)*.5f;
            float toward=(center.x-point.x)*side;
            if(toward<=0 || vx*side<=0) return vx;
            float d=vy*vy-2*gravity*(center.y-point.y);
            if(d<=0) return vx;
            float seconds=(vy+Mathf.Sqrt(d))/gravity;
            // Sum the geometric sequence of damped horizontal velocities.
            const float dt=BlazePhysicsEngine.FIXED_DT, drag=BlazePhysicsEngine.AirDrag;
            float travel=dt*drag*(1-Mathf.Pow(drag,seconds/dt))/(1-drag);
            float far=toward+(Mirror.PointB.x-center.x)*.68f;
            return side*Mathf.Min(vx*side,far/travel);
        }

        internal void Cancel()
        {
            Armed=Returning=false;
            Mirror=default;
        }

        internal void Launch(Vector2 point,float time,bool rush,ref PlasmaCordSegment cord)
        {
            if(Armed)
            {
                lastUsed=Meters;
                if(rush) { Cancel(); return; }
                FirstTime=time;
                FirstPoint=point;
                Armed=false;
                Returning=true;
                cord=Mirror;
            }
            else if(Returning)
            {
                SecondTime=time;
                SecondPoint=point;
                Cancel();
            }
        }

        internal void Rebase(Vector2 delta)
        {
            BaseY-=delta.y;
            FirstPoint-=delta;
            SecondPoint-=delta;
            if(!Active) return;
            var m=Mirror;
            m.PointA-=delta;
            m.PointB-=delta;
            Mirror=m;
        }
    }

    public partial class BlazePhysicsEngine
    {
        public EchoCord Echo { get; }=new EchoCord();
        public bool ShowEchoApproach => Endless && !OnCord && !IsInvincibleRush && !WallRunning &&
            !Echo.Active && Echo.CanDraw(PosU.y);

        public void ClearCord()
        {
            ActiveCord=default;
            Echo.Cancel();
        }

        void StepEcho()
        {
            if(Echo.Active && !OnCord)
            {
                float a=ActiveCord.PointA.y,b=ActiveCord.PointB.y;
                // Lava can overtake the violet cord before the runner comes
                // back down. Stop promising a catch once both caps are lost.
                if((VelU.y<=0 && PosU.y<Mathf.Min(a,b)-8) ||
                    (Echo.Returning && ChaserYU+LavaFootOffset>=Mathf.Max(a,b)+8))
                    ClearCord();
            }
            Echo.Locate(PosU.y,OffsetMeters);
        }
    }
}
