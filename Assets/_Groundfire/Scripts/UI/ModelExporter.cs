using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// EXPORT AS MOD (2026-12-01, Jesse: Model Settings menu).
    /// Writes the selected model — with its paint, size and
    /// hardpoints — as a zipped vehicle mod in the format the
    /// game's own mod import understands (Mods/ModManager.cs):
    /// model.obj + diffuse.png (+ normal.png) + mod.json, zipped
    /// into &lt;persistentDataPath&gt;/Mods/&lt;id&gt;.zip. Scan()
    /// extracts the zip to a folder of the same name and the model
    /// appears under Imported mods. FREE, like paint and scale.
    ///
    /// How the configuration is carried (the mod format has no
    /// paint field of its own):
    /// - SCALE is baked into the mesh: the exported OBJ vertices
    ///   are the display build's root-space vertices times the
    ///   model's size multiplier, so the imported mod is already
    ///   the configured size at its own scale 1.0x — changing its
    ///   size again in Model Settings multiplies on top.
    /// - HARDPOINTS are written into mod.json (primary /
    ///   secondary / turret / engine / exhaust), pre-scaled by the
    ///   same multiplier — the mod format's own convention (the
    ///   Shipbuilder writes mounts pre-scaled for the mod scale).
    /// - PAINT is read off the preview's live materials: the menu
    ///   keeps the preview painted with the stored paint (the same
    ///   ApplyPaint the hangar uses), so the exported diffuse IS
    ///   the painted texture — what you see in the preview is what
    ///   the mod carries. A textureless model gets a solid-colour
    ///   diffuse in its painted body colour. The normal map is
    ///   carried as normal.png when the model has one.
    /// - STATS come from the model's VehicleData (built-ins) or
    ///   the def (mods); price is 0 (all mods are free). A mod's
    ///   own music file is copied through when the source is a mod.
    ///
    /// Limits, stated plainly: the mod format carries ONE mesh and
    /// ONE material (RuntimeObjLoader merges all groups into a
    /// single mesh, single material — usemtl / mtllib are ignored),
    /// so a multi-material model (GoF3 ships) exports with its
    /// largest textured part's diffuse only; the other parts'
    /// textures do not survive the round trip. The rear exhaust
    /// flame parts (FlameBlue / FlameCore / discs) are
    /// effect geometry and are NOT exported. The exported mesh is
    /// the runtime mesh, so a primitive-built car exports as one
    /// merged OBJ (its per-part solid colours collapse to the one
    /// diffuse — the body colour).
    ///
    /// Build #433 (Jesse: "Mod exports GoF2 Remake fix" /
    /// "Exports mirror text properly"): the GoF2 / GoF2 Remake
    /// pack export now matches the sample Remake packs
    /// (1989 Batwing etc., "GoF2 Remake Mod Builder"): GLB nose
    /// +Z with primary mounts at +Z and engine mounts at -Z,
    /// geometry centred on the origin, standard modelLength
    /// 1994.4448 (20x the GLB Z span), full ships.json fields
    /// (id/description/race/armor/cargo/handling/price/
    /// slots.equipment/modelYaw/hangarHeight/icon/materials/
    /// engineGlowColor) and mod.json {id,name,version,author,
    /// description}. The GLB carries the scene coordinates
    /// verbatim (x, y, z, winding as-is, UV v flipped,
    /// texture untouched), like the sample packs: the
    /// Remake import reads coordinates identity-style with
    /// the nose at +Z, so text/logos read correctly on both
    /// sides in the Remake. The old Z negation mirrored
    /// text and flipped the ship in the target (Jesse's
    /// report). In a raw right-handed glTF viewer the text
    /// looks mirrored — that viewer is not the target. Plain GoF2 packs share the
    /// layout/convention in every sample, so both pack
    /// formats share the fix. Groundfire format unchanged:
    /// RuntimeObjLoader is verbatim, so the verbatim
    /// scene-space OBJ round-trips text-correct. Known
    /// consequence, flagged: re-importing a Remake pack into
    /// Groundfire lands nose-backwards (RuntimeGlbLoader
    /// negates Z — true of every real Remake pack too, see
    /// Gof2PackConverter.NoseNote); that importer convention
    /// is out of scope here.
    /// </summary>
    public enum ModelExportFormat { Groundfire, GalaxyOnFire2, GalaxyOnFire2Remake }

    public static class ModelExporter
    {
        // Effect-only part names in a display build — the rear
        // turbine flame assembly (AddRearExhaustFlame), built for
        // every vehicle. Never part of the source model.
        private static readonly HashSet<string> SkippedPartNames = new HashSet<string>
        {
            "FlameBlue", "FlameCore", "ExhaustDisc", "ExhaustCore",
            "Thruster", "ThrusterCore"
        };

        private sealed class ExportPart
        {
            public string name;
            public Vector3[] verts;
            public Vector3[] normals;
            public Vector2[] uvs;
            public int[] tris;
            public Material material;
            public int triCount;
        }

        /// <summary>Exports the selected model as a mod zip in the
        /// Mods folder. baseId is the VehicleId string for a
        /// built-in, the folder id for a mod. previewRoot is the
        /// menu's display build (its live materials already carry
        /// the stored paint). effectiveHp is the model's effective
        /// hardpoints (defaults + overrides, BASE values).
        /// effectiveExhaust is the model's effective exhaust
        /// settings (BASE values — length / radius are pre-scaled
        /// by userScale here, like the hardpoints, because the
        /// exported mesh is baked at that scale and the mod's root
        /// scale is 1). Returns true on success; message is the
        /// status line for the panel either way.</summary>
        public static bool Export(string baseId, string displayName, VehicleData data,
            GameObject previewRoot, PaintSave paint, string musicPath,
            float userScale, HardpointSet effectiveHp,
            VehicleExhaustStore.VehicleExhaustSettings effectiveExhaust, out string message)
        {
            return Export(baseId, displayName, data, previewRoot, paint, musicPath,
                userScale, effectiveHp, effectiveExhaust,
                ModelExportFormat.Groundfire, out message);
        }

        public static bool Export(string baseId, string displayName, VehicleData data,
            GameObject previewRoot, PaintSave paint, string musicPath,
            float userScale, HardpointSet effectiveHp,
            VehicleExhaustStore.VehicleExhaustSettings effectiveExhaust,
            ModelExportFormat format, out string message)
        {
            string ignoredPath;
            return Export(baseId, displayName, data, previewRoot, paint,
                musicPath, userScale, effectiveHp, effectiveExhaust,
                format, out message, out ignoredPath);
        }

        /// <summary>Build #481: same export, also returning the
        /// written zip's path so the caller can copy it into the
        /// player's chosen external folder.</summary>
        public static bool Export(string baseId, string displayName, VehicleData data,
            GameObject previewRoot, PaintSave paint, string musicPath,
            float userScale, HardpointSet effectiveHp,
            VehicleExhaustStore.VehicleExhaustSettings effectiveExhaust,
            ModelExportFormat format, out string message, out string zipPathOut)
        {
            message = null;
            zipPathOut = null;
            if (previewRoot == null)
            {
                message = "Preview not ready — select the model again.";
                return false;
            }
            if (data == null)
            {
                message = "No stats for this model — export cancelled.";
                return false;
            }
            if (effectiveHp == null)
            {
                effectiveHp = new HardpointSet();
            }

            string safeBase = SanitizeId(baseId);
            if (string.IsNullOrEmpty(safeBase))
            {
                safeBase = "CustomModel";
            }
            string id = safeBase + (format == ModelExportFormat.Groundfire ? "_Custom" : format == ModelExportFormat.GalaxyOnFire2 ? "_GoF2" : "_GoF2Remake");
            string modsRoot = ModManager.ModsRoot;
            string zipPath = null;
            try
            {
                Directory.CreateDirectory(modsRoot);
                int suffix = 2;
                string candidate = id;
                while (File.Exists(Path.Combine(modsRoot, candidate + ".zip"))
                    || Directory.Exists(Path.Combine(modsRoot, candidate)))
                {
                    candidate = id + "_" + suffix;
                    suffix++;
                    if (suffix > 99)
                    {
                        message = "Too many exports of this model — delete some from the Mods folder.";
                        return false;
                    }
                }
                id = candidate;
                zipPath = Path.Combine(modsRoot, id + ".zip");

                // ---- gather the mesh parts (root space, x scale) ----
                List<ExportPart> parts = GatherParts(previewRoot, userScale, paint != null);
                if (parts.Count == 0)
                {
                    message = "This model has no exportable mesh.";
                    return false;
                }
                // Largest part first (by triangle count): the main
                // diffuse / normal / solid colour come from it.
                parts.Sort(delegate (ExportPart a, ExportPart b) { return b.triCount.CompareTo(a.triCount); });

                Vector3 boundsMin = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
                Vector3 boundsMax = new Vector3(float.MinValue, float.MinValue, float.MinValue);
                for (int p = 0; p < parts.Count; p++)
                {
                    Vector3[] verts = parts[p].verts;
                    for (int i = 0; i < verts.Length; i++)
                    {
                        boundsMin = Vector3.Min(boundsMin, verts[i]);
                        boundsMax = Vector3.Max(boundsMax, verts[i]);
                    }
                }

                // ---- textures off the preview's live materials ----
                Texture2D mainDiffuse = null;
                Texture2D mainNormal = null;
                Color solidBase = Color.white;
                bool solidBaseFound = false;
                for (int p = 0; p < parts.Count; p++)
                {
                    Material mat = parts[p].material;
                    if (mat == null)
                    {
                        continue;
                    }
                    if (!solidBaseFound && mat.HasProperty("_BaseColor"))
                    {
                        solidBase = mat.GetColor("_BaseColor");
                        solidBaseFound = true;
                    }
                    if (mainDiffuse == null)
                    {
                        mainDiffuse = mat.GetTexture("_BaseMap") as Texture2D;
                    }
                    if (mainNormal == null)
                    {
                        mainNormal = mat.GetTexture("_BumpMap") as Texture2D;
                    }
                    if (mainDiffuse != null && mainNormal != null)
                    {
                        break;
                    }
                }
                byte[] diffuseBytes = null;
                if (mainDiffuse != null)
                {
                    diffuseBytes = EncodePng(mainDiffuse);
                    if (diffuseBytes == null)
                    {
                        message = "Could not read this model's texture — export cancelled.";
                        return false;
                    }
                }
                else
                {
                    // Textureless model: a solid-colour diffuse in
                    // the painted body colour (the preview's live
                    // material already carries the paint).
                    diffuseBytes = EncodeSolidPng(solidBase, 64, 64);
                }
                byte[] normalBytes = null;
                if (mainNormal != null)
                {
                    normalBytes = EncodePng(mainNormal);
                }

                // ---- collider + ground offset (root space, x scale) ----
                BoxCollider box = previewRoot.GetComponent<BoxCollider>();
                Vector3 colliderCenter;
                Vector3 colliderSize;
                if (box != null)
                {
                    colliderCenter = box.center * userScale;
                    colliderSize = box.size * userScale;
                }
                else
                {
                    colliderCenter = (boundsMin + boundsMax) * 0.5f;
                    colliderSize = boundsMax - boundsMin;
                }
                float groundOffset = 0f;
                if (boundsMin.y < -0.01f)
                {
                    // The mesh dips below the ground — lift it onto
                    // the ground. (Mounts / collider stay root-space
                    // with the ground at y 0, as authored.)
                    groundOffset = -boundsMin.y;
                }
                float frontZ = colliderCenter.z + colliderSize.z * 0.5f;

                // ---- mod.json ----
                string exportName = string.IsNullOrEmpty(displayName) ? id : displayName;
                if (!exportName.EndsWith(" Custom"))
                {
                    exportName += " Custom";
                }
                ModJson json = new ModJson();
                json.name = exportName;
                json.price = 0;
                json.topSpeed = data.TopSpeed;
                json.accel = data.Accel;
                json.turnRate = data.TurnRate;
                json.maxHealth = data.MaxHealth;
                json.cargoCapacity = data.CargoCapacity;
                json.weaponName = data.WeaponName;
                json.weaponDamage = data.WeaponDamage;
                json.weaponFireRate = data.WeaponFireRate;
                json.mesh = "model.obj";
                json.diffuse = "diffuse.png";
                json.normal = normalBytes != null ? "normal.png" : null;
                json.scale = 1f;
                json.groundOffset = groundOffset;
                json.frontZ = frontZ;
                json.colliderCenter = colliderCenter;
                json.colliderSize = colliderSize;
                json.primaryMounts = ScaleMounts(effectiveHp.PrimaryMounts, userScale);
                json.secondaryMounts = ScaleMounts(effectiveHp.SecondaryMounts, userScale);
                json.turretMounts = HardpointSet.PadTurretMounts(
                    ScaleMounts(effectiveHp.TurretMounts, userScale), colliderCenter, colliderSize);
                json.engineMounts = ScaleMounts(effectiveHp.EngineMounts, userScale);
                json.exhaustPorts = ScaleMounts(effectiveHp.ExhaustPorts, userScale);
                // 2026-12-01 exhaust: the model's effective exhaust
                // rides along (pre-scaled like the hardpoints — the
                // exported mesh is baked at userScale). A 0 radius
                // stays 0 ("derive from the nozzle" on import).
                if (effectiveExhaust != null)
                {
                    json.exhaustColor = "#" + VehicleExhaustStore.ColorToHex(effectiveExhaust.Color);
                    json.exhaustShape = (int)effectiveExhaust.Shape;
                    json.exhaustLength = effectiveExhaust.Length * userScale;
                    json.exhaustRadius = effectiveExhaust.Radius > 0f
                        ? effectiveExhaust.Radius * userScale
                        : 0f;
                }

                string musicFileName = null;
                byte[] musicBytes = null;
                if (!string.IsNullOrEmpty(musicPath) && File.Exists(musicPath))
                {
                    try
                    {
                        musicFileName = Path.GetFileName(musicPath);
                        musicBytes = File.ReadAllBytes(musicPath);
                        json.music = musicFileName;
                    }
                    catch (System.Exception)
                    {
                        // Music is a bonus — a failure to copy it
                        // never blocks the export.
                        musicFileName = null;
                        musicBytes = null;
                        json.music = null;
                    }
                }

                using (FileStream fs = new FileStream(zipPath, FileMode.Create))
                using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Create))
                {
                    if (format == ModelExportFormat.Groundfire)
                    {
                        WriteEntry(zip, "model.obj", Encoding.UTF8.GetBytes(BuildObj(id, parts)));
                        WriteEntry(zip, "diffuse.png", diffuseBytes);
                        if (normalBytes != null) WriteEntry(zip, "normal.png", normalBytes);
                        WriteEntry(zip, "mod.json", Encoding.UTF8.GetBytes(JsonUtility.ToJson(json, true)));
                        if (musicBytes != null) WriteEntry(zip, musicFileName, musicBytes);
                    }
                    else
                    {
                        // GoF2 / GoF2 Remake pack layout (shared, per
                        // the sample Remake packs): mod.json +
                        // ships.json + models/<id>.glb +
                        // textures/<id>_diffuse.png (+ _normal) +
                        // icons/<id>.png. Build #433: see the
                        // class summary for the verbatim-coords /
                        // nose / scale / fields fix.
                        bool remake = format == ModelExportFormat.GalaxyOnFire2Remake;
                        float lenZ = Mathf.Max(0.01f, boundsMax.z - boundsMin.z);
                        Vector3 boundsCenter = (boundsMin + boundsMax) * 0.5f;
                        byte[] glb = BuildGlb(id, parts, diffuseBytes,
                            boundsCenter, lenZ);
                        WriteEntry(zip, "models/" + id + ".glb", glb);
                        WriteEntry(zip, "textures/" + id + "_diffuse.png", diffuseBytes);
                        if (normalBytes != null)
                        {
                            WriteEntry(zip, "textures/" + id + "_normal.png", normalBytes);
                        }
                        WriteEntry(zip, "icons/" + id + ".png", diffuseBytes);
                        Color engineGlow = effectiveExhaust != null
                            ? effectiveExhaust.Color : Color.red;
                        WriteEntry(zip, "ships.json", Encoding.UTF8.GetBytes(
                            BuildShipsJson(id, exportName, data, boundsMin, boundsMax,
                                effectiveHp, userScale, normalBytes != null,
                                engineGlow)));
                        WriteEntry(zip, "mod.json", Encoding.UTF8.GetBytes(
                            BuildPackModJson(id, exportName, remake)));
                        WriteEntry(zip, "README.txt", Encoding.UTF8.GetBytes(
                            exportName + " exported from Groundfire (paint/seasonal, size, hardpoints included).\n"
                            + (remake ? "Galaxy on Fire 2 Remake pack format (mod.json + ships.json + models/*.glb + textures/* + icons/*).\n"
                                      : "Galaxy on Fire 2 pack format (mod.json + ships.json + models/*.glb + textures/* + icons/*).\n")
                            + "Model nose +Z, modelLength 1994.4448; text/logos read correctly in-game on both sides.\n"));
                    }
                }

                try
                {
                    // Extracts the zip to a folder of the same name
                    // and registers the mod, so it is in the list
                    // the moment the panel rebuilds.
                    ModManager.Scan();
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("[ModelExporter] Scan after export failed: " + e.Message);
                }
                zipPathOut = zipPath;
                string dl = TryCopyToDownloads(id + ".zip", zipPath);
                message = "Exported " + id + ".zip to Mods/"
                    + (dl != null ? " and " + dl : "") + " — " + exportName
                    + (format == ModelExportFormat.Groundfire
                        ? " now appears under Imported mods."
                        : " is ready to share / import as a GoF2 pack.");
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[ModelExporter] Export failed: " + e.Message);
                try
                {
                    if (!string.IsNullOrEmpty(zipPath) && File.Exists(zipPath))
                    {
                        File.Delete(zipPath);
                    }
                }
                catch (System.Exception)
                {
                }
                message = "Export failed: " + e.Message;
                return false;
            }
        }



        /// Export the CURRENT vehicle (Mods tab EXPORT buttons).
        public static bool ExportCurrentVehicle(ModelExportFormat format, out string message)
        {
            message = null;
            GameManager gm = GameManager.Instance;
            if (gm == null) { message = "No current vehicle."; return false; }
            return ExportVehicle(gm.CurrentVehicle, ModManager.SelectedDef,
                format, true, out message);
        }

        /// Export ANY vehicle (build #411, Jesse: grab every
        /// existing vehicle from the Mod Manager). mod != null
        /// exports that mod vehicle, else the built-in id.
        /// useSavedVariant: true carries the saved paint/seasonal,
        /// size, hardpoints and exhaust; false exports the
        /// DEFAULT variant (factory paint, no seasonal, scale 1,
        /// default hardpoints/exhaust). Ownership is irrelevant —
        /// every vehicle in the game is exportable.
        public static bool ExportVehicle(VehicleId id, ModVehicleDef mod,
            ModelExportFormat format, bool useSavedVariant, out string message)
        {
            message = null;
            bool isMod = mod != null;
            GameObject root = isMod ? VehicleBuilder.BuildDisplayModVehicle(mod)
                                    : VehicleBuilder.BuildDisplayVehicle(id);
            if (root == null) { message = "Could not build vehicle model."; return false; }
            try
            {
                root.transform.position = new Vector3(0f, -5000f, 0f);
                string key = isMod ? VehiclePaintStore.KeyForMod(mod.Id) : VehiclePaintStore.KeyFor(id);
                PaintSave paint = useSavedVariant ? VehiclePaintStore.Get(key) : null;
                if (paint != null)
                    VehiclePaint.ApplyPaint(root, paint,
                        !isMod && SpaceCommanderVehicleSpecs.UsesMaskRepaint(id));
                if (useSavedVariant)
                    SeasonalDecorations.ApplySaved(root, isMod
                        ? SeasonalKeys.SuffixForMod(mod.Id) : SeasonalKeys.SuffixFor(id));
                Mesh mesh = null;
                MeshFilter mf = root.GetComponentInChildren<MeshFilter>(true);
                if (mf != null) mesh = mf.sharedMesh;
                HardpointSet defaults = isMod ? Hardpoints.ForMod(mod, mesh) : Hardpoints.ForVehicle(id);
                string hpKey = isMod ? VehicleHardpointStore.KeyForMod(mod.Id) : VehicleHardpointStore.KeyFor(id);
                string exKey = isMod ? VehicleExhaustStore.KeyForMod(mod.Id) : VehicleExhaustStore.KeyFor(id);
                var exFallback = isMod ? VehicleExhaustStore.FromModDef(mod)
                                       : VehicleExhaustStore.DefaultSettingsFor(id);
                string scaleKey = isMod ? VehicleScaleStore.KeyForMod(mod.Id) : VehicleScaleStore.KeyFor(id);
                VehicleData data = isMod ? mod.ToVehicleData() : VehicleData.Get(id);
                return Export(isMod ? mod.Id : id.ToString(),
                    isMod ? mod.DisplayName : (data != null ? data.DisplayName : id.ToString()),
                    data, root, paint, isMod ? mod.MusicPath : null,
                    useSavedVariant ? VehicleScaleStore.GetScale(scaleKey) : 1f,
                    useSavedVariant ? VehicleHardpointStore.GetEffective(hpKey, defaults) : defaults,
                    useSavedVariant ? VehicleExhaustStore.GetEffective(exKey, exFallback) : exFallback,
                    format, out message);
            }
            finally { UnityEngine.Object.Destroy(root); }
        }

        // ---- GoF2 / Remake pack helpers ----

        // Build #433 (Jesse): standard GoF2 ship length in
        // engine units (the 1,994.4448 nose-to-tail convention;
        // sample packs: Forever Batwing modelLength 1994.44).
        // Mounts are engine units (20x GLB units); the GLB Z
        // span is modelLength / 20.
        private const float PackModelLength = 1994.4448f;
        private const float PackGlbLength = PackModelLength / 20f;

        /// <summary>ships.json in the sample Remake pack shape
        /// (build #433): one ship, full field set. Mounts are
        /// the effective hardpoints (an imported mod's own
        /// hardpoints are preserved — ExportVehicle passes
        /// Hardpoints.ForMod / the saved effective set; computed
        /// defaults only when the source has none), verbatim
        /// scene coordinates, centred like the GLB, scaled to
        /// engine units:
        /// primary mounts land at +Z (nose), engine mounts at
        /// -Z, matching every sample pack. Exhaust ports have
        /// no ships.json field (sample packs carry none either)
        /// and are not written. Handling/price/armor/cargo come
        /// from the vehicle stats (handling = turnRate x100,
        /// clamped to the sample range — Jewel's call);
        /// equipment slots from the vehicle's slot profile
        /// (for a mod source data.Id is the Duster placeholder,
        /// so its equipment count is approximate — flagged).</summary>
        private static string BuildShipsJson(string id, string name,
            VehicleData data, Vector3 boundsMin, Vector3 boundsMax,
            HardpointSet hp, float userScale, bool hasNormal,
            Color engineGlow)
        {
            float lenZ = Mathf.Max(0.01f, boundsMax.z - boundsMin.z);
            Vector3 center = (boundsMin + boundsMax) * 0.5f;
            float mountScale = PackModelLength / lenZ;
            int hangarHeight = Mathf.RoundToInt(
                (boundsMax.y - boundsMin.y) / lenZ * PackModelLength * 0.5f);
            int handling = Mathf.Clamp(
                Mathf.RoundToInt(data.TurnRate * 100f), 50, 200);
            StringBuilder sb = new StringBuilder();
            sb.Append("[\n  {\n");
            sb.Append("    \"id\": \"").Append(JsonEscape(id)).Append("\",\n");
            sb.Append("    \"name\": \"").Append(JsonEscape(name)).Append("\",\n");
            sb.Append("    \"description\": \"").Append(JsonEscape(name)).Append("\",\n");
            sb.Append("    \"race\": 0,\n");
            sb.Append("    \"armor\": ").Append(Mathf.RoundToInt(data.MaxHealth)).Append(",\n");
            sb.Append("    \"cargo\": ").Append(data.CargoCapacity).Append(",\n");
            sb.Append("    \"handling\": ").Append(handling).Append(",\n");
            sb.Append("    \"price\": ").Append(data.Price).Append(",\n");
            sb.Append("    \"slots\": {\n");
            sb.Append("      \"primary\": ").Append(CountOf(hp.PrimaryMounts)).Append(",\n");
            sb.Append("      \"secondary\": ").Append(CountOf(hp.SecondaryMounts)).Append(",\n");
            sb.Append("      \"turret\": ").Append(CountOf(hp.TurretMounts)).Append(",\n");
            sb.Append("      \"equipment\": ")
                .Append(VehicleSlots.For(data.Id).Equipment).Append("\n");
            sb.Append("    },\n");
            sb.Append("    \"model\": \"models/").Append(id).Append(".glb\",\n");
            sb.Append("    \"modelLength\": ").Append(Num(PackModelLength)).Append(",\n");
            sb.Append("    \"modelYaw\": 0,\n");
            sb.Append("    \"hangarHeight\": ").Append(hangarHeight).Append(",\n");
            sb.Append("    \"mounts\": [");
            bool first = true;
            AppendMounts(sb, ref first, 0, hp.PrimaryMounts,
                userScale, center, mountScale);
            AppendMounts(sb, ref first, 1, hp.SecondaryMounts,
                userScale, center, mountScale);
            AppendMounts(sb, ref first, 2, hp.TurretMounts,
                userScale, center, mountScale);
            AppendMounts(sb, ref first, 3, hp.EngineMounts,
                userScale, center, mountScale);
            sb.Append(first ? "],\n" : "\n    ],\n");
            sb.Append("    \"icon\": \"icons/").Append(id).Append(".png\",\n");
            sb.Append("    \"materials\": [\n      {\n");
            sb.Append("        \"smoothness\": 1,\n");
            sb.Append("        \"diffuse\": \"textures/").Append(id)
                .Append("_diffuse.png\"");
            if (hasNormal)
            {
                sb.Append(",\n        \"normal\": \"textures/").Append(id)
                    .Append("_normal.png\"");
            }
            sb.Append("\n      }\n    ],\n");
            sb.Append("    \"engineGlowColor\": [")
                .Append(Num(engineGlow.r)).Append(", ")
                .Append(Num(engineGlow.g)).Append(", ")
                .Append(Num(engineGlow.b)).Append("]\n");
            sb.Append("  }\n]\n");
            return sb.ToString();
        }

        private static int CountOf(Vector3[] mounts)
        {
            return mounts != null ? mounts.Length : 0;
        }

        private static void AppendMounts(StringBuilder sb, ref bool first,
            int slotType, Vector3[] src, float userScale,
            Vector3 center, float mountScale)
        {
            if (src == null)
            {
                return;
            }
            for (int i = 0; i < src.Length; i++)
            {
                Vector3 m = src[i] * userScale;
                // Verbatim scene coords, centred, like the GLB
                // (build #433): primary mounts (scene +Z, nose)
                // stay +Z in position_engine; engines stay -Z.
                int x = Mathf.RoundToInt((m.x - center.x) * mountScale);
                int y = Mathf.RoundToInt((m.y - center.y) * mountScale);
                int z = Mathf.RoundToInt((m.z - center.z) * mountScale);
                sb.Append(first ? "\n" : ",\n");
                first = false;
                sb.Append("      {\n        \"slotType\": ").Append(slotType)
                    .Append(",\n        \"position_engine\": [")
                    .Append(x).Append(", ").Append(y).Append(", ")
                    .Append(z).Append("]");
                if (slotType == 3)
                {
                    // Sample-pack engine glow defaults.
                    sb.Append(",\n        \"turretAngles\": [0.55, 0.55, 0.55],")
                        .Append("\n        \"glowSize\": [27.0, 27.0, 23.5]");
                }
                sb.Append("\n      }");
            }
        }

        /// <summary>mod.json in the sample Remake pack shape:
        /// {id, name, version, author, description}.</summary>
        private static string BuildPackModJson(string id, string name,
            bool remake)
        {
            return "{\n  \"id\": \"" + JsonEscape(id)
                + "\",\n  \"name\": \"" + JsonEscape(name)
                + "\",\n  \"version\": \"1.0\""
                + ",\n  \"author\": \"Groundfire export\""
                + ",\n  \"description\": \"" + JsonEscape(name)
                + " exported from Groundfire for "
                + (remake ? "Galaxy on Fire 2 Remake" : "Galaxy on Fire 2")
                + ".\"\n}\n";
        }

        private static string JsonEscape(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }
            StringBuilder sb = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < ' ')
                        {
                            sb.Append("\\u").Append(((int)c)
                                .ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            return sb.ToString();
        }

        private static string Num(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        // Minimal binary glTF: one merged mesh, scene
        // coordinates verbatim (x, y, z — nose +Z, build
        // #433; see the class summary), centred on the
        // bounds centre, scaled so the Z span is
        // PackGlbLength (modelLength / 20), winding as-is
        // (Unity CW front faces stay front under the
        // Remake's identity-coordinate import), UV v flipped
        // (Unity bottom-left -> glTF top-left), texture
        // image untouched, embedded diffuse PNG (the pack
        // also carries it externally, as the sample packs do).
        private static byte[] BuildGlb(string id, List<ExportPart> parts,
            byte[] diffusePng, Vector3 boundsCenter, float lenZ)
        {
            int vcount = 0, icount = 0;
            for (int p = 0; p < parts.Count; p++) { vcount += parts[p].verts.Length; icount += parts[p].tris.Length; }
            var pos = new float[vcount * 3]; var nor = new float[vcount * 3];
            var uv = new float[vcount * 2]; var idx = new uint[icount];
            float[] mn = { float.MaxValue, float.MaxValue, float.MaxValue };
            float[] mx = { float.MinValue, float.MinValue, float.MinValue };
            int vo = 0, io = 0;
            for (int p = 0; p < parts.Count; p++)
            {
                var part = parts[p];
                for (int i = 0; i < part.verts.Length; i++)
                {
                    Vector3 v = part.verts[i]; Vector3 n = i < part.normals.Length ? part.normals[i] : Vector3.up;
                    float glbScale = PackGlbLength / lenZ;
                    pos[(vo + i) * 3] = (v.x - boundsCenter.x) * glbScale;
                    pos[(vo + i) * 3 + 1] = (v.y - boundsCenter.y) * glbScale;
                    pos[(vo + i) * 3 + 2] = (v.z - boundsCenter.z) * glbScale;
                    nor[(vo + i) * 3] = n.x; nor[(vo + i) * 3 + 1] = n.y; nor[(vo + i) * 3 + 2] = n.z;
                    Vector2 t = i < part.uvs.Length ? part.uvs[i] : Vector2.zero;
                    uv[(vo + i) * 2] = t.x; uv[(vo + i) * 2 + 1] = 1f - t.y;
                    for (int a = 0; a < 3; a++) { float c = pos[(vo + i) * 3 + a];
                        if (c < mn[a]) mn[a] = c; if (c > mx[a]) mx[a] = c; }
                }
                // Build #433: winding as-is — verbatim scene
                // coordinates keep Unity CW front faces front
                // under the Remake identity-coordinate import
                // (the old flip belonged to the Z negation
                // that mirrored text in the target).
                for (int i = 0; i + 2 < part.tris.Length; i += 3)
                {
                    idx[io++] = (uint)(vo + part.tris[i]);
                    idx[io++] = (uint)(vo + part.tris[i + 1]);
                    idx[io++] = (uint)(vo + part.tris[i + 2]);
                }
                vo += part.verts.Length;
            }
            using (var bin = new MemoryStream())
            {
                int posOff = 0; WriteFloats(bin, pos);
                int norOff = (int)bin.Length; WriteFloats(bin, nor);
                int uvOff = (int)bin.Length; WriteFloats(bin, uv);
                int idxOff = (int)bin.Length;
                for (int i = 0; i < idx.Length; i++) bin.Write(BitConverter.GetBytes(idx[i]), 0, 4);
                while (bin.Length % 4 != 0) bin.WriteByte(0);
                int imgOff = (int)bin.Length; bin.Write(diffusePng, 0, diffusePng.Length);
                byte[] binBytes = bin.ToArray();
                string F(float f) { return f.ToString("R", CultureInfo.InvariantCulture); }
                string json = "{\"asset\":{\"version\":\"2.0\",\"generator\":\"Groundfire Model Settings export\"},"
                    + "\"scene\":0,\"scenes\":[{\"nodes\":[0]}],\"nodes\":[{\"mesh\":0,\"name\":\"" + id + "\"}],"
                    + "\"meshes\":[{\"primitives\":[{\"attributes\":{\"POSITION\":0,\"NORMAL\":1,\"TEXCOORD_0\":2},\"indices\":3,\"material\":0}]}],"
                    + "\"materials\":[{\"name\":\"hull\",\"pbrMetallicRoughness\":{\"baseColorFactor\":[1,1,1,1],\"baseColorTexture\":{\"index\":0},\"metallicFactor\":0,\"roughnessFactor\":0.6}}],"
                    + "\"textures\":[{\"source\":0}],\"images\":[{\"bufferView\":4,\"mimeType\":\"image/png\"}],"
                    + "\"accessors\":["
                    + "{\"bufferView\":0,\"componentType\":5126,\"count\":" + vcount + ",\"type\":\"VEC3\",\"min\":[" + F(mn[0]) + "," + F(mn[1]) + "," + F(mn[2]) + "],\"max\":[" + F(mx[0]) + "," + F(mx[1]) + "," + F(mx[2]) + "]},"
                    + "{\"bufferView\":1,\"componentType\":5126,\"count\":" + vcount + ",\"type\":\"VEC3\"},"
                    + "{\"bufferView\":2,\"componentType\":5126,\"count\":" + vcount + ",\"type\":\"VEC2\"},"
                    + "{\"bufferView\":3,\"componentType\":5125,\"count\":" + icount + ",\"type\":\"SCALAR\"}],"
                    + "\"bufferViews\":["
                    + "{\"buffer\":0,\"byteOffset\":" + posOff + ",\"byteLength\":" + pos.Length * 4 + "},"
                    + "{\"buffer\":0,\"byteOffset\":" + norOff + ",\"byteLength\":" + nor.Length * 4 + "},"
                    + "{\"buffer\":0,\"byteOffset\":" + uvOff + ",\"byteLength\":" + uv.Length * 4 + "},"
                    + "{\"buffer\":0,\"byteOffset\":" + idxOff + ",\"byteLength\":" + idx.Length * 4 + "},"
                    + "{\"buffer\":0,\"byteOffset\":" + imgOff + ",\"byteLength\":" + diffusePng.Length + "}],"
                    + "\"buffers\":[{\"byteLength\":" + binBytes.Length + "}]}";
                byte[] jsonBytes = Encoding.UTF8.GetBytes(json);
                using (var outMs = new MemoryStream())
                {
                    void W32(uint v) { outMs.Write(BitConverter.GetBytes(v), 0, 4); }
                    int jsonPad = (4 - jsonBytes.Length % 4) % 4;
                    int binPad = (4 - binBytes.Length % 4) % 4;
                    W32(0x46546C67); W32(2);
                    W32((uint)(12 + 8 + jsonBytes.Length + jsonPad + 8 + binBytes.Length + binPad));
                    W32((uint)(jsonBytes.Length + jsonPad)); W32(0x4E4F534A);
                    outMs.Write(jsonBytes, 0, jsonBytes.Length);
                    for (int i = 0; i < jsonPad; i++) outMs.WriteByte(0x20);
                    W32((uint)(binBytes.Length + binPad)); W32(0x004E4942);
                    outMs.Write(binBytes, 0, binBytes.Length);
                    for (int i = 0; i < binPad; i++) outMs.WriteByte(0);
                    return outMs.ToArray();
                }
            }
        }
        private static void WriteFloats(MemoryStream ms, float[] a)
        { for (int i = 0; i < a.Length; i++) ms.Write(BitConverter.GetBytes(a[i]), 0, 4); }

        // Shareable copy in public Downloads/Groundfire (Android
        // MediaStore, API 29+; null elsewhere — Mods copy remains).
        private static string TryCopyToDownloads(string fileName, string zipPath)
        {
            try
            {
                if (Application.platform != RuntimePlatform.Android) return null;
                byte[] bytes = File.ReadAllBytes(zipPath);
                var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                if (activity == null) return null;
                var resolver = activity.Call<AndroidJavaObject>("getContentResolver");
                var values = new AndroidJavaObject("android.content.ContentValues");
                values.Call<AndroidJavaObject>("put", "display_name", fileName);
                values.Call<AndroidJavaObject>("put", "mime_type", "application/zip");
                values.Call<AndroidJavaObject>("put", "relative_path", "Download/Groundfire");
                var downloads = new AndroidJavaClass("android.provider.MediaStore$Downloads");
                var externalUri = downloads.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI");
                var uri = resolver.Call<AndroidJavaObject>("insert", externalUri, values);
                if (uri == null) return null;
                var stream = resolver.Call<AndroidJavaObject>("openOutputStream", uri);
                if (stream == null) return null;
                try { stream.Call("write", bytes); stream.Call("flush"); }
                finally { stream.Call("close"); }
                return "Downloads/Groundfire/" + fileName;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ModelExporter] Downloads copy failed: " + e.Message);
                return null;
            }
        }

        private static List<ExportPart> GatherParts(GameObject previewRoot, float userScale, bool painted)
        {
            List<ExportPart> parts = new List<ExportPart>();
            MeshFilter[] filters = previewRoot.GetComponentsInChildren<MeshFilter>(true);
            for (int f = 0; f < filters.Length; f++)
            {
                MeshFilter mf = filters[f];
                if (mf == null || mf.sharedMesh == null)
                {
                    continue;
                }
                if (SkippedPartNames.Contains(mf.gameObject.name))
                {
                    continue;
                }
                Mesh mesh = mf.sharedMesh;
                if (mesh.vertexCount == 0)
                {
                    continue;
                }
                // Root-relative matrix from the local TRS chain —
                // NOT the world matrix: the preview rig spins the
                // root, and the rig sits at (90000, 90000, 90000),
                // neither of which may bake into the OBJ.
                Matrix4x4 m = Matrix4x4.identity;
                Transform t = mf.transform;
                while (t != null && t != previewRoot.transform)
                {
                    m = Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale) * m;
                    t = t.parent;
                }
                Vector3[] srcVerts = mesh.vertices;
                Vector3[] srcNormals = mesh.normals;
                Vector2[] srcUvs = mesh.uv;
                Vector3[] verts = new Vector3[srcVerts.Length];
                for (int i = 0; i < srcVerts.Length; i++)
                {
                    verts[i] = m.MultiplyPoint(srcVerts[i]) * userScale;
                }
                Vector3[] normals = new Vector3[srcVerts.Length];
                for (int i = 0; i < srcVerts.Length; i++)
                {
                    if (srcNormals != null && i < srcNormals.Length)
                    {
                        normals[i] = m.MultiplyVector(srcNormals[i]).normalized;
                    }
                    else
                    {
                        normals[i] = Vector3.up;
                    }
                }
                Vector2[] uvs = new Vector2[srcVerts.Length];
                for (int i = 0; i < srcVerts.Length; i++)
                {
                    if (srcUvs != null && i < srcUvs.Length)
                    {
                        uvs[i] = srcUvs[i];
                    }
                    else
                    {
                        uvs[i] = Vector2.zero;
                    }
                }
                List<int> tris = new List<int>();
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    int[] sub = mesh.GetTriangles(s);
                    if (sub != null)
                    {
                        tris.AddRange(sub);
                    }
                }
                if (tris.Count == 0)
                {
                    continue;
                }
                Renderer renderer = mf.GetComponent<Renderer>();
                Material material = null;
                if (renderer != null)
                {
                    // A painted preview carries the stored paint on
                    // its instance materials (ApplyPaint clones); an
                    // unpainted preview reads the staged shared
                    // materials, so no instance clones are
                    // materialised for it. Prefer a material with a
                    // _BaseMap (the texture carrier); fall back to
                    // the first material (the solid colour).
                    Material[] mats = painted ? renderer.materials : renderer.sharedMaterials;
                    if (mats != null)
                    {
                        for (int i = 0; i < mats.Length; i++)
                        {
                            if (mats[i] == null)
                            {
                                continue;
                            }
                            if (material == null)
                            {
                                material = mats[i];
                            }
                            if (mats[i].GetTexture("_BaseMap") != null)
                            {
                                material = mats[i];
                                break;
                            }
                        }
                    }
                }
                ExportPart part = new ExportPart();
                part.name = mf.gameObject.name;
                part.verts = verts;
                part.normals = normals;
                part.uvs = uvs;
                part.tris = tris.ToArray();
                part.material = material;
                part.triCount = part.tris.Length / 3;
                parts.Add(part);
            }
            return parts;
        }

        private static string BuildObj(string id, List<ExportPart> parts)
        {
            StringBuilder obj = new StringBuilder(1 << 20);
            obj.Append("o ").Append(id).Append('\n');
            int vertexBase = 1;
            for (int p = 0; p < parts.Count; p++)
            {
                ExportPart part = parts[p];
                obj.Append("g ").Append(SanitizeObjName(part.name)).Append('\n');
                for (int i = 0; i < part.verts.Length; i++)
                {
                    Vector3 v = part.verts[i];
                    obj.Append("v ").Append(F(v.x)).Append(' ').Append(F(v.y)).Append(' ').Append(F(v.z)).Append('\n');
                }
                for (int i = 0; i < part.uvs.Length; i++)
                {
                    obj.Append("vt ").Append(F(part.uvs[i].x)).Append(' ').Append(F(part.uvs[i].y)).Append('\n');
                }
                for (int i = 0; i < part.normals.Length; i++)
                {
                    Vector3 n = part.normals[i];
                    obj.Append("vn ").Append(F(n.x)).Append(' ').Append(F(n.y)).Append(' ').Append(F(n.z)).Append('\n');
                }
                // One vt and one vn per vertex, written in vertex
                // order, so the face indices coincide (a/a/a).
                for (int i = 0; i < part.tris.Length; i += 3)
                {
                    int a = part.tris[i] + vertexBase;
                    int b = part.tris[i + 1] + vertexBase;
                    int c = part.tris[i + 2] + vertexBase;
                    obj.Append("f ").Append(a).Append('/').Append(a).Append('/').Append(a)
                        .Append(' ').Append(b).Append('/').Append(b).Append('/').Append(b)
                        .Append(' ').Append(c).Append('/').Append(c).Append('/').Append(c)
                        .Append('\n');
                }
                vertexBase += part.verts.Length;
            }
            return obj.ToString();
        }

        private static byte[] EncodePng(Texture2D source)
        {
            if (source == null)
            {
                return null;
            }
            Color32[] pixels = VehiclePaint.ReadablePixels(source);
            if (pixels == null || pixels.Length != source.width * source.height)
            {
                return null;
            }
            Texture2D copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            copy.SetPixels32(pixels);
            copy.Apply(false, false);
            byte[] png = copy.EncodeToPNG();
            UnityEngine.Object.Destroy(copy);
            return png;
        }

        private static byte[] EncodeSolidPng(Color color, int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[width * height];
            Color32 c = color;
            c.a = 255;
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = c;
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.Destroy(tex);
            return png;
        }

        private static Vector3[] ScaleMounts(Vector3[] mounts, float scale)
        {
            if (mounts == null || mounts.Length == 0)
            {
                return new Vector3[0];
            }
            Vector3[] scaled = new Vector3[mounts.Length];
            for (int i = 0; i < mounts.Length; i++)
            {
                scaled[i] = mounts[i] * scale;
            }
            return scaled;
        }

        private static void WriteEntry(ZipArchive zip, string name, byte[] bytes)
        {
            ZipArchiveEntry entry = zip.CreateEntry(name, System.IO.Compression.CompressionLevel.Optimal);
            using (Stream stream = entry.Open())
            {
                stream.Write(bytes, 0, bytes.Length);
            }
        }

        private static string F(float value)
        {
            return value.ToString("F4", CultureInfo.InvariantCulture);
        }

        private static string SanitizeId(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return string.Empty;
            }
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < id.Length && sb.Length < 48; i++)
            {
                char c = id[i];
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')
                    || (c >= '0' && c <= '9') || c == '_' || c == '-')
                {
                    sb.Append(c);
                }
                else
                {
                    sb.Append('_');
                }
            }
            return sb.ToString();
        }

        private static string SanitizeObjName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return "part";
            }
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')
                    || (c >= '0' && c <= '9') || c == '_' || c == '-')
                {
                    sb.Append(c);
                }
                else
                {
                    sb.Append('_');
                }
            }
            return sb.Length == 0 ? "part" : sb.ToString();
        }
    }
}
