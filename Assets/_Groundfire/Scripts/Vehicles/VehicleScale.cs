using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Per-model scale (2026-12-01, Jesse: Model Settings menu).
    /// Every model — built-in or mod-imported — gets its own size
    /// multiplier, 0.25x-4x in 0.05 steps, default 1.0x — FREE, no
    /// credits cost, and stored per model in PlayerPrefs (the
    /// settings pattern, like the Options menu's movement/audio
    /// choices — NOT in the save file, so a model's size follows
    /// the player across saves, the way a setting should).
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

        private const string KeyPrefix = "Groundfire.ModelScale.";

        public static string KeyFor(VehicleId id)
        {
            return KeyPrefix + id.ToString();
        }

        public static string KeyForMod(string modId)
        {
            return KeyPrefix + "mod:" + modId;
        }

        /// <summary>Scale for a model, 1.0 when never set. Always
        /// clamped to the 0.25x-4x range.</summary>
        public static float GetScale(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return DefaultScale;
            }
            return Mathf.Clamp(PlayerPrefs.GetFloat(key, DefaultScale), MinScale, MaxScale);
        }

        /// <summary>Scale for a model, 1.0 when never set. Always
        /// clamped to the 0.25x-4x range.</summary>
        public static float GetScale(VehicleId id)
        {
            return GetScale(KeyFor(id));
        }

        /// <summary>True when a model has a non-default scale.</summary>
        public static bool HasCustomScale(string key)
        {
            return !Mathf.Approximately(GetScale(key), DefaultScale);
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
