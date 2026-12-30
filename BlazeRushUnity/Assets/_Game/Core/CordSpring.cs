using UnityEngine;

namespace BlazeRush.Core
{
    // A single contact mode between free flight and the powered launch.
    // Sample the damped solution directly, so the response does not depend on display FPS.
    public partial class BlazePhysicsEngine
    {
        struct Contact
        {
            public CordHitResult hit;
            public float age, omega, damping, incomingX, amplitude;
            public float bottomTime, depth, returnTime;
        }

        Contact contact;
        public bool OnCord { get; private set; }
        public float CordLoad { get; private set; }
        public Vector2 CordContact => contact.hit.HitPointU;
        public float CordDepth => contact.depth;
        public bool PerfectContact => contact.hit.IsPerfect;

        void CatchCord(CordHitResult hit, ref Vector2 candidate)
        {
            if(Echo.Returning || (Practicing && Lesson!=PracticeLesson.Perfect)) hit.IsPerfect=false;
            var band = ActiveCord;
            float span = Mathf.InverseLerp(Consts.minCordLengthU, Consts.defaultMaxCordLengthU, band.LengthU);
            float offCenter = Mathf.Clamp01(hit.DistFromMidU * 2 / band.LengthU);
            float omega = Mathf.Lerp(26, 17, span) * (1 + .32f * offCenter * offCenter);
            float damping = omega * .14f;
            float bottom = Mathf.Atan(omega / damping) / omega;
            float impact = Mathf.Max(0, -VelU.y - VelU.x * Mathf.Tan(band.TiltDeg * Mathf.Deg2Rad));
            // Foot pressure preloads the band even on a gentle catch. Progressive
            // resistance limits travel on a short span and near either anchor.
            float speed = Mathf.Sqrt(impact*impact + 260*260);
            float maxTravel = Mathf.Lerp(15, 46, span) * (1 - .55f * offCenter * offCenter);
            float rawDepth = speed / omega * Mathf.Exp(-damping*bottom) * Mathf.Sin(omega*bottom);
            float depth = maxTravel * rawDepth / Mathf.Sqrt(maxTravel*maxTravel + rawDepth*rawDepth);
            contact = new Contact {
                hit=hit, omega=omega, damping=damping, bottomTime=bottom, depth=depth,
                incomingX=VelU.x, amplitude=speed / omega * depth / rawDepth,
                returnTime=Mathf.Clamp(1.1f/omega + depth*.0005f, .042f,.082f)
            };
            OnCord=true;
            OnActionEvent?.Invoke(RunnerActionEvent.CordLoaded,hit.HitPointU,0);
            StepCord((1-hit.TimeFraction)*FIXED_DT,ref candidate);
        }

        void StepCord(float dt, ref Vector2 candidate)
        {
            contact.age+=dt;
            float t=contact.age;
            float depth, speed;
            if(t < contact.bottomTime)
            {
                float a=contact.amplitude*Mathf.Exp(-contact.damping*t);
                depth=a*Mathf.Sin(contact.omega*t);
                speed=a*contact.omega*Mathf.Cos(contact.omega*t)-contact.damping*depth;
            }
            else
            {
                float u=(t-contact.bottomTime)/contact.returnTime;
                if(u>=1)
                {
                    OnCord=false;
                    CordLoad=0;
                    ResolveCordBounce(contact.hit, contact.incomingX, (u-1)*contact.returnTime, ref candidate);
                    return;
                }
                float phase=u*Mathf.PI*.5f;
                depth=contact.depth*Mathf.Cos(phase);
                speed=-contact.depth*Mathf.Sin(phase)*Mathf.PI*.5f/contact.returnTime;
            }
            CordLoad=Mathf.Clamp01(depth/contact.depth);
            candidate=contact.hit.HitPointU-Vector2.up*depth;
            VelU=Vector2.down*speed;
        }
    }
}
