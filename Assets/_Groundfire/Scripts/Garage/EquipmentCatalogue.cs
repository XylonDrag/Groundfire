using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>GoF2 equipment categories (galaxyonfire.fandom.com equipment
    /// tables, sections 7.4.1-7.4.21, plus Signatures from the Supernova DLC).
    /// A vehicle fits one item per category — except Compressor and Cabin,
    /// which stack in GoF2 (the wiki gallery marks them M). The category is
    /// the fit-replacement group; EquipmentEffectKind is what the item DOES
    /// in Groundfire.</summary>
    public enum EquipmentCategory { Shield, Armour, Compressor, TractorBeam,
        Booster, RepairBot, Thruster, Scanner, KhadorDrive, MiningLaser, Cabin,
        Cloak, TimeExtender, EmergencySystem, WeaponMod, Signature, SpectralFilter,
        GammaShield, RepairBeam, TransfusionBeam, ShieldInjector, Engine, Harpoon,
        // 2026-12-02 (build #45, Jesse): Groundfire-native anti-collision
        // shields — their OWN category, not Shield, so fitting one never
        // displaces the player's normal shield. Appended last so no
        // existing enum value is renumbered.
        AntiCollision,
        // 2026-12-06 (build #185, Jesse): Groundfire-native lava shield
        // — its OWN category, not Shield, so fitting one never
        // displaces the player's normal shield. Appended last so no
        // existing enum value is renumbered.
        LavaShield,
        // 2026-12-21 (build #451, Jesse): NEW ground equipment —
        // twelve Groundfire-native ground-gear categories, one per
        // item so the whole set can fit together in the Ground
        // slot set (and ONLY there: EquipmentLoadoutStore.CanFit
        // refuses ground gear in Space / Underwater). Appended
        // last so no existing enum value is renumbered.
        GroundTraction, GroundSuspension, GroundBullBar,
        GroundPlating, GroundShield, GroundCargoRack, GroundNitro,
        GroundScanner, GroundRepairRig, GroundWeaponMount,
        GroundWinch, GroundCamo,
        // 2026-12-21 follow-up (Jesse: "make more that
        // pertain to driving"): twelve MORE driving ground
        // categories, appended after the first twelve.
        GroundLaunchGear, GroundBrakes, GroundLowRange,
        GroundReverseGear, GroundDriftKit, GroundJumpShocks,
        GroundRamPlate, GroundBoostReservoir,
        GroundBoostCooler, GroundPowerSteering,
        GroundDownforce, GroundAwd,
        // 2026-12-21 follow-up (Jesse): NEW sky flying, space
        // and underwater equipment — 12 categories each, one
        // per item. Sky fits the Sky set (build #460),
        // space the Space set, underwater the Underwater set.
        SkyWing, SkyVanes, SkyPitchServo, SkyTurbines,
        SkyBrakeFlaps, SkyBoost, SkyBankWings, SkyShield,
        SkyScanner, SkyRepair, SkyWeaponMount, SkyCamo,
        SpaceDrive, SpaceRcs, SpaceAccel, SpaceBrakes,
        SpaceBoost, SpacePlating, SpaceShield, SpaceScanner,
        SpaceRepair, SpaceWeaponMount, SpaceTractor, SpaceCamo,
        UnderJet, UnderRudder, UnderBallast, UnderBrakes,
        UnderBoost, UnderPlating, UnderShield, UnderSonar,
        UnderRepair, UnderWeaponMount, UnderTractor,
        UnderCamo,
        // Build #474 (Jesse): sky commodity harvesters — five
        // grouped harvester categories, one per commodity
        // family, so the whole set can fit together in the
        // Sky slot set. Appended last, nothing renumbered.
        SkyHarvestVapor, SkyHarvestStorm, SkyHarvestFlora,
        SkyHarvestGather, SkyHarvestCrystal,
        // Build #474 (Jesse): underwater / ground / space
        // commodity harvesters, five grouped categories each.
        UnderHarvestReef, UnderHarvestKelp, UnderHarvestDeep,
        UnderHarvestTrench, UnderHarvestSalvage,
        GroundHarvestDesert, GroundHarvestCanyon,
        GroundHarvestForest, GroundHarvestMountain,
        GroundHarvestPlains,
        SpaceHarvestIce, SpaceHarvestGas, SpaceHarvestNebula,
        SpaceHarvestCrystal, SpaceHarvestRegolith,
        // Build #475 (Jesse): spice harvester + Terran mine
        // equipment, appended last.
        GroundHarvestSpice, GroundMineOre, GroundMineGem,
        GroundMinePrecious, GroundMineDeep,
        GroundMineGem2, GroundMineStone, GroundMineOre2,
        GroundMineFossil,
        // Build #493 (Jesse): sky armour — Sky was the
        // only set with a shield but no armour that fits
        // it, so no ARMOUR bar could ever show in the
        // sky. Appended last, nothing renumbered.
        SkyPlating,
        // Build #495 (Jesse): Dune + Mine shield/armour/
        // boost/cloak families (4 tiers each) — Ground
        // purpose (Ground slot set), own categories so
        // tiers replace each other, never the ground set.
        // Appended last, nothing renumbered.
        DuneShield, DunePlating, DuneBoost, DuneCamo,
        MineShield, MinePlating, MineBoost, MineCamo }

    /// <summary>What an equipment item does in Groundfire. None = buyable
    /// and fittable, but the GoF2 effect has no equivalent here — the reason
    /// is in the def's Notes, never faked as a stat.</summary>
    public enum EquipmentEffectKind { None, Shield, Armour, Compressor, Booster,
        Thruster, Scanner, WeaponMod, Engine, HullRepair,
        // 2026-12-02 (build #45, Jesse): % of collision damage blocked
        // (EffectValue = percent, 100 = zero damage taken). Read by
        // VehicleController.ApplyPlayerCollisionDamage via
        // EquipmentEffects.AntiCollisionBlockPct() (player only,
        // taken side only — the dealt tick is never reduced).
        AntiCollision,
        // 2026-12-06 (build #185, Jesse): lava immunity — while a
        // LavaShield-kind item is fitted, LavaDamage.Tick does nothing
        // (no drain, no 10 s countdown, no explosion). Read by
        // LavaDamage via EquipmentEffects.HasLavaShield() (player
        // only). No stat value — the effect is the immunity itself.
        LavaShield }

    /// <summary>
    /// One garage equipment item. Id is "gof2_&lt;items_42 index&gt;" — stable
    /// across saves (the index is the item's position in items_42), the same
    /// scheme as WeaponCatalogue. GoF1 rows use "gof1_&lt;items.txt index&gt;"
    /// (the index is the record number in GoF1's items.txt, as in the GoF1
    /// weapons block) and carry the GoF1 BUY price verbatim — the GoF1
    /// weapons block does the same (Mercury 3700, Omega 25600), because the
    /// garage-price clamp would flatten the whole GoF1 ladder to 20000.
    /// EffectValue / EffectValue2 are GoF2 units, interpreted per Kind:
    ///   Shield / Armour: flat capacity / rating — x10 into max hull
    ///     (the same x10 the ship armour mapping uses in VehicleData).
    ///   Compressor / Booster / Thruster: percent (cargo / boost speed / turn rate).
    ///   Scanner: lock-range bonus in metres — a Groundfire adaptation (GoF2
    ///     scanners cut lock TIME, and Groundfire locks instantly; the GoF2
    ///     lock time is in Notes).
    ///   WeaponMod: EffectValue = gun damage %, EffectValue2 = gun fire-rate %.
    ///   Engine (Deep only): EffectValue = +% top speed. See the Deep note in
    ///     the catalogue doc — Deep's engine stat is a +% movement value whose
    ///     exact meaning (speed vs travel range) the report could not pin down;
    ///     top speed is the mapping used here, flagged per item.
    ///   Deep Shield / Armour: EffectValue = capacity pool HP (x10 into max
    ///     hull, like GoF2 shields); EffectValue2 = the safe-depth limit in
    ///     metres (MIN depth for shields, MAX depth for armours) — data for
    ///     the crush-depth feature, not a stat today. Nothing reads
    ///     EffectValue2 for these kinds yet; the crush agent will.
    ///   Cloak (Category, Kind None — an active ability, not a stat):
    ///     EffectValue = invisibility seconds, EffectValue2 = recharge
    ///     seconds (GoF2 items_42 fid 35 Cloak effect / fid 36 Cloak
    ///     loading speed). VehicleController reads them through
    ///     EquipmentEffects.CloakForCurrentVehicle; longest duration
    ///     wins when several are fitted.
    ///   MiningLaser (Category, Kind None — an active ability, not a
    ///     stat): EffectValue = handling %, EffectValue2 = yield %
    ///     (GoF2 items_42 fid 32/33). Read by AsteroidMining; the
    ///     garage summary switch has no MiningLaser case, so the
    ///     drill's stats ride in Notes (handling/yield are in the
    ///     text), as in GoF2's own drill info page.
    ///   Harpoon (Category, Kind None — a fishing tool, not a stat):
    ///     EffectValue = aiming tolerance in metres, EffectValue2 =
    ///     paralysis % (Deep equipment.txt ids 15-17, fields 6/7),
    ///     stored exactly the way the mining drills store handling /
    ///     yield. Read by OceanFishing (harpoons looked up by name);
    ///     the garage summary has a Harpoon case (GarageUI.
    ///     EquipmentEffectSummary), so tolerance / paralysis show on
    ///     the row as well as in Notes.
    ///   HullRepair (Kind — ReBuddy Pro only): EffectValue = hull HP
    ///     regenerated per second while fitted. The rate is a
    ///     Groundfire choice (5 HP/s — slow against 5,000+ HP hulls,
    ///     and below Deep's crush-tick damage so it cannot tank the
    ///     depth band); Deep never established ReBuddy's rate. Applied
    ///     by VehicleHealth.Update, which reads
    ///     EquipmentEffects.HullRegenPerSec() (player only, skipped
    ///     while destroyed or docked).
    ///   AntiCollision (Kind — Groundfire-native anti-collision
    ///     shields only): EffectValue = % of collision damage
    ///     blocked (25 / 50 / 75 / 100; 100 = zero damage taken).
    ///     Applied by VehicleController.ApplyPlayerCollisionDamage
    ///     (the player's collision intake, build #44's hook), which
    ///     reads EquipmentEffects.AntiCollisionBlockPct() — player
    ///     only, taken side only. Weapon damage, NPC fire and crush
    ///     never pass through that intake. The damage the player
    ///     DEALS in a collision is a separate call on the other
    ///     ship's health (npcHealth.ApplyCollisionDamage) and is
    ///     never reduced.
    /// Price is the Groundfire garage price, same formula as the weapons:
    /// clamp(round(minPrice / 50) to the nearest 10, [100, 20000]) — garage
    /// vehicles run 2,500-21,000 cr; GoF2 prices run to 3,093,750.
    /// EXCEPTIONS (same rule as the GoF1 weapons block): GoF1 rows carry the
    /// GoF1 buy price verbatim, and Deep rows carry the Deep MID price
    /// (dn.c — the report's canonical single figure; the full station price
    /// range is in Notes). Clamping would flatten both ladders to 20000.
    /// Gof2MinPrice is the items_42 min price (fid 7), kept so the mapping
    /// stays auditable in-game. For GoF1 rows it holds the GoF1 buy price;
    /// for Deep rows it holds the Deep mid price (see above).
    /// </summary>
    public class EquipmentDef
    {
        public string Id;
        public int Gof2Index;
        public string Name;
        public EquipmentCategory Category;
        public EquipmentEffectKind Kind;
        public float EffectValue;
        public float EffectValue2;
        public int Price;
        public int Gof2MinPrice;
        public string Notes;

        public EquipmentDef(string id, int gof2Index, string name,
            EquipmentCategory category, EquipmentEffectKind kind,
            float effectValue, float effectValue2,
            int price, int gof2MinPrice, string notes = null)
        {
            Id = id;
            Gof2Index = gof2Index;
            Name = name;
            Category = category;
            Kind = kind;
            EffectValue = effectValue;
            EffectValue2 = effectValue2;
            Price = price;
            Gof2MinPrice = gof2MinPrice;
            Notes = notes;
        }
    }

    /// <summary>
    /// The garage equipment catalogue: ALL of Galaxy on Fire 2's equipment
    /// (2026-11-30, Jesse: "Add all equipment and commodities from Galaxy
    /// on Fire 2").
    ///
    /// SOURCE (read, not invented):
    ///   - items_42 baseline: ~/workspace/user/files/items_42_4eoj.bin
    ///     (27,628 B, MD5 8629a4c0), parsed records at
    ///     ~/workspace/indestructible_overhaul_100_wingmen/save_editor_v7_work/items42_recs.json
    ///     (233 records; field labels in the Item Mod Builder v2.html
    ///     FID_LABELS — fid 1 Type, 3 Tech level, 7 Min price, 8 Max price,
    ///     18 Shield capacity, 19 Shield loading speed, 20 Armour rating,
    ///     22 Compressor effect, 23 Tractor beam automatic, 24 Tractor beam
    ///     lock time, 25 Boost effect, 26 Boost loading speed, 27 Boost
    ///     duration, 28 Thruster effect, 29 Scanner lock time, 30 Scanner
    ///     show class-A asteroids, 31 Scanner show cargo, 32 Mining handling,
    ///     33 Mining yield, 34 Cabin size, 35 Cloak effect, 36 Cloak loading
    ///     speed, 37 Khador drive loading speed, 38 Energy consumption,
    ///     39 Weapon mod fire rate effect, 40 Weapon mod damage effect,
    ///     41 Emergency system effect, 42 Time extender effect, 43 Time
    ///     extender loading speed, 52 Gamma shield capacity, 53 Repair beam
    ///     range, 54 Repair beam effect, 55 Repair beam count, 59 Shield
    ///     injector consumption; TYPE_NAMES 0 Primary / 1 Secondary / 2 Turret
    ///     / 3 Equipment / 4 Commodity; item names from the same file's NAMES
    ///     array, which come from gb.lang, not items.bin).
    ///   - 66 equipment items total in items_42 (Type 3): 6 shields, 5 armour,
    ///     5 compressors, 4 tractor beams, 5 boosters, 2 repair bots,
    ///     5 thrusters, 4 scanners, 1 Khador drive, 5 mining lasers, 3 cabins,
    ///     3 cloaks, 1 time extender, 1 emergency system, 2 weapon mods,
    ///     4 signatures, 3 spectral filters, 2 gamma shields, 2 repair beams,
    ///     2 transfusion beams, 1 shield injector. Every one is listed below —
    ///     no GoF2 equipment was dropped, none invented.
    ///   - PLUS the 3 Galaxy on Fire 1 shields (items.txt type 5, records 6-8:
    ///     Proton / Titan / Atlas), appended after the GoF2 block as
    ///     gof1_006-008. Capacity + recharge are wiki-confirmed (Titan page:
    ///     capacity 105, recharge 2100 ms, buy 66100 — exactly items.txt
    ///     fields 8 / 9 / 6, so the field layout is proven, not inferred;
    ///     the wiki also notes Titan has the highest capacity in GoF1, which
    ///     settles the Atlas-80-vs-Titan-105 ordering). Prices are the GoF1
    ///     buy prices verbatim, as in the GoF1 weapons block. GoF1 has no
    ///     other equipment types — its type 6 records are commodities, and
    ///     5 of the 7 already exist under GoF2 names (see CommodityData).
    ///   - PLUS the 28 Deep Odyssey items (equipment.txt ids 15-43
    ///     except 42, the Eclipse weapon — see WeaponCatalogue):
    ///     3 harpoons, 4 shields, 4 armours, 3 cargo, 3 engines,
    ///     3 thrusters, 4 radars, 3 boosters, ReBuddy Pro. Source:
    ///     ~/workspace/deep_ref/DEEP_OCEAN_DESIGN.md §0.4 + §0.2
    ///     (every figure sourced there from equipment.txt /
    ///     items.lang / classes bd, j, dn), cross-checked against
    ///     equipment.txt itself 2026-12-02 — every figure agrees,
    ///     including the harpoons (tolerance 12/9/7 m, paralysis
    ///     +0/+40/+70%, charge 4000 ms, mids 6,403 / 33,849 /
    ///     76,031). Ids are "deep_&lt;equipment.txt id&gt;"
    ///     (deep_015-041, deep_043). Prices are the Deep MID price
    ///     (dn.c), the report's canonical single figure; the full
    ///     station range is in Notes.
    ///   - Deep mapping: shields / armours give max hull x10 from their
    ///     capacity pool (Deep Defence = hull + shieldCap + armourCap, so
    ///     this is faithful) AND carry their safe-depth limit in
    ///     EffectValue2 (min depth for shields, max for armours) for the
    ///     crush-depth feature — bare ship 22,000-23,000 m; Corona +
    ///     Repulsor is the endgame set (15,000-30,000 m, the full ocean).
    ///     Cargo % maps straight onto Compressor (stacks, as in Deep).
    ///     Thruster % maps onto turn rate. Engines map onto top speed
    ///     (caveat in Notes: the report could not pin down whether Deep's
    ///     movement value is speed or travel range). Radars map onto the
    ///     scanner tier ladder by level (Deep shows no radar stats — same
    ///     Groundfire adaptation as the GoF2 scanners, flagged per item).
    ///     Deep boosters have NO effect (speed 4/5/6 + length + recharge
    ///     do not convert to a single boost %; inventing one would be a
    ///     guess) and ReBuddy Pro regenerates hull at 5 HP/s (Kind
    ///     HullRepair — a Groundfire-chosen rate, see above; the
    ///     VehicleHealth hook is still owed).
    ///   - TOTAL: 66 GoF2 + 3 GoF1 + 28 Deep = 97 entries.
    ///   - PLUS the 4 Groundfire-native anti-collision shields
    ///     (gf_001-004, 2026-12-02, Jesse — build #45): Fender /
    ///     Buffer / Impact / Aegis Shield, blocking 25 / 50 / 75 /
    ///     100% of collision damage taken (100% = zero damage).
    ///     Groundfire-native — no source game, so ids are gf_&lt;index&gt;
    ///     and the origin tag is "Built in-game" (ItemOrigin).
    ///     Prices are a x3 Groundfire ladder (1,000 / 3,000 /
    ///     9,000 / 27,000 cr) in the Shield family's geometric
    ///     shape; Price == Gof2MinPrice (no source min price to
    ///     audit, Deep-style). New total: 101 entries.
    ///   - PLUS the Groundfire-native lava shield (gf_005,
    ///     2026-12-06, Jesse — build #185): "Lava Shield", the
    ///     only item in its own LavaShield category, priced at
    ///     3,000,000 cr exactly (Jesse's price, not a ladder
    ///     figure). While fitted, the vehicle is impervious to
    ///     Void lava — no drain, no 10 s sub-lava countdown, no
    ///     lava explosion (LavaDamage.Tick returns early; see
    ///     EquipmentEffects.HasLavaShield). New total: 102 entries.
    ///   - Cross-checked against the GoF2 wiki (galaxyonfire.fandom.com) and
    ///     the namu wiki equipment tables: every wiki number agrees with the
    ///     bin except the mining-laser disputes flagged in Notes (stock GoF2 +
    ///     wiki trusted over the items_42 rebalance for IMT Extract 2.7 and
    ///     K'yuul; items_42 + wiki trusted for IMT Extract 4.0X handling).
    ///   - Two GoF2 price bands exist: the stock iOS items.bin and items_42
    ///     (Android HD / Overhaul pricing — they differ on most items). Prices
    ///     here are items_42 min prices, the same source the weapons catalogue
    ///     uses, so weapons and equipment stay on one scale.
    ///
    /// MAPPING (GoF2 -> Groundfire) — only where a real stat exists:
    ///   Shield capacity / Armour rating -> max hull, x10 (ship armour maps
    ///     x10 in VehicleData, so the equipment follows the same scale).
    ///     Shield recharge does NOT transfer (Groundfire has no shield).
    ///   Compressor % -> cargo capacity % (stacks, as in GoF2).
    ///   Booster % -> top speed while BOOST is held (adds to the 1.75x boost
    ///     multiplier in VehicleController; duration / recharge do not transfer
    ///     — Groundfire boost is a 30 s charge with a 60 s lockout).
    ///   Thruster (handling) % -> turn rate %.
    ///   Scanner lock time -> target-lock RANGE (Groundfire locks instantly,
    ///     so the effect becomes +300/+600/+1200/+1800 m by tier — a Groundfire
    ///     adaptation, flagged per item, not a GoF2 number).
    ///   Weapon mod % -> gun damage / fire rate (applied in VehicleWeapon,
    ///     fitted gun or stock gun alike).
    ///   Mining laser handling / yield % -> drill stats (read by
    ///     AsteroidMining: handling steadies the drill and sets the
    ///     extraction rate, yield caps the ore per rock).
    ///   Tractor beams collect ore from shattered asteroids (build
    ///     #188): shoot a rock 3 times to shatter it into 5-6
    ///     pieces; a fitted beam pulls the pieces' ore into cargo.
    ///     Also pulls cargo drops from destroyed NPCs into your hold (commodities 1-50 units at 1 t each; a weapon or equipment copy is 1 t).
    ///   No Groundfire equivalent (buyable, fittable, no stat effect — the
    ///     reason is in Notes): repair bots
    ///     (no repair-over-time; rate is in neither the data nor the wiki),
    ///     Khador drive (gates need no drive),
    ///     cabins (no passenger missions), cloaks (no stealth), time extender
    ///     (no time-slow), emergency system (no invulnerability), signatures
    ///     (no disguise), spectral filters (no plasma clouds / radar), gamma
    ///     shields (no radiation — fid 52 is a PERCENTAGE blocked, not a
    ///     capacity, so it does not become hull), repair / transfusion beams
    ///     (no friendly ships / beam mechanic), shield injector (no shield).
    ///   Deep Odyssey hull gear (crush-depth protection) is a later addition:
    ///     it plugs into this same store as a new EquipmentCategory +
    ///     EquipmentEffectKind — the store, save shape and tab need no redesign.
    /// </summary>
    public static class EquipmentCatalogue
    {
        public static EquipmentDef[] All = new EquipmentDef[]
        {
            new EquipmentDef("gof2_050", 50, "Targe Shield", EquipmentCategory.Shield, EquipmentEffectKind.Shield, 50, 0, 100, 3750, "GoF2 shield capacity 50, recharge 20 s. In Groundfire: +500 max hull (capacity x10, like ship armour; no separate shield or recharge)."),
            new EquipmentDef("gof2_051", 51, "Riot Shield", EquipmentCategory.Shield, EquipmentEffectKind.Shield, 80, 0, 230, 11500, "GoF2 shield capacity 80, recharge 46 s. In Groundfire: +800 max hull."),
            new EquipmentDef("gof2_052", 52, "H'Belam", EquipmentCategory.Shield, EquipmentEffectKind.Shield, 120, 0, 620, 30750, "GoF2 shield capacity 120, recharge 58 s. In Groundfire: +1200 max hull."),
            new EquipmentDef("gof2_053", 53, "Beamshield II", EquipmentCategory.Shield, EquipmentEffectKind.Shield, 150, 0, 1790, 89500, "GoF2 shield capacity 150, recharge 45 s. In Groundfire: +1500 max hull."),
            new EquipmentDef("gof2_054", 54, "Fluxed Matter Shield", EquipmentCategory.Shield, EquipmentEffectKind.Shield, 220, 0, 5280, 263825, "GoF2 shield capacity 220, recharge 60 s. In Groundfire: +2200 max hull."),
            new EquipmentDef("gof2_055", 55, "E2 Exoclad", EquipmentCategory.Armour, EquipmentEffectKind.Armour, 40, 0, 100, 2250, "GoF2 extra armour 40 (flat bonus hull). In Groundfire: +400 max hull (rating x10)."),
            new EquipmentDef("gof2_056", 56, "E4 Ultra Lamina", EquipmentCategory.Armour, EquipmentEffectKind.Armour, 80, 0, 190, 9500, "GoF2 extra armour 80. In Groundfire: +800 max hull."),
            new EquipmentDef("gof2_057", 57, "E6 D-X Plating", EquipmentCategory.Armour, EquipmentEffectKind.Armour, 110, 0, 820, 41000, "GoF2 extra armour 110. In Groundfire: +1100 max hull."),
            new EquipmentDef("gof2_058", 58, "D'iol", EquipmentCategory.Armour, EquipmentEffectKind.Armour, 160, 0, 2150, 107500, "GoF2 extra armour 160. In Groundfire: +1600 max hull."),
            new EquipmentDef("gof2_059", 59, "T'yol", EquipmentCategory.Armour, EquipmentEffectKind.Armour, 250, 0, 3390, 169484, "GoF2 extra armour 250. In Groundfire: +2500 max hull."),
            new EquipmentDef("gof2_063", 63, "ZMI Optistore", EquipmentCategory.Compressor, EquipmentEffectKind.Compressor, 15, 0, 100, 2100, "GoF2 cargo +15%. In Groundfire: +15% cargo capacity (stacks with other compressors)."),
            new EquipmentDef("gof2_064", 64, "Autopacker 2", EquipmentCategory.Compressor, EquipmentEffectKind.Compressor, 25, 0, 100, 4700, "GoF2 cargo +25%. In Groundfire: +25% cargo capacity (stacks)."),
            new EquipmentDef("gof2_065", 65, "Ultracompact", EquipmentCategory.Compressor, EquipmentEffectKind.Compressor, 40, 0, 260, 13000, "GoF2 cargo +40%. In Groundfire: +40% cargo capacity (stacks)."),
            new EquipmentDef("gof2_066", 66, "Shrinker BT", EquipmentCategory.Compressor, EquipmentEffectKind.Compressor, 75, 0, 500, 24800, "GoF2 cargo +75%. In Groundfire: +75% cargo capacity (stacks)."),
            new EquipmentDef("gof2_067", 67, "Rhoda Blackhole", EquipmentCategory.Compressor, EquipmentEffectKind.Compressor, 100, 0, 2090, 104550, "GoF2 cargo +100% (blueprint item). In Groundfire: +100% cargo capacity (stacks)."),
            new EquipmentDef("gof2_068", 68, "AB-1 \"Retractor\"", EquipmentCategory.TractorBeam, EquipmentEffectKind.None, 0, 0, 3000, 150000, "GoF2 tractor beam — pulls loot from destroyed ships (manual, lock 4.0 s). In Groundfire: collects ore from shattered asteroids into cargo — shoot a rock 3 times to shatter it into 5-6 pieces and the beam pulls the ore in. Slowest collector — 4.0 s lock, then the pieces home at half speed. Pulls 1 item at a time. Also pulls cargo drops from destroyed NPCs into your hold (commodities 1-50 units at 1 t each; a weapon or equipment copy is 1 t). Ray: cyan beam while locking and collecting ore."),
            new EquipmentDef("gof2_069", 69, "AB-2 \"Glue Gun\"", EquipmentCategory.TractorBeam, EquipmentEffectKind.None, 0, 0, 9000, 450000, "GoF2 tractor beam — pulls loot from destroyed ships (manual, lock 1.8 s). In Groundfire: collects ore from shattered asteroids into cargo — shoot a rock 3 times to shatter it into 5-6 pieces and the beam pulls the ore in. Slow collector — 1.8 s lock, then the pieces home at three-quarter speed. Pulls 2 items at a time. Also pulls cargo drops from destroyed NPCs into your hold (commodities 1-50 units at 1 t each; a weapon or equipment copy is 1 t). Ray: green beam while locking and collecting ore."),
            new EquipmentDef("gof2_070", 70, "AB-3 \"Kingfisher\"", EquipmentCategory.TractorBeam, EquipmentEffectKind.None, 0, 0, 20000, 1125000, "GoF2 tractor beam — pulls loot from destroyed ships (automatic, front arc, instant lock). In Groundfire: collects ore from shattered asteroids into cargo — shoot a rock 3 times to shatter it into 5-6 pieces and the beam pulls the ore in. Fast collector — no lock, pieces home at full speed, front arc only. Pulls 3 items at a time. Also pulls cargo drops from destroyed NPCs into your hold (commodities 1-50 units at 1 t each; a weapon or equipment copy is 1 t). Ray: orange beam while collecting ore."),
            new EquipmentDef("gof2_071", 71, "Linear Boost", EquipmentCategory.Booster, EquipmentEffectKind.Booster, 60, 0, 100, 4800, "GoF2 +60% speed for 3.0 s (recharge 8 s). In Groundfire: +60% top speed while BOOST is held."),
            new EquipmentDef("gof2_072", 72, "Cyclotron Boost", EquipmentCategory.Booster, EquipmentEffectKind.Booster, 80, 0, 210, 10400, "GoF2 +80% speed for 4.4 s (recharge 10 s). In Groundfire: +80% top speed while BOOST is held."),
            new EquipmentDef("gof2_073", 73, "Synchrotron Boost", EquipmentCategory.Booster, EquipmentEffectKind.Booster, 160, 0, 410, 20300, "GoF2 +160% speed for 5.6 s (recharge 12 s). In Groundfire: +160% top speed while BOOST is held."),
            new EquipmentDef("gof2_074", 74, "Me'al", EquipmentCategory.Booster, EquipmentEffectKind.Booster, 200, 0, 770, 38700, "GoF2 +200% speed for 6.0 s (recharge 16 s). In Groundfire: +200% top speed while BOOST is held."),
            new EquipmentDef("gof2_075", 75, "Ketar Repair Bot", EquipmentCategory.RepairBot, EquipmentEffectKind.None, 4, 0, 720, 36250, "GoF2 auto-repairs hull and armour in flight. In Groundfire: +4 hull and armour HP/s while fitted (rate is a Groundfire choice — GoF2 publishes none)."),
            new EquipmentDef("gof2_076", 76, "Static Thrust", EquipmentCategory.Thruster, EquipmentEffectKind.Thruster, 20, 0, 100, 1200, "GoF2 handling +20%. In Groundfire: +20% turn rate."),
            new EquipmentDef("gof2_077", 77, "Pendular Thrust", EquipmentCategory.Thruster, EquipmentEffectKind.Thruster, 40, 0, 100, 2800, "GoF2 handling +40%. In Groundfire: +40% turn rate."),
            new EquipmentDef("gof2_078", 78, "D'ozzt Thrust", EquipmentCategory.Thruster, EquipmentEffectKind.Thruster, 70, 0, 100, 4700, "GoF2 handling +70%. In Groundfire: +70% turn rate."),
            new EquipmentDef("gof2_079", 79, "Mp'zzzm Thrust", EquipmentCategory.Thruster, EquipmentEffectKind.Thruster, 100, 0, 340, 16900, "GoF2 handling +100%. In Groundfire: +100% turn rate."),
            new EquipmentDef("gof2_080", 80, "Pulsed Plasma Thrust", EquipmentCategory.Thruster, EquipmentEffectKind.Thruster, 130, 0, 580, 28800, "GoF2 handling +130%. In Groundfire: +130% turn rate."),
            new EquipmentDef("gof2_081", 81, "Telta Quickscan", EquipmentCategory.Scanner, EquipmentEffectKind.Scanner, 300, 0, 100, 460, "GoF2 lock time 4.0 s. In Groundfire: +300 m target-lock range, and a locked NPC's cargo is shown (Jesse: a fitted scanner reveals locked cargo)."),
            new EquipmentDef("gof2_082", 82, "Telta Ecoscan", EquipmentCategory.Scanner, EquipmentEffectKind.Scanner, 600, 0, 160, 7900, "GoF2 lock time 3.0 s, shows cargo. In Groundfire: +600 m target-lock range, and a locked NPC's cargo is shown."),
            new EquipmentDef("gof2_083", 83, "Hiroto Proscan", EquipmentCategory.Scanner, EquipmentEffectKind.Scanner, 1200, 0, 670, 33500, "GoF2 lock time 1.8 s, shows cargo. In Groundfire: +1200 m target-lock range, and a locked NPC's cargo is shown."),
            new EquipmentDef("gof2_084", 84, "Hiroto Ultrascan", EquipmentCategory.Scanner, EquipmentEffectKind.Scanner, 1800, 0, 3500, 175200, "GoF2 lock time 1.8 s, shows cargo and class-A asteroids. In Groundfire: +1800 m target-lock range, and a locked NPC's cargo is shown."),
            new EquipmentDef("gof2_085", 85, "Khador Drive", EquipmentCategory.KhadorDrive, EquipmentEffectKind.None, 0, 0, 12500, 624803, "GoF2 jump drive — instant travel between systems (1 Energy Cell per gate, 5 s spool-up). In Groundfire: powers the KAHDOR button — pick any destination, fly through the portal, arrive there instantly; each jump consumes Energy Cells from cargo by distance travelled (1 per 312,500 m or part of it, minimum 1, maximum 8 — the furthest trip costs only 8), and without enough aboard the drive refuses. Energy Cells are purchasable in Trading at every hangar and station. Groundfire jump gates need no drive and no cells."),
            new EquipmentDef("gof2_086", 86, "IMT Extract 1.3", EquipmentCategory.MiningLaser, EquipmentEffectKind.None, 30, 60, 100, 480, "GoF2 mining laser — handling 30%, yield 60%. In Groundfire: mines asteroids — fly within 45 m, aim at the rock and press USE to drill; ore goes to cargo, class-A rocks hold a 1 t core."),
            new EquipmentDef("gof2_087", 87, "IMT Extract 2.7", EquipmentCategory.MiningLaser, EquipmentEffectKind.None, 50, 50, 410, 20280, "GoF2 mining laser — handling 50%, yield 50% (stock GoF2 + wiki; items_42 rebalanced it to 40/60). In Groundfire: mines asteroids — fly within 45 m, aim at the rock and press USE to drill; ore goes to cargo, class-A rocks hold a 1 t core."),
            new EquipmentDef("gof2_088", 88, "K'yuul", EquipmentCategory.MiningLaser, EquipmentEffectKind.None, 80, 40, 820, 40820, "GoF2 mining laser — handling 80%, yield 40% (stock GoF2 + wiki; items_42 rebalanced it to 50/75). In Groundfire: mines asteroids — fly within 45 m, aim at the rock and press USE to drill; ore goes to cargo, class-A rocks hold a 1 t core."),
            new EquipmentDef("gof2_089", 89, "IMT Extract 4.0X", EquipmentCategory.MiningLaser, EquipmentEffectKind.None, 60, 80, 1700, 85020, "GoF2 mining laser — handling 60% (items_42 + wiki; stock said 70%), yield 80%. In Groundfire: mines asteroids — fly within 45 m, aim at the rock and press USE to drill; ore goes to cargo, class-A rocks hold a 1 t core."),
            new EquipmentDef("gof2_090", 90, "Gunant's Drill", EquipmentCategory.MiningLaser, EquipmentEffectKind.None, 100, 100, 4410, 220426, "GoF2 mining laser — handling 100%, yield 100%. In Groundfire: mines asteroids — the only drill that extracts the full 62 t from a class-A asteroid, plus its 1 t core."),
            new EquipmentDef("gof2_091", 91, "Small Cabin", EquipmentCategory.Cabin, EquipmentEffectKind.None, 3, 0, 100, 2600, "GoF2 +3 passengers. In Groundfire: +3 passenger capacity for passenger missions (cabins stack)."),
            new EquipmentDef("gof2_092", 92, "Medium Cabin", EquipmentCategory.Cabin, EquipmentEffectKind.None, 5, 0, 120, 5900, "GoF2 +5 passengers. In Groundfire: +5 passenger capacity for passenger missions (cabins stack)."),
            new EquipmentDef("gof2_093", 93, "Large Cabin", EquipmentCategory.Cabin, EquipmentEffectKind.None, 10, 0, 260, 12800, "GoF2 +10 passengers. In Groundfire: +10 passenger capacity for passenger missions (cabins stack)."),
            new EquipmentDef("gof2_094", 94, "Sight Suppressor II", EquipmentCategory.Cloak, EquipmentEffectKind.None, 20, 6.5f, 1240, 61750, "GoF2 invisibility 20 s (recharge 6.5 s, 2 Energy Cells per use). In Groundfire: tap STEALTH to turn invisible for 20 s (recharge 6.5 s); no Energy Cell cost."),
            new EquipmentDef("gof2_095", 95, "U'tool", EquipmentCategory.Cloak, EquipmentEffectKind.None, 10, 2.0f, 1900, 95000, "GoF2 invisibility 10 s (recharge 2.0 s, 1 Energy Cell per use). In Groundfire: tap STEALTH to turn invisible for 10 s (recharge 2.0 s); no Energy Cell cost."),
            new EquipmentDef("gof2_096", 96, "Yin Co. Shadow Ninja", EquipmentCategory.Cloak, EquipmentEffectKind.None, 40, 3.5f, 5460, 273204, "GoF2 invisibility 40 s (recharge 3.5 s, 5 Energy Cells per use). In Groundfire: tap STEALTH to turn invisible for 40 s (recharge 3.5 s); no Energy Cell cost."),
            new EquipmentDef("gof2_184", 184, "Rhoda Vortex", EquipmentCategory.TimeExtender, EquipmentEffectKind.None, 60, 30, 6240, 312000, "GoF2 slows time ~50% (recharge 30 s). In Groundfire: tap VORTEX to slow the game to 50% speed for 60 seconds, then normal speed resumes (60 s is Jesse's duration)."),
            new EquipmentDef("gof2_185", 185, "Emergency System", EquipmentCategory.EmergencySystem, EquipmentEffectKind.None, 0, 0, 140, 7000, "GoF2: on lethal damage, an invulnerable shield — single use, consumed. In Groundfire: when your hull would be depleted, a blue bubble close around your ship protects your vehicle from all damage for 60 seconds; the system is consumed."),
            new EquipmentDef("gof2_186", 186, "Nirai Overdrive", EquipmentCategory.WeaponMod, EquipmentEffectKind.WeaponMod, -10, 20, 500, 25000, "GoF2 weapon mod: fire rate +20%, damage -10% (cannot stack with Overcharge). In Groundfire: same trade on the fitted gun."),
            new EquipmentDef("gof2_187", 187, "Nirai Overcharge", EquipmentCategory.WeaponMod, EquipmentEffectKind.WeaponMod, 20, -10, 500, 25000, "GoF2 weapon mod: damage +20%, fire rate -10% (cannot stack with Overdrive). In Groundfire: same trade on the fitted gun."),
            new EquipmentDef("gof2_188", 188, "Ketar Repair Bot II", EquipmentCategory.RepairBot, EquipmentEffectKind.None, 10, 0, 2360, 118000, "GoF2 auto-repairs hull and armour in flight, faster than the Ketar Repair Bot. In Groundfire: +10 hull and armour HP/s while fitted (rate is a Groundfire choice — GoF2 publishes none)."),
            new EquipmentDef("gof2_189", 189, "Signature: Terran", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "GoF2 faction ID. In Groundfire: while equipped, Terran NPCs will not attack you."),
            new EquipmentDef("gof2_190", 190, "Signature: Vossk", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "GoF2 faction ID. In Groundfire: while equipped, Vossk NPCs will not attack you."),
            new EquipmentDef("gof2_191", 191, "Signature: Nivelian", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "GoF2 faction ID. In Groundfire: while equipped, Nivelian NPCs will not attack you."),
            new EquipmentDef("gof2_192", 192, "Signature: Midorian", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "GoF2 faction ID. In Groundfire: while equipped, Midorian NPCs will not attack you."),
            // Build #485 (Jesse): every GroundFire addition repriced on
            // GoF2's tier structure — Price = clamp(round(minPrice/50),
            // [100,20000]) of the nearest equivalent GoF2 item (weapons
            // by role+DPS, secondaries by damage/blast, equipment by
            // family+effect, harvesters by mining-laser tier). Full
            // table: build485_fixes/pricing_table.csv.
            new EquipmentDef("gf_signature_pirate", 0, "Signature: Pirate", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "Groundfire-native Pirate faction ID (Jesse 2026-12-19). While equipped, Pirate NPCs will not attack you."),
            new EquipmentDef("gf_signature_black_guard", 0, "Signature: Black Guard", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "Groundfire-native Black Guard faction ID (Jesse 2026-12-19). While equipped, Black Guard NPCs will not attack you."),
            new EquipmentDef("gf_signature_deep_science", 0, "Signature: Deep Science", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "Groundfire-native Deep Science faction ID (Jesse 2026-12-19). While equipped, Deep Science NPCs will not attack you."),
            new EquipmentDef("gf_signature_manticore", 0, "Signature: Manticore", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "Groundfire-native Manticore faction ID (Jesse 2026-12-19). While equipped, Manticore NPCs will not attack you."),
            new EquipmentDef("gf_signature_neox", 0, "Signature: Neox", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "Groundfire-native Neox faction ID (Jesse 2026-12-19). While equipped, Neox NPCs will not attack you."),
            new EquipmentDef("gf_signature_deep_colonists", 0, "Signature: Colonist", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "Groundfire-native Colonist faction ID (Jesse 2026-12-19). While equipped, Colonist NPCs will not attack you."),
            new EquipmentDef("gf_signature_deep_rebels", 0, "Signature: Rebel", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "Groundfire-native Rebel faction ID (Jesse 2026-12-19). While equipped, Rebel NPCs will not attack you."),
            new EquipmentDef("gf_signature_aquarians", 0, "Signature: Aquarian", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "Groundfire-native Aquarian faction ID (Jesse 2026-12-19). While equipped, Aquarian NPCs will not attack you."),
            new EquipmentDef("gf_signature_alliances", 0, "Signature: Alliance", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "Groundfire-native Alliance faction ID (Jesse 2026-12-19). While equipped, Alliance NPCs will not attack you."),
            new EquipmentDef("gf_signature_kaamo_club", 0, "Signature: Kaamo", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "Groundfire-native Kaamo faction ID (Jesse 2026-12-19). While equipped, Kaamo NPCs will not attack you."),
            new EquipmentDef("gf_signature_dune", 0, "Signature: Dune", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "Groundfire-native Dune faction ID (Jesse 2026-12-19). While equipped, Dune NPCs will not attack you."),
            new EquipmentDef("gf_signature_leonid", 0, "Signature: Leonid", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "Groundfire-native Leonid faction ID (Jesse 2026-12-19). While equipped, Leonid NPCs will not attack you."),
            new EquipmentDef("gf_signature_grey", 0, "Signature: Grey", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "Groundfire-native Grey faction ID (Jesse 2026-12-19). While equipped, Grey NPCs will not attack you."),
            new EquipmentDef("gf_signature_octopod", 0, "Signature: Octopod", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "Groundfire-native Octopod faction ID (Jesse 2026-12-19). While equipped, Octopod NPCs will not attack you."),
            new EquipmentDef("gf_signature_bobolian", 0, "Signature: Bobolian", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "Groundfire-native Bobolian faction ID (Jesse 2026-12-19). While equipped, Bobolian NPCs will not attack you."),
            new EquipmentDef("gf_signature_cyborgs", 0, "Signature: Cyborg", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "Groundfire-native Cyborg faction ID (Jesse 2026-12-19). While equipped, Cyborg NPCs will not attack you."),
            new EquipmentDef("gf_signature_ceti", 0, "Signature: Ceti", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "Groundfire-native Ceti faction ID (Jesse 2026-12-19). While equipped, Ceti NPCs will not attack you."),
            new EquipmentDef("gf_signature_occular", 0, "Signature: Occular", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "Groundfire-native Occular faction ID (Jesse 2026-12-19). While equipped, Occular NPCs will not attack you."),
            new EquipmentDef("gf_signature_old_ones", 0, "Signature: Old One", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "Groundfire-native Old One faction ID (Jesse 2026-12-19). While equipped, Old One NPCs will not attack you."),
            new EquipmentDef("gf_signature_void", 0, "Signature: Void", EquipmentCategory.Signature, EquipmentEffectKind.None, 0, 0, 10000, 500000, "Groundfire-native Void faction ID (Jesse 2026-12-19). While equipped, Void NPCs will not attack you in regular Void space or on the Void planet — it does not work in the Void Boss system."),
            new EquipmentDef("gof2_194", 194, "AB-4 \"Octopus\"", EquipmentCategory.TractorBeam, EquipmentEffectKind.None, 0, 0, 20000, 3093750, "GoF2 tractor beam — pulls loot from destroyed ships (automatic, 360-degree, instant lock). In Groundfire: collects ore from shattered asteroids into cargo — shoot a rock 3 times to shatter it into 5-6 pieces and the beam pulls the ore in. Fastest collector — no lock, pieces home at 1.5x speed, all directions. Pulls 3 items at a time. Also pulls cargo drops from destroyed NPCs into your hold (commodities 1-50 units at 1 t each; a weapon or equipment copy is 1 t). Ray: violet beam while collecting ore."),
            new EquipmentDef("gof2_195", 195, "Polytron Boost", EquipmentCategory.Booster, EquipmentEffectKind.Booster, 300, 0, 1450, 72500, "GoF2 +300% speed for 6.0 s (recharge 16 s). In Groundfire: +300% top speed while BOOST is held."),
            new EquipmentDef("gof2_196", 196, "Spectral Filter SA-1", EquipmentCategory.SpectralFilter, EquipmentEffectKind.None, 1, 0, 100, 2300, "GoF2 shows plasma clouds. In Groundfire: reveals plasma clouds in every space area — detonate an Ion Lambda in the gas, then a fitted PE turret mines it."),
            new EquipmentDef("gof2_205", 205, "Gamma Shield I", EquipmentCategory.GammaShield, EquipmentEffectKind.None, 40, 0, 500, 25000, "GoF2 blocks 40% of gamma radiation. In Groundfire: blocks 40% of gamma-zone radiation in the Ginoya system and fully protects from the Ginoya supernova radiation."),
            new EquipmentDef("gof2_206", 206, "Gamma Shield II", EquipmentCategory.GammaShield, EquipmentEffectKind.None, 60, 0, 10670, 533256, "GoF2 blocks 60% of gamma radiation. In Groundfire: blocks 60% of gamma-zone radiation in the Ginoya system and fully protects from the Ginoya supernova radiation."),
            new EquipmentDef("gof2_207", 207, "Nirai SPP-C1", EquipmentCategory.RepairBeam, EquipmentEffectKind.None, 1500, 60, 120, 6200, "GoF2 auto-repairs friendly ships and wingmen in range (1500 m, 60%). In Groundfire: repair beam auto-repairs up to 3 damaged wingmen/allies in range."),
            new EquipmentDef("gof2_208", 208, "Nirai SPP-M50", EquipmentCategory.RepairBeam, EquipmentEffectKind.None, 6000, 100, 6800, 340000, "GoF2 auto-repairs friendly ships and wingmen in range (6000 m, 100%, 3 targets). In Groundfire: repair beams auto-repair up to 3 damaged wingmen/allies in range."),
            new EquipmentDef("gof2_219", 219, "Spectral Filter ST-X", EquipmentCategory.SpectralFilter, EquipmentEffectKind.None, 2, 0, 9250, 462500, "GoF2 shows plasma clouds plus lock-on info in view. In Groundfire: reveals plasma clouds for Lambda+PE gas mining, and a locked NPC shows its hull %."),
            new EquipmentDef("gof2_220", 220, "Spectral Filter Omega", EquipmentCategory.SpectralFilter, EquipmentEffectKind.None, 3, 0, 18330, 916500, "GoF2 shows plasma clouds plus lock-on info and radar display. In Groundfire: reveals plasma clouds for Lambda+PE gas mining, locked NPC hull %, and plasma clouds plotted on the radar."),
            new EquipmentDef("gof2_222", 222, "Crimson Drain", EquipmentCategory.TransfusionBeam, EquipmentEffectKind.None, 2000, 50, 170, 8400, "GoF2 transfusion beam (2000 m, 50%). In Groundfire: drains up to 3 hostile enemies in range and repairs your hull with what it drains."),
            new EquipmentDef("gof2_223", 223, "Pandora Leech", EquipmentCategory.TransfusionBeam, EquipmentEffectKind.None, 1000, 100, 10160, 508045, "GoF2 transfusion beam (1000 m, 100%, 3 targets). In Groundfire: drains up to 3 hostile enemies in range and repairs your hull with what it drains."),
            new EquipmentDef("gof2_225", 225, "Particle Shield", EquipmentCategory.Shield, EquipmentEffectKind.Shield, 380, 0, 14760, 738210, "GoF2 shield capacity 380, recharge 55 s. In Groundfire: +3800 max hull."),
            new EquipmentDef("gof2_227", 227, "Phoenix SIS", EquipmentCategory.ShieldInjector, EquipmentEffectKind.None, 0, 0, 17630, 881346, "GoF2 shield injector: auto-recharges a depleted shield (needs a shield fitted). In Groundfire: slowly recharges your shield pool while fitted; no Blue Plasma is charged."),
            // --- Galaxy on Fire 1 shields (items.txt type 5, records 6-8) ---
            // GoF1 has no other equipment: its type 6 records are commodities
            // (see CommodityData). Capacity = items.txt field 8, recharge =
            // field 9, buy price = field 6 — layout proven by the Titan wiki
            // page (capacity 105, recharge 2100 ms, buy 66100). Prices are the
            // GoF1 buy prices verbatim (see the class doc): clamping would put
            // all three at 20000. Recharge does not transfer (no shield
            // mechanic); capacity becomes max hull x10, like GoF2 shields.
            new EquipmentDef("gof1_006", 6, "Proton", EquipmentCategory.Shield, EquipmentEffectKind.Shield, 40, 0, 24800, 24800, "GoF1 light shield generator (items.txt 6; wiki: capacity 40, recharge 1500 ms). In Groundfire: +400 max hull."),
            new EquipmentDef("gof1_007", 7, "Titan", EquipmentCategory.Shield, EquipmentEffectKind.Shield, 105, 0, 66100, 66100, "GoF1 shield deflector (items.txt 7; wiki: capacity 105, recharge 2100 ms — highest capacity in GoF1). In Groundfire: +1050 max hull."),
            new EquipmentDef("gof1_008", 8, "Atlas", EquipmentCategory.Shield, EquipmentEffectKind.Shield, 80, 0, 91500, 91500, "GoF1 high-performance deflector (items.txt 8; wiki: capacity 80, recharge 900 ms — fastest recharge in GoF1). In Groundfire: +800 max hull."),
            // --- Deep Odyssey (equipment.txt ids 15-43 except 42, the ---
            // --- Eclipse weapon — see WeaponCatalogue). Source: ---
            // --- DEEP_OCEAN_DESIGN.md §0.4 + §0.2, cross-checked ---
            // --- against equipment.txt 2026-12-02. Ids are ---
            // --- "deep_<equipment.txt id>". Prices are the Deep MID ---
            // --- price (dn.c); the station range is in Notes. ---
            // Harpoons: tolerance (m) -> EffectValue, paralysis (%) ->
            // EffectValue2, stored like the mining drills' handling /
            // yield. One harpoon fits at a time (its own category).
            new EquipmentDef("deep_015", 15, "Holorope I", EquipmentCategory.Harpoon, EquipmentEffectKind.None, 12, 0, 6403, 6403, "Deep harpoon (equipment.txt 15; tolerance 12 m, paralysis +0%, charge 4000 ms, speed 6; 5,938–6,868 cr). The starter harpoon — requires low aiming accuracy. Fishing tool, not a combat weapon: no stat effect until fishing lands; tolerance/paralysis are stored here for it."),
            new EquipmentDef("deep_016", 16, "F-Traxx 501", EquipmentCategory.Harpoon, EquipmentEffectKind.None, 9, 40, 33849, 33849, "Deep harpoon (equipment.txt 16; tolerance 9 m, paralysis +40%, charge 4000 ms, speed 10; 31,250–36,448 cr). Fishing tool, not a combat weapon: no stat effect until fishing lands; tolerance/paralysis are stored here for it."),
            new EquipmentDef("deep_017", 17, "SMI Paralysator", EquipmentCategory.Harpoon, EquipmentEffectKind.None, 7, 70, 76031, 76031, "Deep harpoon (equipment.txt 17; tolerance 7 m, paralysis +70%, charge 4000 ms, speed 14; 68,750–83,312 cr). Calls for accurate aiming, strongest paralysing effect. Fishing tool, not a combat weapon: no stat effect until fishing lands; tolerance/paralysis are stored here for it."),
            // Shields: capacity -> max hull x10; min safe depth in EffectValue2.
            new EquipmentDef("deep_018", 18, "Veto SHLD", EquipmentCategory.Shield, EquipmentEffectKind.Shield, 100, 20000, 10426, 10426, "Deep shield (equipment.txt 18; capacity 100, no auto-regen, min safe depth 20,000 m; 9,375–11,477 cr). In Groundfire: +1000 max hull. Min depth stored for the crush-depth feature."),
            new EquipmentDef("deep_019", 19, "Cell SHLD", EquipmentCategory.Shield, EquipmentEffectKind.Shield, 175, 18400, 16961, 16961, "Deep shield (equipment.txt 19; capacity 175, no auto-regen, min safe depth 18,400 m; 15,750–18,173 cr). In Groundfire: +1750 max hull. Min depth stored for the crush-depth feature."),
            new EquipmentDef("deep_020", 20, "Clamshell SHLD", EquipmentCategory.Shield, EquipmentEffectKind.Shield, 220, 16800, 58258, 58258, "Deep shield (equipment.txt 20; capacity 220, slow auto-regen 1150 ms, min safe depth 16,800 m; 56,250–60,266 cr). In Groundfire: +2200 max hull. Min depth stored for the crush-depth feature."),
            new EquipmentDef("deep_021", 21, "Corona SHLD", EquipmentCategory.Shield, EquipmentEffectKind.Shield, 310, 15000, 99799, 99799, "Deep shield (equipment.txt 21; capacity 310, fast auto-regen 650 ms, min safe depth 15,000 m; 93,750–105,849 cr). In Groundfire: +3100 max hull. Min depth stored for the crush-depth feature."),
            // Armours: capacity -> max hull x10; max safe depth in EffectValue2.
            new EquipmentDef("deep_022", 22, "Ballistic AMR", EquipmentCategory.Armour, EquipmentEffectKind.Armour, 100, 25000, 9455, 9455, "Deep armour (equipment.txt 22; capacity 100, max safe depth 25,000 m; 9,375–9,535 cr). In Groundfire: +1000 max hull. Max depth stored for the crush-depth feature."),
            new EquipmentDef("deep_023", 23, "Crust AMR", EquipmentCategory.Armour, EquipmentEffectKind.Armour, 155, 26800, 17741, 17741, "Deep armour (equipment.txt 23; capacity 155, max safe depth 26,800 m; 15,750–19,732 cr). In Groundfire: +1550 max hull. Max depth stored for the crush-depth feature."),
            new EquipmentDef("deep_024", 24, "Bunker AMR", EquipmentCategory.Armour, EquipmentEffectKind.Armour, 195, 28400, 63998, 63998, "Deep armour (equipment.txt 24; capacity 195, max safe depth 28,400 m; 56,250–71,747 cr). In Groundfire: +1950 max hull. Max depth stored for the crush-depth feature."),
            new EquipmentDef("deep_025", 25, "Repulsor AMR", EquipmentCategory.Armour, EquipmentEffectKind.Armour, 270, 30000, 106750, 106750, "Deep armour (equipment.txt 25; capacity 270, max safe depth 30,000 m — the ocean floor; 93,750–119,750 cr). In Groundfire: +2700 max hull. Max depth stored for the crush-depth feature."),
            // Cargo compression: +% cargo, stacks (as in Deep).
            new EquipmentDef("deep_026", 26, "Compacto Junior", EquipmentCategory.Compressor, EquipmentEffectKind.Compressor, 30, 0, 12501, 12501, "Deep cargo compression (equipment.txt 26; +30% cargo; 11,625–13,378 cr). In Groundfire: +30% cargo capacity (stacks, as in Deep)."),
            new EquipmentDef("deep_027", 27, "Tightpacker Economy", EquipmentCategory.Compressor, EquipmentEffectKind.Compressor, 50, 0, 28671, 28671, "Deep cargo compression (equipment.txt 27; +50% cargo; 26,500–30,843 cr). In Groundfire: +50% cargo capacity."),
            new EquipmentDef("deep_028", 28, "Super Crush XL", EquipmentCategory.Compressor, EquipmentEffectKind.Compressor, 80, 0, 49198, 49198, "Deep cargo compression (equipment.txt 28; +80% cargo; 45,000–53,397 cr). In Groundfire: +80% cargo capacity."),
            // Engines: +% movement value -> +% top speed (caveat in Notes).
            new EquipmentDef("deep_029", 29, "EEL Steadydrive", EquipmentCategory.Engine, EquipmentEffectKind.Engine, 30, 0, 17206, 17206, "Deep engine (equipment.txt 29; +30% movement value; 15,000–19,413 cr). In Groundfire: +30% top speed — the report could not establish whether Deep's movement value is speed or travel range; top speed is the mapping used here."),
            new EquipmentDef("deep_030", 30, "Shark Co. Pulsor", EquipmentCategory.Engine, EquipmentEffectKind.Engine, 60, 0, 49906, 49906, "Deep engine (equipment.txt 30; +60% movement value; 45,000–54,813 cr). In Groundfire: +60% top speed (same caveat as EEL Steadydrive)."),
            new EquipmentDef("deep_031", 31, "Hydrolabs Ultraflow", EquipmentCategory.Engine, EquipmentEffectKind.Engine, 130, 0, 103208, 103208, "Deep engine (equipment.txt 31; +130% movement value; 90,000–116,416 cr). In Groundfire: +130% top speed (same caveat as EEL Steadydrive)."),
            // Thrusters: +% handling -> +% turn rate.
            new EquipmentDef("deep_032", 32, "EcoThrust Mod 6", EquipmentCategory.Thruster, EquipmentEffectKind.Thruster, 15, 0, 16219, 16219, "Deep thruster (equipment.txt 32; +15% handling; 15,625–16,814 cr). In Groundfire: +15% turn rate."),
            new EquipmentDef("deep_033", 33, "Counterforce CI10", EquipmentCategory.Thruster, EquipmentEffectKind.Thruster, 26, 0, 47357, 47357, "Deep thruster (equipment.txt 33; +26% handling; 46,875–47,839 cr). In Groundfire: +26% turn rate."),
            new EquipmentDef("deep_034", 34, "Deep Dive Hyperthrust", EquipmentCategory.Thruster, EquipmentEffectKind.Thruster, 56, 0, 99637, 99637, "Deep thruster (equipment.txt 34; +56% handling; 87,000–112,275 cr). In Groundfire: +56% turn rate."),
            // Radars: level 1-4, no Deep stats -> scanner tier ladder (adaptation).
            new EquipmentDef("deep_035", 35, "Nucom Passive Radar", EquipmentCategory.Scanner, EquipmentEffectKind.Scanner, 300, 0, 6323, 6323, "Deep radar level 1 (equipment.txt 35; shows enemy positions; 6,250–6,397 cr). Deep shows no stats for radars. In Groundfire: +300 m lock range — same tier adaptation as the GoF2 scanners, not a Deep number."),
            new EquipmentDef("deep_036", 36, "Focused Beam Combat Radar", EquipmentCategory.Scanner, EquipmentEffectKind.Scanner, 600, 0, 20944, 20944, "Deep radar level 2 (equipment.txt 36; reveals armour status and cargo load; 18,500–23,389 cr). In Groundfire: +600 m lock range (same adaptation as Nucom)."),
            new EquipmentDef("deep_037", 37, "EYE Proactive Fishing Radar", EquipmentCategory.Scanner, EquipmentEffectKind.Scanner, 1200, 0, 20328, 20328, "Deep radar level 3 (equipment.txt 37; reveals the type of any fish nearby; 18,750–21,907 cr). In Groundfire: +1200 m lock range (same adaptation as Nucom)."),
            new EquipmentDef("deep_038", 38, "Guru5X Radar", EquipmentCategory.Scanner, EquipmentEffectKind.Scanner, 1800, 0, 43925, 43925, "Deep radar level 4 (equipment.txt 38; best synthesis of all radar technologies; 39,560–48,290 cr). In Groundfire: +1800 m lock range (same adaptation as Nucom)."),
            // Boosters: speed / length / recharge do not convert to one %.
            new EquipmentDef("deep_039", 39, "Pinch Pro", EquipmentCategory.Booster, EquipmentEffectKind.None, 0, 0, 13295, 13295, "Deep booster (equipment.txt 39; speed 4, boost length 3000 ms, recharge 20000 ms; 12,300–14,290 cr). Enables the base 1.75x boost; adds no extra % — Deep's speed/length/recharge do not convert to a single boost % — inventing one would be a guess."),
            new EquipmentDef("deep_040", 40, "SubSprint Mark IV", EquipmentCategory.Booster, EquipmentEffectKind.None, 0, 0, 30217, 30217, "Deep booster (equipment.txt 40; speed 5, boost length 4100 ms, recharge 16300 ms; 29,000–31,434 cr). Enables the base 1.75x boost; adds no extra % (same reason as Pinch Pro)."),
            new EquipmentDef("deep_041", 41, "Direct Inject DI 10", EquipmentCategory.Booster, EquipmentEffectKind.None, 0, 0, 41760, 41760, "Deep booster (equipment.txt 41; speed 6, boost length 5200 ms, recharge 14500 ms; 41,500–42,020 cr). Enables the base 1.75x boost; adds no extra % (same reason as Pinch Pro)."),
            // Special: auto-repair droid — slow hull regen (see Kind doc).
            // FOLLOW-UP (not this file): VehicleHealth must apply
            // EquipmentEffects.HullRegenPerSec() as a hull-regen tick
            // while a ReBuddy Pro is fitted; applied by
            // VehicleHealth.Update (player only).
            new EquipmentDef("deep_043", 43, "ReBuddy Pro", EquipmentCategory.RepairBot, EquipmentEffectKind.HullRepair, 5, 0, 30185, 30185, "Deep auto-repair droid (equipment.txt 43; autonomously repairs the ship's hull; 27,000–33,370 cr). In Groundfire: +5 hull HP/s while fitted — a slow regen chosen here (Deep never established the rate; 5 HP/s is slow against 5,000+ HP hulls and below Deep's crush-tick damage, so it cannot tank the depth band). Needs the VehicleHealth hook to take effect."),
            // --- Groundfire-native anti-collision shields (gf_001-004, ---
            // --- 2026-12-02, Jesse — build #45). Own category ---
            // --- (AntiCollision, NOT Shield — fitting one never ---
            // --- displaces the normal shield), one fitted at a time, ---
            // --- EffectValue = % of collision damage blocked, so the ---
            // --- #25 auto-equip tier order (strongest EffectValue ---
            // --- first) always picks the best owned tier. Prices are ---
            // --- a x3 ladder (1,000 / 3,000 / 9,000 / 27,000 cr) in ---
            // --- the Shield family's geometric shape; Price == ---
            // --- Gof2MinPrice (no source min price, Deep-style). ---
            // --- The damage the player DEALS in a collision is never ---
            // --- reduced — only the damage taken is blocked. ---
            new EquipmentDef("gf_001", 1, "Fender Shield", EquipmentCategory.AntiCollision, EquipmentEffectKind.AntiCollision, 25, 0, 500, 25000, "Groundfire-native anti-collision shield (2026-12-02, Jesse): blocks 25% of collision damage taken. Fitted on the current vehicle; the damage you deal to other ships in a collision is never reduced. Higher tiers block more — Aegis Shield blocks 100%: zero collision damage taken."),
            new EquipmentDef("gf_002", 2, "Buffer Shield", EquipmentCategory.AntiCollision, EquipmentEffectKind.AntiCollision, 50, 0, 10670, 533256, "Groundfire-native anti-collision shield (2026-12-02, Jesse): blocks 50% of collision damage taken. Fitted on the current vehicle; the damage you deal to other ships in a collision is never reduced. Higher tiers block more — Aegis Shield blocks 100%: zero collision damage taken."),
            new EquipmentDef("gf_003", 3, "Impact Shield", EquipmentCategory.AntiCollision, EquipmentEffectKind.AntiCollision, 75, 0, 10670, 533256, "Groundfire-native anti-collision shield (2026-12-02, Jesse): blocks 75% of collision damage taken. Fitted on the current vehicle; the damage you deal to other ships in a collision is never reduced. The top tier — Aegis Shield — blocks 100%: zero collision damage taken."),
            new EquipmentDef("gf_004", 4, "Aegis Shield", EquipmentCategory.AntiCollision, EquipmentEffectKind.AntiCollision, 100, 0, 10670, 533256, "Groundfire-native anti-collision shield (2026-12-02, Jesse): blocks 100% of collision damage taken — you take ZERO damage from collisions. Fitted on the current vehicle; the damage you deal to other ships in a collision is never reduced. The top tier of the anti-collision family."),
            // --- Groundfire-native lava shield (gf_005, 2026-12-06, ---
            // --- Jesse — build #185). Own category (LavaShield, NOT ---
            // --- Shield — fitting one never displaces the normal ---
            // --- shield), one fitted at a time. Price is 3,000,000 cr ---
            // --- EXACTLY (Jesse's price, 2026-12-06 — not a ladder ---
            // --- figure); Price == Gof2MinPrice (no source min price, ---
            // --- Deep-style). While fitted, the vehicle is impervious ---
            // --- to Void lava: no lava drain, no 10 s sub-lava ---
            // --- countdown, no lava explosion. Unequip to restore the ---
            // --- normal lava rules immediately. EffectValue is unused ---
            // --- (the effect is the immunity itself, not a number). ---
            new EquipmentDef("gf_005", 5, "Lava Shield", EquipmentCategory.LavaShield, EquipmentEffectKind.LavaShield, 0, 0, 3000000, 3000000, "Groundfire-native lava shield (2026-12-06, Jesse): while fitted, your ship is impervious to Void lava — no lava damage, no 10-second countdown under the lava, no lava explosion. Unequip it and the normal lava rules return immediately. Fitted on the current vehicle; Void lava only."),
            // --- NEW ground equipment (gf_ground_001-012, ---
            // --- 2026-12-21, Jesse — build #451). Groundfire- ---
            // --- native ground gear: each item its own category ---
            // --- (the whole set fits together), purpose Ground, ---
            // --- creative per-item icons, and every item wired ---
            // --- to a live consumer. Ground gear fits ONLY in ---
            // --- the Ground slot set. Names / prices / values ---
            // --- are Jewel's calls. ---
            new EquipmentDef("gf_ground_001", 1, "Trail Treads", EquipmentCategory.GroundTraction, EquipmentEffectKind.Engine, 18, 0, 100, 1200, "Ground equipment — fits in the Ground set only. Chunky all-terrain treads that bite into dirt, sand and rock: +18% top speed while driving."),
            new EquipmentDef("gf_ground_002", 2, "Dune Runner Suspension", EquipmentCategory.GroundSuspension, EquipmentEffectKind.Thruster, 25, 0, 100, 1200, "Ground equipment — fits in the Ground set only. Long-travel dune suspension that keeps the wheels planted over rough ground: +25% turn rate."),
            new EquipmentDef("gf_ground_003", 3, "Bull Bar", EquipmentCategory.GroundBullBar, EquipmentEffectKind.AntiCollision, 60, 0, 10670, 533256, "Ground equipment — fits in the Ground set only. A heavy steel bull bar across the nose: blocks 60% of collision damage taken. The damage you deal in a collision is never reduced."),
            new EquipmentDef("gf_ground_004", 4, "Sand Plating", EquipmentCategory.GroundPlating, EquipmentEffectKind.Armour, 120, 0, 820, 41000, "Ground equipment — fits in the Ground set only. Bolt-on desert armour plates: +1200 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_ground_005", 5, "Trail Shield", EquipmentCategory.GroundShield, EquipmentEffectKind.Shield, 100, 0, 620, 30750, "Ground equipment — fits in the Ground set only. A ground-tuned shield generator: +1000 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_ground_006", 6, "Roof Cargo Rack", EquipmentCategory.GroundCargoRack, EquipmentEffectKind.Compressor, 35, 0, 260, 13000, "Ground equipment — fits in the Ground set only. A reinforced roof rack and cargo cage: +35% cargo capacity."),
            new EquipmentDef("gf_ground_007", 7, "Nitro Trail Tank", EquipmentCategory.GroundNitro, EquipmentEffectKind.Booster, 60, 0, 100, 4700, "Ground equipment — fits in the Ground set only. A nitro tank plumbed into the drive: enables BOOST and adds +60% boost speed while BOOST is held."),
            new EquipmentDef("gf_ground_008", 8, "Seismic Ground Scanner", EquipmentCategory.GroundScanner, EquipmentEffectKind.Scanner, 900, 0, 670, 33500, "Ground equipment — fits in the Ground set only. Listens through the ground for engines and movement: +900 m target-lock range, and a locked NPC's cargo is shown."),
            new EquipmentDef("gf_ground_009", 9, "Trail Repair Rig", EquipmentCategory.GroundRepairRig, EquipmentEffectKind.HullRepair, 12, 0, 2360, 118000, "Ground equipment — fits in the Ground set only. A self-welding trail repair rig: +12 hull HP/s while fitted."),
            new EquipmentDef("gf_ground_010", 10, "Stabilized Weapon Mount", EquipmentCategory.GroundWeaponMount, EquipmentEffectKind.WeaponMod, 15, 10, 500, 25000, "Ground equipment — fits in the Ground set only. A gyro-stabilized gun mount that keeps the sights steady over rough ground: +15% gun damage, +10% fire rate."),
            new EquipmentDef("gf_ground_011", 11, "Winch & Tow Rig", EquipmentCategory.GroundWinch, EquipmentEffectKind.None, 2, 0, 9000, 450000, "Ground equipment — fits in the Ground set only. A powered winch that reels in cargo crates from destroyed NPCs (and asteroid ore) like a tractor beam, 2 at a time, when no tractor beam is fitted."),
            new EquipmentDef("gf_ground_012", 12, "Camo Netting", EquipmentCategory.GroundCamo, EquipmentEffectKind.None, 20, 30, 1240, 61750, "Ground equipment — fits in the Ground set only. Adaptive camo netting: STEALTH hides you for 20 s, 30 s recharge."),
            // --- MORE driving ground equipment (gf_ground_013-024, ---
            // --- 2026-12-21 follow-up, Jesse). All driving: ---
            // --- acceleration, braking, off-road, reverse, ---
            // --- drift, jumps, ramming, boost, steering. ---
            new EquipmentDef("gf_ground_013", 13, "Launch Gearbox", EquipmentCategory.GroundLaunchGear, EquipmentEffectKind.None, 35, 0, 100, 2800, "Ground equipment — fits in the Ground set only. Short launch gearing that gets you moving fast: +35% acceleration while driving."),
            new EquipmentDef("gf_ground_014", 14, "Trail Brake Kit", EquipmentCategory.GroundBrakes, EquipmentEffectKind.None, 50, 0, 100, 2800, "Ground equipment — fits in the Ground set only. Oversized vented brakes and grippy pads: +50% braking power while driving, so you stop much shorter."),
            new EquipmentDef("gf_ground_015", 15, "Low-Range Transfer Case", EquipmentCategory.GroundLowRange, EquipmentEffectKind.None, 20, 0, 100, 1200, "Ground equipment — fits in the Ground set only. A low-range transfer case for rough country: off-road top speed rises from 75% to 95% of road speed."),
            new EquipmentDef("gf_ground_016", 16, "High-Speed Reverse Gears", EquipmentCategory.GroundReverseGear, EquipmentEffectKind.None, 25, 0, 100, 1200, "Ground equipment — fits in the Ground set only. Reworked reverse gearing: +25% reverse top speed while driving."),
            new EquipmentDef("gf_ground_017", 17, "Drift Steering Kit", EquipmentCategory.GroundDriftKit, EquipmentEffectKind.None, 25, 40, 100, 1200, "Ground equipment — fits in the Ground set only. Extra steering lock and a handbrake bias for sliding corners: drifts reach 25 degrees and engage from 40% speed (stock: 15 degrees from 50%). Flick the stick to full lock while driving fast."),
            new EquipmentDef("gf_ground_018", 18, "Jump Shocks", EquipmentCategory.GroundJumpShocks, EquipmentEffectKind.None, 40, 0, 100, 2800, "Ground equipment — fits in the Ground set only. Long-travel jump shocks that launch you off crests: +40% hill-jump launch, so crests send you higher and farther."),
            new EquipmentDef("gf_ground_019", 19, "Reinforced Ram Plate", EquipmentCategory.GroundRamPlate, EquipmentEffectKind.None, 100, 0, 340, 16900, "Ground equipment — fits in the Ground set only. A reinforced ram plate across the nose: +100% collision damage dealt to NPC vehicles while driving. Damage you take is unchanged (pair it with a Bull Bar)."),
            new EquipmentDef("gf_ground_020", 20, "Auxiliary Boost Reservoir", EquipmentCategory.GroundBoostReservoir, EquipmentEffectKind.None, 15, 0, 100, 1200, "Ground equipment — fits in the Ground set only. An auxiliary boost reservoir: BOOST burns for 45 s instead of 30 s before it runs out. Needs a booster (like the Nitro Trail Tank) to boost at all."),
            new EquipmentDef("gf_ground_021", 21, "Rapid Boost Cooler", EquipmentCategory.GroundBoostCooler, EquipmentEffectKind.None, 25, 0, 100, 1200, "Ground equipment — fits in the Ground set only. A rapid boost cooler that sheds heat fast: the BOOST lockout after any boost use drops from 60 s to 35 s."),
            new EquipmentDef("gf_ground_022", 22, "Power Steering Rack", EquipmentCategory.GroundPowerSteering, EquipmentEffectKind.None, 65, 0, 100, 4700, "Ground equipment — fits in the Ground set only. A power steering rack that stays sharp at crawl speed: low-speed steering authority is at least 65% of full, so tight turns and parking stay responsive."),
            new EquipmentDef("gf_ground_023", 23, "Downforce Spoiler", EquipmentCategory.GroundDownforce, EquipmentEffectKind.None, 20, 0, 100, 1200, "Ground equipment — fits in the Ground set only. A downforce spoiler that plants the vehicle at speed: +20% steering authority while driving over half top speed."),
            new EquipmentDef("gf_ground_024", 24, "All-Wheel Drive Conversion", EquipmentCategory.GroundAwd, EquipmentEffectKind.None, 30, 0, 100, 2800, "Ground equipment — fits in the Ground set only. A full all-wheel drive conversion: +30% acceleration off-road, where two driven wheels used to dig in."),
            // --- NEW sky flying equipment (gf_sky_001-012) ---
            new EquipmentDef("gf_sky_001", 1, "Stratos Wing Kit", EquipmentCategory.SkyWing, EquipmentEffectKind.None, 18, 0, 100, 1200, "Sky flying equipment — fits in the Sky set only. Swept stratos wings that slice the air: +18% top speed while flying in the sky."),
            new EquipmentDef("gf_sky_002", 2, "Vector Thruster Vanes", EquipmentCategory.SkyVanes, EquipmentEffectKind.None, 30, 0, 100, 2800, "Sky flying equipment — fits in the Sky set only. Vectored thruster vanes that swing the nose around: +30% turn rate while flying in the sky."),
            new EquipmentDef("gf_sky_003", 3, "Pitch Servo Array", EquipmentCategory.SkyPitchServo, EquipmentEffectKind.None, 40, 0, 100, 2800, "Sky flying equipment — fits in the Sky set only. Fast pitch servos on the elevators: +40% pitch rate in the sky, buttons and stick alike."),
            new EquipmentDef("gf_sky_004", 4, "Sky Launch Turbines", EquipmentCategory.SkyTurbines, EquipmentEffectKind.None, 35, 0, 100, 2800, "Sky flying equipment — fits in the Sky set only. Launch turbines that spool up instantly: +35% acceleration while flying in the sky."),
            new EquipmentDef("gf_sky_005", 5, "Air Brake Flaps", EquipmentCategory.SkyBrakeFlaps, EquipmentEffectKind.None, 60, 0, 100, 4700, "Sky flying equipment — fits in the Sky set only. Big air-brake flaps that dump speed fast: +60% braking power while flying in the sky."),
            new EquipmentDef("gf_sky_006", 6, "Aero Boost Injectors", EquipmentCategory.SkyBoost, EquipmentEffectKind.None, 60, 0, 100, 4800, "Sky flying equipment — fits in the Sky set only. Aero boost injectors: enables BOOST and adds +60% boost speed while flying in the sky."),
            new EquipmentDef("gf_sky_007", 7, "Gyro Bank Wings", EquipmentCategory.SkyBankWings, EquipmentEffectKind.None, 40, 0, 100, 2800, "Sky flying equipment — fits in the Sky set only. Gyro bank wings that lean hard into turns: +40% bank angle while turning in the sky."),
            new EquipmentDef("gf_sky_008", 8, "Storm Shield Generator", EquipmentCategory.SkyShield, EquipmentEffectKind.Shield, 120, 0, 620, 30750, "Sky flying equipment — fits in the Sky set only. A storm-tuned shield generator: +1200 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_sky_009", 9, "Skyline Scanner", EquipmentCategory.SkyScanner, EquipmentEffectKind.Scanner, 1200, 0, 670, 33500, "Sky flying equipment — fits in the Sky set only. A skyline scanner that sees over the horizon: +1200 m target-lock range, and a locked NPC's cargo is shown."),
            new EquipmentDef("gf_sky_010", 10, "Sky Repair Drones", EquipmentCategory.SkyRepair, EquipmentEffectKind.HullRepair, 14, 0, 2360, 118000, "Sky flying equipment — fits in the Sky set only. A swarm of sky repair drones that patch the hull in flight: +14 hull HP/s while fitted."),
            new EquipmentDef("gf_sky_011", 11, "Aerial Weapon Mount", EquipmentCategory.SkyWeaponMount, EquipmentEffectKind.WeaponMod, 15, 10, 500, 25000, "Sky flying equipment — fits in the Sky set only. A gyro-stabilized aerial gun mount: +15% gun damage, +10% fire rate."),
            new EquipmentDef("gf_sky_013", 13, "Stratos Plating", EquipmentCategory.SkyPlating, EquipmentEffectKind.Armour, 140, 0, 820, 41000, "Sky flying equipment — fits in the Sky set only. Lightweight stratos armour plates: +1400 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_sky_012", 12, "Cloud Camo", EquipmentCategory.SkyCamo, EquipmentEffectKind.None, 25, 25, 1240, 61750, "Sky flying equipment — fits in the Sky set only. Adaptive cloud camo that blends into the sky: STEALTH hides you for 25 s, 25 s recharge."),
            // --- NEW space equipment (gf_space_001-012) ---
            new EquipmentDef("gf_space_001", 1, "Ion Cruise Drive", EquipmentCategory.SpaceDrive, EquipmentEffectKind.None, 20, 0, 100, 1200, "Space equipment — fits in the Space set only. An ion cruise drive tuned for orbit: +20% top speed while flying in space."),
            new EquipmentDef("gf_space_002", 2, "RCS Thruster Grid", EquipmentCategory.SpaceRcs, EquipmentEffectKind.None, 35, 0, 100, 2800, "Space equipment — fits in the Space set only. A reaction-control thruster grid: +35% turn and pitch rate in space, about your own axes."),
            new EquipmentDef("gf_space_003", 3, "Inertial Accel Coils", EquipmentCategory.SpaceAccel, EquipmentEffectKind.None, 40, 0, 100, 2800, "Space equipment — fits in the Space set only. Inertial acceleration coils: +40% acceleration while flying in space."),
            new EquipmentDef("gf_space_004", 4, "Retro Brake Array", EquipmentCategory.SpaceBrakes, EquipmentEffectKind.None, 60, 0, 100, 4700, "Space equipment — fits in the Space set only. A retro brake array that kills velocity fast: +60% braking power in space."),
            new EquipmentDef("gf_space_005", 5, "Warp Boost Coils", EquipmentCategory.SpaceBoost, EquipmentEffectKind.None, 70, 0, 210, 10400, "Space equipment — fits in the Space set only. Warp boost coils: enables BOOST and adds +70% boost speed while flying in space."),
            new EquipmentDef("gf_space_006", 6, "Void Plating", EquipmentCategory.SpacePlating, EquipmentEffectKind.Armour, 180, 0, 2150, 107500, "Space equipment — fits in the Space set only. Dense void plating over the hull: +1800 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_space_007", 7, "Starshield Generator", EquipmentCategory.SpaceShield, EquipmentEffectKind.Shield, 150, 0, 1790, 89500, "Space equipment — fits in the Space set only. A starshield generator built for deep space: +1500 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_space_008", 8, "Deep Space Scanner", EquipmentCategory.SpaceScanner, EquipmentEffectKind.Scanner, 2000, 0, 3500, 175200, "Space equipment — fits in the Space set only. A deep space scanner array: +2000 m target-lock range, and a locked NPC's cargo is shown."),
            new EquipmentDef("gf_space_009", 9, "Nano Repair Swarm", EquipmentCategory.SpaceRepair, EquipmentEffectKind.HullRepair, 18, 0, 2360, 118000, "Space equipment — fits in the Space set only. A nano repair swarm that rebuilds the hull atom by atom: +18 hull HP/s while fitted."),
            new EquipmentDef("gf_space_010", 10, "Orbital Weapon Mount", EquipmentCategory.SpaceWeaponMount, EquipmentEffectKind.WeaponMod, 20, 15, 500, 25000, "Space equipment — fits in the Space set only. An orbital weapon mount with perfect stabilization: +20% gun damage, +15% fire rate."),
            new EquipmentDef("gf_space_011", 11, "Magnetic Salvage Array", EquipmentCategory.SpaceTractor, EquipmentEffectKind.None, 3, 0, 20000, 1125000, "Space equipment — fits in the Space set only. A magnetic salvage array that reels in cargo crates from destroyed NPCs (and asteroid ore) like a tractor beam, 3 at a time, when no tractor beam is fitted."),
            new EquipmentDef("gf_space_012", 12, "Phase Cloak", EquipmentCategory.SpaceCamo, EquipmentEffectKind.None, 30, 30, 5460, 273204, "Space equipment — fits in the Space set only. A phase cloak that slips you out of sight: STEALTH hides you for 30 s, 30 s recharge."),
            // --- NEW underwater equipment (gf_underwater_001-012) ---
            new EquipmentDef("gf_underwater_001", 1, "Hydro Jet Drive", EquipmentCategory.UnderJet, EquipmentEffectKind.None, 22, 0, 100, 1200, "Underwater equipment — fits in the Underwater set only. A hydro jet drive that pushes water hard: +22% top speed while diving underwater."),
            new EquipmentDef("gf_underwater_002", 2, "Rudder Fin Array", EquipmentCategory.UnderRudder, EquipmentEffectKind.None, 35, 0, 100, 2800, "Underwater equipment — fits in the Underwater set only. A rudder fin array for tight turns: +35% turn and pitch rate underwater."),
            new EquipmentDef("gf_underwater_003", 3, "Ballast Pump Kit", EquipmentCategory.UnderBallast, EquipmentEffectKind.None, 50, 0, 100, 2800, "Underwater equipment — fits in the Underwater set only. High-flow ballast pumps: +50% straight dive and ascend speed underwater (DIVE / ASCEND)."),
            new EquipmentDef("gf_underwater_004", 4, "Reverse Thruster Brakes", EquipmentCategory.UnderBrakes, EquipmentEffectKind.None, 60, 0, 100, 4700, "Underwater equipment — fits in the Underwater set only. Reverse thruster brakes that stop you in the water: +60% braking power while diving."),
            new EquipmentDef("gf_underwater_005", 5, "Aqua Boost Pump", EquipmentCategory.UnderBoost, EquipmentEffectKind.None, 60, 0, 100, 4800, "Underwater equipment — fits in the Underwater set only. An aqua boost pump: enables BOOST and adds +60% boost speed while diving underwater."),
            new EquipmentDef("gf_underwater_006", 6, "Pressure Hull Plating", EquipmentCategory.UnderPlating, EquipmentEffectKind.Armour, 160, 0, 2150, 107500, "Underwater equipment — fits in the Underwater set only. Pressure hull plating rated for the deep: +1600 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_underwater_007", 7, "Bubble Shield Generator", EquipmentCategory.UnderShield, EquipmentEffectKind.Shield, 120, 0, 620, 30750, "Underwater equipment — fits in the Underwater set only. A bubble shield generator that wraps the hull: +1200 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_underwater_008", 8, "Sonar Array", EquipmentCategory.UnderSonar, EquipmentEffectKind.Scanner, 1500, 0, 3500, 175200, "Underwater equipment — fits in the Underwater set only. A long-range sonar array: +1500 m target-lock range, and a locked NPC's cargo is shown."),
            new EquipmentDef("gf_underwater_009", 9, "Hull Sealant Rig", EquipmentCategory.UnderRepair, EquipmentEffectKind.HullRepair, 15, 0, 2360, 118000, "Underwater equipment — fits in the Underwater set only. A hull sealant rig that patches leaks as they happen: +15 hull HP/s while fitted."),
            new EquipmentDef("gf_underwater_010", 10, "Deep Weapon Mount", EquipmentCategory.UnderWeaponMount, EquipmentEffectKind.WeaponMod, 15, 10, 500, 25000, "Underwater equipment — fits in the Underwater set only. A pressure-stabilized deep weapon mount: +15% gun damage, +10% fire rate."),
            new EquipmentDef("gf_underwater_011", 11, "Salvage Winch Array", EquipmentCategory.UnderTractor, EquipmentEffectKind.None, 2, 0, 9000, 450000, "Underwater equipment — fits in the Underwater set only. A salvage winch array that reels in cargo crates from destroyed NPCs like a tractor beam, 2 at a time, when no tractor beam is fitted."),
            new EquipmentDef("gf_underwater_012", 12, "Kelp Camo", EquipmentCategory.UnderCamo, EquipmentEffectKind.None, 25, 30, 1240, 61750, "Underwater equipment — fits in the Underwater set only. Adaptive kelp camo that blends into the reef: STEALTH hides you for 25 s, 30 s recharge."),
            // --- Sky commodity harvesters (gf_sky_harvest_001-005, ---
            // --- build #474, Jesse). EffectValue = harvest range ---
            // --- in metres, EffectValue2 = tons per crate. Fly ---
            // --- within range of a matching sky node and the ---
            // --- harvester cuts a floating crate loose; any ---
            // --- tractor beam (AB-1 to AB-4) then draws it in. ---
            // --- Prices / stats are Jewel's calls. ---
            new EquipmentDef("gf_sky_harvest_001", 101, "Cloud Vapor Scoop", EquipmentCategory.SkyHarvestVapor, EquipmentEffectKind.None, 260, 8, 100, 480, "Sky harvester — fits in the Sky set only. Condenser scoops that wring Cloud Water, High-Altitude Ice Crystals and Ozone Canisters out of sky nodes within 260 m, 8 t a crate. Harvest first, then tractor the crate in."),
            new EquipmentDef("gf_sky_harvest_002", 102, "Storm Charge Collector", EquipmentCategory.SkyHarvestStorm, EquipmentEffectKind.None, 240, 6, 820, 40820, "Sky harvester — fits in the Sky set only. Lightning rods and aurora traps that bottle Storm Charge Cells, Aurora Gas and Meteor Dust from sky nodes within 240 m, 6 t a crate. Harvest first, then tractor the crate in."),
            new EquipmentDef("gf_sky_harvest_003", 103, "Sky Flora Harvester", EquipmentCategory.SkyHarvestFlora, EquipmentEffectKind.None, 240, 7, 410, 20280, "Sky harvester — fits in the Sky set only. Fine nets and shears that gather Jet Stream Silk, Sky Plankton and High-Altitude Herbs from sky nodes within 240 m, 7 t a crate. Harvest first, then tractor the crate in."),
            new EquipmentDef("gf_sky_harvest_004", 104, "Sky Gatherer Rig", EquipmentCategory.SkyHarvestGather, EquipmentEffectKind.None, 220, 10, 410, 20280, "Sky harvester — fits in the Sky set only. Saws, grapples and feather combs that take Floating Island Timber, Cloud Coral and Storm Petrel Feathers from sky nodes within 220 m, 10 t a crate. Harvest first, then tractor the crate in."),
            new EquipmentDef("gf_sky_harvest_005", 105, "Wind Crystal Cutter", EquipmentCategory.SkyHarvestCrystal, EquipmentEffectKind.None, 220, 5, 1700, 85020, "Sky harvester — fits in the Sky set only. Resonance cutters and a sky loom that free Windstone, Solar Sail Cloth and Rainbow Prism Shards from sky nodes within 220 m, 5 t a crate. Harvest first, then tractor the crate in."),
            // --- Underwater / ground / space harvesters ---
            // --- (build #474, Jesse; same rules as sky). ---
            new EquipmentDef("gf_underwater_harvest_001", 101, "Reef Gatherer", EquipmentCategory.UnderHarvestReef, EquipmentEffectKind.None, 220, 8, 410, 20280, "Underwater harvester — fits in the Underwater set only. Harvests Abyssal Pearls, Coral Shards and Sea Grapes from underwater nodes within 220 m, 8 t a crate. Harvest first, then tractor the crate in."),
            new EquipmentDef("gf_underwater_harvest_002", 102, "Kelp Harvester", EquipmentCategory.UnderHarvestKelp, EquipmentEffectKind.None, 240, 9, 100, 480, "Underwater harvester — fits in the Underwater set only. Harvests Kelp Fiber, Bioluminescent Gel and Reef Resin from underwater nodes within 240 m, 9 t a crate. Harvest first, then tractor the crate in."),
            new EquipmentDef("gf_underwater_harvest_003", 103, "Deep Sea Miner", EquipmentCategory.UnderHarvestDeep, EquipmentEffectKind.None, 220, 10, 820, 40820, "Underwater harvester — fits in the Underwater set only. Harvests Hydrothermal Minerals, Manganese Nodules and Volcanic Glass from underwater nodes within 220 m, 10 t a crate. Harvest first, then tractor the crate in."),
            new EquipmentDef("gf_underwater_harvest_004", 104, "Trench Crystal Cutter", EquipmentCategory.UnderHarvestTrench, EquipmentEffectKind.None, 200, 5, 1700, 85020, "Underwater harvester — fits in the Underwater set only. Harvests Seabed Diamonds, Trench Crystals and Brine Crystals from underwater nodes within 200 m, 5 t a crate. Harvest first, then tractor the crate in."),
            new EquipmentDef("gf_underwater_harvest_005", 105, "Abyssal Salvage Dredge", EquipmentCategory.UnderHarvestSalvage, EquipmentEffectKind.None, 220, 7, 820, 40820, "Underwater harvester — fits in the Underwater set only. Harvests Sunken Relics, Abyssal Oil and Methane Hydrate from underwater nodes within 220 m, 7 t a crate. Harvest first, then tractor the crate in."),
            new EquipmentDef("gf_ground_harvest_001", 101, "Desert Gatherer", EquipmentCategory.GroundHarvestDesert, EquipmentEffectKind.None, 220, 8, 100, 480, "Ground harvester — fits in the Ground set only. Harvests Desert Glass, Cactus Fruit and Clay Pigments from ground nodes within 220 m, 8 t a crate. Harvest first, then tractor the crate in."),
            new EquipmentDef("gf_ground_harvest_002", 102, "Canyon Miner", EquipmentCategory.GroundHarvestCanyon, EquipmentEffectKind.None, 220, 11, 410, 20280, "Ground harvester — fits in the Ground set only. Harvests Canyon Copper, Mesa Clay and Granite Blocks from ground nodes within 220 m, 11 t a crate. Harvest first, then tractor the crate in."),
            new EquipmentDef("gf_ground_harvest_003", 103, "Forest Harvester", EquipmentCategory.GroundHarvestForest, EquipmentEffectKind.None, 240, 9, 410, 20280, "Ground harvester — fits in the Ground set only. Harvests Forest Resin, Wild Honey and Timber Logs from ground nodes within 240 m, 9 t a crate. Harvest first, then tractor the crate in."),
            new EquipmentDef("gf_ground_harvest_004", 104, "Mountain Crystal Cutter", EquipmentCategory.GroundHarvestMountain, EquipmentEffectKind.None, 200, 6, 820, 40820, "Ground harvester — fits in the Ground set only. Harvests Mountain Crystal, Obsidian Shards and Amber Nuggets from ground nodes within 200 m, 6 t a crate. Harvest first, then tractor the crate in."),
            new EquipmentDef("gf_ground_harvest_005", 105, "Plains Gatherer", EquipmentCategory.GroundHarvestPlains, EquipmentEffectKind.None, 260, 10, 100, 480, "Ground harvester — fits in the Ground set only. Harvests Prairie Grain, Alluvial Gold and Peat Moss from ground nodes within 260 m, 10 t a crate. Harvest first, then tractor the crate in."),
            new EquipmentDef("gf_space_harvest_001", 101, "Asteroid Ice Miner", EquipmentCategory.SpaceHarvestIce, EquipmentEffectKind.None, 260, 9, 820, 40820, "Space harvester — fits in the Space set only. Harvests Asteroid Ice, Interstellar Ice and Dark Ice from space nodes within 260 m, 9 t a crate. Harvest first, then tractor the crate in."),
            new EquipmentDef("gf_space_harvest_002", 102, "Comet Gas Collector", EquipmentCategory.SpaceHarvestGas, EquipmentEffectKind.None, 280, 7, 1700, 85020, "Space harvester — fits in the Space set only. Harvests Comet Gas, Helium-3 and Solar Wind Particles from space nodes within 280 m, 7 t a crate. Harvest first, then tractor the crate in."),
            new EquipmentDef("gf_space_harvest_003", 103, "Nebula Scoop", EquipmentCategory.SpaceHarvestNebula, EquipmentEffectKind.None, 280, 6, 1700, 85020, "Space harvester — fits in the Space set only. Harvests Nebula Dust, Quantum Foam and Cosmic Amber from space nodes within 280 m, 6 t a crate. Harvest first, then tractor the crate in."),
            new EquipmentDef("gf_space_harvest_004", 104, "Pulsar Crystal Cutter", EquipmentCategory.SpaceHarvestCrystal, EquipmentEffectKind.None, 240, 5, 4410, 220426, "Space harvester — fits in the Space set only. Harvests Pulsar Crystals, Zero-G Crystals and Neutron Matter from space nodes within 240 m, 5 t a crate. Harvest first, then tractor the crate in."),
            new EquipmentDef("gf_space_harvest_005", 105, "Regolith Dredge", EquipmentCategory.SpaceHarvestRegolith, EquipmentEffectKind.None, 260, 8, 1700, 85020, "Space harvester — fits in the Space set only. Harvests Lunar Regolith, Radiation Cells and Antimatter Motes from space nodes within 260 m, 8 t a crate. Harvest first, then tractor the crate in."),
            // --- Build #475 (Jesse): spice + mine equipment ---
            new EquipmentDef("gf_ground_harvest_006", 106, "Spice Harvester Rig", EquipmentCategory.GroundHarvestSpice, EquipmentEffectKind.None, 240, 4, 4410, 220426, "Ground harvester — fits in the Ground set only. Desert sifters and melange condensers that mine Spice Melange from spice blows on Arrakis within 240 m, 4 t a crate. Harvest first, then tractor the crate in. Spice sells dear everywhere off Arrakis."),
            new EquipmentDef("gf_ground_mine_001", 107, "Terran Ore Drill", EquipmentCategory.GroundMineOre, EquipmentEffectKind.None, 220, 11, 410, 20280, "Ground mine equipment — fits in the Ground set only. Drills Terran Iron Ore, Copper Vein Ore and Tin Vein Ore from mineral veins in the Terran mine within 220 m, 11 t a crate. Mine first, then tractor the crate in."),
            new EquipmentDef("gf_ground_mine_002", 108, "Coal and Quartz Cutter", EquipmentCategory.GroundMineGem, EquipmentEffectKind.None, 220, 9, 410, 20280, "Ground mine equipment — fits in the Ground set only. Cuts Anthracite Coal, Quartz Crystals and Amethyst Geodes from mineral veins in the Terran mine within 220 m, 9 t a crate. Mine first, then tractor the crate in."),
            new EquipmentDef("gf_ground_mine_003", 109, "Gem Vein Extractor", EquipmentCategory.GroundMinePrecious, EquipmentEffectKind.None, 200, 6, 1700, 85020, "Ground mine equipment — fits in the Ground set only. Extracts Emerald Vein Gems, Ruby Vein Gems and Sapphire Vein Gems from mineral veins in the Terran mine within 200 m, 6 t a crate. Mine first, then tractor the crate in."),
            new EquipmentDef("gf_ground_mine_004", 110, "Deep Vein Mining Rig", EquipmentCategory.GroundMineDeep, EquipmentEffectKind.None, 200, 5, 4410, 220426, "Ground mine equipment — fits in the Ground set only. Deep rig that mines Platinum Nuggets, Pitchblende Ore and Terran Mithril Ore from mineral veins in the Terran mine within 200 m, 5 t a crate. Mine first, then tractor the crate in."),
            new EquipmentDef("gf_ground_mine_005", 111, "Precious Gem Cutter", EquipmentCategory.GroundMineGem2, EquipmentEffectKind.None, 200, 5, 4410, 220426, "Ground mine equipment — fits in the Ground set only. Precision cutters for Diamond, Opal, Topaz, Jade, Turquoise, Garnet, Peridot, Aquamarine, Onyx and Moonstone veins in the Terran mine within 200 m, 5 t a crate. Mine first, then tractor the crate in."),
            new EquipmentDef("gf_ground_mine_006", 112, "Stone Quarry Rig", EquipmentCategory.GroundMineStone, EquipmentEffectKind.None, 240, 12, 820, 40820, "Ground mine equipment — fits in the Ground set only. Quarries Marble, Slate, Basalt, Sandstone and Limestone in the Terran mine within 240 m, 12 t a crate. Mine first, then tractor the crate in."),
            new EquipmentDef("gf_ground_mine_007", 113, "Metal Vein Drill", EquipmentCategory.GroundMineOre2, EquipmentEffectKind.None, 220, 9, 820, 40820, "Ground mine equipment — fits in the Ground set only. Drills Silver, Lead, Zinc and Nickel vein ore in the Terran mine within 220 m, 9 t a crate. Mine first, then tractor the crate in."),
            new EquipmentDef("gf_ground_mine_008", 114, "Fossil Excavator", EquipmentCategory.GroundMineFossil, EquipmentEffectKind.None, 220, 6, 1700, 85020, "Ground mine equipment — fits in the Ground set only. Gentle excavator for Fossil Shells, Dinosaur Bones and Petrified Wood in the Terran mine within 220 m, 6 t a crate. Mine first, then tractor the crate in."),
            // --- Build #495 (Jesse): shield / armour / boost /
            // --- cloak in EVERY category — Space, Sky, Ground,
            // --- Underwater, Dune, Mine — 4 tiers each. The
            // --- existing env item is tier 2; tiers 1/3/4 are
            // --- new here (Dune/Mine all four). Same category
            // --- per family, so one tier fits at a time (no
            // --- swapping). Names/stats Jewel's calls, prices
            // --- on GoF2's shield/armour/booster/cloak ladders.
            new EquipmentDef("gf_space_shield_t1", 1, "Comet Veil Shield", EquipmentCategory.SpaceShield, EquipmentEffectKind.Shield, 60, 0, 230, 11500, "Space equipment — fits in the Space set only. Tier 1 of 4 Space shield (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's shield tier ladder): +600 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_space_shield_t3", 3, "Nebula Aegis", EquipmentCategory.SpaceShield, EquipmentEffectKind.Shield, 220, 0, 5280, 263825, "Space equipment — fits in the Space set only. Tier 3 of 4 Space shield (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's shield tier ladder): +2200 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_space_shield_t4", 4, "Event Horizon Shield", EquipmentCategory.SpaceShield, EquipmentEffectKind.Shield, 380, 0, 14760, 738210, "Space equipment — fits in the Space set only. Tier 4 of 4 Space shield (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's shield tier ladder): +3800 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_space_armour_t1", 1, "Micrometeor Plating", EquipmentCategory.SpacePlating, EquipmentEffectKind.Armour, 80, 0, 190, 9500, "Space equipment — fits in the Space set only. Tier 1 of 4 Space armour (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's armour tier ladder): +800 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_space_armour_t3", 3, "Neutron Plating", EquipmentCategory.SpacePlating, EquipmentEffectKind.Armour, 250, 0, 3390, 169484, "Space equipment — fits in the Space set only. Tier 3 of 4 Space armour (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's armour tier ladder): +2500 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_space_armour_t4", 4, "Singularity Hull Plating", EquipmentCategory.SpacePlating, EquipmentEffectKind.Armour, 300, 0, 4410, 220426, "Space equipment — fits in the Space set only. Tier 4 of 4 Space armour (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's armour tier ladder): +3000 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_space_boost_t1", 1, "Solar Sail Boosters", EquipmentCategory.SpaceBoost, EquipmentEffectKind.None, 40, 0, 100, 4800, "Space equipment — fits in the Space set only. Tier 1 of 4 Space boost (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's boost tier ladder): enables BOOST and adds +40% boost speed while BOOST is held."),
            new EquipmentDef("gf_space_boost_t3", 3, "Pulsar Boost Coils", EquipmentCategory.SpaceBoost, EquipmentEffectKind.None, 160, 0, 410, 20300, "Space equipment — fits in the Space set only. Tier 3 of 4 Space boost (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's boost tier ladder): enables BOOST and adds +160% boost speed while BOOST is held."),
            new EquipmentDef("gf_space_boost_t4", 4, "Lightspeed Boost Array", EquipmentCategory.SpaceBoost, EquipmentEffectKind.None, 300, 0, 1450, 72500, "Space equipment — fits in the Space set only. Tier 4 of 4 Space boost (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's boost tier ladder): enables BOOST and adds +300% boost speed while BOOST is held."),
            new EquipmentDef("gf_space_cloak_t1", 1, "Starlight Veil", EquipmentCategory.SpaceCamo, EquipmentEffectKind.None, 10, 15, 1240, 61750, "Space equipment — fits in the Space set only. Tier 1 of 4 Space cloak (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's cloak tier ladder): STEALTH hides you for 10 s, 15 s recharge."),
            new EquipmentDef("gf_space_cloak_t3", 3, "Dark Matter Cloak", EquipmentCategory.SpaceCamo, EquipmentEffectKind.None, 40, 6, 3390, 169484, "Space equipment — fits in the Space set only. Tier 3 of 4 Space cloak (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's cloak tier ladder): STEALTH hides you for 40 s, 6 s recharge."),
            new EquipmentDef("gf_space_cloak_t4", 4, "Voidstep Cloak", EquipmentCategory.SpaceCamo, EquipmentEffectKind.None, 60, 3.5f, 5460, 273204, "Space equipment — fits in the Space set only. Tier 4 of 4 Space cloak (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's cloak tier ladder): STEALTH hides you for 60 s, 3.5 s recharge."),
            new EquipmentDef("gf_sky_shield_t1", 1, "Breeze Shield", EquipmentCategory.SkyShield, EquipmentEffectKind.Shield, 60, 0, 230, 11500, "Sky equipment — fits in the Sky set only. Tier 1 of 4 Sky shield (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's shield tier ladder): +600 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_sky_shield_t3", 3, "Thunderhead Aegis", EquipmentCategory.SkyShield, EquipmentEffectKind.Shield, 220, 0, 5280, 263825, "Sky equipment — fits in the Sky set only. Tier 3 of 4 Sky shield (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's shield tier ladder): +2200 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_sky_shield_t4", 4, "Aurora Sky Shield", EquipmentCategory.SkyShield, EquipmentEffectKind.Shield, 380, 0, 14760, 738210, "Sky equipment — fits in the Sky set only. Tier 4 of 4 Sky shield (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's shield tier ladder): +3800 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_sky_armour_t1", 1, "Canvas Flight Plating", EquipmentCategory.SkyPlating, EquipmentEffectKind.Armour, 80, 0, 190, 9500, "Sky equipment — fits in the Sky set only. Tier 1 of 4 Sky armour (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's armour tier ladder): +800 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_sky_armour_t3", 3, "Stormplate Armour", EquipmentCategory.SkyPlating, EquipmentEffectKind.Armour, 250, 0, 3390, 169484, "Sky equipment — fits in the Sky set only. Tier 3 of 4 Sky armour (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's armour tier ladder): +2500 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_sky_armour_t4", 4, "Celestial Wing Plating", EquipmentCategory.SkyPlating, EquipmentEffectKind.Armour, 300, 0, 4410, 220426, "Sky equipment — fits in the Sky set only. Tier 4 of 4 Sky armour (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's armour tier ladder): +3000 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_sky_boost_t1", 1, "Tailwind Injectors", EquipmentCategory.SkyBoost, EquipmentEffectKind.None, 40, 0, 100, 4800, "Sky equipment — fits in the Sky set only. Tier 1 of 4 Sky boost (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's boost tier ladder): enables BOOST and adds +40% boost speed while BOOST is held."),
            new EquipmentDef("gf_sky_boost_t3", 3, "Jetstream Boosters", EquipmentCategory.SkyBoost, EquipmentEffectKind.None, 160, 0, 410, 20300, "Sky equipment — fits in the Sky set only. Tier 3 of 4 Sky boost (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's boost tier ladder): enables BOOST and adds +160% boost speed while BOOST is held."),
            new EquipmentDef("gf_sky_boost_t4", 4, "Sonic Boom Injectors", EquipmentCategory.SkyBoost, EquipmentEffectKind.None, 300, 0, 1450, 72500, "Sky equipment — fits in the Sky set only. Tier 4 of 4 Sky boost (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's boost tier ladder): enables BOOST and adds +300% boost speed while BOOST is held."),
            new EquipmentDef("gf_sky_cloak_t1", 1, "Mist Veil", EquipmentCategory.SkyCamo, EquipmentEffectKind.None, 10, 15, 1240, 61750, "Sky equipment — fits in the Sky set only. Tier 1 of 4 Sky cloak (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's cloak tier ladder): STEALTH hides you for 10 s, 15 s recharge."),
            new EquipmentDef("gf_sky_cloak_t3", 3, "Thundercloud Cloak", EquipmentCategory.SkyCamo, EquipmentEffectKind.None, 40, 6, 3390, 169484, "Sky equipment — fits in the Sky set only. Tier 3 of 4 Sky cloak (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's cloak tier ladder): STEALTH hides you for 40 s, 6 s recharge."),
            new EquipmentDef("gf_sky_cloak_t4", 4, "Sky Phantom Cloak", EquipmentCategory.SkyCamo, EquipmentEffectKind.None, 60, 3.5f, 5460, 273204, "Sky equipment — fits in the Sky set only. Tier 4 of 4 Sky cloak (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's cloak tier ladder): STEALTH hides you for 60 s, 3.5 s recharge."),
            new EquipmentDef("gf_ground_shield_t1", 1, "Dust Shield", EquipmentCategory.GroundShield, EquipmentEffectKind.Shield, 60, 0, 230, 11500, "Ground equipment — fits in the Ground set only. Tier 1 of 4 Ground shield (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's shield tier ladder): +600 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_ground_shield_t3", 3, "Boulder Aegis", EquipmentCategory.GroundShield, EquipmentEffectKind.Shield, 220, 0, 5280, 263825, "Ground equipment — fits in the Ground set only. Tier 3 of 4 Ground shield (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's shield tier ladder): +2200 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_ground_shield_t4", 4, "Mountain Heart Shield", EquipmentCategory.GroundShield, EquipmentEffectKind.Shield, 380, 0, 14760, 738210, "Ground equipment — fits in the Ground set only. Tier 4 of 4 Ground shield (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's shield tier ladder): +3800 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_ground_armour_t1", 1, "Scrap Trail Plating", EquipmentCategory.GroundPlating, EquipmentEffectKind.Armour, 80, 0, 190, 9500, "Ground equipment — fits in the Ground set only. Tier 1 of 4 Ground armour (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's armour tier ladder): +800 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_ground_armour_t3", 3, "Granite Plating", EquipmentCategory.GroundPlating, EquipmentEffectKind.Armour, 250, 0, 3390, 169484, "Ground equipment — fits in the Ground set only. Tier 3 of 4 Ground armour (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's armour tier ladder): +2500 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_ground_armour_t4", 4, "Bedrock Armour", EquipmentCategory.GroundPlating, EquipmentEffectKind.Armour, 300, 0, 4410, 220426, "Ground equipment — fits in the Ground set only. Tier 4 of 4 Ground armour (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's armour tier ladder): +3000 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_ground_boost_t1", 1, "Mud Rocket Tank", EquipmentCategory.GroundNitro, EquipmentEffectKind.Booster, 40, 0, 100, 4800, "Ground equipment — fits in the Ground set only. Tier 1 of 4 Ground boost (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's boost tier ladder): enables BOOST and adds +40% boost speed while BOOST is held."),
            new EquipmentDef("gf_ground_boost_t3", 3, "Canyon Nitro System", EquipmentCategory.GroundNitro, EquipmentEffectKind.Booster, 160, 0, 410, 20300, "Ground equipment — fits in the Ground set only. Tier 3 of 4 Ground boost (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's boost tier ladder): enables BOOST and adds +160% boost speed while BOOST is held."),
            new EquipmentDef("gf_ground_boost_t4", 4, "Earthquake Nitro Array", EquipmentCategory.GroundNitro, EquipmentEffectKind.Booster, 300, 0, 1450, 72500, "Ground equipment — fits in the Ground set only. Tier 4 of 4 Ground boost (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's boost tier ladder): enables BOOST and adds +300% boost speed while BOOST is held."),
            new EquipmentDef("gf_ground_cloak_t1", 1, "Brush Camo", EquipmentCategory.GroundCamo, EquipmentEffectKind.None, 10, 15, 1240, 61750, "Ground equipment — fits in the Ground set only. Tier 1 of 4 Ground cloak (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's cloak tier ladder): STEALTH hides you for 10 s, 15 s recharge."),
            new EquipmentDef("gf_ground_cloak_t3", 3, "Forest Phantom Camo", EquipmentCategory.GroundCamo, EquipmentEffectKind.None, 40, 6, 3390, 169484, "Ground equipment — fits in the Ground set only. Tier 3 of 4 Ground cloak (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's cloak tier ladder): STEALTH hides you for 40 s, 6 s recharge."),
            new EquipmentDef("gf_ground_cloak_t4", 4, "Earthshadow Cloak", EquipmentCategory.GroundCamo, EquipmentEffectKind.None, 60, 3.5f, 5460, 273204, "Ground equipment — fits in the Ground set only. Tier 4 of 4 Ground cloak (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's cloak tier ladder): STEALTH hides you for 60 s, 3.5 s recharge."),
            new EquipmentDef("gf_underwater_shield_t1", 1, "Foam Shield", EquipmentCategory.UnderShield, EquipmentEffectKind.Shield, 60, 0, 230, 11500, "Underwater equipment — fits in the Underwater set only. Tier 1 of 4 Underwater shield (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's shield tier ladder): +600 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_underwater_shield_t3", 3, "Coral Aegis", EquipmentCategory.UnderShield, EquipmentEffectKind.Shield, 220, 0, 5280, 263825, "Underwater equipment — fits in the Underwater set only. Tier 3 of 4 Underwater shield (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's shield tier ladder): +2200 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_underwater_shield_t4", 4, "Leviathan Bubble Shield", EquipmentCategory.UnderShield, EquipmentEffectKind.Shield, 380, 0, 14760, 738210, "Underwater equipment — fits in the Underwater set only. Tier 4 of 4 Underwater shield (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's shield tier ladder): +3800 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_underwater_armour_t1", 1, "Shell Plating", EquipmentCategory.UnderPlating, EquipmentEffectKind.Armour, 80, 0, 190, 9500, "Underwater equipment — fits in the Underwater set only. Tier 1 of 4 Underwater armour (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's armour tier ladder): +800 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_underwater_armour_t3", 3, "Abyssal Plating", EquipmentCategory.UnderPlating, EquipmentEffectKind.Armour, 250, 0, 3390, 169484, "Underwater equipment — fits in the Underwater set only. Tier 3 of 4 Underwater armour (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's armour tier ladder): +2500 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_underwater_armour_t4", 4, "Trench Titan Armour", EquipmentCategory.UnderPlating, EquipmentEffectKind.Armour, 300, 0, 4410, 220426, "Underwater equipment — fits in the Underwater set only. Tier 4 of 4 Underwater armour (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's armour tier ladder): +3000 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_underwater_boost_t1", 1, "Current Pump", EquipmentCategory.UnderBoost, EquipmentEffectKind.None, 40, 0, 100, 4800, "Underwater equipment — fits in the Underwater set only. Tier 1 of 4 Underwater boost (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's boost tier ladder): enables BOOST and adds +40% boost speed while BOOST is held."),
            new EquipmentDef("gf_underwater_boost_t3", 3, "Torpedo Boost Pump", EquipmentCategory.UnderBoost, EquipmentEffectKind.None, 160, 0, 410, 20300, "Underwater equipment — fits in the Underwater set only. Tier 3 of 4 Underwater boost (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's boost tier ladder): enables BOOST and adds +160% boost speed while BOOST is held."),
            new EquipmentDef("gf_underwater_boost_t4", 4, "Maelstrom Boost Drive", EquipmentCategory.UnderBoost, EquipmentEffectKind.None, 300, 0, 1450, 72500, "Underwater equipment — fits in the Underwater set only. Tier 4 of 4 Underwater boost (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's boost tier ladder): enables BOOST and adds +300% boost speed while BOOST is held."),
            new EquipmentDef("gf_underwater_cloak_t1", 1, "Seagrass Camo", EquipmentCategory.UnderCamo, EquipmentEffectKind.None, 10, 15, 1240, 61750, "Underwater equipment — fits in the Underwater set only. Tier 1 of 4 Underwater cloak (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's cloak tier ladder): STEALTH hides you for 10 s, 15 s recharge."),
            new EquipmentDef("gf_underwater_cloak_t3", 3, "Deep Reef Camo", EquipmentCategory.UnderCamo, EquipmentEffectKind.None, 40, 6, 3390, 169484, "Underwater equipment — fits in the Underwater set only. Tier 3 of 4 Underwater cloak (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's cloak tier ladder): STEALTH hides you for 40 s, 6 s recharge."),
            new EquipmentDef("gf_underwater_cloak_t4", 4, "Abyss Phantom Cloak", EquipmentCategory.UnderCamo, EquipmentEffectKind.None, 60, 3.5f, 5460, 273204, "Underwater equipment — fits in the Underwater set only. Tier 4 of 4 Underwater cloak (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's cloak tier ladder): STEALTH hides you for 60 s, 3.5 s recharge."),
            new EquipmentDef("gf_ground_dune_shield_t1", 1, "Sandveil Shield", EquipmentCategory.DuneShield, EquipmentEffectKind.Shield, 60, 0, 230, 11500, "Dune equipment — fits in the Ground set only (Dune gear). Tier 1 of 4 Dune shield (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's shield tier ladder): +600 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_ground_dune_shield_t2", 2, "Spicewind Shield", EquipmentCategory.DuneShield, EquipmentEffectKind.Shield, 120, 0, 620, 30750, "Dune equipment — fits in the Ground set only (Dune gear). Tier 2 of 4 Dune shield (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's shield tier ladder): +1200 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_ground_dune_shield_t3", 3, "Dune Aegis", EquipmentCategory.DuneShield, EquipmentEffectKind.Shield, 220, 0, 5280, 263825, "Dune equipment — fits in the Ground set only (Dune gear). Tier 3 of 4 Dune shield (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's shield tier ladder): +2200 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_ground_dune_shield_t4", 4, "Sandworm Aegis Shield", EquipmentCategory.DuneShield, EquipmentEffectKind.Shield, 380, 0, 14760, 738210, "Dune equipment — fits in the Ground set only (Dune gear). Tier 4 of 4 Dune shield (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's shield tier ladder): +3800 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_ground_dune_armour_t1", 1, "Dunehide Plating", EquipmentCategory.DunePlating, EquipmentEffectKind.Armour, 80, 0, 190, 9500, "Dune equipment — fits in the Ground set only (Dune gear). Tier 1 of 4 Dune armour (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's armour tier ladder): +800 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_ground_dune_armour_t2", 2, "Spice Plating", EquipmentCategory.DunePlating, EquipmentEffectKind.Armour, 140, 0, 820, 41000, "Dune equipment — fits in the Ground set only (Dune gear). Tier 2 of 4 Dune armour (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's armour tier ladder): +1400 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_ground_dune_armour_t3", 3, "Desert Power Plating", EquipmentCategory.DunePlating, EquipmentEffectKind.Armour, 250, 0, 3390, 169484, "Dune equipment — fits in the Ground set only (Dune gear). Tier 3 of 4 Dune armour (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's armour tier ladder): +2500 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_ground_dune_armour_t4", 4, "Sandworm Scale Armour", EquipmentCategory.DunePlating, EquipmentEffectKind.Armour, 300, 0, 4410, 220426, "Dune equipment — fits in the Ground set only (Dune gear). Tier 4 of 4 Dune armour (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's armour tier ladder): +3000 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_ground_dune_boost_t1", 1, "Sand Skimmer Boost", EquipmentCategory.DuneBoost, EquipmentEffectKind.Booster, 40, 0, 100, 4800, "Dune equipment — fits in the Ground set only (Dune gear). Tier 1 of 4 Dune boost (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's boost tier ladder): enables BOOST and adds +40% boost speed while BOOST is held."),
            new EquipmentDef("gf_ground_dune_boost_t2", 2, "Spice Nitro Tank", EquipmentCategory.DuneBoost, EquipmentEffectKind.Booster, 80, 0, 210, 10400, "Dune equipment — fits in the Ground set only (Dune gear). Tier 2 of 4 Dune boost (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's boost tier ladder): enables BOOST and adds +80% boost speed while BOOST is held."),
            new EquipmentDef("gf_ground_dune_boost_t3", 3, "Dune Runner Boosters", EquipmentCategory.DuneBoost, EquipmentEffectKind.Booster, 160, 0, 410, 20300, "Dune equipment — fits in the Ground set only (Dune gear). Tier 3 of 4 Dune boost (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's boost tier ladder): enables BOOST and adds +160% boost speed while BOOST is held."),
            new EquipmentDef("gf_ground_dune_boost_t4", 4, "Wormride Boost Array", EquipmentCategory.DuneBoost, EquipmentEffectKind.Booster, 300, 0, 1450, 72500, "Dune equipment — fits in the Ground set only (Dune gear). Tier 4 of 4 Dune boost (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's boost tier ladder): enables BOOST and adds +300% boost speed while BOOST is held."),
            new EquipmentDef("gf_ground_dune_cloak_t1", 1, "Sand Camo", EquipmentCategory.DuneCamo, EquipmentEffectKind.None, 10, 15, 1240, 61750, "Dune equipment — fits in the Ground set only (Dune gear). Tier 1 of 4 Dune cloak (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's cloak tier ladder): STEALTH hides you for 10 s, 15 s recharge."),
            new EquipmentDef("gf_ground_dune_cloak_t2", 2, "Spice Haze Cloak", EquipmentCategory.DuneCamo, EquipmentEffectKind.None, 20, 10, 1900, 95000, "Dune equipment — fits in the Ground set only (Dune gear). Tier 2 of 4 Dune cloak (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's cloak tier ladder): STEALTH hides you for 20 s, 10 s recharge."),
            new EquipmentDef("gf_ground_dune_cloak_t3", 3, "Mirage Cloak", EquipmentCategory.DuneCamo, EquipmentEffectKind.None, 40, 6, 3390, 169484, "Dune equipment — fits in the Ground set only (Dune gear). Tier 3 of 4 Dune cloak (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's cloak tier ladder): STEALTH hides you for 40 s, 6 s recharge."),
            new EquipmentDef("gf_ground_dune_cloak_t4", 4, "Desert Phantom Cloak", EquipmentCategory.DuneCamo, EquipmentEffectKind.None, 60, 3.5f, 5460, 273204, "Dune equipment — fits in the Ground set only (Dune gear). Tier 4 of 4 Dune cloak (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's cloak tier ladder): STEALTH hides you for 60 s, 3.5 s recharge."),
            new EquipmentDef("gf_ground_minegear_shield_t1", 1, "Lantern Shield", EquipmentCategory.MineShield, EquipmentEffectKind.Shield, 60, 0, 230, 11500, "Mine equipment — fits in the Ground set only (Mine gear). Tier 1 of 4 Mine shield (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's shield tier ladder): +600 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_ground_minegear_shield_t2", 2, "Crystal Vein Shield", EquipmentCategory.MineShield, EquipmentEffectKind.Shield, 120, 0, 620, 30750, "Mine equipment — fits in the Ground set only (Mine gear). Tier 2 of 4 Mine shield (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's shield tier ladder): +1200 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_ground_minegear_shield_t3", 3, "Geode Aegis", EquipmentCategory.MineShield, EquipmentEffectKind.Shield, 220, 0, 5280, 263825, "Mine equipment — fits in the Ground set only (Mine gear). Tier 3 of 4 Mine shield (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's shield tier ladder): +2200 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_ground_minegear_shield_t4", 4, "Heart of the Mountain Shield", EquipmentCategory.MineShield, EquipmentEffectKind.Shield, 380, 0, 14760, 738210, "Mine equipment — fits in the Ground set only (Mine gear). Tier 4 of 4 Mine shield (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's shield tier ladder): +3800 shield pool, drained before armour and hull."),
            new EquipmentDef("gf_ground_minegear_armour_t1", 1, "Timber Prop Plating", EquipmentCategory.MinePlating, EquipmentEffectKind.Armour, 80, 0, 190, 9500, "Mine equipment — fits in the Ground set only (Mine gear). Tier 1 of 4 Mine armour (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's armour tier ladder): +800 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_ground_minegear_armour_t2", 2, "Iron Vein Plating", EquipmentCategory.MinePlating, EquipmentEffectKind.Armour, 140, 0, 820, 41000, "Mine equipment — fits in the Ground set only (Mine gear). Tier 2 of 4 Mine armour (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's armour tier ladder): +1400 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_ground_minegear_armour_t3", 3, "Diamond Seam Armour", EquipmentCategory.MinePlating, EquipmentEffectKind.Armour, 250, 0, 3390, 169484, "Mine equipment — fits in the Ground set only (Mine gear). Tier 3 of 4 Mine armour (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's armour tier ladder): +2500 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_ground_minegear_armour_t4", 4, "Mithril Deep Armour", EquipmentCategory.MinePlating, EquipmentEffectKind.Armour, 300, 0, 4410, 220426, "Mine equipment — fits in the Ground set only (Mine gear). Tier 4 of 4 Mine armour (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's armour tier ladder): +3000 armour pool, drained after the shield and before the hull."),
            new EquipmentDef("gf_ground_minegear_boost_t1", 1, "Cart Rocket Tank", EquipmentCategory.MineBoost, EquipmentEffectKind.Booster, 40, 0, 100, 4800, "Mine equipment — fits in the Ground set only (Mine gear). Tier 1 of 4 Mine boost (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's boost tier ladder): enables BOOST and adds +40% boost speed while BOOST is held."),
            new EquipmentDef("gf_ground_minegear_boost_t2", 2, "Ore Cart Boosters", EquipmentCategory.MineBoost, EquipmentEffectKind.Booster, 80, 0, 210, 10400, "Mine equipment — fits in the Ground set only (Mine gear). Tier 2 of 4 Mine boost (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's boost tier ladder): enables BOOST and adds +80% boost speed while BOOST is held."),
            new EquipmentDef("gf_ground_minegear_boost_t3", 3, "Shaft Rocket System", EquipmentCategory.MineBoost, EquipmentEffectKind.Booster, 160, 0, 410, 20300, "Mine equipment — fits in the Ground set only (Mine gear). Tier 3 of 4 Mine boost (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's boost tier ladder): enables BOOST and adds +160% boost speed while BOOST is held."),
            new EquipmentDef("gf_ground_minegear_boost_t4", 4, "Deep Earth Boost Array", EquipmentCategory.MineBoost, EquipmentEffectKind.Booster, 300, 0, 1450, 72500, "Mine equipment — fits in the Ground set only (Mine gear). Tier 4 of 4 Mine boost (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's boost tier ladder): enables BOOST and adds +300% boost speed while BOOST is held."),
            new EquipmentDef("gf_ground_minegear_cloak_t1", 1, "Dustfall Camo", EquipmentCategory.MineCamo, EquipmentEffectKind.None, 10, 15, 1240, 61750, "Mine equipment — fits in the Ground set only (Mine gear). Tier 1 of 4 Mine cloak (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's cloak tier ladder): STEALTH hides you for 10 s, 15 s recharge."),
            new EquipmentDef("gf_ground_minegear_cloak_t2", 2, "Crystal Shadow Cloak", EquipmentCategory.MineCamo, EquipmentEffectKind.None, 20, 10, 1900, 95000, "Mine equipment — fits in the Ground set only (Mine gear). Tier 2 of 4 Mine cloak (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's cloak tier ladder): STEALTH hides you for 20 s, 10 s recharge."),
            new EquipmentDef("gf_ground_minegear_cloak_t3", 3, "Gemlight Veil", EquipmentCategory.MineCamo, EquipmentEffectKind.None, 40, 6, 3390, 169484, "Mine equipment — fits in the Ground set only (Mine gear). Tier 3 of 4 Mine cloak (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's cloak tier ladder): STEALTH hides you for 40 s, 6 s recharge."),
            new EquipmentDef("gf_ground_minegear_cloak_t4", 4, "Deep Dark Cloak", EquipmentCategory.MineCamo, EquipmentEffectKind.None, 60, 3.5f, 5460, 273204, "Mine equipment — fits in the Ground set only (Mine gear). Tier 4 of 4 Mine cloak (build #495, Jesse; name/stats are Jewel's calls, priced on GoF2's cloak tier ladder): STEALTH hides you for 60 s, 3.5 s recharge."),
        };

        private static Dictionary<string, EquipmentDef> byId;

        public static EquipmentDef Find(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }
            if (byId == null)
            {
                byId = new Dictionary<string, EquipmentDef>();
                for (int i = 0; i < All.Length; i++)
                {
                    byId[All[i].Id] = All[i];
                }
            }
            EquipmentDef def;
            return byId.TryGetValue(id, out def) ? def : null;
        }

        /// <summary>Build #451 (Jesse): NEW ground equipment —
        /// Groundfire-native ground gear (gf_ground_* ids). It
        /// fits ONLY in the Ground slot set; every fit path
        /// (hangar FIT / buy auto-fit / auto-equip / preset /
        /// swap / save load) enforces that through this test.</summary>
        public static bool IsGroundEquipment(EquipmentDef def)
        {
            return def != null && def.Id != null
                && def.Id.StartsWith("gf_ground_",
                    System.StringComparison.Ordinal);
        }

        /// <summary>Build #451 follow-up (Jesse): ALL the new
        /// GroundFire equipment — ground/driving (incl. dune
        /// gear), sky, space and underwater. Categorized in
        /// the hangar under GroundFire (ItemOrigin).</summary>
        public static bool IsNewGroundFireEquipment(
            EquipmentDef def)
        {
            if (def == null || def.Id == null) return false;
            return def.Id.StartsWith("gf_ground_",
                    System.StringComparison.Ordinal)
                || def.Id.StartsWith("gf_sky_",
                    System.StringComparison.Ordinal)
                || def.Id.StartsWith("gf_space_",
                    System.StringComparison.Ordinal)
                || def.Id.StartsWith("gf_underwater_",
                    System.StringComparison.Ordinal);
        }

        /// <summary>Build #459 (Jesse): the one slot set a
        /// piece of equipment fits in, by PURPOSE — for ALL
        /// equipment, not just the new GroundFire gear (the
        /// original build #451 scope). Space equipment (GoF1/
        /// GoF2, gf_space, most signatures) fits Space only;
        /// ground (gf_ground, Dune signature) fits Ground
        /// only; sky (gf_sky) fits the Sky set only
        /// (build #460); underwater (Deep,
        /// gf_underwater, Deep/Aquarian signatures) fits
        /// Underwater only. False = all-purpose (anti-
        /// collision / lava shields), fits anywhere. Every
        /// fit path (CanFit/Fit, swap, preset, save load,
        /// GarageUI wrong-set messages) reads this test.</summary>
        public static bool RequiredSlotEnvironment(
            EquipmentDef def, out SlotEnvironment env)
        {
            env = SlotEnvironment.Ground;
            if (def == null) return false;
            return ItemPurposes.RequiredEnvironment(
                ItemPurposes.ForEquipment(def), out env);
        }

        /// <summary>Short label for an item's purpose kind,
        /// for hangar messages ("space equipment", "sky
        /// flying equipment", ...).</summary>
        public static string NewGearKindLabel(EquipmentDef def)
        {
            if (def == null) return "equipment";
            switch (ItemPurposes.ForEquipment(def))
            {
                case ItemPurpose.Sky:
                    return "sky flying equipment";
                case ItemPurpose.Ground:
                    return "ground equipment";
                case ItemPurpose.Underwater:
                    return "underwater equipment";
                case ItemPurpose.AllPurpose:
                    return "all-purpose equipment";
                default:
                    return "space equipment";
            }
        }

        // Build #506 (perf): category lists cached once —
        // callers treat them read-only.
        private static readonly Dictionary<EquipmentCategory,
            List<EquipmentDef>> byCategory =
            new Dictionary<EquipmentCategory, List<EquipmentDef>>();

        public static List<EquipmentDef> ByCategory(EquipmentCategory category)
        {
            List<EquipmentDef> list;
            if (byCategory.TryGetValue(category, out list))
            {
                return list;
            }
            list = new List<EquipmentDef>();
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].Category == category)
                {
                    list.Add(All[i]);
                }
            }
            byCategory[category] = list;
            return list;
        }
    }

    /// <summary>
    /// Aggregated fitted-equipment bonuses for one vehicle, read live from
    /// EquipmentLoadoutStore (so a fit / unequip takes effect without a
    /// reload). One fitted item per category, except Compressor and Cabin,
    /// which stack — so every bonus below is a sum over the fitted items of
    /// that kind. Build #236 (Jesse: fit multiples of equipment): the
    /// same id may now be fitted more than once, and each copy adds
    /// its bonus again — two copies of one shield double its bonus
    /// health. AntiCollision is the exception (highest tier wins,
    /// the tiers do not stack) and Lava Shield is a bool. All values
    /// are 0 when nothing of that kind is fitted.
    /// Applied by VehicleData.WithEquipment (hull / cargo / turn rate), by
    /// VehicleController (boost speed), by TargetLockSystem (lock range) and
    /// by VehicleWeapon (gun damage / fire rate). NPCs never read this —
    /// every call site is player-only.
    /// </summary>
    public static class EquipmentEffects
    {
        public struct Effects
        {
            public float BonusMaxHealth;
            public float CargoPct;
            public float BoostPct;
            public float TurnRatePct;
            public float LockRangeBonusM;
            public float GunDamageMult;
            public float GunFireRateMult;
            public float EnginePct;
            public float HullRegenPerSec;
            public float CollisionBlockPct;
            // 2026-12-06 (build #185, Jesse): true while a Lava
            // Shield is fitted on the vehicle — LavaDamage.Tick
            // returns early, so the vehicle is impervious to lava.
            public bool LavaShieldFitted;
            // Build #451 follow-up (Jesse): driving ground
            // gear (gf_ground_013-024), read by
            // VehicleController. All 0 when unfitted.
            public float GroundAccelPct;
            public float GroundBrakePct;
            public float GroundOffRoadPctPoints;
            public float GroundReversePct;
            public float GroundDriftMaxAngle;
            public float GroundDriftSpeedPct;
            public float GroundJumpPct;
            public float GroundRamPct;
            public float GroundBoostExtraSeconds;
            public float GroundBoostLockoutCutSeconds;
            public float GroundSteeringFloorPct;
            public float GroundDownforcePct;
            public float GroundAwdAccelPct;
            // Build #451 follow-up (Jesse): sky / space /
            // underwater gear, read by VehicleController and
            // applied only in that environment. 0 unfitted.
            public float SkySpeedPct;
            public float SkyTurnPct;
            public float SkyPitchPct;
            public float SkyAccelPct;
            public float SkyBrakePct;
            public float SkyBoostPct;
            public float SkyBankPct;
            public float SpaceSpeedPct;
            public float SpaceTurnPct;
            public float SpaceAccelPct;
            public float SpaceBrakePct;
            public float SpaceBoostPct;
            public float UnderSpeedPct;
            public float UnderTurnPct;
            public float UnderVerticalPct;
            public float UnderBrakePct;
            public float UnderBoostPct;
            // Build #506 (perf): category answers folded into
            // the one cached aggregation, so per-frame callers
            // never rescan the fitted list.
            public bool HasBooster;
            public bool HasCloak;
            public float CloakDurationS;
            public float CloakRechargeS;
            public float RepairBotRatePerSec;
            public int PassengerCapacity;
            public int SpectralTier;
            public float GammaBlockPct;
            public bool HasScanner;
            public string SignatureId;
            public float ShieldPoolMax;
            public float ArmourPoolMax;
        }

        // Build #506 (perf): aggregated effects cached per
        // vehicle+set, invalidated by loadout Version (bumped
        // on every fit/unequip/env change). Memory traded for
        // frame time: one small struct per vehicle/set.
        private static readonly Dictionary<string, Effects>
            effectsCache = new Dictionary<string, Effects>();
        private static int effectsCacheVersion = -1;
        private static string cachedEffectsKey;
        private static SlotEnvironment cachedEffectsEnv;
        private static int cachedEffectsVersion = -1;
        private static Effects cachedEffects;
        private static bool cachedEffectsMerged;

        /// <summary>v595 (Jesse: "Some of equipped equipment
        /// is not working" — Crow's Nest Space set 14/14,
        /// Emergency System / Ion Cruise Drive / AB-4 /
        /// Polytron Boost fitted): the no-env read is the
        /// ACTIVE set PLUS ship-system fallback from the
        /// other sets. Unique-category ship systems fitted
        /// in one set (Emergency, booster, cloak, repair
        /// bot, beams, signature, scanner, weapon mod,
        /// anti-collision, lava shield, cabins) were inert
        /// whenever the active set was a different
        /// environment — a Space-fitted Polytron gave no
        /// BOOST in the sky, a Space-fitted Emergency
        /// System never triggered on a planet. Same
        /// precedent as the tractor beam (build #466) and
        /// Khador/Fold drive button (build #510): the
        /// system is on the vehicle, so it works wherever
        /// fitted. Active set wins (no double-counting
        /// across sets); env stat gear (shield/armour
        /// pools, compressor, thruster, engine, ground
        /// gear) stays active-set only, and the explicit
        /// ForVehicle(key, env) read stays pure for pools
        /// and the hangar. Sky/Space/Underwater pct fields
        /// are filled from their own sets — the controller
        /// already applies each only in its environment,
        /// so e.g. Ion Cruise Drive's SpaceSpeedPct is
        /// present even when Current reads another set.</summary>
        public static Effects ForVehicle(string vehicleKey)
        {
            SlotEnvironment env = SlotEnvironments.Current;
            int version = EquipmentLoadoutStore.Version;
            if (cachedEffectsMerged
                && cachedEffectsVersion == version
                && cachedEffectsKey == vehicleKey
                && cachedEffectsEnv == env)
            {
                return cachedEffects;
            }
            if (effectsCacheVersion != version)
            {
                effectsCache.Clear();
                effectsCacheVersion = version;
            }
            string cacheKey = vehicleKey + "|merged|"
                + (int)env;
            Effects hit;
            if (!effectsCache.TryGetValue(cacheKey, out hit))
            {
                hit = ComputeMergedForVehicle(vehicleKey, env);
                effectsCache[cacheKey] = hit;
            }
            cachedEffectsKey = vehicleKey;
            cachedEffectsEnv = env;
            cachedEffectsVersion = version;
            cachedEffects = hit;
            cachedEffectsMerged = true;
            return hit;
        }

        private static Effects ComputeMergedForVehicle(
            string vehicleKey, SlotEnvironment env)
        {
            Effects e = ComputeForVehicle(vehicleKey, env);
            for (int i = 0;
                i < SlotEnvironments.All.Length; i++)
            {
                SlotEnvironment other =
                    SlotEnvironments.All[i];
                if (other == env)
                {
                    continue;
                }
                Effects o = ComputeForVehicle(
                    vehicleKey, other);
                if (!e.HasBooster && o.HasBooster)
                {
                    e.HasBooster = true;
                    e.BoostPct = o.BoostPct;
                }
                if (!e.HasCloak && o.HasCloak)
                {
                    e.HasCloak = true;
                    e.CloakDurationS = o.CloakDurationS;
                    e.CloakRechargeS = o.CloakRechargeS;
                }
                if (e.RepairBotRatePerSec <= 0f)
                    e.RepairBotRatePerSec =
                        o.RepairBotRatePerSec;
                if (e.PassengerCapacity <= 0)
                    e.PassengerCapacity =
                        o.PassengerCapacity;
                if (o.SpectralTier > e.SpectralTier)
                    e.SpectralTier = o.SpectralTier;
                if (o.GammaBlockPct > e.GammaBlockPct)
                    e.GammaBlockPct = o.GammaBlockPct;
                if (o.HasScanner) e.HasScanner = true;
                if (e.SignatureId == null)
                    e.SignatureId = o.SignatureId;
                if (e.LockRangeBonusM <= 0f)
                    e.LockRangeBonusM = o.LockRangeBonusM;
                if (e.GunDamageMult == 1f
                    && e.GunFireRateMult == 1f)
                {
                    e.GunDamageMult = o.GunDamageMult;
                    e.GunFireRateMult = o.GunFireRateMult;
                }
                if (e.HullRegenPerSec <= 0f)
                    e.HullRegenPerSec = o.HullRegenPerSec;
                if (o.CollisionBlockPct
                    > e.CollisionBlockPct)
                    e.CollisionBlockPct =
                        o.CollisionBlockPct;
                if (o.LavaShieldFitted)
                    e.LavaShieldFitted = true;
                // Env pct fields from their own sets.
                if (other == SlotEnvironment.Sky)
                {
                    e.SkySpeedPct = o.SkySpeedPct;
                    e.SkyTurnPct = o.SkyTurnPct;
                    e.SkyPitchPct = o.SkyPitchPct;
                    e.SkyAccelPct = o.SkyAccelPct;
                    e.SkyBrakePct = o.SkyBrakePct;
                    e.SkyBoostPct = o.SkyBoostPct;
                    e.SkyBankPct = o.SkyBankPct;
                }
                else if (other == SlotEnvironment.Space)
                {
                    e.SpaceSpeedPct = o.SpaceSpeedPct;
                    e.SpaceTurnPct = o.SpaceTurnPct;
                    e.SpaceAccelPct = o.SpaceAccelPct;
                    e.SpaceBrakePct = o.SpaceBrakePct;
                    e.SpaceBoostPct = o.SpaceBoostPct;
                }
                else if (other
                    == SlotEnvironment.Underwater)
                {
                    e.UnderSpeedPct = o.UnderSpeedPct;
                    e.UnderTurnPct = o.UnderTurnPct;
                    e.UnderVerticalPct = o.UnderVerticalPct;
                    e.UnderBrakePct = o.UnderBrakePct;
                    e.UnderBoostPct = o.UnderBoostPct;
                }
            }
            return e;
        }

        public static Effects ForVehicle(string vehicleKey,
            SlotEnvironment env)
        {
            int version = EquipmentLoadoutStore.Version;
            if (!cachedEffectsMerged
                && cachedEffectsVersion == version
                && cachedEffectsKey == vehicleKey
                && cachedEffectsEnv == env)
            {
                return cachedEffects;
            }
            if (effectsCacheVersion != version)
            {
                effectsCache.Clear();
                effectsCacheVersion = version;
            }
            string cacheKey = vehicleKey + "|" + (int)env;
            Effects hit;
            if (effectsCache.TryGetValue(cacheKey, out hit))
            {
                cachedEffectsKey = vehicleKey;
                cachedEffectsEnv = env;
                cachedEffectsVersion = version;
                cachedEffects = hit;
                cachedEffectsMerged = false;
                return hit;
            }
            Effects e = ComputeForVehicle(vehicleKey, env);
            effectsCache[cacheKey] = e;
            cachedEffectsKey = vehicleKey;
            cachedEffectsEnv = env;
            cachedEffectsVersion = version;
            cachedEffects = e;
            cachedEffectsMerged = false;
            return e;
        }

        private static Effects ComputeForVehicle(string vehicleKey,
            SlotEnvironment env)
        {
            Effects e = new Effects();
            e.GunDamageMult = 1f;
            e.GunFireRateMult = 1f;
            List<string> fitted = EquipmentLoadoutStore.FittedIdsView(vehicleKey, env);
            if (fitted == null)
            {
                return e;
            }
            for (int i = 0; i < fitted.Count; i++)
            {
                EquipmentDef def = EquipmentCatalogue.Find(fitted[i]);
                if (def == null)
                {
                    continue;
                }
                // Build #506: fold category answers in here.
                switch (def.Category)
                {
                    case EquipmentCategory.Booster:
                    case EquipmentCategory.GroundNitro:
                    case EquipmentCategory.SkyBoost:
                    case EquipmentCategory.SpaceBoost:
                    case EquipmentCategory.UnderBoost:
                    case EquipmentCategory.DuneBoost:
                    case EquipmentCategory.MineBoost:
                        e.HasBooster = true; break;
                    case EquipmentCategory.Cloak:
                    case EquipmentCategory.GroundCamo:
                    case EquipmentCategory.SkyCamo:
                    case EquipmentCategory.SpaceCamo:
                    case EquipmentCategory.UnderCamo:
                    case EquipmentCategory.DuneCamo:
                    case EquipmentCategory.MineCamo:
                        if (!e.HasCloak
                            || def.EffectValue > e.CloakDurationS)
                        {
                            e.CloakDurationS = def.EffectValue;
                            e.CloakRechargeS = def.EffectValue2;
                        }
                        e.HasCloak = true; break;
                    case EquipmentCategory.RepairBot:
                        e.RepairBotRatePerSec += def.EffectValue; break;
                    case EquipmentCategory.Cabin:
                        e.PassengerCapacity +=
                            Mathf.RoundToInt(def.EffectValue); break;
                    case EquipmentCategory.SpectralFilter:
                        e.SpectralTier = Mathf.Max(e.SpectralTier,
                            Mathf.RoundToInt(def.EffectValue)); break;
                    case EquipmentCategory.GammaShield:
                        e.GammaBlockPct = Mathf.Max(
                            e.GammaBlockPct, def.EffectValue); break;
                    case EquipmentCategory.Scanner:
                    case EquipmentCategory.GroundScanner:
                    case EquipmentCategory.SkyScanner:
                    case EquipmentCategory.SpaceScanner:
                    case EquipmentCategory.UnderSonar:
                        e.HasScanner = true; break;
                    case EquipmentCategory.Signature:
                        if (e.SignatureId == null)
                        {
                            e.SignatureId = def.Id;
                        }
                        break;
                }
                if (def.Kind == EquipmentEffectKind.Shield)
                {
                    e.ShieldPoolMax += def.EffectValue * 10f;
                }
                else if (def.Kind == EquipmentEffectKind.Armour)
                {
                    e.ArmourPoolMax += def.EffectValue * 10f;
                }
                // Build #451 follow-up: driving ground gear
                // carries Kind None — aggregate by category.
                switch (def.Category)
                {
                    case EquipmentCategory.GroundLaunchGear:
                        e.GroundAccelPct += def.EffectValue; break;
                    case EquipmentCategory.GroundBrakes:
                        e.GroundBrakePct += def.EffectValue; break;
                    case EquipmentCategory.GroundLowRange:
                        e.GroundOffRoadPctPoints += def.EffectValue; break;
                    case EquipmentCategory.GroundReverseGear:
                        e.GroundReversePct += def.EffectValue; break;
                    case EquipmentCategory.GroundDriftKit:
                        e.GroundDriftMaxAngle = Mathf.Max(
                            e.GroundDriftMaxAngle, def.EffectValue);
                        e.GroundDriftSpeedPct = def.EffectValue2;
                        break;
                    case EquipmentCategory.GroundJumpShocks:
                        e.GroundJumpPct += def.EffectValue; break;
                    case EquipmentCategory.GroundRamPlate:
                        e.GroundRamPct += def.EffectValue; break;
                    case EquipmentCategory.GroundBoostReservoir:
                        e.GroundBoostExtraSeconds += def.EffectValue; break;
                    case EquipmentCategory.GroundBoostCooler:
                        e.GroundBoostLockoutCutSeconds += def.EffectValue; break;
                    case EquipmentCategory.GroundPowerSteering:
                        e.GroundSteeringFloorPct = Mathf.Max(
                            e.GroundSteeringFloorPct, def.EffectValue);
                        break;
                    case EquipmentCategory.GroundDownforce:
                        e.GroundDownforcePct += def.EffectValue; break;
                    case EquipmentCategory.GroundAwd:
                        e.GroundAwdAccelPct += def.EffectValue; break;
                    case EquipmentCategory.SkyWing:
                        e.SkySpeedPct += def.EffectValue; break;
                    case EquipmentCategory.SkyVanes:
                        e.SkyTurnPct += def.EffectValue; break;
                    case EquipmentCategory.SkyPitchServo:
                        e.SkyPitchPct += def.EffectValue; break;
                    case EquipmentCategory.SkyTurbines:
                        e.SkyAccelPct += def.EffectValue; break;
                    case EquipmentCategory.SkyBrakeFlaps:
                        e.SkyBrakePct += def.EffectValue; break;
                    case EquipmentCategory.SkyBoost:
                        e.SkyBoostPct += def.EffectValue; break;
                    case EquipmentCategory.SkyBankWings:
                        e.SkyBankPct += def.EffectValue; break;
                    case EquipmentCategory.SpaceDrive:
                        e.SpaceSpeedPct += def.EffectValue; break;
                    case EquipmentCategory.SpaceRcs:
                        e.SpaceTurnPct += def.EffectValue; break;
                    case EquipmentCategory.SpaceAccel:
                        e.SpaceAccelPct += def.EffectValue; break;
                    case EquipmentCategory.SpaceBrakes:
                        e.SpaceBrakePct += def.EffectValue; break;
                    case EquipmentCategory.SpaceBoost:
                        e.SpaceBoostPct += def.EffectValue; break;
                    case EquipmentCategory.UnderJet:
                        e.UnderSpeedPct += def.EffectValue; break;
                    case EquipmentCategory.UnderRudder:
                        e.UnderTurnPct += def.EffectValue; break;
                    case EquipmentCategory.UnderBallast:
                        e.UnderVerticalPct += def.EffectValue; break;
                    case EquipmentCategory.UnderBrakes:
                        e.UnderBrakePct += def.EffectValue; break;
                    case EquipmentCategory.UnderBoost:
                        e.UnderBoostPct += def.EffectValue; break;
                }
                switch (def.Kind)
                {
                    case EquipmentEffectKind.Shield:
                    case EquipmentEffectKind.Armour:
                        e.BonusMaxHealth += def.EffectValue * 10f;
                        break;
                    case EquipmentEffectKind.Compressor:
                        e.CargoPct += def.EffectValue;
                        break;
                    case EquipmentEffectKind.Booster:
                        e.BoostPct += def.EffectValue;
                        break;
                    case EquipmentEffectKind.Thruster:
                        e.TurnRatePct += def.EffectValue;
                        break;
                    case EquipmentEffectKind.Scanner:
                        e.LockRangeBonusM += def.EffectValue;
                        break;
                    case EquipmentEffectKind.WeaponMod:
                        e.GunDamageMult *= 1f + def.EffectValue / 100f;
                        e.GunFireRateMult *= 1f + def.EffectValue2 / 100f;
                        break;
                    case EquipmentEffectKind.Engine:
                        e.EnginePct += def.EffectValue;
                        break;
                    case EquipmentEffectKind.HullRepair:
                        e.HullRegenPerSec += def.EffectValue;
                        break;
                    case EquipmentEffectKind.AntiCollision:
                        // Highest fitted tier wins (one per category is
                        // the fit rule, so several is only a defensive
                        // case) — the tiers do NOT stack.
                        e.CollisionBlockPct = Mathf.Max(e.CollisionBlockPct, def.EffectValue);
                        break;
                    case EquipmentEffectKind.LavaShield:
                        // No stat value — the effect is the immunity
                        // itself (LavaDamage.Tick returns early).
                        e.LavaShieldFitted = true;
                        break;
                }
            }
            return e;
        }

        /// <summary>Build #451 follow-up (Jesse): driving
        /// ground-gear effects for the CURRENT vehicle, read
        /// once per frame by VehicleController (player only).
        /// Ground gear fits only in the Ground set, which is
        /// the current set while driving / in planet sky.</summary>
        public static Effects GroundDrivingForCurrentVehicle()
        {
            return ForVehicle(
                EquipmentLoadoutStore.KeyForCurrentVehicle());
        }

        /// <summary>Extra boost top-speed multiplier from the fitted booster
        /// for the CURRENT vehicle (0 when none fitted). VehicleController
        /// adds this to BoostTopSpeedMultiplier while boosting.</summary>
        public static float BoostTopSpeedBonus()
        {
            return ForVehicle(EquipmentLoadoutStore.KeyForCurrentVehicle()).BoostPct / 100f;
        }

        /// <summary>Extra target-lock range in metres from the fitted scanner
        /// for the CURRENT vehicle (0 when none fitted). TargetLockSystem
        /// adds this to NpcLockRange.</summary>
        public static float LockRangeBonusM()
        {
            return ForVehicle(EquipmentLoadoutStore.KeyForCurrentVehicle()).LockRangeBonusM;
        }

        /// <summary>True when a booster is fitted on the CURRENT
        /// vehicle — any EquipmentCategory.Booster item (GoF2 or
        /// Deep). 2026-12-01 (Jesse): BOOST only works with a
        /// booster fitted — VehicleController gates IsBoosting on
        /// this, and MobileControls hides the BOOST button + charge
        /// bar without one. Category, not Kind: the Deep boosters
        /// carry Kind None (their speed/length/recharge do not
        /// convert to a %) but they still enable the base 1.75x
        /// boost; only the GoF2 five add their % on top (see
        /// BoostTopSpeedBonus).</summary>
        public static bool HasFittedBooster()
        {
            return ForVehicle(
                EquipmentLoadoutStore.KeyForCurrentVehicle()).HasBooster;
        }

        /// <summary>2026-12-02 (Jesse): the fitted Khador drive
        /// for the CURRENT vehicle — true when at least one is
        /// fitted (one per category is the fit rule, so several
        /// is only a defensive case). Category, not Kind: the
        /// drive carries Kind None (its GoF2 effect is travel,
        /// not a stat). True = the KAHDOR button shows (see
        /// MobileControls); false = it stays hidden.</summary>
        // Build #510 (Jesse: KAHDOR button missing over the
        // ocean, ALT 14 m — "Khador visible everywhere
        // fitted"): NO cache. The build #506 version/key cache
        // could hold a stale false across a load / vehicle
        // switch / set change, hiding the button while a drive
        // was fitted. The any-set scan is four short fitted
        // lists, cheap enough for the HUD poll, and it reads
        // EVERY environment set (Space/Ground/Sky/Underwater),
        // so the button shows in every mode — space, sky,
        // ground, ocean surface and underwater — whenever a
        // Khador Drive is fitted in any set.
        public static bool HasFittedKhadorDrive()
        {
            string key = EquipmentLoadoutStore.KeyForCurrentVehicle();
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                if (EquipmentLoadoutStore.FirstFittedOfCategory(
                        key, EquipmentCategory.KhadorDrive,
                        SlotEnvironments.All[e]) != null)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>2026-12-01 (Jesse): the fitted cloak for the
        /// CURRENT vehicle — duration + recharge in seconds, from
        /// the def's EffectValue / EffectValue2 (GoF2 items_42 fid
        /// 35 Cloak effect / fid 36 Cloak loading speed). True
        /// when at least one cloak is fitted. Longest duration
        /// wins when several are fitted (one per category is the
        /// fit rule, so several is only a defensive case): the
        /// winner's duration AND its recharge are returned
        /// together. False = no cloak fitted (the STEALTH button
        /// stays hidden). No Energy Cell cost — Energy Cells are
        /// not a tracked inventory item in Groundfire.</summary>
        public static bool CloakForCurrentVehicle(out float durationS, out float rechargeS)
        {
            string key =
                EquipmentLoadoutStore.KeyForCurrentVehicle();
            // Build #506 (Jesse: sky cloaks not working):
            // SlotEnvironments.Current reads Underwater while
            // flying over ocean (his leave-as-is call for the
            // slot sets generally), so a fitted SkyCamo was
            // invisible to this lookup — no STEALTH button, no
            // activation — for most sky flight. While actually
            // flying in a planet sky, read the SKY set's cloak
            // first; fall back to the current set only when no
            // sky cloak is fitted. The STEALTH button poll and
            // TryActivateCloak both come through here, so both
            // are fixed together. Other sets unchanged.
            GameManager gm = GameManager.Instance;
            VehicleController player = gm != null
                ? gm.PlayerVehicle : null;
            if (player != null && player.IsFlying
                && !player.IsDiving
                && !JumpGateSystem.IsInSpace)
            {
                Effects sky = ForVehicle(key,
                    SlotEnvironment.Sky);
                if (sky.HasCloak)
                {
                    durationS = sky.CloakDurationS;
                    rechargeS = sky.CloakRechargeS;
                    return true;
                }
            }
            Effects e = ForVehicle(key);
            durationS = e.CloakDurationS;
            rechargeS = e.CloakRechargeS;
            return e.HasCloak;
        }

        /// <summary>Hull HP regenerated per second from the fitted
        /// ReBuddy Pro for the CURRENT vehicle (0 when none fitted).
        /// FOLLOW-UP: no code applies this yet — VehicleHealth must
        /// read it as a regen tick (see the deep_043 entry).</summary>
        public static float HullRegenPerSec()
        {
            return ForVehicle(EquipmentLoadoutStore.KeyForCurrentVehicle()).HullRegenPerSec;
        }

        /// <summary>Collision damage blocked (%) from the fitted
        /// anti-collision shield for the CURRENT vehicle (0 when
        /// none fitted). 2026-12-02 (Jesse, build #45): four
        /// Groundfire-native tiers — Fender 25 / Buffer 50 /
        /// Impact 75 / Aegis 100. VehicleController.
        /// ApplyPlayerCollisionDamage reads this for the player's
        /// collision intake only; the damage the player deals in a
        /// collision is a separate call and is never reduced.
        /// Highest fitted tier wins (one per category is the fit
        /// rule, so several is only a defensive case).</summary>
        public static float AntiCollisionBlockPct()
        {
            float pct = ForVehicle(EquipmentLoadoutStore.KeyForCurrentVehicle()).CollisionBlockPct;
            return Mathf.Clamp(pct, 0f, 100f);
        }

        /// <summary>True when a Lava Shield is fitted on the CURRENT
        /// vehicle (2026-12-06, Jesse, build #185). LavaDamage.Tick
        /// reads this first: fitted = impervious to Void lava — no
        /// lava drain, no 10 s sub-lava countdown, no lava
        /// explosion. Unequipping restores the normal lava rules
        /// immediately (the tick re-reads the fitted list live, so
        /// no reload is needed). Player only — the tick itself is
        /// player-only.</summary>
        public static bool HasLavaShield()
        {
            return ForVehicle(EquipmentLoadoutStore.KeyForCurrentVehicle()).LavaShieldFitted;
        }


        /// <summary>Build #415 (Jesse): any fitted item of a
        /// category on the CURRENT vehicle.</summary>
        public static bool HasFittedCategory(EquipmentCategory category)
        {
            return FittedOfCategory(category) != null;
        }

        /// <summary>First fitted def of a category on the
        /// CURRENT vehicle, or null.</summary>
        public static EquipmentDef FittedOfCategory(
            EquipmentCategory category)
        {
            // v595: active set first, then any other set —
            // a fitted ship system (repair/transfusion
            // beam, shield injector, time extender, ...)
            // works wherever it is fitted, like the
            // tractor beam since build #466.
            string key =
                EquipmentLoadoutStore.KeyForCurrentVehicle();
            EquipmentDef def =
                EquipmentLoadoutStore.FirstFittedOfCategory(
                    key, category,
                    SlotEnvironments.Current);
            if (def != null)
            {
                return def;
            }
            for (int i = 0;
                i < SlotEnvironments.All.Length; i++)
            {
                def = EquipmentLoadoutStore
                    .FirstFittedOfCategory(key, category,
                        SlotEnvironments.All[i]);
                if (def != null)
                {
                    return def;
                }
            }
            return null;
        }

        /// <summary>Ketar repair-bot rate (hull + armour HP/s),
        /// summed over fitted bots. EffectValue carries the
        /// Groundfire rate (GoF2 publishes none).</summary>
        public static float RepairBotRatePerSec()
        {
            return ForVehicle(
                EquipmentLoadoutStore.KeyForCurrentVehicle()).RepairBotRatePerSec;
        }

        /// <summary>Passenger capacity from fitted cabins
        /// (Small 3 / Medium 5 / Large 10, stacking — GoF2).</summary>
        public static int PassengerCapacity()
        {
            return ForVehicle(
                EquipmentLoadoutStore.KeyForCurrentVehicle()).PassengerCapacity;
        }


        /// <summary>Spectral Filter tier fitted (0 none,
        /// 1 SA-1 clouds, 2 ST-X + lock-on hull info,
        /// 3 Omega + radar plot). Highest fitted wins.</summary>
        public static int SpectralTier()
        {
            return ForVehicle(
                EquipmentLoadoutStore.KeyForCurrentVehicle()).SpectralTier;
        }

        /// <summary>Gamma radiation blocked (%) by the fitted
        /// Gamma Shield (I 40 / II 60 — GoF2 values).</summary>
        public static float GammaBlockPct()
        {
            return Mathf.Clamp(ForVehicle(
                EquipmentLoadoutStore.KeyForCurrentVehicle())
                .GammaBlockPct, 0f, 100f);
        }

        /// <summary>True while any scanner is fitted — a locked
        /// NPC's cargo is then shown (Jesse 2026-12-19).</summary>
        public static bool HasScanner()
        {
            return ForVehicle(
                EquipmentLoadoutStore.KeyForCurrentVehicle()).HasScanner;
        }

        /// <summary>Faction whose Signature is fitted, if any.
        /// One Signature fits at a time (category rule).</summary>
        public static bool SignatureFaction(out FactionId faction)
        {
            faction = FactionId.TerranFederation;
            string signatureId = ForVehicle(
                EquipmentLoadoutStore.KeyForCurrentVehicle()).SignatureId;
            if (signatureId == null)
            {
                return false;
            }
            switch (signatureId)
            {
                case "gof2_189": faction = FactionId.TerranFederation; return true;
                case "gof2_190": faction = FactionId.VosskEmpire; return true;
                case "gof2_191": faction = FactionId.NivelianRepublic; return true;
                case "gof2_192": faction = FactionId.MidorianConfederation; return true;
                case "gf_signature_pirate": faction = FactionId.Pirates; return true;
                case "gf_signature_black_guard": faction = FactionId.BlackGuard; return true;
                case "gf_signature_deep_science": faction = FactionId.DeepScience; return true;
                case "gf_signature_manticore": faction = FactionId.ManticoreMercenaries; return true;
                case "gf_signature_neox": faction = FactionId.Neox; return true;
                case "gf_signature_deep_colonists": faction = FactionId.DeepColonists; return true;
                case "gf_signature_deep_rebels": faction = FactionId.DeepRebels; return true;
                case "gf_signature_aquarians": faction = FactionId.Aquarians; return true;
                case "gf_signature_alliances": faction = FactionId.Alliances; return true;
                case "gf_signature_kaamo_club": faction = FactionId.KaamoClub; return true;
                case "gf_signature_dune": faction = FactionId.Dune; return true;
                case "gf_signature_leonid": faction = FactionId.Leonid; return true;
                case "gf_signature_grey": faction = FactionId.Grey; return true;
                case "gf_signature_octopod": faction = FactionId.Octopod; return true;
                case "gf_signature_bobolian": faction = FactionId.Bobolian; return true;
                case "gf_signature_cyborgs": faction = FactionId.Cyborgs; return true;
                case "gf_signature_ceti": faction = FactionId.Ceti; return true;
                case "gf_signature_occular": faction = FactionId.Occular; return true;
                case "gf_signature_old_ones": faction = FactionId.OldOnes; return true;
                case "gf_signature_void": faction = FactionId.Voids; return true;
                default: return false;
            }
        }

        /// <summary>True when NPCs of `faction` must not attack
        /// the player because that faction's Signature is
        /// equipped. The Void Signature only works in regular
        /// Void space / on the Void planet (Jesse 2026-12-19)
        /// — NOT in the Void Boss system: the check below is
        /// exact WorldId.Void, so the boss and its 10 Void
        /// hostiles attack regardless (build #417).</summary>
        public static bool SignatureSuppresses(FactionId faction)
        {
            FactionId signature;
            if (!SignatureFaction(out signature)
                || signature != faction)
            {
                return false;
            }
            if (faction == FactionId.Voids
                && GameManager.CurrentWorld != WorldId.Void)
            {
                return false;
            }
            return true;
        }

        /// <summary>Gun damage multiplier from the fitted weapon mod for the
        /// CURRENT vehicle (1 when none fitted). VehicleWeapon applies it to
        /// the fitted gun or the stock gun alike.</summary>
        public static float GunDamageMultiplier()
        {
            return ForVehicle(EquipmentLoadoutStore.KeyForCurrentVehicle()).GunDamageMult;
        }

        /// <summary>Gun fire-rate multiplier from the fitted weapon mod for
        /// the CURRENT vehicle (1 when none fitted). See GunDamageMultiplier.</summary>
        public static float GunFireRateMultiplier()
        {
            return ForVehicle(EquipmentLoadoutStore.KeyForCurrentVehicle()).GunFireRateMult;
        }
    }
}
