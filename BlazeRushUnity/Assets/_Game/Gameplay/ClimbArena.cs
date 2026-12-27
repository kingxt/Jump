using System.Collections.Generic;
using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    // One streaming mesh with a distant vista and a traversable foreground. All geometry samples the
    // same boundaries as the simulation, including split paths and moving openings.
    public sealed partial class ClimbArena : MonoBehaviour
    {
        readonly List<Vector3> points = new List<Vector3>(8192);
        readonly List<Color32> colors = new List<Color32>(8192);
        readonly List<int> indices = new List<int>(12288);
        Mesh mesh;
        Material material, vista;
        static readonly int[] Horizon = {0,1,2,0,2,3};
        int current = -1;
        float z;
        float opacityScale=1;

        void Awake()
        {
            mesh = new Mesh { name = "Cliff faces" };
            mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            material = new Material(Resources.Load<Shader>("ClimbStone"));
            vista = new Material(Resources.Load<Shader>("ClimbVista"));
            CreateFurnace();
            gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { vista, material };
            transform.localScale = Vector3.one * .02f;
            transform.position = new Vector3(-3.6f, 0, 0);
        }

        void OnDestroy() { Destroy(mesh); Destroy(material); Destroy(vista); DestroyFurnace(); }

        void V(float x, float y, int color, byte alpha=255)
        {
            points.Add(new Vector3(x,y,z));
            colors.Add(new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,(byte)(alpha*opacityScale)));
        }

        void Face(float a, float b, float c, float d, float y, float h, int low, int high, byte alpha=255)
        {
            int i=points.Count;
            V(a,y,low,alpha); V(b,y,low,alpha); V(d,y+h,high,alpha); V(c,y+h,high,alpha);
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);
            indices.Add(i);indices.Add(i+2);indices.Add(i+3);
        }

        void Box(float x, float y, float w, float h, int color) =>
            Face(x,x+w,x,x+w,y,h,color,color);

        public static float FurnaceWeight(BlazePhysicsEngine game) => game.InFurnace ? 1 : 0;

        int DrawVista(BlazePhysicsEngine game, float cameraY, float halfHeight, float time)
        {
            int zone = game.InFurnace ? 0 : Mathf.Clamp(game.Level.chapter-1,1,2);
            if (zone != current)
            {
                current = zone;
                // Only adventure chapters 2 and 3 use painted backdrops.
                vista.SetTexture("_NearZone",zone==0 ? null :
                    Resources.Load<Texture2D>(zone==1 ? "ThunderPass" : "StarSpire"));
                vista.SetFloat("_Furnace",zone==0 ? 1 : 0);
            }
            float height = cameraY + game.OffsetMeters*10f - ClimbRoute.StartY;
            float drift = .5f - .5f*Mathf.Cos(height * (Mathf.PI/4000));
            vista.SetVector("_View",new Vector4(cameraY,2*halfHeight,drift,height+ClimbRoute.StartY));
            vista.SetFloat("_Clock",time);
            z=115;
            V(-60,cameraY-halfHeight-80,0); V(420,cameraY-halfHeight-80,0);
            V(420,cameraY+halfHeight+80,0); V(-60,cameraY+halfHeight+80,0);
            return zone==0 ? 0xffa747 : zone==1 ? 0x66eaff : 0xf7bcff;
        }

        void Diamond(float x,float y,float r,int low,int mid,int high,byte alpha)
        {
            Face(x,x,x-r,x+r,y-r*1.5f,r*1.5f,low,mid,alpha);
            Face(x-r,x+r,x,x,y,r*1.5f,mid,high,alpha);
        }

        void Gem(float x,float y,float time)
        {
            float r=5.8f+.55f*Mathf.Sin(time*3.8f+y);
            Diamond(x,y,11,0xff4c0a,0xffb11c,0xffbe29,42);
            Diamond(x,y,8,0x65162b,0x521c1b,0xffc842,255);
            Diamond(x,y,6.8f,0xff7713,0xffe550,0xfffed2,255);
            Diamond(x,y,r,0xff3500,0xffad18,0xffffde,255);
            Face(x,x,x,x+r,y-1.5f*r,1.5f*r,0xff520c,0xff7900);
            Face(x-r,x,x,x,y,r*1.5f,0xffde47,0xffffff);
            Diamond(x-1,y+1,2,0xffc937,0xfffff5,0xfffcb0,255);
        }

        void Wall(float x, float next, float y, int side, int tint)
        {
            float extent = side<0 ? -450 : 810;
            Face(extent,x,extent,next,y,20,0x070920,0x070920,136);
            // The inner rim follows the exact sampled edge. All trim is outside it.
            Face(x+side*9,x,next+side*9,next,y,20,0x16182b,0x16182b,200);
            Face(x+side*6,x+side*3,next+side*6,next+side*3,y,20,0x343043,0x655365);
            Face(x+side*1.2f,x,next+side*1.2f,next,y,20,tint,tint,194);
            if (Mathf.RoundToInt(y/20)%5==0)
            {
                float cx=x+side*7;
                Diamond(cx,y,6,0x422735,tint,0xffe7b5,255);
                Diamond(cx,y,4,0x201623,0x38283c,0x533949,255);
                Diamond(cx,y,1.8f,tint,tint,0xfffddb,255);
            }
        }

        void Shelf(float l,float r,float y,bool moving)
        {
            if (r-l<1) return;
            Face(l,r,l+3,r-3,y-7,14,0x76332d,0xdda05b);
            Box(l,y-7,r-l,2, moving?0xff4051:0xff9955);
            for (float x=l+5;x<r-10;x+=16) Face(x,x+4,x+6,x+10,y-4,8,0x803431,0xaa593c);
        }

        public void Draw(BlazePhysicsEngine game,float cameraY,float halfHeight,float time,bool guide,bool home,Vector2 runner,
            ElasticBandView.Footprint span=default)
        {
            points.Clear();colors.Clear();indices.Clear();
            float lo=cameraY-halfHeight-80, hi=cameraY+halfHeight+80;
            int amber=DrawVista(game,cameraY,halfHeight,time);
            vista.SetFloat("_InRun",home ? 0 : 1);
            float furnace=FurnaceWeight(game);
            if(furnace>0)
            {
                // Use the rendered centre (including interpolation and the home pose).
                vista.SetVector("_Focus",new Vector4(runner.x,runner.y-cameraY,home?2.1f:1,span.alpha));
                vista.SetVector("_Bend",new Vector4(span.sag,span.along,0,0));
                vista.SetVector("_Cord",new Vector4(span.start.x,span.start.y-cameraY,
                    span.end.x,span.end.y-cameraY));
            }
            BuildFurnace(game,cameraY,halfHeight,time,furnace);
            z=90;
            if(furnace>0) DrawBasalt(game,cameraY,halfHeight,time,runner,span,furnace);
            // Keep the central lane quiet in the furnace.
            float height=cameraY+game.OffsetMeters*10f;
            for(int i=0;i<66;i++)
            {
                float visibility=i<24 ? 1 : 1-furnace;
                if(visibility<=0) break;
                float depth=.2f+(i%3)*.28f;
                float sx=9+(i*103)%342+7*Mathf.Sin(time*.9f+i);
                float sy=lo+Mathf.Repeat(i*87+time*(8+i%21)-height*depth,hi-lo);
                float w=.45f+depth*.8f;
                float len=w*(2.5f+Mathf.Min(8,Mathf.Max(0,game.VelU.y)*.006f));
                byte opacity=(byte)((100+65*Mathf.Sin(time*3+i))*visibility*(1-.26f*furnace));
                Face(sx,sx+w,sx+1,sx+1+w,sy,len,amber,0xfff4de,opacity);
            }
            z=75;
            for(float y=Mathf.Floor(lo/20)*20;y<hi;y+=20)
            {
                game.GetCorridorBounds(y,out float l,out float r);
                game.GetCorridorBounds(y+20,out float n,out float m);
                if (furnace<1)
                {
                    opacityScale=1-furnace;
                    Wall(l,n,y,-1,amber);
                    Wall(r,m,y,1,amber);
                    opacityScale=1;
                }
                if (game.IsFork(y))
                {
                    Box(178,y,44,20,0x343048);
                    Box(178,y,3,20,amber);Box(219,y,3,20,amber);
                }
                float wind=game.WindAt(y);
                if (wind!=0 && Mathf.RoundToInt(y/20)%4==0)
                {
                    float x=(l+r)*.5f;
                    for(int i=-1;i<=1;i++)
                    {
                        float a=x+i*22, b=a+Mathf.Sign(wind)*7;
                        Face(a,a+3,b,b+3,y,6,0x599fbd,0x80eae4);
                        Face(b,b+3,a,a+3,y+6,6,0x80eae4,0x599fbd);
                    }
                }
            }
            z=63;
            foreach(var p in game.RockPlates)
            {
                if(p.IsSmashed || p.Y<lo || p.Y>hi) continue;
                game.GetCorridorBounds(p.Y,out float l,out float r);
                Shelf(l,p.GapCenterX-p.GapHalfWidth,p.Y,p.Moving);
                Shelf(p.GapCenterX+p.GapHalfWidth,r,p.Y,p.Moving);
            }
            if (!game.Endless) Box(15,game.Level.targetHeightU,330,10,0xffb338);
            z=54;
            if (!home)
            {
                foreach(var c in game.Crystals)
                    if(!c.Collected && c.PosU.y>lo && c.PosU.y<hi)
                        Gem(c.PosU.x,c.PosU.y,time);
            }
            float jaws=game.ChaserYU;
            z=48;
            Face(-100,460,-100,460,lo,jaws-lo-26,0x730e20,0xff4823);
            Box(-100,jaws-48,560,26,0x421825);
            for(int i=0;i<15;i++)
            {
                float x=i*24;
                Face(x,x+24,x+12,x+12,jaws-22,22,0xff5121,0xffe477);
            }
            if (furnace>0) DrawStrike(time);
            if(game.IsInvincibleRush)
                for(int s=-1;s<=1;s+=2)
                {
                    float x=game.PosU.x+s*11;
                    Face(x,x,x-6,x+6,game.PosU.y-175,170,0xe13311,0xffe577);
                }
            if(guide && !game.ActiveCord.IsActive)
                for(int i=-5;i<=5;i++) Box(176+i*12,ClimbRoute.StartY-98,8,3,0x72ffe3);
            mesh.Clear();
            mesh.SetVertices(points);mesh.SetColors(colors);
            mesh.subMeshCount=2;
            mesh.SetTriangles(Horizon,0,false);
            mesh.SetTriangles(indices,1);
        }
    }
}
