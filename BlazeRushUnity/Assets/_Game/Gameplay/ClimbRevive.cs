using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    public partial class ClimbSession
    {
        private void SkipRevive()
        {
            rewards.Decline();
            page=Page.Results;
        }

        private void AcceptRevive()
        {
            if(page!=Page.Revive || !rewards.Accept())
            {
                if(page==Page.Revive) SkipRevive();
                return;
            }
            // Persist the single debit before resuming input. No course reset,
            // reroll of the weekly route or second award of the first life.
            Save();
            _accumulator=_bannerTimer=_heartbeatCooldown=traversalZoom=0;
            arena.ClearStrike();
            _kaneView.ResetPose();
            ResetNitro();
            displayedFuel=_engine.OverdriveGauge;
            cameraY=_engine.PosU.y+60;
            page=Page.Running;
            RuneFeedback(true);
        }

        private int lastShieldSecond;
        private PanelText shieldLocale;
        private string shieldMessage;

        private string ShieldHint()
        {
            int seconds=Mathf.CeilToInt(_engine.ReviveProtectionSeconds);
            if(lastShieldSecond!=seconds || shieldLocale!=Copy)
            {
                shieldLocale=Copy;
                lastShieldSecond=seconds;
                shieldMessage=string.Format(Copy.reviveShield,seconds);
            }
            return shieldMessage;
        }

        private void DrawRevive()
        {
            PanelArt.Draw("Frame-Pause",R(-180,-220,360,416));
            if(Event.current.type==EventType.Repaint)
            {
                // The timer starts after the lava splash, in the winged crest.
                float left=rewards.SecondsLeft;
                var tint=left>2 ? Mint : Gold;
                Panel(At(0,-175,48,48),new Color32(19,20,38,255),24);
                DrawDial(At(0,-175,49,49),Mathf.CeilToInt(left*100/RunRewards.DecisionSeconds),tint);
                Number(At(0,-175,38,36),Mathf.CeilToInt(left).ToString(),28,Ivory);
                PanelArt.Draw("Heading",At(0,-114,283,12));
                DisplayText(At(0,-114,199,42),Copy.reviveTitle,25,Color.white);
                Number(At(0,-72,270,61),_engine.PeakMeters+" m",41,Gold);
                PanelArt.Draw("Divider",At(0,-39,270,6));
                Panel(At(0,-10,266,35),Ink,12);
                PanelArt.Draw("Icon-coin",At(-113,-10,27,27));
                Label(At(-44,-10,101,26),Copy.coinBalance,13,Fog,true,TextAnchor.MiddleLeft);
                Number(At(64,-10,111,29),records.CoinBalance.ToString(),20,Gold,TextAnchor.MiddleRight);
                Label(At(0,28,280,24),string.Format(Copy.reviveRule,BlazePhysicsEngine.ReviveProtectionDuration),
                    13,Mint,true);
            }

            var pay=At(0,77,284,55);
            bool accept=ClickArea(pay,rewards.Offering && records.CoinBalance>=BlazePhysicsEngine.ReviveCost);
            bool down=Pressed(pay);
            float y=down ? 79 : 77;
            PanelArt.Draw("Button-Primary",At(0,y+1,294,68),down);
            if(Event.current.type==EventType.Repaint)
                DisplayText(At(0,y,233,36),string.Format(Copy.reviveCost,BlazePhysicsEngine.ReviveCost),19,Ink);
            if(accept)
            {
                AcceptRevive();
                return;
            }
            if(Button(At(0,140,184,44),Copy.reviveSkip)) SkipRevive();
        }
    }
}
