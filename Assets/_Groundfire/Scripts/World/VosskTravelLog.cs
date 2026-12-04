using System;
using System.IO;
using UnityEngine;

namespace Groundfire
{

// 2026-12-04 (build #105 — Jesse, playing v100: all four
// methods of reaching the Vossk homeworld still fail — "the
// Voskome world says it's building and then you're right back
// to where you were").
//
// Diagnosis (static trace of all four entry methods — gate
// ring, Kahdor homeworld jump, DEST "Vossk Gate" row, Galaxy
// Map tap — through JumpGateSystem, VosskWorld.EnsureBuilt,
// LoadingScreen.RunAsync, GalaxyTravel and
// InterWorldJumpRoutine):
//  * The four methods share exactly one step: the Vossk build
//    (VosskWorld.EnsureBuilt / EnsureBuiltAsync, 17 builders).
//    Its error contract is correct in code (per-step catch,
//    LastBuildError, never throws, s_built only after success)
//    and all four callers refuse with a named toast on failure.
//    No builder, teleport, clamp, trigger, cooldown or theme
//    step shows a static defect that explains a silent
//    "building, then back to Terran" — so the throwing step, if
//    any, only throws on the device, and the only evidence was
//    a single 4 s toast that vanishes. Once it expired, nobody
//    could say which builder threw. That is the gap this file
//    closes: every inter-world travel attempt is now recorded
//    durably (append-only log + last failure in PlayerPrefs),
//    so the next device test is decisive instead of another
//    "it didn't work".
//  * The one jump path #89 did NOT cover: Kahdor's
//    TeleportToDestination ran bare — no try/catch, no
//    rollback, no toast — inside the portal-flight coroutine,
//    which has no finally. A throw there left CurrentWorld
//    already flipped to Vossk with the player still standing
//    in Terran (half-jump, no toast), killed the coroutine
//    before EndJump, and stranded JumpInProgress = true
//    forever, so every later Kahdor tap silently did nothing.
//    KahdorJump now uses the same checked-teleport + rollback
//    + named-toast pattern #89 gave the gate (see
//    TeleportToDestination), and the gate's silent vc == null
//    no-op now throws into its checked lambda instead of
//    reporting success while the player never moved.
//  * Failure toasts on all four paths are 8 s (were 4 s) so
//    the builder + exception can actually be read on a phone.
//
// The log lives next to the saves:
//   <persistentDataPath>/vossk_travel.log
// (same folder Jesse already pulls save exports from —
// Android/data/com.jesse.groundfire/files/). One line per
// attempt: time, method, outcome. The last failure also sits
// in PlayerPrefs (Groundfire.LastVosskTravelFailure) until a
// jump to the same world succeeds. Logging never breaks
// travel: every file / prefs write is guarded.
internal static class VosskTravelLog
{
    public const string LastFailureKey = "Groundfire.LastVosskTravelFailure";
    public const string LastFailureTargetKey = "Groundfire.LastVosskTravelFailureTarget";
    public const string LogFileName = "vossk_travel.log";

    // The last recorded failure ("method — step: error"), or
    // empty when the last travel to that world succeeded.
    public static string LastFailure
    {
        get
        {
            try
            {
                return PlayerPrefs.GetString(LastFailureKey, string.Empty);
            }
            catch (System.Exception)
            {
                return string.Empty;
            }
        }
    }

    public static void RecordBuildFailure(string method, string error)
    {
        RecordFailure(method, "build", error, WorldId.Vossk);
    }

    public static void RecordTeleportFailure(string method, WorldId target, System.Exception e)
    {
        RecordFailure(method, "teleport to " + GalaxyTravel.DisplayName(target),
            LoadingScreen.FormatError(e), target);
    }

    // A successful arrival clears a stored failure for the
    // same target world (a Terran arrival does not clear a
    // Vossk failure — Vossk travel is still broken then).
    public static void RecordArrived(string method, WorldId target)
    {
        string line = Stamp() + " " + method + " arrived " + GalaxyTravel.DisplayName(target);
        AppendLine(line);
        Debug.Log("[VosskTravel] " + line);
        try
        {
            if (PlayerPrefs.GetString(LastFailureTargetKey, string.Empty)
                == GalaxyTravel.DisplayName(target))
            {
                PlayerPrefs.DeleteKey(LastFailureKey);
                PlayerPrefs.DeleteKey(LastFailureTargetKey);
                PlayerPrefs.Save();
            }
        }
        catch (System.Exception)
        {
            // Clearing the stored failure must never break travel.
        }
    }

    private static void RecordFailure(string method, string step, string error, WorldId target)
    {
        string text = method + " " + step + " failed: " + error;
        string line = Stamp() + " " + text;
        AppendLine(line);
        Debug.LogError("[VosskTravel] " + line);
        try
        {
            PlayerPrefs.SetString(LastFailureKey, text);
            PlayerPrefs.SetString(LastFailureTargetKey, GalaxyTravel.DisplayName(target));
            PlayerPrefs.Save();
        }
        catch (System.Exception)
        {
            // Storing the failure must never break travel.
        }
    }

    private static string Stamp()
    {
        return System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    }

    private static void AppendLine(string line)
    {
        try
        {
            string path = Path.Combine(Application.persistentDataPath, LogFileName);
            File.AppendAllText(path, line + "\n");
        }
        catch (System.Exception)
        {
            // The log is a diagnostic, never a travel dependency.
        }
    }
}

} // namespace Groundfire
