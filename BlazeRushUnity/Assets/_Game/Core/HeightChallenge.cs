using System;
using System.Collections.Generic;

namespace BlazeRush.Core
{
    public static class HeightChallenge
    {
        // App Store Connect identifier. Course revisions share the same weekly board.
        public const string LeaderboardID = "com.jzzz.blazerush.height.v12";

        // Keep opening-day v12 runs made before Game Center's first 09:00 UTC start.
        private static readonly DateTime FirstStartUtc = new DateTime(2026,12,28,9,0,0,DateTimeKind.Utc);
        public static int WeekOf(DateTime utc)
        {
            if (utc >= FirstStartUtc) utc = utc.Subtract(FirstStartUtc.TimeOfDay);
            var monday = utc.Date.AddDays(-(((int)utc.DayOfWeek + 6) % 7));
            return monday.Year * 10000 + monday.Month * 100 + monday.Day;
        }
    }

    // Numeric IDs are persisted. Keep them stable when changing the default.
    public enum RunnerId { Kane = 0, Mio = 1, Saku = 2, Dongdong = 3, Akari = 4 }

    [Serializable]
    public partial class HeightRecords
    {
        public const RunnerId DefaultRunner = RunnerId.Mio;
        public int best, week, weekly, confirmed;
        public string weeklyPlayer;
        [Serializable] public struct SavedScore
        {
            public string player;
            public int meters, confirmed;
        }
        public List<SavedScore> otherPlayers;
        public int opened = 1;
        public int medals;
        public RunnerId runner = DefaultRunner;
        public bool tutorialDone;
        public bool markers = true;

        // Lifetime coins from gameplay determine medals even after a purchase or spend.
        public int totalCoins;
        private static readonly int[] CoinThresholds = { 0, 100, 500, 1500, 5000 };
        public static int CoinMedalCount => CoinThresholds.Length - 1;
        public int CoinMedalTier
        {
            get
            {
                int tier = 0;
                while (tier < CoinMedalCount && totalCoins >= CoinThresholds[tier + 1]) tier++;
                return tier;
            }
        }
        public int CurrentCoinTarget => CoinThresholds[CoinMedalTier];
        public int NextCoinTarget => CoinThresholds[Math.Min(CoinMedalTier + 1, CoinMedalCount)];
        public float CoinMedalProgress => Math.Min(1f, totalCoins / (float)NextCoinTarget);

        public void Refresh(int current)
        {
            if (week == current) return;
            week = current;
            weekly = confirmed = 0;
            otherPlayers = null;
        }

        // A guest best can be claimed once. Keep unsent records for other
        // Game Center accounts on a shared device until the week rolls over.
        public void SelectPlayer(string player)
        {
            player = player ?? "";
            if ((weeklyPlayer ?? "") == player) return;
            if (!string.IsNullOrEmpty(weeklyPlayer))
            {
                if (weekly > 0)
                {
                    otherPlayers ??= new List<SavedScore>();
                    otherPlayers.Add(new SavedScore { player = weeklyPlayer, meters = weekly, confirmed = confirmed });
                }
                weekly = 0;
            }
            weeklyPlayer = player;
            confirmed = 0;
            if (otherPlayers == null) return;
            int index = otherPlayers.FindIndex(s => s.player == player);
            if (index < 0) return;
            weekly = Math.Max(weekly, otherPlayers[index].meters);
            confirmed = otherPlayers[index].confirmed;
            otherPlayers.RemoveAt(index);
        }

        public int PendingScore => weekly > confirmed ? weekly : 0;

        public void ConfirmScore(int submitted, int remote)
        {
            confirmed = Math.Max(confirmed, Math.Max(submitted, remote));
            weekly = Math.Max(weekly, confirmed);
            best = Math.Max(best, weekly);
        }

        public void Record(int startWeek, int now, int meters)
        {
            Refresh(now);
            best = Math.Max(best, meters);
            if (startWeek == now) weekly = Math.Max(weekly, meters);
        }
    }
}
