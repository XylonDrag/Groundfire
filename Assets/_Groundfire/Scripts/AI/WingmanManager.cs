// WingmanManager.cs — Groundfire (2026-12-08, build #262 — GoF2-style
// wingmen, Jesse: "purchase 3 to 100 wingmen and choose any race and or
// ships for the wingmen, wingmen will have options like and behave like
// Gof2 and a wingmen button like Gof2"; build #263 — formations and
// manoeuvres, Jesse: "Add a wingmen formation button to choose between
// different formations, and enhance wingmen offensive and defensive
// actions from these screenshots").
//
// Owns the LIVE wingman squad. The ROSTER is WingmanStore's job
// (SaveData.ownedWingmen, bought in the hangars, persisted by its save
// hooks); this file only owns live behaviour: spawn on hangar exit in
// Formation, order + gun + formation state, death / respawn for a fee,
// and re-spawn on Khador jump / world change.
//
// Behaviour (design §4, GoF2-faithful, proposals implemented as
// proposals): launch on hangar exit in Formation around the player;
// default order Fire at will with Laser guns on entering a new area;
// follow through Khador jumps and world changes (re-spawn at the
// arrival point — they do not fly the corridor); follow through jump
// gates the same way; Attack my target uses the player's LockedNpc
// (idle until a lock exists); Secure next waypoint uses the player's
// current DEST / autopilot waypoint (idle until one is set); Fire at
// will engages any ship hostile to the player within 20 m; EMP
// paralyzes (no hull damage), Laser does normal damage; lasers + EMP
// only (no secondaries / turrets / equipment); do NOT enter the mine,
// do NOT follow below crush depth or into the Void lava sea (hold
// outside and rejoin on exit); land mode — fly above the player (air
// cover); water mode — every wingman dives with the player and holds
// Formation at the player's depth (2026-12-11, build #337, Jesse:
// "wingmen should be available in the water too"; the old surface
// hold for non-submarine ships is gone — a submarine wingman in the
// air still holds at the surface, it cannot fly); wingmen never
// independently start a war the player has not started; a wingman shot
// by the player does not retaliate and does not turn hostile (but costs
// standing as destroying a neutral does — see NpcAI.Die).
//
// Formations (#263, design §2): six real formations + Missing Man,
// from Jesse's screenshots (Parade/Fingertip, Route/Enroute, Echelon,
// Fighting Wing/Wedge, Line Abreast (Wall) & Box, Finger-Four, Missing
// Man). The squad scales in flights of 4 wingmen (pairs of 2 for
// Fighting Wing) in ranks behind the player (§3). The formation is
// per-squad, session state, default Route/Enroute on load (§8); it
// persists across hangar exits, world changes, and Khador jumps.
// Changing formation is free and instant (§4.3); wingmen fly to their
// new slots (no teleport) and do not attack while reforming (§4.4).
// The #262 §4.1 golden-angle ring + loose/tight/wedge placeholder is
// SUPERSEDED by the six real formations (#263 §8) — the ring is gone.
//
// Manoeuvres (#263, design §5–§6): automatic behaviours under the
// five GoF2 orders — the player never picks a manoeuvre. Offensive
// (Pincer / Bracket / Sandwich, §5) run under "Attack my target" with
// priority Sandwich > Bracket > Pincer. Defensive (Thach Weave /
// Scissors / Defensive Split, §6) run under any order and beat
// offensive — the squad defends the lead first. Thach Weave is defined
// in Jesse's screenshots; Scissors and Defensive Split are named only
// there — their mechanics are from standard fighter doctrine, NOT
// Jesse's screenshots (flagged in the notes, §11.7). Tail-watch (§7):
// wingmen prioritize hostiles in the player's rear cone, and the HUD
// warns "HOSTILE ON YOUR SIX" when one enters it.
//
// The actual steering / firing lives in NpcAI (wingman mode:
// MarkWingman + UpdateWingman); the spawn path lives in NpcSpawner
// (SpawnWingman). This file is the squad state + lifecycle only.
//
// Design: ~/workspace/gof2_ground/build262/BUILD262_NOTES.md,
// ~/workspace/gof2_ground/build263/BUILD263_NOTES.md.

