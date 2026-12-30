using System;
using System.Collections.Generic;
using BlazeRush.Configs;
using UnityEngine;

namespace BlazeRush.Core
{
    public enum RunState
    {
        ReadyToLaunch, // Brief 0.25x slow-mo / ready state on first drop
        Playing,
        DefeatedByChaser,
        StageCleared,
        FellIntoLava
    }

    public enum RunnerActionEvent
    {
        None,
        BounceGood,
        BouncePerfect,
        WallKickLeft,
        WallKickRight,
        JetWingTriggered,
        OverdriveTriggered,
        BrittleRockSmashed,
        BrittleRockBlocked,
        DomeSmashedClear,
        CaughtByChaser,
        CordLoaded,
        LavaImpact,
        CoinsCollected,
        WallRunStarted,
        WallFootstep,
        WallRunEnded,
        RuneTaken,
        GuardBroken,
        HammerWallImpact,
        HammerHit,
        HammerSmashed,
        CrystalPulse,
        CrystalBurst,
        CrystalHit,
        CrystalShattered,
        GeyserWarmup,
        GeyserErupt,
        GeyserLift,
        BoulderWarning,
        BoulderRelease,
        BoulderHit,
        BoulderSmashed,
        BoulderSplash,
        SpiritAppeared,
        SpiritCaught,
        VortexEntered,
        VortexGold,
        VortexReleased
    }

    public class BrittleRockPlate
    {
        public float Y;
        public float GapCenterX; // Narrow safe gap for non-perfect bounces; rest of width is brittle rock
        public float GapHalfWidth;
        public bool IsSmashed, Moving;
        // The shelf is centred at Y. Contact is between the crown of the
        // runner (32u) and the underside of the stone (14u below Y).
        public const float ContactOffset = 46f;
        public bool IsCracked { get; private set; }
        public float ImpactTime { get; private set; } = -1;
        public float ImpactX { get; private set; }
        // The first fracture travels with the stone. Loose chips and the final
        // break impulse still originate at the world position of the latest hit.
        public float CrackOffset { get; private set; }

        public const float RivetDrop = 360f;
        public const float RivetRadius = 14f;
        private float rivetCenter, rivetRise;
        public bool HasRivets => rivetCenter > 0 && !IsSmashed;
        // Derive Y from the shelf so both points follow a world rebase.
        public Vector2 LeftRivet => new Vector2(rivetCenter-56,Y-RivetDrop-rivetRise);
        public Vector2 RightRivet => new Vector2(rivetCenter+56,Y-RivetDrop+rivetRise);

        internal void SetRivets(float center, float rise)
        {
            rivetCenter = center;
            rivetRise = rise;
            // A continuous shelf across the launch path, with no side door to aim for.
            GapHalfWidth = 0;
            GapCenterX = center;
        }

        public void ResetDamage(bool omitted)
        {
            rivetCenter = rivetRise = 0;
            IsSmashed = omitted;
            IsCracked = false;
            ImpactTime = -1;
            ImpactX = 0;
            CrackOffset = 0;
        }

        public void Hit(float x, float time, bool breakThrough)
        {
            if (IsSmashed) return;
            ImpactX = x;
            ImpactTime = time;
            // Fractures stay on the detached chunks through the hit stop and fall.
            if (breakThrough || IsCracked) IsSmashed = true;
            else
            {
                CrackOffset = x - GapCenterX;
                IsCracked = true;
            }
        }
        public int Side;
    }

    public class FlameCrystalItem
    {
        public Vector2 PosU;
        public bool Collected;
    }

    /// <summary>
    /// 120 Hz simulation shared by endless runs and adventure stages.
    /// Matches PRD Section 05 & Unity TDD Section 03 1:1.
    /// </summary>
    public partial class BlazePhysicsEngine
    {
        const int TicksPerSecond = 120;
        public const float FIXED_DT = 1f / TicksPerSecond;
        internal const float AirDrag = .995f;
        public const float RUNNER_RADIUS_U = 14f;

        public readonly PhysicsConstants Consts;
        public LevelConfig Level { get; private set; }

        // Runner kinematic state (in logical units u)
        public Vector2 PrevPosU { get; private set; }
        public Vector2 PosU { get; private set; }
        public Vector2 VelU { get; private set; }

