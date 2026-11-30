// Groundfire — shared enums + world layout constants (DESIGN.md §1, §10).
// Android-only build (scope change 2026-11-27). No desktop-specific code here.
using UnityEngine;

namespace Groundfire
{
    // 2026-11-29 (Jesse): ocean/sky/deep-water stations act as
    // garages. Appended AFTER the towns so old saves (which store
    // town as an int) are unaffected. The jump-gate/space agent's
    // space station appends after these.
    public enum TownId { Dusthaven, IronFlats, Rustport, OilRig, SkyStation, WaterStation }

    public enum CommodityId { Scrap, FuelCells, Rations, MedKits, MachineParts, Water, Electronics, Luxuries }

    public enum MissionType { Delivery, Bounty, Scan }

    // 2026-11-29 garagevehicles: 17 converted GLB vehicles APPENDED (never
    // insert - the int values are stored in saves). Warthog = 20 and
    // CyberpunkTruck = 21 are the next values, reserved for when their
    // Sketchfab GLBs land (pending download, NOT in this build).
    // MagicSchoolBus = 215 and MagicSchoolBusNormal = 216 (explicit —
    // values 22-214 belong to the gof2/gof1/VoidCarrierV2/Space
    // Commander/GoF3/submarine bands; 215 was the hypothetical tanker1 /
    // Drive-1 slot, now claimed by the space bus, 216 by the normal bus
    // — tanker1 / Drive-1 start at 217+ if they ever land).
    public enum VehicleId { Duster, Bulwark, Mammoth, DeLorean, Batmobile,
        Nemesis, TerzoMillennio, MercHovercar, CyberpunkHovercar, FlyingCar,
        SciFiCar, TronCitizenCar, RetroCar, FutureCar, Whaler, CyberpunkCar,
        Corvette, MuscleCar, PoliceCar, CyberpunkCar2, MagicSchoolBus = 215,
        MagicSchoolBusNormal = 216,
    // 2026-11-29 gof2ships: 59 stock Galaxy on Fire 2 ships APPENDED (never
    // insert - the int values are stored in saves). Values 22..80 are claimed
    // by this file; the GoF1 / Space Commander / submarine / Drive agents start
    // at 81+. Dummies 13/14/15/50/53 (name "-" in ships.bin) are NOT ships.
        Gof2Betty = 22, Gof2Teneta = 23, Gof2Hiro = 24, Gof2Badger = 25,
        Gof2Dace = 26, Gof2Inflict = 27, Gof2Hector = 28, Gof2Anaan = 29,
        Gof2VoidX = 30, Gof2HSoc = 31, Gof2Phantom = 32, Gof2Hernstein = 33,
        Gof2Type43 = 34, Gof2Kinzer = 35, Gof2Ward = 36, Gof2Hatsuyuki = 37,
        Gof2NuyangII = 38, Gof2Cicero = 39, Gof2Aegir = 40, Gof2Groza = 41,
        Gof2Azov = 42, Gof2Velasco = 43, Gof2Tyrion = 44, Gof2Hera = 45,
        Gof2Taipan = 46, Gof2Veteran = 47, Gof2Mantis = 48, Gof2BergerCrossXT = 49,
        Gof2Salvhn = 50, Gof2Wasp = 51, Gof2Furious = 52, Gof2Razor6 = 53,
        Gof2NightOwl = 54, Gof2Cormorant = 55, Gof2Cronus = 56, Gof2Typhon = 57,
        Gof2SKanarr = 58, Gof2Nemesis = 59, Gof2KSuukk = 60, Gof2VolNoor = 61,
        Gof2Wraith = 62, Gof2Specter = 63, Gof2Bloodstar = 64, Gof2BlueFyre = 65,
        Gof2GatorCustom = 66, Gof2Amboss = 67, Gof2Scimitar = 68, Gof2Rhino = 69,
        Gof2Gryphon = 70, Gof2Nasrrk = 71, Gof2GrozaMkII = 72,
        Gof2BergerCrossSpecial = 73, Gof2KinzerRS = 74, Gof2PhantomXT = 75,
        Gof2TenetaRED = 76, Gof2Darkzov = 77, Gof2Ghost = 78, Gof2DarkAngel = 79,
        Gof2NTirrk = 80,
    // 2026-11-29 gof1ships: 17 Galaxy on Fire 1 ships APPENDED (never
    // insert - the int values are stored in saves). Values 81..97 are
    // claimed by this file; driveships2 (Void Carrier V2) = 98;
    // the Space Commander / submarine / Drive-1 agents start at 99+.
    // Warthog = 20 and CyberpunkTruck = 21 stay reserved (bare names -
    // their Sketchfab GLBs have not landed).
        Icarus = 81, Centaur = 82, Hiro = 83, Hawk = 84,
        HSoc = 85, Phantom = 86, Ward = 87, Groza = 88,
        Hera = 89, Razor6 = 90, Fury = 91, Wraith = 92,
        Draaken = 93, Rhino = 94, Gryphon = 95, Nasrrk = 96,
        Skanarr = 97,
        // 2026-11-29 driveships2: Void Carrier V2 = 98 (first value of
        // the agreed 98+ band; gof2ships claimed 22..80, gof1ships
        // 81..97). Warthog = 20 and CyberpunkTruck = 21 stay reserved
        // (bare names — their Sketchfab GLBs have not landed).
    // 2026-11-29 spacecommander: 26 Space Commander War and Trade ships
    // APPENDED (never insert - the int values are stored in saves).
    // Values 99..124, roster order. GoF3 starts at 125; submarine at 204.
    // All 26 converted from the official Play v1.7.1 base.apk —
    // no PENDING patch remains (the 9 ships missing from v1.5.3
    // were all recovered from base.apk).
        VoidCarrierV2 = 98,
        SCVulture = 99, SCHawk, SCEagle, SCHornet, SCCobra, SCManta, SCBlackSwan,
        SCViper, SCMamba, SCPretorian, SCCaesar, SCBrutus, SCTriad, SCQuad,
        SCDoomRider, SCExecutor, SCApocalypse, SCGodzilla, SCRodan, SCGidorah,
        SCGorilla, SCRhino, SCHippo, SCRex, SCBronto, SCMule,
    // 2026-11-29 driveships (GoF3): 79 Galaxy on Fire 3: Manticore
    // ships APPENDED (never insert - the int values are stored in
    // saves). Values 125..203 are claimed by this file; the submarine
    // agent starts at 204+. Space Commander took 99..124, driveships2
    // VoidCarrierV2 = 98 sits earlier in the file, right after
    // CyberpunkCar2; Warthog = 20 and CyberpunkTruck = 21 stay
    // reserved (bare names - their Sketchfab GLBs have not landed).
        Gof3Inouac600 = 125, Gof3Inouac601 = 126, Gof3Nivelian201 = 127, Gof3Nivelian201Blackred = 128,
        Gof3Nivelian201Gold = 129, Gof3Nivelian201Grgath = 130, Gof3Nivelian205 = 131, Gof3Nivelian205Gold = 132,
        Gof3Nivelian206 = 133, Gof3Nivelian206Gold = 134, Gof3Nivelian206Moornta2 = 135, Gof3Nivelian207 = 136,
        Gof3Nivelian207Gold = 137, Gof3Nivelian208 = 138, Gof3Nivelian208Gold = 139, Gof3Nivelian208Mkktbkkt = 140,
        Gof3Nivelian208Sutoeshii = 141, Gof3Nivelian209 = 142, Gof3Nivelian209Gold = 143, Gof3Nivelian210 = 144,
        Gof3Nivelian210Gold = 145, Gof3Nivelian220 = 146, Gof3Nivelian221 = 147, Gof3Nivelian222 = 148,
        Gof3Nivelian222Gold = 149, Gof3Nivelian222KhadorE2017s03 = 150, Gof3Retro000 = 151, Gof3Retro002 = 152,
        Gof3Terran000 = 153, Gof3Terran000Gold = 154, Gof3Terran000Grgath = 155, Gof3Terran000Red = 156,
        Gof3Terran001 = 157, Gof3Terran001Gold = 158, Gof3Terran001Grgath = 159, Gof3Terran003 = 160,
        Gof3Terran003Atlas2 = 161, Gof3Terran003Gold = 162, Gof3Terran004 = 163, Gof3Terran004Acheron2 = 164,
        Gof3Terran004Gold = 165, Gof3Terran005 = 166, Gof3Terran005Gold = 167, Gof3Terran006 = 168,
        Gof3Terran006Gold = 169, Gof3Terran008 = 170, Gof3Terran008Goldgorgon = 171, Gof3Terran009 = 172,
        Gof3Terran009Gold = 173, Gof3Terran020 = 174, Gof3Terran020Dragon = 175, Gof3Terran021 = 176,
        Gof3Terran022 = 177, Gof3Terran022Gold = 178, Gof3Terran031 = 179, Gof3Terran031Gold = 180,
        Gof3Vossk100 = 181, Gof3Vossk100Gold = 182, Gof3Vossk101 = 183, Gof3Vossk101Gold = 184,
        Gof3Vossk102 = 185, Gof3Vossk102Greyshadow = 186, Gof3Vossk103 = 187, Gof3Vossk103Gold = 188,
        Gof3Vossk103Greyshadow = 189, Gof3Vossk107 = 190, Gof3Vossk107Gold = 191, Gof3Vossk108 = 192,
        Gof3Vossk108Gold = 193, Gof3Vossk108Mardk2 = 194, Gof3Vossk109 = 195, Gof3Vossk109Gold = 196,
        Gof3Vossk110 = 197, Gof3Vossk110Gold = 198, Gof3Vossk120 = 199, Gof3Vossk121 = 200,
        Gof3Vossk122 = 201, Gof3Vossk122Gold = 202, Gof3Vossk122Shamash2 = 203,
    // 2026-11-29 submarine: 11 Deep 3D Submarine Odyssey ships APPENDED
    // (never insert - the int values are stored in saves). Values 204..214
    // are claimed by this file; Drive-1 starts at 215+.
        SubIno = 204, SubOkeanos, SubTriops, SubDagon, SubDerketo, SubNymphe,
        SubTitan, SubHyperion, SubPontos, SubLir, SubAquarius = 214 }

