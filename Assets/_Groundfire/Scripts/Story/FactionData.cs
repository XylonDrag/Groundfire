// FactionData.cs — Groundfire (2026-11-29, Jesse).
// Every faction and species from Galaxy on Fire 1, 2, and 3, as listed
// by Jesse — this file is the canonical table, not the wikis. The
// Dustlands (Dusthaven / Iron Flats / Rustport) are a Midorian
// Confederation frontier protectorate: the Terran Federation runs the
// Iron Convoy lifeline through them, and the story (StoryManager) is
// the frontier chapter of the trilogy's politics, adapted to ground
// vehicles and garages — no space-flight mechanics are pasted in.
//
// Factions: 4 major political powers + 5 hostile / specialized groups.
// Species: 3 dominant + 9 minor / background = 12.
//
// NPCs carry a FactionId (NpcAI.Faction, assigned by NpcSpawner):
// neutral traffic flies as one of the 4 major factions; Pirates,
// Voids, and the Black Guard appear as hostile-from-spawn raiders.
// Police are Midorian Confederation marshals.
using System;
using UnityEngine;

namespace Groundfire
{
    public enum FactionId
    {
        TerranFederation,
        VosskEmpire,
        NivelianRepublic,
        MidorianConfederation,
        Pirates,
        Voids,
        BlackGuard,
        DeepScience,
        ManticoreMercenaries,
        // Build #415 (Jesse 2026-12-19): appended factions for the
        // other systems in game — GoF3 Neox, Deep, Alliances,
        // Kaamo, Dune and the minor-race homeworlds. Appended only,
        // so saved factionStanding lists keep their meaning (old
        // saves pad the new entries with 0 = neutral).
        Neox,
        DeepColonists,
        DeepRebels,
        Aquarians,
        Alliances,
        KaamoClub,
        Dune,
        Leonid,
        Grey,
        Octopod,
        Bobolian,
        Cyborgs,
        Ceti,
        Occular,
        OldOnes
    }

    public enum SpeciesId
    {
        Terrans,
        Vossk,
        Nivelians,
        Leonid,
        Grey,
        Octopod,
        Bobolian,
        Cyborgs,
        Voids,
        Ceti,
        Occular,
        OldOnes
    }

    public enum FactionKind
    {
        Major,
        Hostile,
        Specialized
    }

    /// <summary>
    /// Static tables for all 9 factions and 12 species. No instance
    /// state — the mutable part (standing) lives in FactionStanding.
    /// </summary>
    public static class FactionData
    {
        public const int FactionCount = 24;
        public const int SpeciesCount = 12;

        public static string FactionName(FactionId faction)
        {
            switch (faction)
            {
                case FactionId.TerranFederation: return "Terran Federation";
                case FactionId.VosskEmpire: return "Vossk Empire";
                case FactionId.NivelianRepublic: return "Nivelian Republic";
                case FactionId.MidorianConfederation: return "Midorian Confederation";
                case FactionId.Pirates: return "Pirates";
                case FactionId.Voids: return "Voids";
                case FactionId.BlackGuard: return "Black Guard";
                case FactionId.DeepScience: return "Deep Science";
                case FactionId.ManticoreMercenaries: return "Manticore Mercenaries";
                case FactionId.Neox: return "Neox Sector";
                case FactionId.DeepColonists: return "Deep Colonists";
                case FactionId.DeepRebels: return "Deep Rebels";
                case FactionId.Aquarians: return "Aquarians";
                case FactionId.Alliances: return "Alliances";
                case FactionId.KaamoClub: return "Kaamo Club";
                case FactionId.Dune: return "Dune Houses";
                case FactionId.Leonid: return "Leonid";
                case FactionId.Grey: return "Grey";
                case FactionId.Octopod: return "Octopod";
                case FactionId.Bobolian: return "Bobolian";
                case FactionId.Cyborgs: return "Cyborgs";
                case FactionId.Ceti: return "Ceti";
                case FactionId.Occular: return "Occular";
                case FactionId.OldOnes: return "Old Ones";
                default: return faction.ToString();
            }
        }

        /// <summary>Short name used in HUD toasts and NPC labels.</summary>
        public static string FactionShortName(FactionId faction)
        {
            switch (faction)
            {
                case FactionId.TerranFederation: return "Terran";
                case FactionId.VosskEmpire: return "Vossk";
                case FactionId.NivelianRepublic: return "Nivelian";
                case FactionId.MidorianConfederation: return "Midorian";
                case FactionId.Pirates: return "Pirate";
                case FactionId.Voids: return "Void";
                case FactionId.BlackGuard: return "Black Guard";
                case FactionId.DeepScience: return "Deep Science";
                case FactionId.ManticoreMercenaries: return "Manticore";
                case FactionId.Neox: return "Neox";
                case FactionId.DeepColonists: return "Colonist";
                case FactionId.DeepRebels: return "Rebel";
                case FactionId.Aquarians: return "Aquarian";
                case FactionId.Alliances: return "Alliance";
                case FactionId.KaamoClub: return "Kaamo";
                case FactionId.Dune: return "Dune";
                case FactionId.Leonid: return "Leonid";
                case FactionId.Grey: return "Grey";
                case FactionId.Octopod: return "Octopod";
                case FactionId.Bobolian: return "Bobolian";
                case FactionId.Cyborgs: return "Cyborg";
                case FactionId.Ceti: return "Ceti";
                case FactionId.Occular: return "Occular";
                case FactionId.OldOnes: return "Old One";
                default: return faction.ToString();
            }
        }

