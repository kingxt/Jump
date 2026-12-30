using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlazeRush.Core
{
    // Gameplay can check and debit a wallet without access to its funding methods.
    public interface ICoinWallet
    {
        long CoinBalance { get; }
        bool TrySpendCoins(int amount);
    }

    public enum CoinPurchaseResult { Invalid, Credited, AlreadyCredited, BalanceLimit }

    public partial class HeightRecords : ICoinWallet
    {
        public const int AkariCost = 5000;
        [SerializeField] private bool akariUnlocked;
        [SerializeField] private bool hasCoinBalance;
        [SerializeField] private long coinBalance;
        [SerializeField] private List<string> creditedPurchases;

        // Older saves contain only totalCoins. After the first mutation a zero
        // balance is meaningful and must survive restarts and course migration.
        public long CoinBalance
        {
            get => Math.Max(0L, hasCoinBalance ? coinBalance : totalCoins);
            private set
            {
                coinBalance = value;
                hasCoinBalance = true;
            }
        }

        public void CollectCoins(int amount)
        {
            if (amount <= 0) return;
            long balance = CoinBalance;
            CoinBalance = balance + Math.Min(long.MaxValue - balance, amount);
            totalCoins = (int)Math.Min(int.MaxValue, (long)Math.Max(0, totalCoins) + amount);
        }

        public bool TrySpendCoins(int amount)
        {
            long balance = CoinBalance;
            if (amount <= 0 || amount > balance) return false;
            CoinBalance = balance - amount;
            return true;
        }

        public bool IsRunnerUnlocked(RunnerId id) => id != RunnerId.Akari || akariUnlocked;

        // A selection saved by the free preview build is not proof of purchase.
        public RunnerId PlayableRunner => IsRunnerUnlocked(runner) ? runner : DefaultRunner;

        public bool TryUnlockAkari()
        {
            if (akariUnlocked || !TrySpendCoins(AkariCost)) return false;
            akariUnlocked = true;
            runner = RunnerId.Akari;
            return true;
        }

        // A future store integration must verify the transaction and resolve the
        // coin pack before calling on the game thread. Save the updated records
        // before acknowledging delivery. This deduplication covers this save only.
        public CoinPurchaseResult CreditVerifiedPurchase(string transactionId, int amount)
        {
            if (string.IsNullOrWhiteSpace(transactionId) || amount <= 0)
                return CoinPurchaseResult.Invalid;
            transactionId = transactionId.Trim();
            if (creditedPurchases != null && creditedPurchases.Contains(transactionId))
                return CoinPurchaseResult.AlreadyCredited;
            long balance = CoinBalance;
            if (long.MaxValue - balance < amount) return CoinPurchaseResult.BalanceLimit;
            creditedPurchases ??= new List<string>();
            creditedPurchases.Add(transactionId);
            CoinBalance = balance + amount;
            return CoinPurchaseResult.Credited;
        }
    }
}
