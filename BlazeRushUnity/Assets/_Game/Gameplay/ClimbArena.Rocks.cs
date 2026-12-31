using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    public sealed partial class ClimbArena
    {
        public readonly struct BladeArc
        {
            public readonly Vector2 center, radius;
            public readonly float sweep, fade;

            public BladeArc(Vector3 shoulder,Vector3 tip,float cut,float fade)
            {
                center=Configs.ConfigLoader.WorldToLogical(shoulder);
                radius=Configs.ConfigLoader.WorldToLogical(tip)-center;
                sweep=Mathf.Min(2.3f,cut*3.35f);
                this.fade=fade;
            }
        }

        // Taper the jade afterimage from the actual blade tip. Draw in the
        // arena mesh so even back-to-back cuts need no new objects or materials.
        void DrawSlash(BladeArc arc)
        {
            z=-48;
            const int segments=18;
            for(int i=0;i<=segments;i++)
            {
                float t=(float)i/segments;
                float angle=t*arc.sweep;
                var r=arc.radius;
                var ray=r*Mathf.Cos(angle)+new Vector2(-r.y,r.x)*Mathf.Sin(angle);
                var edge=arc.center+ray;
                float width=Mathf.Sin(t*Mathf.PI)*arc.fade;
                var glint=edge-ray*(.072f*width);
                var inner=edge-ray*(.42f*width);
                byte alpha=(byte)(250*arc.fade*(1-t*t));
                int k=points.Count;
                V(edge.x,edge.y,0xf3fff5,alpha);
                V(glint.x,glint.y,0x65ffdb,alpha);
                V(inner.x,inner.y,0x00d996,0);
                if(i==0) continue;
                for(int j=k;j<k+2;j++)
                {
                    indices.Add(j-3); indices.Add(j); indices.Add(j+1);
                    indices.Add(j-3); indices.Add(j+1); indices.Add(j-2);
                }
            }
        }

        // Neighbouring pieces share a broken cut. The same pieces become
        // falling debris after the final hit. No physics bodies are spawned.
        struct Cut
        {
            public Vector2 top, lip, mid, heel, bottom;

            public Cut(float x,int key,float size,float end)
            {
                float dx=(Seed(key)-.5f)*size*1.5f;
                float split=(Seed(key+25)-.5f)*size*1.65f;
                float ridge=Seed(key+1)*10;
                top=new Vector2(x+end*size,11+ridge);
                lip=new Vector2(x+split*.85f+end*size*.4f,4+ridge*.44f+Seed(key+2)*4);
                mid=new Vector2(x-dx*.75f,-3+Seed(key+3)*6);
                heel=new Vector2(x+dx*.85f+end*size*.25f,-11+Seed(key+4)*4);
                bottom=new Vector2(x-split*.5f+end*size,-19+Seed(key+5)*7);
            }
        }

        void RockTriangle(Vector2 a,Vector2 b,Vector2 c,int light,int dark)
        {
            int i=points.Count;
            V(a.x,a.y,light); V(b.x,b.y,dark); V(c.x,c.y,dark);
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
        }

        void Vein(Vector2 a,Vector2 b,float width,int color)
        {
            Vector2 normal=new Vector2(b.y-a.y,a.x-b.x).normalized*width;
            int i=points.Count;
            V(a.x-normal.x,a.y-normal.y,color);
            V(a.x+normal.x,a.y+normal.y,color);
            V(b.x-normal.x,b.y-normal.y,color);
            V(b.x+normal.x,b.y+normal.y,color);
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
            indices.Add(i+1); indices.Add(i+3); indices.Add(i+2);
        }

        void DrawRockPlates(BlazePhysicsEngine game,float lo,float hi)
        {
            float previousZ=z;
            foreach(var p in game.RockPlates)
            {
                float age=game.ElapsedSec-p.ImpactTime;
                if(p.IsSmashed && (p.ImpactTime<0 || age>.85f)) continue;
                if(p.Y<lo-80 || p.Y>hi+(p.IsSmashed ? 700 : 32)) continue;
                game.GetCorridorBounds(p.Y,out float l,out float r);
                int seed=Mathf.RoundToInt(Mathf.Repeat(p.Y,ClimbRoute.CycleU));
                // Interlock the bevels of a closed gate at the seam.
                float gap=p.GapHalfWidth>0 ? p.GapHalfWidth : -8;
                Shelf(game,p,l,p.GapCenterX-gap,1,seed,age);
                Shelf(game,p,r,p.GapCenterX+gap,-1,seed+337,age);
                z=63;
                if(p.ImpactTime>=0 && age<.5f) RockChips(p,age);
            }
            z=previousZ;
        }

        void Shelf(BlazePhysicsEngine game,BrittleRockPlate p,float wall,float edge,int sign,int seed,float age)
        {
            float width=(edge-wall)*sign;
            if(width<1) return;
            // The cliff writes depth at 69..74. Slide the back end of the
            // slab behind its silhouette, including during the impact recoil.
            z=game.InFurnace || p.Moving ? 77 : 63;
            float embed=0;
            if(game.InFurnace)
            {
                for(int dy=-30;dy<=30;dy+=ClimbRoute.CliffStep)
                    embed=Mathf.Max(embed,-CliffInset(game,p.Y+dy,wall,sign));
                embed=(embed+6)*(p.IsSmashed && !p.Moving ? 1-Mathf.Clamp01(age*8) : 1);
            }
            // A sliding shelf is a rigid slab fed through a fixed wall socket.
            // Seed its pieces from the exposed lip and let the wall hide the
            // excess. Trimming the last piece would stretch its veins as it moves.
            float origin=p.Moving ? edge : wall;
            int direction=p.Moving ? -sign : sign;
            float extent=p.Moving ? width+embed : width;
            float crackFromLip=-sign*p.CrackOffset-p.GapHalfWidth;
            float start=0;
            var a=p.Moving ? new Cut(0,seed,8,.84f) : new Cut(-embed,seed,Mathf.Min(8,width*.24f),.15f);
            for(int i=0;start<extent;i++)
            {
                int key=seed+i*31;
                float end=start+22+Seed(key+11)*21;
                if(!p.Moving && width-end<9) end=width;
                float bevel=Mathf.Min(8,(end-start)*.24f);
                var b=new Cut(end,key+31,bevel,!p.Moving && end==width ? -.84f : 0);
                float center=(start+end)*.5f;
                var pivot=new Vector2(origin+direction*center,p.Y);
                float delta=pivot.x-p.ImpactX;
                float angle=0;
                if(p.IsSmashed)
                {
                    float impulse=Mathf.Exp(-Mathf.Abs(delta)/70);
                    float vx=Mathf.Sign(delta)*(40+115*impulse+37*Seed(key+21));
                    float vy=30+impulse*142+Seed(key+22)*104;
                    pivot+=new Vector2(vx,vy-930*age)*age;
                    angle=(Seed(key+18)<.5f?-1:1)*age*(1.6f+5*Seed(key+23));
                }
                else if(p.IsCracked)
                {
                    pivot.y+=6*Mathf.Sin(age*38)*Mathf.Exp(-age*12)-Seed(key+17)*2;
                    angle=(Seed(key+20)-.5f)*.13f;
                }
                float c=Mathf.Cos(angle),s=Mathf.Sin(angle);
                Vector2 Place(Vector2 v)
                {
                    float x=(v.x-center)*direction;
                    return pivot+new Vector2(c*x-s*v.y,s*x+c*v.y);
                }
                var tl=Place(a.top); var tr=Place(b.top);
                var ul=Place(a.lip); var ur=Place(b.lip);
                var ml=Place(a.mid); var mr=Place(b.mid);
                var dl=Place(a.heel); var dr=Place(b.heel);
                var bl=Place(a.bottom); var br=Place(b.bottom);
                var peak=Place(new Vector2(center+(Seed(key+7)-.5f)*bevel,Seed(key+8)*11-4));
                // Cool upper planes, dark fractured basalt, orange reflected light below.
                RockTriangle(tl,tr,ul,0xe3d7c4,0x938da0);
                RockTriangle(tr,ur,ul,0xb4afba,0x716e83);
                RockTriangle(peak,ul,ur,0x797386,Seed(key+10)<.46f?0x9792a1:0x696577);
                RockTriangle(peak,ur,mr,0x736c7b,0x423948);
                RockTriangle(peak,mr,dr,0x514657,0x282035);
                RockTriangle(peak,dr,dl,0x66505a,0x362838);
                RockTriangle(peak,dl,ml,0x594653,0x433548);
                RockTriangle(peak,ml,ul,0x776975,0x564f62);
                RockTriangle(dl,dr,bl,0x382434,0x854634);
                RockTriangle(bl,dr,br,0xb76540,0x49283a);
                Vein(bl,br,p.Moving ? 1.1f : .64f,p.Moving ? 0xff5265 : 0xd9793e);
                Vein(tl,tr,.57f,0xe7d4b9);
                if(i>0 || p.IsSmashed)
                {
                    int seam=p.IsCracked ? 0x631e17 : 0x302938;
                    float w=p.IsCracked ? 2.1f : .68f;
                    Vein(tl,ul,w,seam); Vein(ul,ml,w,seam);
                    Vein(ml,dl,w,seam); Vein(dl,bl,w,seam);
                    if(p.IsCracked)
                    {
                        Vein(tl,ul,.86f,0xe96e22);
                        Vein(ul,ml,1.12f,0xff9924);
                        Vein(ml,dl,1.33f,0xffcd47);
                        Vein(dl,bl,1.19f,0xff9523);
                        if(Seed(key+9)>.46f)
                        {
                            Vein(ml,peak,.88f,0xff8227);
                            Vein(peak,Vector2.Lerp(ur,mr,.4f),.46f,0xffb537);
                        }
                    }
                }
                bool struck=p.Moving ? crackFromLip>=start && crackFromLip<end :
                    Mathf.Abs(delta)<(end-start)*.5f || width<40;
                if(p.IsCracked && struck)
                {
                    var root=Vector2.Lerp(bl,br,.55f);
                    Vein(root,peak,2.1f,0xc34814);
                    Vein(root,peak,1.33f,0xffe98c);
                    Vein(peak,Vector2.Lerp(ul,ur,.68f),.79f,0xffce65);
                    Vein(peak,mr,.81f,0xff8825);
                }
                a=b;
                start=end;
            }
            if(game.InFurnace)
                RockSocket(game,p,wall,sign,width,seed,age);
        }

        // Signed distance from the centre of the joint to the local cliff.
        static float CliffInset(BlazePhysicsEngine game,float y,float wall,int sign)
        {
            game.GetCorridorBounds(y,out float l,out float r);
            return ((sign>0 ? l : r)-wall)*sign;
        }

        void RockSocket(BlazePhysicsEngine game,BrittleRockPlate p,float wall,int sign,
                        float width,int seed,float age)
        {
            // The socket belongs to the cliff, not the recoiling slab. Its
            // exposed lip draws back into the cliff as the last pieces fall.
            float reach=Mathf.SmoothStep(0,1,width/38);
            float release=p.IsSmashed ? Mathf.SmoothStep(0,1,age/.21f) : 0;
            float grip=reach*(1-release);
            if(grip<=0) return;

            Vector2 Point(float inward,float dy) =>
                new Vector2(wall+sign*Mathf.Min(width,inward),p.Y+dy);
            Vector2 Rim(float dy,float inset) =>
                Point(CliffInset(game,p.Y+dy,wall,sign)+inset,dy);

            // Strata recede into the wall on both sides of the opening.
            float shelf=(13+Seed(seed+71)*7)*grip;
            var high=Rim(23+5*Seed(seed+12),-2);
            var low=Rim(-25-6*Seed(seed+19),-2);
            var back=Point(-19,4);
            var cap=Point(shelf*(.68f+.34f*Seed(seed+41)),12+3*Seed(seed+1));
            var lip=Point(shelf*.63f,5);
            var notch=Point(shelf*.37f,-4);
            var toe=Point(shelf,-15);
            var root=Rim(-20,5*grip);
            var ridge=Rim(16,-7);
            var keel=Rim(-13,-10);
            var split=Point(-4,1);

            // Contact shadow across the first stone. The alpha tapers off
            // towards the open end rather than darkening the whole shelf.
            z=65;
            float previousOpacity=opacityScale;
            opacityScale*=grip;
            float end=Mathf.Min(width,shelf+11);
            int i=points.Count;
            V(wall,p.Y-15,0x100b1c,208);
            V(wall+sign*end,p.Y-11,0x100b1c,0);
            V(wall+sign*end,p.Y+11,0x100b1c,0);
            V(wall,p.Y+14,0x100b1c,208);
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);
            indices.Add(i);indices.Add(i+2);indices.Add(i+3);

            z=62;
            RockTriangle(high,ridge,cap,0x493444,0x73505a);
            RockTriangle(ridge,back,split,0x50384a,0x231a2b);
            RockTriangle(ridge,split,cap,0x755565,0x402c3b);
            RockTriangle(cap,lip,split,0x473446,0x241a2b);
            RockTriangle(split,lip,notch,0x211723,0x120f1c);
            RockTriangle(split,back,keel,0x3c2937,0x1c1526);
            RockTriangle(keel,split,notch,0x352638,0x1d1522);
            RockTriangle(notch,keel,toe,0x563443,0x392333);
            RockTriangle(toe,keel,root,0x94503b,0x492937);
            RockTriangle(keel,low,root,0x2d1f2e,0x63313a);
            Vein(high,cap,.66f,0xb47959);
            Vein(cap,lip,.58f,0x875046);
            Vein(toe,root,.88f,0xe78341);
            Vein(root,low,.56f,0xa64b2d);
            opacityScale=previousOpacity;
        }

        void RockChips(BrittleRockPlate p,float age)
        {
            int count=p.IsSmashed ? 32 : 16;
            for(int i=0;i<count;i++)
            {
                float vx=(Seed(i+125)-.5f)*(p.IsSmashed ? 540 : 310);
                float vy=Seed(i+144)*(p.IsSmashed ? 400 : 220)-95;
                var pos=new Vector2(p.ImpactX+vx*age,p.Y-12+(vy-860*age)*age);
                float r=(1-age*2)*(1.8f+4.8f*Seed(i+170));
                if(i%3==0) Diamond(pos.x,pos.y,r*.55f,0xff5108,0xff9929,0xffffac,240);
                else
                {
                    var axis=new Vector2(Mathf.Cos(i+age*11),Mathf.Sin(i+age*11))*r;
                    var across=new Vector2(-axis.y,axis.x)*.72f;
                    RockTriangle(pos+axis,pos+across,pos-axis,0xc6b8ad,0x695764);
                    RockTriangle(pos+axis,pos-axis,pos-across,0x473345,0x9e553d);
                }
            }
        }
    }
}
