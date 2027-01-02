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
// Real weapon/collision SFX (2026-11-30, Jesse): firing sounds from
// Galaxy on Fire 2, Space Commander: War and Trade, and Deep 3D
// Submarine Odyssey, plus GoF2's collision sound — real clips from
// those games' own files, staged in Resources/Audio/ (see
// EnsureWeaponSfx + the mapping table in PrimaryFireClip /
// MissileLaunchClip / TurretFireClip). The synthesized fire/thud
// clips are KEPT as fallbacks: if a staged file is ever missing,
// the game still plays a sound instead of going silent.
//
// Per-vehicle music (2026-11-29): the medley plays ONLY while the
// player is driving the 1989 Batmobile — or, since 2026-12-01
// (Jesse), the built-in 1989 Batwing (Batwing1989 = 255, same
// medley, same rule). Both are built-in, no mod vehicle selected.
// Every other vehicle gets the default futuristic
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
// SeaQuest theme (2026-12-01, Jesse): the seaQuest DSV opening
// theme (Resources/Audio/SeaQuestTheme.mp3 — the pilot "To Be or
// Not to Be" opening credits, composed by John Debney) plays
// whenever the built-in SeaQuest submarine is equipped — driving
// or diving, looped, and it never swaps back to the default track
// (same stay-rule as the Batwing fanfare and the DeLorean theme).
// Matched by VehicleId.SeaQuest = 221. A mod with its own music
// still wins over it (per-mod music is checked first); it wins
// over the default gameplay track.
//
// Per-mod music (2026-12-01, Jesse): a mod can carry its own
// background music — mod.json "music" names an audio file inside
// the mod folder (.mp3/.ogg/.wav/.aac/.m4a/.aif/.aiff), loaded at
// runtime from the device and played looped while the mod is
// equipped. It wins over the Batwing fanfare rule; a mod without
// music keeps the old rules. While the clip loads, the fallback
// track keeps playing and the mod track swaps in through the
// normal crossfade once loaded.
//
// Vossk homeworld music (2026-12-05, Jesse, build #119): Jesse's
// "Methodic Hum" (Resources/Audio/VosskHomeworldMusic.mp3, made
// with Suno) plays whenever the player is in the Vossk homeworld,
// looped. It IS the world's music there: it takes precedence over
// every vehicle track (including per-mod music) while in Vossk,
// and the vehicle rules only apply in Terran. Vossk-only by
// Jesse's word — the standing world rule (everything in every
// world) does not apply here.
//
// Void homeworld music (2026-12-05, Jesse, build #150 — Void
// homeworld): Jesse's "The Hive's Will" (made with Suno) plays
// whenever the player is in the Void homeworld, looped — the
// planet track (Resources/Audio/VoidHomeworldMusic.mp3) on the
// planet, the space track
// (Resources/Audio/VoidHomeworldSpaceMusic.mp3) in space
// (JumpGateSystem.IsInSpace). Same precedence as the Vossk track
// after the 2026-12-05 flip ("Yes vehicle music wins"): every
// vehicle track (built-in and per-mod) wins over both Void
// tracks; the Void tracks replace the default track in Void only.
// Terran and Vossk music are untouched. There is no Terran or
// Vossk space track — the Void space track is the game's first
// space-specific music.
//
// Dune System music (2026-12-15, Jesse, build #394): his four
// Dune (1984) tracks (Resources/Audio/DuneMusic/) play as a
// playlist in his screenshot order — 1 Intro / Opening Credits /
// Princess Irulan, 2 Main Theme, 3 Big Battle, 4 Prophecy
// Theme — then loop back to track 1. The playlist is the Dune
// System's world music: every Dune planet (WorldId.Arrakis..
// Sikun) and Dune space (CurrentWorld stays the Dune planet in
// its space zone, so planet<->space never restarts it). Same
// precedence as the Vossk / Void / Mars world tracks after the
// 2026-12-05 flip: vehicle music wins over it, and the Options
// "game default" choice plays it even in a vehicle with its own
// track. Never on the main menu. The clips load lazily, only in
// the Dune System, so the 25 MB playlist costs nothing elsewhere.
//
// U.S.S. Enterprise NCC-1701 music (2026-12-17, Jesse,
// build #396): his two Star Trek: The Original Series
// tracks (Resources/Audio/EnterpriseMusic/) play as a
// two-track vehicle playlist while the built-in
// U.S.S. Enterprise NCC-1701 is equipped — flying or
// driving, in his order: 1 Original Series Main Title
// (his 2nd file), 2 Main Title and Closing Theme (his
// 1st file) — then loop both in that order. Same vehicle-
// track precedence as the other built-in themes: it wins
// over world music (including the Dune playlist), the
// Options "game default" choice overrides it, per-mod
// music still wins for a mod, and it never plays on the
// main menu. Entering the Enterprise restarts at track
// 1; planet<->space never restarts it.
//
// Men in Black Flying Car music (2026-12-17, Jesse,
// build #396): his two Men in Black tracks
// (Resources/Audio/MenInBlackMusic/) play as a
// two-track vehicle playlist while the built-in Men in
// Black Flying Car is equipped — flying or driving, in
// his order: 1 Main Theme, 2 Closing Theme — then loop
// both in that order. Same vehicle-track precedence as
// the Enterprise playlist above: it wins over world
// music (including the Dune playlist), the Options
// "game default" choice overrides it, per-mod music
// still wins for a mod, and it never plays on the main
// menu. Entering the car restarts at track 1;
// planet<->space never restarts it.
//
// Armageddon Shuttle music (2026-12-17, Jesse,
// build #396): his two Armageddon tracks
// (Resources/Audio/ArmageddonMusic/) play as a
// two-track vehicle playlist while the built-in
// Armageddon Shuttle is equipped — flying or driving,
// in his order: 1 Theme from Armageddon, 2
// End-of-Movie Music — then loop both in that order.
// Same vehicle-track precedence as the Enterprise /
// Men in Black playlists above: it wins over world
// music (including the Dune playlist), the Options
// "game default" choice overrides it, per-mod music
// still wins for a mod, and it never plays on the main
// menu. Entering the shuttle restarts at track 1;
// planet<->space never restarts it.
//
// X-Wing T-65B music (2026-12-20, Jesse, build #445): his
// Star Wars: A New Hope Main Title (5:24,
// Resources/Audio/StarWarsMusic/) plays as a one-track
// vehicle playlist while the built-in X-Wing T-65B is
// equipped — flying or driving — looping. Same
// vehicle-track precedence as the Enterprise / Men in
// Black / Armageddon playlists above: it wins over world
// music (including the Dune playlist), the Options "game
// default" choice overrides it, per-mod music still wins
// for a mod, and it never plays on the main menu.
// Entering the X-Wing restarts the track; planet<->space
// never restarts it.
//
// TIE Fighter music (2026-12-20, Jesse, build #445): his
// Imperial March (Darth Vader's Theme, 3:03,
// Resources/Audio/StarWarsMusic/) plays as a one-track
// vehicle playlist while the built-in TIE Fighter is
// equipped — flying or driving — looping. Same precedence
// as the X-Wing playlist above: wins over world music, the
// Options "game default" choice overrides it, per-mod music
// still wins for a mod, never on the main menu. Entering
// the TIE Fighter restarts the track; planet<->space never
// restarts it.
//
// Docking voice line (2026-11-30, Jesse): the Space Commander
// "Ground crew is ready. Welcome home!" line
// (Resources/Audio/SpaceCommanderWelcomeHome.mp3, from Space
// Commander: War and Trade by Home Net Games) plays once when the
// player docks at any hangar/garage — a one-shot over the ducked
// music, never looped, never replacing the per-vehicle theme.
// 2026-12-06 (build #175, Jesse): in the Void homeworld that line
// is replaced by the Void dialogue line (Resources/Audio/
// Gof2VoidDocking.mp3 — the Void vocal, RADIO_24_0 from Galaxy on
// Fire 2's main-story mission-24 radio dialogue: the unintelligible
// alien speech immediately before Keith Maxwell's "They don't sound
// too friendly, do they?" (RADIO_24_1); build #184, replacing the
// build #175 Cornelius Tenner line); Terran and Vossk keep the Space
// Commander line.
//
// Terran / Mido space-station music (2026-12-23, Jesse,
// build #511): his "Station Quiet" track
// (Resources/Audio/StationQuiet.mp3, supplied by Jesse,
// converted from his 40 MB WAV to 320 kbps MP3) is the
// docked-station music at Terran and Midorian (Mido) SPACE
// stations, looped while the station screen / hangar is
// open. It wins over vehicle and world music while docked
// there (the station is the place you are in); undocking
// crossfades back to the normal rules. Ground hangars, sky
// stations, water stations and every other faction's
// stations keep today's music. The Kaamo Club station is
// excluded (Jewel's call — it has its own identity; flag
// for Jesse). Docking voice lines still play over it,
// ducked as usual; the lounge ambience still layers on the
// LOUNGE tab. Credited to Jesse in the credits.
//
// Behaviour (simple, robust — polled every frame, no event wiring that
// can miss):
//   * Music: the main menu plays Jesse's "Ground Fire" menu track
//     (started on MainMenuUI.Show, swapped for the gameplay track
//     on Hide). Pause menu = paused.
//   * Battle intensity: full volume when a raider is within 150 m of the
//     player, or for 8 s after the player fires or takes damage;
//     cruise volume otherwise. Garage open or dialogue open ducks it.
//   * Engine hum: a 2 s seamless loop whose pitch and volume follow the
//     player vehicle's speed (silent in the menu / while paused).
//   * One-shot SFX, all synthesized: weapon fire, explosion, credits
//     chime, button click, collision thud, boost whoosh, fly lift/land.
//     Thud and chime are rate-limited so a collision scrape or a credit
//     burst cannot spam them.
//   * Downloaded sounds (2026-12-04, build #98, Jesse): muscle start +
//     driving loop, jet flying loop, brake squeal, boost riser, stealth
//     shimmer, laser + bullet fire, missile launch, jet landing, air /
//     drive stunt, portal wormhole — staged in Resources/Audio/, lazily
//     loaded by EnsureDownloadedSfx, each with the previous sound kept
//     as the missing-file fallback. See SOUNDS.md in build98/.
//
// Singleton pattern follows MobileControls (lazy Instance, auto-creates
// its GameObject, DontDestroyOnLoad). All public static Play* methods
// are null-safe: calling one before the manager exists creates it, and
// the clip renderers run once, on first use, so the menu never pays
// the music-generation cost (~0.2 s) until gameplay starts.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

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
        // v647: readout-visible music state (Jesse: default AI
        // music instead of faction track) so the exact clip
        // the game selected can be seen on the RAM/FPS readout.
        public static string MusicDebug { get; private set; }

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
        // Build #419 (Jesse): story narration — menu music
        // very low under Paloma's voice, not off.
        private const float MusicVolumeNarration = 0.05f;
        private bool narrationMusicDuck;
        // 2026-12-18 (Jesse, build #404): music plays louder
        // while on Dune worlds (Arrakis..Sikun, incl. Dune
        // space). Playback gain only — no Dune sound profile
        // and no default/slider changes; the MUSIC slider and
        // mute still scale it through MusicFactor, and the
        // target is clamped to 1 in UpdateMusic.
        // Build #443 (Jesse): "Double Dune music again" —
        // gain 1.8 -> 3.6, double the previous Dune level.
        // At slider 100% cruise goes 0.756 -> capped 1.0
        // and battle was already capped; below the cap the
        // Dune level doubles exactly.
        private const float DuneMusicGain = 3.6f;

        // 2026-12-01 (Jesse): Options menu — user volume + mute
        // per channel, persisted in PlayerPrefs (the game's settings
        // pattern, like AUTODOCK). Mute silences the channel; the
        // slider value is kept, so unmute restores it. MusicFactor /
        // SfxFactor are the multipliers applied at the volume
        // assignment points: StartMenuMusic, UpdateMusic's target,
        // UpdateEngine's target, and the SFX source every frame in
        // Update (PlayOneShot's volume multiplies the source volume,
        // so one assignment scales every one-shot). Additive only —
        // no change to track selection (DesiredMusicClip) or any SFX
        // call site.
        private const string MusicVolumeKey = "Groundfire.MusicVolume";
        private const string SfxVolumeKey = "Groundfire.SfxVolume";
        private const string MusicMuteKey = "Groundfire.MusicMuted";
        private const string SfxMuteKey = "Groundfire.SfxMuted";
        // 2026-12-06 (Jesse, build #177): which music plays —
        // 0 = the equipped vehicle's own track (the default,
        // today's behaviour), 1 = the world's default track even
        // when the vehicle has its own. Persisted like the other
        // audio settings above.
        private const string MusicSourceKey = "Groundfire.MusicSource";
        // 2026-12-19 (Jesse, build #417): enemy fire sound
        // on/off toggle in Options (Page 2 SOUND). Default ON;
        // OFF silences every enemy shot while keeping the
        // ENEMY FIRE slider value for when it is turned back on.
        private const string EnemyFireEnabledKey =
            "Groundfire.EnemyFireEnabled";

        private float musicVolumeUser = 1f;
        private float sfxVolumeUser = 1f;
        private bool musicMuted;
        private bool sfxMuted;
        private bool musicSourceGameDefault;
        private bool enemyFireEnabled = true;

        /// <summary>Options menu: music volume 0..1 (default 1).
        /// Persisted; applies live through MusicFactor.</summary>
        public static float MusicVolume
        {
            get { return instance != null ? instance.musicVolumeUser : PlayerPrefs.GetFloat(MusicVolumeKey, 1f); }
            set
            {
                float v = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MusicVolumeKey, v);
                PlayerPrefs.Save();
                if (instance != null)
                {
                    instance.musicVolumeUser = v;
                }
            }
        }

        /// <summary>Options menu: sound (SFX + engine) volume 0..1
        /// (default 1). Persisted; applies live through SfxFactor.</summary>
        public static float SfxVolume
        {
            get { return instance != null ? instance.sfxVolumeUser : PlayerPrefs.GetFloat(SfxVolumeKey, 1f); }
            set
            {
                float v = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(SfxVolumeKey, v);
                PlayerPrefs.Save();
                if (instance != null)
                {
                    instance.sfxVolumeUser = v;
                }
            }
        }

        /// <summary>Options menu: music muted. The slider value is
        /// kept, so unmuting restores it.</summary>
        public static bool MusicMuted
        {
            get { return instance != null ? instance.musicMuted : PlayerPrefs.GetInt(MusicMuteKey, 0) == 1; }
            set
            {
                PlayerPrefs.SetInt(MusicMuteKey, value ? 1 : 0);
                PlayerPrefs.Save();
                if (instance != null)
                {
                    instance.musicMuted = value;
                }
            }
        }

        /// <summary>Options menu: sound (SFX + engine) muted. The
        /// slider value is kept, so unmuting restores it.</summary>
        public static bool SfxMuted
        {
            get { return instance != null ? instance.sfxMuted : PlayerPrefs.GetInt(SfxMuteKey, 0) == 1; }
            set
            {
                PlayerPrefs.SetInt(SfxMuteKey, value ? 1 : 0);
                PlayerPrefs.Save();
                if (instance != null)
                {
                    instance.sfxMuted = value;
                }
            }
        }

        /// <summary>Options menu (2026-12-06, Jesse, build #177):
        /// true = play the game's default music (the world's
        /// default track) even when the equipped vehicle has its
        /// own track; false = vehicle music, today's behaviour
        /// (the default). Persisted; applies live — UpdateMusic
        /// polls DesiredMusicClip every frame and crossfades on
        /// a change, so flipping it swaps the track in-game.</summary>
        public static bool MusicGameDefault
        {
            get { return instance != null ? instance.musicSourceGameDefault : PlayerPrefs.GetInt(MusicSourceKey, 0) == 1; }
            set
            {
                PlayerPrefs.SetInt(MusicSourceKey, value ? 1 : 0);
                PlayerPrefs.Save();
                if (instance != null)
                {
                    instance.musicSourceGameDefault = value;
                }
            }
        }

        /// <summary>Options Page 2 SOUND (2026-12-19, Jesse,
        /// build #417): enemy fire sound on/off. Default ON.
        /// OFF silences NPC / raider / boss shots (every
        /// EnemyFire-category path); the ENEMY FIRE slider
        /// value is kept, so ON restores it. Persisted;
        /// applies live to the next shot.</summary>
        public static bool EnemyFireEnabled
        {
            get { return instance != null ? instance.enemyFireEnabled : PlayerPrefs.GetInt(EnemyFireEnabledKey, 1) == 1; }
            set
            {
                PlayerPrefs.SetInt(EnemyFireEnabledKey, value ? 1 : 0);
                PlayerPrefs.Save();
                if (instance != null)
                {
                    instance.enemyFireEnabled = value;
                }
            }
        }

        private float MusicFactor() { return musicMuted ? 0f : musicVolumeUser; }
        private float GameplayMusicFactor()
        {
            return MusicFactor()
                * (IsDuneWorld() ? DuneMusicGain : 1f);
        }
        private float SfxFactor() { return sfxMuted ? 0f : sfxVolumeUser; }

        // 2026-12-18 (Jesse, build #402): Options Page 2 SOUND —
        // one volume slider per major sound-effect category
        // (primary / secondary / turret / auto fire / enemy fire,
        // driving, flying, and the rest of the game's SFX
        // grouped). Each is 0..1, persisted in PlayerPrefs,
        // default 1 (existing saves hear no change), and
        // multiplies UNDER the master SOUND slider / mute
        // (SfxFactor): one-shots scale at their PlayOneShot
        // volume, loops at their per-frame target volume, so a
        // slider applies live with no restart. Music keeps its
        // own Page 1 slider and is not duplicated here.
        // AUTO FIRE is the player's own automatic fire: primaries
        // while the AUTO FIRE latch is on, plus the deployed
        // sentry gun. ENEMY FIRE is separate (Jesse, 2026-12-18):
        // NPC shots.
        public enum SoundCategory
        {
            PrimaryFire,
            SecondaryFire,
            TurretFire,
            AutoFire,
            EnemyFire,
            Driving,
            Flying,
            Boost,
            Explosions,
            Impacts,
            Voices,
            UiClicks,
            Rewards,
            WaterDiving,
            Ambience,
            Seasonal,
            SpecialFx,
            Count
        }

        private static readonly string[] SoundCategoryLabels =
        {
            "PRIMARY FIRE",
            "SECONDARY FIRE",
            "TURRET FIRE",
            "AUTO FIRE",
            "ENEMY FIRE",
            "DRIVING",
            "FLYING",
            "BOOST",
            "EXPLOSIONS",
            "IMPACTS",
            "VOICES",
            "UI CLICKS",
            "REWARDS",
            "WATER / DIVING",
            "AMBIENCE",
            "SEASONAL",
            "SPECIAL FX"
        };

        private const string SoundVolumeKeyPrefix =
            "Groundfire.SoundVolume.";

        private readonly float[] soundCategoryVolumes =
            new float[(int)SoundCategory.Count];

        public static int SoundCategoryCount
        {
            get { return (int)SoundCategory.Count; }
        }

        public static string SoundCategoryLabel(SoundCategory category)
        {
            int i = (int)category;
            return i >= 0 && i < SoundCategoryLabels.Length
                ? SoundCategoryLabels[i] : category.ToString();
        }

        /// <summary>Options Page 2: one category's volume 0..1
        /// (default 1). Persisted the moment it changes.</summary>
        public static float GetSoundVolume(SoundCategory category)
        {
            int i = (int)category;
            if (i < 0 || i >= (int)SoundCategory.Count)
            {
                return 1f;
            }
            return instance != null
                ? instance.soundCategoryVolumes[i]
                : Mathf.Clamp01(PlayerPrefs.GetFloat(
                    SoundVolumeKeyPrefix + category, 1f));
        }

        public static void SetSoundVolume(
            SoundCategory category, float value)
        {
            int i = (int)category;
            if (i < 0 || i >= (int)SoundCategory.Count)
            {
                return;
            }
            float v = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SoundVolumeKeyPrefix + category, v);
            PlayerPrefs.Save();
            if (instance != null)
            {
                instance.soundCategoryVolumes[i] = v;
            }
        }

        private float CategoryFactor(SoundCategory category)
        {
            // Build #417: the enemy-fire toggle is a hard gate
            // under the slider — OFF means no enemy shot is
            // audible on any categorized path.
            if (category == SoundCategory.EnemyFire
                && !enemyFireEnabled)
            {
                return 0f;
            }
            int i = (int)category;
            return i >= 0 && i < soundCategoryVolumes.Length
                ? soundCategoryVolumes[i] : 1f;
        }

        // One categorized one-shot on the shared SFX source. The
        // source volume already carries the master SOUND slider /
        // mute (set every frame in Update), so the category
        // volume multiplies under it.
        private void PlaySfx(
            SoundCategory category, AudioClip clip, float volume)
        {
            if (clip != null)
            {
                sfxSource.PlayOneShot(clip,
                    Mathf.Clamp01(volume) * CategoryFactor(category));
            }
        }

        // Build #461 (Jesse): EVERY weapon a unique sound.
        // The base clip stays the original game's (GoF2 FMOD
        // bank clips, Space Commander clips for GoF1 classes,
        // Deep harpoon — audit in NOTES; GoF1's own audio and
        // any GoF3 bank are NOT on disk, flagged, and no GoF3
        // weapons exist yet). Each weapon then plays through
        // a pooled source at its own pitch + stereo pan
        // derived from its id+name signature, so no two of
        // the 158 catalogue weapons sound the same.
        private readonly AudioSource[] weaponSources =
            new AudioSource[12];
        private int weaponSourceCursor;

        private void PlayWeaponSfx(SoundCategory category,
            AudioClip clip, float volume, WeaponDef def)
        {
            if (clip == null)
            {
                return;
            }
            if (def == null)
            {
                PlaySfx(category, clip, volume);
                return;
            }
            int slot = weaponSourceCursor;
            weaponSourceCursor =
                (weaponSourceCursor + 1) % weaponSources.Length;
            AudioSource src = weaponSources[slot];
            if (src == null)
            {
                src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                weaponSources[slot] = src;
            }
            // Same FNV signature family as the shot graphic.
            uint h = 2166136261u;
            string s = (def.Id ?? "") + "|" + (def.Name ?? "");
            for (int i = 0; i < s.Length; i++)
            {
                h ^= s[i];
                h *= 16777619u;
            }
            float f1 = ((h >> 8) & 0xFFFF) / 65535f;
            float f2 = ((h >> 24) & 0xFF) / 255f;
            // 2026-12-29 (Jesse): GoF2 weapons play their
            // ORIGINAL sound unaltered — pitch 1, no pan shift.
            // Other weapons keep their unique pitch/pan.
            bool originalWeapon = def.Id != null
                && def.Id.StartsWith("gof2_");
            src.pitch = originalWeapon ? 1f : 0.72f + f1 * 0.66f;
            src.panStereo = originalWeapon ? 0f : (f2 - 0.5f) * 0.7f;
            src.volume = sfxSource != null ? sfxSource.volume : 1f;
            src.PlayOneShot(clip, Mathf.Clamp01(volume)
                * CategoryFactor(category));
        }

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
        // 2026-12-01 (Jesse): the seaQuest DSV opening theme
        // (Resources/Audio/SeaQuestTheme.mp3) — the SeaQuest
        // submarine's track while equipped, looped.
        private AudioClip seaQuestClip;
        // 2026-12-02 (Jesse, build #51): the Batman Begins &
        // Dark Knight Medley (Resources/Audio/TumblerMedley.mp3,
        // 54 minutes, fan-made, supplied by Jesse) — the Tumbler's
        // track while equipped, looped. The TDKR Bat (build #52)
        // plays this same clip — one field, one file, no second copy.
        private AudioClip darkKnightMedleyClip;
        // 2026-12-10 (Jesse, build #323): the RoboCop (1987) theme
        // (Resources/Audio/RobocopTheme.mp3, 3:04, 192 kbps,
        // supplied by Jesse) — the RoboCop Car's track while
        // equipped, looped. The file's own ID3 tags name no
        // composer; the 1987 film score is by Basil Poledouris
        // (see the credits entry).
        private AudioClip robocopClip;
        // 2026-12-12 (Jesse, build #372): the "Iron Man" tribute
        // (Resources/Audio/IronManTribute.mp3, 3:14, 128 kbps,
        // supplied by Jesse) — the Iron Man vehicle's track while
        // equipped, looped. A tribute to Black Sabbath's "Iron
        // Man"; the file's own ID3 tags name the title ("IRON MAN
        // TRIBUTE BEST PART") but no performer (see the credits
        // entry — performer unknown, to confirm).
        private AudioClip ironManClip;
        // 2026-12-13 (Jesse, build #383): "Ghostbusters" by
        // Ray Parker Jr. (Resources/Audio/Ghostbusters.mp3,
        // 4:05, 320 kbps, supplied by Jesse) — the Ecto-1's
        // track while equipped, looped. The file's own tags
        // name no artist; the filename does (see credits).
        private AudioClip ghostbustersClip;
        // 2026-12-17 (Jesse, build #400): the TMNT theme
        // (Resources/Audio/TmntTheme.mp3, 1:28, supplied by
        // Jesse) — the Turtle Van's track while equipped, looped.
        private AudioClip tmntClip;
        // 2026-12-17 (Jesse, build #400): Optimus Prime music
        // (Resources/Audio/OptimusTheme.mp3, 1:17, supplied by
        // Jesse) — Transformers G1 intro/outro looped while
        // Optimus is equipped.
        private AudioClip optimusClip;
        // 2026-12-17 (Jesse, build #400): Arrival to Earth
        // (Resources/Audio/OptimusMovieTheme.mp3, 5:28, Steve
        // Jablonsky, supplied by Jesse) — movie Optimus track
        // while equipped, looped.
        private AudioClip optimusMovieClip;
        // 2026-12-17 (Jesse, build #400): Bumblebee
        // (Resources/Audio/BumblebeeTheme.mp3, 3:59, Steve
        // Jablonsky, supplied by Jesse) — shared track for both
        // Bumblebee Camaros while equipped, looped.
        private AudioClip bumblebeeClip;
        // 2026-12-17 (Jesse, build #401): Knight Rider main
        // title (Resources/Audio/KnightRiderTheme.mp3, 1:20,
        // supplied by Jesse) — KITT's track while equipped, looped.
        private AudioClip knightRiderClip;
        // 2026-12-17 (Jesse, build #401): Green Hornet 1966 main
        // theme (Resources/Audio/GreenHornetTheme.mp3, 1:33,
        // supplied by Jesse) — Green Hornet Car track, looped.
        private AudioClip greenHornetClip;
        // 2026-12-13 (Jesse, build #383): the Ecto-1 siren
        // (Resources/Audio/Ecto1Siren.mp3, 0:18, supplied by
        // Jesse; file title "Ecto-1_Ecto-1A Siren Sound") —
        // looped SFX while the Ecto-1 is moving, on its own
        // source (see UpdateEcto1Siren). Never on the menu.
        private AudioClip ecto1SirenClip;
        private AudioSource ecto1SirenSource;
        // 2026-12-01 (Jesse): his "Ground Fire" tracks (made with
        // Suno) — GroundFireMenu.mp3 is the main-menu music,
        // GroundFireDefault.mp3 is the default gameplay music for
        // every vehicle without its own track (replaces the
        // synthesized cyberpunk loop as the default; the cyberpunk
        // loop stays as the fallback if the file is missing).
        private AudioClip menuClip;
        private AudioClip defaultClip;
        // 2026-12-05 (Jesse, build #119): "Methodic Hum"
        // (Resources/Audio/VosskHomeworldMusic.mp3, made with Suno,
        // supplied by Jesse) — the Vossk homeworld's music, looped,
        // whenever the player is in the Vossk homeworld.
        private AudioClip vosskHomeworldClip;
        // 2026-12-05 (build #121): throttle for the Vossk-clip
        // retry in UpdateMusic (one attempt per second, not per
        // frame).
        private float vosskRetryTimer;
        // 2026-12-05 (Jesse, build #150 — Void homeworld): "The
        // Hive's Will" (made with Suno, supplied by Jesse) — the
        // Void homeworld's music, looped: the planet track
        // (Resources/Audio/VoidHomeworldMusic.mp3) on the planet,
        // the space track
        // (Resources/Audio/VoidHomeworldSpaceMusic.mp3) in space
        // (JumpGateSystem.IsInSpace). Same precedence as the Vossk
        // track after the #119 flip: vehicle music wins over both.
        private AudioClip voidHomeworldClip;
        private AudioClip voidHomeworldSpaceClip;
        // 2026-12-05 (build #150 — Void homeworld): throttle for
        // the Void-clip retry in UpdateMusic (one attempt per
        // second, not per frame — same shape as vosskRetryTimer).
        private float voidRetryTimer;
        // 2026-12-08 (Jesse, build #277): "Deep Blue Discovery"
        // (Resources/Audio/DeepBlueDiscovery.mp3, made with Suno,
        // supplied by Jesse) — the Terran homeworld's underwater
        // music, looped, whenever the player is diving on Terran
        // (GameManager.CurrentWorld == WorldId.Terran and the
        // player vehicle IsDiving). It IS Terran's underwater
        // world track: it replaces the default track while diving
        // on Terran, and the vehicle rules still apply — same
        // precedence as the Vossk track after the #119 flip
        // ("Yes vehicle music wins"): every vehicle track wins
        // over it, so a vehicle with its own track (e.g. the
        // SeaQuest theme) keeps playing while diving.
        // 2026-12-08 (Jesse, build #303): the same clip is also
        // the Water World's whole-world music — the whole planet
        // is water, so it plays on the surface, while diving, and
        // in Water space, with no IsDiving gate (see
        // WorldDefaultMusicClip).
        private AudioClip terranUnderwaterClip;
        // 2026-12-08 (Jesse, build #277): "Red Planet Whispers"
        // (Resources/Audio/RedPlanetWhispers.mp3, made with Suno,
        // supplied by Jesse — converted from his 53.5 MB WAV to
        // 320 kbps MP3) — the Mars homeworld's music, looped,
        // whenever the player is on Mars (WorldId.Mars). Mars had
        // no world track before this; it fell through to the
        // default gameplay track.
        private AudioClip marsHomeworldClip;
        // 2026-12-08 (Jesse, build #277): throttles for the
        // Terran-underwater and Mars clip retries in UpdateMusic
        // (one attempt per second, not per frame — same shape as
        // vosskRetryTimer / voidRetryTimer). 2026-12-08 (Jesse,
        // build #303): the Water World retry for the same Deep
        // Blue Discovery clip reuses terranUnderwaterRetryTimer.
        private float terranUnderwaterRetryTimer;
        private float marsRetryTimer;
        // 2026-12-23 (Jesse, build #511): "Station Quiet"
        // (Resources/Audio/StationQuiet.mp3, supplied by
        // Jesse) — docked music at Terran and Midorian (Mido)
        // space stations, looped while docked there. Wins
        // over vehicle/world music while the station screen
        // is open (see DesiredMusicClip head); undocking
        // returns to the normal rules through the crossfade.
        private AudioClip stationQuietClip;
        private float stationQuietRetryTimer;
        // 2026-12-28 (Jesse): Galaxy on Fire 2 faction music,
        // extracted from his FMOD_GOF2_MUSIC bank (Fishlabs).
        // Space: Space_Terraner/Nivelianer/Midorianer +
        // Space_NoCombat_Void; hangar: Station_Terraner/
        // Nivelianer/Midorianer; Pirate battle: Space_Battle_Full.
        // Kaamo has no GoF2 track of its own (Kaamo Club sits in
        // Nivelian space in GoF2) so Kaamo uses the Nivelian
        // tracks; Pirate likewise uses Midorian (no pirate track
        // in the bank). Void planet keeps Jesse's AI Hive's Will
        // planet track; his Hive's Will SPACE track moves to the
        // Void Boss system. Vossk and every unmatched race keep
        // their current music. Lazily loaded, cached by name.
        private readonly Dictionary<string, AudioClip> gof2FactionClips =
            new Dictionary<string, AudioClip>();
        // 2026-12-28 (Jesse, v592): Independence Day (1996)
        // music by David Arnold, found online at his request:
        // main theme (End Credits suite, 9:15) for the Black
        // Hole system, battle cue "The Day We Fight Back"
        // (film version, 4:45) during Unknown Alien (alien
        // fighter) incursions. Credited in CreditsUI.
        private AudioClip id4MainClip;
        private AudioClip id4BattleClip;
        private AudioClip Id4MainClip()
        {
            if (id4MainClip == null)
                id4MainClip = Resources.Load<AudioClip>(
                    "Audio/IndependenceDayMainTheme");
            return id4MainClip;
        }
        private AudioClip Id4BattleClip()
        {
            if (id4BattleClip == null)
                id4BattleClip = Resources.Load<AudioClip>(
                    "Audio/IndependenceDayBattle");
            return id4BattleClip;
        }
        // v659 (Jesse, 2026-12-31): his supplied Independence
        // Day "Beginning" intro (2:05, moon plaque opening)
        // plays BEFORE the first song in the Black Hole
        // system — once per entry, then the main theme
        // (Id4MainClip) loops as before. Leaving the system
        // resets it, so re-entering replays the intro.
        // Non-looping playlist-style clip: UpdateMusic
        // advances to the main theme when it ends.
        private AudioClip id4IntroClip;
        private bool blackHoleIntroPlayed;
        private float blackHoleIntroStartedAt;
        private AudioClip Id4IntroClip()
        {
            if (id4IntroClip == null)
                id4IntroClip = Resources.Load<AudioClip>(
                    "Audio/IndependenceDayBeginning");
            return id4IntroClip;
        }
        // v660 (Jesse, 2026-12-31): the Independence Day
        // alien signal (his supplied clip, breath/voice
        // filtered out, repeating signal only, ~1.9 s)
        // loops under the other music the whole time
        // the player is in the Black Hole system —
        // intro, main theme and battle cue all play
        // over it. Dedicated looping source (same
        // pattern as the Ecto-1 siren) so it never
        // fights musicSource's track selection.
        private AudioClip id4AlienSignalClip;
        private AudioSource alienSignalSource;
        private float alienSignalRetryAt;
        private AudioClip Id4AlienSignalClip()
        {
            if (id4AlienSignalClip == null
                && Time.time >= alienSignalRetryAt)
            {
                alienSignalRetryAt = Time.time + 1f;
                id4AlienSignalClip = Resources.Load<AudioClip>(
                    "Audio/IndependenceDayAlienSignal");
                if (id4AlienSignalClip == null)
                    Debug.LogError("[AudioManager] IndependenceDayAlienSignal STILL missing in Black Hole — the clip is not in this build (clean rebuild needed).");
            }
            return id4AlienSignalClip;
        }
        private void UpdateAlienSignalLoop(bool menuShowing, bool paused)
        {
            if (alienSignalSource == null) return;
            bool active = !menuShowing && !paused
                && musicPlaying && !musicPaused
                && GameManager.CurrentWorld == WorldId.BlackHole;
            // Under the music, not over it (0.3 is
            // Jewel's call); follows the user's music
            // volume/mute like the track it sits under.
            UpdateLoopSource(alienSignalSource,
                active ? Id4AlienSignalClip() : null,
                active, 0.3f * MusicFactor(), 1f);
        }
        private AudioClip Gof2FactionClip(string name)
        {
            AudioClip clip;
            if (!gof2FactionClips.TryGetValue(name, out clip) || clip == null)
            {
                clip = Resources.Load<AudioClip>("Audio/Gof2Music/" + name);
                gof2FactionClips[name] = clip;
                if (clip == null)
                    Debug.LogError("[AudioManager] GoF2 music clip MISSING: Audio/Gof2Music/" + name + " — default track will play instead.");
            }
            return clip;
        }
        // Faction kind for music routing: the same
        // FactionBuildingKind the garage stock / towns use.
        private static string MusicFactionKind(WorldId world)
        {
            if (world == WorldId.Kaamo) return "Nivelian";
            // v640 (Jesse): every faction area uses its own
            // space/hangar music. FactionBuildingKind leaves
            // Neox Nivelian/Midorian and Extra Midorian worlds
            // unmatched, so resolve those from their data.
            if (WorldData.IsNeoxWorld(world))
            {
                string k = NeoxData.NpcKindFor(world);
                if (k == "Nivelian" || k == "Midorian"
                    || k == "Vossk" || k == "Terran") return k;
                if (k == "Pirate") return "Midorian";
            }
            if (WorldData.IsExtraWorld(world))
            {
                if (ExtraData.IsPirateWorld(world)) return "Midorian";
                switch (ExtraData.StationKindFor(world))
                {
                    case Gof2Data.StationKind.Vossk: return "Vossk";
                    case Gof2Data.StationKind.Nivelian: return "Nivelian";
                    case Gof2Data.StationKind.Midorian: return "Midorian";
                    case Gof2Data.StationKind.Terran: return "Terran";
                }
            }
            if (world == WorldId.Pirate || world == WorldId.Pirate2)
                return "Midorian";
            return WorldMaterials.FactionBuildingKind(world);
        }
        // 2026-12-29 (Jesse, v613): he heard no GoF2 music in
        // v611. Files are present and loud (mean -17 dB); the
        // routing buried them: vehicle tracks won over the
        // space track, planet surfaces never routed to it,
        // and hangar playback was ducked to 0.18. v615:
        // vehicle music wins when selected (Jesse); GoF2
        // plays as world default otherwise, at raised
        // gain (see UpdateMusic target).
        private bool IsGof2Clip(AudioClip clip)
        {
            return clip != null && gof2FactionClips.ContainsValue(clip);
        }
        // 2026-12-15 (Jesse, build #394): the Dune System music
        // playlist — his four Dune (1984) tracks in screenshot
        // order, staged in Resources/Audio/DuneMusic/. The
        // playlist is the Dune worlds' default music (see
        // WorldDefaultMusicClip): duneTrackIndex is the track
        // that plays next / is playing, advanced by UpdateMusic
        // when a track ends naturally, wrapping 4 -> 1. The
        // index is kept while a vehicle track, the menu, or
        // another world interrupts, so returning to Dune world
        // music resumes the same track (from its start — the
        // shared music source restarts on every clip swap).
        // duneTrackStartedAt (realtime) guards the advance: a
        // track only counts as ended once it has had its full
        // length to play, so pause / audio interruption can
        // never skip a track. Loaded lazily in the Dune System
        // only (EnsureDuneClips); duneRetryTimer throttles the
        // missing-clip retry in UpdateMusic like the other
        // world tracks.
        private static readonly string[] DuneTrackPaths =
        {
            "Audio/DuneMusic/Dune01IntroPrincessIrulan",
            "Audio/DuneMusic/Dune02MainTheme",
            "Audio/DuneMusic/Dune03BigBattle",
            "Audio/DuneMusic/Dune04ProphecyTheme",
        };
        private readonly AudioClip[] duneClips = new AudioClip[4];
        private int duneTrackIndex;
        private float duneTrackStartedAt;
        private float duneRetryTimer;
        // 2026-12-28 (Jesse, v600): Stranger Things music,
        // Groundfire only (licensed, never Commercial).
        // Space area of the Stranger System: Main Title
        // looped. Planet: his 12-song Drive playlist in
        // order, advancing like the Dune playlist, wrapping.
        // Supplied by Jesse; credited in CreditsUI.
        private static readonly string[] StrangerTrackPaths =
        {
            "Audio/StrangerMusic/Stranger01MainTitle",
            "Audio/StrangerMusic/Stranger02TheUpsideDown",
            "Audio/StrangerMusic/Stranger03Kids",
            "Audio/StrangerMusic/Stranger04KidsTwo",
            "Audio/StrangerMusic/Stranger05Elegia",
            "Audio/StrangerMusic/Stranger06RunningUpThatHill",
            "Audio/StrangerMusic/Stranger07SeparateWaysRemix",
            "Audio/StrangerMusic/Stranger08ShellKillYou",
            "Audio/StrangerMusic/Stranger09OutsideTheRealm",
            "Audio/StrangerMusic/Stranger10TrapRemix",
            "Audio/StrangerMusic/Stranger11Season2Trailer",
            "Audio/StrangerMusic/Stranger12MyDemogorgon",
        };
        private readonly AudioClip[] strangerClips = new AudioClip[12];
        private int strangerTrackIndex;
        private float strangerTrackStartedAt;
        // 2026-12-17 (Jesse, build #396): the U.S.S.
        // Enterprise NCC-1701 two-track vehicle playlist —
        // his Star Trek: The Original Series tracks in his
        // order (2nd file first, then 1st), staged in
        // Resources/Audio/EnterpriseMusic/. Same advance
        // machinery shape as the Dune playlist:
        // enterpriseTrackIndex is the track playing / next,
        // advanced by UpdateMusic when a track ends
        // naturally, wrapping 2 -> 1;
        // enterpriseTrackStartedAt guards the advance
        // against pause / interruption skips;
        // enterpriseWasEquipped resets the index to track 1
        // each time the player enters the Enterprise.
        private static readonly string[] EnterpriseTrackPaths =
        {
            "Audio/EnterpriseMusic/Enterprise01OriginalSeriesMainTitle",
            "Audio/EnterpriseMusic/Enterprise02MainTitleAndClosingTheme",
        };
        private readonly AudioClip[] enterpriseClips = new AudioClip[2];
        private int enterpriseTrackIndex;
        private float enterpriseTrackStartedAt;
        private bool enterpriseWasEquipped;
        // 2026-12-17 (Jesse, build #396): the Men in Black
        // Flying Car two-track vehicle playlist — his Men
        // in Black tracks in his order (Main Theme, then
        // Closing Theme), staged in
        // Resources/Audio/MenInBlackMusic/. Same advance
        // machinery shape as the Enterprise playlist:
        // mibTrackIndex is the track playing / next,
        // advanced by UpdateMusic when a track ends
        // naturally, wrapping 2 -> 1; mibTrackStartedAt
        // guards the advance against pause / interruption
        // skips; mibWasEquipped resets the index to track 1
        // each time the player enters the car.
        private static readonly string[] MenInBlackTrackPaths =
        {
            "Audio/MenInBlackMusic/MenInBlack01MainTheme",
            "Audio/MenInBlackMusic/MenInBlack02ClosingTheme",
        };
        private readonly AudioClip[] mibClips = new AudioClip[2];
        private int mibTrackIndex;
        private float mibTrackStartedAt;
        private bool mibWasEquipped;
        // 2026-12-17 (Jesse, build #396): the Armageddon
        // Shuttle two-track vehicle playlist — his
        // Armageddon tracks in his order (Theme from
        // Armageddon, then End-of-Movie Music), staged in
        // Resources/Audio/ArmageddonMusic/. Same advance
        // machinery shape as the Enterprise / Men in Black
        // playlists: armageddonTrackIndex is the track
        // playing / next, advanced by UpdateMusic when a
        // track ends naturally, wrapping 2 -> 1;
        // armageddonTrackStartedAt guards the advance
        // against pause / interruption skips;
        // armageddonWasEquipped resets the index to track 1
        // each time the player enters the shuttle.
        private static readonly string[] ArmageddonTrackPaths =
        {
            "Audio/ArmageddonMusic/Armageddon01ThemeFromArmageddon",
            "Audio/ArmageddonMusic/Armageddon02EndOfMovieMusic",
        };
        private readonly AudioClip[] armageddonClips = new AudioClip[2];
        private int armageddonTrackIndex;
        private float armageddonTrackStartedAt;
        private bool armageddonWasEquipped;
        // 2026-12-20 (Jesse, build #445): the X-Wing T-65B
        // one-track vehicle playlist — his Star Wars: A New
        // Hope Main Title, staged in
        // Resources/Audio/StarWarsMusic/. Same machinery
        // shape as the Enterprise playlist with one track:
        // starWarsTrackIndex stays 0, the advance in
        // UpdateMusic loops the track in place,
        // starWarsTrackStartedAt guards the advance against
        // pause / interruption skips, starWarsWasEquipped
        // restarts it each time the player enters the X-Wing.
        private static readonly string[] StarWarsTrackPaths =
        {
            "Audio/StarWarsMusic/StarWars01ANewHopeMainTitle",
        };
        private readonly AudioClip[] starWarsClips = new AudioClip[1];
        private int starWarsTrackIndex;
        private float starWarsTrackStartedAt;
        private bool starWarsWasEquipped;
        // 2026-12-20 (Jesse, build #445): the TIE Fighter
        // one-track vehicle playlist — his Imperial March,
        // staged in Resources/Audio/StarWarsMusic/. Same
        // machinery shape as the X-Wing playlist.
        private static readonly string[] ImperialTrackPaths =
        {
            "Audio/StarWarsMusic/StarWars02ImperialMarch",
        };
        private readonly AudioClip[] imperialClips = new AudioClip[1];
        private int imperialTrackIndex;
        private float imperialTrackStartedAt;
        private bool imperialWasEquipped;
        private AudioClip engineClip;
        // 2026-11-30 (Jesse): the Space Commander docking voice line
        // ("Ground crew is ready. Welcome home!") — played once when
        // the player docks at any hangar/garage (GarageZone), as a
        // one-shot over the ducked music, never looped.
        private AudioClip welcomeHomeClip;
        // Build #392 (Jesse): docking/undocking voice pools,
        // extracted from Jesse's Space Commander: War and Trade
        // screen recording (2026-12-15; boundaries from the
        // on-screen subtitles + dock/undock transitions, one
        // cleanest occurrence per unique line) and staged in
        // Resources/Audio/DockingVoices/. Male = the user/pilot,
        // female = station flight control, matching the video:
        // user docking lines play on arrival immediately before
        // docking, station lines are docking clearance/welcome,
        // user undocking lines play just after lift-off. The
        // video has no female station undocking line, so there
        // is no station-undocking pool. Played on a dedicated
        // source (dockingVoiceSource) so the male->female dock
        // sequence never overlaps itself or an undock line.
        // Build #393: lines queue and always play in full —
        // a new dock/undock waits its turn, never cuts.
        // Random per pool, never the same line twice in a row
        // (lastDockingVoiceIndex). Lazily loaded + cached; a
        // missing clip is skipped, never an exception.
        private static readonly string[] UserDockingVoices =
        {
            "UserDockDestination", // "We've reached our destination."
            "UserDockSafe", // "No enemy activity. We're safe for now."
        };
        private static readonly string[] StationDockingVoices =
        {
            "StationDockWelcomeHome", // "Ground crew is ready. Welcome home!"
            "StationDockRelaxStay", // "Please relax and enjoy the stay!"
            "StationDockFlightControl", // flight-control docking coordinates
            "StationDockNiceAboard", // "Nice to have you aboard..."
            "StationDockCheckSpeed", // "This is flight control, check your speed..."
            "StationDockSecurityScan", // "Security scan confirmed. You're clear..."
            "StationDockInitiating", // "Initiating docking procedure..."
            "StationDockGuidelines", // "Abide the ground crew guidelines..."
        };
        private static readonly string[] UserUndockingVoices =
        {
            "UserUndockSmoothStart", // "That was a smooth start."
            "UserUndockAction", // "Time for some action."
            "UserUndockCaptainLog", // "Captain's log, stardate... oh wait, I wish."
            "UserUndockSystemsChecked", // "Okay, all systems checked..."
        };
        // Build #436 (Jesse): male American AI voice, 60 s after
        // docking — "Your craft has been repaired and refueled,
        // be safe out there." Generated for this build, staged
        // with the docking voices; GarageUI owns the 60 s timer
        // and the still-docked check, this only plays the line
        // (queued on the docking-voice scheduler, event kind 3,
        // so it never overlaps a dock/undock line).
        private AudioClip hangarRepairedClip;
        // Build #490 (Jesse): Carla's GoF2 greeting -- "Hi,
        // Lovey. Are you ready to take me to Thynome?"
        // (MISSION_END_86_0, FMOD_GOF2_DLC2_VOICE_eng.fsb,
        // Supernova) -- played with her portrait every time
        // Keith docks at the Kaamo Club station or anywhere
        // at the Alioth/Kothar stations, in place of the
        // station-control line (build #499; not Thynome).
        private AudioClip carlaHiLoveyClip;
        // Build #500 (Jesse): Carla at Thynome -- a
        // shortened edit of her GoF2 greeting, only
        // "Hi, Lovey." (trimmed from MISSION_END_86_0,
        // FMOD_GOF2_DLC2_VOICE_eng.fsb, Supernova) --
        // played with her portrait when Keith docks at the
        // Thynome SPACE station (not the ground planet
        // town), in place of the station-control line.
        // Kaamo/Alioth/Kothar keep the full line (#490/#499).
        private AudioClip carlaHiLoveyShortClip;
        private AudioSource dockingVoiceSource;
        private AudioSource dockingVoiceSourceB;
        private bool dockingVoiceUseB;
        private double dockingVoiceFreeAt;
        // Build #393 (Jesse): docking/undocking vocals were
        // cutting each other off — a dock sequence still playing
        // was stopped by the undock line (and vice versa), and
        // the long female station line rarely finished. Lines
        // now QUEUE on the dedicated source: every clip plays
        // its full length plus a radio gap before the next
        // starts, in trigger order (male dock -> female station
        // -> male undock -> ...). Nothing cuts a playing or
        // queued line. A repeated trigger of the same event
        // within 2 s (double INTERACT tap in the zone) is a
        // duplicate, not a new dock/undock, and is ignored so
        // the queue cannot fill with copies of one event.
        private const float DockingVoiceGapSeconds = 0.35f;
        private int lastDockingVoiceEvent;
        private float lastDockingVoiceEventTime = -10f;
        private readonly Dictionary<string, AudioClip> dockingVoiceCache =
            new Dictionary<string, AudioClip>();
        private readonly int[] lastDockingVoiceIndex = { -1, -1, -1 };
        // 2026-12-06 (build #175, Jesse): the Void docking voice line
        // — Cornelius Tenner (half-Void, the Void's translator)
        // saying "Boss, a ship is approaching!" from the Void-system
        // story dialogue in Galaxy on Fire 2 (MISSION_VOID_SYSTEM_
        // DLG_7_0, FMOD_GOF2_DLC_VOICE_eng.fsb). Played once, in
        // place of the Space Commander line, when the player docks
        // anywhere in the Void homeworld (planet or space) — same
        // one-shot over the ducked music, never looped. Terran and
        // Vossk keep the Space Commander line.
        private AudioClip voidDockingClip;
        // 2026-12-08 (build #304, Jesse): the periodic Void vocal —
        // the same Void vocal (RADIO_24_0, voidDockingClip) plays
        // every minute while the player is in the Void homeworld,
        // planet or space. A dedicated source (voidCallSource) so a
        // periodic play can be stopped cleanly when the player leaves
        // Void or opens the garage, without touching the shared
        // one-shot source (docking line, fire, chimes). voidCallTimer
        // counts down to the next play; voidCallWasInVoid resets it
        // to the 5 s first delay on entering Void. The interval is
        // 60 s of silence between the end of one play and the start
        // of the next — the timer only runs while nothing is playing,
        // so plays can never stack.
        private AudioSource voidCallSource;
        private float voidCallTimer;
        private bool voidCallWasInVoid;
        private const float VoidCallIntervalSeconds = 60f;
        private const float VoidCallFirstDelaySeconds = 5f;
        private const float VoidCallVolume = 0.9f;
        // 2026-12-04 (build #98, Jesse): the water splashes,
        // REPLACED — two downloaded sounds instead of the one
        // vinish cannonball splash: SplashIn for entering the water
        // (dive entry from ground or fly), SplashOut for coming up
        // out of it (surfacing at the ceiling, beach exit, FLY from
        // a dive). Player only. Lazily loaded by
        // EnsureDownloadedSfx; silent if a file is missing. The old
        // WaterSplash.mp3 + its credit entry are removed (see
        // build98/orig_splash/ for the retired file).
        private AudioClip splashInClip;
        private AudioClip splashOutClip;

        private bool musicPlaying;
        private bool musicPaused;
        private bool switchingMusic; // fading out to swap the track
        // 2026-12-18 (build #402, Jesse): app background /
        // foreground audio resume. Switching to another app
        // and back left music + SFX dead: nothing in the game
        // handled OnApplicationPause / OnApplicationFocus, so
        // the audio Unity suspended on backgrounding was never
        // restored (listener left paused / sources left in a
        // paused-or-stopped state, and gameplay music had no
        // self-heal — only the menu track did). State below
        // drives HandleAppBackgrounded / Foregrounded and the
        // scheduled resume retries in Update.
        private bool appInBackground;
        private AudioClip musicClipBeforeBackground;
        private float musicTimeBeforeBackground = -1f;
        private float audioResumeRetryAt = -1f;
        private int audioResumeRetriesLeft;
        private float audioResumeMusicTimeCheck = -1f;
        // 2026-12-26 (Jesse): audio-after-minimize watchdog.
        // The build #402 pause/focus handlers fixed most
        // returns, but audio still sometimes stayed off
        // after minimizing and coming back. The callbacks
        // alone can lose that race: a delayed focus-loss
        // delivered after the return re-pauses the
        // listener with no further callback to clear it,
        // a foreground callback can be missed entirely,
        // and the Android audio device can come back
        // with a frozen DSP clock (sources report
        // playing, nothing is heard). UpdateAudioWatchdog
        // polls Application.isFocused + the DSP clock on
        // realtime and repairs any of those states.
        private float audioWatchdogNextAt;
        private double audioWatchdogDspAt = -1.0;
        private float audioWatchdogRealAt = -1f;
        private float audioSystemResetCooldownUntil;
        private float musicPausedStuckSince = -1f;
        private float battleTimer;
        private AudioClip fireClip;
        private AudioClip explosionClip;
        private AudioClip chimeClip;
        private AudioClip clickClip;
        private AudioClip thudClip;
        private AudioClip boostClip;
        private AudioClip liftClip;
        private AudioClip landClip;

        // 2026-12-04 (build #98, Jesse): downloaded engine / action
        // sounds — muscle start + driving loop, jet flying loop,
        // brake squeal, boost, stealth, laser + bullet fire, missile
        // launch, jet landing, air/drive stunt, portal wormhole.
        // (The two splash sounds live with the old splash field,
        // below — they replace WaterSplash.) Staged in
        // Resources/Audio/ (see SOUNDS.md in build98/ for author +
        // license + URL per clip); lazily loaded by
        // EnsureDownloadedSfx, same LoadWeaponClip pattern as the
        // weapon SFX above. Null until loaded; every Play* method
        // falls back to the previous (synthesized / game-clip) sound
        // when its staged file is missing.
        private AudioClip muscleStartClip;
        private AudioClip muscleDriveLoopClip;
        private AudioClip jetFlyLoopClip;
        // 2026-12-04 (build #106, Jesse): underwater movement
        // loop + sonar ping (see SOUNDS106.md in build106/).
        private AudioClip diveLoopClip;
        private AudioClip sonarPingClip;
        private AudioClip brakeClip;
        private AudioClip boostDownloadedClip;
        private AudioClip stealthClip;
        private AudioClip laserDownloadedClip;
        private AudioClip bulletDownloadedClip;
        private AudioClip missileDownloadedClip;
        private AudioClip jetLandingClip;
        private AudioClip airStuntClip;
        private AudioClip driveStuntClip;
        private AudioClip portalClip;
        private bool downloadedSfxLoaded;
        // Dedicated looping sources for the three engine loops (like
        // engineSource, but one per mode — the loops never play at
        // the same time). Created in Awake.
        private AudioSource driveLoopSource;
        private AudioSource flyLoopSource;
        // 2026-12-04 (build #106, Jesse): one more looping source,
        // for the underwater movement loop while diving.
        private AudioSource diveLoopSource;
        // 2026-12-08 (build #261 — hangar lounges, Jesse): one
        // looping source for the lounge ambience
        // (Station_Atmo_Lounge_1, GoF2), played at low volume
        // while the LOUNGE tab is open. Created in Awake.
        private AudioSource loungeAmbienceSource;
        private AudioClip loungeAmbienceClip;
        // 2026-12-08 (build #261): per-clip cache for the staged
        // lounge voice lines (Resources/Audio/Lounge/<FSB sample
        // name>.mp3), so a tap does not Resources.Load every time.
        private Dictionary<string, AudioClip> loungeVoiceCache = new Dictionary<string, AudioClip>();
        // Build #98 polled edge state (same shape as prevFlying /
        // prevBoosting): prevBrake = BRAKE held last frame;
        // prevDrivingMoving = speed > 0.5 last frame (muscle-start
        // trigger); lastMuscleStartTime = last crank, for the
        // stop-and-go cooldown; downloadedLoopActive = either engine
        // loop is sounding, which silences the synth engine hum.
        private bool prevBrake;
        private bool prevDrivingMoving;
        private float lastMuscleStartTime = -100f;
        // 2026-12-04 (build #106, Jesse): sonar ping timer — the
        // ping repeats every SonarPingIntervalSeconds while the
        // player is diving; lastSonarPingTime is the last ping, for
        // the interval check in UpdateSonarPing.
        private float lastSonarPingTime = -100f;
        private const float SonarPingIntervalSeconds = 5f;
        private bool downloadedLoopActive;

        // 2026-11-30 (Jesse): real firing/collision SFX from the
        // three source games, staged in Resources/Audio/ and lazily
        // loaded by EnsureWeaponSfx. GoF2 clips are decoded from the
        // FHD OBB's FMOD_GOF2_SFX_SPACE.fsb (FSB5 IMA-ADPCM); SC clips
        // are Unity AudioClips from base.apk; the Deep clip is the
        // J2ME JAR's data/sound/harpoon.amr. All peak-normalized to
        // -1 dBFS at stage time so the PlayOneShot volumes below stay
        // consistent with the existing balance. Null until loaded;
        // every Play* method falls back to the synthesized clip when
        // its staged file is missing.
        private AudioClip gof2LaserClip;
        // 2026-12-29 (Jesse): GoF2's own enemy-fire clip
        // (Laser_Enemy_V04b from FMOD_GOF2_SFX_SPACE.fsb) +
        // its incoming-shield hit (Incoming_Fire_Shield_v01).
        private AudioClip gof2EnemyLaserClip;
        private AudioClip gof2IncomingShieldClip;
        private AudioClip gof2BlasterClip;
        private AudioClip gof2CannonClip;
        private AudioClip gof2MassDriverClip;
        private AudioClip gof2SunfireClip;
        private AudioClip gof2MissileClip;
        private AudioClip gof2MissileEmpClip;
        private AudioClip gof2RocketAmrClip;
        private AudioClip gof2TurretHammerheadClip;
        private AudioClip gof2TurretLksaarClip;
        private AudioClip gof2TurretHeavyClip;
        private AudioClip gof2CollisionClip;
        private AudioClip scLaserClip;
        private AudioClip scIonClip;
        private AudioClip scPlasmaClip;
        private AudioClip scRocketClip;
        private AudioClip deepHarpoonClip;
        private bool weaponSfxLoaded;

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
            // 2026-12-04 (build #98): one looping source per engine
            // loop — driving (muscle V8) and flying (jet). Never
            // both at once (see UpdateDriveFlyLoops).
            driveLoopSource = gameObject.AddComponent<AudioSource>();
            driveLoopSource.loop = true;
            driveLoopSource.playOnAwake = false;
            driveLoopSource.volume = 0f;
            flyLoopSource = gameObject.AddComponent<AudioSource>();
            flyLoopSource.loop = true;
            flyLoopSource.playOnAwake = false;
            flyLoopSource.volume = 0f;
            // 2026-12-04 (build #106): one looping source for the
            // underwater movement loop while diving.
            diveLoopSource = gameObject.AddComponent<AudioSource>();
            diveLoopSource.loop = true;
            diveLoopSource.playOnAwake = false;
            diveLoopSource.volume = 0f;
            // 2026-12-08 (build #261 — hangar lounges): one looping
            // source for the lounge ambience, same pattern as the
            // engine loops. Never plays on the main menu (the lounge
            // is only reachable from a garage; PlayLoungeAmbience
            // also guards on MenuShowing).
            loungeAmbienceSource = gameObject.AddComponent<AudioSource>();
            loungeAmbienceSource.loop = true;
            loungeAmbienceSource.playOnAwake = false;
            loungeAmbienceSource.volume = 0f;
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
            // Build #392: dedicated docking/undocking voice source
            // (see the pool fields above) — sequenced lines, cut
            // cleanly by the next dock/undock.
            dockingVoiceSource = MakeDockingVoiceSource();
            dockingVoiceSourceB = MakeDockingVoiceSource();
            // 2026-12-08 (build #304, Jesse): one dedicated source
            // for the periodic Void vocal — separate from sfxSource
            // so a periodic play can be stopped cleanly when the
            // player leaves Void or opens the garage, without
            // touching one-shots (docking line, fire, chimes).
            voidCallSource = gameObject.AddComponent<AudioSource>();
            voidCallSource.loop = false;
            voidCallSource.playOnAwake = false;
            // 2026-12-13 (build #383): one looping source for
            // the Ecto-1 siren, same pattern as the engine
            // loops. Never plays on the main menu
            // (UpdateEcto1Siren guards on menuShowing).
            ecto1SirenSource = gameObject.AddComponent<AudioSource>();
            ecto1SirenSource.loop = true;
            ecto1SirenSource.playOnAwake = false;
            ecto1SirenSource.volume = 0f;
            // v660 (Jesse): Black Hole alien-signal loop,
            // same pattern as the siren above.
            alienSignalSource = gameObject.AddComponent<AudioSource>();
            alienSignalSource.loop = true;
            alienSignalSource.playOnAwake = false;
            alienSignalSource.volume = 0f;
            // 2026-12-01 (Jesse): Options menu — restore the user's
            // volume / mute choices (defaults: full volume, unmuted).
            musicVolumeUser = PlayerPrefs.GetFloat(MusicVolumeKey, 1f);
            sfxVolumeUser = PlayerPrefs.GetFloat(SfxVolumeKey, 1f);
            musicMuted = PlayerPrefs.GetInt(MusicMuteKey, 0) == 1;
            sfxMuted = PlayerPrefs.GetInt(SfxMuteKey, 0) == 1;
            // 2026-12-06 (Jesse, build #177): music source choice —
            // default 0 = vehicle music (today's behaviour).
            musicSourceGameDefault = PlayerPrefs.GetInt(MusicSourceKey, 0) == 1;
            enemyFireEnabled = PlayerPrefs.GetInt(EnemyFireEnabledKey, 1) == 1;
            // 2026-12-18 (Jesse, build #402): Page 2 category
            // volumes — absent keys default to 1 (full), so an
            // existing save hears exactly what it heard before.
            for (int i = 0; i < soundCategoryVolumes.Length; i++)
            {
                soundCategoryVolumes[i] = Mathf.Clamp01(
                    PlayerPrefs.GetFloat(SoundVolumeKeyPrefix
                        + (SoundCategory)i, 1f));
            }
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
            // 2026-12-01 (Jesse): Stop first — assigning .clip to a
            // playing source stops it, and the old isPlaying check
            // after the swap could skip Play() and leave the game
            // silent (menu -> gameplay and back). Stop + Play is
            // deterministic in every direction.
            manager.musicSource.Stop();
            manager.musicSource.clip = clip;
            // Build #394: a Dune playlist track plays once and
            // UpdateMusic advances to the next track; every
            // other music clip loops as before.
            manager.musicSource.loop = !manager.IsPlaylistClip(clip);
            manager.duneTrackStartedAt = Time.realtimeSinceStartup;
            manager.enterpriseTrackStartedAt = Time.realtimeSinceStartup;
            manager.mibTrackStartedAt = Time.realtimeSinceStartup;
            manager.armageddonTrackStartedAt = Time.realtimeSinceStartup;
            manager.starWarsTrackStartedAt = Time.realtimeSinceStartup;
            manager.imperialTrackStartedAt = Time.realtimeSinceStartup;
            manager.musicSource.Play();
            manager.musicPlaying = true;
            manager.musicPaused = false;
            manager.switchingMusic = false;
        }

        /// <summary>Start the main-menu music (called on entering
        /// the main menu). Jesse's "Ground Fire" menu track, looped,
        /// at cruise volume. Mirrors StartMusic; Hide calls
        /// StartMusic, and UpdateMusic's switch logic crossfades to
        /// the gameplay track from here.</summary>
        public static void StartMenuMusic()
        {
            AudioManager manager = Instance;
            manager.EnsureMusicClips();
            if (manager.menuClip == null)
            {
                return;
            }
            // 2026-12-01 (Jesse): Stop first — same clip-swap trap
            // as StartMusic (see there): assigning .clip to a playing
            // source stops it, so Play() must be unconditional or a
            // return to the menu from gameplay can sit silent.
            manager.musicSource.Stop();
            manager.musicSource.clip = manager.menuClip;
            manager.musicSource.loop = true;
            manager.musicSource.volume = MusicVolumeCruise * manager.MusicFactor();
            manager.musicSource.Play();
            manager.musicPlaying = true;
            manager.musicPaused = false;
            manager.switchingMusic = false;
        }

        /// <summary>Stop the music entirely. The main menu no
        /// longer calls this (2026-12-01: it plays its own track via
        /// StartMenuMusic); kept for any other caller that needs a
        /// hard stop. No-op if the manager was never created.</summary>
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

        /// <summary>Story narration (build #419, Jesse):
        /// duck menu music very low under the voice, not
        /// off; false restores the normal menu level. The
        /// track keeps playing throughout.</summary>
        public static void SetNarrationMusicDuck(bool duck)
        {
            if (instance != null)
            {
                instance.narrationMusicDuck = duck;
            }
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

        // ---------- app background / foreground (build #402) ----------

        /// <summary>2026-12-18 (Jesse): leaving the game open,
        /// switching windows/apps and coming back killed the
        /// music and sound. Android suspends Unity's audio on
        /// backgrounding; with no pause/focus handler anywhere
        /// in the game, nothing restored it on return. Both
        /// callbacks funnel into the two handlers below (focus
        /// covers split-screen / notification-shade trips that
        /// never fully pause; pause covers full backgrounding).
        /// The handlers are idempotent — whichever fires second
        /// is a no-op.</summary>
        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                HandleAppBackgrounded();
            }
            else
            {
                HandleAppForegrounded();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus)
            {
                HandleAppForegrounded();
            }
            else
            {
                HandleAppBackgrounded();
            }
        }

        private void HandleAppBackgrounded()
        {
            if (appInBackground)
            {
                return;
            }
            appInBackground = true;
            audioResumeRetryAt = -1f;
            audioResumeRetriesLeft = 0;
            // Remember where the music was so the foreground
            // handler can put it back if the source comes back
            // stopped or reset. A pause-menu pause keeps its
            // own state (musicPaused) and is not captured here.
            musicClipBeforeBackground = null;
            musicTimeBeforeBackground = -1f;
            if (musicPlaying && !musicPaused && musicSource != null
                && musicSource.clip != null && musicSource.isPlaying)
            {
                musicClipBeforeBackground = musicSource.clip;
                musicTimeBeforeBackground = musicSource.time;
            }
            // Pause the listener ourselves so the state is
            // known and ours to restore — the foreground
            // handler clears exactly this. Docking voices
            // (ignoreListenerPause) are scheduled lines; they
            // are left to the DSP timeline as before.
            AudioListener.pause = true;
        }

        private void HandleAppForegrounded()
        {
            if (!appInBackground)
            {
                return;
            }
            appInBackground = false;
            ResumeAudioAfterForeground();
            // The audio device can take a moment to come back
            // on Android, and a source can report isPlaying
            // while its clock is frozen. Retry a few times on
            // realtime (Update polls audioResumeRetryAt) so a
            // slow device still recovers without the player
            // touching anything.
            // 2026-12-26 (Jesse): 3 retries covered ~2.6 s;
            // a slow audio-device restart can take longer,
            // so keep retrying for ~5.6 s.
            audioResumeRetriesLeft = 8;
            audioResumeRetryAt = Time.realtimeSinceStartup + 0.35f;
            audioResumeMusicTimeCheck = musicSource != null
                ? musicSource.time : -1f;
            audioWatchdogDspAt = -1.0;
            audioWatchdogRealAt = -1f;
        }

        /// <summary>Restore everything backgrounding suspended:
        /// the listener, the music (same track, same position
        /// where the source lost it), and every loop source.
        /// Volumes are untouched — Update re-applies master /
        /// mute / Page 2 category factors every frame, and the
        /// menu no-gameplay-SFX rule is untouched (this only
        /// un-pauses sources the game itself had playing; the
        /// per-frame loop drivers re-pause anything that
        /// should be silent, at volume 0, next frame). A
        /// pause-menu music pause (musicPaused) is respected:
        /// backgrounding from the pause menu returns to the
        /// pause menu still paused.</summary>
        private void ResumeAudioAfterForeground()
        {
            AudioListener.pause = false;
            AudioListener.volume = 1f;
            if (musicPlaying && !musicPaused && musicSource != null
                && musicSource.clip != null && !switchingMusic)
            {
                if (!musicSource.isPlaying)
                {
                    musicSource.UnPause();
                }
                if (!musicSource.isPlaying)
                {
                    musicSource.Play();
                    // Put the track back where it was when the
                    // app left the foreground, if this is still
                    // that track and the position is sane.
                    if (musicClipBeforeBackground != null
                        && musicSource.clip == musicClipBeforeBackground
                        && musicTimeBeforeBackground > 0f
                        && musicTimeBeforeBackground
                            < musicSource.clip.length - 0.25f)
                    {
                        musicSource.time = musicTimeBeforeBackground;
                    }
                }
            }
            // Loops + one-shot sources: UnPause is a no-op on a
            // source that was never paused, and the inactive
            // loops sit at volume 0 under their per-frame
            // drivers, so this cannot blare a parked loop. The
            // drivers (UpdateEngine / UpdateLoopSource) also
            // Play() a wanted loop that is not playing.
            UnPauseSource(engineSource);
            UnPauseSource(driveLoopSource);
            UnPauseSource(flyLoopSource);
            UnPauseSource(diveLoopSource);
            UnPauseSource(ecto1SirenSource);
            UnPauseSource(loungeAmbienceSource);
            UnPauseSource(sfxSource);
            UnPauseSource(voidCallSource);
            UnPauseSource(dockingVoiceSource);
            UnPauseSource(dockingVoiceSourceB);
        }

        private static void UnPauseSource(AudioSource source)
        {
            if (source != null && source.clip != null)
            {
                source.UnPause();
            }
        }

        /// <summary>Polled from Update: the scheduled
        /// foreground retries. Each retry re-runs the resume;
        /// if the music claims to be playing but its clock has
        /// not moved since the last check (zombie source after
        /// an audio-device restart), restart it at the
        /// captured position. Stops after the retry budget —
        /// the UpdateMusic self-heal below remains as the
        /// permanent backstop.</summary>
        private void UpdateAudioResumeRetries()
        {
            if (audioResumeRetriesLeft <= 0 || audioResumeRetryAt < 0f
                || Time.realtimeSinceStartup < audioResumeRetryAt)
            {
                return;
            }
            audioResumeRetriesLeft--;
            audioResumeRetryAt = Time.realtimeSinceStartup + 0.75f;
            bool musicClockFrozen = musicPlaying && !musicPaused
                && musicSource != null && musicSource.clip != null
                && musicSource.isPlaying
                && audioResumeMusicTimeCheck >= 0f
                && Mathf.Abs(musicSource.time
                    - audioResumeMusicTimeCheck) < 0.01f
                && musicSource.time < musicSource.clip.length - 0.5f;
            if (musicClockFrozen)
            {
                float restoreAt = musicTimeBeforeBackground > 0f
                    && musicSource.clip == musicClipBeforeBackground
                    ? musicTimeBeforeBackground : musicSource.time;
                musicSource.Stop();
                musicSource.Play();
                if (restoreAt > 0f
                    && restoreAt < musicSource.clip.length - 0.25f)
                {
                    musicSource.time = restoreAt;
                }
            }
            ResumeAudioAfterForeground();
            audioResumeMusicTimeCheck = musicSource != null
                ? musicSource.time : -1f;
            if (audioResumeRetriesLeft <= 0)
            {
                audioResumeRetryAt = -1f;
            }
        }

        /// <summary>2026-12-26 (Jesse): polled from Update on
        /// realtime, whatever the game state. The pause/focus
        /// callbacks are the fast path; this is the backstop
        /// for the returns they miss:
        ///   * Application.isFocused is the truth — if the app
        ///     is focused but we still think it is backgrounded
        ///     (missed foreground callback, or a delayed
        ///     focus-loss delivered after the return), run the
        ///     foreground handler now.
        ///   * The listener pause is only ever set by
        ///     HandleAppBackgrounded, so a paused listener
        ///     while focused is always wrong: clear it and
        ///     resume.
        ///   * If the DSP clock barely advances while focused
        ///     (audio device came back dead after the switch),
        ///     reset the audio system with its current
        ///     configuration and resume everything. Throttled
        ///     so a genuinely silent-but-healthy state (muted,
        ///     pause menu) can never loop resets — the DSP
        ///     clock runs in those states, so they never
        ///     trigger this.
        ///   * A pause-menu music pause with neither the pause
        ///     menu nor photo mode open for over 2 s is stuck
        ///     (its ResumeMusic was lost across the switch):
        ///     resume it.
        /// User mute/volume settings are never touched —
        /// ResumeAudioAfterForeground only un-pauses, and
        /// Update re-applies the volume factors every frame.
        /// </summary>
        private void UpdateAudioWatchdog()
        {
            float now = Time.realtimeSinceStartup;
            if (now < audioWatchdogNextAt)
            {
                return;
            }
            audioWatchdogNextAt = now + 0.5f;
            if (!Application.isFocused)
            {
                // Split-screen / shade / another app on top:
                // not ours to repair, and the DSP sample must
                // not span the unfocused gap.
                audioWatchdogDspAt = -1.0;
                audioWatchdogRealAt = -1f;
                musicPausedStuckSince = -1f;
                return;
            }
            if (appInBackground)
            {
                HandleAppForegrounded();
            }
            if (AudioListener.pause)
            {
                ResumeAudioAfterForeground();
            }
            if (AudioListener.volume < 0.999f)
            {
                AudioListener.volume = 1f;
            }
            // Frozen DSP clock = dead audio device.
            double dspNow = AudioSettings.dspTime;
            if (audioWatchdogRealAt < 0f)
            {
                audioWatchdogDspAt = dspNow;
                audioWatchdogRealAt = now;
            }
            else if (now - audioWatchdogRealAt >= 1f)
            {
                float realDelta = now - audioWatchdogRealAt;
                double dspDelta = dspNow - audioWatchdogDspAt;
                audioWatchdogDspAt = dspNow;
                audioWatchdogRealAt = now;
                if (dspDelta < realDelta * 0.25f
                    && now >= audioSystemResetCooldownUntil)
                {
                    audioSystemResetCooldownUntil = now + 15f;
                    AudioSettings.Reset(
                        AudioSettings.GetConfiguration());
                    ResumeAudioAfterForeground();
                    audioResumeRetriesLeft = 8;
                    audioResumeRetryAt = now + 0.35f;
                    audioResumeMusicTimeCheck = musicSource != null
                        ? musicSource.time : -1f;
                    audioWatchdogDspAt = -1.0;
                    audioWatchdogRealAt = -1f;
                }
            }
            // Stuck pause-menu music pause.
            bool pauseUiOpen = (PauseMenu.IsCreated
                    && PauseMenu.Instance.IsOpen)
                || PhotoMode.IsPhotoModeActive;
            if (musicPlaying && musicPaused && !pauseUiOpen)
            {
                if (musicPausedStuckSince < 0f)
                {
                    musicPausedStuckSince = now;
                }
                else if (now - musicPausedStuckSince > 2f)
                {
                    musicPausedStuckSince = -1f;
                    ResumeMusic();
                }
            }
            else
            {
                musicPausedStuckSince = -1f;
            }
        }

        /// <summary>2026-12-01 (Jesse): the main menu is silent
        /// for gameplay SFX — no turret / weapon / explosion /
        /// collision / splash / docking sound may ever play while
        /// it is showing. The world's fire systems are gated at
        /// their own call sites too; this is the backstop so no
        /// path — present or future — can leak a gameplay sound
        /// onto the menu. Menu UI clicks (PlayClick) are NOT
        /// gated: they are the menu's own sound.</summary>
        private static bool MenuShowing()
        {
            return MainMenuUI.IsCreated && MainMenuUI.Instance.IsShowing;
        }

        // ---------- public SFX (one-shots) ----------

        /// <summary>Called when the player fires — also holds the battle
        /// music at full volume for a few seconds.</summary>
        public static void NotifyPlayerFired()
        {
            Instance.battleTimer = BattleHoldSeconds;
        }

        /// <summary>Generic gun-fire one-shot (kept for callers
        /// that have no WeaponDef — plays the real GoF2 blaster clip
        /// when staged, else the synthesized fire clip).</summary>
        public static void PlayFire(float volume)
        {
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            manager.EnsureWeaponSfx();
            // Build #416 (Jesse): default primary fire is the
            // GoF2 laser clip — more laser than the blaster.
            AudioClip clip = manager.gof2LaserClip != null
                ? manager.gof2LaserClip : manager.gof2BlasterClip;
            if (clip == null)
            {
                manager.EnsureSfx();
                clip = manager.fireClip;
            }
            if (clip != null)
            {
                manager.PlaySfx(SoundCategory.PrimaryFire, clip, Mathf.Clamp01(volume));
            }
        }

        /// <summary>2026-11-30 (Jesse): primary-weapon fire with
        /// the real clip for the fitted weapon's class (see
        /// PrimaryFireClip). def == null is the stock gun (no primary
        /// fitted, or an NPC) — the generic GoF2 blaster clip.
        /// The caller still owns NotifyPlayerFired for the battle
        /// music hold.</summary>
        public static void PlayPrimaryFire(WeaponDef def, float volume,
            bool autoFire = false, bool enemyFire = false)
        {
            if (enemyFire && !EnemyFireEnabled)
            {
                return;
            }
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            manager.EnsureWeaponSfx();
            manager.EnsureDownloadedSfx();
            AudioClip clip = enemyFire && manager.gof2EnemyLaserClip != null
                ? manager.gof2EnemyLaserClip
                : manager.PrimaryFireClip(def);
            if (clip == null)
            {
                manager.EnsureSfx();
                clip = manager.fireClip;
            }
            if (clip != null)
            {
                manager.PlayWeaponSfx((enemyFire ? SoundCategory.EnemyFire : autoFire ? SoundCategory.AutoFire : SoundCategory.PrimaryFire), clip, Mathf.Clamp01(volume), def);
            }
        }

        private float lastEnemyFireTime = -1f;
        private float lastIncomingHitTime = -1f;

        /// <summary>Build #416 (Jesse 2026-12-19: "I'm not
        /// hearing any enemy fire sounds"): one enemy shot.
        /// The NpcAI / RaiderAI / Void Boss firing paths drew
        /// tracer + flash with no audio at all — this is their
        /// sound: the actual GoF2 bank laser clip (GoF1 ships
        /// the SC laser the GoF1 primaries already map to,
        /// Deep/submarine the Deep harpoon, GoF3 the GoF2 laser
        /// — no GoF3 audio is extracted on disk, flag), on the
        /// ENEMY FIRE category slider, distance-attenuated
        /// from the camera (0.6 full within 80 m, silent past
        /// 700 m) and rate-limited so a burst or a squad does
        /// not stack into a wall of clips. Never on the menu.</summary>
        public static void PlayEnemyFire(VehicleId vehicle,
            Vector3 muzzlePos)
        {
            if (!EnemyFireEnabled)
            {
                return;
            }
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            if (Time.time - manager.lastEnemyFireTime < 0.04f)
            {
                return;
            }
            Camera cam = Camera.main;
            float volume = 0.6f;
            if (cam != null)
            {
                float dist = Vector3.Distance(
                    muzzlePos, cam.transform.position);
                if (dist >= 700f)
                {
                    return;
                }
                if (dist > 80f)
                {
                    volume = 0.6f * (1f - (dist - 80f) / 620f);
                }
            }
            manager.lastEnemyFireTime = Time.time;
            manager.EnsureWeaponSfx();
            // 2026-12-29 (Jesse): ALL enemy fire is GoF2's
            // Laser_Enemy clip, every faction/environment —
            // distinct from the player's own laser, exactly
            // as GoF2 separates enemy shots. Fallbacks keep
            // the old clips if the staged file is missing.
            AudioClip clip = manager.gof2EnemyLaserClip != null
                ? manager.gof2EnemyLaserClip
                : manager.gof2LaserClip != null
                    ? manager.gof2LaserClip : manager.gof2BlasterClip;
            if (clip == null)
            {
                manager.EnsureSfx();
                clip = manager.fireClip;
            }
            if (clip != null)
            {
                manager.PlaySfx(SoundCategory.EnemyFire, clip, volume);
            }
        }

        /// <summary>2026-11-30 (Jesse): secondary launch with the
        /// real clip for the fitted missile/rocket (see
        /// MissileLaunchClip). def == null is the stock Edo — the
        /// generic GoF2 missile launch. Volume 0.5, the level the
        /// old generic fire call used for launches.</summary>
        public static void PlayMissileLaunch(WeaponDef def)
        {
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            manager.EnsureWeaponSfx();
            // 2026-12-05 (Jesse, build #127): the launch sound
            // matches the fitted secondary as in GoF2 — AMR / EMP /
            // GoF1 / generic per MissileLaunchClip below. The
            // downloaded TOW launch (build #98) used to replace all
            // of them with one generic sound; that override is
            // removed — the staged file stays on disk, unused.
            // VehicleMissileSystem is player-only (VehicleBuilder),
            // so this is the player's MISSILE button by construction.
            AudioClip clip = manager.MissileLaunchClip(def);
            if (clip == null)
            {
                manager.EnsureSfx();
                clip = manager.fireClip;
            }
            if (clip != null)
            {
                manager.PlayWeaponSfx(SoundCategory.SecondaryFire, clip, 0.5f, def);
            }
        }

        /// <summary>2026-11-30 (Jesse): turret fire with the real
        /// clip for the fitted turret (see TurretFireClip). def ==
        /// null falls back to the Hammerhead clip — every turret in
        /// the catalogue is GoF2, so the fallback is a real GoF2
        /// turret sound, not the synth.</summary>
        public static void PlayTurretFire(WeaponDef def, float volume,
            bool autoFire = false)
        {
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            manager.EnsureWeaponSfx();
            AudioClip clip = manager.TurretFireClip(def);
            if (clip == null)
            {
                manager.EnsureSfx();
                clip = manager.fireClip;
            }
            if (clip != null)
            {
                manager.PlayWeaponSfx((autoFire ? SoundCategory.AutoFire : SoundCategory.TurretFire), clip, Mathf.Clamp01(volume), def);
            }
        }

        /// <summary>2026-11-30 (Jesse): collision — the real GoF2
        /// hull-impact clip (Incoming_Fire_Hull_v01) instead of the
        /// synthesized thud. GoF2 has no dedicated collision event
        /// in its FMOD event file; the hull-hit clip is the closest
        /// impact-on-your-ship sound in the bank. Rate-limited as
        /// before, so a scrape cannot spam it; falls back to the
        /// synthesized thud if the staged file is missing.</summary>
        public static void PlayThud()
        {
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            if (Time.time - manager.lastThudTime < ThudMinInterval)
            {
                return;
            }
            manager.lastThudTime = Time.time;
            manager.EnsureWeaponSfx();
            AudioClip clip = manager.gof2CollisionClip;
            if (clip == null)
            {
                manager.EnsureSfx();
                clip = manager.thudClip;
            }
            if (clip != null)
            {
                manager.PlaySfx(SoundCategory.Impacts, clip, 0.8f);
            }
        }

        /// <summary>Lazily loads the staged weapon/collision clips
        /// from Resources/Audio/ on first use (same pattern as
        /// PlayWelcomeHome). A missing file logs one warning and
        /// leaves that clip null — the Play* methods above fall back
        /// to the synthesized clips, so the game never goes silent
        /// over a missing file.</summary>
        private void EnsureWeaponSfx()
        {
            if (weaponSfxLoaded)
            {
                return;
            }
            weaponSfxLoaded = true;
            gof2LaserClip = LoadWeaponClip("Gof2Laser");
            gof2EnemyLaserClip = LoadWeaponClip("Gof2EnemyLaser");
            gof2IncomingShieldClip = LoadWeaponClip("Gof2IncomingShield");
            gof2BlasterClip = LoadWeaponClip("Gof2Blaster");
            gof2CannonClip = LoadWeaponClip("Gof2Cannon");
            gof2MassDriverClip = LoadWeaponClip("Gof2MassDriver");
            gof2SunfireClip = LoadWeaponClip("Gof2Sunfire");
            gof2MissileClip = LoadWeaponClip("Gof2MissileLaunch");
            gof2MissileEmpClip = LoadWeaponClip("Gof2MissileLaunchEMP");
            gof2RocketAmrClip = LoadWeaponClip("Gof2RocketLaunchAMR");
            gof2TurretHammerheadClip = LoadWeaponClip("Gof2TurretHammerhead");
            gof2TurretLksaarClip = LoadWeaponClip("Gof2TurretLksaar");
            gof2TurretHeavyClip = LoadWeaponClip("Gof2TurretHeavy");
            gof2CollisionClip = LoadWeaponClip("Gof2Collision");
            scLaserClip = LoadWeaponClip("ScLaser");
            scIonClip = LoadWeaponClip("ScIon");
            scPlasmaClip = LoadWeaponClip("ScPlasma");
            scRocketClip = LoadWeaponClip("ScRocketLaunch");
            deepHarpoonClip = LoadWeaponClip("DeepHarpoon");
        }

        /// <summary>2026-12-04 (build #98, Jesse): the downloaded
        /// engine / action sounds, staged in Resources/Audio/ (see
        /// SOUNDS.md in build98/ for author + license + URL per
        /// clip). Same lazy LoadWeaponClip pattern as the weapon
        /// SFX: a missing file leaves its clip null and the Play*
        /// methods fall back to the previous sound, so the game
        /// never goes silent over a missing file.</summary>
        private void EnsureDownloadedSfx()
        {
            if (downloadedSfxLoaded)
            {
                return;
            }
            downloadedSfxLoaded = true;
            muscleStartClip = LoadWeaponClip("MuscleStart");
            muscleDriveLoopClip = LoadWeaponClip("MuscleDriveLoop");
            jetFlyLoopClip = LoadWeaponClip("JetFlyLoop");
            // 2026-12-04 (build #106, Jesse): underwater movement
            // loop + sonar ping.
            diveLoopClip = LoadWeaponClip("SubDiveLoop");
            sonarPingClip = LoadWeaponClip("SonarPing");
            brakeClip = LoadWeaponClip("BrakeSqueal");
            boostDownloadedClip = LoadWeaponClip("BoostWhoosh");
            stealthClip = LoadWeaponClip("StealthShimmer");
            laserDownloadedClip = LoadWeaponClip("LaserFire");
            bulletDownloadedClip = LoadWeaponClip("BulletFire");
            missileDownloadedClip = LoadWeaponClip("MissileLaunch");
            jetLandingClip = LoadWeaponClip("JetLanding");
            airStuntClip = LoadWeaponClip("AirStuntWhoosh");
            driveStuntClip = LoadWeaponClip("DriveStuntSkid");
            portalClip = LoadWeaponClip("PortalWormhole");
            splashInClip = LoadWeaponClip("SplashIn");
            splashOutClip = LoadWeaponClip("SplashOut");
            // 2026-12-13 (build #383): Ecto-1 siren loop.
            ecto1SirenClip = LoadWeaponClip("Ecto1Siren");
        }

        private static AudioClip LoadWeaponClip(string resourceName)
        {
            AudioClip clip = Resources.Load<AudioClip>("Audio/" + resourceName);
            if (clip == null)
            {
                Debug.LogWarning("[AudioManager] " + resourceName + " not found — falling back to the synthesized sound.");
            }
            return clip;
        }

        // 2026-12-29 (Jesse): EVERY user-fired GoF2 weapon has
        // its OWN original GoF2 sound — the exact FMOD bank
        // sample named for that weapon (FMOD_GOF2_SFX_SPACE /
        // DLC / DLC2 banks), staged as Resources/Audio/Gof2W_<key>.
        // Weapons GoF2 itself shares a sample for (Ion Lambda /
        // cluster missiles / PE collectors) share that sample.
        private static readonly Dictionary<string, string>
            OriginalWeaponClipKeys = new Dictionary<string, string>
        {
            { "Nirai Impulse EX 1", "NiraiEX1" },
            { "Nirai Impulse EX 2", "NiraiEX2" },
            { "Nirai Charged Pulse", "NiraiCharged" },
            { "V'skorr", "Vskorr" },
            { "Sh'koom", "Shkoom" },
            { "Berger Focus I", "BergerFocus1" },
            { "Berger Focus II A1", "BergerFocus2" },
            { "Berger Retribution", "BergerRetribution" },
            { "Berger Converge IV", "BergerConverge" },
            { "M6 A1 \"Wolf\"", "M6Wolf" },
            { "M6 A2 \"Cougar\"", "M6Cougar" },
            { "M6 A3 \"Wolverine\"", "M6Wolverine" },
            { "M6 A4 \"Raccoon\"", "M6Raccoon" },
            { "N'saan", "Nsaan" },
            { "K'booskk", "Kbooskk" },
            { "Sh'gaal", "Shgaal" },
            { "H'nookk", "Hnookk" },
            { "Luna EMP Mk I", "LunaEMP" },
            { "Sol EMP Mk II", "SolEMP" },
            { "Dia EMP Mk III", "DiaEMP" },
            { "Gram Blaster", "Gram" },
            { "Ridil Blaster", "Ridil" },
            { "Tyrfing Blaster", "Tyrfing" },
            { "Mimung Blaster", "Mimung" },
            { "Micro Gun MK I", "MicroGunMK1" },
            { "Micro Gun MKII", "MicroGunMK2" },
            { "64MJ Railgun", "Railgun64" },
            { "128MJ Railgun", "Railgun128" },
            { "Scram Cannon", "Scram" },
            { "Mass Driver MD 10", "MassDriverMD10" },
            { "Mass Driver MD 12", "MassDriverMD12" },
            { "Thermic o5", "Thermic" },
            { "ReHeat o10", "ReHeat" },
            { "MaxHeat o20", "MaxHeat" },
            { "Nirai .50AS", "Nirai50AS" },
            { "Berger FlaK 9-9", "BergerFlak" },
            { "Icarus Heavy AS", "Icarus" },
            { "Disruptor Laser", "Disruptor" },
            { "SunFire o50", "SunFire" },
            { "Dark Matter Laser", "DarkMatter" },
            { "G'liissk", "Gliissk" },
            { "Jet Rocket", "JetRocket" },
            { "Amour Rocket", "Amour" },
            { "EMP Rocket Mk I", "EMPRocketMK1" },
            { "EMP Rocket Mk II", "EMPRocketMK2" },
            { "Edo", "Edo" },
            { "Intelli Jet", "IntelliJet" },
            { "S'koonn", "Skoonn" },
            { "Mamba EMP", "Mamba" },
            { "Dephase EMP", "Dephase" },
            { "EMP GL I", "EMPGL1" },
            { "EMP GL II", "EMPGL2" },
            { "EMP GL DX", "EMPGLDX" },
            { "AMR Tormentor", "AMRTormentor" },
            { "AMR Oppressor", "AMROppressor" },
            { "AMR Extinctor", "AMRExtinctor" },
            { "AMR Saber", "AMRSaber" },
            { "Neétha EMP", "Neetha" },
            { "Ksann'k", "Ksannk" },
            { "Liberator", "Liberator" },
            { "Ion Lambda Mk1", "IonLambda" },
            { "Ion Lambda Mk2", "IonLambda" },
            { "Berger SG-100", "BergerSG100" },
            { "Berger SG-400", "BergerSG400" },
            { "T'Suum", "TSuum" },
            { "Shesha", "ClusterLaunch" },
            { "Garuda-IV", "ClusterLaunch" },
            { "Patala", "ClusterLaunch" },
            { "Shock Blast", "ShockBlast" },
            { "Fireworks", "Fireworks" },
            { "Hammerhead D1", "HammerheadD1" },
            { "Hammerhead D2A2", "HammerheadD2" },
            { "L'ksaar", "Lksaar" },
            { "Berger AGT 20mm", "BergerAGT" },
            { "Skuld AT XR", "Skuld" },
            { "Archimedes", "Archimedes" },
            { "Matador TS", "Matador" },
            { "PE Proton", "PECollector" },
            { "PE Ambipolar-5", "PECollector" },
            { "PE Fusion H2", "PECollector" },
        };
        private readonly Dictionary<string, AudioClip>
            originalWeaponClipCache =
                new Dictionary<string, AudioClip>();

        private AudioClip OriginalWeaponClip(WeaponDef def)
        {
            if (def == null || def.Name == null
                || def.Id == null
                || !def.Id.StartsWith("gof2_"))
            {
                return null;
            }
            string key;
            if (!OriginalWeaponClipKeys.TryGetValue(def.Name, out key))
            {
                return null;
            }
            AudioClip clip;
            if (!originalWeaponClipCache.TryGetValue(key, out clip))
            {
                clip = LoadWeaponClip("Gof2W_" + key);
                originalWeaponClipCache[key] = clip;
            }
            return clip;
        }

        /// <summary>Mapping table — which real clip a primary weapon
        /// fires (2026-11-30, Jesse). The class comes from the
        /// catalogue's own evidence: GoF2 weapon names (the FMOD bank
        /// names the same weapons — Laser_Vossk, Blaster_Gram,
        /// Canon_Microgun, Canon_Massdriver), GoF1 Notes ("GoF1
        /// Laser / Photon / Plasma / Thermo", "plasma-class" /
        /// "laser-class"), and Deep Notes ("Deep Railgun / Coil Gun /
        /// Fusion Cannon / Mass Driver"). SC's clips cover the GoF1
        /// classes (GoF1's own audio was not in scope); Deep's only
        /// weapon-fire sound is the harpoon, so every Deep primary
        /// fires it. Anything unrecognized falls back to the GoF2
        /// blaster — the generic gun sound.</summary>
        private AudioClip PrimaryFireClip(WeaponDef def)
        {
            if (def == null)
            {
                // Build #416 (Jesse): stock/default primary =
                // GoF2 laser, not the blaster.
                return gof2LaserClip != null
                    ? gof2LaserClip : gof2BlasterClip;
            }
            // 2026-12-05 (Jesse, build #127): the sound matches
            // EACH weapon as in its original game — the per-class
            // GoF2 / SC / Deep mapping below is the path now. The
            // downloaded LaserFire / BulletFire generics (build
            // #98) used to override it — one laser sound for every
            // laser, one bullet sound for everything else — which
            // is NOT how the original games sound, so the override
            // is removed; the staged files stay on disk, unused.
            AudioClip originalClip = OriginalWeaponClip(def);
            if (originalClip != null)
            {
                return originalClip;
            }
            string id = def.Id ?? "";
            string name = def.Name ?? "";
            string notes = def.Notes ?? "";
            if (id.StartsWith("gf_"))
            {
                // GroundFire weapons: env base clip, unique
                // pitch/pan per weapon (PlayWeaponSfx).
                if (id.Contains("_underwater_"))
                    return deepHarpoonClip;
                if (id.Contains("_ground_") || id.Contains("_sky_")
                    || def.IsScatterGun)
                    return gof2CannonClip;
                if (name.Contains("Blaster"))
                    return gof2BlasterClip;
                return gof2LaserClip;
            }
            if (id.StartsWith("deep_"))
            {
                return deepHarpoonClip;
            }
            if (id.StartsWith("gof1_"))
            {
                if (notes.IndexOf("Plasma", StringComparison.OrdinalIgnoreCase) >= 0
                    || notes.IndexOf("plasma-class", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return scPlasmaClip;
                }
                if (notes.IndexOf("Photon", StringComparison.OrdinalIgnoreCase) >= 0
                    || notes.IndexOf("Thermo", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return scIonClip;
                }
                return scLaserClip;
            }
            // 2026-12-05 (Jesse, build #127): the M6 beam lasers
            // are LASERS (wiki: "M6 series of continuous beam
            // lasers"; items_42 fid 2 = 0, the laser group) — they
            // take the GoF2 laser clip, not the cannon clip the
            // keyword branch below used to catch them with. No
            // beam-specific clip is staged in the bank set on disk;
            // the laser clip is the closest original-game sound.
            if (def.IsBeam)
            {
                return gof2LaserClip;
            }
            // GoF2: cannon keywords first — "Nirai .50AS" is a cannon
            // but contains "Nirai", and "Berger FlaK" is a cannon but
            // contains "Berger", so both must be caught before the
            // laser branch below. SunFire has its own bank clip
            // (DLC Sunfire_01) — a fast 8/s gun, 0.11 s snap.
            if (name.IndexOf("SunFire", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return gof2SunfireClip;
            }
            if (name.IndexOf("Mass Driver", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Railgun", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return gof2MassDriverClip;
            }
            if (name.IndexOf("Micro Gun", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Scram Cannon", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Thermic", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("ReHeat", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("MaxHeat", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("FlaK", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Icarus", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf(".50AS", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return gof2CannonClip;
            }
            if (name.IndexOf("Blaster", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("N'saan", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("K'booskk", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Sh'gaal", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("H'nookk", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("EMP", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return gof2BlasterClip;
            }
            if (name.IndexOf("Laser", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Nirai", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Berger", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("V'skorr", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Sh'koom", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Disruptor", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return gof2LaserClip;
            }
            // Build #416 (Jesse): unmatched primary defaults to
            // the laser clip too (more laser).
            return gof2LaserClip != null
                ? gof2LaserClip : gof2BlasterClip;
        }

        /// <summary>Mapping table — which real clip a secondary
        /// launches (2026-11-30, Jesse). AMR rockets get GoF2's AMR
        /// launch, EMP rockets GoF2's EMP launch, GoF1 missiles SC's
        /// rocket launch, everything else (GoF2 missiles, Deep
        /// torpedoes, the stock Edo) GoF2's generic missile launch.
        /// Deep has no torpedo-launch sound in its JAR — the generic
        /// GoF2 launch is the closest available, not a Deep clip.</summary>
        private AudioClip MissileLaunchClip(WeaponDef def)
        {
            if (def == null)
            {
                return gof2MissileClip;
            }
            AudioClip originalClip = OriginalWeaponClip(def);
            if (originalClip != null)
            {
                return originalClip;
            }
            string id = def.Id ?? "";
            string name = def.Name ?? "";
            if (name.IndexOf("AMR", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return gof2RocketAmrClip;
            }
            if (name.IndexOf("EMP", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return gof2MissileEmpClip;
            }
            if (id.StartsWith("gof1_"))
            {
                return scRocketClip;
            }
            if (id.Contains("_sky_") || id.Contains("_ground_"))
            {
                return gof2RocketAmrClip;
            }
            return gof2MissileClip;
        }

        /// <summary>Mapping table — which real clip a turret fires
        /// (2026-11-30, Jesse). Every turret in the catalogue is
        /// GoF2, and the FMOD bank names the same turrets: the
        /// Hammerheads get their own clips (D1 → MK1, D2A2 → MK2),
        /// L'ksaar gets its own, and Berger AGT / Skuld / Archimedes
        /// share the heavy MK2 clip (their own bank clips are loops,
        /// unusable at turret fire rates). SC's turret sounds
        /// (HNG_Railgun / HNG_Cannon) are 1.9–2.4 s charge-up takes
        /// and are not staged — they cannot play at 3–8 shots/sec.</summary>
        private AudioClip TurretFireClip(WeaponDef def)
        {
            if (def == null)
            {
                return gof2TurretHammerheadClip;
            }
            AudioClip originalClip = OriginalWeaponClip(def);
            if (originalClip != null)
            {
                return originalClip;
            }
            string name = def.Name ?? "";
            string tid = def.Id ?? "";
            if (tid.StartsWith("gf_"))
            {
                if (tid.Contains("_underwater_"))
                    return deepHarpoonClip;
                if (tid.Contains("_ground_") || tid.Contains("_sky_"))
                    return gof2TurretHeavyClip;
                return gof2TurretLksaarClip;
            }
            if (name.IndexOf("L'ksaar", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return gof2TurretLksaarClip;
            }
            if (name.IndexOf("D2A2", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Berger AGT", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Skuld", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Archimedes", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return gof2TurretHeavyClip;
            }
            return gof2TurretHammerheadClip;
        }

        public static void PlayExplosion()
        {
            PlayExplosion(0.9f);
        }

        /// <summary>Build #416 (Jesse): explosion at a chosen
        /// volume — the destruction sequence's secondary blasts
        /// are quieter than the final one.</summary>
        public static void PlayExplosion(float volume)
        {
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            manager.EnsureSfx();
            if (manager.explosionClip != null)
            {
                manager.PlaySfx(SoundCategory.Explosions, manager.explosionClip, Mathf.Clamp01(volume));
            }
        }

        public static void PlayChime()
        {
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            if (Time.time - manager.lastChimeTime < ChimeMinInterval)
            {
                return;
            }
            manager.lastChimeTime = Time.time;
            manager.EnsureSfx();
            if (manager.chimeClip != null)
            {
                manager.PlaySfx(SoundCategory.Rewards, manager.chimeClip, 0.6f);
            }
        }

        public static void PlayClick()
        {
            AudioManager manager = Instance;
            manager.EnsureSfx();
            if (manager.clickClip != null)
            {
                manager.PlaySfx(SoundCategory.UiClicks, manager.clickClip, 0.35f);
            }
        }

        /// <summary>2026-12-08 (build #261 — hangar lounges, Jesse):
        /// play one GoF2 lounge voice line. clipResourceName is the
        /// staged file name WITHOUT extension, e.g.
        /// "BOBOLAN_GREETING_LOUNGE_GENERIC_01" (the FSB sample name,
        /// staged as Resources/Audio/Lounge/&lt;name&gt;.mp3). One line
        /// at a time — PlayOneShot on the shared sfxSource, so a new
        /// line cuts in over the previous one only in the sense that
        /// both are short (0.6–1.4 s). Voice lines are SFX/voice,
        /// not music: they play even when music is off, and never on
        /// the main menu (MenuShowing guard, same as the other Play*
        /// methods). A missing clip is silent, never an exception.</summary>
        public static void PlayLoungeVoice(string clipResourceName)
        {
            if (string.IsNullOrEmpty(clipResourceName))
            {
                return;
            }
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            AudioClip clip;
            if (!manager.loungeVoiceCache.TryGetValue(clipResourceName, out clip))
            {
                clip = Resources.Load<AudioClip>("Audio/Lounge/" + clipResourceName);
                manager.loungeVoiceCache[clipResourceName] = clip;
            }
            if (clip != null)
            {
                manager.PlaySfx(SoundCategory.Voices, clip, 0.8f);
            }
        }

        /// <summary>2026-12-08 (build #261 — hangar lounges): start
        /// the GoF2 lounge ambience loop (Station_Atmo_Lounge_1) at
        /// low volume while the LOUNGE tab is open. SFX volume/mute
        /// apply (0.25 x SfxFactor) — it is ambience, not music.
        /// Calling it twice restarts the loop from the top; the
        /// caller (GarageUI) only calls it when the lounge tab opens.</summary>
        public static void PlayLoungeAmbience()
        {
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            if (manager.loungeAmbienceClip == null)
            {
                manager.loungeAmbienceClip = Resources.Load<AudioClip>("Audio/Lounge/Station_Atmo_Lounge_1");
            }
            if (manager.loungeAmbienceClip == null)
            {
                return;
            }
            manager.loungeAmbienceSource.Stop();
            manager.loungeAmbienceSource.clip = manager.loungeAmbienceClip;
            manager.loungeAmbienceSource.loop = true;
            manager.loungeAmbienceSource.volume = 0.25f * manager.SfxFactor()
                * manager.CategoryFactor(SoundCategory.Ambience);
            manager.loungeAmbienceSource.Play();
        }

        /// <summary>2026-12-08 (build #261 — hangar lounges): stop
        /// the lounge ambience loop (called when the player leaves
        /// the LOUNGE tab or closes the garage).</summary>
        public static void StopLoungeAmbience()
        {
            AudioManager manager = Instance;
            if (manager.loungeAmbienceSource != null)
            {
                manager.loungeAmbienceSource.Stop();
                manager.loungeAmbienceSource.volume = 0f;
            }
        }

        private static void PlayBoostWhoosh()
        {
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            // 2026-12-04 (build #98, Jesse): the downloaded riser
            // replaces the synthesized boost whoosh; the synth stays
            // as the fallback if the file is missing.
            manager.EnsureDownloadedSfx();
            if (manager.boostDownloadedClip != null)
            {
                manager.PlaySfx(SoundCategory.Boost, manager.boostDownloadedClip, 0.7f);
                return;
            }
            manager.EnsureSfx();
            if (manager.boostClip != null)
            {
                manager.PlaySfx(SoundCategory.Boost, manager.boostClip, 0.7f);
            }
        }

        private static void PlayLift()
        {
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            manager.EnsureSfx();
            if (manager.liftClip != null)
            {
                manager.PlaySfx(SoundCategory.Flying, manager.liftClip, 0.6f);
            }
        }

        private static void PlayLand()
        {
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            // 2026-12-04 (build #98, Jesse): the downloaded jet
            // landing roar replaces the synthesized land thump; the
            // synth stays as the fallback if the file is missing.
            manager.EnsureDownloadedSfx();
            if (manager.jetLandingClip != null)
            {
                manager.PlaySfx(SoundCategory.Flying, manager.jetLandingClip, 0.7f);
                return;
            }
            manager.EnsureSfx();
            if (manager.landClip != null)
            {
                manager.PlaySfx(SoundCategory.Flying, manager.landClip, 0.7f);
            }
        }

        /// <summary>2026-12-04 (build #98, Jesse): cloak-engage
        /// shimmer — called from VehicleController.TryActivateCloak
        /// on a successful cloak (player only, fitted device).</summary>
        public static void PlayStealth()
        {
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            manager.EnsureDownloadedSfx();
            if (manager.stealthClip != null)
            {
                manager.PlaySfx(SoundCategory.SpecialFx, manager.stealthClip, 0.7f);
            }
        }

        /// <summary>2026-12-04 (build #98, Jesse): stunt-radial
        /// sounds — one air whoosh for every air maneuver, one tire
        /// screech for every ground maneuver (the A/B split is a UI
        /// grouping, not a sound difference). Called from
        /// VehicleController.TryStartManeuver / TryStartBarrelRoll on
        /// a successful start (player only).</summary>
        public static void PlayStuntSound(bool isAir)
        {
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            manager.EnsureDownloadedSfx();
            AudioClip clip = isAir ? manager.airStuntClip : manager.driveStuntClip;
            if (clip != null)
            {
                manager.PlaySfx((isAir ? SoundCategory.Flying : SoundCategory.Driving), clip, 0.7f);
            }
        }

        /// <summary>2026-12-05 (build #133 — Jesse: water
        /// stunts): the water stunt sound — the SplashIn clip,
        /// reused (no new audio was downloaded: it is the spray
        /// the game already has). Called from
        /// VehicleController.TryStartManeuver on a successful
        /// water-maneuver start, except the three that end in a
        /// water entry (plunge, nose dive, breach) — the
        /// dive-entry splash IS their sound. Player only.</summary>
        public static void PlayWaterStuntSound()
        {
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            manager.EnsureDownloadedSfx();
            if (manager.splashInClip != null)
            {
                manager.PlaySfx(SoundCategory.WaterDiving, manager.splashInClip, 0.7f);
            }
        }

        /// <summary>2026-12-04 (build #98, Jesse): Khador-jump
        /// wormhole sweep — called from KahdorJump.BeginJumpNow when
        /// a jump commits (after the reachability refusals).</summary>
        public static void PlayPortal()
        {
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            manager.EnsureDownloadedSfx();
            if (manager.portalClip != null)
            {
                manager.PlaySfx(SoundCategory.SpecialFx, manager.portalClip, 0.7f);
            }
        }

        /// <summary>2026-12-04 (build #98, Jesse): brake squeal —
        /// polled rising edge of the BRAKE button (see
        /// UpdateBuild98Edges). Ground driving only: a squeal is a
        /// tire sound, and there are no tires to squeal in the air
        /// or underwater — the brake itself still works there (see
        /// VehicleController), it just sounds like nothing.</summary>
        private static void PlayBrake()
        {
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            manager.EnsureDownloadedSfx();
            if (manager.brakeClip != null)
            {
                manager.PlaySfx(SoundCategory.Driving, manager.brakeClip, 0.7f);
            }
        }

        /// <summary>2026-12-04 (build #98, Jesse): muscle-car
        /// engine start — polled speed rising edge (see
        /// UpdateBuild98Edges). One crank when the player starts
        /// driving from a stop, ground drive mode only.</summary>
        private static void PlayMuscleStart()
        {
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            manager.EnsureDownloadedSfx();
            if (manager.muscleStartClip != null)
            {
                manager.PlaySfx(SoundCategory.Driving, manager.muscleStartClip, 0.8f);
            }
        }

        /// <summary>2026-11-30 (Jesse): the docking voice line —
        /// "Ground crew is ready. Welcome home!" (Space Commander) —
        /// played once when the player docks at any hangar/garage
        /// (called from GarageZone, the one dock hook for all 7
        /// garages). A one-shot on the SFX source, so it plays over
        /// the music (which ducks to 0.18 while the garage is open)
        /// and never replaces or restarts the per-vehicle theme.
        /// Lazily loaded from Resources/Audio/SpaceCommanderWelcomeHome
        /// on first use; silent with a warning if the file is missing.
        /// 2026-12-06 (build #175, Jesse): in the Void homeworld the
        /// Space Commander line is replaced by the Void dialogue line
        /// (Resources/Audio/Gof2VoidDocking — the Void vocal, RADIO_24_0
        /// from the main-story mission-24 radio dialogue: the
        /// unintelligible alien speech immediately before Keith
        /// Maxwell's "They don't sound too friendly, do they?"
        /// (RADIO_24_1); build #184, replacing the build #175
        /// Cornelius Tenner line) —
        /// same one-shot, same volume, every docking path in the Void
        /// system (hangar and station, planet and space), because
        /// every garage in the game is a GarageZone and every one
        /// calls this method. Terran and Vossk are untouched. If the
        /// Void clip is missing, the Space Commander line plays
        /// instead (never silent).</summary>
        // 2026-12-26 (Jesse): atDockButtonPress -- the
        // docking voices play the minute the DOCK button
        // is pressed, while still flying/driving to the
        // hangar, instead of waiting until the hangar
        // opens on arrival. The station portrait then
        // rides the HUD like the pilot line (the garage
        // header is not on screen yet); arrival docking
        // keeps the garage-header portrait as before.
        public static void PlayWelcomeHome(bool carlaGreeting = false,
            bool carlaThynomeWelcome = false,
            bool atDockButtonPress = false)
        {
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            if (GameManager.CurrentWorld == WorldId.Void)
            {
                if (manager.voidDockingClip == null)
                {
                    manager.voidDockingClip = Resources.Load<AudioClip>("Audio/Gof2VoidDocking");
                    if (manager.voidDockingClip == null)
                    {
                        Debug.LogWarning("[AudioManager] Gof2VoidDocking not found — falling back to the Space Commander docking lines.");
                    }
                }
                if (manager.voidDockingClip != null)
                {
                    manager.EnqueueDockingVoices(1,
                        new AudioClip[] { manager.voidDockingClip },
                        new string[] { null }, new bool[] { false });
                    return;
                }
            }
            // Build #392 (Jesse): random docking voices from his
            // Space Commander recording — the male user line on
            // arrival, then the female station line, sequenced so
            // they never overlap (the video's order). Supersedes
            // the single fixed welcome-home line, which is in the
            // station pool; the old staged clip below is only the
            // fallback if both pools are missing.
            AudioClip userLine = manager.PickDockingVoice(UserDockingVoices, 0);
            AudioClip stationLine = manager.PickDockingVoice(StationDockingVoices, 1);
            // Build #490/#499 (Jesse): docking at the Kaamo
            // Club, Alioth or Kothar station, Carla greets
            // Keith herself
            // -- her GoF2 line and portrait replace the
            // station-control line (Keith's arrival line still
            // plays first). Missing clip falls back to the
            // station line, never silent.
            string stationPortrait = "VoicePortraits/StationControl";
            // Build #500 (Jesse): Thynome station -- Carla's
            // shortened "Hi, Lovey." line + portrait
            // replace the station-control line (Keith's
            // arrival line still plays first). Missing clip
            // falls back to the station line, never silent.
            if (carlaThynomeWelcome)
            {
                if (manager.carlaHiLoveyShortClip == null)
                {
                    manager.carlaHiLoveyShortClip = Resources.Load<AudioClip>(
                        "Audio/DockingVoices/CarlaHiLoveyShort");
                    if (manager.carlaHiLoveyShortClip == null)
                    {
                        Debug.LogWarning("[AudioManager] DockingVoices/"
                            + "CarlaHiLoveyShort not found -- station line instead.");
                    }
                }
                if (manager.carlaHiLoveyShortClip != null)
                {
                    stationLine = manager.carlaHiLoveyShortClip;
                    stationPortrait = "VoicePortraits/Carla";
                }
            }
            else if (carlaGreeting)
            {
                if (manager.carlaHiLoveyClip == null)
                {
                    manager.carlaHiLoveyClip = Resources.Load<AudioClip>(
                        "Audio/DockingVoices/CarlaHiLovey");
                    if (manager.carlaHiLoveyClip == null)
                    {
                        Debug.LogWarning("[AudioManager] DockingVoices/"
                            + "CarlaHiLovey not found -- station line instead.");
                    }
                }
                if (manager.carlaHiLoveyClip != null)
                {
                    stationLine = manager.carlaHiLoveyClip;
                    stationPortrait = "VoicePortraits/Carla";
                }
            }
            if (userLine != null || stationLine != null)
            {
                // Build #463 (Jesse): Keith's picture with his
                // arrival line (HUD, still in flight), station
                // control's with hers (garage header / station
                // screen — the HUD is hidden once docked;
                // HUD too when played at the DOCK press,
                // 2026-12-26, since the hangar is not open).
                manager.EnqueueDockingVoices(1,
                    new AudioClip[] { userLine, stationLine },
                    new string[]
                    {
                        "VoicePortraits/Keith",
                        stationPortrait
                    },
                    new bool[] { false, !atDockButtonPress });
                return;
            }
            if (manager.welcomeHomeClip == null)
            {
                manager.welcomeHomeClip = Resources.Load<AudioClip>("Audio/SpaceCommanderWelcomeHome");
                if (manager.welcomeHomeClip == null)
                {
                    Debug.LogWarning("[AudioManager] SpaceCommanderWelcomeHome not found — no docking voice line.");
                    return;
                }
            }
            manager.EnqueueDockingVoices(1,
                new AudioClip[] { manager.welcomeHomeClip },
                new string[] { "VoicePortraits/StationControl" },
                new bool[] { !atDockButtonPress });
        }

        /// <summary>Build #392 (Jesse): undocking voice — a random
        /// male user line from his Space Commander recording
        /// ("That was a smooth start." / "Time for some action." /
        /// "Captain's log..." / "Okay, all systems checked..."),
        /// played once when the player leaves a hangar/station
        /// (GarageUI.CloseGarage: LEAVE and every leave-first
        /// travel/mission close; a save load never calls it).
        /// There is no female station undocking line in the video
        /// — every female line is docking clearance/welcome — so
        /// undocking is the user line only. Queued behind any
        /// docking sequence still playing (build #393) so no
        /// line is ever cut off. Never on the main menu.</summary>
        public static void PlayUndockingVoice()
        {
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            AudioClip line = manager.PickDockingVoice(UserUndockingVoices, 2);
            if (line == null)
            {
                return;
            }
            // Build #463 (Jesse): Keith's picture with his
            // undocking line (HUD, back in flight).
            manager.EnqueueDockingVoices(2,
                new AudioClip[] { line },
                new string[] { "VoicePortraits/Keith" },
                new bool[] { false });
        }

        /// <summary>Build #436 (Jesse, 2026-12-20): the hangar
        /// repaired-and-refueled line — a male American AI voice:
        /// "Your craft has been repaired and refueled, be safe
        /// out there." GarageUI calls this 60 seconds after
        /// docking, only if still docked. Queued behind any
        /// docking sequence still playing (build #393/#394
        /// scheduler), Voices category volume, never on the main
        /// menu. Lazily loaded from Resources/Audio/DockingVoices/
        /// HangarRepairedRefueled; silent with a warning if the
        /// file is missing.</summary>
        public static void PlayHangarRepairedRefueledVoice()
        {
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            if (manager.hangarRepairedClip == null)
            {
                manager.hangarRepairedClip = Resources.Load<AudioClip>(
                    "Audio/DockingVoices/HangarRepairedRefueled");
                if (manager.hangarRepairedClip == null)
                {
                    Debug.LogWarning("[AudioManager] DockingVoices/"
                        + "HangarRepairedRefueled not found — hangar "
                        + "repaired voice skipped.");
                    return;
                }
            }
            // Build #463 (Jesse): the repair engineer's picture
            // in the garage while his line plays (docked; the HUD
            // is hidden in the garage).
            manager.EnqueueDockingVoices(3,
                new AudioClip[] { manager.hangarRepairedClip },
                new string[] { "VoicePortraits/RepairEngineer" },
                new bool[] { true });
        }

        // Build #392: random clip from a docking-voice pool,
        // never the same line twice in a row; lazily loaded from
        // Resources/Audio/DockingVoices/ and cached (a missing
        // file caches null and is skipped).
        private AudioClip PickDockingVoice(string[] pool, int poolIndex)
        {
            int pick = UnityEngine.Random.Range(0, pool.Length);
            if (pool.Length > 1 && pick == lastDockingVoiceIndex[poolIndex])
            {
                pick = (pick + 1) % pool.Length;
            }
            lastDockingVoiceIndex[poolIndex] = pick;
            string name = pool[pick];
            AudioClip clip;
            if (!dockingVoiceCache.TryGetValue(name, out clip))
            {
                clip = Resources.Load<AudioClip>("Audio/DockingVoices/" + name);
                if (clip == null)
                {
                    Debug.LogWarning("[AudioManager] DockingVoices/" + name
                        + " not found — voice line skipped.");
                }
                dockingVoiceCache[name] = clip;
            }
            return clip;
        }

        // Build #394 (Jesse): docking/undocking vocals were
        // STILL cutting off in v385. The build #393 coroutine
        // queue waited clip.length in realtime and polled
        // isPlaying on one default-priority source, so a frame
        // hitch, a pause, voice-stealing among the game's many
        // sources, or a clip whose audible tail runs past its
        // reported length could truncate a line. Lines are now
        // SCHEDULED on the audio DSP clock: each clip gets a
        // start time of max(now + 0.05, previous line's end +
        // gap) via PlayScheduled on two alternating dedicated
        // sources (priority 0 = never voice-stolen,
        // ignoreListenerPause, explicit 2D). The timeline is
        // arithmetic on AudioSettings.dspTime, so timescale,
        // loading hitches and coroutine lifetime cannot
        // shorten, overlap or drop a line; a new dock/undock
        // simply schedules after everything already queued.
        // Only a same-event repeat within 2 s is dropped
        // (duplicate trigger for one dock/undock).
        private AudioSource MakeDockingVoiceSource()
        {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.loop = false;
            src.playOnAwake = false;
            src.priority = 0;
            src.ignoreListenerPause = true;
            src.spatialBlend = 0f;
            src.dopplerLevel = 0f;
            src.bypassEffects = true;
            src.bypassListenerEffects = true;
            src.bypassReverbZones = true;
            src.volume = SfxFactor() * 0.9f
                    * CategoryFactor(SoundCategory.Voices);
            return src;
        }

        // Build #463 (Jesse): portraits[i] is the profile picture
        // shown while clips[i] speaks (null = none); garage[i]
        // picks the garage surface (docked lines) over the HUD
        // (flight lines). The picture is delayed by the line's
        // scheduled start offset so it matches the voice even
        // when queued behind an earlier sequence.
        private void EnqueueDockingVoices(int eventKind, AudioClip[] clips,
            string[] portraits, bool[] garage)
        {
            float now = Time.realtimeSinceStartup;
            if (eventKind == lastDockingVoiceEvent
                && now - lastDockingVoiceEventTime < 2f)
            {
                return;
            }
            bool any = false;
            double startAt = Math.Max(AudioSettings.dspTime + 0.05,
                dockingVoiceFreeAt);
            for (int i = 0; i < clips.Length; i++)
            {
                AudioClip clip = clips[i];
                if (clip == null)
                {
                    continue;
                }
                string portrait = portraits != null && i < portraits.Length
                    ? portraits[i] : null;
                if (portrait != null)
                {
                    float delay = (float)Math.Max(0.0,
                        startAt - AudioSettings.dspTime);
                    bool inGarage = garage != null && i < garage.Length
                        && garage[i];
                    if (inGarage)
                    {
                        if (GarageUI.Instance != null)
                        {
                            GarageUI.Instance.ShowVoicePortrait(
                                portrait, clip.length + 0.35f, delay);
                        }
                    }
                    else if (HUD.IsCreated)
                    {
                        HUD.Instance.ShowVoicePortrait(
                            portrait, clip.length + 0.35f, delay);
                    }
                }
                AudioSource src = dockingVoiceUseB
                    ? dockingVoiceSourceB : dockingVoiceSource;
                dockingVoiceUseB = !dockingVoiceUseB;
                src.clip = clip;
                src.volume = SfxFactor() * 0.9f
                    * CategoryFactor(SoundCategory.Voices);
                src.PlayScheduled(startAt);
                startAt += clip.length + DockingVoiceGapSeconds;
                any = true;
            }
            if (!any)
            {
                return;
            }
            dockingVoiceFreeAt = startAt;
            lastDockingVoiceEvent = eventKind;
            lastDockingVoiceEventTime = now;
        }

        // Build #394: the main menu is the ONLY thing that may
        // silence queued vocals (no gameplay SFX on the menu,
        // standing rule). Called from Update; stops both
        // scheduled sources and resets the timeline so the
        // next dock/undock starts immediately.
        private void StopDockingVoicesForMenu()
        {
            if (dockingVoiceSource != null)
            {
                dockingVoiceSource.Stop();
            }
            if (dockingVoiceSourceB != null)
            {
                dockingVoiceSourceB.Stop();
            }
            dockingVoiceFreeAt = 0.0;
        }

        /// <summary>2026-12-08 (build #304, Jesse): the periodic Void
        /// vocal — the Void vocal (RADIO_24_0, the same clip as the
        /// Void docking line) plays every minute while the player is
        /// in the Void homeworld, planet or space (CurrentWorld ==
        /// WorldId.Void, no IsInSpace gate — "Void Homeworld and Void
        /// Space" is the whole Void world). First play 5 s after
        /// entering Void, then 60 s of silence between the end of one
        /// play and the start of the next. Polled every frame from
        /// Update (Time.deltaTime, so the timer pauses with the game).
        /// A dedicated source (voidCallSource) so the play can be
        /// stopped cleanly; never stacks (the timer only runs while
        /// nothing is playing). Never plays while the main menu is
        /// showing or the garage is open — the docking line covers
        /// docking. Leaving Void, opening the menu, or opening the
        /// garage stops the audio and hides the overlay at once.
        /// The overlay (portrait + purple glyph text, no panel) shows
        /// for the clip's duration — it is hidden the frame the clip
        /// ends (isPlaying false) or the frame the player leaves
        /// Void. Re-entering Void restarts the 5 s first delay.</summary>
        private void UpdateVoidCall(float dt, bool menuShowing)
        {
            if (voidCallSource == null)
            {
                return;
            }
            bool inVoid = GameManager.CurrentWorld == WorldId.Void;
            bool garageOpen = GarageUI.Instance != null && GarageUI.Instance.IsOpen;
            if (!inVoid || menuShowing || garageOpen)
            {
                if (voidCallSource.isPlaying)
                {
                    voidCallSource.Stop();
                }
                HideVoidCallOverlay();
                voidCallWasInVoid = false;
                return;
            }
            if (!voidCallWasInVoid)
            {
                voidCallTimer = VoidCallFirstDelaySeconds;
                voidCallWasInVoid = true;
            }
            if (voidCallSource.isPlaying)
            {
                return;
            }
            HideVoidCallOverlay();
            if (dt <= 0f)
            {
                return;
            }
            voidCallTimer -= dt;
            if (voidCallTimer <= 0f)
            {
                PlayVoidCall();
                voidCallTimer = VoidCallIntervalSeconds;
            }
        }

        private void PlayVoidCall()
        {
            if (voidDockingClip == null)
            {
                voidDockingClip = Resources.Load<AudioClip>("Audio/Gof2VoidDocking");
                if (voidDockingClip == null)
                {
                    Debug.LogWarning("[AudioManager] Gof2VoidDocking not found — periodic Void vocal skipped.");
                    return;
                }
            }
            voidCallSource.clip = voidDockingClip;
            voidCallSource.Play();
            ShowVoidCallOverlay();
        }

        private static void ShowVoidCallOverlay()
        {
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowVoidCall();
            }
        }

        private static void HideVoidCallOverlay()
        {
            if (HUD.IsCreated)
            {
                HUD.Instance.HideVoidCall();
            }
        }

        /// <summary>2026-12-04 (build #98, Jesse): the water
        /// splashes, REPLACED — the old single cannonball splash
        /// (vinish.dev "Water - Big Splash") is gone; two downloaded
        /// sounds take its place. SplashIn: a big water splash
        /// (qubodup, CC0) — played once on entering the water (dive
        /// entry from ground or fly). SplashOut: a short splash-out
        /// (AardsReal, CC0) — played once on coming up out of the
        /// water (surfacing at the ceiling, beach exit, FLY from a
        /// dive). Player only. A one-shot on the SFX source; each
        /// call site fires on the single frame the mode flips, so it
        /// never repeats while staying in the water. Lazily loaded
        /// by EnsureDownloadedSfx; silent if a file is missing. No
        /// rate limit — the transitions are discrete events.</summary>
        public static void PlaySplashIn()
        {
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            manager.EnsureDownloadedSfx();
            if (manager.splashInClip != null)
            {
                manager.PlaySfx(SoundCategory.WaterDiving, manager.splashInClip, 0.9f);
            }
        }

        public static void PlaySplashOut()
        {
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            manager.EnsureDownloadedSfx();
            if (manager.splashOutClip != null)
            {
                manager.PlaySfx(SoundCategory.WaterDiving, manager.splashOutClip, 0.9f);
            }
        }

        /// <summary>2026-12-04 (build #106, Jesse): one sonar ping.
        /// Player only, fired by UpdateSonarPing every
        /// SonarPingIntervalSeconds while diving. A one-shot on the
        /// SFX source at 0.6f — a clear ping that sits under the
        /// movement loop rather than blasting over it. Lazily
        /// loaded by EnsureDownloadedSfx; silent if the file is
        /// missing.</summary>
        public static void PlaySonarPing()
        {
            if (MenuShowing())
            {
                return;
            }
            AudioManager manager = Instance;
            manager.EnsureDownloadedSfx();
            if (manager.sonarPingClip != null)
            {
                manager.PlaySfx(SoundCategory.WaterDiving, manager.sonarPingClip, 0.6f);
            }
        }

        // ---------- per-frame polling ----------

        private void Update()
        {
            // 2026-12-26 (Jesse): audio watchdog first (it
            // can re-arm the retries), then the build #402
            // foreground audio-resume retries — both on
            // realtime, whatever the game state.
            UpdateAudioWatchdog();
            UpdateAudioResumeRetries();
            float dt = Time.deltaTime;
            GameManager gameManager = GameManager.Instance;
            VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;

            bool menuShowing = MainMenuUI.IsCreated && MainMenuUI.Instance.IsShowing;
            bool paused = PauseMenu.IsCreated && PauseMenu.Instance.IsOpen;

            // 2026-12-01 (Jesse): Options menu — the SFX channel
            // volume / mute. PlayOneShot's volume parameter
            // multiplies the source volume, so setting it here
            // every frame scales every one-shot (fire, turret,
            // missile, thud, chime, click, splash, voice line)
            // without touching any call site.
            if (sfxSource != null)
            {
                sfxSource.volume = SfxFactor();
            }
            if (voidCallSource != null)
            {
                voidCallSource.volume = SfxFactor() * VoidCallVolume
                    * CategoryFactor(SoundCategory.Voices);
            }
            if (dockingVoiceSource != null)
            {
                dockingVoiceSource.volume = SfxFactor() * 0.9f
                    * CategoryFactor(SoundCategory.Voices);
            }
            if (dockingVoiceSourceB != null)
            {
                dockingVoiceSourceB.volume = SfxFactor() * 0.9f
                    * CategoryFactor(SoundCategory.Voices);
            }
            // Page 2 AMBIENCE applies live to the lounge loop
            // too (its volume is otherwise set once on open).
            if (loungeAmbienceSource != null
                && loungeAmbienceSource.isPlaying)
            {
                loungeAmbienceSource.volume = 0.25f * SfxFactor()
                    * CategoryFactor(SoundCategory.Ambience);
            }
            if (menuShowing && dockingVoiceFreeAt > AudioSettings.dspTime)
            {
                StopDockingVoicesForMenu();
            }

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
                    // 2026-12-29 (Jesse): enemy fire hitting the
                    // player sounds like GoF2 incoming fire —
                    // shield-hit clip, rate-limited, ENEMY FIRE
                    // category so the slider/toggle govern it.
                    if (!menuShowing && !paused && enemyFireEnabled
                        && Time.time - lastIncomingHitTime >= 0.18f)
                    {
                        lastIncomingHitTime = Time.time;
                        EnsureWeaponSfx();
                        if (gof2IncomingShieldClip != null)
                        {
                            PlaySfx(SoundCategory.EnemyFire,
                                gof2IncomingShieldClip, 0.55f);
                        }
                    }
                }
                lastPlayerHealth = health;
            }

            UpdateMusic(dt, vehicle, menuShowing, paused);
            UpdateAlienSignalLoop(menuShowing, paused);
            UpdateVoidCall(dt, menuShowing);
            // 2026-12-04 (build #98): the downloaded engine loops
            // run before UpdateEngine so the hum-suppression flag
            // (downloadedLoopActive) is fresh when the hum reads it.
            UpdateDriveFlyLoops(vehicle, menuShowing, paused);
            UpdateEcto1Siren(vehicle, menuShowing, paused);
            UpdateSonarPing(vehicle, menuShowing, paused);
            UpdateEngine(vehicle, menuShowing, paused);
            UpdateFlyBoostEdges(vehicle);
            UpdateBuild98Edges(vehicle, menuShowing, paused);
        }

        private void UpdateMusic(float dt, VehicleController vehicle, bool menuShowing, bool paused)
        {
            if (!musicPlaying || musicPaused || musicSource == null)
            {
                return;
            }
            if (paused)
            {
                return;
            }
            if (menuShowing)
            {
                // 2026-12-01 (Jesse): self-heal — if the menu track
                // ever stops (clip swap, audio interruption), restart
                // it; the menu must never sit silent.
                if (musicPlaying && !musicPaused && menuClip != null
                    && musicSource.clip == menuClip && !musicSource.isPlaying)
                {
                    // Build #402: UnPause first — see UpdateEngine.
                    musicSource.UnPause();
                    if (!musicSource.isPlaying)
                    {
                        musicSource.Play();
                    }
                }
                // Build #419 (Jesse): narration duck — ease
                // menu music very low (not off) under the
                // story voice, back to cruise level after.
                float menuTarget = (narrationMusicDuck
                    ? MusicVolumeNarration : MusicVolumeCruise)
                    * MusicFactor();
                float menuK = dt > 0f ? 1f - Mathf.Exp(-3f * dt) : 1f;
                musicSource.volume = Mathf.Lerp(
                    musicSource.volume, menuTarget, menuK);
                return;
            }
            // 2026-12-05 (build #121, Jesse — the Vossk track
            // didn't play on #119 with a GoF3 ship, which has no
            // vehicle track of its own): the clip, the world state
            // and the selection were all verified correct on disk
            // (valid file, valid .meta, in the pushed commit,
            // DesiredMusicClip returns it for a track-less vehicle
            // in Vossk) — so a silent load failure on the build
            // machine is the remaining cause, and the old code hid
            // it by falling through to the default track without a
            // sound. Retry the load once a second while in Vossk
            // with a null clip (self-heals a transient failure)
            // and say so in the log either way — a missing clip
            // now names itself in logcat instead of playing the
            // wrong track quietly. If the clip is absent from the
            // build entirely, no retry can conjure it: that needs
            // a clean rebuild on the build machine (see the #121
            // phone test).
            // v655: retry on any Vossk-faction planet surface,
            // matching the widened WorldDefaultMusicClip branch.
            if (vosskHomeworldClip == null && !JumpGateSystem.IsInSpace
                && (GameManager.CurrentWorld == WorldId.Vossk
                    || GameManager.CurrentWorld == WorldId.Vossk2
                    || MusicFactionKind(GameManager.CurrentWorld) == "Vossk"))
            {
                vosskRetryTimer -= dt;
                if (vosskRetryTimer <= 0f)
                {
                    vosskRetryTimer = 1f;
                    vosskHomeworldClip = Resources.Load<AudioClip>("Audio/VosskHomeworldMusic");
                    if (vosskHomeworldClip == null)
                    {
                        Debug.LogError("[AudioManager] VosskHomeworldMusic STILL missing on a Vossk planet — the clip is not in this build (clean rebuild needed); playing the default track.");
                    }
                    else
                    {
                        Debug.Log("[AudioManager] VosskHomeworldMusic loaded on retry — the Vossk track should start now.");
                    }
                }
            }
            // 2026-12-05 (build #150 — Void homeworld): same retry
            // as the Vossk block above (build #121 shape) — once a
            // second while in Void with a null Void clip, so a
            // silent load failure on the build machine names
            // itself in logcat instead of playing the wrong track
            // quietly. Both clips are retried: the planet track
            // and the space track are independent files, and
            // either can fail on its own. If a clip is absent
            // from the build entirely, no retry can conjure it:
            // that needs a clean rebuild on the build machine.
            if (GameManager.CurrentWorld == WorldId.Void
                && (voidHomeworldClip == null || voidHomeworldSpaceClip == null))
            {
                voidRetryTimer -= dt;
                if (voidRetryTimer <= 0f)
                {
                    voidRetryTimer = 1f;
                    if (voidHomeworldClip == null)
                    {
                        voidHomeworldClip = Resources.Load<AudioClip>("Audio/VoidHomeworldMusic");
                        if (voidHomeworldClip == null)
                        {
                            Debug.LogError("[AudioManager] VoidHomeworldMusic STILL missing in Void — the clip is not in this build (clean rebuild needed); playing the default track.");
                        }
                        else
                        {
                            Debug.Log("[AudioManager] VoidHomeworldMusic loaded on retry — the Void planet track should start now.");
                        }
                    }
                    if (voidHomeworldSpaceClip == null)
                    {
                        voidHomeworldSpaceClip = Resources.Load<AudioClip>("Audio/VoidHomeworldSpaceMusic");
                        if (voidHomeworldSpaceClip == null)
                        {
                            Debug.LogError("[AudioManager] VoidHomeworldSpaceMusic STILL missing in Void space — the clip is not in this build (clean rebuild needed); playing the default track.");
                        }
                        else
                        {
                            Debug.Log("[AudioManager] VoidHomeworldSpaceMusic loaded on retry — the Void space track should start now.");
                        }
                    }
                }
            }
            // 2026-12-08 (Jesse, build #277): same retry as the
            // Vossk / Void blocks above (build #121 / #150 shape)
            // — once a second while diving on Terran with a null
            // Terran-underwater clip, so a silent load failure on
            // the build machine names itself in logcat instead of
            // playing the wrong track quietly. If the clip is
            // absent from the build entirely, no retry can conjure
            // it: that needs a clean rebuild on the build machine.
            if ((GameManager.CurrentWorld == WorldId.Terran
                    || GameManager.CurrentWorld == WorldId.Earth
                    || GameManager.CurrentWorld == WorldId.DeepKappaColonialNavy
                    || GameManager.CurrentWorld == WorldId.DeepKappaRebel
                    || GameManager.CurrentWorld == WorldId.DeepKappaPirate
                    || GameManager.CurrentWorld == WorldId.DeepKappaAquarianMysteriousMarineSpecies)
                && GameManager.Instance != null
                && GameManager.Instance.PlayerVehicle != null
                && GameManager.Instance.PlayerVehicle.IsDiving
                && terranUnderwaterClip == null)
            {
                terranUnderwaterRetryTimer -= dt;
                if (terranUnderwaterRetryTimer <= 0f)
                {
                    terranUnderwaterRetryTimer = 1f;
                    terranUnderwaterClip = Resources.Load<AudioClip>("Audio/DeepBlueDiscovery");
                    if (terranUnderwaterClip == null)
                    {
                        Debug.LogError("[AudioManager] DeepBlueDiscovery STILL missing while diving on Terran — the clip is not in this build (clean rebuild needed); playing the default track.");
                    }
                    else
                    {
                        Debug.Log("[AudioManager] DeepBlueDiscovery loaded on retry — the Terran underwater track should start now.");
                    }
                }
            }
            // 2026-12-08 (Jesse, build #303): same retry as the
            // Terran-underwater block above, for the same clip —
            // once a second while on the Water World with a null
            // Deep Blue Discovery clip, so a silent load failure
            // on the build machine names itself in logcat instead
            // of playing the wrong track quietly. The clip is the
            // Terran underwater track, now also the Water World's
            // whole-world music (see WorldDefaultMusicClip), so it
            // reuses terranUnderwaterRetryTimer — the two blocks
            // can never run together (CurrentWorld is one world).
            if (GameManager.CurrentWorld == WorldId.Water && terranUnderwaterClip == null)
            {
                terranUnderwaterRetryTimer -= dt;
                if (terranUnderwaterRetryTimer <= 0f)
                {
                    terranUnderwaterRetryTimer = 1f;
                    terranUnderwaterClip = Resources.Load<AudioClip>("Audio/DeepBlueDiscovery");
                    if (terranUnderwaterClip == null)
                    {
                        Debug.LogError("[AudioManager] DeepBlueDiscovery STILL missing on the Water World — the clip is not in this build (clean rebuild needed); playing the default track.");
                    }
                    else
                    {
                        Debug.Log("[AudioManager] DeepBlueDiscovery loaded on retry — the Water World track should start now.");
                    }
                }
            }
            // 2026-12-08 (Jesse, build #277): same retry as the
            // Vossk / Void blocks above — once a second while on
            // Mars with a null Mars clip, so a silent load failure
            // on the build machine names itself in logcat instead
            // of playing the wrong track quietly.
            if (GameManager.CurrentWorld == WorldId.Mars && marsHomeworldClip == null)
            {
                marsRetryTimer -= dt;
                if (marsRetryTimer <= 0f)
                {
                    marsRetryTimer = 1f;
                    marsHomeworldClip = Resources.Load<AudioClip>("Audio/RedPlanetWhispers");
                    if (marsHomeworldClip == null)
                    {
                        Debug.LogError("[AudioManager] RedPlanetWhispers STILL missing on Mars — the clip is not in this build (clean rebuild needed); playing the default track.");
                    }
                    else
                    {
                        Debug.Log("[AudioManager] RedPlanetWhispers loaded on retry — the Mars track should start now.");
                    }
                }
            }
            // 2026-12-23 (Jesse, build #511): same retry as the
            // world-track blocks above, for "Station Quiet" —
            // once a second while docked at a Terran/Mido space
            // station with a null clip, so a silent load failure
            // names itself in logcat instead of playing the
            // vehicle/world track quietly.
            if (stationQuietClip == null && AtTerranOrMidoSpaceStation())
            {
                stationQuietRetryTimer -= dt;
                if (stationQuietRetryTimer <= 0f)
                {
                    stationQuietRetryTimer = 1f;
                    stationQuietClip = Resources.Load<AudioClip>("Audio/StationQuiet");
                    if (stationQuietClip == null)
                    {
                        Debug.LogError("[AudioManager] StationQuiet STILL missing at a Terran/Mido space station — the clip is not in this build (clean rebuild needed); playing the normal track.");
                    }
                    else
                    {
                        Debug.Log("[AudioManager] StationQuiet loaded on retry — the station track should start now.");
                    }
                }
            }
            // 2026-12-15 (Jesse, build #394): same retry as the
            // world-track blocks above, for the Dune playlist —
            // once a second while in the Dune System with any
            // playlist clip null (the clips load lazily, only
            // here), so entering Dune starts the playlist within
            // a second and a silent load failure names the
            // missing track in logcat instead of playing the
            // default track quietly.
            if (IsDuneWorld() && DunePlaylistClip() == null)
            {
                duneRetryTimer -= dt;
                if (duneRetryTimer <= 0f)
                {
                    duneRetryTimer = 1f;
                    EnsureDuneClips();
                    if (DunePlaylistClip() == null)
                    {
                        Debug.LogError("[AudioManager] Dune playlist clips STILL missing in the Dune System — the clips are not in this build (clean rebuild needed); playing the default track.");
                    }
                    else
                    {
                        Debug.Log("[AudioManager] Dune playlist loaded on retry — the Dune music should start now.");
                    }
                }
            }
            // Per-vehicle track (2026-11-29): when the desired track
            // changes — SWITCH, load, New Game, mod select — fade out
            // fast, swap the clip, and let the normal volume lerp
            // below bring it back. Polled, so it cannot be missed; the
            // switch usually happens in the garage, where the music is
            // already ducked to 0.18. The track restarts from the
            // beginning on a switch; it never double-plays or stutters.
            // 2026-12-17 (Jesse, build #396): entering the
            // U.S.S. Enterprise NCC-1701 restarts its
            // playlist at track 1 (his order, every time);
            // staying in it across planet<->space, garage
            // and menu interruptions never resets it.
            bool enterpriseEquipped = GameManager.Instance != null
                && GameManager.Instance.CurrentVehicle == VehicleId.EnterpriseNCC1701
                && ModManager.SelectedDef == null;
            if (enterpriseEquipped && !enterpriseWasEquipped)
            {
                enterpriseTrackIndex = 0;
            }
            enterpriseWasEquipped = enterpriseEquipped;
            // 2026-12-17 (Jesse, build #396): entering the
            // Men in Black Flying Car restarts its playlist
            // at track 1 (Main Theme, every time); staying
            // in it across planet<->space, garage and menu
            // interruptions never resets it.
            bool mibEquipped = GameManager.Instance != null
                && GameManager.Instance.CurrentVehicle == VehicleId.MenInBlackFlyingCar
                && ModManager.SelectedDef == null;
            if (mibEquipped && !mibWasEquipped)
            {
                mibTrackIndex = 0;
            }
            mibWasEquipped = mibEquipped;
            // 2026-12-17 (Jesse, build #396): entering the
            // Armageddon Shuttle restarts its playlist at
            // track 1 (Theme from Armageddon, every time);
            // staying in it across planet<->space, garage
            // and menu interruptions never resets it.
            bool armageddonEquipped = GameManager.Instance != null
                && GameManager.Instance.CurrentVehicle == VehicleId.ArmageddonShuttle
                && ModManager.SelectedDef == null;
            if (armageddonEquipped && !armageddonWasEquipped)
            {
                armageddonTrackIndex = 0;
            }
            armageddonWasEquipped = armageddonEquipped;
            // 2026-12-20 (Jesse, build #445): entering the
            // X-Wing T-65B restarts its Main Title track
            // (every time); staying in it across
            // planet<->space, garage and menu interruptions
            // never resets it.
            bool starWarsEquipped = GameManager.Instance != null
                && GameManager.Instance.CurrentVehicle == VehicleId.XWingT65B
                && ModManager.SelectedDef == null;
            if (starWarsEquipped && !starWarsWasEquipped)
            {
                starWarsTrackIndex = 0;
            }
            starWarsWasEquipped = starWarsEquipped;
            // 2026-12-20 (Jesse, build #445): entering the
            // TIE Fighter restarts the Imperial March (every
            // time); staying in it never resets it.
            bool imperialEquipped = GameManager.Instance != null
                && GameManager.Instance.CurrentVehicle == VehicleId.TieFighter
                && ModManager.SelectedDef == null;
            if (imperialEquipped && !imperialWasEquipped)
            {
                imperialTrackIndex = 0;
            }
            imperialWasEquipped = imperialEquipped;
            AudioClip desired = DesiredMusicClip();
            MusicDebug = "Music " + (desired != null ? desired.name : "NULL")
                + " world " + GameManager.CurrentWorld
                + (JumpGateSystem.IsInSpace ? " space" : " surface")
                + " vol " + musicSource.volume.ToString("0.00")
                + (musicSource.isPlaying ? " playing" : " STOPPED");
            // v659 (Jesse): Black Hole intro advance — the
            // intro ended naturally (non-looping, full length
            // elapsed, same guard shape as the playlist
            // advances below): mark it played and hand off
            // to the main theme, which then loops.
            if (!switchingMusic && desired != null
                && id4IntroClip != null && desired == id4IntroClip
                && musicSource.clip == desired
                && GameManager.CurrentWorld == WorldId.BlackHole
                && !musicSource.isPlaying
                && Time.realtimeSinceStartup - blackHoleIntroStartedAt
                    >= desired.length - 1f)
            {
                blackHoleIntroPlayed = true;
                AudioClip main = Id4MainClip();
                if (main != null) desired = main;
            }
            // 2026-12-15 (Jesse, build #394): Dune playlist
            // advance — the current playlist track ended
            // naturally (not looping, no longer playing, and it
            // has had its full length since it started, so a
            // pause or audio interruption mid-track can never
            // skip it): move to the next track in screenshot
            // order, wrapping track 4 back to track 1, and let
            // the switch fade below swap it in. Only while the
            // playlist is the desired music — a vehicle track,
            // the menu (returned above), or another world leaves
            // the index untouched. If only one playlist clip
            // loaded, it loops in place.
            if (!switchingMusic && desired != null
                && musicSource.clip == desired && IsDuneClip(desired)
                && !musicSource.isPlaying
                && Time.realtimeSinceStartup - duneTrackStartedAt
                    >= desired.length - 1f)
            {
                int next = NextDuneTrackIndex(DuneClipIndex(desired));
                if (next >= 0 && duneClips[next] == desired)
                {
                    musicSource.Play();
                    duneTrackStartedAt = Time.realtimeSinceStartup;
                }
                else if (next >= 0)
                {
                    duneTrackIndex = next;
                    desired = duneClips[next];
                }
            }
            // v600 (Jesse): Stranger Things planet playlist
            // advance — same shape as the Dune advance.
            if (!switchingMusic && desired != null
                && musicSource.clip == desired && IsStrangerClip(desired)
                && GameManager.CurrentWorld == WorldId.StrangerThings
                && !JumpGateSystem.IsInSpace
                && !musicSource.isPlaying
                && Time.realtimeSinceStartup - strangerTrackStartedAt
                    >= desired.length - 1f)
            {
                int next = NextStrangerTrackIndex(StrangerClipIndex(desired));
                if (next >= 0 && strangerClips[next] == desired)
                {
                    musicSource.Play();
                    strangerTrackStartedAt = Time.realtimeSinceStartup;
                }
                else if (next >= 0)
                {
                    strangerTrackIndex = next;
                    desired = strangerClips[next];
                }
            }
            // 2026-12-17 (Jesse, build #396): Enterprise
            // playlist advance — same shape as the Dune
            // advance above: track 1 -> track 2 -> loop back
            // to track 1, only while the playlist is the
            // desired music, guarded by full track length so
            // pause / interruption can never skip a track. If
            // only one clip loaded, it loops in place.
            if (!switchingMusic && desired != null
                && musicSource.clip == desired && IsEnterpriseClip(desired)
                && !musicSource.isPlaying
                && Time.realtimeSinceStartup - enterpriseTrackStartedAt
                    >= desired.length - 1f)
            {
                int next = NextEnterpriseTrackIndex(EnterpriseClipIndex(desired));
                if (next >= 0 && enterpriseClips[next] == desired)
                {
                    musicSource.Play();
                    enterpriseTrackStartedAt = Time.realtimeSinceStartup;
                }
                else if (next >= 0)
                {
                    enterpriseTrackIndex = next;
                    desired = enterpriseClips[next];
                }
            }
            // 2026-12-17 (Jesse, build #396): Men in Black
            // playlist advance — same shape as the Enterprise
            // advance above: Main Theme -> Closing Theme ->
            // loop back to Main Theme, only while the playlist
            // is the desired music, guarded by full track
            // length so pause / interruption can never skip a
            // track. If only one clip loaded, it loops in
            // place.
            if (!switchingMusic && desired != null
                && musicSource.clip == desired && IsMibClip(desired)
                && !musicSource.isPlaying
                && Time.realtimeSinceStartup - mibTrackStartedAt
                    >= desired.length - 1f)
            {
                int next = NextMibTrackIndex(MibClipIndex(desired));
                if (next >= 0 && mibClips[next] == desired)
                {
                    musicSource.Play();
                    mibTrackStartedAt = Time.realtimeSinceStartup;
                }
                else if (next >= 0)
                {
                    mibTrackIndex = next;
                    desired = mibClips[next];
                }
            }
            // 2026-12-17 (Jesse, build #396): Armageddon
            // playlist advance — same shape as the Men in
            // Black advance above: Theme from Armageddon ->
            // End-of-Movie Music -> loop back to Theme from
            // Armageddon, only while the playlist is the
            // desired music, guarded by full track length so
            // pause / interruption can never skip a track. If
            // only one clip loaded, it loops in place.
            if (!switchingMusic && desired != null
                && musicSource.clip == desired && IsArmageddonClip(desired)
                && !musicSource.isPlaying
                && Time.realtimeSinceStartup - armageddonTrackStartedAt
                    >= desired.length - 1f)
            {
                int next = NextArmageddonTrackIndex(ArmageddonClipIndex(desired));
                if (next >= 0 && armageddonClips[next] == desired)
                {
                    musicSource.Play();
                    armageddonTrackStartedAt = Time.realtimeSinceStartup;
                }
                else if (next >= 0)
                {
                    armageddonTrackIndex = next;
                    desired = armageddonClips[next];
                }
            }
            // 2026-12-20 (Jesse, build #445): X-Wing playlist
            // advance — same shape as the Armageddon advance
            // above with one track, so it loops in place,
            // only while the playlist is the desired music,
            // guarded by full track length so pause /
            // interruption can never skip it.
            if (!switchingMusic && desired != null
                && musicSource.clip == desired && IsStarWarsClip(desired)
                && !musicSource.isPlaying
                && Time.realtimeSinceStartup - starWarsTrackStartedAt
                    >= desired.length - 1f)
            {
                int next = NextStarWarsTrackIndex(StarWarsClipIndex(desired));
                if (next >= 0 && starWarsClips[next] == desired)
                {
                    musicSource.Play();
                    starWarsTrackStartedAt = Time.realtimeSinceStartup;
                }
                else if (next >= 0)
                {
                    starWarsTrackIndex = next;
                    desired = starWarsClips[next];
                }
            }
            // 2026-12-20 (Jesse, build #445): TIE Fighter
            // playlist advance — same shape as the X-Wing
            // advance above with one track, loops in place.
            if (!switchingMusic && desired != null
                && musicSource.clip == desired && IsImperialClip(desired)
                && !musicSource.isPlaying
                && Time.realtimeSinceStartup - imperialTrackStartedAt
                    >= desired.length - 1f)
            {
                int next = NextImperialTrackIndex(ImperialClipIndex(desired));
                if (next >= 0 && imperialClips[next] == desired)
                {
                    musicSource.Play();
                    imperialTrackStartedAt = Time.realtimeSinceStartup;
                }
                else if (next >= 0)
                {
                    imperialTrackIndex = next;
                    desired = imperialClips[next];
                }
            }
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
                    // Build #394: Dune playlist tracks play once
                    // (UpdateMusic advances); all else loops.
                    musicSource.loop = !IsPlaylistClip(desired);
                    duneTrackStartedAt = Time.realtimeSinceStartup;
                    strangerTrackStartedAt = Time.realtimeSinceStartup;
                    enterpriseTrackStartedAt = Time.realtimeSinceStartup;
                    mibTrackStartedAt = Time.realtimeSinceStartup;
                    armageddonTrackStartedAt = Time.realtimeSinceStartup;
                    starWarsTrackStartedAt = Time.realtimeSinceStartup;
                    imperialTrackStartedAt = Time.realtimeSinceStartup;
                    blackHoleIntroStartedAt = Time.realtimeSinceStartup;
                    musicSource.Play();
                    switchingMusic = false;
                }
                return;
            }
            // Build #402 (Jesse): gameplay music self-heal —
            // the menu track already had one; gameplay did
            // not, so a source stopped by an app switch (or
            // any audio interruption) stayed silent for the
            // rest of the session. If music should be playing
            // (musicPlaying, not pause-menu paused — both
            // guarded at the top — not mid-switch, desired
            // track loaded) and is not, restart it. Playlist
            // advance above runs first, so a track that ended
            // naturally still advances instead of restarting.
            if (!musicSource.isPlaying && desired != null
                && musicSource.clip == desired)
            {
                musicSource.UnPause();
                if (!musicSource.isPlaying)
                {
                    musicSource.Play();
                }
            }
            bool garageOpen = GarageUI.Instance != null && GarageUI.Instance.IsOpen;
            bool dialogueOpen = DialogueUI.IsDialogueOpen;
            bool battle = battleTimer > 0f;
            if (!battle && vehicle != null && RaiderSpawner.Instance != null)
            {
                battle = RaiderSpawner.Instance.AnyRaiderWithin(vehicle.transform.position, BattleRaiderRange);
            }
            // v613: GoF2 clips play louder and are not
            // garage-ducked as hard, so station/space tracks
            // are clearly audible (files measure mean -17 dB;
            // 0.18 duck buried them under hangar ambience).
            bool gof2Playing = IsGof2Clip(desired);
            float target = Mathf.Clamp01(((garageOpen || dialogueOpen)
                ? (gof2Playing ? MusicVolumeCruise : MusicVolumeDucked)
                : battle ? MusicVolumeBattle : MusicVolumeCruise)
                * GameplayMusicFactor()
                * (gof2Playing ? 2.6f : 1f));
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
            // 2026-12-04 (build #98): while a downloaded engine
            // loop is sounding, the synthesized hum stays silent —
            // the V8 / jet loop IS the engine sound now.
            if (vehicle != null && !menuShowing && !paused && !DialogueUI.IsDialogueOpen && !downloadedLoopActive)
            {
                EnsureEngine();
                float topSpeed = vehicle.Data != null && vehicle.Data.TopSpeed > 0.01f
                    ? vehicle.Data.TopSpeed : 38f;
                float speedRatio = Mathf.Clamp01(Mathf.Abs(vehicle.Speed) / topSpeed);
                // 2026-12-01 (Jesse): Options menu — the engine hum
                // rides the SFX channel, so the sound volume / mute
                // applies here too (muted → target 0 → paused below).
                targetVolume = (0.06f + 0.20f * speedRatio) * SfxFactor()
                    * CategoryFactor(vehicle.IsDiving
                        ? SoundCategory.WaterDiving
                        : vehicle.IsFlying
                            ? SoundCategory.Flying
                            : SoundCategory.Driving);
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
                // Build #402: UnPause first — a source the
                // system paused on backgrounding may not
                // restart from Play alone.
                engineSource.UnPause();
                if (!engineSource.isPlaying)
                {
                    engineSource.Play();
                }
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
            else if (!vehicle.IsFlying && prevFlying && !vehicle.IsDiving)
            {
                // 2026-12-04 (build #98): a landing is fly -> DRIVE,
                // not fly -> dive — entering a dive plays the splash,
                // not the landing roar.
                PlayLand();
            }
            if (vehicle.IsBoosting && !prevBoosting)
            {
                PlayBoostWhoosh();
            }
            prevFlying = vehicle.IsFlying;
            prevBoosting = vehicle.IsBoosting;
        }

        /// <summary>2026-12-04 (build #98, Jesse) / #106: the three
        /// downloaded engine loops, polled every frame like
        /// UpdateEngine. Driving loop: player, ground DRIVE mode,
        /// moving (|Speed| &gt; 0.5); flying loop: player, air mode,
        /// moving; diving loop (build #106): player, diving, moving
        /// in any direction — descending, ascending or horizontal
        /// swimming (Speed is the scalar rate in the move
        /// direction, so |Speed| covers vertical dives too). The
        /// conditions are disjoint on IsDiving / IsFlying, so the
        /// loops never play at the same time. All stop when parked,
        /// in space, in the mine, on the menu, or paused. Pitch
        /// follows speed like the engine hum; while any loop
        /// sounds, the synthesized hum is suppressed (see
        /// UpdateEngine / downloadedLoopActive).</summary>
        private void UpdateDriveFlyLoops(VehicleController vehicle, bool menuShowing, bool paused)
        {
            if (driveLoopSource == null || flyLoopSource == null || diveLoopSource == null)
            {
                downloadedLoopActive = false;
                return;
            }
            EnsureDownloadedSfx();
            bool wantDrive = false;
            bool wantFly = false;
            bool wantDive = false;
            float speedRatio = 0f;
            if (vehicle != null && vehicle.IsPlayerVehicle && !menuShowing && !paused
                && !DialogueUI.IsDialogueOpen
                && !JumpGateSystem.IsInSpace && !MineGateway.IsUnderground
                && Mathf.Abs(vehicle.Speed) > 0.5f)
            {
                float topSpeed = vehicle.Data != null && vehicle.Data.TopSpeed > 0.01f
                    ? vehicle.Data.TopSpeed : 38f;
                speedRatio = Mathf.Clamp01(Mathf.Abs(vehicle.Speed) / topSpeed);
                if (vehicle.IsDiving)
                {
                    wantDive = true;
                }
                else if (vehicle.IsFlying)
                {
                    wantFly = true;
                }
                else
                {
                    wantDrive = true;
                }
            }
            // A missing staged file silences that loop — and must
            // NOT silence the synth hum with it (the hum is the
            // fallback when a download is absent).
            bool driveActive = wantDrive && muscleDriveLoopClip != null;
            bool flyActive = wantFly && jetFlyLoopClip != null;
            bool diveActive = wantDive && diveLoopClip != null;
            downloadedLoopActive = driveActive || flyActive || diveActive;
            UpdateLoopSource(driveLoopSource, muscleDriveLoopClip, driveActive,
                (0.10f + 0.30f * speedRatio) * SfxFactor()
                    * CategoryFactor(SoundCategory.Driving), 0.80f + 0.60f * speedRatio);
            UpdateLoopSource(flyLoopSource, jetFlyLoopClip, flyActive,
                (0.08f + 0.22f * speedRatio) * SfxFactor()
                    * CategoryFactor(SoundCategory.Flying), 0.90f + 0.40f * speedRatio);
            UpdateLoopSource(diveLoopSource, diveLoopClip, diveActive,
                (0.10f + 0.30f * speedRatio) * SfxFactor()
                    * CategoryFactor(SoundCategory.WaterDiving), 0.85f + 0.50f * speedRatio);
        }

        /// <summary>2026-12-13 (build #383, Jesse): the Ecto-1
        /// siren — looped SFX while the built-in Ecto-1 is the
        /// player vehicle and moving (|Speed| &gt; 0.5, driving
        /// or flying); stops when parked, swapped out, paused,
        /// in dialogue, or on the main menu (no menu SFX).
        /// Same UpdateLoopSource shape as the engine loops;
        /// volume follows the SFX channel.</summary>
        private void UpdateEcto1Siren(VehicleController vehicle, bool menuShowing, bool paused)
        {
            if (ecto1SirenSource == null)
            {
                return;
            }
            EnsureDownloadedSfx();
            bool active = vehicle != null && vehicle.IsPlayerVehicle
                && vehicle.Data != null && vehicle.Data.Id == VehicleId.Ecto1
                && ModManager.SelectedDef == null
                && !menuShowing && !paused
                && !DialogueUI.IsDialogueOpen
                && Mathf.Abs(vehicle.Speed) > 0.5f;
            UpdateLoopSource(ecto1SirenSource, ecto1SirenClip, active,
                0.35f * SfxFactor()
                    * CategoryFactor(SoundCategory.SpecialFx), 1.0f);
        }

        /// <summary>2026-12-04 (build #106, Jesse): the sonar ping
        /// timer — one ping every SonarPingIntervalSeconds while
        /// the player is diving. Fires whether the player is moving
        /// or parked underwater (a sub at rest still pings); stops
        /// the moment the player surfaces, flies or drives. The
        /// timer is not reset on surfacing, so the first ping after
        /// a new dive comes promptly. Polled from Update, next to
        /// UpdateDriveFlyLoops.</summary>
        private void UpdateSonarPing(VehicleController vehicle, bool menuShowing, bool paused)
        {
            if (vehicle == null || !vehicle.IsPlayerVehicle || menuShowing || paused
                || DialogueUI.IsDialogueOpen || !vehicle.IsDiving
                || JumpGateSystem.IsInSpace || MineGateway.IsUnderground)
            {
                return;
            }
            if (Time.time - lastSonarPingTime >= SonarPingIntervalSeconds)
            {
                lastSonarPingTime = Time.time;
                PlaySonarPing();
            }
        }

        /// <summary>One looping source's per-frame target (same
        /// shape as UpdateEngine's hum: lerp volume + pitch toward
        /// the target, Pause when the target is ~0).</summary>
        private void UpdateLoopSource(AudioSource source, AudioClip clip, bool active, float targetVolume, float targetPitch)
        {
            if (!active || clip == null)
            {
                if (source.isPlaying)
                {
                    source.Pause();
                }
                source.volume = 0f;
                return;
            }
            if (source.clip != clip)
            {
                source.clip = clip;
            }
            if (!source.isPlaying)
            {
                // Build #402: UnPause first — see UpdateEngine.
                source.UnPause();
                if (!source.isPlaying)
                {
                    source.Play();
                }
            }
            float k = Time.deltaTime > 0f ? 1f - Mathf.Exp(-6f * Time.deltaTime) : 1f;
            source.volume = Mathf.Lerp(source.volume, targetVolume, k);
            source.pitch = Mathf.Lerp(source.pitch, targetPitch, k);
        }

        /// <summary>2026-12-04 (build #98, Jesse): polled rising
        /// edges for the BRAKE press and the start-of-driving
        /// transition (same shape as UpdateFlyBoostEdges).
        /// BRAKE squeal: ground driving + moving only (a tire
        /// squeal has no business in the air or underwater).
        /// Muscle start: speed crosses 0.5 m/s upward while ground
        /// driving — covers starting from a stop and drive-mode
        /// entry at low speed; a fly-&gt;drive landing at speed plays
        /// the landing roar instead, not the crank. 8 s cooldown so
        /// stop-and-go traffic does not spam the crank.</summary>
        private void UpdateBuild98Edges(VehicleController vehicle, bool menuShowing, bool paused)
        {
            if (vehicle == null || !vehicle.IsPlayerVehicle)
            {
                prevBrake = false;
                prevDrivingMoving = false;
                return;
            }
            bool groundDriving = !vehicle.IsFlying && !vehicle.IsDiving
                && !JumpGateSystem.IsInSpace && !MineGateway.IsUnderground;
            // BRAKE press (rising edge), ground + moving.
            bool brakeHeld = InputProvider.Brake;
            if (brakeHeld && !prevBrake && !menuShowing && !paused
                && groundDriving && Mathf.Abs(vehicle.Speed) > 0.5f)
            {
                PlayBrake();
            }
            prevBrake = brakeHeld;
            // Start of driving (speed rising edge), ground + cooldown.
            bool moving = Mathf.Abs(vehicle.Speed) > 0.5f;
            if (moving && !prevDrivingMoving && !menuShowing && !paused
                && groundDriving && Time.time - lastMuscleStartTime > 8f)
            {
                lastMuscleStartTime = Time.time;
                PlayMuscleStart();
            }
            prevDrivingMoving = moving;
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

        /// <summary>
        /// 2026-12-01 (Jesse): per-mod background music. Returns the
        /// mod's loaded music clip, or null when the mod has none,
        /// the load is still in flight, or the load failed. Starts
        /// the async runtime load on first need — mods live on the
        /// device's filesystem, not in Resources, so the clip comes
        /// from a file:// UnityWebRequest (see LoadModMusic). The
        /// clip plays through musicSource, so it loops like every
        /// other vehicle track. Failed loads are never retried.
        /// </summary>
        private AudioClip ModMusicClip(ModVehicleDef def)
        {
            if (def == null || string.IsNullOrEmpty(def.MusicPath))
            {
                return null;
            }
            if (def.MusicClip != null)
            {
                return def.MusicClip;
            }
            if (def.MusicLoadFailed || def.MusicLoadStarted)
            {
                return null;
            }
            AudioType audioType = ModManager.AudioTypeForMusicFile(def.MusicPath);
            if (audioType == AudioType.UNKNOWN)
            {
                def.MusicLoadFailed = true;
                Debug.LogWarning("[AudioManager] Mod '" + def.Id + "' music has an unsupported audio format: " + def.MusicPath);
                return null;
            }
            def.MusicLoadStarted = true;
            StartCoroutine(LoadModMusic(def, audioType));
            return null;
        }

        private IEnumerator LoadModMusic(ModVehicleDef def, AudioType audioType)
        {
            string url = new Uri(def.MusicPath).AbsoluteUri;
            using (UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(url, audioType))
            {
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    def.MusicLoadFailed = true;
                    Debug.LogWarning("[AudioManager] Mod '" + def.Id + "' music failed to load: " + request.error);
                }
                else
                {
                    AudioClip clip = DownloadHandlerAudioClip.GetContent(request);
                    if (clip == null)
                    {
                        def.MusicLoadFailed = true;
                        Debug.LogWarning("[AudioManager] Mod '" + def.Id + "' music decoded to nothing: " + def.MusicPath);
                    }
                    else
                    {
                        def.MusicClip = clip;
                    }
                }
            }
            def.MusicLoadStarted = false;
        }

        /// <summary>Which track the player should hear right now:
        /// the medley only while driving the 1989 Batmobile or the
        /// 1989 Batwing (built-in vehicles, no mod vehicle selected);
        /// the Dark Knight medley only while driving the built-in
        /// TDKR THE BAT (no mod vehicle selected);
        /// the Batman Forever
        /// fanfare whenever the Batman Forever Batwing mod vehicle
        /// is equipped (flying or driving — it loops and never swaps
        /// back on landing); the Back to the Future theme whenever
        /// the built-in DeLorean is equipped (driving or flying —
        /// it loops and never swaps back); the Magic School Bus theme
        /// whenever the built-in Magic School Bus is equipped
        /// (driving or flying — it loops and never swaps back); the
        /// seaQuest DSV opening theme whenever the built-in SeaQuest
        /// submarine is equipped (driving or diving — it loops and
        /// never swaps back); a
        /// mod vehicle's own music file (mod.json "music", 2026-12-01)
        /// whenever a mod with one is equipped — it wins over the
        /// Batwing fanfare rule; the synthesized cyberpunk loop for
        /// every other vehicle — including mod vehicles without
        /// music and every future garage vehicle, since the checks
        /// are "is this the Batmobile / the Batwing / TDKR THE BAT /
        /// the DeLorean / the Magic School Bus / the SeaQuest / a mod
        /// with music" rather than a
        /// list. The synthesized battle loop is the fallback if the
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
        /// <summary>2026-12-23 (Jesse, build #511): true while
        /// docked at a Terran or Midorian (Mido) SPACE station —
        /// the garage/station screen is open, the player is in
        /// space (JumpGateSystem.IsInSpace, so ground hangars,
        /// sky stations and water stations never count), and
        /// the station town's faction (GarageStock.KindForTown,
        /// the same faction routing garage stock uses) is
        /// Terran or Midorian. The Kaamo Club station is
        /// excluded (Jewel's call, flagged for Jesse).</summary>
        private static bool AtTerranOrMidoSpaceStation()
        {
            if (!JumpGateSystem.IsInSpace)
            {
                return false;
            }
            GarageUI garage = GarageUI.Instance;
            if (garage == null || !garage.IsOpen)
            {
                return false;
            }
            TownId town = garage.CurrentGarageTown;
            if (town == TownId.KaamoJackpot)
            {
                return false;
            }
            GarageStock.StockKind kind = GarageStock.KindForTown(town);
            return kind == GarageStock.StockKind.Terran
                || kind == GarageStock.StockKind.Midorian;
        }

        private AudioClip HangarFactionClip()
        {
            GarageUI garage = GarageUI.Instance;
            if (garage == null || !garage.IsOpen)
            {
                return null;
            }
            TownId town = garage.CurrentGarageTown;
            // 2026-12-28 (Jesse, v593): Valkyrie hangar plays
            // GoF2 Station_Valkyrie.
            if (WorldData.WorldOf(town) == WorldId.Valkyrie)
                return Gof2FactionClip("Station_Valkyrie");
            // v640: a pirate hangar uses pirate (Midorian)
            // hangar music wherever it sits; other hangars use
            // their town world's faction.
            string townName = town.ToString();
            string kind = town == TownId.KaamoJackpot
                ? "Nivelian"
                : (townName.Contains("Pirate")
                    || townName.Contains("Outlaw"))
                    ? "Midorian"
                    : MusicFactionKind(WorldData.WorldOf(town));
            switch (kind)
            {
                case "Terran":
                case "Colonial": return Gof2FactionClip("Station_Terraner");
                case "Nivelian": return Gof2FactionClip("Station_Nivelianer");
                case "Midorian": return Gof2FactionClip("Station_Midorianer");
                case "Vossk": return Gof2FactionClip("Station_Vossk");
                default:
                    // 2026-12-28 (Jesse, v592): races with no
                    // GoF2 hangar-music match use his own AI
                    // space hangar music, "Station Quiet".
                    if (stationQuietClip == null)
                        stationQuietClip = Resources.Load<AudioClip>(
                            "Audio/StationQuiet");
                    return stationQuietClip;
            }
        }


        // v657 (Jesse): pirate battle music — GoF2's pirate
        // battle track is Space_Battle_Full (no pirate-named
        // battle cue in FMOD_GOF2_MUSIC; battle cues are
        // Low/Medium/Full/Void). True while a pirate space
        // incursion is live, a hostile pirate ship is within
        // 650 m, or a ground raider (Pirates faction) is
        // within BattleRaiderRange. Cached 0.5 s so the
        // every-frame DesiredMusicClip poll never scans the
        // NPC list per frame (v652/v653 FPS work).
        private bool pirateBattleCached;
        private float pirateBattleNextCheckAt;

        private bool PirateBattleActive()
        {
            if (VoidIncursion.PirateIncursionActive)
            {
                return true;
            }
            float now = Time.time;
            if (now < pirateBattleNextCheckAt)
            {
                return pirateBattleCached;
            }
            pirateBattleNextCheckAt = now + 0.5f;
            pirateBattleCached = false;
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null)
            {
                return false;
            }
            Vector3 player = gm.PlayerVehicle.transform.position;
            if (RaiderSpawner.Instance != null
                && RaiderSpawner.Instance.AnyRaiderWithin(
                    player, BattleRaiderRange))
            {
                pirateBattleCached = true;
                return true;
            }
            List<NpcAI> live = NpcSpawner.GetAllLiveNpcs();
            float rangeSq = 650f * 650f;
            for (int i = 0; i < live.Count; i++)
            {
                NpcAI npc = live[i];
                if (npc == null || npc.Faction != FactionId.Pirates
                    || !npc.IsHostile
                    || npc.CurrentState == NpcState.Dead)
                {
                    continue;
                }
                if ((npc.transform.position - player).sqrMagnitude
                    <= rangeSq)
                {
                    pirateBattleCached = true;
                    break;
                }
            }
            return pirateBattleCached;
        }

        // v662 (Jesse): neutral pirates nearby play the
        // normal Midorian GoF2 track (Space_Midorianer);
        // pirate battle music (Space_Battle_Full above) is
        // hostile/incursion only. Cached 0.5 s like the
        // pirate-battle scan; same 650 m range (Jewel's
        // call, mirroring v657).
        private bool neutralPirateCached;
        private float neutralPirateNextCheckAt;

        private bool NeutralPirateNearby()
        {
            float now = Time.time;
            if (now < neutralPirateNextCheckAt)
            {
                return neutralPirateCached;
            }
            neutralPirateNextCheckAt = now + 0.5f;
            neutralPirateCached = false;
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null)
            {
                return false;
            }
            Vector3 player = gm.PlayerVehicle.transform.position;
            List<NpcAI> live = NpcSpawner.GetAllLiveNpcs();
            float rangeSq = 650f * 650f;
            for (int i = 0; i < live.Count; i++)
            {
                NpcAI npc = live[i];
                if (npc == null || npc.Faction != FactionId.Pirates
                    || npc.IsHostile
                    || npc.CurrentState == NpcState.Dead)
                {
                    continue;
                }
                if ((npc.transform.position - player).sqrMagnitude
                    <= rangeSq)
                {
                    neutralPirateCached = true;
                    break;
                }
            }
            return neutralPirateCached;
        }

        private AudioClip DesiredMusicClip()
        {
            // v659: outside the Black Hole system the intro
            // re-arms, so the next entry plays it again
            // before the main theme.
            if (GameManager.CurrentWorld != WorldId.BlackHole)
            {
                blackHoleIntroPlayed = false;
            }
            // 2026-12-23 (Jesse, build #511): docked at a
            // Terran or Midorian (Mido) space station, his
            // "Station Quiet" track is the station music —
            // first statement, before the game-default choice
            // and every vehicle rule, because the station is
            // the place the player is in. Undocking (garage
            // closes) drops this branch and the crossfade in
            // UpdateMusic returns to the normal track. If the
            // clip is missing, fall through to the normal
            // rules (the UpdateMusic retry names it in the log).
            // 2026-12-28 (Jesse): docked hangar music is the
            // GoF2 station track for the hangar's faction
            // (Terran/Nivelian/Midorian; Kaamo -> Nivelian,
            // Pirate -> Midorian). Wins over vehicle/world
            // music while the hangar is open, like Station
            // Quiet did; factions with no GoF2 station track
            // (Void, Vossk, others) keep the normal rules.
            AudioClip hangarClip = HangarFactionClip();
            if (hangarClip != null)
            {
                return hangarClip;
            }
            // 2026-12-28 (Jesse, v592): Independence Day
            // battle music during an Unknown Alien (alien
            // fighter) incursion, and the Independence Day
            // main theme in the Black Hole system. Both win
            // over vehicle/world music while they apply.
            if (VoidIncursion.AlienIncursionActive)
            {
                AudioClip battle = Id4BattleClip();
                if (battle != null) return battle;
            }
            if (GameManager.CurrentWorld == WorldId.BlackHole)
            {
                // v659 (Jesse): intro first, then the main
                // theme. If the intro clip is missing, fall
                // straight to the main theme as before.
                if (!blackHoleIntroPlayed)
                {
                    AudioClip intro = Id4IntroClip();
                    if (intro != null) return intro;
                }
                AudioClip main = Id4MainClip();
                if (main != null) return main;
            }
            // v657 (Jesse): pirate battle music for ALL
            // pirate battles, pirate incursions included —
            // Space_Battle_Full wins over faction/world and
            // vehicle music while pirates are fighting the
            // player (hangar, alien incursion and Black Hole
            // above still win; Void/Void Boss/Stranger/Dune
            // specials keep theirs).
            {
                WorldId pw = GameManager.CurrentWorld;
                if (pw != WorldId.Void && pw != WorldId.VoidBoss
                    && pw != WorldId.BlackHole
                    && pw != WorldId.StrangerThings
                    && !IsDuneWorld() && PirateBattleActive())
                {
                    AudioClip pirateBattle =
                        Gof2FactionClip("Space_Battle_Full");
                    if (pirateBattle != null) return pirateBattle;
                }
                // v662 (Jesse): neutral pirates nearby ->
                // normal Midorian music. After the hostile/
                // incursion branch above, so pirate battle
                // music stays hostile/incursion only; this
                // also keeps the generic battleTimer path in
                // WorldDefaultMusicClip from playing
                // Space_Battle_Full around neutral pirates.
                // Same special-world exclusions as pirate
                // battle (hangar/alien incursion/Black Hole
                // above still win).
                if (pw != WorldId.Void && pw != WorldId.VoidBoss
                    && pw != WorldId.BlackHole
                    && pw != WorldId.StrangerThings
                    && !IsDuneWorld() && NeutralPirateNearby())
                {
                    AudioClip neutralPirate =
                        Gof2FactionClip("Space_Midorianer");
                    if (neutralPirate != null) return neutralPirate;
                }
            }
            // v615 (Jesse): vehicle music wins over game
            // music when vehicle music is selected. GoF2
            // faction space music is the world default
            // (WorldDefaultMusicClip): it plays under the
            // game-default choice below, and in the normal
            // tail when the vehicle has no track of its own.
            // Hangar station tracks above still win docked.
            // 2026-12-06 (Jesse, build #177): the Options "game
            // default" music choice — when the player picks it,
            // vehicle tracks (built-in and per-mod) never override
            // the world's default music; the world track plays
            // instead. First statement, before every vehicle rule,
            // so no vehicle rule can win while it is on. Off (the
            // default) the method below runs exactly as today.
            // v644 (Jesse): GoF2 faction music still inaudible.
            // Root cause: it was only the world DEFAULT, so any
            // vehicle with its own track (Batmobile/Batwing
            // medleys etc.) always won in faction space, and
            // the faction track was never reached. His rule:
            // faction space music in all faction space areas,
            // hangar music in all hangars (above). So in SPACE
            // the world/faction track wins over vehicle music;
            // on planet surface/sky vehicle music still wins
            // when selected (v615). Special worlds (Stranger,
            // Dune, Void, Valkyrie) keep theirs via
            // WorldDefaultMusicClip.
            if (JumpGateSystem.IsInSpace)
            {
                return WorldDefaultMusicClip();
            }
            if (MusicGameDefault)
            {
                return WorldDefaultMusicClip();
            }
            GameManager gameManager = GameManager.Instance;
            bool isBatmobile = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.Batmobile
                && ModManager.SelectedDef == null;
            // 2026-12-01 (Jesse): the 1989 Batwing plays the same
            // track as the 1989 Batmobile — the Batman 1989 Battle
            // Medley. Built-in only (Batwing1989 = 255), same
            // SelectedDef == null guard as the Batmobile, so a mod
            // vehicle never matches it here; per-mod music (checked
            // below) still wins for an imported 1989 Batwing mod.
            bool isBatwing1989 = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.Batwing1989
                && ModManager.SelectedDef == null;
            if (isBatmobile || isBatwing1989)
            {
                return medleyClip != null ? medleyClip : battleClip;
            }
            // 2026-12-02 (Jesse, build #52): TDKR THE BAT plays the
            // Dark Knight medley — the same Batman Begins & Dark
            // Knight medley clip the Tumbler uses (build #51 stages
            // the file and owns the darkKnightMedleyClip field + load;
            // this branch only selects it). Built-in only
            // (BatwingTDKR = 253), same SelectedDef == null guard as
            // the Batmobile, so a mod vehicle never matches it here;
            // per-mod music (checked below) still wins for a mod.
            // Same fallback as the 1989 medley rule: the synthesized
            // battle loop if the medley file is missing.
            bool isBatwingTDKR = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.BatwingTDKR
                && ModManager.SelectedDef == null;
            if (isBatwingTDKR)
            {
                return darkKnightMedleyClip != null ? darkKnightMedleyClip : battleClip;
            }
            // 2026-12-02 (Jesse, build #53): the Batpod plays the
            // Dark Knight medley — the same Batman Begins & Dark
            // Knight medley clip the Tumbler and TDKR THE BAT use
            // (build #51 stages the file and owns the
            // darkKnightMedleyClip field + load; this branch only
            // selects it). Built-in only (Batpod = 297), same
            // SelectedDef == null guard as the Batmobile, so a mod
            // vehicle never matches it here; per-mod music (checked
            // below) still wins for a mod. Same fallback as the
            // 1989 medley rule: the synthesized battle loop if the
            // medley file is missing.
            bool isBatpod = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.Batpod
                && ModManager.SelectedDef == null;
            if (isBatpod)
            {
                return darkKnightMedleyClip != null ? darkKnightMedleyClip : battleClip;
            }
            // 2026-12-02 (Jesse, build #54): the second Tumbler
            // ("Dark Knight Tumbler II") plays the Dark Knight
            // medley — the same Batman Begins & Dark Knight medley
            // clip the first Tumbler, TDKR THE BAT and the Batpod
            // use (build #51 stages the file and owns the
            // darkKnightMedleyClip field + load; this branch only
            // selects it). Built-in only (TumblerRigged = 298),
            // same SelectedDef == null guard as the Batmobile, so a
            // mod vehicle never matches it here; per-mod music
            // (checked below) still wins for a mod. Same fallback
            // as the 1989 medley rule: the synthesized battle loop
            // if the medley file is missing.
            bool isTumblerRigged = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.TumblerRigged
                && ModManager.SelectedDef == null;
            if (isTumblerRigged)
            {
                return darkKnightMedleyClip != null ? darkKnightMedleyClip : battleClip;
            }
            // 2026-12-03 (Jesse, build #56): the fourth Tumbler
            // ("Tumbler + Canon") plays the Dark Knight medley —
            // the same Batman Begins & Dark Knight medley clip the
            // first Tumbler, second Tumbler, TDKR THE BAT and the
            // Batpod use (build #51 stages the file and owns the
            // darkKnightMedleyClip field + load; this branch only
            // selects it). Built-in only (TumblerCanon = 300),
            // same SelectedDef == null guard as the Batmobile, so a
            // mod vehicle never matches it here; per-mod music
            // (checked below) still wins for a mod. Same fallback
            // as the 1989 medley rule: the synthesized battle loop
            // if the medley file is missing.
            bool isTumblerCanon = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.TumblerCanon
                && ModManager.SelectedDef == null;
            if (isTumblerCanon)
            {
                return darkKnightMedleyClip != null ? darkKnightMedleyClip : battleClip;
            }
            // 2026-12-03 (Jesse, build #55): the third Tumbler
            // ("Tumbler + Tank Tracks") plays the Dark Knight
            // medley — the same Batman Begins & Dark Knight medley
            // clip the first Tumbler, second Tumbler, Tumbler +
            // Canon, TDKR THE BAT and the Batpod use (build #51
            // stages the file and owns the darkKnightMedleyClip
            // field + load; this branch only selects it). Built-in
            // only (TumblerTracks = 299), same SelectedDef == null
            // guard as the Batmobile, so a mod vehicle never
            // matches it here; per-mod music (checked below) still
            // wins for a mod. Same fallback as the 1989 medley
            // rule: the synthesized battle loop if the medley file
            // is missing.
            bool isTumblerTracks = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.TumblerTracks
                && ModManager.SelectedDef == null;
            if (isTumblerTracks)
            {
                return darkKnightMedleyClip != null ? darkKnightMedleyClip : battleClip;
            }
            // 2026-11-29 (Jesse): the Batman Forever fanfare whenever
            // the Batman Forever Batwing is equipped — flying or
            // driving. It loops and never swaps back to the cyberpunk
            // loop on landing (changed 2026-11-29 per Jesse).
            ModVehicleDef selectedMod = ModManager.SelectedDef;
            // 2026-12-01 (Jesse): per-mod background music — a mod
            // that carries its own music file (mod.json "music")
            // plays it, looped, while equipped. An explicit music
            // file is the user's choice, so it wins over the
            // Batwing-name fanfare rule below; a mod with no music
            // (or one still loading / failed) falls through to the
            // existing rules. While the clip loads, the fallback
            // track below keeps playing and the mod track swaps in
            // through the normal crossfade once loaded.
            if (selectedMod != null && !string.IsNullOrEmpty(selectedMod.MusicPath))
            {
                AudioClip modClip = ModMusicClip(selectedMod);
                if (modClip != null)
                {
                    return modClip;
                }
            }
            if (selectedMod != null
                && selectedMod.Name == "BATMAN FOREVER BATWING")
            {
                return fanfareClip != null ? fanfareClip : DefaultMusicClip();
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
                return bttfClip != null ? bttfClip : DefaultMusicClip();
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
                return msbClip != null ? msbClip : DefaultMusicClip();
            }
            // 2026-12-01 (Jesse): the seaQuest DSV opening theme
            // whenever the built-in SeaQuest submarine is equipped —
            // driving or diving. It loops and never swaps back to the
            // default track (same stay-rule as the Batwing fanfare
            // and the DeLorean theme). Exact VehicleId match, and
            // per-mod music (checked above) still wins over it.
            bool isSeaQuest = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.SeaQuest
                && ModManager.SelectedDef == null;
            if (isSeaQuest)
            {
                return seaQuestClip != null ? seaQuestClip : DefaultMusicClip();
            }
            // 2026-12-02 (Jesse, build #51): the Batman Begins &
            // Dark Knight Medley whenever the built-in Dark Knight
            // Tumbler is equipped — driving or flying. It loops and
            // never swaps back to the default track (same stay-rule
            // as the Batwing fanfare and the DeLorean theme). Exact
            // VehicleId match, and per-mod music (checked above)
            // still wins over it. Fallback is the synthesized battle
            // loop, same as the 1989 medley rule. The TDKR Bat
            // (build #52) returns this same clip from its own rule.
            bool isTumbler = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.Tumbler
                && ModManager.SelectedDef == null;
            if (isTumbler)
            {
                return darkKnightMedleyClip != null ? darkKnightMedleyClip : battleClip;
            }
            // 2026-12-10 (Jesse, build #323): the RoboCop (1987)
            // theme whenever the built-in RoboCop Car is equipped —
            // driving or flying. It loops and never swaps back to
            // the default track (same stay-rule as the Batwing
            // fanfare and the DeLorean theme). Exact VehicleId
            // match, and per-mod music (checked above) still wins
            // over it. Fallback is the synthesized battle loop,
            // same as the 1989 medley rule.
            bool isRoboCopCar = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.RoboCopCar
                && ModManager.SelectedDef == null;
            if (isRoboCopCar)
            {
                return robocopClip != null ? robocopClip : battleClip;
            }
            // 2026-12-12 (Jesse, build #372): the "Iron Man"
            // tribute whenever the built-in Iron Man vehicle is
            // equipped — flying, driving or diving. It loops and
            // never swaps back to the default track (same
            // stay-rule as the Batwing fanfare and the DeLorean
            // theme). Exact VehicleId match, and per-mod music
            // (checked above) still wins over it. Fallback is the
            // synthesized battle loop, same as the RoboCop rule.
            bool isIronMan = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.IronMan
                && ModManager.SelectedDef == null;
            if (isIronMan)
            {
                return ironManClip != null ? ironManClip : battleClip;
            }
            // 2026-12-13 (Jesse, build #383): "Ghostbusters" by
            // Ray Parker Jr. whenever the built-in Ecto-1 is
            // equipped — driving or flying. It loops and never
            // swaps back to the default track (same stay-rule
            // as the Batwing fanfare and the DeLorean theme).
            // Exact VehicleId match, and per-mod music (checked
            // above) still wins over it. Fallback is the
            // synthesized battle loop, same as the Iron Man rule.
            bool isEcto1 = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.Ecto1
                && ModManager.SelectedDef == null;
            if (isEcto1)
            {
                return ghostbustersClip != null ? ghostbustersClip : battleClip;
            }
            // 2026-12-17 (Jesse, build #396): the Star Trek:
            // The Original Series two-track playlist whenever
            // the built-in U.S.S. Enterprise NCC-1701 is
            // equipped — flying or driving. Tracks play in
            // Jesse's order (Original Series Main Title, then
            // Main Title and Closing Theme) and loop both in
            // that order (advance in UpdateMusic). Exact
            // VehicleId match, and per-mod music (checked
            // above) still wins over it. Fallback is the
            // synthesized battle loop, same as the Ecto-1 rule.
            bool isEnterprise = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.EnterpriseNCC1701
                && ModManager.SelectedDef == null;
            if (isEnterprise)
            {
                AudioClip enterpriseClip = EnterprisePlaylistClip();
                return enterpriseClip != null ? enterpriseClip : battleClip;
            }
            // 2026-12-17 (Jesse, build #396): the Men in Black
            // two-track playlist whenever the built-in Men in
            // Black Flying Car is equipped — flying or
            // driving. Tracks play in Jesse's order (Main
            // Theme, then Closing Theme) and loop both in
            // that order (advance in UpdateMusic). Exact
            // VehicleId match, and per-mod music (checked
            // above) still wins over it. Fallback is the
            // synthesized battle loop, same as the Ecto-1 rule.
            bool isMib = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.MenInBlackFlyingCar
                && ModManager.SelectedDef == null;
            if (isMib)
            {
                AudioClip mibClip = MibPlaylistClip();
                return mibClip != null ? mibClip : battleClip;
            }
            // 2026-12-17 (Jesse, build #396): the Armageddon
            // two-track playlist whenever the built-in
            // Armageddon Shuttle is equipped — flying or
            // driving. Tracks play in Jesse's order (Theme
            // from Armageddon, then End-of-Movie Music) and
            // loop both in that order (advance in
            // UpdateMusic). Exact VehicleId match, and
            // per-mod music (checked above) still wins over
            // it. Fallback is the synthesized battle loop,
            // same as the Ecto-1 rule.
            bool isArmageddon = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.ArmageddonShuttle
                && ModManager.SelectedDef == null;
            if (isArmageddon)
            {
                AudioClip armageddonClip = ArmageddonPlaylistClip();
                return armageddonClip != null ? armageddonClip : battleClip;
            }
            // 2026-12-20 (Jesse, build #445): the Star Wars:
            // A New Hope Main Title one-track playlist
            // whenever the built-in X-Wing T-65B is equipped
            // — flying or driving, looping (advance in
            // UpdateMusic). Exact VehicleId match, and
            // per-mod music (checked above) still wins over
            // it; world music below never overrides it, and
            // the main menu (above) never plays it. Fallback
            // is the synthesized battle loop, same as the
            // Armageddon rule.
            bool isStarWars = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.XWingT65B
                && ModManager.SelectedDef == null;
            if (isStarWars)
            {
                AudioClip starWarsClip = StarWarsPlaylistClip();
                return starWarsClip != null ? starWarsClip : battleClip;
            }
            // 2026-12-20 (Jesse, build #445): the Imperial
            // March one-track playlist whenever the built-in
            // TIE Fighter is equipped — flying or driving,
            // looping (advance in UpdateMusic). Exact
            // VehicleId match, per-mod music still wins,
            // world music never overrides it, main menu
            // never plays it. Fallback battle loop.
            bool isImperial = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.TieFighter
                && ModManager.SelectedDef == null;
            if (isImperial)
            {
                AudioClip imperialClip = ImperialPlaylistClip();
                return imperialClip != null ? imperialClip : battleClip;
            }
            // 2026-12-17 (Jesse, build #400): the TMNT theme
            // whenever the built-in Turtle Van is equipped —
            // driving or flying, looped, never on the main menu
            // (menu track wins above). Exact VehicleId match,
            // per-mod music still wins. Fallback battle loop.
            bool isTmnt = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.TmntTurtleVan
                && ModManager.SelectedDef == null;
            if (isTmnt)
            {
                return tmntClip != null ? tmntClip : battleClip;
            }
            // 2026-12-17 (Jesse, build #400): Optimus slot —
            // Transformers G1 intro/outro looped while equipped,
            // never on the main menu (menu track wins above).
            // Exact VehicleId match, per-mod music still wins.
            bool isOptimus = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.OptimusPrimeG1
                && ModManager.SelectedDef == null;
            if (isOptimus)
            {
                return optimusClip != null ? optimusClip : battleClip;
            }
            // 2026-12-17 (Jesse, build #400): Arrival to Earth
            // looped while the movie Optimus rig is equipped,
            // never on the main menu (menu track wins above).
            // Exact VehicleId match, per-mod music still wins.
            bool isOptimusMovie = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.OptimusPrimeMovie
                && ModManager.SelectedDef == null;
            if (isOptimusMovie)
            {
                return optimusMovieClip != null ? optimusMovieClip : battleClip;
            }
            // 2026-12-17 (Jesse, build #400): Bumblebee looped
            // while either Bumblebee Camaro is equipped, never on
            // the main menu (menu track wins above). Exact
            // VehicleId match, per-mod music still wins.
            bool isBumblebee = gameManager != null
                && (gameManager.CurrentVehicle == VehicleId.BumblebeeClassicCamaro
                    || gameManager.CurrentVehicle == VehicleId.BumblebeeModernCamaro)
                && ModManager.SelectedDef == null;
            if (isBumblebee)
            {
                return bumblebeeClip != null ? bumblebeeClip : battleClip;
            }
            // 2026-12-17 (Jesse, build #401): Knight Rider main
            // title looped while KITT is equipped, never on the
            // main menu (menu track wins above). Exact VehicleId
            // match, per-mod music still wins.
            bool isKnightRider = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.KnightRiderKitt
                && ModManager.SelectedDef == null;
            if (isKnightRider)
            {
                return knightRiderClip != null ? knightRiderClip : battleClip;
            }
            // 2026-12-17 (Jesse, build #401): Green Hornet main
            // theme looped while the Green Hornet Car is
            // equipped, never on the main menu.
            bool isGreenHornet = gameManager != null
                && gameManager.CurrentVehicle == VehicleId.GreenHornetCar
                && ModManager.SelectedDef == null;
            if (isGreenHornet)
            {
                return greenHornetClip != null ? greenHornetClip : battleClip;
            }
            // 2026-12-05 (Jesse, build #119; precedence flipped
            // 2026-12-05 per Jesse — "Yes vehicle music wins"):
            // the Vossk homeworld has its own music — "Methodic
            // Hum" (made with Suno, supplied by Jesse). It plays
            // only when no vehicle track applies — i.e. it replaces
            // the default track while the player is in Vossk.
            // Every vehicle rule above (built-in tracks and
            // per-mod music) wins over it. If the file is missing,
            // fall through to the default track.
            // GameManager.CurrentWorld is the canonical world state
            // (set by the jump gate on arrival, respawn and save
            // load) — the same check NpcSpawner / WorldMapUI /
            // JumpGateSystem use.
            return WorldDefaultMusicClip();
        }

        /// <summary>2026-12-06 (Jesse, build #177): the world's
        /// default music — the track that plays when no vehicle
        /// track applies (this method is DesiredMusicClip's tail),
        /// and the track the "game default" music choice plays even
        /// when the vehicle has its own track (the branch at
        /// DesiredMusicClip's head). Vossk: "Methodic Hum" (#119).
        /// Void: "The Hive's Will", planet vs space by
        /// JumpGateSystem.IsInSpace (#150). Mars: "Red Planet
        /// Whispers" (#277). Terran while diving: "Deep Blue
        /// Discovery" (#277). Terran on land (and any missing
        /// world track): the default gameplay track.</summary>
        private AudioClip WorldDefaultMusicClip()
        {
            // 2026-12-15 (Jesse, build #394): the Dune System's
            // music is his four-track Dune (1984) playlist in
            // screenshot order (see the header comment). It
            // plays on every Dune planet and in Dune space —
            // CurrentWorld is the Dune planet in both, so there
            // is no IsInSpace gate and planet<->space never
            // restarts the track. Same precedence as the other
            // world tracks: in the normal tail it plays only
            // when no vehicle track applies; under the
            // game-default choice (#177) it plays even when the
            // vehicle has its own track. If no playlist clip
            // loaded, fall through to the default track (the
            // UpdateMusic retry logs the missing clips).
            if (GameManager.CurrentWorld == WorldId.StrangerThings)
            {
                EnsureStrangerClips();
                if (JumpGateSystem.IsInSpace)
                {
                    // Stranger System space area: Main Title.
                    if (strangerClips[0] != null) return strangerClips[0];
                }
                else
                {
                    AudioClip strangerClip = StrangerPlaylistClip();
                    if (strangerClip != null) return strangerClip;
                }
            }
            if (IsDuneWorld())
            {
                AudioClip duneClip = DunePlaylistClip();
                if (duneClip != null)
                {
                    return duneClip;
                }
            }
            // 2026-12-05 (Jesse, build #119; precedence flipped
            // 2026-12-05 per Jesse — "Yes vehicle music wins"):
            // the Vossk homeworld has its own music — "Methodic
            // Hum" (made with Suno, supplied by Jesse). It plays
            // only when no vehicle track applies — i.e. it replaces
            // the default track while the player is in Vossk.
            // Every vehicle rule in DesiredMusicClip wins over it
            // unless the game-default choice (#177) is on. If the
            // file is missing, fall through to the default track.
            // GameManager.CurrentWorld is the canonical world state
            // (set by the jump gate on arrival, respawn and save
            // load) — the same check NpcSpawner / WorldMapUI /
            // JumpGateSystem use.
            // 2026-12-09 (build #307): the Vossk2 copy plays the
            // same Vossk homeworld track (theme inheritance).
            // 2026-12-31 (Jesse, v655): "The vossk planet music
            // should be my original music for it" — Methodic Hum
            // is the world default on EVERY Vossk-faction planet
            // surface/sky, not only the Vossk/Vossk2 homeworlds.
            // This branch sits before the GoF2 battle/faction
            // block below, so battle on a Vossk planet also keeps
            // Methodic Hum instead of Space_Battle_Full /
            // Space_Vossk. Vossk SPACE keeps GoF2 Space_Vossk
            // (IsInSpace gate here; DesiredMusicClip routes space
            // to this method's faction block) and Vossk hangars
            // keep GoF2 Station_Vossk (HangarFactionClip wins
            // docked, before this method). Vehicle music still
            // wins on the surface when vehicle music is selected
            // (this is DesiredMusicClip's tail / game-default
            // path). If the clip is missing, fall through to the
            // GoF2 faction track below.
            if (!JumpGateSystem.IsInSpace && vosskHomeworldClip != null
                && (GameManager.CurrentWorld == WorldId.Vossk
                    || GameManager.CurrentWorld == WorldId.Vossk2
                    || MusicFactionKind(GameManager.CurrentWorld) == "Vossk"))
            {
                return vosskHomeworldClip;
            }
            // 2026-12-08 (Jesse, build #277): Mars has its own
            // music — "Red Planet Whispers" (made with Suno,
            // supplied by Jesse). It replaces the default track
            // while the player is on Mars — in the normal tail it
            // plays only when no vehicle track applies; under the
            // game-default choice (#177) it plays even when the
            // vehicle has its own track. Same precedence as the
            // Vossk track after the #119 flip: vehicle music wins
            // over it. Mars had no world track before this.
            // 2027-01-02 (Jesse, v682): "Restore the Martian
            // homeworld music back to my AI music that I had
            // for it." The v629 GoF2 faction block below sat
            // BEFORE this branch and always returned the
            // Terraner track for Mars (MusicFactionKind has no
            // Mars case, so it hit the default), making Red
            // Planet Whispers unreachable on the surface, in
            // the sky and in Martian space. The branch now sits
            // before the Ginoya/faction/battle block, like the
            // Vossk-planet Methodic Hum branch above, so the
            // Martian homeworld (surface, sky and space, normal
            // battle included) plays Jesse's AI track again.
            // Precedence otherwise unchanged: hangar station
            // music still wins docked, pirate battle / neutral
            // pirate and alien-incursion music still win in
            // DesiredMusicClip's head, and selected vehicle
            // music still wins on the surface. If the clip is
            // missing, fall through to the faction track below.
            if (GameManager.CurrentWorld == WorldId.Mars && marsHomeworldClip != null)
            {
                return marsHomeworldClip;
            }
            // 2026-12-05 (Jesse, build #150 — Void homeworld): the
            // Void homeworld has its own music — "The Hive's Will"
            // (made with Suno, supplied by Jesse). It replaces the
            // default track while the player is in Void — in the
            // normal tail it plays only when no vehicle track
            // applies; under the game-default choice (#177) it
            // plays even when the vehicle has its own track. Planet
            // vs space comes from JumpGateSystem.IsInSpace, the
            // same flag the gate / radar / engine code uses: in
            // space the space track, on the planet the planet
            // track. Terran has no space track, and neither does
            // Vossk — the Void space track is the game's first
            // space-specific music. If the track for the current
            // zone is missing, fall through to the default track
            // (the UpdateMusic retry above logs the missing clip
            // by name).
            // 2026-12-28 (Jesse): GoF2 faction SPACE music.
            // Void space plays GoF2 Space_NoCombat_Void; his
            // AI Hive's Will space track moves to the Void
            // Boss system; the Void PLANET keeps his AI Hive's
            // Will planet track. Terran/Nivelian/Midorian
            // space play their GoF2 space tracks (Kaamo ->
            // Nivelian, Pirate -> Midorian); Pirate space in
            // battle plays GoF2 Space_Battle_Full. Planet
            // surfaces and unmatched races are unchanged.
            // 2026-12-28 (Jesse, v593): Supernova system
            // (Ginoya worlds) plays GoF2 Supernova add-on
            // music (20120527_GOF2_Addon_GammarRaySystems
            // from FMOD_GOF2_DLC2_MUSIC).
            if (Gof2Data.IsGinoyaWorld(GameManager.CurrentWorld))
            {
                AudioClip supernova = Gof2FactionClip(
                    "Supernova_GammaRaySystems");
                if (supernova != null) return supernova;
            }
            // 2026-12-30 (Jesse, v629): he still heard the
            // default Groundfire track where GoF2 music
            // belongs. Root cause: the GoF2 faction tracks
            // were gated on JumpGateSystem.IsInSpace, so
            // every planet surface / sky (most gameplay)
            // fell through to DefaultMusicClip. The faction
            // track is now the world default in EVERY zone
            // (surface, sky and space). Vehicle music still
            // wins when vehicle music is selected (this is
            // DesiredMusicClip's tail / game-default path),
            // hangar station tracks still win docked, and
            // the special world tracks above/below (Stranger,
            // Dune, Vossk homeworld planet, Mars, Void planet,
            // Water, Black Hole / incursion) keep
            // theirs. Worlds whose kind has no GoF2 faction
            // track (GoF1 / Neox / Alliances / DEEP / Sol /
            // alien) use the Terraner track instead of the
            // Groundfire default.
            {
                WorldId w = GameManager.CurrentWorld;
                if (w == WorldId.Valkyrie || w == WorldId.Scion)
                {
                    AudioClip valkyrie = Gof2FactionClip(
                        "Space_NoCombat_Valkyrie");
                    if (valkyrie != null) return valkyrie;
                }
                if (w == WorldId.VoidBoss && voidHomeworldSpaceClip != null)
                {
                    return voidHomeworldSpaceClip;
                }
                if (w == WorldId.Void && JumpGateSystem.IsInSpace)
                {
                    // 2026-12-31 (Jesse, v656): Void space area
                    // music is the GoF2 Void battle track
                    // Space_Battle_Void (was Space_NoCombat_Void).
                    // Void planet keeps Hive's Will planet track;
                    // Void Boss space keeps Hive's Will space track.
                    AudioClip voidSpace = Gof2FactionClip("Space_Battle_Void");
                    if (voidSpace != null) return voidSpace;
                }
                if (w != WorldId.Void && battleTimer > 0f)
                {
                    AudioClip battle = Gof2FactionClip("Space_Battle_Full");
                    if (battle != null) return battle;
                }
                if (w != WorldId.Void)
                {
                    AudioClip factionClip;
                    switch (MusicFactionKind(w))
                    {
                        case "Nivelian":
                            factionClip = Gof2FactionClip("Space_Nivelianer"); break;
                        case "Midorian":
                            factionClip = Gof2FactionClip("Space_Midorianer"); break;
                        case "Vossk":
                            factionClip = Gof2FactionClip("Space_Vossk"); break;
                        default:
                            factionClip = Gof2FactionClip("Space_Terraner"); break;
                    }
                    if (factionClip != null)
                    {
                        return factionClip;
                    }
                }
            }
            if (GameManager.CurrentWorld == WorldId.Void
                && !JumpGateSystem.IsInSpace
                && voidHomeworldClip != null)
            {
                return voidHomeworldClip;
            }
            // 2026-12-08 (Jesse, build #277): Terran has its own
            // underwater music — "Deep Blue Discovery" (made with
            // Suno, supplied by Jesse). It replaces the default
            // track while the player is diving on Terran
            // (GameManager.CurrentWorld == WorldId.Terran and the
            // player vehicle IsDiving) — in the normal tail it
            // plays only when no vehicle track applies; under the
            // game-default choice (#177) it plays even when the
            // vehicle has its own track. Same precedence as the
            // Vossk track after the #119 flip: vehicle music wins
            // over it. Surfacing (IsDiving false) or leaving
            // Terran returns to the normal track rules through the
            // every-frame DesiredMusicClip poll — the crossfade in
            // UpdateMusic swaps the track. If the file is missing,
            // fall through to the default track.
            // Build #408 (Jesse): same underwater music on Earth
            // and every DEEP-category Kappa planet as Terran
            // Outpost underwater.
            if ((GameManager.CurrentWorld == WorldId.Terran
                    || GameManager.CurrentWorld == WorldId.Earth
                    || GameManager.CurrentWorld == WorldId.DeepKappaColonialNavy
                    || GameManager.CurrentWorld == WorldId.DeepKappaRebel
                    || GameManager.CurrentWorld == WorldId.DeepKappaPirate
                    || GameManager.CurrentWorld == WorldId.DeepKappaAquarianMysteriousMarineSpecies)
                && GameManager.Instance != null
                && GameManager.Instance.PlayerVehicle != null
                && GameManager.Instance.PlayerVehicle.IsDiving
                && terranUnderwaterClip != null)
            {
                return terranUnderwaterClip;
            }
            // 2026-12-08 (Jesse, build #303): the Water World
            // plays "Deep Blue Discovery" everywhere — the whole
            // planet is water, so the Terran underwater track is
            // the world's music: on the surface, while diving, and
            // in Water space (Aqua System). Same whole-world scope
            // as the Mars rule above — NO IsDiving gate and NO
            // IsInSpace gate — in the normal tail it plays only
            // when no vehicle track applies; under the game-default
            // choice (#177) it plays even when the vehicle has its
            // own track. Same precedence as the Vossk track after
            // the #119 flip: vehicle music wins over it. If the
            // file is missing, fall through to the default track.
            if (GameManager.CurrentWorld == WorldId.Water && terranUnderwaterClip != null)
            {
                return terranUnderwaterClip;
            }
            return DefaultMusicClip();
        }

        /// <summary>2026-12-01 (Jesse): the default gameplay track —
        /// his "Ground Fire" default (GroundFireDefault.mp3) when
        /// staged, else the synthesized cyberpunk loop. Every
        /// vehicle without its own track, and every missing-file
        /// fallback above, funnels through here.</summary>
        private AudioClip DefaultMusicClip()
        {
            return defaultClip != null ? defaultClip : cyberpunkClip;
        }

        /// <summary>2026-12-15 (Jesse, build #394): true while
        /// the player is in the Dune System — any of its 24
        /// planets (WorldIds 28-51, Arrakis..Sikun), on the
        /// planet or in its space zone (CurrentWorld is the
        /// planet in both).</summary>
        private static bool IsDuneWorld()
        {
            return GameManager.CurrentWorld >= WorldId.Arrakis
                && GameManager.CurrentWorld <= WorldId.Sikun;
        }

        private bool IsDuneClip(AudioClip clip)
        {
            return DuneClipIndex(clip) >= 0;
        }

        private int DuneClipIndex(AudioClip clip)
        {
            if (clip == null)
            {
                return -1;
            }
            for (int i = 0; i < duneClips.Length; i++)
            {
                if (duneClips[i] == clip)
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>The playlist track that should be playing:
        /// the first loaded clip at or after duneTrackIndex in
        /// screenshot order, wrapping — a missing clip is
        /// skipped without breaking the order of the rest.
        /// Null when no playlist clip loaded.</summary>
        private AudioClip DunePlaylistClip()
        {
            for (int step = 0; step < duneClips.Length; step++)
            {
                AudioClip clip = duneClips[(duneTrackIndex + step) % duneClips.Length];
                if (clip != null)
                {
                    return clip;
                }
            }
            return null;
        }

        /// <summary>The next loaded playlist index after
        /// <paramref name="from"/> in screenshot order,
        /// wrapping track 4 back to track 1; -1 when no
        /// playlist clip loaded.</summary>
        private int NextDuneTrackIndex(int from)
        {
            for (int step = 1; step <= duneClips.Length; step++)
            {
                int index = (from + step) % duneClips.Length;
                if (duneClips[index] != null)
                {
                    return index;
                }
            }
            return -1;
        }

        /// <summary>Load any missing Dune playlist clips.
        /// Called only in the Dune System (EnsureMusicClips /
        /// the UpdateMusic retry), so the playlist's memory
        /// cost is paid only there.</summary>
        private void EnsureDuneClips()
        {
            for (int i = 0; i < duneClips.Length; i++)
            {
                if (duneClips[i] == null)
                {
                    duneClips[i] = Resources.Load<AudioClip>(DuneTrackPaths[i]);
                }
            }
        }

        private bool IsStrangerClip(AudioClip clip)
        {
            return StrangerClipIndex(clip) >= 0;
        }

        private int StrangerClipIndex(AudioClip clip)
        {
            if (clip == null) return -1;
            for (int i = 0; i < strangerClips.Length; i++)
            {
                if (strangerClips[i] == clip) return i;
            }
            return -1;
        }

        private AudioClip StrangerPlaylistClip()
        {
            for (int step = 0; step < strangerClips.Length; step++)
            {
                AudioClip clip = strangerClips[(strangerTrackIndex + step) % strangerClips.Length];
                if (clip != null) return clip;
            }
            return null;
        }

        private int NextStrangerTrackIndex(int from)
        {
            for (int step = 1; step <= strangerClips.Length; step++)
            {
                int index = (from + step) % strangerClips.Length;
                if (strangerClips[index] != null) return index;
            }
            return -1;
        }

        private void EnsureStrangerClips()
        {
            for (int i = 0; i < strangerClips.Length; i++)
            {
                if (strangerClips[i] == null)
                {
                    strangerClips[i] = Resources.Load<AudioClip>(StrangerTrackPaths[i]);
                }
            }
        }

        /// <summary>2026-12-17 (Jesse, build #396): true for
        /// any non-looping playlist track (Dune world playlist
        /// or Enterprise / Men in Black / Armageddon / Star
        /// Wars vehicle playlists) — UpdateMusic advances
        /// these instead of the source looping.</summary>
        private bool IsPlaylistClip(AudioClip clip)
        {
            return (clip != null && clip == id4IntroClip)
                || IsDuneClip(clip) || IsStrangerClip(clip) || IsEnterpriseClip(clip)
                || IsMibClip(clip) || IsArmageddonClip(clip)
                || IsStarWarsClip(clip) || IsImperialClip(clip);
        }

        private bool IsEnterpriseClip(AudioClip clip)
        {
            return EnterpriseClipIndex(clip) >= 0;
        }

        private int EnterpriseClipIndex(AudioClip clip)
        {
            if (clip == null)
            {
                return -1;
            }
            for (int i = 0; i < enterpriseClips.Length; i++)
            {
                if (enterpriseClips[i] == clip)
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>The Enterprise playlist track that should
        /// be playing: the first loaded clip at or after
        /// enterpriseTrackIndex in Jesse's order, wrapping —
        /// a missing clip is skipped without breaking the
        /// order of the rest. Null when no clip loaded.</summary>
        private AudioClip EnterprisePlaylistClip()
        {
            for (int step = 0; step < enterpriseClips.Length; step++)
            {
                AudioClip clip = enterpriseClips[(enterpriseTrackIndex + step) % enterpriseClips.Length];
                if (clip != null)
                {
                    return clip;
                }
            }
            return null;
        }

        /// <summary>The next loaded Enterprise playlist index
        /// after <paramref name="from"/> in Jesse's order,
        /// wrapping track 2 back to track 1; -1 when no clip
        /// loaded.</summary>
        private int NextEnterpriseTrackIndex(int from)
        {
            for (int step = 1; step <= enterpriseClips.Length; step++)
            {
                int index = (from + step) % enterpriseClips.Length;
                if (enterpriseClips[index] != null)
                {
                    return index;
                }
            }
            return -1;
        }

        /// <summary>Load any missing Enterprise playlist
        /// clips (EnsureMusicClips, with the other vehicle
        /// tracks).</summary>
        private void EnsureEnterpriseClips()
        {
            for (int i = 0; i < enterpriseClips.Length; i++)
            {
                if (enterpriseClips[i] == null)
                {
                    enterpriseClips[i] = Resources.Load<AudioClip>(EnterpriseTrackPaths[i]);
                    if (enterpriseClips[i] == null)
                    {
                        Debug.LogWarning("[AudioManager] " + EnterpriseTrackPaths[i] + " not found — the U.S.S. Enterprise NCC-1701 playlist skips it.");
                    }
                }
            }
        }

        private bool IsStarWarsClip(AudioClip clip)
        {
            return StarWarsClipIndex(clip) >= 0;
        }

        private int StarWarsClipIndex(AudioClip clip)
        {
            if (clip == null)
            {
                return -1;
            }
            for (int i = 0; i < starWarsClips.Length; i++)
            {
                if (starWarsClips[i] == clip)
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>The X-Wing playlist track that should be
        /// playing: the first loaded clip at or after
        /// starWarsTrackIndex, wrapping. Null when no clip
        /// loaded.</summary>
        private AudioClip StarWarsPlaylistClip()
        {
            for (int step = 0; step < starWarsClips.Length; step++)
            {
                AudioClip clip = starWarsClips[(starWarsTrackIndex + step) % starWarsClips.Length];
                if (clip != null)
                {
                    return clip;
                }
            }
            return null;
        }

        /// <summary>The next loaded X-Wing playlist index
        /// after <paramref name="from"/>, wrapping (one
        /// track: back to itself); -1 when no clip
        /// loaded.</summary>
        private int NextStarWarsTrackIndex(int from)
        {
            for (int step = 1; step <= starWarsClips.Length; step++)
            {
                int index = (from + step) % starWarsClips.Length;
                if (starWarsClips[index] != null)
                {
                    return index;
                }
            }
            return -1;
        }

        /// <summary>Load any missing X-Wing playlist clips
        /// (EnsureMusicClips, with the other vehicle
        /// tracks).</summary>
        private void EnsureStarWarsClips()
        {
            for (int i = 0; i < starWarsClips.Length; i++)
            {
                if (starWarsClips[i] == null)
                {
                    starWarsClips[i] = Resources.Load<AudioClip>(StarWarsTrackPaths[i]);
                    if (starWarsClips[i] == null)
                    {
                        Debug.LogWarning("[AudioManager] " + StarWarsTrackPaths[i] + " not found — the X-Wing T-65B playlist skips it.");
                    }
                }
            }
        }

        private bool IsImperialClip(AudioClip clip)
        {
            return ImperialClipIndex(clip) >= 0;
        }

        private int ImperialClipIndex(AudioClip clip)
        {
            if (clip == null)
            {
                return -1;
            }
            for (int i = 0; i < imperialClips.Length; i++)
            {
                if (imperialClips[i] == clip)
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>The TIE Fighter playlist track that
        /// should be playing. Null when no clip loaded.</summary>
        private AudioClip ImperialPlaylistClip()
        {
            for (int step = 0; step < imperialClips.Length; step++)
            {
                AudioClip clip = imperialClips[(imperialTrackIndex + step) % imperialClips.Length];
                if (clip != null)
                {
                    return clip;
                }
            }
            return null;
        }

        /// <summary>The next loaded TIE Fighter playlist
        /// index after <paramref name="from"/>, wrapping
        /// (one track: back to itself); -1 when none.</summary>
        private int NextImperialTrackIndex(int from)
        {
            for (int step = 1; step <= imperialClips.Length; step++)
            {
                int index = (from + step) % imperialClips.Length;
                if (imperialClips[index] != null)
                {
                    return index;
                }
            }
            return -1;
        }

        /// <summary>Load any missing TIE Fighter playlist
        /// clips (EnsureMusicClips).</summary>
        private void EnsureImperialClips()
        {
            for (int i = 0; i < imperialClips.Length; i++)
            {
                if (imperialClips[i] == null)
                {
                    imperialClips[i] = Resources.Load<AudioClip>(ImperialTrackPaths[i]);
                    if (imperialClips[i] == null)
                    {
                        Debug.LogWarning("[AudioManager] " + ImperialTrackPaths[i] + " not found — the TIE Fighter playlist skips it.");
                    }
                }
            }
        }

        private bool IsMibClip(AudioClip clip)
        {
            return MibClipIndex(clip) >= 0;
        }

        private int MibClipIndex(AudioClip clip)
        {
            if (clip == null)
            {
                return -1;
            }
            for (int i = 0; i < mibClips.Length; i++)
            {
                if (mibClips[i] == clip)
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>The Men in Black playlist track that should
        /// be playing: the first loaded clip at or after
        /// mibTrackIndex in Jesse's order, wrapping — a missing
        /// clip is skipped without breaking the order of the
        /// rest. Null when no clip loaded.</summary>
        private AudioClip MibPlaylistClip()
        {
            for (int step = 0; step < mibClips.Length; step++)
            {
                AudioClip clip = mibClips[(mibTrackIndex + step) % mibClips.Length];
                if (clip != null)
                {
                    return clip;
                }
            }
            return null;
        }

        /// <summary>The next loaded Men in Black playlist index
        /// after <paramref name="from"/> in Jesse's order,
        /// wrapping Closing Theme back to Main Theme; -1 when
        /// no clip loaded.</summary>
        private int NextMibTrackIndex(int from)
        {
            for (int step = 1; step <= mibClips.Length; step++)
            {
                int index = (from + step) % mibClips.Length;
                if (mibClips[index] != null)
                {
                    return index;
                }
            }
            return -1;
        }

        /// <summary>Load any missing Men in Black playlist
        /// clips (EnsureMusicClips, with the other vehicle
        /// tracks).</summary>
        private void EnsureMibClips()
        {
            for (int i = 0; i < mibClips.Length; i++)
            {
                if (mibClips[i] == null)
                {
                    mibClips[i] = Resources.Load<AudioClip>(MenInBlackTrackPaths[i]);
                    if (mibClips[i] == null)
                    {
                        Debug.LogWarning("[AudioManager] " + MenInBlackTrackPaths[i] + " not found — the Men in Black Flying Car playlist skips it.");
                    }
                }
            }
        }

        private bool IsArmageddonClip(AudioClip clip)
        {
            return ArmageddonClipIndex(clip) >= 0;
        }

        private int ArmageddonClipIndex(AudioClip clip)
        {
            if (clip == null)
            {
                return -1;
            }
            for (int i = 0; i < armageddonClips.Length; i++)
            {
                if (armageddonClips[i] == clip)
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>The Armageddon playlist track that should
        /// be playing: the first loaded clip at or after
        /// armageddonTrackIndex in Jesse's order, wrapping —
        /// a missing clip is skipped without breaking the
        /// order of the rest. Null when no clip loaded.</summary>
        private AudioClip ArmageddonPlaylistClip()
        {
            for (int step = 0; step < armageddonClips.Length; step++)
            {
                AudioClip clip = armageddonClips[(armageddonTrackIndex + step) % armageddonClips.Length];
                if (clip != null)
                {
                    return clip;
                }
            }
            return null;
        }

        /// <summary>The next loaded Armageddon playlist index
        /// after <paramref name="from"/> in Jesse's order,
        /// wrapping End-of-Movie Music back to Theme from
        /// Armageddon; -1 when no clip loaded.</summary>
        private int NextArmageddonTrackIndex(int from)
        {
            for (int step = 1; step <= armageddonClips.Length; step++)
            {
                int index = (from + step) % armageddonClips.Length;
                if (armageddonClips[index] != null)
                {
                    return index;
                }
            }
            return -1;
        }

        /// <summary>Load any missing Armageddon playlist
        /// clips (EnsureMusicClips, with the other vehicle
        /// tracks).</summary>
        private void EnsureArmageddonClips()
        {
            for (int i = 0; i < armageddonClips.Length; i++)
            {
                if (armageddonClips[i] == null)
                {
                    armageddonClips[i] = Resources.Load<AudioClip>(ArmageddonTrackPaths[i]);
                    if (armageddonClips[i] == null)
                    {
                        Debug.LogWarning("[AudioManager] " + ArmageddonTrackPaths[i] + " not found — the Armageddon Shuttle playlist skips it.");
                    }
                }
            }
        }

        private void EnsureMusicClips()
        {
            // v647: preload every GoF2 faction track up front
            // (was lazy inside the per-frame Desired poll).
            foreach (string n in new[] { "Space_Terraner", "Space_Nivelianer",
                "Space_Midorianer", "Space_Vossk", "Station_Terraner",
                "Station_Nivelianer", "Station_Midorianer", "Station_Vossk",
                "Station_Valkyrie", "Space_NoCombat_Valkyrie",
                "Space_NoCombat_Void", "Space_Battle_Full",
                "Space_Battle_Void", "Supernova_GammaRaySystems" })
                Gof2FactionClip(n);
            if (medleyClip == null)
            {
                // 2026-11-29 fix1: Jesse's track — the 1989 Batman
                // battle medley (Resources/Audio/Batman1989BattleMedley.mp3)
                // is the Batmobile's music, looped — and, since
                // 2026-12-01, the built-in 1989 Batwing's too.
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
            if (seaQuestClip == null)
            {
                // 2026-12-01 (Jesse): his track — the seaQuest DSV
                // opening theme (Resources/Audio/SeaQuestTheme.mp3,
                // the pilot "To Be or Not to Be" opening credits) is
                // the SeaQuest submarine's music, looped, whenever it
                // is equipped (driving or diving).
                seaQuestClip = Resources.Load<AudioClip>("Audio/SeaQuestTheme");
                if (seaQuestClip == null)
                {
                    Debug.LogWarning("[AudioManager] SeaQuestTheme not found — the SeaQuest falls back to the default gameplay track.");
                }
            }
            if (darkKnightMedleyClip == null)
            {
                // 2026-12-02 (Jesse, build #51): his track — the
                // Batman Begins & Dark Knight Medley
                // (Resources/Audio/TumblerMedley.mp3, 54 minutes,
                // fan-made medley supplied by Jesse, re-encoded to
                // 128 kbps) is the Tumbler's music, looped, whenever
                // it is equipped (driving or flying). The TDKR Bat
                // (build #52) loads this same clip, not a second copy.
                darkKnightMedleyClip = Resources.Load<AudioClip>("Audio/TumblerMedley");
                if (darkKnightMedleyClip == null)
                {
                    Debug.LogWarning("[AudioManager] TumblerMedley not found — the Tumbler falls back to the synthesized battle loop.");
                }
            }
            if (robocopClip == null)
            {
                // 2026-12-10 (Jesse, build #323): his track — the
                // RoboCop (1987) theme (Resources/Audio/RobocopTheme.mp3,
                // 3:04, supplied by Jesse) is the RoboCop Car's music,
                // looped, whenever it is equipped (driving or flying).
                robocopClip = Resources.Load<AudioClip>("Audio/RobocopTheme");
                if (robocopClip == null)
                {
                    Debug.LogWarning("[AudioManager] RobocopTheme not found — the RoboCop Car falls back to the synthesized battle loop.");
                }
            }
            if (ironManClip == null)
            {
                // 2026-12-12 (Jesse, build #372): his track — the
                // "Iron Man" tribute (Resources/Audio/IronManTribute.mp3,
                // 3:14, supplied by Jesse) is the Iron Man vehicle's
                // music, looped, whenever it is equipped (flying,
                // driving or diving).
                ironManClip = Resources.Load<AudioClip>("Audio/IronManTribute");
                if (ironManClip == null)
                {
                    Debug.LogWarning("[AudioManager] IronManTribute not found — Iron Man falls back to the synthesized battle loop.");
                }
            }
            if (ghostbustersClip == null)
            {
                // 2026-12-13 (Jesse, build #383): his track —
                // "Ghostbusters" by Ray Parker Jr.
                // (Resources/Audio/Ghostbusters.mp3, 4:05,
                // supplied by Jesse) is the Ecto-1's music,
                // looped, whenever it is equipped (driving or
                // flying).
                ghostbustersClip = Resources.Load<AudioClip>("Audio/Ghostbusters");
                if (ghostbustersClip == null)
                {
                    Debug.LogWarning("[AudioManager] Ghostbusters not found — the Ecto-1 falls back to the synthesized battle loop.");
                }
            }
            if (tmntClip == null)
            {
                // 2026-12-17 (Jesse, build #400): his TMNT theme
                // (Resources/Audio/TmntTheme.mp3, 1:28) is the
                // Turtle Van's music, looped while equipped.
                tmntClip = Resources.Load<AudioClip>("Audio/TmntTheme");
                optimusClip = Resources.Load<AudioClip>("Audio/OptimusTheme");
                optimusMovieClip = Resources.Load<AudioClip>("Audio/OptimusMovieTheme");
                bumblebeeClip = Resources.Load<AudioClip>("Audio/BumblebeeTheme");
                if (bumblebeeClip == null)
                {
                    Debug.LogWarning("[AudioManager] BumblebeeTheme not found — the Bumblebee Camaros fall back to the synthesized battle loop.");
                }
                if (optimusMovieClip == null)
                {
                    Debug.LogWarning("[AudioManager] OptimusMovieTheme not found — Optimus Prime Movie falls back to the synthesized battle loop.");
                }
                if (optimusClip == null)
                {
                    Debug.LogWarning("[AudioManager] OptimusTheme not found — Optimus Prime falls back to the synthesized battle loop.");
                }
                if (tmntClip == null)
                {
                    Debug.LogWarning("[AudioManager] TmntTheme not found — the TMNT Turtle Van falls back to the synthesized battle loop.");
                }
            }
            if (knightRiderClip == null)
            {
                // 2026-12-17 (Jesse, build #401): his Knight Rider
                // main title (Resources/Audio/KnightRiderTheme.mp3,
                // 1:20) is KITT's music, looped while equipped.
                knightRiderClip = Resources.Load<AudioClip>("Audio/KnightRiderTheme");
                if (knightRiderClip == null)
                {
                    Debug.LogWarning("[AudioManager] KnightRiderTheme not found — Knight Rider KITT falls back to the synthesized battle loop.");
                }
            }
            if (greenHornetClip == null)
            {
                // 2026-12-17 (Jesse, build #401): his Green Hornet
                // 1966 main theme (Resources/Audio/
                // GreenHornetTheme.mp3, 1:33), looped while equipped.
                greenHornetClip = Resources.Load<AudioClip>("Audio/GreenHornetTheme");
                if (greenHornetClip == null)
                {
                    Debug.LogWarning("[AudioManager] GreenHornetTheme not found — Green Hornet Car falls back to the synthesized battle loop.");
                }
            }
            // 2026-12-17 (Jesse, build #396): his two Star
            // Trek: The Original Series tracks
            // (Resources/Audio/EnterpriseMusic/) are the
            // U.S.S. Enterprise NCC-1701's vehicle playlist,
            // in his order, looping both.
            EnsureEnterpriseClips();
            // 2026-12-17 (Jesse, build #396): his two Men in
            // Black tracks (Resources/Audio/MenInBlackMusic/)
            // are the Men in Black Flying Car's vehicle
            // playlist, in his order, looping both.
            EnsureMibClips();
            // 2026-12-17 (Jesse, build #396): his two
            // Armageddon tracks
            // (Resources/Audio/ArmageddonMusic/) are the
            // Armageddon Shuttle's vehicle playlist, in
            // his order, looping both.
            EnsureArmageddonClips();
            // 2026-12-20 (Jesse, build #445): his Star Wars:
            // A New Hope Main Title
            // (Resources/Audio/StarWarsMusic/) is the X-Wing
            // T-65B's one-track vehicle playlist, looping.
            EnsureStarWarsClips();
            // 2026-12-20 (Jesse, build #445): his Imperial
            // March (Resources/Audio/StarWarsMusic/) is the
            // TIE Fighter's one-track vehicle playlist.
            EnsureImperialClips();
            if (menuClip == null)
            {
                // 2026-12-01 (Jesse): his track — "Ground Fire"
                // (Resources/Audio/GroundFireMenu.mp3) is the main-menu
                // music, looped, whenever the menu is showing.
                menuClip = Resources.Load<AudioClip>("Audio/GroundFireMenu");
                if (menuClip == null)
                {
                    Debug.LogWarning("[AudioManager] GroundFireMenu not found — the main menu stays silent.");
                }
            }
            if (defaultClip == null)
            {
                // 2026-12-01 (Jesse): his track — "Ground Fire"
                // (Resources/Audio/GroundFireDefault.mp3) is the
                // default gameplay music for every vehicle without
                // its own track, looped.
                defaultClip = Resources.Load<AudioClip>("Audio/GroundFireDefault");
                if (defaultClip == null)
                {
                    Debug.LogWarning("[AudioManager] GroundFireDefault not found — gameplay falls back to the synthesized cyberpunk loop.");
                }
            }
            if (vosskHomeworldClip == null)
            {
                // 2026-12-05 (Jesse, build #119): his track —
                // "Methodic Hum" (Resources/Audio/VosskHomeworldMusic.mp3,
                // made with Suno, supplied by Jesse) is the Vossk
                // homeworld's music, looped, whenever the player is
                // in the Vossk homeworld.
                vosskHomeworldClip = Resources.Load<AudioClip>("Audio/VosskHomeworldMusic");
                if (vosskHomeworldClip == null)
                {
                    Debug.LogWarning("[AudioManager] VosskHomeworldMusic not found — the Vossk homeworld falls back to the normal track rules.");
                }
            }
            if (voidHomeworldClip == null)
            {
                // 2026-12-05 (Jesse, build #150 — Void homeworld):
                // his track — "The Hive's Will"
                // (Resources/Audio/VoidHomeworldMusic.mp3, made with
                // Suno, supplied by Jesse) is the Void homeworld's
                // planet music, looped, whenever the player is in
                // the Void homeworld on the planet.
                voidHomeworldClip = Resources.Load<AudioClip>("Audio/VoidHomeworldMusic");
                if (voidHomeworldClip == null)
                {
                    Debug.LogWarning("[AudioManager] VoidHomeworldMusic not found — the Void homeworld (planet) falls back to the normal track rules.");
                }
            }
            if (voidHomeworldSpaceClip == null)
            {
                // 2026-12-05 (Jesse, build #150 — Void homeworld):
                // his track — "The Hive's Will"
                // (Resources/Audio/VoidHomeworldSpaceMusic.mp3, made
                // with Suno, supplied by Jesse) is the Void
                // homeworld's space music, looped, whenever the
                // player is in Void space (JumpGateSystem.IsInSpace).
                voidHomeworldSpaceClip = Resources.Load<AudioClip>("Audio/VoidHomeworldSpaceMusic");
                if (voidHomeworldSpaceClip == null)
                {
                    Debug.LogWarning("[AudioManager] VoidHomeworldSpaceMusic not found — Void space falls back to the normal track rules.");
                }
            }
            if (terranUnderwaterClip == null)
            {
                // 2026-12-08 (Jesse, build #277): his track —
                // "Deep Blue Discovery"
                // (Resources/Audio/DeepBlueDiscovery.mp3, made with
                // Suno, supplied by Jesse) is the Terran
                // homeworld's underwater music, looped, whenever the
                // player is diving on Terran. 2026-12-08 (Jesse,
                // build #303): the same clip is also the Water
                // World's whole-world music, looped everywhere in
                // Water (surface, diving, space).
                terranUnderwaterClip = Resources.Load<AudioClip>("Audio/DeepBlueDiscovery");
                if (terranUnderwaterClip == null)
                {
                    Debug.LogWarning("[AudioManager] DeepBlueDiscovery not found — diving on Terran falls back to the normal track rules.");
                }
            }
            if (marsHomeworldClip == null)
            {
                // 2026-12-08 (Jesse, build #277): his track —
                // "Red Planet Whispers"
                // (Resources/Audio/RedPlanetWhispers.mp3, made with
                // Suno, supplied by Jesse) is the Mars homeworld's
                // music, looped, whenever the player is on Mars.
                marsHomeworldClip = Resources.Load<AudioClip>("Audio/RedPlanetWhispers");
                if (marsHomeworldClip == null)
                {
                    Debug.LogWarning("[AudioManager] RedPlanetWhispers not found — Mars falls back to the normal track rules.");
                }
            }
            if (stationQuietClip == null)
            {
                // 2026-12-23 (Jesse, build #511): his track —
                // "Station Quiet"
                // (Resources/Audio/StationQuiet.mp3, supplied by
                // Jesse) is the docked music at Terran and
                // Midorian (Mido) space stations.
                stationQuietClip = Resources.Load<AudioClip>("Audio/StationQuiet");
                if (stationQuietClip == null)
                {
                    Debug.LogWarning("[AudioManager] StationQuiet not found — Terran/Mido space stations fall back to the normal track rules.");
                }
            }
            // 2026-12-15 (Jesse, build #394): the Dune playlist
            // loads lazily, only in the Dune System — leaving
            // the menu straight into a Dune save starts track 1
            // (or the kept index) at once; entering Dune later
            // loads it through the UpdateMusic retry.
            if (IsDuneWorld())
            {
                EnsureDuneClips();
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
                // 2026-12-02 (Jesse): real F-16 takeoff roar replaces
                // the synthesized lift cue (Freesound, Sandermotions,
                // CC0 — trimmed to the spool-up into full roar). No
                // free Harrier recording exists (Wikimedia Commons /
                // Freesound / Openverse searched); this is the closest
                // free military-jet takeoff. Falls back to the
                // synthesized clip if the file is missing.
                liftClip = LoadWeaponClip("HarrierTakeoff");
                if (liftClip == null)
                {
                    liftClip = MakeClip("GroundfireLift", RenderLift());
                }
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
