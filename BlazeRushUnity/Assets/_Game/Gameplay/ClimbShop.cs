using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    public partial class ClimbSession
    {
        private bool MenuButton(float y)
        {
            var hit=At(140,y,46,46);
            bool open=ClickArea(hit);
            bool down=Pressed(hit);
            if(down) y+=1;
            PanelArt.Draw("Button-Tile",At(140,y,40,40),down);
            if(Event.current.type==EventType.Repaint)
                for(int row=-1;row<=1;row++)
                    Panel(At(140,y+row*6,18,2.5f),Ivory,1);
            return open;
        }

        private void DrawMenu()
        {
            PanelArt.Draw("Frame-Home",R(-180,-175,360,326));
            PanelHeading(-86,Copy.menu);
            DrawShortcuts(-9,withShop:false);
            if(page==Page.Menu && Button(At(0,82,190,47),Copy.home)) Home();
        }

        private void ShopBag(float x,float y,float s)
        {
            Rect Part(float dx,float dy,float w,float h) => At(x+dx*s,y+dy*s,w*s,h*s);
            Panel(Part(0,-5,12,14),Ivory,9);
            Panel(Part(0,-5,8,10),Tile,6);
            Panel(Part(0,4,21,17),new Color32(205,93,14,255),4);
            Panel(Part(0,2,21,16),Gold,4);
            Panel(Part(0,-4,21,4),new Color32(255,228,140,255),2);
            PanelArt.Draw("Icon-coin",Part(0,3,13,13));
        }

        // A heart with a plus distinguishes a paid revival from the free guard rune.
        private void ReviveHeart(float x,float y)
        {
            void Layer(float dy,float size,Color color)
            {
                float r=size*.5f;
                Panel(At(x-r*.72f,y+dy-r*.48f,size,size),color,18);
                Panel(At(x+r*.72f,y+dy-r*.48f,size,size),color,18);
                var box=At(x,y+dy+r*.22f,size,size);
                var saved=GUI.matrix;
                GUIUtility.RotateAroundPivot(45,box.center);
                Panel(box,color,3);
                GUI.matrix=saved;
            }
            Layer(3,29,new Color32(127,30,70,255));
            Layer(0,29,new Color32(255,159,130,255));
            Layer(0,26,new Color32(249,69,86,255));
            Panel(At(x,y-2,19,5),Ivory,2);
            Panel(At(x,y-2,5,19),Ivory,2);
            PanelArt.Draw("Spark",At(x-11,y-18,16,8));
        }

        private (PanelText copy,long balance) shopSummary;
        private string shopAmount,shopProgress,shopRule,unlockProgress,akariLabel;
        private static readonly string RevivePrice=BlazePhysicsEngine.ReviveCost.ToString();
        private static readonly string AkariPrice=HeightRecords.AkariCost.ToString();

        private bool RunnerOfferButton(float x,float y,float width,string title,bool enabled)
        {
            var hit=At(x,y,width,46);
            bool buy=ClickArea(hit,enabled);
            bool down=enabled && Pressed(hit);
            if(down) y+=1;
            PanelArt.Draw(enabled?"Button-Primary":"Button-Secondary",At(x,y,width,50),down);
            // Keep the price and action between the two decorative arrows.
            float content=width*.64f;
            float priceX=x-content*.5f+32;
            Panel(At(priceX,y,64,24),Ink,12);
            PanelArt.Draw("Icon-coin",At(priceX-20,y,23,23));
            Number(At(priceX+10,y,39,24),AkariPrice,15,Gold);
            Label(At(x+33,y,content-66,28),title,15,enabled?Ink:Fog,true);
            return buy;
        }

        private void DrawAkariOffer()
        {
            var entry=RunnerRoster.At(RunnerRoster.IndexOf(RunnerId.Akari));
            bool owned=records.IsRunnerUnlocked(entry.Id);
            bool ready=records.CoinBalance>=HeightRecords.AkariCost;
            const float x=40;
            if(Event.current.type==EventType.Repaint)
            {
                Panel(At(0,-43,284,127),entry.Accent,12);
                Panel(At(0,-43,281,124),Ink,11);
                Panel(At(-98,-43,74,74),Color.Lerp(Ink,entry.Accent,.21f),37);
                PanelArt.Draw(entry.Portrait,At(-98,-43,82,82));
                Label(At(x,-84,182,30),akariLabel,17,Ivory,true);
                string status=owned ? Copy.unlocked : ready ? Copy.unlockForever : unlockProgress;
                Label(At(x,-58,184,22),status,13,owned?Mint:Gold,true);
            }
            if(owned)
            {
                if(records.runner==entry.Id)
                    Label(At(x,-19,184,44),Copy.selected,18,Mint,true);
                else if(Button(At(x,-19,184,46),Copy.equip,true)) ChooseRunner(entry.Id);
            }
            else if(RunnerOfferButton(x,-19,192,Copy.unlock,ready)) UnlockAkari();
        }

        private void UnlockAkari()
        {
            if(!records.TryUnlockAkari()) return;
            Save();
            RestoreRunner();
        }

        private void DrawShop()
        {
            PanelArt.Draw("Frame-Home",R(-180,-300,360,570));
            if(Event.current.type==EventType.Repaint)
            {
                long balance=records.CoinBalance;
                bool ready=balance>=BlazePhysicsEngine.ReviveCost;
                if(shopSummary!=(Copy,balance))
                {
                    shopSummary=(Copy,balance);
                    shopAmount=balance.ToString();
                    akariLabel=Copy.akari+" · "+Copy.goldfishLantern;
                    shopProgress=ready ? Copy.reviveReady :
                        string.Format(Copy.reviveShort,BlazePhysicsEngine.ReviveCost-balance);
                    shopRule=string.Format(Copy.reviveRule,BlazePhysicsEngine.ReviveProtectionDuration);
                    unlockProgress=balance<HeightRecords.AkariCost ?
                        string.Format(Copy.unlockShort,HeightRecords.AkariCost-balance) : null;
                }

                PanelArt.Draw("Button-Tile",At(0,-219,53,55));
                ShopBag(0,-219,1.4f);
                PanelHeading(-168,Copy.shop);
                Label(At(-57,-131,142,25),Copy.coinBalance,14,Fog,true,TextAnchor.MiddleLeft);
                Number(At(71,-131,114,32),shopAmount,22,Gold,TextAnchor.MiddleRight);

                Panel(At(0,98,284,135),Ink,12);
                ReviveHeart(-104,63);
                Label(At(-21,54,103,24),Copy.reviveItem,16,Ivory,true);
                PanelArt.Draw("Icon-coin",At(49,54,22,22));
                Number(At(96,54,70,26),RevivePrice,18,Gold);
                float fill=196*Mathf.Clamp01((float)balance/BlazePhysicsEngine.ReviveCost);
                Panel(At(28,73,196,4),Tile,2);
                if(fill>0) Panel(At(-70+fill*.5f,73,fill,4),ready?Mint:Gold,2);
                Label(At(28,88,204,22),shopProgress,13,ready?Mint:Gold,true);
                Label(At(0,109,262,21),Copy.shopTip,13,Ivory,true);
                Label(At(0,129,262,21),shopRule,12,Fog);
                Label(At(0,148,262,21),Copy.shopSpend,12,Fog);
            }

            DrawAkariOffer();
            if(Button(At(0,201,211,50),Copy.home)) Home();
        }
    }
}
