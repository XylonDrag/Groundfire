// Groundfire — AudioManager (v6, new file; music track swapped fix1;
// per-vehicle music 2026-11-29).
//
// Music (fix1, 2026-11-29): Jesse's own file — the 1989 Batman battle
// medley, Resources/Audio/Batman1989BattleMedley.mp3, looped, imported
// CompressedInMemory. Everything else is ORIGINAL and synthesized in
// code at runtime — no GoF2 audio, no downloaded samples. The SFX and
// the engine hum are built from sine waves, summed harmonics and
// filtered noise by the Render* methods and handed to Unity as an
// AudioClip (AudioClip.Create + SetData), so the game stays fully
// offline and in-APK (DESIGN.md §0: no external assets).
//
// Per-vehicle music (2026-11-29): the medley plays ONLY while the
// player is driving the 1989 Batmobile (built-in, no mod vehicle
// selected). Every other vehicle gets the default futuristic
// cyberpunk track — a 30 s synthesized loop rendered in code, in the
// same style as the battle loop (four-on-the-floor kick, driving
// synthwave bass, sharp arpeggio, dark detuned pad; Dm – Bb – Gm –
// A). The track follows the current vehicle, polled every frame, so
// SWITCH / load / New Game / mod selection all switch it with no
// event wiring: a fast fade-out, a clip swap, and the normal volume
// lerp brings it back. The synthesized 30 s battle loop stays as the
// fallback if the medley file is ever missing.
//
// Batwing fanfare (2026-11-29, Jesse): the Batman Forever main-title
// fanfare (Resources/Audio/BatmanForeverFanfare.mp3) plays whenever
// the Batman Forever Batwing mod vehicle is equipped — flying or
// driving, looped, and it never swaps back to the cyberpunk loop on
// landing (Jesse 2026-11-29).
//
// DeLorean theme (2026-11-29, Jesse): the Back to the Future theme
// (Resources/Audio/BackToTheFutureTheme.mp3) plays whenever the
// built-in DeLorean is equipped — driving or flying, looped, and it
// never swaps back to the cyberpunk loop (same stay-rule as the
// Batwing fanfare). Matched by VehicleId, so the DeLorean Police Car
// (a separate garage vehicle) keeps the cyberpunk loop.
//
// Magic School Bus theme (2026-11-29, Jesse): the Magic School Bus
// theme song (Resources/Audio/MagicSchoolBusTheme.mp3) plays whenever
// either built-in Magic School Bus is equipped — driving or flying,
// looped, and it never swaps back to the cyberpunk loop (same
// stay-rule as the Batwing fanfare and the DeLorean theme). Matched
// by VehicleId.MagicSchoolBus = 215 and MagicSchoolBusNormal = 216
// (2026-11-29, Jesse: same theme for the normal bus).
//
// Docking voice line (2026-11-30, Jesse): the Space Commander
// "Ground crew is ready. Welcome home!" line
// (Resources/Audio/SpaceCommanderWelcomeHome.mp3, from Space
// Commander: War and Trade by Home Net Games) plays once when the
// player docks at any hangar/garage — a one-shot over the ducked
// music, never looped, never replacing the per-vehicle theme.
//
// Behaviour (simple, robust — polled every frame, no event wiring that
// can miss):
//   * Music plays during gameplay only. Main menu = silent (stopped on
//     MainMenuUI.Show, started on Hide). Pause menu = paused.
//   * Battle intensity: full volume when a raider is within 150 m of the
//     player, or for 8 s after the player fires or takes damage;
//     cruise volume otherwise. Garage open or dialogue open ducks it.
//   * Engine hum: a 2 s seamless loop whose pitch and volume follow the
//     player vehicle's speed (silent in the menu / while paused).
//   * One-shot SFX, all synthesized: weapon fire, explosion, credits
//     chime, button click, collision thud, boost whoosh, fly lift/land.
//     Thud and chime are rate-limited so a collision scrape or a credit
//     burst cannot spam them.
//
// Singleton pattern follows MobileControls (lazy Instance, auto-creates
// its GameObject, DontDestroyOnLoad). All public static Play* methods
// are null-safe: calling one before the manager exists creates it, and
// the clip renderers run once, on first use, so the menu never pays
// the music-generation cost (~0.2 s) until gameplay starts.
using System;
using UnityEngine;

namespace Groundfire
{
    public class AudioManager : MonoBehaviour
    {
        private static AudioManager instance;

        public static AudioManager Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("AudioManager");
                    instance = go.AddComponent<AudioManager>();
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }

        private const int SampleRate = 22050;

        // Music: 128 BPM, 4 beats/bar, 16 bars = 30 s exactly.
        private const float MusicBpm = 128f;
        private const int MusicBars = 16;
        private const float MusicBarSeconds = 4f * 60f / MusicBpm; // 1.875 s
        private const float MusicLengthSeconds = MusicBars * MusicBarSeconds; // 30 s

        // Battle detection.
        private const float BattleRaiderRange = 150f;
        private const float BattleHoldSeconds = 8f;

        // Music volumes.
        private const float MusicVolumeCruise = 0.42f;
        private const float MusicVolumeBattle = 0.72f;
        private const float MusicVolumeDucked = 0.18f;

        // Rate limits (seconds) so repeated triggers cannot spam.
        private const float ThudMinInterval = 0.35f;
        private const float ChimeMinInterval = 0.4f;

        private AudioSource musicSource;
        private AudioSource engineSource;
        private AudioSource sfxSource;

