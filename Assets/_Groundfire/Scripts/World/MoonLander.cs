// MoonLander.cs — Groundfire (2026-11-30).
//
// The parked lunar lander, static scenery on the moon's landing
// plain. This is the lander MoonTraffic.cs used to park here: when
// the rovers became real NPCs (MoonNpcSpawner, 2026-11-30 — Jesse:
// moon rovers as NPCs), the ambient traffic system was deleted and
// the lander moved here unchanged, so it stays exactly where it
// was instead of being deleted with the traffic.
//
//   - Position: 135 m east of the plain centre — outside every
//     driving loop (max 118 m) and 135 m clear of the station pad
//     — facing the pad (yaw 270 deg). The spot is flattened by the
//     terrain function itself (SpaceEnvironment.MoonLanderFlatRadius),
//     so the lander sits level at exactly y = 350.
//   - Static: no collider, no health, no AI, never in
//     GetLiveNpcs(). It is scenery, like the station dome —
//     nothing can hit it, lock it, or destroy it.
//   - Build: one combined mesh per material group (the
//     AmbientCreatures pattern), 4 renderers, gold descent/ascent
//     stages, 4 splayed legs, dish antenna, red mast beacon.

using UnityEngine;

namespace Groundfire
{
    public class MoonLander : MonoBehaviour
    {
        /// <summary>
        /// Creates the lander GameObject when the scene has none
        /// (same pattern as NpcSpawner.Ensure / MoonNpcSpawner.
        /// Ensure). Idempotent; the coordinator wires this call in.
        /// </summary>
        public static void Ensure()
        {
            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("MoonLander");
            go.AddComponent<MoonLander>();
        }

        // 2026-12-02 (galaxy map, build 18 — Vossk copy): a second
        // parked lander on the Vossk moon, at the same moon-local
        // spot (135 m east of the plain centre, yaw 270 deg). Same
        // s_createWorld staging as MoonStation (Awake runs inside
        // AddComponent).
        private static WorldId s_createWorld = WorldId.Terran;
        private static bool s_vosskBuilt;

        /// <summary>Which world's moon this lander is parked on.</summary>
        public WorldId World { get; private set; }

