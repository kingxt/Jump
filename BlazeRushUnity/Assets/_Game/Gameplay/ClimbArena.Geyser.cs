using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    public sealed partial class ClimbArena
    {
        void DrawGeyser(LavaGeyser vent,float lo,float hi)
        {
            var jet=vent.Path;
            var mouth=jet.Mouth;
            if(mouth.y>hi+80 || mouth.y+GeyserPath.Height<lo) return;

            float old=z;
            int tick=vent.Ticks;
            const int end=LavaGeyser.WarmupTicks+LavaGeyser.FlowTicks;
            float time=tick*BlazePhysicsEngine.FIXED_DT;
            float heat=Mathf.Clamp01(tick/(float)LavaGeyser.WarmupTicks)*Mathf.Clamp01((end+24-tick)/24f);
            float flow=Mathf.Clamp01((tick-LavaGeyser.WarmupTicks+1)/6f)*Mathf.Clamp01((end+16-tick)/16f);
            if(vent.Spent)
            {
                float tail=Mathf.Clamp01(1-(tick-vent.ReleaseTick)/24f);
                heat*=tail;
                flow*=tail;
            }
            float pulse=.5f+.5f*Mathf.Sin(time*21);
            VentRock(jet,heat);
            z=61; // in front of the vent, behind coins (54), cord and character
            CrystalGlow(mouth,48+heat*16,0xff860e,(byte)(21+heat*(40+12*pulse)),0);
            CrystalGlow(mouth,17+heat*6,0xffea77,(byte)(38+heat*(92+21*pulse)),0);
            if(flow>0)
            {
                float reach=vent.Reach;
                // Diffuse body with slim, independently travelling wind filaments.
                for(int layer=0;layer<7;layer++)
                {
                    bool mist=layer==0;
                    float phase=layer*2.4f-time*(4.7f+.42f*layer);
                    const int rows=40;
                    for(int i=0;i<=rows;i++)
                    {
                        float h=reach*i/rows;
                        float u=h/GeyserPath.Height;
                        float angle=phase+u*(8+layer*.93f);
                        float fade=Mathf.Clamp01((reach-h)/83)*flow;
                        var p=jet.At(h);
                        float radius=jet.Radius(h);
                        if(mist)
                        {
                            float glow=1/(1+h*.048f);
                            JetRow(p,radius*1.46f,0xffcf7a,0xff8d28,
                                (byte)((85*(1-u)+154*glow)*fade),i!=0);
                            continue;
                        }
                        float swirl=Mathf.Sin(angle);
                        float sweep=.4f+.6f*Mathf.Clamp01(h/110);
                        p.x+=jet.Inward*radius*sweep*(.64f*swirl+.22f*Mathf.Sin(phase+u*17));
                        float crest=.5f+.5f*Mathf.Cos(angle+.3f*layer);
                        float weight=(.14f+crest*crest)*(.83f+.17f*Mathf.Sin(time*8+layer));
                        float width=(layer<4 ? 14 : 5)*(.68f+weight)*(.55f+.45f*sweep);
                        float alpha=(.61f+1.8f/(1+h*.025f))*weight*(1-u*.49f)*fade;
                        JetRow(p,width,layer<4 ? 0xffe9a6 : 0xfffbe3,0xffb641,
                            (byte)(255*Mathf.Clamp01(alpha*(vent.Lifting ? 1.22f : 1))),i!=0);
                    }
                }
            }
            // The pre-eruption sparks stay at the mouth. Only the active jet
            // sends bright flecks up the full path.
            for(int i=0;heat>0 && i<25;i++)
            {
                float u=Mathf.Repeat(Seed(451+i)+time*(.84f+.91f*Seed(i+890)),1);
                float h=flow>0 ? Mathf.Min(vent.Reach,u*GeyserPath.Height) : u*49;
                if(flow>0 && h>=vent.Reach) continue;
                var p=jet.At(h);
                p.x+=(Seed(737+i)*2-1)*(jet.Radius(h)+9)+6*Mathf.Sin(i+time*6+u*7);
                float size=(.55f+Seed(i+814)*.86f)*Mathf.Sin(Mathf.PI*u);
                byte a=(byte)(heat*(flow>0 ? 245 : 108));
                if(i%3==0) CrystalGlow(p,5*size,0xff9617,(byte)(a*.63f),0);
                Face(p.x-size,p.x+size,p.x+jet.Slope*6,p.x+jet.Slope*6,p.y,size*6,0xff9d20,0xfff7c0,a);
                Diamond(p.x,p.y,size,0xff8221,0xffd546,0xffffdb,a);
            }
            z=old;
        }

        // Five vertices give each ribbon a fine luminous ridge with soft edges.
        void JetRow(Vector2 p,float width,int core,int mid,byte glow,bool join)
        {
            int start=points.Count;
            V(p.x-width,p.y,mid,0);
            V(p.x-width*.24f,p.y,mid,(byte)(glow*.55f));
            V(p.x,p.y,core,glow);
            V(p.x+width*.24f,p.y,mid,(byte)(glow*.55f));
            V(p.x+width,p.y,mid,0);
            if(!join) return;
            for(int k=start;k<start+4;k++)
            {
                indices.Add(k-5);indices.Add(k-4);indices.Add(k);
                indices.Add(k);indices.Add(k-4);indices.Add(k+1);
            }
        }

        void VentRock(GeyserPath jet,float heat)
        {
            // Mirror the whole outcrop, including the tilted elliptical crater.
            var p=jet.Mouth;
            int s=jet.Inward;
            Vector2 P(float x,float y) => new Vector2(p.x+s*x,p.y+y-x*.22f);
            var root=P(-56,-78);
            var toe=P(-18,-29);
            var ridge=P(6,-15);
            var lip=P(32,-1);
            var split=P(-26,-14);
            z=77;
            RockTriangle(P(-80,30),P(-80,-69),split,0x31192b,0x17101e);
            RockTriangle(P(-80,-69),split,root,0x663441,0x180e22);
            RockTriangle(P(-80,30),split,P(-14,4),0x59313a,0x20172b);
            RockTriangle(root,split,toe,0x201126,0x673035);
            RockTriangle(root,toe,lip,0x16111e,0x391f32);
            RockTriangle(P(-29,-54),P(-33,-24),P(22,-14),0x251522,0x090814);
            RockTriangle(P(-29,-54),P(-12,-30),P(22,-14),0x3e2432,0x251622);
            RockTriangle(toe,ridge,lip,0x150f1c,0x603338);
            RockTriangle(split,ridge,toe,0x4d2530,0x140d1e);
            RockTriangle(split,ridge,P(-14,4),0x2c1f2c,0x793837);
            RockTriangle(ridge,lip,P(-14,4),0x291826,0xa65831);
            z=63;
            // Dark overlapping scales and branching seams tie the socket into the wall.
            var barb=P(-42,20);
            RockTriangle(barb,split,P(-14,1),0x5e3944,0x170d1d);
            RockTriangle(barb,P(-28,8),P(-14,1),0x221325,0xb95622);
            RockTriangle(P(-36,-35),P(-41,-11),toe,0x1e1424,0x754134);
            RockTriangle(P(-36,-35),toe,P(-41,-47),0x432434,0x1a1020);
            RockTriangle(P(-33,-28),P(-4,-12),P(-26,-18),0x241c2f,0x693831);
            RockTriangle(ridge,P(-4,-12),P(-26,-18),0xee8939,0x3f2834);
            RockTriangle(ridge,P(-26,-18),toe,0x23172a,0x4e3036);
            RockTriangle(P(-33,-51),toe,P(13,-18),0x372134,0x110f1f);
            RockTriangle(P(-33,-51),P(-23,-39),P(13,-18),0x1a1021,0x603542);
            RockTriangle(ridge,P(17,-10),lip,0x7a4141,0x331e2e);
            RockTriangle(ridge,P(17,-10),P(-12,-9),0x6f4142,0x1c1424);
            Vein(toe,P(-36,-35),.7f,0xff761b);
            Vein(toe,P(-27,-19),.85f,0xff8c1c);
            Vein(P(-27,-19),P(-41,-11),.46f,0xff5812);
            Vein(toe,ridge,.83f,0xffb12c);
            Vein(ridge,P(16,-9),.6f,0xff761b);
            Vein(P(16,-9),lip,.4f,0xffc962);

            const int slices=24;
            Vector2 last=default,inner=default;
            for(int i=0;i<=slices;i++)
            {
                var v=RayAt(i%slices*(2*Mathf.PI/slices));
                float r=25+Seed(653+i%slices)*5;
                Vector2 a=P(v.x*r,v.y*r*.32f);
                Vector2 b=P(v.x*18,v.y*4.8f);
                if(i>0)
                {
                    RockTriangle(a,last,inner,i%3==0 ? 0x935233 : 0x543243,0x201321);
                    RockTriangle(inner,a,b,0xfe952c,i%2==0 ? 0x6c3325 : 0x271628);
                    RockTriangle(p,b,inner,0xffffbf,0xff7510);
                    Vein(inner,b,.6f,0xffb637);
                    if(i%4==1) Vein(a,b,.45f,0xffad41);
                    if(heat>0)
                    {
                        opacityScale=heat;
                        RockTriangle(p,b,inner,0xffffff,0xffe460);
                        opacityScale=1;
                    }
                }
                last=a;
                inner=b;
            }
        }
    }
}
