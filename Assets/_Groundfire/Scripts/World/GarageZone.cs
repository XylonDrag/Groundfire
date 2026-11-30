// Groundfire — garage trigger zone (DESIGN.md §1, §3).
// Created at runtime by TownBuilder, one per town, beside the road
// (right of the arriving road since the 2026-11-29 cities rework),
// and by OceanBuilder / JumpGateSystem for the stations.
// Driving in shows the prompt; INTERACT (touch) opens the garage
// and autosaves.
//
// 2026-11-30 (Jesse): docking autosaves to the DEDICATED autosave
// file (groundfire_save_autosave.json) via
// GameManager.AutosaveGame() — never to slots 1–15. This Update is
// the ONE hook for all 7 garages/stations (3 towns + oil rig + sky
// station + water station + space dock): every zone runs this same
// code, so no per-station hook is needed — and autopilot arrival
// is covered too, because arrival only disengages the autopilot
// inside the zone and the player still taps INTERACT to dock.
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
                promptTimer = 0f;
                ShowPrompt();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (IsPlayerVehicle(other))
            {
                playerInside = false;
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
            if (InputProvider.InteractPressed)
            {
                if (GarageUI.Instance != null)
                {
                    GarageUI.Instance.OpenGarage(town);
                    // 2026-11-30 (Jesse): the Space Commander docking
                    // voice line — "Ground crew is ready. Welcome
                    // home!" — once per dock, in every hangar. This
                    // Update is the one dock hook for all 7 garages,
                    // and InteractPressed is single-consume, so the
                    // line plays exactly once per dock.
                    AudioManager.PlayWelcomeHome();
                }
                if (GameManager.Instance != null)
                {
                    // Dock: autosave to the dedicated autosave file
                    // ONLY — this must never write to slots 1–15.
                    GameManager.Instance.AutosaveGame();
                }
            }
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
                ? "Tap INTERACT — Enter Garage"
                : "Press E — Enter Garage (editor)";
            HUD.Instance.ShowMessage(prompt, 1.1f);
        }
    }
}
