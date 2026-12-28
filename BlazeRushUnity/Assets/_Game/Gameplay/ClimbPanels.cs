using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    public partial class ClimbSession
    {
        // Artwork and dynamic labels share these anchors, never the same texture.
        private Rect At(float x,float y,float width,float height) =>
            R(x-width*.5f,y-height*.5f,width,height);

        private static bool Pressed(Rect rect) =>
#if UNITY_ANDROID && !UNITY_EDITOR && ENABLE_INPUT_SYSTEM
            AndroidPlatform.ButtonTouch(rect, false);
#else
            GUIUtility.hotControl!=0 && rect.Contains(Event.current.mousePosition);
#endif

        private void DisplayText(Rect rect,string value,int size,Color color,bool logo=false)
        {
            if(Event.current.type!=EventType.Repaint) return;
            PrepareLabel(rect,value,size,true,TextAnchor.MiddleCenter);
            Matrix4x4 saved=GUI.matrix;
            Matrix4x4 lean=Matrix4x4.identity;
            lean.m01=logo?-.21f:-.15f;
            lean.m03=-lean.m01*rect.center.y;
            GUI.matrix=saved*lean;
            void Print(float dx,float dy,Color tint)
            {
                textStyle.normal.textColor=tint;
                GUI.Label(new Rect(rect.x+dx*U,rect.y+dy*U,rect.width,rect.height),labelContent,textStyle);
            }
            if(logo)
            {
                for(int i=0;i<8;i++)
                {
                    float theta=i*Mathf.PI*.25f;
                    Print(3*Mathf.Cos(theta),2+3*Mathf.Sin(theta),Ink);
                }
                Print(0,3,new Color32(199,69,18,255));
                Print(0,1.5f,Gold);
            }
            Print(0,0,color);
            Print(.55f,0,color);
            GUI.matrix=saved;
        }

        private void Stats(float y)
        {
            Panel(At(0,y+12,1,40),new Color32(65,76,102,255),0);
            Label(At(-72,y,135,21),Copy.best,12,Fog,true);
            Label(At(72,y,135,21),Copy.weekly,12,Fog,true);
            Number(At(-72,y+25,132,34),records.best+" m",26,Gold);
            Number(At(72,y+25,132,34),records.weekly+" m",26,Mint);
        }

        private void PanelHeading(float y,string value)
        {
            PanelArt.Draw("Heading",At(0,y,230,12));
            DisplayText(At(0,y,115,42),value,24,Color.white);
        }

        private bool Primary(float y,string title,bool retry=false)
        {
            var hit=At(0,y,284,55);
            bool action=ClickArea(hit);
            bool down=Pressed(hit);
            if(down) y+=2;
            PanelArt.Draw("Button-Primary",At(0,y+1,294,68),down);
            if(Event.current.type==EventType.Repaint)
            {
                var text=At(12,y,145,38);
                PrepareLabel(text,title,21,true,TextAnchor.MiddleCenter);
                float iconX=-6-textStyle.CalcSize(labelContent).x/(2*U);
                PanelArt.Draw(retry?"Icon-retry":"Icon-play",At(iconX,y,32,32));
                DisplayText(text,title,21,Ink);
            }
            return action;
        }

        private bool IconButton(float x,float y,string icon,string title,bool tile)
        {
            Rect hit=At(x,y,tile?65:137,tile?70:44);
            bool action=ClickArea(hit);
            bool down=Pressed(hit);
            if(down) y+=1;
            if(tile)
            {
                PanelArt.Draw("Button-Tile",At(x,y,73,78),down);
                PanelArt.Draw(icon,At(x,y-11,38,38));
                Label(At(x,y+19,59,22),title,12,Color.white,true);
            }
            else
            {
                PanelArt.Draw("Button-Secondary",At(x,y,144,50),down);
                PanelArt.Draw(icon,At(x-49,y,26,26));
                Label(At(x+12,y,97,28),title,14,Color.white,true);
            }
            return action;
        }

        private void DrawHome()
        {
            PanelArt.Draw("Fade",new Rect(0,0,Screen.width,Screen.height));
            DrawPortrait(false);
            float half=(Bottom-Top)/U*.5f;
            float logo=Mathf.Max(-243,89-half);
            PanelArt.Draw("LogoWings",At(0,logo+10,360,172));
            DisplayText(At(0,logo,255,86),Copy.gameTitle,54,new Color32(255,239,175,255),true);
            DisplayText(At(0,logo+45,132,28),Copy.strapline,15,Gold);
            Label(At(0,logo+76,274,24),Copy.tagline,12,Color.white,true);
            float controlsY=Mathf.Max(logo-69,25-half);
            MusicButton(At(140,controlsY,46,46));
#if UNITY_IOS
            var policy=At(-105,controlsY,116,46);
            if(ClickArea(policy)) Application.OpenURL(PanelText.CurrentPrivacyUrl);
            Color policyTint=Fog;
            policyTint.a=.76f;
            Label(At(-105,controlsY,104,24),Copy.privacy,11,Pressed(policy)?Color.white:policyTint,
                false,TextAnchor.MiddleLeft);
#endif

            float y=Mathf.Min(80,half-256);
            PanelArt.Draw("Frame-Home",R(-180,y-45,360,309));
            Stats(y+26);
            if(Primary(y+109,Copy.start)) StartRun(null,!records.tutorialDone);
            if(IconButton(-92,y+190,"Icon-cup",BoardLabel,true)) OpenBoard();
            if(IconButton(0,y+190,"Icon-characters",Copy.characters,true)) page=Page.Characters;
            if(IconButton(92,y+190,"Icon-pen",Copy.practice,true)) StartRun(null,true);
        }

        private void ChooseRunner(RunnerId id)
        {
            if(records.runner==id) return;
            _kaneView.SelectRunner(id);
            records.runner=_kaneView.Current;
            Save();
        }

        private void RunnerCard(float x,float y,RunnerId id,string portrait,string name,string title)
        {
            var hit=At(x,y,67,100);
            if(ClickArea(hit)) ChooseRunner(id);
            bool selected=records.runner==id;
            Color accent=id==RunnerId.Kane ? Gold : id==RunnerId.Mio ? Mint :
                id==RunnerId.Saku ? new Color32(206,244,73,255) : new Color32(108,202,255,255);
            if(Pressed(hit)) y+=1;
            Panel(At(x,y,67,100),selected?accent:new Color32(75,83,112,255),10);
            Panel(At(x,y,63,96),selected?Color.Lerp(Ink,accent,.13f):Tile,8);
            PanelArt.Draw(portrait,At(x,y-19,54,54));
            DisplayText(At(x,y+18,61,22),name,15,Color.white);
            Label(At(x,y+37,61,16),title,11,selected?accent:Fog,true);
            if(selected)
            {
                var badge=At(x+23,y-39,16,16);
                Panel(badge,accent,8);
                // Center the rotated tick's outline on the badge, including the pressed offset.
                var center=badge.center;
                float unit=badge.width/16;
                Matrix4x4 saved=GUI.matrix;
                GUIUtility.RotateAroundPivot(-45,center);
                Panel(new Rect(center.x-3.5f*unit,center.y-.25f*unit,9*unit,2*unit),Ink,1);
                Panel(new Rect(center.x-3.5f*unit,center.y-3.75f*unit,2*unit,5.5f*unit),Ink,1);
                GUI.matrix=saved;
            }
        }

        private float CharacterTitleY => Mathf.Max(-266,47-(Bottom-Top)/U*.5f);
        private float CharacterTrayY => Mathf.Min(80,(Bottom-Top)/U*.5f-256);

        private void DrawCharacters()
        {
            PanelArt.Draw("Fade",new Rect(0,0,Screen.width,Screen.height));
            DrawPortrait(true);
            float logo=CharacterTitleY;
            PanelArt.Draw("LogoWings",At(0,logo+5,300,124));
            DisplayText(At(0,logo,198,61),Copy.characters,36,Ivory,true);
            float y=CharacterTrayY;
            PanelArt.Draw("Frame-Home",R(-180,y-45,360,309));
            RunnerCard(-108,y+62,RunnerId.Kane,"Portrait-Kane",Copy.kane,Copy.fireSwallow);
            RunnerCard(-36,y+62,RunnerId.Mio,"Portrait-Mio",Copy.mio,Copy.echoBat);
            RunnerCard(36,y+62,RunnerId.Saku,"Portrait-Saku",Copy.saku,Copy.moonCrow);
            RunnerCard(108,y+62,RunnerId.Dongdong,"Portrait-Dongdong",Copy.dongdong,Copy.cloudHopper);
            if(Primary(y+155,Copy.start)) StartRun(null,!records.tutorialDone);
            var back=At(0,y+212,220,44);
            if(ClickArea(back)) Home();
            Label(back,Copy.home,15,Pressed(back)?Gold:Fog,true);
        }

        private void DrawPaused()
        {
            PanelArt.Draw("Frame-Pause",R(-180,-220,360,416));
            PanelHeading(-113,Copy.paused);
            MusicButton(At(122,-140,46,46));
            Label(At(0,-81,240,22),Copy.height,12,Fog,true);
            Number(At(0,-47,270,58),_engine.PeakMeters+" m",43,Color.white);
            PanelArt.Draw("Divider",At(0,-14,270,6));
            if(ClickArea(At(0,15,270,46)))
            {
                records.markers=!records.markers;
                Save();
            }
            PanelArt.Draw("Icon-peak",At(-112,15,26,26));
            Label(At(-13,15,156,30),Copy.markers,14,Color.white,true,TextAnchor.MiddleLeft);
            PanelArt.Draw(records.markers?"ToggleOn":"ToggleOff",At(98,15,42,22));
            if(Primary(76,Copy.resume)) ResumeRun();
            var leave=At(0,139,240,46);
            if(ClickArea(leave)) Home();
            Label(leave,Copy.abandon,14,Pressed(leave)?Red:Fog,true);
        }

        private void DrawResults()
        {
            bool won=_engine.State==RunState.StageCleared;
            bool checkpoint=_engine.CheckpointReached && !won;
            bool endless=_engine.Endless && !practice;
            bool next=won && _engine.Level.id<_config.levels.Count;
            int score=_engine.PeakMeters;
            bool passed=goal>0 && score>goal;
            PanelArt.Draw("Frame-Result",R(-180,-275,360,531));
            PanelHeading(-164,practice?Copy.practiceOver:won?Copy.summit:
                friendGoal && passed?Copy.rivalPassed:newBest?Copy.record:InLava?Copy.lava:Copy.complete);
            if(won) DisplayText(At(0,-105,270,90),_engine.ClearRank,54,Gold);
            else Number(At(0,-105,270,86),score+" m",64,Gold);
            if(newBest || won || passed) PanelArt.Draw("Spark",At(-59,-127,25,11));
            string detail=practice?Copy.unranked:!endless && !won?string.Format(Copy.stage,_engine.Level.id):endless && goal>0
                ?string.Format(passed?Copy.ahead:Copy.remaining,passed?score-goal:goal+1-score)
                :string.Format(Copy.streak,_engine.MaxComboInRun);
            Label(At(0,-59,276,27),detail,14,Mint,true);
            PanelArt.Draw("Divider",At(0,-36,270,6));
            if(endless) Stats(-12);
            else
            {
                Label(At(0,-12,260,22),won?Copy.height:Copy.bestStreak,12,Fog,true);
                Number(At(0,13,260,34),won?score+" m":_engine.MaxComboInRun.ToString(),26,Gold);
            }
            if(!practice)
            {
                PanelArt.Draw("Icon-coin",At(-19,55,32,32));
                Number(At(42,55,92,30),_engine.CrystalsCollected.ToString(),20,Gold,TextAnchor.MiddleLeft);
            }
            if(Primary(112,practice?Copy.ranked:next?Copy.next:checkpoint?Copy.checkpoint:Copy.retry,
                       !practice && !next && !checkpoint))
            {
                StartRun(next?_config.levels[_engine.Level.id]:_engine.Level,false,checkpoint);
                return;
            }
            if(endless)
            {
                if(IconButton(-73,177,"Icon-cup",BoardLabel,false)) OpenBoard();
                if(startWeek==Today && score>0)
                    Label(At(0,217,280,24),records.confirmed>=score?Copy.synced:Copy.local,11,Fog);
            }
            else if(IconButton(-73,177,"Icon-peak",practice?Copy.practiceAgain:Copy.restart,false))
                StartRun(_engine.Level,practice);
            if(IconButton(73,177,"Icon-home",Copy.home,false)) Home();
        }
    }
}
