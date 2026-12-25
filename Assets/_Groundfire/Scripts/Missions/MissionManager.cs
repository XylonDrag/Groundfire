using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Mission manager (W4, DESIGN.md §5 + §10).
    /// Board generation, accept/abandon, bounty/scan/delivery progress and
    /// completion, rewards (DESIGN.md §5 formulas + reputation multiplier
    /// 1 + rep/100, §4). Max 3 active missions.
    ///
    /// Wiring notes for integration (W6):
    /// - Scan is SELF-DRIVEN: Update() calls OnScanProgress(playerPos, dt)
    ///   every frame. Do NOT also call OnScanProgress from GameManager or
    ///   anywhere else per frame or scan time will double-count.
    /// - Garage entry is SELF-DETECTED: Update() watches the
    ///   GarageUI.IsOpen rising edge and calls OnEnteredGarage(town)
    ///   itself, because no other worker calls it (GarageUI.OpenGarage
    ///   re-rolls prices and GarageZone saves, but neither settles
    ///   deliveries nor regenerates the board). OnEnteredGarage is
    ///   idempotent per visit, so a direct call added later is safe.
    /// - OnEnteredGarage(town) both settles deliveries AND regenerates the
    ///   board for that town (visit count +1). MissionBoardUI.Refresh()
    ///   reads the cached board and does not re-roll it.
    /// - Rewards use GameManager.AddReputation(int) (W1 provides it) and
    ///   delivery cargo is consumed with EconomyManager.AddCargo(c, -qty)
    ///   (W3 accepts a negative delta — both verified against the
    ///   on-disk W1/W3 files, see DEVIATIONS.md).
    /// - Save/load is wired by GameManager itself: BuildSaveData calls
    ///   GetSaveData()/CompletedMissionIds and ApplySaveData calls
    ///   RestoreFromSave(...). No event subscription needed from here.
    /// </summary>
    public class MissionManager : MonoBehaviour
    {
        public const int MaxActiveMissions = 3;
        public const float ScanRadius = 15f;
        public const float ScanDuration = 3f;

        // DESIGN.md §1 scan points.
        public static readonly Vector3[] ScanPoints = new Vector3[]
        {
            // 2026-11-29: (-100, -700) sat exactly on the shoreline
            // (ShoreZ -700) — moved to (-100, -640) to stay on land.
            new Vector3(-100f, 0f, -640f),
            new Vector3(700f, 0f, 200f),
            new Vector3(-700f, 0f, 100f),
            new Vector3(250f, 0f, 750f),
            new Vector3(0f, 0f, 0f),
        };

        // DESIGN.md §1 raider spawn points (bounty hunt areas).
        public static readonly Vector3[] RaiderSpawns = new Vector3[]
        {
            new Vector3(-200f, 0f, -200f),
            new Vector3(300f, 0f, 100f),
            new Vector3(-300f, 0f, 300f),
            new Vector3(150f, 0f, -650f),
        };

        private static MissionManager instance;
        public static MissionManager Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("MissionManager");
                    instance = go.AddComponent<MissionManager>();
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }

        private List<MissionInstance> activeMissions = new List<MissionInstance>();
        private List<string> completedMissionIds = new List<string>();
        private Dictionary<TownId, List<MissionTemplate>> boards =
            new Dictionary<TownId, List<MissionTemplate>>();
        private Dictionary<TownId, int> visitCounts = new Dictionary<TownId, int>();
        private int trackedIndex;
        private float deliveryRefreshTimer;
        private bool wasGarageOpen;
        private bool garageEntryDone;
        private TownId garageEntryTown;
        // Build #518: live objective state for GoF2/new mission
        // types (spawned ships/waste, escort freighter, cargo
        // baselines, patrol checkpoint). Runtime-only: on save
        // load it is rebuilt and objectives respawn.
        private class MissionRuntime
        {
            public List<GameObject> spawned = new List<GameObject>();
            public GameObject freighter;
            public int baselineCargo;
            public int checkpoint;
            public float waveTimer;
            public bool started;
            public GameObject opponent;
            public bool raceStarted;
        }
        private Dictionary<string, MissionRuntime> runtimes =
            new Dictionary<string, MissionRuntime>();
        // Build #522 (Jesse): mission changer replay. While a
        // completed story mission is being replayed, the player's
        // real active missions are held here untouched (progress
        // included) and restored on completion, abandon, or
        // RETURN TO CURRENT MISSION. StoryStep never moves.
        private List<MissionInstance> replaySnapshot;
        private int replaySnapshotTracked;
        public bool IsReplayingMission { get { return replaySnapshot != null; } }
        public int ReplayStoryStep { get; private set; }

        /// <summary>§10 API: live list of accepted missions (max 3).</summary>
        public List<MissionInstance> ActiveMissions { get { return activeMissions; } }

        public List<string> CompletedMissionIds { get { return completedMissionIds; } }

        /// <summary>
        /// Deep "Merc for a day" gate (2026-12-02): how many ocean
        /// job-board missions the player has completed. Counted from
        /// the persisted completed ids (prefix "ocean_"), so it
        /// survives saves with no save-shape change. The two specials
        /// (Merc itself, Nautilus hunt) do not count toward their own
        /// gate. Deep story step 3 needs 3.
        /// </summary>
        public int OceanMissionsCompleted
        {
            get
            {
                int count = 0;
                for (int i = 0; i < completedMissionIds.Count; i++)
                {
                    string id = completedMissionIds[i];
                    if (string.IsNullOrEmpty(id) || !id.StartsWith("ocean_"))
                    {
                        continue;
                    }
                    if (id == DeepOceanMissions.MercMissionId
                        || id == DeepOceanMissions.NautilusMissionId)
                    {
                        continue;
                    }
                    count++;
                }
                return count;
            }
        }

        public bool IsMissionCompleted(string missionId)
        {
            return !string.IsNullOrEmpty(missionId)
                && completedMissionIds.Contains(missionId);
        }

        public bool IsMissionActive(string missionId)
        {
            if (string.IsNullOrEmpty(missionId))
            {
                return false;
            }
            for (int i = 0; i < activeMissions.Count; i++)
            {
                if (activeMissions[i].id == missionId)
                {
                    return true;
                }
            }
            return false;
        }

        public int TrackedIndex { get { return trackedIndex; } }

        public MissionInstance TrackedMission
        {
            get
            {
                if (activeMissions.Count == 0)
                {
                    return null;
                }
                trackedIndex = Mathf.Clamp(trackedIndex, 0, activeMissions.Count - 1);
                return activeMissions[trackedIndex];
            }
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            WorldData.OnOriginShifted += OnOriginShifted407;
        }

        // Build #407 / v399 (Jesse: floating-origin relayout):
        // cached render positions ride the origin shift.
        private void OnOriginShifted407(float deltaX)
        {
            for (int i = 0; i < activeMissions.Count; i++)
            {
                activeMissions[i].targetPos.x += deltaX;
                if (activeMissions[i].secondPhasePos != Vector3.zero)
                {
                    activeMissions[i].secondPhasePos.x += deltaX;
                }
            }
        }

        private void OnDestroy()
        {
            WorldData.OnOriginShifted -= OnOriginShifted407;
        }


        private void Update()
        {
            // Garage-entry detection (runs before the guards below): no
            // other worker calls OnEnteredGarage — GarageUI.OpenGarage
            // re-rolls prices and GarageZone saves, but neither settles
            // deliveries nor regenerates the board. So this manager watches
            // the GarageUI.IsOpen rising edge itself. The per-visit guard
            // in OnEnteredGarage makes a later direct call from W1/W6
            // (if one is ever added) a harmless no-op instead of a
            // double board re-roll.
            bool garageOpen = GarageUI.Instance != null && GarageUI.Instance.IsOpen;
            if (garageOpen && !wasGarageOpen)
            {
                // 2026-12-02 (build 30): the GARAGE's town, not
                // GameManager.CurrentTown — CurrentTown only ever
                // holds one of the 8 ground towns (NearestTown
                // deliberately excludes stations), so a delivery
                // to Oil Rig / Sky Station / a water or deep
                // station could never settle: OnEnteredGarage was
                // called with the nearest ground town and
                // mission.to never matched. GarageUI knows the
                // town it opened with.
                TownId entryTown = TownId.Dusthaven;
                if (GarageUI.Instance != null)
                {
                    entryTown = GarageUI.Instance.CurrentGarageTown;
                }
                OnEnteredGarage(entryTown);
            }
            if (!garageOpen)
            {
                garageEntryDone = false;
            }
            wasGarageOpen = garageOpen;

            // Do not advance missions while a blocking UI is open or paused.
            if (Time.timeScale <= 0f)
            {
                return;
            }
            if (DialogueUI.Instance != null && DialogueUI.Instance.IsShowing)
            {
                return;
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                return;
            }

            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.PlayerVehicle == null)
            {
                return;
            }

            // Self-driven scan progress (see class notes).
            OnScanProgress(gameManager.PlayerVehicle.transform.position, Time.deltaTime);
            UpdateSpaceMissions(gameManager.PlayerVehicle.transform.position,
                Time.deltaTime);
            UpdateRaces(gameManager.PlayerVehicle.transform.position,
                Time.deltaTime);

            // Delivery progress = cargo currently held, refreshed at 2 Hz.
            deliveryRefreshTimer += Time.deltaTime;
            if (deliveryRefreshTimer >= 0.5f)
            {
                deliveryRefreshTimer = 0f;
                RefreshDeliveryProgress();
            }
        }

        // ---------- rewards ----------

        /// <summary>§4/§5: credit reward multiplier from reputation.</summary>
        public static int ApplyReputationMultiplier(int baseReward)
        {
            GameManager gameManager = GameManager.Instance;
            int reputation = gameManager != null ? gameManager.Reputation : 10;
            return Mathf.RoundToInt(baseReward * (1f + reputation / 100f));
        }

        // ---------- board ----------

        /// <summary>
        /// 2026-12-08 (build #296 — per-world missions, Jesse:
        /// "each world has its own separate missions"): whether
        /// a bounty taken in this world can be completed there.
        /// Only Terran and Mars have a local raider population
        /// whose kills count (NpcAI.StartHostile sets IsRaider,
        /// and OnRaiderKilled counts (IsDriveOnly || IsWater) &&
        /// IsRaider): Terran has the RaiderSpawner ground
        /// raiders, the NpcSpawner 15% raider roll and the
        /// hostile water subs; Mars has the NpcSpawner roll.
        /// Every other world has none — the roll is skipped
        /// there by design (NpcSpawner ScheduleRespawn guard),
        /// the RaiderSpawner spawns at Terran points only (and
        /// defers in Void/Mars), Void hostiles use
        /// StartHostileOnSight (no IsRaider), retaliating
        /// neutrals use StartRetaliation (no IsRaider), and
        /// Kaamo has no hostiles at all. A bounty board in one
        /// of those worlds could only complete on a kill in
        /// Terran/Mars — not a separate mission. Those worlds
        /// get a second Delivery instead (see GenerateBoard),
        /// and ocean boards there skip the bounty Deep types
        /// (see DeepOceanMissions.GenerateOceanBoard).
        public static bool WorldHasBountyTargets(WorldId world)
        {
            return world == WorldId.Terran || world == WorldId.Mars;
        }

        /// §10 API. Regenerates this town's board: exactly 3 missions —
        /// 1 Delivery, 1 Bounty, 1 Scan, shuffled — seeded by town + visit
        /// count so the board is stable within a visit.
        ///
        /// Deep ocean boards (2026-12-02): at the nine ocean stations
        /// the board is Deep's job board instead — 1-8 freelance
        /// missions sampled from the 15 Deep types, plus the Nautilus
        /// hunt / "Merc for a day" specials when offered. Ground
        /// garages keep the 3-mission board.
        /// </summary>
        public void GenerateBoard(TownId town)
        {
            int visits = 0;
            visitCounts.TryGetValue(town, out visits);
            visits += 1;
            visitCounts[town] = visits;

            int seed = ((int)town * 1000003) ^ (visits * 7919) ^ 1337;
            System.Random rng = new System.Random(seed);

            if (DeepOceanMissions.IsOceanTown(town))
            {
                boards[town] = DeepOceanMissions.GenerateOceanBoard(town, visits, rng, this);
                return;
            }

            // Build #518 (Jesse 2026-12-24): the board now
            // carries the GoF2 basic mission types plus new
            // Groundfire types, every visit, in every world
            // (space objectives spawn in that world's sky/space
            // approaches). Rows scroll; max active stays 3.
            List<MissionTemplate> board = new List<MissionTemplate>(9);
            board.Add(MakeDelivery(town, rng, visits, 0));
            board.Add(MakeSpaceMission(town, rng, visits, 3,
                MissionType.Escort));
            board.Add(MakeSpaceMission(town, rng, visits, 4,
                MissionType.DestroyPirates));
            board.Add(MakeSpaceMission(town, rng, visits, 5,
                MissionType.SpaceWaste));
            board.Add(MakeSpaceMission(town, rng, visits, 6,
                MissionType.CommodityRequest));
            board.Add(MakeSpaceMission(town, rng, visits, 7,
                MissionType.MissingFolder));
            board.Add(MakeSpaceMission(town, rng, visits, 8,
                MissionType.AsteroidMining));
            MissionType[] rotating = new MissionType[]
            {
                MissionType.Patrol, MissionType.Rescue,
                MissionType.PassengerTransport,
                MissionType.BlockadeRun, MissionType.Salvage
            };
            board.Add(MakeSpaceMission(town, rng, visits, 9,
                rotating[(visits + (int)town) % rotating.Length]));
            // 2026-12-08 (build #296 — per-world missions):
            // a bounty is offered only where it can be completed
            // in this world (WorldHasBountyTargets — Terran and
            // Mars). Everywhere else the board's second slot is a
            // second Delivery (different slot, so a different
            // seeded dest/commodity), not an uncompletable
            // bounty: the board stays 3 missions, all local.
            // Kaamo gets the second Delivery too — it has no
            // hostiles at all, so no bounty of any kind could
            // complete there, and no NPC is made hostile for it.
            if (WorldHasBountyTargets(WorldData.WorldOf(town)))
            {
                board.Add(MakeBounty(town, rng, visits, 1));
            }
            else
            {
                board.Add(MakeDelivery(town, rng, visits, 1));
            }
            board.Add(MakeScan(town, rng, visits, 2));
            // Build #551 (Jesse): race missions in every
            // environment - space, sky, land and ocean.
            for (int env = 0; env < 4; env++)
                board.Add(MakeRace(town, visits, 10 + env, env));

            // Fisher-Yates shuffle with the same seeded RNG.
            for (int i = board.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                MissionTemplate tmp = board[i];
                board[i] = board[j];
                board[j] = tmp;
            }

            boards[town] = board;
        }

        /// <summary>§10 API. Returns the cached board, generating it on first access.</summary>
        public List<MissionTemplate> BoardMissions(TownId town)
        {
            List<MissionTemplate> board;
            if (!boards.TryGetValue(town, out board) || board == null)
            {
                GenerateBoard(town);
                boards.TryGetValue(town, out board);
            }
            return board;
        }

        /// <summary>
        /// 2026-12-08 (build #297 — cross-world missions, Jesse:
        /// "Also have missions that require you to go to other
        /// worlds"): the first TownId of a world's delivery range
        /// (the first six towns — ground hubs + OilRig +
        /// SkyStation + WaterStation, all with hangars). Factored
        /// out of MakeDelivery so the local and cross-world picks
        /// share one source of truth.
        /// </summary>
        public static int BaseTownFor(WorldId world)
        {
            // 2026-12-12 (build #377 — Sol planet worlds):
            // Mercury (563) .. Pluto (731), 28 towns each —
            // the first six are the delivery range, as every
            // other world.
            // 2026-12-15 (build #390 / v382 — Dune system): a
            // Dune planet's delivery range starts at its slot 0;
            // Earth (759) joins too — it fell through to Terran
            // before. Neither may route to Terran.
            if (WorldData.IsGenericPlanetWorld(world))
            {
                return (int)WorldData.GenericTown(world, 0);
            }
            if (world == WorldId.Earth)
            {
                return WorldData.EarthTownOffset;
            }
            return world == WorldId.Pluto
                ? WorldData.PlutoTownOffset
                : world == WorldId.Neptune
                ? WorldData.NeptuneTownOffset
                : world == WorldId.Uranus
                ? WorldData.UranusTownOffset
                : world == WorldId.Saturn
                ? WorldData.SaturnTownOffset
                : world == WorldId.Jupiter
                ? WorldData.JupiterTownOffset
                : world == WorldId.Venus
                ? WorldData.VenusTownOffset
                : world == WorldId.Mercury
                ? WorldData.MercuryTownOffset
                : world == WorldId.Pirate2
                ? WorldData.Pirate2TownOffset
                : world == WorldId.Midorian2
                ? WorldData.Midorian2TownOffset
                : world == WorldId.Nivelian2
                ? WorldData.Nivelian2TownOffset
                : world == WorldId.Vossk2
                ? WorldData.Vossk2TownOffset
                : world == WorldId.Water
                ? WorldData.WaterTownOffset
                : world == WorldId.Kaamo
                ? WorldData.KaamoTownOffset
                : world == WorldId.OldOnes
                ? WorldData.OldOnesTownOffset
                : world == WorldId.Occular
                ? WorldData.OccularTownOffset
                : world == WorldId.Leonid
                ? WorldData.LeonidTownOffset
                : world == WorldId.Ceti
                ? WorldData.CetiTownOffset
                : world == WorldId.Bobolian
                ? WorldData.BobolianTownOffset
                : world == WorldId.Grey
                ? WorldData.GreyTownOffset
                : world == WorldId.Octopod
                ? WorldData.OctopodTownOffset
                : world == WorldId.Pirate
                ? WorldData.PirateTownOffset
                : world == WorldId.Midorian
                ? WorldData.MidorianTownOffset
                : world == WorldId.Nivelian
                ? WorldData.NivelianTownOffset
                : world == WorldId.Void
                ? WorldData.VoidTownOffset
                : world == WorldId.Vossk
                ? WorldData.VosskTownOffset
                : world == WorldId.Mars
                ? WorldData.MarsTownOffset : 0;
        }

        private MissionTemplate MakeDelivery(TownId town, System.Random rng, int visits, int slot)
        {
            // 2026-12-08 (build #297 — cross-world missions,
            // Jesse: "Also have missions that require you to
            // go to other worlds"): 1 in 3 deliveries is
            // CROSS-WORLD — the destination is a town in a
            // different world (picked uniformly from the other
            // 26, same first-6 hangar towns, so it still
            // completes on garage entry there, Water stations
            // included — they act as garages). Each delivery
            // slot rolls independently, so a 1-delivery board
            // carries a cross-world run about a third of the
            // time and a 2-delivery board about half the time.
            // The destination world is never the board's own
            // world. The cross-world roll sits OUTSIDE the
            // dest==town re-roll loop below, so the share is
            // exactly 1 in 3 for every board town.
            WorldId boardWorld = WorldData.WorldOf(town);
            WorldId destWorld = boardWorld;
            if (rng.Next(0, 3) == 0)
            {
                // WorldId is contiguous 0..51 (Terran..Sikun,
                // build #390 added Earth 27 + Dune 28..51):
                // roll over the 51 other worlds, skipping the
                // board's own (roll >= boardWorld shifts up
                // one, so destWorld is never boardWorld and
                // never past Pluto).
                int roll = rng.Next(0, 465); // build #404: 466 worlds
                destWorld = (WorldId)(roll >= (int)boardWorld ? roll + 1 : roll);
            }
            TownId dest = town;
            while (dest == town)
            {
                // 2026-11-29: 0..6, not 0..3 — deliveries can now
                // target the stations too (they complete on garage
                // entry there, like town deliveries).
                // 2026-12-02 (galaxy map, build 18 — Vossk copy):
                // a Vossk board delivers between Vossk towns
                // (22..27, the Vossk mirror of 0..5) — a Terran
                // dest on a Vossk board would send the player 20 km
                // back across the map for a 150 cr delivery.
                // 2026-12-05 (build #151 — Void homeworld): the
                // same rule for Void (44..49) — before this fix a
                // Void board delivered to a Terran town (base 0).
                // 2026-12-06 (build #186 — Martian Prime): the
                // same rule for Mars (66..71) — before this fix a
                // Mars board delivered to a Terran town (base 0).
                // 2026-12-08 (build #260 — mission-board offset
                // fix): the same rule for the three #257 worlds —
                // Nivelian (100..105), Midorian (122..127), Pirate
                // (144..149). Before this fix a Nivelian/Midorian/
                // Pirate board delivered to a Terran town (base 0).
                // 2026-12-08 (build #296 — per-world missions,
                // Jesse: "each world has its own separate
                // missions"): the same rule for the nine newer
                // worlds — Octopod (174..179), Grey (196..201),
                // Bobolian (218..223), Ceti (240..245), Leonid
                // (262..267), Occular (284..289), Old Ones
                // (306..311), Kaamo (328..333), Water (350..355).
                // Before this fix all nine delivered to a Terran
                // town (base 0). The range stays 0..6 (the first
                // six towns — the world's ground hubs + OilRig +
                // SkyStation + WaterStation, all with hangars), the
                // established pattern for the seven worlds that
                // already worked; widening to all 22 towns would
                // send deliveries to deep stations (-1000 m, dive
                // to deliver) and dormant mine slots.
                // 2026-12-09 (build #307): the same rule for the
                // four copy worlds — Vossk2 (438..443), Nivelian2
                // (466..471), Midorian2 (494..499), Pirate2
                // (522..527) — via BaseTownFor above.
                // 2026-12-12 (build #377 — Sol planet worlds):
                // the same rule for Mercury (563..568), Venus
                // (591..596), Jupiter (619..624), Saturn
                // (647..652), Uranus (675..680), Neptune
                // (703..708) and Pluto (731..736) — via
                // BaseTownFor above.
                dest = (TownId)(BaseTownFor(destWorld) + rng.Next(0, 6));
            }
            // 2026-11-30: deliberately 0..8, NOT 0..CommodityCount.
            // Delivery missions stay on the 8 legacy goods: delivery
            // progress is the cargo held, and the reward is flat
            // (150 + 20 x qty). Extending to all 96 goods would demand
            // e.g. 8 x Chromo Plasma (775,000 cr each) for a ~310 cr
            // reward. Jesse's call if the full list is ever wanted here
            // (it would need reward scaling with the cargo's value).
            // 2026-12-08 (build #297 — cross-world missions): a
            // cross-world run is a much longer trip (gate or Khador
            // Drive), so it pays 3x the local base — 630-930 cr
            // before the reputation multiplier, vs 210-310 local.
            // The local formula is unchanged.
            CommodityId commodity = (CommodityId)rng.Next(0, 8);
            int qty = rng.Next(3, 9);
            int baseReward = 150 + 20 * qty;
            if (WorldData.WorldOf(dest) != WorldData.WorldOf(town))
            {
                baseReward *= 3;
            }
            int reward = ApplyReputationMultiplier(baseReward);
            string id = "board_" + (int)town + "_" + visits + "_" + slot + "_delivery";
            return new MissionTemplate(id, MissionType.Delivery, town, dest,
                commodity, qty, reward, WorldData.TownPos(dest), false, 0);
        }

        private MissionTemplate MakeBounty(TownId town, System.Random rng, int visits, int slot)
        {
            int count = rng.Next(2, 6);
            int reward = ApplyReputationMultiplier(200 + 150 * count);
            Vector3 huntArea = RaiderSpawns[rng.Next(RaiderSpawns.Length)];
            // 2026-12-02 (galaxy map, build 18 — Vossk copy): the
            // hunt area is the BOARD town's world's road — a Vossk
            // bounty marks a Vossk road (+20,000 m X), not the
            // Terran one. KNOWN WART (same class as the Terran
            // ocean bounties): OnRaiderKilled counts ANY raider
            // death globally with no proximity check, and there are
            // no raiders in Vossk — a Vossk bounty completes by
            // killing raiders anywhere (i.e. in Terran, after build
            // 3 travel). Fixing that means a real hunt-area check
            // or Vossk raiders; neither is invented here.
            // 2026-12-05 (build #151 — Void homeworld): the offset
            // is the board world's own (WorldOffsetFor: 0 / 20000 /
            // 40000 / 60000 / 80000 / 100000 / 120000) — before this
            // fix a Void bounty marked the Terran road. Same wart as
            // Vossk: no raiders exist in Void either, so a Void bounty
            // still completes on any raider kill anywhere (Terran).
            // 2026-12-08 (build #260): verified WorldOffsetFor covers
            // all seven worlds (Nivelian/Midorian/Pirate included) —
            // no code change needed here.
            huntArea.x += WorldData.WorldOffsetFor(WorldData.WorldOf(town));
            string id = "board_" + (int)town + "_" + visits + "_" + slot + "_bounty";
            MissionTemplate template = new MissionTemplate(id, MissionType.Bounty, town, town,
                CommodityId.Scrap, count, reward, huntArea, false, 0);
            // For bounties, qty doubles as the kill count (see TemplateTarget).
            template.qty = count;
            template.title = MissionText.BuildTitle(MissionType.Bounty, town, town,
                CommodityId.Scrap, count, false, 0);
            template.description = MissionText.BuildDescription(MissionType.Bounty, town, town,
                CommodityId.Scrap, count, huntArea, false, 0);
            return template;
        }

        private MissionTemplate MakeScan(TownId town, System.Random rng, int visits, int slot)
        {
            Vector3 point = ScanPoints[rng.Next(ScanPoints.Length)];
            // 2026-12-02 (galaxy map, build 18 — Vossk copy): the
            // scan point is the BOARD town's world's land — a Vossk
            // scan marks Vossk ground (+20,000 m X), not the Terran
            // point 20 km away.
            // 2026-12-05 (build #151 — Void homeworld): the offset
            // is the board world's own (WorldOffsetFor: 0 / 20000 /
            // 40000 / 60000 / 80000 / 100000 / 120000) — before this
            // fix a Void scan marked the Terran point.
            // 2026-12-08 (build #260): verified WorldOffsetFor covers
            // all seven worlds (Nivelian/Midorian/Pirate included) —
            // no code change needed here.
            point.x += WorldData.WorldOffsetFor(WorldData.WorldOf(town));
            int reward = ApplyReputationMultiplier(250);
            string id = "board_" + (int)town + "_" + visits + "_" + slot + "_scan";
            return new MissionTemplate(id, MissionType.Scan, town, town,
                CommodityId.Scrap, 1, reward, point, false, 0);
        }


        // ---------- build #518 GoF2 / new mission types ----------

        private TownId OtherTownInWorld(TownId town, System.Random rng)
        {
            TownId dest = town;
            int guard = 0;
            while (dest == town && guard++ < 20)
            {
                dest = (TownId)(BaseTownFor(WorldData.WorldOf(town))
                    + rng.Next(0, 6));
            }
            return dest;
        }

        private Vector3 SpaceObjectivePos(TownId town, System.Random rng)
        {
            Vector3 point = ScanPoints[rng.Next(ScanPoints.Length)];
            point.x += WorldData.WorldOffsetFor(WorldData.WorldOf(town));
            point.y = 260f;
            return point;
        }

        private MissionTemplate MakeSpaceMission(TownId town,
            System.Random rng, int visits, int slot, MissionType type)
        {
            TownId dest = OtherTownInWorld(town, rng);
            Vector3 target = SpaceObjectivePos(town, rng);
            CommodityId commodity = (CommodityId)rng.Next(0, 8);
            int qty = 3;
            int baseReward = 600;
            switch (type)
            {
                case MissionType.Escort:
                    qty = 1; baseReward = 1800; break;
                case MissionType.DestroyPirates:
                    qty = rng.Next(3, 7); baseReward = 400 + 250 * qty; break;
                case MissionType.SpaceWaste:
                    commodity = CommodityId.SpaceWaste;
                    qty = rng.Next(3, 7); baseReward = 300 + 120 * qty; break;
                case MissionType.CommodityRequest:
                    qty = rng.Next(4, 11);
                    baseReward = 500 + 220 * qty; break;
                case MissionType.MissingFolder:
                    qty = 1; baseReward = 900; break;
                case MissionType.AsteroidMining:
                    commodity = CommodityId.Titanium;
                    qty = rng.Next(5, 13); baseReward = 400 + 150 * qty; break;
                case MissionType.Patrol:
                    qty = 3; baseReward = 1000; break;
                case MissionType.Rescue:
                    qty = 1; baseReward = 1200; break;
                case MissionType.PassengerTransport:
                    qty = rng.Next(2, 7); baseReward = 350 + 180 * qty; break;
                case MissionType.BlockadeRun:
                    qty = rng.Next(3, 8); baseReward = 900 + 200 * qty; break;
                case MissionType.Salvage:
                    commodity = CommodityId.Scrap;
                    qty = rng.Next(4, 10); baseReward = 350 + 130 * qty; break;
            }
            string id = "board_" + (int)town + "_" + visits + "_" + slot
                + "_" + type.ToString().ToLowerInvariant();
            MissionTemplate template = new MissionTemplate(id, type, town,
                dest, commodity, qty,
                ApplyReputationMultiplier(baseReward), target, false, 0);
            if (type == MissionType.PassengerTransport)
            {
                template.passengers = qty;
            }
            return template;
        }

        private MissionRuntime RuntimeFor(MissionInstance mission)
        {
            MissionRuntime runtime;
            if (!runtimes.TryGetValue(mission.id, out runtime)
                || runtime == null)
            {
                runtime = new MissionRuntime();
                runtime.baselineCargo = CargoBaselineFor(mission);
                runtimes[mission.id] = runtime;
            }
            return runtime;
        }

        private static readonly CommodityId[] OreCommodities =
            new CommodityId[]
        {
            CommodityId.Gold, CommodityId.Titanium, CommodityId.Iron,
            CommodityId.Orichalzine, CommodityId.Pyresium,
            CommodityId.Sodil, CommodityId.Doxtrite,
            CommodityId.Cesogen, CommodityId.Perrius,
            CommodityId.Hypanium, CommodityId.VoidCrystals
        };

        private int CargoBaselineFor(MissionInstance mission)
        {
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null) return 0;
            if (mission.type == MissionType.SpaceWaste)
                return economy.GetCargo(CommodityId.SpaceWaste);
            if (mission.type == MissionType.Salvage)
                return economy.GetCargo(CommodityId.Scrap);
            if (mission.type == MissionType.AsteroidMining)
            {
                int total = 0;
                for (int i = 0; i < OreCommodities.Length; i++)
                    total += economy.GetCargo(OreCommodities[i]);
                return total;
            }
            return 0;
        }

        private void CleanupRuntime(MissionInstance mission,
            bool destroySpawned)
        {
            MissionRuntime runtime;
            if (!runtimes.TryGetValue(mission.id, out runtime))
                return;
            runtimes.Remove(mission.id);
            if (!destroySpawned || runtime == null) return;
            for (int i = 0; i < runtime.spawned.Count; i++)
            {
                if (runtime.spawned[i] != null)
                    Destroy(runtime.spawned[i]);
            }
            if (runtime.freighter != null)
                Destroy(runtime.freighter);
            if (runtime.opponent != null)
                Destroy(runtime.opponent);
        }

        private void FailMission(MissionInstance mission, string why)
        {
            if (IsReplayingMission && mission.id.StartsWith("replay_story_"))
            {
                ReturnFromReplay("Replay failed: " + mission.title + " — " + why);
                return;
            }
            CleanupRuntime(mission, true);
            activeMissions.Remove(mission);
            trackedIndex = Mathf.Clamp(trackedIndex, 0,
                Mathf.Max(0, activeMissions.Count - 1));
            if (HUD.Instance != null)
                HUD.Instance.ShowMessage("Mission failed: "
                    + mission.title + " — " + why, 4f);
            RefreshObjectives();
            MissionDialogue.BoardFailed(mission, why);
        }

        private static NpcCargoDrop.CargoLoad CommodityDrop(
            CommodityId commodity, string name)
        {
            NpcCargoDrop.CargoLoad load = new NpcCargoDrop.CargoLoad();
            load.Kind = NpcCargoDrop.DropKind.Commodity;
            load.Tons = 1;
            load.Commodity = commodity;
            load.ItemId = null;
            load.Name = name;
            return load;
        }

        private GameObject SpawnMissionShip(MissionRuntime runtime,
            VehicleId id, Vector3 pos, FactionId faction, bool hostile,
            bool practice, float hullScale)
        {
            NpcSpawner spawner = NpcSpawner.EnsureFor(
                WorldData.WorldForX(pos.x));
            if (spawner == null) return null;
            GameObject ship = spawner.SpawnMissionNpc(id, pos, faction,
                hostile, practice, hullScale);
            if (ship != null) runtime.spawned.Add(ship);
            return ship;
        }

        private void StartSpaceMission(MissionInstance mission,
            MissionRuntime runtime)
        {
            runtime.started = true;
            WorldId world = WorldData.WorldOf(mission.from);
            // Build #530 (v522, Jesse): freighters are
            // space-only NPCs. Board rescue/escort targets
            // sit in planet sky (y=260), so the ship being
            // rescued/escorted there is a regular faction
            // ship, never a freighter/battleship/carrier.
            VehicleId freighterId =
                NpcSpawner.PickFactionShipId(world);
            FactionId faction = NpcSpawner.FactionForWorld(world);
            switch (mission.type)
            {
                case MissionType.Escort:
                    runtime.freighter = SpawnMissionShip(runtime,
                        NpcSpawner.PickEscortId(world),
                        mission.targetPos, faction,
                        false, false, 3f);
                    runtime.waveTimer = 6f;
                    break;
                case MissionType.DestroyPirates:
                    if (mission.isStory && mission.storyStep == 7)
                    {
                        // Build #520 (Jesse): Vex in the purple
                        // Flying Car, 10 Void Wingmen around him.
                        GameObject vex = SpawnMissionShip(runtime,
                            VehicleId.FlyingCar, mission.targetPos,
                            FactionId.Voids, true, false, 10f);
                        if (vex != null)
                        {
                            vex.name = "Vex";
                            // Build #524 (Jesse): no other NPC
                            // attacks Vex — defenders and player
                            // wingmen skip him (NpcAI.IsVex).
                            NpcAI vexAi = vex.GetComponent<NpcAI>();
                            if (vexAi != null)
                            {
                                vexAi.MarkVex();
                                // Build #527 (v519, Jesse): Vex
                                // is auto-locked the moment he
                                // appears.
                                if (TargetLockSystem.Instance != null)
                                {
                                    TargetLockSystem.Instance.LockNpc(vexAi);
                                }
                            }
                        }
                        for (int i = 0; i < 10; i++)
                        {
                            float ang = i * Mathf.PI * 2f / 10f;
                            Vector3 pos = mission.targetPos + new Vector3(
                                Mathf.Cos(ang) * 160f,
                                (i % 3 - 1) * 35f,
                                Mathf.Sin(ang) * 160f);
                            GameObject wing = SpawnMissionShip(runtime,
                                NpcSpawner.PickVoidShipId(), pos,
                                FactionId.Voids, true, false, 1f);
                            if (wing != null)
                                wing.name = "Void Wingman " + (i + 1);
                        }
                        if (HUD.Instance != null)
                            HUD.Instance.ShowMessage(
                                "Vex and his 10 Void Wingmen!", 4f);
                        break;
                    }
                    for (int i = 0; i < mission.qty; i++)
                    {
                        Vector3 pos = mission.targetPos + new Vector3(
                            (i % 3 - 1) * 90f, (i / 3) * 35f,
                            (i % 2 == 0 ? 70f : -70f));
                        SpawnMissionShip(runtime,
                            NpcSpawner.PickPirateShipId(), pos,
                            FactionId.Pirates, true, false, 1f);
                    }
                    break;
                case MissionType.SpaceWaste:
                    for (int i = 0; i < mission.qty; i++)
                    {
                        Vector3 pos = mission.targetPos + new Vector3(
                            (i % 3 - 1) * 70f, (i / 3) * 30f,
                            (i % 2 == 0 ? 55f : -55f));
                        // Waste chunks ride the practice-target
                        // hull: stationary, shootable, no return
                        // fire. Death drops Space Waste (below).
                        SpawnMissionShip(runtime,
                            NpcSpawner.PickPirateShipId(), pos,
                            FactionId.Pirates, false, true, 0.25f);
                    }
                    break;
                case MissionType.Rescue:
                    runtime.freighter = SpawnMissionShip(runtime,
                        freighterId, mission.targetPos, faction,
                        false, true, 2f);
                    break;
                case MissionType.Salvage:
                    for (int i = 0; i < mission.qty; i++)
                    {
                        NpcCargoDrop.SpawnAt(mission.targetPos
                            + new Vector3((i % 3 - 1) * 45f,
                                (i / 3) * 20f, (i % 2 == 0 ? 40f : -40f)),
                            CommodityDrop(CommodityId.Scrap,
                                "Scrap Metal"));
                    }
                    break;
                case MissionType.BlockadeRun:
                    {
                        Vector3 destPos = WorldData.TownPos(mission.to);
                        destPos.y = 260f;
                        for (int i = 0; i < 4; i++)
                        {
                            SpawnMissionShip(runtime,
                                NpcSpawner.PickPirateShipId(),
                                destPos + new Vector3((i % 2 == 0 ? 140f : -140f),
                                    30f * i, (i < 2 ? 120f : -120f)),
                                FactionId.Pirates, true, false, 1f);
                        }
                    }
                    break;
            }
        }

        private void UpdateSpaceMissions(Vector3 playerPos, float dt)
        {
            for (int i = activeMissions.Count - 1; i >= 0; i--)
            {
                MissionInstance mission = activeMissions[i];
                if (StoryCampaign.IsCampaignMission(mission))
                {
                    continue;
                }
                switch (mission.type)
                {
                    case MissionType.Escort:
                    case MissionType.DestroyPirates:
                    case MissionType.SpaceWaste:
                    case MissionType.AsteroidMining:
                    case MissionType.Patrol:
                    case MissionType.Rescue:
                    case MissionType.Salvage:
                    case MissionType.BlockadeRun:
                        break;
                    default:
                        continue;
                }
                MissionRuntime runtime = RuntimeFor(mission);
                if (!runtime.started)
                    StartSpaceMission(mission, runtime);

                if (mission.type == MissionType.DestroyPirates)
                {
                    int alive = 0;
                    for (int j = 0; j < runtime.spawned.Count; j++)
                        if (runtime.spawned[j] != null) alive++;
                    int killed = mission.qty - alive;
                    if (killed != mission.progress)
                    {
                        mission.progress = killed;
                        RefreshObjectives();
                    }
                    if (mission.progress >= mission.target)
                        CompleteMission(mission);
                    continue;
                }

                if (mission.type == MissionType.SpaceWaste)
                {
                    // Destroyed waste chunks drop tractable
                    // Space Waste commodity crates.
                    for (int j = runtime.spawned.Count - 1; j >= 0; j--)
                    {
                        if (runtime.spawned[j] == null)
                        {
                            runtime.spawned.RemoveAt(j);
                            NpcCargoDrop.SpawnAt(mission.targetPos,
                                CommodityDrop(CommodityId.SpaceWaste,
                                    "Space Waste"));
                        }
                    }
                }

                if (mission.type == MissionType.Escort)
                {
                    if (runtime.freighter == null)
                    {
                        FailMission(mission,
                            "the freighter was destroyed");
                        continue;
                    }
                    Vector3 destPos = WorldData.TownPos(mission.to);
                    destPos.y = 260f;
                    Vector3 pos = runtime.freighter.transform.position;
                    Vector3 next = Vector3.MoveTowards(pos, destPos,
                        14f * dt);
                    runtime.freighter.transform.position = next;
                    Vector3 dir = destPos - pos;
                    if (dir.sqrMagnitude > 1f)
                        runtime.freighter.transform.rotation =
                            Quaternion.LookRotation(dir.normalized);
                    mission.targetPos = next;
                    if (Vector3.Distance(playerPos, next) <= 600f)
                    {
                        mission.scanTimer += dt;
                        int whole = (int)mission.scanTimer;
                        if (whole != mission.progress)
                        {
                            mission.progress = Mathf.Min(whole,
                                mission.target);
                            RefreshObjectives();
                        }
                    }
                    runtime.waveTimer -= dt;
                    if (runtime.waveTimer <= 0f)
                    {
                        runtime.waveTimer = 20f;
                        for (int w = 0; w < 2; w++)
                        {
                            SpawnMissionShip(runtime,
                                NpcSpawner.PickPirateShipId(),
                                next + new Vector3(w == 0 ? 220f : -220f,
                                    40f, 160f),
                                FactionId.Pirates, true, false, 1f);
                        }
                        if (HUD.Instance != null)
                            HUD.Instance.ShowMessage(
                                "Pirates attacking the freighter!", 3f);
                    }
                    if (Vector3.Distance(next, destPos) <= 90f
                        || mission.progress >= mission.target)
                    {
                        CompleteMission(mission);
                    }
                    continue;
                }

                if (mission.type == MissionType.Patrol)
                {
                    Vector3[] points = new Vector3[]
                    {
                        mission.targetPos,
                        mission.targetPos + new Vector3(500f, 40f, 300f),
                        mission.targetPos + new Vector3(-200f, 80f, 650f)
                    };
                    if (runtime.checkpoint < points.Length
                        && Vector3.Distance(playerPos,
                            points[runtime.checkpoint]) <= 60f)
                    {
                        runtime.checkpoint++;
                        mission.progress = runtime.checkpoint;
                        if (runtime.checkpoint < points.Length)
                            mission.targetPos = points[runtime.checkpoint];
                        RefreshObjectives();
                        if (runtime.checkpoint == 2)
                        {
                            SpawnMissionShip(runtime,
                                NpcSpawner.PickPirateShipId(),
                                playerPos + new Vector3(180f, 30f, 120f),
                                FactionId.Pirates, true, false, 1f);
                        }
                    }
                    if (mission.progress >= mission.target)
                        CompleteMission(mission);
                    continue;
                }
                // Cargo-based types settle in RefreshDeliveryProgress.
            }
        }


        // ---------- build #551 race missions (Jesse 2026-12-25) ----------
        // Board races in space, sky, land and ocean: qty carries the
        // environment (0 space, 1 sky, 2 land, 3 ocean) so it survives
        // saves; targetPos is the start checkpoint until GO, then the
        // finish. First vehicle to the finish checkpoint wins; the
        // rival reaching it first fails the mission (no reward).

        public static string RaceEnvironmentName(int environment)
        {
            switch (environment)
            {
                case 0: return "Space";
                case 1: return "Sky";
                case 3: return "Ocean";
                default: return "Land";
            }
        }

        private static Vector3 RaceLocalPoint(WorldId world, float x,
            float y, float z)
        {
            return new Vector3(WorldData.WorldOffsetFor(world) + x, y, z);
        }

        private static Vector3 RaceLandPoint(WorldId world, float x,
            float z)
        {
            Vector3 point = RaceLocalPoint(world, x, 0f, z);
            point.y = TerrainGenerator.SampleHeight(point.x, point.z)
                + 8f;
            return point;
        }

        public static Vector3 RaceStartPoint(WorldId world,
            int environment)
        {
            switch (environment)
            {
                case 0:
                    return new Vector3(
                        JumpGateSystem.SpaceCenterXFor(world) - 700f,
                        JumpGateSystem.SpaceCenterY,
                        JumpGateSystem.SpaceCenterZ - 400f);
                case 1:
                    return RaceLocalPoint(world, -900f, 420f, -200f);
                case 3:
                    return RaceLocalPoint(world, -900f, -30f, -1400f);
                default:
                    return RaceLandPoint(world, -900f, -400f);
            }
        }

        public static Vector3 RaceFinishPoint(WorldId world,
            int environment)
        {
            switch (environment)
            {
                case 0:
                    return new Vector3(
                        JumpGateSystem.SpaceCenterXFor(world) + 700f,
                        JumpGateSystem.SpaceCenterY,
                        JumpGateSystem.SpaceCenterZ + 400f);
                case 1:
                    return RaceLocalPoint(world, 900f, 420f, 900f);
                case 3:
                    return RaceLocalPoint(world, 900f, -30f, -800f);
                default:
                    return RaceLandPoint(world, 900f, 800f);
            }
        }

        private MissionTemplate MakeRace(TownId town, int visits,
            int slot, int environment)
        {
            WorldId world = WorldData.WorldOf(town);
            // Substantial, as asked: a race win pays far above a
            // normal board mission.
            int baseReward = environment == 0 ? 40000
                : environment == 2 ? 30000 : 35000;
            string id = "board_" + (int)town + "_" + visits + "_" + slot
                + "_race" + environment;
            return new MissionTemplate(id, MissionType.Race, town, town,
                CommodityId.Scrap, environment,
                ApplyReputationMultiplier(baseReward),
                RaceStartPoint(world, environment), false, 0);
        }

        private static bool PlayerInRaceEnvironment(int environment)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.PlayerVehicle == null)
                return false;
            VehicleController vehicle = gameManager.PlayerVehicle;
            switch (environment)
            {
                case 0:
                    return JumpGateSystem.IsInSpace && vehicle.IsFlying;
                case 1:
                    return !JumpGateSystem.IsInSpace && vehicle.IsFlying
                        && !vehicle.IsDiving;
                case 3:
                    return vehicle.IsDiving;
                default:
                    return !vehicle.IsFlying && !vehicle.IsDiving
                        && !JumpGateSystem.IsInSpace;
            }
        }

        private GameObject SpawnRaceRival(MissionInstance mission,
            Vector3 start)
        {
            WorldId world = WorldData.WorldOf(mission.from);
            VehicleId rivalId;
            switch (mission.qty)
            {
                case 2: rivalId = VehicleId.Batmobile; break;
                case 3: rivalId = VehicleId.SubNautilus; break;
                default:
                    rivalId = NpcSpawner.PickFactionShipId(world);
                    break;
            }
            GameObject rival = VehicleBuilder.BuildVehicle(rivalId,
                false);
            if (rival == null) return null;
            rival.name = "Race Rival";
            rival.transform.position = start + new Vector3(25f, 0f, 0f);
            VehicleController controller =
                rival.GetComponent<VehicleController>();
            if (controller != null) controller.enabled = false;
            RaiderAI ai = rival.GetComponent<RaiderAI>();
            if (ai == null) ai = rival.AddComponent<RaiderAI>();
            // Tougher than any gun: the race is won by arriving
            // first, not by shooting the rival.
            ai.Setup(rival.transform.position, -1, true, 999999f);
            ai.enabled = false;
            return rival;
        }

        private void UpdateRaces(Vector3 playerPos, float dt)
        {
            for (int i = activeMissions.Count - 1; i >= 0; i--)
            {
                MissionInstance mission = activeMissions[i];
                if (mission.type != MissionType.Race || mission.isStory)
                    continue;
                MissionRuntime runtime = RuntimeFor(mission);
                WorldId world = WorldData.WorldOf(mission.from);
                Vector3 start = RaceStartPoint(world, mission.qty);
                Vector3 finish = RaceFinishPoint(world, mission.qty);
                bool inPlace = GameManager.CurrentWorld == world
                    && PlayerInRaceEnvironment(mission.qty);
                if (!runtime.raceStarted)
                {
                    mission.targetPos = start;
                    if (!inPlace) continue;
                    if (Vector3.Distance(playerPos, start) > 90f)
                        continue;
                    runtime.opponent = SpawnRaceRival(mission, start);
                    runtime.raceStarted = true;
                    mission.targetPos = finish;
                    RefreshObjectives();
                    if (HUD.Instance != null)
                        HUD.Instance.ShowMessage(
                            "GO! Beat your rival to the finish "
                            + "checkpoint!", 4f);
                    continue;
                }
                if (!inPlace)
                {
                    // Leaving the race environment/world voids the
                    // run: rival despawns, race re-arms at the start.
                    if (runtime.opponent != null)
                        Destroy(runtime.opponent);
                    runtime.opponent = null;
                    runtime.raceStarted = false;
                    mission.targetPos = start;
                    RefreshObjectives();
                    if (HUD.Instance != null)
                        HUD.Instance.ShowMessage(
                            "Race reset - return to the start "
                            + "checkpoint to race again.", 4f);
                    continue;
                }
                if (runtime.opponent != null)
                {
                    float speed = mission.qty == 0 ? 55f
                        : mission.qty == 1 ? 45f
                        : mission.qty == 2 ? 32f : 30f;
                    Vector3 pos = runtime.opponent.transform.position;
                    Vector3 next = Vector3.MoveTowards(pos, finish,
                        speed * dt);
                    if (mission.qty == 2)
                    {
                        next.y = TerrainGenerator.SampleHeight(
                            next.x, next.z) + 8f;
                    }
                    Vector3 facing = finish - pos;
                    if (facing.sqrMagnitude > 0.01f)
                    {
                        runtime.opponent.transform.rotation =
                            Quaternion.LookRotation(facing.normalized,
                                Vector3.up);
                    }
                    runtime.opponent.transform.position = next;
                    if (Vector3.Distance(next, finish) <= 70f)
                    {
                        FailMission(mission,
                            "your rival reached the finish first");
                        continue;
                    }
                }
                if (Vector3.Distance(playerPos, finish) <= 90f)
                {
                    mission.progress = 1;
                    if (HUD.Instance != null)
                        HUD.Instance.ShowMessage("You win the race!",
                            4f);
                    CompleteMission(mission);
                }
            }
        }

        // ---------- accept / abandon ----------

        /// <summary>§10 API. False when full (3 active) or already accepted.</summary>
        public bool AcceptMission(MissionTemplate template)
        {
            if (template == null)
            {
                return false;
            }
            if (IsReplayingMission)
            {
                if (HUD.Instance != null)
                    HUD.Instance.ShowMessage("Replay in progress — return to your current mission first (pause menu).", 3f);
                return false;
            }
            if (activeMissions.Count >= MaxActiveMissions)
            {
                if (HUD.Instance != null)
                {
                    HUD.Instance.ShowMessage("Mission log full — finish or abandon one first.", 3f);
                }
                return false;
            }
            for (int i = 0; i < activeMissions.Count; i++)
            {
                if (activeMissions[i].id == template.id)
                {
                    return false;
                }
            }

            // Build #415 (Jesse): passenger missions need
            // fitted cabin capacity (Small 3 / Medium 5 /
            // Large 10, stacking), as in GoF2.
            if (template.passengers > 0
                && EquipmentEffects.PassengerCapacity()
                    < template.passengers)
            {
                if (HUD.Instance != null)
                {
                    HUD.Instance.ShowMessage(
                        "Needs cabin capacity for "
                        + template.passengers
                        + " passengers — fit a cabin first "
                        + "(yours: "
                        + EquipmentEffects.PassengerCapacity()
                        + ").", 4f);
                }
                return false;
            }

            // Deep ocean boards: the acceptance fee (deposit) is paid
            // up front (design doc §2.2). Refuse when the player
            // cannot cover it — the mission is not accepted and
            // nothing is charged.
            if (template.deposit > 0)
            {
                GameManager gameManager = GameManager.Instance;
                if (gameManager == null || !gameManager.SpendCredits(template.deposit))
                {
                    if (HUD.Instance != null)
                    {
                        HUD.Instance.ShowMessage("Acceptance fee is " + template.deposit
                            + " cr — not enough credits.", 3f);
                    }
                    return false;
                }
            }

            MissionInstance instance = MissionInstance.FromTemplate(template);
            activeMissions.Add(instance);
            trackedIndex = activeMissions.Count - 1;
            RefreshObjectives();
            if (HUD.Instance != null)
            {
                string feeNote = template.deposit > 0
                    ? " (fee " + template.deposit + " cr paid)" : string.Empty;
                HUD.Instance.ShowMessage("Mission accepted: " + instance.title + feeNote, 3f);
            }
            // Board missions open with a voiced back-and-forth
            // between the contact and the hero (story missions
            // have their own dialogue).
            MissionDialogue.BoardOpening(instance);
            return true;
        }

        /// <summary>§10 API.</summary>
        public void AbandonMission(string missionId)
        {
            if (string.IsNullOrEmpty(missionId))
            {
                return;
            }
            for (int i = 0; i < activeMissions.Count; i++)
            {
                if (activeMissions[i].id == missionId)
                {
                    string title = activeMissions[i].title;
                    MissionInstance abandonedMission = activeMissions[i];
                    if (IsReplayingMission
                        && activeMissions[i].id.StartsWith("replay_story_"))
                    {
                        ReturnFromReplay("Replay abandoned: " + title);
                        return;
                    }
                    CleanupRuntime(activeMissions[i], true);
                    activeMissions.RemoveAt(i);
                    trackedIndex = Mathf.Clamp(trackedIndex, 0, Mathf.Max(0, activeMissions.Count - 1));
                    RefreshObjectives();
                    if (HUD.Instance != null)
                    {
                        HUD.Instance.ShowMessage("Mission abandoned: " + title, 3f);
                    }
                    MissionDialogue.BoardAbandoned(abandonedMission);
                    // A freed slot may unblock a story step that failed
                    // to start while the log was full (pre-flight P1-7).
                    if (StoryManager.Instance != null)
                    {
                        StoryManager.Instance.RetryPendingStep();
                    }
                    return;
                }
            }
        }

        public void CycleTrackedMission()
        {
            if (activeMissions.Count == 0)
            {
                return;
            }
            trackedIndex = (trackedIndex + 1) % activeMissions.Count;
            RefreshObjectives();
        }

        public void SetTrackedMission(int index)
        {
            if (activeMissions.Count == 0)
            {
                return;
            }
            trackedIndex = Mathf.Clamp(index, 0, activeMissions.Count - 1);
            RefreshObjectives();
        }

        /// <summary>
        /// 2026-12-02 (build 32, Jesse): track a mission by
        /// instance — tapping a tracker / board row makes THAT
        /// mission the tracked one, so the diamond, the HUD
        /// objective line, the compass tick and AUTO all follow
        /// it. Before this build CycleTrackedMission /
        /// SetTrackedMission(int) had NO callers anywhere: the
        /// tracked mission was whatever was accepted last (or
        /// index 0 after a save load), and the player could not
        /// change it — with three missions accepted, the marker
        /// pointed at a mission Jesse was not looking for. False
        /// when the mission is not active any more.
        /// </summary>
        public bool SetTrackedMission(MissionInstance mission)
        {
            if (mission == null || activeMissions.Count == 0)
            {
                return false;
            }
            for (int i = 0; i < activeMissions.Count; i++)
            {
                if (activeMissions[i].id == mission.id)
                {
                    trackedIndex = i;
                    RefreshObjectives();
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 2026-12-02 (build 32): live lookup by id — the DEST
        /// picker and the autopilot engage missions by the id
        /// their rows captured, and the mission may have
        /// completed (or been abandoned) since the row was built.
        /// Null when it is not active any more.
        /// </summary>
        public MissionInstance FindActiveMission(string missionId)
        {
            if (string.IsNullOrEmpty(missionId))
            {
                return null;
            }
            for (int i = 0; i < activeMissions.Count; i++)
            {
                if (activeMissions[i].id == missionId)
                {
                    return activeMissions[i];
                }
            }
            return null;
        }

        // ---------- progress events (§10) ----------

        /// <summary>§10 API. Called by RaiderAI / VehicleHealth when a raider dies.
        /// 2026-12-08 (build #296 — per-world missions): the kill
        /// counts only for bounties taken in the SAME world the
        /// kill happened in (killWorld from the kill position's X
        /// band, mission world from the board town it was taken
        /// in). Before this fix ANY raider death anywhere counted
        /// toward every active bounty — a Vossk / Void / Kaamo /
        /// Water bounty completed on a Terran raider kill. The
        /// hunt-area marker still points at the board world's
        /// road; the world gate is the locality rule, not a tight
        /// radius, so a raider that roams off the marked road
        /// still counts as long as it dies in the right world.
        /// Story bounties (steps 2, 5, 6 phase 2) are Terran, so
        /// they still complete on Terran kills.</summary>
        public void OnRaiderKilled(Vector3 killPosition)
        {
            WorldId killWorld = WorldData.WorldForX(killPosition.x);
            for (int i = activeMissions.Count - 1; i >= 0; i--)
            {
                MissionInstance mission = activeMissions[i];
                if (WorldData.WorldOf(mission.from) != killWorld)
                {
                    continue;
                }
                if (mission.hasSecondPhase && mission.secondPhaseActive)
                {
                    mission.secondProgress += 1;
                    RefreshObjectives();
                    if (mission.secondProgress >= mission.secondTarget)
                    {
                        CompleteMission(mission);
                    }
                    continue;
                }
                if (mission.type != MissionType.Bounty)
                {
                    continue;
                }
                mission.progress += 1;
                // §6 step 2: Vex taunts Keith over the radio after the first kill.
                if (mission.isStory && mission.storyStep == 2 && mission.progress == 1
                    && StoryManager.Instance != null)
                {
                    StoryManager.Instance.OnBountyFirstKill(2);
                }
                RefreshObjectives();
                if (mission.progress >= mission.target)
                {
                    CompleteMission(mission);
                }
            }
        }

        /// <summary>
        /// §10 API. Delivery auto-complete on garage entry, with the cargo
        /// consumed; then the board for this town is regenerated (§5).
        /// Idempotent per garage visit: if this visit was already handled
        /// (self-detected in Update, or called directly by W1/W6), a
        /// second call for the same town is a no-op.
        /// </summary>
        public void OnEnteredGarage(TownId town)
        {
            if (garageEntryDone && garageEntryTown == town)
            {
                return;
            }
            garageEntryDone = true;
            garageEntryTown = town;

            TrySettleDeliveries(town);

            GenerateBoard(town);
            RefreshObjectives();
        }

        /// <summary>
        /// 2026-12-02 (build 30): settle every delivery whose
        /// destination is this town and whose cargo is aboard —
        /// consumes the cargo and completes the mission (or starts
        /// the story ambush phase for step 6). Returns true if
        /// anything settled. No board regeneration, no per-visit
        /// guard — safe to call on demand (mission-board tap while
        /// already at the destination, cargo bought after docking).
        /// OnEnteredGarage calls this, then regenerates the board.
        /// </summary>
        public bool TrySettleDeliveries(TownId town)
        {
            EconomyManager economy = EconomyManager.Instance;
            bool settled = false;
            for (int i = activeMissions.Count - 1; i >= 0; i--)
            {
                MissionInstance mission = activeMissions[i];
                if (StoryCampaign.IsCampaignMission(mission))
                {
                    continue;
                }
                bool cargoSettle = mission.type == MissionType.Delivery
                    || mission.type == MissionType.CommodityRequest
                    || mission.type == MissionType.BlockadeRun;
                bool passengerSettle =
                    mission.type == MissionType.PassengerTransport;
                if ((!cargoSettle && !passengerSettle)
                    || mission.to != town)
                {
                    continue;
                }
                if (passengerSettle)
                {
                    settled = true;
                    CompleteMission(mission);
                    continue;
                }
                if (mission.hasSecondPhase && mission.secondPhaseActive)
                {
                    continue;
                }
                if (economy == null || economy.GetCargo(mission.commodity) < mission.qty)
                {
                    continue;
                }
                economy.AddCargo(mission.commodity, -mission.qty);
                settled = true;
                if (mission.hasSecondPhase)
                {
                    // §6 step 6: delivery done, the ambush phase begins.
                    mission.progress = mission.target;
                    mission.secondPhaseActive = true;
                    mission.secondProgress = 0;
                    RefreshObjectives();
                    if (HUD.Instance != null)
                    {
                        HUD.Instance.ShowMessage("Delivery done — something is wrong. Ambush!", 4f);
                    }
                    if (StoryManager.Instance != null)
                    {
                        StoryManager.Instance.OnStepSixAmbush();
                    }
                    continue;
                }
                CompleteMission(mission);
            }
            return settled;
        }

        /// <summary>
        /// §10 API. Drive to the point and stay within ScanRadius for
        /// ScanDuration seconds. Self-driven from Update(); see class notes.
        /// </summary>
        public void OnScanProgress(Vector3 point, float dt)
        {
            if (dt <= 0f)
            {
                return;
            }
            for (int i = activeMissions.Count - 1; i >= 0; i--)
            {
                MissionInstance mission = activeMissions[i];
                if (StoryCampaign.IsCampaignMission(mission))
                {
                    continue;
                }
                if (mission.type != MissionType.Scan
                    && mission.type != MissionType.MissingFolder
                    && mission.type != MissionType.Rescue)
                {
                    continue;
                }
                float radius = mission.type == MissionType.MissingFolder
                    ? 25f : mission.type == MissionType.Rescue
                    ? 40f : ScanRadius;
                float dx = point.x - mission.targetPos.x;
                float dz = point.z - mission.targetPos.z;
                float dy = point.y - mission.targetPos.y;
                if (dx * dx + dz * dz + dy * dy > radius * radius)
                {
                    // Leaving the radius resets the scan.
                    if (mission.scanTimer > 0f)
                    {
                        mission.scanTimer = 0f;
                        mission.progress = 0;
                        mission.lastScanSecond = -1;
                        RefreshObjectives();
                    }
                    continue;
                }
                mission.scanTimer += dt;
                int whole = (int)mission.scanTimer;
                mission.progress = Mathf.Min(whole, mission.target);
                if (whole != mission.lastScanSecond)
                {
                    mission.lastScanSecond = whole;
                    RefreshObjectives();
                    if (HUD.Instance != null && mission.scanTimer < mission.target)
                    {
                        HUD.Instance.ShowMessage("Scanning… " + whole + "/" + mission.target + "s", 1f);
                    }
                }
                if (mission.scanTimer >= mission.target)
                {
                    CompleteMission(mission);
                }
            }
        }

        // ---------- completion / rewards ----------

        private void RefreshDeliveryProgress()
        {
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null)
            {
                return;
            }
            bool changed = false;
            for (int i = 0; i < activeMissions.Count; i++)
            {
                MissionInstance mission = activeMissions[i];
                if (StoryCampaign.IsCampaignMission(mission))
                {
                    continue;
                }
                bool cargoType = mission.type == MissionType.Delivery
                    || mission.type == MissionType.CommodityRequest
                    || mission.type == MissionType.BlockadeRun
                    || mission.type == MissionType.SpaceWaste
                    || mission.type == MissionType.Salvage
                    || mission.type == MissionType.AsteroidMining;
                if (!cargoType)
                {
                    continue;
                }
                if (mission.hasSecondPhase && mission.secondPhaseActive)
                {
                    continue;
                }
                int held;
                if (mission.type == MissionType.SpaceWaste
                    || mission.type == MissionType.Salvage
                    || mission.type == MissionType.AsteroidMining)
                {
                    MissionRuntime runtime = RuntimeFor(mission);
                    int now = CargoBaselineFor(mission);
                    held = Mathf.Clamp(now - runtime.baselineCargo,
                        0, mission.qty);
                    if (held >= mission.target)
                    {
                        CompleteMission(mission);
                        changed = true;
                        continue;
                    }
                }
                else
                {
                    held = Mathf.Min(
                        economy.GetCargo(mission.commodity), mission.qty);
                }
                if (held != mission.progress)
                {
                    mission.progress = held;
                    changed = true;
                }
            }
            if (changed)
            {
                RefreshObjectives();
            }
        }

        /// <summary>Story campaign director completion entry point.</summary>
        public void CompleteCampaignMission(MissionInstance mission)
        {
            if (mission != null && activeMissions.Contains(mission))
            {
                CompleteMission(mission);
            }
        }

        private void CompleteMission(MissionInstance mission)
        {
            if (IsReplayingMission && mission.id.StartsWith("replay_story_"))
            {
                // Replay pays its normal reward but never advances
                // the story, faction standing, or completed list.
                GameManager replayGm = GameManager.Instance;
                if (replayGm != null) replayGm.AddCredits(mission.reward);
                ReturnFromReplay("Replay complete: " + mission.title
                    + "  +" + mission.reward + " cr");
                return;
            }
            CleanupRuntime(mission, true);
            activeMissions.Remove(mission);
            completedMissionIds.Add(mission.id);
            trackedIndex = Mathf.Clamp(trackedIndex, 0, Mathf.Max(0, activeMissions.Count - 1));

            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                gameManager.AddCredits(mission.reward);
                gameManager.AddReputation(mission.isStory ? 2 : 1);
            }
            if (HUD.Instance != null)
            {
                HUD.Instance.ShowMessage("Mission complete: " + mission.title
                    + "  +" + mission.reward + " cr", 4f);
            }
            RefreshObjectives();
            MissionDialogue.BoardComplete(mission);

            if (mission.isStory && StoryManager.Instance != null)
            {
                StoryManager.Instance.OnStoryMissionComplete(mission.storyStep);
            }

            // A freed slot may unblock a story step that failed to start
            // while the log was full (pre-flight fix P1-7).
            if (StoryManager.Instance != null)
            {
                StoryManager.Instance.RetryPendingStep();
            }
        }

        private void RefreshObjectives()
        {
            if (ObjectiveMarker.Instance != null)
            {
                ObjectiveMarker.Instance.RefreshFromMissions();
            }
            if (HUD.Instance != null)
            {
                HUD.Instance.RefreshTracker();
            }
        }

        // ---------- save / load ----------

        /// <summary>
        /// Save payload for W3 SaveSystem: active missions + completed ids.
        /// Board missions are NOT saved — boards regenerate on garage entry.
        /// </summary>
        public List<MissionSaveData> GetSaveData()
        {
            // Saving during a replay saves the real current
            // mission state, never the replay.
            List<MissionInstance> source = IsReplayingMission
                ? replaySnapshot : activeMissions;
            List<MissionSaveData> saves = new List<MissionSaveData>(source.Count);
            for (int i = 0; i < source.Count; i++)
            {
                saves.Add(source[i].ToSaveData());
            }
            return saves;
        }

        public void RestoreFromSave(List<MissionSaveData> saves, List<string> completedIds)
        {
            CleanupAllRuntimes();
            replaySnapshot = null;
            ReplayStoryStep = 0;
            activeMissions.Clear();
            completedMissionIds.Clear();
            if (saves != null)
            {
                for (int i = 0; i < saves.Count; i++)
                {
                    if (saves[i] == null)
                    {
                        continue;
                    }
                    activeMissions.Add(MissionInstance.FromSaveData(saves[i]));
                }
            }
            if (completedIds != null)
            {
                completedMissionIds.AddRange(completedIds);
            }
            trackedIndex = 0;
            RefreshObjectives();
        }

        private void CleanupAllRuntimes()
        {
            List<MissionInstance> copy = new List<MissionInstance>(activeMissions);
            for (int i = 0; i < copy.Count; i++)
                CleanupRuntime(copy[i], true);
            runtimes.Clear();
        }

        /// <summary>Build #522 (Jesse): replay a completed story
        /// mission. Current active missions are snapshotted and
        /// swapped out so replay progress cannot touch them.</summary>
        public bool StartReplayMission(int step)
        {
            if (IsReplayingMission || step < 1 || step > StoryCampaign.LastStep
                || StoryManager.Instance == null
                || step > StoryManager.Instance.StoryStep)
                return false;
            MissionTemplate template = StoryManager.BuildStoryTemplate(step);
            if (template == null) return false;
            replaySnapshot = new List<MissionInstance>(activeMissions);
            replaySnapshotTracked = trackedIndex;
            for (int i = 0; i < replaySnapshot.Count; i++)
                CleanupRuntime(replaySnapshot[i], true);
            activeMissions.Clear();
            template.id = "replay_story_" + step;
            MissionInstance instance = MissionInstance.FromTemplate(template);
            instance.title = "Replay: " + instance.title;
            activeMissions.Add(instance);
            trackedIndex = 0;
            ReplayStoryStep = step;
            RefreshObjectives();
            if (HUD.Instance != null)
                HUD.Instance.ShowMessage("Replaying: " + instance.title, 3f);
            StoryManager.Instance.ShowReplayIntroDialogue(step);
            return true;
        }

        /// <summary>Build #522: leave the replay and restore the
        /// exact current mission state held at replay start.</summary>
        public bool ReturnFromReplay(string message)
        {
            if (!IsReplayingMission) return false;
            CleanupAllRuntimes();
            activeMissions.Clear();
            activeMissions.AddRange(replaySnapshot);
            trackedIndex = Mathf.Clamp(replaySnapshotTracked, 0,
                Mathf.Max(0, activeMissions.Count - 1));
            replaySnapshot = null;
            ReplayStoryStep = 0;
            RefreshObjectives();
            if (HUD.Instance != null && !string.IsNullOrEmpty(message))
                HUD.Instance.ShowMessage(message
                    + " — back to your current mission.", 4f);
            return true;
        }

        /// <summary>
        /// New Game reset (called by MainMenuUI). GameManager.StartNewGame
        /// resets credits/reputation/vehicles only, so missions, boards
        /// and visit counts are cleared here.
        /// </summary>
        public void ResetForNewGame()
        {
            CleanupAllRuntimes();
            replaySnapshot = null;
            ReplayStoryStep = 0;
            activeMissions.Clear();
            completedMissionIds.Clear();
            boards.Clear();
            visitCounts.Clear();
            trackedIndex = 0;
            garageEntryDone = false;
            RefreshObjectives();
        }
    }
}
