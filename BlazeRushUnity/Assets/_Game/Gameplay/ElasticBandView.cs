using System.Collections.Generic;
using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    // One dynamic mesh for the rubber, end fittings, contact patch and release wave.
    public sealed class ElasticBandView : MonoBehaviour
    {
        const int Steps=48;
        readonly Vector2[] path=new Vector2[Steps+1], normal=new Vector2[Steps+1];
        bool straight;
        Vector2 straightNormal;
        static readonly Vector2[] Circle=BuildCircle();
        readonly List<Vector3> vertices=new List<Vector3>(3200);
        readonly List<Color32> colors=new List<Color32>(3200);
        readonly List<int> triangles=new List<int>(9600);
        Mesh mesh;
        Material material;
        bool firstFrame=true;
        PlasmaCordSegment released;
        float age, depth, fraction, opacity;
        int releaseOffset;
        bool perfect,flame,releaseFlame,releaseEcho;
        float echoStart=-1;

        // The most visible span wins when a new drag overlaps a fading rebound.
        public struct Footprint
        {
            public Vector2 start, end;
            public float sag, along, alpha;
        }
        public Footprint VisibleSpan { get; private set; }

        void Awake()
        {
            mesh=new Mesh {name="Elastic band"};
            mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            material=new Material(Resources.Load<Shader>("ElasticBand"));
            gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
            transform.localScale=Vector3.one*.02f;
            transform.localPosition=new Vector3(-3.6f,0,.42f);
        }

        void OnDestroy() { Destroy(mesh); Destroy(material); }

        public void Clear()
        {
            VisibleSpan=default;
            released=default;
            echoStart=-1;
            mesh.Clear();
        }

        public void Release(BlazePhysicsEngine game)
        {
            releaseFlame=game.TimedRune==RuneKind.Flame;
            releaseEcho=game.Echo.Returning;
            released=game.ActiveCord;
            released.IsActive=true;
            releaseOffset=game.OffsetMeters;
            age=0;
            depth=game.CordDepth;
            perfect=game.PerfectContact;
            fraction=Along(released,game.CordContact);
        }

        static float Along(PlasmaCordSegment c,Vector2 p) =>
            Mathf.Clamp(Vector2.Dot(p-c.PointA,c.PointB-c.PointA)/(c.LengthU*c.LengthU),.04f,.96f);

        void Point(Vector2 p,int rgb,float alpha=1)
        {
            vertices.Add(p);
            colors.Add(new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)(255*Mathf.Clamp01(alpha*opacity))));
        }

        void Join(int i)
        {
            triangles.Add(i-2); triangles.Add(i-1); triangles.Add(i);
            triangles.Add(i); triangles.Add(i-1); triangles.Add(i+1);
        }

        static Vector2[] BuildCircle()
        {
            var circle=new Vector2[25];
            for(int i=0;i<circle.Length;i++)
            {
                float a=i*(Mathf.PI/12);
                circle[i]=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            }
            return circle;
        }

        void Ring(Vector2 p,float inner,float outer,int color,float alpha=1,bool fade=false)
        {
            for(int i=0;i<Circle.Length;i++)
            {
                var d=Circle[i];
                if(i>0) Join(vertices.Count);
                Point(p+d*inner,color,alpha);
                Point(p+d*outer,color,fade?0:alpha);
            }
        }

        void Cap(Vector2 p,float size,int hue)
        {
            Ring(p,size,size+6,hue,.31f,true);
            Ring(p,0,size,0x112538);
            Ring(p,.55f*size,.86f*size,hue);
            Ring(p,0,.31f*size,0xfff6e0);
        }

        void Stroke(float lo,float hi,float radius,float lift,int lower,int upper,float alpha=1,bool fade=false)
        {
            // An unloaded strip is a single quad, including the fractional
            // ends of the sweet spot. Only a bent strip needs all 48 segments.
            if(straight)
            {
                var a=Vector2.Lerp(path[0],path[Steps],lo/Steps);
                var b=Vector2.Lerp(path[0],path[Steps],hi/Steps);
                var low=straightNormal*(lift-radius);
                var high=straightNormal*(lift+radius);
                Point(a+low,lower,alpha);
                Point(a+high,upper,fade?0:alpha);
                Join(vertices.Count);
                Point(b+low,lower,alpha);
                Point(b+high,upper,fade?0:alpha);
                return;
            }
            int first=Mathf.FloorToInt(lo),last=Mathf.CeilToInt(hi);
            for(int i=first;i<=last;i++)
            {
                if(i!=first) Join(vertices.Count);
                var p=path[i];
                var n=normal[i];
                // Clip the painted edges between samples instead of rounding to a mesh step.
                if(i<lo || i>hi)
                {
                    int next=i<lo?i+1:i-1;
                    float t=i<lo?lo-i:i-hi;
                    p=Vector2.Lerp(p,path[next],t);
                    n=Vector2.Lerp(n,normal[next],t).normalized;
                }
                Point(p+n*(lift-radius),lower,alpha);
                Point(p+n*(lift+radius),upper,fade?0:alpha);
            }
        }

        void Rivet(Vector2 center,bool charged,float time)
        {
            float pulse=.5f+.5f*Mathf.Sin(time*(charged?14:6));
            int light=charged ? 0xffc436 : 0x45ffec;
            Ring(center,10,20+4*pulse,light,.25f+.24f*pulse,true);
            // Six bronze bevels around a recessed, illuminated socket.
            for(int i=0;i<=6;i++)
            {
                float angle=i*Mathf.PI/3;
                var dir=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                if(i>0) Join(vertices.Count);
                Point(center+dir*7,dir.y>0 ? 0x9f4e24 : 0x59252a);
                Point(center+dir*12,dir.y>0 ? 0xffdc89 : 0xb67038);
            }
            Ring(center,0,7.7f,0x181528);
            Ring(center,4,6,light);
            Ring(center,0,2.6f,charged ? 0xfffce0 : light);
            float radius=12+pulse*4;
            Ring(center,radius-.8f,radius,light,.7f*(1-pulse));
        }

        void Band(Vector2 a,Vector2 b,float along,float sag,float load,float sweet,bool preview,bool charged=false,bool echo=false)
        {
            if (opacity>=VisibleSpan.alpha)
                VisibleSpan=new Footprint {start=a,end=b,sag=sag,along=along,alpha=opacity};
            if((b-a).sqrMagnitude<4) { Cap(a,5,0x70ffe6);return; }
            // Put a vertex exactly under the landing. The two sides can stretch independently.
            int joint=Mathf.Clamp(Mathf.RoundToInt(along*Steps),1,Steps-1);
            straight=sag==0 && along==.5f;
            if(straight)
            {
                straightNormal=new Vector2(a.y-b.y,b.x-a.x).normalized;
                // The flame and rivet effects still sample the centreline.
                for(int i=0;i<=Steps;i++) path[i]=Vector2.Lerp(a,b,i/(float)Steps);
            }
            else
            {
                Bend(a,b,joint,along,sag);
            }
            float r=preview?1.4f:Mathf.Lerp(3.6f,2.5f,Mathf.InverseLerp(45,180,(b-a).magnitude))-.54f*load;
            int tint=charged?0xffcb35:flame?0xff6818:load>.77f?0xffbb44:0x48fadd;
            if(echo) tint=load>.77f?0xffadff:0xd38dff;
            float halo=r+(charged?11:6)+load*6;
            Stroke(0,Steps,halo*.5f,halo*.5f,tint,tint,.32f+load*.21f,true);
            Stroke(0,Steps,-halo*.5f,-halo*.5f,tint,tint,.32f+load*.21f,true);
            if(echo)
            {
                Stroke(0,Steps,r+1,0,0x241440,0x4f297c);
                Stroke(0,Steps,r,0,0x6d38e8,tint);
                Stroke(0,Steps,r*.24f,r*.51f,0xd38dff,0xfff9ff);
                // A pale reflection, never the gold perfect-catch target.
                sweet=.08f;
            }
            else
            {
                Stroke(0,Steps,r+1,0,0x092035,0x1c5664);
                Stroke(0,Steps,r,0,charged?0xf26806:flame?0xde2104:0x048d9f,tint);
                Stroke(0,Steps,r*.24f,r*.51f,charged||flame?0xffea80:0x70fff0,charged?0xfffee8:0xe3fff5);
            }
            if(!preview && !charged && sweet>0)
            {
                // Invert the split at the contact so the gold stays fixed on the rubber.
                float IndexAt(float x) => x<=along ? joint*x/along :
                    Steps-(Steps-joint)*(1-x)/(1-along);
                float lo=IndexAt(.5f-sweet), hi=IndexAt(.5f+sweet);
                Stroke(lo,hi,r+.5f,0,echo?0xd374ff:0xff750e,echo?0xffcbff:0xffe36e);
                Stroke(lo,hi,.66f,r*.54f,echo?0xffadff:0xffd367,echo?0xfffaff:0xffffce);
                if(load>0)
                {
                    Ring(path[joint],0,9+10*load,echo?0xe8a9ff:0xffcf44,.52f*load,true);
                    Ring(path[joint],0,3+load,echo?0xffeeff:0xfff7b4,load);
                }
            }
            if(!charged)
            {
                Cap(a,preview?4.3f:6.2f,tint);
                Cap(b,preview?4.3f:6.2f,tint);
            }
        }

        void Bend(Vector2 a,Vector2 b,int joint,float along,float sag)
        {
            for(int i=0;i<=Steps;i++)
            {
                float f=i<=joint ? (float)i/joint : (float)(Steps-i)/(Steps-joint);
                float x=i<=joint ? f*along : 1-f*(1-along);
                float bow=f*(1.48f-.48f*f);
                path[i]=Vector2.Lerp(a,b,x)-Vector2.up*(sag*bow);
            }
            for(int i=0;i<=Steps;i++)
            {
                var tangent=path[Mathf.Min(Steps,i+1)]-path[Mathf.Max(0,i-1)];
                normal[i]=new Vector2(-tangent.y,tangent.x).normalized;
            }
        }

        public void Draw(BlazePhysicsEngine game,float dt,float interpolation,bool dragging,Vector2 start,Vector2 tip)
        {
            VisibleSpan=default;
            vertices.Clear(); colors.Clear(); triangles.Clear();
            if(released.IsActive)
            {
                age+=dt;
                opacity=1-Mathf.SmoothStep(0,1,age/.32f);
                var shift=Vector2.up*((game.OffsetMeters-releaseOffset)*10);
                float rebound=-depth*.46f*Mathf.Exp(-age*11)*Mathf.Sin(age*66);
                flame=releaseFlame;
                float sweet=game.Practicing && !perfect ? 0 : released.SweetHalfWidthU/released.LengthU;
                Band(released.PointA-shift,released.PointB-shift,fraction,rebound,0,sweet,false,released.RivetGate!=null,releaseEcho);
                float ring=7+age*110;
                int hue=releaseEcho?0xe1b0ff:perfect||released.RivetGate!=null?0xffd95e:0x8affea;
                Ring(path[Mathf.RoundToInt(Steps*fraction)],ring-1.5f,ring,hue,.84f);
                if(age>=.32f) released=default;
            }
            flame=game.TimedRune==RuneKind.Flame;
            var c=game.ActiveCord;
            var echo=game.Echo;
            if(echo.Armed)
            {
                // The first stroke is the only physical cord until it launches.
                // Render the exact reflected segment without replacing its footprint.
                var m=echo.Mirror;
                opacity=.67f;
                Band(m.PointA,m.PointB,.5f,0,0,0,false,echo:true);
                if(echoStart<0) echoStart=game.ElapsedSec;
                float pulse=(game.ElapsedSec-echoStart)/.36f;
                if(pulse<1)
                {
                    float r=7+24*pulse;
                    Ring(m.PointA,r-.6f,r+.6f,0xe7acff,1-pulse);
                    Ring(m.PointB,r-.6f,r+.6f,0xe7acff,1-pulse);
                }
                if(dragging) Ring(tip,11.3f,12.7f,0xfaffff);
            }
            else echoStart=-1;
            if(c.IsActive)
            {
                // Bring the echo from half-light to solid as the runner crosses it.
                opacity=echo.Returning?Mathf.SmoothStep(.67f,1,Mathf.InverseLerp(.33f,.62f,game.ElapsedSec-echo.FirstTime)):1;
                var runner=Vector2.Lerp(game.PrevPosU,game.PosU,interpolation);
                float sag=game.OnCord?Mathf.Max(0,game.CordContact.y-runner.y):0;
                float sweet=game.Practicing && game.Lesson!=PracticeLesson.Perfect ? 0 : c.SweetHalfWidthU/c.LengthU;
                Band(c.PointA,c.PointB,game.OnCord?Along(c,game.CordContact):.5f,sag,game.CordLoad,sweet,false,c.RivetGate!=null,echo.Returning);
                if(flame && c.RivetGate==null && !echo.Returning)
                {
                    for(int i=0;i<10;i++)
                    {
                        var origin=path[2+i*5];
                        float t=Mathf.Repeat(4*game.ElapsedSec+.37f*i,1);
                        float height=(6+10*game.CordLoad)*(1-t);
                        int n=vertices.Count;
                        Point(origin+Vector2.left*2.3f,0xff4904,.9f);
                        Point(origin+Vector2.right*2.3f,0xffea65,.95f);
                        Point(origin+new Vector2(Mathf.Sin(i+t*5)*2,height),0xff7e18,0);
                        triangles.Add(n); triangles.Add(n+1); triangles.Add(n+2);
                    }
                }
                if(c.RivetGate!=null)
                {
                    // Twin glints follow the sagging band toward the landing point.
                    int joint=game.OnCord ? Mathf.RoundToInt(Along(c,game.CordContact)*Steps) : Steps/2;
                    float phase=Mathf.Repeat(game.ElapsedSec*3,1);
                    for(int i=0;i<2;i++)
                    {
                        int k=Mathf.RoundToInt(Mathf.Lerp(i*Steps,joint,phase));
                        Ring(path[k],0,10,0xffef71,.82f,true);
                        Ring(path[k],0,3,0xfffee2);
                    }
                    if(game.OnCord) Ring(path[joint],0,12+14*game.CordLoad,0xffdb3d,.75f,true);
                }
            }
            if(dragging && (tip-start).magnitude<game.Consts.minCordLengthU)
            {
                opacity=.76f;
                Band(start,tip,.5f,0,0,0,true);
            }
            if(game.State==RunState.Playing && !game.IsInvincibleRush)
            {
                foreach(var gate in game.RockPlates)
                {
                    if(!gate.HasRivets || Mathf.Abs(gate.LeftRivet.y-game.PosU.y)>750) continue;
                    bool powered=(c.IsActive && c.RivetGate==gate) ||
                        (released.IsActive && released.RivetGate==gate);
                    opacity=1;
                    if(!powered && game.PosU.y>gate.LeftRivet.y)
                    {
                        // A dotted guide has no collision. Fade it as the stroke appears.
                        for(int i=1;i<8;i++)
                            Ring(Vector2.Lerp(gate.LeftRivet,gate.RightRivet,i/8f),0,1.25f,0x66ffeb,dragging?.18f:.6f);
                    }
                    Rivet(gate.LeftRivet,powered,game.ElapsedSec);
                    Rivet(gate.RightRivet,powered,game.ElapsedSec);
                }
            }
            if(firstFrame)
            {
                firstFrame=false;
                // Submit the real vertex layout and shader once on the home screen.
                // Keep it in view so the camera won't cull the transparent draw.
                if(vertices.Count==0)
                {
                    opacity=0;
                    var half=Vector2.right*40;
                    Band(game.PosU-half,game.PosU+half,.5f,0,0,.08f,false);
                    VisibleSpan=default;
                }
            }
            if(vertices.Count==0 && mesh.vertexCount==0) return;
            mesh.Clear();
            mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(triangles,0);
        }

    }
}
