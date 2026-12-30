using UnityEngine;

namespace BlazeRush.Gameplay
{
    // Positions are relative to the clipped row, in HUD units.
    public sealed class RunnerStrip
    {
        public const float Width=292, Height=92, Card=74, Step=Card+8;
        public float Offset { get; private set; }
        public float Limit { get; }
        public int Pressed { get; private set; } = -1;
        public bool Tracking { get; private set; }
        public int First => Mathf.FloorToInt(Offset/Step);
        public int End => Mathf.Min(count,Mathf.CeilToInt((Offset+Width)/Step));

        readonly int count;
        readonly float inset;
        Vector2 origin;
        float startOffset, velocity;
        bool dragging;

        public RunnerStrip(int count)
        {
            this.count=count;
            float span=(count-1)*Step+Card;
            Limit=Mathf.Max(0,span-Width);
            inset=Mathf.Max(0,(Width-span)*.5f);
        }

        public float Left(int i) => inset+i*Step-Offset;

        public void Focus(int index)
        {
            Cancel();
            Offset=Mathf.Clamp(index*Step+(Card-Width)*.5f,0,Limit);
        }

        public void Cancel()
        {
            Tracking=dragging=false;
            Pressed=-1;
            velocity=0;
        }

        int Hit(Vector2 point)
        {
            if(point.x<0 || point.x>=Width || point.y<0 || point.y>=Height) return -1;
            int i=Mathf.FloorToInt((point.x+Offset-inset)/Step);
            return i>=0 && i<count && point.x-Left(i)<Card ? i : -1;
        }

        public void Begin(Vector2 point)
        {
            // A tap to arrest a fast fling should not equip a passing runner.
            bool braking=Mathf.Abs(velocity)>60;
            Cancel();
            Tracking=true;
            origin=point;
            Pressed=braking ? -1 : Hit(point);
            startOffset=Offset;
        }

        public int Move(Vector2 point,float dt,bool released)
        {
            if(!Tracking) return -1;
            var delta=point-origin;
            if(delta.sqrMagnitude>7*7)
            {
                dragging=true;
                Pressed=-1;
            }
            if(dragging)
            {
                float previous=Offset;
                Offset=Mathf.Clamp(startOffset-delta.x,0,Limit);
                if(dt>0 && (!released || Offset!=previous))
                    velocity=Mathf.Lerp(velocity,(Offset-previous)/dt,1-Mathf.Exp(-24*dt));
            }
            if(!released) return -1;
            int selection=Pressed;
            Tracking=false;
            Pressed=-1;
            return selection>=0 && Hit(point)==selection ? selection : -1;
        }

        public void Scroll(float distance)
        {
            if(Tracking) return;
            velocity=0;
            Offset=Mathf.Clamp(Offset+distance,0,Limit);
        }

        public void Tick(float dt)
        {
            if(Tracking || velocity==0) return;
            float v=Mathf.Clamp(velocity,-1600,1600);
            velocity=v*Mathf.Exp(-9*dt);
            Offset=Mathf.Clamp(Offset+(v-velocity)/9,0,Limit);
            if(Offset<=0 || Offset>=Limit || Mathf.Abs(velocity)<2) velocity=0;
        }
    }
}
