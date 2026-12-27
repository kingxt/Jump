using UnityEngine;

namespace BlazeRush.Core
{
    // Wait for release so the second touch can still turn into a cord.
    public struct BoostTap
    {
        bool tracking, waiting, meter;
        float started, lastTap;
        Vector2 origin, lastPoint;

        public void Begin(Vector2 point,float time,bool onMeter=false)
        {
            tracking=true;
            meter=onMeter;
            started=time;
            origin=point;
        }

        public bool Sample(Vector2 point,float time,bool released,bool onMeter=false)
        {
            if(!tracking) return false;
            if(time-started>.22f || (point-origin).sqrMagnitude>12*12)
            {
                this=default;
                return false;
            }
            if(!released) return false;
            tracking=false;
            if((meter && onMeter) || (waiting && time-lastTap<=.32f && (point-lastPoint).sqrMagnitude<=52*52))
            {
                this=default;
                return true;
            }
            waiting=true;
            lastTap=time;
            lastPoint=point;
            return false;
        }
    }
}
