using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>Garage weapon roles (GoF2 item Type → Groundfire role).</summary>
    public enum WeaponRole { Primary, Secondary, Turret }

    /// <summary>
    /// One garage weapon. Id is "gof2_&lt;items_42 index&gt;" — stable
    /// across saves (the index is the item's position in items_42).
    /// Damage / fire rate / price / range are mapped from the real
    /// GoF2 record (see WeaponCatalogue, below); Gof2MinPrice /
    /// Gof2Load are kept so the mapping stays auditable in-game.
    /// Range is the GoF2 range in metres; ProjectileSpeedMs /
    /// ShotLifetimeSec are the GoF2 projectile speed (m/s) and shot
    /// lifetime (s) — the missile's flight (0 where the weapon fires
    /// no projectile: mines, Shock Blast, PE collectors).
    /// </summary>
    public class WeaponDef
    {
        public string Id;
        public int Gof2Index;
        public string Name;
        public WeaponRole Role;
        public float Damage;
        public float FireRate;
        public int Price;
        public int Gof2MinPrice;
        public int Gof2Load;
        public float Range;
        public float ProjectileSpeedMs;
        public float ShotLifetimeSec;
        public string Notes;

        public WeaponDef(string id, int gof2Index, string name, WeaponRole role,
            float damage, float fireRate, int price, int gof2MinPrice, int gof2Load,
            float range, string notes = null,
            float projectileSpeedMs = 0f, float shotLifetimeSec = 0f)
        {
            Id = id;
            Gof2Index = gof2Index;
            Name = name;
            Role = role;
            Damage = damage;
            FireRate = fireRate;
            Price = price;
            Gof2MinPrice = gof2MinPrice;
            Gof2Load = gof2Load;
            Range = range;
            ProjectileSpeedMs = projectileSpeedMs;
            ShotLifetimeSec = shotLifetimeSec;
            Notes = notes;
        }
    }

    /// <summary>
    /// The garage weapons catalogue, from Galaxy on Fire 2's ACTUAL
    /// weapons (2026-11-29, Jesse: "base the primary secondary
    /// weapons and the turrets off of those from Galaxy on Fire 2").
    ///
    /// SOURCE (read, not invented):
    ///   - items_42 baseline: ~/workspace/user/files/items_42_4eoj.bin
    ///     (27,628 B, MD5 8629a4c0), parsed records at
    ///     ~/workspace/indestructible_overhaul_100_wingmen/save_editor_v7_work/items42_recs.json
    ///     (233 records; field labels in
    ///     ~/workspace/your_files/indestructible_overhaul_100_wingmen/Batman's Overhaul Item Mod Builder v2.html:
    ///     FID_LABELS — fid 1 Type, 3 Tech level, 7 Min price,
    ///     8 Max price, 9 Weapon damage, 10 Weapon EMP damage,
    ///     11 Weapon loading speed, 12 shot lifetime, 13 speed
    ///     factor, 14 secondary magnitude, 15 secondary steerable,
    ///     16 Turret automatic, 17 Turret handling; TYPE_NAMES
    ///     0 Primary / 1 Secondary / 2 Turret / 3 Equipment /
    ///     4 Commodity; item names from the same file's NAMES array,
    ///     which come from gb.lang, not items.bin).
    ///   - 80 weapons total in items_42: 40 Primary (indices
    ///     0–30, 176–178, 183, 193, 228–231), 30 Secondary
    ///     (31–46, 60–62, 179, 197, 211–216, 221, 226, 232) and
    ///     10 Turret (47–49, 180–182, 198–200, 224). Every one is
    ///     listed below — no GoF2 weapon was dropped, none invented.
    ///     (Jesse 2026-11-29 ~14:28 EST: "add ... all of the
    ///     Galaxy on Fire 2 weapons" — this catalogue is ALL of
    ///     them, not a curated subset. The GoF2 SHIPS are a
    ///     separate agent's work and are NOT in this file.)
    ///
    /// MAPPING (GoF2 → Groundfire):
    ///   - Role: GoF2 Type 0 → Primary (gun), 1 → Secondary
    ///     (lock-on missile), 2 → Turret.
    ///   - Damage: GoF2 fid 9 (Weapon damage). EMP-only weapons
    ///     (fid 9 = 0, fid 10 &gt; 0: Luna/Sol/Dia EMP, Mamba EMP)
    ///     use fid 10 instead — Groundfire has no EMP mechanic, so
    ///     the EMP value hits the hull (noted per weapon).
    ///   - Range: the GoF2 range in metres, from the GoF2 wiki
    ///     weapon tables (galaxyonfire.fandom.com, Category:Primary /
    ///     Secondary / Turret Weapons), cross-checked against
    ///     items_42 — range = fid 13 (speed factor) x 250 km/h x
    ///     fid 12 (shot lifetime, ms) / 3600, and the wiki values
    ///     agree with that formula within 100 m on every weapon
    ///     that has both fields. Primaries 1100–5000 m; the gun
    ///     uses the FITTED primary's range (VehicleWeapon.
    ///     CurrentRange), missiles lock at the FITTED secondary's
    ///     range, and turrets engage at the GoF2 lock-on range
    ///     (3000 m, see VehicleTurretSystem) — the fitted turret's
    ///     own range is listed for audit. Mines (AMR Saber,
    ///     Ksann'k, Neetha EMP) and Shock Blast have no GoF2 range
    ///     (mines are dropped, not fired; Shock Blast detonates in
    ///     place, wiki range 0 m) — they use the Edo fallback
    ///     (3300 m), flagged in Notes. The three PE turrets are
    ///     plasma collectors, not guns — their range is the GoF2
    ///     collection range (4000/5000/6000 m), also flagged.
    ///   - Projectile speed / shot lifetime: fid 13 x 250 km/h
    ///     (converted to m/s) and fid 12 (ms to s) — the missile's
    ///     flight (VehicleMissileSystem). 0 where the weapon fires
    ///     no projectile (mines, Shock Blast, PE collectors).
    ///   - Fire rate: 1000 / fid 11 (loading speed, ms/shot),
    ///     clamped to [1.5, 8]/s — Groundfire's gun band is
    ///     1.2–8/s (Mammoth Cannon 1.2, Light MG 8), so the raw
    ///     GoF2 rate is kept where it fits and clamped where it
    ///     would make a top gun a downgrade (e.g. M6 A3 Wolverine
    ///     51 dmg at 1000/1500 = 0.67/s would take 12 s for the
    ///     8 hits an NPC needs; clamped to 1.5/s it stays the
    ///     strongest gun). NPC health is 8x gun DAMAGE (hit-count
    ///     model), so a slow heavy gun still kills in 8 hits —
    ///     the clamp only changes time-to-kill, never hits-to-kill.
    ///   - Price (Groundfire scale — garage vehicles run
    ///     2,500–21,000 cr; GoF2 prices run to 1,573,250):
    ///     clamp(round(minPrice / 50) to the nearest 10,
    ///     [100, 20000]) cr.
    ///   - Exceptions, flagged in Notes: the three PE turrets
    ///     (PE Proton / Ambipolar-5 / Fusion H2) carry NO damage
    ///     or loading fields in items_42 at all — they get
    ///     Groundfire placeholder damage 6/10/14 at 2.0/s.
    ///   - Secondary damage is the per-missile damage (NOT x4):
    ///     the missile system's "4x gun damage" rule applies only
    ///     when NO secondary is fitted (stock missiles). A fitted
    ///     secondary's GoF2 damage is already an order of
    ///     magnitude above primaries (Intelli Jet 100 vs Nirai 3),
    ///     so x4 would one-shot everything; see
    ///     VehicleMissileSystem.
    /// </summary>
    public static class WeaponCatalogue
    {
        public static readonly WeaponDef[] All = new WeaponDef[]
        {
            new WeaponDef("gof2_000", 0, "Nirai Impulse EX 1", WeaponRole.Primary, 3, 2.50f, 100, 400, 400, 2700f, null, 1388.9f, 2f),
            new WeaponDef("gof2_001", 1, "Nirai Impulse EX 2", WeaponRole.Primary, 5, 2.50f, 120, 6230, 400, 3000f, null, 1527.8f, 2f),
            new WeaponDef("gof2_002", 2, "Nirai Charged Pulse", WeaponRole.Primary, 6, 2.63f, 190, 9510, 380, 2700f, null, 1388.9f, 2f),
            new WeaponDef("gof2_003", 3, "V'skorr", WeaponRole.Primary, 7, 2.00f, 160, 8000, 500, 2700f, null, 1388.9f, 2f),
            new WeaponDef("gof2_004", 4, "Sh'koom", WeaponRole.Primary, 10, 1.67f, 260, 13000, 600, 2700f, null, 1388.9f, 2f),
            new WeaponDef("gof2_005", 5, "Berger Focus I", WeaponRole.Primary, 16, 1.50f, 380, 19100, 900, 3300f, null, 1527.8f, 2.2f),
            new WeaponDef("gof2_006", 6, "Berger Focus II A1", WeaponRole.Primary, 17, 1.50f, 560, 28100, 850, 3600f, null, 1666.7f, 2.2f),
            new WeaponDef("gof2_007", 7, "Berger Retribution", WeaponRole.Primary, 18, 1.50f, 700, 35100, 750, 3500f, null, 1597.2f, 2.2f),
            new WeaponDef("gof2_008", 8, "Berger Converge IV", WeaponRole.Primary, 28, 1.50f, 1620, 81100, 850, 3000f, null, 1527.8f, 2f),
            new WeaponDef("gof2_009", 9, "M6 A1 \"Wolf\"", WeaponRole.Primary, 27, 1.50f, 710, 35420, 1200, 3300f, null, 1388.9f, 2.4f),
            new WeaponDef("gof2_010", 10, "M6 A2 \"Cougar\"", WeaponRole.Primary, 34, 1.50f, 820, 41230, 1400, 3600f, null, 1388.9f, 2.6f),
            new WeaponDef("gof2_011", 11, "M6 A3 \"Wolverine\"", WeaponRole.Primary, 51, 1.50f, 2030, 101629, 1500, 3600f, null, 1388.9f, 2.6f),
            new WeaponDef("gof2_012", 12, "N'saan", WeaponRole.Primary, 8, 1.67f, 210, 10580, 600, 1400f, null, 972.2f, 1.5f),
            new WeaponDef("gof2_013", 13, "K'booskk", WeaponRole.Primary, 8, 1.89f, 290, 14500, 530, 1400f, null, 972.2f, 1.5f),
            new WeaponDef("gof2_014", 14, "Sh'gaal", WeaponRole.Primary, 9, 2.33f, 460, 22900, 430, 1100f, null, 1180.6f, 1f),
            new WeaponDef("gof2_015", 15, "H'nookk", WeaponRole.Primary, 9, 3.03f, 970, 48513, 330, 1600f, null, 1111.1f, 1.5f),
            new WeaponDef("gof2_016", 16, "Luna EMP Mk I", WeaponRole.Primary, 3, 2.86f, 100, 4800, 350, 1400f, "EMP damage mapped to hull damage (Groundfire has no EMP mechanic)", 1180.6f, 1.2f),
            new WeaponDef("gof2_017", 17, "Sol EMP Mk II", WeaponRole.Primary, 5, 2.22f, 210, 10500, 450, 2000f, "EMP damage mapped to hull damage (Groundfire has no EMP mechanic)", 1041.7f, 2f),
            new WeaponDef("gof2_018", 18, "Dia EMP Mk III", WeaponRole.Primary, 8, 2.22f, 680, 34120, 450, 2300f, "EMP damage mapped to hull damage (Groundfire has no EMP mechanic)", 1180.6f, 2f),
            new WeaponDef("gof2_019", 19, "Gram Blaster", WeaponRole.Primary, 12, 3.33f, 760, 38000, 300, 1600f, null, 1180.6f, 1.4f),
            new WeaponDef("gof2_020", 20, "Ridil Blaster", WeaponRole.Primary, 12, 4.00f, 1240, 62000, 250, 1300f, null, 1250f, 1f),
            new WeaponDef("gof2_021", 21, "Tyrfing Blaster", WeaponRole.Primary, 13, 4.55f, 1780, 89000, 220, 1300f, null, 1319.4f, 1f),
            new WeaponDef("gof2_022", 22, "Micro Gun MK I", WeaponRole.Primary, 2, 4.55f, 100, 440, 220, 1300f, null, 1250f, 1f),
            new WeaponDef("gof2_023", 23, "Micro Gun MKII", WeaponRole.Primary, 2, 5.88f, 100, 5000, 170, 1300f, null, 1388.9f, 1f),
            new WeaponDef("gof2_024", 24, "64MJ Railgun", WeaponRole.Primary, 2, 7.14f, 250, 12300, 140, 1800f, null, 1527.8f, 1.2f),
            new WeaponDef("gof2_025", 25, "128MJ Railgun", WeaponRole.Primary, 3, 8.00f, 490, 24615, 120, 2500f, null, 1805.6f, 1.4f),
            new WeaponDef("gof2_026", 26, "Scram Cannon", WeaponRole.Primary, 2, 8.00f, 850, 42400, 100, 2700f, null, 1944.4f, 1.4f),
            new WeaponDef("gof2_027", 27, "Mass Driver MD 10", WeaponRole.Primary, 4, 8.00f, 2270, 113519, 90, 2900f, null, 2083.3f, 1.4f),
            new WeaponDef("gof2_028", 28, "Thermic o5", WeaponRole.Primary, 3, 3.33f, 160, 8000, 300, 1600f, null, 833.3f, 2f),
            new WeaponDef("gof2_029", 29, "ReHeat o10", WeaponRole.Primary, 4, 5.88f, 680, 34000, 170, 1900f, null, 972.2f, 2f),
            new WeaponDef("gof2_030", 30, "MaxHeat o20", WeaponRole.Primary, 5, 6.67f, 1620, 81000, 150, 2200f, null, 1111.1f, 2f),
            new WeaponDef("gof2_031", 31, "G'liissk", WeaponRole.Secondary, 60, 1.50f, 100, 20, 1200, 1000f, null, 833.3f, 1.2f),
            new WeaponDef("gof2_032", 32, "Jet Rocket", WeaponRole.Secondary, 70, 1.50f, 100, 30, 900, 1100f, null, 972.2f, 1.2f),
            new WeaponDef("gof2_033", 33, "Amour Rocket", WeaponRole.Secondary, 72, 1.50f, 100, 97, 2000, 1100f, null, 1111.1f, 1f),
            new WeaponDef("gof2_034", 34, "EMP Rocket Mk I", WeaponRole.Secondary, 10, 1.50f, 100, 50, 1000, 1300f, null, 1250f, 1f),
            new WeaponDef("gof2_035", 35, "EMP Rocket Mk II", WeaponRole.Secondary, 30, 1.50f, 100, 65, 1000, 1300f, null, 1388.9f, 1f),
            new WeaponDef("gof2_036", 36, "Edo", WeaponRole.Secondary, 70, 1.50f, 100, 90, 2000, 3300f, null, 555.6f, 6f),
            new WeaponDef("gof2_037", 37, "Intelli Jet", WeaponRole.Secondary, 100, 1.50f, 100, 259, 3000, 10000f, null, 1250f, 8f),
            new WeaponDef("gof2_038", 38, "S'koonn", WeaponRole.Secondary, 140, 1.50f, 100, 170, 3000, 5500f, null, 694.4f, 8f),
            new WeaponDef("gof2_039", 39, "Mamba EMP", WeaponRole.Secondary, 100, 1.50f, 100, 90, 3000, 10400f, "EMP damage mapped to hull damage (Groundfire has no EMP mechanic)", 1041.7f, 10f),
            new WeaponDef("gof2_040", 40, "Dephase EMP", WeaponRole.Secondary, 120, 1.50f, 100, 250, 3000, 11800f, null, 1180.6f, 10f),
            new WeaponDef("gof2_041", 41, "EMP GL I", WeaponRole.Secondary, 2, 1.50f, 100, 65, 6000, 2900f, null, 486.1f, 6f),
            new WeaponDef("gof2_042", 42, "EMP GL II", WeaponRole.Secondary, 2, 1.50f, 100, 180, 6500, 3600f, null, 555.6f, 6.5f),
            new WeaponDef("gof2_043", 43, "EMP GL DX", WeaponRole.Secondary, 4, 1.50f, 100, 330, 5200, 3600f, null, 694.4f, 5.2f),
            new WeaponDef("gof2_044", 44, "AMR Tormentor", WeaponRole.Secondary, 150, 1.50f, 100, 800, 6000, 2500f, null, 416.7f, 6f),
            new WeaponDef("gof2_045", 45, "AMR Oppressor", WeaponRole.Secondary, 400, 1.50f, 100, 1200, 6500, 3100f, null, 486.1f, 6.5f),
            new WeaponDef("gof2_046", 46, "AMR Extinctor", WeaponRole.Secondary, 700, 1.50f, 100, 4719, 7000, 4300f, null, 625f, 7f),
            new WeaponDef("gof2_047", 47, "Hammerhead D1", WeaponRole.Turret, 6, 3.33f, 400, 20000, 300, 3800f, null, 1944.4f, 2f),
            new WeaponDef("gof2_048", 48, "Hammerhead D2A2", WeaponRole.Turret, 10, 3.57f, 1360, 68000, 280, 5500f, null, 2222.2f, 2.5f),
            new WeaponDef("gof2_049", 49, "L'ksaar", WeaponRole.Turret, 12, 4.00f, 2800, 140000, 250, 6600f, null, 2222.2f, 3f),
            new WeaponDef("gof2_060", 60, "AMR Saber", WeaponRole.Secondary, 350, 1.50f, 100, 190, 1000, 3300f, "GoF2 mine — no weapon range; Groundfire uses the Edo fallback (3300 m)"),
            new WeaponDef("gof2_061", 61, "Neétha EMP", WeaponRole.Secondary, 500, 1.50f, 100, 340, 3000, 3300f, "GoF2 mine — no weapon range; Groundfire uses the Edo fallback (3300 m)"),
            new WeaponDef("gof2_062", 62, "Ksann'k", WeaponRole.Secondary, 700, 1.50f, 100, 1400, 4000, 3300f, "GoF2 mine — no weapon range; Groundfire uses the Edo fallback (3300 m)"),
            new WeaponDef("gof2_176", 176, "Nirai .50AS", WeaponRole.Primary, 13, 1.50f, 740, 37000, 700, 3000f, null, 1527.8f, 2f),
            new WeaponDef("gof2_177", 177, "Berger FlaK 9-9", WeaponRole.Primary, 19, 1.50f, 2260, 113100, 750, 3600f, null, 1736.1f, 2.1f),
            new WeaponDef("gof2_178", 178, "Icarus Heavy AS", WeaponRole.Primary, 30, 1.50f, 8160, 407928, 900, 5000f, null, 1944.4f, 2.6f),
            new WeaponDef("gof2_179", 179, "Liberator", WeaponRole.Secondary, 850, 1.50f, 1600, 80232, 10000, 13800f, null, 694.4f, 20f),
            new WeaponDef("gof2_180", 180, "Berger AGT 20mm", WeaponRole.Turret, 4, 8.00f, 3870, 193500, 100, 4400f, null, 2222.2f, 2f),
            new WeaponDef("gof2_181", 181, "Skuld AT XR", WeaponRole.Turret, 9, 5.26f, 6760, 338100, 190, 5500f, null, 2222.2f, 2.5f),
            new WeaponDef("gof2_182", 182, "HH-AT \"Archimedes\"", WeaponRole.Turret, 8, 6.67f, 10000, 500144, 150, 6600f, null, 2222.2f, 3f),
            new WeaponDef("gof2_183", 183, "Disruptor Laser", WeaponRole.Primary, 18, 3.33f, 3480, 173833, 300, 3800f, null, 1944.4f, 2f),
            new WeaponDef("gof2_193", 193, "SunFire o50", WeaponRole.Primary, 5, 8.00f, 3050, 152500, 120, 2500f, null, 1180.6f, 2.2f),
            new WeaponDef("gof2_197", 197, "Ion Lambda Mk1", WeaponRole.Secondary, 5, 1.50f, 100, 4250, 6000, 2500f, null, 416.7f, 6f),
            new WeaponDef("gof2_198", 198, "PE Proton", WeaponRole.Turret, 6, 2.00f, 100, 4100, 0, 4000f, "GoF2 record carries no damage/loading fields; Groundfire placeholder — PE is a plasma collector, not a gun; range is its GoF2 collection range"),
            new WeaponDef("gof2_199", 199, "PE Ambipolar-5", WeaponRole.Turret, 10, 2.00f, 11880, 593750, 0, 5000f, "GoF2 record carries no damage/loading fields; Groundfire placeholder — PE is a plasma collector, not a gun; range is its GoF2 collection range"),
            new WeaponDef("gof2_200", 200, "PE Fusion H2", WeaponRole.Turret, 14, 2.00f, 20000, 1131000, 0, 6000f, "GoF2 record carries no damage/loading fields; Groundfire placeholder — PE is a plasma collector, not a gun; range is its GoF2 collection range"),
            new WeaponDef("gof2_211", 211, "Berger SG-100", WeaponRole.Secondary, 9, 2.33f, 100, 640, 430, 1500f, null, 1527.8f, 1f),
            new WeaponDef("gof2_212", 212, "Berger SG-400", WeaponRole.Secondary, 11, 3.33f, 100, 1200, 300, 1700f, null, 1736.1f, 1f),
            new WeaponDef("gof2_213", 213, "T'Suum", WeaponRole.Secondary, 14, 4.00f, 100, 5100, 250, 1900f, null, 1944.4f, 1f),
            new WeaponDef("gof2_214", 214, "Shesha", WeaponRole.Secondary, 60, 1.50f, 100, 310, 3000, 4400f, null, 555.6f, 8f),
            new WeaponDef("gof2_215", 215, "Garuda-IV", WeaponRole.Secondary, 75, 1.50f, 100, 670, 3000, 6300f, null, 625f, 10f),
            new WeaponDef("gof2_216", 216, "Patala", WeaponRole.Secondary, 90, 1.50f, 100, 1300, 3000, 6900f, null, 694.4f, 10f),
            new WeaponDef("gof2_221", 221, "Ion Lambda Mk2", WeaponRole.Secondary, 5, 1.50f, 160, 8128, 6000, 2500f, null, 416.7f, 6f),
            new WeaponDef("gof2_224", 224, "Matador TS", WeaponRole.Turret, 18, 5.00f, 9410, 470500, 200, 6600f, null, 2222.2f, 3f),
            new WeaponDef("gof2_226", 226, "Shock Blast", WeaponRole.Secondary, 140, 1.50f, 150, 7404, 7000, 3300f, "GoF2 Shock Blast range is 0 m (detonates in place); Groundfire uses the Edo fallback (3300 m)"),
            new WeaponDef("gof2_228", 228, "M6 A4 \"Raccoon\"", WeaponRole.Primary, 120, 1.50f, 10500, 525000, 1300, 3900f, null, 1527.8f, 2.6f),
            new WeaponDef("gof2_229", 229, "Dark Matter Laser", WeaponRole.Primary, 60, 1.50f, 10000, 500000, 680, 3300f, null, 1666.7f, 2f),
            new WeaponDef("gof2_230", 230, "Mass Driver MD 12", WeaponRole.Primary, 7, 8.00f, 8100, 405000, 100, 3100f, null, 2083.3f, 1.5f),
            new WeaponDef("gof2_231", 231, "Mimung Blaster", WeaponRole.Primary, 16, 4.35f, 7000, 350000, 230, 1300f, null, 1388.9f, 1f),
            new WeaponDef("gof2_232", 232, "Fireworks", WeaponRole.Secondary, 1, 1.50f, 20000, 1550000, 8000, 6600f, null, 833.3f, 8f),
        };

        private static Dictionary<string, WeaponDef> byId;

        public static WeaponDef Find(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }
            if (byId == null)
            {
                byId = new Dictionary<string, WeaponDef>();
                for (int i = 0; i < All.Length; i++)
                {
                    byId[All[i].Id] = All[i];
                }
            }
            WeaponDef def;
            return byId.TryGetValue(id, out def) ? def : null;
        }

        public static List<WeaponDef> ByRole(WeaponRole role)
        {
            List<WeaponDef> list = new List<WeaponDef>();
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].Role == role)
                {
                    list.Add(All[i]);
                }
            }
            return list;
        }
    }
}
