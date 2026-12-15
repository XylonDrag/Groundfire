using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Auto building maneuvering toggle (2026-12-15, Jesse,
    /// build #392 / v384: "Allow the user to turn off and turn
    /// on the auto building maneuvering in the settings").
    /// Persisted in PlayerPrefs the moment it changes, applied
    /// live, no restart. Default ON — the steer-around Jesse
    /// asked for in v381/v382 stays the default; this is the
    /// off-switch.
    ///
    /// ON: manual flying/driving probes ahead for buildings and
    /// steers/deflects around them (VehicleController.
    /// UpdateBuildingAvoidance), exactly as before.
    /// OFF: no auto steer-around at all — no probes, no heading
    /// delta, no velocity deflection; any in-flight avoidance
    /// signal is zeroed the same frame the toggle flips, so the
    /// ship goes where the player points it.
    ///
    /// What OFF does NOT change: the swept GuardBuildingEntry
    /// backstop. Building collision is still off (no thud, no
    /// damage, no speed cut), and the ship still cannot pass
    /// through a building — head-on it stops at the wall skin
    /// and slides tangentially instead of being auto-steered
    /// around it. Autopilot, NPCs, space, diving, the mine and
    /// garage entry were never part of the steer-around and are
    /// untouched either way.
    /// </summary>
    public static class BuildingManeuverSettings
    {
        private const string EnabledKey =
            "Groundfire.AutoBuildingManeuvering";

        private static bool? cached;

        /// <summary>Auto building maneuvering. Default ON (1).</summary>
        public static bool Enabled
        {
            get
            {
                if (!cached.HasValue)
                {
                    cached = PlayerPrefs.GetInt(EnabledKey, 1) == 1;
                }
                return cached.Value;
            }
            set
            {
                cached = value;
                PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }
}
