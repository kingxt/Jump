using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    public sealed partial class ClimbArena
    {
        static readonly Vector2[] GlowRim=ArcDirections(0,2*Mathf.PI,48);

        void CrystalGlow(Vector2 p,float radius,int color,byte center,byte rim)
        {
            int start=points.Count;
            V(p.x,p.y,color,center);
            for(int i=0;i<GlowRim.Length;i++)
            {
                Vector2 v=p+GlowRim[i]*radius;
                V(v.x,v.y,color,rim);
                if(i==0) continue;
                indices.Add(start); indices.Add(start+i); indices.Add(start+i+1);
            }
        }

        // Keep the collision boundary fixed. Only the inner countdown closes in.
        void DrawBurstCrystal(BlazePhysicsEngine game,float lo,float hi)
        {
            var crystal=game.Crystal;
            var p=crystal.Center;
            int tick=crystal.Ticks;
            if(p.y<lo-160 || p.y>hi+250 || tick>BurstCrystal.FuseTicks+72) return;
            float old=z;
            const float circle=2*Mathf.PI;
            const float radius=BurstCrystal.Radius;
            if(tick<BurstCrystal.FuseTicks)
            {
                float fuse=Mathf.Max(0,tick)/(float)BurstCrystal.FuseTicks;
                float pulse=.5f+.5f*Mathf.Cos(circle*(fuse+2*fuse*fuse));
                float time=game.ElapsedSec;
                z=77;
                if(crystal.Warning)
                {
                    CrystalGlow(p,radius,0xff1432,(byte)(66+32*pulse),(byte)(32+28*pulse+30*fuse));
                    RuneArc(p,radius-4,4,0,circle,0xff2733,145);
                    RuneArc(p,radius-1.5f,1.5f,0,circle,0xff6950,255);
                    float inner=Mathf.Lerp(radius-5,24,fuse);
                    for(int i=0;i<12;i++)
                    {
                        float a=i*circle/12;
                        RuneArc(p,inner,1.6f,a+fuse*.7f,.37f,0xffddb6,210);
                        RuneArc(p,radius-3,3,a,.14f,0xffead4,255);
                    }
                }
                z=45;
                CrystalGlow(p,39,0xff153b,(byte)(140+70*pulse),0);
                float spread=crystal.Warning ? 1+fuse*.18f*pulse : 1;
                for(int i=0;i<9;i++)
                {
                    float u=Mathf.Repeat(i*.63f+time*.93f,1);
                    float r=crystal.Warning ? Mathf.Lerp(radius-3,19,u) : 22+u*10;
                    Vector2 ember=p+RayAt(i*2.4f+time*.8f)*r;
                    Diamond(ember.x,ember.y,1.65f*Mathf.Sin(Mathf.PI*u),0xff1657,0xff7b30,0xffefaa,240);
                }
                // A cluster of split garnet prisms in a scorched basalt socket.
                Prism(p+new Vector2(-8,-6),.76f,17*spread,7,0xff7153);
                Prism(p+new Vector2(9,-5),-.91f,15*spread,6,0xff4762);
                Prism(p+Vector2.up*4,.09f,22*spread,12,pulse>.6f ? 0xffefa1 : 0xff924d);
                for(int i=0;i<5;i++)
                {
                    float a=3.46f+i*.63f;
                    Vector2 axis=RayAt(a),tip=p+axis*(20+Seed(i+305)*6);
                    Vector2 v=p+axis*14;
                    Vector2 edge=new Vector2(-axis.y,axis.x)*6;
                    RockTriangle(v-axis*4,v-edge,tip,0x9d3744,0x2c1428);
                    RockTriangle(v-axis*4,v+edge,tip,0x492338,0x170f22);
                    Vein(v-edge,tip,.65f,0xff5b26);
                }
                Diamond(p.x,p.y,4+2*pulse,0xff4822,0xffdd5e,0xfffeed,255);
            }
            else
            {
                z=43;
                float t=(tick-BurstCrystal.FuseTicks)*BlazePhysicsEngine.FIXED_DT;
                bool broken=crystal.Shattered;
                int fire=broken ? 0x29ffcd : 0xff4421;
                float flash=1-Mathf.Clamp01(t/.15f);
                if(flash>0)
                {
                    float r=broken ? 38 : radius;
                    CrystalGlow(p,r,fire,(byte)(90*flash),(byte)(190*flash));
                    RuneArc(p,r-5,5,0,circle,0xffefc6,(byte)(255*flash));
                    CrystalGlow(p,r*flash,0xffe4ad,(byte)(250*flash),0);
                }
                for(int i=0;i<42;i++)
                {
                    float u=t/(.32f+.28f*Seed(718+i));
                    if(u>=1) continue;
                    Vector2 dir=RayAt(i*2.4f);
                    float distance=(56+Seed(64+i)*109)*(1-(1-u)*(1-u));
                    Vector2 q=p+dir*distance-Vector2.up*(375*t*t);
                    if(i%3==0)
                    {
                        Vector2 v=RayAt(i+t*11)*(1-u)*8;
                        Vector2 n=new Vector2(-v.y,v.x)*.48f;
                        RockTriangle(q+v,q-n,q-v,fire,0x571633);
                        RockTriangle(q-v,q+n,q+v,0xffbd67,fire);
                    }
                    else
                    {
                        Vein(q,q-dir*(1-u)*14,1.35f*(1-u),fire);
                        Diamond(q.x,q.y,1.8f*(1-u),fire,0xffd775,0xffffdb,255);
                    }
                }
            }
            z=old;
        }

        void Prism(Vector2 p,float angle,float length,float width,int light)
        {
            Vector2 up=new Vector2(-Mathf.Sin(angle),Mathf.Cos(angle));
            Vector2 edge=new Vector2(up.y,-up.x)*width;
            Vector2 tip=p+up*length,foot=p-up*(length*.78f);
            Vector2 a=p-edge,b=p+edge,k=p+edge*.29f+up*(length*.24f);
            RockTriangle(tip,a,k,0xffc67b,0xff2035);
            RockTriangle(k,b,tip,0xff6a41,0xa40d33);
            RockTriangle(k,a,foot,0xff812b,0xbb093a);
            RockTriangle(foot,b,k,0x5f1230,0xff3645);
            Vein(a,tip,.94f,light);
            Vein(tip,k,.75f,0xffe8ae);
            Vein(k,foot,1,light);
            Vein(k,a,.6f,0xffb331);
        }
    }
}
