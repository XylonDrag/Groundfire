using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// One vehicle's hardpoints (2026-11-29, Jesse: shipbuilder +
    /// turrets + garage weapons). All five arrays are in VEHICLE-ROOT
    /// space: origin at ground level under the model centre, y = 0
    /// at the ground, +Z forward, +Y up — the SAME space as
    /// ModJson.colliderCenter (the Shipbuilder writes x = scale·x_L,
    /// y = groundOffset + scale·y_L, z = scale·z_L, with the Body at
    /// (0, groundOffset, 0)). A model-centre origin here would float
    /// every gun / turret / exhaust one groundOffset too high: the
    /// Batwing's collider (0,0.6,0)/(4.17,1.18,6.0) matches the mesh
    /// world bounds [0.01, 1.19] in Y only in root space.
    /// Groundfire Shipbuilder into mod.json ("primaryMounts",
    /// "secondaryMounts", "turretMounts", "engineMounts",
    /// "exhaustPorts", each an array of {"x","y","z"}); read here.
    ///
    /// turretMounts ALWAYS carries exactly 2 entries per vehicle
    /// (Jesse 2026-11-29: "Add two turret slots to each vehicle but
    /// the user can equip up to 2" — the count is FIXED; what varies
    /// is how many are EQUIPPED: 0, 1 or 2). A source with fewer than
    /// 2 (e.g. the Batwing pack's ships.json lists one slotType-3
    /// mount) is padded by PadTurretMounts: the second slot mirrors
    /// the first across X, or — when the first is on the centreline
    /// — sits 1 m behind it.
    ///
    /// Roles: primaryMounts = gun muzzles (VehicleWeapon fires from
    /// them); secondaryMounts = missile launch rails
    /// (VehicleMissileSystem launches from them); turretMounts =
    /// turret bases (VehicleTurretSystem); engineMounts = rear
    /// engine/thruster positions (recorded for the Shipbuilder; the
    /// rear thruster visuals are built per-vehicle in code);
    /// exhaustPorts = underside fly-exhaust jets (VehicleBuilder
    /// builds one blue jet per port, flying-only).
    /// </summary>
    public class HardpointSet
    {
        public Vector3[] PrimaryMounts;
        public Vector3[] SecondaryMounts;
        public Vector3[] TurretMounts;
        public Vector3[] EngineMounts;
        public Vector3[] ExhaustPorts;

        public static Vector3[] Empty()
        {
            return new Vector3[0];
        }

        public static Vector3[] Copy(Vector3[] source)
        {
            if (source == null || source.Length == 0)
            {
                return new Vector3[0];
            }
            Vector3[] copy = new Vector3[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                copy[i] = source[i];
            }
            return copy;
        }

        /// <summary>
        /// Normalises a turret-mount list to exactly 2 PROPER,
        /// DISTINCT mounts (build #467, Jesse: every vehicle
        /// has proper placement for at least two turrets).
        /// 0 usable mounts: two roof slots derived from the
        /// collider (front / rear of the roofline). 1 usable
        /// mount (or two mounts on the same spot): the second
        /// mirrors it across X, or — centreline — sits behind
        /// it by up to 1 m, shortened on short hulls so it
        /// stays on the roof. 2+ distinct mounts: the first
        /// two are kept verbatim (a mod's own hardpoints win);
        /// mounts past the second are not separate spots —
        /// see MountForTurretSlot.
        /// </summary>
        public static Vector3[] PadTurretMounts(Vector3[] mounts,
            Vector3 colliderCenter, Vector3 colliderSize)
        {
            float roofY = colliderCenter.y + colliderSize.y * 0.5f + 0.03f;
            float halfLen = colliderSize.z * 0.5f;
            System.Collections.Generic.List<Vector3> usable =
                new System.Collections.Generic.List<Vector3>();
            if (mounts != null)
            {
                for (int i = 0; i < mounts.Length; i++)
                {
                    Vector3 m = mounts[i];
                    if (!float.IsNaN(m.x) && !float.IsNaN(m.y)
                        && !float.IsNaN(m.z)
                        && !float.IsInfinity(m.x)
                        && !float.IsInfinity(m.y)
                        && !float.IsInfinity(m.z))
                    {
                        usable.Add(m);
                    }
                }
            }
            if (usable.Count == 0)
            {
                // v584 (Jesse): twin turrets share ONE top-centre
                // location or sit on the wings -- never front/rear.
                Vector3 topCentre = new Vector3(colliderCenter.x, roofY,
                    colliderCenter.z + (halfLen > 0.1f ? halfLen * 0.15f : 0f));
                return new Vector3[] { topCentre, topCentre };
            }
            Vector3 first = usable[0];
            for (int i = 1; i < usable.Count; i++)
            {
                if ((usable[i] - first).sqrMagnitude > 0.0025f)
                {
                    return NormalizeTwinTurretMounts(first, usable[i],
                        colliderCenter.x);
                }
            }
            Vector3 second;
            if (Mathf.Abs(first.x - colliderCenter.x) > 0.05f)
            {
                second = new Vector3(
                    2f * colliderCenter.x - first.x, first.y, first.z);
            }
            else
            {
                // Centreline mount: both turrets share it exactly.
                second = first;
            }
            return new Vector3[] { first, second };
        }

        /// <summary>v584 (Jesse): twin turrets either share one
        /// top-centre location or mount symmetrically on the wings.
        /// A genuine symmetric wing pair is kept verbatim; any
        /// other pair (front/rear centreline, one wing + centre,
        /// asymmetric heights) collapses to the higher mount
        /// snapped to the centreline, shared by both.</summary>
        public static Vector3[] NormalizeTwinTurretMounts(
            Vector3 a, Vector3 b, float centreX)
        {
            float ax = a.x - centreX;
            float bx = b.x - centreX;
            float sep = Mathf.Abs(ax - bx);
            float tol = Mathf.Max(0.25f, sep * 0.2f);
            bool wingPair = ax * bx < 0f
                && Mathf.Abs(ax) > 0.05f && Mathf.Abs(bx) > 0.05f
                && Mathf.Abs(ax + bx) <= tol
                && Mathf.Abs(a.y - b.y) <= tol
                && Mathf.Abs(a.z - b.z) <= tol;
            if (wingPair)
            {
                return new Vector3[] { a, b };
            }
            Vector3 top = a.y > b.y || (a.y == b.y && a.z >= b.z) ? a : b;
            Vector3 shared = new Vector3(centreX, top.y, top.z);
            return new Vector3[] { shared, shared };
        }

        /// <summary>Build #467 (Jesse): the mount for one
        /// fitted turret slot (0-based). Slots 1 and 2 sit on
        /// the hull's two proper mounts; every additional
        /// turret (slot 3+) mounts in the EXACT same spot as
        /// turret one or two, alternating — same position,
        /// same rotation, meshes sharing the spot, no offset.
        /// Callers pass PadTurretMounts output (length 2).</summary>
        public static Vector3 MountForTurretSlot(Vector3[] mounts,
            int slotIndex)
        {
            if (mounts == null || mounts.Length == 0)
            {
                return Vector3.zero;
            }
            if (mounts.Length >= 2)
            {
                // Explicit pairs bypass PadTurretMounts; apply the
                // same v584 rule here (centreline assumed x=0, or
                // the pair midpoint for offset hulls).
                float centreX = (mounts[0].x + mounts[1].x) * 0.5f;
                if (Mathf.Abs(mounts[0].x) < 0.2f
                    || Mathf.Abs(mounts[1].x) < 0.2f)
                {
                    centreX = 0f;
                }
                Vector3[] twin = NormalizeTwinTurretMounts(
                    mounts[0], mounts[1], centreX);
                int pair = slotIndex < 0 ? 0 : slotIndex % 2;
                return twin[pair];
            }
            return mounts[0];
        }

        /// <summary>
        /// Import-time sanitiser for one mod.json mount group
        /// (2026-12-03, build #58 — Jesse: "if a user or myself
        /// imports a mod that already has hardpoints, default to
        /// those hardpoints"). Called from ModManager.LoadDef, so
        /// the rule lives in the shared import path: a mod's own
        /// mounts are kept verbatim, and only groups the mod
        /// leaves empty get the computed defaults in
        /// Hardpoints.ForMod.
        ///
        /// Merge rule, per group: null or empty in mod.json means
        /// "no mounts defined" (returns null, ForMod derives the
        /// default). A defined entry is kept when all three
        /// components are finite and within +/-MaxMountRange
        /// metres (the same +/-50 m bound the Model Settings
        /// stepper clamps to); a bad entry is DROPPED and logged,
        /// never clamped — clamping a 10 km mount to 50 m would
        /// still be a garbage mount, while dropping it lets the
        /// default apply to that slot. Groups are capped at
        /// MaxMountsPerGroup entries (no vehicle needs more;
        /// extras are dropped and logged). When every entry is
        /// dropped the group returns null, so ForMod derives the
        /// computed default for that group only — the other
        /// groups keep the mod's mounts. Never throws: bad input
        /// degrades to defaults, it can never crash the import.
        /// </summary>
        public const float MaxMountRange = 50f;
        public const int MaxMountsPerGroup = 16;

        public static Vector3[] SanitizeModMounts(Vector3[] mounts,
            string modId, string groupName)
        {
            if (mounts == null || mounts.Length == 0)
            {
                return null;
            }
            System.Collections.Generic.List<Vector3> kept =
                new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i < mounts.Length; i++)
            {
                Vector3 mount = mounts[i];
                if (float.IsNaN(mount.x) || float.IsNaN(mount.y) || float.IsNaN(mount.z)
                    || float.IsInfinity(mount.x) || float.IsInfinity(mount.y) || float.IsInfinity(mount.z))
                {
                    Debug.LogWarning("[Hardpoints] Mod '" + modId + "' " + groupName
                        + "[" + i + "] is not a finite position (" + mount.ToString()
                        + "); dropped — the computed default applies to that slot.");
                    continue;
                }
                if (Mathf.Abs(mount.x) > MaxMountRange || Mathf.Abs(mount.y) > MaxMountRange
                    || Mathf.Abs(mount.z) > MaxMountRange)
                {
                    Debug.LogWarning("[Hardpoints] Mod '" + modId + "' " + groupName
                        + "[" + i + "] is out of range (" + mount.ToString()
                        + ", limit +/-" + MaxMountRange + " m); dropped — the computed default applies to that slot.");
                    continue;
                }
                if (kept.Count >= MaxMountsPerGroup)
                {
                    Debug.LogWarning("[Hardpoints] Mod '" + modId + "' " + groupName
                        + " has more than " + MaxMountsPerGroup + " mounts; entry [" + i
                        + "] and later ones are dropped.");
                    break;
                }
                kept.Add(mount);
            }
            return kept.Count > 0 ? kept.ToArray() : null;
        }
    }

    /// <summary>
    /// Hardpoint defaults. Built-ins get measured per-vehicle
    /// defaults in code (below); mod vehicles read mod.json when the
    /// fields are present and fall back to these derivations.
    ///
    /// MEASURED POSITIONS (Unity root space, metres):
    /// - Batmobile primaries are the twin-gun muzzles
    ///   (±0.55, 0.89, 2.12); the barrels sit on the front fenders
    ///   at y 0.89, tips z 2.12 (VehicleBuilder.AddBatmobileTwinGuns).
    ///   Roof measured from the Batmobile OBJ (scale 0.002853,
    ///   offset +0.6695): canopy peak y 1.34 at z +1.0, rear deck
    ///   y 0.86 at z -1.0..-2.0 — so turret slot 1 sits on the
    ///   canopy peak (0, 1.38, 1.0) and slot 2 on the rear deck
    ///   (0, 0.90, -1.5). Fly jets are the four measured underside
    ///   corners (floor 0.089 front / 0.128 rear, jets at y 0.06).
    /// - DeLorean roof y ≈ 1.22 (mesh 1.219 m tall): turrets at
    ///   (0, 1.24, 0.3) / (0, 1.24, -0.8) — estimates from the mesh
    ///   height, NOT slice-measured; the Shipbuilder can refine.
    /// - Duster canopy top 1.55 at z -0.3 (Part calls in
    ///   VehicleBuilder), rear deck top 1.0 at z -1.5.
    /// - Bulwark roof 2.11 at z 1.6, cargo-bed top 1.45 at z -1.2.
    /// - Mammoth cab/container top 2.5 (cab z 2.2, container z -1.4).
    /// </summary>
    public static class Hardpoints
    {
        public static HardpointSet ForVehicle(VehicleId id)
        {
            switch (id)
            {
                case VehicleId.Batmobile:
                    return new HardpointSet
                    {
                        // Twin-gun muzzles (barrel tips).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.55f, 0.89f, 2.12f),
                            new Vector3(-0.55f, 0.89f, 2.12f),
                        },
                        // Missile rails above the guns.
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.55f, 1.02f, 1.70f),
                            new Vector3(-0.55f, 1.02f, 1.70f),
                        },
                        // Slot 1 = canopy peak (EQUIPPED by default);
                        // slot 2 = rear deck (empty by default).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0f, 1.38f, 1.0f),
                            new Vector3(0f, 0.90f, -1.5f),
                        },
                        // Rear turbine housing (the blue exhaust disc
                        // sits at (0, 0.35, -2.70)).
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0f, 0.35f, -2.70f),
                        },
                        // Measured underside corners (jet centres).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-0.85f, 0.06f, 2.2f),
                            new Vector3(0.85f, 0.06f, 2.2f),
                            new Vector3(-0.85f, 0.06f, -2.2f),
                            new Vector3(0.85f, 0.06f, -2.2f),
                        },
                    };
                case VehicleId.Tumbler:
                    // 2026-12-02 build #51: Dark Knight Tumbler.
                    // All mounts measured from the converted OBJ
                    // (Arwing scale 1994.4448, builder scale
                    // 0.00231643 -> 2.838 W x 1.645 H x 4.62 L m;
                    // ground offset 0.8227 m; frontZ 2.31 m) the same
                    // way the Batmobile's were: twin-gun muzzles at
                    // the nose, missile rails above them, turrets on
                    // the canopy peak + rear deck, engine mount ON the
                    // rear jet nozzle face (jet centroid y 0.75 m,
                    // rear face z -2.26 m), underside corners from
                    // the spec dims (halfW 1.27, halfL 1.91).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.55f, 0.75f, 2.15f),
                            new Vector3(-0.55f, 0.75f, 2.15f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.55f, 0.95f, 1.70f),
                            new Vector3(-0.55f, 0.95f, 1.70f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0f, 1.45f, 0.9f),
                            new Vector3(0f, 0.95f, -1.5f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0f, 0.75f, -2.26f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-1.27f, 0.06f, 1.91f),
                            new Vector3(1.27f, 0.06f, 1.91f),
                            new Vector3(-1.27f, 0.06f, -1.91f),
                            new Vector3(1.27f, 0.06f, -1.91f),
                        },
                    };
                case VehicleId.RoboCopCar:
                    // 2026-12-10 build #323: RoboCop Car.
                    // All mounts measured from the converted OBJ
                    // (Arwing scale 1994.4448, builder scale
                    // 0.00240668 -> 2.125 W x 2.101 H x 4.80 L m;
                    // ground offset 1.0507 m; frontZ 2.40 m) the same
                    // way the Tumbler's were: twin-gun muzzles at
                    // the nose (hood height at the nose ~0.83 m),
                    // missile rails above them, turrets on the roof
                    // peak (roof ~1.73 m at the cabin) + rear deck
                    // (~1.43 m), engine mount ON the rear face low
                    // (z -2.35 m, just inside the -2.40 m tail),
                    // underside corners from the spec dims (halfW
                    // 1.06, halfL 2.40; ports inset to 0.85 / 2.20).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.55f, 0.80f, 2.15f),
                            new Vector3(-0.55f, 0.80f, 2.15f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.55f, 0.95f, 1.70f),
                            new Vector3(-0.55f, 0.95f, 1.70f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0f, 1.80f, 0.20f),
                            new Vector3(0f, 1.50f, -1.40f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0f, 0.30f, -2.35f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-0.85f, 0.06f, 2.20f),
                            new Vector3(0.85f, 0.06f, 2.20f),
                            new Vector3(-0.85f, 0.06f, -2.20f),
                            new Vector3(0.85f, 0.06f, -2.20f),
                        },
                    };
                case VehicleId.IronMan:
                    // 2026-12-11 build #364: Iron Man, prone flying
                    // pose. No hardpoints in the source model, so
                    // these are computed defaults measured from the
                    // converted OBJ (Arwing scale 1994.4448, builder
                    // scale 0.00343454 -> 3.00 W x 1.98 H x 6.85 L m;
                    // ground offset 0.991 m; frontZ 3.425 m): primary
                    // mounts at the hand repulsors (hands measured
                    // x +/-1.36..1.50, y ~0.36, z ~0.0), secondary
                    // mounts at the shoulders (z ~2.0, body x extent
                    // +/-1.18, top y 1.68), turrets on the back
                    // (peak y 1.98 at z 2.66) + hips, engine mounts
                    // ON the boot repulsors (feet measured centroids
                    // x -0.20/+0.22, sole points z -3.425, y 0.32),
                    // underside corners from the spec dims (halfW
                    // 1.50, halfL 3.425; ports inset to 1.20 / 2.80).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(1.45f, 0.40f, 0.0f),
                            new Vector3(-1.45f, 0.40f, 0.0f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.85f, 1.45f, 2.0f),
                            new Vector3(-0.85f, 1.45f, 2.0f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0f, 1.85f, 1.9f),
                            new Vector3(0f, 1.15f, -0.9f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.30f, 0.40f, -3.40f),
                            new Vector3(-0.30f, 0.40f, -3.40f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-1.20f, 0.06f, 2.80f),
                            new Vector3(1.20f, 0.06f, 2.80f),
                            new Vector3(-1.20f, 0.06f, -2.80f),
                            new Vector3(1.20f, 0.06f, -2.80f),
                        },
                    };
                case VehicleId.Ornithopter:
                    // 2026-12-13 build #382 (v374): Atreides
                    // Ornithopter. No hardpoints in the source
                    // model, so these are computed defaults
                    // measured from the converted OBJ (Arwing
                    // scale 1994.4448, builder scale 0.00601671
                    // -> 23.82 span x 3.60 H x 12.00 L m; ground
                    // offset 1.798 m; frontZ 6.0 m): primary
                    // mounts at the nose sides, secondary at
                    // the wing roots, turrets on the roof spine,
                    // engine mounts at the tail root, underside
                    // ports under the body (underside y ~0.88).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.85f, 2.20f, 5.20f),
                            new Vector3(-0.85f, 2.20f, 5.20f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(1.10f, 3.00f, 2.60f),
                            new Vector3(-1.10f, 3.00f, 2.60f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0f, 3.40f, 1.80f),
                            new Vector3(0f, 3.20f, -1.20f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.60f, 2.20f, -2.80f),
                            new Vector3(-0.60f, 2.20f, -2.80f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-0.80f, 0.88f, 3.50f),
                            new Vector3(0.80f, 0.88f, 3.50f),
                            new Vector3(-0.80f, 0.88f, -0.50f),
                            new Vector3(0.80f, 0.88f, -0.50f),
                        },
                    };
                case VehicleId.Ecto1:
                    // 2026-12-13 build #383 (v375): Ghostbusters
                    // Ecto-1. No hardpoints in the source model,
                    // so these are computed defaults measured
                    // from the converted OBJ (Arwing scale
                    // 1994.4448, builder scale 0.00343454 ->
                    // 3.12 W x 3.76 H incl. roof dish x 6.85 L m;
                    // body roof 2.44 m; ground offset 1.879 m;
                    // frontZ 3.425 m): primary mounts at the
                    // front fenders, secondary at the roof-rack
                    // sides, turrets on the roof spine, engine
                    // mounts at the tail, underside ports under
                    // the body corners.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(1.35f, 1.35f, 3.00f),
                            new Vector3(-1.35f, 1.35f, 3.00f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(1.20f, 2.60f, 0.80f),
                            new Vector3(-1.20f, 2.60f, 0.80f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0f, 2.55f, 1.60f),
                            new Vector3(0f, 2.55f, -1.40f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.70f, 0.65f, -3.35f),
                            new Vector3(-0.70f, 0.65f, -3.35f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-1.10f, 0.30f, 2.20f),
                            new Vector3(1.10f, 0.30f, 2.20f),
                            new Vector3(-1.10f, 0.30f, -2.20f),
                            new Vector3(1.10f, 0.30f, -2.20f),
                        },
                    };
                case VehicleId.Cybertruck:
                    // 2026-12-14 build #384 (v376): Cybertruck. No
                    // hardpoints in the source model, so these are
                    // computed defaults measured from the converted
                    // OBJ (Arwing scale 1994.4448, builder scale
                    // 0.00343454 -> 2.60 W x 2.20 H x 6.85 L m;
                    // ground offset 1.100 m; frontZ 3.425 m; roof
                    // apex y 2.20 at z 0.46, tail top y 1.67;
                    // wheel centres z 2.31 / -2.11, radius 0.55):
                    // primary mounts at the front fenders,
                    // secondary at the bed sides, turrets on the
                    // roof apex + bed slope, engine mounts at the
                    // tail, underside ports under the body corners.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(1.15f, 1.05f, 2.95f),
                            new Vector3(-1.15f, 1.05f, 2.95f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(1.20f, 1.65f, -1.70f),
                            new Vector3(-1.20f, 1.65f, -1.70f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0f, 2.24f, 0.45f),
                            new Vector3(0f, 1.90f, -1.90f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.70f, 0.65f, -3.35f),
                            new Vector3(-0.70f, 0.65f, -3.35f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-1.00f, 0.25f, 2.20f),
                            new Vector3(1.00f, 0.25f, 2.20f),
                            new Vector3(-1.00f, 0.25f, -2.20f),
                            new Vector3(1.00f, 0.25f, -2.20f),
                        },
                    };
                case VehicleId.MysteryMachine:
                    // 2026-12-14 build #385 (v377): computed defaults
                    // from converted bounds 3.02 W x 4.39 H x 6.85 L m.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(1.28f, 2.41f, 2.81f), new Vector3(-1.28f, 2.41f, 2.81f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.36f, 3.29f, -1.88f), new Vector3(-1.36f, 3.29f, -1.88f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 4.43f, 0.51f), new Vector3(0f, 4.04f, -1.88f) },
                        EngineMounts = new Vector3[] { new Vector3(0.83f, 1.54f, -3.32f), new Vector3(-0.83f, 1.54f, -3.32f) },
                        ExhaustPorts = new Vector3[] { new Vector3(-1.13f, 0.25f, 2.23f), new Vector3(1.13f, 0.25f, 2.23f), new Vector3(-1.13f, 0.25f, -2.23f), new Vector3(1.13f, 0.25f, -2.23f) },
                    };
                case VehicleId.JurassicJeep:
                    // 2026-12-14 build #385 (v377): computed defaults
                    // from converted bounds 3.28 W x 3.70 H x 6.85 L m.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(1.39f, 2.04f, 2.81f), new Vector3(-1.39f, 2.04f, 2.81f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.48f, 2.78f, -1.88f), new Vector3(-1.48f, 2.78f, -1.88f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 3.74f, 0.51f), new Vector3(0f, 3.40f, -1.88f) },
                        EngineMounts = new Vector3[] { new Vector3(0.90f, 1.29f, -3.32f), new Vector3(-0.90f, 1.29f, -3.32f) },
                        ExhaustPorts = new Vector3[] { new Vector3(-1.23f, 0.25f, 2.23f), new Vector3(1.23f, 0.25f, 2.23f), new Vector3(-1.23f, 0.25f, -2.23f), new Vector3(1.23f, 0.25f, -2.23f) },
                    };
                case VehicleId.JurassicExplorer:
                    // 2026-12-14 build #385 (v377): computed defaults
                    // from converted bounds 3.06 W x 2.81 H x 6.85 L m.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(1.30f, 1.55f, 2.81f), new Vector3(-1.30f, 1.55f, 2.81f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.38f, 2.11f, -1.88f), new Vector3(-1.38f, 2.11f, -1.88f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 2.85f, 0.51f), new Vector3(0f, 2.59f, -1.88f) },
                        EngineMounts = new Vector3[] { new Vector3(0.84f, 0.98f, -3.32f), new Vector3(-0.84f, 0.98f, -3.32f) },
                        ExhaustPorts = new Vector3[] { new Vector3(-1.15f, 0.25f, 2.23f), new Vector3(1.15f, 0.25f, 2.23f), new Vector3(-1.15f, 0.25f, -2.23f), new Vector3(1.15f, 0.25f, -2.23f) },
                    };
                case VehicleId.HummerH2Limo:
                    // 2026-12-14 build #385 (v377): computed defaults
                    // from converted bounds 2.18 W x 1.99 H x 10.00 L m.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(0.93f, 1.09f, 4.10f), new Vector3(-0.93f, 1.09f, 4.10f) },
                        SecondaryMounts = new Vector3[] { new Vector3(0.98f, 1.49f, -2.75f), new Vector3(-0.98f, 1.49f, -2.75f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 2.03f, 0.75f), new Vector3(0f, 1.83f, -2.75f) },
                        EngineMounts = new Vector3[] { new Vector3(0.60f, 0.70f, -4.85f), new Vector3(-0.60f, 0.70f, -4.85f) },
                        ExhaustPorts = new Vector3[] { new Vector3(-0.82f, 0.25f, 3.25f), new Vector3(0.82f, 0.25f, 3.25f), new Vector3(-0.82f, 0.25f, -3.25f), new Vector3(0.82f, 0.25f, -3.25f) },
                    };
                case VehicleId.HummerH2:
                    // 2026-12-14 build #385 (v377): computed defaults
                    // from converted bounds 3.78 W x 2.80 H x 6.85 L m.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(1.61f, 1.54f, 2.81f), new Vector3(-1.61f, 1.54f, 2.81f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.70f, 2.10f, -1.88f), new Vector3(-1.70f, 2.10f, -1.88f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 2.84f, 0.51f), new Vector3(0f, 2.58f, -1.88f) },
                        EngineMounts = new Vector3[] { new Vector3(1.04f, 0.98f, -3.32f), new Vector3(-1.04f, 0.98f, -3.32f) },
                        ExhaustPorts = new Vector3[] { new Vector3(-1.42f, 0.25f, 2.23f), new Vector3(1.42f, 0.25f, 2.23f), new Vector3(-1.42f, 0.25f, -2.23f), new Vector3(1.42f, 0.25f, -2.23f) },
                    };
                case VehicleId.CybertruckVariant:
                    // 2026-12-14 build #385 (v377): computed defaults
                    // from converted bounds 2.60 W x 2.20 H x 6.85 L m.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(1.10f, 1.21f, 2.81f), new Vector3(-1.10f, 1.21f, 2.81f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.17f, 1.65f, -1.88f), new Vector3(-1.17f, 1.65f, -1.88f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 2.24f, 0.51f), new Vector3(0f, 2.02f, -1.88f) },
                        EngineMounts = new Vector3[] { new Vector3(0.72f, 0.77f, -3.32f), new Vector3(-0.72f, 0.77f, -3.32f) },
                        ExhaustPorts = new Vector3[] { new Vector3(-0.98f, 0.25f, 2.23f), new Vector3(0.98f, 0.25f, 2.23f), new Vector3(-0.98f, 0.25f, -2.23f), new Vector3(0.98f, 0.25f, -2.23f) },
                    };
                case VehicleId.GadgetMobile1:
                    // 2026-12-14 build #386 (v378): computed defaults
                    // from converted bounds 3.50 W x 3.23 H x 6.85 L m.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(1.49f, 1.78f, 2.81f), new Vector3(-1.49f, 1.78f, 2.81f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.57f, 2.42f, -1.88f), new Vector3(-1.57f, 2.42f, -1.88f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 3.27f, 0.51f), new Vector3(0f, 2.97f, -1.88f) },
                        EngineMounts = new Vector3[] { new Vector3(0.96f, 1.13f, -3.32f), new Vector3(-0.96f, 1.13f, -3.32f) },
                        ExhaustPorts = new Vector3[] { new Vector3(-1.31f, 0.25f, 2.23f), new Vector3(1.31f, 0.25f, 2.23f), new Vector3(-1.31f, 0.25f, -2.23f), new Vector3(1.31f, 0.25f, -2.23f) },
                    };
                case VehicleId.GadgetMobile2:
                    // 2026-12-14 build #386 (v378): computed defaults
                    // from converted bounds 2.59 W x 2.01 H x 6.85 L m.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(1.10f, 1.11f, 2.81f), new Vector3(-1.10f, 1.11f, 2.81f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.17f, 1.51f, -1.88f), new Vector3(-1.17f, 1.51f, -1.88f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 2.05f, 0.51f), new Vector3(0f, 1.85f, -1.88f) },
                        EngineMounts = new Vector3[] { new Vector3(0.71f, 0.70f, -3.32f), new Vector3(-0.71f, 0.70f, -3.32f) },
                        ExhaustPorts = new Vector3[] { new Vector3(-0.97f, 0.25f, 2.23f), new Vector3(0.97f, 0.25f, 2.23f), new Vector3(-0.97f, 0.25f, -2.23f), new Vector3(0.97f, 0.25f, -2.23f) },
                    };
                case VehicleId.AlienFighterID4:
                    // 2026-12-14 build #388 (v380): mesh rotated 180 Y
                    // (flew backwards in v379). Mounts re-seated on the
                    // rotated hull: nose station z 6.15 is only +-3.88 m
                    // wide, rear z -4.12 +-4.96 m, fork-tip tail
                    // z -7.27 +-1.62 m; dorsal turret on the canopy
                    // centroid (z 0.60, top 4.98 m).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(3.55f, 0.85f, 6.15f), new Vector3(-3.55f, 0.85f, 6.15f) },
                        SecondaryMounts = new Vector3[] { new Vector3(4.55f, 2.45f, -4.12f), new Vector3(-4.55f, 2.45f, -4.12f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 5.03f, 0.60f), new Vector3(0f, 2.77f, -4.12f) },
                        EngineMounts = new Vector3[] { new Vector3(1.35f, 0.65f, -7.27f), new Vector3(-1.35f, 0.65f, -7.27f) },
                        ExhaustPorts = new Vector3[] { new Vector3(-4.20f, 0.25f, 4.88f), new Vector3(4.20f, 0.25f, 4.88f), new Vector3(-4.20f, 0.25f, -4.88f), new Vector3(4.20f, 0.25f, -4.88f) },
                    };
                case VehicleId.CityDestroyerID4:
                    // 2026-12-14 build #388 (v380): computed defaults
                    // from converted bounds 30.02 W x 1.42 H x 30.00 L m.
                    // Build #389 (381, Jesse: scale 10x): every mount
                    // x10 with the hull (300.2 x 14.2 x 300 m), same
                    // relative stations on the disc.
                    // Build #390 (382, Jesse: 5x again): every mount
                    // x5 more (1501 x 71 x 1500 m), same stations.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(2500.00f, 177.50f, 2750.00f), new Vector3(-2500.00f, 177.50f, 2750.00f) },
                        SecondaryMounts = new Vector3[] { new Vector3(3250.00f, 177.50f, -1500.00f), new Vector3(-3250.00f, 177.50f, -1500.00f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 362.50f, 0f), new Vector3(0f, 362.50f, -2500.00f) },
                        EngineMounts = new Vector3[] { new Vector3(1000.00f, 177.50f, -3550.00f), new Vector3(-1000.00f, 177.50f, -3550.00f) },
                        ExhaustPorts = new Vector3[] { new Vector3(-3000.00f, 87.50f, 2000.00f), new Vector3(3000.00f, 87.50f, 2000.00f), new Vector3(-3000.00f, 87.50f, -2000.00f), new Vector3(3000.00f, 87.50f, -2000.00f) },
                    };
                case VehicleId.DuneHarvester:
                    // 2026-12-14 build #389 (v381): computed defaults
                    // from converted bounds 29.87 W x 16.21 H x 36.00 L m
                    // (y from ground). Wide domed hull z -18..+3,
                    // narrow intake arm z +3..+18, mast top y 16.21
                    // at z +4..+8; primaries on the dome shoulders,
                    // turrets on the dome top (y ~11.9 at z -6,
                    // ~13.0 at z -14).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(11.00f, 8.50f, 1.00f), new Vector3(-11.00f, 8.50f, 1.00f) },
                        SecondaryMounts = new Vector3[] { new Vector3(10.50f, 9.50f, -11.00f), new Vector3(-10.50f, 9.50f, -11.00f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 12.00f, -6.00f), new Vector3(0f, 13.00f, -14.00f) },
                        EngineMounts = new Vector3[] { new Vector3(6.00f, 6.00f, -17.20f), new Vector3(-6.00f, 6.00f, -17.20f) },
                        ExhaustPorts = new Vector3[] { new Vector3(-12.00f, 1.20f, 2.00f), new Vector3(12.00f, 1.20f, 2.00f), new Vector3(-12.00f, 1.20f, -12.00f), new Vector3(12.00f, 1.20f, -12.00f) },
                    };
                case VehicleId.N8FlyingCar:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(1.10f, 0.72f, 2.81f), new Vector3(-1.10f, 0.72f, 2.81f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.22f, 0.85f, -1.88f), new Vector3(-1.22f, 0.85f, -1.88f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 1.32f, 0.51f), new Vector3(0f, 1.29f, -1.20f) },
                        EngineMounts = new Vector3[] { new Vector3(0.85f, 0.55f, -3.32f), new Vector3(-0.85f, 0.55f, -3.32f) },
                        ExhaustPorts = new Vector3[] { new Vector3(-1.10f, 0.25f, 2.23f), new Vector3(1.10f, 0.25f, 2.23f), new Vector3(-1.10f, 0.25f, -2.23f), new Vector3(1.10f, 0.25f, -2.23f) },
                    };
                case VehicleId.MenInBlackFlyingCar:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(0.95f, 0.75f, 2.90f), new Vector3(-0.95f, 0.75f, 2.90f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.00f, 1.00f, -2.40f), new Vector3(-1.00f, 1.00f, -2.40f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 2.05f, 0.30f), new Vector3(0f, 2.00f, -1.10f) },
                        EngineMounts = new Vector3[] { new Vector3(0.60f, 1.35f, -3.40f), new Vector3(-0.60f, 1.35f, -3.40f) },
                        ExhaustPorts = new Vector3[] { new Vector3(-0.60f, 1.35f, -3.42f), new Vector3(0.60f, 1.35f, -3.42f) },
                    };
                case VehicleId.ArmageddonShuttle:
                    // 2026-12-15 build #394 (v386): computed defaults (source GLB has no hardpoints) from converted bounds 19.32 W x 12.13 H x 30.00 L m, y from ground: primaries at the canards, secondaries on the delta wing, turrets on the fuselage spine (fin top y 12.13 aft), engines/exhaust at the five bells (centre + lower pair + OMS pair).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(3.60f, 3.20f, 7.00f), new Vector3(-3.60f, 3.20f, 7.00f) },
                        SecondaryMounts = new Vector3[] { new Vector3(7.00f, 2.00f, -6.50f), new Vector3(-7.00f, 2.00f, -6.50f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 5.95f, 2.00f), new Vector3(0f, 5.95f, -6.00f) },
                        EngineMounts = new Vector3[] { new Vector3(0f, 3.38f, -12.90f), new Vector3(1.36f, 1.27f, -12.90f), new Vector3(-1.36f, 1.27f, -12.90f), new Vector3(1.96f, 4.89f, -12.70f), new Vector3(-1.96f, 4.89f, -12.70f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0f, 3.38f, -13.00f), new Vector3(1.36f, 1.27f, -13.00f), new Vector3(-1.36f, 1.27f, -13.00f), new Vector3(1.96f, 4.89f, -12.80f), new Vector3(-1.96f, 4.89f, -12.80f) },
                    };
                case VehicleId.EnterpriseNCC1701:
                    // 2026-12-17 build #395 (v387): computed defaults (source GLB has no hardpoints) from converted bounds 69.12 W x 33.50 H x 150.00 L m, y from ground: primaries on the saucer underside front, secondaries on the saucer top, turrets aft of the bridge and on the secondary hull, engines/exhaust at the two nacelle aft caps (bussards are intakes, not exhausts).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(11.30f, 19.90f, 52.80f), new Vector3(-11.30f, 19.90f, 52.80f) },
                        SecondaryMounts = new Vector3[] { new Vector3(18.90f, 27.30f, 45.30f), new Vector3(-18.90f, 27.30f, 45.30f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 30.00f, 30.00f), new Vector3(0f, 11.20f, -45.00f) },
                        EngineMounts = new Vector3[] { new Vector3(21.90f, 28.00f, -74.00f), new Vector3(-21.90f, 28.00f, -74.00f) },
                        ExhaustPorts = new Vector3[] { new Vector3(21.90f, 28.00f, -75.50f), new Vector3(-21.90f, 28.00f, -75.50f) },
                    };
                case VehicleId.TmntTurtleVan:
                    // 2026-12-17 build #400 (v392): computed defaults (source GLB has no hardpoints), y from ground: primaries at the roof cannon tips, secondaries on the flanks, turrets on the shell roof, engines/exhaust at the twin rear pipes. Build #402 (Jesse: Turtle Van scale -50%): bounds halved to 2.215 W x 2.53 H x 3.425 L m, every coordinate halved with the mesh.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(0.575f, 2.275f, 1.55f), new Vector3(-0.575f, 2.275f, 1.55f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.025f, 1.70f, -0.60f), new Vector3(-1.025f, 1.70f, -0.60f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 2.175f, 0.60f), new Vector3(0f, 2.30f, -0.90f) },
                        EngineMounts = new Vector3[] { new Vector3(0.225f, 0.375f, -1.70f), new Vector3(-0.225f, 0.375f, -1.70f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0.225f, 0.375f, -1.725f), new Vector3(-0.225f, 0.375f, -1.725f) },
                    };
                case VehicleId.OptimusPrimeG1:
                    // 2026-12-17 build #400 (v392): computed defaults (source GLB has no hardpoints) from converted bounds 3.05 W x 4.61 H x 16.00 L m, y from ground: primaries on the cab roof front, secondaries on the trailer flanks, turrets on the trailer roof, engines/exhaust at the twin stack tops behind the cab.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(0.80f, 3.50f, 7.20f), new Vector3(-0.80f, 3.50f, 7.20f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.35f, 3.20f, 0.00f), new Vector3(-1.35f, 3.20f, 0.00f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 4.45f, 2.00f), new Vector3(0f, 4.45f, -5.00f) },
                        EngineMounts = new Vector3[] { new Vector3(0.75f, 3.75f, 5.55f), new Vector3(-0.75f, 3.75f, 5.55f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0.75f, 3.80f, 5.50f), new Vector3(-0.75f, 3.80f, 5.50f) },
                    };
                case VehicleId.OptimusPrimeMovie:
                    // 2026-12-17 build #400 (v392): computed defaults (source GLB has no hardpoints) from converted bounds 2.57 W x 3.46 H x 17.50 L m, y from ground: primaries on the cab roof front, secondaries on the trailer flanks, turrets on the trailer roof, engines/exhaust at the twin stack tops behind the cab.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(0.70f, 2.90f, 7.60f), new Vector3(-0.70f, 2.90f, 7.60f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.15f, 2.60f, 0.00f), new Vector3(-1.15f, 2.60f, 0.00f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 3.40f, 2.00f), new Vector3(0f, 3.40f, -5.50f) },
                        EngineMounts = new Vector3[] { new Vector3(0.96f, 3.40f, 6.62f), new Vector3(-0.96f, 3.40f, 6.62f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0.96f, 3.46f, 6.62f), new Vector3(-0.96f, 3.46f, 6.62f) },
                    };
                case VehicleId.BumblebeeClassicCamaro:
                    // 2026-12-17 build #400 (v392): computed defaults (source GLB has no hardpoints) from converted bounds 2.80 W x 1.93 H x 6.85 L m, y from ground: primaries on the front fenders, secondaries on the flanks, turrets on the roof, engines/exhaust at the twin rear pipes.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(0.95f, 1.15f, 2.60f), new Vector3(-0.95f, 1.15f, 2.60f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.30f, 1.00f, -0.60f), new Vector3(-1.30f, 1.00f, -0.60f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 1.95f, 0.40f), new Vector3(0f, 1.80f, -1.60f) },
                        EngineMounts = new Vector3[] { new Vector3(0.85f, 0.35f, -3.35f), new Vector3(-0.85f, 0.35f, -3.35f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0.85f, 0.35f, -3.45f), new Vector3(-0.85f, 0.35f, -3.45f) },
                    };
                case VehicleId.BumblebeeModernCamaro:
                    // 2026-12-17 build #400 (v392): computed defaults (source GLB has no hardpoints) from converted bounds 3.06 W x 2.01 H x 6.85 L m, y from ground: primaries on the front fenders, secondaries on the flanks, turrets on the roof, engines/exhaust at the dual rear tips.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(1.05f, 1.20f, 2.60f), new Vector3(-1.05f, 1.20f, 2.60f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.45f, 1.05f, -0.60f), new Vector3(-1.45f, 1.05f, -0.60f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 2.05f, 0.40f), new Vector3(0f, 1.90f, -1.60f) },
                        EngineMounts = new Vector3[] { new Vector3(0.95f, 0.35f, -3.35f), new Vector3(-0.95f, 0.35f, -3.35f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0.95f, 0.35f, -3.45f), new Vector3(-0.95f, 0.35f, -3.45f) },
                    };
                case VehicleId.KnightRiderKitt:
                    // 2026-12-17 build #401 (v393): computed defaults (source GLB has no hardpoints) from converted bounds 2.68 W x 1.78 H x 6.85 L m, y from ground: primaries on the front fenders, secondaries on the flanks, turrets on the roof, engines/exhaust at the twin rear pipes.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(0.95f, 1.05f, 2.70f), new Vector3(-0.95f, 1.05f, 2.70f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.25f, 0.95f, -0.60f), new Vector3(-1.25f, 0.95f, -0.60f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 1.82f, 0.30f), new Vector3(0f, 1.65f, -1.70f) },
                        EngineMounts = new Vector3[] { new Vector3(0.80f, 0.32f, -3.35f), new Vector3(-0.80f, 0.32f, -3.35f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0.80f, 0.32f, -3.45f), new Vector3(-0.80f, 0.32f, -3.45f) },
                    };
                case VehicleId.GreenHornetCar:
                    // 2026-12-17 build #401 (v393): computed defaults (source GLB has no hardpoints) from converted bounds 3.01 W x 2.11 H x 6.85 L m, y from ground: primaries at the twin hood guns, secondaries on the flanks, turrets on the roof, engines/exhaust at the twin rear pipes.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(0.70f, 1.68f, 2.45f), new Vector3(-0.70f, 1.68f, 2.45f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.40f, 1.05f, -0.40f), new Vector3(-1.40f, 1.05f, -0.40f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 2.15f, 0.10f), new Vector3(0f, 1.95f, -1.90f) },
                        EngineMounts = new Vector3[] { new Vector3(0.85f, 0.35f, -3.30f), new Vector3(-0.85f, 0.35f, -3.30f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0.85f, 0.35f, -3.40f), new Vector3(-0.85f, 0.35f, -3.40f) },
                    };
                case VehicleId.MadMaxInterceptor:
                    // 2026-12-17 build #401 (v393): computed defaults (source GLB has no hardpoints) from converted bounds 3.02 W x 2.12 H x 6.85 L m, y from ground: primaries on the front fenders, secondaries on the flanks, turrets on the roof, engines/exhaust at the twin rear pipes.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(1.05f, 1.30f, 2.20f), new Vector3(-1.05f, 1.30f, 2.20f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.40f, 1.00f, -0.40f), new Vector3(-1.40f, 1.00f, -0.40f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 2.15f, -0.60f), new Vector3(0f, 1.95f, -2.10f) },
                        EngineMounts = new Vector3[] { new Vector3(0.70f, 0.32f, -3.25f), new Vector3(-0.70f, 0.32f, -3.25f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0.70f, 0.32f, -3.42f), new Vector3(-0.70f, 0.32f, -3.42f) },
                    };
                case VehicleId.GeneralLee:
                    // 2026-12-17 build #401 (v393): computed defaults (source GLB has no hardpoints) from converted bounds 2.63 W x 1.85 H x 6.85 L m, y from ground: primaries on the front fenders, secondaries on the flanks, turrets on the roof, engines/exhaust at the twin rear pipes.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(1.00f, 1.25f, 2.20f), new Vector3(-1.00f, 1.25f, 2.20f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.25f, 0.95f, -0.40f), new Vector3(-1.25f, 0.95f, -0.40f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 1.88f, -0.60f), new Vector3(0f, 1.70f, -2.10f) },
                        EngineMounts = new Vector3[] { new Vector3(0.65f, 0.30f, -3.25f), new Vector3(-0.65f, 0.30f, -3.25f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0.65f, 0.30f, -3.42f), new Vector3(-0.65f, 0.30f, -3.42f) },
                    };
                case VehicleId.MuttCuttsVan:
                    // 2026-12-17 build #401 (v393): computed defaults (source GLB has no hardpoints) from converted bounds 3.63 W x 3.30 H x 6.85 L m, y from ground: primaries on the front fenders, secondaries on the flanks, turrets on the roof, engines/exhaust at the twin rear pipes.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(1.45f, 1.50f, 2.20f), new Vector3(-1.45f, 1.50f, 2.20f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.75f, 1.60f, -0.50f), new Vector3(-1.75f, 1.60f, -0.50f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 3.35f, -0.80f), new Vector3(0f, 3.20f, -2.20f) },
                        EngineMounts = new Vector3[] { new Vector3(0.80f, 0.45f, -3.25f), new Vector3(-0.80f, 0.45f, -3.25f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0.80f, 0.45f, -3.42f), new Vector3(-0.80f, 0.45f, -3.42f) },
                    };
                case VehicleId.LightningMcQueen:
                    // 2026-12-17 build #401 (v393): computed defaults (source GLB has no hardpoints) from converted bounds 3.42 W x 2.21 H x 6.85 L m, y from ground: primaries on the front fenders, secondaries on the flanks, turrets on the roof, engines/exhaust at the twin rear pipes.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(1.35f, 1.05f, 2.20f), new Vector3(-1.35f, 1.05f, 2.20f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.65f, 1.00f, -0.50f), new Vector3(-1.65f, 1.00f, -0.50f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 2.25f, -0.80f), new Vector3(0f, 2.05f, -2.20f) },
                        EngineMounts = new Vector3[] { new Vector3(0.70f, 0.35f, -3.25f), new Vector3(-0.70f, 0.35f, -3.25f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0.70f, 0.35f, -3.42f), new Vector3(-0.70f, 0.35f, -3.42f) },
                    };
                case VehicleId.CloudCutter:
                    // 2026-12-18 build #412: computed defaults (source GLB has no hardpoints) from converted bounds 4.78 W x 1.60 H x 6.85 L m, y from ground: primaries on the front wing roots, secondaries toward the wingtips, turrets on the canopy spine, engines/exhaust at the twin rear ports.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(1.55f, 0.85f, 1.90f), new Vector3(-1.55f, 0.85f, 1.90f) },
                        SecondaryMounts = new Vector3[] { new Vector3(2.20f, 0.95f, -0.40f), new Vector3(-2.20f, 0.95f, -0.40f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 1.62f, 0.20f), new Vector3(0f, 1.35f, -1.90f) },
                        EngineMounts = new Vector3[] { new Vector3(0.55f, 0.55f, -3.30f), new Vector3(-0.55f, 0.55f, -3.30f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0.55f, 0.55f, -3.45f), new Vector3(-0.55f, 0.55f, -3.45f) },
                    };
                case VehicleId.JamesBondLotusEsprit:
                    // 2026-12-23 build #497 (v489): computed defaults (source GLB has no hardpoints) from rebuilt bounds 4.22 W (fin tip to fin tip) x 1.77 H x 7.45 L m, y from ground: primaries on the front fenders, secondaries on the flanks, turrets on the roof/rear deck, engines/exhaust at the prop tubes.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(0.95f, 1.00f, 2.70f), new Vector3(-0.95f, 1.00f, 2.70f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.50f, 0.85f, -0.60f), new Vector3(-1.50f, 0.85f, -0.60f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 1.85f, 0.10f), new Vector3(0f, 1.45f, -1.90f) },
                        EngineMounts = new Vector3[] { new Vector3(0.70f, 0.34f, -3.80f), new Vector3(-0.70f, 0.34f, -3.80f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0.70f, 0.34f, -3.95f), new Vector3(-0.70f, 0.34f, -3.95f) },
                    };
                case VehicleId.JamesBondLotusEspritOriginal:
                    // 2026-12-23 build #498 (v490): computed defaults (source GLB has no hardpoints) from original bounds 4.37 W x 2.32 H x 7.45 L m, y from ground: primaries on the front fenders, secondaries on the flanks, turrets on the roof/rear deck, engines/exhaust at the rear.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(0.95f, 1.15f, 2.70f), new Vector3(-0.95f, 1.15f, 2.70f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.60f, 0.95f, -0.60f), new Vector3(-1.60f, 0.95f, -0.60f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 2.35f, 0.10f), new Vector3(0f, 1.80f, -1.90f) },
                        EngineMounts = new Vector3[] { new Vector3(0.70f, 0.34f, -3.95f), new Vector3(-0.70f, 0.34f, -3.95f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0.70f, 0.34f, -4.10f), new Vector3(-0.70f, 0.34f, -4.10f) },
                    };
                case VehicleId.GreenRangerCar:
                    // v581: computed defaults (source GLB has no hardpoints) from converted bounds 2.9674 W x 2.0053 H x 6.85 L m, y from ground: primaries on the front fenders, secondaries on the flanks, turrets on the roof/rear deck below the wings, engines/exhaust at the rear.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(1.05f, 1.05f, 2.35f), new Vector3(-1.05f, 1.05f, 2.35f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.42f, 0.95f, -0.60f), new Vector3(-1.42f, 0.95f, -0.60f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 1.75f, -0.20f), new Vector3(0f, 1.55f, -2.00f) },
                        EngineMounts = new Vector3[] { new Vector3(0.65f, 0.35f, -3.30f), new Vector3(-0.65f, 0.35f, -3.30f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0.65f, 0.35f, -3.45f), new Vector3(-0.65f, 0.35f, -3.45f) },
                    };
                case VehicleId.RedRangerCar:
                    // v581: computed defaults (source GLB has no hardpoints) from converted bounds 3.1451 W x 1.7862 H x 6.85 L m, y from ground: primaries on the front fenders, secondaries on the flanks, turrets on the roof/rear deck, engines/exhaust at the rear.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(1.10f, 0.95f, 2.35f), new Vector3(-1.10f, 0.95f, 2.35f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.50f, 0.85f, -0.60f), new Vector3(-1.50f, 0.85f, -0.60f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 1.84f, -0.30f), new Vector3(0f, 1.45f, -2.10f) },
                        EngineMounts = new Vector3[] { new Vector3(0.70f, 0.32f, -3.30f), new Vector3(-0.70f, 0.32f, -3.30f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0.70f, 0.32f, -3.45f), new Vector3(-0.70f, 0.32f, -3.45f) },
                    };
                case VehicleId.MurraysTruck:
                    // v602: computed defaults (source GLB has no hardpoints) from converted bounds 2.2683 W x 3.0575 H x 8.5 L m, y from ground: primaries on the cab front fenders, secondaries on the box flanks, turrets on the box roof front/rear, engines/exhaust at the rear.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(0.95f, 1.35f, 3.85f), new Vector3(-0.95f, 1.35f, 3.85f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.15f, 1.50f, 0f), new Vector3(-1.15f, 1.50f, 0f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 3.15f, 1.80f), new Vector3(0f, 3.15f, -3.20f) },
                        EngineMounts = new Vector3[] { new Vector3(0.70f, 0.55f, -4.10f), new Vector3(-0.70f, 0.55f, -4.10f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0.70f, 0.55f, -4.30f), new Vector3(-0.70f, 0.55f, -4.30f) },
                    };
                case VehicleId.BillysBlueCamaro:
                    // v603: computed defaults (source GLB has no hardpoints) from converted bounds 2.769 W x 1.857 H x 6.85 L m, y from ground: primaries on the front fenders, secondaries on the flanks, turrets on the roof front/rear, engines/exhaust at the rear.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(1.15f, 1.05f, 3.10f), new Vector3(-1.15f, 1.05f, 3.10f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.40f, 0.95f, 0.20f), new Vector3(-1.40f, 0.95f, 0.20f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 1.95f, 0.60f), new Vector3(0f, 1.95f, -1.70f) },
                        EngineMounts = new Vector3[] { new Vector3(0.65f, 0.45f, -3.30f), new Vector3(-0.65f, 0.45f, -3.30f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0.65f, 0.45f, -3.50f), new Vector3(-0.65f, 0.45f, -3.50f) },
                    };
                case VehicleId.SurferBoyPizzaVan:
                    // v601: computed defaults (source GLB has no hardpoints) from converted bounds 3.5925 W x 4.0775 H (incl. roof sign) x 6.85 L m, y from ground: primaries on the front fenders, secondaries on the flanks, turrets on the front/rear roof clear of the sign, engines/exhaust at the rear.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(1.40f, 1.50f, 2.60f), new Vector3(-1.40f, 1.50f, 2.60f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.65f, 1.40f, -0.50f), new Vector3(-1.65f, 1.40f, -0.50f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 3.15f, 1.80f), new Vector3(0f, 3.15f, -2.80f) },
                        EngineMounts = new Vector3[] { new Vector3(0.70f, 0.60f, -3.30f), new Vector3(-0.70f, 0.60f, -3.30f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0.70f, 0.60f, -3.45f), new Vector3(-0.70f, 0.60f, -3.45f) },
                    };
                case VehicleId.JimHopperPoliceBlazer:
                    // v600: computed defaults (source GLB has no hardpoints) from converted bounds 3.6175 W x 3.0936 H x 6.85 L m, y from ground: primaries on the front fenders, secondaries on the flanks, turrets on the rear roof (light bar forward), engines/exhaust at the rear.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(1.25f, 1.35f, 2.35f), new Vector3(-1.25f, 1.35f, 2.35f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.50f, 1.20f, -0.60f), new Vector3(-1.50f, 1.20f, -0.60f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 3.10f, -1.20f), new Vector3(0f, 3.10f, -2.60f) },
                        EngineMounts = new Vector3[] { new Vector3(0.70f, 0.45f, -3.30f), new Vector3(-0.70f, 0.45f, -3.30f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0.70f, 0.45f, -3.45f), new Vector3(-0.70f, 0.45f, -3.45f) },
                    };
                case VehicleId.OscarMayerWienermobile:
                    // 2026-12-19 build #415: computed defaults (source GLB has no hardpoints) from converted bounds 3.74 W x 3.56 H x 8.23 L m, y from ground: primaries on the front bun flanks, secondaries on the mid flanks, turrets on the wiener roof, engines/exhaust at the twin rear bun pipes.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(1.55f, 1.35f, 3.00f), new Vector3(-1.55f, 1.35f, 3.00f) },
                        SecondaryMounts = new Vector3[] { new Vector3(1.85f, 1.60f, 0.20f), new Vector3(-1.85f, 1.60f, 0.20f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 3.45f, -1.20f), new Vector3(0f, 3.60f, -3.00f) },
                        EngineMounts = new Vector3[] { new Vector3(0.80f, 0.80f, -4.00f), new Vector3(-0.80f, 0.80f, -4.00f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0.80f, 0.80f, -4.12f), new Vector3(-0.80f, 0.80f, -4.12f) },
                    };
                case VehicleId.XWingT65B:
                    // 2026-12-20 build #445 (v437): computed defaults (source GLB has no hardpoints) measured from the converted mesh, bounds 10.59 W x 4.09 H x 12.50 L m, y from ground: primaries at the four wingtip laser-cannon tips, secondaries at the fuselage torpedo tubes, turrets on the spine (0 turret slots), engines/exhaust at the four pink rear engine quads.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(5.03f, 3.83f, 2.74f), new Vector3(-5.03f, 3.83f, 2.74f), new Vector3(5.03f, 0.26f, 2.74f), new Vector3(-5.03f, 0.26f, 2.74f) },
                        SecondaryMounts = new Vector3[] { new Vector3(0.70f, 1.90f, 3.60f), new Vector3(-0.70f, 1.90f, 3.60f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 3.30f, -1.80f), new Vector3(0f, 2.70f, -3.80f) },
                        EngineMounts = new Vector3[] { new Vector3(1.23f, 3.30f, -6.20f), new Vector3(-1.23f, 3.30f, -6.20f), new Vector3(1.23f, 0.80f, -6.20f), new Vector3(-1.23f, 0.80f, -6.20f) },
                        ExhaustPorts = new Vector3[] { new Vector3(1.23f, 3.30f, -6.35f), new Vector3(-1.23f, 3.30f, -6.35f), new Vector3(1.23f, 0.80f, -6.35f), new Vector3(-1.23f, 0.80f, -6.35f) },
                    };
                case VehicleId.TieFighter:
                    // 2026-12-20 build #445 (v437): computed defaults (source GLB has no hardpoints) measured from the converted mesh, bounds 8.00 W x 8.35 H x 7.20 L m, y from ground: primaries at the twin red chin-cannon tips, secondaries on the ball flanks, turrets on the top hatch (0 turret slots), engines/exhaust at the twin rear ion engines on the ball.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(0.41f, 3.33f, 1.63f), new Vector3(-0.41f, 3.33f, 1.63f) },
                        SecondaryMounts = new Vector3[] { new Vector3(0.80f, 3.60f, 1.20f), new Vector3(-0.80f, 3.60f, 1.20f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 5.80f, 0f), new Vector3(0f, 5.60f, -0.80f) },
                        EngineMounts = new Vector3[] { new Vector3(0.60f, 4.18f, -1.60f), new Vector3(-0.60f, 4.18f, -1.60f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0.60f, 4.18f, -1.75f), new Vector3(-0.60f, 4.18f, -1.75f) },
                    };
                case VehicleId.VoidDragonBossShip:
                    // Build #416: computed defaults from converted bounds; primaries at the guns below the head, secondaries at the eyes, turrets on the back, exhaust at the tail fork.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[] { new Vector3(22.55f, 7.0f, 185.05f), new Vector3(-22.55f, 7.0f, 185.05f) },
                        SecondaryMounts = new Vector3[] { new Vector3(33.4f, 57.75f, 180.55f), new Vector3(-33.4f, 57.75f, 180.55f) },
                        TurretMounts = new Vector3[] { new Vector3(0f, 150f, 25f), new Vector3(0f, 140f, -90f) },
                        EngineMounts = new Vector3[] { new Vector3(0f, 67f, -218.9f) },
                        ExhaustPorts = new Vector3[] { new Vector3(0f, 67f, -222.5f) },
                    };
                case VehicleId.Batpod:
                    // 2026-12-02 build #53: Batpod.
                    // All mounts measured from the converted OBJ
                    // (Arwing scale 1994.4448, builder scale
                    // 0.00120334 -> 0.656 W x 0.636 H x 2.4 L m;
                    // ground offset 0.3178 m; frontZ 1.20 m) the same
                    // way the Tumbler's were, in-game coords (y from
                    // the ground = OBJ y + 0.3178): twin-gun muzzles
                    // at the front fork cannon tips (OBJ (±0.21,
                    // -0.05, 1.15)), missile rails on the fork body
                    // above them, turrets on the engine top (highest
                    // point, OBJ y 0.318 at z -0.30) + mid-body,
                    // engine mount on the engine's rear face
                    // (z -0.70, behind the engine block, ahead of the
                    // rear wheel at z -0.85), underside corners from
                    // the spec dims (halfW 0.25, halfL 0.75).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.21f, 0.27f, 1.15f),
                            new Vector3(-0.21f, 0.27f, 1.15f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.15f, 0.42f, 0.95f),
                            new Vector3(-0.15f, 0.42f, 0.95f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0f, 0.64f, -0.30f),
                            new Vector3(0f, 0.60f, 0.35f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0f, 0.30f, -0.70f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-0.25f, 0.06f, 0.75f),
                            new Vector3(0.25f, 0.06f, 0.75f),
                            new Vector3(-0.25f, 0.06f, -0.75f),
                            new Vector3(0.25f, 0.06f, -0.75f),
                        },
                    };
                case VehicleId.TumblerRigged:
                    // 2026-12-02 build #54: second Tumbler.
                    // All mounts measured from the converted OBJ
                    // (Arwing scale 1994.4448, builder scale
                    // 0.00311314 -> 3.875 W x 2.002 H x 6.209 L m;
                    // ground offset 1.0008 m; frontZ 3.10 m) the
                    // same way the first Tumbler's were, in-game
                    // coords (y from the ground = OBJ y + 1.0008):
                    // twin-gun muzzles at the nose, missile rails
                    // above them, turrets on the canopy peak + rear
                    // deck, engine mount ON the rear jet nozzle
                    // face (jet centroid y 1.03 m, rear face z
                    // -3.10 m), underside corners from the spec
                    // dims (halfW 1.79, halfL 2.70). The mount
                    // fractions match the first Tumbler's exactly
                    // (primary z 93% of frontZ, turret y 88% of
                    // height, engine y 52% of height) — the two
                    // Tumblers are the same vehicle shape, and the
                    // Arkham Knight DLC model is simply bigger
                    // (6.21 m vs 4.62 m) and wider (3.88 m vs
                    // 2.84 m) than the Gravity Jack model.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.55f, 0.91f, 2.89f),
                            new Vector3(-0.55f, 0.91f, 2.89f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.55f, 1.16f, 2.30f),
                            new Vector3(-0.55f, 1.16f, 2.30f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0f, 1.76f, 1.21f),
                            new Vector3(0f, 1.16f, -2.02f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0f, 1.03f, -3.04f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-1.79f, 0.06f, 2.70f),
                            new Vector3(1.79f, 0.06f, 2.70f),
                            new Vector3(-1.79f, 0.06f, -2.70f),
                            new Vector3(1.79f, 0.06f, -2.70f),
                        },
                    };
                case VehicleId.TumblerTracks:
                    // 2026-12-03 build #55: Tumbler + Tank Tracks.
                    // All mounts measured from the converted OBJ
                    // (Arwing scale 1994.4448, builder scale
                    // 0.00231643 -> 2.492 W x 1.599 H x 4.62 L m;
                    // ground offset 0.7995 m; frontZ 2.31 m) the
                    // same way the first Tumbler's were, in-game
                    // coords (y from the ground = OBJ y + 0.7995):
                    // twin-gun muzzles at the nose (nose tip centre
                    // y 0.35..0.60 at z 2.1..2.2, mounts just inside
                    // the nose face at 2.12); missile rails on the
                    // front roof (roof 1.08 m at z 1.2, mounts just
                    // under it at 1.05); first turret on the cabin
                    // peak (1.31 m at z 0.5..0.8), second on the
                    // rear deck (1.28 m at z -1.4..-1.6); engine
                    // mount ON the rear face (rearmost centre z
                    // -2.00 m, face y 0.29..1.38 m, mount just
                    // inside at -1.97); underside corners from the
                    // spec dims (halfW 1.25, halfL 1.91, same halfL
                    // as the first Tumbler so the ports stay under
                    // the body).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.55f, 0.55f, 2.12f),
                            new Vector3(-0.55f, 0.55f, 2.12f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.55f, 1.05f, 1.20f),
                            new Vector3(-0.55f, 1.05f, 1.20f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0f, 1.28f, 0.65f),
                            new Vector3(0f, 1.25f, -1.50f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0f, 0.75f, -1.97f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-1.25f, 0.06f, 1.91f),
                            new Vector3(1.25f, 0.06f, 1.91f),
                            new Vector3(-1.25f, 0.06f, -1.91f),
                            new Vector3(1.25f, 0.06f, -1.91f),
                        },
                    };
                case VehicleId.TumblerCanon:
                    // 2026-12-03 build #56: Tumbler + Canon.
                    // All mounts measured from the converted OBJ
                    // (Arwing scale 1994.4448, builder scale
                    // 0.00231643 -> 2.472 W x 1.635 H x 4.62 L m;
                    // ground offset 0.8175 m; frontZ 2.31 m) the
                    // same way the first Tumbler's were, in-game
                    // coords (y from the ground = OBJ y + 0.8175):
                    // the primary IS the cannon — a single centre
                    // mount at the muzzle (barrel centre y 1.53 m,
                    // muzzle face z 2.31 m, mount just inside at
                    // 2.28); the nose hood is low (0.78 m at
                    // z 1.6..1.8), so the missile rails sit on the
                    // front roof beside the barrel (roof 1.40 m at
                    // z 1.0..1.5) instead of above the nose; the
                    // first turret is the cannon pivot (0, 1.50,
                    // 0.7) on the barrel's breech, the second on
                    // the rear deck (roof 1.26..1.40 m at z -1.5);
                    // engine mount ON the rear nozzle face
                    // (rearmost centre z -2.15 m, nozzle block y
                    // 0.30..1.09 m); underside corners from the
                    // spec dims (halfW 1.24, halfL 1.91, same
                    // halfL as the first Tumbler so the ports stay
                    // under the body).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0f, 1.53f, 2.28f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.55f, 1.15f, 1.20f),
                            new Vector3(-0.55f, 1.15f, 1.20f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0f, 1.50f, 0.70f),
                            new Vector3(0f, 1.30f, -1.50f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0f, 0.75f, -2.12f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-1.24f, 0.06f, 1.91f),
                            new Vector3(1.24f, 0.06f, 1.91f),
                            new Vector3(-1.24f, 0.06f, -1.91f),
                            new Vector3(1.24f, 0.06f, -1.91f),
                        },
                    };
                case VehicleId.DeLorean:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.45f, 0.75f, 2.1f),
                            new Vector3(-0.45f, 0.75f, 2.1f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.45f, 0.95f, 1.6f),
                            new Vector3(-0.45f, 0.95f, 1.6f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0f, 1.24f, 0.3f),
                            new Vector3(0f, 1.24f, -0.8f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0f, 0.6f, -2.1f),
                        },
                        // Measured from the DeLorean OBJ (floor 0.116
                        // front / 0.212 rear; jets at y 0.06 / 0.142).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-0.65f, 0.06f, 1.6f),
                            new Vector3(0.65f, 0.06f, 1.6f),
                            new Vector3(-0.65f, 0.142f, -1.6f),
                            new Vector3(0.65f, 0.142f, -1.6f),
                        },
                    };
                case VehicleId.Duster:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.5f, 0.9f, 2.25f),
                            new Vector3(-0.5f, 0.9f, 2.25f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.5f, 1.1f, 1.6f),
                            new Vector3(-0.5f, 1.1f, 1.6f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0f, 1.58f, -0.3f),
                            new Vector3(0f, 1.03f, -1.5f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0f, 0.9f, -2.15f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-0.60f, 0.32f, 1.35f),
                            new Vector3(0.60f, 0.32f, 1.35f),
                            new Vector3(-0.60f, 0.32f, -1.35f),
                            new Vector3(0.60f, 0.32f, -1.35f),
                        },
                    };
                case VehicleId.Bulwark:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.6f, 1.1f, 3.15f),
                            new Vector3(-0.6f, 1.1f, 3.15f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.6f, 1.35f, 2.2f),
                            new Vector3(-0.6f, 1.35f, 2.2f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0f, 2.14f, 1.6f),
                            new Vector3(0f, 1.48f, -1.2f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0f, 0.9f, -2.75f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-0.70f, 0.40f, 1.8f),
                            new Vector3(0.70f, 0.40f, 1.8f),
                            new Vector3(-0.70f, 0.40f, -1.8f),
                            new Vector3(0.70f, 0.40f, -1.8f),
                        },
                    };
                case VehicleId.VoidCarrierV2:
                    return new HardpointSet
                    {
                        // Twin-gun muzzles at the bow beak (measured:
                        // body-local (+/-0.30, -0.20, 3.15)).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.30f, 1.58f, 3.15f),
                            new Vector3(-0.30f, 1.58f, 3.15f),
                        },
                        // Missile rails above the guns, slightly back.
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.30f, 1.90f, 2.70f),
                            new Vector3(-0.30f, 1.90f, 2.70f),
                        },
                        // Slot 1 = bridge top (body-local (0, 1.78, 2.08));
                        // slot 2 = dorsal spine mid-ship (body-local (0, 0.45, 0)).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0f, 3.55f, 2.08f),
                            new Vector3(0f, 2.23f, 0f),
                        },
                        // Stern engine mount (body-local (0, -0.40, -3.25)).
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0f, 1.38f, -3.25f),
                        },
                        // Underside jets under the broad stern hull
                        // (underside there spans X +/-1.10, body-local
                        // Y -1.42..-1.21, i.e. root Y 0.35..0.56).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-0.85f, 0.30f, -1.0f),
                            new Vector3(0.85f, 0.30f, -1.0f),
                            new Vector3(-0.85f, 0.30f, -1.5f),
                            new Vector3(0.85f, 0.30f, -1.5f),
                        },
                    };
                case VehicleId.SCVulture:
                case VehicleId.SCVultureEmber:
                case VehicleId.SCVultureJade:
                case VehicleId.SCVultureShadow:
                case VehicleId.SCVultureGhost:
                    return new HardpointSet
                    {
                        // 6 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.5400f, 1.9900f),
                            new Vector3(0.2600f, 0.5000f, 1.3100f),
                            new Vector3(-0.2900f, 0.5000f, 1.3100f),
                            new Vector3(0.2600f, 0.4300f, 1.3100f),
                            new Vector3(-0.2900f, 0.4300f, 1.3100f),
                            new Vector3(2.7600f, 0.9900f, 0.6100f),
                        },
                        // 0 missile mounts (none found — empty array; missiles fall back to the muzzle).
                        SecondaryMounts = new Vector3[]
                        {
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 2.2000f, 0.0000f),
                            new Vector3(0.0000f, 2.0500f, -1.3800f),
                        },
                        // 4 engine mounts.
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(-0.2800f, 1.0000f, -2.2200f),
                            new Vector3(0.6100f, 1.0100f, -2.3200f),
                            new Vector3(-0.6000f, 1.0100f, -2.3200f),
                            new Vector3(0.2800f, 1.0000f, -2.2200f),
                        },
                        // 4 underside jets, one per engine mount.
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-0.2800f, 0.0600f, -2.2200f),
                            new Vector3(0.6100f, 0.0600f, -2.3200f),
                            new Vector3(-0.6000f, 0.0600f, -2.3200f),
                            new Vector3(0.2800f, 0.0600f, -2.2200f),
                        },
                    };
                case VehicleId.SCEagle:
                    return new HardpointSet
                    {
                        // 6 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(-0.2800f, 1.7400f, 1.9700f),
                            new Vector3(0.3100f, 1.7400f, 1.9700f),
                            new Vector3(-0.0000f, 1.7900f, 1.7700f),
                            new Vector3(-0.0000f, 0.7200f, 1.1600f),
                            new Vector3(2.1700f, 0.8600f, 0.9200f),
                            new Vector3(-2.1700f, 0.8600f, 0.9200f),
                        },
                        // 0 missile mounts (none found — empty array; missiles fall back to the muzzle).
                        SecondaryMounts = new Vector3[]
                        {
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 2.4700f, 0.0000f),
                            new Vector3(0.0000f, 2.2900f, -1.3800f),
                        },
                        // 4 engine mounts.
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(-0.3700f, 1.2600f, -2.7700f),
                            new Vector3(0.9000f, 1.4400f, -1.9600f),
                            new Vector3(0.9100f, 1.0600f, -1.9600f),
                            new Vector3(0.3700f, 1.2600f, -2.7700f),
                        },
                        // 4 underside jets, one per engine mount.
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-0.3700f, 0.0600f, -2.7700f),
                            new Vector3(0.9000f, 0.0600f, -1.9600f),
                            new Vector3(0.9100f, 0.0600f, -1.9600f),
                            new Vector3(0.3700f, 0.0600f, -2.7700f),
                        },
                    };
                case VehicleId.SCCobra:
                    return new HardpointSet
                    {
                        // 6 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(-0.4900f, 0.7100f, 3.4800f),
                            new Vector3(0.4800f, 0.7100f, 3.4800f),
                            new Vector3(0.0000f, 0.9300f, 3.4400f),
                            new Vector3(-1.7300f, 0.9200f, 2.5000f),
                            new Vector3(1.7300f, 0.9200f, 2.5000f),
                            new Vector3(-6.1900f, 0.8200f, 0.0300f),
                        },
                        // 1 missile mounts.
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.3500f, 0.3100f),
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 2.2000f, 0.0000f),
                            new Vector3(0.0000f, 2.0500f, -1.5000f),
                        },
                        // 4 engine mounts.
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.5100f, 1.6100f, -3.0400f),
                            new Vector3(2.9000f, 0.6100f, -2.0500f),
                            new Vector3(-2.8800f, 0.6100f, -2.0500f),
                            new Vector3(-0.5200f, 1.5900f, -3.0400f),
                        },
                        // 4 underside jets, one per engine mount.
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.5100f, 0.0600f, -3.0400f),
                            new Vector3(2.9000f, 0.0600f, -2.0500f),
                            new Vector3(-2.8800f, 0.0600f, -2.0500f),
                            new Vector3(-0.5200f, 0.0600f, -3.0400f),
                        },
                    };
                case VehicleId.SCManta:
                    return new HardpointSet
                    {
                        // 6 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.5700f, 2.4000f),
                            new Vector3(-0.3600f, 1.3000f, 2.1000f),
                            new Vector3(0.4000f, 1.3000f, 2.1000f),
                            new Vector3(-2.5600f, 1.1100f, 0.6300f),
                            new Vector3(2.5600f, 1.1100f, 0.6300f),
                            new Vector3(3.0000f, 1.0900f, 0.3900f),
                        },
                        // 0 missile mounts (none found — empty array; missiles fall back to the muzzle).
                        SecondaryMounts = new Vector3[]
                        {
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 2.2500f, 0.0000f),
                            new Vector3(0.0000f, 2.1000f, -1.5000f),
                        },
                        // 4 engine mounts.
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.7000f, 1.0900f, -2.7100f),
                            new Vector3(1.6500f, 1.3700f, -2.4400f),
                            new Vector3(-1.6500f, 1.3800f, -2.4400f),
                            new Vector3(-0.7100f, 1.1200f, -2.7100f),
                        },
                        // 4 underside jets, one per engine mount.
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.7000f, 0.0600f, -2.7100f),
                            new Vector3(1.6500f, 0.0600f, -2.4400f),
                            new Vector3(-1.6500f, 0.0600f, -2.4400f),
                            new Vector3(-0.7100f, 0.0600f, -2.7100f),
                        },
                    };
                case VehicleId.SCBlackSwan:
                    return new HardpointSet
                    {
                        // 6 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(-0.2700f, 0.2200f, 3.0700f),
                            new Vector3(0.2400f, 0.2200f, 3.0700f),
                            new Vector3(-0.7500f, 0.9500f, 2.7500f),
                            new Vector3(-0.7500f, 0.4400f, 2.7500f),
                            new Vector3(0.7500f, 0.4100f, 2.7500f),
                            new Vector3(0.7500f, 0.9200f, 2.7500f),
                        },
                        // 1 missile mounts.
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(-0.0000f, 1.3100f, 0.0100f),
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 2.4600f, 0.0000f),
                            new Vector3(0.0000f, 2.2900f, -1.5000f),
                        },
                        // 1 engine mounts (stern default — no Engine GOs in the prefab).
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.3100f, -2.8500f),
                        },
                        // 2 underside jets, one per engine mount (ESTIMATED stern pair — no Engine GOs in the prefab).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-1.5100f, 0.0600f, -2.1000f),
                            new Vector3(1.5100f, 0.0600f, -2.1000f),
                        },
                    };
                case VehicleId.SCViper:
                    return new HardpointSet
                    {
                        // 6 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.2500f, 0.2000f, 3.5000f),
                            new Vector3(-0.2800f, 0.2000f, 3.5000f),
                            new Vector3(-2.6700f, 0.7500f, 1.6000f),
                            new Vector3(2.6500f, 0.7500f, 1.6000f),
                            new Vector3(2.3500f, 0.5500f, 1.3100f),
                            new Vector3(-2.3500f, 0.5500f, 1.3100f),
                        },
                        // 3 missile mounts.
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(-0.0000f, 0.8300f, 0.4400f),
                            new Vector3(1.8800f, 0.4900f, -0.1500f),
                            new Vector3(-1.8800f, 0.4900f, -0.1500f),
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.4300f, 0.0000f),
                            new Vector3(0.0000f, 1.3300f, -1.5000f),
                        },
                        // 4 engine mounts.
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(-0.4900f, 1.1500f, -2.9600f),
                            new Vector3(-0.8400f, 0.6300f, -1.3000f),
                            new Vector3(0.0100f, 0.6900f, -2.7800f),
                            new Vector3(0.4900f, 1.1500f, -2.9600f),
                        },
                        // 4 underside jets, one per engine mount.
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-0.4900f, 0.0600f, -2.9600f),
                            new Vector3(-0.8400f, 0.0600f, -1.3000f),
                            new Vector3(0.0100f, 0.0600f, -2.7800f),
                            new Vector3(0.4900f, 0.0600f, -2.9600f),
                        },
                    };
                case VehicleId.SCPretorian:
                    return new HardpointSet
                    {
                        // 6 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.0100f, 0.9400f, 4.3300f),
                            new Vector3(-0.0000f, 2.1900f, 2.6900f),
                            new Vector3(1.1300f, 1.6600f, 1.8800f),
                            new Vector3(-1.1300f, 1.6600f, 1.8800f),
                            new Vector3(-1.8200f, 0.8400f, 1.2400f),
                            new Vector3(1.8200f, 0.8400f, 1.2400f),
                        },
                        // 0 missile mounts (none found — empty array; missiles fall back to the muzzle).
                        SecondaryMounts = new Vector3[]
                        {
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 2.1800f, 0.0000f),
                            new Vector3(0.0000f, 2.0300f, -1.7500f),
                        },
                        // 2 engine mounts (measured 2026-12-01: the stern-centre
                        // default floated 1.69 m off the hull — the real engines
                        // are the two rear side pods, X +/-2.40, root Y 1.37, Z -3.45).
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(-2.4000f, 1.3700f, -3.4500f),
                            new Vector3(2.4000f, 1.3700f, -3.4500f),
                        },
                        // 2 underside jets, one per engine mount (ESTIMATED stern pair — no Engine GOs in the prefab).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-1.4000f, 0.0600f, -2.4500f),
                            new Vector3(1.4000f, 0.0600f, -2.4500f),
                        },
                    };
                case VehicleId.SCCaesar:
                    return new HardpointSet
                    {
                        // 4 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.3600f, 0.3900f, 4.2700f),
                            new Vector3(-0.4000f, 0.4100f, 4.2700f),
                            new Vector3(1.9700f, 1.0800f, 1.4600f),
                            new Vector3(-1.9700f, 1.0800f, 1.4500f),
                        },
                        // 3 missile mounts.
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(-0.0000f, 1.8500f, -0.0000f),
                            new Vector3(3.0900f, 1.0500f, -0.5700f),
                            new Vector3(-3.0900f, 1.0500f, -0.5700f),
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 2.2200f, 0.0000f),
                            new Vector3(0.0000f, 2.0600f, -1.7500f),
                        },
                        // 2 engine mounts.
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(1.8000f, 1.0800f, -3.2600f),
                            new Vector3(-1.7900f, 1.0600f, -3.2600f),
                        },
                        // 2 underside jets, one per engine mount.
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.8000f, 0.0600f, -3.2600f),
                            new Vector3(-1.7900f, 0.0600f, -3.2600f),
                        },
                    };
                case VehicleId.SCTriad:
                case VehicleId.SCTriadGold:
                    return new HardpointSet
                    {
                        // 6 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.6000f, 1.4500f, 4.8100f),
                            new Vector3(-0.6200f, 1.4500f, 4.8100f),
                            new Vector3(0.0200f, 4.7300f, 4.4700f),
                            new Vector3(0.7400f, 2.4200f, 3.9300f),
                            new Vector3(-0.8100f, 2.4300f, 3.8100f),
                            new Vector3(-3.1300f, 0.9400f, 1.3200f),
                        },
                        // 1 missile mounts.
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 3.5400f, 2.0600f),
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 7.7300f, 0.0000f),
                            new Vector3(0.0000f, 7.1600f, -1.7500f),
                        },
                        // 1 engine mounts (stern default — no Engine GOs in the prefab).
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 3.9400f, -3.3500f),
                        },
                        // 2 underside jets, one per engine mount (ESTIMATED stern pair — no Engine GOs in the prefab).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-2.5100f, 0.0600f, -2.4500f),
                            new Vector3(2.5100f, 0.0600f, -2.4500f),
                        },
                    };
                case VehicleId.SCQuad:
                case VehicleId.SCQuadAzure:
                case VehicleId.SCQuadCrimson:
                case VehicleId.SCQuadGold:
                case VehicleId.SCQuadJade:
                    return new HardpointSet
                    {
                        // 6 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.5400f, 1.5500f, 5.0200f),
                            new Vector3(-0.6000f, 1.5500f, 5.0200f),
                            new Vector3(0.5400f, 1.5500f, 4.8300f),
                            new Vector3(-0.6000f, 1.5500f, 4.8300f),
                            new Vector3(-0.0000f, 1.3600f, 4.5300f),
                            new Vector3(-3.1900f, 4.2200f, 2.1600f),
                        },
                        // 1 missile mounts.
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(-0.0000f, 3.6300f, 1.6900f),
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 5.9900f, 0.0000f),
                            new Vector3(0.0000f, 5.5600f, -1.7500f),
                        },
                        // 1 engine mounts (stern default — no Engine GOs in the prefab).
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 3.0700f, -3.3500f),
                        },
                        // 2 underside jets, one per engine mount (ESTIMATED stern pair — no Engine GOs in the prefab).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-2.6400f, 0.0600f, -2.4500f),
                            new Vector3(2.6400f, 0.0600f, -2.4500f),
                        },
                    };
                case VehicleId.SCApocalypse:
                    return new HardpointSet
                    {
                        // 6 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(-1.5300f, 0.9400f, 0.9300f),
                            new Vector3(1.4600f, 0.9400f, 0.9300f),
                            new Vector3(2.0700f, 0.8400f, -0.3600f),
                            new Vector3(-2.0700f, 0.8400f, -0.3600f),
                            new Vector3(-2.3200f, 0.8400f, -0.4800f),
                            new Vector3(2.3200f, 0.8400f, -0.5000f),
                        },
                        // 1 missile mounts.
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(-0.0000f, 1.3300f, -0.9700f),
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(-0.0000f, 1.3200f, -2.1800f),
                            new Vector3(0.0000f, 1.6000f, -2.0000f),
                        },
                        // 2 engine mounts.
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(1.4900f, 0.7600f, -3.5000f),
                            new Vector3(-1.4800f, 0.7600f, -3.5000f),
                        },
                        // 2 underside jets, one per engine mount.
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.4900f, 0.0600f, -3.5000f),
                            new Vector3(-1.4800f, 0.0600f, -3.5000f),
                        },
                    };
                case VehicleId.SCGodzilla:
                case VehicleId.SCGodzillaSolar:
                case VehicleId.SCGodzillaVerdant:
                    return new HardpointSet
                    {
                        // 6 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(-0.2200f, 0.4400f, 4.7000f),
                            new Vector3(0.2200f, 0.4400f, 4.7000f),
                            new Vector3(-1.1500f, 0.8400f, 3.8300f),
                            new Vector3(1.1500f, 0.8400f, 3.8300f),
                            new Vector3(3.1700f, 0.4000f, 2.3800f),
                            new Vector3(-3.1700f, 0.4000f, 2.3800f),
                        },
                        // 1 missile mounts.
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.9700f, 1.7900f),
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (game's Turret GOs).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.6500f, 3.6600f),
                            new Vector3(-1.6000f, 1.1900f, 1.1800f),
                        },
                        // 1 engine mounts (stern default — no Engine GOs in the prefab).
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.4100f, -4.1000f),
                        },
                        // 2 underside jets, one per engine mount (ESTIMATED stern pair — no Engine GOs in the prefab).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-1.6200f, 0.0600f, -2.9700f),
                            new Vector3(1.6200f, 0.0600f, -2.9700f),
                        },
                    };
                case VehicleId.SCRodan:
                case VehicleId.SCRodanSolar:
                case VehicleId.SCRodanCopper:
                    return new HardpointSet
                    {
                        // 6 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(-2.5000f, 1.2200f, 2.4200f),
                            new Vector3(2.5700f, 1.4500f, 2.3300f),
                            new Vector3(2.5700f, 0.8600f, 2.3300f),
                            new Vector3(2.5500f, 1.4500f, 2.0500f),
                            new Vector3(2.5500f, 0.8600f, 2.0500f),
                            new Vector3(0.3100f, 0.2000f, -1.9700f),
                        },
                        // 1 missile mounts.
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(-0.0000f, 1.7500f, 2.1600f),
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.2000f, -0.5900f),
                            new Vector3(0.0000f, 2.5600f, -2.1200f),
                        },
                        // 1 engine mounts (stern default — no Engine GOs in the prefab).
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.4500f, -4.1000f),
                        },
                        // 2 underside jets, one per engine mount (ESTIMATED stern pair — no Engine GOs in the prefab).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-1.6400f, 0.0600f, -2.9700f),
                            new Vector3(1.6400f, 0.0600f, -2.9700f),
                        },
                    };
                case VehicleId.SCGidorah:
                    return new HardpointSet
                    {
                        // 6 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(-0.0100f, 0.2500f, 4.1300f),
                            new Vector3(3.2600f, 0.9100f, 2.4500f),
                            new Vector3(-3.4600f, 0.8800f, 2.3900f),
                            new Vector3(-3.4800f, 0.8700f, 2.3800f),
                            new Vector3(3.2600f, 0.8800f, 2.3600f),
                            new Vector3(2.9800f, 0.9300f, 2.2200f),
                        },
                        // 1 missile mounts.
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(-0.0000f, 0.9000f, 2.6400f),
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(-0.0000f, 1.5400f, 0.6100f),
                            new Vector3(0.0000f, 2.3200f, -2.1200f),
                        },
                        // 2 engine mounts (measured 2026-12-01: the stern-centre
                        // default floated 0.78 m off the hull — the real engines
                        // are the two rearmost top cylinders, X +/-2.38, root Y 2.11, Z -4.23).
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(-2.3800f, 2.1100f, -4.2300f),
                            new Vector3(2.3800f, 2.1100f, -4.2300f),
                        },
                        // 2 underside jets, one per engine mount (ESTIMATED stern pair — no Engine GOs in the prefab).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-1.4600f, 0.0600f, -2.9700f),
                            new Vector3(1.4600f, 0.0600f, -2.9700f),
                        },
                    };
                case VehicleId.SCRhino:
                case VehicleId.SCRhinoCrimson:
                case VehicleId.SCRhinoJade:
                    return new HardpointSet
                    {
                        // 2 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(-0.0000f, 2.0900f, 0.9700f),
                            new Vector3(-0.0000f, 2.0200f, -4.1100f),
                        },
                        // 0 missile mounts (none found — empty array; missiles fall back to the muzzle).
                        SecondaryMounts = new Vector3[]
                        {
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 2.0200f, 0.0000f),
                            new Vector3(0.0000f, 1.8800f, -2.7500f),
                        },
                        // 1 engine mounts (stern default — no Engine GOs in the prefab).
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.0900f, -5.3500f),
                        },
                        // 2 underside jets, one per engine mount (ESTIMATED stern pair — no Engine GOs in the prefab).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-2.1200f, 0.0600f, -3.8500f),
                            new Vector3(2.1200f, 0.0600f, -3.8500f),
                        },
                    };
                case VehicleId.SCBronto:
                case VehicleId.SCBrontoGold:
                    return new HardpointSet
                    {
                        // 4 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(-0.0300f, 1.8600f, 2.6700f),
                            new Vector3(-3.7300f, 0.6900f, 1.2700f),
                            new Vector3(3.7300f, 0.6900f, 1.2700f),
                            new Vector3(-0.0300f, 1.7800f, -3.9100f),
                        },
                        // 0 missile mounts (none found — empty array; missiles fall back to the muzzle).
                        SecondaryMounts = new Vector3[]
                        {
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.8300f, 0.0000f),
                            new Vector3(0.0000f, 1.7000f, -3.2500f),
                        },
                        // 1 engine mounts (stern default — no Engine GOs in the prefab).
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.9900f, -6.3500f),
                        },
                        // 2 underside jets, one per engine mount (ESTIMATED stern pair — no Engine GOs in the prefab).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-1.8200f, 0.0600f, -4.5500f),
                            new Vector3(1.8200f, 0.0600f, -4.5500f),
                        },
                    };
                case VehicleId.SCMule:
                case VehicleId.SCMuleSlate:
                    return new HardpointSet
                    {
                        // 1 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(-0.0300f, 2.4400f, -5.1700f),
                        },
                        // 0 missile mounts (none found — empty array; missiles fall back to the muzzle).
                        SecondaryMounts = new Vector3[]
                        {
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 2.4100f, 0.0000f),
                            new Vector3(0.0000f, 2.2400f, -3.2500f),
                        },
                        // 1 engine mounts (stern default — no Engine GOs in the prefab).
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.2800f, -6.3500f),
                        },
                        // 2 underside jets, one per engine mount (ESTIMATED stern pair — no Engine GOs in the prefab).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-1.7900f, 0.0600f, -4.5500f),
                            new Vector3(1.7900f, 0.0600f, -4.5500f),
                        },
                    };
                case VehicleId.SCMech:
                    return new HardpointSet
                    {
                        // 4 gun muzzles (prow flanks + upper prow, measured from the mesh).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(-0.9500f, -0.2000f, 9.2000f),
                            new Vector3(0.9500f, -0.2000f, 9.2000f),
                            new Vector3(-1.6000f, 0.6000f, 8.0000f),
                            new Vector3(1.6000f, 0.6000f, 8.0000f),
                        },
                        // 1 missile mount (dorsal spine, measured).
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.6900f, 0.5000f),
                        },
                        // Slot 1 = dorsal mid-ship (highest centreline point),
                        // slot 2 = dorsal rear (measured — no Turret GOs in the source).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.8700f, -1.6500f),
                            new Vector3(0.0000f, 1.5500f, -7.0000f),
                        },
                        // 6 engine mounts (4 central bank + 2 side pods, measured from the rear face).
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(-1.0000f, 2.8625f, -9.7700f),
                            new Vector3(1.0000f, 2.8625f, -9.7700f),
                            new Vector3(-2.0000f, 2.8625f, -9.7700f),
                            new Vector3(2.0000f, 2.8625f, -9.7700f),
                            new Vector3(-6.0000f, 4.3625f, -8.5500f),
                            new Vector3(6.0000f, 4.3625f, -8.5500f),
                            new Vector3(-6.0000f, 1.1925f, -8.5500f),
                            new Vector3(6.0000f, 1.1925f, -8.5500f),
                        },
                        // 6 underside jets, one per engine mount.
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-1.0000f, 0.0600f, -9.8500f),
                            new Vector3(1.0000f, 0.0600f, -9.8500f),
                            new Vector3(-2.0000f, 0.0600f, -9.8500f),
                            new Vector3(2.0000f, 0.0600f, -9.8500f),
                            new Vector3(-6.0000f, 0.0600f, -8.5500f),
                            new Vector3(6.0000f, 0.0600f, -8.5500f),
                        },
                    };
                case VehicleId.BatwingFlash:
                    // 2026-12-01 Jesse ships: mounts measured from the mesh
                    // (mod.json / ships.json values, root space).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.4212f, 0.2699f, 2.9211f),
                            new Vector3(-0.4212f, 0.2699f, 2.9211f),
                            new Vector3(-3.3603f, 0.2338f, 2.8850f),
                            new Vector3(3.3603f, 0.2338f, 2.8850f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(-0.9356f, 0.3120f, 0.7762f),
                            new Vector3(0.9867f, 0.3120f, 0.8514f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(-0.7431f, 0.3932f, -2.6383f),
                            new Vector3(0.7431f, 0.3932f, -2.6383f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(-1.8080f, 0.4173f, -0.6318f),
                            new Vector3(1.8080f, 0.4173f, -0.6318f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-1.8080f, 0.0600f, -0.6318f),
                            new Vector3(1.8080f, 0.0600f, -0.6318f),
                        },
                    };
                case VehicleId.BatwingArkhamAsylum:
                    // 2026-12-01 Jesse ships: mounts measured from the mesh
                    // (mod.json / ships.json values, root space).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.1023f, 0.4631f, 2.0758f),
                            new Vector3(-0.1023f, 0.4631f, 2.0758f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.1023f, 0.2947f, 2.0758f),
                            new Vector3(-0.1023f, 0.2947f, 2.0758f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(-0.7671f, 0.6918f, -2.4458f),
                            new Vector3(0.7671f, 0.6918f, -2.4458f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(1.5704f, 0.5925f, -1.6486f),
                            new Vector3(-1.5704f, 0.5925f, -1.6486f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.5704f, 0.0600f, -1.6486f),
                            new Vector3(-1.5704f, 0.0600f, -1.6486f),
                        },
                    };
                case VehicleId.BatwingBatplane1985:
                    // 2026-12-01 Jesse ships: mounts measured from the mesh
                    // (mod.json / ships.json values, root space).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(1.1672f, 0.2980f, -0.0090f),
                            new Vector3(-1.1672f, 0.2980f, -0.0090f),
                            new Vector3(0.0000f, 0.2619f, 2.9903f),
                            new Vector3(-2.1540f, 0.2980f, -0.5686f),
                            new Vector3(2.1540f, 0.2980f, -0.5686f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(-1.6757f, 0.2860f, -0.3339f),
                            new Vector3(1.6757f, 0.2860f, -0.3339f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(-0.1594f, 0.2679f, -2.2593f),
                            new Vector3(0.1594f, 0.2679f, -2.2593f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(-0.4543f, 0.4514f, 0.0241f),
                            new Vector3(0.4543f, 0.4514f, 0.0241f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-0.4543f, 0.0600f, 0.0241f),
                            new Vector3(0.4543f, 0.0600f, 0.0241f),
                        },
                    };
                case VehicleId.BatwingShadowbot:
                    // 2026-12-01 Jesse ships: mounts measured from the mesh
                    // (mod.json / ships.json values, root space).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.5030f, 0.0119f, 2.5111f),
                            new Vector3(-0.5030f, 0.0119f, 2.5111f),
                            new Vector3(-2.9358f, 0.7706f, -1.2865f),
                            new Vector3(2.9358f, 0.7706f, -1.2865f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(-2.9358f, 0.4654f, -1.2865f),
                            new Vector3(2.9358f, 0.4654f, -1.2865f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.2200f, -2.7173f),
                            new Vector3(0.0000f, 1.2200f, -1.7173f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(1.8390f, 1.1664f, -2.0575f),
                            new Vector3(-1.8390f, 1.1664f, -2.0575f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.8390f, 0.0600f, -2.0575f),
                            new Vector3(-1.8390f, 0.0600f, -2.0575f),
                        },
                    };
                case VehicleId.BatwingTAS:
                    // 2026-12-01 Jesse ships: mounts measured from the mesh
                    // (mod.json / ships.json values, root space).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.3069f, 0.3318f, 2.3766f),
                            new Vector3(-0.3069f, 0.3318f, 2.3766f),
                            new Vector3(-0.2497f, 0.1332f, 0.5957f),
                            new Vector3(0.2497f, 0.1332f, 0.5957f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.1203f, 0.2867f, 1.5583f),
                            new Vector3(-0.1203f, 0.2867f, 1.5583f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.2084f, -1.4621f),
                            new Vector3(0.0000f, 0.2084f, -0.4621f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(-1.2274f, 0.2927f, -0.3159f),
                            new Vector3(1.2274f, 0.2927f, -0.3159f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-1.2274f, 0.0600f, -0.3159f),
                            new Vector3(1.2274f, 0.0600f, -0.3159f),
                        },
                    };
                case VehicleId.BatwingForever:
                    // 2026-12-01 Jesse ships: mounts measured from the mesh
                    // (mod.json / ships.json values, root space).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.3369f, 0.0495f, 1.8321f),
                            new Vector3(-0.3369f, 0.0495f, 1.8321f),
                            new Vector3(-1.0439f, 0.1788f, 2.0607f),
                            new Vector3(1.0439f, 0.1788f, 2.0607f),
                            new Vector3(-1.0740f, 0.1367f, 2.9903f),
                            new Vector3(1.1041f, 0.1367f, 2.9602f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.1457f, 1.6937f),
                            new Vector3(-0.4813f, 0.3383f, -0.0030f),
                            new Vector3(0.4813f, 0.3383f, -0.0030f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.5037f, -0.9386f),
                            new Vector3(0.0000f, 0.5037f, 0.0614f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(-1.2936f, 0.2992f, -0.0812f),
                            new Vector3(1.3056f, 0.2992f, -0.0812f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-1.2936f, 0.0600f, -0.0812f),
                            new Vector3(1.3056f, 0.0600f, -0.0812f),
                        },
                    };
                case VehicleId.BatwingJLCrisis:
                    // 2026-12-01 Jesse ships: mounts measured from the mesh
                    // (mod.json / ships.json values, root space).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.2410f, 0.4400f, 2.3253f),
                            new Vector3(-0.2410f, 0.4400f, 2.3253f),
                            new Vector3(-2.3253f, 0.1358f, 2.8494f),
                            new Vector3(2.3253f, 0.1358f, 2.8494f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.2653f, 1.8012f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.4400f, -2.1626f),
                            new Vector3(0.0000f, 0.4400f, -1.1626f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(-0.9578f, 0.4280f, -0.3012f),
                            new Vector3(0.9578f, 0.4280f, -0.3012f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-0.9578f, 0.0600f, -0.3012f),
                            new Vector3(0.9578f, 0.0600f, -0.3012f),
                        },
                    };
                case VehicleId.BatwingTDKR:
                    // 2026-12-01 Jesse ships: mounts measured from the mesh
                    // (mod.json / ships.json values, root space).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.4724f, 1.0900f, 2.5878f),
                            new Vector3(-0.4724f, 1.0900f, 2.5878f),
                            new Vector3(-0.6379f, 1.3759f, 1.8265f),
                            new Vector3(0.6379f, 1.3759f, 1.8265f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(-0.2197f, 1.1000f, 2.5878f),
                            new Vector3(0.2197f, 0.8643f, 2.5878f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 2.2052f, 0.9000f),
                            new Vector3(0.0000f, 1.5400f, -1.2000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.7914f, 1.9506f, 0.4393f),
                            new Vector3(-0.7914f, 1.9506f, 0.4393f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.7914f, 0.0600f, 0.4393f),
                            new Vector3(-0.7914f, 0.0600f, 0.4393f),
                        },
                    };
                case VehicleId.BatwingArkhamKnight:
                    // 2026-12-01 Jesse ships: mounts measured from the mesh
                    // (mod.json / ships.json values, root space).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(1.0531f, 0.3479f, 1.1273f),
                            new Vector3(-1.0093f, 0.3479f, 1.1273f),
                            new Vector3(2.0870f, 0.4999f, 0.2372f),
                            new Vector3(-2.0432f, 0.4999f, 0.2372f),
                            new Vector3(0.4724f, 0.3045f, 2.8369f),
                            new Vector3(-0.4286f, 0.3045f, 2.8369f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(1.9134f, 0.5080f, 0.3403f),
                            new Vector3(-1.8696f, 0.5080f, 0.3403f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0219f, 0.5948f, -0.8293f),
                            new Vector3(0.0219f, 0.5948f, 0.1707f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(-1.4842f, 0.8065f, -0.1428f),
                            new Vector3(1.5280f, 0.8065f, -0.1428f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-1.4842f, 0.0600f, -0.1428f),
                            new Vector3(1.5280f, 0.0600f, -0.1428f),
                        },
                    };
                case VehicleId.Batwing1989:
                    // 2026-12-01 Jesse ships: mounts measured from the mesh
                    // (mod.json / ships.json values, root space).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.5352f, 0.7999f, 1.9760f),
                            new Vector3(-0.5352f, 0.7999f, 1.9760f),
                            new Vector3(-1.8971f, 0.6936f, 2.1304f),
                            new Vector3(1.8971f, 0.6936f, 2.1304f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(-0.3087f, 0.3402f, -0.3945f),
                            new Vector3(0.3087f, 0.3402f, -0.3945f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.2401f, 0.8137f, -2.0343f),
                            new Vector3(0.3774f, 0.8137f, -1.9451f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(2.2676f, 0.7313f, 0.0206f),
                            new Vector3(-2.2676f, 0.7313f, 0.0206f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(2.2676f, 0.0600f, 0.0206f),
                            new Vector3(-2.2676f, 0.0600f, 0.0206f),
                        },
                    };
                case VehicleId.InnerspaceXForm:
                    // 2026-12-01 Jesse ships: mounts measured from the mesh
                    // (mod.json / ships.json values, root space).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(1.9266f, 0.4865f, 0.4774f),
                            new Vector3(-1.9266f, 0.4865f, 0.4774f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.3172f, 2.9153f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.9944f, -2.3093f),
                            new Vector3(0.4707f, 0.9876f, -2.5158f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(1.3950f, 0.8353f, -1.0734f),
                            new Vector3(-1.3984f, 0.8353f, -1.0734f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.3950f, 0.0600f, -1.0734f),
                            new Vector3(-1.3984f, 0.0600f, -1.0734f),
                        },
                    };
                case VehicleId.StarFury:
                    // 2026-12-01 Jesse ships: mounts measured from the mesh
                    // (mod.json / ships.json values, root space).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.1535f, 2.3700f, 3.0015f),
                            new Vector3(-0.1535f, 2.3700f, 3.0015f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(1.4859f, 3.4696f, 0.0000f),
                            new Vector3(-1.4859f, 3.4696f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 3.3111f, 0.7429f),
                            new Vector3(0.0000f, 3.2500f, 1.5700f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(4.8000f, 4.4500f, -2.9500f),
                            new Vector3(-4.8000f, 4.4500f, -2.9500f),
                            new Vector3(4.8000f, 0.2800f, -2.9500f),
                            new Vector3(-4.8000f, 0.2800f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(4.8000f, 0.0600f, -2.9500f),
                            new Vector3(-4.8000f, 0.0600f, -2.9500f),
                            new Vector3(4.8000f, 0.0600f, -2.9500f),
                            new Vector3(-4.8000f, 0.0600f, -2.9500f),
                        },
                    };
                case VehicleId.ShadowShip:
                    // 2026-12-01 Jesse ships: mounts measured from the mesh
                    // (mod.json / ships.json values, root space).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(1.2500f, 2.1000f, 2.9000f),
                            new Vector3(-1.2500f, 2.1000f, 2.9000f),
                            new Vector3(3.0000f, 2.0500f, 2.8000f),
                            new Vector3(-3.0000f, 2.0500f, 2.8000f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.8000f, 2.5000f, 0.5000f),
                            new Vector3(-0.8000f, 2.5000f, 0.5000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 2.8400f, 0.5000f),
                            new Vector3(0.0000f, 2.7300f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(-1.8300f, 2.9100f, -2.9500f),
                            new Vector3(0.7300f, 2.8000f, -2.4000f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-1.8300f, 0.0600f, -2.9500f),
                            new Vector3(0.7300f, 0.0600f, -2.4000f),
                        },
                    };
                case VehicleId.VoidNecro:
                    // 2026-12-01 Jesse ships: mounts measured from the mesh
                    // (mod.json / ships.json values, root space).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.1560f, 0.4008f, 3.1074f),
                            new Vector3(-0.3144f, 0.4008f, 3.1074f),
                            new Vector3(0.6129f, 0.6609f, -1.8681f),
                            new Vector3(-0.6129f, 0.6609f, -1.8681f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(-0.0678f, 0.0600f, 0.1131f),
                            new Vector3(-0.6084f, 0.8441f, -0.4003f),
                            new Vector3(0.4772f, 0.8441f, -0.4003f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.5586f, 1.5203f, -1.5967f),
                            new Vector3(-0.6626f, 1.5203f, -1.5967f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(-0.0656f, 0.9526f, -2.4154f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-0.0656f, 0.0600f, -2.4154f),
                        },
                    };
                case VehicleId.VoidCommandShip:
                    // 2026-12-01 Jesse ships: mounts measured from the mesh
                    // (mod.json / ships.json values, root space).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.3000f, 0.9500f, 2.9000f),
                            new Vector3(-0.3000f, 0.9500f, 2.9000f),
                            new Vector3(0.5500f, 1.0500f, 2.5500f),
                            new Vector3(-0.5500f, 1.0500f, 2.5500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.5000f, 1.0500f, 0.2000f),
                            new Vector3(-0.5000f, 1.0500f, 0.2000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.3200f, -1.5000f),
                            new Vector3(0.0000f, 1.2900f, -0.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.7500f, 0.7500f, -2.9500f),
                            new Vector3(-0.7500f, 0.7500f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.7500f, 0.0600f, -2.9500f),
                            new Vector3(-0.7500f, 0.0600f, -2.9500f),
                        },
                    };
                case VehicleId.BlueStarScout:
                    // 2026-12-08 build #267: Babylon 5 #1 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.2342f, 0.5407f, 2.9500f),
                            new Vector3(-0.2342f, 0.5407f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.7025f, 0.7894f, 0.0000f),
                            new Vector3(-0.7025f, 0.7894f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.7570f, 0.7000f),
                            new Vector3(0.0000f, 0.7354f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.7025f, 0.7679f, -2.9500f),
                            new Vector3(-0.7025f, 0.7657f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.7025f, 0.7679f, -2.9500f),
                            new Vector3(-0.7025f, 0.7657f, -2.9500f),
                        },
                    };
                case VehicleId.NarnFrazi:
                    // 2026-12-08 build #267: Babylon 5 #2 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.4191f, 0.3479f, 2.9500f),
                            new Vector3(-0.4191f, 0.3479f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.5072f, 0.5916f, 0.0000f),
                            new Vector3(-0.5072f, 0.5916f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.5673f, 0.7000f),
                            new Vector3(0.0000f, 0.4072f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.5072f, 0.4052f, -2.9500f),
                            new Vector3(-0.5072f, 0.4052f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.5072f, 0.0600f, -2.9500f),
                            new Vector3(-0.5072f, 0.0600f, -2.9500f),
                        },
                    };
                case VehicleId.MinbariNial:
                    // 2026-12-08 build #267: Babylon 5 #3 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(1.3114f, 1.6950f, 2.9500f),
                            new Vector3(-0.0614f, 1.7087f, 2.4500f),
                            new Vector3(1.6843f, 1.7814f, 2.9500f),
                            new Vector3(-0.1843f, 1.7087f, 2.4500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(1.6843f, 4.2124f, 0.0000f),
                            new Vector3(-1.6843f, 4.0898f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 3.6114f, 0.7000f),
                            new Vector3(0.0000f, 2.4044f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(1.9343f, 1.6655f, -2.9500f),
                            new Vector3(-0.6843f, 1.7245f, -2.2000f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.9343f, 1.4880f, -2.9500f),
                            new Vector3(-0.6843f, 1.5175f, -2.2000f),
                        },
                    };
                case VehicleId.ShadowVessel:
                    // 2026-12-08 build #267: Babylon 5 #4 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.0395f, 0.3921f, 2.9500f),
                            new Vector3(-0.0395f, 0.3921f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.1184f, 0.4007f, 0.0000f),
                            new Vector3(-0.1184f, 0.4007f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.3989f, 0.7000f),
                            new Vector3(0.0000f, 0.4564f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.1184f, 0.3921f, -2.9500f),
                            new Vector3(-0.1184f, 0.3921f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.1184f, 0.1385f, -2.9500f),
                            new Vector3(-0.1184f, 0.0600f, -2.9500f),
                        },
                    };
                case VehicleId.MinbariSharlin:
                    // 2026-12-08 build #267: Babylon 5 #5 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.2014f, 6.0365f, 2.9500f),
                            new Vector3(-0.2014f, 6.0365f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.6043f, 8.8133f, 0.0000f),
                            new Vector3(-0.6043f, 8.8133f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 8.4511f, 0.7000f),
                            new Vector3(0.0000f, 8.2096f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.6043f, 6.0365f, -2.9500f),
                            new Vector3(-0.6043f, 6.0365f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.6043f, 5.5151f, -2.9500f),
                            new Vector3(-0.6043f, 5.5586f, -2.9500f),
                        },
                    };
                case VehicleId.VorlonTransport:
                    // 2026-12-08 build #267: Babylon 5 #6 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.0777f, 0.7812f, 2.9500f),
                            new Vector3(-0.0777f, 0.7812f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.2330f, 0.9629f, 0.0000f),
                            new Vector3(-0.2330f, 0.9629f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.9636f, 0.7000f),
                            new Vector3(0.0000f, 0.9358f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.2330f, 0.7812f, -2.9500f),
                            new Vector3(-0.2330f, 0.7812f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.2330f, 0.0600f, -2.9500f),
                            new Vector3(-0.2330f, 0.0600f, -2.9500f),
                        },
                    };
                case VehicleId.VorlonDreadnaught:
                    // 2026-12-08 build #267: Babylon 5 #7 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.6574f, 0.5805f, 2.9500f),
                            new Vector3(-0.6574f, 0.5805f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.4723f, 0.8475f, 0.0000f),
                            new Vector3(-0.4723f, 0.8475f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.6537f, 0.7000f),
                            new Vector3(0.0000f, 0.6537f, 0.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.4723f, 0.5805f, -2.9500f),
                            new Vector3(-0.4723f, 0.5805f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.4723f, 0.1073f, -2.9500f),
                            new Vector3(-0.4723f, 0.1062f, -2.9500f),
                        },
                    };
                case VehicleId.VorlonPlanetKiller:
                    // 2026-12-08 build #267: Babylon 5 #8 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.2787f, 0.8830f, 2.9500f),
                            new Vector3(-0.2787f, 0.8830f, 2.9500f),
                            new Vector3(0.5861f, 0.8830f, 2.9500f),
                            new Vector3(-0.5861f, 0.8830f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.8361f, 1.3525f, 0.0000f),
                            new Vector3(-0.8361f, 1.3525f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.0588f, 0.7000f),
                            new Vector3(0.0000f, 0.8061f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.8361f, 0.5512f, -2.9500f),
                            new Vector3(-0.8361f, 0.5538f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.8361f, 0.3717f, -2.9500f),
                            new Vector3(-0.8361f, 0.3651f, -2.9500f),
                        },
                    };
                case VehicleId.NarnBinTak:
                    // 2026-12-08 build #267: Babylon 5 #9 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.4272f, 0.4715f, 2.9500f),
                            new Vector3(-0.4272f, 0.4715f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.5315f, 0.5933f, 0.0000f),
                            new Vector3(-0.5315f, 0.5947f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.6601f, 0.7000f),
                            new Vector3(0.0000f, 0.6413f, 0.7500f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.2815f, 0.4715f, -2.9500f),
                            new Vector3(-0.2815f, 0.4715f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.2815f, 0.3893f, -2.9500f),
                            new Vector3(-0.2815f, 0.4006f, -2.9500f),
                        },
                    };
                case VehicleId.Zephyr109:
                    // 2026-12-08 build #267: Babylon 5 #10 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.6342f, 0.2714f, 2.9500f),
                            new Vector3(-0.1342f, 0.2886f, 2.2000f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.4027f, 0.4283f, 0.0000f),
                            new Vector3(-0.4027f, 0.4283f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.4107f, 0.7000f),
                            new Vector3(0.0000f, 0.3436f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.6527f, 0.2703f, -2.9500f),
                            new Vector3(-0.1527f, 0.2861f, -2.2000f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.6527f, 0.1429f, -2.9500f),
                            new Vector3(-0.1527f, 0.1769f, -2.2000f),
                        },
                    };
                case VehicleId.Liandra:
                    // 2026-12-08 build #267: Babylon 5 #11 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.2037f, 0.2714f, 2.9500f),
                            new Vector3(-0.2037f, 0.2714f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.6110f, 0.5717f, 0.0000f),
                            new Vector3(-0.6110f, 0.5739f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.5753f, 0.7000f),
                            new Vector3(0.0000f, 0.4647f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.3610f, 0.4109f, -2.9500f),
                            new Vector3(-0.3610f, 0.4109f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.3610f, 0.0879f, -2.9500f),
                            new Vector3(-0.3610f, 0.0941f, -2.9500f),
                        },
                    };
                case VehicleId.VorlonLightning:
                    // 2026-12-08 build #267: Babylon 5 #12 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.0959f, 1.2133f, 2.9500f),
                            new Vector3(-0.0959f, 1.2133f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.2878f, 1.7714f, 0.0000f),
                            new Vector3(-0.2878f, 1.7714f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.6986f, 0.7000f),
                            new Vector3(0.0000f, 1.6501f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.2878f, 1.2133f, -2.9500f),
                            new Vector3(-0.2878f, 1.2133f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.2878f, 0.4951f, -2.9500f),
                            new Vector3(-0.2878f, 0.4977f, -2.9500f),
                        },
                    };
                case VehicleId.Whitestar:
                    // 2026-12-08 build #267: Babylon 5 #14 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.1357f, 0.8973f, 2.9500f),
                            new Vector3(-0.1357f, 0.8973f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.4070f, 1.4670f, 0.0000f),
                            new Vector3(-0.4070f, 1.4670f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.4067f, 0.7000f),
                            new Vector3(0.0000f, 1.3163f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.4070f, 1.6389f, -2.9500f),
                            new Vector3(-0.4070f, 1.0621f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.4070f, 1.6389f, -2.9500f),
                            new Vector3(-0.4070f, 1.0621f, -2.9500f),
                        },
                    };
                case VehicleId.CentauriSentri:
                    // 2026-12-08 build #267: Babylon 5 #15 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(2.5735f, 10.4453f, 2.9500f),
                            new Vector3(-2.5735f, 10.4630f, 2.9500f),
                            new Vector3(2.7206f, 10.4453f, 2.9500f),
                            new Vector3(-2.7206f, 10.4630f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(2.4706f, 8.2405f, 0.0000f),
                            new Vector3(-2.4706f, 8.2405f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 7.9019f, 0.7000f),
                            new Vector3(0.0000f, 9.2559f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(1.2206f, 5.6442f, -2.9500f),
                            new Vector3(-1.2206f, 5.6442f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.2206f, 5.2308f, -2.9500f),
                            new Vector3(-1.2206f, 5.2002f, -2.9500f),
                        },
                    };
                case VehicleId.Excalibur:
                    // 2026-12-08 build #267: Babylon 5 #16 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.0689f, 0.4519f, 2.9500f),
                            new Vector3(-0.0689f, 0.4519f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.2068f, 0.3904f, 0.0000f),
                            new Vector3(-0.2068f, 0.3904f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.3970f, 0.7000f),
                            new Vector3(0.0000f, 0.4852f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.2068f, 0.5385f, -2.9500f),
                            new Vector3(-0.2068f, 0.5385f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.2068f, 0.2607f, -2.9500f),
                            new Vector3(-0.2068f, 0.2607f, -2.9500f),
                        },
                    };
                case VehicleId.SoulHunter:
                    // 2026-12-08 build #267: Babylon 5 #18 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.2218f, 2.9925f, 2.9500f),
                            new Vector3(-0.2218f, 2.9925f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.6654f, 3.6477f, 0.0000f),
                            new Vector3(-0.6654f, 4.3472f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 4.1895f, 0.7000f),
                            new Vector3(0.0000f, 4.0698f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.1654f, 2.9925f, -2.9500f),
                            new Vector3(-0.6654f, 2.9925f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.1654f, 2.9888f, -2.9500f),
                            new Vector3(-0.6654f, 2.5754f, -2.9500f),
                        },
                    };
                case VehicleId.AuroraStarfury:
                    // 2026-12-08 build #267: Babylon 5 #19 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.4384f, 2.2483f, 2.9500f),
                            new Vector3(-0.4384f, 2.2483f, 2.9500f),
                            new Vector3(0.8153f, 2.2483f, 2.9500f),
                            new Vector3(-0.8153f, 2.2483f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(1.3153f, 3.2825f, 0.0000f),
                            new Vector3(-1.3153f, 3.2825f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 3.1476f, 0.7000f),
                            new Vector3(0.0000f, 3.0577f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(3.5653f, 3.4181f, -2.9500f),
                            new Vector3(-3.5653f, 3.4411f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(3.5653f, 3.4181f, -2.9500f),
                            new Vector3(-3.5653f, 3.4411f, -2.9500f),
                        },
                    };
                case VehicleId.BadgerStarfury:
                    // 2026-12-08 build #267: Babylon 5 #20 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.4325f, 2.2980f, 2.9500f),
                            new Vector3(-0.4325f, 2.2980f, 2.9500f),
                            new Vector3(1.2975f, 2.8421f, 2.9500f),
                            new Vector3(-1.0475f, 2.9788f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(1.2975f, 1.8088f, 0.0000f),
                            new Vector3(-1.2975f, 1.7935f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 3.2172f, 0.7000f),
                            new Vector3(0.0000f, 3.1253f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(3.2975f, 0.3849f, -2.9500f),
                            new Vector3(-3.5475f, 0.2682f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(3.2975f, 0.1351f, -2.9500f),
                            new Vector3(-3.5475f, 0.0600f, -2.9500f),
                        },
                    };
                case VehicleId.ThunderboltStarfury:
                    // 2026-12-08 build #267: Babylon 5 #21 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.2835f, 1.3164f, 2.9500f),
                            new Vector3(-0.2835f, 1.3164f, 2.9500f),
                            new Vector3(0.3504f, 1.3164f, 2.9500f),
                            new Vector3(-0.3504f, 1.3164f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.8504f, 1.7575f, 0.0000f),
                            new Vector3(-0.8504f, 1.7506f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.6579f, 0.7000f),
                            new Vector3(0.0000f, 1.5927f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.8504f, 1.3164f, -2.9500f),
                            new Vector3(-0.8504f, 1.3164f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.8504f, 0.0600f, -2.9500f),
                            new Vector3(-0.8504f, 0.0600f, -2.9500f),
                        },
                    };
                case VehicleId.DraziSunHawk:
                    // 2026-12-08 build #267: Babylon 5 #22 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.2076f, 0.4928f, 2.9500f),
                            new Vector3(-0.2076f, 0.4928f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.6228f, 0.7195f, 0.0000f),
                            new Vector3(-0.6228f, 0.7195f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.6899f, 0.7000f),
                            new Vector3(0.0000f, 0.6702f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.6228f, 0.4928f, -2.9500f),
                            new Vector3(-0.6228f, 0.4928f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.6228f, 0.3985f, -2.9500f),
                            new Vector3(-0.6228f, 0.4234f, -2.9500f),
                        },
                    };
                case VehicleId.VreeXorr:
                    // 2026-12-08 build #267: Babylon 5 #23 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.3002f, 0.7355f, 2.9500f),
                            new Vector3(-0.3002f, 0.7358f, 2.9500f),
                            new Vector3(0.9006f, 0.7142f, 2.9500f),
                            new Vector3(-0.9006f, 0.7142f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.9006f, 1.2311f, 0.0000f),
                            new Vector3(-0.9006f, 1.2311f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.1719f, 0.7000f),
                            new Vector3(0.0000f, 0.9224f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.9006f, 0.7094f, -2.9500f),
                            new Vector3(-0.9006f, 0.7142f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.9006f, 0.4723f, -2.9500f),
                            new Vector3(-0.9006f, 0.4701f, -2.9500f),
                        },
                    };
                case VehicleId.AuroraStarfuryV2:
                    // 2026-12-08 build #267: Babylon 5 #24 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.4318f, 2.1384f, 2.9500f),
                            new Vector3(-0.4318f, 2.1384f, 2.9500f),
                            new Vector3(0.7954f, 2.1384f, 2.9500f),
                            new Vector3(-0.7954f, 1.6410f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(1.2954f, 3.1221f, 0.0000f),
                            new Vector3(-1.2954f, 3.1221f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 2.9938f, 0.7000f),
                            new Vector3(0.0000f, 2.9082f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(3.5454f, 3.2589f, -2.9500f),
                            new Vector3(-3.5454f, 3.2488f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(3.5454f, 3.2589f, -2.9500f),
                            new Vector3(-3.5454f, 3.2488f, -2.9500f),
                        },
                    };
                case VehicleId.TestStarFury:
                    // 2026-12-08 build #267: Babylon 5 #25 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.4522f, 2.3701f, 2.9500f),
                            new Vector3(-0.4522f, 2.3701f, 2.9500f),
                            new Vector3(0.8567f, 2.3701f, 2.9500f),
                            new Vector3(-0.8567f, 2.0659f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(1.3567f, 3.4603f, 0.0000f),
                            new Vector3(-1.3567f, 3.4603f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 3.3181f, 0.7000f),
                            new Vector3(0.0000f, 3.2233f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(1.3567f, 0.3550f, -2.9500f),
                            new Vector3(-1.3567f, 0.3787f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.3567f, 0.3070f, -2.9500f),
                            new Vector3(-1.3567f, 0.2899f, -2.9500f),
                        },
                    };
                case VehicleId.DilgarCruiser:
                    // 2026-12-08 build #267: Babylon 5 #26 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.4267f, 0.4167f, 2.9500f),
                            new Vector3(-0.1767f, 0.2063f, 2.9500f),
                            new Vector3(1.2800f, 0.4167f, 2.9500f),
                            new Vector3(-0.0300f, 0.2063f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(1.2800f, 1.7267f, 0.0000f),
                            new Vector3(-1.2800f, 1.7267f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.6558f, 0.7000f),
                            new Vector3(0.0000f, 1.6085f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(1.2800f, 0.4266f, -2.9500f),
                            new Vector3(-0.0300f, 0.1922f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.2800f, 0.0600f, -2.9500f),
                            new Vector3(-0.0300f, 0.0600f, -2.9500f),
                        },
                    };
                case VehicleId.StribeCruiser:
                    // 2026-12-08 build #267: Babylon 5 #27 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(1.2441f, 2.2692f, 2.9500f),
                            new Vector3(-2.2441f, 1.3803f, 2.7000f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.7323f, 2.4748f, 0.0000f),
                            new Vector3(-0.7323f, 2.3486f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 2.2406f, 0.7000f),
                            new Vector3(0.0000f, 1.4906f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.7323f, 2.6728f, -2.9500f),
                            new Vector3(-0.4823f, 2.6823f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.7323f, 2.6728f, -2.9500f),
                            new Vector3(-0.4823f, 2.6823f, -2.9500f),
                        },
                    };
                case VehicleId.TechnomageShip:
                    // 2026-12-08 build #267: Babylon 5 #28 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.3100f, 0.5331f, 2.9500f),
                            new Vector3(-0.3100f, 0.3430f, 2.9500f),
                            new Vector3(0.4300f, 0.5331f, 2.9500f),
                            new Vector3(-0.4300f, 0.3430f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.9300f, 0.6004f, 0.0000f),
                            new Vector3(-0.9300f, 0.6004f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.0618f, 0.7000f),
                            new Vector3(0.0000f, 0.6818f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.4300f, 1.0059f, -2.9500f),
                            new Vector3(-0.4300f, 1.0059f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.4300f, 0.1867f, -2.9500f),
                            new Vector3(-0.4300f, 0.1867f, -2.9500f),
                        },
                    };
                case VehicleId.Lintira:
                    // 2026-12-08 build #267: Babylon 5 #29 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.6605f, 5.2107f, 2.9500f),
                            new Vector3(-1.9105f, 4.9270f, 2.9500f),
                            new Vector3(1.2316f, 4.7090f, 2.9500f),
                            new Vector3(-1.9816f, 4.9270f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(1.2316f, 3.7829f, 0.0000f),
                            new Vector3(-1.2316f, 4.1562f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 3.9107f, 0.7000f),
                            new Vector3(0.0000f, 3.9107f, 1.0000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(1.2316f, 1.0094f, -2.9500f),
                            new Vector3(-1.7316f, 0.9693f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.2316f, 0.4501f, -2.9500f),
                            new Vector3(-1.7316f, 0.8826f, -2.9500f),
                        },
                    };
                case VehicleId.MinbariGlider:
                    // 2026-12-08 build #267: Babylon 5 #30 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.0594f, 3.7007f, 2.9500f),
                            new Vector3(-0.0594f, 3.7007f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.1783f, 5.4030f, 0.0000f),
                            new Vector3(-0.1783f, 4.0101f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 5.1810f, 0.7000f),
                            new Vector3(0.0000f, 5.0330f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.1783f, 3.7007f, -2.9500f),
                            new Vector3(-0.1783f, 3.7007f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.1783f, 3.5813f, -2.9500f),
                            new Vector3(-0.1783f, 3.6442f, -2.9500f),
                        },
                    };
                case VehicleId.GQuan:
                    // 2026-12-08 build #267: Babylon 5 #31 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.1451f, 0.4298f, 2.9500f),
                            new Vector3(-0.1451f, 0.4298f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.4352f, 0.6275f, 0.0000f),
                            new Vector3(-0.4352f, 0.6275f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 0.6017f, 0.7000f),
                            new Vector3(0.0000f, 0.5845f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.4352f, 0.4298f, -2.9500f),
                            new Vector3(-0.4352f, 0.4298f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.4352f, 0.4043f, -2.9500f),
                            new Vector3(-0.4352f, 0.4054f, -2.9500f),
                        },
                    };
                case VehicleId.TLoth:
                    // 2026-12-08 build #267: Babylon 5 #32 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.1806f, 1.1650f, 2.9500f),
                            new Vector3(-0.1806f, 1.1650f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.5417f, 1.4023f, 0.0000f),
                            new Vector3(-0.5417f, 1.4023f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.3551f, 0.7000f),
                            new Vector3(0.0000f, 1.5459f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.5417f, 1.1650f, -2.9500f),
                            new Vector3(-0.5417f, 1.1650f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.5417f, 0.5970f, -2.9500f),
                            new Vector3(-0.5417f, 0.6127f, -2.9500f),
                        },
                    };
                case VehicleId.Spitfire:
                    // 2026-12-08 build #267: Babylon 5 #33 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.4171f, 0.9954f, 2.9500f),
                            new Vector3(-1.4171f, 0.9399f, 2.9500f),
                            new Vector3(1.2512f, 0.8900f, 2.9500f),
                            new Vector3(-1.2512f, 0.9399f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(1.2512f, 1.4533f, 0.0000f),
                            new Vector3(-1.2512f, 1.4533f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.3936f, 0.7000f),
                            new Vector3(0.0000f, 1.3537f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(1.2512f, 0.8238f, -2.9500f),
                            new Vector3(-0.2512f, 0.9954f, -2.7000f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.2512f, 0.6980f, -2.9500f),
                            new Vector3(-0.2512f, 0.8900f, -2.7000f),
                        },
                    };
                case VehicleId.ShadowScout:
                    // 2026-12-08 build #267: Babylon 5 #34 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.2250f, 2.7086f, 2.9500f),
                            new Vector3(-0.2250f, 2.7171f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.6749f, 3.2203f, 0.0000f),
                            new Vector3(-0.6749f, 3.2221f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 3.1379f, 0.7000f),
                            new Vector3(0.0000f, 2.9097f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.6749f, 2.7438f, -2.9500f),
                            new Vector3(-0.6749f, 2.7438f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.6749f, 1.4136f, -2.9500f),
                            new Vector3(-0.6749f, 1.3657f, -2.9500f),
                        },
                    };
                case VehicleId.Tinashi:
                    // 2026-12-08 build #267: Babylon 5 #35 — mounts computed
                    // from the staged mesh (root space; foremost z where the
                    // hull is wide enough, y clamped to the local hull range
                    // so every mount sits on the hull. The meshes are NOT
                    // left-right symmetric, so each side is placed on its
                    // own. Model Settings can adjust them later.
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.0523f, 0.8561f, 2.9500f),
                            new Vector3(-0.0523f, 0.8561f, 2.9500f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.1568f, 1.2499f, 0.0000f),
                            new Vector3(-0.1568f, 1.2499f, 0.0000f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.1985f, 0.7000f),
                            new Vector3(0.0000f, 1.1643f, 1.5000f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.1568f, 0.8561f, -2.9500f),
                            new Vector3(-0.1568f, 0.8561f, -2.9500f),
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.1568f, 0.6523f, -2.9500f),
                            new Vector3(-0.1568f, 0.6523f, -2.9500f),
                        },
                    };
                case VehicleId.Gof3Inouac600:
                    // 2026-11-29 driveships (GoF3): Nunam — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Inouac600);
                case VehicleId.Gof3Inouac601:
                    // 2026-11-29 driveships (GoF3): Kinac — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Inouac601);
                case VehicleId.Gof3Nivelian201:
                    // 2026-11-29 driveships (GoF3): Atauno Rheep — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian201);
                case VehicleId.Gof3Nivelian201Blackred:
                    // 2026-11-29 driveships (GoF3): Atauno Rheep Black Red (blackred) — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian201Blackred);
                case VehicleId.Gof3Nivelian201Gold:
                    // 2026-11-29 driveships (GoF3): Atauno Rheep Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian201Gold);
                case VehicleId.Gof3Nivelian201Grgath:
                    // 2026-11-29 driveships (GoF3): Atauno Rheep Gr'Gath (grgath) — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian201Grgath);
                case VehicleId.Gof3Nivelian205:
                    // 2026-11-29 driveships (GoF3): Shotér Paah — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian205);
                case VehicleId.Gof3Nivelian205Gold:
                    // 2026-11-29 driveships (GoF3): Shotér Paah Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian205Gold);
                case VehicleId.Gof3Nivelian206:
                    // 2026-11-29 driveships (GoF3): Moornta — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian206);
                case VehicleId.Gof3Nivelian206Gold:
                    // 2026-11-29 driveships (GoF3): Moornta Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian206Gold);
                case VehicleId.Gof3Nivelian206Moornta2:
                    // 2026-11-29 driveships (GoF3): Moornta II (moornta2) — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian206Moornta2);
                case VehicleId.Gof3Nivelian207:
                    // 2026-11-29 driveships (GoF3): Nestaar — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian207);
                case VehicleId.Gof3Nivelian207Gold:
                    // 2026-11-29 driveships (GoF3): Nestaar Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian207Gold);
                case VehicleId.Gof3Nivelian208:
                    // 2026-11-29 driveships (GoF3): Sutoé-Shii — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian208);
                case VehicleId.Gof3Nivelian208Gold:
                    // 2026-11-29 driveships (GoF3): Sutoé-Shii Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian208Gold);
                case VehicleId.Gof3Nivelian208Mkktbkkt:
                    // 2026-11-29 driveships (GoF3): Sutoé-Shii Mkkt Bkkt (mkktbkkt) — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian208Mkktbkkt);
                case VehicleId.Gof3Nivelian208Sutoeshii:
                    // 2026-11-29 driveships (GoF3): Sutoé-Shii Event (sutoeshii) — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian208Sutoeshii);
                case VehicleId.Gof3Nivelian209:
                    // 2026-11-29 driveships (GoF3): Soná-The — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian209);
                case VehicleId.Gof3Nivelian209Gold:
                    // 2026-11-29 driveships (GoF3): Soná-The Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian209Gold);
                case VehicleId.Gof3Nivelian210:
                    // 2026-11-29 driveships (GoF3): Aegir — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian210);
                case VehicleId.Gof3Nivelian210Gold:
                    // 2026-11-29 driveships (GoF3): Aegir Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian210Gold);
                case VehicleId.Gof3Nivelian220:
                    // 2026-11-29 driveships (GoF3): Khador Boss — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian220);
                case VehicleId.Gof3Nivelian221:
                    // 2026-11-29 driveships (GoF3): Krotac — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian221);
                case VehicleId.Gof3Nivelian222:
                    // 2026-11-29 driveships (GoF3): Khador — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian222);
                case VehicleId.Gof3Nivelian222Gold:
                    // 2026-11-29 driveships (GoF3): Khador Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian222Gold);
                case VehicleId.Gof3Nivelian222KhadorE2017s03:
                    // 2026-11-29 driveships (GoF3): Khador Season 3 (khador_e2017s03) — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Nivelian222KhadorE2017s03);
                case VehicleId.Gof3Retro000:
                    // 2026-11-29 driveships (GoF3): Groza Gr'Gath Retro — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Retro000);
                case VehicleId.Gof3Retro002:
                    // 2026-11-29 driveships (GoF3): Veteran — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Retro002);
                case VehicleId.Gof3Terran000:
                    // 2026-11-29 driveships (GoF3): Groza — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran000);
                case VehicleId.Gof3Terran000Gold:
                    // 2026-11-29 driveships (GoF3): Groza Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran000Gold);
                case VehicleId.Gof3Terran000Grgath:
                    // 2026-11-29 driveships (GoF3): Groza Gr'Gath (grgath) — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran000Grgath);
                case VehicleId.Gof3Terran000Red:
                    // 2026-11-29 driveships (GoF3): Groza R.E.D. (red) — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran000Red);
                case VehicleId.Gof3Terran001:
                    // 2026-11-29 driveships (GoF3): Argus — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran001);
                case VehicleId.Gof3Terran001Gold:
                    // 2026-11-29 driveships (GoF3): Argus Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran001Gold);
                case VehicleId.Gof3Terran001Grgath:
                    // 2026-11-29 driveships (GoF3): Argus Gr'Gath (grgath) — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran001Grgath);
                case VehicleId.Gof3Terran003:
                    // 2026-11-29 driveships (GoF3): Atlas — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran003);
                case VehicleId.Gof3Terran003Atlas2:
                    // 2026-11-29 driveships (GoF3): Atlas II (atlas2) — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran003Atlas2);
                case VehicleId.Gof3Terran003Gold:
                    // 2026-11-29 driveships (GoF3): Atlas Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran003Gold);
                case VehicleId.Gof3Terran004:
                    // 2026-11-29 driveships (GoF3): Acheron — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran004);
                case VehicleId.Gof3Terran004Acheron2:
                    // 2026-11-29 driveships (GoF3): Acheron II (acheron2) — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran004Acheron2);
                case VehicleId.Gof3Terran004Gold:
                    // 2026-11-29 driveships (GoF3): Acheron Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran004Gold);
                case VehicleId.Gof3Terran005:
                    // 2026-11-29 driveships (GoF3): Nereus — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran005);
                case VehicleId.Gof3Terran005Gold:
                    // 2026-11-29 driveships (GoF3): Nereus Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran005Gold);
                case VehicleId.Gof3Terran006:
                    // 2026-11-29 driveships (GoF3): Styx — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran006);
                case VehicleId.Gof3Terran006Gold:
                    // 2026-11-29 driveships (GoF3): Styx Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran006Gold);
                case VehicleId.Gof3Terran008:
                    // 2026-11-29 driveships (GoF3): Gorgon — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran008);
                case VehicleId.Gof3Terran008Goldgorgon:
                    // 2026-11-29 driveships (GoF3): Golden Gorgon (goldgorgon) — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran008Goldgorgon);
                case VehicleId.Gof3Terran009:
                    // 2026-11-29 driveships (GoF3): Albatross — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran009);
                case VehicleId.Gof3Terran009Gold:
                    // 2026-11-29 driveships (GoF3): Albatross Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran009Gold);
                case VehicleId.Gof3Terran020:
                    // 2026-11-29 driveships (GoF3): Cronus — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran020);
                case VehicleId.Gof3Terran020Dragon:
                    // 2026-11-29 driveships (GoF3): Cronus Dragon — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran020Dragon);
                case VehicleId.Gof3Terran021:
                    // 2026-11-29 driveships (GoF3): Snotch — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran021);
                case VehicleId.Gof3Terran022:
                    // 2026-11-29 driveships (GoF3): Ti-Nung — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran022);
                case VehicleId.Gof3Terran022Gold:
                    // 2026-11-29 driveships (GoF3): Ti-Nung Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran022Gold);
                case VehicleId.Gof3Terran031:
                    // 2026-11-29 driveships (GoF3): Bloodstar — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran031);
                case VehicleId.Gof3Terran031Gold:
                    // 2026-11-29 driveships (GoF3): Bloodstar Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Terran031Gold);
                case VehicleId.Gof3Vossk100:
                    // 2026-11-29 driveships (GoF3): H'Soc — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk100);
                case VehicleId.Gof3Vossk100Gold:
                    // 2026-11-29 driveships (GoF3): H'Soc Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk100Gold);
                case VehicleId.Gof3Vossk101:
                    // 2026-11-29 driveships (GoF3): Gl'Ka Mesh — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk101);
                case VehicleId.Gof3Vossk101Gold:
                    // 2026-11-29 driveships (GoF3): Gl'Ka Mesh Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk101Gold);
                case VehicleId.Gof3Vossk102:
                    // 2026-11-29 driveships (GoF3): Na'Takath — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk102);
                case VehicleId.Gof3Vossk102Greyshadow:
                    // 2026-11-29 driveships (GoF3): Na'Takath Grey Shadow (greyshadow) — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk102Greyshadow);
                case VehicleId.Gof3Vossk103:
                    // 2026-11-29 driveships (GoF3): Shaan'Ra-Grth — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk103);
                case VehicleId.Gof3Vossk103Gold:
                    // 2026-11-29 driveships (GoF3): Shaan'Ra-Grth Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk103Gold);
                case VehicleId.Gof3Vossk103Greyshadow:
                    // 2026-11-29 driveships (GoF3): Shaan'Ra Grey Shadow (greyshadow) — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk103Greyshadow);
                case VehicleId.Gof3Vossk107:
                    // 2026-11-29 driveships (GoF3): Shamash — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk107);
                case VehicleId.Gof3Vossk107Gold:
                    // 2026-11-29 driveships (GoF3): Shamash Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk107Gold);
                case VehicleId.Gof3Vossk108:
                    // 2026-11-29 driveships (GoF3): Mar'Dk — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk108);
                case VehicleId.Gof3Vossk108Gold:
                    // 2026-11-29 driveships (GoF3): Mar'Dk Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk108Gold);
                case VehicleId.Gof3Vossk108Mardk2:
                    // 2026-11-29 driveships (GoF3): Mar'Dk II (mardk2) — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk108Mardk2);
                case VehicleId.Gof3Vossk109:
                    // 2026-11-29 driveships (GoF3): K'Ssshar Ka — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk109);
                case VehicleId.Gof3Vossk109Gold:
                    // 2026-11-29 driveships (GoF3): K'Ssshar Ka Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk109Gold);
                case VehicleId.Gof3Vossk110:
                    // 2026-11-29 driveships (GoF3): Chu'Koth — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk110);
                case VehicleId.Gof3Vossk110Gold:
                    // 2026-11-29 driveships (GoF3): Chu'Koth Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk110Gold);
                case VehicleId.Gof3Vossk120:
                    // 2026-11-29 driveships (GoF3): Sh'Gaal — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk120);
                case VehicleId.Gof3Vossk121:
                    // 2026-11-29 driveships (GoF3): Bl'Arek — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk121);
                case VehicleId.Gof3Vossk122:
                    // 2026-11-29 driveships (GoF3): Shamash II — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk122);
                case VehicleId.Gof3Vossk122Gold:
                    // 2026-11-29 driveships (GoF3): Shamash II Gold — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk122Gold);
                case VehicleId.Gof3Vossk122Shamash2:
                    // 2026-11-29 driveships (GoF3): Shamash II Black Red (shamash2) — hardpoints
                    // from the pack's own nodes (see Gof3ShipSpecs.Hardpoints).
                    return Gof3ShipSpecs.Hardpoints(VehicleId.Gof3Vossk122Shamash2);
                case VehicleId.SubIno:
                    // 2026-11-29 submarine: Ino (Deep u0) —
                    // mounts measured from the converted OBJ bounds
                    // (W 3.28 x H 1.63 x L 5.00 m, nose +Z).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.82f, 0.90f, 2.25f),
                            new Vector3(-0.82f, 0.90f, 2.25f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.66f, 1.06f, 1.25f),
                            new Vector3(-0.66f, 1.06f, 1.25f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 1.30f, 0.75f),
                            new Vector3(0.00f, 1.30f, -1.25f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 0.73f, -2.50f),
                        },
                        // 4 underside jets (wide hull — front + rear pairs).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.98f, 0.06f, 1.25f),
                            new Vector3(-0.98f, 0.06f, 1.25f),
                            new Vector3(0.98f, 0.06f, -1.25f),
                            new Vector3(-0.98f, 0.06f, -1.25f),
                        },
                    };
                case VehicleId.SubOkeanos:
                    // 2026-11-29 submarine: Okeanos (Deep u1) —
                    // mounts measured from the converted OBJ bounds
                    // (W 3.40 x H 1.69 x L 5.00 m, nose +Z).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.85f, 0.93f, 2.25f),
                            new Vector3(-0.85f, 0.93f, 2.25f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.68f, 1.10f, 1.25f),
                            new Vector3(-0.68f, 1.10f, 1.25f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 1.35f, 0.75f),
                            new Vector3(0.00f, 1.35f, -1.25f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 0.76f, -2.50f),
                        },
                        // 4 underside jets (wide hull — front + rear pairs).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.02f, 0.06f, 1.25f),
                            new Vector3(-1.02f, 0.06f, 1.25f),
                            new Vector3(1.02f, 0.06f, -1.25f),
                            new Vector3(-1.02f, 0.06f, -1.25f),
                        },
                    };
                case VehicleId.SubTriops:
                    // 2026-11-29 submarine: Triops (Deep u2) —
                    // mounts measured from the converted OBJ bounds
                    // (W 3.38 x H 1.68 x L 5.00 m, nose +Z).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.84f, 0.92f, 2.25f),
                            new Vector3(-0.84f, 0.92f, 2.25f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.68f, 1.09f, 1.25f),
                            new Vector3(-0.68f, 1.09f, 1.25f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 1.34f, 0.75f),
                            new Vector3(0.00f, 1.34f, -1.25f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 0.76f, -2.50f),
                        },
                        // 4 underside jets (wide hull — front + rear pairs).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.01f, 0.06f, 1.25f),
                            new Vector3(-1.01f, 0.06f, 1.25f),
                            new Vector3(1.01f, 0.06f, -1.25f),
                            new Vector3(-1.01f, 0.06f, -1.25f),
                        },
                    };
                case VehicleId.SubDagon:
                    // 2026-11-29 submarine: Dagon (Deep u3) —
                    // mounts measured from the converted OBJ bounds
                    // (W 2.60 x H 1.54 x L 5.00 m, nose +Z).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.65f, 0.85f, 2.25f),
                            new Vector3(-0.65f, 0.85f, 2.25f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.52f, 1.00f, 1.25f),
                            new Vector3(-0.52f, 1.00f, 1.25f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 1.23f, 0.75f),
                            new Vector3(0.00f, 1.23f, -1.25f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 0.69f, -2.50f),
                        },
                        // 2 underside jets (narrow hull — rear pair only).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.78f, 0.06f, -1.25f),
                            new Vector3(-0.78f, 0.06f, -1.25f),
                        },
                    };
                case VehicleId.SubDerketo:
                    // 2026-11-29 submarine: Derketo (Deep u4) —
                    // mounts measured from the converted OBJ bounds
                    // (W 1.59 x H 3.19 x L 5.00 m, nose +Z).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.40f, 1.75f, 2.25f),
                            new Vector3(-0.40f, 1.75f, 2.25f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.32f, 2.07f, 1.25f),
                            new Vector3(-0.32f, 2.07f, 1.25f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 2.55f, 0.75f),
                            new Vector3(0.00f, 2.55f, -1.25f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 0.71f, -2.50f),
                        },
                        // 2 underside jets (narrow hull — rear pair only).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.48f, 0.06f, -1.25f),
                            new Vector3(-0.48f, 0.06f, -1.25f),
                        },
                    };
                case VehicleId.SubNymphe:
                    // 2026-11-29 submarine: Nymphe (Deep u5) —
                    // mounts measured from the converted OBJ bounds
                    // (W 3.93 x H 1.08 x L 5.00 m, nose +Z).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.98f, 0.59f, 2.25f),
                            new Vector3(-0.98f, 0.59f, 2.25f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.79f, 0.70f, 1.25f),
                            new Vector3(-0.79f, 0.70f, 1.25f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 0.86f, 0.75f),
                            new Vector3(0.00f, 0.86f, -1.25f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 0.49f, -2.50f),
                        },
                        // 4 underside jets (wide hull — front + rear pairs).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.18f, 0.06f, 1.25f),
                            new Vector3(-1.18f, 0.06f, 1.25f),
                            new Vector3(1.18f, 0.06f, -1.25f),
                            new Vector3(-1.18f, 0.06f, -1.25f),
                        },
                    };
                case VehicleId.SubTitan:
                    // 2026-11-29 submarine: Titan (Deep u6) —
                    // mounts measured from the converted OBJ bounds
                    // (W 2.66 x H 2.12 x L 5.00 m, nose +Z).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.67f, 1.17f, 2.25f),
                            new Vector3(-0.67f, 1.17f, 2.25f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.53f, 1.38f, 1.25f),
                            new Vector3(-0.53f, 1.38f, 1.25f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 1.70f, 0.75f),
                            new Vector3(0.00f, 1.70f, -1.25f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 0.95f, -2.50f),
                        },
                        // 2 underside jets (narrow hull — rear pair only).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.80f, 0.06f, -1.25f),
                            new Vector3(-0.80f, 0.06f, -1.25f),
                        },
                    };
                case VehicleId.SubHyperion:
                    // 2026-11-29 submarine: Hyperion (Deep u7) —
                    // mounts measured from the converted OBJ bounds
                    // (W 4.67 x H 1.03 x L 5.00 m, nose +Z).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(1.17f, 0.57f, 2.25f),
                            new Vector3(-1.17f, 0.57f, 2.25f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.93f, 0.67f, 1.25f),
                            new Vector3(-0.93f, 0.67f, 1.25f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 0.82f, 0.75f),
                            new Vector3(0.00f, 0.82f, -1.25f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 0.46f, -2.50f),
                        },
                        // 4 underside jets (wide hull — front + rear pairs).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.40f, 0.06f, 1.25f),
                            new Vector3(-1.40f, 0.06f, 1.25f),
                            new Vector3(1.40f, 0.06f, -1.25f),
                            new Vector3(-1.40f, 0.06f, -1.25f),
                        },
                    };
                case VehicleId.SubPontos:
                    // 2026-11-29 submarine: Pontos (Deep u8) —
                    // mounts measured from the converted OBJ bounds
                    // (W 2.46 x H 2.59 x L 5.00 m, nose +Z).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.61f, 1.42f, 2.25f),
                            new Vector3(-0.61f, 1.42f, 2.25f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.49f, 1.68f, 1.25f),
                            new Vector3(-0.49f, 1.68f, 1.25f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 2.07f, 0.75f),
                            new Vector3(0.00f, 2.07f, -1.25f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 1.17f, -2.50f),
                        },
                        // 2 underside jets (narrow hull — rear pair only).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.74f, 0.06f, -1.25f),
                            new Vector3(-0.74f, 0.06f, -1.25f),
                        },
                    };
                case VehicleId.SubLir:
                    // 2026-11-29 submarine: Lir (Deep u9) —
                    // mounts measured from the converted OBJ bounds
                    // (W 3.64 x H 1.18 x L 5.00 m, nose +Z).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.91f, 0.65f, 2.25f),
                            new Vector3(-0.91f, 0.65f, 2.25f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.73f, 0.77f, 1.25f),
                            new Vector3(-0.73f, 0.77f, 1.25f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 0.94f, 0.75f),
                            new Vector3(0.00f, 0.94f, -1.25f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 0.53f, -2.50f),
                        },
                        // 4 underside jets (wide hull — front + rear pairs).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.09f, 0.06f, 1.25f),
                            new Vector3(-1.09f, 0.06f, 1.25f),
                            new Vector3(1.09f, 0.06f, -1.25f),
                            new Vector3(-1.09f, 0.06f, -1.25f),
                        },
                    };
                case VehicleId.SubAquarius:
                    // 2026-11-29 submarine: Aquarius (Deep u10) —
                    // mounts measured from the converted OBJ bounds
                    // (W 4.27 x H 2.12 x L 6.50 m, nose +Z).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(1.07f, 1.17f, 2.93f),
                            new Vector3(-1.07f, 1.17f, 2.93f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.85f, 1.38f, 1.62f),
                            new Vector3(-0.85f, 1.38f, 1.62f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 1.70f, 0.97f),
                            new Vector3(0.00f, 1.70f, -1.62f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 0.95f, -3.25f),
                        },
                        // 4 underside jets (wide hull — front + rear pairs).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.28f, 0.06f, 1.62f),
                            new Vector3(-1.28f, 0.06f, 1.62f),
                            new Vector3(1.28f, 0.06f, -1.62f),
                            new Vector3(-1.28f, 0.06f, -1.62f),
                        },
                    };
                case VehicleId.SeaQuest:
                    // 2026-12-01 submarine: SeaQuest (seaQuest DSV) —
                    // mounts measured from the converted OBJ bounds
                    // (W 1.25 x H 0.90 x L 9.00 m, nose +Z, vehicle
                    // space: mesh centre at GroundOffset 0.45).
                    // 2026-12-01 (Jesse): 3x scale — all mounts x3
                    // (mesh now W 3.76 x H 2.71 x L 27.00 m, centre
                    // at GroundOffset 1.35; mounts are root-space so
                    // plain x3 is exact).
                    // 2026-12-23 (Jesse, v490): 5x again — mounts x5
                    // for the 135 m hull (centre GroundOffset 6.75).
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                    {
                        new Vector3(4.65f, 7.50f, 60.75f),
                        new Vector3(-4.65f, 7.50f, 60.75f),
                    },
                    SecondaryMounts = new Vector3[]
                    {
                        new Vector3(3.75f, 9.00f, 33.75f),
                        new Vector3(-3.75f, 9.00f, 33.75f),
                    },
                    TurretMounts = new Vector3[]
                    {
                        new Vector3(0.00f, 14.25f, 22.50f),
                        new Vector3(0.00f, 14.25f, -33.75f),
                    },
                    EngineMounts = new Vector3[]
                    {
                        new Vector3(0.00f, 6.00f, -67.50f),
                    },
                    // 2 underside jets (narrow hull — rear pair).
                    ExhaustPorts = new Vector3[]
                    {
                        new Vector3(4.65f, 0.90f, -33.75f),
                        new Vector3(-4.65f, 0.90f, -33.75f),
                    },
                    };
                // 2026-12-08: 20 new submarines (enums 334..353) —
                // mounts derived from each spec's dims with the Deep
                // submarines' own proportions (verified against
                // SubIno / SubOkeanos / SeaQuest): primaries at
                // ±0.25W / 0.55H / 0.45L, secondaries at ±0.20W /
                // 0.65H / 0.25L, turrets at 0.80H / 0.15L and -0.25L,
                // engine at 0.45H / -0.50L, exhaust at ±0.30W / 0.06
                // / ±0.25L. Exhaust count follows the Deep narrow /
                // wide rule (W/L < 0.6: 2 rear jets only; >= 0.6:
                // front + rear pairs) — only LowPolySub and
                // ConceptSub are wide enough for four.
                case VehicleId.SubBenFranklin:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(1.43f, 4.28f, 6.75f),
                            new Vector3(-1.43f, 4.28f, 6.75f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(1.15f, 5.05f, 3.75f),
                            new Vector3(-1.15f, 5.05f, 3.75f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 6.22f, 2.25f),
                            new Vector3(0.00f, 6.22f, -3.75f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 3.50f, -7.50f),
                        },
                        // 2 underside jets (narrow hull — rear pair only).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.72f, 0.06f, -3.75f),
                            new Vector3(-1.72f, 0.06f, -3.75f),
                        },
                    };
                case VehicleId.SubLowPoly:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(2.33f, 3.93f, 4.05f),
                            new Vector3(-2.33f, 3.93f, 4.05f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(1.87f, 4.64f, 2.25f),
                            new Vector3(-1.87f, 4.64f, 2.25f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 5.71f, 1.35f),
                            new Vector3(0.00f, 5.71f, -2.25f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 3.21f, -4.50f),
                        },
                        // 4 underside jets (wide hull — front + rear pairs).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(2.80f, 0.06f, 2.25f),
                            new Vector3(-2.80f, 0.06f, 2.25f),
                            new Vector3(2.80f, 0.06f, -2.25f),
                            new Vector3(-2.80f, 0.06f, -2.25f),
                        },
                    };
                case VehicleId.SubBallistic:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(1.15f, 4.61f, 12.15f),
                            new Vector3(-1.15f, 4.61f, 12.15f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.92f, 5.44f, 6.75f),
                            new Vector3(-0.92f, 5.44f, 6.75f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 6.70f, 4.05f),
                            new Vector3(0.00f, 6.70f, -6.75f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 3.77f, -13.50f),
                        },
                        // 2 underside jets (narrow hull — rear pair only).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.38f, 0.06f, -6.75f),
                            new Vector3(-1.38f, 0.06f, -6.75f),
                        },
                    };
                case VehicleId.SubType214:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.72f, 4.63f, 10.80f),
                            new Vector3(-0.72f, 4.63f, 10.80f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.58f, 5.47f, 6.00f),
                            new Vector3(-0.58f, 5.47f, 6.00f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 6.74f, 3.60f),
                            new Vector3(0.00f, 6.74f, -6.00f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 3.79f, -12.00f),
                        },
                        // 2 underside jets (narrow hull — rear pair only).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.87f, 0.06f, -6.00f),
                            new Vector3(-0.87f, 0.06f, -6.00f),
                        },
                    };
                case VehicleId.SubKSSIII:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.78f, 3.71f, 11.70f),
                            new Vector3(-0.78f, 3.71f, 11.70f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.62f, 4.39f, 6.50f),
                            new Vector3(-0.62f, 4.39f, 6.50f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 5.40f, 3.90f),
                            new Vector3(0.00f, 5.40f, -6.50f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 3.04f, -13.00f),
                        },
                        // 2 underside jets (narrow hull — rear pair only).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.93f, 0.06f, -6.50f),
                            new Vector3(-0.93f, 0.06f, -6.50f),
                        },
                    };
                case VehicleId.SubType209:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(1.03f, 3.81f, 9.90f),
                            new Vector3(-1.03f, 3.81f, 9.90f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.82f, 4.51f, 5.50f),
                            new Vector3(-0.82f, 4.51f, 5.50f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 5.55f, 3.30f),
                            new Vector3(0.00f, 5.55f, -5.50f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 3.12f, -11.00f),
                        },
                        // 2 underside jets (narrow hull — rear pair only).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.23f, 0.06f, -5.50f),
                            new Vector3(-1.23f, 0.06f, -5.50f),
                        },
                    };
                case VehicleId.SubPoly1:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.60f, 1.73f, 5.40f),
                            new Vector3(-0.60f, 1.73f, 5.40f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.48f, 2.05f, 3.00f),
                            new Vector3(-0.48f, 2.05f, 3.00f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 2.52f, 1.80f),
                            new Vector3(0.00f, 2.52f, -3.00f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 1.42f, -6.00f),
                        },
                        // 2 underside jets (narrow hull — rear pair only).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.72f, 0.06f, -3.00f),
                            new Vector3(-0.72f, 0.06f, -3.00f),
                        },
                    };
                case VehicleId.SubPoly2:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.78f, 2.82f, 5.40f),
                            new Vector3(-0.78f, 2.82f, 5.40f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.62f, 3.33f, 3.00f),
                            new Vector3(-0.62f, 3.33f, 3.00f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 4.10f, 1.80f),
                            new Vector3(0.00f, 4.10f, -3.00f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 2.31f, -6.00f),
                        },
                        // 2 underside jets (narrow hull — rear pair only).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.93f, 0.06f, -3.00f),
                            new Vector3(-0.93f, 0.06f, -3.00f),
                        },
                    };
                case VehicleId.SubPoly3:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(1.38f, 4.48f, 5.40f),
                            new Vector3(-1.38f, 4.48f, 5.40f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(1.10f, 5.30f, 3.00f),
                            new Vector3(-1.10f, 5.30f, 3.00f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 6.52f, 1.80f),
                            new Vector3(0.00f, 6.52f, -3.00f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 3.67f, -6.00f),
                        },
                        // 2 underside jets (narrow hull — rear pair only).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.66f, 0.06f, -3.00f),
                            new Vector3(-1.66f, 0.06f, -3.00f),
                        },
                    };
                case VehicleId.SubYellowSubmersible:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(1.06f, 1.87f, 3.60f),
                            new Vector3(-1.06f, 1.87f, 3.60f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.85f, 2.21f, 2.00f),
                            new Vector3(-0.85f, 2.21f, 2.00f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 2.72f, 1.20f),
                            new Vector3(0.00f, 2.72f, -2.00f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 1.53f, -4.00f),
                        },
                        // 2 underside jets (narrow hull — rear pair only).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.27f, 0.06f, -2.00f),
                            new Vector3(-1.27f, 0.06f, -2.00f),
                        },
                    };
                case VehicleId.SubAtlanticExplorer:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(1.80f, 4.00f, 8.10f),
                            new Vector3(-1.80f, 4.00f, 8.10f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(1.44f, 4.73f, 4.50f),
                            new Vector3(-1.44f, 4.73f, 4.50f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 5.82f, 2.70f),
                            new Vector3(0.00f, 5.82f, -4.50f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 3.27f, -9.00f),
                        },
                        // 2 underside jets (narrow hull — rear pair only).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(2.16f, 0.06f, -4.50f),
                            new Vector3(-2.16f, 0.06f, -4.50f),
                        },
                    };
                case VehicleId.SubTitanSub:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.62f, 2.42f, 7.20f),
                            new Vector3(-0.62f, 2.42f, 7.20f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.50f, 2.86f, 4.00f),
                            new Vector3(-0.50f, 2.86f, 4.00f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 3.52f, 2.40f),
                            new Vector3(0.00f, 3.52f, -4.00f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 1.98f, -8.00f),
                        },
                        // 2 underside jets (narrow hull — rear pair only).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.75f, 0.06f, -4.00f),
                            new Vector3(-0.75f, 0.06f, -4.00f),
                        },
                    };
                case VehicleId.SubSciFi:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(1.82f, 3.80f, 7.20f),
                            new Vector3(-1.82f, 3.80f, 7.20f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(1.46f, 4.49f, 4.00f),
                            new Vector3(-1.46f, 4.49f, 4.00f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 5.52f, 2.40f),
                            new Vector3(0.00f, 5.52f, -4.00f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 3.11f, -8.00f),
                        },
                        // 2 underside jets (narrow hull — rear pair only).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(2.18f, 0.06f, -4.00f),
                            new Vector3(-2.18f, 0.06f, -4.00f),
                        },
                    };
                case VehicleId.SubConcept:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(3.08f, 1.91f, 8.10f),
                            new Vector3(-3.08f, 1.91f, 8.10f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(2.47f, 2.26f, 4.50f),
                            new Vector3(-2.47f, 2.26f, 4.50f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 2.78f, 2.70f),
                            new Vector3(0.00f, 2.78f, -4.50f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 1.56f, -9.00f),
                        },
                        // 4 underside jets (wide hull — front + rear pairs).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(3.70f, 0.06f, 4.50f),
                            new Vector3(-3.70f, 0.06f, 4.50f),
                            new Vector3(3.70f, 0.06f, -4.50f),
                            new Vector3(-3.70f, 0.06f, -4.50f),
                        },
                    };
                case VehicleId.SubSword:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(2.42f, 6.55f, 9.00f),
                            new Vector3(-2.42f, 6.55f, 9.00f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(1.93f, 7.75f, 5.00f),
                            new Vector3(-1.93f, 7.75f, 5.00f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 9.53f, 3.00f),
                            new Vector3(0.00f, 9.53f, -5.00f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 5.36f, -10.00f),
                        },
                        // 2 underside jets (narrow hull — rear pair only).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(2.90f, 0.06f, -5.00f),
                            new Vector3(-2.90f, 0.06f, -5.00f),
                        },
                    };
                case VehicleId.SubSpiritWalk:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.77f, 1.87f, 6.30f),
                            new Vector3(-0.77f, 1.87f, 6.30f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.62f, 2.22f, 3.50f),
                            new Vector3(-0.62f, 2.22f, 3.50f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 2.73f, 2.10f),
                            new Vector3(0.00f, 2.73f, -3.50f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 1.53f, -7.00f),
                        },
                        // 2 underside jets (narrow hull — rear pair only).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(0.93f, 0.06f, -3.50f),
                            new Vector3(-0.93f, 0.06f, -3.50f),
                        },
                    };
                case VehicleId.SubUlysses:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(2.66f, 2.23f, 11.25f),
                            new Vector3(-2.66f, 2.23f, 11.25f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(2.13f, 2.63f, 6.25f),
                            new Vector3(-2.13f, 2.63f, 6.25f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 3.24f, 3.75f),
                            new Vector3(0.00f, 3.24f, -6.25f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 1.82f, -12.50f),
                        },
                        // 2 underside jets (narrow hull — rear pair only).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(3.19f, 0.06f, -6.25f),
                            new Vector3(-3.19f, 0.06f, -6.25f),
                        },
                    };
                case VehicleId.SubUlyssesMiller:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(2.67f, 2.25f, 11.25f),
                            new Vector3(-2.67f, 2.25f, 11.25f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(2.14f, 2.66f, 6.25f),
                            new Vector3(-2.14f, 2.66f, 6.25f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 3.28f, 3.75f),
                            new Vector3(0.00f, 3.28f, -6.25f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 1.84f, -12.50f),
                        },
                        // 2 underside jets (narrow hull — rear pair only).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(3.20f, 0.06f, -6.25f),
                            new Vector3(-3.20f, 0.06f, -6.25f),
                        },
                    };
                case VehicleId.SubNautilus:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(1.10f, 1.85f, 11.25f),
                            new Vector3(-1.10f, 1.85f, 11.25f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.88f, 2.19f, 6.25f),
                            new Vector3(-0.88f, 2.19f, 6.25f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 2.70f, 3.75f),
                            new Vector3(0.00f, 2.70f, -6.25f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 1.52f, -12.50f),
                        },
                        // 2 underside jets (narrow hull — rear pair only).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(1.31f, 0.06f, -6.25f),
                            new Vector3(-1.31f, 0.06f, -6.25f),
                        },
                    };
                case VehicleId.SubCyclops:
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(1.85f, 4.22f, 10.80f),
                            new Vector3(-1.85f, 4.22f, 10.80f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(1.48f, 4.99f, 6.00f),
                            new Vector3(-1.48f, 4.99f, 6.00f),
                        },
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 6.14f, 3.60f),
                            new Vector3(0.00f, 6.14f, -6.00f),
                        },
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.00f, 3.45f, -12.00f),
                        },
                        // 2 underside jets (narrow hull — rear pair only).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(2.22f, 0.06f, -6.00f),
                            new Vector3(-2.22f, 0.06f, -6.00f),
                        },
                    };
                case VehicleId.SCHawk:
                    return new HardpointSet
                    {
                        // 6 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.2400f, 0.2000f, 2.7600f),
                            new Vector3(-0.2700f, 0.2000f, 2.7600f),
                            new Vector3(-0.0000f, 1.2100f, 1.6600f),
                            new Vector3(-0.0000f, 1.2400f, 1.4600f),
                            new Vector3(0.8900f, 0.2000f, 0.3300f),
                            new Vector3(1.3600f, 0.2000f, 0.3200f),
                        },
                        // 0 missile mounts (none found — empty array; missiles fall back to the muzzle).
                        SecondaryMounts = new Vector3[]
                        {
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.6100f, 0.0000f),
                            new Vector3(0.0000f, 1.5000f, -1.3800f),
                        },
                        // 4 engine mounts.
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(-0.7200f, 0.8000f, -2.7700f),
                            new Vector3(0.2200f, 0.5400f, -2.7000f),
                            new Vector3(0.0700f, 0.5400f, -2.7000f),
                            new Vector3(0.7000f, 0.8000f, -2.7700f),
                        },
                        // 4 underside jets, one per engine mount.
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-0.7200f, 0.0600f, -2.7700f),
                            new Vector3(0.2200f, 0.0600f, -2.7000f),
                            new Vector3(0.0700f, 0.0600f, -2.7000f),
                            new Vector3(0.7000f, 0.0600f, -2.7700f),
                        },
                    };
                case VehicleId.SCHornet:
                    return new HardpointSet
                    {
                        // 3 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(-0.0700f, 1.5500f, 1.2700f),
                            new Vector3(3.3200f, 0.9300f, 0.2400f),
                            new Vector3(-3.3200f, 0.9200f, 0.1700f),
                        },
                        // 0 missile mounts (none found — empty array; missiles fall back to the muzzle).
                        SecondaryMounts = new Vector3[]
                        {
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.9800f, 0.0000f),
                            new Vector3(0.0000f, 1.8400f, -1.3800f),
                        },
                        // 2 engine mounts.
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(-0.0700f, 0.9600f, -2.7700f),
                            new Vector3(0.1100f, 1.3700f, -1.9700f),
                        },
                        // 2 underside jets, one per engine mount.
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-0.0700f, 0.0600f, -2.7700f),
                            new Vector3(0.1100f, 0.0600f, -1.9700f),
                        },
                    };
                case VehicleId.SCMamba:
                    return new HardpointSet
                    {
                        // 6 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.2200f, 0.3200f, 3.2000f),
                            new Vector3(-0.2400f, 0.3200f, 3.1900f),
                            new Vector3(-0.2200f, 1.4800f, 1.6700f),
                            new Vector3(0.2400f, 1.4800f, 1.6600f),
                            new Vector3(-3.1300f, 0.4500f, 0.9400f),
                            new Vector3(3.1800f, 0.8600f, 0.9400f),
                        },
                        // 3 missile mounts.
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(-0.0000f, 0.9300f, -0.0100f),
                            new Vector3(1.0000f, 0.6500f, -0.0400f),
                            new Vector3(-1.0900f, 0.6500f, -0.0400f),
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(-0.0000f, 1.6200f, 0.0800f),
                            new Vector3(0.0000f, 1.5300f, -1.5000f),
                        },
                        // 7 engine mounts.
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(-0.4400f, 0.7700f, -2.6400f),
                            new Vector3(0.1800f, 1.0900f, -3.0200f),
                            new Vector3(-0.0000f, 0.7900f, -3.0200f),
                            new Vector3(0.4400f, 0.7700f, -2.6400f),
                            new Vector3(-1.5800f, 0.9500f, -2.3300f),
                            new Vector3(-0.1800f, 1.0900f, -3.0200f),
                            new Vector3(1.5800f, 0.9500f, -2.3300f),
                        },
                        // 7 underside jets, one per engine mount.
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-0.4400f, 0.0600f, -2.6400f),
                            new Vector3(0.1800f, 0.0600f, -3.0200f),
                            new Vector3(-0.0000f, 0.0600f, -3.0200f),
                            new Vector3(0.4400f, 0.0600f, -2.6400f),
                            new Vector3(-1.5800f, 0.0600f, -2.3300f),
                            new Vector3(-0.1800f, 0.0600f, -3.0200f),
                            new Vector3(1.5800f, 0.0600f, -2.3300f),
                        },
                    };
                case VehicleId.SCBrutus:
                    return new HardpointSet
                    {
                        // 3 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(1.9000f, 0.8100f, 1.7800f),
                            new Vector3(1.2000f, 0.8100f, 1.7800f),
                            new Vector3(-1.2800f, 1.1500f, 0.7300f),
                        },
                        // 0 missile mounts (none found — empty array; missiles fall back to the muzzle).
                        SecondaryMounts = new Vector3[]
                        {
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 2.6900f, 0.0000f),
                            new Vector3(0.0000f, 2.5000f, -1.7500f),
                        },
                        // 3 engine mounts.
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(-0.0000f, 1.0600f, -3.5600f),
                            new Vector3(0.9700f, 0.7200f, -3.2900f),
                            new Vector3(-0.9700f, 0.7200f, -3.2900f),
                        },
                        // 3 underside jets, one per engine mount.
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-0.0000f, 0.0600f, -3.5600f),
                            new Vector3(0.9700f, 0.0600f, -3.2900f),
                            new Vector3(-0.9700f, 0.0600f, -3.2900f),
                        },
                    };
                case VehicleId.SCDoomRider:
                case VehicleId.SCDoomRiderEmber:
                case VehicleId.SCDoomRiderCrimson:
                    return new HardpointSet
                    {
                        // 4 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.9400f, 1.0200f, 2.9000f),
                            new Vector3(-0.9300f, 1.0200f, 2.9000f),
                            new Vector3(0.3600f, 2.0800f, 1.8900f),
                            new Vector3(-0.3200f, 2.0900f, 1.8900f),
                        },
                        // 1 missile mounts.
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.9100f, 0.0300f),
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 2.2400f, 0.0000f),
                            new Vector3(0.0000f, 2.0900f, -2.0000f),
                        },
                        // 4 engine mounts.
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(-0.4300f, 1.2200f, -3.5300f),
                            new Vector3(0.4300f, 1.2200f, -3.5300f),
                            new Vector3(0.9000f, 1.2400f, -3.5300f),
                            new Vector3(-0.8900f, 1.2200f, -3.5300f),
                        },
                        // 4 underside jets, one per engine mount.
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-0.4300f, 0.0600f, -3.5300f),
                            new Vector3(0.4300f, 0.0600f, -3.5300f),
                            new Vector3(0.9000f, 0.0600f, -3.5300f),
                            new Vector3(-0.8900f, 0.0600f, -3.5300f),
                        },
                    };
                case VehicleId.SCExecutor:
                case VehicleId.SCExecutorSlate:
                case VehicleId.SCExecutorEmber:
                    return new HardpointSet
                    {
                        // 6 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.2500f, 0.2000f, 3.5100f),
                            new Vector3(-0.3000f, 0.2000f, 3.5100f),
                            new Vector3(0.2700f, 1.9500f, 2.3900f),
                            new Vector3(-0.3000f, 1.9500f, 2.3900f),
                            new Vector3(0.8200f, 1.7100f, 2.2700f),
                            new Vector3(-0.8300f, 1.7100f, 2.2700f),
                        },
                        // 1 missile mounts.
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(-0.0000f, 1.4100f, 1.3000f),
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 3.6000f, 0.0000f),
                            new Vector3(0.0000f, 3.3400f, -2.0000f),
                        },
                        // 6 engine mounts.
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(-0.5800f, 1.1300f, -2.7500f),
                            new Vector3(0.9700f, 0.9000f, -2.7500f),
                            new Vector3(2.0100f, 0.7200f, -0.2100f),
                            new Vector3(-2.0300f, 0.6300f, -0.2100f),
                            new Vector3(0.5800f, 1.1300f, -2.7500f),
                            new Vector3(-0.9700f, 0.9000f, -2.7500f),
                        },
                        // 6 underside jets, one per engine mount.
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-0.5800f, 0.0600f, -2.7500f),
                            new Vector3(0.9700f, 0.0600f, -2.7500f),
                            new Vector3(2.0100f, 0.0600f, -0.2100f),
                            new Vector3(-2.0300f, 0.0600f, -0.2100f),
                            new Vector3(0.5800f, 0.0600f, -2.7500f),
                            new Vector3(-0.9700f, 0.0600f, -2.7500f),
                        },
                    };
                case VehicleId.SCGorilla:
                case VehicleId.SCGorillaCrimson:
                case VehicleId.SCGorillaJade:
                    return new HardpointSet
                    {
                        // 1 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(-0.0000f, 3.1000f, -0.3000f),
                        },
                        // 0 missile mounts (none found — empty array; missiles fall back to the muzzle).
                        SecondaryMounts = new Vector3[]
                        {
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 2.9400f, 0.0000f),
                            new Vector3(0.0000f, 2.7300f, -2.7500f),
                        },
                        // 2 engine mounts (measured 2026-12-01: the stern-centre
                        // default floated 0.85 m off the hull — the real engines
                        // are the two rearmost lobes, X +/-1.24, root Y 2.04, Z -5.47).
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(-1.2400f, 2.0400f, -5.4700f),
                            new Vector3(1.2400f, 2.0400f, -5.4700f),
                        },
                        // 2 underside jets, one per engine mount (ESTIMATED stern pair — no Engine GOs in the prefab).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-2.2700f, 0.0600f, -3.8500f),
                            new Vector3(2.2700f, 0.0600f, -3.8500f),
                        },
                    };
                case VehicleId.SCHippo:
                    return new HardpointSet
                    {
                        // 3 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.7900f, 2.1700f, 1.5100f),
                            new Vector3(-0.8000f, 2.1700f, 1.5100f),
                            new Vector3(0.0000f, 2.1200f, -4.6500f),
                        },
                        // 0 missile mounts (none found — empty array; missiles fall back to the muzzle).
                        SecondaryMounts = new Vector3[]
                        {
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 2.5400f, 0.0000f),
                            new Vector3(0.0000f, 2.3600f, -2.7500f),
                        },
                        // 1 engine mounts (stern default — no Engine GOs in the prefab).
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.3400f, -5.3500f),
                        },
                        // 2 underside jets, one per engine mount (ESTIMATED stern pair — no Engine GOs in the prefab).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-2.0900f, 0.0600f, -3.8500f),
                            new Vector3(2.0900f, 0.0600f, -3.8500f),
                        },
                    };
                case VehicleId.SCRex:
                    return new HardpointSet
                    {
                        // 3 gun muzzles (_Muzzle tips, measured).
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(-0.0300f, 2.4400f, -0.7100f),
                            new Vector3(-0.9400f, 2.2000f, -5.1700f),
                            new Vector3(0.9300f, 2.2000f, -5.1700f),
                        },
                        // 0 missile mounts (none found — empty array; missiles fall back to the muzzle).
                        SecondaryMounts = new Vector3[]
                        {
                        },
                        // Slot 1 = dorsal mid-ship, slot 2 = dorsal rear (ESTIMATED — no Turret GOs in the prefab).
                        TurretMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 2.4200f, 0.0000f),
                            new Vector3(0.0000f, 2.2500f, -3.2500f),
                        },
                        // 1 engine mounts (stern default — no Engine GOs in the prefab).
                        EngineMounts = new Vector3[]
                        {
                            new Vector3(0.0000f, 1.2800f, -6.3500f),
                        },
                        // 2 underside jets, one per engine mount (ESTIMATED stern pair — no Engine GOs in the prefab).
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-2.1000f, 0.0600f, -4.5500f),
                            new Vector3(2.1000f, 0.0600f, -4.5500f),
                        },
                    };
                case VehicleId.VolNoor:
                    // 2026-12-03 build #59 (hardpoint audit): GoF1 Vol Noor
                    // uses the byte-identical GoF2 Vol Noor mesh
                    // (ship_042_retro.aem; staged OBJs byte-identical, MD5
                    // 3186912d7696a91136568e93457225af) with identical spec
                    // (5.267 x 0.899 x 6.00 m, GroundOffset 0.45) — copy
                    // Gof2VolNoor's mounts verbatim (verified original GoF2
                    // mounts, weapons_hd.bin idx 42). Was on the Mammoth
                    // defaults (guns 0.85 m ahead of the nose).
                    return Gof2ShipSpecs.Hardpoints(VehicleId.Gof2VolNoor);
                default: // Mammoth
                    // 2026-11-29 gof2ships: converted GoF2 stock ships derive
                    // their hardpoints from the REAL GoF2 mounts (weapons_hd.bin,
                    // see Gof2ShipSpecs.Hardpoints) — the Mammoth defaults would
                    // float the guns/turrets/exhaust off a 6 m ship.
                    if (Gof2ShipSpecs.IsImported(id))
                    {
                        return Gof2ShipSpecs.Hardpoints(id);
                    }
                    // 2026-12-02 crashdrive2: the 35 Crash Drive 2
                    // cars derive their mounts from their own spec
                    // dims (real metres, origin at ground under the
                    // model centre) — the Mammoth defaults would
                    // float the guns/turrets/exhaust off a 1.5-6 m
                    // car. Guns near the nose, turrets on the roof,
                    // engine mount rear-centre, fly jets at the four
                    // underside corners.
                    CrashDrive2VehicleSpec cd2Spec = CrashDrive2VehicleSpecs.Get(id);
                    if (cd2Spec != null)
                    {
                        float w = cd2Spec.Width, h = cd2Spec.Height, l = cd2Spec.Length;
                        Vector3[] primaryMounts = new Vector3[]
                        {
                            new Vector3(w * 0.30f, h * 0.75f, l * 0.48f),
                            new Vector3(-w * 0.30f, h * 0.75f, l * 0.48f),
                        };
                        Vector3[] turretMounts = new Vector3[]
                        {
                            new Vector3(0f, h * 1.02f, l * 0.15f),
                            new Vector3(0f, h * 1.02f, -l * 0.25f),
                        };
                        // 2026-12-03 build #59 (hardpoint audit): the 6 CD2
                        // tanks have ONE central barrel (muzzle at the barrel
                        // tip) and ONE turret pivoting on its base — not the
                        // generic formula's twin sponson guns + roof turret
                        // (which floats above the whole vehicle). Muzzle /
                        // turret pivot from the CD2 prefab turret/gun
                        // Transforms + level1 shootingPoint (muzzle tip =
                        // fire origin, proven to <=25 mm); secondaries /
                        // engine / exhaust keep the formula values (CD2 has
                        // no missiles/secondary weapons — no original data).
                        // PadTurretMounts supplies the 2nd slot 1 m behind
                        // the centreline pivot.
                        Vector3 cd2ColliderCenter = new Vector3(0f, h * 0.5f, 0f);
                        Vector3 cd2ColliderSize = new Vector3(w, h, l);
                        switch (id)
                        {
                            case VehicleId.CD2Tank:
                                primaryMounts = new Vector3[]
                                {
                                    new Vector3(-0.009f, 2.142f, 5.124f),
                                };
                                turretMounts = HardpointSet.PadTurretMounts(
                                    new Vector3[]
                                    {
                                        new Vector3(0.022f, 1.684f, -0.787f),
                                    }, cd2ColliderCenter, cd2ColliderSize);
                                break;
                            case VehicleId.CD2TankFastfire:
                                primaryMounts = new Vector3[]
                                {
                                    new Vector3(-0.010f, 2.888f, 3.945f),
                                };
                                turretMounts = HardpointSet.PadTurretMounts(
                                    new Vector3[]
                                    {
                                        new Vector3(0.008f, 2.274f, -0.619f),
                                    }, cd2ColliderCenter, cd2ColliderSize);
                                break;
                            case VehicleId.CD2TankHeavy:
                                primaryMounts = new Vector3[]
                                {
                                    new Vector3(0.001f, 3.048f, 5.259f),
                                };
                                turretMounts = HardpointSet.PadTurretMounts(
                                    new Vector3[]
                                    {
                                        new Vector3(0.000f, 2.318f, -1.558f),
                                    }, cd2ColliderCenter, cd2ColliderSize);
                                break;
                            case VehicleId.CD2TankLight:
                                primaryMounts = new Vector3[]
                                {
                                    new Vector3(0.005f, 2.014f, 3.770f),
                                };
                                turretMounts = HardpointSet.PadTurretMounts(
                                    new Vector3[]
                                    {
                                        new Vector3(0.000f, 1.704f, -0.575f),
                                    }, cd2ColliderCenter, cd2ColliderSize);
                                break;
                            case VehicleId.CD2TankRegular:
                                primaryMounts = new Vector3[]
                                {
                                    new Vector3(0.012f, 2.148f, 5.129f),
                                };
                                turretMounts = HardpointSet.PadTurretMounts(
                                    new Vector3[]
                                    {
                                        new Vector3(0.009f, 1.815f, -0.893f),
                                    }, cd2ColliderCenter, cd2ColliderSize);
                                break;
                            case VehicleId.CD2TankSmasher:
                                primaryMounts = new Vector3[]
                                {
                                    new Vector3(-0.008f, 3.477f, 3.176f),
                                };
                                turretMounts = HardpointSet.PadTurretMounts(
                                    new Vector3[]
                                    {
                                        new Vector3(0.000f, 2.951f, -0.282f),
                                    }, cd2ColliderCenter, cd2ColliderSize);
                                break;
                        }
                        return new HardpointSet
                        {
                            PrimaryMounts = primaryMounts,
                            SecondaryMounts = new Vector3[]
                            {
                                new Vector3(w * 0.30f, h * 0.85f, l * 0.30f),
                                new Vector3(-w * 0.30f, h * 0.85f, l * 0.30f),
                            },
                            TurretMounts = turretMounts,
                            EngineMounts = new Vector3[]
                            {
                                new Vector3(0f, h * 0.35f, -l * 0.5f),
                            },
                            ExhaustPorts = new Vector3[]
                            {
                                new Vector3(-w * 0.35f, 0.06f, l * 0.35f),
                                new Vector3(w * 0.35f, 0.06f, l * 0.35f),
                                new Vector3(-w * 0.35f, 0.06f, -l * 0.35f),
                                new Vector3(w * 0.35f, 0.06f, -l * 0.35f),
                            },
                        };
                    }
                    // 2026-12-01 exhaust placement: vehicles with no measured
                    // engine mounts (GoF1 ships, GLB garage cars, Magic School
                    // Buses, Zephyr / VolNoor / MoonRover / MoonHauler) get
                    // their engine mount from their OWN spec — rear centre at
                    // the model's own ground offset and half-length — instead
                    // of the Mammoth (0, 1.0, -3.55), which floats off short
                    // ships and buries into long ones. Guns / turrets / ports
                    // stay the Mammoth defaults (exhaust only).
                    Vector3 engineMount = new Vector3(0f, 1.0f, -3.55f);
                    GarageVehicleSpec spec = GarageVehicleSpecs.Get(id);
                    if (spec != null && spec.Length > 0f)
                    {
                        engineMount = new Vector3(0f, spec.GroundOffset, -spec.FrontZ);
                    }
                    // 2026-12-18 build #403 (Jesse: turrets detached on
                    // some ships): the 31 garage-spec vehicles that fall
                    // through to here (Nemesis, TerzoMillennio, the
                    // hovercars, GoF1 Icarus..Zephyr, MoonRover,
                    // MagicSchoolBusNormal, ...) kept the Mammoth turret
                    // mounts (0, 2.53, 2.2) / (0, 2.53, -1.4) — floating
                    // ~1 m above their 1-2 m hulls, i.e. detached.
                    // Derive both mounts from the vehicle's OWN spec
                    // dims like the CD2 formula: on the roofline
                    // (HoverLift + Height), front/rear of centre. The
                    // Mammoth itself has no spec and keeps its mounts.
                    Vector3[] fallthroughTurretMounts = new Vector3[]
                    {
                        new Vector3(0f, 2.53f, 2.2f),
                        new Vector3(0f, 2.53f, -1.4f),
                    };
                    if (spec != null && spec.Length > 0f && spec.Height > 0f)
                    {
                        float roofY = spec.HoverLift + spec.Height + 0.03f;
                        fallthroughTurretMounts = new Vector3[]
                        {
                            new Vector3(0f, roofY, spec.Length * 0.15f),
                            new Vector3(0f, roofY, -spec.Length * 0.25f),
                        };
                    }
                    // 2026-12-01: six models whose rear is sloped or open at
                    // the mount height, so -FrontZ floats 0.5-0.9 m behind
                    // the rear face (measured against the mesh). Override
                    // with the measured rear-face z at the mount height
                    // (MoonHauler's bed is open at the centreline, so its
                    // mount sits on the bed-floor rear edge instead).
                    switch (id)
                    {
                        case VehicleId.RetroCar: engineMount = new Vector3(0f, 0.72f, -1.70f); break;
                        case VehicleId.Corvette: engineMount = new Vector3(0f, 0.74f, -2.00f); break;
                        case VehicleId.MagicSchoolBus: engineMount = new Vector3(0f, 1.01f, -1.92f); break;
                        case VehicleId.Rhino: engineMount = new Vector3(0f, 1.26f, -2.41f); break;
                        case VehicleId.Skanarr: engineMount = new Vector3(0f, 0.97f, -1.76f); break;
                        case VehicleId.MoonHauler: engineMount = new Vector3(0f, 1.98f, -3.53f); break;
                    }
                    return new HardpointSet
                    {
                        PrimaryMounts = new Vector3[]
                        {
                            new Vector3(0.7f, 1.2f, 3.85f),
                            new Vector3(-0.7f, 1.2f, 3.85f),
                        },
                        SecondaryMounts = new Vector3[]
                        {
                            new Vector3(0.7f, 1.5f, 2.6f),
                            new Vector3(-0.7f, 1.5f, 2.6f),
                        },
                        TurretMounts = fallthroughTurretMounts,
                        EngineMounts = new Vector3[]
                        {
                            engineMount,
                        },
                        ExhaustPorts = new Vector3[]
                        {
                            new Vector3(-0.75f, 0.45f, 2.2f),
                            new Vector3(0.75f, 0.45f, 2.2f),
                            new Vector3(-0.75f, 0.45f, -2.2f),
                            new Vector3(0.75f, 0.45f, -2.2f),
                        },
                    };
            }
        }

        /// <summary>
        /// Hardpoints for a mod vehicle: mod.json fields when present,
        /// else derivations. Import-time sanitising happens in
        /// ModManager.LoadDef (HardpointSet.SanitizeModMounts) — ForMod
        /// only ever sees valid mounts or null. Turret mounts are ALWAYS padded to
        /// exactly 2 (see HardpointSet.PadTurretMounts). Primary /
        /// secondary default to a single centre mount at the nose.
        /// Exhaust: mod.json exhaustPorts when present, else derived
        /// from the mesh itself (DeriveExhaustFromMesh — the mesh's
        /// own underside, never the collider corners), else the old
        /// collider-corner fallback.
        /// </summary>
        public static HardpointSet ForMod(ModVehicleDef def, Mesh mesh)
        {
            HardpointSet set = new HardpointSet();
            float frontZ = def.FrontZ > 0f ? def.FrontZ : 2.1f;
            set.PrimaryMounts = def.PrimaryMounts != null && def.PrimaryMounts.Length > 0
                ? HardpointSet.Copy(def.PrimaryMounts)
                : new Vector3[] { new Vector3(0f, 1.3f, frontZ + 0.3f) };
            set.SecondaryMounts = def.SecondaryMounts != null && def.SecondaryMounts.Length > 0
                ? HardpointSet.Copy(def.SecondaryMounts)
                : new Vector3[] { new Vector3(0f, 1.5f, frontZ * 0.6f) };
            set.TurretMounts = HardpointSet.PadTurretMounts(
                def.TurretMounts, def.ColliderCenter, def.ColliderSize);
            set.EngineMounts = def.EngineMounts != null && def.EngineMounts.Length > 0
                ? HardpointSet.Copy(def.EngineMounts)
                : new Vector3[] { new Vector3(0f, 0.9f, -frontZ) };
            if (def.ExhaustPorts != null && def.ExhaustPorts.Length > 0)
            {
                set.ExhaustPorts = HardpointSet.Copy(def.ExhaustPorts);
            }
            else if (mesh != null)
            {
                set.ExhaustPorts = DeriveExhaustFromMesh(mesh, def.Scale, def.GroundOffset);
            }
            else
            {
                set.ExhaustPorts = DefaultExhaustFromCollider(
                    def.ColliderCenter, def.ColliderSize);
            }
            return set;
        }

        /// <summary>
        /// The pre-hardpoint fallback: four corner jets from the
        /// collider footprint (0.15 m inboard of the half-width,
        /// 0.4 m inboard of the half-length, floor = collider bottom).
        /// Kept only for meshes that cannot be read (and for the
        /// raider, whose corners were measured). Mod meshes go
        /// through DeriveExhaustFromMesh instead — the collider
        /// corners are what put the Batwing's jets OUTSIDE its wings
        /// (collider 4.17 m wide, but the wing planform at z ±2.6 is
        /// only ~±1.4 m wide).
        /// </summary>
        public static Vector3[] DefaultExhaustFromCollider(
            Vector3 colliderCenter, Vector3 colliderSize)
        {
            float halfWidth = colliderSize.x * 0.5f - 0.15f;
            float halfLength = colliderSize.z * 0.5f - 0.4f;
            float floorY = Mathf.Max(colliderCenter.y - colliderSize.y * 0.5f - 0.07f, 0.06f);
            return new Vector3[]
            {
                new Vector3(-halfWidth, floorY, halfLength),
                new Vector3(halfWidth, floorY, halfLength),
                new Vector3(-halfWidth, floorY, -halfLength),
                new Vector3(halfWidth, floorY, -halfLength),
            };
        }

        /// <summary>
        /// Derives fly-exhaust jets from the mesh's OWN underside
        /// (2026-11-29, Jesse: "those four underside engine exhaust
        /// ports should be based on the actual geometry of the model
        /// itself" / "don't always use four underside exhaust for
        /// each model"). The mesh vertices are in Unity model space
        /// (RuntimeGlbLoader already negated Z; .obj/.aem are loaded
        /// nose-forward), pre-scale — they are scaled by def.Scale
        /// and lifted by def.GroundOffset into root space here.
        ///
        /// Method: take the vertices in the lowest 15% of the
        /// model's height, bucket them into 0.5 m x/z cells, and
        /// keep the densest cells (up to 4, at least 0.8 m apart) —
        /// the jets sit where the underside actually has surface,
        /// at each cell's lowest y (jet centre = floor - 0.07,
        /// clamped to &gt;= 0.06 so a jet never dips below the ground).
        /// A flat wide underside yields 4 mid-body jets; a narrow
        /// keel yields fewer.
        ///
        /// PROVEN on the re-issued Batwing GLB
        /// (~/workspace/batwing_mod_work/Batwing/batwing.glb, scale
        /// 0.06017, groundOffset 0.6): underside band y &lt; 0.185,
        /// 29,310 verts. Densest cells: (-1.5, 1.5), (1.5, 1.5),
        /// (-1.5, 0.5), (1.5, 0.5) — all under solid wing (the wing
        /// spans |x| &lt;= 2.0 at those z, verified against the mesh).
        /// Result: 4 jets at (±1.5, 0.06, 1.5) and (±1.5, 0.06, 0.5).
        /// The OLD collider-corner jets were at (±1.94, 0.06, ±2.6)
        /// — outside the wing planform at z ±2.6 (wing only ±1.4
        /// wide there), which is exactly the floating-jets bug in
        /// Jesse's screenshots. The model's very lowest structure
        /// is a centreline keel (x ≈ 0, z 0..1.8, y ≈ 0.01) — too
        /// few verts to win a density cell, so the jets sit under
        /// the wings, not on the keel; the Shipbuilder (or a
        /// mod.json exhaustPorts entry) can place keel jets instead.
        /// </summary>
        public static Vector3[] DeriveExhaustFromMesh(Mesh mesh, float scale, float groundOffset)
        {
            Vector3[] verts = mesh.vertices;
            if (verts == null || verts.Length == 0 || scale <= 0f)
            {
                return new Vector3[0];
            }
            float minY = float.MaxValue;
            float maxY = float.MinValue;
            for (int i = 0; i < verts.Length; i++)
            {
                float y = verts[i].y * scale + groundOffset;
                if (y < minY)
                {
                    minY = y;
                }
                if (y > maxY)
                {
                    maxY = y;
                }
            }
            float bandTop = minY + (maxY - minY) * 0.15f;
            // 0.5 m cells, keyed by packed ints (x,z in half-metres).
            // A Dictionary avoids a fixed grid over an unknown span.
            System.Collections.Generic.Dictionary<long, CellAcc> cells =
                new System.Collections.Generic.Dictionary<long, CellAcc>();
            for (int i = 0; i < verts.Length; i++)
            {
                float x = verts[i].x * scale;
                float y = verts[i].y * scale + groundOffset;
                float z = verts[i].z * scale;
                if (y >= bandTop)
                {
                    continue;
                }
                int cx = Mathf.RoundToInt(x * 2f);
                int cz = Mathf.RoundToInt(z * 2f);
                long key = ((long)cx << 32) | (uint)cz;
                CellAcc acc;
                if (!cells.TryGetValue(key, out acc))
                {
                    acc = new CellAcc();
                    acc.x = cx * 0.5f;
                    acc.z = cz * 0.5f;
                    acc.minY = y;
                    cells[key] = acc;
                }
                acc.count++;
                if (y < acc.minY)
                {
                    acc.minY = y;
                }
            }
            if (cells.Count == 0)
            {
                return new Vector3[0];
            }
            System.Collections.Generic.List<CellAcc> ranked =
                new System.Collections.Generic.List<CellAcc>(cells.Values);
            ranked.Sort(delegate (CellAcc a, CellAcc b) { return b.count.CompareTo(a.count); });
            System.Collections.Generic.List<Vector3> ports =
                new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i < ranked.Count && ports.Count < 4; i++)
            {
                CellAcc cell = ranked[i];
                bool tooClose = false;
                for (int j = 0; j < ports.Count; j++)
                {
                    float dx = cell.x - ports[j].x;
                    float dz = cell.z - ports[j].z;
                    if (dx * dx + dz * dz < 0.8f * 0.8f)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose)
                {
                    continue;
                }
                float jetY = Mathf.Max(cell.minY - 0.07f, 0.06f);
                ports.Add(new Vector3(cell.x, jetY, cell.z));
            }
            return ports.ToArray();
        }

        private sealed class CellAcc
        {
            public float x;
            public float z;
            public float minY;
            public int count;
        }
    }
}
