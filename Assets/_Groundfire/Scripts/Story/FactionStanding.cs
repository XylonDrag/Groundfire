// FactionStanding.cs — Groundfire (2026-11-29, Jesse).
// Per-faction reputation: one int per FactionId, -100..+100, 0 =
// neutral. Simple by design — no ranks, no thresholds, no shop
// gating. It is saved (additive SaveData.factionStanding, written /
// read through GameManager's OnBuildSaveData / OnApplySaveData events
// — this file never edits GameManager) and reset on a new game
// (StoryManager.PlayIntro calls ResetAll, mirroring StartNewGame
// resetting the global Reputation).
//
// Deltas (recorded in FactionData's story beats):
//   - Story step completes: ApplyStoryRewards(step) — Midorian
//     +10/+5 per step, plus the step's faction shifts (Pirates -5,
//     Deep Science +5, Black Guard -5/-10, Nivelian +5, Manticore
//     +10, Voids -10).
//   - Destroying a NEUTRAL NPC (still neutral at death — a provoked
//     NPC killed in self-defence costs nothing, same rule as the
//     police trigger): -3 with that NPC's faction, unless the player
//     is driving the police car (suppressed, same as the police
//     trigger). Applied by NpcSpawner.OnNpcDestroyed.
//   - Destroying a hostile raider (Pirate / Void / Black Guard):
//     +2 Midorian (you defended the frontier).
//   - Destroying a police car: -5 Midorian.
// Standing never pays credits, scrap, or mission credit — the
// "no rewards for killing NPCs" rule (NpcAI header) stands; this is
// reputation only.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public static class FactionStanding
    {
        public const int MinStanding = -100;
        public const int MaxStanding = 100;

        /// <summary>Destroying a neutral NPC of a faction.</summary>
        public const int NeutralDestroyedDelta = -3;
        /// <summary>Destroying a hostile raider (Pirate/Void/Black Guard).</summary>
        public const int RaiderDestroyedMidorianDelta = 2;
        /// <summary>Destroying a Midorian police car.</summary>
        public const int PoliceDestroyedMidorianDelta = -5;

        // Build #416 (Jesse 2026-12-19): restore faction status
        // GoF2-style. Destroying a faction's enemies restores
        // it: a beneficiary below neutral gains at least this
        // much per enemy kill. Occasionally a hangar diplomat
        // offers a bribe to restore the worst negative faction
        // to neutral. Rates are Jewel's calls (GoF2 publishes
        // none).
        /// <summary>Minimum gain per enemy kill while the
        /// beneficiary faction is below neutral.</summary>
        public const int RestoreKillDelta = 4;
        /// <summary>Share of hangars (per day) where a diplomat
        /// bribe offer appears, percent.</summary>
        public const int BribeChancePercent = 35;
        /// <summary>Bribe price per point below neutral.</summary>
        public const int BribeCreditsPerPoint = 250;
        /// <summary>Minimum bribe price.</summary>
        public const int BribeMinCredits = 1000;

        private static int[] standing = new int[FactionData.FactionCount];
        private static bool subscribed;

        /// <summary>
        /// Idempotent. Called by StoryManager.Awake (StoryManager is
        /// touched by ApplySaveData before OnApplySaveData fires, and
        /// by BuildSaveData before OnBuildSaveData fires, so the
        /// subscription is always in place for both save directions)
        /// and by every public accessor as a backstop.
        /// </summary>
        public static void EnsureSubscribed()
        {
            if (subscribed)
            {
                return;
            }
            subscribed = true;
            GameManager.OnBuildSaveData += OnBuildSaveData;
            GameManager.OnApplySaveData += OnApplySaveData;
        }

        public static int Get(FactionId faction)
        {
            EnsureSubscribed();
            return standing[(int)faction];
        }

        public static void Add(FactionId faction, int amount)
        {
            EnsureSubscribed();
            int i = (int)faction;
            FactionData.FactionStatus before =
                FactionData.StatusOf(standing[i]);
            standing[i] = Mathf.Clamp(standing[i] + amount, MinStanding, MaxStanding);
            FactionData.FactionStatus after =
                FactionData.StatusOf(standing[i]);
            // Build #415 (Jesse): tell the player when a faction's
            // status band changes — Allied/Friendly defend you,
            // Hostile attacks on sight (GoF2-style).
            if (after != before && HUD.Instance != null)
            {
                HUD.Instance.ShowMessage(
                    FactionData.FactionName(faction) + ": "
                    + FactionData.StatusName(after)
                    + " (" + standing[i] + ")", 4f);
            }
        }

        /// <summary>
        /// Build #415 (Jesse 2026-12-19): standing for destroying
        /// a vehicle of `victim`. Neutral/provoked: victim -4,
        /// its rival +4, its other enemies +1 — destroy enough
        /// Terrans and the Vossk become your allies while the
        /// Terrans turn hostile (and vice versa; same
        /// Nivelian/Midorian). Hostile raider: victim -2, enemies
        /// +1, Midorian +2 total (the frontier-defence reward).
        /// </summary>
        public static void ApplyKillStanding(FactionId victim,
            bool hostileRaider)
        {
            EnsureSubscribed();
            if (hostileRaider)
            {
                Add(victim, FactionData.HostileKillVictimDelta);
                FactionId[] enemies = FactionData.EnemiesOf(victim);
                for (int i = 0; i < enemies.Length; i++)
                {
                    AddRestoration(enemies[i], enemies[i]
                        == FactionId.MidorianConfederation
                        ? RaiderDestroyedMidorianDelta
                        : FactionData.HostileKillEnemyDelta);
                }
                if (System.Array.IndexOf(enemies,
                        FactionId.MidorianConfederation) < 0)
                {
                    AddRestoration(FactionId.MidorianConfederation,
                        RaiderDestroyedMidorianDelta);
                }
                return;
            }
            Add(victim, FactionData.NeutralKillVictimDelta);
            FactionId rival = FactionData.RivalOf(victim);
            AddRestoration(rival, FactionData.NeutralKillRivalDelta);
            FactionId[] foes = FactionData.EnemiesOf(victim);
            for (int i = 0; i < foes.Length; i++)
            {
                if (foes[i] != rival)
                {
                    AddRestoration(foes[i],
                        FactionData.NeutralKillEnemyDelta);
                }
            }
        }

        /// <summary>
        /// Build #416 (Jesse): destroying a faction's enemies
        /// restores its status, GoF2-style — while a beneficiary
        /// faction is below neutral it gains at least
        /// RestoreKillDelta per enemy kill, whatever the base
        /// delta (so a Hostile faction recovers +4 per pirate /
        /// rival kill, not +1). At or above neutral the base
        /// delta applies unchanged.
        /// </summary>
        public static void AddRestoration(FactionId faction,
            int baseDelta)
        {
            int amount = baseDelta;
            if (Get(faction) < 0 && amount < RestoreKillDelta)
            {
                amount = RestoreKillDelta;
            }
            Add(faction, amount);
        }

        /// <summary>
        /// Build #416 (Jesse): the faction a diplomat's bribe
        /// would restore — the lowest standing below neutral.
        /// False when every faction is neutral or better.
        /// </summary>
        public static bool WorstNegativeFaction(
            out FactionId faction, out int standingValue)
        {
            EnsureSubscribed();
            faction = FactionId.TerranFederation;
            standingValue = 0;
            bool found = false;
            for (int i = 0; i < standing.Length; i++)
            {
                if (standing[i] < standingValue)
                {
                    standingValue = standing[i];
                    faction = (FactionId)i;
                    found = true;
                }
            }
            return found;
        }

        /// <summary>Bribe price to restore a faction to neutral
        /// (0 when already neutral or better).</summary>
        public static int BribePrice(FactionId faction)
        {
            int value = Get(faction);
            if (value >= 0)
            {
                return 0;
            }
            return Mathf.Max(BribeMinCredits,
                -value * BribeCreditsPerPoint);
        }

        /// <summary>
        /// Build #416 (Jesse): is a diplomat offering a bribe at
        /// this hangar today? Occasionally, GoF2-style — about
        /// BribeChancePercent of hangars on a given day, stable
        /// for that hangar that day (refreshing the lounge
        /// cannot re-roll; another hangar or another day may
        /// differ). Only while some faction is below neutral.
        /// </summary>
        public static bool BribeOfferedAt(int townId, int dayOfYear)
        {
            FactionId faction;
            int value;
            if (!WorstNegativeFaction(out faction, out value))
            {
                return false;
            }
            int hash = townId * 31 + (int)faction * 7
                + dayOfYear * 101;
            int roll = ((hash % 100) + 100) % 100;
            return roll < BribeChancePercent;
        }

        /// <summary>Restore a faction to neutral (0) — the paid
        /// bribe. Band-change toast rides Add.</summary>
        public static void RestoreToNeutral(FactionId faction)
        {
            int value = Get(faction);
            if (value < 0)
            {
                Add(faction, -value);
            }
        }

        /// <summary>New game: all factions back to neutral.</summary>
        public static void ResetAll()
        {
            EnsureSubscribed();
            for (int i = 0; i < standing.Length; i++)
            {
                standing[i] = 0;
            }
        }

        /// <summary>
        /// Story-step standing rewards. Called by
        /// StoryManager.OnStoryMissionComplete before the save, so the
        /// new standings are in the saved game.
        /// </summary>
        public static void ApplyStoryRewards(int step)
        {
            EnsureSubscribed();
            switch (step)
            {
                case 1:
                    Add(FactionId.MidorianConfederation, 10);
                    break;
                case 2:
                    Add(FactionId.MidorianConfederation, 5);
                    Add(FactionId.Pirates, -5);
                    break;
                case 3:
                    Add(FactionId.DeepScience, 5);
                    Add(FactionId.BlackGuard, -5);
                    break;
                case 4:
                    Add(FactionId.DeepScience, 5);
                    Add(FactionId.MidorianConfederation, 5);
                    break;
                case 5:
                    Add(FactionId.NivelianRepublic, 5);
                    Add(FactionId.BlackGuard, -10);
                    Add(FactionId.MidorianConfederation, 5);
                    break;
                case 6:
                    Add(FactionId.ManticoreMercenaries, 10);
                    Add(FactionId.Voids, -10);
                    Add(FactionId.MidorianConfederation, 10);
                    break;
                default:
                    break;
            }
        }

        private static void OnBuildSaveData(SaveData data)
        {
            if (data == null)
            {
                return;
            }
            data.factionStanding = new List<int>(standing);
        }

        private static void OnApplySaveData(SaveData data)
        {
            if (data == null)
            {
                return;
            }
            if (data.factionStanding == null || data.factionStanding.Count == 0)
            {
                // Old save (pre-factions): all neutral.
                ResetAll();
                return;
            }
            for (int i = 0; i < standing.Length; i++)
            {
                int value = i < data.factionStanding.Count
                    ? data.factionStanding[i] : 0;
                standing[i] = Mathf.Clamp(value, MinStanding, MaxStanding);
            }
        }
    }
}