    public static class WorldData
    {
        public const int TerrainSeed = 1337;

        // Town positions from DESIGN.md §10 (Y = town base height).
        public static readonly Vector3 DusthavenPos = new Vector3(-600f, 12f, -600f);
        public static readonly Vector3 IronFlatsPos = new Vector3(600f, 18f, -500f);
        public static readonly Vector3 RustportPos = new Vector3(0f, 8f, 600f);

        public static readonly Vector3 PlayerSpawn = new Vector3(-580f, 12f, -580f);

        // 2026-11-29: station positions (OceanBuilder layout).
        // Oil rig deck (0, 6, -850); sky station pad (0, 200, 0);
        // deep-water station pad (-150, -9998, -950) on the trench floor.
        public static readonly Vector3 OilRigPos = new Vector3(0f, 6f, -850f);
        public static readonly Vector3 SkyStationPos = new Vector3(0f, 200f, 0f);
        public static readonly Vector3 WaterStationPos = new Vector3(-150f, -9998f, -950f);

        // Invisible world clamp (|x|,|z| <= 980); HUD warning past 950.
        public const float WorldHalfSize = 980f;
        public const float WarningDistance = 950f;

        // Terrain flattening near towns, garage trigger radius.
        public const float TownFlattenRadius = 130f;
        public const float GarageRadius = 25f;

