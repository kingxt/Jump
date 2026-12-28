using System;
using System.Collections.Generic;
using System.Globalization;

namespace BlazeRush.Core
{
    // Local invites never update the leaderboard. Only a finished run can earn a score.
    public readonly struct HeightChallenge
    {
        public readonly int Week;
        public readonly int Meters;
        public bool Active => Meters > 0;
        public HeightChallenge(int week, int meters) { Week = week; Meters = meters; }
        public int ToBeat(int peak) => Math.Max(0, Meters - peak + 1);
        public static int WeekOf(DateTime utc)
        {
            var monday = utc.Date.AddDays(-(((int)utc.DayOfWeek + 6) % 7));
            return monday.Year * 10000 + monday.Month * 100 + monday.Day;
        }
        public string Link => $"blazerush://climb/v{ClimbRoute.Version}/{Week}/{Meters}";
        public static bool TryRead(string input, out HeightChallenge challenge)
        {
            challenge = default;
            if (string.IsNullOrEmpty(input) || input.Length > 1024) return false;
            string prefix = $"blazerush://climb/v{ClimbRoute.Version}/";
            int start = input.IndexOf(prefix, StringComparison.Ordinal);
            if (start < 0) return false;
            var parts = input.Substring(start + prefix.Length).Trim().Split('/');
            if (parts.Length != 2 || parts[0].Length != 8 ||
                !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int week) ||
                !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int meters) ||
                meters < 1 || meters > 100000000) return false;
            challenge = new HeightChallenge(week, meters);
            return true;
        }
    }

    // Numeric IDs are persisted. Keep them stable when changing the default.
    public enum RunnerId { Kane = 0, Mio = 1, Saku = 2, Dongdong = 3 }

    [Serializable]
    public class HeightRecords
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
