using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    public sealed partial class ClimbArena
    {
        // The crystals are part of the cliff. The preview, trail and bursts all
        // share the same simulation clock so pausing also freezes the effects.
        void EchoShard(Vector2 root,int side,float height,float reach,float width,bool bright)
        {
            var dir=new Vector2(side*reach,height);
            var perp=new Vector2(-dir.y,dir.x).normalized*width;
            var top=root+dir;
            var crown=root+dir*.74f;
            var near=crown+perp;
            var far=crown-perp;
            var seam=crown+dir*.06f-perp*.27f;
            RockTriangle(root+perp*.63f,root,near,0x241b39,bright?0x6144af:0x38275f);
            RockTriangle(near,seam,root,bright?0xcaa7ff:0x8b75b8,0x372451);
            RockTriangle(root,seam,far,0x241535,bright?0x945be5:0x5b37a2);
            RockTriangle(root-perp*.64f,far,root,0x261b3d,0x45297c);
            RockTriangle(top,near,seam,0xfbe9ff,bright?0xc799ff:0x917be8);
            RockTriangle(top,far,seam,0xcf86ff,bright?0x7643cd:0x423270);
            Vein(top,seam,.46f,0xf6dfff);
            Vein(seam,root+dir*.24f,.32f,0xc89aff);
            Vein(near,top,.48f,0xd1bfff);
        }

        void EchoBank(float y,int side,float size,float pulse,float time,float lo,float hi)
        {
            if(y+72<lo || y-23>hi || WallRunZone.At(y).Contains(y)) return;
            ClimbRoute.Bounds(y,out float l,out float r);
            size*=Mathf.Lerp(.61f,1,Mathf.InverseLerp(155,275,r-l));
            var root=new Vector2((side>0?l:r)-side*10,y);
            var tip=root+new Vector2(side*26,31)*size;
            var axis=Vector2.right*side;
            CrystalGlow(root+axis*12,63*size,0x9561ff,(byte)(80+100*pulse),0);
            EchoShard(root-axis*3,side,54*size,14*size,6*size,false);
            EchoShard(root-Vector2.up*4,side,7*size,29*size,6*size,false);
            EchoShard(root,side,31*size,26*size,8.7f*size,true);
            EchoShard(root+axis*7-Vector2.up*6,side,12*size,17*size,4*size,true);
            CrystalGlow(tip,17*size,0xbc84ff,(byte)(77+165*pulse),0);
            Diamond(tip.x,tip.y,1+1.6f*pulse,0xa370fd,0xfbeeff,0xb18df9,255);
            for(int k=0;k<7;k++)
            {
                float u=Mathf.Repeat(time*.48f+Seed(k+410),1);
                var p=root+new Vector2((20+20*Seed(k+227)+u*9)*side,68*u-14)*size;
                Diamond(p.x,p.y,1.2f*size,0x9752eb,0xe4c4ff,0xecddff,(byte)(175*Mathf.Sin(u*Mathf.PI)));
            }
        }

        void EchoBurst(Vector2 center,float age,int color)
        {
            const float duration=.51f;
            if(age<0 || age>=duration) return;
            float fade=1-age/duration;
            CrystalGlow(center,42,color,(byte)(125*fade*fade),0);
            opacityScale=fade;
            for(int k=0;k<24;k++)
            {
                var d=RayAt(2.4f*k);
                var p=center+d*(7+(47+97*Seed(k+41))*age)+Vector2.up*((53-190*age)*age);
                Vein(p,p+d*fade*6,fade*.76f,color);
                Diamond(p.x,p.y,2.1f*fade,color,0xfffeff,color,242);
            }
            opacityScale=1;
        }

        // At most one sample per 120 Hz simulation step. Retain the last
        // 0.46 seconds of actual movement, including the curve over the apex.
        struct EchoSample
        {
            public float time;
            public Vector2 point;
        }
        readonly EchoSample[] echoPath=new EchoSample[64];
        int echoCount,echoOffset;
        float echoLaunch=-1;

        void DrawEchoPath(BlazePhysicsEngine game,Vector2 runner)
        {
            var echo=game.Echo;
            bool returningJump=echo.SecondTime>=0;
            float launch=returningJump?echo.SecondTime:echo.FirstTime;
            float now=game.ElapsedSec;
            if(launch<0 || now-launch>1.55f || game.IsInvincibleRush || game.OnCord ||
                (!returningJump && !echo.Returning))
            {
                echoCount=0;
                return;
            }
            if(echoLaunch!=launch || echoOffset!=game.OffsetMeters) echoCount=0;
            echoLaunch=launch;
            echoOffset=game.OffsetMeters;
            int n=echoPath.Length;
            if(echoCount==0 || now>echoPath[(echoCount-1)%n].time)
            {
                echoPath[echoCount%n]=new EchoSample{point=runner+Vector2.up*4,time=now};
                echoCount++;
            }
            int hue=returningJump?0xc69bff:0x4dffe8;
            float intensity=Mathf.Clamp01((1.55f-(now-launch))*4);
            for(int j=echoCount-1;j>Mathf.Max(0,echoCount-n);j--)
            {
                var sample=echoPath[j%n];
                float age=now-sample.time;
                if(age>=.46f) break;
                if(age<.025f) continue;
                float u=age/.46f;
                float fade=(1-u)*(1-u)*intensity;
                var p=sample.point;
                var b=echoPath[(j-1)%n].point;
                opacityScale=.36f*fade;
                Vein(p,b,2.65f*(1-u),hue);
                opacityScale=.86f*fade;
                Vein(p,b,.85f*(1-u),returningJump?0xfcdfff:0xbffff9);
                if(j%3!=1) continue;
                var q=p+new Vector2((Seed(113+j)-.5f)*33*u,-17*u);
                Diamond(q.x,q.y,1.5f*(1-u),hue,0xfff6ff,hue,220);
            }
            opacityScale=1;
        }

        void DrawEcho(BlazePhysicsEngine game,float lo,float hi,Vector2 runner)
        {
            var echo=game.Echo;
            float old=z;
            z=61; // Keep the real runner, both cords and the coin sprites in front.
            float time=game.ElapsedSec,baseY=echo.BaseY;
            float pulse=.15f+.12f*Mathf.Sin(time*5.16f);
            float spark=echo.Active ? .58f : 0;
            EchoBank(baseY+77,1,.88f,pulse+spark,time,lo,hi);
            EchoBank(baseY+EchoCord.RiseU-62,-1,1.03f,pulse+spark,time,lo,hi);
            EchoBank(baseY+482,1,.69f,pulse,time,lo,hi);
            // Leave the entrance to the first gravity vortex clear.
            if(echo.Meters!=69) EchoBank(baseY+627,-1,.91f,pulse,time,lo,hi);
            if(echo.Active && !game.OnCord)
            {
                var c=echo.Returning?game.ActiveCord:echo.Mirror;
                for(int k=0;k<12;k++)
                {
                    float u=Mathf.Repeat(Seed(121+k)+time*1.44f,1);
                    var p=Vector2.Lerp(c.PointA,c.PointB,Seed(k+284));
                    p.y+=4+u*18;
                    Diamond(p.x,p.y,1.25f*(1-u),0xb771ff,0xf6cfff,0xb991ff,(byte)(201*(1-u)));
                }
            }
            if(echo.FirstTime>=0) EchoBurst(echo.FirstPoint,time-echo.FirstTime,0x47f6e6);
            if(echo.SecondTime>=0) EchoBurst(echo.SecondPoint,time-echo.SecondTime,0xd384ff);
            DrawEchoPath(game,runner);
            z=old;
        }
    }
}
