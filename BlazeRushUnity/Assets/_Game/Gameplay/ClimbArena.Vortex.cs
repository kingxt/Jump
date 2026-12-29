using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    public sealed partial class ClimbArena
    {
        const int VortexBlue=0x488aff, VortexIce=0x94faff, VortexViolet=0x8653ff;
        const int VortexGold=0xffad21, VortexLight=0xfffbc7;

        // A soft falloff either side of a narrow luminous ridge. All ribbons,
        // including the launch trail, live in the arena's existing colour mesh.
        void VortexRow(Vector2 p,Vector2 wing,int core,int edge,byte light,bool join)
        {
            int n=points.Count;
            var a=p-wing;
            var b=p-wing*.21f;
            var c=p+wing*.21f;
            var d=p+wing;
            V(a.x,a.y,edge,0);
            V(b.x,b.y,edge,(byte)(light*.77f));
            V(p.x,p.y,core,light);
            V(c.x,c.y,edge,(byte)(light*.77f));
            V(d.x,d.y,edge,0);
            if(!join) return;
            for(int i=n;i<n+4;i++)
            {
                indices.Add(i-5); indices.Add(i-4); indices.Add(i);
                indices.Add(i); indices.Add(i-4); indices.Add(i+1);
            }
        }

        void VortexDisk(Vector2 p,float r,int spin,float time)
        {
            CrystalGlow(p,r*1.82f,0x41209a,217,0);
            CrystalGlow(p,r*1.32f,0x0c0935,255,0);
            CrystalGlow(p,r*.94f,0x3844e2,221,0);

            // Outer streams lag the core. Different angular speeds and a
            // second, fine filament keep the arms from moving as rigid blades.
            for(int layer=0;layer<2;layer++)
            for(int arm=0;arm<3;arm++)
            {
                bool thin=layer==1;
                float phase=2.0944f*arm+time*(thin?2.86f:2.27f)+layer*.8f;
                bool violet=arm==1 || (thin && arm==0);
                const int steps=36;
                for(int j=0;j<=steps;j++)
                {
                    float u=j/(float)steps;
                    float t=1-u;
                    float wave=Mathf.Sin(8*u+time*3.75f+arm);
                    Vector2 axis=RayAt(spin*(phase+2.9f*t+2.3f*t*t+wave*.14f));
                    float radius=r*(.28f+u*(1.07f+.06f*wave));
                    float w=r*(thin?.058f:.26f)*(.22f+3.1f*u*t);
                    float brightness=(thin?186:229)*Mathf.Clamp01(t*1.63f)*(1-u*.4f);
                    VortexRow(p+axis*radius,axis*w,violet?0xe3bfff:VortexIce,
                        violet?VortexViolet:VortexBlue,(byte)brightness,j>0);
                }
            }
            for(int i=0;i<35;i++)
            {
                float u=Mathf.Repeat(Seed(i+498)+time*(.45f+Seed(i+144)*.49f),1);
                float a=spin*(i*2.4f+2.8f*u+3.2f*u*u);
                float size=r*Mathf.Min(u*5,1-u)*(.023f+.024f*Seed(i+661));
                var q=p+RayAt(a)*r*(1.59f-u*1.27f);
                if(i%4==0) BoulderChip(q,size*2.15f,a*1.8f,i%12==0);
                else
                {
                    bool ember=i%5==0;
                    var tangent=RayAt(a+spin*1.34f);
                    Vein(q,q-tangent*size*3.3f,size*.32f,ember?0xf77529:VortexBlue);
                    Diamond(q.x,q.y,size*.75f,VortexViolet,ember?0xffba39:VortexIce,0xffffff,234);
                }
            }
            // A dark lens with a continuous blue rim and moving specular arcs.
            float hole=r*(.315f+.011f*Mathf.Sin(time*6));
            CrystalGlow(p,hole*1.63f,0x67daff,249,0);
            CrystalGlow(p,hole,0x05021b,255,255);
            RuneArc(p,hole,r*.037f,0,2*Mathf.PI,0xbfc5ff,239);
            for(int i=0;i<2;i++)
                RuneArc(p,hole-r*.01f,r*.052f,spin*time*3+i*Mathf.PI,1.45f,
                    i==0?0xf0ffff:0xe1acff,255);
        }

        void VortexGate(GravityVortex v,float time)
        {
            float start=GravityVortex.GoldStart,end=GravityVortex.GoldEnd;
            float charge=v.Ready ? .16f+.06f*Mathf.Sin(time*4) :
                Mathf.SmoothStep(.17f,.84f,(v.Age-start+.26f)/.26f);
            if(v.InGold) charge=1;
            else if(v.Orbiting && v.Age>end) charge=0;
            // Sample the simulation directly so both walls, all radii and
            // both ends of the touch window exactly match the orbit.
            int layers=v.InGold?3:2;
            for(int layer=0;layer<layers;layer++)
            for(int j=0;j<=24;j++)
            {
                float u=j/24f;
                Vector2 p=v.Point(Mathf.Lerp(start,end,u));
                var axis=(p-v.Center).normalized;
                if(layer==0)
                    VortexRow(p,axis*(9+7*charge),0xffda51,0xff8226,(byte)(98+118*charge),j>0);
                else if(layer==1)
                    VortexRow(p,axis*(3.8f+charge*1.7f),v.InGold?0xffffff:VortexLight,VortexGold,255,j>0);
                else
                    VortexRow(p+axis*10,axis*3,0xffffff,VortexGold,230,j>0);
            }
            for(int i=0;i<2;i++)
            {
                var p=v.Point(i==0?start:end);
                CrystalGlow(p,11+7*charge,VortexGold,(byte)(141+110*charge),0);
                if(v.InGold)
                {
                    Vein(p-Vector2.right*8,p+Vector2.right*8,.73f,VortexLight);
                    Vein(p-Vector2.up*10,p+Vector2.up*10,.73f,VortexLight);
                }
                Diamond(p.x,p.y,3.5f+charge,0xac460b,VortexGold,0xffffee,255);
                Diamond(p.x,p.y,2+charge*.8f,VortexGold,0xffffff,VortexLight,255);
            }
            if(!v.InGold) return;
            for(int i=0;i<12;i++)
            {
                float u=Mathf.Repeat((v.Age-start)*4+Seed(170+i),1);
                var axis=v.Point(Mathf.Lerp(start,end,(i+.5f)/12))-v.Center;
                var q=v.Center+axis*(1.1f+.35f*u);
                Diamond(q.x,q.y,(1-u)*2.2f,VortexGold,0xffffff,VortexLight,247);
            }
        }

        struct VortexSample { public Vector2 point; public float time; }
        readonly VortexSample[] vortexPath=new VortexSample[48];
        int vortexCount,vortexOffset;

        // Use the actual interpolated runner, including entry and early taps.
        // One buffer continues across the transition from orbit to free flight.
        void VortexTrail(BlazePhysicsEngine game,Vector2 runner)
        {
            var v=game.Vortex;
            if(v.Ready || game.OnCord || game.IsInvincibleRush) { vortexCount=0; return; }
            float time=game.ElapsedSec;
            int n=vortexPath.Length;
            if(vortexOffset!=game.OffsetMeters) vortexCount=0;
            vortexOffset=game.OffsetMeters;
            if(vortexCount==0 || time>vortexPath[(vortexCount-1)%n].time)
            {
                vortexPath[vortexCount%n]=new VortexSample { point=runner,time=time };
                vortexCount++;
            }
            bool gold=v.Perfect || v.InGold;
            int core=gold?VortexLight:0xeaffff, edge=gold?VortexGold:0x48c9ff;
            float glow=v.Released ? Mathf.Clamp01((.85f-v.Age)*4) : 1;
            CrystalGlow(runner,27,edge,(byte)(147*glow),0);
            int first=Mathf.Max(0,vortexCount-n);
            for(int j=vortexCount-1;j>first;j--)
            {
                var sample=vortexPath[j%n];
                float u=(time-sample.time)/.30f;
                if(u>1) break;
                float fade=(1-u)*glow;
                var d=(sample.point-vortexPath[(j-1)%n].point).normalized;
                var normal=new Vector2(-d.y,d.x);
                float width=v.Released && gold?18:11;
                VortexRow(sample.point,normal*(width*fade),core,edge,(byte)(250*fade),j<vortexCount-1);
            }
            // Finish the strip before adding independent spark geometry.
            for(int j=(vortexCount-1)/3*3;j>first;j-=3)
            {
                var sample=vortexPath[j%n];
                float u=(time-sample.time)/.30f;
                if(u>1) break;
                float fade=(1-u)*glow;
                var d=(sample.point-vortexPath[(j-1)%n].point).normalized;
                var normal=new Vector2(-d.y,d.x);
                var p=sample.point+normal*(Seed(j+187)-.5f)*(34+20*u);
                Diamond(p.x,p.y,2*fade,edge,core,0xffffff,234);
            }
        }

        void VortexBurst(GravityVortex v)
        {
            float age=v.Age;
            if(age>.52f) return;
            int tint=v.Perfect ? VortexGold : VortexIce;
            int flash=v.Perfect ? VortexLight : 0xeaffff;
            float fade=1-age/.52f;
            CrystalGlow(v.ReleasePoint,55,tint,(byte)(212*fade*fade),0);
            for(int i=0;i<24;i++)
            {
                var d=RayAt(i*2.4f);
                var p=v.ReleasePoint+d*(7+age*(68+Seed(i+241)*155))+Vector2.up*(age*98);
                Vein(p,p-d*9*fade,.88f*fade,tint);
                Diamond(p.x,p.y,2*fade,tint,flash,0xffffff,225);
            }
            if(age<.12f) return;
            float t=(age-.12f)/.4f;
            CrystalGlow(v.Center,62,flash,(byte)(255*(1-t)*(1-t)),0);
            RuneArc(v.Center,6+95*t,3*(1-t),0,2*Mathf.PI,tint,(byte)(242*(1-t)));
        }

        void DrawVortex(BlazePhysicsEngine game,Vector2 runner,float lo,float hi)
        {
            var v=game.Vortex;
            float old=z;
            z=62; // In front of the cliff, behind the cord, runner and pickups.
            if(v.Center.y>lo-120 && v.Center.y<hi+120)
            {
                float scale=v.Released?Mathf.SmoothStep(1,0,v.Age/.16f):1;
                if(scale>.04f) VortexDisk(v.Center,v.Radius*scale,-v.Side,game.ElapsedSec);
                if(v.Released) VortexBurst(v);
                else VortexGate(v,game.ElapsedSec);
            }
            VortexTrail(game,runner);
            z=old;
        }
    }
}
