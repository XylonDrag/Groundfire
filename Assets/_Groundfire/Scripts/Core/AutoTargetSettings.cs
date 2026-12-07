using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Auto-target toggles (2026-12-07, Jesse, build #206: "allow
    /// these to auto target, whatever is in their crosshairs
    /// including asteroids, NPCs, anything" — "Make it a toggle
    /// they can turn it on or off" — "i want a separate auto
    /// target for destination and a separate one for mining
    /// asteroids"). Two INDEPENDENT toggles, each on/off on its
    /// own, in Options (the MUSIC pattern, build #177): persisted
    /// in PlayerPrefs the moment they change, applied live, no
    /// restart. Both default ON — Jesse asked for the feature;
    /// the toggles are the off-switch.
    ///
    /// DESTINATION: when ON, the weapons auto-target the current
    /// destination / lock target — whatever the TARGET readout
    /// shows. Turrets take the locked NPC as a candidate in their
    /// nearest-target scan (even when neutral — the player locked
    /// it on purpose); the main guns' aim assist bends onto a
    /// gate or station lock too. When OFF, the destination is
    /// never an auto-target: turrets go back to nearest hostile
    /// only (2026-11-30, Jesse: "don't have the turrets auto
    /// lock"), and the guns keep only their baseline aim assist
    /// at the locked NPC. A gate / station lock is never followed
    /// by the turrets — there is nothing to damage there — so
    /// with a gate or station locked the turrets fall through to
    /// the hostile scan.
    ///
    /// MINING: when ON, the weapons auto-target asteroids — the
    /// nearest intact rock in the crosshairs (see
    /// NearestAsteroidInArc). Turrets fire at it like any other
    /// target (one hit toward the 3-hit shatter, build #188);
    /// the main guns' aim assist bends onto it. When OFF,
    /// asteroids are never auto-targeted. Both OFF is exactly
    /// today's behaviour (turrets: hostile NPCs only; guns: aim
    /// assist at the locked NPC only).
    ///
    /// What the toggles do NOT do: they add no auto-FIRE. The
    /// main guns never fire on their own — the player still pulls
    /// the trigger, aim assist only bends the shot. The TURRETS
    /// already auto-fire at whatever they acquire (their design
    /// since 2026-11-29: each equipped turret fires automatically
    /// at its fitted weapon's rate); the toggles only change WHAT
    /// they acquire — with MINING on, a turret will shoot a rock
    /// in the crosshairs without the player firing, which is the
    /// point of the mining toggle. Neither toggle changes fire
    /// rates, damage, the 3-hit shatter rule, or the lock cycling
    /// itself.
    /// </summary>
    public static class AutoTargetSettings
    {
        private const string DestinationKey = "Groundfire.AutoTargetDestination";
        private const string MiningKey = "Groundfire.AutoTargetMining";

        /// <summary>Build #206: auto-target the current
        /// destination / lock target. Default ON (1).</summary>
        public static bool Destination
        {
            get { return PlayerPrefs.GetInt(DestinationKey, 1) == 1; }
            set
            {
                PlayerPrefs.SetInt(DestinationKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Build #206: auto-target mining asteroids.
        /// Default ON (1).</summary>
        public static bool Mining
        {
            get { return PlayerPrefs.GetInt(MiningKey, 1) == 1; }
            set
            {
                PlayerPrefs.SetInt(MiningKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>
        /// Build #206: the nearest intact asteroid within
        /// <paramref name="range"/> of <paramref name="origin"/>
        /// and within <paramref name="arcDegrees"/> of
        /// <paramref name="forward"/> — the rock in the crosshairs
        /// — and nearer than <paramref name="maxDist"/> (the
        /// caller's current best target, so the rock competes on
        /// distance with whatever the caller already has). The arc
        /// is the gun's aim-assist angle (VehicleWeapon.
        /// AimAssistMaxAngle, 15°): one definition of "in the
        /// crosshairs" for both weapon systems. Rocks being
        /// drilled are skipped (AsteroidMining.IsDrilling, build
        /// #190): the drill owns that rock, and a turret or
        /// assist shot must not shatter it out from under the
        /// drill. Collapsing / destroyed rocks are skipped.
        /// Rocks in other worlds fall out on range (worlds are
        /// 20,000 m apart; the longest turret range is 6,600 m).
        /// Null when nothing qualifies.
        /// </summary>
        public static Asteroid NearestAsteroidInArc(Vector3 origin, Vector3 forward,
            float range, float arcDegrees, float maxDist)
        {
            Asteroid bestRock = null;
            float bestDist = maxDist;
            List<Asteroid> rocks = Asteroid.All;
            for (int i = 0; i < rocks.Count; i++)
            {
                Asteroid rock = rocks[i];
                if (rock == null || !rock.IsIntact || rock.IsCollapsing)
                {
                    continue;
                }
                if (AsteroidMining.IsDrilling(rock))
                {
                    continue;
                }
                Vector3 toRock = rock.transform.position - origin;
                float dist = toRock.magnitude;
                if (dist < 0.001f || dist > range || dist >= bestDist)
                {
                    continue;
                }
                if (Vector3.Angle(forward, toRock / dist) > arcDegrees)
                {
                    continue;
                }
                bestRock = rock;
                bestDist = dist;
            }
            return bestRock;
        }
    }
}
