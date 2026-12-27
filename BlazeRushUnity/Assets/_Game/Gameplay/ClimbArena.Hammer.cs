using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    public sealed partial class ClimbArena
    {
        // Fold the moving parts into the arena mesh. The two dark suspension
        // cables and chain sit behind the runner and never act as platforms.
        void DrawHammer(BlazePhysicsEngine game,float lo,float hi)
        {
            var h=game.Hammer;
            if(h.Pivot.y<lo-70 || h.Head.y>hi+360) return;
            float old=z;
            float time=game.ElapsedSec;
            Vector2 pivot=h.Pivot;
            z=77;
            game.GetCorridorBounds(pivot.y+62,out float l,out float r);
            for(int side=-1;side<=1;side+=2)
            {
                var top=new Vector2(side<0 ? l-15 : r+15,pivot.y+62);
                Vein(pivot,top,2.9f,0x141523);
                Vein(pivot+Vector2.up,top+Vector2.up,1,0x584959);
            }
            z=63;
            float age=time-h.SmashTime;
            float angle=h.Angle;
            if(h.Smashed) angle*=Mathf.Cos(age*6)*Mathf.Exp(-age*2);
            Vector2 dir=new Vector2(Mathf.Sin(angle),-Mathf.Cos(angle));
            Vector2 normal=new Vector2(-dir.y,dir.x);
            for(int i=1;i<=9;i++)
            {
                Vector2 c=pivot+dir*(i*12);
                if(i%2==0)
                {
                    Vein(c-dir*9,c+dir*9,3.2f,0x15131f);
                    Vein(c-dir*8,c+dir*8,2,0x695464);
                    Vein(c-dir*7-normal,c+dir*7-normal,.65f,0xc79573);
                    continue;
                }
                for(int j=0;j<8;j++)
                {
                    Vector2 Link(int k)
                    {
                        float a=(k+.5f)*Mathf.PI/4;
                        return c+normal*(5.6f*Mathf.Cos(a))+dir*(9*Mathf.Sin(a));
                    }
                    var a=Link(j);
                    var b=Link(j+1);
                    Vein(a,b,2.7f,0x191520);
                    Vein(a,b,1.65f,j>=4 ? 0xb48365 : 0x76555a);
                    if(j>=4) Vein(a,b,.52f,0xffcf8c);
                }
            }
            HammerDisk(pivot,14,8,0,0x151422,0x342639);
            HammerDisk(pivot,11,8,angle,0xf7b966,0x744333);
            HammerDisk(pivot,8,8,angle,0x614855,0x1e1727);
            HammerDisk(pivot,4,6,-angle,0xffcb93,0x955033);
            z=44;
            if(!h.Smashed)
            {
                Vein(h.Head-dir*38,h.Head-dir*24,9,0x211421);
                Vein(h.Head-dir*37,h.Head-dir*29,7.5f,0x95533b);
                Vein(h.Head-dir*36,h.Head-dir*34,7.5f,0xffb965);
                HammerHead(h.Head,angle);
            }
            else HammerBurst(h.Head,age,0);
            if(h.ImpactTime>=0) HammerBurst(h.Impact,time-h.ImpactTime,h.ImpactSide);
            z=old;
        }

        void HammerDisk(Vector2 c,float r,int sides,float angle,int light,int dark)
        {
            float step=2*Mathf.PI/sides;
            Vector2 a=c+r*RayAt(angle);
            for(int i=1;i<=sides;i++)
            {
                Vector2 b=c+r*RayAt(angle+i*step);
                if(a.y+b.y>c.y*2) RockTriangle(c,a,b,dark,light);
                else RockTriangle(c,a,b,light,dark);
                a=b;
            }
        }

        void HammerHead(Vector2 p,float angle)
        {
            const float r=RockHammer.Radius;
            const float step=Mathf.PI/4;
            for(int i=0;i<5;i++) RuneArc(p,r+i*2,2,0,2*Mathf.PI,0xff4118,(byte)(66-12*i));
            HammerDisk(p,r,16,angle,0xffbe56,0xff310c);
            HammerDisk(p,r-1.6f,16,angle,0x251522,0x130e18);
            // Eight basalt teeth with bevels, forged caps and incandescent seams.
            for(int i=0;i<8;i++)
            {
                float a=angle+step*i;
                Vector2 d=RayAt(a),n=new Vector2(-d.y,d.x);
                Vector2 root=p+d*11,corner=p+d*21+n*2;
                Vector2 left=p+d*28-n*10,right=p+d*28+n*10;
                bool lit=d.y-d.x*.6f>0;
                RockTriangle(corner,left,right,0x2a2131,lit ? 0x93808a : 0x61404a);
                RockTriangle(corner,left,root,0x473644,0x201924);
                RockTriangle(corner,right,root,0x87606a,0x34283a);
                Vein(left,right,.7f,lit ? 0xffd79d : 0xde7447);
                Vector2 split=p+RayAt(a+.32f)*19;
                Vector2 end=p+RayAt(a+step*.5f)*28;
                Vein(root+n*5,split,1.6f,0xff4611);
                Vein(split,end,1.1f,0xff6b15);
                Vein(split,end,.48f,0xffe877);
                if(i%2!=0) continue;
                Vein(root,p+d*30,5,0x271825);
                Vein(root,p+d*30,4,0xa45330);
                Vein(root+n*3,p+d*30+n*3,.75f,0xffc578);
                HammerDisk(p+d*23,2.4f,6,a,0xffe5aa,0x6e332b);
            }
            HammerDisk(p,16,8,angle+step*.5f,0xffd585,0xa5411f);
            HammerDisk(p,14,8,angle+step*.5f,0x483345,0x16111d);
            HammerDisk(p,11,8,angle,0xe63c0a,0x841521);
            HammerDisk(p,8,8,angle,0xffeb6a,0xff5c0e);
            HammerDisk(p,4,6,angle,0xfffbd9,0xffce46);
        }

        void HammerBurst(Vector2 origin,float age,int side)
        {
            bool shattered=side==0;
            float fade=1-age/(shattered ? .72f : .4f);
            if(fade<=0) return;
            z=39;
            if(age<.2f)
                RuneArc(origin,9+age*(shattered ? 390 : 180),4-age*18,0,2*Mathf.PI,0xffac42,(byte)(210-1000*age));
            for(int i=0;i<(shattered ? 38 : 19);i++)
            {
                float a=shattered ? i*2.4f : (side>0 ? Mathf.PI : 0)+(Seed(i+491)-.5f)*2.7f;
                Vector2 d=RayAt(a);
                float speed=65+Seed(i+184)*290;
                Vector2 p=origin+d*(speed*age+(shattered ? 12 : 0))-Vector2.up*(420*age*age);
                if(i%3!=0)
                {
                    Vein(p,p-d*fade*8,fade*.9f,i%2==0 ? 0xffffb0 : 0xff7717);
                    continue;
                }
                float size=(shattered ? 11 : 5)*fade*(.6f+Seed(i+21));
                Vector2 edge=RayAt(a+age*9)*size;
                Vector2 axis=new Vector2(-edge.y,edge.x);
                RockTriangle(p+edge,p-edge,p+axis,0xc6774c,0x49303e);
                RockTriangle(p-edge,p+edge,p-axis*.48f,0x392739,0x1b1624);
                Vein(p+edge,p+axis,fade*.86f,0xff8525);
            }
        }
    }
}
