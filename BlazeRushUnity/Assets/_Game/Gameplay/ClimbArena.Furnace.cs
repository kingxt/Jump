using System.Collections.Generic;
using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    // Each side has one continuous contact surface. Its UVs measure distance
    // outwards from the playable edge and altitude in simulation units.
    public sealed partial class ClimbArena
    {
        readonly List<Vector3> rock = new List<Vector3>(768);
        readonly List<Vector4> stoneUV = new List<Vector4>(768);
        readonly List<int> faces = new List<int>(3072);
        Configs.LevelConfig wallLevel;
        float wallBottom,wallTop,markerLeft,markerRight;
        Mesh furnaceMesh;
        MeshRenderer furnaceRenderer;
        Material furnaceMaterial;
        Texture2D grain;
        int inward;
        float strikeTime;
        Vector2 strike;

        void CreateFurnace()
        {
            var go=new GameObject("Furnace • kick walls");
            go.transform.SetParent(transform,false);
            furnaceMesh=new Mesh {name="Furnace • visible courses"};
            furnaceMesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh=furnaceMesh;
            furnaceRenderer=go.AddComponent<MeshRenderer>();
            furnaceRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            furnaceMaterial=new Material(Resources.Load<Shader>("Furnace"));
            furnaceRenderer.sharedMaterial=furnaceMaterial;
            // Four samples make the grain periodic on both axes without a seam.
            const int size=128;
            grain=new Texture2D(size,size,TextureFormat.RGBA32,true,true);
            var pixels=new Color32[size*size];
            for(int j=0;j<size;j++)
            for(int i=0;i<size;i++)
            {
                float u=(float)i/size,v=(float)j/size,x=u*9+12,y=v*9+12;
                float n=Mathf.Lerp(Mathf.Lerp(Mathf.PerlinNoise(x,y),Mathf.PerlinNoise(x-9,y),u),
                    Mathf.Lerp(Mathf.PerlinNoise(x,y-9),Mathf.PerlinNoise(x-9,y-9),u),v);
                pixels[j*size+i]=Geology(u,v,(byte)(255*Mathf.Clamp01(1.55f*n-.275f)));
            }
            grain.SetPixels32(pixels);
            grain.Apply(true,true);
            vista.SetTexture("_Noise",grain);
            furnaceMaterial.SetTexture("_Noise",grain);
        }

        // Keep the original Perlin channel for the kick walls. The other
        // channels contain distance to a fracture, rock identity and relief.
        // Compute once, with wrapped cell IDs so the tunnel has no UV seam.
        static Color32 Geology(float u,float v,byte noise)
        {
            const int count=12;
            float x=u*count,y=v*count;
            int col=(int)x,row=(int)y;
            float first=10,second=10,shade=0;
            for(int j=row-1;j<=row+1;j++)
            for(int i=col-1;i<=col+1;i++)
            {
                int id=(i+count)%count + count*((j+count)%count);
                float dx=x-i-.13f-.74f*Seed(id+40);
                float dy=y-j-.13f-.74f*Seed(id+500);
                float d=dx*dx+dy*dy;
                if(d<first) { second=first; first=d; shade=Seed(id+820); }
                else if(d<second) second=d;
            }
            return new Color32(noise,(byte)(255*Mathf.Min(1,second-first)),
                (byte)(255*shade),(byte)(255*Mathf.Min(1,first)));
        }

        void DestroyFurnace()
        {
            Destroy(grain); Destroy(furnaceMaterial); Destroy(furnaceMesh);
        }

        static float Seed(int value)
        {
            uint n=unchecked((uint)value*747796405u+2891336453u);
            n=unchecked(((n>>(int)((n>>28)+4))^n)*277803737u);
            return ((n>>22)^n) / (float)uint.MaxValue;
        }

        // Asymmetric six-sided fragment. Back faces are discarded on the CPU
        // so translucent facets do not double up on the existing colour mesh.
        static readonly Vector3[] Shard =
        {
            new Vector3(-.22f,1.1f,.06f), new Vector3(-.89f,.18f,-.18f),
            new Vector3(.08f,-.72f,.02f), new Vector3(.76f,-.18f,.13f),
            new Vector3(-.05f,.03f,.73f), new Vector3(.24f,.17f,-.64f)
        };
        static readonly int[] Triangles = {0,1,4, 1,2,4, 2,3,4, 3,0,4, 1,0,5, 2,1,5, 3,2,5, 0,3,5};
        readonly Vector3[] spun=new Vector3[6];

        void DrawBasalt(BlazePhysicsEngine game,float camera,float half,float time,Vector2 runner,
            ElasticBandView.Footprint span,float fade)
        {
            Vector2 ab=span.end-span.start;
            for(int i=0;i<19;i++)
            {
                float speed=.21f+.47f*Seed(i+13);
                float t=Mathf.Repeat(Seed(i+86)-(camera+game.OffsetMeters*10f-320)*speed/(half*2)+time*.009f,1);
                float y=camera+(t*2-1)*half;
                float scale=Mathf.SmoothStep(.14f,1,t*1.8f);
                float size=scale*(3+Seed(i+3)*15);
                float x=180+((i&1)==0?-1:1)*(48+86*Seed(i+120))*scale+13*Mathf.Sin(i+time*.53f);
                game.GetCorridorBounds(y,out float l,out float r);
                float visibility=Mathf.Clamp01((Mathf.Min(x-l,r-x)-size-10)/25);
                Vector2 center=new Vector2(x,y);
                visibility*=Mathf.Clamp01((Vector2.Distance(center,runner)-size-50)/28);
                if (span.alpha>0)
                {
                    float u=Mathf.Clamp01(Vector2.Dot(center-span.start,ab)/Mathf.Max(1,ab.sqrMagnitude));
                    float distance=Vector2.Distance(center,span.start+u*ab);
                    visibility*=1-span.alpha*(1-Mathf.Clamp01((distance-size-24-Mathf.Abs(span.sag))/25));
                }
                visibility*=fade*Mathf.Clamp01((t-.09f)*6)*Mathf.Clamp01((.95f-t)*7);
                if(visibility<.01f) continue;
                var rotation=Quaternion.Euler(26*i+time*17,51*i+time*25,i*71+time*9);
                for(int j=0;j<Shard.Length;j++) spun[j]=rotation*Shard[j]*size;
                for(int j=0;j<Triangles.Length;j+=3)
                {
                    Vector3 a=spun[Triangles[j]],b=spun[Triangles[j+1]],c=spun[Triangles[j+2]];
                    var normal=Vector3.Cross(b-a,c-a).normalized;
                    if(normal.z>=0) continue;
                    float lit=Mathf.Clamp01(-normal.y+(180-x)*.002f*normal.x);
                    Color face=Color.Lerp(new Color(.045f,.045f,.095f),new Color(.68f,.23f,.085f),lit*lit*lit);
                    face+=new Color(.068f,.135f,.18f)*Mathf.Max(0,normal.y);
                    face.a=visibility*.78f;
                    int k=points.Count;
                    var origin=new Vector3(x,y,z);
                    points.Add(origin+a); points.Add(origin+b); points.Add(origin+c);
                    colors.Add(face); colors.Add(face); colors.Add(face);
                    indices.Add(k);indices.Add(k+1);indices.Add(k+2);
                }
            }
        }

        // Select a single row on both cliffs. Use the unzoomed viewport so
        // the marks stay attached to the rock when the runner starts a wall run.
        public static float WallMarkerY(float camera,int offsetMeters,float spacing)
        {
            double origin=offsetMeters*10d;
            double row=System.Math.Floor((origin+camera)/spacing);
            return (float)((row+.5)*spacing-origin);
        }

        void BuildFurnace(BlazePhysicsEngine game,float camera,float half,float clock,float weight,float markerSpacing)
        {
            furnaceRenderer.enabled=weight>0;
            if(weight<=0) return;
            furnaceMaterial.SetFloat("_Clock",clock);
            var zone=WallRunZone.At(camera);
            if(zone.End<camera-half-60) zone=WallRunZone.At(camera+half+60);
            furnaceMaterial.SetVector("_WallFace",new Vector4(zone.Start,zone.End,
                game.Endless && !game.Practicing ? zone.Inward : 0,game.WallRunning ? 1 : 0));
            furnaceMaterial.SetVector("_Strike",new Vector4(strike.y,inward,
                Mathf.Clamp01(1-(clock-strikeTime)/.32f),0));
            float markerY=WallMarkerY(camera,game.OffsetMeters,markerSpacing);
            game.GetCorridorBounds(markerY,out float ml,out float mr);
            float margin=.5f*markerSpacing-Mathf.Abs(markerY-camera);
            if(game.Geyser.Active && Mathf.Abs(markerY-game.Geyser.Path.Mouth.y)<220) margin=0;
            if(game.Boulder.Active && Mathf.Abs(markerY-game.Boulder.Seat.y)<150) margin=0;
            if(game.Spirit.Flying && game.Spirit.Age<.85f && Mathf.Abs(markerY-game.Spirit.Origin.y)<96) margin=0;
            if(game.Vortex.Active && Mathf.Abs(markerY-game.Vortex.Center.y)<115) margin=0;
            // The four violet crystal clusters take the place of the chevrons.
            if(game.Echo.InZone && markerY>game.Echo.BaseY-75 && markerY<game.Echo.BaseY+745) margin=0;
            furnaceMaterial.SetVector("_WallMark",new Vector4(markerY,Mathf.SmoothStep(0,1,margin/30),0,0));
            // The rock is fixed in world space. Keep a few extra rows on both
            // ends so the camera can scroll without uploading a new mesh.
            const int step=ClimbRoute.CliffStep;
            float lo=Mathf.Floor((camera-half-60)/step)*step;
            float hi=camera+half+60;
            if(lo>=wallBottom && hi<=wallTop && game.Level==wallLevel &&
                ml==markerLeft && mr==markerRight) return;

            wallLevel=game.Level;
            markerLeft=ml;
            markerRight=mr;
            wallBottom=lo-8*step;
            wallTop=Mathf.Ceil(hi/step)*step+8*step;
            rock.Clear(); stoneUV.Clear(); faces.Clear();
            for(float y=wallBottom;y<=wallTop;y+=step)
            {
                game.GetCorridorBounds(y,out float l,out float r);
                WallRow(l,y,1,y>wallBottom,ml);
                WallRow(r,y,-1,y>wallBottom,mr);
            }
            furnaceMesh.Clear();
            furnaceMesh.SetVertices(rock);
            furnaceMesh.SetUVs(0,stoneUV);
            furnaceMesh.SetTriangles(faces,0);
        }

        void WallRow(float x,float y,int inwardSign,bool join,float marker)
        {
            // The two walls alternate in the vertex buffer. Fold the inset
            // bevel away from the runner, never into the playable corridor.
            int start=rock.Count;
            WallPoint(x,y,marker,inwardSign,0,74);
            WallPoint(x,y,marker,inwardSign,5,69);
            WallPoint(x,y,marker,inwardSign,440,69);
            if(!join) return;
            for(int i=start;i<start+2;i++)
            {
                faces.Add(i-6); faces.Add(i-5); faces.Add(i+1);
                faces.Add(i-6); faces.Add(i+1); faces.Add(i);
            }
        }

        void WallPoint(float edge,float y,float marker,int sign,float distance,float depth)
        {
            float x=edge-sign*distance;
            rock.Add(new Vector3(x,y,depth));
            // The sign identifies the wall, including at the contact edge.
            stoneUV.Add(new Vector4(sign*(1+distance),y,x,sign*(marker-x)));
        }

        struct Footfall
        {
            public Vector2 point;
            public float start;
            public int inward;
        }
        readonly Footfall[] steps=new Footfall[4];
        int nextStep;

        public void ClearStrike()
        {
            inward=0;
            System.Array.Clear(steps,0,steps.Length);
        }

        public void StepOnWall(Vector2 pos,int direction,float clock)
        {
            steps[nextStep]=new Footfall {
                point=pos-Vector2.right*(direction*WallRunZone.HipInset),
                inward=direction,start=clock
            };
            nextStep=(nextStep+1)%steps.Length;
        }

        void DrawFootfalls(float clock)
        {
            z=42;
            foreach(var foot in steps)
            {
                float t=(clock-foot.start)/.34f;
                if(foot.inward==0 || t<0 || t>=1) continue;
                float x=foot.point.x,y=foot.point.y;
                float fade=1-t;
                float r=3+31*(1-fade*fade);
                int dir=foot.inward;
                for(int i=0;i<12;i++)
                {
                    float a=(i-6)*Mathf.PI/12,b=(i-5)*Mathf.PI/12;
                    float u=x+dir*Mathf.Cos(a)*r,v=x+dir*Mathf.Cos(b)*r;
                    Face(u,u+dir*3*fade,v,v+dir*3*fade,y+Mathf.Sin(a)*r,
                        (Mathf.Sin(b)-Mathf.Sin(a))*r,0x42fbff,0xd6ffff,(byte)(210*fade));
                }
                for(int i=0;i<10;i++)
                {
                    float dx=dir*(10+Seed(i+83)*60);
                    float dy=(Seed(i+40)-.65f)*105;
                    float px=x+dx*t,py=y+t*(dy-75*t);
                    if(i%3==0) Diamond(px,py,2.7f*fade,0x211932,0x685375,0xe68748,(byte)(255*fade));
                    else Face(px,px+1.7f*fade,px-dx*.09f*fade,px-dx*.09f*fade+1,
                        py,(10-dy*.08f)*fade,0xff7632,0xffec84,(byte)(255*fade));
                }
            }
        }

        public void Strike(Vector2 center,int direction,float clock)
        {
            strikeTime=clock;
            inward=direction;
            strike=center-Vector2.right*(direction*BlazePhysicsEngine.RUNNER_RADIUS_U);
        }

        void DrawStrike(float clock)
        {
            float t=(clock-strikeTime)/.38f;
            if(inward==0 || t>=1) return;
            float s=1-t;
            z=42;
            for(int i=0;i<15;i++)
            {
                float angle=(i/14f-.5f)*2.85f;
                float reach=(1-s*s)*(34+Seed(i)*52);
                float x=strike.x+inward*Mathf.Cos(angle)*reach;
                float y=strike.y+Mathf.Sin(angle)*reach-18*t*t;
                float dx=inward*Mathf.Cos(angle)*s*14;
                Diamond(x,y,s*(1+Seed(i)*2),0xff5a0d,0xffed8b,0xfffcea,(byte)(250*s));
                Face(x,x+dx,x+.3f,x+dx,y,s*2,0xff8715,0xfff4bc,(byte)(190*s));
            }
            for(int i=0;i<10;i++)
            {
                float a=i*.3f-1.5f,b=a+.3f;
                float r=4+(1-s*s)*56,w=7*s;
                float x=strike.x+inward*Mathf.Cos(a)*r,tx=strike.x+inward*Mathf.Cos(b)*r;
                Face(x,x+inward*w,tx,tx+inward*w,strike.y+Mathf.Sin(a)*r,
                    (Mathf.Sin(b)-Mathf.Sin(a))*r,0x48fffe,0xfffac6,(byte)(255*s));
            }
        }
    }
}