        // Combo, Armor-Pierce, Jet-Wing, Overdrive
        public int RocketStack { get; private set; }          // 0..3 -> triggers Jet-Wing at 3
        public int TotalPerfectCombo { get; private set; }
        public int MaxComboInRun { get; private set; }
        public float ArmorPierceTimer { get; private set; }   // 0.85s after PERFECT
        public float JetWingTimer { get; private set; }       // 1.80s Supernova Jet-Wing
        public float OverdriveTimer { get; private set; }     // 2.50s Active Overdrive
        // A five-coin trail or a broken slab fills 10% outside a rush.
        public const int NitroPerCoin = 2;
        public float OverdriveGauge { get; private set; }     // 0..100
        public int CrystalsCollected { get; private set; }

        // The same rising floor drives the lava in the furnace and the guardian
        // elsewhere. Feet are below the lateral collision radius of the runner.
        public const float LavaFootOffset = 32f;
        public float FloorClearance => PosU.y - (InFurnace ? LavaFootOffset : RUNNER_RADIUS_U) - ChaserYU;

        public float ChaserYU { get; private set; }
        public float ElapsedSec { get; private set; }
        public RunState State { get; private set; }
        public int SmashedDomeLayers { get; private set; }
        public string ClearRank { get; private set; } = "";

        // Active drawn plasma cord & track entities
        public PlasmaCordSegment ActiveCord;
        private BrittleRockPlate chargedTarget;
        public readonly List<BrittleRockPlate> RockPlates = new List<BrittleRockPlate>(16);
        public readonly List<FlameCrystalItem> Crystals = new List<FlameCrystalItem>(128);
        public readonly CoinContact CoinBody = new CoinContact();

        // Events emitted during a 1/120s step for View/Audio/Haptics consumption
        public event Action<RunnerActionEvent, Vector2, int> OnActionEvent;

        public bool IsInvincibleRush => JetWingTimer > 0f || OverdriveTimer > 0f;

        public BlazePhysicsEngine(PhysicsConstants consts)
        {
            Consts = consts ?? new PhysicsConstants();
        }

        public void ResetForLevel(LevelConfig level,int week=0)
        {
            Level = level;
            Endless = level == null;
            Lesson = PracticeLesson.Off;
            WaitingForStroke = false;
            ReviveUsed = false;
            reviveTicks = 0;
            OffsetMeters = PeakMeters = 0;
            CheckpointReached = _requiresCatch = false;
            State = RunState.Playing;
            ElapsedSec = 0f;

            // Start Kane leaping into the shaft at X=180u, Y=260u with initial upward hop
            PosU = new Vector2(180f, ClimbRoute.StartY);
            PrevPosU = PosU;
            VelU = new Vector2(0f, 520f);

            RocketStack = 0;
            TotalPerfectCombo = 0;
            MaxComboInRun = 0;
            ArmorPierceTimer = 0f;
            JetWingTimer = 0f;
            OverdriveTimer = 0f;
            OverdriveGauge = 0f;
            CrystalsCollected = 0;
            CoinBody.Clear();
            SmashedDomeLayers = 0;
            ClearRank = "";

            ChaserYU = -380f;
            ActiveCord = default;
            chargedTarget = null;

            contact = default;
            WallInward = lastWallMeters = 0;
            WallDistance = wallEnd = 0;
            OnCord = false;
            CordLoad = 0;
            Hammer.Reset();
            Crystal.Reset();
            Geyser.Reset();
            Boulder.Reset();
            Echo.Reset(Endless);
            Spirit.Reset(Endless);
            Vortex.Reset(Endless);
            ResetRunes(week);
            BuildTrackEntities(level);
        }

