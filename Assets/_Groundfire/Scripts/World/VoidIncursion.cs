// Groundfire — Void incursions (build #422, Jesse): "add random
// incursions on every planet by void NPCs flying through the air,
// attacking everything on the ground. A wormhole should open up when
// the Void incursion begins on a planet and then an on-screen
// message should tell what's going on, and an audio voice telling
// what's going on, like a planetary announcement."
//
// One controller, ensured from GameManager.Start. While the player
// is on a planet surface/sky (not space, not underground, not
// docked), a random timer runs: first incursion 75–150 s after
// arriving on a planet, then every 4–7 minutes (Jewel's calls).
// The wormhole opens in the sky near the player (spinning purple
// rings + dark core + light), the HUD message + announcement voice
// fire, and 5 hostile Void ships emerge staggered, then strafe
// everything on the ground: ground NPCs take real damage (no
// provoke/standing cost — the Void shot them), towns and the
// player on the ground are strafed with tracers/impacts, and the
// ships' own hostile AI hunts Keith in the air as usual.
// Excluded: Void Boss system (no planet). Every other planet —
// water and Void itself included — can be hit.
//
// Build #516 (Jesse 2026-12-24): Black Hole incursions
// alternate with the Void incursions on the same timer —
// Void, then Black Hole, then Void... In a Black Hole
// incursion 15 alien ID4 fighter craft invade the current
// planet, emerging from the portal and strafing the ground
// with purple energy plasma blasts (NpcAI.MarkBlackHoleAlien;
// the same purple fire as the fighters at The Black Hole).
// Same planet rules/exclusions as the Void incursions (main
// menu, space, underground, docked, Dune system, Void Boss /
// Black Hole space areas). HUD message names the invasion.
// Build #517 (Jesse 2026-12-24): "Add an Unknown Alien
// Invasion announcement coming from a black hole when the
// id4 incursions begin, similar tone and request" — three
// recorded planetary-announcement clips in the same announcer
// voice/tone as the Void ones (Audio/Incursion/
// blackhole_announce_1..3) now play when a Black Hole
// incursion begins, with the announcer portrait and music
// ducking, exactly like the Void announcement.
// First incursion of a session is Void, as before (Jewel's
// call, flagged); alternation persists across planets.
//
// Build #427 (Jesse 2026-12-19): "The void incursions should not
// happen in the dune system." All 24 Dune worlds (Arrakis..Sikun,
// WorldData.IsDuneWorld) are excluded: no timer, no wormhole, no
// message, no announcement there, and arriving in the Dune system
// mid-incursion cancels the live incursion. IsDuneWorld is the
// Dune-only helper — GoF2/Neox/Extra generic worlds still get
// incursions.
//
// Build #425 (Jesse): incursions must not start until the user
// starts a new game or loads an existing game — the planet-wide
// alert must never play on the main menu screen before a game is
// even loaded. The menu backdrop has a live player vehicle parked
// on Terran, so OnPlanet alone was true behind the menu and the
// timer/announcement ran there. GameInProgress() gates the whole
// controller on the main menu being hidden; while it shows, the
// timer is held reset, any live incursion is cancelled (wormhole
// hidden, announcement stopped, music un-ducked), and the first
// 75-150 s timer only starts once play actually begins.
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public class VoidIncursion : MonoBehaviour
    {
        public const float FirstMinSeconds = 75f;
        public const float FirstMaxSeconds = 150f;
        public const float RepeatMinSeconds = 240f;
        public const float RepeatMaxSeconds = 420f;
        public const int ShipCount = 5;
        // Build #516 (Jesse): Black Hole incursion size.
        public const int BlackHoleShipCount = 15;
        public const float WormholeOpenSeconds = 2.5f;
        public const float ShipStaggerSeconds = 0.7f;
        public const float StrafeIntervalSeconds = 1.1f;
        public const float GroundNpcDamage = 120f;
        // v657 (Jesse): pirate space incursions.
        public const float PirateSpawnChance = 0.30f;
        public const int PirateShipCount = 5;
        public const float PirateFirstMinSeconds = 30f;
        public const float PirateFirstMaxSeconds = 60f;

        private static VoidIncursion instance;

        // 2026-12-28 (Jesse, v592): true while an Unknown
        // Alien (Black Hole alien fighter) incursion is live
        // — AudioManager plays the Independence Day battle
        // music for its duration.
        public static bool AlienIncursionActive
        {
            get
            {
                return instance != null
                    && instance.incursionStartAt >= 0f
                    && instance.incursionIsBlackHole;
            }
        }

        // v657 (Jesse): true while a pirate space incursion
        // is live — AudioManager plays the pirate battle
        // music (Space_Battle_Full) for its duration.
        public static bool PirateIncursionActive
        {
            get { return instance != null && instance.pirateActive; }
        }

        public static void Ensure()
        {
            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("VoidIncursion");
            instance = go.AddComponent<VoidIncursion>();
        }

        private WorldId lastWorld;
        private bool wasOnPlanet;
        private float nextIncursionAt = -1f;
        private float incursionStartAt = -1f;
        private int shipsSpawned;
        // Build #516: incursion kind alternates Void / Black
        // Hole. nextIsBlackHole flips at every BeginIncursion.
        private bool nextIsBlackHole;
        private bool incursionIsBlackHole;
        private int incursionShipCount = ShipCount;
        private Vector3 wormholePos;
        private WorldId incursionWorld;
        private readonly List<NpcAI> ships = new List<NpcAI>();
        private float nextStrafeAt;
        private int strafeIndex;
        // v657 pirate space incursion state.
        private bool pirateWasInSpace;
        private WorldId pirateWorld;
        private float pirateNextCheckAt = -1f;
        private bool pirateActive;
        private float pirateStartAt = -1f;
        private int pirateShipsSpawned;
        private Vector3 piratePos;
        private readonly List<NpcAI> pirateShips = new List<NpcAI>();

        private GameObject wormholeObj;
        private readonly List<LineRenderer> rings = new List<LineRenderer>();
        private Light wormholeLight;
        private AudioSource announceSource;
        private readonly List<AudioClip> announceClips = new List<AudioClip>();
        // Build #517: Black Hole "Unknown Alien Invasion"
        // announcement clips, same announcer voice as the Void
        // ones, picked without repeating the last one played.
        private readonly List<AudioClip> blackHoleAnnounceClips =
            new List<AudioClip>();
        private int lastAnnounce = -1;
        private int lastBlackHoleAnnounce = -1;
        private readonly List<LineRenderer> tracers = new List<LineRenderer>();
        private readonly List<float> tracerUntil = new List<float>();

        private void Awake()
        {
            announceSource = gameObject.AddComponent<AudioSource>();
            announceSource.playOnAwake = false;
            announceSource.loop = false;
            announceSource.volume = 0.95f;
            announceSource.priority = 0;
            for (int i = 1; i <= 3; i++)
            {
                AudioClip clip = Resources.Load<AudioClip>(
                    "Audio/Incursion/announce_" + i);
                if (clip != null)
                {
                    announceClips.Add(clip);
                }
                AudioClip bhClip = Resources.Load<AudioClip>(
                    "Audio/Incursion/blackhole_announce_" + i);
                if (bhClip != null)
                {
                    blackHoleAnnounceClips.Add(bhClip);
                }
            }
            BuildWormhole();
            lastWorld = GameManager.CurrentWorld;
        }

        // A game is actually being played only once the main menu
        // has been hidden by New Game / Load / Continue. Before
        // the menu is even created (first frames) this is false,
        // so nothing can fire early; a lazily created menu
        // mid-game never shows, so play is never blocked.
        private static bool GameInProgress()
        {
            return MainMenuUI.IsCreated
                && !MainMenuUI.Instance.IsShowing;
        }

        // Build #427 (Jesse): no incursions anywhere in the
        // Dune system (all 24 Dune worlds).
        private static bool InDuneSystem()
        {
            return WorldData.IsDuneWorld(GameManager.CurrentWorld);
        }

        // Build #530 (v522, Jesse) added space incursions;
        // v570 (Jesse 2026-12-26): "Only have the void
        // incursions and the unknown alien incursions occur
        // on the planets" — space incursions removed again.
        // OnPlanet() excludes space, Update() cancels a live
        // incursion (wormhole, spawning, strafing, timer,
        // announcement) the moment the player enters space,
        // and BeginIncursion refuses in space. Ships already
        // spawned stay as ambient hostiles, the same as the
        // Dune cancel. incursionInSpace is retained (always
        // false now) so the strafe/message paths stay as-is.
        // Still never: main menu, docked, underground,
        // Dune system, Void Boss / Black Hole areas.
        private bool incursionInSpace;

        private bool OnPlanet()
        {
            if (!GameInProgress())
            {
                return false;
            }
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null)
            {
                return false;
            }
            if (GameManager.CurrentWorld == WorldId.VoidBoss
                || GameManager.CurrentWorld == WorldId.BlackHole)
            {
                return false;
            }
            if (InDuneSystem())
            {
                return false;
            }
            if (JumpGateSystem.IsInSpace)
            {
                // v570 (Jesse): planets only, never space.
                return false;
            }
            if (MineGateway.IsUnderground)
            {
                return false;
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                return false;
            }
            return true;
        }

        private void Update()
        {
            float now = Time.time;
            if (!GameInProgress())
            {
                // Main menu: no timer, no wormhole, no alert.
                // Resetting wasOnPlanet means the first-incursion
                // timer starts fresh (75-150 s) only after the
                // user starts a new game or loads one.
                wasOnPlanet = false;
                nextIncursionAt = -1f;
                if (incursionStartAt >= 0f)
                {
                    incursionStartAt = -1f;
                    ships.Clear();
                    if (wormholeObj != null)
                    {
                        wormholeObj.SetActive(false);
                    }
                }
                if (announceSource != null && announceSource.isPlaying)
                {
                    announceSource.Stop();
                    // Un-duck only the announcement's duck — story
                    // narration on the menu keeps its low music.
                    if (!DialogueUI.IsDialogueOpen)
                    {
                        AudioManager.SetNarrationMusicDuck(false);
                    }
                }
                CancelPirateSpaceIncursion();
                UpdateTracers(now);
                return;
            }
            if (InDuneSystem())
            {
                // Dune system: no timer, no wormhole, no alert.
                // Cancelling here also covers arriving in Dune
                // while an incursion elsewhere is live; ships
                // already spawned stay as ambient hostiles, the
                // same as the main-menu cancel.
                wasOnPlanet = false;
                nextIncursionAt = -1f;
                if (incursionStartAt >= 0f)
                {
                    incursionStartAt = -1f;
                    ships.Clear();
                    if (wormholeObj != null)
                    {
                        wormholeObj.SetActive(false);
                    }
                }
                if (announceSource != null && announceSource.isPlaying)
                {
                    announceSource.Stop();
                    if (!DialogueUI.IsDialogueOpen)
                    {
                        AudioManager.SetNarrationMusicDuck(false);
                    }
                }
                lastWorld = GameManager.CurrentWorld;
                CancelPirateSpaceIncursion();
                UpdateTracers(now);
                return;
            }
            if (JumpGateSystem.IsInSpace)
            {
                // Space (v570, Jesse): incursions only occur
                // on planets — no timer, no wormhole, no
                // alert in space. Cancelling here also covers
                // leaving a planet mid-incursion; ships
                // already spawned stay as ambient hostiles,
                // the same as the Dune cancel. Returning to a
                // planet starts a fresh 75-150 s timer.
                wasOnPlanet = false;
                nextIncursionAt = -1f;
                if (incursionStartAt >= 0f)
                {
                    incursionStartAt = -1f;
                    ships.Clear();
                    if (wormholeObj != null)
                    {
                        wormholeObj.SetActive(false);
                    }
                }
                if (announceSource != null && announceSource.isPlaying)
                {
                    announceSource.Stop();
                    if (!DialogueUI.IsDialogueOpen)
                    {
                        AudioManager.SetNarrationMusicDuck(false);
                    }
                }
                lastWorld = GameManager.CurrentWorld;
                // v657: pirate incursions run in space while
                // the Void/Black Hole planet incursions above
                // stay planet-only.
                UpdatePirateSpaceIncursion(now);
                UpdateTracers(now);
                return;
            }
            CancelPirateSpaceIncursion();
            bool onPlanet = OnPlanet();
            if (onPlanet && (!wasOnPlanet
                || GameManager.CurrentWorld != lastWorld
                || JumpGateSystem.IsInSpace != incursionInSpace))
            {
                // Arrived on a (new) planet, or crossed
                // between planet sky and space: fresh timer.
                incursionInSpace = JumpGateSystem.IsInSpace;
                nextIncursionAt = now + Random.Range(
                    FirstMinSeconds, FirstMaxSeconds);
            }
            wasOnPlanet = onPlanet;
            lastWorld = GameManager.CurrentWorld;

            UpdateWormhole(now);
            UpdateTracers(now);
            UpdateStrafe(now);

            if (!onPlanet || incursionStartAt >= 0f)
            {
                return;
            }
            if (nextIncursionAt > 0f && now >= nextIncursionAt)
            {
                BeginIncursion(now);
            }
        }

        private void BeginIncursion(float now)
        {
            if (!GameInProgress() || InDuneSystem()
                || JumpGateSystem.IsInSpace)
            {
                return;
            }
            GameManager gm = GameManager.Instance;
            Vector3 player = gm.PlayerVehicle.transform.position;
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(220f, 320f);
            float x = player.x + Mathf.Cos(angle) * dist;
            float z = player.z + Mathf.Sin(angle) * dist;
            incursionInSpace = JumpGateSystem.IsInSpace;
            if (incursionInSpace)
            {
                // Space battle: the wormhole opens near the
                // player at the player's own altitude.
                wormholePos = new Vector3(x,
                    player.y + Random.Range(-20f, 40f), z);
            }
            else
            {
                float groundY = TerrainGenerator.SampleHeight(x, z);
                wormholePos = new Vector3(x, groundY + 95f, z);
            }
            incursionWorld = GameManager.CurrentWorld;
            incursionStartAt = now;
            incursionIsBlackHole = nextIsBlackHole;
            nextIsBlackHole = !nextIsBlackHole;
            incursionShipCount = incursionIsBlackHole
                ? BlackHoleShipCount : ShipCount;
            shipsSpawned = 0;
            ships.Clear();
            nextStrafeAt = now + WormholeOpenSeconds + 1f;
            nextIncursionAt = now + Random.Range(
                RepeatMinSeconds, RepeatMaxSeconds);

            if (wormholeObj != null)
            {
                wormholeObj.transform.position = wormholePos;
                wormholeObj.SetActive(true);
            }

            string planet = GalaxyTravel.DisplayName(incursionWorld);
            if (HUD.Instance != null)
            {
                if (incursionIsBlackHole)
                {
                    HUD.Instance.ShowMessage(
                        "UNKNOWN ALIEN INVASION — alien fighters "
                        + "from the black hole are invading "
                        + planet + "! Fifteen of them, firing "
                        + "purple plasma!", 7f);
                    // Build #517: announcer portrait beside the
                    // toast, same as the Void announcement.
                    HUD.Instance.ShowVoicePortrait(
                        "VoicePortraits/Announcer", 7f, 0f);
                }
                else
                {
                    HUD.Instance.ShowMessage(
                        incursionInSpace
                            ? "VOID INCURSION — a wormhole has opened "
                                + "in " + planet + " space! Void ships "
                                + "are attacking!"
                            : "VOID INCURSION — a wormhole has opened over "
                                + planet + "! Void ships are attacking the ground!",
                        7f);
                    // Build #463 (Jesse): the announcer's profile
                    // picture beside the incursion toast, for the
                    // toast's 7 s (the announcement voice plays with it).
                    HUD.Instance.ShowVoicePortrait(
                        "VoicePortraits/Announcer", 7f, 0f);
                }
            }
            // Build #517: each incursion kind plays its own
            // planetary announcement — Void clips for Void,
            // Unknown Alien Invasion clips for Black Hole.
            PlayAnnouncement(incursionIsBlackHole);
        }


        // 2026-12-31 (Jesse, v657): random PIRATE incursions in
        // SPACE areas — "add random pirate incursions in space
        // areas, with a 30% chance of spawning" + "Same battle
        // music for the pirate incursions" (Space_Battle_Full,
        // AudioManager pirate-battle branch). Roll: 30% on a
        // check 30-60 s after entering a space area (Jewel's
        // delay so gates are not instant ambushes), re-rolled
        // every 4-7 min while staying in space. Excluded:
        // main menu, docked, Dune system, Void / Void Boss
        // (Void-only ships rule) and Black Hole space.
        private bool PirateSpaceEligible()
        {
            if (!GameInProgress() || InDuneSystem()
                || !JumpGateSystem.IsInSpace)
            {
                return false;
            }
            WorldId w = GameManager.CurrentWorld;
            if (w == WorldId.Void || w == WorldId.VoidBoss
                || w == WorldId.BlackHole)
            {
                return false;
            }
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null)
            {
                return false;
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                return false;
            }
            return true;
        }

        private void CancelPirateSpaceIncursion()
        {
            pirateWasInSpace = false;
            pirateNextCheckAt = -1f;
            pirateActive = false;
            pirateShipsSpawned = 0;
            pirateShips.Clear();
        }

        private void UpdatePirateSpaceIncursion(float now)
        {
            if (!PirateSpaceEligible())
            {
                CancelPirateSpaceIncursion();
                return;
            }
            bool entered = !pirateWasInSpace
                || pirateWorld != GameManager.CurrentWorld;
            pirateWasInSpace = true;
            if (entered)
            {
                pirateWorld = GameManager.CurrentWorld;
                pirateActive = false;
                pirateShips.Clear();
                pirateShipsSpawned = 0;
                pirateNextCheckAt = now + Random.Range(
                    PirateFirstMinSeconds, PirateFirstMaxSeconds);
            }
            if (pirateActive)
            {
                while (pirateShipsSpawned < PirateShipCount
                    && now >= pirateStartAt + 0.6f
                        + pirateShipsSpawned * ShipStaggerSeconds)
                {
                    SpawnPirateShip();
                    pirateShipsSpawned++;
                }
                pirateShips.RemoveAll(s => s == null
                    || s.CurrentState == NpcState.Dead);
                if (pirateShipsSpawned >= PirateShipCount
                    && pirateShips.Count == 0)
                {
                    pirateActive = false;
                    pirateNextCheckAt = now + Random.Range(
                        RepeatMinSeconds, RepeatMaxSeconds);
                }
                return;
            }
            if (pirateNextCheckAt > 0f && now >= pirateNextCheckAt)
            {
                if (Random.value < PirateSpawnChance)
                {
                    BeginPirateIncursion(now);
                }
                else
                {
                    pirateNextCheckAt = now + Random.Range(
                        RepeatMinSeconds, RepeatMaxSeconds);
                }
            }
        }

        private void BeginPirateIncursion(float now)
        {
            GameManager gm = GameManager.Instance;
            Vector3 player = gm.PlayerVehicle.transform.position;
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(260f, 360f);
            piratePos = new Vector3(
                player.x + Mathf.Cos(angle) * dist,
                player.y + Random.Range(-30f, 50f),
                player.z + Mathf.Sin(angle) * dist);
            pirateWorld = GameManager.CurrentWorld;
            pirateStartAt = now;
            pirateActive = true;
            pirateShipsSpawned = 0;
            pirateShips.Clear();
            if (HUD.Instance != null)
            {
                HUD.Instance.ShowMessage(
                    "PIRATE INCURSION — pirates are attacking in "
                    + GalaxyTravel.DisplayName(pirateWorld)
                    + " space!", 7f);
            }
        }

        private void SpawnPirateShip()
        {
            NpcSpawner spawner = NpcSpawner.EnsureFor(pirateWorld);
            if (spawner == null)
            {
                return;
            }
            Vector3 offset = new Vector3(
                Random.Range(-18f, 18f), Random.Range(-8f, 8f),
                Random.Range(-18f, 18f));
            GameObject obj = spawner.SpawnPirateIncursionNpc(
                piratePos + offset);
            if (obj != null)
            {
                NpcAI ai = obj.GetComponent<NpcAI>();
                if (ai != null)
                {
                    pirateShips.Add(ai);
                }
            }
        }

        private void PlayAnnouncement(bool blackHole)
        {
            if (!GameInProgress() || InDuneSystem())
            {
                return;
            }
            List<AudioClip> clips = blackHole
                ? blackHoleAnnounceClips : announceClips;
            if (clips.Count == 0 || announceSource == null)
            {
                return;
            }
            int last = blackHole ? lastBlackHoleAnnounce : lastAnnounce;
            int pick = Random.Range(0, clips.Count);
            if (clips.Count > 1 && pick == last)
            {
                pick = (pick + 1) % clips.Count;
            }
            if (blackHole)
            {
                lastBlackHoleAnnounce = pick;
            }
            else
            {
                lastAnnounce = pick;
            }
            AudioManager.SetNarrationMusicDuck(true);
            announceSource.clip = clips[pick];
            announceSource.time = 0f;
            announceSource.Play();
        }

        private void UpdateWormhole(float now)
        {
            if (incursionStartAt < 0f)
            {
                return;
            }
            float t = now - incursionStartAt;
            // Ships emerge staggered while the hole is open.
            while (shipsSpawned < incursionShipCount
                && t >= 0.6f + shipsSpawned * ShipStaggerSeconds)
            {
                SpawnShip(shipsSpawned);
                shipsSpawned++;
            }
            float open = Mathf.Clamp01(t / WormholeOpenSeconds);
            // Portal stays open until the last ship is out
            // (15 Black Hole fighters take ~11 s to emerge);
            // Void timing unchanged (close from 9 s).
            float closeStart = Mathf.Max(9f,
                0.6f + incursionShipCount * ShipStaggerSeconds
                + 1.5f);
            float close = t > closeStart
                ? Mathf.Clamp01(1f - (t - closeStart) / 2f) : 1f;
            float scale = Mathf.Max(0.01f, open * close);
            if (wormholeObj != null)
            {
                wormholeObj.transform.localScale =
                    Vector3.one * scale;
                wormholeObj.transform.Rotate(
                    0f, 0f, 55f * Time.deltaTime);
                if (wormholeLight != null)
                {
                    wormholeLight.intensity = 900f * scale;
                }
                if (close <= 0f)
                {
                    wormholeObj.SetActive(false);
                }
            }
            // Incursion ends when every ship is dead/gone and the
            // hole has closed; the repeat timer already runs.
            ships.RemoveAll(s => s == null
                || s.CurrentState == NpcState.Dead);
            if (shipsSpawned >= incursionShipCount
                && ships.Count == 0 && t > closeStart + 2f)
            {
                incursionStartAt = -1f;
                if (wormholeObj != null)
                {
                    wormholeObj.SetActive(false);
                }
                if (announceSource == null || !announceSource.isPlaying)
                {
                    AudioManager.SetNarrationMusicDuck(false);
                }
            }
            if (announceSource != null && !announceSource.isPlaying
                && !DialogueUI.IsDialogueOpen)
            {
                AudioManager.SetNarrationMusicDuck(false);
            }
        }

        private void SpawnShip(int index)
        {
            NpcSpawner spawner = NpcSpawner.EnsureFor(incursionWorld);
            if (spawner == null)
            {
                return;
            }
            Vector3 offset = new Vector3(
                Random.Range(-18f, 18f), Random.Range(-8f, 8f),
                Random.Range(-18f, 18f));
            GameObject obj = incursionIsBlackHole
                ? spawner.SpawnBlackHoleIncursionNpc(
                    wormholePos + offset)
                : spawner.SpawnVoidIncursionNpc(
                    wormholePos + offset);
            if (obj != null)
            {
                NpcAI ai = obj.GetComponent<NpcAI>();
                if (ai != null)
                {
                    ships.Add(ai);
                }
            }
        }

        // Ground strafing: each live incursion ship periodically
        // fires on the nearest ground NPC (real damage), else the
        // nearest town ground point / the player on the ground
        // (tracer + impact; the ships' hostile AI already damages
        // Keith through its normal attack passes).
        private void UpdateStrafe(float now)
        {
            // Build #530: no ground to strafe in space — the
            // incursion ships battle the player and the
            // area's defending NPCs with their hostile AI.
            if (incursionInSpace || incursionStartAt < 0f
                || ships.Count == 0 || now < nextStrafeAt)
            {
                return;
            }
            nextStrafeAt = now + StrafeIntervalSeconds;
            ships.RemoveAll(s => s == null
                || s.CurrentState == NpcState.Dead);
            if (ships.Count == 0)
            {
                return;
            }
            strafeIndex = (strafeIndex + 1) % ships.Count;
            NpcAI ship = ships[strafeIndex];
            if (ship == null)
            {
                return;
            }
            Vector3 from = ship.transform.position;
            NpcAI victim = NearestGroundNpc(from);
            Vector3 target;
            if (victim != null)
            {
                target = victim.transform.position + Vector3.up * 1.5f;
                victim.ApplyVoidIncursionDamage(GroundNpcDamage);
            }
            else
            {
                GameManager gm = GameManager.Instance;
                target = gm != null && gm.PlayerVehicle != null
                    ? gm.PlayerVehicle.transform.position
                    : wormholePos + Vector3.down * 90f;
                target.y = TerrainGenerator.SampleHeight(
                    target.x, target.z) + 1f;
            }
            FireTracer(from, target, now,
                incursionIsBlackHole);
        }

        private NpcAI NearestGroundNpc(Vector3 from)
        {
            NpcAI best = null;
            float bestSq = 420f * 420f;
            List<NpcAI> live = NpcSpawner.GetAllLiveNpcs();
            for (int i = 0; i < live.Count; i++)
            {
                NpcAI npc = live[i];
                if (npc == null || npc.IsFlyer || npc.IsWater
                    || npc.IsWingman || npc.IsPolice
                    || npc.Faction == FactionId.Voids
                    || npc.CurrentState == NpcState.Dead)
                {
                    continue;
                }
                float sq = (npc.transform.position - from).sqrMagnitude;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    best = npc;
                }
            }
            return best;
        }

        private void FireTracer(Vector3 from, Vector3 to, float now,
            bool blackHolePlasma)
        {
            LineRenderer line = null;
            for (int i = 0; i < tracers.Count; i++)
            {
                if (!tracers[i].enabled)
                {
                    line = tracers[i];
                    tracerUntil[i] = now + 0.16f;
                    break;
                }
            }
            if (line == null)
            {
                GameObject go = new GameObject("VoidIncursionTracer");
                go.transform.SetParent(transform, false);
                line = go.AddComponent<LineRenderer>();
                line.positionCount = 2;
                line.startWidth = 0.35f;
                line.endWidth = 0.18f;
                line.numCapVertices = 4;
                line.useWorldSpace = true;
                Shader shader = Shader.Find(
                    "Universal Render Pipeline/Unlit");
                if (shader != null)
                {
                    Material mat = new Material(shader);
                    mat.SetColor("_BaseColor",
                        new Color(0.85f, 0.35f, 1f));
                    line.material = mat;
                }
                tracers.Add(line);
                tracerUntil.Add(now + 0.16f);
            }
            // Build #516: Black Hole ground strikes are fat
            // purple plasma; Void strikes keep their colour.
            line.startWidth = blackHolePlasma ? 0.55f : 0.35f;
            line.endWidth = blackHolePlasma ? 0.30f : 0.18f;
            if (line.material != null)
            {
                line.material.SetColor("_BaseColor",
                    blackHolePlasma
                        ? NpcAI.BlackHolePlasmaColor
                        : new Color(0.85f, 0.35f, 1f));
            }
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            line.enabled = true;
        }

        private void UpdateTracers(float now)
        {
            for (int i = 0; i < tracers.Count; i++)
            {
                if (tracers[i].enabled && now >= tracerUntil[i])
                {
                    tracers[i].enabled = false;
                }
            }
        }

        private void BuildWormhole()
        {
            wormholeObj = new GameObject("VoidWormhole");
            wormholeObj.transform.SetParent(transform, false);
            Shader shader = Shader.Find(
                "Universal Render Pipeline/Unlit");
            // Dark core disc.
            GameObject core = GameObject.CreatePrimitive(
                PrimitiveType.Sphere);
            core.name = "WormholeCore";
            core.transform.SetParent(wormholeObj.transform, false);
            core.transform.localScale = new Vector3(46f, 46f, 6f);
            Collider col = core.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }
            Renderer coreRenderer = core.GetComponent<Renderer>();
            if (shader != null && coreRenderer != null)
            {
                Material mat = new Material(shader);
                mat.SetColor("_BaseColor",
                    new Color(0.05f, 0.0f, 0.12f));
                coreRenderer.material = mat;
                coreRenderer.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                coreRenderer.receiveShadows = false;
            }
            // Spinning purple/pink rings.
            Color[] colors = new Color[]
            {
                new Color(0.72f, 0.30f, 1f),
                new Color(1f, 0.45f, 0.95f),
                new Color(0.45f, 0.75f, 1f),
            };
            for (int r = 0; r < 3; r++)
            {
                GameObject ringObj = new GameObject("WormholeRing" + r);
                ringObj.transform.SetParent(wormholeObj.transform, false);
                LineRenderer ring = ringObj.AddComponent<LineRenderer>();
                int points = 48;
                ring.positionCount = points;
                ring.loop = true;
                ring.useWorldSpace = false;
                ring.startWidth = 2.2f - r * 0.5f;
                ring.endWidth = ring.startWidth;
                float radius = 26f + r * 9f;
                for (int i = 0; i < points; i++)
                {
                    float a = i / (float)points * Mathf.PI * 2f;
                    ring.SetPosition(i, new Vector3(
                        Mathf.Cos(a) * radius,
                        Mathf.Sin(a) * radius, r * 1.5f));
                }
                if (shader != null)
                {
                    Material mat = new Material(shader);
                    mat.SetColor("_BaseColor", colors[r]);
                    ring.material = mat;
                }
                rings.Add(ring);
            }
            GameObject lightObj = new GameObject("WormholeLight");
            lightObj.transform.SetParent(wormholeObj.transform, false);
            wormholeLight = lightObj.AddComponent<Light>();
            wormholeLight.type = LightType.Point;
            wormholeLight.color = new Color(0.72f, 0.30f, 1f);
            wormholeLight.range = 420f;
            wormholeLight.intensity = 0f;
            wormholeLight.shadows = LightShadows.None;
            wormholeObj.SetActive(false);
        }
    }
}
