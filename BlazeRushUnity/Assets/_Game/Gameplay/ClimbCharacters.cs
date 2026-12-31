using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    public partial class ClimbSession
    {
        readonly RunnerStrip runnerStrip=new RunnerStrip(RunnerRoster.Count);
        private float CharacterTitleY => Mathf.Max(-266,47-(Bottom-Top)/U*.5f);
        private float CharacterTrayY => Mathf.Min(70,(Bottom-Top)/U*.5f-294);
        private Rect RunnerViewport => At(0,CharacterTrayY+94,RunnerStrip.Width,RunnerStrip.Height);

        private void OpenCharacters()
        {
            runnerStrip.Focus(RunnerRoster.IndexOf(records.runner));
            page=Page.Characters;
        }

        private void ChooseRunner(RunnerId id)
        {
            // A locked character may pose here, but never replace the saved runner.
            _kaneView.SelectRunner(id);
            if(!records.IsRunnerUnlocked(_kaneView.Current) || records.runner==_kaneView.Current) return;
            records.runner=_kaneView.Current;
            Save();
        }

        private void UpdateRunnerStrip(float dt)
        {
            if(U<=0 || !ReadPointer(out Vector2 screen,out _,out bool pressed,out bool held,out bool released))
            {
                runnerStrip.Cancel();
                return;
            }
            var bounds=RunnerViewport;
            var pointer=new Vector2(screen.x,Screen.height-screen.y);
            var point=(pointer-bounds.position)/U;
            if(pressed && bounds.Contains(pointer)) runnerStrip.Begin(point);
            if(!runnerStrip.Tracking) { runnerStrip.Tick(dt); return; }
            if(!held && !released) { runnerStrip.Cancel(); return; }

            int index=runnerStrip.Move(point,dt,released);
            if(index<0) return;
            PlayButtonSound();
            ChooseRunner(RunnerRoster.At(index).Id);
            // A partially visible card is selectable. Reveal it without paging.
            float left=runnerStrip.Left(index);
            runnerStrip.Scroll(left-Mathf.Clamp(left,0,RunnerStrip.Width-RunnerStrip.Card));
        }

        private void RunnerCard(int index)
        {
            var entry=RunnerRoster.At(index);
            float x=runnerStrip.Left(index)+RunnerStrip.Card*.5f;
            bool selected=_kaneView.Current==entry.Id;
            float y=RunnerStrip.Height*.5f+(runnerStrip.Pressed==index ? 1 : 0);
            Rect Part(float dx,float dy,float width,float height) =>
                new Rect((x+dx-width*.5f)*U,(y+dy-height*.5f)*U,width*U,height*U);

            Panel(Part(0,0,RunnerStrip.Card,90),selected?entry.Accent:new Color32(76,87,118,255),10);
            Panel(Part(0,0,RunnerStrip.Card-4,86),selected?Color.Lerp(Ink,entry.Accent,.2f):Tile,8);
            PanelArt.Draw(entry.Portrait,Part(0,-11,60,60));
            Label(Part(0,30,64,22),entry.Labels(Copy).name,15,selected?entry.Accent:Ivory,true);
            if(!records.IsRunnerUnlocked(entry.Id))
            {
                Panel(Part(24,-32,20,20),Ink,10);
                Panel(Part(24,-35,9,10),Gold,5);
                Panel(Part(24,-35,5,6),Ink,3);
                Panel(Part(24,-30,12,8),Gold,2);
                Panel(Part(24,-30,2,4),Ink,1);
                return;
            }
            if(!selected) return;

            var badge=Part(25,-33,17,17);
            Panel(badge,entry.Accent,9);
            Matrix4x4 saved=GUI.matrix;
            GUIUtility.RotateAroundPivot(-45,badge.center);
            Panel(Part(26,-32,9,2),Ink,1);
            Panel(Part(22.5f,-33.75f,2,5.5f),Ink,1);
            GUI.matrix=saved;
        }

        private void DrawRunnerStrip(float y)
        {
            var bounds=RunnerViewport;
            var e=Event.current;
            if(e.type==EventType.ScrollWheel && bounds.Contains(e.mousePosition))
            {
                float amount=Mathf.Abs(e.delta.x)>Mathf.Abs(e.delta.y) ? e.delta.x : e.delta.y;
                runnerStrip.Scroll(amount*12);
                e.Use();
            }
            if(e.type!=EventType.Repaint) return;
            var current=RunnerRoster.At(RunnerRoster.IndexOf(_kaneView.Current));
            var (name,title)=current.Labels(Copy);
            // Measure each localized string so the pair stays centered as a unit.
            float Measure(string text,int size,float maxWidth)
            {
                PrepareLabel(At(0,0,maxWidth,34),text,size,true,TextAnchor.MiddleCenter);
                return Mathf.Min(maxWidth,textStyle.CalcSize(labelContent).x/U+3);
            }
            float a=Measure(name,22,120), b=Measure(title,15,136);
            float split=(a-b)*.5f;
            DisplayText(At(-b*.5f-10,y+24,a,32),name,22,Ivory);
            Panel(At(split,y+24,2,15),current.Accent,1);
            Label(At(a*.5f+10,y+24,b,26),title,15,current.Accent,true);

            GUI.BeginGroup(bounds);
            for(int i=runnerStrip.First;i<runnerStrip.End;i++) RunnerCard(i);
            GUI.EndGroup();
            if(runnerStrip.Limit<=0) return;
            const float track=152;
            float thumb=Mathf.Max(18,track*RunnerStrip.Width/(RunnerStrip.Width+runnerStrip.Limit));
            float t=runnerStrip.Offset/runnerStrip.Limit;
            Panel(At(0,y+151,track,3),Tile,2);
            Panel(At((t-.5f)*(track-thumb),y+151,thumb,3),current.Accent,2);
        }

        private void DrawCharacters()
        {
            PanelArt.Draw("Fade",new Rect(0,0,Screen.width,Screen.height));
            DrawPortrait(true);
            float logo=CharacterTitleY;
            PanelArt.Draw("LogoWings",At(0,logo+5,300,124));
            DisplayText(At(0,logo,198,61),Copy.characters,36,Ivory,true);
            float y=CharacterTrayY;
            PanelArt.Draw("Frame-Home",R(-180,y-52,360,356));
            DrawRunnerStrip(y);
            if(!records.IsRunnerUnlocked(_kaneView.Current))
            {
                if(RunnerOfferButton(0,y+193,284,Copy.shop,true))
                {
                    RestoreRunner();
                    page=Page.Shop;
                    return;
                }
            }
            else if(Primary(y+193,Copy.start)) { StartRun(null,!records.tutorialDone); return; }
            var back=At(0,y+250,220,44);
            if(ClickArea(back)) Home();
            Label(back,Copy.home,15,Pressed(back)?Gold:Fog,true);
        }
    }
}
