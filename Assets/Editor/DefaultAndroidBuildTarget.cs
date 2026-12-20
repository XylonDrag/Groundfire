// Groundfire: make a fresh clone open with Android as the active build
// target, so Jesse does not have to switch from Windows by hand after
// every clone.
//
// Unity stores the active build target per-user in
// Library/EditorUserBuildSettings.asset, NOT in ProjectSettings or
// EditorBuildSettings.asset, and Library/ is not committed to git. A fresh
// clone therefore defaults to the host OS (Windows standalone).
//
// This runs once per clone: the first time the project opens, if the
// active target is not Android it switches to Android and writes a marker
// file in Library/. Once the marker exists it never touches the target
// again, so switching to Windows on purpose afterwards is respected.
// Deleting the marker (or the whole Library folder) re-arms the one-time
// switch. Batch mode (CI/headless builds) is left alone: the build
// pipeline sets its own target there.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class DefaultAndroidBuildTarget
{
    private const string MarkerFileName = "GroundfireDefaultAndroidTarget.txt";

    static DefaultAndroidBuildTarget()
    {
        // Defer until the editor has finished loading/importing; switching
        // the build target triggers a reimport and must not run mid-load.
        EditorApplication.delayCall += ApplyOnce;
    }

    private static string MarkerPath
    {
        get
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return Path.Combine(projectRoot, "Library", MarkerFileName);
        }
    }

    private static void ApplyOnce()
    {
        if (Application.isBatchMode)
            return;
        if (File.Exists(MarkerPath))
            return;

        if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
        {
            WriteMarker();
            return;
        }

        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
        {
            // Android module not installed in this Unity: warn once per open
            // and retry next time (no marker), so installing the module
            // later still gets the one-time switch.
            Debug.LogWarning("[Groundfire] Active build target is " +
                EditorUserBuildSettings.activeBuildTarget +
                " but Android Build Support is not installed in this Unity " +
                "editor, so it cannot be switched to Android automatically. " +
                "Install Android Build Support via Unity Hub, then reopen " +
                "the project.");
            return;
        }

        Debug.Log("[Groundfire] Fresh clone: switching active build target from " +
            EditorUserBuildSettings.activeBuildTarget +
            " to Android (one time; delete Library/" + MarkerFileName +
            " to re-arm).");
        if (EditorUserBuildSettings.SwitchActiveBuildTarget(
                BuildTargetGroup.Android, BuildTarget.Android))
        {
            WriteMarker();
        }
        else
        {
            Debug.LogWarning("[Groundfire] Switching the active build target " +
                "to Android failed; it will be retried next time the " +
                "project opens.");
        }
    }

    private static void WriteMarker()
    {
        try
        {
            string dir = Path.GetDirectoryName(MarkerPath);
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(MarkerPath,
                "Groundfire one-time default-Android-target switch applied " +
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") +
                ". Delete this file to re-arm it." + Environment.NewLine);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Groundfire] Could not write " + MarkerPath +
                ": " + e.Message);
        }
    }
}
