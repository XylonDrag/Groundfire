using System;
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Deep Odyssey-style fishing, full loop (2026-12-02, Deep
    /// Odyssey feature part 2 of 3 for Groundfire build #12).
    ///
    /// DEEP'S LOOP, COPIED VERBATIM (DEEP_OCEAN_DESIGN.md §3.3 +
    /// §0.4, from Deep's own files — data/txt/creatures.txt,
    /// goods.txt, equipment.txt ids 15-17, items.lang):
    ///   "steer at a fish, fire the harpoon; the fish flees and you
    ///   follow until it gives up; fishes are caught easier from a
    ///   distance; some fish need a better harpoon."
    ///
    /// HARPOONS (Deep equipment.txt 15-17, verbatim):
    ///   Holorope I    Tolerance 12 m, Paralysis +0%,  4000 ms charge
    ///   F-Traxx 501   Tolerance  9 m, Paralysis +40%, 4000 ms charge
    ///   SMI Paralysator Tolerance 7 m, Paralysis +70%, 4000 ms charge
    /// Tolerance is Deep's aiming tolerance: a bigger number forgives
    /// a worse aim. Here it is the lateral allowance at the target
    /// (allowed aim angle = atan(tolerance / distance)), so the
    /// Holorope is easiest to aim and the Paralysator demands a
    /// steady crosshair, exactly as Deep describes. Paralysis
    /// speeds the stamina drain. The 4000 ms charge is the cooldown
    /// between harpoon shots.
    ///
    /// DIFFICULTY LADDER — GROUNDFIRE ADAPTATION, SAY SO:
    /// Deep's creature stats were NOT established (creatures.txt
    /// rows exist but the field meanings were not decoded — design
    /// doc §7), so there is no per-creature HP to import. The
    /// stamina pools and flee speeds below are a Groundfire ladder
    /// built on the task's easy/medium/hard bands, not Deep numbers:
    ///   easy   (fish swarm, jellyfish): any harpoon, short hunt
    ///   medium (gulper eel, manta, anglerfish, colorsquid, goliath
    ///          shrimp): the Holorope struggles (0.6x drain), the
    ///          F-Traxx 501 and SMI Paralysator are comfortable
    ///   hard   (nautilus, marlin, devilfish, bone shark,
    ///          loricate-turtle, tooth whale): need the F-Traxx 501
    ///          or SMI Paralysator — a Holorope hunt on a hard fish
    ///          ends with the fish breaking free after 12 s, and the
    ///          toast names the harpoon needed.
    ///
    /// DISTANCE RULE (Deep: "fishes are caught easier from a
    /// distance"): while harpooned, the fish's stamina drains
    /// faster the farther it is from the player within range —
    /// 0.6x drain point-blank, 1.5x at max range. Keeping the
    /// crosshair on the fleeing fish adds a further 1.25x.
    ///
    /// SPECIES MAPPING — Groundfire's ambient creatures are generic
    /// fish/sharks/whales (AmbientCreatures.cs, no per-creature
    /// species), so each ambient creature maps to a Deep species by
    /// kind + its stable spawn index, deterministically:
    ///   small fish -> fish swarm / jellyfish (easy), gulper eel /
    ///                 anglerfish / colorsquid / goliath shrimp (medium)
    ///   sharks     -> bone shark / devilfish / marlin (hard)
    ///   whales     -> tooth whale (hard) / manta (medium) /
    ///                 nautilus (hard)
    /// Algae (golden/blue/brown/red/green) and dead fish have no
    /// ambient equivalent — they are NOT catchable here and no new
    /// spawns were invented for them.
    ///
    /// THE FLEE (why LateUpdate): AmbientCreatures.Update re-sets
    /// every creature's position from its orbit each frame, so the
    /// flee is a cumulative offset re-applied in LateUpdate on top
    /// of the fresh orbit position — the fish keeps swimming its
    /// orbit AND pulls away from the player. When a hunt ends
    /// without a catch the offset decays back to zero, so the fish
    /// visibly swims home instead of snapping back. A caught fish
    /// is hidden for 120 s (it was reeled in) and then swims again.
    ///
    /// THE CATCH: 1 t of the matching Deep commodity (3 t for the
    /// tooth whale — Deep's own description says it "fills one's
    /// cargo space amazingly fast"). The commodity is resolved BY
    /// NAME at runtime (Enum.TryParse) because the parallel shop
    /// agent owns CommodityId; if the commodity is not present yet
    /// — or the hold is full — the catch is sold at once for its
    /// Deep goods.txt mid price in credits. The catch is never
    /// lost silently and the code never crashes on a missing enum.
    ///
    /// INTERACTION (AsteroidMining's pattern, copied): the USE edge
    /// (InputProvider.InteractPressed) is read ONLY when it could
    /// be ours — mid-hunt, or aimed at a fish in range — so a press
    /// anywhere else is never stolen. Prompts go through
    /// HUD.ShowMessage. Ocean only: the whole mode is gated on
    /// OceanBuilder.IsInOcean, and any hunt ends on docking, on
    /// leaving the ocean, or on surfacing.
    /// </summary>
    public class OceanFishing : MonoBehaviour
    {
        /// <summary>How far away a fish can be aimed at / harpooned.</summary>
        public const float FishRange = 120f;

        /// <summary>2026-12-12 (build #376, Jesse): underwater, any
        /// sea creature this close to the vehicle is detected and
        /// the FISH option is active — no aiming needed. A catchable
        /// creature inside this range also becomes the FISH target
        /// when nothing is aimed at.</summary>
        public const float SeaCreatureDetectionRange = 50f;

        /// <summary>2026-12-11 (build #349, Jesse): true while the
        /// FISH button should show — a sea creature detected within
        /// SeaCreatureDetectionRange (build #376), aimed at a fish
        /// in range with a harpoon fitted, or while a hunt is
        /// running (tap FISH to stop, mirroring the old USE
        /// behaviour). MobileControls polls this; the current
        /// world's instance refreshes it every Update below.</summary>
        public static bool FishButtonAvailable { get; private set; }

        /// <summary>Build #391 / v383 (Jesse): true while a fish
        /// is hooked — the button reads REEL then (pressing it
        /// reels the fish to the ship), FISH otherwise.
        /// MobileControls polls this with FishButtonAvailable.</summary>
        public static bool ReelButtonAvailable { get; private set; }

        // Build #468 (Jesse): underwater AUTOPILOT auto-fishing.
        // VehicleController sets AutoFishing while strategic
        // autopilot is engaged underwater; this class then hooks
        // the nearest catchable fish in range by itself and reels
        // it in (same harpoon, stamina, break-free, cargo/credits
        // rules as manual FISH/REEL — nothing is caught for free).
        // The target readouts let the autopilot steer toward the
        // fish it is hunting / about to hook.
        public static bool AutoFishing;
        public static bool AutoFishHasTarget { get; private set; }
        public static bool AutoFishHunting { get; private set; }
        public static Vector3 AutoFishTargetPosition { get; private set; }

        // 2026-12-02 (galaxy map, build 18 — Vossk copy): which
        // world's ocean this fishes. Set by OceanBuilder when the
        // instance is added (Terran in Awake, Vossk in
        // BuildVosskWorld). ScanTargets reads the spawner for this
        // world, so the Vossk instance only ever sees Vossk fish —
        // and the Terran one finds no in-range targets in the Vossk
        // ocean anyway (harpoon range 120 m), so two instances are
        // safe. Update already gates on OceanBuilder.IsInOcean
        // (world-aware).
        public WorldId World = WorldId.Terran;

        /// <summary>Hunt breaks when the fish gets this far away.</summary>
        public const float HuntBreakRange = 150f;

        /// <summary>Grace while the fish is beyond HuntBreakRange.</summary>
        private const float HuntBreakGraceSeconds = 3f;

        /// <summary>Deep's harpoon charge time (4000 ms) as the
        /// cooldown between harpoon shots.</summary>
        private const float HarpoonRechargeSeconds = 4f;

        /// <summary>Base stamina drain per second while harpooned
        /// (before paralysis / distance / aim / difficulty factors).</summary>
        private const float BaseDrainPerSecond = 10f;

        /// <summary>Hard fish + weakest harpoon: the fish breaks free
        /// after this long.</summary>
        private const float BreakFreeSeconds = 12f;

        /// <summary>How long a caught fish stays out of the water
        /// before it swims again.</summary>
        private const float CatchHideSeconds = 120f;

        // 2026-12-12 (build #378 — v370 fishing reel-in, Jesse):
        // pressing FISH while a fish is hooked reels it in — the
        // fish then comes slowly toward the player instead of
        // fleeing, until it is caught or gets away (the existing
        // out-of-range and break-free escapes are untouched and
        // still end the approach). Net approach speed, fresh fish
        // to spent fish: a fresh fish fights the line at
        // ReelInMinSpeed, a spent one is drawn in at
        // ReelInMaxSpeed, linear in the stamina fraction left.
        // Reeling draws the fish to ReelCatchRange from the
        // player. Build #393 (Jesse): once a reeled fish gets
        // close to the ship (ReelAutoCatchRange) it auto-catches
        // — no extra press and no exception (the old hard-fish /
        // weakest-harpoon hold-at-the-ship rule is gone; that
        // fish can still break free on the way in, but if it
        // reaches the ship it is caught).
        // Build #391 / v383 (Jesse): reel speeds raised and
        // distance-scaled in TickHunt (a 1.5 m/s draw at 50 m
        // never visibly closed); a spent fish is drawn in at
        // LandingSpeed so the catch visibly comes to the ship
        // instead of vanishing at range.
        private const float ReelInMinSpeed = 3f;
        private const float ReelInMaxSpeed = 8f;
        private const float LandingSpeed = 10f;
        private const float ReelCatchRange = 5f;
        // Build #393 (Jesse): close-to-the-ship auto-catch
        // radius while reeling. Wider than ReelCatchRange so
        // orbit drift, the shore-cancel, or the surface Y clamp
        // can never strand a reeled fish hovering just outside
        // the catch check.
        private const float ReelAutoCatchRange = 10f;

        private const float PromptRepeatSeconds = 5f;

        // 2026-12-12 (build #379 — v371 fishing hint, Jesse: no
        // on-screen prompt to hit FISH again to reel): while a
        // fish is hooked and not yet being reeled, the hint below
        // is shown through the existing prompt system (ShowPrompt
        // -> HUD toast) and repeated every PromptRepeatSeconds
        // until FISH is pressed, the fish is caught, or the hunt
        // ends. The first repeat waits HookedHintDelaySeconds so
        // it never stomps StartHunt's own toasts (the harpoon-
        // fired line, which carries the same hint, and the
        // too-strong-for-the-Holorope warning, which replaces
        // it); the tiring warnings in TickHunt push the next
        // repeat out the same way. The hint deliberately does
        // NOT ride the HUD hunt-distance line: that rect is
        // 320 px wide and the longest distance string already
        // measures 267 px, so a hint suffix would wrap and clip
        // (HUD.cs HuntStatus) — the 1200 px toast holds it whole.
        private const string HookedReelHint =
            "Hooked — press REEL to reel it in (USE to stop)";
        private const float HookedHintDelaySeconds = 4f;

        // 2026-12-13 (build 372, Jesse: after the fish is hooked
        // the game should display whether it is caught or gets
        // away): Catch/EndHunt already toasted the outcome, but
        // HUD.ShowMessage replaces any current toast and the
        // very next Update (hunt over, another fish usually in
        // range) ShowPrompt-ed "Press FISH to fish" over it —
        // the outcome was on screen for about one frame. The
        // outcome now shows through ShowOutcomeToast, which
        // holds fishing prompts off for its full duration.
        private const float OutcomeToastSeconds = 5f;

        // ------------------------------------------------------------------
        // Deep data (verbatim where Deep publishes it)
        // ------------------------------------------------------------------

        private struct HarpoonDef
        {
            public string Name;
            public int Tier;
            public float Tolerance;
            public float ParalysisPct;
        }

        private static readonly HarpoonDef[] Harpoons = new HarpoonDef[]
        {
            // Deep equipment.txt 15-17 (design doc §0.4).
            new HarpoonDef { Name = "Holorope I", Tier = 0, Tolerance = 12f, ParalysisPct = 0f },
            new HarpoonDef { Name = "F-Traxx 501", Tier = 1, Tolerance = 9f, ParalysisPct = 40f },
            new HarpoonDef { Name = "SMI Paralysator", Tier = 2, Tolerance = 7f, ParalysisPct = 70f },
        };

        /// <summary>Difficulty bands per the task: 0 easy, 1 medium,
        /// 2 hard. Stamina / flee speed are the Groundfire ladder
        /// (Deep published no creature stats — see file header).</summary>
        private struct SpeciesDef
        {
            public string DisplayName;
            public string[] CommodityNames;
            public int Difficulty;
            public float Stamina;
            public float FleeSpeed;
            public int MidPriceCr;
            public int Tons;
        }

        // Mid prices are Deep goods.txt (min+max)/2 for the type-0
        // catch rows — the price band is the 6th/7th fields of each
        // row (the 5th field is some other per-good value, not a
        // price; the 6th/7th reading is proven by the PCR-Incubator
        // 5015–14240 and Eclipse 89000 anchors, and is the only
        // reading where every row has min < max): nautilus 44–156,
        // gulper eel 70–255, jellyfish 40–133, manta 65–182, fish
        // swarm 53–138, anglerfish 53–216, devilfish 118–364, marlin
        // 104–283, bone shark 78–208, goliath shrimp 39–122,
        // colorsquid 59–164, loricate-turtle 40–244, tooth whale
        // 22–200. Corrected 2026-12-02 (coordinator): the first
        // version used the 5th/6th fields and underpriced every
        // fallback sale ~4x.
        private static readonly SpeciesDef[] EasyFish = new SpeciesDef[]
        {
            new SpeciesDef { DisplayName = "Fish swarm", CommodityNames = new string[] { "FishSwarm" }, Difficulty = 0, Stamina = 100f, FleeSpeed = 6f, MidPriceCr = 96, Tons = 1 },
            new SpeciesDef { DisplayName = "Jellyfish", CommodityNames = new string[] { "Jellyfish" }, Difficulty = 0, Stamina = 100f, FleeSpeed = 6f, MidPriceCr = 87, Tons = 1 },
            new SpeciesDef { DisplayName = "Gulper eel", CommodityNames = new string[] { "GulperEel" }, Difficulty = 1, Stamina = 200f, FleeSpeed = 9f, MidPriceCr = 163, Tons = 1 },
            new SpeciesDef { DisplayName = "Anglerfish", CommodityNames = new string[] { "Anglerfish" }, Difficulty = 1, Stamina = 200f, FleeSpeed = 9f, MidPriceCr = 135, Tons = 1 },
            new SpeciesDef { DisplayName = "Colorsquid", CommodityNames = new string[] { "Colorsquid", "ColorSquid" }, Difficulty = 1, Stamina = 200f, FleeSpeed = 9f, MidPriceCr = 112, Tons = 1 },
            new SpeciesDef { DisplayName = "Goliath shrimp", CommodityNames = new string[] { "GoliathShrimp" }, Difficulty = 1, Stamina = 200f, FleeSpeed = 9f, MidPriceCr = 81, Tons = 1 },
        };

        private static readonly SpeciesDef[] Sharks = new SpeciesDef[]
        {
            new SpeciesDef { DisplayName = "Bone shark", CommodityNames = new string[] { "BoneShark" }, Difficulty = 2, Stamina = 320f, FleeSpeed = 12f, MidPriceCr = 143, Tons = 1 },
            new SpeciesDef { DisplayName = "Devilfish", CommodityNames = new string[] { "Devilfish" }, Difficulty = 2, Stamina = 320f, FleeSpeed = 12f, MidPriceCr = 241, Tons = 1 },
            new SpeciesDef { DisplayName = "Marlin", CommodityNames = new string[] { "Marlin" }, Difficulty = 2, Stamina = 320f, FleeSpeed = 12f, MidPriceCr = 194, Tons = 1 },
        };

        private static readonly SpeciesDef[] Whales = new SpeciesDef[]
        {
            new SpeciesDef { DisplayName = "Tooth whale", CommodityNames = new string[] { "ToothWhale" }, Difficulty = 2, Stamina = 320f, FleeSpeed = 12f, MidPriceCr = 111, Tons = 3 },
            new SpeciesDef { DisplayName = "Manta", CommodityNames = new string[] { "Manta", "MantaRay" }, Difficulty = 1, Stamina = 200f, FleeSpeed = 9f, MidPriceCr = 124, Tons = 1 },
            new SpeciesDef { DisplayName = "Nautilus", CommodityNames = new string[] { "Nautilus" }, Difficulty = 2, Stamina = 320f, FleeSpeed = 12f, MidPriceCr = 100, Tons = 1 },
            // 2026-12-08 (build #273): Loricate-turtle had no
            // SpeciesDef despite being in the difficulty ladder and
            // goods.txt (row 11, 40-244 cr; CommodityId.LoricateTurtle
            // exists) — so it was uncatchable. MidPriceCr 142 is
            // (40+244)/2. Home: the Whales array (slow, hard,
            // whale-sized). FleeSpeed 12 follows the hard ladder.
            new SpeciesDef { DisplayName = "Loricate-turtle", CommodityNames = new string[] { "LoricateTurtle" }, Difficulty = 2, Stamina = 320f, FleeSpeed = 12f, MidPriceCr = 142, Tons = 1 },
        };

        // ------------------------------------------------------------------
        // State
        // ------------------------------------------------------------------

        private readonly List<Transform> fishTargets = new List<Transform>();
        private bool targetsScanned;
        private float nextTargetScan;

        private Transform huntTarget;
        private SpeciesDef huntSpecies;
        private HarpoonDef huntHarpoon;
        private float huntStamina;
        private float huntTime;
        private float breakFreeTimer;
        private float outOfRangeTimer;
        private float nextFireTime;
        private bool warnedHalf;
        private bool warnedQuarter;
        private Vector3 fleeOffset;
        private Vector3 fleeDirection = Vector3.forward;
        // 2026-12-12 (build #378 — v370 fishing reel-in): true
        // once FISH is pressed mid-hunt; cleared by StartHunt,
        // Catch and EndHunt, so every escape/catch/stop path
        // stops the approach with the hunt.
        private bool reeling;
        // Build #391 / v383: stamina spent — the fish is caught
        // but is drawn visibly to the ship before Catch lands
        // it (never hidden at range). Cleared with reeling.
        private bool landing;
        // Build #397 (Jesse 2026-12-17: "Fishing autocatch not
        // working"): the reel used to steer only the flee OFFSET
        // while AmbientCreatures kept moving the fish's orbit
        // underneath it, and a step into the land rect was
        // cancelled outright — orbit drift plus shore-cancel
        // could hold a reeled fish beyond ReelAutoCatchRange
        // forever, so the 10 m auto-catch never fired. While
        // reeling, the fish now has an absolute reel position
        // that advances straight at the ship every frame
        // (LateUpdate pins the fish to it, orbit ignored), so
        // distance closes monotonically and the auto-catch is
        // guaranteed. Cleared with reeling/landing.
        private bool reelPosValid;
        private Vector3 reelPos;

        // Fish swimming home after an aborted / broken hunt: the
        // flee offset decays to zero instead of snapping back.
        private readonly List<Transform> returningFish = new List<Transform>();
        private readonly List<Vector3> returningOffsets = new List<Vector3>();

        // Caught fish, hidden until they swim again.
        private readonly List<Transform> hiddenFish = new List<Transform>();
        private readonly List<float> hiddenUntil = new List<float>();

        private string lastPrompt;
        private float lastPromptTime;
        // 2026-12-12 (build #379 — v371 fishing hint): when the
        // hooked-fish reel hint may next be prompted. Armed by
        // StartHunt, pushed out by the tiring warnings, and
        // re-armed PromptRepeatSeconds after each showing.
        private float nextHookedHintTime;
        // 2026-12-13 (build 372): fishing prompts are held off
        // until this time so a catch/escape outcome toast gets
        // its full OutcomeToastSeconds on screen (ShowPrompt).
        private float outcomeToastUntil;
        private LineRenderer beam;

        private void Awake()
        {
            BuildBeam();
            WorldData.OnOriginShifted += OnOriginShifted407;
        }

        // Build #407 / v399 (Jesse: floating-origin relayout):
        // cached render positions ride the origin shift.
        private void OnOriginShifted407(float deltaX)
        {
            reelPos.x += deltaX;
        }

        private void OnDestroy()
        {
            WorldData.OnOriginShifted -= OnOriginShifted407;
        }


        public static void ShowToast(string message, float seconds)
        {
            HUD hud = HUD.Instance;
            if (hud != null)
            {
                hud.ShowMessage(message, seconds);
            }
        }

        /// <summary>
        /// 2026-12-08 (build #275, Jesse): write the hooked-fish
        /// distance line (HUD.SetHuntStatus). Guarded on IsCreated
        /// so a hunt ending before the HUD exists never creates a
        /// stray HUD GameObject just to hide a line.
        /// </summary>
        private static void SetHuntDistance(string status)
        {
            if (HUD.IsCreated)
            {
                HUD.Instance.SetHuntStatus(status);
            }
        }

        private void BuildBeam()
        {
            GameObject beamObj = new GameObject("HarpoonLine");
            beamObj.transform.SetParent(transform, false);
            beam = beamObj.AddComponent<LineRenderer>();
            beam.positionCount = 2;
            beam.startWidth = 0.08f;
            beam.endWidth = 0.08f;
            beam.useWorldSpace = true;
            beam.enabled = false;
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }
            if (shader == null)
            {
                return;
            }
            Material mat = new Material(shader);
            mat.SetColor("_BaseColor", new Color(0.6f, 0.9f, 1f, 1f));
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            beam.material = mat;
        }

        private void Update()
        {
            // FishButtonAvailable is NOT cleared here: every
            // world's instance runs Update, and only the current
            // world's instance owns the flag (world gate below).
            // It is cleared on the gm-null path and on every
            // current-world early-out.
            UpdateHiddenFish();
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null)
            {
                AutoFishHasTarget = false;
                AutoFishHunting = false;
                FishButtonAvailable = false;
                ReelButtonAvailable = false;
                SetBeam(false);
                // 2026-12-08 (build #275): no player, no meaningful
                // distance — hide the hunt line. TickHunt re-shows
                // it next frame if the hunt is still live.
                SetHuntDistance(null);
                return;
            }
            Vector3 playerPos = gm.PlayerVehicle.transform.position;
            // 2026-12-12 (build #376): one OceanFishing instance
            // exists per ocean world, all on the OceanBuilder
            // object, and FishButtonAvailable is static — without
            // this gate every instance overwrote the flag each
            // frame (last writer won, usually a world the player
            // is not in) and every instance re-scanned its whole
            // creature list while the player was underwater
            // anywhere. Only the current world's instance runs;
            // a hunt left behind in another world ends here.
            // Void/Mars have no fishing instance of their own, so
            // any instance clears the flag there.
            if (World != GameManager.CurrentWorld)
            {
                if (huntTarget != null)
                {
                    EndHunt(false, "Left the ocean — the "
                        + huntSpecies.DisplayName + " got away!");
                }
                if (GameManager.CurrentWorld == WorldId.Void
                    || GameManager.CurrentWorld == WorldId.Mars)
                {
                    FishButtonAvailable = false;
                ReelButtonAvailable = false;
                }
                SetBeam(false);
                return;
            }
            // 2026-12-06 (build #183 — Jesse: the Void sea is
            // lava, not water): no fishing in the Void world —
            // there are no fish there (no ambient population by
            // spec, build #151), and the position test below
            // (IsInOcean) would otherwise pass for a sub-lava
            // player in Void. A hunt active on entry ends the
            // same way leaving the ocean ends one.
            // 2026-12-06 (build #186 — Martian Prime): no fishing
            // on Mars either — there is no ocean and no fish.
            if (GameManager.CurrentWorld == WorldId.Void
                || GameManager.CurrentWorld == WorldId.Mars)
            {
                if (huntTarget != null)
                {
                    EndHunt(false, "Left the ocean — the "
                        + huntSpecies.DisplayName + " got away!");
                }
                FishButtonAvailable = false;
                ReelButtonAvailable = false;
                SetBeam(false);
                return;
            }
            // Ocean only — surfacing or leaving the ocean ends any
            // hunt (no catch); ground / space / mine never reach here.
            if (!OceanBuilder.IsInOcean(playerPos))
            {
                AutoFishHasTarget = false;
                AutoFishHunting = false;
                if (huntTarget != null)
                {
                    EndHunt(false, "Left the ocean — the "
                        + huntSpecies.DisplayName + " got away!");
                }
                FishButtonAvailable = false;
                ReelButtonAvailable = false;
                SetBeam(false);
                return;
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                if (huntTarget != null)
                {
                    EndHunt(false, "Docked — the " + huntSpecies.DisplayName
                        + " got away!");
                }
                FishButtonAvailable = false;
                ReelButtonAvailable = false;
                SetBeam(false);
                return;
            }
            ScanTargets();
            Transform aimed = null;
            SpeciesDef aimedSpecies = default(SpeciesDef);
            Transform detected = null;
            SpeciesDef detectedSpecies = default(SpeciesDef);
            bool detectedCatchable = false;
            float aimTolerance = 9f;
            HarpoonDef? harpoon = FittedHarpoon();
            if (harpoon.HasValue)
            {
                aimTolerance = harpoon.Value.Tolerance;
            }
            if (huntTarget == null)
            {
                FindFishingTargets(playerPos, aimTolerance,
                    out aimed, out aimedSpecies,
                    out detected, out detectedSpecies,
                    out detectedCatchable);
            }
            // 2026-12-12 (build #376, Jesse): any sea creature
            // within 50 m underwater is detected and FISH is
            // active — ambient fish/sharks/whales/Deep creatures/
            // Vossk kinds/Aquar (FindFishingTargets) plus hostile
            // and neutral water NPCs (submarines; detection only,
            // never a harpoon target). A catchable detected
            // creature is the FISH target when nothing is aimed
            // at; an aimed fish keeps priority, as before.
            bool seaCreatureDetected = detected != null
                || NpcSpawner.HasWaterNpcWithin(World, playerPos,
                    SeaCreatureDetectionRange);
            Transform nearest = aimed;
            SpeciesDef nearestSpecies = aimedSpecies;
            if (nearest == null && detected != null && detectedCatchable)
            {
                nearest = detected;
                nearestSpecies = detectedSpecies;
            }
            // Build #468: auto-fishing is not limited to the
            // camera crosshair or the 50 m detection ring — the
            // nearest catchable fish inside harpoon range is the
            // target, and the autopilot steers to it.
            if (AutoFishing && huntTarget == null && nearest == null)
            {
                nearest = NearestCatchable(playerPos, FishRange,
                    out nearestSpecies);
            }
            AutoFishHunting = huntTarget != null;
            AutoFishHasTarget = huntTarget != null || nearest != null;
            if (huntTarget != null)
            {
                AutoFishTargetPosition = reeling && reelPosValid
                    ? reelPos : huntTarget.position;
            }
            else if (nearest != null)
            {
                AutoFishTargetPosition = nearest.position;
            }
            // USE is a single-consume edge shared with GarageZone
            // and DialogueUI: only read it when it could be ours
            // (hunting, or a fish target in range), so a press
            // anywhere else is never stolen. Fish schools sit 90+
            // m from the nearest garage, so the prompts cannot
            // overlap either.
            FishButtonAvailable = huntTarget != null
                || seaCreatureDetected
                || (aimed != null && harpoon.HasValue);
            ReelButtonAvailable = huntTarget != null;
            bool interact = false;
            bool fishPressed = false;
            if (huntTarget != null || nearest != null)
            {
                // FISH is the dedicated button (build #349); USE
                // still works too. Read both only when fishing
                // could consume the press. They are read
                // separately (not OR-ed into one edge) since
                // 2026-12-12 (build #378 — v370 fishing reel-in):
                // mid-hunt FISH reels the fish in while USE still
                // stops the hunt; starting a hunt accepts either.
                fishPressed = InputProvider.FishPressed;
                interact = InputProvider.InteractPressed;
            }
            else if (seaCreatureDetected)
            {
                // Detection only (Aquar / water NPC): FISH is
                // active and its press is ours to answer, but USE
                // is never stolen for a non-catchable contact.
                fishPressed = InputProvider.FishPressed;
            }
            if (huntTarget != null)
            {
                if (interact && !AutoFishing)
                {
                    EndHunt(false, "Fishing stopped — the "
                        + huntSpecies.DisplayName + " got away!");
                    return;
                }
                // Build #468: auto-fishing reels by itself.
                if (AutoFishing && !reeling)
                {
                    reeling = true;
                    reelPos = huntTarget.position;
                    reelPosValid = true;
                }
                // 2026-12-12 (build #378 — v370 fishing reel-in,
                // Jesse): pressing FISH while hooked reels the
                // fish slowly toward the player (TickHunt) until
                // it is caught or gets away. FISH is a tap edge
                // (no held state on the button), so one press
                // starts the reel and it runs for the rest of the
                // hunt; USE above still stops fishing outright.
                // 2026-12-12 (build #379 — v371 fishing hint,
                // Jesse: no on-screen prompt to hit FISH again to
                // reel): the v370 note here said the HUD distance
                // line counting down was the feedback — Jesse
                // never saw a hint, so while hooked and not yet
                // reeling the reel hint is prompted on screen
                // (ShowPrompt, repeated — see HookedReelHint),
                // and starting the reel confirms itself with a
                // toast instead of leaving the player to infer
                // it from the distance line.
                if (fishPressed && !reeling)
                {
                    reeling = true;
                    reelPos = huntTarget.position;
                    reelPosValid = true;
                    ShowToast("Reeling in the "
                        + huntSpecies.DisplayName + "…", 2f);
                }
                else if (!reeling && Time.time >= nextHookedHintTime)
                {
                    ShowPrompt(HookedReelHint, huntTarget);
                    nextHookedHintTime =
                        Time.time + PromptRepeatSeconds;
                }
                TickHunt(Time.deltaTime, playerPos);
                return;
            }
            if (nearest == null)
            {
                if (seaCreatureDetected)
                {
                    ShowPrompt("Sea creature detected within 50 m",
                        detected);
                    if (fishPressed && !DialogueUI.IsDialogueOpen)
                    {
                        ShowToast("Sea creature detected — no catchable fish in range.", 3f);
                    }
                }
                return;
            }
            if (!harpoon.HasValue)
            {
                // Deep's own wording for fishing without a harpoon.
                ShowPrompt(AutoFishing
                    ? "Autopilot fishing needs a harpoon fitted"
                    : "No harpoon fitted", nearest);
                return;
            }
            if (!AutoFishing)
            {
                ShowPrompt("Press FISH to fish — " + nearestSpecies.DisplayName, nearest);
            }
            if ((AutoFishing || interact || fishPressed) && !DialogueUI.IsDialogueOpen)
            {
                if (Time.time < nextFireTime)
                {
                    ShowToast("Harpoon recharging…", 2f);
                    return;
                }
                StartHunt(nearest, nearestSpecies, harpoon.Value);
            }
        }

        /// <summary>LateUpdate runs after AmbientCreatures.Update, so
        /// the flee offset lands on top of the fresh orbit position
        /// instead of being overwritten by it (see file header).</summary>
        private void LateUpdate()
        {
            if (huntTarget != null)
            {
                if (reeling && reelPosValid)
                {
                    // Build #397: pin the reeled fish to its
                    // absolute reel position — the ambient orbit
                    // no longer drags it away from the ship.
                    huntTarget.position = reelPos;
                }
                else
                {
                    huntTarget.position += fleeOffset;
                }
                // 2026-12-10 (build #331 — Jesse: sharks flying in
                // the air over land in v324): the flee offset is a
                // stale displacement from an older orbit position —
                // as the orbit rises in its dive cycle the sum can
                // lift the fish above the surface, and the v324 X/Z
                // clamp in AmbientCreatures cannot fix a Y set after
                // Update. A water creature never sits above the
                // surface: pin it back under. The offset itself is
                // left alone (TickHunt keeps steering it); only the
                // rendered height is capped, so the fish can still
                // dive deep — it just cannot leave the water.
                Vector3 hp = huntTarget.position;
                hp.y = Mathf.Min(hp.y, OceanBuilder.WaterY - 2f);
                huntTarget.position = hp;
                huntTarget.rotation = Quaternion.Euler(0f,
                    Mathf.Atan2(fleeDirection.x, fleeDirection.z) * Mathf.Rad2Deg, 0f);
                UpdateBeam(huntTarget);
            }
            for (int i = returningFish.Count - 1; i >= 0; i--)
            {
                Transform t = returningFish[i];
                if (t == null)
                {
                    returningFish.RemoveAt(i);
                    returningOffsets.RemoveAt(i);
                    continue;
                }
                Vector3 offset = returningOffsets[i];
                offset = Vector3.MoveTowards(offset, Vector3.zero, 15f * Time.deltaTime);
                t.position += offset;
                // 2026-12-10 (build #331): same pin as the hunt
                // target — a returning fish's offset is stale (it
                // was computed against an older, deeper orbit), so
                // as the orbit rises the sum can put the fish in the
                // air over land, and the offset only decays over
                // seconds (not at all in PhotoMode, where deltaTime
                // is 0). Never above the surface.
                Vector3 rp = t.position;
                rp.y = Mathf.Min(rp.y, OceanBuilder.WaterY - 2f);
                t.position = rp;
                if (offset.sqrMagnitude < 0.01f)
                {
                    returningFish.RemoveAt(i);
                    returningOffsets.RemoveAt(i);
                }
                else
                {
                    returningOffsets[i] = offset;
                }
            }
        }

        // ------------------------------------------------------------------
        // Targets (ambient creatures have no colliders, so aiming is
        // angular: the ray from the crosshair must pass within the
        // harpoon's tolerance of the creature — see file header)
        // ------------------------------------------------------------------

        private void ScanTargets()
        {
            if (targetsScanned && Time.time < nextTargetScan)
            {
                return;
            }
            nextTargetScan = Time.time + 5f;
            CreatureSpawner spawner = CreatureSpawner.InstanceFor(World);
            if (spawner == null)
            {
                return;
            }
            Transform[] all = spawner.GetComponentsInChildren<Transform>(true);
            fishTargets.Clear();
            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i];
                if (t == null || t == spawner.transform)
                {
                    continue;
                }
                string n = t.name;
                if (n.StartsWith("Creature_Fish", StringComparison.Ordinal)
                    || n.StartsWith("Creature_Shark", StringComparison.Ordinal)
                    || n.StartsWith("Creature_Whale", StringComparison.Ordinal)
                    // 2026-12-12 (build #376, Jesse: any sea
                    // creature within 50 m detected): the Vossk
                    // kinds are catchable now (SpeciesFor maps
                    // them), and the Aquar is detection-only (no
                    // SpeciesDef — it is not a Deep catch good).
                    // Algae are plants, not creatures: excluded.
                    // Ambient submersibles are craft: excluded
                    // (water NPC submarines detect via
                    // NpcSpawner.HasWaterNpcWithin instead).
                    || n.StartsWith("Creature_VosskFish", StringComparison.Ordinal)
                    || n.StartsWith("Creature_VosskAngler", StringComparison.Ordinal)
                    || n.StartsWith("Creature_VosskWhale", StringComparison.Ordinal)
                    || n.StartsWith("Creature_DeepAquar", StringComparison.Ordinal)
                    // 2026-12-08 (build #273): Deep sea creatures —
                    // one branch per new catchable kind. DeepAquar
                    // and the 5 algae have no fishing mapping (the
                    // Aquar is not a Deep catch good; algae are not
                    // catchable). Vossk kinds matched since
                    // build #376 (see above).
                    || n.StartsWith("Creature_DeepFishSwarm", StringComparison.Ordinal)
                    || n.StartsWith("Creature_DeepAnglerfish", StringComparison.Ordinal)
                    || n.StartsWith("Creature_DeepDevilfish", StringComparison.Ordinal)
                    || n.StartsWith("Creature_DeepMarlin", StringComparison.Ordinal)
                    || n.StartsWith("Creature_DeepJellyfish", StringComparison.Ordinal)
                    || n.StartsWith("Creature_DeepNautilus", StringComparison.Ordinal)
                    || n.StartsWith("Creature_DeepManta", StringComparison.Ordinal)
                    || n.StartsWith("Creature_DeepGulperEel", StringComparison.Ordinal)
                    || n.StartsWith("Creature_DeepColorsquid", StringComparison.Ordinal)
                    || n.StartsWith("Creature_DeepGoliathShrimp", StringComparison.Ordinal)
                    || n.StartsWith("Creature_DeepLoricateTurtle", StringComparison.Ordinal))
                {
                    fishTargets.Add(t);
                }
            }
            targetsScanned = true;
        }

        private static int SpawnIndexOf(Transform t)
        {
            string n = t.name;
            int cut = n.LastIndexOf('_');
            if (cut < 0 || cut + 1 >= n.Length)
            {
                return 0;
            }
            int index;
            if (int.TryParse(n.Substring(cut + 1), out index))
            {
                return index;
            }
            return 0;
        }

        private static bool SpeciesFor(Transform t, out SpeciesDef species)
        {
            string n = t.name;
            int index = SpawnIndexOf(t);
            if (n.StartsWith("Creature_Fish", StringComparison.Ordinal))
            {
                species = EasyFish[index % EasyFish.Length];
                return true;
            }
            if (n.StartsWith("Creature_Shark", StringComparison.Ordinal))
            {
                species = Sharks[index % Sharks.Length];
                return true;
            }
            if (n.StartsWith("Creature_Whale", StringComparison.Ordinal))
            {
                species = Whales[index % Whales.Length];
                return true;
            }
            // 2026-12-12 (build #376): Vossk kinds map onto the
            // same ladders as their Terran counterparts (fish /
            // shark / whale roles), so Vossk fishing and the 50 m
            // detection target work there. Display names stay the
            // ladder species names, as with generic Fish/Shark/
            // Whale. DeepAquar deliberately has no mapping:
            // detection-only.
            if (n.StartsWith("Creature_VosskFish", StringComparison.Ordinal))
            {
                species = EasyFish[index % EasyFish.Length];
                return true;
            }
            if (n.StartsWith("Creature_VosskAngler", StringComparison.Ordinal))
            {
                species = Sharks[index % Sharks.Length];
                return true;
            }
            if (n.StartsWith("Creature_VosskWhale", StringComparison.Ordinal))
            {
                species = Whales[index % Whales.Length];
                return true;
            }
            // 2026-12-08 (build #273): Deep sea creatures map 1:1
            // to their SpeciesDef (no index-modulo — the modulo
            // trick exists only because one generic kind stood in
            // for many species; with real kinds the mapping is
            // exact). EasyFish/Sharks/Whales indices are the
            // existing arrays above: Fish swarm 0, Jellyfish 1,
            // Gulper eel 2, Anglerfish 3, Colorsquid 4, Goliath
            // shrimp 5; Devilfish Sharks[1], Marlin Sharks[2];
            // Manta Whales[1], Nautilus Whales[2], Loricate-turtle
            // Whales[3]. DeepAquar and the algae have no mapping.
            if (n.StartsWith("Creature_DeepFishSwarm", StringComparison.Ordinal))
            {
                species = EasyFish[0]; // Fish swarm
                return true;
            }
            if (n.StartsWith("Creature_DeepJellyfish", StringComparison.Ordinal))
            {
                species = EasyFish[1]; // Jellyfish
                return true;
            }
            if (n.StartsWith("Creature_DeepGulperEel", StringComparison.Ordinal))
            {
                species = EasyFish[2]; // Gulper eel
                return true;
            }
            if (n.StartsWith("Creature_DeepAnglerfish", StringComparison.Ordinal))
            {
                species = EasyFish[3]; // Anglerfish
                return true;
            }
            if (n.StartsWith("Creature_DeepColorsquid", StringComparison.Ordinal))
            {
                species = EasyFish[4]; // Colorsquid
                return true;
            }
            if (n.StartsWith("Creature_DeepGoliathShrimp", StringComparison.Ordinal))
            {
                species = EasyFish[5]; // Goliath shrimp
                return true;
            }
            if (n.StartsWith("Creature_DeepDevilfish", StringComparison.Ordinal))
            {
                species = Sharks[1]; // Devilfish
                return true;
            }
            if (n.StartsWith("Creature_DeepMarlin", StringComparison.Ordinal))
            {
                species = Sharks[2]; // Marlin
                return true;
            }
            if (n.StartsWith("Creature_DeepManta", StringComparison.Ordinal))
            {
                species = Whales[1]; // Manta
                return true;
            }
            if (n.StartsWith("Creature_DeepNautilus", StringComparison.Ordinal))
            {
                species = Whales[2]; // Nautilus
                return true;
            }
            if (n.StartsWith("Creature_DeepLoricateTurtle", StringComparison.Ordinal))
            {
                species = Whales[3]; // Loricate-turtle
                return true;
            }
            species = default(SpeciesDef);
            return false;
        }

        private bool IsHidden(Transform t)
        {
            return hiddenFish.Contains(t);
        }

        /// <summary>Build #468: nearest catchable fish within
        /// range in ANY direction (auto-fishing target pick).</summary>
        private Transform NearestCatchable(Vector3 playerPos,
            float range, out SpeciesDef species)
        {
            species = default(SpeciesDef);
            Transform best = null;
            float bestSq = range * range;
            for (int i = 0; i < fishTargets.Count; i++)
            {
                Transform t = fishTargets[i];
                if (t == null || IsHidden(t))
                {
                    continue;
                }
                float dSq = (t.position - playerPos).sqrMagnitude;
                if (dSq >= bestSq)
                {
                    continue;
                }
                SpeciesDef s;
                if (!SpeciesFor(t, out s))
                {
                    continue;
                }
                best = t;
                species = s;
                bestSq = dSq;
            }
            return best;
        }

        /// <summary>
        /// One pass over the scanned sea-creature list (rebuilt
        /// every 5 s by ScanTargets; positions read live here)
        /// answering both questions Update asks every frame:
        /// the nearest AIMED catchable fish within FishRange
        /// (the pre-#376 harpoon rule, unchanged), and the
        /// nearest DETECTED sea creature within
        /// SeaCreatureDetectionRange of the vehicle (build #376,
        /// Jesse — any direction, no aiming). Squared distances
        /// throughout; no allocation. A detected creature with
        /// no SpeciesDef (Aquar) reports detectedCatchable false.
        /// Caught/hidden fish never count for either.
        /// </summary>
        private void FindFishingTargets(Vector3 playerPos, float tolerance,
            out Transform aimed, out SpeciesDef aimedSpecies,
            out Transform detected, out SpeciesDef detectedSpecies,
            out bool detectedCatchable)
        {
            aimed = null;
            aimedSpecies = default(SpeciesDef);
            detected = null;
            detectedSpecies = default(SpeciesDef);
            detectedCatchable = false;
            Camera cam = Camera.main;
            Ray ray = default(Ray);
            bool haveRay = cam != null;
            if (haveRay)
            {
                Vector2 vp = MobileControls.ManualAimOn
                    ? MobileControls.ManualAimViewport
                    : new Vector2(0.5f, 0.5f);
                ray = cam.ViewportPointToRay(new Vector3(vp.x, vp.y, 0f));
            }
            float fishRangeSq = FishRange * FishRange;
            float detectionRangeSq =
                SeaCreatureDetectionRange * SeaCreatureDetectionRange;
            float bestAimedDistSq = float.MaxValue;
            float bestDetectedDistSq = float.MaxValue;
            for (int i = 0; i < fishTargets.Count; i++)
            {
                Transform t = fishTargets[i];
                if (t == null || IsHidden(t))
                {
                    continue;
                }
                Vector3 pos = t.position;
                float detectedDistSq = (pos - playerPos).sqrMagnitude;
                if (detectedDistSq <= detectionRangeSq
                    && detectedDistSq < bestDetectedDistSq)
                {
                    SpeciesDef s;
                    detectedCatchable = SpeciesFor(t, out s);
                    detected = t;
                    detectedSpecies = s;
                    bestDetectedDistSq = detectedDistSq;
                }
                if (!haveRay)
                {
                    continue;
                }
                Vector3 toFish = pos - ray.origin;
                float distSq = toFish.sqrMagnitude;
                if (distSq > fishRangeSq || distSq < 0.25f
                    || distSq >= bestAimedDistSq)
                {
                    continue;
                }
                float dist = Mathf.Sqrt(distSq);
                float angle = Vector3.Angle(ray.direction, toFish / dist);
                float allowed = Mathf.Atan2(tolerance, dist) * Mathf.Rad2Deg;
                if (angle > allowed)
                {
                    continue;
                }
                SpeciesDef species;
                if (!SpeciesFor(t, out species))
                {
                    continue;
                }
                aimed = t;
                aimedSpecies = species;
                bestAimedDistSq = distSq;
            }
        }

        private bool AimHitsTarget(Transform target, float tolerance)
        {
            Camera cam = Camera.main;
            if (cam == null || target == null)
            {
                return false;
            }
            Vector2 vp = MobileControls.ManualAimOn
                ? MobileControls.ManualAimViewport
                : new Vector2(0.5f, 0.5f);
            Ray ray = cam.ViewportPointToRay(new Vector3(vp.x, vp.y, 0f));
            Vector3 toFish = target.position - ray.origin;
            float dist = toFish.magnitude;
            if (dist < 0.5f)
            {
                return false;
            }
            float angle = Vector3.Angle(ray.direction, toFish / dist);
            return angle <= Mathf.Atan2(tolerance, dist) * Mathf.Rad2Deg;
        }

        // ------------------------------------------------------------------
        // Harpoons (looked up BY NAME at runtime — the parallel shop
        // agent owns EquipmentCatalogue, so no category or id is
        // assumed; any fitted def named Holorope I / F-Traxx 501 /
        // SMI Paralysator counts)
        // ------------------------------------------------------------------

        private HarpoonDef? FittedHarpoon()
        {
            List<string> fitted = EquipmentLoadoutStore.FittedIds(
                EquipmentLoadoutStore.KeyForCurrentVehicle());
            if (fitted == null || fitted.Count == 0)
            {
                return null;
            }
            HarpoonDef? best = null;
            for (int i = 0; i < fitted.Count; i++)
            {
                EquipmentDef def = EquipmentCatalogue.Find(fitted[i]);
                if (def == null || string.IsNullOrEmpty(def.Name))
                {
                    continue;
                }
                for (int h = 0; h < Harpoons.Length; h++)
                {
                    if (string.Equals(def.Name, Harpoons[h].Name,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        if (!best.HasValue || Harpoons[h].Tier > best.Value.Tier)
                        {
                            best = Harpoons[h];
                        }
                    }
                }
            }
            return best;
        }

        // ------------------------------------------------------------------
        // The hunt
        // ------------------------------------------------------------------

        private void StartHunt(Transform target, SpeciesDef species, HarpoonDef harpoon)
        {
            // A fish that was swimming home keeps its remaining
            // offset — it does not snap back to its orbit.
            int returning = returningFish.IndexOf(target);
            if (returning >= 0)
            {
                fleeOffset = returningOffsets[returning];
                returningFish.RemoveAt(returning);
                returningOffsets.RemoveAt(returning);
            }
            else
            {
                fleeOffset = Vector3.zero;
            }
            huntTarget = target;
            huntSpecies = species;
            huntHarpoon = harpoon;
            // 2026-12-12 (build #378 — v370 fishing reel-in): a
            // fresh hook flees as before until FISH is pressed.
            reeling = false;
            landing = false;
            reelPosValid = false;
            huntStamina = species.Stamina;
            huntTime = 0f;
            breakFreeTimer = 0f;
            outOfRangeTimer = 0f;
            warnedHalf = false;
            warnedQuarter = false;
            fleeDirection = (target.position
                - GameManager.Instance.PlayerVehicle.transform.position).normalized;
            if (fleeDirection.sqrMagnitude < 0.01f)
            {
                fleeDirection = Vector3.forward;
            }
            // 2026-12-12 (build #379 — v371 fishing hint): the
            // hook toast itself names the reel-in press, and the
            // repeating HookedReelHint prompt is armed behind it
            // (HookedHintDelaySeconds = this toast's 4 s, so the
            // prompt never replaces it — or the too-strong
            // warning below, which replaces this toast and would
            // otherwise take the hint with it).
            nextHookedHintTime = Time.time + HookedHintDelaySeconds;
            ShowToast(AutoFishing
                ? "Autopilot harpooned the " + species.DisplayName
                    + " — reeling it in."
                : "Harpoon fired — press REEL to reel the "
                    + species.DisplayName
                    + " to your ship, or follow it until it gives up. It tires faster further away.", 4f);
            if (species.Difficulty == 2 && harpoon.Tier == 0)
            {
                ShowToast("The " + species.DisplayName
                    + " is too strong for the Holorope I — it may break free!", 4f);
            }
        }

        private void TickHunt(float dt, Vector3 playerPos)
        {
            Transform target = huntTarget;
            if (target == null || IsHidden(target))
            {
                EndHunt(false, "The " + huntSpecies.DisplayName
                    + " got away!");
                return;
            }
            huntTime += dt;
            // transform.position is the orbit position plus last
            // frame's LateUpdate offset (a one-frame lag at most) —
            // do NOT add fleeOffset again here; LateUpdate applies
            // the full cumulative offset to the fresh orbit position.
            Vector3 targetPos = target.position;
            if (reeling && reelPosValid)
            {
                targetPos = reelPos;
            }
            float dist = Vector3.Distance(playerPos, targetPos);
            if (dist > HuntBreakRange)
            {
                outOfRangeTimer += dt;
                if (outOfRangeTimer > HuntBreakGraceSeconds)
                {
                    EndHunt(false, "The " + huntSpecies.DisplayName
                        + " got away — out of range!");
                    return;
                }
            }
            else
            {
                outOfRangeTimer = 0f;
            }
            // Build #393 (Jesse): a reeled fish that gets close
            // to the ship auto-catches — checked first, on the
            // fish's actual distance, so no break-free, stamina,
            // shore-cancel, or orbit-drift frame can snatch it
            // away at the ship. Applies to every species and
            // harpoon, landing included (landing forces reeling).
            if (reeling && dist <= ReelAutoCatchRange)
            {
                Catch();
                return;
            }
            // The fish flees away from the player, with a slow
            // vertical wander; it tires as its stamina drains, so
            // the flee slows and the player closes in. Clamped to
            // the water column, and steered away from the land
            // rect so it never beaches itself on the mainland.
            Vector3 away = targetPos - playerPos;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f)
            {
                away = fleeDirection;
            }
            away.Normalize();
            Vector3 step;
            Vector3 next;
            if (reeling)
            {
                // 2026-12-12 (build #378 — v370 fishing reel-in,
                // Jesse): while reeling, the hooked fish comes
                // slowly toward the player instead of fleeing —
                // the flee step is replaced, not subtracted, so
                // the approach speed below is the net speed (the
                // ambient orbit still drifts underneath it, as it
                // does under the flee offset). A fresh fish fights
                // the line at ReelInMinSpeed; as its stamina
                // drains it is drawn in faster, up to
                // ReelInMaxSpeed when spent. The step is capped
                // so the fish stops at ReelCatchRange instead of
                // passing through the player, and a step that
                // would cross into the land rect is cancelled
                // (held at the shore) rather than beaching the
                // fish. Facing stays away from the player below:
                // it is being pulled in, still struggling outward.
                float staminaFraction = Mathf.Clamp01(
                    huntStamina / huntSpecies.Stamina);
                float reelSpeed = Mathf.Lerp(ReelInMaxSpeed,
                    ReelInMinSpeed, staminaFraction);
                // Build #391 / v383: far fish draw in fast
                // enough to SEE closing (15% of the distance
                // per second, capped); a spent fish lands at
                // LandingSpeed.
                reelSpeed = Mathf.Max(reelSpeed,
                    Mathf.Clamp(dist * 0.15f, 0f, LandingSpeed));
                if (landing)
                {
                    reelSpeed = Mathf.Max(reelSpeed, LandingSpeed);
                }
                float stepLength = Mathf.Min(reelSpeed * dt,
                    Mathf.Max(0f, dist - ReelCatchRange));
                step = dist > 0.01f
                    ? (playerPos - targetPos) / dist * stepLength
                    : Vector3.zero;
                next = targetPos + step;
                if (!OceanBuilder.IsInOcean(next)
                    && next.y < OceanBuilder.WaterY)
                {
                    // Build #397: never cancel the whole step —
                    // that stranded reeled fish at the shore
                    // beyond auto-catch range. Slide along the
                    // shore toward the ship instead; the ship is
                    // in the ocean, so the slide still closes.
                    Vector3 slideX = new Vector3(targetPos.x, next.y, next.z);
                    Vector3 slideZ = new Vector3(next.x, next.y, targetPos.z);
                    if (OceanBuilder.IsInOcean(slideX)
                        || slideX.y >= OceanBuilder.WaterY)
                    {
                        next = slideX;
                    }
                    else if (OceanBuilder.IsInOcean(slideZ)
                        || slideZ.y >= OceanBuilder.WaterY)
                    {
                        next = slideZ;
                    }
                    else
                    {
                        // Cornered at the rect corner: keep the
                        // vertical part of the step so the fish
                        // still rises/closes on the ship.
                        next = new Vector3(targetPos.x, next.y, targetPos.z);
                    }
                    step = next - targetPos;
                }
            }
            else
            {
                float wander = Mathf.Sin(huntTime * 0.7f) * 0.35f;
                Vector3 dir = (away + Vector3.up * wander).normalized;
                step = dir * huntSpecies.FleeSpeed
                    * (0.45f + 0.55f * Mathf.Clamp01(huntStamina / huntSpecies.Stamina)) * dt;
                next = targetPos + step;
                if (!OceanBuilder.IsInOcean(next) && next.y < OceanBuilder.WaterY)
                {
                    // Would cross into the land rect — turn along the
                    // shore instead of beaching.
                    Vector3 side = new Vector3(-away.z, 0f, away.x);
                    next = targetPos + side * step.magnitude;
                    if (!OceanBuilder.IsInOcean(next) && next.y < OceanBuilder.WaterY)
                    {
                        next = targetPos - side * step.magnitude;
                    }
                    step = next - targetPos;
                }
            }
            next.y = Mathf.Clamp(next.y, -9500f, OceanBuilder.WaterY - 2f);
            step = next - targetPos;
            fleeOffset += step;
            if (reeling)
            {
                // Build #397: absolute reel position (see field
                // note). Also seed it when landing forces reeling
                // without a REEL press.
                reelPos = next;
                reelPosValid = true;
            }
            if (reeling)
            {
                fleeDirection = away;
            }
            else if (step.sqrMagnitude > 0.0001f)
            {
                fleeDirection = step.normalized;
            }
            // Stamina: Deep's distance bonus — farther within range
            // drains faster (0.6x point-blank, 1.5x at max range);
            // keeping the crosshair on the fish adds 1.25x; the
            // harpoon's Paralysis adds its +% (Holorope +0%,
            // F-Traxx +40%, SMI +70%). A too-weak harpoon on a
            // medium fish only struggles (0.6x drain).
            float distanceFactor = 0.6f + 0.9f * Mathf.Clamp01(dist / FishRange);
            float aimBonus = AimHitsTarget(target, huntHarpoon.Tolerance) ? 1.25f : 1f;
            float harpoonFactor = 1f + huntHarpoon.ParalysisPct / 100f;
            float difficultyFactor = 1f;
            if (huntSpecies.Difficulty == 1 && huntHarpoon.Tier == 0)
            {
                difficultyFactor = 0.6f;
            }
            float drain = BaseDrainPerSecond * harpoonFactor
                * distanceFactor * aimBonus * difficultyFactor;
            huntStamina -= drain * dt;
            if (!warnedHalf && huntStamina <= huntSpecies.Stamina * 0.5f)
            {
                warnedHalf = true;
                ShowToast("The " + huntSpecies.DisplayName + " is tiring…", 3f);
                // 2026-12-12 (build #379 — v371 fishing hint):
                // the repeating reel hint must not replace this
                // warning before it has had its 3 s on screen.
                nextHookedHintTime = Mathf.Max(nextHookedHintTime,
                    Time.time + PromptRepeatSeconds);
            }
            if (!warnedQuarter && huntStamina <= huntSpecies.Stamina * 0.25f)
            {
                warnedQuarter = true;
                ShowToast("The " + huntSpecies.DisplayName + " is almost spent — keep after it!", 3f);
                nextHookedHintTime = Mathf.Max(nextHookedHintTime,
                    Time.time + PromptRepeatSeconds);
            }
            // A hard fish on the weakest harpoon breaks free.
            if (huntSpecies.Difficulty == 2 && huntHarpoon.Tier == 0)
            {
                breakFreeTimer += dt;
                if (breakFreeTimer >= BreakFreeSeconds)
                {
                    EndHunt(false, "The " + huntSpecies.DisplayName
                        + " broke free and got away — you need at least a F-Traxx 501 harpoon!");
                    return;
                }
            }
            if (huntStamina <= 0f && !landing)
            {
                // Build #391 / v383 (Jesse): a spent fish is
                // caught, but it comes VISIBLY to the ship
                // first — landing draws it in (reeling forced)
                // and the auto-catch above fires when it gets
                // close to the ship (build #393, Jesse),
                // instead of the fish vanishing at range. A
                // hard fish on the weakest harpoon races its
                // break-free timer on the way in, same as any
                // other fish.
                landing = true;
                reeling = true;
                ShowToast("The " + huntSpecies.DisplayName
                    + " is caught — reeling it to the ship…", 3f);
            }
            // Build #393 (Jesse): the frame a reeled fish gets
            // close to the ship is the frame it auto-catches —
            // measured after this frame's step as well as
            // before it (early check above), every species and
            // harpoon, no extra press.
            if (reeling
                && Vector3.Distance(playerPos, next)
                    <= ReelAutoCatchRange)
            {
                Catch();
                return;
            }
            // 2026-12-08 (build #275, Jesse): show the live distance
            // to the hooked fish — the same dist the break-range and
            // drain rules above use, from the fish's current position
            // (orbit + last frame's flee offset, one frame of flee
            // lag at most), in the HUD's usual "N0" + " m" format.
            // Only reached while the hunt is still live — every exit
            // above (Catch / EndHunt) hides the line.
            SetHuntDistance((reeling ? "REELING — " : "FISH — ")
                + huntSpecies.DisplayName + " "
                + Mathf.RoundToInt(dist).ToString("N0") + " m");
            // The beam is drawn in LateUpdate, once the flee offset
            // has landed on the fresh orbit position.
        }

        private void Catch()
        {
            Transform target = huntTarget;
            SpeciesDef species = huntSpecies;
            huntTarget = null;
            // 2026-12-12 (build #378 — v370 fishing reel-in).
            reeling = false;
            landing = false;
            reelPosValid = false;
            ReelButtonAvailable = false;
            fleeOffset = Vector3.zero;
            SetBeam(false);
            // 2026-12-08 (build #275): hunt over — hide the
            // hooked-fish distance line.
            SetHuntDistance(null);
            nextFireTime = Time.time + HarpoonRechargeSeconds;
            // The caught fish is reeled in — out of the water for
            // two minutes, then it swims again.
            if (target != null)
            {
                Renderer renderer = target.GetComponent<Renderer>();
                if (renderer != null)
                {
                    renderer.enabled = false;
                }
                hiddenFish.Add(target);
                hiddenUntil.Add(Time.time + CatchHideSeconds);
            }
            // The commodity is resolved BY NAME at runtime (the
            // parallel shop agent owns CommodityId): if it is not
            // present yet, or the hold is full, the catch is sold
            // at once for its Deep goods.txt mid price — never
            // lost, never a crash.
            CommodityId commodity;
            bool haveCommodity = TryResolveCommodity(species, out commodity);
            EconomyManager economy = EconomyManager.Instance;
            bool stored = false;
            // Build #470: exact fit counts; stored only if
            // the whole catch actually landed.
            if (haveCommodity && economy != null
                && economy.CanFitIndivisible(species.Tons, 0))
            {
                stored = economy.AddCargo(commodity,
                    species.Tons) == species.Tons;
            }
            if (stored)
            {
                ShowOutcomeToast("Caught the " + species.DisplayName
                    + "! +" + species.Tons + " t "
                    + CommodityData.DisplayName(commodity)
                    + " in cargo.");
                return;
            }
            int credits = species.MidPriceCr * species.Tons;
            GameManager gm = GameManager.Instance;
            if (gm != null)
            {
                gm.AddCredits(credits);
            }
            if (haveCommodity)
            {
                ShowOutcomeToast("Caught the " + species.DisplayName
                    + "! Cargo full, sold for " + credits + " cr.");
            }
            else
            {
                ShowOutcomeToast("Caught the " + species.DisplayName
                    + "! Sold for " + credits + " cr.");
            }
        }

        private static bool TryResolveCommodity(SpeciesDef species, out CommodityId commodity)
        {
            for (int i = 0; i < species.CommodityNames.Length; i++)
            {
                object parsed;
                if (Enum.TryParse(typeof(CommodityId), species.CommodityNames[i],
                    true, out parsed))
                {
                    commodity = (CommodityId)parsed;
                    return true;
                }
            }
            commodity = default(CommodityId);
            return false;
        }

        private void EndHunt(bool caught, string reason)
        {
            if (huntTarget == null)
            {
                return;
            }
            Transform target = huntTarget;
            huntTarget = null;
            // 2026-12-12 (build #378 — v370 fishing reel-in):
            // every escape/stop ends the approach with the hunt;
            // the fish swims home on its remaining offset below.
            reeling = false;
            landing = false;
            reelPosValid = false;
            ReelButtonAvailable = false;
            SetBeam(false);
            // 2026-12-08 (build #275): hunt over — hide the
            // hooked-fish distance line.
            SetHuntDistance(null);
            nextFireTime = Time.time + HarpoonRechargeSeconds;
            if (!caught && target != null && fleeOffset.sqrMagnitude > 0.01f)
            {
                // Swim home instead of snapping back to the orbit.
                returningFish.Add(target);
                returningOffsets.Add(fleeOffset);
            }
            fleeOffset = Vector3.zero;
            if (!string.IsNullOrEmpty(reason))
            {
                ShowOutcomeToast(reason);
            }
        }

        private void UpdateHiddenFish()
        {
            for (int i = hiddenFish.Count - 1; i >= 0; i--)
            {
                Transform t = hiddenFish[i];
                if (t == null)
                {
                    hiddenFish.RemoveAt(i);
                    hiddenUntil.RemoveAt(i);
                    continue;
                }
                if (Time.time >= hiddenUntil[i])
                {
                    Renderer renderer = t.GetComponent<Renderer>();
                    if (renderer != null)
                    {
                        renderer.enabled = true;
                    }
                    hiddenFish.RemoveAt(i);
                    hiddenUntil.RemoveAt(i);
                }
            }
        }

        // 2026-12-13 (build 372, Jesse): every hooked outcome —
        // caught, escaped, broke free, stopped, left the ocean —
        // shows here, held for OutcomeToastSeconds with fishing
        // prompts suppressed underneath it (ShowPrompt guard), so
        // the result is actually readable. Catch/EndHunt both
        // clear huntTarget before calling, so it fires once.
        private void ShowOutcomeToast(string message)
        {
            outcomeToastUntil = Time.time + OutcomeToastSeconds;
            lastPrompt = null;
            ShowToast(message, OutcomeToastSeconds);
        }

        private void ShowPrompt(string text, Transform target)
        {
            if (Time.time < outcomeToastUntil)
            {
                return;
            }
            if (text == lastPrompt
                && Time.time - lastPromptTime < PromptRepeatSeconds)
            {
                return;
            }
            lastPrompt = text;
            lastPromptTime = Time.time;
            ShowToast(text, 4f);
        }

        private void SetBeam(bool on)
        {
            if (beam != null)
            {
                beam.enabled = on;
            }
        }

        private void UpdateBeam(Transform target)
        {
            if (beam == null || target == null)
            {
                return;
            }
            beam.enabled = true;
            beam.SetPosition(0, BeamOrigin());
            beam.SetPosition(1, target.position);
        }

        private Vector3 BeamOrigin()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.PlayerVehicle != null)
            {
                VehicleWeapon weapon =
                    gm.PlayerVehicle.GetComponent<VehicleWeapon>();
                if (weapon != null && weapon.Muzzle != null)
                {
                    return weapon.Muzzle.position;
                }
                return gm.PlayerVehicle.transform.position
                    + gm.PlayerVehicle.transform.forward * 2f;
            }
            return Vector3.zero;
        }
    }
}
