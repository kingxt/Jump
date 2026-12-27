using System.Collections.Generic;
using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    // One streaming vertex-colour mesh behind the 3D runner. All geometry samples the
    // same boundaries as the simulation, including split paths and moving openings.
    public sealed class ClimbArena : MonoBehaviour
    {
        readonly List<Vector3> points = new List<Vector3>(8192);
        readonly List<Color32> colors = new List<Color32>(8192);
        readonly List<int> indices = new List<int>(12288);
        Mesh mesh;
        Material material;
        float z;

        void Awake()
        {
            mesh = new Mesh { name = "Cliff faces" };
            mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            material = new Material(Resources.Load<Shader>("ClimbStone"));
            gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            transform.localScale = Vector3.one * .02f;
            transform.position = new Vector3(-3.6f, 0, 0);
        }

        void OnDestroy() { Destroy(mesh); Destroy(material); }

        void V(float x, float y, int color)
        {
            points.Add(new Vector3(x,y,z));
            colors.Add(new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,255));
        }

        void Face(float a, float b, float c, float d, float y, float h, int low, int high)
        {
            int i=points.Count;
            V(a,y,low); V(b,y,low); V(d,y+h,high); V(c,y+h,high);
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);
            indices.Add(i);indices.Add(i+2);indices.Add(i+3);
        }

        void Box(float x, float y, float w, float h, int color) =>
            Face(x,x+w,x,x+w,y,h,color,color);

        void Gem(float x, float y, float r, int color, int light)
        {
            Face(x,x,x-r,x+r,y-r*1.5f,r*1.5f,color,light);
            Face(x-r,x+r,x,x,y,r*1.5f,light,0xfff1b8);
            Face(x-r,x,x,x,y,r*1.5f,color,light);
        }

        void Wall(float x, float next, float y, int side, int tint)
        {
            float extent = side<0 ? -450 : 810;
            Face(extent,x,extent,next,y,20,0x15172a,0x15172a);
            Face(x+side*24,x,next+side*24,next,y,20,0x283045,0x353c52);
            Face(x+side*5,x,next+side*5,next,y,20,0x596078,0x404b62);
            if (Mathf.RoundToInt(y/20)%6==0)
            {
                Box(x+side*14-4,y,8,3,tint);
                Box(x+side*14-1,y+4,2,6,tint);
            }
        }

        void Shelf(float l,float r,float y,bool moving)
        {
            if (r-l<1) return;
            Face(l,r,l+3,r-3,y-7,14,0x76332d,0xdda05b);
            Box(l,y-7,r-l,2, moving?0xff4051:0xff9955);
            for (float x=l+5;x<r-10;x+=16) Face(x,x+4,x+6,x+10,y-4,8,0x803431,0xaa593c);
        }

        public void Draw(BlazePhysicsEngine game,float cameraY,float halfHeight,float time,bool guide)
        {
            points.Clear();colors.Clear();indices.Clear();
            float lo=cameraY-halfHeight-80, hi=cameraY+halfHeight+80;
            int band=ClimbRoute.Band(game.PeakMeters);
            int amber=band<2?0xffac48:band==2?0x72f5ef:0xff7051;
            int sky=band<2?0x41304b:band==2?0x12536b:0x592655;
            z=115;
            Face(-450,810,-450,810,lo,hi-lo,0x13172b,sky);
            z=105;
            float shift=cameraY*.58f;
            for(float y=shift+Mathf.Floor((lo-shift)/240)*240;y<hi;y+=240)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    float x=180+side*94;
                    Box(x-14,y,28,236,0x1b1e36);
                    Box(x+side*9,y,2,229,0x3e3a53);
                    Box(x-23,y+197,46,11,0x191c33);
                    Box(x-19,y+184,38,9,0x29273d);
                    Gem(x,y+153,6,0xda5341,amber);
                    Face(x-18,x+18,x,x,y+72,70,0x202039,0x482638);
                    Box(x-2,y+15,4,34,0x352d43);
                }
                Box(57,y+212,246,12,0x1d1d35);
                Face(136,224,165,195,y+195,29,0x2e293d,0x42364f);
                Gem(180,y+215,6,0x6d4146,0xaa6951);
            }

            z=90;
            for(int i=0;i<42;i++)
            {
                float sx=20+(i*103)%320;
                float sy=lo+Mathf.Repeat(i*87+time*(7+i%15)-cameraY*.68f,hi-lo);
                Box(sx,sy,1,2,i%5==0?amber:0x915454);
            }
            z=75;
            for(float y=Mathf.Floor(lo/20)*20;y<hi;y+=20)
            {
                game.GetCorridorBounds(y,out float l,out float r);
                game.GetCorridorBounds(y+20,out float n,out float m);
                Wall(l,n,y,-1,amber);Wall(r,m,y,1,amber);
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
            foreach(var c in game.Crystals)
                if(!c.Collected && c.PosU.y>lo && c.PosU.y<hi)
                    Gem(c.PosU.x,c.PosU.y,6,0xff681c,0xffc144);
            float jaws=game.ChaserYU;
            z=48;
            Face(-100,460,-100,460,lo,jaws-lo-26,0x730e20,0xff4823);
            Box(-100,jaws-48,560,26,0x421825);
            for(int i=0;i<15;i++)
            {
                float x=i*24;
                Face(x,x+24,x+12,x+12,jaws-22,22,0xff5121,0xffe477);
            }
            if(game.IsInvincibleRush)
                for(int s=-1;s<=1;s+=2)
                {
                    float x=game.PosU.x+s*11;
                    Face(x,x,x-6,x+6,game.PosU.y-175,170,0xe13311,0xffe577);
                }
            if(guide && !game.ActiveCord.IsActive)
                for(int i=-5;i<=5;i++) Box(176+i*12,ClimbRoute.StartY-98,8,3,0x72ffe3);
            mesh.Clear();
            mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
        }
    }
}
