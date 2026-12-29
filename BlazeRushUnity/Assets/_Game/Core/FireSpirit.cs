using UnityEngine;

namespace BlazeRush.Core
{
    // The route is independent of the runner after choosing a fork. Flight,
    // contact and fade-out all run on the same clock as the spring and lava.
    public sealed class FireSpirit
    {
        public const int FirstMeters=366, RepeatMeters=1885, DistanceMeters=120;
        public const float Radius=17, BonusRiseU=700;
        const int LeadMeters=14, Interval=ClimbRoute.CycleU/10;
        enum Phase { Dormant, Flight, Catch, Escape }
        Phase phase;
        int ticks,duration;
        bool disabled;
        public bool Active => phase!=Phase.Dormant;
        public bool Flying => phase==Phase.Flight;
        public bool Caught => phase==Phase.Catch;
        public bool Escaping => phase==Phase.Escape;
        public int Meters { get; private set; }
        public int Side { get; private set; }
        public Vector2 Origin { get; private set; }
        public Vector2 Center { get; private set; }
        public Vector2 Velocity { get; private set; }
        public float Age => ticks*BlazePhysicsEngine.FIXED_DT;
        public float BodyScale => Mathf.SmoothStep(.46f,1,Age/.19f);
        internal bool LiftPending { get; private set; }
        internal float GateY => Origin.y+(Meters==FirstMeters?840:650);

        internal void Reset(bool endless)
        {
            disabled=!endless;
            phase=Phase.Dormant;
            LiftPending=false;
            ticks=duration=Meters=Side=0;
            Origin=Center=Velocity=default;
        }

        public void DisableForRun() => Reset(false);

        internal void Rebase(Vector2 delta)
        {
            if(!Active) return;
            Origin-=delta;
            Center-=delta;
        }

        internal bool TryAppear(Vector2 runner,int offset)
        {
            if(disabled || Active || LiftPending) return false;
            int height=ClimbRoute.Meters(runner.y,offset);
            int start=height<RepeatMeters-LeadMeters ? FirstMeters :
                RepeatMeters+(height+LeadMeters-RepeatMeters)/Interval*Interval;
            // Remember the last encounter even after its effects have faded.
            if(start<=Meters || height<start-LeadMeters || height>start) return false;
            Meters=start;
            Side=(start==FirstMeters || runner.x<200) ? -1 : 1;
            float y=ClimbRoute.StartY+10*(start-offset);
            ClimbRoute.Bounds(y,out float l,out float r);
            Origin=Center=new Vector2(Side<0?l:r,y);
            Velocity=Vector2.zero;
            // The first encounter gives time for two or three strokes. On
            // later laps stay a little faster than the rising lava.
            float speed=start==FirstMeters ? 250 : ClimbRoute.ChaseSpeed(start)+72;
            duration=Mathf.RoundToInt(DistanceMeters*10/(speed*BlazePhysicsEngine.FIXED_DT));
            ticks=0;
            phase=Phase.Flight;
            return true;
        }

        // A broad S on the first bend. In the split shaft stay entirely
        // on the chosen side until the divider ends, then track the actual
        // gate opening, including its motion while passing through the slab.
        Vector2 At(float rise,BrittleRockPlate gate)
        {
            float y=Origin.y+rise;
            ClimbRoute.Bounds(y,out float l,out float r);
            bool first=Meters==FirstMeters;
            float gateX=gate!=null ? gate.GapCenterX : first ? r-46 : (l+r)*.5f;
            float x;
            if(first)
            {
                float u=Mathf.SmoothStep(.12f,.59f,Mathf.InverseLerp(105,326,rise));
                u=Mathf.SmoothStep(u,.22f,Mathf.InverseLerp(326,490,rise));
                x=Mathf.SmoothStep(Mathf.Lerp(l,r,u),gateX,Mathf.InverseLerp(490,755,rise));
            }
            else
            {
                float lane=.45f-.19f*Mathf.Cos(rise*.018f);
                x=Side<0 ? Mathf.Lerp(l,178,lane) : Mathf.Lerp(r,222,lane);
                x=Mathf.SmoothStep(x,gateX,Mathf.InverseLerp(500,608,rise));
            }
            float past=y-GateY;
            float back=Mathf.Lerp(l,r,.5f+Side*.27f);
            x=Mathf.SmoothStep(x,back,Mathf.InverseLerp(48,first?338:310,past));
            if(!first) x=Mathf.SmoothStep(x,Mathf.Lerp(l,r,.5f-Side*.17f),Mathf.InverseLerp(310,540,past));
            if(ClimbRoute.Fork(y))
            {
                if(Side<0) r=178;
                else l=222;
            }
            // Ignore small rock spurs in the flight path. Blend back to
            // exact gap tracking before reaching the moving stone.
            float follow=Mathf.SmoothStep(1,.16f,Mathf.InverseLerp(35,115,Mathf.Abs(past)));
            x=Mathf.Lerp(Center.x,x,follow);
            x=Mathf.Clamp(x,l+Radius+2,r-Radius-2);
            return new Vector2(Mathf.SmoothStep(Origin.x,x,rise/54),y);
        }

