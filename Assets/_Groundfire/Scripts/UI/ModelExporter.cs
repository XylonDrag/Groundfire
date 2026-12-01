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
    /// flame parts (FlameBlue / FlameCore / nozzle / discs) are
    /// effect geometry and are NOT exported. The exported mesh is
    /// the runtime mesh, so a primitive-built car exports as one
    /// merged OBJ (its per-part solid colours collapse to the one
    /// diffuse — the body colour).
    /// </summary>
    public static class ModelExporter
    {
        // Effect-only part names in a display build — the rear
        // turbine flame assembly (AddRearExhaustFlame), built for
        // every vehicle. Never part of the source model.
        private static readonly HashSet<string> SkippedPartNames = new HashSet<string>
        {
            "FlameBlue", "FlameCore", "ExhaustNozzle", "ExhaustDisc", "ExhaustCore",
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
            message = null;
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
            string id = safeBase + "_Custom";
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

                string objText = BuildObj(id, parts);
                string modJsonText = JsonUtility.ToJson(json, true);

                using (FileStream fs = new FileStream(zipPath, FileMode.Create))
                using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Create))
                {
                    WriteEntry(zip, "model.obj", Encoding.UTF8.GetBytes(objText));
                    WriteEntry(zip, "diffuse.png", diffuseBytes);
                    if (normalBytes != null)
                    {
                        WriteEntry(zip, "normal.png", normalBytes);
                    }
                    WriteEntry(zip, "mod.json", Encoding.UTF8.GetBytes(modJsonText));
                    if (musicBytes != null)
                    {
                        WriteEntry(zip, musicFileName, musicBytes);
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
                message = "Exported to Mods/" + id + ".zip — " + exportName
                    + " now appears under Imported mods.";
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
