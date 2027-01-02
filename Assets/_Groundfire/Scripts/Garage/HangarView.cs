using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Garage hangar view (2026-11-29, Jesse): when the player enters
    /// a garage, their current vehicle is shown standing inside the
    /// military aircraft shelter, with the garage tab UI
    /// over it and a LEAVE button to exit the hangar.
    ///
    /// How it works:
    /// - The hangar GLB (Resources/Hangar/military_hangar.glb,
    ///   stored as .glb.bytes so Unity imports it as a TextAsset)
    ///   is loaded once through RuntimeGlbLoader.LoadGlbParts — one
    ///   mesh per part, each with its own material (standard
    ///   pbrMetallicRoughness; all 8 materials are double-sided so
    ///   the arch reads from inside). Parts named with "Window"
    ///   are skipped by name (the GLB's own 50%-grey window glass
    ///   on a solid wall — it can never show the real landscape).
    /// - The hangar comes to the vehicle, NOT the other way round:
    ///   the player vehicle is NEVER moved. GameManager.SaveGame
    ///   stores the vehicle position, and GarageZone saves right
    ///   after OpenGarage — teleporting the vehicle into a remote
    ///   hangar would save the hangar position as the player's
    ///   position. Show() places the hangar root at the vehicle's
    ///   position and heading, floor under its tyres.
    /// - The MAIN camera is reused: the ChaseCamera component is
    ///   disabled and the camera is driven to a front-right
    ///   three-quarter framing of the vehicle. Build #356 (Jesse,
    ///   2026-12-11): the viewport is the FULL screen — the 3D
    ///   hangar is the backdrop behind the GoF2 station menu /
    ///   hangar tabs, with a lens shift (projection-matrix
    ///   principal-point offset) placing the vehicle centre-right
    ///   on the station screen and in the left strip in SHIP
    ///   VIEW. The old left-half viewport left the right half
    ///   uncleared once the v345 station screen hid the opaque
    ///   panel: the stale gameplay frame (flight HUD and all)
    ///   showed through as a split screen. On Hide() the chase
    ///   camera is re-enabled and lerps back to the chase view on
    ///   its own; viewport and projection return to normal.
    /// - HUD + touch controls are hidden while shown (the garage dim
    ///   is transparent over the hangar area, so they would otherwise
    ///   show through the hangar view); their prior visibility is
    ///   restored on Hide(). A free-look orbit is turned off on
    ///   entry so the LOOK toggle state is clean on exit.
    /// - While shown, LateUpdate tracks the live player vehicle: a
    ///   SWITCH in the garage respawns it at the same spot, and the
    ///   hangar root + camera framing follow it.
    /// - 2026-11-30 (Jesse): GoF2-style hangar — a two-finger drag
    ///   (right-drag with a mouse) PANS the camera around inside
    ///   the hangar, clamped so it stays inside the shell; and
    ///   3–4 other ships park in bays around the featured one
    ///   (the player's other owned vehicles first, garage
    ///   vehicles as fillers), built as static display models
    ///   with no gameplay components.
    /// - 2026-11-30 (Jesse): GoF2-style showroom lighting in
    ///   every hangar — a strong overhead key spot on the featured
    ///   vehicle, a cool rim spot from behind, and two warm fills,
    ///   tinted per environment (Ground / Sky / Space / Underwater)
    ///   on every Show. The rig is parented to the hangar root, so
    ///   it follows whatever is featured with no per-vehicle code.
    /// - 2026-11-30 (Jesse): spin the VEHICLE in the hangar, like
    ///   a showroom turntable — a drag that starts ON the featured
    ///   vehicle rotates the vehicle itself in yaw, and a SPIN
    ///   button (bottom-left of the hangar half, tap to toggle)
    ///   auto-rotates it. The spin is visual-only: the live
    ///   vehicle's heading is never changed in the controller, so
    ///   leaving the hangar restores its exact world facing.
    /// - 2026-12-02 (Jesse): the preview-window screens are gone
    ///   — both of them. They used to be live screens fed by
    ///   cameras rendering the real world outside the hangar
    ///   into RenderTextures, but neither texture ever showed on
    ///   the phone ("the viewer is still not working"), so both
    ///   read as flat dark wall — and the back one hung in the
    ///   open doorway. The doorway is the view now.
    /// - 2026-12-02 (Jesse): the hangar DOORS are gone on every
    ///   hangar — the two sliding leaves are skipped at load,
    ///   so the doorway is a real opening onto the world
    ///   outside the garage, seen directly by the main camera.
    ///   The front preview screen went with the doors (it sat
    ///   in the doorway and its RenderTexture never showed on
    ///   the phone — "the viewer is still not working" — so
    ///   the open doorway is the front view now). The back
    ///   screen is removed too, at Jesse's word — no quads are
    ///   left in the doorway at all.
    ///
    /// If the hangar fails to load, Show() returns false and the
    /// garage opens exactly as before (GarageUI keeps the dim up in
    /// that case) — a missing hangar never breaks the garage.
    /// </summary>
    public class HangarView : MonoBehaviour
    {
        public const string HangarResourcePath = "Hangar/military_hangar.glb";

        /// <summary>Build #356: the hangar camera renders the
        /// FULL screen (the 3D hangar is the station/hangar
        /// backdrop). Anything narrower leaves the rest of the
        /// framebuffer uncleared, and the stale gameplay frame
        /// shows through wherever the UI does not cover it.</summary>
        public const float HangarViewportWidth = 1f;

        /// <summary>Build #356 lens shift: screen-x fraction the
        /// featured vehicle is framed at. Station screen / full
        /// hangar panel: centre-right, clear of the left station
        /// menu. SHIP VIEW (compact): centre of the 0.32 strip
        /// the narrowed panel reveals.</summary>
        public const float StationVehicleScreenX = 0.61f;
        public const float CompactVehicleScreenX = 0.16f;

        /// <summary>Build #392 (Jesse, Oil Rig screenshot: featured
        /// vehicle clipped by the screen edge / hidden under the
        /// station UI): the featured vehicle is fitted, WITH
        /// PADDING, inside the exposed safe rect — station screen:
        /// right of the menu buttons (x to 0.208) and title bar,
        /// above the bottom bar (y to 0.085), clear of every edge;
        /// SHIP VIEW: inside the 0.32 strip, clear of the panel.
        /// The fit is a bounding-sphere fit (width, height and
        /// spin diagonal all count, not just length), so no part
        /// of any vehicle/ship — wide, tall, spinning, orbiting,
        /// previewed, mod, or the 7,500 m City Destroyer — can
        /// leave the safe rect at the default framing.</summary>
        public const float VehicleScreenY = 0.54f;
        private const float StationSafeHalfX = 0.375f;   // x 0.235..0.985
        private const float CompactSafeHalfX = 0.145f;   // x 0.015..0.305
        private const float SafeHalfY = 0.43f;           // y 0.11..0.97
        private const float FitPadding = 1.12f;
        // Adaptive FOV: widen the lens (to these caps) before
        // pulling the camera out of the shell, so normal ships
        // keep the hangar backdrop; past the cap the shell hides
        // (visibility wins over the room).
        private const float ShellFitDistance = 14.5f;
        private const float StationMaxFov = 72f;
        private const float CompactMaxFov = 88f;

        /// <summary>2026-12-02 (Jesse, build #33): SHIP VIEW —
        /// the panel narrows to x 0.32–1.0 and the ship preview
        /// shows in the 0.32 strip. Build #356: the camera still
        /// renders full screen (the panel covers the rest); the
        /// lens shift frames the vehicle into the strip, and
        /// compact mode widens the FOV to 70 and pulls the camera
        /// back ×1.15 so the ship fits the strip.</summary>
        public const float CompactViewportWidth = 0.32f;
        public const float CompactFov = 70f;
        public const float CompactDistanceFactor = 1.15f;

        /// <summary>Showroom framing FOV (chase uses 60–72).</summary>
        public const float HangarFov = 50f;

        /// <summary>2026-12-30 (Jesse): station lens when parked
        /// display vehicles are present and must fit whole too.</summary>
        public const float HangarEnsembleFov = 54f;

        // The loader (RuntimeGlbLoader) applies the GLB's full node
        // chain and outputs metres (scale 1) — and flips Z, so
        // file-space measurements read mirrored in Unity space.
        // 2026-12-01 (Jesse: every garage a real military ship
        // hangar): the interior is the "Aircraft Shelter" by
        // vinish.dev (CC BY 4.0,
        // https://vinish.dev/free-3d-models/military-base-kit),
        // rescaled x1.7 and made double-sided so the arch reads
        // from inside. Measured in Unity space: the built mesh is
        // ALREADY in metres — interior 30.6 m wide (X +/-15.3) x
        // 45.9 m long (Z -28.9..+17), arch 23.9 m wide x 11.53 m
        // tall x 30.6 m deep (Z -15.3..+15.3), floor top at 0.37 m,
        // doors at Z -17, back wall at Z +15.3. (In the file the
        // doors read at Z +17 and the back wall at Z -15.3 — the
        // flip. The floor apron runs 11.9 m out in front of the
        // doors, Z -17..-28.9.) Do NOT scale the
        // model here — the GLB was baked at the right size. The
        // SeaQuest (27 m, the longest ship) fits inside the arch
        // with ~1.8 m clear at each end; the Batmobile (5 m) sits
        // in the middle of the same bay.
        // Fallback floor-top (metres) if no Floor part is found —
        // the measured value from the shipped file.
        private const float FallbackFloorTop = 0.37f;

        public bool IsShown { get; private set; }

        // Build #416 (Jesse 2026-12-19): NPCs must not fly inside
        // the hangar while the user is docked — only outside it.
        // The shown hangar registers itself here so every NPC's
        // Update can keep itself out of the interior box (see
        // KeepOutsideHangar). Null whenever no hangar is shown.
        private static HangarView s_shown;

        /// <summary>
        /// Build #416 (Jesse): if <paramref name="npc"/> is inside
        /// the shown hangar's interior, move it to just outside the
        /// nearest face. The box is hangar-local and covers every
        /// shell (GLB shelter interior x +/-15.3, z -28.9..17, arch
        /// 11.53 tall; space shells to x +/-27.6, z +/-18.8) with
        /// margin, expanded around the centre for an oversize
        /// featured ship, plus the NPC's own half-length clearance
        /// so no part of its hull crosses the wall. Ground NPCs
        /// (allowVertical false) are only pushed horizontally —
        /// never under the floor or onto the roof; flyers may also
        /// exit over the top. Called at the end of each NPC's own
        /// Update, before the frame renders, so an NPC is never
        /// drawn inside; steering next frame slides it along the
        /// outside wall, visible through the doorway. No-op when
        /// no hangar is shown.
        /// </summary>
        public static void KeepOutsideHangar(Transform npc,
            bool allowVertical)
        {
            HangarView hangar = s_shown;
            if (hangar == null || !hangar.IsShown
                || hangar.hangarRoot == null || npc == null)
            {
                return;
            }
            float clearance = 4f;
            BoxCollider box = npc.GetComponent<BoxCollider>();
            if (box != null && box.size.z > 0.5f)
            {
                clearance = Mathf.Clamp(
                    box.size.z * npc.lossyScale.z * 0.5f + 1f,
                    2f, 14f);
            }
            Vector3 centre = new Vector3(0f, 6f, -6f);
            Vector3 half = new Vector3(32f, 12f, 28f);
            if (hangar.shownVehicle != null)
            {
                float featuredHalf = VehicleLength(
                    hangar.shownVehicle) * 0.5f + 8f;
                if (featuredHalf > half.x)
                {
                    half = new Vector3(featuredHalf, featuredHalf,
                        featuredHalf);
                }
            }
            Vector3 local = hangar.hangarRoot.transform
                .InverseTransformPoint(npc.position);
            Vector3 rel = local - centre;
            Vector3 limit = half + Vector3.one * clearance;
            if (Mathf.Abs(rel.x) >= limit.x
                || Mathf.Abs(rel.y) >= limit.y
                || Mathf.Abs(rel.z) >= limit.z)
            {
                return; // already outside the hangar
            }
            // Nearest face wins. The bottom face is never used
            // (nothing is pushed under the floor); the top face
            // only for flyers.
            float dx = limit.x - Mathf.Abs(rel.x);
            float dz = limit.z - Mathf.Abs(rel.z);
            float dy = allowVertical
                ? limit.y - rel.y : float.MaxValue;
            if (dx <= dz && dx <= dy)
            {
                rel.x = rel.x >= 0f ? limit.x : -limit.x;
            }
            else if (dz <= dy)
            {
                rel.z = rel.z >= 0f ? limit.z : -limit.z;
            }
            else
            {
                rel.y = limit.y;
            }
            npc.position = hangar.hangarRoot.transform
                .TransformPoint(centre + rel);
        }

        /// <summary>
        /// 2026-11-29 jump gate (Jesse: same hangar GLB for every
        /// garage, but the view outside must reflect the environment
        /// — in space the player sees ships flying by outside):
        /// which world the garage's hangar sits in. The hangar model
        /// is the SAME everywhere; this only records the environment
        /// so the outside view (traffic, sky, water) can key off it.
        /// Set by the dock zone on trigger enter, before the garage
        /// opens; Hide() resets to Ground. The Sky / Underwater
        /// values belong to the ocean agent's stations — call
        /// SetEnvironment, do not redefine this enum.
        /// 2026-11-30 (Jesse: underground mine): Underground belongs
        /// to the mine stations (MineStations) — the hangar GLB is
        /// the same everywhere, but the showroom lighting tints
        /// amber for the mine lamps and the open doorway shows
        /// tunnel rock, not sky. A NEW value, not Ground:
        /// Ground would be a lie 500 m down (and the doorway view
        /// would be expected to show the desert), while Underground
        /// lets the lighting + any later per-environment logic key
        /// off the mine. The only consumers are the lighting switch
        /// below (explicit case) and the parked-filler ternary
        /// (Underground != Underwater, so land fillers — correct).
        /// </summary>
        public enum HangarEnvironment { Ground, Sky, Space, Underwater, Underground }

        public static HangarEnvironment CurrentEnvironment { get; private set; } = HangarEnvironment.Ground;

        public static void SetEnvironment(HangarEnvironment env)
        {
            CurrentEnvironment = env;
        }

        // Build #359 (Jesse): the environment the visible shell
        // was last applied for. Update re-applies lighting/theme
        // when CurrentEnvironment changes while shown, so a
        // poller that flips the flag a frame after Show can
        // never leave the wrong shell up for the whole visit.
        private HangarEnvironment shownEnvironment = HangarEnvironment.Ground;

        /// <summary>
        /// Build #359 (Jesse — space stations showed the garage
        /// hangar): derive the Space environment authoritatively
        /// from the vehicle position at Show time, instead of
        /// trusting only the polled CurrentEnvironment flag.
        /// The flag is written by per-station pollers
        /// (StationDockEnvironment and friends) on their own
        /// Update schedule, and Show read it exactly once: a
        /// dock or docked-save restore that opened the garage
        /// before the poller flipped the flag — or after another
        /// poller reset it — locked in the ground garage GLB
        /// for the whole visit (the Jackpot/Kaamo screenshots).
        /// A vehicle inside the current world's station dock
        /// radius, within 500 m of the station root (a pre-v350
        /// docked save parks at the old crown dock point, up to
        /// 725 m from the new centre at Void; the nearest ground
        /// garage is over 1.5 km from the root, so 500 m cannot
        /// misfire on a town), or on the moon pad IS at a space
        /// station, whatever the flag says. Only ever sets
        /// Space; Sky/Underwater/Underground/Ground remain the
        /// other pollers' to set.
        /// </summary>
        private static void ResolveSpaceStationEnvironment(Vector3 vehiclePosition)
        {
            WorldId world = GameManager.CurrentWorld;
            if (Vector3.Distance(vehiclePosition,
                    StationMaterials.StationDockPositionFor(world))
                <= StationMaterials.DockZoneRadiusFor(world)
                || Vector3.Distance(vehiclePosition,
                    JumpGateSystem.StationPositionFor(world)) <= 500f
                || Vector3.Distance(vehiclePosition,
                    MoonStation.PadPositionFor(world)) <= WorldData.GarageRadius
                || SpaceEnvironment.IsVosskBattleshipDock(world, vehiclePosition)
                || (SpaceEnvironment.IsTerranCarrierArea(world)
                    && Vector3.Distance(vehiclePosition,
                        SpaceEnvironment.TerranCarrierCentreFor(world))
                        <= SpaceEnvironment.TerranCarrierDockRadius + 60f)
                // v683 (Jesse): docked at a roaming NPC Terran
                // carrier -- nowhere near the static carrier
                // centre, but it is still a space hangar.
                || (GarageZone.LastDockLabel == "Terran Carrier"
                    && Vector3.Distance(vehiclePosition,
                        GarageZone.LastDockCentre) < 400f))
            {
                CurrentEnvironment = HangarEnvironment.Space;
            }
        }

        private GameObject hangarRoot;
        // 2026-12-02 (galaxy map, build 21): the interior shelter
        // is built once and shared by every hangar visit, so its
        // parts keep BOTH worlds' materials and Show swaps them.
        private System.Collections.Generic.List<MeshRenderer> hangarPartRenderers;
        private System.Collections.Generic.List<Material> hangarPartMaterialsTerran;
        private System.Collections.Generic.List<Material> hangarPartMaterialsVossk;
        // 2026-12-05 (build #151 — Void homeworld): the pink set,
        // built alongside the Terran/Vossk sets in EnsureBuilt.
        private System.Collections.Generic.List<Material> hangarPartMaterialsVoid;
        // 2026-12-12 (build #377 — Sol planet worlds): themed interior
        // shelter sets per Sol planet (parallel to hangarPartRenderers),
        // built in EnsureBuilt like the Vossk/Void sets.
        private System.Collections.Generic.Dictionary<WorldId, System.Collections.Generic.List<Material>>
            hangarPartMaterialsSol;
        private static readonly WorldId[] SolHangarWorlds = new WorldId[]
        {
            WorldId.Mercury, WorldId.Venus, WorldId.Jupiter, WorldId.Saturn,
            WorldId.Uranus, WorldId.Neptune, WorldId.Pluto,
        };

        // 2026-12-06 (build #172 — Jesse): space-station hangars use
        // the ORIGINAL GoF2 hangar meshes, one per world, instead of
        // the GLB shelter — shown only when the hangar environment
        // is Space (the space stations set it; the moon pad
        // re-asserts Space, so it shows the Terran station hangar
        // too). The meshes are the GoF2 v1.1.4 iOS IPA hangars:
        // terran_hangar.aem (Terran) and alien_hangar.aem (Vossk) —
        // two DISTINCT meshes, verified in the source data (no
        // separate Void hangar mesh exists, so Void is built off
        // the Vossk mesh in all Void pink). Converted by
        // build172/hangars/convert_hangar.js (V2 AEM, mirror-X,
        // longest axis scaled) and staged as Unity-imported OBJs +
        // 1024^2 PNGs under Assets/Resources/Hangar/ (loaded as
        // Mesh/Texture2D, the station pattern — NOT the GLB path).
        // Measured from the converted OBJs (build172/hangars):
        // Terran room — floor top local y -3.13 m, ceiling ~7.04 m
        // (uniform scale to 72 m longest so the 6.4 m tallest
        // roster vehicle clears it); the floor spans the whole
        // footprint, so the vehicle stands at the root origin.
        // Vossk/Void wall — a bay wall (7 bays x 3 rows, arched
        // openings both faces, tubes protruding on one side); the
        // bottom bay floor is local y -4.0 m and the vehicle parks
        // IN FRONT of the wall, so the wall is yawed +90 deg (the
        // flush arch face toward the vehicle) and set 20 m behind
        // it — face at local z +13.62 m, clear of the camera box
        // (max z 13 m). The Void wall is the Vossk geometry with a
        // pink-shifted texture (greens hue-rotated to ~320 deg)
        // and pink emissive bay trim, dark base — the mothership's
        // dark-hull + pink-glow language (build #160).
        private const string TerranHangarBasePath = "Hangar/TerranHangar";
        private const string TerranHangarLightsPath = "Hangar/TerranHangar_Lights";
        private const string TerranHangarAlphaPath = "Hangar/TerranHangar_Alpha";
        private const string TerranHangarTexPath = "Hangar/TerranHangar_tex0";
        private const string MidorianHangarBasePath = "Hangar/MidorianHangar";
        private const string MidorianHangarLightsPath = "Hangar/MidorianHangar_Lights";
        private const string MidorianHangarAlphaPath = "Hangar/MidorianHangar_Alpha";
        private const string MidorianHangarTexPath = "Hangar/MidorianHangar_tex0";
        private const string NivelianHangarBasePath = "Hangar/NivelianHangar";
        private const string NivelianHangarLightsPath = "Hangar/NivelianHangar_Lights";
        private const string NivelianHangarAlphaPath = "Hangar/NivelianHangar_Alpha";
        private const string NivelianHangarTexPath = "Hangar/NivelianHangar_tex0";
        private const string VosskHangarBasePath = "Hangar/VosskHangar";
        private const string VosskHangarLightsPath = "Hangar/VosskHangar_Lights";
        private const string VosskHangarTexPath = "Hangar/VosskHangar_tex0";
        private const string VoidHangarTexPath = "Hangar/VoidHangar_tex0";
        private const string ValkyrieHangarBasePath = "Hangar/ValkyrieHangar";
        private const string ValkyrieHangarLightsPath = "Hangar/ValkyrieHangar_Lights";
        private const string ValkyrieHangarAlphaPath = "Hangar/ValkyrieHangar_Alpha";
        private const string ValkyrieHangarTexPath = "Hangar/ValkyrieHangar_tex0";
        // v676 (Jesse screenshot, Valkyrie Station): the
        // original GoF2 battlestation hangar is an OPEN bay,
        // not a closed room. Measured from the shipped mesh:
        // floor x 0..14 / z -12..1 with four red pads, back
        // wall z 6..12, floor bottom y -4.51, pad top y -2.99. Yaw 0 therefore
        // put the back wall on the camera side (+z) and the
        // floor behind the ship; yaw 180 puts the pads under
        // the featured/parked ships and the wall behind them.
        // The root offset anchors the floor centre on the
        // featured vehicle. Scale 1.7 is Jewel's call so the
        // bay spans the parked ensemble (floor x +/-11.9,
        // front z +8.4, back edge z -13.7, back wall front
        // z -22.2, height 15.3) instead of the shallow
        // 23.8 m-deep room box that hid the shell.
        // v679 (Jesse screenshots): ships sat sunk into the
        // red pads -- the offset used the mesh BOTTOM (-4.51)
        // as floor top. Pad top is y -2.99, so the shell now
        // sits 2.6 m lower and ships rest on the pads.
        private const float SpaceHangarValkyrieScale = 1.7f;
        private const float SpaceHangarValkyrieFloorOffset =
            2.99f * SpaceHangarValkyrieScale;
        // Unity mirrors X on OBJ import, so the floor centre
        // is scene x -7 (file x +7): offset x is negative.
        // The extra -3.5 z shift puts the floor back edge
        // (z -13.7) behind the rear parked bays (-12.75).
        private static readonly Vector3 SpaceHangarValkyrieOffset =
            new Vector3(-7f * SpaceHangarValkyrieScale,
                SpaceHangarValkyrieFloorOffset,
                -5f * SpaceHangarValkyrieScale - 3.5f);
        // Terran room floor offset (m): floor top at local y -0.66.
        private const float SpaceHangarTerranFloorOffset = 0.66f;
        // Terran room flat ceiling (m above the floor): camera max.
        private const float SpaceHangarTerranCeiling = 7.0f;
        private const float SpaceHangarTerranCameraMaxY = 6.0f;
        // Midorian room (build #305): floor offset, flat ceiling,
        // camera max. Its secondary ceiling sits 6.15 m above the
        // floor over the centre, so the camera caps at 5.5 m.
        private const float SpaceHangarMidorianFloorOffset = 3.0f;
        private const float SpaceHangarMidorianCeiling = 7.0f;
        private const float SpaceHangarMidorianCameraMaxY = 5.5f;
        // Nivelian room (build #305): floor offset, flat ceiling,
        // camera max (same 6.0 m as the Terran room).
        private const float SpaceHangarNivelianFloorOffset = 2.67f;
        private const float SpaceHangarNivelianCeiling = 7.0f;
        private const float SpaceHangarNivelianCameraMaxY = 6.0f;
        // Vossk/Void wall: bottom-bay floor offset + wall setback.
        // Build #305: the new Vossk wall's bottom-bay floor is
        // 10.51 m below its centre (measured from the converted
        // mesh; the old wall's was 4.0 m).
        // v675 (Jesse video, Vossk Battleship): v674's yaw 0
        // was wrong -- measured from the mesh, the hangar is a
        // ~270 deg circular bay whose opening faces local -x
        // (the missing 90 deg sector), so yaw 90 is what turns
        // the opening toward the hangar camera (+z) with the
        // 46 m width across x and the back wall at local
        // z -16. Yaw 0 left the camera outside the wall seeing
        // only half the mesh. The original fault was only the
        // setback: z +20 put the back wall at z +4, ahead of
        // the ships. Z +2 puts the back wall at z -14 (behind
        // the parked bays) and the opening at z +19, so the
        // featured ship, parked bays and camera all sit
        // inside the hangar.
        private const float SpaceHangarWallFloorOffset = 10.51f;
        private const float SpaceHangarWallSetback = 2f;
        private const float SpaceHangarWallYaw = 90f;
        // Light-strip emission colours, sampled from the converted
        // textures (build172/hangars): Terran orange albedo
        // (104,70,35) and Vossk green (34,127,54), brightened for
        // emission; Void is the #147 accent #C02080. The lights
        // meshes' UVs sample near-black texture regions, so the
        // strips are lit by these flat emission colours, not by a
        // texture (see BuildSpaceHangarLightsMaterial).
        // Build #305: Midorian amber (112,64,32) and Nivelian blue
        // (0,128,224), sampled the same way from the new diffuses.
        private static readonly Color SpaceHangarTerranLightsEmission =
            new Color(0.82f, 0.55f, 0.27f);
        private static readonly Color SpaceHangarVosskLightsEmission =
            new Color(0.27f, 1.0f, 0.42f);
        private static readonly Color SpaceHangarVoidLightsEmission =
            new Color(0.75f, 0.13f, 0.50f);
        private static readonly Color SpaceHangarMidorianLightsEmission =
            new Color(0.88f, 0.50f, 0.25f);
        private static readonly Color SpaceHangarNivelianLightsEmission =
            new Color(0.0f, 1.0f, 1.0f);
        // v676: original battlestation hangar strips are red.
        private static readonly Color SpaceHangarValkyrieLightsEmission =
            new Color(1.0f, 0.18f, 0.22f);
        private Transform spaceHangarTerran;
        private Transform spaceHangarVossk;
        private Transform spaceHangarVoid;
        private Transform spaceHangarMidorian;
        private Transform spaceHangarNivelian;
        private Transform spaceHangarValkyrie;
        // 2026-12-13 (build 372 — Jesse): Kaamo planet
        // hangars are the standard hangar mesh inside AND
        // out — no Var Hastra interior room and no Var
        // Hastra backdrop tower (both removed; exterior
        // already standard via HangarExterior). The Kaamo
        // Club space-station hangar is unchanged.
        private Transform hangarModel;
        // Build #496 (Jesse: nice underwater hangar inside too):
        // procedural interior dressing (WaterStationMesh) shown
        // only in the Underwater environment — pressure viewport,
        // vault ribs, tanks, consoles, doorway arch. Built once
        // with the shell, themed per world on every Show.
        private Transform underwaterInterior;
        private bool hangarBuilt;
        private bool hangarFailed;
        // 2026-11-30 (Jesse): GoF2-style showroom lighting — a
        // strong overhead key spot on the featured vehicle, a cool
        // rim spot from behind, and the two warm fills. All four
        // lights are children of the hangar root, which PlaceHangar
        // puts at the featured vehicle's position and heading, so
        // the rig follows whatever is featured (owned vehicle,
        // unowned preview, spun vehicle) with no per-vehicle code.
        // URP per-object additional-light limit is 4
        // (GroundfireURPAsset m_AdditionalLightsPerObjectLimit) —
        // this rig is exactly 4, so every object in the hangar gets
        // all of them. Do NOT add a fifth light expecting it to
        // work: it would be silently dropped for some objects.
        // Cached so ApplyEnvironmentLighting can tint the whole rig
        // by hangar environment on every Show.
        private Light[] fillLights;
        private Light keySpotLight;
        private Light rimSpotLight;

        /// <summary>Key spot: height above the floor (ceiling is
        /// ~8.15 m), 70° cone, range 16 m, intensity 12. Pool
        /// radius 4.55 m at vehicle height — covers the longest
        /// vehicle (Mammoth 7.5 m, half-length 3.75 m) — and
        /// 5.25 m at the floor, so the parked bays (8 m out) stay
        /// outside the bright pool and read dimmer than the
        /// featured vehicle.</summary>
        private const float KeySpotHeight = 7.5f;
        private const float KeySpotAngle = 70f;
        private const float KeySpotRange = 16f;
        private const float KeySpotIntensity = 12f;

        /// <summary>Rim spot: high behind the vehicle, aimed at
        /// its centre (0, 1, 0), 40° cone, range 18 m, intensity 8.
        /// The whole featured vehicle sits 6–11° off the cone axis
        /// (inside); all four parked bays sit 25–55° off it
        /// (outside), so the rim light separates the featured
        /// vehicle from the dark bay without lighting the bays.</summary>
        private static readonly Vector3 RimSpotLocalPos = new Vector3(0f, 6.5f, -11f);
        private static readonly Vector3 RimSpotLocalTarget = new Vector3(0f, 1f, 0f);
        private const float RimSpotAngle = 40f;
        private const float RimSpotRange = 18f;
        private const float RimSpotIntensity = 8f;

        private Camera mainCamera;
        private ChaseCamera chaseCamera;
        private Rect savedViewport = new Rect(0f, 0f, 1f, 1f);
        // 2026-12-02 (Jesse, build #33): true while the hangar is in
        // full-screen mode (small 0.32 preview strip). Set by
        // GarageUI via SetCompactPreview; Show() applies it, so a
        // toggle before the hangar opens still lands.
        private bool compactPreview;
        // Build #356: backdrop drag region (screen fractions)
        // where orbit/pan/spin drags may start — set by GarageUI
        // per screen (station menu / full panel / SHIP VIEW) so
        // a drag starting on UI never orbits. Default: station
        // screen (right of the menu, above the bottom bar).
        private float dragMinX = 0.22f;
        private float dragMaxX = 1f;
        private float dragMinY = 0.09f;
        private Transform shownVehicle;
        // 2026-12-28 (Jesse video, Hermes Ring): the docked
        // hangar shell + parked ships flickered on/off, the
        // exterior pad showing through between tunnel frames.
        // Framing read the LIVE vehicle position every frame
        // while the hangar root stays where Show() placed it,
        // so a docked vehicle settling/bobbing/sliding a metre
        // or so moved the fit camera across the shell-hide
        // boundary and back. Anchor framing to the position
        // captured at Show()/switch; the vehicle may bob
        // inside the shell, the camera and shell decision
        // stay put.
        private Vector3 shownAnchorPosition;
        private bool shownAnchorValid;
        // Shell show/hide dwell: a changed decision must hold
        // this long before it applies (orbiting across the
        // boundary still hides/shows, just without strobing).
        private bool shellDecisionPending;
        private bool shellDecisionWanted;
        private float shellDecisionTimer;
        private const float ShellDecisionDwellSeconds = 0.4f;
        // 2026-12-28 (Jesse video, Helios load Slot 1): the shell
        // strobed exterior/interior every ~0.4 s after a docked
        // load -- the dwell cadence itself. Whatever input was
        // oscillating (settling vehicle / poller / bounds), a
        // settled shell decision now LATCHES for the visit:
        // same vehicle, same preview, same environment, no
        // orbit/pan means the shell never flips again. Orbit,
        // pan, preview, switch or environment change re-decide.
        private bool shellDecisionLatched;
        private bool shellDecisionLatchedValue;
        private Transform shellDecisionLatchedVehicle;
        private GameObject shellDecisionLatchedPreview;
        private HangarEnvironment shellDecisionLatchedEnv;
        private bool shellDecisionLatchedCompact;
        // Build #392: featured bounds cache (per featured
        // transform; preview/switch changes the transform).
        private Transform boundsCacheFor;
        private float boundsCacheRadius;
        private float boundsCacheCenterHeight;
        private float savedNearClip = 1.2f;
        private float savedFarClip = 3000f;
        private float savedFov = 60f;
        private bool savedHudVisible = true;
        private bool savedControlsVisible = true;
        private bool cameraSnapped;

        // 2026-11-29 (Jesse): hangar orbit — drag on the hangar
        // (left) half of the screen to rotate the camera around the
        // vehicle. Yaw offset in degrees from the default
        // front-right three-quarter framing; full 360° orbit, the
        // distance and height never change. Reset on every Show().
        private float orbitYawOffset;
        private int orbitTouchId = -1;
        private float orbitLastX;
        private bool orbitMouseDragging;

        /// <summary>Orbit speed: degrees of yaw per pixel dragged.</summary>
        private const float OrbitDegreesPerPixel = 0.25f;

        // 2026-11-30 (Jesse): hangar pan — move the camera's look
        // target around inside the hangar. panOffset is hangar-local
        // metres (x = right, y = forward/+Z of the hangar frame),
        // clamped so the target never leaves the floor. The camera
        // position itself is clamped separately in FramingWithPan so
        // it can never end up under the floor or outside the walls.
        private Vector2 panOffset;
        private int panTouchA = -1;
        private int panTouchB = -1;
        private Vector2 panLastMid;
        private bool panMouseDragging;
        private Vector2 panLastMouse;

        /// <summary>Pan target clamp (hangar-local metres). Interior
        /// is ~24.7 m wide (X +/-12.33) x ~28.3 m long (Z +/-14.14).</summary>
        private const float PanMaxX = 8f;
        private const float PanMaxZ = 9f;

        /// <summary>Camera position clamp (hangar-local metres):
        /// inside the walls, above the floor. NOTE: this box alone
        /// can NOT keep the camera under the roof — the shelter is
        /// a barrel vault (see the vault note at VaultCeilingTop),
        /// so a box corner (high x + high y) pokes through the
        /// curved roof. FramingWithPan pulls the camera back
        /// inside the vault after this clamp; never rely on the
        /// box alone for the ceiling.</summary>
        private const float PanCameraMaxX = 11f;
        private const float PanCameraMaxZ = 13f;
        private const float PanCameraMinY = 0.8f;
        private const float PanCameraMaxY = 7.5f;

        // 2026-12-02 (Jesse): the shelter is a BARREL VAULT, not
        // a box — the ceiling drops steeply toward the sides, so
        // the rectangular clamp above is NOT enough on its own: it
        // lets the camera poke through the curved roof for long
        // vehicles. The Batmobile at its 2.30x default was 13.11 m
        // and framed from 20.3 m, so the camera ended up outside
        // the roof (1.1 m from the concrete) and the whole hangar
        // view was the Arch's beige concrete — screenshot 226 at
        // Rustport, vehicle invisible. (2026-12-02: the Batmobile
        // default is now 1.725x, 9.83 m — it frames closer, so
        // this vault check has even more room; the 2.30x figure
        // above is the incident as it happened.) Ceiling measured from the
        // shipped GLB (hangar-local, floor y = 0; identical at
        // every z, it is a true barrel): x = 0 -> 10.08 m,
        // x = 3 -> 9.67, x = 5 -> 8.91, x = 7 -> 7.63,
        // x = 9 -> 5.50, x = 11 -> 4.19. The parabola
        // 10.08 - 0.06*x^2 sits below the true ceiling everywhere
        // (by 0.13..1.37 m); the camera keeps a further 1.0 m
        // below it (VaultCameraMargin), so the roof can never fill
        // the frame. IsInsideVault / the pull in FramingWithPan.
        private const float VaultCeilingTop = 10.08f;
        private const float VaultCeilingCurve = 0.06f;
        private const float VaultCameraMargin = 1.0f;

        /// <summary>
        /// True when a hangar-local position sits inside the vault
        /// (below the conservative ceiling parabola). The
        /// rectangular clamp keeps x/z in range and y above the
        /// floor; this is the roof check it cannot do.
        /// </summary>
        private static bool IsInsideVault(Vector3 localPos)
        {
            float maxY = VaultCeilingTop - VaultCameraMargin
                - VaultCeilingCurve * localPos.x * localPos.x;
            return localPos.y <= maxY;
        }

        // 2026-11-30 (Jesse): hangar vehicle spin — rotate the
        // FEATURED vehicle itself, showroom-turntable style. The
        // spin turns the visual Body child (and the preview model,
        // when one is shown), NOT the vehicle root: the root's
        // rotation is re-asserted every frame by
        // VehicleController, so a root spin never showed on the
        // phone. The Body is the only thing the player sees, and
        // nothing else writes its local rotation — so the spin
        // always lands. Base local yaw is captured at Show() /
        // switch, so a vehicle whose Body is pre-rotated keeps its
        // facing. The controller's internal heading is never
        // touched, so Hide() restores the exact world facing and
        // the save (position only, no rotation) is never involved.
        // Reset on every Show() and on every vehicle switch, like
        // the pan. The parked display ships never spin — only the
        // featured vehicle.
        private float spinYawOffset;
        private float snapshotYaw;
        private Transform spinBody;
        private Vector3 spinBodyBaseEuler;
        // 2026-12-12 (build #378 — v370 hangar engines): the
        // engine glow parts (exhaust discs + flame plumes) are
        // built as direct children of the vehicle ROOT
        // (VehicleBuilder.AddRearExhaustFlame), not of Body — so
        // spinning Body alone left the glows floating beside the
        // ship (Specter at Nehébru). While the hangar is shown
        // they ride under this node instead: a child of the root
        // at the origin, turned by the same spinYawOffset as
        // Body. Their local transforms stay in vehicle space, so
        // VehicleController's flame-length / disc-pulse writes
        // keep working unchanged, and reparenting them back to
        // the root on exit restores their exact placement.
        // 2026-12-13 (build #383 — hangar turrets, Jesse v374
        // Blackjack/Kaamo screenshot): the fitted turret heads
        // are the same shape of bug — VehicleTurretSystem builds
        // "Turret1"/"Turret2" as direct children of the vehicle
        // ROOT at their root-space mounts, so the spinning Body
        // turned away and left the turret floating detached in
        // the middle of the hangar. They ride this same node
        // now (renamed spinAttach*): mount position, head scale
        // and aimed yaw stay in vehicle space under the node,
        // the hangar gate in VehicleTurretSystem stops tracking
        // while docked so nothing fights the node, and detach
        // on exit restores the exact built placement. Parenting
        // the heads to Body instead was rejected: Body carries
        // a ~0.002 model scale and a Y offset on most vehicles,
        // which would shrink and shift the turret.
        private Transform spinAttachNode;
        private Transform spinAttachVehicle;
        private readonly List<Transform> spinAttachParts = new List<Transform>();
        private Vector3 framingForward = Vector3.forward;
        private int spinTouchId = -1;
        private float spinLastX;
        private bool spinMouseDragging;
        private bool spinAutoActive;
        private GameObject spinCanvasGO;
        private GameObject spinButtonGO;
        private Text spinButtonLabel;
        private Image spinButtonImage;

        /// <summary>Spin speed: degrees of vehicle yaw per pixel
        /// dragged (same feel as the orbit).</summary>
        private const float SpinDegreesPerPixel = 0.25f;

        /// <summary>Auto-spin speed: degrees per second while the
        /// SPIN button toggle is on.</summary>
        private const float SpinAutoDegreesPerSecond = 30f;

        // 2026-12-02 (Jesse): the preview-window screens are ALL
        // gone. There used to be two live screens fed by cameras
        // rendering into RenderTextures — a back-wall screen and a
        // front screen above the doors — but neither texture ever
        // showed on the phone ("the viewer is still not working"),
        // so both read as flat dark wall. The front screen went
        // with the doors; the back screen is removed here at
        // Jesse's word ("take it out"). The open doorway is the
        // view now: the world outside the garage, seen directly
        // by the main camera with no RenderTexture in the way.
        // Note the orientation the old comments got wrong: the
        // loader flips Z, so in Unity space the doors are at
        // local -Z and the back wall at local +Z. The "back"
        // screen never sat on the back wall — at z -15.25 it hung
        // 1.75 m inside the doorway, between the vehicle and the
        // outside. The removed "front" screen (z +16.95) likewise
        // never sat in the doorway; it was 1.65 m behind the
        // back wall.

        // 2026-11-30 (Jesse): GoF2-style parked ships in bays
        // around the featured vehicle, small yaws off facing +Z
        // so the row reads as parked, not paraded.
        // 2026-12-30 (Jesse, Pirate Outpost screenshot): vehicles
        // must not appear cut off in the hangar. The old front
        // bays (+/-8, +6.5) sat beside / in front of the default
        // camera, so those vehicles filled the foreground and
        // ran off the screen edges (and under the station menu).
        // All four bays now sit BEHIND the featured vehicle from
        // the default camera (negative z), staggered left/right
        // (the lens shift frames the featured vehicle right of
        // centre, so the right bays sit closer in than the left),
        // and the framing distance grows to fit the whole
        // ensemble inside the safe rect (EnsembleFitDistance).
        // Bay spacing: ~9.5 m front-to-back per column and
        // ~15 m left-to-right, back row offset outward so it
        // reads beside the front row instead of hidden behind it, with parked display models scaled
        // to ParkedMaxRadius, so neighbours do not intersect.
        private const int ParkedBayCount = 4;
        private static readonly Vector3[] ParkedBayLocalPos = new Vector3[]
        {
            new Vector3(-9.5f, 0f, -1.5f),
            new Vector3(5.5f, 0f, -3.5f),
            new Vector3(-9.75f, 0f, -11.25f),
            new Vector3(6.75f, 0f, -12.75f),
        };
        private static readonly float[] ParkedBayLocalYaw = new float[] { 12f, -12f, -8f, 8f };

        /// <summary>2026-12-30 (Jesse): parked display models are
        /// scaled down (display only — the stocked vehicle itself
        /// is untouched) so their bounding-sphere radius never
        /// exceeds this: a 9.8 m Batmobile / 13.8 m Batwing in a
        /// bay otherwise engulfs its neighbours and runs off
        /// screen no matter where the camera sits. 3.6 m keeps a
        /// normal car (radius ~3.8 m) essentially full size.</summary>
        private const float ParkedMaxRadius = 3.6f;

        // Build #413 (Jesse 2026-12-18): no fixed filler ships.
        // The parked bays display ships actually stocked at THIS
        // hangar (ChooseParkedIds), seeded per hangar, so every
        // hangar shows a different set — the old Duster / Bulwark
        // / Mammoth / DeLorean row appeared in every garage.

        private readonly List<GameObject> parkedRoots = new List<GameObject>();
        // 2026-12-30: measured parked bounds (parallel to
        // parkedRoots) for the ensemble fit — measuring renderers
        // every frame would cost more than the fit itself.
        private readonly List<float> parkedRadii = new List<float>();
        private readonly List<float> parkedCenterHeights = new List<float>();

        // 2026-11-30 (Jesse): try-before-you-buy hangar preview —
        // tapping an unowned vehicle shows THAT vehicle featured in
        // the hangar without buying it. The preview is a display-only
        // build (BuildDisplayVehicle / BuildDisplayModVehicle: no
        // gameplay components, colliders off), parented to the live
        // vehicle at local origin so it stands exactly where the
        // featured vehicle stands and follows the hangar spin
        // (ApplySpin rotates the live vehicle; the preview rides
        // along). The live vehicle's own renderers are hidden while
        // it lasts — its colliders stay live, which is what makes
        // SpinHit claim a drag starting on the preview model.
        // Nothing is purchased, equipped or saved: CurrentVehicle,
        // OwnedVehicles and the save file are untouched, and the
        // preview can never be driven — CloseGarage, buying or
        // switching all clear it first.
        private GameObject previewRoot;
        private readonly List<Renderer> hiddenLiveRenderers = new List<Renderer>();

        /// <summary>Built-in vehicle currently previewed, if any.</summary>
        public VehicleId? PreviewVehicleId { get; private set; }

        /// <summary>Mod vehicle currently previewed, if any.</summary>
        public string PreviewModId { get; private set; }

        /// <summary>True while a preview model is the featured vehicle.</summary>
        public bool IsPreviewing { get { return previewRoot != null; } }

        /// <summary>Build #396: the preview build itself, so the
        /// Christmas/Halloween pages can re-composite the texture
        /// decorations on it live (build #397, texture-only).</summary>
        public GameObject PreviewRoot { get { return previewRoot; } }

        /// <summary>Build #396: decorations changed the featured
        /// vehicle's silhouette (hat/tree) — drop the bounds cache
        /// and re-frame so nothing is cropped.</summary>
        public void RefreshFeaturedFraming()
        {
            boundsCacheFor = null;
            if (IsShown)
            {
                SnapCameraToVehicle();
            }
        }

        /// <summary>
        /// What the camera sizes its framing from: the preview model
        /// while one is shown (its own collider sizes the shot, so a
        /// 7.5 m Mammoth preview is not framed at Batmobile
        /// distance), else the live player vehicle. Same position
        /// either way — the preview is parented to the live vehicle
        /// at local origin.
        /// </summary>
        private Transform FeaturedTransform
        {
            get { return previewRoot != null ? previewRoot.transform : shownVehicle; }
        }

        /// <summary>
        /// Shows the hangar around the given vehicle (the player's
        /// live vehicle). Returns false when the hangar or the camera
        /// is unavailable — the caller opens the garage without the
        /// hangar view in that case.
        /// </summary>
        public bool Show(Transform vehicle)
        {
            // 2026-12-04 (build #110 — Jesse): re-entry guard.
            // The CONTINUE load path can double-open the garage for
            // one visit — the zone auto-dock (GarageZone.Update) and
            // the #71 docked-save restore
            // (GameManager.RestoreDockedHangarAfterLoad) both call
            // OpenGarage, and they can land in the same frame. A
            // second Show() used to overwrite savedViewport with the
            // already-narrowed rect (and savedHudVisible /
            // savedControlsVisible with the already-hidden state),
            // so the next Hide() "restored" the camera to the left
            // half of the screen and left the HUD hidden — the
            // half-screen hangar glitch Jesse saw after CONTINUE.
            // Already shown means already saved: a no-op that
            // reports success, so OpenGarage still clears the dim.
            if (IsShown)
            {
                s_shown = this;
                // Build #359: a repeat Show (double-open) still
                // re-resolves the shell — if the first open raced
                // the environment poller and picked the garage
                // GLB at a space station, this corrects it.
                if (vehicle != null)
                {
                    ResolveSpaceStationEnvironment(vehicle.position);
                }
                if (CurrentEnvironment != shownEnvironment)
                {
                    ApplyEnvironmentLighting();
                    ApplyHangarTheme(GameManager.CurrentWorld);
                    shownEnvironment = CurrentEnvironment;
                }
                // 2026-12-28 (Jesse video): a docked LOAD can
                // re-open the garage while the hangar is still
                // shown, with the vehicle respawned / moved to
                // the saved spot. The old re-entry path kept the
                // stale anchor + hangar placement, so framing
                // sat on the shell boundary and strobed. If the
                // vehicle changed or moved, re-place, re-anchor
                // and re-snap exactly like a fresh Show.
                if (vehicle != null
                    && (vehicle != shownVehicle
                        || !shownAnchorValid
                        || Vector3.Distance(vehicle.position,
                            shownAnchorPosition) > 0.5f))
                {
                    shownVehicle = vehicle;
                    PlaceHangar(vehicle);
                    shownAnchorPosition = vehicle.position;
                    shownAnchorValid = true;
                    shellDecisionPending = false;
                    shellDecisionTimer = 0f;
                    shellDecisionLatched = false;
                    boundsCacheFor = null;
                    snapshotYaw = vehicle.eulerAngles.y;
                    spinYawOffset = 0f;
                    ResolveSpinBody();
                    framingForward = vehicle.forward;
                    framingForward.y = 0f;
                    if (framingForward.sqrMagnitude < 0.001f)
                    {
                        framingForward = Vector3.forward;
                    }
                    else
                    {
                        framingForward.Normalize();
                    }
                    RefreshParkedShips();
                    SnapCameraToVehicle();
                }
                return true;
            }
            if (vehicle == null)
            {
                Debug.LogWarning("[HangarView] Show called with no vehicle.");
                return false;
            }
            // 2026-11-30 preview: never carry a stale preview into a
            // fresh hangar visit (Hide clears it, but be safe).
            ClearPreview();
            EnsureBuilt();
            if (!hangarBuilt)
            {
                return false;
            }
            if (chaseCamera == null)
            {
                chaseCamera = FindFirstObjectByType<ChaseCamera>();
            }
            if (chaseCamera != null)
            {
                mainCamera = chaseCamera.GetComponent<Camera>();
            }
            if (mainCamera == null)
            {
                Debug.LogWarning("[HangarView] No main camera (ChaseCamera) found.");
                return false;
            }

            savedViewport = mainCamera.rect;
            savedNearClip = mainCamera.nearClipPlane;
            savedFarClip = mainCamera.farClipPlane;
            savedFov = mainCamera.fieldOfView;
            boundsCacheFor = null;
            savedHudVisible = HUD.IsCreated && HUD.Instance.IsHUDVisible;
            savedControlsVisible = MobileControls.IsCreated && MobileControls.Instance.IsVisible;

            if (chaseCamera.FreeLookEnabled)
            {
                chaseCamera.SetFreeLook(false);
            }

            // Build #359: resolve Space from the vehicle position
            // BEFORE the shell is chosen (see
            // ResolveSpaceStationEnvironment) — a space station
            // always shows its space hangar, never the garage GLB.
            ResolveSpaceStationEnvironment(vehicle.position);
            PlaceHangar(vehicle);
            shownAnchorPosition = vehicle.position;
            shownAnchorValid = true;
            shellDecisionPending = false;
            shellDecisionTimer = 0f;
            ApplyEnvironmentLighting();
            ApplyHangarTheme(GameManager.CurrentWorld);
            shownEnvironment = CurrentEnvironment;
            UpdateSpinButtonVisual();
            hangarRoot.SetActive(true);

            chaseCamera.RestoreOwnShipRenderers();
            chaseCamera.enabled = false;
            // Build393: the featured vehicle must be set BEFORE
            // ApplyHangarViewport measures its bounds — it used to
            // fit the lens to a null/stale vehicle on Show.
            shownVehicle = vehicle;
            // 2026-12-02 (Jesse, build #33): compact (full-screen)
            // mode narrows the viewport and widens the FOV — see the
            // constants above. Applied here too (not only in
            // SetCompactPreview) so a toggle made while the hangar
            // is closed still lands on the next Show().
            ApplyHangarViewport();

            if (HUD.IsCreated)
            {
                HUD.Instance.SetHUDVisible(false);
            }
            if (MobileControls.IsCreated)
            {
                MobileControls.Instance.SetVisible(false);
            }

            shownVehicle = vehicle;
            cameraSnapped = false;
            orbitYawOffset = 0f;
            orbitTouchId = -1;
            orbitMouseDragging = false;
            panOffset = Vector2.zero;
            panTouchA = -1;
            panTouchB = -1;
            panMouseDragging = false;
            // 2026-11-30 vehicle spin: the spin starts from the
            // vehicle's true heading, and the camera frames from
            // that heading — not the live forward, or the camera
            // would swing around with the vehicle and no spin
            // would be visible.
            spinYawOffset = 0f;
            spinTouchId = -1;
            spinMouseDragging = false;
            spinAutoActive = false;
            snapshotYaw = vehicle.eulerAngles.y;
            ResolveSpinBody();
            framingForward = vehicle.forward;
            framingForward.y = 0f;
            if (framingForward.sqrMagnitude < 0.001f)
            {
                framingForward = Vector3.forward;
            }
            else
            {
                framingForward.Normalize();
            }
            EnsureSpinButton();
            if (spinCanvasGO != null)
            {
                UpdateSpinButtonVisual();
                spinCanvasGO.SetActive(true);
            }
            IsShown = true;
            s_shown = this;
            RefreshParkedShips();
            SnapCameraToVehicle();
            return true;
        }

        /// <summary>
        /// 2026-12-02 (Jesse, build #33): full-screen hangar view —
        /// narrows the camera to the 0.32 strip, widens the FOV to
        /// 70 and reframes (distance ×1.15) so the ship still fits
        /// the small view; called by GarageUI.SetFullScreen. While
        /// the hangar is closed this only stores the flag — the
        /// camera is the chase camera then, and its rect/FOV belong
        /// to it; Show() applies the stored mode. Safe to call when
        /// not shown.
        /// </summary>
        public void SetCompactPreview(bool compact)
        {
            compactPreview = compact;
            if (mainCamera == null || !IsShown)
            {
                return;
            }
            ApplyHangarViewport();
            SnapCameraToVehicle();
        }

        /// <summary>
        /// Build #356: full-screen viewport + lens shift. The
        /// camera always renders the whole screen so no part of
        /// the framebuffer keeps the stale gameplay frame; the
        /// projection principal point shifts so the featured
        /// vehicle (framed on the view axis) lands at
        /// StationVehicleScreenX, or CompactVehicleScreenX in
        /// SHIP VIEW. NDC x of an on-axis point is -m02, so
        /// m02 = 1 - 2*screenX. Reset on Hide().
        /// </summary>
        private void ApplyHangarViewport()
        {
            if (mainCamera == null)
            {
                return;
            }
            mainCamera.rect = new Rect(0f, 0f, HangarViewportWidth, 1f);
            // Build #392: bounds-fit framing (see the safe-rect
            // constants). FOV adapts to the featured bounds;
            // near plane drops to 0.3 so a small vehicle can
            // frame close without its nose clipping (restored
            // on Hide); far covers fit distance + radius.
            float radius;
            float centerHeight;
            FeaturedBounds(out radius, out centerHeight);
            float aspect = mainCamera.aspect > 0.1f
                ? mainCamera.aspect : 16f / 9f;
            mainCamera.fieldOfView = FeaturedFov(radius, aspect);
            // Build393: near scales with the hull (giant ships) and
            // far is BOUNDED to the hangar + doorway view. The old
            // far kept whatever gameplay left behind (up to ~29 km
            // behind the City Destroyer) against a 0.3 m near —
            // depth precision collapsed and shell panels z-fought /
            // flickered; planet discs and their labels 3 km out
            // also rendered through the hangar opening.
            mainCamera.nearClipPlane = Mathf.Clamp(radius * 0.02f, 0.3f, 50f);
            float screenX = compactPreview
                ? CompactVehicleScreenX : StationVehicleScreenX;
            float fitDist = FitDistance(radius, compactPreview,
                aspect, mainCamera.fieldOfView);
            // 2026-12-28: 600 m far let the exterior pad /
            // lighthouse / planet discs render through the
            // doorway and any shell gap; 160 m still covers
            // the room + doorway view.
            float hangarFar = fitDist + radius + 160f;
            Matrix4x4 projection = Matrix4x4.Perspective(
                mainCamera.fieldOfView, aspect,
                mainCamera.nearClipPlane, hangarFar);
            projection[0, 2] = 1f - 2f * screenX;
            projection[1, 2] = 1f - 2f * VehicleScreenY;
            mainCamera.projectionMatrix = projection;
        }

        /// <summary>
        /// Build #356: GarageUI tells the hangar view which part
        /// of the screen is exposed backdrop (orbit/pan/spin
        /// drags may only start there — never on the station
        /// menu, the hangar panel, or the bottom bar). Fractions
        /// of screen width/height; an empty region (maxX &lt;=
        /// minX) disables backdrop drags (full-width panel).
        /// </summary>
        public void SetBackdropDragRegion(float minX, float maxX, float minY)
        {
            dragMinX = minX;
            dragMaxX = maxX;
            dragMinY = minY;
        }

        private bool InBackdropDragRegion(Vector2 screenPos)
        {
            return screenPos.x >= Screen.width * dragMinX
                && screenPos.x < Screen.width * dragMaxX
                && screenPos.y >= Screen.height * dragMinY;
        }

        /// <summary>
        /// Exits the hangar: hides it, restores the chase camera
        /// (which lerps back on its own), the full viewport, and the
        /// HUD / touch controls. Safe to call when not shown.
        /// </summary>
        public void Hide()
        {
            if (!IsShown)
            {
                return;
            }
            IsShown = false;
            if (s_shown == this)
            {
                s_shown = null;
            }
            // 2026-11-30 preview: drop the preview model and show
            // the live vehicle again before the chase camera takes
            // over (IsShown is already false, so this skips the
            // parked-ship refresh / camera snap).
            ClearPreview();
            DestroyParkedShips();
            panTouchA = -1;
            panTouchB = -1;
            panMouseDragging = false;
            // 2026-11-30 vehicle spin: the spin is visual-only —
            // restore the vehicle's true heading before the chase
            // camera takes over, so leaving the hangar never
            // changes the vehicle's facing in the world.
            spinTouchId = -1;
            spinMouseDragging = false;
            spinAutoActive = false;
            RestoreVehicleYaw();
            if (spinCanvasGO != null)
            {
                spinCanvasGO.SetActive(false);
            }
            // 2026-11-29 jump gate: the hangar environment resets to
            // Ground when the garage closes (the dock zone sets it
            // again on the next entry).
            CurrentEnvironment = HangarEnvironment.Ground;
            shownEnvironment = HangarEnvironment.Ground;
            shownVehicle = null;
            shownAnchorValid = false;
            shellDecisionPending = false;
            shellDecisionTimer = 0f;
            // Build #389 (381): if an oversize ship hid the shell,
            // restore it so the next visit starts from the normal
            // shell state (Show re-applies theme/visibility anyway,
            // but never leave the flag latched).
            UpdateOversizeShell(false);
            if (hangarRoot != null)
            {
                hangarRoot.SetActive(false);
            }
            if (mainCamera != null)
            {
                // 2026-12-04 (build #110): a saved viewport narrower
                // than full can only be a stale double-Show capture
                // (the rect was already narrowed when Show ran) —
                // restoring it would strand the camera on the left
                // half forever. Restore full instead.
                Rect restore = savedViewport;
                if (restore.width < 0.99f)
                {
                    restore = new Rect(0f, 0f, 1f, 1f);
                }
                mainCamera.rect = restore;
                mainCamera.nearClipPlane = savedNearClip;
                mainCamera.farClipPlane = savedFarClip;
                mainCamera.fieldOfView = savedFov;
                // Build #356: drop the lens shift with the hangar.
                mainCamera.ResetProjectionMatrix();
            }
            if (chaseCamera != null)
            {
                chaseCamera.enabled = true;
            }
            if (HUD.IsCreated)
            {
                HUD.Instance.SetHUDVisible(savedHudVisible);
            }
            if (MobileControls.IsCreated)
            {
                MobileControls.Instance.SetVisible(savedControlsVisible);
            }
        }

        /// <summary>
        /// 2026-12-04 (build #110 — Jesse): belt-and-braces — after
        /// the garage closes, the main camera must be full-viewport
        /// with the chase camera enabled, whatever state the hangar
        /// view machine is in. A double-Show (see Show) could leave
        /// savedViewport narrowed, and a missed Hide could leave the
        /// camera narrowed with IsShown already false; this forces
        /// the known-good gameplay state unconditionally. Called by
        /// GarageUI.CloseGarage after Hide(). Safe to call when the
        /// hangar was never shown (mainCamera is null until the
        /// first Show, and the rect was never narrowed then).
        /// </summary>
        public void EnsureGameplayViewport()
        {
            if (mainCamera != null)
            {
                mainCamera.rect = new Rect(0f, 0f, 1f, 1f);
                mainCamera.ResetProjectionMatrix();
            }
            if (chaseCamera != null)
            {
                chaseCamera.enabled = true;
            }
        }

        /// <summary>
        /// Frames the camera on the shown vehicle right now (no
        /// smoothing). Used by Show() and by the headless repro.
        /// </summary>
        public void SnapCameraToVehicle()
        {
            if (!IsShown || mainCamera == null || shownVehicle == null)
            {
                return;
            }
            Vector3 cameraPos;
            Vector3 lookAt;
            FramingWithPan(out cameraPos, out lookAt);
            mainCamera.transform.position = cameraPos;
            mainCamera.transform.LookAt(lookAt);
            cameraSnapped = true;
        }

        /// <summary>
        /// 2026-12-01 (Jesse): the hangar spin is driven HERE, in
        /// Update — not in LateUpdate. The vehicle never visibly
        /// rotated on the phone even though the SPIN button toggled
        /// and the SPINNING label showed, and the whole spin chain
        /// checks out statically: the toggle writes spinAutoActive,
        /// ApplySpin advances spinYawOffset and writes the Body
        /// child's local yaw (the Body carries the visible mesh),
        /// nothing in the tree overwrites the Body's local
        /// rotation, the camera framing is fixed, and the game is
        /// NOT paused in the garage (only PauseMenu / PhotoMode
        /// ever set timeScale 0). So the LateUpdate-only drive was
        /// the remaining failure point: Update is the phase every
        /// other live system uses while docked (VehicleController,
        /// NPCs, MobileControls), so the turntable advances there.
        /// The camera snap / lerp stays in LateUpdate, where it
        /// belongs (after all movement), and frames the
        /// already-spun vehicle. Guarded by IsShown so the spin
        /// can never run on a vehicle driving in the world.
        /// </summary>
        private void Update()
        {
            if (!IsShown || shownVehicle == null)
            {
                return;
            }
            // Build #359: if an environment poller flips the flag
            // after Show (the race behind the garage-shell-at-a-
            // space-station screenshots), swap the shell live
            // instead of keeping the wrong one for the visit.
            if (CurrentEnvironment != shownEnvironment)
            {
                ApplyEnvironmentLighting();
                ApplyHangarTheme(GameManager.CurrentWorld);
                shownEnvironment = CurrentEnvironment;
                // Build393: the theme re-apply re-shows a shell;
                // if framing had hidden it (oversize / camera
                // outside), re-assert now instead of flashing the
                // shell for a frame until LateUpdate.
                if (oversizeShellHidden)
                {
                    UpdateOversizeShell(true);
                }
            }
            ApplySpin();
        }

        private void LateUpdate()
        {
            if (!IsShown || mainCamera == null)
            {
                return;
            }
            // Follow the LIVE player vehicle: a SWITCH in the garage
            // respawns it at the same spot, and the hangar + camera
            // follow the new instance.
            Transform current = shownVehicle;
            if (GameManager.Instance != null && GameManager.Instance.PlayerVehicle != null)
            {
                current = GameManager.Instance.PlayerVehicle.transform;
            }
            if (current != null && current != shownVehicle)
            {
                // 2026-11-30 vehicle spin: the old vehicle leaves
                // with its true heading restored (it is being
                // replaced, but never leave a spun transform
                // behind), and the spin restarts from the new
                // vehicle's heading.
                spinTouchId = -1;
                spinMouseDragging = false;
                spinAutoActive = false;
                RestoreVehicleYaw();
                shownVehicle = current;
                spinYawOffset = 0f;
                snapshotYaw = shownVehicle.eulerAngles.y;
                ResolveSpinBody();
                framingForward = shownVehicle.forward;
                framingForward.y = 0f;
                if (framingForward.sqrMagnitude < 0.001f)
                {
                    framingForward = Vector3.forward;
                }
                else
                {
                    framingForward.Normalize();
                }
                UpdateSpinButtonVisual();
                PlaceHangar(shownVehicle);
                shownAnchorPosition = shownVehicle.position;
                shownAnchorValid = true;
                shellDecisionPending = false;
                shellDecisionTimer = 0f;
                RefreshParkedShips();
                cameraSnapped = false;
            }
            // 2026-11-30 preview: the preview is parented to the
            // live vehicle — if that vehicle was respawned or
            // destroyed under us (a switch that did not go through
            // the garage actions), the preview is stale: drop it
            // and show the real vehicle again.
            if (previewRoot != null
                && (shownVehicle == null || previewRoot.transform.parent != shownVehicle))
            {
                ClearPreview();
            }
            if (shownVehicle == null)
            {
                return;
            }
            UpdateOrbitDrag();
            UpdatePanDrag();
            UpdateSpinDrag();
            // 2026-12-01: the spin itself runs in Update(), not
            // here — see Update() for why.
            Vector3 cameraPos;
            Vector3 lookAt;
            FramingWithPan(out cameraPos, out lookAt);
            if (!cameraSnapped)
            {
                mainCamera.transform.position = cameraPos;
                mainCamera.transform.LookAt(lookAt);
                cameraSnapped = true;
                return;
            }
            // 2026-12-28: never lerp through the shell wall --
            // if the camera is far from its framing target
            // (entry, switch, preview change), snap. The lerp
            // path from the chase position clipped through
            // walls/floor on the way in.
            if (Vector3.Distance(mainCamera.transform.position,
                    cameraPos) > 2.5f)
            {
                mainCamera.transform.position = cameraPos;
                mainCamera.transform.LookAt(lookAt);
                return;
            }
            float k = 1f - Mathf.Exp(-6f * Time.deltaTime);
            mainCamera.transform.position = Vector3.Lerp(mainCamera.transform.position, cameraPos, k);
            mainCamera.transform.LookAt(lookAt);
        }

        /// <summary>
        /// 2026-11-29 (Jesse): drag-to-orbit while the hangar is
        /// shown. Build #356: only touches that START on the
        /// exposed backdrop (SetBackdropDragRegion — station
        /// screen right of the menu, SHIP VIEW strip) orbit; the
        /// station menu / hangar panel / bottom bar buttons must
        /// never orbit. Touch on the phone; mouse in the editor.
        /// </summary>
        private void UpdateOrbitDrag()
        {
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    if (orbitTouchId < 0)
                    {
                        if (touch.phase == TouchPhase.Began
                            && InBackdropDragRegion(touch.position)
                            && !TouchBeganOnSpinButton(touch.position))
                        {
                            // 2026-11-30 vehicle spin: a drag that
                            // starts ON the featured vehicle spins
                            // the vehicle itself, not the camera.
                            // Only the first finger can spin — a
                            // second finger is the pan gesture.
                            if (spinTouchId < 0 && Input.touchCount == 1
                                && SpinHit(touch.position))
                            {
                                spinTouchId = touch.fingerId;
                                spinLastX = touch.position.x;
                                SetSpinAutoActive(false);
                            }
                            else
                            {
                                orbitTouchId = touch.fingerId;
                                orbitLastX = touch.position.x;
                            }
                        }
                    }
                    else if (touch.fingerId == orbitTouchId)
                    {
                        if (touch.phase == TouchPhase.Moved)
                        {
                            orbitYawOffset += (touch.position.x - orbitLastX) * OrbitDegreesPerPixel;
                            orbitLastX = touch.position.x;
                        }
                        else if (touch.phase == TouchPhase.Ended
                            || touch.phase == TouchPhase.Canceled)
                        {
                            orbitTouchId = -1;
                        }
                    }
                }
                return;
            }
            if (Input.GetMouseButtonDown(0)
                && InBackdropDragRegion(Input.mousePosition)
                && !TouchBeganOnSpinButton(Input.mousePosition))
            {
                // 2026-11-30 vehicle spin: a left-drag starting ON
                // the featured vehicle spins it; starting anywhere
                // else orbits the camera as before.
                if (SpinHit(Input.mousePosition))
                {
                    spinMouseDragging = true;
                    spinLastX = Input.mousePosition.x;
                    SetSpinAutoActive(false);
                }
                else
                {
                    orbitMouseDragging = true;
                    orbitLastX = Input.mousePosition.x;
                }
            }
            else if (Input.GetMouseButton(0) && orbitMouseDragging)
            {
                orbitYawOffset += (Input.mousePosition.x - orbitLastX) * OrbitDegreesPerPixel;
                orbitLastX = Input.mousePosition.x;
            }
            else if (Input.GetMouseButtonUp(0))
            {
                orbitMouseDragging = false;
                spinMouseDragging = false;
            }
        }

        /// <summary>
        /// 2026-11-30 (Jesse): hangar pan — two-finger drag moves
        /// the camera's look target around the hangar floor (mouse:
        /// right-drag). One-finger drag stays orbit, and a second
        /// finger cancels any orbit in progress. Both pan touches
        /// must start on the hangar half — the garage panel's
        /// buttons must never pan. The target moves with the
        /// finger's screen direction, projected onto the floor.
        /// Build #356: both touches must start on the exposed
        /// backdrop (SetBackdropDragRegion).
        /// </summary>
        private void UpdatePanDrag()
        {
            if (Input.touchCount >= 2)
            {
                if (panTouchA < 0)
                {
                    Touch t0 = Input.GetTouch(0);
                    Touch t1 = Input.GetTouch(1);
                    if ((t0.phase == TouchPhase.Began || t1.phase == TouchPhase.Began)
                        && InBackdropDragRegion(t0.position)
                        && InBackdropDragRegion(t1.position))
                    {
                        panTouchA = t0.fingerId;
                        panTouchB = t1.fingerId;
                        panLastMid = (t0.position + t1.position) * 0.5f;
                        // A second finger ends the orbit drag — the
                        // camera pans now, it does not also yaw.
                        orbitTouchId = -1;
                        // 2026-11-30 vehicle spin: the pan takes
                        // over from a spin drag too.
                        spinTouchId = -1;
                        spinMouseDragging = false;
                    }
                }
                else
                {
                    Touch ta;
                    Touch tb;
                    if (TryGetTouch(panTouchA, out ta) && TryGetTouch(panTouchB, out tb))
                    {
                        Vector2 mid = (ta.position + tb.position) * 0.5f;
                        if (ta.phase == TouchPhase.Moved || tb.phase == TouchPhase.Moved)
                        {
                            PanByScreenDelta(mid - panLastMid);
                        }
                        panLastMid = mid;
                        if (ta.phase == TouchPhase.Ended || ta.phase == TouchPhase.Canceled
                            || tb.phase == TouchPhase.Ended || tb.phase == TouchPhase.Canceled)
                        {
                            panTouchA = -1;
                            panTouchB = -1;
                        }
                    }
                    else
                    {
                        panTouchA = -1;
                        panTouchB = -1;
                    }
                }
                return;
            }
            if (panTouchA >= 0)
            {
                panTouchA = -1;
                panTouchB = -1;
            }
            if (Input.GetMouseButtonDown(1)
                && InBackdropDragRegion(Input.mousePosition))
            {
                panMouseDragging = true;
                panLastMouse = Input.mousePosition;
            }
            else if (Input.GetMouseButton(1) && panMouseDragging)
            {
                Vector2 mouse = Input.mousePosition;
                PanByScreenDelta(mouse - panLastMouse);
                panLastMouse = mouse;
            }
            else if (Input.GetMouseButtonUp(1))
            {
                panMouseDragging = false;
            }
        }

        private bool TryGetTouch(int fingerId, out Touch touch)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.fingerId == fingerId)
                {
                    touch = t;
                    return true;
                }
            }
            touch = default(Touch);
            return false;
        }

        /// <summary>
        /// Moves the pan target by a screen-space drag delta: right
        /// is the camera's ground-projected right, up is its
        /// ground-projected forward. Scale follows the framing
        /// distance (~0.02 m/px at Batmobile range), clamped to the
        /// floor bounds.
        /// </summary>
        private void PanByScreenDelta(Vector2 deltaPx)
        {
            if (mainCamera == null || FeaturedTransform == null || hangarRoot == null)
            {
                return;
            }
            float dist = FramingDistance(VehicleLength(FeaturedTransform));
            float metresPerPixel = dist * 0.0022f;
            Vector3 camRight = mainCamera.transform.right;
            camRight.y = 0f;
            if (camRight.sqrMagnitude < 0.001f)
            {
                camRight = Vector3.right;
            }
            else
            {
                camRight.Normalize();
            }
            Vector3 camFwd = mainCamera.transform.forward;
            camFwd.y = 0f;
            if (camFwd.sqrMagnitude < 0.001f)
            {
                camFwd = Vector3.forward;
            }
            else
            {
                camFwd.Normalize();
            }
            Vector3 worldDelta = (camRight * deltaPx.x + camFwd * deltaPx.y) * metresPerPixel;
            Vector3 localDelta = hangarRoot.transform.InverseTransformDirection(worldDelta);
            panOffset.x = Mathf.Clamp(panOffset.x + localDelta.x, -PanMaxX, PanMaxX);
            panOffset.y = Mathf.Clamp(panOffset.y + localDelta.z, -PanMaxZ, PanMaxZ);
        }

        // ------------------------------------------------------------------
        // Vehicle spin (2026-11-30, Jesse — showroom turntable)
        // ------------------------------------------------------------------

        /// <summary>
        /// Drives a claimed spin drag: horizontal movement rotates
        /// the featured vehicle in yaw. Touch and mouse share the
        /// claim made in UpdateOrbitDrag. A drag that starts on the
        /// SPIN button never reaches here (it is excluded at claim
        /// time — the button owns that press).
        /// </summary>
        private void UpdateSpinDrag()
        {
            if (spinTouchId >= 0)
            {
                Touch touch;
                if (!TryGetTouch(spinTouchId, out touch))
                {
                    spinTouchId = -1;
                    return;
                }
                if (touch.phase == TouchPhase.Moved)
                {
                    spinYawOffset += (touch.position.x - spinLastX) * SpinDegreesPerPixel;
                    spinLastX = touch.position.x;
                }
                else if (touch.phase == TouchPhase.Ended
                    || touch.phase == TouchPhase.Canceled)
                {
                    spinTouchId = -1;
                }
                return;
            }
            if (spinMouseDragging)
            {
                if (Input.GetMouseButton(0))
                {
                    spinYawOffset += (Input.mousePosition.x - spinLastX) * SpinDegreesPerPixel;
                    spinLastX = Input.mousePosition.x;
                }
                else
                {
                    spinMouseDragging = false;
                }
            }
        }

        /// <summary>
        /// Resolves the spin target for the shown vehicle: the
        /// "Body" child that carries the visible mesh, plus its
        /// base local yaw (kept, so a pre-rotated Body holds its
        /// facing). Called at Show() and on every vehicle switch.
        /// Null when the vehicle has no Body child — ApplySpin
        /// then falls back to spinning the root.
        /// </summary>
        private void ResolveSpinBody()
        {
            spinBody = null;
            spinBodyBaseEuler = Vector3.zero;
            if (shownVehicle != null)
            {
                Transform body = shownVehicle.Find("Body");
                if (body != null)
                {
                    spinBody = body;
                    spinBodyBaseEuler = body.localEulerAngles;
                }
            }
            // 2026-12-12 (build #378 — v370 hangar engines):
            // the engine glows join the turntable in ApplySpin,
            // not here — a just-spawned vehicle's controller
            // caches its Thruster disc by name in Start(), and
            // reparenting before that runs would hide it.
            // 2026-12-13 (build #383): the turret heads join
            // there too — VehicleTurretSystem builds/rebuilds
            // them in its own Update when the loadout version
            // changes (fitting a turret in this hangar), so
            // ApplySpin re-scans every frame instead of
            // attaching once here.
        }

        /// <summary>
        /// Applies the spin to the featured vehicle's VISIBLE
        /// mesh. Runs in Update (2026-12-01: moved out of
        /// LateUpdate — the spin never rotated on the phone from
        /// LateUpdate even though the toggle and label worked;
        /// Update is the phase that provably ticks while docked).
        /// The spin turns the Body child's local yaw (or the
        /// preview model, when one is shown — the live Body's
        /// renderers are hidden then), so it can never be undone
        /// by VehicleController re-asserting the root's heading
        /// for the frame. The controller's heading, and therefore
        /// the world facing on exit, is never changed. Falls back
        /// to the root when a vehicle has no Body child.
        /// </summary>
        private void ApplySpin()
        {
            if (shownVehicle == null)
            {
                return;
            }
            if (spinAutoActive)
            {
                // Unscaled time: the turntable is UI, not
                // gameplay — it keeps turning even if the game
                // is ever paused or frozen while docked.
                spinYawOffset += SpinAutoDegreesPerSecond * Time.unscaledDeltaTime;
            }
            // The Body may have been rebuilt under us since
            // Show() (repaint / switch / mod reload) — a stale
            // cached reference goes Unity-null, so re-resolve
            // before choosing the branch instead of trusting
            // the cache.
            if (previewRoot == null && spinBody == null)
            {
                ResolveSpinBody();
            }
            // Preview shown: spin the preview model (parented at
            // local origin, base rotation identity) instead of the
            // hidden live Body.
            if (previewRoot != null)
            {
                previewRoot.transform.localRotation =
                    Quaternion.Euler(0f, spinYawOffset, 0f);
                // 2026-12-13 (build #383): keep the live
                // vehicle's glows + turret heads on the
                // turntable at the same angle while previewing
                // (their renderers are hidden with the live
                // vehicle) — a turret fitted during the preview
                // joins here, so clearing the preview never
                // reveals it detached from the spun ship.
                AttachSpinAttachedParts();
                if (spinAttachNode != null)
                {
                    spinAttachNode.localRotation =
                        Quaternion.Euler(0f, spinYawOffset, 0f);
                }
                return;
            }
            if (spinBody != null)
            {
                spinBody.localRotation = Quaternion.Euler(
                    spinBodyBaseEuler.x,
                    spinBodyBaseEuler.y + spinYawOffset,
                    spinBodyBaseEuler.z);
                // 2026-12-12 (build #378 — v370 hangar engines):
                // the engine glows turn by exactly the Body's
                // spin yaw, so the plumes stay on the nozzles.
                // 2026-12-13 (build #383): the turret heads turn
                // by the same yaw, so they stay on their mounts.
                // Attach runs here, in Update, so a just-spawned
                // controller's Start() has already cached its
                // Thruster disc by name; it re-scans the root
                // every frame (cheap: one child list) so a
                // turret rebuilt by a loadout change in the
                // hangar joins the turntable the next frame.
                AttachSpinAttachedParts();
                if (spinAttachNode != null)
                {
                    spinAttachNode.localRotation =
                        Quaternion.Euler(0f, spinYawOffset, 0f);
                }
                return;
            }
            // 2026-12-12 (build #378 — v370 hangar engines): no
            // Body — the root itself turns below and the glows
            // (and, build #383, the turret heads) ride it
            // directly, so any spin node must go first or they
            // would turn twice.
            DetachSpinAttachedParts();
            Vector3 e = shownVehicle.eulerAngles;
            shownVehicle.rotation = Quaternion.Euler(e.x, snapshotYaw + spinYawOffset, e.z);
        }

        /// <summary>
        /// Restores the shown vehicle's true heading (the snapshot
        /// taken at Show() / vehicle switch) and re-syncs the
        /// controller's internal heading to it, so the vehicle
        /// leaves the hangar facing exactly the way it entered.
        /// Safe when the vehicle is already gone (destroyed
        /// objects compare null).
        /// </summary>
        private void RestoreVehicleYaw()
        {
            // 2026-12-12 (build #378 — v370 hangar engines):
            // hand the engine glows back to the vehicle root
            // before anything else, so no spun glow node is
            // left behind on exit or vehicle switch.
            // 2026-12-13 (build #383): same hand-back for the
            // turret heads riding the node.
            DetachSpinAttachedParts();
            if (shownVehicle == null)
            {
                return;
            }
            Vector3 e = shownVehicle.eulerAngles;
            shownVehicle.rotation = Quaternion.Euler(e.x, snapshotYaw, e.z);
            VehicleController controller = shownVehicle.GetComponent<VehicleController>();
            if (controller != null)
            {
                controller.SyncHeading();
            }
            // 2026-11-30 spin fix: the spin lives on the Body
            // child (and the preview model) — put both back to
            // their base rotation so no spun transform is left
            // behind.
            if (previewRoot != null)
            {
                previewRoot.transform.localRotation = Quaternion.identity;
            }
            if (spinBody != null)
            {
                spinBody.localRotation = Quaternion.Euler(spinBodyBaseEuler);
            }
        }

        /// <summary>
        /// 2026-12-12 (build #378 — v370 hangar engines): the
        /// rear-exhaust glow parts VehicleBuilder builds as
        /// direct children of the vehicle root — one disc + core
        /// + outer plume + core plume per engine mount (the
        /// Batmobile's disc pair keeps the Thruster names). Same
        /// name set ModelExporter skips as effect geometry.
        /// 2026-12-13 (build #383 — hangar turrets): plus the
        /// fitted turret heads VehicleTurretSystem builds as
        /// direct children of the root ("Turret" + slot, slots
        /// 1..WeaponLoadoutStore.MaxTurretSlots = 2, on every
        /// ship/vehicle). Exact names only: "TurretTracer1/2"
        /// (world-space LineRenderer) and "TurretFlash1/2"
        /// (inactive quad placed in world space on fire) must
        /// NOT ride the node — they are invisible in the hangar
        /// (the turret hangar gate stops firing) and their
        /// placement is world-space, not vehicle-space.
        /// </summary>
        private static bool IsTurretHeadName(string partName)
        {
            if (partName == null
                || !partName.StartsWith("Turret")
                || partName.Length <= 6)
            {
                return false;
            }
            for (int i = 6; i < partName.Length; i++)
            {
                if (!char.IsDigit(partName[i]))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool IsSpinAttachedPart(Transform part)
        {
            if (part == null)
            {
                return false;
            }
            string partName = part.name;
            // World-space effect anchors never ride the node:
            // invisible in the hangar (firing is gated there)
            // and placed in world space when they do fire.
            if (partName.StartsWith("TurretTracer")
                || partName.StartsWith("TurretFlash")
                || partName.StartsWith("Muzzle")
                || partName == "Tracer" || partName == "Missile"
                || partName == "Mine")
            {
                return false;
            }
            if (partName == "FlameBlue" || partName == "FlameCore"
                || partName == "ExhaustDisc" || partName == "ExhaustCore"
                || partName == "Thruster" || partName == "ThrusterCore"
                // Build #467 (Jesse: all equipped turrets
                // attached): EVERY turret head rides the
                // turntable, not just Turret1/Turret2 — a
                // third-or-later turret (sharing mount 1/2)
                // was left behind while the hull spun.
                || IsTurretHeadName(partName)
                // 2026-12-18 (build #403, Jesse: "All lights
                // should rotate with the vehicles in the
                // hangar" — KITT's red scanner glow streaked
                // detached beside the spinning car): every
                // vehicle light/glow part built as a root
                // child joins the turntable — KITT scanner
                // segments + point light, Green Hornet
                // headlight lenses + spotlights, glow strips,
                // underglow, fly-exhaust jets and the dive/
                // headlight rig (spots, beams, lamp glows).
                || partName == "KittScannerGlow"
                || partName == "KittScannerLight"
                || partName == "GreenHornetHeadlightGlow"
                || partName == "GreenHornetHeadlightSpot"
                || partName == "GlowStripL" || partName == "GlowStripR"
                || partName == "Underglow"
                || partName == "FlyExhaust"
                || partName == "DiveLightRig")
            {
                return true;
            }
            // Any other root child carrying a Light (itself or
            // below it, inactive included — dive spots start
            // disabled) is a vehicle light and turns with the
            // vehicle, so future lights need no list entry.
            return part.GetComponentInChildren<Light>(true) != null;
        }

        /// <summary>
        /// 2026-12-12 (build #378 — v370 hangar engines): moves
        /// the shown vehicle's engine glow parts under a spin
        /// node at the root origin, so ApplySpin turns them by
        /// exactly the Body's yaw and the plumes stay attached
        /// to the nozzles while spinning. A stale node on
        /// another vehicle is handed back first. No node when
        /// the vehicle has no Body — ApplySpin then turns the
        /// root itself and the parts already ride it, so a node
        /// would double the rotation.
        /// 2026-12-13 (build #383 — hangar turrets): the turret
        /// heads ride the same node, so they stay on their
        /// mounts while spinning. Unlike the glows (built once
        /// with the vehicle) a turret head can appear, vanish
        /// or be rebuilt mid-hangar — VehicleTurretSystem
        /// rebuilds on every loadout-version change, e.g.
        /// fitting/unfitting in the Weapons tab — so this is
        /// NOT attach-once: ApplySpin calls it every frame, it
        /// re-scans the root's direct children, adopts any
        /// newly built head/glow it finds there, and prunes
        /// destroyed parts from the tracked list. Parts already
        /// under the node are not root children, so the scan
        /// never re-adopts them.
        /// </summary>
        private void AttachSpinAttachedParts()
        {
            if (spinAttachNode != null
                && spinAttachVehicle != shownVehicle)
            {
                DetachSpinAttachedParts();
            }
            if (shownVehicle == null || spinBody == null)
            {
                DetachSpinAttachedParts();
                return;
            }
            if (spinAttachNode == null)
            {
                // No live node (never created, or it went with a
                // destroyed vehicle): any tracked parts are
                // stale references — drop them before adopting.
                spinAttachParts.Clear();
                spinAttachVehicle = null;
            }
            // Collect before reparenting — SetParent mutates the
            // root's child list being walked.
            List<Transform> parts = new List<Transform>();
            for (int i = 0; i < shownVehicle.childCount; i++)
            {
                Transform child = shownVehicle.GetChild(i);
                if (child != null && IsSpinAttachedPart(child))
                {
                    parts.Add(child);
                }
            }
            if (parts.Count == 0)
            {
                // Nothing new to adopt. Prune parts destroyed
                // under the node (an unfitted turret's head) so
                // the tracked list never holds stale references.
                spinAttachParts.RemoveAll(part => part == null);
                return;
            }
            if (spinAttachNode == null)
            {
                GameObject node = new GameObject("HangarSpinAttach");
                node.transform.SetParent(shownVehicle, false);
                node.transform.localPosition = Vector3.zero;
                node.transform.localScale = Vector3.one;
                // Join the turntable at the current spun angle,
                // like the preview model does.
                node.transform.localRotation =
                    Quaternion.Euler(0f, spinYawOffset, 0f);
                spinAttachNode = node.transform;
                spinAttachVehicle = shownVehicle;
            }
            for (int i = 0; i < parts.Count; i++)
            {
                // worldPositionStays false: the part's local
                // transform is already vehicle space (glow
                // placement, turret mount + head scale + aimed
                // yaw), and the node adds only the spin yaw on
                // top of it.
                parts[i].SetParent(spinAttachNode, false);
                spinAttachParts.Add(parts[i]);
            }
            spinAttachParts.RemoveAll(part => part == null);
        }

        /// <summary>
        /// 2026-12-12 (build #378 — v370 hangar engines): hands
        /// the engine glow parts back to the vehicle root and
        /// destroys the spin node. Their local transforms never
        /// left vehicle space, so reparenting with
        /// worldPositionStays false restores their exact built
        /// placement whatever angle the turntable stopped at —
        /// including any flame length the controller animated
        /// while docked. Safe when the vehicle is already gone
        /// (destroyed objects compare null; the node and parts
        /// were its children and went with it).
        /// 2026-12-13 (build #383): same hand-back for the
        /// turret heads — mount, scale and the yaw they were
        /// aimed at before docking are restored exactly, so
        /// leaving the hangar never moves a turret.
        /// </summary>
        private void DetachSpinAttachedParts()
        {
            if (spinAttachNode == null)
            {
                spinAttachParts.Clear();
                spinAttachVehicle = null;
                return;
            }
            Transform vehicle = spinAttachVehicle;
            for (int i = 0; i < spinAttachParts.Count; i++)
            {
                Transform part = spinAttachParts[i];
                if (part != null && vehicle != null)
                {
                    part.SetParent(vehicle, false);
                }
            }
            Destroy(spinAttachNode.gameObject);
            spinAttachNode = null;
            spinAttachVehicle = null;
            spinAttachParts.Clear();
        }

        /// <summary>
        /// True when a screen point lands on the featured vehicle:
        /// the nearest physics hit along the camera ray belongs to
        /// the vehicle or one of its children. The parked display
        /// ships have their colliders disabled, so they can never
        /// claim a spin; a drag starting on empty floor or a parked
        /// ship orbits the camera instead.
        /// </summary>
        private bool SpinHit(Vector2 screenPosition)
        {
            if (mainCamera == null || shownVehicle == null)
            {
                return false;
            }
            Ray ray = mainCamera.ScreenPointToRay(screenPosition);
            RaycastHit[] hits = Physics.RaycastAll(ray, 100f);
            float nearest = float.MaxValue;
            Transform nearestHit = null;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].distance < nearest)
                {
                    nearest = hits[i].distance;
                    nearestHit = hits[i].transform;
                }
            }
            if (nearestHit == null)
            {
                return false;
            }
            return nearestHit == shownVehicle || nearestHit.IsChildOf(shownVehicle);
        }

        /// <summary>
        /// True when a touch / click began on the SPIN button, so
        /// the orbit and spin drags never claim that press. Same
        /// EventSystem.RaycastAll pattern as ChaseCamera's
        /// TouchBeganOnButton — the garage dim is an Image, not a
        /// Button, so it never matches here.
        /// </summary>
        private bool TouchBeganOnSpinButton(Vector2 screenPosition)
        {
            if (spinButtonGO == null)
            {
                return false;
            }
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return false;
            }
            PointerEventData data = new PointerEventData(eventSystem);
            data.position = screenPosition;
            List<RaycastResult> results = new List<RaycastResult>();
            eventSystem.RaycastAll(data, results);
            for (int i = 0; i < results.Count; i++)
            {
                GameObject go = results[i].gameObject;
                if (go == null)
                {
                    continue;
                }
                if (go == spinButtonGO || go.transform.IsChildOf(spinButtonGO.transform))
                {
                    return true;
                }
            }
            return false;
        }

        private void SetSpinAutoActive(bool active)
        {
            if (spinAutoActive == active)
            {
                return;
            }
            spinAutoActive = active;
            UpdateSpinButtonVisual();
        }

        private void UpdateSpinButtonVisual()
        {
            if (spinButtonLabel != null)
            {
                spinButtonLabel.text = spinAutoActive ? "SPINNING" : "SPIN";
            }
            if (spinButtonImage != null)
            {
                // 2026-12-02 (galaxy map, build 21): the teal
                // SPIN button reads green in a Vossk hangar.
                // 2026-12-05 (build #151 — Void homeworld): pink
                // in a Void hangar (VoidPinkAccent, build #147).
                bool vossk = GameManager.CurrentWorld == WorldId.Vossk;
                bool voidWorld = GameManager.CurrentWorld == WorldId.Void || GameManager.CurrentWorld == WorldId.VoidBoss;
                spinButtonImage.color = spinAutoActive
                    ? (voidWorld ? new Color(0.75f, 0.13f, 0.50f, 1f) : vossk ? new Color(0.05f, 0.55f, 0.25f, 1f) : new Color(0.05f, 0.45f, 0.55f, 1f))
                    : (voidWorld ? new Color(0.57f, 0.15f, 0.39f, 1f) : vossk ? new Color(0.08f, 0.38f, 0.20f, 1f) : new Color(0.08f, 0.30f, 0.38f, 1f));
            }
        }

        /// <summary>
        /// Builds the SPIN button (tap to toggle slow auto-spin) on
        /// its own overlay canvas, bottom-left inside the hangar
        /// half of the screen. The canvas sits above the garage
        /// canvas (sortingOrder 110 vs 100): the garage's full-screen
        /// dim blocks touches even at alpha 0, so a lower canvas
        /// could never receive the tap. The button is shown only
        /// while the hangar is shown.
        /// </summary>
        private void EnsureSpinButton()
        {
            if (spinCanvasGO != null)
            {
                return;
            }
            spinCanvasGO = new GameObject("HangarSpinCanvas");
            Canvas canvas = spinCanvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 110;
            CanvasScaler scaler = spinCanvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            spinCanvasGO.AddComponent<GraphicRaycaster>();

            spinButtonGO = new GameObject("SpinButton");
            spinButtonGO.transform.SetParent(spinCanvasGO.transform, false);
            spinButtonImage = spinButtonGO.AddComponent<Image>();
            spinButtonImage.color = new Color(0.08f, 0.30f, 0.38f, 1f);
            Button button = spinButtonGO.AddComponent<Button>();
            button.onClick.AddListener(() => SetSpinAutoActive(!spinAutoActive));

            GameObject labelGO = new GameObject("Label", typeof(RectTransform));
            labelGO.transform.SetParent(spinButtonGO.transform, false);
            spinButtonLabel = labelGO.AddComponent<Text>();
            spinButtonLabel.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            spinButtonLabel.fontSize = 20;
            spinButtonLabel.color = Color.white;
            spinButtonLabel.alignment = TextAnchor.MiddleCenter;
            spinButtonLabel.text = "SPIN";
            spinButtonLabel.raycastTarget = false;
            RectTransform labelRect = spinButtonLabel.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            // Bottom-left of the hangar half, clear of the notch /
            // gesture bar (same safe-area conversion as
            // MobileControls) and clear of the garage panel, which
            // covers the right half.
            RectTransform buttonRect = spinButtonGO.GetComponent<RectTransform>();
            buttonRect.anchorMin = Vector2.zero;
            buttonRect.anchorMax = Vector2.zero;
            float safeLeft = Screen.safeArea.xMin / Screen.width * 1280f;
            float safeBottom = Screen.safeArea.yMin / Screen.height * 720f;
            buttonRect.anchoredPosition = new Vector2(safeLeft + 16f, safeBottom + 16f);
            buttonRect.sizeDelta = new Vector2(132f, 56f);

            spinCanvasGO.SetActive(false);
        }

        /// <summary>
        /// Orbit framing plus the pan offset: the look target and
        /// the camera both shift by the pan, then the camera
        /// position is clamped in hangar-local space so it can
        /// never end up under the floor or outside the walls.
        /// </summary>
        private void FramingWithPan(out Vector3 cameraPos, out Vector3 lookAt)
        {
            // Build #392 (Jesse): bounds-fit framing with padding.
            // The camera sits at the exact distance that fits the
            // featured vehicle's bounding sphere inside the safe
            // rect (see constants), looking at the bounds centre
            // height — width/height/spin-diagonal all count, a
            // small vehicle frames close (not tiny), a wide/tall/
            // giant one frames far enough (not clipped). Heading
            // captured at Show() (framingForward), so a spinning
            // vehicle turns under a fixed camera; the sphere fit
            // holds at every spin and orbit angle.
            float radius;
            float centerHeight;
            FeaturedBounds(out radius, out centerHeight);
            float aspect = mainCamera != null && mainCamera.aspect > 0.1f
                ? mainCamera.aspect : 16f / 9f;
            float fov = FeaturedFov(radius, aspect);
            if (mainCamera != null
                && Mathf.Abs(mainCamera.fieldOfView - fov) > 0.25f)
            {
                // Featured vehicle changed size class (preview /
                // switch): re-apply the lens for the new bounds.
                ApplyHangarViewport();
            }
            float dist = FitDistance(radius, compactPreview, aspect, fov);
            // 2026-12-30 (Jesse): grow the distance until every
            // parked vehicle also fits whole inside the safe
            // rect at the default framing — featured-only fit
            // left the parked vehicles cut off at the edges.
            if (!compactPreview)
            {
                dist = EnsembleFitDistance(dist, radius, centerHeight,
                    aspect, fov);
            }
            Vector3 center = (shownAnchorValid
                    ? shownAnchorPosition : shownVehicle.position)
                + Vector3.up * centerHeight;
            Vector3 fwd = framingForward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            // Build393: space-station rooms have a ~7 m ceiling;
            // the shelter's 0.32 elevation put the camera up in
            // the ceiling walkways looking down the room. A
            // shallower three-quarter keeps it inside the room.
            // 2026-12-30 (Jesse): with parked vehicles present the
            // ensemble camera sits farther back; the shelter's
            // 0.32 elevation would put that camera through the
            // barrel-vault roof on narrower screens and hide the
            // shell, so use the shallower space-room angle.
            float elevation = SpaceHangarActive
                || (!compactPreview && parkedRoots.Count > 0)
                ? 0.22f : 0.32f;
            Vector3 dir = (fwd * 0.82f + right * 0.45f
                + Vector3.up * elevation).normalized;
            if (orbitYawOffset != 0f)
            {
                dir = Quaternion.AngleAxis(orbitYawOffset, Vector3.up) * dir;
            }
            // Pan is clamped to the padding slack, so panning can
            // never push the vehicle under the UI or off-screen.
            // Projected sphere half-extents vs the safe rect give
            // the slack; pan is horizontal, so its vertical screen
            // shift carries the camera-elevation factor (~0.35).
            float tanHalf = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            float sphereSlope = radius
                / Mathf.Sqrt(Mathf.Max(dist * dist - radius * radius, 0.01f));
            float projX = sphereSlope / (2f * aspect * tanHalf);
            float projY = sphereSlope / (2f * tanHalf);
            float halfX = compactPreview
                ? CompactSafeHalfX : StationSafeHalfX;
            float maxPan = Mathf.Min(
                Mathf.Max(halfX - projX, 0f) * 2f * dist * aspect * tanHalf,
                Mathf.Max(SafeHalfY - projY, 0f) * 2f * dist * tanHalf / 0.35f);
            if (panOffset.magnitude > maxPan)
            {
                panOffset = panOffset.normalized * maxPan;
            }
            Vector3 worldPan = hangarRoot != null
                ? hangarRoot.transform.TransformDirection(
                    new Vector3(panOffset.x, 0f, panOffset.y))
                : Vector3.zero;
            lookAt = center + worldPan;
            cameraPos = center + dir * dist + worldPan;
            if (hangarRoot == null)
            {
                UpdateOversizeShell(true);
                return;
            }
            // Shell decision: if the fit camera cannot stay inside
            // the shell (box / vault / space-room ceiling), or the
            // vehicle itself is wider than the room, hide the
            // shell and parked ships and frame from outside at
            // the full fit distance. The old clamp + vault pull
            // dragged the camera closer than the fit and clipped
            // the vehicle — visibility wins over the room.
            Vector3 local = hangarRoot.transform.InverseTransformPoint(cameraPos);
            // Build393 (Jesse video: hangar wall filling the frame,
            // shell vanishing, room seen from the ceiling): the
            // shell decision used the GLB shelter's camera box for
            // EVERY shell. The GoF2 rooms are far bigger
            // (Terran x +/-14.8 z +/-16.6, Midorian x +/-24.2,
            // Nivelian x +/-27.6 — measured from the shipped
            // OBJs), so normal large ships tripped the shelter box
            // and the whole shell hid; orbiting flipped the shell
            // in and out at the box edge. Decide against the
            // ACTIVE shell's true interior, with hysteresis so the
            // boundary cannot flicker.
            float maxX, minZ, maxZ, maxY, shellFit;
            bool vault;
            ShellInteriorBounds(out maxX, out minZ, out maxZ,
                out maxY, out shellFit, out vault);
            // 2026-12-28: hysteresis widened (was 0.25/0.75 m)
            // and the decision dwells (see fields) so a camera
            // sitting near the boundary cannot strobe the
            // shell + parked ships on/off.
            bool insideStrict = Mathf.Abs(local.x) <= maxX - 1.0f
                && local.z >= minZ + 1.0f && local.z <= maxZ - 1.0f
                && local.y >= PanCameraMinY - 1.0f
                && local.y <= maxY - 1.0f
                && (!vault || IsInsideVault(local + Vector3.up * 0.5f));
            bool outsideLoose = Mathf.Abs(local.x) > maxX + 2.0f
                || local.z < minZ - 2.0f || local.z > maxZ + 2.0f
                || local.y < PanCameraMinY - 2.0f
                || local.y > maxY + 2.0f
                || (vault && !IsInsideVault(local + Vector3.up * 1.5f));
            // v674: the Vossk/Void bay wall is an open backdrop,
            // not a room -- a large featured ship must not hide
            // it (that left docked Vossk stations with no hangar
            // mesh showing at all). v676: Valkyrie's original
            // battlestation hangar is the same kind of open bay
            // (floor pads + back wall, no front/side walls), so
            // it takes the same rule -- Jesse's screenshot had
            // the ship and no hangar at all on solid orange
            // because the ensemble camera sat past the shallow
            // room box and the whole shell hid.
            Transform activeShell = SpaceHangarActive
                ? SpaceHangarRootFor(GameManager.CurrentWorld) : null;
            bool bayWallShell = activeShell != null
                && (activeShell == spaceHangarVossk
                    || activeShell == spaceHangarVoid
                    || activeShell == spaceHangarValkyrie);
            // v675: the bay shell must not hide just because
            // ensemble framing puts the camera past the opening
            // or side walls -- the clamp below pulls it back
            // inside the hangar. It hides only when the camera
            // orbits behind the back wall, where it would
            // occlude the ship.
            // v680: every station shell is now wrapped shut
            // (duplicate opposite in BuildSpaceHangarRoot), so
            // orbiting behind the ship shows the wrap wall,
            // never space -- the bay shells no longer hide
            // behind the back wall, and the rooms no longer
            // hide when an orbit swings the camera past a
            // side wall (the clamp below pulls it back
            // inside). Rooms still hide for an oversize
            // featured vehicle / ensemble at the default
            // framing, where clamping would clip the ship.
            bool userFramingEarly = orbitYawOffset != 0f
                || panOffset.sqrMagnitude > 0.0001f;
            bool hideShell = !bayWallShell
                && (radius > 11f
                    || (activeShell == null
                        ? (oversizeShellHidden ? !insideStrict : outsideLoose)
                        : (!userFramingEarly
                            && (oversizeShellHidden ? !insideStrict : outsideLoose))));
            // 2026-12-28: latched decision (see fields) -- no
            // strobe after a docked load. Orbit/pan re-decide
            // live; a settled decision latches for this
            // vehicle/preview/environment/compact combination.
            bool userFraming = orbitYawOffset != 0f
                || panOffset.sqrMagnitude > 0.0001f;
            if (!userFraming && shellDecisionLatched
                && shellDecisionLatchedVehicle == shownVehicle
                && shellDecisionLatchedPreview == previewRoot
                && shellDecisionLatchedEnv == CurrentEnvironment
                && shellDecisionLatchedCompact == compactPreview)
            {
                hideShell = shellDecisionLatchedValue;
            }
            else
            {
                bool wantedShell = hideShell;
                hideShell = DwellShellDecision(hideShell);
                if (!userFraming && hideShell == wantedShell)
                {
                    shellDecisionLatched = true;
                    shellDecisionLatchedValue = hideShell;
                    shellDecisionLatchedVehicle = shownVehicle;
                    shellDecisionLatchedPreview = previewRoot;
                    shellDecisionLatchedEnv = CurrentEnvironment;
                    shellDecisionLatchedCompact = compactPreview;
                }
                else if (userFraming)
                {
                    shellDecisionLatched = false;
                }
            }
            UpdateOversizeShell(hideShell);
            if (hideShell)
            {
                return;
            }
            // Inside: clamp to the room so the camera can never sit
            // in a wall; corrections stay small because the fit
            // distance is chosen against this shell (FeaturedFov).
            local.x = Mathf.Clamp(local.x, -maxX, maxX);
            local.y = Mathf.Clamp(local.y, PanCameraMinY, maxY);
            local.z = Mathf.Clamp(local.z, minZ, maxZ);
            cameraPos = hangarRoot.transform.TransformPoint(local);
            UpdateParkedOcclusion(local, centerHeight);
        }

        /// <summary>
        /// 2026-12-30 (Jesse, Pirate Outpost screenshot: parked
        /// vehicles cut off at the screen edges / under the menu):
        /// the smallest camera distance, at or beyond the
        /// featured-only fit, at which the featured vehicle AND
        /// every parked display vehicle fit whole inside the
        /// station safe rect at the default framing direction.
        /// Each vehicle is its bounding sphere (spin/orbit-safe
        /// for the featured one; parked yaws are small); spheres
        /// are projected with the same lens shift the viewport
        /// applies (StationVehicleScreenX / VehicleScreenY).
        /// Solved by bisection — background bays move toward the
        /// featured centre and shrink as distance grows, so the
        /// fit is monotonic. Capped at 2.2x the featured fit: a
        /// pathological ensemble then hides with the shell
        /// (oversize path) instead of framing from outside the
        /// room. Orbit/pan keep this distance (no jump when the
        /// player starts orbiting; the occlusion pass still
        /// hides a parked vehicle blocking the sight line).
        /// </summary>
        private float EnsembleFitDistance(float featuredDist,
            float featuredRadius, float centerHeight,
            float aspect, float fovDeg)
        {
            if (parkedRoots.Count == 0)
            {
                return featuredDist;
            }
            // Matches FramingWithPan: parked present = 0.22.
            float elevation = 0.22f;
            Vector3 dir = (Vector3.forward * 0.82f
                + Vector3.right * 0.45f
                + Vector3.up * elevation).normalized;
            float tanHalf = Mathf.Tan(fovDeg * 0.5f * Mathf.Deg2Rad);
            float lo = featuredDist;
            float hi = featuredDist * 2.2f;
            if (EnsembleFits(lo, dir, centerHeight, featuredRadius,
                    aspect, tanHalf))
            {
                return lo;
            }
            for (int i = 0; i < 20; i++)
            {
                float mid = 0.5f * (lo + hi);
                if (EnsembleFits(mid, dir, centerHeight,
                        featuredRadius, aspect, tanHalf))
                {
                    hi = mid;
                }
                else
                {
                    lo = mid;
                }
            }
            return hi;
        }

        private bool EnsembleFits(float dist, Vector3 dir,
            float centerHeight, float featuredRadius,
            float aspect, float tanHalf)
        {
            // Hangar-local camera: featured centre at
            // (0, centerHeight, 0), lens shift as in
            // ApplyHangarViewport. Safe rect x 0.245..0.975
            // (right of the station menu/title, clear of the
            // right edge), y 0.12..0.965 (above the bottom bar).
            Vector3 cam = new Vector3(0f, centerHeight, 0f)
                + dir * dist;
            Vector3 fwd = -dir;
            Vector3 right = Vector3.Cross(fwd, Vector3.up).normalized;
            Vector3 up = Vector3.Cross(right, fwd);
            if (!SphereFits(new Vector3(0f, centerHeight, 0f),
                    featuredRadius, cam, fwd, right, up,
                    aspect, tanHalf))
            {
                return false;
            }
            for (int i = 0; i < parkedRoots.Count; i++)
            {
                if (parkedRoots[i] == null)
                {
                    continue;
                }
                // Actual bay position (a failed build skips a
                // bay, so list index is not bay index).
                Vector3 centre = parkedRoots[i].transform.localPosition;
                centre.y = parkedCenterHeights[i];
                if (!SphereFits(centre, parkedRadii[i], cam, fwd,
                        right, up, aspect, tanHalf))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool SphereFits(Vector3 centre, float radius,
            Vector3 cam, Vector3 fwd, Vector3 right, Vector3 up,
            float aspect, float tanHalf)
        {
            Vector3 v = centre - cam;
            float depth = Vector3.Dot(v, fwd);
            if (depth <= radius + 0.1f)
            {
                return false;
            }
            float slope = radius
                / Mathf.Sqrt(depth * depth - radius * radius);
            float screenX = StationVehicleScreenX
                + 0.5f * Vector3.Dot(v, right) / (depth * aspect * tanHalf);
            float screenY = VehicleScreenY
                + 0.5f * Vector3.Dot(v, up) / (depth * tanHalf);
            float halfX = 0.5f * slope / (aspect * tanHalf);
            float halfY = 0.5f * slope / tanHalf;
            return screenX - halfX >= 0.245f
                && screenX + halfX <= 0.975f
                && screenY - halfY >= 0.12f
                && screenY + halfY <= 0.965f;
        }

        /// <summary>Build #392: featured bounds (cached per
        /// featured transform): bounding-sphere radius around the
        /// vertical axis through the vehicle, and the bounds
        /// centre height above the vehicle origin. Sphere around
        /// the spin axis, so the fit holds through spin/orbit.</summary>
        private void FeaturedBounds(out float radius, out float centerHeight)
        {
            Transform featured = FeaturedTransform;
            if (featured != null && featured == boundsCacheFor)
            {
                radius = boundsCacheRadius;
                centerHeight = boundsCacheCenterHeight;
                return;
            }
            radius = MeasureBoundsRadius(featured, out centerHeight);
            boundsCacheFor = featured;
            boundsCacheRadius = radius;
            boundsCacheCenterHeight = centerHeight;
        }

        /// <summary>Measure a vehicle's bounding sphere: local
        /// AABB of every visible mesh renderer (flames / exhaust
        /// glow / particles / trails excluded — the hull is what
        /// must be visible), radius from the vertical axis through
        /// the root at bounds-centre height. Falls back to the
        /// collider length when no renderers are found.</summary>
        public static float MeasureBoundsRadius(Transform vehicle,
            out float centerHeight)
        {
            centerHeight = 0.8f;
            if (vehicle == null)
            {
                return 3f;
            }
            Bounds local = new Bounds();
            bool any = false;
            Renderer[] renderers =
                vehicle.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || !r.enabled
                    || !r.gameObject.activeInHierarchy
                    || r is ParticleSystemRenderer
                    || r is TrailRenderer || r is LineRenderer)
                {
                    continue;
                }
                string n = r.gameObject.name;
                if (n.IndexOf("Flame", StringComparison.OrdinalIgnoreCase) >= 0
                    || n.IndexOf("ExhaustGlow", StringComparison.OrdinalIgnoreCase) >= 0
                    || r.GetComponent<TextMesh>() != null)
                {
                    continue;
                }
                // Build393: exact mesh-OBB corners, not the world
                // AABB. Docking rolled/pitched (space flight) made
                // the world AABB of the hull far bigger than the
                // hull, so the fit framed from too far / hid the
                // shell. Mesh bounds through the renderer's own
                // transform are attitude-independent.
                MeshFilter mf = r.GetComponent<MeshFilter>();
                Bounds wb = mf != null && mf.sharedMesh != null
                    ? mf.sharedMesh.bounds : r.bounds;
                bool meshLocal = mf != null && mf.sharedMesh != null;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 corner = new Vector3(
                        (c & 1) == 0 ? wb.min.x : wb.max.x,
                        (c & 2) == 0 ? wb.min.y : wb.max.y,
                        (c & 4) == 0 ? wb.min.z : wb.max.z);
                    Vector3 wp = meshLocal
                        ? r.transform.TransformPoint(corner) : corner;
                    Vector3 lp = vehicle.InverseTransformPoint(wp);
                    if (!any)
                    {
                        local = new Bounds(lp, Vector3.zero);
                        any = true;
                    }
                    else
                    {
                        local.Encapsulate(lp);
                    }
                }
            }
            Vector3 scale = vehicle.lossyScale;
            if (!any)
            {
                centerHeight = 0.8f * Mathf.Abs(scale.y);
                return Mathf.Max(0.35f, VehicleLength(vehicle) * 0.55f);
            }
            centerHeight = local.center.y * scale.y;
            float radius = 0.35f;
            for (int c = 0; c < 8; c++)
            {
                Vector3 corner = new Vector3(
                    (c & 1) == 0 ? local.min.x : local.max.x,
                    (c & 2) == 0 ? local.min.y : local.max.y,
                    (c & 4) == 0 ? local.min.z : local.max.z);
                Vector3 offset = new Vector3(
                    corner.x * scale.x,
                    (corner.y - local.center.y) * scale.y,
                    corner.z * scale.z);
                radius = Mathf.Max(radius, offset.magnitude);
            }
            return radius;
        }

        /// <summary>Build #392: camera distance that fits a
        /// bounding sphere of this radius inside a safe rect of
        /// the given half-extents (screen fractions), with
        /// padding. Exact sphere fit: the sphere's tangent cone
        /// must clear the tighter of the horizontal/vertical
        /// safe angles.</summary>
        public static float FitDistanceFor(float radius, float halfX,
            float halfY, float aspect, float fovDeg)
        {
            float k = Mathf.Min(2f * halfX * aspect, 2f * halfY);
            float t = k * Mathf.Tan(fovDeg * 0.5f * Mathf.Deg2Rad);
            float dist = FitPadding * radius
                * Mathf.Sqrt(1f + 1f / (t * t));
            // Never inside the sphere / near plane.
            return Mathf.Max(dist, radius + 0.45f);
        }

        private static float FitDistance(float radius, bool compact,
            float aspect, float fovDeg)
        {
            return FitDistanceFor(radius,
                compact ? CompactSafeHalfX : StationSafeHalfX,
                SafeHalfY, aspect, fovDeg);
        }

        /// <summary>Build #392: lens for the featured bounds —
        /// base FOV, widened (to the cap) only as far as needed
        /// to keep the fit camera inside the shell.</summary>
        private float FeaturedFov(float radius, float aspect)
        {
            // 2026-12-30 (Jesse): with parked vehicles to fit
            // whole as well as the featured one, the station lens
            // starts a little wider so the ensemble camera does
            // not have to pull as far back out of the shell.
            float baseFov = compactPreview ? CompactFov
                : (parkedRoots.Count > 0 ? HangarEnsembleFov : HangarFov);
            float maxFov = compactPreview ? CompactMaxFov : StationMaxFov;
            // Build393: widen only as far as the ACTIVE shell
            // needs — the GoF2 rooms fit a longer camera than the
            // shelter, so normal ships keep a calmer lens and the
            // room around them instead of a 72-degree wall of room.
            float shellFit = ShellFitDistanceFor();
            if (FitDistance(radius, compactPreview, aspect, baseFov)
                <= shellFit)
            {
                return baseFov;
            }
            float halfX = compactPreview
                ? CompactSafeHalfX : StationSafeHalfX;
            float k = Mathf.Min(2f * halfX * aspect, 2f * SafeHalfY);
            float ratio = shellFit / (FitPadding * radius);
            if (ratio <= 1f)
            {
                return maxFov;
            }
            float t = 1f / (k * Mathf.Sqrt(ratio * ratio - 1f));
            float fov = 2f * Mathf.Atan(t) * Mathf.Rad2Deg;
            return Mathf.Clamp(fov, baseFov, maxFov);
        }

        // ------------------------------------------------------------------
        // Hangar preview (2026-11-30, Jesse — try before you buy)
        // ------------------------------------------------------------------

        /// <summary>
        /// Shows an unowned built-in vehicle as the featured vehicle.
        /// Returns false when the hangar is not shown or the build
        /// fails — the caller reports that to the player.
        /// </summary>
        public bool ShowPreview(VehicleId id)
        {
            GameObject go = null;
            try
            {
                go = VehicleBuilder.BuildDisplayVehicle(id);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[HangarView] Preview build failed for " + id + ": " + e.Message);
                return false;
            }
            if (go == null)
            {
                return false;
            }
            return ShowPreviewRoot(go, id, null);
        }

        /// <summary>
        /// Shows an unowned mod vehicle as the featured vehicle.
        /// Returns false when the hangar is not shown or the build
        /// fails.
        /// </summary>
        public bool ShowPreviewMod(ModVehicleDef def)
        {
            if (def == null)
            {
                return false;
            }
            GameObject go = null;
            try
            {
                go = VehicleBuilder.BuildDisplayModVehicle(def);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[HangarView] Preview build failed for mod " + def.Id + ": " + e.Message);
                return false;
            }
            if (go == null)
            {
                return false;
            }
            return ShowPreviewRoot(go, null, def.Id);
        }

        /// <summary>
        /// Clears any preview: destroys the preview model, shows the
        /// live vehicle again, and rebuilds the parked bays (the
        /// previewed vehicle may belong in one). Safe when no preview
        /// is active.
        /// </summary>
        public void ClearPreview()
        {
            if (previewRoot != null)
            {
                Destroy(previewRoot);
                previewRoot = null;
            }
            for (int i = 0; i < hiddenLiveRenderers.Count; i++)
            {
                Renderer r = hiddenLiveRenderers[i];
                if (r != null)
                {
                    r.enabled = true;
                }
            }
            hiddenLiveRenderers.Clear();
            PreviewVehicleId = null;
            PreviewModId = null;
            if (!IsShown)
            {
                return;
            }
            RefreshParkedShips();
            SnapCameraToVehicle();
        }

        private bool ShowPreviewRoot(GameObject go, VehicleId? builtInId, string modId)
        {
            if (!IsShown || shownVehicle == null)
            {
                Destroy(go);
                return false;
            }
            ClearPreview();
            // Hide the live vehicle — renderers only, never the
            // GameObject: its controller, heading and colliders stay
            // live, so the spin, the save and the world facing are
            // untouched. Collected BEFORE parenting the preview, so
            // the preview's own renderers stay visible. Only
            // renderers that were on are recorded, so restoring
            // them never switches on a flame that was off.
            hiddenLiveRenderers.Clear();
            Renderer[] live = shownVehicle.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < live.Length; i++)
            {
                if (live[i] != null && live[i].enabled)
                {
                    hiddenLiveRenderers.Add(live[i]);
                    live[i].enabled = false;
                }
            }
            go.name = "Preview_" + (builtInId.HasValue ? builtInId.Value.ToString() : "Mod_" + modId);
            go.transform.SetParent(shownVehicle, false);
            go.transform.localPosition = Vector3.zero;
            // 2026-11-30 spin fix: the preview joins the turntable
            // at the live vehicle's current spun angle instead of
            // snapping back to zero.
            go.transform.localRotation = Quaternion.Euler(0f, spinYawOffset, 0f);
            // 2026-12-01 GoF2 exhaust: the preview runs the engine,
            // so the plumes are visible while the user inspects the
            // model (the parked bay fillers never call this — parked
            // ships don't run engines — and the live vehicle stays
            // flameless while parked, its engine off).
            VehicleBuilder.ShowDisplayExhaust(go);
            // Build #396/#397: the preview wears its saved
            // Christmas + Halloween texture sets, so a decorated
            // vehicle reads decorated before buying.
            SeasonalDecorations.ApplySaved(go, builtInId.HasValue
                ? SeasonalKeys.SuffixFor(builtInId.Value)
                : SeasonalKeys.SuffixForMod(modId));
            previewRoot = go;
            PreviewVehicleId = builtInId;
            PreviewModId = modId;
            RefreshParkedShips();
            SnapCameraToVehicle();
            return true;
        }

        // ------------------------------------------------------------------
        // Parked ships (2026-11-30, Jesse — GoF2 style)
        // ------------------------------------------------------------------

        /// <summary>
        /// Rebuilds the parked set: destroys the old display models
        /// and parks the current pick around the featured vehicle.
        /// Called on Show() and whenever the featured vehicle
        /// changes (a SWITCH respawns it — the old featured one
        /// joins the parked set if it fits). Safe when not shown.
        /// </summary>
        private void RefreshParkedShips()
        {
            // Build393: featured may have changed size (switch /
            // preview / model scale) under the same transform.
            boundsCacheFor = null;
            DestroyParkedShips();
            if (!IsShown || hangarRoot == null)
            {
                return;
            }
            VehicleId featured = VehicleId.Batmobile;
            if (GameManager.Instance != null)
            {
                featured = GameManager.Instance.CurrentVehicle;
            }
            List<VehicleId> ids = ChooseParkedIds(featured, PreviewVehicleId);
            for (int i = 0; i < ids.Count && i < ParkedBayCount; i++)
            {
                GameObject go = null;
                try
                {
                    go = VehicleBuilder.BuildDisplayVehicle(ids[i]);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[HangarView] Parked ship build failed for "
                        + ids[i] + " (skipped): " + e.Message);
                    continue;
                }
                if (go == null)
                {
                    continue;
                }
                go.name = "Parked_" + ids[i].ToString();
                go.transform.SetParent(hangarRoot.transform, false);
                go.transform.localPosition = ParkedBayLocalPos[i];
                go.transform.localRotation = Quaternion.Euler(0f, ParkedBayLocalYaw[i], 0f);
                // 2026-12-30 (Jesse): scale the DISPLAY model to
                // the bay (see ParkedMaxRadius) and record its
                // bounds for the ensemble fit. Root sits on the
                // floor, so scaling it keeps the wheels planted.
                float parkedHeight;
                float parkedRadius = MeasureBoundsRadius(
                    go.transform, out parkedHeight);
                if (parkedRadius > ParkedMaxRadius)
                {
                    float k = ParkedMaxRadius / parkedRadius;
                    go.transform.localScale *= k;
                    parkedRadius *= k;
                    parkedHeight *= k;
                }
                go.SetActive(!oversizeShellHidden && !compactPreview);
                parkedRoots.Add(go);
                parkedRadii.Add(parkedRadius);
                parkedCenterHeights.Add(parkedHeight);
            }
        }

        private void DestroyParkedShips()
        {
            for (int i = 0; i < parkedRoots.Count; i++)
            {
                if (parkedRoots[i] != null)
                {
                    Destroy(parkedRoots[i]);
                }
            }
            parkedRoots.Clear();
            parkedRadii.Clear();
            parkedCenterHeights.Clear();
        }

        /// <summary>
        /// Which ships park, in bay order (build #413, Jesse
        /// 2026-12-18): ONLY ships actually stocked for sale at
        /// this hangar — GarageStock.IsStocked for this town with
        /// ownedOrCurrent false, so the owned / current / Cloud
        /// Cutter always-listed exceptions never park here (the
        /// Cloud Cutter would otherwise sit in every hangar).
        /// Candidates are ranked by a stable hash of (town,
        /// vehicle) and the top ParkedBayCount park, so each
        /// hangar displays its own different set, the same set on
        /// every visit to that hangar. Faction hangars display
        /// their faction's ships (plus their stocked miscellany),
        /// Void only Void ships, Dune only Dune vehicles (a pool
        /// of two, so two bays fill there), underwater stations
        /// only underwater vehicles. The featured vehicle and the
        /// previewed vehicle never also appear in a bay.
        /// </summary>
        private static List<VehicleId> ChooseParkedIds(VehicleId featured, VehicleId? excludeId)
        {
            TownId town = GarageUI.Instance != null
                ? GarageUI.Instance.CurrentGarageTown
                : GameManager.Instance != null
                    ? GameManager.Instance.CurrentTown
                    : TownId.Dusthaven;
            List<VehicleId> candidates = new List<VehicleId>();
            foreach (VehicleId id in Enum.GetValues(typeof(VehicleId)))
            {
                if (id == featured || id == excludeId
                    || id == VehicleId.CloudCutter)
                {
                    continue;
                }
                if (!GarageStock.IsStocked(id, town, false))
                {
                    continue;
                }
                if (!IsParkable(id))
                {
                    continue;
                }
                candidates.Add(id);
            }
            candidates.Sort(delegate(VehicleId a, VehicleId b)
            {
                int byRank = DisplayRank(town, a).CompareTo(DisplayRank(town, b));
                return byRank != 0 ? byRank : ((int)a).CompareTo((int)b);
            });
            if (candidates.Count > ParkedBayCount)
            {
                candidates.RemoveRange(ParkedBayCount,
                    candidates.Count - ParkedBayCount);
            }
            return candidates;
        }

        /// <summary>Stable per-hangar display rank: the same
        /// (town, vehicle) always ranks the same, so a hangar's
        /// displayed set is fixed across visits while differing
        /// hangar to hangar. Strong mix (splitmix-style) so
        /// neighbouring towns do not pick neighbouring ships.</summary>
        private static int DisplayRank(TownId town, VehicleId id)
        {
            unchecked
            {
                int h = (int)town * unchecked((int)0x9E3779B1)
                    ^ (int)id * unchecked((int)0x85EBCA6B)
                    ^ unchecked((int)0x27D4EB2F);
                h ^= h >> 15;
                h *= unchecked((int)0x2C1B3C6D);
                h ^= h >> 12;
                h *= unchecked((int)0x297A2D39);
                h ^= h >> 15;
                return h & 0x7fffffff;
            }
        }

        private static bool IsParkable(VehicleId id)
        {
            // Deep submarines are VehicleId 204–214. They park only
            // at the underwater station — never in a land garage.
            int n = (int)id;
            if (n >= 204 && n <= 214)
            {
                return CurrentEnvironment == HangarEnvironment.Underwater;
            }
            // Build #389 (381): an oversize ship (300 m City
            // Destroyer) never parks in an 8 m bay — it would
            // engulf the hangar. Base length x its Model Settings
            // scale, same measure as the featured framing.
            float parkedLength = VehicleScaleStore.BaseLengthFor(id)
                * VehicleScaleStore.GetScale(id);
            if (parkedLength > OversizeHangarLength)
            {
                return false;
            }
            return true;
        }

        private void PlaceHangar(Transform vehicle)
        {
            hangarRoot.transform.position = vehicle.position;
            // Build393 (Jesse video): yaw from the nose heading
            // (forward projected to the ground — the same heading
            // the camera framing uses), NOT eulerAngles.y. Docking
            // rolled/pitched/inverted made euler Y arbitrary, so
            // the shell rotated away from the camera: wall filling
            // the frame, camera outside the shell, shell hidden.
            // Heading placement makes the camera's hangar-local
            // position identical at every docking attitude.
            Vector3 fwd = vehicle.forward;
            fwd.y = 0f;
            float yaw = fwd.sqrMagnitude > 0.001f
                ? Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg
                : vehicle.eulerAngles.y;
            hangarRoot.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        /// <summary>Build393: interior camera bounds + fit
        /// distance for the ACTIVE shell, measured from the
        /// shipped meshes (Terran room x +/-14.84 z +/-16.59
        /// ceiling 7.0; Midorian x +/-24.21 z +/-17.85; Nivelian
        /// x +/-27.60 z +/-18.83; Vossk/Void bay wall face at
        /// local z +13.62, open in front; GLB shelter vault).
        /// Bounds sit ~1.5 m inside the walls so the camera never
        /// sits in wall structure.</summary>
        private void ShellInteriorBounds(out float maxX, out float minZ,
            out float maxZ, out float maxY, out float fitDistance,
            out bool vault)
        {
            vault = false;
            Transform root = SpaceHangarActive
                ? SpaceHangarRootFor(GameManager.CurrentWorld) : null;
            if (root != null && root == spaceHangarTerran)
            {
                maxX = 13.2f; minZ = -15f; maxZ = 15f;
                maxY = SpaceHangarTerranCameraMaxY; fitDistance = 17f;
            }
            else if (root != null && root == spaceHangarMidorian)
            {
                maxX = 21f; minZ = -16f; maxZ = 16f;
                maxY = SpaceHangarMidorianCameraMaxY; fitDistance = 19f;
            }
            else if (root != null && root == spaceHangarNivelian)
            {
                maxX = 25f; minZ = -17f; maxZ = 17f;
                maxY = SpaceHangarNivelianCameraMaxY; fitDistance = 19f;
            }
            else if (root != null && root == spaceHangarValkyrie)
            {
                // v676 open bay at scale 1.7: floor x +/-11.9,
                // front edge z +8.4, back-wall front z -22.2,
                // top y 15.3. The camera may sit past the open
                // front (maxZ 20) and clamp back inside; it
                // v680 wrap wall closes the front (z +22);
                // camera caps below the wrap ceiling.
                maxX = 20f; minZ = -20f; maxZ = 20f;
                maxY = 11.5f; fitDistance = 20f;
            }
            else if (root != null)
            {
                // Vossk / Void bay (v675): yaw 90 opening
                // toward +z, root z +2 -- back wall z -14,
                // opening z +19, walls x +/-23, top y 25.
                // Camera clamps inside the opening (maxZ 18.5)
                // instead of framing from outside the wall;
                // v680 wrap copy closes the opening (its back
                // wall at z +22, beyond the clamp), so orbiting
                // behind the ship shows hangar wall, not space.
                maxX = 21f; minZ = -12.5f; maxZ = 18.5f;
                maxY = 22f; fitDistance = 14f;
            }
            else
            {
                maxX = PanCameraMaxX; minZ = -PanCameraMaxZ;
                maxZ = PanCameraMaxZ; maxY = PanCameraMaxY;
                fitDistance = ShellFitDistance; vault = true;
            }
        }

        private float ShellFitDistanceFor()
        {
            float maxX, minZ, maxZ, maxY, fitDistance;
            bool vault;
            ShellInteriorBounds(out maxX, out minZ, out maxZ,
                out maxY, out fitDistance, out vault);
            return fitDistance;
        }

        /// <summary>Build393: a parked display ship sitting
        /// between the camera and the featured vehicle hides for
        /// that framing (orbit/pan) instead of filling the frame;
        /// it returns as soon as the line of sight clears.</summary>
        private void UpdateParkedOcclusion(Vector3 cameraLocal,
            float centerHeight)
        {
            // 2026-12-30 (Jesse): SHIP VIEW's 0.32 strip can only
            // fit the featured vehicle whole — parked vehicles
            // would be cut off by the panel, so they hide there
            // and return on the station screen.
            if (compactPreview)
            {
                for (int i = 0; i < parkedRoots.Count; i++)
                {
                    if (parkedRoots[i] != null && parkedRoots[i].activeSelf)
                    {
                        parkedRoots[i].SetActive(false);
                    }
                }
                return;
            }
            Vector3 target = new Vector3(panOffset.x, centerHeight,
                panOffset.y);
            Vector3 seg = target - cameraLocal;
            float len2 = seg.sqrMagnitude;
            for (int i = 0; i < parkedRoots.Count; i++)
            {
                GameObject go = parkedRoots[i];
                if (go == null)
                {
                    continue;
                }
                Vector3 p = go.transform.localPosition;
                float t = len2 > 0.01f
                    ? Vector3.Dot(p - cameraLocal, seg) / len2 : 0f;
                // 2026-12-28: hysteresis (hide under 4.5 m,
                // return past 6.5 m) so a parked ship near the
                // sight line cannot pop in/out frame to frame.
                float sightDist = Vector3.Distance(p, cameraLocal + seg * t);
                bool blocking = t > 0.15f && t < 0.95f
                    && sightDist < (go.activeSelf ? 4.5f : 6.5f);
                bool want = !blocking;
                if (go.activeSelf != want)
                {
                    go.SetActive(want);
                }
            }
        }

        // ------------------------------------------------------------------
        // Framing
        // ------------------------------------------------------------------

        /// <summary>
        /// Vehicle length in metres, from the root BoxCollider the
        /// builder adds (Batmobile 5.7, Duster 4.3, Bulwark 4.5,
        /// DeLorean 4.3, Mammoth 7.5, mod vehicles from their def).
        /// WORLD length: the collider size is local, so it is
        /// multiplied by the root scale — a model at 2x in Model
        /// Settings frames at twice the distance, or it would
        /// overflow the view (2026-12-01, per-model scale).</summary>
        public static float VehicleLength(Transform vehicle)
        {
            if (vehicle == null)
            {
                return 5.7f;
            }
            BoxCollider box = vehicle.GetComponent<BoxCollider>();
            if (box != null && box.size.z > 0.5f)
            {
                return box.size.z * vehicle.lossyScale.z;
            }
            return 5.7f;
        }

        /// <summary>Camera distance for a vehicle of this length:
        /// 1.55x the length, clamped to the 8.5–3000 m showroom range.
        /// Batmobile 5.7 m -> 8.8 m; Mammoth 7.5 m -> 11.6 m. The
        /// top of the range used to be 12.5 m — raised for the
        /// per-model scale (2026-12-01): a 2x Batmobile is 11.4 m
        /// and needs 17.7 m, a 27 m SeaQuest needs 41.9 m. Raised
        /// again build #389 (381, Jesse: City Destroyer scale 10x
        /// = 300 m disc): it frames at 465 m, outside the shell
        /// (hidden for oversize ships — see FramingWithPan).
        /// Raised again build #390 (382, Jesse: City Destroyer
        /// 5x again = 1500 m disc): it frames at 2325 m.
        /// Unscaled vehicles never reach past 11.6 m, so their
        /// framing is byte-identical.</summary>
        public static float FramingDistance(float vehicleLength)
        {
            return Mathf.Clamp(vehicleLength * 1.55f, 8.5f, 15000f);
        }

        /// <summary>Build #389 (381): a featured vehicle longer
        /// than the hangar shell is wide (~24.7 m interior) cannot
        /// be shown inside it — the 300 m City Destroyer would
        /// engulf the room and the camera clamp would put the
        /// camera inside the hull. Oversize ships frame from
        /// outside at their full framing distance with the shell
        /// hidden (lights stay — they are hangarRoot children,
        /// not shell children); normal ships are byte-identical.
        /// 24 m threshold: the 27 m SeaQuest already poked
        /// through the vault, so it takes the outside shot too.</summary>
        private const float OversizeHangarLength = 24f;
        private bool oversizeShellHidden;

        /// <summary>2026-12-28 (Jesse video): shell show/hide
        /// dwell. The first decision of a visit applies at
        /// once (timer starts expired via Show/switch reset +
        /// pending flag); later flips must hold for
        /// ShellDecisionDwellSeconds. Returns the decision to
        /// apply this frame.</summary>
        private bool DwellShellDecision(bool wanted)
        {
            if (wanted == oversizeShellHidden)
            {
                shellDecisionPending = false;
                shellDecisionTimer = 0f;
                return wanted;
            }
            if (!shellDecisionPending
                || shellDecisionWanted != wanted)
            {
                shellDecisionPending = true;
                shellDecisionWanted = wanted;
                shellDecisionTimer = 0f;
                // First framing of the visit (camera not yet
                // snapped) applies immediately -- no shell
                // flash on entry.
                if (!cameraSnapped)
                {
                    shellDecisionPending = false;
                    return wanted;
                }
                return oversizeShellHidden;
            }
            shellDecisionTimer += Time.deltaTime;
            if (shellDecisionTimer >= ShellDecisionDwellSeconds)
            {
                shellDecisionPending = false;
                shellDecisionTimer = 0f;
                return wanted;
            }
            return oversizeShellHidden;
        }

        private void UpdateOversizeShell(bool oversize)
        {
            // Build #392: re-assert the hide every call (a theme
            // re-apply on environment flip re-shows the shell);
            // parked ships hide with the shell so they can never
            // occlude the featured vehicle from outside.
            bool changed = oversize != oversizeShellHidden;
            oversizeShellHidden = oversize;
            for (int i = 0; i < parkedRoots.Count; i++)
            {
                if (parkedRoots[i] != null
                    && parkedRoots[i].activeSelf == oversize)
                {
                    parkedRoots[i].SetActive(!oversize);
                }
            }
            if (oversize)
            {
                if (hangarModel != null)
                {
                    hangarModel.gameObject.SetActive(false);
                }
                Transform[] shells = new Transform[]
                {
                    spaceHangarTerran, spaceHangarVossk, spaceHangarVoid,
                    spaceHangarMidorian, spaceHangarNivelian, spaceHangarValkyrie,
                };
                for (int i = 0; i < shells.Length; i++)
                {
                    if (shells[i] != null)
                    {
                        shells[i].gameObject.SetActive(false);
                    }
                }
                // Build #496: underwater dressing hides with the shell.
                if (underwaterInterior != null)
                {
                    underwaterInterior.gameObject.SetActive(false);
                }
            }
            else if (changed)
            {
                // Back to a normal ship: restore exactly the shell
                // this environment/world would show.
                ApplySpaceHangarVisibility(GameManager.CurrentWorld);
            }
        }

        /// <summary>
        /// Front-right three-quarter showroom framing: camera ahead
        /// of the nose, off to the vehicle's right, looking back at
        /// its centre (y +0.8 m). The nose points at the camera, the
        /// hangar doorway sits behind the vehicle (the doors were
        /// removed 2026-12-02, Jesse). This is the default
        /// (yaw offset 0) — see the overload for the drag-to-orbit
        /// framing.
        /// </summary>
        public static void FramingFor(Transform vehicle, out Vector3 cameraPos, out Vector3 lookAt)
        {
            FramingFor(vehicle, 0f, out cameraPos, out lookAt);
        }

        /// <summary>
        /// 2026-11-29 (Jesse): hangar orbit framing — the same
        /// three-quarter shot, rotated `yawOffsetDeg` around the
        /// vehicle (drag-to-orbit; 0 = the default framing above).
        /// Distance and height never change, so the framing is
        /// byte-identical at offset 0.
        /// </summary>
        public static void FramingFor(Transform vehicle, float yawOffsetDeg, out Vector3 cameraPos, out Vector3 lookAt)
        {
            Vector3 fwd = vehicle.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f)
            {
                fwd = Vector3.forward;
            }
            else
            {
                fwd.Normalize();
            }
            FramingForForward(vehicle.position, fwd, VehicleLength(vehicle),
                yawOffsetDeg, out cameraPos, out lookAt, vehicle.lossyScale.y);
        }

        /// <summary>
        /// Framing core with an explicit forward: same shot as
        /// FramingFor, but the camera frames from the given
        /// heading instead of the vehicle's live forward — the
        /// hangar uses this with the heading captured at Show()
        /// so a spinning vehicle turns under a fixed camera.
        /// heightScale (2026-12-01, per-model scale): the look-at
        /// height follows the model's vertical scale, so a 2x ship
        /// is framed on its centre, not its keel.
        /// </summary>
        private static void FramingForForward(Vector3 vehiclePosition, Vector3 forward,
            float vehicleLength, float yawOffsetDeg, out Vector3 cameraPos, out Vector3 lookAt,
            float heightScale = 1f, float distanceFactor = 1f)
        {
            float dist = FramingDistance(vehicleLength) * distanceFactor;
            Vector3 fwd = forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 horiz = fwd * (dist * 0.82f) + right * (dist * 0.45f);
            if (yawOffsetDeg != 0f)
            {
                horiz = Quaternion.AngleAxis(yawOffsetDeg, Vector3.up) * horiz;
            }
            cameraPos = vehiclePosition
                + horiz
                + Vector3.up * (dist * 0.32f);
            lookAt = vehiclePosition + Vector3.up * (0.8f * heightScale);
        }

        // ------------------------------------------------------------------
        // Hangar construction (once, lazy)
        // ------------------------------------------------------------------

        /// <summary>
        /// Parts skipped by NAME at load, shared by the interior
        /// (EnsureBuilt below) and the exterior (HangarExterior):
        /// one list, so the inside and the outside of every garage
        /// are the same shell. "Window": the GLB's own back-wall
        /// glass is a 50%-grey pane (diffuse alpha 0.5) on a solid
        /// wall — it would blend grey over the live screen behind
        /// it, so it is skipped and the screen takes its exact
        /// opening (grown 0.2 m a side, with a dark border quad
        /// behind it, so no gap shows at oblique angles even if
        /// the wall has a hole there). "DoorLeaf": 2026-12-02
        /// (Jesse) — the hangar DOORS are removed on every hangar.
        /// The two sliding leaves (Shelter_DoorLeafA/B, measured
        /// in the file at z ~17, x -11.05..7.31, y 0.48..7.34) are
        /// skipped here, at load, so no hangar ever has them. The
        /// door FRAME stays (it is the hangar structure, not a
        /// door). The shell has no front wall of its own (no shell
        /// triangles past z 15), so with the leaves gone the doorway
        /// is a real ~18 x 7.3 m opening onto the world outside the
        /// garage — terrain / sky / water / space, as appropriate —
        /// seen directly by the main camera. That is the point: the
        /// preview-window "viewer" still does not show on the phone,
        /// so the open doorway is the front view now. The front
        /// window screen (which sat in the doorway) was removed with
        /// the doors, and the back screen is removed too (2026-12-02,
        /// Jesse) — no RenderTexture quads are left in the hangar
        /// at all.
        /// </summary>
        internal static bool IsSkippedHangarPart(string partName)
        {
            if (partName == null)
            {
                return false;
            }
            return partName.IndexOf("Window", StringComparison.OrdinalIgnoreCase) >= 0
                || partName.IndexOf("DoorLeaf", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Floor top (metres, loader space) of the hangar model:
        /// the Floor part's top, so the floor sits at the root's
        /// ground plane. Falls back to the measured value when the
        /// GLB has no Floor part. Shared by the interior
        /// (EnsureBuilt below) and the exterior (HangarExterior).
        /// </summary>
        internal static float MeasureHangarFloorTop(List<GlbPart> parts)
        {
            if (parts != null)
            {
                for (int i = 0; i < parts.Count; i++)
                {
                    GlbPart part = parts[i];
                    if (part == null || part.Mesh == null || part.Name == null)
                    {
                        continue;
                    }
                    if (part.Name.IndexOf("Floor", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return part.Mesh.bounds.max.y;
                    }
                }
            }
            Debug.LogWarning("[HangarView] No Floor part found; using measured floor top "
                + FallbackFloorTop + " m.");
            return FallbackFloorTop;
        }

        private void EnsureBuilt()
        {
            if (hangarBuilt || hangarFailed)
            {
                return;
            }
            TextAsset glb = Resources.Load<TextAsset>(HangarResourcePath);
            if (glb == null || glb.bytes == null || glb.bytes.Length == 0)
            {
                Debug.LogError("[HangarView] Hangar GLB not found at Resources/" + HangarResourcePath + ".glb.bytes");
                hangarFailed = true;
                return;
            }
            List<GlbPart> parts = RuntimeGlbLoader.LoadGlbParts(glb.bytes, null, "Background");
            if (parts == null || parts.Count == 0)
            {
                Debug.LogError("[HangarView] Hangar GLB loaded no parts.");
                hangarFailed = true;
                return;
            }

            hangarRoot = new GameObject("HangarView");
            // Play-mode only: DontDestroyOnLoad throws in edit-mode
            // batchmode (the headless repro), and the garage never
            // changes scene at runtime anyway.
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(hangarRoot);
            }

            hangarModel = new GameObject("HangarModel").transform;
            hangarModel.SetParent(hangarRoot.transform, false);
            // No extra scale: the loader already outputs metres.

            // Floor top (metres, loader space) is the vehicle's
            // ground plane: the model's y offset puts it at local
            // y = 0. The floor slab is ~0.11 m thick; using its TOP
            // (bounds.max.y) keeps the tyres on the floor instead of
            // sunk into it. Shared with the exterior — see
            // MeasureHangarFloorTop.
            float floorTop = MeasureHangarFloorTop(parts);
            hangarModel.localPosition = new Vector3(0f, -floorTop, 0f);

            int built = 0;
            for (int i = 0; i < parts.Count; i++)
            {
                GlbPart part = parts[i];
                if (part == null || part.Mesh == null)
                {
                    continue;
                }
                // Parts skipped by name — see IsSkippedHangarPart
                // (the GLB's own window glass, and the door leaves
                // Jesse had removed). The interior and the exterior
                // skip the same parts, so the shell matches inside
                // and out.
                if (IsSkippedHangarPart(part.Name))
                {
                    continue;
                }
                GameObject go = new GameObject(part.Name ?? "HangarPart");
                go.transform.SetParent(hangarModel, false);
                MeshFilter filter = go.AddComponent<MeshFilter>();
                filter.mesh = part.Mesh;
                MeshRenderer renderer = go.AddComponent<MeshRenderer>();
                Material terranMat = BuildHangarMaterial(part.Material, part.Name);
                Material vosskMat = BuildHangarMaterial(part.Material, part.Name, WorldId.Vossk);
                // 2026-12-05 (build #151 — Void homeworld): the
                // pink set — BuildHangarMaterial tints through
                // the pink-aware ThemeColor for Void (build #147).
                Material voidMat = BuildHangarMaterial(part.Material, part.Name, WorldId.Void);
                if (hangarPartRenderers == null)
                {
                    hangarPartRenderers = new System.Collections.Generic.List<MeshRenderer>();
                    hangarPartMaterialsTerran = new System.Collections.Generic.List<Material>();
                    hangarPartMaterialsVossk = new System.Collections.Generic.List<Material>();
                    hangarPartMaterialsVoid = new System.Collections.Generic.List<Material>();
                    hangarPartMaterialsSol = new System.Collections.Generic.Dictionary<WorldId, System.Collections.Generic.List<Material>>();
                    foreach (WorldId solWorld in SolHangarWorlds)
                    {
                        hangarPartMaterialsSol[solWorld] = new System.Collections.Generic.List<Material>();
                    }
                }
                hangarPartRenderers.Add(renderer);
                hangarPartMaterialsTerran.Add(terranMat);
                hangarPartMaterialsVossk.Add(vosskMat);
                hangarPartMaterialsVoid.Add(voidMat);
                // 2026-12-12 (build #377 — Sol planet worlds)
                foreach (WorldId solWorld in SolHangarWorlds)
                {
                    hangarPartMaterialsSol[solWorld].Add(
                        BuildHangarMaterial(part.Material, part.Name, solWorld));
                }
                renderer.sharedMaterial = (GameManager.CurrentWorld == WorldId.Void || GameManager.CurrentWorld == WorldId.VoidBoss) ? voidMat
                    : GameManager.CurrentWorld == WorldId.Vossk ? vosskMat : terranMat;
                // The sun lights the interior through the walls (no
                // shadow casting), so the hangar never goes dark; the
                // floor receives the vehicle's shadow to ground it.
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = part.Name != null
                    && part.Name.IndexOf("Floor", StringComparison.OrdinalIgnoreCase) >= 0;
                built++;
            }
            AddFillLights();
            // 2026-12-06 (build #172): the GoF2 space-station
            // hangars, built alongside the GLB shelter. A missing
            // mesh only loses that world's space hangar (it falls
            // back to the GLB) — never the whole hangar.
            EnsureSpaceHangarsBuilt();
            // Build #496: underwater interior dressing, inactive
            // until ApplySpaceHangarVisibility picks it.
            underwaterInterior =
                WaterStationMesh.BuildUnderwaterHangarInterior(hangarRoot.transform);
            hangarRoot.SetActive(false);
            hangarBuilt = true;
            Debug.Log("[HangarView] Built " + built + " parts, floor top "
                + floorTop.ToString("F2") + " m.");
        }

        private void AddFillLights()
        {
            // The full showroom rig (GoF2 hangar look, 2026-11-30):
            // a strong overhead key spot on the featured vehicle,
            // a cool rim spot from behind it, and the two warm
            // point fills high inside the hangar. The hangar's own
            // light strips are emissive FLOOR strips (orange), not
            // ceiling lights, so without these the car would rely
            // on the sun alone — and the sun dims at night while
            // this rig stays constant, so the hangar reads clearly
            // in every environment at any time of day. No shadows
            // on the spots: the floor already receives the
            // vehicle's sun shadow to ground it, and a shadow map
            // per spot would cost a render each. 4 lights total —
            // exactly the URP per-object limit (see the field
            // comment above).
            // 2026-11-29: cached so ApplyEnvironmentLighting can
            // tint them by environment (cool blue at the underwater
            // station).
            GameObject keyGO = new GameObject("HangarKeySpot");
            keyGO.transform.SetParent(hangarRoot.transform, false);
            keyGO.transform.localPosition = new Vector3(0f, KeySpotHeight, 0f);
            // Spotlights shine along +Z; pitch 90° aims it
            // straight down at the featured vehicle.
            keyGO.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            keySpotLight = keyGO.AddComponent<Light>();
            keySpotLight.type = LightType.Spot;
            keySpotLight.color = new Color(1f, 0.96f, 0.88f);
            keySpotLight.intensity = KeySpotIntensity;
            keySpotLight.range = KeySpotRange;
            keySpotLight.spotAngle = KeySpotAngle;

            GameObject rimGO = new GameObject("HangarRimSpot");
            rimGO.transform.SetParent(hangarRoot.transform, false);
            rimGO.transform.localPosition = RimSpotLocalPos;
            rimGO.transform.localRotation = Quaternion.LookRotation(
                (RimSpotLocalTarget - RimSpotLocalPos).normalized);
            rimSpotLight = rimGO.AddComponent<Light>();
            rimSpotLight.type = LightType.Spot;
            rimSpotLight.color = new Color(0.45f, 0.65f, 1f);
            rimSpotLight.intensity = RimSpotIntensity;
            rimSpotLight.range = RimSpotRange;
            rimSpotLight.spotAngle = RimSpotAngle;

            fillLights = new Light[2];
            for (int i = 0; i < 2; i++)
            {
                GameObject lightGO = new GameObject(i == 0 ? "HangarFillLightL" : "HangarFillLightR");
                lightGO.transform.SetParent(hangarRoot.transform, false);
                lightGO.transform.localPosition = new Vector3(i == 0 ? -6f : 6f, 7f, 0f);
                Light light = lightGO.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.95f, 0.85f);
                light.intensity = 2f;
                light.range = 26f;
                fillLights[i] = light;
            }
        }

        /// <summary>
        /// 2026-11-30: showroom-rig tint by hangar environment —
        /// the key, rim, and fill lights all shift together so each
        /// garage reads as its own place while the featured vehicle
        /// stays the brightest thing in the bay. Ground: warm key +
        /// warm fills, cool rim. Sky: cooler, brighter, high-altitude
        /// daylight. Space (and the moon pad, which re-asserts
        /// Space): cold blue-white station light. Underwater: cyan,
        /// the water outside is blue and the sun is dim a kilometre
        /// down. Applied on every Show so no tint ever leaks between
        /// locations. Intensities stay constant across environments —
        /// only the colour moves, so the featured vehicle is lit
        /// just as strongly everywhere.
        /// </summary>
        // 2026-12-02 (galaxy map, build 21): swap the interior
        // shelter's materials to the current world's set (built
        // once in EnsureBuilt — no runtime re-tint, no reload).
        private void ApplyHangarTheme(WorldId world)
        {
            // 2026-12-06 (build #172): Space shows the GoF2 station
            // hangar for this world, every other environment the GLB
            // shelter. Called on every Show, so a visit always lands
            // on the right shell for its environment + world.
            ApplySpaceHangarVisibility(world);
            if (hangarPartRenderers == null)
            {
                return;
            }
            // 2026-12-05 (build #151 — Void homeworld): the Void
            // hangar wears the pink set, like Vossk wears green.
            // 2026-12-12 (build #377 — Sol planet worlds): Sol planets
            // wear their themed set; the space hangar itself keeps the
            // existing SpaceHangarRootFor selection (Terran room default
            // for Sol, Midorian/Nivelian rooms where already wired).
            System.Collections.Generic.List<Material> solMats = null;
            if (hangarPartMaterialsSol != null)
            {
                hangarPartMaterialsSol.TryGetValue(world, out solMats);
            }
            System.Collections.Generic.List<Material> mats =
                world == WorldId.Void ? hangarPartMaterialsVoid
                : world == WorldId.Vossk ? hangarPartMaterialsVossk
                : solMats ?? hangarPartMaterialsTerran;
            if (mats == null)
            {
                return;
            }
            for (int i = 0; i < hangarPartRenderers.Count; i++)
            {
                MeshRenderer renderer = hangarPartRenderers[i];
                if (renderer != null && i < mats.Count && mats[i] != null)
                {
                    renderer.sharedMaterial = mats[i];
                }
            }
        }

        private void ApplyEnvironmentLighting()
        {
            Color keyTint;
            Color fillTint;
            Color rimTint;
            switch (CurrentEnvironment)
            {
                case HangarEnvironment.Sky:
                    keyTint = new Color(0.95f, 0.98f, 1f);
                    fillTint = new Color(0.9f, 0.95f, 1f);
                    rimTint = new Color(0.6f, 0.8f, 1f);
                    break;
                case HangarEnvironment.Space:
                    keyTint = new Color(0.85f, 0.92f, 1f);
                    fillTint = new Color(0.7f, 0.8f, 1f);
                    rimTint = new Color(0.35f, 0.55f, 1f);
                    break;
                case HangarEnvironment.Underwater:
                    keyTint = new Color(0.75f, 0.9f, 1f);
                    fillTint = new Color(0.55f, 0.75f, 1f);
                    rimTint = new Color(0.4f, 0.8f, 1f);
                    break;
                case HangarEnvironment.Underground:
                    // 2026-11-30 mine: amber lamp light, the same
                    // amber as the gateway beacons and the station
                    // lamps — warm key + warm fills, amber rim, so
                    // the mine hangar reads as lit by lamps, not by
                    // daylight. Intensities unchanged (see the method
                    // doc) — only the colour moves.
                    keyTint = new Color(1f, 0.72f, 0.35f);
                    fillTint = new Color(1f, 0.62f, 0.30f);
                    rimTint = new Color(1f, 0.55f, 0.15f);
                    break;
                default: // Ground
                    keyTint = new Color(1f, 0.96f, 0.88f);
                    fillTint = new Color(1f, 0.95f, 0.85f);
                    rimTint = new Color(0.45f, 0.65f, 1f);
                    break;
            }
            // 2026-12-02 (galaxy map, build 21): the showroom rig
            // reads green inside a Vossk hangar.
            // 2026-12-05 (build #151 — Void homeworld): pink
            // inside a Void hangar, through the same pink-aware
            // ThemeColor (build #147).
            if (GameManager.CurrentWorld == WorldId.Vossk)
            {
                keyTint = WorldTheme.ThemeColor(keyTint, WorldId.Vossk);
                fillTint = WorldTheme.ThemeColor(fillTint, WorldId.Vossk);
                rimTint = WorldTheme.ThemeColor(rimTint, WorldId.Vossk);
            }
            else if (GameManager.CurrentWorld == WorldId.Void || GameManager.CurrentWorld == WorldId.VoidBoss)
            {
                keyTint = WorldTheme.ThemeColor(keyTint, WorldId.Void);
                fillTint = WorldTheme.ThemeColor(fillTint, WorldId.Void);
                rimTint = WorldTheme.ThemeColor(rimTint, WorldId.Void);
            }
            // 2026-12-12 (build #377 — Sol planet worlds): rig tint
            // follows the planet theme, same ThemeColor recipe.
            else if (System.Array.IndexOf(SolHangarWorlds, GameManager.CurrentWorld) >= 0)
            {
                keyTint = WorldTheme.ThemeColor(keyTint, GameManager.CurrentWorld);
                fillTint = WorldTheme.ThemeColor(fillTint, GameManager.CurrentWorld);
                rimTint = WorldTheme.ThemeColor(rimTint, GameManager.CurrentWorld);
            }
            if (keySpotLight != null)
            {
                keySpotLight.color = keyTint;
            }
            if (rimSpotLight != null)
            {
                rimSpotLight.color = rimTint;
            }
            if (fillLights == null)
            {
                return;
            }
            foreach (Light light in fillLights)
            {
                if (light != null)
                {
                    light.color = fillTint;
                }
            }
        }

        // ------------------------------------------------------------------
        // GoF2 space-station hangars (2026-12-06, build #172 — Jesse)
        // ------------------------------------------------------------------

        /// <summary>
        /// The space-hangar root for a world, or null when its meshes
        /// failed to load (that world falls back to the GLB shelter).
        /// </summary>
        private Transform SpaceHangarRootFor(WorldId world)
        {
            Transform preferred;
            // 2026-12-25 (Jesse): docking at the Vossk Battleship
            // always shows the Vossk station hangar mesh,
            // whatever hangar this world's station uses.
            if (GameManager.Instance != null
                && GameManager.Instance.PlayerVehicle != null
                && SpaceEnvironment.IsVosskBattleshipDock(world,
                    GameManager.Instance.PlayerVehicle.transform.position))
            {
                preferred = spaceHangarVossk;
            }
            else if (world == WorldId.Valkyrie)
            {
                preferred = spaceHangarValkyrie;
            }
            else if (world == WorldId.Void)
            {
                preferred = spaceHangarVoid;
            }
            else if (world == WorldId.Vossk || world == WorldId.Vossk2)
            {
                // Build #359: copy worlds show their source
                // world's space hangar (Vossk2 previously fell
                // through to the Terran room).
                preferred = spaceHangarVossk;
            }
            // Build #305: Midorian and Nivelian have their own
            // GoF2 hangars; every other world keeps the Terran
            // room as the default space hangar. Build #359: the
            // Nivelian/Midorian copies use their source hangars.
            // 2026-12-12 (build #377 — Sol planet worlds): Venus/Uranus
            // reuse the Midorian/Nivelian station meshes, so they show
            // those space hangars; the other Sol planets keep the
            // Terran room default.
            // 2026-12-13 (build 372 — Jesse): Kaamo Club space
            // station interior hangar from GoF2. GoF2 has no
            // Kaamo-specific hangar mesh (only the four faction
            // hangar rooms; verified build #264 + FHD extract);
            // the Kaamo Club sits in Midorian space and Jesse
            // settled 2026-12-08 "the kaamo hangar mesh uses the
            // Midorian", so the Club shows the GoF2 Midorian
            // hangar room. Kaamo planet ground hangars stay the
            // standard hangar inside/out (non-space path below).
            else if (world == WorldId.Midorian || world == WorldId.Midorian2
                || world == WorldId.Venus || world == WorldId.Kaamo)
            {
                preferred = spaceHangarMidorian;
            }
            else if (world == WorldId.Nivelian || world == WorldId.Nivelian2
                || world == WorldId.Uranus)
            {
                preferred = spaceHangarNivelian;
            }
            // Build #403 / v395 (Jesse: correct GoF2 station
            // inside hangar too): a GoF2 planet's station
            // hangar is its original faction's GoF2 hangar
            // room (Gof2Data.StationKindFor — the same kind
            // that picks the exterior mesh, so outside and
            // inside always match). Previously every GoF2
            // planet fell through to the Terran room. Loma /
            // Var stations are Midorian stations under pirate
            // control in GoF2 (no pirate hangar room exists;
            // pirate outposts are undockable), so they show
            // the Midorian room; tribute rules unchanged.
            // Kaamo above is untouched (Midorian room, never
            // used as another planet's interior identity).
            else if (WorldData.IsGof2World(world))
            {
                switch (Gof2Data.StationKindFor(world))
                {
                    case Gof2Data.StationKind.Vossk:
                        preferred = spaceHangarVossk;
                        break;
                    case Gof2Data.StationKind.Nivelian:
                        preferred = spaceHangarNivelian;
                        break;
                    case Gof2Data.StationKind.Midorian:
                        preferred = spaceHangarMidorian;
                        break;
                    default:
                        preferred = spaceHangarTerran;
                        break;
                }
            }
            // v681 (Jesse screenshots 2027-01-01): ALL Vossk
            // stations use the Vossk hangar, especially the
            // Vilessk quadrant (GoF1 worlds Abubeze, Qidyr,
            // Stockholm, ...), and Terran / Outlaw stations
            // use their appropriate hangars too. Extra worlds
            // (GoF1 quadrants, Alliances, DEEP) previously fell
            // through to the Terran room whatever their faction
            // -- 62 Vossk worlds included. Route them by
            // ExtraData.StationKindFor, the same kind that
            // picks the exterior station mesh, so outside and
            // inside match. Outlaw/pirate worlds (incl. the
            // Pirate homeworlds and Tortuga) show the Midorian
            // room -- GoF2 has no pirate hangar room, the same
            // call as Kaamo Club and the Loma/Var stations.
            // Terran worlds keep the Terran room on purpose.
            else if (world == WorldId.Pirate || world == WorldId.Pirate2
                || world == WorldId.Gof1Tortuga)
            {
                preferred = spaceHangarMidorian;
            }
            else if (WorldData.IsExtraWorld(world))
            {
                if (ExtraData.IsPirateWorld(world))
                {
                    preferred = spaceHangarMidorian;
                }
                else
                {
                    switch (ExtraData.StationKindFor(world))
                    {
                        case Gof2Data.StationKind.Vossk:
                            preferred = spaceHangarVossk;
                            break;
                        case Gof2Data.StationKind.Nivelian:
                            preferred = spaceHangarNivelian;
                            break;
                        case Gof2Data.StationKind.Midorian:
                            preferred = spaceHangarMidorian;
                            break;
                        default:
                            preferred = spaceHangarTerran;
                            break;
                    }
                }
            }
            else
            {
                preferred = spaceHangarTerran;
            }
            if (preferred != null)
            {
                return preferred;
            }
            // Build #359 (Jesse): a space station shows a SPACE
            // hangar, never the ground garage GLB. If this
            // world's hangar meshes failed to load, fall back to
            // any space hangar that did build; the GLB shelter is
            // only reachable when all five failed.
            if (spaceHangarTerran != null) return spaceHangarTerran;
            if (spaceHangarVossk != null) return spaceHangarVossk;
            if (spaceHangarVoid != null) return spaceHangarVoid;
            if (spaceHangarMidorian != null) return spaceHangarMidorian;
            if (spaceHangarValkyrie != null) return spaceHangarValkyrie;
            return spaceHangarNivelian;
        }

        /// <summary>
        /// True while the hangar should show a GoF2 station hangar:
        /// environment Space AND this world's meshes loaded.
        /// </summary>

        // v640 (Jesse): Vossk hangars use the Vossk hangar
        // mesh/texture on the ground and in the sky too, not
        // only at the space station.
        private bool IsVosskHangarWorld(WorldId world)
        {
            return world == WorldId.Vossk || world == WorldId.Vossk2
                || (WorldData.IsGof2World(world)
                    && Gof2Data.StationKindFor(world)
                        == Gof2Data.StationKind.Vossk)
                // v681 (Jesse): Extra Vossk worlds (Vilessk
                // quadrant and the rest) get the Vossk hangar
                // on the ground and in the sky too.
                || (WorldData.IsExtraWorld(world)
                    && ExtraData.StationKindFor(world)
                        == Gof2Data.StationKind.Vossk);
        }
        private Transform ActiveHangarRootFor(WorldId world)
        {
            if (CurrentEnvironment == HangarEnvironment.Space)
                return SpaceHangarRootFor(world);
            if ((CurrentEnvironment == HangarEnvironment.Ground
                    || CurrentEnvironment == HangarEnvironment.Sky)
                && IsVosskHangarWorld(world))
                return spaceHangarVossk;
            return null;
        }
        private bool SpaceHangarActive
        {
            get
            {
                return ActiveHangarRootFor(GameManager.CurrentWorld) != null;
            }
        }

        /// <summary>
        /// Shows the GoF2 station hangar for this world when the
        /// environment is Space, else the GLB shelter. Exactly one
        /// shell is ever active. A world whose meshes failed to load
        /// keeps the GLB (root null).
        /// </summary>
        private void ApplySpaceHangarVisibility(WorldId world)
        {
            bool space = CurrentEnvironment == HangarEnvironment.Space;
            // Build 372 (Jesse): Kaamo non-space hangars show
            // the standard GLB hangar inside, like every other
            // world — no Var Hastra room or backdrop.
            Transform root = ActiveHangarRootFor(world);
            if (hangarModel != null)
            {
                hangarModel.gameObject.SetActive(root == null);
            }
            if (spaceHangarTerran != null)
            {
                spaceHangarTerran.gameObject.SetActive(spaceHangarTerran == root);
            }
            if (spaceHangarVossk != null)
            {
                spaceHangarVossk.gameObject.SetActive(spaceHangarVossk == root);
            }
            if (spaceHangarVoid != null)
            {
                spaceHangarVoid.gameObject.SetActive(spaceHangarVoid == root);
            }
            if (spaceHangarMidorian != null)
            {
                spaceHangarMidorian.gameObject.SetActive(spaceHangarMidorian == root);
            }
            if (spaceHangarNivelian != null)
            {
                spaceHangarNivelian.gameObject.SetActive(spaceHangarNivelian == root);
            }
            if (spaceHangarValkyrie != null)
            {
                spaceHangarValkyrie.gameObject.SetActive(spaceHangarValkyrie == root);
            }
            // Build #496: the underwater dressing rides with the
            // GLB shell (never with a space hangar, never while
            // the oversize shell-hide is up), themed per world.
            if (underwaterInterior != null)
            {
                bool showInterior =
                    CurrentEnvironment == HangarEnvironment.Underwater
                    && root == null && !oversizeShellHidden;
                underwaterInterior.gameObject.SetActive(showInterior);
                if (showInterior)
                {
                    WaterStationMesh.ApplyInteriorTheme(
                        underwaterInterior, world);
                }
            }
        }

        /// <summary>
        /// Builds the six GoF2 station hangars under the hangar
        /// root (all inactive — ApplySpaceHangarVisibility picks one
        /// per visit). Terran, Midorian and Nivelian are rooms
        /// (floor at the root origin, flat 7.0 m ceiling);
        /// Vossk/Void are the bay wall yawed +90 deg (opening
        /// toward the vehicle, v675), bottom-bay floor at the
        /// root origin. Void reuses the Vossk geometry with the
        /// pink-shifted texture and pink light strips. Valkyrie
        /// is the original battlestation open bay (red floor
        /// pads + back wall), yawed 180 deg at scale 1.7 so the
        /// pads sit under the ships and the wall behind them
        /// (v676). Terran, Midorian, Nivelian and Valkyrie also
        /// carry a transparent alpha mesh (grates / railings);
        /// Vossk has none (its diffuse is fully opaque).
        /// </summary>
        private void EnsureSpaceHangarsBuilt()
        {
            spaceHangarTerran = BuildSpaceHangarRoot("SpaceHangarTerran",
                TerranHangarBasePath, TerranHangarLightsPath, TerranHangarTexPath,
                SpaceHangarTerranLightsEmission,
                new Vector3(0f, SpaceHangarTerranFloorOffset, 0f), 0f,
                TerranHangarAlphaPath, 1f, 0.35f, 1);
            spaceHangarMidorian = BuildSpaceHangarRoot("SpaceHangarMidorian",
                MidorianHangarBasePath, MidorianHangarLightsPath, MidorianHangarTexPath,
                SpaceHangarMidorianLightsEmission,
                new Vector3(0f, SpaceHangarMidorianFloorOffset, 0f), 0f,
                MidorianHangarAlphaPath, 1f, 0.35f, 1);
            spaceHangarNivelian = BuildSpaceHangarRoot("SpaceHangarNivelian",
                NivelianHangarBasePath, NivelianHangarLightsPath, NivelianHangarTexPath,
                SpaceHangarNivelianLightsEmission,
                new Vector3(0f, SpaceHangarNivelianFloorOffset, 0f), 0f,
                NivelianHangarAlphaPath, 1f, 0.35f, 1);
            spaceHangarVossk = BuildSpaceHangarRoot("SpaceHangarVossk",
                VosskHangarBasePath, VosskHangarLightsPath, VosskHangarTexPath,
                SpaceHangarVosskLightsEmission,
                new Vector3(0f, SpaceHangarWallFloorOffset, SpaceHangarWallSetback),
                SpaceHangarWallYaw, null, 1f, 4f, 1);
            spaceHangarVoid = BuildSpaceHangarRoot("SpaceHangarVoid",
                VosskHangarBasePath, VosskHangarLightsPath, VoidHangarTexPath,
                SpaceHangarVoidLightsEmission,
                new Vector3(0f, SpaceHangarWallFloorOffset, SpaceHangarWallSetback),
                SpaceHangarWallYaw, null, 1f, 4f, 1);
            spaceHangarValkyrie = BuildSpaceHangarRoot("SpaceHangarValkyrie",
                ValkyrieHangarBasePath, ValkyrieHangarLightsPath, ValkyrieHangarTexPath,
                SpaceHangarValkyrieLightsEmission,
                SpaceHangarValkyrieOffset, 180f,
                ValkyrieHangarAlphaPath, SpaceHangarValkyrieScale, 0f, 3, 13.2f);
            Debug.Log("[HangarView] Space hangars built: Terran "
                + (spaceHangarTerran != null ? "ok" : "MISSING")
                + ", Vossk " + (spaceHangarVossk != null ? "ok" : "MISSING")
                + ", Void " + (spaceHangarVoid != null ? "ok" : "MISSING")
                + ", Midorian " + (spaceHangarMidorian != null ? "ok" : "MISSING")
                + ", Nivelian " + (spaceHangarNivelian != null ? "ok" : "MISSING")
                + ", Valkyrie " + (spaceHangarValkyrie != null ? "ok" : "MISSING") + ".");
        }

        /// <summary>
        /// One GoF2 station hangar: base mesh + emissive light
        /// strips + optional transparent alpha mesh (grates /
        /// railings, whose UVs sample the diffuse texture's
        /// transparent texels), all double-sided, no shadow
        /// casting (the showroom rig lights the interior, like
        /// the GLB shelter). Returns null when the base mesh or
        /// texture is missing — the caller falls back to the GLB
        /// shelter for that world.
        /// </summary>
        private Transform BuildSpaceHangarRoot(string name, string baseMeshPath,
            string lightsMeshPath, string texPath, Color lightsEmission,
            Vector3 localPos, float yawDeg, string alphaMeshPath = null,
            float scale = 1f, float wrapCentreZ = 0f, int wrapCopies = 0,
            float wrapCeilingY = 0f)
        {
            Mesh baseMesh = Resources.Load<Mesh>(baseMeshPath);
            if (baseMesh == null)
            {
                Debug.LogWarning("[HangarView] Space hangar mesh not found at Resources/"
                    + baseMeshPath + " — " + name + " falls back to the GLB shelter.");
                return null;
            }
            Texture2D tex = Resources.Load<Texture2D>(texPath);
            if (tex == null)
            {
                Debug.LogWarning("[HangarView] Space hangar texture not found at Resources/"
                    + texPath + " — " + name + " falls back to the GLB shelter.");
                return null;
            }
            GameObject rootGO = new GameObject(name);
            rootGO.transform.SetParent(hangarRoot.transform, false);
            rootGO.transform.localPosition = localPos;
            rootGO.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            rootGO.transform.localScale = Vector3.one * scale;
            Material baseMat = BuildSpaceHangarMaterial(tex);
            Material lightsMat = BuildSpaceHangarLightsMaterial(lightsEmission);
            Material alphaMat = string.IsNullOrEmpty(alphaMeshPath)
                ? null : BuildSpaceHangarAlphaMaterial(tex);
            AddSpaceHangarParts(rootGO.transform, name, baseMesh, baseMat,
                lightsMeshPath, lightsMat, alphaMeshPath, alphaMat);
            // v680 (Jesse screenshots, Kkit S'ukk Station): the
            // station hangar meshes are open bays -- orbiting
            // showed half the interior exposed to space, NPCs
            // and jets through the missing side. Wrap the bay
            // shut by duplicating the same mesh rotated
            // opposite (180 deg about the hangar centre axis
            // at z = wrapCentreZ), so the copy's back wall
            // closes the opening behind the camera. Valkyrie's
            // open pad bay also gets the 90/270 deg copies
            // (walls on all four sides) plus a ceiling quad.
            // Each copy sits 0.06 m lower than the last so
            // overlapping floors/ceilings never z-fight; the
            // wrap centre is chosen per shell so the copy's
            // wall lands beyond the camera clamp box and can
            // never occlude the featured ship.
            for (int i = 0; i < wrapCopies; i++)
            {
                float deg = wrapCopies == 1 ? 180f : 90f * (i + 1);
                // Desired hangar-space placement of the copy:
                // reflect the root through (0, wrapCentreZ).
                Vector3 copyPos = new Vector3(-localPos.x,
                    localPos.y - 0.06f * (i + 1),
                    2f * wrapCentreZ - localPos.z);
                if (deg != 180f)
                {
                    // 90/270 deg copies rotate the root offset
                    // about the same centre axis.
                    Vector3 rel = localPos - new Vector3(0f, 0f, wrapCentreZ);
                    Vector3 rot = Quaternion.Euler(0f, deg, 0f) * rel;
                    copyPos = new Vector3(rot.x,
                        localPos.y - 0.06f * (i + 1),
                        wrapCentreZ + rot.z);
                }
                GameObject wrapGO = new GameObject(
                    name + "_Wrap" + Mathf.RoundToInt(deg));
                wrapGO.transform.SetParent(rootGO.transform, false);
                // Child of the root so visibility follows the
                // shell: solve the local transform that lands
                // the copy at copyPos / yawDeg + deg.
                wrapGO.transform.localPosition =
                    Quaternion.Euler(0f, -yawDeg, 0f)
                    * (copyPos - localPos) / scale;
                wrapGO.transform.localRotation =
                    Quaternion.Euler(0f, deg, 0f);
                AddSpaceHangarParts(wrapGO.transform,
                    name + "_Wrap" + Mathf.RoundToInt(deg),
                    baseMesh, baseMat, lightsMeshPath, lightsMat,
                    alphaMeshPath, alphaMat);
            }
            if (wrapCeilingY > 0f)
            {
                AddWrapCeiling(rootGO.transform, name, baseMat,
                    localPos, yawDeg, scale, wrapCeilingY);
            }
            rootGO.SetActive(false);
            return rootGO.transform;
        }

        private void AddSpaceHangarParts(Transform parent, string name,
            Mesh baseMesh, Material baseMat, string lightsMeshPath,
            Material lightsMat, string alphaMeshPath, Material alphaMat)
        {
            GameObject baseGO = new GameObject(name + "_Base");
            baseGO.transform.SetParent(parent, false);
            MeshFilter baseFilter = baseGO.AddComponent<MeshFilter>();
            baseFilter.mesh = baseMesh;
            MeshRenderer baseRenderer = baseGO.AddComponent<MeshRenderer>();
            baseRenderer.sharedMaterial = baseMat;
            baseRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            baseRenderer.receiveShadows = false;
            Mesh lightsMesh = Resources.Load<Mesh>(lightsMeshPath);
            if (lightsMesh != null)
            {
                GameObject lightsGO = new GameObject(name + "_Lights");
                lightsGO.transform.SetParent(parent, false);
                MeshFilter lightsFilter = lightsGO.AddComponent<MeshFilter>();
                lightsFilter.mesh = lightsMesh;
                MeshRenderer lightsRenderer = lightsGO.AddComponent<MeshRenderer>();
                lightsRenderer.sharedMaterial = lightsMat;
                lightsRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lightsRenderer.receiveShadows = false;
            }
            else
            {
                Debug.LogWarning("[HangarView] Space hangar lights mesh not found at Resources/"
                    + lightsMeshPath + " — " + name + " has no light strips.");
            }
            if (!string.IsNullOrEmpty(alphaMeshPath))
            {
                Mesh alphaMesh = Resources.Load<Mesh>(alphaMeshPath);
                if (alphaMesh != null)
                {
                    GameObject alphaGO = new GameObject(name + "_Alpha");
                    alphaGO.transform.SetParent(parent, false);
                    MeshFilter alphaFilter = alphaGO.AddComponent<MeshFilter>();
                    alphaFilter.mesh = alphaMesh;
                    MeshRenderer alphaRenderer = alphaGO.AddComponent<MeshRenderer>();
                    alphaRenderer.sharedMaterial = alphaMat;
                    alphaRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    alphaRenderer.receiveShadows = false;
                }
                else
                {
                    Debug.LogWarning("[HangarView] Space hangar alpha mesh not found at Resources/"
                        + alphaMeshPath + " — " + name + " has no alpha parts.");
                }
            }
        }

        // v680: ceiling quad over an open pad bay (Valkyrie),
        // built in root-local units from hangar-space corners
        // so it lands flat at wrapCeilingY spanning the whole
        // wrapped enclosure, wearing the shell's own texture.
        private void AddWrapCeiling(Transform parent, string name,
            Material mat, Vector3 localPos, float yawDeg, float scale,
            float ceilingY)
        {
            const float half = 27f;
            Vector3[] corners = new Vector3[]
            {
                new Vector3(-half, ceilingY, -half),
                new Vector3(half, ceilingY, -half),
                new Vector3(half, ceilingY, half),
                new Vector3(-half, ceilingY, half),
            };
            Quaternion inv = Quaternion.Euler(0f, -yawDeg, 0f);
            for (int i = 0; i < corners.Length; i++)
            {
                corners[i] = inv * (corners[i] - localPos) / scale;
            }
            Mesh mesh = new Mesh();
            mesh.name = name + "_WrapCeiling";
            mesh.vertices = corners;
            mesh.uv = new Vector2[]
            {
                new Vector2(0f, 0f), new Vector2(6f, 0f),
                new Vector2(6f, 6f), new Vector2(0f, 6f),
            };
            mesh.triangles = new int[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            GameObject go = new GameObject(name + "_WrapCeiling");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().mesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        /// <summary>
        /// URP Lit material for a GoF2 hangar base mesh: the
        /// converted 1024^2 texture, double-sided (the Terran room
        /// is viewed from inside, the bay wall from the front).
        /// </summary>
        internal static Material BuildSpaceHangarMaterial(Texture2D tex)
        {
            Shader shader = VehicleBuilder.FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[HangarView] No usable shader found (URP Lit/Unlit missing).");
                return null;
            }
            Material mat = new Material(shader);
            mat.SetColor("_BaseColor", Color.white);
            if (tex != null)
            {
                mat.SetTexture("_BaseMap", tex);
            }
            mat.SetFloat("_Metallic", 0.25f);
            mat.SetFloat("_Smoothness", 0.5f);
            // v674: the GoF2 hangar diffuses are dark (Vossk
            // averages near-black green) and the showroom rig
            // alone left the Vossk bay wall reading black in
            // space; a partial self-emission of the same texture
            // keeps the mesh/texture readable like GoF2's lit
            // hangar without washing the colours out.
            if (tex != null)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", tex);
                mat.SetColor("_EmissionColor",
                    new Color(0.5f, 0.5f, 0.5f));
            }
            mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            mat.SetFloat("_CullMode", 0f);
            return mat;
        }

        /// <summary>
        /// URP Lit material for a GoF2 hangar light-strip mesh: flat
        /// emission in the world's strip colour. The strips' UVs
        /// sample near-black texture regions, so no base map — the
        /// glow is the emission colour alone (Terran amber, Vossk
        /// green, Void pink, Midorian amber, Nivelian blue).
        /// </summary>
        internal static Material BuildSpaceHangarLightsMaterial(Color emission)
        {
            Shader shader = VehicleBuilder.FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[HangarView] No usable shader found (URP Lit/Unlit missing).");
                return null;
            }
            Material mat = new Material(shader);
            mat.SetColor("_BaseColor", Color.black);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission);
            mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            mat.SetFloat("_CullMode", 0f);
            return mat;
        }

        /// <summary>
        /// URP Lit transparent material for a GoF2 hangar alpha mesh
        /// (grates / railings): the hangar's diffuse texture, whose
        /// alpha channel carries the transparency — the alpha mesh's
        /// UVs sample transparent texels (45–85% of sampled texels
        /// have alpha &lt; 128), while the base mesh's UVs sample
        /// fully opaque texels. Same BLEND setup as the GLB
        /// shelter's transparent parts (see BuildHangarMaterial):
        /// SrcAlpha / OneMinusSrcAlpha, no Z-write, Transparent
        /// queue, double-sided (thin parts are viewed from either
        /// side).
        /// </summary>
        internal static Material BuildSpaceHangarAlphaMaterial(Texture2D tex)
        {
            Shader shader = VehicleBuilder.FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[HangarView] No usable shader found (URP Lit/Unlit missing).");
                return null;
            }
            Material mat = new Material(shader);
            mat.SetColor("_BaseColor", Color.white);
            if (tex != null)
            {
                mat.SetTexture("_BaseMap", tex);
            }
            mat.SetFloat("_Metallic", 0.25f);
            mat.SetFloat("_Smoothness", 0.5f);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            mat.SetFloat("_CullMode", 0f);
            return mat;
        }

        // ------------------------------------------------------------------
        /// <summary>
        /// URP Lit material from a resolved GLB material: base colour
        /// + base map, normal map, metallic/smoothness, emissive
        /// (the orange floor light strips), transparent setup for
        /// BLEND parts (LightGlassCover — the Window glass is
        /// skipped in EnsureBuilt; nothing takes its place now,
        /// the open doorway is the view), and cull-off for
        /// double-sided parts (the walls are viewed from inside).
        /// The Floor is lifted from its authored pure-black metal
        /// (diffuse 0, metallic 0.76, smoothness 1.0) to a dark
        /// charcoal semi-gloss: a black metal has no diffuse
        /// component, so with no reflection probe / envmap on the
        /// phone it renders as a black void and the black Batmobile
        /// sinks into it. The lift keeps it dark and glossy while
        /// letting the fill lights model the floor.
        /// </summary>
        internal static Material BuildHangarMaterial(GlbMaterial g, string partName, WorldId world = WorldId.Terran)
        {
            Shader shader = VehicleBuilder.FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[HangarView] No usable shader found (URP Lit/Unlit missing).");
                return null;
            }
            Color baseColor = g != null ? g.BaseColor : Color.white;
            float metallic = g != null ? g.Metallic : 0f;
            float smoothness = g != null ? g.Smoothness : 0.5f;
            if (partName != null && partName.IndexOf("Floor", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                baseColor = new Color(0.18f, 0.18f, 0.18f);
                metallic = 0.3f;
                smoothness = 0.7f;
            }
            // 2026-12-02 (galaxy map, build 21 — Vossk green theme):
            // the shelter's paints shift green in Vossk (the
            // Floor lift is near-neutral, so it passes through).
            baseColor = WorldTheme.ThemeColor(baseColor, world);
            Material mat = new Material(shader);
            mat.SetColor("_BaseColor", baseColor);
            if (g != null && g.BaseMap != null)
            {
                mat.SetTexture("_BaseMap", g.BaseMap);
            }
            if (g != null && g.NormalMap != null)
            {
                mat.SetTexture("_BumpMap", g.NormalMap);
                mat.EnableKeyword("_NORMALMAP");
                mat.SetFloat("_BumpScale", g.NormalScale);
            }
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (g != null && g.Emissive.maxColorComponent > 0.01f)
            {
                mat.EnableKeyword("_EMISSION");
                // Orange floor light strips go green in Vossk.
                mat.SetColor("_EmissionColor", WorldTheme.ThemeColor(g.Emissive, world));
                if (g.EmissiveMap != null)
                {
                    mat.SetTexture("_EmissionMap", g.EmissiveMap);
                }
            }
            if (g != null && g.Transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            if (g != null && g.DoubleSided)
            {
                mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            mat.SetFloat("_CullMode", 0f);
            }
            return mat;
        }
    }
}
