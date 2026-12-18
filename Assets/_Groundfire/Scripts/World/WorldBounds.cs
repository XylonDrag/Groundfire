// Groundfire — world bounds warning (DESIGN.md §1).
// Shows the HUD warning "Turn back — edge of the Dustlands" 30 m
// before any ocean limit, once outside the landmass — never inside
// it, never in space. The clamp itself (land rect inset 20 m on
// land, ocean rect inset 20 m outside it; NPCs ±980) lives in
// VehicleController — this script only warns, it never moves the
// vehicle.
using UnityEngine;

namespace Groundfire
{
    public class WorldBounds : MonoBehaviour
    {
        private float warnTimer;

        private void Update()
        {
            Transform target = PlayerTransform();
            if (target == null)
            {
                return;
            }
            // 2026-11-29 jump gate: the player is 8 km out in space
            // — the ground-world edge warning does not apply there.
            if (JumpGateSystem.IsInSpace)
            {
                return;
            }
            Vector3 p = target.position;
            // 2026-12-02 (build #27 — CD2 stunt area): the stunt rect
            // is far outside every ocean rect, so the edge check below
            // would warn constantly there. The stunt area is its own
            // region with its own fence (VehicleController clamps to
            // the stunt rect) — no warning.
            if (StuntArea.Contains(p.x, p.z))
            {
                return;
            }
            // 2026-11-30 (Jesse: ocean on all sides): the warning
            // covers the playable rect — never inside the landmass
            // (land-rect edges don't warn while on land: crossing
            // one just puts you in the ocean, which is still
            // playable — so no warning on the beach, the bridge or
            // the rig deck), and 30 m before any ocean limit once
            // outside it: |x| past 4950, z past -2650 / 4950 (the
            // clamp limits are 20 m inside the ocean rect, so the
            // warning fires 30 m before the clamp, 50 m inside the
            // ocean edge). On land past the land rect but far from
            // an ocean limit — the beach, the bridge, the rig —
            // there is nothing to warn about.
            // 2026-12-02 (build 16 world layer): the rects are the
            // CURRENT world's — the Vossk ocean rect is the Terran
            // rect + 20,000 m on X, so the old symmetric |x| check
            // would warn everywhere in Vossk. The two-sided X check
            // below is exactly equivalent to the old |x| check in
            // Terran (the Terran ocean rect is symmetric, -5000..5000).
            WorldId world = GameManager.CurrentWorld;
            // 2026-12-08 (build #266 — Water World): NO edge
            // warning — the ocean IS the world (design §1, §11).
            // LandMin/MaxFor(Water) is an empty rect (see
            // Enums.cs), so IsOutsideLandRectFor(Water) is true
            // everywhere and the check below would warn 50 m
            // inside every ocean edge — but Water has no beach/
            // land edge to warn about. The carve-out lives here
            // at the call site because IsOutsideLandRectFor
            // itself is in Core/Enums.cs (Worker A's file).
            if (world == WorldId.Water)
            {
                return;
            }
            bool pastEdge = WorldData.IsOutsideLandRectFor(p, world)
                && (p.x < WorldData.OceanMinXFor(world) + 50f
                    || p.x > WorldData.OceanMaxXFor(world) - 50f
                    || p.z < WorldData.OceanMinZFor(world) + 50f
                    || p.z > WorldData.OceanMaxZFor(world) - 50f);
            if (!pastEdge)
            {
                return;
            }
            warnTimer -= Time.deltaTime;
            if (warnTimer > 0f)
            {
                return;
            }
            if (HUD.Instance != null)
            {
                // 2026-12-02 (build 17): the wording is world-aware
                // — the Vossk homeworld has no Dustlands. (No region
                // name is invented for Vossk; Jesse can rename it.)
                // 2026-12-05 (build #145 — Void homeworld): the
                // Void warning the same way. The rects above are
                // already the current world's (OceanMin/MaxXFor
                // route through WorldOffsetFor, +40,000 m X in
                // Void — build #144), so no rect change was needed
                // here, only the wording.
                HUD.Instance.ShowMessage(world == WorldId.Void
                    ? "Turn back — edge of the Void homeworld"
                    : world == WorldId.Vossk
                    ? "Turn back — edge of the Vossk homeworld"
                    : world == WorldId.Mars
                    ? "Turn back — edge of the Martian Prime homeworld"
                    // 2026-12-12 (build #377 — Sol planet worlds)
                    : world == WorldId.Mercury
                    ? "Turn back — edge of the Mercury homeworld"
                    : world == WorldId.Venus
                    ? "Turn back — edge of the Venus homeworld"
                    : world == WorldId.Jupiter
                    ? "Turn back — edge of the Jupiter homeworld"
                    : world == WorldId.Saturn
                    ? "Turn back — edge of the Saturn homeworld"
                    : world == WorldId.Uranus
                    ? "Turn back — edge of the Uranus homeworld"
                    : world == WorldId.Neptune
                    ? "Turn back — edge of the Neptune homeworld"
                    : world == WorldId.Pluto
                    ? "Turn back — edge of the Pluto homeworld"
                    : world == WorldId.Earth // build #383
                    ? "Turn back — edge of the Earth homeworld"
                    // 2026-12-15 (build #390 / v382 — Dune
                    // system): rects above already route by
                    // world offset; only the wording is Dune's.
                    : WorldData.IsGenericPlanetWorld(world)
                    ? "Turn back — edge of the " + DuneData.NameFor(world) + " homeworld"
                    : "Turn back — edge of the Dustlands", 2f);
            }
            warnTimer = 2f;
        }

        private Transform PlayerTransform()
        {
            if (GameManager.Instance != null && GameManager.Instance.PlayerVehicle != null)
            {
                return GameManager.Instance.PlayerVehicle.transform;
            }
            if (Camera.main != null)
            {
                return Camera.main.transform;
            }
            return null;
        }
    }
}
