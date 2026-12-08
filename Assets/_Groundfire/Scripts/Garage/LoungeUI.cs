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

            // Agent cards row.
            GameObject cardRow = garage.AddRow(178f);
            for (int i = 0; i < roster.Length; i++)
            {
                BuildAgentCard(cardRow.transform, roster[i], i, garage);
            }

            // Detail for the selected agent.
            BuildDetail(town, garage);

            // Greeting on entering a hangar's lounge (town change
            // only — a purchase refresh must not re-greet).
            if (town != greetedTown)
            {
                greetedTown = town;
                LoungeAgent selected = roster[selectedIndex];
                AudioManager.PlayLoungeVoice(LoungeAgents.RandomVoiceClip(selected.VoiceRace, "GENERIC", voiceRng));
            }
        }

        private static void BuildAgentCard(Transform parent, LoungeAgent agent, int index, GarageUI garage)
        {
            bool isSelected = index == selectedIndex;
            GameObject card = garage.CreatePanel(parent,
                isSelected ? GarageUI.tabActiveColor : GarageUI.buttonNormal,
                "AgentCard_" + index);
            LayoutElement cardSize = card.AddComponent<LayoutElement>();
            cardSize.flexibleWidth = 1f;
            cardSize.minHeight = 178f;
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
            Text offerText = garage.CreateText(card.transform, agent.OfferLine, 13, new Color(0.72f, 0.72f, 0.72f), TextAnchor.MiddleCenter);
            LayoutElement offerSize = offerText.gameObject.AddComponent<LayoutElement>();
            offerSize.flexibleWidth = 1f;
            offerSize.preferredHeight = 20f;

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
                Text label = silhouette.AddComponent<Text>();
                label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                label.fontSize = 13;
                label.color = new Color(0.72f, 0.72f, 0.72f);
                label.alignment = TextAnchor.MiddleCenter;
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.verticalOverflow = VerticalWrapMode.Truncate;
                label.text = raceLabel;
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