        private void BuildTrackEntities(LevelConfig level)
        {
            RockPlates.Clear();
            Crystals.Clear();
            if (Endless) { StartStream(); return; }
            AdventureGates();

            if (level.brittleRockLayersY != null)
            {
                for (int i = 0; i < level.brittleRockLayersY.Count; i++)
                {
                    float ry = level.brittleRockLayersY[i];
                    // Alternate the side of the safe passage between shelves.
                    GetCorridorBounds(ry, out float l, out float r);
                    float gapX = (i % 2 == 0) ? l + 42 : r - 42;
                    RockPlates.Add(new BrittleRockPlate
                    {
                        Y = ry,
                        GapCenterX = gapX,
                        GapHalfWidth = 38f,
                        IsSmashed = false
                    });
                }
            }

            // Populate deterministic Flame Crystal clusters along the shaft up to targetHeightU
            for (float cy = 550f; cy < level.targetHeightU - 450f; cy += 360f)
            {
                int idx = Mathf.RoundToInt(cy / 360f);
                float cx = 180f + Mathf.Sin(idx * 0.85f) * 92f;
                for (int k = 0; k < CoinsPerTrail; k++)
                {
                    float y=cy+k*38f;
                    GetCorridorBounds(y,out float left,out float right);
                    float x=Mathf.Clamp(cx+12*Mathf.Sin(k*.78f),left+20,right-20);
                    if (IsFork(y)) x=x<200 ? 118 : 264;
                    Crystals.Add(new FlameCrystalItem
                    {
                        PosU = new Vector2(x,y),
                        Collected = false
                    });
                }
            }
        }

        public void GetCorridorBounds(float yU, out float leftX, out float rightX)
        {
            if (Endless) { ClimbRoute.Bounds(yU, out leftX, out rightX); return; }
            float halfW = (Level != null ? Level.minCorridorWidthU : 324f) * 0.5f;
            float center = 180f;

            if (IsFork(yU)) halfW = 152;
            else if (Level.id == 6 || Level.id == 13 || Level.id == 21)
            {
                center += 65f * Mathf.Sin(yU / 450f);
            }
            else if (Level != null && Level.trackArchetype == "FUNNEL_CHOKE")
            {
                float t = Mathf.Clamp01((yU - 3000f) / 5000f);
                halfW = Mathf.Lerp(162f, Level.minCorridorWidthU * 0.5f, t);
            }

            leftX = Mathf.Max(14f, center - halfW);
            rightX = Mathf.Min(346f, center + halfW);
            if (InFurnace) ClimbRoute.ShapeCliffs(yU, ref leftX, ref rightX);
        }

        private BrittleRockPlate MatchRivets(Vector2 a, Vector2 b)
        {
            if (!Endless) return null;
            // Test the finite stroke before trimming its ends. A swipe can overshoot
            // either stud, but an extended line or the angle clamp cannot hit it.
            Vector2 line = b-a;
            float length2 = line.sqrMagnitude;
            bool Touches(Vector2 point)
            {
                float t = Mathf.Clamp01(Vector2.Dot(point-a,line)/length2);
                return (point-(a+line*t)).sqrMagnitude <= BrittleRockPlate.RivetRadius*BrittleRockPlate.RivetRadius;
            }
            foreach (var gate in RockPlates)
            {
                if (!gate.HasRivets || PosU.y <= Mathf.Max(gate.LeftRivet.y,gate.RightRivet.y)) continue;
                if (Touches(gate.LeftRivet) && Touches(gate.RightRivet)) return gate;
            }
            return null;
        }

