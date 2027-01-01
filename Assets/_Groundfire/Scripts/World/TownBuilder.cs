// Groundfire — towns (DESIGN.md §1). Builds the 3 towns at runtime:
// garage building + GarageZone trigger (radius 25 m), 6-10 box buildings
// each, signs, light poles. Flat-color URP Lit materials created in code
// (Shader.Find("Universal Render Pipeline/Lit") — never Built-in "Standard").
//
// PERFORMANCE (§13): buildings/props are combined into a few meshes per
// material (one draw call per material for ALL towns), instead of one
// GameObject per building. Buildings, garage and rocks get colliders;
// light poles and trees do not (noted in DEVIATIONS.md).
//
// This file also holds the two shared world helpers other builders use:
// WorldMaterials (cached flat-colour URP Lit materials) and PropMeshUtil
// (shared primitive meshes + a unit cone + mesh combining).
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    internal static class WorldMaterials
    {
        private static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        // 2026-12-08 (build #257): the three new worlds — their
        // palettes are the Terran base colours hue-shifted toward
        // the world hue by WorldTheme.ThemeColor, so every For()
        // method below only needs one branch each. The world's
        // accent colour for neon / beacons / discs.
        // 2026-12-08 (build #260): the seven new worlds join
        // the "new world" set (same Terran-base hue-shifted
        // palettes, one accent per world).
        private static bool IsNewWorld(WorldId world)
        {
            return world == WorldId.Nivelian || world == WorldId.Midorian || world == WorldId.Pirate
                || world == WorldId.Nivelian2 || world == WorldId.Midorian2 || world == WorldId.Pirate2
                || world == WorldId.Octopod || world == WorldId.Grey || world == WorldId.Bobolian
                || world == WorldId.Ceti || world == WorldId.Leonid || world == WorldId.Occular
                || world == WorldId.OldOnes || world == WorldId.Kaamo || world == WorldId.Water
                // 2026-12-12 (build #377 — Sol planet worlds)
                || world == WorldId.Mercury || world == WorldId.Venus || world == WorldId.Jupiter
                || world == WorldId.Saturn || world == WorldId.Uranus || world == WorldId.Neptune
                || world == WorldId.Pluto
                // 2026-12-15 (build #390 / v382 — Dune system):
                // the 24 Dune planets join the new-world set —
                // Terran-base palettes hue-shifted toward each
                // planet's accent by WorldTheme.ThemeColor.
                || WorldData.IsGenericPlanetWorld(world);
        }

        private static Color NewWorldAccent(WorldId world)
        {
            // 2026-12-15 (build #390 — Dune system): the planet
            // accent, value-lifted so a dark/grey accent (Giedi
            // Prime) still reads as neon/beacon glow.
            if (WorldData.IsGenericPlanetWorld(world)) return WorldTheme.DuneAccent(world);
            if (world == WorldId.Nivelian) return WorldTheme.NivelianBlueAccent;
            if (world == WorldId.Nivelian2) return WorldTheme.NivelianBlueAccent;
            if (world == WorldId.Midorian) return WorldTheme.MidorianYellowAccent;
            if (world == WorldId.Midorian2) return WorldTheme.MidorianYellowAccent;
            if (world == WorldId.Octopod) return WorldTheme.OctopodTealAccent;
            if (world == WorldId.Grey) return WorldTheme.GreyAccent;
            if (world == WorldId.Bobolian) return WorldTheme.BobolianVioletAccent;
            if (world == WorldId.Ceti) return WorldTheme.CetiOrangeAccent;
            if (world == WorldId.Leonid) return WorldTheme.LeonidGoldAccent;
            if (world == WorldId.Occular) return WorldTheme.OccularLimeAccent;
            if (world == WorldId.OldOnes) return WorldTheme.OldOnesMagentaAccent;
            if (world == WorldId.Kaamo) return WorldTheme.KaamoDarkRedAccent;
            if (world == WorldId.Water) return WorldTheme.WaterBlueAccent;
            if (world == WorldId.Pirate2) return WorldTheme.PirateRedAccent;
            // 2026-12-12 (build #377 — Sol planet worlds)
            if (world == WorldId.Mercury) return WorldTheme.MercuryAccent;
            if (world == WorldId.Venus) return WorldTheme.VenusAccent;
            if (world == WorldId.Jupiter) return WorldTheme.JupiterAccent;
            if (world == WorldId.Saturn) return WorldTheme.SaturnAccent;
            if (world == WorldId.Uranus) return WorldTheme.UranusAccent;
            if (world == WorldId.Neptune) return WorldTheme.NeptuneAccent;
            if (world == WorldId.Pluto) return WorldTheme.PlutoAccent;
            return WorldTheme.PirateRedAccent;
        }


        // Build #409 (Jesse: Terran buildings on many planets):
        // faction town-building palette. Terran/Earth/Dune/Void
        // keep their existing branches; every other world gets
        // its faction colours, never Terran blue glass + white
        // frame. Accent = planet-accent palette for categories
        // without a single faction (GoF2 Terran-faction planets,
        // Neox, GoF1, Alliances, DEEP, Sol, alien homeworlds).
        // Build #411: kind also drives architecture SHAPE (see
        // FactionShape) -- palette alone still read as Terran.
        internal static string FactionBuildingKind(WorldId world)
        {
            if (world == WorldId.Terran || world == WorldId.Earth) return "Terran";
            if (WorldData.IsDuneWorld(world)) return "Dune";
            if (world == WorldId.Void || world == WorldId.VoidBoss) return "Void";
            if (world == WorldId.Mars) return "Mars";
            if (world == WorldId.Kaamo) return "Kaamo";
            if (WorldData.IsGof2World(world))
            {
                switch (Gof2Data.StationKindFor(world))
                {
                    case Gof2Data.StationKind.Vossk: return "Vossk";
                    case Gof2Data.StationKind.Nivelian: return "Nivelian";
                    case Gof2Data.StationKind.Midorian: return "Midorian";
                    // GoF2 Terran-faction planets are colonies, not
                    // Terran itself: bronze/teal colonial palette +
                    // slab shape, never Terran blue glass.
                    default: return "Colonial";
                }
            }
            if (WorldData.IsExtraWorld(world))
            {
                if (ExtraData.IsPirateWorld(world)) return "Midorian";
                switch (ExtraData.StationKindFor(world))
                {
                    case Gof2Data.StationKind.Vossk: return "Vossk";
                    case Gof2Data.StationKind.Nivelian: return "Nivelian";
                    default: break;
                }
                int xi = WorldData.ExtraIndex(world);
                if (xi >= 251) return "Deep";       // Deep 4 (462-465)
                if (xi >= 243) return "Alliances";  // Alliances 8 (454-461)
                return "Gof1";
            }
            if (WorldData.IsNeoxWorld(world))
            {
                string k = NeoxData.NpcKindFor(world);
                if (k == "Pirate") return "Midorian";
                if (k == "Vossk") return "Vossk";
                return "Neox";
            }
            if (world == WorldId.Vossk || world == WorldId.Vossk2) return "Vossk";
            if (world == WorldId.Nivelian || world == WorldId.Nivelian2) return "Nivelian";
            if (world == WorldId.Midorian || world == WorldId.Midorian2
                || world == WorldId.Pirate || world == WorldId.Pirate2) return "Midorian";
            if (world == WorldId.Mercury || world == WorldId.Venus
                || world == WorldId.Jupiter || world == WorldId.Saturn
                || world == WorldId.Uranus || world == WorldId.Neptune
                || world == WorldId.Pluto) return "Sol";
            return "Alien";
        }

        internal static Color FactionAccentColor(WorldId world)
        {
            // Build #411: category accents -- the old default was
            // Terran blue (0.45,0.65,0.85), so every Accent world
            // wore Terran blue glass/neon.
            switch (FactionBuildingKind(world))
            {
                case "Colonial": return new Color(0.90f, 0.55f, 0.22f);
                case "Neox": return new Color(0.15f, 0.80f, 0.72f);
                case "Gof1": return new Color(0.65f, 0.85f, 0.25f);
                case "Alliances": return new Color(0.62f, 0.40f, 0.95f);
                case "Deep": return new Color(0.15f, 0.70f, 0.85f);
                case "Mars": return WorldTheme.MarsRustAccent;
            }
            if (WorldData.IsGenericPlanetWorld(world))
                return WorldTheme.DuneAccent(world);
            if (IsNewWorld(world)) return NewWorldAccent(world);
            return new Color(0.85f, 0.60f, 0.30f);
        }

        // Build #411: per-faction architecture silhouette.
        // Multipliers on the procedural tower footprint/height +
        // forced taper index (-1 = keep varied). Terran/Earth
        // never reach here (their meshes own those worlds).
        internal static void FactionShape(string kind,
            out float wMul, out float hMul, out float dMul, out int taper)
        {
            wMul = 1f; hMul = 1f; dMul = 1f; taper = -1;
            switch (kind)
            {
                case "Vossk":     wMul = 1.45f; hMul = 0.72f; dMul = 1.45f; taper = 0; break;
                case "Nivelian":  wMul = 0.72f; hMul = 1.35f; dMul = 0.72f; taper = 2; break;
                case "Midorian":  wMul = 1.30f; hMul = 0.80f; dMul = 1.10f; taper = 0; break;
                case "Kaamo":     wMul = 1.15f; hMul = 1.20f; dMul = 0.62f; taper = 2; break;
                case "Dune":      wMul = 1.35f; hMul = 0.68f; dMul = 1.35f; taper = 2; break;
                case "Mars":      wMul = 1.25f; hMul = 0.75f; dMul = 1.25f; taper = 2; break;
                case "Colonial":  wMul = 1.10f; hMul = 0.95f; dMul = 0.70f; taper = 1; break;
                case "Neox":      wMul = 0.85f; hMul = 1.15f; dMul = 0.85f; taper = 1; break;
                case "Gof1":      wMul = 1.20f; hMul = 0.85f; dMul = 1.20f; taper = 1; break;
                case "Alliances": wMul = 0.90f; hMul = 1.25f; dMul = 0.90f; taper = 2; break;
                case "Deep":      wMul = 1.25f; hMul = 0.90f; dMul = 1.25f; taper = 0; break;
                case "Sol":       wMul = 1.05f; hMul = 0.90f; dMul = 1.05f; taper = 1; break;
                case "Alien":     wMul = 1.15f; hMul = 1.05f; dMul = 0.80f; taper = 0; break;
                // Void keeps its settled pink city shape.
            }
        }

        private static bool TryFactionBuildingMaterial(
            WorldId world, string role, out Material mat)
        {
            mat = null;
            if (world == WorldId.Terran || world == WorldId.Earth
                || world == WorldId.Void || WorldData.IsDuneWorld(world))
            {
                return false; // existing branches own these
            }
            string kind = FactionBuildingKind(world);
            Color glass, light, frame, neon, window;
            if (kind == "Vossk")
            {
                glass = new Color(0.10f, 0.34f, 0.20f);
                light = new Color(0.16f, 0.46f, 0.28f);
                frame = new Color(0.55f, 0.72f, 0.58f);
                neon = WorldTheme.VosskGreenAccent;
                window = new Color(0.65f, 1.0f, 0.30f);
            }
            else if (kind == "Nivelian")
            {
                glass = new Color(0.14f, 0.22f, 0.48f);
                light = new Color(0.20f, 0.34f, 0.62f);
                frame = new Color(0.62f, 0.78f, 0.88f);
                neon = new Color(0.25f, 0.75f, 1.0f);
                window = new Color(0.75f, 0.92f, 1.0f);
            }
            else if (kind == "Midorian")
            {
                glass = new Color(0.38f, 0.22f, 0.12f);
                light = new Color(0.50f, 0.32f, 0.18f);
                frame = new Color(0.72f, 0.55f, 0.38f);
                neon = new Color(1.0f, 0.42f, 0.12f);
                window = new Color(1.0f, 0.62f, 0.25f);
            }
            else if (kind == "Kaamo")
            {
                // Casino: black-plum glass, gold frame/neon, red windows.
                glass = new Color(0.16f, 0.08f, 0.10f);
                light = new Color(0.26f, 0.13f, 0.14f);
                frame = new Color(0.72f, 0.52f, 0.20f);
                neon = new Color(1.0f, 0.78f, 0.25f);
                window = new Color(1.0f, 0.30f, 0.22f);
            }
            else
            {
                Color accent = FactionAccentColor(world);
                glass = Color.Lerp(new Color(0.12f, 0.14f, 0.18f), accent, 0.45f);
                light = Color.Lerp(new Color(0.18f, 0.20f, 0.24f), accent, 0.60f);
                frame = Color.Lerp(new Color(0.55f, 0.55f, 0.55f), accent, 0.35f);
                neon = accent;
                window = Color.Lerp(accent, new Color(1.0f, 0.72f, 0.35f), 0.45f);
            }
            if (role == "glass") mat = Get(glass, 0.25f, 0.8f);
            else if (role == "light") mat = Get(light, 0.25f, 0.8f);
            else if (role == "frame") mat = Get(frame, 0.15f, 0.55f);
            else if (role == "neon") mat = GetEmissive(neon);
            else if (role == "window") mat = GetEmissive(window);
            else if (role == "mullion")
                mat = Get(Color.Lerp(glass, Color.black, 0.55f), 0.1f, 0.4f);
            else if (role == "brick")
                mat = Get(Color.Lerp(frame, glass, 0.45f), 0f, 0.6f);
            else if (role == "terrace")
                mat = Get(Color.Lerp(glass, new Color(0.14f, 0.42f, 0.18f), 0.4f), 0f, 0.6f);
            return mat != null;
        }

        public static Material Get(Color color, float metallic = 0f, float smoothness = 0.5f)
        {
            string key = color.r.ToString("F2") + "," + color.g.ToString("F2") + "," + color.b.ToString("F2")
                + "," + metallic.ToString("F2") + "," + smoothness.ToString("F2");
            Material mat;
            if (cache.TryGetValue(key, out mat))
            {
                return mat;
            }
            // W6 integration fix: UnityEngine.Material has NO .metallic /
            // .smoothness properties (Unity 6000.0 docs list only .color
            // among the colour/float shortcuts), so the old lines did not
            // compile — and .color sets _Color, which URP Lit does not
            // use (it reads _BaseColor), so every town/prop colour was
            // silently lost. Use the URP property names, as VehicleBuilder
            // already does.
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            if (shader == null)
            {
                Debug.LogWarning("[WorldMaterials] No URP shader found; material skipped.");
                return null;
            }
            mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            cache.Add(key, mat);
            return mat;
        }

        // 2026-11-29 DAY/NIGHT CYCLE: every emissive material created
        // here is registered (with its base colour) so the cycle can
        // scale all city/road/vehicle glow up at night and down by day
        // with one call. The per-vehicle thruster is NOT here — it uses
        // VehicleBuilder.MatFreshGlow (a fresh material per vehicle,
        // driven every frame by VehicleController) and must never be
        // shared or scaled by the cycle. Aviation beacons opt out
        // (glow=false) — they stay full-bright day and night.
        private static readonly List<Material> glowMaterials = new List<Material>();
        private static readonly List<Color> glowBaseColors = new List<Color>();

        public static Material GetEmissive(Color color, bool glow = true)
        {
            string key = "emissive," + color.r.ToString("F2") + "," + color.g.ToString("F2") + "," + color.b.ToString("F2");
            Material mat;
            if (cache.TryGetValue(key, out mat))
            {
                return mat;
            }
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            if (shader == null)
            {
                Debug.LogWarning("[WorldMaterials] No URP shader found; emissive material skipped.");
                return null;
            }
            mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color);
            cache.Add(key, mat);
            if (glow)
            {
                glowMaterials.Add(mat);
                glowBaseColors.Add(color);
            }
            return mat;
        }

        /// <summary>
        /// 2026-12-05 build 124: registers a material built outside
        /// GetEmissive (the GoF2 station emissive in StationMaterials,
        /// which is texture-based, not colour-based) for the same
        /// day/night glow scaling. Guards against double registration.
        /// </summary>
        public static void RegisterGlow(Material mat, Color baseColor)
        {
            if (mat == null || glowMaterials.Contains(mat))
            {
                return;
            }
            glowMaterials.Add(mat);
            glowBaseColors.Add(baseColor);
        }

        /// <summary>
        /// 2026-11-29 DAY/NIGHT CYCLE: scales the _EmissionColor of
        /// every registered glow material (window belts, neon trim,
        /// lamps, road dashes, vehicle neon) by the given level
        /// (0.45 = dim daylight glass, 1.0 = sunset, ~1.9 = night).
        /// _BaseColor is untouched, so the surfaces still read as
        /// coloured glass by day. Called every frame by DayNightCycle;
        /// materials created after the last call (a vehicle spawned at
        /// night) pick the level up on the next frame.
        /// </summary>
        public static void SetGlowLevel(float level)
        {
            level = Mathf.Max(0f, level);
            for (int i = 0; i < glowMaterials.Count; i++)
            {
                Material mat = glowMaterials[i];
                if (mat == null)
                {
                    continue;
                }
                Color baseColor = glowBaseColors[i];
                mat.SetColor("_EmissionColor",
                    new Color(baseColor.r * level, baseColor.g * level, baseColor.b * level));
            }
        }

        // 2026-11-29 cities rework: shared materials for the image-1
        // glass towers, the image-2 hero tower and the image-3 road.
        // All are cached in the same dictionary, so every town shares
        // one material instance per look (one draw call per material).
        // NOTE on metallic: the runtime world has NO reflection probes,
        // so a high metallic reads almost BLACK (metal reflects the
        // environment, and there is none). Glass/frame/arches therefore
        // use low metallic and get their shine from the sun's specular
        // on a smooth surface instead. Verified in the three.js preview
        // (metallic 0.85+ rendered black).
        // 2026-12-02 (galaxy map, build 21 — Vossk green theme):
        // every named material gains a For(world) variant. The bare
        // getters are the Terran theme (unchanged values);
        // For(Vossk) returns the same recipe in the Vossk greens.
        // The cache keys are colour-based, so both themes coexist
        // and each world's combined meshes keep their own material.
        // The star material is shared and cycle-tinted, so
        // they have no For variant.
        // 2026-12-05 (build #147 — Void homeworld): the Void
        // city wears dark metal + pink glow — the Terran / Vossk
        // values below are byte-identical, only the Void branch
        // is new.
        // 2026-12-05 (build #161 — Void homeworld look, Jesse's
        // reference image): this Void branch is near-black metal +
        // cyan glow now, not pink — pink stays only as the accent
        // (rooftop beacons + SkyStation beacon). See BUILD161_NOTES.md.
        public static Material GlassBlueFor(WorldId world)
        {
            Material factionMat;
            if (TryFactionBuildingMaterial(world, "glass", out factionMat))
            {
                return factionMat;
            }
            // Build #409 (Jesse: Terran buildings on Dune):
            // Dune-system towns are sandstone only.
            if (WorldData.IsDuneWorld(world))
            {
                return Get(new Color(0.76f, 0.62f, 0.42f), 0f, 0.25f); // sandstone
            }
            if (world == WorldId.Void)
            {
                return Get(new Color(0.05f, 0.04f, 0.12f), 0.25f, 0.8f);
            }
            if (IsNewWorld(world))
            {
                return Get(WorldTheme.ThemeColor(new Color(0.16f, 0.32f, 0.52f), world), 0.25f, 0.8f);
            }
            return world == WorldId.Vossk || world == WorldId.Vossk2
                ? Get(new Color(0.14f, 0.40f, 0.28f), 0.25f, 0.8f)
                : Get(new Color(0.16f, 0.32f, 0.52f), 0.25f, 0.8f);
        }

        public static Material GlassBlue
        {
            get { return GlassBlueFor(WorldId.Terran); }
        }

        // 2026-12-05 (build #147 — Void homeworld): the Void
        // city wears dark metal + pink glow — the Terran / Vossk
        // values below are byte-identical, only the Void branch
        // is new.
        // 2026-12-05 (build #161 — Void homeworld look, Jesse's
        // reference image): this Void branch is near-black metal +
        // cyan glow now, not pink — pink stays only as the accent
        // (rooftop beacons + SkyStation beacon). See BUILD161_NOTES.md.
        public static Material GlassBlueLightFor(WorldId world)
        {
            Material factionMat;
            if (TryFactionBuildingMaterial(world, "light", out factionMat))
            {
                return factionMat;
            }
            // Build #409 (Jesse: Terran buildings on Dune):
            // Dune-system towns are sandstone only.
            if (WorldData.IsDuneWorld(world))
            {
                return Get(new Color(0.85f, 0.72f, 0.52f), 0f, 0.25f); // pale sandstone
            }
            if (world == WorldId.Void)
            {
                return Get(new Color(0.09f, 0.06f, 0.17f), 0.25f, 0.8f);
            }
            if (IsNewWorld(world))
            {
                return Get(WorldTheme.ThemeColor(new Color(0.20f, 0.38f, 0.58f), world), 0.25f, 0.8f);
            }
            return world == WorldId.Vossk || world == WorldId.Vossk2
                ? Get(new Color(0.18f, 0.46f, 0.32f), 0.25f, 0.8f)
                : Get(new Color(0.20f, 0.38f, 0.58f), 0.25f, 0.8f);
        }

        public static Material GlassBlueLight
        {
            get { return GlassBlueLightFor(WorldId.Terran); }
        }

        // 2026-12-05 (build #147 — Void homeworld): the Void
        // city wears dark metal + pink glow — the Terran / Vossk
        // values below are byte-identical, only the Void branch
        // is new.
        // 2026-12-05 (build #161 — Void homeworld look, Jesse's
        // reference image): this Void branch is near-black metal +
        // pink glow now — pink stays only as the accent
        // (rooftop beacons + SkyStation beacon). See BUILD161_NOTES.md.
        // 2026-12-06 (build #173): the glow was cyan in #161.
        public static Material WarmWindowFor(WorldId world)
        {
            Material factionMat;
            if (TryFactionBuildingMaterial(world, "window", out factionMat))
            {
                return factionMat;
            }
            // Build #409 (Jesse: Terran buildings on Dune):
            // Dune-system towns are sandstone only.
            if (WorldData.IsDuneWorld(world))
            {
                return GetEmissive(new Color(1.0f, 0.62f, 0.25f)); // amber windows
            }
            if (world == WorldId.Void)
            {
                return GetEmissive(WorldTheme.VoidPinkGlow);
            }
            if (IsNewWorld(world))
            {
                return GetEmissive(WorldTheme.ThemeColor(new Color(1.0f, 0.58f, 0.20f), world));
            }
            return world == WorldId.Vossk || world == WorldId.Vossk2
                ? GetEmissive(new Color(0.65f, 1.0f, 0.30f))
                : GetEmissive(new Color(1.0f, 0.58f, 0.20f));
        }

        public static Material WarmWindow
        {
            get { return WarmWindowFor(WorldId.Terran); }
        }

        // 2026-11-29 cities DETAIL PASS: two more warm window tones so
        // the lit belts are not one flat colour — gold and rose, plus the
        // original amber. Towers pick one per belt by index, and one belt
        // in four stays dark (unlit glass) so the facades read lived-in.
        // 2026-12-05 (build #147 — Void homeworld): the Void
        // city wears dark metal + pink glow — the Terran / Vossk
        // values below are byte-identical, only the Void branch
        // is new.
        // 2026-12-05 (build #161 — Void homeworld look, Jesse's
        // reference image): this Void branch is near-black metal +
        // pink glow now — pink stays only as the accent
        // (rooftop beacons + SkyStation beacon). See BUILD161_NOTES.md.
        // 2026-12-06 (build #173): the glow was cyan in #161.
        public static Material WarmWindowGoldFor(WorldId world)
        {
            Material factionMat;
            if (TryFactionBuildingMaterial(world, "window", out factionMat))
            {
                return factionMat;
            }
            // Build #409 (Jesse: Terran buildings on Dune):
            // Dune-system towns are sandstone only.
            if (WorldData.IsDuneWorld(world))
            {
                return GetEmissive(new Color(1.0f, 0.72f, 0.30f));
            }
            if (world == WorldId.Void)
            {
                return GetEmissive(WorldTheme.VoidPinkDeep);
            }
            if (IsNewWorld(world))
            {
                return GetEmissive(WorldTheme.ThemeColor(new Color(1.0f, 0.72f, 0.30f), world));
            }
            return world == WorldId.Vossk || world == WorldId.Vossk2
                ? GetEmissive(new Color(0.75f, 1.0f, 0.35f))
                : GetEmissive(new Color(1.0f, 0.72f, 0.30f));
        }

        public static Material WarmWindowGold
        {
            get { return WarmWindowGoldFor(WorldId.Terran); }
        }

        // 2026-12-05 (build #147 — Void homeworld): the Void
        // city wears dark metal + pink glow — the Terran / Vossk
        // values below are byte-identical, only the Void branch
        // is new.
        // 2026-12-05 (build #161 — Void homeworld look, Jesse's
        // reference image): this Void branch is near-black metal +
        // pink glow now — pink stays only as the accent
        // (rooftop beacons + SkyStation beacon). See BUILD161_NOTES.md.
        // 2026-12-06 (build #173): the glow was cyan in #161.
        public static Material WarmWindowRoseFor(WorldId world)
        {
            Material factionMat;
            if (TryFactionBuildingMaterial(world, "window", out factionMat))
            {
                return factionMat;
            }
            // Build #409 (Jesse: Terran buildings on Dune):
            // Dune-system towns are sandstone only.
            if (WorldData.IsDuneWorld(world))
            {
                return GetEmissive(new Color(1.0f, 0.50f, 0.28f));
            }
            if (world == WorldId.Void)
            {
                return GetEmissive(WorldTheme.VoidPinkPale);
            }
            if (IsNewWorld(world))
            {
                return GetEmissive(WorldTheme.ThemeColor(new Color(1.0f, 0.45f, 0.30f), world));
            }
            return world == WorldId.Vossk || world == WorldId.Vossk2
                ? GetEmissive(new Color(0.45f, 0.95f, 0.35f))
                : GetEmissive(new Color(1.0f, 0.45f, 0.30f));
        }

        public static Material WarmWindowRose
        {
            get { return WarmWindowRoseFor(WorldId.Terran); }
        }

        // 2026-11-29 cities DETAIL PASS: dark window mullions / frames
        // and antenna poles. Same low-metallic rule as the glass (0.1) —
        // no reflection probes, so nothing here may go high-metallic.
        // 2026-12-05 (build #147 — Void homeworld): the Void
        // city wears dark metal + pink glow — the Terran / Vossk
        // values below are byte-identical, only the Void branch
        // is new.
        // 2026-12-05 (build #161 — Void homeworld look, Jesse's
        // reference image): this Void branch is near-black metal +
        // cyan glow now, not pink — pink stays only as the accent
        // (rooftop beacons + SkyStation beacon). See BUILD161_NOTES.md.
        public static Material MullionDarkFor(WorldId world)
        {
            Material factionMat;
            if (TryFactionBuildingMaterial(world, "mullion", out factionMat))
            {
                return factionMat;
            }
            // Build #409 (Jesse: Terran buildings on Dune):
            // Dune-system towns are sandstone only.
            if (WorldData.IsDuneWorld(world))
            {
                return Get(new Color(0.35f, 0.26f, 0.18f), 0f, 0.3f); // dark timber/stone
            }
            if (world == WorldId.Void)
            {
                return Get(new Color(0.03f, 0.02f, 0.06f), 0.1f, 0.4f);
            }
            if (IsNewWorld(world))
            {
                return Get(WorldTheme.ThemeColor(new Color(0.10f, 0.12f, 0.16f), world), 0.1f, 0.4f);
            }
            return world == WorldId.Vossk || world == WorldId.Vossk2
                ? Get(new Color(0.08f, 0.14f, 0.10f), 0.1f, 0.4f)
                : Get(new Color(0.10f, 0.12f, 0.16f), 0.1f, 0.4f);
        }

        public static Material MullionDark
        {
            get { return MullionDarkFor(WorldId.Terran); }
        }

        // 2026-11-29 cities DETAIL PASS: rooftop beacons (red on the
        // tallest towers) and white beacons / stars (shared material —
        // stars are tiny white emissive boxes high up, one draw call
        // with the white beacons).
        // 2026-11-29 DAY/NIGHT CYCLE: beacons opt out of the glow
        // registry (glow=false) — aviation beacons stay full-bright
        // day and night. Stars no longer share BeaconWhite: they have
        // their own transparent material (StarMaterial) so the cycle
        // can fade them in at night and hide them by day.
        // 2026-12-05 (build #147 — Void homeworld): the Void
        // city wears dark metal + pink glow — the Terran / Vossk
        // values below are byte-identical, only the Void branch
        // is new.
        public static Material BeaconRedFor(WorldId world)
        {
            if (world == WorldId.Void)
            {
                return GetEmissive(WorldTheme.VoidPinkAccent, false);
            }
            if (IsNewWorld(world))
            {
                return GetEmissive(NewWorldAccent(world), false);
            }
            return world == WorldId.Vossk || world == WorldId.Vossk2
                ? GetEmissive(WorldTheme.VosskGreenAccent, false)
                : GetEmissive(new Color(1.0f, 0.12f, 0.08f), false);
        }

        public static Material BeaconRed
        {
            get { return BeaconRedFor(WorldId.Terran); }
        }

        public static Material BeaconWhiteFor(WorldId world)
        {
            // White is neutral — the same material in both worlds.
            return GetEmissive(new Color(1.0f, 0.95f, 0.85f), false);
        }

        public static Material BeaconWhite
        {
            get { return BeaconWhiteFor(WorldId.Terran); }
        }

        // 2026-11-29 DAY/NIGHT CYCLE: the stars, as a named
        // material so the cycle can fade them. Stars start
        // fully transparent (alpha 0) and fade in at night.
        // (Build #396, Jesse 2026-12-17: all clouds removed
        // from all planets to avoid flickering — the three
        // sunset cloud materials are gone with the meshes.)
        public static Material StarMaterial
        {
            get { return GetTransparentUnlit(new Color(1.0f, 1.0f, 1.0f, 0.0f)); }
        }

        // 2026-12-05 (build #147 — Void homeworld): the Void
        // city wears dark metal + pink glow — the Terran / Vossk
        // values below are byte-identical, only the Void branch
        // is new.
        // 2026-12-05 (build #161 — Void homeworld look, Jesse's
        // reference image): this Void branch is near-black metal +
        // cyan glow now, not pink — pink stays only as the accent
        // (rooftop beacons + SkyStation beacon). See BUILD161_NOTES.md.
        public static Material FrameWhiteFor(WorldId world)
        {
            Material factionMat;
            if (TryFactionBuildingMaterial(world, "frame", out factionMat))
            {
                return factionMat;
            }
            // Build #409 (Jesse: Terran buildings on Dune):
            // Dune-system towns are sandstone only.
            if (WorldData.IsDuneWorld(world))
            {
                return Get(new Color(0.88f, 0.78f, 0.60f), 0f, 0.3f); // sandstone trim
            }
            if (world == WorldId.Void)
            {
                return Get(new Color(0.10f, 0.09f, 0.14f), 0.15f, 0.55f);
            }
            return world == WorldId.Vossk || world == WorldId.Vossk2
                ? Get(new Color(0.72f, 0.85f, 0.75f), 0.15f, 0.55f)
                : Get(new Color(0.80f, 0.83f, 0.87f), 0.15f, 0.55f);
        }

        public static Material FrameWhite
        {
            get { return FrameWhiteFor(WorldId.Terran); }
        }

        // 2026-12-05 (build #147 — Void homeworld): the Void
        // city wears dark metal + pink glow — the Terran / Vossk
        // values below are byte-identical, only the Void branch
        // is new.
        // 2026-12-05 (build #161 — Void homeworld look, Jesse's
        // reference image): this Void branch is near-black metal +
        // cyan glow now, not pink — pink stays only as the accent
        // (rooftop beacons + SkyStation beacon). See BUILD161_NOTES.md.
        public static Material ArchSilverFor(WorldId world)
        {
            Material factionMat;
            if (TryFactionBuildingMaterial(world, "frame", out factionMat))
            {
                return factionMat;
            }
            // Build #409 (Jesse: Terran buildings on Dune):
            // Dune-system towns are sandstone only.
            if (WorldData.IsDuneWorld(world))
            {
                return Get(new Color(0.80f, 0.68f, 0.48f), 0f, 0.3f);
            }
            if (world == WorldId.Void)
            {
                return Get(new Color(0.12f, 0.10f, 0.16f), 0.35f, 0.7f);
            }
            return world == WorldId.Vossk || world == WorldId.Vossk2
                ? Get(new Color(0.75f, 0.88f, 0.78f), 0.35f, 0.7f)
                : Get(new Color(0.85f, 0.88f, 0.92f), 0.35f, 0.7f);
        }

        public static Material ArchSilver
        {
            get { return ArchSilverFor(WorldId.Terran); }
        }

        // 2026-12-05 (build #147 — Void homeworld): the Void
        // city wears dark metal + pink glow — the Terran / Vossk
        // values below are byte-identical, only the Void branch
        // is new.
        // 2026-12-05 (build #161 — Void homeworld look, Jesse's
        // reference image): this Void branch is near-black metal +
        // pink glow now — pink stays only as the accent
        // (rooftop beacons + SkyStation beacon). See BUILD161_NOTES.md.
        // 2026-12-06 (build #173): the glow was cyan in #161.
        public static Material NeonBlueFor(WorldId world)
        {
            Material factionMat;
            if (TryFactionBuildingMaterial(world, "neon", out factionMat))
            {
                return factionMat;
            }
            // Build #409 (Jesse: Terran buildings on Dune):
            // Dune-system towns are sandstone only.
            if (WorldData.IsDuneWorld(world))
            {
                return GetEmissive(new Color(1.0f, 0.62f, 0.25f)); // amber, no blue neon
            }
            if (world == WorldId.Void)
            {
                return GetEmissive(WorldTheme.VoidPinkGlow);
            }
            if (IsNewWorld(world))
            {
                return GetEmissive(NewWorldAccent(world));
            }
            return world == WorldId.Vossk || world == WorldId.Vossk2
                ? GetEmissive(WorldTheme.VosskGreenAccent)
                : GetEmissive(new Color(0.12f, 0.55f, 1.0f));
        }

        public static Material NeonBlue
        {
            get { return NeonBlueFor(WorldId.Terran); }
        }

        // 2026-12-05 (build #147 — Void homeworld): the Void
        // city wears dark metal + pink glow — the Terran / Vossk
        // values below are byte-identical, only the Void branch
        // is new.
        // 2026-12-05 (build #161 — Void homeworld look, Jesse's
        // reference image): this Void branch is near-black metal +
        // pink glow now — pink stays only as the accent
        // (rooftop beacons + SkyStation beacon). See BUILD161_NOTES.md.
        // 2026-12-06 (build #173): the dash was cyan in #161.
        public static Material DashWhiteFor(WorldId world)
        {
            if (world == WorldId.Void)
            {
                return GetEmissive(new Color(1.00f, 0.35f, 0.78f));
            }
            if (IsNewWorld(world))
            {
                return GetEmissive(WorldTheme.ThemeColor(new Color(0.55f, 0.80f, 1.0f), world));
            }
            return world == WorldId.Vossk || world == WorldId.Vossk2
                ? GetEmissive(new Color(0.45f, 0.95f, 0.55f))
                : GetEmissive(new Color(0.55f, 0.80f, 1.0f));
        }

        public static Material DashWhite
        {
            get { return DashWhiteFor(WorldId.Terran); }
        }

        // 2026-12-05 (build #147 — Void homeworld): the Void
        // city wears dark metal + pink glow — the Terran / Vossk
        // values below are byte-identical, only the Void branch
        // is new.
        // 2026-12-05 (build #161 — Void homeworld look, Jesse's
        // reference image): this Void branch is near-black metal +
        // cyan glow now, not pink — pink stays only as the accent
        // (rooftop beacons + SkyStation beacon). See BUILD161_NOTES.md.
        public static Material TerraceGreenFor(WorldId world)
        {
            Material factionMat;
            if (TryFactionBuildingMaterial(world, "terrace", out factionMat))
            {
                return factionMat;
            }
            // Build #409 (Jesse: Terran buildings on Dune):
            // Dune-system towns are sandstone only.
            if (WorldData.IsDuneWorld(world))
            {
                return Get(new Color(0.55f, 0.52f, 0.30f), 0f, 0.4f); // dry scrub
            }
            if (world == WorldId.Void)
            {
                return Get(new Color(0.05f, 0.04f, 0.10f), 0f, 0.6f);
            }
            if (IsNewWorld(world))
            {
                return Get(WorldTheme.ThemeColor(new Color(0.14f, 0.42f, 0.18f), world), 0f, 0.6f);
            }
            return world == WorldId.Vossk || world == WorldId.Vossk2
                ? Get(WorldTheme.VosskGreenMid, 0f, 0.6f)
                : Get(new Color(0.14f, 0.42f, 0.18f), 0f, 0.6f);
        }

        public static Material TerraceGreen
        {
            get { return TerraceGreenFor(WorldId.Terran); }
        }

        // 2026-11-30 model replacement: materials for the real building
        // models. Brick is the Apartment Block's facade (GLB factor
        // 0.462/0.130/0.068 linear -> sRGB); trunk is the Park Tree's
        // trunk (0.195/0.084/0.037 linear -> sRGB). Flat colours like
        // the rest of the city — no textures.
        // 2026-12-05 (build #147 — Void homeworld): the Void
        // city wears dark metal + pink glow — the Terran / Vossk
        // values below are byte-identical, only the Void branch
        // is new.
        // 2026-12-05 (build #161 — Void homeworld look, Jesse's
        // reference image): this Void branch is near-black metal +
        // cyan glow now, not pink — pink stays only as the accent
        // (rooftop beacons + SkyStation beacon). See BUILD161_NOTES.md.
        public static Material TowerBrickFor(WorldId world)
        {
            Material factionMat;
            if (TryFactionBuildingMaterial(world, "brick", out factionMat))
            {
                return factionMat;
            }
            // Build #409 (Jesse: Terran buildings on Dune):
            // Dune-system towns are sandstone only.
            if (WorldData.IsDuneWorld(world))
            {
                return Get(new Color(0.68f, 0.52f, 0.36f), 0f, 0.3f); // sandstone block
            }
            if (world == WorldId.Void)
            {
                return Get(new Color(0.10f, 0.07f, 0.13f), 0f, 0.6f);
            }
            if (IsNewWorld(world))
            {
                return Get(WorldTheme.ThemeColor(new Color(0.71f, 0.40f, 0.29f), world), 0f, 0.6f);
            }
            return world == WorldId.Vossk || world == WorldId.Vossk2
                ? Get(new Color(0.42f, 0.52f, 0.36f), 0f, 0.6f)
                : Get(new Color(0.71f, 0.40f, 0.29f), 0f, 0.6f);
        }

        public static Material TowerBrick
        {
            get { return TowerBrickFor(WorldId.Terran); }
        }

        // 2026-12-05 (build #147 — Void homeworld): the Void
        // city wears dark metal + pink glow — the Terran / Vossk
        // values below are byte-identical, only the Void branch
        // is new.
        // 2026-12-05 (build #161 — Void homeworld look, Jesse's
        // reference image): this Void branch is near-black metal +
        // cyan glow now, not pink — pink stays only as the accent
        // (rooftop beacons + SkyStation beacon). See BUILD161_NOTES.md.
        public static Material TowerTreeTrunkFor(WorldId world)
        {
            Material factionMat;
            if (TryFactionBuildingMaterial(world, "mullion", out factionMat))
            {
                return factionMat;
            }
            // Build #409 (Jesse: Terran buildings on Dune):
            // Dune-system towns are sandstone only.
            if (WorldData.IsDuneWorld(world))
            {
                return Get(new Color(0.45f, 0.34f, 0.22f), 0f, 0.3f);
            }
            if (world == WorldId.Void)
            {
                return Get(new Color(0.06f, 0.05f, 0.08f), 0f, 0.6f);
            }
            if (IsNewWorld(world))
            {
                return Get(WorldTheme.ThemeColor(new Color(0.48f, 0.32f, 0.21f), world), 0f, 0.6f);
            }
            return world == WorldId.Vossk || world == WorldId.Vossk2
                ? Get(new Color(0.38f, 0.42f, 0.22f), 0f, 0.6f)
                : Get(new Color(0.48f, 0.32f, 0.21f), 0f, 0.6f);
        }

        public static Material TowerTreeTrunk
        {
            get { return TowerTreeTrunkFor(WorldId.Terran); }
        }

        // 2026-11-30 model replacement: the Poly Skyscraper's textured
        // material — its window grids live in the staged albedo PNG
        // (URP Lit _BaseMap, like the vehicles). Lazy-loaded once and
        // shared by every Poly tower; falls back to GlassBlue if the
        // texture or the shader is missing, so the city still builds.
        private static Material polyTowerMaterial;
        private static Material polyTowerMaterialVossk;
        // 2026-12-05 (build #147 — Void homeworld): the Void tint
        // (same texture, pink-multiplied base colour, like Vossk's
        // green tint above — no second texture needed).
        private static Material polyTowerMaterialVoid;
        // 2026-12-08 (build #257): one tinted copy per new world
        // (blue / yellow / red multiply, same recipe as Vossk/Void).
        private static Material polyTowerMaterialNivelian;
        private static Material polyTowerMaterialMidorian;
        private static Material polyTowerMaterialPirate;
        // 2026-12-08 (build #260): one tinted copy per new world
        // (teal / grey / violet / orange / gold / lime / magenta
        // multiply, same recipe).
        private static Material polyTowerMaterialOctopod;
        private static Material polyTowerMaterialGrey;
        private static Material polyTowerMaterialBobolian;
        private static Material polyTowerMaterialCeti;
        private static Material polyTowerMaterialLeonid;
        private static Material polyTowerMaterialOccular;
        private static Material polyTowerMaterialOldOnes;
        private static Material polyTowerMaterialKaamo;
        // 2026-12-12 (build #377 — Sol planet worlds): one tinted copy per planet.
        private static Material polyTowerMaterialMercury;
        private static Material polyTowerMaterialVenus;
        private static Material polyTowerMaterialJupiter;
        private static Material polyTowerMaterialSaturn;
        private static Material polyTowerMaterialUranus;
        private static Material polyTowerMaterialNeptune;
        private static Material polyTowerMaterialPluto;
        // 2026-12-15 (build #390 — Dune system): one tinted copy
        // per Dune planet, cached lazily (accent multiply, same
        // recipe as the Sol tints below).
        private static readonly Material[] polyTowerMaterialsDune =
            new Material[WorldData.GenericWorldCount];
        public static Material PolyTowerFor(WorldId world)
        {
            if (WorldData.IsDuneWorld(world))
            {
                return Get(new Color(0.76f, 0.62f, 0.42f), 0f, 0.25f);
            }
            if (WorldData.IsGenericPlanetWorld(world))
            {
                int duneIndex = WorldData.GenericIndex(world);
                if (polyTowerMaterialsDune[duneIndex] != null)
                {
                    return polyTowerMaterialsDune[duneIndex];
                }
                Material duneBase = PolyTower;
                if (duneBase == null)
                {
                    return GlassBlueFor(world);
                }
                Material duneTinted = new Material(duneBase.shader);
                duneTinted.CopyPropertiesFromMaterial(duneBase);
                // Pale accent multiply (white-lerped, like the
                // Sol tints) so the window texture stays readable.
                duneTinted.SetColor("_BaseColor",
                    Color.Lerp(Color.white, DuneData.AccentFor(world), 0.45f));
                polyTowerMaterialsDune[duneIndex] = duneTinted;
                return duneTinted;
            }
            if (world == WorldId.Void)
            {
                if (polyTowerMaterialVoid != null)
                {
                    return polyTowerMaterialVoid;
                }
                Material baseMat = PolyTower;
                if (baseMat == null)
                {
                    return GlassBlueFor(world);
                }
                polyTowerMaterialVoid = new Material(baseMat.shader);
                polyTowerMaterialVoid.CopyPropertiesFromMaterial(baseMat);
                // 2026-12-06 (build #173): pink tint — was cyan
                // (0.55, 0.85, 1.0) in #161; same saturation/value,
                // hue-matched to the 320 deg pink.
                polyTowerMaterialVoid.SetColor("_BaseColor", new Color(1.00f, 0.55f, 0.85f));
                return polyTowerMaterialVoid;
            }
            if (world == WorldId.Vossk || world == WorldId.Vossk2)
            {
                if (polyTowerMaterialVossk != null)
                {
                    return polyTowerMaterialVossk;
                }
                Material baseMat = PolyTower;
                if (baseMat == null)
                {
                    return GlassBlueFor(world);
                }
                // Same texture, green-tinted base colour (a material
                // colour multiply — no second texture needed).
                polyTowerMaterialVossk = new Material(baseMat.shader);
                polyTowerMaterialVossk.CopyPropertiesFromMaterial(baseMat);
                polyTowerMaterialVossk.SetColor("_BaseColor", new Color(0.7f, 1.0f, 0.7f));
                return polyTowerMaterialVossk;
            }
            if (IsNewWorld(world))
            {
                Material tinted = world == WorldId.Nivelian || world == WorldId.Nivelian2 ? polyTowerMaterialNivelian
                    : world == WorldId.Midorian || world == WorldId.Midorian2 ? polyTowerMaterialMidorian
                    : world == WorldId.Octopod ? polyTowerMaterialOctopod
                    : world == WorldId.Grey ? polyTowerMaterialGrey
                    : world == WorldId.Bobolian ? polyTowerMaterialBobolian
                    : world == WorldId.Ceti ? polyTowerMaterialCeti
                    : world == WorldId.Leonid ? polyTowerMaterialLeonid
                    : world == WorldId.Occular ? polyTowerMaterialOccular
                    : world == WorldId.OldOnes ? polyTowerMaterialOldOnes
                    : world == WorldId.Kaamo ? polyTowerMaterialKaamo
                    : world == WorldId.Mercury ? polyTowerMaterialMercury
                    : world == WorldId.Venus ? polyTowerMaterialVenus
                    : world == WorldId.Jupiter ? polyTowerMaterialJupiter
                    : world == WorldId.Saturn ? polyTowerMaterialSaturn
                    : world == WorldId.Uranus ? polyTowerMaterialUranus
                    : world == WorldId.Neptune ? polyTowerMaterialNeptune
                    : world == WorldId.Pluto ? polyTowerMaterialPluto : polyTowerMaterialPirate;
                if (tinted != null)
                {
                    return tinted;
                }
                Material baseMat = PolyTower;
                if (baseMat == null)
                {
                    return GlassBlueFor(world);
                }
                // Same texture, world-tinted base colour (a material
                // colour multiply — no second texture needed).
                tinted = new Material(baseMat.shader);
                tinted.CopyPropertiesFromMaterial(baseMat);
                tinted.SetColor("_BaseColor", world == WorldId.Nivelian || world == WorldId.Nivelian2 ? new Color(0.7f, 0.85f, 1.0f)
                    : world == WorldId.Midorian || world == WorldId.Midorian2 ? new Color(1.0f, 0.95f, 0.7f)
                    : world == WorldId.Octopod ? new Color(0.7f, 0.95f, 1.0f)
                    : world == WorldId.Grey ? new Color(0.85f, 0.85f, 0.85f)
                    : world == WorldId.Bobolian ? new Color(0.85f, 0.75f, 1.0f)
                    : world == WorldId.Ceti ? new Color(1.0f, 0.85f, 0.7f)
                    : world == WorldId.Leonid ? new Color(1.0f, 0.9f, 0.65f)
                    : world == WorldId.Occular ? new Color(0.85f, 1.0f, 0.7f)
                    : world == WorldId.OldOnes ? new Color(1.0f, 0.75f, 1.0f)
                    : world == WorldId.Kaamo ? new Color(0.85f, 0.10f, 0.14f)
                    : world == WorldId.Mercury ? new Color(0.85f, 0.80f, 0.75f)
                    : world == WorldId.Venus ? new Color(1.00f, 0.92f, 0.75f)
                    : world == WorldId.Jupiter ? new Color(1.00f, 0.85f, 0.70f)
                    : world == WorldId.Saturn ? new Color(1.00f, 0.93f, 0.80f)
                    : world == WorldId.Uranus ? new Color(0.75f, 0.97f, 1.00f)
                    : world == WorldId.Neptune ? new Color(0.70f, 0.80f, 1.00f)
                    : world == WorldId.Pluto ? new Color(0.90f, 0.93f, 0.97f) : new Color(1.0f, 0.7f, 0.7f));
                if (world == WorldId.Nivelian || world == WorldId.Nivelian2) polyTowerMaterialNivelian = tinted;
                else if (world == WorldId.Midorian || world == WorldId.Midorian2) polyTowerMaterialMidorian = tinted;
                else if (world == WorldId.Octopod) polyTowerMaterialOctopod = tinted;
                else if (world == WorldId.Grey) polyTowerMaterialGrey = tinted;
                else if (world == WorldId.Bobolian) polyTowerMaterialBobolian = tinted;
                else if (world == WorldId.Ceti) polyTowerMaterialCeti = tinted;
                else if (world == WorldId.Leonid) polyTowerMaterialLeonid = tinted;
                else if (world == WorldId.Occular) polyTowerMaterialOccular = tinted;
                else if (world == WorldId.OldOnes) polyTowerMaterialOldOnes = tinted;
                else if (world == WorldId.Kaamo) polyTowerMaterialKaamo = tinted;
                else if (world == WorldId.Mercury) polyTowerMaterialMercury = tinted;
                else if (world == WorldId.Venus) polyTowerMaterialVenus = tinted;
                else if (world == WorldId.Jupiter) polyTowerMaterialJupiter = tinted;
                else if (world == WorldId.Saturn) polyTowerMaterialSaturn = tinted;
                else if (world == WorldId.Uranus) polyTowerMaterialUranus = tinted;
                else if (world == WorldId.Neptune) polyTowerMaterialNeptune = tinted;
                else if (world == WorldId.Pluto) polyTowerMaterialPluto = tinted;
                else polyTowerMaterialPirate = tinted;
                return tinted;
            }
            return PolyTower;
        }

        public static Material PolyTower
        {
            get
            {
                if (polyTowerMaterial != null)
                {
                    return polyTowerMaterial;
                }
                Texture2D albedo = Resources.Load<Texture2D>("Buildings/PolySkyscraper/PolySkyscraper_tex0");
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    shader = Shader.Find("Universal Render Pipeline/Unlit");
                }
                if (shader == null)
                {
                    Debug.LogWarning("[WorldMaterials] No URP shader found; Poly tower falls back to glass.");
                    return GlassBlue;
                }
                polyTowerMaterial = new Material(shader);
                polyTowerMaterial.SetColor("_BaseColor", Color.white);
                if (albedo != null)
                {
                    polyTowerMaterial.SetTexture("_BaseMap", albedo);
                }
                else
                {
                    Debug.LogWarning("[WorldMaterials] PolySkyscraper texture not found at Resources/Buildings/PolySkyscraper/PolySkyscraper_tex0 — towers will be white.");
                }
                polyTowerMaterial.SetFloat("_Metallic", 0f);
                polyTowerMaterial.SetFloat("_Smoothness", 0.5f);
                return polyTowerMaterial;
            }
        }

        // 2026-12-13 (v373 piece A — Jesse: Terran tall buildings
        // become his Terran_skycraper_3 GLB, small buildings his
        // Terran_small_building_2 GLB; author Jesse per the credits
        // rule for GLBs he supplies with no author). Textured
        // materials like PolyTower above: URP Lit _BaseMap from the
        // staged albedo PNG, lazy-loaded once, shared by every
        // instance. Terran only — no tinted copies for other
        // worlds, which keep the Apartment / Office / Poly models
        // (Void keeps its tapered-box infill, Vossk its station).
        private static Material terranSkyscraperMaterial;
        private static Material terranSmallBuildingMaterial;

        public static Material TerranSkyscraper
        {
            get
            {
                if (terranSkyscraperMaterial == null)
                {
                    terranSkyscraperMaterial = TexturedBuildingMaterial(
                        "Buildings/TerranSkyscraper/TerranSkyscraper_tex0", "TerranSkyscraper");
                }
                return terranSkyscraperMaterial;
            }
        }

        public static Material TerranSmallBuilding
        {
            get
            {
                if (terranSmallBuildingMaterial == null)
                {
                    terranSmallBuildingMaterial = TexturedBuildingMaterial(
                        "Buildings/TerranSmallBuilding/TerranSmallBuilding_tex0", "TerranSmallBuilding");
                }
                return terranSmallBuildingMaterial;
            }
        }

        private static Material TexturedBuildingMaterial(string texturePath, string label)
        {
            Texture2D albedo = Resources.Load<Texture2D>(texturePath);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            if (shader == null)
            {
                Debug.LogWarning("[WorldMaterials] No URP shader found; " + label + " falls back to glass.");
                return GlassBlue;
            }
            Material mat = new Material(shader);
            // Build #382 (Jesse: new Terran buildings not
            // visible, colliders live): render both faces —
            // decimated AI-model shells are open/irregular, so
            // backface culling can erase whole buildings from
            // some angles (same fix as Vossk station, #380) —
            // and lift the very dark albedo so the buildings
            // read against bright desert.
            // Build #383 (STILL invisible on phone in v374):
            // the staged textures average only ~40/255 and the
            // project is Gamma colour space, so even the 1.45x
            // lift rendered near-black under Lit — and if the
            // imported normals are zero/inward the diffuse term
            // vanishes entirely. The albedo now also feeds the
            // emission slot (same map, 0.9x; _EMISSION is in
            // the ShaderVariantCollection via GetEmissive), so
            // the buildings are visible regardless of sun,
            // ambient or normal direction, while Lit diffuse
            // (1.9x) still shades them. Opaque state is pinned
            // explicitly so no shader default can make them
            // transparent or alpha-clipped away.
            // Build #386 (Jesse: buildings should use their
            // ORIGINAL textures): bind the original 2048 GLB
            // atlas as _BaseMap + _EmissionMap (0.9x, visibility
            // under Gamma/dark albedo as #383), base colour lift
            // 1.9x. Geometry now carries it: ring LOD 20k tris
            // UV-seam-preserving collapse, infill 3k tris
            // GPU-instanced (see CreateTerranInstanced).
            if (albedo != null)
            {
                albedo.anisoLevel = 8;
                albedo.mipMapBias = -0.5f;
                mat.SetTexture("_BaseMap", albedo);
                if (mat.HasProperty("_EmissionMap"))
                {
                    mat.SetTexture("_EmissionMap", albedo);
                }
            }
            else
            {
                Debug.LogWarning("[WorldMaterials] " + label + " original texture missing at " + texturePath);
            }
            mat.SetColor("_BaseColor", new Color(1.9f, 1.9f, 1.9f, 1f));
            mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            mat.SetFloat("_CullMode", 0f);
            if (mat.HasProperty("_Surface")) { mat.SetFloat("_Surface", 0f); }
            if (mat.HasProperty("_AlphaClip")) { mat.SetFloat("_AlphaClip", 0f); }
            if (mat.HasProperty("_ZWrite")) { mat.SetFloat("_ZWrite", 1f); }
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(0.9f, 0.9f, 0.9f, 1f));
            }
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.1f); // GLB roughnessFactor 0.904
            // Build #392 (Jesse: invisible buildings on Eden
            // Prime — ship manoeuvring around empty desert):
            // the infill draws are GPU-instanced
            // (TerranInfillRenderer / DrawMeshInstanced), but
            // this material never enabled instancing and the
            // player build carried no INSTANCING_ON variant
            // of URP Lit (the ShaderVariantCollection listed
            // none; Lit is not Always Included; instancing
            // stripping was StripUnused), so on device every
            // instanced infill building rendered nothing
            // while its tapered-box collider stayed live.
            // Ring/hero combined meshes share this material
            // non-instanced, which is why towns drew and the
            // infill desert did not. Flag here + INSTANCING_ON
            // variants in GroundfireVariants.shadervariants +
            // GraphicsSettings instancing stripping KeepAll.
            mat.enableInstancing = true;
            return mat;
        }

        // 2026-12-05 (build #147 — Void homeworld): the Void
        // city wears dark metal + pink glow — the Terran / Vossk
        // values below are byte-identical, only the Void branch
        // is new.
        public static Material RoadAsphaltFor(WorldId world)
        {
            if (world == WorldId.Void)
            {
                return Get(new Color(0.05f, 0.03f, 0.07f), 0.3f, 0.95f);
            }
            return world == WorldId.Vossk || world == WorldId.Vossk2
                ? Get(new Color(0.04f, 0.07f, 0.05f), 0.3f, 0.95f)
                : Get(new Color(0.05f, 0.05f, 0.07f), 0.3f, 0.95f);
        }

        public static Material RoadAsphalt
        {
            get { return RoadAsphaltFor(WorldId.Terran); }
        }

        // Transparent URP Unlit, normal alpha blend (same recipe as
        // VehicleWeapon.CreateUnlitMaterial non-additive): used for
        // the stars and sky-station beams.
        // _SURFACE_TYPE_TRANSPARENT + FOG_LINEAR variants are in
        // the SVC (Unlit forward pass). (Build #396: the cloud
        // render-queue offset went with the clouds.)
        public static Material GetTransparentUnlit(Color color)
        {
            string key = "transparent," + color.r.ToString("F2") + ","
                + color.g.ToString("F2")
                + "," + color.b.ToString("F2") + "," + color.a.ToString("F2");
            Material mat;
            if (cache.TryGetValue(key, out mat))
            {
                return mat;
            }
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }
            if (shader == null)
            {
                Debug.LogWarning("[WorldMaterials] No URP shader found; transparent material skipped.");
                return null;
            }
            mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetFloat("_Cull", 2f); // CullMode.Back
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            cache.Add(key, mat);
            return mat;
        }
    }

    internal static class PropMeshUtil
    {
        private static Mesh cubeMesh;
        private static Mesh sphereMesh;
        private static Mesh cylinderMesh;
        private static Mesh coneMesh;

        public static Mesh Cube
        {
            get
            {
                if (cubeMesh == null)
                {
                    cubeMesh = PrimitiveMesh(PrimitiveType.Cube);
                }
                return cubeMesh;
            }
        }

        public static Mesh Sphere
        {
            get
            {
                if (sphereMesh == null)
                {
                    sphereMesh = PrimitiveMesh(PrimitiveType.Sphere);
                }
                return sphereMesh;
            }
        }

        public static Mesh Cylinder
        {
            get
            {
                if (cylinderMesh == null)
                {
                    cylinderMesh = PrimitiveMesh(PrimitiveType.Cylinder);
                }
                return cylinderMesh;
            }
        }

        // Unit cone: base radius 1 at y = 0, apex at y = 1, 10 segments.
        public static Mesh Cone
        {
            get
            {
                if (coneMesh == null)
                {
                    coneMesh = BuildConeMesh(10);
                }
                return coneMesh;
            }
        }

        // Unit tapered box (2026-11-29 cities rework): a 1x1x1 box centred
        // at the origin whose top ring is pulled in to `taper` of the base,
        // so towers slope inward like the glass towers in the reference.
        // Built by cloning the unit cube and moving its top verts, so the
        // cube's correct winding and per-face split verts are kept (flat
        // face normals after RecalculateNormals). The existing building
        // matrix math (centre at y + h/2, scale (w, h, d)) works unchanged.
        //
        // 2026-11-29 cities DETAIL PASS: taper is now a parameter —
        // three variants are cached (0.62 / 0.72 / 0.82) and towers pick
        // one by index, so the skyline reads less uniform. The face slope
        // per unit local height is (1 - taper) / 2; trim helpers take the
        // taper and compute their lean from it (atan of the slope).
        private static readonly Dictionary<float, Mesh> taperedBoxMeshes = new Dictionary<float, Mesh>();

        // A property and a method cannot share a name in C#, so the
        // parameterized accessor is TaperedBoxFor; the TaperedBox
        // property below is the 0.72 default used by the hero tower.
        public static Mesh TaperedBoxFor(float taper)
        {
            float key = Mathf.Round(taper * 100f) / 100f;
            Mesh mesh;
            if (taperedBoxMeshes.TryGetValue(key, out mesh))
            {
                return mesh;
            }
            Mesh cube = Cube;
            mesh = Object.Instantiate(cube);
            mesh.name = "TaperedBox" + key.ToString("F2");
            Vector3[] verts = mesh.vertices;
            for (int i = 0; i < verts.Length; i++)
            {
                if (verts[i].y > 0f)
                {
                    verts[i].x *= key;
                    verts[i].z *= key;
                }
            }
            mesh.vertices = verts;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            taperedBoxMeshes.Add(key, mesh);
            return mesh;
        }

        public static Mesh TaperedBox
        {
            get { return TaperedBoxFor(0.72f); }
        }

        private static Mesh PrimitiveMesh(PrimitiveType type)
        {
            GameObject temp = GameObject.CreatePrimitive(type);
            Mesh mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(temp);
            return mesh;
        }

        private static Mesh BuildConeMesh(int segments)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            verts.Add(new Vector3(0f, 1f, 0f));
            verts.Add(new Vector3(0f, 0f, 0f));
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                verts.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
            }
            for (int i = 0; i < segments; i++)
            {
                int ringA = 2 + i;
                int ringB = 2 + (i + 1) % segments;
                // Side triangles, both windings: guarantees the cone is
                // visible from outside regardless of winding convention.
                tris.Add(0);
                tris.Add(ringA);
                tris.Add(ringB);
                tris.Add(0);
                tris.Add(ringB);
                tris.Add(ringA);
                // Base triangles, both windings.
                tris.Add(1);
                tris.Add(ringB);
                tris.Add(ringA);
                tris.Add(1);
                tris.Add(ringA);
                tris.Add(ringB);
            }
            Mesh mesh = new Mesh();
            mesh.name = "Cone";
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Combines many transformed copies of one source mesh into one mesh.
        // 2026-12-04 (build 109 — Vossk Roads ArgumentException):
        // Mesh.CombineMeshes throws ArgumentException ("The number of
        // vertices in the combined mesh (N) exceeds the maximum
        // supported vertex count (65535) of the UInt16 index format")
        // when the combined mesh tops 65,535 vertices. The road
        // planter bushes combine 275 Unity spheres x 515 verts =
        // 141,625, so the Vossk Roads step died there — and the same
        // throw was silently swallowed by Unity in RoadBuilder.Awake
        // for Terran (Awake exceptions are logged, not fatal), which
        // is why Terran "works" but has no planters. Unity's own
        // message prescribes the fix: use the UInt32 index format.
        // Set it whenever the true total tops the UInt16 limit, so
        // every caller (roads, props, towns, ocean, mine) is covered.
        public static Mesh Combine(List<Matrix4x4> matrices, Mesh source)
        {
            CombineInstance[] instances = new CombineInstance[matrices.Count];
            for (int i = 0; i < matrices.Count; i++)
            {
                instances[i].mesh = source;
                instances[i].transform = matrices[i];
            }
            Mesh mesh = new Mesh();
            if (source != null && (long)matrices.Count * source.vertexCount > 65535)
            {
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            }
            mesh.CombineMeshes(instances, true, true);
            mesh.RecalculateBounds();
            return mesh;
        }

        // Box spanning p0..p1, cross-section (width x thickness). Local X
        // runs along the chord, local Y is perpendicular to the chord and
        // roughly vertical, local Z is the remaining axis (radial for a
        // helix rib or an arch segment). Used by the hero-tower ribs and
        // the road arches (2026-11-29 cities rework).
        public static Matrix4x4 BeamMatrix(Vector3 p0, Vector3 p1, float width, float thickness)
        {
            Vector3 chord = p1 - p0;
            float len = chord.magnitude;
            if (len < 0.001f)
            {
                return Matrix4x4.identity;
            }
            Vector3 x = chord / len;
            Vector3 z = Vector3.Cross(x, Vector3.up);
            if (z.sqrMagnitude < 0.0001f)
            {
                z = Vector3.right;
            }
            z.Normalize();
            Vector3 y = Vector3.Cross(z, x);
            Matrix4x4 m = new Matrix4x4();
            m.SetColumn(0, x * len);
            m.SetColumn(1, y * width);
            m.SetColumn(2, z * thickness);
            m.SetColumn(3, (p0 + p1) * 0.5f);
            return m;
        }

        // Creates a GameObject holding a combined mesh, optionally collidable.
        public static GameObject CreateCombined(string name, Transform parent, Mesh source,
            List<Matrix4x4> matrices, Material material, bool withCollider)
        {
            if (matrices.Count == 0)
            {
                return null;
            }
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Mesh mesh = Combine(matrices, source);
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (withCollider)
            {
                MeshCollider collider = go.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
            }
            return go;
        }

        // 2026-12-13 (v373 piece A): combined mesh split into
        // spatial chunks (chunkSize metres in X/Z) so frustum
        // culling can drop most of a city-wide combined mesh.
        // The Terran infill models are 150 tris x ~23k instances
        // (~3.5M tris if drawn whole); chunked at 750 m only the
        // chunks in view draw. Same matrices, same material, no
        // colliders (the infill collider is the tapered-box mesh
        // below, exactly the old collision shape).
        public static void CreateCombinedChunked(string name, Transform parent, Mesh source,
            List<Matrix4x4> matrices, Material material, float chunkSize)
        {
            if (matrices.Count == 0)
            {
                return;
            }
            Dictionary<long, List<Matrix4x4>> chunks = new Dictionary<long, List<Matrix4x4>>();
            for (int i = 0; i < matrices.Count; i++)
            {
                Matrix4x4 m = matrices[i];
                int cx = Mathf.FloorToInt(m.m03 / chunkSize);
                int cz = Mathf.FloorToInt(m.m23 / chunkSize);
                long key = ((long)cx << 32) | (uint)cz;
                List<Matrix4x4> list;
                if (!chunks.TryGetValue(key, out list))
                {
                    list = new List<Matrix4x4>();
                    chunks.Add(key, list);
                }
                list.Add(m);
            }
            foreach (KeyValuePair<long, List<Matrix4x4>> chunk in chunks)
            {
                int cx = (int)(chunk.Key >> 32);
                int cz = (int)(chunk.Key & 0xffffffffL);
                GameObject go = CreateCombined(name + "_" + cx + "_" + cz, parent, source, chunk.Value, material, false);
                if (go == null)
                {
                    continue;
                }
                // Build #382: never let frustum/occlusion
                // culling erase a chunk whose combined-mesh
                // bounds came out wrong — pin the bounds to
                // the chunk's actual footprint (instances are
                // unit-cube matrices, <=40 m tall) and opt out
                // of occlusion culling.
                MeshFilter filter = go.GetComponent<MeshFilter>();
                if (filter != null && filter.sharedMesh != null)
                {
                    filter.sharedMesh.bounds = new Bounds(
                        new Vector3((cx + 0.5f) * chunkSize, 0f, (cz + 0.5f) * chunkSize),
                        new Vector3(chunkSize + 60f, 1200f, chunkSize + 60f));
                }
                MeshRenderer renderer = go.GetComponent<MeshRenderer>();
                if (renderer != null)
                {
                    renderer.allowOcclusionWhenDynamic = false;
                }
            }
        }

        // 2026-12-14 (build #383 — Jesse: Terran buildings
        // STILL invisible in v374, colliders live, and no old
        // Apartment/Poly buildings either, which proves
        // useTerranBuildings was true: the four meshes loaded
        // non-null and suppressed the fallback, yet produced
        // nothing visible). The v382 fixes (double-sided,
        // 1.45x albedo, pinned chunk bounds) did not cure it,
        // so this path no longer trusts Mesh.CombineMeshes,
        // the imported mesh scale/pivot, its bounds, or the
        // renderer culling defaults for these models:
        //  - the source geometry is read directly and
        //    NORMALISED to the unit cube centred at the origin
        //    from its own bounds, so an importer scale/pivot
        //    surprise (tiny/huge/offset mesh) cannot shrink
        //    the buildings to invisibility;
        //  - combined meshes are built by hand (UInt32 always,
        //    batches capped by vertex count, spatial 750 m
        //    chunks like the old infill path) with bounds
        //    pinned to the actual instance footprint;
        //  - every renderer is explicitly enabled, layer 0,
        //    occlusion-culling opted out;
        //  - if the source is unreadable/empty/degenerate, or
        //    a batch somehow comes out empty, a VISIBLE
        //    tapered-box building is combined at the same
        //    matrices instead — never an invisible building
        //    with a live collider. (LoadTerranBuildingModels
        //    also validates up front and falls the whole city
        //    back to the old Apartment/Office/Poly models.)
        public static void CreateTerranCombined(string name, Transform parent, Mesh source,
            List<Matrix4x4> matrices, Material material, bool withCollider,
            Material fallbackMaterial, WorldId world)
        {
            // Build #411 hard gate: Jesse's custom Terran meshes
            // combine ONLY for Terran/Earth, whatever list a
            // caller hands in.
            if (world != WorldId.Terran && world != WorldId.Earth)
            {
                return;
            }
            if (matrices.Count == 0)
            {
                return;
            }
            if (!TerranSourceUsable(source, name))
            {
                CreateCombinedChunked(name + "_FallbackBox", parent, TaperedBox,
                    matrices, fallbackMaterial != null ? fallbackMaterial : material, 750f);
                return;
            }
            Vector3[] srcVerts = source.vertices;
            Vector3[] srcNormals = source.normals;
            Vector2[] srcUvs = source.uv;
            List<int> srcTris = new List<int>();
            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                srcTris.AddRange(source.GetTriangles(sub));
            }
            Bounds srcBounds = source.bounds;
            Vector3 centre = srcBounds.center;
            Vector3 size = srcBounds.size;
            Vector3[] unitVerts = new Vector3[srcVerts.Length];
            Vector3[] unitNormals = new Vector3[srcVerts.Length];
            for (int i = 0; i < srcVerts.Length; i++)
            {
                Vector3 v = srcVerts[i];
                unitVerts[i] = new Vector3(
                    (v.x - centre.x) / size.x,
                    (v.y - centre.y) / size.y,
                    (v.z - centre.z) / size.z);
                Vector3 n = i < srcNormals.Length ? srcNormals[i] : Vector3.up;
                // Inverse-transpose of the per-axis normalise
                // scale is diag(size); zero normals (the staged
                // OBJs carry a handful) become up, never NaN.
                n = new Vector3(n.x * size.x, n.y * size.y, n.z * size.z);
                unitNormals[i] = n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.up;
            }
            // Spatial chunks (750 m) for frustum culling, then
            // vertex-capped batches inside each chunk.
            Dictionary<long, List<Matrix4x4>> chunks = new Dictionary<long, List<Matrix4x4>>();
            for (int i = 0; i < matrices.Count; i++)
            {
                Matrix4x4 m = matrices[i];
                int cx = Mathf.FloorToInt(m.m03 / 750f);
                int cz = Mathf.FloorToInt(m.m23 / 750f);
                long key = ((long)cx << 32) | (uint)cz;
                List<Matrix4x4> list;
                if (!chunks.TryGetValue(key, out list))
                {
                    list = new List<Matrix4x4>();
                    chunks.Add(key, list);
                }
                list.Add(m);
            }
            int maxInstances = Mathf.Max(1, 60000 / Mathf.Max(1, srcVerts.Length));
            int batches = 0;
            foreach (KeyValuePair<long, List<Matrix4x4>> chunk in chunks)
            {
                int cx = (int)(chunk.Key >> 32);
                int cz = (int)(chunk.Key & 0xffffffffL);
                List<Matrix4x4> list = chunk.Value;
                for (int start = 0; start < list.Count; start += maxInstances)
                {
                    int count = Mathf.Min(maxInstances, list.Count - start);
                    string batchName = name + "_" + cx + "_" + cz
                        + (list.Count > maxInstances ? "_" + (start / maxInstances) : "");
                    if (!CreateTerranBatch(batchName, parent, unitVerts, unitNormals,
                        srcUvs, srcTris, list, start, count, material, withCollider))
                    {
                        List<Matrix4x4> slice = list.GetRange(start, count);
                        CreateCombined(batchName + "_FallbackBox", parent, TaperedBox,
                            slice, fallbackMaterial != null ? fallbackMaterial : material,
                            withCollider);
                    }
                    batches++;
                }
            }
            Debug.Log("[TownBuilder] " + name + ": " + matrices.Count + " instances, "
                + batches + " batches, source " + srcVerts.Length + " verts / "
                + (srcTris.Count / 3) + " tris, bounds " + size + " centre " + centre
                + ", readable " + source.isReadable + ".");
        }

        // Build #386: GPU-instanced Terran infill. 3k-tri
        // original-texture mesh x ~23k instances cannot be a
        // combined mesh (memory), so one mesh + per-chunk
        // matrix batches drawn by TerranInfillRenderer with
        // distance + frustum chunk culling. Fallback: visible
        // combined boxes if source unusable / instancing off.
        public static void CreateTerranInstanced(string name, Transform parent, Mesh source,
            List<Matrix4x4> matrices, Material material, Material fallbackMaterial,
            WorldId world)
        {
            // Build #411 hard gate (see CreateTerranCombined).
            if (world != WorldId.Terran && world != WorldId.Earth)
            {
                return;
            }
            if (matrices.Count == 0)
            {
                return;
            }
            if (!TerranSourceUsable(source, name) || !SystemInfo.supportsInstancing)
            {
                CreateCombinedChunked(name + "_FallbackBox", parent, TaperedBox,
                    matrices, fallbackMaterial != null ? fallbackMaterial : material, 750f);
                return;
            }
            // Normalise source to unit cube (same as combined path)
            Vector3[] srcVerts = source.vertices;
            Vector3[] srcNormals = source.normals;
            Bounds b = source.bounds;
            Vector3[] unitVerts = new Vector3[srcVerts.Length];
            Vector3[] unitNormals = new Vector3[srcVerts.Length];
            for (int i = 0; i < srcVerts.Length; i++)
            {
                Vector3 v = srcVerts[i];
                unitVerts[i] = new Vector3(
                    (v.x - b.center.x) / b.size.x,
                    (v.y - b.center.y) / b.size.y,
                    (v.z - b.center.z) / b.size.z);
                Vector3 n = i < srcNormals.Length ? srcNormals[i] : Vector3.up;
                n = new Vector3(n.x * b.size.x, n.y * b.size.y, n.z * b.size.z);
                unitNormals[i] = n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.up;
            }
            Mesh unit = new Mesh();
            unit.name = name + "_Unit";
            unit.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            unit.vertices = unitVerts;
            unit.normals = unitNormals;
            unit.uv = source.uv;
            List<int> tris = new List<int>();
            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                tris.AddRange(source.GetTriangles(sub));
            }
            unit.SetTriangles(tris, 0);
            unit.bounds = new Bounds(Vector3.zero, Vector3.one);
            Dictionary<long, List<Matrix4x4>> chunks = new Dictionary<long, List<Matrix4x4>>();
            for (int i = 0; i < matrices.Count; i++)
            {
                Matrix4x4 m = matrices[i];
                int cx = Mathf.FloorToInt(m.m03 / 750f);
                int cz = Mathf.FloorToInt(m.m23 / 750f);
                long key = ((long)cx << 32) | (uint)cz;
                List<Matrix4x4> list;
                if (!chunks.TryGetValue(key, out list))
                {
                    list = new List<Matrix4x4>();
                    chunks.Add(key, list);
                }
                list.Add(m);
            }
            GameObject go = new GameObject(name);
            go.layer = 0;
            go.transform.SetParent(parent, false);
            TerranInfillRenderer renderer = go.AddComponent<TerranInfillRenderer>();
            renderer.Init(unit, material, chunks, 750f, world);
            Debug.Log("[TownBuilder] " + name + ": " + matrices.Count
                + " instanced, " + chunks.Count + " chunks, source "
                + srcVerts.Length + " verts / " + (tris.Count / 3) + " tris.");
        }

        private static bool TerranSourceUsable(Mesh source, string name)
        {
            if (source == null || !source.isReadable || source.vertexCount < 3
                || source.subMeshCount < 1)
            {
                Debug.LogWarning("[TownBuilder] " + name + " source mesh unusable ("
                    + (source == null ? "null" : "readable " + source.isReadable
                    + ", verts " + source.vertexCount) + ") — visible fallback boxes.");
                return false;
            }
            long indices = 0;
            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                indices += source.GetIndexCount(sub);
            }
            Vector3 size = source.bounds.size;
            Vector3 centre = source.bounds.center;
            bool finite = !float.IsNaN(size.x) && !float.IsNaN(size.y) && !float.IsNaN(size.z)
                && !float.IsNaN(centre.x) && !float.IsNaN(centre.y) && !float.IsNaN(centre.z)
                && !float.IsInfinity(size.x) && !float.IsInfinity(size.y)
                && !float.IsInfinity(size.z);
            if (indices < 3 || !finite || size.x < 1e-5f || size.y < 1e-5f || size.z < 1e-5f)
            {
                Debug.LogWarning("[TownBuilder] " + name + " source mesh degenerate (indices "
                    + indices + ", bounds size " + size + ") — visible fallback boxes.");
                return false;
            }
            return true;
        }

        private static bool CreateTerranBatch(string name, Transform parent,
            Vector3[] unitVerts, Vector3[] unitNormals, Vector2[] srcUvs,
            List<int> srcTris, List<Matrix4x4> matrices, int start, int count,
            Material material, bool withCollider)
        {
            int vertCount = unitVerts.Length * count;
            Vector3[] verts = new Vector3[vertCount];
            Vector3[] normals = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            int[] tris = new int[srcTris.Count * count];
            Bounds bounds = new Bounds();
            bool boundsInit = false;
            for (int inst = 0; inst < count; inst++)
            {
                Matrix4x4 m = matrices[start + inst];
                Matrix4x4 normalMatrix = m.inverse.transpose;
                int vBase = inst * unitVerts.Length;
                for (int i = 0; i < unitVerts.Length; i++)
                {
                    verts[vBase + i] = m.MultiplyPoint3x4(unitVerts[i]);
                    Vector3 n = normalMatrix.MultiplyVector(unitNormals[i]);
                    normals[vBase + i] = n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.up;
                    uvs[vBase + i] = i < srcUvs.Length ? srcUvs[i] : Vector2.zero;
                }
                int tBase = inst * srcTris.Count;
                for (int t = 0; t < srcTris.Count; t++)
                {
                    tris[tBase + t] = vBase + srcTris[t];
                }
                Vector3 pos = m.GetColumn(3);
                float radius = 0.5f * Mathf.Sqrt(
                    m.GetColumn(0).sqrMagnitude + m.GetColumn(1).sqrMagnitude
                    + m.GetColumn(2).sqrMagnitude) + 1f;
                Bounds instanceBounds = new Bounds(pos,
                    new Vector3(radius * 2f, radius * 2f, radius * 2f));
                if (!boundsInit)
                {
                    bounds = instanceBounds;
                    boundsInit = true;
                }
                else
                {
                    bounds.Encapsulate(instanceBounds);
                }
            }
            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.SetTriangles(tris, 0);
            mesh.bounds = bounds;
            if (mesh.vertexCount == 0 || mesh.GetIndexCount(0) == 0)
            {
                Object.Destroy(mesh);
                return false;
            }
            GameObject go = new GameObject(name);
            go.layer = 0;
            go.transform.SetParent(parent, false);
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.enabled = true;
            renderer.allowOcclusionWhenDynamic = false;
            if (withCollider)
            {
                MeshCollider collider = go.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
            }
            return true;
        }

        // 2026-12-13 (v373 piece A): collider-only combined mesh
        // (no renderer) — the Terran infill keeps the old
        // tapered-box collision while the visible building is
        // Jesse's model, so driving/flying collision is unchanged
        // and no 150-tri MeshCollider has to cook per building.
        public static GameObject CreateColliderOnly(string name, Transform parent, Mesh source,
            List<Matrix4x4> matrices)
        {
            if (matrices.Count == 0)
            {
                return null;
            }
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Mesh mesh = Combine(matrices, source);
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshCollider collider = go.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            return go;
        }
    }

    /// <summary>
    /// v5 theme ("Neo-Vespera"): applies the futuristic-planet look that
    /// no asset carries — camera background, fog, ambient light and the
    /// directional sun. Called once from TerrainGenerator.Awake (first
    /// world builder to run). Camera.main exists by then (scene camera);
    /// everything is guarded so a missing camera/light is a no-op, not a
    /// crash. The scene file itself is untouched (no .unity YAML edits).
    ///
    /// 2026-11-29 cities rework ("Sunset"): the sky is now the sunset
    /// from Jesse's reference image 1 — warm orange-pink glow at the
    /// horizon, deep blue above — via the built-in Procedural skybox
    /// (added to the ShaderVariantCollection; if the shader is missing
    /// at runtime the camera falls back to a solid sunset colour, never
    /// magenta). The sun is rotated low in the west and warmed, fog is
    /// a warm haze, ambient is warm at the equator and blue overhead.
    ///
    /// 2026-11-29 cities DETAIL PASS: richer sky — thicker atmosphere
    /// (wider warm band at the horizon), deeper blue zenith tint,
    /// warmer ground tint, a bigger sun disc with a softer, wider halo
    /// (_SunSizeConvergence down), slightly higher exposure, and warmer
    /// fog so the horizon haze glows. The Procedural skybox shader has
    /// no multi-stop gradient control, so the extra stops live in the
    /// preview canvas (viewer.html) and in the layered stars
    /// below; these values are tuned to match that look.
    /// </summary>
    internal static class WorldTheme
    {
        // Fallback if the Procedural skybox shader is not in the build.
        public static readonly Color SkyBackground = new Color(0.30f, 0.22f, 0.30f);
        public static readonly Color FogColor = new Color(0.55f, 0.36f, 0.26f);
        public static readonly Color SunColor = new Color(1.0f, 0.52f, 0.26f);

        // 2026-12-02 (galaxy map, build 21 — Vossk green theme):
        // the homeworld the theme is currently applied for. The
        // day/night cycle reads this in Start() so a Vossk save
        // load gets Vossk keyframes from the first frame.
        public static WorldId CurrentWorld { get; private set; } = WorldId.Terran;

        // Canonical Vossk greens, measured from the real GoF2 Vossk
        // FHD textures (HSoc / SKanarr / KSuukk / Nasrrk / NTirrk /
        // BattleshipVossk): hulls dark teal-grey with green accents.
        // The theme is the Vossk ship colours, not a flat green wash.
        public static readonly Color VosskGreenMid = new Color(0.15f, 0.65f, 0.26f);    // #26A643
        public static readonly Color VosskGreenAccent = new Color(0.13f, 0.94f, 0.38f); // #20F060
        public static readonly Color VosskGreenDark = new Color(0.18f, 0.44f, 0.15f);   // #2E6F27

        // 2026-12-05 (build #147 — Void homeworld): canonical Void
        // pinks, sampled from the real Void ship textures on disk
        // (see build147/BUILD147_NOTES.md): VoidX_tex0 hue peaks
        // at 300 deg, pink band median #57215B over a #302030 dark
        // base; VoidCarrierV2 diffuse hue peaks at 320 deg, pink
        // band median #922664, bright accents #C02080 / #B02070.
        // The theme is the Void ship colours, not a flat pink wash.
        public static readonly Color VoidPinkMid = new Color(0.57f, 0.15f, 0.39f);    // #922664
        public static readonly Color VoidPinkAccent = new Color(0.75f, 0.13f, 0.50f); // #C02080
        public static readonly Color VoidPinkDark = new Color(0.19f, 0.13f, 0.19f);   // #302030
        // 2026-12-05 (build #161 — Void homeworld look): the
        // city's glow was cyan then, sampled from the reference
        // image's circuit lines / lava veins (circuit cyan
        // anti-aliased mean (0.36,0.51,0.67); these emissive values
        // are the vivid end of that family). Pink stayed only as
        // the accent (VoidPinkAccent beacons + lava hotspots).
        // 2026-12-06 (build #173, Jesse: all Void light blue to
        // Void pink): the glow is pink again — the three tones
        // below are the same saturation/value as the cyan trio,
        // hue-matched to the 320 deg pink (VoidPinkGlow vivid,
        // VoidPinkDeep == VoidPinkAccent, VoidPinkPale light).
        // The old VoidCyan* names are gone; every use site now
        // reads one of the three pink names.
        public static readonly Color VoidPinkGlow = new Color(1.00f, 0.15f, 0.72f);  // vivid hot pink
        public static readonly Color VoidPinkDeep = new Color(0.75f, 0.13f, 0.50f);  // == VoidPinkAccent
        public static readonly Color VoidPinkPale = new Color(1.00f, 0.55f, 0.85f);  // pale pink

        // 2026-12-06 (build #186 — Martian Prime): canonical Mars
        // rusts, from the brief's #c1440e (burnt orange/rust) —
        // mid is the brief colour itself, accent is the same hue
        // lifted for beacons/discs, dark is the shadow rust.
        public static readonly Color MarsRustMid = new Color(0.76f, 0.27f, 0.05f);    // #c1440e
        public static readonly Color MarsRustAccent = new Color(1.00f, 0.45f, 0.12f); // bright rust
        public static readonly Color MarsRustDark = new Color(0.45f, 0.16f, 0.04f);   // dark rust

        // 2026-12-09 (build #310 — Mars roadway neon + gate rings
        // go RED, Jesse: "All the roadway neon colors on Mars
        // should be red instead of the cyan and also the rings on
        // Mars should be red."): a bright emissive red that reads
        // as RED, not the rust-brown terrain #c1440e. Same RGB as
        // PirateRedAccent (1.00, 0.15, 0.15) — a distinct name so
        // the Mars red is not coupled to the Pirate palette.
        public static readonly Color MarsNeonRed = new Color(1.00f, 0.15f, 0.15f); // bright red (roadway neon)
        public static readonly Color MarsGateRed = new Color(1.00f, 0.15f, 0.15f);  // bright red (gate rings)

        // 2026-12-08 (build #257 — Nivelian / Midorian / Pirate
        // homeworlds): canonical colours per world (Jesse: Nivelian
        // BLUE, Midorian YELLOW, Pirate RED sky and space). Mid is
        // the world colour itself, accent is the same hue lifted
        // for beacons / discs / neon, dark is the shadow tone.
        public static readonly Color NivelianBlueMid = new Color(0.12f, 0.37f, 0.84f);    // #1F5ED6
        public static readonly Color NivelianBlueAccent = new Color(0.15f, 0.55f, 1.00f); // bright blue
        public static readonly Color NivelianBlueDark = new Color(0.08f, 0.16f, 0.38f);   // dark blue
        public static readonly Color MidorianYellowMid = new Color(0.85f, 0.72f, 0.15f);    // #D9B826
        public static readonly Color MidorianYellowAccent = new Color(1.00f, 0.85f, 0.15f); // bright yellow
        public static readonly Color MidorianYellowDark = new Color(0.45f, 0.38f, 0.08f);   // dark yellow
        public static readonly Color PirateRedMid = new Color(0.80f, 0.10f, 0.10f);    // #CC1A1A
        public static readonly Color PirateRedAccent = new Color(1.00f, 0.15f, 0.15f); // bright red
        public static readonly Color PirateRedDark = new Color(0.40f, 0.05f, 0.05f);   // dark red

        // 2026-12-08 (build #260 — seven new homeworlds):
        // canonical colours per world (design #260 §7 — the
        // jumpgate images were produced FIRST and each world's
        // palette derives FROM its image; Leonid gold and Grey
        // grey are Jesse-settled directly). Mid is the world
        // colour itself, accent is the same hue lifted for
        // beacons / discs / neon, dark is the shadow tone.
        // Ceti 30 deg and Old Ones 300 deg are PROPOSED targets:
        // the measured image hues (18 deg / 322 deg) collide
        // with Mars 18 deg / Void 320 deg, so the targets are
        // shifted to keep the worlds distinct; the disc images
        // are unchanged (Jesse's call, design §7).
        public static readonly Color OctopodTealMid = new Color(0.09f, 0.71f, 0.77f);    // #17B6C4
        public static readonly Color OctopodTealAccent = new Color(0.10f, 0.85f, 0.90f); // bright teal
        public static readonly Color OctopodTealDark = new Color(0.05f, 0.35f, 0.40f);   // dark teal
        public static readonly Color GreyMid = new Color(0.50f, 0.50f, 0.50f);    // #808080
        public static readonly Color GreyAccent = new Color(0.75f, 0.75f, 0.75f); // bright grey
        public static readonly Color GreyDark = new Color(0.25f, 0.25f, 0.25f);   // dark grey
        public static readonly Color BobolianVioletMid = new Color(0.44f, 0.28f, 0.91f);    // #7048E8
        public static readonly Color BobolianVioletAccent = new Color(0.55f, 0.35f, 1.00f); // bright violet
        public static readonly Color BobolianVioletDark = new Color(0.22f, 0.14f, 0.45f);   // dark violet
        public static readonly Color CetiOrangeMid = new Color(1.00f, 0.55f, 0.10f);    // #FF8C1A
        public static readonly Color CetiOrangeAccent = new Color(1.00f, 0.65f, 0.20f); // bright orange
        public static readonly Color CetiOrangeDark = new Color(0.50f, 0.27f, 0.05f);   // dark orange
        public static readonly Color LeonidGoldMid = new Color(0.90f, 0.72f, 0.00f);    // #E6B800
        public static readonly Color LeonidGoldAccent = new Color(1.00f, 0.85f, 0.15f); // bright gold
        public static readonly Color LeonidGoldDark = new Color(0.45f, 0.36f, 0.00f);   // dark gold
        public static readonly Color OccularLimeMid = new Color(0.56f, 0.83f, 0.00f);    // #8FD400
        public static readonly Color OccularLimeAccent = new Color(0.65f, 0.95f, 0.10f); // bright lime
        public static readonly Color OccularLimeDark = new Color(0.28f, 0.42f, 0.00f);   // dark lime
        public static readonly Color OldOnesMagentaMid = new Color(0.84f, 0.20f, 1.00f);    // #D633FF
        public static readonly Color OldOnesMagentaAccent = new Color(0.90f, 0.35f, 1.00f); // bright magenta
        public static readonly Color OldOnesMagentaDark = new Color(0.42f, 0.10f, 0.50f);   // dark magenta

        // 2026-12-08 (build #264 — Kaamo World): canonical dark
        // red (design #264 §7 — Jesse-settled "Dark Red",
        // confirmed by the jumpgate image: dominant hue ~355 deg,
        // mean saturation 0.80, mean value 0.24). Mid is the world
        // colour itself (#7A0C14), accent is the same hue lifted
        // for beacons / discs / neon, dark is the shadow tone.
        public static readonly Color KaamoDarkRedMid = new Color(0.48f, 0.05f, 0.08f);    // #7A0C14
        public static readonly Color KaamoDarkRedAccent = new Color(0.85f, 0.10f, 0.14f); // bright dark red
        public static readonly Color KaamoDarkRedDark = new Color(0.24f, 0.02f, 0.04f);   // dark crimson

        // 2026-12-08 (build #266 — Water World): canonical water
        // blue (design #266 §7 — Jesse-settled "water color",
        // confirmed by the jumpgate image: dominant hue ~201 deg,
        // mean saturation 0.79, mean value 0.26). Mid is the world
        // colour itself (#0E3042), accent is the same hue lifted
        // for beacons / discs / neon, dark is the shadow tone.
        // What keeps Water distinct from Nivelian blue (~210-220
        // deg) and Octopod teal (~188 deg) is hue AND darkness:
        // the image is a deep ocean blue, dark with high
        // saturation — the theme target is ~201 deg (design §7).
        public static readonly Color WaterBlueMid = new Color(0.05f, 0.19f, 0.26f);    // #0E3042
        public static readonly Color WaterBlueAccent = new Color(0.10f, 0.62f, 1.00f); // bright water blue
        public static readonly Color WaterBlueDark = new Color(0.03f, 0.10f, 0.16f);   // dark water blue

        // 2026-12-12 (build #377 — Sol planet worlds): canonical colours per
        // planet (SPEC themes). Mid is the world colour, accent the same hue
        // lifted for beacons/discs/neon, dark the shadow tone. Mercury is
        // grey-brown cratered, Venus yellow acid, Jupiter banded tan/orange,
        // Saturn pale gold, Uranus cyan, Neptune deep blue, Pluto icy pale.
        public static readonly Color MercuryMid = new Color(0.50f, 0.45f, 0.40f);
        public static readonly Color MercuryAccent = new Color(0.62f, 0.55f, 0.48f);
        public static readonly Color MercuryDark = new Color(0.28f, 0.25f, 0.22f);
        public static readonly Color VenusMid = new Color(0.78f, 0.64f, 0.38f);
        public static readonly Color VenusAccent = new Color(0.92f, 0.78f, 0.50f);
        public static readonly Color VenusDark = new Color(0.45f, 0.36f, 0.20f);
        public static readonly Color JupiterMid = new Color(0.72f, 0.48f, 0.28f);
        public static readonly Color JupiterAccent = new Color(0.85f, 0.55f, 0.30f);
        public static readonly Color JupiterDark = new Color(0.42f, 0.27f, 0.15f);
        public static readonly Color SaturnMid = new Color(0.76f, 0.66f, 0.45f);
        public static readonly Color SaturnAccent = new Color(0.88f, 0.78f, 0.55f);
        public static readonly Color SaturnDark = new Color(0.44f, 0.38f, 0.25f);
        public static readonly Color UranusMid = new Color(0.32f, 0.68f, 0.72f);
        public static readonly Color UranusAccent = new Color(0.45f, 0.85f, 0.88f);
        public static readonly Color UranusDark = new Color(0.16f, 0.38f, 0.42f);
        public static readonly Color NeptuneMid = new Color(0.14f, 0.26f, 0.68f);
        public static readonly Color NeptuneAccent = new Color(0.20f, 0.35f, 0.90f);
        public static readonly Color NeptuneDark = new Color(0.07f, 0.13f, 0.38f);
        public static readonly Color PlutoMid = new Color(0.58f, 0.63f, 0.68f);
        public static readonly Color PlutoAccent = new Color(0.75f, 0.80f, 0.85f);
        public static readonly Color PlutoDark = new Color(0.32f, 0.36f, 0.40f);

        // 2026-12-15 (build #390 / v382 — Dune system): the 24
        // Dune planets carry no per-planet colour constants —
        // every theme colour derives from the planet's accent
        // in DuneData. DuneAccent is the glow form (neon,
        // beacons, gate discs, sky-station rim): the accent with
        // its value lifted to at least 0.75 so a dark or grey
        // accent (Giedi Prime 0.35 grey, Salusa rust) still
        // reads as glow, hue/saturation untouched. DuneShade is
        // the sky/fog/ambient form: accent hue at a pinned
        // value, saturation scaled — a grey accent stays grey
        // at every value (its saturation is near zero).
        public static Color DuneAccent(WorldId world)
        {
            Color accent = DuneData.AccentFor(world);
            Color.RGBToHSV(accent, out float h, out float sat, out float v);
            Color lifted = Color.HSVToRGB(h, sat, Mathf.Max(v, 0.75f));
            lifted.a = 1f;
            return lifted;
        }

        internal static Color DuneShade(WorldId world, float value, float saturationScale = 1f)
        {
            Color accent = DuneData.AccentFor(world);
            Color.RGBToHSV(accent, out float h, out float sat, out float _);
            Color shade = Color.HSVToRGB(h,
                Mathf.Min(1f, sat * saturationScale), value);
            shade.a = 1f;
            return shade;
        }

        /// <summary>
        /// Re-themes one Terran colour for another homeworld: the
        /// hue rotates toward the world's theme hue (Vossk green
        /// 120 deg, Void pink 320 deg, Mars rust 18 deg, Nivelian
        /// blue 215 deg, Midorian yellow 57 deg, Pirate red 2 deg,
        /// Octopod teal 188 deg, Bobolian violet 262 deg, Ceti
        /// orange 30 deg, Leonid gold 45 deg, Occular lime 85 deg,
        /// Old Ones magenta 300 deg, Kaamo dark red 355 deg,
        /// Water water blue 201 deg).
        /// Grey has no hue — it DESATURATES instead (see the Grey
        /// branch below). Kaamo's hue (~355 deg) collides with
        /// Pirate red (~0-5 deg) — what makes Kaamo dark red is
        /// DARKNESS, not hue (see the KaamoDarkValue branch below:
        /// the value is pinned dark after the hue shift).
        /// the shortest angular distance; saturation and value are
        /// kept, so a bright orange becomes a bright green in
        /// Vossk / a bright pink in Void / a rust orange in Mars
        /// and a dark blue becomes a dark teal-green / dark
        /// magenta / dark rust. Near-neutrals (saturation below
        /// 0.20) and near-black (value below 0.12) pass through
        /// unchanged — steel, deck, white and shadow stay steel,
        /// deck, white and shadow. HDR colours (emissive values
        /// above 1) shift the same way: hue and saturation come
        /// from the channel ratios and value is the max channel,
        /// so the brightness survives the shift. Terran is
        /// returned unchanged.
        /// 2026-12-05 (build #147 — Void homeworld): the old form
        /// rotated EVERY non-Terran colour toward green, so Void
        /// skies / fog / seabed read green until this build.
        /// </summary>
        public static Color ThemeColor(Color color, WorldId world)
        {
            if (world == WorldId.Terran)
            {
                return color;
            }
            Color.RGBToHSV(color, out float h, out float s, out float v);
            if (s < 0.20f || v < 0.12f)
            {
                return color;
            }
            // 2026-12-08 (build #260): GREY DESATURATION — grey
            // has no hue, so hue-rotating toward a target hue is
            // meaningless. Desaturate instead: cap saturation at
            // ~0.10 (design #260 §7: target saturation ~0.05–0.1,
            // lightness ~0.5 — value is kept, so bright stays
            // bright and dark stays dark, only the colour drains
            // out). Near-neutrals already passed through unchanged
            // above.
            if (world == WorldId.Grey)
            {
                Color grey = Color.HSVToRGB(h, Mathf.Min(s, 0.10f), v);
                grey.a = color.a;
                return grey;
            }
            // 2026-12-15 (build #390 — Dune system): hue rotates
            // toward the planet accent's hue (same 0.75 shift as
            // every themed world below), saturation capped near
            // the accent's own so a muted planet never goes
            // garish. A grey/pale accent (Giedi Prime, Hagal —
            // saturation under 0.12) has no hue to rotate toward,
            // so it desaturates like Grey above instead.
            if (WorldData.IsGenericPlanetWorld(world))
            {
                Color accent = DuneData.AccentFor(world);
                Color.RGBToHSV(accent, out float accentHue, out float accentSat, out float _);
                if (accentSat < 0.12f)
                {
                    Color drained = Color.HSVToRGB(h, Mathf.Min(s, 0.10f), v);
                    drained.a = color.a;
                    return drained;
                }
                float duneDelta = accentHue - h;
                while (duneDelta > 0.5f) duneDelta -= 1f;
                while (duneDelta < -0.5f) duneDelta += 1f;
                float duneHue = h + duneDelta * 0.75f;
                if (duneHue < 0f) duneHue += 1f;
                else if (duneHue >= 1f) duneHue -= 1f;
                Color duneShifted = Color.HSVToRGB(duneHue,
                    Mathf.Min(s, accentSat + 0.25f), v);
                duneShifted.a = color.a;
                return duneShifted;
            }
            float target = world == WorldId.Void ? 320f / 360f
                : world == WorldId.Mars ? 18f / 360f
                : world == WorldId.Vossk2 ? 120f / 360f
                : world == WorldId.Nivelian ? 215f / 360f
                : world == WorldId.Nivelian2 ? 215f / 360f
                : world == WorldId.Midorian ? 57f / 360f
                : world == WorldId.Midorian2 ? 57f / 360f
                : world == WorldId.Pirate ? 2f / 360f
                : world == WorldId.Pirate2 ? 2f / 360f
                : world == WorldId.Octopod ? 188f / 360f
                : world == WorldId.Bobolian ? 262f / 360f
                : world == WorldId.Ceti ? 30f / 360f
                : world == WorldId.Leonid ? 45f / 360f
                : world == WorldId.Occular ? 85f / 360f
                : world == WorldId.OldOnes ? 300f / 360f
                : world == WorldId.Kaamo ? 355f / 360f
                : world == WorldId.Water ? 201f / 360f
                // 2026-12-12 (build #377 — Sol planet worlds): target hues per
                // planet, so no Sol world falls into the 120 deg green default.
                : world == WorldId.Mercury ? 30f / 360f
                : world == WorldId.Venus ? 42f / 360f
                : world == WorldId.Jupiter ? 25f / 360f
                : world == WorldId.Saturn ? 45f / 360f
                : world == WorldId.Uranus ? 185f / 360f
                : world == WorldId.Neptune ? 225f / 360f
                : world == WorldId.Pluto ? 200f / 360f : 120f / 360f;
            float d = target - h;
            while (d > 0.5f) d -= 1f;
            while (d < -0.5f) d += 1f;
            float nh = h + d * 0.75f;
            if (nh < 0f) nh += 1f;
            else if (nh >= 1f) nh -= 1f;
            Color shifted = Color.HSVToRGB(nh, s, v);
            // 2026-12-08 (build #264 — KaamoDarkValue): Kaamo's
            // hue (~355 deg) is Pirate's hue — the dark red reads
            // dark because of VALUE, not hue (design #264 §7: the
            // jumpgate image's mean value is 0.24 at saturation
            // 0.80). Pin the value dark after the hue shift, so a
            // bright red never survives as Pirate-bright in Kaamo.
            // Same mechanism class as Grey's desaturation branch
            // above (a small post-shift pin, not just a hue number).
            if (world == WorldId.Kaamo)
            {
                Color.RGBToHSV(shifted, out float sh, out float ss, out float sv);
                shifted = Color.HSVToRGB(sh, ss, Mathf.Min(sv, 0.45f));
            }
            // 2026-12-12 (build #377 — Sol planet worlds): Mercury (grey
            // cratered) and Pluto (icy pale) are desaturated worlds — cap
            // saturation after the hue shift, like Grey's branch, so they
            // read grey-brown / icy instead of saturated brown / blue.
            if (world == WorldId.Mercury || world == WorldId.Pluto)
            {
                Color.RGBToHSV(shifted, out float ph, out float ps, out float pv);
                shifted = Color.HSVToRGB(ph, Mathf.Min(ps, 0.28f), pv);
            }
            shifted.a = color.a;
            return shifted;
        }

        /// The pulsing gate-disc colour for a world (alpha set by
        /// the pulsing caller): cyan in Terran, accent green in
        /// Vossk, accent pink in Void, rust accent in Mars. One helper so the disc
        /// pulsers (ground gates, return / inter-world gates, mine
        /// return disc) can never drift apart.
        /// 2026-12-05 (build #147 — Void homeworld): Void discs
        /// were cyan/green until this build (the old form only
        /// knew Vossk).
        /// </summary>
        public static Color GateDiscColor(WorldId world, float alpha)
        {
            if (world == WorldId.Mars)
            {
                // 2026-12-09 (build #310): Mars gate disc + halo go
                // bright RED (was bright rust MarsRustAccent). The
                // textured disc still shows its own dark-red image
                // (ApplyGateDiscTexture overrides the base colour to
                // white); this branch drives the #195 glow halo and
                // the plain-disc fallback.
                return new Color(MarsGateRed.r, MarsGateRed.g, MarsGateRed.b, alpha);
            }
            if (world == WorldId.Void)
            {
                return new Color(VoidPinkAccent.r, VoidPinkAccent.g, VoidPinkAccent.b, alpha);
            }
            // 2026-12-08 (build #257): Nivelian blue, Midorian
            // yellow, Pirate red discs.
            if (world == WorldId.Nivelian || world == WorldId.Nivelian2)
            {
                return new Color(NivelianBlueAccent.r, NivelianBlueAccent.g, NivelianBlueAccent.b, alpha);
            }
            if (world == WorldId.Midorian || world == WorldId.Midorian2)
            {
                return new Color(MidorianYellowAccent.r, MidorianYellowAccent.g, MidorianYellowAccent.b, alpha);
            }
            if (world == WorldId.Pirate || world == WorldId.Pirate2)
            {
                return new Color(PirateRedAccent.r, PirateRedAccent.g, PirateRedAccent.b, alpha);
            }
            // 2026-12-08 (build #260): teal / grey / violet /
            // orange / gold / lime / magenta discs.
            if (world == WorldId.Octopod)
            {
                return new Color(OctopodTealAccent.r, OctopodTealAccent.g, OctopodTealAccent.b, alpha);
            }
            if (world == WorldId.Grey)
            {
                return new Color(GreyAccent.r, GreyAccent.g, GreyAccent.b, alpha);
            }
            if (world == WorldId.Bobolian)
            {
                return new Color(BobolianVioletAccent.r, BobolianVioletAccent.g, BobolianVioletAccent.b, alpha);
            }
            if (world == WorldId.Ceti)
            {
                return new Color(CetiOrangeAccent.r, CetiOrangeAccent.g, CetiOrangeAccent.b, alpha);
            }
            if (world == WorldId.Leonid)
            {
                return new Color(LeonidGoldAccent.r, LeonidGoldAccent.g, LeonidGoldAccent.b, alpha);
            }
            if (world == WorldId.Occular)
            {
                return new Color(OccularLimeAccent.r, OccularLimeAccent.g, OccularLimeAccent.b, alpha);
            }
            if (world == WorldId.OldOnes)
            {
                return new Color(OldOnesMagentaAccent.r, OldOnesMagentaAccent.g, OldOnesMagentaAccent.b, alpha);
            }
            // 2026-12-08 (build #264): dark red disc.
            if (world == WorldId.Kaamo)
            {
                return new Color(KaamoDarkRedAccent.r, KaamoDarkRedAccent.g, KaamoDarkRedAccent.b, alpha);
            }
            // 2026-12-08 (build #266): water-blue disc.
            if (world == WorldId.Water)
            {
                return new Color(WaterBlueAccent.r, WaterBlueAccent.g, WaterBlueAccent.b, alpha);
            }
            // 2026-12-12 (build #377 — Sol planet worlds): accent discs.
            if (world == WorldId.Mercury)
            {
                return new Color(MercuryAccent.r, MercuryAccent.g, MercuryAccent.b, alpha);
            }
            if (world == WorldId.Venus)
            {
                return new Color(VenusAccent.r, VenusAccent.g, VenusAccent.b, alpha);
            }
            if (world == WorldId.Jupiter)
            {
                return new Color(JupiterAccent.r, JupiterAccent.g, JupiterAccent.b, alpha);
            }
            if (world == WorldId.Saturn)
            {
                return new Color(SaturnAccent.r, SaturnAccent.g, SaturnAccent.b, alpha);
            }
            if (world == WorldId.Uranus)
            {
                return new Color(UranusAccent.r, UranusAccent.g, UranusAccent.b, alpha);
            }
            if (world == WorldId.Neptune)
            {
                return new Color(NeptuneAccent.r, NeptuneAccent.g, NeptuneAccent.b, alpha);
            }
            if (world == WorldId.Pluto)
            {
                return new Color(PlutoAccent.r, PlutoAccent.g, PlutoAccent.b, alpha);
            }
            // 2026-12-15 (build #390 — Dune system): accent disc
            // (value-lifted, so Giedi Prime's grey still pulses).
            if (WorldData.IsGenericPlanetWorld(world))
            {
                Color duneAccent = DuneAccent(world);
                return new Color(duneAccent.r, duneAccent.g, duneAccent.b, alpha);
            }
            return world == WorldId.Vossk || world == WorldId.Vossk2
                ? new Color(VosskGreenAccent.r, VosskGreenAccent.g, VosskGreenAccent.b, alpha)
                : new Color(0.15f, 0.75f, 1.0f, alpha);
        }

        // Sunset sun: low in the west (elevation 11 deg, azimuth 265 deg).
        // The light shines FROM the sun toward the scene, i.e. along
        // -sunDir; LookRotation points +Z along the travel direction.
        // 2026-11-29 DAY/NIGHT CYCLE: the elevation/azimuth are now
        // parameters — Apply() passes the sunset constants, and
        // DayNightCycle drives the same math every frame. The
        // Procedural skybox draws its sun disc from this light's
        // direction, so rotating the light moves the disc too; at night
        // the "sun" is the moon (cool, dim, high), so the disc reads
        // as the moon.
        private const float SunElevationDeg = 11f;
        private const float SunAzimuthDeg = 265f;

        internal static Quaternion SunRotation(float elevationDeg, float azimuthDeg)
        {
            float el = elevationDeg * Mathf.Deg2Rad;
            float az = azimuthDeg * Mathf.Deg2Rad;
            Vector3 sunDir = new Vector3(
                Mathf.Sin(az) * Mathf.Cos(el),
                Mathf.Sin(el),
                Mathf.Cos(az) * Mathf.Cos(el));
            return Quaternion.LookRotation(-sunDir, Vector3.up);
        }

        // 2026-12-02 (galaxy map, build 21 — Vossk green theme):
        // ONE Procedural skybox material for the whole run. The
        // day/night cycle holds a reference to it (DayNightCycle.
        // Start), so a world switch must update THIS material's
        // properties, never create a new one — a new material
        // would leave the cycle driving the old, invisible one.
        private static Material skyboxMaterial;

        public static void Apply()
        {
            Apply(CurrentWorld);
        }

        /// <summary>
        /// Applies one world's sunset state (the u = 0 keyframe):
        /// skybox, fog, ambient and sun. The day/night cycle then
        /// takes over from the same keyframe set on the next frame
        /// (Start applies u = 0 synchronously), so these values
        /// only stand for a single frame — they are the shifted
        /// u = 0 keyframe values, rounded to two decimals.
        /// 2026-12-05 (build #154 — Void always dark): the Void
        /// values below were the deep-night keyframe values, not a
        /// sunset — the Void keyframe set was night at every u, so
        /// the first frame after a world change was already dark.
        /// 2026-12-06 (build #181 — Jesse: bright purple-pink
        /// sky, ground stays dark): the Void values below are the
        /// bright-sky keyframe values — the first frame after a
        /// world change is already bright pink sky, with the
        /// night-dark ambient and dim moon unchanged so the ground
        /// stays dark.
        /// 2026-12-07 (build #214 — Jesse: "Make mars sky red"):
        /// the Mars values below are the red-sky keyframe values
        /// — the first frame after a world change is already red
        /// sky. Only the three sky colours branch for Mars; the
        /// ambient, sun and exposure fall through to the Terran
        /// values, which are identical to the Mars keyframes'
        /// copied u = 0 light fields, so the ground is lit exactly
        /// as it was.
        /// </summary>
        public static void Apply(WorldId world)
        {
            CurrentWorld = world;
            bool vossk = world == WorldId.Vossk || world == WorldId.Vossk2;
            // 2026-12-05 (build #147 — Void homeworld): the Void
            // world gets its own pink sunset state — before this
            // build it fell through to the Terran set (no crash,
            // Terran look).
            bool voidWorld = world == WorldId.Void;
            // 2026-12-07 (build #214 — Jesse: "Make mars sky
            // red"): Mars gets its own red sunset state — before
            // this build it fell through to the Terran set (blue
            // sky, no crash).
            bool marsWorld = world == WorldId.Mars;
            // 2026-12-08 (build #257): Nivelian blue, Midorian
            // yellow, Pirate red sunset states — same pattern.
            bool nivelianWorld = world == WorldId.Nivelian || world == WorldId.Nivelian2;
            bool midorianWorld = world == WorldId.Midorian || world == WorldId.Midorian2;
            bool pirateWorld = world == WorldId.Pirate || world == WorldId.Pirate2;
            // 2026-12-08 (build #260): the seven new worlds'
            // sunset states — same pattern.
            bool octopodWorld = world == WorldId.Octopod;
            bool greyWorld = world == WorldId.Grey;
            bool bobolianWorld = world == WorldId.Bobolian;
            bool cetiWorld = world == WorldId.Ceti;
            bool leonidWorld = world == WorldId.Leonid;
            bool occularWorld = world == WorldId.Occular;
            bool oldOnesWorld = world == WorldId.OldOnes;
            // 2026-12-08 (build #264): Kaamo's dark red sunset
            // state — same pattern.
            bool kaamoWorld = world == WorldId.Kaamo;
            // 2026-12-08 (build #266): Water's water-blue sunset
            // state — same pattern (design #266 §7, ~201 deg).
            bool waterWorld = world == WorldId.Water;
            // 2026-12-12 (build #377 — Sol planet worlds): sunset states.
            bool mercuryWorld = world == WorldId.Mercury;
            bool venusWorld = world == WorldId.Venus;
            bool jupiterWorld = world == WorldId.Jupiter;
            bool saturnWorld = world == WorldId.Saturn;
            bool uranusWorld = world == WorldId.Uranus;
            bool neptuneWorld = world == WorldId.Neptune;
            bool plutoWorld = world == WorldId.Pluto;
            // 2026-12-15 (build #390 — Dune system): accent-derived
            // sunset state, applied as an override after the
            // per-world chains below (one generic block instead of
            // 24 entries in seven ternary chains).
            bool duneWorld = WorldData.IsGenericPlanetWorld(world);
            Camera cam = Camera.main;
            Shader skyShader = Shader.Find("Skybox/Procedural");
            Material sky = null;
            if (skyShader != null)
            {
                if (skyboxMaterial == null)
                {
                    skyboxMaterial = new Material(skyShader);
                    skyboxMaterial.SetFloat("_SunDisk", 2f);
                    skyboxMaterial.SetFloat("_SunSizeConvergence", 3f);
                }
                sky = skyboxMaterial;
                sky.SetFloat("_SunSize", 0.06f);
                sky.SetFloat("_AtmosphereThickness", 1.8f);
                sky.SetColor("_SkyTint", voidWorld
                    ? new Color(0.72f, 0.28f, 0.62f)
                    : marsWorld ? new Color(0.76f, 0.27f, 0.05f)
                    : nivelianWorld ? new Color(0.15f, 0.35f, 0.75f)
                    : midorianWorld ? new Color(0.75f, 0.65f, 0.20f)
                    : pirateWorld ? new Color(0.70f, 0.15f, 0.12f)
                    : octopodWorld ? new Color(0.10f, 0.50f, 0.55f)
                    : greyWorld ? new Color(0.50f, 0.50f, 0.50f)
                    : bobolianWorld ? new Color(0.35f, 0.22f, 0.70f)
                    : cetiWorld ? new Color(0.80f, 0.45f, 0.12f)
                    : leonidWorld ? new Color(0.78f, 0.62f, 0.12f)
                    : occularWorld ? new Color(0.45f, 0.68f, 0.10f)
                    : oldOnesWorld ? new Color(0.65f, 0.20f, 0.80f)
                    : kaamoWorld ? new Color(0.48f, 0.05f, 0.08f)
                    : waterWorld ? new Color(0.06f, 0.28f, 0.45f)
                    : mercuryWorld ? new Color(0.02f, 0.02f, 0.03f)
                    : venusWorld ? new Color(0.85f, 0.62f, 0.28f)
                    : jupiterWorld ? new Color(0.80f, 0.60f, 0.38f)
                    : saturnWorld ? new Color(0.84f, 0.74f, 0.52f)
                    : uranusWorld ? new Color(0.45f, 0.78f, 0.82f)
                    : neptuneWorld ? new Color(0.10f, 0.22f, 0.62f)
                    : plutoWorld ? new Color(0.02f, 0.02f, 0.04f)
                    : vossk ? new Color(0.16f, 0.55f, 0.32f) : new Color(0.16f, 0.28f, 0.55f));
                sky.SetColor("_GroundColor", voidWorld
                    ? new Color(0.55f, 0.22f, 0.48f)
                    : marsWorld ? new Color(0.55f, 0.20f, 0.08f)
                    : nivelianWorld ? new Color(0.20f, 0.30f, 0.55f)
                    : midorianWorld ? new Color(0.55f, 0.48f, 0.20f)
                    : pirateWorld ? new Color(0.45f, 0.15f, 0.10f)
                    : octopodWorld ? new Color(0.12f, 0.38f, 0.42f)
                    : greyWorld ? new Color(0.35f, 0.35f, 0.35f)
                    : bobolianWorld ? new Color(0.25f, 0.18f, 0.50f)
                    : cetiWorld ? new Color(0.55f, 0.32f, 0.10f)
                    : leonidWorld ? new Color(0.52f, 0.42f, 0.10f)
                    : occularWorld ? new Color(0.32f, 0.48f, 0.10f)
                    : oldOnesWorld ? new Color(0.45f, 0.15f, 0.55f)
                    : kaamoWorld ? new Color(0.35f, 0.04f, 0.06f)
                    : waterWorld ? new Color(0.05f, 0.19f, 0.26f)
                    : mercuryWorld ? new Color(0.10f, 0.09f, 0.08f)
                    : venusWorld ? new Color(0.62f, 0.44f, 0.20f)
                    : jupiterWorld ? new Color(0.62f, 0.44f, 0.26f)
                    : saturnWorld ? new Color(0.66f, 0.56f, 0.38f)
                    : uranusWorld ? new Color(0.34f, 0.62f, 0.66f)
                    : neptuneWorld ? new Color(0.07f, 0.16f, 0.46f)
                    : plutoWorld ? new Color(0.14f, 0.14f, 0.15f)
                    : vossk ? new Color(0.32f, 0.48f, 0.20f) : new Color(0.48f, 0.30f, 0.20f));
                sky.SetFloat("_Exposure", voidWorld ? 1.30f : 1.3f);
                RenderSettings.skybox = sky;
                if (cam != null)
                {
                    cam.clearFlags = CameraClearFlags.Skybox;
                }
            }
            else
            {
                Debug.LogWarning("[WorldTheme] Skybox/Procedural shader not found; using solid sunset background.");
                if (cam != null)
                {
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = SkyBackground;
                }
            }
            RenderSettings.fog = true;
            RenderSettings.fogColor = voidWorld
                ? new Color(0.28f, 0.10f, 0.24f)
                : marsWorld ? new Color(0.30f, 0.11f, 0.05f)
                : nivelianWorld ? new Color(0.20f, 0.30f, 0.55f)
                : midorianWorld ? new Color(0.55f, 0.48f, 0.20f)
                : pirateWorld ? new Color(0.40f, 0.12f, 0.10f)
                : octopodWorld ? new Color(0.12f, 0.35f, 0.38f)
                : greyWorld ? new Color(0.30f, 0.30f, 0.30f)
                : bobolianWorld ? new Color(0.22f, 0.15f, 0.45f)
                : cetiWorld ? new Color(0.45f, 0.25f, 0.08f)
                : leonidWorld ? new Color(0.42f, 0.34f, 0.08f)
                : occularWorld ? new Color(0.28f, 0.40f, 0.10f)
                : oldOnesWorld ? new Color(0.38f, 0.12f, 0.48f)
                : kaamoWorld ? new Color(0.16f, 0.04f, 0.05f)
                : waterWorld ? new Color(0.04f, 0.15f, 0.22f)
                : mercuryWorld ? new Color(0.16f, 0.15f, 0.14f)
                : venusWorld ? new Color(0.72f, 0.52f, 0.26f)
                : jupiterWorld ? new Color(0.70f, 0.52f, 0.34f)
                : saturnWorld ? new Color(0.76f, 0.66f, 0.46f)
                : uranusWorld ? new Color(0.42f, 0.72f, 0.76f)
                : neptuneWorld ? new Color(0.09f, 0.20f, 0.54f)
                : plutoWorld ? new Color(0.30f, 0.32f, 0.36f)
                : vossk ? new Color(0.40f, 0.55f, 0.26f) : FogColor;
            RenderSettings.fogStartDistance = 250f;
            RenderSettings.fogEndDistance = 1300f;
            // 2026-12-05 (build #122, Jesse): the scene ships
            // m_AmbientMode 0 (Skybox) with NO skybox material
            // assigned, and nothing anywhere ever set ambientMode
            // — so the trilight colours below were dead writes and
            // the only ambient source was the skybox probe fed by
            // the runtime-created skybox, which measures ~0.05–0.09
            // on device (shaded faces read black: crates, canopies,
            // rocks all black in Jesse's 12:12 EST screenshots).
            // Trilight makes these colours the ambient, in both
            // worlds, from the first frame — Apply runs in
            // TerrainGenerator.Awake, and DayNightCycle.Apply
            // re-writes the same three colours every frame. No
            // DynamicGI.UpdateEnvironment() is needed: Trilight
            // ambient IS the colours, not the skybox probe.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = voidWorld
                ? new Color(0.03f, 0.04f, 0.09f)
                : nivelianWorld ? new Color(0.20f, 0.28f, 0.48f)
                : midorianWorld ? new Color(0.44f, 0.40f, 0.22f)
                : pirateWorld ? new Color(0.42f, 0.18f, 0.16f)
                : octopodWorld ? new Color(0.12f, 0.35f, 0.38f)
                : greyWorld ? new Color(0.30f, 0.30f, 0.30f)
                : bobolianWorld ? new Color(0.25f, 0.18f, 0.45f)
                : cetiWorld ? new Color(0.45f, 0.25f, 0.10f)
                : leonidWorld ? new Color(0.42f, 0.34f, 0.10f)
                : occularWorld ? new Color(0.28f, 0.40f, 0.12f)
                : oldOnesWorld ? new Color(0.38f, 0.14f, 0.45f)
                : kaamoWorld ? new Color(0.30f, 0.06f, 0.08f)
                : waterWorld ? new Color(0.10f, 0.25f, 0.38f)
                : mercuryWorld ? new Color(0.42f, 0.38f, 0.34f)
                : venusWorld ? new Color(0.55f, 0.46f, 0.28f)
                : jupiterWorld ? new Color(0.52f, 0.36f, 0.22f)
                : saturnWorld ? new Color(0.54f, 0.47f, 0.33f)
                : uranusWorld ? new Color(0.24f, 0.50f, 0.55f)
                : neptuneWorld ? new Color(0.14f, 0.24f, 0.55f)
                : plutoWorld ? new Color(0.48f, 0.53f, 0.60f)
                : vossk ? new Color(0.28f, 0.44f, 0.37f) : new Color(0.28f, 0.30f, 0.44f);
            RenderSettings.ambientEquatorColor = voidWorld
                ? new Color(0.02f, 0.03f, 0.07f)
                : nivelianWorld ? new Color(0.32f, 0.42f, 0.58f)
                : midorianWorld ? new Color(0.55f, 0.50f, 0.28f)
                : pirateWorld ? new Color(0.52f, 0.24f, 0.20f)
                : octopodWorld ? new Color(0.20f, 0.45f, 0.48f)
                : greyWorld ? new Color(0.40f, 0.40f, 0.40f)
                : bobolianWorld ? new Color(0.35f, 0.25f, 0.55f)
                : cetiWorld ? new Color(0.55f, 0.35f, 0.15f)
                : leonidWorld ? new Color(0.52f, 0.44f, 0.16f)
                : occularWorld ? new Color(0.38f, 0.52f, 0.16f)
                : oldOnesWorld ? new Color(0.48f, 0.20f, 0.55f)
                : kaamoWorld ? new Color(0.40f, 0.10f, 0.12f)
                : waterWorld ? new Color(0.15f, 0.35f, 0.48f)
                : mercuryWorld ? new Color(0.55f, 0.50f, 0.44f)
                : venusWorld ? new Color(0.68f, 0.56f, 0.34f)
                : jupiterWorld ? new Color(0.66f, 0.46f, 0.28f)
                : saturnWorld ? new Color(0.68f, 0.59f, 0.42f)
                : uranusWorld ? new Color(0.34f, 0.62f, 0.68f)
                : neptuneWorld ? new Color(0.20f, 0.32f, 0.68f)
                : plutoWorld ? new Color(0.60f, 0.66f, 0.72f)
                : vossk ? new Color(0.42f, 0.55f, 0.30f) : new Color(0.55f, 0.38f, 0.30f);
            RenderSettings.ambientGroundColor = voidWorld
                ? new Color(0.01f, 0.01f, 0.02f)
                : nivelianWorld ? new Color(0.10f, 0.12f, 0.18f)
                : midorianWorld ? new Color(0.18f, 0.16f, 0.10f)
                : pirateWorld ? new Color(0.16f, 0.08f, 0.08f)
                : octopodWorld ? new Color(0.06f, 0.15f, 0.16f)
                : greyWorld ? new Color(0.12f, 0.12f, 0.12f)
                : bobolianWorld ? new Color(0.10f, 0.08f, 0.18f)
                : cetiWorld ? new Color(0.16f, 0.10f, 0.06f)
                : leonidWorld ? new Color(0.16f, 0.13f, 0.06f)
                : occularWorld ? new Color(0.10f, 0.15f, 0.06f)
                : oldOnesWorld ? new Color(0.14f, 0.06f, 0.16f)
                : kaamoWorld ? new Color(0.12f, 0.03f, 0.04f)
                : waterWorld ? new Color(0.05f, 0.10f, 0.15f)
                : mercuryWorld ? new Color(0.16f, 0.14f, 0.12f)
                : venusWorld ? new Color(0.22f, 0.18f, 0.10f)
                : jupiterWorld ? new Color(0.20f, 0.14f, 0.08f)
                : saturnWorld ? new Color(0.22f, 0.19f, 0.13f)
                : uranusWorld ? new Color(0.08f, 0.20f, 0.22f)
                : neptuneWorld ? new Color(0.05f, 0.09f, 0.22f)
                : plutoWorld ? new Color(0.18f, 0.20f, 0.24f)
                : vossk ? new Color(0.13f, 0.14f, 0.11f) : new Color(0.14f, 0.11f, 0.11f);
            Light sun = Object.FindFirstObjectByType<Light>();
            if (sun != null)
            {
                sun.color = voidWorld
                    ? new Color(0.92f, 0.55f, 0.95f)
                    : nivelianWorld ? new Color(0.60f, 0.75f, 1.00f)
                    : midorianWorld ? new Color(1.00f, 0.85f, 0.40f)
                    : pirateWorld ? new Color(1.00f, 0.45f, 0.35f)
                    : octopodWorld ? new Color(0.45f, 0.85f, 0.90f)
                    : greyWorld ? new Color(0.85f, 0.85f, 0.85f)
                    : bobolianWorld ? new Color(0.60f, 0.45f, 1.00f)
                    : cetiWorld ? new Color(1.00f, 0.70f, 0.30f)
                    : leonidWorld ? new Color(1.00f, 0.85f, 0.40f)
                    : occularWorld ? new Color(0.70f, 0.95f, 0.25f)
                    : oldOnesWorld ? new Color(0.90f, 0.45f, 1.00f)
                    : kaamoWorld ? new Color(1.00f, 0.45f, 0.40f)
                    : waterWorld ? new Color(0.65f, 0.85f, 1.00f)
                    : mercuryWorld ? new Color(1.00f, 0.88f, 0.75f)
                    : venusWorld ? new Color(1.00f, 0.90f, 0.62f)
                    : jupiterWorld ? new Color(1.00f, 0.78f, 0.55f)
                    : saturnWorld ? new Color(1.00f, 0.92f, 0.72f)
                    : uranusWorld ? new Color(0.70f, 0.97f, 1.00f)
                    : neptuneWorld ? new Color(0.60f, 0.72f, 1.00f)
                    : plutoWorld ? new Color(0.90f, 0.95f, 1.00f)
                    : vossk ? new Color(0.57f, 1.0f, 0.26f) : SunColor;
                sun.transform.rotation = SunRotation(SunElevationDeg, SunAzimuthDeg);
            }
            if (world == WorldId.StrangerThings)
            {
                // Reference look (Jesse 2026-12-29): blood-red
                // storm sky, dark red fog, red ambient/sun.
                if (sky != null)
                {
                    sky.SetColor("_SkyTint", new Color(0.85f, 0.035f, 0.045f));
                    sky.SetColor("_GroundColor", new Color(0.30f, 0.03f, 0.04f));
                    sky.SetFloat("_Exposure", 1.45f);
                    sky.SetFloat("_AtmosphereThickness", 2.4f);
                }
                RenderSettings.fogColor = new Color(0.34f, 0.045f, 0.055f);
                RenderSettings.fogStartDistance = 90f;
                RenderSettings.fogEndDistance = 850f;
                RenderSettings.ambientSkyColor = new Color(0.42f, 0.06f, 0.07f);
                RenderSettings.ambientEquatorColor = new Color(0.30f, 0.05f, 0.06f);
                RenderSettings.ambientGroundColor = new Color(0.08f, 0.02f, 0.025f);
                if (sun != null)
                {
                    sun.color = new Color(1.0f, 0.22f, 0.20f);
                }
            }
            else if (duneWorld)
            {
                // Sunset (u = 0) values in the accent family,
                // matching the shifted Dune keyframes the cycle
                // takes over with (DayNightCycle.DuneKeys), so
                // the first frame does not pop. Grey accents
                // stay grey through DuneShade.
                if (sky != null)
                {
                    sky.SetColor("_SkyTint", DuneShade(world, 0.58f));
                    sky.SetColor("_GroundColor", DuneShade(world, 0.48f, 0.9f));
                }
                RenderSettings.fogColor = DuneShade(world, 0.52f, 0.9f);
                RenderSettings.ambientSkyColor = DuneShade(world, 0.44f, 0.75f);
                RenderSettings.ambientEquatorColor = DuneShade(world, 0.55f, 0.7f);
                RenderSettings.ambientGroundColor = DuneShade(world, 0.16f, 0.8f);
                if (sun != null)
                {
                    sun.color = DuneShade(world, 1.0f, 0.8f);
                }
            }
            // 2026-11-29 DAY/NIGHT CYCLE: starts at sunset (u = 0),
            // which is exactly the state set above, then loops every
            // 300 s. If the scene has no sun light the cycle still
            // drives sky/fog/ambient/glow.
            DayNightCycle.Start(sky, sun, cam);

            // 2026-12-05 (build #154 — Void storm): the lightning
            // storm lives on the Void planet surface only. Ensure
            // runs once (the storm gates itself on the current
            // world and on being out of space), so calling it on
            // every Apply is safe.
            if (voidWorld)
            {
                VoidStorm.Ensure();
            }
        }

        /// <summary>
        /// The one-call theme switch (galaxy map, build 21): sets
        /// the world's sunset state and switches the day/night
        /// cycle's keyframe set. Called by GameManager.CurrentWorld's
        /// setter on every world change, so map travel, the gate
        /// jump, respawn and save load all switch the theme the
        /// same way. While in space the cycle is frozen and the
        /// skybox/fog are the space rendering — only the keyframe
        /// set switches, and the ground state applies when the
        /// player lands (RestoreGroundRendering + the cycle).
        /// </summary>
        public static void ApplyWorldTheme(WorldId world)
        {
            CurrentWorld = world;
            if (JumpGateSystem.IsInSpace)
            {
                DayNightCycle.SetWorld(world);
                return;
            }
            Apply(world);
            DayNightCycle.SetWorld(world);
        }
    }

    /// <summary>
    /// 2026-11-29 DAY/NIGHT CYCLE (Jesse: "Add night to day cycle
    /// that runs on a 5 minute schedule"): one time-of-day value u
    /// in [0,1) loops every 300 s and drives the sun light, the
    /// Procedural skybox, fog, ambient light, stars and
    /// the city's emissive glow. Always on, no toggle.
    ///
    /// The loop starts at sunset (u = 0) — the exact look the game
    /// has had since the cities rework — so the first frame of the
    /// new build looks unchanged. Phases (300 s total):
    ///   sunset  0:00–0:30  (u 0.00–0.10) sun low in the west, warm
    ///   night   0:30–2:00  (u 0.10–0.40) dusk, then deep night with
    ///                      stars and bright neon; the directional
    ///                      light becomes a dim cool moon
    ///   sunrise 2:00–2:30  (u 0.40–0.50) pre-dawn glow, sun rises
    ///                      in the east
    ///   day     2:30–4:30  (u 0.50–0.90) bright blue sky, high sun,
    ///                      glow dimmed, stars hidden
    ///   golden  4:30–5:00  (u 0.90–1.00) afternoon warming back
    ///                      into sunset
    /// Keyframes are piecewise-lerped with a smoothstepped t, so the
    /// sun glides instead of snapping. Azimuth uses LerpAngle (the
    /// sun sets west, crosses north below the horizon overnight, and
    /// rises east). The light's elevation is keyframed separately
    /// from the sun's path: at night the light is the moon, high in
    /// the sky, instead of shining up from below the horizon.
    ///
    /// Cost: one Update per frame, ~20 material/light property sets,
    /// no allocations, no new shaders, no reflection probes.
    /// Created once by WorldTheme.Apply(); a second Apply (scene
    /// reload) reuses the live instance. No DontDestroyOnLoad —
    /// that throws in edit-mode batchmode (hangar lesson).
    /// </summary>
    internal class DayNightCycle : MonoBehaviour
    {
        public const float CycleLengthSeconds = 300f;

        // 2026-11-29 (Jesse): day/night lock — the user can lock day or
        // night as they choose. 0 = Auto (the 300 s loop, unchanged),
        // 1 = Day, 2 = Night. Persisted in PlayerPrefs (the game's
        // settings pattern); default Auto. A locked mode freezes the
        // cycle's time at the middle of that segment; every driver
        // (sun, sky, fog, stars, glow) derives from the time, so the
        // whole scene freezes consistently. Back to Auto resumes from
        // the frozen point — never jumps back to sunset.
        public const string DayNightLockKey = "dayNightLock";
        public const int LockAuto = 0;
        public const int LockDay = 1;
        public const int LockNight = 2;

        // Middle of the day segment (day runs u 0.50–0.90) and middle of
        // the night segment (night runs u 0.10–0.40). Night 0.25 is also
        // the deep-night keyframe (stars full, glow max).
        private const float DayLockU = 0.70f;
        private const float NightLockU = 0.25f;

        public static int LockMode
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt(DayNightLockKey, LockAuto), LockAuto, LockNight); }
        }

        public static void SetLockMode(int mode)
        {
            mode = Mathf.Clamp(mode, LockAuto, LockNight);
            PlayerPrefs.SetInt(DayNightLockKey, mode);
            PlayerPrefs.Save();
            if (instance != null)
            {
                instance.SnapToLock();
            }
        }

        public static string LockLabel()
        {
            switch (LockMode)
            {
                case LockDay: return "DAY/NIGHT: DAY";
                case LockNight: return "DAY/NIGHT: NIGHT";
                default: return "DAY/NIGHT: AUTO";
            }
        }

        // Snap the frozen time to the locked segment middle and apply it
        // immediately. Auto leaves time untouched (resumes from the
        // frozen point).
        private void SnapToLock()
        {
            if (LockMode == LockDay)
            {
                time = DayLockU * CycleLengthSeconds;
            }
            else if (LockMode == LockNight)
            {
                time = NightLockU * CycleLengthSeconds;
            }
            else
            {
                return;
            }
            Apply((time / CycleLengthSeconds) % 1f);
        }

        /// <summary>Current time of day, 0 = sunset, 0.5 = sunrise.</summary>
        public static float TimeOfDay
        {
            get { return instance != null ? (instance.time / CycleLengthSeconds) % 1f : 0f; }
        }

        // 2026-11-29 graphics pass: the keyframed fog distances the
        // cycle last applied (250/1300 before the cycle starts).
        // OceanBuilder's LateUpdate restores THESE while the camera is
        // above water, instead of fixed constants — otherwise it would
        // overwrite the cycle's per-phase distances every frame.
        public static float CurrentFogStart
        {
            get { return instance != null ? instance.currentFogStart : 250f; }
        }

        public static float CurrentFogEnd
        {
            get { return instance != null ? instance.currentFogEnd : 1300f; }
        }

        private float currentFogStart = 250f;
        private float currentFogEnd = 1300f;

        private struct Keyframe
        {
            public float u;
            public float lightElevDeg;
            public float lightAzimDeg;
            public float sunSize;
            public float exposure;
            public float atmosphere;
            public Color skyTint;
            public Color groundColor;
            public Color fogColor;
            public Color ambSky;
            public Color ambEquator;
            public Color ambGround;
            public Color sunColor;
            public float sunIntensity;
            public float glowLevel;
            public float starAlpha;
            // 2026-11-29 graphics pass: fog distances per phase —
            // GoF2-style clear vistas by day (far towns visible),
            // warm haze at sunset, close and moody at night. The
            // sunset keyframe keeps 250/1300 so the first frame is
            // exactly the old look.
            public float fogStart;
            public float fogEnd;

            public Keyframe(float u, float elev, float azim, float sunSize,
                float exposure, float atmosphere,
                Color skyTint, Color groundColor, Color fogColor,
                Color ambSky, Color ambEquator, Color ambGround,
                Color sunColor, float sunIntensity, float glowLevel,
                float starAlpha,
                float fogStart, float fogEnd)
            {
                this.u = u;
                this.lightElevDeg = elev;
                this.lightAzimDeg = azim;
                this.sunSize = sunSize;
                this.exposure = exposure;
                this.atmosphere = atmosphere;
                this.skyTint = skyTint;
                this.groundColor = groundColor;
                this.fogColor = fogColor;
                this.ambSky = ambSky;
                this.ambEquator = ambEquator;
                this.ambGround = ambGround;
                this.sunColor = sunColor;
                this.sunIntensity = sunIntensity;
                this.glowLevel = glowLevel;
                this.starAlpha = starAlpha;
                this.fogStart = fogStart;
                this.fogEnd = fogEnd;
            }
        }

        // Sunset keyframe (u = 0) is the cities rework's exact values,
        // so the game opens looking exactly as it does today.
        private static readonly Keyframe[] keys = new Keyframe[]
        {
            // u, elev, azim, sunSize, exposure, atmo,
            // skyTint, groundColor, fogColor,
            // ambSky, ambEquator, ambGround,
            // sunColor, sunInt, glow, starAlpha
            new Keyframe(0.00f, 11f, 265f, 0.06f, 1.30f, 1.8f,
                new Color(0.16f, 0.28f, 0.55f), new Color(0.48f, 0.30f, 0.20f), new Color(0.55f, 0.36f, 0.26f),
                new Color(0.28f, 0.30f, 0.44f), new Color(0.55f, 0.38f, 0.30f), new Color(0.14f, 0.11f, 0.11f),
                new Color(1.00f, 0.52f, 0.26f), 1.10f, 1.00f,
                0.05f, 250f, 1300f),
            new Keyframe(0.10f, 2f, 272f, 0.06f, 1.05f, 2.0f,
                new Color(0.10f, 0.14f, 0.38f), new Color(0.30f, 0.16f, 0.22f), new Color(0.32f, 0.18f, 0.24f),
                new Color(0.12f, 0.13f, 0.25f), new Color(0.25f, 0.16f, 0.22f), new Color(0.07f, 0.06f, 0.08f),
                new Color(0.90f, 0.35f, 0.18f), 0.50f, 1.35f,
                0.35f, 200f, 1100f),
            new Keyframe(0.25f, 50f, 120f, 0.035f, 0.70f, 2.2f,
                new Color(0.02f, 0.03f, 0.10f), new Color(0.02f, 0.02f, 0.06f), new Color(0.03f, 0.04f, 0.09f),
                new Color(0.03f, 0.04f, 0.09f), new Color(0.02f, 0.03f, 0.07f), new Color(0.01f, 0.01f, 0.02f),
                new Color(0.55f, 0.65f, 0.95f), 0.18f, 1.90f,
                1.00f, 150f, 800f),
            new Keyframe(0.40f, 35f, 200f, 0.04f, 0.85f, 2.0f,
                new Color(0.05f, 0.06f, 0.18f), new Color(0.10f, 0.08f, 0.14f), new Color(0.10f, 0.09f, 0.16f),
                new Color(0.06f, 0.07f, 0.14f), new Color(0.10f, 0.08f, 0.12f), new Color(0.03f, 0.03f, 0.04f),
                new Color(0.70f, 0.50f, 0.70f), 0.25f, 1.60f,
                0.50f, 180f, 900f),
            new Keyframe(0.50f, 11f, 85f, 0.06f, 1.30f, 1.8f,
                new Color(0.20f, 0.32f, 0.55f), new Color(0.50f, 0.32f, 0.20f), new Color(0.55f, 0.38f, 0.28f),
                new Color(0.28f, 0.30f, 0.42f), new Color(0.55f, 0.40f, 0.30f), new Color(0.14f, 0.11f, 0.11f),
                new Color(1.00f, 0.60f, 0.30f), 1.10f, 1.00f,
                0.10f, 250f, 1300f),
            new Keyframe(0.75f, 65f, 180f, 0.06f, 1.40f, 1.0f,
                new Color(0.25f, 0.45f, 0.75f), new Color(0.45f, 0.42f, 0.38f), new Color(0.62f, 0.70f, 0.78f),
                new Color(0.45f, 0.52f, 0.65f), new Color(0.55f, 0.55f, 0.50f), new Color(0.25f, 0.24f, 0.22f),
                new Color(1.00f, 0.95f, 0.85f), 1.35f, 0.45f,
                0.00f, 300f, 1800f),
            new Keyframe(0.90f, 30f, 225f, 0.06f, 1.30f, 1.5f,
                new Color(0.18f, 0.34f, 0.60f), new Color(0.48f, 0.34f, 0.22f), new Color(0.55f, 0.45f, 0.32f),
                new Color(0.32f, 0.33f, 0.44f), new Color(0.55f, 0.42f, 0.30f), new Color(0.16f, 0.13f, 0.11f),
                new Color(1.00f, 0.70f, 0.40f), 1.10f, 0.70f,
                0.00f, 280f, 1500f),
        };

        // 2026-12-02 (galaxy map, build 21 — Vossk green theme):
        // the Vossk keyframe set is the Terran set with every
        // colour hue-shifted toward green (WorldTheme.ThemeColor)
        // — same sun path, same timings, same fog distances, so
        // the day/night rhythm is identical and only the palette
        // changes. Built once from the Terran set, so the two can
        // never drift apart. Declared after `keys` (static fields
        // initialise in textual order).
        // 2026-12-05 (build #154 — Void always dark + storm,
        // Jesse): the Void set was NOT a hue-shift of the day/night
        // loop — every keyframe was the deep-night keyframe
        // (u = 0.25), so the Void planet stayed at night-dark
        // levels at ALL times.
        // 2026-12-06 (build #181 — Jesse: bright purple-pink sky,
        // ground stays dark): the Void set is a BRIGHT purple-pink
        // sky now — every keyframe is the same bright-sky keyframe,
        // so the sky is bright purple-pink at ALL times, day and
        // night alike, in Auto and in either day/night lock. The
        // LIGHT stays night-dark (ambient ~0.03, dim moon 0.18):
        // only the sky dome, clouds and fog change — the terrain
        // and city read exactly as dark as they did under #154,
        // because no light that reaches the ground moves. The
        // (build #396: clouds removed from all planets);
        // stars are dimmed further (0.10) because a bright sky
        // washes them out.
        private static readonly Keyframe[] vosskKeys = ShiftKeys(keys, WorldId.Vossk);
        private static readonly Keyframe[] voidKeys = VoidBrightSkyKeys(keys);
        private static readonly Keyframe[] marsKeys = MarsRedSkyKeys(keys);
        // 2026-12-08 (build #257): the new worlds use ShiftKeys
        // like Vossk — same sun path, same timings, only the
        // palette hue-shifts (Nivelian blue, Midorian yellow,
        // Pirate red).
        private static readonly Keyframe[] nivelianKeys = ShiftKeys(keys, WorldId.Nivelian);
        private static readonly Keyframe[] midorianKeys = ShiftKeys(keys, WorldId.Midorian);
        private static readonly Keyframe[] pirateKeys = ShiftKeys(keys, WorldId.Pirate);
        // 2026-12-09 (build #307): the four copy worlds use
        // ShiftKeys like their sources — same sun path, same
        // timings, only the palette hue-shifts.
        private static readonly Keyframe[] vossk2Keys = ShiftKeys(keys, WorldId.Vossk2);
        private static readonly Keyframe[] nivelian2Keys = ShiftKeys(keys, WorldId.Nivelian2);
        private static readonly Keyframe[] midorian2Keys = ShiftKeys(keys, WorldId.Midorian2);
        private static readonly Keyframe[] pirate2Keys = ShiftKeys(keys, WorldId.Pirate2);
        // 2026-12-08 (build #260): the seven new worlds use
        // ShiftKeys like Vossk — same sun path, same timings, only
        // the palette hue-shifts (Octopod teal, Bobolian violet,
        // Ceti orange, Leonid gold, Occular lime, Old Ones
        // magenta). Grey ALSO uses ShiftKeys: its ThemeColor
        // branch desaturates instead of hue-rotating, so the Grey
        // keyframes come out grey through the same path.
        private static readonly Keyframe[] octopodKeys = ShiftKeys(keys, WorldId.Octopod);
        private static readonly Keyframe[] greyKeys = ShiftKeys(keys, WorldId.Grey);
        private static readonly Keyframe[] bobolianKeys = ShiftKeys(keys, WorldId.Bobolian);
        private static readonly Keyframe[] cetiKeys = ShiftKeys(keys, WorldId.Ceti);
        private static readonly Keyframe[] leonidKeys = ShiftKeys(keys, WorldId.Leonid);
        private static readonly Keyframe[] occularKeys = ShiftKeys(keys, WorldId.Occular);
        private static readonly Keyframe[] oldOnesKeys = ShiftKeys(keys, WorldId.OldOnes);
        // 2026-12-08 (build #264): Kaamo uses ShiftKeys like
        // Vossk — same sun path, same timings, only the palette
        // hue-shifts to dark red; the KaamoDarkValue branch in
        // ThemeColor pins the value dark, so the Kaamo keyframes
        // come out dark crimson through the same path.
        private static readonly Keyframe[] kaamoKeys = ShiftKeys(keys, WorldId.Kaamo);
        // 2026-12-08 (build #266): Water uses ShiftKeys like
        // Kaamo — same sun path, same timings, only the palette
        // hue-shifts to water blue (~201 deg, design #266 §7);
        // the deep-ocean darkness comes from the image-measured
        // palette itself (mean value 0.26), not a value pin.
        private static readonly Keyframe[] waterKeys = ShiftKeys(keys, WorldId.Water);
        // 2026-12-12 (build #377 — Sol planet worlds): ShiftKeys like Kaamo/Water.
        // 2026-12-13 (build 372 — Sol terrains like real life,
        // Jesse; Earth and Mars excluded): explicit real skies
        // instead of a hue-shifted Terran sky, MarsRedSkyKeys
        // pattern (sky/ground/fog/cloud pinned, every LIGHT
        // field copied from the source keyframe, so the
        // day/night rhythm of light is unchanged). Mercury and
        // Pluto are airless — black sky at all hours, and the
        // fog is pushed far out (400/2200) for the hard, clear
        // airless view. Venus is the opposite: thick
        // yellow-orange haze with the fog pulled close
        // (120/900). Jupiter/Saturn/Uranus/Neptune keep the
        // source fog distances under tan / pale-gold / pale
        // cyan / deep-blue skies. Static-initializer audit:
        // these run after `keys` (declared above) and pass only
        // literal colours and const distances to SolSkyKeys —
        // no forward reference to any other static field.
        private static readonly Keyframe[] mercuryKeys = SolSkyKeys(keys,
            new Color(0.02f, 0.02f, 0.03f), new Color(0.10f, 0.09f, 0.08f),
            new Color(0.16f, 0.15f, 0.14f),
            400f, 2200f);
        private static readonly Keyframe[] venusKeys = SolSkyKeys(keys,
            new Color(0.85f, 0.62f, 0.28f), new Color(0.62f, 0.44f, 0.20f),
            new Color(0.72f, 0.52f, 0.26f),
            120f, 900f);
        private static readonly Keyframe[] jupiterKeys = SolSkyKeys(keys,
            new Color(0.80f, 0.60f, 0.38f), new Color(0.62f, 0.44f, 0.26f),
            new Color(0.70f, 0.52f, 0.34f),
            -1f, -1f);
        private static readonly Keyframe[] saturnKeys = SolSkyKeys(keys,
            new Color(0.84f, 0.74f, 0.52f), new Color(0.66f, 0.56f, 0.38f),
            new Color(0.76f, 0.66f, 0.46f),
            -1f, -1f);
        private static readonly Keyframe[] uranusKeys = SolSkyKeys(keys,
            new Color(0.45f, 0.78f, 0.82f), new Color(0.34f, 0.62f, 0.66f),
            new Color(0.42f, 0.72f, 0.76f),
            -1f, -1f);
        private static readonly Keyframe[] neptuneKeys = SolSkyKeys(keys,
            new Color(0.10f, 0.22f, 0.62f), new Color(0.07f, 0.16f, 0.46f),
            new Color(0.09f, 0.20f, 0.54f),
            -1f, -1f);
        private static readonly Keyframe[] plutoKeys = SolSkyKeys(keys,
            new Color(0.02f, 0.02f, 0.04f), new Color(0.14f, 0.14f, 0.15f),
            new Color(0.30f, 0.32f, 0.36f),
            400f, 2200f);

        // Reference look (Jesse 2026-12-29): Stranger Things sky pinned
        // blood-red at all hours, close red fog.
        // v667 (Jesse video 2026-12-31: sky black, not deep
        // red): SolSkyKeys copied the Terran LIGHT fields, so
        // at night keyframes the red tint was multiplied by
        // night exposure/ambient and read black. Every field
        // is pinned now — deep-red sky, red fog, red ambient
        // and a red sun at ALL hours, VoidBrightSkyKeys shape.
        // v670 (Jesse GoF2 reference 2027-01-01):
        // Valkyrie on-planet sky pinned orange at all
        // hours (SolSkyKeys shape - light fields copied,
        // so day/night rhythm stays), matching the
        // orange space and banded orange planet.
        private static readonly Keyframe[] valkyrieKeys =
            SolSkyKeys(keys,
                new Color(0.92f, 0.50f, 0.16f),
                new Color(0.70f, 0.36f, 0.12f),
                new Color(0.80f, 0.42f, 0.14f),
                // v671 (Jesse 2027-01-01): a little
                // atmosphere fog - pinned closer than
                // the Terran day distances (250-300 /
                // 1300-1800), orange haze at range,
                // not Venus-thick.
                170f, 1100f);

        private static readonly Keyframe[] strangerKeys =
            StrangerRedSkyKeys(keys);

        private static Keyframe[] StrangerRedSkyKeys(
            Keyframe[] source)
        {
            Keyframe[] red = new Keyframe[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                red[i] = new Keyframe(source[i].u,
                    38f, 250f, 0.05f, 1.60f, 2.6f,
                    new Color(0.82f, 0.030f, 0.040f),
                    new Color(0.34f, 0.025f, 0.035f),
                    new Color(0.42f, 0.050f, 0.060f),
                    new Color(0.46f, 0.070f, 0.080f),
                    new Color(0.34f, 0.055f, 0.065f),
                    new Color(0.10f, 0.025f, 0.030f),
                    new Color(1.00f, 0.24f, 0.20f), 0.90f, 1.20f,
                    0.12f,
                    90f, 900f);
            }
            return red;
        }

        // 2026-12-15 (build #390 — Dune system): one shifted
        // keyframe set per Dune planet, cached lazily on first
        // travel (ShiftKeys through ThemeColor's accent branch —
        // same sun path, timings and fog distances; grey accents
        // desaturate through the same path). Never 24 static
        // initialisers at startup.
        private static readonly Keyframe[][] duneKeysCache =
            new Keyframe[WorldData.GenericWorldCount][];
        private static Keyframe[] DuneKeys(WorldId world)
        {
            int i = WorldData.GenericIndex(world);
            if (duneKeysCache[i] == null)
            {
                duneKeysCache[i] = ShiftKeys(keys, world);
            }
            return duneKeysCache[i];
        }

        private static Keyframe[] ShiftKeys(Keyframe[] source, WorldId world)
        {
            Keyframe[] shifted = new Keyframe[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                Keyframe k = source[i];
                shifted[i] = new Keyframe(k.u, k.lightElevDeg, k.lightAzimDeg, k.sunSize,
                    k.exposure, k.atmosphere,
                    WorldTheme.ThemeColor(k.skyTint, world),
                    WorldTheme.ThemeColor(k.groundColor, world),
                    WorldTheme.ThemeColor(k.fogColor, world),
                    WorldTheme.ThemeColor(k.ambSky, world),
                    WorldTheme.ThemeColor(k.ambEquator, world),
                    WorldTheme.ThemeColor(k.ambGround, world),
                    WorldTheme.ThemeColor(k.sunColor, world),
                    k.sunIntensity, k.glowLevel,
                    k.starAlpha, k.fogStart, k.fogEnd);
            }
            return shifted;
        }

        // 2026-12-06 (build #181 — Jesse: bright purple-pink
        // Void sky, ground stays dark): the Void keyframe set —
        // every keyframe is the same bright-sky keyframe, re-stamped
        // at each of the source set's u positions, so the
        // interpolation between keyframes is a constant and the
        // cycle holds the bright sky through the whole 300 s loop.
        // Sky colours are explicit bright purple-pink in the Void
        // family (hue ~314-320 deg, same family as VoidPinkGlow /
        // VoidPinkAccent, brighter than VoidPinkMid #922664).
        // LIGHT IS UNCHANGED from the #154 night set: ambient
        // (0.03/0.02/0.01), dim pink moon (0.92, 0.55, 0.95 at
        // 0.18), glow 1.90 — so the terrain, city and lava read
        // exactly as dark as before; only the sky dome, clouds
        // and fog brighten. Fog is a dark-medium pink (0.28, 0.10,
        // 0.24) at sunset distances (250/1300) so distant ground
        // fades to dark pink, never to a bright wash.
        private static Keyframe[] VoidBrightSkyKeys(Keyframe[] source)
        {
            Keyframe[] bright = new Keyframe[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                bright[i] = new Keyframe(source[i].u,
                    50f, 120f, 0.035f, 1.30f, 2.2f,
                    new Color(0.72f, 0.28f, 0.62f),
                    new Color(0.55f, 0.22f, 0.48f),
                    new Color(0.28f, 0.10f, 0.24f),
                    new Color(0.03f, 0.04f, 0.09f),
                    new Color(0.02f, 0.03f, 0.07f),
                    new Color(0.01f, 0.01f, 0.02f),
                    new Color(0.92f, 0.55f, 0.95f), 0.18f, 1.90f,
                    0.10f,
                    250f, 1300f);
            }
            return bright;
        }

        // 2026-12-07 (build #214 — Jesse: "Make mars sky red"):
        // the Mars keyframe set — every keyframe carries the same
        // red SKY fields (skyTint, groundColor, fogColor,
        // fogColor), re-stamped at each of the source set's u
        // positions, so the sky is red at ALL times, day and night
        // alike, in Auto and in either day/night lock. The LIGHT
        // fields are copied verbatim from the source keyframe at
        // each u — sun/moon colour and intensity, ambient,
        // exposure, fog distances and starAlpha do not
        // move — so the ground reads exactly as it does today and
        // the day/night rhythm of light is unchanged; only the sky
        // dome, clouds and fog change colour. Sky colours are
        // explicit #c1440e-family reds (hue ~14-20 deg,
        // R-dominant, no cyan, no pink): zenith is MarsRustMid
        // itself, horizon a deeper rust, fog a dark rust, clouds
        // a pale salmon-rust. (Unlike Void's bright-sky set, the
        // light is NOT frozen to night — Mars keeps its day/night
        // cycle; the red holds at every u while its brightness
        // follows the exposure, dimmer at night, brightest at day.)
        private static Keyframe[] MarsRedSkyKeys(Keyframe[] source)
        {
            Keyframe[] red = new Keyframe[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                Keyframe k = source[i];
                red[i] = new Keyframe(k.u, k.lightElevDeg, k.lightAzimDeg, k.sunSize,
                    k.exposure, k.atmosphere,
                    new Color(0.76f, 0.27f, 0.05f),
                    new Color(0.55f, 0.20f, 0.08f),
                    new Color(0.30f, 0.11f, 0.05f),
                    k.ambSky, k.ambEquator, k.ambGround,
                    k.sunColor, k.sunIntensity, k.glowLevel,
                    k.starAlpha, k.fogStart, k.fogEnd);
            }
            return red;
        }

        // 2026-12-13 (build 372 — Sol terrains like real
        // life): the Sol keyframe set — MarsRedSkyKeys
        // generalised. Every keyframe carries the same pinned
        // SKY fields (skyTint, groundColor, fogColor,
        // fogColor), re-stamped at each source u, so the
        // planet's sky holds at all hours while its brightness
        // follows the exposure. LIGHT fields (ambient, sun,
        // exposure, glow, cloud/star alpha) are copied
        // verbatim. Fog distances are pinned only when
        // fogStart >= 0 (Mercury/Pluto far, Venus close);
        // otherwise the source distances stand.
        private static Keyframe[] SolSkyKeys(Keyframe[] source,
            Color skyTint, Color groundColor, Color fogColor,
            float fogStart, float fogEnd)
        {
            Keyframe[] sol = new Keyframe[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                Keyframe k = source[i];
                sol[i] = new Keyframe(k.u, k.lightElevDeg, k.lightAzimDeg, k.sunSize,
                    k.exposure, k.atmosphere,
                    skyTint, groundColor, fogColor,
                    k.ambSky, k.ambEquator, k.ambGround,
                    k.sunColor, k.sunIntensity, k.glowLevel,
                    k.starAlpha,
                    fogStart >= 0f ? fogStart : k.fogStart,
                    fogEnd >= 0f ? fogEnd : k.fogEnd);
            }
            return sol;
        }

        // The world this cycle's keyframes belong to. Set from
        // WorldTheme.CurrentWorld in Start() and by SetWorld() on
        // travel — the keyframe set switches, the time of day does
        // not reset.
        private WorldId world = WorldId.Terran;

        private Keyframe[] ActiveKeys
        {
            // 2026-12-05 (build #147 — Void homeworld): the Void
            // keyframe set — before this build Void fell through
            // to the Terran set (Terran look, no crash).
            get
            {
                if (world == WorldId.Void) return voidKeys;
                if (world == WorldId.Mars) return marsKeys;
                if (world == WorldId.Nivelian) return nivelianKeys;
                if (world == WorldId.Nivelian2) return nivelian2Keys;
                if (world == WorldId.Midorian) return midorianKeys;
                if (world == WorldId.Midorian2) return midorian2Keys;
                if (world == WorldId.Pirate) return pirateKeys;
                if (world == WorldId.Pirate2) return pirate2Keys;
                if (world == WorldId.Octopod) return octopodKeys;
                if (world == WorldId.Grey) return greyKeys;
                if (world == WorldId.Bobolian) return bobolianKeys;
                if (world == WorldId.Ceti) return cetiKeys;
                if (world == WorldId.Leonid) return leonidKeys;
                if (world == WorldId.Occular) return occularKeys;
                if (world == WorldId.OldOnes) return oldOnesKeys;
                if (world == WorldId.Kaamo) return kaamoKeys;
                if (world == WorldId.Water) return waterKeys;
                // 2026-12-12 (build #377 — Sol planet worlds)
                if (world == WorldId.Mercury) return mercuryKeys;
                if (world == WorldId.Venus) return venusKeys;
                if (world == WorldId.Jupiter) return jupiterKeys;
                if (world == WorldId.Saturn) return saturnKeys;
                if (world == WorldId.Uranus) return uranusKeys;
                if (world == WorldId.Neptune) return neptuneKeys;
                if (world == WorldId.Pluto) return plutoKeys;
                if (world == WorldId.Valkyrie) return valkyrieKeys;
                if (world == WorldId.StrangerThings) return strangerKeys;
                // 2026-12-15 (build #390 — Dune system)
                if (WorldData.IsGenericPlanetWorld(world)) return DuneKeys(world);
                if (world == WorldId.Vossk2) return vossk2Keys;
                return world == WorldId.Vossk ? vosskKeys : keys;
            }
        }

        /// <summary>
        /// Switches the keyframe set to a world's and re-applies at
        /// the current time of day (no jump, no reset). A no-op
        /// before the cycle exists — Start() reads
        /// WorldTheme.CurrentWorld, which ApplyWorldTheme sets first.
        /// </summary>
        public static void SetWorld(WorldId newWorld)
        {
            if (instance == null)
            {
                return;
            }
            if (instance.world == newWorld)
            {
                return;
            }
            instance.world = newWorld;
            instance.Apply((instance.time / CycleLengthSeconds) % 1f);
        }

        private static DayNightCycle instance;

        private static readonly int SunSizeId = Shader.PropertyToID("_SunSize");
        private static readonly int AtmosphereId = Shader.PropertyToID("_AtmosphereThickness");
        private static readonly int SkyTintId = Shader.PropertyToID("_SkyTint");
        private static readonly int GroundColorId = Shader.PropertyToID("_GroundColor");
        private static readonly int ExposureId = Shader.PropertyToID("_Exposure");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Material sky;
        private Light sun;
        private Camera cam;
        private Material stars;
        private float time;

        public static void Start(Material skybox, Light sunLight, Camera camera)
        {
            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("DayNightCycle");
            instance = go.AddComponent<DayNightCycle>();
            instance.sky = skybox;
            instance.sun = sunLight;
            instance.cam = camera;
            instance.stars = WorldMaterials.StarMaterial;
            // A lock saved from a previous session applies from the
            // first frame; otherwise the cycle starts at sunset as before.
            // 2026-12-02 (galaxy map, build 21): the keyframe set
            // follows the world's theme — a Vossk save load starts
            // on the green set, not the Terran one.
            instance.world = WorldTheme.CurrentWorld;
            instance.time = LockMode == LockDay ? DayLockU * CycleLengthSeconds
                : LockMode == LockNight ? NightLockU * CycleLengthSeconds : 0f;
            instance.Apply((instance.time / CycleLengthSeconds) % 1f);
        }

        private void Update()
        {
            if (LockMode != LockAuto)
            {
                // Locked: hold the cycle at the segment middle.
                // Re-asserting every frame keeps the freeze exact.
                SnapToLock();
                return;
            }
            time += Time.deltaTime;
            float u = (time / CycleLengthSeconds) % 1f;
            Apply(u);
        }

        private void Apply(float u)
        {
            // Segment lookup. The last keyframe (u = 0.90, afternoon)
            // wraps to the sunset keyframe (keys[0], u = 1.00) so the
            // final 30 s warm back into sunset instead of freezing.
            // 2026-12-02 (galaxy map, build 21): the active set is
            // the current world's — Terran, Vossk, Void or Mars
            // (build #214: Mars has its own red-sky set).
            Keyframe[] active = ActiveKeys;
            Keyframe a;
            Keyframe b;
            float t;
            if (u >= active[active.Length - 1].u)
            {
                a = active[active.Length - 1];
                b = active[0];
                float span = 1f - a.u;
                t = span > 0.0001f ? (u - a.u) / span : 0f;
            }
            else
            {
                int i = 0;
                while (i < active.Length - 2 && u >= active[i + 1].u)
                {
                    i++;
                }
                a = active[i];
                b = active[i + 1];
                float span = b.u - a.u;
                t = span > 0.0001f ? (u - a.u) / span : 0f;
            }
            t = Mathf.Clamp01(t);
            t = t * t * (3f - 2f * t);

            float elev = Mathf.Lerp(a.lightElevDeg, b.lightElevDeg, t);
            float azim = Mathf.LerpAngle(a.lightAzimDeg, b.lightAzimDeg, t);
            float sunSize = Mathf.Lerp(a.sunSize, b.sunSize, t);
            float exposure = Mathf.Lerp(a.exposure, b.exposure, t);
            float atmosphere = Mathf.Lerp(a.atmosphere, b.atmosphere, t);
            Color skyTint = Color.Lerp(a.skyTint, b.skyTint, t);
            Color groundColor = Color.Lerp(a.groundColor, b.groundColor, t);
            Color fogColor = Color.Lerp(a.fogColor, b.fogColor, t);
            Color ambSky = Color.Lerp(a.ambSky, b.ambSky, t);
            Color ambEquator = Color.Lerp(a.ambEquator, b.ambEquator, t);
            Color ambGround = Color.Lerp(a.ambGround, b.ambGround, t);
            Color sunColor = Color.Lerp(a.sunColor, b.sunColor, t);
            float sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t);
            float glowLevel = Mathf.Lerp(a.glowLevel, b.glowLevel, t);
            float starAlpha = Mathf.Lerp(a.starAlpha, b.starAlpha, t);
            float fogStart = Mathf.Lerp(a.fogStart, b.fogStart, t);
            float fogEnd = Mathf.Lerp(a.fogEnd, b.fogEnd, t);

            if (sky != null)
            {
                sky.SetFloat(SunSizeId, sunSize);
                sky.SetFloat(AtmosphereId, atmosphere);
                sky.SetColor(SkyTintId, skyTint);
                sky.SetColor(GroundColorId, groundColor);
                sky.SetFloat(ExposureId, exposure);
            }
            else if (cam != null)
            {
                cam.backgroundColor = fogColor;
            }
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
            currentFogStart = fogStart;
            currentFogEnd = fogEnd;
            RenderSettings.ambientSkyColor = ambSky;
            RenderSettings.ambientEquatorColor = ambEquator;
            RenderSettings.ambientGroundColor = ambGround;
            if (sun != null)
            {
                sun.color = sunColor;
                sun.intensity = sunIntensity;
                sun.transform.rotation = WorldTheme.SunRotation(elev, azim);
            }
            WorldMaterials.SetGlowLevel(glowLevel);
            // Build #396 (Jesse 2026-12-17: remove all clouds
            // from all planets to avoid flickering): no cloud
            // meshes exist any more; only the stars keep their
            // altitude hard-toggle (below).
            UpdateStarAltitudeToggle();
            if (stars != null)
            {
                Color c = stars.GetColor(BaseColorId);
                c.a = starAlpha;
                stars.SetColor(BaseColorId, c);
            }
        }

        // Stars share the old cloud altitude hard-toggle
        // (build #383): visible from the ground/low flight,
        // renderers off above ALT 35 m / absolute y130, with
        // the same smoothed fade + hysteresis so the toggle
        // can never chatter. Build #396 removed the clouds
        // themselves; star behaviour is unchanged.
        private readonly List<MeshRenderer> starRenderers = new List<MeshRenderer>();
        private int starRendererScanFrame = -1000;
        private bool starRenderersOn = true;
        private float starFadeSmoothed = 1f;

        private void UpdateStarAltitudeToggle()
        {
            if (cam == null || !cam.isActiveAndEnabled)
            {
                cam = Camera.main;
            }
            float altitude = cam != null ? cam.transform.position.y : 0f;
            Vector3 probe = cam != null ? cam.transform.position : Vector3.zero;
            if (GameManager.Instance != null && GameManager.Instance.PlayerVehicle != null)
            {
                Vector3 playerPos = GameManager.Instance.PlayerVehicle.transform.position;
                altitude = Mathf.Max(altitude, playerPos.y);
                probe = playerPos;
            }
            float groundY = Mathf.Max(0f,
                TerrainGenerator.SampleHeight(probe.x, probe.z));
            float agl = Mathf.Max(0f, altitude - groundY);
            float fade = Mathf.Clamp01((35f - agl) / 20f);
            fade = fade * fade * (3f - 2f * fade);
            float absFade = Mathf.Clamp01((130f - altitude) / 40f);
            absFade = absFade * absFade * (3f - 2f * absFade);
            fade = Mathf.Min(fade, absFade);
            float rate = fade < starFadeSmoothed ? 8f : 0.35f;
            starFadeSmoothed = Mathf.MoveTowards(starFadeSmoothed,
                fade, rate * Time.deltaTime);
            fade = starFadeSmoothed;
            if (starRenderersOn && fade <= 0.001f)
            {
                starRenderersOn = false;
            }
            else if (!starRenderersOn && fade > 0.02f)
            {
                starRenderersOn = true;
            }
            SetStarRenderersEnabled(starRenderersOn);
        }

        private void SetStarRenderersEnabled(bool enabled)
        {
            // Star meshes are built per world (CityStars*) and
            // worlds build lazily, so re-scan roots at most
            // once a second and cache; destroyed entries
            // pruned. Toggling only on disagreement keeps
            // steady state free.
            if (Time.frameCount - starRendererScanFrame >= 60)
            {
                starRendererScanFrame = Time.frameCount;
                GameObject[] roots = UnityEngine.SceneManagement.SceneManager
                    .GetActiveScene().GetRootGameObjects();
                for (int r = 0; r < roots.Length; r++)
                {
                    CollectStarRenderers(roots[r].transform, 0);
                }
            }
            for (int i = starRenderers.Count - 1; i >= 0; i--)
            {
                MeshRenderer mr = starRenderers[i];
                if (mr == null)
                {
                    starRenderers.RemoveAt(i);
                    continue;
                }
                if (mr.enabled != enabled)
                {
                    mr.enabled = enabled;
                }
            }
        }

        private void CollectStarRenderers(Transform t, int depth)
        {
            if (t.name.StartsWith("CityStars"))
            {
                MeshRenderer mr = t.GetComponent<MeshRenderer>();
                if (mr != null && !starRenderers.Contains(mr))
                {
                    starRenderers.Add(mr);
                }
                return;
            }
            // Star meshes sit at most a couple of levels under
            // a world/town root; cap the walk so the
            // once-a-second scan never traverses whole
            // NPC/vehicle hierarchies.
            if (depth >= 4)
            {
                return;
            }
            for (int c = 0; c < t.childCount; c++)
            {
                CollectStarRenderers(t.GetChild(c), depth + 1);
            }
        }
    }

    public class TownBuilder : MonoBehaviour
    {
        // 2026-12-14 (build #387 — Jesse, v378: "New terran
        // buildings look good, now increase the scale 5x"):
        // every Terran building (town ring + both infill
        // passes, Terran + Earth) scales uniformly by this
        // factor — footprint AND height, colliders with the
        // visual. Layout grows around them so nothing
        // overlaps: ring radius x5 with an exact road /
        // driveway / garage clearance search, infill grid
        // 30 -> 100 m (tall footprint max 86 m), town
        // exclusion 150 -> 550 m (ring reach ~467 m), and
        // the Earth keep-clear zones grow by the extra
        // half-footprint. Density falls with the grid
        // (~1/11 the cells, half-density thin kept). Void
        // and every other world are byte-identical: all
        // of it is gated on useTerranBuildings /
        // useTerranRing, which only Terran + Earth set.
        private const float TerranBuildingScale = 5f;

        // v5: windows glow cyan (emissive, not dark glass).
        // 2026-12-02 (galaxy map, build 21 — Vossk green theme):
        // the town accent colours are world-aware — cyan in Terran,
        // green in Vossk. Roof / pole are near-neutral, so the
        // hue-shift leaves them unchanged.
        private static Color WindowColorFor(WorldId world)
        {
            // 2026-12-15 (build #390 — Dune system): accent glow
            if (WorldData.IsGenericPlanetWorld(world)) return WorldTheme.DuneAccent(world);
            // 2026-12-05 (build #147 — Void homeworld): Void
            // windows glow pink, not cyan/green.
            // 2026-12-05 (build #161 — Void homeworld look):
            // pink again (build #173) — was cyan in #161, like
            // the image's circuits; pink stays only as the beacon
            // accent.
            if (world == WorldId.Void)
            {
                return WorldTheme.VoidPinkGlow;
            }
            // 2026-12-08 (build #257): the new worlds glow in
            // their accent colour — blue / yellow / red.
            if (world == WorldId.Nivelian || world == WorldId.Nivelian2)
            {
                return WorldTheme.NivelianBlueAccent;
            }
            if (world == WorldId.Midorian || world == WorldId.Midorian2)
            {
                return WorldTheme.MidorianYellowAccent;
            }
            if (world == WorldId.Pirate || world == WorldId.Pirate2)
            {
                return WorldTheme.PirateRedAccent;
            }
            // 2026-12-08 (build #260): the new worlds glow in
            // their accent colour — teal / grey / violet / orange
            // / gold / lime / magenta.
            if (world == WorldId.Octopod)
            {
                return WorldTheme.OctopodTealAccent;
            }
            if (world == WorldId.Grey)
            {
                return WorldTheme.GreyAccent;
            }
            if (world == WorldId.Bobolian)
            {
                return WorldTheme.BobolianVioletAccent;
            }
            if (world == WorldId.Ceti)
            {
                return WorldTheme.CetiOrangeAccent;
            }
            if (world == WorldId.Leonid)
            {
                return WorldTheme.LeonidGoldAccent;
            }
            if (world == WorldId.Occular)
            {
                return WorldTheme.OccularLimeAccent;
            }
            if (world == WorldId.OldOnes)
            {
                return WorldTheme.OldOnesMagentaAccent;
            }
            // 2026-12-08 (build #264): Kaamo windows glow dark red.
            if (world == WorldId.Kaamo)
            {
                return WorldTheme.KaamoDarkRedAccent;
            }
            // 2026-12-12 (build #377 — Sol planet worlds): windows glow in the planet accent.
            if (world == WorldId.Mercury) return WorldTheme.MercuryAccent;
            if (world == WorldId.Venus) return WorldTheme.VenusAccent;
            if (world == WorldId.Jupiter) return WorldTheme.JupiterAccent;
            if (world == WorldId.Saturn) return WorldTheme.SaturnAccent;
            if (world == WorldId.Uranus) return WorldTheme.UranusAccent;
            if (world == WorldId.Neptune) return WorldTheme.NeptuneAccent;
            if (world == WorldId.Pluto) return WorldTheme.PlutoAccent;
            return world == WorldId.Vossk || world == WorldId.Vossk2
                ? WorldTheme.VosskGreenAccent
                : new Color(0.10f, 0.85f, 1.0f);
        }

        private static Color RoofColorFor(WorldId world)
        {
            return WorldTheme.ThemeColor(new Color(0.07f, 0.08f, 0.10f), world);
        }

        private static Color PoleColorFor(WorldId world)
        {
            return WorldTheme.ThemeColor(new Color(0.3f, 0.3f, 0.32f), world);
        }

        // v5: lamps glow cyan (was warm amber).
        private static Color LampColorFor(WorldId world)
        {
            // 2026-12-15 (build #390 — Dune system): accent glow
            if (WorldData.IsGenericPlanetWorld(world)) return WorldTheme.DuneAccent(world);
            // 2026-12-05 (build #147 — Void homeworld): Void lamps
            // glow pink, not cyan/green.
            // 2026-12-05 (build #161 — Void homeworld look):
            // pink again (build #173) — was cyan in #161, like
            // the image's circuits.
            if (world == WorldId.Void)
            {
                return new Color(1.00f, 0.20f, 0.73f);
            }
            // 2026-12-08 (build #257): lamps glow in the world
            // accent colour — blue / yellow / red.
            if (world == WorldId.Nivelian || world == WorldId.Nivelian2)
            {
                return new Color(0.20f, 0.55f, 1.00f);
            }
            if (world == WorldId.Midorian || world == WorldId.Midorian2)
            {
                return new Color(1.00f, 0.85f, 0.15f);
            }
            if (world == WorldId.Pirate || world == WorldId.Pirate2)
            {
                return new Color(1.00f, 0.20f, 0.15f);
            }
            // 2026-12-08 (build #260): lamps glow in the world
            // accent colour — teal / grey / violet / orange / gold
            // / lime / magenta.
            if (world == WorldId.Octopod)
            {
                return new Color(0.20f, 0.85f, 0.90f);
            }
            if (world == WorldId.Grey)
            {
                return new Color(0.85f, 0.85f, 0.85f);
            }
            if (world == WorldId.Bobolian)
            {
                return new Color(0.55f, 0.35f, 1.00f);
            }
            if (world == WorldId.Ceti)
            {
                return new Color(1.00f, 0.65f, 0.20f);
            }
            if (world == WorldId.Leonid)
            {
                return new Color(1.00f, 0.85f, 0.15f);
            }
            if (world == WorldId.Occular)
            {
                return new Color(0.65f, 0.95f, 0.10f);
            }
            if (world == WorldId.OldOnes)
            {
                return new Color(0.90f, 0.35f, 1.00f);
            }
            // 2026-12-08 (build #264): Kaamo lamps glow dark red.
            if (world == WorldId.Kaamo)
            {
                return new Color(0.85f, 0.10f, 0.14f);
            }
            // 2026-12-12 (build #377 — Sol planet worlds): lamps glow in the planet accent.
            if (world == WorldId.Mercury) return WorldTheme.MercuryAccent;
            if (world == WorldId.Venus) return WorldTheme.VenusAccent;
            if (world == WorldId.Jupiter) return WorldTheme.JupiterAccent;
            if (world == WorldId.Saturn) return WorldTheme.SaturnAccent;
            if (world == WorldId.Uranus) return WorldTheme.UranusAccent;
            if (world == WorldId.Neptune) return WorldTheme.NeptuneAccent;
            if (world == WorldId.Pluto) return WorldTheme.PlutoAccent;
            return world == WorldId.Vossk || world == WorldId.Vossk2
                ? new Color(0.20f, 0.95f, 0.45f)
                : new Color(0.20f, 0.90f, 1.0f);
        }

        private static Color SignColorFor(WorldId world)
        {
            // 2026-12-15 (build #390 — Dune system): pale accent
            // (the pale-tint form every other world's sign uses)
            if (WorldData.IsGenericPlanetWorld(world))
            {
                return Color.Lerp(WorldTheme.DuneAccent(world), Color.white, 0.65f);
            }
            // 2026-12-05 (build #147 — Void homeworld): Void signs
            // are pink-white, not ice-blue/green.
            // 2026-12-05 (build #161 — Void homeworld look):
            // pink-white again (build #173) — was ice-cyan in #161,
            // like the image's circuits.
            if (world == WorldId.Void)
            {
                return new Color(1.00f, 0.75f, 0.92f);
            }
            // 2026-12-08 (build #257): signs read in the world
            // accent family — pale blue / pale yellow / pale red.
            if (world == WorldId.Nivelian || world == WorldId.Nivelian2)
            {
                return new Color(0.75f, 0.85f, 1.00f);
            }
            if (world == WorldId.Midorian || world == WorldId.Midorian2)
            {
                return new Color(1.00f, 0.95f, 0.75f);
            }
            if (world == WorldId.Pirate || world == WorldId.Pirate2)
            {
                return new Color(1.00f, 0.75f, 0.75f);
            }
            // 2026-12-08 (build #260): signs read in the world
            // accent family — pale teal / pale grey / pale violet
            // / pale orange / pale gold / pale lime / pale magenta.
            if (world == WorldId.Octopod)
            {
                return new Color(0.75f, 0.95f, 1.00f);
            }
            if (world == WorldId.Grey)
            {
                return new Color(0.90f, 0.90f, 0.90f);
            }
            if (world == WorldId.Bobolian)
            {
                return new Color(0.85f, 0.78f, 1.00f);
            }
            if (world == WorldId.Ceti)
            {
                return new Color(1.00f, 0.88f, 0.70f);
            }
            if (world == WorldId.Leonid)
            {
                return new Color(1.00f, 0.93f, 0.70f);
            }
            if (world == WorldId.Occular)
            {
                return new Color(0.88f, 1.00f, 0.70f);
            }
            if (world == WorldId.OldOnes)
            {
                return new Color(0.95f, 0.78f, 1.00f);
            }
            // 2026-12-08 (build #264): Kaamo signs read pale red.
            if (world == WorldId.Kaamo)
            {
                return new Color(1.00f, 0.80f, 0.80f);
            }
            // 2026-12-12 (build #377 — Sol planet worlds): signs read pale planet accent.
            if (world == WorldId.Mercury) return new Color(0.90f, 0.85f, 0.80f);
            if (world == WorldId.Venus) return new Color(1.00f, 0.95f, 0.82f);
            if (world == WorldId.Jupiter) return new Color(1.00f, 0.88f, 0.75f);
            if (world == WorldId.Saturn) return new Color(1.00f, 0.95f, 0.85f);
            if (world == WorldId.Uranus) return new Color(0.80f, 0.97f, 1.00f);
            if (world == WorldId.Neptune) return new Color(0.75f, 0.82f, 1.00f);
            if (world == WorldId.Pluto) return new Color(0.92f, 0.95f, 1.00f);
            return world == WorldId.Vossk || world == WorldId.Vossk2
                ? new Color(0.75f, 1.0f, 0.80f)
                : new Color(0.75f, 0.95f, 1.0f);
        }

        // v5: garage bodies are dark gunmetal for all towns; town
        // identity is the neon trim (NeonColor), not the body.
        private static Color GarageColor(TownId town)
        {
            return new Color(0.15f, 0.17f, 0.21f);
        }

        // v5: neon accent per town — Dusthaven cyan, IronFlats violet,
        // Rustport amber.
        // 2026-11-30 (Jesse: new towns in the five new regions): one
        // distinct accent per new town — Timberfall leaf green,
        // Goldfield gold, Canopy jade teal, Frostholm ice blue-white,
        // Stonepeak magenta-rose.
        private static Color NeonColor(TownId town)
        {
            // 2026-12-15 (build #390 — Dune system): accent neon
            // for every Dune town (ground + stations alike).
            if (WorldData.IsGenericPlanetWorld(WorldData.WorldOf(town)))
            {
                return WorldTheme.DuneAccent(WorldData.WorldOf(town));
            }
            // 2026-12-02 (galaxy map, build 21 — Vossk green
            // theme): every Vossk town's neon is the accent green
            // — the homeworld reads as one faction, not eight.
            if (WorldData.WorldOf(town) == WorldId.Vossk || WorldData.WorldOf(town) == WorldId.Vossk2)
            {
                return WorldTheme.VosskGreenAccent;
            }
            // 2026-12-05 (build #147 — Void homeworld): every Void
            // town's neon is the accent pink, same one-faction rule.
            // 2026-12-05 (build #161 — Void homeworld look):
            // pink again (build #173) — was cyan in #161, like
            // the image's circuits.
            if (WorldData.WorldOf(town) == WorldId.Void)
            {
                return WorldTheme.VoidPinkGlow;
            }
            // 2026-12-08 (build #257): every new-world town's neon
            // is its world accent — the homeworld reads as one
            // faction, not eight (sixteen for Pirate), same
            // one-faction rule as Vossk/Void.
            if (WorldData.WorldOf(town) == WorldId.Nivelian || WorldData.WorldOf(town) == WorldId.Nivelian2)
            {
                return WorldTheme.NivelianBlueAccent;
            }
            if (WorldData.WorldOf(town) == WorldId.Midorian || WorldData.WorldOf(town) == WorldId.Midorian2)
            {
                return WorldTheme.MidorianYellowAccent;
            }
            if (WorldData.WorldOf(town) == WorldId.Pirate || WorldData.WorldOf(town) == WorldId.Pirate2)
            {
                return WorldTheme.PirateRedAccent;
            }
            // 2026-12-08 (build #260): every new-world town's neon
            // is its world accent — the homeworld reads as one
            // faction, not eight, same one-faction rule as
            // Vossk/Void/#257.
            if (WorldData.WorldOf(town) == WorldId.Octopod)
            {
                return WorldTheme.OctopodTealAccent;
            }
            if (WorldData.WorldOf(town) == WorldId.Grey)
            {
                return WorldTheme.GreyAccent;
            }
            if (WorldData.WorldOf(town) == WorldId.Bobolian)
            {
                return WorldTheme.BobolianVioletAccent;
            }
            if (WorldData.WorldOf(town) == WorldId.Ceti)
            {
                return WorldTheme.CetiOrangeAccent;
            }
            if (WorldData.WorldOf(town) == WorldId.Leonid)
            {
                return WorldTheme.LeonidGoldAccent;
            }
            if (WorldData.WorldOf(town) == WorldId.Occular)
            {
                return WorldTheme.OccularLimeAccent;
            }
            if (WorldData.WorldOf(town) == WorldId.OldOnes)
            {
                return WorldTheme.OldOnesMagentaAccent;
            }
            if (WorldData.WorldOf(town) == WorldId.Kaamo)
            {
                return WorldTheme.KaamoDarkRedAccent;
            }
            // 2026-12-12 (build #377 — Sol planet worlds): neon is the planet accent.
            if (WorldData.WorldOf(town) == WorldId.Mercury) return WorldTheme.MercuryAccent;
            if (WorldData.WorldOf(town) == WorldId.Venus) return WorldTheme.VenusAccent;
            if (WorldData.WorldOf(town) == WorldId.Jupiter) return WorldTheme.JupiterAccent;
            if (WorldData.WorldOf(town) == WorldId.Saturn) return WorldTheme.SaturnAccent;
            if (WorldData.WorldOf(town) == WorldId.Uranus) return WorldTheme.UranusAccent;
            if (WorldData.WorldOf(town) == WorldId.Neptune) return WorldTheme.NeptuneAccent;
            if (WorldData.WorldOf(town) == WorldId.Pluto) return WorldTheme.PlutoAccent;
            switch (town)
            {
                case TownId.Dusthaven: return new Color(0.05f, 0.70f, 0.90f);
                case TownId.IronFlats: return new Color(0.45f, 0.30f, 0.85f);
                case TownId.Rustport: return new Color(0.90f, 0.50f, 0.15f);
                case TownId.Timberfall: return new Color(0.15f, 0.75f, 0.30f);
                case TownId.Goldfield: return new Color(0.95f, 0.80f, 0.15f);
                case TownId.Canopy: return new Color(0.10f, 0.90f, 0.45f);
                case TownId.Frostholm: return new Color(0.75f, 0.90f, 1.00f);
                case TownId.Stonepeak: return new Color(0.90f, 0.25f, 0.60f);
                default: return new Color(0.05f, 0.70f, 0.90f);
            }
        }

        // 2026-11-30 model replacement (Jesse: replace code-written
        // primitive models with real downloaded 3D models): the ring
        // towers, garage light poles and rooftop/terrace trees are real
        // low-poly models staged under Resources/Buildings/ (unit cubes
        // centred at the origin, so the existing tower matrix math —
        // centre at y + h/2, scale (w, h, d) — works unchanged).
        // One combined mesh per (model part, material) for ALL towns.
        //
        // Variants (taperIdx picks the model, not a taper):
        //   0 = Apartment Block (vinish.dev, CC BY 4.0) — brick 6-floor
        //       block, full footprint, so it keeps the full procedural
        //       trim (belts/mullions/cap/neon/roof/base, taper 1.0).
        //   1 = Office Tower (vinish.dev, CC BY 4.0) — glass tower with
        //       its own lobby, white floor bands, rooftop plant, antenna
        //       + red beacon; stepped shaft, so body-only (belts sized
        //       to the full footprint would float around the set-back
        //       shaft).
        //   2 = Poly Skyscraper (Poly by Google, CC-BY 3.0) — textured
        //       stepped tower with window grids + spire; body-only.
        // The hero twisting tower stays procedural (no twisting-glass
        // model match found) and keeps the tapered-box lists.
        private sealed class ModelLists
        {
            public List<Matrix4x4>[,] Glass = new List<Matrix4x4>[3, 2];
            public List<Matrix4x4>[] White = new List<Matrix4x4>[2];
            public List<Matrix4x4>[] Accent = new List<Matrix4x4>[2];
            public List<Matrix4x4> PolyTower = new List<Matrix4x4>();
            public List<Matrix4x4> LampPole = new List<Matrix4x4>();
            public List<Matrix4x4> LampGlow = new List<Matrix4x4>();
            public List<Matrix4x4> TreeGreen = new List<Matrix4x4>();
            public List<Matrix4x4> TreeTrunk = new List<Matrix4x4>();
            // 2026-12-05 build 124: Vossk ring buildings + hero
            // segments as GoF2 Vossk station instances — one list per
            // station part (base / emissive / lights_add), all three
            // sharing the same matrices, so the three combined meshes
            // align exactly. Only filled in Vossk, only when the
            // station meshes loaded (see LoadStationModels).
            // 2026-12-13 (v373 piece A): Jesse's Terran buildings.
            // Ring lists hold the 6,000-tri LOD matrices (town ring
            // towers), infill lists the 150-tri LOD (Eden Prime
            // two-pass city infill), TerranInfillCollider the same
            // infill matrices per taper for the tapered-box
            // collider. Only filled in Terran, only when the Terran
            // meshes loaded (see LoadTerranBuildingModels).
            public List<Matrix4x4> TerranTall = new List<Matrix4x4>();
            public List<Matrix4x4> TerranSmall = new List<Matrix4x4>();
            public List<Matrix4x4> TerranTallInfill = new List<Matrix4x4>();
            public List<Matrix4x4> TerranSmallInfill = new List<Matrix4x4>();
            public List<Matrix4x4>[] TerranInfillCollider = new List<Matrix4x4>[3];

            public List<Matrix4x4> VosskStationBase = new List<Matrix4x4>();
            public List<Matrix4x4> VosskStationEmissive = new List<Matrix4x4>();
            public List<Matrix4x4> VosskStationLights = new List<Matrix4x4>();

            public ModelLists()
            {
                for (int t = 0; t < 3; t++)
                {
                    for (int g = 0; g < 2; g++)
                    {
                        Glass[t, g] = new List<Matrix4x4>();
                    }
                }
                for (int i = 0; i < 2; i++)
                {
                    White[i] = new List<Matrix4x4>();
                    Accent[i] = new List<Matrix4x4>();
                }
                for (int i = 0; i < 3; i++)
                {
                    TerranInfillCollider[i] = new List<Matrix4x4>();
                }
            }
        }

        // Staged model meshes (loaded once per BuildTownsForWorld call).
        private static Mesh apartmentGlassMesh;
        private static Mesh apartmentWhiteMesh;
        private static Mesh apartmentBrickMesh;
        private static Mesh officeGlassMesh;
        private static Mesh officeWhiteMesh;
        private static Mesh officeRedMesh;
        private static Mesh polyTowerMesh;
        private static Mesh streetLampPoleMesh;
        private static Mesh streetLampGlowMesh;
        private static Mesh parkTreeGreenMesh;
        private static Mesh parkTreeTrunkMesh;

        // 2026-12-05 build 124: the GoF2 Vossk station meshes
        // (Resources/Stations/). Loaded SEPARATELY from
        // LoadBuildingModels on purpose: a missing station mesh must
        // never break the Terran cities — it only falls the Vossk
        // towns back to the Terran building models.
        private static Mesh vosskStationBaseMesh;
        private static Mesh vosskStationEmissiveMesh;
        private static Mesh vosskStationLightsMesh;

        private static string s_stationMeshLoaded;
        private static bool LoadStationModels(string station = "VosskStation")
        {
            if (s_stationMeshLoaded == station && vosskStationBaseMesh != null)
            {
                return true;
            }
            s_stationMeshLoaded = station;
            vosskStationBaseMesh = LoadBuildingMesh("Stations/" + station);
            vosskStationEmissiveMesh = LoadBuildingMesh("Stations/" + station + "_Emissive");
            vosskStationLightsMesh = LoadBuildingMesh("Stations/" + station + "_LightsAdd");
            return vosskStationBaseMesh != null && vosskStationEmissiveMesh != null
                && vosskStationLightsMesh != null;
        }

        private static Mesh LoadBuildingMesh(string path)
        {
            Mesh mesh = Resources.Load<Mesh>(path);
            if (mesh == null)
            {
                Debug.LogWarning("[TownBuilder] Building mesh not found at Resources/" + path + " — city falls back to procedural towers.");
            }
            return mesh;
        }

        // Loads every staged building/prop mesh. False if ANY is
        // missing — the whole city then falls back to the old
        // tapered-box towers / cylinder poles / cone trees, so a
        // missing asset can never break the build.
        private static bool LoadBuildingModels()
        {
            apartmentGlassMesh = LoadBuildingMesh("Buildings/ApartmentBlock/ApartmentBlock_Glass");
            apartmentWhiteMesh = LoadBuildingMesh("Buildings/ApartmentBlock/ApartmentBlock_White");
            apartmentBrickMesh = LoadBuildingMesh("Buildings/ApartmentBlock/ApartmentBlock_Brick");
            officeGlassMesh = LoadBuildingMesh("Buildings/OfficeTower/OfficeTower_Glass");
            officeWhiteMesh = LoadBuildingMesh("Buildings/OfficeTower/OfficeTower_White");
            officeRedMesh = LoadBuildingMesh("Buildings/OfficeTower/OfficeTower_Red");
            polyTowerMesh = LoadBuildingMesh("Buildings/PolySkyscraper/PolySkyscraper_Tower");
            streetLampPoleMesh = LoadBuildingMesh("Buildings/StreetLamp/StreetLamp_Pole");
            streetLampGlowMesh = LoadBuildingMesh("Buildings/StreetLamp/StreetLamp_Glow");
            parkTreeGreenMesh = LoadBuildingMesh("Buildings/ParkTree/ParkTree_Green");
            parkTreeTrunkMesh = LoadBuildingMesh("Buildings/ParkTree/ParkTree_Trunk");
            return apartmentGlassMesh != null && apartmentWhiteMesh != null && apartmentBrickMesh != null
                && officeGlassMesh != null && officeWhiteMesh != null && officeRedMesh != null
                && polyTowerMesh != null && streetLampPoleMesh != null && streetLampGlowMesh != null
                && parkTreeGreenMesh != null && parkTreeTrunkMesh != null;
        }

        // 2026-12-13 (v373 piece A): Jesse's Terran building
        // meshes (Resources/Buildings/TerranSkyscraper/ +
        // TerranSmallBuilding/), ring LOD + infill LOD each.
        // Loaded SEPARATELY from LoadBuildingModels on purpose,
        // like the Vossk station meshes: a missing Terran mesh
        // falls Terran back to the old Apartment / Office / Poly
        // ring models + tapered-box infill, and never affects
        // any other world.
        private static Mesh terranSkyscraperMesh;
        private static Mesh terranSkyscraperInfillMesh;
        private static Mesh terranSmallBuildingMesh;
        private static Mesh terranSmallBuildingInfillMesh;

        // Build #385 (Jesse: STILL old blue infill blocks on
        // Earth/Eden, only hero spire): the imported-mesh
        // path kept failing on device (useTerranBuildings
        // false -> tapered blue infill + warm bands in his
        // screenshots), so the geometry no longer depends
        // on Unity's OBJ importer at all. The same OBJ
        // files are staged as .txt TextAssets and parsed
        // here (v/vt/vn/f, fan triangulation); the parsed
        // mesh is readable by construction. Importer mesh
        // is only a fallback if a TextAsset is missing.
        private static Mesh LoadTerranMesh(string path)
        {
            // Build #386: .txt must NOT share .obj Resources path.
            TextAsset text = Resources.Load<TextAsset>(path + "Text");
            if (text != null)
            {
                Mesh parsed = ParseObjMesh(text.text, path);
                if (parsed != null)
                {
                    return parsed;
                }
            }
            return LoadBuildingMesh(path);
        }

        private static Mesh ParseObjMesh(string obj, string label)
        {
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector3> outVerts = new List<Vector3>();
            List<Vector2> outUvs = new List<Vector2>();
            List<Vector3> outNormals = new List<Vector3>();
            List<int> tris = new List<int>();
            System.Globalization.CultureInfo inv =
                System.Globalization.CultureInfo.InvariantCulture;
            string[] lines = obj.Split('\n');
            for (int li = 0; li < lines.Length; li++)
            {
                string line = lines[li].Trim();
                if (line.Length < 2)
                {
                    continue;
                }
                string[] parts = line.Split(new char[] { ' ', '\t' },
                    System.StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0)
                {
                    continue;
                }
                float a, b, c;
                if (parts[0] == "v" && parts.Length >= 4
                    && float.TryParse(parts[1], System.Globalization.NumberStyles.Float, inv, out a)
                    && float.TryParse(parts[2], System.Globalization.NumberStyles.Float, inv, out b)
                    && float.TryParse(parts[3], System.Globalization.NumberStyles.Float, inv, out c))
                {
                    verts.Add(new Vector3(a, b, c));
                }
                else if (parts[0] == "vt" && parts.Length >= 3
                    && float.TryParse(parts[1], System.Globalization.NumberStyles.Float, inv, out a)
                    && float.TryParse(parts[2], System.Globalization.NumberStyles.Float, inv, out b))
                {
                    uvs.Add(new Vector2(a, b));
                }
                else if (parts[0] == "vn" && parts.Length >= 4
                    && float.TryParse(parts[1], System.Globalization.NumberStyles.Float, inv, out a)
                    && float.TryParse(parts[2], System.Globalization.NumberStyles.Float, inv, out b)
                    && float.TryParse(parts[3], System.Globalization.NumberStyles.Float, inv, out c))
                {
                    normals.Add(new Vector3(a, b, c));
                }
                else if (parts[0] == "f" && parts.Length >= 4)
                {
                    int[] face = new int[parts.Length - 1];
                    bool ok = true;
                    for (int i = 1; i < parts.Length; i++)
                    {
                        string[] idx = parts[i].Split('/');
                        int vi;
                        if (!int.TryParse(idx[0], out vi))
                        {
                            ok = false;
                            break;
                        }
                        if (vi < 0)
                        {
                            vi = verts.Count + vi + 1;
                        }
                        if (vi < 1 || vi > verts.Count)
                        {
                            ok = false;
                            break;
                        }
                        int ti = 0;
                        int ni = 0;
                        if (idx.Length > 1)
                        {
                            int.TryParse(idx[1], out ti);
                        }
                        if (idx.Length > 2)
                        {
                            int.TryParse(idx[2], out ni);
                        }
                        face[i - 1] = outVerts.Count;
                        outVerts.Add(verts[vi - 1]);
                        outUvs.Add(ti >= 1 && ti <= uvs.Count ? uvs[ti - 1] : Vector2.zero);
                        outNormals.Add(ni >= 1 && ni <= normals.Count
                            ? normals[ni - 1] : Vector3.up);
                    }
                    if (!ok)
                    {
                        continue;
                    }
                    for (int i = 1; i + 1 < face.Length; i++)
                    {
                        tris.Add(face[0]);
                        tris.Add(face[i]);
                        tris.Add(face[i + 1]);
                    }
                }
            }
            if (outVerts.Count < 3 || tris.Count < 3)
            {
                Debug.LogWarning("[TownBuilder] " + label
                    + " OBJ text parse empty — importer fallback.");
                return null;
            }
            Mesh mesh = new Mesh();
            mesh.name = label;
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = outVerts.ToArray();
            mesh.uv = outUvs.ToArray();
            mesh.normals = outNormals.ToArray();
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            Debug.Log("[TownBuilder] " + label + " parsed from OBJ text: "
                + outVerts.Count + " verts / " + (tris.Count / 3) + " tris.");
            return mesh;
        }

        private static bool LoadTerranBuildingModels()
        {
            terranSkyscraperMesh = LoadTerranMesh("Buildings/TerranSkyscraper/TerranSkyscraper");
            terranSkyscraperInfillMesh = LoadTerranMesh("Buildings/TerranSkyscraper/TerranSkyscraperInfill");
            terranSmallBuildingMesh = LoadTerranMesh("Buildings/TerranSmallBuilding/TerranSmallBuilding");
            terranSmallBuildingInfillMesh = LoadTerranMesh("Buildings/TerranSmallBuilding/TerranSmallBuildingInfill");
            // Build #383: non-null is NOT enough — in v373/v374
            // the meshes loaded (the old buildings were
            // suppressed) yet nothing rendered, while the
            // separate tapered-box colliders stayed live. A
            // mesh that is unreadable (CombineMeshes then
            // yields an empty mesh), empty, or degenerate must
            // fall Terran back to the old visible Apartment /
            // Office / Poly buildings + tapered infill, never
            // to invisible buildings with colliders. Scale /
            // pivot surprises are salvaged instead: the
            // manual combine normalises from the mesh bounds
            // (PropMeshUtil.CreateTerranCombined). The log
            // line records the on-device import state either
            // way, so a still-invisible report can be pinned
            // to readable/verts/bounds instead of guessed at.
            return TerranMeshUsable(terranSkyscraperMesh, "TerranSkyscraper")
                && TerranMeshUsable(terranSkyscraperInfillMesh, "TerranSkyscraperInfill")
                && TerranMeshUsable(terranSmallBuildingMesh, "TerranSmallBuilding")
                && TerranMeshUsable(terranSmallBuildingInfillMesh, "TerranSmallBuildingInfill");
        }

        private static bool TerranMeshUsable(Mesh mesh, string label)
        {
            if (mesh == null)
            {
                Debug.LogWarning("[TownBuilder] " + label + " mesh null — Terran keeps old buildings.");
                return false;
            }
            long indices = 0;
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                indices += mesh.GetIndexCount(sub);
            }
            Vector3 size = mesh.bounds.size;
            bool usable = mesh.isReadable && mesh.vertexCount >= 3 && indices >= 3
                && size.x > 1e-5f && size.y > 1e-5f && size.z > 1e-5f
                && !float.IsNaN(size.x) && !float.IsNaN(size.y) && !float.IsNaN(size.z);
            Debug.Log("[TownBuilder] " + label + " mesh: readable " + mesh.isReadable
                + ", verts " + mesh.vertexCount + ", tris " + (indices / 3)
                + ", bounds size " + size + " centre " + mesh.bounds.center
                + (usable ? "." : " — UNUSABLE, Terran keeps old buildings."));
            return usable;
        }

        private static TownBuilder instance;

        private void Awake()
        {
            instance = this;
            BuildTownsForWorld(WorldId.Terran, transform, "");
        }

        // 2026-12-02 (galaxy map, build 17 — Vossk copy): builds
        // the eight Vossk ground towns (same builder, same palette
        // — the green theme is build 5). Idempotent; called by
        // VosskWorld.EnsureBuilt on first travel (build 3), never
        // at startup.
        // 2026-12-05 build 124: the Vossk towns are NO LONGER a
        // Terran copy — their buildings are the GoF2 Vossk station
        // mesh (base + emissive + lights) with the station texture.
        // Layouts, positions, lamps, trees and the garage are
        // unchanged; only the building bodies change, in Vossk only.
        private static bool s_vosskBuilt;
        public static void EnsureVossk()
        {
            if (s_vosskBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureVossk before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderVossk");
            instance.BuildTownsForWorld(WorldId.Vossk, go.transform, "Vossk");
            s_vosskBuilt = true;
        }

        // 2026-12-05 (build #147 — Void homeworld): builds the eight
        // Void ground towns + the Void SkyStation as a CYBERNETIC
        // CITY. Idempotent; called by VoidWorld.EnsureBuilt on first
        // travel (build 3), never at startup. Same builder, same
        // layouts as Terran/Vossk (GroundTownsFor(Void) + TownPos
        // already route +40,000 m X) — only the palette changes:
        // the existing building models (Apartment / Office / Poly)
        // + the procedural hero spire re-skinned through the Void
        // branches of the WorldMaterials For(world) methods (dark
        // purple-black glass, pink emissive windows / neon / lamps /
        // beacons), pink garage neon, no terrace trees.
        //
        // Why NOT the #124 Vossk pattern (GoF2 station mesh as the
        // building body): no Void station mesh exists in-tree — the
        // only station meshes staged under Resources/Stations/ are
        // Binon and Vossk — and no downloads are allowed for this
        // build, so there is no Void station mesh to instance. The
        // re-skinned Terran models keep the city reading as a
        // cybernetic city (dark metal + pink glow) instead of a
        // Terran town tinted pink, with zero new assets.
        private static bool s_voidBuilt;
        public static void EnsureVoid()
        {
            if (s_voidBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureVoid before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderVoid");
            instance.BuildTownsForWorld(WorldId.Void, go.transform, "Void");
            instance.BuildVoidSkyStation(go.transform);
            s_voidBuilt = true;
        }

        // 2026-12-06 (build #186 — Martian Prime): builds the
        // eight Mars ground towns from the low-poly Mars outpost
        // GLB + the Mars SkyStation. Idempotent; called by
        // MarsWorld.EnsureBuilt on first travel (build 3), never
        // at startup. NOT BuildTownsForWorld: the glass-tower /
        // city pipeline is wrong for Mars (no towers, no terrace
        // trees, no neon — the outpost IS the town), and the
        // neonByTown length-66 array would index out of range
        // for the Mars town ids (66-87) anyway. Same layouts as
        // Terran/Vossk (GroundTownsFor(Mars) + TownPos already
        // route +60,000 m X); only the town bodies change: one
        // outpost instance per town, scaled x3.75 (90 m across,
        // astronauts ~1.8 m), centred on the town centre, rotated
        // townIdx x 45 deg. The garage shelter + zone use the
        // exact BuildTown placement math (GarageCentre2D /
        // ArriveDir / 12 m setback / 25 m zone). Stars
        // are the shared builders at the Mars offset.
        private static bool s_marsBuilt;
        public static void EnsureMars()
        {
            if (s_marsBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureMars before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderMars");
            instance.BuildMarsTowns(go.transform);
            instance.BuildMarsSkyStation(go.transform);
            s_marsBuilt = true;
        }

        // 2026-12-08 (build #257): sky-station display names are
        // PROPOSALS, not Jesse's words — Nivelian "Azzura",
        // Midorian "Aurea", Pirate "The Crow's Nest". Recorded here
        // so each name lives in one place; the display-name owners
        // (MissionData / GarageUI / TargetLockSystem) read them
        // from here when they wire the names.
        public const string NivelianSkyStationName = "Azzura";
        public const string MidorianSkyStationName = "Aurea";
        public const string PirateSkyStationName = "The Crow's Nest";
        // 2026-12-09 (build #307): the four copy worlds reuse
        // their source world's sky-station display name — Vossk2
        // "Bak W'ok" (the Vossk name, MissionData.cs:344),
        // Nivelian2 "Azzura", Midorian2 "Aurea", Pirate2
        // "The Crow's Nest".
        public const string Vossk2SkyStationName = "Bak W'ok";
        public const string Nivelian2SkyStationName = "Azzura";
        public const string Midorian2SkyStationName = "Aurea";
        public const string Pirate2SkyStationName = "The Crow's Nest";
        // 2026-12-08 (build #260): the seven new sky-station
        // display names (design #260 §5.2 — Octopod "Apocce" and
        // Leonid "Edzoe VIII" are grounded lore names; the rest
        // are the task brief's names). Recorded here so each name
        // lives in one place; the display-name owners
        // (MissionData / GarageUI / TargetLockSystem) read them
        // from here when they wire the names.
        public const string OctopodSkyStationName = "Apocce";
        public const string GreySkyStationName = "Torus Orbital";
        public const string BobolianSkyStationName = "Zoboon Orbital";
        public const string CetiSkyStationName = "Koiss Orbital";
        public const string LeonidSkyStationName = "Edzoe VIII";
        public const string OccularSkyStationName = "Ocula Orbital";
        public const string OldOnesSkyStationName = "Old Ones Station";
        public const string KaamoSkyStationName = "The House";
        // 2026-12-12 (build #377 — Sol planet worlds): sky-station names (SPEC).
        public const string MercurySkyStationName = "Hermes Ring";
        public const string VenusSkyStationName = "Hesperus Ring";
        public const string JupiterSkyStationName = "Red Spot Station";
        public const string SaturnSkyStationName = "Ring Station";
        public const string UranusSkyStationName = "Miranda Ring";
        public const string NeptuneSkyStationName = "Triton Ring";
        public const string PlutoSkyStationName = "Charon Ring";

        // 2026-12-08 (build #257 — Nivelian Home World): builds
        // the eight Nivelian ground towns (same builder, same
        // layouts as Terran/Vossk — GroundTownsFor(Nivelian) +
        // TownPos already route +80,000 m X) + the Nivelian
        // SkyStation. Idempotent; called by NivelianWorld.
        // EnsureBuilt on first travel, never at startup. NO mine,
        // NO stunt area, NO Target Range — the new worlds get none
        // (design §11); the mine towns stay dormant in Enums.cs.
        private static bool s_nivelianBuilt;
        public static void EnsureNivelian()
        {
            if (s_nivelianBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureNivelian before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderNivelian");
            instance.BuildTownsForWorld(WorldId.Nivelian, go.transform, "Nivelian");
            instance.BuildNivelianSkyStation(go.transform);
            s_nivelianBuilt = true;
        }

        // 2026-12-08 (build #257 — Midorian Planet): builds the
        // eight Midorian ground towns + the Midorian SkyStation,
        // same pattern as EnsureNivelian (+100,000 m X). No mine,
        // no stunt area, no Target Range.
        private static bool s_midorianBuilt;
        public static void EnsureMidorian()
        {
            if (s_midorianBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureMidorian before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderMidorian");
            instance.BuildTownsForWorld(WorldId.Midorian, go.transform, "Midorian");
            instance.BuildMidorianSkyStation(go.transform);
            s_midorianBuilt = true;
        }

        // 2026-12-08 (build #257 — Pirate Home World): builds the
        // SIXTEEN Pirate ground towns (Jesse, 2026-12-08 01:02 EST
        // — the 8 alternate pirate names each get a new town +
        // hangar) + the Pirate SkyStation, same pattern
        // (+120,000 m X). No mine, no stunt area, no Target Range.
        private static bool s_pirateBuilt;
        public static void EnsurePirate()
        {
            if (s_pirateBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsurePirate before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderPirate");
            instance.BuildTownsForWorld(WorldId.Pirate, go.transform, "Pirate");
            instance.BuildPirateSkyStation(go.transform);
            s_pirateBuilt = true;
        }

        // 2026-12-08 (build #260 — Octopod Home World): builds the
        // eight Octopod ground towns (Jinetali, Octavia, Inkara, Tentara, Cephala, Krakara, Nautila, Abyssa) + the
        // Octopod SkyStation "Apocce", same pattern as
        // EnsureNivelian (+140,000 m X). No mine, no stunt
        // area, no Target Range.
        private static bool s_octopodBuilt;
        public static void EnsureOctopod()
        {
            if (s_octopodBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureOctopod before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderOctopod");
            instance.BuildTownsForWorld(WorldId.Octopod, go.transform, "Octopod");
            instance.BuildOctopodSkyStation(go.transform);
            s_octopodBuilt = true;
        }

        // 2026-12-08 (build #260 — Grey Home World): builds the
        // eight Grey ground towns (Torus, Khador, Feknor, Netor, Zeta, Roswell, Greya, Saucer) + the
        // Grey SkyStation "Torus Orbital", same pattern as
        // EnsureNivelian (+160,000 m X). No mine, no stunt
        // area, no Target Range.
        private static bool s_greyBuilt;
        public static void EnsureGrey()
        {
            if (s_greyBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureGrey before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderGrey");
            instance.BuildTownsForWorld(WorldId.Grey, go.transform, "Grey");
            instance.BuildGreySkyStation(go.transform);
            s_greyBuilt = true;
        }

        // 2026-12-08 (build #260 — Bobolian Home World): builds the
        // eight Bobolian ground towns (Zoboon, Jakk, Umnar, Bobolia, Trada, Bazaar, Grumpa, Mercha) + the
        // Bobolian SkyStation "Zoboon Orbital", same pattern as
        // EnsureNivelian (+180,000 m X). No mine, no stunt
        // area, no Target Range.
        private static bool s_bobolianBuilt;
        public static void EnsureBobolian()
        {
            if (s_bobolianBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureBobolian before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderBobolian");
            instance.BuildTownsForWorld(WorldId.Bobolian, go.transform, "Bobolian");
            instance.BuildBobolianSkyStation(go.transform);
            s_bobolianBuilt = true;
        }

        // 2026-12-08 (build #260 — Ceti Home World): builds the
        // eight Ceti ground towns (Koiss, Hydra, Whala, Cetia, Coral, Pearl, Tidea, Marina) + the
        // Ceti SkyStation "Koiss Orbital", same pattern as
        // EnsureNivelian (+200,000 m X). No mine, no stunt
        // area, no Target Range.
        private static bool s_cetiBuilt;
        public static void EnsureCeti()
        {
            if (s_cetiBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureCeti before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderCeti");
            instance.BuildTownsForWorld(WorldId.Ceti, go.transform, "Ceti");
            instance.BuildCetiSkyStation(go.transform);
            s_cetiBuilt = true;
        }

        // 2026-12-08 (build #260 — Leonid Home World): builds the
        // eight Leonid ground towns (Lion, Tiger, Leopard, Jaguar, Cheetah, Panther, Lynx, Puma) + the
        // Leonid SkyStation "Edzoe VIII", same pattern as
        // EnsureNivelian (+220,000 m X). No mine, no stunt
        // area, no Target Range.
        private static bool s_leonidBuilt;
        public static void EnsureLeonid()
        {
            if (s_leonidBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureLeonid before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderLeonid");
            instance.BuildTownsForWorld(WorldId.Leonid, go.transform, "Leonid");
            instance.BuildLeonidSkyStation(go.transform);
            s_leonidBuilt = true;
        }

        // 2026-12-08 (build #260 — Occular Home World): builds the
        // eight Occular ground towns (Ocula, Iris, Pupil, Retina, Optica, Lens, Vista, Gaze) + the
        // Occular SkyStation "Ocula Orbital", same pattern as
        // EnsureNivelian (+240,000 m X). No mine, no stunt
        // area, no Target Range.
        private static bool s_occularBuilt;
        public static void EnsureOccular()
        {
            if (s_occularBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureOccular before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderOccular");
            instance.BuildTownsForWorld(WorldId.Occular, go.transform, "Occular");
            instance.BuildOccularSkyStation(go.transform);
            s_occularBuilt = true;
        }

        // 2026-12-08 (build #260 — OldOnes Home World): builds the
        // eight OldOnes ground towns (Citadel, Relic, Elder, Monolith, Cache, Precursor, Ruin, Ancient) + the
        // OldOnes SkyStation "Old Ones Station", same pattern as
        // EnsureNivelian (+260,000 m X). No mine, no stunt
        // area, no Target Range.
        private static bool s_oldOnesBuilt;
        public static void EnsureOldOnes()
        {
            if (s_oldOnesBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureOldOnes before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderOldOnes");
            instance.BuildTownsForWorld(WorldId.OldOnes, go.transform, "OldOnes");
            instance.BuildOldOnesSkyStation(go.transform);
            s_oldOnesBuilt = true;
        }

        // 2026-12-08 (build #264 — Kaamo World): builds the
        // eight Kaamo ground towns (Jackpot, Roulette, Blackjack, High Roller, Monte Carlo, Neon Row,
        // Double Down, Snake Eyes) + the Kaamo SkyStation "The House", same pattern as
        // EnsureOldOnes (+280,000 m X). No mine, no stunt
        // area, no Target Range.
        private static bool s_kaamoBuilt;
        public static void EnsureKaamo()
        {
            if (s_kaamoBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureKaamo before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderKaamo");
            instance.BuildTownsForWorld(WorldId.Kaamo, go.transform, "Kaamo");
            instance.BuildKaamoSkyStation(go.transform);
            s_kaamoBuilt = true;
        }

        // 2026-12-08 (build #266 — Water World): builds the
        // Water World towns — which are NO ground towns at all
        // (design §5.3: the entire planet is water, all 19 towns
        // are underwater stations). BuildTownsForWorld loops
        // GroundTownsFor(Water), which is EMPTY by design
        // (WorldData marker WaterNoLand), so this builds only the
        // shared sky pieces — stars over the ocean — and
        // no town geometry, no sky station (the SkyStation slot
        // 359 is the Shoal underwater station instead). The 19
        // underwater stations are built by OceanStations.
        // EnsureWater (the WaterWorld stations step). Idempotent;
        // called by WaterWorld.EnsureBuilt on first travel, never
        // at startup.
        private static bool s_waterBuilt;
        public static void EnsureWater()
        {
            if (s_waterBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureWater before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderWater");
            instance.BuildTownsForWorld(WorldId.Water, go.transform, "Water");
            s_waterBuilt = true;
        }

        // 2026-12-09 (build #307 — Vossk2 duplicate world): builds
        // the Vossk2 ground towns (same builder, same layouts as
        // Vossk — GroundTownsFor(Vossk2) + TownPos already route
        // +320,000 m X) + the Vossk2 SkyStation "Bak W'ok".
        // Idempotent; called by Vossk2World.EnsureBuilt on first
        // travel, never at startup. NO mine, NO stunt area, NO
        // Target Range, NO moon — the 10-step shape.
        private static bool s_vossk2Built;
        public static void EnsureVossk2()
        {
            if (s_vossk2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureVossk2 before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderVossk2");
            instance.BuildTownsForWorld(WorldId.Vossk2, go.transform, "Vossk2");
            instance.BuildVossk2SkyStation(go.transform);
            s_vossk2Built = true;
        }

        // 2026-12-09 (build #307 — Nivelian2 duplicate world):
        // same pattern as EnsureNivelian, at +340,000 m X, with
        // the Nivelian2 SkyStation "Azzura".
        private static bool s_nivelian2Built;
        public static void EnsureNivelian2()
        {
            if (s_nivelian2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureNivelian2 before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderNivelian2");
            instance.BuildTownsForWorld(WorldId.Nivelian2, go.transform, "Nivelian2");
            instance.BuildNivelian2SkyStation(go.transform);
            s_nivelian2Built = true;
        }

        // 2026-12-09 (build #307 — Midorian2 duplicate world):
        // same pattern as EnsureMidorian, at +360,000 m X, with
        // the Midorian2 SkyStation "Aurea".
        private static bool s_midorian2Built;
        public static void EnsureMidorian2()
        {
            if (s_midorian2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureMidorian2 before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderMidorian2");
            instance.BuildTownsForWorld(WorldId.Midorian2, go.transform, "Midorian2");
            instance.BuildMidorian2SkyStation(go.transform);
            s_midorian2Built = true;
        }

        // 2026-12-09 (build #307 — Pirate2 duplicate world):
        // same pattern as EnsurePirate, at +380,000 m X, with
        // the Pirate2 SkyStation "The Crow's Nest".
        private static bool s_pirate2Built;
        public static void EnsurePirate2()
        {
            if (s_pirate2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsurePirate2 before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderPirate2");
            instance.BuildTownsForWorld(WorldId.Pirate2, go.transform, "Pirate2");
            instance.BuildPirate2SkyStation(go.transform);
            s_pirate2Built = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): builds the eight
        // Mercury ground towns (Caloris, Hermes, Cinder, Scorch, Twilight, Umbra, Perihelion, Swift) + the Mercury
        // SkyStation "Hermes Ring", same pattern as EnsureKaamo. Idempotent;
        // called by MercuryWorld.EnsureBuilt on first travel, never at
        // startup. No mine, no stunt area, no Target Range.
        private static bool s_mercuryBuilt;
        public static void EnsureMercury()
        {
            if (s_mercuryBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureMercury before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderMercury");
            instance.BuildTownsForWorld(WorldId.Mercury, go.transform, "Mercury");
            instance.BuildMercurySkyStation(go.transform);
            s_mercuryBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): builds the eight
        // Venus ground towns (Aphrodite, Ishtar, Veil, Acidia, Hesperus, Phosphor, Sulphur, Cythera) + the Venus
        // SkyStation "Hesperus Ring", same pattern as EnsureKaamo. Idempotent;
        // called by VenusWorld.EnsureBuilt on first travel, never at
        // startup. No mine, no stunt area, no Target Range.
        private static bool s_venusBuilt;
        public static void EnsureVenus()
        {
            if (s_venusBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureVenus before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderVenus");
            instance.BuildTownsForWorld(WorldId.Venus, go.transform, "Venus");
            instance.BuildVenusSkyStation(go.transform);
            s_venusBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): builds the eight
        // Jupiter ground towns (Io, Europa, Ganymede, Callisto, Amalthea, Himalia, Elara, Pasiphae) + the Jupiter
        // SkyStation "Red Spot Station", same pattern as EnsureKaamo. Idempotent;
        // called by JupiterWorld.EnsureBuilt on first travel, never at
        // startup. No mine, no stunt area, no Target Range.
        private static bool s_jupiterBuilt;
        public static void EnsureJupiter()
        {
            if (s_jupiterBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureJupiter before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderJupiter");
            instance.BuildTownsForWorld(WorldId.Jupiter, go.transform, "Jupiter");
            instance.BuildJupiterSkyStation(go.transform);
            s_jupiterBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): builds the eight
        // Saturn ground towns (Titan, Enceladus, Rhea, Iapetus, Dione, Tethys, Mimas, Phoebe) + the Saturn
        // SkyStation "Ring Station", same pattern as EnsureKaamo. Idempotent;
        // called by SaturnWorld.EnsureBuilt on first travel, never at
        // startup. No mine, no stunt area, no Target Range.
        private static bool s_saturnBuilt;
        public static void EnsureSaturn()
        {
            if (s_saturnBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureSaturn before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderSaturn");
            instance.BuildTownsForWorld(WorldId.Saturn, go.transform, "Saturn");
            instance.BuildSaturnSkyStation(go.transform);
            s_saturnBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): builds the eight
        // Uranus ground towns (Titania, Oberon, Umbriel, Ariel, Miranda, Puck, Portia, Rosalind) + the Uranus
        // SkyStation "Miranda Ring", same pattern as EnsureKaamo. Idempotent;
        // called by UranusWorld.EnsureBuilt on first travel, never at
        // startup. No mine, no stunt area, no Target Range.
        private static bool s_uranusBuilt;
        public static void EnsureUranus()
        {
            if (s_uranusBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureUranus before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderUranus");
            instance.BuildTownsForWorld(WorldId.Uranus, go.transform, "Uranus");
            instance.BuildUranusSkyStation(go.transform);
            s_uranusBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): builds the eight
        // Neptune ground towns (Triton, Proteus, Nereid, Larissa, Despina, Galatea, Naiad, Sao) + the Neptune
        // SkyStation "Triton Ring", same pattern as EnsureKaamo. Idempotent;
        // called by NeptuneWorld.EnsureBuilt on first travel, never at
        // startup. No mine, no stunt area, no Target Range.
        private static bool s_neptuneBuilt;
        public static void EnsureNeptune()
        {
            if (s_neptuneBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureNeptune before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderNeptune");
            instance.BuildTownsForWorld(WorldId.Neptune, go.transform, "Neptune");
            instance.BuildNeptuneSkyStation(go.transform);
            s_neptuneBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): builds the eight
        // Pluto ground towns (Charon, Styx, Nix, Kerberos, Hydra, Tombaugh, Heart, Kuiper) + the Pluto
        // SkyStation "Charon Ring", same pattern as EnsureKaamo. Idempotent;
        // called by PlutoWorld.EnsureBuilt on first travel, never at
        // startup. No mine, no stunt area, no Target Range.
        private static bool s_plutoBuilt;
        public static void EnsurePluto()
        {
            if (s_plutoBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsurePluto before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilderPluto");
            instance.BuildTownsForWorld(WorldId.Pluto, go.transform, "Pluto");
            instance.BuildPlutoSkyStation(go.transform);
            s_plutoBuilt = true;
        }

        // 2026-12-13 (build #383 — Jesse: Earth and Eden Prime are
        // separate places): Earth is its own world at +540,000 m,
        // Terran theme/buildings/infill (half density, like Eden
        // Prime), eight ground towns + Earth Sky Station.
        private static bool s_earthBuilt;
        public static void EnsureEarth()
        {
            if (s_earthBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureEarth before the Terran towns exist.");
                return;
            }
            GameObject go = new GameObject("TownBuilderEarth");
            instance.BuildTownsForWorld(WorldId.Earth, go.transform, "Earth");
            instance.BuildEarthSkyStation(go.transform);
            s_earthBuilt = true;
        }

        // 2026-12-15 (build #390 / v382 — Dune system): one Dune
        // planet's eight ground towns + sky station (slot 4,
        // accent rim/beam), generic for all 24. Idempotent per
        // planet; called by DuneWorlds.EnsureBuilt on first
        // travel, never at startup. Town names come from
        // DuneData; the geometry is the standard Terran mirror,
        // accent-themed through the Dune branches above.
        private static readonly bool[] s_duneBuilt = new bool[WorldData.GenericWorldCount];
        public static void EnsureDune(WorldId world)
        {
            if (!WorldData.IsGenericPlanetWorld(world) || s_duneBuilt[WorldData.GenericIndex(world)])
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[TownBuilder] EnsureDune before the Terran towns exist.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GameObject go = new GameObject("TownBuilder" + world);
            instance.BuildTownsForWorld(world, go.transform, world.ToString());
            instance.BuildSkyStationForWorld(go.transform, world,
                WorldData.GenericTown(world, 4), world.ToString(),
                WorldTheme.DuneAccent(world));
            s_duneBuilt[WorldData.GenericIndex(world)] = true;
        }

        // Build #390: true for a Dune town whose geometry exists
        // once its planet is built (the eight ground towns + the
        // sky station) — the Dune analogue of IsEarthBuiltTown /
        // IsPlutoBuiltTown for map/UI gating. Ocean stations are
        // OceanStations' / OceanBuilder's, not TownBuilder's.
        public static bool IsDuneBuiltTown(TownId town)
        {
            if (!WorldData.IsGenericTown(town))
            {
                return false;
            }
            int slot = WorldData.GenericTownSlot(town);
            return slot == 4 || slot == 0 || slot == 1 || slot == 2
                || (slot >= 14 && slot <= 18);
        }

        // 2026-12-08 (build #257): the towns that are actually
        // built in each new world — the ground towns plus the sky
        // station. Everything else in the world's mirror (oil rig,
        // water/deep stations, mine towns) has no town building
        // here — the rig / water station are OceanBuilder's, the
        // mine towns stay dormant (no mine in the new worlds).
        // WorldMapUI calls these (same shape as its own
        // IsMarsBuiltTown) to withhold unbuilt dots/rows.
        public static bool IsNivelianBuiltTown(TownId town)
        {
            if (town == TownId.NivelianSkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.Nivelian);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsMidorianBuiltTown(TownId town)
        {
            if (town == TownId.MidorianSkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.Midorian);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsPirateBuiltTown(TownId town)
        {
            if (town == TownId.PirateSkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.Pirate);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        // 2026-12-08 (build #260): the towns actually built in
        // the Octopod world — the ground towns plus the sky
        // station (same shape as IsPirateBuiltTown).
        public static bool IsOctopodBuiltTown(TownId town)
        {
            if (town == TownId.OctopodSkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.Octopod);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        // 2026-12-08 (build #260): the towns actually built in
        // the Grey world — the ground towns plus the sky
        // station (same shape as IsPirateBuiltTown).
        public static bool IsGreyBuiltTown(TownId town)
        {
            if (town == TownId.GreySkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.Grey);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        // 2026-12-08 (build #260): the towns actually built in
        // the Bobolian world — the ground towns plus the sky
        // station (same shape as IsPirateBuiltTown).
        public static bool IsBobolianBuiltTown(TownId town)
        {
            if (town == TownId.BobolianSkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.Bobolian);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        // 2026-12-08 (build #260): the towns actually built in
        // the Ceti world — the ground towns plus the sky
        // station (same shape as IsPirateBuiltTown).
        public static bool IsCetiBuiltTown(TownId town)
        {
            if (town == TownId.CetiSkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.Ceti);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        // 2026-12-08 (build #260): the towns actually built in
        // the Leonid world — the ground towns plus the sky
        // station (same shape as IsPirateBuiltTown).
        public static bool IsLeonidBuiltTown(TownId town)
        {
            if (town == TownId.LeonidSkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.Leonid);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        // 2026-12-08 (build #260): the towns actually built in
        // the Occular world — the ground towns plus the sky
        // station (same shape as IsPirateBuiltTown).
        public static bool IsOccularBuiltTown(TownId town)
        {
            if (town == TownId.OccularSkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.Occular);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        // 2026-12-08 (build #260): the towns actually built in
        // the OldOnes world — the ground towns plus the sky
        // station (same shape as IsPirateBuiltTown).
        public static bool IsOldOnesBuiltTown(TownId town)
        {
            if (town == TownId.OldOnesSkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.OldOnes);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        // 2026-12-08 (build #264): the towns actually built in
        // the Kaamo world — the ground towns plus the sky
        // station (same shape as IsOldOnesBuiltTown).
        public static bool IsKaamoBuiltTown(TownId town)
        {
            if (town == TownId.KaamoSkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.Kaamo);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        // 2026-12-08 (build #266 — Water World): the towns
        // actually built in the Water World — the 19 underwater
        // stations (TownIds 350-368, design §5.3). NO ground
        // towns and NO sky station (design §5.2: the SkyStation
        // slot 359 is repurposed as the Shoal underwater
        // station), so this is a plain range check, not the
        // ground-towns + sky-station shape above. The stations
        // themselves are built by OceanStations.EnsureWater
        // (the WaterWorld stations step), not here.
        public static bool IsWaterBuiltTown(TownId town)
        {
            return town >= TownId.WaterAbyss && town <= TownId.WaterNadir;
        }

        // 2026-12-09 (build #307): the towns actually built in
        // the four copy worlds — the ground towns plus the sky
        // station (same shape as IsPirateBuiltTown).
        public static bool IsVossk2BuiltTown(TownId town)
        {
            if (town == TownId.Vossk2SkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.Vossk2);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsNivelian2BuiltTown(TownId town)
        {
            if (town == TownId.Nivelian2SkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.Nivelian2);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsMidorian2BuiltTown(TownId town)
        {
            if (town == TownId.Midorian2SkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.Midorian2);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsPirate2BuiltTown(TownId town)
        {
            if (town == TownId.Pirate2SkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.Pirate2);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): ground towns + sky station.
        public static bool IsMercuryBuiltTown(TownId town)
        {
            if (town == TownId.MercurySkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.Mercury);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): ground towns + sky station.
        public static bool IsVenusBuiltTown(TownId town)
        {
            if (town == TownId.VenusSkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.Venus);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): ground towns + sky station.
        public static bool IsJupiterBuiltTown(TownId town)
        {
            if (town == TownId.JupiterSkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.Jupiter);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): ground towns + sky station.
        public static bool IsSaturnBuiltTown(TownId town)
        {
            if (town == TownId.SaturnSkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.Saturn);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): ground towns + sky station.
        public static bool IsUranusBuiltTown(TownId town)
        {
            if (town == TownId.UranusSkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.Uranus);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): ground towns + sky station.
        public static bool IsNeptuneBuiltTown(TownId town)
        {
            if (town == TownId.NeptuneSkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.Neptune);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): ground towns + sky station.
        public static bool IsPlutoBuiltTown(TownId town)
        {
            if (town == TownId.PlutoSkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.Pluto);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        // 2026-12-08 (build #257): the three new sky stations —
        // one shared builder (same 36 m disc, neon rim, Cupola
        // turret, mast + beacon + beam, 8 rim lights, GarageZone
        // radius 15 as the Terran/Vossk/Void/Mars sky stations),
        // parented under each world's TownBuilder root, with the
        // world's accent colours. SkyStationCentre is the shared
        // (0, 200, 0) + the world offset, so the pads sit at
        // (80000, 200, 0) / (100000, 200, 0) / (120000, 200, 0)
        // like their Terran/Vossk/Void/Mars twins.
        private void BuildNivelianSkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.Nivelian, TownId.NivelianSkyStation,
                "Nivelian", WorldTheme.NivelianBlueAccent);
        }

        private void BuildMidorianSkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.Midorian, TownId.MidorianSkyStation,
                "Midorian", WorldTheme.MidorianYellowAccent);
        }

        private void BuildPirateSkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.Pirate, TownId.PirateSkyStation,
                "Pirate", WorldTheme.PirateRedAccent);
        }

        // 2026-12-09 (build #307): the four copy sky stations —
        // same shared builder as the #257 sky stations, with the
        // source world's accent colours. The pads sit at
        // (+320,000 / +340,000 / +360,000 / +380,000, 200, 0)
        // like their Terran/Vossk/Void/Mars twins.
        private void BuildVossk2SkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.Vossk2, TownId.Vossk2SkyStation,
                "Vossk2", WorldTheme.VosskGreenAccent);
        }

        private void BuildNivelian2SkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.Nivelian2, TownId.Nivelian2SkyStation,
                "Nivelian2", WorldTheme.NivelianBlueAccent);
        }

        private void BuildMidorian2SkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.Midorian2, TownId.Midorian2SkyStation,
                "Midorian2", WorldTheme.MidorianYellowAccent);
        }

        private void BuildPirate2SkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.Pirate2, TownId.Pirate2SkyStation,
                "Pirate2", WorldTheme.PirateRedAccent);
        }

        // 2026-12-08 (build #260): the Octopod sky station
        // ("Apocce") — same shared builder as the #257 sky
        // stations, with the world's accent colours. The pad sits
        // at (+140,000, 200, 0) like its Terran/Vossk/Void/
        // Mars twins.
        private void BuildOctopodSkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.Octopod, TownId.OctopodSkyStation,
                "Octopod", WorldTheme.OctopodTealAccent);
        }

        // 2026-12-08 (build #260): the Grey sky station
        // ("Torus Orbital") — same shared builder as the #257 sky
        // stations, with the world's accent colours. The pad sits
        // at (+160,000, 200, 0) like its Terran/Vossk/Void/
        // Mars twins.
        private void BuildGreySkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.Grey, TownId.GreySkyStation,
                "Grey", WorldTheme.GreyAccent);
        }

        // 2026-12-08 (build #260): the Bobolian sky station
        // ("Zoboon Orbital") — same shared builder as the #257 sky
        // stations, with the world's accent colours. The pad sits
        // at (+180,000, 200, 0) like its Terran/Vossk/Void/
        // Mars twins.
        private void BuildBobolianSkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.Bobolian, TownId.BobolianSkyStation,
                "Bobolian", WorldTheme.BobolianVioletAccent);
        }

        // 2026-12-08 (build #260): the Ceti sky station
        // ("Koiss Orbital") — same shared builder as the #257 sky
        // stations, with the world's accent colours. The pad sits
        // at (+200,000, 200, 0) like its Terran/Vossk/Void/
        // Mars twins.
        private void BuildCetiSkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.Ceti, TownId.CetiSkyStation,
                "Ceti", WorldTheme.CetiOrangeAccent);
        }

        // 2026-12-08 (build #260): the Leonid sky station
        // ("Edzoe VIII") — same shared builder as the #257 sky
        // stations, with the world's accent colours. The pad sits
        // at (+220,000, 200, 0) like its Terran/Vossk/Void/
        // Mars twins.
        private void BuildLeonidSkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.Leonid, TownId.LeonidSkyStation,
                "Leonid", WorldTheme.LeonidGoldAccent);
        }

        // 2026-12-08 (build #260): the Occular sky station
        // ("Ocula Orbital") — same shared builder as the #257 sky
        // stations, with the world's accent colours. The pad sits
        // at (+240,000, 200, 0) like its Terran/Vossk/Void/
        // Mars twins.
        private void BuildOccularSkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.Occular, TownId.OccularSkyStation,
                "Occular", WorldTheme.OccularLimeAccent);
        }

        // 2026-12-08 (build #260): the OldOnes sky station
        // ("Old Ones Station") — same shared builder as the #257 sky
        // stations, with the world's accent colours. The pad sits
        // at (+260,000, 200, 0) like its Terran/Vossk/Void/
        // Mars twins.
        private void BuildOldOnesSkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.OldOnes, TownId.OldOnesSkyStation,
                "OldOnes", WorldTheme.OldOnesMagentaAccent);
        }

        // 2026-12-08 (build #264): the Kaamo sky station
        // ("The House") — same shared builder as the #260 sky
        // stations, with the world's accent colours. The pad sits
        // at (+280,000, 200, 0) like its Terran/Vossk/Void/
        // Mars twins.
        private void BuildKaamoSkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.Kaamo, TownId.KaamoSkyStation,
                "Kaamo", WorldTheme.KaamoDarkRedAccent);
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Mercury sky
        // station ("Hermes Ring") — same shared builder, planet accent.
        private void BuildMercurySkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.Mercury, TownId.MercurySkyStation,
                "Mercury", WorldTheme.MercuryAccent);
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Venus sky
        // station ("Hesperus Ring") — same shared builder, planet accent.
        private void BuildVenusSkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.Venus, TownId.VenusSkyStation,
                "Venus", WorldTheme.VenusAccent);
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Jupiter sky
        // station ("Red Spot Station") — same shared builder, planet accent.
        private void BuildJupiterSkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.Jupiter, TownId.JupiterSkyStation,
                "Jupiter", WorldTheme.JupiterAccent);
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Saturn sky
        // station ("Ring Station") — same shared builder, planet accent.
        private void BuildSaturnSkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.Saturn, TownId.SaturnSkyStation,
                "Saturn", WorldTheme.SaturnAccent);
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Uranus sky
        // station ("Miranda Ring") — same shared builder, planet accent.
        private void BuildUranusSkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.Uranus, TownId.UranusSkyStation,
                "Uranus", WorldTheme.UranusAccent);
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Neptune sky
        // station ("Triton Ring") — same shared builder, planet accent.
        private void BuildNeptuneSkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.Neptune, TownId.NeptuneSkyStation,
                "Neptune", WorldTheme.NeptuneAccent);
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Pluto sky
        // station ("Charon Ring") — same shared builder, planet accent.
        private void BuildPlutoSkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.Pluto, TownId.PlutoSkyStation,
                "Pluto", WorldTheme.PlutoAccent);
        }

        private void BuildEarthSkyStation(Transform parent)
        {
            BuildSkyStationForWorld(parent, WorldId.Earth, TownId.EarthSkyStation,
                "Earth", new Color(0.15f, 0.75f, 1.00f));
        }

        private void BuildSkyStationForWorld(Transform parent, WorldId world, TownId skyTown,
            string nameSuffix, Color accent)
        {
            GameObject skyRoot = new GameObject("SkyStation" + nameSuffix);
            skyRoot.transform.SetParent(parent, false);
            Vector3 c = OceanBuilder.SkyStationCentre + new Vector3(WorldData.WorldOffsetFor(world), 0f, 0f);

            // Platform disc, 36 m across, 2 m thick, top at 200 m.
            List<Matrix4x4> disc = new List<Matrix4x4>();
            disc.Add(Matrix4x4.TRS(new Vector3(c.x, c.y - 1f, c.z),
                Quaternion.identity, new Vector3(OceanBuilder.SkyPadRadius * 2f, 2f, OceanBuilder.SkyPadRadius * 2f)));
            PropMeshUtil.CreateCombined("SkyPlatform" + nameSuffix, skyRoot.transform, PropMeshUtil.Cylinder,
                disc, WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.55f, 0.58f, 0.62f), world), 0.4f, 0.6f), false);

            // Accent rim ring (thin cylinder, slightly wider than the disc).
            List<Matrix4x4> rim = new List<Matrix4x4>();
            rim.Add(Matrix4x4.TRS(new Vector3(c.x, c.y + 0.1f, c.z),
                Quaternion.identity, new Vector3(OceanBuilder.SkyPadRadius * 2f + 0.6f, 0.4f, OceanBuilder.SkyPadRadius * 2f + 0.6f)));
            PropMeshUtil.CreateCombined("SkyRim" + nameSuffix, skyRoot.transform, PropMeshUtil.Cylinder,
                rim, WorldMaterials.GetEmissive(accent), false);

            // Control tower at the north rim (same CupolaTurret model
            // as the Terran/Vossk/Void/Mars sky stations).
            StructureModels.Place(skyRoot.transform, "CupolaTurret", "SkyTower" + nameSuffix,
                new Vector3(c.x, c.y + 3.8f, c.z + 15f), 0f, world);

            // Beacon mast at the south rim + beacon + a faint vertical
            // beam so the station is findable from the ground.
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
                beam, WorldMaterials.GetTransparentUnlit(new Color(accent.r, accent.g, accent.b, 0.10f)), false);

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
                rimLights, WorldMaterials.GetEmissive(accent), false);

            // Garage trigger on the pad (dock: fly into the pad zone
            // and INTERACT — same garage, same roster).
            GameObject zoneObject = new GameObject("GarageZone_" + skyTown);
            zoneObject.transform.SetParent(skyRoot.transform, false);
            zoneObject.transform.position = new Vector3(c.x, c.y, c.z);
            GarageZone zone = zoneObject.AddComponent<GarageZone>();
            zone.Town = skyTown;
            zone.Radius = 15f;
        }

        // 2026-12-06 (build #186 — Martian Prime): the Mars
        // SkyStation (TownId.MarsSkyStation, the 9th built
        // station). A line-for-line mirror of BuildVoidSkyStation
        // (same 36 m disc, neon rim, CupolaTurret, mast + beacon
        // + beam, 8 rim lights, GarageZone radius 15) parented
        // under the TownBuilderMars root, with Mars materials:
        // dark rust platform, rust-accent rim / lights / beacon /
        // beam (the Void pink is NOT reused, and NeonBlueFor has
        // no Mars branch — it would read cyan). SkyStationCentre
        // is the shared (0, 200, 0) + MarsOffsetX, so the pad sits
        // at (60000, 200, 0) like its Terran/Vossk/Void twins.
        private void BuildMarsSkyStation(Transform parent)
        {
            WorldId world = WorldId.Mars;
            GameObject skyRoot = new GameObject("SkyStationMars");
            skyRoot.transform.SetParent(parent, false);
            Vector3 c = OceanBuilder.SkyStationCentre + new Vector3(WorldData.MarsOffsetX, 0f, 0f);

            // Platform disc, 36 m across, 2 m thick, top at 200 m.
            List<Matrix4x4> disc = new List<Matrix4x4>();
            disc.Add(Matrix4x4.TRS(new Vector3(c.x, c.y - 1f, c.z),
                Quaternion.identity, new Vector3(OceanBuilder.SkyPadRadius * 2f, 2f, OceanBuilder.SkyPadRadius * 2f)));
            PropMeshUtil.CreateCombined("SkyPlatformMars", skyRoot.transform, PropMeshUtil.Cylinder,
                disc, WorldMaterials.Get(new Color(0.10f, 0.05f, 0.03f), 0.4f, 0.6f), false);

            // Rust rim ring (thin cylinder, slightly wider than the disc).
            List<Matrix4x4> rim = new List<Matrix4x4>();
            rim.Add(Matrix4x4.TRS(new Vector3(c.x, c.y + 0.1f, c.z),
                Quaternion.identity, new Vector3(OceanBuilder.SkyPadRadius * 2f + 0.6f, 0.4f, OceanBuilder.SkyPadRadius * 2f + 0.6f)));
            PropMeshUtil.CreateCombined("SkyRimMars", skyRoot.transform, PropMeshUtil.Cylinder,
                rim, WorldMaterials.GetEmissive(WorldTheme.MarsRustAccent), false);

            // Control tower at the north rim (same CupolaTurret model
            // as the Terran/Vossk/Void sky stations).
            StructureModels.Place(skyRoot.transform, "CupolaTurret", "SkyTowerMars",
                new Vector3(c.x, c.y + 3.8f, c.z + 15f), 0f, world);

            // Beacon mast at the south rim + beacon + a faint vertical
            // beam so the station is findable from the ground.
            List<Matrix4x4> mast = new List<Matrix4x4>();
            mast.Add(Matrix4x4.TRS(new Vector3(c.x, c.y + 6f, c.z - 15f),
                Quaternion.identity, new Vector3(0.6f, 12f, 0.6f)));
            PropMeshUtil.CreateCombined("SkyMastMars", skyRoot.transform, PropMeshUtil.Cylinder,
                mast, WorldMaterials.ArchSilverFor(world), false);
            List<Matrix4x4> beacon = new List<Matrix4x4>();
            beacon.Add(Matrix4x4.TRS(new Vector3(c.x, c.y + 12.6f, c.z - 15f),
                Quaternion.identity, new Vector3(1.2f, 1.2f, 1.2f)));
            PropMeshUtil.CreateCombined("SkyBeaconMars", skyRoot.transform, PropMeshUtil.Sphere,
                beacon, WorldMaterials.GetEmissive(WorldTheme.MarsRustAccent, false), false);
            List<Matrix4x4> beam = new List<Matrix4x4>();
            beam.Add(Matrix4x4.TRS(new Vector3(c.x, c.y + 40f, c.z),
                Quaternion.identity, new Vector3(3f, 80f, 3f)));
            PropMeshUtil.CreateCombined("SkyBeamMars", skyRoot.transform, PropMeshUtil.Cylinder,
                beam, WorldMaterials.GetTransparentUnlit(new Color(1.00f, 0.45f, 0.12f, 0.10f)), false);

            // Perimeter lights around the rim.
            List<Matrix4x4> rimLights = new List<Matrix4x4>();
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2f / 8f;
                rimLights.Add(Matrix4x4.TRS(
                    new Vector3(c.x + Mathf.Cos(a) * 17f, c.y + 0.5f, c.z + Mathf.Sin(a) * 17f),
                    Quaternion.identity, new Vector3(0.8f, 0.8f, 0.8f)));
            }
            PropMeshUtil.CreateCombined("SkyRimLightsMars", skyRoot.transform, PropMeshUtil.Sphere,
                rimLights, WorldMaterials.GetEmissive(WorldTheme.MarsRustAccent), false);

            // Garage trigger on the pad (dock: fly into the pad zone
            // and INTERACT — same garage, same roster).
            GameObject zoneObject = new GameObject("GarageZone_" + TownId.MarsSkyStation);
            zoneObject.transform.SetParent(skyRoot.transform, false);
            zoneObject.transform.position = new Vector3(c.x, c.y, c.z);
            GarageZone zone = zoneObject.AddComponent<GarageZone>();
            zone.Town = TownId.MarsSkyStation;
            zone.Radius = 15f;
        }

        // The Mars outpost GLB, as loaded: one outpost instance is
        // 24 x 24 m in file space (footprint X 0..24, Z -24..0,
        // centre (12, 0, -12) — Unity (12, 0, +12) after the
        // loader's z-flip), Y 0..4.24. The animation ("Animation",
        // 36.03 s, 109 channels) is NOT used: it is a closed loop
        // whose stored node TRS already equals the t=0 keyframe on
        // every channel, so LoadGlbParts (which uses stored TRS)
        // gives exactly the t=0 pose — shuttle parked on its pad,
        // astronauts and vehicles at their start spots. Baking the
        // static frame IS the animation verdict, not a fallback.
        // Skipped by node name (whole subtree): the floating island
        // slab + crystal (Y -14..0, underground) and all six
        // floating rocks (mesh rock9, Y down to -14, outside the
        // footprint). The mine pit stays (Y -1.53..0, inside the
        // footprint, with its rig / conveyor / cable / base / ore).
        private static readonly string[] MarsOutpostSkipNodes = new string[]
        {
            "Island", "Crystal",
            "FloatRock", "FloatRock.001", "FloatRock.002",
            "FloatRock.003", "FloatRock.004", "FloatRock.005",
        };

        private static List<GlbPart> s_marsOutpostParts;

        // Loads the outpost GLB once (Resources/Mars/
        // mars_outpost.glb.bytes, staged as a TextAsset) and keeps
        // the parts — every town instances the same part meshes, so
        // the 2 MB file is parsed a single time. Returns false (and
        // logs) when the asset is missing or unparsable — the towns
        // then have garages but no outpost bodies, never a crash.
        // 2026-12-07 (build #225): retained as the GLB source path
        // only — the towns now load the baked OBJs (see
        // BuildMarsOutpostBakedTowns / MarsOutpostBaked.cs), so this
        // is no longer called from BuildMarsTowns.
        private static bool LoadMarsOutpostParts()
        {
            if (s_marsOutpostParts != null)
            {
                return s_marsOutpostParts.Count > 0;
            }
            TextAsset asset = Resources.Load<TextAsset>("Mars/mars_outpost");
            if (asset == null || asset.bytes == null || asset.bytes.Length < 20)
            {
                Debug.LogWarning("[TownBuilder] Mars outpost GLB missing (Resources/Mars/mars_outpost.glb.bytes) — Mars towns will have garages only.");
                s_marsOutpostParts = new List<GlbPart>();
                return false;
            }
            s_marsOutpostParts = RuntimeGlbLoader.LoadGlbParts(asset.bytes, "", MarsOutpostSkipNodes);
            if (s_marsOutpostParts.Count == 0)
            {
                Debug.LogWarning("[TownBuilder] Mars outpost GLB parsed to zero parts — Mars towns will have garages only.");
                return false;
            }
            Debug.Log("[TownBuilder] Mars outpost GLB loaded: " + s_marsOutpostParts.Count + " parts.");
            return true;
        }

        // 2026-12-07 (build #225): the Mars outpost towns from the
        // BAKED meshes (MarsOutpostBaked.cs + Assets/Resources/Mars/
        // Towns/*.obj) — one GameObject + MeshFilter + MeshRenderer
        // per material group, all 8 towns baked in world space, plus
        // one combined MeshCollider. The meshes are Unity-editor
        // imported Mesh assets, loaded exactly like the hangar and
        // vehicle OBJs (Resources.Load<Mesh>), so the device does no
        // GLB parsing and no runtime Mesh.CombineMeshes for the
        // towns. Materials are rebuilt from the baked table values
        // through HangarView.BuildHangarMaterial, the same call the
        // old runtime path made from the parsed GlbMaterial (Terran
        // set, untinted — the outpost is already rust). A missing
        // mesh logs an ERROR per group (never silent garages-only),
        // so a packaging failure shows in the device log.
        private void BuildMarsOutpostBakedTowns(Transform parent)
        {
            int loaded = 0;
            int failed = 0;
            foreach (MarsOutpostBaked.Group entry in MarsOutpostBaked.Groups)
            {
                Mesh mesh = Resources.Load<Mesh>("Mars/Towns/" + entry.File);
                if (mesh == null)
                {
                    Debug.LogError("[TownBuilder] Mars outpost baked mesh missing (Resources/Mars/Towns/" + entry.File + ".obj) — that material group will be absent.");
                    failed++;
                    continue;
                }
                GlbMaterial g = new GlbMaterial();
                g.BaseColor = new Color(entry.BaseR, entry.BaseG, entry.BaseB, entry.BaseA);
                g.Metallic = entry.Metallic;
                g.Smoothness = entry.Smoothness;
                g.Emissive = new Color(entry.EmisR, entry.EmisG, entry.EmisB);
                g.Transparent = entry.Transparent;
                g.DoubleSided = entry.DoubleSided;
                // BaseMap / NormalMap / EmissiveMap stay null — the
                // diorama carries no textures (all 83 materials are
                // flat baseColorFactor only).
                Material mat = HangarView.BuildHangarMaterial(g, entry.FirstPartName, WorldId.Terran);
                if (mat == null)
                {
                    Debug.LogError("[TownBuilder] Mars outpost material failed for " + entry.File + " — that material group will be absent.");
                    failed++;
                    continue;
                }
                GameObject go = new GameObject("MarsOutpost_" + entry.File);
                go.transform.SetParent(parent, false);
                MeshFilter filter = go.AddComponent<MeshFilter>();
                filter.sharedMesh = mesh;
                MeshRenderer renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = mat;
                loaded++;
            }
            Mesh colliderMesh = Resources.Load<Mesh>("Mars/Towns/MarsOutpostCollider");
            if (colliderMesh != null)
            {
                GameObject colliderGo = new GameObject("MarsOutpostCollider");
                colliderGo.transform.SetParent(parent, false);
                MeshFilter colliderFilter = colliderGo.AddComponent<MeshFilter>();
                colliderFilter.sharedMesh = colliderMesh;
                MeshCollider collider = colliderGo.AddComponent<MeshCollider>();
                collider.sharedMesh = colliderMesh;
            }
            else
            {
                Debug.LogError("[TownBuilder] Mars outpost baked collider missing (Resources/Mars/Towns/MarsOutpostCollider.obj) — towns will have no collision.");
            }
            Debug.Log("[TownBuilder] Mars outpost towns built (baked): " + loaded + " material groups loaded, " + failed + " failed.");
        }

        private void BuildMarsTowns(Transform parent)
        {
            float offsetX = WorldData.MarsOffsetX;
            TownId[] towns = WorldData.GroundTownsFor(WorldId.Mars);

            // The outpost bodies: baked static meshes (build #225).
            // The old path parsed the diorama GLB at runtime and ran
            // Mesh.CombineMeshes on the device — and set each town's
            // groundY = SampleHeight(centre), which is the ROAD height
            // (every town centre is a road vertex, so the road
            // flattening overrides the town flattening there), while
            // the flattened pad around the town sits at townPos.y.
            // Towns whose pad is higher than the road sat in a pit
            // (Dusthaven 7.9 m, IronFlats 5.5 m, Frostholm 5.3 m,
            // Stonepeak 35.3 m — the whole town below the rim) and
            // Rustport's centre is inside the CD2 rect, so its
            // groundY came from the LVL1 grid (119.8 m) while the
            // visible Mars patch terrain is at -2.1 m — it floated
            // ~122 m up. The baked meshes carry groundY = townPos.y
            // (the pad height), so every town sits ON its pad, and
            // the device just loads Mesh assets — no GLB parse, no
            // runtime combine. The GLB stays the source of truth
            // (see MarsOutpostBaked.cs, generated by the baker).
            BuildMarsOutpostBakedTowns(parent);

            // Garages: the exact BuildTown placement math — shelter
            // + zone per town, so the driveway / road math, the
            // garage prompt and the dock all work the same as in
            // Terran/Vossk/Void. The shelter wears the Terran set
            // (HangarExterior falls through to it for Mars).
            foreach (TownId town in towns)
            {
                GameObject townRoot = new GameObject(town.ToString());
                townRoot.transform.SetParent(parent, false);
                Vector3 centre = WorldData.TownPos(town);
                Vector2 arriveDir = ArriveDir(town);
                Vector2 right = new Vector2(arriveDir.y, -arriveDir.x);
                Vector2 garage2D = GarageCentre2D(town);
                // 2026-12-07 (build #234 — Jesse: Syrtis hangar floats):
                // SampleHeight reads the baked LVL1 grid inside the CD2
                // rect, so a Mars garage in the rect floated on the
                // grid height (Syrtis garage centre (60048, 558) reads
                // 133.3 m while the visible Mars terrain is at 8.0 m —
                // the hangar sat ~125 m up). SampleMarsHeight is the
                // Mars pipeline with no LVL1 grid — the same fix #226
                // applied to the roads, and the height GroundHeight.At
                // returns on Mars. Only Syrtis's garage is in the
                // rect; the other seven read identically either way.
                float garageGroundY = TerrainGenerator.SampleMarsHeight(garage2D.x, garage2D.y);
                float garageYaw = Mathf.Atan2(-right.x, -right.y) * Mathf.Rad2Deg;
                Vector3 shelterPos = new Vector3(garage2D.x, garageGroundY, garage2D.y)
                    + new Vector3(right.x, 0f, right.y) * HangarExterior.SetbackFromCentre;
                Quaternion shelterRot = Quaternion.Euler(0f,
                    HangarExterior.ShelterYawDegrees(garageYaw), 0f);
                HangarExterior.Build(townRoot.transform, town.ToString() + "_Garage",
                    shelterPos, shelterRot, WorldData.WorldOf(town));

                GameObject zoneObject = new GameObject("GarageZone");
                zoneObject.transform.SetParent(townRoot.transform, false);
                zoneObject.transform.position = new Vector3(garage2D.x, garageGroundY, garage2D.y);
                GarageZone zone = zoneObject.AddComponent<GarageZone>();
                zone.Town = town;
            }

            // Stars at the Mars offset (build #396: clouds
            // removed from all planets, Jesse 2026-12-17).
            List<Matrix4x4> stars = new List<Matrix4x4>();
            BuildStars(stars, offsetX);
            PropMeshUtil.CreateCombined("CityStarsMars", parent, PropMeshUtil.Cube,
                stars, WorldMaterials.StarMaterial, false);
        }
        // Resolves the #146 flag: OceanBuilder.BuildSkyStation is
        // private and OceanBuilder.cs is owned by #146, so the Void
        // sky station is built here instead — a line-for-line mirror
        // of that method (same 36 m disc, neon rim, CupolaTurret,
        // mast + beacon + beam, 8 rim lights, GarageZone radius 15)
        // parented under the TownBuilderVoid root, with the Void
        // world materials (pink rim / lights / beacon through the
        // Void For(world) branches + the pink-aware ThemeColor, so
        // the beam reads pink). SkyStationCentre is the shared
        // (0, 200, 0) + VoidOffsetX, so the pad sits at (40000,
        // 200, 0) like its Terran/Vossk twins.
        private void BuildVoidSkyStation(Transform parent)
        {
            WorldId world = WorldId.Void;
            GameObject skyRoot = new GameObject("SkyStationVoid");
            skyRoot.transform.SetParent(parent, false);
            Vector3 c = OceanBuilder.SkyStationCentre + new Vector3(WorldData.VoidOffsetX, 0f, 0f);

            // Platform disc, 36 m across, 2 m thick, top at 200 m.
            List<Matrix4x4> disc = new List<Matrix4x4>();
            disc.Add(Matrix4x4.TRS(new Vector3(c.x, c.y - 1f, c.z),
                Quaternion.identity, new Vector3(OceanBuilder.SkyPadRadius * 2f, 2f, OceanBuilder.SkyPadRadius * 2f)));
            // 2026-12-05 (build #161 — Void homeworld look):
            // the platform is near-black now, like the image's city
            // ground — the old ThemeColor grey read pink-white.
            // Rim / lights / mast / beacon below are untouched
            // (rim + lights follow NeonBlueFor, now pink — build
            // #173, was cyan in #161; the beacon stays
            // VoidPinkAccent, the image's pink dot).
            PropMeshUtil.CreateCombined("SkyPlatformVoid", skyRoot.transform, PropMeshUtil.Cylinder,
                disc, WorldMaterials.Get(new Color(0.06f, 0.05f, 0.10f), 0.4f, 0.6f), false);

            // Neon rim ring (thin cylinder, slightly wider than the disc).
            List<Matrix4x4> rim = new List<Matrix4x4>();
            rim.Add(Matrix4x4.TRS(new Vector3(c.x, c.y + 0.1f, c.z),
                Quaternion.identity, new Vector3(OceanBuilder.SkyPadRadius * 2f + 0.6f, 0.4f, OceanBuilder.SkyPadRadius * 2f + 0.6f)));
            PropMeshUtil.CreateCombined("SkyRimVoid", skyRoot.transform, PropMeshUtil.Cylinder,
                rim, WorldMaterials.NeonBlueFor(world), false);

            // Control tower at the north rim (same CupolaTurret model
            // as the Terran/Vossk sky stations).
            StructureModels.Place(skyRoot.transform, "CupolaTurret", "SkyTowerVoid",
                new Vector3(c.x, c.y + 3.8f, c.z + 15f), 0f, world);

            // Beacon mast at the south rim + beacon + a faint vertical
            // beam so the station is findable from the ground.
            List<Matrix4x4> mast = new List<Matrix4x4>();
            mast.Add(Matrix4x4.TRS(new Vector3(c.x, c.y + 6f, c.z - 15f),
                Quaternion.identity, new Vector3(0.6f, 12f, 0.6f)));
            PropMeshUtil.CreateCombined("SkyMastVoid", skyRoot.transform, PropMeshUtil.Cylinder,
                mast, WorldMaterials.ArchSilverFor(world), false);
            List<Matrix4x4> beacon = new List<Matrix4x4>();
            beacon.Add(Matrix4x4.TRS(new Vector3(c.x, c.y + 12.6f, c.z - 15f),
                Quaternion.identity, new Vector3(1.2f, 1.2f, 1.2f)));
            PropMeshUtil.CreateCombined("SkyBeaconVoid", skyRoot.transform, PropMeshUtil.Sphere,
                beacon, WorldMaterials.BeaconRedFor(world), false);
            List<Matrix4x4> beam = new List<Matrix4x4>();
            beam.Add(Matrix4x4.TRS(new Vector3(c.x, c.y + 40f, c.z),
                Quaternion.identity, new Vector3(3f, 80f, 3f)));
            // 2026-12-06 (build #173): explicit pink beam — the
            // ThemeColor rotation of the old cyan read violet
            // (hue ~293 deg), not the Void pink.
            PropMeshUtil.CreateCombined("SkyBeamVoid", skyRoot.transform, PropMeshUtil.Cylinder,
                beam, WorldMaterials.GetTransparentUnlit(new Color(1.00f, 0.25f, 0.75f, 0.10f)), false);

            // Perimeter lights around the rim.
            List<Matrix4x4> rimLights = new List<Matrix4x4>();
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2f / 8f;
                rimLights.Add(Matrix4x4.TRS(
                    new Vector3(c.x + Mathf.Cos(a) * 17f, c.y + 0.5f, c.z + Mathf.Sin(a) * 17f),
                    Quaternion.identity, new Vector3(0.8f, 0.8f, 0.8f)));
            }
            PropMeshUtil.CreateCombined("SkyRimLightsVoid", skyRoot.transform, PropMeshUtil.Sphere,
                rimLights, WorldMaterials.NeonBlueFor(world), false);

            // Garage trigger on the pad (dock: fly into the pad zone
            // and INTERACT — same garage, same roster).
            GameObject zoneObject = new GameObject("GarageZone_" + TownId.VoidSkyStation);
            zoneObject.transform.SetParent(skyRoot.transform, false);
            zoneObject.transform.position = new Vector3(c.x, c.y, c.z);
            GarageZone zone = zoneObject.AddComponent<GarageZone>();
            zone.Town = TownId.VoidSkyStation;
            zone.Radius = 15f;
        }

        private void BuildTownsForWorld(WorldId world, Transform parent, string nameSuffix)
        {
            // 2026-12-02 (build 17): the world's X offset (0 for
            // Terran, +20,000 for Vossk) — the stars are
            // placed around the world centre, so they need it; the
            // towns themselves are placed by TownPos, which is
            // already world-aware.
            float offsetX = WorldData.WorldOffsetFor(world);
            // 2026-11-29 cities rework: the plain palette boxes are gone.
            // Ring buildings are tapered glass towers (two glass materials,
            // shared by all towns); the hero tower uses the same lists.
            // One combined mesh per (source mesh, material) for ALL towns.
            //
            // 2026-11-29 cities DETAIL PASS: glass bodies are split by
            // taper variant (0.62 / 0.72 / 0.82) so the skyline varies —
            // 6 combined meshes instead of 2, still one draw call each.
            // The 0.72 lists keep the old "CityGlassBlue" names so the
            // headless verify script (TempCityVerify) still finds them.
            List<Matrix4x4>[,] glassByTaper = new List<Matrix4x4>[3, 2];
            for (int t = 0; t < 3; t++)
            {
                for (int g = 0; g < 2; g++)
                {
                    glassByTaper[t, g] = new List<Matrix4x4>();
                }
            }
            List<Matrix4x4> warmWindows = new List<Matrix4x4>();
            List<Matrix4x4> warmGold = new List<Matrix4x4>();
            List<Matrix4x4> warmRose = new List<Matrix4x4>();
            List<Matrix4x4> frameWhite = new List<Matrix4x4>();
            List<Matrix4x4> neonBlue = new List<Matrix4x4>();
            List<Matrix4x4> mullions = new List<Matrix4x4>();
            List<Matrix4x4> beaconRed = new List<Matrix4x4>();
            List<Matrix4x4> beaconWhite = new List<Matrix4x4>();
            List<Matrix4x4> terraceSlabs = new List<Matrix4x4>();
            List<Matrix4x4> neonRings = new List<Matrix4x4>();
            List<Matrix4x4> terraceGreen = new List<Matrix4x4>();
            List<Matrix4x4> crownFins = new List<Matrix4x4>();
            List<Matrix4x4> windows = new List<Matrix4x4>();
            List<Matrix4x4> roofs = new List<Matrix4x4>();
            List<Matrix4x4> poles = new List<Matrix4x4>();
            List<Matrix4x4> lamps = new List<Matrix4x4>();
            List<Matrix4x4> signs = new List<Matrix4x4>();
            // v5: neon trim per town (garage roof edge + door frame).
            // 2026-11-30 (Jesse: new towns): indexed by (int)TownId,
            // so the array spans all 19 ids (towns 0-2 and 14-18) —
            // the old length-3 array would index out of range for
            // the new towns (BuildTown reads neonByTown[(int)town]).
            // 2026-12-02 (build 17): 44 — the Vossk mirror towns
            // 22-43 index it too (same rule, same per-town batch).
            // 2026-12-05 (build #147 — Void homeworld): 66 — the
            // Void towns are ids 44-65, and the old length-44 array
            // would index out of range for every Void town.
            // 2026-12-08 (build #257): 174 — the Nivelian /
            // Midorian / Pirate towns are ids 100-173, and the old
            // length-66 array would index out of range for every
            // one of them (Pirate has 16 ground towns).
            // 2026-12-08 (build #266): 372 — the Water towns are
            // ids 350-371, and the old length-174 array would index
            // out of range for every one of them. Water builds no
            // ground towns (GroundTownsFor is empty), so nothing
            // indexes it today — the size is the same guard as
            // above, for the full TownId range.
            // 2026-12-11 (build #335 — rebuild Piece 7): 563 — the
            // copy-world towns are ids 438-557 (563 TownIds total,
            // 0-562). v306 added those ids but left this array at
            // 372, so building any duplicate world threw
            // IndexOutOfRangeException here (confirmed in build
            // #318). Same guard as above, for the full TownId range.
            // 2026-12-14 (build #384 / v376 — Jesse: cannot travel
            // to Earth by any means): build #383 appended Earth
            // TownIds 759-786 but left this array at 759, so
            // building Earth threw IndexOutOfRangeException at
            // EarthDusthaven (759) in the neon combine loop below
            // and every travel channel refused the trip. Sized
            // from the enum itself now — this exact stale-count
            // bug bit at 372, 563 and 759; it cannot bite again.
            List<Matrix4x4>[] neonByTown = new List<Matrix4x4>[WorldData.TownIdCount]; // v612: unnamed Stranger/Tortuga/Eden towns sit above the named enum
            for (int i = 0; i < neonByTown.Length; i++)
            {
                neonByTown[i] = new List<Matrix4x4>();
            }

            // 2026-11-30 model replacement: real-model part lists + load.
            // useModels false -> the old tapered-box / cylinder / cone
            // city (see LoadBuildingModels — any missing mesh falls the
            // whole city back, never a half-modelled one).
            ModelLists modelLists = new ModelLists();
            // #409: Apartment/Office/Poly are Terran buildings —
            // Terran/Earth only; other worlds procedural faction towers.
            bool useModels = (world == WorldId.Terran || world == WorldId.Earth)
                && LoadBuildingModels();
            // 2026-12-05 build 124: the GoF2 Vossk station meshes.
            // False if ANY part is missing — the Vossk towns then
            // keep the Terran building models (graceful fallback);
            // the Terran cities never depend on these meshes.
            // Build #408 (Jesse: Terran buildings on Dune and the
            // pirate outpost): town ring buildings wear the
            // world's own faction station mesh (Pirate ->
            // PirateStation, Midorian/pirate GoF2 -> Midorian,
            // Vossk/Nivelian/etc likewise via
            // StationMeshResourceFor). Terran/Earth keep Jesse's
            // Terran meshes; Dune-system worlds get sandstone
            // procedural towers (no Terran/Apartment/Office
            // models, no park trees); Kaamo keeps procedural
            // (club mesh never reused as housing).
            string factionStation = StationMaterials.StationMeshResourceFor(world);
            // #409: the station mesh is the space station, never
            // town housing — as a ring it made every town a grey
            // crystal-spire forest (Kaamo/G'ukkion screenshots).
            bool useStationModels = false;
            // 2026-12-13 (v373 piece A): Jesse's Terran buildings
            // replace the Terran ring models + Eden Prime infill
            // boxes. Terran only: Earth and Eden Prime are the same
            // WorldId.Terran world, so both get them; Void (the
            // other infill world) and every other world sharing
            // the Apartment / Office / Poly ring models keep them
            // byte-identical. False if any Terran mesh is missing
            // — Terran then keeps the old buildings (fallback).
            bool useTerranBuildings = (world == WorldId.Terran || world == WorldId.Earth) && LoadTerranBuildingModels();

            foreach (TownId t in WorldData.GroundTownsFor(world))
            {
                BuildTown(t, glassByTaper, warmWindows, warmGold, warmRose, frameWhite, neonBlue,
                    mullions, beaconRed, beaconWhite,
                    terraceSlabs, neonRings, terraceGreen, crownFins, windows, roofs, poles, lamps, signs, neonByTown, modelLists, useModels, useStationModels, useTerranBuildings, parent);
            }

            // 2026-12-05 (build #166 — Jesse: the entire Void surface
            // covered in buildings wherever there are no roads).
            // 2026-12-12 (build #377 — Jesse: "Make earth full of
            // buildings like the void planet"): Earth (Terran) gets
            // the same two-pass city infill, in Terran styling —
            // at Void density until build #379 / v371 (2026-12-12,
            // Jesse: Eden Prime buildings at half the current
            // density), which thins the Terran infill to half via
            // EdenPrimeInfillThinned; Void keeps full density.
            // The combined meshes below already use
            // GlassBlueFor(world)/warm window materials for the
            // world being built, so Earth reads blue-glass/warm-lit,
            // not Void pink. Other worlds keep towns + open land.
            // Runs after the town loop (the lists exist) and before the
            // CreateCombined calls below, so the infill matrices join
            // the same combined meshes — no new draw calls, no new
            // GameObjects; the glass colliders inherit the infill.
            if (world == WorldId.Void || world == WorldId.Terran || world == WorldId.Earth)
            {
                BuildCityInfill(world, glassByTaper, warmWindows, warmGold, warmRose, modelLists, useTerranBuildings);
                BuildCityBlocks(world, glassByTaper, warmWindows, warmGold, warmRose, modelLists, useTerranBuildings);
            }

            // Build #411 hard gate: on any non-Terran/Earth world
            // every staged-model list is emptied before combine --
            // Jesse's Terran meshes, Apartment/Office/Poly, park
            // trees, street lamps and station-ring lists alike --
            // so no caller path can leak them onto another planet.
            if (world != WorldId.Terran && world != WorldId.Earth)
            {
                for (int a = 0; a < 3; a++)
                {
                    for (int b = 0; b < 2; b++) modelLists.Glass[a, b].Clear();
                    modelLists.TerranInfillCollider[a].Clear();
                }
                for (int a = 0; a < 2; a++)
                {
                    modelLists.White[a].Clear();
                    modelLists.Accent[a].Clear();
                }
                modelLists.PolyTower.Clear();
                modelLists.LampPole.Clear();
                modelLists.LampGlow.Clear();
                modelLists.TreeGreen.Clear();
                modelLists.TreeTrunk.Clear();
                modelLists.TerranTall.Clear();
                modelLists.TerranSmall.Clear();
                modelLists.TerranTallInfill.Clear();
                modelLists.TerranSmallInfill.Clear();
                modelLists.VosskStationBase.Clear();
                modelLists.VosskStationEmissive.Clear();
                modelLists.VosskStationLights.Clear();
            }

            // Glass bodies, one combined mesh per (taper, material).
            // Taper 0.72 keeps the original names (TempCityVerify looks
            // for "CityGlassBlue" to check the hero tower height).
            string[] taperSuffix = new string[] { "_T62", "", "_T82" };
            float[] tapers = new float[] { 0.62f, 0.72f, 0.82f };
            for (int t = 0; t < 3; t++)
            {
                PropMeshUtil.CreateCombined("CityGlassBlue" + taperSuffix[t] + nameSuffix, parent,
                    PropMeshUtil.TaperedBoxFor(tapers[t]), glassByTaper[t, 0], WorldMaterials.GlassBlueFor(world), true);
                PropMeshUtil.CreateCombined("CityGlassBlueLight" + taperSuffix[t] + nameSuffix, parent,
                    PropMeshUtil.TaperedBoxFor(tapers[t]), glassByTaper[t, 1], WorldMaterials.GlassBlueLightFor(world), true);
            }
            // 2026-11-30 model replacement: one combined mesh per
            // (model part, material) for ALL towns. Glass bodies keep
            // the two blue tints and the colliders (vehicles collide
            // with towers); trim parts have no colliders. The hero
            // tower + crown tiers still live in the glassByTaper
            // meshes above, so "CityGlassBlue" keeps its ~120 m hero
            // height for the headless verify script.
            if (useModels && (world == WorldId.Terran || world == WorldId.Earth)) // #409 Terran only
            {
                PropMeshUtil.CreateCombined("CityApartmentGlass" + nameSuffix, parent,
                    apartmentGlassMesh, modelLists.Glass[0, 0], WorldMaterials.GlassBlueFor(world), true);
                PropMeshUtil.CreateCombined("CityApartmentGlassLight" + nameSuffix, parent,
                    apartmentGlassMesh, modelLists.Glass[0, 1], WorldMaterials.GlassBlueLightFor(world), true);
                PropMeshUtil.CreateCombined("CityApartmentWhite" + nameSuffix, parent,
                    apartmentWhiteMesh, modelLists.White[0], WorldMaterials.FrameWhiteFor(world), false);
                PropMeshUtil.CreateCombined("CityApartmentBrick" + nameSuffix, parent,
                    apartmentBrickMesh, modelLists.Accent[0], WorldMaterials.TowerBrickFor(world), false);
                PropMeshUtil.CreateCombined("CityOfficeGlass" + nameSuffix, parent,
                    officeGlassMesh, modelLists.Glass[1, 0], WorldMaterials.GlassBlueFor(world), true);
                PropMeshUtil.CreateCombined("CityOfficeGlassLight" + nameSuffix, parent,
                    officeGlassMesh, modelLists.Glass[1, 1], WorldMaterials.GlassBlueLightFor(world), true);
                PropMeshUtil.CreateCombined("CityOfficeWhite" + nameSuffix, parent,
                    officeWhiteMesh, modelLists.White[1], WorldMaterials.FrameWhiteFor(world), false);
                PropMeshUtil.CreateCombined("CityOfficeRed" + nameSuffix, parent,
                    officeRedMesh, modelLists.Accent[1], WorldMaterials.BeaconRedFor(world), false);
                PropMeshUtil.CreateCombined("CityPolyTower" + nameSuffix, parent,
                    polyTowerMesh, modelLists.PolyTower, WorldMaterials.PolyTowerFor(world), true);
                PropMeshUtil.CreateCombined("CityStreetLampPole" + nameSuffix, parent,
                    streetLampPoleMesh, modelLists.LampPole, WorldMaterials.Get(PoleColorFor(world), 0.6f, 0.4f), false);
                PropMeshUtil.CreateCombined("CityStreetLampGlow" + nameSuffix, parent,
                    streetLampGlowMesh, modelLists.LampGlow, WorldMaterials.GetEmissive(LampColorFor(world)), false);
            }
            // 2026-12-13 (v373 piece A): Jesse's Terran buildings.
            // Ring towers are one combined mesh per model with
            // colliders, like the Apartment / Office / Poly bodies
            // they replace in Terran. The infill LODs are chunked
            // combined meshes (frustum culling; ~23k instances at
            // Eden Prime half density) with the old tapered-box
            // collider kept as a collider-only mesh per taper, so
            // collision, density, positions and sizes are exactly
            // the v372 ones — only the visible building changes.
            // Lists are empty in every other world (no-ops).
            if (useTerranBuildings && !WorldData.IsDuneWorld(world)) // #409
            {
                // Build #383: manual normalised combine with
                // pinned bounds + visible-box fallback (see
                // PropMeshUtil.CreateTerranCombined) instead of
                // CombineMeshes / chunked CombineMeshes.
                PropMeshUtil.CreateTerranCombined("CityTerranSkyscraper" + nameSuffix, parent,
                    terranSkyscraperMesh, modelLists.TerranTall, WorldMaterials.TerranSkyscraper, true,
                    WorldMaterials.GlassBlueFor(world), world);
                PropMeshUtil.CreateTerranCombined("CityTerranSmallBuilding" + nameSuffix, parent,
                    terranSmallBuildingMesh, modelLists.TerranSmall, WorldMaterials.TerranSmallBuilding, true,
                    WorldMaterials.GlassBlueFor(world), world);
                PropMeshUtil.CreateTerranInstanced("CityTerranSkyscraperInfill" + nameSuffix, parent,
                    terranSkyscraperInfillMesh, modelLists.TerranTallInfill, WorldMaterials.TerranSkyscraper,
                    WorldMaterials.GlassBlueFor(world), world);
                PropMeshUtil.CreateTerranInstanced("CityTerranSmallBuildingInfill" + nameSuffix, parent,
                    terranSmallBuildingInfillMesh, modelLists.TerranSmallInfill, WorldMaterials.TerranSmallBuilding,
                    WorldMaterials.GlassBlueFor(world), world);
                for (int t = 0; t < 3; t++)
                {
                    PropMeshUtil.CreateColliderOnly("CityTerranInfillCollider" + taperSuffix[t] + nameSuffix,
                        parent, PropMeshUtil.TaperedBoxFor(tapers[t]), modelLists.TerranInfillCollider[t]);
                }
            }
            // 2026-12-05 build 124: Vossk towns are built from the
            // GoF2 Vossk station mesh, not the Terran building
            // models — one combined mesh per station part (base /
            // emissive / lights_add), all three sharing the same
            // instance matrices. The base keeps the collider (the
            // vehicle must stop on a station building, like on a
            // glass tower); the emissive + lights parts have none.
            // In Terran, or when the station meshes failed to load,
            // the Vossk station lists are empty and these no-op —
            // the Terran combined meshes above are untouched.
            if (useStationModels && !WorldData.IsDuneWorld(world)) // #409
            {
                PropMeshUtil.CreateCombined("FactionStationBase" + nameSuffix, parent,
                    vosskStationBaseMesh, modelLists.VosskStationBase, StationMaterials.StationBaseFor(factionStation), true);
                PropMeshUtil.CreateCombined("FactionStationEmissive" + nameSuffix, parent,
                    vosskStationEmissiveMesh, modelLists.VosskStationEmissive, StationMaterials.StationEmissiveFor(factionStation), false);
                PropMeshUtil.CreateCombined("FactionStationLights" + nameSuffix, parent,
                    vosskStationLightsMesh, modelLists.VosskStationLights, StationMaterials.StationLightsFor(factionStation), false);
            }
            PropMeshUtil.CreateCombined("CityWarmWindows" + nameSuffix, parent, PropMeshUtil.Cube,
                warmWindows, WorldMaterials.WarmWindowFor(world), false);
            PropMeshUtil.CreateCombined("CityWarmGold" + nameSuffix, parent, PropMeshUtil.Cube,
                warmGold, WorldMaterials.WarmWindowGoldFor(world), false);
            PropMeshUtil.CreateCombined("CityWarmRose" + nameSuffix, parent, PropMeshUtil.Cube,
                warmRose, WorldMaterials.WarmWindowRoseFor(world), false);
            PropMeshUtil.CreateCombined("CityFrameWhite" + nameSuffix, parent, PropMeshUtil.Cube,
                frameWhite, WorldMaterials.FrameWhiteFor(world), false);
            PropMeshUtil.CreateCombined("CityNeonBlue" + nameSuffix, parent, PropMeshUtil.Cube,
                neonBlue, WorldMaterials.NeonBlueFor(world), false);
            PropMeshUtil.CreateCombined("CityMullions" + nameSuffix, parent, PropMeshUtil.Cube,
                mullions, WorldMaterials.MullionDarkFor(world), false);
            PropMeshUtil.CreateCombined("CityBeaconRed" + nameSuffix, parent, PropMeshUtil.Cube,
                beaconRed, WorldMaterials.BeaconRedFor(world), false);
            PropMeshUtil.CreateCombined("CityBeaconWhite" + nameSuffix, parent, PropMeshUtil.Cube,
                beaconWhite, WorldMaterials.BeaconWhiteFor(world), false);
            PropMeshUtil.CreateCombined("CityTerraceSlabs" + nameSuffix, parent, PropMeshUtil.Cylinder,
                terraceSlabs, WorldMaterials.FrameWhiteFor(world), false);
            PropMeshUtil.CreateCombined("CityNeonRings" + nameSuffix, parent, PropMeshUtil.Cylinder,
                neonRings, WorldMaterials.NeonBlueFor(world), false);
            // 2026-11-30 model replacement: rooftop-garden + hero-terrace
            // trees are real Park Trees (vinish.dev) when the models
            // loaded — the terraceGreen matrices (roof caps + hero
            // terraces) are reused for both parts; otherwise the old
            // green cones.
            // 2026-12-05 (build #147 — Void homeworld): NO trees in
            // the Void city — a lava-ringed cybernetic city has no
            // natural props, so the terrace-tree meshes are skipped
            // here (the matrices are simply never combined); the
            // terrace slabs + pink neon rings above stay.
            if (world != WorldId.Void)
            {
                if (useModels)
                {
                    if (!WorldData.IsDuneWorld(world)) modelLists.TreeGreen.AddRange(terraceGreen); // #408 no park trees on Dune
                    if (!WorldData.IsDuneWorld(world)) modelLists.TreeTrunk.AddRange(terraceGreen);
                    PropMeshUtil.CreateCombined("CityTerraceTree" + nameSuffix, parent,
                        parkTreeGreenMesh, modelLists.TreeGreen, WorldMaterials.TerraceGreenFor(world), false);
                    PropMeshUtil.CreateCombined("CityTerraceTrunk" + nameSuffix, parent,
                        parkTreeTrunkMesh, modelLists.TreeTrunk, WorldMaterials.TowerTreeTrunkFor(world), false);
                }
                else
                {
                    PropMeshUtil.CreateCombined("CityTerraceGreen" + nameSuffix, parent, PropMeshUtil.Cone,
                        terraceGreen, WorldMaterials.TerraceGreenFor(world), false);
                }
            }
            PropMeshUtil.CreateCombined("CityCrownFins" + nameSuffix, parent, PropMeshUtil.Cone,
                crownFins, WorldMaterials.FrameWhiteFor(world), false);
            // v5: windows are emissive cyan, not dark glass. (The
            // only entry used to be the garage door — gone with the
            // hangar-mesh exterior, 2026-12-02 — so this batch is
            // empty now and CreateCombined no-ops on it.)
            PropMeshUtil.CreateCombined("TownWindows" + nameSuffix, parent, PropMeshUtil.Cube,
                windows, WorldMaterials.GetEmissive(WindowColorFor(world)), false);
            PropMeshUtil.CreateCombined("TownRoofs" + nameSuffix, parent, PropMeshUtil.Cube,
                roofs, WorldMaterials.Get(RoofColorFor(world)), false);
            PropMeshUtil.CreateCombined("TownLightPoles" + nameSuffix, parent, PropMeshUtil.Cylinder,
                poles, WorldMaterials.Get(PoleColorFor(world), 0.6f, 0.4f), false);
            // 2026-11-30 model replacement: lamps is empty when
            // useModels — the garage lamps are the StreetLamp model
            // (CityStreetLampGlow above); the cube list is the
            // procedural fallback and no-ops on empty.
            PropMeshUtil.CreateCombined("TownLamps" + nameSuffix, parent, PropMeshUtil.Cube,
                lamps, WorldMaterials.GetEmissive(LampColorFor(world)), false);
            PropMeshUtil.CreateCombined("TownSigns" + nameSuffix, parent, PropMeshUtil.Cube,
                signs, WorldMaterials.Get(SignColorFor(world)), false);
            // v5: one neon-trim mesh per town (town accent colour).
            // 2026-11-30 (Jesse: new towns): all 8 towns; indexed by
            // (int)town, not by position in this array.
            TownId[] towns = WorldData.GroundTownsFor(world);
            for (int i = 0; i < towns.Length; i++)
            {
                PropMeshUtil.CreateCombined("TownNeon_" + towns[i] + nameSuffix, parent, PropMeshUtil.Cube,
                    neonByTown[(int)towns[i]], WorldMaterials.GetEmissive(NeonColor(towns[i])), false);
            }
            // Build #396 (Jesse 2026-12-17): clouds removed
            // from all planets — no cloud meshes are built
            // for any world through this shared builder.
            // Faint stars fading in high up (2026-11-29 detail pass):
            // tiny white boxes, kept inside the 1000 m camera far
            // plane and dimmed by fog at range, so they read as a
            // subtle sprinkle above the sunset, not a starfield.
            // 2026-11-29 DAY/NIGHT CYCLE: stars are their own mesh
            // ("CityStars") on the transparent StarMaterial — no
            // longer folded into the white beacons — so the cycle can
            // fade them in at night (alpha 1) and hide them by day
            // (alpha 0). +1 draw call.
            List<Matrix4x4> stars = new List<Matrix4x4>();
            BuildStars(stars, offsetX);
            PropMeshUtil.CreateCombined("CityStars" + nameSuffix, parent, PropMeshUtil.Cube,
                stars, WorldMaterials.StarMaterial, false);
            // 2026-12-13 (build 372 — Sol terrains like real
            // life): Saturn's rings in the ground sky — three
            // tilted pale-gold bands overhead (the space planet
            // already wears its ring disc, build #377; from the
            // surface the rings arc across the sky). Flattened
            // boxes on a plane tilted 18 degrees, centred over
            // the land at y 430, radii 620/700/780 — inside the
            // 1,000 m ground far plane from the centre towns,
            // like the stars above. No colliders: flying
            // through a band is a visual pass-through.
            // One combined mesh.
            if (world == WorldId.Saturn)
            {
                List<Matrix4x4> ringBands = new List<Matrix4x4>();
                float tilt = 18f * Mathf.Deg2Rad;
                for (int band = 0; band < 3; band++)
                {
                    float radius = 620f + band * 80f;
                    for (int i = 0; i < 72; i++)
                    {
                        float a = i * (Mathf.PI * 2f / 72f);
                        Vector3 pos = new Vector3(
                            offsetX + Mathf.Cos(a) * radius,
                            430f + Mathf.Sin(a) * radius * Mathf.Sin(tilt),
                            600f + Mathf.Sin(a) * radius * Mathf.Cos(tilt));
                        ringBands.Add(Matrix4x4.TRS(pos,
                            Quaternion.Euler(18f, -a * Mathf.Rad2Deg, 0f),
                            new Vector3(62f, 3f, 55f)));
                    }
                }
                PropMeshUtil.CreateCombined("SaturnSkyRing" + nameSuffix, parent,
                    PropMeshUtil.Cube, ringBands,
                    JumpGateSystem.MakeTransparentUnlit(
                        new Color(0.88f, 0.78f, 0.55f, 0.32f)), false);
            }
        }

        // 2026-12-05 (build #166 — Jesse: the entire Void surface
        // covered in buildings wherever there are no roads).
        // The 8 towns are dense cores already (ring + hero + garage);
        // this fills the REST of the Void landmass with cheap tapered
        // glass towers on a 30 m grid — the same combined meshes as
        // the hero towers (glassByTaper, one draw call per taper/tint),
        // one pink window band per lit tower in the warm-window lists
        // (in Void all three window tones are pink, #173 — cyan
        // in #161). Simulated
        // counts (build166/verify_build166.py mirrors this method
        // exactly): 24,924 grid points, 23,426 kept, ~492k tris,
        // ~984k verts, ~30 MB vertex data; the Void city totals
        // ~644k faces (4.2x the ~152k of the 8 towns alone).
        // Land = inside the Void land rect: the lava quads exist only
        // OUTSIDE the rect (OceanBuilder.BuildLava), so no height test
        // is needed — low valleys inside the rect are dry land
        // (Timberfall sits at -7 m) and the lava check itself
        // (LavaDamage.IsInLava) requires IsOutsideLandRect. If #165
        // extends lava over part of the land rect, add its lava test
        // here. The MeshCollider on the glass combined meshes grows
        // to ~281k tris — the one load-time cost to watch on the
        // phone (Void builds once per session). NPCs have no building
        // collision (ResolveCollisions is player-only), so the infill
        // cannot strand them — they clip through infill towers exactly
        // as they already do through town ring towers.
        // 2026-12-12 (build #377): Earth-only keep-clear zones the
        // Void pass never needed (Void has no mine, no target
        // range): the mine surface entrance/return around (40,-10)
        // and the target range at (1800,-300). Towns/roads/sky
        // station already clear via the shared rules.
        // 2026-12-13 (build #382 / v374 — Jesse colliding with
        // something invisible at the Eden Prime stunt area gate):
        // the stunt gate (-450,-450, StuntGate.TerranGateXZ) was
        // missing here. It sits 212 m from Dusthaven, outside the
        // 150 m town exclusion, so infill towers spawned on top
        // of it — re-derived placement puts a 17.8x16.1 m, 23.8 m
        // tall tower 9.4 m from the ring centre (inside the 12 m
        // ring) and another 17.2 m away. Their tapered-box
        // colliders blocked the gate approach at ground and
        // flight height. 90 m clears the ring, the 40 m arrival
        // point and the Dusthaven approach corridor.
        private static bool EarthInfillBlocked(WorldId world, float x, float z)
        {
            if (world != WorldId.Terran && world != WorldId.Earth)
            {
                return false;
            }
            x -= WorldData.WorldOffsetFor(world);
            // Build #387: radii grow by ~45 m, the extra
            // half-diagonal of a 5x tall infill footprint
            // (max ~56 m vs ~11 m before), so a giant tower
            // centre can never put its skirt in the zone.
            float gdx = x + 450f;
            float gdz = z + 450f;
            if (gdx * gdx + gdz * gdz <= 135f * 135f)
            {
                return true;
            }
            float mdx = x - 40f;
            float mdz = z + 10f;
            if (mdx * mdx + mdz * mdz <= 105f * 105f)
            {
                return true;
            }
            float rdx = x - 1800f;
            float rdz = z + 300f;
            return rdx * rdx + rdz * rdz <= 295f * 295f;
        }

        // 2026-12-12 (build #379 / v371 — Jesse: Eden Prime
        // buildings at half the current density): Eden Prime is
        // WorldId.Terran (the same world Earth reuses — there is
        // no separate Earth world), and its building density is
        // the two-pass city infill below, added at full Void
        // density in build #377. Halving is a deterministic
        // hash thin, Terran only: each infill cell independently
        // keeps its building with probability 1/2 (new salts
        // 201/202, clear of pass salts 1-9 and 101-109), so
        // both passes place half as many buildings while every
        // kept building stays exactly where and as sized as
        // before — grid, jitter, sizes, road/town clearances
        // untouched. Void (the only other infill world) is
        // byte-identical: the world test short-circuits before
        // the hash. The town ring buildings (8 per town in
        // BuildTown, shared by every world) are NOT thinned —
        // they are the town cores the infill fills around, and
        // halving them would change every world.
        private static bool EdenPrimeInfillThinned(WorldId world, int ix, int iz, int salt)
        {
            return (world == WorldId.Terran || world == WorldId.Earth) && InfillHash(ix, iz, salt) >= 0.5f;
        }

        // 2026-12-13 (build #382 / v374 — Jesse: random
        // collisions anywhere on the Terran surface): v373 kept
        // the old full-size tapered-box collider (14-24 m wide,
        // taper 0.62-0.82 at the top) around Jesse's building
        // models, whose silhouettes are irregular spires — wide
        // skirt at the base, ~0.60 of footprint at upper-mid
        // height, ~0.32 at the top (measured on the staged
        // infill OBJs). Every infill building therefore carried
        // invisible box corners/walls metres outside the visible
        // model, and infill covers the whole landmass, so the
        // player hit invisible walls at random anywhere on
        // Eden Prime/Earth. The collider is now two stacked
        // tapered boxes approximating the silhouette: lower half
        // at 0.85 (tall) / 0.92 (small) of footprint, upper half
        // at 0.55 / 0.62 (the box taper then narrows the top to
        // ~0.34-0.45 / ~0.38-0.51, matching the spire). No part
        // of the collider stands more than ~1 m outside the
        // visible model; the widest visual band may clip in by
        // up to ~2 m before contact, which reads as touching
        // the building instead of an invisible wall. Same
        // combined collider-only meshes, twice the 12-tri boxes.
        // Build #392: the collider is derived from the VISUAL
        // matrix itself. Before, callers passed a separate
        // matrix (full w x h x d at 5x) while the visual is
        // narrower and taller (tall 0.72w x 1.6h, small
        // 0.85w x 1.3h), so the lower collider stood up to
        // 7.8 m per side OUTSIDE the visible building (an
        // invisible wall the avoidance steered around) and
        // the spire top above the collider had no collision
        // at all. Now: lower half 0.95 of the visual
        // footprint, upper half 0.60 (tall spire) / 0.65
        // (small) of it, full visual height — no part of the
        // collider stands outside the visual silhouette box.
        private static void AddTerranInfillCollider(List<Matrix4x4> list,
            Matrix4x4 visualMatrix, bool tall)
        {
            float lower = 0.95f;
            float upper = tall ? 0.60f : 0.65f;
            list.Add(visualMatrix * Matrix4x4.TRS(
                new Vector3(0f, -0.25f, 0f), Quaternion.identity,
                new Vector3(lower, 0.5f, lower)));
            list.Add(visualMatrix * Matrix4x4.TRS(
                new Vector3(0f, 0.25f, 0f), Quaternion.identity,
                new Vector3(upper, 0.5f, upper)));
        }

        private void BuildCityInfill(WorldId world, List<Matrix4x4>[,] glassByTaper,
            List<Matrix4x4> warmWindows, List<Matrix4x4> warmGold, List<Matrix4x4> warmRose,
            ModelLists modelLists, bool useTerranBuildings)
        {
            // Build #387 (5x Terran buildings): grid 30 -> 100 m
            // (tall visual footprint max 86.4 x 72 m, jitter
            // +-4 m, so neighbours keep >= ~5 m gap), town
            // exclusion 150 -> 550 m (5x ring reach ~467 m +
            // infill half-diagonal ~56 m would overlap the
            // ring inside that), SkyStation 30 -> 90 m.
            // Void (useTerranBuildings false) keeps the
            // historical constants exactly.
            float spacing = useTerranBuildings ? 100f : 30f;
            float townExclusion = useTerranBuildings ? 550f : 150f;
            float skyExclusion = useTerranBuildings ? 90f : 30f;
            const float roadClearance = 12f;
            float xMin = WorldData.LandMinXFor(world);
            float xMax = WorldData.LandMaxXFor(world);
            float zMin = WorldData.LandMinZ;
            float zMax = WorldData.LandMaxZ;
            TownId[] towns = WorldData.GroundTownsFor(world);
            Vector2[] townCentres = new Vector2[towns.Length];
            for (int i = 0; i < towns.Length; i++)
            {
                Vector3 p = WorldData.TownPos(towns[i]);
                townCentres[i] = new Vector2(p.x, p.z);
            }
            // SkyStation ground projection — the find-me beam drops from
            // the floating platform, so keep its footprint clear.
            Vector2 skyGround = new Vector2(
                WorldData.WorldOffsetFor(world) + OceanBuilder.SkyStationCentre.x,
                OceanBuilder.SkyStationCentre.z);
            int nx = Mathf.FloorToInt((xMax - xMin) / spacing) + 1;
            int nz = Mathf.FloorToInt((zMax - zMin) / spacing) + 1;
            int placed = 0;
            for (int ix = 0; ix < nx; ix++)
            {
                for (int iz = 0; iz < nz; iz++)
                {
                    // Build #379 / v371: Eden Prime (Terran) at
                    // half density — see EdenPrimeInfillThinned.
                    // FirstPassTowerKept mirrors this exact test.
                    if (EdenPrimeInfillThinned(world, ix, iz, 201))
                    {
                        continue;
                    }
                    // Deterministic jitter (+-4 m) so the grid does not
                    // read as a perfect lattice from the air.
                    float x = xMin + ix * spacing + (InfillHash(ix, iz, 1) - 0.5f) * 8f;
                    float z = zMin + iz * spacing + (InfillHash(ix, iz, 2) - 0.5f) * 8f;
                    // Outside the rect is lava sea (beach ramp down to
                    // the seabed) — jitter must never put a tower there.
                    if (x < xMin || x > xMax || z < zMin || z > zMax)
                    {
                        continue;
                    }
                    // Town cores own their ring (to 125 m) + hero (to
                    // 124 m) + garage + driveway — 150 m clears them all
                    // with a half-width to spare. Driveways need no
                    // separate check: every driveway lies within ~60 m
                    // of its town centre, inside this exclusion.
                    bool blocked = false;
                    for (int t = 0; t < townCentres.Length; t++)
                    {
                        float dx = x - townCentres[t].x;
                        float dz = z - townCentres[t].y;
                        if (dx * dx + dz * dz <= townExclusion * townExclusion)
                        {
                            blocked = true;
                            break;
                        }
                    }
                    if (blocked)
                    {
                        continue;
                    }
                    float sdx = x - skyGround.x;
                    float sdz = z - skyGround.y;
                    if (sdx * sdx + sdz * sdz <= skyExclusion * skyExclusion)
                    {
                        continue;
                    }
                    if (EarthInfillBlocked(world, x, z))
                    {
                        continue;
                    }
                    float w = 14f + InfillHash(ix, iz, 3) * 10f;
                    float d = 12f + InfillHash(ix, iz, 4) * 8f;
                    float h = 12f + InfillHash(ix, iz, 5) * 26f;
                    // Clearance is per-building (12 m + half-width), so
                    // no tower ever touches a road — the ring code's
                    // flat 12 m lets the widest towers overlap the
                    // road edge by up to 2 m. Build #387: a 5x
                    // Terran tower clears by its visual
                    // half-diagonal (0.72 aspect x scale / 2 *
                    // sqrt(w^2+d^2)), not the unscaled half-width.
                    float roadHalf = useTerranBuildings
                        ? 0.72f * TerranBuildingScale * 0.5f * Mathf.Sqrt(w * w + d * d)
                        : Mathf.Max(w, d) * 0.5f;
                    if (RoadBuilder.DistanceToRoad(new Vector3(x, 0f, z)) <= roadClearance + roadHalf)
                    {
                        continue;
                    }
                    // City-block yaw: 0 or 90 degrees, so the towers
                    // read as planned blocks rather than a radial fan.
                    float yaw = InfillHash(ix, iz, 6) < 0.5f ? 0f : 90f;
                    // Build #390: base flush on slopes. Terran
                    // visual footprint is 0.72 x 5x; Void box is
                    // w x d. Visual and collider share this base.
                    float y = useTerranBuildings
                        ? GroundedBaseY(x, z,
                            w * 0.36f * TerranBuildingScale,
                            d * 0.36f * TerranBuildingScale, yaw)
                        : GroundedBaseY(x, z, w * 0.5f, d * 0.5f, yaw);
                    Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                    Matrix4x4 towerMatrix = Matrix4x4.TRS(
                        new Vector3(x, y + h * 0.5f, z), rot, new Vector3(w, h, d));
                    int taperIdx = (int)(InfillHash(ix, iz, 7) * 3f) % 3;
                    int glassIdx = (int)(InfillHash(ix, iz, 8) * 2f) % 2;
                    // 2026-12-13 (v373 piece A): in Terran the tall
                    // infill building is Jesse's skyscraper (infill
                    // LOD) at the exact same matrix; the tapered
                    // box survives only as the collider, and the
                    // lit window band is skipped (it is sized to
                    // the box and would float around the spire —
                    // the model's own texture carries its windows).
                    // Grid, jitter, sizes, half-density thin and
                    // clearances above are untouched. Void keeps
                    // the tapered box + band byte-identical.
                    if (useTerranBuildings)
                    {
                        // Build #385: spire aspect — the old
                        // stubby matrix squashed the model
                        // into a tapered block. Narrower +
                        // taller reads as Jesse's skyscraper.
                        // Build #387: the whole matrix scales
                        // 5x about the ground point (centre
                        // height and size together, base stays
                        // on the terrain), and the collider
                        // towerMatrix scales the same way so
                        // collision keeps its exact v378
                        // proportions to the visual.
                        Matrix4x4 tallVisual = Matrix4x4.TRS(
                            new Vector3(x, y + h * 0.8f * TerranBuildingScale, z), rot,
                            new Vector3(w * 0.72f * TerranBuildingScale,
                                h * 1.6f * TerranBuildingScale,
                                d * 0.72f * TerranBuildingScale));
                        modelLists.TerranTallInfill.Add(tallVisual);
                        AddTerranInfillCollider(modelLists.TerranInfillCollider[taperIdx],
                            tallVisual, true);
                        placed++;
                        continue;
                    }
                    glassByTaper[taperIdx, glassIdx].Add(towerMatrix);
                    // One lit window band at mid-height (beltY 0.05),
                    // same taper math as AddGlassTowerTrim; 3 in 4 lit,
                    // tone cycles the three warm lists (all pink in Void, #173).
                    int variant = (int)(InfillHash(ix, iz, 9) * 4f) % 4;
                    if (variant != 0)
                    {
                        float taper = 0.62f + 0.10f * taperIdx;
                        float slope = (1f - taper) * 0.5f;
                        float half = 0.5f - slope * (0.05f + 0.5f);
                        float s = 2f * half + 0.04f;
                        List<Matrix4x4> target = variant == 1 ? warmWindows
                            : (variant == 2 ? warmGold : warmRose);
                        target.Add(towerMatrix * Matrix4x4.TRS(
                            new Vector3(0f, 0.05f, 0f), Quaternion.identity,
                            new Vector3(s, 1.2f / h, s)));
                    }
                    placed++;
                }
            }
            Debug.Log("[TownBuilder] " + world + " infill: " + placed + " buildings over the landmass.");
        }

        // 2026-12-05 (build #170 — Jesse: keep the buildings where
        // they are, add a lot more on the land where there are no
        // roads). Second pass over the same land rect: a 30 m grid
        // offset by (15, 15) m, so the new blocks sit in the gaps
        // between the first-pass towers. The first pass is NOT
        // touched — its grid, jitter, sizes and hashes are identical,
        // so every one of its 23,426 buildings stays exactly where
        // it is. The new blocks are smaller (6–10 m wide, 6–20 m
        // tall) with tighter jitter (±2 m), and each one must clear
        // a 2 m gap to every kept first-pass neighbour, so the city
        // densifies without the blocks ever intersecting the towers.
        // Same keep rules as the first pass (inside the rect, >150 m
        // from town centres, >30 m from the SkyStation projection,
        // DistanceToRoad > 12 + w/2) and the same combined meshes —
        // zero new draw calls, zero new GameObjects. Hash salts
        // 101–109 so the second pass's random values never collide
        // with the first pass's salts 1–9 at the same cell.
        private void BuildCityBlocks(WorldId world, List<Matrix4x4>[,] glassByTaper,
            List<Matrix4x4> warmWindows, List<Matrix4x4> warmGold, List<Matrix4x4> warmRose,
            ModelLists modelLists, bool useTerranBuildings)
        {
            // Build #387: same 100 m grid as the tall pass,
            // offset half a cell (50 m) so small buildings
            // sit between the giants; exclusions match the
            // tall pass. Void keeps 30 / 15 / 150 / 30.
            float spacing = useTerranBuildings ? 100f : 30f;
            float offset = useTerranBuildings ? 50f : 15f;
            float townExclusion = useTerranBuildings ? 550f : 150f;
            float skyExclusion = useTerranBuildings ? 90f : 30f;
            const float roadClearance = 12f;
            const float minGap = 2f;
            float xMin = WorldData.LandMinXFor(world);
            float xMax = WorldData.LandMaxXFor(world);
            float zMin = WorldData.LandMinZ;
            float zMax = WorldData.LandMaxZ;
            TownId[] towns = WorldData.GroundTownsFor(world);
            Vector2[] townCentres = new Vector2[towns.Length];
            for (int i = 0; i < towns.Length; i++)
            {
                Vector3 p = WorldData.TownPos(towns[i]);
                townCentres[i] = new Vector2(p.x, p.z);
            }
            // SkyStation ground projection — the find-me beam drops from
            // the floating platform, so keep its footprint clear.
            Vector2 skyGround = new Vector2(
                WorldData.WorldOffsetFor(world) + OceanBuilder.SkyStationCentre.x,
                OceanBuilder.SkyStationCentre.z);
            int nx = Mathf.FloorToInt((xMax - xMin) / spacing) + 1;
            int nz = Mathf.FloorToInt((zMax - zMin) / spacing) + 1;
            int placed = 0;
            for (int jx = 0; jx < nx; jx++)
            {
                for (int jz = 0; jz < nz; jz++)
                {
                    // Build #379 / v371: Eden Prime (Terran) at
                    // half density, second pass too — see
                    // EdenPrimeInfillThinned (salt 202).
                    if (EdenPrimeInfillThinned(world, jx, jz, 202))
                    {
                        continue;
                    }
                    // Tighter jitter (+-2 m) than the first pass: the
                    // blocks sit between towers, so there is less
                    // room to wander.
                    float x = xMin + offset + jx * spacing + (InfillHash(jx, jz, 101) - 0.5f) * 4f;
                    float z = zMin + offset + jz * spacing + (InfillHash(jx, jz, 102) - 0.5f) * 4f;
                    // Outside the rect is lava sea (beach ramp down to
                    // the seabed) — jitter must never put a block there.
                    if (x < xMin || x > xMax || z < zMin || z > zMax)
                    {
                        continue;
                    }
                    // Town cores own their ring (to 125 m) + hero (to
                    // 124 m) + garage + driveway — 150 m clears them all
                    // with a half-width to spare.
                    bool blocked = false;
                    for (int t = 0; t < townCentres.Length; t++)
                    {
                        float dx = x - townCentres[t].x;
                        float dz = z - townCentres[t].y;
                        if (dx * dx + dz * dz <= townExclusion * townExclusion)
                        {
                            blocked = true;
                            break;
                        }
                    }
                    if (blocked)
                    {
                        continue;
                    }
                    float sdx = x - skyGround.x;
                    float sdz = z - skyGround.y;
                    if (sdx * sdx + sdz * sdz <= skyExclusion * skyExclusion)
                    {
                        continue;
                    }
                    if (EarthInfillBlocked(world, x, z))
                    {
                        continue;
                    }
                    float w = 6f + InfillHash(jx, jz, 103) * 4f;
                    float d = 6f + InfillHash(jx, jz, 104) * 4f;
                    float h = 6f + InfillHash(jx, jz, 105) * 14f;
                    // Clearance is per-building (12 m + half-width), so
                    // no block ever touches a road. Build #387:
                    // 5x Terran blocks clear by visual
                    // half-diagonal (0.85 aspect x scale / 2 *
                    // sqrt(w^2+d^2)).
                    float roadHalf = useTerranBuildings
                        ? 0.85f * TerranBuildingScale * 0.5f * Mathf.Sqrt(w * w + d * d)
                        : Mathf.Max(w, d) * 0.5f;
                    if (RoadBuilder.DistanceToRoad(new Vector3(x, 0f, z)) <= roadClearance + roadHalf)
                    {
                        continue;
                    }
                    // 2 m clearance to every kept first-pass tower in
                    // the four cells around this one — without it the
                    // 21 m diagonal spacing would let the blocks
                    // intersect the (up to 24 m wide) towers.
                    // Build #387: at 5x the gap is measured
                    // between visual footprints (small max
                    // dimension 0.85 x 5 x max(w,d)).
                    float footprint = useTerranBuildings
                        ? 0.85f * TerranBuildingScale * Mathf.Max(w, d) : w;
                    if (!ClearOfFirstPassTowers(world, jx, jz, x, z, footprint, minGap, townCentres, skyGround, useTerranBuildings))
                    {
                        continue;
                    }
                    // City-block yaw: 0 or 90 degrees, so the blocks
                    // read as planned blocks rather than a radial fan.
                    float yaw = InfillHash(jx, jz, 106) < 0.5f ? 0f : 90f;
                    // Build #390: base flush on slopes (see tall pass).
                    float y = useTerranBuildings
                        ? GroundedBaseY(x, z,
                            w * 0.425f * TerranBuildingScale,
                            d * 0.425f * TerranBuildingScale, yaw)
                        : GroundedBaseY(x, z, w * 0.5f, d * 0.5f, yaw);
                    Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                    Matrix4x4 towerMatrix = Matrix4x4.TRS(
                        new Vector3(x, y + h * 0.5f, z), rot, new Vector3(w, h, d));
                    int taperIdx = (int)(InfillHash(jx, jz, 107) * 3f) % 3;
                    int glassIdx = (int)(InfillHash(jx, jz, 108) * 2f) % 2;
                    // 2026-12-13 (v373 piece A): in Terran the
                    // small second-pass building is Jesse's small
                    // building (infill LOD) at the exact same
                    // matrix, tapered box kept as collider only,
                    // window band skipped — same rule as the tall
                    // first pass above. Void byte-identical.
                    if (useTerranBuildings)
                    {
                        // Build #387: 5x about the ground point,
                        // collider scaled with the visual (see
                        // the tall pass).
                        Matrix4x4 smallVisual = Matrix4x4.TRS(
                            new Vector3(x, y + h * 0.65f * TerranBuildingScale, z), rot,
                            new Vector3(w * 0.85f * TerranBuildingScale,
                                h * 1.3f * TerranBuildingScale,
                                d * 0.85f * TerranBuildingScale));
                        modelLists.TerranSmallInfill.Add(smallVisual);
                        AddTerranInfillCollider(modelLists.TerranInfillCollider[taperIdx],
                            smallVisual, false);
                        placed++;
                        continue;
                    }
                    glassByTaper[taperIdx, glassIdx].Add(towerMatrix);
                    // One lit window band at mid-height (beltY 0.05),
                    // same taper math as the first pass; 3 in 4 lit,
                    // tone cycles the three warm lists (all pink in Void, #173).
                    int variant = (int)(InfillHash(jx, jz, 109) * 4f) % 4;
                    if (variant != 0)
                    {
                        float taper = 0.62f + 0.10f * taperIdx;
                        float slope = (1f - taper) * 0.5f;
                        float half = 0.5f - slope * (0.05f + 0.5f);
                        float s = 2f * half + 0.04f;
                        List<Matrix4x4> target = variant == 1 ? warmWindows
                            : (variant == 2 ? warmGold : warmRose);
                        target.Add(towerMatrix * Matrix4x4.TRS(
                            new Vector3(0f, 0.05f, 0f), Quaternion.identity,
                            new Vector3(s, 1.2f / h, s)));
                    }
                    placed++;
                }
            }
            Debug.Log("[TownBuilder] " + world + " city blocks: " + placed + " second-pass buildings.");
        }

        // Was the first-pass tower at grid cell (ix, iz) kept, and if
        // so where and how wide? Re-derives the first pass's own
        // grid/hashes/rules for that one cell (position from salts
        // 1/2, width from salt 3, same rect/town/SkyStation/road
        // rules, and since build #379 / v371 the same Eden Prime
        // half-density thin, salt 201) — so this always agrees
        // with what the first pass placed. Cells outside the first
        // pass's grid fall outside the rect and return false.
        private bool FirstPassTowerKept(WorldId world, int ix, int iz, out float x, out float z, out float w,
            Vector2[] townCentres, Vector2 skyGround, bool useTerranBuildings)
        {
            float xMin = WorldData.LandMinXFor(world);
            float xMax = WorldData.LandMaxXFor(world);
            float zMin = WorldData.LandMinZ;
            float zMax = WorldData.LandMaxZ;
            // Build #387: mirror the tall pass's 100 m grid;
            // w reports the visual footprint max dimension
            // (0.72 x 5 x max(w,d)) for the gap measure.
            float spacing = useTerranBuildings ? 100f : 30f;
            x = xMin + ix * spacing + (InfillHash(ix, iz, 1) - 0.5f) * 8f;
            z = zMin + iz * spacing + (InfillHash(ix, iz, 2) - 0.5f) * 8f;
            w = 14f + InfillHash(ix, iz, 3) * 10f;
            float d = 12f + InfillHash(ix, iz, 4) * 8f;
            if (useTerranBuildings)
            {
                w = 0.72f * TerranBuildingScale * Mathf.Max(w, d);
            }
            // Build #379 / v371: mirror the first pass's Eden
            // Prime half-density thin (salt 201) — a thinned
            // tower is not there for the second pass to clear,
            // so the second pass also lands at exactly half
            // instead of half-minus-phantom-clearances.
            if (EdenPrimeInfillThinned(world, ix, iz, 201))
            {
                return false;
            }
            if (x < xMin || x > xMax || z < zMin || z > zMax)
            {
                return false;
            }
            // Build #387: mirror the tall pass's exclusions
            // (550 / 90 at 5x, 150 / 30 otherwise) and its
            // visual half-diagonal road clearance. w was
            // already converted to the visual footprint
            // above, so the unscaled w/d are re-derived
            // for the diagonal.
            float townExclusion = useTerranBuildings ? 550f : 150f;
            float skyExclusion = useTerranBuildings ? 90f : 30f;
            for (int t = 0; t < townCentres.Length; t++)
            {
                float dx = x - townCentres[t].x;
                float dz = z - townCentres[t].y;
                if (dx * dx + dz * dz <= townExclusion * townExclusion)
                {
                    return false;
                }
            }
            float sdx = x - skyGround.x;
            float sdz = z - skyGround.y;
            if (sdx * sdx + sdz * sdz <= skyExclusion * skyExclusion)
            {
                return false;
            }
            if (EarthInfillBlocked(world, x, z))
            {
                return false;
            }
            float rawW = 14f + InfillHash(ix, iz, 3) * 10f;
            float roadHalf = useTerranBuildings
                ? 0.72f * TerranBuildingScale * 0.5f * Mathf.Sqrt(rawW * rawW + d * d)
                : Mathf.Max(w, d) * 0.5f;
            if (RoadBuilder.DistanceToRoad(new Vector3(x, 0f, z)) <= 12f + roadHalf)
            {
                return false;
            }
            return true;
        }

        // Is the candidate block at (x, z, w) at least minGap clear
        // of every kept first-pass tower in the four cells around
        // it? Gap = centre distance minus half-widths, the same
        // measure the first pass's gap notes use.
        private bool ClearOfFirstPassTowers(WorldId world, int jx, int jz, float x, float z, float w, float minGap,
            Vector2[] townCentres, Vector2 skyGround, bool useTerranBuildings)
        {
            for (int ox = jx; ox <= jx + 1; ox++)
            {
                for (int oz = jz; oz <= jz + 1; oz++)
                {
                    if (!FirstPassTowerKept(world, ox, oz, out float tx, out float tz, out float tw,
                        townCentres, skyGround, useTerranBuildings))
                    {
                        continue;
                    }
                    float dx = x - tx;
                    float dz = z - tz;
                    if (Mathf.Sqrt(dx * dx + dz * dz) - (tw + w) * 0.5f < minGap)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        // Deterministic 0..1 hash of a grid cell — stable across loads,
        // and mirrored in build166/verify_build166.py (same integer
        // ops), so the verifier reproduces the placement counts.
        // Build #170's second pass reuses it with salts 101–109.
        private static float InfillHash(int ix, int iz, int salt)
        {
            uint h = (uint)ix * 374761393u + (uint)iz * 668265263u + (uint)salt * 974634u;
            h = (h ^ (h >> 13)) * 1274126177u;
            h = h ^ (h >> 16);
            return (h & 0x7fffffff) / 2147483647f;
        }

        // Faint high stars (2026-11-29 detail pass): 80 tiny boxes in a
        // high dome over the world. Sizes 1.5–3.5 m so they read as dots
        // from the ground; the camera far plane is 1000 m, so the dome
        // radius is capped at 550 m.
        private void BuildStars(List<Matrix4x4> stars, float offsetX)
        {
            System.Random rng = new System.Random(4242);
            for (int i = 0; i < 80; i++)
            {
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                float radius = 300f + (float)rng.NextDouble() * 250f;
                float y = 380f + (float)rng.NextDouble() * 200f;
                float s = 1.5f + (float)rng.NextDouble() * 2f;
                stars.Add(Matrix4x4.TRS(
                    new Vector3(Mathf.Cos(angle) * radius + offsetX, y, Mathf.Sin(angle) * radius),
                    Quaternion.identity, new Vector3(s, s, s)));
            }
        }

        // Direction of travel on the road arriving at a town (the loop
        // runs Dusthaven -> IronFlats -> Rustport -> Dusthaven, so each
        // town is entered from the previous town in that order).
        // Public: RoadBuilder needs it for the garage driveways.
        // 2026-11-30 (Jesse: new towns): the new towns are entered
        // along their connector's final leg, so ArriveDir is that
        // leg's direction — the driveway branch (town centre -
        // arriveDir * 55 m) must sit ON the road centreline, and a
        // "from the previous town" direction would miss it (e.g.
        // Timberfall from Rustport puts the branch ~16 m off the
        // road). Legs:
        //   Timberfall: ForestConnector runs west  (-1, 0)
        //   Goldfield: SavannaConnector (300,50)->(2000,0): (1700,-50)
        //   Canopy: JungleConnector runs north  (0, 1)
        //   Frostholm: WinterConnector runs north  (0, 1)
        //   Stonepeak: MountainsConnector final leg (2000,2000)->
        //     (2070,2270): (70, 270)
        public static Vector2 ArriveDir(TownId town)
        {
            // 2026-12-12 (build #377 — Sol planet worlds): slot-based
            // arrive directions. GroundTownsFor order is the Terran slot
            // order (Dusthaven, IronFlats, Rustport, Timberfall, Goldfield,
            // Canopy, Frostholm, Stonepeak twins), so slots 3-7 take the
            // connector final-leg directions below and slots 0-2 orient
            // from their predecessor town in the loop (2->0->1->2), exactly
            // like the per-town cases for the older worlds.
            WorldId arriveWorld = WorldData.WorldOf(town);
            if (arriveWorld == WorldId.Mercury || arriveWorld == WorldId.Venus
                || arriveWorld == WorldId.Jupiter || arriveWorld == WorldId.Saturn
                || arriveWorld == WorldId.Uranus || arriveWorld == WorldId.Neptune
                || arriveWorld == WorldId.Pluto
                // 2026-12-15 (build #390 — Dune system): the same
                // slot layout, so the same slot logic.
                || WorldData.IsGenericPlanetWorld(arriveWorld))
            {
                TownId[] solGround = WorldData.GroundTownsFor(arriveWorld);
                for (int i = 0; i < solGround.Length; i++)
                {
                    if (solGround[i] != town)
                    {
                        continue;
                    }
                    switch (i)
                    {
                        case 3: return new Vector2(-1f, 0f);
                        case 4: return new Vector2(1700f, -50f).normalized;
                        case 5: return new Vector2(0f, 1f);
                        case 6: return new Vector2(0f, 1f);
                        case 7: return new Vector2(70f, 270f).normalized;
                        default:
                            Vector3 solFrom = WorldData.TownPos(solGround[i == 0 ? 2 : i - 1]);
                            Vector3 solTo = WorldData.TownPos(town);
                            return new Vector2(solTo.x - solFrom.x, solTo.z - solFrom.z).normalized;
                    }
                }
            }
            // The new-region directions are pure directions (the
            // connector's final leg) — identical in both worlds.
            switch (town)
            {
                case TownId.Timberfall:
                case TownId.VosskTimberfall:
                case TownId.VoidTimberfall:
                case TownId.MarsTimberfall:
                case TownId.NivelianSylvara:
                case TownId.MidorianSolara:
                case TownId.PirateCaptainHook:
                case TownId.OctopodTentara:
                case TownId.GreyNetor:
                case TownId.BobolianBobolia:
                case TownId.CetiCetia:
                case TownId.LeonidJaguar:
                case TownId.OccularRetina:
                case TownId.KaamoHighRoller:
                case TownId.OldOnesMonolith: return new Vector2(-1f, 0f);
                case TownId.Goldfield:
                case TownId.VosskGoldfield:
                case TownId.VoidGoldfield:
                case TownId.MarsGoldfield:
                case TownId.NivelianAzzurra:
                case TownId.MidorianHelios:
                case TownId.PirateBlackbeard:
                case TownId.OctopodCephala:
                case TownId.GreyZeta:
                case TownId.BobolianTrada:
                case TownId.CetiCoral:
                case TownId.LeonidCheetah:
                case TownId.OccularOptica:
                case TownId.KaamoMonteCarlo:
                case TownId.OldOnesCache: return new Vector2(1700f, -50f).normalized;
                case TownId.Canopy:
                case TownId.VosskCanopy:
                case TownId.VoidCanopy:
                case TownId.MarsCanopy:
                case TownId.NivelianCaelum:
                case TownId.MidorianCitrine:
                case TownId.PirateCaptainKidd:
                case TownId.OctopodKrakara:
                case TownId.GreyRoswell:
                case TownId.BobolianBazaar:
                case TownId.CetiPearl:
                case TownId.LeonidPanther:
                case TownId.OccularLens:
                case TownId.KaamoNeonRow:
                case TownId.OldOnesPrecursor: return new Vector2(0f, 1f);
                case TownId.Frostholm:
                case TownId.VosskFrostholm:
                case TownId.VoidFrostholm:
                case TownId.MarsFrostholm:
                case TownId.NivelianNivara:
                case TownId.MidorianTopaz:
                case TownId.PirateAnneBonny:
                case TownId.OctopodNautila:
                case TownId.GreyGreya:
                case TownId.BobolianGrumpa:
                case TownId.CetiTidea:
                case TownId.LeonidLynx:
                case TownId.OccularVista:
                case TownId.KaamoDoubleDown:
                case TownId.OldOnesRuin: return new Vector2(0f, 1f);
                case TownId.Stonepeak:
                case TownId.VosskStonepeak:
                case TownId.VoidStonepeak:
                case TownId.MarsStonepeak:
                case TownId.NivelianThalassa:
                case TownId.MidorianSaffron:
                case TownId.PirateHenryMorgan:
                case TownId.OctopodAbyssa:
                case TownId.GreySaucer:
                case TownId.BobolianMercha:
                case TownId.CetiMarina:
                case TownId.LeonidPuma:
                case TownId.OccularGaze:
                case TownId.KaamoSnakeEyes:
                case TownId.OldOnesAncient: return new Vector2(70f, 270f).normalized;
            }
            Vector3 from;
            Vector3 to = WorldData.TownPos(town);
            // 2026-12-02 (build 17): the from-town is the SAME
            // world's twin — the old code read the Terran twin for
            // a Vossk town, which put the driveway ~20 km off the
            // road (TownPos is world-aware, so the twins resolve
            // through it).
            switch (town)
            {
                case TownId.Dusthaven: from = WorldData.TownPos(TownId.Rustport); break;
                case TownId.VosskDusthaven: from = WorldData.TownPos(TownId.VosskRustport); break;
                // 2026-12-05 (build #147 — Void homeworld): the Void
                // towns mirror the same loop — without these the
                // default below read VosskIronFlats and every Void
                // garage driveway landed ~20 km off its road.
                case TownId.VoidDusthaven: from = WorldData.TownPos(TownId.VoidRustport); break;
                // 2026-12-06 (build #186 — Martian Prime): the Mars
                // towns mirror the same loop — without these the
                // default below read VosskIronFlats and every Mars
                // garage driveway landed ~40 km off its road (the
                // arriveDir pointed +X instead of along the loop).
                case TownId.MarsDusthaven: from = WorldData.TownPos(TownId.MarsRustport); break;
                // 2026-12-08 (build #257): the Nivelian / Midorian /
                // Pirate towns mirror the same loop — without these
                // the default below read VosskIronFlats and every
                // new-world garage driveway landed ~60-100 km off
                // its road. The Pirate extra 8 arrive along their
                // own intersecting roads, from the nearest town on
                // that road (see RoadBuilder PirateExtra*Links).
                case TownId.NivelianNehebru: from = WorldData.TownPos(TownId.NivelianVelar); break;
                case TownId.MidorianVarHastra: from = WorldData.TownPos(TownId.MidorianAurum); break;
                case TownId.PirateJackSparrow: from = WorldData.TownPos(TownId.PirateOneEyedWillie); break;
                // 2026-12-08 (build #260): the seven new worlds'
                // first towns arrive from their third town (same
                // loop as the #257 worlds above).
                case TownId.OctopodJinetali: from = WorldData.TownPos(TownId.OctopodInkara); break;
                case TownId.GreyTorus: from = WorldData.TownPos(TownId.GreyFeknor); break;
                case TownId.BobolianZoboon: from = WorldData.TownPos(TownId.BobolianUmnar); break;
                case TownId.CetiKoiss: from = WorldData.TownPos(TownId.CetiWhala); break;
                case TownId.LeonidLion: from = WorldData.TownPos(TownId.LeonidLeopard); break;
                case TownId.OccularOcula: from = WorldData.TownPos(TownId.OccularPupil); break;
                case TownId.OldOnesCitadel: from = WorldData.TownPos(TownId.OldOnesElder); break;
                // 2026-12-08 (build #264): Kaamo's first town
                // arrives from its third town (same loop as the
                // #260 worlds above).
                case TownId.KaamoJackpot: from = WorldData.TownPos(TownId.KaamoBlackjack); break;
                case TownId.IronFlats: from = WorldData.TownPos(TownId.Dusthaven); break;
                case TownId.VosskIronFlats: from = WorldData.TownPos(TownId.VosskDusthaven); break;
                case TownId.VoidIronFlats: from = WorldData.TownPos(TownId.VoidDusthaven); break;
                case TownId.MarsIronFlats: from = WorldData.TownPos(TownId.MarsDusthaven); break;
                case TownId.NivelianKatashan: from = WorldData.TownPos(TownId.NivelianNehebru); break;
                case TownId.MidorianSaoNoma: from = WorldData.TownPos(TownId.MidorianVarHastra); break;
                case TownId.PirateDaveyJones: from = WorldData.TownPos(TownId.PirateJackSparrow); break;
                // 2026-12-08 (build #260): the seven new worlds'
                // second towns arrive from their first town.
                case TownId.OctopodOctavia: from = WorldData.TownPos(TownId.OctopodJinetali); break;
                case TownId.GreyKhador: from = WorldData.TownPos(TownId.GreyTorus); break;
                case TownId.BobolianJakk: from = WorldData.TownPos(TownId.BobolianZoboon); break;
                case TownId.CetiHydra: from = WorldData.TownPos(TownId.CetiKoiss); break;
                case TownId.LeonidTiger: from = WorldData.TownPos(TownId.LeonidLion); break;
                case TownId.OccularIris: from = WorldData.TownPos(TownId.OccularOcula); break;
                case TownId.OldOnesRelic: from = WorldData.TownPos(TownId.OldOnesCitadel); break;
                // 2026-12-08 (build #264): Kaamo's second town
                // arrives from its first town.
                case TownId.KaamoRoulette: from = WorldData.TownPos(TownId.KaamoJackpot); break;
                case TownId.Rustport: from = WorldData.TownPos(TownId.IronFlats); break;
                case TownId.VoidRustport: from = WorldData.TownPos(TownId.VoidIronFlats); break;
                case TownId.MarsRustport: from = WorldData.TownPos(TownId.MarsIronFlats); break;
                case TownId.NivelianVelar: from = WorldData.TownPos(TownId.NivelianKatashan); break;
                case TownId.MidorianAurum: from = WorldData.TownPos(TownId.MidorianSaoNoma); break;
                case TownId.PirateOneEyedWillie: from = WorldData.TownPos(TownId.PirateDaveyJones); break;
                // 2026-12-08 (build #260): the seven new worlds'
                // third towns arrive from their second town.
                case TownId.OctopodInkara: from = WorldData.TownPos(TownId.OctopodOctavia); break;
                case TownId.GreyFeknor: from = WorldData.TownPos(TownId.GreyKhador); break;
                case TownId.BobolianUmnar: from = WorldData.TownPos(TownId.BobolianJakk); break;
                case TownId.CetiWhala: from = WorldData.TownPos(TownId.CetiHydra); break;
                case TownId.LeonidLeopard: from = WorldData.TownPos(TownId.LeonidTiger); break;
                case TownId.OccularPupil: from = WorldData.TownPos(TownId.OccularIris); break;
                case TownId.OldOnesElder: from = WorldData.TownPos(TownId.OldOnesRelic); break;
                // 2026-12-08 (build #264): Kaamo's third town
                // arrives from its second town.
                case TownId.KaamoBlackjack: from = WorldData.TownPos(TownId.KaamoRoulette); break;
                case TownId.PirateLongJohnSilver: from = WorldData.TownPos(TownId.PirateJackSparrow); break;
                case TownId.PirateCaptainFlint: from = WorldData.TownPos(TownId.PirateDaveyJones); break;
                case TownId.PirateHectorBarbossa: from = WorldData.TownPos(TownId.PirateLongJohnSilver); break;
                case TownId.PirateDreadPirateRoberts: from = WorldData.TownPos(TownId.PirateCaptainFlint); break;
                case TownId.PirateCalicoJack: from = WorldData.TownPos(TownId.PirateCaptainKidd); break;
                case TownId.PirateBartholomewRoberts: from = WorldData.TownPos(TownId.PirateCaptainKidd); break;
                case TownId.PirateMaryRead: from = WorldData.TownPos(TownId.PirateCaptainHook); break;
                case TownId.PirateEdwardLow: from = WorldData.TownPos(TownId.PirateBlackbeard); break;
                default: from = WorldData.TownPos(TownId.VosskIronFlats); break; // VosskRustport
            }
            Vector2 d = new Vector2(to.x - from.x, to.z - from.z);
            return d.normalized;
        }

        // 2026-11-29 garage approach road: the garage sits 22 m RIGHT
        // of the arriving road and 25 m back before the town centre
        // (same formula BuildTown has always used — this is the one
        // source of truth now, so the driveway and the building can
        // never drift apart). The door faces the road, i.e. the door
        // face centre is 7 m out from the building centre (the old
        // building was 18 x 14 m; the shelter doorway now sits 5 m
        // out — see HangarExterior.SetbackFromCentre — and the
        // driveway still ends at the 7 m face, 2 m in front of it
        // on the apron).
        public static Vector2 GarageCentre2D(TownId town)
        {
            Vector3 centre = WorldData.TownPos(town);
            Vector2 arriveDir = ArriveDir(town);
            Vector2 right = new Vector2(arriveDir.y, -arriveDir.x);
            // 2026-12-06 (build #186 — Martian Prime): the Mars
            // garage sits 60 m back from the town centre instead
            // of 25 m — the outpost diorama is 90 m across and the
            // 30.6 x 45.9 m shelter's near corner reaches ~11 m
            // from the centre at the Terran 25 m, so the shelter
            // clipped a tall outpost part in 6 of 8 towns (and no
            // per-town outpost yaw clears IronFlats at all). At
            // 60 m the shelter's near corner sits ~45 m out — at
            // the diorama's edge, ~10 m clear of the nearest tall
            // part — and the driveway never enters the disc either
            // (build186/check_garage_distance.py: D=60 is the
            // smallest back-distance with zero conflicts in all 8
            // towns). The zone moves with the garage (it is built
            // from garage2D), and DrivewayPoints scales its P0/P1
            // from the same back-distance, so the driveway still
            // branches from the road and ends at the door.
            float back = WorldData.WorldOf(town) == WorldId.Mars ? MarsGarageBackDistance : 25f;
            return new Vector2(centre.x, centre.z) + right * 22f - arriveDir * back;
        }

        // 2026-12-06 (build #186 — Martian Prime): see
        // GarageCentre2D — the Mars garage back-distance.
        private const float MarsGarageBackDistance = 60f;

        public static Vector2 GarageDoorFace2D(TownId town)
        {
            Vector2 arriveDir = ArriveDir(town);
            Vector2 right = new Vector2(arriveDir.y, -arriveDir.x);
            return GarageCentre2D(town) - right * 7f;
        }

        // 2026-12-01 (Jesse): the garage building sits INSIDE the
        // hangar volume — the interior hangar is centred on the
        // vehicle at the garage, so the exterior building would
        // stand between the orbiting hangar camera and the featured
        // vehicle (Iron Flats screenshots 184-186 showed the old
        // cube's door window / neon strips / gunmetal body doing
        // exactly that). While a TownBuilder garage is open the
        // exterior is switched off, restored on close.
        // 2026-12-02 (Jesse): the exterior is the hangar mesh now
        // (HangarExterior) — a single "<town>_Garage" root, and the
        // ONLY thing hidden. The old building's door, signs and
        // neon lived in the shared TownWindows / TownSigns batches
        // and the per-town TownNeon batch, so hiding those went
        // dark everywhere while docked; the shelter contributes
        // nothing to any of them, so they stay lit now — the town
        // outside the open doorway keeps its windows and signs.
        // Gated on the root existing: ocean / sky / space / mine
        // garages have no TownBuilder building and are untouched.
        // Only restores what this call hid (recorded list), so a
        // second close or a close without an open is a no-op, and
        // a stale hide from a previous visit is restored before a
        // new one hides.
        private static readonly List<GameObject> hiddenGarageBuildingParts = new List<GameObject>();

        public static void SetGarageBuildingHidden(TownId town, bool hidden)
        {
            if (!hidden)
            {
                RestoreHiddenGarageBuildingParts();
                return;
            }
            RestoreHiddenGarageBuildingParts();
            GameObject body = GameObject.Find(town.ToString() + "_Garage");
            if (body == null)
            {
                return;
            }
            HideGarageBuildingPart(body);
        }

        private static void HideGarageBuildingPart(GameObject go)
        {
            if (go == null || !go.activeSelf || hiddenGarageBuildingParts.Contains(go))
            {
                return;
            }
            hiddenGarageBuildingParts.Add(go);
            go.SetActive(false);
        }

        private static void RestoreHiddenGarageBuildingParts()
        {
            for (int i = 0; i < hiddenGarageBuildingParts.Count; i++)
            {
                GameObject go = hiddenGarageBuildingParts[i];
                if (go != null)
                {
                    go.SetActive(true);
                }
            }
            hiddenGarageBuildingParts.Clear();
        }

        private void BuildTown(TownId town, List<Matrix4x4>[,] glassByTaper,
            List<Matrix4x4> warmWindows, List<Matrix4x4> warmGold, List<Matrix4x4> warmRose,
            List<Matrix4x4> frameWhite, List<Matrix4x4> neonBlue,
            List<Matrix4x4> mullions, List<Matrix4x4> beaconRed, List<Matrix4x4> beaconWhite,
            List<Matrix4x4> terraceSlabs, List<Matrix4x4> neonRings, List<Matrix4x4> terraceGreen,
            List<Matrix4x4> crownFins,
            List<Matrix4x4> windows, List<Matrix4x4> roofs,
            List<Matrix4x4> poles, List<Matrix4x4> lamps, List<Matrix4x4> signs,
            List<Matrix4x4>[] neonByTown, ModelLists modelLists, bool useModels, bool useStationModels, bool useTerranBuildings, Transform parent)
        {
            Vector3 centre = WorldData.TownPos(town);
            float groundY = TerrainGenerator.SampleHeight(centre.x, centre.z);
            // 2026-12-02 (build 17): the Vossk towns mirror their
            // Terran twins — the tower / hero variation index is the
            // LOCAL town index (0-7), so a Vossk town gets the same
            // tower sizes, positions and hero as its twin. (The real
            // TownId is still used for the garage name, the GarageZone
            // and the neon batch.)
            // 2026-12-05 build 124: the mirror is layout only — in
            // Vossk the building BODIES are the GoF2 Vossk station
            // mesh (base + emissive + lights), not the Terran models.
            // Same towerMatrix (same size, position, yaw); only the
            // mesh + material change, and the Terran trim is skipped
            // (it is sized to a box footprint and would float around
            // the station body — the station's own emissive is the
            // window glow). If the station meshes failed to load,
            // Vossk falls back to the Terran models.
            bool useVosskStation = useStationModels; // #408 faction ring
            bool duneSandstone = WorldData.IsDuneWorld(WorldData.WorldOf(town));
            string factionKind = WorldMaterials.FactionBuildingKind(WorldData.WorldOf(town));
            // 2026-12-13 (v373 piece A): Terran ring towers are
            // Jesse's buildings (small = the Apartment slot,
            // tall = the Office + Poly slots) at the same
            // towerMatrix, body-only like Office / Poly (the
            // Apartment trim is sized to a box footprint and
            // would float around the model). Every other world
            // sharing the ring models keeps them unchanged.
            bool useTerranRing = useTerranBuildings && (WorldData.WorldOf(town) == WorldId.Terran || WorldData.WorldOf(town) == WorldId.Earth);
            int townIdx = (int)town % 22;

            GameObject townRoot = new GameObject(town.ToString());
            townRoot.transform.SetParent(parent, false);

            // 2026-11-29 cities rework (Jesse): the garage sat dead ON the
            // road — the road loop passes through every town centre and
            // the garage was built at the centre, blocking the road.
            // Move it to the RIGHT of the road the player drives in on
            // (the loop segment arriving at this town): 22 m right of
            // the centreline and 25 m back before the town centre, door
            // facing the road. The 25 m GarageZone still overlaps the
            // road — the prompt shows while driving past and the player
            // turns in off the road. (The mission board lives in the
            // garage UI itself — GarageUI — not on the building.)
            // 2026-12-02 (Jesse): the building is the hangar mesh now
            // (HangarExterior, below), set back 12 m so its front
            // apron stops short of the road instead of paving over it.
            Vector2 arriveDir = ArriveDir(town);
            Vector2 right = new Vector2(arriveDir.y, -arriveDir.x);
            Vector2 garage2D = GarageCentre2D(town);
            float garageGroundY = TerrainGenerator.SampleHeight(garage2D.x, garage2D.y);
            Vector3 garagePos = new Vector3(garage2D.x, garageGroundY + 4f, garage2D.y);
            // Door faces the road: the old cube's +Z face pointed at
            // -right. The shelter's doorway sits at local -Z, so its
            // yaw is the old yaw + 180 deg (HangarExterior.
            // ShelterYawDegrees).
            float garageYaw = Mathf.Atan2(-right.x, -right.y) * Mathf.Rad2Deg;
            // 2026-12-02 (Jesse): the outside of the garage IS the
            // hangar mesh — the military shelter (HangarExterior),
            // not the 18 x 14 m gunmetal cube with its door, sign
            // boards and neon trim. The cube, roof slab, door, signs
            // and neon are all gone with it: the shelter is the whole
            // exterior now (its own door frame stays; the door leaves
            // are skipped at load, same as the interior — no doors
            // anywhere). The mission-board sign beside the old door
            // goes too; the board itself is UI (MissionBoardUI), not
            // the sign prop. The root is named "<town>_Garage" so
            // SetGarageBuildingHidden below keeps finding it. The
            // root sits 12 m behind the garage centre (away from the
            // road) — see HangarExterior.SetbackFromCentre: the
            // doorway lands 5 m out (the old door face was 7 m) and
            // the front apron stops 1.1 m short of the road's near
            // edge instead of paving over the road.
            Vector3 shelterPos = new Vector3(garage2D.x, garageGroundY, garage2D.y)
                + new Vector3(right.x, 0f, right.y) * HangarExterior.SetbackFromCentre;
            Quaternion shelterRot = Quaternion.Euler(0f,
                HangarExterior.ShelterYawDegrees(garageYaw), 0f);
            HangarExterior.Build(townRoot.transform, town.ToString() + "_Garage",
                shelterPos, shelterRot, WorldData.WorldOf(town));

            // Garage trigger zone moves with the building, beside the road.
            GameObject zoneObject = new GameObject("GarageZone");
            zoneObject.transform.SetParent(townRoot.transform, false);
            zoneObject.transform.position = new Vector3(garage2D.x, garageGroundY, garage2D.y);
            GarageZone zone = zoneObject.AddComponent<GarageZone>();
            zone.Town = town;

            System.Random rng = new System.Random(1000 + townIdx);
            int buildingCount = 8;
            for (int i = 0; i < buildingCount; i++)
            {
                float angle = i * (Mathf.PI * 2f / buildingCount) + townIdx * 0.35f;
                // Build #387: the Terran ring scales with the
                // buildings — radius 48/64/80 -> 240/320/400 m
                // (adjacent chord at 240 m is ~184 m, clear of
                // the 100 m max footprint; inner edge ~172 m
                // clears the hero tower's ~142 m reach). The
                // placement search sweeps +-0.35 rad inside
                // the building's own 45-degree sector across
                // three radius tiers (capped 400 m, so ring
                // reach ~467 m stays inside half the closest
                // town spacing) and demands exact clearance:
                // road/driveway > 12 m + max half-diagonal
                // (~68 m), garage > shelter reach + half-
                // diagonal + gap. If no spot in the sector
                // clears, the building is skipped below
                // rather than overlapping a street. Other
                // worlds keep the historical 4-attempt search.
                float radius = 48f + (i % 3) * 16f;
                if (useTerranRing)
                {
                    radius *= TerranBuildingScale;
                }
                Vector3 pos = Vector3.zero;
                bool placed = false;
                int attempts = useTerranRing ? 33 : 4;
                for (int attempt = 0; attempt < attempts && !placed; attempt++)
                {
                    float a;
                    float r;
                    if (useTerranRing)
                    {
                        a = angle + ((attempt % 11) - 5) * 0.07f;
                        r = Mathf.Min(radius + (attempt / 11) * 80f, 400f);
                    }
                    else
                    {
                        a = angle + attempt * 0.3f;
                        r = radius + attempt * 15f;
                    }
                    pos = new Vector3(centre.x + Mathf.Cos(a) * r, 0f, centre.z + Mathf.Sin(a) * r);
                    float roadClear = useTerranRing ? 80f : 12f;
                    float garageClear = useTerranRing ? 110f : 22f;
                    if (RoadBuilder.DistanceToRoad(pos) > roadClear
                        && RoadBuilder.DistanceToDriveway(pos) > roadClear
                        && Vector2.Distance(new Vector2(pos.x, pos.z), garage2D) > garageClear)
                    {
                        placed = true;
                    }
                }
                // 2026-11-29 cities rework: glass towers like reference
                // image 1 — tapered, 18-55 m tall, warm lit window bands,
                // white cap/plinth, blue neon top ring + vertical strip.
                //
                // 2026-11-29 cities DETAIL PASS: per-tower variation —
                // taper picked by index (0.62 / 0.72 / 0.82) so no two
                // neighbouring towers share a silhouette, plus setback
                // crown tiers, mullions, rooftop and base detail (see
                // AddGlassTowerTrim / AddTowerRoof / AddTowerBase).
                float w = 12f + (float)rng.NextDouble() * 8f;
                float h = 18f + (float)rng.NextDouble() * 37f;
                float d = 10f + (float)rng.NextDouble() * 8f;
                if (!useTerranRing && !useModels)
                {
                    // Build #411: faction silhouette proportions.
                    float sw, sh, sd; int staper;
                    WorldMaterials.FactionShape(factionKind, out sw, out sh, out sd, out staper);
                    w *= sw; h *= sh; d *= sd;
                }
                if (useTerranRing)
                {
                    // Build #387: 5x footprint and height
                    // (60-100 x 90-275 x 50-90 m). The ring
                    // collider is the combined mesh itself,
                    // so it scales with the visual exactly.
                    // Same rng draw count — town variation
                    // sequence unchanged.
                    w *= TerranBuildingScale;
                    h *= TerranBuildingScale;
                    d *= TerranBuildingScale;
                }
                // Face the town centre so the windows look inward.
                float yaw = Mathf.Atan2(centre.x - pos.x, centre.z - pos.z) * Mathf.Rad2Deg;
                // Build #390: base flush on slopes (footprint
                // minimum), every world sharing the ring.
                float y = GroundedBaseY(pos.x, pos.z, w * 0.5f, d * 0.5f, yaw);
                Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                Matrix4x4 towerMatrix = Matrix4x4.TRS(
                    new Vector3(pos.x, y + h * 0.5f, pos.z), rot, new Vector3(w, h, d));
                int taperIdx = (i + townIdx) % 3;
                if (!useTerranRing && !useModels)
                {
                    float sw2, sh2, sd2; int staper2;
                    WorldMaterials.FactionShape(factionKind, out sw2, out sh2, out sd2, out staper2);
                    if (staper2 >= 0) taperIdx = staper2;
                }
                float taper = 0.62f + 0.10f * taperIdx;
                int glassIdx = rng.Next(2);
                if (useTerranRing && !placed)
                {
                    // Build #387: no street-clear spot in this
                    // sector at 5x — skip the building (rng
                    // draws above already consumed, so the
                    // rest of the town is unchanged).
                    continue;
                }
                if (useVosskStation)
                {
                    // 2026-12-05 build 124: the whole station — base
                    // + emissive + lights_add — as one building, at
                    // the same towerMatrix the Terran model would
                    // have used (w 12-20, h 18-55, d 10-18, yaw to
                    // the town centre). All three taper variants
                    // become station instances; the variety is the
                    // size / yaw, not the model. No trim: the
                    // station's emissive mesh is the window glow.
                    modelLists.VosskStationBase.Add(towerMatrix);
                    modelLists.VosskStationEmissive.Add(towerMatrix);
                    modelLists.VosskStationLights.Add(towerMatrix);
                }
                else if (useTerranRing)
                {
                    if (taperIdx == 0)
                    {
                        modelLists.TerranSmall.Add(towerMatrix);
                    }
                    else
                    {
                        modelLists.TerranTall.Add(towerMatrix);
                    }
                }
                else if (useModels && !duneSandstone)
                {
                    // 2026-11-30 model replacement: taperIdx picks the
                    // real building model (see ModelLists). The glass
                    // bodies keep the two blue tints. Trim is full on
                    // the full-footprint Apartment Block (taper 1.0 =
                    // straight sides); the stepped Office Tower and
                    // Poly Skyscraper are body-only — belts/caps sized
                    // to the full footprint would float around their
                    // set-back shafts, and both carry their own roof
                    // detail (antenna + red beacon / spire).
                    if (taperIdx == 0)
                    {
                        modelLists.Glass[0, glassIdx].Add(towerMatrix);
                        modelLists.White[0].Add(towerMatrix);
                        modelLists.Accent[0].Add(towerMatrix);
                        AddGlassTowerTrim(towerMatrix, w, h, d, 1.0f, i, (TownId)townIdx,
                            warmWindows, warmGold, warmRose, frameWhite, neonBlue, mullions);
                        AddTowerRoof(pos, y, w, h, d, 1.0f, i, (TownId)townIdx, rot, glassIdx,
                            glassByTaper, frameWhite, mullions, beaconRed, terraceGreen);
                        AddTowerBase(towerMatrix, w, h, d, 1.0f, i, (TownId)townIdx, frameWhite, warmGold);
                    }
                    else if (taperIdx == 1)
                    {
                        modelLists.Glass[1, glassIdx].Add(towerMatrix);
                        modelLists.White[1].Add(towerMatrix);
                        modelLists.Accent[1].Add(towerMatrix);
                    }
                    else
                    {
                        modelLists.PolyTower.Add(towerMatrix);
                    }
                }
                else
                {
                    if (glassIdx == 0)
                    {
                        glassByTaper[taperIdx, 0].Add(towerMatrix);
                    }
                    else
                    {
                        glassByTaper[taperIdx, 1].Add(towerMatrix);
                    }
                    AddGlassTowerTrim(towerMatrix, w, h, d, taper, i, (TownId)townIdx,
                        warmWindows, warmGold, warmRose, frameWhite, neonBlue, mullions);
                    AddTowerRoof(pos, y, w, h, d, taper, i, (TownId)townIdx, rot, glassIdx,
                        glassByTaper, frameWhite, mullions, beaconRed, terraceGreen);
                    AddTowerBase(towerMatrix, w, h, d, taper, i, (TownId)townIdx, frameWhite, warmGold);
                    AddFactionRoof(pos, y, w, h, d, rot, factionKind, i,
                        crownFins, terraceGreen, neonRings, frameWhite, beaconRed);
                }
            }

            // 2026-11-29 cities rework: the hero tower (reference image 2)
            // — one twisting tower per town, on the north-west side of the
            // ring, clear of the roads.
            // Build #388 (Jesse, v379 screenshot): in Terran/Earth the
            // old procedural hero spire is replaced by the new
            // Skyscraper mesh + original texture — one TerranTall
            // instance, built (and collided) by the same combined-
            // mesh path as the ring towers. No glass segments, belts,
            // ribs, terrace slabs or crown fins are emitted for it.
            // Every other world keeps its hero exactly as before
            // (Vossk station spire / procedural tower), as does the
            // Terran fallback if the Terran meshes failed to load
            // (useTerranRing is then false).
            if (useTerranRing)
            {
                BuildTerranHeroSkyscraper(townIdx, centre, garage2D, modelLists);
            }
            else
            {
                BuildHeroTower((TownId)townIdx, centre, groundY, glassByTaper[1, 0], glassByTaper[1, 1], warmWindows,
                    warmGold, warmRose, frameWhite, neonBlue, mullions, beaconRed,
                    terraceSlabs, neonRings, terraceGreen, crownFins,
                    factionKind, useVosskStation, modelLists.VosskStationBase, modelLists.VosskStationEmissive, modelLists.VosskStationLights);
            }

            // Light poles ringing the garage zone (no Light components — §13
            // budget allows one directional light only; lamps are emissive).
            // Ringed on the moved garage, not the town centre. A pole
            // that would land on the road is skipped (the two roads meet
            // at the town centre, so the road-side poles can fall on the
            // asphalt); three poles still light the garage fine.
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.PI * 0.25f + i * Mathf.PI * 0.5f;
                Vector3 p = new Vector3(garagePos.x + Mathf.Cos(a) * 30f, 0f, garagePos.z + Mathf.Sin(a) * 30f);
                if (RoadBuilder.DistanceToRoad(p) <= 6f || RoadBuilder.DistanceToDriveway(p) <= 6f)
                {
                    continue;
                }
                // 2026-12-02 (Jesse): the hangar-mesh exterior is far
                // bigger than the old cube — its far corners reach
                // ~31 m from the garage centre, so a pole on the
                // 30 m ring can land inside the shelter. A lamp post
                // inside the hangar would poke through the roof, so
                // poles inside the shelter footprint are skipped like
                // the road-side ones (three poles still light the
                // garage fine). 2026-12-08 (build #278): the
                // footprint is the world's mesh set (a custom
                // station mesh is a different size to the shelter),
                // so the world is passed.
                if (HangarExterior.IsInsideFootprint(p, shelterPos, shelterRot, WorldData.WorldOf(town)))
                {
                    continue;
                }
                float py = TerrainGenerator.SampleHeight(p.x, p.z);
                if (useModels)
                {
                    // 2026-11-30 model replacement: a real street lamp
                    // (vinish.dev) instead of a cylinder pole + lamp
                    // cube. The staged model is a unit cube: pole with
                    // a curved arm, glow head toward local -X (mirror-X
                    // conversion), so yaw it to face the garage — the
                    // head hangs over the garage forecourt. 5.5 m tall
                    // puts the head where the old lamp cube sat (5.1 m).
                    float dx = garagePos.x - p.x;
                    float dz = garagePos.z - p.z;
                    float lampYaw = Mathf.Atan2(dz, -dx) * Mathf.Rad2Deg;
                    Matrix4x4 lampMatrix = Matrix4x4.TRS(
                        new Vector3(p.x, py, p.z), Quaternion.Euler(0f, lampYaw, 0f),
                        new Vector3(2f, 5.5f, 2f));
                    modelLists.LampPole.Add(lampMatrix);
                    modelLists.LampGlow.Add(lampMatrix);
                }
                else
                {
                    poles.Add(Matrix4x4.TRS(
                        new Vector3(p.x, py + 2.5f, p.z), Quaternion.identity, new Vector3(0.3f, 5f, 0.3f)));
                    lamps.Add(Matrix4x4.TRS(
                        new Vector3(p.x, py + 5.1f, p.z), Quaternion.identity, new Vector3(0.9f, 0.4f, 0.9f)));
                }
            }

            // Town sign at the road approach (on the side facing the spawn).
            Vector3 signPos = new Vector3(centre.x - 28f, 0f, centre.z - 28f);
            float signY = TerrainGenerator.SampleHeight(signPos.x, signPos.z);
            poles.Add(Matrix4x4.TRS(
                new Vector3(signPos.x, signY + 1.5f, signPos.z), Quaternion.identity, new Vector3(0.25f, 3f, 0.25f)));
            signs.Add(Matrix4x4.TRS(
                new Vector3(signPos.x, signY + 3.4f, signPos.z), Quaternion.Euler(0f, 45f, 0f),
                new Vector3(4f, 1.8f, 0.25f)));
        }

        // Build #411: faction roof ornament -- the silhouette cue
        // that replaces the shared Terran cap/garden read. Uses
        // existing combined lists (faction frame/terrace/neon
        // materials), so no new draw calls.
        private void AddFactionRoof(Vector3 pos, float y, float w, float h, float d,
            Quaternion rot, string kind, int i,
            List<Matrix4x4> crownFins, List<Matrix4x4> terraceGreen,
            List<Matrix4x4> neonRings, List<Matrix4x4> frameWhite,
            List<Matrix4x4> beaconRed)
        {
            float top = y + h;
            float r = Mathf.Min(w, d) * 0.5f;
            switch (kind)
            {
                case "Vossk": // broad dome cone
                    terraceGreen.Add(Matrix4x4.TRS(new Vector3(pos.x, top + r * 0.45f, pos.z),
                        rot, new Vector3(r * 1.7f, r * 0.9f, r * 1.7f)));
                    break;
                case "Nivelian": // tall spire
                    crownFins.Add(Matrix4x4.TRS(new Vector3(pos.x, top + 7f, pos.z),
                        rot, new Vector3(1.6f, 15f, 1.6f)));
                    neonRings.Add(Matrix4x4.TRS(new Vector3(pos.x, top + 1.2f, pos.z),
                        rot, new Vector3(r * 0.9f, 0.35f, r * 0.9f)));
                    break;
                case "Midorian": // chunky stack + beacon
                    frameWhite.Add(Matrix4x4.TRS(new Vector3(pos.x, top + 1.6f, pos.z),
                        rot, new Vector3(w * 0.45f, 3.2f, d * 0.45f)));
                    beaconRed.Add(Matrix4x4.TRS(new Vector3(pos.x, top + 3.8f, pos.z),
                        Quaternion.identity, new Vector3(0.7f, 0.7f, 0.7f)));
                    break;
                case "Kaamo": // casino fin + gold ring
                    crownFins.Add(Matrix4x4.TRS(new Vector3(pos.x, top + 5f, pos.z),
                        rot, new Vector3(w * 0.8f, 10f, 0.8f)));
                    neonRings.Add(Matrix4x4.TRS(new Vector3(pos.x, top + 0.8f, pos.z),
                        rot, new Vector3(r * 1.05f, 0.4f, r * 1.05f)));
                    break;
                case "Dune": // flat sandstone cap slab, no neon
                case "Mars":
                    frameWhite.Add(Matrix4x4.TRS(new Vector3(pos.x, top + 0.7f, pos.z),
                        rot, new Vector3(w * 0.92f, 1.4f, d * 0.92f)));
                    break;
                case "Deep": // rounded cap
                    terraceGreen.Add(Matrix4x4.TRS(new Vector3(pos.x, top + r * 0.3f, pos.z),
                        rot, new Vector3(r * 1.5f, r * 0.6f, r * 1.5f)));
                    break;
                case "Void":
                    break; // settled pink city, unchanged
                default: // Colonial/Neox/Gof1/Alliances/Sol/Alien: offset fin
                    crownFins.Add(Matrix4x4.TRS(
                        new Vector3(pos.x + r * 0.35f, top + 4f, pos.z),
                        rot, new Vector3(0.9f, 9f, d * 0.55f)));
                    if (i % 2 == 0)
                        neonRings.Add(Matrix4x4.TRS(new Vector3(pos.x, top + 0.7f, pos.z),
                            rot, new Vector3(r * 0.95f, 0.3f, r * 0.95f)));
                    break;
            }
        }

        // 2026-11-29 cities rework: trim for one tapered glass tower.
        // Offsets/scales are in the tower matrix's local space (the
        // matrix scales them by (w, h, d)). The tapered box's half-extent
        // at local y is 0.5 - slope * (y + 0.5), where slope =
        // (1 - taper) / 2, so wrap-around belts are sized to the glass
        // at their own height and vertical strips lean atan(slope) to
        // follow the sloped face.
        //
        // 2026-11-29 cities DETAIL PASS: belts now vary by index —
        // amber / gold / rose, and one belt in four stays dark (unlit
        // glass) — plus dark window mullions (vertical strips on all
        // four faces) and thin white horizontal frame lines on the
        // inward face, so the glass reads as divided windows instead of
        // flat slabs. Plinth height varies by index. All choices are
        // index-based ((i, town)) so the geometry counts are exact.
        private void AddGlassTowerTrim(Matrix4x4 towerMatrix, float w, float h, float d,
            float taper, int i, TownId town,
            List<Matrix4x4> warmWindows, List<Matrix4x4> warmGold, List<Matrix4x4> warmRose,
            List<Matrix4x4> frameWhite, List<Matrix4x4> neonBlue, List<Matrix4x4> mullions)
        {
            float slope = (1f - taper) * 0.5f;
            float leanDeg = Mathf.Atan(slope) * Mathf.Rad2Deg;
            int townIdx = (int)town;
            // Window belts: 3 always, a 4th near the base on every third
            // tower. Variant by index: 0 = dark (skip — unlit glass),
            // 1 = amber, 2 = gold, 3 = rose.
            float[] beltY = new float[] { -0.2f, 0.05f, 0.3f };
            for (int j = 0; j < beltY.Length; j++)
            {
                float half = 0.5f - slope * (beltY[j] + 0.5f);
                float s = 2f * half + 0.04f;
                int variant = (i * 3 + j + townIdx) % 4;
                List<Matrix4x4> target = null;
                if (variant == 1) target = warmWindows;
                else if (variant == 2) target = warmGold;
                else if (variant == 3) target = warmRose;
                if (target == null) continue; // dark windows
                target.Add(towerMatrix * Matrix4x4.TRS(
                    new Vector3(0f, beltY[j], 0f), Quaternion.identity, new Vector3(s, 1.2f / h, s)));
            }
            if ((i + townIdx) % 3 == 0)
            {
                float ly = -0.42f;
                float half = 0.5f - slope * (ly + 0.5f);
                float s = 2f * half + 0.04f;
                int variant = (i * 3 + 3 + townIdx) % 4;
                List<Matrix4x4> target = null;
                if (variant == 1) target = warmWindows;
                else if (variant == 2) target = warmGold;
                else if (variant == 3) target = warmRose;
                if (target != null)
                {
                    target.Add(towerMatrix * Matrix4x4.TRS(
                        new Vector3(0f, ly, 0f), Quaternion.identity, new Vector3(s, 1.2f / h, s)));
                }
            }
            // White cap slab (slightly larger than the tapered top) and
            // base plinth (height varies by index). Both sit exactly on
            // their faces: cap centre local 0.5 + 0.25/h (spans h..h+0.5
            // in world), plinth centre local -0.5 + plinthH/(2h) (spans
            // 0..plinthH). The base rework had these at local 0.52 /
            // -0.53, which in world is a cap floating 0.02h-0.25 m above
            // the roof and a plinth buried 0.03h below the ground.
            frameWhite.Add(towerMatrix * Matrix4x4.TRS(
                new Vector3(0f, 0.5f + 0.25f / h, 0f), Quaternion.identity, new Vector3(taper + 0.08f, 0.5f / h, taper + 0.08f)));
            float plinthH = 0.6f + 0.2f * ((i + townIdx) % 3);
            frameWhite.Add(towerMatrix * Matrix4x4.TRS(
                new Vector3(0f, -0.5f + plinthH / (2f * h), 0f), Quaternion.identity, new Vector3(1.12f, plinthH / h, 1.12f)));
            // Blue neon ring near the top.
            float ringHalf = 0.5f - slope * (0.42f + 0.5f);
            float ringS = 2f * ringHalf + 0.04f;
            neonBlue.Add(towerMatrix * Matrix4x4.TRS(
                new Vector3(0f, 0.42f, 0f), Quaternion.identity, new Vector3(ringS, 0.35f / h, ringS)));
            // Vertical neon strip on the inward face (+Z local), leaning
            // with the sloped glass.
            float faceZ = 0.5f - slope * 0.5f;
            neonBlue.Add(towerMatrix * Matrix4x4.TRS(
                new Vector3(0f, 0f, faceZ + 0.02f / d), Quaternion.Euler(-leanDeg, 0f, 0f),
                new Vector3(0.35f / w, 0.9f, 0.15f / d)));
            // Window mullions: dark vertical strips on all four faces,
            // leaning with the glass. Front (inward, +Z): 3; back: 2;
            // each side: 1. They break the glass into window bays.
            float[] frontX = new float[] { -0.30f, 0f, 0.30f };
            foreach (float fx in frontX)
            {
                mullions.Add(towerMatrix * Matrix4x4.TRS(
                    new Vector3(fx, 0f, faceZ + 0.03f / d), Quaternion.Euler(-leanDeg, 0f, 0f),
                    new Vector3(0.10f / w, 0.92f, 0.06f / d)));
            }
            float[] backX = new float[] { -0.20f, 0.20f };
            foreach (float bx in backX)
            {
                mullions.Add(towerMatrix * Matrix4x4.TRS(
                    new Vector3(bx, 0f, -(faceZ + 0.03f / d)), Quaternion.Euler(leanDeg, 0f, 0f),
                    new Vector3(0.10f / w, 0.92f, 0.06f / d)));
            }
            mullions.Add(towerMatrix * Matrix4x4.TRS(
                new Vector3(faceZ + 0.03f / w, 0f, 0f), Quaternion.Euler(0f, 0f, leanDeg),
                new Vector3(0.06f / w, 0.92f, 0.10f / d)));
            mullions.Add(towerMatrix * Matrix4x4.TRS(
                new Vector3(-(faceZ + 0.03f / w), 0f, 0f), Quaternion.Euler(0f, 0f, -leanDeg),
                new Vector3(0.06f / w, 0.92f, 0.10f / d)));
            // Thin white horizontal frame lines on the inward face, one
            // per window row, so the facade reads as stacked floors.
            float[] lineY = new float[] { -0.38f, -0.08f, 0.18f, 0.38f };
            foreach (float ly in lineY)
            {
                float half = 0.5f - slope * (ly + 0.5f);
                frameWhite.Add(towerMatrix * Matrix4x4.TRS(
                    new Vector3(0f, ly, half + 0.02f / d), Quaternion.identity,
                    new Vector3(2f * half + 0.02f, 0.12f / h, 0.08f / d)));
            }
        }

        // 2026-11-29 cities DETAIL PASS: rooftop detail for one tower.
        // Crown tier on every second tower (a smaller tapered box stacked
        // on the cap, same glass), antenna + red beacon on every third,
        // AC boxes (1-3 by index) and a rooftop garden (3 cone trees) on
        // every third tower. All choices index-based, counts exact.
        private void AddTowerRoof(Vector3 pos, float y, float w, float h, float d,
            float taper, int i, TownId town, Quaternion rot, int glassIdx,
            List<Matrix4x4>[,] glassByTaper, List<Matrix4x4> frameWhite,
            List<Matrix4x4> mullions, List<Matrix4x4> beaconRed, List<Matrix4x4> terraceGreen)
        {
            int townIdx = (int)town;
            int taperIdx = (i + townIdx) % 3;
            bool hasTier = (i + townIdx) % 2 == 0;
            float tierH = h * 0.16f;
            float capY = y + h;
            if (hasTier)
            {
                float tierW = w * taper * 0.85f;
                float tierD = d * taper * 0.85f;
                glassByTaper[taperIdx, glassIdx].Add(Matrix4x4.TRS(
                    new Vector3(pos.x, y + h + tierH * 0.5f, pos.z), rot,
                    new Vector3(tierW, tierH, tierD)));
                frameWhite.Add(Matrix4x4.TRS(
                    new Vector3(pos.x, y + h + tierH + 0.2f, pos.z), rot,
                    new Vector3(tierW * 0.9f, 0.4f, tierD * 0.9f)));
                capY = y + h + tierH;
            }
            // Antenna (thin dark square pole — the mullions mesh is built
            // from cubes, so this is a box, not a cylinder) + red beacon tip.
            if ((i + townIdx * 2) % 3 == 0)
            {
                mullions.Add(Matrix4x4.TRS(
                    new Vector3(pos.x, capY + 3f, pos.z), Quaternion.identity,
                    new Vector3(0.18f, 6f, 0.18f)));
                beaconRed.Add(Matrix4x4.TRS(
                    new Vector3(pos.x, capY + 6.25f, pos.z), Quaternion.identity,
                    new Vector3(0.5f, 0.5f, 0.5f)));
            }
            // AC boxes on the cap (1-3 by index).
            int acCount = 1 + ((i + townIdx) % 3);
            for (int k = 0; k < acCount; k++)
            {
                float ox = (k - (acCount - 1) * 0.5f) * 1.7f;
                float oz = (k % 2 == 0) ? -1.5f : 1.5f;
                Vector3 off = rot * new Vector3(ox, 0.4f, oz);
                frameWhite.Add(Matrix4x4.TRS(
                    new Vector3(pos.x + off.x, capY + 0.4f, pos.z + off.z), rot,
                    new Vector3(1.2f, 0.8f, 1.0f)));
            }
            // Rooftop garden: 3 small trees on the cap.
            if ((i + townIdx) % 3 == 1)
            {
                float gardenR = Mathf.Min(w, d) * 0.25f;
                float[] treeAngles = new float[] { 0.3f, 2.4f, 4.5f };
                float[] treeHeights = new float[] { 1.8f, 2.2f, 2.6f };
                for (int t = 0; t < 3; t++)
                {
                    Vector3 off = rot * new Vector3(
                        Mathf.Cos(treeAngles[t]) * gardenR, 0f, Mathf.Sin(treeAngles[t]) * gardenR);
                    terraceGreen.Add(Matrix4x4.TRS(
                        new Vector3(pos.x + off.x, capY + treeHeights[t] * 0.5f, pos.z + off.z),
                        Quaternion.identity, new Vector3(1.2f, treeHeights[t], 1.2f)));
                }
            }
        }

        // 2026-11-29 cities DETAIL PASS: base detail for one tower —
        // entrance canopy (white slab + 2 posts) on the inward face and
        // a warm shopfront glow band at ground level, so the towers meet
        // the street instead of ending in a flat plinth.
        private void AddTowerBase(Matrix4x4 towerMatrix, float w, float h, float d,
            float taper, int i, TownId town,
            List<Matrix4x4> frameWhite, List<Matrix4x4> warmGold)
        {
            float slope = (1f - taper) * 0.5f;
            // Canopy slab 2.4 m up, proud of the inward face.
            float canopyLy = -0.5f + 2.4f / h;
            float canopyFace = 0.5f - slope * (canopyLy + 0.5f);
            frameWhite.Add(towerMatrix * Matrix4x4.TRS(
                new Vector3(0f, canopyLy, canopyFace + 1.3f / d), Quaternion.identity,
                new Vector3(0.55f, 0.35f / h, 2.6f / d)));
            // Two posts holding the canopy's outer edge.
            float postLy = -0.5f + 1.2f / h;
            float postFace = 0.5f - slope * (postLy + 0.5f);
            foreach (float px in new float[] { -0.22f, 0.22f })
            {
                frameWhite.Add(towerMatrix * Matrix4x4.TRS(
                    new Vector3(px, postLy, postFace + 2.4f / d), Quaternion.identity,
                    new Vector3(0.25f / w, 2.4f / h, 0.25f / d)));
            }
            // Warm shopfront glow band at ground level on the inward face.
            float shopLy = -0.5f + 1.1f / h;
            float shopFace = 0.5f - slope * (shopLy + 0.5f);
            warmGold.Add(towerMatrix * Matrix4x4.TRS(
                new Vector3(0f, shopLy, shopFace + 0.02f / d), Quaternion.identity,
                new Vector3(0.85f, 1.1f / h, 0.06f / d)));
        }

        // Build #390 (Jesse video 2026-12-15: hero base not
        // flush with the ground): seat a building base at the
        // LOWEST terrain under its whole footprint, not the
        // centre sample. Footprints are 60-100 m at 5x and
        // terrain flattens only within 130 m of a town centre,
        // so a centre-seated base floats on the downhill side
        // of any slope. 5x5 grid over the yaw-rotated footprint
        // (corners, edges, centre), base = min height minus a
        // sink margin (1.5 m + 3% of the larger half-extent,
        // capped 4.5 m) covering dips between samples and the
        // ~0.46 m heightmap quantisation. The uphill side is
        // buried like a foundation skirt; no edge can float.
        private static float GroundedBaseY(float x, float z,
            float halfW, float halfD, float yawDeg)
        {
            float yaw = yawDeg * Mathf.Deg2Rad;
            float cos = Mathf.Cos(yaw);
            float sin = Mathf.Sin(yaw);
            float minY = float.PositiveInfinity;
            // Dense small-footprint grids (Void infill) sample
            // 3x3; giant 5x footprints sample 5x5.
            int steps = Mathf.Max(halfW, halfD) > 20f ? 2 : 1;
            for (int ix = -steps; ix <= steps; ix++)
            {
                for (int iz = -steps; iz <= steps; iz++)
                {
                    float lx = halfW * ix / steps;
                    float lz = halfD * iz / steps;
                    // Unity yaw: world = (lx*cos + lz*sin,
                    // -lx*sin + lz*cos) for Euler(0, yaw, 0).
                    float wx = x + lx * cos + lz * sin;
                    float wz = z - lx * sin + lz * cos;
                    float h = TerrainGenerator.SampleHeight(wx, wz);
                    if (h < minY)
                    {
                        minY = h;
                    }
                }
            }
            float sink = Mathf.Min(4.5f,
                1.5f + 0.03f * Mathf.Max(halfW, halfD));
            return minY - sink;
        }

        // Build #388 (Jesse): the Terran/Earth hero is the new
        // Skyscraper (mesh + original texture), not the old
        // procedural spire. One instance matrix into TerranTall;
        // CreateTerranCombined normalises the mesh to this box
        // (70 x 210 x 70 m — ring-scale footprint, taller than
        // the old 120 m hero + fins, inside the ring's 90-275 m
        // height range) and the combined mesh carries the
        // collider, so collision matches the visual exactly.
        // Placement keeps the hero's north-west sector but
        // searches wider than the old spire needed: the 70 m
        // footprint (half-diagonal ~49.5 m) must clear roads /
        // driveways by > 58 m, the garage shelter (reach ~31 m)
        // by > 93 m centre-to-centre, and every already-placed
        // ring tower by > 100 m centre-to-centre (ring radius
        // >= 240 m vs hero radius <= 150 m keeps the radial gap
        // >= 90 m even at equal angle, more than the two radial
        // half-depths). If no candidate clears everything, the
        // best-clearance candidate is used — the hero is never
        // dropped and never falls back to the old spire here.
        private void BuildTerranHeroSkyscraper(int townIdx, Vector3 centre,
            Vector2 garage2D, ModelLists modelLists)
        {
            const float heroW = 70f;
            const float heroH = 210f;
            const float heroD = 70f;
            float baseAngleDeg = 202.5f + townIdx * 20f;
            Vector3 bestPos = Vector3.zero;
            float bestScore = float.NegativeInfinity;
            for (int attempt = 0; attempt < 36; attempt++)
            {
                float a = (baseAngleDeg + ((attempt % 9) - 4) * 10f) * Mathf.Deg2Rad;
                float r = 120f + (attempt / 9) * 10f;
                Vector3 pos = new Vector3(centre.x + Mathf.Cos(a) * r, 0f,
                    centre.z + Mathf.Sin(a) * r);
                float ringDist = float.PositiveInfinity;
                for (int i = 0; i < modelLists.TerranTall.Count; i++)
                {
                    Matrix4x4 m = modelLists.TerranTall[i];
                    float dx = pos.x - m.m03;
                    float dz = pos.z - m.m23;
                    ringDist = Mathf.Min(ringDist, Mathf.Sqrt(dx * dx + dz * dz));
                }
                for (int i = 0; i < modelLists.TerranSmall.Count; i++)
                {
                    Matrix4x4 m = modelLists.TerranSmall[i];
                    float dx = pos.x - m.m03;
                    float dz = pos.z - m.m23;
                    ringDist = Mathf.Min(ringDist, Mathf.Sqrt(dx * dx + dz * dz));
                }
                // One score, one threshold: > 58 means road and
                // driveway clear by > 58 m, garage by > 93 m
                // (58 + 35) and ring towers by > 100 m (58 + 42).
                float score = Mathf.Min(
                    Mathf.Min(RoadBuilder.DistanceToRoad(pos),
                        RoadBuilder.DistanceToDriveway(pos)),
                    Mathf.Min(Vector2.Distance(new Vector2(pos.x, pos.z), garage2D) - 35f,
                        ringDist - 42f));
                if (score > bestScore)
                {
                    bestScore = score;
                    bestPos = pos;
                }
                if (score > 58f)
                {
                    break;
                }
            }
            // Face the town centre, like the ring towers.
            float yaw = Mathf.Atan2(centre.x - bestPos.x, centre.z - bestPos.z) * Mathf.Rad2Deg;
            // Build #390: hero at r 120-150 m straddles the
            // 130 m town-pad edge — centre seating floated the
            // downhill base edge in Jesse's video. Footprint
            // minimum seats it flush.
            float y = GroundedBaseY(bestPos.x, bestPos.z,
                heroW * 0.5f, heroD * 0.5f, yaw);
            modelLists.TerranTall.Add(Matrix4x4.TRS(
                new Vector3(bestPos.x, y + heroH * 0.5f, bestPos.z),
                Quaternion.Euler(0f, yaw, 0f),
                new Vector3(heroW, heroH, heroD)));
        }

        // 2026-11-29 cities rework: the hero tower (reference image 2) —
        // six stacked tapered glass sections, each twisted 7 deg further,
        // white helical ribs wrapping it, terrace slabs with greenery at
        // the section joints, blue neon rings, and white crown fins.
        // ~120 m tall; reads as the reference tower from the road.
        //
        // 2026-11-29 cities DETAIL PASS: the segments get varied belt
        // tones (amber / gold / rose, one in four dark), two extra
        // thinner ribs between the three main ones, terrace trees vary
        // 4-8 per joint, the top two segments get dark mullion strips,
        // and a red beacon crowns the fins. Silhouette unchanged.
        private void BuildHeroTower(TownId town, Vector3 centre, float groundY,
            List<Matrix4x4> glassBlue, List<Matrix4x4> glassBlueLight,
            List<Matrix4x4> warmWindows, List<Matrix4x4> warmGold, List<Matrix4x4> warmRose,
            List<Matrix4x4> frameWhite, List<Matrix4x4> neonBlue,
            List<Matrix4x4> mullions, List<Matrix4x4> beaconRed,
            List<Matrix4x4> terraceSlabs, List<Matrix4x4> neonRings, List<Matrix4x4> terraceGreen,
            List<Matrix4x4> crownFins,
            string factionKind, bool useVosskStation, List<Matrix4x4> vosskStationBase,
            List<Matrix4x4> vosskStationEmissive, List<Matrix4x4> vosskStationLights)
        {
            // 2026-12-05 build 124: in Vossk the hero is six stacked
            // Vossk station instances (same 26->16 m widths, 20 m
            // segments, 7 deg twist per segment) — a twisted station
            // spire. All Terran trim is skipped: the belts, terrace
            // slabs, helical ribs, crown fins and beacon are sized
            // to a glass-box footprint and would float around the
            // station body; the station's own spike + green emissive
            // is the crown.
            // Placement: north-west side of the ring, clear of the roads.
            float baseAngleDeg = 202.5f + (int)town * 20f;
            Vector3 pos = Vector3.zero;
            for (int attempt = 0; attempt < 4; attempt++)
            {
                float a = (baseAngleDeg + attempt * 25f) * Mathf.Deg2Rad;
                float r = 100f + attempt * 8f;
                pos = new Vector3(centre.x + Mathf.Cos(a) * r, 0f, centre.z + Mathf.Sin(a) * r);
                if (RoadBuilder.DistanceToRoad(pos) > 15f)
                {
                    break;
                }
            }
            // Build #390: seat at the hero's OWN footprint
            // minimum (groundY was the town-centre height,
            // ~100 m away), flush on slopes like the Terran hero.
            groundY = GroundedBaseY(pos.x, pos.z, 13f, 13f, 0f);
            // Build #411: hero form per faction -- the twisting
            // ribbed Terran hero (Void keeps it, pink) no longer
            // stands on every planet.
            float heroW = 1f, heroSeg = 20f, heroTwist = 7f;
            bool heroRibs = true, heroTrees = true, heroHelix = true;
            int heroFins = 3; float heroFinH = 28f;
            switch (factionKind)
            {
                case "Vossk": heroW = 1.5f; heroSeg = 13f; heroTwist = 0f; heroRibs = false; heroTrees = false; heroHelix = false; heroFins = 1; heroFinH = 14f; break;
                case "Nivelian": heroW = 0.65f; heroSeg = 26f; heroTwist = 3f; heroTrees = false; heroFins = 1; heroFinH = 40f; break;
                case "Midorian": heroW = 1.35f; heroSeg = 15f; heroTwist = 0f; heroRibs = false; heroTrees = false; heroHelix = false; heroFins = 0; break;
                case "Kaamo": heroW = 1.1f; heroSeg = 22f; heroTwist = 0f; heroTrees = false; heroFins = 1; heroFinH = 34f; break;
                case "Dune": heroW = 1.6f; heroSeg = 13f; heroTwist = 0f; heroRibs = false; heroTrees = false; heroHelix = false; heroFins = 0; break;
                case "Mars": heroW = 1.4f; heroSeg = 14f; heroTwist = 0f; heroRibs = false; heroTrees = false; heroHelix = false; heroFins = 0; break;
                case "Deep": heroW = 1.3f; heroSeg = 16f; heroTwist = 4f; heroTrees = false; heroFins = 1; heroFinH = 18f; break;
                case "Void": break;
                default: heroW = 0.95f; heroSeg = 19f; heroTwist = 0f; heroRibs = false; heroTrees = false; heroFins = 2; heroFinH = 22f; break;
            }
            float[] widths = new float[] { 26f, 24f, 22f, 20f, 18f, 16f };
            for (int wi = 0; wi < widths.Length; wi++) widths[wi] *= heroW;
            float segH = heroSeg;
            System.Random rng = new System.Random(5000 + (int)town);
            for (int i = 0; i < 6; i++)
            {
                float twist = i * heroTwist;
                Quaternion rot = Quaternion.Euler(0f, twist, 0f);
                Matrix4x4 segMatrix = Matrix4x4.TRS(
                    new Vector3(pos.x, groundY + i * segH + segH * 0.5f, pos.z),
                    rot, new Vector3(widths[i], segH, widths[i]));
                if (useVosskStation)
                {
                    vosskStationBase.Add(segMatrix);
                    vosskStationEmissive.Add(segMatrix);
                    vosskStationLights.Add(segMatrix);
                    continue;
                }
                if (i < 4)
                {
                    glassBlue.Add(segMatrix);
                }
                else
                {
                    glassBlueLight.Add(segMatrix);
                }
                // One warm lit band per section — tone varies by index
                // (amber / gold / rose, one in four dark).
                float half = 0.5f - 0.14f * (0.1f + 0.5f);
                float s = 2f * half + 0.04f;
                int beltVariant = (i + (int)town) % 4;
                List<Matrix4x4> beltTarget = null;
                if (beltVariant == 1) beltTarget = warmWindows;
                else if (beltVariant == 2) beltTarget = warmGold;
                else if (beltVariant == 3) beltTarget = warmRose;
                if (beltTarget != null)
                {
                    beltTarget.Add(segMatrix * Matrix4x4.TRS(
                        new Vector3(0f, 0.1f, 0f), Quaternion.identity, new Vector3(s, 1.2f / segH, s)));
                }
                // Dark mullion strips on the top two segments (taper
                // 0.72, so the lean is 8 deg like the ring towers).
                if (i >= 4)
                {
                    float segSlope = 0.14f;
                    float segLean = Mathf.Atan(segSlope) * Mathf.Rad2Deg;
                    float segFace = 0.5f - segSlope * 0.5f;
                    foreach (float mx in new float[] { -0.22f, 0.22f })
                    {
                        mullions.Add(segMatrix * Matrix4x4.TRS(
                            new Vector3(mx, 0f, segFace + 0.03f / widths[i]), Quaternion.Euler(-segLean, 0f, 0f),
                            new Vector3(0.10f / widths[i], 0.92f, 0.06f / widths[i])));
                    }
                    foreach (float mz in new float[] { -0.22f, 0.22f })
                    {
                        mullions.Add(segMatrix * Matrix4x4.TRS(
                            new Vector3(segFace + 0.03f / widths[i], 0f, mz), Quaternion.Euler(0f, 0f, segLean),
                            new Vector3(0.06f / widths[i], 0.92f, 0.10f / widths[i])));
                    }
                }
                if (i == 0)
                {
                    continue;
                }
                // Terrace slab + neon ring at the joint below this section.
                float boundaryY = groundY + i * segH;
                float prevW = widths[i - 1];
                float slabR = (prevW + 6f) * 0.5f;
                terraceSlabs.Add(Matrix4x4.TRS(
                    new Vector3(pos.x, boundaryY + 0.7f, pos.z),
                    Quaternion.Euler(0f, (i - 1) * heroTwist, 0f),
                    new Vector3(slabR, 1.4f, slabR)));
                neonRings.Add(Matrix4x4.TRS(
                    new Vector3(pos.x, boundaryY + 1.55f, pos.z),
                    Quaternion.Euler(0f, (i - 1) * heroTwist, 0f),
                    new Vector3(slabR - 0.3f, 0.3f, slabR - 0.3f)));
                // Greenery on the terrace: 4-8 small trees ringing the
                // slab, varying by joint so no two terraces match.
                int treeCount = heroTrees ? 4 + ((i + (int)town) % 5) : 0;
                for (int t = 0; t < treeCount; t++)
                {
                    float a = t * (Mathf.PI * 2f / treeCount) + i * 0.5f;
                    float treeR = slabR - 1.2f;
                    float treeH = 2.2f + (float)rng.NextDouble() * 1.2f;
                    terraceGreen.Add(Matrix4x4.TRS(
                        new Vector3(pos.x + Mathf.Cos(a) * treeR, boundaryY + 1.4f, pos.z + Mathf.Sin(a) * treeR),
                        Quaternion.identity, new Vector3(1.2f, treeH, 1.2f)));
                }
            }
            // 2026-12-05 build 124: Vossk hero has no Terran trim —
            // the six station segments above are the whole tower.
            if (useVosskStation)
            {
                return;
            }
            // Three white helical ribs wrapping the tower (12 segments each,
            // sweeping 140 deg over the full height), plus two thinner
            // ribs (detail pass) offset between them.
            for (int rib = 0; rib < (heroRibs ? 3 : 0); rib++)
            {
                float startAngle = (rib * 120f + 20f) * Mathf.Deg2Rad;
                for (int k = 0; k < 12; k++)
                {
                    float t0 = k / 12f;
                    float t1 = (k + 1) / 12f;
                    Vector3 p0 = HeroRibPoint(pos, groundY, startAngle, t0, widths, segH);
                    Vector3 p1 = HeroRibPoint(pos, groundY, startAngle, t1, widths, segH);
                    frameWhite.Add(PropMeshUtil.BeamMatrix(p0, p1, 2.0f, 0.5f));
                }
            }
            for (int rib = 0; rib < (heroRibs ? 2 : 0); rib++)
            {
                float startAngle = (rib * 180f + 80f) * Mathf.Deg2Rad;
                for (int k = 0; k < 12; k++)
                {
                    float t0 = k / 12f;
                    float t1 = (k + 1) / 12f;
                    Vector3 p0 = HeroRibPoint(pos, groundY, startAngle, t0, widths, segH);
                    Vector3 p1 = HeroRibPoint(pos, groundY, startAngle, t1, widths, segH);
                    frameWhite.Add(PropMeshUtil.BeamMatrix(p0, p1, 1.1f, 0.35f));
                }
            }
            // One neon helix alongside the first rib (faction neon).
            if (heroHelix)
            {
                float startAngle = 20f * Mathf.Deg2Rad;
                for (int k = 0; k < 6; k++)
                {
                    float t0 = k / 6f;
                    float t1 = (k + 1) / 6f;
                    Vector3 p0 = HeroRibPoint(pos, groundY, startAngle, t0, widths, segH, -0.5f);
                    Vector3 p1 = HeroRibPoint(pos, groundY, startAngle, t1, widths, segH, -0.5f);
                    neonBlue.Add(PropMeshUtil.BeamMatrix(p0, p1, 0.8f, 0.25f));
                }
            }
            // Crown fins: three tall white points leaning out of the top.
            for (int f = 0; f < heroFins; f++)
            {
                float a = (30f + f * (360f / Mathf.Max(1, heroFins))) * Mathf.Deg2Rad;
                Vector3 leanDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 axis = Vector3.Cross(Vector3.up, leanDir);
                Quaternion tilt = Quaternion.AngleAxis(12f, axis);
                crownFins.Add(Matrix4x4.TRS(
                    new Vector3(pos.x + leanDir.x * 4f, groundY + segH * 6f, pos.z + leanDir.z * 4f),
                    tilt, new Vector3(2.5f, heroFinH, 2.5f)));
            }
            // Crown beacon (detail pass): dark pole + red beacon cube
            // above the fins, so the tower top reads at a distance.
            mullions.Add(Matrix4x4.TRS(
                new Vector3(pos.x, groundY + segH * 6f + heroFinH + 2f, pos.z), Quaternion.identity,
                new Vector3(0.2f, 4f, 0.2f)));
            beaconRed.Add(Matrix4x4.TRS(
                new Vector3(pos.x, groundY + segH * 6f + heroFinH + 4.3f, pos.z), Quaternion.identity,
                new Vector3(0.9f, 0.9f, 0.9f)));
        }

        // Point on a helical rib around the hero tower at height fraction t
        // (0 = base, 1 = top). The radius follows the tower's taper so the
        // rib hugs the glass; radialOffset moves it in (-) or out (+).
        private Vector3 HeroRibPoint(Vector3 towerPos, float groundY, float startAngle, float t,
            float[] widths, float segH, float radialOffset = 0.9f)
        {
            float y = groundY + 4f + t * 112f;
            float angle = startAngle + t * 140f * Mathf.Deg2Rad;
            int seg = Mathf.Clamp(Mathf.FloorToInt((y - groundY) / segH), 0, widths.Length - 1);
            float frac = Mathf.Clamp01(((y - groundY) - seg * segH) / segH);
            float halfW = widths[seg] * (0.5f - 0.14f * frac);
            float r = halfW + radialOffset;
            return new Vector3(towerPos.x + Mathf.Cos(angle) * r, y, towerPos.z + Mathf.Sin(angle) * r);
        }
    }
}
