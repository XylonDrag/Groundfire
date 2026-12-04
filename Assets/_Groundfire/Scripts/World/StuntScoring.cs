using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// 2026-12-02 (build #29 — Jesse): Crash Drive 2 stunt scoring,
    /// copied from the CD2 data (~/workspace/crashdrive2/stunt_mechanics.md
    /// — every number below is CONFIRMED from the disassembly unless
    /// marked as a Groundfire judgment call). Everything runs OFFLINE:
    /// all points are computed locally, cash pays into the save's
    /// credits, bests/gaps persist in PlayerPrefs (CD2's own split).
    ///
    /// TRICKS (§1.1 — UpdateTrickInfo):
    ///   Spin       (int)(amount + 0.25) x 100   amount = yaw rotations
    ///   Frontflip  (int)(amount + 0.5)  x 500   amount = pitch rotations
    ///   Backflip   (int)(amount + 0.5)  x 500   (forward = frontflip)
    ///   Airtime    (int)(amount x 100)          amount = seconds, only
    ///                                            if > 1.0 s
    ///   Drift      (int)amount                  amount = metres while
    ///                                            skidding, only if > 50 m
    ///   Gap        (int)amount verbatim         the trigger's gapPoints
    ///   Clean land flat 500, only if the combo already has points
    ///   Reverse    flat 250, only if the combo already has points
    ///
    /// COMBO / SEQUENCE / BANKING (§2):
    ///   A combo opens on the first trick of any kind and closes on
    ///   landing (or when a skid ends). The sequence is all combos
    ///   since the last bank. On combo end the multiplier grows by
    ///   combo.score x 0.001, capped at 5.0. After 3 s with no scored
    ///   trick the sequence BANKS: banked = (int)multiplier x
    ///   sequence.score (the multiplier is TRUNCATED to a whole
    ///   number before multiplying — CD2's own arithmetic, kept
    ///   faithfully: 2.4x banks at 2x), cash = banked / 50. After
    ///   4 s idle (3 + 1 grace) the multiplier decays -0.15/s,
    ///   floored at 1.0. NOTHING is ever lost on a bad landing — a
    ///   bad landing only fails to award the +500 Clean Landing
    ///   bonus (and ends the combo).
    ///
    /// JUDGMENT CALLS (where the spec's letter cannot be followed):
    ///   1. FLIPS — the INTENDED behaviour (§3.2): pitch forward
    ///      accumulates Frontflip, pitch backward accumulates
    ///      Backflip, 500 per full rotation. Shipped CD2 misroutes
    ///      both into Spin/Airtime (dead code — no caller ever passes
    ///      Frontflip/Backflip). Jesse was told; this is the fix.
    ///   2. SPIN/FLIP AMOUNTS are total rotation / 360 (full
    ///      rotations), per §1.1's own notes (one spin = 100, one
    ///      flip = 500). §3.1's per-tick expressions (/180 for spin,
    ///      /360 for pitch) do not reconcile with those notes and
    ///      are not followed literally.
    ///   3. DRIFT COMBO — §2.1 says EndCombo fires "when grounded +
    ///      skidding", taken literally that ends the combo one tick
    ///      after it starts and no drift could ever accumulate past
    ///      ~1 m (contradicting the DRIFT_500M achievement and the
    ///      total-drift stat). Implemented as: the drift combo stays
    ///      open while skidding and ends when the skid ends.
    ///   4. COMBO OPEN — the spec only opens combos on a skid or a
    ///      gap, which would make a pure jump score nothing. A combo
    ///      opens on the first trick of ANY kind (air, skid, gap,
    ///      reverse), so jumps score.
    ///   5. GAPS (build #103 — the real LVL1 gaps, from the level3
    ///      manifest: 7 named + 3 loop = 10 total). The 7 gap_corona
    ///      markers in the stunt area are the named jump gaps, with
    ///      names/points/radii verbatim from the manifest (the trigger
    ///      sphere radius is the Gap GO's scale x 0.5): GAP_DIZZY 1000
    ///      r 13.178, GAP_THEDROP 2500 r 12.825, GAP_WALLRIDER 1500
    ///      r 15.963, GAP_SKY 1500 r 15.963, GAP_TRAINHOP 2000
    ///      r 13.178, GAP_SIGHTSEEING 2500 r 19.262, GAP_TRAIN 1500
    ///      r 10.0. All can_trigger_on_ground: false — airborne only.
    ///      The three big_looping loops each carry a GAP_LOOP 250
    ///      trigger at the top (15 s per-loop cooldown, §4.1). 2 s
    ///      global gap cooldown (§4.3). The #28 invented gaps
    ///      (GAP_LEAPOFFAITH, GAP_CROSSTHERIVER) are GONE — they were
    ///      never in Level One (LEAPOFFAITH and CROSSTHERIVER are
    ///      LVL3 Forest gaps).
    ///   6. CLEAN LANDING (§3.6, thresholds CONFIRMED, vector mapping
    ///      PARTIAL): speed > 10 m/s, tilt from upright <= 25 deg (or
    ///      within 35 deg of fully inverted), yaw misalignment <= 35
    ///      deg, vertical-velocity share <= 0.45.
    ///
    /// COURSE RUNS: a course run (StuntCourses) records the realtime
    /// score at start; the run score is realtime-now minus baseline
    /// (CD2's GetRealtimeScore, §2.3). The timer/target live in
    /// StuntCourses; this class only banks and reports the score.
    /// </summary>
    public class StuntScoring : MonoBehaviour
    {
        public static StuntScoring Instance { get; private set; }

        public static void Ensure()
        {
            if (Instance != null)
            {
                return;
            }
            GameObject go = new GameObject("StuntScoring");
            Instance = go.AddComponent<StuntScoring>();
        }

        // CD2 VehicleStunting .ctor defaults (CONFIRMED, §2 table).
        private const float MultiplierPerPoint = 0.001f;
        private const float MaxMultiplier = 5f;
        private const float MultiplierDecayPerSec = 0.15f;
        private const float SequenceIdleBankSeconds = 3f;
        private const float MultiplierDecayGraceSeconds = 1f;
        private const float MinAirtimeSeconds = 1f;
        private const float MinDriftMetres = 50f;
        private const float SkidStartSideSpeed = 15f;
        private const float SkidStopSideSpeed = 5f;
        private const int CleanLandingPoints = 500;
        private const int ReversePoints = 250;
        private const float GapGlobalCooldownSeconds = 2f;
        private const float LoopGapCooldownSeconds = 15f;
        private const int CashDivisor = 50;
        private const float MinBankToast = 500f;

        // Clean-landing thresholds (CONFIRMED, §3.6).
        private const float MinCleanLandingSpeed = 10f;
        private const float MaxCleanLandingTiltDeg = 25f;
        private const float MaxCleanLandingInvertedDeg = 35f;
        private const float MaxCleanLandingYawDeg = 35f;
        private const float MaxCleanLandingVerticalShare = 0.45f;

        // Airborne detection: higher than the driving surface under
        // the vehicle (y-aware, so a deck overhead does not count).
        private const float AirborneHeightEpsilon = 2f;
        // A position jump bigger than this in one frame is a teleport
        // (gate / course start / respawn), not driving — no tricks,
        // no transitions, just re-sync.
        private const float TeleportDistance = 200f;

        // PlayerPrefs keys (CD2 keeps these local too, §4.4 / §8.2).
        private const string PrefsTotalScore = "Groundfire.StuntTotalScore";
        private const string PrefsBestCombo = "Groundfire.StuntBestCombo";
        private const string PrefsTotalDrift = "Groundfire.StuntTotalDrift";
        private const string PrefsGapHitPrefix = "Groundfire.StuntGapHit_";

        private enum TrickType
        {
            Spin,
            Frontflip,
            Backflip,
            Airtime,
            Drift,
            Gap,
            Cleanlanding,
            Reverse,
        }

        private class Trick
        {
            public TrickType Type;
            public float Amount;
            public string Label;
        }

        private class Combo
        {
            public List<Trick> Tricks = new List<Trick>();
            public int Score;
        }

        // --- named gap triggers (plan coords, from StuntPlacements) ---
        private struct NamedGapDef
        {
            public float PlanX, PlanZ;
            public string Name;
            public int Points;
            public float Radius; // trigger sphere radius, metres (manifest)
        }

        // The 7 real LVL1 named gaps (level3 manifest, verbatim — names,
        // points, radii, and the corona plan positions, which match the
        // gap positions to 0.01 m). All airborne-only.
        private static readonly NamedGapDef[] NamedGaps = new NamedGapDef[]
        {
            new NamedGapDef { PlanX = 434.15f, PlanZ = 1007.42f, Name = "GAP_DIZZY", Points = 1000, Radius = 13.178f },
            new NamedGapDef { PlanX = 1114.63f, PlanZ = 858.06f, Name = "GAP_THEDROP", Points = 2500, Radius = 12.825f },
            new NamedGapDef { PlanX = 592.35f, PlanZ = 178.94f, Name = "GAP_WALLRIDER", Points = 1500, Radius = 15.963f },
            new NamedGapDef { PlanX = 829.76f, PlanZ = 836.69f, Name = "GAP_SKY", Points = 1500, Radius = 15.963f },
            new NamedGapDef { PlanX = 359.94f, PlanZ = 1131.83f, Name = "GAP_TRAINHOP", Points = 2000, Radius = 13.178f },
            new NamedGapDef { PlanX = 973.23f, PlanZ = 536.76f, Name = "GAP_SIGHTSEEING", Points = 2500, Radius = 19.262f },
            new NamedGapDef { PlanX = 661.29f, PlanZ = 845.55f, Name = "GAP_TRAIN", Points = 1500, Radius = 10.0f },
        };

        private struct NamedGapRuntime
        {
            public Vector3 Centre;
            public string Name;
            public int Points;
            public float Radius; // per-gap trigger radius (manifest)
            public bool Inside;
        }

        // --- state ---
        private bool isStunting;
        private Combo currentCombo;
        private readonly List<Combo> sequenceCombos = new List<Combo>();
        private int sequenceScore;
        private float trickMultiplier = 1f;
        private float trickResetTime;
        private float lastGapTime = -1f;
        private int totalScore;
        private int bestCombo;
        private float totalDrift;

        private NamedGapRuntime[] namedGapRuns;
        private float[] loopGapLastHit;

        // --- per-frame tracking ---
        private Vector3 prevPos;
        private bool prevPosValid;
        private bool wasAirborne;
        private bool skidding;

        // --- course run ---
        private bool courseRunActive;
        private int courseRunTarget;
        private int courseRunBaseline;

        // --- HUD ---
        private Text comboText;
        private Text scoreText;
        private Text gapsText;
        private string lastComboString;
        private string lastScoreString;
        private string lastGapsString;

        public int TotalScore { get { return totalScore; } }
        public int BestCombo { get { return bestCombo; } }
        public float Multiplier { get { return trickMultiplier; } }
        public int SequenceScore { get { return sequenceScore; } }
        public bool CourseRunActive { get { return courseRunActive; } }
        public int CourseRunTarget { get { return courseRunTarget; } }

        /// <summary>CD2 GetRealtimeScore (§2.3): banked total plus the
        /// open sequence at the (truncated) multiplier.</summary>
        public int GetRealtimeScore()
        {
            return totalScore + (int)trickMultiplier * sequenceScore;
        }

        /// <summary>Live course-run score: realtime now minus the
        /// baseline recorded at run start (§8.3 shape).</summary>
        public int CourseRunScore
        {
            get { return courseRunActive ? GetRealtimeScore() - courseRunBaseline : 0; }
        }

        /// <summary>Build #103: the 7 named gap centres in world
        /// (x, z) for stunt NPCs — a ground NPC whose course takes
        /// it near a gap steers for the gap's ground position at
        /// speed (NpcAI.UpdateStuntCourse). The gaps themselves
        /// stay airborne-only and unscored for NPCs (see the
        /// header): the trigger spheres sit 57–209 m up, no ground
        /// vehicle can reach them. A fresh array each call, so
        /// callers may cache it.</summary>
        public static Vector2[] NamedGapCentresWorld()
        {
            Vector2[] centres = new Vector2[NamedGaps.Length];
            for (int i = 0; i < NamedGaps.Length; i++)
            {
                centres[i] = new Vector2(
                    StuntArea.WorldX(NamedGaps[i].PlanX),
                    StuntArea.WorldZ(NamedGaps[i].PlanZ));
            }
            return centres;
        }

        public int TotalGaps
        {
            get { return (namedGapRuns != null ? namedGapRuns.Length : 0) + StuntArea.LoopCount; }
        }

        public int GapsHit
        {
            get
            {
                int hit = 0;
                if (namedGapRuns != null)
                {
                    for (int i = 0; i < namedGapRuns.Length; i++)
                    {
                        if (PlayerPrefs.GetInt(PrefsGapHitPrefix + namedGapRuns[i].Name, 0) == 1)
                        {
                            hit++;
                        }
                    }
                }
                for (int i = 0; i < StuntArea.LoopCount; i++)
                {
                    if (PlayerPrefs.GetInt(PrefsGapHitPrefix + "GAP_LOOP_" + i, 0) == 1)
                    {
                        hit++;
                    }
                }
                return hit;
            }
        }

        private void Awake()
        {
            Instance = this;
            totalScore = PlayerPrefs.GetInt(PrefsTotalScore, 0);
            bestCombo = PlayerPrefs.GetInt(PrefsBestCombo, 0);
            totalDrift = PlayerPrefs.GetFloat(PrefsTotalDrift, 0f);
            BuildGapTriggers();
            BuildUI();
        }

        private void BuildGapTriggers()
        {
            // Named gaps: match the gap_corona placements in the
            // stunt area to the table above by plan coordinates. A
            // corona with no table entry is skipped (warned), never
            // given invented points.
            var runs = new List<NamedGapRuntime>();
            if (StuntPlacements.All != null)
            {
                foreach (StuntPlacement p in StuntPlacements.All)
                {
                    if (p.Type != "gap_corona")
                    {
                        continue;
                    }
                    bool matched = false;
                    for (int i = 0; i < NamedGaps.Length; i++)
                    {
                        if (Mathf.Abs(p.X - NamedGaps[i].PlanX) < 1f
                            && Mathf.Abs(p.Z - NamedGaps[i].PlanZ) < 1f)
                        {
                            runs.Add(new NamedGapRuntime
                            {
                                Centre = new Vector3(
                                    StuntArea.WorldX(p.X), StuntArea.WorldY(p.Y),
                                    StuntArea.WorldZ(p.Z)),
                                Name = NamedGaps[i].Name,
                                Points = NamedGaps[i].Points,
                                Radius = NamedGaps[i].Radius,
                                Inside = false,
                            });
                            matched = true;
                            break;
                        }
                    }
                    if (!matched)
                    {
                        Debug.LogWarning("[StuntScoring] gap_corona at plan ("
                            + p.X + ", " + p.Z + ") has no gap table entry — skipped.");
                    }
                }
            }
            namedGapRuns = runs.ToArray();
            loopGapLastHit = new float[StuntArea.LoopCount];
            for (int i = 0; i < loopGapLastHit.Length; i++)
            {
                loopGapLastHit[i] = -100f;
            }
        }

        private void Update()
        {
            VehicleController vc = GameManager.Instance != null
                ? GameManager.Instance.PlayerVehicle
                : null;
            if (vc == null)
            {
                return;
            }
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }
            Vector3 pos = vc.transform.position;
            if (!prevPosValid)
            {
                prevPos = pos;
                prevPosValid = true;
                return;
            }
            Vector3 delta = pos - prevPos;
            if (delta.magnitude > TeleportDistance)
            {
                // Teleport (gate / course start / respawn): re-sync,
                // no tricks, no transitions.
                prevPos = pos;
                wasAirborne = false;
                skidding = false;
                return;
            }
            Vector3 vel = delta / dt;
            Vector3 localVel = vc.transform.InverseTransformDirection(vel);
            prevPos = pos;

            bool groundMode = !vc.IsFlying && !vc.IsDiving;
            bool loopLocked = vc.IsLoopLocked;
            float surfaceY = GroundHeight.At(pos.x, pos.z, pos.y);
            bool airborne = groundMode && !loopLocked
                && (vc.IsAirJumping || pos.y > surfaceY + AirborneHeightEpsilon);
            bool grounded = groundMode && !loopLocked && !airborne;
            bool driving = groundMode && vc.Health > 0f && !vc.IsAutopilotActive;

            if (!groundMode)
            {
                // Flying / diving: no stunt state at all.
                wasAirborne = false;
                skidding = false;
            }
            else if (driving)
            {
                // --- transitions ---
                if (!wasAirborne && airborne)
                {
                    // Left the ground (§3.4): reversing off a ledge
                    // opens a Reverse trick.
                    if (localVel.z < -1f)
                    {
                        DoTrick(TrickType.Reverse, 0f);
                    }
                }
                else if (wasAirborne && grounded)
                {
                    // Landed (covers hill-jump landings the controller
                    // already reported — OnLanded no-ops when no combo
                    // is open — and half-loop exits, which never set
                    // airJumping). Clean is evaluated from the live
                    // attitude and the tracked velocity.
                    float tilt = Vector3.Angle(vc.transform.up, Vector3.up);
                    Vector3 fwdH = vc.transform.forward;
                    fwdH.y = 0f;
                    Vector3 velH = vel;
                    velH.y = 0f;
                    float yawMis = (fwdH.sqrMagnitude > 0.001f && velH.sqrMagnitude > 0.001f)
                        ? Vector3.Angle(fwdH, velH)
                        : 0f;
                    float speed = vel.magnitude;
                    float vertShare = speed > 0.1f ? Mathf.Abs(vel.y) / speed : 1f;
                    OnLanded(EvaluateCleanLanding(tilt, yawMis, speed, vertShare));
                }

                // --- airborne tricks (§3.1) ---
                if (airborne)
                {
                    float yawRate = vc.StuntAirYawRate;
                    if (yawRate != 0f)
                    {
                        DoTrick(TrickType.Spin, Mathf.Abs(yawRate) * dt / 360f);
                    }
                    float pitchRate = vc.StuntAirPitchRate;
                    if (pitchRate > 0f)
                    {
                        DoTrick(TrickType.Frontflip, pitchRate * dt / 360f);
                    }
                    else if (pitchRate < 0f)
                    {
                        DoTrick(TrickType.Backflip, -pitchRate * dt / 360f);
                    }
                    DoTrick(TrickType.Airtime, dt);
                }

                // --- drift (§3.3) ---
                if (grounded)
                {
                    float sideSpeed = Mathf.Abs(localVel.x);
                    if (!skidding && sideSpeed > SkidStartSideSpeed && !vc.IsDodging)
                    {
                        skidding = true;
                    }
                    else if (skidding && sideSpeed < SkidStopSideSpeed)
                    {
                        skidding = false;
                        EndCombo();
                    }
                    if (skidding)
                    {
                        float speed = vel.magnitude;
                        DoTrick(TrickType.Drift, speed * dt);
                        totalDrift += speed * dt;
                    }
                }
                else
                {
                    skidding = false;
                }

                // --- gaps (stunt area only) ---
                if (StuntGate.IsInStuntArea && StuntArea.IsBuilt)
                {
                    UpdateNamedGaps(pos, airborne);
                }
            }
            wasAirborne = airborne;

            // --- tail (§2.1): combo timer, banking, multiplier decay ---
            trickResetTime += dt;
            if (isStunting && currentCombo != null && currentCombo.Score != 0)
            {
                trickResetTime = 0f;
            }
            if (!isStunting && trickResetTime > SequenceIdleBankSeconds && sequenceScore > 0)
            {
                EndSequence();
            }
            if (trickResetTime > SequenceIdleBankSeconds + MultiplierDecayGraceSeconds)
            {
                trickMultiplier = Mathf.Max(1f, trickMultiplier - MultiplierDecayPerSec * dt);
            }

            UpdateHUD();
        }

        // --- gaps ---

        private void UpdateNamedGaps(Vector3 pos, bool airborne)
        {
            if (namedGapRuns == null)
            {
                return;
            }
            for (int i = 0; i < namedGapRuns.Length; i++)
            {
                NamedGapRuntime gap = namedGapRuns[i];
                // CD2 GapTrigger: canBeTriggeredOnGround is false in
                // every shipped gap — the trigger only fires airborne.
                // Radius is the gap's own trigger sphere (manifest).
                bool inside = airborne
                    && Vector3.Distance(pos, gap.Centre) <= gap.Radius;
                if (inside && !gap.Inside)
                {
                    TriggerGap(gap.Name, gap.Points);
                    MarkGapHit(gap.Name, gap.Centre);
                }
                gap.Inside = inside;
                namedGapRuns[i] = gap;
            }
        }

        /// <summary>Loop-top crossing, called by VehicleController
        /// when the loop angle passes 180 deg (§4.1 SimpleGapTrigger:
        /// GAP_LOOP 250, 15 s per-trigger cooldown).</summary>
        public void OnLoopTop(int loopIndex)
        {
            if (loopIndex < 0 || loopGapLastHit == null
                || loopIndex >= loopGapLastHit.Length)
            {
                return;
            }
            if (Time.time - loopGapLastHit[loopIndex] < LoopGapCooldownSeconds)
            {
                return;
            }
            loopGapLastHit[loopIndex] = Time.time;
            TriggerGap("GAP_LOOP", 250);
            MarkGapHit("GAP_LOOP_" + loopIndex, Vector3.zero);
        }

        /// <summary>Shared gap entry (§4.3): 2 s global cooldown,
        /// opens a combo if none is open, score = points verbatim.</summary>
        private void TriggerGap(string gapName, int gapPoints)
        {
            if (gapPoints <= 0 || string.IsNullOrEmpty(gapName))
            {
                return;
            }
            if (Time.time - lastGapTime < GapGlobalCooldownSeconds)
            {
                return;
            }
            lastGapTime = Time.time;
            if (!isStunting)
            {
                StartCombo();
            }
            Combo combo = currentCombo;
            Trick trick = new Trick
            {
                Type = TrickType.Gap,
                Amount = gapPoints,
                Label = gapName,
            };
            combo.Tricks.Add(trick);
            RecomputeComboScore(combo);
        }

        private void MarkGapHit(string gapName, Vector3 centre)
        {
            string key = PrefsGapHitPrefix + gapName;
            if (PlayerPrefs.GetInt(key, 0) == 1)
            {
                return;
            }
            PlayerPrefs.SetInt(key, 1);
            PlayerPrefs.Save();
            if (centre != Vector3.zero)
            {
                // First hit recolors the corona gold (§4.4).
                StuntArea.RecolorGapCorona(centre, new Color(1f, 0.8f, 0.25f));
            }
            UpdateHUD();
        }

        // --- landing (called by VehicleController + the Update transition) ---

        /// <summary>Full clean-landing check (§3.6, thresholds
        /// CONFIRMED): speed > 10 m/s, tilt <= 25 deg (or >= 145),
        /// yaw misalignment <= 35 deg, vertical share <= 0.45.</summary>
        public static bool EvaluateCleanLanding(
            float tiltDeg, float yawMisDeg, float speed, float verticalShare)
        {
            if (speed <= MinCleanLandingSpeed)
            {
                return false;
            }
            bool tiltOk = tiltDeg <= MaxCleanLandingTiltDeg
                || tiltDeg >= 180f - MaxCleanLandingInvertedDeg;
            if (!tiltOk || yawMisDeg > MaxCleanLandingYawDeg)
            {
                return false;
            }
            return verticalShare <= MaxCleanLandingVerticalShare;
        }

        /// <summary>Landing (§3.5): the combo closes on every landing,
        /// clean or not; a clean landing adds +500 if the combo has
        /// points. No-op when no combo is open (so the controller's
        /// hook and the Update transition can both call it for one
        /// landing — the first one wins).</summary>
        public void OnLanded(bool cleanLanding)
        {
            if (!isStunting || currentCombo == null)
            {
                return;
            }
            if (cleanLanding)
            {
                DoTrick(TrickType.Cleanlanding, 0f);
            }
            EndCombo();
        }

        // --- combo / sequence ---

        private void StartCombo()
        {
            isStunting = true;
            currentCombo = new Combo();
            sequenceCombos.Add(currentCombo);
        }

        /// <summary>Combo.DoTrick (§1.2): an unfinished trick of the
        /// same type accumulates; otherwise a new trick is created.
        /// A combo opens on the first trick of any kind (judgment
        /// call 4 — otherwise a pure jump scores nothing).</summary>
        private void DoTrick(TrickType type, float amount)
        {
            if (!isStunting)
            {
                StartCombo();
            }
            Combo combo = currentCombo;
            Trick trick = null;
            for (int i = 0; i < combo.Tricks.Count; i++)
            {
                if (combo.Tricks[i].Type == type)
                {
                    trick = combo.Tricks[i];
                    break;
                }
            }
            if (trick == null)
            {
                trick = new Trick { Type = type, Amount = 0f };
                combo.Tricks.Add(trick);
            }
            trick.Amount += amount;
            RecomputeComboScore(combo);
        }

        /// <summary>UpdateTrickInfo (§1.1) + UpdateComboInfo: every
        /// trick's score is recomputed from its amount; the flat
        /// Cleanlanding / Reverse tricks pay only when the combo's
        /// OTHER tricks already score (the stable reading of the
        /// "currentCombo.score > 0" check).</summary>
        private void RecomputeComboScore(Combo combo)
        {
            int otherSum = 0;
            for (int i = 0; i < combo.Tricks.Count; i++)
            {
                Trick t = combo.Tricks[i];
                int score = 0;
                switch (t.Type)
                {
                    case TrickType.Spin:
                        score = (int)(t.Amount + 0.25f) * 100;
                        break;
                    case TrickType.Frontflip:
                    case TrickType.Backflip:
                        score = (int)(t.Amount + 0.5f) * 500;
                        break;
                    case TrickType.Airtime:
                        score = t.Amount > MinAirtimeSeconds ? (int)(t.Amount * 100f) : 0;
                        break;
                    case TrickType.Drift:
                        score = t.Amount > MinDriftMetres ? (int)t.Amount : 0;
                        break;
                    case TrickType.Gap:
                        score = (int)t.Amount;
                        break;
                }
                if (t.Type != TrickType.Cleanlanding && t.Type != TrickType.Reverse)
                {
                    otherSum += score;
                }
            }
            int total = otherSum;
            for (int i = 0; i < combo.Tricks.Count; i++)
            {
                Trick t = combo.Tricks[i];
                if (t.Type == TrickType.Cleanlanding && otherSum > 0)
                {
                    total += CleanLandingPoints;
                }
                else if (t.Type == TrickType.Reverse && otherSum > 0)
                {
                    total += ReversePoints;
                }
            }
            combo.Score = total;
            RecomputeSequenceScore();
        }

        private void RecomputeSequenceScore()
        {
            int sum = 0;
            for (int i = 0; i < sequenceCombos.Count; i++)
            {
                sum += sequenceCombos[i].Score;
            }
            sequenceScore = sum;
        }

        private void EndCombo()
        {
            if (currentCombo == null)
            {
                isStunting = false;
                return;
            }
            // Multiplier grows by combo.score x 0.001, capped at 5.0.
            trickMultiplier = Mathf.Min(MaxMultiplier,
                trickMultiplier + currentCombo.Score * MultiplierPerPoint);
            if (currentCombo.Score > bestCombo)
            {
                bestCombo = currentCombo.Score;
            }
            isStunting = false;
        }

        /// <summary>EndSequence (§2.2): banked = (int)multiplier x
        /// sequence.score, cash = banked / 50. Nothing is ever lost
        /// on a bad landing — the bank always pays.</summary>
        private void EndSequence()
        {
            int banked = (int)trickMultiplier * sequenceScore;
            totalScore += banked;
            int cash = banked / CashDivisor;
            if (cash > 0 && GameManager.Instance != null)
            {
                GameManager.Instance.AddCredits(cash);
            }
            if (banked >= MinBankToast)
            {
                ShowToast("STUNT BANK +" + cash.ToString("N0") + " CR ("
                    + banked.ToString("N0") + " PTS)", 3f);
            }
            sequenceScore = 0;
            sequenceCombos.Clear();
            currentCombo = null;
            SavePrefs();
        }

        private void SavePrefs()
        {
            PlayerPrefs.SetInt(PrefsTotalScore, totalScore);
            PlayerPrefs.SetInt(PrefsBestCombo, bestCombo);
            PlayerPrefs.SetFloat(PrefsTotalDrift, totalDrift);
            PlayerPrefs.Save();
        }

        // --- course runs ---

        public void BeginCourseRun(int targetPoints)
        {
            courseRunActive = true;
            courseRunTarget = targetPoints;
            courseRunBaseline = GetRealtimeScore();
        }

        /// <summary>Ends a course run. On completion the open
        /// sequence is banked at once so the run score is final;
        /// on failure the run is just forgotten — the sequence
        /// banks on its own 3 s later, as always. Returns the
        /// run's score (realtime minus baseline).</summary>
        public int EndCourseRun(bool completed)
        {
            if (!courseRunActive)
            {
                return 0;
            }
            if (completed && sequenceScore > 0)
            {
                EndSequence();
            }
            int runScore = GetRealtimeScore() - courseRunBaseline;
            courseRunActive = false;
            courseRunTarget = 0;
            return runScore;
        }

        // --- HUD ---

        private void UpdateHUD()
        {
            if (comboText == null)
            {
                return;
            }
            string combo = "";
            if (isStunting && currentCombo != null && currentCombo.Score > 0)
            {
                var parts = new List<string>();
                for (int i = 0; i < currentCombo.Tricks.Count; i++)
                {
                    Trick t = currentCombo.Tricks[i];
                    int s = TrickScoreForDisplay(t, currentCombo);
                    if (s <= 0)
                    {
                        continue;
                    }
                    parts.Add(TrickName(t.Type) + " " + s.ToString("N0"));
                }
                if (parts.Count > 0)
                {
                    combo = string.Join("  •  ", parts.ToArray())
                        + "  —  COMBO " + currentCombo.Score.ToString("N0");
                }
            }
            if (combo != lastComboString)
            {
                lastComboString = combo;
                comboText.text = combo;
                comboText.gameObject.SetActive(combo.Length > 0);
            }

            string score = "";
            if (sequenceScore > 0 || trickMultiplier > 1.01f)
            {
                score = "SCORE " + sequenceScore.ToString("N0")
                    + "   ×" + trickMultiplier.ToString("0.0")
                    + "   TOTAL " + totalScore.ToString("N0");
            }
            if (score != lastScoreString)
            {
                lastScoreString = score;
                scoreText.text = score;
                scoreText.gameObject.SetActive(score.Length > 0);
            }

            string gaps = "";
            if (StuntGate.IsInStuntArea && StuntArea.IsBuilt && TotalGaps > 0)
            {
                gaps = "GAPS " + GapsHit + "/" + TotalGaps;
            }
            if (gaps != lastGapsString)
            {
                lastGapsString = gaps;
                gapsText.text = gaps;
                gapsText.gameObject.SetActive(gaps.Length > 0);
            }
        }

        private static int TrickScoreForDisplay(Trick t, Combo combo)
        {
            switch (t.Type)
            {
                case TrickType.Spin: return (int)(t.Amount + 0.25f) * 100;
                case TrickType.Frontflip:
                case TrickType.Backflip: return (int)(t.Amount + 0.5f) * 500;
                case TrickType.Airtime:
                    return t.Amount > MinAirtimeSeconds ? (int)(t.Amount * 100f) : 0;
                case TrickType.Drift:
                    return t.Amount > MinDriftMetres ? (int)t.Amount : 0;
                case TrickType.Gap: return (int)t.Amount;
                case TrickType.Cleanlanding:
                case TrickType.Reverse:
                    return 0;
                default: return 0;
            }
        }

        private static string TrickName(TrickType type)
        {
            switch (type)
            {
                case TrickType.Spin: return "SPIN";
                case TrickType.Frontflip: return "FRONTFLIP";
                case TrickType.Backflip: return "BACKFLIP";
                case TrickType.Airtime: return "AIRTIME";
                case TrickType.Drift: return "DRIFT";
                case TrickType.Gap: return "GAP";
                case TrickType.Cleanlanding: return "CLEAN LANDING";
                case TrickType.Reverse: return "REVERSE";
                default: return type.ToString().ToUpperInvariant();
            }
        }

        private void BuildUI()
        {
            // Same canvas shape as StuntCourses (sortingOrder 141, so
            // the score lines draw above the course UI at 140). Labels
            // only — no buttons, so the HUD layout check is unaffected.
            GameObject root = new GameObject("StuntScoreUI");
            root.transform.SetParent(transform, false);
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 141;
            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();
            RectTransform rootRect = root.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            // Course status text sits at -64 (36 tall); the score
            // lines stack below it with 4 px gaps.
            comboText = CreateLabel(root.transform, "", 22);
            comboText.color = new Color(1f, 0.85f, 0.35f, 1f);
            RectTransform comboRect = comboText.rectTransform;
            comboRect.anchorMin = new Vector2(0.5f, 1f);
            comboRect.anchorMax = new Vector2(0.5f, 1f);
            comboRect.pivot = new Vector2(0.5f, 1f);
            comboRect.anchoredPosition = new Vector2(0f, -104f);
            comboRect.sizeDelta = new Vector2(900f, 32f);
            comboText.gameObject.SetActive(false);

            scoreText = CreateLabel(root.transform, "", 22);
            scoreText.color = Color.white;
            RectTransform scoreRect = scoreText.rectTransform;
            scoreRect.anchorMin = new Vector2(0.5f, 1f);
            scoreRect.anchorMax = new Vector2(0.5f, 1f);
            scoreRect.pivot = new Vector2(0.5f, 1f);
            scoreRect.anchoredPosition = new Vector2(0f, -140f);
            scoreRect.sizeDelta = new Vector2(900f, 32f);
            scoreText.gameObject.SetActive(false);

            gapsText = CreateLabel(root.transform, "", 20);
            gapsText.color = new Color(0.6f, 1f, 0.6f, 1f);
            RectTransform gapsRect = gapsText.rectTransform;
            gapsRect.anchorMin = new Vector2(0.5f, 1f);
            gapsRect.anchorMax = new Vector2(0.5f, 1f);
            gapsRect.pivot = new Vector2(0.5f, 1f);
            gapsRect.anchoredPosition = new Vector2(0f, -176f);
            gapsRect.sizeDelta = new Vector2(400f, 28f);
            gapsText.gameObject.SetActive(false);
        }

        private static void ShowToast(string message, float seconds)
        {
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(message, seconds);
            }
        }

        private static Font UiFont()
        {
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private static Text CreateLabel(Transform parent, string content, int fontSize)
        {
            GameObject go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            Text text = go.AddComponent<Text>();
            text.font = UiFont();
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.text = content;
            text.raycastTarget = false;
            return text;
        }
    }
}
