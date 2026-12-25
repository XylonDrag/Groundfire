using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Post-Vex story campaign (v548, Jesse 2026-12-25): 25 missions
    /// for EACH of the nine sections of the long story, in
    /// long-story order, starting immediately after story step 7
    /// (Vex's Last Flight). Steps 8-232 = 225 missions. Data-driven: every mission is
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
        public const int Sections = 9;
        public const int MissionsPerSection = 25;
        public const int CampaignMissions = Sections * MissionsPerSection; // 225
        public const int LastStep = FirstStep + CampaignMissions - 1;      // 232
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
        public static int SectionOfStep(int step) { return IndexOfStep(step) / MissionsPerSection; }
        public static int SlotOfStep(int step) { return IndexOfStep(step) % MissionsPerSection; }

        // The nine long-story sections, in reading order (the bio /
        // intro / closing headings of StoryMenuUI are not sections).
        public static readonly string[] SectionNames = new string[]
        {
            "Galaxy on Fire 1 - The First War",
            "Galaxy on Fire 2 - Thirty-Five Years Later",
            "Five Years Later",
            "Meanwhile in the Shroud - Alliances",
            "Meanwhile in Neox - Manticore",
            "The Dune System - A Recent Discovery",
            "The New Adventure",
            "The Dragon Apocalypse",
            "The Black Hole Invasion",
        };

        private static readonly string[] SectionContacts = new string[]
        {
            "Admiral Smith", "Gunant Breh", "Carla",
            "Carla", "Hayley Snocom", "Carla",
            "Mara", "Carla", "Mara",
        };

        private static readonly string[] SectionThemes = new string[]
        {
            "retracing the first war, Christine Hammond and Borsikov's conspiracy",
            "the thirty-five-year jump, the Void war, Valkyrie and the Ginoya supernova",
            "five years married to Carla and the Dustlands call",
            "the alliance race for the Shroud Nebula",
            "the Neox hunt, the Indigo Brink and the Shattering",
            "first contact with the Dune system, Arrakis and its Houses",
            "the new adventure across the whole living galaxy",
            "the Void Dragon and the dragon apocalypse",
            "the Black Hole Invasion and the unknown alien race",
        };

        // Mid-section boss (slot 7) and section finale boss (slot 25).
        private static readonly string[] MidBossNames = new string[]
        {
            "Echo of Vlad Borsikov", "the Void Warden",
            "Vex's Shadow", "the Shroud Claimant",
            "the Indigo Brink Captain", "the Sandworm Tyrant",
            "the Rustjackal Warlord", "the Dragon's Herald",
            "the Black Hole Herald",
        };

        private static readonly string[] FinaleBossNames = new string[]
        {
            "Borsikov's Last Conspiracy", "the Void Mothership Echo",
            "Vex, Returned", "the Shroud Dominion Fleet",
            "the Shattering's Heir", "the Dune Distortion Guardian",
            "the Pirate Armada", "the Void Dragon",
            "the City Destroyer Prime",
        };

        public static string ContactForStep(int step)
        {
            return SectionContacts[SectionOfStep(step)];
        }

        public static string BossNameForStep(int step)
        {
            int section = SectionOfStep(step);
            return SlotOfStep(step) == MissionsPerSection - 1
                ? FinaleBossNames[section] : MidBossNames[section];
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
            return SlotTypes[SlotOfStep(step)];
        }

        /// <summary>Race environment for a race slot: 0 space, 1 sky,
        /// 2 land, 3 ocean. -1 for non-race slots.</summary>
        public static int RaceEnvironmentForStep(int step)
        {
            switch (SlotOfStep(step))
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
            return 3 + (SectionOfStep(step) % 4)
                + (SlotOfStep(step) == 18 ? 2 : 0);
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
            int slot = SlotOfStep(step);
            int reward;
            switch (TypeForStep(step))
            {
                case MissionType.Boss:
                    reward = 75000 + section * 50000;
                    if (slot == MissionsPerSection - 1)
                    {
                        reward *= 2;
                    }
                    break;
                case MissionType.Race:
                    // Substantial, as asked: a race win pays like a
                    // capital-ship down payment, scaling by section.
                    reward = 60000 + section * 40000;
                    break;
                case MissionType.TestFlight:
                    reward = 30000 + section * 15000;
                    break;
                case MissionType.PirateBattle:
                    reward = 12000 + section * 6000
                        + BattleCountForStep(step) * 2000;
                    break;
                default:
                    reward = 5000 + section * 7500 + slot * 250;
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
            return SectionNames[section] + " " + (slot + 1) + "/"
                + MissionsPerSection + ": " + label + " - "
                + GalaxyTravel.DisplayName(DestinationWorld(step));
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
                + ObjectiveText(step);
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
                + mission.target;
        }
    }
}