        // Raider spawn points (§1) and mission scan points (§1).
        public static readonly Vector3[] RaiderSpawnPoints = new Vector3[]
        {
            new Vector3(-200f, 0f, -200f),
            new Vector3(300f, 0f, 100f),
            new Vector3(-300f, 0f, 300f),
            new Vector3(150f, 0f, -650f)
        };

        public static readonly Vector3[] ScanPoints = new Vector3[]
        {
            // 2026-11-29: (-100, -700) sat exactly on the shoreline
            // (ShoreZ -700) — moved to (-100, -640) to stay on land.
            new Vector3(-100f, 0f, -640f),
            new Vector3(700f, 0f, 200f),
            new Vector3(-700f, 0f, 100f),
            new Vector3(250f, 0f, 750f),
            new Vector3(0f, 0f, 0f)
        };

        public static Vector3 TownPos(TownId town)
        {
            switch (town)
            {
                case TownId.Dusthaven: return DusthavenPos;
                case TownId.IronFlats: return IronFlatsPos;
                case TownId.Rustport: return RustportPos;
                case TownId.OilRig: return OilRigPos;
                case TownId.SkyStation: return SkyStationPos;
                case TownId.WaterStation: return WaterStationPos;
                default: return DusthavenPos;
            }
        }

        public static float TownBaseHeight(TownId town)
        {
            switch (town)
            {
                case TownId.Dusthaven: return 12f;
                case TownId.IronFlats: return 18f;
                case TownId.Rustport: return 8f;
                case TownId.OilRig: return 6f;
                case TownId.SkyStation: return 200f;
                case TownId.WaterStation: return -9998f;
                default: return 12f;
            }
        }

        // 2026-11-29: deliberately towns only — the rig / sky /
        // water stations are NOT nearest-town candidates. Respawn
        // and CurrentTown stay town-based: dying at a station
        // respawns at the nearest town, as before.
        public static TownId NearestTown(Vector3 pos)
        {
            float dust = SqrDistance2D(pos, DusthavenPos);
            float iron = SqrDistance2D(pos, IronFlatsPos);
            float rust = SqrDistance2D(pos, RustportPos);
            if (dust <= iron && dust <= rust)
            {
                return TownId.Dusthaven;
            }
            if (iron <= rust)
            {
                return TownId.IronFlats;
            }
            return TownId.Rustport;
        }

        private static float SqrDistance2D(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return dx * dx + dz * dz;
        }
    }
}
