using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Runtime director for the post-Vex story campaign: travel legs,
    /// checkpoints, race opponent, boss/battle spawns, escortee and
    /// test-flight timer. One active campaign mission at a time (the
    /// sequential story chain guarantees it; a MISSION CHANGER replay
    /// is refused while a story mission is active). Progress is the
    /// saved MissionInstance.progress: 0-1 = travel legs done,
    /// 2+ = objective stages done, so a save/load resumes mid-mission
    /// and spawns/timers simply restart for the current stage.
    /// </summary>
    public class StoryCampaignDirector : MonoBehaviour
    {
        private static StoryCampaignDirector instance;

        public static void Ensure()
        {
            if (instance == null)
            {
                GameObject go = new GameObject("StoryCampaignDirector");
                instance = go.AddComponent<StoryCampaignDirector>();
            }
        }

        private string trackedMissionId = string.Empty;
        private int trackedProgress = -1;
        private float holdTimer;
        private float stageTimer;
        private float routeTimer;
        private bool raceStarted;
        private GameObject opponent;
        private GameObject escortee;
        private readonly List<GameObject> spawnedHostiles =
            new List<GameObject>();
        private GameObject bossObject;
        private bool hostilesSpawned;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
        }

        // ---------- checkpoint geometry ----------

        private static Vector3 LocalPoint(WorldId world, float x, float y,
            float z)
        {
            return new Vector3(WorldData.WorldOffsetFor(world) + x, y, z);
        }

        private static Vector3 LandPoint(WorldId world, float x, float z)
        {
            Vector3 point = LocalPoint(world, x, 0f, z);
            point.y = TerrainGenerator.SampleHeight(point.x, point.z) + 8f;
            return point;
        }

        /// <summary>The objective checkpoint for a stage (0-based
        /// objective stage), in render space for the destination
        /// world. Recomputed on demand so floating-origin shifts
        /// never stale it.</summary>
        public static Vector3 ObjectivePoint(int step, int stage)
        {
            WorldId dest = StoryCampaign.DestinationWorld(step);
            int slot = StoryCampaign.SlotOfStep(step);
            float spread = (slot % 5 - 2) * 220f;
            switch (StoryCampaign.TypeForStep(step))
            {
                case MissionType.Courier:
                case MissionType.CommodityRequest:
                    return WorldData.TownPos(
                        StoryCampaign.DestinationTown(step))
                        + new Vector3(0f, 10f, 0f);
                case MissionType.Rescue:
                case MissionType.PassengerTransport:
                case MissionType.MissingFolder:
                    return stage == 0
                        ? LandPoint(dest, -350f + spread, 250f)
                        : WorldData.TownPos(
                            StoryCampaign.DestinationTown(step))
                            + new Vector3(0f, 10f, 0f);
                case MissionType.Race:
                    return RaceFinishPoint(step);
                case MissionType.Scan:
                    return LandPoint(dest, -100f + spread, -300f);
                case MissionType.Escort:
                    return WorldData.TownPos(
                        StoryCampaign.DestinationTown(step))
                        + new Vector3(0f, 10f, 0f);
                case MissionType.PirateBattle:
                case MissionType.Boss:
                    return LandPoint(dest, 300f + spread, 100f);
                case MissionType.Salvage:
                case MissionType.AsteroidMining:
                    return LandPoint(dest,
                        -500f + stage * 500f, -100f + stage * 300f);
                case MissionType.TestFlight:
                case MissionType.Patrol:
                case MissionType.BlockadeRun:
                    return LocalPoint(dest,
                        -750f + stage * 500f,
                        380f + (stage % 2) * 180f,
                        -250f + stage * 350f);
                case MissionType.SpaceWaste:
                    return new Vector3(
                        JumpGateSystem.SpaceCenterXFor(dest)
                            - 500f + stage * 500f,
                        JumpGateSystem.SpaceCenterY
                            + (stage % 2) * 80f - 40f,
                        JumpGateSystem.SpaceCenterZ - 350f + stage * 350f);
                default:
                    return LandPoint(dest, spread, 0f);
            }
        }

        public static Vector3 RaceStartPoint(int step)
        {
            WorldId dest = StoryCampaign.DestinationWorld(step);
            switch (StoryCampaign.RaceEnvironmentForStep(step))
            {
                case 0:
                    return new Vector3(
                        JumpGateSystem.SpaceCenterXFor(dest) - 700f,
                        JumpGateSystem.SpaceCenterY,
                        JumpGateSystem.SpaceCenterZ - 400f);
                case 1:
                    return LocalPoint(dest, -900f, 420f, -200f);
                case 3:
                    return LocalPoint(dest, -900f, -30f, -1400f);
                default:
                    return LandPoint(dest, -900f, -400f);
            }
        }

        public static Vector3 RaceFinishPoint(int step)
        {
            WorldId dest = StoryCampaign.DestinationWorld(step);
            switch (StoryCampaign.RaceEnvironmentForStep(step))
            {
                case 0:
                    return new Vector3(
                        JumpGateSystem.SpaceCenterXFor(dest) + 700f,
                        JumpGateSystem.SpaceCenterY,
                        JumpGateSystem.SpaceCenterZ + 400f);
                case 1:
                    return LocalPoint(dest, 900f, 420f, 900f);
                case 3:
                    return LocalPoint(dest, 900f, -30f, -800f);
                default:
                    return LandPoint(dest, 900f, 800f);
            }
        }

        private static float CheckpointRadius(int step)
        {
            MissionType type = StoryCampaign.TypeForStep(step);
            if (type == MissionType.Race
                || type == MissionType.TestFlight
                || type == MissionType.Patrol
                || type == MissionType.BlockadeRun
                || type == MissionType.SpaceWaste)
            {
                return 90f;
            }
            return 70f;
        }

        private static float HoldSeconds(int step)
        {
            switch (StoryCampaign.TypeForStep(step))
            {
                case MissionType.Scan: return 8f;
                case MissionType.MissingFolder: return 6f;
                case MissionType.AsteroidMining: return 6f;
                case MissionType.SpaceWaste: return 4f;
                case MissionType.Patrol:
                case MissionType.BlockadeRun: return 0f;
                default: return 3f;
            }
        }

        /// <summary>Where the objective marker / DEST should point.</summary>
        public static Vector3 CurrentTargetFor(MissionInstance mission)
        {
            int step = mission.storyStep;
            if (mission.progress < 2)
            {
                WorldId leg = StoryCampaign.LegWorld(step, mission.progress);
                return WorldData.TownPos(
                    (TownId)MissionManager.BaseTownFor(leg));
            }
            int stage = mission.progress - 2;
            if (StoryCampaign.TypeForStep(step) == MissionType.Race
                && instance != null && !instance.raceStarted
                && instance.trackedMissionId == mission.id)
            {
                return RaceStartPoint(step);
            }
            return ObjectivePoint(step, stage);
        }

        // ---------- runtime ----------

        private MissionInstance ActiveCampaignMission()
        {
            MissionManager manager = MissionManager.Instance;
            if (manager == null)
            {
                return null;
            }
            for (int i = 0; i < manager.ActiveMissions.Count; i++)
            {
                if (StoryCampaign.IsCampaignMission(
                    manager.ActiveMissions[i]))
                {
                    return manager.ActiveMissions[i];
                }
            }
            return null;
        }

        private void CleanupSpawned(bool destroyHostiles)
        {
            if (opponent != null)
            {
                Destroy(opponent);
                opponent = null;
            }
            if (escortee != null)
            {
                Destroy(escortee);
                escortee = null;
            }
            if (destroyHostiles)
            {
                for (int i = 0; i < spawnedHostiles.Count; i++)
                {
                    if (spawnedHostiles[i] != null)
                    {
                        Destroy(spawnedHostiles[i]);
                    }
                }
                spawnedHostiles.Clear();
                bossObject = null;
                hostilesSpawned = false;
            }
            raceStarted = false;
        }

        private void RefreshTracker()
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

        private void ShowMessage(string text, float seconds)
        {
            if (HUD.Instance != null)
            {
                HUD.Instance.ShowMessage(text, seconds);
            }
        }

        private void Advance(MissionInstance mission, string message)
        {
            mission.progress += 1;
            holdTimer = 0f;
            stageTimer = 0f;
            trackedProgress = mission.progress;
            RefreshTracker();
            if (mission.progress >= mission.target)
            {
                CleanupSpawned(false);
                trackedMissionId = string.Empty;
                trackedProgress = -1;
                MissionManager.Instance.CompleteCampaignMission(mission);
                return;
            }
            if (!string.IsNullOrEmpty(message))
            {
                ShowMessage(message, 5f);
            }
        }

        private void Update()
        {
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
            MissionInstance mission = ActiveCampaignMission();
            if (mission == null)
            {
                if (trackedMissionId != string.Empty)
                {
                    CleanupSpawned(true);
                    trackedMissionId = string.Empty;
                    trackedProgress = -1;
                }
                return;
            }
            if (trackedMissionId != mission.id)
            {
                CleanupSpawned(true);
                trackedMissionId = mission.id;
                trackedProgress = mission.progress;
                holdTimer = 0f;
                stageTimer = 0f;
                routeTimer = 0f;
            }
            if (trackedProgress != mission.progress)
            {
                trackedProgress = mission.progress;
                holdTimer = 0f;
                stageTimer = 0f;
            }

            int step = mission.storyStep;
            Vector3 playerPos =
                gameManager.PlayerVehicle.transform.position;

            // Travel legs: arrive in each leg world, in order.
            if (mission.progress < 2)
            {
                WorldId leg = StoryCampaign.LegWorld(step, mission.progress);
                if (GameManager.CurrentWorld == leg)
                {
                    int nextLeg = mission.progress + 1;
                    string message = nextLeg < 2
                        ? "Arrived at " + GalaxyTravel.DisplayName(leg)
                            + ". Next leg: "
                            + GalaxyTravel.DisplayName(
                                StoryCampaign.LegWorld(step, nextLeg))
                            + " - use the Galaxy Map or Khador Drive."
                        : "Arrived at " + GalaxyTravel.DisplayName(leg)
                            + ". Final leg: "
                            + GalaxyTravel.DisplayName(
                                StoryCampaign.DestinationWorld(step))
                            + " - use the Galaxy Map or Khador Drive.";
                    Advance(mission, message);
                }
                return;
            }

            // Objective phase only runs in the destination world.
            if (GameManager.CurrentWorld
                != StoryCampaign.DestinationWorld(step))
            {
                return;
            }

            int stage = mission.progress - 2;
            MissionType type = StoryCampaign.TypeForStep(step);
            stageTimer += Time.deltaTime;

            switch (type)
            {
                case MissionType.Race:
                    TickRace(mission, playerPos);
                    break;
                case MissionType.TestFlight:
                    TickTestFlight(mission, playerPos, stage);
                    break;
                case MissionType.PirateBattle:
                case MissionType.Boss:
                    TickCombat(mission, stage);
                    break;
                case MissionType.Escort:
                    TickEscort(mission, playerPos);
                    break;
                default:
                    TickCheckpoint(mission, playerPos, stage);
                    break;
            }
        }

        private void TickCheckpoint(MissionInstance mission,
            Vector3 playerPos, int stage)
        {
            int step = mission.storyStep;
            Vector3 point = ObjectivePoint(step, stage);
            if (Vector3.Distance(playerPos, point)
                > CheckpointRadius(step))
            {
                holdTimer = 0f;
                return;
            }
            holdTimer += Time.deltaTime;
            if (holdTimer >= HoldSeconds(step))
            {
                Advance(mission, "Objective stage complete - "
                    + StoryCampaign.TypeLabel(
                        StoryCampaign.TypeForStep(step)) + ".");
            }
        }

        private void TickTestFlight(MissionInstance mission,
            Vector3 playerPos, int stage)
        {
            int step = mission.storyStep;
            const float parSeconds = 240f;
            routeTimer += Time.deltaTime;
            if (routeTimer > parSeconds)
            {
                routeTimer = 0f;
                mission.progress = 2;
                trackedProgress = 2;
                RefreshTracker();
                ShowMessage("Test flight over par time - route reset. "
                    + "Fly the four checkpoints again.", 6f);
                return;
            }
            Vector3 point = ObjectivePoint(step, stage);
            if (Vector3.Distance(playerPos, point)
                <= CheckpointRadius(step))
            {
                Advance(mission, "Test checkpoint " + (stage + 1)
                    + "/4 cleared.");
            }
        }

        private GameObject SpawnMarkerVehicle(string name, Vector3 pos,
            bool hostile, VehicleId vehicleId)
        {
            GameObject vehicle = VehicleBuilder.BuildVehicle(
                vehicleId, hostile);
            if (vehicle == null)
            {
                return null;
            }
            vehicle.name = name;
            vehicle.transform.position = pos;
            VehicleController controller =
                vehicle.GetComponent<VehicleController>();
            if (controller != null)
            {
                controller.enabled = false;
            }
            return vehicle;
        }

        private void TickRace(MissionInstance mission, Vector3 playerPos)
        {
            int step = mission.storyStep;
            Vector3 start = RaceStartPoint(step);
            Vector3 finish = RaceFinishPoint(step);
            if (!raceStarted)
            {
                if (Vector3.Distance(playerPos, start) <= 90f)
                {
                    opponent = SpawnMarkerVehicle(
                        StoryCampaign.CharacterNameForStep(step)
                            + " - "
                            + StoryCampaign.CharacterVehicleNameForStep(step),
                        start + new Vector3(25f, 0f, 0f), true,
                        StoryCampaign.CharacterVehicleForStep(step));
                    if (opponent != null)
                    {
                        RaiderAI ai = opponent.GetComponent<RaiderAI>();
                        if (ai == null)
                        {
                            ai = opponent.AddComponent<RaiderAI>();
                        }
                        // Tougher than any gun: the race is won by
                        // arriving first, not by shooting the rival.
                        ai.Setup(opponent.transform.position, -1, true,
                            999999f);
                        ai.enabled = false;
                    }
                    raceStarted = true;
                    stageTimer = 0f;
                    RefreshTracker();
                    ShowMessage("GO! Beat "
                        + StoryCampaign.CharacterNameForStep(step)
                        + " in the "
                        + StoryCampaign.CharacterVehicleNameForStep(step)
                        + " to the finish checkpoint!", 4f);
                }
                return;
            }

            // Rival drives/flies straight for the finish, speed
            // scaling with the section. Land/ocean rivals follow
            // their environment height.
            if (opponent != null)
            {
                int environment =
                    StoryCampaign.RaceEnvironmentForStep(step);
                float speed = (environment == 0 ? 55f
                    : environment == 1 ? 45f
                    : environment == 2 ? 32f : 30f)
                    + StoryCampaign.SectionOfStep(step) * 3f;
                Vector3 pos = opponent.transform.position;
                Vector3 next = Vector3.MoveTowards(pos, finish,
                    speed * Time.deltaTime);
                if (environment == 2)
                {
                    next.y = TerrainGenerator.SampleHeight(next.x, next.z)
                        + 8f;
                }
                Vector3 facing = finish - pos;
                if (facing.sqrMagnitude > 0.01f)
                {
                    opponent.transform.rotation = Quaternion.LookRotation(
                        facing.normalized, Vector3.up);
                }
                opponent.transform.position = next;
                if (Vector3.Distance(next, finish) <= 70f)
                {
                    CleanupSpawned(false);
                    RefreshTracker();
                    ShowMessage(StoryCampaign.CharacterNameForStep(step)
                        + " reached the finish first - "
                        + "race lost. Return to the start checkpoint "
                        + "and race again.", 6f);
                    return;
                }
            }
            if (Vector3.Distance(playerPos, finish)
                <= CheckpointRadius(step))
            {
                ShowMessage("You win the race - "
                    + StoryCampaign.CharacterNameForStep(step)
                    + " is beaten!", 4f);
                Advance(mission, string.Empty);
            }
        }

        private void TickEscort(MissionInstance mission, Vector3 playerPos)
        {
            int step = mission.storyStep;
            Vector3 town = ObjectivePoint(step, 0);
            if (escortee == null)
            {
                Vector3 start = LandPoint(
                    StoryCampaign.DestinationWorld(step), -700f, -300f);
                escortee = SpawnMarkerVehicle(
                    StoryCampaign.CharacterNameForStep(step)
                        + " - "
                        + StoryCampaign.CharacterVehicleNameForStep(step),
                    start, false,
                    StoryCampaign.CharacterVehicleForStep(step));
                if (escortee == null)
                {
                    return;
                }
                ShowMessage(StoryCampaign.CharacterNameForStep(step)
                    + " is moving in the "
                    + StoryCampaign.CharacterVehicleNameForStep(step)
                    + " - stay within 350 m.", 5f);
            }
            Vector3 pos = escortee.transform.position;
            if (Vector3.Distance(playerPos, pos) <= 350f)
            {
                Vector3 next = Vector3.MoveTowards(pos, town,
                    18f * Time.deltaTime);
                next.y = TerrainGenerator.SampleHeight(next.x, next.z)
                    + 8f;
                Vector3 facing = town - pos;
                facing.y = 0f;
                if (facing.sqrMagnitude > 0.01f)
                {
                    escortee.transform.rotation = Quaternion.LookRotation(
                        facing.normalized, Vector3.up);
                }
                escortee.transform.position = next;
                pos = next;
            }
            if (Vector3.Distance(pos, town) <= 90f)
            {
                Advance(mission,
                    StoryCampaign.CharacterNameForStep(step)
                    + " delivered safely.");
            }
        }

        private void TickCombat(MissionInstance mission, int stage)
        {
            int step = mission.storyStep;
            MissionType type = StoryCampaign.TypeForStep(step);
            if (!hostilesSpawned)
            {
                Vector3 point = ObjectivePoint(step, 0);
                RaiderSpawner spawner = RaiderSpawner.Instance;
                if (spawner == null)
                {
                    return;
                }
                if (type == MissionType.Boss)
                {
                    int section = StoryCampaign.SectionOfStep(step);
                    float bossHealth = (6000f + section * 3000f)
                        * (StoryCampaign.PatternSlotOfStep(step)
                            == StoryCampaign.MissionsPerSection - 1
                            ? 2f : 1f);
                    bossObject = spawner.SpawnCampaignRaider(point,
                        StoryCampaign.BossNameForStep(step) + " - "
                            + StoryCampaign.CharacterNameForStep(step),
                        bossHealth, true,
                        StoryCampaign.CharacterVehicleForStep(step));
                    if (bossObject != null)
                    {
                        spawnedHostiles.Add(bossObject);
                    }
                    int wingmen = 2 + section % 3;
                    for (int i = 0; i < wingmen; i++)
                    {
                        GameObject wingman = spawner.SpawnCampaignRaider(
                            point + new Vector3(60f * (i + 1), 0f,
                                40f * (i % 2 == 0 ? 1 : -1)),
                            "Boss Wingman", 3000f, false,
                            VehicleId.Duster);
                        if (wingman != null)
                        {
                            spawnedHostiles.Add(wingman);
                        }
                    }
                    ShowMessage(StoryCampaign.BossNameForStep(step)
                        + " is here, commanded by "
                        + StoryCampaign.CharacterNameForStep(step)
                        + " in the "
                        + StoryCampaign.CharacterVehicleNameForStep(step)
                        + " - destroy the boss!", 6f);
                }
                else
                {
                    int remaining = StoryCampaign.BattleCountForStep(step)
                        - stage;
                    for (int i = 0; i < remaining; i++)
                    {
                        bool captain = i == 0 && stage == 0;
                        GameObject raider = spawner.SpawnCampaignRaider(
                            point + new Vector3(50f * i, 0f,
                                40f * (i % 2 == 0 ? 1 : -1)),
                            captain
                                ? StoryCampaign.CharacterNameForStep(step)
                                    + " - "
                                    + StoryCampaign
                                        .CharacterVehicleNameForStep(step)
                                : "Pirate Raider",
                            3000f, false,
                            captain
                                ? StoryCampaign.CharacterVehicleForStep(step)
                                : VehicleId.Duster);
                        if (raider != null)
                        {
                            spawnedHostiles.Add(raider);
                        }
                    }
                    ShowMessage(remaining
                        + " Pirate raiders at the marked point, led by "
                        + StoryCampaign.CharacterNameForStep(step)
                        + " in the "
                        + StoryCampaign.CharacterVehicleNameForStep(step)
                        + "!", 5f);
                }
                hostilesSpawned = true;
                return;
            }

            if (type == MissionType.Boss)
            {
                if (bossObject == null || IsDead(bossObject))
                {
                    Advance(mission, StoryCampaign.BossNameForStep(step)
                        + " destroyed!");
                }
                return;
            }

            int dead = 0;
            for (int i = 0; i < spawnedHostiles.Count; i++)
            {
                if (spawnedHostiles[i] == null
                    || IsDead(spawnedHostiles[i]))
                {
                    dead++;
                }
            }
            int targetDead = stage + 1;
            // stage counts kills already credited; spawned list was
            // built for the remaining count at spawn time.
            int creditedAtSpawn = StoryCampaign.BattleCountForStep(step)
                - spawnedHostiles.Count;
            if (dead + creditedAtSpawn >= targetDead
                && mission.progress < mission.target)
            {
                Advance(mission, "Raider destroyed ("
                    + (stage + 1) + "/"
                    + StoryCampaign.BattleCountForStep(step) + ").");
            }
        }

        private static bool IsDead(GameObject vehicle)
        {
            RaiderAI ai = vehicle.GetComponent<RaiderAI>();
            return ai != null && ai.CurrentState == RaiderState.Dead;
        }
    }
}