        // Music clips (2026-11-29 per-vehicle music): the medley is the
        // Batmobile's track; the synthesized cyberpunk loop is the
        // default for every other vehicle; the synthesized battle loop
        // is the fallback if the medley file is missing. The fanfare
        // is the Batman Forever Batwing's track while equipped, the
        // BTTF theme is the DeLorean's track while equipped, and the
        // Magic School Bus theme is the bus's track while equipped.
        private AudioClip medleyClip;
        private AudioClip cyberpunkClip;
        private AudioClip battleClip;
        private AudioClip fanfareClip;
        private AudioClip bttfClip;
        private AudioClip msbClip;
        private AudioClip engineClip;
        // 2026-11-30 (Jesse): the Space Commander docking voice line
        // ("Ground crew is ready. Welcome home!") — played once when
        // the player docks at any hangar/garage (GarageZone), as a
        // one-shot over the ducked music, never looped.
        private AudioClip welcomeHomeClip;

        private bool musicPlaying;
        private bool musicPaused;
        private bool switchingMusic; // fading out to swap the track
        private float battleTimer;
        private AudioClip fireClip;
        private AudioClip explosionClip;
        private AudioClip chimeClip;
        private AudioClip clickClip;
        private AudioClip thudClip;
        private AudioClip boostClip;
        private AudioClip liftClip;
        private AudioClip landClip;

        private float lastPlayerHealth = -1f;
        private float lastThudTime = -10f;
        private float lastChimeTime = -10f;
        private bool prevFlying;
        private bool prevBoosting;