        internal void Advance(BrittleRockPlate gate)
        {
            ticks++;
            if(!Flying)
            {
                if(ticks>=(Caught?102:54)) phase=Phase.Dormant;
                return;
            }
            float t=ticks/(float)duration;
            float rise=DistanceMeters*10*t+32*Mathf.Sin(2*Mathf.PI*t);
            var p=At(rise,gate);
            Velocity=Vector2.Lerp(Velocity,(p-Center)/BlazePhysicsEngine.FIXED_DT,.24f);
            Center=p;
        }

        internal void Finish(bool caught,float floor)
        {
            if(!caught && ticks<duration && Center.y+Radius>floor) return;
            LiftPending=caught;
            phase=caught ? Phase.Catch : Phase.Escape;
            ticks=0;
        }

        internal void ConsumeLift() => LiftPending=false;
    }

    public partial class BlazePhysicsEngine
    {
        public FireSpirit Spirit { get; }=new FireSpirit();

        BrittleRockPlate SpiritGate()
        {
            foreach(var gate in RockPlates)
                if(gate.GapHalfWidth>0 && Mathf.Abs(gate.Y-Spirit.GateY)<1) return gate;
            return null;
        }

        void StepSpirit()
        {
            if(Spirit.TryAppear(PosU,OffsetMeters))
            {
                OnActionEvent?.Invoke(RunnerActionEvent.SpiritAppeared,Spirit.Origin,Spirit.Side);
                return;
            }
            if(Spirit.Active)
            {
                Vector2 from=Spirit.Center-PrevPosU;
                Spirit.Advance(Spirit.Flying?SpiritGate():null);
                if(Spirit.Flying)
                {
                    Vector2 to=Spirit.Center-PosU;
                    // Only the solid face counts. Use relative motion of both
                    // bodies, including a rush crossing between fixed ticks.
                    float radius=FireSpirit.Radius*Spirit.BodyScale;
                    bool touch=Mathf.Abs(to.y)<110 && CoinBody.Touches(from,to,1,radius);
                    Spirit.Finish(touch,ChaserYU);
                    if(touch) OnActionEvent?.Invoke(RunnerActionEvent.SpiritCaught,Spirit.Center,Spirit.Side);
                }
            }
            // Do not interrupt the current spring compression or truncate a
            // faster boost. Redeem the single lift on the first free tick.
            if(!Spirit.LiftPending || OnCord || IsInvincibleRush || WallRunning) return;
            Spirit.ConsumeLift();
            ClearCord();
            float vy=Mathf.Max(VelU.y,0);
            VelU=new Vector2(VelU.x*.32f,Mathf.Sqrt(vy*vy+2*Consts.gravityU*FireSpirit.BonusRiseU));
            // Only the gate on this route can be pierced by the reward.
            // The next rivet gate and all other hazards retain their rules.
            var target=SpiritGate();
            if(target!=null && !target.IsSmashed && PosU.y<target.Y-BrittleRockPlate.ContactOffset)
                chargedTarget=target;
        }
    }
}
