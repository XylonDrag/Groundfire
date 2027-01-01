using System;
using System.Collections;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Jump gate + space environment (2026-11-29, Jesse): "Add a Jump
    /// Gate in the sky that when the user flies into it they will be
    /// transported to an all new space environment looking very much
    /// like Galaxy on Fire 2 with a space station that they can dock
    /// at that acts as a garage and showing the planet beneath it."
    /// And back: "The user can fly back through a jump gate in order
    /// to get back to the planet. To the ground."
    ///
    /// DESIGN — single scene, distant zone (NOT a second scene):
    /// the game is a single-scene build and the player vehicle, HUD,
    /// garage UI and save system all live in MainScene. A second
    /// scene would need all of that duplicated, plus a hand-written
    /// .unity file (fragile without the Editor). The space
    /// environment is therefore a distant zone in the same scene,
    /// 8 km east of the ground world: past the ground camera's far
    /// plane and fog range, so ground terrain can never be seen
    /// from space, and the planet (far edge ~4.8 km out) stays in
    /// view with the space far plane of 6000 m. The same fly
    /// controls drive the ship in space (VehicleController space
    /// mode: ground clamp replaced by a box around the station, no
    /// terrain follow, no landing — the return gate is the way
    /// home). Both jumps are covered by LoadingScreen.Run().
    /// 2026-12-07 (build #251 — Jesse: space dock above the land
    /// that is already there): the space zone is no longer 8 km
    /// east of the ground world — the whole space layer moved
    /// rigidly by (-9550, +550) so the station sits above the
    /// existing land rect (station (-1550, 250, 550) local). The
    /// ground IS visible from space now, and the station, rings
    /// and moon are visible from the ground — SpaceVisibility
    /// still hides the land-side roots while IN space, but nothing
    /// hides the space layer while on the ground (accepted by
    /// Jesse). The #249 dock-ground plateau is reverted with the
    /// move (the old dock ground is ocean again).
    ///
    /// LAYOUT (metres, world space):
    ///   Ground gate .... (0, 300, 0), ring radius 18 m, tube 3 m,
    ///                     vertical ring, yaw 225 deg (faces the
    ///                     Dusthaven spawn area, the usual approach).
    ///                     Findable by a cyan light column from the
    ///                     ground to the ring (visible from anywhere
    ///                     in the world) + the ring itself.
    ///   Space zone ...... centre (-1550, 250, 550); play box
    ///                     X -2550..-550, Z -450..+1550, Y 60..500.
    ///                     (2026-12-07, build #251: was (8000, 250,
    ///                     0) / X 7000..9000, Z -1000..+1000 — the
    ///                     whole space layer moved rigidly by
    ///                     (-9550, +550) so the dock sits above the
    ///                     existing land.)
    ///                     (2026-11-30, Jesse: space area = ground
    ///                     area — 2000x2000 m, the same 4 km² as the
    ///                     2000x2000 ground; same centre, same Y band.)
    ///   Arrival ......... (-1550, 260, 830), yaw 180 deg — facing
    ///                     -Z, straight at the station.
    ///   Station ......... root (-1550, 250, 550); ships dock at
    ///                     the base mesh's bounds centre (build
    ///                     #359 — StationDockPositionFor), below
    ///                     the crown near that root.
    ///   Return gate ..... (-1300, 250, 370), ring radius 18 m,
    ///                     yaw -54 deg (faces the station).
    ///   Ground return ... (0, 300, -60), yaw 0 deg — flying, 60 m
    ///                     south of the ground gate, facing it; the
    ///                     player descends and lands to drive.
    ///   Planet .......... centre (-1550, -2600, 550), radius 2200 m —
    ///                     surface 400 m below the station, plus a
    ///                     haze shell at radius 2260 m.
    ///   Stars ........... shell radius 3500 m around the station.
    ///
    /// SAVE COMPATIBILITY: a space save is detected by the
    /// SaveData.isInSpace flag (build #251), set on save from
    /// JumpGateSystem.IsInSpace (via the OnBuildSaveData hook
    /// below). The position heuristic — the saved player position
    /// in the OLD space zone (x &gt; 4000 / 26000 / 46000) — stays
    /// as the fallback for old saves, which have no flag: it still
    /// works for them, and they restore to the NEW station. The
    /// save's world field (SaveData.currentWorld, build 16) is
    /// checked first: a Vossk save never takes the Terran restore.
    /// A loaded space save spawns the player at the station,
    /// flying, in space mode.
    ///
    /// Created by GameManager.Start via Ensure(); idempotent — the
    /// GameObject is created once per scene load and survives nothing
    /// (statics are reset by the scene reload).
    /// </summary>
    public class JumpGateSystem : MonoBehaviour
    {
        // --- layout constants (metres, world space) ---
        public static readonly Vector3 GroundGatePosition = new Vector3(0f, 300f, 0f);
        public const float GroundGateYaw = 225f;

        // 2026-12-07 (build #251 — Jesse: space dock above the land
        // that is already there): the whole space layer moved
        // rigidly by (-9550, +550) — SpaceCenterX 8000 -> -1550,
        // SpaceCenterZ 0 -> 550 — so the station sits above the
        // existing land rect (station (-1550, 250, 550) local, box
        // x -2550..-550, z -450..1550). Every position below is
        // expressed through SpaceCenterX / SpaceCenterZ, so the
        // station, arrival, return gate, rings, moon and planet all
        // follow the constants; the ground gate stays put at
        // (0, 300, 0).
        public const float SpaceCenterX = -1550f;
        public const float SpaceCenterZ = 550f;

        // 2026-12-02 (galaxy map, build 18 — Vossk copy): the same
        // positions mirrored at the +20,000 m X offset. The Terran
        // statics above stay the canonical Terran values; every
        // caller that can run in either world takes a WorldId and
        // reads the For() form.
        public static Vector3 GroundGatePositionFor(WorldId world)
        {
            return GroundGatePosition + new Vector3(WorldData.WorldOffsetFor(world), 0f, 0f);
        }

        public static Vector3 ReturnGatePositionFor(WorldId world)
        {
            // 2026-12-06 (build #189 — Jesse): the Void station is
            // 5x — its return gate moved out by the same factor so
            // it stays clear of the 700 m station. The old spot
            // (48250, 250, -180), 308 m from the station centre,
            // sits INSIDE the 5x crown disc (691 m wide at Y
            // 211-258) — the gate torus would be buried in solid
            // station geometry. The offset from the station was
            // scaled x5, (250, 0, -180) -> (1250, 0, -900), so the
            // gate sat 1540 m out on the SAME bearing.
            // 2026-12-06 (build #200 — Jesse): #189's spot
            // (49250, 250, -900) sat 250 m OUTSIDE the space box
            // (Void x <= 49000), so the r14 trigger could never
            // fire and the gate was unreachable — and a Khador
            // portal opened facing it landed beyond the wall too.
            // The gate is pulled back in on the SAME bearing to
            // 950 m out, (48771, 250, -555): inside the box with
            // 229 m to the east wall, 604.5 m clear of the crown
            // edge (345.5 m radius), 157.7 m clear of the nearest
            // inter-world ring (48800, 250, -400). Yaw -54 still
            // faces the station (the bearing is unchanged), and
            // every caller routes through here (DEST/KAHDOR rows,
            // radar, Kahdor, the gate build itself, the creature
            // anchors), so they all follow. Terran/Vossk/Mars are
            // untouched — their gates stay where they were.
            if (world == WorldId.Void)
            {
                return StationPositionFor(world) + new Vector3(771f, 0f, -555f);
            }
            return ReturnGatePosition + new Vector3(WorldData.WorldOffsetFor(world), 0f, 0f);
        }

        public static Vector3 StationPositionFor(WorldId world)
        {
            return StationPosition + new Vector3(WorldData.WorldOffsetFor(world), 0f, 0f);
        }

        public static Vector3 SpaceArrivalPositionFor(WorldId world)
        {
            return SpaceArrivalPosition + new Vector3(WorldData.WorldOffsetFor(world), 0f, 0f);
        }

        public static Vector3 GroundReturnPositionFor(WorldId world)
        {
            // 2026-12-13 (build #383 / v375 — Jesse: using a
            // planet jumpgate from its space area should put the
            // ship at the TOP OF THE SKY, not the ground): the
            // space->planet return-gate arrival keeps its x/z
            // (60 m south of the ground gate) but its altitude
            // is the top of the sky zone — FlyMaxAltitude above
            // the terrain at that point, the same ceiling
            // VehicleController clamps sky flight to, for EVERY
            // world (Earth included; SampleHeight routes by
            // world X). Scoped to this arrival only:
            // GroundReturnPositionFor's sole caller is
            // TeleportToGround (the return gate); ground-gate,
            // DEST/Khador/map and planet-lock arrivals do not
            // read it and are unchanged.
            Vector3 pos = GroundReturnPosition
                + new Vector3(WorldData.WorldOffsetFor(world), 0f, 0f);
            pos.y = TerrainGenerator.SampleHeight(pos.x, pos.z)
                + VehicleController.FlyMaxAltitude;
            return pos;
        }

        public static float SpaceCenterXFor(WorldId world)
        {
            return SpaceCenterX + WorldData.WorldOffsetFor(world);
        }

        // 2026-12-08 (build #257 — three new worlds): the pair
        // TABLE. The old per-pair if-chains (PositionForPair /
        // YawForPair / NameForPair / PositionsFor / PairA) are
        // replaced by data: one slot per (from, to) pair, derived
        // from the pair-A table + Homeworlds order. 7 worlds =
        // 21 unordered pairs / 42 ordered pairs; each world has
        // 6 rings (up from 3). Ring totals: 7 ground + 7 return
        // + 42 inter-world = 56 BuildGate rings (was 20).
        //
        // 2026-12-08 (build #260 — seven new worlds): the table
        // extends to 14 worlds = 91 unordered pairs / 182
        // ordered pairs; each world has 13 rings. Ring totals:
        // 14 ground + 14 return + 182 inter-world = 210
        // BuildGate rings. FOUR X columns now (see
        // InterWorldGatePositionForPair): slots 1–3 at X+800,
        // 4–6 at X+200, 7–9 at X−400, 10–13 at X−1000 (slot
        // 13 at z −350). The slot order stays pair-A-first,
        // then the remaining destinations in Homeworlds order
        // — NOT strict Homeworlds order: strict order would
        // MOVE 17 of the 42 existing rings (verified by
        // simulation before this edit — e.g. Void→Terran and
        // Void→Vossk swap z slots, and Nivelian's pair-A Mars
        // is 4th in Homeworlds order, not 1st). Pair-A-first
        // keeps every existing ring exactly where it stands:
        // the 7 new worlds sit after Pirate in Homeworlds
        // order, so for every existing world they only occupy
        // slots 7–13, and slots 1–6 are byte-identical to #257.
        // The table output was compared against the #257
        // if-chain output for all 42 existing ordered pairs:
        // 0 differences.
        //
        // 2026-12-08 (build #264 — Kaamo World): the table
        // extends to 15 worlds = 105 unordered pairs / 210
        // ordered pairs; each world has 14 rings. Ring totals:
        // 15 ground + 15 return + 210 inter-world = 240
        // BuildGate rings. ONE new slot: slot 14 (index 13)
        // at column D, z SpaceCenterZ (550) — the station's
        // own z, 1000 m west of the station/dock at local x
        // −1550 and 280 m south of the arrival point at
        // local (−1550, 260, 830), so no overlap. The slot
        // order stays pair-A-first, then the remaining
        // destinations in Homeworlds order — Kaamo is LAST
        // in Homeworlds order, so for every existing world
        // Kaamo occupies slot 14 only, and slots 1–13 are
        // byte-identical to #260; for Kaamo itself, pair-A
        // Old Ones takes slot 1 and the other thirteen
        // worlds fill slots 2–14 in Homeworlds order. The
        // table output was compared against the #260 table
        // output for all 182 existing ordered pairs by
        // simulation before this edit: 0 differences.
        //
        // 2026-12-08 (build #266 — Water World): the table
        // extends to 16 worlds = 120 unordered pairs / 240
        // ordered pairs; each world has 15 rings. Ring totals:
        // 16 ground + 16 return + 240 inter-world = 272
        // BuildGate rings. ONE new slot: slot 15 (index 14)
        // at column D, z SpaceCenterZ+600 (1150) — 200 m
        // clear of slot 11 (z 950) and 300 m clear of slot 12
        // (z 1450), well clear of the 21 m ring outer radius,
        // inside the space box. The slot order stays
        // pair-A-first, then the remaining destinations in
        // Homeworlds order — Water is LAST in Homeworlds
        // order, so for every existing world Water occupies
        // slot 15 only, and slots 1–14 are byte-identical to
        // #264; for Water itself, pair-A Kaamo takes slot 1
        // and the other fourteen worlds fill slots 2–15 in
        // Homeworlds order. The table output was compared
        // against the #264 table output for all 210 existing
        // ordered pairs by simulation before this edit:
        // 0 differences (see /tmp/gate_sim266.py).
        //
        // 2026-12-09 (build #307 — Vossk / Nivelian / Midorian
        // systems + Pirate copy in Shima): the table extends
        // to 20 worlds = 190 unordered pairs / 380 ordered
        // pairs; each world has 19 rings. Ring totals: 20
        // ground + 20 return + 380 inter-world = 420
        // BuildGate rings. FOUR new slots: 16–19 (indices
        // 15–18) at column D, z −150 / 350 / 750 / 1350
        // (SpaceCenterZ−700 / −200 / +200 / +800) — 200 m
        // clear of their column-D neighbours except slot 19
        // (z 1350), which is 100 m clear of slot 12 (z 1450)
        // — still ~5x the 21 m ring outer radius, and the
        // only slot that cannot get 200 m on both sides
        // inside the box. The slot order stays pair-A-first,
        // then the remaining destinations in Homeworlds
        // order — the four new worlds sit LAST in Homeworlds
        // order, so for every existing world the new
        // destinations occupy slots 16–19 only, and slots
        // 1–15 are byte-identical to #266; for each new
        // world, pair-A takes slot 1 and the other eighteen
        // fill slots 2–19 in Homeworlds order. The table
        // output was compared against the #266 table output
        // for all 240 existing ordered pairs by simulation
        // before this edit: 0 differences (see
        // build307_vossk_nivelian_midorian_systems/gate_sim307.py).
        // NOTE on the count: the spec §10 says "342 existing
        // ordered pairs" — that is 19x18, the count for 19
        // pre-existing worlds; the live tree has 16 worlds,
        // so the true existing-pair count is 240 (16x15),
        // matching spec §0 ("was ... 240 ordered"). The
        // simulation verified all 240.
        //
        // SLOT ORDER (design §3, with one correction — see
        // PairSlot): pair-A first, then the remaining
        // destinations in Homeworlds order (Terran, Vossk, Void,
        // Mars, Nivelian, Midorian, Pirate, Octopod, Grey,
        // Bobolian, Ceti, Leonid, Occular, Old Ones, Kaamo,
        // Water minus self). The design text says strict
        // Homeworlds order, but that would move Void's two
        // existing rings (Void→Terran would take the z-400 slot
        // now held by Void→Vossk, Void's pair-A). Pair-A-first
        // keeps every existing ring exactly where it stands —
        // for the other six worlds pair-A already IS first in
        // Homeworlds order, so the two orders agree there.
        // Slots 1–3 sit at X+800 (z 150/950/1450); slots 4–6
        // at X+200 (z 150/950/1450) — the second X column,
        // local x -1350.
        // 2026-12-08 (build #260): slots 7–9 at X−400 (local
        // x -1950, same z slots) — the third X column; slots
        // 10–12 at X−1000 (local x -2550, same z slots) and
        // slot 13 at X−1000, z −350 — the fourth X column.
        // 2026-12-08 (build #264): slot 14 at X−1000 (local
        // x -2550), z 550 (SpaceCenterZ) — the fourth X column.
        // 2026-12-08 (build #266): slot 15 at X−1000 (local
        // x -2550), z 1150 (SpaceCenterZ+600) — the fourth X
        // column. All 15 ring positions sit inside the space
        // box (local x −2550..−550, z −450..1550).
        // 2026-12-09 (build #307): slots 16–19 at X−1000
        // (local x -2550), z −150 / 350 / 750 / 1350
        // (SpaceCenterZ−700 / −200 / +200 / +800) — the
        // fourth X column. All 19 ring positions sit inside
        // the space box; slots 0–14 are unchanged from #266,
        // so all 240 existing ordered pairs keep their exact
        // positions (verified by simulation before this edit
        // — see gate_sim307.py, 0 moved).
        //   Slot: 0 → z SpaceCenterZ-400, 1 → +400, 2 → +900,
        //         3 → z -400 (X+200), 4 → +400, 5 → +900,
        //         6 → z -400 (X-400), 7 → +400, 8 → +900,
        //         9 → z -400 (X-1000), 10 → +400, 11 → +900,
        //         12 → z -350 (X-1000, SpaceCenterZ-900),
        //         13 → z SpaceCenterZ (X-1000, the station's z),
        //         14 → z SpaceCenterZ+600 (X-1000, z 1150),
        //         15 → z SpaceCenterZ-700 (X-1000, z -150),
        //         16 → z SpaceCenterZ-200 (X-1000, z 350),
        //         17 → z SpaceCenterZ+200 (X-1000, z 750),
        //         18 → z SpaceCenterZ+800 (X-1000, z 1350).
        // Yaw is arithmetic: east (90 deg) when the destination
        // lies east of the origin (higher X offset), west
        // (270 deg) otherwise. Names follow the slot: "" /
        // "East" / "Far" on the X+800 column, "West" /
        // "WestEast" / "WestFar" on the X+200 column, "West2" /
        // "West2East" / "West2Far" on the X-400 column, "West3" /
        // "West3East" / "West3Far" / "West3South" on the X-1000
        // column, prefixed with the origin world's name (Terran
        // keeps the bare legacy "InterWorldGate" for its pair-A
        // ring).
        private static readonly WorldId[] PairADestinations = new WorldId[]
        {
            // Indexed by (int)WorldId: Terran, Vossk, Void, Mars,
            // Nivelian, Midorian, Pirate, Octopod, Grey, Bobolian,
            // Ceti, Leonid, Occular, Old Ones, Kaamo, Water. The first four KEEP
            // their current pair-A (Terran→Vossk, Vossk→Terran,
            // Void→Vossk, Mars→Terran); the #257 three use their
            // nearest-lower neighbour (Nivelian→Mars,
            // Midorian→Nivelian, Pirate→Midorian); the #260 seven
            // use their nearest-lower neighbour (Octopod→Pirate,
            // Grey→Octopod, Bobolian→Grey, Ceti→Bobolian,
            // Leonid→Ceti, Occular→Leonid, Old Ones→Occular) —
            // proposed, design §3.
            // 2026-12-08 (build #264): Kaamo→Old Ones
            // (nearest-lower neighbour — proposed, design §3).
            // 2026-12-08 (build #266 — Water World): Water→Kaamo
            // (nearest-lower neighbour — proposed, design §3).
            // 2026-12-09 (build #307): Vossk2→Water,
            // Nivelian2→Vossk2, Midorian2→Nivelian2,
            // Pirate2→Midorian2 (nearest-lower neighbour —
            // proposed, design §3).
            // 2026-12-12 (build #377 — Sol planet worlds):
            // Mercury→Pirate2, Venus→Mercury, Jupiter→Venus,
            // Saturn→Jupiter, Uranus→Saturn, Neptune→Uranus,
            // Pluto→Neptune (nearest-lower neighbour, same
            // rule — the planets append after Pirate2 in
            // Homeworlds order, so existing slots 0–18 are
            // unchanged and the planets take slots 19–25).
            WorldId.Vossk, WorldId.Terran, WorldId.Vossk, WorldId.Terran,
            WorldId.Mars, WorldId.Nivelian, WorldId.Midorian,
            WorldId.Pirate, WorldId.Octopod, WorldId.Grey, WorldId.Bobolian,
            WorldId.Ceti, WorldId.Leonid, WorldId.Occular, WorldId.OldOnes,
            WorldId.Kaamo, WorldId.Water, WorldId.Vossk2, WorldId.Nivelian2,
            WorldId.Midorian2, WorldId.Pirate2, WorldId.Mercury,
            WorldId.Venus, WorldId.Jupiter, WorldId.Saturn,
            WorldId.Uranus, WorldId.Neptune,
            // 2026-12-13 (build #383): Earth->Pluto
            // (nearest-lower neighbour, same rule; Earth takes
            // slot 27, existing slots unchanged).
            WorldId.Pluto,
            // 2026-12-15 (build #390 / v382 — Dune system):
            // Arrakis->Earth, each later Dune world -> the
            // previous Dune world (nearest-lower, same rule).
            // The 24 Dune worlds append after Earth, so every
            // existing ordered pair keeps its slot; Dune
            // destinations fill slots 27-50 in existing worlds.
            WorldId.Earth, WorldId.Arrakis, WorldId.Caladan,
            WorldId.GiediPrime, WorldId.Ix, WorldId.Kaitain,
            WorldId.Poritrin, WorldId.SalusaSecundus,
            WorldId.Tleilax, WorldId.Richese, WorldId.Chusuk,
            WorldId.Hagal, WorldId.OldEarth, WorldId.Grumman,
            WorldId.Gamont, WorldId.BelaTegeuse, WorldId.Ishia,
            WorldId.Rossak, WorldId.AlDhanab, WorldId.Logi,
            WorldId.Ecaz, WorldId.Ishkal, WorldId.Corrin,
            WorldId.Harmonthep,
            // Build #402 (GoF2 systems): Io Ombak->Sikun,
            // each later GoF2 world -> the previous GoF2
            // world (nearest-lower, same rule; 134 entries).
            WorldId.Sikun, WorldId.IoOmbak, WorldId.DendraEkta, WorldId.Carme, WorldId.Nepis, WorldId.TsojDelev, WorldId.KalunAmir, WorldId.GomeC, WorldId.Nyrand, WorldId.Alioth, WorldId.DamarqueI, WorldId.Kothar, WorldId.Valadon, WorldId.KoOn, WorldId.Epigome, WorldId.Arpalys, WorldId.Isonoma, WorldId.Dis, WorldId.Unotok, WorldId.Zepar, WorldId.LonNion, WorldId.Kanado, WorldId.Decimus, WorldId.Emisto, WorldId.Binon, WorldId.Coppolite, WorldId.Taygete, WorldId.Festus, WorldId.Dima, WorldId.Fejar, WorldId.Maissa, WorldId.Sobotnik, WorldId.Kumppa, WorldId.Teres, WorldId.PluralZ, WorldId.Marktesh, WorldId.UrdaArcturius, WorldId.Kappa, WorldId.Suttnar, WorldId.Tornard, WorldId.Lopat, WorldId.InariOnu, WorldId.Orcon, WorldId.Sorox, WorldId.Oni, WorldId.Thynome, WorldId.BAkrram, WorldId.EKkide, WorldId.MakkeSIk, WorldId.ARkOomk, WorldId.BakWOk, WorldId.VuS, WorldId.BorMOkk, WorldId.BakSOndorr, WorldId.KanTarr, WorldId.SPorrk, WorldId.UkkaNIma, WorldId.EkrrURra, WorldId.KAne, WorldId.Narsaxa, WorldId.KkitSUkk, WorldId.LIkirr, WorldId.SInokk, WorldId.FErr, WorldId.BAkka, WorldId.BErrokk, WorldId.GaKkrr, WorldId.TRryTRry, WorldId.NArrki, WorldId.MeTokka, WorldId.PErrka, WorldId.MaRrkka, WorldId.MAnkk, WorldId.VaLerrm, WorldId.OMuarkk, WorldId.BraMurr, WorldId.PArrenkk, WorldId.RrOstam, WorldId.GUkkion, WorldId.BaRrtu, WorldId.KMirkk, WorldId.Nehma, WorldId.NesoAehma, WorldId.Duhnu, WorldId.NehSuhnu, WorldId.LanManeh, WorldId.Katashan, WorldId.Nevan, WorldId.Okana, WorldId.Shelen, WorldId.Genoh, WorldId.Hamina, WorldId.Gesehn, WorldId.Aoeh, WorldId.AhmaEsoh, WorldId.Nehbru, WorldId.Mahasa, WorldId.Anesa, WorldId.Gehlon, WorldId.Poseho, WorldId.Ehna, WorldId.Himo, WorldId.Bosmeh, WorldId.Sahi, WorldId.Siameh, WorldId.KallstaOmba, WorldId.Euclades, WorldId.Dekato, WorldId.PsaTori, WorldId.SaoNoma, WorldId.Naneroh, WorldId.Valpatro, WorldId.Luur, WorldId.VarLupra, WorldId.Tadram, WorldId.DeuterIV, WorldId.YrdalGedal, WorldId.Heinsten, WorldId.VarHastra, WorldId.Kernstal, WorldId.Midantha, WorldId.Tergalon, WorldId.PsaLeri, WorldId.Merlur, WorldId.SaoLaros, WorldId.VarDestro, WorldId.Quineros, WorldId.SaoPerula, WorldId.Merxde, WorldId.Selbah, WorldId.Valkyrie, WorldId.Scion, WorldId.Nosdron, WorldId.Coromesk,
            // Build #403 (Neox Sector): Anchorage->Bervegor,
            // each later Neox world -> the previous Neox
            // world (nearest-lower, same rule; 25 entries).
            WorldId.Bervegor, WorldId.Anchorage, WorldId.Lazuline, WorldId.NajadenParadise, WorldId.Icicles, WorldId.Paragon, WorldId.NeoVegas, WorldId.Geminus, WorldId.PorrosPort, WorldId.PhoenixStation, WorldId.Thorn, WorldId.Rhea, WorldId.SurveyMain, WorldId.SSpill, WorldId.Nova, WorldId.Transit12, WorldId.QhufusThirst, WorldId.Colossus, WorldId.Cornucopia, WorldId.Sapphire, WorldId.MkktBkktClub, WorldId.IncidentAsh, WorldId.OrnothOrigin, WorldId.Orpheus, WorldId.Shharrt,
            WorldId.Rupture, WorldId.Gof1Vega15, WorldId.Gof1Phoebos, WorldId.Gof1Isinor12, WorldId.Gof1Walhalla, WorldId.Gof1IhIv, WorldId.Gof1OdoruX, WorldId.Gof1QSigruo, WorldId.Gof1JeRe9, WorldId.Gof1Arcturius, WorldId.Gof1HweNroh2, WorldId.Gof1Egayo, WorldId.Gof1Nousys, WorldId.Gof1Veneno, WorldId.Gof1EkugudiDecimus, WorldId.Gof1Stellar, WorldId.Gof1StMartin, WorldId.Gof1AbewaSecundus, WorldId.Gof1Osome, WorldId.Gof1SyacNyopua, WorldId.Gof1Rift, WorldId.Gof1Oyakia, WorldId.Gof1Aikag9, WorldId.Gof1NoassV, WorldId.Gof1AfoarVii, WorldId.Gof1ZionIi, WorldId.Gof1Dotajou, WorldId.Gof1Eop7, WorldId.Gof1Gyro, WorldId.Gof1Buk, WorldId.Gof1AfosaoQuintus, WorldId.Gof1Lequidi2, WorldId.Gof1Efuku, WorldId.Gof1Upoha, WorldId.Gof1BoTeyV, WorldId.Gof1Ruhisa, WorldId.Gof1Danube, WorldId.Gof1Platon, WorldId.Gof1ErumSeaLambda, WorldId.Gof1Trup, WorldId.Gof1Agum9, WorldId.Gof1Leria, WorldId.Gof1Messina, WorldId.Gof1BawQuio, WorldId.Gof1Rahui, WorldId.Gof1Alexandria, WorldId.Gof1Valkyrie, WorldId.Gof1EypXi, WorldId.Gof1KoXoEpsilon, WorldId.Gof1Tetuo7, WorldId.Gof1LuoyIv, WorldId.Gof1Mekka, WorldId.Gof1Saggitarius, WorldId.Gof1Koiss, WorldId.Gof1Figawa4, WorldId.Gof1OppayX, WorldId.Gof1Nautilus, WorldId.Gof1NewChicago, WorldId.Gof1Idufae6, WorldId.Gof1OtaruaOctavus, WorldId.Gof1LordNelson, WorldId.Gof1ZuxeGo, WorldId.Gof1Pertess, WorldId.Gof1Ness, WorldId.Gof1Hazeka, WorldId.Gof1Tomabori6, WorldId.Gof1KatarIv, WorldId.Gof1UzerIx, WorldId.Gof1VascoDaGama, WorldId.Gof1Iary, WorldId.Gof1OmariMu, WorldId.Gof1Kagoshima, WorldId.Gof1Irotexo, WorldId.Gof1PugeJoTertius, WorldId.Gof1AudoaruVii, WorldId.Gof1PortRoyal, WorldId.Gof1PolpuRik, WorldId.Gof1Itnou, WorldId.Gof1Byac, WorldId.Gof1UsohaNonus, WorldId.Gof1Majesty, WorldId.Gof1JokXor, WorldId.Gof1KaxoIi, WorldId.Gof1Uanuaquo, WorldId.Gof1CehLibSextus, WorldId.Gof1MurnmulPlanet1, WorldId.Gof1MurnmulPlanet2, WorldId.Gof1MurnmulPlanet3, WorldId.Gof1MurnmulPlanet4, WorldId.Gof1KutoquialPlanet1, WorldId.Gof1KutoquialPlanet2, WorldId.Gof1HeliosPlanet1, WorldId.Gof1HeliosPlanet2, WorldId.Gof1HeliosPlanet3, WorldId.Gof1NoleralaPlanet1, WorldId.Gof1NoleralaPlanet2, WorldId.Gof1NoleralaPlanet3, WorldId.Gof1CookPlanet1, WorldId.Gof1CookPlanet2, WorldId.Gof1CookPlanet3, WorldId.Gof1CookPlanet4, WorldId.Gof1UnkoPlanet1, WorldId.Gof1UnkoPlanet2, WorldId.Gof1UnkoPlanet3, WorldId.Gof1Murrawain, WorldId.Gof1KumbegoPlanet1, WorldId.Gof1KumbegoPlanet2, WorldId.Gof1KumbegoPlanet3, WorldId.Gof1KumbegoPlanet4, WorldId.Gof1CasiopeiaPlanet1, WorldId.Gof1CasiopeiaPlanet2, WorldId.Gof1CasiopeiaPlanet3, WorldId.Gof1VespucciPlanet1, WorldId.Gof1VespucciPlanet2, WorldId.Gof1AlumeriamPlanet1, WorldId.Gof1AlumeriamPlanet2, WorldId.Gof1NumongenPlanet1, WorldId.Gof1NumongenPlanet2, WorldId.Gof1NumongenPlanet3, WorldId.Gof1Nulu, WorldId.Gof1UngeikalaPlanet1, WorldId.Gof1UngeikalaPlanet2, WorldId.Gof1UngeikalaPlanet3, WorldId.Gof1Kumerapa, WorldId.Gof1Monminda, WorldId.Gof1NulakaiPlanet1, WorldId.Gof1NulakaiPlanet2, WorldId.Gof1NulakaiPlanet3, WorldId.Gof1NulakaiPlanet4, WorldId.Gof1NulakaiPlanet5, WorldId.Gof1TjeykPlanet1, WorldId.Gof1TjeykPlanet2, WorldId.Gof1OogutoquiPlanet1, WorldId.Gof1OogutoquiPlanet2, WorldId.Gof1Lupus, WorldId.Gof1MurnePlanet1, WorldId.Gof1MurnePlanet2, WorldId.Gof1MurnePlanet3, WorldId.Gof1MurnePlanet4, WorldId.Gof1NamakorowPlanet1, WorldId.Gof1NamakorowPlanet2, WorldId.Gof1KutoraminPlanet1, WorldId.Gof1KutoraminPlanet2, WorldId.Gof1KutoraminPlanet3, WorldId.Gof1MitiungarPlanet1, WorldId.Gof1MitiungarPlanet2, WorldId.Gof1MitiungarPlanet3, WorldId.Gof1Onuji, WorldId.Gof1NoleromiPlanet1, WorldId.Gof1NoleromiPlanet2, WorldId.Gof1ArumaPlanet1, WorldId.Gof1ArumaPlanet2, WorldId.Gof1ArumaPlanet3, WorldId.Gof1MudadindaPlanet1, WorldId.Gof1MudadindaPlanet2, WorldId.Gof1MudadindaPlanet3, WorldId.Gof1MarePlanet1, WorldId.Gof1MarePlanet2, WorldId.Gof1MitjaliPlanet1, WorldId.Gof1MitjaliPlanet2, WorldId.Gof1Buriamako, WorldId.Gof1MurnmoromPlanet1, WorldId.Gof1MurnmoromPlanet2, WorldId.Gof1OogutjeriPlanet1, WorldId.Gof1OogutjeriPlanet2, WorldId.Gof1PeesovPlanet1, WorldId.Gof1PeesovPlanet2, WorldId.Gof1PeesovPlanet3, WorldId.Gof1MuriPlanet1, WorldId.Gof1MuriPlanet2, WorldId.Gof1TorosPlanet1, WorldId.Gof1TorosPlanet2, WorldId.Gof1Kudijeya, WorldId.Gof1MurraparaPlanet1, WorldId.Gof1MurraparaPlanet2, WorldId.Gof1MurraparaPlanet3, WorldId.Gof1NumbegoPlanet1, WorldId.Gof1NumbegoPlanet2, WorldId.Gof1NumbegoPlanet3, WorldId.Gof1ZaiphabPlanet1, WorldId.Gof1ZaiphabPlanet2, WorldId.Gof1MitiuPlanet1, WorldId.Gof1MitiuPlanet2, WorldId.Gof1MitiuPlanet3, WorldId.Gof1MitiuPlanet4, WorldId.Gof1UnkoriallPlanet1, WorldId.Gof1UnkoriallPlanet2, WorldId.Gof1UnkoriallPlanet3, WorldId.Gof1UnkoriallPlanet4, WorldId.Gof1Murraonge, WorldId.Gof1OuduaraonPlanet1, WorldId.Gof1OuduaraonPlanet2, WorldId.Gof1UngbuPlanet1, WorldId.Gof1UngbuPlanet2, WorldId.Gof1Inniu, WorldId.Gof1NumPlanet1, WorldId.Gof1NumPlanet2, WorldId.Gof1NumPlanet3, WorldId.Gof1KopereyaPlanet1, WorldId.Gof1KopereyaPlanet2, WorldId.Gof1KopereyaPlanet3, WorldId.Gof1KopereyaPlanet4, WorldId.Gof1KopereyaPlanet5, WorldId.Gof1AloiPlanet1, WorldId.Gof1AloiPlanet2, WorldId.Gof1AloiPlanet3, WorldId.Gof1AloiPlanet4, WorldId.Gof1Murnminje, WorldId.Gof1NgaraiyauPlanet1, WorldId.Gof1NgaraiyauPlanet2, WorldId.Gof1NgaraiyauPlanet3, WorldId.Gof1Montorpun, WorldId.Gof1FuryPlanet1, WorldId.Gof1FuryPlanet2, WorldId.Gof1FuryPlanet3, WorldId.Gof1NordaparePlanet1, WorldId.Gof1NordaparePlanet2, WorldId.Gof1NordaparePlanet3, WorldId.Gof1NordaparePlanet4, WorldId.Gof1NordaparePlanet5, WorldId.Gof1NumbaiPlanet1, WorldId.Gof1NumbaiPlanet2, WorldId.Gof1MinguPlanet1, WorldId.Gof1MinguPlanet2, WorldId.Gof1MinguPlanet3, WorldId.Gof1Aries, WorldId.Gof1NulPlanet1, WorldId.Gof1NulPlanet2, WorldId.Gof1MonakoraPlanet1, WorldId.Gof1MonakoraPlanet2, WorldId.Gof1Virgo, WorldId.Gof1MukallontPlanet1, WorldId.Gof1MukallontPlanet2, WorldId.Gof1MukallontPlanet3, WorldId.Gof1Turnminn, WorldId.Gof1UngarbukaPlanet1, WorldId.Gof1UngarbukaPlanet2, WorldId.Gof1MirowaPlanet1, WorldId.Gof1MirowaPlanet2, WorldId.Gof1MirowaPlanet3, WorldId.Gof1NungayaPlanet1, WorldId.Gof1NungayaPlanet2, WorldId.Gof1NungayaPlanet3, WorldId.Gof1NungayaPlanet4, WorldId.AlliancesTerranHomeSystem, WorldId.AlliancesNivelianHomeSystem, WorldId.AlliancesVosskHomeSystem, WorldId.AlliancesShroudNebula, WorldId.AlliancesInnerRealm, WorldId.AlliancesVoidCluster, WorldId.AlliancesBajeefawio1, WorldId.AlliancesCitadel, WorldId.DeepKappaColonialNavy, WorldId.DeepKappaRebel, WorldId.DeepKappaPirate,
            WorldId.DeepKappaAquarianMysteriousMarineSpecies, WorldId.VoidBoss, WorldId.BlackHole, // #516 VoidBoss/BlackHole; v599 StrangerThings->BlackHole (nearest-lower)
            // v616 (Jesse 2026-12-29 — travel audit): Tortuga
            // (469) and Eden Prime (470) were missing, so the
            // table had 469 entries for 471 worlds and any
            // pair-A read for Tortuga/Eden Prime indexed out
            // of range. Nearest-lower, same rule.
            WorldId.StrangerThings, WorldId.Gof1Tortuga,
        };

        // Z offset (from SpaceCenterZ) per slot-within-column:
        // slot % 3 == 0 → -400 (z 150), 1 → +400 (z 950),
        // 2 → +900 (z 1450).
        private static readonly float[] PairSlotZOffsets = new float[]
        {
            -400f, 400f, 900f,
        };

        // Name suffix per slot: slots 0–2 on the X+800 column,
        // slots 3–5 on the X+200 column, slots 6–8 on the X-400
        // column, slots 9–14 on the X-1000 column (slot 12 at
        // z -350, slot 13 at z SpaceCenterZ, slot 14 at z
        // SpaceCenterZ+600). 2026-12-08 (build #260): slots 6–12
        // added. 2026-12-08 (build #264): slot 13 ("West3Centre")
        // added. 2026-12-08 (build #266): slot 14 ("West3North")
        // added — APPENDED, not inserted: slots 0–13 are
        // byte-identical to #264, so no existing ring moves.
        // 2026-12-09 (build #307): slots 15–18 ("West3South2",
        // "West3Centre2", "West3North2", "West3Far2") added —
        // APPENDED, not inserted: slots 0–14 are byte-identical
        // to #266, so no existing ring moves.
        // 2026-12-12 (build #377 — Sol planet worlds): slots
        // 19–25 ("South", "Centre", "WestSouth", "WestNorth",
        // "West2South", "West2Centre2", "West2North") added —
        // APPENDED, not inserted: slots 0–18 are byte-identical
        // to #307, so no existing ring moves. The new slots sit
        // in the unused cells of the X+800 / X+200 / X-400
        // columns (see InterWorldGatePositionForPair).
        private static readonly string[] PairSlotNameSuffixes = new string[]
        {
            "", "East", "Far", "West", "WestEast", "WestFar",
            "West2", "West2East", "West2Far",
            "West3", "West3East", "West3Far", "West3South", "West3Centre",
            "West3North", "West3South2", "West3Centre2", "West3North2",
            "West3Far2", "South", "Centre", "WestSouth", "WestNorth",
            "West2South", "West2Centre2", "West2North",
            // 2026-12-13 (build #383): slot 26 (the Earth ring
            // in every other world / the 27th ring in Earth).
            "EastCentre",
            // 2026-12-15 (build #390 / v382 — Dune system):
            // slots 27-50 (the 24 Dune rings in every existing
            // world; in a Dune world they hold whichever
            // destinations sort there). APPENDED — slots 0-26
            // byte-identical, no existing ring moves or renames.
            "Grid27", "Grid28", "Grid29", "Grid30", "Grid31",
            "Grid32", "Grid33", "Grid34", "Grid35", "Grid36",
            "Grid37", "Grid38", "Grid39", "Grid40", "Grid41",
            "Grid42", "Grid43", "Grid44", "Grid45", "Grid46",
            "Grid47", "Grid48", "Grid49", "Grid50",
        };

        // 2026-12-15 (build #390 / v382 — Dune system): ring
        // positions for slots 27-50, as offsets from the space
        // centre (SpaceCenterX, SpaceCenterZ) = local
        // (-1550, 550); every ring stays at SpaceCenterY.
        // Three intermediate columns sit 300 m from the
        // existing ring columns (local x -750/-1350/-1950/
        // -2550): A x+500 (local -1050), B x-100 (local -1650),
        // C x-700 (local -2250), rows 250 m apart; B's three
        // central rows are omitted (too close to the station /
        // space arrival) and replaced by an east column
        // x+950 (local -600). Local positions (x, z):
        //   27-34 A: (-1050, -350/-100/150/400/650/900/1050/1400)
        //   35-39 B: (-1650, -350/-100/150/1150/1400)
        //   40-47 C: (-2250, -350/-100/150/400/650/900/1150/1400)
        //   48-50 E: (-600, -100/400/750)
        // Clearances (ring outer radius ~21 m, trigger r14):
        // all inside the 2000x2000 space box (local x
        // -2550..-550, z -450..1550; east column 50 m from the
        // east edge, its west-facing arrival point at local
        // x -560 still inside); nearest new-to-existing ring
        // ~158 m (slot 49 vs slot 26), nearest new-to-new
        // 150 m (slots 32/33 — A's z1150 row is shifted to
        // z1050 so the ring clears the moon sphere: centre
        // distance ~384 m, minus outer 21 m = ~363 m > moon
        // radius 350); station >= ~412 m (slot 37 — outside
        // even the 5x Void station crown ~345.5 m + 21 m);
        // return gate >= ~252 m (slot 30; Void return gate
        // >= ~201 m, slot 48); space arrival >= ~335 m
        // (slot 38). Arrival points sit 40 m from their ring,
        // so >= ~110 m from any neighbouring ring centre.
        private static readonly float[] PairSlot27XOffsets = new float[]
        {
            500f, 500f, 500f, 500f, 500f, 500f, 500f, 500f,
            -100f, -100f, -100f, -100f, -100f,
            -700f, -700f, -700f, -700f, -700f, -700f, -700f, -700f,
            950f, 950f, 950f,
        };

        private static readonly float[] PairSlot27ZOffsets = new float[]
        {
            -900f, -650f, -400f, -150f, 100f, 350f, 500f, 850f,
            -900f, -650f, -400f, 600f, 850f,
            -900f, -650f, -400f, -150f, 100f, 350f, 600f, 850f,
            -650f, -150f, 200f,
        };

        /// <summary>
        /// The ring slot (0–18) of the pair (from → to): 0 is
        /// the pair-A ring, 1–18 the remaining destinations in
        /// Homeworlds order. Same-world (from == to) is
        /// degenerate and never called; it returns slot 0 (the
        /// pair-A ring), matching the old behaviour.
        /// 2026-12-08 (build #260): the loop now runs over all
        /// 14 worlds; for the first 7 worlds the answers are
        /// identical to #257 (the 7 new worlds sort after
        /// Pirate, so they only fill slots 6–12).
        /// 2026-12-08 (build #264): the loop now runs over all
        /// 15 worlds; for the first 14 worlds the answers are
        /// identical to #260 (Kaamo sorts last, so it only
        /// fills slot 13).
        /// 2026-12-08 (build #266): the loop now runs over all
        /// 16 worlds; for the first 15 worlds the answers are
        /// identical to #264 (Water sorts last, so it only
        /// fills slot 14).
        /// 2026-12-09 (build #307): the loop now runs over all
        /// 20 worlds; for the first 16 worlds the answers are
        /// identical to #266 (the four new worlds sort last,
        /// so they only fill slots 15–18).
        /// 2026-12-12 (build #377 — Sol planet worlds): the
        /// loop now runs over all 27 worlds; for the first 20
        /// worlds the answers are identical to #307 (the seven
        /// planets sort last, so they only fill slots 19–25).
        /// </summary>
        private static int PairSlot(WorldId from, WorldId to)
        {
            WorldId pairA = PairADestinations[(int)from];
            if (to == pairA)
            {
                return 0;
            }
            int slot = 1;
            for (int i = 0; i < 471; i++) // build #404: 466 worlds; #516: + VoidBoss/BlackHole; v599: + StrangerThings; v616: + Tortuga/Eden Prime (was 469 — Tortuga/Eden destinations fell through to slot 0, the pair-A ring)
            {
                WorldId w = (WorldId)i;
                if (w == from || w == pairA)
                {
                    continue;
                }
                if (w == to)
                {
                    return slot;
                }
                slot++;
            }
            return 0;
        }

        // 2026-12-02 (galaxy map, build 20 — inter-world gate):
        // the gate PAIR, one link, direction by player world.
        // Terran ring (-750, 250, 150) yaw 90° (facing east,
        // into the corridor); Vossk ring the exact mirror
        // (19250, 250, 150) yaw 270° (facing west). Clearances
        // (Terran): return gate (-1300, 250, 370) ~592 m, moon
        // centre (-800, 0, 1200) ~1051 m, station (-1550, 250, 550)
        // ~894 m — all inside the space box. Traffic ships carry
        // NO colliders (SpaceEnvironment), so the ring needs no
        // lane clearance. Arrivals are 40 m from the destination
        // gate, facing it — arriving AT the centre would fire
        // its trigger (sphere r14) and jump the player straight
        // back; 40 m + the 5 s cooldown prevent that (same rule
        // as Kahdor's jumpgate arrival).
        // 2026-12-07 (build #251): the whole space layer moved
        // rigidly by (-9550, +550) — the old ring coordinates were
        // (8800, 250, -400) / (28800, 250, -400). Clearances are
        // unchanged (rigid move).
        public static readonly Vector3 InterWorldGatePosition = new Vector3(SpaceCenterX + 800f, SpaceCenterY, SpaceCenterZ - 400f);
        public const float InterWorldGateYaw = 90f;

        // 2026-12-05 (build #145 — Void homeworld): the gate
        // PAIRS. There are two links now, not one — and the
        // middle world (Vossk) has TWO rings, one per link:
        //   Terran<->Vossk — the original rings, NUMBERS
        //     UNCHANGED: Terran (-750, 250, 150) yaw 90° (facing
        //     east, into the corridor), Vossk (19250, 250, 150)
        //     yaw 270° (facing west).
        //   Vossk<->Void — Vossk's SECOND ring (19250, 250, 950)
        //     yaw 90° (facing east, into the 19450..37450
        //     corridor): same X as the first Vossk ring, mirrored
        //     in Z so the two rings never share a trigger sphere
        //     (800 m apart, r14 each). Void's ring (39250, 250,
        //     150) yaw 270° (facing west) mirrors the Vossk
        //     pair-A ring.
        // 2026-12-06 (build #172 — Terran<->Void pair, Jesse):
        // the THIRD link, direct — Terran's SECOND ring (-750,
        // 250, 950) yaw 90° (facing east) and Void's SECOND
        // ring (39250, 250, 950) yaw 270° (facing west): same
        // X as each world's first ring, mirrored in Z (800 m
        // apart, r14 each). Clearances (Terran east ring):
        // return gate (-1300, 250, 370) ~800 m, station (-1550,
        // 250, 550) ~894 m, moon centre (-800, 0, 1200) ~357 m.
        // 2026-12-07 (build #251): every coordinate above moved
        // by Δ = (−9550, +550) — the clearances are unchanged.
        // All three pairs are adjacent now; the galaxy-map trip
        // still flies straight through Vossk space. The helpers
        // below are per-PAIR (from, to): the ring in `from` on
        // the pair toward `to`, and the arrival in `to` on the
        // pair from `from`. Same-world (from == to) is
        // degenerate and never called; it returns the world's
        // pair-A ring.
        public static Vector3 InterWorldGatePositionForPair(WorldId from, WorldId to)
        {
            // 2026-12-08 (build #257): table-driven — see the
            // pair table above. Same-world returns the pair-A
            // ring, as before. Every existing ring keeps its
            // exact position: slots 0–2 at X+800 (z -400/+400/
            // +900), slots 3–5 at X+200 (same z slots).
            // 2026-12-08 (build #260): four columns now —
            // slots 6–8 at X-400, slots 9–11 at X-1000 (same z
            // slots), slot 12 at X-1000, z SpaceCenterZ-900
            // (z -350). All 13 positions sit inside the space
            // box (local x −2550..−550, z −450..1550); slots
            // 0–5 are unchanged from #257, so all 42 existing
            // ordered pairs keep their exact positions
            // (verified by comparison before this edit).
            // 2026-12-08 (build #264): slot 13 at X-1000, z
            // SpaceCenterZ (z 550) — the fourteenth ring per
            // world. All 14 positions sit inside the space
            // box; slots 0–12 are unchanged from #260, so all
            // 182 existing ordered pairs keep their exact
            // positions (verified by simulation before this
            // edit — see /tmp/gate_sim264.py, 0 moved).
            // 2026-12-08 (build #266): slot 14 at X-1000, z
            // SpaceCenterZ+600 (z 1150) — the fifteenth ring
            // per world, APPENDED. All 15 positions sit inside
            // the space box (local x −2550..−550, z −450..1550);
            // column D is exactly on the box's west edge
            // (−2550), 1000 m west of the station/dock at local
            // x −1550; z 1150 is 200 m clear of slot 11 (z 950)
            // and 300 m clear of slot 12 (z 1450) — well clear
            // of the 21 m ring outer radius. Slots 0–13 are
            // unchanged from #264, so all 210 existing ordered
            // pairs keep their exact positions (verified by
            // simulation before this edit — see
            // /tmp/gate_sim266.py, 0 moved).
            // 2026-12-09 (build #307): slots 15–18 at X-1000,
            // z SpaceCenterZ−700 / −200 / +200 / +800 (z −150 /
            // 350 / 750 / 1350) — the sixteenth through
            // nineteenth rings per world, APPENDED. All 19
            // positions sit inside the space box; slot 15 is
            // 200 m clear of slot 12 (z −350) and 300 m clear
            // of slot 9 (z 150), slot 16 is 200 m clear of
            // slots 9 and 13 (z 150 / 550), slot 17 is 200 m
            // clear of slots 13 and 10 (z 550 / 950), slot 18
            // is 200 m clear of slot 14 (z 1150) and 100 m
            // clear of slot 11 (z 1450) — ~5x the 21 m ring
            // outer radius. Slots 0–14 are unchanged from
            // #266, so all 240 existing ordered pairs keep
            // their exact positions (verified by simulation
            // before this edit — see gate_sim307.py, 0 moved).
            if (from == to)
            {
                to = PairADestinations[(int)from];
            }
            // 2026-12-12 (build #377 — Sol planet worlds):
            // slots 19–25 fill unused cells of the X+800 /
            // X+200 / X-400 columns (local x -750 / -1350 /
            // -1950; the X-1000 column is full). Local
            // positions: 19 (-750, -350), 20 (-750, 550),
            // 21 (-1350, -350), 22 (-1350, 1150),
            // 23 (-1950, -350), 24 (-1950, 750),
            // 25 (-1950, 1150) — all inside the space box
            // (x -2550..-550, z -450..1550). Clearances:
            // station (-1550, 550) >= 447 m (slot 24; slot 20
            // is 800 m east on the station's own z), arrival
            // (-1550, 830) >= 377 m (slot 22), return gate
            // (-1300, 370) >= 579 m (slot 20; the Void return
            // gate at local (-779, -5) is >= 345 m from slot
            // 19), moon centre (-800, 1200, r350) >= 552 m
            // horizontally (slot 22 — outside the moon body,
            // unlike slots 1/2 which skim it), nearest
            // existing ring 200 m (slots 22/24/25 vs their
            // column neighbours) — ~10x the 21 m ring outer
            // radius. Slots 0–18 are unchanged from #307, so
            // all 380 existing ordered pairs keep their exact
            // positions.
            int slot = PairSlot(from, to);
            // 2026-12-15 (build #390 / v382 — Dune system):
            // slots 27-50 from the offset tables above; the
            // slot 0-26 formula below is untouched, so every
            // existing ring keeps its exact position.
            if (slot >= 51)
            {
                // Build #402 (GoF2 systems): slots 51-184 on two
                // raised layers (Y 430 / 470, inside the Y60-500
                // space band, clear of the Y250 ring field, the
                // station and the moon): an 11-column grid,
                // x offsets -900..+900 step 180, z offsets
                // -900..+900 step 180, 67 rings per layer.
                // Only rings actually built stand here (see
                // SpaceEnvironment.BuildDune); the position math
                // covers every pair so radar / DEST / arrival
                // never index out of range.
                int gi = slot - 51;
                int layer = gi / 67;
                int cell = gi % 67;
                int col = cell % 11;
                int row = cell / 11;
                return new Vector3(
                    SpaceCenterX - 900f + col * 180f
                        + WorldData.WorldOffsetFor(from),
                    (layer % 4 == 0 ? 430f : layer % 4 == 1 ? 470f : layer % 4 == 2 ? 390f : 350f), // build #404 layers cycle
                    SpaceCenterZ - 900f + row * 180f);
            }
            if (slot >= 27)
            {
                return new Vector3(
                    SpaceCenterX + PairSlot27XOffsets[slot - 27]
                        + WorldData.WorldOffsetFor(from),
                    SpaceCenterY,
                    SpaceCenterZ + PairSlot27ZOffsets[slot - 27]);
            }
            // 2026-12-13 (build #383): slot 26 at local
            // (-750, 350) — X+800 column, z SpaceCenterZ-200,
            // 200 m from slots 0/20, clear of station/return
            // gate/moon; slots 0-25 unchanged.
            float x = SpaceCenterX + (slot == 19 || slot == 20 || slot == 26 ? 800f : slot == 21 || slot == 22 ? 200f : slot >= 23 && slot <= 25 ? -400f : slot < 3 ? 800f : slot < 6 ? 200f : slot < 9 ? -400f : -1000f)
                + WorldData.WorldOffsetFor(from);
            float z = slot == 26 ? SpaceCenterZ - 200f : slot == 19 || slot == 21 || slot == 23 ? SpaceCenterZ - 900f : slot == 20 ? SpaceCenterZ : slot == 22 || slot == 25 ? SpaceCenterZ + 600f : slot == 24 ? SpaceCenterZ + 200f : slot == 12 ? SpaceCenterZ - 900f : slot == 13 ? SpaceCenterZ : slot == 14 ? SpaceCenterZ + 600f : slot == 15 ? SpaceCenterZ - 700f : slot == 16 ? SpaceCenterZ - 200f : slot == 17 ? SpaceCenterZ + 200f : slot == 18 ? SpaceCenterZ + 800f : SpaceCenterZ + PairSlotZOffsets[slot % 3];
            return new Vector3(x, SpaceCenterY, z);
        }

        public static float InterWorldGateYawForPair(WorldId from, WorldId to)
        {
            // 2026-12-08 (build #257): arithmetic — east (90 deg)
            // when the destination lies east of the origin
            // (higher X offset), west (270 deg) otherwise. Every
            // Terran departure faces east, every Mars / Void /
            // Pirate departure faces west, Vossk faces west only
            // toward Terran — exactly the old if-chain's answers
            // for all 12 existing pairs.
            if (from == to)
            {
                to = PairADestinations[(int)from];
            }
            return WorldData.WorldOffsetFor(to) > WorldData.WorldOffsetFor(from)
                ? InterWorldGateYaw : 270f;
        }

        // Build #403 / v395 (Jesse 2026-12-18, Kappa video:
        // "when the user vehicle enters a space area that they
        // don't immediately enter right into another jump
        // gate"): arrivals used to land 40 m short of a ring
        // FACING it at whatever speed the jump was flown at,
        // guarded only by a 10 s timer — in the dense GoF2
        // ring field (raised layers 40 m apart vertically,
        // 180 m grid) the ship was inside the cluster and a
        // slow drift / surviving autopilot leg / expired timer
        // put it through another ring. Now: 90 m clear of the
        // ring centre (>4x the 21 m outer radius, >6x the r14
        // trigger; nearest OTHER ring centre >= ~78 m in the
        // full 185-slot field, verified by simulation), heading
        // AWAY from the ring, level at cruise (settle at the
        // teleport), plus the arrival grace below.
        public const float GateArrivalOffset = 90f;
        // Grace clears only once the ship is this far from
        // EVERY space ring standing in the current world —
        // read from the actual JumpGateTrigger objects, so it
        // holds for the ring field and for one gate per system.
        public const float GateArrivalGraceClearRadius = 60f;

        public static Vector3 InterWorldGateArrivalPositionForPair(WorldId from, WorldId to)
        {
            // GateArrivalOffset short of the `to` world's ring
            // on the pair from `from`, on the ring's axis.
            float yaw = InterWorldGateYawForPair(to, from);
            Vector3 forward = new Vector3(
                Mathf.Sin(yaw * Mathf.Deg2Rad), 0f,
                Mathf.Cos(yaw * Mathf.Deg2Rad));
            return InterWorldGatePositionForPair(to, from) - forward * GateArrivalOffset;
        }

        public static float InterWorldGateArrivalYawForPair(WorldId from, WorldId to)
        {
            // Heading AWAY from the ring (build #403): the old
            // facing-the-ring arrival flew the ship back into
            // the trigger it had just come through.
            return InterWorldGateYawForPair(to, from) + 180f;
        }

        /// <summary>
        /// The ring's GameObject name for a pair: the original
        /// names for the original pair, "…East" for a world's
        /// second ring — Vossk's east ring (to Void), Terran's
        /// east ring (to Void, build #172), Void's east ring
        /// (to Terran, build #172) — "…Void" for the Void ring.
        /// 2026-12-06 (build #186 — Martian Prime): "…Far" for a
        /// world's third ring (z +900 — build #200 moved it from
        /// +1200, which sat outside the space box — to Mars /
        /// from Mars to Void) — TerranFar, VosskFar, VoidFar,
        /// "InterWorldGateMars" / "InterWorldGateMarsEast" for
        /// Mars's first two rings (to Terran / to Vossk).
        /// </summary>
        public static string InterWorldGateNameForPair(WorldId from, WorldId to)
        {
            // 2026-12-08 (build #257): table-driven — the
            // origin world's name (Terran keeps the bare legacy
            // name for its pair-A ring) + the slot suffix.
            // Reproduces every existing name: InterWorldGate,
            // …TerranEast / …TerranFar, …Vossk / …VosskEast /
            // …VosskFar, …Void / …VoidEast / …VoidFar, …Mars /
            // …MarsEast / …MarsFar.
            if (from == to)
            {
                to = PairADestinations[(int)from];
            }
            int slot = PairSlot(from, to);
            string prefix = (from == WorldId.Terran && slot == 0)
                ? "InterWorldGate"
                : "InterWorldGate" + from.ToString();
            return prefix + (slot < PairSlotNameSuffixes.Length
                ? PairSlotNameSuffixes[slot] : "Grid" + slot); // build #402: GoF2 slots 51-184
        }

        /// <summary>
        /// Do two worlds share a direct inter-world gate pair?
        /// 2026-12-06 (build #186 — Martian Prime, Jesse: every
        /// world gates to every other world): all one-hundred-
        /// ninety pairs exist now — every world gates to every
        /// other world — so any two different worlds are adjacent.
        /// Same-world is never adjacent.
        /// </summary>
        public static bool AreInterWorldPairAdjacent(WorldId a, WorldId b)
        {
            if (a == b)
            {
                return false;
            }
            // Build #403 (Jesse): ONE jumpgate per system in
            // ALL 49 systems, not pair rings — DEST/Khador pair
            // rows would point at rings that do not stand.
            return false;
        }

        /// <summary>
        /// The pair-A destination of a world — the far end of
        /// its ORIGINAL (single-ring) link: Terran -> Vossk,
        /// Vossk -> Terran, Void -> Vossk, Mars -> Terran. The DEST rows list
        /// the pair-A row first (see GetAutopilotDestinations),
        /// so the world-map tap — which matches the FIRST
        /// IsInterWorldGate row — lands on the ring the map
        /// marks (the pair-A ring).
        /// </summary>
        public static WorldId InterWorldGatePairADestinationFor(WorldId world)
        {
            // 2026-12-08 (build #257): the pair-A table —
            // Terran→Vossk, Vossk→Terran, Void→Vossk,
            // Mars→Terran (unchanged), Nivelian→Mars,
            // Midorian→Nivelian, Pirate→Midorian (proposed,
            // nearest-lower neighbour, design §3).
            // 2026-12-08 (build #260): the seven new worlds use
            // their nearest-lower neighbour (Octopod→Pirate,
            // Grey→Octopod, Bobolian→Grey, Ceti→Bobolian,
            // Leonid→Ceti, Occular→Leonid, Old Ones→Occular) —
            // proposed, design §3.
            // 2026-12-08 (build #264): Kaamo→Old Ones
            // (nearest-lower neighbour — proposed, design §3).
            // 2026-12-08 (build #266): Water→Kaamo
            // (nearest-lower neighbour — proposed, design §3).
            // 2026-12-09 (build #307): Vossk2→Water,
            // Nivelian2→Vossk2, Midorian2→Nivelian2,
            // Pirate2→Midorian2 (nearest-lower neighbour —
            // proposed, design §3).
            return (int)world < PairADestinations.Length
                ? PairADestinations[(int)world] : world;
        }

        /// <summary>
        /// Every inter-world ring standing in `world`, pair-A
        /// first, then the remaining destinations in Homeworlds
        /// order: 19 rings per world, 380 ordered pairs total.
        /// 2026-12-08 (build #260): the per-world if-chains
        /// (7 worlds × 6 calls) are replaced by this loop over
        /// GalaxyTravel.Homeworlds — 14 worlds makes explicit
        /// chains unmaintainable, and the loop produces exactly
        /// the same 42 calls for the first 7 worlds (pair-A
        /// first, then Homeworlds order — the same order the
        /// chains listed). The radar plots all of them. The
        /// DEST rows keep pair-A first.
        /// 2026-12-08 (build #264): the loop now covers 15
        /// worlds — Kaamo appends last, so the first 14 worlds
        /// keep their 13 #260 rings in place and gain Kaamo as
        /// their 14th.
        /// 2026-12-08 (build #266): the loop now covers 16
        /// worlds — Water appends last, so the first 15 worlds
        /// keep their 14 #264 rings in place and gain Water as
        /// their 15th.
        /// 2026-12-09 (build #307): the loop now covers 20
        /// worlds — the four new worlds append last, so the
        /// first 16 worlds keep their 15 #266 rings in place
        /// and gain the copies as their 16th–19th.
        /// </summary>
        public static Vector3[] InterWorldGatePositionsFor(WorldId world)
        {
            // 2026-12-08 (build #260): table-driven — pair-A
            // first, then every other world in Homeworlds
            // order (GalaxyTravel.Homeworlds is the canonical
            // order: Terran, Vossk, Void, Mars, Nivelian,
            // Midorian, Pirate, Octopod, Grey, Bobolian, Ceti,
            // Leonid, Occular, Old Ones).
            // 2026-12-08 (build #264): Kaamo appends last in
            // Homeworlds order (after Old Ones).
            // 2026-12-08 (build #266): Water appends last in
            // Homeworlds order (after Kaamo).
            // 2026-12-09 (build #307): the four new worlds
            // append last in Homeworlds order (after Water),
            // in offset order (Vossk2, Nivelian2, Midorian2,
            // Pirate2).
            // Build #402: only physically built rings are
            // listed (pre-existing 52 worlds + same-system
            // siblings for GoF2 planets; Dune worlds keep all
            // 51) — the radar must not plot rings that do not
            // stand. Pair-A first, as before.
            System.Collections.Generic.List<Vector3> positions =
                new System.Collections.Generic.List<Vector3>();
            // Build #403: a planet plots only its ONE system
            // jumpgate (gate planet) or nothing (other planets).
            if (IsSystemGateWorld(world))
            {
                positions.Add(SystemGatePositionFor(world));
            }
            return positions.ToArray();
        }

        // The single-world forms below are the Terran<->Vossk
        // pair-A ring for Terran/Vossk (the original pair, numbers
        // unchanged), the pair-A ring for Void (Vossk<->Void) and
        // for Mars (Terran<->Mars, build #186). They stay for the
        // callers that only ever mean one ring (the space-creature
        // gate anchor, the world-map edge marker, Kahdor's old
        // single-destination arrival) — the pair-aware callers
        // (DEST rows, the gate trigger, the gate jump itself) use
        // the ForPair forms above, and the radar plots every ring
        // via InterWorldGatePositionsFor.

        // ---- Build #403 / v395: one jumpgate per system ----
        // Jesse: "only one jump gate per system... For all the
        // galaxy on fire 2 systems go off of the original game"
        // + "each jump gate in each system should give you the
        // option of going to the previous system or the next
        // system in line." The system gate stands at the pair-A
        // ring position of the gate planet (a normal Y250 ring,
        // clear of station/arrival/return gate); its trigger
        // destination is the gate world itself, which
        // RequestInterWorldJump intercepts into the prev/next
        // prompt. Ground + return (planet<->space) gates are
        // unchanged on every planet — they are how a planet is
        // entered/left, not inter-system travel.
        public static Vector3 SystemGatePositionFor(WorldId world)
        {
            return InterWorldGatePositionForPair(
                world, InterWorldGatePairADestinationFor(world));
        }

        public static float SystemGateYawFor(WorldId world)
        {
            return InterWorldGateYawForPair(
                world, InterWorldGatePairADestinationFor(world));
        }

        // Build #403 (Jesse picks 2026-12-18): non-GoF2 gate
        // planets — Sol = Earth, Astere = Eden Prime, Dune =
        // Arrakis; single-planet systems gate at their sole
        // planet. Parallel name/world tables.
        private static readonly string[] NonGof2GateSystems =
        {
            "Sol System", "Outpost System", "Midorian System",
            "Nivelian System", "Vossk System", "Jinetali System",
            "Tjeya System", "Bobolian System", "Hydra System",
            "Lynx System", "Occular System", "Old Ones System",
            "Aqua System", "Void System", "Dune System",
            "The Black Hole", // build #516
            "Stranger System", // v599 (sole planet gate)
        };

        private static readonly WorldId[] NonGof2GateWorlds =
        {
            WorldId.Earth,     // Sol (Jesse)
            WorldId.Terran,    // Astere = Eden Prime (Jesse)
            WorldId.Midorian2, // Midorian Home World (sole)
            WorldId.Nivelian2, // Nivelian Home World (sole)
            WorldId.Vossk2,    // Vossk Home World (sole)
            WorldId.Octopod,   // Jinetali (sole)
            WorldId.Grey,      // Tjeya (sole)
            WorldId.Bobolian,  // Bobolian (sole)
            WorldId.Ceti,      // Hydra (sole)
            WorldId.Leonid,    // Lynx (sole)
            WorldId.Occular,   // Occular (sole)
            WorldId.OldOnes,   // Old Ones (sole)
            WorldId.Water,     // Aqua (sole)
            WorldId.Void,      // Void (sole)
            WorldId.Arrakis,   // Dune (Jesse)
            WorldId.BlackHole, // The Black Hole (sole, build #516)
            WorldId.StrangerThings, // Stranger Things (sole, v599)
        };

        public static bool IsSystemGateWorld(WorldId world)
        {
            if (Gof2Data.HasJumpGate(world)
                || NeoxData.HasJumpGate(world)
                || ExtraData.HasJumpGate(world))
            {
                return true;
            }
            for (int i = 0; i < NonGof2GateWorlds.Length; i++)
            {
                if (NonGof2GateWorlds[i] == world)
                {
                    return true;
                }
            }
            return false;
        }

        // The gate world of a GalaxyTravel.Systems entry, or
        // (WorldId)(-1) when the system has no jumpgate (the
        // seven original GoF2 no-gate systems). Non-GoF2 systems
        // await Jesse's gate-planet pick: until then their
        // existing gates stay and a system-gate arrival lands at
        // the first member (Sol: Earth), flagged for his call.
        public static WorldId GateWorldForGalaxySystem(int index)
        {
            if (index < 0 || index >= GalaxyTravel.Systems.Length)
            {
                return (WorldId)(-1);
            }
            GalaxyTravel.SystemInfo system = GalaxyTravel.Systems[index];
            for (int i = 0; i < Gof2Data.Systems.Length; i++)
            {
                if (Gof2Data.Systems[i].Name == system.Name)
                {
                    return Gof2Data.GateWorldForSystem(i);
                }
            }
            for (int i = 0; i < NeoxData.Systems.Length; i++)
            {
                if (NeoxData.Systems[i].Name == system.Name)
                {
                    return NeoxData.GateWorldForSystem(i);
                }
            }
            for (int i = 0; i < ExtraData.Systems.Length; i++)
            {
                if (ExtraData.Systems[i].Name == system.Name)
                    return ExtraData.GateWorldForSystem(i);
            }
            for (int i = 0; i < NonGof2GateSystems.Length; i++)
            {
                if (NonGof2GateSystems[i] == system.Name)
                {
                    return NonGof2GateWorlds[i];
                }
            }
            return (WorldId)(-1);
        }

        // Previous/next GATED system in Galaxy Map order,
        // wrapping at the ends (Sol <-> Dune). No-gate GoF2
        // systems are skipped, as in the original game (Khador
        // / Galaxy Map / DEST still reach them).
        public static int AdjacentGatedSystemIndex(int from, int step)
        {
            int count = GalaxyTravel.Systems.Length;
            for (int i = 1; i <= count; i++)
            {
                int index = ((from + step * i) % count + count) % count;
                if (GateWorldForGalaxySystem(index) != (WorldId)(-1))
                {
                    return index;
                }
            }
            return from;
        }

        // ---- Build #430 (Jesse 2026-12-19): Galaxy Map
        // jumpgate route guidance. The destination chosen on
        // the Galaxy Map ("Use jump gates") is kept here so
        // every system-gate prompt along the way can show
        // which choice leads toward it. Set/cleared by
        // TargetLockSystem's gate route; null = free gate
        // use, prompt behaves exactly as before.
        public static WorldId? GateGuidanceTarget { get; private set; }

        public static void SetGateGuidanceTarget(WorldId? target)
        {
            GateGuidanceTarget = target;
        }

        // 2026-12-25 (Jesse): AUTO TRAVEL on the Galaxy Map
        // route confirmation — armed only for that one gate
        // route, every system gate on the way takes the
        // starred choice toward GateGuidanceTarget by itself
        // instead of opening the prompt, hop after hop until
        // the destination. Set/cleared by TargetLockSystem
        // with the route; false = prompt as before.
        public static bool GateAutoTravel { get; private set; }

        public static void SetGateAutoTravel(bool autoTravel)
        {
            GateAutoTravel = autoTravel;
        }

        // The gated system a gate route aims for: the target
        // system itself when it has a jumpgate, else the
        // nearest gated system by Galaxy Map order (ties go
        // to the next system) — gates skip no-gate systems,
        // so that is the closest a gate can land.
        public static int GateRouteSystemIndex(int targetSystem)
        {
            int count = GalaxyTravel.Systems.Length;
            if (targetSystem < 0 || targetSystem >= count)
            {
                return -1;
            }
            if (GateWorldForGalaxySystem(targetSystem) != (WorldId)(-1))
            {
                return targetSystem;
            }
            for (int d = 1; d <= count; d++)
            {
                int next = (targetSystem + d) % count;
                if (GateWorldForGalaxySystem(next) != (WorldId)(-1))
                {
                    return next;
                }
                int prev = ((targetSystem - d) % count + count) % count;
                if (GateWorldForGalaxySystem(prev) != (WorldId)(-1))
                {
                    return prev;
                }
            }
            return targetSystem;
        }

        // Gate hops from one gated system to another stepping
        // prev (-1) or next (+1) through AdjacentGatedSystemIndex
        // (wrapping, no-gate systems skipped).
        public static int GateChainSteps(int fromSystem, int toSystem,
            int step)
        {
            if (fromSystem == toSystem)
            {
                return 0;
            }
            int count = GalaxyTravel.Systems.Length;
            int current = fromSystem;
            for (int i = 1; i <= count; i++)
            {
                current = AdjacentGatedSystemIndex(current, step);
                if (current == toSystem)
                {
                    return i;
                }
            }
            return count;
        }

        // Which gate choice leads toward the guidance target
        // from the current system: -1 previous, +1 next, 0 =
        // already in the route's end system (destination
        // system, or nearest gated system to an ungated one).
        // jumps = gate hops remaining that way.
        public static int GateGuidanceDirection(int currentSystem,
            WorldId target, out int jumps)
        {
            jumps = 0;
            int targetSystem = GalaxyTravel.SystemIndexFor(target);
            if (currentSystem < 0 || targetSystem < 0)
            {
                return 0;
            }
            int route = GateRouteSystemIndex(targetSystem);
            if (currentSystem == route)
            {
                return 0;
            }
            int next = GateChainSteps(currentSystem, route, 1);
            int prev = GateChainSteps(currentSystem, route, -1);
            if (next <= prev)
            {
                jumps = next;
                return 1;
            }
            jumps = prev;
            return -1;
        }

        private void ShowSystemGatePrompt()
        {
            int current = GalaxyTravel.SystemIndexFor(
                GameManager.CurrentWorld);
            int prev = AdjacentGatedSystemIndex(current, -1);
            int next = AdjacentGatedSystemIndex(current, 1);
            jumpCooldownUntil = Time.time + 5f;
            // 2026-12-25 (Jesse): AUTO TRAVEL — take the
            // starred choice toward the route destination
            // without opening the prompt: PREVIOUS / NEXT
            // SYSTEM while hops remain, then NEARBY PLANET
            // for a destination planet in this system. The
            // route then chains to the next gate exactly as
            // a tapped choice did. If the jump cannot start,
            // fall through to the manual prompt so the trip
            // is never stuck at a silent ring.
            if (GateAutoTravel && GateGuidanceTarget.HasValue)
            {
                WorldId autoDest = GateGuidanceTarget.Value;
                int autoJumps;
                int autoDirection = GateGuidanceDirection(
                    current, autoDest, out autoJumps);
                bool autoStarted = false;
                string autoChoice = null;
                if (autoDirection > 0)
                {
                    autoStarted = StartSystemGateJump(next);
                    autoChoice = "NEXT SYSTEM — "
                        + GalaxyTravel.Systems[next].Name;
                }
                else if (autoDirection < 0)
                {
                    autoStarted = StartSystemGateJump(prev);
                    autoChoice = "PREVIOUS SYSTEM — "
                        + GalaxyTravel.Systems[prev].Name;
                }
                else if (autoDest != GameManager.CurrentWorld
                    && GalaxyTravel.SystemIndexFor(autoDest)
                        == current)
                {
                    autoStarted =
                        StartSystemGatePlanetJump(autoDest);
                    autoChoice = "NEARBY PLANET — "
                        + GalaxyTravel.DisplayName(autoDest);
                }
                if (autoStarted)
                {
                    if (HUD.IsCreated)
                    {
                        HUD.Instance.ShowMessage(
                            "AUTO TRAVEL — " + autoChoice
                            + ", route to "
                            + GalaxyTravel.DisplayName(autoDest)
                            + (autoJumps > 1
                                ? " (" + (autoJumps - 1)
                                    + " more gates after this)"
                                : ""), 4f);
                    }
                    return;
                }
            }
            if (!HUD.IsCreated || !HUD.Instance.ShowSystemGatePrompt(
                    prev, current, next,
                    () => StartSystemGateJump(prev),
                    () => StartSystemGateJump(next),
                    // Build #417 (Jesse): also travel to a
                    // nearby planet in the same system.
                    destination => StartSystemGatePlanetJump(destination),
                    () => { jumpCooldownUntil = Time.time + 5f; }))
            {
                // No HUD / prompt already up: stay put, cooldown
                // armed so the ring does not retrigger instantly.
                jumpCooldownUntil = Time.time + 5f;
            }
        }

        // Build #417 (Jesse): system jumpgate -> a nearby
        // planet in the SAME system. Same arrival as a
        // prev/next system jump (that planet's space-arrival
        // point, clear of its station and every ring); no
        // Energy Cells, like all gate travel. Refuses a
        // destination outside the current system, the current
        // planet itself, or while a jump is already running —
        // the prompt stays up on a refusal.
        private bool StartSystemGatePlanetJump(WorldId destination)
        {
            if (jumpInProgress || jumpRoutineActive
                || destination == GameManager.CurrentWorld
                || GalaxyTravel.SystemIndexFor(destination)
                    != GalaxyTravel.SystemIndexFor(
                        GameManager.CurrentWorld))
            {
                return false;
            }
            planetTravelArrival = true;
            jumpCooldownUntil = Time.time + 5f;
            StartCoroutine(InterWorldJumpRoutine(destination));
            return true;
        }

        private bool StartSystemGateJump(int systemIndex)
        {
            WorldId destination = GateWorldForGalaxySystem(systemIndex);
            if (destination == (WorldId)(-1) || jumpInProgress
                || jumpRoutineActive)
            {
                return false;
            }
            // Arrive at that system's gate planet space-arrival
            // point (clear of its gate/station), like a planet
            // approach — never inside another ring.
            planetTravelArrival = true;
            jumpCooldownUntil = Time.time + 5f;
            StartCoroutine(InterWorldJumpRoutine(destination));
            return true;
        }

        public static Vector3 InterWorldGatePositionFor(WorldId world)
        {
            // 2026-12-08 (build #257): the pair-A ring, via the
            // pair-A table — no per-world cases left.
            return InterWorldGatePositionForPair(world, InterWorldGatePairADestinationFor(world));
        }

        public static float InterWorldGateYawFor(WorldId world)
        {
            return InterWorldGateYawForPair(world, InterWorldGatePairADestinationFor(world));
        }

        public static Vector3 InterWorldGateArrivalPositionFor(WorldId world)
        {
            // Arrival in `world` from its pair-A neighbour.
            return InterWorldGateArrivalPositionForPair(InterWorldGatePairADestinationFor(world), world);
        }

        public static float InterWorldGateArrivalYawFor(WorldId world)
        {
            return InterWorldGateArrivalYawForPair(InterWorldGatePairADestinationFor(world), world);
        }
        public const float SpaceCenterY = 250f;
        // 2026-11-30 (Jesse): space area = ground area — 600 -> 1000
        // (play box X 7000..9000, Z ±1000: 2000x2000 m, the same 4 km²
        // as the 2000x2000 ground). Same centre, same Y band 60..500.
        public const float SpaceHalfExtent = 1000f;
        // Build #516 follow-up (Jesse): The Black Hole region
        // is a big room — 4,400 x 4,400 m instead of the
        // standard 2,000 x 2,000 space box — so the whole
        // City Destroyer ring (1,400 m radius, 600 m discs)
        // is inside the playable area with room to fly around
        // and behind it. Every other world is unchanged.
        public const float BlackHoleSpaceHalfExtent = 2200f;

        public static float SpaceHalfExtentFor(WorldId world)
        {
            return world == WorldId.BlackHole
                ? BlackHoleSpaceHalfExtent
                : SpaceHalfExtent;
        }
        public const float SpaceMinY = 60f;
        public const float SpaceMaxY = 500f;

        /// <summary>
        /// Build #359 (Jesse): the space-flight floor for a world.
        /// Normally SpaceMinY (60), but a tall station's bounds
        /// centre can sit below that floor — Mars about Y 75,
        /// Kaamo about Y 39 and the 5x Void station about Y -475
        /// with the staged meshes — so the floor drops to 25 m
        /// below the dock centre where needed. Without this the
        /// centre target would be visible in DEST/KAHDOR but the
        /// ship would clamp above the dock zone, most severely at
        /// Void. During a cross-world transit the lower of the
        /// origin/destination floors applies for the whole trip,
        /// so the clamp cannot snap the ship upward mid-corridor.
        /// The ceiling and every other world's floor are unchanged
        /// unless its own dock centre requires the drop.
        /// </summary>
        public static float SpaceMinYFor(WorldId world)
        {
            float floor = Mathf.Min(
                SpaceMinY,
                StationMaterials.StationDockPositionFor(world).y - 25f);
            if (GalaxyTravel.InTransit)
            {
                floor = Mathf.Min(
                    floor,
                    StationMaterials.StationDockPositionFor(GalaxyTravel.TransitFrom).y - 25f);
                floor = Mathf.Min(
                    floor,
                    StationMaterials.StationDockPositionFor(GalaxyTravel.TransitTo).y - 25f);
            }
            return floor;
        }

        public static readonly Vector3 StationPosition = new Vector3(SpaceCenterX, SpaceCenterY, SpaceCenterZ);
        public static readonly Vector3 SpaceArrivalPosition = new Vector3(SpaceCenterX, 260f, SpaceCenterZ + 280f);
        public const float SpaceArrivalYaw = 180f;

        public static readonly Vector3 ReturnGatePosition = new Vector3(SpaceCenterX + 250f, SpaceCenterY, SpaceCenterZ - 180f);
        public const float ReturnGateYaw = -54f;

        public static readonly Vector3 GroundReturnPosition = new Vector3(0f, 300f, -60f);
        public const float GroundReturnYaw = 0f;

        public const float GateRingRadius = 18f;
        public const float GateTubeRadius = 3f;

        // A save is a space save when the saved position is in the
        // space zone. The ground world spans x -980..+980, so 4000
        // is unambiguous.
        private const float SpaceZoneMinX = 4000f;

        public static bool IsInSpace { get; private set; }

        private static JumpGateSystem instance;

        private bool jumpInProgress;
        // Build #496 (piece 4): true for the whole life of a
        // jump coroutine, cleared only by its finally. The
        // 30 s watchdog below may clear jumpInProgress during
        // a long lazy build of an unvisited far world; route
        // chaining must read THIS flag, or it reads the
        // watchdog clearing as "prompt cancelled" and kills
        // a multi-hop gate route mid-build.
        private bool jumpRoutineActive;
        private float jumpStartedAt;
        private float jumpCooldownUntil;
        private float m_worldReconcileFrame;
        // Build #403 / v395: arrival grace — armed on every
        // space arrival, gates cannot fire until the ship is
        // GateArrivalGraceClearRadius clear of every space ring
        // in the current world (UpdateGateArrivalGrace). The
        // timed cooldown alone expired while a slow ship was
        // still inside the ring cluster. Cached trigger list
        // is refreshed on arm (rings built since are included).
        private bool gateArrivalGrace;
        private JumpGateTrigger[] gateArrivalGraceTriggers;
        // Build #381 / v373 piece B (Jesse): true while the
        // running inter-world routine is a planet-approach
        // arrival (RequestPlanetTravel) rather than a ring
        // jump — TeleportInterWorld then lands the ship at the
        // destination's space-arrival point free-flying, never
        // at a ring. Set by RequestPlanetTravel, cleared by
        // RequestInterWorldJump and by the routine's finally,
        // so a failed build can never leak it into a later
        // ring jump.
        private bool planetTravelArrival;

        /// <summary>Build #381 / v373 piece B: true while any
        /// jump routine (ring or planet travel) is running —
        /// SpaceEnvironment's approach Loading phase reads it to
        /// tell a finished-but-failed load from one still
        /// building.</summary>
        public static bool IsJumpInProgress
        {
            get { return instance != null && instance.jumpInProgress; }
        }

        /// <summary>Build #496 (piece 4): true while a jump
        /// coroutine is actually alive, watchdog-proof (see
        /// jumpRoutineActive). Gate-route chaining and the
        /// planet-approach Loading phase wait on this, so a
        /// far hop whose destination world takes over 30 s
        /// to build still chains to the next hop.</summary>
        public static bool IsJumpRoutineActive
        {
            get { return instance != null && instance.jumpRoutineActive; }
        }

        // 2026-12-08 (build #283 — Jesse: "The land should be
        // hidden from space"): frame counter for the space-side
        // safety net in Update (see there). Time.frameCount, not
        // Time.time, so it still runs in PhotoMode (timeScale 0).
        private int m_spaceVisibilityCheckFrame;
        // 2026-12-13 (build #382, Jesse: asteroids STILL in the sky
        // + Kaamo flicker shards): frame counter for the ground-side
        // mirror safety net in Update (see there).
        private int m_groundVisibilityCheckFrame;

        // Ground rendering state, captured at jump-out, restored at
        // jump-back (RenderSettings + camera). The day/night cycle
        // is frozen in space and resumed on return.
        private bool savedStateValid;
        private Material savedSkybox;
        private bool savedFog;
        private Color savedFogColor;
        private float savedFogStart;
        private float savedFogEnd;
        private Color savedAmbientSky;
        private Color savedAmbientEquator;
        private Color savedAmbientGround;
        private CameraClearFlags savedClearFlags;
        private Color savedBackgroundColor;
        private float savedFarClipPlane;

        private Material groundGateDiscMat;
        private Material vosskGateDiscMat;
        // 2026-12-05 (build #145 — Void homeworld): the Void
        // ground gate's disc, pulsed in Update like the other
        // two (same cyan until build #147 gives the Void world
        // its pink theme — see WorldTheme.GateDiscColor).
        private Material voidGateDiscMat;
        // 2026-12-06 (build #186 — Martian Prime): the Mars
        // ground gate's disc, pulsed in Update like the others
        // (orange, see WorldTheme.GateDiscColor).
        private Material marsGateDiscMat;
        // 2026-12-08 (build #257 — Nivelian/Midorian/Pirate
        // homeworlds): the new worlds' ground gate discs,
        // pulsed in Update like the others.
        private Material nivelianGateDiscMat;
        private Material midorianGateDiscMat;
        private Material pirateGateDiscMat;
        // 2026-12-08 (build #260 — seven new worlds): the new
        // worlds' ground gate discs, pulsed in Update like the
        // others (teal / grey / violet / orange / gold / lime /
        // magenta — see WorldTheme.GateDiscColor).
        private Material octopodGateDiscMat;
        private Material greyGateDiscMat;
        private Material bobolianGateDiscMat;
        private Material cetiGateDiscMat;
        private Material leonidGateDiscMat;
        private Material occularGateDiscMat;
        private Material oldOnesGateDiscMat;
        // 2026-12-08 (build #264 — Kaamo World): the Kaamo
        // ground gate's disc, pulsed in Update like the others
        // (dark red — see WorldTheme.GateDiscColor).
        private Material kaamoGateDiscMat;
        // 2026-12-08 (build #266 — Water World): the Water
        // ground gate's disc, pulsed in Update like the others
        // (water blue — see WorldTheme.GateDiscColor).
        private Material waterGateDiscMat;
        // 2026-12-09 (build #307 — Vossk / Nivelian / Midorian
        // systems + Pirate copy in Shima): the four copies'
        // ground gate discs, pulsed in Update like the others.
        // Each reuses its source world's disc colour (see
        // WorldTheme.GateDiscColor — the copy branches live
        // there, not here).
        private Material vossk2GateDiscMat;
        private Material nivelian2GateDiscMat;
        private Material midorian2GateDiscMat;
        private Material pirate2GateDiscMat;
        // 2026-12-12 (build #377 — Sol planet worlds): the
        // seven planets' ground gate discs, pulsed in Update
        // like the others.
        private Material mercuryGateDiscMat;
        private Material venusGateDiscMat;
        private Material jupiterGateDiscMat;
        private Material saturnGateDiscMat;
        private Material uranusGateDiscMat;
        private Material neptuneGateDiscMat;
        private Material plutoGateDiscMat;
        private Material earthGateDiscMat; // build #383 Earth
        // 2026-12-15 (build #390 / v382 — Dune system): the
        // 24 Dune ground gates' discs (parallel lists, pulsed
        // in Update like the per-world fields above).
        private readonly System.Collections.Generic.List<Material> duneGateDiscMats =
            new System.Collections.Generic.List<Material>();
        private readonly System.Collections.Generic.List<WorldId> duneGateDiscWorlds =
            new System.Collections.Generic.List<WorldId>();

        // 2026-12-06 (build #195, Jesse — pulsing glow on every
        // jump gate, in the gate's own colour): one additive halo
        // quad per gate, 54 m across (1.5x the ring diameter),
        // billboarded to the camera and pulsed in Update. Alpha
        // 0.10 (dim) to 0.50 (bright) on a 2.4 s sine.
        public const float GateGlowSize = 54f;
        public const float GateGlowPulsePeriod = 2.4f;
        public const float GateGlowPulseSpeed = 2f * Mathf.PI / GateGlowPulsePeriod;
        public const float GateGlowBaseAlpha = 0.30f;
        public const float GateGlowPulseAmp = 0.20f;

        /// <summary>Every jump gate's glow, registered by
        /// BuildGate (ground gates in Awake, return /
        /// inter-world gates in SpaceEnvironment) and pulsed by
        /// Update — one list, one updater, so a lazily built
        /// world can never miss the effect. Cleared in Awake (a
        /// scene reload rebuilds every gate).</summary>
        private struct GlowEntry
        {
            public Transform transform;
            public Material material;
            public WorldId world;
            public float phase;
        }

        private static System.Collections.Generic.List<GlowEntry> s_glowEntries =
            new System.Collections.Generic.List<GlowEntry>();

        public static void Ensure()
        {
            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("JumpGateSystem");
            instance = go.AddComponent<JumpGateSystem>();
        }

        // 2026-12-02 (galaxy map, build 18 — Vossk copy): the Vossk
        // ground gate + light column, built lazily by
        // VosskWorld.EnsureBuilt (build 3 wires it behind the first
        // travel). The return gate, station and moon live in
        // SpaceEnvironment.EnsureVossk. Same yaw and geometry as
        // Terran — the Vossk gate faces the Vossk Dusthaven spawn
        // the same way the Terran gate faces Terran Dusthaven.
        // 2026-12-05 (build #145 — Void homeworld): the Void
        // ground gate + light column, built lazily by
        // VoidWorld.EnsureBuilt. 2026-12-05 (build #148 — Void homeworld):
        // the step wiring lands here; the method itself is the
        // hook it calls. Same yaw and
        // geometry as Terran/Vossk — the Void gate faces the
        // Void Dusthaven spawn the same way. GroundGatePositionFor
        // / ReturnGatePositionFor already route through
        // WorldOffsetFor, so the Void positions are the Terran
        // positions +40,000 m X with no new constants: ground
        // gate (40000, 300, 0), return gate (39221, 250, -5)
        // (build #189 moved it out x5 with the 5x Void station;
        // build #200 pulled it back inside the space box on the
        // same bearing; build #251 moved the whole space layer
        // rigidly by (-9550, +550), so the gate follows the
        // station — same 771 m east, 555 m south offset).
        private static bool s_voidBuilt;

        public static void EnsureVoid()
        {
            if (s_voidBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureVoid called before Ensure — building the Terran system first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            Vector3 voidGate = GroundGatePositionFor(WorldId.Void);
            BuildGate(voidGate, GroundGateYaw, "JumpGateGroundVoid", false, out instance.voidGateDiscMat, WorldId.Void);
            instance.BuildLightColumn(voidGate, voidGate.y, WorldId.Void);
            s_voidBuilt = true;
        }

        // 2026-12-06 (build #186 — Martian Prime): the Mars
        // ground gate + light column, built lazily by
        // MarsWorld.EnsureBuilt. Same yaw and geometry as
        // Terran/Vossk/Void — the Mars gate faces the Mars
        // Dusthaven spawn the same way. GroundGatePositionFor
        // routes through WorldOffsetFor, so the Mars position is
        // the Terran position +60,000 m X: ground gate (60000,
        // 300, 0), return gate (58700, 250, 370).
        // 2026-12-07 (build #251): the return gate moved by
        // Δ = (−9550, +550) with the rest of the space layer.
        private static bool s_marsBuilt;

        public static void EnsureMars()
        {
            if (s_marsBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureMars called before Ensure — building the Terran system first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            Vector3 marsGate = GroundGatePositionFor(WorldId.Mars);
            BuildGate(marsGate, GroundGateYaw, "JumpGateGroundMars", false, out instance.marsGateDiscMat, WorldId.Mars);
            instance.BuildLightColumn(marsGate, marsGate.y, WorldId.Mars);
            s_marsBuilt = true;
        }

        // 2026-12-08 (build #257 — Nivelian/Midorian/Pirate
        // homeworlds): the new worlds' ground gates + light
        // columns, built lazily by <World>World.EnsureBuilt
        // like Mars above. Same yaw and geometry — each gate
        // faces its world's Dusthaven spawn the same way.
        // GroundGatePositionFor routes through WorldOffsetFor:
        // Nivelian (80000, 300, 0), Midorian (100000, 300, 0),
        // Pirate (120000, 300, 0).
        private static bool s_nivelianBuilt;

        public static void EnsureNivelian()
        {
            if (s_nivelianBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureNivelian called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 nivelianGate = GroundGatePositionFor(WorldId.Nivelian);
            BuildGate(nivelianGate, GroundGateYaw, "JumpGateGroundNivelian", false, out instance.nivelianGateDiscMat, WorldId.Nivelian);
            instance.BuildLightColumn(nivelianGate, nivelianGate.y, WorldId.Nivelian);
            s_nivelianBuilt = true;
        }

        private static bool s_midorianBuilt;

        public static void EnsureMidorian()
        {
            if (s_midorianBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureMidorian called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 midorianGate = GroundGatePositionFor(WorldId.Midorian);
            BuildGate(midorianGate, GroundGateYaw, "JumpGateGroundMidorian", false, out instance.midorianGateDiscMat, WorldId.Midorian);
            instance.BuildLightColumn(midorianGate, midorianGate.y, WorldId.Midorian);
            s_midorianBuilt = true;
        }

        private static bool s_pirateBuilt;

        public static void EnsurePirate()
        {
            if (s_pirateBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsurePirate called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 pirateGate = GroundGatePositionFor(WorldId.Pirate);
            BuildGate(pirateGate, GroundGateYaw, "JumpGateGroundPirate", false, out instance.pirateGateDiscMat, WorldId.Pirate);
            instance.BuildLightColumn(pirateGate, pirateGate.y, WorldId.Pirate);
            s_pirateBuilt = true;
        }

        // 2026-12-08 (build #260 — seven new worlds): the new
        // worlds' ground gates + light columns, built lazily by
        // <World>World.EnsureBuilt like Pirate above. Same yaw
        // and geometry — each gate faces its world's Dusthaven
        // spawn the same way. GroundGatePositionFor routes
        // through WorldOffsetFor: Octopod (140000, 300, 0),
        // Grey (160000, 300, 0), Bobolian (180000, 300, 0),
        // Ceti (200000, 300, 0), Leonid (220000, 300, 0),
        // Occular (240000, 300, 0), Old Ones (260000, 300, 0).
        private static bool s_octopodBuilt;

        public static void EnsureOctopod()
        {
            if (s_octopodBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureOctopod called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 octopodGate = GroundGatePositionFor(WorldId.Octopod);
            BuildGate(octopodGate, GroundGateYaw, "JumpGateGroundOctopod", false, out instance.octopodGateDiscMat, WorldId.Octopod);
            instance.BuildLightColumn(octopodGate, octopodGate.y, WorldId.Octopod);
            s_octopodBuilt = true;
        }

        private static bool s_greyBuilt;

        public static void EnsureGrey()
        {
            if (s_greyBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureGrey called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 greyGate = GroundGatePositionFor(WorldId.Grey);
            BuildGate(greyGate, GroundGateYaw, "JumpGateGroundGrey", false, out instance.greyGateDiscMat, WorldId.Grey);
            instance.BuildLightColumn(greyGate, greyGate.y, WorldId.Grey);
            s_greyBuilt = true;
        }

        private static bool s_bobolianBuilt;

        public static void EnsureBobolian()
        {
            if (s_bobolianBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureBobolian called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 bobolianGate = GroundGatePositionFor(WorldId.Bobolian);
            BuildGate(bobolianGate, GroundGateYaw, "JumpGateGroundBobolian", false, out instance.bobolianGateDiscMat, WorldId.Bobolian);
            instance.BuildLightColumn(bobolianGate, bobolianGate.y, WorldId.Bobolian);
            s_bobolianBuilt = true;
        }

        private static bool s_cetiBuilt;

        public static void EnsureCeti()
        {
            if (s_cetiBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureCeti called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 cetiGate = GroundGatePositionFor(WorldId.Ceti);
            BuildGate(cetiGate, GroundGateYaw, "JumpGateGroundCeti", false, out instance.cetiGateDiscMat, WorldId.Ceti);
            instance.BuildLightColumn(cetiGate, cetiGate.y, WorldId.Ceti);
            s_cetiBuilt = true;
        }

        private static bool s_leonidBuilt;

        public static void EnsureLeonid()
        {
            if (s_leonidBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureLeonid called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 leonidGate = GroundGatePositionFor(WorldId.Leonid);
            BuildGate(leonidGate, GroundGateYaw, "JumpGateGroundLeonid", false, out instance.leonidGateDiscMat, WorldId.Leonid);
            instance.BuildLightColumn(leonidGate, leonidGate.y, WorldId.Leonid);
            s_leonidBuilt = true;
        }

        private static bool s_occularBuilt;

        public static void EnsureOccular()
        {
            if (s_occularBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureOccular called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 occularGate = GroundGatePositionFor(WorldId.Occular);
            BuildGate(occularGate, GroundGateYaw, "JumpGateGroundOccular", false, out instance.occularGateDiscMat, WorldId.Occular);
            instance.BuildLightColumn(occularGate, occularGate.y, WorldId.Occular);
            s_occularBuilt = true;
        }

        private static bool s_oldOnesBuilt;

        public static void EnsureOldOnes()
        {
            if (s_oldOnesBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureOldOnes called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 oldOnesGate = GroundGatePositionFor(WorldId.OldOnes);
            BuildGate(oldOnesGate, GroundGateYaw, "JumpGateGroundOldOnes", false, out instance.oldOnesGateDiscMat, WorldId.OldOnes);
            instance.BuildLightColumn(oldOnesGate, oldOnesGate.y, WorldId.OldOnes);
            s_oldOnesBuilt = true;
        }

        // 2026-12-08 (build #264 — Kaamo World): the Kaamo
        // ground gate + light column, built lazily by
        // KaamoWorld.EnsureBuilt like Old Ones above. Same yaw
        // and geometry — the gate faces the Kaamo Dusthaven
        // spawn the same way. GroundGatePositionFor routes
        // through WorldOffsetFor: Kaamo (280000, 300, 0).
        private static bool s_kaamoBuilt;

        public static void EnsureKaamo()
        {
            if (s_kaamoBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureKaamo called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 kaamoGate = GroundGatePositionFor(WorldId.Kaamo);
            BuildGate(kaamoGate, GroundGateYaw, "JumpGateGroundKaamo", false, out instance.kaamoGateDiscMat, WorldId.Kaamo);
            instance.BuildLightColumn(kaamoGate, kaamoGate.y, WorldId.Kaamo);
            s_kaamoBuilt = true;
        }

        // 2026-12-08 (build #266 — Water World): the Water
        // ground gate + light column, built lazily by
        // WaterWorld.EnsureBuilt like Kaamo above. Same yaw
        // and geometry — the gate faces the Water Dusthaven
        // spawn the same way. GroundGatePositionFor routes
        // through WorldOffsetFor: Water (300000, 300, 0).
        // WaterSurfaceGate — the Water ground gate FLOATS AT
        // THE SURFACE at local (0, 300, 0): there is no land
        // in Water World, so the gate GameObject must NOT snap
        // to a land height. BuildGate places the gate at the
        // position it is given (no terrain sample anywhere in
        // the build path), and the return gate likewise floats
        // at the surface at local (−1300, 250, 370) via
        // ReturnGatePositionFor — the same coordinates as every
        // other world's ground / return gate, so all gate /
        // DEST / autopilot code routes identically (the uniform
        // rule, design §3).
        private static bool s_waterBuilt;

        public static void EnsureWater()
        {
            if (s_waterBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureWater called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 waterGate = GroundGatePositionFor(WorldId.Water);
            BuildGate(waterGate, GroundGateYaw, "JumpGateGroundWater", false, out instance.waterGateDiscMat, WorldId.Water);
            instance.BuildLightColumn(waterGate, waterGate.y, WorldId.Water);
            s_waterBuilt = true;
        }

        // 2026-12-09 (build #307 — Vossk / Nivelian / Midorian
        // systems + Pirate copy in Shima): the four copies'
        // ground gates + light columns, built lazily by
        // <Copy>World.EnsureBuilt like Water above. Same yaw
        // and geometry — each gate faces its world's Dusthaven
        // spawn the same way. GroundGatePositionFor routes
        // through WorldOffsetFor: Vossk2 (320000, 300, 0),
        // Nivelian2 (340000, 300, 0), Midorian2 (360000, 300, 0),
        // Pirate2 (380000, 300, 0).
        private static bool s_vossk2Built;

        public static void EnsureVossk2()
        {
            if (s_vossk2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureVossk2 called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 vossk2Gate = GroundGatePositionFor(WorldId.Vossk2);
            BuildGate(vossk2Gate, GroundGateYaw, "JumpGateGroundVossk2", false, out instance.vossk2GateDiscMat, WorldId.Vossk2);
            instance.BuildLightColumn(vossk2Gate, vossk2Gate.y, WorldId.Vossk2);
            s_vossk2Built = true;
        }

        private static bool s_nivelian2Built;

        public static void EnsureNivelian2()
        {
            if (s_nivelian2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureNivelian2 called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 nivelian2Gate = GroundGatePositionFor(WorldId.Nivelian2);
            BuildGate(nivelian2Gate, GroundGateYaw, "JumpGateGroundNivelian2", false, out instance.nivelian2GateDiscMat, WorldId.Nivelian2);
            instance.BuildLightColumn(nivelian2Gate, nivelian2Gate.y, WorldId.Nivelian2);
            s_nivelian2Built = true;
        }

        private static bool s_midorian2Built;

        public static void EnsureMidorian2()
        {
            if (s_midorian2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureMidorian2 called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 midorian2Gate = GroundGatePositionFor(WorldId.Midorian2);
            BuildGate(midorian2Gate, GroundGateYaw, "JumpGateGroundMidorian2", false, out instance.midorian2GateDiscMat, WorldId.Midorian2);
            instance.BuildLightColumn(midorian2Gate, midorian2Gate.y, WorldId.Midorian2);
            s_midorian2Built = true;
        }

        private static bool s_pirate2Built;

        public static void EnsurePirate2()
        {
            if (s_pirate2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsurePirate2 called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 pirate2Gate = GroundGatePositionFor(WorldId.Pirate2);
            BuildGate(pirate2Gate, GroundGateYaw, "JumpGateGroundPirate2", false, out instance.pirate2GateDiscMat, WorldId.Pirate2);
            instance.BuildLightColumn(pirate2Gate, pirate2Gate.y, WorldId.Pirate2);
            s_pirate2Built = true;
        }
        // 2026-12-12 (build #377 — Sol planet worlds): the
        // seven planets' ground gates + light columns, built
        // lazily by <Planet>World.EnsureBuilt like Pirate2
        // above. GroundGatePositionFor routes through
        // WorldOffsetFor: Mercury (400000, 300, 0), Venus
        // (420000, 300, 0), Jupiter (440000, 300, 0), Saturn
        // (460000, 300, 0), Uranus (480000, 300, 0), Neptune
        // (500000, 300, 0), Pluto (520000, 300, 0).

        private static bool s_mercuryBuilt;

        public static void EnsureMercury()
        {
            if (s_mercuryBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureMercury called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 mercuryGate = GroundGatePositionFor(WorldId.Mercury);
            BuildGate(mercuryGate, GroundGateYaw, "JumpGateGroundMercury", false, out instance.mercuryGateDiscMat, WorldId.Mercury);
            instance.BuildLightColumn(mercuryGate, mercuryGate.y, WorldId.Mercury);
            s_mercuryBuilt = true;
        }

        private static bool s_venusBuilt;

        public static void EnsureVenus()
        {
            if (s_venusBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureVenus called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 venusGate = GroundGatePositionFor(WorldId.Venus);
            BuildGate(venusGate, GroundGateYaw, "JumpGateGroundVenus", false, out instance.venusGateDiscMat, WorldId.Venus);
            instance.BuildLightColumn(venusGate, venusGate.y, WorldId.Venus);
            s_venusBuilt = true;
        }

        private static bool s_jupiterBuilt;

        public static void EnsureJupiter()
        {
            if (s_jupiterBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureJupiter called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 jupiterGate = GroundGatePositionFor(WorldId.Jupiter);
            BuildGate(jupiterGate, GroundGateYaw, "JumpGateGroundJupiter", false, out instance.jupiterGateDiscMat, WorldId.Jupiter);
            instance.BuildLightColumn(jupiterGate, jupiterGate.y, WorldId.Jupiter);
            s_jupiterBuilt = true;
        }

        private static bool s_saturnBuilt;

        public static void EnsureSaturn()
        {
            if (s_saturnBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureSaturn called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 saturnGate = GroundGatePositionFor(WorldId.Saturn);
            BuildGate(saturnGate, GroundGateYaw, "JumpGateGroundSaturn", false, out instance.saturnGateDiscMat, WorldId.Saturn);
            instance.BuildLightColumn(saturnGate, saturnGate.y, WorldId.Saturn);
            s_saturnBuilt = true;
        }

        private static bool s_uranusBuilt;

        public static void EnsureUranus()
        {
            if (s_uranusBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureUranus called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 uranusGate = GroundGatePositionFor(WorldId.Uranus);
            BuildGate(uranusGate, GroundGateYaw, "JumpGateGroundUranus", false, out instance.uranusGateDiscMat, WorldId.Uranus);
            instance.BuildLightColumn(uranusGate, uranusGate.y, WorldId.Uranus);
            s_uranusBuilt = true;
        }

        private static bool s_neptuneBuilt;

        public static void EnsureNeptune()
        {
            if (s_neptuneBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureNeptune called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 neptuneGate = GroundGatePositionFor(WorldId.Neptune);
            BuildGate(neptuneGate, GroundGateYaw, "JumpGateGroundNeptune", false, out instance.neptuneGateDiscMat, WorldId.Neptune);
            instance.BuildLightColumn(neptuneGate, neptuneGate.y, WorldId.Neptune);
            s_neptuneBuilt = true;
        }

        private static bool s_plutoBuilt;

        public static void EnsurePluto()
        {
            if (s_plutoBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsurePluto called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 plutoGate = GroundGatePositionFor(WorldId.Pluto);
            BuildGate(plutoGate, GroundGateYaw, "JumpGateGroundPluto", false, out instance.plutoGateDiscMat, WorldId.Pluto);
            instance.BuildLightColumn(plutoGate, plutoGate.y, WorldId.Pluto);
            s_plutoBuilt = true;
        }

        // 2026-12-13 (build #383 — Earth separate world):
        // the Earth ground gate + light column at
        // (540000, 300, 0), built lazily by
        // EarthWorld.EnsureBuilt. Disc/emblem textures take
        // the Terran default (see GetGateDiscTexture).
        private static bool s_earthBuilt;

        public static void EnsureEarth()
        {
            if (s_earthBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureEarth called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 earthGate = GroundGatePositionFor(WorldId.Earth);
            BuildGate(earthGate, GroundGateYaw, "JumpGateGroundEarth", false, out instance.earthGateDiscMat, WorldId.Earth);
            instance.BuildLightColumn(earthGate, earthGate.y, WorldId.Earth);
            s_earthBuilt = true;
        }

        // 2026-12-15 (build #390 / v382 — Dune system): one
        // generic ground gate + light column for all 24 Dune
        // worlds, built lazily by DuneWorlds.EnsureBuilt.
        // Same shape as EnsureEarth; the built set is added to
        // AFTER the build, so a throw stays retryable.
        private static readonly System.Collections.Generic.HashSet<WorldId> s_duneBuilt =
            new System.Collections.Generic.HashSet<WorldId>();

        public static void EnsureDune(WorldId world)
        {
            if (!WorldData.IsGenericPlanetWorld(world) || s_duneBuilt.Contains(world))
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureDune called before Ensure — building the Terran system first.");
                Ensure();
            }
            Vector3 duneGate = GroundGatePositionFor(world);
            Material discMat;
            BuildGate(duneGate, GroundGateYaw, "JumpGateGround" + world, false, out discMat, world);
            instance.BuildLightColumn(duneGate, duneGate.y, world);
            if (discMat != null)
            {
                instance.duneGateDiscMats.Add(discMat);
                instance.duneGateDiscWorlds.Add(world);
            }
            s_duneBuilt.Add(world);
        }

        private static bool s_vosskBuilt;

        public static void EnsureVossk()
        {
            if (s_vosskBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureVossk called before Ensure — building the Terran system first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            Vector3 vosskGate = GroundGatePositionFor(WorldId.Vossk);
            BuildGate(vosskGate, GroundGateYaw, "JumpGateGroundVossk", false, out instance.vosskGateDiscMat, WorldId.Vossk);
            instance.BuildLightColumn(vosskGate, vosskGate.y, WorldId.Vossk);
            s_vosskBuilt = true;
        }

        private void Awake()
        {
            instance = this;

            // 2026-12-06 (build #195): a scene reload rebuilds
            // every gate — drop any glow registrations from the
            // old scene (their GameObjects are gone with it).
            s_glowEntries.Clear();
            // Ground gate: vertical ring at 300 m + cyan column to
            // the ground so it can be found from anywhere.
            BuildGate(GroundGatePosition, GroundGateYaw, "JumpGateGround", false, out groundGateDiscMat);
            BuildLightColumn(GroundGatePosition, GroundGatePosition.y);

            // Space environment (station, planet, stars, traffic,
            // return gate, dock zone) builds itself.
            SpaceEnvironment.Ensure();

            // 2026-11-30 (Jesse): the moon — MoonStation (dockable
            // garage on the landing plain), MoonLander (the parked
            // lander, static scenery) and MoonNpcSpawner (the
            // rover/hauler NPCs on the plain) build themselves the
            // same way; the moon body itself is built by
            // SpaceEnvironment. The old ambient MoonTraffic
            // population is gone — the rovers are NPCs now.
            MoonStation.Ensure();
            MoonLander.Ensure();
            MoonNpcSpawner.Ensure();

            if (GameManager.Instance != null)
            {
                GameManager.OnApplySaveData += OnApplySaveData;
                // 2026-12-07 (build #251): record whether the save
                // is made in space (SaveData.isInSpace) — the
                // position heuristic alone can no longer tell a
                // space save from a ground save, because the new
                // space boxes sit inside the ground x-ranges.
                GameManager.OnBuildSaveData += OnBuildSaveData;
            }
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
            GameManager.OnApplySaveData -= OnApplySaveData;
            GameManager.OnBuildSaveData -= OnBuildSaveData;
        }

        private void Update()
        {
            // Pulse the ground gates' discs (own material instances
            // — not the shared WorldMaterials cache, so the pulse
            // touches nothing else; the return gates' discs are
            // pulsed by SpaceEnvironment).
            // 2026-12-05 (build #152): one helper for all three —
            // textured discs pulse near-opaque, plain discs keep
            // the old faint pulse (identical formula).
            PulseGateDisc(groundGateDiscMat, WorldId.Terran, Time.time, 0f);
            PulseGateDisc(vosskGateDiscMat, WorldId.Vossk, Time.time, 0f);
            // 2026-12-05 (build #145 — Void homeworld): the Void
            // ground gate's disc, same pulse.
            PulseGateDisc(voidGateDiscMat, WorldId.Void, Time.time, 0f);
            // 2026-12-06 (build #186 — Martian Prime): the Mars
            // ground gate's disc, same pulse.
            PulseGateDisc(marsGateDiscMat, WorldId.Mars, Time.time, 0f);
            // 2026-12-08 (build #257 — Nivelian/Midorian/Pirate
            // homeworlds): the new worlds' ground gate discs,
            // same pulse.
            PulseGateDisc(nivelianGateDiscMat, WorldId.Nivelian, Time.time, 0f);
            PulseGateDisc(midorianGateDiscMat, WorldId.Midorian, Time.time, 0f);
            PulseGateDisc(pirateGateDiscMat, WorldId.Pirate, Time.time, 0f);
            // 2026-12-08 (build #260 — seven new worlds): the
            // new worlds' ground gate discs, same pulse.
            PulseGateDisc(octopodGateDiscMat, WorldId.Octopod, Time.time, 0f);
            PulseGateDisc(greyGateDiscMat, WorldId.Grey, Time.time, 0f);
            PulseGateDisc(bobolianGateDiscMat, WorldId.Bobolian, Time.time, 0f);
            PulseGateDisc(cetiGateDiscMat, WorldId.Ceti, Time.time, 0f);
            PulseGateDisc(leonidGateDiscMat, WorldId.Leonid, Time.time, 0f);
            PulseGateDisc(occularGateDiscMat, WorldId.Occular, Time.time, 0f);
            PulseGateDisc(oldOnesGateDiscMat, WorldId.OldOnes, Time.time, 0f);
            // 2026-12-08 (build #264 — Kaamo World): the Kaamo
            // ground gate's disc, same pulse.
            PulseGateDisc(kaamoGateDiscMat, WorldId.Kaamo, Time.time, 0f);
            // 2026-12-08 (build #266 — Water World): the Water
            // ground gate's disc, same pulse.
            PulseGateDisc(waterGateDiscMat, WorldId.Water, Time.time, 0f);
            // 2026-12-09 (build #307): the four copies'
            // ground gate discs, same pulse.
            PulseGateDisc(vossk2GateDiscMat, WorldId.Vossk2, Time.time, 0f);
            PulseGateDisc(nivelian2GateDiscMat, WorldId.Nivelian2, Time.time, 0f);
            PulseGateDisc(midorian2GateDiscMat, WorldId.Midorian2, Time.time, 0f);
            PulseGateDisc(pirate2GateDiscMat, WorldId.Pirate2, Time.time, 0f);
            // 2026-12-12 (build #377 — Sol planet worlds): the
            // seven planets' ground gate discs, same pulse.
            PulseGateDisc(mercuryGateDiscMat, WorldId.Mercury, Time.time, 0f);
            PulseGateDisc(venusGateDiscMat, WorldId.Venus, Time.time, 0f);
            PulseGateDisc(jupiterGateDiscMat, WorldId.Jupiter, Time.time, 0f);
            PulseGateDisc(saturnGateDiscMat, WorldId.Saturn, Time.time, 0f);
            PulseGateDisc(uranusGateDiscMat, WorldId.Uranus, Time.time, 0f);
            PulseGateDisc(neptuneGateDiscMat, WorldId.Neptune, Time.time, 0f);
            PulseGateDisc(plutoGateDiscMat, WorldId.Pluto, Time.time, 0f);
            PulseGateDisc(earthGateDiscMat, WorldId.Earth, Time.time, 0f); // build #383
            // 2026-12-15 (build #390 / v382 — Dune system):
            // the Dune ground gates' discs, same pulse.
            for (int i = 0; i < duneGateDiscMats.Count; i++)
            {
                PulseGateDisc(duneGateDiscMats[i], duneGateDiscWorlds[i], Time.time, 0f);
            }

            // 2026-12-06 (build #195): pulse every jump gate's
            // glow — ground gates here, return / inter-world
            // gates registered by BuildGate the same way.
            PulseGateGlows(Time.time);

            // Build #403 / v395: arrival grace clear check.
            UpdateGateArrivalGrace();

            // 2026-12-25 (Jesse: none of the space gates are
            // working from the planet): the planet Space Gate
            // must fire on proximity alone, not only on the
            // ring trigger's centre-edge. If that trigger is
            // deactivated, built for a stale world, or its edge
            // was consumed by a refused jump, flying through
            // the ring did nothing at all. Poll the known gate
            // position every frame: planetside, flying, within
            // 18 m of the ring centre (the trigger sphere is
            // 14 m) requests the jump directly. Cooldown and
            // jump-in-progress still guard it in RequestJump,
            // and the space arrival point is 233 m from the
            // return ring, so this cannot bounce. Boss / abyss
            // areas have no planet gate and are excluded.
            if (!IsInSpace
                && GameManager.Instance != null
                && GameManager.Instance.PlayerVehicle != null
                && GameManager.Instance.PlayerVehicle.IsFlying
                && !(GameManager.CurrentWorld == WorldId.VoidBoss
                    || GameManager.CurrentWorld == WorldId.BlackHole))
            {
                Vector3 gatePos = GroundGatePositionFor(
                    GameManager.CurrentWorld);
                Vector3 playerPos = GameManager.Instance
                    .PlayerVehicle.transform.position;
                if ((playerPos - gatePos).sqrMagnitude <= 18f * 18f)
                {
                    RequestJump(false, GameManager.CurrentWorld);
                }
            }
            if (Time.frameCount - m_worldReconcileFrame >= 60)
            {
                m_worldReconcileFrame = Time.frameCount;
                ReconcileJumpState();
            }

            // Safety net: a fresh New Game spawns grounded at
            // PlayerSpawn while the static flag could still be set
            // (statics survive a scene reload within the same run).
            // If the player is grounded inside either world's ground
            // rect, drop back to ground mode. (2026-12-02, build 18:
            // the old Terran-only |x| < 980 test never fired at
            // x ≈ 20000, so a Vossk player landing below the pad
            // would have stayed flagged in-space.)
            if (!IsInSpace)
            {
                // 2026-12-13 (build #382, Jesse: "Asteroids still
                // showing up in sky" on v373 + dark flickering shards
                // over Kaamo at ALT ~370): the ground-side mirror of
                // the space safety net below, which never existed.
                // GroundVisibility was funnel-only: any path that
                // built a world's space layer after the last funnel
                // call (lazy Ensure* world builds, save loads, planet
                // approach arrivals) or left a belt root uncollected
                // left the moon/belt/station/traffic visible over the
                // land forever — the belt ring sits at y 100-400
                // above every world's terrain, exactly sky-flight
                // altitude. Re-apply once a second while NOT in
                // space, every world: Reapply re-collects (picking
                // up roots built since) and SetSpaceMode is
                // idempotent, so steady state is one re-collect a
                // second and no SetActive calls. NO asteroids in ANY
                // planet's sky, regardless of how the player got
                // there. Mining is untouched: in space this never
                // runs, and the funnel restores the belt on entry.
                if (Time.frameCount - m_groundVisibilityCheckFrame >= 60)
                {
                    m_groundVisibilityCheckFrame = Time.frameCount;
                    GroundVisibility.Reapply();
                    // 2026-12-13 (build #383, flicker round 4 —
                    // Jesse v374 Kaamo video: a mauve cloud
                    // ellipsoid still swept the sky at ALT ~203,
                    // long after the round-3 hard toggle should
                    // have removed every cloud surface above
                    // y 100, and the CityStars cubes burned white
                    // in a dusk sky). The cloud/star fade lives in
                    // DayNightCycle.Apply, and the cycle's enabled
                    // flag was funnel-only: ApplySpaceRendering
                    // disables it, RestoreGroundRendering is the
                    // ONLY re-enable, and the round-3 ground-save
                    // fix only restores when IsInSpace was still
                    // true. Any arrival that left the cycle
                    // disabled with IsInSpace already false (a
                    // ground save loaded after a space session, a
                    // same-side teleport, a planet-approach
                    // landing) froze the sky, fog, cloud alpha and
                    // star alpha at their last space-side values
                    // forever — clouds back on at flight altitude,
                    // sliced by the near plane into dark shards.
                    // Reconcile once a second on the ground, the
                    // same net shape as GroundVisibility above:
                    // on the ground the cycle runs, in space it
                    // does not, regardless of how the player got
                    // there. Every world.
                    ReconcileDayNightCycle();
                }
                return;
            }
            // 2026-12-08 (build #283 — Jesse: "The land should be
            // hidden from space"): space-side safety net, the mirror
            // of the grounded check below. The funnel
            // (TeleportToSpace / TeleportPlayer /
            // RestoreSpaceAfterLoad → ApplySpaceRendering →
            // SpaceVisibility.SetSpaceMode(true)) hides the land
            // roots on entry, but Jesse's 2026-12-08 space
            // screenshot shows the Terran terrain slab still visible
            // from space — a bypassed entry, a stale cache, or a
            // terrain rebuilt after entry leaves it showing, and no
            // later call re-hides it. Re-apply once a second while
            // in space so the slab cannot stay visible: Reapply
            // re-collects (picking up roots built since entry) and
            // applies JumpGateSystem.IsInSpace, and SetSpaceMode is
            // idempotent — it only touches a root whose active state
            // disagrees — so the steady-state cost is one re-collect
            // a second and no SetActive calls. It runs before the
            // grounded check below, so a genuinely grounded player
            // still drops to ground mode in the same frame (the
            // ground check wins). The planet sphere, moon, asteroids,
            // station, gates and traffic are NOT in SpaceVisibility's
            // list and are untouched by this.
            if (Time.frameCount - m_spaceVisibilityCheckFrame >= 60)
            {
                m_spaceVisibilityCheckFrame = Time.frameCount;
                SpaceVisibility.Reapply();
                // Mirror of the ground net above (build #383
                // flicker round 4): in space the cycle stays
                // frozen even if a bypassed entry never called
                // ApplySpaceRendering.
                ReconcileDayNightCycle();
            }
            VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null || vc.IsFlying)
            {
                return;
            }
            Vector3 p = vc.transform.position;
            float centreX = WorldData.WorldOffsetFor(WorldData.WorldForX(p.x));
            if (p.y < 50f
                && Mathf.Abs(p.x - centreX) < WorldData.WorldHalfSize
                && Mathf.Abs(p.z) < WorldData.WorldHalfSize)
            {
                IsInSpace = false;
                RestoreGroundRendering();
            }
        }

        // Build #383 (flicker round 4): DayNightCycle.enabled is
        // reconciled with IsInSpace once a second by the two
        // visibility nets in Update — never left to the
        // ApplySpaceRendering / RestoreGroundRendering funnel
        // alone. Cached lookup; only touches the flag on
        // disagreement, so steady state is free. A missing cycle
        // (not started yet) is left alone — TownBuilder starts it
        // and the next net pass reconciles it.
        private DayNightCycle m_dayNightCycle;

        private void ReconcileDayNightCycle()
        {
            if (m_dayNightCycle == null)
            {
                m_dayNightCycle =
                    UnityEngine.Object.FindFirstObjectByType<DayNightCycle>();
            }
            if (m_dayNightCycle == null)
            {
                return;
            }
            bool wantEnabled = !IsInSpace;
            if (m_dayNightCycle.enabled != wantEnabled)
            {
                m_dayNightCycle.enabled = wantEnabled;
            }
        }

        // Build #403 / v395: arm the arrival grace (see the
        // field note). Called by every space-arrival funnel.
        private void ArmGateArrivalGrace()
        {
            gateArrivalGrace = true;
            gateArrivalGraceTriggers =
                UnityEngine.Object.FindObjectsByType<JumpGateTrigger>(
                    FindObjectsSortMode.None);
        }

        /// <summary>Build #406: a deliberate DEST/Khador gate
        /// selection is not an arrival bounce — clear the grace
        /// so the autopilot flying INTO the chosen ring fires
        /// it. Before this, selecting Return/System Jumpgate
        /// while inside the 60 m grace radius flew to the ring
        /// centre and sat there: grace only clears 60 m from
        /// every ring, and the destination ring itself kept it
        /// armed forever.</summary>
        public static void ClearGateArrivalGraceForDeliberateEntry()
        {
            if (instance != null)
            {
                instance.gateArrivalGrace = false;
                instance.jumpCooldownUntil = 0f;
            }
        }

        // Build #406: watchdog + world/position reconcile,
        // once a second from Update. A jump flag older than
        // 30 s is wedged (coroutine died) — clear it so gates
        // work again without a restart. And if the ship sits
        // inside one world's zone while CurrentWorld names a
        // world 10 km+ away (the video's TARGET — Earth Gate
        // 479,801 m: Earth current, ship at Mars offset),
        // position is truth: adopt the ship's world so DEST,
        // gates, backdrop and labels all agree again.
        private void ReconcileJumpState()
        {
            if ((jumpInProgress || jumpRoutineActive)
                && Time.time - jumpStartedAt > 30f)
            {
                // 2026-12-25 (Jesse: none of the space gates
                // working): clear BOTH flags — RequestJump
                // checks jumpRoutineActive too, so a wedged
                // routine flag alone kept every gate dead
                // forever even after this watchdog fired.
                jumpInProgress = false;
                jumpRoutineActive = false;
            }
            if (jumpInProgress || GalaxyTravel.InTransit)
            {
                return;
            }
            VehicleController vc = GameManager.Instance != null
                ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null)
            {
                return;
            }
            Vector3 p = vc.transform.position;
            WorldId shipWorld = WorldData.WorldForX(p.x);
            if (shipWorld == GameManager.CurrentWorld)
            {
                return;
            }
            float shipStationDist = Vector3.Distance(p,
                StationPositionFor(shipWorld));
            float currentStationDist = Vector3.Distance(p,
                StationPositionFor(GameManager.CurrentWorld));
            bool inShipZone = IsInSpace
                ? shipStationDist < 6000f
                : Mathf.Abs(p.x - WorldData.WorldOffsetFor(shipWorld))
                    < WorldData.WorldHalfSize + 2000f;
            if (inShipZone && currentStationDist > 10000f)
            {
                GameManager.CurrentWorld = shipWorld;
                gateArrivalGrace = false;
            }
        }

        // Build #403 / v395: clear the grace once the ship is
        // clear of every space ring in the current world. Runs
        // from Update while armed; a standard arrival is
        // already >60 m from every ring (space arrival 233 m,
        // inter-world arrival 90 m / >=78 m to any other ring),
        // so it clears on the first frame there and only holds
        // for arrivals placed inside the cluster (Kahdor gate
        // rows at 40 m). A deliberate gate entry then needs an
        // exit past 60 m and a re-entry — no chain jumps.
        private void UpdateGateArrivalGrace()
        {
            if (!gateArrivalGrace)
            {
                return;
            }
            if (!IsInSpace)
            {
                gateArrivalGrace = false;
                return;
            }
            VehicleController vc = GameManager.Instance != null
                ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null)
            {
                return;
            }
            if (gateArrivalGraceTriggers == null)
            {
                gateArrivalGraceTriggers =
                    UnityEngine.Object.FindObjectsByType<JumpGateTrigger>(
                        FindObjectsSortMode.None);
            }
            float clearSq = GateArrivalGraceClearRadius
                * GateArrivalGraceClearRadius;
            for (int i = 0; i < gateArrivalGraceTriggers.Length; i++)
            {
                JumpGateTrigger t = gateArrivalGraceTriggers[i];
                if (t == null || t.World != GameManager.CurrentWorld
                    || !(t.IsReturnGate || t.IsInterWorldGate))
                {
                    continue;
                }
                if ((vc.transform.position - t.transform.position)
                        .sqrMagnitude <= clearSq)
                {
                    return; // still inside the cluster
                }
            }
            gateArrivalGrace = false;
        }

        /// <summary>Called by JumpGateTrigger when the player flies into a ring.</summary>
        public void RequestJump(bool toGround, WorldId world)
        {
            // Build #381 / v373 piece B: a planet approach flight
            // never fires a ring it crosses — Jesse's correction
            // is that this travel does not use the jumpgate.
            // No cooldown is armed, so the ring works normally
            // the moment the approach ends.
            // 2026-12-25 (Jesse: none of the space gates are
            // working from the planet): both refusals below are
            // SPACE-side guards — the planet approach flight
            // runs in space, and the arrival grace is the
            // anti-bounce for the space ring cluster. Neither
            // may ever block the planet Space Gate: a grace or
            // approach flag left armed planetside silently
            // killed every planet gate. Scoped to IsInSpace.
            if (IsInSpace && SpaceEnvironment.PlanetApproachActive)
            {
                return;
            }
            // Build #403 / v395: no space gate fires during the
            // arrival grace (until clear of every ring).
            if (IsInSpace && gateArrivalGrace)
            {
                return;
            }
            if (jumpInProgress || jumpRoutineActive
                || Time.time < jumpCooldownUntil)
            {
                return;
            }
            if (GameManager.Instance == null || GameManager.Instance.PlayerVehicle == null)
            {
                return;
            }
            // Gates are in the air — only a flying player can jump.
            if (!GameManager.Instance.PlayerVehicle.IsFlying)
            {
                return;
            }
            jumpCooldownUntil = Time.time + 5f;
            StartCoroutine(JumpRoutine(toGround, world));
        }

        private IEnumerator JumpRoutine(bool toGround, WorldId world)
        {
            jumpInProgress = true;
            jumpRoutineActive = true;
            jumpStartedAt = Time.time;
            try
            {
                if (toGround)
                {
                    yield return StartCoroutine(LoadingScreen.Run(() => TeleportToGround(world), "Jumping home…"));
                }
                else
                {
                    yield return StartCoroutine(LoadingScreen.Run(() => TeleportToSpace(world), "Jumping to orbit…"));
                }
            }
            finally
            {
                // Build #406: a loading-screen exception must
                // never wedge jumpInProgress true — that one
                // stuck flag silently killed the return gate,
                // the system gate AND sky-ceiling YES together.
                jumpInProgress = false;
                jumpRoutineActive = false;
            }
        }

        private void TeleportToSpace(WorldId world)
        {
            VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null)
            {
                return;
            }
            CaptureGroundRendering();
            IsInSpace = true;
            vc.transform.position = SpaceArrivalPositionFor(world);
            vc.transform.rotation = Quaternion.Euler(0f, SpaceArrivalYaw, 0f);
            // Build #403 / v395: level at cruise + arrival
            // grace, so entry speed/pitch cannot carry the ship
            // into a ring (233 m to the nearest ring here).
            vc.SettleForPlanetArrival();
            ArmGateArrivalGrace();
            vc.SyncHeading();
            // 2026-12-03 (build #60 — Jesse: water effects in
            // space): a diving vehicle teleported here would keep
            // FollowDive clamping y to the trench floor. Exit the
            // dive in the same frame as the teleport (see
            // VehicleController.ExitDiveToFly) — no-op unless diving.
            vc.ExitDiveToFly();
            ApplySpaceRendering();
            if (HUD.Instance != null)
            {
                HUD.Instance.ShowMessage("Welcome to orbit — dock at the station", 4f);
            }
        }

        private void TeleportToGround(WorldId world)
        {
            VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null)
            {
                return;
            }
            IsInSpace = false;
            // Build #385 (Jesse: gate from space STILL shows
            // up on the ground): arrival Y was already top
            // of sky, but a surviving autopilot gate leg
            // then flew the ship down to its ground target,
            // reading as a ground arrival. The jump IS the
            // arrival — drop the autopilot (same rule as
            // TeleportInterWorld), settle level at cruise,
            // and re-assert the sky-top position last so
            // nothing downstream can override Y.
            vc.DisengageAutopilot();
            vc.transform.position = GroundReturnPositionFor(world);
            vc.transform.rotation = Quaternion.Euler(0f, GroundReturnYaw, 0f);
            vc.SyncHeading();
            // 2026-12-14 (build #384 / v376 — Jesse: gate arrival
            // still landing from the ground instead of the sky):
            // v375 set the arrival Y to terrain + FlyMaxAltitude,
            // but the ship kept its space flyPitch/speed, so a
            // descending entry dove straight back to the ground
            // and read as a ground arrival. Settle level at
            // cruise (same settle as planet-lock arrival) so the
            // ship holds the top of the sky until Jesse flies it
            // down himself. Autopilot gate legs keep theirs —
            // Settle does not disengage.
            vc.SettleForPlanetArrival();
            vc.transform.position = GroundReturnPositionFor(world);
            // 2026-12-03 (build #60 — Jesse: water effects in
            // space): same dive exit as TeleportToSpace — a dive
            // state must never survive a teleport (no-op unless
            // diving; the gate itself needs flying to fire).
            vc.ExitDiveToFly();
            RestoreGroundRendering();
            if (HUD.Instance != null)
            {
                HUD.Instance.ShowMessage("Back on the planet — land and drive", 4f);
            }
        }

        /// <summary>Called by JumpGateTrigger when the player flies
        /// through an inter-world gate ring. The destination is the
        /// RING's far end — the pair redesign (2026-12-05, build
        /// #145 — Void homeworld; plan §5a): the Terran west ring
        /// goes to Vossk, the Vossk west ring to Terran, the Vossk
        /// east ring to Void, the Void west ring to Vossk.
        /// 2026-12-06 (build #172 — Terran<->Void pair): the
        /// Terran east ring goes to Void, the Void east ring to
        /// Terran. The player's
        /// current world alone can no longer decide — Vossk has
        /// two rings. Same guards as RequestJump (jump in progress,
        /// 5 s cooldown, flying) plus IsInSpace — the rings only
        /// exist in space.
        /// 2026-12-05 (build #145 — Void homeworld): the
        /// destination used to be derived from CurrentWorld
        /// (Vossk → Terran, else Vossk) — with two Vossk rings
        /// that derivation is ambiguous, so the trigger now
        /// passes its ring's destination. Edge case, changed
        /// behaviour: a player who flew manually through the
        /// corridor to the "wrong" ring used to arrive 40 m from
        /// where they entered (a near no-op); now they arrive at
        /// that ring's far end, which is what the ring means.
        /// The destination world builds lazily first (the Terran
        /// ring exists from startup, so the player can reach it
        /// before ever travelling — same shape as the map trip's
        /// BuildVosskThenTravel).</summary>
        public void RequestInterWorldJump(WorldId destination)
        {
            if (SpaceEnvironment.PlanetApproachActive)
            {
                return;
            }
            // Build #403 / v395: arrival grace (see RequestJump).
            if (gateArrivalGrace)
            {
                return;
            }
            if (jumpInProgress || jumpRoutineActive
                || Time.time < jumpCooldownUntil)
            {
                return;
            }
            planetTravelArrival = false;
            if (GameManager.Instance == null || GameManager.Instance.PlayerVehicle == null)
            {
                return;
            }
            if (!GameManager.Instance.PlayerVehicle.IsFlying || !IsInSpace)
            {
                return;
            }
            // Build #403: the ONE system jumpgate — prompt for
            // previous/next system instead of a fixed pair jump.
            if (destination == GameManager.CurrentWorld
                && IsSystemGateWorld(destination))
            {
                ShowSystemGatePrompt();
                return;
            }
            jumpCooldownUntil = Time.time + 5f;
            StartCoroutine(InterWorldJumpRoutine(destination));
        }

        /// <summary>
        /// Build #381 / v373 piece B (Jesse 2026-12-13): the
        /// planet approach flight's arrival — load the
        /// destination planet's space WITHOUT the jumpgate.
        /// SpaceEnvironment flies the ship straight at the
        /// locked neighbor disc first; this is only the load at
        /// the end of that flight. It reuses
        /// InterWorldJumpRoutine whole (lazy destination build
        /// behind the loading screen, build/teleport failure
        /// refusal with the cause named, world rollback) with
        /// planetTravelArrival set, so TeleportInterWorld lands
        /// the ship free-flying at the destination's
        /// space-arrival point (280 m from its station, facing
        /// it, clear of the dock zone and every ring) instead
        /// of 40 m short of a ring. The ring cooldown does not
        /// gate this entry — it is an anti-bounce guard for
        /// ring arrivals, and the approach flight has already
        /// taken seconds; the arrival re-arms it as usual.
        /// False (nothing started) when a jump is already
        /// running or there is no flying player in space.
        /// </summary>
        public static bool RequestPlanetTravel(WorldId destination)
        {
            Ensure();
            if (instance == null || instance.jumpInProgress
                || instance.jumpRoutineActive)
            {
                return false;
            }
            if (GameManager.Instance == null || GameManager.Instance.PlayerVehicle == null)
            {
                return false;
            }
            if (!GameManager.Instance.PlayerVehicle.IsFlying || !IsInSpace)
            {
                return false;
            }
            if (destination == GameManager.CurrentWorld)
            {
                return false;
            }
            instance.planetTravelArrival = true;
            instance.jumpCooldownUntil = Time.time + 5f;
            instance.StartCoroutine(instance.InterWorldJumpRoutine(destination));
            return true;
        }

        /// <summary>
        /// Build #391 / v383 (Jesse): fly straight down to the
        /// planet beneath — SpaceEnvironment's descent approach
        /// ends by loading this world's sky (TeleportToGround:
        /// top of sky, level cruise), never through the return
        /// gate ring. Same guards/cooldown shape as
        /// RequestPlanetTravel; false when a jump is running or
        /// there is no flying player in this world's space.
        /// </summary>
        public static bool RequestHomeDescent(WorldId world)
        {
            Ensure();
            if (instance == null || instance.jumpInProgress
                || instance.jumpRoutineActive)
            {
                return false;
            }
            if (GameManager.Instance == null || GameManager.Instance.PlayerVehicle == null)
            {
                return false;
            }
            if (!GameManager.Instance.PlayerVehicle.IsFlying || !IsInSpace)
            {
                return false;
            }
            if (world != GameManager.CurrentWorld)
            {
                return false;
            }
            instance.jumpCooldownUntil = Time.time + 5f;
            instance.StartCoroutine(instance.JumpRoutine(true, world));
            return true;
        }

        /// <summary>
        /// 2026-12-04 (build 89): a Kahdor gate-row arrival lands
        /// 40 m short of the destination ring facing it — without
        /// this re-arm the ship flies into the r14 trigger with an
        /// expired cooldown and jumps straight back to the origin
        /// world (the v88 bounce after a Kahdor gate jump: the
        /// gate's own arrival re-arms 10 s, but Kahdor's gate-row
        /// arrival never did). Same 10 s as the gate's own arrival
        /// re-arm (covers approaches down to 2.6 m/s).
        /// </summary>
        /// <summary>
        /// Build #392 (Jesse): sky-ceiling YES — fly to space
        /// from the top of the sky (1,000 m) without the ground
        /// gate ring. Same route the ring takes: JumpRoutine
        /// -> TeleportToSpace (loading screen, station arrival
        /// facing the dock, space rendering). False when a jump
        /// is running / on cooldown, the player is not flying
        /// in this world's sky, or a modal state (garage,
        /// dialogue, pause, photo, main menu) owns the screen —
        /// the prompt stays up and Jesse can retry or tap NO.
        /// </summary>
        public static bool RequestSkyAscent(WorldId world)
        {
            Ensure();
            // Build #406: YES on the ceiling prompt is a
            // deliberate choice — the 5 s anti-bounce ring
            // cooldown (armed by the arrival that put the ship
            // at the top of the sky) must not refuse it with
            // "Space jump unavailable" over and over.
            if (instance == null || instance.jumpInProgress
                || instance.jumpRoutineActive)
            {
                return false;
            }
            if (GameManager.Instance == null
                || GameManager.Instance.PlayerVehicle == null)
            {
                return false;
            }
            VehicleController vc = GameManager.Instance.PlayerVehicle;
            if (!vc.IsFlying || vc.IsDiving || IsInSpace
                || MineGateway.IsUnderground
                || world != GameManager.CurrentWorld
                || vc.Health <= 0f)
            {
                return false;
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                return false;
            }
            instance.gateArrivalGrace = false;
            instance.jumpCooldownUntil = Time.time + 5f;
            instance.StartCoroutine(instance.JumpRoutine(false, world));
            return true;
        }

        public static void RearmInterWorldCooldown()
        {
            if (instance != null)
            {
                instance.jumpCooldownUntil = Time.time + 10f;
                // Build #403 / v395: Kahdor gate arrivals also
                // get the until-clear grace, not just the timer.
                instance.ArmGateArrivalGrace();
            }
        }

        // 2026-12-02 (build 24 — the Vossk build hang): the build
        // runs one builder per frame through RunAsync, so the bar
        // moves and the game never sits frozen on one frame; a
        // failed builder stops the build with its name in
        // LastBuildError, and the jump is refused instead of
        // teleporting into a half-built world. jumpInProgress is
        // reset in the finally — the old code left it stuck true
        // forever when the build coroutine died, so the gate
        // never worked again until restart.
        private IEnumerator InterWorldJumpRoutine(WorldId destination)
        {
            jumpInProgress = true;
            jumpRoutineActive = true;
            jumpStartedAt = Time.time;
            try
            {
                // 2026-12-05 (build #145 — Void homeworld): the
                // destination world builds lazily first — Vossk
                // as before, Void the same way (the Void builders
                // land in #146-#149; until then VoidWorld is a
                // shell — see VoidWorld.cs — and this step is a
                // no-op that marks it built). Terran never needs
                // a build. A Void build failure is logged +
                // toasted like a Vossk one, but NOT written to
                // the Vossk travel log (vossk_travel.log is the
                // Vossk diagnostic; a VoidTravelLog is a
                // follow-up if Jesse wants device diagnostics
                // for Void travel).
                // 2026-12-06 (build #186 — Martian Prime): Mars
                // builds lazily the same way.
                // 2026-12-08 (build #257): Nivelian, Midorian and
                // Pirate build lazily the same way. A new-world
                // build failure is logged + toasted like a Vossk
                // one, but NOT written to the Vossk travel log
                // (same as Void — vossk_travel.log is the Vossk
                // diagnostic; per-world travel logs are a
                // follow-up if Jesse wants device diagnostics
                // for the new worlds).
                // 2026-12-08 (build #260): the seven new worlds
                // build lazily the same way.
                // 2026-12-08 (build #264): Kaamo builds lazily
                // the same way.
                // 2026-12-08 (build #266): Water builds lazily
                // the same way.
                // 2026-12-09 (build #307): the four copies build
                // lazily the same way.
                if ((destination == WorldId.Vossk && !VosskWorld.IsBuilt)
                    || (destination == WorldId.Void && !VoidWorld.IsBuilt)
                    || (destination == WorldId.Mars && !MarsWorld.IsBuilt)
                    || (destination == WorldId.Nivelian && !NivelianWorld.IsBuilt)
                    || (destination == WorldId.Midorian && !MidorianWorld.IsBuilt)
                    || (destination == WorldId.Pirate && !PirateWorld.IsBuilt)
                    || (destination == WorldId.Octopod && !OctopodWorld.IsBuilt)
                    || (destination == WorldId.Grey && !GreyWorld.IsBuilt)
                    || (destination == WorldId.Bobolian && !BobolianWorld.IsBuilt)
                    || (destination == WorldId.Ceti && !CetiWorld.IsBuilt)
                    || (destination == WorldId.Leonid && !LeonidWorld.IsBuilt)
                    || (destination == WorldId.Occular && !OccularWorld.IsBuilt)
                    || (destination == WorldId.OldOnes && !OldOnesWorld.IsBuilt)
                    || (destination == WorldId.Kaamo && !KaamoWorld.IsBuilt)
                    || (destination == WorldId.Water && !WaterWorld.IsBuilt)
                    || (destination == WorldId.Vossk2 && !Vossk2World.IsBuilt)
                    || (destination == WorldId.Nivelian2 && !Nivelian2World.IsBuilt)
                    || (destination == WorldId.Midorian2 && !Midorian2World.IsBuilt)
                    || (destination == WorldId.Pirate2 && !Pirate2World.IsBuilt)
                    || (destination == WorldId.Mercury && !MercuryWorld.IsBuilt)
                    || (destination == WorldId.Venus && !VenusWorld.IsBuilt)
                    || (destination == WorldId.Jupiter && !JupiterWorld.IsBuilt)
                    || (destination == WorldId.Saturn && !SaturnWorld.IsBuilt)
                    || (destination == WorldId.Uranus && !UranusWorld.IsBuilt)
                    || (destination == WorldId.Neptune && !NeptuneWorld.IsBuilt)
                    || (destination == WorldId.Pluto && !PlutoWorld.IsBuilt)
                    || (destination == WorldId.Earth && !EarthWorld.IsBuilt)
                    || (WorldData.IsGenericPlanetWorld(destination) && !DuneWorlds.IsBuilt(destination)))
                {
                    bool toVoid = destination == WorldId.Void;
                    bool toMars = destination == WorldId.Mars;
                    bool toNivelian = destination == WorldId.Nivelian;
                    bool toMidorian = destination == WorldId.Midorian;
                    bool toPirate = destination == WorldId.Pirate;
                    bool toOctopod = destination == WorldId.Octopod;
                    bool toGrey = destination == WorldId.Grey;
                    bool toBobolian = destination == WorldId.Bobolian;
                    bool toCeti = destination == WorldId.Ceti;
                    bool toLeonid = destination == WorldId.Leonid;
                    bool toOccular = destination == WorldId.Occular;
                    bool toOldOnes = destination == WorldId.OldOnes;
                    bool toKaamo = destination == WorldId.Kaamo;
                    bool toWater = destination == WorldId.Water;
                    bool toVossk2 = destination == WorldId.Vossk2;
                    bool toNivelian2 = destination == WorldId.Nivelian2;
                    bool toMidorian2 = destination == WorldId.Midorian2;
                    bool toPirate2 = destination == WorldId.Pirate2;
                    // 2026-12-12 (build #377 — Sol planet
                    // worlds): the seven planets build lazily
                    // the same way.
                    bool toMercury = destination == WorldId.Mercury;
                    bool toVenus = destination == WorldId.Venus;
                    bool toJupiter = destination == WorldId.Jupiter;
                    bool toSaturn = destination == WorldId.Saturn;
                    bool toUranus = destination == WorldId.Uranus;
                    bool toNeptune = destination == WorldId.Neptune;
                    bool toPluto = destination == WorldId.Pluto;
                    bool toEarth = destination == WorldId.Earth; // build #383
                    bool toDune = WorldData.IsGenericPlanetWorld(destination); // build #390 / v382
                    string worldName = toDune ? DuneData.NameFor(destination) : toMars ? "Martian Prime" : toVoid ? "Void" : toNivelian ? "Nivelian" : toMidorian ? "Midorian" : toPirate ? "Pirate" : toOctopod ? "Octopod" : toGrey ? "Grey" : toBobolian ? "Bobolian" : toCeti ? "Ceti" : toLeonid ? "Leonid" : toOccular ? "Occular" : toOldOnes ? "Old Ones" : toKaamo ? "Kaamo" : toWater ? "Water World" : toVossk2 ? "Vossk" : toNivelian2 ? "Nivelian" : toMidorian2 ? "Midorian" : toPirate2 ? "Pirate" : toMercury ? "Mercury" : toVenus ? "Venus" : toJupiter ? "Jupiter" : toSaturn ? "Saturn" : toUranus ? "Uranus" : toNeptune ? "Neptune" : toPluto ? "Pluto" : toEarth ? "Earth" : "Vossk";
                    Debug.Log("[JumpGateSystem] Inter-world jump requested: building " + worldName + " homeworld");
                    yield return StartCoroutine(LoadingScreen.RunAsync(
                        toDune ? DuneWorlds.EnsureBuiltAsync(destination) : toMars ? MarsWorld.EnsureBuiltAsync() : toVoid ? VoidWorld.EnsureBuiltAsync() : toNivelian ? NivelianWorld.EnsureBuiltAsync() : toMidorian ? MidorianWorld.EnsureBuiltAsync() : toPirate ? PirateWorld.EnsureBuiltAsync() : toOctopod ? OctopodWorld.EnsureBuiltAsync() : toGrey ? GreyWorld.EnsureBuiltAsync() : toBobolian ? BobolianWorld.EnsureBuiltAsync() : toCeti ? CetiWorld.EnsureBuiltAsync() : toLeonid ? LeonidWorld.EnsureBuiltAsync() : toOccular ? OccularWorld.EnsureBuiltAsync() : toOldOnes ? OldOnesWorld.EnsureBuiltAsync() : toKaamo ? KaamoWorld.EnsureBuiltAsync() : toWater ? WaterWorld.EnsureBuiltAsync() : toVossk2 ? Vossk2World.EnsureBuiltAsync() : toNivelian2 ? Nivelian2World.EnsureBuiltAsync() : toMidorian2 ? Midorian2World.EnsureBuiltAsync() : toPirate2 ? Pirate2World.EnsureBuiltAsync() : toMercury ? MercuryWorld.EnsureBuiltAsync() : toVenus ? VenusWorld.EnsureBuiltAsync() : toJupiter ? JupiterWorld.EnsureBuiltAsync() : toSaturn ? SaturnWorld.EnsureBuiltAsync() : toUranus ? UranusWorld.EnsureBuiltAsync() : toNeptune ? NeptuneWorld.EnsureBuiltAsync() : toPluto ? PlutoWorld.EnsureBuiltAsync() : toEarth ? EarthWorld.EnsureBuiltAsync() : VosskWorld.EnsureBuiltAsync(),
                        "Building the " + worldName + " homeworld…"));
                    // 2026-12-04 (build 89): the build failure
                    // used to die silently — RunAsync rethrew out
                    // of the yield and this check never ran, so the
                    // player sat in Terran with no toast (the v88
                    // bounce). RunAsync now records the failure in
                    // LoadingScreen.LastError instead of
                    // propagating, and the build records builder +
                    // exception in LastBuildError — either way the
                    // jump is refused with the failure named.
                    string buildError = toDune
                        ? DuneWorlds.LastBuildError(destination) ?? LoadingScreen.LastError
                        : toMars
                        ? MarsWorld.LastBuildError ?? LoadingScreen.LastError
                        : toVoid
                            ? VoidWorld.LastBuildError ?? LoadingScreen.LastError
                            : toNivelian
                                ? NivelianWorld.LastBuildError ?? LoadingScreen.LastError
                                : toMidorian
                                    ? MidorianWorld.LastBuildError ?? LoadingScreen.LastError
                                    : toPirate
                                        ? PirateWorld.LastBuildError ?? LoadingScreen.LastError
                                        : toOctopod
                                            ? OctopodWorld.LastBuildError ?? LoadingScreen.LastError
                                            : toGrey
                                                ? GreyWorld.LastBuildError ?? LoadingScreen.LastError
                                                : toBobolian
                                                    ? BobolianWorld.LastBuildError ?? LoadingScreen.LastError
                                                    : toCeti
                                                        ? CetiWorld.LastBuildError ?? LoadingScreen.LastError
                                                        : toLeonid
                                                            ? LeonidWorld.LastBuildError ?? LoadingScreen.LastError
                                                            : toOccular
                                                                ? OccularWorld.LastBuildError ?? LoadingScreen.LastError
                                                                : toOldOnes
                                                                    ? OldOnesWorld.LastBuildError ?? LoadingScreen.LastError
                                                                    : toKaamo
                                                                        ? KaamoWorld.LastBuildError ?? LoadingScreen.LastError
                                                                        : toWater
                                                                            ? WaterWorld.LastBuildError ?? LoadingScreen.LastError
                                                                            : toVossk2
                                                                                ? Vossk2World.LastBuildError ?? LoadingScreen.LastError
                                                                                : toNivelian2
                                                                                    ? Nivelian2World.LastBuildError ?? LoadingScreen.LastError
                                                                                    : toMidorian2
                                                                                        ? Midorian2World.LastBuildError ?? LoadingScreen.LastError
                                                                                        : toPirate2
                                                                                            ? Pirate2World.LastBuildError ?? LoadingScreen.LastError
                                                                                        : toMercury
                                                                                            ? MercuryWorld.LastBuildError ?? LoadingScreen.LastError
                                                                                        : toVenus
                                                                                            ? VenusWorld.LastBuildError ?? LoadingScreen.LastError
                                                                                        : toJupiter
                                                                                            ? JupiterWorld.LastBuildError ?? LoadingScreen.LastError
                                                                                        : toSaturn
                                                                                            ? SaturnWorld.LastBuildError ?? LoadingScreen.LastError
                                                                                        : toUranus
                                                                                            ? UranusWorld.LastBuildError ?? LoadingScreen.LastError
                                                                                        : toNeptune
                                                                                            ? NeptuneWorld.LastBuildError ?? LoadingScreen.LastError
                                                                                        : toPluto
                                                                                            ? PlutoWorld.LastBuildError ?? LoadingScreen.LastError
                                                                                        : toEarth
                                                                                            ? EarthWorld.LastBuildError ?? LoadingScreen.LastError
                                                                                            : VosskWorld.LastBuildError ?? LoadingScreen.LastError;
                    if (buildError != null)
                    {
                        // 2026-12-04 (build 84): name the failing
                        // builder in the toast — "Couldn't build
                        // the Vossk homeworld (Terrain)" tells the
                        // next device test exactly which builder
                        // throws on the phone, instead of leaving
                        // the gate dead with no diagnosis. The
                        // toast is 4 s now so the builder name can
                        // actually be read. (Build 89: the toast
                        // now names the exception too — "Terrain:
                        // NullReferenceException: …".)
                        Debug.LogError("[JumpGateSystem] " + worldName + " build failed: " + buildError);
                        if (!toDune && !toVoid && !toNivelian && !toMidorian && !toPirate && !toOctopod && !toGrey && !toBobolian && !toCeti && !toLeonid && !toOccular && !toOldOnes && !toKaamo && !toWater && !toVossk2 && !toNivelian2 && !toMidorian2 && !toPirate2 && !toMercury && !toVenus && !toJupiter && !toSaturn && !toUranus && !toNeptune && !toPluto && !toEarth)
                        {
                            VosskTravelLog.RecordBuildFailure("Gate", buildError);
                        }
                        ShowJumpRefusedToast("Couldn't build the " + worldName + " homeworld ("
                            + buildError + ")", 8f);
                        yield break;
                    }
                    Debug.Log("[JumpGateSystem] " + worldName + " homeworld built");
                }
                if (destination == WorldId.VoidBoss)
                {
                    SpaceEnvironment.EnsureVoidBoss();
                }
                if (destination == WorldId.BlackHole)
                {
                    SpaceEnvironment.EnsureBlackHole();
                }
                Debug.Log("[JumpGateSystem] Teleporting to " + destination);
                // 2026-12-04 (build 89): Run swallows work
                // exceptions, so a teleport throw used to vanish
                // with the player still in Terran and no
                // diagnosis. Drive it through a checked lambda:
                // on failure, roll the world back (the teleport
                // sets CurrentWorld first) and refuse with the
                // exception named — the player stays safely in
                // the origin world, never half-jumped.
                WorldId origin = GameManager.CurrentWorld;
                System.Exception teleportError = null;
                yield return StartCoroutine(LoadingScreen.Run(() =>
                {
                    try
                    {
                        TeleportInterWorld(destination);
                    }
                    catch (System.Exception e)
                    {
                        teleportError = e;
                    }
                }, planetTravelArrival
                    ? "Flying to the " + GalaxyTravel.DisplayName(destination) + "…"
                    : "Jumping to the " + GalaxyTravel.DisplayName(destination) + "…"));
                if (teleportError != null)
                {
                    Debug.LogError("[JumpGateSystem] Inter-world teleport failed: "
                        + LoadingScreen.FormatError(teleportError));
                    Debug.LogException(teleportError);
                    if (GameManager.CurrentWorld != origin)
                    {
                        GameManager.CurrentWorld = origin;
                    }
                    // 2026-12-05 (build #145 — Void homeworld):
                    // the Vossk travel log is the Vossk diagnostic
                    // (vossk_travel.log) — a Void failure must not
                    // be filed there (its PlayerPrefs key would
                    // then claim a Vossk failure). Void travel has
                    // no travel log yet; the log + toast above are
                    // the diagnosis until one lands.
                    if (destination != WorldId.Void)
                    {
                        VosskTravelLog.RecordTeleportFailure("Gate", destination, teleportError);
                    }
                    ShowJumpRefusedToast("Couldn't jump to the "
                        + GalaxyTravel.DisplayName(destination) + " ("
                        + LoadingScreen.FormatError(teleportError) + ")", 8f);
                    yield break;
                }
                // 2026-12-05 (build #145 — Void homeworld): see
                // the teleport-failure guard above — no Void
                // arrivals in the Vossk travel log.
                if (destination != WorldId.Void)
                {
                    VosskTravelLog.RecordArrived("Gate", destination);
                }
            }
            finally
            {
                jumpInProgress = false;
                jumpRoutineActive = false;
                planetTravelArrival = false;
            }
        }

        /// <summary>The refusal toast, guarded: a toast failure
        /// (a torn-down HUD) must never kill the jump routine —
        /// the failure itself is already in the log.</summary>
        private static void ShowJumpRefusedToast(string message, float seconds)
        {
            try
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage(message, seconds);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[JumpGateSystem] Refusal toast failed: "
                    + LoadingScreen.FormatError(e));
            }
        }

        private void TeleportInterWorld(WorldId destination)
        {
            VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null)
            {
                // 2026-12-04 (build #105): a silent return here
                // reported success while the player never moved —
                // the checked lambda in InterWorldJumpRoutine
                // only records a throw. Fail loudly instead, so
                // the routine rolls back and names it.
                throw new System.InvalidOperationException("no player vehicle");
            }
            // Set the world BEFORE the teleport (same-frame
            // ordering, like Kahdor's mode-first rule): the space
            // clamp, the lists and the markers all read
            // CurrentWorld. Space to space — IsInSpace stays true
            // and no rendering swap runs (the space rendering is
            // the same black for both worlds).
            // 2026-12-05 (build #145 — Void homeworld): the
            // arrival is per-PAIR, not per-destination-world — a
            // Vossk arrival from Void lands at the east ring
            // (28760, 250, 400) yaw 90°, from Terran at the west
            // ring (28840, 250, -400) yaw 270°. Capture the origin
            // BEFORE the world flips below.
            WorldId origin = GameManager.CurrentWorld;
            // backdrop408 (Jesse: Valkyrie gate / Saturn->Earth =
            // Mars space black): this funnel assumed IsInSpace
            // was already true and never applied space rendering,
            // so a ground system gate arriving in space kept the
            // ground skybox/fog with the backdrop forced off.
            // Assert space mode here; capture ground state only
            // when actually leaving the ground.
            bool wasInSpace408 = IsInSpace;
            if (!wasInSpace408)
            {
                CaptureGroundRendering();
                IsInSpace = true;
            }
            GameManager.CurrentWorld = destination;
            // The ring was the autopilot's final waypoint — the
            // jump IS the arrival. Drop the autopilot (and so the
            // station lock, via SyncStationLock) so it never
            // steers the player back across the corridor to the
            // origin ring. The ground/return jumps keep theirs —
            // their gate leg is designed to survive the jump.
            vc.DisengageAutopilot();
            // 2026-12-05 (build #145 — Void homeworld): pair
            // arrival (see above) — Terran (8760, 250, -400),
            // Vossk-from-Terran (28840, 250, -400),
            // Vossk-from-Void (28760, 250, 400), Void (48840,
            // 250, -400), each facing its ring. 2026-12-06
            // (build #172 — Terran<->Void pair): Terran-from-Void
            // (8760, 250, 400) yaw 90°, Void-from-Terran (48840,
            // 250, 400) yaw 270° — the east rings.
            // Build #381 / v373 piece B: a planet-approach
            // arrival lands at the destination's space-arrival
            // point — the same free-flying orbit point a ground
            // jump-out uses (station + 280 m, facing the station,
            // clear of its dock zone, the moon and every ring) —
            // never at a ring. The autopilot drop above and the
            // cooldown re-arm below apply exactly as a ring
            // arrival's do.
            if (planetTravelArrival
                || destination == WorldId.VoidBoss
                || origin == WorldId.VoidBoss
                || destination == WorldId.BlackHole
                || origin == WorldId.BlackHole)
            {
                // Build #516: Black Hole arrival stands clear
                // of the 900 m disk, not inside it.
                vc.transform.position = destination == WorldId.BlackHole
                    ? BlackHoleArea.ArrivalPosition
                    : SpaceArrivalPositionFor(destination);
                vc.transform.rotation = Quaternion.Euler(0f, SpaceArrivalYaw, 0f);
                vc.SettleForPlanetArrival();
            }
            else
            {
                vc.transform.position = InterWorldGateArrivalPositionForPair(origin, destination);
                vc.transform.rotation = Quaternion.Euler(0f, InterWorldGateArrivalYawForPair(origin, destination), 0f);
                // Build #403 / v395: level at cruise, heading
                // away from the ring (arrival yaw above).
                vc.SettleForPlanetArrival();
            }
            // Build #403 / v395: arrival grace on top of the
            // 10 s cooldown re-arm below.
            ArmGateArrivalGrace();
            vc.SyncHeading();
            // backdrop408: re-assert space rendering on every
            // inter-world arrival (idempotent; heals desync).
            ApplySpaceRendering();
            // 2026-12-04 (build 83 — Jesse: the gate bounces back
            // to Terran): the 5 s cooldown was armed in
            // RequestInterWorldJump BEFORE the async Vossk build,
            // which runs one builder per frame and takes well over
            // 5 s on a phone, so it had already expired on
            // arrival; the ship then flew into the r14 trigger 40 m
            // ahead (facing the ring) and jumped straight back.
            // Re-arm it at arrival so the player cannot re-trigger
            // after arriving. The RequestInterWorldJump
            // arming stays — it guards double-taps during the
            // build. Gate positions and arrival offsets unchanged.
            // 2026-12-04 (build 84): 5 s only covers approaches
            // faster than 5.2 m/s for the 26 m to the trigger
            // (40 m arrival minus the r14 sphere) — a slow
            // approach still re-fired after the cooldown expired.
            // 10 s covers down to 2.6 m/s, a near-hover; a
            // deliberate return through the ring after 10 s still
            // jumps back, as designed (the gate is bidirectional).
            jumpCooldownUntil = Time.time + 10f;
            if (HUD.Instance != null)
            {
                HUD.Instance.ShowMessage("Welcome to the " + GalaxyTravel.DisplayName(destination), 3f);
            }
        }

        /// <summary>
        /// 2026-12-02 (Jesse): Kahdor jump — the one teleport
        /// funnel for the portal jump. Same shape as
        /// TeleportToSpace / TeleportToGround (rendering swap +
        /// position + rotation + SyncHeading), but at the caller's
        /// pad instead of the gate arrival points. toSpace flips
        /// the space rendering exactly once, and only when the
        /// side actually changes — jumping between two ground
        /// pads, or two space pads, never touches it. The caller
        /// has already set the mode (flying / grounded / diving);
        /// this only moves the vehicle. No loading screen and no
        /// toast here — the jump is instant, and KahdorJump toasts
        /// the arrival.
        /// </summary>
        public static void TeleportPlayer(Vector3 position, float yaw, bool toSpace)
        {
            Ensure();
            if (instance == null)
            {
                return;
            }
            VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null)
            {
                return;
            }
            if (toSpace && !IsInSpace)
            {
                instance.CaptureGroundRendering();
                IsInSpace = true;
                vc.transform.position = position;
                vc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                vc.SyncHeading();
                instance.ApplySpaceRendering();
            }
            else if (!toSpace && IsInSpace)
            {
                IsInSpace = false;
                vc.transform.position = position;
                vc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                vc.SyncHeading();
                instance.RestoreGroundRendering();
            }
            else
            {
                vc.transform.position = position;
                vc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                vc.SyncHeading();
                // backdrop408: same-side space teleport still
                // re-asserts space rendering (desync heal).
                if (toSpace)
                {
                    instance.ApplySpaceRendering();
                }
            }
            // Build #403 / v395: any teleport INTO space arms
            // the arrival grace (Kahdor gate rows land 40 m from
            // a ring facing it — grace holds until clear).
            if (toSpace)
            {
                instance.ArmGateArrivalGrace();
            }
            // 2026-12-08 (build #281): same-side teleports (ground to ground, or space to
            // space) never touch the rendering funnel — and a Khador jump to a world that
            // was just built lands on a world whose moon / belt / station / gates are still
            // visible by default. Reapply fixes the space side for the world just built;
            // after a cross-side funnel call it re-applies the same state (idempotent no-op).
            GroundVisibility.Reapply();
            // 2026-12-03 (build #60 — Jesse: water effects in
            // space): same dive exit as TeleportToSpace — a dive
            // state must never survive a teleport (no-op unless
            // diving).
            vc.ExitDiveToFly();
        }

        // 2026-12-07 (build #251): stamp the save with the space
        // flag so OnApplySaveData can restore a space save to the
        // station even though the new space boxes sit inside the
        // ground x-ranges. Additive — old saves have no field,
        // JsonUtility leaves it false, so old saves load via the
        // position heuristic below, as before. Save version is NOT
        // bumped.
        private void OnBuildSaveData(SaveData data)
        {
            if (data == null)
            {
                return;
            }
            data.isInSpace = IsInSpace;
        }

        private void OnApplySaveData(SaveData data)
        {
            // 2026-12-02 (build 16 world layer): the save's world
            // is the source of truth, checked BEFORE the position
            // heuristic. A Vossk save must never take the Terran
            // space restore — a Vossk GROUND save sits at x ~20000,
            // past SpaceZoneMinX, and would otherwise load the
            // player at the Terran station, flying.
            // 2026-12-02 (galaxy map, build 18 — Vossk copy): a
            // Vossk space save restores to the Vossk station. The
            // Vossk station box is x 27000–29000 and the Vossk
            // ocean's east edge is 25000, so anything past 26000
            // is unambiguously Vossk space.
            if (data == null)
            {
                return;
            }
            // 2026-12-07 (build #251): the flag first. The new
            // space boxes sit INSIDE the ground x-ranges (Terran
            // box x -2550..-550, Vossk 17450..19450, Void
            // 37450..39450, Mars 57450..59450), so the position
            // heuristic below can no longer tell a space save from
            // a ground save — a space save would load on the ground
            // at the saved position. A save stamped isInSpace
            // restores to its world's station (Mars included — the
            // old heuristic never handled a Mars space save). The
            // heuristic below stays as the fallback for old saves
            // (no flag).
            if (data.isInSpace)
            {
                IsInSpace = true;
                StartCoroutine(RestoreSpaceAfterLoad(data.currentWorld));
                return;
            }
            // Fallback for old saves (no isInSpace flag): the
            // position heuristic. Old space saves are all at
            // x > 4000 / 26000 / 46000 and restore to the NEW
            // station, which is what they should do.
            if (data.currentWorld == WorldId.Vossk && data.playerPosition.x > WorldData.WorldOffsetFor(WorldId.Vossk) + 6000f) // build #407: render-space (was logical 26000)
            {
                IsInSpace = true;
                StartCoroutine(RestoreSpaceAfterLoad(WorldId.Vossk));
                return;
            }
            // 2026-12-05 (build #145 — Void homeworld): a Void
            // space save restores to the Void station. The Void
            // station box is x 47000–49000 and the Void ocean's
            // east edge is 45000, so anything past 46000 is
            // unambiguously Void space (same rule as the Vossk
            // 26000 threshold above).
            if (data.currentWorld == WorldId.Void && data.playerPosition.x > WorldData.WorldOffsetFor(WorldId.Void) + 6000f) // build #407: render-space (was logical 46000)
            {
                IsInSpace = true;
                StartCoroutine(RestoreSpaceAfterLoad(WorldId.Void));
                return;
            }
            if (data.currentWorld != WorldId.Terran || data.playerPosition.x <= SpaceZoneMinX)
            {
                // 2026-12-08 (build #281): a loaded ground save in a newly built world never
                // touches the rendering funnel (the world is built by ApplySaveData before this
                // event fires), so the new world's moon / belt / station / gates would stay
                // visible above the land. Reapply hides the space side for the ground load.
                // 2026-12-13 (build #382): this is a GROUND save — clear
                // a stale IsInSpace first (loading a ground save from
                // the pause menu while in space left it true, so
                // Reapply applied the SPACE side: belt/moon/station
                // shown over the land, asteroids in the sky). Restore
                // ground rendering if the flag was set.
                if (IsInSpace)
                {
                    IsInSpace = false;
                    RestoreGroundRendering();
                }
                GroundVisibility.Reapply();
                return;
            }
            // A space save: the load spawned the vehicle at
            // SampleHeight in the space zone (ground mode, not
            // flying) — move it to the station, flying, in space
            // mode, one frame after the spawn finishes.
            IsInSpace = true;
            StartCoroutine(RestoreSpaceAfterLoad(WorldId.Terran));
        }

        private IEnumerator RestoreSpaceAfterLoad(WorldId world)
        {
            yield return null; // let ApplySaveData's SpawnPlayerVehicle finish
            VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null)
            {
                yield break;
            }
            CaptureGroundRendering();
            IsInSpace = true;
            vc.transform.position = SpaceArrivalPositionFor(world);
            vc.transform.rotation = Quaternion.Euler(0f, SpaceArrivalYaw, 0f);
            // Build #403 / v395: level at cruise + arrival
            // grace, so entry speed/pitch cannot carry the ship
            // into a ring (233 m to the nearest ring here).
            vc.SettleForPlanetArrival();
            ArmGateArrivalGrace();
            vc.SyncHeading();
            // 2026-12-03 (build #60 — Jesse: water effects in
            // space): exit the dive BEFORE the ToggleFly check
            // below — ToggleFly refuses while diving, so a loaded
            // dive state would otherwise strand the player with
            // neither mode. No-op unless diving.
            vc.ExitDiveToFly();
            if (!vc.IsFlying)
            {
                vc.ToggleFly();
            }
            ApplySpaceRendering();
        }

        // --- rendering swaps ---

        private void CaptureGroundRendering()
        {
            savedSkybox = RenderSettings.skybox;
            savedFog = RenderSettings.fog;
            savedFogColor = RenderSettings.fogColor;
            savedFogStart = RenderSettings.fogStartDistance;
            savedFogEnd = RenderSettings.fogEndDistance;
            savedAmbientSky = RenderSettings.ambientSkyColor;
            savedAmbientEquator = RenderSettings.ambientEquatorColor;
            savedAmbientGround = RenderSettings.ambientGroundColor;
            Camera cam = Camera.main;
            if (cam != null)
            {
                savedClearFlags = cam.clearFlags;
                savedBackgroundColor = cam.backgroundColor;
                savedFarClipPlane = cam.farClipPlane;
            }
            savedStateValid = true;
        }

        private void ApplySpaceRendering()
        {
            // No skybox — the star shell + planet are the sky.
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            RenderSettings.ambientSkyColor = new Color(0.05f, 0.06f, 0.12f);
            RenderSettings.ambientEquatorColor = new Color(0.04f, 0.05f, 0.10f);
            RenderSettings.ambientGroundColor = new Color(0.02f, 0.02f, 0.04f);
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                // Build #404: deep-space blue, never pure black —
                // even mid-corridor / shell-off reads as space,
                // not a glitch (Jesse v395 video).
                cam.backgroundColor = new Color(0.01f, 0.03f, 0.07f);
                // Ground terrain is ~7 km away; the planet's far
                // edge is ~4.8 km — 6000 keeps the planet, hides
                // the ground world.
                cam.farClipPlane = 6000f;
            }
            // Freeze the day/night cycle in space — it only knows
            // how to paint the ground sky. It resumes on return.
            DayNightCycle cycle = UnityEngine.Object.FindFirstObjectByType<DayNightCycle>();
            if (cycle != null)
            {
                cycle.enabled = false;
            }
            // 2026-12-02 (build #37, Jesse): the far clip plane
            // (6000 m) never hid the ground world — the ocean
            // reaches x 9200 (build #246; it now runs under the
            // space box itself) and the terrain x 3300 (3.7-4.7
            // km). Hide the land-side roots outright while in space.
            SpaceVisibility.SetSpaceMode(true);
            // 2026-12-08 (build #281): the mirror — back in space,
            // restore the space-side objects GroundVisibility hides
            // while on the ground (moon, belts, stations, gates).
            GroundVisibility.SetSpaceMode(true);
        }

        private void RestoreGroundRendering()
        {
            if (savedStateValid)
            {
                RenderSettings.skybox = savedSkybox;
                RenderSettings.fog = savedFog;
                RenderSettings.fogColor = savedFogColor;
                RenderSettings.fogStartDistance = savedFogStart;
                RenderSettings.fogEndDistance = savedFogEnd;
                RenderSettings.ambientSkyColor = savedAmbientSky;
                RenderSettings.ambientEquatorColor = savedAmbientEquator;
                RenderSettings.ambientGroundColor = savedAmbientGround;
                Camera cam = Camera.main;
                if (cam != null)
                {
                    cam.clearFlags = savedClearFlags;
                    cam.backgroundColor = savedBackgroundColor;
                    cam.farClipPlane = savedFarClipPlane;
                }
            }
            DayNightCycle cycle = UnityEngine.Object.FindFirstObjectByType<DayNightCycle>();
            if (cycle != null)
            {
                // Re-apply on the next frame anyway (it drives the
                // sky/fog from the time of day), so the restore is
                // mostly for the immediate frame.
                cycle.enabled = true;
            }
            // 2026-12-02 (build #37): back on the ground — restore
            // the land-side roots hidden by ApplySpaceRendering.
            SpaceVisibility.SetSpaceMode(false);
            // 2026-12-08 (build #281): the mirror — back on the
            // ground, hide the space-side objects (moon, belts,
            // stations, gates) that sit above the land rect since
            // build #251 moved the space layer over it.
            GroundVisibility.SetSpaceMode(false);
        }

        // --- gate visuals (shared by both gates) ---

        /// <summary>
        /// Builds a vertical jump gate: black torus ring framing
        /// the opening, translucent energy disc across it, 4
        /// emissive beacons floating on the rim, the world's emblem
        /// plaque as a floating sign above the disc, a pulsing
        /// additive glow halo in the gate's own colour (build
        /// #195), and a trigger that fires when the player flies
        /// through. Returns the disc material (own instance,
        /// pulsed in Update).
        /// 2026-12-06 (build #196, Jesse — the black mesh back on
        /// every jump gate): the torus ring is restored, exactly
        /// as it was before build #154 removed it — same
        /// geometry, same position, same material. The plaque
        /// again sits astride the torus top at its original #153
        /// spot (0, 21, ±3.2); the disc image is untouched.
        /// </summary>
        // 2026-12-15 (build #390 / v382 — Dune system): gate
        // colours for Dune worlds come straight from the
        // planet accent (DuneData.AccentFor) instead of
        // WorldTheme, so disc / glow / beacons / light column
        // read in the planet's colour with no WorldTheme
        // branch needed. Every other world is unchanged.
        private static Color GateDiscColorFor(WorldId world, float alpha)
        {
            if (WorldData.IsGenericPlanetWorld(world))
            {
                Color accent = DuneData.AccentFor(world);
                accent.a = alpha;
                return accent;
            }
            return WorldTheme.GateDiscColor(world, alpha);
        }

        private static Color DuneGateBeaconColor(WorldId world)
        {
            Color accent = DuneData.AccentFor(world);
            return new Color(accent.r * 1.8f, accent.g * 1.8f,
                accent.b * 1.8f, 1f);
        }

        public static void BuildGate(Vector3 position, float yaw, string name, bool isReturnGate, out Material discMat, WorldId world = WorldId.Terran, bool isInterWorldGate = false, WorldId interWorldDestination = WorldId.Terran)
        {
            GameObject root = new GameObject(name);
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // 2026-12-06 (build #196, Jesse — the black mesh back
            // on every jump gate): the torus ring is restored,
            // exactly as it was before build #154 removed it —
            // same geometry (r18/tube 3), same position, same
            // material. Build #411 (Jesse: grey jump gate mesh
            // to black everywhere): the ring body is black
            // (0.02, 0.02, 0.025), metallic 0.35 — the sheen
            // keeps the torus readable against black space;
            // disc, glow, beacons and the cyan RETURN / gold
            // SYSTEM signs keep their colours. The
            // ring is visual only (no collider); the disc image
            // and the emblem plaque sit exactly where they were
            // when the ring was there — the plaque straddles the
            // torus top at (0, 21, ±3.2), and the disc's outer
            // 2 m tucks under the torus. The #195 glow halo is
            // untouched: it is additive with depth test on, so
            // the opaque ring occludes the middle of its rim
            // band face-on and the halo reads around the ring
            // instead of across the open rim; at an angle the
            // billboarded halo wraps around the ring.

            // Torus ring, major radius 18 m, tube 3 m. Built in the
            // XY plane (axis = local Z) so the ring stands vertical
            // and the player flies through along local Z.
            GameObject ring = new GameObject("Ring");
            ring.transform.SetParent(root.transform, false);
            MeshFilter mf = ring.AddComponent<MeshFilter>();
            mf.sharedMesh = BuildTorusMesh(GateRingRadius, GateTubeRadius, 28, 10);
            MeshRenderer mr = ring.AddComponent<MeshRenderer>();
            mr.sharedMaterial = WorldMaterials.Get(new Color(0.02f, 0.02f, 0.025f), 0.35f, 0.65f); // Build #411 (Jesse: grey jump gate mesh to black everywhere) -- ring body black, sign/disc/glow colours kept

            // Energy disc across the opening — the jump zone itself.
            GameObject disc = new GameObject("Disc");
            disc.transform.SetParent(root.transform, false);
            MeshFilter dmf = disc.AddComponent<MeshFilter>();
            dmf.sharedMesh = BuildDiscMesh(GateRingRadius - 1f, 32);
            MeshRenderer dmr = disc.AddComponent<MeshRenderer>();
            discMat = MakeTransparentUnlit(GateDiscColorFor(world, 0.25f));
            // 2026-12-05 (build #152 — jumpgate images as gate
            // visuals): the world's jumpgate image becomes the disc
            // texture (per-world: Terran / Vossk / Void / Mars /
            // Nivelian / Midorian / Pirate). A missing
            // texture leaves the plain coloured disc — the gate
            // still works, it just shows the old visual.
            ApplyGateDiscTexture(discMat, world);
            dmr.sharedMaterial = discMat;

            // 4 rim beacons (emissive pink in the Void world,
            // cyan in Terran, green in Vossk — glow:false so they
            // stay full-bright; the day/night cycle never dims
            // them). 2026-12-06 (build #173): the Void beacons
            // were ThemeColor-rotated cyan (violet ~288 deg);
            // now an explicit pink.
            // 2026-12-09 (build #310): Mars rim beacons are bright
            // RED, not the ThemeColor-rotated cyan (which read
            // yellow-green on Mars). Void keeps pink, every other
            // world keeps its ThemeColor-rotated cyan.
            Material beaconMat = WorldMaterials.GetEmissive(WorldData.IsGenericPlanetWorld(world)
                ? DuneGateBeaconColor(world)
                : world == WorldId.Void
                ? new Color(2.0f, 0.2f, 1.4f)
                : world == WorldId.Mars
                    ? WorldTheme.MarsGateRed
                    : WorldTheme.ThemeColor(new Color(0.2f, 1.6f, 2.0f), world), false);
            for (int i = 0; i < 4; i++)
            {
                float a = 45f + i * 90f;
                float rad = a * Mathf.Deg2Rad;
                Vector3 bp = new Vector3(Mathf.Cos(rad) * GateRingRadius, Mathf.Sin(rad) * GateRingRadius, 0f);
                GameObject beacon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                beacon.name = "Beacon" + i;
                beacon.transform.SetParent(root.transform, false);
                beacon.transform.localPosition = bp;
                beacon.transform.localScale = new Vector3(1.6f, 1.6f, 1.6f);
                UnityEngine.Object.Destroy(beacon.GetComponent<Collider>());
                beacon.GetComponent<MeshRenderer>().sharedMaterial = beaconMat;
            }

            // 2026-12-05 (build #153 — emblem plaque above the
            // gate; re-mounted build #154 after the ring removal):
            // the faction emblem as a small plaque quad floating
            // above the disc as a gate sign. The disc texture
            // samples only the centre square of the 16:9 gate
            // image, so the emblem at the top of the picture never
            // appears on the disc — the plaque puts it above the
            // gate, one per world, from the same BuildGate call
            // as the disc texture. A missing emblem texture means
            // no plaque — never a broken gate.
            BuildEmblemPlaque(root, world);

            // Build #404 (Jesse: "we still need a jump gate back
            // to the planet for each space area and one extra
            // jump gate to go to the previous and next system"):
            // the two space rings are labelled in-world so they
            // cannot be confused — cyan RETURN GATE + planet
            // name on every planet's return ring, gold SYSTEM
            // GATE + system + PREV/NEXT on the one system ring
            // (gate planet only). Ground gates keep no label.
            if (isReturnGate)
            {
                BuildGateLabel(root,
                    "RETURN GATE\n" + GalaxyTravel.DisplayName(world),
                    new Color(0.45f, 0.9f, 1f));
            }
            else if (isInterWorldGate && interWorldDestination == world)
            {
                BuildGateLabel(root,
                    "SYSTEM GATE\n" + GalaxyTravel.SystemFor(world)
                        + "\nPREV / NEXT",
                    new Color(1f, 0.82f, 0.25f));
            }
            else if (isInterWorldGate
                && (world == WorldId.VoidBoss
                    || interWorldDestination == WorldId.VoidBoss))
            {
                // Build #416: the gate built from the boss
                // ship's parts, labelled both ends.
                BuildGateLabel(root,
                    "VOID BOSS GATE\n"
                    + GalaxyTravel.DisplayName(interWorldDestination),
                    new Color(1f, 0.35f, 0.9f));
            }
            else if (!isReturnGate && !isInterWorldGate)
            {
                // Build #416 (Jesse): the planet gate to space
                // is the SPACE GATE (renamed from Jump Gate).
                BuildGateLabel(root,
                    "SPACE GATE\n" + GalaxyTravel.DisplayName(world),
                    new Color(0.45f, 0.9f, 1f));
            }

            // 2026-12-06 (build #195, Jesse — pulsing glow on
            // every jump gate, in the gate's own colour): a soft
            // halo quad around the ring, additive, billboarded to
            // the camera and pulsed in Update. The annulus texture
            // leaves the disc's centre clear, so the gate image
            // reads untouched; the plaque is opaque and writes
            // depth, so the glow can never paint over it. Visual
            // only — no collider, and the trigger and jump code
            // below are untouched. Phase follows the disc
            // convention (ground 0, space 1.3).
            Material glowMat = MakeAdditiveGlow(GateDiscColorFor(world, GateGlowBaseAlpha));
            if (glowMat != null)
            {
                GameObject glow = new GameObject("Glow");
                glow.transform.SetParent(root.transform, false);
                glow.transform.localScale = new Vector3(GateGlowSize, GateGlowSize, 1f);
                MeshFilter glowMf = glow.AddComponent<MeshFilter>();
                glowMf.sharedMesh = BuildPlaqueMesh();
                MeshRenderer glowMr = glow.AddComponent<MeshRenderer>();
                glowMr.sharedMaterial = glowMat;
                s_glowEntries.Add(new GlowEntry
                {
                    transform = glow.transform,
                    material = glowMat,
                    world = world,
                    phase = (isReturnGate || isInterWorldGate) ? 1.3f : 0f,
                });
            }

            // Trigger: a sphere at the ring centre. The player only
            // needs to pass near the middle of the opening.
            GameObject trigger = new GameObject("JumpTrigger");
            trigger.transform.SetParent(root.transform, false);
            JumpGateTrigger jt = trigger.AddComponent<JumpGateTrigger>();
            jt.IsReturnGate = isReturnGate;
            jt.World = world;
            // 2026-12-02 (galaxy map, build 20 — inter-world
            // gate): an inter-world ring jumps to the other
            // world, not to the ground / station side.
            jt.IsInterWorldGate = isInterWorldGate;
            // 2026-12-05 (build #145 — Void homeworld): WHICH
            // other world this ring goes to — the trigger passes
            // it to RequestInterWorldJump. The player's current
            // world can no longer decide (Vossk has two rings).
            // Ignored for non-inter-world gates.
            jt.InterWorldDestination = interWorldDestination;
        }

        // Build #404: two back-to-back TextMesh signs above a
        // space ring (readable, unmirrored from both approach
        // sides — TextMesh reads from its -Z side, so the +Z
        // face is rotated 180 deg). Visual only, no collider.
        private static void BuildGateLabel(GameObject root, string text, Color color)
        {
            for (int side = 0; side < 2; side++)
            {
                GameObject labelObj = new GameObject(
                    side == 0 ? "GateLabelFront" : "GateLabelBack");
                labelObj.transform.SetParent(root.transform, false);
                labelObj.transform.localPosition =
                    new Vector3(0f, 34f, side == 0 ? 0.6f : -0.6f);
                labelObj.transform.localRotation = Quaternion.Euler(
                    0f, side == 0 ? 180f : 0f, 0f);
                TextMesh label = labelObj.AddComponent<TextMesh>();
                label.text = text;
                label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                label.fontSize = 48;
                label.characterSize = 0.6f;
                label.anchor = TextAnchor.MiddleCenter;
                label.alignment = TextAlignment.Center;
                label.color = color;
            }
        }

        /// <summary>
        /// A tall faint pink column in the Void world (cyan in
        /// Terran, green in Vossk) from the ground to the gate, so
        /// the sky gate can be found from anywhere in the world.
        /// Ground gate only — the return gate is 300 m from the
        /// station and needs no beacon.
        /// 2026-12-06 (build #173): the Void column was the
        /// ThemeColor-rotated cyan (violet ~293 deg); now an
        /// explicit pink.
        /// </summary>
        private void BuildLightColumn(Vector3 gatePos, float height, WorldId world = WorldId.Terran)
        {
            GameObject col = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            col.name = "GateBeaconColumn";
            col.transform.position = new Vector3(gatePos.x, height * 0.5f, gatePos.z);
            col.transform.localScale = new Vector3(6f, height * 0.5f, 6f);
            UnityEngine.Object.Destroy(col.GetComponent<Collider>());
            col.GetComponent<MeshRenderer>().sharedMaterial =
                MakeTransparentUnlit(WorldData.IsGenericPlanetWorld(world)
                    ? GateDiscColorFor(world, 0.06f)
                    : world == WorldId.Void
                    ? new Color(1.0f, 0.2f, 0.73f, 0.06f)
                    : WorldTheme.ThemeColor(new Color(0.2f, 0.8f, 1.0f, 0.06f), world));
        }

        // --- mesh builders ---

        internal static Mesh BuildTorusMesh(float major, float minor, int radialSegments, int tubeSegments)
        {
            int ringCount = radialSegments + 1;
            int tubeCount = tubeSegments + 1;
            Vector3[] verts = new Vector3[ringCount * tubeCount];
            Vector3[] norms = new Vector3[ringCount * tubeCount];
            int[] tris = new int[radialSegments * tubeSegments * 6];
            for (int i = 0; i <= radialSegments; i++)
            {
                float u = (float)i / radialSegments * Mathf.PI * 2f;
                Vector3 centre = new Vector3(Mathf.Cos(u) * major, Mathf.Sin(u) * major, 0f);
                Vector3 radial = new Vector3(Mathf.Cos(u), Mathf.Sin(u), 0f);
                for (int j = 0; j <= tubeSegments; j++)
                {
                    float v = (float)j / tubeSegments * Mathf.PI * 2f;
                    Vector3 n = radial * Mathf.Cos(v) + new Vector3(0f, 0f, 1f) * Mathf.Sin(v);
                    int idx = i * tubeCount + j;
                    verts[idx] = centre + n * minor;
                    norms[idx] = n;
                }
            }
            int t = 0;
            for (int i = 0; i < radialSegments; i++)
            {
                for (int j = 0; j < tubeSegments; j++)
                {
                    int a = i * tubeCount + j;
                    int b = (i + 1) * tubeCount + j;
                    int c = (i + 1) * tubeCount + j + 1;
                    int d = i * tubeCount + j + 1;
                    tris[t++] = a; tris[t++] = b; tris[t++] = c;
                    tris[t++] = a; tris[t++] = c; tris[t++] = d;
                }
            }
            Mesh mesh = new Mesh();
            mesh.name = "JumpGateTorus";
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.triangles = tris;
            return mesh;
        }

        internal static Mesh BuildDiscMesh(float radius, int segments)
        {
            Vector3[] verts = new Vector3[segments + 1];
            Vector3[] norms = new Vector3[segments + 1];
            // 2026-12-05 (build #152 — jumpgate images as gate
            // visuals): planar UVs, so a texture can be sampled on
            // the disc. The disc samples the CENTRE SQUARE of the
            // 16:9 gate image (u 0.21875–0.78125, v 0–1 — the centre
            // 2160 of 3840 px), so the picture keeps its aspect on
            // the round disc instead of squashing: the energy disc
            // in the middle of the picture fills the opening, and
            // the ring arcs at the picture's left/right edges land
            // just inside the torus. Centre (0.5, 0.5); rim maps
            // the circle onto that square. A colour-only disc is
            // unaffected (no texture samples the UVs).
            Vector2[] uvs = new Vector2[segments + 1];
            uvs[0] = new Vector2(0.5f, 0.5f);
            int[] tris = new int[segments * 3];
            verts[0] = Vector3.zero;
            norms[0] = Vector3.forward;
            for (int i = 0; i < segments; i++)
            {
                float a = (float)i / segments * Mathf.PI * 2f;
                verts[i + 1] = new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
                norms[i + 1] = Vector3.forward;
                uvs[i + 1] = new Vector2(0.5f + 0.28125f * Mathf.Cos(a), 0.5f + 0.5f * Mathf.Sin(a));
                int t = i * 3;
                tris[t] = 0;
                tris[t + 1] = i + 1;
                tris[t + 2] = (i + 1) % segments + 1;
            }
            Mesh mesh = new Mesh();
            mesh.name = "JumpGateDisc";
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            return mesh;
        }

        /// <summary>
        /// Fresh transparent URP Unlit material (own instance — the
        /// caller may mutate the alpha, so it must NOT come from the
        /// shared WorldMaterials cache). Same recipe as
        /// WorldMaterials.GetTransparentUnlit.
        /// </summary>
        public static Material MakeTransparentUnlit(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }
            if (shader == null)
            {
                return null;
            }
            Material mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            mat.SetFloat("_ZWrite", 0f);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return mat;
        }

        // --- jumpgate disc images (build #152) ---
        //
        // The seven jumpgate renders (Resources/JumpGates/) are the
        // in-game space jumpgate visuals: each world's image is the
        // energy disc of every gate standing in that world. The
        // texture is looked up by the world the gate stands in, so
        // 2026-12-08 (build #260): all two-hundred-ten BuildGate
        // rings (14 ground + 14 return + 182 inter-world) take
        // their picture from the one call in
        // BuildGate, and the mine return discs take theirs from
        // MineGateway. The torus, beacons, trigger, portal hold
        // and travel are untouched — visuals only.
        // 2026-12-08 (build #264): two-hundred-forty BuildGate
        // rings now (15 ground + 15 return + 210 inter-world).
        // 2026-12-08 (build #266): two-hundred-seventy-two
        // BuildGate rings now (16 ground + 16 return + 240
        // inter-world).
        //
        // A textured disc pulses near-opaque (0.81–0.95 alpha) so
        // the picture reads: the old faint pulse (0.08–0.32) would
        // wash it out to a ghost. Its colour is white, so the
        // picture shows true — the picture itself carries the
        // world's colour (blue / green / pink / rust / blue /
        // yellow / red). A missing texture
        // falls back to the plain coloured disc with the old pulse.

        public const float TexturedDiscBaseAlpha = 0.88f;
        public const float TexturedDiscPulseAmp = 0.07f;

        private static Texture2D s_discTexTerran;
        private static Texture2D s_discTexVossk;
        private static Texture2D s_discTexVoid;
        private static Texture2D s_discTexMars;
        private static Texture2D s_discTexNivelian;
        private static Texture2D s_discTexMidorian;
        private static Texture2D s_discTexPirate;
        // 2026-12-08 (build #260): the seven new worlds'
        // discs (JumpGateDiscOctopod / Grey / Bobolian / Ceti /
        // Leonid / Occular / OldOnes — the #260 4k images,
        // staged as Resources by the asset step; a missing
        // texture falls back to the plain disc).
        private static Texture2D s_discTexOctopod;
        private static Texture2D s_discTexGrey;
        private static Texture2D s_discTexBobolian;
        private static Texture2D s_discTexCeti;
        private static Texture2D s_discTexLeonid;
        private static Texture2D s_discTexOccular;
        private static Texture2D s_discTexOldOnes;
        // 2026-12-08 (build #264): the Kaamo disc
        // (JumpGateDiscKaamo — the #264 4k image, staged as
        // Resources by the asset step; a missing texture falls
        // back to the plain disc).
        private static Texture2D s_discTexKaamo;
        // 2026-12-08 (build #266): the Water disc
        // (JumpGateDiscWater — the #266 4k image, staged as
        // Resources by the asset step; a missing texture falls
        // back to the plain disc).
        private static Texture2D s_discTexWater;
        private static bool s_discTexTriedTerran;
        private static bool s_discTexTriedVossk;
        private static bool s_discTexTriedVoid;
        private static bool s_discTexTriedMars;
        private static bool s_discTexTriedNivelian;
        private static bool s_discTexTriedMidorian;
        private static bool s_discTexTriedPirate;
        private static bool s_discTexTriedOctopod;
        private static bool s_discTexTriedGrey;
        private static bool s_discTexTriedBobolian;
        private static bool s_discTexTriedCeti;
        private static bool s_discTexTriedLeonid;
        private static bool s_discTexTriedOccular;
        private static bool s_discTexTriedOldOnes;
        private static bool s_discTexTriedKaamo;
        private static bool s_discTexTriedWater;

        /// <summary>
        /// The world's jumpgate image, loaded once from Resources
        /// and cached. Null when the file is missing — the caller
        /// falls back to the plain disc. A failed load is tried
        /// only once (a missing Resources asset logs an error per
        /// load, and ten gates would spam it).
        /// </summary>
        public static Texture2D GetGateDiscTexture(WorldId world)
        {
            if (world == WorldId.Vossk)
            {
                if (!s_discTexTriedVossk)
                {
                    s_discTexVossk = Resources.Load<Texture2D>("JumpGates/JumpGateDiscVossk");
                    s_discTexTriedVossk = true;
                }
                return s_discTexVossk;
            }
            if (world == WorldId.Void)
            {
                if (!s_discTexTriedVoid)
                {
                    s_discTexVoid = Resources.Load<Texture2D>("JumpGates/JumpGateDiscVoid");
                    s_discTexTriedVoid = true;
                }
                return s_discTexVoid;
            }
            // 2026-12-06 (build #197, Jesse — the Mars jumpgate
            // image on the Mars gates): Mars had no branch, so
            // it fell through to the Terran image — the #195
            // agent flagged it. The Mars image is staged as
            // JumpGateDiscMars.png, same pattern as the other
            // three worlds.
            if (world == WorldId.Mars)
            {
                if (!s_discTexTriedMars)
                {
                    s_discTexMars = Resources.Load<Texture2D>("JumpGates/JumpGateDiscMars");
                    s_discTexTriedMars = true;
                }
                return s_discTexMars;
            }
            // 2026-12-08 (build #257): the new worlds'
            // discs (JumpGateDiscNivelian / Midorian / Pirate)
            // load the same way; a missing texture returns null
            // and the caller falls back to the plain disc.
            if (world == WorldId.Nivelian)
            {
                if (!s_discTexTriedNivelian)
                {
                    s_discTexNivelian = Resources.Load<Texture2D>("JumpGates/JumpGateDiscNivelian");
                    s_discTexTriedNivelian = true;
                }
                return s_discTexNivelian;
            }
            if (world == WorldId.Midorian)
            {
                if (!s_discTexTriedMidorian)
                {
                    s_discTexMidorian = Resources.Load<Texture2D>("JumpGates/JumpGateDiscMidorian");
                    s_discTexTriedMidorian = true;
                }
                return s_discTexMidorian;
            }
            if (world == WorldId.Pirate)
            {
                if (!s_discTexTriedPirate)
                {
                    s_discTexPirate = Resources.Load<Texture2D>("JumpGates/JumpGateDiscPirate");
                    s_discTexTriedPirate = true;
                }
                return s_discTexPirate;
            }
            // 2026-12-08 (build #260): the seven new worlds'
            // discs, same shape as Pirate above.
            if (world == WorldId.Octopod)
            {
                if (!s_discTexTriedOctopod)
                {
                    s_discTexOctopod = Resources.Load<Texture2D>("JumpGates/JumpGateDiscOctopod");
                    s_discTexTriedOctopod = true;
                }
                return s_discTexOctopod;
            }
            if (world == WorldId.Grey)
            {
                if (!s_discTexTriedGrey)
                {
                    s_discTexGrey = Resources.Load<Texture2D>("JumpGates/JumpGateDiscGrey");
                    s_discTexTriedGrey = true;
                }
                return s_discTexGrey;
            }
            if (world == WorldId.Bobolian)
            {
                if (!s_discTexTriedBobolian)
                {
                    s_discTexBobolian = Resources.Load<Texture2D>("JumpGates/JumpGateDiscBobolian");
                    s_discTexTriedBobolian = true;
                }
                return s_discTexBobolian;
            }
            if (world == WorldId.Ceti)
            {
                if (!s_discTexTriedCeti)
                {
                    s_discTexCeti = Resources.Load<Texture2D>("JumpGates/JumpGateDiscCeti");
                    s_discTexTriedCeti = true;
                }
                return s_discTexCeti;
            }
            if (world == WorldId.Leonid)
            {
                if (!s_discTexTriedLeonid)
                {
                    s_discTexLeonid = Resources.Load<Texture2D>("JumpGates/JumpGateDiscLeonid");
                    s_discTexTriedLeonid = true;
                }
                return s_discTexLeonid;
            }
            if (world == WorldId.Occular)
            {
                if (!s_discTexTriedOccular)
                {
                    s_discTexOccular = Resources.Load<Texture2D>("JumpGates/JumpGateDiscOccular");
                    s_discTexTriedOccular = true;
                }
                return s_discTexOccular;
            }
            if (world == WorldId.OldOnes)
            {
                if (!s_discTexTriedOldOnes)
                {
                    s_discTexOldOnes = Resources.Load<Texture2D>("JumpGates/JumpGateDiscOldOnes");
                    s_discTexTriedOldOnes = true;
                }
                return s_discTexOldOnes;
            }
            // 2026-12-08 (build #264): the Kaamo disc, same
            // shape as Old Ones above.
            if (world == WorldId.Kaamo)
            {
                if (!s_discTexTriedKaamo)
                {
                    s_discTexKaamo = Resources.Load<Texture2D>("JumpGates/JumpGateDiscKaamo");
                    s_discTexTriedKaamo = true;
                }
                return s_discTexKaamo;
            }
            // 2026-12-08 (build #266): the Water disc, same
            // shape as Kaamo above.
            if (world == WorldId.Water)
            {
                if (!s_discTexTriedWater)
                {
                    s_discTexWater = Resources.Load<Texture2D>("JumpGates/JumpGateDiscWater");
                    s_discTexTriedWater = true;
                }
                return s_discTexWater;
            }
            // 2026-12-09 (build #307): the four copies reuse
            // their SOURCE world's disc (spec §8 #14 — no new
            // art in this build). Resolution confirmed: this
            // per-world if-chain loads
            // Resources/JumpGates/JumpGateDisc<World>, with a
            // plain-disc fallback when the texture is missing —
            // so no JumpGateDiscVossk2 / Nivelian2 / Midorian2 /
            // Pirate2 files are staged, and the copies show
            // their source theme's gate image.
            if (world == WorldId.Vossk2)
            {
                return GetGateDiscTexture(WorldId.Vossk);
            }
            if (world == WorldId.Nivelian2)
            {
                return GetGateDiscTexture(WorldId.Nivelian);
            }
            if (world == WorldId.Midorian2)
            {
                return GetGateDiscTexture(WorldId.Midorian);
            }
            if (world == WorldId.Pirate2)
            {
                return GetGateDiscTexture(WorldId.Pirate);
            }
            // 2026-12-12 (build #377 — Sol planet worlds):
            // each planet reuses a distinct existing world's
            // texture (no new art in this build), matching its
            // station mesh: Mercury Grey, Venus Midorian,
            // Jupiter Bobolian, Saturn Leonid, Uranus
            // Nivelian, Neptune Ceti, Pluto Occular.
            if (world == WorldId.Mercury)
            {
                return GetGateDiscTexture(WorldId.Grey);
            }
            if (world == WorldId.Venus)
            {
                return GetGateDiscTexture(WorldId.Midorian);
            }
            if (world == WorldId.Jupiter)
            {
                return GetGateDiscTexture(WorldId.Bobolian);
            }
            if (world == WorldId.Saturn)
            {
                return GetGateDiscTexture(WorldId.Leonid);
            }
            if (world == WorldId.Uranus)
            {
                return GetGateDiscTexture(WorldId.Nivelian);
            }
            if (world == WorldId.Neptune)
            {
                return GetGateDiscTexture(WorldId.Ceti);
            }
            if (world == WorldId.Pluto)
            {
                return GetGateDiscTexture(WorldId.Occular);
            }
            // 2026-12-15 (build #390 / v382 — Dune system):
            // each Dune world reuses its station-source world's
            // disc (Sol pattern; source is never Kaamo).
            if (WorldData.IsGenericPlanetWorld(world))
            {
                // v669 (Jesse: Valkyrie stuck on Space - Gates):
                // Valkyrie is its own station source (its own
                // battlestation mesh), so recursing on the
                // source world here called this method with
                // Valkyrie forever - infinite recursion, the
                // loading screen never moved past Gates. When
                // the source is the world itself, fall through
                // to the Terran disc/emblem below (Valkyrie's
                // station kind is Terran-type).
                WorldId sourceWorld =
                    StationMaterials.DuneStationSourceWorldFor(world);
                if (sourceWorld != world)
                {
                    return GetGateDiscTexture(sourceWorld);
                }
            }
            if (!s_discTexTriedTerran)
            {
                s_discTexTerran = Resources.Load<Texture2D>("JumpGates/JumpGateDiscTerran");
                s_discTexTriedTerran = true;
            }
            return s_discTexTerran;
        }

        /// <summary>
        /// Puts the world's jumpgate image on a gate disc. Returns
        /// true when a texture was set (the disc then pulses
        /// near-opaque); false leaves the plain coloured disc
        /// untouched. The initial colour is set here too, so the
        /// first frame already shows the picture.
        /// </summary>
        public static bool ApplyGateDiscTexture(Material discMat, WorldId world)
        {
            if (discMat == null)
            {
                return false;
            }
            Texture2D tex = GetGateDiscTexture(world);
            if (tex == null)
            {
                return false;
            }
            discMat.SetTexture("_BaseMap", tex);
            discMat.SetColor("_BaseColor", new Color(1f, 1f, 1f, TexturedDiscBaseAlpha));
            return true;
        }

        /// <summary>
        /// The disc pulse for every gate disc in the game (ground
        /// gates here, return / inter-world gates in
        /// SpaceEnvironment, mine return discs in MineGateway).
        /// Textured discs pulse near-opaque in white so the picture
        /// reads true; plain discs keep their old faint pulse in
        /// the world's disc colour, with the caller's own base /
        /// amplitude (the mine discs pulse 0.22 / 0.10, the space
        /// and ground gates 0.20 / 0.12 — identical to before).
        /// </summary>
        public static void PulseGateDisc(Material discMat, WorldId world, float time, float phase, float plainBase = 0.20f, float plainAmp = 0.12f)
        {
            if (discMat == null)
            {
                return;
            }
            if (discMat.GetTexture("_BaseMap") != null)
            {
                float a = TexturedDiscBaseAlpha + TexturedDiscPulseAmp * Mathf.Sin(time * 1.6f + phase);
                discMat.SetColor("_BaseColor", new Color(1f, 1f, 1f, a));
            }
            else
            {
                float a = plainBase + plainAmp * Mathf.Sin(time * 1.6f + phase);
                discMat.SetColor("_BaseColor", GateDiscColorFor(world, a));
            }
        }

        // --- jump gate glow (build #195) ---
        //
        // One additive halo quad per gate, built by BuildGate and
        // pulsed by Update. The halo is a radial annulus: bright
        // at the 18 m ring, transparent over the disc image's
        // centre and fading out past the ring, so the glow hugs
        // the rim and never washes out the picture or the plaque.
        // The quad is billboarded to the camera (a static quad in
        // the gate plane would vanish edge-on, and the gates are
        // navigation landmarks that must read from every angle).
        // The colour is the gate's own colour — GateDiscColor for
        // the world the gate stands in — and only the alpha
        // pulses, so the hue never drifts.

        private static Texture2D s_glowTexture;

        /// <summary>
        /// The glow halo texture, generated once and shared by
        /// every gate (only the material colour differs per
        /// world): white, alpha = the annulus profile in
        /// GlowTextureAlpha. Mipmapped + bilinear so the halo
        /// stays soft at range instead of shimmering.
        /// </summary>
        public static Texture2D GetGlowTexture()
        {
            if (s_glowTexture != null)
            {
                return s_glowTexture;
            }
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size - 0.5f;
                    float dy = (y + 0.5f) / size - 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    px[y * size + x] = new Color(1f, 1f, 1f, GlowTextureAlpha(d));
                }
            }
            tex.SetPixels(px);
            tex.Apply(true, false);
            s_glowTexture = tex;
            return tex;
        }

        /// <summary>
        /// The halo's radial profile (d = distance from the quad
        /// centre in UV units; 0.5 = the quad edge = 27 m, so
        /// d 0.333 is the 18 m ring): transparent inside 8.1 m
        /// (the disc image's centre is never touched), full
        /// strength across the rim band 15.1–21.6 m, fading to
        /// transparent at the 27 m edge.
        /// </summary>
        internal static float GlowTextureAlpha(float d)
        {
            return Mathf.SmoothStep(0.15f, 0.28f, d)
                * (1f - Mathf.SmoothStep(0.40f, 0.50f, d));
        }

        /// <summary>
        /// Fresh additive URP Unlit material for a gate glow (own
        /// instance — Update mutates the alpha every frame, so it
        /// must NOT come from the shared WorldMaterials cache).
        /// Additive (SrcAlpha / One) so the halo brightens what
        /// is behind it without ever hiding it; ZWrite off,
        /// depth test on (the opaque plaque occludes it); drawn
        /// one queue step after the disc so the order is fixed.
        /// </summary>
        public static Material MakeAdditiveGlow(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }
            if (shader == null)
            {
                return null;
            }
            Material mat = new Material(shader);
            mat.SetTexture("_BaseMap", GetGlowTexture());
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_ZWrite", 0);
            mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 1;
            return mat;
        }

        /// <summary>
        /// The glow's pulse: a 2.4 s sine, alpha 0.10 (dim) to
        /// 0.50 (bright) around the 0.30 base. Same phase
        /// convention as the disc pulse (ground 0, space 1.3).
        /// </summary>
        public static float GateGlowAlpha(float time, float phase)
        {
            return GateGlowBaseAlpha + GateGlowPulseAmp * Mathf.Sin(time * GateGlowPulseSpeed + phase);
        }

        /// <summary>
        /// Pulses every registered gate glow: the material alpha
        /// from GateGlowAlpha (the RGB stays the gate's own colour
        /// from GateDiscColor) and the quad billboarded to face
        /// the main camera, so the halo reads from every angle.
        /// Dead entries (a destroyed gate) are pruned.
        /// </summary>
        private static void PulseGateGlows(float time)
        {
            Camera cam = Camera.main;
            for (int i = s_glowEntries.Count - 1; i >= 0; i--)
            {
                GlowEntry e = s_glowEntries[i];
                if (e.transform == null || e.material == null)
                {
                    s_glowEntries.RemoveAt(i);
                    continue;
                }
                // Build #512 / v504: every built world's gates
                // register a glow here and all of them pulsed
                // (SetColor + billboard LookRotation) every
                // frame forever, however far away — hundreds of
                // gates after a jumpgate tour. A glow is a few
                // metres across; past 3 km it is sub-pixel, so
                // far glows skip the per-frame work entirely.
                if (cam != null)
                {
                    Vector3 toCam = cam.transform.position - e.transform.position;
                    if (toCam.sqrMagnitude > 3000f * 3000f)
                    {
                        continue;
                    }
                    e.material.SetColor("_BaseColor",
                        GateDiscColorFor(e.world, GateGlowAlpha(time, e.phase)));
                    if (toCam.sqrMagnitude > 0.01f)
                    {
                        e.transform.rotation = Quaternion.LookRotation(toCam);
                    }
                }
                else
                {
                    e.material.SetColor("_BaseColor",
                        GateDiscColorFor(e.world, GateGlowAlpha(time, e.phase)));
                }
            }
        }

        // --- jumpgate emblem plaque (build #153, re-mounted build #154, ring restored build #196) ---
        //
        // The disc texture samples only the centre square of the
        // 16:9 gate image, so the faction emblem plaque at the top
        // of the picture never appears on the in-game disc. The
        // plaque puts the emblem above the gate: a small quad
        // textured with a crop of the emblem region from the same
        // image (Resources/JumpGates/JumpGateEmblem… — Jesse's
        // own emblem art, cropped from the gate renders, not a
        // download). One plaque per BuildGate gate, per-world like
        // 2026-12-08 (build #260): the disc texture, so all
        // two-hundred-ten gates carry their world's
        // emblem.
        //
        // PLACEMENT (build #153, ring restored build #196): the
        // quad is 5 x 3 m (the plaque art is ~1.65:1), centred at
        // local (0, 21, +/-3.2) — astride the top of the torus
        // (ring radius 18 m + tube 3 m = 21 m), z = 3.2 m just
        // clear of the tube surface (tube 3 m + 0.2 m), so the
        // plaque reads as a crest badge on the gate face, 2.5 m
        // above the disc's top edge (disc radius 17 m). Build
        // #154 had re-described it as a floating sign when the
        // ring was removed; the spot never moved, and with the
        // ring back it is the original mount again. Mounting it
        // ON the disc's top edge instead would cover part of the
        // disc image and put an opaque quad in the disc plane.
        // Two quads, back to back: the front one faces the
        // approach (+Z, upright and unmirrored); the back one is
        // rotated 180 deg about Y, so the emblem reads upright
        // and unmirrored from behind too (the disc mirrors from
        // behind; the emblem must not). The material is opaque
        // URP Unlit — readable in the dark of space, and the
        // crop's own dark panel is the background, so no
        // transparency is needed.
        //
        // NOT on the mine return discs: they are 2.85 m radius
        // discs built directly in MineGateway, not BuildGate
        // rings — a 5 m plaque would swallow them, and they sit
        // inside the mine, not on a space gate. Stunt gates keep
        // their own private BuildGate (stunt checkpoints, not
        // jump gates) and get no plaque either.

        public const float GateEmblemPlaqueWidth = 5f;
        public const float GateEmblemPlaqueHeight = 3f;
        public const float GateEmblemPlaqueZ = GateTubeRadius + 0.2f;

        private static Texture2D s_emblemTexTerran;
        private static Texture2D s_emblemTexVossk;
        private static Texture2D s_emblemTexVoid;
        private static Texture2D s_emblemTexMars;
        private static Texture2D s_emblemTexNivelian;
        private static Texture2D s_emblemTexMidorian;
        private static Texture2D s_emblemTexPirate;
        // 2026-12-08 (build #260): the seven new worlds'
        // emblems (JumpGateEmblemOctopod / Grey / Bobolian /
        // Ceti / Leonid / Occular / OldOnes — the #260 emblem
        // crops, staged as Resources by the asset step; a
        // missing texture means no plaque, never a broken gate).
        private static Texture2D s_emblemTexOctopod;
        private static Texture2D s_emblemTexGrey;
        private static Texture2D s_emblemTexBobolian;
        private static Texture2D s_emblemTexCeti;
        private static Texture2D s_emblemTexLeonid;
        private static Texture2D s_emblemTexOccular;
        private static Texture2D s_emblemTexOldOnes;
        // 2026-12-08 (build #264): the Kaamo emblem
        // (JumpGateEmblemKaamo — the #264 emblem crop, staged
        // as Resources by the asset step; a missing texture
        // means no plaque, never a broken gate).
        private static Texture2D s_emblemTexKaamo;
        // 2026-12-08 (build #266): the Water emblem
        // (JumpGateEmblemWater — the #266 emblem crop, staged
        // as Resources by the asset step; a missing texture
        // means no plaque, never a broken gate).
        private static Texture2D s_emblemTexWater;
        private static bool s_emblemTexTriedTerran;
        private static bool s_emblemTexTriedVossk;
        private static bool s_emblemTexTriedVoid;
        private static bool s_emblemTexTriedMars;
        private static bool s_emblemTexTriedNivelian;
        private static bool s_emblemTexTriedMidorian;
        private static bool s_emblemTexTriedPirate;
        private static bool s_emblemTexTriedOctopod;
        private static bool s_emblemTexTriedGrey;
        private static bool s_emblemTexTriedBobolian;
        private static bool s_emblemTexTriedCeti;
        private static bool s_emblemTexTriedLeonid;
        private static bool s_emblemTexTriedOccular;
        private static bool s_emblemTexTriedOldOnes;
        private static bool s_emblemTexTriedKaamo;
        private static bool s_emblemTexTriedWater;

        /// <summary>
        /// The world's emblem crop, loaded once from Resources
        /// and cached. Null when the file is missing — the caller
        /// builds no plaque. A failed load is tried only once
        /// (same guard as the disc texture).
        /// </summary>
        public static Texture2D GetGateEmblemTexture(WorldId world)
        {
            if (world == WorldId.Vossk)
            {
                if (!s_emblemTexTriedVossk)
                {
                    s_emblemTexVossk = Resources.Load<Texture2D>("JumpGates/JumpGateEmblemVossk");
                    s_emblemTexTriedVossk = true;
                }
                return s_emblemTexVossk;
            }
            if (world == WorldId.Void)
            {
                if (!s_emblemTexTriedVoid)
                {
                    s_emblemTexVoid = Resources.Load<Texture2D>("JumpGates/JumpGateEmblemVoid");
                    s_emblemTexTriedVoid = true;
                }
                return s_emblemTexVoid;
            }
            // 2026-12-06 (build #197, Jesse — the Mars jumpgate
            // image on the Mars gates): Mars had no branch, so
            // it fell through to the Terran emblem. The Mars
            // emblem crop (350x214, the flame-diamond plaque at
            // the top of the Mars image) is staged as
            // JumpGateEmblemMars.png, same pattern as the other
            // three worlds.
            if (world == WorldId.Mars)
            {
                if (!s_emblemTexTriedMars)
                {
                    s_emblemTexMars = Resources.Load<Texture2D>("JumpGates/JumpGateEmblemMars");
                    s_emblemTexTriedMars = true;
                }
                return s_emblemTexMars;
            }
            // 2026-12-08 (build #257): the new worlds'
            // emblems load the same way; a missing texture means
            // no plaque — never a broken gate.
            if (world == WorldId.Nivelian)
            {
                if (!s_emblemTexTriedNivelian)
                {
                    s_emblemTexNivelian = Resources.Load<Texture2D>("JumpGates/JumpGateEmblemNivelian");
                    s_emblemTexTriedNivelian = true;
                }
                return s_emblemTexNivelian;
            }
            if (world == WorldId.Midorian)
            {
                if (!s_emblemTexTriedMidorian)
                {
                    s_emblemTexMidorian = Resources.Load<Texture2D>("JumpGates/JumpGateEmblemMidorian");
                    s_emblemTexTriedMidorian = true;
                }
                return s_emblemTexMidorian;
            }
            if (world == WorldId.Pirate)
            {
                if (!s_emblemTexTriedPirate)
                {
                    s_emblemTexPirate = Resources.Load<Texture2D>("JumpGates/JumpGateEmblemPirate");
                    s_emblemTexTriedPirate = true;
                }
                return s_emblemTexPirate;
            }
            // 2026-12-08 (build #260): the seven new worlds'
            // emblems, same shape as Pirate above.
            if (world == WorldId.Octopod)
            {
                if (!s_emblemTexTriedOctopod)
                {
                    s_emblemTexOctopod = Resources.Load<Texture2D>("JumpGates/JumpGateEmblemOctopod");
                    s_emblemTexTriedOctopod = true;
                }
                return s_emblemTexOctopod;
            }
            if (world == WorldId.Grey)
            {
                if (!s_emblemTexTriedGrey)
                {
                    s_emblemTexGrey = Resources.Load<Texture2D>("JumpGates/JumpGateEmblemGrey");
                    s_emblemTexTriedGrey = true;
                }
                return s_emblemTexGrey;
            }
            if (world == WorldId.Bobolian)
            {
                if (!s_emblemTexTriedBobolian)
                {
                    s_emblemTexBobolian = Resources.Load<Texture2D>("JumpGates/JumpGateEmblemBobolian");
                    s_emblemTexTriedBobolian = true;
                }
                return s_emblemTexBobolian;
            }
            if (world == WorldId.Ceti)
            {
                if (!s_emblemTexTriedCeti)
                {
                    s_emblemTexCeti = Resources.Load<Texture2D>("JumpGates/JumpGateEmblemCeti");
                    s_emblemTexTriedCeti = true;
                }
                return s_emblemTexCeti;
            }
            if (world == WorldId.Leonid)
            {
                if (!s_emblemTexTriedLeonid)
                {
                    s_emblemTexLeonid = Resources.Load<Texture2D>("JumpGates/JumpGateEmblemLeonid");
                    s_emblemTexTriedLeonid = true;
                }
                return s_emblemTexLeonid;
            }
            if (world == WorldId.Occular)
            {
                if (!s_emblemTexTriedOccular)
                {
                    s_emblemTexOccular = Resources.Load<Texture2D>("JumpGates/JumpGateEmblemOccular");
                    s_emblemTexTriedOccular = true;
                }
                return s_emblemTexOccular;
            }
            if (world == WorldId.OldOnes)
            {
                if (!s_emblemTexTriedOldOnes)
                {
                    s_emblemTexOldOnes = Resources.Load<Texture2D>("JumpGates/JumpGateEmblemOldOnes");
                    s_emblemTexTriedOldOnes = true;
                }
                return s_emblemTexOldOnes;
            }
            // 2026-12-08 (build #264): the Kaamo emblem, same
            // shape as Old Ones above.
            if (world == WorldId.Kaamo)
            {
                if (!s_emblemTexTriedKaamo)
                {
                    s_emblemTexKaamo = Resources.Load<Texture2D>("JumpGates/JumpGateEmblemKaamo");
                    s_emblemTexTriedKaamo = true;
                }
                return s_emblemTexKaamo;
            }
            // 2026-12-08 (build #266): the Water emblem, same
            // shape as Kaamo above.
            if (world == WorldId.Water)
            {
                if (!s_emblemTexTriedWater)
                {
                    s_emblemTexWater = Resources.Load<Texture2D>("JumpGates/JumpGateEmblemWater");
                    s_emblemTexTriedWater = true;
                }
                return s_emblemTexWater;
            }
            // 2026-12-09 (build #307): the four copies reuse
            // their SOURCE world's emblem (spec §8 #14 — no new
            // art in this build), same shape as the disc reuse
            // above; no JumpGateEmblemVossk2 / Nivelian2 /
            // Midorian2 / Pirate2 files are staged.
            if (world == WorldId.Vossk2)
            {
                return GetGateEmblemTexture(WorldId.Vossk);
            }
            if (world == WorldId.Nivelian2)
            {
                return GetGateEmblemTexture(WorldId.Nivelian);
            }
            if (world == WorldId.Midorian2)
            {
                return GetGateEmblemTexture(WorldId.Midorian);
            }
            if (world == WorldId.Pirate2)
            {
                return GetGateEmblemTexture(WorldId.Pirate);
            }
            // 2026-12-12 (build #377 — Sol planet worlds):
            // each planet reuses a distinct existing world's
            // texture (no new art in this build), matching its
            // station mesh: Mercury Grey, Venus Midorian,
            // Jupiter Bobolian, Saturn Leonid, Uranus
            // Nivelian, Neptune Ceti, Pluto Occular.
            if (world == WorldId.Mercury)
            {
                return GetGateEmblemTexture(WorldId.Grey);
            }
            if (world == WorldId.Venus)
            {
                return GetGateEmblemTexture(WorldId.Midorian);
            }
            if (world == WorldId.Jupiter)
            {
                return GetGateEmblemTexture(WorldId.Bobolian);
            }
            if (world == WorldId.Saturn)
            {
                return GetGateEmblemTexture(WorldId.Leonid);
            }
            if (world == WorldId.Uranus)
            {
                return GetGateEmblemTexture(WorldId.Nivelian);
            }
            if (world == WorldId.Neptune)
            {
                return GetGateEmblemTexture(WorldId.Ceti);
            }
            if (world == WorldId.Pluto)
            {
                return GetGateEmblemTexture(WorldId.Occular);
            }
            // 2026-12-15 (build #390 / v382 — Dune system):
            // each Dune world reuses its station-source world's
            // emblem (Sol pattern; source is never Kaamo).
            if (WorldData.IsGenericPlanetWorld(world))
            {
                // v669 (Jesse: Valkyrie stuck on Space - Gates):
                // Valkyrie is its own station source (its own
                // battlestation mesh), so recursing on the
                // source world here called this method with
                // Valkyrie forever - infinite recursion, the
                // loading screen never moved past Gates. When
                // the source is the world itself, fall through
                // to the Terran disc/emblem below (Valkyrie's
                // station kind is Terran-type).
                WorldId sourceWorld =
                    StationMaterials.DuneStationSourceWorldFor(world);
                if (sourceWorld != world)
                {
                    return GetGateEmblemTexture(sourceWorld);
                }
            }
            if (!s_emblemTexTriedTerran)
            {
                s_emblemTexTerran = Resources.Load<Texture2D>("JumpGates/JumpGateEmblemTerran");
                s_emblemTexTriedTerran = true;
            }
            return s_emblemTexTerran;
        }

        /// <summary>
        /// Fresh opaque URP Unlit material for the emblem plaque
        /// (own instance). Unlit so the emblem stays readable in
        /// the dark of space; opaque because the crop's dark panel
        /// is its own background. Falls back to URP Lit when
        /// Unlit is missing, same as MakeTransparentUnlit.
        /// </summary>
        public static Material MakeUnlitOpaque(Texture2D tex)
        {
            if (tex == null)
            {
                return null;
            }
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }
            if (shader == null)
            {
                return null;
            }
            Material mat = new Material(shader);
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Surface", 0f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            mat.SetInt("_ZWrite", 1);
            mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Back);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
            return mat;
        }

        /// <summary>
        /// A 1x1 quad in the XY plane, normal +Z, UVs 0..1 — the
        /// plaque GameObject scales it to the plaque size.
        /// </summary>
        internal static Mesh BuildPlaqueMesh()
        {
            Mesh mesh = new Mesh();
            mesh.name = "JumpGateEmblemPlaque";
            mesh.vertices = new Vector3[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f),
            };
            mesh.normals = new Vector3[]
            {
                Vector3.forward, Vector3.forward,
                Vector3.forward, Vector3.forward,
            };
            mesh.uv = new Vector2[]
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 1f), new Vector2(0f, 1f),
            };
            mesh.triangles = new int[] { 0, 1, 2, 0, 2, 3 };
            return mesh;
        }

        /// <summary>
        /// Mounts the world's emblem plaque on a gate ring: two
        /// quads back to back at the top of the torus, front
        /// facing the approach, back rotated 180 deg about Y so
        /// the emblem reads upright from behind too. No-ops when
        /// the emblem texture (or shader) is missing — the gate
        /// keeps working, it just has no plaque.
        /// </summary>
        private static void BuildEmblemPlaque(GameObject root, WorldId world)
        {
            Texture2D tex = GetGateEmblemTexture(world);
            if (tex == null)
            {
                return;
            }
            Material mat = MakeUnlitOpaque(tex);
            if (mat == null)
            {
                return;
            }
            Mesh quad = BuildPlaqueMesh();
            float plaqueY = GateRingRadius + GateTubeRadius;
            GameObject front = new GameObject("EmblemPlaque");
            front.transform.SetParent(root.transform, false);
            front.transform.localPosition = new Vector3(0f, plaqueY, GateEmblemPlaqueZ);
            front.transform.localScale = new Vector3(GateEmblemPlaqueWidth, GateEmblemPlaqueHeight, 1f);
            MeshFilter ff = front.AddComponent<MeshFilter>();
            ff.sharedMesh = quad;
            MeshRenderer fr = front.AddComponent<MeshRenderer>();
            fr.sharedMaterial = mat;
            GameObject back = new GameObject("EmblemPlaqueBack");
            back.transform.SetParent(root.transform, false);
            back.transform.localPosition = new Vector3(0f, plaqueY, -GateEmblemPlaqueZ);
            back.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            back.transform.localScale = new Vector3(GateEmblemPlaqueWidth, GateEmblemPlaqueHeight, 1f);
            MeshFilter bf = back.AddComponent<MeshFilter>();
            bf.sharedMesh = quad;
            MeshRenderer br = back.AddComponent<MeshRenderer>();
            br.sharedMaterial = mat;
        }

        /// <summary>
        /// Same emblem plaque as BuildEmblemPlaque, at the caller's
        /// spot instead of the space-gate spot: front + back quads,
        /// 5 x 3 m, centred at (0, plaqueCentreY, +/-plaqueZ) in the
        /// root's local space. The stunt gates use it (build #154):
        /// their 12 m ring is smaller, so the plaque straddles the
        /// disc's top edge rather than floating above it. Kept as a
        /// separate method (same quad construction, duplicated)
        /// because the #153 method's exact lines are pinned by the
        /// build153 verifier — a shared core would churn them.
        /// </summary>
        internal static void BuildEmblemPlaqueAt(GameObject root, WorldId world, float plaqueCentreY, float plaqueZ)
        {
            Texture2D tex = GetGateEmblemTexture(world);
            if (tex == null)
            {
                return;
            }
            Material mat = MakeUnlitOpaque(tex);
            if (mat == null)
            {
                return;
            }
            Mesh quad = BuildPlaqueMesh();
            GameObject front = new GameObject("EmblemPlaque");
            front.transform.SetParent(root.transform, false);
            front.transform.localPosition = new Vector3(0f, plaqueCentreY, plaqueZ);
            front.transform.localScale = new Vector3(GateEmblemPlaqueWidth, GateEmblemPlaqueHeight, 1f);
            MeshFilter frontMf = front.AddComponent<MeshFilter>();
            frontMf.sharedMesh = quad;
            MeshRenderer frontMr = front.AddComponent<MeshRenderer>();
            frontMr.sharedMaterial = mat;

            GameObject back = new GameObject("EmblemPlaqueBack");
            back.transform.SetParent(root.transform, false);
            back.transform.localPosition = new Vector3(0f, plaqueCentreY, -plaqueZ);
            back.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            back.transform.localScale = new Vector3(GateEmblemPlaqueWidth, GateEmblemPlaqueHeight, 1f);
            MeshFilter backMf = back.AddComponent<MeshFilter>();
            backMf.sharedMesh = quad;
            MeshRenderer backMr = back.AddComponent<MeshRenderer>();
            backMr.sharedMaterial = mat;
        }
    }

    /// <summary>
    /// Trigger ring for a jump gate. Fires when the player's flying
    /// vehicle passes through the ring centre (sphere radius 14 m —
    /// the middle two-thirds of the 18 m opening).
    /// Build #393 (Jesse: City Destroyer "will not go into a
    /// planet"): this used to be a physics OnTriggerEnter sphere.
    /// The Destroyer's collider is 7,500 m across — in the 2,000 m
    /// space box it overlaps every ring at all times, so the one
    /// enter event was consumed while docked / on cooldown / during
    /// a planet approach and flying the centre through the ring
    /// never produced another. The ship CENTRE is now polled
    /// against the ring centre on an outside->inside edge: hull
    /// size is irrelevant, and a rejected edge (cooldown, approach,
    /// not flying) still requires an exit + re-entry, which keeps
    /// the 40 m arrival anti-bounce rule exactly as it was.
    /// </summary>
    public class JumpGateTrigger : MonoBehaviour
    {
        public bool IsReturnGate;

        // 2026-12-02 (galaxy map, build 20 — inter-world gate):
        // this ring is one end of the inter-world link. Its
        // direction comes from the ring itself (see below), not
        // from IsReturnGate/World.
        public bool IsInterWorldGate;

        // 2026-12-05 (build #145 — Void homeworld): the far end
        // of THIS ring's link — Terran ring → Vossk, Vossk west
        // ring → Terran, Vossk east ring → Void, Void ring →
        // Vossk. Set by BuildGate at build time; the trigger
        // passes it to RequestInterWorldJump. Default Terran
        // (the enum zero) is only a fallback for a ring built
        // without one — every inter-world BuildGate call passes
        // it explicitly.
        public WorldId InterWorldDestination;

        // 2026-12-02 (galaxy map, build 18 — Vossk copy): which
        // world's gate this is. Set by BuildGate at build time; the
        // jump lands the player at that world's arrival point.
        public WorldId World = WorldId.Terran;

        private JumpGateSystem system;
        // Build #393: centre-edge state (see class summary).
        private bool centreInside;
        private float nextRetryAt;
        private Vector3 prevCentre;
        private bool prevCentreValid;

        // Build #407: cached centre rides the origin shift.
        private void Awake()
        {
            WorldData.OnOriginShifted += OnOriginShifted407;
        }

        private void OnDestroy()
        {
            WorldData.OnOriginShifted -= OnOriginShifted407;
        }

        private void OnOriginShifted407(float deltaX)
        {
            prevCentre.x += deltaX;
        }
        private const float TriggerRadius = 14f;

        private void Update()
        {
            // Only this world's ring on the side it serves can
            // fire: return / inter-world rings in space, the
            // ground ring in the sky. Every other ring in the
            // scene (other worlds are 20 km+ away) skips the
            // distance test entirely.
            bool spaceRing = IsReturnGate || IsInterWorldGate;
            if (World != GameManager.CurrentWorld
                || JumpGateSystem.IsInSpace != spaceRing)
            {
                centreInside = false;
                prevCentreValid = false;
                return;
            }
            VehicleController vc = GameManager.Instance != null
                ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null)
            {
                centreInside = false;
                prevCentreValid = false;
                return;
            }
            Vector3 centre = vc.transform.position;
            bool inside = (centre - transform.position)
                .sqrMagnitude <= TriggerRadius * TriggerRadius;
            // Swept centre segment, so a fast ship or a laggy
            // frame cannot step clean over the 28 m sphere
            // between polls. A teleport-sized step (>100 m in a
            // frame) is a point test only — arrivals never
            // sweep-fire a ring they were placed beyond.
            bool crossed = inside;
            if (!crossed && prevCentreValid && !centreInside)
            {
                Vector3 step = centre - prevCentre;
                float stepSq = step.sqrMagnitude;
                if (stepSq > 0.0001f && stepSq <= 10000f)
                {
                    float t = Mathf.Clamp01(Vector3.Dot(
                        transform.position - prevCentre, step) / stepSq);
                    crossed = (prevCentre + step * t - transform.position)
                        .sqrMagnitude <= TriggerRadius * TriggerRadius;
                }
            }
            // Build #406: retry while held inside — an edge
            // rejected by cooldown/grace was consumed forever
            // when the autopilot held the ship at ring centre.
            bool entered = (crossed && !centreInside)
                || (inside && Time.time >= nextRetryAt);
            if (entered)
            {
                nextRetryAt = Time.time + 1f;
            }
            centreInside = inside;
            prevCentre = centre;
            prevCentreValid = true;
            if (!entered || !vc.IsFlying)
            {
                return;
            }
            if (system == null)
            {
                system = UnityEngine.Object
                    .FindFirstObjectByType<JumpGateSystem>();
                if (system == null)
                {
                    return;
                }
            }
            if (IsInterWorldGate)
            {
                // 2026-12-05 (build #145 — Void homeworld): the
                // destination is the ring's far end, not the
                // player's current world (Vossk has two rings).
                system.RequestInterWorldJump(InterWorldDestination);
                return;
            }
            system.RequestJump(IsReturnGate, World);
        }
    }
}