        public PlasmaCordSegment SetOrUpdateCord(Vector2 rawStartU, Vector2 rawEndU)
        {
            if (OnCord || WallRunning || Vortex.Orbiting || IsInvincibleRush || State != RunState.Playing) return ActiveCord;
            Vector2 p1 = rawStartU;
            Vector2 p2 = rawEndU;
            if (p1.x > p2.x)
            {
                Vector2 tmp = p1;
                p1 = p2;
                p2 = tmp;
            }

            Vector2 delta = p2 - p1;
            float rawLen = delta.magnitude;
            if (rawLen < Consts.minCordLengthU)
            {
                // A fresh tap cannot replace an automatic return.
                if (!Echo.Returning) ClearCord();
                return ActiveCord;
            }

            var target = MatchRivets(p1,p2);
            if (target != null)
            {
                p1 = target.LeftRivet;
                p2 = target.RightRivet;
                delta = p2-p1;
                rawLen = delta.magnitude;
            }

            float maxLen = CordLimit;
            if (rawLen > maxLen)
            {
                Vector2 mid = (p1 + p2) * 0.5f;
                Vector2 dir = delta / rawLen;
                p1 = mid - dir * (maxLen * 0.5f);
                p2 = mid + dir * (maxLen * 0.5f);
                rawLen = maxLen;
            }

            // Clamp tilt angle to [-maxTiltDeg, +maxTiltDeg]; right side lower -> positive tilt -> bounces right
            float dx = Mathf.Max(1f, p2.x - p1.x);
            float dy = p1.y - p2.y; // positive if right end p2.y is lower than left end p1.y
            float tiltDeg = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            if (Mathf.Abs(tiltDeg) > Consts.maxTiltDeg)
            {
                tiltDeg = Mathf.Sign(tiltDeg) * Consts.maxTiltDeg;
                float rad = tiltDeg * Mathf.Deg2Rad;
                Vector2 mid = (p1 + p2) * 0.5f;
                float halfCos = rawLen * 0.5f * Mathf.Cos(rad);
                float halfSin = rawLen * 0.5f * Mathf.Sin(rad);
                p1 = new Vector2(mid.x - halfCos, mid.y + halfSin);
                p2 = new Vector2(mid.x + halfCos, mid.y - halfSin);
            }

            ActiveCord = new PlasmaCordSegment
            {
                IsActive = true,
                RivetGate = target,
                PointA = p1,
                PointB = p2,
                LengthU = rawLen,
                SweetHalfWidthU = Mathf.Clamp(rawLen * Consts.sweetSpotRatio,
                    Consts.sweetSpotMinHalfWidthU, Consts.sweetSpotMaxHalfWidthU),
                TiltDeg = tiltDeg
            };
            if(Endless) Echo.Preview(ActiveCord,PosU.y,OffsetMeters);
            return ActiveCord;
        }

        public bool TryTriggerOverdrive()
        {
            if (!CanBoost)
                return false;

            OverdriveGauge = 0f;
            OverdriveTimer = Consts.overdriveDurationSec;
            _requiresCatch = Endless;
            ClearCord();
            chargedTarget = null;
            VelU = new Vector2(VelU.x * 0.25f, Consts.overdriveSpeedU);
            OnActionEvent?.Invoke(RunnerActionEvent.OverdriveTriggered, PosU, TotalPerfectCombo);
            return true;
        }

