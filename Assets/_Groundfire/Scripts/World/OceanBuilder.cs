// Groundfire — ocean, bridge, oil rig, sky station, deep-water station
// (2026-11-29, Jesse: "Add an ocean to the game on the south side and
// have a bridge go over it with a road that leads to an oil rig like
// ocean station which acts as a garage" + sky station ~200 m up +
// underwater station ~1000 m down, all acting as garages).
//
// South is -Z (proven from the world data: Rustport sits at z +600,
// Dusthaven/IronFlats at z -600/-500, and the road loop runs
// Dusthaven -> IronFlats -> Rustport -> Dusthaven).
//
// Layout (all coordinates recorded here — the jump-gate/space agent
// needs the sky station's spot so the gate does not land on it):
//   ShoreZ -700 m: the shoreline. The ocean is everything south of it.
//   WaterY -1 m: the water surface.
//   Bridge approach road: the road loop at (0,-550) south to (0,-680)
//     (a RoadBuilder polyline, so it gets the full road treatment).
//   Bridge deck: (0,-680) -> (0,-830), 6 m wide, deck top +6 m,
//     ramping up from the approach road height at its north end.
//   Oil rig: deck 40 x 40 m centred (0,-850), top +6 m, on legs down
//     to the seabed; derrick on its own platform east of the deck
//     (kept off the deck so the hangar never clips it).
//   Sky station: platform disc radius 18 m centred (0, 200, 0) —
//     above open ground at the world centre, 600 m from the nearest
//     town (Rustport), clear of the ~120 m hero towers and of the
//     town NPC air orbits (12-25 m).
//   Deep-water station: pad 40 x 40 m centred (-150, -1000, -950),
//     a floating platform in the trench shaft (2026-11-30, Jesse:
//     station at 1000 m — like the sky station disc, it has no
//     supports to the ground; the trench floor stays at -30000 m
//     below it). Guide beacons mark the trench route.
//   Trench: centreline x = -150, z -720 -> -950, half-width 45 m,
//     floor from -25 m down to -30000 m (2026-11-30, Jesse: ocean
//     depth 30000 m, Deep's max depth; the trench closes just south of the pad, over
//     z -970..-1010, and the seabed south of there drops to the
//     -30000 m floor (past 150 m out from shore) all the way to
//     the ocean's -6900 edge (build #246).
//   Ocean on all four sides (2026-11-30, Jesse: new ground
//     regions + ocean on all sides; 2026-12-07, build #246,
//     Jesse: "Increase the ocean areas 5 times as large"): the
//     ocean covers the whole rect outside the land rect
//     (x -9200..9200, z -6900..9200), 6200 m out from every
//     shore — four water quads (south, north, west, east), each
//     shore edge tucked 5 m under its beach, and four seabed
//     meshes starting at the terrain edge. The 5x is by area:
//     old ocean 54,800,000 m^2, new 274,040,000 m^2 = 5.0007x.
//     (2026-12-07, build #251: the build #249 dock-ground
//     plateau is reverted — the 2000x2000 m dock footprint is
//     ocean again, so the area is back to 5.0007x.)
//     The playable limits are 20 m inside the ocean rect
//     (x ±9180, z -6880..9180). Mars keeps the old rect
//     (WorldData.MarsOcean*) — no ocean, no expansion there.
//
// How the water works (2026-11-29: Jesse reversed the first brief —
// the ocean is ENTERABLE, the player can dive in it):
//   * The seabed is carved in TerrainGenerator.SampleHeight (pure
//     function): a shore berm (land raised to >= +1.5 m at each
//     shoreline, so the waterline sits outside it everywhere),
//     beach ramp at each shore, gentle seabed (-8 to -25 m),
//     and the trench to -30000 m. The terrain itself had to grow:
//     TerrainHeight 80 -> 30100, HeightOffset 30 -> 30030, so the
//     heightmap can hold -30000 m (normalised (h+30030)/30100).
//     The terrain mesh only covers x -3300..3300, z -1000..3300
//     (300 m of shelf past each shore), so the seabed past that
//     (out to the ocean rect) is four separate meshes built here
//     from the same SampleHeight function (BuildSeabedExtension).
//   * The vehicle dives (VehicleController dive mode): driving into
//     water deep enough to submerge switches from ground-follow to
//     free movement through the water column (same stick-pitch
//     controls as flying, 40% top speed). Driving back up the beach
//     (seabed above the waterline) exits dive mode to ground mode.
//     FLY is disabled while submerged; flying into the water converts
//     to dive mode. Raiders/NPCs use the same controller, so they
//     dive too — but they have no pitch input, so they cruise at
//     their entry depth and chase in 2D (recorded, not a bug).
//   * Underwater look: dense dark-blue fog + dimmed ambient while the
//     camera is below the surface (LateUpdate override — it runs
//     after DayNightCycle's Update, so it wins while submerged and
//     the cycle's values stand again on exit). The water plane is
//     double-sided so it reads as the surface from below.
//   * The water plane is four quads at y -1 (one per side), URP
//     Lit deep blue, low metallic, high smoothness (sun glints for
//     free), with a subtle scrolling noise base map. 4 draw calls,
//     one shared material. Each shore edge sits 5 m out, tucked
//     under its beach slope (the berm keeps the beach there above
//     -1 m — a -650 south edge once showed ponds on land where
//     the raw hills dip below the waterline).
//
// Garages (all three stations use the EXISTING garage path — no
// second garage system):
//   * Each station is a TownId (OilRig / SkyStation / WaterStation,
//     appended to the enum so old saves are unaffected) with a
//     GarageZone trigger on its deck/pad (radius via the GarageZone
//     Radius property). Driving/flying/diving into the zone shows the
//     usual "Tap INTERACT — Enter Hangar" prompt; INTERACT opens the
//     same GarageUI with the same uniform roster and sections
//     (vehicles, repair, upgrades, refuel, missions, mods, trading).
//   * The deck/pad heights are honoured by the vehicle through
//     GroundHeight.At (deck rectangles win over SampleHeight), so a
//     vehicle lands on the sky pad / rig deck / water pad instead of
//     falling through to the terrain/seabed below it.
//   * Hangar: every station uses the SAME sci-fi hangar GLB as the
//     town garages (HangarView) — the hangar is placed at the live
//     vehicle, so the real world shows through its open side. The
//     outside view is therefore the location itself: the rig sees
//     the ocean + bridge, the sky station sees the sky + the world
//     below, the water station sees the trench + marine life (with
//     the underwater fog). Vista life is routed near each station so
//     something is always moving outside the doors (see
//     AmbientCreatures). HangarView tints its fill lights cool blue
//     at the water station (HangarEnvironment.Underwater — see
//     UpdateEnvironment below + HangarView.ApplyEnvironmentLighting).
//
// Costs: ocean plane 4 draw calls (one quad per side, shared
// material) + seabed 4 draw calls; bridge deck + glow + rails ~4;
// rig ~20 (13 real-model instances + deck/legs/platform/neon/
// beacons/flame ball); sky station ~7; water station ~6; underwater
// fog override is 1 LateUpdate with a few property sets; water
// scroll is 1 material offset set per frame. No reflection probes,
// no extra lights (all glow is emissive, registered with the
// day/night glow system where it should brighten at night).
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Ground height for the vehicle, decks included: the deck/pad
    /// rectangles in this file win over TerrainGenerator.SampleHeight,
    /// so a vehicle lands on the bridge deck, the rig deck, the sky
    /// pad or the water pad instead of falling through to the
    /// terrain/seabed below. Everything else is the terrain height.
    /// Used by VehicleController (ground follow, air follow, pitch /
    /// roll sampling, fly altitude) — NOT by terrain generation or
    /// town/road building, which must keep seeing terrain heights.
    /// </summary>
    public static class GroundHeight
    {
        public static float At(float x, float z)
        {
            // 2026-11-30 moon: the moon disc wins over everything
            // — over the moon, the drivable surface is the moon
            // (flat plain + sphere shoulder), not a deck or the
            // ground terrain 8 km away. Outside the disc this
            // branch never fires, so all existing behaviour is
            // untouched.
            float moonY;
            if (SpaceEnvironment.TryMoonHeight(x, z, out moonY))
            {
                return moonY;
            }
            // 2026-12-07 (build #213, Jesse — CD2 meshes off Mars):
            // inside the CD2 rect, a Mars player drives on Mars land,
            // not the CD2 ground. The rect's SampleHeight reads the
            // baked LVL1 grid for every world, so the Mars height
            // comes from the Mars pipeline instead — the analytic
            // surfaces below are gated the same way, so this branch
            // is what a Mars driver, flyer or NPC actually stands on
            // in the rect. A stunt-area player falls through to the
            // ramps/decks/slopes + LVL1 below, exactly as before.
            if (StuntArea.Contains(x, z) && !StuntArea.PlayerInStuntArea())
            {
                return TerrainGenerator.SampleMarsHeight(x, z);
            }
            // 2026-12-02 (build #27 — CD2 stunt area): stunt ramps /
            // decks / slopes win over the flat terrain. Loops are NOT
            // answered here — the loop lock in VehicleController owns
            // them, so a vehicle under a loop stays on the ground.
            float stuntY;
            if (StuntArea.TryStuntHeight(x, z, out stuntY))
            {
                return stuntY;
            }
            float deckY;
            if (OceanBuilder.TryDeckHeight(x, z, out deckY))
            {
                return deckY;
            }
            // 2026-12-07 (build #221): in the stunt area the arena
            // floor is flat at FloorY — the LVL1 terrain in the rect
            // rises to 162 m, so falling through to SampleHeight here
            // would put an invisible mountain under a flying player
            // (the TerrainStunt mesh is hidden while in the area).
            // The non-stunt case already returned SampleMarsHeight
            // at the top, so reaching here means in-stunt.
            if (StuntArea.Contains(x, z))
            {
                return StuntParkLayout.FloorY;
            }
            return TerrainGenerator.SampleHeight(x, z);
        }

        /// <summary>2026-11-30 (Jesse): the ocean blocker — a deck
        /// counts as ground only when the vehicle is at or above
        /// it. The 2D At(x, z) above returns the bridge / rig deck
        /// (+6 m) even for a vehicle flying at water level under
        /// or beside it, so FollowAir's floor sat at deck+2 m and
        /// the pitch block suppressed pitch-down at that floor —
        /// over the deck strip the player could never descend
        /// below +8 m and the dive-entry check (y &lt; WaterY,
        /// seabed &lt; -3 m) could never fire. With the vehicle's y
        /// in the call, a vehicle below a deck falls through to
        /// the seabed / water surface instead, and can dive; a
        /// vehicle on or above the deck still lands on it (the
        /// 0.5 m tolerance covers the ground-follow lerp and the
        /// bridge ramp's per-frame rise). The moon branch is
        /// gated on y &gt;= WaterY (build #246) — below the surface
        /// the caller is in the ocean and the seabed answers
        /// instead. Only VehicleController uses this overload;
        /// every other caller keeps the 2D At(x, z).</summary>
        public static float At(float x, float z, float y)
        {
            // 2026-12-07 (build #246): the moon's (x, z) — Terran
            // (-800, 1200), Vossk (19250, 1200) — now sits INSIDE
            // the expanded ocean (east edge x 9200), where before
            // it was beyond the ocean rect and the player clamp, so
            // no ground/ocean caller could ever stand under it.
            // 2026-12-07 (build #251): the moon moved by
            // Δ = (−9550, +550) with the space layer; it is still
            // inside the expanded ocean.
            // A diver below the moon would otherwise read the moon
            // surface (y ~350) as their dive floor — above the
            // water surface, a degenerate clamp. The moon is only
            // a valid ground when the caller is at or above the
            // water surface; below it the caller is in the ocean
            // and the seabed answers instead. Flyers above the
            // surface still get the moon as their floor (it is a
            // solid rock), and moon drivers (y ~350) are unaffected.
            float moonY;
            if (y >= OceanBuilder.WaterY && SpaceEnvironment.TryMoonHeight(x, z, out moonY))
            {
                return moonY;
            }
            // 2026-12-07 (build #213): see the 2D overload — on
            // Mars the rect is Mars land at Mars heights; a stunt
            // player falls through to the y-aware surfaces below.
            if (StuntArea.Contains(x, z) && !StuntArea.PlayerInStuntArea())
            {
                return TerrainGenerator.SampleMarsHeight(x, z);
            }
            // 2026-12-02 (build #27 — CD2 stunt area): the y-aware
            // stunt surfaces (ramps/decks/slopes). A ramp counts only
            // when the vehicle is at or above it (minus StuntArea's
            // ramp tolerance), so a vehicle on the ground under an
            // elevated ramp stays on the ground instead of snapping up
            // onto it; a deck counts only when at or above it (0.5 m),
            // the same rule as the ocean decks above. Loops are NOT
            // answered here (the loop lock in VehicleController owns them).
            float stuntY;
            if (StuntArea.TryStuntHeight(x, z, y, out stuntY))
            {
                return stuntY;
            }
            float deckY;
            if (OceanBuilder.TryDeckHeightAtY(x, z, y, out deckY))
            {
                return deckY;
            }
            // 2026-12-07 (build #221): see the 2D overload — in
            // the stunt area the floor is flat at FloorY.
            if (StuntArea.Contains(x, z))
            {
                return StuntParkLayout.FloorY;
            }
            return TerrainGenerator.SampleHeight(x, z);
        }
    }

    /// <summary>
    /// Real-model ocean structures (2026-11-30, Jesse: replace the
    /// code-written ocean structures with downloaded 3D models,
    /// credited in CreditsUI.cs). Same pattern as
    /// CreatureSpawner.CreatureModelSpec: the spec carries the
    /// converter manifest's per-material sRGB base colours in
    /// submesh order (== the OBJ group order Unity imports),
    /// metallic capped at 0.35 (no reflection probes — high
    /// metallic reads black) and smoothness floored at 0.5. All
    /// eleven models are 3DAssets.dev, CC0 1.0, AI-generated (see
    /// ~/workspace/replacements/&lt;name&gt;/MANIFEST.md for source
    /// URL, asset id and conversion notes). Glass materials are
    /// rendered opaque — their source alpha 0.44 would need a
    /// transparent pass and the models read fine solid.
    /// </summary>
    public static class StructureModels
    {
        public struct StructureModelSpec
        {
            public string Name;
            public Color[] Colors;     // per-submesh, manifest order
            public float[] Metallic;   // per-submesh, capped 0.35
            public float[] Smoothness; // per-submesh, floored 0.5
            public int EmissiveIndex;  // -1 = none
            public Color Emissive;
        }

        public static StructureModelSpec GetSpec(string name, WorldId world = WorldId.Terran)
        {
            StructureModelSpec s = new StructureModelSpec();
            s.Name = name;
            s.EmissiveIndex = -1;
            s.Emissive = Color.clear;
            switch (name)
            {
                case "DrillFloor": // 3DAssets.dev, Offshore Oil Rig pack, CC0
                    s.Colors = new Color[] {
                        new Color(0.8210f, 0.8323f, 0.8543f), // steel
                        new Color(0.6180f, 0.6500f, 0.6652f), // deck
                        new Color(0.9357f, 0.6180f, 0.2717f), // paint (orange)
                        new Color(0.9593f, 0.8756f, 0.3133f), // yellow
                        new Color(0.9405f, 0.9405f, 0.9261f), // white
                        new Color(0.7354f, 0.8095f, 0.8434f), // glass (opaque)
                    };
                    s.Metallic = new float[] { 0.35f, 0f, 0f, 0f, 0f, 0.20f };
                    s.Smoothness = new float[] { 0.58f, 0.5f, 0.5f, 0.5f, 0.5f, 0.90f };
                    break;
                case "DerrickSection": // 3DAssets.dev, Offshore Oil Rig pack, CC0
                    s.Colors = new Color[] {
                        new Color(0.8210f, 0.8323f, 0.8543f), // steel
                        new Color(0.9357f, 0.6180f, 0.2717f), // paint (orange)
                        new Color(0.6180f, 0.6500f, 0.6652f), // deck
                        new Color(0.9593f, 0.8756f, 0.3133f), // yellow
                    };
                    s.Metallic = new float[] { 0.35f, 0f, 0f, 0f };
                    s.Smoothness = new float[] { 0.58f, 0.5f, 0.5f, 0.5f };
                    break;
                case "CrownBlock": // 3DAssets.dev, Offshore Oil Rig pack, CC0
                    s.Colors = new Color[] {
                        new Color(0.8210f, 0.8323f, 0.8543f), // steel
                        new Color(0.6180f, 0.6500f, 0.6652f), // deck
                        new Color(0.9357f, 0.6180f, 0.2717f), // paint (orange)
                        new Color(0.8323f, 0.3959f, 0.3656f), // red
                        new Color(0.9777f, 0.9777f, 0.9547f), // lit (white)
                    };
                    s.Metallic = new float[] { 0.35f, 0f, 0f, 0f, 0f };
                    s.Smoothness = new float[] { 0.58f, 0.5f, 0.5f, 0.5f, 0.60f };
                    break;
                case "PedestalCrane": // 3DAssets.dev, Offshore Oil Rig pack, CC0
                    s.Colors = new Color[] {
                        new Color(0.8210f, 0.8323f, 0.8543f), // steel
                        new Color(0.9593f, 0.8756f, 0.3133f), // yellow (boom)
                        new Color(0.9405f, 0.9405f, 0.9261f), // white (cab)
                        new Color(0.7354f, 0.8095f, 0.8434f), // glass (opaque)
                        new Color(0.9357f, 0.6180f, 0.2717f), // paint (orange)
                        new Color(0.3811f, 0.3959f, 0.4236f), // dark
                    };
                    s.Metallic = new float[] { 0.35f, 0f, 0f, 0.20f, 0f, 0f };
                    s.Smoothness = new float[] { 0.58f, 0.5f, 0.5f, 0.90f, 0.5f, 0.5f };
                    break;
                case "AccommodationModule": // 3DAssets.dev, Offshore Oil Rig pack, CC0
                    s.Colors = new Color[] {
                        new Color(0.8210f, 0.8323f, 0.8543f), // steel
                        new Color(0.6180f, 0.6500f, 0.6652f), // deck
                        new Color(0.9405f, 0.9405f, 0.9261f), // white
                        new Color(0.7354f, 0.8095f, 0.8434f), // glass (opaque)
                        new Color(0.9357f, 0.6180f, 0.2717f), // paint (orange door)
                        new Color(0.9593f, 0.8756f, 0.3133f), // yellow
                    };
                    s.Metallic = new float[] { 0.35f, 0f, 0f, 0.20f, 0f, 0f };
                    s.Smoothness = new float[] { 0.58f, 0.5f, 0.5f, 0.90f, 0.5f, 0.5f };
                    break;
                case "ModuleRoof": // 3DAssets.dev, Offshore Oil Rig pack, CC0
                    s.Colors = new Color[] {
                        new Color(0.9405f, 0.9405f, 0.9261f), // white
                        new Color(0.6180f, 0.6500f, 0.6652f), // deck
                        new Color(0.8210f, 0.8323f, 0.8543f), // steel
                        new Color(0.9593f, 0.8756f, 0.3133f), // yellow
                    };
                    s.Metallic = new float[] { 0f, 0f, 0.35f, 0f };
                    s.Smoothness = new float[] { 0.5f, 0.5f, 0.58f, 0.5f };
                    break;
                case "FlareBoomSection": // 3DAssets.dev, Offshore Oil Rig pack, CC0
                    s.Colors = new Color[] {
                        new Color(0.8210f, 0.8323f, 0.8543f), // steel
                        new Color(0.8323f, 0.3959f, 0.3656f), // red (pipe)
                        new Color(0.6180f, 0.6500f, 0.6652f), // deck
                    };
                    s.Metallic = new float[] { 0.35f, 0f, 0f };
                    s.Smoothness = new float[] { 0.58f, 0.5f, 0.5f };
                    break;
                case "FlareBoomTip": // 3DAssets.dev, Offshore Oil Rig pack, CC0
                    s.Colors = new Color[] {
                        new Color(0.8210f, 0.8323f, 0.8543f), // steel
                        new Color(0.9593f, 0.8756f, 0.3133f), // yellow
                        new Color(0.6652f, 0.5564f, 0.4731f), // rust
                        new Color(0.9357f, 0.6180f, 0.2717f), // paint (orange)
                    };
                    s.Metallic = new float[] { 0.35f, 0f, 0f, 0f };
                    s.Smoothness = new float[] { 0.58f, 0.5f, 0.5f, 0.5f };
                    break;
                case "DomeHabitat": // 3DAssets.dev, Moon Base Colony pack, CC0
                    s.Colors = new Color[] {
                        new Color(0.9309f, 0.9261f, 0.9013f), // hull (off-white)
                        new Color(0.7354f, 0.7484f, 0.7674f), // panel (grey)
                        new Color(0.6652f, 0.6500f, 0.6262f), // regolith
                        new Color(0.3959f, 0.3959f, 0.4100f), // dark
                        new Color(0.8962f, 0.9013f, 0.9113f), // alloy
                        new Color(0.9453f, 0.7014f, 0.2717f), // accent (amber)
                    };
                    s.Metallic = new float[] { 0.05f, 0.35f, 0f, 0.30f, 0.35f, 0.15f };
                    s.Smoothness = new float[] { 0.5f, 0.55f, 0.5f, 0.5f, 0.70f, 0.5f };
                    break;
                case "RelayMast": // 3DAssets.dev, Moon Base Colony pack, CC0
                    s.Colors = new Color[] {
                        new Color(0.8962f, 0.9013f, 0.9113f), // alloy
                        new Color(0.7354f, 0.7484f, 0.7674f), // panel (grey)
                        new Color(0.6652f, 0.6500f, 0.6262f), // regolith
                        new Color(0.9453f, 0.7014f, 0.2717f), // accent (amber)
                        new Color(0.3959f, 0.3959f, 0.4100f), // dark
                        new Color(0.2934f, 0.3656f, 0.5469f), // solar (blue)
                    };
                    s.Metallic = new float[] { 0.35f, 0.35f, 0f, 0.15f, 0.30f, 0.35f };
                    s.Smoothness = new float[] { 0.70f, 0.55f, 0.5f, 0.5f, 0.5f, 0.78f };
                    break;
                case "CupolaTurret": // 3DAssets.dev, Moon Base Colony pack, CC0
                    s.Colors = new Color[] {
                        new Color(0.6652f, 0.6500f, 0.6262f), // regolith
                        new Color(0.7354f, 0.7484f, 0.7674f), // panel (grey)
                        new Color(0.9309f, 0.9261f, 0.9013f), // hull (off-white)
                        new Color(0.8962f, 0.9013f, 0.9113f), // alloy
                        new Color(0.4100f, 0.4845f, 0.5657f), // glass (dark blue)
                        new Color(0.3959f, 0.3959f, 0.4100f), // dark
                        new Color(0.9453f, 0.7014f, 0.2717f), // accent (amber)
                    };
                    s.Metallic = new float[] { 0f, 0.35f, 0.05f, 0.35f, 0.35f, 0.30f, 0.15f };
                    s.Smoothness = new float[] { 0.5f, 0.55f, 0.5f, 0.70f, 0.93f, 0.5f, 0.5f };
                    // Glass top glows cyan like the old SkyTowerGlass
                    // (pink in the Void world — GetSpec overrides the
                    // emissive for Void, build #173).
                    s.EmissiveIndex = 4;
                    s.Emissive = new Color(0.20f, 0.85f, 1f);
                    break;
                default:
                    Debug.LogError("[StructureModels] Unknown structure model: " + name);
                    break;
            }
            // 2026-12-02 (galaxy map, build 21 — Vossk green theme):
            // the Vossk structures wear the same models with their
            // accent colours hue-shifted to green (orange paint,
            // yellow, red, amber accent, blue solar/glass); the
            // neutrals (steel, deck, white, dark, regolith, alloy)
            // pass through the shift unchanged.
            // 2026-12-09 (build #307): Vossk2 inherits the same
            // hue shift — its station models use the Vossk mesh
            // and colours.
            if ((world == WorldId.Vossk || world == WorldId.Vossk2) && s.Colors != null)
            {
                for (int i = 0; i < s.Colors.Length; i++)
                {
                    s.Colors[i] = WorldTheme.ThemeColor(s.Colors[i], world);
                }
                s.Emissive = WorldTheme.ThemeColor(s.Emissive, world);
            }
            // 2026-12-06 (build #173 — Void cyan to pink): in the
            // Void world the structure emissive glows pink, not
            // cyan. Only the emissive moves — the tower body keeps
            // its dark metal. Only the CupolaTurret spec carries an
            // emissive (EmissiveIndex >= 0), and the Void world's
            // only structure placement is that tower on the Void
            // SkyStation, so this branch is that one glow.
            if (world == WorldId.Void && s.EmissiveIndex >= 0)
            {
                s.Emissive = WorldTheme.VoidPinkGlow;
            }
            return s;
        }

        public static Mesh LoadMesh(string name)
        {
            Mesh mesh = Resources.Load<Mesh>("Structures/" + name + "/" + name);
            if (mesh == null)
            {
                Debug.LogError("[StructureModels] Model mesh not found at Resources/Structures/"
                    + name + "/" + name + " — structure skipped.");
                return null;
            }
            if (!mesh.isReadable)
            {
                // The mesh still renders when assigned directly to
                // a MeshFilter (Place does that — no CombineMeshes),
                // but a non-readable mesh is silently dropped by
                // Mesh.CombineMeshes, so this is a latent trap: log
                // loudly (naming the fix) and keep the model visible
                // rather than skipping it. The staged .obj.meta files
                // all carry isReadable: 1 in their meshes block, so
                // this should never fire — if it does, the meta has
                // regressed.
                Debug.LogError("[StructureModels] Model not readable: Resources/Structures/"
                    + name + "/" + name + " — the .obj.meta needs isReadable: 1 "
                    + "in its meshes block.");
            }
            return mesh;
        }

        /// <summary>
        /// Builds the Material[] for one structure model, in the
        /// manifest's material order (== submesh order). Fresh URP
        /// Lit materials (NOT the WorldMaterials cache — emissive
        /// flags are per-model). If the imported mesh has a
        /// different submesh count than the spec (import surprise),
        /// the array is sized to the mesh and colours repeat from
        /// the start (same rule as the creature loader).
        /// </summary>
        public static Material[] BuildMaterials(StructureModelSpec spec, Mesh mesh)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            if (shader == null)
            {
                Debug.LogError("[StructureModels] No usable shader found for " + spec.Name + ".");
                return new Material[0];
            }
            int count = mesh != null ? mesh.subMeshCount : spec.Colors.Length;
            if (count <= 0)
            {
                count = spec.Colors.Length;
            }
            Material[] mats = new Material[count];
            for (int i = 0; i < count; i++)
            {
                int ci = spec.Colors.Length > 0 ? i % spec.Colors.Length : 0;
                Material mat = new Material(shader);
                mat.SetColor("_BaseColor", spec.Colors[ci]);
                mat.SetFloat("_Metallic", spec.Metallic != null && ci < spec.Metallic.Length
                    ? spec.Metallic[ci] : 0f);
                mat.SetFloat("_Smoothness", spec.Smoothness != null && ci < spec.Smoothness.Length
                    ? spec.Smoothness[ci] : 0.5f);
                if (spec.EmissiveIndex >= 0 && i == spec.EmissiveIndex)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", spec.Emissive);
                }
                mats[i] = mat;
            }
            return mats;
        }

        /// <summary>
        /// Places one structure model under parent at pos (the
        /// model's bbox centre) with a yaw in degrees. Null-safe:
        /// logs and returns null when the mesh is missing, so a
        /// missing model never breaks the build.
        /// </summary>
        public static GameObject Place(Transform parent, string name, string objName,
            Vector3 pos, float yawDeg, WorldId world = WorldId.Terran)
        {
            StructureModelSpec spec = GetSpec(name, world);
            Mesh mesh = LoadMesh(name);
            if (mesh == null)
            {
                return null;
            }
            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = BuildMaterials(spec, mesh);
            return go;
        }
    }

    public class OceanBuilder : MonoBehaviour
    {
        // ------------------------------------------------------------------
        // Layout constants (see the file header for the map).
        // ------------------------------------------------------------------
        public const float ShoreZ = -700f;
        public const float WaterY = -1f;
        // 2026-12-08 (build #266 — Water World): the seabed depth
        // for the all-water world — the Deep depth, flat across the
        // whole ocean rect (design #266 §1). The Terran/Vossk
        // seabed reaches the same floor past the shore drop-off;
        // Water has no shore, so its whole floor sits here.
        // VehicleController's dive floor reads this too (the
        // phantom Terran-mirror terrain must never answer there).
        public const float SeabedDepth = -30000f;
        // 2026-12-04 (build #117, Jesse: "I don't see any animals"):
        // the ocean surface was opaque, so the 100 water creatures
        // (fish/sharks/whales/subs, −3..−170 m) were invisible from
        // the air/surface and only showed while diving. The surface
        // is now transparent at this alpha: 0.5 keeps the water
        // reading as blue ocean from above (half the pixel is the
        // water colour; over deep water the rest is dark seabed) while
        // letting half of each creature's colour through — fish at
        // −3 m read clearly, whales at −170 m as large pale shapes.
        // Lower would wash the ocean out; higher would hide the
        // creatures again. The noise texture's alpha is 1, so the
        // final alpha is exactly this value.
        public const float WaterSurfaceAlpha = 0.5f;

        public const float BridgeDeckWidth = 6f;
        public const float BridgeDeckY = 6f;
        // Bridge deck centreline: approach road end -> rig deck edge.
        public static readonly Vector2 BridgeNorthEnd = new Vector2(0f, -680f);
        public static readonly Vector2 BridgeSouthEnd = new Vector2(0f, -830f);

        public static readonly Vector2 RigCentre = new Vector2(0f, -850f);
        public const float RigDeckHalfSize = 20f;
        public const float RigDeckY = 6f;
        // 2026-12-09 (build #307 — Water rigs): the four
        // off-centre Water rigs. The centre rig needs no entry
        // here — its TownPos IS OilRigPos + WaterOffset, so the
        // RigCentre checks below already cover it.
        private static readonly TownId[] WaterOffCentreRigs = new TownId[]
        {
            TownId.WaterOilRigNorth, TownId.WaterOilRigEast,
            TownId.WaterOilRigWest, TownId.WaterOilRigFarNorth,
        };

        public static readonly Vector3 SkyStationCentre = new Vector3(0f, 200f, 0f);
        public const float SkyPadRadius = 18f;

        public static readonly Vector3 WaterStationCentre = new Vector3(-150f, -1000f, -950f);
        public static readonly Vector2 WaterPadCentre = new Vector2(-150f, -950f);
        public const float WaterPadHalfSize = 20f;
        public const float WaterPadY = -1000f;

        // 2026-11-30 (Jesse: ocean on all sides): the water plane
        // and seabed run to the ocean rect (WorldData OceanMin/MaxX/Z:
        // x -9200..9200, z -6900..9200 — 6200 m out from every shore
        // of the land rect, build #246 5x-area growth from the old
        // x -5000..5000, z -2700..5000). The playable limits are 20 m
        // inside those edges (the same margin as the old ±980 clamp
        // inside the ±1000 terrain); VehicleController clamps the
        // player there, WorldBounds warns 30 m before them. Mars
        // keeps the old rect (MarsOcean* limits below) — no ocean,
        // no expansion, so the Mars clamp and warning stay put.
        public const float OceanSouthEdge = -6900f;
        public const float OceanSouthLimit = -6880f;
        public const float OceanNorthLimit = 9180f;
        public const float OceanWestLimit = -9180f;
        public const float OceanEastLimit = 9180f;
        // 2026-12-07 (build #246): Mars frozen at the old ocean
        // rect (20 m inside it, as the limits above were) — Mars
        // has no ocean and Jesse's brief leaves it alone.
        public const float MarsOceanSouthLimit = -2680f;
        public const float MarsOceanNorthLimit = 4980f;
        public const float MarsOceanWestLimit = -4980f;
        public const float MarsOceanEastLimit = 4980f;

        // Trench: centreline x, z range, half-width, floor depths.
        public const float TrenchX = -150f;
        public const float TrenchZNorth = -720f;
        public const float TrenchZSouth = -950f;
        public const float TrenchHalfWidth = 45f;

        // 2026-12-01 (Jesse: 25% beach): bridge piers and rig
        // legs run down to the seabed — past the 75 m shelf the
        // seabed drops to -30000 m, and a 30 km leg is absurd.
        // Piers/legs stop at this depth below the surface; below
        // it they end in open water, invisible in the fog.
        public const float PierLegMaxDepth = 60f;

        // Height of the approach road where the bridge deck starts
        // (sampled once at build — the deck ramps from this to +6 m).
        private static float deckStartHeight = 6f;
        private static bool deckStartSampled;

        private static OceanBuilder instance;

        private Material waterMaterial;
        // 2026-12-02 (build 17): the Vossk ocean gets its own
        // water material instance (same recipe) so Update can
        // scroll both planes.
        private Material waterMaterialVossk;
        // 2026-12-08 (build #257): one water material instance
        // per new world (same recipe, own colour) so Update can
        // scroll all five oceans.
        private Material waterMaterialNivelian;
        private Material waterMaterialMidorian;
        private Material waterMaterialPirate;
        // 2026-12-08 (build #260): one water material instance
        // per new world (same recipe, own colour) so Update can
        // scroll all thirteen oceans.
        private Material waterMaterialOctopod;
        private Material waterMaterialGrey;
        private Material waterMaterialBobolian;
        private Material waterMaterialCeti;
        private Material waterMaterialLeonid;
        private Material waterMaterialOccular;
        private Material waterMaterialOldOnes;
        private Material waterMaterialKaamo;
        // 2026-12-08 (build #266): one water material instance
        // for the Water World (same recipe, own colour) so Update
        // can scroll all fourteen oceans.
        private Material waterMaterialWater;
        // 2026-12-09 (build #307): one water material instance
        // per copy world (same recipe, source world's colour)
        // so Update can scroll all eighteen oceans.
        private Material waterMaterialVossk2;
        private Material waterMaterialNivelian2;
        private Material waterMaterialMidorian2;
        private Material waterMaterialPirate2;
        // 2026-12-12 (build #377 — Sol planet worlds): one per planet.
        private Material waterMaterialMercury;
        private Material waterMaterialVenus;
        private Material waterMaterialJupiter;
        private Material waterMaterialSaturn;
        private Material waterMaterialUranus;
        private Material waterMaterialNeptune;
        private Material waterMaterialPluto;
        private Material waterMaterialEarth; // build #383 Earth (Terran colour, own material so it scrolls)
        // 2026-12-15 (build #390 / v382 — Dune system): one water
        // material per Dune planet (own blue/green shade, own
        // instance so Update scrolls every built Dune ocean).
        private readonly Material[] waterMaterialsDune = new Material[WorldData.GenericWorldCount];
        // 2026-12-05 (build #146 — Void homeworld): the Void lava
        // gets its own material instance (opaque emissive orange,
        // NOT the transparent water material — see BuildLava).
        private Material lavaMaterialVoid;
        private float waterScrollU;
        private float waterScrollV;

        // Underwater fog (LateUpdate override — see the header).
        // Terran/default and Vossk keep their hand-tuned colours
        // byte-for-byte (Jesse, v371: Terran/Vossk/Void unchanged;
        // Vossk2 is the Vossk copy and shares the Vossk colour,
        // Void/Mars never get the underwater look at all — see
        // LateUpdate — and keep the default if ever asked).
        private static readonly Color UnderwaterFog = new Color(0.05f, 0.20f, 0.34f); // #404 lifted
        // 2026-12-02 (galaxy map, build 21 — Vossk green theme):
        // the Vossk ocean is green underwater too.
        private static readonly Color UnderwaterFogVossk = new Color(0.05f, 0.24f, 0.12f); // #404 lifted

        // 2026-12-12 (build #379 — v371 underwater colour, Jesse:
        // underwater fog/ambient is a dark shade of the surface
        // ocean colour for all the recent ocean changes). v370
        // re-tinted the non-blue/green surfaces blue/green
        // (Midorian/2 emerald, Pirate/2 slate blue, Grey slate
        // blue, Bobolian royal blue, Ceti azure, Leonid spring
        // green, Old Ones dark teal, Kaamo navy, Mercury steel
        // blue, Venus turquoise, Jupiter medium blue, Saturn
        // mint) but the underwater colours below were still the
        // old themed hand-picked values — Midorian was yellow
        // underwater under an emerald surface. The per-world
        // constants (builds #257/#260/#377) are therefore gone:
        // every world except the legacy set above derives its
        // underwater fog and ambient from WaterColorFor(world)
        // darkened, so surface and underwater can never drift
        // apart again. That also covers the already-blue/green
        // worlds (Nivelian/2, Octopod, Occular, Water, Uranus,
        // Neptune, Pluto — Kaamo and Water previously fell
        // through to the Terran default) and any future ocean
        // world. Factors: fog x0.35 is the ratio Terran's own
        // hand-tuned fog already sits at against its surface
        // (0.04,0.22,0.45 -> 0.02,0.08,0.16); ambient sky /
        // equator / ground step down from there at the same
        // relative depths the old per-world tables used
        // (~0.74x / ~0.60x / ~0.26x of the fog). Alpha is
        // forced opaque — WaterColorFor's alpha is 1, but the
        // surface caller overwrites it on its own copy and fog
        // must never inherit a transparent tint.
        // Static-initializer audit: the factors are consts
        // (compile-time, no init order), the two legacy colours
        // are plain literal Color constructions, and
        // UnderwaterShadeFor only runs at runtime (LateUpdate)
        // calling WaterColorFor, a pure literal-returning
        // function with no static state — nothing here depends
        // on textual declaration order.
        private const float UnderwaterFogFactor = 0.60f; // #404
        private const float UnderwaterAmbientSkyFactor = 0.95f; // #404
        private const float UnderwaterAmbientEquatorFactor = 0.75f; // #404
        private const float UnderwaterAmbientGroundFactor = 0.40f; // #404

        private static bool KeepsLegacyUnderwaterColor(WorldId world)
        {
            return world == WorldId.Terran
                || world == WorldId.Vossk
                || world == WorldId.Vossk2
                || world == WorldId.Void
                || world == WorldId.Mars;
        }

        private static Color UnderwaterShadeFor(WorldId world, float factor)
        {
            Color surface = WaterColorFor(world);
            return new Color(surface.r * factor,
                surface.g * factor, surface.b * factor, 1f);
        }

        // 2026-12-08 (build #257): underwater fog + ambient per
        // world, following the camera's world (see UpdateEnvironment).
        // 2026-12-12 (build #379 — v371): derived from the
        // surface colour except the legacy set (see above).
        private static Color UnderwaterFogFor(WorldId world)
        {
            if (world == WorldId.Vossk || world == WorldId.Vossk2) return UnderwaterFogVossk;
            if (KeepsLegacyUnderwaterColor(world)) return UnderwaterFog;
            return UnderwaterShadeFor(world, UnderwaterFogFactor);
        }

        private static Color UnderwaterAmbientSkyFor(WorldId world)
        {
            if (world == WorldId.Vossk || world == WorldId.Vossk2) return new Color(0.06f, 0.30f, 0.15f); // #404
            if (KeepsLegacyUnderwaterColor(world)) return new Color(0.08f, 0.24f, 0.42f); // #404
            return UnderwaterShadeFor(world, UnderwaterAmbientSkyFactor);
        }

        private static Color UnderwaterAmbientEquatorFor(WorldId world)
        {
            if (world == WorldId.Vossk || world == WorldId.Vossk2) return new Color(0.05f, 0.24f, 0.12f); // #404
            if (KeepsLegacyUnderwaterColor(world)) return new Color(0.06f, 0.19f, 0.34f); // #404
            return UnderwaterShadeFor(world, UnderwaterAmbientEquatorFactor);
        }

        private static Color UnderwaterAmbientGroundFor(WorldId world)
        {
            if (world == WorldId.Vossk || world == WorldId.Vossk2) return new Color(0.03f, 0.13f, 0.07f); // #404
            if (KeepsLegacyUnderwaterColor(world)) return new Color(0.03f, 0.10f, 0.18f); // #404
            return UnderwaterShadeFor(world, UnderwaterAmbientGroundFactor);
        }
        private const float UnderwaterFogStart = 14f; // #404
        private const float UnderwaterFogEnd = 95f; // #404

        // Underwater camera background (2026-12-01, Jesse: diving
        // must always read as dark blue water): the Procedural
        // skybox is fog-exempt and cycle-driven, so the fog override
        // below — which only affects geometry — leaves the empty
        // background to the skybox. By day its below-horizon
        // hemisphere is warm brown (groundColor 0.45,0.42,0.38) and
        // its sky is pale blue, so open water reads brown/muddy by
        // day and dark blue only at night. Measured from Jesse's
        // screenshots: the good shot's background is (0.03,0.08,0.16)
        // = this fog colour, the bad shot's brown is (0.51,0.47,0.37)
        // = the day ground colour after exposure, and its pale band
        // is (0.56,0.71,0.84) = the day sky tint. Depth is not the
        // cause (473 m vs 950 m — the seabed is thousands of metres
        // below both, far past the 55 m fog end); the cause is the
        // cycle phase. A solid-colour clear with the fog colour
        // makes the background exactly the dark blue of the good
        // shot at every depth and every cycle phase. Save/restore
        // mirrors JumpGateSystem (space): whatever clear state was
        // active before diving is restored on surfacing, so the
        // cycle fallback and the space agent are never stomped.
        // OceanBuilder is a session-persistent singleton (nothing
        // ever destroys or disables it), so the transition-guarded
        // restore in LateUpdate is sufficient.
        private CameraClearFlags savedClearFlags = CameraClearFlags.Skybox;
        private Color savedBackgroundColor = Color.black;
        private bool underwaterClearActive;

        /// <summary>
        /// Creates the builder GameObject when the scene has none
        /// (same pattern as NpcSpawner.Ensure — the scene ships
        /// without one). Called from TerrainGenerator.Awake, after
        /// the terrain exists. Idempotent.
        /// </summary>
        public static void Ensure()
        {
            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("OceanBuilder");
            go.AddComponent<OceanBuilder>();
        }

        private void Awake()
        {
            instance = this;
            deckStartHeight = TerrainGenerator.SampleHeight(BridgeNorthEnd.x, BridgeNorthEnd.y);
            deckStartSampled = true;
            BuildWater(0f, "");
            BuildSeabedExtension(0f, "");
            BuildBridge(0f, "");
            BuildRig(0f, "", TownId.OilRig);
            BuildSkyStation(0f, "", TownId.SkyStation);
            BuildWaterStation(0f, "", TownId.WaterStation);
            OceanStations.Ensure();
            BuildGuideBeacons(0f, "");
            // 2026-12-02 (Jesse): Deep Odyssey-style fishing — the
            // manager owns the USE edge and the harpoon hunt; the
            // fish themselves stay AmbientCreatures' population.
            gameObject.AddComponent<OceanFishing>();
        }

        // 2026-12-02 (galaxy map, build 17 — Vossk copy): builds
        // the whole Vossk ocean (water + seabed + bridge + rig +
        // sky station + water station + beacons) at +20,000 m X,
        // same palette as Terran (the green theme is build 5).
        // Idempotent; called by VosskWorld.EnsureBuilt on first
        // travel (build 3), never at startup. Does NOT call
        // OceanStations.Ensure (its own EnsureVossk, called by
        // VosskWorld). 2026-12-02 (galaxy map, build 18 — Vossk
        // copy): fishing DOES follow the creatures now — a second
        // OceanFishing with World = Vossk (see OceanFishing.cs).
        private static bool s_vosskBuilt;
        public static void EnsureVossk()
        {
            if (s_vosskBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureVossk before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildVosskWorld();
            s_vosskBuilt = true;
        }

        private void BuildVosskWorld()
        {
            float offsetX = WorldData.WorldOffsetX;
            BuildWater(offsetX, "Vossk");
            BuildSeabedExtension(offsetX, "Vossk");
            BuildBridge(offsetX, "Vossk");
            BuildRig(offsetX, "Vossk", TownId.VosskOilRig);
            BuildSkyStation(offsetX, "Vossk", TownId.VosskSkyStation);
            BuildWaterStation(offsetX, "Vossk", TownId.VosskWaterStation);
            BuildGuideBeacons(offsetX, "Vossk");
            // 2026-12-02 (galaxy map, build 18): the Vossk fishing
            // manager — World is set after AddComponent (Awake only
            // builds the harpoon beam, which is world-independent).
            OceanFishing vosskFishing = gameObject.AddComponent<OceanFishing>();
            vosskFishing.World = WorldId.Vossk;
        }

        // 2026-12-08 (build #257 — Nivelian Home World): builds
        // the whole Nivelian ocean (water + seabed + bridge + rig
        // + water station + beacons) at +80,000 m X, blue water.
        // Idempotent; called by NivelianWorld.EnsureBuilt on first
        // travel, never at startup. The sky station is
        // TownBuilder's (BuildNivelianSkyStation), like Void/Mars
        // — NOT built here, so it is never built twice. Does NOT
        // call OceanStations.Ensure (its own EnsureNivelian,
        // called by NivelianWorld). No mine, no stunt area.
        private static bool s_nivelianBuilt;
        public static void EnsureNivelian()
        {
            if (s_nivelianBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureNivelian before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildNivelianWorld();
            s_nivelianBuilt = true;
        }

        private void BuildNivelianWorld()
        {
            float offsetX = WorldData.NivelianOffsetX;
            BuildWater(offsetX, "Nivelian");
            BuildSeabedExtension(offsetX, "Nivelian");
            BuildBridge(offsetX, "Nivelian");
            BuildRig(offsetX, "Nivelian", TownId.NivelianOilRig);
            BuildWaterStation(offsetX, "Nivelian", TownId.NivelianWaterStation);
            BuildGuideBeacons(offsetX, "Nivelian");
            OceanFishing nivelianFishing = gameObject.AddComponent<OceanFishing>();
            nivelianFishing.World = WorldId.Nivelian;
        }

        // 2026-12-08 (build #257 — Midorian Planet): builds the
        // whole Midorian ocean at +100,000 m X, yellow water. Same
        // pattern as EnsureNivelian; sky station is TownBuilder's.
        private static bool s_midorianBuilt;
        public static void EnsureMidorian()
        {
            if (s_midorianBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureMidorian before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildMidorianWorld();
            s_midorianBuilt = true;
        }

        private void BuildMidorianWorld()
        {
            float offsetX = WorldData.MidorianOffsetX;
            BuildWater(offsetX, "Midorian");
            BuildSeabedExtension(offsetX, "Midorian");
            BuildBridge(offsetX, "Midorian");
            BuildRig(offsetX, "Midorian", TownId.MidorianOilRig);
            BuildWaterStation(offsetX, "Midorian", TownId.MidorianWaterStation);
            BuildGuideBeacons(offsetX, "Midorian");
            OceanFishing midorianFishing = gameObject.AddComponent<OceanFishing>();
            midorianFishing.World = WorldId.Midorian;
        }

        // 2026-12-08 (build #257 — Pirate Home World): builds the
        // whole Pirate ocean at +120,000 m X, red water. Same
        // pattern as EnsureNivelian; sky station is TownBuilder's.
        private static bool s_pirateBuilt;
        public static void EnsurePirate()
        {
            if (s_pirateBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsurePirate before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildPirateWorld();
            s_pirateBuilt = true;
        }

        private void BuildPirateWorld()
        {
            float offsetX = WorldData.PirateOffsetX;
            BuildWater(offsetX, "Pirate");
            BuildSeabedExtension(offsetX, "Pirate");
            BuildBridge(offsetX, "Pirate");
            BuildRig(offsetX, "Pirate", TownId.PirateOilRig);
            BuildWaterStation(offsetX, "Pirate", TownId.PirateWaterStation);
            BuildGuideBeacons(offsetX, "Pirate");
            OceanFishing pirateFishing = gameObject.AddComponent<OceanFishing>();
            pirateFishing.World = WorldId.Pirate;
        }

        // 2026-12-08 (build #260): builds the whole Octopod ocean
        // at +140,000 m X, teal water. Same
        // pattern as EnsureNivelian; sky station is TownBuilder's.
        private static bool s_octopodBuilt;
        public static void EnsureOctopod()
        {
            if (s_octopodBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureOctopod before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildOctopodWorld();
            s_octopodBuilt = true;
        }

        private void BuildOctopodWorld()
        {
            float offsetX = WorldData.OctopodOffsetX;
            BuildWater(offsetX, "Octopod");
            BuildSeabedExtension(offsetX, "Octopod");
            BuildBridge(offsetX, "Octopod");
            BuildRig(offsetX, "Octopod", TownId.OctopodOilRig);
            BuildWaterStation(offsetX, "Octopod", TownId.OctopodWaterStation);
            BuildGuideBeacons(offsetX, "Octopod");
            OceanFishing octopodFishing = gameObject.AddComponent<OceanFishing>();
            octopodFishing.World = WorldId.Octopod;
        }

        // 2026-12-08 (build #260): builds the whole Grey ocean
        // at +160,000 m X, grey-blue water. Same
        // pattern as EnsureNivelian; sky station is TownBuilder's.
        private static bool s_greyBuilt;
        public static void EnsureGrey()
        {
            if (s_greyBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureGrey before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildGreyWorld();
            s_greyBuilt = true;
        }

        private void BuildGreyWorld()
        {
            float offsetX = WorldData.GreyOffsetX;
            BuildWater(offsetX, "Grey");
            BuildSeabedExtension(offsetX, "Grey");
            BuildBridge(offsetX, "Grey");
            BuildRig(offsetX, "Grey", TownId.GreyOilRig);
            BuildWaterStation(offsetX, "Grey", TownId.GreyWaterStation);
            BuildGuideBeacons(offsetX, "Grey");
            OceanFishing greyFishing = gameObject.AddComponent<OceanFishing>();
            greyFishing.World = WorldId.Grey;
        }

        // 2026-12-08 (build #260): builds the whole Bobolian ocean
        // at +180,000 m X, violet water. Same
        // pattern as EnsureNivelian; sky station is TownBuilder's.
        private static bool s_bobolianBuilt;
        public static void EnsureBobolian()
        {
            if (s_bobolianBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureBobolian before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildBobolianWorld();
            s_bobolianBuilt = true;
        }

        private void BuildBobolianWorld()
        {
            float offsetX = WorldData.BobolianOffsetX;
            BuildWater(offsetX, "Bobolian");
            BuildSeabedExtension(offsetX, "Bobolian");
            BuildBridge(offsetX, "Bobolian");
            BuildRig(offsetX, "Bobolian", TownId.BobolianOilRig);
            BuildWaterStation(offsetX, "Bobolian", TownId.BobolianWaterStation);
            BuildGuideBeacons(offsetX, "Bobolian");
            OceanFishing bobolianFishing = gameObject.AddComponent<OceanFishing>();
            bobolianFishing.World = WorldId.Bobolian;
        }

        // 2026-12-08 (build #260): builds the whole Ceti ocean
        // at +200,000 m X, orange water. Same
        // pattern as EnsureNivelian; sky station is TownBuilder's.
        private static bool s_cetiBuilt;
        public static void EnsureCeti()
        {
            if (s_cetiBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureCeti before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildCetiWorld();
            s_cetiBuilt = true;
        }

        private void BuildCetiWorld()
        {
            float offsetX = WorldData.CetiOffsetX;
            BuildWater(offsetX, "Ceti");
            BuildSeabedExtension(offsetX, "Ceti");
            BuildBridge(offsetX, "Ceti");
            BuildRig(offsetX, "Ceti", TownId.CetiOilRig);
            BuildWaterStation(offsetX, "Ceti", TownId.CetiWaterStation);
            BuildGuideBeacons(offsetX, "Ceti");
            OceanFishing cetiFishing = gameObject.AddComponent<OceanFishing>();
            cetiFishing.World = WorldId.Ceti;
        }

        // 2026-12-08 (build #260): builds the whole Leonid ocean
        // at +220,000 m X, gold water. Same
        // pattern as EnsureNivelian; sky station is TownBuilder's.
        private static bool s_leonidBuilt;
        public static void EnsureLeonid()
        {
            if (s_leonidBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureLeonid before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildLeonidWorld();
            s_leonidBuilt = true;
        }

        private void BuildLeonidWorld()
        {
            float offsetX = WorldData.LeonidOffsetX;
            BuildWater(offsetX, "Leonid");
            BuildSeabedExtension(offsetX, "Leonid");
            BuildBridge(offsetX, "Leonid");
            BuildRig(offsetX, "Leonid", TownId.LeonidOilRig);
            BuildWaterStation(offsetX, "Leonid", TownId.LeonidWaterStation);
            BuildGuideBeacons(offsetX, "Leonid");
            OceanFishing leonidFishing = gameObject.AddComponent<OceanFishing>();
            leonidFishing.World = WorldId.Leonid;
        }

        // 2026-12-08 (build #260): builds the whole Occular ocean
        // at +240,000 m X, lime water. Same
        // pattern as EnsureNivelian; sky station is TownBuilder's.
        private static bool s_occularBuilt;
        public static void EnsureOccular()
        {
            if (s_occularBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureOccular before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildOccularWorld();
            s_occularBuilt = true;
        }

        private void BuildOccularWorld()
        {
            float offsetX = WorldData.OccularOffsetX;
            BuildWater(offsetX, "Occular");
            BuildSeabedExtension(offsetX, "Occular");
            BuildBridge(offsetX, "Occular");
            BuildRig(offsetX, "Occular", TownId.OccularOilRig);
            BuildWaterStation(offsetX, "Occular", TownId.OccularWaterStation);
            BuildGuideBeacons(offsetX, "Occular");
            OceanFishing occularFishing = gameObject.AddComponent<OceanFishing>();
            occularFishing.World = WorldId.Occular;
        }

        // 2026-12-08 (build #260): builds the whole OldOnes ocean
        // at +260,000 m X, magenta water. Same
        // pattern as EnsureNivelian; sky station is TownBuilder's.
        private static bool s_oldOnesBuilt;
        public static void EnsureOldOnes()
        {
            if (s_oldOnesBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureOldOnes before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildOldOnesWorld();
            s_oldOnesBuilt = true;
        }

        // 2026-12-08 (build #264 — Kaamo World): the Kaamo
        // ocean at +280,000 m X — same pattern as
        // EnsureOldOnes (water + seabed + bridge + rig + water
        // station + beacons + fishing). Idempotent; called by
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
                Debug.LogWarning("[OceanBuilder] EnsureKaamo before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildKaamoWorld();
            s_kaamoBuilt = true;
        }

        private void BuildOldOnesWorld()
        {
            float offsetX = WorldData.OldOnesOffsetX;
            BuildWater(offsetX, "OldOnes");
            BuildSeabedExtension(offsetX, "OldOnes");
            BuildBridge(offsetX, "OldOnes");
            BuildRig(offsetX, "OldOnes", TownId.OldOnesOilRig);
            BuildWaterStation(offsetX, "OldOnes", TownId.OldOnesWaterStation);
            BuildGuideBeacons(offsetX, "OldOnes");
            OceanFishing oldOnesFishing = gameObject.AddComponent<OceanFishing>();
            oldOnesFishing.World = WorldId.OldOnes;
        }

        private void BuildKaamoWorld()
        {
            float offsetX = WorldData.KaamoOffsetX;
            BuildWater(offsetX, "Kaamo");
            BuildSeabedExtension(offsetX, "Kaamo");
            BuildBridge(offsetX, "Kaamo");
            BuildRig(offsetX, "Kaamo", TownId.KaamoOilRig);
            BuildWaterStation(offsetX, "Kaamo", TownId.KaamoWaterStation);
            BuildGuideBeacons(offsetX, "Kaamo");
            OceanFishing kaamoFishing = gameObject.AddComponent<OceanFishing>();
            kaamoFishing.World = WorldId.Kaamo;
        }

        // 2026-12-08 (build #266 — Water World): the Water
        // ocean at +300,000 m X — the ocean IS the world (design
        // §1, §9). Same Ensure pattern as EnsureKaamo, but the
        // build is NOT the Terran mirror: there is no land, so
        // there is no bridge (it crosses land), no single water
        // station (the 19 underwater stations are
        // OceanStations' — the WaterWorld stations step), and no
        // guide beacons (they mark the Terran shore).
        // 2026-12-09 (build #307 — Jesse: oil rig stations
        // across the ocean top): five surface rigs, built by
        // BuildWaterWorld below — the "no oil rig" rule above
        // is superseded; the Benthic station is untouched.
        // Water + flat seabed + fishing + five rigs only.
        // Idempotent; called by WaterWorld.EnsureBuilt on first
        // travel, never at startup.
        private static bool s_waterBuilt;
        public static void EnsureWater()
        {
            if (s_waterBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureWater before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildWaterWorld();
            s_waterBuilt = true;
        }

        private void BuildWaterWorld()
        {
            float offsetX = WorldData.WaterOffsetX;
            BuildWater(offsetX, "Water");
            BuildSeabedWaterFlat(offsetX, "Water");
            // 2026-12-09 (build #307 — Jesse: oil rig stations
            // across the ocean top): five surface rigs (deck y 6
            // = 7 m above the water at -1), one per WaterOilRig
            // TownId — centre at OilRigPos + WaterOffset, plus
            // North / East / West / FarNorth. BuildRig centres
            // each rig on TownPos(rigTown), so the four
            // off-centre rigs land on their own spots, not
            // stacked on the centre. No sky station, no ground
            // towns, no bridge, no guide beacons — the rigs are
            // the only new build here. The 19 underwater
            // stations, the mines and the Benthic station are
            // untouched.
            BuildRig(offsetX, "Water", TownId.WaterOilRig);
            BuildRig(offsetX, "WaterNorth", TownId.WaterOilRigNorth);
            BuildRig(offsetX, "WaterEast", TownId.WaterOilRigEast);
            BuildRig(offsetX, "WaterWest", TownId.WaterOilRigWest);
            BuildRig(offsetX, "WaterFarNorth", TownId.WaterOilRigFarNorth);
            OceanFishing waterFishing = gameObject.AddComponent<OceanFishing>();
            waterFishing.World = WorldId.Water;
        }

        // 2026-12-09 (build #307 — Vossk2 duplicate world): builds
        // the whole Vossk2 ocean (water + seabed + bridge + rig
        // + water station + beacons) at +320,000 m X, green water
        // like Vossk. Same pattern as EnsureNivelian; sky station
        // is TownBuilder's (BuildVossk2SkyStation) — NOT built
        // here, so it is never built twice. Does NOT call
        // OceanStations.Ensure (its own EnsureVossk2, called by
        // Vossk2World). No mine, no stunt area, no moon.
        private static bool s_vossk2Built;
        public static void EnsureVossk2()
        {
            if (s_vossk2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureVossk2 before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildVossk2World();
            s_vossk2Built = true;
        }

        private void BuildVossk2World()
        {
            float offsetX = WorldData.Vossk2OffsetX;
            BuildWater(offsetX, "Vossk2");
            BuildSeabedExtension(offsetX, "Vossk2");
            BuildBridge(offsetX, "Vossk2");
            BuildRig(offsetX, "Vossk2", TownId.Vossk2OilRig);
            BuildWaterStation(offsetX, "Vossk2", TownId.Vossk2WaterStation);
            BuildGuideBeacons(offsetX, "Vossk2");
            OceanFishing vossk2Fishing = gameObject.AddComponent<OceanFishing>();
            vossk2Fishing.World = WorldId.Vossk2;
        }

        // 2026-12-09 (build #307 — Nivelian2 duplicate world):
        // same pattern as EnsureNivelian, at +340,000 m X, blue
        // water like Nivelian. Sky station is TownBuilder's.
        private static bool s_nivelian2Built;
        public static void EnsureNivelian2()
        {
            if (s_nivelian2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureNivelian2 before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildNivelian2World();
            s_nivelian2Built = true;
        }

        private void BuildNivelian2World()
        {
            float offsetX = WorldData.Nivelian2OffsetX;
            BuildWater(offsetX, "Nivelian2");
            BuildSeabedExtension(offsetX, "Nivelian2");
            BuildBridge(offsetX, "Nivelian2");
            BuildRig(offsetX, "Nivelian2", TownId.Nivelian2OilRig);
            BuildWaterStation(offsetX, "Nivelian2", TownId.Nivelian2WaterStation);
            BuildGuideBeacons(offsetX, "Nivelian2");
            OceanFishing nivelian2Fishing = gameObject.AddComponent<OceanFishing>();
            nivelian2Fishing.World = WorldId.Nivelian2;
        }

        // 2026-12-09 (build #307 — Midorian2 duplicate world):
        // same pattern as EnsureMidorian, at +360,000 m X, yellow
        // water like Midorian. Sky station is TownBuilder's.
        private static bool s_midorian2Built;
        public static void EnsureMidorian2()
        {
            if (s_midorian2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureMidorian2 before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildMidorian2World();
            s_midorian2Built = true;
        }

        private void BuildMidorian2World()
        {
            float offsetX = WorldData.Midorian2OffsetX;
            BuildWater(offsetX, "Midorian2");
            BuildSeabedExtension(offsetX, "Midorian2");
            BuildBridge(offsetX, "Midorian2");
            BuildRig(offsetX, "Midorian2", TownId.Midorian2OilRig);
            BuildWaterStation(offsetX, "Midorian2", TownId.Midorian2WaterStation);
            BuildGuideBeacons(offsetX, "Midorian2");
            OceanFishing midorian2Fishing = gameObject.AddComponent<OceanFishing>();
            midorian2Fishing.World = WorldId.Midorian2;
        }

        // 2026-12-09 (build #307 — Pirate2 duplicate world):
        // same pattern as EnsurePirate, at +380,000 m X, red
        // water like Pirate. Sky station is TownBuilder's.
        private static bool s_pirate2Built;
        public static void EnsurePirate2()
        {
            if (s_pirate2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsurePirate2 before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildPirate2World();
            s_pirate2Built = true;
        }

        private void BuildPirate2World()
        {
            float offsetX = WorldData.Pirate2OffsetX;
            BuildWater(offsetX, "Pirate2");
            BuildSeabedExtension(offsetX, "Pirate2");
            BuildBridge(offsetX, "Pirate2");
            BuildRig(offsetX, "Pirate2", TownId.Pirate2OilRig);
            BuildWaterStation(offsetX, "Pirate2", TownId.Pirate2WaterStation);
            BuildGuideBeacons(offsetX, "Pirate2");
            OceanFishing pirate2Fishing = gameObject.AddComponent<OceanFishing>();
            pirate2Fishing.World = WorldId.Pirate2;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): builds the whole
        // Mercury ocean (water + seabed + bridge + rig + water station +
        // beacons + fishing), themed water. Same pattern as EnsureKaamo;
        // sky station is TownBuilder's. Idempotent; called by
        // MercuryWorld.EnsureBuilt on first travel, never at startup.
        private static bool s_mercuryBuilt;
        public static void EnsureMercury()
        {
            if (s_mercuryBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureMercury before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildMercuryWorld();
            s_mercuryBuilt = true;
        }

        private void BuildMercuryWorld()
        {
            float offsetX = WorldData.MercuryOffsetX;
            BuildWater(offsetX, "Mercury");
            BuildSeabedExtension(offsetX, "Mercury");
            BuildBridge(offsetX, "Mercury");
            BuildRig(offsetX, "Mercury", TownId.MercuryOilRig);
            BuildWaterStation(offsetX, "Mercury", TownId.MercuryWaterStation);
            BuildGuideBeacons(offsetX, "Mercury");
            OceanFishing mercuryFishing = gameObject.AddComponent<OceanFishing>();
            mercuryFishing.World = WorldId.Mercury;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): builds the whole
        // Venus ocean (water + seabed + bridge + rig + water station +
        // beacons + fishing), themed water. Same pattern as EnsureKaamo;
        // sky station is TownBuilder's. Idempotent; called by
        // VenusWorld.EnsureBuilt on first travel, never at startup.
        private static bool s_venusBuilt;
        public static void EnsureVenus()
        {
            if (s_venusBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureVenus before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildVenusWorld();
            s_venusBuilt = true;
        }

        private void BuildVenusWorld()
        {
            float offsetX = WorldData.VenusOffsetX;
            BuildWater(offsetX, "Venus");
            BuildSeabedExtension(offsetX, "Venus");
            BuildBridge(offsetX, "Venus");
            BuildRig(offsetX, "Venus", TownId.VenusOilRig);
            BuildWaterStation(offsetX, "Venus", TownId.VenusWaterStation);
            BuildGuideBeacons(offsetX, "Venus");
            OceanFishing venusFishing = gameObject.AddComponent<OceanFishing>();
            venusFishing.World = WorldId.Venus;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): builds the whole
        // Jupiter ocean (water + seabed + bridge + rig + water station +
        // beacons + fishing), themed water. Same pattern as EnsureKaamo;
        // sky station is TownBuilder's. Idempotent; called by
        // JupiterWorld.EnsureBuilt on first travel, never at startup.
        private static bool s_jupiterBuilt;
        public static void EnsureJupiter()
        {
            if (s_jupiterBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureJupiter before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildJupiterWorld();
            s_jupiterBuilt = true;
        }

        private void BuildJupiterWorld()
        {
            float offsetX = WorldData.JupiterOffsetX;
            BuildWater(offsetX, "Jupiter");
            BuildSeabedExtension(offsetX, "Jupiter");
            BuildBridge(offsetX, "Jupiter");
            BuildRig(offsetX, "Jupiter", TownId.JupiterOilRig);
            BuildWaterStation(offsetX, "Jupiter", TownId.JupiterWaterStation);
            BuildGuideBeacons(offsetX, "Jupiter");
            OceanFishing jupiterFishing = gameObject.AddComponent<OceanFishing>();
            jupiterFishing.World = WorldId.Jupiter;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): builds the whole
        // Saturn ocean (water + seabed + bridge + rig + water station +
        // beacons + fishing), themed water. Same pattern as EnsureKaamo;
        // sky station is TownBuilder's. Idempotent; called by
        // SaturnWorld.EnsureBuilt on first travel, never at startup.
        private static bool s_saturnBuilt;
        public static void EnsureSaturn()
        {
            if (s_saturnBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureSaturn before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildSaturnWorld();
            s_saturnBuilt = true;
        }

        private void BuildSaturnWorld()
        {
            float offsetX = WorldData.SaturnOffsetX;
            BuildWater(offsetX, "Saturn");
            BuildSeabedExtension(offsetX, "Saturn");
            BuildBridge(offsetX, "Saturn");
            BuildRig(offsetX, "Saturn", TownId.SaturnOilRig);
            BuildWaterStation(offsetX, "Saturn", TownId.SaturnWaterStation);
            BuildGuideBeacons(offsetX, "Saturn");
            OceanFishing saturnFishing = gameObject.AddComponent<OceanFishing>();
            saturnFishing.World = WorldId.Saturn;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): builds the whole
        // Uranus ocean (water + seabed + bridge + rig + water station +
        // beacons + fishing), themed water. Same pattern as EnsureKaamo;
        // sky station is TownBuilder's. Idempotent; called by
        // UranusWorld.EnsureBuilt on first travel, never at startup.
        private static bool s_uranusBuilt;
        public static void EnsureUranus()
        {
            if (s_uranusBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureUranus before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildUranusWorld();
            s_uranusBuilt = true;
        }

        private void BuildUranusWorld()
        {
            float offsetX = WorldData.UranusOffsetX;
            BuildWater(offsetX, "Uranus");
            BuildSeabedExtension(offsetX, "Uranus");
            BuildBridge(offsetX, "Uranus");
            BuildRig(offsetX, "Uranus", TownId.UranusOilRig);
            BuildWaterStation(offsetX, "Uranus", TownId.UranusWaterStation);
            BuildGuideBeacons(offsetX, "Uranus");
            OceanFishing uranusFishing = gameObject.AddComponent<OceanFishing>();
            uranusFishing.World = WorldId.Uranus;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): builds the whole
        // Neptune ocean (water + seabed + bridge + rig + water station +
        // beacons + fishing), themed water. Same pattern as EnsureKaamo;
        // sky station is TownBuilder's. Idempotent; called by
        // NeptuneWorld.EnsureBuilt on first travel, never at startup.
        private static bool s_neptuneBuilt;
        public static void EnsureNeptune()
        {
            if (s_neptuneBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureNeptune before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildNeptuneWorld();
            s_neptuneBuilt = true;
        }

        private void BuildNeptuneWorld()
        {
            float offsetX = WorldData.NeptuneOffsetX;
            BuildWater(offsetX, "Neptune");
            BuildSeabedExtension(offsetX, "Neptune");
            BuildBridge(offsetX, "Neptune");
            BuildRig(offsetX, "Neptune", TownId.NeptuneOilRig);
            BuildWaterStation(offsetX, "Neptune", TownId.NeptuneWaterStation);
            BuildGuideBeacons(offsetX, "Neptune");
            OceanFishing neptuneFishing = gameObject.AddComponent<OceanFishing>();
            neptuneFishing.World = WorldId.Neptune;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): builds the whole
        // Pluto ocean (water + seabed + bridge + rig + water station +
        // beacons + fishing), themed water. Same pattern as EnsureKaamo;
        // sky station is TownBuilder's. Idempotent; called by
        // PlutoWorld.EnsureBuilt on first travel, never at startup.
        private static bool s_plutoBuilt;
        public static void EnsurePluto()
        {
            if (s_plutoBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsurePluto before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildPlutoWorld();
            s_plutoBuilt = true;
        }

        private void BuildPlutoWorld()
        {
            float offsetX = WorldData.PlutoOffsetX;
            BuildWater(offsetX, "Pluto");
            BuildSeabedExtension(offsetX, "Pluto");
            BuildBridge(offsetX, "Pluto");
            BuildRig(offsetX, "Pluto", TownId.PlutoOilRig);
            BuildWaterStation(offsetX, "Pluto", TownId.PlutoWaterStation);
            BuildGuideBeacons(offsetX, "Pluto");
            OceanFishing plutoFishing = gameObject.AddComponent<OceanFishing>();
            plutoFishing.World = WorldId.Pluto;
        }

        // 2026-12-13 (build #383 — Earth separate world): builds the whole
        // Earth ocean (water + seabed + bridge + rig + water station +
        // beacons + fishing), Terran water (Earth takes the Terran WaterColorFor default). Same pattern as EnsureKaamo;
        // sky station is TownBuilder's. Idempotent; called by
        // EarthWorld.EnsureBuilt on first travel, never at startup.
        private static bool s_earthBuilt;
        public static void EnsureEarth()
        {
            if (s_earthBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureEarth before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildEarthWorld();
            s_earthBuilt = true;
        }

        private void BuildEarthWorld()
        {
            float offsetX = WorldData.EarthOffsetX;
            BuildWater(offsetX, "Earth");
            BuildSeabedExtension(offsetX, "Earth");
            BuildBridge(offsetX, "Earth");
            BuildRig(offsetX, "Earth", TownId.EarthOilRig);
            BuildWaterStation(offsetX, "Earth", TownId.EarthWaterStation);
            BuildGuideBeacons(offsetX, "Earth");
            OceanFishing earthFishing = gameObject.AddComponent<OceanFishing>();
            earthFishing.World = WorldId.Earth;
        }

        // 2026-12-15 (build #390 / v382 — Dune system): builds
        // one Dune planet's whole ocean (water + seabed + bridge
        // + rig slot 3 + water station slot 5 + guide beacons +
        // fishing), same full Sol/Earth set, generic for all 24.
        // Idempotent per planet; called by DuneWorlds.EnsureBuilt
        // on first travel, never at startup. The sky station is
        // TownBuilder's, the side/deep stations OceanStations'.
        private static readonly bool[] s_duneBuilt = new bool[WorldData.GenericWorldCount];
        public static void EnsureDune(WorldId world)
        {
            if (!WorldData.IsGenericPlanetWorld(world) || s_duneBuilt[WorldData.GenericIndex(world)])
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureDune before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildDuneWorld(world);
            s_duneBuilt[WorldData.GenericIndex(world)] = true;
        }

        private void BuildDuneWorld(WorldId world)
        {
            float offsetX = WorldData.WorldOffsetFor(world);
            string nameSuffix = world.ToString();
            if (world == WorldId.Arrakis)
            {
                // 2026-12-15 (build #392 / v384 — Jesse): Arrakis
                // has NO ocean. No water plane, no seabed, no
                // bridge, no oil rig, no water station, no guide
                // beacons, no fishing (Mars precedent, build
                // #186). The old ocean ring is dune desert: four
                // land bands over the ring at a coarse 26 m grid
                // (the ring is the full 5x ocean rect, far larger
                // than Mars' frozen rect — 7.8 m would be ~3M
                // verts; Arrakis dune wavelengths are 520 m+, so
                // 26 m reads the same and meets the terrain edge
                // at SampleHeight's own heights).
                Material sandMat = ArrakisLandMaterial();
                BuildMarsLandBand("ArrakisLandSouth",
                    WorldData.OceanMinX + offsetX, WorldData.OceanMaxX + offsetX,
                    WorldData.OceanMinZ, -1000f, sandMat, 26f);
                BuildMarsLandBand("ArrakisLandNorth",
                    WorldData.OceanMinX + offsetX, WorldData.OceanMaxX + offsetX,
                    3300f, WorldData.OceanMaxZ, sandMat, 26f);
                BuildMarsLandBand("ArrakisLandWest",
                    WorldData.OceanMinX + offsetX, -3300f + offsetX,
                    -1000f, 3300f, sandMat, 26f);
                BuildMarsLandBand("ArrakisLandEast",
                    3300f + offsetX, WorldData.OceanMaxX + offsetX,
                    -1000f, 3300f, sandMat, 26f);
                return;
            }
            BuildWater(offsetX, nameSuffix);
            BuildSeabedExtension(offsetX, nameSuffix);
            BuildBridge(offsetX, nameSuffix);
            BuildRig(offsetX, nameSuffix, WorldData.GenericTown(world, 3));
            BuildWaterStation(offsetX, nameSuffix, WorldData.GenericTown(world, 5));
            BuildGuideBeacons(offsetX, nameSuffix);
            OceanFishing duneFishing = gameObject.AddComponent<OceanFishing>();
            duneFishing.World = world;
        }

        // 2026-12-08 (build #266 — Water World): the flat seabed
        // for the all-water world — ONE mesh over the whole ocean
        // rect at SeabedDepth (-30,000 m), 100 m grid like
        // BuildSeabedBand. BuildSeabedExtension is unusable here:
        // its four bands tile around the land rect and would leave
        // the middle of the world with no floor, and its heights
        // come from SampleHeight — phantom Terran-mirror terrain
        // in Water (LandHeight no longer branches on world since
        // #170), not a flat floor. Same dark seabed material as
        // BuildSeabedBand, same +Y winding, 1 draw call.
        private void BuildSeabedWaterFlat(float offsetX, string nameSuffix)
        {
            WorldId world = WorldId.Water;
            float xMin = WorldData.OceanMinX + offsetX;
            float xMax = WorldData.OceanMaxX + offsetX;
            float zMin = WorldData.OceanMinZ;
            float zMax = WorldData.OceanMaxZ;
            int cols = Mathf.RoundToInt((xMax - xMin) / 100f) + 1;
            int rows = Mathf.RoundToInt((zMax - zMin) / 100f) + 1;
            float stepX = (xMax - xMin) / (cols - 1);
            float stepZ = (zMax - zMin) / (rows - 1);
            Vector3[] verts = new Vector3[cols * rows];
            Vector2[] uvs = new Vector2[cols * rows];
            for (int r = 0; r < rows; r++)
            {
                float z = zMin + stepZ * r;
                for (int c = 0; c < cols; c++)
                {
                    float x = xMin + stepX * c;
                    int i = r * cols + c;
                    verts[i] = new Vector3(x, SeabedDepth, z);
                    uvs[i] = new Vector2((x - xMin) / (xMax - xMin), (z - zMin) / (zMax - zMin));
                }
            }
            int[] tris = new int[(cols - 1) * (rows - 1) * 6];
            int t = 0;
            for (int r = 0; r < rows - 1; r++)
            {
                for (int c = 0; c < cols - 1; c++)
                {
                    int a = r * cols + c;
                    int b = a + 1;
                    int d = a + cols;
                    int e = d + 1;
                    tris[t++] = a;
                    tris[t++] = d;
                    tris[t++] = b;
                    tris[t++] = b;
                    tris[t++] = d;
                    tris[t++] = e;
                }
            }
            Mesh mesh = new Mesh();
            mesh.name = "OceanSeabed" + nameSuffix;
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            GameObject go = new GameObject("OceanSeabed" + nameSuffix);
            go.transform.SetParent(transform, false);
            WorldOrigin.AnchorBakedGeometry(go); // #408
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial =
                WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.08f, 0.10f, 0.13f), world), 0.05f, 0.4f);
        }

        // 2026-12-05 (build #146 — Void homeworld): builds the
        // Void lava sea (lava surface + seabed extension) at
        // +40,000 m X — the lava replaces the ocean, so there is
        // NO water plane, NO bridge, NO oil rig, NO sky station,
        // NO water/deep station, NO guide beacons and NO fishing
        // in the Void world. The sky station is build #147's
        // (towns step); the oil rig / water stations never exist
        // in Void. Idempotent; called by VoidWorld.EnsureBuilt on
        // first travel, never at startup. Does NOT call
        // OceanStations.Ensure (no ocean stations in Void).
        private static bool s_voidBuilt;
        public static void EnsureVoid()
        {
            if (s_voidBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureVoid before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildVoidWorld();
            s_voidBuilt = true;
        }

        private void BuildVoidWorld()
        {
            float offsetX = WorldData.VoidOffsetX;
            BuildLava(offsetX, "Void");
            BuildSeabedExtension(offsetX, "Void");
        }

        // 2026-12-06 (build #186 — Martian Prime): Mars has NO
        // sea at all — no water plane, no lava, no seabed, no
        // bridge, no oil rig, no sky station, no water/deep
        // station, no guide beacons and no fishing.
        // 2026-12-07 (build #212 — Jesse: "The mars water area
        // should look and act like land"): the Mars terrain mesh
        // only covers x -3300..3300, z -1000..3300, but the Mars
        // ocean rect runs to x -5000..5000, z -2700..5000 (frozen
        // there by build #246 — Mars keeps the old rect) — and
        // on Terran/Vossk that ring is covered by the water plane
        // + seabed meshes, neither of which Mars builds. So beyond
        // the terrain edge the player saw the procedural skybox's
        // below-horizon hemisphere — flat warm brown (groundColor
        // 0.45,0.42,0.38; (0.51,0.47,0.37) after exposure,
        // measured from Jesse's screenshot) — reading as a flat
        // grey lakebed. The terrain heights there are already
        // rolling rust land (SampleHeight is a pure function; the
        // build-212 mirror measured ocean-region heights
        // -8..+51 m, mean 18.5 m, vs land -33..+52 m, mean
        // 17.5 m, and the splat is desert dust) — only the MESH
        // was missing. So this step builds four land bands over
        // the ocean ring, mirroring BuildSeabedExtension/Band:
        // same rects, same ~7.8 m grid, vertices from
        // SampleHeight (the bands meet the terrain edge at exactly
        // the terrain's heights), but textured with the Mars
        // desert-dust texture at the terrain's 200 m tile instead
        // of the dark seabed colour. No collider: ground-follow
        // reads SampleHeight (VehicleController), the same as the
        // seabed bands. The player is clamped 20 m inside the
        // ocean rect (WorldBounds), so the bands cover everywhere
        // reachable. Idempotent; called by MarsWorld.EnsureBuilt
        // on first travel, never at startup.
        private static bool s_marsBuilt;
        public static void EnsureMars()
        {
            if (s_marsBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[OceanBuilder] EnsureMars before the Terran ocean exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildMarsLandExtension();
            s_marsBuilt = true;
            Debug.Log("[OceanBuilder] Mars land extension built (old ocean ring is land).");
        }

        // Four land meshes over the old ocean ring (the terrain
        // rect's complement inside the ocean rect), at the Mars
        // offset. Same rects as BuildSeabedExtension's bands.
        // 2026-12-07 (build #246): Mars is FROZEN at the old
        // rect (WorldData.MarsOcean*) — Mars has no ocean and
        // Jesse's brief leaves it alone, so its land bands do NOT
        // grow with the Terran/Vossk/Void ocean. The Mars clamp
        // and warning use the same frozen rect, so no Mars player
        // can ever drive past the edge of these bands.
        private void BuildMarsLandExtension()
        {
            float offsetX = WorldData.WorldOffsetFor(WorldId.Mars);
            Material landMat = MarsLandMaterial();
            BuildMarsLandBand("MarsLandSouth", WorldData.MarsOceanMinX + offsetX, WorldData.MarsOceanMaxX + offsetX,
                WorldData.MarsOceanMinZ, -1000f, landMat);
            BuildMarsLandBand("MarsLandNorth", WorldData.MarsOceanMinX + offsetX, WorldData.MarsOceanMaxX + offsetX,
                3300f, WorldData.MarsOceanMaxZ, landMat);
            BuildMarsLandBand("MarsLandWest", WorldData.MarsOceanMinX + offsetX, -3300f + offsetX,
                -1000f, 3300f, landMat);
            BuildMarsLandBand("MarsLandEast", 3300f + offsetX, WorldData.MarsOceanMaxX + offsetX,
                -1000f, 3300f, landMat);
        }

        // The Mars desert-dust ground texture as a plain URP Lit
        // material (same recipe as PropPlacer.PropTexturedMat).
        // White base colour: the texture carries the rust. If the
        // texture is missing, fall back to the terrain's own dust
        // fallback colour (flat rust), mirroring
        // TerrainGenerator.MakeTextureLayer's fallback.
        private static Material MarsLandMaterial()
        {
            Texture2D tex = Resources.Load<Texture2D>("GroundTextures/DesertDust_Mars");
            if (tex == null)
            {
                Debug.LogWarning("[OceanBuilder] Ground texture missing: GroundTextures/DesertDust_Mars — Mars land bands use flat rust.");
                return WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.20f, 0.17f, 0.16f), WorldId.Mars));
            }
            tex.wrapMode = TextureWrapMode.Repeat;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            Material mat = new Material(shader);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.5f);
            mat.SetTexture("_BaseMap", tex);
            return mat;
        }

        // One land mesh over (xMin..xMax, zMin..zMax), sampled
        // from TerrainGenerator.SampleHeight at ~7.8 m grid density
        // (the same grid as BuildSeabedBand, so the band meets the
        // terrain edge at the terrain's own heights). UVs are world
        // coords / 200 m — the terrain's desert-dust tile — so the
        // texture repeats exactly like the terrain's dust layer and
        // the seam at the terrain edge is continuous. Winding faces
        // +Y (up), IndexFormat.UInt32: the south/north bands are
        // ~281k verts, past the 65k UInt16 limit.
        // Arrakis desert-sand material for the land bands
        // (build #392): the terrain's desert-dust texture
        // tinted toward Arrakis amber sand, flat fallback if
        // the texture is missing (MarsLandMaterial recipe).
        private static Material ArrakisLandMaterial()
        {
            Texture2D tex = Resources.Load<Texture2D>("GroundTextures/DesertDust");
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            if (tex == null || shader == null)
            {
                return WorldMaterials.Get(new Color(0.76f, 0.58f, 0.34f));
            }
            tex.wrapMode = TextureWrapMode.Repeat;
            Material mat = new Material(shader);
            mat.SetColor("_BaseColor", new Color(1.15f, 0.95f, 0.70f));
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.35f);
            mat.SetTexture("_BaseMap", tex);
            return mat;
        }

        private void BuildMarsLandBand(string name, float xMin, float xMax,
            float zMin, float zMax, Material landMat, float grid = 7.8f)
        {
            int cols = Mathf.RoundToInt((xMax - xMin) / grid) + 1;
            int rows = Mathf.RoundToInt((zMax - zMin) / grid) + 1;
            float stepX = (xMax - xMin) / (cols - 1);
            float stepZ = (zMax - zMin) / (rows - 1);
            Vector3[] verts = new Vector3[cols * rows];
            Vector2[] uvs = new Vector2[cols * rows];
            for (int r = 0; r < rows; r++)
            {
                float z = zMin + stepZ * r;
                for (int c = 0; c < cols; c++)
                {
                    float x = xMin + stepX * c;
                    int i = r * cols + c;
                    verts[i] = new Vector3(x, TerrainGenerator.SampleHeight(x, z), z);
                    uvs[i] = new Vector2(x / 200f, z / 200f);
                }
            }
            int[] tris = new int[(cols - 1) * (rows - 1) * 6];
            int t = 0;
            for (int r = 0; r < rows - 1; r++)
            {
                for (int c = 0; c < cols - 1; c++)
                {
                    int a = r * cols + c;
                    int b = a + 1;
                    int d = a + cols;
                    int e = d + 1;
                    tris[t++] = a;
                    tris[t++] = d;
                    tris[t++] = b;
                    tris[t++] = b;
                    tris[t++] = d;
                    tris[t++] = e;
                }
            }
            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            WorldOrigin.AnchorBakedGeometry(go); // #408
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = landMat;
        }

        // 2026-12-05 (build #146 — Void homeworld): the lava
        // surface — the same four quads as the Terran ocean
        // (BuildWaterBand, same rect +40,000 m X, same y = WaterY
        // -1 m) but LAVA, not water: opaque emissive, built from
        // literal colours (NOT WorldTheme.ThemeColor, which still
        // rotates non-Terran colours toward green — the pink theme
        // is #147's, and green lava would be wrong in any theme).
        // No transparency (unlike the #117 water surface, alpha
        // 0.5): the lava must read as glowing molten rock, and
        // nothing swims under it to see. The seabed below it is
        // never visible through it.
        // 2026-12-05 (build #161 — Void homeworld look, Jesse's
        // reference image): the lava is purple with pink glowing
        // veins now, not orange/red — the same vein texture drives
        // the albedo and the emission, so the veins glow pink and
        // the purple base glows dimly. _BaseColor is white so the
        // texture's own colours pass through; the _BaseMap scroll
        // in Update moves the emission with it (URP Lit samples
        // the emission map with the base-map UV transform).
        private void BuildLava(float offsetX, string nameSuffix)
        {
            Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Surface", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            mat.SetInt("_ZWrite", 1);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.4f);
            mat.SetInt("_Cull", 0);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.white);
            Texture2D veins = BuildLavaVeinTexture(256, 1337);
            mat.SetTexture("_BaseMap", veins);
            mat.SetTexture("_EmissionMap", veins);
            mat.mainTextureScale = new Vector2(40f, 40f);
            lavaMaterialVoid = mat;

            BuildWaterBand("LavaSouth" + nameSuffix, WorldData.OceanMinX + offsetX, WorldData.OceanMaxX + offsetX, OceanSouthEdge, -705f, mat);
            BuildWaterBand("LavaNorth" + nameSuffix, WorldData.OceanMinX + offsetX, WorldData.OceanMaxX + offsetX, 3005f, WorldData.OceanMaxZ, mat);
            BuildWaterBand("LavaWest" + nameSuffix, WorldData.OceanMinX + offsetX, -3005f + offsetX, WorldData.LandMinZ, WorldData.LandMaxZ, mat);
            BuildWaterBand("LavaEast" + nameSuffix, 3005f + offsetX, WorldData.OceanMaxX + offsetX, WorldData.LandMinZ, WorldData.LandMaxZ, mat);
        }

        // ------------------------------------------------------------------
        // Deck heights (single source of truth for GroundHeight.At and
        // for the deck meshes below — both read the same functions).
        // ------------------------------------------------------------------

        /// <summary>Deck top height along the bridge at z (ramp then flat).</summary>
        public static float BridgeDeckHeightAt(float z)
        {
            float startH = deckStartSampled ? deckStartHeight : BridgeDeckY;
            // Ramp from the approach road height at z -680 up to +6 m
            // by z -700, flat +6 m from there to the rig deck.
            float t = Mathf.Clamp01((BridgeNorthEnd.y - z) / 20f);
            t = t * t * (3f - 2f * t);
            return Mathf.Lerp(startH, BridgeDeckY, t);
        }

        /// <summary>
        /// True when (x, z) is over a drivable deck/pad, with its top
        /// height in deckY. The bridge strip, rig deck, sky pad and
        /// water pad are all decks; everything else is terrain.
        /// 2026-12-02 (build 17): position-routed — the deck rects
        /// are offset by the world the position stands in (the
        /// Vossk decks are the Terran decks +20,000 m on X).
        /// </summary>
        public static bool TryDeckHeight(float x, float z, out float deckY)
        {
            float offsetX = WorldData.WorldOffsetFor(WorldData.WorldForX(x));
            // Bridge deck strip (a little past both ends so the joins
            // blend with the approach road and the rig deck).
            if (Mathf.Abs(x - offsetX) <= BridgeDeckWidth * 0.5f + 0.2f
                && z <= BridgeNorthEnd.y + 2f && z >= BridgeSouthEnd.y - 2f)
            {
                deckY = BridgeDeckHeightAt(z);
                return true;
            }
            // Rig deck.
            if (Mathf.Abs(x - (RigCentre.x + offsetX)) <= RigDeckHalfSize
                && Mathf.Abs(z - RigCentre.y) <= RigDeckHalfSize)
            {
                deckY = RigDeckY;
                return true;
            }
            // 2026-12-09 (build #307): the Water world's four
            // off-centre rig decks. Without these a vehicle
            // descending onto a North/East/West/FarNorth deck
            // would fall through to the seabed. Guarded to the
            // Water offset so no other world's queries pay for
            // the four TownPos lookups.
            if (offsetX == WorldData.WaterOffsetX)
            {
                for (int i = 0; i < WaterOffCentreRigs.Length; i++)
                {
                    Vector3 rp = WorldData.TownPos(WaterOffCentreRigs[i]);
                    if (Mathf.Abs(x - rp.x) <= RigDeckHalfSize
                        && Mathf.Abs(z - rp.z) <= RigDeckHalfSize)
                    {
                        deckY = RigDeckY;
                        return true;
                    }
                }
            }
            // 2026-12-26 (Jesse): generic-planet rig decks
            // (slot 3) register as decks too -- without this
            // a vehicle descending onto one fell through to
            // the water / seabed instead of docking at the
            // rig, and the arrival deck gate never saw it.
            WorldId deckWorld = WorldData.WorldForX(x);
            if (WorldData.IsGenericPlanetWorld(deckWorld))
            {
                Vector3 grp = WorldData.TownPos(WorldData.GenericTown(deckWorld, 3));
                if (Mathf.Abs(x - grp.x) <= RigDeckHalfSize
                    && Mathf.Abs(z - grp.z) <= RigDeckHalfSize)
                {
                    deckY = RigDeckY;
                    return true;
                }
            }
            // Sky pad (disc).
            float skyDx = x - (SkyStationCentre.x + offsetX);
            float skyDz = z - SkyStationCentre.z;
            if (skyDx * skyDx + skyDz * skyDz <= SkyPadRadius * SkyPadRadius)
            {
                deckY = SkyStationCentre.y;
                return true;
            }
            // Water station pad.
            if (Mathf.Abs(x - (WaterPadCentre.x + offsetX)) <= WaterPadHalfSize
                && Mathf.Abs(z - WaterPadCentre.y) <= WaterPadHalfSize)
            {
                deckY = WaterPadY;
                return true;
            }
            // 2026-11-30 (Jesse: ocean stations on all sides): the
            // eight new stations register their pads in
            // OceanStations (their own file — this hook is the only
            // OceanBuilder edit the station agent needs here; the
            // ocean agent must preserve it when rewriting BuildWater
            // / BuildSeabedExtension).
            if (OceanStations.TryDeckHeight(x, z, out deckY))
            {
                return true;
            }
            deckY = 0f;
            return false;
        }

        /// <summary>
        /// 2026-11-30 (Jesse): y-aware deck test — the deck at
        /// (x, z) counts only when the vehicle is at or above it
        /// (0.5 m tolerance for the ground-follow lerp and the
        /// bridge ramp). A vehicle flying / swimming below a deck
        /// — under the bridge at water level, under the sky pad,
        /// under a floating station pad — falls through to the
        /// terrain / seabed instead of being held up by a deck
        /// overhead. See GroundHeight.At(x, z, y).
        /// </summary>
        public static bool TryDeckHeightAtY(float x, float z, float y, out float deckY)
        {
            if (!TryDeckHeight(x, z, out deckY))
            {
                return false;
            }
            if (y < deckY - 0.5f)
            {
                deckY = 0f;
                return false;
            }
            return true;
        }

        /// <summary>
        /// 2026-12-02 (build #31 — Jesse: Oil Rig plunge): the rig
        /// approach disc — the rig deck (40x40 m at +6 m) plus a
        /// 40 m margin around it, at or above deck height. The
        /// deck only counts in GroundY at y &gt;= deckY - 0.5, so a
        /// vehicle spiralling down just off the deck — the
        /// autopilot's pure-pursuit orbit radius is up to ~37 m
        /// across the roster, wider than the 20 m deck half-size
        /// and the 20 m arrival sphere — would fall straight
        /// through the water plane into a dive instead of landing
        /// (the seabed under the rig is -30000 m). FollowAir uses
        /// this as its descending floor near the rig, so the
        /// descent stops at deck + 2 m and the arrival / landing
        /// finishes on the deck. The 40 m margin contains every
        /// ship's orbit (max ~37 m) with room; the nearest other
        /// dive target, the WaterStation pad at (-150, -950), is
        /// 180 m from the rig centre, so no real dive is blocked.
        /// Below deck height this never fires, so flying under the
        /// deck and diving beside the rig still works. Position-
        /// routed like TryDeckHeight, so the Vossk rig (+20,000 m
        /// X) gets the same disc.
        /// </summary>
        public const float RigApproachMargin = 40f;

        public static bool TryRigApproachHeight(float x, float z, float y, out float deckY)
        {
            float offsetX = WorldData.WorldOffsetFor(WorldData.WorldForX(x));
            float dx = x - (RigCentre.x + offsetX);
            float dz = z - RigCentre.y;
            float r = RigDeckHalfSize + RigApproachMargin;
            if (dx * dx + dz * dz <= r * r && y >= RigDeckY - 0.5f)
            {
                deckY = RigDeckY;
                return true;
            }
            // 2026-12-09 (build #307): the Water world's four
            // off-centre rigs get the same approach disc, so the
            // autopilot's descending floor holds near them too.
            if (offsetX == WorldData.WaterOffsetX && y >= RigDeckY - 0.5f)
            {
                for (int i = 0; i < WaterOffCentreRigs.Length; i++)
                {
                    Vector3 rp = WorldData.TownPos(WaterOffCentreRigs[i]);
                    float rdx = x - rp.x;
                    float rdz = z - rp.z;
                    if (rdx * rdx + rdz * rdz <= r * r)
                    {
                        deckY = RigDeckY;
                        return true;
                    }
                }
            }
            // 2026-12-26 (Jesse): generic-planet rigs get
            // the same approach disc (see TryDeckHeight).
            WorldId approachWorld = WorldData.WorldForX(x);
            if (y >= RigDeckY - 0.5f
                && WorldData.IsGenericPlanetWorld(approachWorld))
            {
                Vector3 grp = WorldData.TownPos(WorldData.GenericTown(approachWorld, 3));
                float gdx = x - grp.x;
                float gdz = z - grp.z;
                if (gdx * gdx + gdz * gdz <= r * r)
                {
                    deckY = RigDeckY;
                    return true;
                }
            }
            deckY = 0f;
            return false;
        }

        /// <summary>
        /// True when the position is over a drivable deck/pad (2D).
        /// The vehicle controller's off-road check: decks count as
        /// road, so there is no x0.75 penalty on the bridge, the rig
        /// deck or either station pad.
        /// </summary>
        public static bool IsOnStructureDeck(Vector3 pos)
        {
            float deckY;
            return TryDeckHeight(pos.x, pos.z, out deckY);
        }

        /// <summary>
        /// True when (x, z) is outside the land rect (WorldData
        /// LandMin/MaxX/Z) — over the ocean on any side, whether
        /// above the water or under it. The fly floor and the
        /// player clamp use this (2D) test; IsInOcean adds the
        /// below-the-surface test for actually being in the water.
        /// 2026-12-02 (build 17): position-routed — the rect is
        /// the world the position stands in.
        /// </summary>
        public static bool IsOutsideLandRect(float x, float z)
        {
            return WorldData.IsOutsideLandRectFor(x, z, WorldData.WorldForX(x));
        }

        public static bool IsOutsideLandRect(Vector3 pos)
        {
            return IsOutsideLandRect(pos.x, pos.z);
        }

        // 2026-12-02 (build 17): the X clamp limits per world —
        // Z limits are identical in both worlds. VehicleController
        // clamps the player to these once outside the land rect.
        // 2026-12-07 (build #246): Mars returns its frozen old
        // rect — the Mars clamp stays at x ±4980, z -2680..4980.
        public static float OceanWestLimitFor(WorldId world) { return world == WorldId.Mars ? MarsOceanWestLimit + WorldData.WorldOffsetFor(world) : OceanWestLimit + WorldData.WorldOffsetFor(world); }
        public static float OceanEastLimitFor(WorldId world) { return world == WorldId.Mars ? MarsOceanEastLimit + WorldData.WorldOffsetFor(world) : OceanEastLimit + WorldData.WorldOffsetFor(world); }
        public static float OceanSouthLimitFor(WorldId world) { return world == WorldId.Mars ? MarsOceanSouthLimit : OceanSouthLimit; }
        public static float OceanNorthLimitFor(WorldId world) { return world == WorldId.Mars ? MarsOceanNorthLimit : OceanNorthLimit; }

        /// <summary>
        /// True when the position is actually in the water: outside
        /// the land rect AND below the surface. (A terrain hollow on
        // land can sit below y -1 — the rect check is what makes it
        // ocean.) South behaviour is unchanged (z < -700 && y < -1).
        /// 2026-12-03 (build #60 — Jesse: water effects in space):
        /// there is no water in space. The moon sits outside the
        /// land rect, so a position under it (y < -1) used to read
        /// as "ocean" and the dive-entry check threw a space flyer
        /// into dive mode 30 km under the Moon Station. Space is
        /// excluded outright (IsInSpace) — the same gate the
        /// underwater fog got in build 17. NPCs never go to space,
        /// so this costs them nothing; OceanFishing's hunt ends
        /// on it too.
        /// </summary>
        public static bool IsInOcean(Vector3 pos)
        {
            // 2026-12-06 (build #186 — Martian Prime): no ocean
            // on Mars — a low flyer over a Mars valley or the outer
            // skirt is over land, never in an ocean. Position-routed
            // so the dive-entry, fishing and sonar readers all get
            // the same answer.
            if (WorldData.WorldForX(pos.x) == WorldId.Mars
                || WorldData.WorldForX(pos.x) == WorldId.Arrakis)
            {
                // Arrakis (build #392 / v384): no ocean there
                // either — a low flyer over the dune ring is
                // over land, never in water.
                return false;
            }
            return !JumpGateSystem.IsInSpace && pos.y < WaterY && IsOutsideLandRect(pos);
        }

        // ------------------------------------------------------------------
        // Hangar environment (per-location outside view — the hangar
        // GLB itself is the same everywhere, and the hangar is placed
        // at the live vehicle, so the real world shows through its
        // open side. The outside view is therefore the location
        // itself: the rig sees the ocean + bridge, the sky station
        // sees the sky + the world below, the water station sees the
        // trench + marine life (with the underwater fog). Vista life
        // is routed near each station so something is always moving
        // outside the doors (see AmbientCreatures).
        //
        // The environment flag lives on HangarView (the jump-gate /
        // space agent's HangarEnvironment enum — Ground / Sky /
        // Space / Underwater; do not redefine it). UpdateEnvironment
        // below sets Sky / Underwater by the same polling pattern
        // as the space agent's StationDockEnvironment; Space is the
        // space agent's, Ground is the towns' + rig's default.
        // HangarView tints its fill lights cool blue when the
        // environment is Underwater (see ApplyEnvironmentLighting).
        // ------------------------------------------------------------------

        // ------------------------------------------------------------------
        // Ocean water
        // ------------------------------------------------------------------
        // 2026-11-30 (Jesse: ocean on all sides): FOUR water
        // quads, one per side of the land rect, at y -1 — same
        // material / scroll / double-sided setup as the old single
        // south quad, 4 draw calls total. Each band's shore edge is
        // tucked 5 m under its beach slope, like the old -705 edge
        // (the berm keeps the beach there at +0.8 m or higher
        // everywhere, so the plane's edge never shows; a -650 edge
        // once showed ponds on land where the raw hills dip below
        // the waterline). Layout (WorldData ocean rect, build #246:
        // 6200 m band, x -9200..9200, z -6900..9200):
        //   South: x -9200..9200,  z -705..-6900
        //   North: x -9200..9200,  z 3005..9200
        //   West:  x -9200..-3005, z -700..3000
        //   East:  x 3005..9200,   z -700..3000
        // The side bands butt-join the south/north bands at z -700 /
        // 3000; the 5 m strips z -705..-700 and 3000..3005 at the
        // corners are beach above the waterline, so no gap shows.
        // UVs are world-proportional (span / 2000) so the noise
        // tile stays ~50 m on every band with the shared 40x scale.
        // 2026-12-02 (build 17): offsetX shifts the band rects to
        // the Vossk ocean; suffix names the Vossk bands.
        // 2026-12-08 (build #257): one water colour per world —
        // Terran blue (0.04, 0.22, 0.45), Vossk green (0.05, 0.35,
        // 0.15), Nivelian blue.
        // 2026-12-12 (build #378 — v370 ocean colours): Jesse —
        // every ocean that is not blue becomes a shade of blue
        // or green, excluding Terran, Vossk and Void (done).
        // The non-blue/green themed oceans (Midorian yellow,
        // Pirate/Kaamo red, Grey grey, Bobolian violet, Ceti
        // orange, Leonid gold, Old Ones magenta, Mercury warm
        // grey, Venus/Jupiter/Saturn tan/brown) are re-tinted
        // below, each a distinct blue/green shade; oceans that
        // were already blue/green (Nivelian, Octopod teal,
        // Occular lime green, Water, Uranus, Neptune, Pluto)
        // and the Terran/Vossk/Vossk2 colours are unchanged.
        // Mars has no ocean (its old ocean ring is land) and
        // Void's surface is lava — neither is touched. Alpha
        // is applied by the caller (WaterSurfaceAlpha).
        private static Color WaterColorFor(WorldId world)
        {
            if (world == WorldId.Vossk)
            {
                return new Color(0.05f, 0.35f, 0.15f);
            }
            if (world == WorldId.Vossk2)
            {
                return new Color(0.05f, 0.35f, 0.15f);
            }
            if (world == WorldId.Nivelian)
            {
                return new Color(0.05f, 0.25f, 0.65f);
            }
            if (world == WorldId.Nivelian2)
            {
                return new Color(0.05f, 0.25f, 0.65f);
            }
            if (world == WorldId.Midorian)
            {
                return new Color(0.10f, 0.50f, 0.35f);
            }
            if (world == WorldId.Midorian2)
            {
                return new Color(0.10f, 0.50f, 0.35f);
            }
            if (world == WorldId.Pirate)
            {
                return new Color(0.08f, 0.20f, 0.50f);
            }
            if (world == WorldId.Pirate2)
            {
                return new Color(0.08f, 0.20f, 0.50f);
            }
            // 2026-12-08 (build #260): one water colour per new
            // world — each world's canonical colour (design #260
            // §7): Octopod teal #17B6C4, Occular lime #8FD400.
            // 2026-12-12 (build #378 — v370 ocean colours): Grey,
            // Bobolian, Ceti, Leonid and Old Ones re-tinted to
            // blue/green shades (see WaterColorFor header).
            if (world == WorldId.Octopod)
            {
                return new Color(0.09f, 0.55f, 0.60f);
            }
            if (world == WorldId.Grey)
            {
                return new Color(0.22f, 0.35f, 0.48f);
            }
            if (world == WorldId.Bobolian)
            {
                return new Color(0.12f, 0.22f, 0.68f);
            }
            if (world == WorldId.Ceti)
            {
                return new Color(0.05f, 0.45f, 0.70f);
            }
            if (world == WorldId.Leonid)
            {
                return new Color(0.15f, 0.62f, 0.30f);
            }
            if (world == WorldId.Occular)
            {
                return new Color(0.45f, 0.65f, 0.05f);
            }
            if (world == WorldId.OldOnes)
            {
                return new Color(0.04f, 0.42f, 0.38f);
            }
            // 2026-12-08 (build #264): Kaamo water.
            // 2026-12-12 (build #378 — v370 ocean colours): dark
            // navy blue (was dark red #7A0C14).
            if (world == WorldId.Kaamo)
            {
                return new Color(0.03f, 0.12f, 0.32f);
            }
            // 2026-12-08 (build #266): Water water — deep water
            // blue to match the theme (#0E3042, design #266 §7,
            // ~201 deg, measured from the jumpgate image).
            if (world == WorldId.Water)
            {
                return new Color(0.05f, 0.19f, 0.26f);
            }
            // 2026-12-12 (build #377 — Sol planet worlds): themed water.
            // 2026-12-12 (build #378 — v370 ocean colours): Mercury,
            // Venus, Jupiter and Saturn re-tinted blue/green;
            // Uranus, Neptune and Pluto were already blue.
            if (world == WorldId.Mercury)
            {
                return new Color(0.18f, 0.32f, 0.42f);
            }
            if (world == WorldId.Venus)
            {
                // Build 372: greener acid-teal (still blue/green
                // per v370) to sit under the yellow haze.
                return new Color(0.20f, 0.62f, 0.48f);
            }
            if (world == WorldId.Jupiter)
            {
                return new Color(0.10f, 0.35f, 0.65f);
            }
            if (world == WorldId.Saturn)
            {
                return new Color(0.30f, 0.65f, 0.50f);
            }
            if (world == WorldId.Uranus)
            {
                // Build 372: paler cyan, matching the ice.
                return new Color(0.35f, 0.72f, 0.75f);
            }
            if (world == WorldId.Neptune)
            {
                // Build 372: deeper blue, matching the disc.
                return new Color(0.05f, 0.14f, 0.58f);
            }
            if (world == WorldId.Pluto)
            {
                // Build 372: pale icy blue, matching the plains.
                return new Color(0.55f, 0.65f, 0.72f);
            }
            // 2026-12-15 (build #390 — Dune system): Dune oceans
            // are blue/green shades like every post-v370 ocean —
            // deliberately NOT the planet accent (an amber or
            // grey ocean would break the v370 rule). The shade
            // walks deep blue -> emerald across each block of
            // six planets and brightens per block, so all 24
            // differ while red stays the minor channel.
            if (WorldData.IsGenericPlanetWorld(world))
            {
                int duneIndex = WorldData.GenericIndex(world);
                float t = (duneIndex % 6) / 5f;
                Color shade = Color.Lerp(new Color(0.04f, 0.22f, 0.50f),
                    new Color(0.08f, 0.55f, 0.32f), t);
                float bright = 0.85f + 0.10f * (duneIndex / 6);
                return new Color(Mathf.Min(shade.r * bright, 1f),
                    Mathf.Min(shade.g * bright, 1f),
                    Mathf.Min(shade.b * bright, 1f));
            }
            return new Color(0.04f, 0.22f, 0.45f);
        }

        private void BuildWater(float offsetX, string nameSuffix)
        {
            // 2026-12-02 (galaxy map, build 21 — Vossk green theme):
            // the Vossk ocean is green water, same recipe.
            // 2026-12-08 (build #257, design §7 trap #2): the old
            // form inferred the world as offsetX==0 ? Terran :
            // Vossk — a hardcoded binary that broke for a third+
            // water world (every new ocean read green). Route by
            // WorldForX now, so each world gets its own water.
            WorldId world = WorldData.WorldForX(offsetX);
            Color waterColor = WaterColorFor(world);
            // Build #117: transparent surface so the water creatures
            // below it are visible from above. Same transparent
            // recipe as WorldMaterials.GetTransparentUnlit, kept on
            // URP Lit (not Unlit) so the specular shimmer and the
            // noise texture still read as a water surface: _Surface 1
            // (Transparent), normal alpha blend, no depth write (the
            // opaque creatures/seabed behind it must win the depth
            // test), Transparent render queue so it draws after the
            // opaque pass and blends over them. The RGB stays the
            // same blue/green — only the alpha drops to
            // WaterSurfaceAlpha, so the ocean still reads as ocean.
            // _Cull stays 0 (double-sided): the surface must read
            // from below too (the player dives under it).
            waterColor.a = WaterSurfaceAlpha;
            Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", waterColor);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.SetFloat("_Metallic", 0.1f);
            mat.SetFloat("_Smoothness", 0.85f);
            // Double-sided: the surface must read from below too
            // (the player dives under it).
            mat.SetInt("_Cull", 0);
            Texture2D noise = BuildNoiseTexture(64, 1337);
            mat.SetTexture("_BaseMap", noise);
            // Subtle tiling: each noise tile ~50 m, so the shimmer
            // reads as water texture, not a repeating pattern.
            mat.mainTextureScale = new Vector2(40f, 40f);
            if (world == WorldId.Terran)
            {
                waterMaterial = mat;
            }
            else if (world == WorldId.Vossk)
            {
                waterMaterialVossk = mat;
            }
            else if (world == WorldId.Nivelian)
            {
                waterMaterialNivelian = mat;
            }
            else if (world == WorldId.Midorian)
            {
                waterMaterialMidorian = mat;
            }
            else if (world == WorldId.Pirate)
            {
                waterMaterialPirate = mat;
            }
            // 2026-12-08 (build #260): one material instance per
            // new world, so Update scrolls all twelve oceans. The
            // world itself already routes by WorldForX (build #257
            // fixed the old offsetX==0 ? Terran : Vossk binary) —
            // no routing change here, only storage.
            else if (world == WorldId.Octopod)
            {
                waterMaterialOctopod = mat;
            }
            else if (world == WorldId.Grey)
            {
                waterMaterialGrey = mat;
            }
            else if (world == WorldId.Bobolian)
            {
                waterMaterialBobolian = mat;
            }
            else if (world == WorldId.Ceti)
            {
                waterMaterialCeti = mat;
            }
            else if (world == WorldId.Leonid)
            {
                waterMaterialLeonid = mat;
            }
            else if (world == WorldId.Occular)
            {
                waterMaterialOccular = mat;
            }
            else if (world == WorldId.OldOnes)
            {
                waterMaterialOldOnes = mat;
            }
            else if (world == WorldId.Kaamo)
            {
                waterMaterialKaamo = mat;
            }
            // 2026-12-08 (build #266): the Water ocean.
            else if (world == WorldId.Water)
            {
                waterMaterialWater = mat;
            }
            // 2026-12-09 (build #307): one material instance per
            // copy world (source world's colour).
            else if (world == WorldId.Vossk2)
            {
                waterMaterialVossk2 = mat;
            }
            else if (world == WorldId.Nivelian2)
            {
                waterMaterialNivelian2 = mat;
            }
            else if (world == WorldId.Midorian2)
            {
                waterMaterialMidorian2 = mat;
            }
            else if (world == WorldId.Pirate2)
            {
                waterMaterialPirate2 = mat;
            }
            // 2026-12-12 (build #377 — Sol planet worlds)
            else if (world == WorldId.Mercury)
            {
                waterMaterialMercury = mat;
            }
            else if (world == WorldId.Venus)
            {
                waterMaterialVenus = mat;
            }
            else if (world == WorldId.Jupiter)
            {
                waterMaterialJupiter = mat;
            }
            else if (world == WorldId.Saturn)
            {
                waterMaterialSaturn = mat;
            }
            else if (world == WorldId.Uranus)
            {
                waterMaterialUranus = mat;
            }
            else if (world == WorldId.Neptune)
            {
                waterMaterialNeptune = mat;
            }
            else if (world == WorldId.Pluto)
            {
                waterMaterialPluto = mat;
            }
            else if (world == WorldId.Earth)
            {
                waterMaterialEarth = mat;
            }
            // 2026-12-15 (build #390 — Dune system): per-planet
            // storage so Update scrolls every built Dune ocean.
            else if (WorldData.IsGenericPlanetWorld(world))
            {
                waterMaterialsDune[WorldData.GenericIndex(world)] = mat;
            }

            // 2026-12-08 (build #266 — Water World, marker
            // WaterBuildWater): the ocean IS the world — there is
            // no land rect inside it, so there is no land mask to
            // cut the four bands around. One band covers the whole
            // ocean rect (x -9200..9200, z -6900..9200) instead of
            // the four bands below, which tile around the land
            // rect and would leave the whole middle of the Water
            // World with no water surface. The BuildWater call
            // for Water is explicit (BuildWaterWorld below) — the
            // per-world table the design §7 wants, not a
            // Terran/Vossk binary.
            if (world == WorldId.Water)
            {
                BuildWaterBand("OceanWater", WorldData.OceanMinX + offsetX, WorldData.OceanMaxX + offsetX, WorldData.OceanMinZ, WorldData.OceanMaxZ, mat);
                return;
            }
            BuildWaterBand("OceanSouth" + nameSuffix, WorldData.OceanMinX + offsetX, WorldData.OceanMaxX + offsetX, OceanSouthEdge, -705f, mat);
            BuildWaterBand("OceanNorth" + nameSuffix, WorldData.OceanMinX + offsetX, WorldData.OceanMaxX + offsetX, 3005f, WorldData.OceanMaxZ, mat);
            BuildWaterBand("OceanWest" + nameSuffix, WorldData.OceanMinX + offsetX, -3005f + offsetX, WorldData.LandMinZ, WorldData.LandMaxZ, mat);
            BuildWaterBand("OceanEast" + nameSuffix, 3005f + offsetX, WorldData.OceanMaxX + offsetX, WorldData.LandMinZ, WorldData.LandMaxZ, mat);
        }

        // One water quad over (xMin..xMax, zMin..zMax) at WaterY.
        // Double-sided, so the winding does not matter.
        private void BuildWaterBand(string name, float xMin, float xMax, float zMin, float zMax, Material material)
        {
            Mesh mesh = new Mesh();
            mesh.name = name;
            Vector3[] verts = new Vector3[]
            {
                new Vector3(xMin, WaterY, zMin),
                new Vector3(xMax, WaterY, zMin),
                new Vector3(xMin, WaterY, zMax),
                new Vector3(xMax, WaterY, zMax),
            };
            mesh.SetVertices(verts);
            mesh.SetTriangles(new int[] { 0, 2, 1, 1, 2, 3 }, 0);
            // World-proportional UVs: u/v span = band size / 2000,
            // so with the shared 40x texture scale the noise tile
            // is ~50 m on every band, as on the old south quad.
            float uSpan = (xMax - xMin) / 2000f;
            float vSpan = (zMax - zMin) / 2000f;
            mesh.SetUVs(0, new Vector2[]
            {
                new Vector2(0f, 0f), new Vector2(uSpan, 0f),
                new Vector2(0f, vSpan), new Vector2(uSpan, vSpan),
            });
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            WorldOrigin.AnchorBakedGeometry(go); // #408
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        // 2026-11-30 (Jesse: ocean on all sides): FOUR seabed
        // meshes, one per side, built from the same
        // TerrainGenerator.SampleHeight pure function — the trench
        // closing over z -970..-1010, the -25 m shelf and the
        // station bowls come along for free. The terrain mesh only
        // covers x -3300..3300, z -1000..3300 (300 m of shelf past
        // each shore), so each band starts exactly at the terrain
        // edge, as the south band always did (its only seam is the
        // heightmap's 0.46 m quantisation, invisible 30 km down in
        // 55 m fog): South z -1000..-6900, North z 3300..9200,
        // West x -9200..-3300, East x 3300..9200; the side bands
        // span z -1000..3300, so the four bands tile the whole
        // ocean rect with no gaps and no overlaps. Dark blue-grey,
        // near-black at depth — a floor to catch the dive, not a
        // vista. 4 draw calls (one per band).
        // 2026-12-07 (build #246): the grid is 100 m, not the
        // old 7.8 m terrain density. The bands start 300 m past
        // each shore, and OceanCarve's drop-off completes at
        // 150 m out — so every point in the bands is flat
        // -30000 m floor (the trench lives in the terrain mesh,
        // the station bowls are no-ops where the floor is already
        // deeper than their target), and a 100 m grid samples a
        // flat plane exactly. At 7.8 m the 5x ocean would need
        // 4.4M seabed verts (~247 MB); at 100 m it is ~27k.
        // 2026-12-02 (build 17): offsetX shifts the band rects to
        // the Vossk ocean; the heights sample SampleHeight at world
        // coords, which routes by position to the Vossk copy.
        private void BuildSeabedExtension(float offsetX, string nameSuffix)
        {
            // 2026-12-05 (build #146 — Void homeworld): position-
            // routed, so the Void seabed (offset +40,000) reads
            // Void, not Vossk. Terran/Vossk are unchanged (their
            // offsets route to the same worlds as before). The
            // seabed colour still goes through ThemeColor, which
            // rotates Void colours toward green until #147 makes
            // it pink-aware — invisible under the opaque lava.
            WorldId world = WorldData.WorldForX(offsetX);
            BuildSeabedBand("OceanSeabedSouth" + nameSuffix, WorldData.OceanMinX + offsetX, WorldData.OceanMaxX + offsetX, OceanSouthEdge, -1000f, world);
            BuildSeabedBand("OceanSeabedNorth" + nameSuffix, WorldData.OceanMinX + offsetX, WorldData.OceanMaxX + offsetX, 3300f, WorldData.OceanMaxZ, world);
            BuildSeabedBand("OceanSeabedWest" + nameSuffix, WorldData.OceanMinX + offsetX, -3300f + offsetX, -1000f, 3300f, world);
            BuildSeabedBand("OceanSeabedEast" + nameSuffix, 3300f + offsetX, WorldData.OceanMaxX + offsetX, -1000f, 3300f, world);
        }

        // One seabed mesh over (xMin..xMax, zMin..zMax), sampled
        // from TerrainGenerator.SampleHeight at a 100 m grid
        // (see the BuildSeabedExtension note — the band region
        // is flat -30000 m floor, so the coarse grid is exact).
        // Winding faces +Y (up): rows run zMin -> zMax (z increases
        // with r), so (a, d, b) / (b, d, e) is the up-facing pair —
        // the same diagonal the old south mesh used, which ran its
        // rows the other way (z -1000 -> -2700) with (a, b, d) /
        // (b, e, d). IndexFormat.UInt32: the south/north bands are
        // ~11k verts at the 100 m grid (they were ~281k at 7.8 m).
        private void BuildSeabedBand(string name, float xMin, float xMax, float zMin, float zMax, WorldId world)
        {
            int cols = Mathf.RoundToInt((xMax - xMin) / 100f) + 1;
            int rows = Mathf.RoundToInt((zMax - zMin) / 100f) + 1;
            float stepX = (xMax - xMin) / (cols - 1);
            float stepZ = (zMax - zMin) / (rows - 1);
            Vector3[] verts = new Vector3[cols * rows];
            Vector2[] uvs = new Vector2[cols * rows];
            for (int r = 0; r < rows; r++)
            {
                float z = zMin + stepZ * r;
                for (int c = 0; c < cols; c++)
                {
                    float x = xMin + stepX * c;
                    int i = r * cols + c;
                    verts[i] = new Vector3(x, TerrainGenerator.SampleHeight(x, z), z);
                    uvs[i] = new Vector2((x - xMin) / (xMax - xMin), (z - zMin) / (zMax - zMin));
                }
            }
            int[] tris = new int[(cols - 1) * (rows - 1) * 6];
            int t = 0;
            for (int r = 0; r < rows - 1; r++)
            {
                for (int c = 0; c < cols - 1; c++)
                {
                    int a = r * cols + c;
                    int b = a + 1;
                    int d = a + cols;
                    int e = d + 1;
                    tris[t++] = a;
                    tris[t++] = d;
                    tris[t++] = b;
                    tris[t++] = b;
                    tris[t++] = d;
                    tris[t++] = e;
                }
            }
            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            WorldOrigin.AnchorBakedGeometry(go); // #408
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial =
                WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.08f, 0.10f, 0.13f), world), 0.05f, 0.4f);
        }

        private static Texture2D BuildNoiseTexture(int size, int seed)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            System.Random rng = new System.Random(seed);
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float v = 0.75f + (float)rng.NextDouble() * 0.25f;
                pixels[i] = new Color(v, v, v, 1f);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // 2026-12-05 (build #161 — Void homeworld look, Jesse's
        // reference image): the lava's purple + pink-vein texture.
        // Deep purple base, magenta mottling, hot-pink peaks, and a
        // pink vein network where the combined noise crosses 0.5 —
        // the same colours the reference image's lava half wears
        // (sampled: base median (0.45,0.16,0.61), pink (0.65,0.24,
        // 0.75), veins hot pink). Tileable in both axes
        // (periodic lattice noise, see LavaNoise), so the 40x40
        // repeat shows no seams. The texture drives the albedo and
        // the emission map together (see BuildLava).
        // 2026-12-06 (build #173): the veins were light cyan-blue
        // in #161; Jesse asked for all Void light blue to go pink.
        private static Texture2D BuildLavaVeinTexture(int size, int seed)
        {
            // 2026-12-05 (build #165): mipmaps on — the texture is
            // now also a terrain layer (200 m tiles), where the
            // sampler needs them; it also softens the 40x40 lava
            // sea repeat at distance. Mip 0 pixels unchanged.
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    float n1 = LavaNoise(u * 6f, v * 6f, 6, seed);
                    float n2 = LavaNoise(u * 13f, v * 13f, 13, seed + 7);
                    float n = 0.65f * n1 + 0.35f * n2;
                    // Base: deep purple -> magenta by the low octave,
                    // hot pink where the high octave peaks.
                    Color c = Color.Lerp(new Color(0.23f, 0.07f, 0.38f),
                        new Color(0.50f, 0.15f, 0.62f), Mathf.Clamp01(n1 * 1.2f));
                    if (n2 > 0.72f)
                    {
                        c = Color.Lerp(c, new Color(0.72f, 0.28f, 0.80f),
                            Mathf.Clamp01((n2 - 0.72f) * 4f));
                    }
                    // Veins: ridges where the combined noise crosses
                    // 0.5 — thin bright pink lines (build #173; cyan
                    // in #161, like the image).
                    float ridge = 1f - Mathf.Abs(2f * n - 1f);
                    float vein = Mathf.SmoothStep(0.80f, 0.95f, ridge);
                    c = Color.Lerp(c, new Color(1.00f, 0.25f, 0.75f), vein);
                    pixels[y * size + x] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // 2026-12-05 (build #165): the lava-vein texture is also
        // the Void lava ground layer in TerrainGenerator — same
        // veins on the ground as on the sea. The private method
        // above keeps its exact signature (build161 V18 pins it);
        // this wrapper is the cross-class entry point.
        internal static Texture2D BuildLavaVeinTextureForTerrain(int size, int seed)
        {
            return BuildLavaVeinTexture(size, seed);
        }

        // Tileable value noise: the lattice wraps every `period`
        // cells, so a texture built from it tiles seamlessly at any
        // repeat. `x` / `y` are in cell units; `period` must divide
        // the frequency (BuildLavaVeinTexture passes 6 and 13).
        private static float LavaNoise(float x, float y, int period, int seed)
        {
            int xi = Mathf.FloorToInt(x);
            int yi = Mathf.FloorToInt(y);
            float xf = x - xi;
            float yf = y - yi;
            float a = LavaHash(xi % period, yi % period, seed);
            float b = LavaHash((xi + 1) % period, yi % period, seed);
            float c = LavaHash(xi % period, (yi + 1) % period, seed);
            float d = LavaHash((xi + 1) % period, (yi + 1) % period, seed);
            float sx = xf * xf * (3f - 2f * xf);
            float sy = yf * yf * (3f - 2f * yf);
            return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
        }

        private static float LavaHash(int x, int y, int seed)
        {
            int h = (x + seed * 57) * 374761393 + y * 668265263;
            h = (h ^ (h >> 13)) * 1274126177;
            h = h ^ (h >> 16);
            return (h & 0x7fffffff) / (float)0x7fffffff;
        }

        // ------------------------------------------------------------------
        // Bridge (deck + glow + guardrails + piers)
        // ------------------------------------------------------------------
        private void BuildBridge(float offsetX, string nameSuffix)
        {
            // 2026-12-08 (build #257): the old form inferred the
            // world as offsetX==0 ? Terran : Vossk — same binary
            // trap as BuildWater (see there). Route by WorldForX.
            WorldId world = WorldData.WorldForX(offsetX);
            // Deck samples every 10 m from the approach road end to
            // the rig deck edge, Y from BridgeDeckHeightAt (ramp then
            // flat +6 m).
            List<Vector3> samples = new List<Vector3>();
            float length = BridgeNorthEnd.y - BridgeSouthEnd.y; // 150 m
            int steps = Mathf.RoundToInt(length / 10f);
            for (int i = 0; i <= steps; i++)
            {
                float z = BridgeNorthEnd.y - i * (length / steps);
                samples.Add(new Vector3(offsetX, BridgeDeckHeightAt(z), z));
            }
            BuildDeckRibbon(samples, BridgeDeckWidth, "BridgeDeck" + nameSuffix, WorldMaterials.RoadAsphaltFor(world));
            BuildDeckGlow(samples, BridgeDeckWidth, nameSuffix, world);
            BuildDeckRails(samples, BridgeDeckWidth, nameSuffix, world);
            BuildDeckSlab(samples, BridgeDeckWidth, nameSuffix, world);
            BuildPiers(samples, nameSuffix, world);
        }

        // Flat ribbon along explicit (x, y, z) samples — the deck is
        // NOT terrain-following (it holds its own height over the sea).
        private void BuildDeckRibbon(List<Vector3> samples, float width, string name, Material material)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            List<Vector2> uvs = new List<Vector2>();
            for (int i = 0; i < samples.Count; i++)
            {
                Vector3 p = samples[i];
                Vector3 next = samples[Mathf.Min(i + 1, samples.Count - 1)];
                Vector3 prev = samples[Mathf.Max(i - 1, 0)];
                Vector3 dir = next - prev;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.0001f)
                {
                    dir = Vector3.forward;
                }
                dir.Normalize();
                Vector3 perp = new Vector3(-dir.z, 0f, dir.x) * (width * 0.5f);
                int baseIndex = verts.Count;
                verts.Add(p - perp);
                verts.Add(p + perp);
                uvs.Add(new Vector2(0f, i));
                uvs.Add(new Vector2(1f, i));
                if (i > 0)
                {
                    int prevBase = baseIndex - 2;
                    tris.Add(prevBase);
                    tris.Add(prevBase + 1);
                    tris.Add(baseIndex);
                    tris.Add(prevBase + 1);
                    tris.Add(baseIndex + 1);
                    tris.Add(baseIndex);
                }
            }
            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            WorldOrigin.AnchorBakedGeometry(go); // #408
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        // Neon edge lines on the deck (same double-line recipe as the
        // road glow, at the deck height + 0.03 m).
        private void BuildDeckGlow(List<Vector3> samples, float width, string nameSuffix, WorldId world)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            List<Vector2> uvs = new List<Vector2>();
            float[] offsets = new float[]
            {
                -(width * 0.5f - 0.35f), width * 0.5f - 0.35f,
            };
            foreach (float offset in offsets)
            {
                for (int i = 0; i < samples.Count; i++)
                {
                    Vector3 p = samples[i];
                    Vector3 next = samples[Mathf.Min(i + 1, samples.Count - 1)];
                    Vector3 prev = samples[Mathf.Max(i - 1, 0)];
                    Vector3 dir = next - prev;
                    dir.y = 0f;
                    if (dir.sqrMagnitude < 0.0001f)
                    {
                        dir = Vector3.forward;
                    }
                    dir.Normalize();
                    Vector3 perp = new Vector3(-dir.z, 0f, dir.x);
                    Vector3 left = p + perp * (offset - 0.125f) + Vector3.up * 0.03f;
                    Vector3 right = p + perp * (offset + 0.125f) + Vector3.up * 0.03f;
                    int baseIndex = verts.Count;
                    verts.Add(left);
                    verts.Add(right);
                    uvs.Add(new Vector2(0f, i));
                    uvs.Add(new Vector2(1f, i));
                    if (i > 0)
                    {
                        int prevBase = baseIndex - 2;
                        tris.Add(prevBase);
                        tris.Add(prevBase + 1);
                        tris.Add(baseIndex);
                        tris.Add(prevBase + 1);
                        tris.Add(baseIndex + 1);
                        tris.Add(baseIndex);
                    }
                }
            }
            Mesh mesh = new Mesh();
            mesh.name = "BridgeDeckGlow" + nameSuffix;
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GameObject go = new GameObject("BridgeDeckGlow" + nameSuffix);
            go.transform.SetParent(transform, false);
            WorldOrigin.AnchorBakedGeometry(go); // #408
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = WorldMaterials.NeonBlueFor(world);
        }

        // Guardrails on the deck edges (vertical ribbons, 0.9 m tall,
        // both windings so they read from either side) + a neon strip
        // on the inner face.
        private void BuildDeckRails(List<Vector3> samples, float width, string nameSuffix, WorldId world)
        {
            List<Vector3> railVerts = new List<Vector3>();
            List<int> railTris = new List<int>();
            List<Vector2> railUvs = new List<Vector2>();
            List<Vector3> neonVerts = new List<Vector3>();
            List<int> neonTris = new List<int>();
            List<Vector2> neonUvs = new List<Vector2>();
            foreach (float side in new float[] { -(width * 0.5f - 0.2f), width * 0.5f - 0.2f })
            {
                for (int i = 1; i < samples.Count; i++)
                {
                    Vector3 a = samples[i - 1];
                    Vector3 b = samples[i];
                    Vector3 dir = b - a;
                    dir.y = 0f;
                    if (dir.sqrMagnitude < 0.0001f)
                    {
                        dir = Vector3.forward;
                    }
                    dir.Normalize();
                    Vector3 perp = new Vector3(-dir.z, 0f, dir.x);
                    Vector3 a0 = a + perp * side + Vector3.up * 0.3f;
                    Vector3 a1 = a + perp * side + Vector3.up * 1.1f;
                    Vector3 b0 = b + perp * side + Vector3.up * 0.3f;
                    Vector3 b1 = b + perp * side + Vector3.up * 1.1f;
                    AddWallQuad(railVerts, railTris, railUvs, a0, a1, b0, b1);
                    float nSide = side + (side > 0f ? -0.12f : 0.12f);
                    Vector3 na0 = a + perp * nSide + Vector3.up * 0.55f;
                    Vector3 na1 = a + perp * nSide + Vector3.up * 0.7f;
                    Vector3 nb0 = b + perp * nSide + Vector3.up * 0.55f;
                    Vector3 nb1 = b + perp * nSide + Vector3.up * 0.7f;
                    AddWallQuad(neonVerts, neonTris, neonUvs, na0, na1, nb0, nb1);
                }
            }
            Mesh railMesh = new Mesh();
            railMesh.name = "BridgeRails" + nameSuffix;
            railMesh.SetVertices(railVerts);
            railMesh.SetTriangles(railTris, 0);
            railMesh.SetUVs(0, railUvs);
            railMesh.RecalculateNormals();
            railMesh.RecalculateBounds();
            GameObject railObject = new GameObject("BridgeRails" + nameSuffix);
            railObject.transform.SetParent(transform, false);
            WorldOrigin.AnchorBakedGeometry(railObject); // #408
            railObject.AddComponent<MeshFilter>().sharedMesh = railMesh;
            railObject.AddComponent<MeshRenderer>().sharedMaterial = WorldMaterials.ArchSilverFor(world);
            Mesh neonMesh = new Mesh();
            neonMesh.name = "BridgeRailNeon" + nameSuffix;
            neonMesh.SetVertices(neonVerts);
            neonMesh.SetTriangles(neonTris, 0);
            neonMesh.SetUVs(0, neonUvs);
            neonMesh.RecalculateNormals();
            neonMesh.RecalculateBounds();
            GameObject neonObject = new GameObject("BridgeRailNeon" + nameSuffix);
            neonObject.transform.SetParent(transform, false);
            WorldOrigin.AnchorBakedGeometry(neonObject); // #408
            neonObject.AddComponent<MeshFilter>().sharedMesh = neonMesh;
            neonObject.AddComponent<MeshRenderer>().sharedMaterial = WorldMaterials.NeonBlueFor(world);
        }

        // Deck slab: one box per 10 m segment, 0.8 m thick under the
        // ribbon, so the deck reads as a solid structure from the
        // side and from the water — not a paper strip.
        private void BuildDeckSlab(List<Vector3> samples, float width, string nameSuffix, WorldId world)
        {
            List<Matrix4x4> boxes = new List<Matrix4x4>();
            for (int i = 1; i < samples.Count; i++)
            {
                Vector3 a = samples[i - 1];
                Vector3 b = samples[i];
                Vector3 mid = (a + b) * 0.5f;
                float len = Vector3.Distance(a, b);
                boxes.Add(Matrix4x4.TRS(
                    new Vector3(mid.x, mid.y - 0.45f, mid.z),
                    Quaternion.identity, new Vector3(width, 0.8f, len + 0.2f)));
            }
            PropMeshUtil.CreateCombined("BridgeSlab" + nameSuffix, transform, PropMeshUtil.Cube,
                boxes, WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.32f, 0.34f, 0.38f), world), 0.3f, 0.6f), false);
        }

        // Support piers: cylinders from the seabed up to the slab
        // underside, every ~25 m. The seabed under the bridge is the
        // gentle -8..-25 m shelf (the trench is at x -150, clear of
        // the bridge), so piers are 15-30 m tall.
        private void BuildPiers(List<Vector3> samples, string nameSuffix, WorldId world)
        {
            List<Matrix4x4> piers = new List<Matrix4x4>();
            for (int i = 2; i < samples.Count - 1; i += 2)
            {
                Vector3 p = samples[i];
                if (p.z > -710f)
                {
                    continue; // Still over the beach — no pier needed.
                }
                float seabed = TerrainGenerator.SampleHeight(p.x, p.z);
                // 2026-12-01 (Jesse: 25% beach): past the shelf
                // the seabed drops to -30000 m — the pier stops
                // at PierLegMaxDepth instead of chasing the abyss.
                float baseY = Mathf.Max(seabed, -PierLegMaxDepth);
                float top = p.y - 0.8f;
                float height = top - baseY;
                if (height < 2f)
                {
                    continue;
                }
                piers.Add(Matrix4x4.TRS(
                    new Vector3(p.x, baseY + height * 0.5f, p.z),
                    Quaternion.identity, new Vector3(2.4f, height, 2.4f)));
            }
            PropMeshUtil.CreateCombined("BridgePiers" + nameSuffix, transform, PropMeshUtil.Cylinder,
                piers, WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.32f, 0.34f, 0.38f), world), 0.3f, 0.6f), false);
        }

        // One vertical quad (a0-a1-b1-b0) with both windings (same
        // recipe as RoadBuilder.AddWallQuad — duplicated here so the
        // bridge does not depend on RoadBuilder internals).
        private static void AddWallQuad(List<Vector3> verts, List<int> tris, List<Vector2> uvs,
            Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1)
        {
            int baseIndex = verts.Count;
            verts.Add(a0);
            verts.Add(a1);
            verts.Add(b0);
            verts.Add(b1);
            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(0f, 1f));
            uvs.Add(new Vector2(1f, 0f));
            uvs.Add(new Vector2(1f, 1f));
            tris.Add(baseIndex);
            tris.Add(baseIndex + 1);
            tris.Add(baseIndex + 2);
            tris.Add(baseIndex + 1);
            tris.Add(baseIndex + 3);
            tris.Add(baseIndex + 2);
            tris.Add(baseIndex);
            tris.Add(baseIndex + 2);
            tris.Add(baseIndex + 1);
            tris.Add(baseIndex + 1);
            tris.Add(baseIndex + 2);
            tris.Add(baseIndex + 3);
        }

        // ------------------------------------------------------------------
        // Oil rig
        // ------------------------------------------------------------------
        private void BuildRig(float offsetX, string nameSuffix, TownId rigTown)
        {
            // 2026-12-02 (galaxy map, build 21 — Vossk green theme):
            // the rig's neon / beacons / flare follow this world's theme.
            WorldId world = WorldData.WorldOf(rigTown);
            GameObject rigRoot = new GameObject("OilRig" + nameSuffix);
            // 2026-12-09 (build #307 — Water rigs): cx/cz come
            // from TownPos(rigTown), not RigCentre — for every
            // existing world TownPos IS OilRigPos + offset (==
            // RigCentre + offsetX), so their rigs are
            // byte-identical; the Water world's five rigs sit at
            // five different TownPos positions, so a RigCentre
            // build would have stacked all five on the centre
            // spot. (offsetX is now unused here — the position
            // already carries the offset; the signature is kept
            // so the 16 existing call sites do not change.)
            Vector3 rigPos = WorldData.TownPos(rigTown);
            float cx = rigPos.x;
            float cz = rigPos.z;
            rigRoot.transform.SetParent(transform, false);
            WorldOrigin.AnchorBakedGeometry(rigRoot); // #408

            // Deck slab 40 x 40 m, top at +6 m.
            List<Matrix4x4> deck = new List<Matrix4x4>();
            deck.Add(Matrix4x4.TRS(
                new Vector3(cx, RigDeckY - 1.5f, cz),
                Quaternion.identity, new Vector3(40f, 3f, 40f)));
            PropMeshUtil.CreateCombined("RigDeck" + nameSuffix, rigRoot.transform, PropMeshUtil.Cube,
                deck, WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.25f, 0.27f, 0.31f), world), 0.4f, 0.6f), false);

            // Legs: 4 cylinders at the deck corners, down to the seabed.
            List<Matrix4x4> legs = new List<Matrix4x4>();
            foreach (float sx in new float[] { -16f, 16f })
            {
                foreach (float sz in new float[] { -16f, 16f })
                {
                    float lx = cx + sx;
                    float lz = cz + sz;
                    float seabed = TerrainGenerator.SampleHeight(lx, lz);
                    // 2026-12-01 (Jesse: 25% beach): the rig sits
                    // over the drop-off — its legs stop at
                    // PierLegMaxDepth instead of chasing the abyss.
                    float baseY = Mathf.Max(seabed, -PierLegMaxDepth);
                    float top = RigDeckY - 3f;
                    float height = top - baseY;
                    legs.Add(Matrix4x4.TRS(
                        new Vector3(lx, baseY + height * 0.5f, lz),
                        Quaternion.identity, new Vector3(3f, height, 3f)));
                }
            }
            PropMeshUtil.CreateCombined("RigLegs" + nameSuffix, rigRoot.transform, PropMeshUtil.Cylinder,
                legs, WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.30f, 0.32f, 0.36f), world), 0.5f, 0.5f), false);

            // Derrick on its own platform east of the deck (kept off
            // the deck so the hangar view never clips it): stacked
            // boxes 30 m tall + an emissive flare at the top.
            // Platform 10 x 10 m on two legs, centred (28, -850).
            float platX = cx + 28f;
            float platZ = cz;
            float platSeabed = TerrainGenerator.SampleHeight(platX, platZ);
            // 2026-12-01 (Jesse: 25% beach): the platform sits
            // over the drop-off — its legs stop at
            // PierLegMaxDepth instead of chasing the abyss.
            platSeabed = Mathf.Max(platSeabed, -PierLegMaxDepth);
            List<Matrix4x4> plat = new List<Matrix4x4>();
            plat.Add(Matrix4x4.TRS(new Vector3(platX, RigDeckY - 1f, platZ),
                Quaternion.identity, new Vector3(10f, 2f, 10f)));
            PropMeshUtil.CreateCombined("RigDerrickPlatform" + nameSuffix, rigRoot.transform, PropMeshUtil.Cube,
                plat, WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.25f, 0.27f, 0.31f), world), 0.4f, 0.6f), false);
            List<Matrix4x4> platLegs = new List<Matrix4x4>();
            foreach (float s in new float[] { -3f, 3f })
            {
                float top = RigDeckY - 2f;
                float height = top - platSeabed;
                platLegs.Add(Matrix4x4.TRS(
                    new Vector3(platX + s, platSeabed + height * 0.5f, platZ),
                    Quaternion.identity, new Vector3(2f, height, 2f)));
            }
            PropMeshUtil.CreateCombined("RigDerrickLegs" + nameSuffix, rigRoot.transform, PropMeshUtil.Cylinder,
                platLegs, WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.30f, 0.32f, 0.36f), world), 0.5f, 0.5f), false);
            // Derrick: real models (3DAssets.dev, Offshore Oil Rig
            // pack, CC0) — drill floor + 3 lattice sections + crown
            // block, stacked as in the pack's starter scene (8 m
            // pitch, crown on top). Positions are the models' bbox
            // centres: the drill floor's centre sits 3.02 m above
            // the platform top (its base is the platform top), the
            // sections 4.42 / 12.42 / 20.42 m above it, the crown
            // 25.16 m. Total ~26.2 m above the deck. The derrick
            // stack is lowered 1.5 m vs the old AI models so the
            // legs sit on the new drill-floor slab (the old solid
            // drill floor swallowed the leg bottoms; the new slab
            // + pumpjack leaves the corners open). Platform + legs
            // above are unchanged.
            StructureModels.Place(rigRoot.transform, "DrillFloor", "RigDrillFloor" + nameSuffix,
                new Vector3(platX, RigDeckY + 3.02f, platZ), 0f, world);
            StructureModels.Place(rigRoot.transform, "DerrickSection", "RigDerrickSection1" + nameSuffix,
                new Vector3(platX, RigDeckY + 4.42f, platZ), 0f, world);
            StructureModels.Place(rigRoot.transform, "DerrickSection", "RigDerrickSection2" + nameSuffix,
                new Vector3(platX, RigDeckY + 12.42f, platZ), 0f, world);
            StructureModels.Place(rigRoot.transform, "DerrickSection", "RigDerrickSection3" + nameSuffix,
                new Vector3(platX, RigDeckY + 20.42f, platZ), 0f, world);
            StructureModels.Place(rigRoot.transform, "CrownBlock", "RigCrownBlock" + nameSuffix,
                new Vector3(platX, RigDeckY + 25.16f, platZ), 0f, world);
            // Flare boom: artist models — two inclined lattice
            // truss sections + pipe tip, running +X from the deck's
            // east edge (base at x +18, 2 m inside the edge) and
            // rising ~31 deg (6 m up per 10 m run). The incline is
            // baked into the section models; the boom is lowered
            // 0.3 m vs the old AI models so its low end touches
            // the deck. The emissive flame ball moves to the boom
            // tip (was at the derrick top, (28, 39.5, -850) — now
            // (42.5, 18.7, -858), past the tip's far end).
            StructureModels.Place(rigRoot.transform, "FlareBoomSection", "RigFlareBoom1" + nameSuffix,
                new Vector3(cx + 23.14f, RigDeckY + 3.69f, cz - 8f), 90f, world);
            StructureModels.Place(rigRoot.transform, "FlareBoomSection", "RigFlareBoom2" + nameSuffix,
                new Vector3(cx + 33.14f, RigDeckY + 9.69f, cz - 8f), 90f, world);
            StructureModels.Place(rigRoot.transform, "FlareBoomTip", "RigFlareTip" + nameSuffix,
                new Vector3(cx + 39.91f, RigDeckY + 12.69f, cz - 8f), 90f, world);
            List<Matrix4x4> flareBall = new List<Matrix4x4>();
            flareBall.Add(Matrix4x4.TRS(
                new Vector3(cx + 42.5f, RigDeckY + 12.7f, cz - 8f),
                Quaternion.identity, new Vector3(1.6f, 1.6f, 1.6f)));
            PropMeshUtil.CreateCombined("RigFlareBall" + nameSuffix, rigRoot.transform, PropMeshUtil.Sphere,
                flareBall, WorldMaterials.GetEmissive(WorldTheme.ThemeColor(new Color(1f, 0.6f, 0.15f), world)), false);

            // Crane: artist model (J-Toastie "Crane", CC-BY 3.0)
            // — a tower crane, not a pedestal crane: lattice mast
            // with a jib + hook and a counter-jib + counterweight.
            // The jib is at model -Z, so yaw +90 deg runs it -X
            // (over the deck, like the old boom) and the
            // counter-jib +X. Position is the bbox centre: the
            // mast foot sits on the deck top (sunk 5 cm to avoid
            // z-fighting); the mast stands at x +11.1, the hook
            // hangs at x +3.3, the counter-jib tip at x +19.8
            // (just inside the deck edge).
            StructureModels.Place(rigRoot.transform, "PedestalCrane", "RigCrane" + nameSuffix,
                new Vector3(cx + 8.5f, RigDeckY + 5.97f, cz + 14f), 90f, world);

            // Deck buildings: artist model (Quaternius "Container
            // Small", CC0) — two container modules at the old
            // building spots, doors on the +X ends facing the deck
            // centre, each with a flat roof panel on top.
            StructureModels.Place(rigRoot.transform, "AccommodationModule", "RigBuilding1" + nameSuffix,
                new Vector3(cx - 12f, RigDeckY + 1.92f, cz - 12f), 0f, world);
            StructureModels.Place(rigRoot.transform, "ModuleRoof", "RigBuilding1Roof" + nameSuffix,
                new Vector3(cx - 12f, RigDeckY + 4.04f, cz - 12f), 0f, world);
            StructureModels.Place(rigRoot.transform, "AccommodationModule", "RigBuilding2" + nameSuffix,
                new Vector3(cx - 12f, RigDeckY + 1.92f, cz + 10f), 0f, world);
            StructureModels.Place(rigRoot.transform, "ModuleRoof", "RigBuilding2Roof" + nameSuffix,
                new Vector3(cx - 12f, RigDeckY + 4.04f, cz + 10f), 0f, world);

            // Perimeter neon + corner beacons (red, full-bright like
            // the aviation beacons — they stay lit day and night).
            List<Matrix4x4> neon = new List<Matrix4x4>();
            neon.Add(Matrix4x4.TRS(new Vector3(cx, RigDeckY + 0.2f, cz - 19.8f),
                Quaternion.identity, new Vector3(40f, 0.35f, 0.3f)));
            neon.Add(Matrix4x4.TRS(new Vector3(cx, RigDeckY + 0.2f, cz + 19.8f),
                Quaternion.identity, new Vector3(40f, 0.35f, 0.3f)));
            neon.Add(Matrix4x4.TRS(new Vector3(cx - 19.8f, RigDeckY + 0.2f, cz),
                Quaternion.identity, new Vector3(0.3f, 0.35f, 40f)));
            neon.Add(Matrix4x4.TRS(new Vector3(cx + 19.8f, RigDeckY + 0.2f, cz),
                Quaternion.identity, new Vector3(0.3f, 0.35f, 40f)));
            PropMeshUtil.CreateCombined("RigNeon" + nameSuffix, rigRoot.transform, PropMeshUtil.Cube,
                neon, WorldMaterials.NeonBlueFor(world), false);
            List<Matrix4x4> beacons = new List<Matrix4x4>();
            foreach (float sx in new float[] { -19f, 19f })
            {
                foreach (float sz in new float[] { -19f, 19f })
                {
                    beacons.Add(Matrix4x4.TRS(
                        new Vector3(cx + sx, RigDeckY + 1f, cz + sz),
                        Quaternion.identity, new Vector3(0.8f, 0.8f, 0.8f)));
                }
            }
            PropMeshUtil.CreateCombined("RigBeacons" + nameSuffix, rigRoot.transform, PropMeshUtil.Sphere,
                beacons, WorldMaterials.BeaconRedFor(world), false);

            // Garage trigger on the deck (same garage, same roster).
            CreateGarageZone(rigRoot.transform, rigTown,
                new Vector3(cx, RigDeckY, cz), 20f);
        }

        // ------------------------------------------------------------------
        // Sky station (~200 m)
        // ------------------------------------------------------------------
        private void BuildSkyStation(float offsetX, string nameSuffix, TownId skyTown)
        {
            // 2026-12-02 (galaxy map, build 21 — Vossk green theme).
            WorldId world = WorldData.WorldOf(skyTown);
            GameObject skyRoot = new GameObject("SkyStation" + nameSuffix);
            skyRoot.transform.SetParent(transform, false);
            WorldOrigin.AnchorBakedGeometry(skyRoot); // #408
            Vector3 c = SkyStationCentre + new Vector3(offsetX, 0f, 0f);

            // Platform disc, 36 m across, 2 m thick, top at 200 m.
            List<Matrix4x4> disc = new List<Matrix4x4>();
            disc.Add(Matrix4x4.TRS(new Vector3(c.x, c.y - 1f, c.z),
                Quaternion.identity, new Vector3(SkyPadRadius * 2f, 2f, SkyPadRadius * 2f)));
            PropMeshUtil.CreateCombined("SkyPlatform" + nameSuffix, skyRoot.transform, PropMeshUtil.Cylinder,
                disc, WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.55f, 0.58f, 0.62f), world), 0.4f, 0.6f), false);

            // Neon rim ring (thin cylinder, slightly wider than the disc).
            List<Matrix4x4> rim = new List<Matrix4x4>();
            rim.Add(Matrix4x4.TRS(new Vector3(c.x, c.y + 0.1f, c.z),
                Quaternion.identity, new Vector3(SkyPadRadius * 2f + 0.6f, 0.4f, SkyPadRadius * 2f + 0.6f)));
            PropMeshUtil.CreateCombined("SkyRim" + nameSuffix, skyRoot.transform, PropMeshUtil.Cylinder,
                rim, WorldMaterials.NeonBlueFor(world), false);

            // Control tower at the north rim (kept low and at the rim
            // so the hangar view rarely clips it — phone-test watch
            // item, see the file header): real model (3DAssets.dev,
            // Moon Base Colony pack, CC0) — cupola observation
            // turret, base on the pad top, ladder facing the pad
            // centre (-Z). Its glass cupola glows cyan like the old
            // SkyTowerGlass (emissive in the spec).
            StructureModels.Place(skyRoot.transform, "CupolaTurret", "SkyTower" + nameSuffix,
                new Vector3(c.x, c.y + 3.8f, c.z + 15f), 0f, world);

            // Beacon mast at the south rim + red beacon + a faint
            // vertical beam so the station is findable from the ground.
            List<Matrix4x4> mast = new List<Matrix4x4>();
            mast.Add(Matrix4x4.TRS(new Vector3(c.x, c.y + 6f, c.z - 15f),
                Quaternion.identity, new Vector3(0.6f, 12f, 0.6f)));
            PropMeshUtil.CreateCombined("SkyMast" + nameSuffix, skyRoot.transform, PropMeshUtil.Cylinder,
                mast, WorldMaterials.ArchSilverFor(world), false);
            List<Matrix4x4> beacon = new List<Matrix4x4>();
            beacon.Add(Matrix4x4.TRS(new Vector3(c.x, c.y + 12.6f, c.z - 15f),
                Quaternion.identity, new Vector3(1.2f, 1.2f, 1.2f)));
            PropMeshUtil.CreateCombined("SkyBeacon" + nameSuffix, skyRoot.transform, PropMeshUtil.Sphere,
                beacon, WorldMaterials.BeaconRedFor(world), false);
            List<Matrix4x4> beam = new List<Matrix4x4>();
            beam.Add(Matrix4x4.TRS(new Vector3(c.x, c.y + 40f, c.z),
                Quaternion.identity, new Vector3(3f, 80f, 3f)));
            PropMeshUtil.CreateCombined("SkyBeam" + nameSuffix, skyRoot.transform, PropMeshUtil.Cylinder,
                beam, WorldMaterials.GetTransparentUnlit(WorldTheme.ThemeColor(new Color(0.25f, 0.6f, 1f, 0.10f), world)), false);

            // Perimeter lights around the rim.
            List<Matrix4x4> rimLights = new List<Matrix4x4>();
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2f / 8f;
                rimLights.Add(Matrix4x4.TRS(
                    new Vector3(c.x + Mathf.Cos(a) * 17f, c.y + 0.5f, c.z + Mathf.Sin(a) * 17f),
                    Quaternion.identity, new Vector3(0.8f, 0.8f, 0.8f)));
            }
            PropMeshUtil.CreateCombined("SkyRimLights" + nameSuffix, skyRoot.transform, PropMeshUtil.Sphere,
                rimLights, WorldMaterials.NeonBlueFor(world), false);

            // Garage trigger on the pad (dock: fly into the pad zone
            // and INTERACT — same garage, same roster).
            CreateGarageZone(skyRoot.transform, skyTown,
                new Vector3(c.x, c.y, c.z), 15f);
        }

        // ------------------------------------------------------------------
        // Underwater station (~1000 m down, a floating platform in the
        // trench shaft — 2026-11-30, Jesse: station at 1000 m; was
        // ~30000 m down on the trench floor, which stays at -30000 m
        // below the platform for the crush-depth endgame)
        // ------------------------------------------------------------------
        private void BuildWaterStation(float offsetX, string nameSuffix, TownId waterTown)
        {
            // 2026-12-02 (galaxy map, build 21 — Vossk green theme).
            WorldId world = WorldData.WorldOf(waterTown);
            GameObject waterRoot = new GameObject("WaterStation" + nameSuffix);
            waterRoot.transform.SetParent(transform, false);
            WorldOrigin.AnchorBakedGeometry(waterRoot); // #408
            Vector2 pc = WaterPadCentre + new Vector2(offsetX, 0f);

            // Build #496 (Jesse: better water-station mesh, not
            // flat): procedural pressure-hull dock (Jewel, no
            // download) — tapered hull + keel under the same
            // 40 x 40 m deck square, top at -1000 m, dock rings,
            // perimeter neon, bollards, portholes, pods, tanks
            // and the enclosed walkway tube to the dome. Deck
            // height / GarageZone below are unchanged, so
            // docking is byte-identical. Shared with
            // OceanStations so every world's stations match.
            WaterStationMesh.BuildExterior(waterRoot.transform,
                "WaterStation" + nameSuffix,
                new Vector3(pc.x, WaterPadY, pc.y), world);

            // Habitat dome WEST of the pad (kept off the pad so the
            // hangar view never clips it), floating with the station
            // + a walkway bridging the gap. Real model (3DAssets.dev,
            // Moon Base Colony pack, CC0) — inflatable dome habitat,
            // scaled to 18 m wide; its airlocks face +/-X, so one
            // always faces the pad/walkway. The procedural dome
            // windows are gone — the real dome carries its own
            // airlock detail.
            Vector3 domeCentre = new Vector3(pc.x - 35f, WaterStationCentre.y, pc.y);
            StructureModels.Place(waterRoot.transform, "DomeHabitat", "WaterDome" + nameSuffix,
                new Vector3(domeCentre.x, domeCentre.y + 1f, domeCentre.z), 0f, world);
            // (Walkway is the pressure tube in WaterStationMesh.)

            // Dock tower on the pad's west edge + cyan beacon. Real
            // model (same pack, CC0) — communications relay mast,
            // 10 m tall, base on the pad top; the beacon moves from
            // padY + 12.6 to padY + 10.6 (the mast top).
            StructureModels.Place(waterRoot.transform, "RelayMast", "WaterTower" + nameSuffix,
                new Vector3(pc.x - 16f, WaterPadY + 4.99f, pc.y), 0f, world);
            List<Matrix4x4> towerBeacon = new List<Matrix4x4>();
            towerBeacon.Add(Matrix4x4.TRS(new Vector3(pc.x - 16f, WaterPadY + 10.6f, pc.y),
                Quaternion.identity, new Vector3(1.4f, 1.4f, 1.4f)));
            PropMeshUtil.CreateCombined("WaterTowerBeacon" + nameSuffix, waterRoot.transform, PropMeshUtil.Sphere,
                towerBeacon, WorldMaterials.GetEmissive(WorldTheme.ThemeColor(new Color(0.20f, 0.85f, 1f), world)), false);

            // (Perimeter neon is part of WaterStationMesh now.)

            // Garage trigger on the pad (dock: dive onto the pad and
            // INTERACT — same garage, same roster).
            CreateGarageZone(waterRoot.transform, waterTown,
                new Vector3(pc.x, WaterPadY, pc.y), 15f);
        }

        // Guide beacons down the trench: emissive cyan spheres on
        // short posts along the centreline, from the shore mouth
        // (+1 m) to -27393 m — they follow the new 30 km floor via
        // SampleHeight, so no positions changed, only the depths.
        // HONEST LIMIT (2026-11-30): at 1000 m the beacons were
        // ~45 m apart, inside the 55 m underwater fog range, so the
        // next one was always visible from the last. At 30000 m
        // they are ~3300-6500 m apart vertically — far beyond fog
        // range — so they mark the trench LINE (waypoints on the
        // descent), not a visible chain. The kilometre markers
        // below are the descent reference instead: one glowing
        // sphere every 1000 m down the shaft at the station end
        // (x -138, z -950, 12 m east of the DIVE column so the
        // descending vehicle never passes through one), -1000 to
        // -29000 m. From any marker the next is 1000 m away — also
        // beyond fog range — so the descent is by the dive gauge
        // ("DIVING — N m") and the markers are confirmation when
        // they drift past, not a lit path.
        private void BuildGuideBeacons(float offsetX, string nameSuffix)
        {
            // 2026-12-02 (galaxy map, build 21 — Vossk green theme):
            // the trench beacons glow green in Vossk.
            // 2026-12-08 (build #257): same binary trap as
            // BuildWater — route by WorldForX so the new worlds'
            // beacons glow blue / yellow / red, not green.
            WorldId world = WorldData.WorldForX(offsetX);
            List<Matrix4x4> posts = new List<Matrix4x4>();
            List<Matrix4x4> lights = new List<Matrix4x4>();
            float[] zs = new float[] { -705f, -750f, -795f, -840f, -885f, -930f };
            for (int i = 0; i < zs.Length; i++)
            {
                float z = zs[i];
                float x = TrenchX + offsetX + (i % 2 == 0 ? -10f : 10f);
                float floor = TerrainGenerator.SampleHeight(x, z);
                posts.Add(Matrix4x4.TRS(new Vector3(x, floor + 1.5f, z),
                    Quaternion.identity, new Vector3(0.4f, 3f, 0.4f)));
                lights.Add(Matrix4x4.TRS(new Vector3(x, floor + 3.4f, z),
                    Quaternion.identity, new Vector3(1.6f, 1.6f, 1.6f)));
            }
            // Kilometre markers down the station-end shaft.
            // 2026-11-30 (Jesse: ocean stations on all sides): km 15
            // and km 25 sit at the DeepStationSouth (-15000 m) and
            // DeepStationAbyss (-25000 m) pad depths, and the default
            // x -138 falls inside those pads (x -170..-130) — so
            // those two markers shift to x -195 (25 m west of the
            // pad edge, same z and y: still in the trench shaft,
            // clear of the pad, dome and tower). The other 27 are
            // unaffected.
            for (int km = 1; km <= 29; km++)
            {
                float markerX = (km == 15 || km == 25) ? -195f + offsetX : TrenchX + offsetX + 12f;
                lights.Add(Matrix4x4.TRS(new Vector3(markerX, -1000f * km, TrenchZSouth),
                    Quaternion.identity, new Vector3(2f, 2f, 2f)));
            }
            PropMeshUtil.CreateCombined("TrenchBeaconPosts" + nameSuffix, transform, PropMeshUtil.Cylinder,
                posts, WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.30f, 0.32f, 0.36f), world), 0.5f, 0.5f), false);
            PropMeshUtil.CreateCombined("TrenchBeaconLights" + nameSuffix, transform, PropMeshUtil.Sphere,
                lights, WorldMaterials.GetEmissive(WorldTheme.ThemeColor(new Color(0.20f, 0.85f, 1f), world)), false);
        }

        // ------------------------------------------------------------------
        // Garage zones (same GarageZone trigger the towns use).
        // ------------------------------------------------------------------
        private static void CreateGarageZone(Transform parent, TownId town, Vector3 position, float radius)
        {
            GameObject zoneObject = new GameObject("GarageZone_" + town);
            zoneObject.transform.SetParent(parent, false);
            zoneObject.transform.position = position;
            GarageZone zone = zoneObject.AddComponent<GarageZone>();
            zone.Town = town;
            zone.Radius = radius;
        }

        // Build #390: true once any Dune ocean is built (the
        // scroll gate in Update).
        private bool AnyDuneWaterMaterial()
        {
            for (int i = 0; i < waterMaterialsDune.Length; i++)
            {
                if (waterMaterialsDune[i] != null)
                {
                    return true;
                }
            }
            return false;
        }

        // ------------------------------------------------------------------
        // Per-frame: water scroll + underwater fog override.
        // ------------------------------------------------------------------
        private float waterScrollTimer;
        private int envPollFrame;
        private void Update()
        {
            // #404 choppy underwater: scroll writes at 20 Hz, env poll 4 Hz
            waterScrollTimer += Time.deltaTime;
            bool scrollTick = waterScrollTimer >= 0.05f;
            if (scrollTick) waterScrollTimer = 0f;
            if ((++envPollFrame & 15) == 0) UpdateEnvironment();
            if (!scrollTick) return;
            // 2026-12-02 (build 17): both oceans scroll together
            // (one shared offset — the two materials are identical).
            // 2026-12-08 (build #257): all five oceans scroll
            // together on the same shared offset.
            // 2026-12-08 (build #260): all twelve oceans scroll
            // together on the same shared offset.
            // 2026-12-08 (build #264): thirteen with Kaamo.
            // 2026-12-08 (build #266): fourteen with Water.
            // 2026-12-09 (build #307): eighteen with the four copies.
            if (waterMaterial != null || waterMaterialVossk != null || lavaMaterialVoid != null
                || waterMaterialNivelian != null || waterMaterialMidorian != null || waterMaterialPirate != null
                || waterMaterialOctopod != null || waterMaterialGrey != null || waterMaterialBobolian != null
                || waterMaterialCeti != null || waterMaterialLeonid != null || waterMaterialOccular != null
                || waterMaterialOldOnes != null
                || waterMaterialKaamo != null
                || waterMaterialWater != null
                || waterMaterialVossk2 != null || waterMaterialNivelian2 != null
                || waterMaterialMidorian2 != null || waterMaterialPirate2 != null
                // 2026-12-12 (build #377 — Sol planet worlds)
                || waterMaterialMercury != null || waterMaterialVenus != null || waterMaterialJupiter != null || waterMaterialSaturn != null || waterMaterialUranus != null || waterMaterialNeptune != null || waterMaterialPluto != null || waterMaterialEarth != null
                // 2026-12-15 (build #390 — Dune system)
                || AnyDuneWaterMaterial())
            {
                waterScrollU += 0.05f * 0.006f; // #404 tick step
                waterScrollV += 0.05f * 0.003f; // #404 tick step
                Vector2 offset = new Vector2(waterScrollU, waterScrollV);
                if (waterMaterial != null)
                {
                    waterMaterial.mainTextureOffset = offset;
                }
                if (waterMaterialVossk != null)
                {
                    waterMaterialVossk.mainTextureOffset = offset;
                }
                if (waterMaterialNivelian != null)
                {
                    waterMaterialNivelian.mainTextureOffset = offset;
                }
                if (waterMaterialMidorian != null)
                {
                    waterMaterialMidorian.mainTextureOffset = offset;
                }
                if (waterMaterialPirate != null)
                {
                    waterMaterialPirate.mainTextureOffset = offset;
                }
                // 2026-12-08 (build #260): the seven new oceans.
                if (waterMaterialOctopod != null)
                {
                    waterMaterialOctopod.mainTextureOffset = offset;
                }
                if (waterMaterialGrey != null)
                {
                    waterMaterialGrey.mainTextureOffset = offset;
                }
                if (waterMaterialBobolian != null)
                {
                    waterMaterialBobolian.mainTextureOffset = offset;
                }
                if (waterMaterialCeti != null)
                {
                    waterMaterialCeti.mainTextureOffset = offset;
                }
                if (waterMaterialLeonid != null)
                {
                    waterMaterialLeonid.mainTextureOffset = offset;
                }
                if (waterMaterialOccular != null)
                {
                    waterMaterialOccular.mainTextureOffset = offset;
                }
                if (waterMaterialOldOnes != null)
                {
                    waterMaterialOldOnes.mainTextureOffset = offset;
                }
                // 2026-12-08 (build #264): the Kaamo ocean.
                if (waterMaterialKaamo != null)
                {
                    waterMaterialKaamo.mainTextureOffset = offset;
                }
                // 2026-12-08 (build #266): the Water ocean.
                if (waterMaterialWater != null)
                {
                    waterMaterialWater.mainTextureOffset = offset;
                }
                // 2026-12-09 (build #307): the four copy oceans.
                if (waterMaterialVossk2 != null)
                {
                    waterMaterialVossk2.mainTextureOffset = offset;
                }
                if (waterMaterialNivelian2 != null)
                {
                    waterMaterialNivelian2.mainTextureOffset = offset;
                }
                if (waterMaterialMidorian2 != null)
                {
                    waterMaterialMidorian2.mainTextureOffset = offset;
                }
                if (waterMaterialPirate2 != null)
                {
                    waterMaterialPirate2.mainTextureOffset = offset;
                }
                // 2026-12-12 (build #377 — Sol planet worlds): the Sol oceans scroll too.
                if (waterMaterialMercury != null)
                {
                    waterMaterialMercury.mainTextureOffset = offset;
                }
                if (waterMaterialVenus != null)
                {
                    waterMaterialVenus.mainTextureOffset = offset;
                }
                if (waterMaterialJupiter != null)
                {
                    waterMaterialJupiter.mainTextureOffset = offset;
                }
                if (waterMaterialSaturn != null)
                {
                    waterMaterialSaturn.mainTextureOffset = offset;
                }
                if (waterMaterialUranus != null)
                {
                    waterMaterialUranus.mainTextureOffset = offset;
                }
                if (waterMaterialNeptune != null)
                {
                    waterMaterialNeptune.mainTextureOffset = offset;
                }
                if (waterMaterialPluto != null)
                {
                    waterMaterialPluto.mainTextureOffset = offset;
                }
                if (waterMaterialEarth != null)
                {
                    waterMaterialEarth.mainTextureOffset = offset;
                }
                // 2026-12-15 (build #390 — Dune system): every
                // built Dune ocean scrolls on the shared offset.
                for (int i = 0; i < waterMaterialsDune.Length; i++)
                {
                    if (waterMaterialsDune[i] != null)
                    {
                        waterMaterialsDune[i].mainTextureOffset = offset;
                    }
                }
                // 2026-12-05 (build #146 — Void homeworld): the
                // lava scrolls with the same offset, so its noise
                // shimmer moves like the water's.
                // 2026-12-05 (build #161 — Void homeworld look): the
                // emission map is the same texture as the albedo, so
                // its offset is synced too — the glowing veins stay
                // on top of the visible veins while it scrolls.
                if (lavaMaterialVoid != null)
                {
                    lavaMaterialVoid.mainTextureOffset = offset;
                    lavaMaterialVoid.SetTextureOffset("_EmissionMap", offset);
                }
            }
        }

        // Hangar environment (same polling pattern as the space
        // agent's StationDockEnvironment): near a station pad the
        // hangar environment follows the station; leaving it resets
        // to Ground. Only Sky / Underwater are owned here — Space is
        // the space agent's, Ground is the towns' + rig's default,
        // and the pollers never fight: each resets only the values
        // it sets, and the pads are hundreds of metres apart.
        private void UpdateEnvironment()
        {
            if (GameManager.Instance == null || GameManager.Instance.PlayerVehicle == null)
            {
                return;
            }
            Vector3 p = GameManager.Instance.PlayerVehicle.transform.position;
            // 2026-12-02 (build 17): both worlds' pads — the Vossk
            // sky/water pads are the Terran pads +20,000 m on X.
            // 2026-12-12 (build #377 — Sol planet worlds): generalised
            // to the player's own world offset, so every world's sky /
            // south water pad (Sol planets included) sets the hangar
            // environment — the old form only knew Terran/Vossk.
            float padOffsetX = WorldData.WorldOffsetFor(WorldData.WorldForX(p.x));
            Vector3 skyPad = SkyStationCentre + new Vector3(padOffsetX, 0f, 0f);
            Vector3 waterPad = new Vector3(WaterPadCentre.x + padOffsetX, WaterPadY, WaterPadCentre.y);
            if (Vector3.Distance(p, skyPad) <= WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer())
            {
                HangarView.SetEnvironment(HangarView.HangarEnvironment.Sky);
            }
            else if (Vector3.Distance(p, waterPad) <= WorldData.GarageRadius + GarageZone.DockAllowanceForCurrentPlayer())
            {
                HangarView.SetEnvironment(HangarView.HangarEnvironment.Underwater);
            }
            else if (HangarView.CurrentEnvironment == HangarView.HangarEnvironment.Sky
                || HangarView.CurrentEnvironment == HangarView.HangarEnvironment.Underwater)
            {
                HangarView.SetEnvironment(HangarView.HangarEnvironment.Ground);
            }
        }

        private void LateUpdate()
        {
            // Underwater fog: LateUpdate runs after DayNightCycle's
            // Update, so this wins while the camera is submerged and
            // the cycle's values stand again the moment it surfaces
            // (fog colour + ambient are the cycle's again; the fog
            // distances are restored from the cycle's current
            // keyframed values — the cycle owns them now, so the
            // restore must read them instead of fixed constants,
            // or it would overwrite the per-phase distances every
            // frame).
            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }
            // 2026-11-30 mine (underground world): the camera is
            // below -1 m down here too, but it is NOT underwater —
            // the mine owns the fog/ambient while underground
            // (UndergroundMine.LateUpdate), so this branch is
            // gated out and the two never fight.
            // 2026-12-02 (Jesse): dry land below the waterline —
            // Timberfall's town base is -7 m, so the chase camera
            // sits at ~-3.5 m on dry land there and the old
            // cam.y < WaterY check painted the underwater look
            // over a land hangar. The underwater look now needs
            // the camera genuinely over water (outside the land
            // rect) as well as below the surface; space / moon
            // are excluded outright (IsInSpace).
            Vector3 camPos = cam.transform.position;
            // 2026-12-02 (build 17): the land test is world-aware
            // — IsOutsideLandRect routes by position, so a camera
            // over dry Vossk land (x≈20000) is land, not ocean.
            // (The old inline Terran rect painted the underwater
            // look over the whole Vossk landmass.)
            bool overLand = !IsOutsideLandRect(camPos);
            // 2026-12-06 (build #183 — Jesse: the Void sea is
            // lava, not water): no underwater look in the Void
            // world. A camera below the lava plane (sub-lava
            // flight, build #162) is in air under glowing rock,
            // not underwater — the dark-blue fog, dimmed ambient
            // and solid-blue clear must never fire there, or the
            // lava sea reads as blue water. (This branch was
            // never dive-gated — it fires on camera position
            // alone — which is why a sub-lava flyer got the
            // underwater treatment; Terran/Vossk are unchanged,
            // where below the surface still means diving.)
            // 2026-12-06 (build #186 — Martian Prime): no
            // underwater look on Mars either — there is no water
            // there, so a low camera in a Mars valley (below the
            // -1 m plane, outside the land rect) is in air, not
            // underwater.
            if (camPos.y < WaterY && !MineGateway.IsUnderground
                && !overLand && !JumpGateSystem.IsInSpace
                && WorldData.WorldForX(camPos.x) != WorldId.Void
                && WorldData.WorldForX(camPos.x) != WorldId.Mars
                && WorldData.WorldForX(camPos.x) != WorldId.Arrakis)
            {
                // 2026-12-02 (galaxy map, build 21 — Vossk green
                // theme): the fog follows the CAMERA's world — the
                // fog is about where the camera is submerged, and
                // the camera can be over the Vossk ocean while the
                // player is still in Terran airspace (and vice versa).
                // 2026-12-08 (build #257): same rule for the new
                // worlds — the fog / ambient follow the camera's
                // world. 2026-12-12 (build #379 — v371): that
                // colour is a dark shade of the camera world's
                // surface ocean colour (UnderwaterFogFor).
                WorldId camWorld = WorldData.WorldForX(camPos.x);
                Color uwFog = UnderwaterFogFor(camWorld);
                RenderSettings.fogColor = uwFog;
                RenderSettings.fogStartDistance = UnderwaterFogStart;
                RenderSettings.fogEndDistance = UnderwaterFogEnd;
                RenderSettings.ambientSkyColor = UnderwaterAmbientSkyFor(camWorld);
                RenderSettings.ambientEquatorColor = UnderwaterAmbientEquatorFor(camWorld);
                RenderSettings.ambientGroundColor = UnderwaterAmbientGroundFor(camWorld);
                // Underwater background: solid dark-blue clear (see
                // the field comment above). Transition-guarded so the
                // pre-dive clear state is saved once and restored
                // once, and so this never fights JumpGateSystem's
                // space clear (which owns the camera while in space
                // — this branch never runs there, cam.y is 250 m).
                if (!underwaterClearActive)
                {
                    savedClearFlags = cam.clearFlags;
                    savedBackgroundColor = cam.backgroundColor;
                    underwaterClearActive = true;
                }
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = uwFog;
            }
            else
            {
                if (underwaterClearActive)
                {
                    cam.clearFlags = savedClearFlags;
                    cam.backgroundColor = savedBackgroundColor;
                    underwaterClearActive = false;
                }
                RenderSettings.fogStartDistance = DayNightCycle.CurrentFogStart;
                RenderSettings.fogEndDistance = DayNightCycle.CurrentFogEnd;
            }
        }
    }
}
