using System.Collections.Generic;
using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    public sealed partial class ClimbArena
    {
        readonly List<int> runeIndices=new List<int>(12);
        Material runeMaterial;
        public Texture2D RuneAtlas { get; private set; }

        static readonly int[] RuneColors={0,0xffba26,0xd483ff,0x46ffc3,0x50cfff,0xff5940,0xff9421};
        public static Color RuneColor(RuneKind kind)
        {
            int c=RuneColors[(int)kind];
            return new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        }

        public static Rect RuneUV(RuneKind kind)
        {
            int cell=(int)kind-1;
            return new Rect((cell%3)/3f,cell<3 ? .5f : 0,1f/3,.5f);
        }

        void RuneQuad(Vector2 p,RuneKind kind)
        {
            var uv=RuneUV(kind);
            int n=points.Count;
            const float r=32;
            void Corner(float x,float y,float u,float v)
            {
                points.Add(new Vector3(p.x+x,p.y+y,30));
                colors.Add(new Color(u,v,0,1));
            }
            Corner(-r,-r,uv.xMin,uv.yMin); Corner(r,-r,uv.xMax,uv.yMin);
            Corner(r,r,uv.xMax,uv.yMax); Corner(-r,r,uv.xMin,uv.yMax);
            foreach(int i in Horizon) runeIndices.Add(n+i);
        }

        static Vector2 RayAt(float angle) => new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));

        static Vector2[] ArcDirections(float start,float angle,int steps)
        {
            var directions=new Vector2[steps+1];
            for(int i=0;i<=steps;i++) directions[i]=RayAt(start+angle*i/steps);
            return directions;
        }

        void RuneArc(Vector2 p,float radius,float width,float start,float angle,int tint,byte alpha)
        {
            int steps=Mathf.Max(4,Mathf.CeilToInt(angle*radius/6));
            for(int j=0;j<=steps;j++)
                ArcRow(p,RayAt(start+angle*j/steps),radius,width,tint,alpha,j>0);
        }

        void ArcRow(Vector2 p,Vector2 dir,float radius,float width,int tint,byte alpha,bool join)
        {
            Vector2 a=p+dir*radius,b=a+dir*width;
            V(a.x,a.y,tint,alpha); V(b.x,b.y,tint,alpha);
            if(!join) return;
            int n=points.Count-4;
            indices.Add(n); indices.Add(n+1); indices.Add(n+3);
            indices.Add(n); indices.Add(n+3); indices.Add(n+2);
        }

        void DrawRunes(BlazePhysicsEngine game,Vector2 runner,float lo,float hi,float time)
        {
            runeMaterial.SetFloat("_Clock",time);
            z=36;
            if(game.RuneY>lo && game.RuneY<hi)
            {
                for(int lane=0;lane<2;lane++)
                {
                    var kind=game.RuneAt(lane);
                    if(kind==RuneKind.None) continue;
                    int tint=RuneColors[(int)kind];
                    var p=game.RunePosition(lane);
                    RuneQuad(p,kind);
                    for(int i=0;i<3;i++)
                    {
                        float angle=i*2.0944f;
                        RuneArc(p,31,1.6f,angle+time*1.6f,1.5f,tint,226);
                        RuneArc(p,36,.85f,angle-time,1.03f,tint,155);
                        var glint=p+RayAt(angle+time*1.6f)*32;
                        Diamond(glint.x,glint.y,2,tint,0xffffff,tint,255);
                    }
                    for(int i=0;i<9;i++)
                    {
                        float f=Mathf.Repeat(time*.84f+i*.31f,1);
                        var dust=p+RayAt(i*2.4f+time*.65f)*(33+f*16);
                        Diamond(dust.x,dust.y,1.5f*(1-f),tint,0xffffff,tint,255);
                    }
                }
            }
            if(game.ReviveProtectionSeconds>0)
            {
                float fraction=game.ReviveProtectionSeconds/BlazePhysicsEngine.ReviveProtectionDuration;
                for(int i=0;i<3;i++)
                {
                    float start=i*2.0944f+time*1.7f;
                    RuneArc(runner,45,1.6f,start,1.96f*fraction,0x77fff0,235);
                    RuneArc(runner,47,3f,start,1.96f*fraction,0x34ccd6,80);
                }
            }
            else if(game.Guarded)
            {
                for(int i=0;i<3;i++)
                    RuneArc(runner,42,1.2f,i*2.0944f+time*.78f,1.63f,0x48ffc4,145);
            }
            if(game.TimedRune==RuneKind.Magnet)
            {
                for(int i=0;i<3;i++)
                {
                    float phase=Mathf.Repeat(time*1.15f+i/3f,1);
                    float radius=Mathf.Lerp(108,26,phase);
                    for(int j=0;j<3;j++)
                        RuneArc(runner,radius,1.2f,time*2+j*2.0944f,1.08f,0xd990ff,
                            (byte)(124*Mathf.Sin(phase*Mathf.PI)));
                }
            }
            else if(game.TimedRune!=RuneKind.None)
            {
                int tint=RuneColors[(int)game.TimedRune];
                for(int i=0;i<8;i++)
                {
                    float t=Mathf.Repeat(i*.37f+time*1.9f,1);
                    float x=runner.x+(i%2==0?-1:1)*(17+9*Seed(i+15)+t*6);
                    Diamond(x,runner.y+8-48*t,(1-t)*1.85f,tint,0xfffddd,tint,196);
                }
            }

            float age=game.ElapsedSec-game.RuneBurstTime;
            if(age<0 || age>.52f) return;
            float u=age/.52f;
            int flash=RuneColors[(int)game.RuneBurstKind];
            var center=Vector2.Lerp(game.RuneBurstPosition,runner,Mathf.Clamp01(u*1.7f));
            RuneArc(center,20+65*u,3*(1-u),0,Mathf.PI*2,flash,(byte)(230*(1-u)));
            for(int i=0;i<24;i++)
            {
                float speed=40+70*Seed(97+i);
                float distance=game.RuneRescueBurst ? speed*u : speed*4*u*(1-u);
                var q=center+RayAt(i*2.4f+u)*distance;
                Diamond(q.x,q.y,2.7f*(1-u),flash,0xffffdf,flash,255);
            }
        }
    }
}
