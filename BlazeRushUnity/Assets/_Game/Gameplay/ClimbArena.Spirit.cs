using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    public sealed partial class ClimbArena
    {
        const int SpiritInk=0x211635, SpiritEmber=0xff510e, SpiritGold=0xffbb21;
        const int SpiritLight=0xfffadb, SpiritIce=0x64faff;
        static readonly Vector2[] SpiritRim=BuildSpiritRim();

        static Vector2[] BuildSpiritRim()
        {
            var rim=new Vector2[20];
            for(int i=0;i<rim.Length;i++) rim[i]=RayAt(i*2*Mathf.PI/rim.Length);
            return rim;
        }

        // A single fan for each rounded feature. The two axes carry the tilt
        // and squash of the face through to its eyes, hands and highlights.
        void SpiritOval(Vector2 p,Vector2 x,Vector2 y,int core,int rim)
        {
            int n=points.Count;
            V(p.x,p.y,core);
            for(int i=0;i<SpiritRim.Length;i++)
            {
                var d=SpiritRim[i];
                var q=p+x*d.x+y*d.y;
                V(q.x,q.y,rim);
                indices.Add(n);
                indices.Add(n+i+1);
                indices.Add(n+1+(i+1)%SpiritRim.Length);
            }
        }

        // A shaded row joins its predecessor to form the two sides of the strip.
        void SpiritRow(Vector2 left,Vector2 right,int edge,int core,byte alpha,bool join)
        {
            int n=points.Count;
            var mid=(left+right)*.5f;
            V(left.x,left.y,edge,alpha);
            V(mid.x,mid.y,core,alpha);
            V(right.x,right.y,edge,alpha);
            if(!join) return;
            for(int i=n;i<n+2;i++)
            {
                indices.Add(i-3);indices.Add(i);indices.Add(i+1);
                indices.Add(i-3);indices.Add(i+1);indices.Add(i-2);
            }
        }

        // Curving jets below the runner after a catch.
        void SpiritFlame(Vector2 root,Vector2 reach,float width,float bend,int outer,int inner)
        {
            var normal=new Vector2(-reach.y,reach.x).normalized;
            const int steps=10;
            for(int j=0;j<=steps;j++)
            {
                float t=j/(float)steps;
                float envelope=t*(1-t);
                var p=root+reach*t+normal*(bend*envelope*(7-13*t));
                var wing=normal*(width*(1-t)*(.95f+2*t));
                SpiritRow(p-wing,p+wing,outer,inner,255,j>0);
            }
        }

        void SpiritNest(FireSpirit spirit,float age)
        {
            int inward=-spirit.Side;
            float y=spirit.Origin.y;
            ClimbRoute.Bounds(y,out float l,out float r);
            var p=new Vector2((inward>0?l:r)-4*inward,y);
            opacityScale=Mathf.Clamp01((.85f-age)*3);
            CrystalGlow(p,49,SpiritEmber,175,0);
            SpiritOval(p,Vector2.right*13,Vector2.up*23,SpiritInk,0x713025);
            SpiritOval(p,Vector2.right*10,Vector2.up*20,SpiritEmber,SpiritGold);
            SpiritOval(p,Vector2.right*8,Vector2.up*18,0x1a0e1f,0x9b301d);
            for(int i=0;i<16;i++)
            {
                float u=Mathf.Clamp01((age-.09f*Seed(601+i))*(1.4f+Seed(954+i)));
                var v=new Vector2(inward*(18+56*Seed(408+i)),(Seed(i+145)-.4f)*124);
                var q=p+v*u+Vector2.down*(66*u*u);
                Diamond(q.x,q.y,2*(1-u),SpiritEmber,SpiritGold,SpiritLight,238);
            }
            opacityScale=1;
        }

        // A local frame for the fox's face and its independently hinged ears.
        // The gestures use the existing coloured arena mesh and game clock.
        readonly struct FoxBrush
        {
            readonly ClimbArena arena;
            readonly Vector2 origin,x,y;
            public FoxBrush(ClimbArena arena,Vector2 origin,Vector2 x,Vector2 y)
            {
                this.arena=arena; this.origin=origin; this.x=x; this.y=y;
            }

            public Vector2 At(float u,float v) => origin+x*u+y*v;
            public FoxBrush Mirror(int side) => new FoxBrush(arena,origin,x*side,y);
            public FoxBrush Turn(float u,float v,float angle)
            {
                Vector2 d=RayAt(angle);
                return new FoxBrush(arena,At(u,v),x*d.x+y*d.y,y*d.x-x*d.y);
            }

            public void Spot(float u,float v,float w,float h,int inner,int edge) =>
                arena.SpiritOval(At(u,v),x*w,y*h,inner,edge);

            // Two quadratic edges meeting at a tip. The centre seam carries
            // the highlight, so the tufts stay shaded as they flex.
            public void Tuft(Vector2 a,Vector2 c,Vector2 tip,Vector2 d,Vector2 b,
                int edge,int light,int end,bool blend=false)
            {
                const int steps=8;
                for(int j=0;j<=steps;j++)
                {
                    float t=j/(float)steps,s=1-t;
                    var l=a*(s*s)+c*(2*t*s)+tip*(t*t);
                    var r=b*(s*s)+d*(2*t*s)+tip*(t*t);
                    var p=At(l.x,l.y);
                    var q=At(r.x,r.y);
                    byte alpha=blend && j<3 ? (byte)(j*85) : (byte)255;
                    arena.SpiritRow(p,q,Fade(edge,end,t*t),Fade(light,end,t*t),alpha,j>0);
                }
            }

            static int Fade(int a,int b,float t)
            {
                int r=(int)Mathf.Lerp(a>>16,b>>16,t);
                int g=(int)Mathf.Lerp((a>>8)&255,(b>>8)&255,t);
                int blue=(int)Mathf.Lerp(a&255,b&255,t);
                return (r<<16)|(g<<8)|blue;
            }
        }

        const int FoxShade=0x51122a, FoxCream=0xfff9dc, FoxRed=0xef3422;

        static void FoxEar(FoxBrush f)
        {
            // In local space the ear root is at the origin, facing out.
            f.Tuft(new(-7,3),new(-3,12),new(12,18),new(15,3),new(5,-5),FoxShade,FoxShade,0xff8839);
            f.Tuft(new(-6,3),new(-2,12),new(11.4f,17.6f),new(13,3),new(4,-4),
                FoxRed,0xffaf20,0xffef75);
            f.Tuft(new(-4,2),new(2,10),new(9.4f,14.3f),new(10,5),new(3,-3),
                0xb9203d,0x631136,0xff6b39);
            f.Tuft(new(-3,1),new(3,5),new(6.6f,9.3f),new(7,4),new(2,-2),
                0xff8052,0xffd570,FoxCream);
            f.Tuft(new(-4,6),new(0,15),new(11.5f,17.7f),new(4,13),new(-1,7),
                0xffaf10,FoxCream,0xfffb9b);
        }

        static void FoxEye(FoxBrush f,float gaze,float blink,int side,Vector2 look)
        {
            var e=f.Turn(6.7f+gaze,1,.07f);
            float h=blink;
            e.Tuft(new(1,2*h),new(3,2*h),new(5,3.8f*h),new(4,-.2f),new(1,-.3f),
                FoxShade,FoxShade,FoxShade);
            e.Spot(0,0,3.65f,4.85f*h,0x200e27,0x4f102a);
            if(h<.28f) return;
            e=e.Turn(side*look.x*.56f,look.y*.56f*h,0);
            e.Spot(0,-.57f*h,2.92f,3.87f*h,0x063652,0x095578);
            e.Spot(0,-1.7f*h,2.62f,2.44f*h,0x48fff3,0x039fb7);
            e.Spot(0,.81f*h,2.72f,3.1f*h,0x1c0d29,0x172040);
            e.Spot(-side*1.1f,2.18f*h,1.38f,1.38f*h,0xffffff,0xeeffff);
            e.Spot(side*1.18f,-2*h,.71f,.71f*h,0xffffff,0x83ffff);
        }

        static void FoxFace(FoxBrush f,float lean,float time,Vector2 look)
        {
            float wave=Mathf.Sin(time*8);
            float alert=look.magnitude;
            for(int side=-1;side<=1;side+=2)
            {
                float twitch=.10f*Mathf.Sin(10*time+side*.76f)+side*lean*.12f+alert*.19f;
                FoxEar(f.Mirror(side).Turn(8,7.8f,twitch));
            }

            // Warm undercoat and a brush of fire curling off the crown.
            f.Spot(0,0,17.1f,16.4f,0xdb2229,0xac1626);
            f.Spot(0,.7f,16.35f,15.5f,0xffc329,0xe73317);
            f.Spot(-1,3,15.1f,13.05f,0xffdd45,0xff7316);
            var tuft=f.Turn(0,10,-lean*.23f+.11f*wave);
            tuft.Tuft(new(-7,0),new(-6,10),new(5,14+wave),new(1,8),new(8,0),
                0xff6916,0xffb321,0xffd032,true);
            tuft.Tuft(new(-6,3),new(-5,10),new(5,14+wave),new(-1,9),new(1,4),
                0xffab0d,0xffed61,0xfffce7,true);
            tuft.Tuft(new(0,1),new(3,5),new(8,8+wave),new(6,6),new(8,1),
                0xff7411,0xffc329,0xfff58e,true);

            // The wide cheek ruff reads as one cream silhouette at phone size.
            f.Spot(0,-6,14.9f,8.6f,FoxCream,0xffbb62);
            f.Spot(0,-5,13.6f,8.5f,0xffffff,FoxCream);
            float turn=lean*(1.45f-alert)+look.x*1.1f;
            float blink=Mathf.SmoothStep(.10f,1,Mathf.Abs(Mathf.Repeat(time,1.87f)-.98f)/.095f);
            for(int side=-1;side<=1;side+=2)
            {
                var a=f.Mirror(side);
                a.Tuft(new(5,-5),new(14,5),new(20,1+wave),new(18,-11),new(5,-14),
                    0xffab54,FoxCream,0xffdb8d);
                a.Tuft(new(3,-4),new(14,4),new(20,1+wave),new(14,-10),new(4,-12),
                    FoxCream,0xffffff,FoxCream);
                a.Tuft(new(2,-9),new(12,-6),new(18,-6),new(12,-13),new(3,-12),
                    0xffdf9c,0xfffef2,FoxCream,true);
                a.Spot(6+turn*side,1,5.55f,6.85f,0xffeb96,FoxCream);
                a.Tuft(new(3,4),new(5,7),new(11,10),new(10,5),new(9,2),
                    FoxCream,FoxCream,0xffefac);
                a.Spot(11+turn*side*.75f,-4.1f,2.9f,1.62f,0xff7760,0xffd6a8);
                FoxEye(a,turn*side,blink,side,look);
            }
            var muzzle=f.Turn(turn,-3,0);
            muzzle.Spot(0,-2.3f,2.36f+alert*.37f,2.28f+alert*.52f,FoxShade,0x51202b);
            muzzle.Spot(0,-3.3f-alert*.31f,1.49f,.93f,0xffacc0,0xff5770);
            for(int side=-1;side<=1;side+=2)
            {
                var a=muzzle.Mirror(side);
                a.Spot(1.48f,-.14f,1.97f,1.9f,FoxShade,FoxShade);
                a.Spot(1.55f,.5f,2.32f,1.9f,0xffffff,FoxCream);
            }
            muzzle.Spot(0,.75f,1.86f,1.28f,0x331022,FoxShade);
            muzzle.Spot(-.41f,1.16f,.68f,.33f,0xffdfbc,0xb26955);
            f.Tuft(new(-2.2f,10),new(-2.2f,8),new(turn,5.1f),new(2.2f,8),new(2.2f,10),
                0xffd733,FoxCream,0xfffffb,true);

            // The pendant swings between two paws paddling out of phase.
            f.Spot(0,-13.6f,10,3.6f,0xff533e,0x860e33);
            for(int side=-1;side<=1;side+=2)
            {
                var fold=f.Mirror(side);
                fold.Tuft(new(0,-14),new(3,-14),new(9,-12),new(6,-15),new(0,-17),
                    0xc50832,0xff4734,0xff9937);
            }
            var jewel=f.Turn(-lean*2,-15,-lean*.22f);
            jewel.Spot(0,0,3.8f,3.8f,FoxShade,0x901728);
            jewel.Spot(0,0,3.34f,3.34f,0xff920c,0xfff189);
            jewel.Spot(0,0,2.58f,2.58f,0x5cffff,0x00749d);
            jewel.Spot(-.55f,.74f,.93f,.93f,0xffffff,0x8affff);
            for(int side=-1;side<=1;side+=2)
            {
                float stroke=side*Mathf.Sin(12*time);
                var paw=f.Mirror(side).Turn(10.5f+1.5f*stroke+alert,-12.6f+2*stroke+alert*1.6f,.5f+.23f*stroke);
                paw.Spot(0,0,3.7f,4.7f,0xaf1930,0x80202a);
                paw.Spot(0,.1f,3.16f,4.14f,0xffcc45,0xfb6220);
                paw.Spot(0,.77f,3,3.32f,0xffffff,0xffe49c);
                for(int toe=-1;toe<=1;toe++)
                    paw.Spot(toe*1.75f,2.9f-toe*toe*.55f,1.26f,1.34f,0xfffef5,0xffefc1);
            }
        }

        void SpiritFlight(Vector2 p,Vector2 velocity,float time,float scale,Vector2 runner)
        {
            if(scale<.002f) return;
            float lean=Mathf.Clamp(velocity.x/270,-1,1);
            float wave=Mathf.Sin(9*time),curl=Mathf.Cos(7*time);
            float speed=Mathf.Clamp01(velocity.magnitude/520);
            var back=new Vector2(-velocity.x,-Mathf.Max(120,velocity.y)).normalized;
            var cross=new Vector2(-back.y,back.x);
            CrystalGlow(p,49*scale,SpiritEmber,142,0);
            CrystalGlow(p+back*21*scale,39*scale,SpiritGold,92,0);

            // A plumed tail with staggered tips trailing the direction of travel.
            var tail=new FoxBrush(this,p,cross*scale,back*(scale*(.78f+.30f*speed)));
            float tip=9+wave*5;
            CrystalGlow(tail.At(tip,54+3*curl),13*scale,0xff8a0d,149,0);
            tail.Tuft(new(-6,6),new(-24+wave*2,29),new(tip,57+3*curl),new(1,43),new(8,6),
                0xc2173d,0xff7612,0xff6420);
            tail.Tuft(new(-4,9),new(-20+wave*2,35),new(tip,57+3*curl),new(2,34),new(8,8),
                0xff6e0f,0xffd918,0xffe046);
            tail.Tuft(new(-5,8),new(-9,39),new(12+wave*3,40+4*curl),new(7,36),new(8,10),
                0xff480e,0xffc211,0xfff28e,true);
            tail.Tuft(new(-7,11),new(-14+wave*2,42),new(tip,57+3*curl),new(-1,40),new(3,13),
                0xffc30a,0xfffbaf,0xffffed,true);
            tail.Tuft(new(-5,10),new(-21,23),new(-14+wave*3,39-3*curl),new(-12,29),new(0,15),
                0xfb2e16,0xff9418,0xffdd3c,true);
            // A short fur bib joins the collar to the plume as the fox banks.
            tail.Spot(0,11,8.3f,12,0xffce53,0xec3a1b);
            tail.Spot(0,12,6.8f,10,FoxCream,0xff9f18);
            tail.Tuft(new(-6,12),new(-7,19),new(-2,25),new(7,21),new(6,12),
                0xffba27,0xfff8b8,0xffef6c,true);

            for(int i=0;i<12;i++)
            {
                float u=Mathf.Repeat(time*(1.5f+Seed(151+i))+Seed(91+i),1);
                float lane=(i%2==0?1:-1)*(11+Seed(241+i)*11);
                var q=tail.At(lane*(1-u*.45f)+u*tip,20+48*u);
                float ember=scale*(1.6f-1.45f*u);
                if(i%3==0) CrystalGlow(q,4*ember,SpiritGold,(byte)(131*(1-u)),0);
                Diamond(q.x,q.y,ember,SpiritEmber,i%4==0?SpiritIce:SpiritGold,
                    SpiritLight,(byte)(239*(1-u)));
            }
            // The head stays on the collision centre even through tight turns.
            z=32;
            Vector2 axis=RayAt(-.32f*lean+.045f*wave)*scale;
            var up=new Vector2(-axis.y,axis.x);
            var delta=runner-p;
            float proximity=1-Mathf.SmoothStep(0,1,(delta.magnitude-38)/87);
            // Follow the runner with the eyes, in the banking head's local frame.
            var look=new Vector2(Vector2.Dot(delta,axis),Vector2.Dot(delta,up)).normalized*proximity;
            FoxFace(new FoxBrush(this,p,axis,up),lean,time,look);
        }

        void SpiritCatch(Vector2 p,Vector2 runner,float age)
        {
            float flash=Mathf.Clamp01(1-age/.38f);
            if(flash>0)
            {
                CrystalGlow(p,65,SpiritGold,(byte)(186*flash),0);
                RuneArc(p,11+134*age,2.1f*flash,0,Mathf.PI*2,SpiritLight,(byte)(239*flash));
                for(int i=0;i<26;i++)
                {
                    var d=RayAt(i*2.4f);
                    var q=p+d*(11+(80+130*Seed(349+i))*age)+Vector2.up*(age*115);
                    int color=i%4==0?SpiritIce:SpiritGold;
                    opacityScale=flash;
                    Vein(q,q+d*flash*10,1.1f*flash,color);
                    Diamond(q.x,q.y,2.7f*flash,SpiritEmber,color,SpiritLight,255);
                }
                opacityScale=1;
            }
            float strength=Mathf.SmoothStep(0,1,Mathf.Min(age*15,(.85f-age)*3));
            if(strength<=0) return;
            CrystalGlow(runner,50,SpiritGold,(byte)(155*strength),0);
            for(int side=-1;side<=1;side+=2)
            {
                float wave=Mathf.Sin(age*26+side*1.4f);
                var jet=new Vector2((17+6*wave)*side,-(104+19*wave))*strength;
                var heel=runner+new Vector2(7*side,4);
                SpiritFlame(heel,jet,8*strength,7*wave,SpiritEmber,SpiritGold);
                SpiritFlame(heel,jet*.76f,5*strength,4*wave,SpiritGold,SpiritLight);
                for(int i=0;i<11;i++)
                {
                    float u=Mathf.Repeat(age*3.4f+Seed(i+233),1);
                    var q=heel+jet*u*1.28f+Vector2.right*side*(8+17*Seed(i+200));
                    Diamond(q.x,q.y,2.6f*(1-u)*strength,SpiritEmber,SpiritIce,SpiritLight,230);
                }
            }
        }

        void DrawSpirit(FireSpirit spirit,Vector2 runner,float time,float lo,float hi)
        {
            float old=z;
            z=60;
            float age=spirit.Age;
            if(spirit.Caught)
                SpiritCatch(spirit.Center,runner,age);
            else if(spirit.Center.y>lo-125 && spirit.Center.y<hi+110)
            {
                if(spirit.Flying && age<.85f) SpiritNest(spirit,age);
                var p=spirit.Center;
                var velocity=spirit.Velocity;
                float scale=spirit.BodyScale;
                if(spirit.Escaping)
                {
                    float u=Mathf.Clamp01(age/.45f);
                    scale=1-Mathf.SmoothStep(0,1,u);
                    p+=new Vector2(32*spirit.Side*u,112*u);
                    velocity=new Vector2(74*spirit.Side,275);
                    for(int i=0;i<22;i++)
                    {
                        var q=p+RayAt(i*2.4f+2*u)*(10+(23+22*Seed(i))*u)-Vector2.up*(78*u*Seed(751+i));
                        Diamond(q.x,q.y,2.5f*scale,SpiritEmber,SpiritGold,SpiritLight,(byte)(244*scale));
                    }
                }
                SpiritFlight(p,velocity,time,scale,runner);
            }
            z=old;
        }
    }
}
