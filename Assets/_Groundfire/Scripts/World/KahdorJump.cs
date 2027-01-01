using System.Collections;
using UnityEngine;

namespace Groundfire
{

/// <summary>
/// 2026-12-02 (Jesse): Kahdor jump — the KAHDOR button's portal.
/// Fit the Khador Drive (gof2_085) and the KAHDOR button appears
/// on the HUD; tap it, pick a destination from the Kahdor list
/// (TargetLockSystem.GetKahdorDestinations — both homeworlds),
/// and a spiraling portal opens 10 m ahead of the vehicle. The
/// vehicle then flies itself through the portal (external input —
/// the NPC steering path, the autopilot's steering formula) and
/// is teleported to the destination the instant it reaches the
/// ring. The portal despawns on arrival, on cancel and on abort,
/// so it never persists and a second portal can never be left
/// behind. 2026-12-05 (build #143, Jesse): the portal shows for
/// five seconds before the vehicle travels — it swirls (spinning
/// spiral + counter-rotating inner ring + pulse) while the
/// vehicle is held in place, then the flight through it runs as
/// before. Works from ground driving, flying and diving; the
/// arrival sets the right mode per destination kind (grounded on
/// land / the rig deck, flying at the sky pad / in space, diving
/// stays diving at the water stations, grounded underground in
/// the mine). One jump at a time — BeginJump is a no-op while one
/// is in progress, and tapping KAHDOR mid-jump aborts it.
/// Build #416 (Jesse 2026-12-19): the drive requires Energy
/// Cells like GoF2, priced by distance travelled — 1 Energy
/// Cell (the GoF2 commodity, from cargo) per 312,500 m or
/// part of it, minimum 1, maximum 8 (build #508, Jesse:
/// the furthest trip costs only 8 Energy Cells). Not enough
/// cells aboard = refused with a toast before anything
/// builds or moves; the cells are consumed when the portal
/// opens and refunded if the jump aborts, times out or
/// fails before arrival. Energy Cells are purchasable at
/// every hangar/station (GarageStock always stocks them).
/// </summary>
public class KahdorJump : MonoBehaviour
{
    public static KahdorJump Instance { get; private set; }

    public static void Ensure()
    {
        if (Instance != null)
        {
            return;
        }
        GameObject go = new GameObject("KahdorJump");
        Instance = go.AddComponent<KahdorJump>();
    }

    /// <summary>True from the portal opening until the jump ends
    /// (arrival, cancel or abort). The KAHDOR button reads this
    /// to offer an abort tap.</summary>
    public bool JumpInProgress { get; private set; }

    // Build #416 (Jesse): cells by distance — 1 Energy Cell
    // per this many metres travelled (or part of it),
    // minimum 1. Build #508 (Jesse): scaled from 100,000 m
    // so the furthest trip costs only 8 cells (was 25):
    // 100,000 x 25/8 = 312,500 m per cell.
    public const float EnergyCellMetresPerCell = 312500f;

    // Build #508 (Jesse): no trip costs more than 8 Energy
    // Cells, to any world — Void Boss included (its flat
    // cost is 8 each way). Near trips still cost by
    // distance under the cap.
    public const int MaxEnergyCellCost = 8;

    /// <summary>Energy Cells a jump of this distance costs.</summary>
    public static int EnergyCellCostForDistance(float metres)
    {
        return Mathf.Min(MaxEnergyCellCost, Mathf.Max(1,
            Mathf.CeilToInt(metres / EnergyCellMetresPerCell)));
    }

    /// <summary>Energy Cells a jump to dest from fromPos
    /// costs. Destination Position and the ship are both
    /// render-space, so their separation is the true
    /// (logical) distance even across worlds.</summary>
    public static int EnergyCellCostFor(
        TargetLockSystem.AutopilotDestination dest, Vector3 fromPos)
    {
        // Build #416 (Jesse): Void Boss system is Khador-only.
        // Build #508 (Jesse): exactly 8 Energy Cells to reach
        // it, 8 to leave — and 8 is the cap for any world.
        if (dest.World == WorldId.VoidBoss
            || GameManager.CurrentWorld == WorldId.VoidBoss)
        {
            return Mathf.Min(MaxEnergyCellCost,
                VoidBoss.KhadorCellCost);
        }
        return EnergyCellCostForDistance(
            Vector3.Distance(dest.Position, fromPos));
    }

    /// <summary>Cells the live player vehicle would pay to
    /// jump to dest (1 when there is no vehicle).</summary>
    public static int EnergyCellCostFor(
        TargetLockSystem.AutopilotDestination dest)
    {
        GameManager gm = GameManager.Instance;
        Vector3 from = gm != null && gm.PlayerVehicle != null
            ? gm.PlayerVehicle.transform.position : dest.Position;
        return EnergyCellCostFor(dest, from);
    }

    /// <summary>Energy Cells currently in cargo (0 when the
    /// economy is not up yet).</summary>
    public static int EnergyCellCount()
    {
        EconomyManager economy = EconomyManager.Instance;
        return economy != null
            ? economy.GetCargo(CommodityId.EnergyCells) : 0;
    }

    public static bool HasEnergyCellsFor(
        TargetLockSystem.AutopilotDestination dest)
    {
        return EnergyCellCount() >= EnergyCellCostFor(dest);
    }

    /// <summary>Refusal toast shared by every Khador entry
    /// (picker row, BeginJump, portal open): states the
    /// distance-priced cost and what is aboard.</summary>
    public static void ShowNoEnergyCells(
        TargetLockSystem.AutopilotDestination dest)
    {
        if (HUD.IsCreated)
        {
            HUD.Instance.ShowMessage(
                "NOT ENOUGH ENERGY CELLS — this jump needs "
                + EnergyCellCostFor(dest) + " (you have "
                + EnergyCellCount()
                + "; buy Energy Cells in Trading at any hangar)",
                3.5f);
        }
    }

    // Build #416: cells taken for the jump in progress;
    // EndJump refunds them unless the jump arrived.
    private int energyCellsCharged;

    // --- portal shape (the jump gate's language, smaller) ---
    private const float PortalDistance = 10f;
    private const float PortalRingRadius = 8f;
    private const float PortalTubeRadius = 1f;
    private const float PortalDiscSize = 14f;
    private const float PortalInnerRadius = 4.5f;
    private const float PortalInnerTube = 0.35f;
    private const float PortalSpinSpeed = 120f;
    private const float PortalInnerSpinSpeed = -60f;
    private const float PortalThroughDistance = 5f;
    private const float PortalTimeout = 8f;

    // Build #443 (Jesse): the portal centre is ALWAYS on the
    // vehicle's nose ray (see OpenPortal). Near a boundary
    // the distance along that ray shrinks toward this
    // minimum instead of the centre shifting off-axis;
    // closer than this to a wall, the portal opens this far
    // directly ahead anyway and arrival fires at the wall.
    private const float PortalMinDistance = 6f;

    // 2026-12-05 (build #143, Jesse): the portal shows for five
    // seconds before the vehicle travels. The hold is exactly
    // PortalHoldDuration; the portal scales in from
    // PortalHoldScaleStart over the first PortalHoldScaleTime
    // while the vortex swirls.
    private const float PortalHoldDuration = 5f;
    private const float PortalHoldScaleStart = 0.6f;
    private const float PortalHoldScaleTime = 1f;

    private GameObject portalRoot;
    private GameObject spiralDisc;
    private GameObject innerRing;
    private Material spiralDiscMat;
    private Vector3 portalCentre;
    private Vector3 portalForward;
    // Build #443: how far ahead the portal was placed, and
    // how far the nose ray stays inside the flyable
    // boundary. Placed > boundary only when the vehicle
    // faced a wall from closer than PortalMinDistance.
    private float portalPlacedDistance = PortalDistance;
    private float portalBoundaryDistance = PortalDistance;
    private TargetLockSystem.AutopilotDestination target;
    private float savedSpeedSlider;
    private bool savedSpeedSliderValid;
    private bool holdFinished;
    // Build #404 (Jesse): dead stop before the gate + abort
    // during the stop phase (no portal exists yet to destroy).
    private bool abortRequested;
    private const float DeadStopSpeed = 0.05f;
    private const float DeadStopTimeout = 15f;

    private static Texture2D spiralTexture;
    // 2026-12-02 (galaxy map, build 21 — Vossk green theme):
    // a second cached spiral for the Vossk world.
    private static Texture2D spiralTextureVossk;
    // 2026-12-05 (build #145 — Void homeworld): a third cached
    // spiral for the Void world — pink, generated at runtime by
    // the same pipeline (no asset invented).
    private static Texture2D spiralTextureVoid;
    // 2026-12-06 (build #186 — Martian Prime): a fourth cached
    // spiral for the Mars world — rust orange, generated at
    // runtime by the same pipeline (no asset invented).
    private static Texture2D spiralTextureMars;
    // 2026-12-08 (build #257 — three new worlds): three more
    // cached spirals, generated at runtime by the same pipeline
    // (no asset invented) — Nivelian blue, Midorian yellow,
    // Pirate red (Jesse's sky / space colours for the worlds).
    private static Texture2D spiralTextureNivelian;
    private static Texture2D spiralTextureMidorian;
    private static Texture2D spiralTexturePirate;
    // 2026-12-08 (build #260 — seven new worlds): seven more
    // cached spirals, generated at runtime by the same pipeline
    // (no asset invented) — Octopod teal, Grey grey, Bobolian
    // violet, Ceti orange, Leonid gold, Occular lime, Old Ones
    // magenta (the worlds' sky / space colours, design §7).
    // 2026-12-08 (build #264 — Kaamo World): one more cached
    // spiral, generated at runtime by the same pipeline (no
    // asset invented) — Kaamo dark red (Jesse's sky / space
    // colour, design §7).
    private static Texture2D spiralTextureOctopod;
    private static Texture2D spiralTextureGrey;
    private static Texture2D spiralTextureBobolian;
    private static Texture2D spiralTextureCeti;
    private static Texture2D spiralTextureLeonid;
    private static Texture2D spiralTextureOccular;
    private static Texture2D spiralTextureOldOnes;
    private static Texture2D spiralTextureKaamo;
    // 2026-12-08 (build #266 — Water World): one more cached
    // spiral, generated at runtime by the same pipeline (no
    // asset invented) — Water water blue (Jesse's sky / space
    // colour, design §7).
    private static Texture2D spiralTextureWater;
    // 2026-12-09 (build #307 — four duplicate worlds): four
    // more cached spirals, generated at runtime by the same
    // pipeline (no asset invented) — each reuses its source
    // world's colours (Vossk green, Nivelian blue, Midorian
    // yellow, Pirate red).
    private static Texture2D spiralTextureVossk2;
    private static Texture2D spiralTextureNivelian2;
    private static Texture2D spiralTextureMidorian2;
    private static Texture2D spiralTexturePirate2;
    // 2026-12-12 (build #377 — Sol planet worlds): seven
    // more cached spirals, generated at runtime by the same
    // pipeline (no asset invented) — each in its planet's
    // accent colour (Mercury grey-brown, Venus yellow acid,
    // Jupiter banded orange, Saturn pale gold, Uranus cyan,
    // Neptune deep blue, Pluto icy pale).
    private static Texture2D spiralTextureMercury;
    private static Texture2D spiralTextureVenus;
    private static Texture2D spiralTextureJupiter;
    private static Texture2D spiralTextureSaturn;
    private static Texture2D spiralTextureUranus;
    private static Texture2D spiralTextureNeptune;
    private static Texture2D spiralTexturePluto;
    // 2026-12-15 (build #390 / v382 — Dune system): one cached
    // spiral per Dune planet, indexed by DuneIndex, each in
    // the planet's DuneData accent colour.
    private static readonly Texture2D[] spiralTexturesDune =
        new Texture2D[WorldData.GenericWorldCount];

    private enum JumpEnd { Arrived, Timeout, Cancelled, LostVehicle, Failed }

    private void Awake()
    {
        Instance = this;
            WorldData.OnOriginShifted += OnOriginShifted407;
    }

        // Build #407 / v399 (Jesse: floating-origin relayout):
        // cached render positions ride the origin shift.
        private void OnOriginShifted407(float deltaX)
        {
            target.Position.x += deltaX;
            portalCentre.x += deltaX;
        }

        private void OnDestroy()
        {
            WorldData.OnOriginShifted -= OnOriginShifted407;
        }


