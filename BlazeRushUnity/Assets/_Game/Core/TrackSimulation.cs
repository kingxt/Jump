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
        // Keep the full meter lit while the spring is compressing.
        public bool BoostReady => State == RunState.Playing && !IsInvincibleRush &&
            OverdriveGauge >= 100 && !_requiresCatch;
        public bool CanBoost => BoostReady && !OnCord && !WallRunning && !Vortex.Orbiting;
        public bool CheckpointReached { get; private set; }
        private bool _requiresCatch;
        private const int FirstGateU = 3500, GateSpacingU = 1000;
        private int _nextCluster, _nextPlate;
        private const int TrailSpacingU = 400, CoinSpacingU = 38, RivetClearanceU = 56;
        public const int CoinsPerTrail = 5;
        private readonly FlameCrystalItem[] _pickups = new FlameCrystalItem[10 * CoinsPerTrail];
        private readonly BrittleRockPlate[] _gates = new BrittleRockPlate[4];

        public void ResetEndless() => ResetForLevel(null);

        private void StartStream()
        {
            for (int i = 0; i < _pickups.Length; i++)
                Crystals.Add(_pickups[i] ??= new FlameCrystalItem());
            for (int i = 0; i < _gates.Length; i++)
                RockPlates.Add(_gates[i] ??= new BrittleRockPlate());
            _nextCluster = _nextPlate = 0;
            for (int i = 0; i < _pickups.Length; i += CoinsPerTrail) SpawnCluster();
            for (int i = 0; i < _gates.Length; i++) SpawnGate();
        }

        private void SpawnCluster()
        {
            int i = _nextCluster++;
            int h = 300 + i * TrailSpacingU;
            // Move an existing five-coin line onto the jet. Keep the 538 m
            // rune pocket and the next normal trail clear of the last coin.
            if(LavaGeyser.TryTrail(h,out var jet,out float rise))
            {
                for(int k=0;k<CoinsPerTrail;k++)
                {
                    var coin=_pickups[(i*CoinsPerTrail+k)%_pickups.Length];
                    coin.PosU=jet.At(rise+k*CoinSpacingU);
                    coin.Collected=false;
                }
                return;
            }
            int safeLane=BurstCrystal.SafeLane(h,out bool crossesCrystal);
            int boulderLane=FallingBoulder.SafeLane(h,OffsetMeters);
            if(boulderLane!=0) safeLane=boulderLane;
            int vortexLane=GravityVortex.CoinLane(h/10+OffsetMeters);
            if(vortexLane!=0) safeLane=vortexLane;
            var zone = WallRunZone.At(ClimbRoute.StartY+h);
            // Reposition one existing five-coin trail per face. No extra fuel.
            float entry = ClimbRoute.StartY+h-zone.Start;
            bool alongWall = zone.Inward!=0 && entry>=0 && entry<TrailSpacingU;
            // Keep the lowest crystal clear of the fracture and the stone lip.
            if (h >= FirstGateU && (h-FirstGateU) % GateSpacingU == 0) h += 40;
            // Keep the last coin of a trail below the two sockets and their guide.
            float trailY = ClimbRoute.StartY+h;
            // End the approach trail below the swing, without changing its value.
            if(boulderLane==0 && h>=RockHammer.FirstU-100 && (h+100-RockHammer.FirstU)%ClimbRoute.CycleU==0)
                trailY-=130;
            // Centre the safe trail on the crystal and keep it below the next rivets.
            if(crossesCrystal)
                trailY-=100+(CoinsPerTrail-1)*CoinSpacingU*.5f;
            else if (IsRivetShelf(h+TrailSpacingU))
                trailY += TrailSpacingU - BrittleRockPlate.RivetDrop - RivetClearanceU - (CoinsPerTrail-1)*CoinSpacingU;
            // An arc of five coins leads the eye up the lane. Use the local
            // bounds at each height so a bend never buries a coin in rock.
            float lane=Mathf.Sin(i%20 * Mathf.PI * .3f) * (i<4 ? .25f : .82f);
            for (int k=0;k<CoinsPerTrail;k++)
            {
                var c = _pickups[(i*CoinsPerTrail+k) % _pickups.Length];
                float y = trailY+k*CoinSpacingU;
                if (alongWall) y = Mathf.Lerp(zone.Start+280,zone.End-80,k/(float)(CoinsPerTrail-1));
                GetCorridorBounds(y,out float l,out float r);
                float bend = 13*Mathf.Sin(k*Mathf.PI/(CoinsPerTrail-1)) * (i%2==0 ? 1 : -1);
                float x = (l+r)*.5f + lane*((r-l)*.5f-30) + bend;
                if(safeLane!=0) x=Mathf.Lerp(l,r,.5f+.3f*safeLane)+bend*.3f;
                if (IsFork(y)) x=ClimbRoute.CoinLane(ClimbRoute.Meters(y,OffsetMeters))>0 ? 264 : 118;
                else if(h>=16000 && h%ClimbRoute.CycleU==1900)
                {
                    // A string visible before the divider points to the reward.
                    int side=ClimbRoute.CoinLane(OffsetMeters+h/10);
                    x=Mathf.Lerp(l,r,.5f+side*(.10f+.045f*k));
                }
                if (alongWall) x=zone.Lane(l,r);
                else if(zone.Contains(y))
                {
                    // Keep the regular route distinct from the five wall coins.
                    float laneX=zone.Lane(l,r);
                    x=laneX+zone.Inward*Mathf.Max((x-laneX)*zone.Inward,65);
                }
                c.PosU = new Vector2(Mathf.Clamp(x,l+20,r-20),y);
                c.Collected = false;
            }
        }

        private bool OmitShelf(int height)
        {
            float y=ClimbRoute.StartY+height;
            // Give the magnet, vortex exit and first wind reversal room.
            // Also leave a clear approach to each hammer without rivets.
            return height==6500 || height==9500 || height==16500 || height==17500 ||
                height==FallingBoulder.FirstU || LavaGeyser.ReplacesGate(height) ||
                IsFork(y) || WallRunZone.At(y).Contains(y) ||
                (height>=RockHammer.FirstU-500 && (height+500-RockHammer.FirstU)%ClimbRoute.CycleU==0) ||
                (height >= 24000 && height % ClimbRoute.CycleU >= 6000);
        }

        private bool IsRivetShelf(int height)
        {
            return height >= FirstGateU && (height-FirstGateU) % (2*GateSpacingU) == 0 &&
                !OmitShelf(height) && !IsFork(ClimbRoute.StartY+height-BrittleRockPlate.RivetDrop);
        }

        private void SpawnGate()
        {
            int i = _nextPlate++;
            var p = _gates[i % _gates.Length];
            int height = FirstGateU + GateSpacingU * i;
            p.Y = ClimbRoute.StartY + height;
            p.ResetDamage(OmitShelf(height));
            p.Moving = (i >= 5 && i % 2 == 1) || (height>=16000 && height%ClimbRoute.CycleU==3500);
            p.Side = i % 2 == 0 ? -1 : 1;
            // Every other shelf is stationary. Skip omitted shelves and forks where
            // the divider would sit between the anchors. Eight shelves per rebase.
            if (IsRivetShelf(height))
            {
                GetCorridorBounds(p.Y-BrittleRockPlate.RivetDrop, out float l, out float r);
                p.SetRivets((l+r)*.5f, i == 0 ? 0 : (i % 4 == 2 ? 4 : -4));
            }
            else
            {
                p.GapHalfWidth = 46;
                SetGap(p);
            }
        }

        private void SetGap(BrittleRockPlate p)
        {
            GetCorridorBounds(p.Y, out float l, out float r);
            float swing = p.Moving ? Mathf.Sin(ElapsedSec * 2.7f) : p.Side;
            p.GapCenterX = (l + r) * .5f + swing * ((r-l)*.5f - p.GapHalfWidth);
        }

        private void UpdateStream()
        {
            // Leave a terrain cycle below the runner in the repeating section.
            if (PosU.y >= ClimbRoute.StartY + 32000 + ClimbRoute.RebaseU)
            {
                var delta = new Vector2(0, ClimbRoute.RebaseU);
                OffsetMeters += ClimbRoute.RebaseU / 10;
                PrevPosU -= delta;
                PosU -= delta;
                ChaserYU -= delta.y;
                RuneBurstPosition -= delta;
                Boulder.Rebase(delta);
                Echo.Rebase(delta);
                Spirit.Rebase(delta);
                Vortex.Rebase(delta);
                if (OnCord) contact.hit.HitPointU -= delta;
                ActiveCord.PointA -= delta;
                ActiveCord.PointB -= delta;
                foreach (var c in Crystals) c.PosU -= delta;
                foreach (var g in RockPlates) g.Y -= delta.y;
                _nextCluster -= ClimbRoute.RebaseU / TrailSpacingU;
                _nextPlate -= ClimbRoute.RebaseU / GateSpacingU;
            }
            if (_pickups[(_nextCluster * CoinsPerTrail) % _pickups.Length].PosU.y < ChaserYU - 250)
                SpawnCluster();
            if (_gates[_nextPlate % _gates.Length].Y < ChaserYU - 150)
                SpawnGate();
        }

        public bool IsFork(float y) => Endless ? ClimbRoute.Fork(y) :
            (Level.id == 18 || Level.id == 24) && y % 8000 >= 2250 && y % 8000 < 3350;

        public float WindAt(float y)
        {
            if (Endless) return ClimbRoute.Wind(y,OffsetMeters);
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
            if (Endless || !CheckpointReached ||
                (State != RunState.DefeatedByChaser && State != RunState.FellIntoLava)) return false;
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
