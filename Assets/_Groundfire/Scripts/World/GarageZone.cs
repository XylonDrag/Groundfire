// Groundfire — garage trigger zone (DESIGN.md §1, §3).
// Created at runtime by TownBuilder, one per town, beside the road
// (right of the arriving road since the 2026-11-29 cities rework),
// and by OceanBuilder / JumpGateSystem for the stations.
// Driving in shows the prompt; INTERACT (touch) opens the garage
// and autosaves. 2026-11-30 (Jesse): auto-dock — the garage also
// opens by itself when the player arrives by autopilot, or whenever
// the AUTODOCK toggle is on; see ShouldAutoDock / Dock below.
// 2026-12-02 (build #31 — Jesse): flying into a hangar IS intent
// to dock — a player who entered the zone flying auto-docks once
// landed on the pad, toggle or not (same IsReadyToDock gate, so
// the garage never opens mid-air).
//
// 2026-11-30 (Jesse): docking autosaves to the DEDICATED autosave
// file (groundfire_save_autosave.json) via
// GameManager.AutosaveGame() — never to slots 1–15. This Update is
// the ONE hook for all garages/stations: every zone runs this same
// code, so no per-station hook is needed — and autopilot arrival
// is covered too, because arrival stamps LastAutopilotArrivalTime
// and the zone auto-docks on it (once per entry).
//
// Wiring note: a trigger needs a Rigidbody on one side of the pair, and the
// driving controller (W2) is transform-based with no Rigidbody. This zone
// therefore adds a kinematic Rigidbody to itself in Awake. The player
// vehicle still needs at least one Collider (W2) for the trigger to fire —
// integration check (W6).
using UnityEngine;

namespace Groundfire
{
    public class GarageZone : MonoBehaviour
    {
        [SerializeField] private TownId town;

        public TownId Town
        {
            get { return town; }
            set { town = value; }
        }

        // 2026-11-29: per-zone trigger radius (the stations use
        // smaller zones than the towns' 25 m — rig 20 m, sky/water
        // pads 15 m, so the trigger hugs the deck). Set by
        // OceanBuilder right after AddComponent: Awake has already
        // run by then, so the setter updates the live collider;
        // Start re-applies in case the order ever differs.
        private float radiusOverride = -1f;

        public float Radius
        {
            get { return radiusOverride > 0f ? radiusOverride : WorldData.GarageRadius; }
            set
            {
                radiusOverride = value;
                SphereCollider existing = GetComponent<SphereCollider>();
                if (existing != null)
                {
                    existing.radius = value;
                }
            }
        }

        private bool playerInside;
        private float promptTimer;

        // 2026-11-30 (Jesse): auto-dock — true once this zone has
        // auto-docked the player on this entry, so closing the
        // garage while still standing in the zone does not re-open
        // it at once. Reset on exit; a manual INTERACT tap still
        // works after an auto-dock. The autopilot-arrival window
        // below is 10 s: arrival can fire while the vehicle is
        // still descending onto the pad, and the zone trigger only
        // fires once it is inside the sphere.
        private bool autoDockedThisEntry;
        // 2026-12-02 (build #31 — Jesse): fly-in auto-dock — true
        // when the player ENTERED this zone flying. Landing on the
        // pad afterwards auto-docks regardless of the AUTODOCK
        // toggle: flying into a hangar IS intent to dock. Read by
        // ShouldAutoDock (after the IsReadyToDock gate, so the
        // garage never opens mid-air). Reset on exit, like
        // autoDockedThisEntry; a takeoff inside the zone never
        // sets it (no re-entry, no fly-in).
        private bool enteredFlying;
        private const float AutopilotArrivalWindowSeconds = 10f;

        private void Awake()
        {
            SphereCollider collider = GetComponent<SphereCollider>();
            if (collider == null)
            {
                collider = gameObject.AddComponent<SphereCollider>();
            }
            collider.isTrigger = true;
            collider.radius = Radius;
            // Kinematic Rigidbody so OnTriggerEnter fires without the
            // (transform-based, Rigidbody-free) player vehicle needing one.
            Rigidbody body = GetComponent<Rigidbody>();
            if (body == null)
            {
                body = gameObject.AddComponent<Rigidbody>();
            }
            body.isKinematic = true;
            body.useGravity = false;
        }

