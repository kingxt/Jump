using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    public partial class ClimbSession
    {
        // Layout is in physical pixels so line input and overlays share hit areas.
        private static readonly Color Ink = new Color32(14,17,32,247);
        private static readonly Color Tile = new Color32(40,46,68,252);
        private static readonly Color Fog = new Color32(184,199,220,255);
        private static readonly Color Gold = new Color32(255,186,71,255);
        private static readonly Color Mint = new Color32(98,240,221,255);
        private static readonly Color Lilac = new Color32(221,179,255,255);
        private static readonly Color Red = new Color32(255,94,63,255);
        private float U,Mid,Top,Bottom;
        private Rect PauseRect;

        // Input and every IMGUI event in this frame use the same safe area.
        private void UpdateHudLayout()
        {
            Rect safe=Screen.safeArea;
            int height=Screen.height;
            U=Mathf.Min(safe.width/360f,safe.height/600f);
            Mid=safe.center.x;
            Top=height-safe.yMax;
            Bottom=height-safe.yMin;
            PauseRect=new Rect(safe.xMax-60*U,Bottom-61*U,50*U,50*U);
        }

        private float Center => (Top+Bottom)*.5f;
        private Rect R(float x,float y,float w,float h) => new Rect(Mid+x*U,Center+y*U,w*U,h*U);
        // Both octagonal badges start at y=2.5 inside their artwork.
        private const float HudHeaderTop=5f;
        private Rect HudRect(float x,float y,float w,float h) => new Rect(Mid+x*U,Top+y*U,w*U,h*U);
        private Rect HeaderNumber(float x,float w) => HudRect(x,HudHeaderTop+5,w,40);
        private static readonly Color Ivory=new Color32(255,245,222,255);
        private Rect SkipRect => HudRect(-170,8,126,44);
        private static PanelText Copy => PanelText.Current;
        private GUIStyle textStyle;
        private readonly GUIContent labelContent = new GUIContent();

        private void PrepareLabel(Rect rect,string value,int size,bool bold,TextAnchor align)
        {
            textStyle.alignment=align;
            textStyle.font=HudFonts.Get(bold);
            textStyle.fontSize=Mathf.Max(1,Mathf.RoundToInt(size*U));
            labelContent.text=value;
            // Use actual advances so localized captions can occupy the same button.
            while(textStyle.fontSize>1)
            {
                float width=textStyle.CalcSize(labelContent).x;
                if(width<=rect.width) break;
                int px=textStyle.fontSize;
                textStyle.fontSize=Mathf.Max(1,Mathf.Min(px-1,Mathf.FloorToInt(px*rect.width/width)));
            }
        }

        private void Label(Rect rect,string value,int size,Color color,bool bold=false, TextAnchor align=TextAnchor.MiddleCenter)
        {
            if(Event.current.type!=EventType.Repaint) return;
            PrepareLabel(rect,value,size,bold,align);
            textStyle.normal.textColor=color;
            GUI.Label(rect,labelContent,textStyle);
        }

        private GUIStyle numberStyle;
        private readonly GUIContent numberContent = new GUIContent();

        // Only for isolated counters. Translated labels and letter grades use Label.
        private void Number(Rect rect,string value,int size,Color color,TextAnchor align=TextAnchor.MiddleCenter)
        {
            if(Event.current.type!=EventType.Repaint) return;
            numberContent.text=value;
            Number(rect,numberContent,size,color,align);
        }

        private void Number(Rect rect,GUIContent content,int size,Color color,TextAnchor align=TextAnchor.MiddleCenter)
        {
            if(numberStyle==null)
                numberStyle=new GUIStyle(textStyle) {
                    font=HudFonts.Digits, wordWrap=false, clipping=TextClipping.Overflow
                };
            numberStyle.alignment=align;
            numberStyle.normal.textColor=color;
            numberStyle.fontSize=Mathf.Max(1,Mathf.RoundToInt(size*U));
            // Leave room for the slanted ends. Recheck after rounding to whole pixels.
            while(numberStyle.fontSize>1)
            {
                int px=numberStyle.fontSize;
                float width=numberStyle.CalcSize(content).x+.1f*px;
                if(width<=rect.width) break;
                numberStyle.fontSize=Mathf.Max(1,Mathf.Min(px-1,Mathf.FloorToInt(px*rect.width/width)));
            }
            GUI.Label(rect,content,numberStyle);
        }

        private static void Panel(Rect rect,Color color,int radius=10)
        {
            GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,
                Mathf.Min(rect.height/2,radius*Mathf.Min(Screen.width/360f,Screen.height/600f)));
        }

        private bool ClickArea(Rect rect,bool interactable=true)
        {
#if UNITY_ANDROID && !UNITY_EDITOR && ENABLE_INPUT_SYSTEM
            if(!interactable || !AndroidPlatform.ButtonTouch(rect, true)) return false;
#else
            // GUI.Button commits on release inside the control, once per accepted tap.
            if(!GUI.Button(rect,GUIContent.none,GUIStyle.none) || !interactable) return false;
#endif
            PlayButtonSound();
            return true;
        }

        private void PlayButtonSound()
        {
            if(_buttonSource && _buttonSource.clip)
                _buttonSource.PlayOneShot(_buttonSource.clip,.78f);
        }

        private bool Button(Rect rect,string title,bool hot=false,bool interactable=true)
        {
            bool action=ClickArea(rect,interactable);
            PanelArt.Draw(hot?"Button-Primary":"Button-Secondary",rect,interactable && Pressed(rect));
            float pad=rect.width*(hot?.18f:.055f);
            Label(new Rect(rect.x+pad,rect.y,rect.width-2*pad,rect.height),title,15,hot?Ink:Color.white,true);
            return action;
        }

        private void Header(string category,string title)
        {
            PanelArt.Draw("Frame-Home",R(-180,-354,360,645));
            Label(R(-150,-242,300,26),category,11,Mint,true);
            Label(R(-150,-212,300,45),title,25,Color.white,true);
            Panel(R(-25,-158,50,3),Gold);
        }

        private const int HintSize=12, PracticeHintSize=13;

        private void WarmRunHud()
        {
            PanelArt.Load("Hud-Height");
            PanelArt.Load("Hud-Coins");
            PanelArt.Load("Hud-Combo");
            PanelArt.Load("Hud-Pause");
            // Prime IMGUI's text layout at the actual in-game sizes. Loading
            // the font alone still leaves the first warning to build its glyphs.
            void Measure(Font font,string value,int size)
            {
                textStyle.font=font;
                textStyle.fontSize=Mathf.Max(1,Mathf.RoundToInt(size*U));
                labelContent.text=value;
                textStyle.CalcSize(labelContent);
            }
            Measure(HudFonts.Get(true),Copy.rising,HintSize);
            Measure(HudFonts.Get(true),Copy.rising,PracticeHintSize);
            Measure(HudFonts.Digits,"0123456789 m",28);
        }

        private void OnGUI()
        {
            if (_engine==null || U<=0 || Splashing) return;
            if(textStyle==null)
            {
                textStyle=new GUIStyle(GUI.skin.label) {
                    padding=new RectOffset(), clipping=TextClipping.Clip, richText=false, wordWrap=false,
                    fontStyle=FontStyle.Normal
                };
                WarmRunHud();
            }
            if(page!=Page.Home && page!=Page.Characters && page!=Page.Running)
                PanelArt.Draw("Veil",new Rect(0,0,Screen.width,Screen.height));
            switch(page)
            {
                case Page.Home: DrawHome(); break;
                case Page.Menu: DrawMenu(); break;
                case Page.Shop: DrawShop(); break;
                case Page.Characters: DrawCharacters(); break;
                case Page.Board: DrawBoard(); break;
                case Page.Running: DrawGame(); break;
                case Page.Revive: DrawRevive(); break;
                case Page.Results: DrawResults(); break;
                case Page.Paused: DrawPaused(); break;
                case Page.Countdown:
                    Number(R(-100,-80,200,160),Mathf.CeilToInt(countdown).ToString(),84,Gold);
                    break;
            }
            if(_bannerTimer>0 && page!=Page.Running)
            {
                var notice=R(-159,262,318,34);
                Panel(notice,Ink);
                Label(notice,_bannerPopup,12,Mint,true);
            }
        }

        private readonly GUIContent heightText=new GUIContent(),coinText=new GUIContent();
        private int lastMeters=-1,lastTarget,lastCoins=-1;
        private (string format,string owner,int goal,int need) lastGoalHint;
        private string goalHint,goalLabel;

        private void DrawRunStats(int meters)
        {
            // The coin bracket sits behind the badge. Keep each counter independent
            // so long scores and adventure targets fit without shifting the icons.
            if(!practice) PanelArt.Draw("Hud-Coins",HudRect(59,46,112,44));
            PanelArt.Draw("Hud-Height",HudRect(27,HudHeaderTop,146,54));
            int target=_engine.Endless ? -1 : _engine.Level.targetHeightMeters;
            if(meters!=lastMeters || target!=lastTarget)
            {
                lastMeters=meters;
                lastTarget=target;
                heightText.text=_engine.Endless ? meters+" m" : meters+" / "+target;
            }
            Number(HeaderNumber(78,84),heightText,28,Ivory);
            if(!practice)
            {
                float pop=Mathf.Clamp01(1-Mathf.Abs(sceneClock-lastPickup-.34f)*8);
                CoinIcon(CoinTarget,(29+4*pop)*U);
                if(lastCoins!=_engine.CrystalsCollected)
                {
                    lastCoins=_engine.CrystalsCollected;
                    coinText.text=lastCoins.ToString();
                }
                Number(HudRect(111,55,49,30),coinText,22,Gold);
                if(!_engine.Endless)
                    Label(HeaderNumber(-64,88),string.Format(Copy.stage,_engine.Level.id)+
                        (_engine.CheckpointReached?"   ½":""),13,Gold,true);
            }
            if(practice && _engine.Lesson!=PracticeLesson.Perfect) return;
            float row=practice?54:89;
            PanelArt.Draw("Hud-Combo",HudRect(81,row,91,28));
            for(int i=0;i<_engine.RocketStack;i++)
                PanelArt.Draw("Hud-Charge",HudRect(92+i*20,row+4,28,19));
        }

        private void DrawGame()
        {
            bool repaint=Event.current.type==EventType.Repaint;
            int meters=_engine.Endless?_engine.PeakMeters:Mathf.Max(0,(int)(_engine.PosU.y/10));
            if(repaint) DrawRunStats(meters);
            if(ClickArea(PauseRect))
            {PauseRun();return;}
            if(repaint)
            {
                PanelArt.Draw("Hud-Pause",PauseRect,Pressed(PauseRect));
                DrawRunHint(meters);
            }
            if(practice)
            {
                if(Button(SkipRect,Copy.skip)) StartRun();
            }
            else if(repaint) { DrawNitro(); DrawRuneHud(); }
        }

        private string perfectHint;
        private int lastPerfectStep=-1;
        private string PracticeHint()
        {
            switch(_engine.Lesson)
            {
                case PracticeLesson.Catch: return Copy.practiceCatch;
                case PracticeLesson.Short: return Copy.practiceShort;
                case PracticeLesson.Tilt: return Copy.practiceTilt;
                case PracticeLesson.Echo: return _engine.Echo.Returning ? Copy.echoActive : Copy.practiceEcho;
                case PracticeLesson.Perfect:
                    if(lastPerfectStep!=_engine.RocketStack)
                    {
                        lastPerfectStep=_engine.RocketStack;
                        perfectHint=string.Format(Copy.practicePerfect,lastPerfectStep);
                    }
                    return perfectHint;
                default: return Copy.wings;
            }
        }

        private void DrawRunHint(int meters)
        {
            bool danger=_engine.FloorClearance<(_engine.InFurnace?320:206);
            Color hintColor=danger?Red:Gold;
            string hint=null;
            if(_engine.ReviveProtectionSeconds>0 && !_engine.Vortex.Orbiting)
            {
                hint=ShieldHint();
                hintColor=Mint;
            }
            else if(_engine.Vortex.Orbiting)
            {
                hint=_engine.Vortex.InGold ? Copy.vortexGold : Copy.vortexRelease;
                hintColor=_engine.Vortex.InGold ? Gold : Mint;
            }
            else if(danger && _engine.InFurnace) hint=Copy.rising;
            else if(practice)
            {
                hint=PracticeHint();
                if(_engine.Lesson==PracticeLesson.Echo) hintColor=Lilac;
                if(_engine.WaitingForStroke && sceneClock<practiceRetryUntil) hintColor=Red;
                int step=Mathf.Min((int)_engine.Lesson,(int)PracticeLesson.Perfect);
                for(int i=0;i<5;i++)
                    Panel(HudRect(-67+i*28,115,22,4),i<step?hintColor:Tile,2);
            }
            else if(_engine.Vortex.Released && _engine.Vortex.Perfect) hint=Copy.vortexPerfect;
            else if(_engine.WallRunning) hint=Copy.wallJump;
            else if(_engine.ShowWallApproach) hint=Copy.wallApproach;
            else if(danger) hint=Copy.jaws;
            else if(_engine.ShowBoulderApproach) hint=_engine.Boulder.Side<0 ? Copy.boulderLeft : Copy.boulderRight;
            else if(_engine.ShowHammerApproach) hint=Copy.hammerApproach;
            else if(_engine.ShowCrystalApproach) hint=Copy.crystalApproach;
            else if(_engine.Spirit.Caught && !_engine.IsInvincibleRush)
            {
                hint=Copy.spiritCaught;
                hintColor=Mint;
            }
            else if(_engine.ShowGeyserApproach) hint=Copy.geyserApproach;
            else if(_engine.ShowVortexApproach) hint=Copy.vortexApproach;
            else if(_engine.Echo.Active || _engine.ShowEchoApproach)
            {
                hint=_engine.Echo.Active ? Copy.echoActive : Copy.echoApproach;
                hintColor=Lilac;
            }
            else if(_engine.Spirit.Flying && _engine.Spirit.Age<2.2f && !_engine.IsInvincibleRush)
                hint=Copy.spiritChase;
            else if(_engine.BoostReady && sceneClock-readyAt<1.65f) hint=Copy.nitroFull;
            else if(_bannerTimer>0) hint=_bannerPopup;
            else if(_engine.Endless && records.markers && !exceeded)
            {
                if(goal==0) hint=meters<100?Copy.firstGoal:null;
                else
                {
                    int need=goal-meters+1;
                    string owner=friendGoal?(string.IsNullOrEmpty(rival)||rival.Length>8?Copy.rival:rival):Copy.bestLabel;
                    string format=need==1?Copy.tie:Copy.toBeat;
                    if(lastGoalHint.goal!=goal) goalLabel=goal+" m";
                    if(lastGoalHint!=(format,owner,goal,need))
                    {
                        lastGoalHint=(format,owner,goal,need);
                        goalHint=string.Format(format,owner,goal,need);
                    }
                    hint=goalHint;
                    if(need<=101)
                    {
                        float y=ClimbRoute.StartY+(goal-_engine.OffsetMeters)*10;
                        var line=new Rect(Mid+103*U,Mathf.Max(Top+151*U,Screen.height-_mainCam.WorldToScreenPoint(new Vector3(0,y*.02f,0)).y),65*U,22*U);
                        if(!line.Overlaps(PauseRect))
                        {
                            Panel(line,Mint);Number(line,goalLabel,13,Ink);
                        }
                    }
                }
            }
            if(hint!=null)
            {
                int size=practice?PracticeHintSize:HintSize;
                textStyle.font=HudFonts.Get(true);
                textStyle.fontSize=Mathf.RoundToInt(size*U);
                labelContent.text=hint;
                float width=Mathf.Min(practice?334:270,24+textStyle.CalcSize(labelContent).x/U);
                var note=HudRect(practice?-width/2:169-width,practice?84:119,width,26);
                Panel(note,Ink,12);
                Label(note,hint,size,hintColor,true);
            }
        }
    }
}
