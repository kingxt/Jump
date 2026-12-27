using BlazeRush.Core;
using BlazeRush.NativeIOS;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    public partial class ClimbSession
    {
        struct PickupFlight
        {
            public Vector2 origin;
            public float start;
            public bool active,scoreOnly;
        }

        readonly PickupFlight[] flights=new PickupFlight[16];
        int nextFlight;
        float displayedFuel,lastPickup,readyAt;
        bool wasReady;
        BoostTap boostTap;

        Texture2D crest,cells,glow,scorePlate;

        // Logical coordinates measured down from the top of the safe area.
        Rect HudRect(float x,float y,float w,float h) => new Rect(Mid+x*U,Top+y*U,w*U,h*U);
        Rect BoostRect => HudRect(-177,9,64,184);
        Vector2 CoinTarget => HudRect(37,49,28,28).center;

        void ResetNitro()
        {
            if(!crest)
            {
                crest=Resources.Load<Texture2D>("NitroCrest");
                cells=Resources.Load<Texture2D>("NitroCells");
                glow=Resources.Load<Texture2D>("NitroGlow");
                scorePlate=Resources.Load<Texture2D>("ClimbPlate");
            }
            boostTap=default;
            System.Array.Clear(flights,0,flights.Length);
            wasReady=false;
            displayedFuel=0;
            lastPickup=readyAt=-10;
        }

        void Pickup(Vector2 pos,int count)
        {
            if(practice) return;
            Vector3 pixel=_mainCam.WorldToScreenPoint(Configs.ConfigLoader.LogicalToWorld(pos));
            // Keep a short, bounded burst even when the magnet collects a whole row.
            for(int i=0;i<Mathf.Min(3,count);i++)
            {
                flights[nextFlight]=new PickupFlight {
                    origin=new Vector2(pixel.x,Screen.height-pixel.y),
                    start=sceneClock+i*.044f,active=true,scoreOnly=_engine.IsInvincibleRush
                };
                nextFlight=(nextFlight+1)%flights.Length;
            }
            if(sceneClock-lastPickup>.054f)
            {
                PlayChordTone(19,.19f);
                lastPickup=sceneClock;
            }
        }

        void UpdateNitro(float dt)
        {
            if(practice) return;
            displayedFuel=Mathf.MoveTowards(displayedFuel,_engine.OverdriveGauge,dt*165);
            if(!_engine.CanBoost) boostTap=default;
            if(!wasReady && _engine.BoostReady)
            {
                readyAt=sceneClock;
                displayedFuel=100;
                PlayChordTone(24,.5f);
                iOSHapticsBridge.Play(HapticPreset.GoodBounce);
            }
            wasReady=_engine.BoostReady;
        }

        void CoinIcon(Vector2 center,float size)
        {
            GUI.DrawTexture(new Rect(center.x-size*.5f,center.y-size*.5f,size,size),arena.CoinIcon);
        }

        void DrawFlights(Vector2 target)
        {
            if(Event.current.type!=EventType.Repaint) return;
            for(int i=0;i<flights.Length;i++)
            {
                var f=flights[i];
                if(!f.active) continue;
                float t=(sceneClock-f.start)/.36f;
                if(t<0) continue;
                if(t>=1) { flights[i].active=false; continue; }
                // Bend away from the runner first, then follow the edge of the shaft.
                var end=f.scoreOnly?CoinTarget:target;
                var bend=new Vector2(end.x,-12*U+f.origin.y);
                var pos=Vector2.Lerp(Vector2.Lerp(f.origin,bend,t),Vector2.Lerp(bend,end,t),t);
                CoinIcon(pos,Mathf.Lerp(17,8,t)*U);
            }
        }

        void DrawNitro()
        {
            if(Event.current.type!=EventType.Repaint) return;
            bool active=_engine.OverdriveTimer>0;
            bool ready=_engine.BoostReady;
            float fuel=active ? _engine.OverdriveTimer/_engine.Consts.overdriveDurationSec : displayedFuel*.01f;
            float pulse=.5f+.5f*Mathf.Cos(7*(sceneClock-readyAt));
            float u=U;
            Rect frame=BoostRect;
            GUI.DrawTexture(frame,crest);
            var surface=new Vector2(frame.center.x,frame.y+(166-100*fuel)*u);
            if(fuel>0)
            {
                // Two vertical strips in one texture. Reveal from the bottom without
                // scaling the notches as the charge changes.
                var bar=new Rect(surface.x-7*u,surface.y,14*u,100*fuel*u);
                GUI.DrawTextureWithTexCoords(bar,cells,new Rect(active?.5f:0,0,.5f,fuel));
                Panel(new Rect(bar.x,bar.y,bar.width,Mathf.Min(1.25f*u,bar.height)),Color.white,0);
            }
            if(ready || active)
            {
                var tint=active?Mint:Gold;
                tint.a=.48f+.48f*pulse;
                GUI.DrawTexture(new Rect(frame.center.x-40*u,frame.y-14.5f*u,80*u,80*u),
                    glow,ScaleMode.StretchToFill,true,0,tint,0,0);
            }
            string value=active?_engine.OverdriveTimer.ToString("0.0")+"s":(int)_engine.OverdriveGauge+"%";
            Label(new Rect(frame.x+12*u,frame.y+44*u,40*u,19*u),value,12,active?Mint:ready?Gold:Color.white,true);
            DrawFlights(surface);
        }
    }
}
