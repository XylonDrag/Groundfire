using System;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Mission data shapes (W4).
    /// MissionTemplate = a board/story offer. MissionInstance = an accepted
    /// mission with live progress. Both mirror MissionSaveData in GameData.cs
    /// (W1, DESIGN.md §10) field-for-field where the save shape has the field;
    /// title/description are rebuilt from the fields on load because
    /// MissionSaveData carries no title/description (see DEVIATIONS.md).
    /// Enums (TownId, CommodityId, MissionType) and MissionSaveData live in
    /// W1's Enums.cs / GameData.cs and are NOT redefined here.
    /// </summary>
    [Serializable]
    public class MissionTemplate
    {
        public string id;
        public MissionType type;
        public TownId from;
        public TownId to;
        public CommodityId commodity;
        public int qty;
        public int reward;
        public Vector3 targetPos;
        public bool isStory;
        public int storyStep;
        public string title;
        public string description;

        // Deep ocean board (2026-12-02): acceptance fee (credits paid
        // up front at accept) + difficulty 1-5, shown on the board;
        // isSpecial marks the Merc / Nautilus offers (board shows a
        // star). Template-only — never saved: boards regenerate per
        // visit, and the fee is settled at accept time.
        public int deposit;
        public int difficulty;
        public bool isSpecial;

        // Story step 6 only: a second (bounty) phase after the delivery phase.
        public bool hasSecondPhase;
        public int secondTarget;
        public string secondPhaseLabel;
        public Vector3 secondPhasePos;

        public MissionTemplate()
        {
            id = string.Empty;
            type = MissionType.Delivery;
            from = TownId.Dusthaven;
            to = TownId.IronFlats;
            commodity = CommodityId.Scrap;
            qty = 1;
            reward = 150;
            targetPos = Vector3.zero;
            isStory = false;
            storyStep = 0;
            title = string.Empty;
            description = string.Empty;
            deposit = 0;
            difficulty = 0;
            isSpecial = false;
            hasSecondPhase = false;
            secondTarget = 0;
            secondPhaseLabel = string.Empty;
            secondPhasePos = Vector3.zero;
        }

        public MissionTemplate(string id, MissionType type, TownId from, TownId to,
            CommodityId commodity, int qty, int reward, Vector3 targetPos,
            bool isStory, int storyStep)
        {
            this.id = id;
            this.type = type;
            this.from = from;
            this.to = to;
            this.commodity = commodity;
            this.qty = qty;
            this.reward = reward;
            this.targetPos = targetPos;
            this.isStory = isStory;
            this.storyStep = storyStep;
            this.title = MissionText.BuildTitle(type, from, to, commodity, qty, isStory, storyStep);
            this.description = MissionText.BuildDescription(type, from, to, commodity, qty, targetPos, isStory, storyStep);
            this.deposit = 0;
            this.difficulty = 0;
            this.isSpecial = false;
            this.hasSecondPhase = false;
            this.secondTarget = 0;
            this.secondPhaseLabel = string.Empty;
            this.secondPhasePos = Vector3.zero;
        }
    }

    /// <summary>
    /// An accepted mission. progress semantics per type:
    /// Delivery = units of the commodity currently in cargo (refreshed by
    /// MissionManager, capped at qty); Bounty = raiders destroyed;
    /// Scan = whole seconds spent inside the scan radius (scanTimer holds
    /// the fractional part, which is NOT persisted in the save).
    /// </summary>
    [Serializable]
    public class MissionInstance
    {
        public string id;
        public MissionType type;
        public int progress;
        public int target;
        public TownId from;
        public TownId to;
        public CommodityId commodity;
        public int qty;
        public int reward;
        public Vector3 targetPos;
        public bool isStory;
        public int storyStep;
        public string title;
        public string description;

        public bool hasSecondPhase;
        public int secondTarget;
        public int secondProgress;
        public bool secondPhaseActive;
        public string secondPhaseLabel;
        public Vector3 secondPhasePos;

        // Runtime-only (not saved): fractional scan seconds, last whole
        // scan second announced to the HUD.
        [NonSerialized] public float scanTimer;
        [NonSerialized] public int lastScanSecond = -1;

        public MissionInstance()
        {
        }

        public static MissionInstance FromTemplate(MissionTemplate template)
        {
            MissionInstance instance = new MissionInstance();
            instance.id = template.id;
            instance.type = template.type;
            instance.progress = 0;
            instance.target = TemplateTarget(template);
            instance.from = template.from;
            instance.to = template.to;
            instance.commodity = template.commodity;
            instance.qty = template.qty;
            instance.reward = template.reward;
            instance.targetPos = template.targetPos;
            instance.isStory = template.isStory;
            instance.storyStep = template.storyStep;
            instance.title = template.title;
            instance.description = template.description;
            instance.hasSecondPhase = template.hasSecondPhase;
            instance.secondTarget = template.secondTarget;
            instance.secondProgress = 0;
            instance.secondPhaseActive = false;
            instance.secondPhaseLabel = template.secondPhaseLabel;
            instance.secondPhasePos = template.secondPhasePos;
            instance.scanTimer = 0f;
            instance.lastScanSecond = -1;
            return instance;
        }

        /// <summary>target = the progress value that completes the mission.</summary>
        public static int TemplateTarget(MissionTemplate template)
        {
            switch (template.type)
            {
                case MissionType.Delivery: return template.qty;
                case MissionType.Bounty: return template.qty;
                case MissionType.Scan: return 3;
                default: return template.qty;
            }
        }

        public bool IsComplete
        {
            get
            {
                if (hasSecondPhase && secondPhaseActive)
                {
                    return secondProgress >= secondTarget;
                }
                return progress >= target;
            }
        }

        /// <summary>
        /// 2026-12-02 (build 32, Jesse — "Where is the old
        /// relay?"): the ONE world position this mission points
        /// at — the marker position and the autopilot target, for
        /// every type. Delivery = the destination town's pad;
        /// Scan / Bounty = targetPos (scan point / hunt area); a
        /// live second phase points at its own position instead.
        /// ObjectiveMarker, the HUD mission markers and the
        /// autopilot (TargetLockSystem.EngageMission) all read
        /// this, so a mission can never have a marker and a
        /// travel target that disagree.
        /// </summary>
        public Vector3 TargetPosition()
        {
            if (hasSecondPhase && secondPhaseActive)
            {
                return secondPhasePos != Vector3.zero ? secondPhasePos : targetPos;
            }
            switch (type)
            {
                case MissionType.Delivery:
                    return WorldData.TownPos(to);
                case MissionType.Scan:
                case MissionType.Bounty:
                default:
                    return targetPos;
            }
        }

        /// <summary>One-line tracker text, e.g. "Deliver 4 Food Rations  2/4".</summary>
        public string ProgressText()
        {
            if (hasSecondPhase && secondPhaseActive)
            {
                return secondPhaseLabel + "  " + secondProgress + "/" + secondTarget;
            }
            switch (type)
            {
                case MissionType.Delivery:
                    return title + "  " + Mathf.Min(progress, target) + "/" + target;
                case MissionType.Bounty:
                    return title + "  " + progress + "/" + target;
                case MissionType.Scan:
                    return title + "  " + progress + "/" + target + "s";
                default:
                    return title;
            }
        }

        public MissionSaveData ToSaveData()
        {
            MissionSaveData save = new MissionSaveData();
            save.id = id;
            save.type = type;
            save.progress = progress;
            save.target = target;
            save.from = from;
            save.to = to;
            save.commodity = commodity;
            save.qty = qty;
            save.reward = reward;
            save.targetPos = targetPos;
            save.isStory = isStory;
            save.storyStep = storyStep;
            return save;
        }

        public static MissionInstance FromSaveData(MissionSaveData save)
        {
            MissionInstance instance = new MissionInstance();
            instance.id = save.id;
            instance.type = save.type;
            instance.progress = save.progress;
            instance.target = save.target;
            instance.from = save.from;
            instance.to = save.to;
            instance.commodity = save.commodity;
            instance.qty = save.qty;
            instance.reward = save.reward;
            instance.targetPos = save.targetPos;
            instance.isStory = save.isStory;
            instance.storyStep = save.storyStep;
            instance.title = MissionText.BuildTitle(save.type, save.from, save.to,
                save.commodity, save.qty, save.isStory, save.storyStep);
            instance.description = MissionText.BuildDescription(save.type, save.from, save.to,
                save.commodity, save.qty, save.targetPos, save.isStory, save.storyStep);
            // Story step 6 second-phase state is not in MissionSaveData, so a
            // loaded step-6 mission always resumes at the delivery phase
            // (see DEVIATIONS.md).
            instance.hasSecondPhase = save.isStory && save.storyStep == 6;
            instance.secondTarget = instance.hasSecondPhase ? 1 : 0;
            instance.secondProgress = 0;
            instance.secondPhaseActive = false;
            instance.secondPhaseLabel = instance.hasSecondPhase ? "Destroy Vex's raider" : string.Empty;
            instance.secondPhasePos = instance.hasSecondPhase
                ? new Vector3(300f, 0f, 100f) : Vector3.zero;
            instance.scanTimer = save.type == MissionType.Scan ? save.progress : 0f;
            instance.lastScanSecond = -1;
            return instance;
        }
    }

    /// <summary>Display names and generated titles/descriptions for missions.</summary>
    public static class MissionText
    {
        public static string TownName(TownId town)
        {
            switch (town)
            {
                case TownId.Dusthaven: return "Dusthaven";
                case TownId.IronFlats: return "Iron Flats";
                case TownId.Rustport: return "Rustport";
                case TownId.OilRig: return "Oil Rig";
                case TownId.SkyStation: return "Sky Station";
                case TownId.WaterStation: return "Water Station";
                case TownId.WaterStationNorth: return "North Water Station";
                case TownId.WaterStationEast: return "East Water Station";
                case TownId.WaterStationWest: return "West Water Station";
                case TownId.DeepStationNorth: return "North Deep Station";
                case TownId.DeepStationEast: return "East Deep Station";
                case TownId.DeepStationWest: return "West Deep Station";
                case TownId.DeepStationSouth: return "South Deep Station";
                case TownId.DeepStationAbyss: return "Abyss Deep Station";
                // 2026-12-07 (build #253): the six new Terran
                // underwater stations (TownIds 88-93).
                case TownId.WaterStationFarNorth: return "Far North Water Station";
                case TownId.DeepStationNorthEast: return "North-East Deep Station";
                case TownId.DeepStationNorthWest: return "North-West Deep Station";
                case TownId.DeepStationSouthEast: return "South-East Deep Station";
                case TownId.DeepStationSouthWest: return "South-West Deep Station";
                case TownId.DeepStationFarSouth: return "Far South Deep Station";
                // 2026-11-30 (Jesse: new ground regions): the five
                // new towns (single-word names, so the default
                // ToString fallback would have spelled them right —
                // explicit here like every other town, so the board
                // and mission text never depend on the fallback).
                case TownId.Timberfall: return "Timberfall";
                case TownId.Goldfield: return "Goldfield";
                case TownId.Canopy: return "Canopy";
                case TownId.Frostholm: return "Frostholm";
                case TownId.Stonepeak: return "Stonepeak";
                case TownId.MineCentral: return "Mine Central";
                case TownId.MineWestDrift: return "West Drift";
                case TownId.MineEastDrift: return "East Drift";
                // 2026-12-06 (build #174 — Vossk station names):
                // the 22 Vossk mirror towns are real GoF2 Vossk
                // station names (planet names, in wiki system /
                // table order), matching the garage header and the
                // DEST list. No story in Vossk (free-roam
                // + boards only), so these names are all the board
                // and mission text ever need there.
                case TownId.VosskDusthaven: return "B'akrram";
                case TownId.VosskIronFlats: return "E'kkide";
                case TownId.VosskRustport: return "Makke S'ik";
                case TownId.VosskOilRig: return "A'rk Oomk";
                case TownId.VosskSkyStation: return "Bak W'ok";
                case TownId.VosskWaterStation: return "Vu's";
                case TownId.VosskWaterStationNorth: return "Bor M'okk";
                case TownId.VosskWaterStationEast: return "Bak S'ondorr";
                case TownId.VosskWaterStationWest: return "Kan'Tarr";
                case TownId.VosskDeepStationNorth: return "S'porrk";
                case TownId.VosskDeepStationEast: return "Ukka N'ima";
                case TownId.VosskDeepStationWest: return "Ekrr U'rra";
                case TownId.VosskDeepStationSouth: return "K'ane";
                case TownId.VosskDeepStationAbyss: return "Narsaxa";
                // 2026-12-07 (build #253): the six new Vossk
                // underwater stations (TownIds 94-99) — real GoF2
                // Vossk station names, continuing the #174 list
                // in wiki system/table order (same names as the
                // garage header and the DEST list).
                case TownId.VosskWaterStationFarNorth: return "Me'tokka";
                case TownId.VosskDeepStationNorthEast: return "P'errka";
                case TownId.VosskDeepStationNorthWest: return "Ma'rrkka";
                case TownId.VosskDeepStationSouthEast: return "M'Ankk";
                case TownId.VosskDeepStationSouthWest: return "Va'lerrm";
                case TownId.VosskDeepStationFarSouth: return "O'muarkk";
                case TownId.VosskTimberfall: return "Kkit S'ukk";
                case TownId.VosskGoldfield: return "L'ikirr";
                case TownId.VosskCanopy: return "S'inokk";
                case TownId.VosskFrostholm: return "F'err";
                case TownId.VosskStonepeak: return "B'akka";
                case TownId.VosskMineCentral: return "B'errokk";
                case TownId.VosskMineWestDrift: return "Ga'kkrr";
                case TownId.VosskMineEastDrift: return "T'rry T'rry";
                // 2026-12-06 (build #174 — invented Void names):
                // the 22 Void mirror towns carry all-new invented
                // alien names, matching the garage header and the
                // DEST list. No story in Void (free-roam + boards
                // only, like Vossk), so these names are all the
                // board and mission text ever need there.
                case TownId.VoidDusthaven: return "Xy'thar";
                case TownId.VoidIronFlats: return "Nulvok";
                case TownId.VoidRustport: return "Kressh'val";
                case TownId.VoidOilRig: return "Thoom'ra";
                case TownId.VoidSkyStation: return "Zeph'nyx";
                case TownId.VoidWaterStation: return "V'lorr";
                case TownId.VoidWaterStationNorth: return "Qil'thar";
                case TownId.VoidWaterStationEast: return "Morr'ak";
                case TownId.VoidWaterStationWest: return "Syv'nox";
                case TownId.VoidDeepStationNorth: return "Drek'vul";
                case TownId.VoidDeepStationEast: return "Ull'zar";
                case TownId.VoidDeepStationWest: return "Nyx'tor";
                case TownId.VoidDeepStationSouth: return "Vel'karr";
                case TownId.VoidDeepStationAbyss: return "Vex'null";
                case TownId.VoidTimberfall: return "Pyl'vok";
                case TownId.VoidGoldfield: return "Grax'tul";
                case TownId.VoidCanopy: return "Esh'niir";
                case TownId.VoidFrostholm: return "Krov'ash";
                case TownId.VoidStonepeak: return "Tal'vorn";
                case TownId.VoidMineCentral: return "Oxx'vane";
                case TownId.VoidMineWestDrift: return "Dusk'ral";
                case TownId.VoidMineEastDrift: return "Mirr'shak";
                // 2026-12-07 (build #210 — Jesse: all-new Martian
                // names): the 22 Mars mirror towns carry invented
                // Martian names (real Mars features / mythology —
                // Ares, Tharsis, Olympus Mons, Valles Marineris…),
                // matching the garage header and the DEST list. No
                // story on Mars (free-roam + boards only, like
                // Vossk/Void), so these names are all the board and
                // mission text ever need there. Only the 8 ground
                // towns + SkyStation are ever built — the water /
                // deep / mine / oil-rig cases are renamed too so the
                // tables stay consistent if a builder ever creates
                // those zones.
                case TownId.MarsDusthaven: return "Ares";
                case TownId.MarsIronFlats: return "Tharsis";
                case TownId.MarsRustport: return "Syrtis";
                case TownId.MarsOilRig: return "Utopia";
                case TownId.MarsSkyStation: return "Phobos";
                case TownId.MarsWaterStation: return "Acidalia";
                case TownId.MarsWaterStationNorth: return "Chryse";
                case TownId.MarsWaterStationEast: return "Xanthe";
                case TownId.MarsWaterStationWest: return "Arabia";
                case TownId.MarsDeepStationNorth: return "Erebus";
                case TownId.MarsDeepStationEast: return "Jezero";
                case TownId.MarsDeepStationWest: return "Gale";
                case TownId.MarsDeepStationSouth: return "Gusev";
                case TownId.MarsDeepStationAbyss: return "Valles";
                case TownId.MarsTimberfall: return "Elysium";
                case TownId.MarsGoldfield: return "Hellas";
                case TownId.MarsCanopy: return "Argyre";
                case TownId.MarsFrostholm: return "Meridiani";
                case TownId.MarsStonepeak: return "Olympus";
                case TownId.MarsMineCentral: return "Schiaparelli";
                case TownId.MarsMineWestDrift: return "Noctis";
                case TownId.MarsMineEastDrift: return "Tartarus";
                // 2026-12-08 (build #257 — three new worlds):
                // the 22 Nivelian towns carry the proposed creative
                // names (GoF2 Nivelian system/station names — Nehébru,
                // Katashán, Vélar…); the sky station "Azzura", the
                // water/deep stations "Nivelian … Station" and the
                // mine towns "Nivelian …" follow the existing naming
                // pattern — the Nivelian/Midorian town names and the
                // sky-station names are PROPOSALS (Jesse to approve /
                // adjust), matching the garage header and the DEST
                // list. Only the 8 ground towns + SkyStation are
                // ever built — the water / deep / mine / oil-rig
                // cases are named too so the tables stay consistent
                // if a builder ever creates those zones.
                case TownId.NivelianNehebru: return "Nehébru";
                case TownId.NivelianKatashan: return "Katashán";
                case TownId.NivelianVelar: return "Vélar";
                case TownId.NivelianOilRig: return "Nivelian Oil Rig";
                case TownId.NivelianSkyStation: return "Azzura";
                case TownId.NivelianWaterStation: return "Nivelian Water Station";
                case TownId.NivelianWaterStationNorth: return "Nivelian North Water Station";
                case TownId.NivelianWaterStationEast: return "Nivelian East Water Station";
                case TownId.NivelianWaterStationWest: return "Nivelian West Water Station";
                case TownId.NivelianDeepStationNorth: return "Nivelian North Deep Station";
                case TownId.NivelianDeepStationEast: return "Nivelian East Deep Station";
                case TownId.NivelianDeepStationWest: return "Nivelian West Deep Station";
                case TownId.NivelianDeepStationSouth: return "Nivelian South Deep Station";
                case TownId.NivelianDeepStationAbyss: return "Nivelian Abyss Deep Station";
                case TownId.NivelianSylvara: return "Sylvara";
                case TownId.NivelianAzzurra: return "Azzurra";
                case TownId.NivelianCaelum: return "Caelum";
                case TownId.NivelianNivara: return "Nivara";
                case TownId.NivelianThalassa: return "Thalassa";
                case TownId.NivelianMineCentral: return "Nivelian Mine Central";
                case TownId.NivelianMineWestDrift: return "Nivelian West Drift";
                case TownId.NivelianMineEastDrift: return "Nivelian East Drift";
                // 2026-12-08 (build #257): the 22 Midorian towns —
                // same shape as Nivelian (proposed creative names
                // Var Hastra, Sao Noma, Aurum…; sky station "Aurea").
                case TownId.MidorianVarHastra: return "Var Hastra";
                case TownId.MidorianSaoNoma: return "Sao Noma";
                case TownId.MidorianAurum: return "Aurum";
                case TownId.MidorianOilRig: return "Midorian Oil Rig";
                case TownId.MidorianSkyStation: return "Aurea";
                case TownId.MidorianWaterStation: return "Midorian Water Station";
                case TownId.MidorianWaterStationNorth: return "Midorian North Water Station";
                case TownId.MidorianWaterStationEast: return "Midorian East Water Station";
                case TownId.MidorianWaterStationWest: return "Midorian West Water Station";
                case TownId.MidorianDeepStationNorth: return "Midorian North Deep Station";
                case TownId.MidorianDeepStationEast: return "Midorian East Deep Station";
                case TownId.MidorianDeepStationWest: return "Midorian West Deep Station";
                case TownId.MidorianDeepStationSouth: return "Midorian South Deep Station";
                case TownId.MidorianDeepStationAbyss: return "Midorian Abyss Deep Station";
                case TownId.MidorianSolara: return "Solara";
                case TownId.MidorianHelios: return "Helios";
                case TownId.MidorianCitrine: return "Citrine";
                case TownId.MidorianTopaz: return "Topaz";
                case TownId.MidorianSaffron: return "Saffron";
                case TownId.MidorianMineCentral: return "Midorian Mine Central";
                case TownId.MidorianMineWestDrift: return "Midorian West Drift";
                case TownId.MidorianMineEastDrift: return "Midorian East Drift";
                // 2026-12-08 (build #257 — Jesse, settled
                // 2026-12-08 00:58 / 01:00 / 01:02 EST): the 30
                // Pirate towns are named after real historical
                // pirates AND mythical/fictional pirates — all
                // sixteen town names are Jesse's words; the sky
                // station "The Crow's Nest" is a proposal.
                case TownId.PirateJackSparrow: return "Jack Sparrow";
                case TownId.PirateDaveyJones: return "Davey Jones";
                case TownId.PirateOneEyedWillie: return "One Eyed Willie";
                case TownId.PirateCaptainHook: return "Captain Hook";
                case TownId.PirateBlackbeard: return "Blackbeard";
                case TownId.PirateCaptainKidd: return "Captain Kidd";
                case TownId.PirateAnneBonny: return "Anne Bonny";
                case TownId.PirateHenryMorgan: return "Henry Morgan";
                case TownId.PirateLongJohnSilver: return "Long John Silver";
                case TownId.PirateCaptainFlint: return "Captain Flint";
                case TownId.PirateHectorBarbossa: return "Hector Barbossa";
                case TownId.PirateDreadPirateRoberts: return "Dread Pirate Roberts";
                case TownId.PirateCalicoJack: return "Calico Jack";
                case TownId.PirateBartholomewRoberts: return "Bartholomew Roberts";
                case TownId.PirateMaryRead: return "Mary Read";
                case TownId.PirateEdwardLow: return "Edward Low";
                case TownId.PirateOilRig: return "Pirate Oil Rig";
                case TownId.PirateSkyStation: return "The Crow's Nest";
                case TownId.PirateWaterStation: return "Pirate Water Station";
                case TownId.PirateWaterStationNorth: return "Pirate North Water Station";
                case TownId.PirateWaterStationEast: return "Pirate East Water Station";
                case TownId.PirateWaterStationWest: return "Pirate West Water Station";
                case TownId.PirateDeepStationNorth: return "Pirate North Deep Station";
                case TownId.PirateDeepStationEast: return "Pirate East Deep Station";
                case TownId.PirateDeepStationWest: return "Pirate West Deep Station";
                case TownId.PirateDeepStationSouth: return "Pirate South Deep Station";
                case TownId.PirateDeepStationAbyss: return "Pirate Abyss Deep Station";
                case TownId.PirateMineCentral: return "Pirate Mine Central";
                case TownId.PirateMineWestDrift: return "Pirate West Drift";
                case TownId.PirateMineEastDrift: return "Pirate East Drift";
                default: return town.ToString();
            }
        }

        // 2026-11-30: the display names live in CommodityData now (86 GoF2
        // + 2 GoF1 goods + the 8 legacy ones = 96) — this used to be a switch
        // over the 8 legacy names only, and would have returned raw enum
        // names for every new good. The 8 legacy strings are identical.
        public static string CommodityName(CommodityId commodity)
        {
            return CommodityData.DisplayName(commodity);
        }

        public static string TypeName(MissionType type)
        {
            switch (type)
            {
                case MissionType.Delivery: return "Delivery";
                case MissionType.Bounty: return "Bounty";
                case MissionType.Scan: return "Scan";
                default: return type.ToString();
            }
        }

        public static string BuildTitle(MissionType type, TownId from, TownId to,
            CommodityId commodity, int qty, bool isStory, int storyStep)
        {
            if (isStory)
            {
                switch (storyStep)
                {
                    case 1: return "First Run";
                    case 2: return "Ambushed";
                    case 3: return "The Informant";
                    case 4: return "Smuggler's Trail";
                    case 5: return "Siege of Iron Flats";
                    case 6: return "The Last Convoy";
                    default: return "Story Mission";
                }
            }
            switch (type)
            {
                case MissionType.Delivery:
                    return "Deliver " + qty + " " + CommodityName(commodity);
                case MissionType.Bounty:
                    return "Destroy " + qty + " raiders";
                case MissionType.Scan:
                    return "Scan the old relay";
                default:
                    return "Mission";
            }
        }

        public static string BuildDescription(MissionType type, TownId from, TownId to,
            CommodityId commodity, int qty, Vector3 targetPos, bool isStory, int storyStep)
        {
            if (isStory)
            {
                switch (storyStep)
                {
                    case 1: return "Carry " + qty + " " + CommodityName(commodity) + " from "
                        + TownName(from) + " to " + TownName(to) + " for the Terran convoy. Mara is counting on you.";
                    case 2: return "Destroy " + qty + " Rustjackal pirate raiders near the " + TownName(to) + " road.";
                    case 3: return "Scan the old relay and recover the raider frequency list for Kess, the Grey informant.";
                    case 4: return "Carry " + qty + " " + CommodityName(commodity) + " from "
                        + TownName(from) + " to " + TownName(to) + " — Deep Science escort guns, brokered by Orrux. No questions asked.";
                    case 5: return "Destroy " + qty + " raiders attacking " + TownName(to) + " — Vex's Black Guard-backed assault.";
                    case 6: return "Carry " + qty + " " + CommodityName(commodity) + " from "
                        + TownName(from) + " to " + TownName(to)
                        + ", then deal with Vex when he ambushes you on the road — the Voids ride with him.";
                    default: return "Story mission.";
                }
            }
            switch (type)
            {
                case MissionType.Delivery:
                    return "Carry " + qty + " " + CommodityName(commodity) + " to the hangar in "
                        + TownName(to) + ". Completes on arrival with the cargo aboard.";
                case MissionType.Bounty:
                    return "Destroy " + qty + " raiders, anywhere in the Dustlands.";
                case MissionType.Scan:
                    return "Drive to the marked point and stay within 15 m for 3 s to scan it.";
                default:
                    return string.Empty;
            }
        }
    }
}
