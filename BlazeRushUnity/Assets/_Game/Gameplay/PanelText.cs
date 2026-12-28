using System;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    // Each locale supplies its own typefaces and text. No references to panel artwork.
    [Serializable]
    public sealed class PanelText
    {
        public string regularFont, boldFont;
        public string gameTitle, strapline, tagline, best, weekly, start;
        public string challenge, rankings, characters, practice;
        public string kane, fireSwallow, mio, echoBat, saku, moonCrow, dongdong, cloudHopper, selected;
        public string paused, height, markers, resume, abandon;
        public string practiceOver, summit, rivalPassed, record, complete, lava;
        public string unranked, ahead, remaining, streak, ranked, next, checkpoint, retry;
        public string challengeBack, share, synced, local, practiceAgain, restart, invitation, home;
        public string versus, beat, accept, copyFirst, sameCourse, paste, shareWeekly;
        public string boardTitle, week, friends, global, loading, empty, signIn, me, refresh, connect, skip;

        public string invalidInvite, newWeek, expired, passedRival, newBest, wings, nitro, cracked, shattered;
        public string runFirst, copied, unavailable, offline, shareMessage;
        public string stage, rising, swipe, aim, jaws, nitroFull, firstGoal, rival, bestLabel, tie, toBeat, bestStreak;
        public string wallApproach, wallJump;
        public string hammerApproach, hammerHit, hammerBroken;
        public string crystalApproach, crystalHit, crystalBroken;
        public string geyserApproach;
        public string runeGold, runeMagnet, runeGuard, runeThunder, runeBreaker, runeFlame, runeSaved;

        public static string Locale(SystemLanguage language)
        {
            switch (language)
            {
                case SystemLanguage.Chinese:
                case SystemLanguage.ChineseSimplified:
                case SystemLanguage.ChineseTraditional: return "zh-Hans";
                default: return "en";
            }
        }

        public static PanelText Load(string locale)
        {
            var text = JsonUtility.FromJson<PanelText>(Resources.Load<TextAsset>("Locales/en").text);
            if (locale != "en")
            {
                var translation = Resources.Load<TextAsset>("Locales/" + locale);
                if (translation) JsonUtility.FromJsonOverwrite(translation.text, text);
            }
            return text;
        }

        private static PanelText current;
        public static PanelText Current => current ?? (current = Load(Locale(Application.systemLanguage)));
    }

    internal static class HudFonts
    {
        static Font regular, bold, digits;
        internal static Font Get(bool strong)
        {
            if (!regular) regular = Resources.Load<Font>(PanelText.Current.regularFont);
            if (!strong) return regular;
            if (!bold) bold = Resources.Load<Font>(PanelText.Current.boldFont);
            return bold ? bold : regular;
        }

        internal static Font Digits
        {
            get
            {
                if (!digits) digits = Resources.Load<Font>("BlazeDigits");
                return digits ? digits : Get(true);
            }
        }
    }
}
