using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// In-game auto-conversion of Galaxy on Fire 2 ship-mod packs
    /// (original GoF2 packs AND Remake packs — both share the same
    /// layout: mod.json + ships.json + models/*.glb + textures/* +
    /// icons/*) into Groundfire mods, at Scan/RESCAN time
    /// (2026-11-29, Jesse: "Have the game reconvert imported galaxy
    /// on fire mods on import").
    ///
    /// A GoF2 pack scores 0 mods from LoadDef as-is: its mod.json has
    /// no Groundfire "mesh" field and its GLBs sit in models/, while
    /// LoadDef only looks for a top-level .obj/.aem/.glb. So when
    /// Scan finds a folder that looks like a GoF2 pack, this converts
    /// it into a derived sibling folder "&lt;id&gt;_gf" — a flat
    /// Groundfire mod (GLB + textures at top level + a generated
    /// Groundfire mod.json) — and LoadDef then picks the derived
    /// folder up. The original pack folder is NEVER written to.
    ///
    /// Idempotency: the derived folder carries gof2_conversion.json
    /// with a fingerprint of the source files (ships.json, mod.json,
    /// GLB, textures — name + size + last-write time). Re-scanning
    /// skips a derived folder whose fingerprint still matches, and
    /// deletes + re-converts one whose source changed. A "&lt;id&gt;_gf"
    /// folder with no marker is left alone (never clobbered).
    ///
    /// Math mirrors the offline GoF2 Mod Converter v1 and the proven
    /// Batwing conversion: scale = 6 m / longest raw span,
    /// groundOffset = lowest point rounded UP to the next 0.01,
    /// frontZ = half the scaled length, collider from scaled bounds.
    /// Stats are Batmobile-class defaults; imported mods are FREE
    /// (Jesse 2026-11-29 — price is always 0).
    ///
    /// Orientation: RuntimeGlbLoader negates Z, so a -Z-nose glTF
    /// model lands nose-forward in Unity and a +Z-nose model drives
    /// backwards. The nose is checked from ships.json PRIMARY weapon
    /// mounts (slotType 0 — primary guns fire forward, so their mean
    /// Z is the nose; 2026-11-29 Batwing lesson: position_engine
    /// mounts are weapon hardpoints, NOT engine exhausts, and the old
    /// all-mounts mean mixed forward guns with rear engine mounts and
    /// called the Forever Batwing's nose -Z when it is +Z). A +Z nose
    /// is recorded as a warning in the derived folder's note file —
    /// the GLB is NOT rewritten here (use the offline converter's
    /// flip option for that).
    ///
    /// Limits (v1): node transforms are ignored when computing GLB
    /// bounds (both known pack families use identity/single nodes);
    /// only the first ship whose model file exists is converted.
    /// </summary>
    public static class Gof2PackConverter
    {
        public const string DerivedSuffix = "_gf";
        private const string MarkerFileName = "gof2_conversion.json";
        private const string NoteFileName = "GOF2_CONVERSION.txt";
        private const float TargetLength = 6.0f;

        // Batmobile-class defaults (same as the offline converter).
        private const float DefaultTopSpeed = 50f;
        private const float DefaultAccel = 30f;
        private const float DefaultTurnRate = 1.7f;
        private const float DefaultMaxHealth = 250f;
        // Build #416: fallback only — ships.json cargo/slots are
        // carried into mod.json when the pack provides them.
        private const int DefaultCargoCapacity = 60;
        private const string DefaultWeaponName = "Heavy MG";
        private const float DefaultWeaponDamage = 14f;
        private const float DefaultWeaponFireRate = 6f;

        /// <summary>Converts every GoF2 pack folder under modsRoot
        /// that needs it. One bad pack never breaks the scan.</summary>
        public static void ConvertAll(string modsRoot)
        {
            string[] folders;
            try
            {
                folders = Directory.GetDirectories(modsRoot);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Gof2PackConverter] Cannot list Mods folder: " + e.Message);
                return;
            }
            Array.Sort(folders, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < folders.Length; i++)
            {
                try
                {
                    ConvertIfNeeded(folders[i]);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[Gof2PackConverter] Pack '" + Path.GetFileName(folders[i])
                        + "' could not be converted: " + e.Message);
                }
            }
        }

        private static void ConvertIfNeeded(string sourceFolder)
        {
            if (!IsGof2Pack(sourceFolder) || HasGroundfireMesh(sourceFolder))
            {
                return;
            }
            string derivedFolder = sourceFolder + DerivedSuffix;
            if (Directory.Exists(derivedFolder))
            {
                string markerPath = Path.Combine(derivedFolder, MarkerFileName);
                if (!File.Exists(markerPath))
                {
                    // Not ours — never clobber a user folder.
                    Debug.LogWarning("[Gof2PackConverter] Derived folder '" + Path.GetFileName(derivedFolder)
                        + "' exists without a conversion marker; skipping (delete it to re-convert).");
                    return;
                }
                string fingerprint = BuildFingerprint(sourceFolder);
                if (fingerprint == null)
                {
                    return;
                }
                ConversionMarker marker = null;
                try
                {
                    marker = JsonUtility.FromJson<ConversionMarker>(File.ReadAllText(markerPath));
                }
                catch (Exception)
                {
                }
                if (marker != null && marker.fingerprint == fingerprint)
                {
                    return; // Up to date — idempotent re-scan.
                }
                // Source changed: wipe and re-convert.
                try
                {
                    Directory.Delete(derivedFolder, true);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[Gof2PackConverter] Cannot delete stale derived folder '"
                        + Path.GetFileName(derivedFolder) + "': " + e.Message);
                    return;
                }
            }
            ConvertOne(sourceFolder, derivedFolder);
        }

        /// <summary>A GoF2 pack (original or Remake) always carries
        /// ships.json; Groundfire mods never do.</summary>
        private static bool IsGof2Pack(string folder)
        {
            return File.Exists(Path.Combine(folder, "ships.json"));
        }

        /// <summary>True when LoadDef would already find this folder
        /// as a Groundfire mod (a mod.json mesh field pointing at a
        /// real file, or a top-level mesh) — then no conversion.</summary>
        private static bool HasGroundfireMesh(string folder)
        {
            string jsonPath = Path.Combine(folder, "mod.json");
            if (File.Exists(jsonPath))
            {
                try
                {
                    ModJson json = JsonUtility.FromJson<ModJson>(File.ReadAllText(jsonPath));
                    if (json != null && !string.IsNullOrEmpty(json.mesh)
                        && File.Exists(Path.Combine(folder, json.mesh)))
                    {
                        return true;
                    }
                }
                catch (Exception)
                {
                }
            }
            string[] patterns = new string[] { "*.obj", "*.aem", "*.glb" };
            for (int i = 0; i < patterns.Length; i++)
            {
                try
                {
                    if (Directory.GetFiles(folder, patterns[i]).Length > 0)
                    {
                        return true;
                    }
                }
                catch (Exception)
                {
                }
            }
            return false;
        }

        private static void ConvertOne(string sourceFolder, string derivedFolder)
        {
            ShipsWrapper ships = ReadShipsJson(Path.Combine(sourceFolder, "ships.json"));
            if (ships == null || ships.ships == null || ships.ships.Length == 0)
            {
                Debug.LogWarning("[Gof2PackConverter] '" + Path.GetFileName(sourceFolder)
                    + "' has no readable ships in ships.json; skipped.");
                return;
            }
            ShipEntry ship = null;
            string glbPath = null;
            for (int i = 0; i < ships.ships.Length; i++)
            {
                ShipEntry candidate = ships.ships[i];
                if (candidate == null || string.IsNullOrEmpty(candidate.model))
                {
                    continue;
                }
                string path = Path.Combine(sourceFolder, candidate.model);
                if (File.Exists(path))
                {
                    ship = candidate;
                    glbPath = path;
                    break;
                }
            }
            if (ship == null)
            {
                Debug.LogWarning("[Gof2PackConverter] '" + Path.GetFileName(sourceFolder)
                    + "': no ship model file found; skipped.");
                return;
            }
            Vector3 min;
            Vector3 max;
            if (!TryReadGlbBounds(glbPath, out min, out max))
            {
                Debug.LogWarning("[Gof2PackConverter] '" + Path.GetFileName(sourceFolder)
                    + "': could not read GLB bounds from '" + Path.GetFileName(glbPath) + "'; skipped.");
                return;
            }

            float lenX = max.x - min.x;
            float lenY = max.y - min.y;
            float lenZ = max.z - min.z;
            // Scale on the LENGTH axis (Z, nose-to-tail — the GoF2
            // convention: modelLength, mounts along Z), NOT the longest
            // span: some craft are wider than they are long (the 1989
            // Remake Batwing: X 99.72 > Z 87.46), and scaling on width
            // would leave the craft short of the 6 m target length.
            float lengthSpan = lenZ > 0f ? lenZ : Mathf.Max(lenX, Mathf.Max(lenY, lenZ));
            if (lengthSpan <= 0f)
            {
                Debug.LogWarning("[Gof2PackConverter] '" + Path.GetFileName(sourceFolder)
                    + "': GLB has zero size; skipped.");
                return;
            }
            float scale = TargetLength / lengthSpan;
            // Lowest point rounded UP to the next 0.01 (Batwing:
            // 0.5922 -> 0.6; Remake Batwing: 0.9161 -> 0.92).
            float groundOffset = Mathf.Ceil(-min.y * scale * 100f) / 100f;
            float frontZ = Round4(lenZ * scale * 0.5f);

            string diffuseSrc = ResolveMaterialTexture(sourceFolder, ship, true);
            string normalSrc = ResolveMaterialTexture(sourceFolder, ship, false);
            string glbName = Path.GetFileName(glbPath);

            Directory.CreateDirectory(derivedFolder);
            File.Copy(glbPath, Path.Combine(derivedFolder, glbName), true);
            string diffuseName = CopyTexture(diffuseSrc, derivedFolder);
            string normalName = CopyTexture(normalSrc, derivedFolder);

            ModJson json = new ModJson();
            json.name = !string.IsNullOrEmpty(ship.name) ? ship.name : Path.GetFileName(sourceFolder);
            json.price = 0; // Imported mods are free (Jesse 2026-11-29).
            json.topSpeed = DefaultTopSpeed;
            json.accel = DefaultAccel;
            json.turnRate = DefaultTurnRate;
            json.maxHealth = DefaultMaxHealth;
            json.cargoCapacity = ship.cargo > 0
                ? ship.cargo : DefaultCargoCapacity;
            if (ship.slots != null)
            {
                json.primarySlots = ship.slots.primary;
                json.secondarySlots = ship.slots.secondary;
                json.turretSlots = ship.slots.turret;
                json.equipmentSlots = ship.slots.equipment;
            }
            json.weaponName = DefaultWeaponName;
            json.weaponDamage = DefaultWeaponDamage;
            json.weaponFireRate = DefaultWeaponFireRate;
            json.mesh = glbName;
            json.diffuse = diffuseName;
            json.normal = normalName;
            json.scale = Round4(scale);
            json.groundOffset = groundOffset;
            json.frontZ = frontZ;
            json.colliderCenter = new Vector3(0f, groundOffset, 0f);
            json.colliderSize = new Vector3(Round4(lenX * scale), Round4(lenY * scale), Round4(lenZ * scale));
            // 2026-11-29 hardpoints (CORRECTED 2026-12-03, build
            // #80 — Jesse: base the hardpoints off how he made
            // them in Galaxy on Fire Remake): ships.json
            // position_engine mounts are carried into the generated
            // mod.json, by slotType (0 = primary, 1 = secondary,
            // 2 = turret, 3 = engine — the PROVEN Remake mapping:
            // the Remake-to-Original v2 converter and the slot
            // counts in both sample packs prove slotType 2 is the
            // turret and slotType 3 the engine; slots.turret in
            // ships.json equals the slotType 2 count in all 11
            // packs, and the Forever Batwing's single slotType 3
            // mount carries turretAngles [1,1,1] — the engine
            // intensity). The pre-#80 code had 2 and 3 SWAPPED
            // (turretMounts <- slotType 3, engineMounts <-
            // slotType 2), so every converted mod fired its
            // turrets from the engine positions and vice versa,
            // and PadTurretMounts truncated the engine bank to 2
            // (the 1989 Batwing lost 6 of its 8 engines). GoF2
            // mount units are 20:1 to GLB units on the length
            // axis (modelLength 1994.44 = the 99.72-unit Z span),
            // so Unity metres = gof2 * (lenZ / modelLength) *
            // scale; Z is negated (RuntimeGlbLoader negates Z, so a
            // mount must land where the mesh lands AS LOADED); Y is
            // centred-origin like the GLB (mount y + groundOffset).
            // The old "proof" for the swap read the Forever
            // Batwing's single ENGINE mount (0,-32,-312) with the
            // negated-Z mapping to Unity (0, 0.50, +0.94) and
            // called it a turret on the dorsal surface; with the
            // flipped mapping that mount lands at (0, 0.50,
            // -0.94) — at the REAR, where engines belong. A
            // top-origin reading would put it at y 1.10 — 0.5 m
            // floating above the hull — so centre-origin is right.
            // Turret mounts are padded to exactly 2 (the second
            // mirrors the first, or sits 1 m behind it on the
            // centreline). exhaustPorts are left EMPTY here:
            // ships.json has no underside-exhaust data (slotType-3
            // "engine" mounts are hardpoints, NOT exhausts), and
            // the game derives the fly jets from the mesh's own
            // underside instead (Hardpoints.DeriveExhaustFromMesh).
            // A source with no usable mounts writes empty arrays
            // and the game defaults apply.
            json.primaryMounts = MapMounts(ship, 0, lenZ, ship.modelLength, scale, groundOffset);
            json.secondaryMounts = MapMounts(ship, 1, lenZ, ship.modelLength, scale, groundOffset);
            json.turretMounts = HardpointSet.PadTurretMounts(
                MapMounts(ship, 2, lenZ, ship.modelLength, scale, groundOffset),
                json.colliderCenter, json.colliderSize);
            json.engineMounts = MapMounts(ship, 3, lenZ, ship.modelLength, scale, groundOffset);
            json.exhaustPorts = new Vector3[0];
            File.WriteAllText(Path.Combine(derivedFolder, "mod.json"),
                JsonUtility.ToJson(json, true));

            string noseNote = NoseNote(ship);
            File.WriteAllText(Path.Combine(derivedFolder, NoteFileName),
                "Converted automatically from the Galaxy on Fire 2 pack '"
                + Path.GetFileName(sourceFolder) + "' (ship '" + json.name + "').\n"
                + "Source GLB: " + ship.model + " (raw bounds " + lenX.ToString("F2") + " x "
                + lenY.ToString("F2") + " x " + lenZ.ToString("F2") + ").\n"
                + "Scale " + json.scale + " -> " + (lenZ * scale).ToString("F3")
                + " m long; groundOffset " + groundOffset + "; frontZ " + frontZ + ".\n"
                + "Hardpoints carried from ships.json: "
                + (json.primaryMounts != null ? json.primaryMounts.Length : 0) + " primary, "
                + (json.secondaryMounts != null ? json.secondaryMounts.Length : 0) + " secondary, "
                + (json.turretMounts != null ? json.turretMounts.Length : 0) + " turret, "
                + (json.engineMounts != null ? json.engineMounts.Length : 0) + " engine mounts; "
                + "exhaustPorts left empty (no exhaust data in ships.json — the game derives the "
                + "fly jets from the mesh's own underside).\n"
                + noseNote + "\n"
                + "This folder is generated: edit the SOURCE pack to change it, then RESCAN.\n"
                + "Delete this folder to force a fresh conversion.");

            string fingerprint = BuildFingerprint(sourceFolder);
            ConversionMarker marker = new ConversionMarker();
            marker.sourceFolder = Path.GetFileName(sourceFolder);
            marker.fingerprint = fingerprint;
            File.WriteAllText(Path.Combine(derivedFolder, MarkerFileName),
                JsonUtility.ToJson(marker, true));

            Debug.Log("[Gof2PackConverter] Converted GoF2 pack '" + Path.GetFileName(sourceFolder)
                + "' -> '" + Path.GetFileName(derivedFolder) + "' (scale " + json.scale
                + ", " + noseNote.Trim() + ")");
        }

        private static string CopyTexture(string sourcePath, string derivedFolder)
        {
            if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
            {
                return null;
            }
            string name = Path.GetFileName(sourcePath);
            File.Copy(sourcePath, Path.Combine(derivedFolder, name), true);
            return name;
        }

        private static string ResolveMaterialTexture(string sourceFolder, ShipEntry ship, bool diffuse)
        {
            if (ship.materials == null || ship.materials.Length == 0)
            {
                return null;
            }
            string relative = diffuse ? ship.materials[0].diffuse : ship.materials[0].normal;
            if (string.IsNullOrEmpty(relative))
            {
                return null;
            }
            string path = Path.Combine(sourceFolder, relative);
            return File.Exists(path) ? path : null;
        }

        /// <summary>
        /// Maps one slotType's ships.json position_engine mounts
        /// into Unity root-space hardpoints (see the call site in
        /// ConvertOne for the unit proof). Mounts without a usable
        /// position are skipped; a slotType with no mounts yields
        /// an empty array (never null) so the game defaults apply.
        /// </summary>
        private static Vector3[] MapMounts(ShipEntry ship, int slotType,
            float lenZ, float modelLength, float scale, float groundOffset)
        {
            System.Collections.Generic.List<Vector3> mounts =
                new System.Collections.Generic.List<Vector3>();
            if (ship.mounts == null || ship.mounts.Length == 0)
            {
                return mounts.ToArray();
            }
            // GoF2 units -> GLB units on the length axis: the
            // model's length in GoF2 units is modelLength (the
            // GLB's Z span in its own units is lenZ). Missing
            // modelLength falls back to the Batwing's 20:1 ratio.
            float gltfPerGof2 = modelLength > 0f ? lenZ / modelLength : 0.05f;
            float factor = gltfPerGof2 * scale;
            for (int i = 0; i < ship.mounts.Length; i++)
            {
                ShipMount mount = ship.mounts[i];
                if (mount == null || mount.slotType != slotType)
                {
                    continue;
                }
                float[] pos = mount.position_engine;
                if (pos == null || pos.Length < 3)
                {
                    continue;
                }
                mounts.Add(new Vector3(
                    Round4(pos[0] * factor),
                    Round4(pos[1] * factor + groundOffset),
                    Round4(-pos[2] * factor)));
            }
            return mounts.ToArray();
        }

        /// <summary>ships.json position_engine mounts are WEAPON
        /// hardpoints, not engine exhausts (the name is the engine's
        /// coordinate space, not the engines). Primary guns (slotType
        /// 0) fire FORWARD, so the PRIMARY mounts' mean Z is the nose:
        /// mean +Z means a +Z nose, which RuntimeGlbLoader's mirror-Z
        /// lands nose-backwards. The old all-mounts mean mixed forward
        /// guns with rear engine mounts (slotType 3) and flipped sign
        /// between ships — it called the Forever Batwing's nose -Z
        /// (6 primaries at mean +761) when it is +Z, and the ship flew
        /// backwards in-game (2026-11-29). No primary mounts: unknown
        /// (a mixed mean proves nothing, so none is reported).</summary>
        private static string NoseNote(ShipEntry ship)
        {
            if (ship.mounts == null || ship.mounts.Length == 0)
            {
                return "WARNING: nose direction unknown (no mounts in ships.json) — check in-game that it drives nose-first.";
            }
            float sumZ = 0f;
            int count = 0;
            for (int i = 0; i < ship.mounts.Length; i++)
            {
                // slotType 0 = primary weapon mounts only. GoF2 packs
                // always carry slotType on mounts; a mount without one
                // deserializes as 0 and would be counted as primary.
                if (ship.mounts[i] == null || ship.mounts[i].slotType != 0)
                {
                    continue;
                }
                float[] pos = ship.mounts[i].position_engine;
                if (pos != null && pos.Length >= 3)
                {
                    sumZ += pos[2];
                    count++;
                }
            }
            if (count == 0)
            {
                return "WARNING: nose direction unknown (no primary weapon mounts in ships.json) — check in-game that it drives nose-first.";
            }
            if (sumZ / count > 0f)
            {
                return "WARNING: nose looks +Z (primary weapon mounts at +Z) — this model will likely drive BACKWARDS. Use the offline GoF2 Mod Converter's flip option to fix it.";
            }
            return "Nose: -Z (primary weapon mounts at -Z) — lands nose-forward.";
        }

        private static ShipsWrapper ReadShipsJson(string path)
        {
            try
            {
                string text = File.ReadAllText(path);
                // ships.json is a top-level array; JsonUtility needs an
                // object, so wrap it.
                return JsonUtility.FromJson<ShipsWrapper>("{\"ships\":" + text + "}");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Gof2PackConverter] ships.json unreadable: " + e.Message);
                return null;
            }
        }

        /// <summary>Reads the union of all POSITION accessor min/max
        /// bounds from a GLB's JSON chunk. Node transforms are ignored
        /// (v1 — known packs use identity/single nodes).</summary>
        private static bool TryReadGlbBounds(string glbPath, out Vector3 min, out Vector3 max)
        {
            min = Vector3.zero;
            max = Vector3.zero;
            byte[] bytes;
            try
            {
                bytes = File.ReadAllBytes(glbPath);
            }
            catch (Exception)
            {
                return false;
            }
            if (bytes.Length < 20 || BitConverter.ToUInt32(bytes, 0) != 0x46546C67)
            {
                return false; // Not a GLB ("glTF" magic).
            }
            uint jsonLength = BitConverter.ToUInt32(bytes, 12);
            if (20 + jsonLength > bytes.Length)
            {
                return false;
            }
            string jsonText = Encoding.UTF8.GetString(bytes, 20, (int)jsonLength);
            GltfDoc doc;
            try
            {
                doc = JsonUtility.FromJson<GltfDoc>(jsonText);
            }
            catch (Exception)
            {
                return false;
            }
            if (doc == null || doc.accessors == null || doc.meshes == null)
            {
                return false;
            }
            bool found = false;
            for (int m = 0; m < doc.meshes.Length; m++)
            {
                if (doc.meshes[m] == null || doc.meshes[m].primitives == null)
                {
                    continue;
                }
                for (int p = 0; p < doc.meshes[m].primitives.Length; p++)
                {
                    GltfPrimitive prim = doc.meshes[m].primitives[p];
                    if (prim == null || prim.attributes == null)
                    {
                        continue;
                    }
                    int posIndex = prim.attributes.POSITION;
                    if (posIndex < 0 || posIndex >= doc.accessors.Length)
                    {
                        continue;
                    }
                    GltfAccessor acc = doc.accessors[posIndex];
                    if (acc == null || acc.min == null || acc.max == null
                        || acc.min.Length < 3 || acc.max.Length < 3)
                    {
                        continue;
                    }
                    Vector3 accMin = new Vector3(acc.min[0], acc.min[1], acc.min[2]);
                    Vector3 accMax = new Vector3(acc.max[0], acc.max[1], acc.max[2]);
                    if (!found)
                    {
                        min = accMin;
                        max = accMax;
                        found = true;
                    }
                    else
                    {
                        min = Vector3.Min(min, accMin);
                        max = Vector3.Max(max, accMax);
                    }
                }
            }
            return found;
        }

        /// <summary>Fingerprint of the source files that feed a
        /// conversion; any change forces a re-conversion on rescan.</summary>
        private static string BuildFingerprint(string sourceFolder)
        {
            StringBuilder sb = new StringBuilder();
            ShipsWrapper ships = ReadShipsJson(Path.Combine(sourceFolder, "ships.json"));
            string[] paths = new string[]
            {
                Path.Combine(sourceFolder, "ships.json"),
                Path.Combine(sourceFolder, "mod.json"),
            };
            for (int i = 0; i < paths.Length; i++)
            {
                AppendFileFingerprint(sb, paths[i]);
            }
            if (ships != null && ships.ships != null)
            {
                for (int i = 0; i < ships.ships.Length; i++)
                {
                    ShipEntry ship = ships.ships[i];
                    if (ship == null || string.IsNullOrEmpty(ship.model))
                    {
                        continue;
                    }
                    string glb = Path.Combine(sourceFolder, ship.model);
                    AppendFileFingerprint(sb, glb);
                    AppendFileFingerprint(sb, ResolveMaterialTexture(sourceFolder, ship, true));
                    AppendFileFingerprint(sb, ResolveMaterialTexture(sourceFolder, ship, false));
                }
            }
            return sb.ToString();
        }

        private static void AppendFileFingerprint(StringBuilder sb, string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return;
            }
            try
            {
                FileInfo info = new FileInfo(path);
                sb.Append(Path.GetFileName(path)).Append(':')
                    .Append(info.Length).Append(':')
                    .Append(info.LastWriteTimeUtc.Ticks).Append(';');
            }
            catch (Exception)
            {
            }
        }

        private static float Round4(float value)
        {
            return (float)Math.Round(value, 4);
        }

        // ---------- minimal JSON shapes (JsonUtility ignores the rest) ----------

        [Serializable]
        private class ShipsWrapper
        {
            public ShipEntry[] ships;
        }

        [Serializable]
        private class ShipEntry
        {
            public string name;
            public string model;
            public float modelLength;
            public int cargo;
            public ShipSlots slots;
            public ShipMaterial[] materials;
            public ShipMount[] mounts;
        }

        [Serializable]
        private class ShipSlots
        {
            public int primary;
            public int secondary;
            public int turret;
            public int equipment;
        }

        [Serializable]
        private class ShipMaterial
        {
            public string diffuse;
            public string normal;
        }

        [Serializable]
        private class ShipMount
        {
            public int slotType;
            public float[] position_engine;
        }

        [Serializable]
        private class GltfDoc
        {
            public GltfAccessor[] accessors;
            public GltfMesh[] meshes;
        }

        [Serializable]
        private class GltfAccessor
        {
            public string type;
            public float[] min;
            public float[] max;
        }

        [Serializable]
        private class GltfMesh
        {
            public GltfPrimitive[] primitives;
        }

        [Serializable]
        private class GltfPrimitive
        {
            public GltfAttributes attributes;
        }

        [Serializable]
        private class GltfAttributes
        {
            public int POSITION = -1;
        }

        [Serializable]
        private class ConversionMarker
        {
            public string sourceFolder;
            public string fingerprint;
        }
    }
}
