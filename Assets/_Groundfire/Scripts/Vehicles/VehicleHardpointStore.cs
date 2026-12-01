using System;
using System.Globalization;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Per-model hardpoint overrides (2026-12-01, Jesse: Model
    /// Settings menu — hardpoints editor). Every model — built-in
    /// or mod-imported — gets its own Primary / Secondary / Turret
    /// / Engine / Exhaust mount positions, FREE, no credits cost,
    /// stored per model in PlayerPrefs (the settings pattern, like
    /// VehicleScaleStore — NOT in the save file, so a model's
    /// mounts follow the player across saves).
    ///
    /// Stored as BASE values (unscaled model metres, one string
    /// per model: "P:x,y,z;x,y,z|S:...|T:...|E:...|X:...", only
    /// the groups that differ from the built-in defaults are
    /// written, so the defaults can still evolve underneath).
    /// The model's scale multiplier is NOT baked into them: it is
    /// applied at build time by the vehicle root's localScale,
    /// exactly like the mesh — the mounts are root children
    /// (Muzzle / SecondaryMounts / turret heads / fly jets), so
    /// they scale with the model. The SeaQuest 3x did the same
    /// thing the other way round: its mesh was baked x3 at root
    /// scale 1, so its SPEC mounts were x3'd to match; here the
    /// root scales, so the base mounts stay as authored and the
    /// build scales them. Multiplying the stored vectors by the
    /// scale as well would double-scale them — guns at scale^2
    /// off the hull.
    ///
    /// A mount position is edited, never added or removed — the
    /// mount counts stay the model's built-in counts (turret is
    /// always exactly 2, padded on load by PadTurretMounts).
    /// Engine mounts are recorded for the Shipbuilder / export;
    /// the rear turbine flame reads them at build time (one plume
    /// per engine mount — VehicleBuilder.AddRearExhaustFlame, the
    /// 2026-12-01 GoF2 look), so moving an engine mount in Model
    /// Settings moves the flame with it.
    ///
    /// Keys: built-ins "Groundfire.ModelHardpoints.&lt;VehicleId&gt;";
    /// mods "Groundfire.ModelHardpoints.mod:&lt;folder id&gt;" — the
    /// mod folder name is the stable identity (used in the save
    /// file), the same "mod:" key space as VehiclePaintStore.
    /// </summary>
    public static class VehicleHardpointStore
    {
        public const int GroupPrimary = 0;
        public const int GroupSecondary = 1;
        public const int GroupTurret = 2;
        public const int GroupEngine = 3;
        public const int GroupExhaust = 4;
        public const int GroupCount = 5;

        private const string KeyPrefix = "Groundfire.ModelHardpoints.";

        public static string KeyFor(VehicleId id)
        {
            return KeyPrefix + id.ToString();
        }

        public static string KeyForMod(string modId)
        {
            return KeyPrefix + "mod:" + modId;
        }

        public static string GroupName(int group)
        {
            switch (group)
            {
                case GroupPrimary: return "PRIMARY";
                case GroupSecondary: return "SECONDARY";
                case GroupTurret: return "TURRET";
                case GroupEngine: return "ENGINE";
                case GroupExhaust: return "EXHAUST";
                default: return "MOUNTS";
            }
        }

        public static Vector3[] GroupMounts(HardpointSet set, int group)
        {
            if (set == null)
            {
                return null;
            }
            switch (group)
            {
                case GroupPrimary: return set.PrimaryMounts;
                case GroupSecondary: return set.SecondaryMounts;
                case GroupTurret: return set.TurretMounts;
                case GroupEngine: return set.EngineMounts;
                case GroupExhaust: return set.ExhaustPorts;
                default: return null;
            }
        }

        public static void SetGroupMounts(HardpointSet set, int group, Vector3[] mounts)
        {
            if (set == null)
            {
                return;
            }
            switch (group)
            {
                case GroupPrimary: set.PrimaryMounts = mounts; break;
                case GroupSecondary: set.SecondaryMounts = mounts; break;
                case GroupTurret: set.TurretMounts = mounts; break;
                case GroupEngine: set.EngineMounts = mounts; break;
                case GroupExhaust: set.ExhaustPorts = mounts; break;
            }
        }

        /// <summary>Defaults with the stored overrides applied (a
        /// stored group replaces that whole group; unstored groups
        /// keep the current defaults). Returns a fresh copy — the
        /// defaults object is never mutated.</summary>
        public static HardpointSet GetEffective(string key, HardpointSet defaults)
        {
            if (defaults == null)
            {
                return null;
            }
            HardpointSet result = Clone(defaults);
            if (string.IsNullOrEmpty(key))
            {
                return result;
            }
            string stored = PlayerPrefs.GetString(key, string.Empty);
            if (string.IsNullOrEmpty(stored))
            {
                return result;
            }
            string[] groups = stored.Split('|');
            for (int i = 0; i < groups.Length; i++)
            {
                string groupText = groups[i];
                if (groupText.Length < 2 || groupText[1] != ':')
                {
                    continue;
                }
                int group = GroupFromLetter(groupText[0]);
                if (group < 0)
                {
                    continue;
                }
                Vector3[] mounts = ParseMounts(groupText.Substring(2));
                if (mounts == null)
                {
                    continue;
                }
                SetGroupMounts(result, group, mounts);
            }
            return result;
        }

        /// <summary>True when this model has any stored override.</summary>
        public static bool HasOverrides(string key)
        {
            return !string.IsNullOrEmpty(key) && PlayerPrefs.HasKey(key);
        }

        /// <summary>Stores one mount position. Groups that match
        /// the defaults are not stored, so a model whose every
        /// mount is back at default holds no key at all.</summary>
        public static void SetMount(string key, HardpointSet defaults, int group, int index, Vector3 value)
        {
            if (string.IsNullOrEmpty(key) || defaults == null)
            {
                return;
            }
            HardpointSet effective = GetEffective(key, defaults);
            Vector3[] mounts = GroupMounts(effective, group);
            if (mounts == null || index < 0 || index >= mounts.Length)
            {
                return;
            }
            mounts[index] = value;
            Save(key, effective, defaults);
        }

        /// <summary>Forgets every override for this model — the
        /// built-in mounts come back.</summary>
        public static void Reset(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }

        private static void Save(string key, HardpointSet effective, HardpointSet defaults)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int group = 0; group < GroupCount; group++)
            {
                Vector3[] mounts = GroupMounts(effective, group);
                Vector3[] defaultMounts = GroupMounts(defaults, group);
                if (MountsEqual(mounts, defaultMounts))
                {
                    continue;
                }
                if (sb.Length > 0)
                {
                    sb.Append('|');
                }
                sb.Append(GroupLetter(group));
                sb.Append(':');
                sb.Append(FormatMounts(mounts));
            }
            if (sb.Length == 0)
            {
                PlayerPrefs.DeleteKey(key);
            }
            else
            {
                PlayerPrefs.SetString(key, sb.ToString());
            }
            PlayerPrefs.Save();
        }

        private static HardpointSet Clone(HardpointSet source)
        {
            HardpointSet copy = new HardpointSet();
            copy.PrimaryMounts = HardpointSet.Copy(source.PrimaryMounts);
            copy.SecondaryMounts = HardpointSet.Copy(source.SecondaryMounts);
            copy.TurretMounts = HardpointSet.Copy(source.TurretMounts);
            copy.EngineMounts = HardpointSet.Copy(source.EngineMounts);
            copy.ExhaustPorts = HardpointSet.Copy(source.ExhaustPorts);
            return copy;
        }

        private static bool MountsEqual(Vector3[] a, Vector3[] b)
        {
            if (a == null || b == null)
            {
                return a == b;
            }
            if (a.Length != b.Length)
            {
                return false;
            }
            for (int i = 0; i < a.Length; i++)
            {
                if (!Mathf.Approximately(a[i].x, b[i].x)
                    || !Mathf.Approximately(a[i].y, b[i].y)
                    || !Mathf.Approximately(a[i].z, b[i].z))
                {
                    return false;
                }
            }
            return true;
        }

        private static char GroupLetter(int group)
        {
            switch (group)
            {
                case GroupPrimary: return 'P';
                case GroupSecondary: return 'S';
                case GroupTurret: return 'T';
                case GroupEngine: return 'E';
                case GroupExhaust: return 'X';
                default: return '?';
            }
        }

        private static int GroupFromLetter(char letter)
        {
            switch (letter)
            {
                case 'P': return GroupPrimary;
                case 'S': return GroupSecondary;
                case 'T': return GroupTurret;
                case 'E': return GroupEngine;
                case 'X': return GroupExhaust;
                default: return -1;
            }
        }

        private static string FormatMounts(Vector3[] mounts)
        {
            if (mounts == null || mounts.Length == 0)
            {
                return string.Empty;
            }
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < mounts.Length; i++)
            {
                if (i > 0)
                {
                    sb.Append(';');
                }
                sb.Append(FormatFloat(mounts[i].x));
                sb.Append(',');
                sb.Append(FormatFloat(mounts[i].y));
                sb.Append(',');
                sb.Append(FormatFloat(mounts[i].z));
            }
            return sb.ToString();
        }

        private static string FormatFloat(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        private static Vector3[] ParseMounts(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return new Vector3[0];
            }
            string[] mountTexts = text.Split(';');
            Vector3[] mounts = new Vector3[mountTexts.Length];
            for (int i = 0; i < mountTexts.Length; i++)
            {
                string[] parts = mountTexts[i].Split(',');
                if (parts.Length != 3)
                {
                    return null;
                }
                float x;
                float y;
                float z;
                if (!float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x)
                    || !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y)
                    || !float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out z))
                {
                    return null;
                }
                mounts[i] = new Vector3(x, y, z);
            }
            return mounts;
        }
    }
}
