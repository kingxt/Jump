using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    public sealed partial class ClimbArena
    {
        public const int LayerMeters=ClimbRoute.LayerMeters;
        RegionTransition regionTransition;

        // Only the view repeats. The route, chase and score use the full altitude.
        public static Vector2 RegionWeights(int peakMeters) =>
            peakMeters>=2*LayerMeters ? Vector2.up :
            peakMeters>=LayerMeters ? Vector2.right : Vector2.zero;

        public static float SceneryPhase(float cameraY,int offsetMeters)
        {
            float local=cameraY-ClimbRoute.StartY+10f*(offsetMeters%LayerMeters);
            return Mathf.Repeat(local,10f*LayerMeters)/(10f*LayerMeters);
        }

        // Use simulation time so pausing holds a transition and falling cannot undo it.
        public struct RegionTransition
        {
            Vector2 from,target;
            float changedAt;
            bool initialized;

            public Vector2 Sample(int peakMeters,float clock)
            {
                var next=RegionWeights(peakMeters);
                if(!initialized || next==Vector2.zero || clock<changedAt)
                {
                    from=target=next;
                    initialized=true;
                    changedAt=clock;
                }
                else if(next!=target)
                {
                    from=target;
                    target=next;
                    changedAt=clock;
                }
                return Vector2.Lerp(from,target,Mathf.SmoothStep(0,1,(clock-changedAt)/.75f));
            }
        }

        // The bubbles all have the same twelve-sided rim and two reflections.
        static readonly Vector2[] BubbleRim=ArcDirections(0,2*Mathf.PI,12);
        static readonly Vector2[] BubbleLight=ArcDirections(1.8f,1.1f,4);
        static readonly Vector2[] BubbleShade=ArcDirections(4.5f,.84f,4);

        void BubbleArc(Vector2 p,float radius,float width,Vector2[] directions,int tint,byte alpha)
        {
            for(int j=0;j<directions.Length;j++)
                ArcRow(p,directions[j],radius,width,tint,alpha,j>0);
        }

        void DrawScenery(float camera,float half,float time,float phase,Vector2 regions,
            Vector2 runner,ElasticBandView.Footprint span)
        {
            z=98;
            if(regions.y>.64f) DrawWildlife(camera,half,time,phase,Mathf.SmoothStep(0,1,(regions.y-.64f)/.36f));
            if(regions.x>.35f) DrawFronds(camera,half,phase,time,Mathf.SmoothStep(0,1,(regions.x-.35f)/.65f),false);
            if(regions.y>.56f) DrawFronds(camera,half,phase,time,Mathf.SmoothStep(0,1,(regions.y-.56f)/.44f),true);
            z=92;
            // Integer periods keep particles and stems continuous across each seam.
            for(int i=0;i<40;i++)
            {
                float depth=Seed(436+i);
                float t=Mathf.Repeat(Seed(986+i)+time*(.024f+.06f*depth)
                    -phase*(6+Mathf.Floor(16*depth)),1);
                float y=camera+(2*t-1)*half;
                float x=25+310*Seed(i+41)+12*Mathf.Sin(i+time*(.65f+depth));
                var p=new Vector2(x,y);
                float fade=WindFade(p,0,360,runner,span)*Mathf.Clamp01(Mathf.Min(t,1-t)*9);
                if(fade<.02f) continue;
                if(regions.y>0)
                {
                    float a=regions.y*fade;
                    float r=.84f+3.4f*depth*depth;
                    BubbleArc(p,r,r*.15f,BubbleRim,0x81ecff,(byte)(76*a));
                    BubbleArc(p,r*.83f,r*.23f,BubbleLight,0xb5ffff,(byte)(196*a));
                    BubbleArc(p,r*.76f,r*.14f,BubbleShade,0x77fbff,(byte)(120*a));
                }
                float fleck=fade*regions.x;
                if(fleck<=.001f) continue;
                float pulse=.65f+.35f*Mathf.Sin(time*2.5f+i);
                var u=RayAt(i+time*.67f)*(.78f+depth*2);
                var v=new Vector2(-u.y,u.x)*(.3f+.21f*Mathf.Sin(time*3+i));
                int n=points.Count;
                V(x-u.x,y-u.y,0xdda34e,(byte)(118*fleck));
                V(x-v.x,y-v.y,0xffeeb0,(byte)(205*fleck*pulse));
                V(x+u.x,y+u.y,0xffdf81,(byte)(147*fleck));
                V(x+v.x,y+v.y,0xffffbc,(byte)(196*fleck));
                foreach(int j in Horizon) indices.Add(n+j);
            }
        }

        // Thin roots descend from the overhangs. Underwater the same strip
        // grows upwards from the reef and the free tips drift with the tide.
        void DrawFronds(float camera,float half,float phase,float time,float fade,bool reef)
        {
            for(int i=0;i<7;i++)
            {
                int side=(i&1)==0?-1:1;
                float u=Mathf.Repeat(.303f*i-phase*(4+Mathf.Floor(7*Seed(i+91))),1);
                float opacity=fade*Mathf.Clamp01(Mathf.Min(u,1-u)*6);
                if(opacity<.01f) continue;
                float y=camera+half*(2.7f*u-1.35f);
                float x=180+side*(83+Seed(i+156)*41);
                float a=time*(reef?.81f:.48f)+i*2.87f;
                float reach=(reef?1:-1)*(108+118*Seed(i+130));
                int dark=reef?0x031835:0x261827, light=reef?0x166677:0x76602a;
                float spread=side*(-34+27*Seed(i+6));
                Vector2 Stem(float t)
                {
                    float bend=side*(1-t)*(1-t)*104+spread*t;
                    float wave=Mathf.Sin(a-6*t)*t*(reef?16:5);
                    return new Vector2(x+bend+wave,y+reach*t);
                }
                for(int j=0;j<=24;j++)
                {
                    float t=j/24f;
                    var q=Stem(t);
                    float width=(reef?2.6f:5.6f)*(1-t)+.27f;
                    float strength=opacity*(1-t*t*.68f);
                    V(q.x-width,q.y,dark,(byte)(213*strength));
                    V(q.x+width,q.y,light,(byte)(168*strength));
                    if(j>0) WildlifeStrip(2);
                }
                for(int j=1;j<=10;j++)
                {
                    float t=.14f+.078f*j;
                    var q=Stem(t);
                    float branch=(j%2==0 ? side : -side)*(8+14*Seed(i*12+j));
                    var tip=q+new Vector2(branch,(reef?1:-1)*(reef?38:17)*(1.1f-t*.6f));
                    var mid=(q+tip)*.5f+new Vector2(branch*.2f,3*Mathf.Sin(a+j));
                    var halfLeaf=new Vector2(.16f*(tip.y-q.y),-branch*.17f);
                    for(int part=0;part<=4;part++)
                    {
                        float along=part*.25f;
                        float bulge=4*along*(1-along);
                        var spine=Vector2.Lerp(q,tip,along)+(mid-(q+tip)*.5f)*bulge;
                        var w=halfLeaf*bulge;
                        byte alpha=(byte)(181*opacity*(1-along*.36f));
                        SpiritRow(spine-w,spine+w,dark,light,alpha,part>0);
                    }
                }
            }
        }
    }
}
