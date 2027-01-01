// NpcAI.cs — Groundfire (Android-only vertical slice)
// Neutral NPC vehicle AI + police NPC variant.
//
// ATTACK PASSES (2026-11-30, Jesse): flying hostiles do NOT park
// directly above the player — they make Galaxy on Fire 2-style
// attack passes (approach, fire through the pass, break away,
// circle back and line up the next run). See UpdateAttackAir.
// Ground-driving hostiles keep the road chase / strafe attack:
// they cannot fly passes. Raiders that fly (Voids always, Pirates /
// Black Guard when spawned as flyers) and police hover cars all use
// the pass machine; the standalone ground raiders in RaiderAI.cs
// (Duster / Mammoth Vex) do not.
//
// 2026-12-02 (build #48, Jesse — NPCs clustered on the player):
// the pass machine above was defeated by its own exit gate —
// UpdateAttackAir dropped back to Chase past 22 m, so Break and
// Reposition were unreachable and flyers yo-yoed in a ~20 m bubble
// at player height instead of flying a full loop (the cluster in
// Jesse's screenshot/video). While a pass is active the 22 m exit
// no longer applies — see UpdateAttackAir. Separation (same build):
// engaging NPCs keep 25 m apart — see SeparationOffset — so a
// group spreads into distinct runs instead of one blob.
//
// NEUTRAL NPC (Jesse, 2026-11-29): roams the world — ground NPCs drive
// the road triangle loop, air NPCs orbit at layered cruise altitudes
// (low 15–30 / mid 45–70 / high 130–180 m above terrain, build #125).
// Neutral by
// default: it never attacks, never damages the player, and keeps
// wandering. Each hit FROM THE PLAYER increments a counter (exact
// per-shot count via VehicleHealth.OnHit — the player weapon used
// to be the only thing that could damage an NPC; since 2026-11-30 a
// DEFENDING neutral NPC can also damage a HOSTILE NPC / raider, see
// FireOnce and the Defend state below — never a neutral one).
// Hits 1–2: flinch only (swerve + slowdown); the NPC CANNOT die from
// them (health is floored at 1 HP while the count is below 3). Hit 3:
// the NPC turns HOSTILE — it chases the player and shoots back, and
// stays hostile until destroyed. No bounty / wanted / reward:
// destroying an NPC pays nothing in credits or scrap and advances no
// mission. Faction standing (2026-11-29) is the one exception — a
// small standing shift with the NPC's faction (see FactionStanding),
// reputation only.
//
// ALLIED / HOSTILE FACTIONS (2026-11-30, Jesse: allied faction
// system, GoF2-style — see FactionData.StatusOf): a neutral NPC whose
// faction standing is Allied / Friendly DEFENDS the player — when a
// hostile NPC, ground raider or police car attacks the player, it
// picks the nearest live hostile in weapon range and shoots it
// (Defend state; NPC-vs-HOSTILE-NPC damage only, never
// neutral-vs-neutral). A neutral NPC whose faction standing is
// Hostile attacks the player ON SIGHT, no 3-hit rule needed —
// GoF2's rule (cross the threshold and the whole faction shoots on
// sight). Neutral-standing factions behave as before (3-hit rule).
// Moon NPCs are exempt from both: no standing on the moon
// (MoonNpcSpawner).
//
// POLICE NPC (Jesse, 2026-11-29): the DeLorean police car (hover
// mode). Spawns HOSTILE (no 3-hit rule), flies, chases and shoots
// back, tougher than a regular NPC, with a flashing red/blue light
// bar. Police are dispatched by NpcSpawner when the player destroys a
// NEUTRAL NPC; destroying an already-hostile NPC is self-defence and
// calls no police. While the player drives the police car, police
// NPCs do NOT attack (Jesse, 2026-11-29): the destroy trigger is
// suppressed and police already present stand down — see
// NpcSpawner.PlayerIsDrivingPoliceCar. Regular provoked NPCs still
// attack in that case; the exemption is police-only.
//
// Android scope: this script reads NO input, contains NO platform
// checks, NO desktop key hints and NO #if UNITY_ANDROID / #if
// UNITY_EDITOR branches. Touch controls live in MobileControls +
// InputProvider; the AI is input-agnostic by design. Movement is
// transform-based like RaiderAI (no Rigidbody, no physics dependence).
// The VehicleController is disabled in Setup so the AI is the only
// driver; Health / ApplyDamage still work while it is disabled.
//
// MOON NPCs (2026-11-30, Jesse: moon rovers as NPCs): a moon rover
// is an NpcAI in moon mode (Setup isMoon) — same 3-hit rule, same
// hostile chase/attack, but it drives circular loops on
// MoonSurfaceY, wraps at the limb like the player, and reports to
// MoonNpcSpawner (no police, no raiders, no standing — see that
// file for the per-rule statement).

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public enum NpcState
    {
        Wander,
        Chase,
        Attack,
        StandDown,
        Dead,
        /// <summary>2026-11-30 (item 7): an Allied/Friendly neutral
        /// NPC chasing and shooting the nearest live hostile NPC /
        /// ground raider that is attacking the player. Exits back to
        /// Wander when the target dies or leaves 2970 m.</summary>
        Defend
    }

    public class NpcAI : MonoBehaviour
    {
        /// <summary>
        /// 2026-12-03 (build #74, Jesse — drive-only NPCs): how a
        /// ground NPC wanders. RoadLoop is the old behaviour (the
        /// desert triangle loop — all 20 existing ground NPCs).
        /// RoadNetwork follows one road polyline end to end (any of
        /// the 10 polylines in RoadBuilder.AllRoadPolylinesFor: the
        /// loop + spur + bridge approach + the 7 new-region
        /// connectors); CrossCountry roams the open terrain between
        /// random land waypoints. Only the new drive-only
        /// population uses the two new modes — flyers, moon rovers
        /// and practice targets never touch them.
        /// </summary>
        public enum NpcDriveMode
        {
            RoadLoop,
            RoadNetwork,
            CrossCountry
        }

        // 3-hit rule (Jesse): hits from the player to turn hostile.
        public const int HitsToProvoke = 3;
        // Kill window after provoking, in hits from the player's
        // CURRENT weapon (recomputed when the NPC turns hostile).
        public const int HitsToKillAfterProvoke = 5;
        // Hostile NPC damage: fraction of the player's max HP per shot.
        // Batmobile 10000 HP -> 100/shot; Duster 100 HP -> 1/shot. At
        // 4 shots/s in 0.5 s bursts every 1.5 s that is ~1.35% of max HP
        // per second of sustained attack — a real threat, not lethal.
        // 2026-11-30 (Jesse): halved from 2%/shot.
        public const float HostileDamageFraction = 0.01f;
        // Police damage: double the regular hostile NPC (2%/shot).
        // 2026-11-30 (Jesse): halved from 4%/shot.
        public const float PoliceDamageFraction = 0.02f;

        // 2026-11-30 (Jesse): NPC HULL — the amount it takes to
        // destroy an NPC comes from the source games, never an
        // invented number. Hierarchy, applied by HullForNpcVehicle
        // (the spawners pass its result into Setup):
        //   (1) GoF2 ships (enums 22–80, incl. the DLC ships):
        //       ships.bin armour x10, already in VehicleData.Get.
        //   (2) Deep subs (204–214): Deep ships.txt armour x10,
        //       already in Get. Zephyr (217) + VolNoor (218): GoF1
        //       ships.txt armour x1.2 (324 / 456), already in Get.
        //   (3) Everything else — the 3000 hull rule (Jesse,
        //       2026-11-30): GoF1's other 17 ships (their tree HPs
        //       are GoF2-table-derived proposals, not GoF1 ships.txt
        //       values — ships.txt only has 10 rows and cannot be
        //       mapped to them by name), GoF3 / Space Commander /
        //       VoidCarrierV2 (PROPOSED stats), garage + downloaded
        //       vehicles, moon rovers, buses, mods. Raiders (Duster)
        //       and Vex (Mammoth) and police (DeLorean) all land
        //       here — none of those ships has a source-game hull.
        public const float FallbackHull = 3000f;

        /// <summary>NPC hull for a vehicle, per the hierarchy above.
        /// GoF2 / Deep / Zephyr / VolNoor read the ship's real hull
        /// from VehicleData.Get; everything else gets FallbackHull.
        /// </summary>
        public static float HullForNpcVehicle(VehicleId id)
        {
            int v = (int)id;
            bool hasSourceHull = (v >= 22 && v <= 80)
                || (v >= 204 && v <= 214)
                || id == VehicleId.Zephyr
                || id == VehicleId.VolNoor;
            if (hasSourceHull)
            {
                return Mathf.Max(1f, VehicleData.Get(id).MaxHealth);
            }
            return FallbackHull;
        }

        // 2026-11-30 (Jesse): NPC shield / armour pools, as fractions
        // of max hull. GoF2 publishes NO NPC shield/armour values, so
        // these are a Groundfire adaptation, not GoF2's numbers — the
        // pools exist so the locked-target Shield / Armour / Hull
        // meters mean something and an NPC survives more than a
        // couple of shots. 25% each: a Betty (950 hull) carries
        // 237 shield + 237 armour (1424 effective vs a 120-dmg
        // Raccoon: 12 shots); a 3000-hull fallback NPC carries
        // 750 + 750 (4500 effective: 38 Raccoon shots).
        public const float NpcShieldFraction = 0.25f;
        public const float NpcArmourFraction = 0.25f;

        // 2026-11-30 (Jesse): ALL ranges to Galaxy on Fire 2
        // defaults — the 3 m firing range is gone. The whole chain
        // agrees at ONE range, 2700 m: the stock gun every NPC
        // fires, the "Light MG", is GoF2's starter gun Nirai
        // Impulse EX 1 at 2700 m (VehicleWeapon.DefaultRange).
        // 2026-11-30 (Jesse, "Yes 400-600"): NPC FIRE AT THE
        // PLAYER is capped at 100 m — 500 m (the midpoint of
        // 400–600 m) was still beyond visual range on a phone, so
        // a hostile firing from 300–500 m was invisible with a
        // sub-pixel tracer (Jesse 2026-11-30: "still getting shot
        // at from long range"); the 250 m tightening was still too
        // far (Jesse 2026-11-30 23:00: "The attack range from
        // hostile npcs is still too far") — at 250 m a car is ~8 px
        // on a phone, still effectively invisible. At 100 m a car
        // is ~20 px: the shooter is visible before the first shot
        // lands.
        // 2026-12-02 (Jesse): the 100 m cap was still too far —
        // "Change the 100 meter shots to 10 meters. From the
        // NPCs." NPC FIRE AT THE PLAYER was capped at 10 m, then
        // the same day (Jesse): "change the primary shooting
        // range of the NPCs to 20 meters." It is now capped at
        // 20 m: at 20 m the shooter is still clearly visible
        // before the first shot lands, so a shot can never come
        // from a vehicle the player hasn't seen.
        // Fire decision (Chase -> Attack),
        // raycast (WeaponRange) and falloff (FalloffDistance) are
        // all 20 m; AttackExitRange is 22 m (20 + 10%
        // hysteresis, the same pattern as the target lock's break
        // range) — the range at which a hostile drops back to
        // Chase, never a firing range: the raycast still stops at
        // 20 m. The hostile-faction on-sight aggro gate in
        // CheckFactionHostility follows AttackRange (20 m), so a
        // Hostile-standing NPC only turns hostile once it is
        // close to the player. Acquire / approach
        // is NOT capped: hostiles still close in from far (a
        // provoked or Hostile-standing NPC chases with no distance
        // lose-gate). Defend keeps the old 2700 m / 2970 m
        // (DefendRange / DefendExitRange) — NPC-vs-NPC only, never
        // damages the player, so the cap does not apply to it.
        // DesiredMin / DesiredMax are NOT weapon ranges — they are
        // the close-quarters dogfight band the NPC holds while
        // strafing (GoF2 publishes no equivalent), so they stay
        // 3 m / 40 m: the NPC opens fire at 20 m and closes to
        // the band while firing. Falloff is dead by construction
        // (the raycast stops at 20 m, so shotHit.distance can
        // never exceed FalloffDistance) — it is set to 20 m so
        // the number agrees with the rest of the chain.
        private const float AttackRange = 20f;
        private const float AttackExitRange = 22f;
        // HostileAggression416 (Jesse 2026-12-19): ground
        // band inside weapon range (was 3-40 m).
        private const float DesiredMinRange = 8f;
        private const float DesiredMaxRange = 16f;
        private const float WeaponRange = 20f;
        private const float FalloffDistance = 20f;
        // Defend-state range (NPC-vs-NPC only): the pre-cap GoF2
        // values, deliberately untouched by the 20 m player-fire
        // cap — a defender still scans, chases and shoots hostiles
        // out to 2700 m, and its shots never damage the player.
        private const float DefendRange = 2700f;
        private const float DefendExitRange = 2970f;
        private const float FalloffMultiplier = 0.6f;
        // 2026-12-01 (Jesse): hostile NPCs do NOT auto-lock the
        // player. Shots are aimed at the player's predicted position
        // (lead by shot travel time = distance / ProjectileSpeed)
        // inside an error cone, and the hit is resolved when the
        // shot would arrive — so a player driving straight is hit
        // and a player who jinks is missed. At 20 m the travel
        // time is 0.07 s, so the lead on a 48 m/s target is 3.2 m.
        private const float ProjectileSpeed = 300f; // m/s, nominal shot speed for the lead
        private const float MaxAimErrorDeg = 1.5f; // half-angle error cone on every shot

        /// <summary>One shot in flight: the line is fixed at fire
        /// time and the hit is resolved when the shot would arrive
        /// (arriveTime), so the lead is real — the player must still
        /// be on the line then. Resolved by ResolvePendingShots()
        /// from Update().</summary>
        private struct PendingShot
        {
            public Vector3 origin;
            public Vector3 direction;
            public float arriveTime;
            public float range;
        }
        private readonly List<PendingShot> pendingShots = new List<PendingShot>();
        private const float BurstOnTime = 0.5f;
        private const float BurstOffTime = 1.0f;
        private const float ShotInterval = 0.25f; // 4 shots/s in a burst
        private const float StrafeFlipInterval = 2.5f;
        private const float WaypointReachDistance = 8f;

        // Attack passes (2026-11-30, Jesse): flying hostiles make
        // GoF2-style runs instead of parking above the player.
        // The pass line aims at a point near the player offset
        // laterally 15–30 m (never the player's exact position, never
        // a vertical hover) and runs ~120 m past them before the
        // break; the reposition loiter sits 150–250 m out — inside
        // the 300 m despawn range, and hostiles get 30 s of grace
        // beyond it (NpcSpawner.HostileFarDespawnTime), so a pass
        // cycle can never despawn the attacker. Fire only while
        // running in and roughly pointed at the player (30° cone).
        // HostileAggression416: tighter/faster pass cycle for
        // every hostile NPC (pirates included); targeting
        // untouched. Was overshoot 120, break 180, lateral
        // 15-30, cone 30, reposition 150-250.
        private const float PassOvershootDistance = 85f;
        private const float PassBreakAlongDistance = 40f;
        private const float PassBreakDistance = 130f;
        private const float PassLateralOffsetMin = 8f;
        private const float PassLateralOffsetMax = 16f;
        private const float PassFireConeDeg = 40f;
        private const float PassCommitDistance = 120f;
        private const float RepositionDistanceMin = 90f;
        private const float RepositionDistanceMax = 160f;
        private const float HostileBurstOffTime = 0.5f;
        private const float HostileShotInterval = 0.20f; // 5 shots/s
        // Build #416 (Jesse 2026-12-19): Void ships attack
        // more often. They were already hostile from spawn;
        // the rarity was pass geometry (15-30 m lateral offset
        // vs the 20 m weapon range — only ~1/3 of passes ever
        // entered firing range) plus the long break/reposition
        // cycle and the 0.5 s on / 1.0 s off burst. Void-only
        // rates below (Jewel's calls); the 20 m fire rule,
        // damage per shot and Signature suppression are
        // untouched, and the Void Dragon Boss / wingmen are
        // excluded.
        private const float VoidPassLateralOffsetMin = 5f;
        private const float VoidPassLateralOffsetMax = 12f;
        private const float VoidPassOvershootDistance = 70f;
        private const float VoidPassBreakDistance = 110f;
        private const float VoidPassFireConeDeg = 45f;
        private const float VoidRepositionDistanceMin = 70f;
        private const float VoidRepositionDistanceMax = 120f;
        private const float VoidBurstOffTime = 0.4f;
        private const float VoidShotInterval = 0.20f; // 5 shots/s in a burst
        // Build #527 (v519, Jesse 2026-12-24): Vex is extremely
        // aggressive — constant fly-by attack passes. Tighter
        // and faster than even the Void cycle: lane well inside
        // the 20 m weapon range every run, short overshoot and
        // break, close reposition so the next pass starts at
        // once, wider fire cone, near-continuous bursts, and
        // 1.6x top speed on the pass. Damage per shot and the
        // 20 m fire range are unchanged (Jewel's calls).
        private const float VexPassLateralOffsetMin = 3f;
        private const float VexPassLateralOffsetMax = 7f;
        private const float VexPassOvershootDistance = 45f;
        private const float VexPassBreakDistance = 65f;
        private const float VexPassFireConeDeg = 70f;
        private const float VexRepositionDistanceMin = 45f;
        private const float VexRepositionDistanceMax = 70f;
        private const float VexBurstOffTime = 0.1f;
        private const float VexShotInterval = 0.12f;
        private const float VexSpeedMultiplier = 1.6f;
        // Build #528 (v520, Jesse 2026-12-24): the alien
        // fighters in the Black Hole system are very hostile.
        // They already spawned hostile (StartHostile) on the
        // Void cycle, but they emerge 650 m (hole) to
        // ~1,400 m (destroyer ring) from the arrival point
        // and only lined up an attack pass inside 20 m, so
        // the swarm trailed in slowly instead of attacking;
        // a fitted Void Signature also suppressed them
        // entirely (they wear the Voids faction as a dress
        // code, Jewel's call in #516). Now, like Vex, they
        // line up fly-by passes from wherever they emerge,
        // re-engage at any distance, fire through the break,
        // and no Signature suppresses them — the invaders
        // answer to nobody. Cycle numbers sit between Void
        // and Vex (Jewel's calls; there can be 60 of them in
        // the arena): lane inside the 20 m weapon range
        // every run, short break/reposition, wide cone,
        // fast bursts, 1.4x top speed (68 -> ~95 m/s) so a
        // destroyer launch reaches the player in seconds.
        // Damage per shot and the 20 m fire range are
        // unchanged; cloak still breaks their attack, same
        // as Vex. MarkBlackHoleAlien also covers Black Hole
        // incursion fighters on planets, so they fly the
        // same very-hostile cycle (flagged for Jesse).
        private const float AlienPassLateralOffsetMin = 4f;
        private const float AlienPassLateralOffsetMax = 9f;
        private const float AlienPassOvershootDistance = 55f;
        private const float AlienPassBreakDistance = 80f;
        private const float AlienPassFireConeDeg = 60f;
        private const float AlienRepositionDistanceMin = 55f;
        private const float AlienRepositionDistanceMax = 90f;
        private const float AlienBurstOffTime = 0.2f;
        private const float AlienShotInterval = 0.15f;
        private const float AlienSpeedMultiplier = 1.4f;

        /// <summary>Build #416: a Void-faction NPC ship (never
        /// a wingman, never the Void Dragon Boss) — flies the
        /// tighter, faster attack cycle above.</summary>
        private bool IsVoidAggressor
        {
            get { return Faction == FactionId.Voids && !IsWingman && !IsVoidBoss; }
        }
        private float PassLateralMinNow
        { get { return IsVex ? VexPassLateralOffsetMin : IsBlackHoleAlien ? AlienPassLateralOffsetMin : IsVoidAggressor ? VoidPassLateralOffsetMin : PassLateralOffsetMin; } }
        private float PassLateralMaxNow
        { get { return IsVex ? VexPassLateralOffsetMax : IsBlackHoleAlien ? AlienPassLateralOffsetMax : IsVoidAggressor ? VoidPassLateralOffsetMax : PassLateralOffsetMax; } }
        private float PassOvershootNow
        { get { return IsVex ? VexPassOvershootDistance : IsBlackHoleAlien ? AlienPassOvershootDistance : IsVoidAggressor ? VoidPassOvershootDistance : PassOvershootDistance; } }
        private float PassBreakNow
        { get { return IsVex ? VexPassBreakDistance : IsBlackHoleAlien ? AlienPassBreakDistance : IsVoidAggressor ? VoidPassBreakDistance : PassBreakDistance; } }
        private float PassFireConeNow
        { get { return IsVex ? VexPassFireConeDeg : IsBlackHoleAlien ? AlienPassFireConeDeg : IsVoidAggressor ? VoidPassFireConeDeg : PassFireConeDeg; } }
        private float RepositionMinNow
        { get { return IsVex ? VexRepositionDistanceMin : IsBlackHoleAlien ? AlienRepositionDistanceMin : IsVoidAggressor ? VoidRepositionDistanceMin : RepositionDistanceMin; } }
        private float RepositionMaxNow
        { get { return IsVex ? VexRepositionDistanceMax : IsBlackHoleAlien ? AlienRepositionDistanceMax : IsVoidAggressor ? VoidRepositionDistanceMax : RepositionDistanceMax; } }
        private float BurstOffNow
        { get { return IsVex ? VexBurstOffTime : IsBlackHoleAlien ? AlienBurstOffTime : IsVoidAggressor ? VoidBurstOffTime : HostileBurstOffTime; } }
        private float ShotIntervalNow
        { get { return IsVex ? VexShotInterval : IsBlackHoleAlien ? AlienShotInterval : IsVoidAggressor ? VoidShotInterval : HostileShotInterval; } }
        /// <summary>HostileAggression416: hostile NPCs chase
        /// and run passes at full top speed (was Void-only;
        /// others 0.85x top). Wingmen keep chaseSpeed via
        /// their own paths.</summary>
        private float ChaseSpeedNow
        { get { return IsWingman ? chaseSpeed : IsVex ? topSpeed * VexSpeedMultiplier : IsBlackHoleAlien ? topSpeed * AlienSpeedMultiplier : topSpeed; } }
        private const float RepositionReachDistance = 25f;
        // Build #449 (Jesse): hostile GROUND drive-by passes —
        // drive past/around the user in strategic passes instead
        // of strafing a close ring. Offset lane inside the 20 m
        // fire range, overshoot past the user, break, reposition
        // around them at a new bearing, next pass from the other
        // side. Distances are Jewel's calls.
        private const float GroundPassLateralMin = 7f;
        private const float GroundPassLateralMax = 13f;
        private const float GroundPassOvershoot = 55f;
        private const float GroundPassBreakAlong = 28f;
        private const float GroundPassBreakDistance = 75f;
        private const float GroundRepositionMin = 50f;
        private const float GroundRepositionMax = 80f;
        private const float GroundRepositionReach = 16f;
        // Separation (2026-12-02, build #48, Jesse): engaging NPCs
        // keep this centre-to-centre distance from each other.
        // 30 m is wider than any roster ship, so two attackers can
        // never overlap, and small enough that a group still fits
        // around the player on distinct bearings. Calibrated by
        // simulation (~/workspace/gof2_ground/build48/): 25 m
        // settled at ~19.5 m on the ~21 m strafe ring (the Attack /
        // Chase cycling at the 22 m exit keeps perturbing the ring),
        // 30 m settles at ~23 m. The same value is used by RaiderAI
        // (see NpcAI.SeparationOffset — one implementation, shared
        // by both populations).
        private const float SeparationRadius = 30f;
        // Maneuver-around (2026-12-21, build #453 / v445, Jesse:
        // "Npcs should not drive thru the user or each other,
        // but rather maneuver around" + garages / hangars /
        // stations too). The #48 separation push alone could
        // not do it: it is radial only, so head-on it cancels
        // the travel direction and MoveInDirection normalises
        // what is left and drives straight through; the player
        // was never an obstacle at all; and no step was ever
        // checked against another vehicle or a structure.
        // Now: SeparateGroundMove adds TANGENTIAL steering
        // around obstacles ahead (player, ground NPCs/raiders,
        // garage/hangar/station/building shells), and
        // GuardGroundStep is the hard backstop at the movement
        // choke point — a step that would cross the keep-out
        // circle / shell slides around it instead. Distances
        // are Jewel's calls.
        private const float ObstacleLookahead = 38f;
        private const float ObstacleNpcKeepOut = 10f;
        private const float ObstaclePlayerPad = 3.5f;
        private const float ObstacleStructureRadius = 2.6f;
        // How far an air aim point shifts at full repulsion (two
        // NPCs on top of each other): a different pass lane, not a
        // nudge — the pass lateral offset is only 15–30 m.
        private const float SeparationAirOffset = 40f;
        // Wander separation (2026-12-04, build #101, Jesse — NPCs
        // still clustered): the #48 separation only covered
        // ENGAGING NPCs, so neutral air NPCs orbiting a town and
        // ground NPCs driving the road loop could sit on top of
        // each other. The same 30 m radius now steers wanderers
        // too. Rate at which a wandering air NPC's orbit centre
        // drifts away from a neighbour at full repulsion: two
        // piled NPCs open a 30 m gap in ~1.5 s (each drifts at
        // this speed, so they part at twice it).
        private const float WanderOrbitCentreDriftSpeed = 10f;
        // Exact-overlap fallback (build #101): how close a
        // neighbour must be for the fallback to fire.
        // RepulsionFrom returns zero below 0.01 m, so two NPCs on
        // the same point would otherwise never split.
        private const float WanderOverlapFallbackDistance = 2f;
        // Map-wide roam (2026-12-04, build #112, Jesse — NPCs
        // should fly/drive around the ENTIRE map, not cluster in
        // one area): a wandering air NPC's orbit centre migrates
        // toward a random point in the roam rect (the land rect
        // inset 100 m, same bounds as the cross-country roam) at
        // this speed, retargeting ONLY on arrival (within
        // OrbitRoamArriveDistance) — the centre walks the full
        // leg between two uniform rect points, so the population
        // stays spread over the whole rect. A retarget TIMER
        // would NOT do: abandoning legs mid-way pulls every
        // centre toward the rect middle (each leg points at a
        // uniform target, so the mean direction is centre-ward)
        // and the population re-clusters in the central ~1000 m
        // — proven by verify_build112.py (timer version: 17/36
        // cells covered, 38% beyond 1000 m). The centre clamp
        // for a roaming orbit is the roam rect, not the ±980
        // desert clamp — the desert clamp would drag every orbit
        // back to the centre.
        private const float OrbitRoamSpeed = 10f;
        private const float OrbitRoamArriveDistance = 100f;
        private const float RoamRectHalfX = 2900f;
        private const float RoamRectMinZ = -650f;
        private const float RoamRectMaxZ = 2950f;
        // 2026-12-05 (build #149 — Void homeworld): the Void
        // space roam box for space NPCs — centred on the Void
        // space station (JumpGateSystem.StationPositionFor(Void)
        // = 48000, 250, 0), ±800 m in X/Z, y 200–300 m. No
        // authoritative space-box Z limit exists in the tree
        // (the #148 box is X-only, 47000–49000), so the extents
        // are a build decision: the station and Void ring
        // (48800, -400) sit within |z| <= 400 (the return gate
        // moved to (49250, -900) in build #189, outside this
        // box), and SpaceTraffic flies a 2000 m
        // box around the station — ±800 m keeps the NPCs in the
        // station's neighbourhood without reaching the ring
        // triggers. Y brackets the station altitude (250 m):
        // the traffic band is 180–330 m.
        private const float SpaceRoamHalfX = 800f;
        private const float SpaceRoamHalfZ = 800f;
        private const float SpaceRoamMinY = 200f;
        private const float SpaceRoamMaxY = 300f;
        // Defend cap (2026-12-04, build #112, Jesse — only two
        // neutral NPCs should attack any one hostile NPC at a
        // time): the most neutral defenders allowed on a single
        // hostile target (NpcAI or RaiderAI) at once.
        private const int MaxDefendersPerHostile = 2;
        private const float WorldHalfSize = 980f;

        // 2026-12-04 (build #103, Jesse — NPCs do the stunts):
        // the stunt-area constants. The hill-jump numbers mirror
        // the player's (VehicleController: HillJumpMinSpeed 15,
        // Min/MaxVy 3/12, RiseGravity 6, FallGravity 20, AirPitch
        // -8) so an NPC cresting a hill at speed launches and
        // lands like the player does. The gate radius is the
        // course rule (20 m flat, height ignored); the gap
        // detour is how close a course gate must be to a gap
        // centre for the NPC to steer for the gap instead.
        // Air maneuvers run every 6–18 s of orbit. Airtime is
        // capped at 4 s (force-land). The rect inset keeps NPCs
        // off the boundary where the heightmap clamps.
        private const float StuntGateReachDistance = 20f;
        private const float StuntGapDetourDistance = 80f;
        private const float StuntManeuverMinDelay = 6f;
        private const float StuntManeuverMaxDelay = 18f;
        private const float StuntMaxAirTime = 4f;
        private const float StuntClampInset = 25f;
        private const float StuntLaunchMinSpeed = 15f;
        private const float StuntLaunchMinVy = 3f;
        private const float StuntLaunchMaxVy = 12f;
        private const float StuntRiseGravity = 6f;
        private const float StuntFallGravity = 20f;
        private const float StuntAirPitch = -8f;

        // 2026-12-02 (galaxy map, build 18 — Vossk copy): the desert
        // clamp follows the position's own world — Terran ±980,
        // Vossk 19020..20980. The z clamp never moves (both worlds
        // span z -980..980). Every ±WorldHalfSize clamp in this file
        // routes through these helpers.
        // 2026-12-04 (build #103): stunt NPCs clamp to the stunt
        // rect instead — the land clamps would teleport a stunt NPC
        // 60 km back to the desert (and WorldForX routes the rect's
        // x to Vossk, so even the offset form is wrong there). The
        // methods are instance methods (not static) so they can
        // read the NPC's own stunt flag; every call site is an
        // instance method in this class.
        private float ClampWorldX(float x)
        {
            // 2026-12-05 (build #149 — Void homeworld): a space
            // NPC clamps to its world's space box, not the land
            // rect — the land clamp (±980 m around the world
            // offset, 39020..40980 for Void) would drag a space
            // NPC 7 km back to the desert on its first chase
            // frame. The centre is the NPC's own world's station
            // X, so the box follows StationPositionFor if it ever
            // moves. 2026-12-08 (build #255): the centre was the
            // Void station X hardcoded — a Vossk space NPC would
            // have been dragged 20 km to the Void box on its
            // first chase frame. WorldForX of the NPC's own
            // position is the established pattern (see
            // IsOutsideRoamBounds): the Vossk space box
            // (17650..19250) routes to Vossk, the Void box to
            // Void.
            // 2026-12-08 (build #260 — seven new home worlds):
            // the land clamp is world-routed through
            // WorldData.WorldForX / WorldOffsetFor, so the seven
            // new worlds need no per-world branch here — an NPC
            // at Octopod +140000 .. Old Ones +260000 clamps to
            // its own world's ±980 m land rect exactly like the
            // seven older worlds (WorldForX midpoints 130000 /
            // 150000 / 170000 / 190000 / 210000 / 230000 /
            // 250000, WorldOffsetFor Octopod..OldOnes — the
            // #260 enum / world-data work). A space NPC clamps
            // to its own world's space box below, same as
            // before.
            // 2026-12-08 (build #264 — Kaamo World): same —
            // Kaamo needs no branch here either. An NPC at
            // Kaamo +280000 clamps to its own world's ±980 m
            // land rect (WorldForX midpoint 270000, Old Ones /
            // Kaamo — the #264 enum / world-data work), and a
            // Kaamo space NPC clamps to its own world's space
            // box below, same as before.
            // 2026-12-08 (build #266 — Water World, offset
            // +300,000): same — Water needs no branch here
            // either. An NPC at Water +300000 clamps to its own
            // world's ±980 m rect (WorldForX midpoint 290000,
            // Kaamo / Water — the #266 enum / world-data work),
            // and a Water space NPC clamps to its own world's
            // space box below, same as before. Water has no
            // land rect (the whole planet is ocean), so a Water
            // ground clamp never runs — the spawner never
            // creates a ground NPC there — but the rect form is
            // the same, so no special case is needed.
            if (IsSpaceNpc || IsSpaceOnlyCapitalNpc)
            {
                WorldId world = WorldData.WorldForX(transform.position.x);
                float centreX = JumpGateSystem.StationPositionFor(world).x;
                // Build #516: Black Hole aliens roam the big
                // room (inset 200 m from its walls), not the
                // standard 800 m space roam box.
                float halfX = world == WorldId.BlackHole
                    ? JumpGateSystem.BlackHoleSpaceHalfExtent - 200f
                    : SpaceRoamHalfX;
                return Mathf.Clamp(x, centreX - halfX, centreX + halfX);
            }
            if (IsStuntNpc)
            {
                return ClampStuntX(x);
            }
            float offset = WorldData.WorldOffsetFor(WorldData.WorldForX(x));
            return Mathf.Clamp(x, offset - WorldHalfSize, offset + WorldHalfSize);
        }

        private float ClampWorldZ(float z)
        {
            // 2026-12-05 (build #149 — Void homeworld): a space
            // NPC clamps to its world's space box in Z too (see
            // ClampWorldX) — the land clamp (±980 m) would pin a
            // space NPC to the desert strip.
            // 2026-12-08 (build #256): the centre is the NPC's
            // own world's station Z (550 for every world) — the
            // old ±800 around 0 stuck out of the post-#251 box
            // (z -450..1550) on the low side and wasted 250 m
            // on the high side. Same shape as ClampWorldX's #255
            // fix; this also closes the live #255 gap (Vossk
            // space NPCs were clamping around 0 too).
            // 2026-12-08 (build #260 — seven new home worlds):
            // the Z clamp never moves between worlds (every
            // world spans z -980..980), so the seven new worlds
            // need no branch here — same clamp as the seven
            // older worlds. A space NPC clamps to its own
            // world's space box in Z too (see ClampWorldX).
            // 2026-12-08 (build #266 — Water World, offset
            // +300,000): same — Water needs no branch here
            // either. The Z clamp never moves between worlds,
            // and a Water space NPC clamps to its own world's
            // space box in Z too (see ClampWorldX).
            if (IsSpaceNpc || IsSpaceOnlyCapitalNpc)
            {
                WorldId world = WorldData.WorldForX(transform.position.x);
                float centreZ = JumpGateSystem.StationPositionFor(world).z;
                float halfZ = world == WorldId.BlackHole
                    ? JumpGateSystem.BlackHoleSpaceHalfExtent - 200f
                    : SpaceRoamHalfZ;
                return Mathf.Clamp(z, centreZ - halfZ, centreZ + halfZ);
            }
            if (IsStuntNpc)
            {
                return ClampStuntZ(z);
            }
            return Mathf.Clamp(z, -WorldHalfSize, WorldHalfSize);
        }

        // 2026-12-04 (build #112): the roam-rect clamp — the land
        // rect inset 100 m, per world (same bounds as the
        // cross-country roam and PickRoamTarget). Used by the
        // orbit-centre roam; the ±980 desert clamp would pin a
        // roaming orbit to the centre.
        private static float ClampRoamX(float x)
        {
            float offset = WorldData.WorldOffsetFor(WorldData.WorldForX(x));
            return Mathf.Clamp(x, offset - RoamRectHalfX, offset + RoamRectHalfX);
        }

        private static float ClampRoamZ(float z)
        {
            return Mathf.Clamp(z, RoamRectMinZ, RoamRectMaxZ);
        }

        // 2026-12-04 (build #103): the stunt-rect clamp (rect
        // inset StuntClampInset, so an NPC never sits on the
        // boundary where the heightmap clamps).
        private static float ClampStuntX(float x)
        {
            return Mathf.Clamp(x,
                StuntArea.RectMinX + StuntClampInset,
                StuntArea.RectMaxX - StuntClampInset);
        }

        private static float ClampStuntZ(float z)
        {
            return Mathf.Clamp(z,
                StuntArea.RectMinZ + StuntClampInset,
                StuntArea.RectMaxZ - StuntClampInset);
        }

        // 2026-12-03 (build #74): the drive-only roam clamp — the
        // land rect inset 50 m on X and 10 m on Z, per world.
        private static float ClampDriveX(float x)
        {
            float offset = WorldData.WorldOffsetFor(WorldData.WorldForX(x));
            return Mathf.Clamp(x, offset - 2950f, offset + 2950f);
        }

        private static float ClampDriveZ(float z)
        {
            return Mathf.Clamp(z, -690f, 2990f);
        }
        private const float GroundSampleStep = 1f;
        private const float MarkerBobAmplitude = 0.15f;
        private const float LightFlashInterval = 0.125f; // 4 Hz alternating

        private VehicleController vehicleController;
        private VehicleHealth health;
        private VehicleController playerController;
        private Transform playerTransform;
        private Transform muzzleTransform;
        private LineRenderer tracer;
        private Material tracerMaterial;
        private Color tracerColor = new Color(1f, 0.75f, 0.2f);
        private Renderer muzzleFlashRenderer;
        private GameObject muzzleFlashObject;

        // Neutral marker: cyan sphere while neutral, red + pulsing while
        // hostile. The marker has no collider (it must never block the
        // player's raycast or the controller's push-out).
        private GameObject markerObject;
        private Renderer markerRenderer;
        private Material markerMaterial;
        private float markerHeight = 2.5f;
        private float markerBaseScale = 1f;

        // Police light bar: red + blue lenses alternating at 4 Hz.
        private Renderer redLensRenderer;
        private Material redLensMaterial;
        private Renderer blueLensRenderer;
        private Material blueLensMaterial;
        private float lightTimer;
        private bool lightsRedOn = true;

        private Vector3 spawnPoint;
        private float topSpeed = 30f;
        private float turnRateDeg = 90f;
        private float cruiseSpeed = 13f;
        private float chaseSpeed = 25f;
        // 2026-12-02 (Jesse): flyers never fly sideways — AirThrustTowards
        // remembers whether the NPC is currently thrusting backward
        // (target behind) so the thrust direction never chatters at
        // the forward/backward boundary.
        private bool airReverse;
        private float damagePerShot = 2f;
        private float currentHealth;
        private float maxHealth;

        // Ground wander: the road triangle loop (RoadBuilder.LoopPoints
        // is a closed triangle: corners 0, 1, 2, then back to 0).
        private int loopIndex;
        private int loopDirection = 1;
        // 2026-12-03 (build #74): road-network wander state — the
        // road polylines of this NPC's world (one of
        // RoadBuilder.AllRoadPolylinesFor), the polyline this NPC
        // drives, its distance along it, and its travel direction
        // (+1 / -1; a closed loop wraps instead of reversing).
        private Vector2[][] roadPolylines;
        private int roadPolyIndex;
        private float roadDistance;
        private int roadDirection = 1;
        private const float RoadLookaheadDistance = 20f;
        // 2026-12-03 (build #74): cross-country wander state — the
        // land waypoint this NPC is driving to (roam rect inset
        // from the land rect, land-checked at pick time).
        private Vector3 roamTarget;
        private bool hasRoamTarget;

        // 2026-12-03 (build #79, Jesse): hostile water NPCs —
        // dive/ascend cycle mirroring build #75's creatures
        // (AmbientCreatures.PickDiveTarget): the sub swims
        // toward a target depth in its band, holds, then picks
        // a new target at least 20% of the band away, while
        // orbiting a home centre horizontally. Band: the upper
        // water column where diving play happens (-5..-250 m);
        // the water-station approach below -250 m stays clear
        // of hostiles. Depth is clamped per frame to WaterY - 2 m
        // (surface) and seabed + 3 m, same as #75.
        public const float WaterDiveTopY = -5f;
        public const float WaterDiveBottomY = -250f;
        private Vector3 waterHomeCentre;
        private float waterOrbitRadius;
        private float waterOrbitAngle;
        private float waterOrbitDirection;
        private float waterDiveY;
        private float waterDiveTargetY;
        private float waterDiveSpeed;
        private float waterHoldTimer;
        private float waterVerticalRate;
        // Moon wander (2026-11-30): circular loop around the landing
        // plain centre, same layout the ambient MoonTraffic rovers
        // drove (radius 62–118 m). The loop angle advances at
        // moonLoopSpeed / moonLoopRadius; the position is recomputed
        // from the angle every frame on MoonSurfaceY.
        private Vector3 moonLoopCentre;
        private float moonLoopRadius = 80f;
        private float moonLoopSpeed = 5f;
        private float moonLoopAngle;
        private float moonLoopDirection = 1f;
        // Air wander: orbit around a centre point.
        private Vector3 orbitCentre;
        private float orbitRadius = 80f;
        private float orbitAltitude = 18f;
        // 2026-12-04 (build #112): the orbit centre's roam
        // target — a random point in the roam rect the centre
        // migrates toward (see UpdateOrbit). Stunt NPCs never
        // use it (their orbit stays in the stunt rect).
        private Vector3 orbitRoamTarget;
        private bool hasOrbitRoamTarget;
        private float orbitAngle;
        private float orbitDirection = 1f;

        private float headingDeg;
        private float currentSpeed;
        private float groundAltitude;
        private Vector3 groundNormal = Vector3.up;
        private float flinchTimer;
        private float burstTimer;
        private float shotTimer;
        private float strafeTimer;
        private float strafeDirection = 1f;
        private float loseSightTimer;
        private float reacquireTimer;
        private float tracerTimer;
        private float flashTimer;
        // Build #462: burst-train travel state.
        private Vector3 tracerFrom;
        private Vector3 tracerTo;
        private ShotStyle tracerStyle;
        private float tracerHold;
        private float policeCheckTimer;
        private float standDownBobPhase;
        private Vector3 standDownPosition;
        private int playerHitCount;
        private bool wasHostile;
        private bool isDead;
        private bool isSetup;

        // Defence (2026-11-30, item 7): the hostile this neutral NPC
        // is currently defending the player against. defendTarget is
        // the victim's transform (aim point); defendNpcTarget /
        // defendRaiderTarget are the typed handles (one is always
        // null — the two hostile populations live in different
        // spawners). Cleared on exit from Defend.
        private Transform defendTarget;
        private NpcAI defendNpcTarget;
        private RaiderAI defendRaiderTarget;
        private float defendCheckTimer;

        // Attack-pass state (flying hostiles only). The pass line is
        // fixed at BeginPass (direction + lateral offset) but the aim
        // point slides with the player each frame, so a moving player
        // is still tracked while the run keeps its offset and never
        // becomes a hover above them.
        private enum PassPhase { Approach, Pass, Break, Reposition }
        private bool passActive;
        private PassPhase passPhase;
        private Vector3 passDirection;
        private Vector3 passPerp;
        private float passLateral;
        private Vector3 repositionPoint;
        // Build #449 (Jesse): strategic passes — the pass side
        // alternates every run (ground and air), so consecutive
        // passes cross on opposite sides of the user.
        private float lastPassSide;

        // Seconds continuously spent farther than DespawnDistance()
        // from the player; the spawner reads this for its despawn rules.
        public float FarTimer { get; private set; }

        public NpcState CurrentState { get; private set; }
        public bool IsFlyer { get; private set; }
        public bool IsPolice { get; private set; }

        /// <summary>
        /// 2026-12-03 (build #74): true for the drive-only
        /// population — a ground vehicle that NEVER flies, never
        /// takes off, and (RoadNetwork / CrossCountry) wanders the
        /// road network or the open terrain instead of the triangle
        /// loop. False for the 20 existing ground NPCs (mixed
        /// roster, triangle loop), flyers, police and moon rovers.
        /// </summary>
        public bool IsDriveOnly { get; private set; }
        // 2026-12-03 (build #79, Jesse): hostile water NPCs —
        // a submarine that lives in the ocean, dives and ascends
        // through the water column, and chases/attacks the player
        // while the player is diving. Read by the spawner (its
        // own list, respawn slot, despawn), the separation
        // snapshot (water NPCs never repel ground/air NPCs — the
        // flat XZ repulsion would shove a road NPC from a sub
        // 200 m below it), and Die (bounty for water raiders).
        public bool IsWater { get; private set; }

        /// <summary>
        /// 2026-12-03 (build #74): this NPC's wander mode (see
        /// NpcDriveMode). RoadLoop for everything that is not a
        /// drive-only NPC.
        /// </summary>
        public NpcDriveMode DriveMode { get; private set; }

        /// <summary>
        /// 2026-11-30 (Jesse: moon rovers as NPCs): true for a
        /// lunar rover NPC (MoonNpcSpawner). A moon NPC drives the
        /// moon's circular loops on the spherical surface
        /// (MoonSurfaceY) instead of the ground road loop, wraps at
        /// the limb like the player, and reports to MoonNpcSpawner
        /// instead of NpcSpawner — no police, no raiders, no
        /// faction standing on the moon (see MoonNpcSpawner).
        /// </summary>
        public bool IsMoonNpc { get; private set; }
        public bool IsHostile { get { return wasHostile || IsPolice; } }

        // Build #422 (Jesse): every NPC on Giedi Prime is hostile —
        // Harkonnen space brooks no neutrals. Set on first Update
        // for any ambient NPC owned by the Giedi Prime spawner
        // (wingmen, practice dummies and police excluded); a
        // faction Signature does not suppress it.
        public bool IsGiediHostile { get; private set; }

        // Build #422: killed by a Void incursion ground strike —
        // no police call, no faction-standing cost for the player.
        public bool KilledByVoidIncursion { get; private set; }

        // Build #470 (Jesse 2026-12-22): this NPC IS a Void
        // incursion ship (spawned by VoidIncursion through
        // NpcSpawner.SpawnVoidIncursionNpc, which marks it).
        // Regular Void-world NPCs are never marked — they pay
        // nothing, as before. Destroying a marked ship pays
        // VoidIncursionRewardCredits once (Die, isDead-guarded).
        public bool IsVoidIncursion { get; private set; }

        public const int VoidIncursionRewardCredits = 500;

        public void MarkVoidIncursion()
        {
            IsVoidIncursion = true;
        }

        // Build #516 (Jesse 2026-12-24): Black Hole alien
        // fighter (the ID4 craft at The Black Hole and in
        // Black Hole incursions). Build #528 (v520, Jesse):
        // very hostile — see the Alien* pass constants.
        // Its shots are purple energy
        // plasma blasts — thick purple plasma spheres with a
        // pale core — whatever faction colour it was dressed
        // in. Mark AFTER SetFaction (which sets tracerColor).
        public bool IsBlackHoleAlien { get; private set; }

        public static readonly Color BlackHolePlasmaColor =
            new Color(0.62f, 0.18f, 1f);

        public void MarkBlackHoleAlien()
        {
            IsBlackHoleAlien = true;
            tracerColor = BlackHolePlasmaColor;
            if (tracerMaterial != null)
            {
                RaiderAI.SetFlatColor(tracerMaterial, tracerColor);
            }
            if (muzzleFlashRenderer != null
                && muzzleFlashRenderer.material != null)
            {
                RaiderAI.SetFlatColor(
                    muzzleFlashRenderer.material,
                    BlackHolePlasmaColor);
            }
        }
        private bool voidIncursionDamageInProgress;

        /// <summary>Build #422: Void incursion strafing damage.
        /// Bypasses the player-provoke rule (the Void shot them,
        /// not Keith) and marks a lethal hit as an incursion kill.</summary>
        public void ApplyVoidIncursionDamage(float amount)
        {
            if (isDead || health == null || amount <= 0f)
            {
                return;
            }
            if (health.Health - amount <= 0f)
            {
                KilledByVoidIncursion = true;
            }
            voidIncursionDamageInProgress = true;
            health.ApplyDamage(amount);
            voidIncursionDamageInProgress = false;
            SyncHealth();
        }

        // 2026-12-08 (build #262 — GoF2-style wingmen): wingman mode.
        // A wingman is the player's own squad, not ambient traffic: it
        // flies in Formation around the player (UpdateWingman), never
        // roams / patrols, never scans randomly (it only engages the
        // player's lock, ships hostile to the player, or its ordered
        // target), never retaliates when shot by the player (OnHit),
        // and reports its death to WingmanManager, not the spawner
        // (Die). MarkWingman is called by NpcSpawner.SpawnWingman
        // right after Setup.
        public bool IsWingman { get; private set; }
        public WingmanRuntime Wingman { get; set; }
        private bool wingmanIsSubmarine;
        private NpcAI wingmanTarget;
        private float wingmanScanTimer;
        // EMP paralyze (wingman guns, design §4.3): seconds left
        // frozen. Set by ApplyEmpParalyze; Update freezes the NPC
        // while it runs — no movement, no firing, no state change.
        private float empParalyzeTimer;
        // Lighter wingman update (design §6.2(a)): the hostile scan
        // runs on a staggered timer, not every frame.
        private const float WingmanScanRange = 200f;
        private const float WingmanScanInterval = 0.5f;
        private const float EmpParalyzeSeconds = 3f;
        private const float WingmanFormationHeight = 10f;
        private const float WingmanLandCoverHeight = 30f;
        private const float WingmanWaypointArriveDistance = 30f;

        /// <summary>Mark this NPC as a wingman of the given runtime.
        /// Called by NpcSpawner.SpawnWingman right after Setup (so
        /// Vehicle / marker / tracer already exist).</summary>
        public void MarkWingman(WingmanRuntime runtime)
        {
            IsWingman = true;
            Wingman = runtime;
            wingmanIsSubmarine = (int)Vehicle >= 204 && (int)Vehicle <= 214;
            CurrentState = NpcState.Wander;
            // Friendly green dot (GoF2 §1.3): green marker + green
            // tracer, distinct from neutral cyan and hostile red.
            // UpdateMarker never recolors, so this survives.
            if (markerMaterial != null)
            {
                RaiderAI.SetFlatColor(markerMaterial, new Color(0.1f, 0.9f, 0.2f));
            }
            if (tracerMaterial != null)
            {
                RaiderAI.SetFlatColor(tracerMaterial, new Color(0.3f, 1f, 0.4f));
            }
        }

        /// <summary>Paralyze this NPC for `seconds` (wingman EMP
        /// blaster, design §4.3): frozen, no hull damage. A second
        /// hit refreshes the timer, never shortens it.</summary>
        public void ApplyEmpParalyze(float seconds)
        {
            bool wasDisabled = empParalyzeTimer > 0f;
            empParalyzeTimer = Mathf.Max(empParalyzeTimer, seconds);
            // Build #466 (Jesse): a disabled NPC drops its
            // carried cargo for the tractor beam, same as a
            // destroyed one — once per NPC (DropCarriedCargo).
            if (!wasDisabled && empParalyzeTimer > 0f)
            {
                DropCarriedCargo();
            }
        }

        /// <summary>Build #415: seconds of EMP/Ion disable
        /// left (sparks + frozen). Player EMP/Ion weapons
        /// disable for 30 s (Jesse).</summary>
        public float EmpDisabledRemaining
        {
            get { return empParalyzeTimer; }
        }

        // Build #415: carried cargo, rolled once — scanner
        // reveals it, death drops it. Build #466 (Jesse):
        // EMP/Ion disable drops it too, once per NPC —
        // destroying an NPC that already dropped on disable
        // drops nothing more (no farming the same cargo).
        private NpcCargoDrop.CargoLoad carriedCargo;
        private bool cargoRolled;
        private bool cargoDropped;
        public string ScannerCargoText()
        {
            if (cargoDropped)
            {
                return "Cargo dropped";
            }
            if (!cargoRolled)
            {
                carriedCargo = NpcCargoDrop.RollCargo();
                cargoRolled = true;
            }
            return carriedCargo.Describe();
        }

        /// <summary>Build #466: float the carried cargo at
        /// this NPC's position for the tractor beam. Called
        /// on death (Die) and on EMP/Ion disable
        /// (ApplyEmpParalyze); the first call wins. Wingmen,
        /// practice dummies and the Void Boss carry nothing.</summary>
        private void DropCarriedCargo()
        {
            if (cargoDropped || IsWingman || IsPracticeTarget
                || IsVoidBoss || IsStationaryBlackHoleDestroyer)
            {
                return;
            }
            cargoDropped = true;
            if (!cargoRolled)
            {
                carriedCargo = NpcCargoDrop.RollCargo();
                cargoRolled = true;
            }
            NpcCargoDrop.SpawnAt(transform.position, carriedCargo);
        }

        /// <summary>Build #415: this NPC's faction Signature
        /// is equipped — it must not attack the player.</summary>
        private bool SignatureSuppressesMe()
        {
            return !IsWingman && !IsVoidBoss && !IsGiediHostile
                && !IsStationaryBlackHoleDestroyer
                // Build #528 (v520, Jesse): Black Hole alien
                // fighters are very hostile — no faction
                // Signature suppresses the invaders, whatever
                // faction colours they were dressed in.
                && !IsBlackHoleAlien
                && EquipmentEffects.SignatureSuppresses(Faction);
        }
        /// <summary>
        /// 2026-12-04 (build #112): the hostile this NPC is
        /// currently defending the player against (Defend state),
        /// or null. Read by the defend-cap count — a defender
        /// holds one of its target's two slots while this is set.
        /// </summary>
        public Transform DefendTarget { get { return defendTarget; } }
        public int PlayerHitCount { get { return playerHitCount; } }
        public float CurrentHealth { get { return currentHealth; } }
        public float MaxHealth { get { return maxHealth; } }
        public VehicleId Vehicle { get; private set; }

        /// <summary>
        /// 2026-11-29 (factions): which GoF faction this NPC flies
        /// for. Neutral traffic is one of the 4 major factions
        /// (assigned by NpcSpawner); police are Midorian marshals;
        /// hostile raiders are Pirates / Voids / Black Guard. Default
        /// (enum 0) is Terran Federation — the Start() fallback path
        /// never leaves it unset.
        /// </summary>
        public FactionId Faction { get; private set; }

        /// <summary>
        /// True for a hostile-from-spawn raider (Pirate / Void /
        /// Black Guard). Raiders skip the 3-hit rule like police and
        /// never call the police when destroyed.
        /// </summary>
        public bool IsRaider { get; private set; }

        /// <summary>2026-12-11 (build #349): Kaamo Club quest pirate
        /// (outpost wing / entry wave). It is tracked by
        /// KaamoPirateOutposts, not by an ambient spawner population,
        /// so its death/despawn must not schedule a traffic respawn.</summary>
        public bool IsKaamoQuestPirate { get; private set; }

        public void MarkKaamoQuestPirate()
        {
            IsKaamoQuestPirate = true;
        }

        /// <summary>Build #416: the Void Dragon Boss — driven
        /// by VoidBoss, immune to Signature suppression and
        /// the provoke rule, death reports to VoidBoss only
        /// (no spawner, standing, cargo or respawn).</summary>
        public bool IsVoidBoss { get; private set; }

        public void MarkVoidBoss()
        {
            IsVoidBoss = true;
        }

        /// <summary>Build #524 (Jesse): Vex himself (story step 7,
        /// the purple Flying Car — the step-6 ground Vex is a
        /// RaiderAI with its own IsVex). No other NPC may attack
        /// Vex: allied defenders never pick him (TryStartDefence),
        /// player wingmen never pick or fire on him
        /// (PickWingmanTarget / WingmanFireOnce), and Defend fire
        /// never damages him even if a shot crosses him. The
        /// player (and the player's own turrets / sentry /
        /// missiles) can still hurt him — that fight is Keith's.
        /// Set once by MissionManager right after spawn.</summary>
        public bool IsVex { get; private set; }

        /// <summary>Build #529 (Jesse: "I'm not seeing Vex's
        /// vehicle during the battle"): a mission-spawned NPC
        /// (SpawnMissionNpc). Mission hostiles spawn at their
        /// marker wherever the player is, so the generic hostile
        /// far-despawn (300 m / 30 s) deleted Vex and his 10 Void
        /// Wingmen before Jesse could travel to the fight -- and
        /// the DestroyPirates tracker counted the despawns as
        /// kills. Mission NPCs never far-despawn; the mission
        /// runtime owns their lifetime (complete/abandon/replay
        /// cleanup destroys them).</summary>
        public bool IsMissionNpc { get; private set; }

        public void MarkMissionNpc()
        {
            IsMissionNpc = true;
            FarTimer = 0f;
        }

        // Build #529 (Jesse: Vex continually taunts during the
        // battle): rotating radio taunts while he is alive and
        // the player is in the battle area. HUD toast, never
        // dialogue -- dialogue would block the fight.
        private float vexTauntTimer;
        private int vexTauntIndex;
        private bool vexLowHealthTaunted;
        private static readonly string[] VexTaunts = new string[]
        {
            "VEX: Come on, Maxwell! My purple car is faster than your courage!",
            "VEX: Ten wingmen, one courier. I like my odds.",
            "VEX: You are flying into MY road now, Keith!",
            "VEX: The Voids ride with me -- where is your dragon-slayer now?",
            "VEX: Ha! Missed me again. Try aiming where I was!",
            "VEX: Rustport is mine, Maxwell. You just do not know it yet.",
            "VEX: Keep chasing, courier. My wingmen love target practice.",
            "VEX: That ship will not save you. Nothing saves you from me!",
        };

        public void MarkVex()
        {
            IsVex = true;
            // Build #527 (v519, Jesse): extremely aggressive —
            // Vex attacks the player from the moment he
            // appears, constant fly-by passes (UpdateChase
            // sends him straight into the pass machine).
            wasHostile = true;
            CurrentState = NpcState.Chase;
            burstTimer = 0f;
            shotTimer = 0f;
            SetMarkerHostile();
            IsMissionNpc = true;
            FarTimer = 0f;
            vexTauntTimer = 6f;
            vexTauntIndex = 0;
            vexLowHealthTaunted = false;
            // Build #529: make sure the vehicle is THERE and
            // seen. The Flying Car mesh is a 5 m car next to
            // full-size Void ships and read tiny/black in the
            // battle. Vex's car is scaled up to ship size
            // (12.5 m), every renderer forced on, materials
            // cloned with a purple emissive so the body can
            // never read black/invisible in field lighting,
            // plus a purple point light and a bigger marker.
            transform.localScale = transform.localScale * 2.5f;
            markerBaseScale = 2.5f;
            Renderer[] renderers =
                GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                r.enabled = true;
                r.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.On;
                // Build #539 (v531, Jesse: Vex's car STILL
                // not rendering properly): the #529 purple
                // emissive never showed — _EmissionColor is
                // MULTIPLIED by _EmissionMap, and the Flying
                // Car body's emission map is its near-black
                // lights texture, so purple x black = black.
                // Now, on the Body renderer only (turrets /
                // exhaust / marker keep their own materials):
                // emission map = the diffuse texture itself
                // with a strong purple emission colour, so
                // the car self-lights purple in any field
                // lighting; cull OFF as float AND int (URP
                // Lit _Cull is a Float property); fully
                // opaque, ZWrite on, geometry queue;
                // metallic 0 so no probe-less black paint;
                // solid purple fallback if the diffuse is
                // missing.
                if (r is MeshRenderer
                    && r.gameObject.name == "Body")
                {
                    Material[] mats = r.materials;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        Material mat = mats[m];
                        if (mat == null) continue;
                        Texture baseMap = mat.HasProperty("_BaseMap")
                            ? mat.GetTexture("_BaseMap") : null;
                        if (mat.HasProperty("_BaseColor"))
                        {
                            Color c = baseMap != null
                                ? mat.GetColor("_BaseColor")
                                : new Color(0.55f, 0.15f, 0.85f);
                            c.a = 1f;
                            mat.SetColor("_BaseColor", c);
                        }
                        if (mat.HasProperty("_EmissionColor"))
                        {
                            if (baseMap != null
                                && mat.HasProperty("_EmissionMap"))
                            {
                                mat.SetTexture(
                                    "_EmissionMap", baseMap);
                            }
                            mat.SetColor("_EmissionColor",
                                new Color(0.55f, 0.18f, 0.90f)
                                    * 0.85f);
                            mat.EnableKeyword("_EMISSION");
                        }
                        mat.SetFloat("_Cull", 0f);
                        mat.SetInt("_Cull",
                            (int)UnityEngine.Rendering
                                .CullMode.Off);
                        mat.SetFloat("_CullMode", 0f);
                        mat.doubleSidedGI = true;
                        if (mat.HasProperty("_Surface"))
                            mat.SetFloat("_Surface", 0f);
                        if (mat.HasProperty("_AlphaClip"))
                            mat.SetFloat("_AlphaClip", 0f);
                        if (mat.HasProperty("_SrcBlend"))
                            mat.SetInt("_SrcBlend",
                                (int)UnityEngine.Rendering
                                    .BlendMode.One);
                        if (mat.HasProperty("_DstBlend"))
                            mat.SetInt("_DstBlend",
                                (int)UnityEngine.Rendering
                                    .BlendMode.Zero);
                        if (mat.HasProperty("_ZWrite"))
                            mat.SetInt("_ZWrite", 1);
                        if (mat.HasProperty("_Metallic"))
                            mat.SetFloat("_Metallic", 0f);
                        if (mat.HasProperty("_Smoothness"))
                            mat.SetFloat("_Smoothness", 0.40f);
                        mat.DisableKeyword(
                            "_SURFACE_TYPE_TRANSPARENT");
                        mat.DisableKeyword("_ALPHATEST_ON");
                        mat.renderQueue = (int)UnityEngine
                            .Rendering.RenderQueue.Geometry;
                    }
                    r.materials = mats;
                }
            }
            GameObject glow = new GameObject("VexPurpleGlow");
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            Light light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.65f, 0.25f, 1f);
            light.intensity = 2.5f;
            light.range = 70f;
        }

        /// <summary>Build #529: continual Vex taunts. Called
        /// from Update; only while alive, hostile and the
        /// player is within battle range (flat distance, so a
        /// player in another world never hears him).</summary>
        private void UpdateVexTaunts(float dt)
        {
            if (!IsVex || isDead || playerTransform == null)
            {
                return;
            }
            float dist = FlatDistance(transform.position,
                playerTransform.position);
            if (dist > 2000f)
            {
                return;
            }
            if (!vexLowHealthTaunted && maxHealth > 0f
                && currentHealth <= maxHealth * 0.35f)
            {
                vexLowHealthTaunted = true;
                vexTauntTimer = 14f;
                if (HUD.Instance != null)
                {
                    HUD.Instance.ShowMessage(
                        "VEX: You think THIS stops me, Maxwell?! "
                        + "I am just getting started!", 4.5f);
                }
                return;
            }
            vexTauntTimer -= dt;
            if (vexTauntTimer > 0f)
            {
                return;
            }
            vexTauntTimer = 14f;
            if (HUD.Instance != null)
            {
                HUD.Instance.ShowMessage(
                    VexTaunts[vexTauntIndex % VexTaunts.Length],
                    4.5f);
            }
            vexTauntIndex++;
        }

        /// <summary>Build #516 follow-up (Jesse): one of the
        /// nine ID4 City Destroyers ringing The Black Hole. It
        /// sits completely still (no movement, no firing of its
        /// own — its five ID4 fighters do the fighting), is
        /// hostile-marked and destructible, and its death
        /// reports to nobody (no spawner, police, standing,
        /// cargo or respawn — BlackHoleArea owns the slot).</summary>
        public bool IsStationaryBlackHoleDestroyer { get; private set; }
        private Vector3 stationaryHoldPosition;
        private float stationaryHoldYaw;

        public void MarkStationaryBlackHoleDestroyer()
        {
            IsStationaryBlackHoleDestroyer = true;
            stationaryHoldPosition = transform.position;
            stationaryHoldYaw = transform.eulerAngles.y;
            wasHostile = true;
            CurrentState = NpcState.Wander;
            SetMarkerHostile();
            // Root is scaled down for the arena; keep the
            // hostile marker readable above the disc.
            markerBaseScale = 18f;
        }

        /// <summary>
        /// 2026-12-02 (build #46, Jesse — target practice range):
        /// true for a range practice dummy (TargetRange). It never
        /// moves, never fires, never turns hostile, and its death
        /// reports to TargetRange (respawn), never to NpcSpawner
        /// (no police, no Vossk retaliation, no faction standing,
        /// no traffic respawn). Set once by TargetRange right after
        /// Setup, via MarkPracticeTarget.
        /// </summary>
        public bool IsPracticeTarget { get; private set; }

        /// <summary>Hover point a practice target holds, set by
        /// MarkPracticeTarget from the spawn transform.</summary>
        private Vector3 practiceHoldPosition;

        /// <summary>Yaw a practice target holds (west, toward the
        /// towns), set by MarkPracticeTarget.</summary>
        private float practiceHoldYaw;

        /// <summary>
        /// 2026-12-02 (build #46): flag this NPC as a target-range
        /// practice dummy. Call right after Setup, before the first
        /// Update runs — it snapshots the hover point and yaw that
        /// Update holds every frame.
        /// </summary>
        public void MarkPracticeTarget()
        {
            IsPracticeTarget = true;
            practiceHoldPosition = transform.position;
            practiceHoldYaw = transform.eulerAngles.y;
        }

        /// <summary>
        /// 2026-12-04 (build #103, Jesse — NPCs do the stunts in
        /// the crash drive area): true for a stunt-area NPC
        /// (NpcSpawner's stunt manifest). A stunt NPC prioritises
        /// stunts while wandering in the area — ground NPCs drive
        /// the real Park Loop course (UpdateStuntCourse),
        /// flyers orbit over the area and run the air maneuvers
        /// (UpdateOrbit's maneuver state) — instead of the land
        /// wander. Combat is unchanged: a stunt NPC that turns
        /// hostile (raider roll / provoked) fights exactly like
        /// any NPC (Chase / Attack, 20 m fire range, police,
        /// bounties), and returns to stunting when it drops back
        /// to Wander in the area. Set once by NpcSpawner right
        /// after Setup, via MarkStuntNpc.
        /// </summary>
        public bool IsStuntNpc { get; private set; }

        /// <summary>
        /// 2026-12-04 (build #103): flag this NPC as a stunt-area
        /// NPC. Call right after Setup, before the first Update
        /// runs — it resets the course state so the first
        /// UpdateStuntCourse picks a track.
        /// </summary>
        public void MarkStuntNpc()
        {
            IsStuntNpc = true;
            stuntCourseIndex = -1;
            stuntGateIndex = 0;
            stuntGatePositions = null;
            stuntInLoop = false;
            stuntLoopIndex = -1;
            stuntLoopAngle = 0f;
            stuntLoopCooldown = 0f;
            stuntAirborne = false;
            stuntAirVy = 0f;
            stuntAirTime = 0f;
            stuntManeuverActive = false;
            stuntManeuverTimer = UnityEngine.Random.Range(
                StuntManeuverMinDelay, StuntManeuverMaxDelay);
        }

        /// <summary>
        /// 2026-12-05 (build #149 — Void homeworld): true for a
        /// Void space NPC — a hostile Void ship that lives in the
        /// Void space box around the station (48000, 250, 0) and
        /// hunts the player there. It orbits a space centre at a
        /// fixed altitude (UpdateSpaceOrbit) instead of a
        /// terrain-relative orbit, its X/Z clamps are the space
        /// box instead of the land rect, and it only chases /
        /// attacks while the player is in space (the water-NPC
        /// rule, mirrored: a sub only hunts a diving player).
        /// Set once by NpcSpawner right after Setup, via
        /// MarkSpaceNpc — which re-runs SetupOrbit so the orbit
        /// is built for space, not for the terrain below.
        /// Void (hostile), Vossk (neutral, build #255) and Terran
        /// (neutral, build #256) spawn space NPCs.
        /// </summary>
        public bool IsSpaceNpc { get; private set; }

        // Capital hulls only ever in space (Jesse 2026-12-25:
        // the carrier was still showing up on the planet).
        // Spawn guards already substitute capitals outside
        // space, but a capital spawned in space could still
        // be seen planetside: the space roam box overlaps the
        // planet rect edge, enemy pursuit kept a hostile
        // capital in Chase toward a planetside player, and a
        // capital wingman/mission ship spawned in space
        // followed the player down. So while the player is
        // not in space a capital NPC (ids 392-398) is hidden,
        // held in its world's space box, and never chases,
        // attacks or defends; it reappears in space. Player
        // purchase/ownership/flying one himself is unchanged.
        private bool IsSpaceOnlyCapitalNpc
        {
            get
            {
                int v = (int)Vehicle;
                return v >= 392 && v <= 398;
            }
        }

        public bool IsHiddenOutsideSpace
        {
            get { return capitalHiddenOutsideSpace; }
        }

        private bool capitalHiddenOutsideSpace;

        private void SetCapitalHiddenOutsideSpace(bool hidden)
        {
            if (capitalHiddenOutsideSpace == hidden)
            {
                return;
            }
            capitalHiddenOutsideSpace = hidden;
            Renderer[] renderers =
                GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                // Never force a tracer line back on; its own
                // decay/clear logic owns LineRenderer.enabled.
                r.enabled = hidden ? false : !(r is LineRenderer);
            }
            if (markerObject != null)
            {
                markerObject.SetActive(!hidden);
            }
            if (hidden)
            {
                ClearShotEffects();
            }
        }

        private void HoldCapitalInSpace(float dt)
        {
            if (CurrentState == NpcState.Chase
                || CurrentState == NpcState.Attack
                || CurrentState == NpcState.Defend)
            {
                CurrentState = NpcState.Wander;
            }
            Vector3 pos = transform.position;
            pos.x = ClampWorldX(pos.x);
            pos.z = ClampWorldZ(pos.z);
            pos.y = Mathf.Clamp(pos.y, SpaceRoamMinY, SpaceRoamMaxY);
            transform.position = pos;
            if (!capitalHiddenOutsideSpace)
            {
                // First frame planetside: re-centre the space
                // orbit here (a wingman/mission capital's
                // orbit centre was built for the planet).
                orbitCentre = pos;
                hasOrbitRoamTarget = false;
            }
            SetCapitalHiddenOutsideSpace(true);
            SyncHealth();
            if (!isDead)
            {
                UpdateSpaceOrbit(dt);
                Vector3 held = transform.position;
                held.x = ClampWorldX(held.x);
                held.z = ClampWorldZ(held.z);
                held.y = Mathf.Clamp(held.y,
                    SpaceRoamMinY, SpaceRoamMaxY);
                transform.position = held;
            }
        }

        // 2026-12-06 (build #191 — Jesse: NPCs visible in every
        // dark place): dark-glow state. ApplyDarkGlow clones the
        // hull materials (NpcDarkGlow) and stores the world so the
        // ~1 Hz toggle in Update can follow the day/night cycle
        // on the planet; space/water/moon/Void NPCs are always
        // dark, so their glow never toggles off. The materials
        // are the per-NPC clones — never shared, never mutated
        // in place.
        private Material[] darkGlowMaterials;
        private WorldId darkGlowWorld;
        private bool darkGlowOn;
        private float darkGlowTimer;
        // Jesse 2026-12-25: throttle for the hostile-
        // stays-visible-while-player-stealthed guard.
        private float hostileVisibleTimer;
        // Jesse 2026-12-28: cloak search -- a hostile that was
        // chasing/attacking when the player cloaked stays in
        // the area and makes random search flybys (drive-bys /
        // swim-bys) around the last-known position instead of
        // dropping to its Wander loop, whose orbit / road /
        // water centre is usually far away -- the snap to that
        // loop is what made hostiles appear to disappear the
        // moment the player cloaked. No firing while searching
        // (UpdateFiring's cloak gate is unchanged); the search
        // radius widens the longer the cloak holds.
        private bool cloakSearchActive;
        private Vector3 cloakSearchCentre;
        private Vector3 cloakSearchTarget;
        private float cloakSearchTimer;
        private float cloakSearchElapsed;

        /// <summary>
        /// 2026-12-06 (build #191): apply the dark glow for this
        /// NPC's world — clones the textured hull materials and
        /// sets the initial state from the darkness rule (space /
        /// water / moon / Void: on at once; planet: on only in the
        /// night segment). Call once, right after Setup (after
        /// MarkSpaceNpc for a space NPC, so the first state is
        /// right). Safe to call on any NPC — a ship with no
        /// textured hull material simply gets no glow.
        /// </summary>
        public void ApplyDarkGlow(WorldId world)
        {
            darkGlowWorld = world;
            darkGlowOn = NpcDarkGlow.IsDark(world, IsSpaceNpc, IsWater, IsMoonNpc);
            darkGlowMaterials = NpcDarkGlow.CloneGlowMaterials(gameObject, world, darkGlowOn);
            darkGlowTimer = UnityEngine.Random.Range(0f, 1f);
        }

        /// <summary>
        /// 2026-12-06 (build #191): ~1 Hz staggered toggle — a
        /// planet NPC's glow follows the day/night cycle (on at
        /// night, off by day). Staggered by a random phase per
        /// NPC so the whole population never flips on one frame.
        /// Space/water/moon/Void NPCs are always dark, so the
        /// state never changes and this is a no-op for them.
        /// </summary>
        private void UpdateDarkGlowTick(float dt)
        {
            if (darkGlowMaterials == null || darkGlowMaterials.Length == 0)
            {
                return;
            }
            darkGlowTimer -= dt;
            if (darkGlowTimer > 0f)
            {
                return;
            }
            darkGlowTimer = 1f;
            bool dark = NpcDarkGlow.IsDark(darkGlowWorld, IsSpaceNpc, IsWater, IsMoonNpc);
            if (dark != darkGlowOn)
            {
                darkGlowOn = dark;
                NpcDarkGlow.SetGlow(darkGlowMaterials, dark);
            }
        }

        /// <summary>
        /// 2026-12-05 (build #149 — Void homeworld): flag this
        /// NPC as a Void space NPC. Call right after Setup,
        /// before the first Update runs — it re-runs SetupOrbit
        /// so the orbit centre / altitude are the space ones
        /// (Setup itself ran the land orbit, because the flag
        /// was not set yet — same post-Setup fix-up shape as
        /// MarkStuntNpc).
        /// </summary>
        public void MarkSpaceNpc()
        {
            IsSpaceNpc = true;
            SetupOrbit();
        }

        // --- proximity NPCs (build #257) ---
        // Jesse, SETTLED 2026-12-08 01:17–01:18 EST: in ALL
        // worlds, NPCs randomly fly (air/space), drive (land),
        // or dive (underwater) NEAR THE USER and MAKE PASSES —
        // they approach and fly/drive/dive PAST the user and
        // continue on, rather than hovering or circling in
        // place. A proximity NPC steers toward a pass target on
        // the far side of the player's CURRENT position; on
        // arrival it either loops back for another pass (50%)
        // or disperses (50% — Despawn, and the spawner's top-up
        // tick re-seeds the slot after the 20 s gate). The
        // numbers (300 m bubble, 30–60 m closest approach,
        // 50/50) are PROPOSALS from the #260 design §6.5, not
        // Jesse's words. Passes only run in Wander — a hostile
        // proximity NPC fights exactly like any NPC (Chase /
        // Attack) and resumes passing if it drops back to
        // Wander. Set once by NpcSpawner right after Setup
        // (after MarkSpaceNpc for a space passer), via
        // MarkProximityNpc.
        // 2026-12-08 (build #260 — seven new home worlds):
        // the pass steering (PickProximityPass /
        // UpdateProximityPass, below) and the anchor are
        // world-agnostic — the pass target is built from the
        // player's CURRENT position (300 m bubble, 30–60 m
        // closest approach), the mode follows the USER's
        // domain (FLY in air/space, DRIVE on land, DIVE
        // underwater), and the clamps inside the steering
        // calls route through ClampWorldX/Z (WorldForX), so a
        // passer in Octopod .. Old Ones stays in its own
        // world's bounds exactly like the older worlds. The
        // 800 m despawn lives in the spawner's top-up tick
        // (2x the 300 m bubble — see UpdateProximityNpcs),
        // and the old set despawns / a new set spawns when
        // the user changes world (the presence gates). The
        // #260 extension is on the spawner side: the set is
        // seeded in the world's own ships (Grey Vol Noors,
        // Leonid Draakens, the 184-type mixture in the five
        // mixture worlds — see PickProximityVehicleId), with
        // the shade/original mix for Grey / Leonid.
        // 2026-12-08 (build #264 — Kaamo World, Jesse,
        // SETTLED: "All neutral npcs, no hostiles"): Kaamo
        // uses this same pass steering unchanged — the
        // spawner seeds the set in the 184-type mixture (see
        // PickProximityVehicleId's explicit Kaamo case) and
        // the passes are always friendly flybys, because a
        // hostile proximity NPC cannot exist in Kaamo (the
        // spawner never starts one hostile — see
        // KaamoNoRetaliation in NpcSpawner.cs). 2026-12-09
        // (build #309): the spawner still never starts one
        // hostile, but a Kaamo NPC CAN now turn hostile after
        // 3 hits (OnHit provoke gate removed, Jesse: "Yes,
        // Kaamo turns hostile too") — the flybys stay friendly
        // until the player shoots one. No per-world branch is
        // needed here: the steering, the anchor and the clamps
        // are all world-agnostic.
        // 2026-12-08 (build #266 — Water World, design §6.5,
        // PROPOSED): Water uses this same pass steering
        // unchanged, with a 3 fly / 0 drive / 3 dive split
        // (see NpcSpawner.ProximityCountFor). Dive behaviour
        // for the 3 proximity divers: a diver is a Deep sub
        // (IsWater) — PickProximityPass holds the player's
        // depth clamped to the dive band, and
        // UpdateProximityPass steers it with MoveWaterToPoint,
        // so it makes dive-by passes under/around the player
        // underwater, at the same 30–60 m closest approach
        // and 50% loop-back / 50% disperse as the flyers. No
        // drive behaviour in Water: there is no land, the
        // spawner seeds 0 drive slots (WaterProximityDrive-
        // Count), and the MoveInDirection driver branch below
        // never runs for a Water NPC. No per-world branch is
        // needed here either: the steering, the anchor and
        // the clamps are all world-agnostic (ClampWorldX/Z
        // route through WorldForX, offset +300,000).
        public bool IsProximityNpc { get; private set; }

        private Vector3 proximityPassTarget;
        private bool proximityHasPass;
        private const float ProximityPassArriveDistance = 40f;

        /// <summary>
        /// 2026-12-08 (build #257): flag this NPC as a
        /// proximity passer and pick its first pass target
        /// (relative to the player's current position). Call
        /// right after Setup (after MarkSpaceNpc for a space
        /// passer), before the first Update runs.
        /// </summary>
        public void MarkProximityNpc()
        {
            IsProximityNpc = true;
            PickProximityPass();
        }

        /// <summary>
        /// 2026-12-08 (build #257): pick the far end of the
        /// next pass — a point on the far side of the player,
        /// 300 m out (the bubble radius), with a fresh random
        /// 30–60 m lateral offset, so the straight line from
        /// here to the target passes the player at 30–60 m.
        /// Flyers hold their current altitude (space passers:
        /// the player's altitude, clamped to the space box);
        /// divers hold the player's depth (clamped to the dive
        /// band); drivers ignore y (ground follow). A null
        /// player (no vehicle yet) leaves the pass unset — the
        /// next UpdateProximityPass retries once the player is
        /// acquired.
        /// </summary>
        private void PickProximityPass()
        {
            if (playerTransform == null)
            {
                proximityHasPass = false;
                return;
            }
            Vector3 playerPos = playerTransform.position;
            Vector3 flatToPlayer = playerPos - transform.position;
            flatToPlayer.y = 0f;
            if (flatToPlayer.sqrMagnitude < 0.01f)
            {
                flatToPlayer = new Vector3(1f, 0f, 0f);
            }
            flatToPlayer.Normalize();
            Vector3 perp = new Vector3(-flatToPlayer.z, 0f, flatToPlayer.x);
            // Keep the NPC's current side: the pass line from
            // here to the target then passes the player at
            // ~(L1+L2)/2 — 30–60 m when both laterals share a
            // sign. A fresh random sign could put the line
            // through the player (0 m) when the two cancel.
            Vector3 toNpc = transform.position - playerPos;
            toNpc.y = 0f;
            float currentLateral = Vector3.Dot(toNpc, perp);
            float lateral = UnityEngine.Random.Range(
                NpcSpawner.ProximityPassClosestMin, NpcSpawner.ProximityPassClosestMax)
                * (currentLateral >= 0f ? 1f : -1f);
            // Continue PAST the player: the target is one bubble
            // radius beyond them in the NPC-to-player direction.
            Vector3 target = playerPos + flatToPlayer * NpcSpawner.ProximityBubbleRadius
                + perp * lateral;
            if (IsWater)
            {
                target.y = Mathf.Clamp(playerPos.y, WaterDiveBottomY, WaterDiveTopY);
            }
            else if (IsSpaceNpc)
            {
                target.y = Mathf.Clamp(playerPos.y, SpaceRoamMinY, SpaceRoamMaxY);
            }
            else if (IsFlyer)
            {
                target.y = transform.position.y;
            }
            proximityPassTarget = target;
            proximityHasPass = true;
        }

        /// <summary>
        /// 2026-12-08 (build #257): the pass movement — steer
        /// toward the pass target with the medium's own
        /// steering (MoveAirToPoint for flyers incl. space,
        /// MoveWaterToPoint for divers, MoveInDirection for
        /// drivers) and finish the pass on arrival: 50%
        /// loop-back (a fresh pass from wherever the player is
        /// now) / 50% disperse (Despawn — the spawner re-seeds
        /// the slot after the 20 s gate). The clamps inside the
        /// steering calls keep the passer in its world's
        /// bounds; the spawner's top-up tick drops it if the
        /// player changes medium or outruns it.
        /// </summary>
        private void UpdateProximityPass(float dt)
        {
            if (!proximityHasPass)
            {
                PickProximityPass();
                if (!proximityHasPass)
                {
                    return;
                }
            }
            float speed = flinchTimer > 0f ? cruiseSpeed * 0.5f : cruiseSpeed;
            if (IsWater)
            {
                MoveWaterToPoint(proximityPassTarget, speed, dt);
                if (Vector3.Distance(transform.position, proximityPassTarget) < ProximityPassArriveDistance)
                {
                    ProximityPassComplete();
                }
                return;
            }
            if (IsFlyer)
            {
                MoveAirToPoint(proximityPassTarget, speed, dt);
                if (FlatDistance(transform.position, proximityPassTarget) < ProximityPassArriveDistance)
                {
                    ProximityPassComplete();
                }
                return;
            }
            Vector3 flatToTarget = proximityPassTarget - transform.position;
            flatToTarget.y = 0f;
            // Build #453: proximity drivers maneuver around
            // the user / other vehicles / structures too.
            float passSpeedFactor;
            Vector3 passDir = SeparateGroundMove(
                transform.position, this, flatToTarget.normalized,
                flatToTarget.normalized, out passSpeedFactor);
            MoveInDirection(passDir, speed * passSpeedFactor,
                dt, true);
            if (FlatDistance(transform.position, proximityPassTarget) < ProximityPassArriveDistance)
            {
                ProximityPassComplete();
            }
        }

        // Jesse 2026-12-25: hostile NPCs stay visible when
        // the player goes into stealth -- they must not go
        // invisible. Cloak still breaks their chase/attack
        // (they drop to Wander and stop firing, as before);
        // only their visibility is protected: while the
        // player is cloaked, a hostile's renderers and marker
        // are forced back on (tracers excluded -- their own
        // decay owns LineRenderer.enabled; a capital held
        // hidden outside space stays hidden, per the capital
        // space-only rule). Throttled to 4x/s.
        private void EnsureHostileVisibleWhilePlayerCloaked(
            float dt)
        {
            if (!IsHostile || isDead
                || capitalHiddenOutsideSpace
                || playerController == null
                || !playerController.IsCloaked)
            {
                return;
            }
            hostileVisibleTimer -= dt;
            if (hostileVisibleTimer > 0f)
            {
                return;
            }
            hostileVisibleTimer = 0.25f;
            Renderer[] renderers =
                GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r != null && !(r is LineRenderer)
                    && !r.enabled)
                {
                    r.enabled = true;
                }
            }
            if (markerObject != null
                && !markerObject.activeSelf)
            {
                markerObject.SetActive(true);
            }
        }

        // Jesse 2026-12-28: cloak search movement. The centre
        // is the player's position when the search began (last
        // known -- the hostile does not track the cloaked
        // player). Each leg is a random flyby lane past that
        // centre: a target on a random bearing at a widening
        // radius with a random lateral offset, steered with
        // the medium's own steering (air / water / ground), so
        // it works in space, sky, ground and underwater alike.
        // Arrival or the leg timer picks the next random lane.
        // FarTimer is held at 0: a searching hostile never
        // far-despawns while the player is cloaked.
        private void UpdateCloakSearch(float dt)
        {
            FarTimer = 0f;
            passActive = false;
            if (!cloakSearchActive)
            {
                cloakSearchActive = true;
                cloakSearchCentre = playerTransform.position;
                cloakSearchElapsed = 0f;
                PickCloakSearchTarget();
            }
            cloakSearchElapsed += dt;
            cloakSearchTimer -= dt;
            if (cloakSearchTimer <= 0f
                || FlatDistance(transform.position,
                    cloakSearchTarget) < 14f)
            {
                PickCloakSearchTarget();
            }
            float speed = ChaseSpeedNow * 0.85f;
            if (flinchTimer > 0f)
            {
                speed *= 0.5f;
            }
            if (IsWater)
            {
                MoveWaterToPoint(cloakSearchTarget, speed, dt);
                return;
            }
            if (IsFlyer)
            {
                MoveAirToPoint(cloakSearchTarget, speed, dt);
                return;
            }
            Vector3 flatToTarget = cloakSearchTarget
                - transform.position;
            flatToTarget.y = 0f;
            if (flatToTarget.sqrMagnitude < 0.01f)
            {
                return;
            }
            float speedFactor;
            Vector3 dir = SeparateGroundMove(transform.position,
                this, flatToTarget.normalized,
                flatToTarget.normalized, out speedFactor);
            MoveInDirection(dir, speed * speedFactor, dt, true);
        }

        private void PickCloakSearchTarget()
        {
            float radius = Mathf.Lerp(45f, 110f,
                Mathf.Clamp01(cloakSearchElapsed / 25f));
            float angle = UnityEngine.Random.Range(0f,
                Mathf.PI * 2f);
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f,
                Mathf.Sin(angle));
            Vector3 perp = new Vector3(-dir.z, 0f, dir.x);
            float lane = UnityEngine.Random.Range(-35f, 35f);
            Vector3 target = cloakSearchCentre
                + dir * UnityEngine.Random.Range(
                    radius * 0.6f, radius)
                + perp * lane;
            if (IsWater)
            {
                target.y = Mathf.Clamp(
                    cloakSearchCentre.y
                        + UnityEngine.Random.Range(-20f, 20f),
                    WaterDiveBottomY, WaterDiveTopY);
            }
            else if (IsSpaceNpc)
            {
                target.y = Mathf.Clamp(
                    cloakSearchCentre.y
                        + UnityEngine.Random.Range(-25f, 25f),
                    SpaceRoamMinY, SpaceRoamMaxY);
            }
            else if (IsFlyer)
            {
                // Search at the player's altitude band, but
                // never dive to a grounded player's height.
                target.y = Mathf.Max(cloakSearchCentre.y + 12f,
                    transform.position.y
                        + UnityEngine.Random.Range(-8f, 8f));
            }
            else
            {
                target.y = cloakSearchCentre.y;
            }
            cloakSearchTarget = target;
            float legDistance = FlatDistance(transform.position,
                target);
            float legSpeed = Mathf.Max(ChaseSpeedNow * 0.85f, 1f);
            cloakSearchTimer = Mathf.Clamp(
                legDistance / legSpeed + 3f, 5f, 20f);
        }

        private void ProximityPassComplete()
        {
            // Jesse 2026-12-25: a hostile proximity NPC never
            // disperses/despawns at the end of a pass --
            // cloaking dropped it to Wander, and the 50%
            // disperse then made it vanish while the
            // player was stealthed. Hostiles loop back
            // for another pass and stay visible/present
            // until destroyed (enemy-pursuit rule).
            if (IsHostile
                || UnityEngine.Random.value < 0.5f)
            {
                PickProximityPass();
                return;
            }
            Despawn();
        }

        /// <summary>
        /// 2026-12-05 (build #149 — Void homeworld): makes this
        /// NPC hostile from spawn — the Void rule (Jesse: ALL
        /// Void NPCs hostile everywhere, on sight). Same
        /// hostility as StartHostile (chase, red marker, no
        /// 3-hit rule) but WITHOUT IsRaider: Void NPCs are the
        /// world's hostile population, not raiders — setting
        /// IsRaider on all 200+ would corrupt the raider counts
        /// and pay a bounty + standing deltas for every Void
        /// kill (the same reason StartRetaliation does not set
        /// it for Vossk). Also WITHOUT BecomeHostile's heal /
        /// toast: at spawn the hull is already full (the heal
        /// is a no-op) and 200 spawn toasts would spam the HUD.
        /// </summary>
        public void StartHostileOnSight()
        {
            wasHostile = true;
            CurrentState = NpcState.Chase;
            burstTimer = 0f;
            shotTimer = 0f;
            SetMarkerHostile();
        }

        // --- stunt-area state (build #103) ---
        // Course driving: which real track (0 = Park Loop, the
        // only driving course — the flying Sky Loop is never
        // picked, see PickStuntCourse) and which gate of it the
        // NPC is steering for; the gate positions are cached per
        // course pick (StuntCourses.RaceGatePositions allocates).
        private int stuntCourseIndex = -1;
        private int stuntGateIndex;
        private Vector2[] stuntGatePositions;
        // Loop traversal: the loop being driven (index into
        // StuntArea's loops), the unwrapped angle on it, and
        // the world radius the angle advances over.
        private bool stuntInLoop;
        private int stuntLoopIndex = -1;
        private float stuntLoopAngle;
        private float stuntLoopRadius;
        // Entry cooldown after a loop exit (seconds): the
        // parametric traversal ends ON the entry point, so
        // without it the NPC would re-enter on the next frame
        // and loop forever (the player's forward-driven loop
        // exits past the entry point and needs no cooldown).
        private float stuntLoopCooldown;
        // Hill-jump airtime: the bounded airborne state for a
        // ground stunt NPC (the player's hill-jump, mirrored —
        // same launch rule, same rise/fall gravity, same
        // nose-up attitude; see ApplyGroundFollow).
        private bool stuntAirborne;
        private float stuntAirVy;
        private float stuntAirTime;
        // Air maneuvers: the flyer's stunt state inside
        // UpdateOrbit — a countdown to the next maneuver, then
        // the running kind + progress (roll / pitch / heading
        // from the VehicleController profiles).
        private float stuntManeuverTimer;
        private bool stuntManeuverActive;
        private SpecialManeuver stuntManeuverKind;
        private float stuntManeuverElapsed;
        private float stuntManeuverDuration;
        private float stuntManeuverStartHeading;

        private void Awake()
        {
            vehicleController = GetComponent<VehicleController>();
            WorldData.OnOriginShifted += OnOriginShifted407;
            health = GetComponent<VehicleHealth>();
            CurrentState = NpcState.Wander;
            FindMuzzle();
            BuildTracer();
            BuildMuzzleFlash();
            // 2026-12-01 (Jesse): health bars under the NPC —
            // registered here so every NPC kind gets them (neutral,
            // police, raider, moon rover); Unregister in OnDestroy.
            NpcHealthBars.Register(this);
        }

        // Build #407 / v399 (Jesse: floating-origin relayout):
        // cached render positions ride the origin shift.
        private void OnOriginShifted407(float deltaX)
        {
            spawnPoint.x += deltaX;
            roamTarget.x += deltaX;
            waterHomeCentre.x += deltaX;
            moonLoopCentre.x += deltaX;
            orbitCentre.x += deltaX;
            orbitRoamTarget.x += deltaX;
            standDownPosition.x += deltaX;
            repositionPoint.x += deltaX;
            practiceHoldPosition.x += deltaX;
            stationaryHoldPosition.x += deltaX;
            proximityPassTarget.x += deltaX;
        }

        private void OnDestroy()
        {
            WorldData.OnOriginShifted -= OnOriginShifted407;
            NpcHealthBars.Unregister(this);
        }

        private void Start()
        {
            if (!isSetup)
            {
                Setup(transform.position, false, false, VehicleId.Duster,
                    HullForNpcVehicle(VehicleId.Duster), HostileDamageFraction * 100f);
            }

            headingDeg = transform.eulerAngles.y;
            AcquirePlayer();
        }

        /// <summary>
        /// 2026-11-29 (factions): called by the spawner right after
        /// Setup. Records the faction and dresses the NPC in its
        /// colors — neutral marker in the faction color, tracer in the
        /// faction color (so a provoked NPC fires faction-colored
        /// shots). Police keep their red marker and pale blue-white
        /// tracer; only the faction identity is recorded for them.
        /// </summary>
        public void SetFaction(FactionId faction)
        {
            Faction = faction;
            if (IsPolice)
            {
                return;
            }
            if (markerMaterial != null && !wasHostile)
            {
                RaiderAI.SetFlatColor(markerMaterial,
                    FactionData.FactionMarkerColor(faction));
            }
            tracerColor = FactionData.FactionTracerColor(faction);
            if (tracerMaterial != null)
            {
                RaiderAI.SetFlatColor(tracerMaterial, tracerColor);
            }
        }

        /// <summary>
        /// 2026-12-02 (galaxy map, build 18 — Vossk copy): the
        /// spawner that owns this NPC. Set by NpcSpawner.SpawnOne /
        /// SpawnHostileRaider / SpawnPolice (and by
        /// MoonNpcSpawner.SpawnMoonNpc for moon NPCs, via
        /// OwningMoonSpawner). Die / Despawn report to the owning
        /// spawner — NOT always to NpcSpawner.Instance (the Terran
        /// one): a Vossk NPC reporting to the Terran spawner would
        // land in the wrong lists, trigger the wrong police
        // response and queue a respawn in the wrong world. Falls
        // back to the Terran singleton when unset (legacy spawns).
        /// </summary>
        public NpcSpawner OwningSpawner { get; set; }

        /// <summary>Same ownership rule for moon NPCs (see OwningSpawner).</summary>
        public MoonNpcSpawner OwningMoonSpawner { get; set; }

        /// <summary>
        /// 2026-11-29 (factions): makes this NPC hostile from spawn —
        /// a Pirate / Void / Black Guard raider. Skips the 3-hit rule
        /// like police (OnHit returns early once wasHostile is
        /// set) and never calls the police when destroyed (Die only
        /// calls OnNeutralNpcDestroyed while still neutral).
        /// </summary>
        public void StartHostile()
        {
            wasHostile = true;
            IsRaider = true;
            CurrentState = NpcState.Chase;
            burstTimer = 0f;
            shotTimer = 0f;
            SetMarkerHostile();
        }

        /// <summary>
        /// 2026-12-02 (galaxy map, build 18 — Vossk retaliation):
        /// turns this NPC hostile as part of the faction-wide
        /// retaliation (NpcSpawner.TriggerVosskRetaliation). Same
        /// hostility as a provoked NPC (BecomeHostile: chase, heal
        /// to the kill window, red marker) — but NOT StartHostile:
        /// that sets IsRaider = true, which would corrupt the
        /// raider counts and the kill-standing deltas.
        /// </summary>
        public void StartRetaliation()
        {
            BecomeHostile();
        }

        /// <summary>
        /// Called by NpcSpawner right after VehicleBuilder.BuildVehicle
        /// (or the police build). Must be called before the first Update
        /// runs (Start guards this). maxHealth / damagePerShot are
        /// computed by the spawner: maxHealth is the NPC hull hierarchy
        /// (NpcAI.HullForNpcVehicle — GoF2 / source-game hull, else the
        /// 3000 fallback), damagePerShot is a fraction of the player's
        /// max HP (HostileDamageFraction / PoliceDamageFraction — a
        /// Groundfire system, not GoF2 damage).
        /// isMoon (2026-11-30): a lunar rover NPC — drives a circular
        /// loop on the moon (moonLoopRadius / moonLoopSpeed) instead
        /// of the road loop / town orbit; see IsMoonNpc.
        /// driveMode (2026-12-03, build #74): the wander mode for a
        /// ground NPC — RoadLoop (the old triangle loop, default),
        /// RoadNetwork (follow one road polyline) or CrossCountry
        /// (roam the open terrain). Only the drive-only population
        /// passes anything but RoadLoop.
        /// </summary>
        public void Setup(Vector3 spawn, bool isFlyer, bool isPolice,
            VehicleId vehicle, float maxHealthValue, float damagePerShotValue,
            bool isMoon = false, float moonLoopRadius = 80f, float moonLoopSpeed = 5f,
            NpcDriveMode driveMode = NpcDriveMode.RoadLoop, bool isWater = false)
        {
            spawnPoint = spawn;
            IsFlyer = isFlyer;
            IsPolice = isPolice;
            IsMoonNpc = isMoon;
            Vehicle = vehicle;
            maxHealth = Mathf.Max(1f, maxHealthValue);
            currentHealth = maxHealth;
            damagePerShot = Mathf.Max(0.1f, damagePerShotValue);
            isSetup = true;

            VehicleData data = vehicleController != null && vehicleController.Data != null
                ? vehicleController.Data
                : VehicleData.Get(vehicle);
            topSpeed = data.TopSpeed;
            turnRateDeg = data.TurnRate * Mathf.Rad2Deg;
            cruiseSpeed = topSpeed * 0.45f;
            chaseSpeed = topSpeed * 0.85f;

            // 2026-12-03 (build #74): the drive mode is a ground
            // NPC property only — flyers and moon rovers always
            // read RoadLoop and IsDriveOnly stays false for them.
            DriveMode = NpcDriveMode.RoadLoop;
            IsDriveOnly = false;
            if (isMoon)
            {
                SetupMoonLoop(moonLoopRadius, moonLoopSpeed);
            }
            else if (isFlyer)
            {
                SetupOrbit();
            }
            else if (isWater)
            {
                // 2026-12-03 (build #79, Jesse): hostile water
                // NPC — a submarine in the ocean, not a road
                // driver: DriveMode stays RoadLoop and IsDriveOnly
                // stays false (it never drives a road), and the
                // dive/ascend wander is set up below.
                IsWater = true;
                SetupWater();
            }
            else if (driveMode == NpcDriveMode.RoadNetwork)
            {
                DriveMode = NpcDriveMode.RoadNetwork;
                IsDriveOnly = true;
                SetupRoadNetwork();
            }
            else if (driveMode == NpcDriveMode.CrossCountry)
            {
                DriveMode = NpcDriveMode.CrossCountry;
                IsDriveOnly = true;
                SetupCrossCountry();
            }
            else
            {
                // 2026-12-04 (build #112, Jesse — driving NPCs
                // should drive around the ENTIRE map): the 38
                // generic ground NPCs drive the road network
                // (one polyline end to end, like the drive-only
                // road NPCs) instead of the single desert
                // triangle — the triangle kept all 38 on the same
                // 1200 m loop in the central desert. IsDriveOnly
                // stays false (they are the mixed-roster ground
                // population, not the car-only drive population)
                // so respawn slot fidelity is unchanged; the
                // land-rect clamp follows DriveMode (see
                // MoveInDirection). SetupRoadLoop stays as the
                // UpdateRoadNetwork fallback (loopIndex /
                // loopDirection keep their field defaults).
                DriveMode = NpcDriveMode.RoadNetwork;
                SetupRoadNetwork();
            }

            BuildMarker();
            if (isPolice)
            {
                BuildLightBar();
                tracerColor = new Color(0.6f, 0.8f, 1f);
                if (tracerMaterial != null)
                {
                    RaiderAI.SetFlatColor(tracerMaterial, tracerColor);
                }
                CurrentState = NpcState.Chase;
                wasHostile = true;
            }
            else
            {
                CurrentState = NpcState.Wander;
            }

            // The builder attaches the controller / health / weapon as
            // a PLAYER vehicle (isPlayer = true): an NPC must not read
            // the player's joystick, must not fire on FIRE, and must
            // not respawn the player on death. Disable the controller
            // so the AI is the only driver — Health / ApplyDamage still
            // work while it is disabled (same pattern as RaiderAI).
            if (vehicleController != null)
            {
                VehicleData tuned = new VehicleData(data.Id, data.DisplayName,
                    data.Price, topSpeed, data.Accel,
                    turnRateDeg * Mathf.Deg2Rad, maxHealth, data.CargoCapacity,
                    data.WeaponName, data.WeaponDamage, data.WeaponFireRate);
                vehicleController.SetData(tuned);
                vehicleController.IsPlayerVehicle = false;
                vehicleController.enabled = false;
                // Flyers show the blue underside jets (the disabled
                // controller never toggles them itself).
                if (isFlyer && vehicleController.FlyExhaust != null)
                {
                    vehicleController.FlyExhaust.SetActive(true);
                }
            }
            if (health != null)
            {
                health.IsPlayer = false;
                health.SetMaxHealth(maxHealth, true);
                // NPC pools (2026-11-30, Jesse): shield + armour at
                // the NPC fractions of max hull, so the locked-target
                // meters mean something and damage drains shield ->
                // armour -> hull exactly like the player. Set AFTER
                // SetMaxHealth (which re-syncs pools from the
                // controller data — 0 for NPCs, they never call
                // WithEquipment).
                health.SetPools(maxHealth * NpcShieldFraction,
                    maxHealth * NpcArmourFraction, true);
                health.OnHit += OnHit;
                health.OnDestroyed += OnDestroyed;
            }
            VehicleWeapon weapon = GetComponent<VehicleWeapon>();
            if (weapon != null)
            {
                weapon.IsPlayerControlled = false;
            }

            headingDeg = transform.eulerAngles.y;
            AcquirePlayer();
        }

        /// <summary>
        /// Exact per-shot hit counter. Fires inside
        /// VehicleHealth.ApplyDamage / DamageHull via OnHit — on EVERY
        /// hit, including hits fully absorbed by the shield/armour
        /// pools (OnDamaged only fires on hull damage, so it would
        /// miss those and the 3-hit rule would never count them) —
        /// before the death check, so the health floor below (hits 1–2
        /// can never kill) and the hostile-turn heal both land before
        /// Destroyed is set. The player weapon is the usual damage
        /// source for an NPC — a defending neutral's shots (item 7)
        /// also arrive here, but only ever against an already-hostile
        /// NPC, for which this method returns early after SyncHealth
        /// (no provoke count, no flinch). A shot aimed at something
        /// behind the NPC still counts if it hits them (you shot them:
        /// it counts).
        /// </summary>
        private void OnHit(float amount)
        {
            if (isDead)
            {
                return;
            }

            // 2026-12-08 (build #262, GoF2 §1.3): a wingman shot by
            // the player never returns fire nor turns hostile — no
            // provoke count, no BecomeHostile, no police call, no
            // world retaliation. Damage still applies through the
            // health pools (the player CAN destroy their own
            // wingman); the standing cost lands in Die, as for a
            // neutral.
            if (IsWingman || IsVoidBoss
                || IsStationaryBlackHoleDestroyer
                || voidIncursionDamageInProgress)
            {
                SyncHealth();
                return;
            }

            // Build #415: signature-equipped faction NPCs do
            // not turn hostile when hit either.
            if (SignatureSuppressesMe())
            {
                SyncHealth();
                return;
            }

            // Police and pre-hostile raiders arrive hostile: hits only damage them.
            // 2026-12-02 (build #46): practice targets too — a dummy
            // never provokes, never turns hostile, never heals to a
            // kill window; the pools drain and the hull dies exactly
            // like a hostile's.
            if (IsPolice || wasHostile || IsPracticeTarget)
            {
                SyncHealth();
                return;
            }

            // 2026-12-08 (build #257 — Pirate bribe, Jesse,
            // SETTLED 2026-12-08 00:55 EST: "If the player shoots
            // them, they turn hostile."): a FIRST hit on a neutral
            // pirate NPC breaks the deal — ALL pirate NPCs turn
            // hostile at once (TriggerPirateHostility), not just
            // this one after 3 hits. The 3-hit rule below never
            // runs for a pirate: the bribe rule overrides it.
            // The hook fires whether the bribe is still pending
            // or already paid (shooting breaks the deal either
            // way); it cannot fire twice (TriggerPirateHostility
            // is idempotent, and a hostile NPC returns early
            // above). A moon / practice / police NPC never
            // reaches here, and a non-Pirate NPC's OwningSpawner
            // is never the Pirate instance.
            // Build #403 / v395 (Jesse): the first-shot hook covers
            // every pirate-tribute planet (GoF2 Var Lupra / Var
            // Hastra / Var Destro / Quineros / Sao Perula and the
            // Neox pirate locations), not just Pirate/Pirate2.
            if (OwningSpawner != null
                && NpcSpawner.IsPirateTributeWorld(OwningSpawner.World)
                && !OwningSpawner.PirateHostile)
            {
                OwningSpawner.TriggerPirateHostility();
                SyncHealth();
                return;
            }

            // 2026-12-08 (build #302, Jesse — "If the user starts
            // firing on any ships in the Nivelian homeworld have a
            // squad of five Spectres come out from the distance and
            // start attacking the user."): a FIRST hit on a neutral
            // Nivelian-world NPC summons a 5-Spectre response squad
            // (TrySpawnSpecterSquad) — any ship type, not just
            // Spectres. Same shape as the Pirate bribe hook above:
            // the early returns above already exclude wingmen,
            // police, pre-hostile, and practice targets, so none
            // of those can summon the squad, and wingman shots
            // never reach a neutral NPC (wingmen fire at hostiles
            // only), so the damage source here is the player.
            // Unlike the Pirate hook this does NOT return: the hit
            // still counts toward this victim's 3-hit provoke
            // below, so the victim's own provoke rule is
            // unchanged. The squad itself is anti-spam gated
            // inside TrySpawnSpecterSquad (no live squad + 60 s),
            // so further hits in the same engagement summon
            // nothing.
            // (build #307): the Nivelian2 copy inherits the
            // same squad — the hook keys on the spawner world,
            // and the copy's spawner runs the same picker.
            if (OwningSpawner != null && (OwningSpawner.World == WorldId.Nivelian
                || OwningSpawner.World == WorldId.Nivelian2))
            {
                OwningSpawner.TrySpawnSpecterSquad();
            }

            // 2026-12-08 (build #264 — Kaamo World, Jesse,
            // SETTLED: "All neutral npcs, no hostiles"):
            // the spawner carve-out (KaamoNoRetaliation in
            // NpcSpawner.cs) covers the WORLD-level paths: no
            // retaliation on a Kaamo kill, no police response,
            // no raider roll, no fresh spawn starting hostile.
            // 2026-12-09 (build #309 — Jesse: "Yes, Kaamo turns
            // hostile too"): the 3-hit individual provoke gate
            // that used to sit below is REMOVED — a Kaamo NPC
            // now turns hostile on its 3rd hit like every other
            // neutral NPC. The old exception is SUPERSEDED, not
            // erased from history: under it a Kaamo NPC never
            // turned hostile, not on entry, not on provocation,
            // not ever (the survive-heal was skipped at/after
            // the threshold so the damage stood and the player
            // could destroy it, design §6.3). What stays
            // Kaamo-only: CheckFactionHostility still returns
            // false for a Kaamo spawner (a Kaamo NPC never
            // attacks ON SIGHT via faction standing), and
            // KaamoNoRetaliation still covers kill-retaliation.
            // Jesse's 2026-12-09 decision was about being shot
            // 3 times only. The world routing (clamps, roam
            // targets, pass steering) is already generic via
            // WorldForX and needs no change for Kaamo.

            playerHitCount++;

            if (playerHitCount >= HitsToProvoke && !wasHostile)
            {
                BecomeHostile();
                return;
            }

            if (playerHitCount < HitsToProvoke)
            {
                Flinch();
                // Survive the provoking hits by design: even a Mammoth
                // cannon (40 dmg) switched to after spawn cannot kill
                // the NPC before its 3rd hit.
                if (health != null && health.Health < 1f)
                {
                    health.Heal(1f - health.Health);
                }
            }

            SyncHealth();
        }

        private void OnDestroyed()
        {
            Die();
        }

        private void SyncHealth()
        {
            if (health != null)
            {
                currentHealth = health.Health;
            }
        }

        private void BecomeHostile(bool factionHostility = false)
        {
            wasHostile = true;
            CurrentState = NpcState.Chase;
            burstTimer = 0f;
            shotTimer = 0f;

            // Guarantee the kill window against the player's CURRENT
            // weapon (not just the spawn-time one): at least 5 more
            // hits to destroy from here, even if the player switched
            // to a bigger gun after the NPC spawned. The heal is
            // capped at the NPC's max hull (Heal never exceeds it),
            // so the NPC is restored to at most its source-game hull
            // / the 3000 fallback — the old code ALSO raised MaxHealth
            // to `needed` here, which inflated the hull past its
            // GoF2 value; that raise is gone (2026-11-30, Jesse:
            // NPC durability comes from the source games).
            float needed = HitsToKillAfterProvoke * CurrentPlayerWeaponDamage();
            if (health != null)
            {
                if (health.Health < needed)
                {
                    health.Heal(needed - health.Health);
                }
                currentHealth = health.Health;
            }

            SetMarkerHostile();

            HUD hud = HUD.Instance;
            if (hud != null)
            {
                string name = vehicleController != null && vehicleController.Data != null
                    ? vehicleController.Data.DisplayName
                    : Vehicle.ToString();
                if (factionHostility)
                {
                    hud.ShowMessage("HOSTILE — " + FactionData.FactionShortName(Faction) + " " + name + " attacks on sight!", 3f);
                }
                else
                {
                    hud.ShowMessage("HOSTILE — " + FactionData.FactionShortName(Faction) + " " + name + " provoked!", 3f);
                }
            }
        }

        /// <summary>
        /// 2026-11-30 (item 8): a neutral NPC of a Hostile-standing
        /// faction attacks the player on sight — GoF2's rule (cross
        /// the threshold and the whole faction shoots on sight), no
        /// 3-hit rule. Moon NPCs are exempt (no standing on the
        /// moon); police are already hostile. Once hostile it stays
        /// hostile until destroyed, exactly like a provoked NPC.
        /// 2026-11-30 (long-range audit): "on sight" is gated at
        /// the player-fire cap (500 m, Jesse 2026-11-30) — a
        /// Hostile-standing NPC across the map used to turn hostile
        /// and chase from any distance, so the aggro range was
        /// effectively infinite. Beyond 500 m it stays neutral
        /// until the player closes in. Returns true when it turned
        /// hostile this frame.
        /// </summary>
        private bool CheckFactionHostility()
        {
            if (SignatureSuppressesMe())
            {
                return false;
            }
            if (IsMoonNpc || IsPolice || IsHostile)
            {
                return false;
            }
            // 2026-12-08 (build #264 — Kaamo World, Jesse:
            // "All neutral npcs, no hostiles"): a Kaamo NPC
            // never attacks on sight via faction standing —
            // it flies a random major faction's marker, but
            // that faction's standing must not make it hostile
            // (KaamoNoRetaliation).
            if (OwningSpawner != null && OwningSpawner.World == WorldId.Kaamo)
            {
                return false;
            }
            if (FactionData.StatusOf(FactionStanding.Get(Faction)) != FactionData.FactionStatus.Hostile)
            {
                return false;
            }
            // 2026-12-01 (Jesse): stealth cloak — a Hostile-standing
            // faction cannot acquire an invisible player on sight.
            // When the cloak ends the normal range check below
            // re-engages.
            if (playerController != null && playerController.IsCloaked)
            {
                return false;
            }
            // Enemy pursuit (Jesse 2026-12-25): a Hostile-standing
            // faction NPC comes after the player from ANY distance
            // and in any environment -- space, land, sky or sea.
            // The old 20 m on-sight gate meant enemies only aggroed
            // once already in firing range. Cloak / Signature /
            // Kaamo-neutral rules above still apply.
            if (playerTransform == null)
            {
                return false;
            }
            BecomeHostile(true);
            return true;
        }

        /// <summary>
        /// 2026-11-30 (item 7): an Allied/Friendly neutral NPC joins
        /// the fight when a hostile is attacking the player — it
        /// picks the nearest live hostile NPC / ground raider within
        /// its weapon range and enters the Defend state. Scanned at
        /// most every 0.5 s. Moon NPCs, police and already-hostile
        /// NPCs never defend. 2026-12-04 (build #112): at most two
        /// neutrals defend one hostile at a time
        /// (MaxDefendersPerHostile) — a full target is skipped for
        /// the next-nearest hostile with a free slot. Returns true
        /// when defence started.
        /// </summary>
        private bool TryStartDefence(float dt)
        {
            if (IsMoonNpc || IsPolice || IsHostile)
            {
                return false;
            }
            // Build #530 (v522, Jesse): capital NPCs in the
            // area attack — a battleship/carrier engages
            // hostile NPCs around it whatever the faction
            // standing. A freighter does the opposite: it
            // continues in its direction (keeps its course)
            // and never breaks off to chase a hostile.
            bool isFreighter =
                Vehicle == VehicleId.Gof2TerranFreighter
                || Vehicle == VehicleId.Gof2VosskFreighter
                || Vehicle == VehicleId.Gof2NivelianFreighter
                || Vehicle == VehicleId.Gof2MidorianFreighter;
            if (isFreighter)
            {
                return false;
            }
            bool isAttackCapital =
                Vehicle == VehicleId.Gof2TerranBattleship
                || Vehicle == VehicleId.Gof2VosskBattleship
                || Vehicle == VehicleId.Gof2TerranCarrier;
            if (!isAttackCapital
                && !FactionData.DefendsPlayer(
                    FactionStanding.Get(Faction)))
            {
                return false;
            }
            defendCheckTimer -= dt;
            if (defendCheckTimer > 0f)
            {
                return false;
            }
            defendCheckTimer = 0.5f;

            Transform best = null;
            NpcAI bestNpc = null;
            RaiderAI bestRaider = null;
            float bestDist = float.MaxValue;

            // 2026-12-02 (galaxy map, build 18): defence scans BOTH
            // worlds' live NPCs — a Vossk defender next to a Vossk
            // raider must see it, and a Terran defender must not
            // chase a Vossk NPC 20 km away (the DefendRange check
            // below filters by distance anyway).
            System.Collections.Generic.List<NpcAI> npcs = NpcSpawner.GetAllLiveNpcs();
            for (int i = 0; i < npcs.Count; i++)
            {
                NpcAI npc = npcs[i];
                // Build #524 (Jesse): no other NPC attacks Vex —
                // defenders skip him and take the next hostile
                // (his Void Wingmen are still fair game).
                if (npc == null || npc == this || !npc.IsHostile
                    || npc.IsVex
                    || npc.CurrentState == NpcState.Dead)
                {
                    continue;
                }
                // v653: distance first (cheap) -- GetComponent
                // only for hostiles actually in defend range.
                float dist = Vector3.Distance(transform.position, npc.transform.position);
                if (dist > DefendRange || dist >= bestDist)
                {
                    continue;
                }
                VehicleHealth npcHealth = npc.GetComponent<VehicleHealth>();
                if (npcHealth != null && npcHealth.Destroyed)
                {
                    continue;
                }
                // 2026-12-04 (build #112): the defend cap — at most
                // two neutrals on one hostile. A full target is
                // skipped, so this NPC takes the next-nearest
                // hostile with a free slot (or none this tick).
                // Build #530 (Jesse): an attack capital is
                // never turned away by the two-defender cap.
                if (!isAttackCapital
                    && CountDefendersFor(npc.transform, npcs) >= MaxDefendersPerHostile)
                {
                    continue;
                }
                best = npc.transform;
                bestNpc = npc;
                bestRaider = null;
                bestDist = dist;
            }

            RaiderSpawner raiderSpawner = RaiderSpawner.Instance;
            if (raiderSpawner != null)
            {
                System.Collections.Generic.List<RaiderAI> raiders = raiderSpawner.GetLiveRaiders();
                for (int i = 0; i < raiders.Count; i++)
                {
                    RaiderAI raider = raiders[i];
                    // Build #524 (Jesse): the step-6 ground Vex
                    // is off limits to defenders too.
                    if (raider == null || raider.IsVex
                        || raider.CurrentState == RaiderState.Dead)
                    {
                        continue;
                    }
                    float dist = Vector3.Distance(transform.position, raider.transform.position);
                    if (dist > DefendRange || dist >= bestDist)
                    {
                        continue;
                    }
                    // 2026-12-04 (build #112): the defend cap, same
                    // as for NpcAI hostiles — a raider counts its
                    // defenders by transform, so the two slots are
                    // shared across both hostile kinds.
                    if (!isAttackCapital
                        && CountDefendersFor(raider.transform, npcs) >= MaxDefendersPerHostile)
                    {
                        continue;
                    }
                    best = raider.transform;
                    bestNpc = null;
                    bestRaider = raider;
                    bestDist = dist;
                }
            }

            if (best == null)
            {
                return false;
            }
            defendTarget = best;
            defendNpcTarget = bestNpc;
            defendRaiderTarget = bestRaider;
            CurrentState = NpcState.Defend;
            burstTimer = 0f;
            shotTimer = 0f;
            return true;
        }

        /// <summary>
        /// 2026-12-04 (build #112): how many neutral NPCs are
        /// currently in Defend against this target (its transform
        /// is the identity for NpcAI hostiles and RaiderAI
        /// raiders alike). A defender holds its slot until its
        /// target dies or it exits Defend (UpdateDefend /
        /// ClearDefendTarget), so the count is live and slots free
        /// on their own. The list is the caller's snapshot
        /// (TryStartDefence's GetAllLiveNpcs) — no re-allocation.
        /// </summary>
        private static int CountDefendersFor(Transform target, System.Collections.Generic.List<NpcAI> npcs)
        {
            int count = 0;
            for (int i = 0; i < npcs.Count; i++)
            {
                NpcAI npc = npcs[i];
                if (npc != null && npc.CurrentState == NpcState.Defend
                    && npc.DefendTarget == target)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// Defend state: chase the hostile target and shoot it
        /// (FireOnce aims at the defend target while in this state).
        /// Exits to Wander when the target dies, stops being hostile,
        /// or leaves 2970 m. Never targets the player, never targets
        /// a neutral.
        /// </summary>
        private void UpdateDefend(float dt)
        {
            if (!DefendTargetAlive())
            {
                ClearDefendTarget();
                CurrentState = NpcState.Wander;
                return;
            }

            float flatDist = FlatDistance(transform.position, defendTarget.position);
            if (flatDist > DefendExitRange)
            {
                ClearDefendTarget();
                CurrentState = NpcState.Wander;
                return;
            }

            Vector3 toTarget = defendTarget.position - transform.position;
            if (IsFlyer)
            {
                // 2026-12-02 (build #48): separated aim point, so
                // several defenders converging on one hostile do not
                // pile onto the same point.
                MoveAirToPoint(SeparatedAimPoint(defendTarget.position + Vector3.up * 6f), chaseSpeed, dt);
            }
            else
            {
                Vector3 flat = new Vector3(toTarget.x, 0f, toTarget.z);
                if (flat.sqrMagnitude > 0.01f)
                {
                    // 2026-12-02 (build #48): separation + yield —
                    // several defenders converging on one hostile
                    // spread out instead of piling onto it.
                    float speedFactor;
                    Vector3 dir = SeparateGroundMove(transform.position, this,
                        flat.normalized, flat.normalized, out speedFactor);
                    MoveInDirection(dir, chaseSpeed * speedFactor, dt, true);
                }
            }

            bool canFire = flatDist <= DefendRange && HasLineOfSightTo(defendTarget);
            UpdateFiring(dt, canFire);
        }

        private bool DefendTargetAlive()
        {
            if (defendTarget == null)
            {
                return false;
            }
            if (defendNpcTarget != null)
            {
                // Build #524 (Jesse): never stay locked on Vex.
                if (defendNpcTarget.IsVex)
                {
                    return false;
                }
                if (defendNpcTarget.CurrentState == NpcState.Dead)
                {
                    return false;
                }
                VehicleHealth npcHealth = defendNpcTarget.GetComponent<VehicleHealth>();
                if (npcHealth != null && npcHealth.Destroyed)
                {
                    return false;
                }
                return defendNpcTarget.IsHostile;
            }
            if (defendRaiderTarget != null)
            {
                return !defendRaiderTarget.IsVex
                    && defendRaiderTarget.CurrentState != RaiderState.Dead;
            }
            return false;
        }

        private void ClearDefendTarget()
        {
            defendTarget = null;
            defendNpcTarget = null;
            defendRaiderTarget = null;
        }

        private void Flinch()
        {
            // Visible reaction, not hostility: a swerve + brief slowdown.
            headingDeg += UnityEngine.Random.Range(-15f, 15f);
            flinchTimer = 0.5f;
        }

        /// One live player-gun hit: the FITTED primary's GoF2 damage
        /// when the player has one fitted (VehicleWeapon.CurrentDamage
        /// — the same value the gun itself deals), else the vehicle's
        /// stock weapon damage. The old version read Data.WeaponDamage
        /// directly, which is the STOCK gun (10) even with a Raccoon
        /// (120) fitted — defender hits and the provoke heal then
        /// dealt 10 while the player's own gun dealt 120.
        /// </summary>
        private float CurrentPlayerWeaponDamage()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.PlayerVehicle != null)
            {
                VehicleWeapon weapon = gm.PlayerVehicle.GetComponent<VehicleWeapon>();
                if (weapon != null)
                {
                    return Mathf.Max(1f, weapon.CurrentDamage);
                }
                if (gm.PlayerVehicle.Data != null)
                {
                    return Mathf.Max(1f, gm.PlayerVehicle.Data.WeaponDamage);
                }
            }
            return 10f;
        }

        // Framerate attempt (Jesse, 2026-12-28): NPC tick LOD.
        // Far, non-hostile wandering NPCs tick staggered at
        // ~5 Hz with accumulated dt instead of every frame;
        // near/hostile/wingman/boss/police/combat NPCs always
        // full rate. Counts/behaviour unchanged.
        private float lodAccum;
        private float lodNextTick = -1f;
        private bool LodFullRate()
        {
            if (IsWingman || IsPolice || IsPracticeTarget
                || wasHostile || empParalyzeTimer > 0f
                || CurrentState != NpcState.Wander
                || IsSpaceOnlyCapitalNpc || IsVoidBoss)
            {
                return true;
            }
            if (playerTransform == null)
            {
                return false;
            }
            Vector3 d = transform.position
                - playerTransform.position;
            return d.sqrMagnitude < 400f * 400f; // v653 video: far wander full-rate radius 600->400 m
        }

        // v652 (Jesse 2026-12-31): whole-game FPS. Far
        // HOSTILE NPCs used to bypass tick LOD entirely
        // (wasHostile => full rate), so a planet of hostiles
        // (Void planet/space worst: every NPC hostile) ran
        // 200+ full AI Updates every frame. A hostile farther
        // than 1000 m from the player (700 m in Void/
        // VoidBoss) now ticks staggered at ~10 Hz with
        // accumulated dt; it returns to full rate the moment
        // it closes in. Boss/wingman/police/practice/capital/
        // EMP NPCs always full rate. Counts unchanged.
        private bool FarHostileLod()
        {
            if (!wasHostile || IsWingman || IsPolice
                || IsPracticeTarget || empParalyzeTimer > 0f
                || IsSpaceOnlyCapitalNpc || IsVoidBoss
                || playerTransform == null)
            {
                return false;
            }
            float range = (GameManager.CurrentWorld
                    == WorldId.Void
                || GameManager.CurrentWorld
                    == WorldId.VoidBoss) ? 400f : 450f; // v653 video: far-hostile LOD from 450 m (400 m Void/Umbral), was 1000/700 m; weapon range is 20 m, health bars 300 m
            Vector3 d = transform.position
                - playerTransform.position;
            return d.sqrMagnitude > range * range;
        }

        private void Update()
        {
            lodAccum += Time.deltaTime;
            if (!LodFullRate() || FarHostileLod())
            {
                if (lodNextTick < 0f)
                {
                    lodNextTick = Time.time
                        + (Mathf.Abs(GetInstanceID()) % 20) * 0.01f;
                }
                if (Time.time < lodNextTick)
                {
                    return;
                }
                lodNextTick = Time.time
                    + (FarHostileLod() ? 0.1f : 0.2f);
            }
            if (!IsGiediHostile && !IsWingman && !IsPracticeTarget
                && !IsPolice && !IsMoonNpc && !isDead
                && OwningSpawner != null
                && OwningSpawner.World == WorldId.GiediPrime)
            {
                IsGiediHostile = true;
                if (!wasHostile)
                {
                    StartHostileOnSight();
                }
            }
            float dt = lodAccum;
            lodAccum = 0f;
            // Laser shots never linger (Jesse 2026-12-25):
            // decay the tracer/flash before every early
            // return below (dead wreck, EMP, boss), so a
            // previous shot cannot freeze on screen in
            // space while its shooter is in one of those
            // states.
            if (dt > 0f)
            {
                DecayEffects(dt);
            }
            if (IsSpaceOnlyCapitalNpc
                && !JumpGateSystem.IsInSpace)
            {
                HoldCapitalInSpace(dt);
                return;
            }
            if (capitalHiddenOutsideSpace)
            {
                SetCapitalHiddenOutsideSpace(false);
            }
            if (isDead || dt <= 0f)
            {
                return;
            }
            EnsureHostileVisibleWhilePlayerCloaked(dt);

            // 2026-12-08 (build #262): EMP paralyze — frozen solid
            // while the timer runs: no movement, no firing, no state
            // change. In-flight shots still resolve (they were fired
            // before the paralyze landed).
            if (empParalyzeTimer > 0f)
            {
                empParalyzeTimer -= dt;
                SyncHealth();
                ResolvePendingShots();
                UpdateMarker(dt);
                KeepOutOfHangar();
                return;
            }

            if (playerTransform == null)
            {
                reacquireTimer -= dt;
                if (reacquireTimer <= 0f)
                {
                    reacquireTimer = 1f;
                    AcquirePlayer();
                }
            }

            SyncHealth();
            if (IsVoidBoss)
            {
                UpdateMarker(dt);
                KeepOutOfHangar();
                return;
            }
            if (IsStationaryBlackHoleDestroyer)
            {
                transform.position = stationaryHoldPosition;
                transform.rotation = Quaternion.Euler(
                    0f, stationaryHoldYaw, 0f);
                UpdateMarker(dt);
                UpdateDarkGlowTick(dt);
                return;
            }
            ResolvePendingShots();
            UpdateFarTimer(dt);
            UpdateVexTaunts(dt);
            UpdateMarker(dt);
            UpdateDarkGlowTick(dt);
            if (IsPolice)
            {
                UpdateLights(dt);
                UpdatePoliceStandDown(dt);
            }

            if (flinchTimer > 0f)
            {
                flinchTimer -= dt;
            }

            // 2026-12-03 (build #79): water NPCs measure the
            // player in 3D — a flat distance would call a player
            // 200 m above the sub "in range" while it is far out
            // of reach underwater. Land/air NPCs keep the flat
            // distance (their y is terrain-bound or ignored).
            // 2026-12-05 (build #149 — Void homeworld): space
            // NPCs measure in 3D too — a flat distance would
            // call a player 200 m below in the corridor "in
            // range" while it is a different altitude band
            // entirely (and would fire the 20 m chase/attack
            // gates across that gap).
            float playerDistance = playerTransform != null
                ? (IsWater || IsSpaceNpc
                    ? Vector3.Distance(transform.position, playerTransform.position)
                    : FlatDistance(transform.position, playerTransform.position))
                : float.MaxValue;

            // 2026-12-08 (build #262): wingmen run the lighter
            // Formation-follow update (UpdateWingman) instead of the
            // roam / chase / attack state machine — no roam/patrol,
            // no faction-hostility check, no defence scan.
            if (IsWingman)
            {
                UpdateWingman(dt);
                KeepOutOfHangar();
                return;
            }

            // Build #415: equipped faction Signature — this
            // NPC does not attack the player.
            if (SignatureSuppressesMe()
                && (CurrentState == NpcState.Chase
                    || CurrentState == NpcState.Attack))
            {
                CurrentState = NpcState.Wander;
            }

            switch (CurrentState)
            {
                case NpcState.Wander:
                    // 2026-12-02 (build #46): a practice target never
                    // moves, never checks faction hostility, never
                    // defends, never re-engages — it holds its hover
                    // point until destroyed.
                    if (IsPracticeTarget)
                    {
                        HoldPracticePosition();
                        break;
                    }
                    // Jesse 2026-12-28: cloak search (see the
                    // cloakSearch fields) -- a hostile stays and
                    // searches with random flybys while the
                    // player is cloaked, in every environment;
                    // it does not vanish to its Wander loop and
                    // does not attack. Uncloaking clears the
                    // search and the wasHostile resume below
                    // re-engages as before.
                    if (playerController == null
                        || !playerController.IsCloaked)
                    {
                        cloakSearchActive = false;
                    }
                    else if (wasHostile && playerTransform != null)
                    {
                        UpdateCloakSearch(dt);
                        break;
                    }
                    // 2026-11-30 (item 8): a Hostile-standing faction
                    // attacks on sight — no 3-hit rule. A defender
                    // check follows: Allied/Friendly neutrals join
                    // the fight against a hostile attacking the
                    // player (item 7). Either one leaves Wander.
                    if (CheckFactionHostility())
                    {
                        break;
                    }
                    if (TryStartDefence(dt))
                    {
                        break;
                    }
                    // 2026-12-01 (Jesse): stealth cloak — a provoked
                    // NPC (wasHostile) dropped to Wander while the
                    // player was cloaked re-engages when the cloak
                    // ends and the player is still in range. Silent
                    // resume: no second toast, no re-heal —
                    // BecomeHostile already ran when it was provoked.
                    // Enemy pursuit (Jesse 2026-12-25): re-engage
                    // from any distance once the cloak ends, not
                    // only inside 20 m.
                    if (wasHostile && !SignatureSuppressesMe()
                        && playerController != null
                        && !playerController.IsCloaked
                        && playerTransform != null)
                    {
                        CurrentState = NpcState.Chase;
                        burstTimer = 0f;
                        shotTimer = 0f;
                        break;
                    }
                    // 2026-12-08 (build #257 — proximity NPCs,
                    // Jesse, 2026-12-08 01:17–01:18 EST): a
                    // proximity NPC makes passes past the player
                    // (UpdateProximityPass) instead of any land /
                    // air / water wander. Combat is untouched:
                    // this branch only runs in Wander, after the
                    // faction-hostility / defence / cloak-resume
                    // checks above, so a hostile proximity NPC
                    // fights (Chase) and a defending one defends,
                    // and either resumes passing when it drops
                    // back to Wander.
                    if (IsProximityNpc)
                    {
                        UpdateProximityPass(dt);
                    }
                    else if (IsMoonNpc)
                    {
                        UpdateMoonLoop(dt);
                    }
                    else if (IsFlyer)
                    {
                        UpdateOrbit(dt);
                    }
                    else if (IsWater)
                    {
                        UpdateWaterWander(dt);
                    }
                    // 2026-12-04 (build #103, Jesse — NPCs do the
                    // stunts): a stunt ground NPC drives the real
                    // race courses instead of any land wander — the
                    // road / cross-country / triangle distinction
                    // is meaningless with no roads in the area, so
                    // all 50 ground NPCs (38 generic + 12
                    // drive-only) take this branch. Flyers take
                    // UpdateOrbit above (with the air-maneuver
                    // state). Combat is untouched: this branch only
                    // runs in Wander.
                    else if (IsStuntNpc)
                    {
                        UpdateStuntCourse(dt);
                    }
                    else if (DriveMode == NpcDriveMode.RoadNetwork)
                    {
                        UpdateRoadNetwork(dt);
                    }
                    else if (DriveMode == NpcDriveMode.CrossCountry)
                    {
                        UpdateCrossCountry(dt);
                    }
                    else
                    {
                        UpdateRoadLoop(dt);
                    }
                    break;
                case NpcState.Defend:
                    UpdateDefend(dt);
                    break;
                case NpcState.Chase:
                    UpdateChase(dt, playerDistance);
                    break;
                case NpcState.Attack:
                    UpdateAttack(dt, playerDistance);
                    break;
                case NpcState.StandDown:
                    UpdateStandDown(dt);
                    break;
            }

            // 2026-11-30 (moon NPCs): the same limb wrap as the
            // player (SpaceEnvironment.TryWrapMoonLimb) — a rover
            // driven or chased past the limb (d >= 350 m) reappears
            // on the landing plain at moon-local (0, -60), heading
            // and speed unchanged. Wander loops never reach the
            // limb (max 118 m), so this only ever fires for a
            // hostile rover chasing the player; a wrapped wanderer
            // recomputes its loop angle from the new position so
            // the loop continues from where it landed.
            if (IsMoonNpc)
            {
                ApplyMoonWrap();
            }

            // Build #416 (Jesse): never inside the hangar while
            // the user is docked — outside only.
            KeepOutOfHangar();
        }

        /// <summary>Build #416 (Jesse): hangar exclusion — see
        /// HangarView.KeepOutsideHangar. Flyers / space / water
        /// NPCs may exit over the top; ground NPCs stay on the
        /// ground and slide around the outside walls.</summary>
        private void KeepOutOfHangar()
        {
            HangarView.KeepOutsideHangar(transform,
                IsFlyer || IsSpaceNpc || IsWater || IsWingman);
        }

        /// <summary>
        /// 2026-11-30 (moon NPCs): the player's limb-wrap rule,
        /// applied to a moon NPC — see SpaceEnvironment.
        /// TryWrapMoonLimb for the rule. Returns true when the
        /// rover wrapped this frame.
        /// </summary>
        private bool ApplyMoonWrap()
        {
            Vector3 wrappedPos;
            if (!SpaceEnvironment.TryWrapMoonLimb(transform.position, out wrappedPos))
            {
                return false;
            }
            transform.position = wrappedPos;
            if (CurrentState == NpcState.Wander)
            {
                Vector3 offset = transform.position - moonLoopCentre;
                moonLoopAngle = Mathf.Atan2(offset.z, offset.x);
            }
            return true;
        }

        private void UpdateFarTimer(float dt)
        {
            // 2026-12-08 (build #262): wingmen never despawn for
            // distance — they hold Formation near the player (or hold
            // outside the mine / lava while the player is inside).
            if (IsWingman)
            {
                FarTimer = 0f;
                return;
            }
            // Build #529: mission NPCs (Vex + wingmen, escort
            // attackers, pirate waves) never far-despawn -- they
            // spawn at their marker wherever the player is and
            // must still be there when he travels to the fight.
            if (IsMissionNpc || IsVex)
            {
                FarTimer = 0f;
                return;
            }
            // Enemy pursuit (Jesse 2026-12-25): a hostile NPC
            // never far-despawns -- outrunning it, flying to the
            // sky/space or diving into the sea does not shake it;
            // it keeps coming until destroyed. Police keep their
            // escape rule (all police far for PoliceEscapeTime).
            if (IsHostile && !IsPolice)
            {
                FarTimer = 0f;
                return;
            }
            // 2026-12-03 (build #79): water NPCs measure the
            // far timer in 3D — a flat distance would despawn a
            // sub directly below a player on the surface, or keep
            // one alive that is 300 m away in depth.
            // 2026-12-05 (build #149 — Void homeworld): space
            // NPCs measure in 3D too — a flat distance would
            // keep a space NPC alive forever while the player
            // flies 200 m below it in the corridor, or despawn
            // one directly above a player on the ground.
            float distance = playerTransform != null
                ? (IsWater || IsSpaceNpc
                    ? Vector3.Distance(transform.position, playerTransform.position)
                    : FlatDistance(transform.position, playerTransform.position))
                : 0f;
            if (distance > DespawnDistance())
            {
                FarTimer += dt;
            }
            else
            {
                FarTimer = 0f;
            }
        }

        /// <summary>Distance beyond which the spawner may despawn a hostile / police NPC (FarTimer grace). Neutrals no longer use this — 2026-12-04 (build #112) they despawn only outside their roam bounds (IsOutsideRoamBounds).</summary>
        public float DespawnDistance()
        {
            return IsPolice ? NpcSpawner.PoliceDespawnDistance : 300f;
        }

        /// <summary>
        /// 2026-12-04 (build #112, Jesse — NPCs roam the entire
        /// map): has this NPC left its world's roam bounds? A
        /// neutral NPC is despawned ONLY on this now — the old
        /// 300 m far-despawn funnelled the whole population into
        /// a disc around the player. The bounds are the land rect
        /// plus a 500 m margin (a genuine escape, not a roam);
        /// stunt NPCs use the stunt rect instead. Moon / water
        /// NPCs never report outside (they are not swept by the
        /// land loop). Hostiles still use the FarTimer grace
        /// (DespawnDistance) — this is neutrals only.
        /// </summary>
        public bool IsOutsideRoamBounds()
        {
            // 2026-12-05 (build #149 — Void homeworld): a space
            // NPC never reports outside — it lives in its
            // world's space box (Void x 47200..48800, Vossk x
            // 17650..19250 post-#251), far outside the land
            // rect the bounds below test, so without this every
            // space NPC would read as escaped. Void space NPCs
            // are always hostile, so the sweep never uses this
            // for them anyway (hostiles use the FarTimer grace);
            // Vossk space NPCs are neutral (build #255) but the
            // same guard keeps them from being swept as escaped
            // — they persist at the cap, like the moon / water
            // NPCs. This is the same guard the moon / water NPCs
            // get.
            if (IsMoonNpc || IsWater || IsSpaceNpc || IsWingman)
            {
                return false;
            }
            if (IsStuntNpc)
            {
                const float margin = 500f;
                return transform.position.x < StuntArea.RectMinX - margin
                    || transform.position.x > StuntArea.RectMaxX + margin
                    || transform.position.z < StuntArea.RectMinZ - margin
                    || transform.position.z > StuntArea.RectMaxZ + margin;
            }
            WorldId world = WorldData.WorldForX(transform.position.x);
            const float roamMargin = 500f;
            return transform.position.x < WorldData.LandMinXFor(world) - roamMargin
                || transform.position.x > WorldData.LandMaxXFor(world) + roamMargin
                || transform.position.z < WorldData.LandMinZ - roamMargin
                || transform.position.z > WorldData.LandMaxZ + roamMargin;
        }

        private void UpdatePoliceStandDown(float dt)
        {
            if (!IsPolice)
            {
                return;
            }

            policeCheckTimer -= dt;
            if (policeCheckTimer > 0f)
            {
                return;
            }
            policeCheckTimer = 0.5f;

            // Jesse (2026-11-29): while the player drives the police
            // car, police NPCs do not attack — they stand down. The
            // moment the player switches away, normal rules resume.
            bool stoodDown = NpcSpawner.PlayerIsDrivingPoliceCar();
            if (stoodDown && (CurrentState == NpcState.Chase || CurrentState == NpcState.Attack))
            {
                CurrentState = NpcState.StandDown;
                standDownPosition = transform.position;
                standDownBobPhase = 0f;
                passActive = false;
            }
            else if (!stoodDown && CurrentState == NpcState.StandDown)
            {
                CurrentState = NpcState.Chase;
            }
        }

        private void UpdateStandDown(float dt)
        {
            // Hold position, gentle hover bob. No chase, no fire.
            standDownBobPhase += dt;
            Vector3 pos = standDownPosition;
            pos.y += Mathf.Sin(standDownBobPhase * 2f) * 0.3f;
            pos.x = ClampWorldX(pos.x);
            pos.z = ClampWorldZ(pos.z);
            transform.position = pos;
        }

        private void SetupRoadLoop()
        {
            // Start at the nearest triangle corner, random direction.
            // 2026-12-02 (galaxy map, build 18): the loop is this
            // NPC's own world's loop (Vossk loop = Terran loop
            // +20,000 m X) — a Vossk NPC must loop the Vossk roads.
            Vector3 pos = transform.position;
            Vector2[] loop = RoadBuilder.LoopPointsFor(WorldData.WorldForX(pos.x));
            float best = float.MaxValue;
            loopIndex = 0;
            for (int i = 0; i < 3; i++)
            {
                Vector2 corner = loop[i];
                float dx = pos.x - corner.x;
                float dz = pos.z - corner.y;
                float d = dx * dx + dz * dz;
                if (d < best)
                {
                    best = d;
                    loopIndex = i;
                }
            }
            loopDirection = UnityEngine.Random.value < 0.5f ? 1 : -1;
        }

        /// <summary>
        /// 2026-11-30 (moon NPCs): the wander loop is a circle
        /// around the landing plain centre (SpaceEnvironment's moon
        /// layout — plain centre (8750, 350, 650)), at the radius
        /// and speed the spawner picked (the ambient traffic's
        /// layout: rovers 62–108 m at 3.5–6 m/s, haulers 66/118 m
        /// at 2.5–3 m/s). The angle starts at the spawn position so
        /// the rover never jumps on its first frame.
        /// </summary>
        private void SetupMoonLoop(float radius, float speed)
        {
            // 2026-12-02 (galaxy map, build 18): the loop centre is
            // THIS rover's moon — the Terran constant would have
            // sent a Vossk rover orbiting the Terran moon 20 km
            // away on its first frame.
            Vector3 moon = SpaceEnvironment.MoonCentreFor(WorldData.WorldForX(transform.position.x));
            moonLoopCentre = new Vector3(
                moon.x,
                SpaceEnvironment.MoonTopY,
                moon.z);
            moonLoopRadius = Mathf.Max(10f, radius);
            moonLoopSpeed = Mathf.Max(0.5f, speed);
            moonLoopDirection = UnityEngine.Random.value < 0.5f ? 1f : -1f;
            Vector3 offset = transform.position - moonLoopCentre;
            moonLoopAngle = Mathf.Atan2(offset.z, offset.x);
        }

        private void UpdateMoonLoop(float dt)
        {
            float speed = flinchTimer > 0f ? moonLoopSpeed * 0.5f : moonLoopSpeed;
            moonLoopAngle += moonLoopDirection * (speed / moonLoopRadius) * dt;
            float cos = Mathf.Cos(moonLoopAngle);
            float sin = Mathf.Sin(moonLoopAngle);
            Vector3 pos = new Vector3(
                moonLoopCentre.x + cos * moonLoopRadius,
                0f,
                moonLoopCentre.z + sin * moonLoopRadius);
            float height;
            Vector3 normal;
            SampleGround(pos.x, pos.z, out height, out normal);
            pos.y = height;
            transform.position = pos;
            // Face the direction of travel: d/dAngle = (-sin, 0, cos)
            // times the loop direction.
            Vector3 tangent = new Vector3(-sin, 0f, cos) * moonLoopDirection;
            float yaw = YawOf(tangent);
            headingDeg = yaw;
            // Pitch/roll from the sphere, like ApplyGroundFollow —
            // the loop never leaves the plain, but crater rims tilt
            // the rover, and a level hull would clip the rim.
            Quaternion targetRotation = Quaternion.LookRotation(ForwardFromHeading(), normal);
            transform.rotation = Quaternion.Slerp(
                transform.rotation, targetRotation, Mathf.Clamp01(5f * dt));
        }

        private void UpdateRoadLoop(float dt)
        {
            // 2026-12-02 (galaxy map, build 18): this NPC's own
            // world's loop (see SetupRoadLoop).
            Vector2[] loop = RoadBuilder.LoopPointsFor(WorldData.WorldForX(transform.position.x));
            Vector2 corner = loop[loopIndex];
            Vector3 waypoint = new Vector3(corner.x, 0f, corner.y);
            // Stay on the road: pull the waypoint to the centreline.
            waypoint.y = TerrainGenerator.SampleHeight(waypoint.x, waypoint.z);
            if (FlatDistance(transform.position, waypoint) <= WaypointReachDistance)
            {
                loopIndex = (loopIndex + loopDirection + 3) % 3;
                waypoint = new Vector3(
                    loop[loopIndex].x, 0f,
                    loop[loopIndex].y);
                waypoint.y = TerrainGenerator.SampleHeight(waypoint.x, waypoint.z);
            }

            Vector3 toWaypoint = waypoint - transform.position;
            toWaypoint.y = 0f;
            float speed = flinchTimer > 0f ? cruiseSpeed * 0.5f : cruiseSpeed;
            // 2026-12-04 (build #101, Jesse — NPCs still clustered):
            // the #48 separation only covered ENGAGING NPCs, so
            // neutral ground NPCs driving the same triangle to the
            // same corner piled onto one line. Steer through the
            // shared rule: the push's toward-waypoint component is
            // dropped, and a trailing NPC yields so the leader pulls
            // away and the gap opens.
            float speedFactor = 1f;
            Vector3 moveDir = toWaypoint;
            if (toWaypoint.sqrMagnitude > 0.001f)
            {
                moveDir = SeparateGroundMove(transform.position, this,
                    toWaypoint.normalized, toWaypoint.normalized, out speedFactor);
            }
            MoveInDirection(moveDir, speed * speedFactor, dt, true);
        }

        /// <summary>
        /// 2026-12-03 (build #74): road-network wander — drive one
        /// road polyline end to end. The along-road position is
        /// re-derived every frame (nearest point on the polyline),
        /// never integrated, so a shove from separation, a chase or
        /// a flinch can never drift the NPC off the road; the
        /// waypoint is the point 20 m ahead along the polyline.
        /// Open polylines reverse at the ends; the closed desert
        /// loop wraps around.
        /// </summary>
        private void SetupRoadNetwork()
        {
            // Drive the road this NPC spawned on: the polyline whose
            // centreline is nearest the spawn point, starting at the
            // spawn's distance along it, random direction. The spawn
            // is a PickRoadPoint point (on a polyline), so the
            // nearest polyline is the spawn road.
            roadPolylines = RoadBuilder.AllRoadPolylinesFor(
                WorldData.WorldForX(transform.position.x));
            Vector2 pos2 = new Vector2(transform.position.x, transform.position.z);
            float bestDistSq = float.MaxValue;
            roadPolyIndex = 0;
            roadDistance = 0f;
            for (int p = 0; p < roadPolylines.Length; p++)
            {
                Vector2[] poly = roadPolylines[p];
                float along = RoadNearestDistanceAlong(poly, pos2);
                Vector2 nearest = RoadPointAtDistance(poly, along);
                float dSq = (pos2 - nearest).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    roadPolyIndex = p;
                    roadDistance = along;
                }
            }
            roadDirection = UnityEngine.Random.value < 0.5f ? 1 : -1;
        }

        private void UpdateRoadNetwork(float dt)
        {
            if (roadPolylines == null || roadPolylines.Length == 0)
            {
                UpdateRoadLoop(dt);
                return;
            }
            Vector2[] poly = roadPolylines[roadPolyIndex];
            float totalLen = RoadPolylineLength(poly);
            if (totalLen <= 1f)
            {
                UpdateRoadLoop(dt);
                return;
            }
            bool closed = poly.Length > 1 && poly[0] == poly[poly.Length - 1];
            Vector2 pos2 = new Vector2(transform.position.x, transform.position.z);
            roadDistance = RoadNearestDistanceAlong(poly, pos2);
            float look = roadDistance + roadDirection * RoadLookaheadDistance;
            if (closed)
            {
                look = look % totalLen;
                if (look < 0f)
                {
                    look += totalLen;
                }
            }
            else
            {
                if (look >= totalLen)
                {
                    roadDirection = -1;
                    look = roadDistance - RoadLookaheadDistance;
                }
                else if (look <= 0f)
                {
                    roadDirection = 1;
                    look = roadDistance + RoadLookaheadDistance;
                }
            }
            Vector2 target2 = RoadPointAtDistance(poly, look);
            Vector3 waypoint = new Vector3(target2.x, 0f, target2.y);
            waypoint.y = TerrainGenerator.SampleHeight(waypoint.x, waypoint.z);
            Vector3 toWaypoint = waypoint - transform.position;
            toWaypoint.y = 0f;
            float speed = flinchTimer > 0f ? cruiseSpeed * 0.5f : cruiseSpeed;
            // 2026-12-04 (build #101): same wander separation as
            // UpdateRoadLoop — drive-only NPCs on the same road
            // polyline piled onto one line without it.
            float speedFactor = 1f;
            Vector3 moveDir = toWaypoint;
            if (toWaypoint.sqrMagnitude > 0.001f)
            {
                moveDir = SeparateGroundMove(transform.position, this,
                    toWaypoint.normalized, toWaypoint.normalized, out speedFactor);
            }
            MoveInDirection(moveDir, speed * speedFactor, dt, true);
        }

        /// <summary>Total length of a road polyline (2D).</summary>
        private static float RoadPolylineLength(Vector2[] poly)
        {
            float length = 0f;
            for (int i = 0; i < poly.Length - 1; i++)
            {
                length += Vector2.Distance(poly[i], poly[i + 1]);
            }
            return length;
        }

        /// <summary>Point on a road polyline at distance d along it
        /// (2D), clamped to the polyline ends.</summary>
        private static Vector2 RoadPointAtDistance(Vector2[] poly, float distance)
        {
            float total = RoadPolylineLength(poly);
            float d = Mathf.Clamp(distance, 0f, total);
            for (int i = 0; i < poly.Length - 1; i++)
            {
                float segLen = Vector2.Distance(poly[i], poly[i + 1]);
                if (d <= segLen || i == poly.Length - 2)
                {
                    float t = segLen > 0.0001f ? Mathf.Clamp01(d / segLen) : 0f;
                    return poly[i] + (poly[i + 1] - poly[i]) * t;
                }
                d -= segLen;
            }
            return poly[poly.Length - 1];
        }

        /// <summary>Distance along a road polyline of the point on
        /// it nearest to p (2D). Walks the segments and projects.</summary>
        private static float RoadNearestDistanceAlong(Vector2[] poly, Vector2 p)
        {
            float bestAlong = 0f;
            float bestDistSq = float.MaxValue;
            float walked = 0f;
            for (int i = 0; i < poly.Length - 1; i++)
            {
                Vector2 a = poly[i];
                Vector2 b = poly[i + 1];
                Vector2 ab = b - a;
                float lenSq = ab.x * ab.x + ab.y * ab.y;
                float segLen = Mathf.Sqrt(lenSq);
                float t = lenSq > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq) : 0f;
                Vector2 q = a + ab * t;
                float dSq = (p - q).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestAlong = walked + t * segLen;
                }
                walked += segLen;
            }
            return bestAlong;
        }

        /// <summary>
        /// 2026-12-03 (build #74): cross-country wander — pick a
        /// random land waypoint in this world's roam rect (the land
        /// rect inset 100 m, so a target is never on the beach or
        /// past the shore) and drive to it, then pick another. The
        /// straight drive between two land points inside the rect
        /// stays on land (the rect's south edge is the shoreline).
        /// </summary>
        private void SetupCrossCountry()
        {
            PickRoamTarget();
        }

        private void PickRoamTarget()
        {
            float ox = WorldData.WorldOffsetFor(
                WorldData.WorldForX(transform.position.x));
            for (int attempt = 0; attempt < 8; attempt++)
            {
                float x = ox + UnityEngine.Random.Range(-2900f, 2900f);
                float z = UnityEngine.Random.Range(-650f, 2950f);
                if (TerrainGenerator.SampleHeight(x, z) > OceanBuilder.WaterY)
                {
                    roamTarget = new Vector3(x, 0f, z);
                    hasRoamTarget = true;
                    return;
                }
            }
            // Fallback: the nearest road point — always land.
            float dist;
            Vector2 near = RoadBuilder.NearestRoadPoint(
                new Vector2(transform.position.x, transform.position.z), out dist);
            roamTarget = new Vector3(near.x, 0f, near.y);
            hasRoamTarget = true;
        }

        private void UpdateCrossCountry(float dt)
        {
            if (!hasRoamTarget
                || FlatDistance(transform.position, roamTarget) <= 10f)
            {
                PickRoamTarget();
            }
            Vector3 toTarget = roamTarget - transform.position;
            toTarget.y = 0f;
            float speed = flinchTimer > 0f ? cruiseSpeed * 0.5f : cruiseSpeed;
            // 2026-12-04 (build #101): same wander separation as
            // UpdateRoadLoop — cross-country NPCs driving for the
            // same roam area piled onto one line without it.
            float speedFactor = 1f;
            Vector3 moveDir = toTarget;
            if (toTarget.sqrMagnitude > 0.001f)
            {
                moveDir = SeparateGroundMove(transform.position, this,
                    toTarget.normalized, toTarget.normalized, out speedFactor);
            }
            MoveInDirection(moveDir, speed * speedFactor, dt, true);
        }

        /// <summary>
        /// 2026-12-04 (build #103, Jesse — NPCs do the stunts):
        /// the stunt course drive — a ground stunt NPC's Wander
        /// priority. It picks a real track (the Park Loop) and
        /// steers through its gates in order (gate (x,z) from
        /// StuntCourses.RaceGatePositions — cached per course
        /// pick), advancing when within StuntGateReachDistance
        /// (20 m, flat — height ignored, the NPCs can't fly
        /// through the 3D gate boxes). After the last gate it
        /// picks a (possibly different) track and starts over,
        /// so the courses are driven endlessly. Ramps and decks
        /// work through the normal ground follow (SampleGround
        /// answers the analytic surfaces in the rect); loops are
        /// entered through the same TryLoopEntry the player uses
        /// and traversed on the circle (UpdateStuntLoop); gaps are
        /// attempted when the course takes the NPC near one (a
        /// detour to the gap's ground position at speed — the NPCs
        /// do NOT score gap passes, the trigger spheres sit 57–209
        /// m up and can_trigger_on_ground is false). Separation
        /// (build #101) applies, like every other ground wander:
        /// course drivers on the same gate would pile onto one
        /// line without it.
        /// </summary>
        private void UpdateStuntCourse(float dt)
        {
            if (stuntLoopCooldown > 0f)
            {
                stuntLoopCooldown -= dt;
            }

            // Loop traversal owns the movement while it runs.
            if (stuntInLoop)
            {
                // Self-heal: if the NPC left the loop (turned
                // hostile and chased the player away mid-loop,
                // then dropped back to Wander), the stored angle
                // is stale — the circle point is far away. Drop
                // the loop and resume the course instead of
                // teleporting back onto the circle.
                bool stale = stuntLoopIndex < 0
                    || stuntLoopIndex >= StuntArea.LoopCount;
                if (!stale)
                {
                    Vector3 circlePos, circleTan;
                    StuntArea.LoopPoint(stuntLoopIndex, stuntLoopAngle,
                        out circlePos, out circleTan);
                    stale = Vector3.Distance(transform.position, circlePos) > 30f;
                }
                if (stale)
                {
                    stuntInLoop = false;
                    stuntLoopIndex = -1;
                    stuntLoopCooldown = 2f;
                }
                else
                {
                    UpdateStuntLoop(dt);
                    return;
                }
            }

            // Pick a track the first time (or after a course
            // finishes below): a random one, gates cached.
            if (stuntCourseIndex < 0 || stuntGatePositions == null)
            {
                PickStuntCourse();
            }
            // The courses may not be built yet (first frame in
            // the area) — fall back to a roam point in the rect
            // until the gate positions arrive.
            if (stuntGatePositions == null || stuntGatePositions.Length == 0)
            {
                DriveStuntRoam(dt);
                return;
            }

            Vector2 gate = stuntGatePositions[stuntGateIndex];
            Vector3 waypoint = new Vector3(gate.x, 0f, gate.y);

            // Gap attempt: when the course gate the NPC is
            // steering for sits near a gap centre, steer for the
            // gap's ground position instead, at speed — the NPC
            // tries the jump (the airtime launch in
            // ApplyGroundFollow may fire it off a crest near the
            // gap). The gate still advances when the NPC reaches
            // the gap centre.
            Vector2[] gapCentres = StuntScoring.NamedGapCentresWorld();
            for (int i = 0; i < gapCentres.Length; i++)
            {
                if (Vector2.Distance(gate, gapCentres[i]) <= StuntGapDetourDistance)
                {
                    waypoint = new Vector3(gapCentres[i].x, 0f, gapCentres[i].y);
                    break;
                }
            }

            // Loop entry: the same check the player uses (bottom
            // point, heading in, at speed) — a course driver
            // that reaches a loop entry drives the loop. Skipped
            // briefly after an exit (see EnterStuntLoop): the
            // parametric traversal ends ON the entry point, so
            // without the cooldown the NPC would loop forever.
            if (stuntLoopCooldown <= 0f)
            {
                Vector3 forward = ForwardFromHeading();
                int entry = StuntArea.TryLoopEntry(
                    transform.position, forward, currentSpeed);
                if (entry >= 0)
                {
                    EnterStuntLoop(entry);
                    return;
                }
            }

            if (FlatDistance(transform.position, waypoint) <= StuntGateReachDistance)
            {
                stuntGateIndex++;
                if (stuntGateIndex >= stuntGatePositions.Length)
                {
                    PickStuntCourse();
                }
                return;
            }

            Vector3 toWaypoint = waypoint - transform.position;
            toWaypoint.y = 0f;
            float speed = flinchTimer > 0f ? cruiseSpeed * 0.5f : cruiseSpeed;
            // 2026-12-04 (build #101): same wander separation
            // as the land wander methods.
            float speedFactor = 1f;
            Vector3 moveDir = toWaypoint;
            if (toWaypoint.sqrMagnitude > 0.001f)
            {
                moveDir = SeparateGroundMove(transform.position, this,
                    toWaypoint.normalized, toWaypoint.normalized, out speedFactor);
            }
            MoveInDirection(moveDir, speed * speedFactor, dt, true);
        }

        /// <summary>Pick a random real track and cache its gate
        /// positions (world x,z, in order). A null / empty result
        /// (courses not built yet) is kept, so the caller falls
        /// back to a roam point until the gates arrive. 2026-12-07
        /// (build #221): driving courses ONLY — the flying course
        /// ("Sky Loop", rings at 90-210 m) is not drivable, and a
        /// ground NPC given it would steer at rings it can never
        /// reach. DrivingCourseCount counts the driving courses
        /// (the first N entries of Courses).</summary>
        private void PickStuntCourse()
        {
            stuntCourseIndex = UnityEngine.Random.Range(0, StuntCourses.DrivingCourseCount);
            stuntGateIndex = 0;
            stuntGatePositions = StuntCourses.RaceGatePositions(stuntCourseIndex);
        }

        /// <summary>Fallback when the courses are not built yet:
        /// drive to a random point in the stunt rect, then pick
        /// another (same shape as UpdateCrossCountry, but the
        /// rect is the stunt area, not the land roam rect).</summary>
        private void DriveStuntRoam(float dt)
        {
            if (!hasRoamTarget
                || FlatDistance(transform.position, roamTarget) <= 10f)
            {
                roamTarget = new Vector3(
                    UnityEngine.Random.Range(
                        StuntArea.RectMinX + 50f, StuntArea.RectMaxX - 50f),
                    0f,
                    UnityEngine.Random.Range(
                        StuntArea.RectMinZ + 50f, StuntArea.RectMaxZ - 50f));
                hasRoamTarget = true;
            }
            Vector3 toTarget = roamTarget - transform.position;
            toTarget.y = 0f;
            float speed = flinchTimer > 0f ? cruiseSpeed * 0.5f : cruiseSpeed;
            float speedFactor = 1f;
            Vector3 moveDir = toTarget;
            if (toTarget.sqrMagnitude > 0.001f)
            {
                moveDir = SeparateGroundMove(transform.position, this,
                    toTarget.normalized, toTarget.normalized, out speedFactor);
            }
            MoveInDirection(moveDir, speed * speedFactor, dt, true);
        }

        /// <summary>Enter a loop traversal: angle 0 at the bottom,
        /// radius from the circle itself (two LoopPoint samples —
        /// exact in world space regardless of the loop's internal
        /// scaling), speed the NPC's current speed (at least the
        /// cruise speed, so a slow approach still climbs the
        /// tube). The traversal is parametric (UpdateStuntLoop):
        /// the position always comes from LoopPoint, so the NPC
        /// can never leave the tube.</summary>
        private void EnterStuntLoop(int loopIndex)
        {
            stuntInLoop = true;
            stuntLoopIndex = loopIndex;
            stuntLoopAngle = 0f;
            Vector3 p0, t0, p90, t90;
            StuntArea.LoopPoint(loopIndex, 0f, out p0, out t0);
            StuntArea.LoopPoint(loopIndex, 90f, out p90, out t90);
            stuntLoopRadius = Vector3.Distance(p90, p0) / Mathf.Sqrt(2f);
            if (stuntLoopRadius < 1f)
            {
                stuntLoopRadius = 1f;
            }
            // A loop entry at crawl speed would stall on the tube
            // (the angle advances by speed / radius) — take the
            // cruise speed as the floor.
            currentSpeed = Mathf.Max(currentSpeed, cruiseSpeed);
        }

        /// <summary>Drive a loop on its circle: advance the angle
        /// by speed / radius, position + tangent from LoopPoint,
        /// pitch from the tangent (inverted at the top, like the
        /// player's loop lock). Exit at 360 deg (180 for a
        /// half-loop — the track ends at the top and the vehicle
        /// launches off it), then resume the course. The exit sets
        /// a 2 s entry cooldown: the parametric traversal ends ON
        /// the entry point, so without it the NPC would re-enter
        /// on the next frame and loop forever.</summary>
        private void UpdateStuntLoop(float dt)
        {
            float speed = flinchTimer > 0f ? cruiseSpeed * 0.5f : cruiseSpeed;
            currentSpeed = Mathf.MoveTowards(currentSpeed, speed, 20f * dt);
            stuntLoopAngle += (currentSpeed / stuntLoopRadius) * Mathf.Rad2Deg * dt;
            bool half = StuntArea.LoopIsHalf(stuntLoopIndex);
            float exitAngle = half ? 180f : 360f;
            if (stuntLoopAngle >= exitAngle)
            {
                // Exit: the NPC is on the tube near the bottom
                // (full loop) or at the top (half-loop — the track
                // ends there and the vehicle launches off it).
                // The next course frame's ground follow re-snaps
                // it to the surface below; nothing to set here.
                stuntInLoop = false;
                stuntLoopIndex = -1;
                stuntLoopCooldown = 2f;
                return;
            }
            Vector3 pos, tangent;
            StuntArea.LoopPoint(stuntLoopIndex, stuntLoopAngle, out pos, out tangent);
            transform.position = pos;
            float pitch = Mathf.Atan2(tangent.y,
                Mathf.Sqrt(tangent.x * tangent.x + tangent.z * tangent.z)) * Mathf.Rad2Deg;
            float yaw = YawOf(tangent);
            headingDeg = yaw;
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        private void SetupOrbit()
        {
            // 2026-12-05 (build #149 — Void homeworld): a space
            // NPC orbits a fixed point in the Void space box at
            // its spawn altitude — there is no terrain under
            // space, so SampleHeight would answer the seabed
            // 30 km below and the orbit would sit on the wrong
            // floor. The centre keeps the spawn position (the
            // spawner already put it in the box); the radius /
            // angle / direction are the same roll as a land
            // orbit, and groundAltitude is unused in space
            // (UpdateSpaceOrbit reads orbitCentre.y directly).
            if (IsSpaceNpc)
            {
                orbitCentre = transform.position;
                orbitRadius = UnityEngine.Random.Range(60f, 100f);
                orbitAltitude = 0f;
                orbitAngle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                orbitDirection = UnityEngine.Random.value < 0.5f ? 1f : -1f;
                groundAltitude = 0f;
                hasOrbitRoamTarget = false;
                return;
            }
            orbitCentre = transform.position;
            orbitCentre.y = NpcSpawner.FlyerGroundY(orbitCentre.x, orbitCentre.z);
            orbitRadius = UnityEngine.Random.Range(60f, 100f);
            // 2026-12-05 (build #125): the orbit altitude comes
            // from the shared layered pick — the same bands the
            // spawner rolled at spawn, so the NPC never re-levels
            // to a different band when it starts orbiting.
            orbitAltitude = NpcSpawner.PickAirAltitude();
            orbitAngle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            orbitDirection = UnityEngine.Random.value < 0.5f ? 1f : -1f;
            groundAltitude = orbitAltitude;
        }

        /// <summary>
        /// 2026-12-04 (build #112): pick a random roam-rect point
        /// for the orbit centre to migrate toward. World-routed:
        /// a Vossk NPC roams the Vossk rect (+20,000 m X).
        /// Retargeting is arrival-only (see UpdateOrbit) — no
        /// timer, so the centre walks the full leg.
        /// </summary>
        private void PickOrbitRoamTarget()
        {
            float offset = WorldData.WorldOffsetFor(
                WorldData.WorldForX(transform.position.x));
            orbitRoamTarget = new Vector3(
                offset + UnityEngine.Random.Range(-RoamRectHalfX, RoamRectHalfX),
                0f,
                UnityEngine.Random.Range(RoamRectMinZ, RoamRectMaxZ));
            hasOrbitRoamTarget = true;
        }

        /// <summary>
        /// 2026-12-02 (build #46): a practice target's whole
        /// movement — it holds its hover point and yaw. Re-asserted
        /// every frame (same pattern as UpdateOrbit's position set):
        /// the disabled controller never moves the hull, but this
        /// guarantees the dummy cannot drift, fall, or be pushed.
        /// </summary>
        private void HoldPracticePosition()
        {
            transform.position = practiceHoldPosition;
            transform.rotation = Quaternion.Euler(0f, practiceHoldYaw, 0f);
        }

        private void UpdateOrbit(float dt)
        {
            // 2026-12-05 (build #149 — Void homeworld): a space
            // NPC never runs the land orbit below — its centre
            // migrates in the space box at a fixed altitude
            // (UpdateSpaceOrbit), never SampleHeight + a terrain
            // band. It never runs a stunt maneuver either (a
            // space NPC is never a stunt NPC).
            if (IsSpaceNpc)
            {
                UpdateSpaceOrbit(dt);
                return;
            }

            // 2026-12-04 (build #103, Jesse — NPCs do the stunts):
            // a stunt flyer periodically breaks out of its orbit
            // and runs an air maneuver (UpdateStuntAirManeuver
            // owns the frame while one runs — the orbit resumes
            // from wherever it ends).
            if (IsStuntNpc && UpdateStuntAirManeuver(dt))
            {
                return;
            }

            float speed = flinchTimer > 0f ? cruiseSpeed * 0.5f : cruiseSpeed;
            float angularSpeed = speed / orbitRadius;
            orbitAngle += orbitDirection * angularSpeed * dt;

            // 2026-12-04 (build #101, Jesse — NPCs still clustered):
            // the #48 separation only covered ENGAGING NPCs, so
            // neutral air NPCs orbiting the same town sat on top of
            // each other — overlapping 60–100 m circles at one
            // shared altitude, funnelled to the player's town by
            // the 300 m despawn (#91 tripled the count, so the pile
            // tripled too).
            // Drift the orbit centre away from neighbours: the drift
            // is persistent (the centre stays moved), so the circles
            // spread apart instead of re-overlapping every lap. The
            // centre is world-clamped so a drifted orbit can never
            // leave the world; altitude and radius are untouched, so
            // the NPC keeps orbiting its town the same way.
            // 2026-12-04 (build #103): the clamp is the stunt rect
            // for a stunt NPC (ClampWorldX/Z are stunt-aware).
            Vector3 push = SeparationOffset(transform.position, this);
            if (push.sqrMagnitude < 0.0001f
                && NearestNeighbourDistanceSq(transform.position, this)
                    < WanderOverlapFallbackDistance * WanderOverlapFallbackDistance)
            {
                // Exact overlap: RepulsionFrom returns zero below
                // 0.01 m, so a pair on the same point would never
                // split. Fall back to the orbit tangent, with a
                // per-NPC deterministic sign so the pair moves in
                // opposite directions along the circle.
                Vector3 fallbackTangent = new Vector3(
                    -Mathf.Sin(orbitAngle), 0f, Mathf.Cos(orbitAngle)) * orbitDirection;
                push = fallbackTangent * ((GetInstanceID() & 1) == 0 ? 1f : -1f);
            }
            if (push.sqrMagnitude > 0.0001f)
            {
                orbitCentre += push * WanderOrbitCentreDriftSpeed * dt;
                // 2026-12-04 (build #112): a roaming orbit's centre
                // clamps to the roam rect, not the ±980 desert
                // clamp — the desert clamp would drag every drifted
                // orbit back to the centre. Stunt NPCs keep the
                // stunt rect (ClampWorldX/Z are stunt-aware).
                orbitCentre.x = IsStuntNpc ? ClampWorldX(orbitCentre.x) : ClampRoamX(orbitCentre.x);
                orbitCentre.z = IsStuntNpc ? ClampWorldZ(orbitCentre.z) : ClampRoamZ(orbitCentre.z);
                orbitCentre.y = NpcSpawner.FlyerGroundY(orbitCentre.x, orbitCentre.z);
            }

            // 2026-12-04 (build #112, Jesse — air NPCs should fly
            // around the ENTIRE map): the orbit centre migrates
            // toward a random roam-rect target, so the circle
            // wanders the whole map instead of sitting over one
            // town. Retargeting is arrival-only — the centre walks
            // the full leg to its target (a timer would re-cluster
            // the population at the rect centre; see the constants
            // above). Stunt NPCs skip this — their orbit stays in
            // the stunt rect (maneuvers are their wander).
            if (!IsStuntNpc)
            {
                if (!hasOrbitRoamTarget
                    || FlatDistance(orbitCentre, orbitRoamTarget) <= OrbitRoamArriveDistance)
                {
                    PickOrbitRoamTarget();
                }
                Vector3 toRoam = orbitRoamTarget - orbitCentre;
                toRoam.y = 0f;
                if (toRoam.sqrMagnitude > 0.001f)
                {
                    orbitCentre += toRoam.normalized * OrbitRoamSpeed * dt;
                    orbitCentre.x = ClampRoamX(orbitCentre.x);
                    orbitCentre.z = ClampRoamZ(orbitCentre.z);
                    orbitCentre.y = NpcSpawner.FlyerGroundY(orbitCentre.x, orbitCentre.z);
                }
            }

            Vector3 centre = orbitCentre;
            Vector3 pos = centre + new Vector3(
                Mathf.Cos(orbitAngle) * orbitRadius, 0f,
                Mathf.Sin(orbitAngle) * orbitRadius);
            pos.y = NpcSpawner.FlyerGroundY(pos.x, pos.z) + groundAltitude;
            // 2026-12-04 (build #103): a stunt orbit's position is
            // clamped to the rect too (the centre clamp alone lets
            // the circle hang up to a radius past the edge, where
            // SampleHeight leaves the rect and returns land heights
            // routed through the Vossk offset). Land orbits keep
            // the old unclamped position.
            if (IsStuntNpc)
            {
                pos.x = ClampWorldX(pos.x);
                pos.z = ClampWorldZ(pos.z);
            }
            transform.position = pos;

            // Face along the tangent, banked into the turn.
            Vector3 tangent = new Vector3(
                -Mathf.Sin(orbitAngle), 0f, Mathf.Cos(orbitAngle)) * orbitDirection;
            float yaw = YawOf(tangent);
            headingDeg = yaw;
            float bank = 15f * orbitDirection;
            transform.rotation = Quaternion.Euler(0f, yaw, bank);
        }

        /// <summary>
        /// 2026-12-05 (build #149 — Void homeworld): the space
        /// orbit — the land UpdateOrbit with the terrain taken
        /// out. The centre drifts away from neighbours
        /// (SeparationOffset, XZ only — same as land) and
        /// migrates toward a random space-box target,
        /// retargeting ONLY on arrival (the same no-timer rule
        /// as PickOrbitRoamTarget: a timer would re-cluster
        /// the population at the box centre). The circle sits
        /// at the centre's fixed altitude — no SampleHeight,
        /// no terrain band — and the centre + position clamp
        /// to the space box (ClampWorldX/Z are space-aware),
        /// so a drifted orbit can never leave the box. The
        /// facing / bank are the land orbit's, unchanged.
        /// </summary>
        private void UpdateSpaceOrbit(float dt)
        {
            float speed = flinchTimer > 0f ? cruiseSpeed * 0.5f : cruiseSpeed;
            float angularSpeed = speed / orbitRadius;
            orbitAngle += orbitDirection * angularSpeed * dt;

            Vector3 push = SeparationOffset(transform.position, this);
            if (push.sqrMagnitude < 0.0001f
                && NearestNeighbourDistanceSq(transform.position, this)
                    < WanderOverlapFallbackDistance * WanderOverlapFallbackDistance)
            {
                Vector3 fallbackTangent = new Vector3(
                    -Mathf.Sin(orbitAngle), 0f, Mathf.Cos(orbitAngle)) * orbitDirection;
                push = fallbackTangent * ((GetInstanceID() & 1) == 0 ? 1f : -1f);
            }
            if (push.sqrMagnitude > 0.0001f)
            {
                orbitCentre += push * WanderOrbitCentreDriftSpeed * dt;
                orbitCentre.x = ClampWorldX(orbitCentre.x);
                orbitCentre.z = ClampWorldZ(orbitCentre.z);
                orbitCentre.y = Mathf.Clamp(orbitCentre.y, SpaceRoamMinY, SpaceRoamMaxY);
            }

            if (!hasOrbitRoamTarget
                || FlatDistance(orbitCentre, orbitRoamTarget) <= OrbitRoamArriveDistance)
            {
                PickSpaceRoamTarget();
            }
            Vector3 toRoam = orbitRoamTarget - orbitCentre;
            toRoam.y = 0f;
            if (toRoam.sqrMagnitude > 0.001f)
            {
                orbitCentre += toRoam.normalized * OrbitRoamSpeed * dt;
                orbitCentre.x = ClampWorldX(orbitCentre.x);
                orbitCentre.z = ClampWorldZ(orbitCentre.z);
            }
            // The roam target carries its own altitude; walk the
            // centre's altitude toward it so the orbit slowly
            // changes height instead of sitting on one shelf.
            orbitCentre.y = Mathf.MoveTowards(orbitCentre.y, orbitRoamTarget.y,
                OrbitRoamSpeed * 0.25f * dt);
            orbitCentre.y = Mathf.Clamp(orbitCentre.y, SpaceRoamMinY, SpaceRoamMaxY);

            Vector3 centre = orbitCentre;
            Vector3 pos = centre + new Vector3(
                Mathf.Cos(orbitAngle) * orbitRadius, 0f,
                Mathf.Sin(orbitAngle) * orbitRadius);
            pos.y = centre.y;
            pos.x = ClampWorldX(pos.x);
            pos.z = ClampWorldZ(pos.z);
            transform.position = pos;

            Vector3 spaceTangent = new Vector3(
                -Mathf.Sin(orbitAngle), 0f, Mathf.Cos(orbitAngle)) * orbitDirection;
            float spaceYaw = YawOf(spaceTangent);
            headingDeg = spaceYaw;
            float spaceBank = 15f * orbitDirection;
            transform.rotation = Quaternion.Euler(0f, spaceYaw, spaceBank);
        }

        /// <summary>
        /// 2026-12-05 (build #149 — Void homeworld): pick a
        /// random roam target inside this world's space box for
        /// a space orbit centre to migrate toward. Retargeting is
        /// arrival-only (see UpdateSpaceOrbit) — no timer, so
        /// the centre walks the full leg. The altitude is a
        /// fresh roll in the 200–300 m band each time, so the
        /// orbit slowly changes height across legs.
        /// 2026-12-08 (build #255): the centre X was the Void
        /// station X hardcoded — same 20 km drag as
        /// ClampWorldX. Now the NPC's own world (WorldForX of
        /// its position).
        /// 2026-12-08 (build #256): the centre Z is the NPC's
        /// own world's station Z (550), not 0 — the old ±800
        /// around 0 stuck out of the post-#251 box (z -450..1550).
        /// 2026-12-08 (build #260 — seven new home worlds):
        /// the roam target is world-routed through
        /// WorldData.WorldForX / JumpGateSystem.
        /// StationPositionFor, so the seven new worlds need no
        /// per-world branch here — a space NPC in Octopod ..
        /// Old Ones roams its own world's station box exactly
        /// like the older worlds (the #260 enum / world-data
        /// work supplies the offsets and station positions).
        /// 2026-12-08 (build #266 — Water World, offset
        /// +300,000): same — Water needs no branch here
        /// either. A Water space NPC (WorldForX midpoint
        /// 290000, Kaamo / Water) roams its own world's
        /// station box exactly like the older worlds (the #266
        /// enum / world-data work supplies the offset and
        /// station position).
        /// </summary>
        private void PickSpaceRoamTarget()
        {
            WorldId world = WorldData.WorldForX(transform.position.x);
            float centreX = JumpGateSystem.StationPositionFor(world).x;
            float centreZ = JumpGateSystem.StationPositionFor(world).z;
            // v658 (Jesse): Void space NPCs spawn closer to
            // the station (NpcSpawner.PickSpacePoint +-300 m)
            // and roam there too, so they stay in the
            // station's neighbourhood instead of drifting
            // back out to +-800 m. The hard ClampWorldX/Z
            // movement box stays +-800 m, so a hostile Void
            // ship can still chase the player away from the
            // station in combat.
            // v661: Void Boss hostile Void NPCs roam close
            // to its station too (spawn box in NpcSpawner).
            float halfX = (world == WorldId.Void
                || world == WorldId.VoidBoss)
                ? 300f : SpaceRoamHalfX;
            float halfZ = (world == WorldId.Void
                || world == WorldId.VoidBoss)
                ? 300f : SpaceRoamHalfZ;
            orbitRoamTarget = new Vector3(
                centreX + UnityEngine.Random.Range(-halfX, halfX),
                UnityEngine.Random.Range(SpaceRoamMinY, SpaceRoamMaxY),
                centreZ + UnityEngine.Random.Range(-halfZ, halfZ));
            hasOrbitRoamTarget = true;
        }

        // The 16 fly-only maneuver kinds (VehicleController's AIR
        // ROLL A / B radials) a stunt flyer picks from.
        private static readonly SpecialManeuver[] StuntAirKinds = new SpecialManeuver[]
        {
            SpecialManeuver.Barrel, SpecialManeuver.Aileron,
            SpecialManeuver.Ruade, SpecialManeuver.Corkscrew,
            SpecialManeuver.SnapRoll, SpecialManeuver.KnifeEdge,
            SpecialManeuver.Spin, SpecialManeuver.Lomcevak,
            SpecialManeuver.Loop, SpecialManeuver.CubanEight,
            SpecialManeuver.Hammerhead, SpecialManeuver.Immelmann,
            SpecialManeuver.SplitS, SpecialManeuver.FallingLeaf,
            SpecialManeuver.Tailslide, SpecialManeuver.UTurn,
        };

        /// <summary>
        /// 2026-12-04 (build #103, Jesse — NPCs do the stunts):
        /// a stunt flyer's air-maneuver state, inside UpdateOrbit.
        /// Between maneuvers the NPC orbits (the countdown runs
        /// 6–18 s); a maneuver flies straight ahead at cruise
        /// speed while rolling / pitching through the
        /// VehicleController profile for the kind (durations from
        /// VehicleController.ManeuverDuration, so the NPC's rolls
        /// and loops run exactly as long as the player's). Returns
        /// true while a maneuver is running (the caller skips the
        /// orbit advance for the frame). On ending, the orbit
        /// resumes from the new position: the angle is recomputed
        /// and the radius re-fit to the distance from the centre,
        /// so the circle passes through the NPC instead of
        /// snapping it back onto the old one.
        /// </summary>
        private bool UpdateStuntAirManeuver(float dt)
        {
            if (!stuntManeuverActive)
            {
                stuntManeuverTimer -= dt;
                if (stuntManeuverTimer > 0f)
                {
                    return false;
                }
                stuntManeuverKind = StuntAirKinds[
                    UnityEngine.Random.Range(0, StuntAirKinds.Length)];
                stuntManeuverDuration = VehicleController.ManeuverDuration(stuntManeuverKind);
                if (stuntManeuverDuration <= 0f)
                {
                    stuntManeuverDuration = 1f;
                }
                stuntManeuverElapsed = 0f;
                stuntManeuverStartHeading = headingDeg;
                stuntManeuverActive = true;
            }

            stuntManeuverElapsed += dt;
            float p = Mathf.Clamp01(stuntManeuverElapsed / stuntManeuverDuration);
            float roll, pitch, headingOffset;
            StuntManeuverAttitude(stuntManeuverKind, p, stuntManeuverElapsed,
                out roll, out pitch, out headingOffset);
            float yaw = stuntManeuverStartHeading + headingOffset;
            headingDeg = yaw;

            // Fly straight ahead at cruise speed, at the orbit
            // altitude (the attitude is the maneuver — the NPC
            // does not climb / descend with it). Clamped to the
            // rect so a maneuver can never carry the NPC out of
            // the area.
            float speed = flinchTimer > 0f ? cruiseSpeed * 0.5f : cruiseSpeed;
            Vector3 pos = transform.position;
            pos += ForwardFromHeading() * speed * dt;
            pos.x = ClampWorldX(pos.x);
            pos.z = ClampWorldZ(pos.z);
            pos.y = NpcSpawner.FlyerGroundY(pos.x, pos.z) + groundAltitude;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(pitch, yaw, roll);

            if (stuntManeuverElapsed >= stuntManeuverDuration)
            {
                // Immelmann / Split S end reversed (the player's
                // EndManeuver flips the heading there — the
                // pre-completion attitude is level-reversed-upright,
                // so the flip is seamless).
                if (stuntManeuverKind == SpecialManeuver.Immelmann
                    || stuntManeuverKind == SpecialManeuver.SplitS)
                {
                    headingDeg = Mathf.Repeat(headingDeg + 180f, 360f);
                }
                stuntManeuverActive = false;
                stuntManeuverTimer = UnityEngine.Random.Range(
                    StuntManeuverMinDelay, StuntManeuverMaxDelay);
                // Re-fit the orbit to the new position (see the
                // header): the circle passes through the NPC, so
                // the next orbit frame is continuous, not a snap.
                Vector3 offset = transform.position - orbitCentre;
                orbitAngle = Mathf.Atan2(offset.z, offset.x);
                orbitRadius = Mathf.Clamp(
                    Mathf.Sqrt(offset.x * offset.x + offset.z * offset.z),
                    40f, 150f);
            }
            return true;
        }

        /// <summary>
        /// The roll / pitch / heading profile for one air maneuver
        /// kind, mirroring VehicleController.AdvanceManeuver's air
        /// cases (p = progress 0..1, t = elapsed seconds). The NPC
        /// flies straight ahead, so the speed overrides in the
        /// player's Hammerhead / Tailslide are not reproduced —
        /// the attitude is the visible part.
        /// </summary>
        private static void StuntManeuverAttitude(SpecialManeuver kind,
            float p, float t, out float roll, out float pitch, out float headingOffset)
        {
            roll = 0f;
            pitch = 0f;
            headingOffset = 0f;
            switch (kind)
            {
                case SpecialManeuver.Barrel:
                case SpecialManeuver.Aileron:
                case SpecialManeuver.SnapRoll:
                    roll = -360f * p;
                    break;
                case SpecialManeuver.Ruade:
                    roll = -360f * p;
                    headingOffset = 45f * p;
                    break;
                case SpecialManeuver.Corkscrew:
                    roll = -360f * p;
                    pitch = 25f * Mathf.Sin(2f * Mathf.PI * p);
                    headingOffset = 19.9f * (1f - Mathf.Cos(2f * Mathf.PI * p));
                    break;
                case SpecialManeuver.KnifeEdge:
                    if (p < 1f / 6f)
                    {
                        roll = -90f * (p / (1f / 6f));
                    }
                    else if (p < 5f / 6f)
                    {
                        roll = -90f;
                    }
                    else
                    {
                        roll = -90f * (1f - (p - 5f / 6f) / (1f / 6f));
                    }
                    break;
                case SpecialManeuver.Spin:
                    roll = -720f * p;
                    headingOffset = 360f * p;
                    pitch = -25f;
                    break;
                case SpecialManeuver.Lomcevak:
                    pitch = -360f * p;
                    roll = -45f * Mathf.Sin(2f * Mathf.PI * p);
                    break;
                case SpecialManeuver.Loop:
                    pitch = 360f * p;
                    break;
                case SpecialManeuver.CubanEight:
                    if (p < 5f / 12f)
                    {
                        pitch = 225f * (p / (5f / 12f));
                        roll = 0f;
                    }
                    else if (p < 7f / 12f)
                    {
                        pitch = 225f;
                        roll = -180f * ((p - 5f / 12f) / (2f / 12f));
                    }
                    else
                    {
                        float q = (p - 7f / 12f) / (5f / 12f);
                        pitch = 225f * (1f - q);
                        roll = -180f * (1f + q);
                    }
                    break;
                case SpecialManeuver.Hammerhead:
                    if (t < 1.5f)
                    {
                        pitch = 85f * (t / 1.5f);
                    }
                    else if (t < 2.5f)
                    {
                        pitch = 85f;
                        headingOffset = 180f * (t - 1.5f);
                    }
                    else
                    {
                        pitch = 85f - 170f * (t - 2.5f);
                        headingOffset = 180f;
                    }
                    break;
                case SpecialManeuver.Immelmann:
                    if (p < 2f / 3f)
                    {
                        pitch = 180f * (p / (2f / 3f));
                        roll = 0f;
                    }
                    else
                    {
                        pitch = 180f;
                        roll = -180f * ((p - 2f / 3f) / (1f / 3f));
                    }
                    break;
                case SpecialManeuver.SplitS:
                    if (p < 1f / 3f)
                    {
                        roll = -180f * (p / (1f / 3f));
                        pitch = 0f;
                    }
                    else
                    {
                        roll = -180f;
                        pitch = -180f * ((p - 1f / 3f) / (2f / 3f));
                    }
                    break;
                case SpecialManeuver.FallingLeaf:
                    headingOffset = 20f * Mathf.Sin(4f * Mathf.PI * p);
                    roll = 15f * Mathf.Sin(4f * Mathf.PI * p);
                    pitch = -5f;
                    break;
                case SpecialManeuver.Tailslide:
                    if (t < 1f)
                    {
                        pitch = 85f * t;
                    }
                    else if (t < 2f)
                    {
                        pitch = 85f;
                    }
                    else
                    {
                        pitch = 85f * (1f - (t - 2f));
                    }
                    break;
                case SpecialManeuver.UTurn:
                    headingOffset = 180f * p;
                    roll = -45f * Mathf.Sin(Mathf.PI * p);
                    break;
                default:
                    break;
            }
        }

        private void SetupWater()
        {
            waterHomeCentre = transform.position;
            waterHomeCentre.y = 0f;
            waterOrbitRadius = UnityEngine.Random.Range(60f, 100f);
            waterOrbitAngle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            waterOrbitDirection = UnityEngine.Random.value < 0.5f ? 1f : -1f;
            waterDiveY = transform.position.y;
            waterDiveTargetY = waterDiveY;
            waterDiveSpeed = UnityEngine.Random.Range(0.8f, 2.0f);
            waterHoldTimer = UnityEngine.Random.Range(2f, 6f);
            waterVerticalRate = 0f;
        }

        /// <summary>
        /// 2026-12-03 (build #79): a new dive target at least 20%
        /// of the band away from the current depth, up to 3 tries
        /// (same rule as build #75's AmbientCreatures.PickDiveTarget,
        /// same clamps: WaterY - 2 m at the surface, seabed + 3 m).
        /// </summary>
        private float PickWaterDiveTarget(float currentY)
        {
            float bandSpan = WaterDiveTopY - WaterDiveBottomY;
            float minDelta = bandSpan * 0.2f;
            float seabed = WaterSeabedY(transform.position.x, transform.position.z) + 3f;
            float top = OceanBuilder.WaterY - 2f;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                float candidate = UnityEngine.Random.Range(WaterDiveBottomY, WaterDiveTopY);
                if (Mathf.Abs(candidate - currentY) >= minDelta)
                {
                    return Mathf.Clamp(candidate, seabed, top);
                }
            }
            return Mathf.Clamp(currentY, seabed, top);
        }

        /// <summary>
        /// 2026-12-03 (build #79): the water wander loop — dive/ascend
        /// through the band while orbiting the home centre, mirroring
        /// build #75's creature cycle (swim to the target depth, hold
        /// 2-6 s, pick a new target). Pitch follows the vertical rate
        /// (nose-down diving, nose-up ascending, clamped ±25°), same
        /// as #75. Depth is clamped every frame to WaterY - 2 m and
        /// seabed + 3 m.
        /// </summary>
        private void UpdateWaterWander(float dt)
        {
            float speed = flinchTimer > 0f ? cruiseSpeed * 0.5f : cruiseSpeed;
            float angularSpeed = speed / waterOrbitRadius;
            waterOrbitAngle += waterOrbitDirection * angularSpeed * dt;

            float prevY = waterDiveY;
            if (Mathf.Abs(waterDiveY - waterDiveTargetY) < 0.05f)
            {
                // At the target depth: hold, then pick a new one.
                waterHoldTimer -= dt;
                if (waterHoldTimer <= 0f)
                {
                    waterDiveTargetY = PickWaterDiveTarget(waterDiveY);
                    waterHoldTimer = UnityEngine.Random.Range(2f, 6f);
                }
            }
            else
            {
                waterDiveY = Mathf.MoveTowards(waterDiveY, waterDiveTargetY,
                    waterDiveSpeed * dt);
            }
            waterVerticalRate = dt > 0f ? (waterDiveY - prevY) / dt : 0f;

            Vector3 pos = waterHomeCentre + new Vector3(
                Mathf.Cos(waterOrbitAngle) * waterOrbitRadius, 0f,
                Mathf.Sin(waterOrbitAngle) * waterOrbitRadius);
            float seabed = WaterSeabedY(pos.x, pos.z) + 3f;
            float top = OceanBuilder.WaterY - 2f;
            waterDiveY = Mathf.Clamp(waterDiveY, seabed, top);
            pos.y = waterDiveY;
            transform.position = pos;

            // Face along the tangent; pitch follows the dive rate.
            Vector3 waterTangent = new Vector3(
                -Mathf.Sin(waterOrbitAngle), 0f, Mathf.Cos(waterOrbitAngle)) * waterOrbitDirection;
            float waterYaw = YawOf(waterTangent);
            headingDeg = waterYaw;
            float pitch = Mathf.Clamp(
                -Mathf.Atan2(waterVerticalRate, Mathf.Max(speed, 0.1f)) * Mathf.Rad2Deg,
                -25f, 25f);
            transform.rotation = Quaternion.Euler(pitch, waterYaw, 0f);
        }

        /// <summary>2026-12-11 (build #337): the seabed under a
        /// water NPC / wingman. Water World is the flat -30,000 m
        /// floor (OceanBuilder.SeabedDepth) — SampleHeight answers
        /// phantom Terran-mirror hills inside its land rect, which
        /// would clamp a deep wingman up toward the surface (the
        /// same special case VehicleController.DiveFloorY already
        /// makes for the player). Everywhere else the sampled
        /// terrain, as before.</summary>
        private static float WaterSeabedY(float x, float z)
        {
            return WorldData.WorldForX(x) == WorldId.Water
                ? OceanBuilder.SeabedDepth
                : TerrainGenerator.SampleHeight(x, z);
        }

        /// <summary>
        /// 2026-12-03 (build #79): water steering toward an arbitrary
        /// 3D point — the mirror of MoveAirToPoint, but the x/z clamp
        /// is the ocean rect of this NPC's world (not the ±980 m land
        /// rect AirThrustTowards uses), and y lerps toward the
        /// target's depth (no +6 m air rule). Depth is clamped to
        /// WaterY - 2 m and seabed + 3 m. Thrust is always along the
        /// hull axis, same as the flyers (WaterThrustTowards).
        /// </summary>
        private void MoveWaterToPoint(Vector3 target, float targetSpeed, float dt)
        {
            Vector3 toTarget = target - transform.position;
            Vector3 flat = new Vector3(toTarget.x, 0f, toTarget.z);
            if (flat.sqrMagnitude > 0.01f)
            {
                WaterThrustTowards(flat, targetSpeed, dt);
            }

            Vector3 pos = transform.position;
            pos.y = Mathf.Lerp(pos.y, target.y, Mathf.Clamp01(2f * dt));
            float seabed = WaterSeabedY(pos.x, pos.z) + 3f;
            pos.y = Mathf.Clamp(pos.y, seabed, OceanBuilder.WaterY - 2f);
            transform.position = pos;

            Quaternion targetRotation = Quaternion.Euler(0f, headingDeg, 0f);
            transform.rotation = Quaternion.Slerp(
                transform.rotation, targetRotation, Mathf.Clamp01(5f * dt));
        }

        /// <summary>
        /// 2026-12-03 (build #79): water thrust — the same rule as
        /// AirThrustTowards (yaw toward the heading at the turn rate,
        /// reverse past 100 deg off, forward inside 80 deg, speed
        /// ramp 20 m/s^2 toward targetSpeed, thrust along the hull
        /// axis, never sideways), but clamped to the ocean rect of
        /// this NPC's world instead of the land rect.
        /// </summary>
        private void WaterThrustTowards(Vector3 flatDirection, float targetSpeed, float dt)
        {
            Vector3 direction = flatDirection.normalized;
            float desiredYaw = YawOf(direction);
            TurnHeadingTowards(desiredYaw, dt);
            float angle = Mathf.DeltaAngle(headingDeg, desiredYaw);
            if (angle > 100f || angle < -100f)
            {
                airReverse = true;
            }
            else if (angle > -80f && angle < 80f)
            {
                airReverse = false;
            }
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, 20f * dt);
            Vector3 thrust = ForwardFromHeading() * (airReverse ? -1f : 1f);
            Vector3 position = transform.position;
            position += thrust * currentSpeed * dt;
            WorldId world = WorldData.WorldForX(position.x);
            position.x = Mathf.Clamp(position.x, OceanBuilder.OceanWestLimitFor(world),
                OceanBuilder.OceanEastLimitFor(world));
            position.z = Mathf.Clamp(position.z, OceanBuilder.OceanSouthLimit,
                OceanBuilder.OceanNorthLimit);
            transform.position = position;
        }

        /// <summary>
        /// 2026-12-03 (build #79): the water attack — a 3D standoff
        /// hold around the diving player (3-40 m band, same
        /// DesiredMin/DesiredMax as the ground strafe), firing the
        /// shared UpdateFiring bursts when within 20 m in 3D with
        /// line of sight and the player inside the 30 deg fire cone.
        /// No attack passes (subs don't fly them) and no ground
        /// strafe (there is no ground down here). Exits to Chase
        /// past 22 m or after 1 s without line of sight, and back
        /// to Wander the moment the player stops diving — a surfaced
        /// player is out of the sub's world.
        /// </summary>
        private void UpdateAttackWater(float dt, float playerDistance)
        {
            if (playerTransform == null)
            {
                CurrentState = NpcState.Wander;
                return;
            }
            // Enemy pursuit (Jesse 2026-12-25): no diving gate --
            // a water hostile keeps after a surfaced / flying /
            // landed player too (depth stays clamped under the
            // surface by MoveWaterToPoint, so it hunts along the
            // shore/surface toward him instead of giving up).

            bool hasSight = HasLineOfSight();
            if (hasSight)
            {
                loseSightTimer = 0f;
            }
            else
            {
                loseSightTimer += dt;
            }

            if (playerDistance > AttackExitRange || loseSightTimer > 1f)
            {
                CurrentState = NpcState.Chase;
                return;
            }

            Vector3 toPlayer = playerTransform.position - transform.position;
            float targetYaw = YawOf(toPlayer);
            TurnHeadingTowards(targetYaw, dt);

            if (playerDistance > DesiredMaxRange)
            {
                MoveWaterToPoint(playerTransform.position, chaseSpeed, dt);
            }
            else if (playerDistance < DesiredMinRange)
            {
                Vector3 away = transform.position - playerTransform.position;
                away.y = 0f;
                Vector3 backOff = transform.position + away.normalized * 15f;
                backOff.y = playerTransform.position.y;
                MoveWaterToPoint(backOff, chaseSpeed * 0.5f, dt);
            }
            else
            {
                // Hold the standoff: track the player's depth and
                // face them, but do not close.
                Vector3 pos = transform.position;
                pos.y = Mathf.Lerp(pos.y, playerTransform.position.y, Mathf.Clamp01(2f * dt));
                float seabed = WaterSeabedY(pos.x, pos.z) + 3f;
                pos.y = Mathf.Clamp(pos.y, seabed, OceanBuilder.WaterY - 2f);
                transform.position = pos;
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.Euler(0f, headingDeg, 0f), Mathf.Clamp01(5f * dt));
            }

            float facingAngle = Mathf.Abs(Mathf.DeltaAngle(headingDeg, targetYaw));
            bool canFire = hasSight && playerDistance <= WeaponRange
                && facingAngle <= PassFireConeDeg;
            UpdateFiring(dt, canFire);
        }

        private void UpdateChase(float dt, float playerDistance)
        {
            if (playerTransform == null)
            {
                CurrentState = NpcState.Wander;
                return;
            }

            // 2026-12-01 (Jesse): stealth cloak — a cloaked player
            // cannot be chased: drop back to the wander loop and
            // resume normal behaviour. wasHostile is kept, so a
            // provoked NPC re-engages from Wander when the cloak
            // ends and the player is still in range (see the Wander
            // case in Update). No standing change.
            if (playerController != null && playerController.IsCloaked)
            {
                CurrentState = NpcState.Wander;
                return;
            }

            // 2026-12-03 (build #79): a water NPC only hunts a
            // DIVING player. On land, flying, or on the surface
            // the player is out of the sub's world — it drops
            // back to the dive/ascend wander loop instead of
            // chasing a target it can never reach.
            // Enemy pursuit (Jesse 2026-12-25): the old water
            // gate (only hunt a DIVING player) is gone -- a water
            // hostile chases the player on land, in the sky, in
            // space or at sea, swimming to the closest water
            // toward him (ocean/depth clamps still apply).

            // 2026-12-05 (build #149 — Void homeworld): a space
            // NPC only hunts a player who is IN SPACE — the
            // water rule, mirrored. A player on the ground is
            // 8 km away in X and 200 m below the box; the space
            // clamps would pin the NPC at the box edge while it
            // chased a target it can never reach, so it drops
            // back to the space orbit instead. (IsInSpace is
            // the flag JumpGateSystem sets on gate teleport and
            // clears when the player grounds in a ground rect;
            // a space NPC only ever exists while CurrentWorld
            // is Void or Vossk, so "in space" here means Void
            // or Vossk space — build #255.)
            // Enemy pursuit (Jesse 2026-12-25): the old space
            // gate (only hunt a player IN SPACE) is gone -- a
            // space hostile keeps after the player wherever he
            // goes; the space-box clamp holds it at the box edge
            // nearest him while he is planetside, still in Chase,
            // so it is coming for him the moment he is back in
            // reach instead of wandering off.

            // Build #527 (v519, Jesse): Vex never waits to close
            // to 20 m — he lines up a fly-by pass from wherever
            // he is and keeps them coming constantly.
            // Build #528 (v520, Jesse): Black Hole alien
            // fighters do the same — very hostile from the
            // moment they emerge from the hole / destroyers,
            // hundreds of metres out, not trailing in.
            if ((playerDistance <= AttackRange && HasLineOfSight())
                || ((IsVex || IsBlackHoleAlien) && IsFlyer))
            {
                CurrentState = NpcState.Attack;
                burstTimer = 0f;
                shotTimer = 0f;
                // Flyers line up a GoF2 attack pass instead of closing
                // in to hover above the player (see UpdateAttackAir).
                // Ground NPCs keep the shared strafe side (+1) and the
                // shared flip timing on purpose (2026-12-02, build
                // #48): desynced flips would make the group cross
                // head-on through the same ring. Spreading comes from
                // separation + yield (SeparateGroundMove), not from
                // desync.
                if (IsFlyer || !IsWater)
                {
                    // Build #449 (Jesse): ground hostiles line up
                    // a drive-by pass too; water keeps its
                    // standoff (UpdateAttackWater).
                    BeginPass();
                }
                return;
            }

            Vector3 toPlayer = playerTransform.position - transform.position;
            if (IsFlyer)
            {
                // 2026-12-02 (build #48): chase through a separated
                // aim point — same altitude rule as MoveAirTowards
                // (player height + 6 m), floored at terrain + 6 m so
                // a flyer chasing a grounded player stays visibly
                // airborne instead of skimming the dirt. MoveAirToPoint
                // steers the same way, so MoveAirTowards is deleted.
                Vector3 chaseAim = playerTransform.position;
                chaseAim.y = Mathf.Max(chaseAim.y + 6f,
                    NpcSpawner.FlyerGroundY(chaseAim.x, chaseAim.z) + 6f);
                MoveAirToPoint(SeparatedAimPoint(chaseAim), ChaseSpeedNow, dt);
            }
            else if (IsWater)
            {
                // 2026-12-03 (build #79): water chase is fully
                // 3D — the sub steers through the water column
                // straight at the player's position (no +6 m air
                // rule, no ground separation — water NPCs are
                // excluded from the separation snapshot).
                MoveWaterToPoint(playerTransform.position, chaseSpeed, dt);
            }
            else
            {
                toPlayer.y = 0f;
                // 2026-12-02 (build #48): separation + yield — a
                // ground NPC steers around other NPCs/raiders
                // instead of converging on the player's exact
                // position with the rest of the pack.
                float speedFactor;
                if (playerDistance < DesiredMinRange)
                {
                    Vector3 dir = SeparateGroundMove(transform.position, this,
                        -toPlayer.normalized, toPlayer.normalized, out speedFactor);
                    MoveInDirection(dir, chaseSpeed * 0.5f * speedFactor, dt, true);
                }
                else
                {
                    Vector3 dir = SeparateGroundMove(transform.position, this,
                        toPlayer.normalized, toPlayer.normalized, out speedFactor);
                    MoveInDirection(dir, chaseSpeed * speedFactor, dt, true);
                }
            }
        }

        private void UpdateAttack(float dt, float playerDistance)
        {
            if (playerTransform == null)
            {
                CurrentState = NpcState.Wander;
                return;
            }

            // 2026-12-01 (Jesse): stealth cloak — a cloaked player
            // cannot be attacked: drop back to the wander loop (same
            // as the Chase gate above; wasHostile is kept, so a
            // provoked NPC re-engages from Wander when the cloak
            // ends and the player is still in range). No standing
            // change.
            if (playerController != null && playerController.IsCloaked)
            {
                CurrentState = NpcState.Wander;
                return;
            }

            // 2026-12-05 (build #149 — Void homeworld): a space
            // NPC only attacks a player who is IN SPACE — the
            // Chase gate above, repeated here so a pass that is
            // already running ends the frame the player leaves
            // space instead of firing across the ground/space
            // gap. passActive is cleared with the state change
            // so the half-run pass cannot resume from a stale
            // line when the player comes back.
            // Enemy pursuit (Jesse 2026-12-25): no space gate in
            // Attack either (see UpdateChase) -- the pass/chase
            // continues toward the player in any environment;
            // firing still needs the 20 m range + line of sight.

            // 2026-11-30 (Jesse): flying hostiles make GoF2 attack
            // passes instead of parking above the player. Ground
            // NPCs keep the strafe attack below.
            if (IsFlyer)
            {
                UpdateAttackAir(dt, playerDistance);
                return;
            }

            // 2026-12-03 (build #79): water hostiles hold a 3D
            // standoff around the diving player and fire — no
            // attack passes (subs don't fly them) and no ground
            // strafe (there is no ground down here).
            if (IsWater)
            {
                UpdateAttackWater(dt, playerDistance);
                return;
            }

            bool hasSight = HasLineOfSight();
            if (hasSight)
            {
                loseSightTimer = 0f;
            }
            else
            {
                loseSightTimer += dt;
            }

            // Hostile NPCs never give up and never flee: they stay
            // hostile until destroyed (the spawner despawns one only
            // after it has been far away for a long time).
            // Build #449: a committed drive-by pass is not
            // aborted by the 22 m exit (the run goes past the
            // user); the exit only applies before a pass lines up.
            if (!passActive
                && (playerDistance > AttackExitRange || loseSightTimer > 1f))
            {
                CurrentState = NpcState.Chase;
                return;
            }

            // Build #449 (Jesse): drive-by passes past/around
            // the user instead of the old strafe ring.
            UpdateAttackGroundPass(dt, playerDistance, hasSight);
        }

        /// <summary>
        /// Build #449 (Jesse): hostile ground drive-by passes.
        /// Approach on an offset lane, fire through the pass
        /// (20 m / cone rules unchanged), break past the user,
        /// drive around to a reposition point at a new bearing,
        /// and line up the next pass from the other side. The
        /// run is committed like the air pass — no 22 m exit
        /// mid-pass; cloak / player-gone / far despawn end it.
        /// </summary>
        private void UpdateAttackGroundPass(float dt, float playerDistance,
            bool hasSight)
        {
            if (!passActive)
            {
                if (playerDistance > AttackExitRange || loseSightTimer > 1f)
                {
                    CurrentState = NpcState.Chase;
                    return;
                }
                BeginPass();
            }

            Vector3 playerPos = playerTransform.position;
            Vector3 flatToPlayer = new Vector3(
                playerPos.x - transform.position.x, 0f,
                playerPos.z - transform.position.z);
            float flatDist = flatToPlayer.magnitude;

            Vector3 aim;
            switch (passPhase)
            {
                case PassPhase.Break:
                    aim = GroundBreakAimPoint();
                    if (flatDist > GroundPassBreakDistance * 0.8f
                        || FlatDistance(transform.position, aim) < 18f)
                    {
                        PickGroundRepositionPoint();
                        passPhase = PassPhase.Reposition;
                        aim = repositionPoint;
                    }
                    break;
                case PassPhase.Reposition:
                    aim = repositionPoint;
                    if (FlatDistance(transform.position, aim)
                        < GroundRepositionReach)
                    {
                        BeginPass();
                        aim = GroundPassAimPoint();
                    }
                    break;
                default:
                    aim = GroundPassAimPoint();
                    if (passPhase == PassPhase.Approach
                        && flatDist <= 70f)
                    {
                        passPhase = PassPhase.Pass;
                    }
                    if (passPhase == PassPhase.Pass && flatDist > 0.01f)
                    {
                        float along = Vector3.Dot(
                            new Vector3(transform.position.x - playerPos.x, 0f,
                                transform.position.z - playerPos.z),
                            passDirection);
                        if (along > GroundPassBreakAlong)
                        {
                            passPhase = PassPhase.Break;
                            aim = GroundBreakAimPoint();
                        }
                    }
                    break;
            }

            Vector3 toAim = aim - transform.position;
            toAim.y = 0f;
            if (toAim.sqrMagnitude > 0.01f)
            {
                float speedFactor;
                Vector3 moveDir = SeparateGroundMove(transform.position, this,
                    toAim.normalized, flatDist > 0.01f
                        ? flatToPlayer / flatDist : toAim.normalized,
                    out speedFactor);
                MoveInDirection(moveDir, ChaseSpeedNow * speedFactor, dt, true);
            }

            bool canFire = false;
            if ((passPhase == PassPhase.Approach || passPhase == PassPhase.Pass)
                && hasSight && playerDistance <= WeaponRange
                && flatDist > 0.01f)
            {
                float angle = Vector3.Angle(ForwardFromHeading(),
                    flatToPlayer / flatDist);
                canFire = angle <= PassFireConeNow;
            }
            UpdateFiring(dt, canFire);
        }

        private Vector3 GroundPassAimPoint()
        {
            Vector3 playerPos = playerTransform.position;
            Vector3 aim = playerPos + passPerp * passLateral
                + passDirection * GroundPassOvershoot;
            aim.y = playerPos.y;
            if (!IsMoonNpc)
            {
                aim.x = ClampWorldX(aim.x);
                aim.z = ClampWorldZ(aim.z);
            }
            return aim;
        }

        private Vector3 GroundBreakAimPoint()
        {
            Vector3 playerPos = playerTransform.position;
            Vector3 aim = playerPos + passDirection * GroundPassBreakDistance;
            aim.y = playerPos.y;
            if (!IsMoonNpc)
            {
                aim.x = ClampWorldX(aim.x);
                aim.z = ClampWorldZ(aim.z);
            }
            return aim;
        }

        /// <summary>Build #449: reposition AROUND the user —
        /// 115-240 degrees from the current bearing, so the next
        /// drive-by lines up from a different side.</summary>
        private void PickGroundRepositionPoint()
        {
            Vector3 playerPos = playerTransform.position;
            float bearing = Mathf.Atan2(
                transform.position.x - playerPos.x,
                transform.position.z - playerPos.z);
            float swing = UnityEngine.Random.Range(2.0f, 4.2f)
                * (lastPassSide >= 0f ? 1f : -1f);
            bearing += swing;
            float distance = UnityEngine.Random.Range(
                GroundRepositionMin, GroundRepositionMax);
            Vector3 point = playerPos + new Vector3(
                Mathf.Sin(bearing), 0f, Mathf.Cos(bearing)) * distance;
            if (!IsMoonNpc)
            {
                point.x = ClampWorldX(point.x);
                point.z = ClampWorldZ(point.z);
            }
            point.y = playerPos.y;
            repositionPoint = point;
        }

        /// <summary>
        /// 2026-11-30 (Jesse): GoF2-style attack passes for FLYING
        /// hostiles. The old behaviour held the flyer at player + 6 m
        /// strafing slowly inside the 3–40 m band — effectively
        /// parked directly above the player while shooting. Now the
        /// flyer runs a pass line that crosses near the player
        /// (15–30 m lateral offset, near the player's height), fires
        /// on the way in, breaks away past them, circles out to a
        /// 150–250 m loiter point, and lines up the next run. It is
        /// always moving and never hovers overhead.
        /// </summary>
        private void UpdateAttackAir(float dt, float playerDistance)
        {
            if (playerTransform == null)
            {
                CurrentState = NpcState.Wander;
                passActive = false;
                return;
            }

            bool hasSight = HasLineOfSight();
            if (hasSight)
            {
                loseSightTimer = 0f;
            }
            else
            {
                loseSightTimer += dt;
            }

            // 2026-12-02 (build #48, Jesse): the old exit below
            // aborted every pass — it fired past 22 m, but the pass
            // line runs 120 m past the player and the break 180 m,
            // so Break and Reposition were unreachable and the flyer
            // yo-yoed in a ~20 m bubble at player height (the cluster
            // in Jesse's screenshot/video). While a pass is active
            // the run is committed: no 22 m exit, no lost-sight exit
            // — the pass cycles until the outer gates end it (cloak,
            // player gone, death, or the spawner's far despawn past
            // 300 m). Hostile NPCs never give up and never flee. The
            // exit still applies on the first frame, before any pass
            // is lined up (distance is <= 20 m there by the Chase
            // gate, so only a stale lost-sight timer can fire it).
            if (!passActive)
            {
                if (playerDistance > AttackExitRange || loseSightTimer > 1f)
                {
                    CurrentState = NpcState.Chase;
                    return;
                }
                BeginPass();
            }

            Vector3 playerPos = playerTransform.position;
            Vector3 flatToPlayer = new Vector3(
                playerPos.x - transform.position.x, 0f,
                playerPos.z - transform.position.z);
            float flatDist = flatToPlayer.magnitude;

            // Build #527 (v519, Jesse): Vex holds his tight pass
            // lane — no separation push off it from his Wingmen.
            System.Func<Vector3, Vector3> aim = IsVex
                ? (System.Func<Vector3, Vector3>)(p => p)
                : SeparatedAimPoint;
            switch (passPhase)
            {
                case PassPhase.Approach:
                    MoveAirToPoint(aim(PassAimPoint()), ChaseSpeedNow, dt);
                    // Inside 120 m the run is committed: it is a pass.
                    if (flatDist <= PassCommitDistance)
                    {
                        passPhase = PassPhase.Pass;
                    }
                    break;
                case PassPhase.Pass:
                    MoveAirToPoint(aim(PassAimPoint()), ChaseSpeedNow, dt);
                    // 40 m past the player along the line: break away.
                    if (flatDist > 0.01f)
                    {
                        float along = Vector3.Dot(
                            new Vector3(transform.position.x - playerPos.x, 0f,
                                transform.position.z - playerPos.z),
                            passDirection);
                        if (along > PassBreakAlongDistance)
                        {
                            passPhase = PassPhase.Break;
                        }
                    }
                    break;
                case PassPhase.Break:
                    // Keep running along the same line, then come around.
                    MoveAirToPoint(aim(BreakAimPoint()), ChaseSpeedNow, dt);
                    if (flatDist > PassBreakNow * 0.8f
                        || FlatDistance(transform.position, BreakAimPoint()) < 30f)
                    {
                        PickRepositionPoint();
                        passPhase = PassPhase.Reposition;
                    }
                    break;
                case PassPhase.Reposition:
                    // HostileAggression416: reposition at full
                    // top speed (was Void-only).
                    MoveAirToPoint(aim(repositionPoint),
                        ChaseSpeedNow, dt);
                    if (FlatDistance(transform.position, repositionPoint) < RepositionReachDistance)
                    {
                        BeginPass();
                    }
                    break;
            }

            // Fire only while running in on the pass line and roughly
            // pointed at the player — never while breaking away or
            // repositioning for the next run. Burst timing and damage
            // are unchanged (UpdateFiring).
            bool canFire = false;
            // Build #527 (v519, Jesse): Vex fires through the
            // whole fly-by, break included, while the player is
            // still inside his wide cone and weapon range.
            // Build #528 (v520, Jesse): Black Hole alien
            // fighters fire through the break too.
            if ((passPhase == PassPhase.Approach || passPhase == PassPhase.Pass
                    || ((IsVex || IsBlackHoleAlien)
                        && passPhase == PassPhase.Break)) && hasSight
                && playerDistance <= WeaponRange && flatDist > 0.01f)
            {
                Vector3 toPlayerDir = flatToPlayer / flatDist;
                float angle = Vector3.Angle(ForwardFromHeading(), toPlayerDir);
                canFire = angle <= PassFireConeNow;
            }
            UpdateFiring(dt, canFire);
        }

        /// <summary>
        /// Picks a fresh pass line: a fixed direction (toward the
        /// player at setup) and a fixed lateral offset (15–30 m to
        /// one side), so the run crosses near the player but never
        /// through their exact position. The aim point slides with
        /// the player each frame (PassAimPoint) so a moving player is
        /// still tracked while the offset is preserved.
        /// </summary>
        private void BeginPass()
        {
            passActive = false;
            if (playerTransform == null)
            {
                return;
            }

            Vector3 playerPos = playerTransform.position;
            Vector3 toPlayerFlat = new Vector3(
                playerPos.x - transform.position.x, 0f,
                playerPos.z - transform.position.z);
            if (toPlayerFlat.sqrMagnitude < 0.01f)
            {
                toPlayerFlat = ForwardFromHeading();
            }
            toPlayerFlat.Normalize();

            passDirection = toPlayerFlat;
            passPerp = new Vector3(toPlayerFlat.z, 0f, -toPlayerFlat.x);
            // Build #449 (Jesse): strategic passes — alternate
            // the side every run (ground drive-by and air fly-by
            // alike); ground lanes sit closer (drive-by range).
            float side = lastPassSide == 0f
                ? (UnityEngine.Random.value < 0.5f ? 1f : -1f)
                : -lastPassSide;
            lastPassSide = side;
            passLateral = (IsFlyer
                ? UnityEngine.Random.Range(PassLateralMinNow, PassLateralMaxNow)
                : UnityEngine.Random.Range(GroundPassLateralMin, GroundPassLateralMax))
                * side;
            passPhase = PassPhase.Approach;
            passActive = true;
        }

        /// <summary>
        /// Current aim point of the pass line: the player's position
        /// shifted laterally by the fixed offset, then extended ~120 m
        /// past them along the fixed pass direction. Altitude stays
        /// near the player's height (a strafing run, not a hover
        /// above) and never below terrain + 6 m at the crossing.
        /// </summary>
        private Vector3 PassAimPoint()
        {
            Vector3 playerPos = playerTransform.position;
            Vector3 nearPoint = playerPos + passPerp * passLateral;
            Vector3 aim = nearPoint + passDirection * PassOvershootNow;
            aim.y = Mathf.Max(playerPos.y + 3f,
                NpcSpawner.FlyerGroundY(nearPoint.x, nearPoint.z) + 6f);
            aim.x = ClampWorldX(aim.x);
            aim.z = ClampWorldZ(aim.z);
            return aim;
        }

        /// <summary>Break-away point: ~180 m past the player along the pass line.</summary>
        private Vector3 BreakAimPoint()
        {
            Vector3 playerPos = playerTransform.position;
            Vector3 aim = playerPos + passDirection * PassBreakNow;
            aim.y = Mathf.Max(playerPos.y + 3f,
                NpcSpawner.FlyerGroundY(aim.x, aim.z) + 6f);
            aim.x = ClampWorldX(aim.x);
            aim.z = ClampWorldZ(aim.z);
            return aim;
        }

        /// <summary>
        /// Loiter point for the next run: 150–250 m from the player at
        /// a random bearing, 10–25 m above their height. Far enough
        /// out to line up a fresh pass, close enough to stay inside
        /// the 300 m despawn range — and the NPC keeps moving through
        /// it into the next run, so it never hovers overhead.
        /// </summary>
        private void PickRepositionPoint()
        {
            Vector3 playerPos = playerTransform.position;
            // Build #449 (Jesse): strategic fly-by — reposition
            // AROUND the user, 115-240 degrees from the current
            // bearing, so the next pass approaches from a
            // different side instead of repeating the same lane.
            float bearing = Mathf.Atan2(
                transform.position.x - playerPos.x,
                transform.position.z - playerPos.z)
                + UnityEngine.Random.Range(2.0f, 4.2f)
                * (lastPassSide >= 0f ? 1f : -1f);
            float distance = UnityEngine.Random.Range(RepositionMinNow, RepositionMaxNow);
            Vector3 point = playerPos + new Vector3(
                Mathf.Sin(bearing), 0f, Mathf.Cos(bearing)) * distance;
            point.x = ClampWorldX(point.x);
            point.z = ClampWorldZ(point.z);
            point.y = Mathf.Max(playerPos.y + UnityEngine.Random.Range(10f, 25f),
                NpcSpawner.FlyerGroundY(point.x, point.z) + 8f);
            repositionPoint = point;
        }

        // Separation (2026-12-02, build #48, Jesse): the snapshot
        // both populations share. Refreshed at most once per frame
        // (Time.frameCount) so 40 NPCs asking every frame still
        // cost one list build, not one per NPC — GetAllLiveNpcs /
        // GetLiveRaiders each return a fresh list.
        private static readonly List<NpcAI> s_sepNpcs = new List<NpcAI>();
        private static readonly List<RaiderAI> s_sepRaiders = new List<RaiderAI>();
        private static int s_sepFrame = -1;

        private static void RefreshSeparationSnapshot()
        {
            if (s_sepFrame == Time.frameCount)
            {
                return;
            }
            s_sepFrame = Time.frameCount;
            s_sepNpcs.Clear();
            s_sepNpcs.AddRange(NpcSpawner.GetAllLiveNpcs());
            s_sepRaiders.Clear();
            RaiderSpawner raiderSpawner = RaiderSpawner.Instance;
            if (raiderSpawner != null)
            {
                s_sepRaiders.AddRange(raiderSpawner.GetLiveRaiders());
            }
        }

        /// <summary>
        /// 2026-12-02 (build #48, Jesse): the separation push for one
        /// engaging NPC — a flat (XZ) vector, unit-clamped, pointing
        /// away from every other live NPC / raider within
        /// SeparationRadius. Linear falloff (full push on top of each
        /// other, zero at the radius), summed over neighbours. The
        /// player is never a source (NPCs are supposed to approach
        /// the player); moon rovers and practice targets are never
        /// sources either (rovers drive fixed loops, dummies hold
        /// position — neither can be pushed, and pushing attackers
        /// away from a dummy would clear the range for no reason).
        /// NPCs in the other world are 20,000 m away, so the
        /// distance check excludes them for free.
        /// </summary>
        private static Vector3 ComputeSeparation(Vector3 pos, MonoBehaviour self)
        {
            RefreshSeparationSnapshot();
            Vector3 push = Vector3.zero;
            for (int i = 0; i < s_sepNpcs.Count; i++)
            {
                NpcAI npc = s_sepNpcs[i];
                if (npc == null || (MonoBehaviour)npc == self
                    || npc.CurrentState == NpcState.Dead
                    || npc.IsMoonNpc || npc.IsPracticeTarget || npc.IsWater
                    || npc.IsStationaryBlackHoleDestroyer)
                {
                    // 2026-12-03 (build #79): water NPCs never
                    // repel ground/air NPCs — the repulsion is
                    // flat (XZ), so a sub 200 m below a road NPC
                    // would otherwise shove it sideways.
                    continue;
                }
                push += RepulsionFrom(pos, npc.transform.position);
            }
            for (int i = 0; i < s_sepRaiders.Count; i++)
            {
                RaiderAI raider = s_sepRaiders[i];
                if (raider == null || (MonoBehaviour)raider == self
                    || raider.CurrentState == RaiderState.Dead)
                {
                    continue;
                }
                push += RepulsionFrom(pos, raider.transform.position);
            }
            if (push.sqrMagnitude > 1f)
            {
                push.Normalize();
            }
            return push;
        }

        private static Vector3 RepulsionFrom(Vector3 pos, Vector3 otherPos)
        {
            Vector3 away = new Vector3(pos.x - otherPos.x, 0f, pos.z - otherPos.z);
            float dist = away.magnitude;
            if (dist >= SeparationRadius || dist < 0.01f)
            {
                return Vector3.zero;
            }
            return away / dist * (1f - dist / SeparationRadius);
        }

        /// <summary>
        /// 2026-12-04 (build #101): squared flat distance to the
        /// nearest live NPC / raider that can repel this one — the
        /// same exclusions as ComputeSeparation (self, Dead, moon,
        /// practice target, water). Returns float.MaxValue when
        /// there is no such neighbour. Used only to tell an exact
        /// overlap (no push) apart from empty air, so the orbit
        /// fallback above fires only when a neighbour is really
        /// on top of this NPC.
        /// </summary>
        private static float NearestNeighbourDistanceSq(Vector3 pos, MonoBehaviour self)
        {
            RefreshSeparationSnapshot();
            float best = float.MaxValue;
            for (int i = 0; i < s_sepNpcs.Count; i++)
            {
                NpcAI npc = s_sepNpcs[i];
                if (npc == null || (MonoBehaviour)npc == self
                    || npc.CurrentState == NpcState.Dead
                    || npc.IsMoonNpc || npc.IsPracticeTarget || npc.IsWater
                    || npc.IsStationaryBlackHoleDestroyer)
                {
                    continue;
                }
                Vector3 d = new Vector3(
                    pos.x - npc.transform.position.x, 0f,
                    pos.z - npc.transform.position.z);
                if (d.sqrMagnitude < best)
                {
                    best = d.sqrMagnitude;
                }
            }
            for (int i = 0; i < s_sepRaiders.Count; i++)
            {
                RaiderAI raider = s_sepRaiders[i];
                if (raider == null || (MonoBehaviour)raider == self
                    || raider.CurrentState == RaiderState.Dead)
                {
                    continue;
                }
                Vector3 d = new Vector3(
                    pos.x - raider.transform.position.x, 0f,
                    pos.z - raider.transform.position.z);
                if (d.sqrMagnitude < best)
                {
                    best = d.sqrMagnitude;
                }
            }
            return best;
        }

        /// <summary>Separation push for an NpcAI (flat, unit-clamped).</summary>
        public static Vector3 SeparationOffset(Vector3 pos, NpcAI self)
        {
            return ComputeSeparation(pos, self);
        }

        /// <summary>Separation push for a RaiderAI (flat, unit-clamped).</summary>
        public static Vector3 SeparationOffset(Vector3 pos, RaiderAI self)
        {
            return ComputeSeparation(pos, self);
        }

        /// <summary>
        /// 2026-12-02 (build #48): one ground-steering rule, shared
        /// by NpcAI and RaiderAI (Chase / Attack / Defend / Patrol).
        /// Takes a base move direction and the direction toward the
        /// steered-at target, and returns the direction with the
        /// separation push applied, plus a speed factor (out).
        /// Two parts, and both matter:
        /// (a) the push's toward-target component is dropped, so a
        /// neighbour can never shove an NPC into its target (the
        /// player, a hostile, a waypoint);
        /// (b) when the push opposes travel the NPC yields — the
        /// speed factor drops toward 0.25 at full opposition.
        /// Direction alone cannot spread a nose-to-tail pair:
        /// MoveInDirection normalises and moves at fixed speed, so
        /// a trailing NPC would otherwise keep ramming the leader's
        /// tail at full speed forever. With the yield the leader
        /// pulls away and the gap opens.
        /// </summary>
        public static Vector3 SeparateGroundMove(Vector3 pos, MonoBehaviour self,
            Vector3 baseDir, Vector3 towardTarget, out float speedFactor)
        {
            Vector3 separation = ComputeSeparation(pos, self);
            separation -= towardTarget * Mathf.Max(0f, Vector3.Dot(separation, towardTarget));
            float against = baseDir.sqrMagnitude > 0.001f
                ? -Vector3.Dot(baseDir.normalized, separation) : 0f;
            speedFactor = 1f - 0.75f * Mathf.Clamp01(against);
            Vector3 steer = baseDir + separation;
            // Build #453: tangential maneuver-around steering.
            // Radial separation cannot turn a head-on meeting
            // into a pass; steering to the side can. Right-hand
            // rule head-on, so two NPCs meeting both veer to
            // their own right and pass each other.
            if (baseDir.sqrMagnitude > 0.001f)
            {
                Vector3 travel = baseDir.normalized;
                float obstacleYield = 1f;
                Vector3 playerPos;
                float playerKeepOut;
                if (PlayerObstacle(out playerPos, out playerKeepOut))
                {
                    AddObstacleSteer(pos, travel, playerPos,
                        playerKeepOut, ref steer, ref obstacleYield);
                }
                RefreshSeparationSnapshot();
                for (int i = 0; i < s_sepNpcs.Count; i++)
                {
                    NpcAI other = s_sepNpcs[i];
                    if (other == null || (MonoBehaviour)other == self
                        || other.CurrentState == NpcState.Dead
                        || other.IsFlyer || other.IsWater
                        || other.IsMoonNpc)
                    {
                        continue;
                    }
                    AddObstacleSteer(pos, travel,
                        other.transform.position, ObstacleNpcKeepOut,
                        ref steer, ref obstacleYield);
                }
                for (int i = 0; i < s_sepRaiders.Count; i++)
                {
                    RaiderAI other = s_sepRaiders[i];
                    if (other == null || (MonoBehaviour)other == self
                        || other.CurrentState == RaiderState.Dead)
                    {
                        continue;
                    }
                    AddObstacleSteer(pos, travel,
                        other.transform.position, ObstacleNpcKeepOut,
                        ref steer, ref obstacleYield);
                }
                // Garages / hangars / stations / town buildings:
                // probe the shell ahead and steer along its
                // tangent, the same shape as the player's
                // building avoidance.
                Vector3 structureNormal;
                float structureDist;
                if (ProbeStructure(pos, travel, ObstacleLookahead,
                        self != null ? self.transform : null,
                        out structureNormal, out structureDist))
                {
                    Vector3 tangent = new Vector3(
                        structureNormal.z, 0f, -structureNormal.x);
                    if (Vector3.Dot(tangent, travel) < 0f)
                    {
                        tangent = -tangent;
                    }
                    float urgency = 1f - structureDist
                        / ObstacleLookahead;
                    steer += tangent * (0.35f + 1.65f * urgency);
                    obstacleYield = Mathf.Min(obstacleYield,
                        1f - 0.55f * urgency);
                }
                speedFactor = Mathf.Min(speedFactor, obstacleYield);
            }
            return steer;
        }

        /// <summary>Build #453: the player as a ground obstacle
        /// — position plus a keep-out radius from the hull
        /// (capped, so a huge ship parked on the ground does
        /// not wall off the whole town; Jewel's call).</summary>
        private static bool PlayerObstacle(out Vector3 pos,
            out float keepOut)
        {
            pos = Vector3.zero;
            keepOut = 0f;
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null)
            {
                return false;
            }
            pos = gm.PlayerVehicle.transform.position;
            keepOut = Mathf.Clamp(gm.PlayerVehicle.HullRadius,
                3f, 18f) + ObstaclePlayerPad;
            return true;
        }

        /// <summary>Build #453: one obstacle's tangential
        /// steer. Only obstacles ahead whose keep-out circle
        /// the travel line would clip steer the NPC, away
        /// from the side the obstacle sits on (right-hand
        /// rule dead ahead), stronger as it closes; very
        /// close obstacles also push radially out, and a
        /// dead-ahead obstacle yields speed so the pass
        /// happens instead of a ram.</summary>
        private static void AddObstacleSteer(Vector3 pos,
            Vector3 travel, Vector3 obstaclePos, float keepOut,
            ref Vector3 steer, ref float yieldFactor)
        {
            Vector3 to = new Vector3(obstaclePos.x - pos.x, 0f,
                obstaclePos.z - pos.z);
            if (Mathf.Abs(obstaclePos.y - pos.y) > 14f)
            {
                return;
            }
            float dist = to.magnitude;
            float lookahead = keepOut + ObstacleLookahead;
            if (dist < 0.01f || dist > lookahead)
            {
                return;
            }
            float ahead = Vector3.Dot(travel, to / dist);
            if (ahead < 0.15f && dist > keepOut + 4f)
            {
                return;
            }
            Vector3 right = new Vector3(travel.z, 0f, -travel.x);
            float lateral = Vector3.Dot(right, to);
            if (Mathf.Abs(lateral) > keepOut + 4f
                && dist > keepOut + 4f)
            {
                return;
            }
            float urgency = Mathf.Clamp01(
                1f - (dist - keepOut) / ObstacleLookahead);
            float side = lateral > 1f ? -1f
                : lateral < -1f ? 1f : 1f;
            steer += right * side
                * (0.3f + 1.7f * urgency * urgency);
            if (dist < keepOut + 6f)
            {
                steer -= to / dist
                    * (1f - Mathf.Max(dist - keepOut, 0f) / 6f)
                    * 1.2f;
            }
            if (Mathf.Abs(lateral) < keepOut
                && ahead > 0.7f)
            {
                yieldFactor = Mathf.Min(yieldFactor,
                    1f - 0.6f * urgency);
            }
        }

        // Build #453: shared probe buffers (sequential use).
        private static readonly RaycastHit[] s_obstacleHits =
            new RaycastHit[32];
        private static readonly Collider[] s_obstacleOverlaps =
            new Collider[32];

        /// <summary>Build #453: is this collider part of a
        /// garage / hangar / station / town building shell?
        /// Ancestor names carry it: hangar exteriors live
        /// under a "&lt;town&gt;_Garage" root with a HangarModel
        /// child (Arch / Shell / DoorFrame parts, or a staged
        /// station mesh), sky/faction stations under their
        /// station roots; town buildings use the same name
        /// list as the player's building avoidance.</summary>
        private static bool IsStructureCollider(Collider col,
            Transform selfRoot)
        {
            if (col == null || col.isTrigger
                || col is TerrainCollider)
            {
                return false;
            }
            Transform t = col.transform;
            if (selfRoot != null && t.IsChildOf(selfRoot))
            {
                return false;
            }
            for (int depth = 0; t != null && depth < 6; depth++)
            {
                string name = t.gameObject.name;
                if (name.EndsWith("_Garage")
                    || name.StartsWith("HangarModel")
                    || name.StartsWith("SkyStation")
                    || name.StartsWith("FactionStation")
                    || name.StartsWith("VosskStationBase")
                    || name.StartsWith("MarsOutpostCollider")
                    || name.StartsWith("CityGlassBlue")
                    || name.StartsWith("CityApartmentGlass")
                    || name.StartsWith("CityOfficeGlass")
                    || name.StartsWith("CityPolyTower")
                    || name.StartsWith("CityTerranSkyscraper")
                    || name.StartsWith("CityTerranSmallBuilding")
                    || name.StartsWith("CityTerranInfillCollider"))
                {
                    return true;
                }
                t = t.parent;
            }
            return false;
        }

        /// <summary>Build #453: nearest structure shell ahead
        /// within lookahead (sphere probe, hull width), or
        /// false when clear. Shells already overlapping the
        /// NPC are skipped, so an NPC spawned inside a
        /// footprint can always drive out.</summary>
        private static bool ProbeStructure(Vector3 pos,
            Vector3 dir, float lookahead, Transform selfRoot,
            out Vector3 normal, out float distance)
        {
            normal = Vector3.zero;
            distance = -1f;
            Vector3 origin = pos + Vector3.up * 1f;
            int overlapCount = Physics.OverlapSphereNonAlloc(
                origin, ObstacleStructureRadius,
                s_obstacleOverlaps);
            int count = Physics.SphereCastNonAlloc(origin,
                ObstacleStructureRadius, dir, s_obstacleHits,
                lookahead);
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = s_obstacleHits[i];
                if (!IsStructureCollider(hit.collider, selfRoot))
                {
                    continue;
                }
                bool alreadyInside = false;
                for (int j = 0; j < overlapCount; j++)
                {
                    if (s_obstacleOverlaps[j] == hit.collider)
                    {
                        alreadyInside = true;
                        break;
                    }
                }
                if (alreadyInside)
                {
                    continue;
                }
                if (distance < 0f || hit.distance < distance)
                {
                    distance = hit.distance;
                    normal = hit.normal;
                    normal.y = 0f;
                    if (normal.sqrMagnitude > 0.001f)
                    {
                        normal.Normalize();
                    }
                    else
                    {
                        normal = -dir;
                    }
                }
            }
            return distance >= 0f;
        }

        /// <summary>Build #453: hard no-through backstop for
        /// one ground step, shared by NpcAI and RaiderAI
        /// MoveInDirection (the choke point every ground
        /// move runs through). A step crossing the player's
        /// or another ground vehicle's keep-out circle, or a
        /// garage/hangar/station/building shell, slides
        /// around it instead of passing through. Already
        /// inside an obstacle (spawn overlap): exit and
        /// tangential motion stay free, only driving deeper
        /// is blocked.</summary>
        public static Vector3 GuardGroundStep(MonoBehaviour self,
            Vector3 from, Vector3 to)
        {
            Vector3 result = to;
            // v653: every ground NPC move scanned every other
            // NPC (O(n^2) per frame at 200 NPCs). Cheap XZ
            // reject: a keep-out circle farther than
            // keepOut + step length from `from` cannot touch
            // this step, so skip its resolve entirely.
            float stepLen = Vector3.Distance(from, to);
            float rejectSq = (ObstacleNpcKeepOut + stepLen + 1f)
                * (ObstacleNpcKeepOut + stepLen + 1f);
            for (int iter = 0; iter < 3; iter++)
            {
                Vector3 before = result;
                Vector3 playerPos;
                float playerKeepOut;
                if (PlayerObstacle(out playerPos, out playerKeepOut)
                    && Mathf.Abs(playerPos.y - from.y) <= 14f)
                {
                    result = ResolveObstacleCircle(from, result,
                        playerPos, playerKeepOut);
                }
                RefreshSeparationSnapshot();
                for (int i = 0; i < s_sepNpcs.Count; i++)
                {
                    NpcAI other = s_sepNpcs[i];
                    if (other == null
                        || (MonoBehaviour)other == self
                        || other.CurrentState == NpcState.Dead
                        || other.IsFlyer || other.IsWater
                        || other.IsMoonNpc
                        || Mathf.Abs(other.transform.position.y
                            - from.y) > 14f)
                    {
                        continue;
                    }
                    float odx = other.transform.position.x - from.x;
                    float odz = other.transform.position.z - from.z;
                    if (odx * odx + odz * odz > rejectSq)
                    {
                        continue;
                    }
                    result = ResolveObstacleCircle(from, result,
                        other.transform.position,
                        ObstacleNpcKeepOut);
                }
                for (int i = 0; i < s_sepRaiders.Count; i++)
                {
                    RaiderAI other = s_sepRaiders[i];
                    if (other == null
                        || (MonoBehaviour)other == self
                        || other.CurrentState == RaiderState.Dead
                        || Mathf.Abs(other.transform.position.y
                            - from.y) > 14f)
                    {
                        continue;
                    }
                    float odx = other.transform.position.x - from.x;
                    float odz = other.transform.position.z - from.z;
                    if (odx * odx + odz * odz > rejectSq)
                    {
                        continue;
                    }
                    result = ResolveObstacleCircle(from, result,
                        other.transform.position,
                        ObstacleNpcKeepOut);
                }
                result = GuardStructureStep(self, from, result);
                if ((result - before).sqrMagnitude < 0.000001f)
                {
                    break;
                }
            }
            return result;
        }

        private static Vector3 ResolveObstacleCircle(
            Vector3 from, Vector3 to, Vector3 centre,
            float keepOut)
        {
            Vector3 f = new Vector3(from.x - centre.x, 0f,
                from.z - centre.z);
            Vector3 t = new Vector3(to.x - centre.x, 0f,
                to.z - centre.z);
            float fromDist = f.magnitude;
            float toDist = t.magnitude;
            if (fromDist < keepOut)
            {
                // Already inside: never drive deeper.
                if (toDist >= fromDist)
                {
                    return to;
                }
                Vector3 dirIn = toDist > 0.01f
                    ? t / toDist
                    : (fromDist > 0.01f ? f / fromDist
                        : new Vector3(1f, 0f, 0f));
                return new Vector3(centre.x + dirIn.x * fromDist,
                    to.y, centre.z + dirIn.z * fromDist);
            }
            Vector3 seg = t - f;
            float segSq = seg.sqrMagnitude;
            float param = segSq > 0.000001f
                ? Mathf.Clamp01(-Vector3.Dot(f, seg) / segSq)
                : 0f;
            Vector3 closest = f + seg * param;
            if (closest.magnitude >= keepOut)
            {
                return to;
            }
            if (toDist < keepOut)
            {
                Vector3 dirOut = toDist > 0.01f
                        && Vector3.Dot(f, t) > 0f
                    ? t / toDist
                    : (closest.magnitude > 0.01f
                        ? closest.normalized : f / fromDist);
                return new Vector3(
                    centre.x + dirOut.x * keepOut, to.y,
                    centre.z + dirOut.z * keepOut);
            }
            // Corner cut / tunnel: stop at the circle skin.
            Vector3 dirSkin = closest.magnitude > 0.01f
                ? closest.normalized : f / fromDist;
            return new Vector3(centre.x + dirSkin.x * keepOut,
                to.y, centre.z + dirSkin.z * keepOut);
        }

        private static Vector3 GuardStructureStep(
            MonoBehaviour self, Vector3 from, Vector3 to)
        {
            Transform selfRoot = self != null
                ? self.transform : null;
            Vector3 start = from + Vector3.up * 1f;
            int overlapCount = Physics.OverlapSphereNonAlloc(
                start, ObstacleStructureRadius,
                s_obstacleOverlaps);
            Vector3 current = start;
            Vector3 remaining = (to + Vector3.up * 1f) - start;
            remaining.y = 0f;
            for (int iter = 0; iter < 4; iter++)
            {
                float dist = remaining.magnitude;
                if (dist < 0.0001f)
                {
                    break;
                }
                Vector3 dir = remaining / dist;
                int count = Physics.SphereCastNonAlloc(current,
                    ObstacleStructureRadius, dir, s_obstacleHits,
                    dist);
                float bestDist = -1f;
                Vector3 bestNormal = Vector3.zero;
                for (int i = 0; i < count; i++)
                {
                    RaycastHit hit = s_obstacleHits[i];
                    if (!IsStructureCollider(hit.collider,
                            selfRoot))
                    {
                        continue;
                    }
                    bool alreadyInside = false;
                    for (int j = 0; j < overlapCount; j++)
                    {
                        if (s_obstacleOverlaps[j] == hit.collider)
                        {
                            alreadyInside = true;
                            break;
                        }
                    }
                    if (alreadyInside)
                    {
                        continue;
                    }
                    if (bestDist < 0f || hit.distance < bestDist)
                    {
                        bestDist = hit.distance;
                        bestNormal = hit.normal;
                    }
                }
                if (bestDist < 0f)
                {
                    current += remaining;
                    remaining = Vector3.zero;
                    break;
                }
                float advance = Mathf.Max(bestDist - 0.05f, 0f);
                current += dir * advance;
                Vector3 leftover = remaining - dir * advance;
                Vector3 flatNormal = new Vector3(
                    bestNormal.x, 0f, bestNormal.z);
                if (flatNormal.sqrMagnitude > 0.001f)
                {
                    flatNormal.Normalize();
                    float intoWall = Vector3.Dot(leftover,
                        flatNormal);
                    if (intoWall < 0f)
                    {
                        leftover -= flatNormal * intoWall;
                    }
                }
                remaining = leftover;
            }
            return new Vector3(current.x, to.y, current.z);
        }

        /// <summary>
        /// 2026-12-02 (build #48): an air aim point shifted sideways
        /// by the separation push, so two attackers never fly the
        /// same pass line. No shift when no neighbour is within
        /// SeparationRadius; full SeparationAirOffset when on top of
        /// each other. The shift is flat (altitude untouched) and
        /// re-clamped to the world.
        /// </summary>
        private Vector3 SeparatedAimPoint(Vector3 aim)
        {
            Vector3 push = SeparationOffset(transform.position, this);
            if (push.sqrMagnitude < 0.0001f)
            {
                return aim;
            }
            aim += push * SeparationAirOffset;
            aim.x = ClampWorldX(aim.x);
            aim.z = ClampWorldZ(aim.z);
            return aim;
        }

        /// <summary>
        /// Flyer steering toward an arbitrary 3D point: yaw toward it
        /// at the turn rate, hold the point's altitude, level hull.
        /// Thrust is always along the hull axis (AirThrustTowards)
        /// — never sideways.
        /// </summary>
        private void MoveAirToPoint(Vector3 target, float targetSpeed, float dt)
        {
            Vector3 toTarget = target - transform.position;
            Vector3 flat = new Vector3(toTarget.x, 0f, toTarget.z);
            if (flat.sqrMagnitude > 0.01f)
            {
                AirThrustTowards(flat, targetSpeed, dt);
            }

            Vector3 pos = transform.position;
            pos.y = Mathf.Lerp(pos.y, target.y, Mathf.Clamp01(2f * dt));
            transform.position = pos;

            Quaternion targetRotation = Quaternion.Euler(0f, headingDeg, 0f);
            transform.rotation = Quaternion.Slerp(
                transform.rotation, targetRotation, Mathf.Clamp01(5f * dt));
        }

        /// <summary>
        /// 2026-12-02 (Jesse): NPC flyers NEVER fly sideways. Thrust is
        /// always along the hull's forward axis: yaw toward the desired
        /// heading at the NPC's turn rate, then fly forward along the
        /// heading — or backward when the target is behind — until the
        /// turn brings it ahead. A direction change is a U-turn, never
        /// a slide. Hysteresis (reverse past 100 deg off, forward
        /// inside 80 deg) keeps the thrust direction from chattering
        /// at the boundary; between 80 and 100 deg the previous mode
        /// holds. Speed ramp (20 m/s^2 toward targetSpeed) and the
        /// world clamp are unchanged, and the turn rate is the NPC's
        /// own per-vehicle turnRateDeg (GoF2 ship turn rate, default
        /// 90 deg/s) — no new value.
        /// </summary>
        private void AirThrustTowards(Vector3 flatDirection, float targetSpeed, float dt)
        {
            Vector3 direction = flatDirection.normalized;
            float desiredYaw = YawOf(direction);
            TurnHeadingTowards(desiredYaw, dt);
            float angle = Mathf.DeltaAngle(headingDeg, desiredYaw);
            if (angle > 100f || angle < -100f)
            {
                airReverse = true;
            }
            else if (angle > -80f && angle < 80f)
            {
                airReverse = false;
            }
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, 20f * dt);
            Vector3 thrust = ForwardFromHeading() * (airReverse ? -1f : 1f);
            Vector3 position = transform.position;
            position += thrust * currentSpeed * dt;
            position.x = ClampWorldX(position.x);
            position.z = ClampWorldZ(position.z);
            transform.position = position;
        }

        private void UpdateFiring(float dt, bool hasSight)
        {
            burstTimer += dt;
            // Build #416: Void ships burst more often
            // (0.5 s on / 0.4 s off, 5 shots/s).
            float cycle = BurstOnTime + BurstOffNow;
            if (burstTimer >= cycle)
            {
                burstTimer -= cycle;
            }

            bool burstOn = burstTimer < BurstOnTime;
            if (!burstOn || !hasSight)
            {
                return;
            }

            shotTimer -= dt;
            if (shotTimer <= 0f)
            {
                shotTimer = ShotIntervalNow;
                FireOnce();
            }
        }

        /// <summary>
        /// 2026-12-08 (build #262): the lighter wingman update
        /// (design §6.2(a)) — Formation-follow + simple ordered
        /// attack only. No roam/patrol state machine, no
        /// random-target scanning (the hostile scan runs on a
        /// staggered 0.5 s timer and only for Fire at will /
        /// Secure next waypoint; Attack my target reads the
        /// player's lock directly). Reuses MoveAirToPoint /
        /// MoveWaterToPoint for steering and the burst cadence
        /// (UpdateFiring's timers) for firing; the 20 m fire range
        /// is the same AttackRange every NPC uses.
        /// </summary>
        private void UpdateWingman(float dt)
        {
            if (playerTransform == null || playerController == null)
            {
                return;
            }
            Vector3 playerPos = playerTransform.position;

            // Hold outside (design §4.5): never enter the mine, never
            // follow below crush depth or into the Void lava sea —
            // hover where we are and rejoin in Formation on exit.
            if (MineGateway.IsUnderground
                || (GameManager.CurrentWorld == WorldId.Void && LavaDamage.IsUnderLava(playerPos)))
            {
                wingmanTarget = null;
                return;
            }

            bool diving = playerController.IsDiving;
            int slotIndex = Wingman != null ? Wingman.rosterIndex : 0;
            Vector3 slot;
            // 2026-12-11 (build #337 — Jesse: "wingmen should be
            // available in the water too not just on the land sky
            // or space"): EVERY wingman dives with the player now,
            // whatever ship it flies — the old design §4.4 surface
            // hold (non-submarine wingmen parked at WaterY + 2
            // above the dive point, all on the same spot) is gone.
            // A diving squad holds its Formation slot at the
            // player's depth (+4 m) and steers with the water
            // movement (MoveWingmanToPoint), exactly as submarine
            // wingmen already did; orders, manoeuvres and firing
            // are unchanged and already work in 3D. The one
            // asymmetry left is the submarine wingman in the air:
            // it still cannot fly, so it holds at the surface
            // under the player's slot (next branch).
            if (!diving && wingmanIsSubmarine)
            {
                // A submarine wingman cannot fly: hold at the surface
                // under the player's Formation slot while the player
                // is in the air / on land / in space.
                Vector3 airSlot = WingmanManager.FormationSlotFor(
                    slotIndex, playerPos, playerTransform.forward, WingmanFormationHeight);
                slot = new Vector3(airSlot.x, OceanBuilder.WaterY - 2f, airSlot.z);
            }
            else
            {
                // Air / space: Formation slot around the player.
                // Land (player driving): fly above the player — air
                // cover at +30 m (design §4.4). Diving (build #337):
                // every wingman holds Formation at the player's
                // depth (+4 m), submarine or not.
                float height = diving ? 4f
                    : (playerController.IsFlying || JumpGateSystem.IsInSpace)
                        ? WingmanFormationHeight
                        : WingmanLandCoverHeight;
                slot = WingmanManager.FormationSlotFor(
                    slotIndex, playerPos, playerTransform.forward, height);
            }

            // Manoeuvre steering (#263, design §5–§6): when a
            // manoeuvre is running and this wingman participates, it
            // steers by the manoeuvre instead of the order /
            // formation slot. Defensive manoeuvres beat offensive
            // ones (the evaluation picks one at a time, §6.4). A
            // non-participant (the rest of the squad during a weave
            // or scissors) falls through to the normal order logic.
            WingmanManoeuvre manoeuvre = WingmanManager.CurrentManoeuvre;
            if (manoeuvre != WingmanManoeuvre.None
                && WingmanManager.IsManoeuvreParticipant(this))
            {
                if (UpdateWingmanManoeuvre(dt, manoeuvre, playerPos, diving))
                {
                    return;
                }
                // Target gone between evaluations — fall through to
                // the normal order logic; the evaluation clears the
                // manoeuvre next cycle.
            }

            // Secure next waypoint (GoF2): fly to the player's current
            // DEST / autopilot waypoint instead of the Formation slot
            // and attack hostiles nearby. No waypoint set = idle in
            // Formation (the order waits until one is set).
            if (WingmanManager.CurrentOrder == WingmanOrder.SecureWaypoint
                && playerController.IsAutopilotActive)
            {
                Vector3 dest = playerController.AutopilotTarget;
                if (Vector3.Distance(transform.position, dest) > WingmanWaypointArriveDistance)
                {
                    slot = dest;
                }
                else
                {
                    slot = transform.position;
                }
            }

            // Reforming (#263, §4.4): after a formation change, a
            // wingman far from its new slot flies to the slot and
            // does not attack — unless a hostile is within fire
            // range, when it breaks off and fights (§5.5), then
            // reforms when the fight ends.
            float slotDist = Vector3.Distance(transform.position, slot);
            if (WingmanManager.IsReforming(slotDist))
            {
                NpcAI closeHostile = NearestHostileInRange();
                if (closeHostile != null)
                {
                    WingmanFiring(dt, HasLineOfSightTo(closeHostile.transform), closeHostile);
                }
                else
                {
                    MoveWingmanToPoint(slot, chaseSpeed, diving, dt);
                }
                return;
            }

            NpcAI target = PickWingmanTarget(dt);
            if (target != null)
            {
                Vector3 targetPos = target.transform.position;
                float dist = Vector3.Distance(transform.position, targetPos);
                if (dist > AttackRange)
                {
                    MoveWingmanToPoint(SeparatedAimPoint(targetPos),
                        chaseSpeed, diving, dt);
                }
                else
                {
                    WingmanFiring(dt, HasLineOfSightTo(target.transform), target);
                }
                return;
            }

            // No target: hold Formation (chase speed to catch up
            // after a world change, cruise once in slot).
            float followSpeed = slotDist > 100f ? chaseSpeed : cruiseSpeed;
            MoveWingmanToPoint(slot, followSpeed, diving, dt);
        }

        /// <summary>Manoeuvre steering for one frame (#263, design
        /// §5–§6). Returns true when the manoeuvre steered / fired
        /// this frame; false when its target is gone (the caller
        /// falls through to the normal order logic). Pincer and
        /// Sandwich chase with an offset aim point (the two halves
        /// approach from opposite sides / high and low); Bracket
        /// holds ahead of the target's escape route; Thach Weave and
        /// Scissors fly their crossing patterns across the player's
        /// tail / around the player-chaser midpoint; Defensive Split
        /// sends the free half after the attacker while the bait half
        /// holds its split point. In every manoeuvre the wingman
        /// fires only when its victim is within the 20 m fire range
        /// (WingmanFiring) — the manoeuvre sets the approach, the
        /// fire rules are unchanged.</summary>
        private bool UpdateWingmanManoeuvre(float dt, WingmanManoeuvre manoeuvre,
            Vector3 playerPos, bool diving)
        {
            NpcAI mTarget = WingmanManager.ManoeuvreTarget;
            // Build #524 (Jesse): wingmen never engage Vex, not
            // even in a defensive manoeuvre against him — fall
            // through to the normal order logic (formation /
            // other hostiles). The tail-watch warning about him
            // still works; that is a lookout call, not an attack.
            if (mTarget == null || mTarget.IsVex
                || mTarget.CurrentState == NpcState.Dead
                || mTarget.transform == null)
            {
                return false;
            }
            int slotIndex = Wingman != null ? Wingman.rosterIndex : 0;
            int group = WingmanManager.ManoeuvreGroup(slotIndex);
            bool inAirOrSpace = playerController.IsFlying || JumpGateSystem.IsInSpace;
            Vector3 targetPos = mTarget.transform.position;
            float distToTarget = Vector3.Distance(transform.position, targetPos);

            switch (manoeuvre)
            {
                case WingmanManoeuvre.Pincer:
                {
                    // §5.1: converge from opposite sides. The aim
                    // point is offset to this half's side of the
                    // target (perpendicular to the target's heading).
                    Vector3 targetFwd = mTarget.transform.forward;
                    Vector3 perp = Vector3.Cross(Vector3.up, targetFwd);
                    if (perp.sqrMagnitude < 0.01f)
                    {
                        perp = Vector3.right;
                    }
                    perp.Normalize();
                    float side = group == 0
                        ? -WingmanManager.PincerLateralOffset
                        : WingmanManager.PincerLateralOffset;
                    Vector3 aim = SeparatedAimPoint(targetPos) + perp * side;
                    return ChaseOrFireWingman(dt, aim, mTarget, distToTarget, diving);
                }
                case WingmanManoeuvre.Sandwich:
                {
                    // §5.3: split high and low — one half above the
                    // target, one below. (In land/water the
                    // evaluation degrades this to Pincer, so this
                    // branch only runs in air/space.)
                    float vert = group == 0
                        ? WingmanManager.SandwichVerticalOffset
                        : -WingmanManager.SandwichVerticalOffset;
                    Vector3 aim = SeparatedAimPoint(targetPos) + Vector3.up * vert;
                    return ChaseOrFireWingman(dt, aim, mTarget, distToTarget, diving);
                }
                case WingmanManoeuvre.Bracket:
                {
                    // §5.2: hold ahead of the target's escape route,
                    // either side — do NOT chase. Fire only when the
                    // target turns toward this group and comes into
                    // range.
                    Vector3 hold = WingmanManager.BracketHoldPoint(group, targetPos,
                        mTarget.transform.forward);
                    if (distToTarget <= AttackRange)
                    {
                        WingmanFiring(dt, HasLineOfSightTo(mTarget.transform), mTarget);
                    }
                    else
                    {
                        MoveToWingmanPoint(hold, diving, dt);
                    }
                    return true;
                }
                case WingmanManoeuvre.ThachWeave:
                {
                    // §6.1: weave across the player's tail. Fire
                    // when the chaser is in range.
                    Vector3 weavePoint = WingmanManager.WeavePoint(this, playerPos,
                        playerTransform.forward, WingmanFormationHeight);
                    if (distToTarget <= AttackRange)
                    {
                        WingmanFiring(dt, HasLineOfSightTo(mTarget.transform), mTarget);
                    }
                    else
                    {
                        MoveToWingmanPoint(weavePoint, diving, dt);
                    }
                    return true;
                }
                case WingmanManoeuvre.Scissors:
                {
                    // §6.2 (doctrine): crossing turns around the
                    // midpoint between the player and the chaser.
                    // Fire when the chaser is in range.
                    Vector3 scissorsPoint = WingmanManager.ScissorsPoint(this,
                        playerPos, targetPos);
                    if (distToTarget <= AttackRange)
                    {
                        WingmanFiring(dt, HasLineOfSightTo(mTarget.transform), mTarget);
                    }
                    else
                    {
                        MoveToWingmanPoint(scissorsPoint, diving, dt);
                    }
                    return true;
                }
                case WingmanManoeuvre.DefensiveSplit:
                {
                    // §6.3 (doctrine): the free half turns and
                    // attacks the attacker from behind; the bait half
                    // holds its split point and fires only if the
                    // attacker comes into range.
                    if (WingmanManager.IsSplitFreeGroup(slotIndex))
                    {
                        return ChaseOrFireWingman(dt, SeparatedAimPoint(targetPos),
                            mTarget, distToTarget, diving);
                    }
                    Vector3 splitPoint = WingmanManager.SplitPointForGroup(group,
                        playerPos, playerTransform.forward, inAirOrSpace);
                    if (distToTarget <= AttackRange)
                    {
                        WingmanFiring(dt, HasLineOfSightTo(mTarget.transform), mTarget);
                    }
                    else
                    {
                        MoveToWingmanPoint(splitPoint, diving, dt);
                    }
                    return true;
                }
            }
            return false;
        }

        /// <summary>Chase an aim point and fire when the victim is
        /// in range — the Pincer / Sandwich / Defensive Split
        /// free-group shape. Returns true (the frame is handled).</summary>
        private bool ChaseOrFireWingman(float dt, Vector3 aim, NpcAI victim,
            float distToVictim, bool diving)
        {
            if (distToVictim > AttackRange)
            {
                MoveToWingmanPoint(aim, diving, dt);
            }
            else
            {
                WingmanFiring(dt, HasLineOfSightTo(victim.transform), victim);
            }
            return true;
        }

        /// <summary>Move to a manoeuvre point, water or air as
        /// appropriate. Diving (build #337 — every wingman dives
        /// with the player now): the point's x/z at the player's
        /// depth (+4 m, as in the formation slot), so a weave /
        /// split point computed from the player's position never
        /// pulls the squad out of the water. A submarine wingman
        /// in the air cannot fly: it holds at the surface under
        /// the point. Chase speed far away, cruise close in.</summary>
        private void MoveToWingmanPoint(Vector3 point, bool diving, float dt)
        {
            Vector3 p = point;
            if (diving)
            {
                p = new Vector3(p.x, playerTransform.position.y + 4f, p.z);
            }
            else if (wingmanIsSubmarine)
            {
                p = new Vector3(p.x, OceanBuilder.WaterY - 2f, p.z);
            }
            float dist = Vector3.Distance(transform.position, p);
            MoveWingmanToPoint(p, dist > 100f ? chaseSpeed : cruiseSpeed,
                diving, dt);
        }

        /// <summary>2026-12-11 (build #337 — Jesse: wingmen in the
        /// water): the one movement router for wingmen. Diving, or
        /// a submarine wingman holding at the surface, steers with
        /// the water movement (MoveWaterToPoint — depth lerp,
        /// seabed / surface clamp, ocean-rect clamp); everything
        /// else flies (MoveAirToPoint). The surface crossing is
        /// the careful part: MoveWaterToPoint clamps Y to
        /// WaterY - 2, so a ship wingman still well above the
        /// surface when the player dives would snap straight down
        /// to the waterline — instead it keeps flying (air
        /// steering toward the underwater point) until it is
        /// within 2 m of the surface, then the water steering
        /// takes over and carries it down to the player's depth.
        /// Surfacing needs no such guard: MoveAirToPoint lerps Y
        /// up to the airborne slot through the surface.</summary>
        private void MoveWingmanToPoint(Vector3 point, float speed,
            bool diving, float dt)
        {
            if (diving || wingmanIsSubmarine)
            {
                if (!wingmanIsSubmarine
                    && transform.position.y > OceanBuilder.WaterY + 2f)
                {
                    MoveAirToPoint(point, speed, dt);
                    return;
                }
                MoveWaterToPoint(point, speed, dt);
                return;
            }
            MoveAirToPoint(point, speed, dt);
        }

        /// <summary>The nearest hostile within this wingman's fire
        /// range (for reforming, §4.4 — a reforming wingman does not
        /// chase, but breaks off and fights when a hostile is close
        /// enough to shoot it). Wingmen and dead NPCs are never
        /// targets.</summary>
        private NpcAI NearestHostileInRange()
        {
            NpcAI best = null;
            float bestSq = AttackRange * AttackRange;
            List<NpcAI> live = NpcSpawner.GetAllLiveNpcs();
            for (int i = 0; i < live.Count; i++)
            {
                NpcAI npc = live[i];
                if (npc == null || npc == this || npc.IsWingman)
                {
                    continue;
                }
                // Build #524 (Jesse): wingmen never fight Vex.
                if (npc.CurrentState == NpcState.Dead || !npc.IsHostile
                    || npc.IsVex)
                {
                    continue;
                }
                if (npc.transform == null)
                {
                    continue;
                }
                float dSq = (npc.transform.position - transform.position).sqrMagnitude;
                if (dSq < bestSq)
                {
                    bestSq = dSq;
                    best = npc;
                }
            }
            return best;
        }

        /// <summary>Ordered target for this frame (design §4.3).
        /// Attack my target reads the player's shared LockedNpc
        /// (idle until a lock exists); Fire at will / Secure next
        /// waypoint scan for the nearest ship hostile to the player
        /// (staggered 0.5 s — the lighter update). A locked neutral
        /// is a valid ordered target (the existing standing rule
        /// prices destroying it); wingmen are never targets.</summary>
        private NpcAI PickWingmanTarget(float dt)
        {
            if (WingmanManager.CurrentOrder == WingmanOrder.AttackMyTarget)
            {
                TargetLockSystem tls = TargetLockSystem.Instance;
                NpcAI locked = tls != null ? tls.LockedNpc : null;
                // Build #524 (Jesse): even ordered onto the
                // player's lock, wingmen do not attack Vex.
                if (locked == null || locked == this || locked.IsWingman
                    || locked.IsVex
                    || locked.CurrentState == NpcState.Dead)
                {
                    wingmanTarget = null;
                    return null;
                }
                wingmanTarget = locked;
                return wingmanTarget;
            }

            wingmanScanTimer -= dt;
            if (wingmanScanTimer > 0f && wingmanTarget != null
                && !wingmanTarget.IsVex
                && wingmanTarget.CurrentState != NpcState.Dead)
            {
                return wingmanTarget;
            }
            wingmanScanTimer = WingmanScanInterval;
            wingmanTarget = null;
            float bestSq = WingmanScanRange * WingmanScanRange;
            // Tail-watch (#263, §7, PROPOSAL): wingmen prioritize
            // hostiles in the player's rear cone (±45° of the tail,
            // within 300 m) — "covers the lead's tail". This does
            // not override an explicit order (Attack my target reads
            // the lock above); it applies here, under Fire at will /
            // Secure next waypoint.
            NpcAI bestRear = null;
            float bestRearSq = 300f * 300f;
            List<NpcAI> live = NpcSpawner.GetAllLiveNpcs();
            for (int i = 0; i < live.Count; i++)
            {
                NpcAI npc = live[i];
                if (npc == null || npc == this || npc.IsWingman)
                {
                    continue;
                }
                // Build #524 (Jesse): no wingman target is Vex,
                // nearest or tail-watch priority alike.
                if (npc.CurrentState == NpcState.Dead || !npc.IsHostile
                    || npc.IsVex)
                {
                    continue;
                }
                float dSq = (npc.transform.position - transform.position).sqrMagnitude;
                if (dSq < bestSq)
                {
                    bestSq = dSq;
                    wingmanTarget = npc;
                }
                if (playerTransform != null && npc.transform != null)
                {
                    Vector3 toNpc = npc.transform.position - playerTransform.position;
                    float rearSq = toNpc.sqrMagnitude;
                    if (rearSq < bestRearSq)
                    {
                        Vector3 flatFwd = playerTransform.forward;
                        flatFwd.y = 0f;
                        if (flatFwd.sqrMagnitude >= 0.01f)
                        {
                            flatFwd.Normalize();
                            float dot = Vector3.Dot(toNpc / Mathf.Sqrt(rearSq), -flatFwd);
                            if (dot > 0.7071f)
                            {
                                bestRearSq = rearSq;
                                bestRear = npc;
                            }
                        }
                    }
                }
            }
            if (bestRear != null)
            {
                wingmanTarget = bestRear;
            }
            return wingmanTarget;
        }

        /// <summary>Burst cadence for wingman fire — UpdateFiring's
        /// timers, but the shot goes to the ordered victim, never the
        /// player.</summary>
        private void WingmanFiring(float dt, bool hasSight, NpcAI victim)
        {
            burstTimer += dt;
            float cycle = BurstOnTime + BurstOffTime;
            if (burstTimer >= cycle)
            {
                burstTimer -= cycle;
            }
            if (burstTimer >= BurstOnTime || !hasSight)
            {
                return;
            }
            shotTimer -= dt;
            if (shotTimer <= 0f)
            {
                shotTimer = ShotInterval;
                WingmanFireOnce(victim);
            }
        }

        /// <summary>One wingman shot at the ordered victim (design
        /// §4.3): lasers + EMP only, 20 m fire range, no secondaries /
        /// turrets / equipment. Laser deals the same one-player-gun
        /// hit Defend fire deals; EMP paralyzes with NO hull damage.
        /// Only the ordered victim ever takes damage — a ray that hits
        /// anything else (terrain, a neutral, another wingman) deals
        /// no damage: no friendly fire, ever.</summary>
        private void WingmanFireOnce(NpcAI victim)
        {
            // Build #524 (Jesse): wingman guns never fire on Vex
            // (laser or EMP), whatever the order or lock says.
            if (victim == null || victim.IsVex
                || victim.CurrentState == NpcState.Dead)
            {
                return;
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                return;
            }
            if (MainMenuUI.IsCreated && MainMenuUI.Instance.IsShowing)
            {
                return;
            }
            Vector3 muzzlePos = MuzzlePosition();
            Vector3 aimPoint = victim.transform.position + Vector3.up * 1f;
            Vector3 direction = AimedDirection(muzzlePos, aimPoint, MaxAimErrorDeg);
            RaycastHit shotHit;
            bool hitSomething = Physics.Raycast(muzzlePos, direction, out shotHit, WeaponRange);
            Vector3 endPoint = hitSomething
                ? shotHit.point
                : muzzlePos + direction * WeaponRange;
            ShowTracer(muzzlePos, endPoint);
            ShowMuzzleFlash();
            // Build #416 (Jesse): wingman fire was silent.
            AudioManager.PlayEnemyFire(Vehicle, muzzlePos);
            if (!hitSomething || shotHit.collider == null)
            {
                return;
            }
            NpcAI victimNpc = shotHit.transform.GetComponentInParent<NpcAI>();
            if (victimNpc == null || victimNpc != victim)
            {
                return;
            }
            if (WingmanManager.CurrentGun == WingmanGun.EMP)
            {
                victimNpc.ApplyEmpParalyze(EmpParalyzeSeconds);
                return;
            }
            VehicleHealth victimHealth = victimNpc.GetComponent<VehicleHealth>();
            if (victimHealth != null)
            {
                victimHealth.ApplyDamage(CurrentPlayerWeaponDamage());
            }
        }

        private void FireOnce()
        {
            // 2026-11-30 (item 6): no firing while the garage is
            // open — the player is not attackable in the hangar.
            // The sibling VehicleHealth.ApplyDamage gate covers any
            // shot already in flight; normal behaviour resumes the
            // moment the garage closes.
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                return;
            }

            // 2026-12-01 (Jesse): no firing while the main menu is
            // showing — the world stays live behind the menu; NPCs
            // (incl. Defend fire) must not fight or shoot the parked
            // player while the player is on the menu.
            if (MainMenuUI.IsCreated && MainMenuUI.Instance.IsShowing)
            {
                return;
            }

            // In Defend state the target is the hostile NPC / raider,
            // not the player — the player transform is not needed.
            bool defending = CurrentState == NpcState.Defend && defendTarget != null;
            if (defending)
            {
                if (defendTarget == null)
                {
                    return;
                }
            }
            else if (playerTransform == null || playerController == null)
            {
                return;
            }

            // 2026-12-01 (Jesse): stealth cloak — no firing at an
            // invisible player. Defend fire is untouched: it targets
            // a hostile NPC / raider, never the player.
            if (!defending && playerController.IsCloaked)
            {
                return;
            }

            Vector3 muzzlePos = MuzzlePosition();
            Vector3 aimPoint = defending
                ? defendTarget.position + Vector3.up * 1f
                : playerTransform.position + Vector3.up * 1f;
            Vector3 direction;
            if (defending)
            {
                // Defend fire is unchanged (2026-12-01): NPC-vs-NPC
                // shots keep the old exact aim + tiny spread.
                Vector3 spread = new Vector3(
                    UnityEngine.Random.Range(-0.5f, 0.5f),
                    UnityEngine.Random.Range(-0.3f, 0.3f),
                    UnityEngine.Random.Range(-0.5f, 0.5f));
                direction = (aimPoint + spread - muzzlePos).normalized;
            }
            else
            {
                // 2026-12-01 (Jesse): no auto-lock — lead the player
                // by the shot travel time (distance / projectile
                // speed) and fire inside an error cone, so the miss
                // distance scales with range. A player driving
                // straight is where the lead says; a player who
                // turns or brakes is not.
                float distance = Vector3.Distance(muzzlePos, aimPoint);
                float travelTime = distance / ProjectileSpeed;
                Vector3 leadPoint = aimPoint + playerController.Velocity * travelTime;
                direction = AimedDirection(muzzlePos, leadPoint, MaxAimErrorDeg);
            }

            // Defenders keep the pre-cap range (DefendRange) — the
            // 20 m cap is fire at the player only, never NPC-vs-NPC.
            float rayRange = defending ? DefendRange : WeaponRange;
            RaycastHit shotHit;
            Vector3 endPoint;
            bool hitSomething = Physics.Raycast(muzzlePos, direction, out shotHit, rayRange);
            if (hitSomething)
            {
                endPoint = shotHit.point;
            }
            else
            {
                endPoint = muzzlePos + direction * rayRange;
            }

            ShowTracer(muzzlePos, endPoint);
            ShowMuzzleFlash();
            // Build #416 (Jesse): enemy fire was silent — every
            // NPC shot (hostile at the player, defend fire at a
            // hostile) now sounds, GoF2/GoF1/GoF3/Deep clip by
            // the ship's origin, ENEMY FIRE slider.
            AudioManager.PlayEnemyFire(Vehicle, muzzlePos);

            // The no-hit early return is Defend-only: a player-branch
            // ray that hits nothing is a clear line, and the shot
            // still flies (its hit is resolved on arrival).
            if (defending && (!hitSomething || shotHit.collider == null))
            {
                return;
            }

            if (defending)
            {
                // 2026-11-30 (item 7): NPC-vs-HOSTILE-NPC damage
                // only — this deliberately changes the old rule
                // "NPC fire never damages other NPCs". A hit on a
                // hostile NpcAI (incl. police and provoked NPCs)
                // deals damage through its own health path; a hit on
                // a ground raider deals damage through
                // RaiderAI.ApplyDamage (the direct path — never the
                // controller path for the same hit). A hit on the
                // player, a neutral NPC, terrain or a building deals
                // no damage: no friendly fire, ever. Defender damage
                // is one live player-gun hit (CurrentPlayerWeaponDamage
                // — the fitted primary's GoF2 damage), so a hostile
                // takes hull / gun-damage hits to kill, the same as
                // from the player's gun — and a defender hit on an
                // already-hostile NPC only syncs health (OnHit
                // returns early for hostiles), never re-provokes.
                NpcAI victimNpc = shotHit.transform.GetComponentInParent<NpcAI>();
                // Build #524 (Jesse): a defender's shot crossing
                // Vex deals him no damage.
                if (victimNpc != null && victimNpc.IsHostile
                    && !victimNpc.IsVex)
                {
                    VehicleHealth victimHealth = victimNpc.GetComponent<VehicleHealth>();
                    if (victimHealth != null)
                    {
                        victimHealth.ApplyDamage(CurrentPlayerWeaponDamage());
                    }
                    return;
                }
                RaiderAI victimRaider = shotHit.transform.GetComponentInParent<RaiderAI>();
                if (victimRaider != null && !victimRaider.IsVex)
                {
                    victimRaider.ApplyDamage(CurrentPlayerWeaponDamage());
                    return;
                }
                return;
            }

            // 2026-12-01 (Jesse): no auto-lock — the player-branch
            // shot is in flight. Its hit is resolved when it would
            // arrive (ResolvePendingShots), against where the player
            // is THEN, so a player driving straight is hit and a
            // player who jinks is missed. Blocked by terrain, a
            // building, or another NPC short of the player: the shot
            // dies at the muzzle. NPCs never damage each other
            // outside the Defend state, so a stray shot can never
            // provoke (or kill) another NPC by mistake.
            if (hitSomething && shotHit.collider != null && !IsPlayerHit(shotHit.transform))
            {
                return;
            }
            float distanceToPlayer = Vector3.Distance(muzzlePos, aimPoint);
            pendingShots.Add(new PendingShot
            {
                origin = muzzlePos,
                direction = direction,
                arriveTime = Time.time + distanceToPlayer / ProjectileSpeed,
                range = rayRange
            });
        }

        /// <summary>Aim direction from a muzzle at a lead point,
        /// perturbed by a random offset inside an error cone of
        /// maxErrorDeg half-angle (uniform in the disc, so the miss
        /// distance scales with range). The offset is perpendicular
        /// to the aim line, never along it.</summary>
        private static Vector3 AimedDirection(Vector3 muzzle, Vector3 leadPoint, float maxErrorDeg)
        {
            Vector3 toAim = leadPoint - muzzle;
            float distance = toAim.magnitude;
            if (distance < 0.01f)
            {
                return Vector3.forward;
            }
            Vector3 dir = toAim / distance;
            float errRadius = distance * Mathf.Tan(maxErrorDeg * Mathf.Deg2Rad);
            Vector3 perp = Vector3.Cross(dir, UnityEngine.Random.onUnitSphere);
            if (perp.sqrMagnitude < 0.001f)
            {
                perp = Vector3.Cross(dir, Vector3.up);
            }
            perp.Normalize();
            Vector3 perp2 = Vector3.Cross(dir, perp);
            float r = errRadius * Mathf.Sqrt(UnityEngine.Random.value);
            float theta = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Vector3 offset = (perp * Mathf.Cos(theta) + perp2 * Mathf.Sin(theta)) * r;
            return (toAim + offset).normalized;
        }

        /// <summary>Resolves shots in flight (2026-12-01, Jesse):
        /// each pending shot raycasts its fixed line when it would
        /// arrive. A player still on the line takes the same damage
        /// a direct hit used to deal (damagePerShot, same falloff);
        /// a player who turned, braked, or strafed off the line is
        /// missed. Called from Update() every frame. In-flight shots
        /// need no extra garage gate — VehicleHealth.ApplyDamage
        /// already early-returns for the player while the garage is
        /// open (12-item batch #6).</summary>
        private void ResolvePendingShots()
        {
            if (pendingShots.Count == 0)
            {
                return;
            }
            float now = Time.time;
            for (int i = pendingShots.Count - 1; i >= 0; i--)
            {
                PendingShot shot = pendingShots[i];
                if (now < shot.arriveTime)
                {
                    continue;
                }
                pendingShots.RemoveAt(i);
                if (playerController == null || playerTransform == null)
                {
                    continue;
                }
                RaycastHit hit;
                if (!Physics.Raycast(shot.origin, shot.direction, out hit, shot.range))
                {
                    continue;
                }
                if (hit.collider == null || !IsPlayerHit(hit.transform))
                {
                    continue;
                }
                float damage = damagePerShot;
                if (hit.distance > FalloffDistance)
                {
                    damage *= FalloffMultiplier;
                }
                playerController.ApplyDamage(damage);
                HUD hud = HUD.Instance;
                if (hud != null)
                {
                    hud.DamageFlash();
                }
            }
        }

        private bool HasLineOfSight()
        {
            return HasLineOfSightTo(playerTransform);
        }

        /// <summary>Line of sight to an arbitrary target (the player,
        /// or a defend target): clear, or blocked only by our own
        /// vehicle or by the target itself.</summary>
        private bool HasLineOfSightTo(Transform target)
        {
            if (target == null)
            {
                return false;
            }

            Vector3 eye = transform.position + Vector3.up * 2f;
            Vector3 aim = target.position + Vector3.up * 1f;
            Vector3 toTarget = aim - eye;
            float distance = toTarget.magnitude;
            if (distance < 0.01f)
            {
                return true;
            }

            RaycastHit losHit;
            if (!Physics.Raycast(eye, toTarget / distance, out losHit, distance))
            {
                return true;
            }

            if (losHit.transform == transform || losHit.transform.IsChildOf(transform))
            {
                return true;
            }

            return losHit.transform == target || losHit.transform.IsChildOf(target);
        }

        private bool IsPlayerHit(Transform hitTransform)
        {
            if (playerTransform == null || hitTransform == null)
            {
                return false;
            }

            return hitTransform == playerTransform || hitTransform.IsChildOf(playerTransform);
        }

        private void Die()
        {
            if (isDead)
            {
                return;
            }

            isDead = true;
            CurrentState = NpcState.Dead;
            // The wreck burns on after Die (DestructionFX
            // defers the Destroy) — its last laser shot
            // must not hang on screen with it.
            ClearShotEffects();

            // Build #416 (Jesse): realistic destruction — the
            // wreck catches fire, secondary explosions go off,
            // then the big final explosion destroys it (the
            // Destroy(gameObject) at the end of Die is deferred
            // to that moment). Colliders off now so the burning
            // wreck cannot block or be shot.
            Collider[] wreckColliders =
                GetComponentsInChildren<Collider>();
            for (int i = 0; i < wreckColliders.Length; i++)
            {
                wreckColliders[i].enabled = false;
            }
            DestructionFX.Play(transform, false,
                () => Destroy(gameObject));

            // Build #409 (Jesse 2026-12-18): every NPC carries
            // 1-50 t of a random commodity / weapon / equipment;
            // destroying it floats the cargo at the death spot
            // for the tractor beam (NpcCargoDrop: 5 min lifetime,
            // gone beyond 1,000 m). The player's wingmen and
            // practice-range dummies carry nothing. Build #466:
            // an NPC already disabled by EMP/Ion dropped its
            // cargo then — DropCarriedCargo drops once only.
            DropCarriedCargo();

            // Build #470 (Jesse 2026-12-22): 500 cr for each Void
            // incursion ship destroyed. Killer is not
            // distinguished — same convention as the RaiderAI
            // 150 cr bounty and the hostile-kill standing deltas
            // (a defending allied NPC / wingman kill pays too).
            // Once only: Die is isDead-guarded above. No double
            // with the raider reward: incursion ships are NpcAI,
            // and NpcAI.Die never paid the RaiderAI bounty.
            // A ship killed by an incursion ground strike pays
            // nothing (the Void does not bounty itself; strafe
            // targeting already excludes Voids faction).
            if (IsVoidIncursion && !KilledByVoidIncursion
                && health != null && health.KilledByPlayer)
            {
                GameManager rewardManager = GameManager.Instance;
                if (rewardManager != null)
                {
                    rewardManager.AddCredits(
                        VoidIncursionRewardCredits);
                }
                HUD rewardHud = HUD.Instance;
                if (rewardHud != null)
                {
                    rewardHud.ShowMessage(
                        "+500 cr — Void incursion destroyed", 3f);
                }
            }

            // Otherwise no credits, no scrap, no mission credit,
            // no toast about the kill: Jesse asked for no rewards
            // for killing NPCs (incursion ships above excepted).
            // 2026-11-30 (moon NPCs): a moon rover reports to
            // MoonNpcSpawner, never to NpcSpawner — it is not in
            // the ground spawner's lists, and its death must NOT
            // call the police, cost faction standing, or schedule
            // a ground respawn (see MoonNpcSpawner for the rules).
            // 2026-12-02 (galaxy map, build 18): report to the
            // OWNING spawner (set at spawn) — a Vossk NPC reporting
            // to the Terran singleton would land in the wrong lists
            // and trigger the wrong response. The fallback routes
            // by this NPC's own position when no owner was set.
            // 2026-12-02 (build #46): a practice dummy's death is a
            // respawn, not a crime — it reports to TargetRange only,
            // never to NpcSpawner: no police, no Vossk retaliation,
            // no faction standing, no traffic respawn, and no bounty
            // (bounties only count RaiderAI deaths anyway).
            // 2026-12-08 (build #262): a wingman's death is owned by
            // the roster, not the ambient population — no police, no
            // ambient respawn, no world retaliation. Standing cost
            // mirrors destroying a neutral (NpcSpawner.OnNpcDestroyed's
            // NeutralDestroyedDelta rule; the killer is not
            // distinguished there either, so a wingman lost to an
            // enemy costs the same — suppressed while driving the
            // police car, same as the neutral rule). The respawn
            // itself is for a fee (WingmanManager.RespawnWingman),
            // not automatic.
            if (IsVoidBoss)
            {
                VoidBoss.OnBossDefeated();
            }
            else if (IsWingman)
            {
                if (!NpcSpawner.PlayerIsDrivingPoliceCar())
                {
                    FactionStanding.Add(Faction, FactionStanding.NeutralDestroyedDelta);
                }
                if (Wingman != null)
                {
                    WingmanManager.OnWingmanDestroyed(Wingman);
                }
            }
            else if (IsMoonNpc)
            {
                MoonNpcSpawner moonSpawner = OwningMoonSpawner
                    ?? MoonNpcSpawner.InstanceFor(WorldData.WorldForX(transform.position.x));
                if (moonSpawner != null)
                {
                    moonSpawner.OnMoonNpcDestroyed(this);
                }
            }
            else if (IsStationaryBlackHoleDestroyer)
            {
                // BlackHoleArea owns the slot; no spawner,
                // police, standing or respawn report.
            }
            else if (IsPracticeTarget)
            {
                TargetRange.OnPracticeTargetDestroyed(this);
            }
            else
            {
                NpcSpawner spawner = OwningSpawner ?? NpcSpawner.Instance;
                if (spawner != null)
                {
                    // A NEUTRAL NPC destroyed by the player calls the
                    // police (an already-hostile one does not: that was
                    // self-defence). The spawner applies the police-car
                    // exemption and the one-response-at-a-time rule.
                    if (!IsPolice && !wasHostile && !KilledByVoidIncursion)
                    {
                        spawner.OnNeutralNpcDestroyed(this);
                    }
                    spawner.OnNpcDestroyed(this);
                }
            }

            // 2026-12-03 (build #74, Jesse): a destroyed drive-only
            // hostile raider counts toward bounty missions
            // (MissionManager.OnRaiderKilled — the same call
            // RaiderAI.Die makes), so a bounty can be worked off on
            // the roads. Only IsRaider drive NPCs: a provoked
            // neutral (wasHostile, not IsRaider) never counts, and
            // neither do the existing NpcAI raiders (their rule is
            // unchanged). No credits, no scrap, no toast — the NPC
            // rule "no rewards for killing NPCs" stands; this is
            // mission progress only. Build #79: a destroyed hostile
            // WATER raider counts the same way — it is a raider,
            // and the player hunted it down in the ocean
            // (DeepOceanMissions' old "raiders spawn on land"
            // comment is now out of date).
            if ((IsDriveOnly || IsWater) && IsRaider
                && health != null && health.KilledByPlayer)
            {
                MissionManager missionManager = MissionManager.Instance;
                if (missionManager != null)
                {
                    // 2026-12-08 (build #296 — per-world
                    // missions): the kill position gates which
                    // world's bounties this counts toward (see
                    // OnRaiderKilled).
                    missionManager.OnRaiderKilled(transform.position);
                }
            }

            // Build #416: no Destroy here — DestructionFX
            // destroys the wreck at its final explosion.
        }

        /// <summary>
        /// Called by the spawner when this NPC is too far from the
        /// player to matter. No explosion, no police trigger, no
        /// rewards — the spawner respawns a fresh neutral NPC later.
        /// </summary>
        public void Despawn()
        {
            if (isDead)
            {
                return;
            }

            isDead = true;
            // 2026-11-30 (moon NPCs): report to MoonNpcSpawner —
            // a moon despawn never schedules a respawn (the moon
            // population is presence-gated, not queue-gated).
            // 2026-12-02 (build 18): owning spawner, same rule as Die.
            if (IsMoonNpc)
            {
                MoonNpcSpawner moonSpawner = OwningMoonSpawner
                    ?? MoonNpcSpawner.InstanceFor(WorldData.WorldForX(transform.position.x));
                if (moonSpawner != null)
                {
                    moonSpawner.OnMoonNpcDespawned(this);
                }
            }
            else
            {
                NpcSpawner spawner = OwningSpawner ?? NpcSpawner.Instance;
                if (spawner != null)
                {
                    spawner.OnNpcDespawned(this);
                }
            }

            Destroy(gameObject);
        }

        /// <summary>
        /// 2026-12-05 (build #149 — Void homeworld): would this
        /// XZ point be IN the Void lava — tested at the lava
        /// surface (OceanBuilder.WaterY), so the test is the 2D
        /// one: over the lava sea, inside the built lava rect
        /// (x 35000..45000, z -2700..5000), seabed below the
        /// surface. Reuses LavaDamage.IsInLava's exact
        /// definition (build #146) instead of a second copy of
        /// the rect. False in every other world (IsInLava's own
        /// CurrentWorld gate) and for a point on dry beach sand
        /// (the seabed check fails there) — so a ground NPC can
        /// drive the beach ramp, it just can never step into
        /// the lava itself. A ground NPC's own y is never
        /// passed in: the NPC rides the terrain, so its y
        /// would fail the surface-contact test even while its
        /// next step is over lava — the surface height is the
        /// honest test.
        /// </summary>
        private static bool WouldEnterLava(Vector3 pos)
        {
            return LavaDamage.IsInLava(new Vector3(pos.x, OceanBuilder.WaterY, pos.z));
        }

        private void MoveInDirection(Vector3 flatDirection, float targetSpeed, float dt, bool faceMovement)
        {
            if (flatDirection.sqrMagnitude < 0.001f)
            {
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, 20f * dt);
            }
            else
            {
                Vector3 direction = flatDirection.normalized;
                currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, 20f * dt);
                Vector3 position = transform.position;
                position += direction * currentSpeed * dt;
                // 2026-12-05 (build #149 — Void homeworld): NO
                // NPCs in the lava (Jesse). A ground NPC's
                // ground follow samples the terrain height, and
                // over the lava sea that is the seabed — 30 km
                // down — so an unguarded chase onto the lava
                // would plunge the NPC through the surface and
                // drive it along the seabed. This is the single
                // choke point for every ground move (wander /
                // road / cross-country / chase / defend all run
                // through here; flyers use MoveAirToPoint,
                // subs MoveWaterToPoint, moon rovers their own
                // loop), so one guard covers all of them: a step
                // that would enter the lava slides along the
                // shore instead (X-only, then Z-only), and stops
                // dead only when both slide directions are lava
                // too. The NPC keeps chasing from the shore and
                // resumes the moment the player comes back onto
                // land — it is never destroyed, despawned, or
                // teleported by this guard. Air NPCs are
                // untouched (they fly over lava, which the spec
                // allows).
                if (!IsFlyer && !IsWater && !IsMoonNpc && WouldEnterLava(position))
                {
                    Vector3 oldPosition = transform.position;
                    Vector3 xOnly = oldPosition
                        + new Vector3(direction.x, 0f, 0f) * currentSpeed * dt;
                    Vector3 zOnly = oldPosition
                        + new Vector3(0f, 0f, direction.z) * currentSpeed * dt;
                    if (!WouldEnterLava(xOnly))
                    {
                        position = xOnly;
                    }
                    else if (!WouldEnterLava(zOnly))
                    {
                        position = zOnly;
                    }
                    else
                    {
                        position = oldPosition;
                    }
                }
                // 2026-11-30 (moon NPCs): no ground-world clamp —
                // the moon sits at (8750, 650), far outside
                // ±WorldHalfSize (980 m); clamping would teleport a
                // moon rover back to the desert. The limb wrap
                // (ApplyMoonWrap, end of Update) is the moon's
                // boundary instead.
                if (!IsMoonNpc)
                {
                    // 2026-12-04 (build #103): a stunt NPC clamps
                    // to the stunt rect, NOT the drive roam — a
                    // stunt drive-only NPC would otherwise be
                    // pinned to the ±2950 land rect 60 km away.
                    // ClampWorldX/Z are stunt-aware (they route a
                    // stunt NPC to the rect).
                    if (IsStuntNpc)
                    {
                        position.x = ClampWorldX(position.x);
                        position.z = ClampWorldZ(position.z);
                    }
                    // 2026-12-03 (build #74): drive-only NPCs roam
                    // the whole landmass (roads run to Stonepeak at
                    // (2070, 2270)) — the ±980 desert clamp would pin
                    // a road-network follower to the desert edge the
                    // moment it drove a connector. 2026-12-04 (build
                    // #112): the 38 generic ground NPCs drive the
                    // road network too, so the land-rect clamp
                    // follows DriveMode, not just IsDriveOnly — a
                    // road-network driver is clamped to the roam
                    // rect either way. RoadLoop drivers (the
                    // UpdateRoadNetwork fallback only) keep the old
                    // ±980 clamp.
                    else if (IsDriveOnly || DriveMode == NpcDriveMode.RoadNetwork)
                    {
                        position.x = ClampDriveX(position.x);
                        position.z = ClampDriveZ(position.z);
                    }
                    else
                    {
                        position.x = ClampWorldX(position.x);
                        position.z = ClampWorldZ(position.z);
                    }
                }
                // Build #453: hard no-through backstop —
                // never drive through the user, another
                // ground vehicle, or a garage/hangar/
                // station/building shell; slide around.
                if (!IsFlyer && !IsWater && !IsMoonNpc)
                {
                    position = GuardGroundStep(this,
                        transform.position, position);
                }
                transform.position = position;

                if (faceMovement)
                {
                    TurnHeadingTowards(YawOf(direction), dt);
                }
            }

            ApplyGroundFollow(dt);
        }

        // 2026-12-02 (build #48): MoveAirTowards is deleted — its
        // one caller (UpdateChase, flyers) now chases through
        // MoveAirToPoint with a separated aim point, which steers
        // identically (AirThrustTowards + altitude lerp + level
        // hull) and adds the terrain + 6 m floor.
        private void TurnHeadingTowards(float targetYawDeg, float dt)
        {
            headingDeg = Mathf.MoveTowardsAngle(headingDeg, targetYawDeg, turnRateDeg * dt);
        }

        // Same transform-based ground follow as the player controller and
        // RaiderAI: sample TerrainGenerator.SampleHeight, smooth
        // pitch/roll from the terrain normal, never snappy.
        private void ApplyGroundFollow(float dt)
        {
            Vector3 position = transform.position;
            float height;
            Vector3 normal;
            SampleGround(position.x, position.z, out height, out normal);
            groundNormal = normal;

            // 2026-12-04 (build #103, Jesse — NPCs do the stunts):
            // hill-jump airtime for a ground stunt NPC — the
            // player's hill-jump, mirrored (same launch rule, same
            // rise / fall gravity, same nose-up attitude; see
            // VehicleController.FollowGround). Gated to the stunt
            // area and to ground stunt NPCs only: the launch fires
            // when the NPC crests at speed (still climbing right
            // ahead, the ground 4 m ahead already falling away).
            // While airborne the y is ballistic; landing is y
            // reaching the surface under the vehicle (terrain,
            // deck, or ramp alike — a jump off a deck edge lands
            // on the terrain below, not hover). Capped at
            // StuntMaxAirTime (force-land) and forced down if the
            // NPC leaves the rect (a jump off the area edge must
            // not fly it into the void). Never inside a loop
            // traversal (the loop owns the position there).
            if (IsStuntNpc && !IsFlyer && !IsWater && !IsMoonNpc && !stuntInLoop)
            {
                if (stuntAirborne)
                {
                    stuntAirTime += dt;
                    float gravity = stuntAirVy > 0f ? StuntRiseGravity : StuntFallGravity;
                    stuntAirVy -= gravity * dt;
                    position.y += stuntAirVy * dt;
                    bool outsideRect = !StuntArea.Contains(position.x, position.z);
                    if (position.y <= height || stuntAirTime >= StuntMaxAirTime || outsideRect)
                    {
                        position.y = height;
                        stuntAirborne = false;
                        stuntAirVy = 0f;
                        stuntAirTime = 0f;
                    }
                    transform.position = position;
                    // Nose up in the air (the player's -8 deg),
                    // wings level — the terrain slope is meaningless
                    // while airborne.
                    Quaternion airRotation = Quaternion.Euler(StuntAirPitch, headingDeg, 0f);
                    transform.rotation = Quaternion.Slerp(
                        transform.rotation, airRotation, Mathf.Clamp01(5f * dt));
                    return;
                }

                // Grounded: crest launch check (the player's rule,
                // same thresholds, same samples).
                if (currentSpeed >= StuntLaunchMinSpeed)
                {
                    Vector3 fwd = ForwardFromHeading();
                    float hFwd, hAhead, hBack;
                    Vector3 n;
                    SampleGround(position.x + fwd.x * 1.6f, position.z + fwd.z * 1.6f,
                        out hFwd, out n);
                    SampleGround(position.x + fwd.x * 4f, position.z + fwd.z * 4f,
                        out hAhead, out n);
                    if (hFwd > height + 0.1f && hAhead < height - 0.2f)
                    {
                        SampleGround(position.x - fwd.x * 1.6f, position.z - fwd.z * 1.6f,
                            out hBack, out n);
                        float slope = Mathf.Atan2(hFwd - hBack, 3.2f);
                        stuntAirVy = Mathf.Clamp(currentSpeed * Mathf.Sin(slope),
                            StuntLaunchMinVy, StuntLaunchMaxVy);
                        stuntAirborne = true;
                        stuntAirTime = 0f;
                    }
                }
            }

            position.y = height;
            transform.position = position;

            Quaternion targetRotation = Quaternion.LookRotation(ForwardFromHeading(), groundNormal);
            transform.rotation = Quaternion.Slerp(
                transform.rotation, targetRotation, Mathf.Clamp01(5f * dt));
        }

        private void SampleGround(float x, float z, out float height, out Vector3 normal)
        {
            // 2026-11-30 (moon NPCs): the ground is the sphere —
            // MoonSurfaceY, the same single source of truth the
            // player drives on — never TerrainGenerator, which
            // would sample desert noise under the moon and drive
            // the rover through the rock.
            if (IsMoonNpc)
            {
                height = SpaceEnvironment.MoonSurfaceY(x, z);
                float mStep = GroundSampleStep;
                float mHeightRight = SpaceEnvironment.MoonSurfaceY(x + mStep, z);
                float mHeightLeft = SpaceEnvironment.MoonSurfaceY(x - mStep, z);
                float mHeightForward = SpaceEnvironment.MoonSurfaceY(x, z + mStep);
                float mHeightBack = SpaceEnvironment.MoonSurfaceY(x, z - mStep);
                float mSlopeX = (mHeightRight - mHeightLeft) / (2f * mStep);
                float mSlopeZ = (mHeightForward - mHeightBack) / (2f * mStep);
                normal = new Vector3(-mSlopeX, 1f, -mSlopeZ).normalized;
                return;
            }
            // 2026-12-04 (build #103): in the stunt rect the ground
            // is the analytic surface stack (ramps / decks / slopes
            // over the baked terrain), not the terrain alone — the
            // player's GroundHeight.At(x, z, y), y-aware, so a deck
            // counts only when the NPC is at or above it (the same
            // rule as the player's ground follow). Without this a
            // course driver would clip through every ramp and deck
            // (SampleHeight returns terrain only). Outside the rect
            // this branch never fires, so all existing behaviour is
            // untouched. The normal comes from the same stack (the
            // player's pitch / roll sampling uses it the same way).
            if (StuntArea.Contains(x, z))
            {
                float y = transform.position.y;
                height = GroundHeight.At(x, z, y);
                float sStep = GroundSampleStep;
                float sHeightRight = GroundHeight.At(x + sStep, z, y);
                float sHeightLeft = GroundHeight.At(x - sStep, z, y);
                float sHeightForward = GroundHeight.At(x, z + sStep, y);
                float sHeightBack = GroundHeight.At(x, z - sStep, y);
                float sSlopeX = (sHeightRight - sHeightLeft) / (2f * sStep);
                float sSlopeZ = (sHeightForward - sHeightBack) / (2f * sStep);
                normal = new Vector3(-sSlopeX, 1f, -sSlopeZ).normalized;
                return;
            }
            height = TerrainGenerator.SampleHeight(x, z);
            float step = GroundSampleStep;
            float heightRight = TerrainGenerator.SampleHeight(x + step, z);
            float heightLeft = TerrainGenerator.SampleHeight(x - step, z);
            float heightForward = TerrainGenerator.SampleHeight(x, z + step);
            float heightBack = TerrainGenerator.SampleHeight(x, z - step);
            float slopeX = (heightRight - heightLeft) / (2f * step);
            float slopeZ = (heightForward - heightBack) / (2f * step);
            normal = new Vector3(-slopeX, 1f, -slopeZ).normalized;
        }

        private Vector3 ForwardFromHeading()
        {
            float radians = headingDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));
        }

        private static float YawOf(Vector3 flatDirection)
        {
            return Mathf.Atan2(flatDirection.x, flatDirection.z) * Mathf.Rad2Deg;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private void AcquirePlayer()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null && gameManager.PlayerVehicle != null)
            {
                playerController = gameManager.PlayerVehicle;
                playerTransform = playerController.transform;
            }
            else
            {
                playerController = null;
                playerTransform = null;
            }
        }

        private void FindMuzzle()
        {
            Transform muzzle = transform.Find("Muzzle");
            if (muzzle == null)
            {
                muzzle = transform.Find("MuzzlePoint");
            }
            if (muzzle == null)
            {
                muzzle = transform.Find("MuzzleR");
            }
            if (muzzle == null)
            {
                muzzle = transform.Find("Gun");
            }
            muzzleTransform = muzzle;
        }

        private Vector3 MuzzlePosition()
        {
            if (muzzleTransform != null)
            {
                return muzzleTransform.position;
            }

            return transform.position + transform.forward * 2.2f + Vector3.up * 1.2f;
        }

        private void BuildMarker()
        {
            // Height: just above the roofline, from the root collider.
            BoxCollider box = GetComponent<BoxCollider>();
            if (box != null)
            {
                markerHeight = box.center.y + box.size.y * 0.5f + 1.2f;
            }

            markerObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            markerObject.name = "NpcMarker";
            Collider markerCollider = markerObject.GetComponent<Collider>();
            if (markerCollider != null)
            {
                Destroy(markerCollider);
            }

            markerObject.transform.SetParent(transform, false);
            markerObject.transform.localPosition = new Vector3(0f, markerHeight, 0f);
            markerObject.transform.localScale = new Vector3(0.64f, 0.64f, 0.64f);
            markerBaseScale = 1f;
            markerRenderer = markerObject.GetComponent<Renderer>();

            Shader markerShader = RaiderAI.FindEffectShader();
            if (markerShader != null && markerRenderer != null)
            {
                markerMaterial = new Material(markerShader);
                RaiderAI.SetFlatColor(markerMaterial, new Color(0.1f, 0.85f, 1f));
                markerRenderer.material = markerMaterial;
            }
        }

        private void SetMarkerHostile()
        {
            if (markerMaterial != null)
            {
                RaiderAI.SetFlatColor(markerMaterial, new Color(1f, 0.15f, 0.1f));
            }
        }

        private void UpdateMarker(float dt)
        {
            if (markerObject == null)
            {
                return;
            }

            // Gentle bob; hostile markers also pulse so they are
            // unmissable at a glance.
            float bob = Mathf.Sin(Time.time * 2f) * MarkerBobAmplitude;
            markerObject.transform.localPosition = new Vector3(0f, markerHeight + bob, 0f);
            float pulse = IsHostile
                ? 1f + 0.25f * Mathf.Sin(Time.time * 6f)
                : 1f;
            markerObject.transform.localScale = Vector3.one * 0.64f * markerBaseScale * pulse;
        }

        private void BuildLightBar()
        {
            // Roofline from the root collider; the bar sits on the roof.
            BoxCollider box = GetComponent<BoxCollider>();
            float roofY = box != null
                ? box.center.y + box.size.y * 0.5f
                : 1.2f;

            Shader lightShader = RaiderAI.FindEffectShader();
            if (lightShader == null)
            {
                return;
            }

            GameObject bar = new GameObject("LightBar");
            bar.transform.SetParent(transform, false);
            bar.transform.localPosition = new Vector3(0f, roofY + 0.06f, 0.2f);

            GameObject baseBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseBox.name = "LightBarBase";
            Collider baseCollider = baseBox.GetComponent<Collider>();
            if (baseCollider != null)
            {
                Destroy(baseCollider);
            }
            baseBox.transform.SetParent(bar.transform, false);
            baseBox.transform.localPosition = Vector3.zero;
            baseBox.transform.localScale = new Vector3(0.9f, 0.1f, 0.3f);
            Renderer baseRenderer = baseBox.GetComponent<Renderer>();
            if (baseRenderer != null)
            {
                Material baseMaterial = new Material(lightShader);
                RaiderAI.SetFlatColor(baseMaterial, new Color(0.05f, 0.05f, 0.06f));
                baseRenderer.material = baseMaterial;
            }

            redLensRenderer = BuildLens(bar, "LightRed", -0.22f, lightShader);
            blueLensRenderer = BuildLens(bar, "LightBlue", 0.22f, lightShader);
            if (redLensRenderer != null)
            {
                redLensMaterial = redLensRenderer.material;
            }
            if (blueLensRenderer != null)
            {
                blueLensMaterial = blueLensRenderer.material;
            }
        }

        private Renderer BuildLens(GameObject parent, string name, float x, Shader shader)
        {
            GameObject lens = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lens.name = name;
            Collider lensCollider = lens.GetComponent<Collider>();
            if (lensCollider != null)
            {
                Destroy(lensCollider);
            }
            lens.transform.SetParent(parent.transform, false);
            lens.transform.localPosition = new Vector3(x, 0.02f, 0f);
            lens.transform.localScale = new Vector3(0.38f, 0.12f, 0.32f);
            Renderer lensRenderer = lens.GetComponent<Renderer>();
            if (lensRenderer != null)
            {
                Material lensMaterial = new Material(shader);
                RaiderAI.SetFlatColor(lensMaterial, new Color(0.25f, 0.02f, 0.02f));
                lensRenderer.material = lensMaterial;
            }
            return lensRenderer;
        }

        private void UpdateLights(float dt)
        {
            if (redLensMaterial == null || blueLensMaterial == null)
            {
                return;
            }

            lightTimer += dt;
            if (lightTimer >= LightFlashInterval)
            {
                lightTimer -= LightFlashInterval;
                lightsRedOn = !lightsRedOn;
            }

            RaiderAI.SetFlatColor(redLensMaterial,
                lightsRedOn ? new Color(1f, 0.1f, 0.1f) : new Color(0.25f, 0.02f, 0.02f));
            RaiderAI.SetFlatColor(blueLensMaterial,
                lightsRedOn ? new Color(0.02f, 0.05f, 0.25f) : new Color(0.15f, 0.35f, 1f));
        }

        private void BuildTracer()
        {
            GameObject tracerObject = new GameObject("NpcTracer");
            tracerObject.transform.SetParent(transform, false);
            tracer = tracerObject.AddComponent<LineRenderer>();
            tracer.positionCount = 2;
            tracer.startWidth = 0.08f;
            tracer.endWidth = 0.08f;
            tracer.useWorldSpace = true;
            tracer.enabled = false;

            Shader tracerShader = RaiderAI.FindEffectShader();
            if (tracerShader != null)
            {
                tracerMaterial = new Material(tracerShader);
                RaiderAI.SetFlatColor(tracerMaterial, tracerColor);
                tracer.material = tracerMaterial;
            }
        }

        private void BuildMuzzleFlash()
        {
            muzzleFlashObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
            muzzleFlashObject.name = "MuzzleFlash";
            Collider flashCollider = muzzleFlashObject.GetComponent<Collider>();
            if (flashCollider != null)
            {
                Destroy(flashCollider);
            }

            muzzleFlashObject.transform.SetParent(
                muzzleTransform != null ? muzzleTransform : transform, false);
            if (muzzleTransform != null)
            {
                muzzleFlashObject.transform.localPosition = Vector3.zero;
            }
            else
            {
                muzzleFlashObject.transform.localPosition = new Vector3(0f, 1.2f, 2.2f);
            }

            muzzleFlashObject.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);
            muzzleFlashRenderer = muzzleFlashObject.GetComponent<Renderer>();

            Shader flashShader = RaiderAI.FindEffectShader();
            if (flashShader != null && muzzleFlashRenderer != null)
            {
                Material flashMaterial = new Material(flashShader);
                RaiderAI.SetFlatColor(flashMaterial, new Color(1f, 0.85f, 0.3f));
                muzzleFlashRenderer.material = flashMaterial;
            }

            muzzleFlashObject.SetActive(false);
        }

        private void ShowTracer(Vector3 from, Vector3 to)
        {
            if (tracer == null)
            {
                return;
            }

            // Build #462 (Jesse): short consecutive bursts,
            // not one long solid line -- faction colour kept,
            // core whitened like the player's bolts.
            ShotStyle style = WeaponShotStyles.Enemy;
            style.Core = Color.Lerp(tracerColor, Color.white,
                0.55f);
            style.Glow = tracerColor;
            if (IsBlackHoleAlien)
            {
                // Build #516 (Jesse): purple energy plasma
                // blasts — fat purple plasma spheres with a
                // pale violet core, not thin bolts.
                style = new ShotStyle(ShotVisualKind.Sphere,
                    new Color(0.88f, 0.72f, 1f),
                    BlackHolePlasmaColor, 0.17f, 0.55f);
                style.BurstCount = 3;
                style.SegmentMetres = 16f;
                style.GapMetres = 12f;
                style.TravelSec = 0.30f;
            }
            tracerFrom = from;
            tracerTo = to;
            tracerStyle = style;
            tracerHold = Mathf.Max(0.08f, style.TravelSec);
            if (tracerMaterial != null)
            {
                RaiderAI.SetFlatColor(tracerMaterial, style.Core);
                if (tracerMaterial.HasProperty("_BaseMap"))
                {
                    tracerMaterial.SetTexture("_BaseMap",
                        WeaponShotStyles.SoftTexture());
                }
            }
            WeaponShotStyles.Apply(tracer, null, from, to, style,
                0f);
            tracerTimer = tracerHold;
        }

        private void ShowMuzzleFlash()
        {
            if (muzzleFlashObject == null)
            {
                return;
            }

            muzzleFlashObject.SetActive(true);
            flashTimer = 0.05f;
        }

        // Laser shots never linger (Jesse 2026-12-25): a
        // previous shot must not stay on screen in space.
        // ClearShotEffects kills the tracer + muzzle flash
        // outright (death / disable); DecayEffects runs
        // before every early return in Update so the timers
        // can never freeze with a line still drawn.
        private void ClearShotEffects()
        {
            tracerTimer = 0f;
            flashTimer = 0f;
            if (tracer != null)
            {
                tracer.enabled = false;
            }
            if (muzzleFlashObject != null)
            {
                muzzleFlashObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            ClearShotEffects();
        }

        private void DecayEffects(float dt)
        {
            if (tracerTimer > 0f)
            {
                tracerTimer -= dt;
                // Build #462: slide the burst train.
                if (tracerStyle.BurstCount > 0
                    && tracerHold > 0f && tracerTimer > 0f
                    && tracer != null)
                {
                    WeaponShotStyles.Apply(tracer, null,
                        tracerFrom, tracerTo, tracerStyle,
                        1f - tracerTimer / tracerHold);
                }
                if (tracerTimer <= 0f && tracer != null)
                {
                    tracer.enabled = false;
                }
            }

            if (flashTimer > 0f)
            {
                flashTimer -= dt;
                if (flashTimer <= 0f && muzzleFlashObject != null)
                {
                    muzzleFlashObject.SetActive(false);
                }
            }
        }
    }
}
