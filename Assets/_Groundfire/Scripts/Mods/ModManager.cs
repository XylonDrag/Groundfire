using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Optional per-mod metadata file (mod.json). Every field is
    /// optional — a folder with just a mesh file is a valid mod.
    /// Parsed with JsonUtility, so field names must match exactly.
    /// Hardpoints (2026-11-29, Shipbuilder contract): five arrays
    /// of {"x","y","z"} in VEHICLE-ROOT space — origin at ground
    /// level under the model centre, y = 0 at the ground, +Z
    /// forward, +Y up — the SAME space as colliderCenter (the
    /// Shipbuilder writes x = scale·x_L, y = groundOffset +
    /// scale·y_L, z = scale·z_L). "turretMounts" always carries
    /// exactly 2 entries per vehicle (the Shipbuilder enforces it;
    /// a source with fewer is padded by Hardpoints at load).
    /// Mods WITHOUT hardpoints keep working: LoadDef leaves the
    /// arrays null and Hardpoints.ForMod derives defaults.
    /// 2026-12-03 build #58 (Jesse): a mod that already defines
    /// hardpoints defaults to those — LoadDef sanitises each group
    /// (drops malformed entries, logs them) and keeps the rest
    /// verbatim; only groups the mod leaves empty get the computed
    /// defaults. Already-imported mods are untouched.
    /// music (2026-12-01): optional background-music filename
    /// inside the mod folder (e.g. "mytrack.mp3") — plays looped
    /// while the mod is equipped (see AudioManager). Supported:
    /// .mp3, .ogg/.oga, .wav, .aac, .m4a, .aif, .aiff.
    /// </summary>
    [Serializable]
    public class ModJson
    {
        public string name;
        public string author;
        public string format;
        public int price;
        public float topSpeed;
        public float accel;
        public float turnRate;
        public float maxHealth;
        public int cargoCapacity;
        // Build #416 (Jesse): varied slots for mods. Optional;
        // 0/absent = derive from hardpoints / judgment. Turret
        // uses -1 for absent so an explicit 0 is honoured.
        public int primarySlots;
        public int secondarySlots;
        public int turretSlots = -1;
        public int equipmentSlots;
        public string weaponName;
        public float weaponDamage;
        public float weaponFireRate;
        public string mesh;
        public string diffuse;
        public string normal;
        public string metallic;
        public string roughness;
        public string ao;
        public string orm;
        public string music;
        public float scale;
        public float groundOffset;
        public float frontZ;
        public Vector3 colliderCenter;
        public Vector3 colliderSize;
        public Vector3[] primaryMounts;
        public Vector3[] secondaryMounts;
        public Vector3[] turretMounts;
        public Vector3[] engineMounts;
        public Vector3[] exhaustPorts;
        // 2026-12-01 exhaust (Model Settings): the mod's own exhaust
        // — colour as "#RRGGBB" (or "RRGGBB"), shape 0 Tapered / 1
        // Straight / 2 Needle / 3 Flared, length in metres, radius in
        // metres (0 = derive from the nozzle). All optional; absent
        // means the defaults (yellow, tapered, 1.20 m).
        public string exhaustColor;
        public int exhaustShape;
        public float exhaustLength;
        public float exhaustRadius;
    }

    /// <summary>
    /// One discovered mod vehicle: a folder under
    /// Application.persistentDataPath + "/Mods/&lt;id&gt;/" with a mesh
    /// file (.obj, .aem or .glb), optional textures and an optional
    /// mod.json. The folder name is the stable id (used in the save
    /// file). A .zip dropped in the Mods folder is extracted to a
    /// folder of the same name on Scan (see ModManager.ExtractZips).
    /// </summary>
    public class ModVehicleDef
    {
        public string Id;
        public string Name;
        public string Author;
        public string Format;
        public string FolderPath;
        public int Price;
        public float TopSpeed;
        public float Accel;
        public float TurnRate;
        public float MaxHealth;
        public int CargoCapacity;
        public int PrimarySlots;
        public int SecondarySlots;
        public int TurretSlots = -1;
        public int EquipmentSlots;
        public string WeaponName;
        public float WeaponDamage;
        public float WeaponFireRate;
        public string MeshPath;
        public string MeshKind;
        public string DiffusePath;
        public string NormalPath;
        public string MetallicPath;
        public string RoughnessPath;
        public string AoPath;
        public string OrmPath;
        /// <summary>
        /// Background music from mod.json "music" (2026-12-01): the
        /// resolved full path of the audio file inside the mod
        /// folder, or null when the mod has none. Supported: .mp3,
        /// .ogg/.oga, .wav, .aac, .m4a, .aif, .aiff. Loaded lazily
        /// at runtime by AudioManager — mods live on the device,
        /// not in Resources, so the clip comes from a file:// load.
        /// </summary>
        public string MusicPath;
        /// <summary>
        /// Runtime state only — never serialized. The loaded music
        /// clip (null until AudioManager finishes loading it),
        /// whether a load is in flight, and whether the last load
        /// failed (failed loads are never retried — the mod just
        /// plays its fallback track).
        /// </summary>
        public AudioClip MusicClip;
        public bool MusicLoadStarted;
        public bool MusicLoadFailed;
        public float Scale;
        /// <summary>
        /// True when mod.json specified its own "scale" (build
        /// #77, 2026-12-03, Jesse: "unless a mod uploaded by a
        /// user specifies otherwise"). An explicit scale exempts
        /// the mod from the minimum-size floor — the mod's scale
        /// wins, both for the default (VehicleScaleStore never
        /// raises it) and for the one-time stored-scale
        /// migration (a stored scale on such a mod is left
        /// alone). False when the scale is the format default
        /// (1 for .obj/.glb, 0.00210585 for .aem).
        /// </summary>
        public bool HasExplicitScale;
        public float GroundOffset;
        public float FrontZ;
        public Vector3 ColliderCenter;
        public Vector3 ColliderSize;
        /// <summary>
        /// Hardpoints from mod.json (2026-11-29, Shipbuilder
        /// contract), in VEHICLE-ROOT space (origin at ground level
        /// under the model centre, y = 0 at the ground — same as
        /// ColliderCenter). Null/empty when the mod has none:
        /// Hardpoints.ForMod derives defaults then. TurretMounts
        /// is padded to exactly 2 at load (see Hardpoints).
        /// </summary>
        public Vector3[] PrimaryMounts;
        public Vector3[] SecondaryMounts;
        public Vector3[] TurretMounts;
        public Vector3[] EngineMounts;
        public Vector3[] ExhaustPorts;

        /// <summary>
        /// Exhaust from mod.json (2026-12-01, Model Settings): the
        /// mod's own exhaust colour / shape / length / radius. The
        /// per-model PlayerPrefs store (VehicleExhaustStore) overrides
        /// these when the user customises the mod; otherwise the mod
        /// plays its own exhaust. HasExhaust is false when mod.json
        /// carries no exhaust at all (GoF2 defaults then apply).
        /// </summary>
        public bool HasExhaust;
        public string ExhaustColor;
        public int ExhaustShape;
        public float ExhaustLength;
        public float ExhaustRadius;

        /// <summary>
        /// Base-colour texture embedded in the GLB itself (set by
        /// LoadModMesh for .glb mods). Used as the diffuse when the
        /// mod folder has no diffuse texture file of its own.
        /// Runtime state only — never serialized.
        /// </summary>
        public Texture2D EmbeddedDiffuse;
        /// <summary>
        /// baseColorFactor from the GLB's first material (set by
        /// LoadModMesh for .glb mods). Applied as the material tint
        /// when the mod has no diffuse texture at all.
        /// </summary>
        public Color EmbeddedBaseColor = Color.white;
        public bool HasEmbeddedBaseColor;

        public string DisplayName
        {
            get { return string.IsNullOrEmpty(Name) ? Id : Name; }
        }

        /// <summary>
        /// Stats as a VehicleData for the controller/weapon/health.
        /// The Id is a placeholder (VehicleId.Duster): mod vehicles
        /// have no enum value, and nothing in the driving/weapon code
        /// reads VehicleData.Id for the player vehicle (only RaiderAI
        /// copies it for raiders, which are never mods).
        /// </summary>
        public VehicleData ToVehicleData()
        {
            VehicleData data = new VehicleData(VehicleId.Duster,
                DisplayName, Price, TopSpeed, Accel, TurnRate,
                MaxHealth, CargoCapacity, WeaponName, WeaponDamage,
                WeaponFireRate);
            // Build #416: the mod's own cargo (the constructor
            // takes the built-in profile for the placeholder id).
            // Build #417: scaled to the active Space / Ground /
            // Underwater set (mods are Space-native).
            data.CargoCapacity = VehicleSlots.ForMod(this).Cargo;
            return data;
        }
    }

    /// <summary>
    /// Runtime mod system (Groundfire, 2026-11-28). Static, dependency-
    /// free: no new packages, no prefabs, no Resources use.
    ///
    /// Mod folder layout (on the device, Android):
    ///   &lt;persistentDataPath&gt;/Mods/&lt;mod-id&gt;/model.obj (or .aem / .glb)
    ///   &lt;persistentDataPath&gt;/Mods/&lt;mod-id&gt;/diffuse.png ...
    ///   &lt;persistentDataPath&gt;/Mods/&lt;mod-id&gt;/mod.json (optional)
    /// A .zip file dropped in the Mods folder is a vehicle too: Scan
    /// extracts it to a folder of the same name (see ExtractZips).
    ///
    /// Each mod = one folder. The mesh is .obj (RuntimeObjLoader),
    /// .aem (AemImporter, GoF2 mesh format) or .glb (RuntimeGlbLoader,
    /// glTF 2.0 binary — self-contained, no packages; Unity 6 has no
    /// built-in glTF import). Textures are .png/.jpg
    /// (Texture2D.LoadImage) or .aei (AeiImporter). A GLB's embedded
    /// base-colour texture is used when the folder has no diffuse
    /// file of its own.
    ///
    /// mod.json (all optional): name, price (default 0 = free — these
    /// are Jesse's own mods), topSpeed/accel/turnRate/maxHealth/
    /// cargoCapacity/weaponName/weaponDamage/weaponFireRate, mesh /
    /// diffuse / normal / metallic / roughness / ao / orm filenames,
    /// music filename (2026-12-01: background music played looped
    /// while the mod is equipped — .mp3/.ogg/.wav/.aac/.m4a/.aif/
    /// .aiff inside the mod folder, see AudioManager),
    /// scale, groundOffset, frontZ, colliderCenter, colliderSize,
    /// plus the hardpoints (2026-11-29): primaryMounts /
    /// secondaryMounts / turretMounts (exactly 2) / engineMounts /
    /// exhaustPorts, each an array of {"x","y","z"} in vehicle-root
    /// space (y = 0 at the ground, same as colliderCenter).
    /// Without mod.json the mesh is found by name, textures by
    /// filename token (diffuse/normal/metallic/roughness/ao/orm), and
    /// stats default to Duster-class (30 m/s, 100 HP, 6 cargo).
    /// Scale default: 1 for .obj and .glb (metres), 0.00210585 for
    /// .aem (GoF2 units — the same factor as the built-in DeLorean,
    /// whose source mesh is in GoF2 units).
    ///
    /// Ownership/selection: GameManager.CurrentVehicle is a VehicleId
    /// enum and cannot hold a mod, so selection lives here
    /// (SelectedModId) and is persisted in the save via two extra
    /// SaveData fields (selectedModVehicle, ownedModVehicles — see
    /// GameData.cs; old saves load with both empty, i.e. no mod).
    /// Buying/selecting a mod goes through the same equip path as a
    /// built-in: GameManager.SetCurrentModVehicle rebuilds the player
    /// root via VehicleBuilder.BuildModVehicle.
    /// </summary>
    public static class ModManager
    {
        /// <summary>Scale for GoF2-unit meshes (.aem, DeLorean OBJ).</summary>
        public const float Gof2UnitScale = 0.00210585f;

        public static string ModsRoot
        {
            get { return Application.persistentDataPath + "/Mods"; }
        }

        private static readonly List<ModVehicleDef> mods = new List<ModVehicleDef>();
        private static readonly List<string> ownedModIds = new List<string>();

        /// Enabled mods only (MOD MANAGER disable hides a mod
        /// from hangar/browser lists; AllMods keeps every install).
        public static List<ModVehicleDef> Mods
        {
            get { return mods.FindAll(delegate (ModVehicleDef d) { return IsEnabled(d.Id); }); }
        }
        public static List<ModVehicleDef> AllMods { get { return mods; } }
        private const string DisabledKey = "Groundfire.DisabledMods";
        public static bool IsEnabled(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            string raw = PlayerPrefs.GetString(DisabledKey, "");
            return (";" + raw + ";").IndexOf(";" + id + ";", StringComparison.Ordinal) < 0;
        }
        public static void SetEnabled(string id, bool enabled)
        {
            var set = new List<string>(PlayerPrefs.GetString(DisabledKey, "")
                .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries));
            if (enabled) set.Remove(id); else if (!set.Contains(id)) set.Add(id);
            PlayerPrefs.SetString(DisabledKey, string.Join(";", set.ToArray()));
            PlayerPrefs.Save();
            if (!enabled && SelectedModId == id) SelectedModId = null;
        }
        public static bool DeleteMod(string id, out string message)
        {
            message = null;
            ModVehicleDef def = FindDef(id);
            if (def == null) { message = "Mod not found."; return false; }
            try
            {
                if (!string.IsNullOrEmpty(def.FolderPath) && Directory.Exists(def.FolderPath))
                    Directory.Delete(def.FolderPath, true);
                string zip = Path.Combine(ModsRoot, id + ".zip");
                if (File.Exists(zip)) File.Delete(zip);
                ownedModIds.Remove(id);
                if (SelectedModId == id) SelectedModId = null;
                SetEnabled(id, true);
                Scan();
                message = "Deleted mod " + def.DisplayName + ".";
                return true;
            }
            catch (Exception e) { message = "Delete failed: " + e.Message; return false; }
        }

        /// <summary>Id of the selected mod vehicle, or null/empty.</summary>
        public static string SelectedModId { get; private set; }

        public static List<string> OwnedModIds
        {
            get { return ownedModIds; }
        }

        public static bool HasSelection
        {
            get { return !string.IsNullOrEmpty(SelectedModId) && FindDef(SelectedModId) != null; }
        }

        public static ModVehicleDef SelectedDef
        {
            get { return FindDef(SelectedModId); }
        }

        public static ModVehicleDef FindDef(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }
            for (int i = 0; i < mods.Count; i++)
            {
                if (mods[i].Id == id)
                {
                    return mods[i];
                }
            }
            return null;
        }

        public static bool IsOwned(string id)
        {
            return !string.IsNullOrEmpty(id) && ownedModIds.Contains(id);
        }

        /// <summary>
        /// (Re)scans the Mods folder. Creates it if missing. Keeps the
        /// current selection/ownership when the def still exists;
        /// clears a selection whose folder is gone.
        /// </summary>
        public static void Scan()
        {
            string previousSelection = SelectedModId;
            mods.Clear();
            // 2026-12-03 build #77: the minimum-size floor's mod
            // registry is per-load — a removed mod's entry must
            // not linger, and a re-added mod re-registers when
            // its mesh next loads.
            VehicleScaleStore.ClearModBaseLengths();
            try
            {
                Directory.CreateDirectory(ModsRoot);
                ExtractZips();
                // 2026-11-29 (Jesse): GoF2 packs dropped in the Mods
                // folder are re-converted to Groundfire mods on import
                // — Gof2PackConverter turns each GoF2 pack folder into
                // a "<id>_gf" derived sibling (original untouched);
                // the folder list below then picks the derived mods up.
                Gof2PackConverter.ConvertAll(ModsRoot);
                string[] folders = Directory.GetDirectories(ModsRoot);
                Array.Sort(folders, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < folders.Length; i++)
                {
                    ModVehicleDef def = LoadDef(folders[i]);
                    if (def != null)
                    {
                        mods.Add(def);
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ModManager] Scan failed: " + e.Message);
            }
            // Drop owned ids whose folders vanished.
            for (int i = ownedModIds.Count - 1; i >= 0; i--)
            {
                if (FindDef(ownedModIds[i]) == null)
                {
                    ownedModIds.RemoveAt(i);
                }
            }
            if (!string.IsNullOrEmpty(previousSelection) && FindDef(previousSelection) == null)
            {
                SelectedModId = null;
                Debug.LogWarning("[ModManager] Selected mod '" + previousSelection + "' is gone; selection cleared.");
            }
            MigrateBatjetScalesOnce();
            MigrateMinimumScalesOnce();
        }

        /// <summary>One-time migration (2026-12-03, build #69,
        /// Jesse: "Make all my batjet mods the same scale as the
        /// 1989 Batwing"). Batjet mods now default to 2.30x (see
        /// VehicleScaleStore.DefaultScaleForKey), but a stored
        /// PlayerPrefs scale always wins over the default — so a
        /// Batjet mod Jesse had already scaled would have stayed
        /// at its old size. The first Scan after the update deletes
        /// the stored scale key of every loaded Batjet mod whose
        /// stored value is not already 2.30x, so the new default
        /// applies; the flag makes it run exactly once, so Jesse
        /// can re-scale any Batjet mod afterwards in Model
        /// Settings and it sticks. Fresh Batjet imports need no
        /// migration — they have no stored key and read the 2.30x
        /// default directly. Follow-up the same day (Jesse: "set
        /// the built-in Shadowbot to 2.30x too"): the built-in
        /// THE BATJET SHADOWBOT (VehicleId.BatwingShadowbot) now
        /// defaults to 2.30x as well, and its stored key gets the
        /// same one-time reset below — the mods loop cannot see
        /// it, because it is a roster vehicle, not a loaded mod.
        /// Scan runs at startup and on every mod-list refresh, so
        /// the flag guard keeps repeat calls to one GetInt.</summary>
        private const string BatjetScaleMigrationKey = "Groundfire.BatjetScaleMigrated";

        private static void MigrateBatjetScalesOnce()
        {
            if (PlayerPrefs.GetInt(BatjetScaleMigrationKey, 0) == 1)
            {
                return;
            }
            for (int i = 0; i < mods.Count; i++)
            {
                ModVehicleDef def = mods[i];
                if (def == null || !VehicleScaleStore.IsBatjetMod(def.Id, def.Name))
                {
                    continue;
                }
                string key = VehicleScaleStore.KeyForMod(def.Id);
                if (PlayerPrefs.HasKey(key)
                    && !Mathf.Approximately(PlayerPrefs.GetFloat(key, 1f), VehicleScaleStore.Batwing1989DefaultScale))
                {
                    PlayerPrefs.DeleteKey(key);
                    Debug.Log("[ModManager] Batjet scale migration: reset '" + def.Id + "' to the 2.30x default.");
                }
            }
            // Built-in THE BATJET SHADOWBOT (follow-up to #69,
            // Jesse 2026-12-03): same reset as the mods above. A
            // stored scale for the built-in would otherwise win
            // over its new 2.30x default, and the loop above never
            // sees it — it iterates loaded mods only.
            string shadowbotKey = VehicleScaleStore.KeyFor(VehicleId.BatwingShadowbot);
            if (PlayerPrefs.HasKey(shadowbotKey)
                && !Mathf.Approximately(PlayerPrefs.GetFloat(shadowbotKey, 1f), VehicleScaleStore.Batwing1989DefaultScale))
            {
                PlayerPrefs.DeleteKey(shadowbotKey);
                Debug.Log("[ModManager] Batjet scale migration: reset built-in 'BatwingShadowbot' to the 2.30x default.");
            }
            PlayerPrefs.SetInt(BatjetScaleMigrationKey, 1);
            PlayerPrefs.Save();
        }

        /// <summary>One-time migration (2026-12-03, build #77,
        /// Jesse: "Make all vehicles a minimum scale of this
        /// ship" — the featured Atlas Gold). Built-ins now
        /// default to at least the Atlas Gold size (see
        /// VehicleScaleStore.DefaultScaleFor), but a stored
        /// PlayerPrefs scale always wins over the default — so a
        /// vehicle Jesse had already scaled small would have
        /// stayed small. The first Scan after the update deletes
        /// the stored scale key of every built-in vehicle whose
        /// stored value is below its floor scale, so the new
        /// floored default applies; stored values already at or
        /// above the floor are the player's choice and stay. The
        /// flag makes it run exactly once, so Jesse can re-scale
        /// any vehicle afterwards in Model Settings and it
        /// sticks. Unlike #69 (which reset Batjet keys to exactly
        /// 2.30x even when stored higher), this only ever raises:
        /// a deleted key returns the vehicle to its floored
        /// default, never below it. Mods are NOT migrated here —
        /// their staged length is only known once the mesh
        /// loads, so each mod migrates lazily in LoadModMesh
        /// (MigrateMinimumScaleForMod, per-mod flag). #77 never
        /// shipped before this build, so the flag was never set
        /// on any device.</summary>
        private const string MinimumScaleMigrationKey = "Groundfire.MinimumScaleMigrated";

        private static void MigrateMinimumScalesOnce()
        {
            if (PlayerPrefs.GetInt(MinimumScaleMigrationKey, 0) == 1)
            {
                return;
            }
            foreach (VehicleId id in System.Enum.GetValues(typeof(VehicleId)))
            {
                // Build #402 (Jesse): floor-exempt vehicles
                // (TMNT Turtle Van at half size) keep any
                // stored scale — never raised back.
                if (VehicleScaleStore.IsMinimumScaleExempt(id))
                {
                    continue;
                }
                float floor = VehicleScaleStore.FloorScaleForLength(
                    VehicleScaleStore.BaseLengthFor(id));
                string key = VehicleScaleStore.KeyFor(id);
                if (PlayerPrefs.HasKey(key)
                    && PlayerPrefs.GetFloat(key, 1f) < floor - 0.0001f)
                {
                    PlayerPrefs.DeleteKey(key);
                    Debug.Log("[ModManager] Minimum-scale migration: reset '" + id
                        + "' to its floored default (" + floor.ToString("0.00") + "x).");
                }
            }
            PlayerPrefs.SetInt(MinimumScaleMigrationKey, 1);
            PlayerPrefs.Save();
        }

        /// <summary>Per-mod half of the minimum-size migration
        /// (build #77). Runs from LoadModMesh, the first time a
        /// mod's mesh loads after the update: the mesh bounds are
        /// the first moment the staged length is known, and
        /// LoadModMesh runs before BuildModVehicle reads GetScale,
        /// so the migration lands before the vehicle builds. A
        /// mod with an explicit mod.json scale is exempt (its
        /// scale wins — the stored key is left alone, and the
        /// flag is still set so the check never repeats). The
        /// per-mod flag (not the global one) guards it, because
        /// mods load lazily — one flag per mod id, set on first
        /// mesh load whether or not a key was deleted.</summary>
        private static void MigrateMinimumScaleForMod(ModVehicleDef def, float baseLengthMetres)
        {
            if (def == null || def.HasExplicitScale || baseLengthMetres <= 0f)
            {
                return;
            }
            string flagKey = "Groundfire.MinimumScaleMigrated.mod:" + def.Id;
            if (PlayerPrefs.GetInt(flagKey, 0) == 1)
            {
                return;
            }
            float floor = VehicleScaleStore.FloorScaleForLength(baseLengthMetres);
            string key = VehicleScaleStore.KeyForMod(def.Id);
            if (PlayerPrefs.HasKey(key)
                && PlayerPrefs.GetFloat(key, 1f) < floor - 0.0001f)
            {
                PlayerPrefs.DeleteKey(key);
                Debug.Log("[ModManager] Minimum-scale migration: reset mod '" + def.Id
                    + "' to its floored default (" + floor.ToString("0.00") + "x).");
            }
            PlayerPrefs.SetInt(flagKey, 1);
            PlayerPrefs.Save();
        }

        /// <summary>Selects a mod (or clears with null/empty). Does NOT
        /// respawn the vehicle — the caller does that.</summary>
        public static void SelectMod(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                SelectedModId = null;
                return;
            }
            if (FindDef(id) == null)
            {
                Debug.LogWarning("[ModManager] Cannot select unknown mod '" + id + "'.");
                return;
            }
            SelectedModId = id;
        }

        public static void ClearSelection()
        {
            SelectedModId = null;
        }

        public static void MarkOwned(string id)
        {
            if (string.IsNullOrEmpty(id) || FindDef(id) == null)
            {
                return;
            }
            if (!ownedModIds.Contains(id))
            {
                ownedModIds.Add(id);
            }
        }

        // Build #416 (Jesse): docked location per owned mod
        // vehicle (TownId + 1; absent = not docked).
        private static readonly Dictionary<string, int> dockedTownPlusOne =
            new Dictionary<string, int>();

        public static int DockedTownPlusOne(string id)
        {
            int value;
            return id != null && dockedTownPlusOne.TryGetValue(id, out value)
                ? value : 0;
        }

        public static void SetDockedTownPlusOne(string id, int value)
        {
            if (string.IsNullOrEmpty(id))
            {
                return;
            }
            if (value <= 0)
            {
                dockedTownPlusOne.Remove(id);
            }
            else
            {
                dockedTownPlusOne[id] = value;
            }
        }

        public static List<ModDockedLocation> ExportDockedLocations()
        {
            List<ModDockedLocation> result = new List<ModDockedLocation>();
            foreach (KeyValuePair<string, int> pair in dockedTownPlusOne)
            {
                result.Add(new ModDockedLocation
                {
                    modId = pair.Key,
                    townPlusOne = pair.Value
                });
            }
            return result;
        }

        public static void RestoreDockedLocations(
            List<ModDockedLocation> locations)
        {
            dockedTownPlusOne.Clear();
            if (locations == null)
            {
                return;
            }
            for (int i = 0; i < locations.Count; i++)
            {
                if (locations[i] != null
                    && !string.IsNullOrEmpty(locations[i].modId)
                    && locations[i].townPlusOne > 0)
                {
                    dockedTownPlusOne[locations[i].modId] =
                        locations[i].townPlusOne;
                }
            }
        }

        public static void MarkNotOwned(string id)
        {
            dockedTownPlusOne.Remove(id);
            ownedModIds.Remove(id);
            if (SelectedModId == id)
            {
                SelectedModId = null;
            }
        }

        /// <summary>
        /// Restores selection/ownership from a save. Unknown ids are
        /// dropped silently (mod folder deleted since the save).
        /// Call before SpawnPlayerVehicle so the right root is built.
        /// </summary>
        public static void RestoreFromSave(string selectedMod, List<string> ownedMods)
        {
            ownedModIds.Clear();
            if (ownedMods != null)
            {
                for (int i = 0; i < ownedMods.Count; i++)
                {
                    if (FindDef(ownedMods[i]) != null && !ownedModIds.Contains(ownedMods[i]))
                    {
                        ownedModIds.Add(ownedMods[i]);
                    }
                }
            }
            SelectedModId = null;
            if (!string.IsNullOrEmpty(selectedMod) && FindDef(selectedMod) != null
                && ownedModIds.Contains(selectedMod))
            {
                SelectedModId = selectedMod;
            }
        }

        /// <summary>Loads a mod's mesh from disk. Returns null on failure.</summary>
        public static Mesh LoadModMesh(ModVehicleDef def)
        {
            if (def == null || string.IsNullOrEmpty(def.MeshPath) || !File.Exists(def.MeshPath))
            {
                return null;
            }
            Mesh mesh = null;
            try
            {
                if (def.MeshKind == "aem")
                {
                    mesh = AemImporter.LoadAem(File.ReadAllBytes(def.MeshPath));
                }
                else if (def.MeshKind == "glb")
                {
                    // GLB: metres, no scale baked in (VehicleBuilder
                    // applies def.Scale to the Body transform, like
                    // .aem). The loader also pulls the first
                    // material's base colour out for LoadModMaterial.
                    GlbLoadResult glb = RuntimeGlbLoader.LoadGlb(
                        File.ReadAllBytes(def.MeshPath),
                        Path.GetDirectoryName(def.MeshPath));
                    if (glb != null && glb.Mesh != null)
                    {
                        def.EmbeddedDiffuse = glb.BaseColorTexture;
                        if (glb.HasBaseColorFactor)
                        {
                            def.EmbeddedBaseColor = glb.BaseColorFactor;
                            def.HasEmbeddedBaseColor = true;
                        }
                        mesh = glb.Mesh;
                    }
                }
                else
                {
                    // OBJ: scale/offset are baked into the vertices here.
                    // (AEM meshes keep their own units; VehicleBuilder
                    // applies def.Scale/def.GroundOffset to the Body child
                    // transform instead — see BuildModVehicle.)
                    mesh = RuntimeObjLoader.LoadObj(File.ReadAllText(def.MeshPath),
                        1f, Vector3.zero);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ModManager] Mesh load failed for mod '" + def.Id + "': " + e.Message);
                return null;
            }
            if (mesh != null)
            {
                // 2026-12-03 build #77 (Jesse): minimum-size
                // floor — register the staged base length (mesh
                // z-extent x def.Scale, in metres) so the default
                // scale for this mod reads the floor from now on.
                // LoadModMesh runs before BuildModVehicle reads
                // GetScale, so a mod can never build below the
                // floor; the per-mod migration below runs here too
                // (the mesh is only known at load time, so Scan
                // cannot migrate mods — see
                // MigrateMinimumScaleForMod).
                float baseLengthMetres = mesh.bounds.size.z * def.Scale;
                if (baseLengthMetres > 0.001f)
                {
                    VehicleScaleStore.RegisterModBaseLength(def.Id, baseLengthMetres, def.HasExplicitScale);
                    MigrateMinimumScaleForMod(def, baseLengthMetres);
                }
            }
            return mesh;
        }

        /// <summary>Builds a mod's material from its texture files.
        /// Missing maps fall back to scalars (see RuntimeTextureLoader).
        /// Returns null only when no usable shader exists.</summary>
        public static Material LoadModMaterial(ModVehicleDef def)
        {
            if (def == null)
            {
                return null;
            }
            Texture2D diffuse = RuntimeTextureLoader.LoadTexture(def.DiffusePath);
            if (diffuse == null)
            {
                // GLB mods: the base-colour texture embedded in the
                // .glb itself (set by LoadModMesh) is the fallback.
                diffuse = def.EmbeddedDiffuse;
            }
            Texture2D normal = RuntimeTextureLoader.LoadTexture(def.NormalPath);
            Texture2D metallic = RuntimeTextureLoader.LoadTexture(def.MetallicPath);
            Texture2D roughness = RuntimeTextureLoader.LoadTexture(def.RoughnessPath);
            Texture2D ao = RuntimeTextureLoader.LoadTexture(def.AoPath);
            Texture2D orm = RuntimeTextureLoader.LoadTexture(def.OrmPath);
            Material mat = RuntimeTextureLoader.BuildVehicleMaterial(
                diffuse, normal, metallic, roughness, ao, orm, null);
            if (mat != null && diffuse == null && def.HasEmbeddedBaseColor)
            {
                // GLB with a baseColorFactor but no texture at all:
                // tint the material with the factor instead of white.
                mat.SetColor("_BaseColor", def.EmbeddedBaseColor);
            }
            return mat;
        }

        /// <summary>
        /// Extracts .zip packages dropped in the Mods folder into
        /// folders of the same name (without the extension), so they
        /// load like any mod folder on this same Scan. Rules:
        ///   - A zip whose target folder already exists is SKIPPED
        ///     (never re-extracted over user edits — delete the
        ///     folder to re-extract a newer zip).
        ///   - If every file sits inside one top-level folder, that
        ///     folder is flattened (one level).
        ///   - Entries with "..", absolute paths, __MACOSX or
        ///     .DS_Store are ignored (no path traversal).
        /// A bad zip is skipped with a warning and never breaks Scan.
        /// </summary>
        private static void ExtractZips()
        {
            string[] zips;
            try
            {
                zips = Directory.GetFiles(ModsRoot, "*.zip");
            }
            catch (Exception)
            {
                return;
            }
            Array.Sort(zips, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < zips.Length; i++)
            {
                string zipPath = zips[i];
                string targetFolder = Path.Combine(ModsRoot,
                    Path.GetFileNameWithoutExtension(zipPath));
                if (Directory.Exists(targetFolder))
                {
                    Debug.Log("[ModManager] Zip '" + Path.GetFileName(zipPath)
                        + "' skipped — folder '" + Path.GetFileName(targetFolder)
                        + "' already exists (delete it to re-extract).");
                    continue;
                }
                try
                {
                    ExtractZip(zipPath, targetFolder);
                    Debug.Log("[ModManager] Extracted zip '" + Path.GetFileName(zipPath)
                        + "' to '" + Path.GetFileName(targetFolder) + "'.");
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[ModManager] Zip '" + Path.GetFileName(zipPath)
                        + "' could not be extracted; skipped: " + e.Message);
                    try
                    {
                        if (Directory.Exists(targetFolder))
                        {
                            Directory.Delete(targetFolder, true);
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
            }
        }

        private static void ExtractZip(string zipPath, string targetFolder)
        {
            using (FileStream stream = File.OpenRead(zipPath))
            using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Read))
            {
                // Flatten one level when every entry sits inside a
                // single top-level folder (the usual "zipped folder").
                string commonPrefix = CommonTopFolder(archive);
                Directory.CreateDirectory(targetFolder);
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    string name = entry.FullName.Replace('\\', '/');
                    if (string.IsNullOrEmpty(name) || name.EndsWith("/"))
                    {
                        continue;
                    }
                    if (commonPrefix != null && name.StartsWith(commonPrefix, StringComparison.Ordinal))
                    {
                        name = name.Substring(commonPrefix.Length);
                    }
                    if (string.IsNullOrEmpty(name))
                    {
                        continue;
                    }
                    if (name.IndexOf("..", StringComparison.Ordinal) >= 0
                        || name.StartsWith("/", StringComparison.Ordinal)
                        || name.StartsWith("__MACOSX/", StringComparison.OrdinalIgnoreCase)
                        || name.EndsWith(".DS_Store", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    string dest = Path.Combine(targetFolder, name.Replace('/', Path.DirectorySeparatorChar));
                    string fullDest = Path.GetFullPath(dest);
                    string fullTarget = Path.GetFullPath(targetFolder);
                    if (!fullDest.StartsWith(fullTarget, StringComparison.Ordinal))
                    {
                        continue;
                    }
                    Directory.CreateDirectory(Path.GetDirectoryName(fullDest));
                    using (Stream source = entry.Open())
                    using (FileStream destStream = File.Create(fullDest))
                    {
                        source.CopyTo(destStream);
                    }
                }
            }
        }

        /// <summary>
        /// Returns the single top-level folder name (with trailing
        /// "/") when every entry in the zip lives under it, else null.
        /// </summary>
        private static string CommonTopFolder(ZipArchive archive)
        {
            string prefix = null;
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                string name = entry.FullName.Replace('\\', '/');
                if (string.IsNullOrEmpty(name))
                {
                    continue;
                }
                int slash = name.IndexOf('/');
                if (slash <= 0)
                {
                    return null;
                }
                string top = name.Substring(0, slash + 1);
                if (prefix == null)
                {
                    prefix = top;
                }
                else if (prefix != top)
                {
                    return null;
                }
            }
            return prefix;
        }

        private static ModVehicleDef LoadDef(string folder)
        {
            string id = Path.GetFileName(folder);
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }
            ModJson json = null;
            string jsonPath = Path.Combine(folder, "mod.json");
            if (File.Exists(jsonPath))
            {
                try
                {
                    json = JsonUtility.FromJson<ModJson>(File.ReadAllText(jsonPath));
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[ModManager] mod.json unreadable in '" + id + "': " + e.Message);
                }
            }

            string meshPath = null;
            string meshKind = null;
            if (json != null && !string.IsNullOrEmpty(json.mesh))
            {
                string candidate = Path.Combine(folder, json.mesh);
                if (File.Exists(candidate))
                {
                    meshPath = candidate;
                    meshKind = MeshKindFor(candidate);
                }
            }
            if (meshPath == null)
            {
                meshPath = FirstFile(folder, "*.obj");
                meshKind = "obj";
            }
            if (meshPath == null)
            {
                meshPath = FirstFile(folder, "*.aem");
                meshKind = "aem";
            }
            if (meshPath == null)
            {
                meshPath = FirstFile(folder, "*.glb");
                meshKind = "glb";
            }
            if (meshPath == null || meshKind == null)
            {
                Debug.LogWarning("[ModManager] Mod folder '" + id + "' has no .obj, .aem or .glb mesh; skipped.");
                return null;
            }

            ModVehicleDef def = new ModVehicleDef();
            def.Id = id;
            def.Name = json != null && !string.IsNullOrEmpty(json.name) ? json.name : id;
            def.Author = json != null ? json.author : null;
            def.Format = json != null && !string.IsNullOrEmpty(json.format) ? json.format
                : (File.Exists(Path.Combine(folder, "ships.json")) ? "Galaxy on Fire 2 pack" : "Groundfire mod");
            def.FolderPath = folder;
            // 2026-11-29 (Jesse): "Any imported mods should be free."
            // Price is forced to 0 whatever mod.json says, so no mod
            // can ever charge — ModBrowserUI already shows "GET (FREE)"
            // and "Free" at price 0, so no UI change was needed.
            def.Price = 0;
            def.TopSpeed = json != null && json.topSpeed > 0f ? json.topSpeed : 30f;
            def.Accel = json != null && json.accel > 0f ? json.accel : 16f;
            def.TurnRate = json != null && json.turnRate > 0f ? json.turnRate : 1.2f;
            def.MaxHealth = json != null && json.maxHealth > 0f ? json.maxHealth : 100f;
            // Build #416 (Jesse): varied cargo — the mod.json
            // value wins; absent/0 gets a judgment hold.
            def.CargoCapacity = json != null && json.cargoCapacity > 0
                ? json.cargoCapacity : 60;
            def.PrimarySlots = json != null ? json.primarySlots : 0;
            def.SecondarySlots = json != null ? json.secondarySlots : 0;
            def.TurretSlots = json != null ? json.turretSlots : -1;
            def.EquipmentSlots = json != null ? json.equipmentSlots : 0;
            def.WeaponName = json != null && !string.IsNullOrEmpty(json.weaponName) ? json.weaponName : "Light MG";
            def.WeaponDamage = json != null && json.weaponDamage > 0f ? json.weaponDamage : 8f;
            def.WeaponFireRate = json != null && json.weaponFireRate > 0f ? json.weaponFireRate : 8f;
            def.MeshPath = meshPath;
            def.MeshKind = meshKind;
            def.DiffusePath = ResolveTexture(folder, json, json != null ? json.diffuse : null, "diffuse");
            def.NormalPath = ResolveTexture(folder, json, json != null ? json.normal : null, "normal");
            def.MetallicPath = ResolveTexture(folder, json, json != null ? json.metallic : null, "metallic");
            def.RoughnessPath = ResolveTexture(folder, json, json != null ? json.roughness : null, "roughness");
            def.AoPath = ResolveTexture(folder, json, json != null ? json.ao : null, "ao");
            def.OrmPath = ResolveTexture(folder, json, json != null ? json.orm : null, "orm");
            def.MusicPath = ResolveMusic(folder, json != null ? json.music : null);
            def.Scale = json != null && json.scale > 0f ? json.scale
                : (meshKind == "aem" ? Gof2UnitScale : 1f);
            // 2026-12-03 build #77 (Jesse): an explicit mod.json
            // scale exempts the mod from the minimum-size floor.
            def.HasExplicitScale = json != null && json.scale > 0f;
            def.GroundOffset = json != null ? json.groundOffset : 0f;
            def.FrontZ = json != null && json.frontZ > 0f ? json.frontZ : 2.1f;
            def.ColliderCenter = json != null ? json.colliderCenter : Vector3.zero;
            def.ColliderSize = json != null ? json.colliderSize : Vector3.zero;
            if (def.ColliderSize.sqrMagnitude <= 0f)
            {
                // Same fallback as VehicleBuilder.BuildModVehicle:
                // the turret pad below needs a real collider to
                // derive roof mounts from, so apply it here too.
                def.ColliderCenter = new Vector3(0f, 0.65f, 0f);
                def.ColliderSize = new Vector3(1.9f, 1.3f, 4.3f);
            }
            // 2026-11-29 hardpoints: parsed verbatim when present
            // (JsonUtility maps {"x","y","z"} objects onto Vector3
            // array elements); null when the mod has none, and
            // Hardpoints.ForMod derives defaults at build time.
            // Turret mounts are padded to exactly 2 here so every
            // consumer can rely on the count (see HardpointSet).
            // 2026-12-03 build #58 (Jesse): a mod that already has
            // hardpoints defaults to THOSE — the arrays below are
            // the mod's own mounts, kept verbatim. Each group is
            // sanitised first (SanitizeModMounts drops non-finite /
            // out-of-range / excess entries and logs them; a group
            // with nothing usable comes back null, so ForMod derives
            // the computed default for that group only). Turrets are
            // sanitised BEFORE padding, so a malformed second turret
            // can never occupy slot 2 — the good one is mirrored
            // instead. Groups the mod leaves empty keep the computed
            // defaults; already-imported mods are untouched (their
            // stored PlayerPrefs overrides still win in
            // VehicleHardpointStore.GetEffective).
            def.PrimaryMounts = json != null
                ? HardpointSet.SanitizeModMounts(json.primaryMounts, id, "primaryMounts")
                : null;
            def.SecondaryMounts = json != null
                ? HardpointSet.SanitizeModMounts(json.secondaryMounts, id, "secondaryMounts")
                : null;
            def.TurretMounts = json != null
                ? HardpointSet.PadTurretMounts(
                    HardpointSet.SanitizeModMounts(json.turretMounts, id, "turretMounts"),
                    def.ColliderCenter, def.ColliderSize)
                : null;
            def.EngineMounts = json != null
                ? HardpointSet.SanitizeModMounts(json.engineMounts, id, "engineMounts")
                : null;
            def.ExhaustPorts = json != null
                ? HardpointSet.SanitizeModMounts(json.exhaustPorts, id, "exhaustPorts")
                : null;
            // 2026-12-01 exhaust: parsed verbatim when present.
            // exhaustLength / exhaustRadius of 0 mean "not set"
            // (the default length / derived radius apply);
            // a missing colour means the default yellow.
            def.HasExhaust = json != null && (!string.IsNullOrEmpty(json.exhaustColor)
                || json.exhaustLength > 0f || json.exhaustRadius > 0f);
            def.ExhaustColor = json != null ? json.exhaustColor : null;
            def.ExhaustShape = json != null ? json.exhaustShape : 0;
            def.ExhaustLength = json != null ? json.exhaustLength : 0f;
            def.ExhaustRadius = json != null ? json.exhaustRadius : 0f;
            return def;
        }

        private static string MeshKindFor(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".aem")
            {
                return "aem";
            }
            if (ext == ".obj")
            {
                return "obj";
            }
            if (ext == ".glb")
            {
                return "glb";
            }
            return null;
        }

        private static string FirstFile(string folder, string pattern)
        {
            try
            {
                string[] files = Directory.GetFiles(folder, pattern);
                if (files.Length == 0)
                {
                    return null;
                }
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                return files[0];
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// The Unity AudioType for a mod music file, from its
        /// extension, or AudioType.UNKNOWN when the extension is
        /// not a supported music format. Supported: .mp3 (MPEG),
        /// .ogg/.oga (OGGVORBIS), .wav (WAV), .aac/.m4a (ACC),
        /// .aif/.aiff (AIFF). FLAC and tracker modules (.mod/.xm/
        /// .it/.s3m) are NOT supported at runtime — there is no
        /// AudioType for them, so DownloadHandlerAudioClip has no
        /// decoder to use. AudioManager's mod-music loader calls
        /// this — it is the single list, keep both in step.
        /// </summary>
        public static AudioType AudioTypeForMusicFile(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".mp3")
            {
                return AudioType.MPEG;
            }
            if (ext == ".ogg" || ext == ".oga")
            {
                return AudioType.OGGVORBIS;
            }
            if (ext == ".wav")
            {
                return AudioType.WAV;
            }
            if (ext == ".aac" || ext == ".m4a")
            {
                return AudioType.ACC;
            }
            if (ext == ".aif" || ext == ".aiff")
            {
                return AudioType.AIFF;
            }
            return AudioType.UNKNOWN;
        }

        /// <summary>
        /// Resolves mod.json "music" to a full path, or null. The
        /// named file must exist inside the mod folder and have a
        /// supported audio extension (see AudioTypeForMusicFile);
        /// a missing file, an unsupported extension, or a ".."
        /// path is one quiet warning and the mod simply has no
        /// music — never an error, never log spam on rescan.
        /// </summary>
        private static string ResolveMusic(string folder, string jsonField)
        {
            if (string.IsNullOrEmpty(jsonField))
            {
                return null;
            }
            if (jsonField.IndexOf("..", StringComparison.Ordinal) >= 0)
            {
                Debug.LogWarning("[ModManager] music '" + jsonField + "' escapes the mod folder; ignored.");
                return null;
            }
            if (AudioTypeForMusicFile(jsonField) == AudioType.UNKNOWN)
            {
                Debug.LogWarning("[ModManager] music '" + jsonField + "' has an unsupported audio extension; ignored.");
                return null;
            }
            string candidate = Path.Combine(folder, jsonField);
            if (!File.Exists(candidate))
            {
                Debug.LogWarning("[ModManager] music file '" + jsonField + "' not found in the mod folder; ignored.");
                return null;
            }
            return candidate;
        }

        private static string ResolveTexture(string folder, ModJson json, string jsonField, string token)
        {
            if (!string.IsNullOrEmpty(jsonField))
            {
                string candidate = Path.Combine(folder, jsonField);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
            return FindTextureFile(folder, token);
        }

        /// <summary>
        /// Finds a texture by whole filename token (split on _ - .):
        /// "diffuse", "normal", "metallic", "roughness", "ao", "orm".
        /// Whole-token matching matters: "normal_specular" contains
        /// "orm" as a substring, so substring matching would mistake
        /// the normal map for the ORM map. Extensions: .png, .jpg,
        /// .jpeg, .aei.
        /// </summary>
        private static string FindTextureFile(string folder, string token)
        {
            string[] exts = new string[] { ".png", ".jpg", ".jpeg", ".aei" };
            try
            {
                string[] files = Directory.GetFiles(folder);
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                foreach (string file in files)
                {
                    string ext = Path.GetExtension(file).ToLowerInvariant();
                    bool extOk = false;
                    foreach (string e in exts)
                    {
                        if (ext == e)
                        {
                            extOk = true;
                            break;
                        }
                    }
                    if (!extOk)
                    {
                        continue;
                    }
                    string stem = Path.GetFileNameWithoutExtension(file).ToLowerInvariant();
                    string[] tokens = stem.Split(new char[] { '_', '-', '.' });
                    foreach (string t in tokens)
                    {
                        if (t == token)
                        {
                            return file;
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
            return null;
        }
    }
}
