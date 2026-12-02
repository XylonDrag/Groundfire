// Groundfire — Vossk homeworld coordinator (galaxy map, builds 17-18).
// The Vossk homeworld is the whole Terran world copied +20,000 m on
// X (WorldData.WorldOffsetX): terrain, ocean, towns, roads, props,
// ocean stations, space, moon, mine and all populations. The copy
// is built LAZILY on first travel — never at startup — behind
// LoadingScreen.Run (build 3 calls EnsureBuilt there). Every builder
// owns its own Vossk copy and is idempotent, so calling this twice
// is safe.
//
// Build order (terrain first — the ocean / towns / roads / props
// sample SampleHeight while building; the samples are the pure
// function, so the order is for readability, not a hard
// dependency):
//   TerrainGenerator  — second terrain (+32 MB TerrainData)
//   OceanBuilder      — water + seabed + bridge + rig + sky pad +
//                       water pad + beacons (own water material)
//   TownBuilder       — the 8 ground towns + hangar exteriors
//   RoadBuilder       — the road graph + driveways
//   PropPlacer        — trees / rocks / coral / region vegetation
//   OceanStations     — the 8 underwater stations
//   SpaceEnvironment  — space station + return gate + moon + planet
//                       + traffic + asteroids + space creatures
//   JumpGateSystem    — the Vossk ground gate + light column
//   MoonStation       — the Vossk moon station + dock environment
//   MoonLander        — the Vossk lander
//   MoonNpcSpawner    — Vossk moon rovers + haulers
//   MineGateway       — the Vossk mine entrance + return ring
//   UndergroundMine   — the Vossk tunnel grid (root +20,000 X)
//   MineStations      — the 3 Vossk mine garages
//   NpcSpawner        — 40 Vossk NPCs (Vossk faction only)
//   CreatureSpawner   — the Vossk ambient population (fish / sharks
//                       / whales / birds / land animals / mine rats)
// NOT built here (builds 5-6): the green theme (build 5),
// Kahdor cross-world (build 6), the day/night cycle, the
// ring-course copy. The galaxy map / MAP button + flown travel
// (build 3) and the inter-world gate (build 4) are built. Missions
// need no builder (boards generate from the town). Markers / DEST /
// AUTO lists read the live world, so they need no build step either.
// The copy is built with the Terran palette duplicated — NO green
// yet.
//
// Jesse's decisions that bind the later builds (recorded here, not
// built here): the Vossk homeworld has ONLY Vossk NPCs, neutral
// until the player destroys one, then they ALL attack (how long
// that hostility lasts / how it resets is still open — the build-18
// implementation resets it when the player leaves the Vossk world;
// that is a PROVISIONAL guess, not Jesse's decision — do not
// present it as one); no story in Vossk (free-roam + mission
// boards); HUD chrome stays gold; the ring course gets copied over
// too; everything the player owns carries over.
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Lazily builds the Vossk copy of the ground world. Build 3
    /// calls EnsureBuilt inside LoadingScreen.Run on first travel;
    /// until then the Vossk world does not exist and no build cost
    /// is paid at startup.
    /// </summary>
    public static class VosskWorld
    {
        private static bool s_built;

        public static bool IsBuilt { get { return s_built; } }

        public static void EnsureBuilt()
        {
            if (s_built)
            {
                return;
            }
            s_built = true;
            TerrainGenerator.EnsureVossk();
            OceanBuilder.EnsureVossk();
            TownBuilder.EnsureVossk();
            RoadBuilder.EnsureVossk();
            PropPlacer.EnsureVossk();
            OceanStations.EnsureVossk();
            // 2026-12-02 (galaxy map, build 18 — Vossk copy):
            // space / moon / mine / populations. OceanFishing's
            // Vossk instance rides inside OceanBuilder.EnsureVossk
            // (see OceanBuilder.BuildVosskWorld).
            SpaceEnvironment.EnsureVossk();
            JumpGateSystem.EnsureVossk();
            MoonStation.EnsureVossk();
            MoonLander.EnsureVossk();
            MoonNpcSpawner.EnsureVossk();
            MineGateway.EnsureVossk();
            UndergroundMine.EnsureVossk();
            MineStations.EnsureVossk();
            NpcSpawner.EnsureVossk();
            CreatureSpawner.EnsureVossk();
            Debug.Log("[VosskWorld] Vossk world built (ground + ocean + towns + space + moon + mine + populations).");
        }
    }
}
