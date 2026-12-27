using BlazeRush.Configs;
using UnityEngine;

namespace BlazeRush.Core
{
    public partial class BlazePhysicsEngine
    {
        public bool Endless { get; private set; }
        public int PeakMeters { get; private set; }
        public int OffsetMeters { get; private set; }
        public int CordLimit => Endless ? ClimbRoute.CordLimit(PeakMeters) : (int)Level.maxCordLengthU;
        public bool CanBoost => State == RunState.Playing && !OnCord && !IsInvincibleRush &&
            OverdriveGauge >= 100 && !_requiresCatch;
        public bool CheckpointReached { get; private set; }
        private bool _requiresCatch;
        private int _nextCluster, _nextPlate;
        private readonly FlameCrystalItem[] _pickups = new FlameCrystalItem[30];
        private readonly BrittleRockPlate[] _gates = new BrittleRockPlate[4];

        public void ResetEndless() => ResetForLevel(null);

        private void StartStream()
        {
            for (int i = 0; i < _pickups.Length; i++)
                Crystals.Add(_pickups[i] ??= new FlameCrystalItem());
            for (int i = 0; i < _gates.Length; i++)
                RockPlates.Add(_gates[i] ??= new BrittleRockPlate());
            _nextCluster = _nextPlate = 0;
            for (int i = 0; i < _pickups.Length; i += 3) SpawnCluster();
            for (int i = 0; i < _gates.Length; i++) SpawnGate();
        }

        private void SpawnCluster()
        {
            int i = _nextCluster++;
            float y = ClimbRoute.StartY + 300 + i * 400;
            GetCorridorBounds(y, out float l, out float r);
            float x = Mathf.Lerp(l + 28, r - 28, .5f + .45f * Mathf.Sin(i % 20 * Mathf.PI * .3f));
            if (IsFork(y)) x = 264;
            for (int k = 0; k < 3; k++)
            {
                var c = _pickups[(i * 3 + k) % _pickups.Length];
                c.PosU = new Vector2(x, y + k * 56);
                c.Collected = false;
            }
        }

        private void SpawnGate()
        {
            int i = _nextPlate++;
            var p = _gates[i % _gates.Length];
            p.Y = ClimbRoute.StartY + 3500 + 1000 * i;
            p.IsSmashed = IsFork(p.Y) || (i >= 21 && (p.Y - ClimbRoute.StartY) % 8000 >= 6000);
            p.Moving = i >= 5 && i % 2 == 1;
            p.Side = i % 2 == 0 ? -1 : 1;
            p.GapHalfWidth = 46;
            SetGap(p);
        }

        private void SetGap(BrittleRockPlate p)
        {
            GetCorridorBounds(p.Y, out float l, out float r);
            float swing = p.Moving ? Mathf.Sin(ElapsedSec * 2.7f) : p.Side;
            p.GapCenterX = (l + r) * .5f + swing * ((r-l)*.5f - p.GapHalfWidth);
        }

        private void UpdateStream()
        {
            // Keep floats near the origin even for runs lasting hours. A shift spans exactly
            // 20 crystal groups and 8 gates. Leave one full cycle below the active geometry.
            if (PosU.y >= ClimbRoute.StartY + 40000)
            {
                var delta = new Vector2(0, ClimbRoute.CycleU);
                OffsetMeters += 800;
                PrevPosU -= delta;
                PosU -= delta;
                ChaserYU -= delta.y;
                if (OnCord) contact.hit.HitPointU -= delta;
                ActiveCord.PointA -= delta;
                ActiveCord.PointB -= delta;
                foreach (var c in Crystals) c.PosU -= delta;
                foreach (var g in RockPlates) g.Y -= delta.y;
                _nextCluster -= 20;
                _nextPlate -= 8;
            }
            if (_pickups[(_nextCluster * 3) % _pickups.Length].PosU.y < ChaserYU - 250)
                SpawnCluster();
            if (_gates[_nextPlate % _gates.Length].Y < ChaserYU - 150)
                SpawnGate();
        }

        public bool IsFork(float y) => Endless ? ClimbRoute.Fork(y) :
            (Level.id == 18 || Level.id == 24) && y % 8000 >= 2250 && y % 8000 < 3350;

        public float WindAt(float y)
        {
            if (Endless) return ClimbRoute.Wind(y);
            if (Level.windZones != null)
                foreach (var w in Level.windZones)
                    if (y >= w.yStart && y < w.yEnd) return w.vxWind;
            return 0;
        }

        private void AdventureGates()
        {
            if (Level.hazards == null) return;
            foreach (var h in Level.hazards)
            {
                if (IsFork(h.y)) continue;
                var gate = new BrittleRockPlate { Y = h.y, GapHalfWidth = 44,
                    Moving = Level.id >= 4, Side = h.x > 180 ? -1 : 1 };
                SetGap(gate);
                RockPlates.Add(gate);
            }
        }

        public bool RestartCheckpoint()
        {
            if (Endless || !CheckpointReached || State != RunState.DefeatedByChaser) return false;
            ResetForLevel(Level);
            float y = Level.midCheckpointY;
            GetCorridorBounds(y, out float l, out float r);
            PosU = PrevPosU = new Vector2(IsFork(y) ? 112 : (l+r)*.5f, y);
            ChaserYU = y - 780;
            CheckpointReached = true;
            return true;
        }
    }
}
