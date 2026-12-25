using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Post-Vex story campaign (v548, Jesse 2026-12-25): 25 missions
    /// for each campaign section of the long story, in
    /// long-story order, starting immediately after story step 7
    /// (Vex's Last Flight). v551 (Jesse): another 125 missions in
    /// The New Adventure section (150 there, five extra 25-mission
    /// cycles of the same type pattern). v552 (Jesse): the First
    /// War, Shroud Alliances and Neox Manticore mission sections
    /// are removed (the story menu text stays). Six sections
    /// remain. Steps 8-282 = 275 missions. Data-driven: every mission is
    /// generated deterministically from (section, slot), so titles,
    /// descriptions, destinations and rewards rebuild identically
    /// after a save/load with no save-shape change (StoryStep and
    /// MissionSaveData already carry everything needed).
    ///
    /// Coverage: each mission has three legs assigned round-robin
    /// over the full 468-world list
    /// (466 planet worlds + Void Boss + The Black Hole) - leg worlds are
    /// (index*3), (index*3+1) and the destination (index*3+2),
    /// modulo 468 - so every known world is a required leg
    /// destination at least once across the campaign (the first
    /// 156 missions already cover all 468; the rest wrap). The
    /// Void Boss / Black Hole areas are travel legs only, never
    /// an objective destination (no planet there).
    /// The player must actually arrive in each leg world, in order,
    /// then complete the objective in the destination world.
    /// </summary>
    public static class StoryCampaign
    {
        public const int FirstStep = 8;
        public const int Sections = 6;
        // Base 25-mission type pattern every section carries.
        public const int MissionsPerSection = 25;
        // The New Adventure (section index 3) carries another 125
        // missions on top of its base 25 (Jesse): 150 in total, as
        // six cycles of the 25-slot pattern.
        public const int NewAdventureSection = 3;
        public const int NewAdventureMissions = 150;
        public const int CampaignMissions = 275; // 5 x 25 + 150
        public const int LastStep = FirstStep + CampaignMissions - 1;      // 282
        public const int WorldCount = 468;

        public static bool IsCampaignStep(int step)
        {
            return step >= FirstStep && step <= LastStep;
        }

        public static bool IsCampaignMission(MissionInstance mission)
        {
            return mission != null && mission.isStory
                && IsCampaignStep(mission.storyStep);
        }

        public static int IndexOfStep(int step) { return step - FirstStep; }

        public static int MissionsInSection(int section)
        {
            return section == NewAdventureSection
                ? NewAdventureMissions : MissionsPerSection;
        }

        public static int SectionOfStep(int step)
        {
            int index = IndexOfStep(step);
            for (int section = 0; section < Sections; section++)
            {
                int size = MissionsInSection(section);
                if (index < size)
                {
                    return section;
                }
                index -= size;
            }
            return Sections - 1;
        }

        /// <summary>Slot inside its section (0-24 normally,
        /// 0-149 in The New Adventure).</summary>
        public static int SlotOfStep(int step)
        {
            int index = IndexOfStep(step);
            for (int section = 0; section < Sections; section++)
            {
                int size = MissionsInSection(section);
                if (index < size)
                {
                    return index;
                }
                index -= size;
            }
            return index;
        }

        /// <summary>Slot inside the repeating 25-mission type
        /// pattern (The New Adventure runs it six times).</summary>
        public static int PatternSlotOfStep(int step)
        {
            return SlotOfStep(step) % MissionsPerSection;
        }

        /// <summary>Which 25-mission cycle of its section a step
        /// is in (0 everywhere except The New Adventure, 0-5).</summary>
        public static int CycleOfStep(int step)
        {
            return SlotOfStep(step) / MissionsPerSection;
        }

        public static bool IsSectionFinale(int step)
        {
            return SlotOfStep(step)
                == MissionsInSection(SectionOfStep(step)) - 1;
        }

        // The six campaign sections, in reading order (the bio /
        // intro / closing headings of StoryMenuUI are not sections;
        // the First War / Shroud / Neox story-menu sections have
        // no missions, per Jesse v552).
        public static readonly string[] SectionNames = new string[]
        {
            "Galaxy on Fire 2 - Thirty-Five Years Later",
            "Five Years Later",
            "The Dune System - A Recent Discovery",
            "The New Adventure",
            "The Dragon Apocalypse",
            "The Black Hole Invasion",
        };

        private static readonly string[] SectionContacts = new string[]
        {
            "Gunant Breh", "Carla", "Carla",
            "Mara", "Carla", "Mara",
        };

        private static readonly string[] SectionThemes = new string[]
        {
            "the thirty-five-year jump, the Void war, Valkyrie and the Ginoya supernova",
            "five years married to Carla and the Dustlands call",
            "first contact with the Dune system, Arrakis and its Houses",
            "the new adventure across the whole living galaxy",
            "the Void Dragon and the dragon apocalypse",
            "the Black Hole Invasion and the unknown alien race",
        };

        // Mid-section boss (slot 7) and section finale boss (slot 25).
        private static readonly string[] MidBossNames = new string[]
        {
            "the Void Warden", "Vex's Shadow",
            "the Sandworm Tyrant",
            "the Rustjackal Warlord", "the Dragon's Herald",
            "the Black Hole Herald",
        };

        private static readonly string[] FinaleBossNames = new string[]
        {
            "the Void Mothership Echo", "Vex, Returned",
            "the Dune Distortion Guardian",
            "the Pirate Armada", "the Void Dragon",
            "the City Destroyer Prime",
        };

        public static string ContactForStep(int step)
        {
            return SectionContacts[SectionOfStep(step)];
        }

        // The New Adventure's five extra cycles get their own
        // mid / cycle-finale bosses (cycle 1-5, in order), so the
        // section's twelve boss battles are all distinct. The
        // last one is the section finale proper.
        private static readonly string[] NewAdventureMidBossNames =
            new string[]
        {
            "the Rustjackal Commodore", "the Dustlands Reaver",
            "the Convoy Breaker", "the Starlane Tyrant",
            "the Rustjackal Admiral",
        };

        private static readonly string[] NewAdventureFinaleBossNames =
            new string[]
        {
            "the Pirate Armada's Vanguard",
            "the Armada of the Outer Reach",
            "the Pirate Armada's Dreadnought",
            "the Armada of a Thousand Flags",
            "the Pirate Armada Reborn",
        };

        public static string BossNameForStep(int step)
        {
            int section = SectionOfStep(step);
            int cycle = CycleOfStep(step);
            bool finale = PatternSlotOfStep(step)
                == MissionsPerSection - 1;
            if (section == NewAdventureSection && cycle > 0)
            {
                return finale
                    ? NewAdventureFinaleBossNames[cycle - 1]
                    : NewAdventureMidBossNames[cycle - 1];
            }
            return finale
                ? FinaleBossNames[section] : MidBossNames[section];
        }


        // ---------- all-new cast (Jesse) ----------
        // Every one of the 275 campaign missions gets its own
        // all-new named character (25 first names x 11 surnames,
        // indexed by campaign position, so no name repeats), with
        // a role that fits the mission type and a unique vehicle
        // drawn from the existing vehicle catalog wherever the
        // storyline puts them in one: ocean-race rivals captain
        // submarines, space/sky racers, test-flight instructors,
        // patrol/blockade/space-waste leads fly ships, land
        // racers, escort captains, pirate captains and boss
        // commanders drive ground vehicles, and the remaining
        // clients/passengers/foremen drive die-cast cars. The
        // four vehicle pools are disjoint and each pool is at
        // least as large as the number of missions drawing on
        // it, so no two characters share a vehicle. Capitals,
        // the Void Dragon boss ship and the City Destroyer are
        // never assigned (space-only / boss-area rules).
        private static readonly string[] CastFirstNames = new string[]
        {
            "Aria", "Bram", "Cora", "Dario", "Elin",
            "Fenwick", "Gaia", "Hollis", "Ines", "Jasper",
            "Kira", "Lorne", "Mira", "Nils", "Odette",
            "Perrin", "Quilla", "Ronan", "Sable", "Tomas",
            "Uma", "Vera", "Wendell", "Xenia", "Yorick",
        };

        private static readonly string[] CastSurnames = new string[]
        {
            "Ashgrove", "Blackmere", "Copperfield", "Dunmore",
            "Emberly", "Fairwind", "Grimshaw", "Halloway",
            "Ironwood", "Kestrel", "Larkspur",
        };

        public static string CharacterNameForStep(int step)
        {
            int index = IndexOfStep(step);
            return CastFirstNames[index % CastFirstNames.Length]
                + " " + CastSurnames[
                    (index / CastFirstNames.Length)
                        % CastSurnames.Length];
        }

        public static string CharacterRoleForStep(int step)
        {
            switch (TypeForStep(step))
            {
                case MissionType.Courier:
                    return "the courier client who sealed the cargo";
                case MissionType.PirateBattle:
                    return "the pirate captain leading the raiders";
                case MissionType.Rescue:
                    return "the survivor leading the stranded crew";
                case MissionType.Race:
                    return "your race rival";
                case MissionType.Scan:
                    return "the scan operator who marked the site";
                case MissionType.Escort:
                    return "the escort captain you are guarding";
                case MissionType.Boss:
                    return "the commander of " + BossNameForStep(step);
                case MissionType.Salvage:
                    return "the salvage broker who bought the caches";
                case MissionType.PassengerTransport:
                    return "your lead passenger";
                case MissionType.TestFlight:
                    return "the test-flight instructor grading the route";
                case MissionType.Patrol:
                    return "the patrol lead who set the route";
                case MissionType.BlockadeRun:
                    return "the blockade runner waiting on the far side";
                case MissionType.AsteroidMining:
                    return "the mining foreman who staked the deposits";
                case MissionType.SpaceWaste:
                    return "the waste hauler who lost the pods";
                case MissionType.CommodityRequest:
                    return "the buyer waiting for the commodities";
                case MissionType.MissingFolder:
                    return "the archivist who lost the folder";
                default:
                    return "your contact for this mission";
            }
        }

        // 0 = submarine pool, 1 = ship/flying pool,
        // 2 = ground pool, 3 = die-cast pool.
        private static int CharacterVehicleCategoryForStep(int step)
        {
            MissionType type = TypeForStep(step);
            if (type == MissionType.Race)
            {
                int environment = RaceEnvironmentForStep(step);
                if (environment == 3) return 0;
                if (environment == 2) return 2;
                return 1;
            }
            switch (type)
            {
                case MissionType.TestFlight:
                case MissionType.Patrol:
                case MissionType.BlockadeRun:
                case MissionType.SpaceWaste:
                    return 1;
                case MissionType.Escort:
                case MissionType.PirateBattle:
                case MissionType.Boss:
                    return 2;
                default:
                    return 3;
            }
        }

        private static void AddVehicleRange(List<int> pool,
            int first, int last)
        {
            for (int id = first; id <= last; id++)
            {
                pool.Add(id);
            }
        }

        private static List<int> CharacterVehiclePool(int category)
        {
            List<int> pool = new List<int>();
            switch (category)
            {
                case 0: // submarines
                    AddVehicleRange(pool, 334, 353);
                    break;
                case 1: // ships and flying vehicles
                    AddVehicleRange(pool, 22, 80);
                    AddVehicleRange(pool, 246, 260);
                    pool.Add(367);
                    pool.Add(388);
                    pool.Add(389);
                    break;
                case 2: // ground vehicles
                    AddVehicleRange(pool, 0, 19);
                    AddVehicleRange(pool, 261, 300);
                    pool.Add(354);
                    AddVehicleRange(pool, 357, 366);
                    pool.Add(370);
                    pool.Add(371);
                    AddVehicleRange(pool, 374, 386);
                    pool.Add(390);
                    pool.Add(391);
                    break;
                default: // die-cast cars
                    AddVehicleRange(pool, 399, 648);
                    break;
            }
            return pool;
        }

        /// <summary>The character's unique vehicle: their rank
        /// among missions drawing on the same pool picks the
        /// vehicle, so every character's vehicle is different.</summary>
        public static VehicleId CharacterVehicleForStep(int step)
        {
            int category = CharacterVehicleCategoryForStep(step);
            int index = IndexOfStep(step);
            int rank = 0;
            for (int i = 0; i < index; i++)
            {
                if (CharacterVehicleCategoryForStep(FirstStep + i)
                    == category)
                {
                    rank++;
                }
            }
            List<int> pool = CharacterVehiclePool(category);
            return (VehicleId)pool[rank % pool.Count];
        }

        public static string CharacterVehicleNameForStep(int step)
        {
            VehicleData data =
                VehicleData.Get(CharacterVehicleForStep(step));
            return data != null ? data.DisplayName
                : CharacterVehicleForStep(step).ToString();
        }

        public static string CharacterLineForStep(int step)
        {
            string verb;
            switch (CharacterVehicleCategoryForStep(step))
            {
                case 0: verb = "captaining"; break;
                case 1: verb = "flying"; break;
                default: verb = "driving"; break;
            }
            return CharacterNameForStep(step) + ", "
                + CharacterRoleForStep(step) + ", " + verb
                + " the " + CharacterVehicleNameForStep(step) + ".";
        }

        // 25 slots per section: every section carries every type,
        // and all four race environments (space / sky / land / ocean).
        private static readonly MissionType[] SlotTypes = new MissionType[]
        {
            MissionType.Courier,           // 1
            MissionType.PirateBattle,  // 2
            MissionType.Rescue,            // 3
            MissionType.Race,              // 4  space
            MissionType.Scan,              // 5
            MissionType.Escort,            // 6
            MissionType.Boss,              // 7  mid boss
            MissionType.Salvage,           // 8
            MissionType.PassengerTransport,// 9
            MissionType.TestFlight,        // 10
            MissionType.Race,              // 11 sky
            MissionType.Patrol,            // 12
            MissionType.BlockadeRun,       // 13
            MissionType.AsteroidMining,    // 14
            MissionType.SpaceWaste,        // 15
            MissionType.CommodityRequest,  // 16
            MissionType.MissingFolder,     // 17
            MissionType.Race,              // 18 land
            MissionType.PirateBattle,  // 19
            MissionType.Rescue,            // 20
            MissionType.Courier,           // 21
            MissionType.Race,              // 22 ocean
            MissionType.TestFlight,        // 23
            MissionType.Escort,            // 24
            MissionType.Boss,              // 25 section finale boss
        };

        public static MissionType TypeForStep(int step)
        {
            return SlotTypes[PatternSlotOfStep(step)];
        }

        /// <summary>Race environment for a race slot: 0 space, 1 sky,
        /// 2 land, 3 ocean. -1 for non-race slots.</summary>
        public static int RaceEnvironmentForStep(int step)
        {
            switch (PatternSlotOfStep(step))
            {
                case 3: return 0;
                case 10: return 1;
                case 17: return 2;
                case 21: return 3;
                default: return -1;
            }
        }

        public static string RaceEnvironmentName(int environment)
        {
            switch (environment)
            {
                case 0: return "Space";
                case 1: return "Sky";
                case 2: return "Land";
                case 3: return "Ocean";
                default: return string.Empty;
            }
        }

        public static WorldId LegWorld(int step, int leg)
        {
            int index = IndexOfStep(step);
            int world = (index * 3 + leg) % WorldCount;
            // Void Boss (466) and The Black Hole (467) have no
            // planet, so they are travel legs only - an objective
            // destination there wraps to a planet world.
            if (leg == 2 && world >= 466)
            {
                world -= 466;
            }
            return (WorldId)world;
        }

        public static WorldId DestinationWorld(int step)
        {
            return LegWorld(step, 2);
        }

        public static TownId DestinationTown(int step)
        {
            return (TownId)MissionManager.BaseTownFor(DestinationWorld(step));
        }

        public static int BattleCountForStep(int step)
        {
            // Extra New Adventure cycles field a few more raiders.
            int cycle = CycleOfStep(step);
            return 3 + (SectionOfStep(step) % 4)
                + (PatternSlotOfStep(step) == 18 ? 2 : 0)
                + (cycle > 3 ? 3 : cycle);
        }

        /// <summary>Objective stages after the two travel legs.</summary>
        public static int ObjectiveStagesForStep(int step)
        {
            switch (TypeForStep(step))
            {
                case MissionType.PirateBattle:
                    return BattleCountForStep(step);
                case MissionType.Rescue:
                case MissionType.PassengerTransport:
                case MissionType.MissingFolder:
                    return 2;
                case MissionType.Salvage:
                case MissionType.Patrol:
                case MissionType.BlockadeRun:
                case MissionType.AsteroidMining:
                case MissionType.SpaceWaste:
                    return 3;
                case MissionType.TestFlight:
                    return 4;
                default:
                    return 1;
            }
        }

        public static int TargetForStep(int step)
        {
            return 2 + ObjectiveStagesForStep(step);
        }

        public static int RewardForStep(int step)
        {
            int section = SectionOfStep(step);
            int slot = PatternSlotOfStep(step);
            int cycle = CycleOfStep(step);
            int reward;
            switch (TypeForStep(step))
            {
                case MissionType.Boss:
                    reward = 75000 + section * 50000
                        + cycle * 25000;
                    if (slot == MissionsPerSection - 1)
                    {
                        reward *= 2;
                    }
                    break;
                case MissionType.Race:
                    // Substantial, as asked: a race win pays like a
                    // capital-ship down payment, scaling by section.
                    reward = 60000 + section * 40000
                        + cycle * 10000;
                    break;
                case MissionType.TestFlight:
                    reward = 30000 + section * 15000
                        + cycle * 5000;
                    break;
                case MissionType.PirateBattle:
                    reward = 12000 + section * 6000
                        + cycle * 3000
                        + BattleCountForStep(step) * 2000;
                    break;
                default:
                    reward = 5000 + section * 7500 + slot * 250
                        + cycle * 2500;
                    break;
            }
            return MissionManager.ApplyReputationMultiplier(reward);
        }

        public static string TypeLabel(MissionType type)
        {
            switch (type)
            {
                case MissionType.Courier: return "Courier";
                case MissionType.PirateBattle: return "Pirate Battle";
                case MissionType.Rescue: return "Rescue";
                case MissionType.Race: return "Race";
                case MissionType.Scan: return "Scan";
                case MissionType.Escort: return "Escort";
                case MissionType.Boss: return "Boss Battle";
                case MissionType.Salvage: return "Salvage";
                case MissionType.PassengerTransport: return "Passenger Transport";
                case MissionType.TestFlight: return "Ship Test Flight";
                case MissionType.Patrol: return "Patrol";
                case MissionType.BlockadeRun: return "Blockade Run";
                case MissionType.AsteroidMining: return "Asteroid Mining";
                case MissionType.SpaceWaste: return "Space Waste";
                case MissionType.CommodityRequest: return "Commodity Request";
                case MissionType.MissingFolder: return "Missing Folder";
                default: return type.ToString();
            }
        }

        public static string TitleForStep(int step)
        {
            int section = SectionOfStep(step);
            int slot = SlotOfStep(step);
            string label = TypeLabel(TypeForStep(step));
            if (TypeForStep(step) == MissionType.Race)
            {
                label = RaceEnvironmentName(RaceEnvironmentForStep(step))
                    + " Race";
            }
            if (TypeForStep(step) == MissionType.Boss)
            {
                label = "Boss Battle: " + BossNameForStep(step);
            }
            MissionType type = TypeForStep(step);
            string withWhom = (type == MissionType.Race
                    || type == MissionType.Boss
                    || type == MissionType.PirateBattle)
                ? " against " : " with ";
            return SectionNames[section] + " " + (slot + 1) + "/"
                + MissionsInSection(section) + ": " + label + " - "
                + GalaxyTravel.DisplayName(DestinationWorld(step))
                + withWhom + CharacterNameForStep(step);
        }

        private static string ObjectiveText(int step)
        {
            string dest = GalaxyTravel.DisplayName(DestinationWorld(step));
            switch (TypeForStep(step))
            {
                case MissionType.Courier:
                    return "Carry the sealed story cargo to the marked "
                        + "hangar on " + dest + " and hold position to unload.";
                case MissionType.PirateBattle:
                    return "Destroy " + BattleCountForStep(step)
                        + " pirate raiders at the marked point on "
                        + dest + ".";
                case MissionType.Rescue:
                    return "Reach the distress point on " + dest
                        + ", hold position to take the survivors aboard, "
                        + "then bring them to the marked hangar.";
                case MissionType.Race:
                    return "Race the rival vehicle in the "
                        + RaceEnvironmentName(RaceEnvironmentForStep(step)).ToLower()
                        + " on " + dest + ": reach the start checkpoint, "
                        + "then beat your rival to the finish checkpoint. "
                        + "Arriving second loses the race - return to the "
                        + "start and race again.";
                case MissionType.Scan:
                    return "Hold position at the marked point on " + dest
                        + " until the scan completes.";
                case MissionType.Escort:
                    return "Escort the marked vehicle on " + dest
                        + " to its hangar. Stay within 350 m or it will "
                        + "stop and wait for you.";
                case MissionType.Boss:
                    return "Destroy " + BossNameForStep(step)
                        + " and break its wingmen at the marked point on "
                        + dest + ". The boss itself must fall.";
                case MissionType.Salvage:
                    return "Recover the three marked salvage caches on "
                        + dest + ", holding position at each.";
                case MissionType.PassengerTransport:
                    return "Pick up your passengers at the marked point on "
                        + dest + ", then carry them to the marked hangar.";
                case MissionType.TestFlight:
                    return "Fly the four-checkpoint test route in the sky "
                        + "over " + dest + " inside the par time. Running "
                        + "out of time resets the route.";
                case MissionType.Patrol:
                    return "Fly the three-checkpoint patrol route over "
                        + dest + ".";
                case MissionType.BlockadeRun:
                    return "Run the blockade over " + dest
                        + ": clear all three marked checkpoints in order.";
                case MissionType.AsteroidMining:
                    return "Mine the three marked deposits on " + dest
                        + ", holding position at each while the drill works.";
                case MissionType.SpaceWaste:
                    return "Tractor in the three marked space-waste pods "
                        + "in " + dest + " space, holding position at each.";
                case MissionType.CommodityRequest:
                    return "Deliver the requested commodities to the marked "
                        + "hangar on " + dest + " and hold position to unload.";
                case MissionType.MissingFolder:
                    return "Search the marked point on " + dest
                        + " for the missing folder, then return it to the "
                        + "marked hangar.";
                default:
                    return "Complete the objective on " + dest + ".";
            }
        }

        public static string DescriptionForStep(int step)
        {
            int section = SectionOfStep(step);
            return SectionContacts[section] + " sends you out "
                + SectionThemes[section] + ". Travel in order to "
                + GalaxyTravel.DisplayName(LegWorld(step, 0)) + ", then "
                + GalaxyTravel.DisplayName(LegWorld(step, 1))
                + ", then on to "
                + GalaxyTravel.DisplayName(DestinationWorld(step))
                + " - use the Galaxy Map or your Khador Drive, and DEST "
                + "once you are in the right world. "
                + ObjectiveText(step) + " Cast: "
                + CharacterLineForStep(step);
        }

        public static MissionTemplate BuildTemplate(int step)
        {
            StoryCampaignDirector.Ensure();
            TownId destTown = DestinationTown(step);
            MissionTemplate template = new MissionTemplate(
                "story_" + step, TypeForStep(step), destTown, destTown,
                CommodityId.Rations, ObjectiveStagesForStep(step),
                RewardForStep(step),
                StoryCampaignDirector.ObjectivePoint(step, 0), true, step);
            template.title = TitleForStep(step);
            template.description = DescriptionForStep(step);
            return template;
        }

        /// <summary>Tracker line naming the current leg / objective.</summary>
        public static string ProgressText(MissionInstance mission)
        {
            if (!IsCampaignMission(mission))
            {
                return mission != null ? mission.title : string.Empty;
            }
            int step = mission.storyStep;
            if (mission.progress < 2)
            {
                return mission.title + " - travel to "
                    + GalaxyTravel.DisplayName(LegWorld(step, mission.progress))
                    + " (MAP / Khador Drive)  " + mission.progress
                    + "/" + mission.target;
            }
            return mission.title + "  " + mission.progress + "/"
                + mission.target + " | "
                + CharacterNameForStep(step) + " ("
                + CharacterVehicleNameForStep(step) + ")";
        }
    }
}
