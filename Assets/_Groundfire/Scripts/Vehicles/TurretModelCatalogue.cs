using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Build #155 (2026-12-05, Jesse: "get rid of the coded turret
    /// meshes"): per-equipped-turret source-game mesh + texture.
    /// Every GoF2 turret in the catalogue maps to its own GoF2 model,
    /// converted from the Galaxy on Fire 2 v1.1.4 iOS IPA
    /// (~/workspace/gof2_ground/build155/converted_turrets/; meshes in
    /// Assets/_Groundfire/Resources/Turrets/).
    ///
    /// MAPPING (evidence in build155/BUILD155_NOTES.md):
    ///   Hammerhead D1 (gof2_047)  -> Turret001: single-barrel base
    ///     model; D2A2's wiki page proves D2A2 is the twin-gun one,
    ///     so the single-barrel 001 is the D1 by elimination.
    ///   Hammerhead D2A2 (gof2_048) -> Turret002: TWIN barrels —
    ///     the wiki describes D2A2 as "an expanded version of the
    ///     Hammerhead D1 with twin guns", and 002's gun render shows
    ///     exactly two parallel barrels.
    ///   L'ksaar (gof2_049) -> Turret003: the ONLY Vossk turret, and
    ///     003's texture is Vossk green with green glow accents.
    ///   Berger AGT 20mm (gof2_180) -> VAutoturret001: the Valkyrie
    ///     DLC's three auto-turret models map to the three auto
    ///     turrets (fid 16 = 1) in price order; 001's rotary gatling
    ///     also fits Berger's 100 ms reload — the fastest of all
    ///     turrets.
    ///   Skuld AT XR (gof2_181) -> VAutoturret002: twin cannons,
    ///     highest auto damage (9).
    ///   HH-AT Archimedes (gof2_182) -> VAutoturret003: single long
    ///     barrel, top auto (blueprint, $500,144).
    ///   PE Proton / Ambipolar-5 / Fusion H2 (gof2_198/199/200) ->
    ///     PlasmaCollector001/002/003 in price order (the items_42
    ///     fid 49/50/51 values scale monotonically with the tier).
    ///   Matador TS (gof2_224) -> SnTurret004: the only Supernova
    ///     gun-turret model (quad barrels); the only Supernova gun
    ///     turret in the catalogue.
    ///
    /// TEXTURE GAP (reported, not invented): the v1.1.4 IPA carries
    /// NO diffuse .aei for sn_turret_004 or any plasma collector —
    /// the game binary references the paths but the files are not in
    /// the IPA (Supernova DLC content). Those four models render
    /// their real mesh with a plain gunmetal material; the coded
    /// mesh is NOT used for them. If Jesse sources the textures
    /// later, set TexturePath here and the mesh picks it up.
    ///
    /// SCALE: the OBJs are already in metres, converted at the
    /// median GoF2 ship factor (0.004275 — see the per-model
    /// _manifest.json files), so each turret keeps its exact GoF2
    /// size relative to the ships. PivotHeightM is the base mesh's
    /// top (the gun's yaw pivot sits there); MuzzleLocal is the
    /// barrel tip in gun-pivot space (tracer + flash origin).
    /// </summary>
    public static class TurretModelCatalogue
    {
        public sealed class TurretModelSpec
        {
            public string BaseMeshPath;
            public string GunMeshPath;
            /// <summary>Resources path of the diffuse texture, or
            /// null when the source game ships no texture for this
            /// model (SnTurret004 + plasma collectors).</summary>
            public string TexturePath;
            public float PivotHeightM;
            public Vector3 MuzzleLocal;
        }

        private static readonly Dictionary<string, TurretModelSpec> Models =
            new Dictionary<string, TurretModelSpec>
        {
            { "gof2_047", new TurretModelSpec { BaseMeshPath = "Turrets/Turret001Base", GunMeshPath = "Turrets/Turret001Gun", TexturePath = "Turrets/Turret001_tex0", PivotHeightM = 0.4690f, MuzzleLocal = new Vector3(0f, -0.0010f, 0.7406f) } },
            { "gof2_048", new TurretModelSpec { BaseMeshPath = "Turrets/Turret002Base", GunMeshPath = "Turrets/Turret002Gun", TexturePath = "Turrets/Turret002_tex0", PivotHeightM = 0.2468f, MuzzleLocal = new Vector3(0f, -0.0027f, 0.5050f) } },
            { "gof2_049", new TurretModelSpec { BaseMeshPath = "Turrets/Turret003Base", GunMeshPath = "Turrets/Turret003Gun", TexturePath = "Turrets/Turret003_tex0", PivotHeightM = 0.2187f, MuzzleLocal = new Vector3(0f, 0.0110f, 0.4984f) } },
            { "gof2_180", new TurretModelSpec { BaseMeshPath = "Turrets/VAutoturret001Base", GunMeshPath = "Turrets/VAutoturret001Gun", TexturePath = "Turrets/VAutoturret001_tex0", PivotHeightM = 0.4961f, MuzzleLocal = new Vector3(0f, -0.0012f, 0.7301f) } },
            { "gof2_181", new TurretModelSpec { BaseMeshPath = "Turrets/VAutoturret002Base", GunMeshPath = "Turrets/VAutoturret002Gun", TexturePath = "Turrets/VAutoturret002_tex0", PivotHeightM = 0.5443f, MuzzleLocal = new Vector3(0f, -0.0020f, 0.7381f) } },
            { "gof2_182", new TurretModelSpec { BaseMeshPath = "Turrets/VAutoturret003Base", GunMeshPath = "Turrets/VAutoturret003Gun", TexturePath = "Turrets/VAutoturret003_tex0", PivotHeightM = 0.4644f, MuzzleLocal = new Vector3(0f, -0.0032f, 0.4918f) } },
            { "gof2_198", new TurretModelSpec { BaseMeshPath = "Turrets/PlasmaCollector001Base", GunMeshPath = "Turrets/PlasmaCollector001Gun", TexturePath = null, PivotHeightM = 0.4002f, MuzzleLocal = new Vector3(0f, 0f, 0.6578f) } },
            { "gof2_199", new TurretModelSpec { BaseMeshPath = "Turrets/PlasmaCollector002Base", GunMeshPath = "Turrets/PlasmaCollector002Gun", TexturePath = null, PivotHeightM = 0.0774f, MuzzleLocal = new Vector3(0f, 0f, 0.2789f) } },
            { "gof2_200", new TurretModelSpec { BaseMeshPath = "Turrets/PlasmaCollector003Base", GunMeshPath = "Turrets/PlasmaCollector003Gun", TexturePath = null, PivotHeightM = 0.4225f, MuzzleLocal = new Vector3(0f, 0f, 0.3831f) } },
            { "gof2_224", new TurretModelSpec { BaseMeshPath = "Turrets/SnTurret004Base", GunMeshPath = "Turrets/SnTurret004Gun", TexturePath = null, PivotHeightM = 0.4258f, MuzzleLocal = new Vector3(0f, -0.0030f, 0.6253f) } },
        };

        /// <summary>The source-game model for an equipped turret, or
        /// null when the catalogue has no model for this weapon id
        /// (caller falls back to the coded mesh).</summary>
        public static TurretModelSpec TryGetModel(WeaponDef def)
        {
            if (def == null || string.IsNullOrEmpty(def.Id))
            {
                return null;
            }
            TurretModelSpec spec;
            return Models.TryGetValue(def.Id, out spec) ? spec : null;
        }
    }
}
