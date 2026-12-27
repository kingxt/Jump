using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    // Both weights are embedded TrueType assets. iOS system font names do not
    // guarantee a usable IMGUI atlas, even if Unity returned a Font object.
    internal static class HudFonts
    {
        static Font regular, bold;

        internal static Font Get(bool strong)
        {
            if (!regular) regular = Resources.Load<Font>("BlazeHUD");
            if (!strong) return regular;
            if (!bold) bold = Resources.Load<Font>("BlazeHUDBold");
            return bold ? bold : regular;
        }
    }

    public partial class ClimbSession
    {
        // Layout is in physical pixels so line input and overlays share hit areas.
        private static readonly Color Ink = new Color32(14,17,32,247);
        private static readonly Color Tile = new Color32(40,46,68,252);
        private static readonly Color Fog = new Color32(184,199,220,255);
        private static readonly Color Gold = new Color32(255,186,71,255);
        private static readonly Color Mint = new Color32(98,240,221,255);
        private static readonly Color Red = new Color32(255,94,63,255);
        private float U => Mathf.Min(Screen.safeArea.width/360f,Screen.safeArea.height/600f);
        private float Mid => Screen.safeArea.center.x;
        private float Top => Screen.height-Screen.safeArea.yMax;
        private float Bottom => Screen.height-Screen.safeArea.yMin;
        private float Center => (Top+Bottom)*.5f;
        private Rect R(float x,float y,float w,float h) => new Rect(Mid+x*U,Center+y*U,w*U,h*U);
        private Rect PauseRect => HudRect(124,9,46,44);
        private GUIStyle textStyle;

        private void Label(Rect rect,string value,int size,Color color,bool bold=false, TextAnchor align=TextAnchor.MiddleCenter)
        {
            textStyle.alignment=align;
            textStyle.fontSize=Mathf.Max(8,Mathf.RoundToInt(size*U));
            textStyle.font=HudFonts.Get(bold);
            textStyle.normal.textColor=color;
            GUI.Label(rect,value,textStyle);
        }

        private static void Panel(Rect rect,Color color,int radius=10)
        {
            GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,
                Mathf.Min(rect.height/2,radius*Mathf.Min(Screen.width/360f,Screen.height/600f)));
        }

        private bool Button(Rect rect,string title,bool hot=false)
        {
            bool action=GUI.Button(rect,GUIContent.none,GUIStyle.none);
            Color c=hot?Gold:Tile;
            if(rect.Contains(Event.current.mousePosition) && GUIUtility.hotControl!=0) c=Mint;
            Panel(rect,c);
            Label(rect,title,15,hot?Ink:Color.white,true);
            return action;
        }

        private void Header(string category,string title)
        {
            Panel(R(-166,-260,332,520),Ink,18);
            Label(R(-150,-242,300,26),category,11,Mint,true);
            Label(R(-150,-212,300,45),title,25,Color.white,true);
            Panel(R(-25,-158,50,3),Gold);
        }

        private void OnGUI()
        {
            if (_engine==null || U<=0 || Splashing) return;
            if(textStyle==null)
            {
                textStyle=new GUIStyle(GUI.skin.label) {
                    padding=new RectOffset(), clipping=TextClipping.Clip, richText=false,
                    fontStyle=FontStyle.Normal
                };
            }
            if(page!=Page.Home && page!=Page.Running)
                Panel(new Rect(0,0,Screen.width,Screen.height),new Color(.02f,.03f,.08f,.61f),0);
            switch(page)
            {
                case Page.Home: DrawHome(); break;
                case Page.Adventure: DrawAdventure(); break;
                case Page.Board: DrawBoard(); break;
                case Page.Challenge: DrawChallenge(); break;
                case Page.Running: DrawGame(); break;
                case Page.Results: DrawResults(); break;
                case Page.Paused:
                    Header("TIME OUT",L("攀登暂停","Paused"));
                    if(Button(R(-140,-70,280,54),L("继续攀登","Resume"),true))
                    { page=Page.Countdown; countdown=3; }
                    if(Button(R(-140,0,280,48),records.markers ? L("高度提示  ·  开","Markers  ·  On"):L("高度提示  ·  关","Markers  ·  Off")))
                    { records.markers=!records.markers;Save(); }
                    if(Button(R(-140,78,280,48),L("放弃本局","Abandon run"))) Home();
                    break;
                case Page.Countdown:
                    Label(R(-100,-80,200,160),Mathf.CeilToInt(countdown).ToString(),78,Gold,true);
                    break;
            }
            if(_bannerTimer>0 && page!=Page.Running)
            {
                var notice=R(-159,262,318,34);
                Panel(notice,Ink);
                Label(notice,_bannerPopup,12,Mint,true);
            }
        }

        private void DrawHome()
        {
            Panel(R(-151,-253,302,125),Ink,18);
            Label(R(-150,-241,300,20),"B L A Z E    /    R U S H",12,Gold,true);
            Label(R(-155,-220,310,54),L("赤 焰 冲 顶","BLAZE RUSH"),38,Color.white,true);
            Label(R(-155,-166,310,24),L("画出弹索    ·    逃离深渊","Draw a line. Outclimb the flames."),13,Fog);
            Panel(R(-156,46,312,235),Ink,18);
            Label(R(-147,57,145,19),L("个人最佳","PERSONAL BEST"),11,Fog,true);
            Label(R(2,57,145,19),L("本周最高","THIS WEEK"),11,Fog,true);
            Label(R(-147,75,145,32),records.best+" m",22,Gold,true);
            Label(R(2,75,145,32),records.weekly+" m",22,Mint,true);
            if(Button(R(-142,115,284,55),L("开始攀登","Start climb"),true))
                StartRun(null,!records.tutorialDone);
            if(Button(R(-142,180,137,44),L("好友挑战","Challenge"))) page=Page.Challenge;
            if(Button(R(5,180,137,44),L("本周排行","Rankings"))) page=Page.Board;
            if(Button(R(-142,232,137,38),L("冒险闯关","Adventure"))) page=Page.Adventure;
            if(Button(R(5,232,137,38),L("练习画线","Practice"))) StartRun(null,true);
        }

        private void DrawGame()
        {
            int meters=_engine.Endless?_engine.PeakMeters:Mathf.Max(0,(int)(_engine.PosU.y/10));
            string score=meters+(_engine.Endless?" m":" / "+_engine.Level.targetHeightMeters);
            GUI.DrawTexture(HudRect(-7,9,126,39),scorePlate);
            Label(HudRect(6,8,104,39),score,score.Length<=7?22:16,Color.white,true,TextAnchor.MiddleRight);
            if(!practice)
            {
                GUI.DrawTexture(HudRect(23,48,96,30),scorePlate);
                float pop=Mathf.Clamp01(1-Mathf.Abs(sceneClock-lastPickup-.34f)*8);
                CoinIcon(CoinTarget,(26+5*pop)*U);
                Label(HudRect(63,48,47,29),_engine.CrystalsCollected.ToString(),
                    _engine.CrystalsCollected<10000?16:12,Gold,true,TextAnchor.MiddleRight);
                if(!_engine.Endless)
                    Label(HudRect(-108,12,97,28),L("冒险  ","STAGE  ")+_engine.Level.id+
                        (_engine.CheckpointReached?"   ½":""),13,Gold,true);
            }
            if(GUI.Button(PauseRect,GUIContent.none,GUIStyle.none))
            {boostTap=default;page=Page.Paused;_isDragging=false;return;}
            Panel(PauseRect,new Color32(149,91,51,255),22);
            Panel(HudRect(125.5f,10.5f,43,41),Ink,21);
            Panel(HudRect(140,22,5,18),Gold,2);
            Panel(HudRect(149,22,5,18),Gold,2);
            Panel(HudRect(124,56,46,16),Ink,8);
            for(int i=0;i<3;i++)
                Panel(HudRect(129+i*13,60,10,8),i<_engine.RocketStack?Gold:Tile,4);
            bool danger=_engine.FloorClearance<(_engine.InFurnace?320:206);
            string hint=null;
            if(danger && _engine.InFurnace) hint=L("熔岩逼近！","LAVA RISING!");
            else if(practice) hint=(catches==0 ? L("在脚下横划拉出弹索  ","Swipe below your feet  ") :
                L("踩中金色区域弹得更高  ","Aim for the gold  "))+catches+" / 3";
            else if(danger) hint=L("巨兽逼近！","WATCH THE JAWS");
            else if(_engine.BoostReady && sceneClock-readyAt<1.65f) hint=L("氮气满！双击屏幕冲刺","NITRO FULL! DOUBLE TAP");
            else if(_bannerTimer>0) hint=_bannerPopup;
            else if(_engine.Endless && records.markers && !exceeded)
            {
                if(goal==0) hint=meters<100?L("首次目标  100 m","First goal   100 m"):null;
                else
                {
                    int need=goal-meters+1;
                    hint=(friendGoal?((string.IsNullOrEmpty(rival)||rival.Length>8?L("好友","Rival"):rival)+" "):L("纪录 ","Best "))+goal+" m   /   "+
                        (need==1?L("追平！再爬 1 米","Tie! +1 m"):L("超越还差 ","To beat  ")+need+" m");
                    if(need<=101)
                    {
                        float y=ClimbRoute.StartY+(goal-_engine.OffsetMeters)*10;
                        var line=new Rect(Mid+103*U,Mathf.Max(Top+118*U,Screen.height-_mainCam.WorldToScreenPoint(new Vector3(0,y*.02f,0)).y),65*U,22*U);
                        Panel(line,Mint);Label(line,goal+" m",12,Ink,true);
                    }
                }
            }
            if(hint!=null)
            {
                int size=practice?13:12;
                textStyle.font=HudFonts.Get(true);
                textStyle.fontSize=Mathf.RoundToInt(size*U);
                float width=Mathf.Min(practice?334:270,24+textStyle.CalcSize(new GUIContent(hint)).x/U);
                var note=HudRect(practice?-width/2:169-width,84,width,26);
                Panel(note,Ink,12);
                Label(note,hint,size,danger?Red:Gold,true);
            }
            if(practice)
            {
                if(Button(R(-142,223,284,46),L("跳过练习，正式开局","Start ranked climb"),true)) StartRun();
            }
            else DrawNitro();
        }

        private void DrawResults()
        {
            bool won=_engine.State==RunState.StageCleared;
            bool checkpoint=_engine.CheckpointReached && !won;
            bool endless=_engine.Endless && !practice;
            bool next=won && _engine.Level.id<_config.levels.Count;
            int score=_engine.PeakMeters;
            bool passed=goal>0 && score>goal;
            Header(InLava?L("坠入熔岩","FELL INTO LAVA"):practice?"PRACTICE":endless?"ENDLESS   /   RUN":"ADVENTURE",
                practice?L("练习结束","Practice over"):won?L("冲顶成功","Summit reached"):
                friendGoal && passed?L("挑战成功","Rival passed"):newBest?L("个人新高","New record"):L("本局结束","Run complete"));
            Label(R(-150,-146,300,69),won?_engine.ClearRank:score+" m",45,Gold,true);
            string result=practice?L("练习不计入排行榜","Practice is unranked"):
                endless && goal>0 ? (passed ? L("超出目标 ","Ahead by ")+(score-goal)+" m":
                L("再爬 ","Climb ")+(goal+1-score)+L(" 米就能超越"," m more to beat the target")):
                L("最高连击  ","Best streak  ")+_engine.MaxComboInRun;
            Label(R(-150,-71,300,32),result,15,Mint,true);
            if(endless)
                Label(R(-150,-37,300,25),L("个人最佳  ","Best  ")+records.best+" m    /    "+
                    L("本周  ","Week  ")+records.weekly+" m",14,Fog);
            if(!practice)
            {
                float row=endless?2:-16;
                CoinIcon(new Vector2(Mid-19*U,Center+row*U),25*U);
                Label(R(-4,row-12,68,24),_engine.CrystalsCollected.ToString(),14,Gold,true,TextAnchor.MiddleLeft);
            }
            if(Button(R(-140,21,280,53),practice?L("正式开局","Start climb"):next?L("下一关","Next stage"):
                checkpoint?L("从中继点继续","From checkpoint"):L("再来一次","Try again"),true))
                StartRun(next?_config.levels[_engine.Level.id]:_engine.Level,false,checkpoint);
            if(endless && startWeek==Today && score>0)
            {
                if(Button(R(-140,85,280,47),friendGoal && passed?L("反挑战","Challenge back"):L("分享高度","Share height")))
                    Share(score);
                Label(R(-150,135,300,29),records.confirmed==score?L("周榜已同步","Score synced"):L("本机成绩 · 仅作挑战目标","Local score · practice invite"),12,Fog);
            }
            else if(Button(R(-140,85,280,47),practice?L("再练一次","Practice again"):L("从起点重试","From the start")))
                StartRun(_engine.Level,practice);
            if(Button(R(-140,178,280,46),queuedLink!=null?L("查看新邀请","New invitation"):L("返回首页","Home"))) Home();
        }

        private void DrawChallenge()
        {
            Header("VERSUS",L("好友挑战","Challenge"));
            if(invite.Active)
            {
                Label(R(-140,-124,280,60),invite.Meters+" m",42,Gold,true);
                Label(R(-150,-49,300,33),L("从零出发，超过这个高度","Start at zero. Beat this mark."),15,Fog);
                if(Button(R(-140,10,280,52),L("接受挑战","Accept"),true)) StartRun();
            }
            else
            {
                Label(R(-155,-121,310,32),L("复制好友发来的挑战链接","Copy a friend's invite first"),16,Color.white,true);
                Label(R(-155,-81,310,32),L("在同一条赛道比一比最高米数","Same course. Highest climb wins."),13,Fog);
                if(Button(R(-140,-17,280,52),L("粘贴挑战链接","Paste invite"),true))
                    Receive(GUIUtility.systemCopyBuffer);
            }
            if(records.weekly>0 && Button(R(-140,82,280,47),L("分享本周最佳","Share weekly best"))) Share(records.weekly);
            if(Button(R(-140,178,280,46),L("返回首页","Home"))) Home();
        }

        private void DrawAdventure()
        {
            Header("01   /   02   /   03",L("冒险关卡","Adventure"));
            for(int i=0;i<_config.levels.Count;i++)
            {
                Rect cell=R(-140+(i%4)*71,-128+(i/4)*48,65,41);
                if(i>=records.opened) { Panel(cell,Tile);Label(cell,(i+1).ToString("00"),12,Fog); }
                else if(Button(cell,(i+1).ToString("00")+((records.medals & (1<<i))!=0?" ★":""),true))
                    StartRun(_config.levels[i]);
            }
            if(Button(R(-140,180,280,46),L("返回首页","Home"))) Home();
        }
    }
}
