using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Story manager (W4, DESIGN.md §6 + §10). The 6-mission chain reusing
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

        /// <summary>§10 API: story missions completed, 0–6.</summary>
        public int StoryStep { get; private set; }

        public bool IsStoryComplete { get { return StoryStep >= 6; } }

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
            if (step < 1 || step > 6)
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
            if (StoryStep >= 6)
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
        /// ending on step 6).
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

            if (step >= 6)
            {
                PlayEnding();
                return;
            }

            string[] lines = StepCompleteLines(step);
            if (DialogueUI.Instance != null && lines != null && lines.Length > 0)
            {
                DialogueUI.Instance.ShowDialogue(StepCompleteSpeaker(step), lines,
                    delegate { StartStoryMission(step + 1); });
            }
            else
            {
                StartStoryMission(step + 1);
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
                "Keith T. Maxwell. Good — you're here. I'm Mara, I run the Dusthaven hangar — Midorian Confederation's last fuel stop out here.",
                "Five years since the supernova mission, and Carla lets you out of the house? She must know you're never really retired. You're on loan to the frontier, Keith. The Iron Convoy is our lifeline — water and parts between the three towns. And the Rustjackals keep hitting it.",
                "Their leader calls himself Vex. Runs with the pirate gangs out of the Neox Sector — Gr'Gath style. The council is hiring couriers to fight back, and your name came up.",
                "First job's simple: four Food Rations to Iron Flats. Don't get shot. Welcome to the Dustlands, Keith.",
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

        /// <summary>§10 API. Ending beat on mission 6: +1000 cr bonus.</summary>
        public void PlayEnding()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                gameManager.AddCredits(1000);
            }
            string[] lines = new string[]
            {
                "The convoy made it to Rustport. Every last crate. You did that, Keith.",
                "Vex is running — not dead, just driven off. The Void rift collapsed when their raiders broke, and the Manticore Mercenaries arrived in time to collect the bounty on him.",
                "Captain Sable sends her regards — her Leonid gunner and the Cyborg twins both say you're hired any time. The council paid your bonus: 1,000 credits.",
                "A Bobolian patron in Rustport is buying the hangar a round, and the Ceti and Occular traders are already arguing over salvage rights. As for the Old Ones cache Kess's relay pointed at… that's another story.",
                "— To be continued… —",
            };
            if (DialogueUI.Instance != null)
            {
                DialogueUI.Instance.ShowDialogue("MARA", lines, null);
            }
            if (HUD.Instance != null)
            {
                HUD.Instance.ShowMessage("Story complete! Bonus +1000 cr — To be continued…", 6f);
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
                    "Ha! One of mine down, courier? The Rustjackals own these roads.",
                    "The Gr'Gath taught us everything we know. Keep driving, Maxwell. I'll be waiting.",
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
                    "The Last Convoy, Maxwell? Cute name. Shame it'll be your last run.",
                    "That cargo is mine now — and the Voids are riding with me. Their wormholes open wherever I point. Come and take it back — if you can.",
                }, null);
            }
        }

        /// <summary>Save restore: set the completed-step count without dialogue.</summary>
        public void SetStoryStepForLoad(int step)
        {
            StoryStep = Mathf.Clamp(step, 0, 6);
        }

        private void ShowStepIntroDialogue(int step)
        {
            if (DialogueUI.Instance == null)
            {
                return;
            }
            switch (step)
            {
                case 2:
                    DialogueUI.Instance.ShowDialogue("MARA", new string[]
                    {
                        "Ambush on the Iron Flats road — three raiders, and they knew you were coming.",
                        "Vex is testing you. Pirates, the lot of them — Rustjackals, flying Gr'Gath colors. Send them back in pieces.",
                    }, null);
                    break;
                case 3:
                    DialogueUI.Instance.ShowDialogue("MARA", new string[]
                    {
                        "There's an old relay out in the dust, south-west. Scan it — a Grey informant named Kess says the raiders left a frequency list on it.",
                        "Greys hear everything in the lounges. That list tells us where their camp is. Don't get spotted.",
                    }, null);
                    break;
                case 4:
                    DialogueUI.Instance.ShowDialogue("MARA", new string[]
                    {
                        "Six Machine Parts to Rustport. No questions asked — they're Deep Science escort guns for the convoy, arranged by an Octopod broker named Orrux.",
                        "Keep your head down and your cargo covered. Deep Science gear draws eyes — and not the friendly kind.",
                    }, null);
                    break;
                case 5:
                    DialogueUI.Instance.ShowDialogue("VEX", new string[]
                    {
                        "Iron Flats thinks it can hide behind you, courier? I'm coming for the whole town.",
                        "Five of my best are already on the road — and the Black Guard's dark-matter guns are riding with them. Let's see how long you last.",
                    }, null);
                    break;
                case 6:
                    DialogueUI.Instance.ShowDialogue("MARA", new string[]
                    {
                        "Last run, Keith. Eight Med Kits, Dusthaven to Rustport — the convoy rolls behind you.",
                        "Vex won't let this one go easy. Whatever happens on that road… finish it.",
                    }, null);
                    break;
                default:
                    break;
            }
        }

        /// <summary>
        /// Who speaks the step-complete lines. Steps 3 and 4 hand the
        /// radio to the mission's contact: Kess, the Grey informant,
        /// and Orrux, the Octopod broker. Every other step is Mara.
        /// </summary>
        private string StepCompleteSpeaker(int step)
        {
            switch (step)
            {
                case 3: return "KESS";
                case 4: return "ORRUX";
                default: return "MARA";
            }
        }

        private string[] StepCompleteLines(int step)
        {
            switch (step)
            {
                case 1:
                    return new string[]
                    {
                        "First run, done clean. Iron Flats got its rations — the convoy crews are already talking about you.",
                        "The Midorian council noticed too. Keep this up and the frontier owes you more than thanks.",
                        "But the road back won't be quiet. Stay sharp, Keith.",
                    };
                case 2:
                    return new string[]
                    {
                        "Three raiders down. Vex heard about it — he's furious, which means you're doing it right.",
                        "The pirate gangs won't forget it either. Now: that relay. I need to know where they're camped.",
                    };
                case 3:
                    return new string[]
                    {
                        "Frequency list, decrypted. The Rustjackal camp is out past the relay — and they're moving parts through Iron Flats.",
                        "One more thing, courier: buried in their chatter, a Black Guard channel. Covert Nivelian splinter group, dark-matter guns. Whatever Vex is planning, they are backing it.",
                        "Deep Science will want this data. Tell Mara I said hello — and that my fee just went up.",
                    };
                case 4:
                    return new string[]
                    {
                        "Parts delivered, no questions asked. The escort guns are armed — the convoy finally has teeth.",
                        "Deep Science builds fine weapons, courier. If the Federation ever stops paying you, my brokerage pays better. Remember the name Orrux.",
                        "Vex knows the convoy is armed now. He's moving on Iron Flats itself.",
                    };
                case 5:
                    return new string[]
                    {
                        "Iron Flats is still standing because of you. Five raiders, and the town didn't lose a single soul.",
                        "The Nivelian Republic's envoy sent word — the Black Guard are rogues, disavowed. The Republic doesn't back Vex, whatever his guns say.",
                        "One run left. The Last Convoy. Make it count.",
                    };
                default:
                    return null;
            }
        }
    }
}
