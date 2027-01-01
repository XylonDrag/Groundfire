using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Credits (2026-11-29, Jesse): a scrollable in-game credits screen
    /// listing every author of every downloaded asset, plus the
    /// non-commercial / fan-made content in the game. Opened from the
    /// main menu CREDITS button.
    ///
    /// THE DATA LIVES IN ONE PLACE: <see cref="CreditsData.Entries"/>.
    /// Adding a future asset is a one-line change there — nothing in
    /// the UI code needs editing. Never guess an author: unknown stays
    /// "Author unknown".
    ///
    /// Authors verified from each file's own metadata (GLB asset.extras
    /// or the Sketchfab page): Aircraft Shelter (garage hangar) —
    /// vinish.dev (CC-BY-4.0); Chernovan Nemesis — Swiss_Fox (CC-BY-NC-4.0); Lamborghini Terzo
    /// Millennio — SDC PERFORMANCE (CC-BY-NC-4.0); Merc Hovercar and
    /// Cyberpunk Hovercar — Karol Miklas (CC-BY-SA-4.0); Flying Car —
    /// skartemka original model (CC-BY-4.0), updated by Jesse; Sci-fi Car — Scarecrow_original
    /// (CC-BY-4.0); Cyberpunk Car — Truck — Sweet (CC-BY; the page
    /// says made by @Raffey); TRON citizen car — jimy-byerley
    /// (CC-BY-SA-4.0); Warthog — McCarthy3D (CC-BY); Flying-retro
    /// car — ErhensPrototype (CC-BY-4.0); Future car — Saqib.8031
    /// (CC-BY-4.0); Whaler future cars pack — Smileyhisart
    /// (CC-BY-4.0); Cyberpunk Car — Mert Tetik (CC-BY-4.0);
    /// Cyberpunk Car — rustard (CC-BY-4.0; a different model from
    /// Mert Tetik's Cyberpunk Car — same title, different author);
    /// Corvette moduled concept future car — kytyji (Sketchfab
    /// Standard, not a Creative Commons license); DeLorean Time
    /// Machine Police Car — Hover Mode — Sea Land Air (CC-BY-4.0);
    /// Futuristic Muscle car (Launch Control Ready) — Jungle Jim
    /// (CC-BY-4.0). Magic School Bus — Jesse (his own model; the
    /// source file was re-exported with trimesh, which stripped the
    /// author — credited per Jesse's own word, 2026-11-29). The Batmobile and
    /// DeLorean fan models name no original author in their files or
    /// notes (both OBJs say only "converted by Batman's Model
    /// Converter"), so they are "Author unknown". The Batman 1989
    /// Battle Medley is Jesse's own work (medley by Jesse; original
    /// 1989 score by Danny Elfman). Game created by Jesse Middleton
    /// A.K.A. Batman — a non-commercial fan project.
    ///
    /// Source games (2026-11-30, Jesse: credit every game we use
    /// data from, to the original creators) — each creator verified
    /// from that game's own files, never from memory: Galaxy on Fire
    /// 2 — Fishlabs (APK package net.fishlabs.gof2hdallandroid2012);
    /// Galaxy on Fire — Fishlabs (IPA bundle ID
    /// www.fishlabs.net.GalaxyOnFire); Galaxy on Fire 3: Manticore —
    /// DS Fishlabs (APK package com.dsfishlabs.gofmanticore, plus
    /// "Fishlabs" and "Deep Silver Connect" strings in game.jet);
    /// Space Commander: War and Trade — Home Net Games (APK package
    /// com.HomeNetGames.SpaceCommander); Deep 3D Submarine Odyssey —
    /// Fishlabs Entertainment GmbH (the JAR's own copyright string:
    /// "2007 Designed and developed by FISHLABS Entertainment GmbH").
    /// Music: the Batman Forever fanfare's composer (Elliot
    /// Goldenthal) comes from the MP3's own ID3 tags; the Back to
    /// the Future and Magic School Bus theme files name no composer
    /// in their metadata, so both stay "Author unknown" per the
    /// standing rule. The synthesized cyberpunk loop and battle SFX
    /// are Jesse's own work, created in code (see the BUILT IN-GAME
    /// entry); GoF2 firing/collision SFX are credited in the GoF2
    /// SOURCE GAMES entry (2026-11-30).
    ///
    /// Warthog note: the GLB was still downloading when this list was
    /// written — its entry comes from the Sketchfab page (author
    /// McCarthy3D, CC Attribution). The Cyberpunk Car — Truck is in
    /// the same boat (GLB not downloaded yet; entry from the Sketchfab
    /// page: uploader Sweet, CC Attribution, "Made by @Raffey").
    /// Verify both files' own asset.extras against these entries
    /// when the GLBs land.
    ///
    /// UI: legacy UnityEngine.UI only, built in code (same pattern as
    /// MainMenuUI / GarageUI). Arial via GetBuiltinResource, like the
    /// rest of the UI — it resolves on device; in the Editor it throws,
    /// which is the known quirk, not a game bug. The panel is a
    /// ScrollRect with one rich-text Text, so it reads on a phone in
    /// landscape; the full-screen dim blocks touches to the menu
    /// underneath. No scene edit needed: the singleton creates itself
    /// lazily from the main menu button (same as MainMenuUI.Instance).
    /// </summary>
    public static class CreditsData
    {
        public struct CreditEntry
        {
            public string Section;
            public string Asset;
            public string Author;
            public string License;
            public string Source;
            public string Note;
            // Build #492 (Jesse 2026-12-22): optional profile
            // picture shown beside the entry in the credits —
            // a Resources path, or null for text only.
            public string PortraitResource;

            public CreditEntry(string section, string asset, string author,
                string license, string source, string note)
                : this(section, asset, author, license, source, note, null)
            {
            }

            public CreditEntry(string section, string asset, string author,
                string license, string source, string note,
                string portraitResource)
            {
                Section = section;
                Asset = asset;
                Author = author;
                License = license;
                Source = source;
                Note = note;
                PortraitResource = portraitResource;
            }
        }

        // ONE list — the whole credits screen is built from this.
        public static readonly CreditEntry[] Entries = new CreditEntry[]
        {
            new CreditEntry("THE GAME",
                "Groundfire", "Jesse", "Non-commercial fan project", "",
                "Game created by Jesse Middleton A.K.A. Batman"),
            // 2026-11-30 (Jesse, his wording): "Made using Muse,
            // used by my AI known as Jewel".
            // Build #492 (Jesse 2026-12-22): Jewel's profile
            // picture beside every credit that mentions her.
            new CreditEntry("THE GAME",
                "Made using Muse", "Jewel", "Non-commercial fan project", "",
                "Made using Muse, used by Jesse's AI known as Jewel",
                "VoicePortraits/StationControl"),
            // Build #396/#397 (Jesse): Christmas + Halloween hangar
            // modifiers — every decoration is a procedural texture
            // motif drawn in code, no downloaded models.
            new CreditEntry("THE GAME",
                "Christmas + Halloween decorations", "Jesse", "Non-commercial fan project", "",
                "Procedural texture decorations drawn in code for the Christmas and Halloween hangar modifiers — no downloaded models"),
            // Build #433 (Jesse): his wife Sarah's idea credit.
            new CreditEntry("THE GAME",
                "Magic School Bus + Christmas/Halloween modifiers — idea by Sarah", "Sarah", "Non-commercial fan project", "",
                "Idea by Sarah, Jesse's wife — the Magic School Bus vehicle and the Christmas and Halloween seasonal modifiers were her idea"),
            // v599 (Jesse): Sarah's Stranger Things idea credit.
            new CreditEntry("THE GAME",
                "Stranger Things system + planet + future vehicles — idea by Sarah", "Sarah", "Non-commercial fan project", "",
                "Idea by Sarah, Jesse's wife — everything Stranger Things in Groundfire is her idea: the Stranger system, the Stranger Things planet (the Upside Down), and any future Stranger Things vehicles"),
            // Build #416 (Jesse): actual GoF1/GoF2 ship/weapon/
            // equipment/commodity icons from the games' own atlases.
            new CreditEntry("THE GAME",
                "Galaxy on Fire 1 + 2 ship / weapon / equipment / commodity icons", "Fishlabs / DS Fishlabs", "Galaxy on Fire 1 + 2", "",
                "Actual hangar icons from the games' own files: GoF2 item atlases (gof2_items) in the FULL HD OBB (KritoJPK GOF2-FHD-Android release) and the GoF1 main_menu atlas in Jesse's Galaxy on Fire IPA. GoF3 ship icons are the actual in-pack icons. Items with no actual icon keep their pictogram icon below"),
            // Build #415 (Jesse): hangar item icons — pictograms
            // from game-icons.net by Lorc and Delapouite, CC BY 3.0,
            // tinted per item over an origin-game frame.
            new CreditEntry("THE GAME",
                "Weapon / equipment / commodity icons", "Lorc and Delapouite (game-icons.net)", "CC BY 3.0", "https://game-icons.net",
                "Hangar item pictograms from game-icons.net by Lorc and Delapouite, Creative Commons Attribution 3.0 — tinted per item; frame colour marks the source game"),
            // Build #418 (Jesse): main-menu STORY section —
            // Paloma (British female voice) reads the entire
            // storyline from the PLAY button.
            new CreditEntry("THE GAME",
                "Story narration", "Paloma (British female voice)", "Non-commercial fan project", "",
                "Keith T. Maxwell bio and the Groundfire story, read aloud by Paloma from the main-menu STORY page PLAY button — LONG STORY (the current full story) and SHORT STORY (the previous shorter story), each read from its own text"),
            // Build #422 (Jesse): AI voices for every mission
            // dialogue line + the Void incursion planetary
            // announcement.
            new CreditEntry("THE GAME",
                "Mission dialogue + planetary announcement voices",
                "AI voices (Keith, Mara, Vex, Kess, Orrux, pirates, announcer, campaign cast)",
                "Non-commercial fan project", "",
                "Every storyline mission dialogue line is read aloud by an appropriate AI voice per speaker at the same quality as the planetary announcer -- Keith T. Maxwell has his own special AI voice matched to his Galaxy on Fire 2 voice lines, every other character a different pitch across the male/female spectrum -- and a planetary announcement voice warns of each Void incursion and each Unknown Alien Invasion from the black hole"),
            // Build #436 (Jesse): male American AI voice 60 s after
            // docking, once docking fully auto-repairs free and
            // fuel never runs out.
            new CreditEntry("THE GAME",
                "Hangar repaired-and-refueled voice",
                "Male American AI voice",
                "Non-commercial fan project", "",
                "\"Your craft has been repaired and refueled, be safe out there\" — played 60 seconds after docking at a hangar, if still docked"),
            // Build #463 (Jesse): new profile pictures for every
            // AI voice that had none.
            new CreditEntry("THE GAME",
                "Voice profile pictures (Mara, Vex, Kess, Orrux, announcer, Paloma, repair engineer)",
                "AI-generated for GroundFire",
                "Non-commercial fan project", "",
                "New character profile pictures generated for GroundFire's AI voices — shown in mission dialogue, the STORY header, the Void-incursion and Unknown Alien Invasion announcements, and while the docking / undocking / repaired lines play. New designs made for this game, not portraits from any source game"),
            // Build #489 (Jesse 2026-12-22): Keith profile picture
            // replaced with the portrait Jesse supplied.
            new CreditEntry("THE GAME",
                "Keith T. Maxwell profile picture",
                "Jesse",
                "Non-commercial fan project", "",
                "Keith's character profile picture, supplied by Jesse (2026-12-22) — shown in mission dialogue and while the docking / undocking lines play"),
            // Build #490 (Jesse 2026-12-22): Carla profile
            // picture supplied by Jesse; her greeting line is
            // the original GoF2 Supernova vocal.
            new CreditEntry("THE GAME",
                "Carla profile picture",
                "Jesse",
                "Non-commercial fan project", "",
                "Carla's character profile picture, supplied by Jesse (2026-12-22) — shown while her greeting plays when docking at the Kaamo Club, Alioth, Kothar or Thynome station"),
            new CreditEntry("THE GAME",
                "Carla greeting voice (\"Hi, Lovey\")",
                "Fishlabs, Galaxy on Fire 2: Supernova",
                "Non-commercial fan project", "",
                "Carla's original Galaxy on Fire 2 vocal (MISSION_END_86_0, FMOD_GOF2_DLC2_VOICE_eng) — played when docking at the Kaamo Club, Alioth or Kothar station; a shortened \"Hi, Lovey.\" edit of the same vocal plays at the Thynome station"),
            // Build #491 (Jesse 2026-12-22): Vossk, Midorian,
            // Nivelian and Multipod profile pictures supplied
            // by Jesse, replacing the GoF2 bar-visitor art
            // (Midorian had none; new lounge race).
            new CreditEntry("THE GAME",
                "Vossk, Midorian, Nivelian, Multipod, Pirate, Terran and Void profile pictures",
                "Jesse",
                "Non-commercial fan project", "",
                "Character profile pictures supplied by Jesse (2026-12-22): Vossk, Midorian, Nivelian and Multipod lounge agents, the pirate captain, the Void agent, and 5 alternate Terran faces the lounge agents rotate among"),
            // Build #491 (Jesse 2026-12-22): Jewel avatar as the
            // female station/hangar voice profile picture.
            // Build #492: her picture beside this entry too.
            new CreditEntry("THE GAME",
                "Station control profile picture (Jewel)",
                "Jewel avatar, supplied by Jesse",
                "Non-commercial fan project", "",
                "Jewel's avatar as the female station/hangar voice profile picture, supplied by Jesse (2026-12-22) — shown while the station-control docking lines play",
                "VoicePortraits/StationControl"),
            // Build #491 (Jesse 2026-12-22): creator profile
            // picture on main menu + loading screen.
            new CreditEntry("THE GAME",
                "Creator profile picture",
                "Jesse Middleton A.K.A. Batman",
                "Non-commercial fan project", "",
                "Creator card bottom-left of the main menu and loading screen: Jesse Middleton A.K.A. Batman, picture supplied by Jesse (2026-12-22)"),
            // Build #495 (Jesse): shield/armour/boost/cloak
            // 4 tiers in every category + their icons.
            new CreditEntry("THE GAME",
                "Shield / armour / boost / cloak tiers (Space, Sky, Ground, Underwater, Dune, Mine) + icons",
                "Jewel",
                "Non-commercial fan project", "",
                "80 new GroundFire equipment items and their icons, made for this game (2026-12-23): 4 tiers of shield, armour, boost and cloak in every category, priced on Galaxy on Fire 2's tier ladders. Names and stats are Jewel's calls"),
            // Build #496 (Jesse 2026-12-23): procedural underwater
            // station + hangar mesh, drawn in code, no download.
            new CreditEntry("THE GAME",
                "Underwater station + hangar mesh (procedural)",
                "Jewel",
                "Non-commercial fan project", "",
                "Pressure-hull water/deep station dock and underwater hangar interior (viewport, vault ribs, tanks, consoles), procedural geometry drawn in code for this game (2026-12-23) — original design, no downloaded model. The habitat dome and relay mast keep their existing credits"),
            new CreditEntry("MUSIC",
                "Batman 1989 Battle Medley", "Jesse", "Non-commercial fan work", "",
                "Medley by Jesse — original 1989 score by Danny Elfman"),
            // 2026-12-02 build #51: the Batman Begins & Dark Knight
            // Medley (54 minutes), supplied by Jesse for the Tumbler
            // (and the TDKR Bat, build #52). Fan-made medley exported
            // from a video editor — the file's own ID3 tags name the
            // title and artist ("Batman") but no composer, so none is
            // claimed here; the composer is not guessed.
            new CreditEntry("MUSIC",
                "Batman Begins & Dark Knight Medley", "Batman", "Non-commercial fan work", "",
                "Fan-made medley supplied by Jesse, played for the Dark Knight Tumbler, Dark Knight Tumbler II, Tumbler + Canon, Tumbler + Tank Tracks, TDKR THE BAT and the Batpod — the file's own tags name no composer"),
            // 2026-12-10 build #323: the RoboCop (1987) theme,
            // supplied by Jesse for the RoboCop Car (3:04, 192 kbps).
            // The file's own ID3 tags name no composer; the 1987
            // film score is by Basil Poledouris.
            new CreditEntry("MUSIC",
                "RoboCop (1987) Theme", "Basil Poledouris", "Non-commercial fan work", "",
                "The RoboCop (1987) theme, supplied by Jesse, played for the RoboCop Car — the file's own tags name no composer; the 1987 film score is by Basil Poledouris"),
            // 2026-12-12 build #372: the "Iron Man" tribute,
            // supplied by Jesse for the Iron Man vehicle (3:14,
            // 128 kbps). Jesse (2026-12-12): "Credit me for the
            // music edit but Credit the original author too" — so
            // Jesse is credited for the music edit and Black
            // Sabbath as the original author ("Iron Man", written
            // by Tony Iommi, Geezer Butler, Bill Ward and Ozzy
            // Osbourne). The file's own ID3 tags name the title
            // ("IRON MAN TRIBUTE BEST PART") but no tribute
            // performer, so the performer stays unknown — to
            // confirm, not guessed.
            new CreditEntry("MUSIC",
                "Iron Man Tribute", "Jesse Middleton A.K.A. Batman (music edit); Black Sabbath (original song)", "Non-commercial fan work", "",
                "Music edit by Jesse Middleton A.K.A. Batman — tribute to \"Iron Man\" by Black Sabbath (written by Tony Iommi, Geezer Butler, Bill Ward and Ozzy Osbourne), played for the Iron Man vehicle. The file's own tags name no tribute performer; performer to confirm (see build #372 notes)"),
            // 2026-12-13 build #383 (v375): "Ghostbusters" by
            // Ray Parker Jr., supplied by Jesse for the Ecto-1
            // (4:05, 320 kbps; the file's own tags name no
            // artist — the filename does).
            new CreditEntry("MUSIC",
                "Ghostbusters", "Ray Parker Jr.", "Non-commercial fan work", "",
                "\"Ghostbusters\" by Ray Parker Jr., supplied by Jesse, played for the Ghostbusters Ecto-1"),
            // 2026-12-13 build #383 (v375): the Ecto-1 siren,
            // supplied by Jesse (0:18; the file's own ID3 title
            // is "Ecto-1_Ecto-1A Siren Sound", no author named).
            new CreditEntry("MUSIC",
                "Ecto-1 Siren", "Unknown — supplied by Jesse", "Non-commercial fan work", "",
                "Ecto-1 siren sound (file title \"Ecto-1_Ecto-1A Siren Sound\"), supplied by Jesse, looped while the Ecto-1 is moving"),
            // 2026-12-17 build #396 (v388): the Star Trek: The
            // Original Series main title and main title/closing
            // theme, supplied by Jesse for the U.S.S. Enterprise
            // NCC-1701 (1:03 + 1:37; the files' own tags name no
            // composer — the original series theme is by
            // Alexander Courage).
            new CreditEntry("MUSIC",
                "Star Trek: The Original Series — Main Title and Closing Theme", "Alexander Courage", "Non-commercial fan work", "",
                "Star Trek: The Original Series themes, supplied by Jesse, played in order for the U.S.S. Enterprise NCC-1701, looping: 1. Original Series Main Title, 2. Main Title and Closing Theme. Theme by Alexander Courage"),
            // 2026-12-17 build #396 (v388): the Men in Black
            // main theme and closing theme, supplied by Jesse
            // for the Men in Black Flying Car (2:58 + 2:37;
            // the files' own tags name the titles but no
            // composer — the 1997 film score is by Danny
            // Elfman).
            new CreditEntry("MUSIC",
                "Men in Black — Main Theme and Closing Theme", "Danny Elfman", "Non-commercial fan work", "",
                "Men in Black themes, supplied by Jesse, played in order for the Men in Black Flying Car, looping: 1. Main Theme, 2. Closing Theme. The files' own tags name no composer; the 1997 film score is by Danny Elfman"),
            // 2026-12-17 build #396 (v388): the Armageddon
            // theme and end-of-movie music, supplied by Jesse
            // for the Armageddon Shuttle (3:08 + 2:44; the
            // first file's tag titles it Theme from
            // "Armageddon", neither file names a composer —
            // the 1998 film score is by Trevor Rabin).
            new CreditEntry("MUSIC",
                "Armageddon — Theme from Armageddon and End-of-Movie Music", "Trevor Rabin", "Non-commercial fan work", "",
                "Armageddon music, supplied by Jesse, played in order for the Armageddon Shuttle, looping: 1. Theme from Armageddon, 2. End-of-Movie Music. The files' own tags name no composer; the 1998 film score is by Trevor Rabin"),
            // 2026-12-28 (Jesse, v592): Independence Day
            // (1996) music by David Arnold, found online at
            // Jesse's request — main theme (End Credits
            // suite) in the Black Hole system, "The Day We
            // Fight Back" battle cue during Unknown Alien
            // incursions.
            new CreditEntry("MUSIC",
                "Independence Day — Main Theme (End Credits) and The Day We Fight Back", "David Arnold", "Non-commercial fan work", "https://en.wikipedia.org/wiki/Independence_Day_(soundtrack)",
                "Independence Day (1996) film score by David Arnold (conducted/orchestrated by Nicholas Dodd), found online at Jesse's request: main theme (End Credits suite, https://www.youtube.com/watch?v=u7_rZj28gOk) plays in the Black Hole system; battle cue The Day We Fight Back, film version (https://www.youtube.com/watch?v=8NpLuT6xcjA) plays during Unknown Alien incursions"),
            // 2026-12-28 (Jesse, v600): Stranger Things music
            // supplied by Jesse (Main Title file + 12-song
            // Drive playlist), Groundfire only.
            new CreditEntry("MUSIC",
                "Stranger Things — Main Title + Planet Playlist (12 tracks)", "Kyle Dixon & Michael Stein; New Order; Kate Bush; Journey; Big Giant Circles feat. Ashly Burch; Immediate Music; others as listed", "Non-commercial fan work", "https://drive.google.com/drive/folders/1Rndm4LxpT4-68NdwbTNm-JaCmfYT9CJq",
                "Supplied by Jesse, Groundfire only: Main Title (Kyle Dixon & Michael Stein) loops in the Stranger System space area; on the Stranger Things planet his playlist plays in order — Main Title, The Upside Down, Kids, Kids Two (Kyle Dixon & Michael Stein), Elegia (New Order), Running Up That Hill (Kate Bush), Separate Ways (Worlds Apart) Bryce Miller-Alloy Tracks Remix (Journey), She'll Kill You (Kyle Dixon & Michael Stein), Outside the Realm (Big Giant Circles feat. Ashly Burch), Stranger Things Official Trap Remix, Season 2 Final Trailer Music / Last Ray of Light (Immediate Music), My Demogorgon. Idea by Sarah, Jesse's wife"),
            // 2026-12-20 build #445 (v437): the Star Wars:
            // A New Hope main title, supplied by Jesse for
            // the X-Wing T-65B (5:24; the file's own tag
            // titles it "Main Title" and names no composer —
            // the 1977 film score is by John Williams).
            new CreditEntry("MUSIC",
                "Star Wars: A New Hope — Main Title", "John Williams", "Non-commercial fan work", "",
                "Star Wars: A New Hope Main Title, supplied by Jesse, played looped for the X-Wing T-65B. The file's own tags name no composer; the 1977 film score is by John Williams"),
            // 2026-12-20 build #445 (v437): the Imperial
            // March, supplied by Jesse for the TIE Fighter
            // (3:03; the file's own tags title it "The
            // Imperial March (Darth Vader's Theme)" and name
            // John Williams as composer).
            new CreditEntry("MUSIC",
                "The Imperial March (Darth Vader's Theme)", "John Williams", "Non-commercial fan work", "",
                "The Imperial March (Darth Vader's Theme) by John Williams, supplied by Jesse, played looped for the TIE Fighter"),
            // 2026-12-17 build #400 (v392): the TMNT theme,
            // supplied by Jesse for the Turtle Van (1:28).
            new CreditEntry("MUSIC",
                "Teenage Mutant Ninja Turtles Theme", "Supplied by Jesse", "Non-commercial fan work", "",
                "Teenage Mutant Ninja Turtles theme, supplied by Jesse, played looped for the TMNT Turtle Van"),
            // 2026-12-17 build #400 (v392): Transformers G1
            // Season 1 intro and outro, supplied by Jesse for
            // Optimus Prime (1:17).
            new CreditEntry("MUSIC",
                "Transformers G1 Season 1 Intro and Outro", "Supplied by Jesse", "Non-commercial fan work", "",
                "Transformers G1 Season 1 intro and outro, supplied by Jesse, played looped for Optimus Prime G1 Truck and Trailer"),
            // 2026-12-17 build #400 (v392): Arrival to Earth by
            // Steve Jablonsky, supplied by Jesse for the movie
            // Optimus rig (5:28).
            new CreditEntry("MUSIC",
                "Arrival to Earth", "Steve Jablonsky, supplied by Jesse", "Non-commercial fan work", "",
                "Arrival to Earth by Steve Jablonsky, supplied by Jesse, played looped for Optimus Prime Movie Truck and Trailer"),
            // 2026-12-17 build #400 (v392): Bumblebee by Steve
            // Jablonsky, supplied by Jesse for both Bumblebee
            // Camaros (3:59).
            new CreditEntry("MUSIC",
                "Bumblebee", "Steve Jablonsky, supplied by Jesse", "Non-commercial fan work", "",
                "Bumblebee by Steve Jablonsky, supplied by Jesse, played looped for both Bumblebee Camaros"),
            // 2026-12-17 build #401 (v393): Knight Rider main
            // title, supplied by Jesse for KITT (1:20).
            new CreditEntry("MUSIC",
                "Knight Rider Main Title", "Supplied by Jesse", "Non-commercial fan work", "",
                "Knight Rider main title theme, supplied by Jesse, played looped for Knight Rider KITT"),
            // 2026-12-17 build #401 (v393): Green Hornet 1966
            // main theme, supplied by Jesse (1:33).
            new CreditEntry("MUSIC",
                "The Green Hornet Main Theme", "Supplied by Jesse", "Non-commercial fan work", "",
                "The Green Hornet (1966) main theme, supplied by Jesse, played looped for the Green Hornet Car"),
            // 2026-11-30 (Jesse): the docking voice line that plays in
            // every hangar — "Ground crew is ready. Welcome home!" —
            // taken from Space Commander: War and Trade. Build #392
            // (2026-12-15): expanded to the full random docking /
            // undocking voice pools (male user + female station
            // flight control), extracted from Jesse's own screen
            // recording of Space Commander: War and Trade.
            new CreditEntry("MUSIC",
                "Docking / undocking voice lines",
                "Home Net Games", "Space Commander: War and Trade", "",
                "Random male user and female station docking lines and male undocking lines from Space Commander: War and Trade (Home Net Games), extracted from Jesse's screen recording of the game"),
            // 2026-11-30 (Jesse: credit every game we use data from,
            // to the original creators). The Back to the Future and
            // Magic School Bus theme files name no composer in their
            // own metadata, so both stay "Author unknown" per the
            // standing rule — the composer is not guessed. The
            // Batwing fanfare's composer comes from the MP3's own
            // ID3 tags (composer=Elliot Goldenthal, Atlantic).
            new CreditEntry("MUSIC",
                "Back to the Future theme", "Author unknown", "Back to the Future", "",
                "Theme from the film, played for the DeLorean — the file's own metadata names no composer"),
            new CreditEntry("MUSIC",
                "Magic School Bus theme", "Author unknown", "The Magic School Bus", "",
                "Theme song from the TV series, played for both Magic School Buses — the file's own metadata names no composer"),
            new CreditEntry("MUSIC",
                "Batman Forever — Main Title & Fanfare", "Elliot Goldenthal", "Batman Forever", "",
                "Main Title & Fanfare, played for the Batman Forever Batwing — composer from the file's own ID3 tags"),
            // 2026-12-01 (Jesse): his own tracks — "Ground Fire",
            // made with Suno. The menu track's own ID3 tags name
            // the title (Ground Fire) and artist (xylondraganthus);
            // the default track has no title tag (same Suno session,
            // same name by its filename), and Jesse asked to be
            // credited as the author of both.
            // 2026-12-07 (Jesse, build #215): he asked that both
            // entries say the music was made by AI with Suno.
            new CreditEntry("MUSIC",
                "Ground Fire — main menu music", "Jesse", "Made by AI with Suno", "",
                "\"Ground Fire\" by Jesse, played on the main menu"),
            new CreditEntry("MUSIC",
                "Ground Fire — default gameplay music", "Jesse", "Made by AI with Suno", "",
                "\"Ground Fire\" by Jesse, played during gameplay for every vehicle without its own track"),
            // 2026-12-05 (Jesse, build #119): his track — "Methodic
            // Hum", made with Suno, supplied by Jesse for the Vossk
            // homeworld. The file's own ID3 tags name the title
            // (Methodic Hum) and artist (xylondraganthus); Jesse
            // asked to be credited as the author, same as the
            // "Ground Fire" tracks. No composer is claimed — the
            // tags name none.
            new CreditEntry("MUSIC",
                "Methodic Hum — Vossk homeworld music", "Jesse", "Made with Suno", "",
                "\"Methodic Hum\" by Jesse, played in the Vossk homeworld"),
            // 2026-12-05 (Jesse, build #150 — Void homeworld): his
            // tracks — "The Hive's Will", made with Suno, supplied
            // by Jesse for the Void homeworld: one track for the
            // planet, one for space. Both files' own ID3 tags name
            // the same title (The Hive's Will) and artist
            // (xylondraganthus); Jesse is credited as the author,
            // same as the "Ground Fire" and "Methodic Hum" tracks.
            // No composer is claimed — the tags name none.
            new CreditEntry("MUSIC",
                "The Hive's Will — Void homeworld music (planet)", "Jesse", "Made with Suno", "",
                "\"The Hive's Will\" by Jesse, played on the Void homeworld (planet)"),
            new CreditEntry("MUSIC",
                "The Hive's Will — Void homeworld music (space)", "Jesse", "Made with Suno", "",
                "\"The Hive's Will\" by Jesse, played in Void space"),
            // 2026-12-08 (Jesse, build #277): his tracks — "Deep
            // Blue Discovery" and "Red Planet Whispers", made with
            // Suno, supplied by Jesse. "Deep Blue Discovery" is
            // the Terran homeworld's underwater music, played while
            // diving on Terran — and, since build #303 (Jesse),
            // also the Water World's whole-world music, played
            // throughout Water (surface, diving, space); "Red
            // Planet Whispers" is the Mars homeworld's music. Both
            // files' own metadata name no
            // title or artist (the Deep Blue Discovery file's
            // comment tag says only "made with suno"), so Jesse is
            // credited as the author, same as the "Ground Fire",
            // "Methodic Hum" and "The Hive's Will" tracks. The
            // entries say the music was made by AI with Suno, per
            // the #215 wording Jesse asked for. No composer is
            // claimed — the files name none.
            new CreditEntry("MUSIC",
                "Deep Blue Discovery — Terran underwater and Water World music", "Jesse", "Made by AI with Suno", "",
                "\"Deep Blue Discovery\" by Jesse, played while diving on the Terran homeworld and throughout the Water World"),
            new CreditEntry("MUSIC",
                "Red Planet Whispers — Mars homeworld music", "Jesse", "Made by AI with Suno", "",
                "\"Red Planet Whispers\" by Jesse, played on Mars"),
            // 2026-12-23 (Jesse, build #511): his track —
            // "Station Quiet", supplied by Jesse for Terran and
            // Midorian (Mido) space stations. The file's own
            // metadata names no title or artist, so Jesse is
            // credited as the author, same as his other tracks.
            // No composer is claimed — the file names none, and
            // no Suno wording is claimed either (unlike the
            // tracks above, nothing in the file says how it was
            // made).
            new CreditEntry("MUSIC",
                "Station Quiet — Terran and Mido space-station music", "Jesse", "Supplied by Jesse", "",
                "\"Station Quiet\" by Jesse, played while docked at Terran and Midorian (Mido) space stations"),
            // 2026-12-15 (Jesse, build #394): his four Dune
            // (1984) tracks, supplied by Jesse, played as the
            // Dune System's music playlist in his screenshot
            // order, looping. The files' own tags name no
            // artist; the 1984 film score is by Toto, with the
            // "Prophecy Theme" by Brian Eno, Daniel Lanois and
            // Roger Eno.
            new CreditEntry("MUSIC",
                "Dune (1984) — Dune System music playlist", "Toto; Brian Eno, Daniel Lanois and Roger Eno (Prophecy Theme)", "Non-commercial fan work", "",
                "Supplied by Jesse, played in order throughout the Dune System (planet and space), looping: 1. Intro - Opening Credits - Princess Irulan, 2. Main Theme, 3. Big Battle, 4. Prophecy Theme. Score from Dune (1984) by Toto; Prophecy Theme by Brian Eno, Daniel Lanois and Roger Eno"),
            // 2026-12-01 (Jesse): the seaQuest DSV opening theme
            // (the pilot "To Be or Not to Be" opening credits),
            // played for the SeaQuest submarine. The file's own ID3
            // tags name no composer, so the composer was verified
            // from the show's records instead: John Debney composed
            // the seaQuest DSV main title theme and won the 1994
            // Emmy for Outstanding Individual Achievement in Main
            // Title Theme Music for it (Emmys.com / Wikipedia).
            new CreditEntry("MUSIC",
                "seaQuest DSV — Opening Theme (The Pilot: To Be or Not to Be)", "John Debney", "seaQuest DSV", "",
                "Opening theme from the TV series, played for the SeaQuest submarine"),
            // 2026-12-02 (Jesse): takeoff roar for the drive-to-fly
            // sound — real F-16 takeoff recording. No free Harrier
            // recording exists (Wikimedia Commons / Freesound /
            // Openverse searched); this is the closest free
            // military-jet takeoff, CC0.
            new CreditEntry("SOUND EFFECTS",
                "F16 takeoff 1", "Sandermotions", "CC0",
                "https://freesound.org/people/Sandermotions/sounds/275990/",
                "F-16 fighter jet takeoff recording, trimmed to the spool-up into full roar (7 s) — played when a vehicle goes from driving to fly mode"),
            // 2026-12-04 (build #98, Jesse): muscle / jet / action
            // sounds — every downloaded clip below is credited with
            // its author, license and source link (see SOUNDS.md in
            // build98/). Loops are .ogg (gapless), one-shots .mp3;
            // all peak-normalized to -1 dBFS at stage time.
            // 2026-12-04 (build #104, Jesse): the two muscle-car
            // sounds were replaced by layered turbine-whine + V8
            // sounds (see BUILD104_NOTES.md). No movie audio is used
            // anywhere — the film Tumbler sound is copyrighted, so
            // these are the closest freely-licensed turbine + V8
            // combinations, credited honestly for what they are.
            new CreditEntry("SOUND EFFECTS",
                "Start-up Sound - U.S. Army M1A1 Tank - Gas Turbine Engine", "adr1911", "CC0",
                "https://freesound.org/people/adr1911/sounds/542582/",
                "Real M1A1 Abrams gas-turbine start (spool-up into ignition roar) — the turbine whine over the V8 crank in the engine-start sound. NOT the movie Tumbler — no free recording of it exists"),
            new CreditEntry("SOUND EFFECTS",
                "Starting of Ford V8 5 Liter engine", "noiseloop", "CC BY 3.0",
                "https://freesound.org/people/noiseloop/sounds/455925/",
                "Ford V8 crank + roar, now the V8 layer under the M1A1 turbine start — played once when the player starts driving"),
            new CreditEntry("SOUND EFFECTS",
                "Jet Turbine Noise", "qubodup", "CC0",
                "https://freesound.org/s/205581",
                "Steady jet-turbine test noise — the turbine whine over the V8 loop in the driving loop. NOT the movie Tumbler — no free recording of it exists"),
            new CreditEntry("SOUND EFFECTS",
                "Car Engine - V8 High Revs (loop)", "vinish.dev", "CC BY 4.0",
                "https://vinish.dev/free-sound-effects/car-engine-loops",
                "V8 high-rev engine loop, now the V8 body under the turbine whine — loops while the player is driving on the ground, pitch follows speed"),
            new CreditEntry("SOUND EFFECTS",
                "G09-07-Constant Jet Noise", "craigsmith", "CC0",
                "https://freesound.org/people/craigsmith/sounds/437900/",
                "Steady jet engine noise, crossfaded into a seamless 9 s loop, pitch follows speed — loops while the player is flying"),
            new CreditEntry("SOUND EFFECTS",
                "Car Brakes sqeak screech squeal stop", "WavJunction.com", "CC0",
                "https://freesound.org/people/WavJunction.com/sounds/456764/",
                "Brake squeal, trimmed to the strongest 3 s squeal — played when the player presses BRAKE while driving on the ground"),
            new CreditEntry("SOUND EFFECTS",
                "RISER SWOOSH", "johnjohnfm", "CC BY 4.0",
                "https://freesound.org/people/johnjohnfm/sounds/837887/",
                "White-noise riser sweeping up in frequency and volume, trimmed to the 3 s sweep — played when the player presses BOOST"),
            new CreditEntry("SOUND EFFECTS",
                "Transition,action,jump,pitch-shift,short,shimmer,whoosh,positive,soft", "CJDeets", "CC0",
                "https://freesound.org/people/CJDeets/sounds/449645/",
                "Shimmer whoosh — played when the stealth cloak engages"),
            new CreditEntry("SOUND EFFECTS",
                "Laser - Pew", "vinish.dev", "CC BY 4.0",
                "https://vinish.dev/free-sound-effects/lasers-and-blasters",
                "Laser pew — played for every laser-type primary (WeaponDef.IsLaser) when the player fires"),
            new CreditEntry("SOUND EFFECTS",
                "BigGun", "Willary1", "CC0",
                "https://freesound.org/people/Willary1/sounds/342184/",
                "Big machine-gun burst — played for every gun-type primary (any fitted primary that is not a laser) when the player fires"),
            new CreditEntry("SOUND EFFECTS",
                "BGM 71 TOW Missile Launch 1 (less echo)", "qubodup", "CC0",
                "https://freesound.org/people/qubodup/sounds/67542/",
                "Real BGM-71 TOW missile launch, from public-domain US military video material — played when the player fires a missile"),
            new CreditEntry("SOUND EFFECTS",
                "airport5quiet.mp3", "NoiseCollector", "CC BY 3.0",
                "https://freesound.org/people/NoiseCollector/sounds/73288/",
                "Jet landing at Palm Beach International Airport, trimmed to the 4 s landing roar — played when the vehicle switches from FLY to DRIVE mode. NOT a Harrier recording: no free Harrier landing exists, this is the closest free jet-landing recording"),
            new CreditEntry("SOUND EFFECTS",
                "Whoosh - Slow Pass", "vinish.dev", "CC BY 4.0",
                "https://vinish.dev/free-sound-effects/whooshes-and-swings",
                "Slow stereo whoosh pass — played when an AIR STUNT maneuver starts"),
            new CreditEntry("SOUND EFFECTS",
                "R03-19-Old Auto Tire Skid", "craigsmith", "CC0",
                "https://freesound.org/s/481668/",
                "Classic car tire skid (Hollywood optical/mag effects from the 1930s-'60s, digitized by USC Cinema), trimmed to the longer skid — played when a DRIVE STUNT maneuver starts"),
            new CreditEntry("SOUND EFFECTS",
                "Retro, Space Wormhole 01", "LilMati", "CC0",
                "https://freesound.org/people/LilMati/sounds/461012/",
                "Retro space wormhole sweep — played when the Khador jump fires"),
            // 2026-12-04 (build #98, Jesse): the water splashes,
            // REPLACED — the old single vinish.dev "Water - Big
            // Splash" (CC BY 4.0, credited 2026-12-01) is retired;
            // these two downloaded sounds take its place, one per
            // direction of the transition.
            new CreditEntry("SOUND EFFECTS",
                "Big Water Splash", "qubodup", "CC0",
                "https://freesound.org/people/qubodup/sounds/442773/",
                "Large water splash — played when the vehicle splashes INTO the water (dive entry from ground or fly)"),
            new CreditEntry("SOUND EFFECTS",
                "Water Splash", "AardsReal", "CC0",
                "https://freesound.org/people/AardsReal/sounds/829676/",
                "Short splash for something splashing out of the water — played when the vehicle comes UP OUT of the water (surfacing, beach exit, FLY from a dive)"),
            // 2026-12-04 (build #106, Jesse): underwater movement
            // loop + sonar ping. The loop is two layers from the
            // same Hollywood vintage submarine-effects set (USC
            // Cinema, digitized by craigsmith): a deep propeller
            // throb over a steady motor whirr, crossfaded into a
            // seamless 8 s loop. The ping is a REAL 625 Hz active
            // sonar ping (Peter_Gross), trimmed to a single ping.
            new CreditEntry("SOUND EFFECTS",
                "S34-28 Submarine propeller under water", "craigsmith", "CC0",
                "https://freesound.org/people/craigsmith/sounds/675797/",
                "Submarine propeller under water (Hollywood vintage effects, USC Cinema) — the deep propeller throb in the underwater movement loop, which plays while the player is diving and moving, pitch follows speed"),
            new CreditEntry("SOUND EFFECTS",
                "G45-20-Submarine Motor Underwater", "craigsmith", "CC0",
                "https://freesound.org/people/craigsmith/sounds/438722/",
                "Submarine motor underwater, steady whirr muffled by the water (Hollywood vintage effects, USC Cinema) — the midrange body under the propeller throb in the underwater movement loop"),
            new CreditEntry("SOUND EFFECTS",
                "Sonar_pings", "Peter_Gross", "CC0",
                "https://freesound.org/people/Peter_Gross/sounds/12677/",
                "A real 625 Hz active sonar ping, trimmed to a single ping — sounds every 5 seconds while the player is diving"),
            // 2026-11-30 (Jesse: credit every game we use data from,
            // to the original creators). Each creator below was
            // verified from that game's own files — package/bundle
            // ID or an in-file copyright string — never from memory.
            // 2026-12-05 build 124: stations added to the GoF2
            // credit — the Vossk station mesh shapes every building
            // in the Vossk homeworld and both space stations (the
            // Terran station is the Binon station), including their
            // emissive and lights sub-meshes.
            // 2026-12-08 build 258: Mars gets its own station —
            // the Decimus station (GoF2 station 005 terran) — so
            // the four space stations are Binon (Terran), Vossk,
            // Void and Decimus (Mars). Same KritoJPK source, so
            // no new credit is owed; the wording below is extended.
            // 2026-12-08 build 257: three more stations — the
            // Nehébru station (GoF2 station 000 nivelian, Nivelian),
            // the Var Hastra station (GoF2 station 078 midorian,
            // Midorian) and the pirate outpost (GoF2
            // station_pirates.aem, Pirate) — so the seven space
            // stations are Binon, Vossk, Void, Decimus, Nehébru,
            // Var Hastra and the pirate outpost. Same KritoJPK
            // source, so no new credit is owed; wording only.
            // 2026-12-08 build 264: one more station — the
            // Kaamo Club station (GoF2 station_kaamo_club.aem,
            // stations.bin index 108, Shima system, Kaamo) — so
            // the eight space stations are Binon, Vossk, Void,
            // Decimus, Nehébru, Var Hastra, the pirate outpost
            // and the Kaamo Club. Same KritoJPK source, so no
            // new credit is owed; wording only. Its texture is
            // the Midorian diffuse atlas (shared with the Var
            // Hastra station — the Kaamo Club sits in Midorian
            // space); it stages base + emissive only — no
            // diffuse lights_add file exists, its animated neon
            // signage (fx_anim set, tex_player_station_fx.aei)
            // was a follow-up. 2026-12-08 build 300 (Jesse):
            // that follow-up is DONE — the fx_anim set (FxAnim,
            // FxAnimAlpha, FxAnimEmissive, fx_anim_add-derived
            // LightsAdd) is staged with its own fx texture and
            // wired through a dedicated FX pass. Same KritoJPK
            // source, so no new credit is owed. The Kaamo
            // jumpgate emblem (gold casino chip + spade) is an
            // INVENTED original mark, not official Fishlabs art
            // — no credit owed.
            // 2026-12-08 build 266: one more station — the
            // Coppolite station (GoF2 station 009 terran,
            // stations.bin index 9, Terran system, Water World) — so
            // the nine space stations are Binon, Vossk, Void,
            // Decimus, Nehébru, Var Hastra, the pirate outpost,
            // the Kaamo Club and the Coppolite. Same KritoJPK
            // source, so no new credit is owed; wording only. Its
            // texture is the Terran diffuse atlas (shared with the
            // Binon and Decimus stations); it stages base +
            // emissive + lights_add. The Water jumpgate emblem is
            // the gem as-is (a faceted aqua crystal; the wave mark
            // reads clearly in the emblem crop) — generated, no
            // credit owed.
            // 2026-12-08 build 265: seven more stations - the
            // Emisto station (GoF2 station 006 terran, Octopod),
            // the Taygete station (station 008 terran, Grey), the
            // GoF2 station 037 terran (Bobolian), the GoF2 station
            // 010 terran (Leonid), the GoF2 station 035 terran
            // (Occular) and the GoF2 station 036 terran (Old Ones)
            // - so the sixteen space stations are Binon, Vossk,
            // Void, Decimus, Nehébru, Var Hastra, the pirate
            // outpost, the Kaamo Club, the Coppolite, the Emisto,
            // the Taygete, 037, 010, 035 and 036. Same KritoJPK
            // source, so no new credit is owed for the six GoF2
            // meshes; wording only. The sixteenth station, Ceti's,
            // is NOT a GoF2 mesh - it is the real NASA ISS (A),
            // downloaded from NASA 3D Resources (public domain),
            // credited in its own DOWNLOADED MODELS entry below.
            // 2026-12-12 (build #377 — Sol planet worlds): no
            // new station mesh is downloaded — the seven Sol
            // worlds REUSE seven existing station meshes
            // (Mercury the Taygete/Grey station, Venus the Var
            // Hastra/Midorian station, Jupiter the GoF2
            // station 037/Bobolian station, Saturn the GoF2
            // station 010/Leonid station, Uranus the
            // Nehébru/Nivelian station, Neptune the Ceti
            // station — the NASA ISS, credited in its own
            // DOWNLOADED MODELS entry below — and Pluto the
            // GoF2 station 035/Occular station), so the count
            // stays sixteen distinct station meshes, now
            // serving twenty-three worlds' space stations
            // (the four copy worlds reuse their sources' too).
            // Same sources, so no new credit is owed; wording
            // only.
            // The Midorian jumpgate emblem is NOT a Fishlabs asset
            // — it is a fan recreation by Forrixxx (ArtStation),
            // credited in its own entry below.
            // 2026-12-05 build 155: turrets added — the turret
            // meshes and their 256² textures are from the Galaxy on
            // Fire 2 v1.1.4 iOS IPA (the game's own files).
            // 2026-12-06 build 172: hangars added — the Terran and
            // alien hangar meshes and their 1024² textures are from
            // the same iOS IPA; the Void hangar is built from the
            // alien hangar mesh in Void pink.
            // 2026-12-08 build 305: the space hangars are replaced
            // with GoF2's own full multi-part hangar sets (Terran,
            // Vossk, Midorian, Nivelian — base + lights + alpha
            // sub-meshes) from the game's hangar asset pack; the
            // Void hangar is the Vossk set in Void pink.
            new CreditEntry("SOURCE GAMES",
                "Galaxy on Fire 1 (Galaxy on Fire 3D) — Terdan / Baltone / Vilessk / Solecci quadrants, 100 systems",
                "DS Fishlabs (game); Galaxy on Fire Wiki",
                "Fan-project / non-commercial scope; wiki information credited",
                "https://galaxyonfire.wiki.gg/wiki/Galaxy_on_Fire_3D",
                "Quadrants, systems, planets, stations and inhabitants follow the Galaxy on Fire Wiki quadrant and system pages (Terdan, Baltone, Vilessk, Solecci; galaxyonfire.fandom.com, the pre-migration host of the wiki.gg pages) — all 100 systems with real planet and station names; ground-town names creative except shared pirate towns on outlaw worlds"),
            new CreditEntry("SOURCE GAMES",
                "Galaxy on Fire: Alliances — Shroud Nebula systems (adapted)",
                "DS Fishlabs (game); Galaxy on Fire Wiki",
                "Fan-project / non-commercial scope; wiki information credited",
                "https://galaxyonfire.wiki.gg/wiki/Galaxy_on_Fire:_Alliances",
                "Alliances was a procedural MMO (200,000+ planets) with no canonical named system list; searched again 2026-12-18 — canon names are region/server level only (Shroud Nebula, Inner Realm, Bajeefawio1, server worlds Prima Luce / Fiat Lux / Aurora / Warzone 2). The Terran/Nivelian/Vossk home systems, Shroud Nebula, Inner Realm, Void Cluster, Bajeefawio1 and Citadel are flagged adaptations from the wiki setting, not canon names"),
            new CreditEntry("SOURCE GAMES",
                "DEEP: Submarine Odyssey — Kappa underwater stations (adapted)",
                "DS Fishlabs (game); Galaxy on Fire Wiki",
                "Fan-project / non-commercial scope; wiki information credited",
                "https://galaxyonfire.wiki.gg/wiki/DEEP:_Submarine_Odyssey",
                "DEEP is one underwater world, Kappa, with 200 advertised stations and no accessible name roster (searched again 2026-12-18; Faithful Rebels is the only documented station name); Colonial Navy, Rebel (Faithful Rebels), Pirate and Aquarian waters are flagged faction groupings placed as underwater stations in the Terran Outpost ocean"),
            new CreditEntry("SOURCE GAMES",
                "Galaxy on Fire 2 — ships, weapons, equipment, commodities, stations, turrets, hangars",
                "Fishlabs", "Galaxy on Fire 2", "",
                "59 ships plus the 7 GoF2 capital ships (Terran/Vossk/Nivelian/Midorian freighters, Terran/Vossk battleships — build #518; Terran carrier, Supernova sn_carrier_terran_1/2/3 — build #519), 80 weapons, 66 equipment items, 86 commodities, and faction and species names — data from the game's own files (package net.fishlabs.gof2hdallandroid2012). Ship meshes and their 2048² textures are from the KritoJPK GOF2-FHD-Android release GOF2FHD11102026 (github.com/KiritoJPK/GOF2-FHD-Android/releases/tag/GOF2FHD11102026) — the stock APK held only 4 ship textures; the FHD build's OBB holds a unique texture per ship. Station meshes and their 1024² textures are from the same KritoJPK release — the Vossk station mesh shapes every building in the Vossk homeworld, and the sixteen distinct space-station meshes are the Binon station (Terran), the Vossk station (Vossk), the Void station (Void, build #160, with its own glow texture for the emissive pass), the Decimus station (Mars, build #258), the Nehébru station (Nivelian, build #257), the Var Hastra station (Midorian, build #257), the pirate outpost (Pirate, build #257, with its own 2048² pirates diffuse texture), the Kaamo Club station (Kaamo, build #264, base + emissive only — no lights_add file exists), the Coppolite station (Water World, build #266), the Emisto station (Octopod, build #265), the Taygete station (Grey, build #265), the GoF2 station 037 terran (Bobolian, build #265), the GoF2 station 010 terran (Leonid, build #265), the GoF2 station 035 terran (Occular, build #265) and the GoF2 station 036 terran (Old Ones, build #265), including their emissive and lights sub-meshes. The sixteenth station mesh, Ceti's, is the real NASA ISS - credited in its own DOWNLOADED MODELS entry below. Build #377's seven Sol planet worlds download no new station mesh: Mercury reuses the Taygete (Grey) station, Venus the Var Hastra (Midorian) station, Jupiter the GoF2 station 037 (Bobolian) station, Saturn the GoF2 station 010 (Leonid) station, Uranus the Nehébru (Nivelian) station, Neptune the Ceti station (the NASA ISS) and Pluto the GoF2 station 035 (Occular) station — sixteen distinct meshes serving twenty-three worlds. The Liberator guided-missile mesh and its 1024² diffuse texture (build #416) are Galaxy on Fire 2's own v_guided_missile (Valkyrie) from the same KritoJPK FHD OBB. Turret meshes and their 256² textures are from the Galaxy on Fire 2 v1.1.4 iOS IPA (the game's own files) — the Hammerhead, L'ksaar, Valkyrie auto-turret, Matador and plasma-collector models. Hangar meshes and their 1024² textures are from the same iOS IPA — the Terran hangar and the alien (Vossk) hangar, including their lights sub-meshes; the Void hangar is built from the alien hangar mesh in Void pink (build #172). Valkyrie Station exterior (v_station_battlestation) and hangar interior (v_hangar_battlestation) meshes + 1024² textures are Galaxy on Fire 2 Valkyrie DLC files from the same KritoJPK FHD OBB (v614, Jesse). Build #305 replaced all four space hangars with GoF2's own full multi-part hangar sets (Terran, Vossk, Midorian, Nivelian — base + lights + alpha sub-meshes, from the game's hangar asset pack); the Void hangar is the Vossk set in Void pink, and the Terran set is the default space hangar for every other world. Firing sound effects for primaries, secondaries and turrets (player and enemy fire included) — each GoF2 weapon's own original bank sample — and the collision sound, are also from the game's own audio banks (FMOD_GOF2_SFX_SPACE.fsb, FMOD_GOF2_DLC_SFX.fsb, FMOD_GOF2_DLC2_SFX.fsb). The Void docking voice line (build #184) is the Void vocal from the main-story mission-24 radio dialogue in the game's own voice bank (FMOD_GOF2_VOICE_eng.fsb, RADIO_24_0) — the unintelligible alien speech immediately before Keith Maxwell’s \"They don’t sound too friendly, do they?\" (RADIO_24_1). It replaces the build #175 Cornelius Tenner line (\"Boss, a ship is approaching!\", MISSION_VOID_SYSTEM_DLG_7_0) The purple glyph text shown with the periodic Void vocal (build #304) is the same mission-24 radio dialogue art from the game's own files; the Void agent portrait was replaced build #491 with a picture supplied by Jesse."),
            // 2026-12-08 (build #261 — hangar lounges, Jesse): the
            // lounge agents' voices, names and portraits are from
            // the Galaxy on Fire games' own files, under the same
            // fan-project / non-commercial scope as the other GoF2
            // assets above. There is no separate CC license link
            // for these game assets — the entries record the author
            // (Fishlabs / DS Fishlabs) and the source game.
            new CreditEntry("SOURCE GAMES",
                "Galaxy on Fire 2 — Space Lounge agent voice lines",
                "Fishlabs", "Galaxy on Fire 2", "",
                "The lounge greeting lines (336), UI voice barks (9) and lounge ambience loops are from Galaxy on Fire 2 (Fishlabs) — the game's own audio banks FMOD_GOF2_LOUNGE_eng.fsb, FMOD_GOF2_VOICE_eng.fsb and FMOD_GOF2_SFX_STATION_LOUNGE.fsb in the FHD Android OBB (package net.fishlabs.gof2hdallandroid2012). Used under the game's fan-project / non-commercial scope."),
            // Build #463 (Jesse): the original GoF2 agent portraits.
            new CreditEntry("SOURCE GAMES",
                "Galaxy on Fire 2 — Space Lounge agent portraits",
                "Fishlabs", "Galaxy on Fire 2", "",
                "The lounge agents' portraits are Galaxy on Fire 2's own bar-visitor character textures (visitor_*.aei for Terran male/female, Grey and Bobolan; Vossk, Nivelian and Multipod portraits were replaced build #491 with pictures supplied by Jesse, and Midorian agents (new build #491) use a Jesse-supplied picture) from the FHD Android OBB (package net.fishlabs.gof2hdallandroid2012) — Galaxy on Fire 2 has no 2D character portraits, so these bar-visitor silhouettes are its original agent art, shown brightened over a lounge-blue backdrop. Used under the game's fan-project / non-commercial scope."),
            // v677 (Jesse 2027-01-01): custom space backdrops.
            new CreditEntry("CUSTOM ART",
                "Custom faction / system space backdrops (v677-v678)",
                "Jewel (custom art for Jesse)",
                "Original procedural art; Galaxy on Fire 2 backdrops used as colour reference only",
                "",
                "Terran, Vossk, Nivelian, Midorian, Pirate, Kaamo and Void faction backdrops, plus a custom backdrop similar to each Galaxy on Fire 2 system skybox group (000-010, Void purple included), are original procedural nebula art made by Jewel for Jesse, with the original Galaxy on Fire 2 backdrops (Fishlabs) used only as colour reference. The custom Midorian backdrop is the default for space areas with no backdrop of their own. v678 includes every space area: Valkyrie custom similar to its GoF2 orange, Supernova/Ginoya custom similar to its reddish orange, plus Stranger, Black Hole, Dune, Deep, Sol, Mars, Grey, Neox, GoF1 and Alliances customs."),
            new CreditEntry("SOURCE GAMES",
                "Galaxy on Fire 2 — Space Lounge agent names",
                "Fishlabs", "Galaxy on Fire 2", "",
                "Agent names from agents.bin and the names_*.bin name pools in the Galaxy on Fire 2 FHD Android OBB (package net.fishlabs.gof2hdallandroid2012). Bar-visitor character models are from the same OBB. Used under the game's fan-project / non-commercial scope."),
            new CreditEntry("SOURCE GAMES",
                "Galaxy on Fire 3D — Character portraits",
                "Fishlabs", "Galaxy on Fire 3D", "",
                "The 28 small character portraits formerly shown in the hangar lounges are from Galaxy on Fire 3D (the first Galaxy on Fire game, iOS v1.1.5), main_menu.aei; since build #463 the lounges show Galaxy on Fire 2's own bar-visitor portraits instead. Used under the game's fan-project / non-commercial scope."),
            new CreditEntry("SOURCE GAMES",
                "Galaxy on Fire 3: Manticore — Character portraits",
                "DS Fishlabs", "Galaxy on Fire 3: Manticore", "",
                "The large character portraits formerly shown in the hangar lounges are from Galaxy on Fire 3: Manticore — data from the game's own files (package com.dsfishlabs.gofmanticore); since build #463 the lounges show Galaxy on Fire 2's own bar-visitor portraits instead. Used under the game's fan-project / non-commercial scope."),
            // 2026-12-08 build 257: the Midorian jumpgate emblem is
            // a FAN recreation, not a Fishlabs asset — the Mido
            // Confederation logo by Forrixxx on ArtStation, redrawn
            // for the in-game emblem plaque. Credited as fan-made.
            new CreditEntry("FAN ART",
                "Mido Confederation logo (Midorian jumpgate emblem)",
                "Forrixxx", "Fan recreation (not official Fishlabs art)",
                "https://forrixxx.artstation.com/albums/9487574",
                "Fan-made logo of the Mido Confederation from Galaxy on Fire 2 by Forrixxx on ArtStation — the in-game Midorian jumpgate emblem plaque is redrawn from it (grey bowtie, white ring, gold disc)"),
            // 2026-12-15 (build #390 / v382 — Dune system): the
            // 24-planet Dune list follows the fan-made Known
            // Universe map; town/planet detail checked against
            // the Daniels gazetteer. No licence or link was
            // stated for either, so none is claimed here.
            new CreditEntry("FAN ART",
                "Dune Known Universe map — Dune System planet list",
                "Jumping Puzzle (/u/Garrus1138)",
                "Fan work — no licence stated", "",
                "Fan-made map of the Dune Known Universe by Jumping Puzzle (/u/Garrus1138) — the Dune System's 24 planets follow it; planet and town detail from the Daniels gazetteer"),
            // 2026-12-18 (build #402 / v394 — Jesse: GoF2
            // systems in 394): the 34 Galaxy on Fire 2 systems
            // and their planets between Astere and Midorian
            // follow the Galaxy on Fire Wiki Systems (GOF2)
            // table; Jesse's source is the wiki.gg Galaxy on
            // Fire 2 page. Fan wiki information, credited.
            new CreditEntry("SOURCE GAMES",
                "Galaxy on Fire 2 — 34 systems and their planets (Aquila to Skor Terpa)",
                "Galaxy on Fire Wiki contributors",
                "Fan wiki information",
                "https://galaxyonfire.fandom.com/wiki/Systems_(GOF2)",
                "System, planet, security, station tech, jumpgate and plasma data from the Galaxy on Fire Wiki Systems (GOF2) table (Jesse's source: https://galaxyonfire.wiki.gg/wiki/Galaxy_on_Fire_2) — the 34 GoF2 systems sit between Astere and Midorian on the Galaxy Map; Shima/Kaamo is the existing Kaamo World"),
            // 2026-12-18 (build #403 / v395 — Jesse: Galaxy on
            // Fire 3 Neox Sector): the 25 Neox systems between
            // the GoF2 systems and Midorian follow Jesse's Neox
            // Sector map (positions/nebulae from the game's
            // galaxy-map scene, unlock order and bosses from
            // the game data, per the map) and his link. Map
            // and information credited; ground towns creative.
            new CreditEntry("SOURCE GAMES",
                "Galaxy on Fire 3: Manticore — Neox Sector systems (Anchorage to Rupture)",
                "DS Fishlabs (game); Neox Sector map supplied by Jesse",
                "Fan-project / non-commercial scope; map information credited",
                "https://share.google/hfij7jePVezR0vj7i",
                "The 25 Galaxy on Fire 3 Neox Sector locations — Anchorage, Lazuline, Najaden Paradise, Icicles, Paragon, Neo Vegas, Geminus, Porros Port, Phoenix Station, Thorn, Rhea, Survey Main, S'Spill, Nova, Transit 12, Qhufu's Thirst, Colossus, Cornucopia, Sapphire, Mkkt Bkkt Club, Incident Ash, Ornoth Origin, Orpheus, Shharrt and Rupture — follow Jesse's Neox Sector map (positions and nebulae from the Galaxy on Fire 3 galaxy-map scene in the game files; unlock order and bosses from the game data) and his link https://share.google/hfij7jePVezR0vj7i. Trim (Sh'Gaal), Porros (Khador) and Rigant (Ti-Nung) areas, descriptions and bosses are the map's; ground-town names are creative. The Neox systems sit between the Galaxy on Fire 2 systems and Midorian on the Galaxy Map, on their own Galaxy on Fire 3 — Neox category pages"),
            new CreditEntry("SOURCE GAMES",
                "Galaxy on Fire — ships, weapons, equipment, commodities",
                "Fishlabs", "Galaxy on Fire", "",
                "17 ships, 18 weapons, 3 equipment items, 2 commodities — data from the game's own files (bundle ID www.fishlabs.net.GalaxyOnFire)"),
            new CreditEntry("SOURCE GAMES",
                "Galaxy on Fire 3: Manticore — ships and icons",
                "DS Fishlabs", "Galaxy on Fire 3: Manticore", "",
                "79 ships with in-pack icons — data from the game's own files (package com.dsfishlabs.gofmanticore)"),
            new CreditEntry("SOURCE GAMES",
                "Space Commander: War and Trade — ships",
                "Home Net Games", "Space Commander: War and Trade", "",
                "27 ships — data from the game's own files (package com.HomeNetGames.SpaceCommander). The Mech (Mech_12 from the game's misc folder) was paneled watertight from the game's own mesh. The docking voice line is credited separately under MUSIC. Firing sound effects (laser, ion, plasma, rocket launch) are also from the game's own files."),
            new CreditEntry("SOURCE GAMES",
                "Deep (Deep 3D Submarine Odyssey) — submarines, weapons, equipment, crush depth",
                "Fishlabs Entertainment GmbH", "Deep 3D Submarine Odyssey", "",
                "11 submarines, 16 weapons, 28 equipment items, 38 commodities, and the crush-depth mechanic — data from the game's own files (\"Designed and developed by FISHLABS Entertainment GmbH\", 2007). The harpoon firing sound is also from the game's own files (data/sound/harpoon.amr, 2007). 19 sea-creature meshes (build #273) are credited individually under DOWNLOADED MODELS"),
            new CreditEntry("DOWNLOADED MODELS",
                "1989 Batmobile", "kulonee", "CC-BY",
                "https://sketchfab.com/3d-models/batmobile-jet-car-1989-2e82d07ed190408e95cdb406c44aefec",
                "Fan-made model by kulonee"),
            // 2026-12-02 build #51: Dark Knight Tumbler — Sketchfab
            // "Batmobile-The Dark Knight Tumbler" by Gravity Jack,
            // CC Attribution 4.0 (commercial use allowed, author
            // must be credited — verified from the Sketchfab API,
            // license slug "by"). 10,118 triangles, 5,742 vertices.
            new CreditEntry("DOWNLOADED MODELS",
                "Batmobile — The Dark Knight Tumbler", "Gravity Jack", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/batmobile-the-dark-knight-tumbler-7ae346a9724a40faa467a3107dfb09e9",
                "Fan-made model by Gravity Jack — based on the Tumbler from The Dark Knight movie trilogy"),
            // 2026-12-10 build #323: RoboCop Car — the 1986 Ford
            // Taurus police cruiser from RoboCop (1987). AUTHOR AND
            // LICENSE UNKNOWN: the GLB Jesse supplied
            // (Robocop_car_0_pn0n.glb) was re-exported with trimesh
            // (generator https://github.com/mikedh/trimesh), which
            // stripped the author / license / source URL from the
            // file — no author, copyright or license metadata is
            // embedded in it, and no matching Sketchfab page could
            // be confirmed from the file. Jesse to confirm the
            // source, author and license; the entry must be updated
            // once he does. 79,957 triangles, 52,439 vertices.
            new CreditEntry("DOWNLOADED MODELS",
                "RoboCop Car", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse — the 1986 Ford Taurus police cruiser from RoboCop (1987), black, red/blue roof light bar, push bar"),
            // 2026-12-11 build #364: Iron Man — Jesse's red-arm
            // repaint conversion (2026-11-11) of the Iron Man GLB
            // he supplied (iron_man__1__1_2osg.glb). AUTHOR AND
            // LICENSE UNKNOWN: the supplied file and its README
            // name no author, license or source URL. Jesse to
            // confirm the source, author and license; the entry
            // must be updated once he does. 142,841 triangles,
            // 164,455 vertices.
            new CreditEntry("DOWNLOADED MODELS",
                "Iron Man", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse — Iron Man powered suit in a prone flying pose, red/gold armour, Jesse's red-arm repaint conversion"),
            // 2026-12-13 build #382 (v374): Atreides
            // Ornithopter — Sketchfab "Atreides Ornithopter"
            // by narchl, CC-BY-4.0 (author, license and source
            // verified from the GLB asset.extras; supplied by
            // Jesse). 43,953 triangles, 88,314 vertices.
            new CreditEntry("DOWNLOADED MODELS",
                "Atreides Ornithopter", "narchl", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/atreides-ornithopter-07403015ec1d48098704aa6e621eb375",
                "Fan-made model by narchl — the Atreides ornithopter from Dune, eight flapping wings and landing legs"),
            // 2026-12-13 build #383 (v375): Ghostbusters Ecto-1
            // — Sketchfab model by -X-ScornGames, CC-BY-4.0
            // (author, license and source verified from the GLB
            // asset.extras; supplied by Jesse). Decimated from
            // 1,478,466 to 149,999 triangles, 81,893 vertices.
            new CreditEntry("DOWNLOADED MODELS",
                "Ghostbusters Ecto-1", "-X-ScornGames", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/gh0sthunterambulance-2cdd0999e31c4d32be747b9fa733f90d",
                "Fan-made model by -X-ScornGames — the Ghostbusters Ecto-1 ambulance with roof rack, dish and light bars"),
            // 2026-12-14 build #384 (v376): Cybertruck —
            // Sketchfab model by sumitsvlv, CC-BY-4.0 (author,
            // license and source verified from the GLB
            // asset.extras; supplied by Jesse). 26,990
            // triangles, 35,452 vertices; flat material colours
            // baked into a single diffuse atlas (no textures in
            // the source).
            new CreditEntry("DOWNLOADED MODELS",
                "Cybertruck", "sumitsvlv", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/cybertruck-3ebad24e51a2427d83ac397056d0ab6f",
                "Fan-made model by sumitsvlv — the Tesla Cybertruck electric pickup with angular stainless body and light bars"),
            new CreditEntry("DOWNLOADED MODELS",
                "Mystery Machine", "zairiq-zairiq-123-pixar-cars-bfdi", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/the-mystery-machine-scooby-doo-van-4495fab966d34d98be6b889295ef25cf",
                "Fan-made model by zairiq-zairiq-123-pixar-cars-bfdi — Scooby-Doo Mystery Machine van"),
            new CreditEntry("DOWNLOADED MODELS",
                "Jurassic Park Jeep", "Zorg_Sinister", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/jurassic-park-the-game-jeep-12-78e05b842919435992dc299a3f6fda63",
                "Fan-made model by Zorg_Sinister — Jurassic Park Jeep 12 with canopy and roof lights"),
            new CreditEntry("DOWNLOADED MODELS",
                "Jurassic Park Explorer", "Zorg_Sinister", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/jurassic-park-the-game-ford-explorer-02-28543a4afaa049bab1cea56f442ca1c3",
                "Fan-made model by Zorg_Sinister — Jurassic Park Ford Explorer 02 tour vehicle"),
            new CreditEntry("DOWNLOADED MODELS",
                "GMC Hummer H2 Limo", "maregajavier", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/gmc-hummer-h2-limo-8765868e46bc4b7985cc57af60d16577",
                "Fan-made model by maregajavier — stretched GMC Hummer H2 limousine"),
            new CreditEntry("DOWNLOADED MODELS",
                "2002 Hummer H2", "zairiq-zairiq-123-pixar-cars-bfdi", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/2002-hummer-h2-f0a49b160ae34391a5408048910041e3",
                "Fan-made model by zairiq-zairiq-123-pixar-cars-bfdi — 2002 Hummer H2 SUV"),
            // Build #434 (Jesse): Low poly Humvee by SIpriv,
            // CC-BY-4.0 (author/license/source verified from
            // the GLB asset.extras; supplied by Jesse) — the
            // ground outlaw/raider vehicle mesh, replacing the
            // red coded buggy.
            new CreditEntry("DOWNLOADED MODELS",
                "Low poly Humvee", "SIpriv", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/low-poly-humvee-1183335985d34497a5b4be723758c0ba",
                "Fan-made model by SIpriv — low-poly military Humvee with roof gun, spare wheel and antenna; the ground outlaw vehicle"),
            new CreditEntry("DOWNLOADED MODELS",
                "Cybertruck Variant", "sumitsvlv", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/cybertruck-3ebad24e51a2427d83ac397056d0ab6f",
                "Fan-made model by sumitsvlv — second Cybertruck entry; supplied file byte-identical to v376 Cybertruck"),
            new CreditEntry("DOWNLOADED MODELS",
                "Inspector Gadget Mobile 1", "Snowy1225", "CC-BY-NC-ND-4.0",
                "https://sketchfab.com/3d-models/gadget-mobile-from-inspector-gadget-1983-25fa0592b8dd4b838ba848ec294e37a4",
                "Fan-made model by Snowy1225 — Gadget Mobile van mode, split from the combined Inspector Gadget (1983) model"),
            new CreditEntry("DOWNLOADED MODELS",
                "Inspector Gadget Mobile 2", "Snowy1225", "CC-BY-NC-ND-4.0",
                "https://sketchfab.com/3d-models/gadget-mobile-from-inspector-gadget-1983-25fa0592b8dd4b838ba848ec294e37a4",
                "Fan-made model by Snowy1225 — Gadget Mobile police-car mode, split from the combined Inspector Gadget (1983) model"),
            new CreditEntry("WORLDS",
                "Stranger Things — the Upside Down (Stranger System) — idea by Sarah", "Sarah (idea) / Jesse / Jewel", "Non-commercial fan work",
                "https://sketchfab.com/3d-models/demogorgon-rigged-for-prisma3d-1fa91f0fdf594070a141948672b0c1c7",
                "Idea by Sarah, Jesse's wife — the whole Stranger Things system and planet, and any future Stranger Things vehicles, are her idea. Fan theme (v599): vines, decay debris and red-lightning storm are original procedural builds. Mind Flayer mesh supplied by Jesse (v619), textured black smoke to his reference image. Demogorgon mesh supplied by Jesse (v620), textured grey flesh with deep-red petal head to his reference image. Idea by Sarah, Jesse's wife"),
            new CreditEntry("DOWNLOADED MODELS",
                "Independence Day Alien Fighter", "Jesse", "Non-commercial fan work",
                "",
                "Model made by Jesse — Independence Day alien attacker"),
            new CreditEntry("DOWNLOADED MODELS",
                "Independence Day City Destroyer", "Jesse", "Non-commercial fan work",
                "",
                "Model made by Jesse — Independence Day city destroyer, underside texture made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Dune Harvester", "Jesse", "Non-commercial fan work",
                "",
                "Model made by Jesse — Dune spice harvester"),
            new CreditEntry("DOWNLOADED MODELS",
                "N8 Flying Car", "NIXO", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/free-sci-fi-flying-car-n8-black-edition-3cd0eb3802b1481ab6dbf1fad3db634b",
                "Sci-fi flying car N8 black edition by NIXO"),
            new CreditEntry("DOWNLOADED MODELS",
                "Men in Black Flying Car", "Jesse", "Non-commercial fan work",
                "",
                "Model made by Jesse — Men in Black flying car"),
            new CreditEntry("DOWNLOADED MODELS",
                "Armageddon Shuttle", "Jesse", "Non-commercial fan work",
                "",
                "Model made by Jesse — Armageddon Shuttle"),
            new CreditEntry("DOWNLOADED MODELS",
                "U.S.S. Enterprise NCC-1701", "Jesse", "Non-commercial fan work",
                "",
                "Model made by Jesse — U.S.S. Enterprise NCC-1701"),
            new CreditEntry("DOWNLOADED MODELS",
                "TMNT Turtle Van", "Tigerar1 (@allanromanreyes)", "Free Standard",
                "https://sketchfab.com/3d-models/tmnt-turtle-van-521094754fae46daa95c5fad687ee2d5",
                "TMNT Turtle Van by Tigerar1 on Sketchfab (Free Standard licence)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Optimus Prime G1 Truck and Trailer", "Jesse", "Non-commercial fan work",
                "",
                "Model made by Jesse — Optimus Prime G1 truck and trailer"),
            new CreditEntry("DOWNLOADED MODELS",
                "Optimus Prime Movie Truck and Trailer", "Jesse", "Non-commercial fan work",
                "",
                "Model supplied by Jesse — Optimus Prime movie truck and trailer"),
            new CreditEntry("DOWNLOADED MODELS",
                "Classic Bumblebee Camaro", "Jesse", "Non-commercial fan work",
                "",
                "Model supplied by Jesse — Bumblebee classic Camaro"),
            new CreditEntry("DOWNLOADED MODELS",
                "Modern Bumblebee Camaro", "Jesse", "Non-commercial fan work",
                "",
                "Model supplied by Jesse — Bumblebee modern Camaro"),
            new CreditEntry("DOWNLOADED MODELS",
                "Cloud Cutter", "Jesse", "Non-commercial fan work",
                "",
                "Model made by Jesse — Cloud Cutter, his Spectre flying-car design turned into a 3D model; starting vehicle"),
            new CreditEntry("DOWNLOADED MODELS",
                "Void Dragon Boss Ship", "Jesse", "Non-commercial fan work",
                "",
                "Model supplied by Jesse — the Void Boss"),
            new CreditEntry("DOWNLOADED MODELS",
                "Ginoya Supernova Sun", "Jesse", "Non-commercial fan work",
                "",
                "Image made by Jesse — yellow sun going supernova, the Ginoya sun"),
            new CreditEntry("DOWNLOADED MODELS",
                "Oscar Mayer Wienermobile", "Jesse", "Non-commercial fan work",
                "",
                "Model supplied by Jesse — Oscar Mayer Wienermobile, windows repainted tinted glass"),
            // 2026-12-20 build #445 (v437): Low Poly X-Wing
            // (T-65B) by Blue-Six6 (@Blue-Six6), supplied by
            // Jesse. The GLB carries NO asset.extras (no
            // author/license/source in the file), so the
            // author is Jesse's word, the link is the
            // share.google link he sent, and the license is
            // flagged to confirm — not invented. Jesse's
            // title says "Download Free 3D model" [0d135d1].
            new CreditEntry("DOWNLOADED MODELS",
                "Low Poly X-Wing (T-65B)", "Blue-Six6 (@Blue-Six6)", "Free download — license to confirm",
                "https://share.google/Pv0gxY9cqptdMTZ8t",
                "Fan-made model by Blue-Six6 — Low Poly X-Wing (T-65B) starfighter, supplied by Jesse; the model file names no license, so the license is to confirm"),
            // 2026-12-20 build #445 (v437): HD TIE Fighter
            // by Scheissgeist (as named by Jesse), supplied
            // by Jesse. The GLB carries NO asset.extras (no
            // author/license/source in the file), so the
            // author is Jesse's word and the license/link
            // are flagged to confirm — not invented.
            new CreditEntry("DOWNLOADED MODELS",
                "HD TIE Fighter", "Scheissgeist", "License to confirm — no license or link in file",
                "",
                "Fan-made HD TIE Fighter model by Scheissgeist, supplied by Jesse; the model file names no author, license or source, so those are to confirm"),
            new CreditEntry("DOWNLOADED MODELS",
                "James Bond Lotus Esprit", "Jesse", "Non-commercial fan work",
                "",
                "Model supplied by Jesse and credited to Jesse — James Bond Lotus Esprit submarine car, mesh and texture rebuilt to his reference pictures"),
            new CreditEntry("DOWNLOADED MODELS",
                "James Bond Lotus Esprit (Original)", "Jesse", "Non-commercial fan work",
                "",
                "Model supplied by Jesse and credited to Jesse — his original James Bond car mesh and texture as supplied, with propellers and wheel-well covers added"),
            new CreditEntry("DOWNLOADED MODELS",
                "Green Ranger Car", "Jesse", "Non-commercial fan work",
                "https://drive.google.com/drive/folders/18xbYu5F_vLOFwoQfJHc-2o9huTAqaW4I",
                "Model supplied by Jesse and credited to Jesse — Green Ranger dragon car, original mesh and texture as supplied"),
            new CreditEntry("DOWNLOADED MODELS",
                "Red Ranger Car", "Jesse", "Non-commercial fan work",
                "https://drive.google.com/drive/folders/18xbYu5F_vLOFwoQfJHc-2o9huTAqaW4I",
                "Model supplied by Jesse and credited to Jesse — Red Ranger lion car, original mesh and texture as supplied"),
            new CreditEntry("DOWNLOADED MODELS",
                "Jim Hopper Police Blazer", "Jesse", "Non-commercial fan work",
                "",
                "Model supplied by Jesse and credited to Jesse — Jim Hopper Police Blazer, retextured CHIEF / HAWKINS POLICE DEPT. with red/blue light bar to Jesse's reference image. Idea by Sarah, Jesse's wife. Purchase only on the Stranger Things planet"),
            new CreditEntry("DOWNLOADED MODELS",
                "Surfer Boy Pizza Van", "Jesse", "Non-commercial fan work",
                "https://drive.google.com/drive/folders/1VLjTgNoE112UrGBodNtb81n4LF6jYTLk",
                "Model supplied by Jesse and credited to Jesse — Surfer Boy Pizza Van, retextured Surfer Boy Pizza lettering (roof sign, sides, front, telephone and plate) to Jesse's reference image. Idea by Sarah, Jesse's wife. Purchase only on the Stranger Things planet"),
            new CreditEntry("DOWNLOADED MODELS",
                "Murray's Truck", "Jesse", "Non-commercial fan work",
                "https://drive.google.com/drive/folders/1TxXBFhOOzDegPyN7tV29J9TytBCs2yMy",
                "Model supplied by Jesse and credited to Jesse — Murray's Truck, retextured Bradley's BIG BOY lettering with yellow star and red/blue stripes on both box sides to Jesse's reference image. Idea by Sarah, Jesse's wife. Purchase only on the Stranger Things planet"),
            new CreditEntry("DOWNLOADED MODELS",
                "Billy's Blue Camaro", "Jesse", "Non-commercial fan work",
                "https://drive.google.com/drive/folders/1VNwXkguaRD-aDnj5SNrFhzwceTTEwbn9",
                "Model supplied by Jesse and credited to Jesse — Billy's Blue Camaro, windows fixed (dark tinted glass, blue pillars/sail panels, chrome trim) and readable California PCE 235 plate front and rear to Jesse's reference image. Idea by Sarah, Jesse's wife. Purchase only on the Stranger Things planet"),
            new CreditEntry("DOWNLOADED MODELS",
                "Batman Forever Batmobile", "Jesse", "Non-commercial fan work",
                "",
                "Model supplied by Jesse and credited to Jesse — Batman Forever Batmobile, wheels retextured to Jesse's reference image with a clear bat symbol on each blue wheel hub, blue light at the very top of the car removed"),
            new CreditEntry("DOWNLOADED MODELS",
                "Batman and Robin Batmobile", "Jesse", "Non-commercial fan work",
                "",
                "Model supplied by Jesse and credited to Jesse — Batman and Robin Batmobile, wheels retextured with a clear bat symbol on each blue wheel hub, blue light at the very top removed"),
            new CreditEntry("DOWNLOADED MODELS",
                "Arkham Knight Batmobile", "Jesse", "Non-commercial fan work",
                "",
                "Model supplied by Jesse and credited to Jesse — Arkham Knight Batmobile"),
            new CreditEntry("DOWNLOADED MODELS",
                "Batman Animated Series Batmobile", "Jesse", "Non-commercial fan work",
                "",
                "Model supplied by Jesse and credited to Jesse — Batman Animated Series Batmobile"),
            new CreditEntry("DOWNLOADED MODELS",
                "Batfleck Batmobile", "Jesse", "Non-commercial fan work",
                "",
                "Model made and supplied by Jesse and credited to Jesse — Batfleck Batmobile"),
            new CreditEntry("DOWNLOADED MODELS",
                "TNAB Batmobile", "Jesse", "Non-commercial fan work",
                "",
                "Model made and supplied by Jesse and credited to Jesse — TNAB Batmobile"),
            new CreditEntry("DOWNLOADED MODELS",
                "Knight Rider KITT", "Jesse", "Non-commercial fan work",
                "",
                "Model supplied by Jesse — Knight Rider KITT, retextured to Jesse's reference image"),
            new CreditEntry("DOWNLOADED MODELS",
                "Green Hornet Car", "Jesse", "Non-commercial fan work",
                "",
                "Model supplied by Jesse — Green Hornet Car (Black Beauty), retextured to Jesse's reference image, headlights glow green"),
            new CreditEntry("DOWNLOADED MODELS",
                "Mad Max Interceptor", "Jesse", "Non-commercial fan work",
                "",
                "Model supplied by Jesse — Mad Max Interceptor, retextured to Jesse's reference image"),
            new CreditEntry("DOWNLOADED MODELS",
                "Dukes of Hazard", "Jesse", "Non-commercial fan work",
                "",
                "Model supplied by Jesse — Dukes of Hazard, retextured to Jesse's reference image; roof flag and roof text removed 2026-12-18 at Jesse's word"),
            new CreditEntry("DOWNLOADED MODELS",
                "Mutt Cutts Van", "Jesse", "Non-commercial fan work",
                "",
                "Model supplied by Jesse — Mutt Cutts Van, retextured to Jesse's reference image, front wheels straightened"),
            new CreditEntry("DOWNLOADED MODELS",
                "Lightning McQueen", "Jesse", "Non-commercial fan work",
                "",
                "Model supplied by Jesse — Lightning McQueen, retextured to Jesse's reference image"),
            // 2026-12-15 build #392 (v384): Arrakis dressing —
            // author/license/source verified from each GLB's
            // asset.extras; supplied by Jesse.
            new CreditEntry("DOWNLOADED MODELS",
                "Wind Trap (Dune)", "Danylo Tyupa", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/wind-trap-dune-a216ac6895194eb9bf985822a6a1911a",
                "Fan-made model by Danylo Tyupa — Fremen wind trap on Arrakis"),
            // Build #402: Sand Dune patches removed
            // at Jesse's word — model and credit deleted.
            // 2026-12-15 build #394: Jesse replaced the Wavebe
            // breaching sandworm with his repainted 1984 Dune
            // sandworm (sandy body, painted mouth interior).
            // GLB supplied by Jesse, no author in its metadata —
            // credited to Jesse per his standing rule.
            new CreditEntry("DOWNLOADED MODELS",
                "1984 Dune Sandworm", "Jesse", "Non-commercial fan work",
                "",
                "Model supplied by Jesse — 1984 Dune sandworm roaming Arrakis"),
            new CreditEntry("DOWNLOADED MODELS",
                "Dune Sandworm", "solodovnykov", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/dune-sandworm-9f214d9ec26044e6aae75ff105c83989",
                "Fan-made model by solodovnykov — great sandworm roaming Arrakis"),
            // 2026-12-02 build #53: Batpod — Sketchfab "Batpod -
            // Batman" by unleasharun, CC Attribution 4.0
            // (commercial use allowed, author must be credited —
            // verified from the Sketchfab API, license slug "by").
            // 295,516 triangles, 150,723 vertices.
            new CreditEntry("DOWNLOADED MODELS",
                "Batpod — Batman", "unleasharun", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/batpod-batman-4bafed3b08d74541aa1ed89da366f831",
                "Fan-made model by unleasharun — the Batpod from The Dark Knight movie trilogy"),
            // 2026-12-02 build #54: second Tumbler — Sketchfab "The
            // Tumbler - Textured and Rigged" by Light.k, CC
            // Attribution 4.0 (commercial use allowed, author must
            // be credited — verified from the Sketchfab API, license
            // slug "by"). 202,326 triangles, 111,420 vertices. The
            // author asks for credit in the model description.
            new CreditEntry("DOWNLOADED MODELS",
                "The Tumbler — Textured and Rigged", "Light.k", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/the-tumbler-textured-and-rigged-3543bd1c6e6e48c9b55fded42329516a",
                "Fan-made model by Light.k — the Tumbler from The Dark Knight movie trilogy (Arkham Knight DLC Tumbler)"),
            // 2026-12-03 build #56: fourth Tumbler — Sketchfab
            // "Tumbler + Canon" by S.York-Designs, CC Attribution
            // 4.0 (commercial use allowed, author must be credited
            // — verified from the Sketchfab API, license slug
            // "by"). 1,216,898 triangles, 607,809 vertices. Meshy
            // AI-generated model ("Generated with AI" tag). The
            // roof cannon is real geometry — a barrel runs
            // dead-centre along the roof spine, muzzle at the nose.
            new CreditEntry("DOWNLOADED MODELS",
                "Tumbler + Canon", "S.York-Designs", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/tumbler-canon-be7b061df7f44534a2549a84529d9920",
                "Fan-made model by S.York-Designs — the Tumbler from The Dark Knight movie trilogy with a roof-mounted cannon (Meshy AI-generated)"),
            // 2026-12-03 build #55: third Tumbler — Sketchfab
            // "Tumbler + Tank Tracks" by S.York-Designs, CC Attribution
            // 4.0 (commercial use allowed, author must be credited
            // — verified from the Sketchfab API, license slug
            // "by"). 2,059,106 triangles, 1,028,532 vertices. Meshy
            // AI-generated model ("Generated with AI" tag). The
            // tank tracks are real geometry — two full-length track
            // assemblies on the sides, bottom run at ground level.
            new CreditEntry("DOWNLOADED MODELS",
                "Tumbler + Tank Tracks", "S.York-Designs", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/tumbler-tank-tracks-270f5c95a77746cba64185555d05278c",
                "Fan-made model by S.York-Designs — the Tumbler from The Dark Knight movie trilogy on tank tracks (Meshy AI-generated)"),
            new CreditEntry("DOWNLOADED MODELS",
                "1985 DeLorean DMC-12 Time Machine", "VTX", "CC-BY-NC-SA-4.0",
                "https://sketchfab.com/3d-models/1985-delorean-dmc-12-time-machine-bttf-6fdfe2e2adba4886b48cc523871e88be",
                "Fan-made model (Back to the Future) by VTX — Ddiaz Design's model credited as its base"),
            new CreditEntry("DOWNLOADED MODELS",
                "Chernovan Nemesis", "Swiss_Fox", "CC-BY-NC-4.0 (non-commercial)",
                "https://sketchfab.com/3d-models/chernovan-nemesis-c6c91c73e93444f4b72d6c24db778e73", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Lamborghini Terzo Millennio", "SDC PERFORMANCE\u2122\uFE0F", "CC-BY-NC-4.0 (non-commercial)",
                "https://sketchfab.com/3d-models/free-lamborghini-terzo-millennio-7ad3dffa9d344c3c978eafcc220cb709", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Merc Hovercar", "Karol Miklas", "CC-BY-SA-4.0",
                "https://sketchfab.com/3d-models/free-merc-hovercar-oFfjKlslHqXgtKdKqEtpffmSv6h", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Cyberpunk Hovercar", "Karol Miklas", "CC-BY-SA-4.0",
                "https://sketchfab.com/3d-models/free-cyberpunk-hovercar-3205b1075bb44ffc826bce0c2a04d74c", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Flying Car", "skartemka (original model); Jesse (updated model)", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/flying-car-d0efc1fe6c5c419896fe239d85c5e589",
                "Original model by skartemka; updated model by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Sci-fi Car", "Scarecrow_original", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/sci-fi-car-6531d5ad6b5e47d2ae31b27f55f90bd7", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Cyberpunk Car — Truck", "Sweet (@sweetmarni)", "CC-BY (CC Attribution)",
                "https://sketchfab.com/3d-models/cyberpunk-car-truck-fb1a7c81e37b47fbb6f79bd198b639aa",
                "Made by @Raffey (per the Sketchfab page)"),
            new CreditEntry("DOWNLOADED MODELS",
                "TRON citizen car", "jimy-byerley", "CC-BY-SA-4.0",
                "https://sketchfab.com/3d-models/tron-citizen-car-5c9c5fcf01114dfd9ce516929b4c69ab", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Warthog — Standard Edition", "McCarthy3D", "CC-BY (CC Attribution)",
                "https://sketchfab.com/3d-models/warthog-standard-edition-e2d23c845eb34df2a286915890bb621a", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Flying-retro car", "ErhensPrototype", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/flying-retro-car-c31bf03c71a0466e9c46853d6875d355", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Future car", "Saqib.8031", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/future-car-from-yt-saqib8031-a378577733754e96930c8f5ed723dced", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Whaler future cars pack", "Smileyhisart", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/whaler-future-cars-pack-0b120f47fef44bb5a8f9f87db63b6a14", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Cyberpunk Car", "Mert Tetik", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/cyberpunk-car-ae4c8e8009224158b7700435c4f536c4", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Cyberpunk Car", "rustard", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/cyberpunk-car-9e200b8898184b50ac01235d855b289c",
                "Different model from the Cyberpunk Car by Mert Tetik"),
            new CreditEntry("DOWNLOADED MODELS",
                "Corvette moduled concept future car", "kytyji", "Sketchfab Standard",
                "https://sketchfab.com/3d-models/corvette-moduled-concept-future-car-ab5f2ff0f3ba47d6a410e4cb63724c73", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "DeLorean Time Machine Police Car — Hover Mode", "Sea Land Air", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/delorean-time-machine-police-car-hover-mode-5187d91cf77244fd9718933f57efc100", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Futuristic Muscle car (Launch Control Ready)", "Jungle Jim", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/futuristic-muscle-car-launch-control-ready-47d7ffa796d84d1bbdebe9a007028e0e", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Magic School Bus", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse — author stripped by a trimesh re-export of the source file"),
            new CreditEntry("DOWNLOADED MODELS",
                "The Flash Movie Batwing", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "ARKHAM ASYLUM BATWING", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "THE BATPLANE", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "THE BATJET SHADOWBOT", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Batman TAS Batwing", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Batman Forever Batwing", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "JL CRISIS ON INFINITE EARTHS BATWING", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "TDKR THE BAT", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "ARKHAM KNIGHT BATWING", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            // 2026-12-02 (Jesse found it himself: the 1989 Batwing
            // came from "BatWing" by perceval-66 on Sketchfab, CC BY 4.0.
            // Proven by the triangle count — 11,196 on Sketchfab vs
            // 11,166 in Jesse's file (30 degenerate tris lost in the
            // .3ds -> GLB -> .aem -> OBJ conversion) — plus matching
            // distinctive geometry: flat front belly with no front pods,
            // side gun barrel, scalloped dorsal fins, white canopy.
            // The WarVet model was ruled out: it has two large front
            // engine pods Jesse's model does not have.)
            new CreditEntry("DOWNLOADED MODELS",
                "1989 Batwing", "perceval-66", "CC BY 4.0",
                "https://sketchfab.com/3d-models/batwing-c7ebb741717b40b38ea2ac25cf4941e2",
                "BatWing model by perceval-66 (CC BY 4.0); Groundfire mod by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "INNERSPACE X FORM", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Star Fury", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Babylon 5 Shadow Ship", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Void Necro", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Void Command Ship", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            // 2026-12-08 build #267: the 33 missing Babylon 5 ships
            // (catalog #1..#35 minus #13 StarFury and #17 ShadowShip).
            new CreditEntry("DOWNLOADED MODELS",
                "Blue Star Scout", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Narn Frazi", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Minbari Nial", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Victory class Destroyer", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Minbari Sharlin", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Vorlon Transport", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Vorlon Dreadnaught", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Vorlon Planet Killer", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Narn Bin'Tak", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Zephyr 109", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Liandra", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Vorlon Lightning", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Whitestar", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Centauri Sentri", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Excalibur", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Soul Hunter", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Aurora Starfury", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Badger Starfury", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Thunderbolt Starfury", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Drazi Sun-Hawk", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Vree Xorr", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Aurora Starfury V2", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Test Star Fury", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Dilgar Cruiser", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Stribe Cruiser", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Technomage Ship", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Lintira", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Minbari Glider", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "G'Quan", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "T'Loth", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Spitfire", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Shadow Scout", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Tinashi", "Jesse", "Non-commercial fan work", "",
                "Model made by Jesse"),
            // 2026-11-30 (Jesse: land/sky/space creatures + asteroids,
            // real 3D models — every model credited here).
            new CreditEntry("DOWNLOADED MODELS",
                "Deer (land creature)", "Quaternius", "CC0 1.0",
                "https://quaternius.com/packs/ultimateanimatedanimals.html", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Wolf (land creature)", "Quaternius", "CC0 1.0",
                "https://quaternius.com/packs/ultimateanimatedanimals.html", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Fox (land creature)", "Quaternius", "CC0 1.0",
                "https://quaternius.com/packs/ultimateanimatedanimals.html", ""),
            // 2026-12-05 (build #139 — Jesse: green alien animals
            // in the Vossk homeworld only). The Vossk land + sea
            // animals; the Terran animals above are unchanged.
            new CreditEntry("DOWNLOADED MODELS",
                "Parasaurolophus (Vossk grazer)", "Quaternius", "CC0 1.0",
                "https://poly.pizza/m/KeeQrrouRK", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Velociraptor (Vossk predator)", "Quaternius", "CC0 1.0",
                "https://poly.pizza/m/cnlGH2UcDd", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Frog (Vossk scuttler)", "jeremy", "CC-BY 3.0",
                "https://poly.pizza/m/07-wJ9bkzul", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Fish (Vossk schooling fish)", "Quaternius", "CC0 1.0",
                "https://poly.pizza/m/XWl86YFtpF", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Whale (Vossk deep whale)", "jeremy", "CC-BY 3.0",
                "https://poly.pizza/m/15cXqVGk0jA", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Flying Eagle (sky creature)", "Google Data Arts Team", "CC-BY 3.0",
                "https://poly.pizza/m/Ug45M2A4Vv", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Flying Gull (sky creature)", "Poly by Google", "CC-BY 3.0",
                "https://poly.pizza/m/eMNhHDZakYp", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Space Whale (space creature)", "Quaternius", "CC0 1.0",
                "https://poly.pizza/m/JGFwp6xWgk", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Void Jellyfish (space creature)", "Poly by Google", "CC-BY 3.0",
                "https://poly.pizza/m/dA5osnS0Rzj", ""),
            // 2026-12-07 (build #217 — Jesse: the Terran sea animals
            // render as cylinders, the sky animals as capsules). The
            // Terran fish and whale REUSE the already-credited Vossk
            // models above (same Quaternius tuna / same jeremy whale,
            // natural colours instead of Vossk green) and the Bird reuses
            // the already-credited Flying Gull — no new entries for those.
            // Two NEW models land here:
            // 2026-12-08 (build #273 — Jesse: Deep sea creatures as sea creatures).
            // Sea-creature meshes from Deep's own files (data/3d/*.m3g,
            // shared texture data/textures/fx.png). The Quaternius
            // shark entry that stood here is REMOVED — its mesh no
            // longer ships (Terran shark is now the Deep bone shark);
            // the Quaternius anglerfish entry above was likewise
            // removed (Vossk patrol predator is now the Deep
            // anglerfish). One entry per staged mesh:
            new CreditEntry("DOWNLOADED MODELS",
                "Bone shark (Terran sea creature)", "Fishlabs Entertainment GmbH", "Deep 3D Submarine Odyssey",
                "", "Sea-creature mesh from the game's own files (data/3d/shark_01.m3g + shark_02.m3g)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Tooth whale (Terran sea creature)", "Fishlabs Entertainment GmbH", "Deep 3D Submarine Odyssey",
                "", "Sea-creature mesh from the game's own files (data/3d/whale_01.m3g + whale_02.m3g)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Fish swarm (Terran sea creature)", "Fishlabs Entertainment GmbH", "Deep 3D Submarine Odyssey",
                "", "Sea-creature mesh from the game's own files (data/3d/fish_swarm.m3g)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Anglerfish (sea creature)", "Fishlabs Entertainment GmbH", "Deep 3D Submarine Odyssey",
                "", "Sea-creature mesh from the game's own files (data/3d/anglerfish_01.m3g + anglerfish_02.m3g)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Devilfish (sea creature)", "Fishlabs Entertainment GmbH", "Deep 3D Submarine Odyssey",
                "", "Sea-creature mesh from the game's own files (data/3d/devilfish_01.m3g + devilfish_02.m3g)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Marlin (sea creature)", "Fishlabs Entertainment GmbH", "Deep 3D Submarine Odyssey",
                "", "Sea-creature mesh from the game's own files (data/3d/marlin_01.m3g + marlin_02.m3g)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Jellyfish (sea creature)", "Fishlabs Entertainment GmbH", "Deep 3D Submarine Odyssey",
                "", "Sea-creature mesh from the game's own files (data/3d/jellyfish.m3g)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Nautilus (sea creature)", "Fishlabs Entertainment GmbH", "Deep 3D Submarine Odyssey",
                "", "Sea-creature mesh from the game's own files (data/3d/nautilus.m3g)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Manta ray (sea creature)", "Fishlabs Entertainment GmbH", "Deep 3D Submarine Odyssey",
                "", "Sea-creature mesh from the game's own files (data/3d/manta.m3g)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Gulper eel (sea creature)", "Fishlabs Entertainment GmbH", "Deep 3D Submarine Odyssey",
                "", "Sea-creature mesh from the game's own files (data/3d/gulper_eel.m3g)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Colorsquid (sea creature)", "Fishlabs Entertainment GmbH", "Deep 3D Submarine Odyssey",
                "", "Sea-creature mesh from the game's own files (data/3d/squid_01.m3g + squid_02.m3g)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Goliath shrimp (sea creature)", "Fishlabs Entertainment GmbH", "Deep 3D Submarine Odyssey",
                "", "Sea-creature mesh from the game's own files (data/3d/shrimp_01.m3g + shrimp_02.m3g)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Loricate-turtle (sea creature)", "Fishlabs Entertainment GmbH", "Deep 3D Submarine Odyssey",
                "", "Sea-creature mesh from the game's own files (data/3d/turtle_01.m3g + turtle_02.m3g)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Aquar (sea creature)", "Fishlabs Entertainment GmbH", "Deep 3D Submarine Odyssey",
                "", "Sea-creature mesh from the game's own files (data/3d/aquar.m3g)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Golden algae (sea plant)", "Fishlabs Entertainment GmbH", "Deep 3D Submarine Odyssey",
                "", "Sea-creature mesh from the game's own files (data/3d/alga_gold.m3g)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Blue algae (sea plant)", "Fishlabs Entertainment GmbH", "Deep 3D Submarine Odyssey",
                "", "Sea-creature mesh from the game's own files (data/3d/alga_blue.m3g)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Brown algae (sea plant)", "Fishlabs Entertainment GmbH", "Deep 3D Submarine Odyssey",
                "", "Sea-creature mesh from the game's own files (data/3d/alga_brown.m3g)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Red algae (sea plant)", "Fishlabs Entertainment GmbH", "Deep 3D Submarine Odyssey",
                "", "Sea-creature mesh from the game's own files (data/3d/alga_red.m3g)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Green algae (sea plant)", "Fishlabs Entertainment GmbH", "Deep 3D Submarine Odyssey",
                "", "Sea-creature mesh from the game's own files (data/3d/alga_green.m3g)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Dragonfly (Sky Flyer)", "Poly by Google", "CC-BY 3.0",
                "https://poly.pizza/m/1W4laTqRGyC", ""),
            // 2026-12-07 (build #218 — Jesse: use a different flying
            // reptile for the Pterodactyl). One NEW model lands here:
            new CreditEntry("DOWNLOADED MODELS",
                "Pteranodon (Pterodactyl)", "polyfork.dev", "CC BY 4.0",
                "https://polyfork.dev/asset/pteranodon-base", ""),
            // 2026-12-22 (build #478 / v470 — Jesse supplied the
            // Galaxy on Fire 2 asteroid files and asked for them
            // to replace the belt rocks, ore-coloured): the Mint
            // asteroid entry is replaced by these.
            new CreditEntry("DOWNLOADED MODELS",
                "All Galaxy on Fire 2 Asteroids (space asteroid belts, one ore each)",
                "Fishlabs Entertainment GmbH", "Galaxy on Fire 2",
                "", "Original game meshes/textures: asteroid_01, asteroid_void, sn_asteroid_magma (Supernova), v_asteroid_ice (Valkyrie) and junk pieces, supplied by Jesse / from the game data; one unique ore per asteroid"),
            new CreditEntry("DOWNLOADED MODELS",
                "Rocky Space Asteroid (replaced v470)", "Mint", "CC0 1.0",
                "https://mint.gg/free-3d-models/rocky-space-asteroid", "Belt rock until v470"),
            // 2026-11-30 (Jesse: artist-created models instead of
            // AI-generated). Moon rovers replaced with human-made
            // models — Quaternius "Rover" and Kay Lousberg "Space
            // Truck", both CC0 from Poly Pizza, verified from the
            // source pages. The AI-generated 3DAssets.dev
            // rover/hauler entries were removed.
            new CreditEntry("DOWNLOADED MODELS",
                "Rover (moon rover)", "Quaternius", "CC0 1.0",
                "https://poly.pizza/m/tzOLXetacM",
                "White pressurised cabin rover, big windshield, roof dish + mast; 4 wheels"),
            new CreditEntry("DOWNLOADED MODELS",
                "Space Truck (moon hauler)", "Kay Lousberg", "CC0 1.0",
                "https://poly.pizza/m/JjkaDreRBc",
                "White space pickup, open flatbed; 4 wheels"),
            // 2026-11-30 (Jesse: replace code-written models with real
            // models, credit each author). Buildings — ring towers,
            // garage lamps, rooftop trees. Licenses verified from the
            // source pages' own data. The four vinish.dev models come
            // from the one Low Poly City pack page, which lists them
            // all — there is no per-model page on vinish.dev.
            new CreditEntry("DOWNLOADED MODELS",
                "Apartment Block (city ring tower)", "vinish.dev", "CC-BY 4.0",
                "https://vinish.dev/free-3d-models/low-poly-city",
                "Low-poly apartment block used for city ring towers"),
            new CreditEntry("DOWNLOADED MODELS",
                "Office Tower (city ring tower)", "vinish.dev", "CC-BY 4.0",
                "https://vinish.dev/free-3d-models/low-poly-city",
                "Low-poly glass office tower used for city ring towers"),
            new CreditEntry("DOWNLOADED MODELS",
                "Skyscraper (city ring tower)", "Poly by Google", "CC-BY 3.0",
                "https://poly.pizza/m/dIsZyy2FUY-",
                "Stepped skyscraper used for city ring towers"),
            // 2026-12-13 (v373 piece A — Jesse: replace the Terran
            // tall buildings with his Terran_skycraper_3 GLB and the
            // small buildings with his Terran_small_building_2 GLB).
            // Both GLBs were supplied by Jesse with no author named,
            // so both are credited to Jesse (his 2026-12-12 rule).
            // Terran only: town ring towers + Eden Prime city
            // infill. The Apartment / Office / Skyscraper entries
            // above stay — those models still build every other
            // world's towns.
            new CreditEntry("DOWNLOADED MODELS",
                "Terran Skyscraper (Terran tall building)", "Jesse", "Non-commercial fan work", "",
                "Model supplied by Jesse — Terran town ring towers and Terran Outpost tall city infill"),
            new CreditEntry("DOWNLOADED MODELS",
                "Terran Small Building (Terran small building)", "Jesse", "Non-commercial fan work", "",
                "Model supplied by Jesse — Terran town ring towers and Terran Outpost small city infill"),
            new CreditEntry("DOWNLOADED MODELS",
                "Street Lamp (hangar light pole)", "vinish.dev", "CC-BY 4.0",
                "https://vinish.dev/free-3d-models/low-poly-city",
                "Street lamp used for hangar light poles"),
            new CreditEntry("DOWNLOADED MODELS",
                "Park Tree (rooftop / terrace tree)", "vinish.dev", "CC-BY 4.0",
                "https://vinish.dev/free-3d-models/low-poly-city",
                "Park tree used for rooftop and terrace trees"),
            // 2026-12-01 (Jesse: every garage a real military ship
            // hangar). The garage interior is the Aircraft Shelter
            // from vinish.dev's Military Base Kit — arched concrete
            // shelter with sliding corrugated doors, roof vents and
            // apron, rescaled x1.7 so the longest ship (SeaQuest,
            // 27 m) fits inside.
            new CreditEntry("DOWNLOADED MODELS",
                "Aircraft Shelter (hangar interior)", "vinish.dev", "CC-BY 4.0",
                "https://vinish.dev/free-3d-models/military-base-kit",
                "Arched concrete aircraft shelter used as the interior of every hangar"),
            // 2026-11-30 (Jesse: replace code-written models with real
            // models). Vegetation + props — trees, rocks, grass, crates,
            // signs, coral, kelp. Licenses verified from the source
            // pages' own data (Poly Pizza Licence field).
            new CreditEntry("DOWNLOADED MODELS",
                "Tree (broadleaf tree)", "Poly by Google", "CC-BY 3.0",
                "https://poly.pizza/m/6pwiq7hSrHr", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Pine Tree (winter / mountain pine)", "Danni Bittman", "CC-BY 3.0",
                "https://poly.pizza/m/2Qo-fmVKuSG", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Rock Medium (boulder)", "Quaternius", "CC0 1.0",
                "https://poly.pizza/m/KZdEP3uUpa", "Stylized Nature MegaKit"),
            new CreditEntry("DOWNLOADED MODELS",
                "Tall Grass (savanna grass)", "Quaternius", "CC0 1.0",
                "https://poly.pizza/m/JSIYtscPmP", "Stylized Nature MegaKit"),
            new CreditEntry("DOWNLOADED MODELS",
                "Crate (wooden crate)", "Quaternius", "CC0 1.0",
                "https://poly.pizza/m/NlXe0ZJGUd", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Wooden Sign (sign post + board)", "iPoly3D", "CC0 1.0",
                "https://poly.pizza/m/TzjiI94FC5", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Coral (branching coral)", "Poly by Google", "CC-BY 3.0",
                "https://poly.pizza/m/4KUXdtDdgHR", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "coral (tube / finger coral)", "Kelli Ray", "CC-BY 3.0",
                "https://poly.pizza/m/7Cs3rTEcpcD", ""),
            new CreditEntry("DOWNLOADED MODELS",
                "Kelp (kelp)", "Poly by Google", "CC-BY 3.0",
                "https://poly.pizza/m/4cFllH6Iazk", ""),
            // 2026-11-30 (Jesse: artist-created models instead of
            // AI-generated). Ocean structures replaced with human-made
            // models — Poly Pizza / Kenney, CC0/CC-BY, verified from
            // the source pages. The AI-generated 3DAssets.dev
            // entries were removed.
            new CreditEntry("DOWNLOADED MODELS",
                "Drill Floor (oil-rig derrick base — Oil pump + roof slab)", "Poly by Google / Kenney", "CC-BY 3.0 / CC0 1.0",
                "https://poly.pizza/m/fZykGFywa5D",
                "Pumpjack on a flat roof slab (Kenney Roof Flat Center, CC0 — https://poly.pizza/m/knGVbMS5SV)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Derrick Section (oil-rig lattice derrick — metal scaffold)", "Simon Hischier", "CC-BY 3.0",
                "https://poly.pizza/m/fETtk2OoFZe",
                "Lattice scaffold section, stacked x3"),
            new CreditEntry("DOWNLOADED MODELS",
                "Derrick Crown Block (oil-rig derrick top — metal scaffold)", "Simon Hischier", "CC-BY 3.0",
                "https://poly.pizza/m/fETtk2OoFZe",
                "Top band of the same scaffold model"),
            new CreditEntry("DOWNLOADED MODELS",
                "Pedestal Crane (oil-rig crane — tower crane)", "J-Toastie", "CC-BY 3.0",
                "https://poly.pizza/m/gCcpjaxFdv",
                "Tower crane (type change: no artist-made pedestal crane was found)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Accommodation Module (oil-rig deck building — Container Small)", "Quaternius", "CC0 1.0",
                "https://poly.pizza/m/B79i6fHgVU",
                "Small container, x2 on the rig deck"),
            new CreditEntry("DOWNLOADED MODELS",
                "Module Roof Panel (accommodation module roof — Roof Flat Center)", "Kenney", "CC0 1.0",
                "https://poly.pizza/m/knGVbMS5SV",
                "Flat roof panel, x2"),
            new CreditEntry("DOWNLOADED MODELS",
                "Flare Boom Section (oil-rig flare boom — Simple Truss)", "Rellik 66", "CC-BY 3.0",
                "https://poly.pizza/m/8x8z_A617L6",
                "Truss section, x2 on the flare boom"),
            new CreditEntry("DOWNLOADED MODELS",
                "Flare Boom Tip (oil-rig flare stack — Pipe Long)", "J-Toastie", "CC-BY 3.0",
                "https://poly.pizza/m/zHomTZzv6S",
                "Long pipe, flame ball at its tip"),
            new CreditEntry("DOWNLOADED MODELS",
                "Inflatable Dome Habitat (station dome, all 9 stations — Base Large)", "Quaternius", "CC0 1.0",
                "https://poly.pizza/m/UyH95ZAeJ2",
                "Smooth inflatable dome with base ring and porthole hatches"),
            new CreditEntry("DOWNLOADED MODELS",
                "Communications Relay Mast (station dock tower, all 9 stations — Radio tower)", "Poly by Google", "CC-BY 3.0",
                "https://poly.pizza/m/eWEYV9ppUjv",
                "Lattice tower with dishes and whip antennae"),
            new CreditEntry("DOWNLOADED MODELS",
                "Cupola Observation Turret (sky station control tower — Lighthouse)", "Poly by Google", "CC-BY 3.0",
                "https://poly.pizza/m/7H8is9jrGeB",
                "Tapered tower with railed gallery and glazed lamp room; cyan glow lost (single submesh)"),
            // 2026-11-30 (Jesse: underground mine models, all human-made,
            // CC0/CC-BY, direct download). Railway track kit, mine cart,
            // giant rat + mole, and 8 gem/mineral types for the mine.
            new CreditEntry("DOWNLOADED MODELS",
                "Rail Straight (mine railway track, 8 m)", "vinish.dev", "CC-BY 4.0",
                "https://vinish.dev/free-3d-models/railway-track-kit",
                "Standard-gauge track segment (rails 1.435 m apart); tiles every 8 m"),
            new CreditEntry("DOWNLOADED MODELS",
                "Rail Curve (mine railway track, 45-degree)", "vinish.dev", "CC-BY 4.0",
                "https://vinish.dev/free-3d-models/railway-track-kit",
                "45-degree curve, 16 m radius; eight make a full circle"),
            new CreditEntry("DOWNLOADED MODELS",
                "Rail Switch (mine railway turnout)", "vinish.dev", "CC-BY 4.0",
                "https://vinish.dev/free-3d-models/railway-track-kit",
                "16 m turnout; straight road plus a diverging road"),
            new CreditEntry("DOWNLOADED MODELS",
                "Rail Diamond Crossing (mine railway crossing)", "vinish.dev", "CC-BY 4.0",
                "https://vinish.dev/free-3d-models/railway-track-kit",
                "Two straight roads crossing at right angles, 8 m each way"),
            new CreditEntry("DOWNLOADED MODELS",
                "Rail Buffer Stop (mine railway track end)", "vinish.dev", "CC-BY 4.0",
                "https://vinish.dev/free-3d-models/railway-track-kit",
                "End of the line: bent-rail frame with striped beam and red stop lamps"),
            new CreditEntry("DOWNLOADED MODELS",
                "Rail Tunnel Mouth (stone tunnel portal)", "vinish.dev", "CC-BY 4.0",
                "https://vinish.dev/free-3d-models/railway-track-kit",
                "Stone tunnel portal, 10 m wide, 7.6 m tall; not a headframe"),
            new CreditEntry("DOWNLOADED MODELS",
                "Mine Cart (mine trolley)", "vinish.dev", "CC-BY 4.0",
                "https://vinish.dev/free-3d-models/wild-west-props",
                "Rusty cart on flanged wheels, loaded with ore and gold; narrow gauge (0.67 m) — wheels do not fit the standard-gauge track"),
            new CreditEntry("DOWNLOADED MODELS",
                "Rat (giant rat creature, Poly Pizza)", "jeremy", "CC-BY 3.0",
                "https://poly.pizza/m/9h_k4Jkm3Le",
                "Low-poly rat (2017 Google Poly era); scaled up to giant in-game"),
            new CreditEntry("DOWNLOADED MODELS",
                "Mole (giant mole creature, Gobkit free pack)", "Gobkit", "CC0 1.0",
                "https://gobkit.itch.io/gobkit-free-animal-pack-vol-5",
                "From Gobkit's free curated animal pack (Vol.5); scaled up to giant in-game"),
            new CreditEntry("DOWNLOADED MODELS",
                "Quartz Cluster (mineral)", "vinish.dev", "CC-BY 4.0",
                "https://vinish.dev/free-3d-models/crystals-and-gems",
                "Clear quartz points on a rock base; real size ~14 cm, normalised to 0.5 m"),
            new CreditEntry("DOWNLOADED MODELS",
                "Amethyst Geode (mineral)", "vinish.dev", "CC-BY 4.0",
                "https://vinish.dev/free-3d-models/crystals-and-gems",
                "Split geode with purple crystal points; real size 15 cm, normalised to 0.5 m"),
            new CreditEntry("DOWNLOADED MODELS",
                "Round Brilliant Diamond (mineral)", "vinish.dev", "CC-BY 4.0",
                "https://vinish.dev/free-3d-models/crystals-and-gems",
                "Round brilliant cut diamond; real size 13 mm, normalised to 0.4 m"),
            new CreditEntry("DOWNLOADED MODELS",
                "Emerald Cut Gem (mineral)", "vinish.dev", "CC-BY 4.0",
                "https://vinish.dev/free-3d-models/crystals-and-gems",
                "Green emerald cut; real size 17 mm, normalised to 0.4 m"),
            new CreditEntry("DOWNLOADED MODELS",
                "Cushion Cut Sapphire (mineral)", "vinish.dev", "CC-BY 4.0",
                "https://vinish.dev/free-3d-models/crystals-and-gems",
                "Blue cushion cut sapphire; real size ~13 mm, normalised to 0.4 m"),
            new CreditEntry("DOWNLOADED MODELS",
                "Citrine Point (mineral)", "vinish.dev", "CC-BY 4.0",
                "https://vinish.dev/free-3d-models/crystals-and-gems",
                "Single golden citrine point on a rock base; normalised to 0.4 m"),
            new CreditEntry("DOWNLOADED MODELS",
                "Gold Ore Rock (mineral)", "vinish.dev", "CC-BY 4.0",
                "https://vinish.dev/free-3d-models/crystals-and-gems",
                "Quartz rock with gold flakes and veins; real size 14 cm, normalised to 0.5 m"),
            new CreditEntry("DOWNLOADED MODELS",
                "Pyrite Cubes (mineral)", "vinish.dev", "CC-BY 4.0",
                "https://vinish.dev/free-3d-models/crystals-and-gems",
                "Brassy pyrite cubes on a rock base; normalised to 0.5 m"),
            // 2026-12-01 (Jesse: the SeaQuest model came from The
            // seaQuest DSV VAULT renders page — authors Josh Hooker
            // (basic shapes) and Chris Kuhn (fins, hatches, windows,
            // detailing). The FBX render set matches their model:
            // 5 objects (main body + 4 tail fins), Blender 2.79
            // export. The page publishes no license for the model,
            // so none is claimed here.)
            new CreditEntry("DOWNLOADED MODELS",
                "seaQuest DSV", "Josh Hooker / Chris Kuhn", "No license stated",
                "https://share.google/IGemesktADNypIl6Y",
                "SeaQuest submarine model — main body + 4 tail fins, from The seaQuest DSV VAULT renders page"),
            // 2026-12-08: 20 new submarines (10 realistic + 10 sci-fi)
            // — author + license + source verified from each source
            // page (see build_submarines/SUBMARINE_LIST.md). The three
            // BlenderKit royalty_free models (Sci Fi Submarine, Concept
            // Submarine, Sword submarine) are credited the same way
            // per Jesse's credits rule, although the license itself
            // does not require credit.
            new CreditEntry("DOWNLOADED MODELS",
                "Ben Franklin research submersible", "NASA / Christopher R. Meaney", "Public domain",
                "https://nasa3d.arc.nasa.gov/detail/ben-franklin",
                "Ben Franklin (PX-15) research submersible model from NASA 3D Resources"),
            new CreditEntry("DOWNLOADED MODELS",
                "Submarine (Low poly)", "Rudy Phelippeau (STKRudy85)", "CC0",
                "https://opengameart.org/content/submarine-low-poly",
                "Low-poly submarine (DSV with manipulator arms) from OpenGameArt"),
            new CreditEntry("DOWNLOADED MODELS",
                "Ballistic Missile Submarine", "Sketlux (collab. yd)", "CC0",
                "https://opengameart.org/content/ballistic-missile-submarine",
                "Ballistic missile submarine from OpenGameArt"),
            new CreditEntry("DOWNLOADED MODELS",
                "Type 214 SonWonil attack submarine", "물범 북극 (ArtStation: utopiachoi)", "CC0",
                "https://www.blenderkit.com/asset-gallery-detail/2bb8ff19-0b02-4fb7-97e8-7885da9b1a61/",
                "Type 214 SonWonil attack submarine from BlenderKit"),
            new CreditEntry("DOWNLOADED MODELS",
                "KSS-III Dosan Ahn Chang-ho", "물범 북극 (ArtStation: utopiachoi)", "CC0",
                "https://www.blenderkit.com/asset-gallery-detail/fbf78ede-2053-4552-a7a3-2f0e9e229282/",
                "KSS-III Dosan Ahn Chang-ho attack submarine from BlenderKit"),
            new CreditEntry("DOWNLOADED MODELS",
                "Type 209 Jangbogo attack submarine", "물범 북극 (ArtStation: utopiachoi)", "CC0",
                "https://www.blenderkit.com/asset-gallery-detail/c6778f1f-d40b-43fb-9124-0984c7704487/",
                "Type 209 Jangbogo attack submarine from BlenderKit"),
            new CreditEntry("DOWNLOADED MODELS",
                "Submarine (Poly Pizza #1)", "Poly by Google", "CC-BY 3.0",
                "https://poly.pizza/m/8PgPdFGg3MO",
                "U-boat-style submarine from Poly Pizza"),
            new CreditEntry("DOWNLOADED MODELS",
                "Submarine (Poly Pizza #2)", "Poly by Google", "CC-BY 3.0",
                "https://poly.pizza/m/dfSQmeuuYt3",
                "Submarine from Poly Pizza"),
            new CreditEntry("DOWNLOADED MODELS",
                "Submarine (Poly Pizza #3)", "Poly by Google", "CC-BY 3.0",
                "https://poly.pizza/m/7-3Vgg6rR4j",
                "Submarine from Poly Pizza"),
            new CreditEntry("DOWNLOADED MODELS",
                "Yellow Submersible", "weirdybeardyman", "CC0",
                "https://opengameart.org/content/yellow-submersible",
                "Yellow mini research submersible from OpenGameArt"),
            new CreditEntry("DOWNLOADED MODELS",
                "Atlantic Explorer Submarine", "JosephWPugsley", "CC BY 4.0",
                "https://sketchfab.com/3d-models/atlantic-explorer-submarineglb-f1645a6ec3b54e81aed7b2c105cdd6e2",
                "Atlantic Explorer fictional research submarine (The Abyss-inspired) from Sketchfab — file via its GitHub mirror"),
            new CreditEntry("DOWNLOADED MODELS",
                "NASA NIAC Titan Sub", "NASA", "Public domain",
                "https://science.nasa.gov/3d-resources/niac-titan-sub/",
                "Titan Sub methane-sea explorer concept from NASA 3D Resources"),
            // 2026-12-08 build 265: Ceti's space station is the real
            // International Space Station (ISS) (A) from NASA 3D
            // Resources - downloaded, public domain (US Government
            // work, 17 U.S.C. section 105; NASA 3D Resources: "These
            // assets are free and without copyright."). Converted
            // from the Draco GLB by build265/convert_iss_draco.js;
            // renders from a 384x64 palette PNG (one 64x64 swatch
            // per material colour). The ISS preview was delivered
            // to Jesse with the design.
            new CreditEntry("DOWNLOADED MODELS",
                "International Space Station (ISS) (A)", "NASA", "Public domain",
                "https://science.nasa.gov/3d-resources/international-space-station-iss-a/",
                "Ceti space station, reused as the Neptune space station in build #377 - the real International Space Station from NASA 3D Resources"),
            new CreditEntry("DOWNLOADED MODELS",
                "Sci Fi Submarine", "Avishka Induwara", "BlenderKit royalty_free",
                "https://www.blenderkit.com/asset-gallery-detail/cd79374e-a64a-4808-9759-d6098e8e8609/",
                "Sci-fi submarine from BlenderKit"),
            new CreditEntry("DOWNLOADED MODELS",
                "Concept Submarine", "vova12zx (Volodymyr Shaparenko)", "BlenderKit royalty_free",
                "https://www.blenderkit.com/asset-gallery-detail/fe31b05b-9598-4d78-bbee-bc24ce53019c/",
                "Concept submarine from BlenderKit"),
            new CreditEntry("DOWNLOADED MODELS",
                "Sword submarine", "Branislav Kubečka", "BlenderKit royalty_free",
                "https://www.blenderkit.com/asset-gallery-detail/3c6a60c4-7449-41f6-aed0-fba6a3742a08/",
                "Sword submarine from BlenderKit"),
            new CreditEntry("DOWNLOADED MODELS",
                "Spirit Walk (steampunk space sub)", "nosycat", "CC-BY-SA 4.0",
                "https://opengameart.org/content/steampunk-space-sub",
                "Spirit Walk steampunk space submarine from OpenGameArt"),
            new CreditEntry("DOWNLOADED MODELS",
                "Ulysses (Atlantis)", "WEDimagineer", "CC-BY-SA",
                "https://www.thingiverse.com/thing:354766",
                "Ulysses submarine from Atlantis: The Lost Empire, from Thingiverse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Ulysses 'miller' variant (Atlantis)", "WEDimagineer", "CC-BY-SA",
                "https://www.thingiverse.com/thing:354766",
                "Ulysses 'miller' variant submarine from Atlantis: The Lost Empire, from Thingiverse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Nautilus — Jules Verne", "mactiti", "CC0",
                "https://www.thingiverse.com/thing:3366627",
                "Nautilus submarine from Jules Verne's Twenty Thousand Leagues Under the Seas, from Thingiverse"),
            new CreditEntry("DOWNLOADED MODELS",
                "Cyclops — Subnautica hull", "T_Zero_Systems (Robert Cook)", "CC-BY 4.0",
                "https://www.thingiverse.com/thing:4560120",
                "Cyclops submarine hull from Subnautica, from Thingiverse"),
            // 2026-12-02 (build #23: all 35 Crash Drive 2 vehicles —
            // the 30 garage cars + 5 tank variants — converted from the
            // game's own files. The game's credits panel names everyone
            // below; no license is stated anywhere in the game, so none
            // is claimed here. Stunt tracks, stunt systems and props
            // follow in a later build and extend this entry.)
            new CreditEntry("DOWNLOADED MODELS",
                "Crash Drive 2 — vehicles", "M2H — Matt Hergaarden, Mike Hergaarden, Glenn Comis", "No license stated",
                "https://www.m2h.nl/games/crash-drive-2/",
                "All 30 garage cars + 5 tank variants from Crash Drive 2 (© M2H B.V.). A Game By: Matt Hergaarden, Mike Hergaarden, Glenn Comis; Development Support: RageSquid (Roel Ezendam, Gabrian van Houdt, Lex Decrauw); GUI Design: Berend van Gorkom; Music & Sound Design: Bart Delissen, Hessel van Hoorn, Bas Welling; Publisher: M2H; Thanks to: Dutch Game Garden, Anouk Roemer, Pieter Nieman, Gamedrive."),
            // 2026-12-06 (build #186 — Martian Prime): the Mars
            // outpost diorama that shapes every town in the
            // Martian Prime homeworld. Sketchfab "Low-poly Mars
            // Diorama (animated)" by Jungle Jim (@jungle_jim),
            // CC Attribution, published Nov 22, 2026 — verified
            // from the Sketchfab page itself (the GLB carries no
            // author/license metadata). The page's own description
            // says "Made with Claude and Blender" — flagged, not
            // hidden: Jesse supplied this file himself and the
            // brief names it as the Mars town mesh, so it ships;
            // the 2026-11-30 artist-created preference is noted
            // here for him to weigh. Animation is baked static
            // (t = 0 frame — the stored node transforms equal the
            // first keyframe, so the loader's static import IS the
            // t = 0 pose); the floating rocks, island slab and
            // crystal are skipped, only the outpost is built.
            new CreditEntry("DOWNLOADED MODELS",
                "Low-poly Mars Diorama (animated)", "Jungle Jim", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/low-poly-mars-diorama-animated-7d90ecf094534cdf84f3f2c6ab5ad123",
                "Isometric Mars diorama scene (habitats, biodome, rocket, shuttle, drill rig, solar farm, astronauts, rovers) — the town mesh for every town in the Martian Prime homeworld (build #186). Made with Claude and Blender per the author's own description; 27,322 triangles in the shipped GLB, animation baked to its static t = 0 frame."),
            // 2026-12-09 (build #310): "Mars One" Mission - Base —
            // Sketchfab by admone, CC-BY-4.0 (author + licence +
            // source from the GLB's own asset extras). One base
            // assembly, 30 meshes / 30 materials, 231,755 triangles,
            // scattered as 16 scenery copies across the Martian
            // Prime landscape (MarsOneBaseScatter). Sketchfab
            // exported it in millimetres — the scatter scales it
            // 0.001 to 49.3 m x 46.2 m x 7.3 m.
            new CreditEntry("DOWNLOADED MODELS",
                "\"Mars One\" Mission - Base", "admone", "CC-BY-4.0",
                "https://sketchfab.com/3d-models/mars-one-mission-base-83ced347037f47aba8473147d65df074",
                "Mars base assembly (habitat modules, landing pad, structures) — scattered as 16 scenery copies across the Martian Prime landscape (build #310)."),
            // 2026-11-30 (Jesse: ground textures from online, credit
            // each). All seven terrain layers now use real CC0 textures
            // from ambientCG (verified from the source pages' own HTML:
            // "All assets are released under the Creative Commons CC0
            // license"). Poly Haven's API was proxy-blocked, so all
            // seven came from ambientCG.
            new CreditEntry("DOWNLOADED TEXTURES",
                "Ground 080 — desert dust terrain texture", "ambientCG", "CC0 1.0",
                "https://ambientcg.com/view?id=Ground080",
                "Desert region ground texture (layer 0)"),
            new CreditEntry("DOWNLOADED TEXTURES",
                "Ground 048 — dirt terrain texture", "ambientCG", "CC0 1.0",
                "https://ambientcg.com/view?id=Ground048",
                "Dirt / road ground texture (layer 1)"),
            new CreditEntry("DOWNLOADED TEXTURES",
                "Ground 037 — forest floor terrain texture", "ambientCG", "CC0 1.0",
                "https://ambientcg.com/view?id=Ground037",
                "Forest region ground texture (layer 2)"),
            new CreditEntry("DOWNLOADED TEXTURES",
                "Ground 090 — savanna terrain texture", "ambientCG", "CC0 1.0",
                "https://ambientcg.com/view?id=Ground090",
                "Savanna region ground texture (layer 3)"),
            new CreditEntry("DOWNLOADED TEXTURES",
                "Grass 001 — jungle terrain texture", "ambientCG", "CC0 1.0",
                "https://ambientcg.com/view?id=Grass001",
                "Jungle region ground texture (layer 4)"),
            new CreditEntry("DOWNLOADED TEXTURES",
                "Snow 010 A — snow terrain texture", "ambientCG", "CC0 1.0",
                "https://ambientcg.com/view?id=Snow010A",
                "Winter region ground texture (layer 5)"),
            new CreditEntry("DOWNLOADED TEXTURES",
                "Rock 028 — mountain rock terrain texture", "ambientCG", "CC0 1.0",
                "https://ambientcg.com/view?id=Rock028",
                "Mountains region ground texture (layer 6)"),
            // 2026-11-30 (Jesse: underground mine rock textures, CC0
            // from ambientCG — Rock 028 is already used for the
            // mountains, so three different ones for the tunnel
            // walls, floors and ceiling).
            new CreditEntry("DOWNLOADED TEXTURES",
                "Rock 031 — underground rock texture", "ambientCG", "CC0 1.0",
                "https://ambientcg.com/view?id=Rock031",
                "Mine tunnel rock texture (procedural)"),
            new CreditEntry("DOWNLOADED TEXTURES",
                "Rock 062 — underground rock texture", "ambientCG", "CC0 1.0",
                "https://ambientcg.com/view?id=Rock062",
                "Mine tunnel rock texture (grey, rough, sand tones)"),
            new CreditEntry("DOWNLOADED TEXTURES",
                "Rock 063 — underground rock texture", "ambientCG", "CC0 1.0",
                "https://ambientcg.com/view?id=Rock063",
                "Mine tunnel rock texture (photogrammetry)"),
            new CreditEntry("DOWNLOADED MODELS",
                "Theia Prime F — The Black Hole", "ADITYA 3D (@aditya299792)",
                "Download Free 3D model (licence to confirm)",
                "https://share.google/Xmdh0bwNXbs84V2wV",
                "Giant black hole in The Black Hole space area (build #516), supplied by Jesse"),
            new CreditEntry("BUILT IN-GAME",
                "Die-cast car collection (251 cars, Hot Wheels hangar category)", "Jesse", "Original work by Jesse", "",
                "250 original die-cast style cars with painted liveries, made by Jesse, plus the blue Hot Wheels shark car model supplied by Jesse"),
            new CreditEntry("INSPIRATION",
                "Hot Wheels", "Mattel", "Hot Wheels is a trademark of Mattel", "https://hotwheels.com",
                "The 250-car die-cast collection and Hot Wheels hangar category were inspired by Hot Wheels toy cars — all models are original work made by Jesse, not Mattel castings"),
            new CreditEntry("BUILT IN-GAME",
                "Duster / Bulwark / Mammoth", "Built in-game", "No external asset", "",
                "Built from primitives in code — no downloaded model"),
            new CreditEntry("BUILT IN-GAME",
                "Synthesized battle music & sound effects", "Jesse", "Created in code for Groundfire", "",
                "Original music loop and sound effects, synthesized at runtime"),
        };

        /// <summary>
        /// The full credits text as shown on screen (rich text: gold
        /// section headers and asset names). Plain (no-tag) lines are
        /// also available via <see cref="GetPlainLines"/> for checks.
        /// </summary>
        // One entry's display block, exactly as it appears in
        // BuildCreditsText (build #492 factored this out so the
        // portrait rows render the identical text).
        private static void AppendEntry(StringBuilder sb, CreditEntry e)
        {
            sb.Append("<b><color=#FFC94D>");
            sb.Append(e.Asset);
            sb.Append("</color></b>\n");
            if (!string.IsNullOrEmpty(e.Note))
            {
                sb.Append(e.Note);
                sb.Append("\n");
            }
            sb.Append("Author: ");
            sb.Append(e.Author);
            sb.Append("\nLicense: ");
            sb.Append(e.License);
            sb.Append("\n");
            if (!string.IsNullOrEmpty(e.Source))
            {
                sb.Append("Source: ");
                sb.Append(e.Source);
                sb.Append("\n");
            }
            sb.Append("\n");
        }

        private static void AppendSectionHeader(StringBuilder sb,
            string section, bool first)
        {
            if (!first)
            {
                sb.Append("\n");
            }
            sb.Append("<size=26><color=#FFB82E><b>");
            sb.Append(section);
            sb.Append("</b></color></size>\n\n");
        }

        public static string BuildCreditsText()
        {
            StringBuilder sb = new StringBuilder();
            string section = null;
            bool first = true;
            foreach (CreditEntry e in Entries)
            {
                if (e.Section != section)
                {
                    section = e.Section;
                    AppendSectionHeader(sb, section, first);
                }
                first = false;
                AppendEntry(sb, e);
            }
            return sb.ToString();
        }

        /// <summary>
        /// One piece of the credits body (build #492): either a
        /// run of plain entry text (PortraitResource null) or a
        /// single entry shown beside its profile picture.
        /// </summary>
        public struct CreditsSegment
        {
            public string Text;
            public string PortraitResource;
        }

        /// <summary>
        /// The credits body as ordered segments for the UI: runs
        /// of text-only entries stay together (the UI chunks them
        /// under the vertex limit as before), and each entry with
        /// a PortraitResource becomes its own segment so the UI
        /// can put the picture beside it. The segment texts
        /// joined are exactly BuildCreditsText().
        /// </summary>
        public static List<CreditsSegment> BuildCreditsSegments()
        {
            List<CreditsSegment> segments = new List<CreditsSegment>();
            StringBuilder run = new StringBuilder();
            string section = null;
            bool first = true;
            foreach (CreditEntry e in Entries)
            {
                if (e.Section != section)
                {
                    section = e.Section;
                    AppendSectionHeader(run, section, first);
                }
                first = false;
                if (string.IsNullOrEmpty(e.PortraitResource))
                {
                    AppendEntry(run, e);
                }
                else
                {
                    if (run.Length > 0)
                    {
                        segments.Add(new CreditsSegment
                        {
                            Text = run.ToString(),
                            PortraitResource = null
                        });
                        run.Length = 0;
                    }
                    StringBuilder entryText = new StringBuilder();
                    AppendEntry(entryText, e);
                    segments.Add(new CreditsSegment
                    {
                        Text = entryText.ToString(),
                        PortraitResource = e.PortraitResource
                    });
                }
            }
            if (run.Length > 0)
            {
                segments.Add(new CreditsSegment
                {
                    Text = run.ToString(),
                    PortraitResource = null
                });
            }
            return segments;
        }

        /// <summary>
        /// Max characters in one body Text chunk (see
        /// <see cref="BuildCreditsTextChunks"/>). One legacy UI Text is a
        /// single mesh with 16-bit triangle indices: 65,535 vertices max,
        /// 4 per character quad, so a Text over ~16,383 characters
        /// renders nothing at all. 8,000 keeps every chunk comfortably
        /// under that limit even as entries are added.
        /// </summary>
        public const int MaxChunkChars = 8000;

        /// <summary>
        /// The full credits text split into chunks, each at most
        /// <see cref="MaxChunkChars"/> characters, cut only at line
        /// boundaries so no wrapped line is ever split. The chunks stack
        /// in order (spacing 0) and render pixel-identical to the single
        /// block <see cref="BuildCreditsText"/> used to produce — but a
        /// single Text holding the whole 26,194-character string
        /// generates ~85,660 vertices, over the 65,535-vertex mesh limit,
        /// so Unity drops the entire body Text and the panel renders
        /// blank (build #72). No entry text, author, license or link is
        /// changed: the chunks joined are exactly BuildCreditsText().
        /// </summary>
        public static List<string> BuildCreditsTextChunks()
        {
            return ChunkText(BuildCreditsText());
        }

        /// <summary>
        /// Split any credits text into chunks of at most
        /// <see cref="MaxChunkChars"/> characters at line
        /// boundaries (build #492: also used per text segment).
        /// </summary>
        public static List<string> ChunkText(string full)
        {
            List<string> chunks = new List<string>();
            StringBuilder cur = new StringBuilder();
            foreach (string line in full.Split('\n'))
            {
                // +1 for the '\n' that joins this line to the chunk.
                // A line longer than the cap on its own still goes in
                // whole (no single line here is anywhere near the limit).
                if (cur.Length > 0 && cur.Length + line.Length + 1 > MaxChunkChars)
                {
                    chunks.Add(cur.ToString());
                    cur.Length = 0;
                }
                if (cur.Length > 0)
                {
                    cur.Append('\n');
                }
                cur.Append(line);
            }
            if (cur.Length > 0)
            {
                chunks.Add(cur.ToString());
            }
            return chunks;
        }

        /// <summary>
        /// Every display string in the credits, one per line, without
        /// rich-text tags — for headless checks that the shipped text
        /// contains each author, license and source.
        /// </summary>
        public static List<string> GetPlainLines()
        {
            List<string> lines = new List<string>();
            string section = null;
            foreach (CreditEntry e in Entries)
            {
                if (e.Section != section)
                {
                    section = e.Section;
                    lines.Add(section);
                }
                lines.Add(e.Asset);
                if (!string.IsNullOrEmpty(e.Note))
                {
                    lines.Add(e.Note);
                }
                lines.Add("Author: " + e.Author);
                lines.Add("License: " + e.License);
                if (!string.IsNullOrEmpty(e.Source))
                {
                    lines.Add("Source: " + e.Source);
                }
            }
            return lines;
        }
    }

    public class CreditsUI : MonoBehaviour
    {
        private static CreditsUI instance;
        public static CreditsUI Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("CreditsUI");
                    instance = go.AddComponent<CreditsUI>();
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }

        public bool IsShowing { get; private set; }

        private GameObject canvasObj;
        private Font defaultFont;

        private static readonly Color panelColor = new Color(0.10f, 0.10f, 0.12f, 0.97f);
        private static readonly Color dimColor = new Color(0.0f, 0.0f, 0.0f, 0.70f);
        private static readonly Color textColor = new Color(0.92f, 0.92f, 0.90f, 1.0f);
        private static readonly Color goldColor = new Color(1.0f, 0.72f, 0.15f, 1.0f);
        private static readonly Color buttonNormal = new Color(0.22f, 0.24f, 0.28f, 1.0f);

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            BuildUI();
            SetVisible(false);
        }

        public void Show()
        {
            IsShowing = true;
            SetVisible(true);
        }

        public void Hide()
        {
            IsShowing = false;
            SetVisible(false);
        }

        private void SetVisible(bool visible)
        {
            if (canvasObj != null)
            {
                canvasObj.SetActive(visible);
            }
        }

        private void OnCloseClicked()
        {
            Hide();
        }

        // ---------- code-built UI (legacy UnityEngine.UI only) ----------

        private void BuildUI()
        {
            defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            canvasObj = new GameObject("CreditsCanvas");
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Above the main menu (60), below the garage (100).
            canvas.sortingOrder = 70;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            // Full-screen dim that blocks touches from reaching the menu.
            GameObject dimGO = CreatePanel(canvasObj.transform, dimColor, "Dim");
            RectTransform dimRect = dimGO.GetComponent<RectTransform>();
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dimRect.offsetMin = Vector2.zero;
            dimRect.offsetMax = Vector2.zero;

            // Centred panel.
            GameObject mainGO = CreatePanel(dimGO.transform, panelColor, "MainPanel");
            RectTransform mainRect = mainGO.GetComponent<RectTransform>();
            mainRect.anchorMin = new Vector2(0.08f, 0.05f);
            mainRect.anchorMax = new Vector2(0.92f, 0.95f);
            mainRect.offsetMin = Vector2.zero;
            mainRect.offsetMax = Vector2.zero;
            VerticalLayoutGroup mainLayout = mainGO.AddComponent<VerticalLayoutGroup>();
            mainLayout.spacing = 6f;
            mainLayout.padding = new RectOffset(14, 14, 12, 12);
            mainLayout.childControlWidth = true;
            mainLayout.childControlHeight = true;
            mainLayout.childForceExpandWidth = true;
            mainLayout.childForceExpandHeight = false;

            // Header row: title + CLOSE.
            GameObject headerGO = new GameObject("Header", typeof(RectTransform));
            headerGO.transform.SetParent(mainGO.transform, false);
            HorizontalLayoutGroup headerLayout = headerGO.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 10f;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = false;
            headerLayout.childForceExpandHeight = false;
            LayoutElement headerSize = headerGO.AddComponent<LayoutElement>();
            headerSize.minHeight = 56f;
            headerSize.flexibleWidth = 1f;

            Text title = CreateText(headerGO.transform, "CREDITS", 30, goldColor, TextAnchor.MiddleLeft);
            LayoutElement titleSize = title.gameObject.AddComponent<LayoutElement>();
            titleSize.flexibleWidth = 1f;

            Button closeButton = CreateButton(headerGO.transform, "CLOSE", 20, buttonNormal, OnCloseClicked);
            LayoutElement closeSize = closeButton.gameObject.AddComponent<LayoutElement>();
            closeSize.minWidth = 140f;
            closeSize.minHeight = 56f;

            BuildContentScroll(mainGO.transform);
        }

        private void BuildContentScroll(Transform parent)
        {
            GameObject scrollGO = new GameObject("ContentScroll", typeof(RectTransform), typeof(ScrollRect));
            scrollGO.transform.SetParent(parent, false);
            ScrollRect scroll = scrollGO.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            LayoutElement scrollSize = scrollGO.AddComponent<LayoutElement>();
            scrollSize.flexibleHeight = 1f;
            scrollSize.flexibleWidth = 1f;
            scrollSize.minHeight = 200f;

            GameObject viewportGO = new GameObject("Viewport", typeof(RectTransform));
            viewportGO.transform.SetParent(scrollGO.transform, false);
            RectTransform viewportRect = viewportGO.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            Image viewportImage = viewportGO.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0f);
            // 2026-11-29 fix3: RectMask2D, not stencil Mask — the Mask hid
            // all scroll content on the phone (same root cause as
            // GarageUI BuildContentScroll); RectMask2D needs no stencil.
            viewportGO.AddComponent<RectMask2D>();

            GameObject contentGO = new GameObject("Content", typeof(RectTransform));
            contentGO.transform.SetParent(viewportGO.transform, false);
            RectTransform contentRect = contentGO.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 0f);
            VerticalLayoutGroup contentLayout = contentGO.AddComponent<VerticalLayoutGroup>();
            // 2026-12-03 build #72: spacing 0 — the body is several chunk
            // Texts stacked in order (see below); they must join
            // seamlessly, exactly as the single block they replace did.
            contentLayout.spacing = 0f;
            contentLayout.padding = new RectOffset(4, 4, 4, 4);
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            ContentSizeFitter fitter = contentGO.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewportRect;
            scroll.content = contentRect;

            // 2026-12-03 build #72: the body used to be ONE Text holding
            // the whole credits string. At 26,194 characters it generates
            // ~85,660 vertices — over the 65,535-vertex limit of a single
            // UI mesh (16-bit triangle indices, ~16,383 characters) — so
            // Unity drops the entire body Text and the panel renders blank
            // while the title and CLOSE (small separate Texts) still show.
            // The text is now split into chunk Texts, each well under the
            // limit, stacked in order; joined they are exactly the same
            // string, so every section and entry renders unchanged.
            // Build #492 (Jesse 2026-12-22): Jewel's profile
            // picture beside the credits that mention her. The
            // body is built from segments — text runs chunked as
            // before, portrait entries as a picture + text row.
            // Joined, the text is exactly BuildCreditsText().
            foreach (CreditsData.CreditsSegment segment
                in CreditsData.BuildCreditsSegments())
            {
                if (string.IsNullOrEmpty(segment.PortraitResource))
                {
                    foreach (string chunk in CreditsData.ChunkText(segment.Text))
                    {
                        Text body = CreateText(contentGO.transform, chunk, 20, textColor, TextAnchor.UpperLeft);
                        body.supportRichText = true;
                        LayoutElement bodySize = body.gameObject.AddComponent<LayoutElement>();
                        bodySize.flexibleWidth = 1f;
                    }
                }
                else
                {
                    BuildPortraitRow(contentGO.transform, segment);
                }
            }
        }

        // Build #492: one credit entry with its profile picture
        // on the left and the entry text on the right. If the
        // picture fails to load the row is just the text, so the
        // credit itself always shows.
        private void BuildPortraitRow(Transform parent,
            CreditsData.CreditsSegment segment)
        {
            GameObject rowGO = new GameObject("PortraitCreditRow",
                typeof(RectTransform));
            rowGO.transform.SetParent(parent, false);
            HorizontalLayoutGroup rowLayout =
                rowGO.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 12f;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = false;
            rowLayout.childAlignment = TextAnchor.UpperLeft;
            LayoutElement rowSize = rowGO.AddComponent<LayoutElement>();
            rowSize.flexibleWidth = 1f;

            Texture2D portrait =
                Resources.Load<Texture2D>(segment.PortraitResource);
            if (portrait != null)
            {
                GameObject portraitGO = new GameObject("Portrait",
                    typeof(RectTransform));
                portraitGO.transform.SetParent(rowGO.transform, false);
                RawImage portraitImage =
                    portraitGO.AddComponent<RawImage>();
                portraitImage.texture = portrait;
                LayoutElement portraitSize =
                    portraitGO.AddComponent<LayoutElement>();
                // Build #494 (Jesse 2026-12-23): small like the
                // creator card portrait (96x96, MainMenuUI /
                // LoadingScreen), down from 140x140.
                portraitSize.minWidth = 96f;
                portraitSize.preferredWidth = 96f;
                portraitSize.minHeight = 96f;
                portraitSize.preferredHeight = 96f;
                portraitSize.flexibleWidth = 0f;
                portraitSize.flexibleHeight = 0f;
            }

            Text body = CreateText(rowGO.transform, segment.Text, 20,
                textColor, TextAnchor.UpperLeft);
            body.supportRichText = true;
            LayoutElement bodySize =
                body.gameObject.AddComponent<LayoutElement>();
            bodySize.flexibleWidth = 1f;
        }

        private GameObject CreatePanel(Transform parent, Color color, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            return go;
        }

        private Text CreateText(Transform parent, string text, int fontSize, Color color, TextAnchor anchor)
        {
            GameObject textGO = new GameObject("Text", typeof(RectTransform));
            textGO.transform.SetParent(parent, false);
            Text uiText = textGO.AddComponent<Text>();
            uiText.font = defaultFont;
            uiText.fontSize = fontSize;
            uiText.color = color;
            uiText.alignment = anchor;
            uiText.horizontalOverflow = HorizontalWrapMode.Wrap;
            uiText.verticalOverflow = VerticalWrapMode.Truncate;
            uiText.text = text;
            uiText.resizeTextForBestFit = false;
            return uiText;
        }

        private Button CreateButton(Transform parent, string label, int fontSize, Color normalColor, UnityAction onClick)
        {
            GameObject go = new GameObject("Button", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = normalColor;
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = normalColor;
            colors.highlightedColor = new Color(0.32f, 0.35f, 0.42f, 1.0f);
            colors.pressedColor = new Color(0.15f, 0.17f, 0.21f, 1.0f);
            colors.disabledColor = new Color(0.35f, 0.35f, 0.35f, 1.0f);
            button.colors = colors;
            button.onClick.AddListener(AudioManager.PlayClick);
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }
            Text labelText = CreateText(go.transform, label, fontSize, Color.white, TextAnchor.MiddleCenter);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return button;
        }
    }
}
