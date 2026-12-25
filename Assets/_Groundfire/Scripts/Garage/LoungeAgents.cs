using System;
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Hangar lounge agents (2026-12-08, build #261 — hangar lounges,
    /// Jesse: "Add lounges in every hanger just like Gof2 where agents
    /// from different races will offer to sell things, import character
    /// images and portraits from Gof2 and Gof3 for these agents" and
    /// "Import appropriate agent voice waves from gof2 from the space
    /// lounges and use where appropriate").
    ///
    /// Design: ~/workspace/gof2_ground/build261/BUILD261_NOTES.md.
    /// The roster is FIXED per hangar, seeded by the hangar's TownId
    /// (design §3.2, PROPOSAL — Jesse decides fixed vs random per
    /// visit), 4 agents per lounge (PROPOSAL), weighted by the world's
    /// race, always multi-race. Only the 7 races with GoF2 lounge
    /// voices, bar-visitor meshes and name pools appear as agents
    /// (design §3.5 option (a), the default — races with no voice do
    /// NOT appear; no borrowed voices, ever).
    ///
    /// The lounge covers EVERY hangar in EVERY world (16 worlds, 372
    /// TownIds at this head). Nothing here hard-codes a world list —
    /// the roster derives the world from the TownId via
    /// WorldData.WorldOf, so future worlds get lounges automatically.
    ///
    /// Portraits (build #463, Jesse): the ORIGINAL GoF2 agent art
    /// -- the bar-visitor silhouettes (visitor_*.aei from the GoF2
    /// FHD OBB; GoF2 has no 2D character portraits, design §4.6),
    /// staged as Resources/Lounge/Portraits/Gof2_&lt;Race&gt;.png --
    /// for both the agent card and the large detail portrait, all
    /// 7 voice races incl. Nivelian. The GoF3D grid (§4.2) and
    /// GoF3 Manticore (§4.3) arrays below stay as fallback data
    /// only; the portrait lookups no longer use them. Voices: GoF2
    /// FSB banks, staged as Resources/Audio/Lounge/&lt;FSB sample
    /// name&gt;.mp3 (§5.5). Names: GoF2 OBB pools (LoungeNames.cs).
    /// </summary>
    public static class LoungeAgents
    {
        /// <summary>Agents per lounge (design §3.2, PROPOSAL).</summary>
        public const int AgentsPerLounge = 4;

        /// <summary>Wingman hire price (PROPOSAL — the design sets no
        /// price; 5,000 matches build #262's proposed flat wingman
        /// price, WingmanStore.HireFeePerWingman). Build #262: the
        /// lounge hire charges this price through WingmanStore as
        /// permanent ownership — the 10-minute contract
        /// (WingmanHireSeconds) is a GoF2 rule, not adopted.</summary>
        public const int WingmanHirePrice = 5000;

        /// <summary>Wingman hire duration (GoF2 rule, design §3.3):
        /// 10 minutes of active flight time. Build #262: NOT adopted
        /// — Groundfire wingmen are permanent ownership, and no hire
        /// records this value any more. Retained for the #261 save
        /// shape only.</summary>
        public const float WingmanHireSeconds = 600f;

        /// <summary>The six Kaamo special ships (design §3.3 — the
        /// Umnar Zoboon role). All six are VehicleIds in Groundfire.</summary>
        public static readonly VehicleId[] SpecialShips = new VehicleId[]
        {
            VehicleId.Gof2BergerCrossSpecial,
            VehicleId.Gof2Darkzov,
            VehicleId.Gof2GrozaMkII,
            VehicleId.Gof2KinzerRS,
            VehicleId.Gof2PhantomXT,
            VehicleId.Gof2TenetaRED
        };

        // ---------- voices (design §5, Appendix A) ----------

        /// <summary>FSB sample-name prefix per voice race.</summary>
        public static string VoicePrefix(LoungeVoiceRace race)
        {
            switch (race)
            {
                case LoungeVoiceRace.Bobolan: return "BOBOLAN";
                case LoungeVoiceRace.Grey: return "GREY";
                case LoungeVoiceRace.Multipod: return "MULTIPOD";
                case LoungeVoiceRace.Nivelian: return "NIVELIAN";
                case LoungeVoiceRace.TerranFemale: return "TERRAN_FEMALE";
                case LoungeVoiceRace.TerranMale: return "TERRAN_MALE";
                case LoungeVoiceRace.Vossk: return "VOSSK";
                case LoungeVoiceRace.Midorian: return "TERRAN_MALE"; // #491 borrowed voice, see enum note
            }
            return "TERRAN_MALE";
        }

        /// <summary>Variant counts per category (design Appendix A —
        /// uniform across all 7 races). GENERIC has 7 (_01–_05 in the
        /// LOUNGE bank + _06–_07 in the VOICE bank); FIGHT has 4
        /// (Terran male _04 is in the VOICE bank, same staged name).</summary>
        public static int VoiceVariantCount(string category)
        {
            switch (category)
            {
                case "BLUEPRINT": return 3;
                case "CHALLENGE": return 4;
                case "COORDINATES": return 3;
                case "DELIVERY": return 4;
                case "DIPLOMAT": return 4;
                case "FIGHT": return 4;
                case "GENERIC": return 7;
                case "GENERIC_NEG": return 4;
                case "NURMALSO": return 3;
                case "PRODUCTION": return 4;
                case "SPECIAL": return 4;
                case "WINGMAN": return 4;
            }
            return 1;
        }

        /// <summary>The staged clip resource name for a race + category
        /// + variant (1-based), e.g.
        /// "BOBOLAN_GREETING_LOUNGE_GENERIC_01" — the FSB sample name,
        /// staged as Resources/Audio/Lounge/&lt;name&gt;.mp3. Variant is
        /// clamped to the category's count.</summary>
        public static string VoiceClipName(LoungeVoiceRace race, string category, int variant)
        {
            int count = VoiceVariantCount(category);
            int v = Mathf.Clamp(variant, 1, count);
            return VoicePrefix(race) + "_GREETING_LOUNGE_" + category + "_" + v.ToString("D2");
        }

        /// <summary>A random variant's clip name for a race + category.
        /// NURMALSO is never returned — its meaning is unresolved
        /// (design §5.3) and it is not wired (design §5.6).</summary>
        public static string RandomVoiceClip(LoungeVoiceRace race, string category, System.Random rng)
        {
            if (category == "NURMALSO")
            {
                category = "GENERIC";
            }
            int count = VoiceVariantCount(category);
            int v = rng != null ? rng.Next(1, count + 1) : 1;
            return VoiceClipName(race, category, v);
        }

        /// <summary>The spoken line for a category, as text (design
        /// §5.3 — Whisper-tiny transcriptions of the Terran lines,
        /// approximate; the category name is the reliable identifier).
        /// Shown under the agent's portrait with the voice line.</summary>
        public static string GreetingTextForCategory(string category)
        {
            switch (category)
            {
                case "GENERIC": return "Greetings.";
                case "GENERIC_NEG": return "Ah!";
                case "WINGMAN": return "Need a few hands?";
                case "SPECIAL": return "Are you a tough guy?";
                case "FIGHT": return "I need help.";
                case "BLUEPRINT": return "I have something special.";
                case "CHALLENGE": return "Wanna make a bet?";
                case "COORDINATES": return "Want to buy a map?";
                case "DELIVERY": return "I could use a hand.";
                case "DIPLOMAT": return "I've heard of you.";
                case "PRODUCTION": return "Do you have a minute?";
            }
            return "Greetings.";
        }

        /// <summary>The voice category for an offer kind (design §5.6):
        /// the line that plays when the offer is shown.</summary>
        public static string VoiceCategoryForOffer(LoungeOfferKind kind, MissionType missionKind)
        {
            switch (kind)
            {
                case LoungeOfferKind.Wingman: return "WINGMAN";
                case LoungeOfferKind.SpecialShip: return "SPECIAL";
                case LoungeOfferKind.Weapon: return "SPECIAL";
                case LoungeOfferKind.Equipment: return "SPECIAL";
                case LoungeOfferKind.Commodity: return "SPECIAL";
                case LoungeOfferKind.Mission:
                    switch (missionKind)
                    {
                        case MissionType.Delivery: return "DELIVERY";
                        case MissionType.Bounty: return "FIGHT";
                        case MissionType.Scan: return "COORDINATES";
                    }
                    return "DELIVERY";
            }
            return "GENERIC";
        }

        // ---------- portraits (design §4) ----------

        /// <summary>Build #463 (Jesse): the original GoF2 agent
        /// portrait for a voice race — the bar-visitor silhouette
        /// texture (visitor_*.aei, GoF2 FHD OBB), upper-body crop,
        /// gamma-lifted over a lounge-blue backdrop (the silhouettes
        /// are near-black in the original; lift/backdrop are
        /// Jewel's calls). One portrait per race, so the card and
        /// detail lookups ignore the portrait index.</summary>
        public static string GoF2PortraitResource(LoungeVoiceRace race)
        {
            switch (race)
            {
                case LoungeVoiceRace.Bobolan:
                    return "Lounge/Portraits/Gof2_Bobolan";
                case LoungeVoiceRace.Grey:
                    return "Lounge/Portraits/Gof2_Grey";
                case LoungeVoiceRace.Multipod:
                    return "Lounge/Portraits/Gof2_Multipod";
                case LoungeVoiceRace.Nivelian:
                    return "Lounge/Portraits/Gof2_Nivelian";
                case LoungeVoiceRace.TerranFemale:
                    return "Lounge/Portraits/Gof2_TerranFemale";
                case LoungeVoiceRace.TerranMale:
                    return "Lounge/Portraits/Gof2_TerranMale";
                case LoungeVoiceRace.Vossk:
                    return "Lounge/Portraits/Gof2_Vossk";
                case LoungeVoiceRace.Midorian:
                    return "Lounge/Portraits/Gof2_Midorian";
            }
            return "Lounge/Portraits/Gof2_TerranMale";
        }

        /// <summary>GoF3D grid portraits per voice race (design §4.2 —
        /// FALLBACK DATA since build #463: kept in code, no longer
        /// returned by PortraitResource/DetailPortraitResource. (
        /// the cell→race table, in cell order). The staged file is
        /// Resources/Lounge/Portraits/Gof3d_&lt;Race&gt;_&lt;nn&gt;.png,
        /// upscaled to 256x256. Terran is split by gender from the
        /// design's descriptions: R1C0 (red-haired woman) and R2C2
        /// (blue-haired woman) are the female portraits; the other
        /// ten Terran cells are male. That split is a best call from
        /// the design's cell descriptions, not a labelled source.</summary>
        public static string[] GoF3DPortraits(LoungeVoiceRace race)
        {
            switch (race)
            {
                case LoungeVoiceRace.Bobolan:
                    return new string[] { "Gof3d_Bobolian_01" };
                case LoungeVoiceRace.Grey:
                    return new string[] { "Gof3d_Grey_01", "Gof3d_Grey_02" };
                case LoungeVoiceRace.Multipod:
                    return new string[] { "Gof3d_Octopod_01", "Gof3d_Octopod_02" };
                case LoungeVoiceRace.Nivelian:
                    // No 2D Nivelian portrait in either GoF3D/Manticore
                    // source (design §4.5), so this fallback array is
                    // empty. Since build #463 Nivelian agents show the
                    // original GoF2 bar-visitor portrait instead
                    // (Gof2_Nivelian, gamma-lifted) like every race.
                    return new string[0];
                case LoungeVoiceRace.TerranFemale:
                    return new string[] { "Gof3d_Terran_02", "Gof3d_Terran_05" };
                case LoungeVoiceRace.TerranMale:
                    return new string[]
                    {
                        "Gof3d_Terran_01", "Gof3d_Terran_03", "Gof3d_Terran_04",
                        "Gof3d_Terran_06", "Gof3d_Terran_07", "Gof3d_Terran_08",
                        "Gof3d_Terran_09", "Gof3d_Terran_10", "Gof3d_Terran_11",
                        "Gof3d_Terran_12"
                    };
                case LoungeVoiceRace.Vossk:
                    return new string[]
                    {
                        "Gof3d_Vossk_01", "Gof3d_Vossk_02", "Gof3d_Vossk_03",
                        "Gof3d_Vossk_04", "Gof3d_Vossk_05", "Gof3d_Vossk_06",
                        "Gof3d_Vossk_07"
                    };
            }
            return new string[0];
        }

        /// <summary>The large detail portrait for a race. Build
        /// #463 (Jesse): the original GoF2 bar-visitor portrait
        /// (GoF2PortraitResource) for every race incl. Nivelian;
        /// the index is unused (one portrait per race) and kept
        /// only for the existing call shape.</summary>
        public static string DetailPortraitResource(LoungeVoiceRace race, int index)
        {
            return PortraitResource(race, index);
        }

        /// <summary>The GoF3 Manticore detail portraits per voice race
        /// (LOUNGE_PORTRAIT_MANIFEST.md — 17 curated, 449x426, copied
        /// byte-for-byte). Races with no Manticore portrait return an
        /// empty array (Nivelian; Cyborg/Leonid/Occular are not voice
        /// races so they never appear as agents).</summary>
        public static string[] ManticorePortraits(LoungeVoiceRace race)
        {
            switch (race)
            {
                case LoungeVoiceRace.Bobolan:
                    return new string[] { "Gof3_Bobolian_01" };
                case LoungeVoiceRace.Grey:
                    return new string[]
                    {
                        "Gof3_Grey_01", "Gof3_Grey_02", "Gof3_Grey_03", "Gof3_Grey_04"
                    };
                case LoungeVoiceRace.Multipod:
                    return new string[] { "Gof3_Octopod_01", "Gof3_Octopod_02" };
                case LoungeVoiceRace.TerranFemale:
                    return new string[]
                    {
                        "Gof3_Terran_01", "Gof3_Terran_02", "Gof3_Terran_04", "Gof3_Terran_05"
                    };
                case LoungeVoiceRace.TerranMale:
                    return new string[] { "Gof3_Terran_03", "Gof3_Terran_06" };
                case LoungeVoiceRace.Vossk:
                    return new string[]
                    {
                        "Gof3_Vossk_01", "Gof3_Vossk_02", "Gof3_Vossk_03", "Gof3_Vossk_04"
                    };
            }
            return new string[0];
        }

        /// <summary>The card portrait resource path for a race.
        /// Build #463 (Jesse): the original GoF2 bar-visitor
        /// portrait for every race incl. Nivelian; the index is
        /// unused (one portrait per race).</summary>
        public static string PortraitResource(LoungeVoiceRace race, int index)
        {
            // Build #491 (Jesse 2026-12-22): Terran agents rotate
            // among 5 Jesse-supplied alternate profile pictures,
            // picked per agent (hangar + slot), so different
            // Terran encounters show different faces.
            if (race == LoungeVoiceRace.TerranMale ||
                race == LoungeVoiceRace.TerranFemale)
            {
                int alt = ((index % 5) + 5) % 5 + 1;
                return "Lounge/Portraits/TerranAlt" + alt;
            }
            return GoF2PortraitResource(race);
        }

        // ---------- world → race weighting (design §3.2) ----------

        /// <summary>The native lounge voice race for a world, if it has
        /// one. Worlds whose race has no GoF2 lounge voice (Midorian,
        /// Ceti, Leonid, Occular, Old Ones, Void, Pirate, Water) return
        /// null — their lounges draw all 7 voice races with equal
        /// weight (design §3.5 option (a): only the 7 voice races
        /// appear; no borrowed voices, no voiceless agents).</summary>
        public static LoungeVoiceRace? NativeVoiceRace(WorldId world)
        {
            switch (world)
            {
                case WorldId.Terran: return null; // Terran: both genders, handled below
                case WorldId.Vossk: return LoungeVoiceRace.Vossk;
                case WorldId.Vossk2: return LoungeVoiceRace.Vossk;
                case WorldId.Nivelian: return LoungeVoiceRace.Nivelian;
                case WorldId.Nivelian2: return LoungeVoiceRace.Nivelian;
                case WorldId.Octopod: return LoungeVoiceRace.Multipod;
                case WorldId.Grey: return LoungeVoiceRace.Grey;
                case WorldId.Bobolian: return LoungeVoiceRace.Bobolan;
                case WorldId.Midorian: return LoungeVoiceRace.Midorian;
                case WorldId.Midorian2: return LoungeVoiceRace.Midorian;
                case WorldId.Kaamo: return null; // casino: Terran-leaning, see GetRoster
            }
            return null;
        }

        private static LoungeVoiceRace[] AllVoiceRaces = new LoungeVoiceRace[]
        {
            LoungeVoiceRace.Bobolan, LoungeVoiceRace.Grey, LoungeVoiceRace.Multipod,
            LoungeVoiceRace.Nivelian, LoungeVoiceRace.TerranFemale, LoungeVoiceRace.TerranMale,
            LoungeVoiceRace.Vossk, LoungeVoiceRace.Midorian
        };

        /// <summary>The SpeciesId for a voice race (for the agent card's
        /// race label and any species-gated logic).</summary>
        public static SpeciesId SpeciesForVoiceRace(LoungeVoiceRace race)
        {
            switch (race)
            {
                case LoungeVoiceRace.Bobolan: return SpeciesId.Bobolian;
                case LoungeVoiceRace.Grey: return SpeciesId.Grey;
                case LoungeVoiceRace.Multipod: return SpeciesId.Octopod;
                case LoungeVoiceRace.Nivelian: return SpeciesId.Nivelians;
                case LoungeVoiceRace.TerranFemale: return SpeciesId.Terrans;
                case LoungeVoiceRace.TerranMale: return SpeciesId.Terrans;
                case LoungeVoiceRace.Vossk: return SpeciesId.Vossk;
                case LoungeVoiceRace.Midorian: return SpeciesId.Terrans;
            }
            return SpeciesId.Terrans;
        }

        /// <summary>Display label for a voice race on the agent card.</summary>
        public static string RaceLabel(LoungeVoiceRace race)
        {
            switch (race)
            {
                case LoungeVoiceRace.Bobolan: return "Bobolian";
                case LoungeVoiceRace.Grey: return "Grey";
                case LoungeVoiceRace.Multipod: return "Octopod";
                case LoungeVoiceRace.Nivelian: return "Nivelian";
                case LoungeVoiceRace.TerranFemale: return "Terran";
                case LoungeVoiceRace.TerranMale: return "Terran";
                case LoungeVoiceRace.Vossk: return "Vossk";
                case LoungeVoiceRace.Midorian: return "Midorian";
            }
            return "Terran";
        }

        // ---------- main hangars + named senior agents (design §3.2, PROPOSAL) ----------

        /// <summary>The main hangar town of a world (the first town of
        /// its TownId range). The named senior agent sits here.</summary>
        public static TownId MainHangarTown(WorldId world)
        {
            // build #390 (Dune system): a Dune planet's main
            // hangar is its slot-0 ground town.
            if (WorldData.IsGenericPlanetWorld(world))
            {
                return WorldData.GenericTown(world, 0);
            }
            switch (world)
            {
                case WorldId.Terran: return TownId.Dusthaven;
                case WorldId.Vossk: return TownId.VosskDusthaven;
                case WorldId.Vossk2: return TownId.Vossk2Dusthaven;
                case WorldId.Void: return TownId.VoidDusthaven;
                case WorldId.Mars: return TownId.MarsDusthaven;
                case WorldId.Nivelian: return TownId.NivelianNehebru;
                case WorldId.Nivelian2: return TownId.Nivelian2Nehebru;
                case WorldId.Midorian: return TownId.MidorianVarHastra;
                case WorldId.Midorian2: return TownId.Midorian2VarHastra;
                case WorldId.Pirate: return TownId.PirateJackSparrow;
                case WorldId.Pirate2: return TownId.Pirate2JackSparrow;
                case WorldId.Octopod: return TownId.OctopodJinetali;
                case WorldId.Grey: return TownId.GreyTorus;
                case WorldId.Bobolian: return TownId.BobolianZoboon;
                case WorldId.Ceti: return TownId.CetiKoiss;
                case WorldId.Leonid: return TownId.LeonidLion;
                case WorldId.Occular: return TownId.OccularOcula;
                case WorldId.OldOnes: return TownId.OldOnesCitadel;
                case WorldId.Kaamo: return TownId.KaamoJackpot;
                case WorldId.Water: return TownId.WaterAbyss;
                // 2026-12-12 (build #377 — Sol planet worlds):
                // each planet's first ground town (also its
                // space station dock twin). No senior agent is
                // named for the Sol worlds (SeniorAgentForWorld
                // unchanged), so their main-hangar rosters are
                // the weighted random agents.
                case WorldId.Mercury: return TownId.MercuryCaloris;
                case WorldId.Venus: return TownId.VenusAphrodite;
                case WorldId.Jupiter: return TownId.JupiterIo;
                case WorldId.Saturn: return TownId.SaturnTitan;
                case WorldId.Uranus: return TownId.UranusTitania;
                case WorldId.Neptune: return TownId.NeptuneTriton;
                case WorldId.Pluto: return TownId.PlutoCharon;
                case WorldId.Earth: return TownId.EarthDusthaven; // build #383
            }
            return TownId.Dusthaven;
        }

        /// <summary>The named senior agent for a world's main hangar
        /// (design §3.2, PROPOSAL — one per world). Only five worlds
        /// have one (the design names five senior agents); the other
        /// 22 records in agents.bin are not placed. The race is the
        /// world's native voice race (Void/Mars default to Terran —
        /// Void has no native voice race and Mars is Terran-based).
        /// Returns false when the world has no senior agent.</summary>
        public static bool SeniorAgentForWorld(WorldId world, out string name, out LoungeVoiceRace race)
        {
            name = null;
            race = LoungeVoiceRace.TerranMale;
            switch (world)
            {
                case WorldId.Terran: name = "Gunant Breh"; race = LoungeVoiceRace.TerranMale; return true;
                case WorldId.Vossk: name = "Nemor Kalant"; race = LoungeVoiceRace.Vossk; return true;
                case WorldId.Void: name = "Tedanor"; race = LoungeVoiceRace.TerranMale; return true;
                case WorldId.Mars: name = "Longwei Zhou"; race = LoungeVoiceRace.TerranMale; return true;
                case WorldId.Nivelian: name = "Jelka Lithgow"; race = LoungeVoiceRace.Nivelian; return true;
            }
            return false;
        }

        // ---------- roster (design §3.2) ----------

        /// <summary>The lounge roster for a hangar: 4 agents, fixed by
        /// TownId (same agents every visit — a player learns who is
        /// where). Seeded Random((int)town * 1000003 + 1337), the same
        /// seed shape as the mission board. Weighted by the world's
        /// race (native race weight 3, others 1; Terran/Kaamo lean
        /// Terran; worlds with no native voice race draw all 7
        /// equally). Always multi-race: if all 4 land on one race,
        /// the last is forced to a different race. Named agents: the
        /// Kaamo main hangar (KaamoJackpot) gets Jakk + Umnar Zoboon
        /// (Bobolian); other main hangars get their senior agent
        /// (SeniorAgentForWorld). Every other slot is a random agent
        /// named from the race's GoF2 name pool.</summary>
        public static LoungeAgent[] GetRoster(TownId town)
        {
            WorldId world = WorldData.WorldOf(town);
            System.Random rng = new System.Random((int)town * 1000003 + 1337);
            LoungeAgent[] roster = new LoungeAgent[AgentsPerLounge];
            int filled = 0;

            // Kaamo main hangar: the two Zoboon dealers (design §3.2 —
            // they appear ONLY in a Kaamo-equivalent lounge; Kaamo
            // exists since build #264, so they appear here).
            if (town == TownId.KaamoJackpot)
            {
                roster[filled++] = MakeNamedAgent("Jakk Zoboon", LoungeVoiceRace.Bobolan, town, rng, filled);
                roster[filled++] = MakeNamedAgent("Umnar Zoboon", LoungeVoiceRace.Bobolan, town, rng, filled);
            }
            else if (town == MainHangarTown(world))
            {
                string seniorName;
                LoungeVoiceRace seniorRace;
                if (SeniorAgentForWorld(world, out seniorName, out seniorRace))
                {
                    roster[filled++] = MakeNamedAgent(seniorName, seniorRace, town, rng, filled);
                }
            }

            while (filled < AgentsPerLounge)
            {
                LoungeVoiceRace race = PickWeightedRace(world, rng);
                roster[filled] = MakeRandomAgent(race, town, rng, filled);
                filled++;
            }

            // Multi-race guarantee: if all 4 are one race, force the
            // last to a different race (keep its name/offer, change
            // race + portrait + voice).
            bool allSame = true;
            for (int i = 1; i < roster.Length; i++)
            {
                if (roster[i].VoiceRace != roster[0].VoiceRace)
                {
                    allSame = false;
                    break;
                }
            }
            if (allSame)
            {
                LoungeVoiceRace other = roster[0].VoiceRace == LoungeVoiceRace.Vossk
                    ? LoungeVoiceRace.Grey : LoungeVoiceRace.Vossk;
                roster[roster.Length - 1] = RetargetAgent(roster[roster.Length - 1], other, rng);
            }
            return roster;
        }

        private static LoungeVoiceRace PickWeightedRace(WorldId world, System.Random rng)
        {
            // Native race weight 3, each other race weight 1. Terran
            // and Kaamo lean Terran (both genders share the weight).
            // Worlds with no native voice race: all 7 equal.
            int[] weights = new int[AllVoiceRaces.Length];
            for (int i = 0; i < weights.Length; i++)
            {
                weights[i] = 1;
            }
            LoungeVoiceRace? native = NativeVoiceRace(world);
            if (world == WorldId.Terran || world == WorldId.Mars || world == WorldId.Kaamo)
            {
                weights[(int)LoungeVoiceRace.TerranFemale] = 2;
                weights[(int)LoungeVoiceRace.TerranMale] = 2;
            }
            else if (native.HasValue)
            {
                weights[(int)native.Value] = 3;
            }
            int total = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                total += weights[i];
            }
            int roll = rng.Next(total);
            for (int i = 0; i < weights.Length; i++)
            {
                roll -= weights[i];
                if (roll < 0)
                {
                    return AllVoiceRaces[i];
                }
            }
            return LoungeVoiceRace.TerranMale;
        }

        private static LoungeAgent MakeNamedAgent(string name, LoungeVoiceRace race, TownId town, System.Random rng, int slot)
        {
            LoungeAgent agent = new LoungeAgent();
            agent.Name = name;
            agent.VoiceRace = race;
            agent.Species = SpeciesForVoiceRace(race);
            agent.IsFemale = race == LoungeVoiceRace.TerranFemale;
            agent.IsNamed = true;
            agent.RaceLabel = RaceLabel(race);
            int portraitIndex = PickPortraitIndex(race, town, slot, rng);
            agent.PortraitResource = PortraitResource(race, portraitIndex);
            agent.DetailPortraitResource = DetailPortraitResource(race, portraitIndex);
            // Named GoF2 Terran agents Jesse has not updated
            // (Tedanor, Longwei Zhou) show their ORIGINAL GoF2
            // profile picture instead of the TerranAlt rotation
            // (Jesse v559). Gunant Breh instead uses Jesse's
            // supplied Midorian picture (Jesse v560). Random
            // Terran agents keep Jesse's supplied pictures, and
            // the supplied Vossk/Void/Nivelian/Midorian/Octopod
            // pictures are untouched.
            if (name == "Gunant Breh")
            {
                agent.PortraitResource =
                    "Lounge/Portraits/Gof2_Midorian";
                agent.DetailPortraitResource =
                    agent.PortraitResource;
            }
            else if (race == LoungeVoiceRace.TerranMale)
            {
                agent.PortraitResource =
                    "Lounge/Portraits/Gof2_TerranMale";
                agent.DetailPortraitResource =
                    agent.PortraitResource;
            }
            BuildOffer(agent, town, rng, slot);
            return agent;
        }

        private static LoungeAgent MakeRandomAgent(LoungeVoiceRace race, TownId town, System.Random rng, int slot)
        {
            LoungeAgent agent = new LoungeAgent();
            agent.Name = RandomName(race, rng);
            agent.VoiceRace = race;
            agent.Species = SpeciesForVoiceRace(race);
            agent.IsFemale = race == LoungeVoiceRace.TerranFemale;
            agent.IsNamed = false;
            agent.RaceLabel = RaceLabel(race);
            int portraitIndex = PickPortraitIndex(race, town, slot, rng);
            agent.PortraitResource = PortraitResource(race, portraitIndex);
            agent.DetailPortraitResource = DetailPortraitResource(race, portraitIndex);
            BuildOffer(agent, town, rng, slot);
            return agent;
        }

        private static LoungeAgent RetargetAgent(LoungeAgent agent, LoungeVoiceRace race, System.Random rng)
        {
            agent.VoiceRace = race;
            agent.Species = SpeciesForVoiceRace(race);
            agent.IsFemale = race == LoungeVoiceRace.TerranFemale;
            agent.RaceLabel = RaceLabel(race);
            int portraitCount = GoF3DPortraits(race).Length;
            int portraitIndex = portraitCount > 0 ? rng.Next(portraitCount) : 0;
            agent.PortraitResource = PortraitResource(race, portraitIndex);
            agent.DetailPortraitResource = DetailPortraitResource(race, portraitIndex);
            return agent;
        }

        // Build #463: the index no longer selects the shown
        // portrait (one original GoF2 portrait per race); it is
        // kept deterministic so the roster shape is unchanged.
        private static int PickPortraitIndex(LoungeVoiceRace race, TownId town, int slot, System.Random rng)
        {
            // Build #491: Terran index selects among the 5
            // alternate profile pictures (see PortraitResource).
            if (race == LoungeVoiceRace.TerranMale ||
                race == LoungeVoiceRace.TerranFemale)
            {
                return ((int)town * 7 + slot * 3) % 5;
            }
            string[] portraits = GoF3DPortraits(race);
            if (portraits.Length == 0)
            {
                return 0;
            }
            // Deterministic per (town, slot) so the same agent shows
            // the same portrait every visit; the rng only breaks ties
            // when a race has one portrait (index 0 anyway).
            return ((int)town * 7 + slot * 3) % portraits.Length;
        }

        /// <summary>A lore-correct random name from the race's GoF2
        /// name pool (first + surname). Grey has first names only
        /// (no surnames file); Terran male/female share the surname
        /// pool. Names are verbatim from the OBB pools.</summary>
        public static string RandomName(LoungeVoiceRace race, System.Random rng)
        {
            string first = null;
            string surname = null;
            switch (race)
            {
                case LoungeVoiceRace.Bobolan:
                    first = LoungeNames.BobolianFirst[rng.Next(LoungeNames.BobolianFirst.Length)];
                    surname = LoungeNames.BobolianSurnames[rng.Next(LoungeNames.BobolianSurnames.Length)];
                    break;
                case LoungeVoiceRace.Grey:
                    first = LoungeNames.GreyFirst[rng.Next(LoungeNames.GreyFirst.Length)];
                    break;
                case LoungeVoiceRace.Multipod:
                    first = LoungeNames.MultipodFirst[rng.Next(LoungeNames.MultipodFirst.Length)];
                    surname = LoungeNames.MultipodSurnames[rng.Next(LoungeNames.MultipodSurnames.Length)];
                    break;
                case LoungeVoiceRace.Nivelian:
                    first = LoungeNames.NivelianFirst[rng.Next(LoungeNames.NivelianFirst.Length)];
                    surname = LoungeNames.NivelianSurnames[rng.Next(LoungeNames.NivelianSurnames.Length)];
                    break;
                case LoungeVoiceRace.TerranFemale:
                    first = LoungeNames.TerranFemaleFirst[rng.Next(LoungeNames.TerranFemaleFirst.Length)];
                    surname = LoungeNames.TerranSurnames[rng.Next(LoungeNames.TerranSurnames.Length)];
                    break;
                case LoungeVoiceRace.TerranMale:
                    first = LoungeNames.TerranMaleFirst[rng.Next(LoungeNames.TerranMaleFirst.Length)];
                    surname = LoungeNames.TerranSurnames[rng.Next(LoungeNames.TerranSurnames.Length)];
                    break;
                case LoungeVoiceRace.Vossk:
                    first = LoungeNames.VosskFirst[rng.Next(LoungeNames.VosskFirst.Length)];
                    surname = LoungeNames.VosskSurnames[rng.Next(LoungeNames.VosskSurnames.Length)];
                    break;
                case LoungeVoiceRace.Midorian:
                    first = LoungeNames.TerranMaleFirst[rng.Next(LoungeNames.TerranMaleFirst.Length)];
                    surname = LoungeNames.TerranSurnames[rng.Next(LoungeNames.TerranSurnames.Length)];
                    break;
            }
            if (string.IsNullOrEmpty(first))
            {
                return "Agent";
            }
            if (string.IsNullOrEmpty(surname))
            {
                return first;
            }
            return first + " " + surname;
        }

        // ---------- offers (design §3.3, §3.4) ----------

        /// <summary>Build an agent's offer, by race role (design §3.3):
        /// Bobolian = special ships + equipment; Grey = missions +
        /// equipment; Octopod = commodities + wingmen; Nivelian =
        /// missions + weapons; Vossk = weapons + combat missions;
        /// Terran = general (missions / commodities / wingmen). The
        /// offer is deterministic per (town, agent slot) — the same
        /// offer every visit to the same hangar (the offer seed lives
        /// in the hangar's save state). Offer refresh per design §3.4
        /// (once per in-game day at the same hangar) is NOT implemented
        /// — there is no in-game day counter to key it on (open
        /// decision 22); offers differ per hangar (the seed is
        /// per-hangar) but are stable within one hangar.</summary>
        private static void BuildOffer(LoungeAgent agent, TownId town, System.Random rng, int slot)
        {
            int roll = rng.Next(100);
            switch (agent.VoiceRace)
            {
                case LoungeVoiceRace.Bobolan:
                    if (roll < 50) { BuildSpecialShipOffer(agent, town, rng, slot); }
                    else { BuildEquipmentOffer(agent, rng); }
                    break;
                case LoungeVoiceRace.Grey:
                    if (roll < 55) { BuildMissionOffer(agent, town, rng, slot, MissionType.Scan); }
                    else { BuildEquipmentOffer(agent, rng); }
                    break;
                case LoungeVoiceRace.Multipod:
                    if (roll < 50) { BuildCommodityOffer(agent, town, rng); }
                    else { BuildWingmanOffer(agent); }
                    break;
                case LoungeVoiceRace.Nivelian:
                    if (roll < 55) { BuildMissionOffer(agent, town, rng, slot, MissionType.Delivery); }
                    else { BuildWeaponOffer(agent, rng); }
                    break;
                case LoungeVoiceRace.Vossk:
                    if (roll < 50) { BuildWeaponOffer(agent, rng); }
                    else { BuildMissionOffer(agent, town, rng, slot, MissionType.Bounty); }
                    break;
                default: // Terran (male/female): generalist
                    if (roll < 40) { BuildMissionOffer(agent, town, rng, slot, PickMissionKind(rng)); }
                    else if (roll < 70) { BuildCommodityOffer(agent, town, rng); }
                    else { BuildWingmanOffer(agent); }
                    break;
            }
            agent.OfferLine = OfferLineFor(agent);
            agent.OfferDetail = GreetingTextForCategory(VoiceCategoryForOffer(agent.OfferKind, agent.MissionKind));
        }

        private static MissionType PickMissionKind(System.Random rng)
        {
            int roll = rng.Next(3);
            if (roll == 0) { return MissionType.Delivery; }
            if (roll == 1) { return MissionType.Bounty; }
            return MissionType.Scan;
        }

        private static string OfferLineFor(LoungeAgent agent)
        {
            switch (agent.OfferKind)
            {
                case LoungeOfferKind.Wingman: return "Wingman for hire";
                case LoungeOfferKind.SpecialShip: return "Special ship";
                case LoungeOfferKind.Weapon: return "Weapons";
                case LoungeOfferKind.Equipment: return "Equipment";
                case LoungeOfferKind.Commodity: return "Black-market goods";
                case LoungeOfferKind.Mission:
                    switch (agent.MissionKind)
                    {
                        case MissionType.Delivery: return "Delivery job";
                        case MissionType.Bounty: return "Bounty hunt";
                        case MissionType.Scan: return "Survey job";
                    }
                    return "Mission";
            }
            return "Trader";
        }

        private static void BuildWingmanOffer(LoungeAgent agent)
        {
            agent.OfferKind = LoungeOfferKind.Wingman;
            agent.OfferPrice = WingmanHirePrice;
            agent.OfferLabel = "Hire " + agent.Name + " — " + WingmanHirePrice.ToString("N0") + " cr";
            agent.OfferDetail = GreetingTextForCategory("WINGMAN");
        }

        private static void BuildSpecialShipOffer(LoungeAgent agent, TownId town, System.Random rng, int slot)
        {
            // The special on sale is the hangar's saved one (stable
            // per hangar, survives save/load). If the player owns all
            // six specials, fall back to an equipment offer.
            LoungeHangarSave state = GetHangarState(town);
            VehicleId ship = (VehicleId)state.specialShipId;
            if (!IsSpecialShip(ship) || IsSpecialShipOwned(ship))
            {
                ship = PickUnownedSpecial(town, rng);
            }
            if (ship == (VehicleId)(-1))
            {
                BuildEquipmentOffer(agent, rng);
                return;
            }
            state.specialShipId = (int)ship;
            VehicleData data = VehicleData.Get(ship);
            agent.OfferKind = LoungeOfferKind.SpecialShip;
            agent.SpecialShipId = ship;
            agent.OfferPrice = data != null ? data.Price : 150000;
            state.specialShipPrice = agent.OfferPrice;
            string shipName = data != null ? data.DisplayName : ship.ToString();
            agent.OfferLabel = shipName + " — " + agent.OfferPrice.ToString("N0") + " cr";
            agent.OfferDetail = GreetingTextForCategory("SPECIAL");
        }

        private static bool IsSpecialShip(VehicleId id)
        {
            for (int i = 0; i < SpecialShips.Length; i++)
            {
                if (SpecialShips[i] == id)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Whether the player owns a vehicle (used by
        /// LoungeUI to tell whether a lounge special-ship buy
        /// succeeded — GarageUI.BuyVehicle reports nothing).</summary>
        public static bool IsVehicleOwned(VehicleId id)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.OwnedVehicles == null)
            {
                return false;
            }
            for (int i = 0; i < gameManager.OwnedVehicles.Count; i++)
            {
                if (gameManager.OwnedVehicles[i].id == id)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsSpecialShipOwned(VehicleId id)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.OwnedVehicles == null)
            {
                return false;
            }
            for (int i = 0; i < gameManager.OwnedVehicles.Count; i++)
            {
                if (gameManager.OwnedVehicles[i].id == id)
                {
                    return true;
                }
            }
            return false;
        }

        private static VehicleId PickUnownedSpecial(TownId town, System.Random rng)
        {
            // Seeded order per hangar, so the same hangar offers the
            // same special until it is bought.
            int start = ((int)town * 5 + 3) % SpecialShips.Length;
            for (int k = 0; k < SpecialShips.Length; k++)
            {
                VehicleId candidate = SpecialShips[(start + k) % SpecialShips.Length];
                if (!IsSpecialShipOwned(candidate))
                {
                    return candidate;
                }
            }
            return (VehicleId)(-1);
        }

        private static void BuildWeaponOffer(LoungeAgent agent, System.Random rng)
        {
            WeaponDef def = WeaponCatalogue.All[rng.Next(WeaponCatalogue.All.Length)];
            agent.OfferKind = LoungeOfferKind.Weapon;
            agent.WeaponId = def.Id;
            agent.OfferPrice = def.Price;
            agent.OfferLabel = def.Name + " — " + def.Price.ToString("N0") + " cr";
            agent.OfferDetail = GreetingTextForCategory("SPECIAL");
        }

        private static void BuildEquipmentOffer(LoungeAgent agent, System.Random rng)
        {
            EquipmentDef def = EquipmentCatalogue.All[rng.Next(EquipmentCatalogue.All.Length)];
            agent.OfferKind = LoungeOfferKind.Equipment;
            agent.EquipmentId = def.Id;
            agent.OfferPrice = def.Price;
            agent.OfferLabel = def.Name + " — " + def.Price.ToString("N0") + " cr";
            agent.OfferDetail = GreetingTextForCategory("SPECIAL");
        }

        /// <summary>Black-market commodity goods (design §3.3/§3.4):
        /// valuable goods sold 20% cheaper than the official price
        /// (proposal 9 — lounge prices follow garage prices except
        /// black-market goods, which are cheaper). The discount is
        /// applied at purchase (BuyLoungeCommodity), not by the
        /// market price.</summary>
        private static readonly CommodityId[] BlackMarketGoods = new CommodityId[]
        {
            CommodityId.Artefacts, CommodityId.RareAnimals, CommodityId.Drugs,
            CommodityId.Luxury, CommodityId.Gemstones, CommodityId.Nautilus,
            CommodityId.Gold, CommodityId.VoidCrystals
        };

        private static void BuildCommodityOffer(LoungeAgent agent, TownId town, System.Random rng)
        {
            CommodityId commodity = BlackMarketGoods[rng.Next(BlackMarketGoods.Length)];
            int qty = rng.Next(1, 4);
            EconomyManager economy = EconomyManager.Instance;
            int official = economy != null ? economy.GetPrice(commodity, town) * qty : 0;
            int discounted = Mathf.Max(1, Mathf.RoundToInt(official * 0.8f));
            agent.OfferKind = LoungeOfferKind.Commodity;
            agent.Commodity = commodity;
            agent.CommodityQty = qty;
            agent.OfferPrice = discounted;
            agent.OfferLabel = commodity.ToString() + " x" + qty + " — " + discounted.ToString("N0") + " cr (black market)";
            agent.OfferDetail = GreetingTextForCategory("SPECIAL");
        }

        private static void BuildMissionOffer(LoungeAgent agent, TownId town, System.Random rng, int slot, MissionType kind)
        {
            agent.OfferKind = LoungeOfferKind.Mission;
            agent.MissionKind = kind;
            MissionTemplate template = MakeLoungeMission(town, rng, slot, kind);
            agent.OfferPrice = template != null ? template.reward : 0;
            string title = template != null && !string.IsNullOrEmpty(template.title) ? template.title : kind.ToString() + " job";
            agent.OfferLabel = title + " — " + agent.OfferPrice.ToString("N0") + " cr";
            agent.OfferDetail = GreetingTextForCategory(VoiceCategoryForOffer(LoungeOfferKind.Mission, kind));
        }

        /// <summary>Build a lounge mission template (same mission system
        /// as the station board — design §1 — but the agent is the
        /// giver). Rewards use the board's formulas (delivery
        /// 150 + 20 x qty; bounty 200 + 150 x count; scan 250, all
        /// through the reputation multiplier). The id carries the
        /// hangar's offer seed so it changes when offers re-roll.</summary>
        public static MissionTemplate MakeLoungeMission(TownId town, System.Random rng, int slot, MissionType kind)
        {
            WorldId world = WorldData.WorldOf(town);
            LoungeHangarSave state = GetHangarState(town);
            string id = "lounge_" + (int)town + "_" + slot + "_" + kind.ToString().ToLower() + "_" + state.offerSeed;
            MissionTemplate template = new MissionTemplate();
            template.id = id;
            template.type = kind;
            template.from = town;
            template.isStory = false;
            template.storyStep = 0;
            template.deposit = 0;
            template.difficulty = 1;
            template.isSpecial = false;
            switch (kind)
            {
                case MissionType.Delivery:
                {
                    TownId dest = PickDeliveryDest(world, town, rng);
                    CommodityId commodity = (CommodityId)rng.Next(0, 8);
                    int qty = rng.Next(3, 9);
                    int reward = MissionManager.ApplyReputationMultiplier(150 + 20 * qty);
                    template.to = dest;
                    template.commodity = commodity;
                    template.qty = qty;
                    template.reward = reward;
                    template.targetPos = WorldData.TownPos(dest);
                    break;
                }
                case MissionType.Bounty:
                {
                    int count = rng.Next(2, 6);
                    int reward = MissionManager.ApplyReputationMultiplier(200 + 150 * count);
                    template.to = town;
                    template.commodity = CommodityId.Scrap;
                    template.qty = count;
                    template.reward = reward;
                    template.targetPos = WorldData.TownPos(town);
                    break;
                }
                default: // Scan
                {
                    int reward = MissionManager.ApplyReputationMultiplier(250);
                    template.to = town;
                    template.commodity = CommodityId.Scrap;
                    template.qty = 1;
                    template.reward = reward;
                    template.targetPos = WorldData.TownPos(town);
                    break;
                }
            }
            template.title = MissionText.BuildTitle(template.type, template.from, template.to,
                template.commodity, template.qty, false, 0);
            template.description = MissionText.BuildDescription(template.type, template.from, template.to,
                template.commodity, template.qty, template.targetPos, false, 0);
            return template;
        }

        private static TownId PickDeliveryDest(WorldId world, TownId town, System.Random rng)
        {
            TownId[] ground = WorldData.GroundTownsFor(world);
            if (ground != null && ground.Length > 0)
            {
                return ground[rng.Next(ground.Length)];
            }
            // Water has no ground towns — deliver between its stations.
            if (world == WorldId.Water)
            {
                return (TownId)(350 + rng.Next(0, 19));
            }
            return town;
        }

        /// <summary>Buy a lounge commodity at the discounted price
        /// (design §3.4 proposal 9). Mirrors EconomyManager.Buy's
        /// checks (qty, cargo capacity, credits) but charges the
        /// discounted price instead of the official one.</summary>
        public static bool BuyLoungeCommodity(CommodityId commodity, TownId town, int qty, int discountedPrice)
        {
            if (qty <= 0 || discountedPrice < 0)
            {
                return false;
            }
            EconomyManager economy = EconomyManager.Instance;
            GameManager gameManager = GameManager.Instance;
            if (economy == null || gameManager == null)
            {
                return false;
            }
            if (economy.CargoUsed + qty > economy.CargoCapacity)
            {
                return false;
            }
            if (!gameManager.SpendCredits(discountedPrice))
            {
                return false;
            }
            economy.AddCargo(commodity, qty);
            return true;
        }

        // ---------- save persistence (design §3.4, §6) ----------

        private static bool saveHooksInstalled;
        private static List<LoungeWingmanSave> hiredWingmen = new List<LoungeWingmanSave>();
        private static List<LoungeHangarSave> hangarStates = new List<LoungeHangarSave>();

        /// <summary>Install the save hooks (once). Called from
        /// LoungeUI the first time a lounge opens. Mirrors the
        /// FactionStanding / JumpGateSystem pattern: OnBuildSaveData
        /// copies the in-memory lounge state into the save, and
        /// OnApplySaveData restores it on load.</summary>
        public static void EnsureSaveHooks()
        {
            if (saveHooksInstalled)
            {
                return;
            }
            saveHooksInstalled = true;
            GameManager.OnBuildSaveData += OnBuildSaveData;
            GameManager.OnApplySaveData += OnApplySaveData;
        }

        private static void OnBuildSaveData(SaveData data)
        {
            if (data == null)
            {
                return;
            }
            data.loungeWingmen = new List<LoungeWingmanSave>(hiredWingmen);
            data.loungeHangars = new List<LoungeHangarSave>(hangarStates);
        }

        private static void OnApplySaveData(SaveData data)
        {
            if (data == null)
            {
                return;
            }
            hiredWingmen = data.loungeWingmen != null
                ? new List<LoungeWingmanSave>(data.loungeWingmen)
                : new List<LoungeWingmanSave>();
            hangarStates = data.loungeHangars != null
                ? new List<LoungeHangarSave>(data.loungeHangars)
                : new List<LoungeHangarSave>();
        }

        /// <summary>Hired wingmen (persisted through save/load per the
        /// GoF2 rule). The countdown + in-flight behaviour is build
        /// #262's wingman system; #261 records the hire.
        ///
        /// Build #262 SUPERSEDED this path: lounge hires now go
        /// through WingmanStore.HireFromLounge as permanent ownership
        /// (no 10-minute timer — the timer is a GoF2 rule, not
        /// adopted), recorded in SaveData.ownedWingmen. This list and
        /// HireWingman below are retained, uncalled, so #261's save
        /// shape (SaveData.loungeWingmen) still deserialises — do NOT
        /// call HireWingman for a new hire.</summary>
        public static List<LoungeWingmanSave> HiredWingmen
        {
            get { return hiredWingmen; }
        }

        /// <summary>Hire a wingman (charges nothing here — the caller
        /// spends the credits first, then records the hire).
        ///
        /// Build #262 SUPERSEDED: no longer called by the lounge UI
        /// (LoungeUI now calls WingmanStore.HireFromLounge). Retained
        /// only so the #261 save shape stays intact; a hire recorded
        /// here would live in a second roster with a 600-second
        /// contract timer, which build #262 does not adopt.</summary>
        public static void HireWingman(string name, LoungeVoiceRace race)
        {
            EnsureSaveHooks();
            LoungeWingmanSave save = new LoungeWingmanSave();
            save.name = name;
            save.voiceRace = (int)race;
            save.remainingSeconds = WingmanHireSeconds;
            hiredWingmen.Add(save);
        }

        /// <summary>The per-hangar lounge state (offer seed + current
        /// special-ship offer). Created on demand with a deterministic
        /// seed so a hangar's offers are stable until the seed is
        /// re-rolled (which the day-based refresh would do — open
        /// decision 22, not implemented).</summary>
        public static LoungeHangarSave GetHangarState(TownId town)
        {
            EnsureSaveHooks();
            int townInt = (int)town;
            for (int i = 0; i < hangarStates.Count; i++)
            {
                if (hangarStates[i].town == townInt)
                {
                    return hangarStates[i];
                }
            }
            LoungeHangarSave state = new LoungeHangarSave();
            state.town = townInt;
            state.offerSeed = townInt * 31 + 7;
            state.specialShipId = (int)SpecialShips[(townInt * 5 + 3) % SpecialShips.Length];
            state.specialShipPrice = 0;
            hangarStates.Add(state);
            return state;
        }
    }

    /// <summary>The 7 GoF2 lounge voice sets (FSB sample prefixes).
    /// Terran is split by gender, as in the banks.</summary>
    public enum LoungeVoiceRace
    {
        Bobolan,
        Grey,
        Multipod,
        Nivelian,
        TerranFemale,
        TerranMale,
        Vossk,
        // Build #491 (Jesse 2026-12-22): Midorian lounge agents
        // with Jesse-supplied profile picture. GoF2 has no
        // Midorian lounge voice/name pool, so voice = Terran male
        // bank and names = Terran pools (Jewel's calls).
        Midorian
        }

    /// <summary>What an agent offers. The offer payload lives on
    /// LoungeAgent (SpecialShipId / WeaponId / EquipmentId /
    /// Commodity+Qty / MissionKind) and LoungeUI executes it
    /// through the garage's own buy/accept paths.</summary>
    public enum LoungeOfferKind
    {
        Wingman,
        SpecialShip,
        Weapon,
        Equipment,
        Commodity,
        Mission
        }

    /// <summary>One lounge agent in one hangar (top-level so both
    /// LoungeAgents and LoungeUI can use it).</summary>
    public class LoungeAgent
    {
        public string Name;
        public LoungeVoiceRace VoiceRace;
        public SpeciesId Species;
        public bool IsFemale;
        public bool IsNamed;
        public string PortraitResource;
        public string DetailPortraitResource;
        public string RaceLabel;
        public string OfferLine;
        public LoungeOfferKind OfferKind;
        public string OfferLabel;
        public string OfferDetail;
        public int OfferPrice;
        public VehicleId SpecialShipId;
        public string WeaponId;
        public string EquipmentId;
        public CommodityId Commodity;
        public int CommodityQty;
        public MissionType MissionKind;
    }
}
