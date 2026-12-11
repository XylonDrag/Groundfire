using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// 2026-12-06 (build #191, Jesse: "Even though space is dark,
    /// make sure all the NPCs are visible, same for any other dark
    /// place"): the dark-glow system for NPC ships. Extends build
    /// #181's ApplyVoidNpcGlow (Void-only, always on) to every NPC
    /// in every dark environment, reusing its exact mechanism —
    /// clone the URP Lit hull materials, _EmissionMap = the ship's
    /// own diffuse, _EmissionColor = the world's tint x 1.5,
    /// _EMISSION enabled — and adds a per-NPC on/off toggle so the
    /// glow follows the darkness where it changes (the day/night
    /// cycle on the planet).
    ///
    /// DARKNESS RULE (IsDark): always dark in space, underwater
    /// and on the moon (those environments never get bright); the
    /// Void world is always dark-lit (build #154/#181: ambient
    /// ~0.03, dim moon 0.18 at all times); on a planet the night
    /// segment of the day/night cycle is dark (u 0.10-0.40, the
    /// cycle's own segment — sun 0.18-0.50, ambient 0.03-0.12).
    /// Day (u 0.50-0.90, sun 1.10-1.35) is bright: glow off, so
    /// nothing leaks into a daytime planet surface.
    ///
    /// DARK PLACES AUDIT (build #191, from the code — not guessed):
    ///   space (all 4 worlds; ambient fixed ~0.05, black backdrop,
    ///     JumpGateSystem.ApplySpaceRendering) — SpaceTraffic (40
    ///     ambient ships/world) + Void space NPCs (NpcAI, 12) +
    ///     moon rovers (NpcAI, 7/world on the moon).
    ///   night planet surface (Terran/Vossk/Mars; Void always) —
    ///     the whole NpcSpawner population (air/ground/drive/
    ///     police) + RaiderSpawner's Duster/Mammoth.
    ///   deep water / diving (dark-blue fog 0-55 m, dimmed ambient,
    ///     OceanBuilder) — water NPCs (subs, 4/world).
    ///   Void ground — build #181, re-verified here (same tint,
    ///     same strength, same always-on rule).
    ///   mine (underground) — NO NPC ever spawns there (no spawner
    ///     references the mine; ground NPCs drive surface roads,
    ///     the mine is a separate volume at y ~-489). Audited,
    ///     nothing to do.
    /// Creatures (AmbientCreatures) are not NPCs and are out of
    /// scope. The player's ship is never touched.
    ///
    /// TINTS (measured in build191/measure_tints.py — per-texel
    /// emission luminance, fraction of hull texels above 0.08,
    /// the #181 distinguishability bar; Azov/Betty/VoidX/PoliceCar
    /// textures): Terran warm white 0.87-0.92, Vossk green
    /// 0.75-0.85, Mars rust 0.71-0.81, Void pink 0.50-0.68
    /// (kept #181 exactly). Warm white is the strongest treatment
    /// on every hull; the world tints stay because Jesse wants
    /// the colour to fit the world, and each clears the bar.
    /// </summary>
    internal static class NpcDarkGlow
    {
        /// <summary>
        /// Emission strength (build #181's measured balance point:
        /// ground distinguishable 0.62-0.72, Michelson 0.77-0.80).
        /// </summary>
        public const float EmissionStrength = 1.5f;

        /// <summary>
        /// Night segment of the day/night cycle
        /// (TownBuilder.DayNightCycle: night runs u 0.10-0.40,
        /// day runs u 0.50-0.90).
        /// </summary>
        public const float NightStartU = 0.10f;
        public const float NightEndU = 0.40f;

        /// <summary>
        /// Glow tint per world. Void keeps build #181 exactly;
        /// Terran is warm white (the strongest treatment on every
        /// measured hull); Vossk green and Mars rust are the
        /// world's own accent colours (WorldTheme).
        /// </summary>
        public static Color GlowTintFor(WorldId world)
        {
            switch (world)
            {
                case WorldId.Void: return WorldTheme.VoidPinkGlow;
                case WorldId.Vossk: return WorldTheme.VosskGreenAccent;
                case WorldId.Vossk2: return WorldTheme.VosskGreenAccent;
                case WorldId.Mars: return WorldTheme.MarsRustAccent;
                default: return new Color(1.00f, 0.95f, 0.85f);
            }
        }

        /// <summary>
        /// Is this NPC in darkness right now? Space, water and
        /// moon are always dark; the Void world is always dark-lit;
        /// a planet NPC is dark only in the cycle's night segment.
        /// The day/night lock is respected automatically (a Night
        /// lock freezes u at 0.25, always dark; a Day lock at 0.70,
        /// never dark).
        /// </summary>
        public static bool IsDark(WorldId world, bool isSpace, bool isWater, bool isMoon)
        {
            if (world == WorldId.Void)
            {
                return true;
            }
            if (isSpace || isWater || isMoon)
            {
                return true;
            }
            float u = DayNightCycle.TimeOfDay;
            return u >= NightStartU && u <= NightEndU;
        }

        /// <summary>
        /// Clones the URP Lit hull materials of an NPC ship (build
        /// #181's exact rule: the material's shader must be
        /// Universal Render Pipeline/Lit and it must have a
        /// _BaseMap — that skips the neon MatFreshGlow materials,
        /// which have no _BaseMap, and any unlit/shared materials)
        /// and wires the emission from the ship's own diffuse, so
        /// the glow keeps the ship's colours instead of washing
        /// them out. Returns the cloned materials (empty when
        /// nothing applied — e.g. a ship with no textured hull
        /// material); startOn sets the initial _EMISSION keyword
        /// state. The originals are never mutated, so a shared
        /// cache material (RuntimeTextureLoader) stays clean for
        /// every other user of the same vehicle.
        /// </summary>
        public static Material[] CloneGlowMaterials(GameObject npcObject, WorldId world, bool startOn)
        {
            if (npcObject == null)
            {
                return new Material[0];
            }
            Color tint = GlowTintFor(world);
            List<Material> clones = new List<Material>();
            Dictionary<Material, Material> byShared = new Dictionary<Material, Material>();
            Renderer[] renderers = npcObject.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material mat = renderers[i].sharedMaterial;
                if (mat == null || !mat.HasProperty("_BaseMap"))
                {
                    continue;
                }
                if (mat.shader == null || mat.shader.name != "Universal Render Pipeline/Lit")
                {
                    continue;
                }
                Texture baseMap = mat.GetTexture("_BaseMap");
                if (baseMap == null)
                {
                    continue;
                }
                Material clone;
                if (!byShared.TryGetValue(mat, out clone))
                {
                    clone = new Material(mat);
                    clone.SetTexture("_EmissionMap", baseMap);
                    clone.SetColor("_EmissionColor", tint * EmissionStrength);
                    if (startOn)
                    {
                        clone.EnableKeyword("_EMISSION");
                    }
                    else
                    {
                        clone.DisableKeyword("_EMISSION");
                    }
                    byShared.Add(mat, clone);
                    clones.Add(clone);
                }
                renderers[i].sharedMaterial = clone;
            }
            return clones.ToArray();
        }

        /// <summary>
        /// Turns the glow on or off (keyword only — the cloned
        /// materials keep their _EmissionMap/_EmissionColor, so
        /// toggling is free: no re-clone, no re-assignment).
        /// </summary>
        public static void SetGlow(Material[] glowMaterials, bool on)
        {
            if (glowMaterials == null)
            {
                return;
            }
            for (int i = 0; i < glowMaterials.Length; i++)
            {
                if (glowMaterials[i] == null)
                {
                    continue;
                }
                if (on)
                {
                    glowMaterials[i].EnableKeyword("_EMISSION");
                }
                else
                {
                    glowMaterials[i].DisableKeyword("_EMISSION");
                }
            }
        }
    }
}
