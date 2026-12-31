using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    // Poses use the prefab's local joint axes. Simulation owns world motion.
    internal sealed class FireSwallowMotion
    {
        readonly Transform hips, chest, head, compass;
        readonly RunnerId runner;
        readonly Transform sealFingers;
        readonly Transform[] lamps;
        readonly Transform tail, tailTip, needle;
        bool Hopper => runner==RunnerId.Dongdong;
        readonly Transform[,] tails = new Transform[2,6];
        readonly Side[] sides = new Side[2];
        readonly SkinnedMeshRenderer skin;
        readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        static readonly int Charge = Shader.PropertyToID("_Charge");
        RunnerActionEvent trick;
        Quaternion transitionFrom;
        float time, elapsed, duration, heading, sail, descent, air, offset, lift;
        float slashAge;
        public ClimbArena.BladeArc Slash { get; private set; }
        bool fresh, lastShowcase, previewing;

        sealed class Side
        {
            public Transform arm, elbow, wrist, thigh, knee, foot, wing, ear, puff;
        }

        public FireSwallowMotion(SkinnedMeshRenderer renderer, RunnerId runner)
        {
            this.runner=runner;
            skin = renderer;
            var bones = skin.bones;
            Transform Joint(string name) => System.Array.Find(bones, b => b.name == name);
            hips = Joint("Hips"); chest = Joint("Chest"); head = Joint("Head"); compass = Joint("Core");
            if(Hopper)
            {
                tail=Joint("Tail"); tailTip=Joint("TailTip"); needle=Joint("Needle");
            }
            if(runner==RunnerId.Akari)
                lamps=new[] { Joint("Lamp0"), Joint("Lamp1"), Joint("Lamp2") };
            if(runner==RunnerId.Saku) sealFingers=Joint("SealFingers");
            for (int i=0; i<2; i++)
            {
                string side = i==0 ? "R" : "L";
                sides[i] = new Side {
                    arm=Joint("UpperArm"+side), elbow=Joint("Forearm"+side), wrist=Joint("Hand"+side),
                    thigh=Joint("Thigh"+side), knee=Joint("Shin"+side), foot=Joint("Foot"+side),
                    wing=Joint("Wing"+side)
                };
                if(Hopper)
                {
                    sides[i].ear=Joint("Ear"+side);
                    sides[i].puff=Joint("Puff"+side);
                    continue;
                }
                for (int j=0; j<6; j++) tails[i,j] = Joint($"Scarf{i}_{j}");
            }
            Reset();
        }

        // Orthographic gameplay camera. Keep the contact samples inside the
        // skinned body, excluding the scarf, wings, hair and effects.
        public void CaptureCoinBody(CoinContact body, Transform root)
        {
            body.Clear();
            Vector3 origin=root.position;
            float scale=root.lossyScale.x*Configs.ConfigLoader.WORLD_TO_U;
            Vector2 Project(Vector3 p) => (p-origin)*Configs.ConfigLoader.WORLD_TO_U;
            void Joint(Transform bone,float radius) => body.Add(Project(bone.position),radius*scale);
            void Mid(Transform a,Transform b,float radius) =>
                body.Add(Project((a.position+b.position)*.5f),radius*scale);

            Joint(hips,Hopper ? .123f : .075f);
            Joint(chest,.08f);
            Mid(chest,head,.085f);
            Joint(head,.065f);
            body.Add(Project(head.TransformPoint(0,Hopper ? .127f : .08f,0)),(Hopper ? .119f : .083f)*scale);
            foreach (var limb in sides)
            {
                Joint(limb.arm,.035f);
                Mid(limb.arm,limb.elbow,.035f);
                Joint(limb.elbow,.03f);
                Mid(limb.elbow,limb.wrist,.03f);
                Joint(limb.wrist,.035f);
                Mid(limb.thigh,limb.knee,.045f);
                Joint(limb.knee,.04f);
                Mid(limb.knee,limb.foot,.035f);
                Joint(limb.foot,.04f);
                body.Add(Project(limb.foot.TransformPoint(0,-.04f,-.045f)),.042f*scale);
            }
        }

        public void Reset()
        {
            if(lamps!=null) SetLights(0);
            if(sealFingers) sealFingers.localRotation=Quaternion.Euler(0,0,-68);
            trick=RunnerActionEvent.None;
            slashAge=-1;
            Slash=default;
            time=elapsed=duration=sail=descent=offset=lift=0;
            heading=1;
            air=-1;
            previewing=false;
            fresh=true;
        }

        public void Trigger(RunnerActionEvent action)
        {
            // The sword has its own clock so a strike can overlap a flip or recoil.
            if(runner==RunnerId.Saku && action is RunnerActionEvent.BrittleRockBlocked
                or RunnerActionEvent.BrittleRockSmashed or RunnerActionEvent.HammerHit
                or RunnerActionEvent.HammerSmashed or RunnerActionEvent.BoulderHit
                or RunnerActionEvent.BoulderSmashed or RunnerActionEvent.CrystalHit
                or RunnerActionEvent.CrystalShattered)
                slashAge=0;

            switch(action)
            {
                case RunnerActionEvent.WallRunStarted:
                case RunnerActionEvent.WallRunEnded:
                    transitionFrom=hips.localRotation;
                    duration=.38f;
                    break;
                case RunnerActionEvent.CordLoaded: duration=0; break;
                case RunnerActionEvent.VortexEntered:
                case RunnerActionEvent.VortexReleased:
                case RunnerActionEvent.GeyserLift:
                    transitionFrom=hips.localRotation;
                    duration=.12f;
                    break;
                case RunnerActionEvent.CrystalHit:
                case RunnerActionEvent.BoulderHit:
                case RunnerActionEvent.HammerHit:
                    action=RunnerActionEvent.HammerHit;
                    duration=.36f;
                    break;
                case RunnerActionEvent.BounceGood: duration=.53f; break;
                case RunnerActionEvent.BouncePerfect: duration=.61f; break;
                case RunnerActionEvent.WallKickLeft:
                case RunnerActionEvent.WallKickRight: duration=.37f; break;
                case RunnerActionEvent.JetWingTriggered:
                case RunnerActionEvent.OverdriveTriggered: duration=0; break;
                default: return;
            }
            elapsed=0; trick=action;
        }

        static float Ease(float a,float b,float v) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,v));
        static void Rotate(Transform t,float x,float y,float z,float weight)
        {
            t.localRotation=Quaternion.Slerp(t.localRotation,Quaternion.Euler(x,y,z),weight);
        }

        // Let the ears lag the landing and curl the tail clear of the spring.
        void PoseHopper(float wind,float press,float yaw,float burst,int wall,float follow)
        {
            float beat=Mathf.Sin(time*5);
            Rotate(tail,-14*wind+5*beat,yaw+9*beat,0,follow);
            Rotate(tailTip,-21*wind+10*Mathf.Sin(time*5-1),0,0,follow);
            Rotate(needle,0,0,-36+18*beat-30*burst,follow);
            for(int i=0;i<2;i++)
            {
                int s=i*2-1;
                var limb=sides[i];
                float flick=Mathf.Sin(time*6-i*1.5f);
                float fold=wall==s ? 28 : 0;
                Rotate(limb.ear,wind*17+fold+5*flick,s*(7*flick-8),-s*(press*26+5*flick),follow);
                limb.puff.localScale=Vector3.one*Mathf.Max(.001f,burst);
            }
        }

        void SetLights(int count)
        {
            for(int i=0;i<lamps.Length;i++)
                lamps[i].localScale=Vector3.one*(i<count ? 1f : .001f);
        }

        // The sash fins hang along local -Y. Lift them away from the legs
        // as the runner falls, with a travelling ripple from knot to tip.
        void Swim(int i,float liftAngle,float spread,float follow)
        {
            int sign=i*2-1;
            for(int j=0;j<6;j++)
            {
                float wave=Mathf.Sin(8*time-.88f*j+1.3f*i);
                float pitch=j==0 ? -liftAngle : 4*wave;
                float flare=j==0 ? sign*spread : sign*3*wave;
                Rotate(tails[i,j],pitch,0,flare,follow);
            }
        }

        // The selection screen presents the same skin at rest. Reset all animated
        // joints when leaving, even if the following page has a frozen clock.
        internal const float LanternTurnEnd=1.55f;
        public void Preview(float dt)
        {
            if (!previewing) { Reset(); previewing=true; }
            time+=dt;
            float wave=Mathf.Sin(time*2.4f);
            float turn=Ease(0,.76f,time);
            bool mio=runner==RunnerId.Mio;
            float fan=0;
            if(lamps!=null)
            {
                // Hold the back view long enough to see each window light up.
                turn=.53f*Ease(0,.43f,time)+.47f*Ease(1.11f,LanternTurnEnd,time);
                SetLights(time<.27f ? 0 : time<.46f ? 1 : time<.65f ? 2 : 3);
                fan=Ease(.65f,.86f,time)*(1-Ease(1.04f,1.31f,time));
                properties.SetFloat(Charge,.35f);
                skin.SetPropertyBlock(properties);
            }
            float greet=Hopper ? Ease(.72f,1.16f,time)*(1-Ease(2.3f,2.77f,time)) : 0;
            float seal=runner==RunnerId.Saku ? Ease(.56f,1.02f,time)*(1-Ease(2.4f,2.9f,time)) : 0;
            if(sealFingers) sealFingers.localRotation=Quaternion.Euler(0,0,-68*(1-seal));
            float listen=mio ? Ease(.65f,1.1f,time)*(1-Ease(1.8f,2.35f,time)) : 0;
            hips.localPosition=Vector3.zero;
            hips.localRotation=Quaternion.Euler(0,360*turn-16+wave*4,0);
            chest.localRotation=Quaternion.Euler(wave*1.6f,3,-2);
            head.localRotation=Quaternion.Euler((mio?2:6)+wave*2-5*seal,8,-3-10*listen+5*seal);
            if(lamps!=null)
                head.localRotation=Quaternion.Euler(1+wave*2,-6,-4+wave*2);
            if(Hopper)
            {
                head.localRotation=Quaternion.Euler(wave*2,10,-6*greet);
                PoseHopper(0,0,-45,0,0,1);
            }
            compass.localScale=Vector3.one;
            for(int i=0;i<2;i++)
            {
                int s=i*2-1;
                var limb=sides[i];
                float lift=i==1 ? listen : 0;
                limb.arm.localRotation=Quaternion.Euler(10+lift*101,0,s*(14+wave*2+lift*37));
                limb.elbow.localRotation=Quaternion.Euler(12+lift*112,0,-s*(5+lift*19));
                limb.wrist.localRotation=runner==RunnerId.Saku && i==0
                    ? Quaternion.Euler(-38,44,0) : Quaternion.identity;
                if(i==1 && seal>0)
                {
                    Rotate(limb.arm,87,0,7,seal);
                    Rotate(limb.elbow,95,0,-16,seal);
                    Rotate(limb.wrist,0,81,0,seal);
                }
                limb.thigh.localRotation=Quaternion.Euler(4*s,0,6*s);
                limb.knee.localRotation=Quaternion.Euler(-5,0,0);
                limb.foot.localRotation=Quaternion.Euler(0,-s*10,0);
                limb.wing.localScale=Vector3.one*.001f;
                if(lamps!=null)
                {
                    limb.wing.localScale=Vector3.one*Mathf.Max(.001f,fan);
                    limb.wing.localRotation=Quaternion.Euler(0,0,s*wave*5);
                    Swim(i,9+3*wave,4+5*wave+fan*14,1);
                    continue;
                }
                if(Hopper)
                {
                    float raise=i==1 ? greet : 0;
                    limb.arm.localRotation=Quaternion.Euler(9+15*raise,0,s*(6+73*raise));
                    limb.elbow.localRotation=Quaternion.Euler(6+10*raise,0,s*raise*(37+17*Mathf.Sin(time*13)));
                    float tap=Mathf.Max(0,Mathf.Cos((time-1.4f)*16))*greet;
                    limb.foot.localRotation=Quaternion.Euler(i==0 ? tap*16 : 0,-s*9,0);
                    continue;
                }
                for(int j=0;j<6;j++)
                {
                    float ripple=Mathf.Sin(time*4-j*.9f+i)*6;
                    if(runner==RunnerId.Saku)
                    {
                        // The split sash starts at the hip, clear of the knees.
                        tails[i,j].localRotation=Quaternion.Euler(0,j==0?-37-i*20:0,
                            j==0?-58+i*21+ripple:1.4f*ripple);
                        continue;
                    }
                    float sweep=mio ? -90+s*67 : -135-i*11;
                    tails[i,j].localRotation=Quaternion.Euler(0,j==0?sweep:0,ripple-(j==0?10+i*12:0));
                }
            }
        }

        // Run in the wall's tangent plane. During stance lock the sole to a
        // world-space foothold. During recovery fold the shin under the thigh.
        void RunAlongWall(int inward,float distance,float follow)
        {
            float cycle=distance/(2*BlazePhysicsEngine.WallStride);
            float bob=Mathf.Cos(cycle*4*Mathf.PI);
            float unitsPerLocal=skin.transform.lossyScale.x*Configs.ConfigLoader.WORLD_TO_U;
            // Hopper's thigh starts .138 below the pelvis, with two .15 leg segments.
            float depth=WallRunZone.HipInset/unitsPerLocal-.072f-(Hopper ? .138f : 0);
            float legLength=Hopper ? .30f : .438f;
            if(Hopper) PoseHopper(.6f,0,-34*inward,0,inward,follow);
            offset=0;
            heading=inward;
            descent=sail=0;
            hips.localPosition=Vector3.zero;
            var run=Quaternion.AngleAxis(-90*inward,Vector3.forward)*Quaternion.Euler(0,80*inward,0);
            hips.localPosition=Vector3.right*(inward*(.034f-.050f*bob));
            hips.localRotation=Quaternion.Slerp(transitionFrom,run,Ease(0,.085f,elapsed));
            Rotate(chest,-23-4*bob,12*Mathf.Sin(cycle*2*Mathf.PI),0,follow);
            Rotate(head,-10+3*bob,-12*inward,0,follow);
            for(int i=0;i<2;i++)
            {
                Side limb=sides[i];
                float phase=Mathf.Repeat(cycle+i*.5f+.075f,1);
                float recover=Mathf.Clamp01((phase-.15f)/.85f);
                float reach=BlazePhysicsEngine.WallStride*.15f/unitsPerLocal;
                float forward=phase<=.15f ? reach*(1-2*phase/.15f) :
                    reach*(-Mathf.Cos(recover*Mathf.PI)-.43f*Mathf.Sin(recover*Mathf.PI*2));
                float drop=depth-(Hopper ? .136f : .20f)*Mathf.Sin(recover*Mathf.PI)-.016f*bob;
                float bend=Mathf.Acos(Mathf.Clamp01(Mathf.Sqrt(drop*drop+forward*forward)/legLength))*Mathf.Rad2Deg;
                float thigh=Mathf.Atan2(forward,drop)*Mathf.Rad2Deg+bend;
                int s=i*2-1;
                limb.thigh.localRotation=Quaternion.Euler(thigh,0,s*3);
                limb.knee.localRotation=Quaternion.Euler(-2*bend,0,0);
                limb.foot.localRotation=Quaternion.Euler(2*bend-thigh-40*Mathf.Sin(recover*Mathf.PI),0,0);
                float swing=Mathf.Sin((phase+.04f)*Mathf.PI*2);
                Rotate(limb.arm,-19+74*swing,0,s*13,follow);
                Rotate(limb.elbow,82+16*swing,0,-s*8,follow);
                Rotate(limb.wrist,7,0,0,follow);
                limb.wing.localScale=Vector3.one*.001f;
                if(lamps!=null) { Swim(i,32,2,follow); continue; }
                if(Hopper) continue;
                for(int j=0;j<6;j++)
                {
                    float wave=Mathf.Sin(time*21-j*1.14f+i)*7;
                    Rotate(tails[i,j],0,j==0 ? -90+s*13 : 0,j==0 ? -29+i*14 : wave,follow);
                }
            }
            compass.localScale=Vector3.one*(1.08f+.08f*bob);
            properties.SetFloat(Charge,.62f+.25f*bob);
            skin.SetPropertyBlock(properties);
            fresh=false;
        }

        // Tuck into the turn and extend the leading arm as the gold arc
        // approaches. The pelvis tracks the tangent of the mirrored orbit.
        void Orbit(GravityVortex vortex,float follow)
        {
            int side=vortex.Side;
            float t=vortex.Age;
            Vector2 radius=vortex.Point(t)-vortex.Center;
            float roll=-side*Mathf.Atan2(radius.y,-side*radius.x)*Mathf.Rad2Deg;
            float reach=Ease(GravityVortex.GoldStart-.18f,GravityVortex.GoldStart,t);
            float curl=1-reach;
            offset=descent=sail=0;
            heading=-side;
            hips.localPosition=Vector3.Lerp(hips.localPosition,Vector3.zero,follow);
            var turn=Quaternion.AngleAxis(roll,Vector3.forward)*Quaternion.Euler(9*curl,27*side,0);
            hips.localRotation=Quaternion.Slerp(transitionFrom,turn,Ease(0,.18f,t));
            Rotate(chest,-9-26*curl,-12*side,6*side,follow);
            Rotate(head,9+6*reach,-18*side,5*side,follow);
            if(Hopper) PoseHopper(-1,0,28*side,0,0,follow);
            for(int i=0;i<2;i++)
            {
                int s=i*2-1;
                bool lead=side==s;
                var limb=sides[i];
                Rotate(limb.arm,lead?46+76*reach:-26,0,s*(lead?29:42),follow);
                Rotate(limb.elbow,16+57*curl,0,-s*9,follow);
                Rotate(limb.wrist,8,0,0,follow);
                Rotate(limb.thigh,lead?27+42*curl:4+82*curl,0,s*10,follow);
                Rotate(limb.knee,lead?-45-69*curl:-12-99*curl,0,0,follow);
                Rotate(limb.foot,12-25*reach,-s*7,0,follow);
                limb.wing.localScale=Vector3.one*.001f;
                if(lamps!=null) { Swim(i,52,6,follow); continue; }
                if(Hopper) continue;
                for(int j=0;j<6;j++)
                {
                    float sway=6*Mathf.Sin(t*18-j*.94f+i);
                    Rotate(tails[i,j],0,j==0?-90+side*33:0,j==0?-48-i*17:side*6+sway,follow);
                }
            }
            compass.localScale=Vector3.one*(1+.15f*reach);
            properties.SetFloat(Charge,vortex.InGold ? 1 : .32f);
            skin.SetPropertyBlock(properties);
            fresh=false;
        }

        void SlashBlade(float dt)
        {
            slashAge+=dt;
            float cut=Ease(.012f,.126f,slashAge);
            float weight=Ease(0,.032f,slashAge)*(1-Ease(.125f,.208f,slashAge));
            if(weight<=0) { slashAge=-1; return; }

            // Sweep across the screen even when the hips are spinning. The edge
            // passes overhead during hit stop, then the elbow leads the recovery.
            var limb=sides[0];
            var blade=skin.transform.rotation*Quaternion.AngleAxis(182-192*cut,Vector3.forward)
                *Quaternion.Euler(0,-90,180);
            limb.arm.rotation=Quaternion.Slerp(limb.arm.rotation,blade*Quaternion.Euler(26,0,38),weight);
            Rotate(limb.elbow,28,0,0,weight);
            limb.wrist.rotation=Quaternion.Slerp(limb.wrist.rotation,blade,weight);

            float fade=Ease(.022f,.048f,slashAge)*(1-Ease(.11f,.165f,slashAge));
            if(fade<=0) return;
            // Local tip relative to HandR in MoonCrow/sculpt.py.
            var tip=limb.wrist.TransformPoint(.0024f,-.024f,-.348f);
            Slash=new ClimbArena.BladeArc(limb.arm.position,tip,cut,fade);
        }

        public void Sample(Vector2 velocity,bool armor,bool flying,float dt,bool showcase,bool onCord,float load,
            int wallInward=0,float wallDistance=0,int jetInward=0,GravityVortex vortex=null,int rocketStack=0,bool jetWing=false)
        {
            if (previewing || lastShowcase!=showcase) Reset();
            lastShowcase=showcase;
            if (!fresh && dt<=0) return;
            Slash=default;
            if(showcase || onCord || wallInward!=0 || (vortex!=null && vortex.Orbiting)) slashAge=-1;
            float follow=fresh?1:1-Mathf.Exp(-21*dt);
            // Third perfect clears RocketStack in the same physics step.
            // Nitro shares the rush pose, but does not charge the lantern.
            if(lamps!=null) SetLights(showcase || jetWing ? 3 : rocketStack);
            time+=dt;
            elapsed+=dt;
            lift=Mathf.Lerp(lift,jetInward!=0 ? 1 : 0,follow);
            if(vortex!=null && vortex.Orbiting)
            {
                Orbit(vortex,follow);
                return;
            }
            if(wallInward!=0)
            {
                RunAlongWall(wallInward,wallDistance,follow);
                return;
            }
            float t=duration>0 ? Mathf.Clamp01(elapsed/duration) : 1;
            bool flip=trick==RunnerActionEvent.BounceGood;
            bool spin=trick==RunnerActionEvent.BouncePerfect;
            bool exit=trick==RunnerActionEvent.WallRunEnded;
            bool wall=exit || trick==RunnerActionEvent.WallKickLeft || trick==RunnerActionEvent.WallKickRight;
            float press=onCord ? load : 0;
            float tuck=Ease(.09f,.29f,t)*(1-Ease(.70f,.96f,t));
            float turn=Ease(.12f,.94f,t)*360;
            float kick=wall ? 1-Ease(.37f,1,t) : 0;
            float stretch=Ease(.06f,.46f,t);
            float wave=Mathf.Sin(time*4.6f);
            float face=showcase ? 1 : Mathf.Abs(velocity.x)>35 ? Mathf.Sign(velocity.x) : Mathf.Sign(heading);
            if(jetInward!=0) face=jetInward;
            if(wall && !exit && t<1) face=trick==RunnerActionEvent.WallKickLeft ? 1 : -1;
            heading=Mathf.Lerp(heading,face,fresh ? 1 : 1-Mathf.Exp(-15*dt));
            sail=Mathf.Lerp(sail, flying && !showcase ? 1:0,follow);
            descent=onCord ? 1 : Mathf.Lerp(descent,showcase?0:Ease(75,-185,velocity.y),follow);
            if (onCord) follow=1;
            air=Mathf.Lerp(air,showcase?-.43f:Mathf.Clamp(-velocity.y/480,-1,1),fresh?1:1-Mathf.Exp(-10*dt));
            float lateral=Mathf.Clamp(velocity.x/480,-1,1);
            float yaw=showcase ? -52+wave*4 : -heading*(49-26*descent-26*sail+12*kick);
            float lean=showcase ? -5 : -lateral*14-6*heading*(1-descent)-heading*12*kick;
            yaw=Mathf.Lerp(yaw,-heading*24,lift);
            lean=Mathf.Lerp(lean,-heading*4+wave*3,lift);
            if(trick==RunnerActionEvent.HammerHit) lean+=face*38*Ease(0,.15f,t)*(1-Ease(.15f,1,t));
            // Settle the opening pose during ascent. Raising the hips after the
            // apex would briefly move the body back up against the falling camera.
            float stance=trick==RunnerActionEvent.None && !onCord ? Ease(520,120,velocity.y) : descent;
            offset=Mathf.Lerp(offset,showcase?0:.45f*stance+.29f*press,fresh?1:1-Mathf.Exp(-22*dt));
            hips.localPosition=new Vector3(0,offset,0);
            hips.localRotation=Quaternion.Euler(0,yaw,lean)*Quaternion.Euler(flip?turn:0,spin?turn:0,spin?-24*tuck:0);
            if(exit && t<1) hips.localRotation=Quaternion.Slerp(transitionFrom,hips.localRotation,Ease(0,.36f,t));
            if((trick==RunnerActionEvent.GeyserLift || trick==RunnerActionEvent.VortexReleased) && t<1)
                hips.localRotation=Quaternion.Slerp(transitionFrom,hips.localRotation,Ease(0,1,t));
            float twist=(1-descent)*heading;
            Rotate(chest,-9-10*descent-23*press+12*sail+14*lift,-6*twist+24*tuck,5*twist+wave*2,follow);
            if(Hopper)
            {
                float burst=spin ? Ease(0,.13f,t)*(1-Ease(.18f,.57f,t)) : 0;
                PoseHopper(air-sail*.4f,press,-heading*28,burst,0,follow);
            }
            float look=showcase ? 18 : 23-15*descent+10*sail-26*tuck;
            if(Hopper) look=showcase ? 10 : 15-5*descent-13*sail-11*tuck;
            Rotate(head,look,heading*(showcase?36:19),-4*heading,follow);

            for(int i=0;i<2;i++)
            {
                Side limb=sides[i];
                int s=i*2-1;
                bool leading=s*face<0;
                float a=leading ? -54 : 74, elbow=leading ? 17 : 73, spread=leading ? 29 : 17;
                a+=wave*(showcase ? 4 : 2);
                elbow+=Mathf.Cos(time*4.6f)*(showcase ? 5 : 2);
                float thigh=leading?95:-31, knee=leading?-103:-11, foot=leading?26:-11;
                // On descent open the arms, stagger the feet and prepare to catch the line.
                a=Mathf.Lerp(a,-12+6*s,descent); elbow=Mathf.Lerp(elbow,31,descent);
                spread=Mathf.Lerp(spread,69+6*wave,descent);
                thigh=Mathf.Lerp(thigh,leading?32:10,descent);
                knee=Mathf.Lerp(knee,leading?-52:-13,descent);
                foot=Mathf.Lerp(foot,leading?-7:4,descent);
                float legOut=4+9*descent;
                thigh+=wave*(leading ? 3 : -3);
                if(press>0)
                {
                    a=Mathf.Lerp(a,-42,press); elbow=Mathf.Lerp(elbow,40,press);
                    thigh=Mathf.Lerp(thigh,65,press); knee=Mathf.Lerp(knee,-98,press);
                    foot=Mathf.Lerp(foot,32,press);
                }
                if(flip || spin)
                {
                    a=Mathf.Lerp(a,flip?32:leading?-28:45,tuck);
                    elbow=Mathf.Lerp(elbow,flip?88:35,tuck);
                    spread=Mathf.Lerp(spread,flip?18:63,tuck);
                    thigh=Mathf.Lerp(thigh,flip?117:leading?93:4,tuck);
                    knee=Mathf.Lerp(knee,flip?-132:leading?-8:-95,tuck);
                    legOut+=tuck*(spin?32:6);
                }
                if(kick>0)
                {
                    thigh=Mathf.Lerp(thigh,leading?40-75*stretch:77,kick);
                    knee=Mathf.Lerp(knee,leading?-104+99*stretch:-104,kick);
                    legOut+=kick*(leading?35:7);
                    a=Mathf.Lerp(a,leading?80:-33,kick);
                    spread=Mathf.Lerp(spread,leading?37:50,kick);
                    elbow=Mathf.Lerp(elbow,leading?41:24,kick);
                }
                a=Mathf.Lerp(a,leading?-36:152,sail);
                elbow=Mathf.Lerp(elbow,leading?16:21,sail);
                spread=Mathf.Lerp(spread,leading?21:13,sail);
                thigh=Mathf.Lerp(thigh,leading?36:-16,sail);
                knee=Mathf.Lerp(knee,leading?-61:-5,sail);
                // Balance in the updraft with open arms and one knee raised.
                a=Mathf.Lerp(a,4*s,lift);
                elbow=Mathf.Lerp(elbow,12,lift);
                spread=Mathf.Lerp(spread,90+6*wave+s*8,lift);
                thigh=Mathf.Lerp(thigh,leading ? -9 : 86+wave*6,lift);
                knee=Mathf.Lerp(knee,leading ? -15 : -109,lift);
                legOut=Mathf.Lerp(legOut,leading ? 8 : 24,lift);
                foot=Mathf.Lerp(foot,leading ? -15 : 16,lift);
                if(lamps!=null && showcase && !leading)
                {
                    a=126+4*wave;
                    elbow=34;
                    spread=31;
                }
                if(Hopper)
                {
                    // Sweep past the outer edge of the cheeks when raising a paw.
                    spread+=53*Ease(35,78,a);
                    a=Mathf.Min(a,104);
                    elbow=Mathf.Min(elbow,51);
                }
                Rotate(limb.arm,a,0,s*spread,follow);
                Rotate(limb.elbow,elbow,0,-s*8,follow);
                if(runner==RunnerId.Saku && i==0)
                    Rotate(limb.wrist,-24-31*descent,showcase ? 96 : 44-86*descent,-8,follow);
                else Rotate(limb.wrist,5,0,s*5,follow);
                Rotate(limb.thigh,thigh,0,s*legOut,follow);
                Rotate(limb.knee,knee,0,0,follow);
                Rotate(limb.foot,foot,-s*7,0,follow);
                float wingScale=lamps!=null && !jetWing ? 0 : sail;
                limb.wing.localScale=Vector3.one*Mathf.Max(.001f,wingScale);
                limb.wing.localRotation=Quaternion.Euler(0,-s*13,s*(-64*(1-sail)+3*wave));
                if(lamps!=null)
                {
                    Swim(i,showcase ? 54 : 18+76*descent+9*wave,5+15*sail,follow);
                    continue;
                }
                if(Hopper) continue;
                // Two flexible tails with delayed waves. Wind follows vertical speed.
                for (int j=0;j<6;j++)
                {
                    float ripple=Mathf.Sin(time*11-j*.91f+i*1.16f);
                    float pitch=j==0 ? air*35+5-i*22+ripple*6 : ripple*(9+j*1.8f);
                    float sweep=j==0 ? -90-heading*49-5*i : ripple*5;
                    if(j==0) pitch=Mathf.Lerp(pitch,-57-13*i+ripple*8,lift);
                    Rotate(tails[i,j],0,sweep,pitch,follow);
                }
            }
            if(slashAge>=0) SlashBlade(dt);
            if(onCord)
            {
                // Align the lowest shoe with the spring even as both knees compress.
                float sole=float.MaxValue;
                foreach (var limb in sides)
                {
                    Vector3 toe=limb.foot.TransformPoint(0,-.072f,-.096f);
                    Vector3 heel=limb.foot.TransformPoint(0,-.072f,.032f);
                    sole=Mathf.Min(sole,hips.parent.InverseTransformPoint(toe).y);
                    sole=Mathf.Min(sole,hips.parent.InverseTransformPoint(heel).y);
                }
                offset+=.024f-sole;
                hips.localPosition=new Vector3(0,offset,0);
            }
            float charge=showcase ? .3f : Mathf.Max(armor ? .5f : 0, sail);
            if((runner==RunnerId.Saku || Hopper) && spin) charge=Mathf.Max(charge,1-Ease(.17f,.75f,t));
            compass.localScale=Vector3.one*(1+charge*(.13f+wave*.1f));
            properties.SetFloat(Charge,Mathf.Max(load,charge));
            skin.SetPropertyBlock(properties);
            fresh=false;
        }
    }
}
