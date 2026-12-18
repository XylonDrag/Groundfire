// Groundfire — props (DESIGN.md §1). Deterministic scatter (seed 1337):
// ~150 trees (cone + cylinder, LAND ONLY — never below the waterline),
// ~80 rocks (scaled spheres), ~40 signs and crates near roads/towns.
// 2026-11-30 (Jesse): no trees in the ocean — the seabed gets coral
// and kelp instead (~210 branching-coral clusters, ~145 tube-coral
// clusters, ~80 brain corals, ~190 kelp, shelf + trench + station pad).
// Kept off roads, out of town centres, and away from the player spawn.
//
// PERFORMANCE (§13): all props of one material are combined into a single
// mesh (20 draw calls for every prop in the world). Only the rocks get a
// collider; trees have no collider by design (see DEVIATIONS.md).
//
// 2026-11-30 (Jesse): the primitives are replaced by real downloaded
// 3D models (CC0/CC-BY, credited in CreditsUI — see
// ~/workspace/replacements/<model>/MANIFEST.md), staged under
// Resources/Props/. Each part's mesh fills its old primitive's frame
// (cylinder ±0.5, cone base y 0 apex y 1, cube/sphere ±0.5), so the
// scatter matrices are unchanged; cone-frame parts keep their natural
// aspect (canopy ~0.94x the old cone width, pine ~0.76x, grass ~0.48x,
// kelp ~0.52x). The imported meshes MUST be Read/Write enabled —
// PropMeshUtil.Combine uses Mesh.CombineMeshes, which silently drops
// non-readable instances — so every Props .obj.meta carries
// isReadable: 1 in its meshes block; PropModel checks mesh.isReadable
// at runtime and falls back to the primitive if it ever comes back
// unreadable, so a bad import can never empty the world.
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public class PropPlacer : MonoBehaviour
    {
        public const int TreeCount = 150;
        public const int RockCount = 80;
        public const int SignCrateCount = 40;

        // 2026-11-30 (Jesse): ocean-floor coral/kelp — shelf counts per
        // form, plus denser clusters down the trench and around the
        // water-station pad. Branch/tube counts are clusters (one real
        // coral model each); brain/kelp counts are single specimens.
        public const int ShelfBranchCoralCount = 140;
        public const int ShelfTubeCoralCount = 90;
        public const int ShelfBrainCoralCount = 70;
        public const int ShelfKelpCount = 120;
        public const int TrenchBranchCoralCount = 50;
        public const int TrenchTubeCoralCount = 40;
        public const int TrenchKelpCount = 50;
        public const int PadBranchCoralCount = 20;
        public const int PadTubeCoralCount = 15;
        public const int PadBrainCoralCount = 10;
        public const int PadKelpCount = 20;

        // 2026-11-30 (Jesse: new ground regions): per-region
        // vegetation, same primitive/combined-mesh style, no new art.
        // Tree counts are relative to the desert's 150 trees per
        // 2000x2000 m cell: Jungle 2.5x, Forest 1.5x, Winter 1x
        // (snow trees), Savanna sparse trees + grass, Mountains
        // sparse trees on the lower slopes only + boulders graded
        // denser with altitude.
        public const int JungleTreeCount = 375;
        public const int ForestTreeCount = 225;
        public const int WinterTreeCount = 150;
        public const int WinterRockCount = 60;
        public const int MountainTreeCount = 60;
        public const int MountainRockCount = 180;
        public const int SavannaTreeCount = 60;
        public const int SavannaGrassCount = 400;
        // New-side shelf coral: half the south-shelf counts per
        // side, kept inside the 300 m terrain-covered shelf — the
        // north/east/west seabed-extension meshes do not exist yet,
        // so deeper coral would float over open water.
        public const int SideShelfBranchCoralCount = 70;
        public const int SideShelfTubeCoralCount = 45;
        public const int SideShelfBrainCoralCount = 35;
        public const int SideShelfKelpCount = 60;

        // 2026-11-30 (Jesse): real-model loader. Resources.Load is
        // cached by Unity, so repeated loads of one part return the
        // same mesh. A missing or unreadable asset must never break
        // the world — PropModel falls back to the old primitive and
        // logs loudly (CombineMeshes would otherwise silently drop
        // the instances and leave the part invisible).
        private static Mesh PropModel(string part, Mesh fallback)
        {
            Mesh mesh = Resources.Load<Mesh>("Props/" + part + "/" + part);
            if (mesh == null)
            {
                Debug.LogError("[PropPlacer] Model missing: Resources/Props/"
                    + part + "/" + part + " — primitive fallback used.");
                return fallback;
            }
            if (!mesh.isReadable)
            {
                Debug.LogError("[PropPlacer] Model not readable: Resources/Props/"
                    + part + "/" + part + " — the .obj.meta needs isReadable: 1 "
                    + "in its meshes block; primitive fallback used.");
                return fallback;
            }
            return mesh;
        }

        // Textured / double-sided / alpha-cutout prop materials, cached
        // like WorldMaterials.Get (same URP Lit, metallic 0, smoothness
        // 0.5). `texturePath` is a Resources path without extension, or
        // "" for a flat double-sided material (savanna grass).
        private static readonly Dictionary<string, Material> _propMaterials =
            new Dictionary<string, Material>();

        private static Material PropTexturedMat(Color tint, string texturePath,
            bool doubleSided, bool alphaCutout)
        {
            string key = texturePath + "|" + tint.r.ToString("F2") + ","
                + tint.g.ToString("F2") + "," + tint.b.ToString("F2") + "|"
                + doubleSided + "|" + alphaCutout;
            Material mat;
            if (_propMaterials.TryGetValue(key, out mat))
            {
                return mat;
            }
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            mat = new Material(shader);
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.5f);
            if (!string.IsNullOrEmpty(texturePath))
            {
                Texture2D albedo = Resources.Load<Texture2D>(texturePath);
                if (albedo != null)
                {
                    mat.SetTexture("_BaseMap", albedo);
                }
                else
                {
                    Debug.LogWarning("[PropPlacer] Albedo texture not found at Resources/"
                        + texturePath + " — flat colour used.");
                }
            }
            if (doubleSided)
            {
                // URP Lit "Render Face: Both" — the grass blades and
                // kelp ribbons are open geometry, single-sided would
                // make half of them vanish from behind.
                mat.SetFloat("_CullMode", 0f);
                mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            }
            if (alphaCutout)
            {
                // Kelp texture alpha is binary (0/255): hard cutout,
                // no sorting cost, no transparency.
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.SetFloat("_Cutoff", 0.5f);
            }
            _propMaterials[key] = mat;
            return mat;
        }

        private static PropPlacer instance;

        private void Awake()
        {
            instance = this;
            ScatterForWorld(transform, 0f, "");
        }

        // 2026-12-02 (galaxy map, build 17 — Vossk copy): scatters
        // the Vossk props (same seed, same palette). Idempotent;
        // called by VosskWorld.EnsureBuilt on first travel (build
        // 3), never at startup. The scatter itself runs in
        // Terran-local coords (identical layout — same RNG, same
        // road/town checks); only the final matrices are shifted
        // +20,000 m on X by Translate below.
        private static bool s_vosskBuilt;
        public static void EnsureVossk()
        {
            if (s_vosskBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureVossk before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerVossk");
            instance.ScatterForWorld(go.transform, WorldData.WorldOffsetX, "Vossk");
            s_vosskBuilt = true;
        }

        // 2026-12-05 (build #147 — Void homeworld): scatters the
        // Void city props. Idempotent; called by VoidWorld.EnsureBuilt
        // on first travel (build 3), never at startup. A
        // lava-ringed cybernetic city has NO natural props, so this
        // is deliberately NOT ScatterForWorld with a new offset:
        //   INCLUDED — road/town signs + crates (same scatter as
        //     Terran/Vossk, dark metal crates, pink-lit sign boards)
        //     and pink-lit conduit pylons lining every Void road.
        // 2026-12-05 (build #161 — Void homeworld look): pink-lit
        // again (build #173) — was cyan in #161 (see ScatterVoidCity).
        //   OMITTED — trees (desert + all five regions), rocks,
        //     coral / kelp (the lava seabed holds no ocean life),
        //     region vegetation, savanna grass. The town terrace
        //     trees are skipped the same way in TownBuilder.
        private static bool s_voidBuilt;
        public static void EnsureVoid()
        {
            if (s_voidBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureVoid before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerVoid");
            instance.ScatterVoidCity(go.transform, WorldData.VoidOffsetX, "Void");
            s_voidBuilt = true;
        }

        // 2026-12-06 (build #186 — Martian Prime): scatters the
        // Mars props. Idempotent; called by MarsWorld.EnsureBuilt
        // on first travel (build 3), never at startup. A rust
        // desert has NO trees, NO coral / kelp and NO region
        // vegetation — only rocks (the same 80 as Terran, placed
        // on Mars terrain) and road signs / crates, all rust-shifted
        // through ThemeColor's Mars 18-degree hue. Placement runs
        // in Terran-local coords like EnsureVossk (same seed, same
        // checks) but heights are sampled at the Mars world
        // positions, so every rock sits on Mars terrain, not on the
        // Terran height it was laid out over.
        private static bool s_marsBuilt;
        public static void EnsureMars()
        {
            if (s_marsBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureMars before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerMars");
            instance.ScatterMars(go.transform, WorldData.MarsOffsetX, "Mars");
            s_marsBuilt = true;
        }

        // 2026-12-08 (build #257 — Nivelian Home World): scatters
        // the Nivelian props (same seed, same palette, blue-shifted
        // through ThemeColor's 215-degree hue). Idempotent; called
        // by NivelianWorld.EnsureBuilt on first travel, never at
        // startup. The scatter runs in Terran-local coords (same
        // seed, same road/town checks); only the final matrices
        // are shifted +80,000 m on X by Translate below.
        private static bool s_nivelianBuilt;
        public static void EnsureNivelian()
        {
            if (s_nivelianBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureNivelian before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerNivelian");
            instance.ScatterForWorld(go.transform, WorldData.NivelianOffsetX, "Nivelian");
            s_nivelianBuilt = true;
        }

        // 2026-12-08 (build #257 — Midorian Planet): scatters the
        // Midorian props (same seed, yellow-shifted). Same pattern
        // as EnsureNivelian, +100,000 m X.
        private static bool s_midorianBuilt;
        public static void EnsureMidorian()
        {
            if (s_midorianBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureMidorian before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerMidorian");
            instance.ScatterForWorld(go.transform, WorldData.MidorianOffsetX, "Midorian");
            s_midorianBuilt = true;
        }

        // 2026-12-08 (build #257 — Pirate Home World): scatters
        // the Pirate props (same seed, red-shifted). Same pattern
        // as EnsureNivelian, +120,000 m X.
        private static bool s_pirateBuilt;
        public static void EnsurePirate()
        {
            if (s_pirateBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsurePirate before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerPirate");
            instance.ScatterForWorld(go.transform, WorldData.PirateOffsetX, "Pirate");
            s_pirateBuilt = true;
        }

        // 2026-12-08 (build #260): scatters the Octopod props (same
        // seed, teal-shifted through ThemeColor's 188-degree hue). Same pattern as EnsureNivelian,
        // +140,000 m X.
        private static bool s_octopodBuilt;
        public static void EnsureOctopod()
        {
            if (s_octopodBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureOctopod before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerOctopod");
            instance.ScatterForWorld(go.transform, WorldData.OctopodOffsetX, "Octopod");
            s_octopodBuilt = true;
        }

        // 2026-12-08 (build #260): scatters the Grey props (same
        // seed, desaturated through ThemeColor's Grey branch (no hue — grey)). Same pattern as EnsureNivelian,
        // +160,000 m X.
        private static bool s_greyBuilt;
        public static void EnsureGrey()
        {
            if (s_greyBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureGrey before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerGrey");
            instance.ScatterForWorld(go.transform, WorldData.GreyOffsetX, "Grey");
            s_greyBuilt = true;
        }

        // 2026-12-08 (build #260): scatters the Bobolian props (same
        // seed, violet-shifted through ThemeColor's 262-degree hue). Same pattern as EnsureNivelian,
        // +180,000 m X.
        private static bool s_bobolianBuilt;
        public static void EnsureBobolian()
        {
            if (s_bobolianBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureBobolian before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerBobolian");
            instance.ScatterForWorld(go.transform, WorldData.BobolianOffsetX, "Bobolian");
            s_bobolianBuilt = true;
        }

        // 2026-12-08 (build #260): scatters the Ceti props (same
        // seed, orange-shifted through ThemeColor's 30-degree hue). Same pattern as EnsureNivelian,
        // +200,000 m X.
        private static bool s_cetiBuilt;
        public static void EnsureCeti()
        {
            if (s_cetiBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureCeti before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerCeti");
            instance.ScatterForWorld(go.transform, WorldData.CetiOffsetX, "Ceti");
            s_cetiBuilt = true;
        }

        // 2026-12-08 (build #260): scatters the Leonid props (same
        // seed, gold-shifted through ThemeColor's 45-degree hue). Same pattern as EnsureNivelian,
        // +220,000 m X.
        private static bool s_leonidBuilt;
        public static void EnsureLeonid()
        {
            if (s_leonidBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureLeonid before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerLeonid");
            instance.ScatterForWorld(go.transform, WorldData.LeonidOffsetX, "Leonid");
            s_leonidBuilt = true;
        }

        // 2026-12-08 (build #260): scatters the Occular props (same
        // seed, lime-shifted through ThemeColor's 85-degree hue). Same pattern as EnsureNivelian,
        // +240,000 m X.
        private static bool s_occularBuilt;
        public static void EnsureOccular()
        {
            if (s_occularBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureOccular before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerOccular");
            instance.ScatterForWorld(go.transform, WorldData.OccularOffsetX, "Occular");
            s_occularBuilt = true;
        }

        // 2026-12-08 (build #260): scatters the OldOnes props (same
        // seed, magenta-shifted through ThemeColor's 300-degree hue). Same pattern as EnsureNivelian,
        // +260,000 m X.
        private static bool s_oldOnesBuilt;
        public static void EnsureOldOnes()
        {
            if (s_oldOnesBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureOldOnes before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerOldOnes");
            instance.ScatterForWorld(go.transform, WorldData.OldOnesOffsetX, "OldOnes");
            s_oldOnesBuilt = true;
        }

        // 2026-12-08 (build #264 — Kaamo World): the Kaamo
        // props at +280,000 m X — same pattern as
        // EnsureOldOnes. Idempotent; called by
        // KaamoWorld.EnsureBuilt on first travel, never at
        // startup.
        private static bool s_kaamoBuilt;
        public static void EnsureKaamo()
        {
            if (s_kaamoBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureKaamo before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerKaamo");
            instance.ScatterForWorld(go.transform, WorldData.KaamoOffsetX, "Kaamo");
            s_kaamoBuilt = true;
        }

        // 2026-12-08 (build #266 — Water World): coral + kelp
        // ONLY — Water has no land, so the land scatter (trees,
        // rocks, signs, crates, region vegetation) is skipped
        // outright: ScatterForWorld would plant trees and rocks
        // on the phantom Terran-mirror terrain (SampleHeight
        // answers hills above the waterline there), i.e. floating
        // trees over the ocean. The water-appropriate props are
        // the ocean-floor coral/kelp (ScatterCoralZone shelf +
        // trench + side shelves, same counts as Terran): they sit
        // on the flat -30,000 m seabed outside the phantom shore
        // drop-off, and PlaceCoralAt skips any point whose
        // sampled height is at/above the waterline. NO pad-ring
        // coral: the ring clusters around the single Terran pad
        // position, and Water has 19 pads at their own depths,
        // not one pad at -1,000 m. Idempotent; called by
        // WaterWorld.EnsureBuilt on first travel, never at
        // startup. (WaterWorld has no separate props step —
        // the coordinator calls this from its ocean step,
        // alongside OceanBuilder.EnsureWater; see WaterWorld.cs.)
        private static bool s_waterBuilt;
        public static void EnsureWater()
        {
            if (s_waterBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureWater before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerWater");
            instance.ScatterWaterCoral(go.transform, WorldData.WaterOffsetX, "Water");
            s_waterBuilt = true;
        }

        // 2026-12-09 (build #307): the four copy worlds' props —
        // same scatter as their sources (ScatterForWorld routes
        // by WorldForX, so the copy palettes follow ThemeColor).
        private static bool s_vossk2Built;
        public static void EnsureVossk2()
        {
            if (s_vossk2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureVossk2 before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerVossk2");
            instance.ScatterForWorld(go.transform, WorldData.Vossk2OffsetX, "Vossk2");
            s_vossk2Built = true;
        }

        private static bool s_nivelian2Built;
        public static void EnsureNivelian2()
        {
            if (s_nivelian2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureNivelian2 before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerNivelian2");
            instance.ScatterForWorld(go.transform, WorldData.Nivelian2OffsetX, "Nivelian2");
            s_nivelian2Built = true;
        }

        private static bool s_midorian2Built;
        public static void EnsureMidorian2()
        {
            if (s_midorian2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureMidorian2 before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerMidorian2");
            instance.ScatterForWorld(go.transform, WorldData.Midorian2OffsetX, "Midorian2");
            s_midorian2Built = true;
        }

        private static bool s_pirate2Built;
        public static void EnsurePirate2()
        {
            if (s_pirate2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsurePirate2 before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerPirate2");
            instance.ScatterForWorld(go.transform, WorldData.Pirate2OffsetX, "Pirate2");
            s_pirate2Built = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Mercury
        // props — same pattern as EnsureKaamo (ScatterForWorld routes
        // by WorldForX, palette follows ThemeColor). Idempotent;
        // called by MercuryWorld.EnsureBuilt on first travel.
        private static bool s_mercuryBuilt;
        public static void EnsureMercury()
        {
            if (s_mercuryBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureMercury before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerMercury");
            instance.ScatterSolPlanet(go.transform, WorldData.MercuryOffsetX, "Mercury");
            s_mercuryBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Venus
        // props — same pattern as EnsureKaamo (ScatterForWorld routes
        // by WorldForX, palette follows ThemeColor). Idempotent;
        // called by VenusWorld.EnsureBuilt on first travel.
        private static bool s_venusBuilt;
        public static void EnsureVenus()
        {
            if (s_venusBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureVenus before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerVenus");
            instance.ScatterSolPlanet(go.transform, WorldData.VenusOffsetX, "Venus");
            s_venusBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Jupiter
        // props — same pattern as EnsureKaamo (ScatterForWorld routes
        // by WorldForX, palette follows ThemeColor). Idempotent;
        // called by JupiterWorld.EnsureBuilt on first travel.
        private static bool s_jupiterBuilt;
        public static void EnsureJupiter()
        {
            if (s_jupiterBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureJupiter before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerJupiter");
            instance.ScatterSolPlanet(go.transform, WorldData.JupiterOffsetX, "Jupiter");
            s_jupiterBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Saturn
        // props — same pattern as EnsureKaamo (ScatterForWorld routes
        // by WorldForX, palette follows ThemeColor). Idempotent;
        // called by SaturnWorld.EnsureBuilt on first travel.
        private static bool s_saturnBuilt;
        public static void EnsureSaturn()
        {
            if (s_saturnBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureSaturn before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerSaturn");
            instance.ScatterSolPlanet(go.transform, WorldData.SaturnOffsetX, "Saturn");
            s_saturnBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Uranus
        // props — same pattern as EnsureKaamo (ScatterForWorld routes
        // by WorldForX, palette follows ThemeColor). Idempotent;
        // called by UranusWorld.EnsureBuilt on first travel.
        private static bool s_uranusBuilt;
        public static void EnsureUranus()
        {
            if (s_uranusBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureUranus before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerUranus");
            instance.ScatterSolPlanet(go.transform, WorldData.UranusOffsetX, "Uranus");
            s_uranusBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Neptune
        // props — same pattern as EnsureKaamo (ScatterForWorld routes
        // by WorldForX, palette follows ThemeColor). Idempotent;
        // called by NeptuneWorld.EnsureBuilt on first travel.
        private static bool s_neptuneBuilt;
        public static void EnsureNeptune()
        {
            if (s_neptuneBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureNeptune before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerNeptune");
            instance.ScatterSolPlanet(go.transform, WorldData.NeptuneOffsetX, "Neptune");
            s_neptuneBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Pluto
        // props — same pattern as EnsureKaamo (ScatterForWorld routes
        // by WorldForX, palette follows ThemeColor). Idempotent;
        // called by PlutoWorld.EnsureBuilt on first travel.
        private static bool s_plutoBuilt;
        public static void EnsurePluto()
        {
            if (s_plutoBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsurePluto before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerPluto");
            instance.ScatterSolPlanet(go.transform, WorldData.PlutoOffsetX, "Pluto");
            s_plutoBuilt = true;
        }

        // 2026-12-13 (build #383 — Earth separate world): the Earth
        // props — Terran scatter (trees/rocks, ScatterForWorld
        // routes by WorldForX; Earth keeps the Terran palette,
        // NOT ScatterSolPlanet). Idempotent;
        // called by EarthWorld.EnsureBuilt on first travel.
        private static bool s_earthBuilt;
        public static void EnsureEarth()
        {
            if (s_earthBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureEarth before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacerEarth");
            instance.ScatterForWorld(go.transform, WorldData.EarthOffsetX, "Earth");
            s_earthBuilt = true;
        }

        // 2026-12-15 (build #390 / v382 — Dune system): one Dune
        // planet's props — desert scatter, generic for all 24.
        // ScatterSolPlanet is the generic bare-planet recipe
        // (rocks + road signs/crates + ocean coral/kelp, no
        // trees/grass/region foliage; heights sampled at world
        // coords so props sit on the Dune dune terrain, palette
        // through ThemeColor's accent branch). Idempotent per
        // planet; called by DuneWorlds.EnsureBuilt on first
        // travel, never at startup.
        private static readonly bool[] s_duneBuilt = new bool[WorldData.GenericWorldCount];
        public static void EnsureDune(WorldId world)
        {
            if (!WorldData.IsGenericPlanetWorld(world) || s_duneBuilt[WorldData.GenericIndex(world)])
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[PropPlacer] EnsureDune before the Terran props exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("PropPlacer" + world);
            instance.ScatterSolPlanet(go.transform,
                WorldData.WorldOffsetFor(world), world.ToString());
            s_duneBuilt[WorldData.GenericIndex(world)] = true;
        }

        // Coral + kelp only (see EnsureWater): the shelf/trench/
        // side-shelf zones of ScatterCoral, translated to the
        // Water offset — same lists, same combine calls as the
        // coral section of ScatterForWorld, no land props.
        private void ScatterWaterCoral(Transform parent, float offsetX, string nameSuffix)
        {
            WorldId world = WorldData.WorldForX(offsetX);
            System.Random rng = new System.Random(WorldData.TerrainSeed);
            List<Matrix4x4> coralBranches = new List<Matrix4x4>();
            List<Matrix4x4> coralTubes = new List<Matrix4x4>();
            List<Matrix4x4> coralBrains = new List<Matrix4x4>();
            List<Matrix4x4> kelp = new List<Matrix4x4>();
            ScatterCoralZone(rng, ShelfBranchCoralCount, ShelfTubeCoralCount,
                ShelfBrainCoralCount, ShelfKelpCount, 1f, coralBranches, coralTubes, coralBrains, kelp);
            ScatterCoralZone(rng, TrenchBranchCoralCount, TrenchTubeCoralCount,
                0, TrenchKelpCount, 1f, coralBranches, coralTubes, coralBrains, kelp, true);
            ScatterSideShelfCoral(rng, coralBranches, coralTubes, coralBrains, kelp);
            PropMeshUtil.CreateCombined("CoralBranches" + nameSuffix, parent,
                PropModel("CoralBranch", PropMeshUtil.Cylinder),
                Translate(coralBranches, offsetX), PropTexturedMat(Color.white, "Props/CoralBranch/CoralBranch_tex0", false, false), false);
            PropMeshUtil.CreateCombined("CoralTubes" + nameSuffix, parent,
                PropModel("CoralTube", PropMeshUtil.Cylinder),
                Translate(coralTubes, offsetX), PropTexturedMat(Color.white, "Props/CoralTube/CoralTube_tex0", false, false), false);
            PropMeshUtil.CreateCombined("CoralBrains" + nameSuffix, parent, PropMeshUtil.Sphere,
                Translate(coralBrains, offsetX), WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.62f, 0.52f, 0.30f), world)), false);
            PropMeshUtil.CreateCombined("Kelp" + nameSuffix, parent,
                PropModel("Kelp", PropMeshUtil.Cone),
                Translate(kelp, offsetX), PropTexturedMat(Color.white, "Props/Kelp/Kelp_tex0", true, true), false);
        }

        // 2026-12-13 (build 372 — Sol terrains like real life,
        // Jesse; Earth and Mars excluded): the Sol planets have
        // no wild vegetation — no trees, grass, vines or region
        // foliage (the town terrace trees stay, like Mars: they
        // are cultivated city planting). What scatters instead
        // is the Mars recipe generalised: rocks + road signs /
        // crates, themed through ThemeColor, plus the ocean
        // coral/kelp (the Sol oceans and fishing stay). Heights
        // are sampled at WORLD coords: build 372 gave each
        // planet its own height character (TerrainGenerator.
        // SolHeight), so the old ScatterForWorld local-coord
        // seating would float/sink every prop. Layout checks
        // stay in Terran-local coords, same seed, like
        // ScatterMars. Rock count is doubled (160) — bare
        // planets read through their rocks.
        private void ScatterSolPlanet(Transform parent, float offsetX, string nameSuffix)
        {
            WorldId world = WorldData.WorldForX(offsetX);
            System.Random rng = new System.Random(WorldData.TerrainSeed);
            List<Matrix4x4> rocks = new List<Matrix4x4>();
            List<Matrix4x4> crates = new List<Matrix4x4>();
            List<Matrix4x4> signPosts = new List<Matrix4x4>();
            List<Matrix4x4> signBoards = new List<Matrix4x4>();
            List<Matrix4x4> coralBranches = new List<Matrix4x4>();
            List<Matrix4x4> coralTubes = new List<Matrix4x4>();
            List<Matrix4x4> coralBrains = new List<Matrix4x4>();
            List<Matrix4x4> kelp = new List<Matrix4x4>();

            ScatterSolRocks(rng, rocks, offsetX);
            ScatterSolSignsAndCrates(rng, crates, signPosts, signBoards, offsetX);
            // Build #392 / v384 (Jesse): Arrakis has no ocean —
            // no coral or kelp in its desert ring.
            if (world != WorldId.Arrakis)
            {
                ScatterCoral(rng, coralBranches, coralTubes, coralBrains, kelp);
                ScatterSideShelfCoral(rng, coralBranches, coralTubes, coralBrains, kelp);
            }

            PropMeshUtil.CreateCombined("PropRocks" + nameSuffix, parent,
                PropModel("Rock", PropMeshUtil.Sphere),
                rocks, PropTexturedMat(WorldTheme.ThemeColor(new Color(0.35f, 0.36f, 0.40f), world), "Props/Rock/Rock_tex0", false, false), true);
            PropMeshUtil.CreateCombined("PropCrates" + nameSuffix, parent,
                PropModel("Crate", PropMeshUtil.Cube),
                crates, WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.58f, 0.44f, 0.24f), world)), false);
            PropMeshUtil.CreateCombined("PropSignPosts" + nameSuffix, parent,
                PropModel("SignPost", PropMeshUtil.Cylinder),
                signPosts, WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.49f, 0.33f, 0.16f), world)), false);
            PropMeshUtil.CreateCombined("PropSignBoards" + nameSuffix, parent,
                PropModel("SignBoard", PropMeshUtil.Cube),
                signBoards, WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.69f, 0.50f, 0.30f), world)), false);
            PropMeshUtil.CreateCombined("CoralBranches" + nameSuffix, parent,
                PropModel("CoralBranch", PropMeshUtil.Cylinder),
                Translate(coralBranches, offsetX), PropTexturedMat(Color.white, "Props/CoralBranch/CoralBranch_tex0", false, false), false);
            PropMeshUtil.CreateCombined("CoralTubes" + nameSuffix, parent,
                PropModel("CoralTube", PropMeshUtil.Cylinder),
                Translate(coralTubes, offsetX), PropTexturedMat(Color.white, "Props/CoralTube/CoralTube_tex0", false, false), false);
            PropMeshUtil.CreateCombined("CoralBrains" + nameSuffix, parent, PropMeshUtil.Sphere,
                Translate(coralBrains, offsetX), WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.62f, 0.52f, 0.30f), world)), false);
            PropMeshUtil.CreateCombined("Kelp" + nameSuffix, parent,
                PropModel("Kelp", PropMeshUtil.Cone),
                Translate(kelp, offsetX), PropTexturedMat(Color.white, "Props/Kelp/Kelp_tex0", true, true), false);
        }

        // Build 372: ScatterMarsRocks generalised — same layout
        // checks, heights sampled at the planet's world
        // position (SampleHeight routes by position, so the
        // rock sits on that planet's terrain).
        private void ScatterSolRocks(System.Random rng, List<Matrix4x4> rocks, float offsetX)
        {
            int rockTarget = RockCount * 2;
            int placed = 0;
            int attempts = 0;
            while (placed < rockTarget && attempts < rockTarget * 20)
            {
                attempts++;
                Vector2 p = RandomPoint(rng);
                if (!IsValidSpot(p))
                {
                    continue;
                }
                float worldX = p.x + offsetX;
                float y = TerrainGenerator.SampleHeight(worldX, p.y);
                if (y < OceanBuilder.WaterY)
                {
                    continue;
                }
                float sx = 1f + (float)rng.NextDouble() * 2f;
                float sy = 0.7f + (float)rng.NextDouble() * 0.8f;
                float sz = 1f + (float)rng.NextDouble() * 2f;
                Quaternion rot = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                rocks.Add(Matrix4x4.TRS(
                    new Vector3(worldX, y + sy * 0.3f, p.y), rot, new Vector3(sx, sy, sz)));
                placed++;
            }
            if (placed < rockTarget)
            {
                Debug.LogWarning("[PropPlacer] Only placed " + placed + " of " + rockTarget + " Sol rocks.");
            }
        }

        // Build 372: ScatterMarsSignsAndCrates generalised —
        // same layout, heights at world coords.
        private void ScatterSolSignsAndCrates(System.Random rng, List<Matrix4x4> crates,
            List<Matrix4x4> signPosts, List<Matrix4x4> signBoards, float offsetX)
        {
            int placed = 0;
            int attempts = 0;
            while (placed < SignCrateCount && attempts < SignCrateCount * 20)
            {
                attempts++;
                Vector2 p = RandomPoint(rng);
                float roadDist = RoadBuilder.DistanceToRoad(new Vector3(p.x, 0f, p.y));
                bool nearRoad = roadDist > 6f && roadDist < 40f;
                bool nearTown = NearestTownDistance(p) < 160f;
                if (!nearRoad && !nearTown)
                {
                    continue;
                }
                if (!IsValidSpot(p))
                {
                    continue;
                }
                float worldX = p.x + offsetX;
                float y = TerrainGenerator.SampleHeight(worldX, p.y);
                float yaw = (float)rng.NextDouble() * 360f;
                Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                if (placed % 2 == 0)
                {
                    float s = 1f + (float)rng.NextDouble() * 0.6f;
                    crates.Add(Matrix4x4.TRS(
                        new Vector3(worldX, y + s * 0.5f, p.y), rot, new Vector3(s, s, s)));
                    if (rng.NextDouble() < 0.4)
                    {
                        crates.Add(Matrix4x4.TRS(
                            new Vector3(worldX + 0.4f, y + s * 1.5f, p.y + 0.3f), rot,
                            new Vector3(s * 0.8f, s * 0.8f, s * 0.8f)));
                    }
                }
                else
                {
                    signPosts.Add(Matrix4x4.TRS(
                        new Vector3(worldX, y + 1.1f, p.y), rot, new Vector3(0.25f, 2.2f, 0.25f)));
                    signBoards.Add(Matrix4x4.TRS(
                        new Vector3(worldX, y + 2.5f, p.y), rot, new Vector3(2.4f, 1.2f, 0.15f)));
                }
                placed++;
            }
            if (placed < SignCrateCount)
            {
                Debug.LogWarning("[PropPlacer] Only placed " + placed + " of " + SignCrateCount + " Sol signs/crates.");
            }
        }

        private void ScatterMars(Transform parent, float offsetX, string nameSuffix)
        {
            System.Random rng = new System.Random(WorldData.TerrainSeed);
            List<Matrix4x4> rocks = new List<Matrix4x4>();
            List<Matrix4x4> crates = new List<Matrix4x4>();
            List<Matrix4x4> signPosts = new List<Matrix4x4>();
            List<Matrix4x4> signBoards = new List<Matrix4x4>();

            ScatterMarsRocks(rng, rocks, offsetX);
            ScatterMarsSignsAndCrates(rng, crates, signPosts, signBoards, offsetX);

            // Rust palette via ThemeColor's Mars hue — the same base
            // colours as Terran, shifted to burnt orange.
            PropMeshUtil.CreateCombined("PropRocks" + nameSuffix, parent,
                PropModel("Rock", PropMeshUtil.Sphere),
                rocks, PropTexturedMat(WorldTheme.ThemeColor(new Color(0.35f, 0.36f, 0.40f), WorldId.Mars), "Props/Rock/Rock_tex0", false, false), true);
            PropMeshUtil.CreateCombined("PropCrates" + nameSuffix, parent,
                PropModel("Crate", PropMeshUtil.Cube),
                crates, WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.58f, 0.44f, 0.24f), WorldId.Mars)), false);
            PropMeshUtil.CreateCombined("PropSignPosts" + nameSuffix, parent,
                PropModel("SignPost", PropMeshUtil.Cylinder),
                signPosts, WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.49f, 0.33f, 0.16f), WorldId.Mars)), false);
            PropMeshUtil.CreateCombined("PropSignBoards" + nameSuffix, parent,
                PropModel("SignBoard", PropMeshUtil.Cube),
                signBoards, WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.69f, 0.50f, 0.30f), WorldId.Mars)), false);
        }

        // Mars mirror of ScatterRocks: same layout (same seed, same
        // checks, same counts), but the height under each rock is
        // sampled at its Mars world position, so rocks sit on Mars
        // terrain. Runs after TerrainGenerator.EnsureMars in the
        // MarsWorld step order.
        private void ScatterMarsRocks(System.Random rng, List<Matrix4x4> rocks, float offsetX)
        {
            int placed = 0;
            int attempts = 0;
            while (placed < RockCount && attempts < RockCount * 20)
            {
                attempts++;
                Vector2 p = RandomPoint(rng);
                if (!IsValidSpot(p))
                {
                    continue;
                }
                float worldX = p.x + offsetX;
                // 2026-12-07 (build #243): Mars ground, not the
                // Terran LVL1 grid. SampleHeight returns the baked
                // stunt-terrain heights (up to ~195 m) inside the
                // CD2 rect, so in-rect rocks floated up to ~130 m
                // above the Mars ground. SampleMarsHeight is
                // identical outside the rect, so nothing else moves.
                float y = TerrainGenerator.SampleMarsHeight(worldX, p.y);
                float sx = 1f + (float)rng.NextDouble() * 2f;
                float sy = 0.7f + (float)rng.NextDouble() * 0.8f;
                float sz = 1f + (float)rng.NextDouble() * 2f;
                Quaternion rot = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                rocks.Add(Matrix4x4.TRS(
                    new Vector3(worldX, y + sy * 0.3f, p.y), rot, new Vector3(sx, sy, sz)));
                placed++;
            }
            if (placed < RockCount)
            {
                Debug.LogWarning("[PropPlacer] Only placed " + placed + " of " + RockCount + " Mars rocks.");
            }
        }

        // Mars mirror of ScatterSignsAndCrates: same layout, heights
        // sampled at the Mars world positions. The road-distance
        // check stays in Terran-local coords (the Mars road graph
        // is the Terran graph offset +60,000 m, and DistanceToRoad
        // already checks every world's polylines — a Terran-local
        // point is 60 km from the Mars graph, so the result is
        // identical to Terran's).
        private void ScatterMarsSignsAndCrates(System.Random rng, List<Matrix4x4> crates,
            List<Matrix4x4> signPosts, List<Matrix4x4> signBoards, float offsetX)
        {
            int placed = 0;
            int attempts = 0;
            while (placed < SignCrateCount && attempts < SignCrateCount * 20)
            {
                attempts++;
                Vector2 p = RandomPoint(rng);
                float roadDist = RoadBuilder.DistanceToRoad(new Vector3(p.x, 0f, p.y));
                bool nearRoad = roadDist > 6f && roadDist < 40f;
                bool nearTown = NearestTownDistance(p) < 160f;
                if (!nearRoad && !nearTown)
                {
                    continue;
                }
                if (!IsValidSpot(p))
                {
                    continue;
                }
                float worldX = p.x + offsetX;
                // 2026-12-07 (build #243): Mars ground, not the
                // Terran LVL1 grid (same cause as ScatterMarsRocks
                // above — in-rect signs/crates floated up to
                // ~148 m; a few sat buried where LVL1 ran below
                // the Mars ground). Identical outside the rect.
                float y = TerrainGenerator.SampleMarsHeight(worldX, p.y);
                float yaw = (float)rng.NextDouble() * 360f;
                Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                if (placed % 2 == 0)
                {
                    float s = 1f + (float)rng.NextDouble() * 0.6f;
                    crates.Add(Matrix4x4.TRS(
                        new Vector3(worldX, y + s * 0.5f, p.y), rot, new Vector3(s, s, s)));
                    if (rng.NextDouble() < 0.4)
                    {
                        crates.Add(Matrix4x4.TRS(
                            new Vector3(worldX + 0.4f, y + s * 1.5f, p.y + 0.3f), rot,
                            new Vector3(s * 0.8f, s * 0.8f, s * 0.8f)));
                    }
                }
                else
                {
                    signPosts.Add(Matrix4x4.TRS(
                        new Vector3(worldX, y + 1.1f, p.y), rot, new Vector3(0.25f, 2.2f, 0.25f)));
                    signBoards.Add(Matrix4x4.TRS(
                        new Vector3(worldX, y + 2.5f, p.y), rot, new Vector3(2.4f, 1.2f, 0.15f)));
                }
                placed++;
            }
            if (placed < SignCrateCount)
            {
                Debug.LogWarning("[PropPlacer] Only placed " + placed + " of " + SignCrateCount + " Mars signs/crates.");
            }
        }

        // Conduit-pylon spacing along the Void roads (one pylon per
        // step, alternating sides — ~100 pylons over the whole road
        // graph, one combined mesh, no colliders).
        public const float VoidPylonSpacingM = 150f;

        private void ScatterVoidCity(Transform parent, float offsetX, string nameSuffix)
        {
            System.Random rng = new System.Random(WorldData.TerrainSeed);
            List<Matrix4x4> crates = new List<Matrix4x4>();
            List<Matrix4x4> signPosts = new List<Matrix4x4>();
            List<Matrix4x4> signBoards = new List<Matrix4x4>();
            List<Matrix4x4> pylons = new List<Matrix4x4>();
            List<Matrix4x4> pylonGlow = new List<Matrix4x4>();

            // Signs + crates near roads / towns — the same scatter
            // as Terran/Vossk, run in Terran-local coords (same RNG,
            // same road/town checks) and shifted +40,000 m on X by
            // Translate below, like EnsureVossk.
            ScatterSignsAndCrates(rng, crates, signPosts, signBoards);
            // Pylons are placed in Void world coords already (the
            // Void road polylines carry the +40,000 m X), so they
            // are NOT translated below.
            ScatterVoidPylons(pylons, pylonGlow);

            // Dark gunmetal crates, dark sign posts, pink-lit sign
            // boards — the cybernetic-city palette, not wood.
            // 2026-12-05 (build #161 — Void homeworld look): pink
            // now (build #173) — was cyan in #161, like the
            // image's circuits (was VoidPinkAccent before #161).
            PropMeshUtil.CreateCombined("PropCrates" + nameSuffix, parent,
                PropModel("Crate", PropMeshUtil.Cube),
                Translate(crates, offsetX), WorldMaterials.Get(new Color(0.15f, 0.17f, 0.21f)), false);
            PropMeshUtil.CreateCombined("PropSignPosts" + nameSuffix, parent,
                PropModel("SignPost", PropMeshUtil.Cylinder),
                Translate(signPosts, offsetX), WorldMaterials.Get(new Color(0.20f, 0.18f, 0.24f)), false);
            PropMeshUtil.CreateCombined("PropSignBoards" + nameSuffix, parent,
                PropModel("SignBoard", PropMeshUtil.Cube),
                Translate(signBoards, offsetX), WorldMaterials.GetEmissive(WorldTheme.VoidPinkGlow), false);
            PropMeshUtil.CreateCombined("PropPylons" + nameSuffix, parent,
                PropModel("SignPost", PropMeshUtil.Cylinder),
                pylons, WorldMaterials.Get(new Color(0.20f, 0.18f, 0.24f)), false);
            PropMeshUtil.CreateCombined("PropPylonGlow" + nameSuffix, parent, PropMeshUtil.Cube,
                pylonGlow, WorldMaterials.GetEmissive(WorldTheme.VoidPinkGlow), false);
        }

        // Pink-lit conduit pylons lining the Void roads: 12 m dark
        // posts with a pink glow cap, one per VoidPylonSpacingM
        // along every road polyline, alternating sides 6.5 m off
        // the centreline (outside the 8 m road + glow strips).
        // Skipped near town centres (the towns have their own
        // lamps) and near the Void player spawn. Land-gated (the
        // roads stay on land; the lava shore is the guard).
        private void ScatterVoidPylons(List<Matrix4x4> pylons, List<Matrix4x4> pylonGlow)
        {
            TownId[] towns = WorldData.GroundTownsFor(WorldId.Void);
            Vector2 spawn = new Vector2(WorldData.PlayerSpawn.x + WorldData.VoidOffsetX,
                WorldData.PlayerSpawn.z);
            Vector2[][] polylines = RoadBuilder.AllRoadPolylinesFor(WorldId.Void);
            foreach (Vector2[] poly in polylines)
            {
                for (int i = 0; i < poly.Length - 1; i++)
                {
                    Vector2 a = poly[i];
                    Vector2 b = poly[i + 1];
                    float len = Vector2.Distance(a, b);
                    int steps = Mathf.Max(1, Mathf.RoundToInt(len / VoidPylonSpacingM));
                    Vector2 dir = (b - a).normalized;
                    Vector2 perp = new Vector2(-dir.y, dir.x);
                    for (int s = 0; s < steps; s++)
                    {
                        Vector2 p = Vector2.Lerp(a, b, (s + 0.5f) / steps);
                        float side = (s % 2 == 0) ? 6.5f : -6.5f;
                        Vector2 q = p + perp * side;
                        bool nearTown = false;
                        foreach (TownId town in towns)
                        {
                            Vector3 tp = WorldData.TownPos(town);
                            if (Vector2.Distance(q, new Vector2(tp.x, tp.z)) < 40f)
                            {
                                nearTown = true;
                                break;
                            }
                        }
                        if (nearTown || Vector2.Distance(q, spawn) < 30f)
                        {
                            continue;
                        }
                        float y = TerrainGenerator.SampleHeight(q.x, q.y);
                        if (y < OceanBuilder.WaterY)
                        {
                            continue;
                        }
                        pylons.Add(Matrix4x4.TRS(
                            new Vector3(q.x, y + 6f, q.y), Quaternion.identity,
                            new Vector3(0.6f, 12f, 0.6f)));
                        pylonGlow.Add(Matrix4x4.TRS(
                            new Vector3(q.x, y + 12.3f, q.y), Quaternion.identity,
                            new Vector3(1.4f, 0.6f, 1.4f)));
                    }
                }
            }
        }

        // Shifts a scatter list into the Vossk world — the scatter
        // runs in Terran-local coords, and only the final matrices
        // move (m03 is the matrix's world X). Exact: no
        // decomposition, so rotation / scale survive untouched.
        private static List<Matrix4x4> Translate(List<Matrix4x4> matrices, float offsetX)
        {
            if (offsetX == 0f)
            {
                return matrices;
            }
            List<Matrix4x4> result = new List<Matrix4x4>(matrices.Count);
            foreach (Matrix4x4 m in matrices)
            {
                Matrix4x4 t = m;
                t.m03 += offsetX;
                result.Add(t);
            }
            return result;
        }

        private void ScatterForWorld(Transform parent, float offsetX, string nameSuffix)
        {
            // 2026-12-02 (galaxy map, build 21 — Vossk green theme):
            // the Vossk props wear the same models with green-shifted colours.
            // 2026-12-08 (build #257): the old form inferred the
            // world as offsetX==0 ? Terran : Vossk — the same
            // hardcoded binary as OceanBuilder.BuildWater (design
            // §7 trap #2) — every new world's props read green.
            // Route by WorldForX now.
            WorldId world = WorldData.WorldForX(offsetX);
            System.Random rng = new System.Random(WorldData.TerrainSeed);
            List<Matrix4x4> trunks = new List<Matrix4x4>();
            List<Matrix4x4> foliage = new List<Matrix4x4>();
            List<Matrix4x4> rocks = new List<Matrix4x4>();
            List<Matrix4x4> crates = new List<Matrix4x4>();
            List<Matrix4x4> signPosts = new List<Matrix4x4>();
            List<Matrix4x4> signBoards = new List<Matrix4x4>();
            List<Matrix4x4> coralBranches = new List<Matrix4x4>();
            List<Matrix4x4> coralTubes = new List<Matrix4x4>();
            List<Matrix4x4> coralBrains = new List<Matrix4x4>();
            List<Matrix4x4> kelp = new List<Matrix4x4>();
            // 2026-11-30 (Jesse: new ground regions): per-region
            // foliage — broadleaf trunks share the desert trunk list;
            // pine trunks are their own list (winter + mountain);
            // each region's foliage is its own combined mesh so the
            // colours stay distinct.
            List<Matrix4x4> jungleFoliage = new List<Matrix4x4>();
            List<Matrix4x4> forestFoliage = new List<Matrix4x4>();
            List<Matrix4x4> winterFoliage = new List<Matrix4x4>();
            List<Matrix4x4> mountainFoliage = new List<Matrix4x4>();
            List<Matrix4x4> pineTrunks = new List<Matrix4x4>();
            List<Matrix4x4> savannaFoliage = new List<Matrix4x4>();
            List<Matrix4x4> savannaGrass = new List<Matrix4x4>();
            List<Matrix4x4> jungleVines = new List<Matrix4x4>();
            List<Matrix4x4> mountainRocks = new List<Matrix4x4>();
            List<Matrix4x4> winterRocks = new List<Matrix4x4>();

            ScatterTrees(rng, trunks, foliage);
            ScatterRocks(rng, rocks);
            ScatterSignsAndCrates(rng, crates, signPosts, signBoards);
            ScatterCoral(rng, coralBranches, coralTubes, coralBrains, kelp);
            // Region vegetation runs LAST so the shared rng sequence
            // for the desert trees/rocks/signs/coral above is
            // unchanged — the desert scatter is byte-identical.
            ScatterRegionVegetation(rng, trunks, pineTrunks, jungleFoliage, forestFoliage,
                winterFoliage, mountainFoliage, savannaFoliage, savannaGrass, jungleVines,
                mountainRocks, winterRocks);
            ScatterSideShelfCoral(rng, coralBranches, coralTubes, coralBrains, kelp);

            // v5 theme, real models (2026-11-30, Jesse): the
            // primitives are replaced by downloaded models staged
            // under Resources/Props/ — broadleaf tree (desert/jungle/
            // forest/savanna), pine (winter/mountain), rock, grass,
            // crate, sign, branch/tube coral, kelp. Flat region
            // colours are unchanged; trunks are now the models' own
            // bark brown, crates wood brown, sign boards light wood.
            // Brain coral and jungle vines stay procedural (no good
            // model found for either). 20 draw calls total.
            PropMeshUtil.CreateCombined("PropTrunks" + nameSuffix, parent,
                PropModel("TreeTrunk", PropMeshUtil.Cylinder),
                Translate(trunks, offsetX), PropTexturedMat(WorldTheme.ThemeColor(new Color(0.47f, 0.33f, 0.27f), world), "", true, false), false);
            PropMeshUtil.CreateCombined("PropPineTrunks" + nameSuffix, parent,
                PropModel("PineTrunk", PropMeshUtil.Cylinder),
                Translate(pineTrunks, offsetX), PropTexturedMat(WorldTheme.ThemeColor(new Color(0.47f, 0.33f, 0.27f), world), "", true, false), false);
            // Build #383 (flicker round 4 — Jesse v374 Kaamo:
            // dark triangular shards across the desert at every
            // altitude). The shards are these canopies: a 76-tri
            // flat-faceted blob, 3.6-6 m wide, tinted so dark
            // under the Kaamo hue shift that it renders near-black
            // against bright sand, shimmering/popping facet by
            // facet as the camera moves (no MSAA in the project).
            // Same class as the v373 Terran buildings: open /
            // low-poly model shells must not rely on backface
            // culling or a near-black albedo. Foliage (and the
            // pine/rock shells below, which are genuinely open —
            // PineCanopy 504 open edges, Rock 216) now renders
            // double-sided, and the desert canopy tint is lifted
            // so it reads as coloured foliage, not a black shard,
            // in every world's hue. Placement/counts unchanged.
            PropMeshUtil.CreateCombined("PropFoliage" + nameSuffix, parent,
                PropModel("TreeCanopy", PropMeshUtil.Cone),
                Translate(foliage, offsetX), PropTexturedMat(WorldTheme.ThemeColor(new Color(0.22f, 0.74f, 0.66f), world), "", true, false), false);
            // 2026-12-05 (build #122, Jesse): rock tint raised
            // 0.18/0.19/0.23 -> 0.35/0.36/0.40. The old tint x the
            // rock texture's mean (77,88,64)/255 gave ~5% effective
            // albedo — black even in direct light. The mountain
            // rocks already use 0.35/0.35/0.37 with the same
            // texture; this matches that floor and keeps the cool
            // blue-grey character. Crates and all other tints
            // untouched.
            PropMeshUtil.CreateCombined("PropRocks" + nameSuffix, parent,
                PropModel("Rock", PropMeshUtil.Sphere),
                Translate(rocks, offsetX), PropTexturedMat(WorldTheme.ThemeColor(new Color(0.35f, 0.36f, 0.40f), world), "Props/Rock/Rock_tex0", true, false), true);
            PropMeshUtil.CreateCombined("PropCrates" + nameSuffix, parent,
                PropModel("Crate", PropMeshUtil.Cube),
                Translate(crates, offsetX), PropTexturedMat(WorldTheme.ThemeColor(new Color(0.58f, 0.44f, 0.24f), world), "", true, false), false);
            PropMeshUtil.CreateCombined("PropSignPosts" + nameSuffix, parent,
                PropModel("SignPost", PropMeshUtil.Cylinder),
                Translate(signPosts, offsetX), PropTexturedMat(WorldTheme.ThemeColor(new Color(0.49f, 0.33f, 0.16f), world), "", true, false), false);
            PropMeshUtil.CreateCombined("PropSignBoards" + nameSuffix, parent,
                PropModel("SignBoard", PropMeshUtil.Cube),
                Translate(signBoards, offsetX), PropTexturedMat(WorldTheme.ThemeColor(new Color(0.69f, 0.50f, 0.30f), world), "", true, false), false);
            // Ocean floor: branch/tube coral + kelp are real models
            // (one per cluster/specimen); brain coral stays a
            // procedural sphere (no good brain-coral model found).
            PropMeshUtil.CreateCombined("CoralBranches" + nameSuffix, parent,
                PropModel("CoralBranch", PropMeshUtil.Cylinder),
                Translate(coralBranches, offsetX), PropTexturedMat(Color.white, "Props/CoralBranch/CoralBranch_tex0", false, false), false);
            PropMeshUtil.CreateCombined("CoralTubes" + nameSuffix, parent,
                PropModel("CoralTube", PropMeshUtil.Cylinder),
                Translate(coralTubes, offsetX), PropTexturedMat(Color.white, "Props/CoralTube/CoralTube_tex0", false, false), false);
            PropMeshUtil.CreateCombined("CoralBrains" + nameSuffix, parent, PropMeshUtil.Sphere,
                Translate(coralBrains, offsetX), PropTexturedMat(WorldTheme.ThemeColor(new Color(0.62f, 0.52f, 0.30f), world), "", true, false), false);
            PropMeshUtil.CreateCombined("Kelp" + nameSuffix, parent,
                PropModel("Kelp", PropMeshUtil.Cone),
                Translate(kelp, offsetX), PropTexturedMat(Color.white, "Props/Kelp/Kelp_tex0", true, true), false);
            // Region vegetation: broadleaf canopy for jungle/forest/
            // savanna, pine canopy for winter (snow white) and
            // mountains (forest green). Vines stay procedural.
            PropMeshUtil.CreateCombined("JungleFoliage" + nameSuffix, parent,
                PropModel("TreeCanopy", PropMeshUtil.Cone),
                Translate(jungleFoliage, offsetX), PropTexturedMat(WorldTheme.ThemeColor(new Color(0.08f, 0.35f, 0.12f), world), "", true, false), false);
            PropMeshUtil.CreateCombined("ForestFoliage" + nameSuffix, parent,
                PropModel("TreeCanopy", PropMeshUtil.Cone),
                Translate(forestFoliage, offsetX), PropTexturedMat(WorldTheme.ThemeColor(new Color(0.16f, 0.30f, 0.12f), world), "", true, false), false);
            PropMeshUtil.CreateCombined("WinterFoliage" + nameSuffix, parent,
                PropModel("PineCanopy", PropMeshUtil.Cone),
                Translate(winterFoliage, offsetX), PropTexturedMat(WorldTheme.ThemeColor(new Color(0.85f, 0.90f, 0.95f), world), "", true, false), false);
            PropMeshUtil.CreateCombined("MountainFoliage" + nameSuffix, parent,
                PropModel("PineCanopy", PropMeshUtil.Cone),
                Translate(mountainFoliage, offsetX), PropTexturedMat(WorldTheme.ThemeColor(new Color(0.16f, 0.30f, 0.12f), world), "", true, false), false);
            PropMeshUtil.CreateCombined("SavannaFoliage" + nameSuffix, parent,
                PropModel("TreeCanopy", PropMeshUtil.Cone),
                Translate(savannaFoliage, offsetX), PropTexturedMat(WorldTheme.ThemeColor(new Color(0.35f, 0.32f, 0.14f), world), "", true, false), false);
            PropMeshUtil.CreateCombined("SavannaGrass" + nameSuffix, parent,
                PropModel("Grass", PropMeshUtil.Cone),
                Translate(savannaGrass, offsetX), PropTexturedMat(WorldTheme.ThemeColor(new Color(0.45f, 0.38f, 0.16f), world), "", true, false), false);
            PropMeshUtil.CreateCombined("JungleVines" + nameSuffix, parent, PropMeshUtil.Cylinder,
                Translate(jungleVines, offsetX), PropTexturedMat(WorldTheme.ThemeColor(new Color(0.12f, 0.35f, 0.14f), world), "", true, false), false);
            // Mountain boulders have no colliders (unlike the 80
            // desert rocks): they sit off-road at altitude, and
            // ~180 extra rock colliders are not worth the cost.
            PropMeshUtil.CreateCombined("MountainRocks" + nameSuffix, parent,
                PropModel("Rock", PropMeshUtil.Sphere),
                Translate(mountainRocks, offsetX), PropTexturedMat(WorldTheme.ThemeColor(new Color(0.35f, 0.35f, 0.37f), world), "Props/Rock/Rock_tex0", true, false), false);
            PropMeshUtil.CreateCombined("WinterRocks" + nameSuffix, parent,
                PropModel("Rock", PropMeshUtil.Sphere),
                Translate(winterRocks, offsetX), PropTexturedMat(WorldTheme.ThemeColor(new Color(0.75f, 0.78f, 0.82f), world), "Props/Rock/Rock_tex0", true, false), false);
        }

        private void ScatterTrees(System.Random rng, List<Matrix4x4> trunks, List<Matrix4x4> foliage)
        {
            int placed = 0;
            int attempts = 0;
            while (placed < TreeCount && attempts < TreeCount * 20)
            {
                attempts++;
                Vector2 p = RandomPoint(rng);
                if (!IsValidSpot(p))
                {
                    continue;
                }
                float y = TerrainGenerator.SampleHeight(p.x, p.y);
                // 2026-11-30 (Jesse): no trees in the ocean — the scatter
                // covers the whole map including the seabed, so skip any
                // spot below the waterline. Land trees are untouched; the
                // loop retries until 150 land trees are placed.
                if (y < OceanBuilder.WaterY)
                {
                    continue;
                }
                float trunkH = 2f + (float)rng.NextDouble() * 1.5f;
                float foliageR = 1.8f + (float)rng.NextDouble() * 1.2f;
                float foliageH = 5f + (float)rng.NextDouble() * 3f;
                float yaw = (float)rng.NextDouble() * 360f;
                Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                trunks.Add(Matrix4x4.TRS(
                    new Vector3(p.x, y + trunkH * 0.5f, p.y), rot, new Vector3(0.7f, trunkH, 0.7f)));
                foliage.Add(Matrix4x4.TRS(
                    new Vector3(p.x, y + trunkH - 0.5f, p.y), rot,
                    new Vector3(foliageR * 2f, foliageH, foliageR * 2f)));
                placed++;
            }
            if (placed < TreeCount)
            {
                Debug.LogWarning("[PropPlacer] Only placed " + placed + " of " + TreeCount + " trees.");
            }
        }

        // 2026-11-30 (Jesse: new ground regions): per-region
        // vegetation, same primitive/combined-mesh style as the
        // desert scatter. Every loop is gated on land (y > WaterY)
        // and stays inside its region rect — no towns or roads exist
        // outside the desert, so no town/road checks are needed
        // here. Region rects match WorldData.RegionAt.
        private void ScatterRegionVegetation(System.Random rng, List<Matrix4x4> trunks,
            List<Matrix4x4> pineTrunks,
            List<Matrix4x4> jungleFoliage, List<Matrix4x4> forestFoliage,
            List<Matrix4x4> winterFoliage, List<Matrix4x4> mountainFoliage,
            List<Matrix4x4> savannaFoliage,
            List<Matrix4x4> savannaGrass, List<Matrix4x4> jungleVines,
            List<Matrix4x4> mountainRocks, List<Matrix4x4> winterRocks)
        {
            // Jungle (x -1000..1000, z 1000..3000): dense trees,
            // 2.5x desert density, taller/broader than desert trees,
            // with 1-2 hanging vines under each canopy.
            int placed = 0;
            int attempts = 0;
            while (placed < JungleTreeCount && attempts < JungleTreeCount * 20)
            {
                attempts++;
                float treeX;
                float treeZ;
                float canopyY;
                float canopyR;
                if (!PlaceRegionTree(rng, -1000f, 1000f, 1000f, 3000f, trunks, jungleFoliage,
                    3f, 5.5f, 2.2f, 3.6f, 6f, 9f,
                    out treeX, out treeZ, out canopyY, out canopyR))
                {
                    continue;
                }
                int vines = 1 + rng.Next(2);
                for (int i = 0; i < vines; i++)
                {
                    float len = 2f + (float)rng.NextDouble() * 1.5f;
                    float a = (float)rng.NextDouble() * 360f;
                    float rr = (float)rng.NextDouble() * canopyR * 0.7f;
                    float vx = treeX + Mathf.Cos(a * Mathf.Deg2Rad) * rr;
                    float vz = treeZ + Mathf.Sin(a * Mathf.Deg2Rad) * rr;
                    // The vine hangs from inside the canopy: its top
                    // sits ~2 m above the foliage base.
                    jungleVines.Add(Matrix4x4.TRS(
                        new Vector3(vx, canopyY + 2f - len * 0.5f, vz),
                        Quaternion.Euler(0f, a, 0f), new Vector3(0.12f, len, 0.12f)));
                }
                placed++;
            }
            if (placed < JungleTreeCount)
            {
                Debug.LogWarning("[PropPlacer] Only placed " + placed + " of " + JungleTreeCount + " jungle trees.");
            }
            // Forest (x -3000..-1000, z -1000..1000): 1.5x desert density.
            ScatterRegionTrees(rng, ForestTreeCount, -3000f, -1000f, -1000f, 1000f,
                trunks, forestFoliage, 2f, 3.5f, 1.8f, 3f, 5f, 8f, "forest");
            // Winter (x -3000..-1000, z 1000..3000): snow pines at
            // desert density + snow-dusted rocks.
            ScatterRegionTrees(rng, WinterTreeCount, -3000f, -1000f, 1000f, 3000f,
                pineTrunks, winterFoliage, 2f, 3.5f, 1.8f, 3f, 5f, 8f, "winter");
            ScatterRegionRocks(rng, WinterRockCount, -3000f, -1000f, 1000f, 3000f,
                winterRocks, 1f, 3f, 0.7f, 1.5f, "winter");
            // Mountains (x 1000..3000, z 1000..3000): sparse tall
            // narrow pines on the lower slopes only (y < 60 m) +
            // grey boulders, denser with altitude.
            ScatterRegionTrees(rng, MountainTreeCount, 1000f, 3000f, 1000f, 3000f,
                pineTrunks, mountainFoliage, 2f, 3f, 1.5f, 2.5f, 6f, 9f, "mountain", 60f);
            ScatterMountainRocks(rng, mountainRocks);
            // Savanna (x 1000..3000, z -1000..1000): sparse trees +
            // tall dry grass tufts.
            ScatterRegionTrees(rng, SavannaTreeCount, 1000f, 3000f, -1000f, 1000f,
                trunks, savannaFoliage, 3f, 4.5f, 1.5f, 2.2f, 4f, 6f, "savanna");
            ScatterSavannaGrass(rng, savannaGrass);
        }

        // One region-tree loop: `count` trees in the rect, desert
        // tree math, land-gated. `maxHeight` caps placement by
        // altitude (mountains: lower slopes only); pass
        // float.MaxValue for no cap.
        private void ScatterRegionTrees(System.Random rng, int count,
            float xMin, float xMax, float zMin, float zMax,
            List<Matrix4x4> trunks, List<Matrix4x4> foliage,
            float trunkHMin, float trunkHMax, float foliageRMin, float foliageRMax,
            float foliageHMin, float foliageHMax, string label, float maxHeight = float.MaxValue)
        {
            int placed = 0;
            int attempts = 0;
            while (placed < count && attempts < count * 20)
            {
                attempts++;
                float treeX;
                float treeZ;
                float canopyY;
                float canopyR;
                if (!PlaceRegionTree(rng, xMin, xMax, zMin, zMax, trunks, foliage,
                    trunkHMin, trunkHMax, foliageRMin, foliageRMax,
                    foliageHMin, foliageHMax,
                    out treeX, out treeZ, out canopyY, out canopyR, maxHeight))
                {
                    continue;
                }
                placed++;
            }
            if (placed < count)
            {
                Debug.LogWarning("[PropPlacer] Only placed " + placed + " of " + count + " " + label + " trees.");
            }
        }

        // Places one region tree at a uniform random point in the
        // rect; returns false (no matrices added) when the spot is
        // below the waterline or above maxHeight. On success, the
        // tree position, foliage-base height and foliage radius are
        // returned (for vines).
        private bool PlaceRegionTree(System.Random rng,
            float xMin, float xMax, float zMin, float zMax,
            List<Matrix4x4> trunks, List<Matrix4x4> foliage,
            float trunkHMin, float trunkHMax, float foliageRMin, float foliageRMax,
            float foliageHMin, float foliageHMax,
            out float treeX, out float treeZ, out float canopyY, out float canopyR,
            float maxHeight = float.MaxValue)
        {
            treeX = 0f;
            treeZ = 0f;
            canopyY = 0f;
            canopyR = 0f;
            float x = xMin + (float)rng.NextDouble() * (xMax - xMin);
            float z = zMin + (float)rng.NextDouble() * (zMax - zMin);
            float y = TerrainGenerator.SampleHeight(x, z);
            if (y < OceanBuilder.WaterY || y > maxHeight)
            {
                return false;
            }
            float trunkH = trunkHMin + (float)rng.NextDouble() * (trunkHMax - trunkHMin);
            float foliageR = foliageRMin + (float)rng.NextDouble() * (foliageRMax - foliageRMin);
            float foliageH = foliageHMin + (float)rng.NextDouble() * (foliageHMax - foliageHMin);
            float yaw = (float)rng.NextDouble() * 360f;
            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
            trunks.Add(Matrix4x4.TRS(
                new Vector3(x, y + trunkH * 0.5f, z), rot, new Vector3(0.7f, trunkH, 0.7f)));
            foliage.Add(Matrix4x4.TRS(
                new Vector3(x, y + trunkH - 0.5f, z), rot,
                new Vector3(foliageR * 2f, foliageH, foliageR * 2f)));
            treeX = x;
            treeZ = z;
            canopyY = y + trunkH - 0.5f;
            canopyR = foliageR;
            return true;
        }

        // Region rocks: squashed spheres, land-gated, no colliders.
        private void ScatterRegionRocks(System.Random rng, int count,
            float xMin, float xMax, float zMin, float zMax,
            List<Matrix4x4> rocks, float sMin, float sMax,
            float syMin, float syMax, string label)
        {
            int placed = 0;
            int attempts = 0;
            while (placed < count && attempts < count * 20)
            {
                attempts++;
                float x = xMin + (float)rng.NextDouble() * (xMax - xMin);
                float z = zMin + (float)rng.NextDouble() * (zMax - zMin);
                float y = TerrainGenerator.SampleHeight(x, z);
                if (y < OceanBuilder.WaterY)
                {
                    continue;
                }
                float sx = sMin + (float)rng.NextDouble() * (sMax - sMin);
                float sy = syMin + (float)rng.NextDouble() * (syMax - syMin);
                float sz = sMin + (float)rng.NextDouble() * (sMax - sMin);
                Quaternion rot = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                rocks.Add(Matrix4x4.TRS(
                    new Vector3(x, y + sy * 0.3f, z), rot, new Vector3(sx, sy, sz)));
                placed++;
            }
            if (placed < count)
            {
                Debug.LogWarning("[PropPlacer] Only placed " + placed + " of " + count + " " + label + " rocks.");
            }
        }

        // Mountain boulders: bigger than desert rocks, acceptance
        // rises with altitude (15% at the valley floors, ~100% on
        // the high ridges) so outcrops cluster up high.
        private void ScatterMountainRocks(System.Random rng, List<Matrix4x4> rocks)
        {
            int placed = 0;
            int attempts = 0;
            while (placed < MountainRockCount && attempts < MountainRockCount * 20)
            {
                attempts++;
                float x = 1000f + (float)rng.NextDouble() * 2000f;
                float z = 1000f + (float)rng.NextDouble() * 2000f;
                float y = TerrainGenerator.SampleHeight(x, z);
                if (y < OceanBuilder.WaterY)
                {
                    continue;
                }
                float p = 0.15f + 0.85f * Mathf.Clamp01((y - 20f) / 180f);
                if ((float)rng.NextDouble() > p)
                {
                    continue;
                }
                float sx = 1.5f + (float)rng.NextDouble() * 2.5f;
                float sy = 1f + (float)rng.NextDouble() * 1.5f;
                float sz = 1.5f + (float)rng.NextDouble() * 2.5f;
                Quaternion rot = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                rocks.Add(Matrix4x4.TRS(
                    new Vector3(x, y + sy * 0.3f, z), rot, new Vector3(sx, sy, sz)));
                placed++;
            }
            if (placed < MountainRockCount)
            {
                Debug.LogWarning("[PropPlacer] Only placed " + placed + " of " + MountainRockCount + " mountain rocks.");
            }
        }

        // Savanna grass: tall thin dry tufts (thin cones, slight
        // lean), land-gated.
        private void ScatterSavannaGrass(System.Random rng, List<Matrix4x4> grass)
        {
            int placed = 0;
            int attempts = 0;
            while (placed < SavannaGrassCount && attempts < SavannaGrassCount * 20)
            {
                attempts++;
                float x = 1000f + (float)rng.NextDouble() * 2000f;
                float z = -1000f + (float)rng.NextDouble() * 2000f;
                float y = TerrainGenerator.SampleHeight(x, z);
                if (y < OceanBuilder.WaterY)
                {
                    continue;
                }
                float h = 2f + (float)rng.NextDouble() * 1.5f;
                float d = 0.4f + (float)rng.NextDouble() * 0.3f;
                Quaternion rot = Quaternion.Euler(
                    ((float)rng.NextDouble() - 0.5f) * 16f, (float)rng.NextDouble() * 360f,
                    ((float)rng.NextDouble() - 0.5f) * 16f);
                grass.Add(Matrix4x4.TRS(
                    new Vector3(x, y, z), rot, new Vector3(d, h, d)));
                placed++;
            }
            if (placed < SavannaGrassCount)
            {
                Debug.LogWarning("[PropPlacer] Only placed " + placed + " of " + SavannaGrassCount + " savanna grass tufts.");
            }
        }

        // 2026-11-30 (Jesse): the ocean floor gets coral and kelp, not
        // trees. Three zones: the shelf (the 30-70 m band off the
        // south shore, x +-950, z -730..-770 — SampleHeight is ground
        // truth for the seabed-extension mesh too), the trench (down
        // the centreline x -150 to the -30000 m floor, marking the
        // dive route), and a ring around the water-station pad
        // (outside the 20 m pad, so nothing pokes through the deck). The pad ring does NOT sit
        // on the seabed: the station floats at -1000 m (2026-11-30,
        // Jesse), so the ring clusters just under the deck edge at
        // pad depth, growing on the platform — see PlaceCoralAt.
        // Branch/tube coral and kelp are real models (one per cluster
        // / specimen — see PlaceBranchCoral / PlaceTubeCoral /
        // PlaceKelp); brain coral stays procedural (no good model
        // found). Counts are cluster/specimen counts, unchanged.
        private void ScatterCoral(System.Random rng, List<Matrix4x4> branches,
            List<Matrix4x4> tubes, List<Matrix4x4> brains, List<Matrix4x4> kelp)
        {
            ScatterCoralZone(rng, ShelfBranchCoralCount, ShelfTubeCoralCount,
                ShelfBrainCoralCount, ShelfKelpCount, 1f, branches, tubes, brains, kelp);
            ScatterCoralZone(rng, TrenchBranchCoralCount, TrenchTubeCoralCount,
                0, TrenchKelpCount, 1f, branches, tubes, brains, kelp, true);
            ScatterCoralZone(rng, PadBranchCoralCount, PadTubeCoralCount,
                PadBrainCoralCount, PadKelpCount, 1.5f, branches, tubes, brains, kelp, false, true);
        }

        // 2026-11-30 (Jesse: new ground regions): shelf coral on the
        // north/east/west shelves, mirroring the south shelf at half
        // counts. Kept 30-70 m off each shore (on the 75 m shelf —
        // past it the seabed drops to -30000 m, so deeper coral
        // would sit in the abyss, invisible in the fog). The south
        // shelf / trench / pad ring above are untouched.
        private void ScatterSideShelfCoral(System.Random rng, List<Matrix4x4> branches,
            List<Matrix4x4> tubes, List<Matrix4x4> brains, List<Matrix4x4> kelp)
        {
            ScatterCoralZone(rng, SideShelfBranchCoralCount, SideShelfTubeCoralCount,
                SideShelfBrainCoralCount, SideShelfKelpCount, 1f, branches, tubes, brains, kelp,
                false, false, 1);
            ScatterCoralZone(rng, SideShelfBranchCoralCount, SideShelfTubeCoralCount,
                SideShelfBrainCoralCount, SideShelfKelpCount, 1f, branches, tubes, brains, kelp,
                false, false, 2);
            ScatterCoralZone(rng, SideShelfBranchCoralCount, SideShelfTubeCoralCount,
                SideShelfBrainCoralCount, SideShelfKelpCount, 1f, branches, tubes, brains, kelp,
                false, false, 3);
        }

        private void ScatterCoralZone(System.Random rng, int branchCount, int tubeCount,
            int brainCount, int kelpCount, float scale, List<Matrix4x4> branches,
            List<Matrix4x4> tubes, List<Matrix4x4> brains, List<Matrix4x4> kelp,
            bool trench = false, bool padRing = false, int side = 0)
        {
            for (int i = 0; i < branchCount; i++)
            {
                Vector2 p = CoralPoint(rng, trench, padRing, side);
                PlaceCoralAt(rng, p, scale, branches, tubes, brains, kelp, 0, padRing);
            }
            for (int i = 0; i < tubeCount; i++)
            {
                Vector2 p = CoralPoint(rng, trench, padRing, side);
                PlaceCoralAt(rng, p, scale, branches, tubes, brains, kelp, 1, padRing);
            }
            for (int i = 0; i < brainCount; i++)
            {
                Vector2 p = CoralPoint(rng, trench, padRing, side);
                PlaceCoralAt(rng, p, scale, branches, tubes, brains, kelp, 2, padRing);
            }
            for (int i = 0; i < kelpCount; i++)
            {
                Vector2 p = CoralPoint(rng, trench, padRing, side);
                PlaceCoralAt(rng, p, scale, branches, tubes, brains, kelp, 3, padRing);
            }
        }

        private void PlaceCoralAt(System.Random rng, Vector2 p, float scale,
            List<Matrix4x4> branches, List<Matrix4x4> tubes, List<Matrix4x4> brains,
            List<Matrix4x4> kelp, int form, bool padRing = false)
        {
            float y;
            if (padRing)
            {
                // The station floats at -1000 m (2026-11-30, Jesse),
                // so the ring cannot sit on the seabed — the trench
                // wall under it is -3100..-29800 m. Cluster just
                // under the deck edge at pad depth, as if growing on
                // the platform's skirt; the ring is 22-40 m off the
                // centreline, outside the 20 m pad, so nothing pokes
                // through the deck.
                y = OceanBuilder.WaterPadY - 2f - (float)rng.NextDouble() * 3f;
            }
            else
            {
                y = TerrainGenerator.SampleHeight(p.x, p.y);
                if (y >= OceanBuilder.WaterY)
                {
                    return;
                }
            }
            Vector3 basePos = new Vector3(p.x, y, p.y);
            switch (form)
            {
                case 0: PlaceBranchCoral(rng, basePos, scale, branches); break;
                case 1: PlaceTubeCoral(rng, basePos, scale, tubes); break;
                case 2: PlaceBrainCoral(rng, basePos, scale, brains); break;
                default: PlaceKelp(rng, basePos, scale, kelp); break;
            }
        }

        private Vector2 CoralPoint(System.Random rng, bool trench, bool padRing, int side = 0)
        {
            if (padRing)
            {
                // Ring around the water-station pad (pad half-size 20 m,
                // centreline x -150, z -930..-970): 22-40 m off the
                // centreline so nothing sits under the deck.
                float sideSign = rng.NextDouble() < 0.5 ? -1f : 1f;
                float x = OceanBuilder.TrenchX + sideSign * (22f + (float)rng.NextDouble() * 18f);
                float z = -930f - (float)rng.NextDouble() * 70f;
                return new Vector2(x, z);
            }
            if (trench)
            {
                // Down the trench: within 30 m of the centreline (the
                // floor is flat inside 20 m) from the mouth to the pad.
                float x = OceanBuilder.TrenchX + ((float)rng.NextDouble() - 0.5f) * 60f;
                float z = -730f - (float)rng.NextDouble() * 270f;
                return new Vector2(x, z);
            }
            if (side == 1)
            {
                // North shelf: 30-70 m out from the north shore
                // (z 3000), on the 75 m shelf.
                float sx = -2950f + (float)rng.NextDouble() * 5900f;
                float sz = 3030f + (float)rng.NextDouble() * 40f;
                return new Vector2(sx, sz);
            }
            if (side == 2)
            {
                // East shelf: 30-70 m out from the east shore (x 3000).
                float sx = 3030f + (float)rng.NextDouble() * 40f;
                float sz = -650f + (float)rng.NextDouble() * 3600f;
                return new Vector2(sx, sz);
            }
            if (side == 3)
            {
                // West shelf: 30-70 m out from the west shore (x -3000).
                float sx = -3070f + (float)rng.NextDouble() * 40f;
                float sz = -650f + (float)rng.NextDouble() * 3600f;
                return new Vector2(sx, sz);
            }
            float southX = (float)(rng.NextDouble() * 1900.0 - 950.0);
            float southZ = -730f - (float)rng.NextDouble() * 40f;
            return new Vector2(southX, southZ);
        }

        // Branching coral: one real coral model per cluster (2026-11-30).
        // The staged CoralBranch mesh fills a basebox frame 0.84 m wide
        // (x), 1.02 m (z), 1 m tall — scale from those extents so a
        // cluster is 1.5-2.5 m wide and 1.5-3 m tall, like the old
        // 3-5 arm clusters.
        private void PlaceBranchCoral(System.Random rng, Vector3 basePos, float scale,
            List<Matrix4x4> branches)
        {
            float w = (1.5f + (float)rng.NextDouble() * 1f) * scale;
            float h = (1.5f + (float)rng.NextDouble() * 1.5f) * scale;
            float yaw = (float)rng.NextDouble() * 360f;
            branches.Add(Matrix4x4.TRS(basePos,
                Quaternion.Euler(0f, yaw, 0f),
                new Vector3(w / 0.84f, h, w / 1.02f)));
        }

        // Tube coral: one real fan per cluster (2026-11-30). The staged
        // CoralTube mesh is a wide low fan — frame 2.48 m wide (x),
        // 2.12 m (z), 1 m tall — so a 1.5-2.5 m wide, 0.6-1.2 m tall
        // cluster needs the scale below.
        private void PlaceTubeCoral(System.Random rng, Vector3 basePos, float scale,
            List<Matrix4x4> tubes)
        {
            float w = (1.5f + (float)rng.NextDouble() * 1f) * scale;
            float h = (0.6f + (float)rng.NextDouble() * 0.6f) * scale;
            float yaw = (float)rng.NextDouble() * 360f;
            tubes.Add(Matrix4x4.TRS(basePos,
                Quaternion.Euler(0f, yaw, 0f),
                new Vector3(w / 2.48f, h, w / 2.12f)));
        }

        // Brain coral: one squashed sphere, half-buried in the seabed.
        private void PlaceBrainCoral(System.Random rng, Vector3 basePos, float scale,
            List<Matrix4x4> brains)
        {
            float r = (0.8f + (float)rng.NextDouble() * 1.2f) * scale;
            float yaw = (float)rng.NextDouble() * 360f;
            brains.Add(Matrix4x4.TRS(
                new Vector3(basePos.x, basePos.y + r * 0.25f, basePos.z),
                Quaternion.Euler(0f, yaw, 0f), new Vector3(r * 2f, r * 0.7f, r * 2f)));
        }

        // Kelp: one real kelp model per specimen (2026-11-30) — the
        // staged mesh fills the cone frame (base y 0, apex y 1) at
        // ~0.52x the old cone's width, so the matrix is unchanged.
        // Slight lean, like the old cones.
        private void PlaceKelp(System.Random rng, Vector3 basePos, float scale,
            List<Matrix4x4> kelp)
        {
            float h = (3f + (float)rng.NextDouble() * 4f) * scale;
            float d = (0.5f + (float)rng.NextDouble() * 0.4f) * scale;
            Quaternion rot = Quaternion.Euler(
                ((float)rng.NextDouble() - 0.5f) * 16f, (float)rng.NextDouble() * 360f,
                ((float)rng.NextDouble() - 0.5f) * 16f);
            kelp.Add(Matrix4x4.TRS(basePos, rot, new Vector3(d, h, d)));
        }

        private void ScatterRocks(System.Random rng, List<Matrix4x4> rocks)
        {
            int placed = 0;
            int attempts = 0;
            while (placed < RockCount && attempts < RockCount * 20)
            {
                attempts++;
                Vector2 p = RandomPoint(rng);
                if (!IsValidSpot(p))
                {
                    continue;
                }
                float y = TerrainGenerator.SampleHeight(p.x, p.y);
                float sx = 1f + (float)rng.NextDouble() * 2f;
                float sy = 0.7f + (float)rng.NextDouble() * 0.8f;
                float sz = 1f + (float)rng.NextDouble() * 2f;
                Quaternion rot = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                rocks.Add(Matrix4x4.TRS(
                    new Vector3(p.x, y + sy * 0.3f, p.y), rot, new Vector3(sx, sy, sz)));
                placed++;
            }
            if (placed < RockCount)
            {
                Debug.LogWarning("[PropPlacer] Only placed " + placed + " of " + RockCount + " rocks.");
            }
        }

        private void ScatterSignsAndCrates(System.Random rng, List<Matrix4x4> crates,
            List<Matrix4x4> signPosts, List<Matrix4x4> signBoards)
        {
            int placed = 0;
            int attempts = 0;
            while (placed < SignCrateCount && attempts < SignCrateCount * 20)
            {
                attempts++;
                Vector2 p = RandomPoint(rng);
                // Signs/crates sit near roads or towns, but never on a road.
                float roadDist = RoadBuilder.DistanceToRoad(new Vector3(p.x, 0f, p.y));
                bool nearRoad = roadDist > 6f && roadDist < 40f;
                bool nearTown = NearestTownDistance(p) < 160f;
                if (!nearRoad && !nearTown)
                {
                    continue;
                }
                if (!IsValidSpot(p))
                {
                    continue;
                }
                float y = TerrainGenerator.SampleHeight(p.x, p.y);
                float yaw = (float)rng.NextDouble() * 360f;
                Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                if (placed % 2 == 0)
                {
                    // Crate: a box on the ground, sometimes stacked.
                    float s = 1f + (float)rng.NextDouble() * 0.6f;
                    crates.Add(Matrix4x4.TRS(
                        new Vector3(p.x, y + s * 0.5f, p.y), rot, new Vector3(s, s, s)));
                    if (rng.NextDouble() < 0.4)
                    {
                        crates.Add(Matrix4x4.TRS(
                            new Vector3(p.x + 0.4f, y + s * 1.5f, p.y + 0.3f), rot,
                            new Vector3(s * 0.8f, s * 0.8f, s * 0.8f)));
                    }
                }
                else
                {
                    // Sign: post + board.
                    signPosts.Add(Matrix4x4.TRS(
                        new Vector3(p.x, y + 1.1f, p.y), rot, new Vector3(0.25f, 2.2f, 0.25f)));
                    signBoards.Add(Matrix4x4.TRS(
                        new Vector3(p.x, y + 2.5f, p.y), rot, new Vector3(2.4f, 1.2f, 0.15f)));
                }
                placed++;
            }
            if (placed < SignCrateCount)
            {
                Debug.LogWarning("[PropPlacer] Only placed " + placed + " of " + SignCrateCount + " signs/crates.");
            }
        }

        private Vector2 RandomPoint(System.Random rng)
        {
            float x = (float)(rng.NextDouble() * 1900.0 - 950.0);
            float z = (float)(rng.NextDouble() * 1900.0 - 950.0);
            return new Vector2(x, z);
        }

        private bool IsValidSpot(Vector2 p)
        {
            if (Mathf.Abs(p.x) > 950f || Mathf.Abs(p.y) > 950f)
            {
                return false;
            }
            if (NearestTownDistance(p) < WorldData.TownFlattenRadius + 5f)
            {
                return false;
            }
            if (RoadBuilder.DistanceToRoad(new Vector3(p.x, 0f, p.y)) < 10f)
            {
                return false;
            }
            if (Vector2.Distance(p, new Vector2(WorldData.PlayerSpawn.x, WorldData.PlayerSpawn.z)) < 30f)
            {
                return false;
            }
            return true;
        }

        private float NearestTownDistance(Vector2 p)
        {
            float dust = Vector2.Distance(p, new Vector2(WorldData.DusthavenPos.x, WorldData.DusthavenPos.z));
            float iron = Vector2.Distance(p, new Vector2(WorldData.IronFlatsPos.x, WorldData.IronFlatsPos.z));
            float rust = Vector2.Distance(p, new Vector2(WorldData.RustportPos.x, WorldData.RustportPos.z));
            return Mathf.Min(dust, Mathf.Min(iron, rust));
        }
    }
}
