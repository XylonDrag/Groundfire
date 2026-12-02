// Groundfire — Vossk homeworld coordinator (galaxy map, build 17).
// The Vossk homeworld is the whole Terran ground world copied
// +20,000 m on X (WorldData.WorldOffsetX): terrain, ocean, towns,
// roads, props and ocean stations. The copy is built LAZILY on
// first travel — never at startup — behind LoadingScreen.Run
// (build 3 calls EnsureBuilt there). Every builder owns its own
// Vossk copy and is idempotent, so calling this twice is safe.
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
// NOT built here (builds 2b and 3-6): space / moon / mine,
// populations / NPCs, missions, markers / DEST / AUTO lists, the
// day/night cycle, the ring-course copy, the galaxy map / MAP
// button, the gate, the green theme (build 5), Kahdor cross-world
// (build 6). The copy is built with the Terran palette duplicated
// — NO green yet.
//
// Jesse's decisions that bind the later builds (recorded here, not
// built here): the Vossk homeworld has ONLY Vossk NPCs, neutral
// until the player destroys one, then they ALL attack (how long
// that hostility lasts / how it resets is still open — do not
// invent it); no story in Vossk (free-roam + mission boards); HUD
// chrome stays gold; the ring course gets copied over too;
// everything the player owns carries over.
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
            Debug.Log("[VosskWorld] Vossk ground world built (terrain + ocean + towns + roads + props + stations).");
        }
    }
}
