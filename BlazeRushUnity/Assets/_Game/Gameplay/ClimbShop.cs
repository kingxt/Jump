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

        private void ExchangeArrow(float y)
        {
            Panel(At(-2,y,30,3),Gold,1);
            var saved=GUI.matrix;
            for(int side=-1;side<=1;side+=2)
            {
                var part=At(10,y+side*4,14,3);
                GUIUtility.RotateAroundPivot(-side*40,part.center);
                Panel(part,Gold,1);
                GUI.matrix=saved;
            }
        }

        private (PanelText copy,long balance) shopSummary;
        private string shopAmount,shopProgress,shopRule;
        private static readonly string RevivePrice=BlazePhysicsEngine.ReviveCost.ToString();

        private void DrawShop()
        {
            PanelArt.Draw("Frame-Home",R(-180,-281,360,533));
            if(Event.current.type==EventType.Repaint)
            {
                long balance=records.CoinBalance;
                bool ready=balance>=BlazePhysicsEngine.ReviveCost;
                if(shopSummary!=(Copy,balance))
                {
                    shopSummary=(Copy,balance);
                    shopAmount=balance.ToString();
                    shopProgress=ready ? Copy.reviveReady :
                        string.Format(Copy.reviveShort,BlazePhysicsEngine.ReviveCost-balance);
                    shopRule=string.Format(Copy.reviveRule,BlazePhysicsEngine.ReviveProtectionDuration);
                }

                PanelArt.Draw("Button-Tile",At(0,-205,58,60));
                ShopBag(0,-205,1.5f);
                PanelHeading(-147,Copy.shop);
                Label(At(-57,-107,142,25),Copy.coinBalance,14,Fog,true,TextAnchor.MiddleLeft);
                Number(At(71,-107,114,32),shopAmount,22,Gold,TextAnchor.MiddleRight);

                Panel(At(0,-7,284,154),Ink,12);
                PanelArt.Draw("Icon-coin",At(-82,-42,61,61));
                PanelArt.Draw("Spark",At(-93,-60,16,8));
                ExchangeArrow(-42);
                ReviveHeart(82,-42);
                Number(At(-82,0,110,30),RevivePrice,22,Gold);
                Label(At(82,0,110,28),Copy.reviveItem,17,Ivory,true);

                float fill=244*Mathf.Clamp01((float)balance/BlazePhysicsEngine.ReviveCost);
                Panel(At(0,26,244,4),Tile,2);
                if(fill>0) Panel(At(-122+fill*.5f,26,fill,4),ready?Mint:Gold,2);
                Label(At(0,48,258,24),shopProgress,13,ready?Mint:Gold,true);

                Label(At(0,94,280,23),Copy.shopTip,14,Ivory,true);
                Label(At(0,117,280,23),shopRule,13,Fog);
                Label(At(0,140,280,23),Copy.shopSpend,13,Fog);
            }

            // This screen is informational. Only the in-run confirmation can debit coins.
            if(Button(At(0,188,211,50),Copy.home)) Home();
        }
    }
}