using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>The five GoF2 wingman orders (design §1.3). One order
    /// for the whole live squad at once (design §5.2, PROPOSAL).</summary>
    public enum WingmanOrder { FireAtWill, AttackMyTarget, SecureWaypoint }

    /// <summary>Wingman guns (GoF2): Lasers do normal damage, EMP
    /// Blasters paralyze. Only one is active at a time.</summary>
    public enum WingmanGun { Laser, EMP }

    /// <summary>The seven formations (#263, design §2 — from Jesse's
    /// screenshots). One formation for the whole squad at once
    /// (per-squad, §4.3).</summary>
    public enum WingmanFormation
    {
        Fingertip,      // Parade / Fingertip — tight visual, ~20 m
        Route,          // Route / Enroute — loosened fingertip, ~120 m (default)
        Echelon,        // Diagonal line, one side — turns / overhead breaks
        FightingWing,   // Fighting Wing / Wedge — tactical two-ship, ~300 m
        LineAbreast,    // Line Abreast (Wall) & Box — four-ship, side-by-side
        FingerFour,     // Finger-Four — classic four-ship spread, two pairs
        MissingMan      // Missing Man — Finger-Four with one slot left empty
    }

    /// <summary>Manoeuvres (#263, design §5–§6). None = flying the
    /// formation / following orders. The manoeuvres are automatic —
    /// the player never picks one. One manoeuvre at a time.</summary>
    public enum WingmanManoeuvre
    {
        None,
        Pincer,         // Offensive: converge from opposite sides (§5.1)
        Bracket,        // Offensive: flank the target's escape route (§5.2)
        Sandwich,       // Offensive: split high and low (§5.3)
        ThachWeave,     // Defensive: crisscross across the player's tail (§6.1)
        Scissors,       // Defensive: crossing turns, force an overshoot (§6.2)
        DefensiveSplit  // Defensive: split opposite ways, trap the attacker (§6.3)
    }

    /// <summary>One live wingman: its roster entry (read-only here —
    /// alive/dead flips go through WingmanStore.SetWingmanAlive),
    /// its roster index (its Formation slot), its NpcAI (null while
    /// docked / dead), and whether it is currently alive.</summary>
    public class WingmanRuntime
    {
        public WingmanSaveData data;
        public int rosterIndex;
        public NpcAI ai;
        public bool alive;
    }

    public class WingmanManager : MonoBehaviour
    {
        public static WingmanManager Instance;
        public static WingmanOrder CurrentOrder = WingmanOrder.FireAtWill;
        public static WingmanGun CurrentGun = WingmanGun.Laser;

        /// <summary>The squad's formation (#263, design §2–§4).
        /// Per-squad, session state, NOT saved (§8): on load, and on
        /// first hangar exit, the squad launches in Route/Enroute
        /// (the transit default). The player picks another formation
        /// from the picker. Changing formation is free (§4.3).</summary>
        public static WingmanFormation CurrentFormation = WingmanFormation.Route;

        /// <summary>The manoeuvre currently running (#263, design
        /// §5–§6). None = flying the formation / following orders.
        /// Set by the evaluation in Update (0.25 s timer).</summary>
        public static WingmanManoeuvre CurrentManoeuvre = WingmanManoeuvre.None;

        /// <summary>The target of the current manoeuvre: the locked
        /// target (offensive) or the chaser / attacker (defensive).
        /// Null when no manoeuvre is running.</summary>
        public static NpcAI ManoeuvreTarget;

        /// <summary>The two wingmen weaving (Thach Weave, §6.1) or
        /// scissoring (Scissors, §6.2). Null when no weave/scissors
        /// is running, or when the pair has not been assigned yet.
        /// Only the pair participates in the manoeuvre — the rest of
        /// the squad continues its order.</summary>
        public static NpcAI WeaveWingmanA;
        public static NpcAI WeaveWingmanB;
        public static NpcAI ScissorsWingmanA;
        public static NpcAI ScissorsWingmanB;

        /// <summary>Defensive Split (§6.3): which half is the FREE
        /// group (the one that turns and attacks the attacker from
        /// behind). True = group A (first half of the roster) is
        /// free; false = group B is free. Meaningless unless the
        /// current manoeuvre is DefensiveSplit.</summary>
        public static bool SplitFreeIsGroupA = true;

        /// <summary>Tail-watch (§7): the hostile currently in the
        /// player's rear cone (±45° of the tail, within 300 m), if
        /// any. Wingmen prioritize it (NpcAI.PickWingmanTarget) and
        /// the HUD warns about it ("HOSTILE ON YOUR SIX"). Null
        /// when no hostile is on the player's six.</summary>
        public static NpcAI SixOClockThreat;

        /// <summary>Wingmen owned (SaveData.ownedWingmen.Count).</summary>
        public static int OwnedCount { get { return WingmanStore.OwnedCount; } }

        /// <summary>All live wingmen as NpcAI (for the radar — Worker D
        /// integration point; RadarScope plots live wingmen as green
        /// dots). Only runtimes with a live NpcAI are returned.</summary>
        public static List<NpcAI> GetLiveWingmen()
        {
            List<NpcAI> live = new List<NpcAI>();
            List<WingmanRuntime> runtimes = NpcSpawner.activeWingmen;
            for (int i = 0; i < runtimes.Count; i++)
            {
                WingmanRuntime r = runtimes[i];
                if (r != null && r.alive && r.ai != null)
                {
                    live.Add(r.ai);
                }
            }
            return live;
        }

        /// <summary>Wingmen currently live in the world.</summary>
        public static int LiveCount { get { return NpcSpawner.LiveWingmanCount; } }

        public static bool HasWingmen { get { return OwnedCount > 0; } }

        // Formation geometry (#263, design §2–§3 — the #262 §4.1
        // golden-angle ring is superseded, §8). Slots are (lateral,
        // trail, vertical) in metres relative to the flight lead:
        // lateral = sideways from the lead's heading (left negative,
        // right positive), trail = behind the lead (negative), vertical
        // = above the lead (positive) / below (negative). All distances
        // are the design's adaptation of the screenshots to
        // Groundfire's scale (§1.4) — the screenshots give only the
        // 1,000 ft and 30–45° / hundreds-to-thousands-of-feet figures;
        // every other number is a proposal.
        private const int FormationFlightSize = 4;
        private const int FightingWingFlightSize = 2;
        private const int FlightsPerRank = 4;
        private const int FightingWingFlightsPerRank = 2;
        // Rank spacing (§3.1): a rank sits the formation's depth +
        // this far behind the previous rank.
        private const float RankGap = 50f;
        // Hold-outside height (design §4.5): a launch while the
        // player is underground holds the squad on the surface
        // above the player, this far above the terrain.
        private const float SurfaceHoldHeight = 30f;
        // Echelon (§2.3): the diagonal is on the LEFT by default and
        // mirrors to the inside of the turn automatically. -1 = left,
        // +1 = right. Updated in Update from the player's turn rate.
        private static int echelonSide = -1;
        // Manoeuvre triggers (#263, design §5–§6).
        private const float ManoeuvreEvalInterval = 0.25f;
        private const float WeaveRearConeDist = 100f;
        private const float WeaveRearConeHalfAngle = 30f;
        private const float ScissorsDist = 50f;
        private const float ScissorsRearConeHalfAngle = 45f;
        private const float ScissorsClosingSpeed = 3f;
        private const float SplitAttackerDist = 40f;
        private const float TailWatchDist = 300f;
        private const float TailWatchHalfAngle = 45f;
        private const float SixOClockCalloutCooldown = 15f;
        private const float SandwichAltitudeGap = 50f;
        private const int ManoeuvreMinWingmen = 4;
        private const int WeaveMinWingmen = 2;
        // Pincer / Sandwich approach offsets (§5.1/§5.3): the two
        // halves approach the target offset to opposite sides. 15 m
        // is inside the 20 m fire range, so the wingman can still
        // shoot once it has closed — the offset only sets the angle
        // of approach, it never holds the wingman out of range.
        // Public: NpcAI applies them to its aim point.
        public const float PincerLateralOffset = 15f;
        public const float SandwichVerticalOffset = 15f;
        // Bracket hold (§5.2): ahead of the target's path, either
        // side. 40 m ahead, 30 m to the side.
        private const float BracketAhead = 40f;
        private const float BracketLateral = 30f;
        // Thach Weave (§6.1): crisscross across the player's tail —
        // 30 m behind the player, ±40 m lateral, one full crossing
        // every ~4 s. The two wingmen fly opposite phases.
        private const float WeaveTrail = 30f;
        private const float WeaveAmplitude = 40f;
        private const float WeaveAngularFreq = 1.57f;
        // Scissors (§6.2): crossing turns around the midpoint
        // between the player and the chaser — ±30 m lateral, one
        // full crossing every ~3 s, opposite phases.
        private const float ScissorsAmplitude = 30f;
        private const float ScissorsAngularFreq = 2.1f;
        // Defensive Split (§6.3): the two groups split 60 m to
        // either side of the player (and ±30 m vertical in air/space).
        private const float SplitLateral = 60f;
        private const float SplitVertical = 30f;
        // Reforming (§4.4): after a formation change, a wingman
        // more than this far from its new slot is reforming — it
        // flies to the slot and does not attack (unless a hostile
        // is within fire range, when it breaks off and fights).
        // The reform window is this long after the change.
        private const float ReformDistance = 80f;
        private const float ReformWindow = 30f;

        private WorldId lastSeenWorld;
        private bool sawWorld;
        private float manoeuvreTimer;
        private float lastFormationChangeTime = -1000f;
        private Vector3 lastPlayerForward = Vector3.forward;
        private float echelonTurnHold;
        // Missing Man (§2.7): the roster index of the most recently
        // destroyed wingman, or -1 when none is awaiting respawn.
        // The empty slot honours that pilot until they respawn.
        private static int lastDestroyedRosterIndex = -1;
        // Fleeing detection (§5.2): the locked target's distance on
        // the last evaluation, for the opening/closing test.
        private NpcAI lastLockedTarget;
        private float lastLockedDist;
        private float lastEvalTime;
        // Scissors closing detection (§6.2): the chaser's distance
        // on the last evaluation.
        private NpcAI scissorsChaser;
        private float scissorsLastDist;
        private float scissorsLastTime;
        private float lastSixOClockCalloutTime = -1000f;
        private NpcAI lastSixOClockThreat;

        // Self-bootstrap (the DiveLights / CrushDepth pattern — no
        // scene edit): the squad state must exist before any save,
        // garage close, or world change touches it.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            EnsureInstance();
        }

        public static WingmanManager EnsureInstance()
        {
            if (Instance != null)
            {
                return Instance;
            }
            GameObject go = new GameObject("WingmanManager");
            DontDestroyOnLoad(go);
            return go.AddComponent<WingmanManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            // World-change poll: CurrentWorld flips at trip end (the
            // trip state machine owns the flip — GalaxyTravel doc), so
            // a Khador jump, a jump gate, or a manual corridor
            // crossing all land here, and the squad re-spawns at the
            // arrival point. GalaxyTravel.NotifyWorldChanged is the
            // explicit hook for the same event; either path works.
            WorldId world = GameManager.CurrentWorld;
            if (!sawWorld)
            {
                sawWorld = true;
                lastSeenWorld = world;
                return;
            }
            if (world != lastSeenWorld)
            {
                lastSeenWorld = world;
                OnWorldChanged();
            }

            // Echelon mirror (§2.3): the diagonal follows the turn,
            // so the peel-off stays clean. The side flips to the
            // inside of a sustained turn (held ~0.5 s, so a flicker
            // never flips it).
            UpdateEchelonSide();

            // Manoeuvre evaluation (§5.4/§6.4, automatic, 0.25 s).
            manoeuvreTimer -= Time.deltaTime;
            if (manoeuvreTimer <= 0f)
            {
                manoeuvreTimer = ManoeuvreEvalInterval;
                EvaluateManoeuvres();
            }
        }

        /// <summary>Echelon mirror (§2.3, PROPOSAL): the diagonal is
        /// on the LEFT by default. When the player turns, it mirrors
        /// to the inside of the turn — turning left keeps it left,
        /// turning right flips it right — so each aircraft can peel
        /// off without crossing another's path. Only a sustained
        /// turn (held ~0.5 s) flips it.</summary>
        private void UpdateEchelonSide()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null)
            {
                return;
            }
            Vector3 fwd = gm.PlayerVehicle.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f)
            {
                return;
            }
            fwd.Normalize();
            float signedTurn = Vector3.SignedAngle(lastPlayerForward, fwd, Vector3.up);
            lastPlayerForward = fwd;
            int wantSide = echelonSide;
            if (signedTurn > 0.5f)
            {
                // Turning left (counter-clockwise from above): the
                // inside of the turn is the left — echelon left.
                wantSide = -1;
            }
            else if (signedTurn < -0.5f)
            {
                // Turning right: the inside is the right.
                wantSide = 1;
            }
            else
            {
                echelonTurnHold = 0f;
                return;
            }
            if (wantSide == echelonSide)
            {
                echelonTurnHold = 0f;
                return;
            }
            echelonTurnHold += Time.deltaTime;
            if (echelonTurnHold >= 0.5f)
            {
                echelonSide = wantSide;
                echelonTurnHold = 0f;
            }
        }

        /// <summary>The display name of a formation, for the picker
        /// and the FORMATION row in the WINGMEN popup (§4.1).</summary>
        public static string FormationName(WingmanFormation f)
        {
            switch (f)
            {
                case WingmanFormation.Fingertip: return "Parade / Fingertip";
                case WingmanFormation.Route: return "Route / Enroute";
                case WingmanFormation.Echelon: return "Echelon";
                case WingmanFormation.FightingWing: return "Fighting Wing / Wedge";
                case WingmanFormation.LineAbreast: return "Line Abreast (Wall) & Box";
                case WingmanFormation.FingerFour: return "Finger-Four";
                case WingmanFormation.MissingMan: return "Missing Man";
                default: return "Route / Enroute";
            }
        }

        /// <summary>One-line description of a formation, from the
        /// screenshots (§2) — shown under the name in the picker.</summary>
        public static string FormationDescription(WingmanFormation f)
        {
            switch (f)
            {
                case WingmanFormation.Fingertip:
                    return "Tight visual spacing — takeoffs, landings, precision flying.";
                case WingmanFormation.Route:
                    return "Loosened fingertip — transit and cruise, the normal formation.";
                case WingmanFormation.Echelon:
                    return "Diagonal line, one side — clean turns and overhead breaks.";
                case WingmanFormation.FightingWing:
                    return "Wide tactical wedge — combat patrol and threat scanning.";
                case WingmanFormation.LineAbreast:
                    return "Side-by-side line (or box in narrow space) — wide search.";
                case WingmanFormation.FingerFour:
                    return "Classic four-ship spread — combat, mutual support.";
                case WingmanFormation.MissingMan:
                    return "Finger-Four with one slot open — honouring a fallen pilot.";
                default:
                    return "Loosened fingertip — transit and cruise.";
            }
        }

        /// <summary>Set the squad's formation (#263, §4.3, PROPOSAL):
        /// free, instant, any time (in flight or in the hangar). The
        /// squad reforms on the change (§4.4) — wingmen fly to their
        /// new slots, they do not teleport. If a manoeuvre is
        /// running, the change is queued in effect: the wingmen
        /// finish the manoeuvre, then reform into the new formation
        /// (the manoeuvre steering reads the CURRENT formation only
        /// when it returns to formation, so the squad never abandons
        /// a fight to reform).</summary>
        public static void SetFormation(WingmanFormation f)
        {
            EnsureInstance();
            if (CurrentFormation == f)
            {
                return;
            }
            CurrentFormation = f;
            if (Instance != null)
            {
                Instance.lastFormationChangeTime = Time.time;
            }
        }

        /// <summary>True while this wingman is reforming (§4.4): the
        /// formation changed recently and it is still far from its
        /// new slot. A reforming wingman flies to its slot and does
        /// not attack (NpcAI) — unless a hostile is within fire
        /// range, when it breaks off and fights.</summary>
        public static bool IsReforming(float slotDist)
        {
            if (Instance == null)
            {
                return false;
            }
            return Time.time - Instance.lastFormationChangeTime < ReformWindow
                && slotDist > ReformDistance;
        }

        /// <summary>The roster index Missing Man honours (§2.7): the
        /// most recently destroyed wingman (still awaiting respawn
        /// for the fee), or the trailing slot of Flight 1 (roster
        /// index 3) when no one has died — the ceremonial gap. -1
        /// when the roster has no index 3 and no one has died (a
        /// 3-wingman squad: the gap is moot, the flight is complete
        /// as a 4-ship group with the player).</summary>
        private static int HonouredRosterIndex()
        {
            if (lastDestroyedRosterIndex >= 0)
            {
                List<WingmanSaveData> roster = WingmanStore.Roster;
                if (lastDestroyedRosterIndex < roster.Count
                    && roster[lastDestroyedRosterIndex] != null
                    && !roster[lastDestroyedRosterIndex].alive)
                {
                    return lastDestroyedRosterIndex;
                }
            }
            return OwnedCount > 3 ? 3 : -1;
        }

        /// <summary>In-flight slot offset for a formation (§2). The
        /// screenshots show 3 wingmen off the lead (a 4-ship group);
        /// Groundfire flights hold 4 wingmen, so each formation is
        /// extended to a 4th slot in the same pattern (Fingertip and
        /// Route mirror the 3rd slot to the other side; Echelon
        /// continues the diagonal; Wall extends the line; Box and
        /// Finger-Four already hold exactly 4). Fighting Wing is a
        /// pair of 2 (§2.4). Scale multiplies the offset (flight
        /// leads hold the formation's slots at 2×, §3.1). Narrow
        /// selects the Box for Line Abreast (§2.5).</summary>
        private static void FormationInFlightOffset(WingmanFormation f, int slot,
            float scale, bool narrow,
            out float lateral, out float trail, out float vertical)
        {
            lateral = 0f; trail = 0f; vertical = 0f;
            switch (f)
            {
                case WingmanFormation.Fingertip:
                    // §2.1: (-10,-8,+5) (+10,-8,-5) (-20,-16,0),
                    // extended with (+20,-16,0).
                    if (slot == 0) { lateral = -10f; trail = -8f; vertical = 5f; }
                    else if (slot == 1) { lateral = 10f; trail = -8f; vertical = -5f; }
                    else if (slot == 2) { lateral = -20f; trail = -16f; }
                    else { lateral = 20f; trail = -16f; }
                    break;
                case WingmanFormation.Route:
                    // §2.2: (-60,-40,+20) (+60,-40,-20) (-120,-80,0),
                    // extended with (+120,-80,0).
                    if (slot == 0) { lateral = -60f; trail = -40f; vertical = 20f; }
                    else if (slot == 1) { lateral = 60f; trail = -40f; vertical = -20f; }
                    else if (slot == 2) { lateral = -120f; trail = -80f; }
                    else { lateral = 120f; trail = -80f; }
                    break;
                case WingmanFormation.Echelon:
                    // §2.3: a 45° diagonal, slot i at (-25*i, -25*i).
                    lateral = -25f * (slot + 1);
                    trail = -25f * (slot + 1);
                    break;
                case WingmanFormation.FightingWing:
                    // §2.4: the wedge — 35° off the leader's tail at
                    // 300 m: lateral sin(35°)*300 ≈ 172 m, trail
                    // cos(35°)*300 ≈ 246 m. Two wingmen, one each side.
                    lateral = slot == 0 ? -172f : 172f;
                    trail = -246f;
                    break;
                case WingmanFormation.LineAbreast:
                    if (narrow)
                    {
                        // §2.5 Box: two elements of two, spaced in
                        // trail — (-50,0) (+50,0) (-50,-100) (+50,-100).
                        lateral = (slot == 0 || slot == 2) ? -50f : 50f;
                        trail = slot < 2 ? 0f : -100f;
                    }
                    else
                    {
                        // §2.5 Wall: four ships side-by-side, 100 m
                        // apart, centred on the lead: -200 -100 +100 +200.
                        lateral = slot == 0 ? -200f : slot == 1 ? -100f
                            : slot == 2 ? 100f : 200f;
                        trail = 0f;
                    }
                    break;
                case WingmanFormation.FingerFour:
                case WingmanFormation.MissingMan:
                    // §2.6/§2.7: two pairs fanned out — (-100,-50)
                    // (+100,-50) (-200,-150) (+200,-150).
                    if (slot == 0) { lateral = -100f; trail = -50f; }
                    else if (slot == 1) { lateral = 100f; trail = -50f; }
                    else if (slot == 2) { lateral = -200f; trail = -150f; }
                    else { lateral = 200f; trail = -150f; }
                    break;
            }
            lateral *= scale;
            trail *= scale;
            vertical *= scale;
        }

        /// <summary>How deep a formation is (the furthest trail of
        /// its in-flight slots) — the rank spacing in §3.1 is the
        /// depth + RankGap.</summary>
        private static float FormationDepth(WingmanFormation f, bool narrow)
        {
            float depth = 0f;
            int slots = f == WingmanFormation.FightingWing ? 2 : 4;
            for (int i = 0; i < slots; i++)
            {
                FormationInFlightOffset(f, i, 1f, narrow,
                    out float lat, out float tr, out float vert);
                if (-tr > depth)
                {
                    depth = -tr;
                }
            }
            return depth;
        }

        /// <summary>Narrow space for the Line Abreast Box (§2.5,
        /// PROPOSAL): the squad is in the galaxy-travel corridor or
        /// underground in the mine — places a 300 m-wide line does
        /// not fit — so the Wall switches to the Box automatically.
        /// There is no canyon detector in the tree; the corridor +
        /// mine proxy is the implementation of "narrow space".</summary>
        private static bool IsNarrowSpace(Vector3 playerPos)
        {
            return GalaxyTravel.IsInCorridor(playerPos) || MineGateway.IsUnderground;
        }

        /// <summary>Formation slot for a roster index (#263, §2–§3 —
        /// the #262 §4.1 golden-angle ring is superseded, §8). The
        /// squad scales in flights of 4 wingmen (pairs of 2 for
        /// Fighting Wing); Flight 1's lead is the player, later
        /// flights' leads hold the formation's slots at 2×, in ranks
        /// of up to 4 flights (2 pairs for Fighting Wing) behind the
        /// player, each rank the formation's depth + 50 m back. The
        /// slot is player-relative (forward / right), so the
        /// formation turns with the player. Never underground: a
        /// launch while the player is in the mine holds the slot on
        /// the surface above the player instead (design §4.5).
        /// Missing Man (§2.7): the honoured slot stays empty — a
        /// live wingman assigned to it trails behind the formation
        /// instead (the trail spare), so the Finger-Four slot reads
        /// as open; a dead honoured wingman is simply not spawned,
        /// so the slot is empty naturally.</summary>
        public static Vector3 FormationSlotFor(int rosterIndex, Vector3 playerPos,
            Vector3 playerForward, float heightAbovePlayer)
        {
            Vector3 flatForward = playerForward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.01f)
            {
                flatForward = Vector3.forward;
            }
            flatForward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, flatForward);

            WingmanFormation f = CurrentFormation;
            bool narrow = IsNarrowSpace(playerPos);
            int flightSize = f == WingmanFormation.FightingWing
                ? FightingWingFlightSize : FormationFlightSize;
            int flight = rosterIndex / flightSize;
            int slotInFlight = rosterIndex % flightSize;

            FormationInFlightOffset(f, slotInFlight, 1f, narrow,
                out float lat, out float tr, out float vert);
            if (f == WingmanFormation.Echelon)
            {
                lat *= -echelonSide;
            }

            float leadLat = 0f, leadTrail = 0f, leadVert = 0f;
            if (flight > 0)
            {
                int flightsPerRank = f == WingmanFormation.FightingWing
                    ? FightingWingFlightsPerRank : FlightsPerRank;
                int flightInRank = (flight - 1) % flightsPerRank;
                int rank = (flight - 1) / flightsPerRank;
                FormationInFlightOffset(f, flightInRank, 2f, narrow,
                    out leadLat, out leadTrail, out leadVert);
                if (f == WingmanFormation.Echelon)
                {
                    leadLat *= -echelonSide;
                }
                leadTrail -= (FormationDepth(f, narrow) + RankGap) * rank;
            }

            if (f == WingmanFormation.MissingMan && rosterIndex == HonouredRosterIndex())
            {
                // The honoured slot stays open: the live wingman
                // assigned to it trails behind the formation (the
                // trail spare), so the Finger-Four slot reads empty.
                tr = -(FormationDepth(f, narrow) + RankGap);
                vert = 0f;
            }

            Vector3 slot = playerPos
                + flatForward * (leadTrail + tr)
                + right * (leadLat + lat)
                + Vector3.up * (heightAbovePlayer + leadVert + vert);
            if (MineGateway.IsUnderground)
            {
                slot.y = TerrainGenerator.SampleHeight(slot.x, slot.z) + SurfaceHoldHeight;
            }
            return slot;
        }

        /// <summary>Which half of the roster a wingman is in, for
        /// the two-group manoeuvres (Pincer / Bracket / Sandwich /
        /// Defensive Split, §5–§6): 0 = first half, 1 = second half.
        /// By roster index, so the halves are stable when wingmen
        /// die (a dead wingman's slot stays empty — §3.1).</summary>
        public static int ManoeuvreGroup(int rosterIndex)
        {
            int owned = OwnedCount;
            if (owned <= 1)
            {
                return 0;
            }
            return rosterIndex < owned / 2 ? 0 : 1;
        }

        /// <summary>True when this wingman's half is the FREE group
        /// in a Defensive Split (§6.3) — the half that turns and
        /// attacks the attacker from behind, while the other half
        /// holds its split point as bait. Meaningless unless the
        /// current manoeuvre is DefensiveSplit.</summary>
        public static bool IsSplitFreeGroup(int rosterIndex)
        {
            return (ManoeuvreGroup(rosterIndex) == 0) == SplitFreeIsGroupA;
        }

        /// <summary>True when this wingman participates in the
        /// current manoeuvre. Pincer / Bracket / Sandwich /
        /// Defensive Split use the whole live squad (in halves);
        /// Thach Weave and Scissors use only the assigned pair —
        /// the rest of the squad continues its order.</summary>
        public static bool IsManoeuvreParticipant(NpcAI ai)
        {
            if (ai == null || CurrentManoeuvre == WingmanManoeuvre.None)
            {
                return false;
            }
            if (CurrentManoeuvre == WingmanManoeuvre.ThachWeave)
            {
                return ai == WeaveWingmanA || ai == WeaveWingmanB;
            }
            if (CurrentManoeuvre == WingmanManoeuvre.Scissors)
            {
                return ai == ScissorsWingmanA || ai == ScissorsWingmanB;
            }
            return true;
        }

        /// <summary>Weave phase for one of the two weaving wingmen
        /// (§6.1): 0 for wingman A, π for wingman B — they cross
        /// each other's path.</summary>
        public static float WeavePhase(NpcAI ai)
        {
            return ai == WeaveWingmanB ? Mathf.PI : 0f;
        }

        /// <summary>Scissors phase for one of the two scissoring
        /// wingmen (§6.2): 0 for wingman A, π for wingman B.</summary>
        public static float ScissorsPhase(NpcAI ai)
        {
            return ai == ScissorsWingmanB ? Mathf.PI : 0f;
        }

        /// <summary>Thach Weave steering point (§6.1): a crisscross
        /// across the player's tail — 30 m behind the player,
        /// oscillating ±40 m laterally, opposite phases for the two
        /// wingmen, so the chaser following the player crosses in
        /// front of one wingman's guns.</summary>
        public static Vector3 WeavePoint(NpcAI self, Vector3 playerPos,
            Vector3 playerForward, float heightAbovePlayer)
        {
            Vector3 flatForward = playerForward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.01f)
            {
                flatForward = Vector3.forward;
            }
            flatForward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, flatForward);
            float lateral = Mathf.Sin(Time.time * WeaveAngularFreq + WeavePhase(self))
                * WeaveAmplitude;
            return playerPos - flatForward * WeaveTrail + right * lateral
                + Vector3.up * heightAbovePlayer;
        }

        /// <summary>Scissors steering point (§6.2, doctrine): a
        /// crossing turn around the midpoint between the player and
        /// the chaser — ±30 m lateral, opposite phases, so the pair
        /// crosses the chaser's path and forces it to overshoot into
        /// their guns.</summary>
        public static Vector3 ScissorsPoint(NpcAI self, Vector3 playerPos,
            Vector3 chaserPos)
        {
            Vector3 mid = (playerPos + chaserPos) * 0.5f;
            Vector3 toChaser = chaserPos - playerPos;
            toChaser.y = 0f;
            if (toChaser.sqrMagnitude < 0.01f)
            {
                toChaser = Vector3.forward;
            }
            toChaser.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, toChaser);
            float lateral = Mathf.Sin(Time.time * ScissorsAngularFreq + ScissorsPhase(self))
                * ScissorsAmplitude;
            return mid + right * lateral;
        }

        /// <summary>Defensive Split point (§6.3, doctrine): the two
        /// groups split 60 m to either side of the player (±30 m
        /// vertical in air/space). Group 0 goes left (and up in
        /// air/space); group 1 goes right (and down).</summary>
        public static Vector3 SplitPointForGroup(int group, Vector3 playerPos,
            Vector3 playerForward, bool inAirOrSpace)
        {
            Vector3 flatForward = playerForward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.01f)
            {
                flatForward = Vector3.forward;
            }
            flatForward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, flatForward);
            float lateral = group == 0 ? -SplitLateral : SplitLateral;
            float vertical = 0f;
            if (inAirOrSpace)
            {
                vertical = group == 0 ? SplitVertical : -SplitVertical;
            }
            return playerPos + right * lateral + Vector3.up * vertical;
        }

        /// <summary>Bracket hold point (§5.2): ahead of the
        /// target's flight path, either side — the squad waits on
        /// the target's escape route and engages when it turns
        /// toward either group.</summary>
        public static Vector3 BracketHoldPoint(int group, Vector3 targetPos,
            Vector3 targetForward)
        {
            Vector3 flatForward = targetForward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.01f)
            {
                flatForward = Vector3.forward;
            }
            flatForward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, flatForward);
            float lateral = group == 0 ? -BracketLateral : BracketLateral;
            return targetPos + flatForward * BracketAhead + right * lateral;
        }

        /// <summary>True when a hostile is in the player's rear cone
        /// — within maxDist and within halfAngle of the player's tail
        /// direction. Used for the Thach Weave / Scissors triggers
        /// (§6.1/§6.2) and tail-watch (§7). The cone is horizontal
        /// (flat forward), so altitude does not matter.</summary>
        private static bool IsInRearCone(Vector3 hostilePos, Vector3 playerPos,
            Vector3 playerForward, float maxDist, float halfAngleDeg)
        {
            Vector3 toHostile = hostilePos - playerPos;
            float dist = toHostile.magnitude;
            if (dist > maxDist || dist < 0.01f)
            {
                return false;
            }
            Vector3 flatForward = playerForward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.01f)
            {
                flatForward = Vector3.forward;
            }
            flatForward.Normalize();
            float dot = Vector3.Dot(toHostile / dist, -flatForward);
            return dot > Mathf.Cos(halfAngleDeg * Mathf.Deg2Rad);
        }

        /// <summary>The nearest hostile in the player's rear cone
        /// (within maxDist, halfAngle of the tail), or null. Wingmen
        /// and dead NPCs are never threats.</summary>
        private static NpcAI NearestRearConeHostile(Vector3 playerPos,
            Vector3 playerForward, float maxDist, float halfAngleDeg)
        {
            NpcAI best = null;
            float bestSq = maxDist * maxDist;
            List<NpcAI> live = NpcSpawner.GetAllLiveNpcs();
            for (int i = 0; i < live.Count; i++)
            {
                NpcAI npc = live[i];
                if (npc == null || npc.IsWingman
                    || npc.CurrentState == NpcState.Dead || !npc.IsHostile)
                {
                    continue;
                }
                if (npc.transform == null)
                {
                    continue;
                }
                Vector3 toNpc = npc.transform.position - playerPos;
                float dSq = toNpc.sqrMagnitude;
                if (dSq >= bestSq)
                {
                    continue;
                }
                if (!IsInRearCone(npc.transform.position, playerPos,
                    playerForward, maxDist, halfAngleDeg))
                {
                    continue;
                }
                bestSq = dSq;
                best = npc;
            }
            return best;
        }

        /// <summary>The nearest hostile to the player within maxDist,
        /// or null. Wingmen and dead NPCs are never threats.</summary>
        private static NpcAI NearestHostileToPlayer(Vector3 playerPos, float maxDist)
        {
            NpcAI best = null;
            float bestSq = maxDist * maxDist;
            List<NpcAI> live = NpcSpawner.GetAllLiveNpcs();
            for (int i = 0; i < live.Count; i++)
            {
                NpcAI npc = live[i];
                if (npc == null || npc.IsWingman
                    || npc.CurrentState == NpcState.Dead || !npc.IsHostile)
                {
                    continue;
                }
                if (npc.transform == null)
                {
                    continue;
                }
                float dSq = (npc.transform.position - playerPos).sqrMagnitude;
                if (dSq < bestSq)
                {
                    bestSq = dSq;
                    best = npc;
                }
            }
            return best;
        }

        /// <summary>The two live wingmen nearest a point (for the
        /// Thach Weave / Scissors pair, §6.1/§6.2). Returns false
        /// when fewer than two wingmen are live.</summary>
        private static bool TwoNearestWingmen(Vector3 point,
            out NpcAI first, out NpcAI second)
        {
            first = null;
            second = null;
            List<NpcAI> live = GetLiveWingmen();
            float bestSq = float.MaxValue;
            float secondSq = float.MaxValue;
            for (int i = 0; i < live.Count; i++)
            {
                NpcAI npc = live[i];
                if (npc == null || npc.transform == null)
                {
                    continue;
                }
                float dSq = (npc.transform.position - point).sqrMagnitude;
                if (dSq < bestSq)
                {
                    second = first;
                    secondSq = bestSq;
                    bestSq = dSq;
                    first = npc;
                }
                else if (dSq < secondSq)
                {
                    secondSq = dSq;
                    second = npc;
                }
            }
            return first != null && second != null;
        }

        /// <summary>Manoeuvre evaluation (#263, §5.4/§6.4, PROPOSAL):
        /// automatic, on a 0.25 s timer. Defensive beats offensive —
        /// the squad defends the lead first, then resumes the attack
        /// order. One defensive manoeuvre at a time: the most urgent
        /// trigger wins (Scissors = a close fast-closing chaser,
        /// then Thach Weave = a chaser in the rear cone, then
        /// Defensive Split = the player is under attack). Offensive
        /// runs only under "Attack my target" with a locked target
        /// and ≥4 live wingmen, priority Sandwich > Bracket >
        /// Pincer. Tail-watch (§7) runs alongside: the hostile on
        /// the player's six is flagged and the HUD warned.</summary>
        private void EvaluateManoeuvres()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null)
            {
                CurrentManoeuvre = WingmanManoeuvre.None;
                ManoeuvreTarget = null;
                SixOClockThreat = null;
                return;
            }
            Vector3 playerPos = gm.PlayerVehicle.transform.position;
            Vector3 playerForward = gm.PlayerVehicle.transform.forward;
            List<NpcAI> live = GetLiveWingmen();
            int liveCount = live.Count;
            if (liveCount == 0)
            {
                CurrentManoeuvre = WingmanManoeuvre.None;
                ManoeuvreTarget = null;
                WeaveWingmanA = null;
                WeaveWingmanB = null;
                ScissorsWingmanA = null;
                ScissorsWingmanB = null;
                SixOClockThreat = null;
                return;
            }

            // ---- Defensive (any order, beats offensive) ----
            // Scissors (§6.2, doctrine): a hostile within 50 m in
            // the rear cone and closing fast — the most urgent
            // trigger. Closing speed from the distance trend.
            NpcAI closeChaser = NearestRearConeHostile(playerPos, playerForward,
                ScissorsDist, ScissorsRearConeHalfAngle);
            if (closeChaser != null && liveCount >= WeaveMinWingmen)
            {
                float dist = Vector3.Distance(closeChaser.transform.position, playerPos);
                float now = Time.time;
                bool closing = true;
                if (scissorsChaser == closeChaser && now > scissorsLastTime)
                {
                    float closingSpeed = (scissorsLastDist - dist) / (now - scissorsLastTime);
                    closing = closingSpeed > ScissorsClosingSpeed;
                }
                scissorsChaser = closeChaser;
                scissorsLastDist = dist;
                scissorsLastTime = now;
                if (closing && TwoNearestWingmen(closeChaser.transform.position,
                    out NpcAI pairA, out NpcAI pairB))
                {
                    CurrentManoeuvre = WingmanManoeuvre.Scissors;
                    ManoeuvreTarget = closeChaser;
                    ScissorsWingmanA = pairA;
                    ScissorsWingmanB = pairB;
                    WeaveWingmanA = null;
                    WeaveWingmanB = null;
                    EvaluateTailWatch(playerPos, playerForward);
                    return;
                }
            }
            else
            {
                scissorsChaser = null;
            }

            // Thach Weave (§6.1): a hostile chasing the player —
            // inside the rear cone (±30° of the tail) within 100 m.
            NpcAI chaser = NearestRearConeHostile(playerPos, playerForward,
                WeaveRearConeDist, WeaveRearConeHalfAngle);
            if (chaser != null && liveCount >= WeaveMinWingmen
                && TwoNearestWingmen(chaser.transform.position,
                    out NpcAI weaveA, out NpcAI weaveB))
            {
                CurrentManoeuvre = WingmanManoeuvre.ThachWeave;
                ManoeuvreTarget = chaser;
                WeaveWingmanA = weaveA;
                WeaveWingmanB = weaveB;
                ScissorsWingmanA = null;
                ScissorsWingmanB = null;
                EvaluateTailWatch(playerPos, playerForward);
                return;
            }

            // Defensive Split (§6.3, doctrine): the player is under
            // attack. There is no "taking fire" timestamp in the
            // tree, so the proxy is a hostile within 40 m of the
            // player — close enough to be shooting. The free group
            // is the half whose split point is further from the
            // attacker (the attacker follows the nearer half).
            NpcAI attacker = NearestHostileToPlayer(playerPos, SplitAttackerDist);
            if (attacker != null && liveCount >= WeaveMinWingmen)
            {
                CurrentManoeuvre = WingmanManoeuvre.DefensiveSplit;
                ManoeuvreTarget = attacker;
                bool inAirOrSpace = gm.PlayerVehicle.IsFlying || JumpGateSystem.IsInSpace;
                Vector3 splitA = SplitPointForGroup(0, playerPos, playerForward, inAirOrSpace);
                Vector3 splitB = SplitPointForGroup(1, playerPos, playerForward, inAirOrSpace);
                float distA = Vector3.Distance(splitA, attacker.transform.position);
                float distB = Vector3.Distance(splitB, attacker.transform.position);
                SplitFreeIsGroupA = distA > distB;
                WeaveWingmanA = null;
                WeaveWingmanB = null;
                ScissorsWingmanA = null;
                ScissorsWingmanB = null;
                EvaluateTailWatch(playerPos, playerForward);
                return;
            }

            // ---- Offensive (Attack my target, ≥4 live, §5.4) ----
            WeaveWingmanA = null;
            WeaveWingmanB = null;
            ScissorsWingmanA = null;
            ScissorsWingmanB = null;
            NpcAI target = null;
            TargetLockSystem tls = TargetLockSystem.Instance;
            if (CurrentOrder == WingmanOrder.AttackMyTarget && tls != null)
            {
                target = tls.LockedNpc;
                // Build #524 (Jesse): no offensive manoeuvre
                // against Vex either — wingmen do not attack him.
                if (target != null
                    && (target.CurrentState == NpcState.Dead || target.IsWingman
                        || target.IsVex))
                {
                    target = null;
                }
            }
            if (target != null && liveCount >= ManoeuvreMinWingmen)
            {
                Vector3 targetPos = target.transform.position;
                float dist = Vector3.Distance(targetPos, playerPos);
                bool inAirOrSpace = gm.PlayerVehicle.IsFlying || JumpGateSystem.IsInSpace;
                float altitudeGap = Mathf.Abs(targetPos.y - playerPos.y);
                // Fleeing (§5.2): the target's distance to the
                // player is opening on this evaluation.
                bool fleeing = false;
                float now = Time.time;
                if (lastLockedTarget == target && now > lastEvalTime)
                {
                    fleeing = dist > lastLockedDist + 1f;
                }
                lastLockedTarget = target;
                lastLockedDist = dist;
                lastEvalTime = now;
                // Priority (§5.4, PROPOSAL): Sandwich > Bracket >
                // Pincer. Sandwich needs air/space (3D) and an
                // altitude gap; in land/water it degrades to Pincer
                // (§5.3, PROPOSAL).
                if (altitudeGap > SandwichAltitudeGap && inAirOrSpace)
                {
                    CurrentManoeuvre = WingmanManoeuvre.Sandwich;
                }
                else if (fleeing)
                {
                    CurrentManoeuvre = WingmanManoeuvre.Bracket;
                }
                else
                {
                    CurrentManoeuvre = WingmanManoeuvre.Pincer;
                }
                ManoeuvreTarget = target;
            }
            else
            {
                CurrentManoeuvre = WingmanManoeuvre.None;
                ManoeuvreTarget = null;
                lastLockedTarget = null;
            }

            EvaluateTailWatch(playerPos, playerForward);
        }

        /// <summary>Tail-watch (§7, PROPOSAL): wingmen prioritize
        /// hostiles in the player's rear cone (±45° of the tail,
        /// within 300 m) — "covers the lead's tail". The nearest
        /// such hostile is flagged as SixOClockThreat (NpcAI reads
        /// it in PickWingmanTarget). When a hostile first enters
        /// the cone, the HUD warns "HOSTILE ON YOUR SIX" — throttled
        /// to once per 15 s, and only while wingmen are live (the
        /// warning is the wingman's lookout, not a radar feature).
        /// The radar-dot flash in the design is NOT implemented —
        /// RadarScope has no per-contact flash, and the radar
        /// already shows hostiles red; the text warning is the
        /// callout. Flagged honestly in BUILD263_NOTES.md §11.</summary>
        private void EvaluateTailWatch(Vector3 playerPos, Vector3 playerForward)
        {
            NpcAI threat = NearestRearConeHostile(playerPos, playerForward,
                TailWatchDist, TailWatchHalfAngle);
            SixOClockThreat = threat;
            if (threat == null)
            {
                lastSixOClockThreat = null;
                return;
            }
            bool isNew = lastSixOClockThreat == null || lastSixOClockThreat != threat
                || lastSixOClockThreat.CurrentState == NpcState.Dead;
            if (isNew && Time.time - lastSixOClockCalloutTime > SixOClockCalloutCooldown)
            {
                lastSixOClockCalloutTime = Time.time;
                lastSixOClockThreat = threat;
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("HOSTILE ON YOUR SIX", 2f);
                }
            }
        }

        /// <summary>Spawn on hangar exit, in Formation (GoF2: they
        /// follow on station exit). Idempotent: a live squad is not
        /// re-spawned. New area = default order Fire at will with
        /// Laser guns (GoF2, galaxian2me). Does not launch while the
        /// garage is open (the SetGarageHidden hook calls this on
        /// close) or with no player vehicle yet.</summary>
        public static void LaunchWingmen()
        {
            EnsureInstance();
            if (!HasWingmen)
            {
                return;
            }
            if (LiveCount > 0)
            {
                return;
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                return;
            }
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null)
            {
                return;
            }
            CurrentOrder = WingmanOrder.FireAtWill;
            CurrentGun = WingmanGun.Laser;
            NpcSpawner spawner = NpcSpawner.InstanceFor(GameManager.CurrentWorld)
                ?? NpcSpawner.Instance;
            if (spawner == null)
            {
                return;
            }
            List<WingmanSaveData> roster = WingmanStore.Roster;
            for (int i = 0; i < roster.Count; i++)
            {
                WingmanSaveData data = roster[i];
                if (data == null || !data.alive)
                {
                    continue;
                }
                WingmanRuntime runtime = new WingmanRuntime();
                runtime.data = data;
                runtime.rosterIndex = i;
                runtime.alive = true;
                spawner.SpawnWingman(runtime);
            }
        }

        /// <summary>Despawn on dock, keep the roster (GoF2: survivors
        /// keep names / faction through docking). The roster entries
        /// stay owned and alive; they launch again on the next hangar
        /// exit. Destroying the GameObjects reports no death
        /// (NpcAI.OnDestroy only unregisters health bars), so a dock
        /// never charges a respawn fee.</summary>
        public static void DockWingmen()
        {
            List<WingmanRuntime> live = NpcSpawner.activeWingmen;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                WingmanRuntime runtime = live[i];
                if (runtime != null && runtime.ai != null && runtime.ai.gameObject != null)
                {
                    Destroy(runtime.ai.gameObject);
                }
                if (runtime != null)
                {
                    runtime.ai = null;
                }
            }
            live.Clear();
        }

        /// <summary>Issue an order to ALL live wingmen at once
        /// (design §5.2, PROPOSAL). NpcAI reads CurrentOrder every
        /// frame, so no per-NPC push is needed.</summary>
        public static void IssueOrder(WingmanOrder order)
        {
            EnsureInstance();
            CurrentOrder = order;
        }

        /// <summary>Switch the squad's guns (GoF2: Use EMP blaster /
        /// Use Laser — only one shows at a time). NpcAI reads
        /// CurrentGun when it fires.</summary>
        public static void SetGun(WingmanGun gun)
        {
            EnsureInstance();
            CurrentGun = gun;
        }

        /// <summary>Re-spawn on Khador jump / world change (GoF2:
        /// wingmen follow via the Khador drive): the squad does not
        /// fly the corridor — it despawns in the old world and
        /// re-spawns in Formation at the arrival point, with the
        /// default order and guns (new area, design §4.2). The
        /// formation persists across the jump (§8, PROPOSAL) — it
        /// is NOT reset to Route; only a fresh load resets it.</summary>
        public static void OnWorldChanged()
        {
            if (!HasWingmen)
            {
                return;
            }
            DockWingmen();
            LaunchWingmen();
        }

        /// <summary>Respawn a destroyed wingman for the fee (design
        /// §4.6, SETTLED by Jesse: respawn for a fee; fee + timing by
        /// Jewel's judgment on the short list — 2,500 cr, half the
        /// 5,000 buy price, paid immediately, wingman rejoins right
        /// away). Returns false when the index is bad or the player
        /// cannot afford it; true when the wingman is alive again
        /// (already alive costs nothing). The fee goes through
        /// GameManager.SpendCredits (the garage's own path) and the
        /// roster persists via the next save (WingmanStore save
        /// hooks), same as every other garage purchase — no
        /// immediate SaveGame, GarageUI buys do not do one either.
        /// An out-of-hangar respawn spawns into the live Formation
        /// immediately; docked, it launches with the squad on the
        /// next hangar exit. Respawning clears the Missing Man
        /// honour for that pilot (§2.7).</summary>
        public static bool RespawnWingman(int rosterIndex)
        {
            EnsureInstance();
            List<WingmanSaveData> roster = WingmanStore.Roster;
            if (rosterIndex < 0 || rosterIndex >= roster.Count)
            {
                return false;
            }
            WingmanSaveData data = roster[rosterIndex];
            if (data == null)
            {
                return false;
            }
            if (data.alive)
            {
                return true;
            }
            GameManager gm = GameManager.Instance;
            if (gm == null)
            {
                return false;
            }
            if (!gm.SpendCredits(WingmanStore.RespawnFee))
            {
                return false;
            }
            WingmanStore.SetWingmanAlive(rosterIndex, true);
            if (rosterIndex == lastDestroyedRosterIndex)
            {
                lastDestroyedRosterIndex = -1;
            }
            if (GarageUI.Instance == null || !GarageUI.Instance.IsOpen)
            {
                NpcSpawner spawner = NpcSpawner.InstanceFor(GameManager.CurrentWorld)
                    ?? NpcSpawner.Instance;
                if (spawner != null)
                {
                    WingmanRuntime runtime = new WingmanRuntime();
                    runtime.data = data;
                    runtime.rosterIndex = rosterIndex;
                    runtime.alive = true;
                    spawner.SpawnWingman(runtime);
                }
            }
            return true;
        }

        /// <summary>Called by NpcAI.Die for a wingman: mark the
        /// roster entry dead (it stays owned — respawn is for the
        /// fee, not automatic) and drop the runtime from the live
        /// list. No ambient respawn is scheduled (wingmen are not
        /// in the spawner's respawn queue). The dead wingman is
        /// recorded for Missing Man (§2.7) — their slot stays empty
        /// until they respawn.</summary>
        public static void OnWingmanDestroyed(WingmanRuntime w)
        {
            if (w == null)
            {
                return;
            }
            w.alive = false;
            if (w.data != null)
            {
                WingmanStore.SetWingmanAlive(w.rosterIndex, false);
            }
            lastDestroyedRosterIndex = w.rosterIndex;
            w.ai = null;
            NpcSpawner.activeWingmen.Remove(w);
        }
    }
}
