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
        Material material, vista, heat, coins;
        bool heatReady;
        public Texture2D CoinIcon { get; private set; }
        readonly List<int> coinIndices=new List<int>(120);
        readonly List<int> heatIndices = new List<int>(12);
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
            heat = new Material(Resources.Load<Shader>("BlazeHeat"));
            heat.SetTexture("_Noise",grain);
            CoinIcon=MakeCoin();
            coins=new Material(Resources.Load<Shader>("ClimbCoin"));
            coins.mainTexture=CoinIcon;
            RuneAtlas=Resources.Load<Texture2D>("Panels/RuneAtlas");
            runeMaterial=new Material(coins) {mainTexture=RuneAtlas};
            gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { vista, material, heat, coins, runeMaterial };
            transform.localScale = Vector3.one * .02f;
            transform.position = new Vector3(-3.6f, 0, 0);
        }

        void OnDestroy() { Destroy(mesh); Destroy(material); Destroy(vista); Destroy(heat); Destroy(coins); Destroy(runeMaterial); Destroy(CoinIcon); DestroyFurnace(); }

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

        int DrawVista(BlazePhysicsEngine game, float cameraY, float halfHeight, float extent, float time)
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
            V(180-extent,cameraY-halfHeight-80,0); V(180+extent,cameraY-halfHeight-80,0);
            V(180+extent,cameraY+halfHeight+80,0); V(180-extent,cameraY+halfHeight+80,0);
            return zone==0 ? 0xffa747 : zone==1 ? 0x66eaff : 0xf7bcff;
        }

        void Diamond(float x,float y,float r,int low,int mid,int high,byte alpha)
        {
            Face(x,x,x-r,x+r,y-r*1.5f,r*1.5f,low,mid,alpha);
            Face(x-r,x+r,x,x,y,r*1.5f,mid,high,alpha);
        }

        // The same struck gold token is used on the track, in flight and on the HUD.
        static Texture2D MakeCoin()
        {
            const int size=128;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,true);
            texture.wrapMode=TextureWrapMode.Clamp;
            var pixels=new Color32[size*size];
            Color gold=new Color32(255,172,12,255), light=new Color32(255,249,141,255);
            Color orange=new Color32(228,83,0,255), dark=new Color32(141,47,0,255);
            bool Bolt(float x,float y) => y<=.55f && y>=-.55f &&
                ((y>-.08f && x>-.34f+.60f*(y+.08f) && x<.02f+.47f*(y+.08f)) ||
                 (y<.08f && x<.34f+.60f*(y-.08f) && x>-.02f+.47f*(y-.08f)));
            for(int j=0;j<size;j++)
            for(int i=0;i<size;i++)
            {
                const float rim=size*.5f*CoinContact.RimFraction;
                float x=(i+.5f-size*.5f)/rim,y=(j+.5f-size*.5f)/rim;
                float radius=Mathf.Sqrt(x*x+y*y);
                float sun=Mathf.Clamp01(.53f+.55f*y-.32f*x);
                float shine=Mathf.Clamp01(1-Mathf.Abs(x-y+.75f)*3.7f);
                Color c;
                if(radius>1)
                {
                    float edge=Mathf.Clamp01(1-(radius-1)*2.25f);
                    c=new Color(1,.53f,.02f,.46f*edge*edge);
                    if(x*x+(y+.064f)*(y+.064f)<1) c=dark;
                }
                else if(radius>.93f) c=Color.Lerp(dark,light,sun);
                else if(radius>.78f) c=Color.Lerp(gold,Color.white,sun*.73f+shine*.65f);
                else if(radius>.70f) c=Color.Lerp(gold,dark,sun);
                else
                {
                    c=Color.Lerp(orange,gold,sun+.19f);
                    if(Bolt(x,y+.055f)) c=dark;
                    if(Bolt(x,y)) c=Color.Lerp(light,Color.white,sun);
                }
                pixels[j*size+i]=c;
            }
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }

        void Coin(Vector2 pos,float time)
        {
            const float h=CoinContact.SpriteHalfSize;
            float w=h*CoinContact.WidthScale(pos.y,time);
            int i=points.Count;
            // Pack texture coordinates into red/green on this submesh.
            V(pos.x-w,pos.y-h,0x000000); V(pos.x+w,pos.y-h,0xff0000);
            V(pos.x+w,pos.y+h,0xffff00); V(pos.x-w,pos.y+h,0x00ff00);
            foreach(int index in Horizon) coinIndices.Add(i+index);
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

        public void Draw(BlazePhysicsEngine game,float cameraY,float halfHeight,float halfWidth,float time,bool guide,bool home,Vector2 runner,
            ElasticBandView.Footprint span=default,float lavaAge=-1,float markerSpacing=0,BladeArc slash=default)
        {
            points.Clear();colors.Clear();indices.Clear();
            float lo=cameraY-halfHeight-80, hi=cameraY+halfHeight+80;
            // Allow for horizontal camera shake during impacts and rushes.
            float extent=Mathf.Max(240,halfWidth+12);
            int amber=DrawVista(game,cameraY,halfHeight,extent,time);
            vista.SetFloat("_InRun",home ? 0 : 1);
            int peak=game.Endless && !home && !game.Practicing ? game.PeakMeters : 0;
            var regions=regionTransition.Sample(peak,game.ElapsedSec);
            float height=cameraY+game.OffsetMeters*10f;
            float phase=SceneryPhase(cameraY,game.OffsetMeters);
            float soil=Mathf.Clamp01((height-ClimbRoute.StartY)/(10f*LayerMeters)-1f);
            vista.SetVector("_Journey",new Vector4(soil,phase,0,0));
            vista.SetVector("_Regions",regions);
            furnaceMaterial.SetVector("_Regions",regions);
            float furnace=FurnaceWeight(game);
            if(furnace>0)
            {
                // Use the rendered centre (including interpolation and the home pose).
                vista.SetVector("_Focus",new Vector4(runner.x,runner.y-cameraY,home?2.1f:1,span.alpha));
                vista.SetVector("_Bend",new Vector4(span.sag,span.along,0,0));
                vista.SetVector("_Cord",new Vector4(span.start.x,span.start.y-cameraY,
                    span.end.x,span.end.y-cameraY));
            }
            BuildFurnace(game,cameraY,halfHeight,time,furnace,markerSpacing>0 ? markerSpacing : 2*halfHeight);
            float fire=1-(regions.x+regions.y);
            if(fire<1) DrawScenery(cameraY,halfHeight,time,phase,regions,runner,span);
            z=90;
            if(furnace>0 && fire>0) DrawBasalt(game,cameraY,halfHeight,time,runner,span,fire);
            // Keep the central lane quiet in the furnace.
            for(int i=0;i<66;i++)
            {
                float visibility=i<24 ? fire : 1-furnace;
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
                if (furnace<1)
                {
                    game.GetCorridorBounds(y,out float l,out float r);
                    game.GetCorridorBounds(y+20,out float n,out float m);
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
            }
            DrawCrosswind(game,lo,hi,time,runner,span);
            if(!home && game.Vortex.Active && lavaAge<0) DrawVortex(game,runner,lo,hi);
            else vortexCount=0;
            if(!home && game.Echo.InZone && lavaAge<0) DrawEcho(game,lo,hi,runner);
            else echoCount=0;
            DrawRockPlates(game,lo,hi);
            if(!home && game.Geyser.Active) DrawGeyser(game.Geyser,lo,hi);
            if(!home && game.Hammer.Active) DrawHammer(game,lo,hi);
            if(!home && game.Boulder.Active) DrawBoulder(game.Boulder,lo,hi);
            if(!home && game.Crystal.Active) DrawBurstCrystal(game,lo,hi);
            if(!home && game.Spirit.Active && lavaAge<0) DrawSpirit(game.Spirit,runner,game.ElapsedSec,lo,hi);
            if (!game.Endless) Box(15,game.Level.targetHeightU,330,10,0xffb338);
            runeIndices.Clear();
            if(!home && game.Endless && !game.Practicing && lavaAge<0) DrawRunes(game,runner,lo,hi,time);
            coinIndices.Clear();
            coins.SetFloat("_Double",game.TimedRune==RuneKind.Gold ? 1 : 0);
            coins.SetFloat("_Clock",time);
            z=54;
            if (!home)
            {
                foreach(var c in game.Crystals)
                    if(!c.Collected && c.PosU.y>lo && c.PosU.y<hi)
                        Coin(c.PosU,game.ElapsedSec);
            }
            heatIndices.Clear();
            heat.SetFloat("_Clock",time);
            if(game.IsInvincibleRush && lavaAge<0) DrawRush(game,runner,time);
            if(game.InFurnace)
            {
                if(!home && game.ChaserYU+132>lo) DrawLava(game,lo,lavaAge,extent);
                DrawFootfalls(time);
                DrawStrike(time);
            }
            else DrawGuardian(game.ChaserYU,lo,Mathf.Max(280,extent));
            if(!heatReady)
            {
                heatReady=true;
                if(heatIndices.Count==0)
                {
                    // Submit the lava pass before the first fall. The quad is in
                    // view but above the glow cutoff (132 units above _Surface).
                    heat.SetVector("_Surface",new Vector4(180,cameraY-160,-1,0));
                    HeatQuad(178,182,cameraY-2,cameraY+2,-110);
                }
            }
            if(guide) DrawPracticeGuide(game,time);
            if(!home && lavaAge<0 && slash.fade>0) DrawSlash(slash);
            mesh.Clear();
            mesh.SetVertices(points);mesh.SetColors(colors);
            mesh.subMeshCount=5;
            mesh.SetTriangles(Horizon,0,false);
            mesh.SetTriangles(indices,1,false);
            mesh.SetTriangles(heatIndices,2,false);
            mesh.SetTriangles(coinIndices,3,false);
            mesh.SetTriangles(runeIndices,4);
        }

        void DrawPracticeGuide(BlazePhysicsEngine game,float time)
        {
            z=49;
            var mid=game.GuideCenter;
            var half=game.GuideHalf;
            int ink=game.Lesson==PracticeLesson.Echo ? 0xe1acff : 0x72ffe3;
            int dashes=Mathf.RoundToInt(half.magnitude/6);
            for(int i=0;i<dashes;i++)
            {
                float t=(i+.5f)/dashes;
                var point=mid+half*(2*t-1);
                var span=half*(.65f/dashes);
                Vein(point-span,point+span,1.65f,ink);
            }
            float pulse=1.3f*Mathf.Sin(time*6);
            for(int side=-1;side<=1;side+=2)
            {
                var p=mid+side*half;
                Diamond(p.x,p.y,5+pulse,ink,0xffffff,ink,255);
            }
            if(game.Lesson==PracticeLesson.Perfect)
            {
                Vein(mid-Vector2.right*10,mid+Vector2.right*10,2.6f,0xffc344);
                Diamond(mid.x,mid.y,6+pulse,0xffbb22,0xffffac,0xffbb22,255);
            }
        }

        void DrawGuardian(float jaws,float lo,float extent)
        {
            z=48;
            Face(180-extent,180+extent,180-extent,180+extent,lo,jaws-lo-26,0x730e20,0xff4823);
            Box(180-extent,jaws-48,2*extent,26,0x421825);
            for(int i=0;i<15;i++)
            {
                float x=i*24;
                Face(x,x+24,x+12,x+12,jaws-22,22,0xff5121,0xffe477);
            }
        }

        // Only shade the occupied bounds. The plume depth sits behind the
        // runner while the molten surface occludes the body and the cord.
        void HeatQuad(float x0,float x1,float y0,float y1,float depth)
        {
            z=depth;
            int n=points.Count;
            V(x0,y0,0); V(x1,y0,0); V(x1,y1,0); V(x0,y1,0);
            foreach(int i in Horizon) heatIndices.Add(n+i);
        }

        void DrawRush(BlazePhysicsEngine game,Vector2 runner,float time)
        {
            bool wing=game.JetWingTimer>0;
            float remaining=wing ? game.JetWingTimer : game.OverdriveTimer;
            float duration=wing ? game.Consts.jetWingSupernovaDurationSec : game.Consts.overdriveDurationSec;
            float power=Mathf.SmoothStep(0,1,Mathf.Min(duration-remaining,remaining)*8);
            heat.SetVector("_Trail",new Vector4(runner.x,runner.y,power,wing ? 0 : 1));
            HeatQuad(runner.x-54,runner.x+54,runner.y-184,runner.y+30,32);
            // Small detached sparks drift outwards and fall behind the flame.
            z=29;
            for(int i=0;i<24;i++)
            {
                float t=Mathf.Repeat(Seed(i+131)+time*(3+Seed(i)*2),1);
                float radius=(9+t*(10+34*Seed(i+20)))*((i&1)==0 ? 1 : -1);
                float x=runner.x+radius;
                float y=runner.y-9-t*(94+Seed(i+52)*90);
                float w=(.55f+Seed(i+72)*1.15f)*(1-t)*power;
                float drift=radius*.08f;
                Face(x-w,x+w,x+drift,x+drift,y,-(4+13*Seed(i+74)),0xfff9b7,0xff5514,
                    (byte)(245*power*(1-t*t)));
            }
        }

        void DrawLava(BlazePhysicsEngine game,float bottom,float age,float extent)
        {
            float x=game.PosU.x,y=game.ChaserYU;
            if(age<0 && game.Boulder.Phase==BoulderPhase.Splash && game.Boulder.Age<.72f &&
                !(game.RuneRescueBurst && game.ElapsedSec-game.RuneBurstTime<.72f))
            {
                x=game.Boulder.Center.x;
                age=game.Boulder.Age;
            }
            heat.SetVector("_Surface",new Vector4(x,y,age,0));
            HeatQuad(180-extent,180+extent,bottom,y+132,-110);
            if(age<0 && game.RuneRescueBurst)
            {
                age=game.ElapsedSec-game.RuneBurstTime;
                x=game.RuneBurstPosition.x;
                y=game.RuneBurstPosition.y-BlazePhysicsEngine.LavaFootOffset;
            }
            if(age<0 || age>.72f) return;
            // Ballistic droplets start at the actual contact, then fall back
            // through the surface. They share the scene mesh with the pickups.
            z=-90;
            for(int i=0;i<44;i++)
            {
                float t=age-Seed(i+87)*.065f;
                if(t<0) continue;
                float vx=(70+Seed(i+40)*262)*((i&1)==0 ? 1 : -1);
                float vy=164+Seed(i+72)*390;
                float dy=t*(vy-890*t);
                if(dy<0) continue;
                float cx=x+vx*t,cy=y+dy;
                float size=(1+Seed(i+350)*3.3f)*(1-t);
                float dx=vx*.026f,tail=(vy-1780*t)*.026f;
                Face(cx-size,cx+size,cx-dx,cx-dx,cy,-tail,0xffb332,0xff4709,202);
                Diamond(cx,cy,size,0xff4904,0xffc644,0xffffc8,245);
            }
        }
    }
}
