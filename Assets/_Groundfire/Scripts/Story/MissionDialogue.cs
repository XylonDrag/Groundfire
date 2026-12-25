using System;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Voiced back-and-forth mission dialogue (Jesse 2026-12-25):
    /// every mission in the game opens with a conversation between
    /// the mission's character and Keith T. Maxwell, and closes with
    /// an exchange when it completes, fails or is abandoned. Each
    /// speaker's profile picture shows while they speak and each
    /// line is read aloud in that character's own voice (see
    /// DialogueUI: recorded clip where one exists, otherwise the
    /// device speech voice pitched and paced per character).
    /// Campaign missions use their named cast character and unique
    /// vehicle; board missions get a deterministic named contact
    /// derived from the mission itself, so the same contact opens
    /// and closes the same mission.
    /// </summary>
    public static class MissionDialogue
    {
        public const string HeroName = "KEITH";
        public const string HeroFirstName = "Keith";

        private static DialogueUI.Line Line(string speaker, string text)
        {
            return new DialogueUI.Line(speaker, text);
        }

        private static void Show(DialogueUI.Line[] lines, Action onDone)
        {
            if (DialogueUI.Instance != null)
            {
                DialogueUI.Instance.ShowConversation(lines, onDone);
            }
            else if (onDone != null)
            {
                onDone();
            }
        }

        private static bool IsHostile(MissionType type)
        {
            return type == MissionType.PirateBattle
                || type == MissionType.Boss
                || type == MissionType.DestroyPirates
                || type == MissionType.Bounty;
        }

        private static string FirstName(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            int space = name.IndexOf(' ');
            return space > 0 ? name.Substring(0, space) : name;
        }

        // ---------- campaign missions ----------

        public static void CampaignOpening(int step)
        {
            if (!StoryCampaign.IsCampaignStep(step)) return;
            string name = StoryCampaign.CharacterNameForStep(step);
            string first = FirstName(name);
            MissionType type = StoryCampaign.TypeForStep(step);
            string dest = GalaxyTravel.DisplayName(
                StoryCampaign.DestinationWorld(step));
            string intro = "I'm " + name + ", "
                + StoryCampaign.CharacterRoleForStep(step)
                + ". You'll know my "
                + StoryCampaign.CharacterVehicleNameForStep(step)
                + " when you see it. "
                + CampaignTaskLine(step, dest);
            string heroReply;
            string closing;
            if (type == MissionType.Race)
            {
                heroReply = "You're on, " + first
                    + ". First to the finish checkpoint wins — "
                    + "no excuses, and no holding back.";
                closing = "Ha! That's the spirit, " + HeroFirstName
                    + ". See you at the start line on " + dest + ".";
            }
            else if (IsHostile(type))
            {
                heroReply = "Then you'd better be ready, " + first
                    + ". I'm coming through " + dest
                    + ", and I'm not turning back.";
                closing = "We'll see about that, " + HeroFirstName
                    + ". Don't keep me waiting.";
            }
            else
            {
                heroReply = "Copy that, " + first
                    + ". I'm on my way — keep your channel open "
                    + "and I'll keep you posted.";
                closing = "Thank you, " + HeroFirstName
                    + ". Travel safe. The route is marked for you, "
                    + "and I'll be listening.";
            }
            Show(new DialogueUI.Line[]
            {
                Line(name, intro),
                Line(HeroName, heroReply),
                Line(name, closing),
            }, null);
        }

        private static string CampaignTaskLine(int step, string dest)
        {
            switch (StoryCampaign.TypeForStep(step))
            {
                case MissionType.Courier:
                    return "The sealed cargo has to reach the marked "
                        + "hangar on " + dest + ". You're the only "
                        + "courier I trust with it.";
                case MissionType.PirateBattle:
                    return "My raiders hold the marked point on "
                        + dest + ". Come and try to take it back.";
                case MissionType.Rescue:
                    return "We're stranded at the distress point on "
                        + dest + ". Please — get us to the hangar.";
                case MissionType.Race:
                    return "I race the "
                        + StoryCampaign.RaceEnvironmentName(
                            StoryCampaign.RaceEnvironmentForStep(step))
                            .ToLowerInvariant()
                        + " course on " + dest
                        + ", and nobody has beaten me yet.";
                case MissionType.Scan:
                    return "I marked the scan site on " + dest
                        + ". Hold position there until the scan "
                        + "completes.";
                case MissionType.Escort:
                    return "Escort me to my hangar on " + dest
                        + ". Stay within three hundred and fifty "
                        + "metres or I'll stop and wait.";
                case MissionType.Boss:
                    return "I command "
                        + StoryCampaign.BossNameForStep(step)
                        + ", waiting for you at the marked point on "
                        + dest + ".";
                case MissionType.Salvage:
                    return "Three salvage caches are marked on "
                        + dest + ". Recover every one of them.";
                case MissionType.PassengerTransport:
                    return "We're waiting at the pickup point on "
                        + dest + ". Carry us to the marked hangar.";
                case MissionType.TestFlight:
                    return "Four checkpoints in the sky over " + dest
                        + ", inside the par time. Show me what that "
                        + "ship can do.";
                case MissionType.Patrol:
                    return "Fly my three-checkpoint patrol route "
                        + "over " + dest + " and report anything "
                        + "you find.";
                case MissionType.BlockadeRun:
                    return "The blockade over " + dest
                        + " has three checkpoints. Clear them all, "
                        + "in order.";
                case MissionType.AsteroidMining:
                    return "I staked three deposits on " + dest
                        + ". Mine them while the drill works.";
                case MissionType.SpaceWaste:
                    return "I lost three waste pods in " + dest
                        + " space. Tractor every one of them in.";
                case MissionType.CommodityRequest:
                    return "Deliver the commodities I ordered to "
                        + "the marked hangar on " + dest + ".";
                case MissionType.MissingFolder:
                    return "I lost a folder at the marked point on "
                        + dest + ". Find it and bring it back to "
                        + "the hangar.";
                default:
                    return "The objective is marked on " + dest + ".";
            }
        }

        public static void CampaignComplete(int step, Action onDone)
        {
            if (!StoryCampaign.IsCampaignStep(step))
            {
                if (onDone != null) onDone();
                return;
            }
            string name = StoryCampaign.CharacterNameForStep(step);
            string first = FirstName(name);
            MissionType type = StoryCampaign.TypeForStep(step);
            string charLine;
            string heroLine;
            if (type == MissionType.Race)
            {
                charLine = "You beat me fair and square, "
                    + HeroFirstName + ". The course on "
                    + GalaxyTravel.DisplayName(
                        StoryCampaign.DestinationWorld(step))
                    + " is yours — this time.";
                heroLine = "Good race, " + first
                    + ". Any time you want a rematch, you know "
                    + "where to find me.";
            }
            else if (IsHostile(type))
            {
                charLine = "You win this one, " + HeroFirstName
                    + "... my " 
                    + StoryCampaign.CharacterVehicleNameForStep(step)
                    + " is finished. The galaxy will remember "
                    + "this day.";
                heroLine = "It's over, " + first
                    + ". Stand down, and nobody else has to "
                    + "get hurt.";
            }
            else
            {
                charLine = "You did it, " + HeroFirstName
                    + "! The mission is complete, and everyone "
                    + "here owes you. Thank you.";
                heroLine = "Any time, " + first
                    + ". That's what I'm out here for. "
                    + "Take care of yourself.";
            }
            Show(new DialogueUI.Line[]
            {
                Line(name, charLine),
                Line(HeroName, heroLine),
            }, onDone);
        }

        // ---------- board missions ----------

        private static readonly string[] BoardFirstNames = new string[]
        {
            "Aria", "Bram", "Cora", "Dario", "Elin", "Fenwick",
            "Gaia", "Hollis", "Ines", "Jasper", "Kira", "Lorne",
            "Mira", "Nils", "Odette", "Perrin", "Quilla", "Ronan",
            "Sable", "Tomas", "Uma", "Vera", "Wendell", "Xenia",
            "Yorick",
        };

        private static readonly string[] BoardSurnames = new string[]
        {
            "Calloway", "Driftwood", "Eastmere", "Falconer",
            "Goldleaf", "Harbour", "Inkwell", "Juniper",
            "Kestrel", "Longshore", "Marlowe", "Nightingale",
            "Osprey", "Pemberton", "Quarry", "Ravensworth",
            "Stonebridge", "Thistledown", "Undertow", "Vale",
            "Winterbourne", "Yardley", "Zephyr",
        };

        private static int HashOf(string text)
        {
            unchecked
            {
                int hash = 17;
                string value = text ?? string.Empty;
                for (int i = 0; i < value.Length; i++)
                {
                    hash = hash * 31 + value[i];
                }
                return hash & 0x7fffffff;
            }
        }

        public static string BoardContactName(MissionInstance mission)
        {
            if (mission == null) return "Mission Contact";
            int hash = HashOf(mission.id + "|" + mission.title
                + "|" + (int)mission.type + "|" + (int)mission.from);
            return BoardFirstNames[hash % BoardFirstNames.Length]
                + " " + BoardSurnames[
                    (hash / BoardFirstNames.Length)
                        % BoardSurnames.Length];
        }

        private static string BoardContactRole(MissionType type)
        {
            switch (type)
            {
                case MissionType.Delivery:
                case MissionType.Courier:
                    return "the client who posted this delivery";
                case MissionType.Bounty:
                case MissionType.DestroyPirates:
                case MissionType.PirateBattle:
                    return "the bounty hunter who tracked them here";
                case MissionType.Scan:
                    return "the operator who marked the scan site";
                case MissionType.Escort:
                    return "the captain you will be escorting";
                case MissionType.Rescue:
                    return "the survivor calling for rescue";
                case MissionType.Race:
                    return "your race rival";
                case MissionType.PassengerTransport:
                    return "your lead passenger";
                case MissionType.TestFlight:
                    return "the test-flight instructor";
                case MissionType.Patrol:
                    return "the patrol lead";
                case MissionType.BlockadeRun:
                    return "the blockade runner";
                case MissionType.AsteroidMining:
                    return "the mining foreman";
                case MissionType.SpaceWaste:
                    return "the waste hauler";
                case MissionType.CommodityRequest:
                    return "the buyer waiting on these commodities";
                case MissionType.MissingFolder:
                    return "the archivist who lost the folder";
                case MissionType.Salvage:
                    return "the salvage broker";
                case MissionType.Boss:
                    return "the commander waiting for you";
                default:
                    return "your contact for this mission";
            }
        }

        private static string BoardVehicleName(MissionInstance mission)
        {
            int hash = HashOf("vehicle|" + mission.id + "|"
                + mission.title);
            VehicleData data = VehicleData.Get(
                (VehicleId)(399 + hash % 250));
            return data != null ? data.DisplayName : "ship";
        }

        public static void BoardOpening(MissionInstance mission)
        {
            if (mission == null || mission.isStory) return;
            string name = BoardContactName(mission);
            string first = FirstName(name);
            string intro = "I'm " + name + ", "
                + BoardContactRole(mission.type)
                + ". You'll know my " + BoardVehicleName(mission)
                + " when you see it. "
                + (string.IsNullOrEmpty(mission.description)
                    ? mission.title + "."
                    : mission.description);
            string heroReply = mission.type == MissionType.Race
                ? "You're on, " + first
                    + ". First to the finish checkpoint takes it."
                : "Copy that, " + first
                    + ". Consider it done — keep your channel open.";
            string closing = "The reward is " + mission.reward
                + " credits, " + HeroFirstName
                + ". Good luck out there. I'll be listening.";
            Show(new DialogueUI.Line[]
            {
                Line(name, intro),
                Line(HeroName, heroReply),
                Line(name, closing),
            }, null);
        }

        public static void BoardComplete(MissionInstance mission)
        {
            if (mission == null || mission.isStory) return;
            string name = BoardContactName(mission);
            string first = FirstName(name);
            Show(new DialogueUI.Line[]
            {
                Line(name, "Mission complete, " + HeroFirstName
                    + ". " + mission.title
                    + " — done, and done well. "
                    + mission.reward
                    + " credits are yours. Thank you."),
                Line(HeroName, "Any time, " + first
                    + ". Fly safe, and call me when the next "
                    + "job comes in."),
            }, null);
        }

        public static void BoardFailed(MissionInstance mission,
            string why)
        {
            if (mission == null || mission.isStory) return;
            string name = BoardContactName(mission);
            string first = FirstName(name);
            Show(new DialogueUI.Line[]
            {
                Line(name, HeroFirstName + "... the mission "
                    + "failed. " + (why ?? string.Empty)
                    + " I had counted on you for this one."),
                Line(HeroName, "I'm sorry, " + first
                    + ". That one's on me. Post it again and "
                    + "I'll make it right."),
            }, null);
        }

        public static void BoardAbandoned(MissionInstance mission)
        {
            if (mission == null || mission.isStory) return;
            string name = BoardContactName(mission);
            string first = FirstName(name);
            Show(new DialogueUI.Line[]
            {
                Line(name, "You're walking away from the job, "
                    + HeroFirstName + "? " + mission.title
                    + " still needs doing."),
                Line(HeroName, "I have to, " + first
                    + ". Something else needs me more right "
                    + "now. No hard feelings."),
            }, null);
        }

        // ---------- early story steps ----------

        /// <summary>
        /// Keith answers back in the early story steps,
        /// where the contact used to speak alone. Queued behind
        /// the step's existing voiced dialogue.
        /// </summary>
        public static void HeroStoryReply(int step)
        {
            string contact;
            string heroLine;
            string contactLine;
            switch (step)
            {
                case 1:
                    contact = "MARA";
                    heroLine = "Four Food Rations to Iron Flats. "
                        + "Consider them delivered, "
                        + "Mara.";
                    contactLine = "That's what I like to hear. "
                        + "Watch the road, " + HeroFirstName + ".";
                    break;
                case 2:
                    contact = "MARA";
                    heroLine = "Three raiders on the Iron Flats "
                        + "road. They picked the wrong courier "
                        + "to ambush.";
                    contactLine = "Send them back in pieces, "
                        + HeroFirstName + ".";
                    break;
                case 3:
                    contact = "KESS";
                    heroLine = "The relay, south-west. I'll scan "
                        + "it quiet and bring you that frequency "
                        + "list, Kess.";
                    contactLine = "Quiet is exactly right, "
                        + "courier. Greys hear everything — "
                        + "make sure they don't hear you.";
                    break;
                case 4:
                    contact = "ORRUX";
                    heroLine = "Six Machine Parts to Rustport, "
                        + "no questions asked. Your cargo rides "
                        + "covered, Orrux.";
                    contactLine = "A professional. Deep Science "
                        + "remembers professionals, courier.";
                    break;
                case 5:
                    contact = "VEX";
                    heroLine = "Iron Flats stands behind me, Vex. "
                        + "Bring your five best — I'll send them "
                        + "home in pieces.";
                    contactLine = "Big words, " + HeroFirstName
                        + ". Let's see if you can back them up.";
                    break;
                case 6:
                    contact = "MARA";
                    heroLine = "Eight Med Kits, Dusthaven to "
                        + "Rustport. Whatever Vex throws at that "
                        + "road, the convoy gets through.";
                    contactLine = "I know it will, " + HeroFirstName
                        + ". Finish it.";
                    break;
                case 7:
                    contact = "VEX";
                    heroLine = "I missed you like a hull breach, "
                        + "Vex. You and your ten Void Wingmen — "
                        + "this ends today.";
                    contactLine = "Then come and finish it, "
                        + HeroFirstName + "!";
                    break;
                default:
                    return;
            }
            Show(new DialogueUI.Line[]
            {
                Line(HeroName, heroLine),
                Line(contact, contactLine),
            }, null);
        }
    }
}
