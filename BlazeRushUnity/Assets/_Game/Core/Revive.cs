using UnityEngine;

namespace BlazeRush.Core
{
    public partial class BlazePhysicsEngine
    {
        public const int ReviveProtectionDuration = 3;
        const float ReviveRetreatU = 1000; // 100 metres
        int reviveTicks;

        public bool ReviveUsed { get; private set; }
        public bool CanRevive => Endless && !Practicing && !ReviveUsed && !Guarded &&
            State == RunState.FellIntoLava;
        public float ReviveProtectionSeconds => reviveTicks / (float)TicksPerSecond;

        // The shield pierces obstacles but leaves drawing, steering and nitro
        // available. It neither pulls coins nor turns the launch into a rush.
        bool BreaksObstacles => reviveTicks > 0 || IsInvincibleRush || TimedRune == RuneKind.Breaker;

        private void ResumeAfterRevive()
        {
            ReviveUsed = true;
            reviveTicks = ReviveProtectionDuration * TicksPerSecond;
            State = RunState.Playing;
            PrevPosU = PosU;
            CoinBody.Clear();
            RocketStack = TotalPerfectCombo = 0;
            ArmorPierceTimer = JetWingTimer = OverdriveTimer = 0;
            retreatTicks = 0;
            ChaserYU -= ReviveRetreatU;
            LaunchFromLava();
        }

        // A low spring can still be compressing when the feet hit the lava.
        // Discard only that contact. The course, pickups and records stay live.
        void LaunchFromLava()
        {
            WallInward = 0;
            OnCord = false;
            CordLoad = 0;
            contact = default;
            ClearCord();
            chargedTarget = null;
            _requiresCatch = false;
            VelU = Vector2.up * 1250;
        }
    }
}
