using BlazeRush.Core;
using NUnit.Framework;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class CoinMedalTests
    {
        [Test]
        public void FreePreviewSaveDoesNotUnlockAkariOrSpendAutomatically()
        {
            var records=new HeightRecords();
            JsonUtility.FromJsonOverwrite("{\"runner\":4,\"totalCoins\":5000}",records);
            Assert.IsFalse(records.IsRunnerUnlocked(RunnerId.Akari));
            Assert.AreEqual(HeightRecords.DefaultRunner,records.PlayableRunner);
            Assert.AreEqual(5000,records.CoinBalance);
            foreach(var id in new[]{RunnerId.Kane,RunnerId.Mio,RunnerId.Saku,RunnerId.Dongdong})
                Assert.IsTrue(records.IsRunnerUnlocked(id));
        }

        [Test]
        public void AkariUsesAvailableBalanceAndDoesNotConsumeMedalProgress()
        {
            var records=new HeightRecords { runner=RunnerId.Saku };
            records.CollectCoins(14999);
            Assert.IsTrue(records.TrySpendCoins(BlazePhysicsEngine.ReviveCost));
            Assert.IsFalse(records.TryUnlockAkari());
            Assert.AreEqual(4999,records.CoinBalance);
            Assert.AreEqual(RunnerId.Saku,records.PlayableRunner);
            Assert.IsFalse(records.IsRunnerUnlocked(RunnerId.Akari));
            records.CollectCoins(1);
            Assert.IsTrue(records.TryUnlockAkari());
            Assert.AreEqual(0,records.CoinBalance);
            Assert.AreEqual(15000,records.totalCoins);
            Assert.AreEqual(4,records.CoinMedalTier);
            Assert.AreEqual(RunnerId.Akari,records.PlayableRunner);
        }

        [Test]
        public void AkariIsChargedOnceAcrossTapsReloadsAndWeeks()
        {
            var records=new HeightRecords { totalCoins=15000 };
            Assert.IsTrue(records.TryUnlockAkari());
            Assert.IsFalse(records.TryUnlockAkari());
            records.runner=RunnerId.Kane;
            var loaded=new HeightRecords();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(records),loaded);
            loaded.Refresh(20270104);
            Assert.IsTrue(loaded.IsRunnerUnlocked(RunnerId.Akari));
            Assert.IsFalse(loaded.TryUnlockAkari());
            Assert.AreEqual(RunnerId.Kane,loaded.PlayableRunner);
            Assert.AreEqual(10000,loaded.CoinBalance);
            Assert.IsTrue(loaded.TrySpendCoins(BlazePhysicsEngine.ReviveCost));
            loaded.runner=RunnerId.Akari;
            Assert.AreEqual(RunnerId.Akari,loaded.PlayableRunner);
        }

        [TestCase(0,0,0,100)]
        [TestCase(99,0,0,100)]
        [TestCase(100,1,100,500)]
        [TestCase(499,1,100,500)]
        [TestCase(500,2,500,1500)]
        [TestCase(1499,2,500,1500)]
        [TestCase(1500,3,1500,5000)]
        [TestCase(4999,3,1500,5000)]
        [TestCase(5000,4,5000,5000)]
        [TestCase(9000,4,5000,5000)]
        public void CoinTierMatchesDisplayedTarget(int coins,int tier,int previous,int target)
        {
            var records=new HeightRecords();
            records.CollectCoins(coins);
            Assert.AreEqual(coins,records.totalCoins);
            Assert.AreEqual(tier,records.CoinMedalTier);
            Assert.AreEqual(previous,records.CurrentCoinTarget);
            Assert.AreEqual(target,records.NextCoinTarget);
            Assert.AreEqual(Mathf.Min(1,coins/(float)target),records.CoinMedalProgress,.0001f);
        }

        [Test]
        public void LegacySaveStartsAtZeroAndCollectionPersistsAcrossWeeksAndPlayers()
        {
            var records=new HeightRecords();
            JsonUtility.FromJsonOverwrite("{\"best\":812,\"medals\":7}",records);
            Assert.AreEqual(0,records.totalCoins);
            Assert.AreEqual(0,records.CoinBalance);
            records.Refresh(20261228);
            records.CollectCoins(95);
            records.CollectCoins(10);
            records=JsonUtility.FromJson<HeightRecords>(JsonUtility.ToJson(records));
            records.SelectPlayer("A");
            records.SelectPlayer("B");
            records.Refresh(20270104);
            Assert.AreEqual(105,records.totalCoins);
            Assert.AreEqual(105,records.CoinBalance);
            Assert.AreEqual(1,records.CoinMedalTier);
            Assert.AreEqual(812,records.best);
            Assert.AreEqual(7,records.medals);
        }

        [Test]
        public void CollectionDoesNotChangeHeightOrWrapAtTheLimit()
        {
            var records=new HeightRecords();
            records.Record(20261228,20261228,17);
            records.CollectCoins(1500);
            records.CollectCoins(-200);
            Assert.AreEqual(1500,records.totalCoins);
            records.CollectCoins(int.MaxValue);
            Assert.AreEqual(int.MaxValue,records.totalCoins);
            Assert.AreEqual((long)int.MaxValue+1500,records.CoinBalance);
            Assert.AreEqual(HeightRecords.CoinMedalCount,records.CoinMedalTier);
            Assert.AreEqual(17,records.PendingScore);
            Assert.AreEqual(17,records.best);
        }

        [Test]
        public void OldTotalBecomesSpendableOnceAndEmptyBalanceSurvivesReload()
        {
            var records=new HeightRecords();
            JsonUtility.FromJsonOverwrite("{\"totalCoins\":10000,\"best\":812}",records);
            ICoinWallet wallet=records;
            Assert.AreEqual(10000,wallet.CoinBalance);
            Assert.IsFalse(wallet.TrySpendCoins(-10000));
            Assert.IsFalse(wallet.TrySpendCoins(0));
            Assert.IsFalse(wallet.TrySpendCoins(10001));
            Assert.AreEqual(10000,wallet.CoinBalance);
            Assert.IsTrue(wallet.TrySpendCoins(10000));
            Assert.IsFalse(wallet.TrySpendCoins(1));
            records=JsonUtility.FromJson<HeightRecords>(JsonUtility.ToJson(records));
            records.Refresh(20270104);
            records.SelectPlayer("B");
            Assert.AreEqual(0,records.CoinBalance);
            Assert.AreEqual(10000,records.totalCoins);
            Assert.AreEqual(4,records.CoinMedalTier);
            Assert.AreEqual(812,records.best);
            records.CollectCoins(12);
            Assert.AreEqual(12,records.CoinBalance);
            Assert.AreEqual(10012,records.totalCoins);
        }

        [Test]
        public void EarnedAndPurchasedCoinsShareBalanceButOnlyPlayEarnsMedals()
        {
            var records=JsonUtility.FromJson<HeightRecords>("{\"totalCoins\":90}");
            records.CollectCoins(9);
            Assert.AreEqual(99,records.CoinBalance);
            Assert.AreEqual(CoinPurchaseResult.Invalid,records.CreditVerifiedPurchase(null,10000));
            Assert.AreEqual(CoinPurchaseResult.Invalid,records.CreditVerifiedPurchase("  ",10000));
            Assert.AreEqual(CoinPurchaseResult.Invalid,records.CreditVerifiedPurchase("store-1",-1));
            Assert.AreEqual(CoinPurchaseResult.Invalid,records.CreditVerifiedPurchase("store-1",0));
            Assert.AreEqual(CoinPurchaseResult.Credited,records.CreditVerifiedPurchase("store-1",9901));
            Assert.AreEqual(10000,records.CoinBalance);
            Assert.AreEqual(0,records.CoinMedalTier);
            Assert.IsTrue(records.TrySpendCoins(10000));
            var loaded=new HeightRecords();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(records),loaded);
            loaded.Refresh(20270104);
            loaded.SelectPlayer("A");
            Assert.AreEqual(CoinPurchaseResult.AlreadyCredited,loaded.CreditVerifiedPurchase("store-1",9901));
            Assert.AreEqual(CoinPurchaseResult.AlreadyCredited,loaded.CreditVerifiedPurchase(" store-1 ",10000));
            Assert.AreEqual(0,loaded.CoinBalance);
            Assert.AreEqual(CoinPurchaseResult.Credited,loaded.CreditVerifiedPurchase("store-2",10000));
            loaded.CollectCoins(1);
            Assert.AreEqual(10001,loaded.CoinBalance);
            Assert.AreEqual(100,loaded.totalCoins);
            Assert.AreEqual(1,loaded.CoinMedalTier);
        }

        [Test]
        public void FullWalletDefersWholePurchaseAndNeverWraps()
        {
            var records=JsonUtility.FromJson<HeightRecords>(
                "{\"hasCoinBalance\":true,\"coinBalance\":9223372036854775806}");
            Assert.AreEqual(CoinPurchaseResult.BalanceLimit,records.CreditVerifiedPurchase("store-3",20));
            Assert.AreEqual(long.MaxValue-1,records.CoinBalance);
            records.CollectCoins(12);
            Assert.AreEqual(long.MaxValue,records.CoinBalance);
            Assert.IsTrue(records.TrySpendCoins(20));
            Assert.AreEqual(CoinPurchaseResult.Credited,records.CreditVerifiedPurchase("store-3",20));
            Assert.AreEqual(long.MaxValue,records.CoinBalance);
        }
    }
}
