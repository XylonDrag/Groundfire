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
        // 2026-12-25 (Jesse): dockable capital ship in space.
        // DockLabel names the hangar (the town stays the space
        // station's twin so stock/storage/saves match it);
        // SpaceOnlyDock zones never prompt or dock from the
        // planet below, even at the same x/z.
        public string DockLabel;
        public bool SpaceOnlyDock;
        // v683 (Jesse): a roaming NPC Terran carrier's dock
        // zone. The carrier crosses the player's path in
        // normal traffic, so flying within dock reach must
        // NOT auto-dock (the static carrier, 650 m from the
        // station, is a deliberate destination and keeps its
        // auto-dock). Landing on the carrier and tapping
        // INTERACT -- or DOCK -- opens its hangar.
        public bool ManualDockOnly;

        // v683 (Jesse): where the last dock happened, so
        // LEAVE departs from the carrier the player actually
        // docked at (a roaming NPC carrier is nowhere near
        // the static carrier centre GarageUI used to assume).
        public static Vector3 LastDockCentre;
        public static string LastDockLabel;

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

        // Build #398 (Jesse: Enterprise docking regardless of
        // size): every dock gate used to measure the vehicle
        // CENTRE against this zone's fixed radius (25 m towns,
        // 15-20 m stations). The Enterprise is 150 m long --
        // half-hull 75 m -- so docking meant threading its
        // centre to within 26 m of the pad, through the hangar
        // shell / station mesh, against the building-steer
        // guard, while the hull collider overlapping the zone
        // trigger from ~100 m out only flashed the prompt
        // before the Update centre-distance re-check cleared
        // the entry. Dock reach is now scale-aware: zone radius
        // + hull allowance. Hulls at or under the threshold
        // (every car / normal ship) get allowance 0 and behave
        // exactly as before; the cap keeps the 7,500 m City
        // Destroyer from docking kilometres out -- its centre
        // must still come within Radius + cap of the pad.
        public const float DockHullThresholdMetres = 10f;
        public const float DockHullAllowanceCapMetres = 110f;

        /// <summary>Build #398: extra dock reach for a hull --
        /// hull radius past the small-vehicle threshold, capped.
        /// Enterprise (75 m): +65 m. 300 m hull: +110 m (cap).
        /// Car (3.4 m): 0.</summary>
        public static float DockAllowanceFor(VehicleController controller)
        {
            if (controller == null)
            {
                return 0f;
            }
            return Mathf.Clamp(
                controller.HullRadius - DockHullThresholdMetres,
                0f, DockHullAllowanceCapMetres);
        }

        /// <summary>Build #398: allowance for whoever is
        /// flying now -- the hangar-environment proximity
        /// pollers (sky/water/mine/moon pads) read this so a
        /// large hull docked at its effective radius still gets
        /// the right hangar outside view.</summary>
        public static float DockAllowanceForCurrentPlayer()
        {
            return DockAllowanceFor(GameManager.Instance != null
                ? GameManager.Instance.PlayerVehicle : null);
        }

        // Build #411 (Jesse 2026-12-18): dock from any side of
        // a ground hangar. The shelter is 30.6 x 45.9 m, set
        // back 12 m, so its back wall lands 27.3 m behind the
        // pad centre and its back corners 31.3 m out -- both
        // OUTSIDE the towns' 25 m zone. A ship that came in
        // behind the hangar and got close to the wall was
        // never inside the zone: no prompt, no auto-dock, and
        // the DOCK in-place / autopilot capture radius (this
        // same EffectiveRadiusFor) could not be reached
        // through the shelter either. Ground drive-to garages
        // therefore get a proximity floor that clears the
        // whole footprint with room to spare: close to the
        // hangar at any area -- front, sides, back, corners --
        // is inside dock reach. Space / sky / water / mine
        // zones keep their own radii exactly.
        public const float GroundHangarDockRadiusMetres = 45f;

        // IsDriveToGarage allocates (GroundTownsFor builds an
        // array) and EffectiveRadiusFor runs per zone per
        // frame in the distance-entry check, so the answer is
        // cached against the town it was computed for.
        private TownId driveToGarageCachedTown;
        private bool driveToGarageCached;
        private bool driveToGarageCacheValid;

        private bool IsGroundHangarZone
        {
            get
            {
                if (!driveToGarageCacheValid
                    || driveToGarageCachedTown != town)
                {
                    driveToGarageCachedTown = town;
                    driveToGarageCached = IsDriveToGarage;
                    driveToGarageCacheValid = true;
                }
                return driveToGarageCached;
            }
        }

        /// <summary>Build #398: this zone's dock reach for a
        /// vehicle -- prompt, INTERACT, auto-dock, DOCK
        /// in-place, autopilot capture and the collision
        /// safe-zone all share it, so a large hull docks at the
        /// same hull-edge distance a small one does. Build
        /// #411: ground hangars floor at
        /// GroundHangarDockRadiusMetres so any side of the
        /// shelter is in reach (see above).</summary>
        public float EffectiveRadiusFor(VehicleController controller)
        {
            float radius = Radius;
            if (IsGroundHangarZone
                && radius < GroundHangarDockRadiusMetres)
            {
                radius = GroundHangarDockRadiusMetres;
            }
            return radius + DockAllowanceFor(controller);
        }

        // 2026-12-26 (Jesse): pressing DOCK left the vehicle
        // sitting just outside the garage instead of going
        // inside and docking. Cause: the autopilot capture
        // radius reused EffectiveRadiusFor -- the 45 m ground-
        // hangar dock REACH floor above -- so the route
        // "arrived" 45 m from the pad centre, well outside
        // the shelter (door face 7 m out, back wall 27 m),
        // and the in-place DOCK check opened the garage from
        // out there too. Dock reach (prompt / INTERACT /
        // auto-dock entry / safe zone) stays 45 m; the
        // CAPTURE radius -- how close the route must bring
        // the vehicle centre to the pad before arrival, and
        // how close DOCK counts as already inside -- is the
        // pad itself: 5 m for a ground hangar (centre inside
        // the shelter, past the door face), 25 m for a
        // dockable capital (carrier / battleship zones carry
        // 140 / 75 m prompt radii, but the ship should fly
        // in to the hull centre, not stop outside it), and
        // the zone radius everywhere else (sky / water pads
        // 15 m, rig 20 m, space station 25 m -- already on /
        // inside the destination). The hull allowance still
        // applies on top, so a hull too large to fit inside
        // captures at hull-edge distance as before.
        public const float GroundHangarCaptureRadiusMetres = 5f;
        public const float CapitalCaptureRadiusMetres = 25f;
        // 2026-12-26 (Jesse): docking at an oil rig must dock
        // AT the rig, not plunge below the water. The rig zone
        // radius is 20 m -- a sphere that reaches below the
        // deck and off its edge -- so capture (autopilot
        // arrival / DOCK in-place) is tightened to the deck
        // centre: the route brings the vehicle onto the deck
        // itself before arrival docks it. Dock reach (prompt /
        // INTERACT / safe zone) stays the full zone radius.
        public const float OilRigCaptureRadiusMetres = 8f;

        private bool IsOilRigZone
        {
            get
            {
                return town.ToString().Contains("OilRig")
                    || (WorldData.IsGenericTown(town)
                        && WorldData.GenericTownSlot(town) == 3);
            }
        }

        /// <summary>2026-12-26 (Jesse): autopilot capture /
        /// DOCK in-place radius -- the vehicle goes INSIDE
        /// the hangar / garage before arrival docks it (see
        /// above). EffectiveRadiusFor remains the dock reach
        /// for prompt / entry / safe zone.</summary>
        public float CaptureRadiusFor(VehicleController controller)
        {
            float radius = IsGroundHangarZone
                ? GroundHangarCaptureRadiusMetres
                : IsOilRigZone
                    ? Mathf.Min(Radius, OilRigCaptureRadiusMetres)
                    : SpaceOnlyDock
                        ? Mathf.Min(Radius, CapitalCaptureRadiusMetres)
                        : Radius;
            return radius + DockAllowanceFor(controller);
        }

        // 2026-12-03 (build #81, Jesse): "When the user docks at
        // the hangar, there should be no collision and no collision
        // sound." The garage-open gate in VehicleController.
        // ResolveCollisions does not cover the docking approach —
        // the garage is still closed while the player drives /
        // flies in, lands on the pad, and waits for INTERACT or
        // auto-dock — so the hangar shell and any NPC ship inside
        // the zone could still shove the player, play the thud,
        // and tick collision damage. This counter tracks whether
        // the player is inside ANY garage zone, so the collision
        // gate can cover the whole docking window, not just the
        // open garage. Maintained by OnTriggerEnter / Exit with a
        // per-frame distance re-check in Update (see below), so a
        // missed exit — OnTriggerExit never fires on a teleport —
        // can never leave the suppression stuck on.
        private static int playerInsideZoneCount;

        /// <summary>Build #81: true while the player vehicle is
        /// inside any garage zone sphere (25 m towns, 15–20 m
        /// stations) — the docking window, garage open or not.
        /// Read by VehicleController.ResolveCollisions to make the
        /// hangar a safe zone: no push-out, no thud, no collision
        /// damage while inside. False the moment the player leaves
        /// every zone, so collisions resume exactly as before
        /// outside the hangar.</summary>
        public static bool PlayerInsideAnyZone
        {
            get { return playerInsideZoneCount > 0; }
        }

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
        // Build #363 (Jesse): Kaamo dock lock — true once this
        // entry has shown the outpost refusal for an auto-dock
        // attempt, so a locked zone does not re-toast every frame
        // while the player holds inside it. Reset on enter/exit
        // like autoDockedThisEntry. The 1 s prompt refresh keeps
        // the reason on screen while inside (ShowPrompt).
        private bool dockLockRefusedThisEntry;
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
            if (SpaceOnlyDock && !JumpGateSystem.IsInSpace)
            {
                return;
            }
            if (!IsPlayerVehicle(other) || playerInside)
            {
                return;
            }
            VehicleController controller = GameManager.Instance.PlayerVehicle;
            // Build #398: a large hull's collider overlaps this
            // trigger long before its centre is in dock reach
            // (Enterprise from ~100 m out, City Destroyer from
            // anywhere) -- entering on overlap alone flashed the
            // prompt and armed the safe zone kilometres early.
            // Entry is centre-in-effective-radius, here and in
            // the Update distance entry below; the trigger is
            // now just one of two ways to notice it.
            if (Vector3.Distance(controller.transform.position,
                    transform.position)
                > EffectiveRadiusFor(controller) + 1f)
            {
                return;
            }
            EnterZone(controller);
        }

        /// <summary>Build #398: the one zone-entry action --
        /// counter, per-entry flags, fly-in memory, prompt.
        /// Called by OnTriggerEnter and by the Update distance
        /// entry (teleport / spawn / hull-overlap-first
        /// approaches the trigger alone would miss).</summary>
        private void EnterZone(VehicleController controller)
        {
            // Build #81: count the entry once — a duplicate
            // enter without an exit must not double-count, or
            // the exit would leave the counter stuck above 0.
            if (!playerInside)
            {
                playerInsideZoneCount++;
            }
            playerInside = true;
            autoDockedThisEntry = false;
            // 2026-12-02 (build #31 — Jesse): fly-in auto-dock
            // — remember whether the player flew in (see the
            // enteredFlying field). Driving / diving entries
            // leave it false, so their rules are unchanged.
            enteredFlying = controller != null && controller.IsFlying;
            dockLockRefusedThisEntry = false;
            promptTimer = 0f;
            ShowPrompt();
        }

        // v683 (Jesse): a roaming carrier's zone is destroyed
        // with the carrier (despawn / death / world clear).
        // Without this, a player inside it at that moment
        // would leave playerInsideZoneCount stuck above 0 --
        // the collision safe zone on forever.
        private void OnDestroy()
        {
            ClearPlayerInside();
            if (dockingVoicesPlayedForZone == this)
            {
                dockingVoicesPlayedForZone = null;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (IsPlayerVehicle(other))
            {
                ClearPlayerInside();
            }
        }

        /// <summary>Build #81: clears this zone's player-inside
        /// state — the flags and the shared zone counter, exactly
        /// once. Called by OnTriggerExit and by the Update
        /// distance re-check below.</summary>
        private void ClearPlayerInside()
        {
            if (!playerInside)
            {
                return;
            }
            playerInside = false;
            autoDockedThisEntry = false;
            enteredFlying = false;
            dockLockRefusedThisEntry = false;
            if (playerInsideZoneCount > 0)
            {
                playerInsideZoneCount--;
            }
        }

        private void Update()
        {
            // 2026-12-26 (Jesse): drop a pending DOCK-button
            // voice play once its dock route is no longer
            // live -- autopilot off (cancelled / taken over
            // / route ended without docking), player not
            // inside this zone and the hangar closed -- so
            // the next manual dock here plays its voices
            // on arrival as before. The 10 s grace covers
            // the engage frame itself.
            if (dockingVoicesPlayedForZone == this
                && Time.realtimeSinceStartup
                    - dockingVoicesPlayedAtRealtime > 10f
                && (GarageUI.Instance == null
                    || !GarageUI.Instance.IsOpen)
                && !playerInside)
            {
                VehicleController pendingVehicle =
                    GameManager.Instance != null
                        ? GameManager.Instance.PlayerVehicle
                        : null;
                if (pendingVehicle == null
                    || !pendingVehicle.IsAutopilotActive)
                {
                    dockingVoicesPlayedForZone = null;
                }
            }
            // 2026-12-25 (Jesse: Void space gate keeps taking
            // him to the sky station instead of space): the
            // planet space gate sits 100 m directly above the
            // sky station pad, inside a large hull's dock
            // allowance (15 m zone + up to 110 m). While the
            // player is up at the gate, the sky station must
            // not prompt, auto-dock or consume INTERACT --
            // the gate has priority. Landing on the pad
            // (well below gate height) docks as before.
            if (!JumpGateSystem.IsInSpace
                && GameManager.Instance != null
                && GameManager.Instance.PlayerVehicle != null)
            {
                Vector3 gatePos = JumpGateSystem.GroundGatePositionFor(
                    GameManager.CurrentWorld);
                Vector3 playerPos = GameManager.Instance
                    .PlayerVehicle.transform.position;
                if (Mathf.Abs(transform.position.x - gatePos.x) < 1f
                    && Mathf.Abs(transform.position.z - gatePos.z) < 1f
                    && transform.position.y < gatePos.y - 40f
                    && (playerPos - gatePos).sqrMagnitude <= 45f * 45f
                    && playerPos.y > transform.position.y + 40f)
                {
                    ClearPlayerInside();
                    return;
                }
            }
            if (SpaceOnlyDock && !JumpGateSystem.IsInSpace)
            {
                ClearPlayerInside();
                return;
            }
            if (!playerInside)
            {
                // Build #398: distance entry. The trigger alone
                // cannot be trusted for large hulls (overlap
                // fires far outside dock reach and never
                // re-fires), nor for teleports / spawns inside
                // the zone. Centre within effective radius IS
                // the entry, checked every frame; squared
                // distance keeps the hundreds of zones cheap,
                // and the allowance is 0 for small hulls, so
                // their entry radius is the plain zone radius
                // exactly as before.
                VehicleController entering = GameManager.Instance != null
                    ? GameManager.Instance.PlayerVehicle : null;
                if (entering != null)
                {
                    float reach = EffectiveRadiusFor(entering);
                    if ((entering.transform.position - transform.position)
                            .sqrMagnitude <= reach * reach)
                    {
                        EnterZone(entering);
                    }
                }
                if (!playerInside)
                {
                    return;
                }
            }
            // Build #81: distance re-check — OnTriggerExit never
            // fires on a teleport (see the 2026-12-03 build #60
            // note), so a teleported-out player would leave
            // playerInside stuck true and the hangar a safe zone
            // forever. If the player is now outside this zone's
            // sphere (1 m margin, so a player sitting on the
            // boundary never flaps), clear the entry here. The
            // player vehicle must exist to measure against; with
            // no vehicle yet (scene load) the flag is left alone.
            VehicleController playerVehicle = GameManager.Instance != null
                ? GameManager.Instance.PlayerVehicle : null;
            if (playerVehicle != null
                && Vector3.Distance(playerVehicle.transform.position, transform.position)
                    > EffectiveRadiusFor(playerVehicle) + 1f)
            {
                ClearPlayerInside();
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
                // Build #363 (Jesse): Kaamo dock lock — an autopilot
                // arrival / fly-in / AUTODOCK entry at the Kaamo
                // station is refused while the club has never been
                // owned and pirate outposts remain. The autopilot
                // route has already ended at the dock point, so the
                // ship simply holds there with the refusal on
                // screen — no hangar, no circling. autoDockedThisEntry
                // stays clear, so if the last outpost is destroyed
                // while the player is still inside the zone the
                // auto-dock proceeds on the next frame; leaving and
                // re-entering works as usual.
                if (KaamoDockLocked || VoidBossDockLocked)
                {
                    if (!dockLockRefusedThisEntry)
                    {
                        dockLockRefusedThisEntry = true;
                        ShowDockLockMessage();
                    }
                }
                else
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
            }
            if (InputProvider.InteractPressed)
            {
                Dock();
            }
        }

        /// <summary>Build #363 (Jesse): true only for the Kaamo
        /// Club SPACE station zone. The station twins the ground
        /// town Jackpot (TownId.KaamoJackpot), so the town alone
        /// cannot tell them apart — the zone position can: the
        /// station zone sits exactly on the station dock centre
        /// (SpaceEnvironment), the ground Jackpot pad is on the
        /// planet far below. The dock lock below therefore never
        /// touches the ground town (or any other station/world).</summary>
        public bool IsKaamoStationZone
        {
            get
            {
                return town == TownId.KaamoJackpot
                    && Vector3.Distance(transform.position,
                        StationMaterials.StationDockPositionFor(WorldId.Kaamo)) < 1f;
            }
        }

        /// <summary>Build #499 (Jesse): true only for a generic
        /// world's SPACE station zone (slot-0 town twin at the
        /// station dock centre) — the ground planet town with
        /// the same TownId sits far below and never matches.
        /// Used for Carla's greeting at the Alioth and Kothar
        /// stations.</summary>
        private bool IsCarlaStationZone(WorldId world)
        {
            return town == WorldData.GenericTown(world, 0)
                && Vector3.Distance(transform.position,
                    StationMaterials.StationDockPositionFor(world)) < 1f;
        }

        /// <summary>Build #500 (Jesse): true only for the
        /// Thynome SPACE station zone (ThynomePort twin at
        /// the station dock centre) — the ground Thynome
        /// Port planet town sits far below and never
        /// matches. Carla's shortened "Hi, Lovey."
        /// greeting plays here, station only.</summary>
        private bool IsThynomeStationZone
        {
            get
            {
                return town == TownId.ThynomePort
                    && Vector3.Distance(transform.position,
                        StationMaterials.StationDockPositionFor(WorldId.Thynome)) < 1f;
            }
        }

        /// <summary>Build #363 (Jesse): docking at the Kaamo
        /// station is locked the first time in the game — club
        /// never owned and pirate outposts still standing (see
        /// KaamoPirateOutposts.DockingLocked). Every dock path
        /// funnels through Dock() below (INTERACT, auto-dock,
        /// DOCK button via DockNow), so this one gate covers
        /// manual approach, autopilot arrival and the DOCK
        /// button alike.</summary>
        public bool KaamoDockLocked
        {
            get { return IsKaamoStationZone && KaamoPirateOutposts.DockingLocked; }
        }

        /// <summary>Build #416 (Jesse): Void Boss station
        /// cannot be docked until the boss is defeated.</summary>
        public bool VoidBossDockLocked
        {
            get
            {
                return town == TownId.VoidBossStation
                    && VoidBoss.DockingLocked;
            }
        }

        private void ShowDockLockMessage()
        {
            if (HUD.Instance != null)
            {
                HUD.Instance.ShowMessage(VoidBossDockLocked
                    ? VoidBoss.DockLockMessage
                    : KaamoPirateOutposts.DockLockMessage, 4f);
            }
        }

        /// <summary>
        /// 2026-11-30 (Jesse): the one dock action for this zone —
        /// opens the garage, plays the Space Commander docking
        /// line once, and autosaves to the dedicated autosave file
        /// ONLY (never to slots 1–15). Called by the INTERACT tap
        /// and by the auto-dock above; exactly once per dock.
        /// </summary>
        private bool Dock()
        {
            if (SpaceOnlyDock && !JumpGateSystem.IsInSpace)
            {
                return false;
            }
            // Build #363 (Jesse): first-time Kaamo dock lock —
            // refused with the reason on screen; no hangar, no
            // autosave. False lets callers avoid marking the entry
            // docked / toasting DOCKED for a dock that never
            // happened.
            if (KaamoDockLocked || VoidBossDockLocked)
            {
                ShowDockLockMessage();
                return false;
            }
            // 2026-12-26 (Jesse): voices already played at
            // the DOCK button press for this zone do not
            // play again now the hangar is opening.
            bool dockingVoicesAlreadyPlayed =
                dockingVoicesPlayedForZone == this;
            if (dockingVoicesAlreadyPlayed)
            {
                dockingVoicesPlayedForZone = null;
            }
            // v683 (Jesse): remember this dock's centre/label
            // for the LEAVE departure (roaming carrier).
            LastDockCentre = transform.position;
            LastDockLabel = DockLabel;
            if (GarageUI.Instance != null)
            {
                GarageUI.Instance.OpenGarage(town, DockLabel);
                // Build #490 (Jesse): Carla greets Keith at the
                // Kaamo Club station. Build #499 (Jesse):
                // also at the Alioth and Kothar SPACE stations
                // (Beidan system) — stations only, never the
                // ground planet towns. Build #500 (Jesse):
                // at the Thynome SPACE station she instead
                // says only a shortened "Hi, Lovey."
                // line — station only, not the planet town.
                if (!dockingVoicesAlreadyPlayed)
                {
                    AudioManager.PlayWelcomeHome(IsKaamoStationZone
                        || IsCarlaStationZone(WorldId.Alioth)
                        || IsCarlaStationZone(WorldId.Kothar),
                        IsThynomeStationZone);
                }
            }
            if (GameManager.Instance != null)
            {
                GameManager.Instance.AutosaveGame();
            }
            return true;
        }

        // 2026-12-26 (Jesse): the docking voices play the
        // minute the DOCK button is pressed, not when the
        // hangar opens on arrival. The DOCK paths that
        // engage a route here (TargetLockSystem.
        // DockNearestGarage, MobileControls' drive-to-
        // doorway route) call PlayDockingVoicesAtDockButton
        // as the route engages; Dock() then skips its own
        // play for this zone so the lines never repeat on
        // arrival. The pending play is dropped in Update
        // if the route is cancelled (autopilot off, not
        // inside this zone, hangar closed), so a later
        // manual dock still gets its voices. In-place
        // DOCK / INTERACT already dock the same frame, so
        // their voices are unchanged; DEST / AUTO DOCK /
        // autopilot arrivals keep playing on arrival.
        private static GarageZone dockingVoicesPlayedForZone;
        private static float dockingVoicesPlayedAtRealtime;

        /// <summary>2026-12-26 (Jesse): play this zone's
        /// docking voices now, at the DOCK button press,
        /// with the same greeting rules Dock() applies on
        /// arrival. A dock-locked zone stays silent (the
        /// arrival refusal speaks for itself), and a
        /// repeat DOCK press while this dock is already
        /// pending does not queue the lines again.
        /// </summary>
        public void PlayDockingVoicesAtDockButton()
        {
            if (dockingVoicesPlayedForZone == this)
            {
                return;
            }
            if (KaamoDockLocked || VoidBossDockLocked)
            {
                return;
            }
            dockingVoicesPlayedForZone = this;
            dockingVoicesPlayedAtRealtime =
                Time.realtimeSinceStartup;
            AudioManager.PlayWelcomeHome(IsKaamoStationZone
                || IsCarlaStationZone(WorldId.Alioth)
                || IsCarlaStationZone(WorldId.Kothar),
                IsThynomeStationZone, true);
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
        public bool DockNow()
        {
            // Build #363: only mark the entry docked when the dock
            // actually happened — a Kaamo dock-lock refusal must
            // not suppress a later auto-dock once the outposts are
            // gone.
            bool docked = Dock();
            if (docked)
            {
                autoDockedThisEntry = true;
            }
            return docked;
        }

        /// <summary>
        /// 2026-12-04 (build #110 — Jesse): marks the zone the
        /// player is currently inside as already docked for this
        /// entry, so closing the garage does not re-open it at once.
        /// The #71 docked-save restore opens the garage without
        /// going through this zone's auto-dock, so
        /// autoDockedThisEntry was never set for that entry; the
        /// AUTODOCK off-on-leave window (OnLeftGarage, 10 s) covers
        /// the auto-dock branch only while it lasts, and a stale
        /// entry would otherwise re-open the garage after it. A
        /// manual INTERACT tap still re-opens (by design — that
        /// branch ignores this flag), and driving out and back in
        /// resets the flag via OnTriggerEnter. Called by
        /// GarageUI.CloseGarage when the garage was open.
        /// </summary>
        public static void SuppressReDockForCurrentEntry()
        {
            GarageZone[] zones = FindObjectsByType<GarageZone>(FindObjectsSortMode.None);
            foreach (GarageZone zone in zones)
            {
                if (zone.playerInside)
                {
                    zone.autoDockedThisEntry = true;
                }
            }
        }

        // 2026-12-04 (build #93 — Jesse: DOCK should drive to the
        // hangar opening): true when this zone is a land-town
        // garage a car can actually drive to — the eight ground
        // towns per world (WorldData.GroundTownsFor). The rig, sky
        // and water stations are not drivable (off the land rect /
        // up a deck / underwater), and the mine stations are
        // underground — those keep DockNearestGarage's own routing.
        public bool IsDriveToGarage
        {
            get
            {
                TownId[] ground = WorldData.GroundTownsFor(WorldData.WorldOf(town));
                for (int i = 0; i < ground.Length; i++)
                {
                    if (ground[i] == town)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        /// <summary>
        /// 2026-12-04 (build #93 — Jesse: DOCK should drive to the
        /// hangar opening): the doorway approach point for a
        /// drive-to-dock run. The door face sits 7 m out from the
        /// pad centre (TownBuilder.GarageDoorFace2D) on the road
        /// side; this point is a further 23 m out along the same
        /// line, so it sits 30 m from the pad — just outside the
        /// 25 m zone, on the driveway / road in front of the
        /// doorway, aligned with the ~18 m opening. A route that
        /// ends [approach, pad] therefore drives up to the opening
        /// and straight through it, instead of driving at the pad
        /// from whatever side the player is on and meeting the
        /// shelter wall (Arch / Shell / DoorFrame all carry
        /// colliders). The y is the terrain height there, so the
        /// grounded autopilot treats it as a ground waypoint and
        /// never takes off for it. Only meaningful for a drive-to
        /// garage (IsDriveToGarage); otherwise returns the pad.
        /// </summary>
        public const float DockApproachBeyondDoorMetres = 23f;

        public Vector3 DockApproachPoint()
        {
            Vector3 pad = transform.position;
            if (!IsDriveToGarage)
            {
                return pad;
            }
            Vector2 centre = new Vector2(pad.x, pad.z);
            Vector2 doorFace = TownBuilder.GarageDoorFace2D(town);
            Vector2 outward = doorFace - centre;
            if (outward.sqrMagnitude < 0.01f)
            {
                return pad;
            }
            outward.Normalize();
            Vector2 approach = doorFace + outward * DockApproachBeyondDoorMetres;
            float y = TerrainGenerator.SampleHeight(approach.x, approach.y);
            return new Vector3(approach.x, y, approach.y);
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
            // v683 (Jesse): roaming-carrier zones dock only on
            // INTERACT / DOCK, never on a fly-past (see
            // ManualDockOnly).
            if (ManualDockOnly)
            {
                return false;
            }
            // Build #393 (Jesse: City Destroyer travel): a planet
            // approach / home descent (lock USE, DEST, Khador) is a
            // travel flight, never a docking run. The Destroyer's
            // 7,500 m collider overlaps the station zone wherever
            // it sits in space, and entered-flying + space
            // IsReadyToDock would open the hangar mid-approach and
            // cancel the descent. Manual INTERACT is untouched.
            if (SpaceEnvironment.PlanetApproachActive)
            {
                return false;
            }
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
            // Build #363: inside the locked Kaamo station zone the
            // prompt is the refusal reason, not an invitation to
            // enter a hangar that will not open.
            string prompt = VoidBossDockLocked
                ? VoidBoss.DockLockMessage
                : KaamoDockLocked
                ? KaamoPirateOutposts.DockLockMessage
                : !string.IsNullOrEmpty(DockLabel)
                ? (InputProvider.UsingTouch
                    ? "Tap INTERACT — Dock at " + DockLabel
                    : "Press E — Dock at " + DockLabel + " (editor)")
                : InputProvider.UsingTouch
                    ? "Tap INTERACT — Enter Hangar"
                    : "Press E — Enter Hangar (editor)";
            HUD.Instance.ShowMessage(prompt, 1.1f);
        }
    }
}
