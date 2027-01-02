using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Groundfire
{
    /// <summary>
    /// 2026-12-05 build 124: runtime URP materials for the real GoF2
    /// station meshes — the Vossk station (Vossk homeworld buildings
    /// + Vossk space station) and the Binon station (Terran space
    /// station; "Phinom" in Jesse's dictation — see BUILD124_NOTES.md
    /// for the identification). Built from the staged station diffuse
    /// textures (Resources/Stations/*_tex0.png).
    ///
    /// Mirrors VehicleBuilder.BuildGof2ShipMaterials (same URP Lit
    /// shader, same _BaseMap / _BaseColor / _Metallic / _Smoothness
    /// pattern, same low-metallic rule — the runtime world has no
    /// reflection probes, so high metallic reads black) and the
    /// additive recipe in VehicleTurretSystem (muzzle flash: One/One,
    /// ZWrite off, _SURFACE_TYPE_TRANSPARENT, transparent queue).
    ///
    /// Three materials per station, sharing one texture:
    ///   Base     — URP Lit, diffuse map, white, metallic 0.3 /
    ///              smoothness 0.6. Do NOT set the texture wrap here:
    ///              Binon's UVs run to u = 1.372, so the texture MUST
    ///              stay on Repeat (the .meta default, wrapU/wrapV 1).
    ///              Setting Clamp would smear its edge texels.
    ///   Emissive — URP Lit, diffuse as _BaseMap AND _EmissionMap,
    ///              white _EmissionColor, _EMISSION keyword, registered
    ///              with WorldMaterials so the day/night cycle scales
    ///              the glow like every other city light.
    ///   Lights   — URP Unlit (fallback Lit), diffuse map, additive
    ///              (Blend One One, ZWrite off, transparent queue):
    ///              the lights_add mesh is a set of thin glowing
    ///              strips, so it reads as light, not solid geometry.
    ///              Not day/night registered — it is already pure
    ///              additive light.
    ///
    /// The normal_specular AEIs were decoded for the record but are
    /// NOT staged or wired: GoF2 ships use no normal map, and the
    /// diffuse is the colour authority Jesse asked for.
    /// </summary>
    internal static class StationMaterials
    {
        // Space-station scale: matches the old code-built spine
        // (140 m long), so the GoF2 station reads the same size
        // against the ships as the station it replaces.
        public const float StationScale = 140f;

        // 2026-12-06 (build #189 — Jesse): the Void station is 5x
        // the size of the other stations. The scale AND the dock
        // zone both grow by the same factor, so the garage opens
        // 125 m out instead of 25 m — a ship never has to fly to
        // the dead centre of a 700 m station to dock. These two
        // helpers are the single source of truth: BuildStation
        // (mesh scale + sink), BuildDockZone (GarageZone radius)
        // and StationDockEnvironment (hangar Space/Ground flip)
        // all read them, so the three can never drift apart.
        // Measured Void mesh (build189/measurements_before.md):
        // 138 x 293 x 140 m at 140 scale, 691 x 1466 x 700 m at
        // 700 — the wide part is the crown disc at the top (local
        // y 8, world Y 258, unchanged by the scale: the sink
        // formula keeps the crown at the same height and the
        // station grows down and out, its stalk disappearing
        // into the planet below).
        public const float VoidStationScaleMultiplier = 5f;

        public static float StationScaleFor(WorldId world)
        {
            return world == WorldId.Void || world == WorldId.VoidBoss ? StationScale * VoidStationScaleMultiplier : StationScale;
        }

        // Build #403 / v395 (Jesse, Io Ombak phone test):
        // space-station dock capture was the 25 m town radius
        // around the mesh bounds centre — inside a ~140 m
        // station whose centre sits ~60 m below its crown
        // (Io Ombak/OldOnes mesh: 140x135x103 m, dock Y ~190
        // vs crown 258 and space arrival Y 260). Reaching the
        // visible station did not dock; the ship had to thread
        // to the dead centre. Capture now matches the station
        // structure (90 m, past the 70 m half-width) for every
        // space station; autopilot ArriveRadius, DOCK reach,
        // prompt and collision safe-zone all read this radius
        // via GarageZone, so they widen together. Void keeps
        // its 125 m (5x) zone.
        public const float SpaceStationDockRadius = 90f;

        public static float DockZoneRadiusFor(WorldId world)
        {
            return world == WorldId.Void || world == WorldId.VoidBoss
                ? WorldData.GarageRadius * VoidStationScaleMultiplier
                : SpaceStationDockRadius;
        }

        // The GoF2 mesh top sits at local y 8 (world Y 258).
        // Before build #187 it sat 2 m inside the coded dock pad
        // (the pad spanned local y 6..12, top surface Y = 262);
        // the pad is gone now, so the mesh top is simply the
        // station's crown — the sink amount is unchanged, only
        // the reason for it is. SpaceEnvironment computes the
        // mesh Y from mesh.bounds.max.y at runtime:
        //   meshY = StationTopLocalY - bounds.max.y * StationScale
        // (Vossk -68.9, Binon -63.8).
        public const float StationTopLocalY = 8f;

        private static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<WorldId, Vector3> dockPositionCache =
            new Dictionary<WorldId, Vector3>();

        // 2026-12-15 (build #390 / v382 — Dune system): the 24
        // Dune worlds reuse existing station meshes generically,
        // cycling these 13 source worlds by Dune index. Kaamo is
        // deliberately absent (the Kaamo Club mesh is never used
        // for another world), Void is absent (5x scale / dock
        // special case) and Ceti is absent (base-only ISS, needs
        // the missing-submesh tolerance). Every source here has
        // base + emissive + lights meshes, so Dune stations take
        // the standard three-mesh path with no tolerance branch.
        // No new mesh, no new credit.
        private static readonly WorldId[] DuneStationSourceWorlds = new WorldId[]
        {
            WorldId.Terran, WorldId.Vossk, WorldId.Mars,
            WorldId.Nivelian, WorldId.Midorian, WorldId.Pirate,
            WorldId.Octopod, WorldId.Grey, WorldId.Bobolian,
            WorldId.Leonid, WorldId.Occular, WorldId.OldOnes,
            WorldId.Water,
        };

        // Build #403 / v395 (Jesse: correct GoF2 station on
        // every GoF2 planet, outside mesh + inside hangar):
        // the staged Terran-type station meshes, by source
        // world — Binon (Terran), Decimus (Mars), Emisto
        // (Octopod), Taygete (Grey), Coppolite (Water) and
        // GoF2 stations 037 / 010 / 035 / 036 terran
        // (Bobolian / Leonid / Occular / Old Ones). All nine
        // share the Terran diffuse atlas; the UVs differ per
        // mesh, as the original per-planet Terran stations do.
        private static readonly WorldId[] TerranStationSourceWorlds =
            new WorldId[]
        {
            WorldId.Terran, WorldId.Mars, WorldId.Octopod,
            WorldId.Grey, WorldId.Water, WorldId.Bobolian,
            WorldId.Leonid, WorldId.Occular, WorldId.OldOnes,
        };

        /// <summary>
        /// Build #390 / v382: which existing world's station mesh
        /// (and gate disc/emblem art) a generic planet reuses.
        /// Dune/Neox cycle DuneStationSourceWorlds by generic
        /// index; non-generic worlds return themselves, so
        /// callers can use it unguarded. Build #403 (Jesse):
        /// GoF2 planets instead take their ORIGINAL station
        /// faction's mesh (Gof2Data.StationKindFor) — Vossk /
        /// Nivelian / Midorian have one staged mesh each
        /// (Nehébru and Var Hastra are those planets' own
        /// stations), Terran planets cycle the nine Terran-type
        /// meshes with exact overrides for the five Terran
        /// planets whose own station mesh is staged (Binon,
        /// Decimus, Emisto, Taygete, Coppolite). The old
        /// generic index % 13 cycle put e.g. the Old Ones mesh
        /// on Io Ombak and pirate/Void-adjacent types on
        /// faction planets; Kaamo/Void/Ceti stay excluded.
        /// </summary>
        public static WorldId DuneStationSourceWorldFor(WorldId world)
        {
            // v681 (Jesse): Tortuga is an Outlaw station and
            // Eden Prime a Terran one -- name their source
            // worlds so the exterior mesh (and gate art) match
            // instead of falling through to a cycle mesh.
            if (world == WorldId.Gof1Tortuga) return WorldId.Pirate;
            if (world == WorldId.Gof1EdenPrime) return WorldId.Terran;
            if (!WorldData.IsGenericPlanetWorld(world))
            {
                return world;
            }
            if (WorldData.IsExtraWorld(world))
            {
                // v681 (Jesse): Outlaw/pirate Extra worlds use
                // the Pirate station mesh outside (Midorian
                // hangar room inside -- no pirate room exists);
                // Vossk worlds the Vossk station, Terran worlds
                // the Terran cycle, as before.
                if (ExtraData.IsPirateWorld(world))
                {
                    return WorldId.Pirate;
                }
                switch (ExtraData.StationKindFor(world))
                {
                    case Gof2Data.StationKind.Vossk: return WorldId.Vossk;
                    case Gof2Data.StationKind.Nivelian: return WorldId.Nivelian;
                    case Gof2Data.StationKind.Midorian: return WorldId.Midorian;
                    default: return TerranStationSourceWorlds[
                        WorldData.ExtraIndex(world) % TerranStationSourceWorlds.Length];
                }
            }
            if (WorldData.IsGof2World(world))
            {
                // 2026-12-29 (Jesse): Valkyrie Station is its own
                // GoF2 battlestation mesh, never a Terran cycle mesh.
                if (world == WorldId.Valkyrie) return WorldId.Valkyrie;
                // Exact original station mesh staged for this
                // planet (see the Terran pool comment above;
                // Nehébru/Var Hastra resolve exact through
                // their faction source worlds below).
                if (world == WorldId.Binon) return WorldId.Terran;
                if (world == WorldId.Decimus) return WorldId.Mars;
                if (world == WorldId.Emisto) return WorldId.Octopod;
                if (world == WorldId.Taygete) return WorldId.Grey;
                if (world == WorldId.Coppolite) return WorldId.Water;
                switch (Gof2Data.StationKindFor(world))
                {
                    case Gof2Data.StationKind.Vossk:
                        return WorldId.Vossk;
                    case Gof2Data.StationKind.Nivelian:
                        return WorldId.Nivelian;
                    case Gof2Data.StationKind.Midorian:
                        return WorldId.Midorian;
                    default:
                        return TerranStationSourceWorlds[
                            WorldData.Gof2Index(world)
                            % TerranStationSourceWorlds.Length];
                }
            }
            return DuneStationSourceWorlds[
                WorldData.GenericIndex(world) % DuneStationSourceWorlds.Length];
        }

        /// <summary>
        /// Build #359 (Jesse): the one resource-name owner for each
        /// world's space-station mesh. SpaceEnvironment builds the
        /// mesh from this name and StationDockPositionFor reads the
        /// same base mesh's bounds, so the visible station and its
        /// dock point can never resolve to different station types.
        /// Copy worlds reuse their source world's station.
        /// </summary>
        public static string StationMeshResourceFor(WorldId world)
        {
            // Build #390 / v382: Dune worlds reuse their source
            // world's mesh (never Kaamo — see the source list).
            if (world == WorldId.Valkyrie) return "ValkyrieStation";
            if (WorldData.IsGenericPlanetWorld(world))
            {
                return StationMeshResourceFor(DuneStationSourceWorldFor(world));
            }
            if (world == WorldId.Void || world == WorldId.VoidBoss) return "VoidStation";
            if (world == WorldId.Vossk || world == WorldId.Vossk2) return "VosskStation";
            if (world == WorldId.Mars) return "MarsStation";
            if (world == WorldId.Nivelian || world == WorldId.Nivelian2) return "NivelianStation";
            if (world == WorldId.Midorian || world == WorldId.Midorian2) return "MidorianStation";
            if (world == WorldId.Pirate || world == WorldId.Pirate2) return "PirateStation";
            if (world == WorldId.Octopod) return "OctopodStation";
            if (world == WorldId.Grey) return "GreyStation";
            if (world == WorldId.Bobolian) return "BobolianStation";
            if (world == WorldId.Ceti) return "CetiStation";
            if (world == WorldId.Leonid) return "LeonidStation";
            if (world == WorldId.Occular) return "OccularStation";
            if (world == WorldId.OldOnes) return "OldOnesStation";
            if (world == WorldId.Kaamo) return "KaamoClubStation";
            if (world == WorldId.Water) return "CoppoliteStation";
            // 2026-12-12 (build #377 — Sol planet worlds): reused existing
            // station meshes, distinct per planet (SPEC): Mercury Grey,
            // Venus Midorian (Var Hastra), Jupiter Bobolian, Saturn Leonid,
            // Uranus Nivelian, Neptune Ceti (ISS — base only, see the Ceti
            // tolerance below), Pluto Occular. No new mesh, no new credit.
            if (world == WorldId.Mercury) return "GreyStation";
            if (world == WorldId.Venus) return "MidorianStation";
            if (world == WorldId.Jupiter) return "BobolianStation";
            if (world == WorldId.Saturn) return "LeonidStation";
            if (world == WorldId.Uranus) return "NivelianStation";
            if (world == WorldId.Neptune) return "CetiStation";
            if (world == WorldId.Pluto) return "OccularStation";
            return "BinonStation";
        }

        /// <summary>
        /// Build #359 (Jesse): the dock point for every space
        /// station is the middle/centre of the station mesh, not
        /// its crown. The station root remains at
        /// JumpGateSystem.StationPositionFor (world-local
        /// (-1550, 250, 550)) and the mesh remains sunk so its top
        /// is StationTopLocalY above that root; this returns the
        /// base hull mesh's transformed bounds centre:
        ///   x/z = root x/z + bounds.center.x/z * station scale
        ///   y   = root y + StationTopLocalY
        ///         - bounds.size.y * station scale / 2.
        /// The base hull is the bounds authority. Emissive and
        /// additive lights/FX parts are deliberately excluded:
        /// they are glow strips/rings, and the Void lights ring is
        /// kilometres wide, so including it would move the dock
        /// point away from the station Jesse sees. The ready gate
        /// mirrors SpaceEnvironment.BuildStation exactly (Kaamo
        /// and Ceti tolerate their missing standard sub-meshes);
        /// if the real station cannot build, the fallback is the
        /// code-built station's bounds centre (local y 3, or 15
        /// for the 5x Void root). Cached per world because radar,
        /// destination classification and the space-floor helper
        /// read it repeatedly.
        /// </summary>
        // Build #408: dock positions are render-space; the
        // cache must not survive an origin shift (stale dock
        // points after travel — Saturn/Earth, Valkyrie gate).
        private static bool dockCacheHooked;
        public static Vector3 StationDockPositionFor(WorldId world)
        {
            if (!dockCacheHooked)
            {
                dockCacheHooked = true;
                WorldData.OnOriginShifted += delegate { dockPositionCache.Clear(); };
            }
            Vector3 cached;
            if (dockPositionCache.TryGetValue(world, out cached))
            {
                return cached;
            }

            Vector3 root = JumpGateSystem.StationPositionFor(world);
            string station = StationMeshResourceFor(world);
            Mesh baseMesh = Resources.Load<Mesh>("Stations/" + station);
            Mesh emissiveMesh = Resources.Load<Mesh>("Stations/" + station + "_Emissive");
            Mesh lightsMesh = world == WorldId.Kaamo
                ? null
                : Resources.Load<Mesh>("Stations/" + station + "_LightsAdd");
            // 2026-12-12 (build #377 — Sol planet worlds): Neptune reuses
            // the Ceti ISS mesh (base only), so it gets Ceti's tolerance.
            bool stationReady = baseMesh != null
                && (emissiveMesh != null || world == WorldId.Ceti || world == WorldId.Neptune)
                && (lightsMesh != null || world == WorldId.Kaamo || world == WorldId.Ceti
                    || world == WorldId.Neptune);

            Vector3 dock;
            if (stationReady)
            {
                float stationScale = StationScaleFor(world);
                Bounds bounds = baseMesh.bounds;
                dock = root + new Vector3(
                    bounds.center.x * stationScale,
                    StationTopLocalY - bounds.size.y * stationScale * 0.5f,
                    bounds.center.z * stationScale);
            }
            else
            {
                dock = root + new Vector3(
                    0f,
                    world == WorldId.Void ? 15f : 3f,
                    0f);
            }

            dockPositionCache[world] = dock;
            return dock;
        }

        /// <summary>
        /// 2026-12-25 (Jesse): leaving a space station exits
        /// JUST OUTSIDE the station. Distance from the dock
        /// centre (StationDockPositionFor) to a point clear of
        /// the hull in any horizontal direction: the base
        /// mesh's horizontal corner radius at station scale
        /// plus a 15 m margin, so the ship is outside the
        /// structure whichever way it undocks (the 5x Void
        /// station included). Fallback matches the dock
        /// fallback above when the real mesh cannot build.
        /// </summary>
        public static float StationExitDistanceFor(WorldId world)
        {
            Mesh baseMesh = Resources.Load<Mesh>(
                "Stations/" + StationMeshResourceFor(world));
            if (baseMesh == null)
            {
                return world == WorldId.Void || world == WorldId.VoidBoss
                    ? 380f : 105f;
            }
            float stationScale = StationScaleFor(world);
            float halfX = baseMesh.bounds.extents.x * stationScale;
            float halfZ = baseMesh.bounds.extents.z * stationScale;
            float corner = Mathf.Sqrt(halfX * halfX + halfZ * halfZ);
            return Mathf.Max(corner + 15f, 100f);
        }

        // Build #408: faction building ring materials by mesh name.
        public static Material StationBaseFor(string station) { return Base(station, Color.white); }
        public static Material StationEmissiveFor(string station) { return Emissive(station, Color.white); }
        public static Material StationLightsFor(string station) { return Lights(station, Color.white); }
        public static Material VosskStationBase { get { return Base("VosskStation", Color.white); } }
        public static Material VosskStationEmissive { get { return Emissive("VosskStation", Color.white); } }
        public static Material VosskStationLights { get { return Lights("VosskStation", Color.white); } }
        public static Material ValkyrieStationBase { get { return Base("ValkyrieStation", Color.white); } }
        public static Material ValkyrieStationEmissive { get { return Emissive("ValkyrieStation", Color.white); } }
        public static Material ValkyrieStationLights { get { return Lights("ValkyrieStation", Color.white); } }
        public static Material BinonStationBase { get { return Base("BinonStation", Color.white); } }
        public static Material BinonStationEmissive { get { return Emissive("BinonStation", Color.white); } }
        public static Material BinonStationLights { get { return Lights("BinonStation", Color.white); } }

        // 2026-12-08 (build #258 — Jesse): Mars uses its OWN
        // Terran station mesh now — the Decimus station (GoF2
        // station 005 terran, system 1 Terran), NOT Binon.
        // Same Terran diffuse texture as Binon (the shared
        // stations_terran_diffuse atlas — the staged PNG is
        // byte-identical); the UVs differ per mesh, so the same
        // texture reads differently on Decimus. Same material
        // recipe as Binon (URP Lit, metallic 0.3 / smoothness
        // 0.6, diffuse as emission map, additive lights).
        public static Material MarsStationBase { get { return Base("MarsStation", Color.white); } }
        public static Material MarsStationEmissive { get { return Emissive("MarsStation", Color.white); } }
        public static Material MarsStationLights { get { return Lights("MarsStation", Color.white); } }

        // 2026-12-08 (build #257): the three new worlds get their
        // own GoF2 station meshes — Nehébru (GoF2 station 000
        // nivelian) for Nivelian and Var Hastra (GoF2 station 078
        // midorian) for Midorian, both converted by build #265
        // (#124 / #258 pipeline, own faction diffuse atlases), and
        // the pirate outpost (GoF2 station_pirates.aem, own pirates
        // diffuse atlas, 2048²) for Pirate, converted by build #257
        // with the same pipeline. Same material recipe as Binon /
        // Mars (URP Lit, metallic 0.3 / smoothness 0.6, diffuse as
        // emission map, additive lights). Same KritoJPK source as
        // the other stations, so no new credit is owed — the GoF2
        // entry wording is extended in CreditsUI.cs.
        public static Material NivelianStationBase { get { return Base("NivelianStation", Color.white); } }
        public static Material NivelianStationEmissive { get { return Emissive("NivelianStation", Color.white); } }
        public static Material NivelianStationLights { get { return Lights("NivelianStation", Color.white); } }
        public static Material MidorianStationBase { get { return Base("MidorianStation", Color.white); } }
        public static Material MidorianStationEmissive { get { return Emissive("MidorianStation", Color.white); } }
        public static Material MidorianStationLights { get { return Lights("MidorianStation", Color.white); } }
        public static Material PirateStationBase { get { return Base("PirateStation", Color.white); } }
        public static Material PirateStationEmissive { get { return Emissive("PirateStation", Color.white); } }
        public static Material PirateStationLights { get { return Lights("PirateStation", Color.white); } }

        // 2026-12-08 (build #264 — Kaamo World): the Kaamo Club
        // station (GoF2 station_kaamo_club.aem + _emissive, converted
        // build #264). Same material recipe as Binon / Mars (URP Lit,
        // metallic 0.3 / smoothness 0.6, diffuse as emission map,
        // additive lights). The diffuse is the shared Midorian atlas
        // (KaamoClubStation_tex0.png is byte-identical to
        // MidorianStation_tex0.png — Shima is officially in Midorian
        // space, and the eye test agrees). There is NO diffuse
        // lights_add file for the Kaamo Club (base + emissive + an
        // fx_anim set of animated neon signage instead) — the Lights
        // property exists so the BuildStation ternary has a Kaamo
        // branch, but the standard lights slot is null for Kaamo by
        // design (see BuildStation) and the property is never applied.
        // 2026-12-08 (build #300 — Jesse): the animated casino lights
        // ARE now implemented — the fx_anim set (FxAnim, FxAnimAlpha,
        // FxAnimEmissive, and the fx_anim_add-derived LightsAdd) is
        // staged under Resources/Stations/ and wired through a
        // dedicated FX pass (KaamoClubStationFx / KaamoClubStationFxAlpha
        // below) using its own fx texture (KaamoClubStation_fx.png,
        // decoded from tex_player_station_fx.aei), NOT the diffuse
        // atlas. Same KritoJPK source as the other stations, so no new
        // credit is owed.
        public static Material KaamoClubStationBase { get { return Base("KaamoClubStation", Color.white); } }
        public static Material KaamoClubStationEmissive { get { return Emissive("KaamoClubStation", Color.white); } }
        public static Material KaamoClubStationLights { get { return Lights("KaamoClubStation", Color.white); } }
        public static Material KaamoClubStationFx { get { return FxAdditive("KaamoClubStation"); } }
        public static Material KaamoClubStationFxAlpha { get { return FxAlpha("KaamoClubStation"); } }

        // 2026-12-08 (build #266 — Water World): the Coppolite
        // station (GoF2 station_009_terran, converted + staged
        // by Worker E under Resources/Stations/ as
        // CoppoliteStation (+ _Emissive + _LightsAdd) with its
        // own diffuse texture). Same material recipe as Binon /
        // Mars (URP Lit, metallic 0.3 / smoothness 0.6, diffuse
        // as emission map, additive lights). All three meshes
        // exist, so BuildStation takes the standard three-mesh
        // path — no Kaamo-style null tolerance is needed. Same
        // KritoJPK source as the other stations, so no new
        // credit is owed (CreditsUI.cs already names it).
        public static Material CoppoliteStationBase { get { return Base("CoppoliteStation", Color.white); } }
        public static Material CoppoliteStationEmissive { get { return Emissive("CoppoliteStation", Color.white); } }
        public static Material CoppoliteStationLights { get { return Lights("CoppoliteStation", Color.white); } }

        // 2026-12-08 (build #265 — unique station meshes): the seven
        // minor-race worlds get their own GoF2 station meshes — Emisto
        // (GoF2 station 006 terran) for Octopod, Taygete (station 008
        // terran) for Grey, station 037 terran for Bobolian, station
        // 010 terran for Leonid, station 035 terran for Occular and
        // station 036 terran for Old Ones (all converted by build #265,
        // #124 / #258 pipeline, shared Terran diffuse atlas — the
        // staged PNGs are byte-identical to Binon's, the UVs differ
        // per mesh so the same texture reads differently), plus the
        // NASA ISS (A) for Ceti (downloaded, public domain — see
        // CreditsUI.cs; single OBJ + 384x64 palette PNG, no emissive
        // or lights_add parts, so Ceti has a Base property only and
        // BuildStation's stationReady gate is null-tolerant for it,
        // like Kaamo). Same material recipe as Binon / Mars (URP Lit,
        // metallic 0.3 / smoothness 0.6, diffuse as emission map,
        // additive lights). The palette PNG needs no size assumption
        // — Base() just loads Stations/<name>_tex0. Same KritoJPK
        // source as the other stations for the six GoF2 meshes, so
        // no new credit is owed for them; the ISS is credited in its
        // own DOWNLOADED MODELS entry.
        public static Material OctopodStationBase { get { return Base("OctopodStation", Color.white); } }
        public static Material OctopodStationEmissive { get { return Emissive("OctopodStation", Color.white); } }
        public static Material OctopodStationLights { get { return Lights("OctopodStation", Color.white); } }
        public static Material GreyStationBase { get { return Base("GreyStation", Color.white); } }
        public static Material GreyStationEmissive { get { return Emissive("GreyStation", Color.white); } }
        public static Material GreyStationLights { get { return Lights("GreyStation", Color.white); } }
        public static Material BobolianStationBase { get { return Base("BobolianStation", Color.white); } }
        public static Material BobolianStationEmissive { get { return Emissive("BobolianStation", Color.white); } }
        public static Material BobolianStationLights { get { return Lights("BobolianStation", Color.white); } }
        public static Material CetiStationBase { get { return Base("CetiStation", Color.white); } }
        public static Material LeonidStationBase { get { return Base("LeonidStation", Color.white); } }
        public static Material LeonidStationEmissive { get { return Emissive("LeonidStation", Color.white); } }
        public static Material LeonidStationLights { get { return Lights("LeonidStation", Color.white); } }
        public static Material OccularStationBase { get { return Base("OccularStation", Color.white); } }
        public static Material OccularStationEmissive { get { return Emissive("OccularStation", Color.white); } }
        public static Material OccularStationLights { get { return Lights("OccularStation", Color.white); } }
        public static Material OldOnesStationBase { get { return Base("OldOnesStation", Color.white); } }
        public static Material OldOnesStationEmissive { get { return Emissive("OldOnesStation", Color.white); } }
        public static Material OldOnesStationLights { get { return Lights("OldOnesStation", Color.white); } }

        // 2026-12-05 (build #160 — Void mothership): the Void
        // station mesh DOES exist in GoF2 — station_void.aem (+
        // _emissive + _add) was in STATIONS_1_oap9.zip all along;
        // build #148 only searched the staged tree, which held
        // just Binon + Vossk, and wrongly concluded there was no
        // Void mesh. The Void space station now uses the real
        // Void station mesh + its own void diffuse texture, white
        // tints (the texture is already dark purple — no pink
        // re-skin). The emissive pass uses GoF2's own glow
        // texture (stations_void_glow.aei) as the _EmissionMap:
        // the glow file's content lives in the texture's right
        // half, exactly the half the emissive mesh's UVs sample
        // (u 0.49..0.99). Same source as the other stations, so
        // no new credit is owed (GoF2 SOURCE GAMES entry covers
        // stations; its wording is extended in CreditsUI.cs).
        // The pink dock lights stay (BuildStation, build #148).
        public static Material VoidStationBase { get { return Base("VoidStation", Color.white); } }
        public static Material VoidStationEmissive { get { return Emissive("VoidStation", Color.white, "VoidStation_glow"); } }
        public static Material VoidStationLights { get { return Lights("VoidStation", Color.white); } }

        // 2026-12-08 (build #278 — per-world hangar meshes):
        // generic accessors so a hangar can use any staged
        // station's materials by resource name, without a
        // per-station property. The private Base/Emissive/Lights
        // builders cache by key, so these are cheap after the
        // first call for a station.
        public static Material StationBaseMaterial(string station) { return Base(station, Color.white); }
        public static Material StationEmissiveMaterial(string station) { return Emissive(station, Color.white); }
        public static Material StationLightsMaterial(string station) { return Lights(station, Color.white); }

        // 2026-12-15 (build #390 / v382 — Dune system): accent-
        // tinted variants of the reused source station's
        // materials, so each Dune station reads in its planet's
        // accent colour (DuneData.AccentFor) without new art.
        // The tint/emission colour is part of the Base/Emissive/
        // Lights cache key, so these never mutate the source
        // world's shared white materials. Alpha stays 1 (a raw
        // Color multiply would scale it).
        private static Color DuneAccentTint(WorldId world, float amount)
        {
            Color tint = Color.Lerp(Color.white,
                DuneData.AccentFor(world), amount);
            tint.a = 1f;
            return tint;
        }

        public static Material DuneStationBaseFor(WorldId world)
        {
            // Build #403 (Jesse): a GoF2 station wears its
            // original faction texture untinted (white), like
            // the homeworld stations; the accent tint stays
            // Dune/Neox-only.
            if (WorldData.IsGof2World(world))
            {
                return StationBaseMaterial(StationMeshResourceFor(world));
            }
            return Base(StationMeshResourceFor(world),
                DuneAccentTint(world, 0.35f));
        }

        public static Material DuneStationEmissiveFor(WorldId world)
        {
            // Build #403 (Jesse): a GoF2 station wears its
            // original faction texture untinted (white), like
            // the homeworld stations; the accent tint stays
            // Dune/Neox-only.
            if (WorldData.IsGof2World(world))
            {
                return StationEmissiveMaterial(StationMeshResourceFor(world));
            }
            return Emissive(StationMeshResourceFor(world),
                DuneAccentTint(world, 0.50f));
        }

        public static Material DuneStationLightsFor(WorldId world)
        {
            // Build #403 (Jesse): a GoF2 station wears its
            // original faction texture untinted (white), like
            // the homeworld stations; the accent tint stays
            // Dune/Neox-only.
            if (WorldData.IsGof2World(world))
            {
                return StationLightsMaterial(StationMeshResourceFor(world));
            }
            return Lights(StationMeshResourceFor(world),
                DuneAccentTint(world, 0.50f));
        }


        // 2026-12-13 (build #380 — Jesse, v370 screenshots):
        // the Vossk station mesh is an OPEN shell (canopy /
        // stalk fins) whose exterior faces are back-facing
        // under Unity's default Cull Back, so the canopy
        // rendered as holes/shards from outside (preview
        // renders: front-culled canopy coverage 0.52 vs
        // 0.90 double-sided; every other station mesh is a
        // closed solid and unaffected). Render the Vossk
        // station materials double-sided. This covers the
        // space station, the Vossk town buildings and any
        // hangar backdrop, which all share these cached
        // materials. Normals already point outward, and URP
        // flips the normal for back faces, so lighting
        // stays correct on both sides.
        private static void ApplyStationCull(Material mat, string station)
        {
            if (station == "VosskStation")
            {
                mat.SetInt("_Cull", (int)CullMode.Off);
                mat.SetFloat("_CullMode", 0f);
            }
        }

        private static Texture2D LoadTexture(string resourcePath)
        {
            Texture2D tex;
            if (texCache.TryGetValue(resourcePath, out tex))
            {
                return tex;
            }
            tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null)
            {
                Debug.LogWarning("[StationMaterials] Station texture not found at " + resourcePath + ".");
            }
            texCache.Add(resourcePath, tex);
            return tex;
        }

        private static Texture2D LoadStationTexture(string station)
        {
            return LoadTexture("Stations/" + station + "_tex0");
        }

        private static Shader FindLitShader()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            if (shader == null)
            {
                Debug.LogWarning("[StationMaterials] No URP shader found; station material skipped.");
            }
            return shader;
        }

        // 2026-12-05 (build #148 — Void homeworld): the base
        // tint multiplies the diffuse (white = the original
        // station; the Void pink tint re-skins the Vossk
        // texture). The tint is part of the cache key.
        private static Material Base(string station, Color tint)
        {
            string key = "base," + station + "," + tint;
            Material mat;
            if (cache.TryGetValue(key, out mat))
            {
                return mat;
            }
            Shader shader = FindLitShader();
            if (shader == null)
            {
                return null;
            }
            Texture2D diffuse = LoadStationTexture(station);
            mat = new Material(shader);
            mat.SetColor("_BaseColor", tint);
            if (diffuse != null)
            {
                mat.SetTexture("_BaseMap", diffuse);
            }
            mat.SetFloat("_Metallic", 0.3f);
            mat.SetFloat("_Smoothness", 0.6f);
            // v674 (Jesse): the Vossk station exterior read
            // near-black in space (dark diffuse, no reflection
            // probes); partial self-emission of its own texture
            // keeps the GoF2 mesh/texture readable on approach.
            if (station == "VosskStation" && diffuse != null)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", diffuse);
                mat.SetColor("_EmissionColor",
                    new Color(0.45f, 0.45f, 0.45f));
            }
            ApplyStationCull(mat, station);
            cache.Add(key, mat);
            return mat;
        }

        // 2026-12-05 (build #160 — Void mothership): the
        // optional emissionTexture is a separate glow map used
        // as the _EmissionMap (the Void station's own glow
        // texture); when null the diffuse doubles as the emission
        // map, as before. It is part of the cache key.
        private static Material Emissive(string station, Color emission, string emissionTexture = null)
        {
            string key = "emissive," + station + "," + emission + "," + (emissionTexture ?? "");
            Material mat;
            if (cache.TryGetValue(key, out mat))
            {
                return mat;
            }
            Shader shader = FindLitShader();
            if (shader == null)
            {
                return null;
            }
            Texture2D diffuse = LoadStationTexture(station);
            mat = new Material(shader);
            mat.SetColor("_BaseColor", Color.white);
            if (diffuse != null)
            {
                mat.SetTexture("_BaseMap", diffuse);
            }
            Texture2D emissionMap = emissionTexture != null ? LoadTexture("Stations/" + emissionTexture) : diffuse;
            if (emissionMap != null)
            {
                mat.SetTexture("_EmissionMap", emissionMap);
            }
            mat.SetFloat("_Metallic", 0.3f);
            mat.SetFloat("_Smoothness", 0.6f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission);
            ApplyStationCull(mat, station);
            cache.Add(key, mat);
            WorldMaterials.RegisterGlow(mat, emission);
            return mat;
        }

        private static Material Lights(string station, Color tint)
        {
            string key = "lights," + station + "," + tint;
            Material mat;
            if (cache.TryGetValue(key, out mat))
            {
                return mat;
            }
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = FindLitShader();
            }
            if (shader == null)
            {
                return null;
            }
            Texture2D diffuse = LoadStationTexture(station);
            mat = new Material(shader);
            mat.SetColor("_BaseColor", tint);
            if (diffuse != null)
            {
                mat.SetTexture("_BaseMap", diffuse);
            }
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f);
            mat.SetInt("_SrcBlend", (int)BlendMode.One);
            mat.SetInt("_DstBlend", (int)BlendMode.One);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            ApplyStationCull(mat, station);
            cache.Add(key, mat);
            return mat;
        }

        // 2026-12-08 (build #300 — Kaamo Club animated casino lights,
        // Jesse): the dedicated FX pass. The fx_anim meshes sample
        // the station's OWN fx texture (Stations/<station>_fx.png,
        // decoded from tex_player_station_fx.aei), NOT the diffuse
        // atlas — the manifest UV ranges prove it (fx_anim u
        // 0.008-0.397 / v 0.015-0.083, fx_anim_alpha u 0.332-0.999 /
        // v 0.004-0.667, fx_anim_emissive u 0.009-0.396 / v 0.007-0.041,
        // lights_add u 0-1 / v 0.002-1.684 — the v > 1 range tiles on
        // the .meta Repeat wrap). Same additive recipe as Lights()
        // (URP Unlit, Blend One One, ZWrite off, transparent queue):
        // the neon signage reads as light, not solid geometry. Not
        // day/night registered — it is already pure additive light,
        // like Lights(). Only Kaamo has an _fx texture today.
        private static Material FxAdditive(string station)
        {
            string key = "fxadditive," + station;
            Material mat;
            if (cache.TryGetValue(key, out mat))
            {
                return mat;
            }
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = FindLitShader();
            }
            if (shader == null)
            {
                return null;
            }
            Texture2D fx = LoadTexture("Stations/" + station + "_fx");
            mat = new Material(shader);
            mat.SetColor("_BaseColor", Color.white);
            if (fx != null)
            {
                mat.SetTexture("_BaseMap", fx);
            }
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f);
            mat.SetInt("_SrcBlend", (int)BlendMode.One);
            mat.SetInt("_DstBlend", (int)BlendMode.One);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            cache.Add(key, mat);
            return mat;
        }

        // 2026-12-08 (build #300 — Kaamo Club animated casino lights,
        // Jesse): the alpha-blended half of the FX pass, for the
        // fx_anim_alpha mesh only. The fx texture carries real alpha
        // (~23-31% of pixels transparent in that mesh's UV region),
        // and the GoF2 _alpha part renders alpha-blended, not
        // additive — additive would make its semi-transparent regions
        // glow. Same URP Unlit + fx texture as FxAdditive, but Blend
        // SrcAlpha OneMinusSrcAlpha. Not day/night registered.
        private static Material FxAlpha(string station)
        {
            string key = "fxalpha," + station;
            Material mat;
            if (cache.TryGetValue(key, out mat))
            {
                return mat;
            }
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = FindLitShader();
            }
            if (shader == null)
            {
                return null;
            }
            Texture2D fx = LoadTexture("Stations/" + station + "_fx");
            mat = new Material(shader);
            mat.SetColor("_BaseColor", Color.white);
            if (fx != null)
            {
                mat.SetTexture("_BaseMap", fx);
            }
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            cache.Add(key, mat);
            return mat;
        }
    }
}
