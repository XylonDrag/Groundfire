using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>Build #261: the hangar space lounge — the LOUNGE tab of
    /// the garage. One lounge per hangar (all 372 towns, all 16
    /// worlds), 4 agents per lounge, fixed by TownId (see
    /// LoungeAgents.GetRoster). The panel is a row of 4 agent cards
    /// plus a detail area for the selected agent. Portraits come from
    /// GoF3D (small card) and GoF3 Manticore (large detail);
    /// voices come from GoF2's lounge banks. Credit: Fishlabs /
    /// DS Fishlabs, fan-project / non-commercial scope (CreditsUI
    /// "SOURCE GAMES").
    ///
    /// Voice triggers (design §5.6, proposal): entering a hangar's
    /// lounge plays the selected agent's GENERIC greeting; selecting
    /// an agent plays its offer-category line (the text shown in the
    /// detail is that line's transcription); accepting an offer plays
    /// the Confirm bark (male/female by agent gender). The GENERIC
    /// greeting plays only when the town changes, so a purchase
    /// refresh does not re-greet. NURMALSO and GENERIC_NEG are not
    /// wired — the direct-buy flow has no accept/decline dialogue
    /// (open decision 27).
    ///
    /// Wingman note: hiring a wingman here records the hire (and the
    /// remaining time) in the save; wingman flight + countdown is
    /// build #262. The detail area says so, so the player is not
    /// misled.</summary>
    public static class LoungeUI
    {
        private static int selectedIndex;
        private static TownId selectedTown = (TownId)(-1);
        private static TownId greetedTown = (TownId)(-1);
        private static LoungeAgent[] roster;
        // Build #360 (Jesse): Owned / For Sale filter over the
        // agents' offers, like every purchasable hangar list.
        // 0 = All, 1 = Owned (offer item already held),
        // 2 = For Sale (every offer — copies/hires repeat).
        // Reset when the lounge town changes.
        private static int ownershipFilter;
        private static System.Random voiceRng = new System.Random();

        private const int CardPortraitSize = 72;
        private const int DetailPortraitSize = 128;

        /// <summary>Build the whole lounge panel into the garage's
        /// content area. Called from GarageUI.ShowLoungeTab.</summary>
        public static void BuildPanel(Transform contentRoot, TownId town, GarageUI garage)
        {
            LoungeAgents.EnsureSaveHooks();
            if (town != selectedTown)
            {
                selectedIndex = 0;
                ownershipFilter = 0;
                selectedTown = town;
            }
            roster = LoungeAgents.GetRoster(town);
            if (roster == null || roster.Length == 0)
            {
                garage.AddInfoRow("The lounge is empty here.");
                return;
            }
            if (selectedIndex >= roster.Length)
            {
                selectedIndex = 0;
            }

            // Title.
            GameObject titleRow = garage.AddRow(56f);
            garage.CreateText(titleRow.transform,
                "SPACE LOUNGE — " + MissionText.TownName(town),
                22, GarageUI.textColor, TextAnchor.MiddleLeft);

            // Build #360 (Jesse): All / Owned / For Sale chips
            // with counts over this lounge's offers.
            int ownedOffers = 0;
            for (int i = 0; i < roster.Length; i++)
            {
                if (OfferOwned(roster[i])) ownedOffers++;
            }
            string[] filterLabels = new string[]
            {
                "All (" + roster.Length + ")",
                "Owned (" + ownedOffers + ")",
                "For Sale (" + roster.Length + ")"
            };
            GameObject filterRow = garage.AddRow(64f);
            for (int f = 0; f < filterLabels.Length; f++)
            {
                int filter = f;
                Button chip = garage.CreateButton(filterRow.transform,
                    filterLabels[f], 18,
                    f == ownershipFilter ? GarageUI.tabActiveColor : GarageUI.buttonNormal,
                    delegate
                    {
                        ownershipFilter = filter;
                        garage.RefreshTab();
                    });
                LayoutElement chipSize = chip.gameObject.AddComponent<LayoutElement>();
                chipSize.minHeight = 56f;
                chipSize.flexibleWidth = 1f;
            }
            // Keep the detail on a visible agent.
            if (!OfferVisible(roster[selectedIndex]))
            {
                for (int i = 0; i < roster.Length; i++)
                {
                    if (OfferVisible(roster[i]))
                    {
                        selectedIndex = i;
                        break;
                    }
                }
            }
            if (!OfferVisible(roster[selectedIndex]))
            {
                garage.AddInfoRow("No owned offers in this lounge yet — tap All or For Sale.");
                return;
            }

            // Agent cards row.
            GameObject cardRow = garage.AddRow(226f);
            for (int i = 0; i < roster.Length; i++)
            {
                if (!OfferVisible(roster[i]))
                {
                    continue;
                }
                // 2026-12-08 (build #293 — lounge offers): one bad
                // agent must not abort the whole panel. Jesse's Koiss
                // screenshot showed only 2 of 4 cards (card 1 portrait
                // only, no text) and no detail panel at all — the
                // build stopped partway through the card loop, so
                // BuildDetail never ran and the only purchase button
                // never existed. Guard each card and the detail so a
                // failure in one agent still leaves the rest buyable.
                try
                {
                    BuildAgentCard(cardRow.transform, roster[i], i, town, garage);
                }
                catch (System.Exception ex)
                {
                    Debug.LogError("[LoungeUI] Agent card " + i + " failed: " + ex);
                }
            }

            // Detail for the selected agent.
            try
            {
                BuildDetail(town, garage);
            }
            catch (System.Exception ex)
            {
                Debug.LogError("[LoungeUI] Detail panel failed: " + ex);
            }

            // Greeting on entering a hangar's lounge (town change
            // only — a purchase refresh must not re-greet).
            if (town != greetedTown)
            {
                greetedTown = town;
                LoungeAgent selected = roster[selectedIndex];
                AudioManager.PlayLoungeVoice(LoungeAgents.RandomVoiceClip(selected.VoiceRace, "GENERIC", voiceRng));
            }
        }

        private static bool OfferVisible(LoungeAgent agent)
        {
            return ownershipFilter != 1 || OfferOwned(agent);
        }

        // Build #360 (Jesse): an offer counts as Owned when its
        // item is already held — ship in the fleet, weapon /
        // equipment copies owned, commodity in cargo, wingman
        // of that name on the roster. Missions are accepted,
        // not owned, so they never count as Owned.
        private static bool OfferOwned(LoungeAgent agent)
        {
            if (agent == null)
            {
                return false;
            }
            switch (agent.OfferKind)
            {
                case LoungeOfferKind.SpecialShip:
                    return LoungeAgents.IsVehicleOwned(agent.SpecialShipId);
                case LoungeOfferKind.Weapon:
                    return WeaponLoadoutStore.OwnedCount(agent.WeaponId) > 0;
                case LoungeOfferKind.Equipment:
                    return EquipmentLoadoutStore.OwnedCount(agent.EquipmentId) > 0;
                case LoungeOfferKind.Commodity:
                    return EconomyManager.Instance != null
                        && EconomyManager.Instance.GetCargo(agent.Commodity) > 0;
                case LoungeOfferKind.Wingman:
                {
                    List<WingmanSaveData> wingmen = WingmanStore.Roster;
                    if (wingmen == null)
                    {
                        return false;
                    }
                    for (int i = 0; i < wingmen.Count; i++)
                    {
                        if (wingmen[i] != null && wingmen[i].name == agent.Name)
                        {
                            return true;
                        }
                    }
                    return false;
                }
                default:
                    return false;
            }
        }

        private static void BuildAgentCard(Transform parent, LoungeAgent agent, int index, TownId town, GarageUI garage)
        {
            bool isSelected = index == selectedIndex;
            GameObject card = garage.CreatePanel(parent,
                isSelected ? GarageUI.tabActiveColor : GarageUI.buttonNormal,
                "AgentCard_" + index);
            LayoutElement cardSize = card.AddComponent<LayoutElement>();
            cardSize.flexibleWidth = 1f;
            cardSize.minHeight = 226f;
            VerticalLayoutGroup layout = card.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 4f;
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            // Portrait (small GoF3D cell, or a dark silhouette with
            // the race name when the portrait is missing).
            AddPortrait(card.transform, agent.PortraitResource, CardPortraitSize, agent.RaceLabel);

            Text nameText = garage.CreateText(card.transform, agent.Name, 16, GarageUI.textColor, TextAnchor.MiddleCenter);
            LayoutElement nameSize = nameText.gameObject.AddComponent<LayoutElement>();
            nameSize.flexibleWidth = 1f;
            nameSize.preferredHeight = 22f;
            Text raceText = garage.CreateText(card.transform, agent.RaceLabel, 14, new Color(0.72f, 0.72f, 0.72f), TextAnchor.MiddleCenter);
            LayoutElement raceSize = raceText.gameObject.AddComponent<LayoutElement>();
            raceSize.flexibleWidth = 1f;
            raceSize.preferredHeight = 20f;
            // The specific sale (item + price), not just the category.
            // 2026-12-08 (build #293): the card used to show only
            // agent.OfferLine ("Wingman for hire", "Weapons", ...),
            // which names no item and no price — the specifics lived
            // only in agent.OfferLabel, shown solely on the detail
            // panel's offer button. The card now shows the OfferLabel
            // itself (e.g. "Hire Spike Shephard — 5,000 cr"), two
            // lines tall so long item names wrap instead of clipping.
            string offerLine = !string.IsNullOrEmpty(agent.OfferLabel) ? agent.OfferLabel : agent.OfferLine;
            Text offerText = garage.CreateText(card.transform, offerLine, 13, new Color(0.72f, 0.72f, 0.72f), TextAnchor.MiddleCenter);
            LayoutElement offerSize = offerText.gameObject.AddComponent<LayoutElement>();
            offerSize.flexibleWidth = 1f;
            offerSize.preferredHeight = 40f;

            // Purchase button on the card itself, so the sale is
            // buyable even if the detail panel below is ever hidden
            // or fails to build. Same AcceptOffer path as the detail
            // button (prices, cargo, ownership, mission limits).
            // The tapped agent becomes the selected one first, so a
            // mission offer rebuilds for the right slot.
            LoungeAgent capturedAgent = agent;
            int capturedIndex = index;
            Button buyButton = garage.CreateButton(card.transform, CardBuyLabel(agent.OfferKind), 16, GarageUI.tabActiveColor,
                delegate
                {
                    selectedIndex = capturedIndex;
                    AcceptOffer(capturedAgent, town, garage);
                });
            LayoutElement buySize = buyButton.gameObject.AddComponent<LayoutElement>();
            buySize.flexibleWidth = 1f;
            buySize.preferredHeight = 40f;

            Button button = card.AddComponent<Button>();
            // Default ColorBlock: the card's Image colour (buttonNormal
            // / tabActiveColor) shows through; highlight/press tint it.
            int captured = index;
            button.onClick.AddListener(AudioManager.PlayClick);
            button.onClick.AddListener(delegate { SelectAgent(captured, garage); });
        }

        private static void BuildDetail(TownId town, GarageUI garage)
        {
            LoungeAgent agent = roster[selectedIndex];

            GameObject detailRow = garage.AddRow(196f);
            GameObject detail = garage.CreatePanel(detailRow.transform, GarageUI.buttonNormal, "AgentDetail");
            LayoutElement detailSize = detail.AddComponent<LayoutElement>();
            detailSize.flexibleWidth = 1f;
            detailSize.minHeight = 196f;
            HorizontalLayoutGroup layout = detail.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.padding = new RectOffset(10, 10, 10, 10);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            // Large detail portrait (Manticore, or the GoF3D cell
            // when no Manticore portrait exists for the race).
            AddPortrait(detail.transform, agent.DetailPortraitResource, DetailPortraitSize, agent.RaceLabel);

            // Right column: name/race, greeting, offer button.
            GameObject column = garage.CreatePanel(detail.transform, new Color(0f, 0f, 0f, 0f), "DetailColumn");
            LayoutElement columnSize = column.AddComponent<LayoutElement>();
            columnSize.flexibleWidth = 1f;
            VerticalLayoutGroup columnLayout = column.AddComponent<VerticalLayoutGroup>();
            columnLayout.spacing = 6f;
            columnLayout.padding = new RectOffset(0, 0, 0, 0);
            columnLayout.childControlWidth = true;
            columnLayout.childControlHeight = true;
            columnLayout.childForceExpandWidth = true;
            columnLayout.childForceExpandHeight = false;

            garage.CreateText(column.transform,
                agent.Name + "  —  " + agent.RaceLabel + (agent.IsNamed ? "  (known agent)" : ""),
                20, GarageUI.textColor, TextAnchor.MiddleLeft);
            Text greeting = garage.CreateText(column.transform,
                "\"" + agent.OfferDetail + "\"",
                16, GarageUI.textColor, TextAnchor.MiddleLeft);
            LayoutElement greetingSize = greeting.gameObject.AddComponent<LayoutElement>();
            greetingSize.flexibleWidth = 1f;
            greetingSize.preferredHeight = 28f;

            // The offer button (one per offer — each agent has one).
            string buttonLabel = agent.OfferLabel;
            Button offerButton = garage.CreateButton(column.transform, buttonLabel, 18, GarageUI.tabActiveColor,
                delegate { AcceptOffer(agent, town, garage); });
            LayoutElement offerSize = offerButton.gameObject.AddComponent<LayoutElement>();
            offerSize.flexibleWidth = 1f;
            offerSize.preferredHeight = 56f;

            if (agent.OfferKind == LoungeOfferKind.Wingman)
            {
                Text note = garage.CreateText(column.transform,
                    "Wingman hire is recorded now; your wingman flies with you from build #262.",
                    14, new Color(0.72f, 0.72f, 0.72f), TextAnchor.MiddleLeft);
                LayoutElement noteSize = note.gameObject.AddComponent<LayoutElement>();
                noteSize.flexibleWidth = 1f;
                noteSize.preferredHeight = 22f;
            }
        }

        /// <summary>Add a portrait image (RawImage) of the given size,
        /// or a dark silhouette panel with the race name when the
        /// texture is missing (design fallback).</summary>
        private static void AddPortrait(Transform parent, string portraitResource, int size, string raceLabel)
        {
            Texture2D portrait = null;
            if (!string.IsNullOrEmpty(portraitResource))
            {
                portrait = Resources.Load<Texture2D>(portraitResource);
            }
            if (portrait != null)
            {
                GameObject imageGO = new GameObject("Portrait", typeof(RectTransform));
                imageGO.transform.SetParent(parent, false);
                RawImage image = imageGO.AddComponent<RawImage>();
                image.texture = portrait;
                image.color = Color.white;
                LayoutElement sizeElement = imageGO.AddComponent<LayoutElement>();
                sizeElement.preferredWidth = size;
                sizeElement.preferredHeight = size;
                sizeElement.flexibleWidth = 0f;
                sizeElement.flexibleHeight = 0f;
            }
            else
            {
                GameObject silhouette = new GameObject("Silhouette", typeof(RectTransform));
                silhouette.transform.SetParent(parent, false);
                Image image = silhouette.AddComponent<Image>();
                image.color = new Color(0.10f, 0.10f, 0.12f, 1f);
                LayoutElement sizeElement = silhouette.AddComponent<LayoutElement>();
                sizeElement.preferredWidth = size;
                sizeElement.preferredHeight = size;
                sizeElement.flexibleWidth = 0f;
                sizeElement.flexibleHeight = 0f;
                // Race-name label as a child that fills the silhouette.
                // 2026-12-08 (build #293): the previous label was a
                // Text component on the silhouette GameObject itself
                // (sharing it with the Image), and it did not show in
                // Jesse's Koiss screenshot — the dark square was bare.
                // A child Text with stretch anchors is the pattern
                // every other label in the garage uses (CreateButton
                // does the same), so the race name is centred on the
                // dark square.
                GameObject labelGO = new GameObject("RaceLabel", typeof(RectTransform));
                labelGO.transform.SetParent(silhouette.transform, false);
                RectTransform labelRect = labelGO.GetComponent<RectTransform>();
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = Vector2.zero;
                labelRect.offsetMax = Vector2.zero;
                Text label = labelGO.AddComponent<Text>();
                label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                label.fontSize = 13;
                label.color = new Color(0.72f, 0.72f, 0.72f);
                label.alignment = TextAnchor.MiddleCenter;
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.verticalOverflow = VerticalWrapMode.Truncate;
                label.text = raceLabel;
            }
        }

        /// <summary>Short verb for the card purchase button (build
        /// #293). The item + price are already on the card's offer
        /// line, so the button only needs the action word.</summary>
        private static string CardBuyLabel(LoungeOfferKind kind)
        {
            switch (kind)
            {
                case LoungeOfferKind.Wingman: return "HIRE";
                case LoungeOfferKind.Mission: return "ACCEPT";
                default: return "BUY";
            }
        }

        private static void SelectAgent(int index, GarageUI garage)
        {
            if (index < 0 || index >= roster.Length)
            {
                return;
            }
            selectedIndex = index;
            LoungeAgent agent = roster[index];
            // The agent states its offer (the line shown in the
            // detail is that line's transcription).
            AudioManager.PlayLoungeVoice(LoungeAgents.RandomVoiceClip(
                agent.VoiceRace, LoungeAgents.VoiceCategoryForOffer(agent.OfferKind, agent.MissionKind), voiceRng));
            garage.RefreshTab();
        }

        /// <summary>Accept the selected agent's offer. Each kind goes
        /// through the garage's own purchase path (so prices, cargo,
        /// ownership and mission limits behave exactly as elsewhere).
        /// The garage buy methods (BuyVehicle / BuyWeapon /
        /// BuyEquipment) already refresh the tab and show their own
        /// result message, so this method only adds the Confirm bark
        /// on success for those kinds — it does not refresh or message
        /// again. The wingman / commodity / mission kinds refresh and
        /// message here. A failed offer shows the garage message and
        /// plays nothing.</summary>
        private static void AcceptOffer(LoungeAgent agent, TownId town, GarageUI garage)
        {
            switch (agent.OfferKind)
            {
                case LoungeOfferKind.Wingman:
                {
                    // Build #262: the lounge hire goes through
                    // WingmanStore so there is ONE roster — permanent
                    // ownership (no 10-minute timer), charged at
                    // WingmanHirePrice, capped at 100 owned. The store
                    // reports the outcome; this method only shows it.
                    string hireMessage;
                    if (WingmanStore.HireFromLounge(agent, out hireMessage))
                    {
                        PlayConfirmBark(agent);
                        garage.ShowMessage(hireMessage);
                        garage.RefreshTab();
                    }
                    else
                    {
                        garage.ShowMessage(hireMessage);
                    }
                    break;
                }
                case LoungeOfferKind.SpecialShip:
                {
                    // BuyVehicle refreshes + messages itself. Success
                    // is "the ship is owned afterwards" (the lounge
                    // only ever offers an unowned special).
                    bool wasOwned = LoungeAgents.IsVehicleOwned(agent.SpecialShipId);
                    garage.BuyVehicle(agent.SpecialShipId);
                    if (!wasOwned && LoungeAgents.IsVehicleOwned(agent.SpecialShipId))
                    {
                        PlayConfirmBark(agent);
                    }
                    break;
                }
                case LoungeOfferKind.Weapon:
                {
                    // BuyWeaponCore fails only on insufficient credits,
                    // so the credits check is an exact pre-check.
                    WeaponDef def = WeaponCatalogue.Find(agent.WeaponId);
                    bool canAfford = GameManager.Instance != null && def != null
                        && GameManager.Instance.Credits >= def.Price;
                    if (def != null)
                    {
                        garage.BuyWeapon(def);
                    }
                    if (canAfford)
                    {
                        PlayConfirmBark(agent);
                    }
                    break;
                }
                case LoungeOfferKind.Equipment:
                {
                    EquipmentDef def = EquipmentCatalogue.Find(agent.EquipmentId);
                    bool canAfford = GameManager.Instance != null && def != null
                        && GameManager.Instance.Credits >= def.Price;
                    if (def != null)
                    {
                        garage.BuyEquipment(def);
                    }
                    if (canAfford)
                    {
                        PlayConfirmBark(agent);
                    }
                    break;
                }
                case LoungeOfferKind.Commodity:
                {
                    if (LoungeAgents.BuyLoungeCommodity(agent.Commodity, town, agent.CommodityQty, agent.OfferPrice))
                    {
                        PlayConfirmBark(agent);
                        garage.ShowMessage("Bought " + agent.Commodity.ToString() + " x" + agent.CommodityQty + ".");
                        garage.RefreshTab();
                    }
                    else
                    {
                        garage.ShowMessage("Could not buy " + agent.Commodity.ToString() + " — check credits and cargo space.");
                    }
                    break;
                }
                case LoungeOfferKind.Mission:
                {
                    MissionManager missions = MissionManager.Instance;
                    if (missions == null)
                    {
                        garage.ShowMessage("Missions are not available right now.");
                        break;
                    }
                    MissionTemplate template = LoungeAgents.MakeLoungeMission(
                        town, new System.Random((int)town * 1000003 + 1337 + selectedIndex),
                        selectedIndex, agent.MissionKind);
                    if (template != null && missions.AcceptMission(template))
                    {
                        PlayConfirmBark(agent);
                        garage.ShowMessage("Mission accepted: " + template.title);
                        garage.RefreshTab();
                    }
                    else
                    {
                        garage.ShowMessage("Could not accept that mission — check your active missions.");
                    }
                    break;
                }
            }
        }

        private static void PlayConfirmBark(LoungeAgent agent)
        {
            AudioManager.PlayLoungeVoice(agent.IsFemale
                ? "Lounge_Confirm_fem_02"
                : "Lounge_Confirm");
        }
    }
}
