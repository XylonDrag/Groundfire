using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Build #516 (Jesse 2026-12-24): The Black Hole — one space
    /// area on the Galaxy Map, no station, no planet. A giant
    /// black hole (Jesse's supplied mesh: "Theia Prime F - The
    /// Black Hole" by ADITYA 3D (@aditya299792), credited in
    /// CreditsUI) stands at the area centre, and 15 Independence
    /// Day alien fighter craft spawn coming out of it
    /// continuously — the count is topped back up to 15 as they
    /// are destroyed, for as long as the player is in the area.
    /// Story (Jesse follow-up): an unknown alien race is
    /// invading all the known regions from this hole and Keith
    /// is tasked to investigate it (LONG story chapter); Black
    /// Hole incursions alternate with Void incursions on
    /// planets (VoidIncursion). Follow-up (Jesse): nine ID4
    /// City Destroyers sit completely still in a wide circle
    /// around the black hole at the centre, spread apart so
    /// they are not crowded, and each one continuously spawns
    /// five ID4 fighters of its own (topped back up to five
    /// per destroyer as they are destroyed). The fighters
    /// fire purple
    /// energy plasma blasts. All travel channels reach
    /// it and leave it: Galaxy Map (its own category page),
    /// Khador Drive, DEST (system jumpgate row), and the system
    /// jumpgate standing in its space (previous/next system).
    /// Numbers beyond Jesse's spec (900 m disk, spawn cadence,
    /// fighter faction) are Jewel's calls, flagged in the notes.
    /// </summary>
    public class BlackHoleArea : MonoBehaviour
    {
        public const int FighterCount = 15;
        public const int DestroyerCount = 9;
        public const int FightersPerDestroyer = 5;
        // Jewel's calls (flagged): the player City Destroyer
        // is 7,500 m across — nine at full scale could not
        // ring a 900 m hole inside the 2,000 m space box or
        // the 6,000 m space far plane, so the arena
        // destroyers are scaled to 600 m discs on a 1,400 m
        // ring: adjacent centres 958 m apart (358 m of clear
        // space between rims), inner rims 1,100 m from the
        // centre (650 m clear of the disk edge).
        private const float DestroyerRingRadius = 1400f;
        private const float DestroyerScale = 0.08f;
        // Supplied mesh bounds: 43.2 x 14.2 x 42.5 units, so
        // this scale makes the disk 900 m across, ~296 m tall.
        private const float MeshScale = 900f / 43.2f;

        private static BlackHoleArea s_instance;
        private static bool s_meshBuilt;
        private static Transform s_disk;
        private readonly List<NpcAI> fighters = new List<NpcAI>();
        private class DestroyerSlot
        {
            public NpcAI Destroyer;
            public Vector3 Position;
            public readonly List<NpcAI> Fighters =
                new List<NpcAI>();
        }
        private readonly List<DestroyerSlot> destroyers =
            new List<DestroyerSlot>();
        private bool wasInArea;
        private float topUpTimer;
        private int spawnCursor;

        /// <summary>The black hole centre — the area's station
        /// point (there is no station; the hole stands there).</summary>
        public static Vector3 Center
        {
            get
            {
                return JumpGateSystem.StationPositionFor(
                    WorldId.BlackHole);
            }
        }

        /// <summary>Arrival point for every channel: 650 m
        /// south of the centre, clear of the 450 m disk radius,
        /// facing the hole (yaw 180, the space-arrival facing).</summary>
        public static Vector3 ArrivalPosition
        {
            get { return Center + new Vector3(0f, 10f, 650f); }
        }

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            Ensure();
        }

        public static void Ensure()
        {
            if (s_instance != null) return;
            GameObject go = new GameObject("BlackHoleArea");
            s_instance = go.AddComponent<BlackHoleArea>();
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            if (s_instance != null && s_instance != this)
            {
                Destroy(gameObject);
                return;
            }
            s_instance = this;
        }

        private void Update()
        {
            bool inArea = GameManager.CurrentWorld
                    == WorldId.BlackHole
                && JumpGateSystem.IsInSpace;
            if (inArea && !wasInArea)
            {
                SpaceEnvironment.EnsureBlackHole();
                EnsureMesh();
                EnsureDestroyers();
                topUpTimer = 0f;
                spawnCursor = 0;
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage(
                        "THE BLACK HOLE — this is where the "
                        + "invaders are coming from! Nine City "
                        + "Destroyers ring it, launching alien "
                        + "fighters!", 6f);
                }
            }
            else if (!inArea && wasInArea)
            {
                DespawnAll();
            }
            wasInArea = inArea;
            if (s_disk != null)
            {
                // Slow accretion spin, only while it can be seen.
                s_disk.gameObject.SetActive(inArea);
                if (inArea)
                {
                    s_disk.Rotate(0f, 2.5f * Time.deltaTime, 0f,
                        Space.Self);
                }
            }
            if (!inArea) return;
            topUpTimer -= Time.deltaTime;
            if (topUpTimer > 0f) return;
            // One fresh fighter per tick, round-robin across
            // the hole and the nine destroyers, so up to 60
            // fighters stream in instead of popping in as a
            // block; destroyed ones are replaced the same
            // way, continuously (15 from the hole, five from
            // each living destroyer).
            topUpTimer = 0.35f;
            fighters.RemoveAll(f => f == null);
            for (int i = 0; i < destroyers.Count; i++)
            {
                destroyers[i].Fighters.RemoveAll(f => f == null);
            }
            for (int step = 0; step <= DestroyerCount; step++)
            {
                int source = (spawnCursor + step)
                    % (DestroyerCount + 1);
                if (source == 0)
                {
                    if (fighters.Count < FighterCount)
                    {
                        spawnCursor = source + 1;
                        SpawnFighter(null);
                        return;
                    }
                }
                else
                {
                    DestroyerSlot slot = destroyers[source - 1];
                    if (slot.Destroyer != null
                        && slot.Fighters.Count
                            < FightersPerDestroyer)
                    {
                        spawnCursor = source + 1;
                        SpawnFighter(slot);
                        return;
                    }
                }
            }
        }

        private void DespawnAll()
        {
            for (int i = 0; i < fighters.Count; i++)
            {
                if (fighters[i] != null)
                {
                    Destroy(fighters[i].gameObject);
                }
            }
            fighters.Clear();
            for (int i = 0; i < destroyers.Count; i++)
            {
                DestroyerSlot slot = destroyers[i];
                for (int j = 0; j < slot.Fighters.Count; j++)
                {
                    if (slot.Fighters[j] != null)
                    {
                        Destroy(slot.Fighters[j].gameObject);
                    }
                }
                slot.Fighters.Clear();
                if (slot.Destroyer != null)
                {
                    Destroy(slot.Destroyer.gameObject);
                    slot.Destroyer = null;
                }
            }
            destroyers.Clear();
        }

        private void EnsureDestroyers()
        {
            if (destroyers.Count > 0) return;
            Vector3 centre = Center;
            for (int i = 0; i < DestroyerCount; i++)
            {
                // 20-degree offset keeps a gap on the south
                // arrival bearing; one destroyer every 40
                // degrees around the hole.
                float angle = (20f + i * 40f) * Mathf.Deg2Rad;
                Vector3 pos = centre + new Vector3(
                    Mathf.Sin(angle) * DestroyerRingRadius, 0f,
                    Mathf.Cos(angle) * DestroyerRingRadius);
                DestroyerSlot slot = new DestroyerSlot();
                slot.Position = pos;
                destroyers.Add(slot);
                GameObject go = null;
                try
                {
                    go = VehicleBuilder.BuildVehicle(
                        VehicleId.CityDestroyerID4, false);
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("[BlackHoleArea] City "
                        + "Destroyer build failed (skipped): "
                        + e.Message);
                    continue;
                }
                if (go == null) continue;
                go.name = "BlackHoleCityDestroyer_ID4_" + (i + 1);
                go.transform.position = pos;
                go.transform.localScale =
                    Vector3.one * DestroyerScale;
                Vector3 toCentre = centre - pos;
                toCentre.y = 0f;
                if (toCentre.sqrMagnitude > 1f)
                {
                    go.transform.rotation =
                        Quaternion.LookRotation(
                            toCentre.normalized);
                }
                NpcAI npc = go.GetComponent<NpcAI>();
                if (npc == null) npc = go.AddComponent<NpcAI>();
                GameManager gm = GameManager.Instance;
                npc.Setup(pos, true, false,
                    VehicleId.CityDestroyerID4,
                    // Jewel's call: ten times the standard NPC
                    // hull — a City Destroyer should not pop
                    // like a fighter.
                    NpcAI.HullForNpcVehicle(
                        VehicleId.CityDestroyerID4) * 10f,
                    NpcAI.HostileDamageFraction
                        * (gm != null && gm.PlayerVehicle != null
                            && gm.PlayerVehicle.Data != null
                            ? gm.PlayerVehicle.Data.MaxHealth
                            : 1000f));
                npc.SetFaction(FactionId.Voids);
                npc.MarkSpaceNpc();
                npc.ApplyDarkGlow(WorldId.BlackHole);
                // Completely still: no movement, no firing;
                // destructible, and a destroyed destroyer
                // stops launching until the next visit
                // (Jewel's call, flagged).
                npc.MarkStationaryBlackHoleDestroyer();
                slot.Destroyer = npc;
            }
        }

        private void SpawnFighter(DestroyerSlot slot)
        {
            Vector3 centre = Center;
            Vector3 spawn;
            if (slot == null)
            {
                // Coming out of the black hole: emerge at the
                // centre with a small random offset, nose
                // pointing toward the player's side.
                spawn = centre + new Vector3(
                    Random.Range(-60f, 60f),
                    Random.Range(-30f, 30f),
                    Random.Range(40f, 120f));
            }
            else
            {
                // Launching from a City Destroyer: emerge
                // under its inner rim, clear of the disc,
                // heading in toward the hole / player side.
                Vector3 inward = centre - slot.Position;
                inward.y = 0f;
                inward.Normalize();
                Vector3 side = new Vector3(
                    -inward.z, 0f, inward.x);
                spawn = slot.Position
                    + inward * Random.Range(240f, 320f)
                    + side * Random.Range(-120f, 120f)
                    + new Vector3(0f,
                        Random.Range(-45f, -20f), 0f);
            }
            GameObject go = null;
            try
            {
                go = VehicleBuilder.BuildVehicle(
                    VehicleId.AlienFighterID4, false);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[BlackHoleArea] ID4 fighter "
                    + "build failed (skipped): " + e.Message);
                return;
            }
            if (go == null) return;
            go.name = slot == null
                ? "BlackHoleFighter_ID4"
                : "BlackHoleDestroyerFighter_ID4";
            go.transform.position = spawn;
            GameManager gm = GameManager.Instance;
            Vector3 look = gm != null && gm.PlayerVehicle != null
                ? gm.PlayerVehicle.transform.position
                : ArrivalPosition;
            Vector3 dir = look - spawn;
            dir.y = 0f;
            if (dir.sqrMagnitude > 1f)
            {
                go.transform.rotation = Quaternion.LookRotation(
                    dir.normalized);
            }
            NpcAI npc = go.GetComponent<NpcAI>();
            if (npc == null) npc = go.AddComponent<NpcAI>();
            npc.Setup(spawn, true, false,
                VehicleId.AlienFighterID4,
                NpcAI.HullForNpcVehicle(VehicleId.AlienFighterID4),
                NpcAI.HostileDamageFraction
                    * (gm != null && gm.PlayerVehicle != null
                        && gm.PlayerVehicle.Data != null
                        ? gm.PlayerVehicle.Data.MaxHealth
                        : 1000f));
            npc.SetFaction(FactionId.Voids);
            // Build #516 follow-up (Jesse): purple energy
            // plasma blasts, same as the incursion fighters.
            npc.MarkBlackHoleAlien();
            npc.MarkSpaceNpc();
            npc.ApplyDarkGlow(WorldId.BlackHole);
            npc.StartHostile();
            if (slot == null)
            {
                fighters.Add(npc);
            }
            else
            {
                slot.Fighters.Add(npc);
            }
        }

        private static void EnsureMesh()
        {
            if (s_meshBuilt) return;
            Mesh diskMesh = Resources.Load<Mesh>(
                "BlackHole/BlackHoleDisk");
            Mesh coreMesh = Resources.Load<Mesh>(
                "BlackHole/BlackHoleCore");
            if (diskMesh == null && coreMesh == null)
            {
                Debug.LogError("[BlackHoleArea] Black hole mesh "
                    + "not found at Resources/BlackHole — area "
                    + "builds without it.");
                s_meshBuilt = true;
                return;
            }
            Shader unlit = Shader.Find(
                "Universal Render Pipeline/Unlit");
            if (unlit == null)
            {
                unlit = Shader.Find(
                    "Universal Render Pipeline/Lit");
            }
            GameObject root = new GameObject("TheBlackHole");
            root.transform.position = Center;
            root.transform.localScale = Vector3.one * MeshScale;
            if (diskMesh != null && unlit != null)
            {
                // Accretion disk + photon ring: the supplied
                // emissive texture at full brightness (the
                // model's AccretionDisk_Emissive material).
                GameObject disk = new GameObject("BlackHoleDisk");
                disk.transform.SetParent(root.transform, false);
                disk.AddComponent<MeshFilter>().sharedMesh = diskMesh;
                Material diskMat = new Material(unlit);
                Texture2D tex = Resources.Load<Texture2D>(
                    "BlackHole/BlackHole_tex0");
                if (tex != null)
                {
                    diskMat.SetTexture("_BaseMap", tex);
                }
                diskMat.SetColor("_BaseColor",
                    new Color(1.6f, 1.6f, 1.6f, 1f));
                disk.AddComponent<MeshRenderer>().sharedMaterial
                    = diskMat;
            }
            if (coreMesh != null && unlit != null)
            {
                // Event horizon: pure black, unlit (the model's
                // EventHorizon material).
                GameObject core = new GameObject("BlackHoleCore");
                core.transform.SetParent(root.transform, false);
                core.AddComponent<MeshFilter>().sharedMesh = coreMesh;
                Material coreMat = new Material(unlit);
                coreMat.SetColor("_BaseColor", Color.black);
                core.AddComponent<MeshRenderer>().sharedMaterial
                    = coreMat;
            }
            s_disk = root.transform;
            s_meshBuilt = true;
        }
    }
}