        public void StepFixed()
        {
            if (State != RunState.Playing || WaitingForStroke || Lesson == PracticeLesson.Complete) return;

            if (Endless && !Practicing)
            {
                UpdateStream();
                Vortex.Locate(PosU.y,OffsetMeters,ChaserYU,Echo.SecondTime>=0);
                if(runeTicks>0 && --runeTicks==0) TimedRune=RuneKind.None;
            }
            PrevPosU = PosU;
            ElapsedSec += FIXED_DT;

            if (ArmorPierceTimer > 0f) ArmorPierceTimer = Mathf.Max(0f, ArmorPierceTimer - FIXED_DT);

            Vector2 candidatePos = PosU;
            bool beganInRush=IsInvincibleRush;
            if (Vortex.Orbiting)
            {
                StepVortex(ref candidatePos);
            }
            else if (WallRunning)
            {
                StepWall(ref candidatePos);
            }
            else if (OnCord)
            {
                StepCord(FIXED_DT, ref candidatePos);
            }
            else
            {
                // 1. Vertical & horizontal kinematics
                if (JetWingTimer > 0f)
                {
                    JetWingTimer -= FIXED_DT;
                    VelU = new Vector2(VelU.x * 0.90f, Consts.jetWingSupernovaSpeedU);
                    if (JetWingTimer <= 0f)
                    {
                        // Smooth glide buffer exit (600 u/s) per PRD Section 05
                        VelU = new Vector2(VelU.x, 600f);
                    }
                }
                else if (OverdriveTimer > 0f)
                {
                    OverdriveTimer -= FIXED_DT;
                    VelU = new Vector2(VelU.x * 0.90f, Consts.overdriveSpeedU);
                    if (OverdriveTimer <= 0f)
                    {
                        VelU = new Vector2(VelU.x, 620f);
                    }
                }
                else
                {
                    float nextVy = VelU.y - Consts.gravityU * FIXED_DT;
                    if (nextVy < -Consts.terminalFallSpeedU) nextVy = -Consts.terminalFallSpeedU;
                    VelU = new Vector2(VelU.x * AirDrag + WindAt(PosU.y) * FIXED_DT, nextVy);
                }

                candidatePos = PosU + VelU * FIXED_DT;

                // 2. Swept Segment CCD against Active Plasma Cord
                if (!IsInvincibleRush && SweptSegmentCCD.TrySweepCord(
                        PosU, candidatePos, VelU, ActiveCord,
                        out CordHitResult hit))
                {
                    CatchCord(hit, ref candidatePos);
                }

            }

            // 3. Corridor Wall-Kick Parkour Rebound (Never instant out-of-bounds death!)
            GetCorridorBounds(candidatePos.y, out float leftWall, out float rightWall);
            if (IsFork(candidatePos.y))
            {
                if (PosU.x < 200) rightWall = 178;
                else leftWall = 222;
            }
            if (!Practicing) TryEnterWall(ref candidatePos,leftWall,rightWall);
            if (candidatePos.x - RUNNER_RADIUS_U < leftWall)
                ResolveWall(ref candidatePos, leftWall, 1);
            else if (candidatePos.x + RUNNER_RADIUS_U > rightWall)
                ResolveWall(ref candidatePos, rightWall, -1);

            // A charged jump expires at its apex, even if it missed the stone.
            if (VelU.y <= 0) chargedTarget = null;

            // 4. Brittle Rock Layers interaction
            for (int i = 0; i < RockPlates.Count; i++)
            {
                BrittleRockPlate plate = RockPlates[i];
                if (plate.IsSmashed) continue;
                if (plate.Moving) SetGap(plate);

                // Only an upward crossing counts. The first deflection must
                // leave the surface before another launch can remove the shelf.
                float contactY = plate.Y - BrittleRockPlate.ContactOffset;
                if (PosU.y >= contactY || candidatePos.y < contactY) continue;
                float t = (contactY - PosU.y) / (candidatePos.y - PosU.y);
                float hitX = Mathf.Lerp(PosU.x, candidatePos.x, t);
                if (plate.GapHalfWidth > 0 && Mathf.Abs(hitX - plate.GapCenterX) <= plate.GapHalfWidth) continue;

                plate.Hit(hitX, ElapsedSec, BreaksObstacles || plate == chargedTarget);
                chargedTarget = null;
                var impact = new Vector2(hitX,plate.Y - 14);
                if (plate.IsSmashed)
                {
                    CollectCoins(impact,5);
                    OnActionEvent?.Invoke(RunnerActionEvent.BrittleRockSmashed, impact, TotalPerfectCombo);
                }
                else
                {
                    candidatePos = new Vector2(hitX,contactY);
                    VelU = new Vector2(VelU.x * .55f,-260f);
                    RocketStack = 0;
                    TotalPerfectCombo = 0;
                    OnActionEvent?.Invoke(RunnerActionEvent.BrittleRockBlocked, impact, 0);
                    break;
                }
            }

            if(Endless && !Practicing)
            {
                StepHammer(candidatePos);
                StepCrystal(candidatePos);
                StepGeyser(candidatePos);
                StepBoulder(candidatePos);
                if(Vortex.Ready) EnterVortex(candidatePos,beganInRush);
            }
            PosU = candidatePos;
            PeakMeters = Mathf.Max(PeakMeters, ClimbRoute.Meters(PosU.y, OffsetMeters));
            if (!Endless && Level.midCheckpointY > 0 && PosU.y >= Level.midCheckpointY)
                CheckpointReached = true;

            if (Practicing)
            {
                StepEcho();
                CheckPracticeApex();
                return;
            }
            if(Endless)
            {
                StepEcho();
                CheckRunes();
            }
            // 5. A rush or magnet moves nearby coins. Only body contact awards them.
            for (int i = 0; i < Crystals.Count; i++)
            {
                FlameCrystalItem c = Crystals[i];
                if (c.Collected || Mathf.Abs(c.PosU.y - PosU.y) > 160f) continue;
                Vector2 from = c.PosU - PrevPosU;
                PullCoin(c);
                if (CoinBody.Touches(from, c.PosU - PosU, CoinContact.WidthScale(c.PosU.y, ElapsedSec)))
                {
                    c.Collected = true;
                    CollectCoins(c.PosU,1);
                }
            }

            // 6. Check Summit Armored Dome Clear
            if (!Endless && PosU.y >= Level.targetHeightU)
            {
                State = RunState.StageCleared;
                if (IsInvincibleRush)
                {
                    SmashedDomeLayers = Level.domeArmorLayers;
                    ClearRank = "SSS";
                }
                else if (ArmorPierceTimer > 0f)
                {
                    SmashedDomeLayers = Mathf.Max(1, Level.domeArmorLayers - 1);
                    ClearRank = "S";
                }
                else
                {
                    SmashedDomeLayers = 1;
                    ClearRank = "A";
                }
                OnActionEvent?.Invoke(RunnerActionEvent.DomeSmashedClear, PosU, SmashedDomeLayers);
                return;
            }

            // 7. Advance the rising hazard, including the rubber-band floor.
            float chaseSpeed = Endless ? ClimbRoute.ChaseSpeed(PeakMeters) : Level.chaserBaseSpeedU;
            if (!Endless && PosU.y > Level.targetHeightU * 0.75f) chaseSpeed *= 1.12f; // Final 25% frenzy roar
            // Let the shield shock wave push the lava down over 0.45 s.
            if(retreatTicks>0)
            {
                ChaserYU-=600f*retreatTicks/(RetreatSteps*(RetreatSteps+1));
                retreatTicks--;
            }
            else if(Vortex.Orbiting)
                ChaserYU=Mathf.Min(Vortex.SafeLavaY,ChaserYU+chaseSpeed*.20f*FIXED_DT);
            else ChaserYU = Mathf.Max(ChaserYU + chaseSpeed * FIXED_DT, PosU.y - Consts.chaserMaxRubberbandLagU);

            if(Endless && Boulder.Land(ChaserYU))
                OnActionEvent?.Invoke(RunnerActionEvent.BoulderSplash,Boulder.Center,Boulder.Side);
            bool protectedThisTick = reviveTicks > 0;
            if (protectedThisTick) reviveTicks--;
            if (FloorClearance <= 0)
            {
                WallInward = 0;
                // Give a missed catch a fresh arc without spending a new
                // guard or granting a second 100 m retreat.
                if (protectedThisTick)
                {
                    ChaserYU = PosU.y - LavaFootOffset - 1;
                    LaunchFromLava();
                    return;
                }
                if(Guarded) { Rescue(); return; }
                State = InFurnace ? RunState.FellIntoLava : RunState.DefeatedByChaser;
                if (InFurnace) ClearCord();
                OnActionEvent?.Invoke(InFurnace ? RunnerActionEvent.LavaImpact :
                    RunnerActionEvent.CaughtByChaser, PosU, 0);
            }
            else if(Endless) StepSpirit();
        }