    /// <summary>
    /// Open the portal to the picked destination and fly the
    /// vehicle through it. No-op while a jump is already in
    /// progress, or with no live player vehicle. A jump to a
    /// world that does not exist yet builds it first, behind
    /// the loading screen (same shape as the map trip's
    /// BuildVosskThenTravel) — the picker only offers Vossk
    /// rows once the world is built, so that is a safety net
    /// for a stale row, not the normal path.
    /// </summary>
    public void BeginJump(TargetLockSystem.AutopilotDestination dest)
    {
        if (JumpInProgress)
        {
            // 2026-12-04 (build #105): never fail silently — a
            // stranded JumpInProgress (a throw in the portal
            // flight used to leave it true forever, see
            // TeleportToDestination) made every later tap do
            // nothing with no toast at all.
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Kahdor jump already in progress", 1.5f);
            }
            return;
        }
        VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
        if (vc == null)
        {
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("NO VEHICLE", 1.5f);
            }
            return;
        }
        // Build #416 (Jesse): not enough Energy Cells for
        // this distance, no jump — refused here so Galaxy Map
        // Khador travel (which also funnels through BeginJump)
        // is gated the same way, before any world build starts.
        if (!HasEnergyCellsFor(dest))
        {
            ShowNoEnergyCells(dest);
            return;
        }
        if (dest.World == WorldId.BlackHole)
        {
            SpaceEnvironment.EnsureBlackHole();
            BlackHoleArea.Ensure();
        }
        // v616 (Jesse 2026-12-29 — travel audit): Void Boss
        // station/boss build on Khador arrival too, like the
        // gate routine already did — BeginJump only ensured
        // the Black Hole.
        if (dest.World == WorldId.VoidBoss)
        {
            SpaceEnvironment.EnsureVoidBoss();
        }
        if (dest.World == WorldId.Vossk && !VosskWorld.IsBuilt)
        {
            StartCoroutine(BuildVosskThenJump(dest));
            return;
        }
        // 2026-12-05 (build #145 — Void homeworld): same safety
        // net for Void — a stale row naming a Void destination
        // builds the Void world first (the builders land in
        // #146-#149; until then VoidWorld is a shell — see
        // VoidWorld.cs — and this step marks it built).
        if (dest.World == WorldId.Void && !VoidWorld.IsBuilt)
        {
            StartCoroutine(BuildVoidThenJump(dest));
            return;
        }
        // 2026-12-06 (build #186 — Martian Prime): same safety
        // net for Mars.
        if (dest.World == WorldId.Mars && !MarsWorld.IsBuilt)
        {
            StartCoroutine(BuildMarsThenJump(dest));
            return;
        }
        // 2026-12-08 (build #257 — three new worlds): same
        // safety net for Nivelian / Midorian / Pirate.
        if (dest.World == WorldId.Nivelian && !NivelianWorld.IsBuilt)
        {
            StartCoroutine(BuildNivelianThenJump(dest));
            return;
        }
        if (dest.World == WorldId.Midorian && !MidorianWorld.IsBuilt)
        {
            StartCoroutine(BuildMidorianThenJump(dest));
            return;
        }
        if (dest.World == WorldId.Pirate && !PirateWorld.IsBuilt)
        {
            StartCoroutine(BuildPirateThenJump(dest));
            return;
        }
        // 2026-12-08 (build #260 — seven new worlds): same
        // safety net for Octopod / Grey / Bobolian / Ceti /
        // Leonid / Occular / Old Ones.
        if (dest.World == WorldId.Octopod && !OctopodWorld.IsBuilt)
        {
            StartCoroutine(BuildOctopodThenJump(dest));
            return;
        }
        if (dest.World == WorldId.Grey && !GreyWorld.IsBuilt)
        {
            StartCoroutine(BuildGreyThenJump(dest));
            return;
        }
        if (dest.World == WorldId.Bobolian && !BobolianWorld.IsBuilt)
        {
            StartCoroutine(BuildBobolianThenJump(dest));
            return;
        }
        if (dest.World == WorldId.Ceti && !CetiWorld.IsBuilt)
        {
            StartCoroutine(BuildCetiThenJump(dest));
            return;
        }
        if (dest.World == WorldId.Leonid && !LeonidWorld.IsBuilt)
        {
            StartCoroutine(BuildLeonidThenJump(dest));
            return;
        }
        if (dest.World == WorldId.Occular && !OccularWorld.IsBuilt)
        {
            StartCoroutine(BuildOccularThenJump(dest));
            return;
        }
        if (dest.World == WorldId.OldOnes && !OldOnesWorld.IsBuilt)
        {
            StartCoroutine(BuildOldOnesThenJump(dest));
            return;
        }
        // 2026-12-08 (build #264 — Kaamo World): same safety
        // net for Kaamo.
        if (dest.World == WorldId.Kaamo && !KaamoWorld.IsBuilt)
        {
            StartCoroutine(BuildKaamoThenJump(dest));
            return;
        }
        // 2026-12-08 (build #266 — Water World): same safety
        // net for Water.
        if (dest.World == WorldId.Water && !WaterWorld.IsBuilt)
        {
            StartCoroutine(BuildWaterThenJump(dest));
            return;
        }
        // 2026-12-09 (build #307 — Vossk / Nivelian / Midorian
        // Systems + Pirate copy in Shima): same safety net for
        // the four duplicate worlds.
        if (dest.World == WorldId.Vossk2 && !Vossk2World.IsBuilt)
        {
            StartCoroutine(BuildVossk2ThenJump(dest));
            return;
        }
        if (dest.World == WorldId.Nivelian2 && !Nivelian2World.IsBuilt)
        {
            StartCoroutine(BuildNivelian2ThenJump(dest));
            return;
        }
        if (dest.World == WorldId.Midorian2 && !Midorian2World.IsBuilt)
        {
            StartCoroutine(BuildMidorian2ThenJump(dest));
            return;
        }
        if (dest.World == WorldId.Pirate2 && !Pirate2World.IsBuilt)
        {
            StartCoroutine(BuildPirate2ThenJump(dest));
            return;
        }
        // 2026-12-12 (build #377 — Sol planet worlds): same
        // safety net for the seven planets.
        if (dest.World == WorldId.Mercury && !MercuryWorld.IsBuilt)
        {
            StartCoroutine(BuildMercuryThenJump(dest));
            return;
        }
        if (dest.World == WorldId.Venus && !VenusWorld.IsBuilt)
        {
            StartCoroutine(BuildVenusThenJump(dest));
            return;
        }
        if (dest.World == WorldId.Jupiter && !JupiterWorld.IsBuilt)
        {
            StartCoroutine(BuildJupiterThenJump(dest));
            return;
        }
        if (dest.World == WorldId.Saturn && !SaturnWorld.IsBuilt)
        {
            StartCoroutine(BuildSaturnThenJump(dest));
            return;
        }
        if (dest.World == WorldId.Uranus && !UranusWorld.IsBuilt)
        {
            StartCoroutine(BuildUranusThenJump(dest));
            return;
        }
        if (dest.World == WorldId.Neptune && !NeptuneWorld.IsBuilt)
        {
            StartCoroutine(BuildNeptuneThenJump(dest));
            return;
        }
        if (dest.World == WorldId.Pluto && !PlutoWorld.IsBuilt)
        {
            StartCoroutine(BuildPlutoThenJump(dest));
            return;
        }
        // 2026-12-13 (build #383): Earth separate from Eden
        // Prime — same lazy-build safety net.
        if (dest.World == WorldId.Earth && !EarthWorld.IsBuilt)
        {
            StartCoroutine(BuildEarthThenJump(dest));
            return;
        }
        // 2026-12-15 (build #390 / v382 — Dune system): same
        // lazy-build safety net, generic over the 24 planets.
        if (WorldData.IsGenericPlanetWorld(dest.World) && !DuneWorlds.IsBuilt(dest.World))
        {
            StartCoroutine(BuildDuneThenJump(dest));
            return;
        }
        BeginJumpNow(dest);
    }

    private IEnumerator BuildVosskThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => VosskWorld.EnsureBuilt(), "Building the Vossk homeworld…"));
        // 2026-12-04 (build 89): the sync build used to fail
        // silently (Run swallows the throw) and this coroutine
        // jumped anyway, into an unbuilt world. Refuse with the
        // builder + exception named instead — the world builds
        // first or the jump doesn't happen.
        string buildError = VosskWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Vossk build failed: " + buildError);
            VosskTravelLog.RecordBuildFailure("Kahdor", buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Vossk homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-05 (build #145 — Void homeworld): the Void mirror
    // of BuildVosskThenJump. A Void build failure is logged +
    // toasted like a Vossk one, but NOT written to the Vossk
    // travel log (vossk_travel.log is the Vossk diagnostic; a
    // VoidTravelLog is a follow-up if Jesse wants device
    // diagnostics for Void travel).
    private IEnumerator BuildVoidThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => VoidWorld.EnsureBuilt(), "Building the Void homeworld…"));
        string buildError = VoidWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Void build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Void homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-06 (build #186 — Martian Prime): the Mars mirror
    // of BuildVoidThenJump. A Mars build failure is logged +
    // toasted like a Void one, but NOT written to the Vossk
    // travel log (vossk_travel.log is the Vossk diagnostic; a
    // MarsTravelLog is a follow-up if Jesse wants device
    // diagnostics for Mars travel).
    private IEnumerator BuildMarsThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => MarsWorld.EnsureBuilt(), "Building the Martian Prime homeworld…"));
        string buildError = MarsWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Mars build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Martian Prime homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-08 (build #257 — three new worlds): the Nivelian
    // mirror of BuildMarsThenJump. A Nivelian build failure is
    // logged + toasted like a Mars one, but NOT written to the
    // Vossk travel log.
    private IEnumerator BuildNivelianThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => NivelianWorld.EnsureBuilt(), "Building the Nivelian homeworld…"));
        string buildError = NivelianWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Nivelian build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Nivelian homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-08 (build #257): the Midorian mirror of
    // BuildNivelianThenJump.
    private IEnumerator BuildMidorianThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => MidorianWorld.EnsureBuilt(), "Building the Midorian homeworld…"));
        string buildError = MidorianWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Midorian build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Midorian homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-08 (build #257): the Pirate mirror of
    // BuildNivelianThenJump.
    private IEnumerator BuildPirateThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => PirateWorld.EnsureBuilt(), "Building the Pirate homeworld…"));
        string buildError = PirateWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Pirate build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Pirate homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-08 (build #260): the Octopod mirror of
    // BuildPirateThenJump.
    private IEnumerator BuildOctopodThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => OctopodWorld.EnsureBuilt(), "Building the Octopod homeworld…"));
        string buildError = OctopodWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Octopod build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Octopod homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-08 (build #260): the Grey mirror of
    // BuildPirateThenJump.
    private IEnumerator BuildGreyThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => GreyWorld.EnsureBuilt(), "Building the Grey homeworld…"));
        string buildError = GreyWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Grey build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Grey homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-08 (build #260): the Bobolian mirror of
    // BuildPirateThenJump.
    private IEnumerator BuildBobolianThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => BobolianWorld.EnsureBuilt(), "Building the Bobolian homeworld…"));
        string buildError = BobolianWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Bobolian build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Bobolian homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-08 (build #260): the Ceti mirror of
    // BuildPirateThenJump.
    private IEnumerator BuildCetiThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => CetiWorld.EnsureBuilt(), "Building the Ceti homeworld…"));
        string buildError = CetiWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Ceti build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Ceti homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-08 (build #260): the Leonid mirror of
    // BuildPirateThenJump.
    private IEnumerator BuildLeonidThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => LeonidWorld.EnsureBuilt(), "Building the Leonid homeworld…"));
        string buildError = LeonidWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Leonid build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Leonid homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-08 (build #260): the Occular mirror of
    // BuildPirateThenJump.
    private IEnumerator BuildOccularThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => OccularWorld.EnsureBuilt(), "Building the Occular homeworld…"));
        string buildError = OccularWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Occular build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Occular homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-08 (build #260): the Old Ones mirror of
    // BuildPirateThenJump.
    private IEnumerator BuildOldOnesThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => OldOnesWorld.EnsureBuilt(), "Building the Old Ones homeworld…"));
        string buildError = OldOnesWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Old Ones build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Old Ones homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-08 (build #264): the Kaamo mirror of
    // BuildPirateThenJump.
    private IEnumerator BuildKaamoThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => KaamoWorld.EnsureBuilt(), "Building the Kaamo homeworld…"));
        string buildError = KaamoWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Kaamo build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Kaamo homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-08 (build #266): the Water mirror of
    // BuildKaamoThenJump.
    private IEnumerator BuildWaterThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => WaterWorld.EnsureBuilt(), "Building the Water homeworld…"));
        string buildError = WaterWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Water build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Water homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-09 (build #307): the Vossk2 mirror of
    // BuildWaterThenJump.
    private IEnumerator BuildVossk2ThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => Vossk2World.EnsureBuilt(), "Building the Vossk homeworld…"));
        string buildError = Vossk2World.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Vossk2 build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Vossk homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-09 (build #307): the Nivelian2 mirror of
    // BuildWaterThenJump.
    private IEnumerator BuildNivelian2ThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => Nivelian2World.EnsureBuilt(), "Building the Nivelian homeworld…"));
        string buildError = Nivelian2World.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Nivelian2 build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Nivelian homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-09 (build #307): the Midorian2 mirror of
    // BuildWaterThenJump.
    private IEnumerator BuildMidorian2ThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => Midorian2World.EnsureBuilt(), "Building the Midorian homeworld…"));
        string buildError = Midorian2World.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Midorian2 build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Midorian homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-09 (build #307): the Pirate2 mirror of
    // BuildWaterThenJump.
    private IEnumerator BuildPirate2ThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => Pirate2World.EnsureBuilt(), "Building the Pirate homeworld…"));
        string buildError = Pirate2World.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Pirate2 build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Pirate homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-12 (build #377 — Sol planet worlds): the Mercury
    // mirror of BuildPirate2ThenJump.
    private IEnumerator BuildMercuryThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => MercuryWorld.EnsureBuilt(), "Building the Mercury homeworld…"));
        string buildError = MercuryWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Mercury build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Mercury homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-12 (build #377 — Sol planet worlds): the Venus
    // mirror of BuildPirate2ThenJump.
    private IEnumerator BuildVenusThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => VenusWorld.EnsureBuilt(), "Building the Venus homeworld…"));
        string buildError = VenusWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Venus build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Venus homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-12 (build #377 — Sol planet worlds): the Jupiter
    // mirror of BuildPirate2ThenJump.
    private IEnumerator BuildJupiterThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => JupiterWorld.EnsureBuilt(), "Building the Jupiter homeworld…"));
        string buildError = JupiterWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Jupiter build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Jupiter homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-12 (build #377 — Sol planet worlds): the Saturn
    // mirror of BuildPirate2ThenJump.
    private IEnumerator BuildSaturnThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => SaturnWorld.EnsureBuilt(), "Building the Saturn homeworld…"));
        string buildError = SaturnWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Saturn build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Saturn homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-12 (build #377 — Sol planet worlds): the Uranus
    // mirror of BuildPirate2ThenJump.
    private IEnumerator BuildUranusThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => UranusWorld.EnsureBuilt(), "Building the Uranus homeworld…"));
        string buildError = UranusWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Uranus build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Uranus homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-12 (build #377 — Sol planet worlds): the Neptune
    // mirror of BuildPirate2ThenJump.
    private IEnumerator BuildNeptuneThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => NeptuneWorld.EnsureBuilt(), "Building the Neptune homeworld…"));
        string buildError = NeptuneWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Neptune build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Neptune homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-12 (build #377 — Sol planet worlds): the Pluto
    // mirror of BuildPirate2ThenJump.
    private IEnumerator BuildPlutoThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => PlutoWorld.EnsureBuilt(), "Building the Pluto homeworld…"));
        string buildError = PlutoWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Pluto build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Pluto homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-12 (build #377 — Sol planet worlds): the Earth mirror
    // (build #383 — Earth separate from Eden Prime).
    private IEnumerator BuildEarthThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        yield return StartCoroutine(LoadingScreen.Run(
            () => EarthWorld.EnsureBuilt(), "Building the Earth homeworld…"));
        string buildError = EarthWorld.LastBuildError ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] Earth build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the Earth homeworld ("
                    + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    // 2026-12-15 (build #390 / v382 — Dune system): the Earth
    // mirror, generic over the 24 Dune planets — build first
    // behind the loading screen, refuse with the error named.
    private IEnumerator BuildDuneThenJump(TargetLockSystem.AutopilotDestination dest)
    {
        WorldId world = dest.World;
        string name = DuneData.NameFor(world);
        // v664 (Jesse: Valkyrie system doesn't seem to want
        // to load): generic-planet builds were the one Khador
        // channel still building SYNCHRONOUSLY behind the
        // loading screen (LoadingScreen.Run) — the whole
        // 11-step world build in one frame, bar frozen, game
        // looking hung (worst on Valkyrie, whose first build
        // also loads the battlestation mesh). Split across
        // frames like the Galaxy Map channel already does
        // (EnsureBuiltAsync + RunAsync): bar moves per step
        // and the step name shows where it is.
        yield return StartCoroutine(LoadingScreen.RunAsync(
            DuneWorlds.EnsureBuiltAsync(world),
            "Building the " + name + " homeworld…"));
        string buildError = DuneWorlds.LastBuildError(world) ?? LoadingScreen.LastError;
        if (buildError != null)
        {
            Debug.LogError("[KahdorJump] " + name + " build failed: " + buildError);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't build the " + name
                    + " homeworld (" + buildError + ")", 8f);
            }
            yield break;
        }
        BeginJumpNow(dest);
    }

    /// <summary>
    /// The portal flight itself. The two reachability refusals
    /// are the DEST autopilot's own (see EngageStation): from
    /// space the mine is behind the return gate, and underground
    /// nothing but the mine is reachable — the picker filters
    /// already hide those rows, so these only fire if the list
    /// and the world disagree. Cross-world they do not apply
    /// at all: the teleport leaves the zone by definition, so
    /// from Terran space a Vossk mine is reachable, and from
    /// the Terran mine a Vossk town is reachable.
    /// </summary>
    private void BeginJumpNow(TargetLockSystem.AutopilotDestination dest)
    {
        if (JumpInProgress)
        {
            return;
        }
        VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
        if (vc == null)
        {
            return;
        }
        bool inSpace = JumpGateSystem.IsInSpace;
        bool underground = MineGateway.IsUnderground;
        // 2026-12-02 (galaxy map, build 22 — Kahdor cross-world):
        // same-world only — a cross-world jump bypasses both
        // refusals. Same-world behaviour is unchanged.
        if (dest.World == GameManager.CurrentWorld && inSpace && dest.Kind == TargetLockSystem.StationKind.Mine)
        {
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Fly down to the planet first", 3f);
            }
            return;
        }
        // Build #391 / v383 (Jesse): Khador routes from space to
        // THIS world's planet — the planet-below row, a ground/
        // sky/water destination, or the Jumpgate row — fly
        // STRAIGHT DOWN first and load the sky, instead of
        // portalling straight there. A ground destination then
        // takes its normal Khador portal from the sky; the
        // planet/Jumpgate rows end at the sky arrival.
        // Cross-world rows keep the portal exactly as before.
        if (inSpace && dest.World == GameManager.CurrentWorld
            && vc.IsFlying
            && (dest.IsHomePlanet || dest.IsJumpgate
                || (!dest.IsInterWorldGate
                    && dest.Kind != TargetLockSystem.StationKind.Space
                    && dest.Kind != TargetLockSystem.StationKind.Mine)))
        {
            TargetLockSystem descentLock = TargetLockSystem.Instance;
            if (descentLock != null)
            {
                descentLock.ClearLock();
            }
            System.Action resume = null;
            if (!dest.IsHomePlanet && !dest.IsJumpgate)
            {
                TargetLockSystem.AutopilotDestination captured = dest;
                resume = delegate { BeginJumpNow(captured); };
            }
            if (!SpaceEnvironment.BeginHomeDescent(resume, dest.Name)
                && HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(
                    "Descent already in progress", 2f);
            }
            return;
        }
        if (dest.World == GameManager.CurrentWorld && underground && dest.Kind != TargetLockSystem.StationKind.Mine)
        {
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Drive through the return portal first", 3f);
            }
            return;
        }
        // Build #416 (Jesse): recheck the distance-priced
        // Energy Cells before committing — the descent resume
        // and the build-then-jump coroutines reach here well
        // after BeginJump.
        if (!HasEnergyCellsFor(dest))
        {
            ShowNoEnergyCells(dest);
            return;
        }
        // Drop any autopilot + station lock first — the jump is
        // not an autopilot trip, and the HUD must not keep
        // pointing at the abandoned destination.
        if (vc.IsAutopilotActive)
        {
            vc.DisengageAutopilot();
        }
        TargetLockSystem lockSystem = TargetLockSystem.Instance;
        if (lockSystem != null)
        {
            lockSystem.ClearLock();
        }
        // A latched STOP would zero the flight speed (the speed
        // block checks it before the slider), so clear it now;
        // the flight steers with external input, which the STOP
        // latch ignores.
        MobileControls.ClearStopLatch();
        // The flight rides the SPEED SLIDER cruise in the air
        // (0 = hover in place) — guarantee at least the normal
        // cruise for the 10 m, and restore the player's setting
        // after (see EnsureKahdorCruise / RestoreSpeedSliderFraction).
        MobileControls controls = MobileControls.Instance;
        if (controls != null)
        {
            savedSpeedSlider = controls.EnsureKahdorCruise();
            savedSpeedSliderValid = true;
        }
        // Dive out first — FollowDive would clamp a teleported
        // diver back to the water on the next frame (see
        // ExitDiveToFly).
        if (vc.IsDiving)
        {
            vc.ExitDiveToFly();
        }
        // 2026-12-07 (build #224 — Jesse: Khador portal circling):
        // a running stunt maneuver zeroes the steering and owns
        // flyPitch while it runs (AdvanceManeuver), and a speed
        // override beats the hold brake — a jump that starts
        // mid-maneuver can never steer into its portal, so the ship
        // loops around the ring until the 8 s timeout. The jump
        // owns the ship: cancel any running maneuver here (like the
        // autopilot, STOP latch and dive above), and again every
        // frame of the hold/flight below, so a stunt tapped
        // mid-jump cannot take the ship back.
        if (vc.IsSpecialManeuverRunning)
        {
            vc.CancelManeuver();
        }
        target = dest;
        abortRequested = false;
        // Build #404 (Jesse): "While flying the ship should
        // come to a dead stop when the Khador drive is used
        // before entering the gate." Flying (sky or space) the
        // portal does not open at speed: brake to a dead stop
        // first (StopThenOpenPortal), then the portal opens
        // ahead of the stopped ship and entry is a gentle
        // creep. The old shape spawned the portal 10 m ahead
        // of a ship at cruise; the 5 s hold brake then carried
        // it past/away from the ring (in space along its true
        // nose, often pitched/rolled), and the sky heading
        // steering could circle until the 8 s timeout — the
        // Khador trouble in space. Ground/dive unchanged.
        if (vc.IsFlying)
        {
            JumpInProgress = true;
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(
                    "Khador Drive — coming to a dead stop", 3f);
            }
            StartCoroutine(StopThenOpenPortal());
            return;
        }
        OpenPortal(vc);
    }

    // Build #404 (Jesse): brake to a dead stop, then open the
    // portal. External brake every frame (target speed 0 at
    // BrakeDecel in flight, space included); a stunt tapped
    // mid-stop is cancelled like the hold/flight. Abort (KAHDOR
    // tap) ends Cancelled; losing the vehicle LostVehicle; a
    // ship that cannot stop inside the timeout aborts rather
    // than entering at speed.
    private System.Collections.IEnumerator StopThenOpenPortal()
    {
        float elapsed = 0f;
        while (elapsed < DeadStopTimeout)
        {
            VehicleController vc = GameManager.Instance != null
                ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null)
            {
                EndJump(JumpEnd.LostVehicle);
                yield break;
            }
            if (abortRequested)
            {
                EndJump(JumpEnd.Cancelled);
                yield break;
            }
            if (vc.IsSpecialManeuverRunning)
            {
                vc.CancelManeuver();
            }
            vc.SetExternalInput(0f, 0f, true);
            if (Mathf.Abs(vc.Speed) <= DeadStopSpeed)
            {
                OpenPortal(vc);
                yield break;
            }
            elapsed += Time.deltaTime;
            yield return null;
        }
        EndJump(JumpEnd.Timeout);
    }

    // Portal: directly in front of the (stopped, when flying)
    // vehicle — Build #443 (Jesse: "in space and everywhere
    // else the corridor drive should always appear directly
    // in front of the user's vehicle not off to the side").
    // The centre is on the TRUE nose ray (NoseForward: in
    // manual space/dive transform.forward carries the visual
    // lean, build #392, so aiming by it opened the portal
    // off to the side of the nose; outside space the old
    // horizontal-forward-at-vehicle-y aim was off the nose
    // axis of any pitched vehicle). Normally 10 m ahead;
    // near a boundary PortalDistanceInFront only shortens
    // the distance along the same ray. The ring axis is the
    // nose direction.
    private void OpenPortal(VehicleController vc)
    {
        // Build #416 (Jesse): the gate use — consume the
        // distance-priced Energy Cells as the portal opens.
        // BeginJump/BeginJumpNow already refused when short,
        // so this only fires if cargo changed mid-stop; the
        // jump then ends cleanly (slider restored) with the
        // refusal.
        EconomyManager economy = EconomyManager.Instance;
        int cellCost = EnergyCellCostFor(target,
            vc.transform.position);
        if (economy == null || EnergyCellCount() < cellCost)
        {
            EndJump(JumpEnd.Failed);
            ShowNoEnergyCells(target);
            return;
        }
        economy.AddCargo(CommodityId.EnergyCells, -cellCost);
        energyCellsCharged = cellCost;
        Vector3 forward = vc.NoseForward;
        if (forward.sqrMagnitude < 0.001f)
        {
            forward = vc.transform.forward;
        }
        if (forward.sqrMagnitude < 0.001f)
        {
            forward = Vector3.forward;
        }
        forward.Normalize();
        // Build #443 (Jesse): never shift the centre off the
        // nose ray. The old coordinate clamp (build #204)
        // kept the centre inside the flyable box by moving
        // it sideways/down — at the space ceiling (ALT 500)
        // the portal opened 10 m below the ship. Now only
        // the distance along the ray adapts to the boundary
        // (see PortalDistanceInFront), so the portal is
        // always directly in front, in space and everywhere
        // else, and still reachable before the timeout.
        portalPlacedDistance = PortalDistanceInFront(
            vc, forward, out portalBoundaryDistance);
        Vector3 centre = vc.transform.position
            + forward * portalPlacedDistance;
        BuildPortal(centre, forward);
        JumpInProgress = true;
        // 2026-12-04 (build #98, Jesse): Khador-jump wormhole
        // sweep — plays once per committed jump (after the
        // reachability refusals above). It sounds when the portal
        // opens, at the start of the 5 s hold (build #143).
        AudioManager.PlayPortal();
        // 2026-12-05 (build #143, Jesse): the portal shows for
        // five seconds before the vehicle travels — name the
        // destination for the wait, then hold + flight.
        if (HUD.IsCreated)
        {
            HUD.Instance.ShowMessage("Opening Khador portal — " + target.Name
                + " (" + energyCellsCharged + " Energy Cells, "
                + EnergyCellCount() + " left)",
                PortalHoldDuration);
        }
        StartCoroutine(JumpSequence());
    }

    /// <summary>
    /// Build #443 (Jesse): how far directly ahead of the
    /// vehicle the portal centre opens. The centre is always
    /// on the nose ray; this only picks the distance along
    /// it. boundaryDistance is how far that ray stays inside
    /// the flyable boundary the vehicle itself is fenced to
    /// (the same boxes ClampPortalCentre mirrored before,
    /// but with NO margin — the margin is what pushed the
    /// centre 10 m below a ship at the space ceiling; the
    /// ring may overlap a boundary, the centre may not sit
    /// off-axis). At least PortalMinDistance of clear ray:
    /// the portal opens that far ahead, shortened from the
    /// usual PortalDistance when the boundary is nearer.
    /// Less clear ray than that (facing a wall point-blank):
    /// the portal still opens PortalMinDistance directly
    /// ahead, just outside the boundary, and FlyThroughPortal
    /// arrives when the vehicle reaches the boundary aligned
    /// with it — the build #204 wall timeout cannot return,
    /// and the portal never opens off to the side.
    /// Moon-driving has no box (the wrap is the boundary),
    /// underground the tunnel clearance is the boundary,
    /// on the surface the stunt / ocean / land rect.
    /// </summary>
    private float PortalDistanceInFront(VehicleController vc,
        Vector3 forward, out float boundaryDistance)
    {
        Vector3 shipPos = vc.transform.position;
        boundaryDistance = PortalDistance;
        if (JumpGateSystem.IsInSpace)
        {
            if (!vc.IsFlying && !vc.IsDiving
                && SpaceEnvironment.TryMoonHeight(shipPos.x, shipPos.z, out _))
            {
                return PortalDistance;
            }
            float spaceMinX, spaceMaxX;
            if (GalaxyTravel.InTransit)
            {
                spaceMinX = GalaxyTravel.TransitClampMinXFor(GalaxyTravel.TransitFrom, GalaxyTravel.TransitTo);
                spaceMaxX = GalaxyTravel.TransitClampMaxXFor(GalaxyTravel.TransitFrom, GalaxyTravel.TransitTo);
            }
            else if (GalaxyTravel.IsInCorridor(shipPos))
            {
                GalaxyTravel.CorridorClampSpanForPosition(
                    shipPos, out spaceMinX, out spaceMaxX);
            }
            else
            {
                float spaceCenterX = JumpGateSystem.SpaceCenterXFor(GameManager.CurrentWorld);
                float half = JumpGateSystem.SpaceHalfExtentFor(
                    GameManager.CurrentWorld);
                spaceMinX = spaceCenterX - half;
                spaceMaxX = spaceCenterX + half;
            }
            boundaryDistance = RayBoxDistance(shipPos, forward,
                new Vector3(spaceMinX,
                    JumpGateSystem.SpaceMinYFor(GameManager.CurrentWorld),
                    JumpGateSystem.SpaceCenterZ
                        - JumpGateSystem.SpaceHalfExtentFor(
                            GameManager.CurrentWorld)),
                new Vector3(spaceMaxX,
                    JumpGateSystem.SpaceMaxY,
                    JumpGateSystem.SpaceCenterZ
                        + JumpGateSystem.SpaceHalfExtentFor(
                            GameManager.CurrentWorld)));
        }
        else if (MineGateway.IsUnderground)
        {
            boundaryDistance = TunnelRayDistance(shipPos, forward);
        }
        else
        {
            WorldId world = WorldData.WorldForX(shipPos.x);
            float minX, maxX, minZ, maxZ;
            if (StuntArea.Contains(shipPos.x, shipPos.z))
            {
                minX = StuntArea.RectMinX;
                maxX = StuntArea.RectMaxX;
                minZ = StuntArea.RectMinZ;
                maxZ = StuntArea.RectMaxZ;
            }
            else if (OceanBuilder.IsOutsideLandRect(shipPos))
            {
                minX = OceanBuilder.OceanWestLimitFor(world);
                maxX = OceanBuilder.OceanEastLimitFor(world);
                minZ = OceanBuilder.OceanSouthLimit;
                maxZ = OceanBuilder.OceanNorthLimit;
            }
            else
            {
                minX = WorldData.LandMinXFor(world);
                maxX = WorldData.LandMaxXFor(world);
                minZ = WorldData.LandMinZ;
                maxZ = WorldData.LandMaxZ;
            }
            boundaryDistance = RayBoxDistance(shipPos, forward,
                new Vector3(minX, float.NegativeInfinity, minZ),
                new Vector3(maxX, float.PositiveInfinity, maxZ));
        }
        boundaryDistance = Mathf.Clamp(
            boundaryDistance, 0f, PortalDistance);
        return Mathf.Clamp(boundaryDistance,
            PortalMinDistance, PortalDistance);
    }

    /// <summary>Distance along the ray until it leaves the
    /// box, capped at PortalDistance; 0 when the ray starts
    /// outside the box heading away (or parallel outside a
    /// face — the vehicle is fenced inside, so that is only
    /// a one-frame clamp lag at a face it is pressed to).</summary>
    private static float RayBoxDistance(Vector3 origin,
        Vector3 forward, Vector3 boxMin, Vector3 boxMax)
    {
        float tNear = 0f;
        float tFar = PortalDistance;
        for (int axis = 0; axis < 3; axis++)
        {
            float dir = forward[axis];
            if (Mathf.Abs(dir) < 0.000001f)
            {
                if (origin[axis] < boxMin[axis]
                    || origin[axis] > boxMax[axis])
                {
                    return 0f;
                }
                continue;
            }
            float t1 = (boxMin[axis] - origin[axis]) / dir;
            float t2 = (boxMax[axis] - origin[axis]) / dir;
            if (t1 > t2)
            {
                float swap = t1;
                t1 = t2;
                t2 = swap;
            }
            tNear = Mathf.Max(tNear, t1);
            tFar = Mathf.Min(tFar, t2);
            if (tNear > tFar)
            {
                return 0f;
            }
        }
        return tFar;
    }

    /// <summary>Underground: distance along the ray that
    /// stays clear of the tunnel walls — the tunnel clamp
    /// leaves a clear point untouched, so binary-search the
    /// farthest clear point on the ray (the centre itself
    /// never leaves the ray, unlike the old projection).</summary>
    private static float TunnelRayDistance(Vector3 shipPos,
        Vector3 forward)
    {
        if (TunnelPointClear(shipPos + forward * PortalDistance))
        {
            return PortalDistance;
        }
        float lo = 0f;
        float hi = PortalDistance;
        for (int i = 0; i < 24; i++)
        {
            float mid = (lo + hi) * 0.5f;
            if (TunnelPointClear(shipPos + forward * mid))
            {
                lo = mid;
            }
            else
            {
                hi = mid;
            }
        }
        return lo;
    }

    private static bool TunnelPointClear(Vector3 point)
    {
        Vector3 clamped = point;
        UndergroundMine.ClampToTunnels(ref clamped);
        return (clamped - point).sqrMagnitude < 0.0001f;
    }

    /// <summary>
    /// 2026-12-05 (build #143, Jesse): the jump is hold-then-
    /// flight — the portal swirls for exactly 5 s first
    /// (HoldPortalOpen), then the vehicle flies through it
    /// (FlyThroughPortal). An abort or lost vehicle during the
    /// hold ends the jump there; the flight never starts.
    /// </summary>
    private IEnumerator JumpSequence()
    {
        yield return StartCoroutine(HoldPortalOpen());
        if (!holdFinished)
        {
            yield break;
        }
        yield return StartCoroutine(FlyThroughPortal());
    }

    /// <summary>
    /// 2026-12-05 (build #143, Jesse): the portal shows for five
    /// seconds before the vehicle travels. The vortex — spinning
    /// spiral disc + counter-rotating inner ring + alpha pulse
    /// (AnimatePortal, the same animation the flight runs) —
    /// plays the whole hold, and the portal scales in from 60%
    /// over the first second. The vehicle is held in place with
    /// brake through external input (the stick is ignored while
    /// external input drives, same as the flight): full stop on
    /// the ground and in the air, 10% creep while diving (the
    /// dive band is a hover, not a stop — see VehicleController).
    /// Tapping KAHDOR during the hold aborts (AbortJump destroys
    /// the portal — the hold ends as Cancelled, same toast as a
    /// flight abort). Losing the vehicle ends as LostVehicle.
    /// holdFinished is set only on a clean 5 s, so JumpSequence
    /// never starts the flight after an abort.
    /// </summary>
    private IEnumerator HoldPortalOpen()
    {
        holdFinished = false;
        float elapsed = 0f;
        while (elapsed < PortalHoldDuration)
        {
            VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null)
            {
                EndJump(JumpEnd.LostVehicle);
                yield break;
            }
            if (portalRoot == null)
            {
                EndJump(JumpEnd.Cancelled);
                yield break;
            }
            // 2026-12-07 (build #224): a stunt tapped during the
            // 5 s hold would own the ship (see BeginJumpNow) — the
            // hold brake and the flight steering both lose to it.
            // Cancel it the frame it starts, so the hold always
            // parks the ship at the portal.
            if (vc.IsSpecialManeuverRunning)
            {
                vc.CancelManeuver();
            }
            vc.SetExternalInput(0f, 0f, true);
            AnimatePortal(Time.deltaTime);
            float s = Mathf.Min(1f, PortalHoldScaleStart
                + (1f - PortalHoldScaleStart) * (elapsed / PortalHoldScaleTime));
            portalRoot.transform.localScale = new Vector3(s, s, s);
            elapsed += Time.deltaTime;
            yield return null;
        }
        if (portalRoot != null)
        {
            portalRoot.transform.localScale = Vector3.one;
        }
        holdFinished = true;
    }

    /// <summary>
    /// 2026-12-05 (build #143): the portal's swirling vortex —
    /// the spiral disc spins, the inner ring counter-rotates,
    /// the disc alpha pulses. Shared by the hold and the flight
    /// so the vortex animates identically in both phases (it
    /// used to live inline in FlyThroughPortal).
    /// </summary>
    private void AnimatePortal(float dt)
    {
        if (spiralDisc != null)
        {
            spiralDisc.transform.Rotate(0f, 0f, PortalSpinSpeed * dt);
        }
        if (innerRing != null)
        {
            innerRing.transform.Rotate(0f, 0f, PortalInnerSpinSpeed * dt);
        }
        if (spiralDiscMat != null)
        {
            float pulse = 0.55f + 0.25f * Mathf.Sin(Time.time * 2.4f);
            Color c = spiralDiscMat.GetColor("_BaseColor");
            c.a = pulse;
            spiralDiscMat.SetColor("_BaseColor", c);
        }
    }

    /// <summary>
    /// Abort a jump in progress: the portal despawns, the
    /// vehicle hands back to the player, nothing teleports.
    /// No-op when no jump is running. The flight coroutine
    /// notices the missing portal on its next frame and ends
    /// itself as Cancelled.
    /// </summary>
    public void AbortJump()
    {
        if (!JumpInProgress)
        {
            return;
        }
        // Build #404: the dead-stop phase has no portal yet —
        // the flag is what its loop reads.
        abortRequested = true;
        if (portalRoot != null)
        {
            UnityEngine.Object.Destroy(portalRoot);
        }
        portalRoot = null;
    }

    /// <summary>
    /// The portal, in the jump gate's language: a black
    /// metallic torus (Build #411, Jesse: grey gate mesh
    /// to black everywhere) (8 m ring, 1 m tube — the gate's
    /// BuildTorusMesh), a spinning spiral disc, a
    /// counter-rotating emissive cyan inner ring, and four
    /// emissive cyan rim beacons (the gate's recipe). The disc
    /// is a 14 m quad, not the gate's UV-less disc mesh — the
    /// spiral needs UVs, and the texture is transparent
    /// outside the circle, so the quad reads as a disc.
    /// </summary>
    private void BuildPortal(Vector3 centre, Vector3 forward)
    {
        // 2026-12-02 (galaxy map, build 22): the portal wears
        // the world it opens into — green spiral / ring /
        // beacons for a Vossk destination, cyan for Terran.
        // Same-world jumps read the same world either way.
        // 2026-12-05 (build #145 — Void homeworld): pink for a
        // Void destination — the pink spiral (GetSpiralTexture)
        // plus the pink accent (PortalAccentColor) below. The
        // accent is local to this portal on purpose:
        // WorldTheme.ThemeColor rotates every non-Terran colour
        // toward green, which is wrong for Void — the theme
        // build (#147) makes ThemeColor pink-aware, and until
        // then the portal must not inherit a green tint.
        // 2026-12-06 (build #186 — Martian Prime): rust orange
        // for a Mars destination, the same way.
        // 2026-12-08 (build #257 — three new worlds): blue for
        // a Nivelian destination, yellow for Midorian, red for
        // Pirate, the same way (GetSpiralTexture + the
        // PortalAccentColor branches below).
        WorldId world = target.World;
        portalCentre = centre;
        portalForward = forward;
        portalRoot = new GameObject("KahdorPortal");
        portalRoot.transform.position = centre;
        portalRoot.transform.rotation = Quaternion.LookRotation(forward);

        GameObject ring = new GameObject("Ring");
        ring.transform.SetParent(portalRoot.transform, false);
        MeshFilter ringFilter = ring.AddComponent<MeshFilter>();
        ringFilter.mesh = JumpGateSystem.BuildTorusMesh(PortalRingRadius, PortalTubeRadius, 28, 10);
        MeshRenderer ringRenderer = ring.AddComponent<MeshRenderer>();
        ringRenderer.sharedMaterial = WorldMaterials.Get(new Color(0.02f, 0.02f, 0.025f), 0.35f, 0.65f); // Build #411 (Jesse: grey jump gate mesh to black everywhere) -- ring body black, sign/disc/glow colours kept

        spiralDisc = GameObject.CreatePrimitive(PrimitiveType.Quad);
        spiralDisc.name = "Spiral";
        spiralDisc.transform.SetParent(portalRoot.transform, false);
        spiralDisc.transform.localPosition = Vector3.zero;
        spiralDisc.transform.localScale = new Vector3(PortalDiscSize, PortalDiscSize, 1f);
        UnityEngine.Object.Destroy(spiralDisc.GetComponent<Collider>());
        spiralDiscMat = JumpGateSystem.MakeTransparentUnlit(Color.white);
        spiralDiscMat.SetTexture("_BaseMap", GetSpiralTexture(world));
        spiralDisc.GetComponent<MeshRenderer>().sharedMaterial = spiralDiscMat;

        innerRing = new GameObject("InnerRing");
        innerRing.transform.SetParent(portalRoot.transform, false);
        MeshFilter innerFilter = innerRing.AddComponent<MeshFilter>();
        innerFilter.mesh = JumpGateSystem.BuildTorusMesh(PortalInnerRadius, PortalInnerTube, 24, 8);
        MeshRenderer innerRenderer = innerRing.AddComponent<MeshRenderer>();
        innerRenderer.sharedMaterial = WorldMaterials.GetEmissive(PortalAccentColor(world), false);

        Material beaconMat = WorldMaterials.GetEmissive(PortalAccentColor(world), false);
        for (int i = 0; i < 4; i++)
        {
            float a = 45f + i * 90f;
            float rad = a * Mathf.Deg2Rad;
            Vector3 bp = new Vector3(Mathf.Cos(rad) * PortalRingRadius, Mathf.Sin(rad) * PortalRingRadius, 0f);
            GameObject beacon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            beacon.name = "Beacon" + i;
            beacon.transform.SetParent(portalRoot.transform, false);
            beacon.transform.localPosition = bp;
            beacon.transform.localScale = new Vector3(1.2f, 1.2f, 1.2f);
            UnityEngine.Object.Destroy(beacon.GetComponent<Collider>());
            beacon.GetComponent<MeshRenderer>().sharedMaterial = beaconMat;
        }
    }

    /// <summary>
    /// 2026-12-05 (build #145 — Void homeworld): the portal's
    /// emissive accent for a destination world — cyan for
    /// Terran, the theme green for Vossk (ThemeColor), pink
    /// for Void. The pink is the galaxy-map row's provisional
    /// pink (accent 1.00 / 0.45 / 0.70, lifted to HDR so the
    /// emissive reads) until build #147 samples the Void ship
    /// textures for the theme pinks.
    /// </summary>
    private static Color PortalAccentColor(WorldId world)
    {
        // 2026-12-15 (build #390 / v382 — Dune system): the
        // planet's DuneData accent lifted to emissive strength
        // (brightest channel to 2.0, the Sol pattern).
        if (WorldData.IsGenericPlanetWorld(world))
        {
            Color accent = DuneData.AccentFor(world);
            float lift = 2.0f / Mathf.Max(0.01f,
                Mathf.Max(accent.r, Mathf.Max(accent.g, accent.b)));
            return new Color(accent.r * lift, accent.g * lift, accent.b * lift);
        }
        if (world == WorldId.Void)
        {
            return new Color(1.6f, 0.45f, 1.1f);
        }
        // 2026-12-06 (build #186 — Martian Prime): Mars portal
        // accent is HDR rust orange — the MarsRustAccent theme
        // colour lifted to emissive strength, like Void's pink.
        if (world == WorldId.Mars)
        {
            return new Color(2.0f, 0.7f, 0.2f);
        }
        // 2026-12-08 (build #257 — three new worlds): HDR
        // accents in Jesse's sky / space colours — Nivelian
        // blue, Midorian yellow, Pirate red — lifted to
        // emissive strength, like Void's pink and Mars' rust.
        if (world == WorldId.Nivelian)
        {
            return new Color(0.3f, 0.9f, 2.0f);
        }
        if (world == WorldId.Midorian)
        {
            return new Color(2.0f, 1.6f, 0.3f);
        }
        if (world == WorldId.Pirate)
        {
            return new Color(2.0f, 0.3f, 0.25f);
        }
        // 2026-12-08 (build #260 — seven new worlds): HDR
        // accents in the worlds' sky / space colours — Octopod
        // teal, Grey grey, Bobolian violet, Ceti orange, Leonid
        // gold, Occular lime, Old Ones magenta — lifted to
        // emissive strength, like Void's pink and Mars' rust.
        if (world == WorldId.Octopod)
        {
            return new Color(0.25f, 1.8f, 1.9f);
        }
        if (world == WorldId.Grey)
        {
            return new Color(1.6f, 1.6f, 1.6f);
        }
        if (world == WorldId.Bobolian)
        {
            return new Color(1.4f, 0.8f, 2.0f);
        }
        if (world == WorldId.Ceti)
        {
            return new Color(2.0f, 1.0f, 0.25f);
        }
        if (world == WorldId.Leonid)
        {
            return new Color(2.0f, 1.5f, 0.35f);
        }
        if (world == WorldId.Occular)
        {
            return new Color(1.4f, 2.0f, 0.3f);
        }
        if (world == WorldId.OldOnes)
        {
            return new Color(2.0f, 0.5f, 2.0f);
        }
        // 2026-12-08 (build #264 — Kaamo World): HDR accent
        // in the world's dark red #7A0C14 — lifted to emissive
        // strength, like Void's pink and Mars' rust, but darker
        // than Pirate's bright red (2.0, 0.3, 0.25) so Kaamo
        // reads dark crimson, not Pirate red (design §7).
        if (world == WorldId.Kaamo)
        {
            return new Color(1.6f, 0.12f, 0.18f);
        }
        // 2026-12-08 (build #266 — Water World): HDR accent
        // in the world's water blue ~201° — lifted to emissive
        // strength, like Void's pink and Mars' rust (design §7).
        if (world == WorldId.Water)
        {
            return new Color(0.2f, 1.0f, 2.0f);
        }
        // 2026-12-09 (build #307 — four duplicate worlds): HDR
        // accents reusing the source worlds' colours — Nivelian2
        // blue, Midorian2 yellow, Pirate2 red. Vossk2 has no
        // branch on purpose: it falls through to the default
        // WorldTheme.ThemeColor(...) exactly like Vossk does
        // (ThemeColor has no Vossk branch either — the default
        // green target hue 120 deg is Vossk's green).
        if (world == WorldId.Nivelian2)
        {
            return new Color(0.3f, 0.9f, 2.0f);
        }
        if (world == WorldId.Midorian2)
        {
            return new Color(2.0f, 1.6f, 0.3f);
        }
        if (world == WorldId.Pirate2)
        {
            return new Color(2.0f, 0.3f, 0.25f);
        }
        // 2026-12-12 (build #377 — Sol planet worlds): HDR
        // accents in each planet's accent colour, lifted to
        // emissive strength like the worlds above.
        if (world == WorldId.Mercury)
        {
            return new Color(1.55f, 1.38f, 1.20f);
        }
        if (world == WorldId.Venus)
        {
            return new Color(2.0f, 1.70f, 1.09f);
        }
        if (world == WorldId.Jupiter)
        {
            return new Color(2.0f, 1.29f, 0.71f);
        }
        if (world == WorldId.Saturn)
        {
            return new Color(2.0f, 1.77f, 1.25f);
        }
        if (world == WorldId.Uranus)
        {
            return new Color(1.02f, 1.93f, 2.0f);
        }
        if (world == WorldId.Neptune)
        {
            return new Color(0.44f, 0.78f, 2.0f);
        }
        if (world == WorldId.Pluto)
        {
            return new Color(1.76f, 1.88f, 2.0f);
        }
        return WorldTheme.ThemeColor(new Color(0.2f, 1.6f, 2.0f), world);
    }

    /// <summary>
    /// The spiral texture, generated once and cached (same
    /// pattern as ColorWheelPicker's wheel): 256×256, three
    /// arms winding outward (sin(angle*3 − r*12)), cyan at the
    /// centre fading to violet at the rim, transparent outside
    /// the circle and between the arms. The disc spins it in
    /// the flight loop; the texture itself never changes.
    /// </summary>
    private static Texture2D GetSpiralTexture(WorldId world)
    {
        // The Vossk spiral is a second cached texture — cyan
        // centre fading to violet at the rim in Terran, green
        // centre fading to dark green at the rim in Vossk.
        // 2026-12-05 (build #145 — Void homeworld): the Void
        // spiral is a third — bright pink centre fading to deep
        // magenta at the rim (the map row's provisional pink).
        // 2026-12-06 (build #186 — Martian Prime): the Mars
        // spiral is a fourth — bright orange centre fading to
        // dark rust at the rim (the MarsRustAccent theme).
        // 2026-12-08 (build #257 — three new worlds): the
        // Nivelian spiral is a fifth — bright blue centre fading
        // to deep blue at the rim; Midorian a sixth — bright
        // yellow centre fading to dark gold; Pirate a seventh —
        // bright red centre fading to dark red at the rim
        // (Jesse's sky / space colours for the worlds).
        // 2026-12-08 (build #260 — seven new worlds): spirals
        // eight to fourteen — Octopod teal, Grey grey, Bobolian
        // violet, Ceti orange, Leonid gold, Occular lime, Old
        // Ones magenta, each fading centre-bright to rim-dark
        // in the world's colours (design §7).
        // 2026-12-08 (build #264 — Kaamo World): spiral
        // fifteen — Kaamo dark red, bright crimson centre
        // fading to dark red at the rim (design §7).
        // 2026-12-08 (build #266 — Water World): spiral
        // sixteen — Water water blue, bright aqua centre
        // fading to deep water blue at the rim (design §7).
        // 2026-12-09 (build #307 — four duplicate worlds):
        // spirals seventeen to twenty — each reuses its
        // source world's colours (Vossk green, Nivelian blue,
        // Midorian yellow, Pirate red).
        if (world == WorldId.Void)
        {
            if (spiralTextureVoid != null)
            {
                return spiralTextureVoid;
            }
        }
        else if (world == WorldId.Mars)
        {
            if (spiralTextureMars != null)
            {
                return spiralTextureMars;
            }
        }
        else if (world == WorldId.Nivelian)
        {
            if (spiralTextureNivelian != null)
            {
                return spiralTextureNivelian;
            }
        }
        else if (world == WorldId.Midorian)
        {
            if (spiralTextureMidorian != null)
            {
                return spiralTextureMidorian;
            }
        }
        else if (world == WorldId.Pirate)
        {
            if (spiralTexturePirate != null)
            {
                return spiralTexturePirate;
            }
        }
        else if (world == WorldId.Octopod)
        {
            if (spiralTextureOctopod != null)
            {
                return spiralTextureOctopod;
            }
        }
        else if (world == WorldId.Grey)
        {
            if (spiralTextureGrey != null)
            {
                return spiralTextureGrey;
            }
        }
        else if (world == WorldId.Bobolian)
        {
            if (spiralTextureBobolian != null)
            {
                return spiralTextureBobolian;
            }
        }
        else if (world == WorldId.Ceti)
        {
            if (spiralTextureCeti != null)
            {
                return spiralTextureCeti;
            }
        }
        else if (world == WorldId.Leonid)
        {
            if (spiralTextureLeonid != null)
            {
                return spiralTextureLeonid;
            }
        }
        else if (world == WorldId.Occular)
        {
            if (spiralTextureOccular != null)
            {
                return spiralTextureOccular;
            }
        }
        else if (world == WorldId.OldOnes)
        {
            if (spiralTextureOldOnes != null)
            {
                return spiralTextureOldOnes;
            }
        }
        else if (world == WorldId.Kaamo)
        {
            if (spiralTextureKaamo != null)
            {
                return spiralTextureKaamo;
            }
        }
        else if (world == WorldId.Water)
        {
            if (spiralTextureWater != null)
            {
                return spiralTextureWater;
            }
        }
        else if (world == WorldId.Vossk2)
        {
            if (spiralTextureVossk2 != null)
            {
                return spiralTextureVossk2;
            }
        }
        else if (world == WorldId.Nivelian2)
        {
            if (spiralTextureNivelian2 != null)
            {
                return spiralTextureNivelian2;
            }
        }
        else if (world == WorldId.Midorian2)
        {
            if (spiralTextureMidorian2 != null)
            {
                return spiralTextureMidorian2;
            }
        }
        else if (world == WorldId.Pirate2)
        {
            if (spiralTexturePirate2 != null)
            {
                return spiralTexturePirate2;
            }
        }
        else if (world == WorldId.Mercury)
        {
            if (spiralTextureMercury != null)
            {
                return spiralTextureMercury;
            }
        }
        else if (world == WorldId.Venus)
        {
            if (spiralTextureVenus != null)
            {
                return spiralTextureVenus;
            }
        }
        else if (world == WorldId.Jupiter)
        {
            if (spiralTextureJupiter != null)
            {
                return spiralTextureJupiter;
            }
        }
        else if (world == WorldId.Saturn)
        {
            if (spiralTextureSaturn != null)
            {
                return spiralTextureSaturn;
            }
        }
        else if (world == WorldId.Uranus)
        {
            if (spiralTextureUranus != null)
            {
                return spiralTextureUranus;
            }
        }
        else if (world == WorldId.Neptune)
        {
            if (spiralTextureNeptune != null)
            {
                return spiralTextureNeptune;
            }
        }
        else if (world == WorldId.Pluto)
        {
            if (spiralTexturePluto != null)
            {
                return spiralTexturePluto;
            }
        }
        else if (WorldData.IsGenericPlanetWorld(world))
        {
            Texture2D cached = spiralTexturesDune[WorldData.GenericIndex(world)];
            if (cached != null)
            {
                return cached;
            }
        }
        else if (world == WorldId.Vossk)
        {
            if (spiralTextureVossk != null)
            {
                return spiralTextureVossk;
            }
        }
        else if (spiralTexture != null)
        {
            return spiralTexture;
        }
        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = "KahdorSpiral";
        Color32[] pixels = new Color32[size * size];
        Vector2 centre = new Vector2(size * 0.5f, size * 0.5f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 d = new Vector2(x, y) - centre;
                float r = d.magnitude / (size * 0.5f);
                int idx = y * size + x;
                if (r > 1f)
                {
                    pixels[idx] = new Color32(0, 0, 0, 0);
                    continue;
                }
                float angle = Mathf.Atan2(d.y, d.x);
                float wave = Mathf.Sin(angle * 3f - r * 12f);
                float arm = Mathf.Clamp01(wave * 0.5f + 0.5f);
                float core = Mathf.Clamp01(1f - r * 0.7f);
                float brightness = 0.25f + 0.75f * arm * core;
                Color col = WorldData.IsGenericPlanetWorld(world)
                    ? Color.Lerp(DuneData.AccentFor(world),
                        DuneData.AccentFor(world) * 0.35f, r)
                    : world == WorldId.Void
                    ? Color.Lerp(new Color(1.0f, 0.45f, 0.80f), new Color(0.6f, 0.10f, 0.50f), r)
                    : world == WorldId.Mars
                    ? Color.Lerp(new Color(1.0f, 0.55f, 0.15f), new Color(0.45f, 0.16f, 0.04f), r)
                    : world == WorldId.Nivelian
                    ? Color.Lerp(new Color(0.20f, 0.60f, 1.0f), new Color(0.05f, 0.20f, 0.60f), r)
                    : world == WorldId.Midorian
                    ? Color.Lerp(new Color(1.0f, 0.90f, 0.30f), new Color(0.60f, 0.45f, 0.05f), r)
                    : world == WorldId.Pirate
                    ? Color.Lerp(new Color(1.0f, 0.25f, 0.20f), new Color(0.50f, 0.05f, 0.05f), r)
                    : world == WorldId.Octopod
                    ? Color.Lerp(new Color(0.09f, 0.71f, 0.77f), new Color(0.02f, 0.30f, 0.35f), r)
                    : world == WorldId.Grey
                    ? Color.Lerp(new Color(0.75f, 0.75f, 0.78f), new Color(0.25f, 0.25f, 0.28f), r)
                    : world == WorldId.Bobolian
                    ? Color.Lerp(new Color(0.55f, 0.35f, 1.0f), new Color(0.20f, 0.08f, 0.45f), r)
                    : world == WorldId.Ceti
                    ? Color.Lerp(new Color(1.0f, 0.60f, 0.15f), new Color(0.45f, 0.18f, 0.03f), r)
                    : world == WorldId.Leonid
                    ? Color.Lerp(new Color(1.0f, 0.80f, 0.20f), new Color(0.50f, 0.35f, 0.02f), r)
                    : world == WorldId.Occular
                    ? Color.Lerp(new Color(0.65f, 0.90f, 0.10f), new Color(0.20f, 0.40f, 0.02f), r)
                    : world == WorldId.OldOnes
                    ? Color.Lerp(new Color(0.90f, 0.25f, 1.0f), new Color(0.40f, 0.05f, 0.45f), r)
                    : world == WorldId.Kaamo
                    ? Color.Lerp(new Color(1.0f, 0.15f, 0.20f), new Color(0.35f, 0.02f, 0.05f), r)
                    : world == WorldId.Water
                    ? Color.Lerp(new Color(0.15f, 0.75f, 1.0f), new Color(0.03f, 0.18f, 0.30f), r)
                    : world == WorldId.Vossk2
                    ? Color.Lerp(new Color(0.20f, 1.0f, 0.45f), new Color(0.05f, 0.55f, 0.20f), r)
                    : world == WorldId.Nivelian2
                    ? Color.Lerp(new Color(0.20f, 0.60f, 1.0f), new Color(0.05f, 0.20f, 0.60f), r)
                    : world == WorldId.Midorian2
                    ? Color.Lerp(new Color(1.0f, 0.90f, 0.30f), new Color(0.60f, 0.45f, 0.05f), r)
                    : world == WorldId.Pirate2
                    ? Color.Lerp(new Color(1.0f, 0.25f, 0.20f), new Color(0.50f, 0.05f, 0.05f), r)
                    : world == WorldId.Mercury
                    ? Color.Lerp(new Color(0.85f, 0.76f, 0.66f), new Color(0.30f, 0.26f, 0.22f), r)
                    : world == WorldId.Venus
                    ? Color.Lerp(new Color(1.0f, 0.85f, 0.55f), new Color(0.55f, 0.42f, 0.18f), r)
                    : world == WorldId.Jupiter
                    ? Color.Lerp(new Color(1.0f, 0.65f, 0.35f), new Color(0.50f, 0.28f, 0.12f), r)
                    : world == WorldId.Saturn
                    ? Color.Lerp(new Color(1.0f, 0.88f, 0.62f), new Color(0.55f, 0.45f, 0.25f), r)
                    : world == WorldId.Uranus
                    ? Color.Lerp(new Color(0.50f, 0.95f, 1.0f), new Color(0.15f, 0.45f, 0.50f), r)
                    : world == WorldId.Neptune
                    ? Color.Lerp(new Color(0.25f, 0.45f, 1.0f), new Color(0.05f, 0.12f, 0.50f), r)
                    : world == WorldId.Pluto
                    ? Color.Lerp(new Color(0.85f, 0.90f, 1.0f), new Color(0.35f, 0.40f, 0.48f), r)
                    : world == WorldId.Vossk
                    ? Color.Lerp(new Color(0.20f, 1.0f, 0.45f), new Color(0.05f, 0.55f, 0.20f), r)
                    : Color.Lerp(new Color(0.15f, 0.85f, 1f), new Color(0.7f, 0.3f, 1f), r);
                byte a = (byte)(Mathf.Clamp01(brightness) * 255f);
                pixels[idx] = new Color32(
                    (byte)(Mathf.Clamp01(col.r) * 255f),
                    (byte)(Mathf.Clamp01(col.g) * 255f),
                    (byte)(Mathf.Clamp01(col.b) * 255f),
                    a);
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        if (world == WorldId.Void)
        {
            spiralTextureVoid = tex;
        }
        else if (world == WorldId.Mars)
        {
            spiralTextureMars = tex;
        }
        else if (world == WorldId.Nivelian)
        {
            spiralTextureNivelian = tex;
        }
        else if (world == WorldId.Midorian)
        {
            spiralTextureMidorian = tex;
        }
        else if (world == WorldId.Pirate)
        {
            spiralTexturePirate = tex;
        }
        else if (world == WorldId.Octopod)
        {
            spiralTextureOctopod = tex;
        }
        else if (world == WorldId.Grey)
        {
            spiralTextureGrey = tex;
        }
        else if (world == WorldId.Bobolian)
        {
            spiralTextureBobolian = tex;
        }
        else if (world == WorldId.Ceti)
        {
            spiralTextureCeti = tex;
        }
        else if (world == WorldId.Leonid)
        {
            spiralTextureLeonid = tex;
        }
        else if (world == WorldId.Occular)
        {
            spiralTextureOccular = tex;
        }
        else if (world == WorldId.OldOnes)
        {
            spiralTextureOldOnes = tex;
        }
        else if (world == WorldId.Kaamo)
        {
            spiralTextureKaamo = tex;
        }
        else if (world == WorldId.Water)
        {
            spiralTextureWater = tex;
        }
        else if (world == WorldId.Vossk2)
        {
            spiralTextureVossk2 = tex;
        }
        else if (world == WorldId.Nivelian2)
        {
            spiralTextureNivelian2 = tex;
        }
        else if (world == WorldId.Midorian2)
        {
            spiralTextureMidorian2 = tex;
        }
        else if (world == WorldId.Pirate2)
        {
            spiralTexturePirate2 = tex;
        }
        else if (world == WorldId.Mercury)
        {
            spiralTextureMercury = tex;
        }
        else if (world == WorldId.Venus)
        {
            spiralTextureVenus = tex;
        }
        else if (world == WorldId.Jupiter)
        {
            spiralTextureJupiter = tex;
        }
        else if (world == WorldId.Saturn)
        {
            spiralTextureSaturn = tex;
        }
        else if (world == WorldId.Uranus)
        {
            spiralTextureUranus = tex;
        }
        else if (world == WorldId.Neptune)
        {
            spiralTextureNeptune = tex;
        }
        else if (world == WorldId.Pluto)
        {
            spiralTexturePluto = tex;
        }
        else if (WorldData.IsGenericPlanetWorld(world))
        {
            spiralTexturesDune[WorldData.GenericIndex(world)] = tex;
        }
        else if (world == WorldId.Vossk)
        {
            spiralTextureVossk = tex;
        }
        else
        {
            spiralTexture = tex;
        }
        return tex;
    }

    /// <summary>
    /// Steer the vehicle into the portal with external input
    /// (the NPC path — while it is set, the stick is ignored
    /// and the STOP latch is ignored, so the player cannot
    /// fight the flight, and it cannot stall on a latched
    /// STOP). Steering is the autopilot's formula (heading
    /// diff / 25, clamped); in the air the throttle is pitch
    /// toward the portal's elevation (same FlyMaxPitchAngle
    /// the autopilot uses), on the ground it is full forward.
    /// Forward speed is the normal cruise (fly 0.6 / dive 0.4
    /// / ground uncapped — guaranteed by EnsureKahdorCruise).
    /// Through = within 5 m of the centre, or past the portal
    /// plane inside the 8 m opening. 8 s timeout aborts.
    /// </summary>
    private IEnumerator FlyThroughPortal()
    {
        float elapsed = 0f;
        bool arrived = false;
        bool lost = false;
        while (elapsed < PortalTimeout)
        {
            VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null)
            {
                lost = true;
                break;
            }
            if (portalRoot == null)
            {
                // Aborted (AbortJump destroyed the portal).
                break;
            }
            // 2026-12-07 (build #224): a stunt tapped during the
            // flight would zero the steering and own flyPitch (see
            // BeginJumpNow) — the ship would loop around the ring
            // instead of threading it. Cancel it the frame it
            // starts, so the flight steering always owns the ship.
            if (vc.IsSpecialManeuverRunning)
            {
                vc.CancelManeuver();
            }
            // 2026-12-05 (build #143): shared with the hold —
            // the vortex animates identically in both phases.
            AnimatePortal(Time.deltaTime);
            Vector3 toPortal = portalCentre - vc.transform.position;
            float dist = toPortal.magnitude;
            float steer;
            float throttle;
            if (JumpGateSystem.IsInSpace && vc.IsFlying)
            {
                // Build #404: space steering in ship-local axes.
                // Manual space flight is own-axis (steer = yaw
                // about ship up, throttle = pitch about ship
                // right, velocity along the nose), so the sky
                // heading/elevation formula below steers a
                // pitched/rolled ship in circles. Local x/y of
                // the portal direction is exactly the yaw/pitch
                // error: portal right => steer right, portal
                // above the nose => pitch up.
                // Build #443: steer in the true nose frame,
                // not transform space — transform carries
                // the visual lean (build #392), which put
                // both the portal and this error off-axis.
                Vector3 dirToPortal = dist > 0.001f
                    ? toPortal / dist : vc.NoseForward;
                Vector3 nose = vc.NoseForward;
                if (nose.sqrMagnitude < 0.001f)
                {
                    nose = vc.transform.forward;
                }
                nose.Normalize();
                Vector3 frameUp = vc.CameraFrameUp;
                frameUp -= nose * Vector3.Dot(frameUp, nose);
                if (frameUp.sqrMagnitude < 0.001f)
                {
                    frameUp = vc.transform.up;
                    frameUp -= nose * Vector3.Dot(frameUp, nose);
                }
                frameUp.Normalize();
                Vector3 frameRight = Vector3.Cross(frameUp, nose);
                steer = Mathf.Clamp(
                    Vector3.Dot(dirToPortal, frameRight) * 2f, -1f, 1f);
                throttle = Mathf.Clamp(
                    Vector3.Dot(dirToPortal, frameUp) * 2f, -1f, 1f);
            }
            else
            {
                Vector3 flat = new Vector3(toPortal.x, 0f, toPortal.z);
                float headingToPortal = flat.sqrMagnitude > 0.001f
                    ? Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg
                    : vc.transform.eulerAngles.y;
                float headingDiff = Mathf.DeltaAngle(vc.transform.eulerAngles.y, headingToPortal);
                steer = Mathf.Clamp(headingDiff / 25f, -1f, 1f);
                if (vc.IsFlying || vc.IsDiving)
                {
                    float elevation = Mathf.Atan2(toPortal.y, flat.magnitude) * Mathf.Rad2Deg;
                    throttle = Mathf.Clamp(elevation / VehicleController.FlyMaxPitchAngle, -1f, 1f);
                }
                else
                {
                    throttle = 1f;
                }
            }
            vc.SetExternalInput(steer, throttle, false);
            float plane = Vector3.Dot(toPortal, portalForward);
            Vector3 lateral = toPortal - portalForward * plane;
            // Build #443: the portal opened PortalMinDistance
            // directly ahead but the boundary is nearer than
            // that — the vehicle can never cross the portal
            // plane, so arriving at the boundary aligned with
            // the ring counts as flying through it.
            bool atBoundary = portalPlacedDistance
                    > portalBoundaryDistance + 0.001f
                && lateral.magnitude < PortalRingRadius
                && plane <= portalPlacedDistance
                    - portalBoundaryDistance + 0.05f;
            if (dist < PortalThroughDistance || (plane < 0f && lateral.magnitude < PortalRingRadius) || atBoundary)
            {
                arrived = true;
                break;
            }
            elapsed += Time.deltaTime;
            yield return null;
        }
        if (arrived)
        {
            // 2026-12-04 (build #105): the teleport reports
            // success now — a throw used to kill this coroutine
            // before EndJump, stranding JumpInProgress = true
            // forever and leaving the player half-jumped with no
            // toast. On failure the named refusal is already
            // shown by TeleportToDestination, so EndJump takes
            // Failed (no second toast) — the portal still
            // despawns, the slider restores and the flag drops,
            // so the next jump works.
            bool teleported = TeleportToDestination();
            // 2026-12-05 (build #145 — Void homeworld): the
            // Vossk travel log is the Vossk diagnostic — no Void
            // arrivals in it (see InterWorldJumpRoutine).
            if (teleported && target.World != WorldId.Void)
            {
                VosskTravelLog.RecordArrived("Kahdor", target.World);
            }
            EndJump(teleported ? JumpEnd.Arrived : JumpEnd.Failed);
        }
        else if (lost)
        {
            EndJump(JumpEnd.LostVehicle);
        }
        else if (portalRoot == null)
        {
            EndJump(JumpEnd.Cancelled);
        }
        else
        {
            EndJump(JumpEnd.Timeout);
        }
    }

    /// <summary>
    /// Arrival, per destination kind. The WORLD is set before
    /// the teleport runs (same frame — coroutine code between
    /// yields, no Update runs in between), so every world-aware
    /// lookup below (return gate, mine return point, space
    /// clamp, theme) reads the destination world; the setter
    /// applies the theme, and is a no-op when unchanged. The
    /// mode is set before the teleport the same way, so no
    /// follow step can yank the vehicle back: a diver surfaces
    /// first (ExitDiveToFly — FollowDive would clamp a teleported
    /// diver to y = −1.5), a flyer lands first where the
    /// landing is legal, and the mine / space funnels set their
    /// own flags. No forced DockNow — the garage prompt /
    /// INTERACT takes it from there, like a jumpgate arrival.
    /// 2026-12-04 (build #105): checked, like the gate's
    /// teleport — this used to run bare inside the portal
    /// flight, so a throw left CurrentWorld already flipped
    /// with the player still in the origin world (half-jump,
    /// no toast) and killed the coroutine before EndJump,
    /// stranding JumpInProgress = true forever. Now a throw
    /// rolls the world back, records the failure and toasts it
    /// named, and the caller ends the jump Failed (portal
    /// despawned, slider restored, flag dropped) instead of
    /// dying mid-flight. Returns false when nothing moved.
    /// </summary>
    private bool TeleportToDestination()
    {
        VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
        if (vc == null)
        {
            return false;
        }
        WorldId origin = GameManager.CurrentWorld;
        try
        {
        float yaw = vc.transform.eulerAngles.y;
        // 2026-12-02 (galaxy map, build 22 — Kahdor cross-world):
        // the world first (see the doc comment above).
        GameManager.CurrentWorld = target.World;
        // Zone-flag handoff — the same-world refusals in
        // BeginJump already prevent these combinations, but the
        // cross-world jump bypasses them, so the arrival must
        // leave exactly one zone flag set:
        //  * a non-mine arrival from underground leaves the mine
        //    (the mine flag has no rendering tied to it — the
        //    gateway funnel is what normally clears it);
        //  * a mine arrival from space leaves space first
        //    (restore ground rendering at the current spot —
        //    the gateway funnel never touches IsInSpace).
        if (target.Kind != TargetLockSystem.StationKind.Mine && !target.IsMineExit && MineGateway.IsUnderground)
        {
            MineGateway.ClearUnderground();
        }
        if (target.Kind == TargetLockSystem.StationKind.Mine && JumpGateSystem.IsInSpace)
        {
            JumpGateSystem.TeleportPlayer(vc.transform.position, yaw, false);
        }
        if (target.IsInterWorldGate)
        {
            // The inter-world gate row: arrive 40 m short of the
            // destination world's gate, facing it — arriving AT
            // the centre would fire its trigger (sphere r14)
            // and jump the player straight back. Flying, in
            // space, like the Space-kind arrival below.
            if (vc.IsDiving)
            {
                vc.ExitDiveToFly();
            }
            if (!vc.IsFlying)
            {
                vc.ToggleFly();
            }
            // 2026-12-05 (build #145 — Void homeworld): the
            // arrival is per-PAIR — a Vossk arrival from Void
            // lands at the east ring (28760, 250, 400) yaw 90°,
            // from Terran at the west ring (28840, 250, -400)
            // yaw 270°. 2026-12-06 (build #172 — Terran<->Void
            // pair): a Terran arrival from Void lands at the
            // east ring (8760, 250, 400) yaw 90°, a Void arrival
            // from Terran at the east ring (48840, 250, 400)
            // yaw 270°. `origin` was captured before CurrentWorld
            // flipped to the destination above.
            // Build #404: the Khador gate row is the ONE system
            // gate (build #403) — arrive at THAT ring, not the
            // legacy pair slot for (origin, target), which has
            // no ring standing unless origin is the pair-A
            // neighbour. 90 m short on its axis, heading AWAY
            // (GateArrivalOffset, like the gate's own arrival),
            // so arrival is clear and never chain-jumps.
            Vector3 sysGatePos = JumpGateSystem.SystemGatePositionFor(target.World);
            float sysGateYaw = JumpGateSystem.SystemGateYawFor(target.World);
            Vector3 sysGateForward = new Vector3(
                Mathf.Sin(sysGateYaw * Mathf.Deg2Rad), 0f,
                Mathf.Cos(sysGateYaw * Mathf.Deg2Rad));
            Vector3 gatePos = sysGatePos
                - sysGateForward * JumpGateSystem.GateArrivalOffset;
            JumpGateSystem.TeleportPlayer(gatePos, sysGateYaw + 180f, true);
            // 2026-12-04 (build 89): arriving 40 m short is not
            // enough on its own — flying forward through the ring
            // still fires its trigger, and this arrival never
            // re-armed the cooldown the way the gate's own arrival
            // does (10 s), so a Kahdor gate jump bounced the player
            // straight back to the origin world. Re-arm it here.
            JumpGateSystem.RearmInterWorldCooldown();
            return true;
        }
        if (target.IsJumpgate && target.IsGroundJumpgate)
        {
            // 2026-12-11 (build #347 — Jesse: the local jump
            // gate listed while he is IN that world): the
            // current world's GROUND gate row — arrive 40 m
            // short of the gate above the Sky Station, on its
            // forward axis (GroundGateYaw 225°, so local
            // (-28.3, 300, -28.3) + world offset), facing the
            // gate (yaw 45°). Flying, on the ground side
            // (toSpace false) — the same arrival shape as the
            // Stunt Area row. NO cooldown re-arm, unlike the
            // return-gate arrival below: cruising forward
            // through the ring must fire the jump to space,
            // and the shared 10 s cooldown would block it.
            // Arriving 40 m short keeps the r14 trigger from
            // firing on arrival itself.
            if (vc.IsDiving)
            {
                vc.ExitDiveToFly();
            }
            if (!vc.IsFlying)
            {
                vc.ToggleFly();
            }
            Vector3 groundGateForward = new Vector3(
                Mathf.Sin(JumpGateSystem.GroundGateYaw * Mathf.Deg2Rad), 0f,
                Mathf.Cos(JumpGateSystem.GroundGateYaw * Mathf.Deg2Rad));
            Vector3 groundGatePos = JumpGateSystem.GroundGatePositionFor(GameManager.CurrentWorld)
                + groundGateForward * 40f;
            JumpGateSystem.TeleportPlayer(groundGatePos, JumpGateSystem.GroundGateYaw + 180f, false);
            return true;
        }
        if (target.IsJumpgate)
        {
            // The jumpgate row (return gate): arrive 40 m short
            // of the return gate, on the station side, facing
            // the gate — arriving AT the gate centre would fire
            // its trigger (sphere r14) and jump the player
            // straight back to the ground. The gate's +Z axis
            // points at the station (ReturnGateYaw −54°), so the
            // approach is gate + axis*40 and the facing is the
            // yaw + 180°.
            // 2026-12-07 (build #204 — Jesse: the Khador Drive
            // does not work for space gates): two gaps the
            // inter-world row does not have. (1) The arrival is a
            // space arrival — a ground-origin jump (the other
            // worlds' gate rows are offered from the ground)
            // arrived here in drive mode; ensure flying first,
            // like the Space / InterWorldGate arrivals. (2) 40 m
            // short is not enough on its own: the ship cruises
            // forward at the slider fraction and enters the r14
            // trigger ~1 s later, and TeleportPlayer never arms
            // the jump cooldown — so it jumped straight back to
            // the ground. Re-arm it here, like the inter-world
            // arrival does (#83/#84: 10 s covers down to
            // 2.6 m/s; a deliberate return through the ring
            // after 10 s still jumps back, as designed).
            if (vc.IsDiving)
            {
                vc.ExitDiveToFly();
            }
            if (!vc.IsFlying)
            {
                vc.ToggleFly();
            }
            Vector3 gateForward = new Vector3(
                Mathf.Sin(JumpGateSystem.ReturnGateYaw * Mathf.Deg2Rad), 0f,
                Mathf.Cos(JumpGateSystem.ReturnGateYaw * Mathf.Deg2Rad));
            // 2026-12-02 (galaxy map, build 18 — Vossk copy, build
            // 22 cross-world): the return gate of the DESTINATION
            // world's space — CurrentWorld was set to it above, so
            // this is the Vossk gate for a Vossk jump. The Terran
            // static would drop a Vossk-space jump 20 km west, at
            // the Terran gate.
            // Build #404: 90 m clear heading AWAY, like every
            // gate arrival since #403 — 40 m facing the ring
            // cruised into the trigger inside the 60 m arrival
            // grace and sat blocked in the ring.
            Vector3 pos = JumpGateSystem.ReturnGatePositionFor(GameManager.CurrentWorld)
                + gateForward * JumpGateSystem.GateArrivalOffset;
            JumpGateSystem.TeleportPlayer(pos, JumpGateSystem.ReturnGateYaw, true);
            JumpGateSystem.RearmInterWorldCooldown();
            return true;
        }
        if (target.IsMineExit)
        {
            // Mine exit (underground only): the surface return
            // point — the same pad the return portal delivers
            // to (see MineGateway.TeleportToSurface). Matched by
            // flag, not by name, so the other world's row can
            // carry its " — Vossk" suffix.
            // 2026-12-02 (galaxy map, build 22 — Kahdor
            // cross-world): the return point of the DESTINATION
            // world's mine — CurrentWorld was set to it above,
            // so this is (20040, -20) for a Vossk exit, (40,
            // -20) for a Terran one.
            Vector2 returnXZ = MineGateway.SurfaceReturnXZFor(GameManager.CurrentWorld);
            float groundY = TerrainGenerator.SampleHeight(returnXZ.x, returnXZ.y);
            Vector3 pos = new Vector3(returnXZ.x, groundY, returnXZ.y);
            MineGateway gateway = UnityEngine.Object.FindFirstObjectByType<MineGateway>();
            if (gateway != null)
            {
                gateway.TeleportPlayer(pos, MineGateway.SurfaceReturnYaw, false);
            }
            return true;
        }
        if (target.IsStuntGate)
        {
            // 2026-12-04 (build #90, Jesse): the Crash Drive
            // gate row — arrive 40 m short of the Terran gate
            // on the Dusthaven (approach) side, facing it
            // (yaw 45) — arriving AT the centre would fire its
            // trigger and jump the player straight into the
            // stunt area (the inter-world gate row's rule).
            // Grounded on the planet, like the Ground-kind
            // arrival below (a flyer lands first — ToggleFly
            // refuses in space, so a space jump arrives flying
            // at the gate, gate style, and lands by hand).
            // Terran only — the row only exists in Terran (the
            // stunt area is Terran-only), so the StuntGate
            // statics are the right gate.
            if (vc.IsFlying && !JumpGateSystem.IsInSpace)
            {
                vc.ToggleFly();
            }
            Vector3 pos = StuntGate.TerranGateApproachPosition;
            JumpGateSystem.TeleportPlayer(pos, StuntGate.TerranGateApproachYaw, false);
            vc.SnapToGround();
            return true;
        }
        switch (target.Kind)
        {
            case TargetLockSystem.StationKind.Ground:
            {
                // 2026-12-09 (build #307 — Jesse, 01:11 EST):
                // the Water world-level arrival — the Khador
                // menu's "Water World" row (AddHomeworldRow in
                // TargetLockSystem: Kind Ground, Position =
                // SpawnPadFor(Water), Name "Water World") — ends
                // ABOVE the water, flying, 5 m above the surface
                // (WaterY -1, so y 4), instead of on the seabed
                // (GroundHeight.At at the pad is the ocean
                // floor — the old arrival dropped the player
                // underwater). Sky-kind pattern: ExitDiveToFly
                // + ToggleFly. Gated on exactly the world-row
                // distinction (Water + Ground + the spawn-pad
                // position): a Khador jump to a SPECIFIC Water
                // underwater station is Kind Water and takes the
                // Water case below, unchanged; the new Water oil
                // rigs are Ground-kind but at rig positions, never
                // the spawn pad, so they still arrive on their
                // decks via the normal path below.
                if (target.World == WorldId.Water
                    && target.Position == GalaxyTravel.SpawnPadFor(WorldId.Water))
                {
                    if (vc.IsDiving)
                    {
                        vc.ExitDiveToFly();
                    }
                    if (!vc.IsFlying)
                    {
                        vc.ToggleFly();
                    }
                    Vector3 waterPos = new Vector3(target.Position.x, OceanBuilder.WaterY + 5f, target.Position.z);
                    JumpGateSystem.TeleportPlayer(waterPos, yaw, false);
                    break;
                }
                // Land towns + the oil rig: grounded, on the
                // ground height at the pad — GroundHeight.At is
                // deck-aware, so the rig arrives on its +6 m
                // deck, not the seabed. A flyer lands first on
                // the planet (ToggleFly refuses in space — there
                // the vehicle arrives flying at the pad, gate
                // style, and lands by hand).
                if (vc.IsFlying && !JumpGateSystem.IsInSpace)
                {
                    vc.ToggleFly();
                }
                float groundY = GroundHeight.At(target.Position.x, target.Position.z);
                JumpGateSystem.TeleportPlayer(new Vector3(target.Position.x, groundY, target.Position.z), yaw, false);
                vc.SnapToGround();
                break;
            }
            case TargetLockSystem.StationKind.Sky:
            {
                // Sky station: flying, 5 m above the disc
                // centre. A diver surfaces first; a grounded
                // vehicle takes off.
                if (vc.IsDiving)
                {
                    vc.ExitDiveToFly();
                }
                if (!vc.IsFlying)
                {
                    vc.ToggleFly();
                }
                Vector3 pos = target.Position + new Vector3(0f, 5f, 0f);
                JumpGateSystem.TeleportPlayer(pos, yaw, false);
                break;
            }
            case TargetLockSystem.StationKind.Water:
            {
                // Water stations: teleport to the station depth
                // as-is. A flyer or a grounded vehicle converts
                // to diving on the next frame (the dive-entry
                // check); a diver stays diving. No mode call
                // needed here.
                JumpGateSystem.TeleportPlayer(target.Position, yaw, false);
                break;
            }
            case TargetLockSystem.StationKind.Space:
            {
                // Space station / moon station: flying, in
                // space, at the pad. A diver surfaces first; a
                // grounded vehicle takes off. From the ground
                // this skips the gate leg entirely — that is
                // what the drive is for.
                if (vc.IsDiving)
                {
                    vc.ExitDiveToFly();
                }
                if (!vc.IsFlying)
                {
                    vc.ToggleFly();
                }
                JumpGateSystem.TeleportPlayer(target.Position, yaw, true);
                break;
            }
            case TargetLockSystem.StationKind.Mine:
            {
                // Mine stations: grounded underground, at the
                // pad. The gateway funnel lands a flyer first
                // and sets the flag (see MineGateway.TeleportPlayer
                // — the land-first runs before the flag is set).
                MineGateway gateway = UnityEngine.Object.FindFirstObjectByType<MineGateway>();
                if (gateway != null)
                {
                    gateway.TeleportPlayer(target.Position, yaw, true);
                }
                break;
            }
        }
        }
        catch (System.Exception e)
        {
            // The world was set first (see the doc comment) — a
            // throw after that leaves the player half-jumped:
            // CurrentWorld says the destination, the vehicle is
            // still in the origin world. Roll it back (same
            // pattern as the gate's checked teleport, build 89)
            // and refuse with the exception named, instead of
            // dying silently inside the portal flight.
            if (GameManager.CurrentWorld != origin)
            {
                GameManager.CurrentWorld = origin;
            }
            Debug.LogError("[KahdorJump] Teleport to "
                + GalaxyTravel.DisplayName(target.World) + " failed: "
                + LoadingScreen.FormatError(e));
            Debug.LogException(e);
            // 2026-12-05 (build #145 — Void homeworld): no Void
            // failures in the Vossk travel log (see above).
            if (target.World != WorldId.Void)
            {
                VosskTravelLog.RecordTeleportFailure("Kahdor", target.World, e);
            }
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Couldn't jump to the "
                    + GalaxyTravel.DisplayName(target.World) + " ("
                    + LoadingScreen.FormatError(e) + ")", 8f);
            }
            return false;
        }
        return true;
    }

    /// <summary>
    /// Every exit runs through here: external input cleared
    /// (the player has the stick back), the portal destroyed,
    /// the speed slider restored, the flag dropped. The portal
    /// can never outlive the jump, and a second portal can
    /// never be left behind — BeginJump refuses while one is
    /// in progress, and the next jump builds a fresh portal.
    /// </summary>
    private void EndJump(JumpEnd reason)
    {
        VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
        if (vc != null)
        {
            vc.ClearExternalInput();
        }
        if (portalRoot != null)
        {
            UnityEngine.Object.Destroy(portalRoot);
        }
        portalRoot = null;
        spiralDisc = null;
        innerRing = null;
        spiralDiscMat = null;
        if (savedSpeedSliderValid)
        {
            MobileControls controls = MobileControls.Instance;
            if (controls != null)
            {
                controls.RestoreSpeedSliderFraction(savedSpeedSlider);
            }
            savedSpeedSliderValid = false;
        }
        JumpInProgress = false;
        abortRequested = false;
        // Build #416 (Jesse): only an arrived jump keeps the
        // Energy Cells — abort / timeout / failure / lost
        // vehicle refunds them in full, so cancelling never
        // eats cells.
        bool refundedCell = false;
        if (energyCellsCharged > 0)
        {
            int refund = energyCellsCharged;
            energyCellsCharged = 0;
            if (reason != JumpEnd.Arrived
                && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCargo(
                    CommodityId.EnergyCells, refund);
                refundedCell = true;
            }
        }
        if (HUD.IsCreated)
        {
            switch (reason)
            {
                case JumpEnd.Arrived:
                    HUD.Instance.ShowMessage("Arrived — " + target.Name, 3f);
                    break;
                case JumpEnd.Timeout:
                    HUD.Instance.ShowMessage("Kahdor jump failed — portal closed"
                        + (refundedCell ? " (Energy Cells refunded)" : ""), 3f);
                    break;
                case JumpEnd.Cancelled:
                    HUD.Instance.ShowMessage("Kahdor jump cancelled"
                        + (refundedCell ? " (Energy Cells refunded)" : ""), 2f);
                    break;
                case JumpEnd.LostVehicle:
                    break;
                case JumpEnd.Failed:
                    // 2026-12-04 (build #105): the teleport
                    // failed — the named refusal toast is already
                    // showing (8 s), so no second toast here.
                    break;
            }
        }
    }
}

}
