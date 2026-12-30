using BlazeRush.Configs;
using BlazeRush.Core;
using NUnit.Framework;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class RevivePhysicsTests
    {
        BlazePhysicsEngine game;
        HeightRecords wallet;

        [SetUp]
        public void Start()
        {
            game = new BlazePhysicsEngine(ConfigLoader.Load().physicsConstants);
            game.ResetEndless();
            wallet = new HeightRecords();
            wallet.CollectCoins(30000);
        }

        void Set(string property, object value) =>
            typeof(BlazePhysicsEngine).GetProperty(property).SetValue(game, value);

        void Miss()
        {
            for (int i=0; i<720 && game.State==RunState.Playing; i++) game.StepFixed();
            Assert.AreEqual(RunState.FellIntoLava, game.State);
        }

        [Test]
        public void OnlyAFallenEndlessRunnerCanRevive()
        {
            Assert.IsFalse(game.TryRevive(wallet));
            game.ResetPractice();
            Assert.IsFalse(game.TryRevive(wallet));
            game.ResetForLevel(ConfigLoader.Load().levels[0]);
            Miss();
            Assert.IsFalse(game.CanRevive || game.TryRevive(wallet));
            Assert.AreEqual(30000, wallet.CoinBalance);
        }

        [Test]
        public void GuardActsFirstAndOnlyANewRunRestoresThePaidRevive()
        {
            Set("Guarded", true);
            for (int i=0; i<480 && game.Guarded; i++) game.StepFixed();
            Assert.AreEqual(RunState.Playing, game.State);
            Assert.AreEqual(1, game.GuardsUsed);
            Assert.IsFalse(game.ReviveUsed || game.TryRevive(wallet));
            Miss();
            Assert.IsTrue(game.CanRevive && game.TryRevive(wallet));
            Assert.AreEqual(1, game.GuardsUsed);
            Assert.IsTrue(game.ReviveUsed);
            Assert.IsFalse(game.TryRevive(wallet));
            Miss();
            Assert.IsFalse(game.CanRevive || game.TryRevive(wallet));
            Assert.AreEqual(20000, wallet.CoinBalance);
            game.ResetEndless();
            Assert.IsFalse(game.ReviveUsed);
            Miss();
            Assert.IsTrue(game.TryRevive(wallet));
            Assert.AreEqual(10000, wallet.CoinBalance);
            game.ResetPractice();
            Assert.AreEqual(0, game.ReviveProtectionSeconds);
            Assert.IsFalse(game.ReviveUsed);
        }

        [Test]
        public void ProtectionCoversExactlyThreeSecondsIncludingTheLastTick()
        {
            Miss();
            float surface = game.ChaserYU;
            Assert.IsTrue(game.TryRevive(wallet));
            Assert.AreEqual(surface-1000, game.ChaserYU, .001f);
            Assert.AreEqual(3, game.ReviveProtectionSeconds);
            for (int i=0; i<359; i++)
            {
                game.StepFixed();
                Assert.AreEqual(RunState.Playing, game.State);
                Assert.Greater(game.FloorClearance, 0);
            }
            Assert.AreEqual(BlazePhysicsEngine.FIXED_DT, game.ReviveProtectionSeconds, .00001f);
            Set("ChaserYU", game.PosU.y);
            game.StepFixed();
            Assert.AreEqual(0, game.ReviveProtectionSeconds);
            Assert.AreEqual(RunState.Playing, game.State);
            Assert.Greater(game.VelU.y, 0);
            Assert.Greater(game.FloorClearance, 0);
            Set("ChaserYU", game.PosU.y);
            game.StepFixed();
            Assert.AreEqual(RunState.FellIntoLava, game.State);
            Assert.AreEqual(20000, wallet.CoinBalance);
        }

        [Test]
        public void DeathOnCompressedCordKeepsProgressAndAllowsANewStroke()
        {
            Set("PeakMeters", 137);
            Set("MaxComboInRun", 4);
            Set("VelU", Vector2.down*600);
            var coin = new FlameCrystalItem { PosU=game.PosU };
            game.Crystals.Add(coin);
            var mid = game.PosU - Vector2.up*2;
            game.SetOrUpdateCord(mid-Vector2.right*60, mid+Vector2.right*60);
            game.StepFixed();
            Assert.IsTrue(game.OnCord && coin.Collected);
            Set("ChaserYU", game.PosU.y);
            game.StepFixed();
            Assert.IsTrue(game.CanRevive);
            float time = game.ElapsedSec;
            var position = game.PosU;
            Assert.IsTrue(game.TryRevive(wallet));
            Assert.AreEqual(position, game.PosU);
            Assert.AreEqual(position, game.PrevPosU);
            Assert.AreEqual(time, game.ElapsedSec);
            Assert.AreEqual(137, game.PeakMeters);
            Assert.AreEqual(4, game.MaxComboInRun);
            Assert.AreEqual(1, game.CrystalsCollected);
            Assert.AreEqual(BlazePhysicsEngine.NitroPerCoin, game.OverdriveGauge);
            Assert.IsTrue(coin.Collected && game.Crystals.Contains(coin));
            Assert.IsFalse(game.IsInvincibleRush || game.ActiveCord.IsActive || game.OnCord);
            Assert.AreEqual(0, game.CordLoad);

            var gate = new BrittleRockPlate { Y=game.PosU.y+120 };
            game.RockPlates.Add(gate);
            for (int i=0; i<150 && game.VelU.y>0; i++) game.StepFixed();
            Assert.IsTrue(gate.IsSmashed);
            mid = game.PosU - Vector2.up*40;
            Assert.IsTrue(game.SetOrUpdateCord(mid-Vector2.right*60, mid+Vector2.right*60).IsActive);
            for (int i=0; i<95 && game.RocketStack==0; i++) game.StepFixed();
            Assert.AreEqual(1, game.RocketStack);
            Assert.Greater(game.ReviveProtectionSeconds, 0);
        }
    }
}