        public bool InFurnace => Endless || (Level != null && Level.chapter == 1);

        void KnockBack(int direction)
        {
            if(Echo.Returning) ClearCord();
            else Echo.Cancel();
            RocketStack=TotalPerfectCombo=0;
            ArmorPierceTimer=0;
            chargedTarget=null;
            // A cord already drawn below the runner can still save them.
            if(OnCord)
            {
                OnCord=false;
                CordLoad=0;
                contact=default;
                ClearCord();
            }
            VelU=new Vector2(135*direction,-190);
        }

        private void ResolveWall(ref Vector2 candidate, float edge, int inward)
        {
            candidate.x = edge + inward * RUNNER_RADIUS_U;
            float approach = -VelU.x * inward;
            if (approach <= 0) return;
            if (approach <= 10)
            {
                VelU = new Vector2(0, VelU.y);
                return;
            }

            float lateral = approach * Consts.wallKickRestitution;
            // A gust can press the runner into the same ledge repeatedly.
            // Glancing contacts redirect horizontally without lifting off a waiting cord.
            bool glance = InFurnace && approach < 150;
            float lift = glance ? VelU.y : Mathf.Max(VelU.y, 110);
            if (InFurnace && !glance && !OnCord && !IsInvincibleRush)
            {
                // Turn a deliberate diagonal approach into a second jump. Horizontal
                // energy decays on each crossing so the walls cannot play the run.
                float strength = Mathf.InverseLerp(60, 460, approach);
                lateral = Mathf.Min(230, approach * .82f);
                lift = Mathf.Max(Mathf.Lerp(560, 730, strength),
                    VelU.y + Mathf.Lerp(65, 145, strength));
            }
            VelU = new Vector2(inward * lateral, lift);
            OnActionEvent?.Invoke(inward > 0 ? RunnerActionEvent.WallKickLeft :
                RunnerActionEvent.WallKickRight, candidate, TotalPerfectCombo);
        }