        // Precomputed 1 s noise buffer (deterministic, seeded) — the
        // renderers index it instead of calling Random per sample.
        private float[] noiseBuffer;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.volume = 0f;
            engineSource = gameObject.AddComponent<AudioSource>();
            engineSource.loop = true;
            engineSource.playOnAwake = false;
            engineSource.volume = 0f;
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
        }

        // ---------- public control (music state) ----------

        /// <summary>Start the music for the current vehicle (called on
        /// leaving the main menu). Generates the cyberpunk loop on first
        /// use. The track follows the vehicle — see DesiredMusicClip.</summary>
        public static void StartMusic()
        {
            AudioManager manager = Instance;
            manager.EnsureMusicClips();
            AudioClip clip = manager.DesiredMusicClip();
            if (clip == null)
            {
                return;
            }
            manager.musicSource.clip = clip;
            manager.musicSource.loop = true;
            if (!manager.musicSource.isPlaying)
            {
                manager.musicSource.Play();
            }
            manager.musicPlaying = true;
            manager.musicPaused = false;
            manager.switchingMusic = false;
        }

        /// <summary>Stop the music entirely (called on entering the
        /// main menu). No-op if the manager was never created.</summary>
        public static void StopMusic()
        {
            if (instance == null)
            {
                return;
            }
            instance.musicSource.Stop();
            instance.musicPlaying = false;
            instance.musicPaused = false;
            instance.switchingMusic = false;
        }

        /// <summary>Pause the music (pause menu). Resumed by
        /// ResumeMusic; a no-op if music was never started.</summary>
        public static void PauseMusic()
        {
            if (instance == null || !instance.musicPlaying || instance.musicPaused)
            {
                return;
            }
            if (instance.musicSource.isPlaying)
            {
                instance.musicSource.Pause();
            }
            instance.musicPaused = true;
        }

        public static void ResumeMusic()
        {
            if (instance == null || !instance.musicPlaying || !instance.musicPaused)
            {
                return;
            }
            instance.musicSource.UnPause();
            instance.musicPaused = false;
        }

        // ---------- public SFX (one-shots) ----------

        /// <summary>Called when the player fires — also holds the battle
        /// music at full volume for a few seconds.</summary>
        public static void NotifyPlayerFired()
        {
            Instance.battleTimer = BattleHoldSeconds;
        }

        public static void PlayFire(float volume)
        {
            AudioManager manager = Instance;
            manager.EnsureSfx();
            if (manager.fireClip != null)
            {
                manager.sfxSource.PlayOneShot(manager.fireClip, Mathf.Clamp01(volume));
            }
        }

        public static void PlayExplosion()
        {
            AudioManager manager = Instance;
            manager.EnsureSfx();
            if (manager.explosionClip != null)
            {
                manager.sfxSource.PlayOneShot(manager.explosionClip, 0.9f);
            }
        }

        public static void PlayChime()
        {
            AudioManager manager = Instance;
            if (Time.time - manager.lastChimeTime < ChimeMinInterval)
            {
                return;
            }
            manager.lastChimeTime = Time.time;
            manager.EnsureSfx();
            if (manager.chimeClip != null)
            {
                manager.sfxSource.PlayOneShot(manager.chimeClip, 0.6f);
            }
        }

        public static void PlayClick()
        {
            AudioManager manager = Instance;
            manager.EnsureSfx();
            if (manager.clickClip != null)
            {
                manager.sfxSource.PlayOneShot(manager.clickClip, 0.35f);
            }
        }

        public static void PlayThud()
        {
            AudioManager manager = Instance;
            if (Time.time - manager.lastThudTime < ThudMinInterval)
            {
                return;
            }
            manager.lastThudTime = Time.time;
            manager.EnsureSfx();
            if (manager.thudClip != null)
            {
                manager.sfxSource.PlayOneShot(manager.thudClip, 0.8f);
            }
        }

        private static void PlayBoostWhoosh()
        {
            AudioManager manager = Instance;
            manager.EnsureSfx();
            if (manager.boostClip != null)
            {
                manager.sfxSource.PlayOneShot(manager.boostClip, 0.7f);
            }
        }

        private static void PlayLift()
        {
            AudioManager manager = Instance;
            manager.EnsureSfx();
            if (manager.liftClip != null)
            {
                manager.sfxSource.PlayOneShot(manager.liftClip, 0.6f);
            }
        }

        private static void PlayLand()
        {
            AudioManager manager = Instance;
            manager.EnsureSfx();
            if (manager.landClip != null)
            {
                manager.sfxSource.PlayOneShot(manager.landClip, 0.7f);
            }
        }

        /// <summary>2026-11-30 (Jesse): the Space Commander docking
        /// voice line — "Ground crew is ready. Welcome home!" — played
        /// once when the player docks at any hangar/garage (called
        /// from GarageZone, the one dock hook for all 7 garages). A
        /// one-shot on the SFX source, so it plays over the music
        /// (which ducks to 0.18 while the garage is open) and never
        /// replaces or restarts the per-vehicle theme. Lazily loaded
        /// from Resources/Audio/SpaceCommanderWelcomeHome on first
        /// use; silent with a warning if the file is missing.</summary>
        public static void PlayWelcomeHome()
        {
            AudioManager manager = Instance;
            if (manager.welcomeHomeClip == null)
            {
                manager.welcomeHomeClip = Resources.Load<AudioClip>("Audio/SpaceCommanderWelcomeHome");
                if (manager.welcomeHomeClip == null)
                {
                    Debug.LogWarning("[AudioManager] SpaceCommanderWelcomeHome not found — no docking voice line.");
                    return;
                }
            }
            manager.sfxSource.PlayOneShot(manager.welcomeHomeClip, 0.9f);
        }

        // ---------- per-frame polling ----------

        private void Update()
        {
            float dt = Time.deltaTime;
            GameManager gameManager = GameManager.Instance;
            VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;

            bool menuShowing = MainMenuUI.IsCreated && MainMenuUI.Instance.IsShowing;
            bool paused = PauseMenu.IsCreated && PauseMenu.Instance.IsOpen;

            // Battle hold decays in real gameplay time only.
            if (battleTimer > 0f && dt > 0f)
            {
                battleTimer -= dt;
            }

            // Player damage holds battle volume too (polled — no event
            // subscription to keep alive across vehicle respawns).
            if (vehicle != null)
            {
                float health = vehicle.Health;
                if (lastPlayerHealth >= 0f && health < lastPlayerHealth - 0.01f)
                {
                    battleTimer = BattleHoldSeconds;
                }
                lastPlayerHealth = health;
            }

            UpdateMusic(dt, vehicle, menuShowing, paused);
            UpdateEngine(vehicle, menuShowing, paused);
            UpdateFlyBoostEdges(vehicle);
        }

        private void UpdateMusic(float dt, VehicleController vehicle, bool menuShowing, bool paused)
        {
            if (!musicPlaying || musicPaused || musicSource == null)
            {
                return;
            }
            if (menuShowing || paused)
            {
                return;
            }
            // Per-vehicle track (2026-11-29): when the desired track
            // changes — SWITCH, load, New Game, mod select — fade out
            // fast, swap the clip, and let the normal volume lerp
            // below bring it back. Polled, so it cannot be missed; the
            // switch usually happens in the garage, where the music is
            // already ducked to 0.18. The track restarts from the
            // beginning on a switch; it never double-plays or stutters.
            AudioClip desired = DesiredMusicClip();
            if (desired != null && musicSource.clip != desired)
            {
                switchingMusic = true;
            }
            if (switchingMusic)
            {
                float switchK = dt > 0f ? 1f - Mathf.Exp(-8f * dt) : 1f;
                musicSource.volume = Mathf.Lerp(musicSource.volume, 0f, switchK);
                if (musicSource.volume < 0.02f)
                {
                    musicSource.Stop();
                    musicSource.clip = desired;
                    musicSource.loop = true;
                    musicSource.Play();
                    switchingMusic = false;
                }
                return;
            }
            bool garageOpen = GarageUI.Instance != null && GarageUI.Instance.IsOpen;
            bool dialogueOpen = DialogueUI.IsDialogueOpen;
            bool battle = battleTimer > 0f;
            if (!battle && vehicle != null && RaiderSpawner.Instance != null)
            {
                battle = RaiderSpawner.Instance.AnyRaiderWithin(vehicle.transform.position, BattleRaiderRange);
            }
            float target = garageOpen || dialogueOpen
                ? MusicVolumeDucked
                : battle ? MusicVolumeBattle : MusicVolumeCruise;
            float k = dt > 0f ? 1f - Mathf.Exp(-2f * dt) : 1f;
            musicSource.volume = Mathf.Lerp(musicSource.volume, target, k);
        }

        private void UpdateEngine(VehicleController vehicle, bool menuShowing, bool paused)
        {
            if (engineSource == null)
            {
                return;
            }
            float targetVolume = 0f;
            float targetPitch = 0.8f;
            if (vehicle != null && !menuShowing && !paused && !DialogueUI.IsDialogueOpen)
            {
                EnsureEngine();
                float topSpeed = vehicle.Data != null && vehicle.Data.TopSpeed > 0.01f
                    ? vehicle.Data.TopSpeed : 38f;
                float speedRatio = Mathf.Clamp01(Mathf.Abs(vehicle.Speed) / topSpeed);
                targetVolume = 0.06f + 0.20f * speedRatio;
                targetPitch = 0.75f + 0.85f * speedRatio
                    + (vehicle.IsBoosting ? 0.15f : 0f)
                    + (vehicle.IsFlying ? 0.10f : 0f);
            }
            if (targetVolume <= 0.001f)
            {
                if (engineSource.isPlaying)
                {
                    engineSource.Pause();
                }
                engineSource.volume = 0f;
                return;
            }
            if (engineSource.clip == null)
            {
                return;
            }
            if (!engineSource.isPlaying)
            {
                engineSource.Play();
            }
            float k = Time.deltaTime > 0f ? 1f - Mathf.Exp(-6f * Time.deltaTime) : 1f;
            engineSource.volume = Mathf.Lerp(engineSource.volume, targetVolume, k);
            engineSource.pitch = Mathf.Lerp(engineSource.pitch, targetPitch, k);
        }

        private void UpdateFlyBoostEdges(VehicleController vehicle)
        {
            if (vehicle == null || !vehicle.IsPlayerVehicle)
            {
                prevFlying = false;
                prevBoosting = false;
                return;
            }
            if (vehicle.IsFlying && !prevFlying)
            {
                PlayLift();
            }
            else if (!vehicle.IsFlying && prevFlying)
            {
                PlayLand();
            }
            if (vehicle.IsBoosting && !prevBoosting)
            {
                PlayBoostWhoosh();
            }
            prevFlying = vehicle.IsFlying;
            prevBoosting = vehicle.IsBoosting;
        }

        // ---------- clip generation (once, on first use) ----------

        private void EnsureNoise()
        {
            if (noiseBuffer != null)
            {
                return;
            }
            noiseBuffer = new float[SampleRate];
            System.Random rng = new System.Random(1337);
            for (int i = 0; i < noiseBuffer.Length; i++)
            {
                noiseBuffer[i] = (float)(rng.NextDouble() * 2.0 - 1.0);
            }
        }

        private float NoiseAt(int index)
        {
            // Decorrelated wrap so the same 1 s buffer does not sound
            // periodic at any one layer's rate.
            return noiseBuffer[(index * 7 + 13) % noiseBuffer.Length];
        }

        /// <summary>Which track the player should hear right now:
        /// the medley only while driving the 1989 Batmobile (built-in
        /// vehicle, no mod vehicle selected); the Batman Forever
        /// fanfare whenever the Batman Forever Batwing mod vehicle
        /// is equipped (flying or driving — it loops and never swaps
        /// back on landing); the Back to the Future theme whenever
        /// the built-in DeLorean is equipped (driving or flying —
        /// it loops and never swaps back); the Magic School Bus theme
        /// whenever the built-in Magic School Bus is equipped
        /// (driving or flying — it loops and never swaps back); the
        /// synthesized cyberpunk loop for every other vehicle —
        /// including mod vehicles and every future garage vehicle,
        /// since the checks are "is this the Batmobile / the Batwing /
        /// the DeLorean / the Magic School Bus" rather than a list. The synthesized battle loop is the fallback if the
        /// medley file is missing, and the cyberpunk loop is the
        /// fallback if the fanfare or BTTF file is missing. Checked
        /// every frame, so SWITCH / load / New Game / mod selection
        /// all switch the music with no event wiring.
        /// Null-safe: GameManager may not exist yet in the menu, and
        /// SelectedDef is null when no mod is selected. The Batwing
        /// is matched by its mod.json name ("BATMAN FOREVER
        /// BATWING"), not the install folder — the name survives a
        /// folder rename and is carried through by the in-game GoF2
        /// pack auto-conversion too; the runtime mod id is just the
        /// folder name and differs per install route. The DeLorean
        /// is matched by VehicleId (built-in) — the DeLorean Police
        /// Car is a separate garage vehicle with its own id, so it
        /// keeps the cyberpunk loop; the SelectedDef == null guard
        /// also keeps a mod vehicle from ever matching it.</summary>
        private AudioClip DesiredMusicClip()
        {
            GameManager gameManager = GameManager.Instance;
            bool isBatmobile = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.Batmobile
                && ModManager.SelectedDef == null;
            if (isBatmobile)
            {
                return medleyClip != null ? medleyClip : battleClip;
            }
            // 2026-11-29 (Jesse): the Batman Forever fanfare whenever
            // the Batman Forever Batwing is equipped — flying or
            // driving. It loops and never swaps back to the cyberpunk
            // loop on landing (changed 2026-11-29 per Jesse).
            ModVehicleDef selectedMod = ModManager.SelectedDef;
            if (selectedMod != null
                && selectedMod.Name == "BATMAN FOREVER BATWING")
            {
                return fanfareClip != null ? fanfareClip : cyberpunkClip;
            }
            // 2026-11-29 (Jesse): the Back to the Future theme
            // whenever the built-in DeLorean is equipped — driving
            // or flying. It loops and never swaps back to the
            // cyberpunk loop (same stay-rule as the Batwing fanfare).
            // Exact VehicleId match: the DeLorean Police Car is a
            // separate vehicle and keeps the cyberpunk loop.
            bool isDeLorean = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.DeLorean
                && ModManager.SelectedDef == null;
            if (isDeLorean)
            {
                return bttfClip != null ? bttfClip : cyberpunkClip;
            }
            // 2026-11-29 (Jesse): the Magic School Bus theme song
            // whenever either built-in Magic School Bus is equipped —
            // driving or flying. It loops and never swaps back to the
            // cyberpunk loop (same stay-rule as the Batwing fanfare
            // and the DeLorean theme). Exact VehicleId match
            // (MagicSchoolBus = 215, MagicSchoolBusNormal = 216;
            // 2026-11-29, Jesse: same theme for the normal bus).
            bool isMagicSchoolBus = gameManager != null
                && (gameManager.CurrentVehicle == VehicleId.MagicSchoolBus
                    || gameManager.CurrentVehicle == VehicleId.MagicSchoolBusNormal)
                && ModManager.SelectedDef == null;
            if (isMagicSchoolBus)
            {
                return msbClip != null ? msbClip : cyberpunkClip;
            }
            return cyberpunkClip;
        }

        private void EnsureMusicClips()
        {
            if (medleyClip == null)
            {
                // 2026-11-29 fix1: Jesse's track — the 1989 Batman
                // battle medley (Resources/Audio/Batman1989BattleMedley.mp3)
                // is the Batmobile's music, looped.
                medleyClip = Resources.Load<AudioClip>("Audio/Batman1989BattleMedley");
                if (medleyClip == null)
                {
                    Debug.LogWarning("[AudioManager] Batman1989BattleMedley not found — the Batmobile falls back to the synthesized battle loop.");
                }
            }
            if (fanfareClip == null)
            {
                // 2026-11-29 (Jesse): his track — the Batman Forever
                // main-title fanfare (Resources/Audio/BatmanForeverFanfare.mp3)
                // is the Batman Forever Batwing's music, looped,
                // whenever it is equipped.
                fanfareClip = Resources.Load<AudioClip>("Audio/BatmanForeverFanfare");
                if (fanfareClip == null)
                {
                    Debug.LogWarning("[AudioManager] BatmanForeverFanfare not found — the Batwing falls back to the synthesized cyberpunk loop.");
                }
            }
            if (bttfClip == null)
            {
                // 2026-11-29 (Jesse): his track — the Back to the
                // Future theme (Resources/Audio/BackToTheFutureTheme.mp3)
                // is the DeLorean's music, looped, whenever it is
                // equipped (driving or flying).
                bttfClip = Resources.Load<AudioClip>("Audio/BackToTheFutureTheme");
                if (bttfClip == null)
                {
                    Debug.LogWarning("[AudioManager] BackToTheFutureTheme not found — the DeLorean falls back to the synthesized cyberpunk loop.");
                }
            }
            if (msbClip == null)
            {
                // 2026-11-29 (Jesse): his track — the Magic School
                // Bus theme song (Resources/Audio/MagicSchoolBusTheme.mp3)
                // is the Magic School Bus's music, looped, whenever it
                // is equipped (driving or flying).
                msbClip = Resources.Load<AudioClip>("Audio/MagicSchoolBusTheme");
                if (msbClip == null)
                {
                    Debug.LogWarning("[AudioManager] MagicSchoolBusTheme not found — the Magic School Bus falls back to the synthesized cyberpunk loop.");
                }
            }
            // 2026-11-29 per-vehicle music: the default futuristic
            // cyberpunk track, synthesized in code like the battle loop
            // (no audio file, no download). Rendered once, on first use
            // — the same ~0.2 s generation cost point as the old
            // fallback render, at the menu-to-game transition.
            if (cyberpunkClip == null)
            {
                EnsureNoise();
                float[] data = RenderCyberpunkMusic();
                cyberpunkClip = AudioClip.Create("GroundfireCyberpunkMusic", data.Length, 1, SampleRate, false);
                cyberpunkClip.SetData(data, 0);
            }
            if (medleyClip == null && battleClip == null)
            {
                EnsureNoise();
                float[] data = RenderMusic();
                battleClip = AudioClip.Create("GroundfireBattleMusic", data.Length, 1, SampleRate, false);
                battleClip.SetData(data, 0);
            }
        }

        private void EnsureEngine()
        {
            if (engineClip != null)
            {
                return;
            }
            float[] data = RenderEngineLoop();
            // 2026-11-29 fix1: stream must be false here — a streamed
            // clip (no PCM read callback) rejects SetData, which is the
            // "Cannot set data on streamed samples" console error.
            engineClip = AudioClip.Create("GroundfireEngineHum", data.Length, 1, SampleRate, false);
            engineClip.SetData(data, 0);
            engineSource.clip = engineClip;
        }

        private void EnsureSfx()
        {
            EnsureNoise();
            if (fireClip == null)
            {
                fireClip = MakeClip("GroundfireFire", RenderFire());
            }
            if (explosionClip == null)
            {
                explosionClip = MakeClip("GroundfireExplosion", RenderExplosion());
            }
            if (chimeClip == null)
            {
                chimeClip = MakeClip("GroundfireChime", RenderChime());
            }
            if (clickClip == null)
            {
                clickClip = MakeClip("GroundfireClick", RenderClick());
            }
            if (thudClip == null)
            {
                thudClip = MakeClip("GroundfireThud", RenderThud());
            }
            if (boostClip == null)
            {
                boostClip = MakeClip("GroundfireBoost", RenderBoost());
            }
            if (liftClip == null)
            {
                liftClip = MakeClip("GroundfireLift", RenderLift());
            }
            if (landClip == null)
            {
                landClip = MakeClip("GroundfireLand", RenderLand());
            }
        }

        private static AudioClip MakeClip(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // ---------- synthesis ----------

        private const float TwoPi = 2f * Mathf.PI;

        private static float Sine(float freq, float t)
        {
            return Mathf.Sin(TwoPi * freq * t);
        }

        /// <summary>Soft saw (fundamental + 2 harmonics) for bass.</summary>
        private static float Saw(float freq, float t)
        {
            return Sine(freq, t) + 0.5f * Sine(freq * 2f, t) + 0.33f * Sine(freq * 3f, t);
        }

        /// <summary>
        /// Battle loop: Am – F – C – G, one bar each, 4-bar cycle x4.
        /// Kick beats 1+3, snare 2+4, hats 16ths, bass 8ths, arp 16ths,
        /// pad whole-bar. Returns 30 s of mono float samples.
        /// </summary>
        private float[] RenderMusic()
        {
            int total = Mathf.RoundToInt(MusicLengthSeconds * SampleRate);
            float[] data = new float[total];
            float beat = 60f / MusicBpm;
            float sixteenth = beat / 4f;
            // Chord roots (Hz) and minor/major per bar: Am F C G.
            float[] roots = { 110.00f, 87.31f, 130.81f, 98.00f };
            bool[] minor = { true, false, false, false };
            // Arp pattern over chord tones (indices into tones[]).
            int[] arpPattern = { 0, 1, 2, 3, 2, 1, 2, 3 };
            float peak = 0.001f;
            float snareFilter = 0f;
            float hatFilter = 0f;
            for (int i = 0; i < total; i++)
            {
                float t = (float)i / SampleRate;
                int bar = Mathf.FloorToInt(t / MusicBarSeconds) % 4;
                float barT = t - Mathf.FloorToInt(t / MusicBarSeconds) * MusicBarSeconds;
                float root = roots[bar];
                // Chord tones: root, 3rd, 5th, octave (all x2 for the arp).
                float third = root * (minor[bar] ? 1.1892f : 1.2599f);
                float fifth = root * 1.4983f;
                int sixteenthIndex = Mathf.FloorToInt(barT / sixteenth);
                float sixteenthT = barT - sixteenthIndex * sixteenth;
                int beatIndex = Mathf.FloorToInt(barT / beat);
                float beatT = barT - beatIndex * beat;
                float sample = 0f;

                // Kick on beats 0 and 2: sine dropping 130 -> 48 Hz.
                if (beatIndex == 0 || beatIndex == 2)
                {
                    if (beatT < 0.14f)
                    {
                        float freq = 48f + 82f * Mathf.Exp(-beatT * 30f);
                        sample += Sine(freq, beatT) * 0.9f * (1f - beatT / 0.14f);
                    }
                }
                // Snare on beats 1 and 3: band-passed noise burst.
                if (beatIndex == 1 || beatIndex == 3)
                {
                    if (beatT < 0.18f)
                    {
                        float n = NoiseAt(i);
                        snareFilter += 0.25f * (n - snareFilter);
                        sample += (n - snareFilter) * 0.55f * Mathf.Exp(-beatT * 22f);
                    }
                }
                // Hats every 16th: short bright noise tick.
                if (sixteenthT < 0.03f)
                {
                    float n = NoiseAt(i + 101);
                    hatFilter += 0.6f * (n - hatFilter);
                    sample += (n - hatFilter) * 0.16f * Mathf.Exp(-sixteenthT * 90f);
                }
                // Bass on 8ths: soft saw one octave below the root.
                if (sixteenthIndex % 2 == 0 && sixteenthT < 0.22f)
                {
                    float age = sixteenthT;
                    sample += Saw(root * 0.5f, age) * 0.30f * Mathf.Exp(-age * 4f);
                }
                // Arp every 16th: plucked chord tone, two octaves up.
                // (No per-sample array allocation — the tone is picked
                // by switch, so the 661k-sample render stays allocation-
                // free in the hot loop.)
                float arpFreq;
                switch (arpPattern[sixteenthIndex % arpPattern.Length])
                {
                    case 1: arpFreq = third * 2f; break;
                    case 2: arpFreq = fifth * 2f; break;
                    case 3: arpFreq = root * 4f; break;
                    default: arpFreq = root * 2f; break;
                }
                {
                    float freq = arpFreq;
                    sample += (Sine(freq, sixteenthT) + 0.3f * Sine(freq * 3f, sixteenthT))
                        * 0.11f * Mathf.Exp(-sixteenthT * 16f);
                }
                // Pad: whole-bar chord tones, slow attack.
                {
                    float attack = Mathf.Min(1f, barT * 2f);
                    sample += (Sine(root, barT) + Sine(third, barT) + Sine(fifth, barT))
                        * 0.045f * attack;
                }
                data[i] = sample;
                float abs = Mathf.Abs(sample);
                if (abs > peak)
                {
                    peak = abs;
                }
            }
            // Normalize to 0.75 peak — the loop stays loud but unclipped.
            float scale = 0.75f / peak;
            for (int i = 0; i < total; i++)
            {
                data[i] *= scale;
            }
            return data;
        }

        /// <summary>
        /// Default music: a 30 s seamless synthesized cyberpunk loop,
        /// 128 BPM, 16 bars of Dm – Bb – Gm – A, one bar each, 4-bar
        /// cycle x4. Four-on-the-floor kick, a driving 16th-note
        /// synthwave bass (buzzy saw, octave pops on the off-16ths),
        /// a sharp plucked 16th-note arpeggio over the chord tones,
        /// hats on 16ths with offbeat accents, snare on 2+4, and a
        /// dark detuned pad — the neon-street feel for every vehicle
        /// that is not the 1989 Batmobile. Same length as the battle
        /// loop (16 x 1.875 s), so it loops without a click. Original
        /// composition, rendered from scratch like the battle loop.
        /// 2026-11-29 (Jesse): cinematic layers — a slow string-pad
        /// swell arching across the 16 bars, timpani booms on the bar
        /// downbeats, brass stabs on the chord changes, risers into
        /// bar 9 and into the loop point, and a loop-aligned echo on
        /// the arpeggio (10,500-sample delay, 63 per loop, tail
        /// wrapped) — all built to keep the loop seamless.
        /// </summary>
        private float[] RenderCyberpunkMusic()
        {
            int total = Mathf.RoundToInt(MusicLengthSeconds * SampleRate);
            float[] data = new float[total];
            float beat = 60f / MusicBpm;
            float sixteenth = beat / 4f;
            // Chord roots (Hz) and minor/major per bar: Dm Bb Gm A.
            float[] roots = { 146.83f, 116.54f, 98.00f, 110.00f };
            bool[] minor = { true, false, true, false };
            // Arp pattern over chord tones (indices into tones[]).
            int[] arpPattern = { 0, 1, 2, 3, 2, 1, 3, 2 };
            float peak = 0.001f;
            float snareFilter = 0f;
            float hatFilter = 0f;
            // 2026-11-29 (Jesse): cinematic layers — one-pole
            // filter states for the timpani attack, brass stabs and
            // risers. Each is gated to its own window, so the state
            // is ~0 at the loop boundary and the loop stays seamless.
            float timpFilter = 0f;
            float brassFilter = 0f;
            float riserFilter = 0f;
            // Arp dry signal, for the loop-aligned echo pass below.
            float[] arpDry = new float[total];
            // Echo delay: 10,500 samples = 0.4762 s (~1 beat) and
            // 63 delays fit the 30 s loop exactly (63 x 10,500 =
            // 661,500), so the echo tail wraps cleanly.
            const int echoDelay = 10500;
            const float echoGain = 0.35f;
            for (int i = 0; i < total; i++)
            {
                float t = (float)i / SampleRate;
                int bar = Mathf.FloorToInt(t / MusicBarSeconds) % 4;
                int bar16 = Mathf.FloorToInt(t / MusicBarSeconds); // 0-15, absolute bar in the loop.
                float barT = t - Mathf.FloorToInt(t / MusicBarSeconds) * MusicBarSeconds;
                float root = roots[bar];
                // Chord tones: root, 3rd, 5th (arp plays them 2 octaves up).
                float third = root * (minor[bar] ? 1.1892f : 1.2599f);
                float fifth = root * 1.4983f;
                int sixteenthIndex = Mathf.FloorToInt(barT / sixteenth);
                float sixteenthT = barT - sixteenthIndex * sixteenth;
                int beatIndex = Mathf.FloorToInt(barT / beat);
                float beatT = barT - beatIndex * beat;
                float sample = 0f;

                // Kick on every beat (four-on-the-floor): sine dropping
                // 140 -> 46 Hz.
                if (beatT < 0.14f)
                {
                    float freq = 46f + 94f * Mathf.Exp(-beatT * 30f);
                    sample += Sine(freq, beatT) * 0.85f * (1f - beatT / 0.14f);
                }
                // 2026-11-29 (Jesse): timpani boom on the bar
                // downbeat, layered under the kick — sine dropping
                // 120 -> 40 Hz over ~0.5 s plus a short lowpassed
                // noise thud. Gated to beat 0, so the boom lands
                // once per bar, on the chord change.
                if (beatIndex == 0 && barT < 0.5f)
                {
                    float timpFreq = 40f + 80f * Mathf.Exp(-barT * 10f);
                    sample += Sine(timpFreq, barT) * 0.40f * Mathf.Exp(-barT * 5f);
                    if (barT < 0.08f)
                    {
                        float n = NoiseAt(i + 303);
                        timpFilter += 0.35f * (n - timpFilter);
                        sample += timpFilter * 0.12f * Mathf.Exp(-barT * 40f);
                    }
                }
                // Snare on beats 1 and 3: band-passed noise burst.
                if (beatIndex == 1 || beatIndex == 3)
                {
                    if (beatT < 0.18f)
                    {
                        float n = NoiseAt(i);
                        snareFilter += 0.25f * (n - snareFilter);
                        sample += (n - snareFilter) * 0.5f * Mathf.Exp(-beatT * 22f);
                    }
                }
                // 2026-11-29 (Jesse): brass stab on the chord change
                // (every bar starts a new chord) — the chord tones as
                // soft saws through a one-pole lowpass, fast attack,
                // ~0.35 s decay. Quiet enough to punctuate, not lead.
                if (beatIndex == 0 && barT < 0.35f)
                {
                    float brassIn = (Saw(root, barT) + Saw(third, barT) + Saw(fifth, barT)) * 0.05f;
                    brassFilter += 0.35f * (brassIn - brassFilter);
                    sample += brassFilter * Mathf.Exp(-barT * 7f);
                }
                // Hats every 16th: short bright noise tick, accented on
                // the offbeat 8ths.
                if (sixteenthT < 0.03f)
                {
                    float n = NoiseAt(i + 101);
                    hatFilter += 0.6f * (n - hatFilter);
                    float accent = (sixteenthIndex % 2 == 1) ? 1.4f : 1f;
                    sample += (n - hatFilter) * 0.13f * accent * Mathf.Exp(-sixteenthT * 90f);
                }
                // Bass on every 16th: buzzy saw at the root, octave pop
                // on the off-16ths (steps 2, 6, 10, 14).
                {
                    float bassFreq = (sixteenthIndex % 4 == 2) ? root : root * 0.5f;
                    sample += Saw(bassFreq, sixteenthT) * 0.22f * Mathf.Exp(-sixteenthT * 7f);
                }
                // Arp every 16th: sharp plucked chord tone, two octaves up.
                // (No per-sample array allocation — the tone is picked
                // by switch, so the 661k-sample render stays allocation-
                // free in the hot loop.)
                float arpFreq;
                switch (arpPattern[sixteenthIndex % arpPattern.Length])
                {
                    case 1: arpFreq = third * 2f; break;
                    case 2: arpFreq = fifth * 2f; break;
                    case 3: arpFreq = root * 4f; break;
                    default: arpFreq = root * 2f; break;
                }
                {
                    float arpSample = Saw(arpFreq, sixteenthT) * 0.07f * Mathf.Exp(-sixteenthT * 20f);
                    sample += arpSample;
                    arpDry[i] = arpSample;
                }
                // Pad: whole-bar chord tones, detuned pair, slow attack.
                {
                    float attack = Mathf.Min(1f, barT * 2f);
                    sample += (Sine(root, barT) + Sine(root * 1.003f, barT)
                        + Sine(third, barT) + Sine(fifth, barT))
                        * 0.035f * attack;
                }
                // 2026-11-29 (Jesse): cinematic string swell under
                // the pad — each chord tone as a detuned saw pair
                // (+/-4 cents), riding one slow arch across the whole
                // loop: 0.25 at the loop point, peaking at 1.0 at bar
                // 9 (the midpoint), back to 0.25 at the boundary. The
                // arch is a raised cosine, so it is continuous AND
                // smooth at the loop point — no click, no swell jump.
                {
                    float arch = 0.25f + 0.75f * (0.5f - 0.5f * Mathf.Cos(TwoPi * t / MusicLengthSeconds));
                    sample += (Saw(root * 1.0023f, barT) + Saw(root * 0.9977f, barT)
                        + Saw(third * 1.0023f, barT) + Saw(third * 0.9977f, barT)
                        + Saw(fifth * 1.0023f, barT) + Saw(fifth * 0.9977f, barT))
                        * 0.008f * arch;
                }
                // 2026-11-29 (Jesse): risers into bar 9 (the
                // midpoint) and into the loop point (bar 16) —
                // filtered noise sweeping up across the bar before
                // the downbeat. The amplitude is a sin^2 arch that
                // starts at 0 and returns to 0 exactly at the
                // downbeat, while the filter keeps opening to the
                // end — so the whoosh lands on the beat and the
                // loop boundary stays sample-clean (value and slope
                // both 0 at the wrap).
                if (bar16 == 7 || bar16 == 15)
                {
                    float u = barT / MusicBarSeconds;
                    float arch = Mathf.Sin(Mathf.PI * u);
                    arch *= arch;
                    float coeff = 0.02f + 0.58f * u;
                    float n = NoiseAt(i + 707);
                    riserFilter += coeff * (n - riserFilter);
                    sample += riserFilter * 0.12f * arch;
                }
                data[i] = sample;
                float abs = Mathf.Abs(sample);
                if (abs > peak)
                {
                    peak = abs;
                }
            }
            // 2026-11-29 (Jesse): loop-aligned echo on the arpeggio
            // — the dry arp is echoed back at 0.4762 s (10,500
            // samples, ~1 beat) with 0.35 feedback over 4 taps.
            // 63 delays fit the 30 s loop exactly, and each echo
            // wraps around the end of the buffer ((i + k*delay) %
            // total), so the tail of the last bar lands at the start
            // of the loop exactly as if it had been playing all
            // along — the echo pattern is continuous across the wrap.
            for (int i = 0; i < total; i++)
            {
                float dry = arpDry[i];
                float gain = echoGain;
                for (int tap = 1; tap <= 4; tap++)
                {
                    int at = (i + tap * echoDelay) % total;
                    data[at] += dry * gain;
                    gain *= echoGain;
                }
            }
            // Re-measure the peak after the echo pass, so the
            // normalized loop still peaks at exactly 0.75.
            peak = 0.001f;
            for (int i = 0; i < total; i++)
            {
                float abs = Mathf.Abs(data[i]);
                if (abs > peak)
                {
                    peak = abs;
                }
            }
            // Normalize to 0.75 peak — the loop stays loud but unclipped.
            float scale = 0.75f / peak;
            for (int i = 0; i < total; i++)
            {
                data[i] *= scale;
            }
            return data;
        }

        /// <summary>2 s engine hum loop. All partials complete a whole
        /// number of cycles in 2 s (55/82.5/110 Hz), so it loops cleanly.</summary>
        private static float[] RenderEngineLoop()
        {
            int total = SampleRate * 2;
            float[] data = new float[total];
            for (int i = 0; i < total; i++)
            {
                float t = (float)i / SampleRate;
                data[i] = (Saw(55f, t) * 0.5f + Sine(82.5f, t) * 0.3f + Sine(110f, t) * 0.2f) * 0.35f;
            }
            return data;
        }

        private float[] RenderFire()
        {
            int total = Mathf.RoundToInt(0.12f * SampleRate);
            float[] data = new float[total];
            for (int i = 0; i < total; i++)
            {
                float t = (float)i / SampleRate;
                data[i] = NoiseAt(i) * 0.7f * Mathf.Exp(-t * 60f)
                    + Sine(220f, t) * 0.4f * Mathf.Exp(-t * 40f);
            }
            return data;
        }

        private float[] RenderExplosion()
        {
            int total = Mathf.RoundToInt(1.4f * SampleRate);
            float[] data = new float[total];
            float filter = 0f;
            for (int i = 0; i < total; i++)
            {
                float t = (float)i / SampleRate;
                filter += 0.12f * (NoiseAt(i) - filter);
                data[i] = filter * 0.9f * Mathf.Exp(-t * 3.5f)
                    + Sine(55f, t) * 0.8f * Mathf.Exp(-t * 2.5f);
            }
            return data;
        }

        private float[] RenderChime()
        {
            int total = Mathf.RoundToInt(0.5f * SampleRate);
            float[] data = new float[total];
            for (int i = 0; i < total; i++)
            {
                float t = (float)i / SampleRate;
                float first = Sine(880f, t) * Mathf.Exp(-t * 6f) * 0.5f;
                float secondT = t - 0.22f;
                float second = secondT > 0f
                    ? Sine(1318.5f, secondT) * Mathf.Exp(-secondT * 6f) * 0.5f
                    : 0f;
                data[i] = first + second;
            }
            return data;
        }

        private float[] RenderClick()
        {
            int total = Mathf.RoundToInt(0.06f * SampleRate);
            float[] data = new float[total];
            for (int i = 0; i < total; i++)
            {
                float t = (float)i / SampleRate;
                data[i] = Sine(1400f, t) * 0.5f * Mathf.Exp(-t * 120f);
            }
            return data;
        }

        private float[] RenderThud()
        {
            int total = Mathf.RoundToInt(0.25f * SampleRate);
            float[] data = new float[total];
            for (int i = 0; i < total; i++)
            {
                float t = (float)i / SampleRate;
                data[i] = Sine(90f, t) * 0.8f * Mathf.Exp(-t * 18f)
                    + NoiseAt(i) * 0.3f * Mathf.Exp(-t * 40f);
            }
            return data;
        }

        private float[] RenderBoost()
        {
            int total = Mathf.RoundToInt(0.9f * SampleRate);
            float[] data = new float[total];
            float filter = 0f;
            for (int i = 0; i < total; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Pow(Mathf.Sin(Mathf.PI * t / 0.9f), 1.5f);
                float alpha = 0.05f + 0.25f * (t / 0.9f);
                filter += alpha * (NoiseAt(i) - filter);
                data[i] = filter * 0.9f * env;
            }
            return data;
        }

        private float[] RenderLift()
        {
            int total = Mathf.RoundToInt(0.7f * SampleRate);
            float[] data = new float[total];
            float phase = 0f;
            for (int i = 0; i < total; i++)
            {
                float t = (float)i / SampleRate;
                float freq = 200f + 420f * (t / 0.7f);
                phase += TwoPi * freq / SampleRate;
                data[i] = Mathf.Sin(phase) * 0.5f * Mathf.Sin(Mathf.PI * t / 0.7f);
            }
            return data;
        }

        private float[] RenderLand()
        {
            int total = Mathf.RoundToInt(0.5f * SampleRate);
            float[] data = new float[total];
            float phase = 0f;
            for (int i = 0; i < total; i++)
            {
                float t = (float)i / SampleRate;
                float freq = 320f - 250f * (t / 0.5f);
                phase += TwoPi * freq / SampleRate;
                data[i] = Mathf.Sin(phase) * 0.5f * Mathf.Sin(Mathf.PI * t / 0.5f)
                    + Sine(90f, t) * 0.4f * Mathf.Exp(-t * 18f);
            }
            return data;
        }
    }
}
