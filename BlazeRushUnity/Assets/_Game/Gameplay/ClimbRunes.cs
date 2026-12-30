using BlazeRush.Core;
using BlazeRush.NativeIOS;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    public partial class ClimbSession
    {
        AudioClip runeSound;
        Texture2D runeRing;
        const int Dial=96;
        readonly Color32[] ringPixels=new Color32[Dial*Dial];
        readonly byte[] ringAngles=new byte[Dial*Dial];
        int lastDial=-1;
        float rescueSlow;

        void SetupRunes()
        {
            // A short glassy impact with a rising shimmer, independent of coin pitch.
            const int rate=44100;
            var samples=new float[rate/2];
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate;
                float attack=Mathf.Min(t*500,1)*Mathf.Exp(-10*t)*(1-2*t);
                samples[i]=attack*(.46f*Mathf.Sin(t*(3230+8140*t))+
                    .27f*Mathf.Sin(t*8310)+.18f*Mathf.Sin(t*12610));
            }
            runeSound=AudioClip.Create("Rune glass",samples.Length,1,rate,false);
            runeSound.SetData(samples,0);
            runeRing=new Texture2D(Dial,Dial,TextureFormat.RGBA32,false) { wrapMode=TextureWrapMode.Clamp };
            for(int i=0;i<ringPixels.Length;i++)
            {
                float x=i%Dial-47.5f,y=i/Dial-47.5f;
                float distance=Mathf.Abs(Mathf.Sqrt(x*x+y*y)-44);
                byte alpha=(byte)(255*Mathf.Clamp01(2.7f-distance));
                ringPixels[i]=new Color32(255,255,255,alpha);
                ringAngles[i]=(byte)(Mathf.Repeat(Mathf.Atan2(x,y)/(2*Mathf.PI),1)*100);
            }
        }

        void RuneFeedback(bool rescue)
        {
            wallAudio.PlayOneShot(rescue ? wallLeap : runeSound,.85f);
            iOSHapticsBridge.Play(rescue ? HapticPreset.PerfectArmorSmash : HapticPreset.CordCompression);
            _hitstopTimer=rescue ? .12f : .08f;
            if(!rescue) return;
            _shakeTimer=.23f;
            _shakeIntensity=.19f;
            _isDragging=false;
            boostTap=default;
            band.Clear();
            rescueSlow=.32f;
        }

        string RuneCaption()
        {
            if(_engine.RuneRescueBurst) return Copy.runeSaved;
            switch(_engine.RuneBurstKind)
            {
                case RuneKind.Gold:return Copy.runeGold;
                case RuneKind.Magnet:return Copy.runeMagnet;
                case RuneKind.Guard:return Copy.runeGuard;
                case RuneKind.Thunder:return Copy.runeThunder;
                case RuneKind.Breaker:return Copy.runeBreaker;
                default:return Copy.runeFlame;
            }
        }

        void DrawDial(Rect rect,int percent,Color tint)
        {
            if(percent!=lastDial)
            {
                // The offer and the in-game rune HUD never draw together.
                for(int i=0;i<ringPixels.Length;i++)
                {
                    byte value=(byte)(ringAngles[i]<percent?255:45);
                    ringPixels[i].r=ringPixels[i].g=ringPixels[i].b=value;
                }
                runeRing.SetPixels32(ringPixels);
                runeRing.Apply(false);
                lastDial=percent;
            }
            Color saved=GUI.color;
            GUI.color=tint;
            GUI.DrawTexture(rect,runeRing);
            GUI.color=saved;
        }

        void DrawRuneHud()
        {
            if(!_engine.Endless || Event.current.type!=EventType.Repaint) return;
            var kind=_engine.TimedRune;
            float top=HudHeaderTop+187;
            if(kind!=RuneKind.None)
            {
                float left=_engine.RuneSeconds;
                Color tint=ClimbArena.RuneColor(kind);
                int percent=Mathf.CeilToInt(left*100/BlazePhysicsEngine.RuneDuration(kind));
                Color saved=GUI.color;
                float fade=Mathf.Clamp01(left*5);
                if(left<3) tint.a=.7f+.3f*Mathf.Cos(left*13);
                tint.a*=fade;
                DrawDial(HudRect(FlameX-23,top,46,46),percent,tint);
                GUI.color=new Color(1,1,1,fade);
                GUI.DrawTextureWithTexCoords(HudRect(FlameX-19,top+4,38,38),arena.RuneAtlas,ClimbArena.RuneUV(kind));
                GUI.color=saved;
                Panel(HudRect(FlameX-15,top+41,30,15),new Color(.04f,.05f,.12f,.94f*fade),5);
                Number(HudRect(FlameX-14,top+40,28,16),Mathf.CeilToInt(left)+"s",12,tint);
                top+=59;
                if(kind==RuneKind.Gold)
                {
                    float pop=Mathf.Clamp01(1-(sceneClock-lastPickup)*4);
                    Panel(HudRect(43,57,32,21),Ink,7);
                    Label(HudRect(43,56,32,22),"×2",13+Mathf.RoundToInt(3*pop),Gold,true);
                }
                if(kind==RuneKind.Thunder)
                    GUI.DrawTexture(HudRect(FlameX-37,HudHeaderTop-11,74,74),glow,ScaleMode.StretchToFill,true,0,tint,0,0);
            }
            if(_engine.Guarded)
                GUI.DrawTextureWithTexCoords(HudRect(FlameX-18,top+2,36,36),arena.RuneAtlas,ClimbArena.RuneUV(RuneKind.Guard));

            float age=_engine.ElapsedSec-_engine.RuneBurstTime;
            if(age>=1.35f) return;
            float alpha=Mathf.Clamp01((1.35f-age)*4);
            var text=RuneCaption();
            var color=ClimbArena.RuneColor(_engine.RuneBurstKind);
            color.a=alpha;
            var rect=HudRect(-85,157-7*Mathf.Min(1,age*3),170,25);
            Panel(rect,new Color(.035f,.04f,.09f,.9f*alpha),9);
            Label(rect,text,13,color,true);
        }
    }
}
