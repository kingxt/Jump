using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    // Each locale supplies its own typefaces and text. No references to panel artwork.
    [Serializable]
    public sealed class PanelText
    {
        public string regularFont, boldFont;
        public string gameTitle, strapline, tagline, privacy, best, weekly, start;
        public string rankings, characters, practice;
        public string practiceCatch, practiceShort, practiceTilt, practiceEcho, practicePerfect;
        public string totalCoins, coinMedal, nextMedal, coinBalance;
        public string shop, menu, reviveItem, shopTip, shopSpend, reviveReady;
        public string unlockForever, unlock, unlockShort, unlocked, equip;
        public string reviveTitle, reviveCost, reviveRule, reviveSkip, reviveShort, reviveShield, reviveUsed;
        public string kane, fireSwallow, mio, echoBat, saku, moonCrow, dongdong, cloudHopper, akari, goldfishLantern, selected;
        public string paused, height, markers, resume, abandon;
        public string practiceOver, summit, rivalPassed, record, complete, lava;
        public string unranked, ahead, remaining, streak, ranked, next, checkpoint, retry;
        public string synced, local, practiceAgain, restart, home, shareWeekly;
        public string boardTitle, week, friends, global, loading, empty, signIn, me, refresh, connect, skip;

        public string passedRival, newBest, wings, nitro, cracked, shattered;
        public string runFirst, copied, unavailable, offline, shareMessage;
        public string stage, rising, jaws, nitroFull, firstGoal, rival, bestLabel, tie, toBeat, bestStreak;
        public string wallApproach, wallJump;
        public string hammerApproach, hammerHit, hammerBroken;
        public string boulderLeft, boulderRight, boulderHit, boulderBroken;
        public string crystalApproach, crystalHit, crystalBroken;
        public string geyserApproach;
        public string echoApproach, echoActive;
        public string spiritChase, spiritCaught;
        public string vortexApproach, vortexRelease, vortexGold, vortexPerfect;
        public string runeGold, runeMagnet, runeGuard, runeThunder, runeBreaker, runeFlame, runeSaved;

        // Also drives native launcher localizations and editor coverage.
        private static readonly Dictionary<SystemLanguage,string> Languages = new Dictionary<SystemLanguage,string>
        {
            { SystemLanguage.English, "en" },
            { SystemLanguage.ChineseSimplified, "zh-Hans" },
            { SystemLanguage.ChineseTraditional, "zh-Hant" },
            { SystemLanguage.Japanese, "ja" },
            { SystemLanguage.Korean, "ko" },
            { SystemLanguage.Spanish, "es" },
            { SystemLanguage.Portuguese, "pt" },
            { SystemLanguage.French, "fr" },
            { SystemLanguage.German, "de" },
            { SystemLanguage.Italian, "it" },
            { SystemLanguage.Russian, "ru" },
            { SystemLanguage.Turkish, "tr" },
            { SystemLanguage.Indonesian, "id" },
            { SystemLanguage.Vietnamese, "vi" },
            { SystemLanguage.Polish, "pl" },
            { SystemLanguage.Dutch, "nl" }
        };

        public static IEnumerable<string> SupportedLocales => Languages.Values;

        public static string Locale(SystemLanguage language)
        {
            if (language == SystemLanguage.Chinese) return "zh-Hans";
            return Languages.TryGetValue(language, out var locale) ? locale : "en";
        }

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern IntPtr BlazePreferredLanguage();
#endif

        // Native language tags may include a script, region or both.
        public static string LocaleForTag(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return "en";
            var parts = tag.ToLowerInvariant().Split('-', '_');
            if (parts[0] == "zh")
            {
                if (Array.IndexOf(parts,"hant") >= 0) return "zh-Hant";
                if (Array.IndexOf(parts,"hans") >= 0) return "zh-Hans";
                return Array.Exists(parts, p => p == "tw" || p == "hk" || p == "mo") ? "zh-Hant" : "zh-Hans";
            }
            if (parts[0] == "in") return "id";
            return Languages.ContainsValue(parts[0]) ? parts[0] : "en";
        }

        private static string DeviceLocale()
        {
#if UNITY_IOS && !UNITY_EDITOR
            // Match the app-specific language selected by iOS for our .lproj folders.
            string preferred = System.Runtime.InteropServices.Marshal.PtrToStringAnsi(BlazePreferredLanguage());
            return string.IsNullOrEmpty(preferred) ? Locale(Application.systemLanguage) : LocaleForTag(preferred);
#elif UNITY_ANDROID && !UNITY_EDITOR
            using (var javaLocale = new AndroidJavaClass("java.util.Locale"))
            using (var selected = javaLocale.CallStatic<AndroidJavaObject>("getDefault"))
                return LocaleForTag(selected.Call<string>("toLanguageTag"));
#else
            return Locale(Application.systemLanguage);
#endif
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
        private static string currentLocale;

        public static string PrivacyUrl(string locale)
        {
            string suffix = locale == "zh-Hans" || locale == "zh-Hant" ? "-" + locale : "";
            return "https://redonote.com/cinderhop/privacy" + suffix + ".html";
        }

        internal static string CurrentPrivacyUrl => PrivacyUrl(currentLocale);

        internal static void RefreshLocale()
        {
            string locale = DeviceLocale();
            if (current != null && currentLocale == locale) return;
            current = Load(locale);
            currentLocale = locale;
            HudFonts.ResetTextFonts();
        }

        public static PanelText Current
        {
            get
            {
                if (current == null) RefreshLocale();
                return current;
            }
        }
    }

    internal static class HudFonts
    {
        static Font regular, bold, digits;
        internal static void ResetTextFonts() => regular = bold = null;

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