        public static FactionKind FactionKindOf(FactionId faction)
        {
            switch (faction)
            {
                case FactionId.TerranFederation:
                case FactionId.VosskEmpire:
                case FactionId.NivelianRepublic:
                case FactionId.MidorianConfederation:
                    return FactionKind.Major;
                case FactionId.Pirates:
                case FactionId.Voids:
                case FactionId.BlackGuard:
                case FactionId.DeepRebels:
                    return FactionKind.Hostile;
                default:
                    return FactionKind.Specialized;
            }
        }

        public static bool IsMajor(FactionId faction)
        {
            return FactionKindOf(faction) == FactionKind.Major;
        }

        public static bool IsHostileFaction(FactionId faction)
        {
            return FactionKindOf(faction) == FactionKind.Hostile;
        }

        // ---------- Faction status bands (2026-11-30, Jesse: allied
        // faction system, GoF2-style) ----------
        //
        // SOURCE — GoF2 itself gives the model but NOT the numbers:
        // every faction starts neutral toward the player; once you
        // cross a threshold of points the whole faction turns hostile
        // and its members shoot on sight; a status bar shows where
        // you stand with each faction (viewed via the Status button
        // while docked); hunting pirates in a faction's systems moves
        // that faction toward friendly and its opposing faction toward
        // hostile, and a diplomat can be bribed to buy your way out
        // of hostility (Fishlabs dev diary via Pocket Gamer; GoF2
        // cheat/guide write-ups). No GoF2 source publishes numeric
        // thresholds or the full label set, so the BANDS below are
        // Groundfire's adaptation on the -100..+100 standing scale:
        // symmetric, with the hostile threshold (-50) far enough out
        // that story shifts (-5/-10) and single kills (-3) never
        // flip a faction by accident, and the allied threshold (+50)
        // far enough that defence has to be earned. Labels
        // Hostile / Friendly / Neutral are GoF2-attested; Allied and
        // Unfriendly are the natural intermediates.
        public enum FactionStatus
        {
            Allied,
            Friendly,
            Neutral,
            Unfriendly,
            Hostile
        }

        /// <summary>Standing at or above this is Allied.</summary>
        public const int AlliedThreshold = 50;
        /// <summary>Standing at or above this (below Allied) is Friendly.</summary>
        public const int FriendlyThreshold = 20;
        /// <summary>Standing at or below this (above Hostile) is Unfriendly.</summary>
        public const int UnfriendlyThreshold = -20;
        /// <summary>Standing at or below this is Hostile.</summary>
        public const int HostileThreshold = -50;

        /// <summary>Status band for a -100..+100 standing value.</summary>
        public static FactionStatus StatusOf(int standing)
        {
            if (standing >= AlliedThreshold)
            {
                return FactionStatus.Allied;
            }
            if (standing >= FriendlyThreshold)
            {
                return FactionStatus.Friendly;
            }
            if (standing <= HostileThreshold)
            {
                return FactionStatus.Hostile;
            }
            if (standing <= UnfriendlyThreshold)
            {
                return FactionStatus.Unfriendly;
            }
            return FactionStatus.Neutral;
        }

        public static string StatusName(FactionStatus status)
        {
            switch (status)
            {
                case FactionStatus.Allied: return "Allied";
                case FactionStatus.Friendly: return "Friendly";
                case FactionStatus.Neutral: return "Neutral";
                case FactionStatus.Unfriendly: return "Unfriendly";
                case FactionStatus.Hostile: return "Hostile";
                default: return status.ToString();
            }
        }

        /// <summary>
        /// True when NPCs of a faction with this standing defend the
        /// player (item 7's trigger): Allied or Friendly only.
        /// </summary>
        public static bool DefendsPlayer(int standing)
        {
            FactionStatus status = StatusOf(standing);
            return status == FactionStatus.Allied || status == FactionStatus.Friendly;
        }

        /// <summary>
        /// Standing shift with the faction of a destroyed hostile
        /// (hostile-from-spawn raider). The +2 Midorian reward for a
        /// raider kill already lived in FactionStanding — Midorian
        /// is one of every raider faction's enemies, so it keeps its
        /// +2 and every OTHER enemy gets +1 (HostileKillEnemyDelta).
        /// </summary>
        public const int HostileKillVictimDelta = -2;
        public const int HostileKillEnemyDelta = 1;

