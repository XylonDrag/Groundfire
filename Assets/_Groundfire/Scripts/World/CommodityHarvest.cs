using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Build #474 (Jesse): commodity harvesting in every
    /// environment. Sixty new commodities — 15 sky (145-159),
    /// 15 underwater (160-174, non-fish), 15 ground (175-189),
    /// 15 space (190-204) — grow / gather at nodes in EVERY
    /// world (Jesse's every-world rule), in the matching
    /// environment. A node is only harvested by its matching
    /// harvester equipment (five grouped harvesters per
    /// environment, fitted in that environment's slot set):
    /// stay within the harvester's range and it cuts a
    /// floating crate loose after a few seconds — harvested
    /// FIRST, then any tractor beam (AB-1 Retractor, AB-2
    /// Glue Gun, AB-3 Kingfisher, AB-4 Octopus) draws the
    /// crate in, exactly like an NPC cargo drop, because the
    /// crate IS an NpcCargoDrop. One self-bootstrapping
    /// runtime component (the EquipmentSystems pattern — no
    /// scene edit). Node layout is deterministic per world +
    /// environment, anchored where the player first enters
    /// that environment so nodes are always reachable; a
    /// harvested node regrows after 3 minutes. Counts /
    /// ranges / yields / regrow are Jewel's calls.
    /// Build #482 (Jesse: laggy after the new commodities):
    /// nodes are distance-culled (only the few near the
    /// player draw — the mine alone had 117 nodes x 7
    /// transparent renderers all active), the nearest-node
    /// scan + regrow timers run on a staggered 0.15 s tick
    /// with squared distances, billboards turn only for
    /// visible nodes, puff materials are shared per
    /// commodity (3 puffs, not 5 unique-material ones), and
    /// the fitted-harvester lookup is cached instead of
    /// allocating lists every frame. Behaviour unchanged.
    /// Build #483 (Jesse): spice FIELDS on Arrakis —
    /// twelve broad orange spice patches (the Dune spice
    /// orange) scattered at random places, glowing puffs
    /// over a stained-sand disc, labelled SPICE FIELD.
    /// Harvested with the Spice Harvester Rig like the
    /// blows; after a harvest the field is spent and a
    /// fresh one surfaces at a new random place, so the
    /// fields keep moving around Arrakis. Same distance
    /// culling as every node (perf).
    /// </summary>
    public class CommodityHarvest : MonoBehaviour
    {
        public const float HarvestSeconds = 4f;
        public const float RegrowSeconds = 180f;
        public const float HintRange = 420f;
        // Build #482: draw range for node puffs/labels.
        // Harvest range tops out ~280 m and the hint fires
        // at 420 m, so 1000 m keeps nodes readable on
        // approach while culling most of the 650-2400 m
        // ring; underground the fog ends at 240 m.
        private const float CullRange = 1000f;
        private const float MineCullRange = 340f;
        private const float ScanInterval = 0.15f;

        private static CommodityHarvest instance;

        private class HarvestNode
        {
            public GameObject Root;
            public Transform Billboard;
            public Vector3 Pos;
            public CommodityId Commodity;
            public EquipmentCategory Harvester;
            public string HarvesterName;
            public Color Tint;
            public float Regrow;
            public float Progress;
            public bool Visible;
            public bool IsSpiceField;
            public float SpiceScale = 1f;
            public int SpiceYieldMult = 1;
            public string SpiceSizeName;
        }

        // Per-environment node tables: 15 commodities in
        // harvester groups of three (Jewel's grouping).
        private static readonly CommodityId[] SkyCommodities =
        {
            CommodityId.CloudWater,
            CommodityId.HighAltitudeIceCrystals,
            CommodityId.OzoneCanisters,
            CommodityId.StormChargeCells,
            CommodityId.AuroraGas,
            CommodityId.MeteorDust,
            CommodityId.JetStreamSilk,
            CommodityId.SkyPlankton,
            CommodityId.HighAltitudeHerbs,
            CommodityId.FloatingIslandTimber,
            CommodityId.CloudCoral,
            CommodityId.StormPetrelFeathers,
            CommodityId.Windstone,
            CommodityId.SolarSailCloth,
            CommodityId.RainbowPrismShards,
        };
        private static readonly CommodityId[] UnderCommodities =
        {
            CommodityId.AbyssalPearls,
            CommodityId.CoralShards,
            CommodityId.SeaGrapes,
            CommodityId.KelpFiber,
            CommodityId.BioluminescentGel,
            CommodityId.ReefResin,
            CommodityId.HydrothermalMinerals,
            CommodityId.ManganeseNodules,
            CommodityId.VolcanicGlass,
            CommodityId.SeabedDiamonds,
            CommodityId.TrenchCrystals,
            CommodityId.BrineCrystals,
            CommodityId.SunkenRelics,
            CommodityId.AbyssalOil,
            CommodityId.MethaneHydrate,
        };
        private static readonly CommodityId[] GroundCommodities =
        {
            CommodityId.DesertGlass,
            CommodityId.CactusFruit,
            CommodityId.ClayPigments,
            CommodityId.CanyonCopper,
            CommodityId.MesaClay,
            CommodityId.GraniteBlocks,
            CommodityId.ForestResin,
            CommodityId.WildHoney,
            CommodityId.TimberLogs,
            CommodityId.MountainCrystal,
            CommodityId.ObsidianShards,
            CommodityId.AmberNuggets,
            CommodityId.PrairieGrain,
            CommodityId.AlluvialGold,
            CommodityId.PeatMoss,
        };
        private static readonly CommodityId[] SpaceCommodities =
        {
            CommodityId.AsteroidIce,
            CommodityId.InterstellarIce,
            CommodityId.DarkIce,
            CommodityId.CometGas,
            CommodityId.Helium3,
            CommodityId.SolarWindParticles,
            CommodityId.NebulaDust,
            CommodityId.QuantumFoam,
            CommodityId.CosmicAmber,
            CommodityId.PulsarCrystals,
            CommodityId.ZeroGCrystals,
            CommodityId.NeutronMatter,
            CommodityId.LunarRegolith,
            CommodityId.RadiationCells,
            CommodityId.AntimatterMotes,
        };

        private static readonly EquipmentCategory[] SkyHarvesters =
        {
            EquipmentCategory.SkyHarvestVapor,
            EquipmentCategory.SkyHarvestStorm,
            EquipmentCategory.SkyHarvestFlora,
            EquipmentCategory.SkyHarvestGather,
            EquipmentCategory.SkyHarvestCrystal,
        };
        private static readonly EquipmentCategory[] UnderHarvesters =
        {
            EquipmentCategory.UnderHarvestReef,
            EquipmentCategory.UnderHarvestKelp,
            EquipmentCategory.UnderHarvestDeep,
            EquipmentCategory.UnderHarvestTrench,
            EquipmentCategory.UnderHarvestSalvage,
        };
        private static readonly EquipmentCategory[] GroundHarvesters =
        {
            EquipmentCategory.GroundHarvestDesert,
            EquipmentCategory.GroundHarvestCanyon,
            EquipmentCategory.GroundHarvestForest,
            EquipmentCategory.GroundHarvestMountain,
            EquipmentCategory.GroundHarvestPlains,
        };
        private static readonly EquipmentCategory[] SpaceHarvesters =
        {
            EquipmentCategory.SpaceHarvestIce,
            EquipmentCategory.SpaceHarvestGas,
            EquipmentCategory.SpaceHarvestNebula,
            EquipmentCategory.SpaceHarvestCrystal,
            EquipmentCategory.SpaceHarvestRegolith,
        };

        private static readonly string[] SkyHarvesterNames =
        {
            "Cloud Vapor Scoop", "Storm Charge Collector",
            "Sky Flora Harvester", "Sky Gatherer Rig",
            "Wind Crystal Cutter",
        };
        private static readonly string[] UnderHarvesterNames =
        {
            "Reef Gatherer", "Kelp Harvester",
            "Deep Sea Miner", "Trench Crystal Cutter",
            "Abyssal Salvage Dredge",
        };
        private static readonly string[] GroundHarvesterNames =
        {
            "Desert Gatherer", "Canyon Miner",
            "Forest Harvester", "Mountain Crystal Cutter",
            "Plains Gatherer",
        };
        private static readonly string[] SpaceHarvesterNames =
        {
            "Asteroid Ice Miner", "Comet Gas Collector",
            "Nebula Scoop", "Pulsar Crystal Cutter",
            "Regolith Dredge",
        };

        // Build #475 (Jesse): spice blows on Arrakis and
        // mineral veins in the Terran mine.
        private static readonly CommodityId[] MineCommodities =
        {
            CommodityId.TerranIronOre,
            CommodityId.CopperVeinOre,
            CommodityId.TinVeinOre,
            CommodityId.AnthraciteCoal,
            CommodityId.QuartzCrystals,
            CommodityId.AmethystGeodes,
            CommodityId.EmeraldVeinGems,
            CommodityId.RubyVeinGems,
            CommodityId.SapphireVeinGems,
            CommodityId.PlatinumNuggets,
            CommodityId.PitchblendeOre,
            CommodityId.TerranMithrilOre,
            CommodityId.DiamondVeinGems,
            CommodityId.OpalVeinGems,
            CommodityId.TopazVeinGems,
            CommodityId.JadeVeinStone,
            CommodityId.TurquoiseVeinStone,
            CommodityId.GarnetVeinGems,
            CommodityId.PeridotVeinGems,
            CommodityId.AquamarineVeinGems,
            CommodityId.OnyxVeinStone,
            CommodityId.MoonstoneVeinGems,
            CommodityId.MarbleBlocks,
            CommodityId.SlateSheets,
            CommodityId.BasaltColumns,
            CommodityId.SandstoneBlocks,
            CommodityId.LimestoneBlocks,
            CommodityId.SilverVeinOre,
            CommodityId.LeadVeinOre,
            CommodityId.ZincVeinOre,
            CommodityId.NickelVeinOre,
            CommodityId.FossilShells,
            CommodityId.DinosaurBones,
            CommodityId.PetrifiedWood,
        };
        private static readonly EquipmentCategory[] MineHarvesters =
        {
            EquipmentCategory.GroundMineOre,
            EquipmentCategory.GroundMineGem,
            EquipmentCategory.GroundMinePrecious,
            EquipmentCategory.GroundMineDeep,
            EquipmentCategory.GroundMineGem2,
            EquipmentCategory.GroundMineStone,
            EquipmentCategory.GroundMineOre2,
            EquipmentCategory.GroundMineFossil,
        };
        private static readonly string[] MineHarvesterNames =
        {
            "Terran Ore Drill", "Coal and Quartz Cutter",
            "Gem Vein Extractor", "Deep Vein Mining Rig",
            "Precious Gem Cutter", "Stone Quarry Rig",
            "Metal Vein Drill", "Fossil Excavator",
        };
        // Mineral index -> harvester family index.
        private static int MineFamilyFor(int i)
        {
            if (i < 12) return i / 3;
            if (i < 22) return 4;       // gems
            if (i < 27) return 5;       // stone
            if (i < 31) return 6;       // metal ores
            return 7;                   // fossils
        }

        private readonly List<HarvestNode> nodes =
            new List<HarvestNode>();
        private WorldId nodeWorld;
        private SlotEnvironment nodeEnv;
        private int nodeSpecial;
        private bool nodesBuilt;
        private LineRenderer harvestBeam;
        private float hintTimer;
        private HarvestNode activeNode;
        // Build #482 staggered-scan state.
        private float scanAccum = ScanInterval;
        private HarvestNode cachedNearest;
        private Camera cachedCam;
        private bool nodesShown;
        private EquipmentCategory cachedHarvesterCat;
        private SlotEnvironment cachedHarvesterEnv;
        private EquipmentDef cachedHarvester;
        private float harvesterCacheTimer;
        private static readonly Dictionary<int, Material>
            puffMaterials = new Dictionary<int, Material>();

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("CommodityHarvest");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<CommodityHarvest>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        private static void Toast(string message)
        {
            if (HUD.IsCreated && HUD.Instance != null)
            {
                HUD.Instance.ShowMessage(message, 3.5f);
            }
        }

        private static SlotEnvironment CurrentEnv(
            VehicleController player)
        {
            if (JumpGateSystem.IsInSpace)
            {
                return SlotEnvironment.Space;
            }
            if (player.IsDiving || player.IsOnWaterSurface())
            {
                return SlotEnvironment.Underwater;
            }
            if (player.IsFlying)
            {
                return SlotEnvironment.Sky;
            }
            return SlotEnvironment.Ground;
        }

        private void Update()
        {
            GameManager gm = GameManager.Instance;
            VehicleController player = gm != null
                ? gm.PlayerVehicle : null;
            if (player == null || GarageUI.GarageOpen)
            {
                if (nodesShown)
                {
                    SetNodesVisible(false);
                    nodesShown = false;
                }
                HideBeam();
                activeNode = null;
                return;
            }
            SlotEnvironment env = CurrentEnv(player);
            // Build #475: rebuild when entering/leaving the
            // Terran mine underground (mineral veins) — the
            // Arrakis spice blows ride the world change.
            int special = MineGateway.IsUnderground
                && GameManager.CurrentWorld == WorldId.Terran
                ? 1 : 0;
            if (!nodesBuilt || nodeWorld != GameManager.CurrentWorld
                || nodeEnv != env || nodeSpecial != special)
            {
                nodeSpecial = special;
                BuildNodes(player.transform.position, env);
            }
            if (!nodesShown)
            {
                scanAccum = ScanInterval;
            }
            nodesShown = true;
            TickHarvest(player, env, Time.deltaTime);
        }

        private void SetNodesVisible(bool visible)
        {
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i].Root != null)
                {
                    bool show = visible && nodes[i].Regrow <= 0f;
                    nodes[i].Visible = show;
                    if (nodes[i].Root.activeSelf != show)
                    {
                        nodes[i].Root.SetActive(show);
                    }
                }
            }
        }

        private static void TablesFor(SlotEnvironment env,
            out CommodityId[] commodities,
            out EquipmentCategory[] harvesters,
            out string[] harvesterNames)
        {
            switch (env)
            {
                case SlotEnvironment.Underwater:
                    commodities = UnderCommodities;
                    harvesters = UnderHarvesters;
                    harvesterNames = UnderHarvesterNames;
                    break;
                case SlotEnvironment.Ground:
                    commodities = GroundCommodities;
                    harvesters = GroundHarvesters;
                    harvesterNames = GroundHarvesterNames;
                    break;
                case SlotEnvironment.Space:
                    commodities = SpaceCommodities;
                    harvesters = SpaceHarvesters;
                    harvesterNames = SpaceHarvesterNames;
                    break;
                default:
                    commodities = SkyCommodities;
                    harvesters = SkyHarvesters;
                    harvesterNames = SkyHarvesterNames;
                    break;
            }
        }

        private void BuildNodes(Vector3 anchor,
            SlotEnvironment env)
        {
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i].Root != null)
                {
                    Destroy(nodes[i].Root);
                }
            }
            nodes.Clear();
            cachedNearest = null;
            activeNode = null;
            scanAccum = ScanInterval;
            harvesterCacheTimer = 0f;
            nodeWorld = GameManager.CurrentWorld;
            nodeEnv = env;
            nodesBuilt = true;
            CommodityId[] commodities;
            EquipmentCategory[] harvesters;
            string[] harvesterNames;
            TablesFor(env, out commodities, out harvesters,
                out harvesterNames);
            // Deterministic per world + environment: same
            // layout every visit, anchored around the first
            // position in that environment so the ring is
            // always reachable. One node per commodity.
            System.Random rng = new System.Random(
                (int)nodeWorld * 104729 + (int)env * 7919 + 474);
            float sectorBase = (float)(rng.NextDouble()
                * System.Math.PI * 2.0);
            for (int i = 0; i < commodities.Length; i++)
            {
                float angle = sectorBase
                    + i * (float)(System.Math.PI * 2.0
                        / commodities.Length)
                    + ((float)rng.NextDouble() - 0.5f) * 0.25f;
                float radius = 650f
                    + (float)rng.NextDouble() * 1750f;
                float yOff;
                switch (env)
                {
                    case SlotEnvironment.Sky:
                        yOff = 40f
                            + (float)rng.NextDouble() * 300f;
                        break;
                    case SlotEnvironment.Underwater:
                        yOff = -20f
                            - (float)rng.NextDouble() * 160f;
                        break;
                    case SlotEnvironment.Space:
                        yOff = (float)rng.NextDouble() * 600f
                            - 300f;
                        break;
                    default: // Ground: just above the surface
                        yOff = 6f;
                        break;
                }
                Vector3 pos = anchor + new Vector3(
                    Mathf.Cos(angle) * radius, yOff,
                    Mathf.Sin(angle) * radius);
                if (env == SlotEnvironment.Ground)
                {
                    pos.y = anchor.y + 6f;
                }
                int group = i / 3;
                nodes.Add(BuildNode(commodities[i],
                    harvesters[group], harvesterNames[group],
                    pos, rng));
            }
            // Build #483 (Jesse): spice fields — Arrakis
            // ground only, 24 broad orange fields at
            // RANDOM places across the ENTIRE Arrakis
            // terrain, in four sizes (8 small, 7 medium,
            // 5 large, 4 huge; yield scales with size),
            // harvested with the Spice Harvester Rig, then
            // any tractor beam draws the crate in. A
            // harvested field surfaces again elsewhere.
            if (env == SlotEnvironment.Ground
                && nodeWorld == WorldId.Arrakis)
            {
                int[] tiers = new int[24];
                for (int i = 0; i < 24; i++)
                {
                    tiers[i] = i < 8 ? 0 : i < 15 ? 1
                        : i < 20 ? 2 : 3;
                }
                for (int i = 23; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    int t = tiers[i]; tiers[i] = tiers[j];
                    tiers[j] = t;
                }
                for (int i = 0; i < 24; i++)
                {
                    nodes.Add(BuildNode(
                        CommodityId.SpiceMelange,
                        EquipmentCategory.GroundHarvestSpice,
                        "Spice Harvester Rig",
                        RandomSpicePos(), rng, true,
                        tiers[i]));
                }
            }
            // Build #475 (Jesse): mineral veins — Terran
            // mine underground only, one vein per mineral,
            // closer ring (tunnels), mined with the matching
            // mine equipment, then tractor the crate in.
            if (nodeSpecial == 1
                && env == SlotEnvironment.Ground)
            {
                // Veins sit IN the tunnels (junction walls)
                // spread across the full-map grid on all three
                // levels: 36 veins, one per mineral per level.
                // Junction indices into UndergroundMine
                // LinesX (15) / LinesZ (9), skipping the
                // station junctions (7,1) (5,1) (9,1).
                int vein = 0;
                for (int rep = 0; rep < UndergroundMine.LevelFloors.Length; rep++)
                {
                    for (int i = 0;
                        i < MineCommodities.Length; i++)
                    {
                        int ix = (vein * 4 + 1)
                            % UndergroundMine.LinesX.Length;
                        int iz = (vein * 3 + rep)
                            % UndergroundMine.LinesZ.Length;
                        if (iz == 1 && (ix == 5 || ix == 7
                            || ix == 9))
                        {
                            ix = (ix + 2)
                                % UndergroundMine.LinesX.Length;
                        }
                        Vector3 p = new Vector3(
                            UndergroundMine.LinesX[ix] + 5f,
                            UndergroundMine.LevelFloors[rep]
                                + 6f,
                            UndergroundMine.LinesZ[iz]);
                        int g = MineFamilyFor(i);
                        nodes.Add(BuildNode(MineCommodities[i],
                            MineHarvesters[g],
                            MineHarvesterNames[g], p, rng));
                        vein++;
                    }
                }
            }
        }

        // Dune spice orange.
        private static readonly Color SpiceOrange =
            new Color(1f, 0.42f, 0.05f);
        private static Material[] spicePatchMats;

        // Anywhere on the Arrakis land rect, sitting on
        // the terrain height there.
        private static Vector3 RandomSpicePos()
        {
            float x = Random.Range(
                WorldData.LandMinXFor(WorldId.Arrakis) + 200f,
                WorldData.LandMaxXFor(WorldId.Arrakis) - 200f);
            float z = Random.Range(
                WorldData.LandMinZ + 200f,
                WorldData.LandMaxZ - 200f);
            return new Vector3(x,
                GroundHeight.At(x, z) + 6f, z);
        }

        private static readonly float[] SpiceScales =
            { 0.45f, 0.8f, 1.3f, 2.1f };
        private static readonly int[] SpiceYields =
            { 1, 2, 4, 8 };
        private static readonly string[] SpiceSizeNames =
            { "Small", "Medium", "Large", "Huge" };

        private HarvestNode BuildNode(CommodityId commodity,
            EquipmentCategory harvester, string harvesterName,
            Vector3 pos, System.Random rng,
            bool spiceField = false, int spiceTier = 1)
        {
            // Stable tint from the commodity id; spice
            // fields wear the Dune spice orange.
            int h = (int)commodity * 1103515245 + 12345;
            float hue = ((h & 0x7fffffff) % 360) / 360f;
            Color tint = spiceField ? SpiceOrange
                : Color.HSVToRGB(hue, 0.55f, 1f);
            GameObject root = new GameObject("HarvestNode");
            root.transform.SetParent(transform, false);
            root.transform.position = pos;
            if (spiceField)
            {
                // Stained-sand field: three flattened,
                // irregular orange discs, brightest at the
                // heart, shared materials (perf). Culled
                // with the node root like everything else.
                if (spicePatchMats == null
                    || spicePatchMats[0] == null)
                {
                    spicePatchMats = new Material[3];
                    float[] alphas = { 0.38f, 0.55f, 0.75f };
                    for (int k = 0; k < 3; k++)
                    {
                        Color c = SpiceOrange;
                        c.a = alphas[k];
                        spicePatchMats[k] = JumpGateSystem
                            .MakeTransparentUnlit(c);
                    }
                }
                float fs = SpiceScales[spiceTier];
                float[] radii = { 190f * fs, 125f * fs,
                    70f * fs };
                for (int k = 0; k < 3; k++)
                {
                    GameObject disc = GameObject
                        .CreatePrimitive(PrimitiveType.Cylinder);
                    disc.name = "SpiceFieldPatch";
                    Object.Destroy(
                        disc.GetComponent<Collider>());
                    disc.transform.SetParent(
                        root.transform, false);
                    disc.transform.localPosition = new Vector3(
                        (float)rng.NextDouble() * 30f - 15f,
                        -5.4f + k * 0.35f,
                        (float)rng.NextDouble() * 30f - 15f);
                    disc.transform.localRotation =
                        Quaternion.Euler(0f,
                            (float)rng.NextDouble() * 360f, 0f);
                    float squish = 0.65f
                        + (float)rng.NextDouble() * 0.5f;
                    disc.transform.localScale = new Vector3(
                        radii[k], 0.6f, radii[k] * squish);
                    MeshRenderer dr =
                        disc.GetComponent<MeshRenderer>();
                    dr.sharedMaterial = spicePatchMats[k];
                    dr.shadowCastingMode = UnityEngine
                        .Rendering.ShadowCastingMode.Off;
                    dr.receiveShadows = false;
                }
            }
            // Puffs in the commodity's tint, like the plasma
            // clouds but smaller and brighter — a node should
            // read from a few hundred metres.
            for (int j = 0; j < 3; j++)
            {
                GameObject puff = GameObject.CreatePrimitive(
                    PrimitiveType.Sphere);
                puff.name = "HarvestNodePuff";
                Object.Destroy(puff.GetComponent<Collider>());
                puff.transform.SetParent(root.transform, false);
                float spread = spiceField
                    ? 46f * SpiceScales[spiceTier] : 46f;
                puff.transform.localPosition = new Vector3(
                    (float)rng.NextDouble() * spread
                        - spread * 0.5f,
                    (float)rng.NextDouble() * 22f - 11f,
                    (float)rng.NextDouble() * spread
                        - spread * 0.5f);
                float size = (30f
                    + (float)rng.NextDouble() * 30f)
                    * (spiceField
                        ? 0.7f + SpiceScales[spiceTier] * 0.5f
                        : 1f);
                puff.transform.localScale = Vector3.one * size;
                MeshRenderer puffRenderer =
                    puff.GetComponent<MeshRenderer>();
                // Build #482: one shared material per
                // commodity instead of a unique transparent
                // material per puff (batching + no material
                // leak on every node rebuild).
                Material puffMat;
                if (!puffMaterials.TryGetValue(
                        (int)commodity, out puffMat)
                    || puffMat == null)
                {
                    Color puffColor = tint;
                    puffColor.a = 0.22f;
                    puffMat = JumpGateSystem
                        .MakeTransparentUnlit(puffColor);
                    puffMaterials[(int)commodity] = puffMat;
                }
                puffRenderer.sharedMaterial = puffMat;
                puffRenderer.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                puffRenderer.receiveShadows = false;
            }
            // Billboard icon + label, same pattern as cargo
            // drops: what it is, and which harvester cuts it.
            GameObject bb = new GameObject("HarvestNodeBillboard");
            bb.transform.SetParent(root.transform, false);
            bb.transform.localPosition = new Vector3(0f, 16f, 0f);
            Sprite icon = ItemIcons.ForCommodity(commodity);
            if (icon != null)
            {
                GameObject iconObj =
                    new GameObject("HarvestNodeIcon");
                iconObj.transform.SetParent(bb.transform, false);
                iconObj.transform.localPosition =
                    new Vector3(0f, 7f, 0f);
                SpriteRenderer sr =
                    iconObj.AddComponent<SpriteRenderer>();
                sr.sprite = icon;
                float ih = icon.bounds.size.y;
                float s = ih > 0.001f ? 11f / ih : 1f;
                iconObj.transform.localScale = Vector3.one * s;
            }
            GameObject labelObj =
                new GameObject("HarvestNodeLabel");
            labelObj.transform.SetParent(bb.transform, false);
            labelObj.transform.localRotation =
                Quaternion.Euler(0f, 180f, 0f);
            TextMesh label = labelObj.AddComponent<TextMesh>();
            label.font =
                Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.fontSize = 48;
            label.characterSize = 0.85f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = tint;
            label.text = spiceField
                ? SpiceSizeNames[spiceTier]
                    + " SPICE FIELD\n"
                    + CommodityData.DisplayName(commodity)
                    + "\n" + harvesterName
                : CommodityData.DisplayName(commodity)
                    + "\n" + harvesterName;
            root.SetActive(false);
            return new HarvestNode
            {
                Root = root,
                Billboard = bb.transform,
                Pos = pos,
                Commodity = commodity,
                Harvester = harvester,
                HarvesterName = harvesterName,
                Tint = tint,
                IsSpiceField = spiceField,
                SpiceScale = spiceField
                    ? SpiceScales[spiceTier] : 1f,
                SpiceYieldMult = spiceField
                    ? SpiceYields[spiceTier] : 1,
                SpiceSizeName = spiceField
                    ? SpiceSizeNames[spiceTier] : null,
            };
        }

        /// <summary>The fitted harvester for a family, looked
        /// up in its environment's slot set (where harvesters
        /// fit) so it works even when the active set reads
        /// differently (flying over ocean). Null if unfitted.</summary>
        private EquipmentDef FittedHarvester(
            EquipmentCategory category, SlotEnvironment env,
            float dt)
        {
            // Build #482: cached — fitting only changes in
            // the garage (nodes hidden then), so a 0.5 s
            // refresh is invisible and kills the per-frame
            // list allocations.
            harvesterCacheTimer -= dt;
            if (harvesterCacheTimer > 0f
                && cachedHarvesterCat == category
                && cachedHarvesterEnv == env)
            {
                return cachedHarvester;
            }
            harvesterCacheTimer = 0.5f;
            cachedHarvesterCat = category;
            cachedHarvesterEnv = env;
            string key =
                EquipmentLoadoutStore.KeyForCurrentVehicle();
            List<EquipmentDef> fitted =
                EquipmentLoadoutStore.FittedOfCategory(
                    key, category, env);
            cachedHarvester =
                fitted.Count > 0 ? fitted[0] : null;
            return cachedHarvester;
        }

        private void TickHarvest(VehicleController player,
            SlotEnvironment env, float dt)
        {
            hintTimer -= dt;
            Vector3 shipPos = player.transform.position;
            // Build #482: staggered scan — regrow timers,
            // distance culling and the nearest-node search
            // run ~7x/second, not every frame; squared
            // distances, no sqrt per node.
            scanAccum += dt;
            if (scanAccum >= ScanInterval
                || cachedNearest == null)
            {
                float step = scanAccum;
                scanAccum = 0f;
                if (cachedCam == null)
                {
                    cachedCam = Camera.main;
                }
                float cull = nodeSpecial == 1
                    ? MineCullRange : CullRange;
                float cullSqr = cull * cull;
                HarvestNode best = null;
                float bestSqr = float.MaxValue;
                for (int i = 0; i < nodes.Count; i++)
                {
                    HarvestNode node = nodes[i];
                    if (node.Regrow > 0f)
                    {
                        node.Regrow -= step;
                        node.Progress = 0f;
                        if (node.Visible)
                        {
                            node.Visible = false;
                            node.Root.SetActive(false);
                        }
                        continue;
                    }
                    float dSqr = (shipPos - node.Pos)
                        .sqrMagnitude;
                    bool show = dSqr <= cullSqr;
                    if (node.Visible != show)
                    {
                        node.Visible = show;
                        node.Root.SetActive(show);
                    }
                    if (dSqr < bestSqr)
                    {
                        bestSqr = dSqr;
                        best = node;
                    }
                }
                cachedNearest = best;
            }
            HarvestNode nearest = cachedNearest;
            // Billboards turn every frame, but only the
            // culled-in handful.
            if (cachedCam != null)
            {
                Quaternion camRot =
                    cachedCam.transform.rotation;
                for (int i = 0; i < nodes.Count; i++)
                {
                    if (nodes[i].Visible
                        && nodes[i].Billboard != null)
                    {
                        nodes[i].Billboard.rotation = camRot;
                    }
                }
            }
            float nearestDist = nearest != null
                ? Vector3.Distance(shipPos, nearest.Pos)
                : float.MaxValue;
            if (nearest == null)
            {
                HideBeam();
                activeNode = null;
                return;
            }
            EquipmentDef harvester =
                FittedHarvester(nearest.Harvester, env, dt);
            float range = harvester != null
                ? harvester.EffectValue : 0f;
            // v575 (Jesse): Spice is mined on the
            // ground only — ground mode, not flying or
            // diving, and down at terrain height (a landed
            // vehicle counts; hovering / cliff-top /
            // airborne does not). The rig must still be
            // fitted in the Ground set.
            bool spiceGrounded = !nearest.IsSpiceField
                || (env == SlotEnvironment.Ground
                    && !player.IsFlying
                    && !player.IsDiving
                    && shipPos.y - GroundHeight.At(
                        shipPos.x, shipPos.z) <= 30f);
            if (harvester != null && nearestDist <= range
                && spiceGrounded)
            {
                if (activeNode != nearest)
                {
                    activeNode = nearest;
                    nearest.Progress = 0f;
                    Toast("Harvesting "
                        + CommodityData.DisplayName(
                            nearest.Commodity)
                        + " with the " + harvester.Name + "…");
                }
                ShowBeam(shipPos, nearest.Pos, nearest.Tint);
                nearest.Progress += dt;
                if (nearest.Progress >= HarvestSeconds)
                {
                    nearest.Progress = 0f;
                    nearest.Regrow = nearest.IsSpiceField
                        ? 45f : RegrowSeconds;
                    if (nearest.IsSpiceField)
                    {
                        // Spent field: a fresh one surfaces
                        // at a new random place on Arrakis.
                        nearest.Pos = RandomSpicePos();
                        nearest.Root.transform.position =
                            nearest.Pos;
                        cachedNearest = null;
                    }
                    activeNode = null;
                    HideBeam();
                    int tons = Mathf.Max(1,
                        Mathf.RoundToInt(harvester.EffectValue2))
                        * nearest.SpiceYieldMult;
                    // Harvested first: the crate floats free,
                    // then ANY tractor beam draws it in.
                    NpcCargoDrop.SpawnAt(
                        nearest.Pos + Vector3.down * 6f,
                        new NpcCargoDrop.CargoLoad
                        {
                            Kind = NpcCargoDrop.DropKind.Commodity,
                            Tons = tons,
                            Commodity = nearest.Commodity,
                            Name = CommodityData.DisplayName(
                                nearest.Commodity),
                        });
                    Toast("Harvested " + tons + " t "
                        + CommodityData.DisplayName(
                            nearest.Commodity)
                        + " — tractor beam will draw the crate in.");
                }
                return;
            }
            HideBeam();
            if (activeNode != null)
            {
                activeNode.Progress = 0f;
                activeNode = null;
            }
            if (nearestDist <= HintRange && hintTimer <= 0f)
            {
                hintTimer = 12f;
                if (harvester == null)
                {
                    Toast(CommodityData.DisplayName(
                            nearest.Commodity)
                        + " node — fit a " + nearest.HarvesterName
                        + " (" + SlotEnvironments.Label(env)
                        + " set) to harvest it, then tractor "
                        + "the crate in.");
                }
                else if (!spiceGrounded)
                {
                    Toast("Spice field — get on "
                        + "the ground to harvest it with "
                        + "the Spice Harvester Rig.");
                }
                else
                {
                    Toast(CommodityData.DisplayName(
                            nearest.Commodity)
                        + " node — close to "
                        + Mathf.RoundToInt(range)
                        + " m to harvest with the "
                        + harvester.Name + ".");
                }
            }
        }

        private void ShowBeam(Vector3 from, Vector3 to, Color tint)
        {
            if (harvestBeam == null)
            {
                GameObject go = new GameObject("HarvestBeam");
                go.transform.SetParent(transform, false);
                harvestBeam = go.AddComponent<LineRenderer>();
                harvestBeam.positionCount = 2;
                harvestBeam.useWorldSpace = true;
                harvestBeam.startWidth = 0.35f;
                harvestBeam.endWidth = 1.4f;
                Shader shader = RaiderAI.FindEffectShader();
                if (shader != null)
                {
                    harvestBeam.material = new Material(shader);
                }
            }
            harvestBeam.enabled = true;
            if (harvestBeam.material != null)
            {
                Color c = tint;
                c.a = 1f;
                RaiderAI.SetFlatColor(harvestBeam.material, c);
            }
            harvestBeam.SetPosition(0, from);
            harvestBeam.SetPosition(1, to);
        }

        private void HideBeam()
        {
            if (harvestBeam != null)
            {
                harvestBeam.enabled = false;
            }
        }
    }
}