        private void ResolveCordBounce(CordHitResult hit, float incomingX, float remaining, ref Vector2 candidatePos)
        {
            // Consume active cord upon bounce
            PlasmaCordSegment cord = ActiveCord;
            ActiveCord.IsActive = false;
            _requiresCatch = false;

            float kLen = 1.00f + Consts.shortLineMaxBonus * (Consts.defaultMaxCordLengthU - cord.LengthU)
                         / Mathf.Max(1f, Consts.defaultMaxCordLengthU - Consts.minCordLengthU);
            kLen = Mathf.Clamp(kLen, 1.00f, 1.00f + Consts.shortLineMaxBonus);

            float vyOut;
            chargedTarget = cord.RivetGate;
            if (chargedTarget != null)
            {
                // Height scales with speed squared. Keep the existing combo intact
                // without counting a fixed pair of anchors as a perfect catch.
                vyOut = Consts.baseBounceSpeedU * kLen * Mathf.Sqrt(3f);
                OnActionEvent?.Invoke(RunnerActionEvent.BounceGood, hit.HitPointU, 0);
            }
            else if (Echo.Returning)
            {
                // A reflected catch preserves the manual combo. It cannot
                // award a second perfect or trigger an automatic third jump.
                vyOut=Consts.baseBounceSpeedU*kLen;
                OnActionEvent?.Invoke(RunnerActionEvent.BounceGood,hit.HitPointU,0);
            }
            else if (hit.IsPerfect)
            {
                RocketStack = Mathf.Min(RocketStack + 1, 3);
                TotalPerfectCombo++;
                if (TotalPerfectCombo > MaxComboInRun) MaxComboInRun = TotalPerfectCombo;

                ArmorPierceTimer = 0.85f;

                vyOut = Consts.baseBounceSpeedU * Consts.perfectSpeedMultiplier * kLen * (1f + 0.08f * RocketStack);
                OnActionEvent?.Invoke(RunnerActionEvent.BouncePerfect, hit.HitPointU, RocketStack);

                if (RocketStack >= 3)
                {
                    RocketStack = 0;
                    JetWingTimer = Consts.jetWingSupernovaDurationSec;
                    _requiresCatch = Endless;
                    vyOut = Consts.jetWingSupernovaSpeedU;
                    OnActionEvent?.Invoke(RunnerActionEvent.JetWingTriggered, hit.HitPointU, TotalPerfectCombo);
                }
            }
            else
            {
                RocketStack = 0;
                TotalPerfectCombo = 0;
                vyOut = Consts.baseBounceSpeedU * kLen;
                OnActionEvent?.Invoke(RunnerActionEvent.BounceGood, hit.HitPointU, 0);
            }

            if(TimedRune==RuneKind.Flame && chargedTarget==null && !IsInvincibleRush)
                vyOut*=Mathf.Sqrt(1.5f);
            float tiltRad = cord.TiltDeg * Mathf.Deg2Rad;
            float vxOut = 0.35f * incomingX + vyOut * Mathf.Sin(tiltRad) * 0.75f;
            // Double the return's rise (h = vy² / 2g) without adding sideways speed.
            if(Echo.Returning) vyOut*=Mathf.Sqrt(2f);
            if(Echo.Armed && !IsInvincibleRush)
                vxOut=Echo.LimitTravel(hit.HitPointU,vxOut,vyOut,Consts.gravityU);
            VelU = new Vector2(vxOut, vyOut);

            // Release callbacks must see the segment that just launched.
            Echo.Launch(hit.HitPointU,ElapsedSec,IsInvincibleRush,ref ActiveCord);
            if (Practicing) AdvanceLesson();
            candidatePos = hit.HitPointU + VelU * remaining;
        }

        private void CollectCoins(Vector2 position,int count)
        {
            CrystalsCollected += count*(TimedRune==RuneKind.Gold ? 2 : 1);
            // A rush attracts more coins, but cannot pay for the next rush.
            if (!IsInvincibleRush)
                OverdriveGauge = Mathf.Min(100,OverdriveGauge + count*NitroPerCoin*(TimedRune==RuneKind.Thunder ? 2 : 1));
            OnActionEvent?.Invoke(RunnerActionEvent.CoinsCollected,position,count);
        }
    }
}
