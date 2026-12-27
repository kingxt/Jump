#if UNITY_EDITOR
using BlazeRush.Configs;
using BlazeRush.Core;
using NUnit.Framework;
using UnityEngine;

namespace BlazeRush.Tests
{
    public class Phase1PhysicsVerificationTests
    {
        [Test]
        public void Level01_ShortLineThreePerfects_TriggersJetWingAndSmashesRock()
        {
            var root = ConfigLoader.CreateFallbackPhase1Config();
            var engine = new BlazePhysicsEngine(root.physicsConstants);
            engine.ResetForLevel(root.levels[0]);

            bool jetWingFired = false;
            engine.OnActionEvent += (evt, pos, param) =>
            {
                if (evt == RunnerActionEvent.JetWingTriggered) jetWingFired = true;
            };

            // Simulate until 3 center hits occur by placing a 60u horizontal cord right below Kane whenever falling
            for (int step = 0; step < 120 * 15 && (!jetWingFired || engine.PosU.y <= 4500f); step++)
            {
                if (engine.VelU.y < -150f && !engine.ActiveCord.IsActive && !engine.IsInvincibleRush)
                {
                    float yCord = engine.PosU.y - 18f;
                    engine.SetOrUpdateCord(new Vector2(engine.PosU.x - 30f, yCord), new Vector2(engine.PosU.x + 30f, yCord));
                }
                engine.StepFixed();
            }

            Assert.IsTrue(jetWingFired, "3 consecutive PERFECT hits on a short 60u cord must trigger Jet-Wing Supernova!");
            Assert.Greater(engine.PosU.y, 4500f, "Kane should easily climb past the first brittle rock layer!");
        }
    }
}
#endif