        public static void EnsureVossk()
        {
            if (s_vosskBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Vossk;
            GameObject go = new GameObject("MoonLanderVossk");
            go.AddComponent<MoonLander>();
            s_vosskBuilt = true;
        }

        private static MoonLander instance;

        private void Awake()
        {
            World = s_createWorld;
            s_createWorld = WorldId.Terran;
            if (World == WorldId.Terran)
            {
                instance = this;
            }
            BuildLander();
        }

        private void OnDestroy()
        {
            if (World == WorldId.Terran && instance == this)
            {
                instance = null;
            }
        }

        // ------------------------------------------------------------------
        // Prototype mesh (one combined mesh per material group,
        // AmbientCreatures pattern). Built nose +Z with the local
        // origin at ground contact (y = 0 is the plain surface).
        // ------------------------------------------------------------------
        // 2026-12-02 (galaxy map, build 21): near-black (V 0.15,
        // S 0.08) — ThemeColor passes it through unchanged in both
        // worlds, so the shared static needs no world variant. A
        // field initializer cannot read the instance World (CS0236).
        private static readonly Material DarkMat =
            WorldMaterials.Get(new Color(0.12f, 0.13f, 0.15f), 0.4f, 0.5f);

        private void BuildLander()
        {
            Material hullMat = WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.80f, 0.60f, 0.20f), World), 0.6f, 0.6f);
            Material accentMat = WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.55f, 0.58f, 0.62f), World), 0.3f, 0.5f);
            Mesh hullMesh = PropMeshUtil.Combine(new System.Collections.Generic.List<Matrix4x4>(new Matrix4x4[]
            {
                // Descent stage.
                Matrix4x4.TRS(new Vector3(0f, 1.60f, 0f), Quaternion.identity, new Vector3(2.4f, 1.2f, 2.4f)),
                // Ascent stage.
                Matrix4x4.TRS(new Vector3(0f, 2.80f, 0f), Quaternion.identity, new Vector3(1.6f, 1.2f, 1.6f)),
            }), PropMeshUtil.Cube);
            Mesh darkMesh = PropMeshUtil.Combine(new System.Collections.Generic.List<Matrix4x4>(new Matrix4x4[]
            {
                // 4 splayed legs (20 deg out) + foot pads.
                Matrix4x4.TRS(new Vector3(1.20f, 0.90f, 1.20f), Quaternion.Euler(20f, 0f, -20f), new Vector3(0.25f, 2.2f, 0.25f)),
                Matrix4x4.TRS(new Vector3(-1.20f, 0.90f, 1.20f), Quaternion.Euler(20f, 0f, 20f), new Vector3(0.25f, 2.2f, 0.25f)),
                Matrix4x4.TRS(new Vector3(1.20f, 0.90f, -1.20f), Quaternion.Euler(-20f, 0f, -20f), new Vector3(0.25f, 2.2f, 0.25f)),
                Matrix4x4.TRS(new Vector3(-1.20f, 0.90f, -1.20f), Quaternion.Euler(-20f, 0f, 20f), new Vector3(0.25f, 2.2f, 0.25f)),
                Matrix4x4.TRS(new Vector3(1.60f, 0.05f, 1.60f), Quaternion.identity, new Vector3(0.60f, 0.10f, 0.60f)),
                Matrix4x4.TRS(new Vector3(-1.60f, 0.05f, 1.60f), Quaternion.identity, new Vector3(0.60f, 0.10f, 0.60f)),
                Matrix4x4.TRS(new Vector3(1.60f, 0.05f, -1.60f), Quaternion.identity, new Vector3(0.60f, 0.10f, 0.60f)),
                Matrix4x4.TRS(new Vector3(-1.60f, 0.05f, -1.60f), Quaternion.identity, new Vector3(0.60f, 0.10f, 0.60f)),
            }), PropMeshUtil.Cube);
            Mesh accentMesh = PropMeshUtil.Combine(new System.Collections.Generic.List<Matrix4x4>(new Matrix4x4[]
            {
                // Dish antenna on top, tilted.
                Matrix4x4.TRS(new Vector3(0f, 3.60f, 0f), Quaternion.Euler(30f, 0f, 0f), new Vector3(1.2f, 0.30f, 1.2f)),
                // Mast.
                Matrix4x4.TRS(new Vector3(-0.6f, 3.70f, -0.5f), Quaternion.identity, new Vector3(0.10f, 1.0f, 0.10f)),
            }), PropMeshUtil.Sphere);
            Mesh lightMesh = PropMeshUtil.Combine(new System.Collections.Generic.List<Matrix4x4>(new Matrix4x4[]
            {
                // Red beacon on the mast tip.
                Matrix4x4.TRS(new Vector3(-0.6f, 4.25f, -0.5f), Quaternion.identity, new Vector3(0.22f, 0.22f, 0.22f)),
            }), PropMeshUtil.Sphere);

            GameObject go = new GameObject("Moon_Lander_Parked");
            go.transform.SetParent(transform, false);
            AddPart(go.transform, hullMesh, hullMat);
            AddPart(go.transform, darkMesh, DarkMat);
            AddPart(go.transform, accentMesh, accentMat);
            // Red beacon, not headlights.
            AddPart(go.transform, lightMesh,
                WorldMaterials.GetEmissive(WorldTheme.ThemeColor(new Color(1.6f, 0.2f, 0.15f), World)));
            // No collider, no health, no AI — static scenery.

            // 135 m east of the plain centre (SpaceEnvironment's
            // lander spot), facing the pad — the exact spot
            // MoonTraffic parked it. 2026-12-02 (build 18): the
            // centre is this world's moon; MoonSurfaceY routes by
            // nearest moon, so it reads the right terrain either way.
            Vector3 moon = SpaceEnvironment.MoonCentreFor(World);
            float x = moon.x + SpaceEnvironment.MoonLanderLocalX;
            float z = moon.z + SpaceEnvironment.MoonLanderLocalZ;
            go.transform.position = new Vector3(x, SpaceEnvironment.MoonSurfaceY(x, z), z);
            go.transform.rotation = Quaternion.Euler(0f, 270f, 0f);
        }

        private static void AddPart(Transform parent, Mesh mesh, Material mat)
        {
            GameObject part = new GameObject("Part");
            part.transform.SetParent(parent, false);
            MeshFilter filter = part.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
        }
    }
}
