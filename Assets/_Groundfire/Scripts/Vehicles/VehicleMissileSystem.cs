using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Lock-on targeting missiles — the player's SECONDARY weapon
    /// (2026-11-29, Jesse: "locked on targeting missiles that the
    /// user can use against the hostile NPCs or any other NPC").
    /// Attached by VehicleBuilder only to the PLAYER vehicle
    /// (AttachCommonComponents, isPlayer = true); NPC/raider builds
    /// never get one. The gun is a GoF2-range weapon now, and the
    /// missiles are the long-range answer: they lock on to any NPC
    /// (neutral, hostile or police) out to the FITTED secondary's
    /// GoF2 range (Edo 3300 m stock; Intelli Jet 10000 m) and chase
    /// it in 3D at the fitted missile's GoF2 speed and lifetime.
    ///
    /// Lock-on: the nearest NPC inside the camera's forward cone
    /// near the crosshair is the candidate; holding it in the cone
    /// for LockAcquireTime arms a LOCKED state. The HUD shows the
    /// state ("LOCKING…" / "LOCKED — …") and a world-space marker
    /// rides above the target (yellow while acquiring, red locked).
    /// The lock breaks if the target despawns, dies, or leaves the
    /// range/cone. With no lock the MISSILE button does nothing for
    /// a homing missile (HUD "NO LOCK" toast — never fires blind);
    /// a mine, shockwave, sentry gun or dumb-fire rocket fires with
    /// no lock at all (build #127).
    ///
    /// Fire: one MISSILE tap fires the FITTED secondary's own
    /// behaviour (build #127) — one homing missile per tap
    /// (a whole cluster volley for Shesha / Garuda-IV / Patala),
    /// one dumb-fire rocket, one mine, one shockwave, one
    /// sentry gun — then the 2 s cooldown. NO ammo pool
    /// (cooldown only). Only Homing needs a lock: with no lock
    /// the MISSILE button shows "NO LOCK" for a homing missile
    /// and never fires blind, but a mine / shockwave / sentry /
    /// dumb-fire rocket fires with no target at all, exactly as
    /// GoF2 does. Missile damage is the fitted secondary's GoF2
    /// damage (Edo 70 stock), routed through
    /// VehicleHealth.ApplyDamage — so the NPC rules apply
    /// unchanged: a missile on a neutral NPC counts as 1 of
    /// the 3 provoking hits (floored at 1 HP for hits 1–2),
    /// and destroying a neutral NPC still calls the police. The
    /// lock is kept after firing, so the next missile (after the
    /// cooldown) goes to the same target.
    /// VOLLEY (2026-12-07, Jesse, build #232: "Allow the user to
    /// equip multiples of every primary and secondary weapon"):
    /// one tap / hold launches EVERY fitted secondary — each with
    /// its own behaviour, damage, range, speed and lifetime —
    /// then the same shared 2 s cooldown. A homing secondary with
    /// no lock sits the volley out (silent on hold; the NO LOCK
    /// toast shows on the tap only when nothing fired at all).
    /// GoF2 ships launch ONE secondary — a 4-secondary volley is
    /// NOT original-game behaviour; Jesse ordered it anyway, so
    /// this deliberately overrides the build #127 fidelity rule
    /// for the player's secondaries.
    ///
    /// (2026-11-30) UNIFIED LOCK: TargetLockSystem's player-held NPC
    /// lock (LOCK / T) is used as-is — no cone, no 0.8 s re-acquire,
    /// and the lock does NOT break when the target leaves the camera
    /// cone (only dead / despawned / out of the missile's range
    /// breaks it). The cone acquire below is only the fallback when
    /// no lock is held. While the unified lock holds, this system's
    /// own marker hides (TargetLockSystem's lock marker already rides
    /// the target).
    /// </summary>
    public class VehicleMissileSystem : MonoBehaviour
    {
        // 2026-11-30 (Jesse): ALL ranges to Galaxy on Fire 2
        // defaults — the 200 m lock range is gone. The lock range,
        // missile speed and missile lifetime all follow the FITTED
        // secondary's GoF2 values (WeaponDef.Range /
        // ProjectileSpeedMs / ShotLifetimeSec, wiki values). With NO
        // secondary fitted the stock missile is the Edo, GoF2's
        // basic missile: 3300 m lock, 2000 km/h (555.6 m/s),
        // 6 s life — the speed and life are what let the missile
        // actually cross its lock range (at the old 60 m/s it could
        // never reach a 3300 m lock). The 2 s cooldown is unchanged.
        public const float EdoLockRange = 3300f;
        public const float EdoMissileSpeed = 555.6f;
        public const float EdoMissileLifetime = 6f;
        public const float LockConeHalfAngle = 20f;
        public const float LockBreakAngle = 25f;
        public const float LockAcquireTime = 0.8f;
        public const float MissileCooldown = 2f;
        public const float DamageMultiplier = 4f;

        /// <summary>Live missile lock range — the LONGEST fitted
        /// secondary's GoF2 range (build #232: the lock must reach
        /// as far as the longest fitted missile, or the long-range
        /// weapon could never acquire a target), else the Edo stock
        /// range. One fitted secondary = that weapon's range, as
        /// before. Each homing launch still validates the target
        /// against its OWN weapon's range at fire time.</summary>
        public float CurrentLockRange
        {
            get
            {
                float best = 0f;
                List<string> ids = WeaponLoadoutStore.FittedSecondaries(
                    WeaponLoadoutStore.KeyForCurrentVehicle());
                for (int i = 0; i < ids.Count; i++)
                {
                    WeaponDef def = WeaponCatalogue.Find(ids[i]);
                    if (def != null && def.Range > best)
                    {
                        best = def.Range;
                    }
                }
                return best > 0f ? best : EdoLockRange;
            }
        }

        /// <summary>Live missile speed — the fitted secondary's
        /// GoF2 projectile speed, else the Edo stock speed.
        /// Build #232: SLOT 0 only — the volley reads each
        /// weapon's own speed through MissileSpeedFor below.</summary>
        public float CurrentMissileSpeed
        {
            get
            {
                WeaponDef fitted = WeaponLoadoutStore.FittedSecondary(
                    WeaponLoadoutStore.KeyForCurrentVehicle());
                return fitted != null && fitted.ProjectileSpeedMs > 0f
                    ? fitted.ProjectileSpeedMs : EdoMissileSpeed;
            }
        }

        /// <summary>Live missile lifetime — the fitted secondary's
        /// GoF2 shot lifetime, else the Edo stock lifetime.
        /// Build #232: SLOT 0 only — the volley reads each
        /// weapon's own lifetime through MissileLifetimeFor.</summary>
        public float CurrentMissileLifetime
        {
            get
            {
                WeaponDef fitted = WeaponLoadoutStore.FittedSecondary(
                    WeaponLoadoutStore.KeyForCurrentVehicle());
                return fitted != null && fitted.ShotLifetimeSec > 0f
                    ? fitted.ShotLifetimeSec : EdoMissileLifetime;
            }
        }

        /// <summary>Per-weapon missile speed for the #232 volley:
        /// the weapon's own GoF2 projectile speed, else the Edo
        /// stock speed (null def = the stock-Edo fallback path).</summary>
        private static float MissileSpeedFor(WeaponDef def)
        {
            return def != null && def.ProjectileSpeedMs > 0f
                ? def.ProjectileSpeedMs : EdoMissileSpeed;
        }

        /// <summary>Per-weapon missile lifetime for the #232 volley:
        /// the weapon's own GoF2 shot lifetime, else the Edo stock
        /// lifetime (null def = the stock-Edo fallback path).</summary>
        private static float MissileLifetimeFor(WeaponDef def)
        {
            return def != null && def.ShotLifetimeSec > 0f
                ? def.ShotLifetimeSec : EdoMissileLifetime;
        }

        /// <summary>Per-weapon lock range for the #232 volley: the
        /// weapon's own GoF2 range, else the Edo stock range.</summary>
        private static float LockRangeFor(WeaponDef def)
        {
            return def != null && def.Range > 0f ? def.Range : EdoLockRange;
        }

        /// <summary>
        /// 2026-11-29 hardpoints: missile launch rails — the
        /// vehicle's SECONDARY mounts, set by VehicleBuilder
        /// (AttachCommonComponents). Shots alternate between rails.
        /// Null/empty when the vehicle has none: launch falls back
        /// to the gun muzzle, then to the old forward offset.
        /// </summary>
        public Transform[] LaunchPoints { get; set; }

        private int launchIndex;

        private VehicleController controller;
        private VehicleWeapon weapon;
        private float cooldownTimer;
        private NpcAI acquiringTarget;
        private float acquireTimer;
        private NpcAI lockedTarget;
        // 2026-11-30: true while lockedTarget came from
        // TargetLockSystem's player-held lock (not the cone acquire).
        // A unified lock ignores the camera cone entirely — it only
        // breaks on dead / despawned / out of the missile's range — so the missile
        // validation below must not re-impose the cone on it.
        private bool lockedFromUnified;
        private GameObject lockMarker;
        private Material lockMarkerMaterial;
        private float lockMarkerHeight = 3f;
        private float markerPulseTime;

        private void Awake()
        {
            controller = GetComponent<VehicleController>();
            weapon = GetComponent<VehicleWeapon>();
            BuildLockMarker();
        }

        private void BuildLockMarker()
        {
            lockMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lockMarker.name = "LockMarker";
            Collider markerCollider = lockMarker.GetComponent<Collider>();
            if (markerCollider != null)
            {
                Destroy(markerCollider);
            }
            lockMarker.transform.localScale = Vector3.one * 0.6f;
            Renderer renderer = lockMarker.GetComponent<Renderer>();
            Shader shader = RaiderAI.FindEffectShader();
            if (shader != null && renderer != null)
            {
                lockMarkerMaterial = new Material(shader);
                RaiderAI.SetFlatColor(lockMarkerMaterial, new Color(1f, 0.85f, 0.15f));
                renderer.material = lockMarkerMaterial;
            }
            lockMarker.SetActive(false);
        }

        private void OnDestroy()
        {
            ClearLockHud();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (cooldownTimer > 0f)
            {
                cooldownTimer -= dt;
            }
            markerPulseTime += dt;

            if (controller == null)
            {
                controller = GetComponent<VehicleController>();
            }
            if (weapon == null)
            {
                weapon = GetComponent<VehicleWeapon>();
            }
            if (DialogueUI.IsDialogueOpen)
            {
                ClearLock();
                return;
            }

            Camera cam = Camera.main;
            if (cam == null)
            {
                ClearLock();
                return;
            }

            UpdateLock(cam, dt);
            UpdateLockMarker();
            UpdateLockHud();

            // 2026-12-01 (Jesse): no shooting from inside the hangar
            // (same gate as the primary guns and the turrets).
            bool garageOpen = GarageUI.Instance != null && GarageUI.Instance.IsOpen;
            if (InputProvider.MissilePressed && !garageOpen)
            {
                TryFireMissile();
            }
            // 2026-12-07 (build #223, Jesse): secondary fire hold
            // button — fires the FITTED secondary repeatedly while
            // held, through the same TryFireMissile path (same 2 s
            // cooldown, same lock rules, same per-weapon
            // behaviour). Nothing fitted = the button does nothing
            // (the MISSILE tap still fires the stock Edo —
            // unchanged); a homing secondary with no lock stays
            // silent while held (the NO LOCK toast belongs to the
            // tap, not a hold — see TryFireMissileHeld).
            if (InputProvider.SecondaryFire && !garageOpen)
            {
                TryFireMissileHeld();
            }
        }

        private void UpdateLock(Camera cam, float dt)
        {
            // 2026-11-30: unified lock first. A player-held NPC lock
            // (LOCK / T, TargetLockSystem) is the missile target
            // as-is — no cone, no 0.8 s re-acquire — and it stays
            // locked even when the target leaves the camera cone.
            // TargetLockSystem itself owns the break rules (dead /
            // despawned / out of the missile's range); this system
            // only mirrors the lock and re-validates alive + in range.
            TargetLockSystem targetLock = TargetLockSystem.Instance;
            if (targetLock != null && targetLock.HasNpcLock)
            {
                NpcAI unified = targetLock.LockedNpc;
                if (unified != null && IsTargetAliveAndInRange(unified))
                {
                    lockedTarget = unified;
                    acquiringTarget = null;
                    acquireTimer = 0f;
                    lockedFromUnified = true;
                    return;
                }
            }
            if (lockedFromUnified)
            {
                // The unified lock went away (broke or was cycled
                // off) — drop the mirror and fall back to the cone.
                lockedTarget = null;
                acquiringTarget = null;
                acquireTimer = 0f;
                lockedFromUnified = false;
            }
            NpcAI candidate = FindLockCandidate(cam);
            if (candidate != acquiringTarget)
            {
                acquiringTarget = candidate;
                acquireTimer = 0f;
            }
            if (acquiringTarget != null)
            {
                acquireTimer += dt;
                if (acquireTimer >= LockAcquireTime)
                {
                    lockedTarget = acquiringTarget;
                }
            }

            // Re-validate the locked target every frame: it may have
            // despawned (removed from the spawner lists), died, or
            // flown/driven out of the lock cone.
            if (lockedTarget != null)
            {
                if (!IsTargetStillValid(cam, lockedTarget))
                {
                    lockedTarget = null;
                    acquiringTarget = null;
                    acquireTimer = 0f;
                }
            }
        }

        /// <summary>
        /// The lock candidate: the live NPC closest to the crosshair
        /// (smallest angle to the camera forward) inside the lock cone
        /// and range; nearest wins on a near-tie. Covers neutral,
        /// hostile and police NPCs alike.
        /// </summary>
        private NpcAI FindLockCandidate(Camera cam)
        {
            // 2026-12-02 (galaxy map, build 18): both worlds' live
            // NPCs — a Vossk lock candidate must be findable in
            // Vossk, and a Terran one in Terran. The angle/range
            // checks below filter by distance anyway.
            List<NpcAI> npcs = NpcSpawner.GetAllLiveNpcs();
            Vector3 camPos = cam.transform.position;
            Vector3 camForward = cam.transform.forward;
            NpcAI best = null;
            float bestAngle = float.MaxValue;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < npcs.Count; i++)
            {
                NpcAI npc = npcs[i];
                if (npc == null)
                {
                    continue;
                }
                Vector3 toNpc = npc.transform.position - camPos;
                float distance = toNpc.magnitude;
                if (distance > CurrentLockRange || distance < 0.001f)
                {
                    continue;
                }
                float angle = Vector3.Angle(camForward, toNpc / distance);
                if (angle > LockConeHalfAngle)
                {
                    continue;
                }
                if (angle < bestAngle - 2f
                    || (angle <= bestAngle + 2f && distance < bestDistance))
                {
                    best = npc;
                    bestAngle = angle;
                    bestDistance = distance;
                }
            }
            return best;
        }

        private bool IsTargetStillValid(Camera cam, NpcAI npc)
        {
            return IsTargetStillValid(cam, npc, CurrentLockRange);
        }

        /// <summary>Build #232: the same check against one
        /// weapon's own range — a homing launch validates its
        /// target against the launching weapon, not the volley's
        /// longest range.</summary>
        private bool IsTargetStillValid(Camera cam, NpcAI npc, float range)
        {
            if (npc == null || npc.CurrentState == NpcState.Dead)
            {
                return false;
            }
            VehicleHealth health = npc.GetComponent<VehicleHealth>();
            if (health != null && health.Destroyed)
            {
                return false;
            }
            Vector3 toNpc = npc.transform.position - cam.transform.position;
            float distance = toNpc.magnitude;
            if (distance > range || distance < 0.001f)
            {
                return false;
            }
            // Slightly wider than the acquire cone so the lock does
            // not flicker off at the edge while the player tracks.
            float angle = Vector3.Angle(cam.transform.forward, toNpc / distance);
            return angle <= LockBreakAngle;
        }

        /// <summary>
        /// 2026-11-30: the unified-lock validity check — alive and
        /// inside the missile's GoF2 lock range, NO cone. A
        /// TargetLockSystem lock never requires the target to be in
        /// front of the camera, so the missile mirror must not
        /// re-impose the cone here.
        /// </summary>
        private bool IsTargetAliveAndInRange(NpcAI npc)
        {
            return IsTargetAliveAndInRange(npc, CurrentLockRange);
        }

        /// <summary>Build #232: the same check against one
        /// weapon's own range (see IsTargetStillValid above).</summary>
        private bool IsTargetAliveAndInRange(NpcAI npc, float range)
        {
            if (npc == null || npc.CurrentState == NpcState.Dead)
            {
                return false;
            }
            VehicleHealth health = npc.GetComponent<VehicleHealth>();
            if (health != null && health.Destroyed)
            {
                return false;
            }
            // 2026-12-02 (galaxy map, build 18): the lock is valid
            // only while the NPC is live in EITHER world's list.
            if (!NpcSpawner.GetAllLiveNpcs().Contains(npc))
            {
                return false;
            }
            return Vector3.Distance(transform.position, npc.transform.position) <= range;
        }

        private void UpdateLockMarker()
        {
            // 2026-11-30: while the unified lock holds, this
            // system's own marker hides — TargetLockSystem's lock
            // marker already rides the target.
            if (lockedFromUnified && lockedTarget != null)
            {
                if (lockMarker != null)
                {
                    lockMarker.SetActive(false);
                }
                return;
            }
            NpcAI target = lockedTarget != null ? lockedTarget : acquiringTarget;
            if (target == null || lockMarker == null)
            {
                if (lockMarker != null)
                {
                    lockMarker.SetActive(false);
                }
                return;
            }

            // Marker rides just above the roofline, from the target's
            // own collider (same rule as the NPC's own marker).
            BoxCollider box = target.GetComponent<BoxCollider>();
            float height = 3f;
            if (box != null)
            {
                height = box.center.y + box.size.y * 0.5f + 1.2f;
            }
            lockMarkerHeight = height;
            lockMarker.transform.position =
                target.transform.position + Vector3.up * lockMarkerHeight;

            bool isLocked = lockedTarget != null;
            float pulse = isLocked
                ? 1f + 0.15f * Mathf.Sin(markerPulseTime * 12f)
                : 0.8f + 0.3f * Mathf.Sin(markerPulseTime * 8f);
            lockMarker.transform.localScale = Vector3.one * 0.6f * pulse;
            if (lockMarkerMaterial != null)
            {
                // Yellow while acquiring, red once locked.
                Color color = isLocked
                    ? new Color(1f, 0.15f, 0.1f)
                    : new Color(1f, 0.85f, 0.15f);
                RaiderAI.SetFlatColor(lockMarkerMaterial, color);
            }
            lockMarker.SetActive(true);
        }

        private void UpdateLockHud()
        {
            if (!HUD.IsCreated)
            {
                return;
            }
            if (lockedTarget != null)
            {
                HUD.Instance.SetLockStatus(
                    "LOCKED — " + TargetLabel(lockedTarget)
                    + "  (MISSILE READY)", true);
            }
            else if (acquiringTarget != null)
            {
                HUD.Instance.SetLockStatus(
                    "LOCKING… " + TargetLabel(acquiringTarget), false);
            }
            else
            {
                ClearLockHud();
            }
        }

        private static string TargetLabel(NpcAI npc)
        {
            VehicleData data = VehicleData.Get(npc.Vehicle);
            string name = data != null ? data.DisplayName : npc.Vehicle.ToString();
            if (npc.IsPolice)
            {
                return name + " — POLICE";
            }
            if (npc.IsHostile)
            {
                return name + " — HOSTILE";
            }
            return name;
        }

        private void ClearLockHud()
        {
            if (HUD.IsCreated)
            {
                HUD.Instance.SetLockStatus(null, false);
            }
        }

        private void ClearLock()
        {
            acquiringTarget = null;
            lockedTarget = null;
            lockedFromUnified = false;
            acquireTimer = 0f;
            if (lockMarker != null)
            {
                lockMarker.SetActive(false);
            }
            ClearLockHud();
        }

        /// <summary>Hold-to-fire gate for the secondary fire
        /// button (build #223): pure decision — nothing fitted =
        /// no fire; cooling down = no fire; a homing secondary
        /// with no lock = no fire, SILENT (the NO LOCK toast in
        /// TryFireMissile belongs to the MISSILE tap — a hold
        /// would re-show it every frame). Anything else = fire
        /// through TryFireMissile, which re-validates the lock
        /// and the cooldown itself. Kept static + pure so the
        /// build verifier can execute it verbatim in a harness.
        /// </summary>
        internal static bool SecondaryHoldShouldFire(WeaponDef fitted, bool hasLock, float cooldownTimer)
        {
            if (fitted == null)
            {
                return false;
            }
            if (cooldownTimer > 0f)
            {
                return false;
            }
            if (fitted.Behaviour == SecondaryBehaviour.Homing && !hasLock)
            {
                return false;
            }
            return true;
        }

        /// <summary>Hold-to-fire gate for the whole fitted volley
        /// (build #232): nothing fitted = no fire; cooling down =
        /// no fire; every fitted secondary homing with no lock = no
        /// fire, SILENT (the NO LOCK toast in TryFireMissile
        /// belongs to the MISSILE tap — a hold would re-show it
        /// every frame). Anything else = fire through
        /// TryFireMissile, which re-validates each weapon's lock
        /// and the cooldown itself. Kept static + pure so the
        /// build verifier can execute it verbatim in a harness.
        /// </summary>
        internal static bool SecondaryHoldShouldFireAny(List<WeaponDef> fitted,
            bool hasLock, float cooldownTimer)
        {
            if (fitted == null || fitted.Count == 0)
            {
                return false;
            }
            if (cooldownTimer > 0f)
            {
                return false;
            }
            for (int i = 0; i < fitted.Count; i++)
            {
                if (fitted[i] == null)
                {
                    continue;
                }
                if (fitted[i].Behaviour != SecondaryBehaviour.Homing || hasLock)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>All fitted secondaries as defs, slot order,
        /// nulls skipped (build #232). An id with no catalogue
        /// entry cannot launch — it is skipped, not crashed on.</summary>
        private List<WeaponDef> FittedSecondaryDefs()
        {
            List<string> ids = WeaponLoadoutStore.FittedSecondaries(
                WeaponLoadoutStore.KeyForCurrentVehicle());
            List<WeaponDef> defs = new List<WeaponDef>();
            for (int i = 0; i < ids.Count; i++)
            {
                WeaponDef def = WeaponCatalogue.Find(ids[i]);
                if (def != null)
                {
                    defs.Add(def);
                }
            }
            return defs;
        }

        /// <summary>Secondary fire hold (build #223): the gate,
        /// then the same TryFireMissile the MISSILE tap uses —
        /// same cooldown, same lock re-validation, same per-weapon
        /// behaviour (homing volley / dumb-fire / mine / shock
        /// blast / sentry) and the same stock-Edo fallback is NOT
        /// reached here: with nothing fitted the gate returns
        /// false, so the hold button does nothing, exactly as Jesse
        /// asked. Build #232: the gate is now the whole volley —
        /// any fitted secondary that can fire, fires.</summary>
        private void TryFireMissileHeld()
        {
            List<WeaponDef> fitted = FittedSecondaryDefs();
            if (!SecondaryHoldShouldFireAny(fitted, lockedTarget != null, cooldownTimer))
            {
                return;
            }
            TryFireMissile();
        }

        private void TryFireMissile()
        {
            // Build #232 (Jesse): the VOLLEY — one tap launches
            // EVERY fitted secondary, each with its own behaviour,
            // damage, range, speed and lifetime, then the same
            // shared 2 s cooldown. A homing secondary with no lock
            // sits the volley out; the NO LOCK toast shows only
            // when nothing fired at all (one toast per tap, not
            // one per skipped weapon). Nothing fitted = the stock
            // Edo path below, exactly as before.
            // Build #237 (Jesse, 2026-12-07): one quantity of
            // EACH weapon per volley — a duplicate copy of an
            // already-fired secondary id sits this volley out.
            // The first occurrence fires; later duplicates are
            // skipped. The set is local to this call, so the next
            // volley (after the cooldown) fires one of each again.
            // Build #236 (Jesse, 2026-12-07): a secondary is AMMO
            // — each launch that actually fires consumes one from
            // its slot (ConsumeSecondaryAmmo, below the dedup, so a
            // skipped duplicate consumes nothing); the slot empties
            // at 0. The stock-Edo fallback (null def) consumes
            // nothing — it is the vehicle's own gun, not ammo.
            List<WeaponDef> fitted = FittedSecondaryDefs();
            if (cooldownTimer > 0f)
            {
                return;
            }
            if (fitted.Count == 0)
            {
                FireSecondary(null);
                cooldownTimer = MissileCooldown;
                return;
            }
            bool anyFired = false;
            bool anyHomingSkippedNoLock = false;
            HashSet<string> firedIds = new HashSet<string>();
            for (int i = 0; i < fitted.Count; i++)
            {
                WeaponDef def = fitted[i];
                if (def.Behaviour == SecondaryBehaviour.Homing)
                {
                    if (lockedTarget == null)
                    {
                        anyHomingSkippedNoLock = true;
                        continue;
                    }
                    // 2026-11-30: a unified lock fires on alive + in
                    // range only — no cone check, since the lock
                    // itself never required the target to be in front
                    // of the camera. A cone-acquired lock keeps the
                    // cone check. The range is THIS weapon's own.
                    bool stillValid = lockedFromUnified
                        ? IsTargetAliveAndInRange(lockedTarget, LockRangeFor(def))
                        : IsTargetStillValid(Camera.main, lockedTarget, LockRangeFor(def));
                    if (!stillValid)
                    {
                        continue;
                    }
                }
                // Build #237: the dedup sits AFTER the homing
                // validation on purpose — a duplicate that fails
                // validation never fired, so it must not consume
                // the first occurrence's slot.
                if (!firedIds.Add(def.Id))
                {
                    continue;
                }
                FireSecondary(def);
                // Build #236: the launch consumed one ammo from
                // the slot (and the owned stockpile) — see the
                // comment above. A duplicate skipped by the #237
                // dedup never reaches here.
                WeaponLoadoutStore.ConsumeSecondaryAmmo(
                    WeaponLoadoutStore.KeyForCurrentVehicle(), def.Id);
                anyFired = true;
            }
            if (!anyFired && anyHomingSkippedNoLock)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage(
                        "NO LOCK — aim at an NPC to lock on", 1.5f);
                }
                return;
            }
            if (anyFired)
            {
                // The lock is kept: the next volley (after the
                // cooldown) goes to the same target without
                // re-acquiring.
                cooldownTimer = MissileCooldown;
            }
        }

        /// <summary>
        /// One secondary's launch (build #232: called once per
        /// DISTINCT fitted secondary in the volley — build #237
        /// skips duplicate copies of an id already fired in this
        /// volley — or once with null for the stock-Edo fallback). Behaviour routing — only
        /// guided (homing) missiles need a lock (validated by the
        /// caller). Mines drop behind the ship, Shock Blast
        /// detonates in place, a sentry gun deploys, dumb-fire
        /// rockets fly straight — none of them needs a target, so
        /// the MISSILE button fires them with no lock at all,
        /// exactly as GoF2 does. Damage is the weapon's own GoF2
        /// damage (null = the stock Edo, 70, with the old 4x gun
        /// damage only as the fallback if the Edo ever leaves the
        /// catalogue).
        /// </summary>
        private void FireSecondary(WeaponDef fittedSecondary)
        {
            SecondaryBehaviour behaviour = fittedSecondary != null
                ? fittedSecondary.Behaviour : SecondaryBehaviour.Homing;

            float gunDamage = 8f;
            if (weapon != null)
            {
                gunDamage = weapon.CurrentDamage;
            }
            else if (controller != null && controller.Data != null
                && controller.Data.WeaponDamage > 0f)
            {
                gunDamage = controller.Data.WeaponDamage;
            }
            // Damage: a FITTED secondary's GoF2 damage is the
            // per-missile damage (NOT x4 — GoF2 secondary damage is
            // already an order of magnitude above primaries:
            // Intelli Jet 100 vs Nirai 3 — so x4 would one-shot
            // everything). With NO secondary fitted, the stock
            // missile is the GoF2 starter secondary, the Edo
            // (gof2_036, Damage 70) — the old rule here invented
            // 4x gun damage instead (e.g. 4 x Raccoon 120 = 480),
            // which is not a GoF2 number at all; the 4x formula
            // stays only as the fallback if the Edo ever leaves
            // the catalogue.
            float damage;
            if (fittedSecondary != null)
            {
                damage = fittedSecondary.Damage;
            }
            else
            {
                WeaponDef stockSecondary = WeaponCatalogue.Find("gof2_036");
                damage = stockSecondary != null
                    ? stockSecondary.Damage
                    : DamageMultiplier * gunDamage;
            }

            switch (behaviour)
            {
                case SecondaryBehaviour.ShockBlast:
                    FireShockBlast(fittedSecondary, damage);
                    break;
                case SecondaryBehaviour.Mine:
                    DeployMine(fittedSecondary, damage);
                    AudioManager.PlayMissileLaunch(fittedSecondary);
                    break;
                case SecondaryBehaviour.Sentry:
                    DeploySentry(fittedSecondary);
                    AudioManager.PlayMissileLaunch(fittedSecondary);
                    break;
                case SecondaryBehaviour.DumbFire:
                    FireDumbFire(fittedSecondary, damage);
                    AudioManager.PlayMissileLaunch(fittedSecondary);
                    break;
                default:
                    FireHomingVolley(fittedSecondary, damage);
                    AudioManager.PlayMissileLaunch(fittedSecondary);
                    break;
            }
        }

        /// <summary>Shock Blast (build #127): no projectile, no
        /// lock — the shockwave detonates in place, centred on the
        /// player's ship. The Missile object created here IS the
        /// flash; it damages everything in the GoF2 blast radius
        /// at once (see Missile.LaunchShockBlast).</summary>
        private void FireShockBlast(WeaponDef fittedSecondary, float damage)
        {
            GameObject blastObj = new GameObject("ShockBlast");
            blastObj.transform.position = transform.position;
            blastObj.transform.rotation = Quaternion.identity;
            Missile blast = blastObj.AddComponent<Missile>();
            float blastRadius = fittedSecondary != null ? fittedSecondary.BlastRadius : 0f;
            blast.LaunchShockBlast(damage, blastRadius);
        }

        /// <summary>Mine (build #127): dropped behind the ship, no
        /// lock — it sits where it falls, arms, and detonates when
        /// an NPC comes within range (see Missile.LaunchAsMine).</summary>
        private void DeployMine(WeaponDef fittedSecondary, float damage)
        {
            GameObject mineObj = new GameObject("Mine");
            mineObj.transform.position = transform.position
                - transform.forward * 4f + Vector3.up * 0.5f;
            mineObj.transform.rotation = Quaternion.identity;
            Missile mine = mineObj.AddComponent<Missile>();
            float lifetime = fittedSecondary != null && fittedSecondary.ShotLifetimeSec > 0f
                ? fittedSecondary.ShotLifetimeSec : 40f;
            float blastRadius = fittedSecondary != null ? fittedSecondary.BlastRadius : 0f;
            mine.LaunchAsMine(damage, lifetime, blastRadius);
        }

        /// <summary>Sentry gun (build #127): deploys a stationary
        /// gun behind the ship, no lock — it auto-fires at nearby
        /// hostiles for a minute (see SentryGun).</summary>
        private void DeploySentry(WeaponDef fittedSecondary)
        {
            GameObject sentryObj = new GameObject("SentryGun");
            sentryObj.transform.position = transform.position
                - transform.forward * 3f + Vector3.up * 1f;
            sentryObj.transform.rotation = Quaternion.identity;
            SentryGun sentry = sentryObj.AddComponent<SentryGun>();
            sentry.Deploy(fittedSecondary);
        }

        /// <summary>Dumb-fire rocket (build #127): one projectile,
        /// straight ahead along vehicle forward, no lock, no
        /// steering — it detonates on proximity to ANY npc in its
        /// path (see Missile, DumbFire).</summary>
        private void FireDumbFire(WeaponDef fittedSecondary, float damage)
        {
            Vector3 launchPos = LaunchPosition();
            GameObject missileObj = new GameObject("Missile");
            missileObj.transform.position = launchPos;
            missileObj.transform.rotation =
                Quaternion.LookRotation(transform.forward, Vector3.up);
            Missile missile = missileObj.AddComponent<Missile>();
            float blastRadius = fittedSecondary != null ? fittedSecondary.BlastRadius : 0f;
            missile.Launch(null, damage,
                MissileSpeedFor(fittedSecondary), MissileLifetimeFor(fittedSecondary),
                SecondaryBehaviour.DumbFire, blastRadius);
        }

        /// <summary>Homing volley (build #127): one missile per
        /// projectile the weapon fires — 1 for most missiles, 2
        /// for the GoF1 twin missiles, 3/4/5 for the GoF2 cluster
        /// missiles (Shesha / Garuda-IV / Patala). Every
        /// sub-missile homes the same locked target; they leave
        /// from alternating rails, spread 1.5 m apart, so the
        /// volley reads as a cluster rather than one missile.</summary>
        private void FireHomingVolley(WeaponDef fittedSecondary, float damage)
        {
            int projectiles = fittedSecondary != null && fittedSecondary.ProjectilesPerShot > 1
                ? fittedSecondary.ProjectilesPerShot : 1;
            float blastRadius = fittedSecondary != null ? fittedSecondary.BlastRadius : 0f;
            // 2026-11-30 (Jesse): secondaries ALWAYS shoot in
            // front of the vehicle, never behind it. The missile
            // launches along vehicle forward, but a unified lock
            // has no cone — the locked target can sit behind the
            // player — and the homing would arc the missile around
            // onto it. When the target is behind the vehicle's
            // forward hemisphere, launch dumb-fire instead: a null
            // target makes the missile fly straight ahead along its
            // launch direction (vehicle forward) until it fizzles,
            // never turning back. The lock itself is untouched.
            Vector3 toTarget = lockedTarget.transform.position - transform.position;
            bool targetAhead = Vector3.Dot(toTarget, transform.forward) > 0f;
            for (int i = 0; i < projectiles; i++)
            {
                Vector3 launchPos = LaunchPosition();
                if (projectiles > 1)
                {
                    float spread = (i - (projectiles - 1) / 2f) * 1.5f;
                    launchPos += transform.right * spread;
                }
                GameObject missileObj = new GameObject("Missile");
                missileObj.transform.position = launchPos;
                missileObj.transform.rotation =
                    Quaternion.LookRotation(transform.forward, Vector3.up);
                Missile missile = missileObj.AddComponent<Missile>();
                // 2026-11-30: the missile flies at the fitted
                // secondary's GoF2 speed and lifetime (Edo stock when
                // none is fitted) — the speed and life are what let it
                // cross its GoF2 lock range. Build #232: THIS
                // weapon's own speed and lifetime, not slot 0's.
                missile.Launch(targetAhead ? lockedTarget : null, damage,
                    MissileSpeedFor(fittedSecondary), MissileLifetimeFor(fittedSecondary),
                    SecondaryBehaviour.Homing, blastRadius);
            }
        }

        /// <summary>Launch position: the secondary mounts,
        /// alternating rails; fall back to the gun muzzle, then the
        /// old forward offset (a vehicle with no secondary mounts
        /// at all).</summary>
        private Vector3 LaunchPosition()
        {
            Vector3 launchPos = transform.position + transform.forward * 3f
                + Vector3.up * 1.3f;
            if (LaunchPoints != null && LaunchPoints.Length > 0)
            {
                Transform rail = LaunchPoints[launchIndex % LaunchPoints.Length];
                launchIndex++;
                if (rail != null)
                {
                    launchPos = rail.position;
                }
                else if (weapon != null && weapon.Muzzle != null)
                {
                    launchPos = weapon.Muzzle.position;
                }
            }
            else if (weapon != null && weapon.Muzzle != null)
            {
                launchPos = weapon.Muzzle.position;
            }
            return launchPos;
        }
    }
}
