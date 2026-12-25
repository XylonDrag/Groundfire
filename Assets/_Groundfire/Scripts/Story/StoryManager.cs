using System;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Story manager (W4, DESIGN.md §6 + §10). Build #422 (Jesse):
    /// every storyline mission updated to the new storyline — Void
    /// incursions on home planets, every planet calling for help,
    /// the dragon apocalypse; every dialogue line is voiced
    /// (DialogueUI). The 6-mission chain reusing
    /// MissionManager templates: Keith T. Maxwell (the user, same
    /// as Galaxy on Fire 2 — renamed from Rook, build #418),
    /// the Iron Convoy, the Rustjackals,
    /// Vex, Mara. Sequential unlock — the next mission starts when the
    /// previous one completes (completion dialogue first).
    ///
    /// StoryStep = number of story missions completed (0–6). The current
    /// mission is StoryStep + 1. Save/load: StoryStep is restored with
    /// SetStoryStepForLoad(int) by W3 SaveSystem / GameManager.
    ///
    /// Rewards use GameManager.AddReputation(int) (W1 provides it —
    /// verified against the on-disk GameManager.cs).
    /// </summary>
    public class StoryManager : MonoBehaviour
    {
        private static StoryManager instance;
        public static StoryManager Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("StoryManager");
                    instance = go.AddComponent<StoryManager>();
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }

        /// <summary>§10 API: story missions completed, 0–7.</summary>
        public int StoryStep { get; private set; }

        public bool IsStoryComplete { get { return StoryStep >= StoryCampaign.LastStep; } }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            StoryStep = 0;
            // 2026-11-29 (factions): subscribe the standing store to
            // the save events now — ApplySaveData touches this instance
            // before it fires OnApplySaveData, so the subscription is
            // always in place for both save directions.
            FactionStanding.EnsureSubscribed();
        }

        /// <summary>§10 API.</summary>
        public bool IsStoryMission(string id)
        {
            return !string.IsNullOrEmpty(id) && id.StartsWith("story_");
        }

        /// <summary>
        /// Story template factory (static so MissionManager / save restore
        /// can rebuild story titles without an instance). Step 6 is a
        /// Delivery with a second bounty phase (see MissionData).
        /// </summary>
        public static MissionTemplate BuildStoryTemplate(int step)
        {
            if (StoryCampaign.IsCampaignStep(step))
            {
                return StoryCampaign.BuildTemplate(step);
            }
            switch (step)
            {
                case 1:
                    return new MissionTemplate("story_1", MissionType.Delivery,
                        TownId.Dusthaven, TownId.IronFlats, CommodityId.Rations, 4,
                        MissionManager.ApplyReputationMultiplier(150 + 20 * 4),
                        WorldData.TownPos(TownId.IronFlats), true, 1);
                case 2:
                    return new MissionTemplate("story_2", MissionType.Bounty,
                        TownId.IronFlats, TownId.IronFlats, CommodityId.Scrap, 3,
                        MissionManager.ApplyReputationMultiplier(200 + 150 * 3),
                        new Vector3(400f, 0f, -300f), true, 2);
                case 3:
                    // 2026-12-02 (build 32, Jesse — "Where is the
                    // old relay?"): (-100, -700) was the STALE
                    // shoreline point — MissionManager moved
                    // ScanPoints[0] to (-100, -640) on 2026-11-29
                    // because (-100, -700) sits exactly on ShoreZ,
                    // but this template never followed, so the
                    // story relay and the board relay were two
                    // different spots 60 m apart. Now the one relay.
                    // (Already-active story_3 missions keep their
                    // saved targetPos — the markers + travel in
                    // this build still find that point.)
                    return new MissionTemplate("story_3", MissionType.Scan,
                        TownId.IronFlats, TownId.IronFlats, CommodityId.Scrap, 1,
                        MissionManager.ApplyReputationMultiplier(250),
                        new Vector3(-100f, 0f, -640f), true, 3);
                case 4:
                    return new MissionTemplate("story_4", MissionType.Delivery,
                        TownId.IronFlats, TownId.Rustport, CommodityId.MachineParts, 6,
                        MissionManager.ApplyReputationMultiplier(150 + 20 * 6),
                        WorldData.TownPos(TownId.Rustport), true, 4);
                case 5:
                    return new MissionTemplate("story_5", MissionType.Bounty,
                        TownId.IronFlats, TownId.IronFlats, CommodityId.Scrap, 5,
                        MissionManager.ApplyReputationMultiplier(200 + 150 * 5),
                        WorldData.TownPos(TownId.IronFlats), true, 5);
                case 6:
                    MissionTemplate step6 = new MissionTemplate("story_6", MissionType.Delivery,
                        TownId.Dusthaven, TownId.Rustport, CommodityId.MedKits, 8,
                        MissionManager.ApplyReputationMultiplier(150 + 20 * 8),
                        WorldData.TownPos(TownId.Rustport), true, 6);
                    step6.hasSecondPhase = true;
                    step6.secondTarget = 1;
                    step6.secondPhaseLabel = "Destroy Vex's raider";
                    // Phase-2 ambush point: raider spawn on the road (§6 gives
                    // no coordinates — see DEVIATIONS.md). targetPos stays
                    // Rustport for the delivery phase.
                    step6.secondPhasePos = new Vector3(300f, 0f, 100f);
                    return step6;
                case 7:
                    // Build #520 (Jesse 2026-12-24): after The Last
                    // Convoy, Vex returns in the purple Flying Car
                    // with 10 Void Wingmen. DestroyPirates runtime
                    // spawns/counts the 11 hostile ships (see
                    // MissionManager.StartSpaceMission story case).
                    return new MissionTemplate("story_7",
                        MissionType.DestroyPirates,
                        TownId.Rustport, TownId.Rustport,
                        CommodityId.Scrap, 11,
                        50000, // Jesse: enough to buy a new ship
                        new Vector3(300f, 120f, 100f), true, 7);
                default:
                    return null;
            }
        }

        /// <summary>
        /// §10 API. Starts step N (only the next uncompleted step). Shows
        /// the step's opening dialogue, then the mission is live.
        /// </summary>
        public void StartStoryMission(int step)
        {
            if (step < 1 || step > StoryCampaign.LastStep)
            {
                return;
            }
            if (step != StoryStep + 1)
            {
                return;
            }
            MissionTemplate template = BuildStoryTemplate(step);
            if (template == null || MissionManager.Instance == null)
            {
                return;
            }
            if (!MissionManager.Instance.AcceptMission(template))
            {
                // Mission log full — the story waits until the player
                // finishes or abandons a mission, then retries via
                // RetryPendingStep (called by MissionManager on every
                // completion/abandon). Pre-flight fix (P1-7): the old
                // comment claimed OnStoryMissionComplete chained the
                // retry, but that only fires when a story mission
                // completes — a never-started step could never retry.
                return;
            }
            ShowStepIntroDialogue(step);
        }

        /// <summary>
        /// Retries the pending story step after a mission slot frees up.
        /// Safe to call any time: StartStoryMission guards the step, and
        /// AcceptMission rejects duplicates, so this is a no-op when the
        /// step is already active or the log is still full.
        /// </summary>
        public void RetryPendingStep()
        {
            if (StoryStep >= StoryCampaign.LastStep)
            {
                return;
            }
            StartStoryMission(StoryStep + 1);
        }

        /// <summary>
        /// §10 API. Called by MissionManager when a story mission completes.
        /// Advances StoryStep, autosaves (dedicated autosave file only —
        /// never a manual slot, see item 5 note below), plays the
        /// completion dialogue, then starts the next mission (or the
        /// ending on step 7).
        /// </summary>
        public void OnStoryMissionComplete(int step)
        {
            if (step != StoryStep + 1)
            {
                return;
            }
            StoryStep = step;

            // 2026-11-29 (factions): the step's standing rewards land
            // before the save, so they are in the saved game.
            FactionStanding.ApplyStoryRewards(step);

            // 2026-11-30 (cluster C, item 5): AUTOSAVE, never SaveGame.
            // SaveGame writes the full live state to the ACTIVE manual
            // slot — Jesse plays on slot 3 (his 10-billion-credit save),
            // so every story-mission completion was overwriting it with
            // his current state. AutosaveGame writes the same full state
            // to the dedicated autosave file only (never slots 1–15),
            // so story progress survives CONTINUE and the death reload
            // without ever touching a manual slot.
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                gameManager.AutosaveGame();
            }

            if (step >= StoryCampaign.LastStep)
            {
                // The final character exchange plays before the
                // ending beat.
                MissionDialogue.CampaignComplete(step,
                    delegate { PlayEnding(); });
                return;
            }

            string[] lines = StepCompleteLines(step);
            Action next = delegate { StartStoryMission(step + 1); };
            Action afterExchange = delegate
            {
                if (DialogueUI.Instance != null && lines != null
                    && lines.Length > 0)
                {
                    DialogueUI.Instance.ShowDialogue(
                        StepCompleteSpeaker(step), lines, next);
                }
                else
                {
                    next();
                }
            };
            if (StoryCampaign.IsCampaignStep(step))
            {
                // Every campaign mission closes with the
                // character and the hero speaking back-and-forth.
                MissionDialogue.CampaignComplete(step, afterExchange);
            }
            else
            {
                afterExchange();
            }
        }

        /// <summary>
        /// §10 API. Intro beat on a new game; chains into mission 1.
        /// The Dustlands are a Midorian Confederation frontier
        /// protectorate and Keith T. Maxwell — five years after the
        /// supernova mission, married to Carla for five years,
        /// off on new adventures (build #418, Jesse) — is on
        /// loan to the frontier: the story's faction frame.
        /// </summary>
        public void PlayIntro()
        {
            // 2026-11-29 (factions): a new game resets all faction
            // standing to neutral, mirroring StartNewGame resetting
            // the global Reputation.
            FactionStanding.ResetAll();
            string[] lines = new string[]
            {
                "Keith T. Maxwell. Good — you're here. I'm Mara, I run the Dusthaven hangar — the Midorian Confederation's last fuel stop out here, and right now every planet in the known universe is calling for help.",
                "Five years since the supernova mission, five years married to Carla, and the Void terror that first came through the wormholes is coming back — not just in space this time. Their incursions are falling on people's home planets, ground, air and space, whatever it takes to wipe out every single planet.",
                "The Iron Convoy is our lifeline — water, rations and parts between the three towns — and the Rustjackals keep hitting it while the Voids tear holes in our sky. Their leader calls himself Vex, and he's riding the chaos.",
                "First job's simple, and it matters: four Food Rations to Iron Flats, before the next incursion cuts the road. Don't get shot. Welcome back to the war, Keith.",
            };
            if (DialogueUI.Instance != null)
            {
                DialogueUI.Instance.ShowDialogue("MARA", lines,
                    delegate { StartStoryMission(1); });
            }
            else
            {
                StartStoryMission(1);
            }
        }

        /// <summary>Ending beat on the final campaign mission: +250,000 cr bonus.</summary>
        public void PlayEnding()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                gameManager.AddCredits(250000);
            }
            string[] lines = new string[]
            {
                "The City Destroyer Prime is broken, Keith. Every section of the long story, every world that called for help — you answered all of them.",
                "The Void Dragon is dead, the Black Hole is quiet, the incursions have stopped, and every faction in the galaxy owes you its home.",
                "The council paid out: 250,000 credits. Captain Sable and the Manticore Mercenaries send their regards — the legend of Keith T. Maxwell just got a whole lot longer.",
                "Carla called while you were out. She said to tell you: come home safe. This time, everybody else is already saved.",
                "— THE END —",
            };
            if (DialogueUI.Instance != null)
            {
                DialogueUI.Instance.ShowDialogue("MARA", lines, null);
            }
            if (HUD.Instance != null)
            {
                HUD.Instance.ShowMessage("Story complete! Bonus +250,000 cr", 6f);
            }
        }

        /// <summary>§6 step 2: Vex taunts Keith after the first raider kill.</summary>
        public void OnBountyFirstKill(int step)
        {
            if (step != 2)
            {
                return;
            }
            if (DialogueUI.Instance != null)
            {
                DialogueUI.Instance.ShowDialogue("VEX", new string[]
                {
                "Ha! One of mine down, courier? The Rustjackals own these roads — what's left of them after your Void friends drop out of the sky.",
                "Keep driving, Maxwell. When the dragon comes for every planet in the universe, I'll be the one still standing. I'll be waiting.",
            }, null);
            }
        }

        /// <summary>§6 step 6: Vex springs the ambush when the delivery lands.</summary>
        public void OnStepSixAmbush()
        {
            // W6 integration fix: the ambush used to be dialogue only —
            // Vex was never spawned, so the second phase ("Destroy Vex's
            // raider") could never complete. Spawn him at the story
            // ambush point (300, 100), the same point the mission template
            // and the save-restore path use for the phase-2 objective.
            if (RaiderSpawner.Instance != null)
            {
                RaiderSpawner.Instance.SpawnVex(new Vector3(300f, 0f, 100f));
            }
            if (DialogueUI.Instance != null)
            {
                DialogueUI.Instance.ShowDialogue("VEX", new string[]
                {
                "The Last Convoy, Maxwell? Cute name. Shame it'll be your last run — the Voids are riding with me now.",
                "Their wormholes open wherever I point, and that cargo is mine. Ground, air, space — come and take it back, if you can.",
            }, null);
            }
        }

        /// <summary>Save restore: set the completed-step count without dialogue.</summary>
        public void SetStoryStepForLoad(int step)
        {
            StoryStep = Mathf.Clamp(step, 0, StoryCampaign.LastStep);
            // Build #520: saves that finished The Last Convoy
            // before step 7 existed pick the Vex battle up on
            // load (missions are restored before this call).
            // AcceptMission rejects duplicates, so a save with
            // story_7 already active is untouched.
            if (StoryStep == 6
                || (StoryStep >= 7
                    && StoryStep < StoryCampaign.LastStep))
            {
                // Old saves that finished Vex (step 7) before the
                // campaign existed pick step 8 up on load; a save
                // with the campaign mission already active is
                // untouched (AcceptMission rejects duplicates).
                RetryPendingStep();
            }
        }

        /// <summary>Build #522: replay intro (same dialogue).</summary>
        public void ShowReplayIntroDialogue(int step)
        {
            ShowStepIntroDialogue(step);
        }

        private void ShowStepIntroDialogue(int step)
        {
            if (StoryCampaign.IsCampaignStep(step))
            {
                if (StoryCampaign.SlotOfStep(step) == 0
                    && DialogueUI.Instance != null)
                {
                    DialogueUI.Instance.ShowDialogue(
                        StoryCampaign.ContactForStep(step).ToUpper(),
                        new string[]
                        {
                            "Keith, the next chapter is "
                                + StoryCampaign.SectionNames[
                                    StoryCampaign.SectionOfStep(step)]
                                + " — " + StoryCampaign.MissionsInSection(
                                    StoryCampaign.SectionOfStep(step))
                                + " missions, every one of them "
                                + "across the galaxy.",
                            StoryCampaign.DescriptionForStep(step),
                        }, null);
                }
                else if (HUD.Instance != null)
                {
                    HUD.Instance.ShowMessage("Story: "
                        + StoryCampaign.TitleForStep(step)
                        + " - travel to "
                        + GalaxyTravel.DisplayName(
                            StoryCampaign.LegWorld(step, 0))
                        + " first (Galaxy Map / Khador Drive).", 6f);
                }
                MissionDialogue.CampaignOpening(step);
                return;
            }
            if (DialogueUI.Instance == null)
            {
                return;
            }
            switch (step)
            {
                case 1:
                    DialogueUI.Instance.ShowDialogue("MARA", new string[]
                    {
                "First job's simple, and it matters: four Food Rations to Iron Flats, before the next incursion cuts the road. Don't get shot. Welcome back to the war, Keith.",
            }, null);
                    break;
                case 2:
                    DialogueUI.Instance.ShowDialogue("MARA", new string[]
                    {
                "Ambush on the Iron Flats road — three raiders, and they knew you were coming. With Void incursions hitting home planets, Vex thinks nobody will answer a distress call out here.",
                "Prove him wrong. Pirates, the lot of them — Rustjackals, flying Gr'Gath colors. Send them back in pieces.",
            }, null);
                    break;
                case 3:
                    DialogueUI.Instance.ShowDialogue("MARA", new string[]
                    {
                "There's an old relay out in the dust, south-west. Scan it — a Grey informant named Kess says the raiders left a frequency list on it, and it may carry the wormhole pattern the incursions are using.",
                "Greys hear everything in the lounges. That list tells us where their camp is, and maybe where the next hole in the sky opens. Don't get spotted.",
            }, null);
                    break;
                case 4:
                    DialogueUI.Instance.ShowDialogue("MARA", new string[]
                    {
                "Six Machine Parts to Rustport. No questions asked — they're Deep Science escort guns for the convoy, arranged by an Octopod broker named Orrux. If the Voids come for the towns, the convoy has to be able to shoot back.",
                "Keep your head down and your cargo covered. Deep Science gear draws eyes — and not the friendly kind.",
            }, null);
                    break;
                case 5:
                    DialogueUI.Instance.ShowDialogue("VEX", new string[]
                    {
                "Iron Flats thinks it can hide behind you, courier? I'm coming for the whole town, and the sky itself is on my side now.",
                "Five of my best are already on the road — and the Black Guard's dark-matter guns are riding with them. Let's see how long you last when the wormhole opens.",
            }, null);
                    break;
                case 6:
                    DialogueUI.Instance.ShowDialogue("MARA", new string[]
                    {
                "Last run, Keith. Eight Med Kits, Dusthaven to Rustport — the convoy rolls behind you, and every town on the road is calling for help at once.",
                "Vex won't let this one go easy, and neither will the Voids. Whatever happens on that road… finish it.",
            }, null);
                    break;
                case 7:
                    DialogueUI.Instance.ShowDialogue("VEX", new string[]
                    {
                        "Miss me, Maxwell? The convoy was never the prize — you were. Nice car, isn't it? Purple suits a Void king.",
                        "Ten Void Wingmen ride with me now. Come finish this — if your little convoy can spare you.",
                    }, null);
                    break;
                default:
                    break;
            }
            MissionDialogue.HeroStoryReply(step);
        }

        /// <summary>
        /// Who speaks the step-complete lines. Steps 3 and 4 hand the
        /// radio to the mission's contact: Kess, the Grey informant,
        /// and Orrux, the Octopod broker. Every other step is Mara.
        /// </summary>
        private string StepCompleteSpeaker(int step)
        {
            if (StoryCampaign.IsCampaignStep(step))
            {
                return StoryCampaign.ContactForStep(step).ToUpper();
            }
            switch (step)
            {
                case 3: return "KESS";
                case 4: return "ORRUX";
                default: return "MARA";
            }
        }

        private string[] StepCompleteLines(int step)
        {
            if (StoryCampaign.IsCampaignStep(step))
            {
                if (StoryCampaign.IsSectionFinale(step))
                {
                    return new string[]
                    {
                        StoryCampaign.SectionNames[
                            StoryCampaign.SectionOfStep(step)]
                            + " is complete, Keith — all "
                            + StoryCampaign.MissionsInSection(
                                StoryCampaign.SectionOfStep(step))
                            + " missions.",
                        "The galaxy is still calling. The next chapter "
                            + "starts now.",
                    };
                }
                return null;
            }
            switch (step)
            {
                case 1:
                    return new string[]
                    {
                "First run, done clean. Iron Flats got its rations — the convoy crews are already talking about you, and so is every hangar that heard the distress calls.",
                "The Midorian council noticed too. Keep this up and the frontier owes you more than thanks.",
                "But the road back won't be quiet. Raiders below, wormholes above. Stay sharp, Keith.",
            };
                case 2:
                    return new string[]
                    {
                "Three raiders down. Vex heard about it — he's furious, which means you're doing it right.",
                "The pirate gangs won't forget it either. Now: that relay. I need to know where they're camped, and what they know about the incursions.",
            };
                case 3:
                    return new string[]
                    {
                "Frequency list, decrypted. The Rustjackal camp is out past the relay — and buried in their chatter, a wormhole cadence. The incursions are not random, courier. Something is aiming them at home planets.",
                "One more thing: a Black Guard channel, covert Nivelian splinter group, dark-matter guns. Whatever Vex is planning, they are backing it — and the Voids are letting them.",
                "Deep Science will want this data. Tell Mara I said hello — and that my fee just went up.",
            };
                case 4:
                    return new string[]
                    {
                "Parts delivered, no questions asked. The escort guns are armed — the convoy finally has teeth, against raiders and Void alike.",
                "Deep Science builds fine weapons, courier. If the Federation ever stops paying you, my brokerage pays better. Remember the name Orrux.",
                "Vex knows the convoy is armed now. He's moving on Iron Flats itself — watch the sky over that town.",
            };
                case 5:
                    return new string[]
                    {
                "Iron Flats is still standing because of you. Five raiders, a town that didn't lose a single soul, and a sky that stayed closed — this time.",
                "The Nivelian Republic's envoy sent word — the Black Guard are rogues, disavowed. The Republic doesn't back Vex, whatever his guns say. Every faction is too busy answering its own planets' calls for help.",
                "One run left. The Last Convoy. Make it count, Keith.",
            };
                case 6:
                    return new string[]
                    {
                        "The convoy made it, Keith — every crate. But Vex slipped away in a purple Flying Car, and Mara's scopes count ten Void ships forming up on him over the Rustport road.",
                        "He's calling you out by name. Finish him and his Void Wingmen, and the Rustjackals are done. The council put 50,000 credits on it — enough to buy yourself a new ship, Keith.",
                    };
                case 7:
                    return new string[]
                    {
                        "Vex is down — his purple Flying Car and all ten Void Wingmen with him. But the wormholes are still opening over home planets, and every distress call in the galaxy is saying the same thing: the dragon ship is coming.",
                        "The council paid out: 50,000 credits for Vex and his Wingmen. Go buy yourself a new ship, Keith. Then we start the real campaign: nine chapters of the long story, 25 missions in every one and 150 in The New Adventure, across every known world — ending with the Void Dragon and whatever is coming through that Black Hole.",
                        "Carla called while you were out. She said to tell you: come home safe, then go save everybody else. Every planet is calling your name, Keith.",
                    };
                default:
                    return null;
            }
        }
    }
}
