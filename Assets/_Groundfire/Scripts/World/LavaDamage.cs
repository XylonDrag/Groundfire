// Groundfire — Void lava damage (2026-12-05, build #146 — Void homeworld).
//
// The Void world's oceans are lava. A player vehicle in the lava
// loses hull at MaxHealth/30 per second — about 30 s from full
// hull to explosion — with toasts on entry, at 15 s remaining
// and at 5 s remaining. At 0 hull the normal destruction path
// runs (VehicleHealth -> RespawnPlayer); the explosion visual is
// the stall-impact pattern (RaiderExplosionFX + lethal hull
// damage), reused, not a new explosion.
//
// "In lava" = CurrentWorld == Void AND y in the surface layer
// [WaterY - LavaSurfaceLayerDepth, WaterY + LavaSurfaceContact]
// AND over the lava sea AND inside the built lava rect AND the
// seabed below the surface. The +1.0 m above is the
// surface-contact allowance: a vehicle driving on the lava
// surface sits at y = WaterY (see VehicleController.GroundY,
// which floors the ground to the lava surface in Void), so the
// threshold must sit above the surface to count it; a flyer at
// the 2 m fly floor (y = WaterY + 2) stays clear of it, so
// normal low flight never ticks. The 2.0 m below is the layer
// itself (2026-12-05, build #162 — Jesse: fly below the lava
// in the Void): a ship crossing the plane passes through it and
// drains while it does. Below the layer, the sub-lava space
// underneath is a 10-second fuse (2026-12-06, build #185) —
// it is NOT safe to cruise there anymore. The seabed
// check keeps dry beach sand above the lava plane from burning
// (the ramp within 30 m of shore rises above WaterY while the
// vehicle is still outside the land rect); the lava-rect check
// keeps the inter-world gap — which has no lava surface built —
// from burning a flyer who dips low there while CurrentWorld is
// still Void.
//
// 2026-12-06 (build #185, Jesse): UNDER the lava is no longer
// safe — it is a 10-second fuse. A player vehicle below the lava
// plane (y < WaterY, same sea/rect/seabed gates as the drain)
// gets a live countdown in the toast ("Under the lava — N
// seconds left!"), and at 0 the ship explodes via the same
// #141 pattern (lethal hull damage + RaiderExplosionFX). The
// fuse resets the moment the player is back above the plane
// (or leaves the lava sea / the Void world). The surface-layer
// drain is UNCHANGED: a driver on the lava surface still drains
// at MaxHealth/30 per second (30 s from full hull), and in the
// 2 m band just under the plane BOTH run — the drain and the
// 10 s fuse. The fuse is the shorter danger, so the countdown
// toast is what the player sees there.
//
// 2026-12-06 (build #185, Jesse): the Lava Shield equipment
// (gf_005, 3,000,000 cr) makes the vehicle impervious to lava:
// while it is fitted on the current vehicle, Tick returns early
// — no drain, no countdown, no explosion. Unequipping restores
// the normal rules immediately (the fitted list is re-read live,
// and both timers reset while shielded, so a fresh 10 s starts
// if the player is still under the lava when it comes off).
//
// Player only: LavaDamage.Tick is called from
// VehicleController.Update for the player vehicle only. NPCs
// never path into lava (the #149 spawner owns that); this
// helper just makes the test available (IsInLava).
// The damage is hull-only (ApplyDamageToHull, bypassing the
// shield/armour pools — the spec says the HULL drains, and a
// fitted shield must not absorb a 30 s lava death the way it
// would absorb weapon fire). Garage-open still blocks it
// (VehicleHealth's own guard).
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Void lava damage (2026-12-05, build #146). Static: the state is the
    /// player vehicle's time in the lava, reset the moment it
    /// leaves. Call Tick once per frame from the player
    /// VehicleController's Update. 2026-12-06 (build #185): the
    /// sub-lava space is a 10 s fuse (IsUnderLava), and a fitted
    /// Lava Shield makes Tick a no-op.
    /// </summary>
    public static class LavaDamage
    {
        /// <summary>Full hull to explosion, in seconds.</summary>
        public const float LavaDrainSeconds = 30f;

        /// <summary>
        /// 2026-12-06 (build #185, Jesse): time under the lava
        /// plane before the ship explodes — 10 s. The fuse runs
        /// while the player is below the plane (IsUnderLava) and
        /// resets the moment they are back above it (or leave the
        /// lava sea / the Void world). At 0 the ship explodes via
        /// the #141 pattern (lethal hull damage + RaiderExplosionFX).
        /// </summary>
        public const float LavaSubmergeSeconds = 10f;

        /// <summary>
        /// Surface-contact allowance above the lava surface
        /// (WaterY = -1 m, so the threshold is y = 0 m). Driving
        /// on the lava surface sits at y = WaterY; the 2 m fly
        /// floor sits at y = WaterY + 2, clear of this.
        /// </summary>
        public const float LavaSurfaceContact = 1.0f;

        /// <summary>
        /// How far below the lava surface the drain reaches
        /// (2026-12-05, build #162 — Jesse: fly below the lava
        /// in the Void). The drain owns the surface layer only:
        /// a ship crossing the plane drains while it is in the
        /// layer; below the layer the 10 s fuse runs instead
        /// (2026-12-06, build #185 — the sub-lava space is no
        /// longer safe to cruise). 2.0 m — one fly-floor
        /// clearance deep, so a crossing at normal descent speed
        /// spends a fraction of a second in the layer.
        /// </summary>
        public const float LavaSurfaceLayerDepth = 2.0f;

        public const string EntryToast = "Lava! Get out — hull failing";
        public const string FifteenSecondToast = "Hull failing — 15 seconds";
        public const string FiveSecondToast = "Hull critical — 5 seconds";

        private static float s_timeInLava;
        private static bool s_warned15;
        private static bool s_warned5;

        /// <summary>
        /// 2026-12-06 (build #185): time spent continuously under
        /// the lava plane. Resets the moment the player is back
        /// above the plane (or leaves the lava sea / the Void world,
        /// or fits the Lava Shield).
        /// </summary>
        private static float s_timeUnderLava;

        /// <summary>True for the Void world (the only world with lava).</summary>
        public static bool IsLavaWorld(WorldId world)
        {
            return world == WorldId.Void;
        }

        /// <summary>
        /// True when the position is in/on the Void lava: the
        /// player's world is Void, the position is over the lava
        /// sea (outside the land rect, inside the built lava
        /// rect, seabed below the surface) in the surface layer
        /// — between LavaSurfaceLayerDepth below the surface and
        /// LavaSurfaceContact above it. Below the layer the
        /// 10 s fuse runs (2026-12-06, build #185 — the sub-lava
        /// space is no longer safe to fly in); above the layer,
        /// normal low flight is clear. Space and the mine
        /// are excluded outright (no lava there, same gate as
        /// OceanBuilder.IsInOcean). NOTE for the callers that
        /// sample at the surface (NpcAI.WouldEnterLava, the
        /// spawner lava guard, TargetLockSystem's route check):
        /// they test at y = WaterY, which stays inside the
        /// layer, so their behaviour is unchanged.
        /// </summary>
        public static bool IsInLava(Vector3 pos)
        {
            if (GameManager.CurrentWorld != WorldId.Void)
            {
                return false;
            }
            if (JumpGateSystem.IsInSpace || MineGateway.IsUnderground)
            {
                return false;
            }
            if (pos.y > OceanBuilder.WaterY + LavaSurfaceContact)
            {
                return false;
            }
            // 2026-12-05 (build #162): the drain stops at the
            // bottom of the surface layer — below it the 10 s
            // fuse runs instead (2026-12-06, build #185).
            if (pos.y < OceanBuilder.WaterY - LavaSurfaceLayerDepth)
            {
                return false;
            }
            if (!OceanBuilder.IsOutsideLandRect(pos))
            {
                return false;
            }
            if (pos.x < WorldData.OceanMinXFor(WorldId.Void)
                || pos.x > WorldData.OceanMaxXFor(WorldId.Void)
                || pos.z < WorldData.OceanMinZ
                || pos.z > WorldData.OceanMaxZ)
            {
                return false;
            }
            return TerrainGenerator.SampleHeight(pos.x, pos.z) < OceanBuilder.WaterY;
        }

        /// <summary>
        /// 2026-12-06 (build #185, Jesse): true when the position
        /// is UNDER the Void lava plane — the 10 s fuse. Same
        /// gates as IsInLava (Void world, not space / mine, over
        /// the lava sea, inside the built lava rect, seabed below
        /// the surface), but the y test is the plane itself
        /// (y &lt; WaterY) with NO lower bound: the fuse runs
        /// anywhere below the plane, from the 2 m band just under
        /// it (where the drain ALSO runs — both apply there) down
        /// to the seabed. A driver on the surface (y = WaterY) is
        /// NOT under the lava — it drains, but the fuse never
        /// starts. A flyer at the 2 m fly floor (y = WaterY + 2)
        /// is neither in the lava nor under it.
        /// </summary>
        public static bool IsUnderLava(Vector3 pos)
        {
            if (GameManager.CurrentWorld != WorldId.Void)
            {
                return false;
            }
            if (JumpGateSystem.IsInSpace || MineGateway.IsUnderground)
            {
                return false;
            }
            if (pos.y >= OceanBuilder.WaterY)
            {
                return false;
            }
            if (!OceanBuilder.IsOutsideLandRect(pos))
            {
                return false;
            }
            if (pos.x < WorldData.OceanMinXFor(WorldId.Void)
                || pos.x > WorldData.OceanMaxXFor(WorldId.Void)
                || pos.z < WorldData.OceanMinZ
                || pos.z > WorldData.OceanMaxZ)
            {
                return false;
            }
            return TerrainGenerator.SampleHeight(pos.x, pos.z) < OceanBuilder.WaterY;
        }

        /// <summary>
        /// One frame of lava damage for the player vehicle.
        /// Player only — the caller gates on IsPlayerVehicle.
        /// No-op when not in lava (and resets the timers, so a
        /// second dip starts a fresh 30 s with fresh warnings).
        /// </summary>
        public static void Tick(VehicleController vehicle, VehicleHealth health, float dt)
        {
            if (vehicle == null || health == null || dt <= 0f)
            {
                return;
            }
            if (health.Destroyed)
            {
                return;
            }
            // 2026-12-06 (build #185, Jesse): a fitted Lava Shield
            // makes the vehicle impervious — no drain, no countdown,
            // no explosion. Both timers reset while shielded, so
            // unequipping under the lava starts a fresh 10 s fuse
            // (and a fresh 30 s drain) rather than resuming a spent
            // one. The fitted list is re-read live every frame, so
            // the protection starts / stops the moment the item is
            // fitted / unequipped, with no reload.
            if (EquipmentEffects.HasLavaShield())
            {
                s_timeInLava = 0f;
                s_warned15 = false;
                s_warned5 = false;
                s_timeUnderLava = 0f;
                return;
            }
            if (!IsInLava(vehicle.transform.position))
            {
                s_timeInLava = 0f;
                s_warned15 = false;
                s_warned5 = false;
            }
            else
            {
                bool entered = s_timeInLava <= 0f;
                s_timeInLava += dt;
                if (entered && HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage(EntryToast, 3f);
                }
                float remaining = LavaDrainSeconds - s_timeInLava;
                if (!s_warned15 && remaining <= 15f && HUD.IsCreated)
                {
                    s_warned15 = true;
                    HUD.Instance.ShowMessage(FifteenSecondToast, 3f);
                }
                if (!s_warned5 && remaining <= 5f && HUD.IsCreated)
                {
                    s_warned5 = true;
                    HUD.Instance.ShowMessage(FiveSecondToast, 3f);
                }
                // Hull-only drain: MaxHealth/30 per second, so a full
                // hull lasts ~30 s in the lava. The kill itself is the
                // stall-impact pattern (build #141): the raiders'
                // existing explosion effect at the vehicle, then the
                // lethal hull damage — the normal destruction +
                // respawn path runs from there.
                bool wasDestroyed = health.Destroyed;
                health.ApplyDamageToHull(health.MaxHealth / LavaDrainSeconds * dt);
                if (!wasDestroyed && health.Destroyed)
                {
                    RaiderExplosionFX.Spawn(vehicle.transform.position + Vector3.up * 1f);
                }
            }
            // 2026-12-06 (build #185, Jesse): the 10 s fuse under
            // the lava plane. Runs independently of the drain above
            // (in the 2 m band just under the plane both run). The
            // toast is rewritten every frame with the seconds left —
            // ShowMessage replaces the current toast, so the player
            // sees a live countdown (10, 9, 8, … 1) and the explosion
            // never comes without warning. The fuse resets the moment
            // the player is back above the plane (or leaves the lava
            // sea / the Void world). At 0 the ship explodes via the
            // same #141 pattern as the drain kill: lethal hull
            // damage, then the raider explosion FX — the normal
            // destruction + respawn path runs from there.
            if (!IsUnderLava(vehicle.transform.position))
            {
                s_timeUnderLava = 0f;
                return;
            }
            s_timeUnderLava += dt;
            float fuseRemaining = LavaSubmergeSeconds - s_timeUnderLava;
            if (HUD.IsCreated)
            {
                int secondsLeft = Mathf.CeilToInt(Mathf.Max(0f, fuseRemaining));
                HUD.Instance.ShowMessage("Under the lava — " + secondsLeft + " seconds left!", 1.1f);
            }
            if (fuseRemaining > 0f)
            {
                return;
            }
            s_timeUnderLava = 0f;
            bool fuseWasDestroyed = health.Destroyed;
            health.ApplyDamageToHull(health.MaxHealth);
            if (!fuseWasDestroyed && health.Destroyed)
            {
                RaiderExplosionFX.Spawn(vehicle.transform.position + Vector3.up * 1f);
            }
        }
    }
}
