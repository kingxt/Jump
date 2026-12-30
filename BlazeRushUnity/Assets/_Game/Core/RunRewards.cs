using System;

namespace BlazeRush.Core
{
    public partial class BlazePhysicsEngine
    {
        public const int ReviveCost = 10000;

        // Called synchronously on the game thread. Only an accepted debit can
        // resume the current fall. The simulation owns the one-use flag.
        public bool TryRevive(ICoinWallet wallet)
        {
            if (!CanRevive || wallet == null || !wallet.TrySpendCoins(ReviveCost)) return false;
            ResumeAfterRevive();
            return true;
        }
    }

    // One instance per ranked run. Banking before presenting the offer lets
    // the last pickup count and protects the score if the app closes here.
    public sealed class RunRewards
    {
        public const int DecisionSeconds = 8;
        readonly BlazePhysicsEngine engine;
        readonly HeightRecords records;
        readonly int startWeek;
        int creditedCoins;
        bool settled;

        public bool NewBest { get; private set; }
        public float SecondsLeft { get; private set; }
        public bool Offering => SecondsLeft > 0 && engine.CanRevive;

        public RunRewards(BlazePhysicsEngine engine, HeightRecords records, int startWeek)
        {
            this.engine = engine;
            this.records = records;
            this.startWeek = startWeek;
        }

        public bool SettleFall(int currentWeek)
        {
            if (settled || !engine.Endless || engine.Practicing || engine.State != RunState.FellIntoLava)
                return false;

            settled = true;
            NewBest |= engine.PeakMeters > records.best;
            records.Record(startWeek, currentWeek, engine.PeakMeters);
            // CrystalsCollected includes the whole run, including the first life.
            records.CollectCoins(engine.CrystalsCollected - creditedCoins);
            creditedCoins = engine.CrystalsCollected;
            if (engine.CanRevive && records.CoinBalance >= BlazePhysicsEngine.ReviveCost)
                SecondsLeft = DecisionSeconds;
            return true;
        }

        public void Tick(float seconds)
        {
            if (seconds > 0) SecondsLeft = Math.Max(0, SecondsLeft - seconds);
        }

        public void Decline() => SecondsLeft = 0;

        public bool Accept()
        {
            if (!Offering) return false;
            SecondsLeft = 0;
            if (!engine.TryRevive(records)) return false;
            settled = false;
            return true;
        }
    }
}
