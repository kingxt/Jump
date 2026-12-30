using BlazeRush.Configs;
using BlazeRush.Core;
using NUnit.Framework;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class RunRewardsTests
    {
        const int Week = 20261228;
        BlazePhysicsEngine engine;
        HeightRecords records;
        RunRewards run;

        [SetUp]
        public void NewRun()
        {
            engine=new BlazePhysicsEngine(ConfigLoader.Load().physicsConstants);
            engine.ResetForLevel(null,Week);
            records=new HeightRecords();
            run=new RunRewards(engine,records,Week);
        }

        void Fall(int coins)
        {
            for(int i=0;i<coins;i++)
                engine.Crystals.Add(new FlameCrystalItem{PosU=engine.PosU});
            for(int i=0;i<1200 && engine.State==RunState.Playing;i++) engine.StepFixed();
            Assert.AreEqual(RunState.FellIntoLava,engine.State);
            Assert.IsTrue(run.SettleFall(Week));
        }

        [Test]
        public void FinalPickupCanPayForRevivalAndOnlyNewCoinsAreBankedAfterIt()
        {
            records.CollectCoins(9999);
            Assert.IsFalse(run.Accept() || run.SettleFall(Week));
            Fall(1);
            Assert.IsTrue(run.Offering);
            Assert.AreEqual(10000,records.CoinBalance);
            Assert.IsTrue(run.NewBest);
            int firstPeak=records.best;
            Assert.IsFalse(run.SettleFall(Week));
            run.Tick(7.9f);
            Assert.IsTrue(run.Accept());
            Assert.IsFalse(run.Offering || run.Accept());
            Assert.AreEqual(0,records.CoinBalance);
            Assert.AreEqual(0,JsonUtility.FromJson<HeightRecords>(JsonUtility.ToJson(records)).CoinBalance);
            Assert.IsFalse(run.SettleFall(Week));
            // The second fall may include regular pickups on the rebound.
            Fall(4);
            Assert.GreaterOrEqual(engine.CrystalsCollected,5);
            Assert.AreEqual(engine.CrystalsCollected-1,records.CoinBalance);
            Assert.AreEqual(9999+engine.CrystalsCollected,records.totalCoins);
            Assert.GreaterOrEqual(records.best,firstPeak);
            Assert.IsTrue(run.NewBest);
            Assert.AreEqual(engine.PeakMeters,records.weekly);
            Assert.IsFalse(run.Offering || run.Accept() || run.SettleFall(Week));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DeclineAndTimeoutCloseWithoutDebitingOrReopening(bool decline)
        {
            records.CollectCoins(30000);
            Fall(2);
            Assert.AreEqual(8,run.SecondsLeft);
            if(decline) run.Decline();
            else run.Tick(8);
            Assert.IsFalse(run.Offering || run.Accept());
            Assert.IsFalse(run.SettleFall(Week) || run.Offering);
            Assert.AreEqual(30002,records.CoinBalance);
            Assert.AreEqual(RunState.FellIntoLava,engine.State);
            Assert.IsFalse(engine.ReviveUsed);
        }

        [Test]
        public void OneCoinShortDoesNotSpendOrHoldUpResults()
        {
            records.CollectCoins(9999);
            Fall(0);
            Assert.IsFalse(run.Offering || run.Accept() || engine.TryRevive(records));
            Assert.IsFalse(engine.ReviveUsed);
            Assert.AreEqual(9999,records.CoinBalance);
        }

        [Test]
        public void BalanceIsCheckedAgainOnConfirmation()
        {
            records.CollectCoins(10000);
            Fall(0);
            Assert.IsTrue(run.Offering);
            records.TrySpendCoins(1);
            Assert.IsFalse(run.Accept());
            Assert.AreEqual(9999,records.CoinBalance);
            Assert.IsFalse(engine.ReviveUsed);
        }

        [Test]
        public void PurchasedCoinsCanFundOnlyOneRevivePerRun()
        {
            Assert.AreEqual(CoinPurchaseResult.Credited,records.CreditVerifiedPurchase("order-1",20000));
            Fall(0);
            Assert.IsTrue(run.Accept());
            Assert.AreEqual(10000,records.CoinBalance);
            Assert.AreEqual(0,records.totalCoins);
            Fall(0);
            Assert.IsFalse(run.Offering || run.Accept());
            Assert.AreEqual(10000+engine.CrystalsCollected,records.CoinBalance);
            Assert.AreEqual(engine.CrystalsCollected,records.totalCoins);
        }
    }
}