        private void Start()
        {
            SphereCollider collider = GetComponent<SphereCollider>();
            if (collider != null)
            {
                collider.radius = Radius;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsPlayerVehicle(other))
            {
                playerInside = true;
                autoDockedThisEntry = false;
                // 2026-12-02 (build #31 — Jesse): fly-in auto-dock
                // — remember whether the player flew in (see the
                // enteredFlying field). Driving / diving entries
                // leave it false, so their rules are unchanged.
                VehicleController controller = GameManager.Instance != null
                    ? GameManager.Instance.PlayerVehicle : null;
                enteredFlying = controller != null && controller.IsFlying;
                promptTimer = 0f;
                ShowPrompt();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (IsPlayerVehicle(other))
            {
                playerInside = false;
                autoDockedThisEntry = false;
                enteredFlying = false;
            }
        }

        private void Update()
        {
            if (!playerInside)
            {
                return;
            }
            // W6 integration fix: never consume the INTERACT tap while a
            // story dialogue is showing — that tap is the dialogue-advance
            // tap (DialogueUI consumes the same single-consume flag, and
            // whichever Update runs first would win the race). Without
            // this, advancing dialogue inside a garage zone could open
            // the garage mid-dialogue.
            if (DialogueUI.IsDialogueOpen)
            {
                return;
            }
            promptTimer -= Time.deltaTime;
            if (promptTimer <= 0f)
            {
                ShowPrompt();
                promptTimer = 1f;
            }
            // 2026-11-30 (Jesse): auto-dock — the garage opens by
            // itself when the player arrives by autopilot, or
            // whenever the AUTODOCK toggle is on and the player
            // drives into any station. Same dock as the INTERACT
            // tap below. Guarded to once per zone entry (see
            // autoDockedThisEntry), and never while the garage is
            // already open.
            if (!autoDockedThisEntry
                && (GarageUI.Instance == null || !GarageUI.Instance.IsOpen)
                && ShouldAutoDock())
            {
                autoDockedThisEntry = true;
                VehicleController controller = GameManager.Instance != null
                    ? GameManager.Instance.PlayerVehicle : null;
                if (controller != null)
                {
                    controller.ConsumeAutopilotArrival();
                }
                Dock();
                return;
            }
            if (InputProvider.InteractPressed)
            {
                Dock();
            }
        }

        /// <summary>
        /// 2026-11-30 (Jesse): the one dock action for this zone —
        /// opens the garage, plays the Space Commander docking
        /// line once, and autosaves to the dedicated autosave file
        /// ONLY (never to slots 1–15). Called by the INTERACT tap
        /// and by the auto-dock above; exactly once per dock.
        /// </summary>
        private void Dock()
        {
            if (GarageUI.Instance != null)
            {
                GarageUI.Instance.OpenGarage(town);
                AudioManager.PlayWelcomeHome();
            }
            if (GameManager.Instance != null)
            {
                GameManager.Instance.AutosaveGame();
            }
        }

        /// <summary>
        /// 2026-12-01 (Jesse): DOCK button — the same dock as
        /// INTERACT / auto-dock, called directly when the player
        /// taps DOCK while already inside this zone. Marks the
        /// entry docked, so closing the garage while still
        /// standing in the zone does not re-open it at once (the
        /// auto-dock path's rule — INTERACT leaves the flag
        /// clear).
        /// </summary>
        public void DockNow()
        {
            autoDockedThisEntry = true;
            Dock();
        }

        /// <summary>
        /// 2026-11-30 (Jesse): true when this zone should open the
        /// garage by itself — the AUTODOCK toggle is on (any
        /// arrival, manual or autopilot), or the player arrived by
        /// autopilot within the last few seconds (always docks,
        /// toggle or not).
        /// 2026-12-01 (Jesse): either way, the dock waits until the
        /// vehicle is down on the pad with fly off (see
        /// VehicleController.IsReadyToDock) — an autopilot arrival
        /// flies down and lands first, and the toggle no longer
        /// pulls a flying vehicle into the garage mid-air. Diving
        /// and space arrivals have no landing, so they dock as
        /// before. Manual INTERACT docking is untouched.
        /// 2026-12-02 (build #31 — Jesse): flying into a hangar IS
        /// intent to dock — a player who entered this zone flying
        /// auto-docks once landed, toggle or not. The IsReadyToDock
        /// gate above is what makes this safe: a flyer crossing
        /// the zone at altitude never docks (still flying), and
        /// the garage only opens once the vehicle is down on the
        /// pad. Ground entries are unchanged (still toggle-gated).
        /// </summary>
        private bool ShouldAutoDock()
        {
            VehicleController controller = GameManager.Instance != null
                ? GameManager.Instance.PlayerVehicle : null;
            if (controller != null && !controller.IsReadyToDock)
            {
                return false;
            }
            if (enteredFlying)
            {
                return true;
            }
            if (MobileControls.AutoDockEnabled)
            {
                return true;
            }
            if (controller != null && controller.LastAutopilotArrivalTime > 0f
                && Time.time - controller.LastAutopilotArrivalTime < AutopilotArrivalWindowSeconds)
            {
                return true;
            }
            return false;
        }

        private bool IsPlayerVehicle(Collider other)
        {
            if (GameManager.Instance == null || GameManager.Instance.PlayerVehicle == null)
            {
                return false;
            }
            VehicleController controller = other.GetComponentInParent<VehicleController>();
            return controller != null && controller == GameManager.Instance.PlayerVehicle;
        }

        private void ShowPrompt()
        {
            if (HUD.Instance == null)
            {
                return;
            }
            // §10 gives HUD no dedicated prompt method, so the prompt is a
            // short toast refreshed about once a second while inside the zone.
            // Touch is primary; the E key is editor-only (see InputProvider).
            string prompt = InputProvider.UsingTouch
                ? "Tap INTERACT — Enter Hangar"
                : "Press E — Enter Hangar (editor)";
            HUD.Instance.ShowMessage(prompt, 1.1f);
        }
    }
}
