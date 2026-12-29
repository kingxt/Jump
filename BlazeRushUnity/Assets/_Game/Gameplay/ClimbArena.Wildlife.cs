using UnityEngine;

namespace BlazeRush.Gameplay
{
    public sealed partial class ClimbArena
    {
        // A shoal and a ray alternate every 100 m. Wrap identity only after
        // computing travel so a ray can swim through the 3000 m seam.
        void DrawWildlife(float camera,float half,float time,float lap,float weight)
        {
            if(weight<.001f) return;
            float depth=z,opacity=opacityScale;
            z=98;
            const int rows=LayerMeters/200;
            float band=lap*rows;
            for(int layer=0;layer<2;layer++)
            {
                float step=layer==1 ? band-.5f : band;
                int row=Mathf.FloorToInt(step+.5f);
                float travel=step-row;
                row%=rows;
                float phase=row*2.37f+layer;
                float height=.32f-2.48f*travel;
                float fade=Mathf.SmoothStep(0,1,(.85f-height)/.25f)*
                    Mathf.SmoothStep(0,1,(height+.44f)/.55f);
                if(fade<.005f) continue;
                int dir=(row&1)==0 ? 1 : -1;
                float x=(layer==1 ? 158 : 200)
                    +dir*travel*144+18*Mathf.Sin(time*.39f+phase);
                var center=new Vector2(x,camera+half*height+6*Mathf.Sin(phase+time*.77f));
                opacityScale=opacity*fade*weight;
                if(layer==0) Manta(center,dir,time,phase);
                else Shoal(center,-dir,time,phase);
            }
            opacityScale=opacity;
            z=depth;
        }

        // Join two neighbouring cross sections of a fin, tail or wing.
        void WildlifeStrip(int width)
        {
            int first=points.Count-width;
            for(int i=first;i<points.Count-1;i++)
            {
                indices.Add(i-width); indices.Add(i-width+1); indices.Add(i);
                indices.Add(i); indices.Add(i-width+1); indices.Add(i+1);
            }
        }

        void Manta(Vector2 center,int dir,float time,float phase)
        {
            const int ink=0x031e37,blue=0x063655;
            float beat=time*2.65f+phase;
            float bank=dir*(.64f+.12f*Mathf.Sin(time*.72f+phase));
            var wing=new Vector2(Mathf.Cos(bank),-Mathf.Sin(bank));
            var nose=new Vector2(-wing.y,wing.x);
            Vector2 At(float x,float y) => center+wing*x+nose*y;

            // The tip lags the root, and the trailing edge lags the leading
            // edge. Shorten the projected span as a wing banks out of plane.
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<=18;i++)
                {
                    float u=i/18f;
                    float t=beat-2.25f*u+side*.31f;
                    float wave=Mathf.Sin(t);
                    float x=side*67*u*(1-.19f*u*wave*wave);
                    float lift=u*u*(15*wave-4);
                    float lead=lift+19-6*u-13*u*u;
                    float back=lift-(1-u)*(24-31*u+9*u*u+6*u*Mathf.Sin(t-.75f));
                    var a=At(x,lead);
                    var b=At(x,Mathf.Lerp(lead,back,.085f));
                    var c=At(x,Mathf.Lerp(lead,back,.46f));
                    var d=At(x,back);
                    V(a.x,a.y,ink,208);
                    V(b.x,b.y,0x239299,(byte)(102+wave*31));
                    V(c.x,c.y,blue,215);
                    V(d.x,d.y,ink,221);
                    if(i>0) WildlifeStrip(4);
                }

                // Rolled cephalic fins frame the mouth. Three short gill
                // slits on each side trace the underside as the ray turns.
                for(int i=0;i<=6;i++)
                {
                    float u=i/6f;
                    float x=side*(9+4*u-8*u*u);
                    float y=17+12*u;
                    var a=At(x-side*3*(1-u),y);
                    var b=At(x+side*2*(1-u),y);
                    V(a.x,a.y,0x0e666f,164);
                    V(b.x,b.y,ink,219);
                    if(i>0) WildlifeStrip(2);
                }
                for(int i=0;i<3;i++)
                {
                    float y=10-3*i;
                    Vein(At(4*side,y-2),At((11-i)*side,y),.54f,0x176477);
                }
            }

            for(int i=0;i<=20;i++)
            {
                float u=i/20f;
                float bend=12*u*Mathf.Sin(beat*.62f-5*u);
                var p=At(bend,-22-60*u);
                var r=wing*(.35f+1.8f*(1-u)*(1-u));
                V(p.x-r.x,p.y-r.y,ink,197);
                V(p.x+r.x,p.y+r.y,blue,178);
                if(i>0) WildlifeStrip(2);
            }
        }

        void Shoal(Vector2 center,int dir,float time,float phase)
        {
            for(int i=0;i<8;i++)
            {
                float wave=phase+.8f*i+time*2;
                var p=center+new Vector2(dir*(46-14*i+4*Mathf.Sin(wave)),
                    40*(Seed(i+516)-.5f)+5*Mathf.Cos(wave));
                float size=5+4*Seed(i+737);
                var axis=new Vector2(dir,.21f+.14f*Mathf.Sin(wave))*size;
                var fin=new Vector2(-axis.y*dir,axis.x*dir)*.35f;
                var tail=p-axis*.78f;
                RockTriangle(p+axis,p+fin,tail,0x063454,0x105371);
                RockTriangle(p+axis,p-fin,tail,0x063454,0x0b4564);
                var tip=tail-axis*(.39f+.14f*Mathf.Sin(wave*4));
                RockTriangle(tail,tip+fin,tip-fin,0x073854,0x0d516a);
            }
        }
    }
}