        /// <summary>
        /// Which factions count as enemies of a faction — the
        /// relationship table for the kill-standing rule (item 8).
        /// Grounded in this file's own descriptions: the three
        /// hostile factions (Pirates / Voids / Black Guard) are
        /// enemies of all four major factions and of Deep Science /
        /// Manticore (Manticore hunts warlords, Deep Science arms
        /// the convoy); Terran and Vossk are enemies of each other
        /// (primary antagonists in GOF1, uneasy truce since);
        /// Nivelian disavows the Black Guard, its rogue splinter.
        /// Neutral-faction pairs (Terran–Nivelian, Terran–Midorian,
        /// Vossk–Nivelian, Vossk–Midorian, Nivelian–Midorian) are
        /// NOT enemies — tense or allied, but not shooting.
        /// </summary>
        public static FactionId[] EnemiesOf(FactionId faction)
        {
            switch (faction)
            {
                case FactionId.TerranFederation:
                    return new FactionId[] { FactionId.VosskEmpire, FactionId.Pirates, FactionId.Voids, FactionId.BlackGuard };
                case FactionId.VosskEmpire:
                    return new FactionId[] { FactionId.TerranFederation, FactionId.Pirates, FactionId.Voids, FactionId.BlackGuard };
                case FactionId.NivelianRepublic:
                    return new FactionId[] { FactionId.MidorianConfederation, FactionId.Pirates, FactionId.Voids, FactionId.BlackGuard };
                case FactionId.MidorianConfederation:
                    return new FactionId[] { FactionId.NivelianRepublic, FactionId.Pirates, FactionId.Voids, FactionId.BlackGuard };
                case FactionId.Pirates:
                    return new FactionId[] { FactionId.TerranFederation, FactionId.VosskEmpire, FactionId.NivelianRepublic, FactionId.MidorianConfederation, FactionId.DeepScience, FactionId.ManticoreMercenaries, FactionId.Neox, FactionId.DeepColonists, FactionId.DeepRebels, FactionId.Aquarians, FactionId.Alliances, FactionId.KaamoClub, FactionId.Dune };
                case FactionId.Voids:
                    return new FactionId[] { FactionId.TerranFederation, FactionId.VosskEmpire, FactionId.NivelianRepublic, FactionId.MidorianConfederation, FactionId.DeepScience, FactionId.ManticoreMercenaries, FactionId.Alliances, FactionId.Dune };
                case FactionId.BlackGuard:
                    return new FactionId[] { FactionId.TerranFederation, FactionId.VosskEmpire, FactionId.NivelianRepublic, FactionId.MidorianConfederation, FactionId.DeepScience, FactionId.ManticoreMercenaries };
                case FactionId.DeepScience:
                    return new FactionId[] { FactionId.Pirates, FactionId.Voids, FactionId.BlackGuard };
                case FactionId.ManticoreMercenaries:
                    return new FactionId[] { FactionId.Pirates, FactionId.Voids, FactionId.BlackGuard, FactionId.Neox };
                case FactionId.Neox:
                    return new FactionId[] { FactionId.Pirates, FactionId.ManticoreMercenaries };
                case FactionId.DeepColonists:
                    return new FactionId[] { FactionId.DeepRebels, FactionId.Aquarians, FactionId.Pirates };
                case FactionId.DeepRebels:
                    return new FactionId[] { FactionId.DeepColonists, FactionId.Pirates };
                case FactionId.Aquarians:
                    return new FactionId[] { FactionId.DeepColonists, FactionId.Pirates };
                case FactionId.Alliances:
                    return new FactionId[] { FactionId.Pirates, FactionId.Voids };
                case FactionId.KaamoClub:
                    return new FactionId[] { FactionId.Pirates };
                case FactionId.Dune:
                    return new FactionId[] { FactionId.Pirates, FactionId.Voids };
                case FactionId.Leonid:
                    return new FactionId[] { FactionId.Pirates, FactionId.Voids, FactionId.BlackGuard };
                case FactionId.Grey:
                    return new FactionId[] { FactionId.Pirates, FactionId.Voids, FactionId.BlackGuard };
                case FactionId.Octopod:
                    return new FactionId[] { FactionId.Pirates, FactionId.Voids, FactionId.BlackGuard };
                case FactionId.Bobolian:
                    return new FactionId[] { FactionId.Pirates, FactionId.Voids, FactionId.BlackGuard };
                case FactionId.Cyborgs:
                    return new FactionId[] { FactionId.Pirates, FactionId.Voids, FactionId.BlackGuard };
                case FactionId.Ceti:
                    return new FactionId[] { FactionId.Pirates, FactionId.Voids, FactionId.BlackGuard };
                case FactionId.Occular:
                    return new FactionId[] { FactionId.Pirates, FactionId.Voids, FactionId.BlackGuard };
                case FactionId.OldOnes:
                    return new FactionId[] { FactionId.Pirates, FactionId.Voids, FactionId.BlackGuard };
                default:
                    return new FactionId[0];
            }
        }

        /// <summary>
        /// Build #415 (Jesse 2026-12-19): the primary rival — the
        /// faction that gains the most standing when you destroy
        /// this faction's vehicles (Terran&lt;-&gt;Vossk and
        /// Nivelian&lt;-&gt;Midorian are Jesse's pairs; Deep
        /// Colonists&lt;-&gt;Rebels, Manticore&lt;-&gt;Neox and
        /// Deep Science&lt;-&gt;Black Guard follow the games).
        /// </summary>
        public static FactionId RivalOf(FactionId faction)
        {
            switch (faction)
            {
                case FactionId.TerranFederation: return FactionId.VosskEmpire;
                case FactionId.VosskEmpire: return FactionId.TerranFederation;
                case FactionId.NivelianRepublic: return FactionId.MidorianConfederation;
                case FactionId.MidorianConfederation: return FactionId.NivelianRepublic;
                case FactionId.Pirates: return FactionId.MidorianConfederation;
                case FactionId.Voids: return FactionId.TerranFederation;
                case FactionId.BlackGuard: return FactionId.DeepScience;
                case FactionId.DeepScience: return FactionId.BlackGuard;
                case FactionId.ManticoreMercenaries: return FactionId.Neox;
                case FactionId.Neox: return FactionId.ManticoreMercenaries;
                case FactionId.DeepColonists: return FactionId.DeepRebels;
                case FactionId.DeepRebels: return FactionId.DeepColonists;
                case FactionId.Aquarians: return FactionId.DeepColonists;
                case FactionId.Alliances: return FactionId.Pirates;
                case FactionId.KaamoClub: return FactionId.Pirates;
                case FactionId.Dune: return FactionId.Pirates;
                case FactionId.Leonid: return FactionId.Pirates;
                case FactionId.Grey: return FactionId.Pirates;
                case FactionId.Octopod: return FactionId.Pirates;
                case FactionId.Bobolian: return FactionId.Pirates;
                case FactionId.Cyborgs: return FactionId.Pirates;
                case FactionId.Ceti: return FactionId.Pirates;
                case FactionId.Occular: return FactionId.Pirates;
                case FactionId.OldOnes: return FactionId.Pirates;
                default: return FactionId.Pirates;
            }
        }

