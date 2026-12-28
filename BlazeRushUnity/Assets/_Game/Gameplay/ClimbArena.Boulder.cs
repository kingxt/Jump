using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    public sealed partial class ClimbArena
    {
        // A closed, irregular basalt polyhedron. Rotate its vertices and seams
        // together, then submit only front faces to the existing arena mesh.
        const int RingSize=9, Rings=4;
        static readonly Vector3[] Basalt=BuildBoulder();
        readonly Vector3[] tilted=new Vector3[Basalt.Length];

        static Vector3[] BuildBoulder()
        {
            var rock=new Vector3[RingSize*Rings+2];
            rock[0]=new Vector3(-.12f,.07f,.97f);
            rock[rock.Length-1]=new Vector3(.04f,-.06f,-1);
            for(int row=0;row<Rings;row++)
            for(int k=0;k<RingSize;k++)
            {
                int i=1+row*RingSize+k;
                float a=(k+.38f*(row%2)+Seed(24+i)*.25f)*(2*Mathf.PI/RingSize);
                float latitude=(row+1+(Seed(312+i)-.5f)*.44f)*Mathf.PI/(Rings+1);
                float width=Mathf.Sin(latitude);
                rock[i]=new Vector3(width*Mathf.Cos(a),width*Mathf.Sin(a),Mathf.Cos(latitude))*
                    (.90f+.22f*Seed(202+i));
            }
            return rock;
        }

        static int BoulderVertex(int row,int k) =>
            row<0 ? 0 : row>=Rings ? Basalt.Length-1 : 1+row*RingSize+k%RingSize;

        void BoulderFace(int ai,int bi,int ci,int seam,float heat)
        {
            var a=tilted[ai];
            var b=tilted[bi];
            var c=tilted[ci];
            var n=Vector3.Cross(b-a,c-a);
            if(n.z<=0) return;
            n.Normalize();
            float light=.64f*n.y-.45f*n.x+.43f*n.z;
            int top=light>.68f ? 0xb68065 : light>.28f ? 0x74515b : light>-.2f ? 0x493749 : 0x352435;
            int low=light>.68f ? 0x58404b : light>.28f ? 0x332639 : 0x181322;
            if(n.z<.46f && n.y<0) top=0xc64420;
            RockTriangle(a,b,c,top,low);
            if(seam==0) return;
            // Seams run along a few connected edges. The orange branch and
            // its pale centre are attached to the same face during tumbling.
            Vector2 x=a,y=seam==1 ? b : c,branch=seam==1 ? c : b;
            Vector2 joint=Vector2.Lerp(x,y,.59f);
            Vein(x,y,2.1f,0x681722);
            Vein(x,y,.72f+.74f*heat,0xff430c);
            Vein(x,y,.19f+.46f*heat,0xffcd58);
            if((ai+bi)%3==0)
            {
                var elbow=Vector2.Lerp(joint,branch,.24f);
                Vein(joint,elbow,.65f,0xff8126);
                Vein(elbow,elbow+(x-joint)*.38f,.37f,0xff520e);
            }
        }

        void BoulderBody(FallingBoulder b,Vector2 pos,float heat)
        {
            float a=b.Angle*Mathf.Rad2Deg;
            var turn=Quaternion.Euler(21+a*.53f,-12+a*.42f,8+a);
            for(int i=0;i<Basalt.Length;i++)
                tilted[i]=(Vector3)pos+turn*Basalt[i]*b.Radius;
            for(int row=-1;row<Rings;row++)
            for(int k=0;k<RingSize;k++)
            {
                int left=BoulderVertex(row,k),right=BoulderVertex(row,k+1);
                int lower=BoulderVertex(row+1,k),next=BoulderVertex(row+1,k+1);
                bool split=k%3==1 && (k!=4 || row>=1);
                bool arc=row==1 && (k<2 || k>=6);
                if(row>=0) BoulderFace(left,lower,right,split ? 1 : arc ? 2 : 0,heat);
                if(row<Rings-1) BoulderFace(lower,next,right,row<0 && split ? 1 : 0,heat);
            }
        }

        void DrawRockScar(FallingBoulder b,float glow)
        {
            // Sample the actual cliff silhouette so the hot fracture stays
            // embedded after the rock rolls away, even on a sharp overhang.
            Vector2 Edge(float dy,float depth)
            {
                float y=b.Seat.y+dy;
                ClimbRoute.Bounds(y,out float l,out float r);
                return new Vector2((b.Side<0 ? l : r)+b.Side*depth,y);
            }
            var root=Edge(0,17);
            for(int i=-4;i<4;i++)
            {
                float h=b.Radius*.31f;
                var rim=Edge(h*i,-1);
                var next=Edge(h*(i+1),-1);
                var shard=Edge(h*(i+.4f),5+Seed(482+i)*6);
                RockTriangle(root,rim,next,0x0c0815,0x281829);
                RockTriangle(rim,next,shard,i%3==0 ? 0x8e4333 : 0x492734,0x190f20);
                Vein(rim,shard,.38f+.68f*glow,0xd2350a);
            }
            for(int sign=-1;sign<=1;sign+=2)
            {
                float y=b.Radius*sign*.72f;
                var a=Edge(y,2);
                var c=Edge(y*1.38f,13);
                var d=Edge(y*1.68f,10);
                var tip=Edge(y*2.3f,24);
                Vein(a,c,2.4f,0x611924);
                Vein(a,c,.68f+glow,0xff6512);
                Vein(c,d,.65f+glow*.54f,0xff5211);
                Vein(d,tip,.6f,0xe44311);
                Vein(c,Edge(y*1.45f,25),.55f,0xe94e18);
                CrystalGlow(c,13,0xff5110,(byte)(90*glow),0);
            }
        }

        void DrawBoulder(FallingBoulder b,float lo,float hi)
        {
            float old=z;
            float t=b.Age;
            bool warning=b.Phase==BoulderPhase.Warning;
            float heat=warning ? Mathf.Clamp01(b.Ticks/(float)FallingBoulder.WarningTicks) : 1;
            bool falling=b.Phase==BoulderPhase.Falling;
            Vector2 p=b.Center;
            if(b.Seat.y>lo-100 && b.Seat.y<hi+360)
            {
                float age=b.EncounterAge;
                var seat=b.Seat;
                z=66;
                float oldAlpha=opacityScale;
                opacityScale*=Mathf.Clamp01(1-b.DetachedAge/.72f);
                if(opacityScale>0) DrawRockScar(b,heat);
                opacityScale=oldAlpha;
                if(b.Attached || (falling && t<.5f))
                {
                    float fade=falling ? 1-2*t : 1;
                    for(int i=0;i<22;i++)
                    {
                        float u=Mathf.Repeat(age*(.72f+.58f*Seed(348+i))+Seed(718+i),1);
                        float dx=(b.Radius*.48f+Seed(i+830)*37)*u;
                        var q=seat+new Vector2(-b.Side*dx,-b.Radius*.54f-330*u*u);
                        float size=(1.25f+Seed(719+i)*4.9f)*(1-u)*fade;
                        BoulderChip(q,size,i+age*7,i%3==0);
                    }
                }
            }
            if(p.y>hi+80 || p.y<lo-220) { z=old; return; }
            if(b.Attached || falling)
            {
                if(warning) p+=new Vector2(Mathf.Sin(t*63),Mathf.Sin(t*45))*(1.8f*heat);
                z=76;
                if(falling)
                {
                    float power=Mathf.Clamp01(t*6);
                    // Dust, sparks and stone chips trail above the falling edge.
                    for(int i=0;i<25;i++)
                    {
                        float u=Mathf.Repeat(t*(1.8f+Seed(i)*2)+Seed(161+i),1);
                        var q=p+new Vector2((Seed(26+i)-.5f)*b.Radius*(1.25f+u),b.Radius*.59f+u*129*power);
                        if(i%4==0) CrystalGlow(q,b.Radius*(.8f+u*.38f),0x140e20,(byte)(164*(1-u)),0);
                        else if(i%2==0) BoulderChip(q,6.8f*(1-u),t*8+i,false);
                        else
                        {
                            float len=(12+Seed(i+71)*37)*(1-u)*power;
                            Face(q.x-1,q.x+1,q.x,q.x,q.y,len,0xffcd66,0xf5360d,(byte)(245*(1-u)));
                            Diamond(q.x,q.y,1.35f*(1-u),0xf92a0a,0xff9922,0xffe577,255);
                        }
                    }
                }
                float pulse=warning ? heat*(.7f+.3f*Mathf.Sin(t*19)) : 1;
                CrystalGlow(p,b.Radius*1.68f,0xff360a,(byte)(88+128*pulse),0);
                // A recessed stone starts behind the cliff bevel.
                z=warning ? 75 : 48;
                BoulderBody(b,p,pulse);
            }
            else if(b.Phase==BoulderPhase.Shattered)
            {
                z=43;
                if(t<.13f) CrystalGlow(p,b.Radius*2.1f,0xffb83d,(byte)(230*(1-t/.13f)),0);
                HammerBurst(p,t,0);
                for(int i=0;i<12;i++)
                {
                    Vector2 dir=RayAt(2.4f*i);
                    var q=p+dir*(14+(155+Seed(i+453)*180)*t)-Vector2.up*(510*t*t);
                    BoulderChip(q,13*(1-t/.75f),i+t*6,true);
                }
            }
            z=old;
        }

        void BoulderChip(Vector2 p,float size,float angle,bool hot)
        {
            var u=RayAt(angle)*size;
            var v=new Vector2(-u.y,u.x)*.67f;
            RockTriangle(p+u,p-u,p+v,hot ? 0xff8132 : 0x90665e,0x3e2635);
            RockTriangle(p-u,p+u,p-v,0x442b39,0x120e1b);
            if(hot) Vein(p+v,p+u,size*.11f,0xffcb62);
        }
    }
}
