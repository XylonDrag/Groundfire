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
        // Build #415: passengers to ferry (passenger missions
        // only; 0 = not a passenger mission). Accept requires
        // fitted cabin capacity >= this.
        public int passengers;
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
            if (template.isStory
                && StoryCampaign.IsCampaignStep(template.storyStep))
            {
                return StoryCampaign.TargetForStep(template.storyStep);
            }
            switch (template.type)
            {
                case MissionType.Delivery: return template.qty;
                case MissionType.Bounty: return template.qty;
                case MissionType.Scan: return 3;
                case MissionType.Race: return 1;
                case MissionType.MissingFolder: return 3;
                case MissionType.Rescue: return 5;
                case MissionType.Escort: return 60;
                case MissionType.Patrol: return 3;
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
            if (isStory && StoryCampaign.IsCampaignStep(storyStep))
            {
                return StoryCampaignDirector.CurrentTargetFor(this);
            }
            if (hasSecondPhase && secondPhaseActive)
            {
                return secondPhasePos != Vector3.zero ? secondPhasePos : targetPos;
            }
            switch (type)
            {
                case MissionType.Delivery:
                case MissionType.CommodityRequest:
                case MissionType.PassengerTransport:
                case MissionType.BlockadeRun:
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
            if (isStory && StoryCampaign.IsCampaignStep(storyStep))
            {
                return StoryCampaign.ProgressText(this);
            }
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
                case MissionType.MissingFolder:
                case MissionType.Rescue:
                case MissionType.Escort:
                    return title + "  " + progress + "/" + target + "s";
                case MissionType.DestroyPirates:
                case MissionType.SpaceWaste:
                case MissionType.AsteroidMining:
                case MissionType.Patrol:
                case MissionType.Salvage:
                case MissionType.CommodityRequest:
                    return title + "  " + Mathf.Min(progress, target) + "/" + target;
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
            // Build #407: the save carries the LOGICAL target
            // (render + OriginX), like playerPosition — old and
            // new builds read each other's mission targets.
            save.targetPos = new Vector3(
                WorldData.ToLogicalX(targetPos.x), targetPos.y, targetPos.z);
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
            // Build #407: logical in the save, render in play
            // (the origin already floated to the saved world).
            instance.targetPos = new Vector3(
                WorldData.ToRenderX(save.targetPos.x),
                save.targetPos.y, save.targetPos.z);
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
                ? new Vector3(300f + WorldData.WorldOffsetFor(WorldId.Terran), 0f, 100f)
                : Vector3.zero; // build #407: Terran-local, render-space
            if (save.isStory && StoryCampaign.IsCampaignStep(save.storyStep))
            {
                StoryCampaignDirector.Ensure();
            }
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
            // build #390 (Dune system): Dune town names come
            // from DuneData, never the raw enum name.
            if (WorldData.IsGenericTown(town))
            {
                return DuneData.TownName(town);
            }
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
                case TownId.DeepStationSouth: return "Faithful Rebels";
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
                case TownId.NivelianWaterStationFarNorth: return "Nivelian Far North Water Station";
                case TownId.NivelianDeepStationNorthEast: return "Nivelian North-East Deep Station";
                case TownId.NivelianDeepStationNorthWest: return "Nivelian North-West Deep Station";
                case TownId.NivelianDeepStationSouthEast: return "Nivelian South-East Deep Station";
                case TownId.NivelianDeepStationSouthWest: return "Nivelian South-West Deep Station";
                case TownId.NivelianDeepStationFarSouth: return "Nivelian Far South Deep Station";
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
                case TownId.MidorianWaterStationFarNorth: return "Midorian Far North Water Station";
                case TownId.MidorianDeepStationNorthEast: return "Midorian North-East Deep Station";
                case TownId.MidorianDeepStationNorthWest: return "Midorian North-West Deep Station";
                case TownId.MidorianDeepStationSouthEast: return "Midorian South-East Deep Station";
                case TownId.MidorianDeepStationSouthWest: return "Midorian South-West Deep Station";
                case TownId.MidorianDeepStationFarSouth: return "Midorian Far South Deep Station";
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
                case TownId.PirateWaterStationFarNorth: return "Pirate Far North Water Station";
                case TownId.PirateDeepStationNorthEast: return "Pirate North-East Deep Station";
                case TownId.PirateDeepStationNorthWest: return "Pirate North-West Deep Station";
                case TownId.PirateDeepStationSouthEast: return "Pirate South-East Deep Station";
                case TownId.PirateDeepStationSouthWest: return "Pirate South-West Deep Station";
                case TownId.PirateDeepStationFarSouth: return "Pirate Far South Deep Station";
                case TownId.PirateMineCentral: return "Pirate Mine Central";
                case TownId.PirateMineWestDrift: return "Pirate West Drift";
                case TownId.PirateMineEastDrift: return "Pirate East Drift";
                // 2026-12-08 (build #260): the 22 Octopod towns —
                // same shape as Nivelian/Midorian (proposed creative names
                // Jinetali, Octavia, Inkara, Tentara, Cephala, Krakara, Nautila, Abyssa; sky station "Apocce" is a proposal), matching the
                // garage header and the DEST list. Only the 8 ground towns
                // + SkyStation are ever built — the water / deep / mine /
                // oil-rig cases are named too so the tables stay consistent
                // if a builder ever creates those zones.
                case TownId.OctopodJinetali: return "Jinetali";
                case TownId.OctopodOctavia: return "Octavia";
                case TownId.OctopodInkara: return "Inkara";
                case TownId.OctopodOilRig: return "Octopod Oil Rig";
                case TownId.OctopodSkyStation: return "Apocce";
                case TownId.OctopodWaterStation: return "Octopod Water Station";
                case TownId.OctopodWaterStationNorth: return "Octopod North Water Station";
                case TownId.OctopodWaterStationEast: return "Octopod East Water Station";
                case TownId.OctopodWaterStationWest: return "Octopod West Water Station";
                case TownId.OctopodDeepStationNorth: return "Octopod North Deep Station";
                case TownId.OctopodDeepStationEast: return "Octopod East Deep Station";
                case TownId.OctopodDeepStationWest: return "Octopod West Deep Station";
                case TownId.OctopodDeepStationSouth: return "Octopod South Deep Station";
                case TownId.OctopodDeepStationAbyss: return "Octopod Abyss Deep Station";
                case TownId.OctopodWaterStationFarNorth: return "Octopod Far North Water Station";
                case TownId.OctopodDeepStationNorthEast: return "Octopod North-East Deep Station";
                case TownId.OctopodDeepStationNorthWest: return "Octopod North-West Deep Station";
                case TownId.OctopodDeepStationSouthEast: return "Octopod South-East Deep Station";
                case TownId.OctopodDeepStationSouthWest: return "Octopod South-West Deep Station";
                case TownId.OctopodDeepStationFarSouth: return "Octopod Far South Deep Station";
                case TownId.OctopodTentara: return "Tentara";
                case TownId.OctopodCephala: return "Cephala";
                case TownId.OctopodKrakara: return "Krakara";
                case TownId.OctopodNautila: return "Nautila";
                case TownId.OctopodAbyssa: return "Abyssa";
                case TownId.OctopodMineCentral: return "Octopod Mine Central";
                case TownId.OctopodMineWestDrift: return "Octopod West Drift";
                case TownId.OctopodMineEastDrift: return "Octopod East Drift";
                // 2026-12-08 (build #260): the 22 Grey towns —
                // same shape as Nivelian/Midorian (proposed creative names
                // Torus, Khador, Feknor, Netor, Zeta, Roswell, Greya, Saucer; sky station "Torus Orbital" is a proposal), matching the
                // garage header and the DEST list. Only the 8 ground towns
                // + SkyStation are ever built — the water / deep / mine /
                // oil-rig cases are named too so the tables stay consistent
                // if a builder ever creates those zones.
                case TownId.GreyTorus: return "Torus";
                case TownId.GreyKhador: return "Khador";
                case TownId.GreyFeknor: return "Feknor";
                case TownId.GreyOilRig: return "Grey Oil Rig";
                case TownId.GreySkyStation: return "Torus Orbital";
                case TownId.GreyWaterStation: return "Grey Water Station";
                case TownId.GreyWaterStationNorth: return "Grey North Water Station";
                case TownId.GreyWaterStationEast: return "Grey East Water Station";
                case TownId.GreyWaterStationWest: return "Grey West Water Station";
                case TownId.GreyDeepStationNorth: return "Grey North Deep Station";
                case TownId.GreyDeepStationEast: return "Grey East Deep Station";
                case TownId.GreyDeepStationWest: return "Grey West Deep Station";
                case TownId.GreyDeepStationSouth: return "Grey South Deep Station";
                case TownId.GreyDeepStationAbyss: return "Grey Abyss Deep Station";
                case TownId.GreyWaterStationFarNorth: return "Grey Far North Water Station";
                case TownId.GreyDeepStationNorthEast: return "Grey North-East Deep Station";
                case TownId.GreyDeepStationNorthWest: return "Grey North-West Deep Station";
                case TownId.GreyDeepStationSouthEast: return "Grey South-East Deep Station";
                case TownId.GreyDeepStationSouthWest: return "Grey South-West Deep Station";
                case TownId.GreyDeepStationFarSouth: return "Grey Far South Deep Station";
                case TownId.GreyNetor: return "Netor";
                case TownId.GreyZeta: return "Zeta";
                case TownId.GreyRoswell: return "Roswell";
                case TownId.GreyGreya: return "Greya";
                case TownId.GreySaucer: return "Saucer";
                case TownId.GreyMineCentral: return "Grey Mine Central";
                case TownId.GreyMineWestDrift: return "Grey West Drift";
                case TownId.GreyMineEastDrift: return "Grey East Drift";
                // 2026-12-08 (build #260): the 22 Bobolian towns —
                // same shape as Nivelian/Midorian (proposed creative names
                // Zoboon, Jakk, Umnar, Bobolia, Trada, Bazaar, Grumpa, Mercha; sky station "Zoboon Orbital" is a proposal), matching the
                // garage header and the DEST list. Only the 8 ground towns
                // + SkyStation are ever built — the water / deep / mine /
                // oil-rig cases are named too so the tables stay consistent
                // if a builder ever creates those zones.
                case TownId.BobolianZoboon: return "Zoboon";
                case TownId.BobolianJakk: return "Jakk";
                case TownId.BobolianUmnar: return "Umnar";
                case TownId.BobolianOilRig: return "Bobolian Oil Rig";
                case TownId.BobolianSkyStation: return "Zoboon Orbital";
                case TownId.BobolianWaterStation: return "Bobolian Water Station";
                case TownId.BobolianWaterStationNorth: return "Bobolian North Water Station";
                case TownId.BobolianWaterStationEast: return "Bobolian East Water Station";
                case TownId.BobolianWaterStationWest: return "Bobolian West Water Station";
                case TownId.BobolianDeepStationNorth: return "Bobolian North Deep Station";
                case TownId.BobolianDeepStationEast: return "Bobolian East Deep Station";
                case TownId.BobolianDeepStationWest: return "Bobolian West Deep Station";
                case TownId.BobolianDeepStationSouth: return "Bobolian South Deep Station";
                case TownId.BobolianDeepStationAbyss: return "Bobolian Abyss Deep Station";
                case TownId.BobolianWaterStationFarNorth: return "Bobolian Far North Water Station";
                case TownId.BobolianDeepStationNorthEast: return "Bobolian North-East Deep Station";
                case TownId.BobolianDeepStationNorthWest: return "Bobolian North-West Deep Station";
                case TownId.BobolianDeepStationSouthEast: return "Bobolian South-East Deep Station";
                case TownId.BobolianDeepStationSouthWest: return "Bobolian South-West Deep Station";
                case TownId.BobolianDeepStationFarSouth: return "Bobolian Far South Deep Station";
                case TownId.BobolianBobolia: return "Bobolia";
                case TownId.BobolianTrada: return "Trada";
                case TownId.BobolianBazaar: return "Bazaar";
                case TownId.BobolianGrumpa: return "Grumpa";
                case TownId.BobolianMercha: return "Mercha";
                case TownId.BobolianMineCentral: return "Bobolian Mine Central";
                case TownId.BobolianMineWestDrift: return "Bobolian West Drift";
                case TownId.BobolianMineEastDrift: return "Bobolian East Drift";
                // 2026-12-08 (build #260): the 22 Ceti towns —
                // same shape as Nivelian/Midorian (proposed creative names
                // Koiss, Hydra, Whala, Cetia, Coral, Pearl, Tidea, Marina; sky station "Koiss Orbital" is a proposal), matching the
                // garage header and the DEST list. Only the 8 ground towns
                // + SkyStation are ever built — the water / deep / mine /
                // oil-rig cases are named too so the tables stay consistent
                // if a builder ever creates those zones.
                case TownId.CetiKoiss: return "Koiss";
                case TownId.CetiHydra: return "Hydra";
                case TownId.CetiWhala: return "Whala";
                case TownId.CetiOilRig: return "Ceti Oil Rig";
                case TownId.CetiSkyStation: return "Koiss Orbital";
                case TownId.CetiWaterStation: return "Ceti Water Station";
                case TownId.CetiWaterStationNorth: return "Ceti North Water Station";
                case TownId.CetiWaterStationEast: return "Ceti East Water Station";
                case TownId.CetiWaterStationWest: return "Ceti West Water Station";
                case TownId.CetiDeepStationNorth: return "Ceti North Deep Station";
                case TownId.CetiDeepStationEast: return "Ceti East Deep Station";
                case TownId.CetiDeepStationWest: return "Ceti West Deep Station";
                case TownId.CetiDeepStationSouth: return "Ceti South Deep Station";
                case TownId.CetiDeepStationAbyss: return "Ceti Abyss Deep Station";
                case TownId.CetiWaterStationFarNorth: return "Ceti Far North Water Station";
                case TownId.CetiDeepStationNorthEast: return "Ceti North-East Deep Station";
                case TownId.CetiDeepStationNorthWest: return "Ceti North-West Deep Station";
                case TownId.CetiDeepStationSouthEast: return "Ceti South-East Deep Station";
                case TownId.CetiDeepStationSouthWest: return "Ceti South-West Deep Station";
                case TownId.CetiDeepStationFarSouth: return "Ceti Far South Deep Station";
                case TownId.CetiCetia: return "Cetia";
                case TownId.CetiCoral: return "Coral";
                case TownId.CetiPearl: return "Pearl";
                case TownId.CetiTidea: return "Tidea";
                case TownId.CetiMarina: return "Marina";
                case TownId.CetiMineCentral: return "Ceti Mine Central";
                case TownId.CetiMineWestDrift: return "Ceti West Drift";
                case TownId.CetiMineEastDrift: return "Ceti East Drift";
                // 2026-12-08 (build #260): the 22 Leonid towns —
                // same shape as Nivelian/Midorian (proposed creative names
                // Lion, Tiger, Leopard, Jaguar, Cheetah, Panther, Lynx, Puma; sky station "Edzoe VIII" is a proposal), matching the
                // garage header and the DEST list. Only the 8 ground towns
                // + SkyStation are ever built — the water / deep / mine /
                // oil-rig cases are named too so the tables stay consistent
                // if a builder ever creates those zones.
                case TownId.LeonidLion: return "Lion";
                case TownId.LeonidTiger: return "Tiger";
                case TownId.LeonidLeopard: return "Leopard";
                case TownId.LeonidOilRig: return "Leonid Oil Rig";
                case TownId.LeonidSkyStation: return "Edzoe VIII";
                case TownId.LeonidWaterStation: return "Leonid Water Station";
                case TownId.LeonidWaterStationNorth: return "Leonid North Water Station";
                case TownId.LeonidWaterStationEast: return "Leonid East Water Station";
                case TownId.LeonidWaterStationWest: return "Leonid West Water Station";
                case TownId.LeonidDeepStationNorth: return "Leonid North Deep Station";
                case TownId.LeonidDeepStationEast: return "Leonid East Deep Station";
                case TownId.LeonidDeepStationWest: return "Leonid West Deep Station";
                case TownId.LeonidDeepStationSouth: return "Leonid South Deep Station";
                case TownId.LeonidDeepStationAbyss: return "Leonid Abyss Deep Station";
                case TownId.LeonidWaterStationFarNorth: return "Leonid Far North Water Station";
                case TownId.LeonidDeepStationNorthEast: return "Leonid North-East Deep Station";
                case TownId.LeonidDeepStationNorthWest: return "Leonid North-West Deep Station";
                case TownId.LeonidDeepStationSouthEast: return "Leonid South-East Deep Station";
                case TownId.LeonidDeepStationSouthWest: return "Leonid South-West Deep Station";
                case TownId.LeonidDeepStationFarSouth: return "Leonid Far South Deep Station";
                case TownId.LeonidJaguar: return "Jaguar";
                case TownId.LeonidCheetah: return "Cheetah";
                case TownId.LeonidPanther: return "Panther";
                case TownId.LeonidLynx: return "Lynx";
                case TownId.LeonidPuma: return "Puma";
                case TownId.LeonidMineCentral: return "Leonid Mine Central";
                case TownId.LeonidMineWestDrift: return "Leonid West Drift";
                case TownId.LeonidMineEastDrift: return "Leonid East Drift";
                // 2026-12-08 (build #260): the 22 Occular towns —
                // same shape as Nivelian/Midorian (proposed creative names
                // Ocula, Iris, Pupil, Retina, Optica, Lens, Vista, Gaze; sky station "Ocula Orbital" is a proposal), matching the
                // garage header and the DEST list. Only the 8 ground towns
                // + SkyStation are ever built — the water / deep / mine /
                // oil-rig cases are named too so the tables stay consistent
                // if a builder ever creates those zones.
                case TownId.OccularOcula: return "Ocula";
                case TownId.OccularIris: return "Iris";
                case TownId.OccularPupil: return "Pupil";
                case TownId.OccularOilRig: return "Occular Oil Rig";
                case TownId.OccularSkyStation: return "Ocula Orbital";
                case TownId.OccularWaterStation: return "Occular Water Station";
                case TownId.OccularWaterStationNorth: return "Occular North Water Station";
                case TownId.OccularWaterStationEast: return "Occular East Water Station";
                case TownId.OccularWaterStationWest: return "Occular West Water Station";
                case TownId.OccularDeepStationNorth: return "Occular North Deep Station";
                case TownId.OccularDeepStationEast: return "Occular East Deep Station";
                case TownId.OccularDeepStationWest: return "Occular West Deep Station";
                case TownId.OccularDeepStationSouth: return "Occular South Deep Station";
                case TownId.OccularDeepStationAbyss: return "Occular Abyss Deep Station";
                case TownId.OccularWaterStationFarNorth: return "Occular Far North Water Station";
                case TownId.OccularDeepStationNorthEast: return "Occular North-East Deep Station";
                case TownId.OccularDeepStationNorthWest: return "Occular North-West Deep Station";
                case TownId.OccularDeepStationSouthEast: return "Occular South-East Deep Station";
                case TownId.OccularDeepStationSouthWest: return "Occular South-West Deep Station";
                case TownId.OccularDeepStationFarSouth: return "Occular Far South Deep Station";
                case TownId.OccularRetina: return "Retina";
                case TownId.OccularOptica: return "Optica";
                case TownId.OccularLens: return "Lens";
                case TownId.OccularVista: return "Vista";
                case TownId.OccularGaze: return "Gaze";
                case TownId.OccularMineCentral: return "Occular Mine Central";
                case TownId.OccularMineWestDrift: return "Occular West Drift";
                case TownId.OccularMineEastDrift: return "Occular East Drift";
                // 2026-12-08 (build #260): the 22 OldOnes towns —
                // same shape as Nivelian/Midorian (proposed creative names
                // Citadel, Relic, Elder, Monolith, Cache, Precursor, Ruin, Ancient; sky station "Old Ones Station" is a proposal), matching the
                // garage header and the DEST list. Only the 8 ground towns
                // + SkyStation are ever built — the water / deep / mine /
                // oil-rig cases are named too so the tables stay consistent
                // if a builder ever creates those zones.
                case TownId.OldOnesCitadel: return "Citadel";
                case TownId.OldOnesRelic: return "Relic";
                case TownId.OldOnesElder: return "Elder";
                case TownId.OldOnesOilRig: return "OldOnes Oil Rig";
                case TownId.OldOnesSkyStation: return "Old Ones Station";
                case TownId.OldOnesWaterStation: return "OldOnes Water Station";
                case TownId.OldOnesWaterStationNorth: return "OldOnes North Water Station";
                case TownId.OldOnesWaterStationEast: return "OldOnes East Water Station";
                case TownId.OldOnesWaterStationWest: return "OldOnes West Water Station";
                case TownId.OldOnesDeepStationNorth: return "OldOnes North Deep Station";
                case TownId.OldOnesDeepStationEast: return "OldOnes East Deep Station";
                case TownId.OldOnesDeepStationWest: return "OldOnes West Deep Station";
                case TownId.OldOnesDeepStationSouth: return "OldOnes South Deep Station";
                case TownId.OldOnesDeepStationAbyss: return "OldOnes Abyss Deep Station";
                case TownId.OldOnesWaterStationFarNorth: return "OldOnes Far North Water Station";
                case TownId.OldOnesDeepStationNorthEast: return "OldOnes North-East Deep Station";
                case TownId.OldOnesDeepStationNorthWest: return "OldOnes North-West Deep Station";
                case TownId.OldOnesDeepStationSouthEast: return "OldOnes South-East Deep Station";
                case TownId.OldOnesDeepStationSouthWest: return "OldOnes South-West Deep Station";
                case TownId.OldOnesDeepStationFarSouth: return "OldOnes Far South Deep Station";
                case TownId.OldOnesMonolith: return "Monolith";
                case TownId.OldOnesCache: return "Cache";
                case TownId.OldOnesPrecursor: return "Precursor";
                case TownId.OldOnesRuin: return "Ruin";
                case TownId.OldOnesAncient: return "Ancient";
                case TownId.OldOnesMineCentral: return "OldOnes Mine Central";
                case TownId.OldOnesMineWestDrift: return "OldOnes West Drift";
                case TownId.OldOnesMineEastDrift: return "OldOnes East Drift";
                // 2026-12-08 (build #264): the 22 Kaamo towns —
                // same shape as Nivelian/Midorian (casino-themed
                // ground towns Jackpot, Roulette, Blackjack, High
                // Roller, Monte Carlo, Neon Row, Double Down,
                // Snake Eyes; sky station "The House", matching
                // TownBuilder.cs). Only the 8 ground towns
                // + SkyStation are ever built — the water / deep / mine /
                // oil-rig cases are named too so the tables stay consistent
                // if a builder ever creates those zones.
                case TownId.KaamoJackpot: return "Jackpot";
                case TownId.KaamoRoulette: return "Roulette";
                case TownId.KaamoBlackjack: return "Blackjack";
                case TownId.KaamoOilRig: return "Kaamo Oil Rig";
                case TownId.KaamoSkyStation: return "The House";
                case TownId.KaamoWaterStation: return "Kaamo Water Station";
                case TownId.KaamoWaterStationNorth: return "Kaamo North Water Station";
                case TownId.KaamoWaterStationEast: return "Kaamo East Water Station";
                case TownId.KaamoWaterStationWest: return "Kaamo West Water Station";
                case TownId.KaamoDeepStationNorth: return "Kaamo North Deep Station";
                case TownId.KaamoDeepStationEast: return "Kaamo East Deep Station";
                case TownId.KaamoDeepStationWest: return "Kaamo West Deep Station";
                case TownId.KaamoDeepStationSouth: return "Kaamo South Deep Station";
                case TownId.KaamoDeepStationAbyss: return "Kaamo Abyss Deep Station";
                case TownId.KaamoWaterStationFarNorth: return "Kaamo Far North Water Station";
                case TownId.KaamoDeepStationNorthEast: return "Kaamo North-East Deep Station";
                case TownId.KaamoDeepStationNorthWest: return "Kaamo North-West Deep Station";
                case TownId.KaamoDeepStationSouthEast: return "Kaamo South-East Deep Station";
                case TownId.KaamoDeepStationSouthWest: return "Kaamo South-West Deep Station";
                case TownId.KaamoDeepStationFarSouth: return "Kaamo Far South Deep Station";
                case TownId.KaamoHighRoller: return "High Roller";
                case TownId.KaamoMonteCarlo: return "Monte Carlo";
                case TownId.KaamoNeonRow: return "Neon Row";
                case TownId.KaamoDoubleDown: return "Double Down";
                case TownId.KaamoSnakeEyes: return "Snake Eyes";
                case TownId.KaamoMineCentral: return "Kaamo Mine Central";
                case TownId.KaamoMineWestDrift: return "Kaamo West Drift";
                case TownId.KaamoMineEastDrift: return "Kaamo East Drift";
                // 2026-12-08 (build #266): the 22 Water towns —
                // same shape as Kaamo (creative water-themed
                // station names Abyss, Coral, Reef, Kelp, Marina,
                // Lagoon, Atoll, Nautilus, Benthic, Shoal, Trench,
                // Mariana, Hydro, Pelagic, Hadal, Brine, Vent,
                // Chasm, Nadir, matching the garage header and
                // the DEST list). All 19 stations are built —
                // the 3 mine slots are dormant but named too so
                // the tables stay consistent.
                case TownId.WaterAbyss: return "Abyss";
                case TownId.WaterCoral: return "Coral";
                case TownId.WaterReef: return "Reef";
                case TownId.WaterKelp: return "Kelp";
                case TownId.WaterMarina: return "Marina";
                case TownId.WaterLagoon: return "Lagoon";
                case TownId.WaterAtoll: return "Atoll";
                case TownId.WaterNautilus: return "Nautilus";
                case TownId.WaterBenthic: return "Benthic";
                case TownId.WaterShoal: return "Shoal";
                case TownId.WaterTrench: return "Trench";
                case TownId.WaterMariana: return "Mariana";
                case TownId.WaterHydro: return "Hydro";
                case TownId.WaterPelagic: return "Pelagic";
                case TownId.WaterHadal: return "Hadal";
                case TownId.WaterBrine: return "Brine";
                case TownId.WaterVent: return "Vent";
                case TownId.WaterChasm: return "Chasm";
                case TownId.WaterNadir: return "Nadir";
                case TownId.WaterMineCentral: return "Water Mine Central";
                case TownId.WaterMineWestDrift: return "Water West Drift";
                case TownId.WaterMineEastDrift: return "Water East Drift";
                // 2026-12-09 (build #307 — five Water oil rigs,
                // Jesse 01:11 EST): surface rigs across the ocean
                // top. Names follow the other worlds' rigs
                // ("<World> Oil Rig" / "<World> <Dir> Oil Rig" —
                // cf. "Nivelian North Water Station").
                case TownId.WaterOilRig: return "Water Oil Rig";
                case TownId.WaterOilRigNorth: return "Water North Oil Rig";
                case TownId.WaterOilRigEast: return "Water East Oil Rig";
                case TownId.WaterOilRigWest: return "Water West Oil Rig";
                case TownId.WaterOilRigFarNorth: return "Water Far North Oil Rig";
                // 2026-12-09 (build #307): the 28 Vossk2 towns — the source twin's display strings verbatim (copies reuse the source names; the world in the list row tells the two apart).
                case TownId.Vossk2Dusthaven: return "B'akrram";
                case TownId.Vossk2IronFlats: return "E'kkide";
                case TownId.Vossk2Rustport: return "Makke S'ik";
                case TownId.Vossk2OilRig: return "A'rk Oomk";
                case TownId.Vossk2SkyStation: return "Bak W'ok";
                case TownId.Vossk2WaterStation: return "Vu's";
                case TownId.Vossk2WaterStationNorth: return "Bor M'okk";
                case TownId.Vossk2WaterStationEast: return "Bak S'ondorr";
                case TownId.Vossk2WaterStationWest: return "Kan'Tarr";
                case TownId.Vossk2DeepStationNorth: return "S'porrk";
                case TownId.Vossk2DeepStationEast: return "Ukka N'ima";
                case TownId.Vossk2DeepStationWest: return "Ekrr U'rra";
                case TownId.Vossk2DeepStationSouth: return "K'ane";
                case TownId.Vossk2DeepStationAbyss: return "Narsaxa";
                case TownId.Vossk2Timberfall: return "Kkit S'ukk";
                case TownId.Vossk2Goldfield: return "L'ikirr";
                case TownId.Vossk2Canopy: return "S'inokk";
                case TownId.Vossk2Frostholm: return "F'err";
                case TownId.Vossk2Stonepeak: return "B'akka";
                case TownId.Vossk2MineCentral: return "B'errokk";
                case TownId.Vossk2MineWestDrift: return "Ga'kkrr";
                case TownId.Vossk2MineEastDrift: return "T'rry T'rry";
                case TownId.Vossk2WaterStationFarNorth: return "Me'tokka";
                case TownId.Vossk2DeepStationNorthEast: return "P'errka";
                case TownId.Vossk2DeepStationNorthWest: return "Ma'rrkka";
                case TownId.Vossk2DeepStationSouthEast: return "M'Ankk";
                case TownId.Vossk2DeepStationSouthWest: return "Va'lerrm";
                case TownId.Vossk2DeepStationFarSouth: return "O'muarkk";
                // 2026-12-09 (build #307): the 28 Nivelian2 towns — the source twin's display strings verbatim (copies reuse the source names; the world in the list row tells the two apart).
                case TownId.Nivelian2Nehebru: return "Nehébru";
                case TownId.Nivelian2Katashan: return "Katashán";
                case TownId.Nivelian2Velar: return "Vélar";
                case TownId.Nivelian2OilRig: return "Nivelian Oil Rig";
                case TownId.Nivelian2SkyStation: return "Azzura";
                case TownId.Nivelian2WaterStation: return "Nivelian Water Station";
                case TownId.Nivelian2WaterStationNorth: return "Nivelian North Water Station";
                case TownId.Nivelian2WaterStationEast: return "Nivelian East Water Station";
                case TownId.Nivelian2WaterStationWest: return "Nivelian West Water Station";
                case TownId.Nivelian2DeepStationNorth: return "Nivelian North Deep Station";
                case TownId.Nivelian2DeepStationEast: return "Nivelian East Deep Station";
                case TownId.Nivelian2DeepStationWest: return "Nivelian West Deep Station";
                case TownId.Nivelian2DeepStationSouth: return "Nivelian South Deep Station";
                case TownId.Nivelian2DeepStationAbyss: return "Nivelian Abyss Deep Station";
                case TownId.Nivelian2Sylvara: return "Sylvara";
                case TownId.Nivelian2Azzurra: return "Azzurra";
                case TownId.Nivelian2Caelum: return "Caelum";
                case TownId.Nivelian2Nivara: return "Nivara";
                case TownId.Nivelian2Thalassa: return "Thalassa";
                case TownId.Nivelian2MineCentral: return "Nivelian Mine Central";
                case TownId.Nivelian2MineWestDrift: return "Nivelian West Drift";
                case TownId.Nivelian2MineEastDrift: return "Nivelian East Drift";
                case TownId.Nivelian2WaterStationFarNorth: return "Nivelian Far North Water Station";
                case TownId.Nivelian2DeepStationNorthEast: return "Nivelian North-East Deep Station";
                case TownId.Nivelian2DeepStationNorthWest: return "Nivelian North-West Deep Station";
                case TownId.Nivelian2DeepStationSouthEast: return "Nivelian South-East Deep Station";
                case TownId.Nivelian2DeepStationSouthWest: return "Nivelian South-West Deep Station";
                case TownId.Nivelian2DeepStationFarSouth: return "Nivelian Far South Deep Station";
                // 2026-12-09 (build #307): the 28 Midorian2 towns — the source twin's display strings verbatim (copies reuse the source names; the world in the list row tells the two apart).
                case TownId.Midorian2VarHastra: return "Var Hastra";
                case TownId.Midorian2SaoNoma: return "Sao Noma";
                case TownId.Midorian2Aurum: return "Aurum";
                case TownId.Midorian2OilRig: return "Midorian Oil Rig";
                case TownId.Midorian2SkyStation: return "Aurea";
                case TownId.Midorian2WaterStation: return "Midorian Water Station";
                case TownId.Midorian2WaterStationNorth: return "Midorian North Water Station";
                case TownId.Midorian2WaterStationEast: return "Midorian East Water Station";
                case TownId.Midorian2WaterStationWest: return "Midorian West Water Station";
                case TownId.Midorian2DeepStationNorth: return "Midorian North Deep Station";
                case TownId.Midorian2DeepStationEast: return "Midorian East Deep Station";
                case TownId.Midorian2DeepStationWest: return "Midorian West Deep Station";
                case TownId.Midorian2DeepStationSouth: return "Midorian South Deep Station";
                case TownId.Midorian2DeepStationAbyss: return "Midorian Abyss Deep Station";
                case TownId.Midorian2Solara: return "Solara";
                case TownId.Midorian2Helios: return "Helios";
                case TownId.Midorian2Citrine: return "Citrine";
                case TownId.Midorian2Topaz: return "Topaz";
                case TownId.Midorian2Saffron: return "Saffron";
                case TownId.Midorian2MineCentral: return "Midorian Mine Central";
                case TownId.Midorian2MineWestDrift: return "Midorian West Drift";
                case TownId.Midorian2MineEastDrift: return "Midorian East Drift";
                case TownId.Midorian2WaterStationFarNorth: return "Midorian Far North Water Station";
                case TownId.Midorian2DeepStationNorthEast: return "Midorian North-East Deep Station";
                case TownId.Midorian2DeepStationNorthWest: return "Midorian North-West Deep Station";
                case TownId.Midorian2DeepStationSouthEast: return "Midorian South-East Deep Station";
                case TownId.Midorian2DeepStationSouthWest: return "Midorian South-West Deep Station";
                case TownId.Midorian2DeepStationFarSouth: return "Midorian Far South Deep Station";
                // 2026-12-09 (build #307): the 36 Pirate2 towns — the source twin's display strings verbatim (copies reuse the source names; the world in the list row tells the two apart).
                case TownId.Pirate2JackSparrow: return "Jack Sparrow";
                case TownId.Pirate2DaveyJones: return "Davey Jones";
                case TownId.Pirate2OneEyedWillie: return "One Eyed Willie";
                case TownId.Pirate2CaptainHook: return "Captain Hook";
                case TownId.Pirate2Blackbeard: return "Blackbeard";
                case TownId.Pirate2CaptainKidd: return "Captain Kidd";
                case TownId.Pirate2AnneBonny: return "Anne Bonny";
                case TownId.Pirate2HenryMorgan: return "Henry Morgan";
                case TownId.Pirate2LongJohnSilver: return "Long John Silver";
                case TownId.Pirate2CaptainFlint: return "Captain Flint";
                case TownId.Pirate2HectorBarbossa: return "Hector Barbossa";
                case TownId.Pirate2DreadPirateRoberts: return "Dread Pirate Roberts";
                case TownId.Pirate2CalicoJack: return "Calico Jack";
                case TownId.Pirate2BartholomewRoberts: return "Bartholomew Roberts";
                case TownId.Pirate2MaryRead: return "Mary Read";
                case TownId.Pirate2EdwardLow: return "Edward Low";
                case TownId.Pirate2OilRig: return "Pirate Oil Rig";
                case TownId.Pirate2SkyStation: return "The Crow's Nest";
                case TownId.Pirate2WaterStation: return "Pirate Water Station";
                case TownId.Pirate2WaterStationNorth: return "Pirate North Water Station";
                case TownId.Pirate2WaterStationEast: return "Pirate East Water Station";
                case TownId.Pirate2WaterStationWest: return "Pirate West Water Station";
                case TownId.Pirate2DeepStationNorth: return "Pirate North Deep Station";
                case TownId.Pirate2DeepStationEast: return "Pirate East Deep Station";
                case TownId.Pirate2DeepStationWest: return "Pirate West Deep Station";
                case TownId.Pirate2DeepStationSouth: return "Pirate South Deep Station";
                case TownId.Pirate2DeepStationAbyss: return "Pirate Abyss Deep Station";
                case TownId.Pirate2MineCentral: return "Pirate Mine Central";
                case TownId.Pirate2MineWestDrift: return "Pirate West Drift";
                case TownId.Pirate2MineEastDrift: return "Pirate East Drift";
                case TownId.Pirate2WaterStationFarNorth: return "Pirate Far North Water Station";
                case TownId.Pirate2DeepStationNorthEast: return "Pirate North-East Deep Station";
                case TownId.Pirate2DeepStationNorthWest: return "Pirate North-West Deep Station";
                case TownId.Pirate2DeepStationSouthEast: return "Pirate South-East Deep Station";
                case TownId.Pirate2DeepStationSouthWest: return "Pirate South-West Deep Station";
                case TownId.Pirate2DeepStationFarSouth: return "Pirate Far South Deep Station";
                // 2026-12-12 (build #377 — Sol planet worlds): the 28 Mercury towns —
                // ground towns Caloris, Hermes, Cinder, Scorch, Twilight, Umbra, Perihelion, Swift; sky station "Hermes Ring"
                // (the Kaamo "The House" proper-name shape); oil rig / water /
                // deep / mine names follow the Kaamo "<World> ..." style,
                // matching GarageUI.TownName.
                case TownId.MercuryCaloris: return "Caloris";
                case TownId.MercuryHermes: return "Hermes";
                case TownId.MercuryCinder: return "Cinder";
                case TownId.MercuryOilRig: return "Mercury Oil Rig";
                case TownId.MercurySkyStation: return "Hermes Ring";
                case TownId.MercuryWaterStation: return "Mercury Water Station";
                case TownId.MercuryWaterStationNorth: return "Mercury North Water Station";
                case TownId.MercuryWaterStationEast: return "Mercury East Water Station";
                case TownId.MercuryWaterStationWest: return "Mercury West Water Station";
                case TownId.MercuryDeepStationNorth: return "Mercury North Deep Station";
                case TownId.MercuryDeepStationEast: return "Mercury East Deep Station";
                case TownId.MercuryDeepStationWest: return "Mercury West Deep Station";
                case TownId.MercuryDeepStationSouth: return "Mercury South Deep Station";
                case TownId.MercuryDeepStationAbyss: return "Mercury Abyss Deep Station";
                case TownId.MercuryWaterStationFarNorth: return "Mercury Far North Water Station";
                case TownId.MercuryDeepStationNorthEast: return "Mercury North-East Deep Station";
                case TownId.MercuryDeepStationNorthWest: return "Mercury North-West Deep Station";
                case TownId.MercuryDeepStationSouthEast: return "Mercury South-East Deep Station";
                case TownId.MercuryDeepStationSouthWest: return "Mercury South-West Deep Station";
                case TownId.MercuryDeepStationFarSouth: return "Mercury Far South Deep Station";
                case TownId.MercuryScorch: return "Scorch";
                case TownId.MercuryTwilight: return "Twilight";
                case TownId.MercuryUmbra: return "Umbra";
                case TownId.MercuryPerihelion: return "Perihelion";
                case TownId.MercurySwift: return "Swift";
                case TownId.MercuryMineCentral: return "Mercury Mine Central";
                case TownId.MercuryMineWestDrift: return "Mercury West Drift";
                case TownId.MercuryMineEastDrift: return "Mercury East Drift";
                // 2026-12-12 (build #377 — Sol planet worlds): the 28 Venus towns —
                // ground towns Aphrodite, Ishtar, Veil, Acidia, Hesperus, Phosphor, Sulphur, Cythera; sky station "Hesperus Ring"
                // (the Kaamo "The House" proper-name shape); oil rig / water /
                // deep / mine names follow the Kaamo "<World> ..." style,
                // matching GarageUI.TownName.
                case TownId.VenusAphrodite: return "Aphrodite";
                case TownId.VenusIshtar: return "Ishtar";
                case TownId.VenusVeil: return "Veil";
                case TownId.VenusOilRig: return "Venus Oil Rig";
                case TownId.VenusSkyStation: return "Hesperus Ring";
                case TownId.VenusWaterStation: return "Venus Water Station";
                case TownId.VenusWaterStationNorth: return "Venus North Water Station";
                case TownId.VenusWaterStationEast: return "Venus East Water Station";
                case TownId.VenusWaterStationWest: return "Venus West Water Station";
                case TownId.VenusDeepStationNorth: return "Venus North Deep Station";
                case TownId.VenusDeepStationEast: return "Venus East Deep Station";
                case TownId.VenusDeepStationWest: return "Venus West Deep Station";
                case TownId.VenusDeepStationSouth: return "Venus South Deep Station";
                case TownId.VenusDeepStationAbyss: return "Venus Abyss Deep Station";
                case TownId.VenusWaterStationFarNorth: return "Venus Far North Water Station";
                case TownId.VenusDeepStationNorthEast: return "Venus North-East Deep Station";
                case TownId.VenusDeepStationNorthWest: return "Venus North-West Deep Station";
                case TownId.VenusDeepStationSouthEast: return "Venus South-East Deep Station";
                case TownId.VenusDeepStationSouthWest: return "Venus South-West Deep Station";
                case TownId.VenusDeepStationFarSouth: return "Venus Far South Deep Station";
                case TownId.VenusAcidia: return "Acidia";
                case TownId.VenusHesperus: return "Hesperus";
                case TownId.VenusPhosphor: return "Phosphor";
                case TownId.VenusSulphur: return "Sulphur";
                case TownId.VenusCythera: return "Cythera";
                case TownId.VenusMineCentral: return "Venus Mine Central";
                case TownId.VenusMineWestDrift: return "Venus West Drift";
                case TownId.VenusMineEastDrift: return "Venus East Drift";
                // 2026-12-12 (build #377 — Sol planet worlds): the 28 Jupiter towns —
                // ground towns Io, Europa, Ganymede, Callisto, Amalthea, Himalia, Elara, Pasiphae; sky station "Red Spot Station"
                // (the Kaamo "The House" proper-name shape); oil rig / water /
                // deep / mine names follow the Kaamo "<World> ..." style,
                // matching GarageUI.TownName.
                case TownId.JupiterIo: return "Io";
                case TownId.JupiterEuropa: return "Europa";
                case TownId.JupiterGanymede: return "Ganymede";
                case TownId.JupiterOilRig: return "Jupiter Oil Rig";
                case TownId.JupiterSkyStation: return "Red Spot Station";
                case TownId.JupiterWaterStation: return "Jupiter Water Station";
                case TownId.JupiterWaterStationNorth: return "Jupiter North Water Station";
                case TownId.JupiterWaterStationEast: return "Jupiter East Water Station";
                case TownId.JupiterWaterStationWest: return "Jupiter West Water Station";
                case TownId.JupiterDeepStationNorth: return "Jupiter North Deep Station";
                case TownId.JupiterDeepStationEast: return "Jupiter East Deep Station";
                case TownId.JupiterDeepStationWest: return "Jupiter West Deep Station";
                case TownId.JupiterDeepStationSouth: return "Jupiter South Deep Station";
                case TownId.JupiterDeepStationAbyss: return "Jupiter Abyss Deep Station";
                case TownId.JupiterWaterStationFarNorth: return "Jupiter Far North Water Station";
                case TownId.JupiterDeepStationNorthEast: return "Jupiter North-East Deep Station";
                case TownId.JupiterDeepStationNorthWest: return "Jupiter North-West Deep Station";
                case TownId.JupiterDeepStationSouthEast: return "Jupiter South-East Deep Station";
                case TownId.JupiterDeepStationSouthWest: return "Jupiter South-West Deep Station";
                case TownId.JupiterDeepStationFarSouth: return "Jupiter Far South Deep Station";
                case TownId.JupiterCallisto: return "Callisto";
                case TownId.JupiterAmalthea: return "Amalthea";
                case TownId.JupiterHimalia: return "Himalia";
                case TownId.JupiterElara: return "Elara";
                case TownId.JupiterPasiphae: return "Pasiphae";
                case TownId.JupiterMineCentral: return "Jupiter Mine Central";
                case TownId.JupiterMineWestDrift: return "Jupiter West Drift";
                case TownId.JupiterMineEastDrift: return "Jupiter East Drift";
                // 2026-12-12 (build #377 — Sol planet worlds): the 28 Saturn towns —
                // ground towns Titan, Enceladus, Rhea, Iapetus, Dione, Tethys, Mimas, Phoebe; sky station "Ring Station"
                // (the Kaamo "The House" proper-name shape); oil rig / water /
                // deep / mine names follow the Kaamo "<World> ..." style,
                // matching GarageUI.TownName.
                case TownId.SaturnTitan: return "Titan";
                case TownId.SaturnEnceladus: return "Enceladus";
                case TownId.SaturnRhea: return "Rhea";
                case TownId.SaturnOilRig: return "Saturn Oil Rig";
                case TownId.SaturnSkyStation: return "Ring Station";
                case TownId.SaturnWaterStation: return "Saturn Water Station";
                case TownId.SaturnWaterStationNorth: return "Saturn North Water Station";
                case TownId.SaturnWaterStationEast: return "Saturn East Water Station";
                case TownId.SaturnWaterStationWest: return "Saturn West Water Station";
                case TownId.SaturnDeepStationNorth: return "Saturn North Deep Station";
                case TownId.SaturnDeepStationEast: return "Saturn East Deep Station";
                case TownId.SaturnDeepStationWest: return "Saturn West Deep Station";
                case TownId.SaturnDeepStationSouth: return "Saturn South Deep Station";
                case TownId.SaturnDeepStationAbyss: return "Saturn Abyss Deep Station";
                case TownId.SaturnWaterStationFarNorth: return "Saturn Far North Water Station";
                case TownId.SaturnDeepStationNorthEast: return "Saturn North-East Deep Station";
                case TownId.SaturnDeepStationNorthWest: return "Saturn North-West Deep Station";
                case TownId.SaturnDeepStationSouthEast: return "Saturn South-East Deep Station";
                case TownId.SaturnDeepStationSouthWest: return "Saturn South-West Deep Station";
                case TownId.SaturnDeepStationFarSouth: return "Saturn Far South Deep Station";
                case TownId.SaturnIapetus: return "Iapetus";
                case TownId.SaturnDione: return "Dione";
                case TownId.SaturnTethys: return "Tethys";
                case TownId.SaturnMimas: return "Mimas";
                case TownId.SaturnPhoebe: return "Phoebe";
                case TownId.SaturnMineCentral: return "Saturn Mine Central";
                case TownId.SaturnMineWestDrift: return "Saturn West Drift";
                case TownId.SaturnMineEastDrift: return "Saturn East Drift";
                // 2026-12-12 (build #377 — Sol planet worlds): the 28 Uranus towns —
                // ground towns Titania, Oberon, Umbriel, Ariel, Miranda, Puck, Portia, Rosalind; sky station "Miranda Ring"
                // (the Kaamo "The House" proper-name shape); oil rig / water /
                // deep / mine names follow the Kaamo "<World> ..." style,
                // matching GarageUI.TownName.
                case TownId.UranusTitania: return "Titania";
                case TownId.UranusOberon: return "Oberon";
                case TownId.UranusUmbriel: return "Umbriel";
                case TownId.UranusOilRig: return "Uranus Oil Rig";
                case TownId.UranusSkyStation: return "Miranda Ring";
                case TownId.UranusWaterStation: return "Uranus Water Station";
                case TownId.UranusWaterStationNorth: return "Uranus North Water Station";
                case TownId.UranusWaterStationEast: return "Uranus East Water Station";
                case TownId.UranusWaterStationWest: return "Uranus West Water Station";
                case TownId.UranusDeepStationNorth: return "Uranus North Deep Station";
                case TownId.UranusDeepStationEast: return "Uranus East Deep Station";
                case TownId.UranusDeepStationWest: return "Uranus West Deep Station";
                case TownId.UranusDeepStationSouth: return "Uranus South Deep Station";
                case TownId.UranusDeepStationAbyss: return "Uranus Abyss Deep Station";
                case TownId.UranusWaterStationFarNorth: return "Uranus Far North Water Station";
                case TownId.UranusDeepStationNorthEast: return "Uranus North-East Deep Station";
                case TownId.UranusDeepStationNorthWest: return "Uranus North-West Deep Station";
                case TownId.UranusDeepStationSouthEast: return "Uranus South-East Deep Station";
                case TownId.UranusDeepStationSouthWest: return "Uranus South-West Deep Station";
                case TownId.UranusDeepStationFarSouth: return "Uranus Far South Deep Station";
                case TownId.UranusAriel: return "Ariel";
                case TownId.UranusMiranda: return "Miranda";
                case TownId.UranusPuck: return "Puck";
                case TownId.UranusPortia: return "Portia";
                case TownId.UranusRosalind: return "Rosalind";
                case TownId.UranusMineCentral: return "Uranus Mine Central";
                case TownId.UranusMineWestDrift: return "Uranus West Drift";
                case TownId.UranusMineEastDrift: return "Uranus East Drift";
                // 2026-12-12 (build #377 — Sol planet worlds): the 28 Neptune towns —
                // ground towns Triton, Proteus, Nereid, Larissa, Despina, Galatea, Naiad, Sao; sky station "Triton Ring"
                // (the Kaamo "The House" proper-name shape); oil rig / water /
                // deep / mine names follow the Kaamo "<World> ..." style,
                // matching GarageUI.TownName.
                case TownId.NeptuneTriton: return "Triton";
                case TownId.NeptuneProteus: return "Proteus";
                case TownId.NeptuneNereid: return "Nereid";
                case TownId.NeptuneOilRig: return "Neptune Oil Rig";
                case TownId.NeptuneSkyStation: return "Triton Ring";
                case TownId.NeptuneWaterStation: return "Neptune Water Station";
                case TownId.NeptuneWaterStationNorth: return "Neptune North Water Station";
                case TownId.NeptuneWaterStationEast: return "Neptune East Water Station";
                case TownId.NeptuneWaterStationWest: return "Neptune West Water Station";
                case TownId.NeptuneDeepStationNorth: return "Neptune North Deep Station";
                case TownId.NeptuneDeepStationEast: return "Neptune East Deep Station";
                case TownId.NeptuneDeepStationWest: return "Neptune West Deep Station";
                case TownId.NeptuneDeepStationSouth: return "Neptune South Deep Station";
                case TownId.NeptuneDeepStationAbyss: return "Neptune Abyss Deep Station";
                case TownId.NeptuneWaterStationFarNorth: return "Neptune Far North Water Station";
                case TownId.NeptuneDeepStationNorthEast: return "Neptune North-East Deep Station";
                case TownId.NeptuneDeepStationNorthWest: return "Neptune North-West Deep Station";
                case TownId.NeptuneDeepStationSouthEast: return "Neptune South-East Deep Station";
                case TownId.NeptuneDeepStationSouthWest: return "Neptune South-West Deep Station";
                case TownId.NeptuneDeepStationFarSouth: return "Neptune Far South Deep Station";
                case TownId.NeptuneLarissa: return "Larissa";
                case TownId.NeptuneDespina: return "Despina";
                case TownId.NeptuneGalatea: return "Galatea";
                case TownId.NeptuneNaiad: return "Naiad";
                case TownId.NeptuneSao: return "Sao";
                case TownId.NeptuneMineCentral: return "Neptune Mine Central";
                case TownId.NeptuneMineWestDrift: return "Neptune West Drift";
                case TownId.NeptuneMineEastDrift: return "Neptune East Drift";
                // 2026-12-12 (build #377 — Sol planet worlds): the 28 Pluto towns —
                // ground towns Charon, Styx, Nix, Kerberos, Hydra, Tombaugh, Heart, Kuiper; sky station "Charon Ring"
                // (the Kaamo "The House" proper-name shape); oil rig / water /
                // deep / mine names follow the Kaamo "<World> ..." style,
                // matching GarageUI.TownName.
                case TownId.PlutoCharon: return "Charon";
                case TownId.PlutoStyx: return "Styx";
                case TownId.PlutoNix: return "Nix";
                case TownId.PlutoOilRig: return "Pluto Oil Rig";
                case TownId.PlutoSkyStation: return "Charon Ring";
                case TownId.PlutoWaterStation: return "Pluto Water Station";
                case TownId.PlutoWaterStationNorth: return "Pluto North Water Station";
                case TownId.PlutoWaterStationEast: return "Pluto East Water Station";
                case TownId.PlutoWaterStationWest: return "Pluto West Water Station";
                case TownId.PlutoDeepStationNorth: return "Pluto North Deep Station";
                case TownId.PlutoDeepStationEast: return "Pluto East Deep Station";
                case TownId.PlutoDeepStationWest: return "Pluto West Deep Station";
                case TownId.PlutoDeepStationSouth: return "Pluto South Deep Station";
                case TownId.PlutoDeepStationAbyss: return "Pluto Abyss Deep Station";
                case TownId.PlutoWaterStationFarNorth: return "Pluto Far North Water Station";
                case TownId.PlutoDeepStationNorthEast: return "Pluto North-East Deep Station";
                case TownId.PlutoDeepStationNorthWest: return "Pluto North-West Deep Station";
                case TownId.PlutoDeepStationSouthEast: return "Pluto South-East Deep Station";
                case TownId.PlutoDeepStationSouthWest: return "Pluto South-West Deep Station";
                case TownId.PlutoDeepStationFarSouth: return "Pluto Far South Deep Station";
                case TownId.PlutoKerberos: return "Kerberos";
                case TownId.PlutoHydra: return "Hydra";
                case TownId.PlutoTombaugh: return "Tombaugh";
                case TownId.PlutoHeart: return "Heart";
                case TownId.PlutoKuiper: return "Kuiper";
                case TownId.PlutoMineCentral: return "Pluto Mine Central";
                case TownId.PlutoMineWestDrift: return "Pluto West Drift";
                case TownId.PlutoMineEastDrift: return "Pluto East Drift";
                // 2026-12-13 (build #383): the 28 Earth towns — Terran-twin
                // ground names, Earth-prefixed station names.
                case TownId.EarthDusthaven: return "Dusthaven";
                case TownId.EarthIronFlats: return "Iron Flats";
                case TownId.EarthRustport: return "Rustport";
                case TownId.EarthOilRig: return "Earth Oil Rig";
                case TownId.EarthSkyStation: return "Earth Sky Station";
                case TownId.EarthWaterStation: return "Water Station";
                case TownId.EarthWaterStationNorth: return "North Water Station";
                case TownId.EarthWaterStationEast: return "East Water Station";
                case TownId.EarthWaterStationWest: return "West Water Station";
                case TownId.EarthDeepStationNorth: return "North Deep Station";
                case TownId.EarthDeepStationEast: return "East Deep Station";
                case TownId.EarthDeepStationWest: return "West Deep Station";
                case TownId.EarthDeepStationSouth: return "Faithful Rebels";
                case TownId.EarthDeepStationAbyss: return "Abyss Deep Station";
                case TownId.EarthWaterStationFarNorth: return "Far North Water Station";
                case TownId.EarthDeepStationNorthEast: return "North-East Deep Station";
                case TownId.EarthDeepStationNorthWest: return "North-West Deep Station";
                case TownId.EarthDeepStationSouthEast: return "South-East Deep Station";
                case TownId.EarthDeepStationSouthWest: return "South-West Deep Station";
                case TownId.EarthDeepStationFarSouth: return "Far South Deep Station";
                case TownId.EarthTimberfall: return "Timberfall";
                case TownId.EarthGoldfield: return "Goldfield";
                case TownId.EarthCanopy: return "Canopy";
                case TownId.EarthFrostholm: return "Frostholm";
                case TownId.EarthStonepeak: return "Stonepeak";
                case TownId.EarthMineCentral: return "Earth Mine Central";
                case TownId.EarthMineWestDrift: return "Earth West Drift";
                case TownId.EarthMineEastDrift: return "Earth East Drift";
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
                case MissionType.Escort: return "Escort";
                case MissionType.DestroyPirates: return "Destroy Pirates";
                case MissionType.SpaceWaste: return "Space Waste";
                case MissionType.CommodityRequest: return "Commodity Request";
                case MissionType.MissingFolder: return "Missing Folder";
                case MissionType.AsteroidMining: return "Asteroid Mining";
                case MissionType.Patrol: return "Patrol";
                case MissionType.Rescue: return "Rescue";
                case MissionType.PassengerTransport: return "Passenger Transport";
                case MissionType.BlockadeRun: return "Blockade Run";
                case MissionType.Salvage: return "Salvage";
                case MissionType.Race: return "Race";
                default: return StoryCampaign.TypeLabel(type);
            }
        }

        public static string BuildTitle(MissionType type, TownId from, TownId to,
            CommodityId commodity, int qty, bool isStory, int storyStep)
        {
            if (isStory)
            {
                switch (storyStep)
                {
                    case 1: return "First Run — Every Planet Calling";
                    case 2: return "Ambushed Under a Torn Sky";
                    case 3: return "The Informant — Wormhole Cadence";
                    case 4: return "Smuggler's Trail — Guns for the Convoy";
                    case 5: return "Siege of Iron Flats";
                    case 6: return "The Last Convoy";
                    case 7: return "Vex's Last Flight";
                    default:
                        return StoryCampaign.IsCampaignStep(storyStep)
                            ? StoryCampaign.TitleForStep(storyStep)
                            : "Story Mission";
                }
            }
            switch (type)
            {
                case MissionType.Delivery:
                    // 2026-12-08 (build #297 — cross-world missions):
                    // a delivery to another world says so in the
                    // title — the player must know the run needs
                    // travel. The world name is derived from from/to
                    // (same fields the save rebuild uses), so titles
                    // rebuilt on load agree with the board. Ocean
                    // boards overwrite the title with their own
                    // Deep text, so this never leaks there.
                    if (WorldData.WorldOf(from) != WorldData.WorldOf(to))
                    {
                        return "Deliver " + qty + " " + CommodityName(commodity)
                            + " to " + GalaxyTravel.DisplayName(WorldData.WorldOf(to));
                    }
                    return "Deliver " + qty + " " + CommodityName(commodity);
                case MissionType.Bounty:
                    return "Destroy " + qty + " raiders";
                case MissionType.Scan:
                    return "Scan the old relay";
                case MissionType.Escort:
                    return "Escort the freighter to " + TownName(to);
                case MissionType.DestroyPirates:
                    return "Destroy " + qty + " pirates";
                case MissionType.SpaceWaste:
                    return "Destroy space waste (" + qty + " t)";
                case MissionType.CommodityRequest:
                    return "Wanted: " + qty + " " + CommodityName(commodity);
                case MissionType.MissingFolder:
                    return "Find the missing folder";
                case MissionType.AsteroidMining:
                    return "Mine " + qty + " t of asteroid ore";
                case MissionType.Patrol:
                    return "Patrol the " + TownName(from) + " approaches";
                case MissionType.Rescue:
                    return "Rescue the stranded ship";
                case MissionType.PassengerTransport:
                    return "Carry passengers to " + TownName(to);
                case MissionType.BlockadeRun:
                    return "Blockade run to " + TownName(to);
                case MissionType.Salvage:
                    return "Salvage " + qty + " t of scrap";
                case MissionType.Race:
                    return MissionManager.RaceEnvironmentName(qty)
                        + " race - beat the rival";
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
                        + TownName(from) + " to " + TownName(to) + " for the Iron Convoy. Void incursions are falling on home planets and every planet is calling for help — Mara is counting on you, Keith.";
                    case 2: return "Destroy " + qty + " Rustjackal pirate raiders near the " + TownName(to) + " road. Vex is using the Void incursions as cover — answer the town's call for help.";
                    case 3: return "Scan the old relay and recover the raider frequency list for Kess, the Grey informant — it may carry the wormhole cadence behind the Void incursions.";
                    case 4: return "Carry " + qty + " " + CommodityName(commodity) + " from "
                        + TownName(from) + " to " + TownName(to) + " — Deep Science escort guns, brokered by Orrux, so the convoy can shoot back at raiders and Void alike. No questions asked.";
                    case 5: return "Destroy " + qty + " raiders attacking " + TownName(to) + " — Vex's Black Guard-backed assault, timed with the Void terror falling on home planets.";
                    case 6: return "Carry " + qty + " " + CommodityName(commodity) + " from "
                        + TownName(from) + " to " + TownName(to)
                        + ", then deal with Vex when he ambushes you on the road — the Voids ride with him, and their wormholes open wherever he points.";
                    case 7: return "Battle Vex in his purple Flying Car and destroy his 10 Void Wingmen over the Rustport road.";
                    default:
                        return StoryCampaign.IsCampaignStep(storyStep)
                            ? StoryCampaign.DescriptionForStep(storyStep)
                            : "Story mission.";
                }
            }
            switch (type)
            {
                case MissionType.Delivery:
                    // 2026-12-08 (build #297 — cross-world missions):
                    // a delivery to another world names the town AND
                    // the world, and says how to get there — the
                    // player must never guess. Same derivation as the
                    // title (from/to), so load-rebuilt text agrees.
                    if (WorldData.WorldOf(from) != WorldData.WorldOf(to))
                    {
                        return "Carry " + qty + " " + CommodityName(commodity) + " to the hangar in "
                            + TownName(to) + " on " + GalaxyTravel.DisplayName(WorldData.WorldOf(to))
                            + " — a cross-world run. Travel by jump gate or Khador Drive. Completes on arrival with the cargo aboard.";
                    }
                    return "Carry " + qty + " " + CommodityName(commodity) + " to the hangar in "
                        + TownName(to) + ". Completes on arrival with the cargo aboard.";
                case MissionType.Bounty:
                    return "Destroy " + qty + " raiders, anywhere in the Dustlands.";
                case MissionType.Scan:
                    return "Drive to the marked point and stay within 15 m for 3 s to scan it.";
                case MissionType.Escort:
                    return "A faction freighter is flying the marked route to "
                        + TownName(to) + " and pirates are hunting it. Stay within "
                        + "500 m of the freighter and destroy its attackers until "
                        + "it reaches safety. If the freighter is destroyed, the "
                        + "mission fails.";
                case MissionType.DestroyPirates:
                    return "Pirate ships are raiding traffic near the marked point. "
                        + "Destroy " + qty + " of them.";
                case MissionType.SpaceWaste:
                    return "Destroy the marked space waste, then tractor the "
                        + "Space Waste into your cargo hold (" + qty + " t). "
                        + "Space Waste can be bought and sold in hangars like "
                        + "any commodity.";
                case MissionType.CommodityRequest:
                    return TownName(to) + " urgently needs " + qty + " "
                        + CommodityName(commodity) + ". Buy or haul it from "
                        + "anywhere and deliver it to the hangar there — the "
                        + "request pays well above market.";
                case MissionType.MissingFolder:
                    return "A courier lost a data folder somewhere in this system. "
                        + "Search the marked area and stay within 25 m for 3 s "
                        + "to recover it.";
                case MissionType.AsteroidMining:
                    return "Mine asteroid ore in space (drill locked rocks) and "
                        + "tractor in " + qty + " t of ore. Any asteroid ore counts.";
                case MissionType.Patrol:
                    return "Fly the three marked patrol points in order, staying "
                        + "within 60 m of each. Pirates may test the patrol.";
                case MissionType.Rescue:
                    return "A ship is stranded at the marked point with failing "
                        + "life support. Stay within 40 m for 5 s to transfer "
                        + "power and crew.";
                case MissionType.PassengerTransport:
                    return "Carry " + qty + " passengers to " + TownName(to)
                        + ". You need fitted cabin capacity for them. Completes "
                        + "on arrival at the hangar.";
                case MissionType.BlockadeRun:
                    return "Pirates are blockading " + TownName(to) + ". Carry "
                        + qty + " " + CommodityName(commodity) + " through to "
                        + "its hangar — expect to be attacked on the way in.";
                case MissionType.Race:
                    return "Race a rival vehicle in the "
                        + MissionManager.RaceEnvironmentName(qty).ToLower()
                        + ". Go to the marked start checkpoint in that "
                        + "environment - the race starts when you arrive. "
                        + "First vehicle to the finish checkpoint wins "
                        + "the substantial credit reward; if your rival "
                        + "gets there first, the race is lost.";
                case MissionType.Salvage:
                    return "Recover " + qty + " t of Scrap Metal from wrecks and "
                        + "tractor drops, then keep it aboard — salvage crews "
                        + "pay on the spot.";
                default:
                    return string.Empty;
            }
        }
    }
}