        /// <summary>Kill-standing deltas (build #415/#417,
        /// Jesse): destroying a faction NPC moves that faction
        /// 10% toward 0% and its rival 10% toward 100%,
        /// incremental per kill. Standing -100..+100 is shown
        /// as percent (neutral 0 = 50%), so 10 points of
        /// percent = 20 standing. Other enemies gain a point
        /// — destroy enough Terrans and the Vossk ally with
        /// you while the Terrans turn hostile.</summary>
        public const int NeutralKillVictimDelta = -20;
        public const int NeutralKillRivalDelta = 20;
        public const int NeutralKillEnemyDelta = 1;

        /// <summary>
        /// One-paragraph identity per faction, from Jesse's list,
        /// grounded in the Dustlands (the frontier the game plays in).
        /// </summary>
        public static string FactionDescription(FactionId faction)
        {
            switch (faction)
            {
                case FactionId.TerranFederation:
                    return "The human interstellar government. Balanced, versatile ships — "
                        + "and on the ground, balanced, versatile vehicles. The central "
                        + "protagonist faction across GOF1, GOF2, and GOF3; the Federation "
                        + "runs the Iron Convoy lifeline through the Dustlands.";
                case FactionId.VosskEmpire:
                    return "A militaristic, expansionist alien empire. Primary antagonists "
                        + "in GOF1, in an uneasy truce with the Terrans in GOF2 and GOF3. "
                        + "Distinctive green biomechanical ships — and green-marked "
                        + "vehicles on the frontier roads.";
                case FactionId.NivelianRepublic:
                    return "A technologically advanced, bureaucratic alien republic. Tense "
                        + "diplomatic relations with both the Terrans and the Vossk across "
                        + "all three games; the Republic disavows the Black Guard, its "
                        + "rogue military splinter.";
                case FactionId.MidorianConfederation:
                    return "A breakaway human-Nivelian coalition from GOF2, featured in "
                        + "GOF3. Outer systems, rugged heavily armored ships, independent "
                        + "frontier governance. The Dustlands' three towns are a Midorian "
                        + "protectorate — the hangars, the council, and the marshals "
                        + "are theirs.";
                case FactionId.Pirates:
                    return "Decentralized space raiders and crime syndicates, found in "
                        + "every game. In GOF3: Manticore they are organized into "
                        + "specific crime gangs across the Neox Sector, such as the "
                        + "Gr'Gath gang. Vex's Rustjackals are the Dustlands chapter — "
                        + "flying Gr'Gath colors.";
                case FactionId.Voids:
                    return "A mysterious, hostile alien force from another dimension in "
                        + "GOF2. They use wormholes to raid systems and fly advanced "
                        + "purple-and-black vessels. In the Dustlands they bleed through "
                        + "rifts on the open road.";
                case FactionId.BlackGuard:
                    return "An elite, rogue Nivelian military splinter group from the "
                        + "GOF2: Supernova expansion. Covert antagonists using "
                        + "experimental dark-matter weaponry — the guns backing Vex's "
                        + "siege of Iron Flats.";
                case FactionId.DeepScience:
                    return "An independent, high-tech research organization from the "
                        + "GOF2: Valkyrie expansion, returning in GOF3. They develop "
                        + "experimental ships and weapons — the convoy's escort guns "
                        + "in the story are theirs.";
                case FactionId.ManticoreMercenaries:
                    return "A private mercenary outfit based aboard the massive carrier "
                        + "Manticore in GOF3. They hunt down the most-wanted warlords "
                        + "in the Neox Sector — including Vex.";
                case FactionId.Neox:
                    return "The independent systems of the Neox Sector (GoF3: Manticore) — traders, stations and gangs under no major power.";
                case FactionId.DeepColonists:
                    return "The Colonial Navy and settlers of the Deep (Galaxy on Fire: Deep) — humanity holding its underwater stations.";
                case FactionId.DeepRebels:
                    return "Rebels fighting the Colonial administration for control of the Deep stations.";
                case FactionId.Aquarians:
                    return "The native Aquarians of the Deep — the ocean was theirs before the colonists came.";
                case FactionId.Alliances:
                    return "The alliances of the Shroud Nebula (Galaxy on Fire: Alliances) — player-founded powers holding their own systems.";
                case FactionId.KaamoClub:
                    return "The Kaamo Club in the Shima system — casino, club and the pirates who keep trying to take it.";
                case FactionId.Dune:
                    return "The Great Houses of the Dune worlds — ornithopters over an endless desert.";
                case FactionId.Leonid:
                    return "The feline Leonid of the far side of the galaxy.";
                case FactionId.Grey:
                    return "The Grey — small, large-headed, and flying the Vol Noor scout.";
                case FactionId.Octopod:
                    return "The multi-limbed Octopod merchants and brokers.";
                case FactionId.Bobolian:
                    return "The heavy-set, gruff Bobolian traders.";
                case FactionId.Cyborgs:
                    return "Cybernetically augmented independent mercenaries.";
                case FactionId.Ceti:
                    return "The minor alien Ceti of the broader Galaxy on Fire lore.";
                case FactionId.Occular:
                    return "The rare Occular, documented in the series species database.";
                case FactionId.OldOnes:
                    return "The ancient precursor Old Ones of Galaxy on Fire lore.";
                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// Signature vehicle style per faction (ground-adapted from the
        /// GoF2 ship identity). Used by the Shipbuilder / garage
        /// flavour text; the game does not re-skin vehicles per faction.
        /// </summary>
        public static string FactionSignature(FactionId faction)
        {
            switch (faction)
            {
                case FactionId.TerranFederation:
                    return "Balanced, versatile ground vehicles — the convoy's backbone.";
                case FactionId.VosskEmpire:
                    return "Green biomechanical hulls — fast, aggressive, honor-bound.";
                case FactionId.NivelianRepublic:
                    return "Sleek, advanced machines — precise, bureaucratic, unblinking.";
                case FactionId.MidorianConfederation:
                    return "Rugged, heavily armored frontier rigs — built to outlast the dust.";
                case FactionId.Pirates:
                    return "Stolen, patched-together raiders — fast, ugly, and everywhere.";
                case FactionId.Voids:
                    return "Purple-and-black vessels that bleed in through wormholes.";
                case FactionId.BlackGuard:
                    return "Blacked-out Nivelian prototypes with dark-matter weaponry.";
                case FactionId.DeepScience:
                    return "Experimental prototypes — strange, brilliant, and barely tested.";
                case FactionId.ManticoreMercenaries:
                    return "Mercenary war machines, carrier-born, paid to hunt warlords.";
                case FactionId.Neox:
                    return "Patchwork sector ships — every station its own colours.";
                case FactionId.DeepColonists:
                    return "Colonial submersibles and station craft.";
                case FactionId.DeepRebels:
                    return "Captured colonial craft in rebel colours.";
                case FactionId.Aquarians:
                    return "Organic deep-sea vessels.";
                case FactionId.Alliances:
                    return "Alliance-built ships, alliance colours.";
                case FactionId.KaamoClub:
                    return "Club security craft in black and gold.";
                case FactionId.Dune:
                    return "House ornithopters and harvesters.";
                case FactionId.Leonid:
                    return "Leonid hunting craft.";
                case FactionId.Grey:
                    return "Vol Noor scouts, shade-tinted.";
                case FactionId.Octopod:
                    return "Octopod trader vessels.";
                case FactionId.Bobolian:
                    return "Sturdy Bobolian haulers.";
                case FactionId.Cyborgs:
                    return "Augmented mercenary machines.";
                case FactionId.Ceti:
                    return "Ceti vessels.";
                case FactionId.Occular:
                    return "Occular vessels.";
                case FactionId.OldOnes:
                    return "Precursor vessels beyond understanding.";
                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// Neutral NPC marker color per faction. Terran keeps the
        /// original cyan; hostile markers are always red (NpcAI).
        /// </summary>
        public static Color FactionMarkerColor(FactionId faction)
        {
            switch (faction)
            {
                case FactionId.TerranFederation: return new Color(0.10f, 0.85f, 1.00f);
                case FactionId.VosskEmpire: return new Color(0.25f, 0.90f, 0.30f);
                case FactionId.NivelianRepublic: return new Color(0.45f, 0.50f, 1.00f);
                case FactionId.MidorianConfederation: return new Color(1.00f, 0.65f, 0.15f);
                case FactionId.Pirates: return new Color(1.00f, 0.45f, 0.15f);
                case FactionId.Voids: return new Color(0.60f, 0.20f, 1.00f);
                case FactionId.BlackGuard: return new Color(0.45f, 0.10f, 0.70f);
                case FactionId.DeepScience: return new Color(0.10f, 0.85f, 0.75f);
                case FactionId.ManticoreMercenaries: return new Color(1.00f, 0.80f, 0.20f);
                case FactionId.Neox: return new Color(0.15f, 0.80f, 0.72f);
                case FactionId.DeepColonists: return new Color(0.30f, 0.65f, 1.00f);
                case FactionId.DeepRebels: return new Color(1.00f, 0.35f, 0.30f);
                case FactionId.Aquarians: return new Color(0.20f, 0.90f, 0.85f);
                case FactionId.Alliances: return new Color(0.62f, 0.40f, 0.95f);
                case FactionId.KaamoClub: return new Color(1.00f, 0.80f, 0.25f);
                case FactionId.Dune: return new Color(0.95f, 0.70f, 0.35f);
                case FactionId.Leonid: return new Color(0.95f, 0.60f, 0.20f);
                case FactionId.Grey: return new Color(0.75f, 0.80f, 0.85f);
                case FactionId.Octopod: return new Color(0.85f, 0.45f, 0.75f);
                case FactionId.Bobolian: return new Color(0.60f, 0.45f, 0.30f);
                case FactionId.Cyborgs: return new Color(0.55f, 0.60f, 0.65f);
                case FactionId.Ceti: return new Color(0.35f, 0.75f, 0.90f);
                case FactionId.Occular: return new Color(0.90f, 0.85f, 0.40f);
                case FactionId.OldOnes: return new Color(0.85f, 0.75f, 0.55f);
                default: return new Color(0.10f, 0.85f, 1.00f);
            }
        }

        /// <summary>
        /// Tracer color a hostile NPC of this faction fires with.
        /// Police keep their own pale blue-white tracer (NpcAI).
        /// </summary>
        public static Color FactionTracerColor(FactionId faction)
        {
            switch (faction)
            {
                case FactionId.VosskEmpire: return new Color(0.30f, 1.00f, 0.35f);
                case FactionId.NivelianRepublic: return new Color(0.55f, 0.60f, 1.00f);
                case FactionId.MidorianConfederation: return new Color(1.00f, 0.65f, 0.15f);
                case FactionId.Pirates: return new Color(1.00f, 0.45f, 0.15f);
                case FactionId.Voids: return new Color(0.70f, 0.25f, 1.00f);
                case FactionId.BlackGuard: return new Color(0.55f, 0.15f, 0.85f);
                case FactionId.DeepScience: return new Color(0.10f, 0.85f, 0.75f);
                case FactionId.ManticoreMercenaries: return new Color(1.00f, 0.80f, 0.20f);
                case FactionId.Neox: return new Color(0.15f, 0.85f, 0.75f);
                case FactionId.DeepColonists: return new Color(0.35f, 0.70f, 1.00f);
                case FactionId.DeepRebels: return new Color(1.00f, 0.40f, 0.30f);
                case FactionId.Aquarians: return new Color(0.20f, 0.95f, 0.85f);
                case FactionId.Alliances: return new Color(0.65f, 0.45f, 1.00f);
                case FactionId.KaamoClub: return new Color(1.00f, 0.85f, 0.30f);
                case FactionId.Dune: return new Color(1.00f, 0.75f, 0.35f);
                case FactionId.Leonid: return new Color(1.00f, 0.65f, 0.25f);
                case FactionId.Grey: return new Color(0.80f, 0.85f, 0.90f);
                case FactionId.Octopod: return new Color(0.90f, 0.50f, 0.80f);
                case FactionId.Bobolian: return new Color(0.65f, 0.50f, 0.35f);
                case FactionId.Cyborgs: return new Color(0.60f, 0.65f, 0.70f);
                case FactionId.Ceti: return new Color(0.40f, 0.80f, 0.95f);
                case FactionId.Occular: return new Color(0.95f, 0.90f, 0.45f);
                case FactionId.OldOnes: return new Color(0.90f, 0.80f, 0.60f);
                default: return new Color(1.00f, 0.75f, 0.20f);
            }
        }

        /// <summary>
        /// Representative species of a faction (the species a member
        /// of that faction most often is). Midorian is a human-Nivelian
        /// coalition, so it maps to Terrans; Pirates / Deep Science /
        /// Manticore are mixed crews and map to their most visible
        /// species in the story.
        /// </summary>
        public static SpeciesId FactionSpecies(FactionId faction)
        {
            switch (faction)
            {
                case FactionId.TerranFederation: return SpeciesId.Terrans;
                case FactionId.VosskEmpire: return SpeciesId.Vossk;
                case FactionId.NivelianRepublic: return SpeciesId.Nivelians;
                case FactionId.MidorianConfederation: return SpeciesId.Terrans;
                case FactionId.Pirates: return SpeciesId.Terrans;
                case FactionId.Voids: return SpeciesId.Voids;
                case FactionId.BlackGuard: return SpeciesId.Nivelians;
                case FactionId.DeepScience: return SpeciesId.Grey;
                case FactionId.ManticoreMercenaries: return SpeciesId.Cyborgs;
                case FactionId.Neox: return SpeciesId.Terrans;
                case FactionId.DeepColonists: return SpeciesId.Terrans;
                case FactionId.DeepRebels: return SpeciesId.Terrans;
                case FactionId.Aquarians: return SpeciesId.Octopod;
                case FactionId.Alliances: return SpeciesId.Terrans;
                case FactionId.KaamoClub: return SpeciesId.Terrans;
                case FactionId.Dune: return SpeciesId.Terrans;
                case FactionId.Leonid: return SpeciesId.Leonid;
                case FactionId.Grey: return SpeciesId.Grey;
                case FactionId.Octopod: return SpeciesId.Octopod;
                case FactionId.Bobolian: return SpeciesId.Bobolian;
                case FactionId.Cyborgs: return SpeciesId.Cyborgs;
                case FactionId.Ceti: return SpeciesId.Ceti;
                case FactionId.Occular: return SpeciesId.Occular;
                case FactionId.OldOnes: return SpeciesId.OldOnes;
                default: return SpeciesId.Terrans;
            }
        }

        /// <summary>
        /// Weighted pick for neutral traffic: Terran 30 / Vossk 20 /
        /// Nivelian 20 / Midorian 30. The frontier is Midorian ground
        /// with a heavy Federation convoy presence; Vossk and Nivelian
        /// drivers are common under the truce.
        /// </summary>
        public static FactionId PickRandomMajorFaction()
        {
            float roll = UnityEngine.Random.value;
            if (roll < 0.30f)
            {
                return FactionId.TerranFederation;
            }
            if (roll < 0.50f)
            {
                return FactionId.VosskEmpire;
            }
            if (roll < 0.70f)
            {
                return FactionId.NivelianRepublic;
            }
            return FactionId.MidorianConfederation;
        }

        /// <summary>
        /// Weighted pick for hostile raider respawns: Pirates 60 /
        /// Voids 25 / Black Guard 15.
        /// </summary>
        public static FactionId PickRandomRaiderFaction()
        {
            float roll = UnityEngine.Random.value;
            if (roll < 0.60f)
            {
                return FactionId.Pirates;
            }
            if (roll < 0.85f)
            {
                return FactionId.Voids;
            }
            return FactionId.BlackGuard;
        }

        public static string SpeciesName(SpeciesId species)
        {
            switch (species)
            {
                case SpeciesId.Terrans: return "Terrans";
                case SpeciesId.Vossk: return "Vossk";
                case SpeciesId.Nivelians: return "Nivelians";
                case SpeciesId.Leonid: return "Leonid";
                case SpeciesId.Grey: return "Grey";
                case SpeciesId.Octopod: return "Octopod";
                case SpeciesId.Bobolian: return "Bobolian";
                case SpeciesId.Cyborgs: return "Cyborgs";
                case SpeciesId.Voids: return "Voids";
                case SpeciesId.Ceti: return "Ceti";
                case SpeciesId.Occular: return "Occular";
                case SpeciesId.OldOnes: return "Old Ones";
                default: return species.ToString();
            }
        }

        /// <summary>Descriptions from Jesse's species list.</summary>
        public static string SpeciesDescription(SpeciesId species)
        {
            switch (species)
            {
                case SpeciesId.Terrans:
                    return "Humans from Earth who have colonized numerous star systems. "
                        + "The Federation's couriers, crews, and colonists.";
                case SpeciesId.Vossk:
                    return "Tall, aggressive, insectoid-like warriors known for their "
                        + "honor-bound culture and organic ship designs.";
                case SpeciesId.Nivelians:
                    return "Bipedal, egg-laying reptilian aliens renowned for their "
                        + "intellect, rapid breeding, and pioneering contributions "
                        + "to space travel.";
                case SpeciesId.Leonid:
                    return "A feline, lion-like humanoid race (males are distinguished "
                        + "by thick manes). They reside on the far side of the galaxy, "
                        + "which explains their absence from the GOF2 and GOF3 sectors — "
                        + "a Leonid exile serves as a gunner aboard the Manticore.";
                case SpeciesId.Grey:
                    return "Classic small, large-headed gray aliens, frequently "
                        + "encountered in GOF2 space lounges as traders, informants, "
                        + "and mission givers. Kess, the story's informant, is one.";
                case SpeciesId.Octopod:
                    return "Multi-limbed, cephalopod-like aliens seen in GOF2 space "
                        + "lounges who often work as merchants and brokers. Orrux, "
                        + "the story's broker, is one.";
                case SpeciesId.Bobolian:
                    return "Heavy-set, gruff alien traders and patrons appearing in "
                        + "GOF2 space lounges.";
                case SpeciesId.Cyborgs:
                    return "Cybernetically augmented beings who operate as independent "
                        + "mercenaries and lounge patrons in GOF2.";
                case SpeciesId.Voids:
                    return "The enigmatic, extra-dimensional alien species serving as "
                        + "the main threat in GOF2.";
                case SpeciesId.Ceti:
                    return "A minor alien race referenced in the broader Galaxy on "
                        + "Fire universe lore and species index.";
                case SpeciesId.Occular:
                    return "A rare, minor alien species documented in the series' "
                        + "species database.";
                case SpeciesId.OldOnes:
                    return "An ancient, enigmatic precursor race mentioned in Galaxy "
                        + "on Fire lore. Kess's relay data points at one of their "
                        + "caches — a thread for the next story.";
                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// What the species does in Groundfire's story / world.
        /// </summary>
        public static string SpeciesRole(SpeciesId species)
        {
            switch (species)
            {
                case SpeciesId.Terrans: return "Dominant species — couriers and crews";
                case SpeciesId.Vossk: return "Dominant species — warriors and drivers";
                case SpeciesId.Nivelians: return "Dominant species — diplomats and scientists";
                case SpeciesId.Leonid: return "Mercenary gunner (Manticore crew)";
                case SpeciesId.Grey: return "Mission giver / informant";
                case SpeciesId.Octopod: return "Broker / merchant";
                case SpeciesId.Bobolian: return "Trader / lounge patron";
                case SpeciesId.Cyborgs: return "Mercenary";
                case SpeciesId.Voids: return "Hostile species — the main GOF2 threat";
                case SpeciesId.Ceti: return "Lore — named traders in the ending";
                case SpeciesId.Occular: return "Lore — named traders in the ending";
                case SpeciesId.OldOnes: return "Lore — precursor cache, next-story hook";
                default: return string.Empty;
            }
        }

        // ---------- wingman names (2026-12-08, build #262) ----------
        //
        // GoF2 wingmen have names, and survivors keep them through
        // save/load — so a bought wingman is auto-named from its
        // race's list (WingmanStore.GenerateName picks an unused one).
        // Where GoF2 has a lounge name pool for the race (LoungeNames,
        // parsed from the GoF2 FHD OBB by build #261), the list is
        // built from that pool verbatim — first + surname combos for
        // races with surnames, first names only for Grey and Cyborgs
        // (their pools have no surnames file). The five races with no
        // GoF2 pool (Leonid, Voids, Ceti, Occular, Old Ones) get small
        // plain Groundfire-side lists below — plausible names in the
        // race's flavour, NOT GoF2-sourced and NOT lore claims.
        // Lists are built once and cached (the combos run to a few
        // hundred names per race — far above the 100-wingman cap, so
        // GenerateName only falls back to a numbered suffix when a
        // player buys 100 wingmen of one small-pool race).
        private static string[][] wingmanNameCache;

        /// <summary>Full names ("First Surname", or first name only
        /// where the race has no surnames) for auto-naming wingmen of
        /// a race. One list per SpeciesId, 12 species.</summary>
        public static string[] WingmanNames(SpeciesId species)
        {
            if (wingmanNameCache == null)
            {
                wingmanNameCache = new string[SpeciesCount][];
            }
            int i = (int)species;
            if (wingmanNameCache[i] != null)
            {
                return wingmanNameCache[i];
            }
            string[] names = BuildWingmanNames(species);
            wingmanNameCache[i] = names;
            return names;
        }

        private static string[] BuildWingmanNames(SpeciesId species)
        {
            switch (species)
            {
                case SpeciesId.Terrans:
                    return CombineNames(JoinArrays(LoungeNames.TerranMaleFirst, LoungeNames.TerranFemaleFirst),
                        LoungeNames.TerranSurnames);
                case SpeciesId.Vossk:
                    return CombineNames(LoungeNames.VosskFirst, LoungeNames.VosskSurnames);
                case SpeciesId.Nivelians:
                    return CombineNames(LoungeNames.NivelianFirst, LoungeNames.NivelianSurnames);
                case SpeciesId.Grey:
                    return LoungeNames.GreyFirst;
                case SpeciesId.Octopod:
                    return CombineNames(LoungeNames.MultipodFirst, LoungeNames.MultipodSurnames);
                case SpeciesId.Bobolian:
                    return CombineNames(LoungeNames.BobolianFirst, LoungeNames.BobolianSurnames);
                case SpeciesId.Cyborgs:
                    return LoungeNames.CyborgFirst;
                case SpeciesId.Leonid:
                    return LeonidWingmanNames;
                case SpeciesId.Voids:
                    return VoidsWingmanNames;
                case SpeciesId.Ceti:
                    return CetiWingmanNames;
                case SpeciesId.Occular:
                    return OccularWingmanNames;
                case SpeciesId.OldOnes:
                    return OldOnesWingmanNames;
                default:
                    return new string[0];
            }
        }

        private static string[] JoinArrays(string[] a, string[] b)
        {
            string[] joined = new string[a.Length + b.Length];
            for (int i = 0; i < a.Length; i++)
            {
                joined[i] = a[i];
            }
            for (int i = 0; i < b.Length; i++)
            {
                joined[a.Length + i] = b[i];
            }
            return joined;
        }

        private static string[] CombineNames(string[] first, string[] surnames)
        {
            string[] names = new string[first.Length * surnames.Length];
            int n = 0;
            for (int i = 0; i < first.Length; i++)
            {
                for (int j = 0; j < surnames.Length; j++)
                {
                    names[n++] = first[i] + " " + surnames[j];
                }
            }
            return names;
        }

        // Plain Groundfire-side wingman names for the five races with
        // no GoF2 name pool. Not GoF2-sourced, not lore — just
        // plausible names in each race's flavour, so GenerateName has
        // something to pick from.
        private static readonly string[] LeonidWingmanNames = new string[]
        {
            "Aldric Mane", "Bram Roar", "Cassia Prowl", "Dmitri Fang",
            "Elowen Whisker", "Fergus Talon", "Greta Pounce", "Henrik Stripe",
            "Isolde Claw", "Jasper Mane", "Kira Roar", "Lars Prowl"
        };

        private static readonly string[] VoidsWingmanNames = new string[]
        {
            "Nyx Hollow", "Mira Shade", "Kael Rift", "Sable Wraith",
            "Orin Null", "Lyra Umbra", "Dax Nether", "Iris Gloom",
            "Thane Eclipse", "Wren Abyss", "Zara Dark", "Nox Veil"
        };

        private static readonly string[] CetiWingmanNames = new string[]
        {
            "Marin Tide", "Coral Finn", "Dorian Wave", "Selene Deep",
            "Triton Bay", "Nerissa Reef", "Caspian Shore", "Delphine Current",
            "Marina Swell", "Orca Blue", "Pearl Lagoon", "Sailor Cove"
        };

        private static readonly string[] OccularWingmanNames = new string[]
        {
            "Iris Lens", "Owen Sight", "Vera Focus", "Felix Gaze",
            "Clara Vision", "Hugo Scope", "Mona Optic", "Rex Behold",
            "Lena Watch", "Otto Peer", "Sana See", "Victor Look"
        };

        private static readonly string[] OldOnesWingmanNames = new string[]
        {
            "Aldous Prime", "Elena Elder", "Mordecai Ancient", "Sybil Old",
            "Thaddeus First", "Agatha Dawn", "Cornelius Age", "Mabel Origin",
            "Silas Before", "Ursula Early", "Nathaniel Alpha", "Prudence Omega"
        };
    }
}
