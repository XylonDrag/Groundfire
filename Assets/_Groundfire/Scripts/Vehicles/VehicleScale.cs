using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Per-model scale (2026-12-01, Jesse: Model Settings menu).
    /// Every model — built-in or mod-imported — gets its own size
    /// multiplier, 0.25x-4x in 0.05 steps — FREE, no credits cost,
    /// and stored per model in PlayerPrefs (the settings pattern,
    /// like the Options menu's movement/audio choices — NOT in the
    /// save file, so a model's size follows the player across
    /// saves, the way a setting should).
    ///
    /// DEFAULT is 1.0x for every model EXCEPT the 1989 Batmobile
    /// (1.725x), the 1989 Batwing (2.30x), the built-in THE BATJET
    /// SHADOWBOT (2.30x, follow-up to #69, Jesse 2026-12-03:
    /// "set the built-in Shadowbot to 2.30x too") — and Jesse's
    /// Batjet mods, which share the 1989 Batwing's 2.30x default
    /// (build #69, 2026-12-03, Jesse: "Make all my batjet mods
    /// the same scale as the 1989 Batwing"). The two used to
    /// share a 2.30x default (2026-12-01, Jesse: "make the
    /// batmobile default scale the one in this screenshot" — the
    /// Model Settings shot showing 2.30x; "The 1989 Batwing
    /// should be the same scale as the 1989 Batmobile"); on
    /// 2026-12-02 Jesse cut the Batmobile's default by 25%
    /// (2.30 x 0.75 = 1.725) while the Batwing stays at 2.30x.
    /// A model with no stored key builds at its default; RESET
    /// deletes the key, so it returns to the model's default,
    /// not to 1.0x. Stored values always win over the default —
    /// a Batmobile already stored at 2.30x is unaffected by the
    /// new default — so build #69 also ships a one-time
    /// migration (ModManager.MigrateBatjetScalesOnce) that deletes
    /// any stored Batjet scale that is not already 2.30x — mod
    /// keys and the built-in Shadowbot's key alike — so the
    /// new default actually applies to Batjets Jesse had already
    /// scaled. After the migration runs once, Jesse can re-scale
    /// any Batjet in Model Settings and it sticks.
    ///
    /// The multiplier applies ON TOP of the staged base size:
    /// SeaQuest at 1.0x is its current 27 m (OBJ vertices x3 in
    /// the tree, spec 27.00 m long); 2.0x makes it 54 m. It is
    /// applied at build time, at the very end, as the vehicle
    /// root's localScale — one place per builder, so it covers
    /// every model the same way: player vehicle, NPCs, hangar
    /// display/parked vehicles and the Model Settings preview all
    /// build through it (BuildVehicle for built-ins,
    /// BuildModVehicle for mods, on top of the mod's own
    /// def.Scale). Because it is the root scale, it scales
    /// consistently: the mesh (Body child), the BoxCollider (spec
    /// dims, local — world size follows), the hardpoint mounts
    /// (Muzzle / SecondaryMounts / turret heads are root children,
    /// so guns, missiles and turrets fire from the hull surface at
    /// any scale), the fly exhaust, dive lights and GroundOffset
    /// (Body localPosition scales with the root, so the lowest
    /// point stays on the ground). Stats, prices and crush depth
    /// are untouched — size only.
    ///
    /// Keys: built-ins "Groundfire.ModelScale.&lt;VehicleId&gt;";
    /// mods "Groundfire.ModelScale.mod:&lt;folder id&gt;" — the mod
    /// folder name is the stable identity (used in the save file),
    /// the same "mod:" key space as VehiclePaintStore.
    /// </summary>
    public static class VehicleScaleStore
    {
        public const float MinScale = 0.25f;
        public const float MaxScale = 4f;
        public const float Step = 0.05f;
        public const float DefaultScale = 1f;

        /// <summary>1989 Batmobile default scale (2026-12-02,
        /// Jesse: −25% from 2.30x = 1.725x). The 1989 Batwing
        /// keeps its own 2.30x default (below) — the two no
        /// longer share a constant.</summary>
        public const float BatmobileDefaultScale = 1.725f;

        /// <summary>1989 Batwing default scale (2026-12-01,
        /// Jesse): builds at 2.30x unless the player stored a
        /// different scale for it.</summary>
        public const float Batwing1989DefaultScale = 2.30f;

        private const string KeyPrefix = "Groundfire.ModelScale.";

        /// <summary>Default scale for a model: 1.725x for the
        /// 1989 Batmobile, 2.30x for the 1989 Batwing and the
        /// built-in THE BATJET SHADOWBOT (follow-up to #69, Jesse
        /// 2026-12-03), 1.0x for everything else.</summary>
        public static float DefaultScaleFor(VehicleId id)
        {
            if (id == VehicleId.Batmobile) return BatmobileDefaultScale;
            if (id == VehicleId.Batwing1989) return Batwing1989DefaultScale;
            if (id == VehicleId.BatwingShadowbot) return Batwing1989DefaultScale;
            return DefaultScale;
        }

        /// <summary>Default scale for a scale key: parses the
        /// VehicleId out of a built-in key ("Groundfire.ModelScale.
        /// Batmobile"); Batjet mod keys ("...mod:&lt;folder&gt;" whose
        /// folder id carries "batjet") default to the 1989
        /// Batwing's 2.30x (build #69); every other mod key and
        /// anything unparseable defaults to 1.0x.</summary>
        public static float DefaultScaleForKey(string key)
        {
            if (!string.IsNullOrEmpty(key) && key.StartsWith(KeyPrefix))
            {
                string suffix = key.Substring(KeyPrefix.Length);
                if (suffix.StartsWith("mod:"))
                {
                    // 2026-12-03 build #69 (Jesse): Batjet mods
                    // share the 1989 Batwing's 2.30x default.
                    if (IsBatjetMod(suffix.Substring(4), null))
                    {
                        return Batwing1989DefaultScale;
                    }
                    return DefaultScale;
                }
                VehicleId id;
                if (System.Enum.TryParse<VehicleId>(suffix, out id))
                {
                    return DefaultScaleFor(id);
                }
            }
            return DefaultScale;
        }

        /// <summary>True when a mod is one of Jesse's Batjet mods:
        /// its folder id or display name contains "batjet"
        /// (underscores count as spaces, case-insensitive) — the
        /// same token idiom as VehicleExhaustStore's Batwing
        /// tokens. Covers batjet_shadowbot_gf and the Ship Mod
        /// Builder Batjets (batman_forever_batjet,
        /// batman_vs_superman_batjet,
        /// kenner_1990_batjet_dark_knight_collection,
        /// batmans_batjet_toy). Batjet mods default to the 1989
        /// Batwing's 2.30x (build #69, Jesse 2026-12-03).</summary>
        public static bool IsBatjetMod(string id, string name)
        {
            return MatchesBatjetToken(id) || MatchesBatjetToken(name);
        }

        private static bool MatchesBatjetToken(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }
            return text.ToLowerInvariant().Replace('_', ' ').Contains("batjet");
        }

        public static string KeyFor(VehicleId id)
        {
            return KeyPrefix + id.ToString();
        }

        public static string KeyForMod(string modId)
        {
            return KeyPrefix + "mod:" + modId;
        }

        /// <summary>Scale for a model: the stored value when set,
        /// else the model's default (1.725x Batmobile, 2.30x 1989
        /// Batwing and built-in THE BATJET SHADOWBOT, 1.0x
        /// everything else). Always clamped to the 0.25x-4x range.
        /// Stored values always win over the default.</summary>
        public static float GetScale(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return DefaultScale;
            }
            return Mathf.Clamp(PlayerPrefs.GetFloat(key, DefaultScaleForKey(key)), MinScale, MaxScale);
        }

        /// <summary>Scale for a model: the stored value when set,
        /// else the model's default. Always clamped to the 0.25x-4x
        /// range.</summary>
        public static float GetScale(VehicleId id)
        {
            return GetScale(KeyFor(id));
        }

        /// <summary>True when a model has a scale different from
        /// its own default (1.725x Batmobile, 2.30x 1989 Batwing
        /// and built-in THE BATJET SHADOWBOT, 1.0x others).</summary>
        public static bool HasCustomScale(string key)
        {
            return !Mathf.Approximately(GetScale(key), DefaultScaleForKey(key));
        }

        /// <summary>True when a model has a non-default scale.</summary>
        public static bool HasCustomScale(VehicleId id)
        {
            return HasCustomScale(KeyFor(id));
        }

        public static void SetScale(string key, float scale)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }
            scale = Mathf.Clamp(scale, MinScale, MaxScale);
            // Snap to the 0.05 step so the slider and the steppers
            // can never disagree about the stored value.
            scale = Mathf.Round(scale / Step) * Step;
            scale = Mathf.Clamp(scale, MinScale, MaxScale);
            PlayerPrefs.SetFloat(key, scale);
            PlayerPrefs.Save();
        }

        public static void SetScale(VehicleId id, float scale)
        {
            SetScale(KeyFor(id), scale);
        }

        public static void ResetScale(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }

        public static void ResetScale(VehicleId id)
        {
            ResetScale(KeyFor(id));
        }
    }
}
