using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    public sealed partial class ClimbArena
    {
        // Anchor gusts to the shaft. The repeat period divides the 800 m origin shift.
        void DrawCrosswind(BlazePhysicsEngine game,float lo,float hi,float time,Vector2 runner,
            ElasticBandView.Footprint span)
        {
            const int step=40;
            for(int row=Mathf.FloorToInt(lo/step);row*step<hi;row++)
            {
                int id=(row%(ClimbRoute.CycleU/step))*29;
                float y=row*step+4+32*Seed(id);
                float wind=game.WindAt(y);
                if(wind==0) continue;

                game.GetCorridorBounds(y,out float l,out float r);
                float sign=Mathf.Sign(wind);
                float strength=Mathf.Clamp01(Mathf.Abs(wind)/350);
                float speed=(135+155*strength)*(.83f+.34f*Seed(id+1));
                float width=r-l;
                float origin=sign>0 ? l : r;
                float wave=6.28f*Seed(id+2)+time*2.6f;
                if((row&1)==0)
                {
                    float length=Mathf.Min(width*.57f,60+47*Seed(id+3));
                    float head=Mathf.Repeat(time*speed+Seed(id+4)*(width+length),width+length);
                    float phase=wave+head*.031f;
                    var tip=new Vector2(origin+sign*head,y);
                    Wisp(tip,sign,length,phase,l,r,runner,span,1);
                    if(Seed(id+5)>.47f)
                        Wisp(tip-new Vector2(13*sign,4),sign,length*.68f,phase-.4f,l,r,runner,span,.52f);
                }

                // Hot cinders skim the current. Cooler flakes tumble and lag behind.
                float spark=Mathf.Repeat(time*speed*.89f+Seed(id+6)*width,width);
                var p=new Vector2(origin+sign*spark,y+7*Mathf.Sin(wave+spark*.049f));
                float fade=WindFade(p,l,r,runner,span);
                if(fade>0)
                {
                    float flicker=.76f+.24f*Mathf.Sin(time*12+id);
                    var tail=p-new Vector2(sign*(7+12*Seed(id+7)),3*Mathf.Cos(wave+spark*.049f));
                    int i=points.Count;
                    V(tail.x,tail.y,0xff4914,0);
                    V(p.x,p.y-1.15f,0xff651b,(byte)(190*fade*flicker));
                    V(p.x,p.y+1.15f,0xffcc5e,(byte)(210*fade*flicker));
                    indices.Add(i);indices.Add(i+1);indices.Add(i+2);
                    Diamond(p.x,p.y,1.55f,0xff561a,0xffc349,0xfff5bc,(byte)(245*fade*flicker));
                }

                for(int n=0;n<2;n++)
                {
                    float drift=Mathf.Repeat(time*speed*(.32f+.29f*Seed(id+8+n))+Seed(id+10+n)*width,width);
                    float a=wave+drift*.067f+n*3;
                    var ash=new Vector2(origin+sign*drift,y+10*Mathf.Sin(a)+n*13-7);
                    fade=WindFade(ash,l,r,runner,span);
                    if(fade<=0) continue;
                    var axis=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(1.3f+1.8f*Seed(id+12+n));
                    var edge=new Vector2(-axis.y,axis.x)*.48f;
                    int i=points.Count;
                    V(ash.x-axis.x,ash.y-axis.y,0x79818a,(byte)(125*fade));
                    V(ash.x+edge.x,ash.y+edge.y,0xded5c1,(byte)(172*fade));
                    V(ash.x+axis.x,ash.y+axis.y,0xd2c6b6,(byte)(108*fade));
                    V(ash.x-edge.x,ash.y-edge.y,0x5e6571,(byte)(130*fade));
                    foreach(int index in Horizon) indices.Add(i+index);
                }
            }
        }

        static float WindFade(Vector2 p,float l,float r,Vector2 runner,ElasticBandView.Footprint span)
        {
            float fade=Mathf.Clamp01((Mathf.Min(p.x-l,r-p.x)-4)/20);
            fade*=Mathf.Clamp01((Vector2.Distance(p,runner)-35)/31);
            if(span.alpha>0)
            {
                var ab=span.end-span.start;
                float t=Mathf.Clamp01(Vector2.Dot(p-span.start,ab)/Mathf.Max(1,ab.sqrMagnitude));
                float distance=Vector2.Distance(p,span.start+ab*t);
                fade*=1-span.alpha*Mathf.Clamp01((32+Mathf.Abs(span.sag)-distance)/19);
            }
            return fade;
        }

        // Fade both edges of a curved ribbon. A brighter leading crest pulls a long diffuse tail.
        void Wisp(Vector2 tip,float sign,float length,float phase,float l,float r,Vector2 runner,
            ElasticBandView.Footprint span,float intensity)
        {
            const int steps=14;
            for(int j=0;j<=steps;j++)
            {
                float t=j/(float)steps;
                float s=length*(1-t);
                float curl=phase-s*.048f;
                var p=new Vector2(tip.x-sign*s,tip.y+5.5f*Mathf.Sin(curl)+1.8f*Mathf.Sin(2*curl));
                float weight=t*Mathf.Clamp01((1-t)*5);
                float fade=WindFade(p,l,r,runner,span)*weight*intensity;
                float radius=(.36f+2.1f*weight)*intensity;
                int i=points.Count;
                V(p.x,p.y-radius,0x7eb9d8,0);
                V(p.x,p.y,0xc7edf5,(byte)(170*fade));
                V(p.x,p.y+radius,0x90cfe4,0);
                if(j==0) continue;
                for(int k=i;k<=i+1;k++)
                {
                    indices.Add(k-3); indices.Add(k-2); indices.Add(k);
                    indices.Add(k); indices.Add(k-2); indices.Add(k+1);
                }
            }
        }
    }
}
