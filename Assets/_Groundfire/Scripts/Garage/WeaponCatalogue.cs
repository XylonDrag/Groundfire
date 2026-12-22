using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>Garage weapon roles (GoF2 item Type → Groundfire role).</summary>
    public enum WeaponRole { Primary, Secondary, Turret }

    /// <summary>
    /// How a SECONDARY weapon behaves when fired (build #127, Jesse:
    /// "every single weapon equipment is completely functional
    /// exactly how it is from each original game it came from").
    /// Source: GoF2 items_42 fid 15 (secondary steerable: 0 = not
    /// steerable, 1 = steerable, absent = guided missile) + the
    /// weapon's GoF2 wiki Type (Rocket / Missile / Cluster Missile /
    /// Nuke / EMP Bomb / Mine / Sentry Gun / Ionizing missile /
    /// Shock Blast) + the GoF1/Deep descriptions. Homing is the
    /// default — only the weapons GoF2 itself does differently
    /// carry another value. Primaries and turrets always use
    /// Homing (the field is ignored for them).</summary>
    public enum SecondaryBehaviour
    {
        /// <summary>Guided missile: locks on, steers onto the target
        /// (GoF2 missiles, GoF1 missiles, Deep torpedoes).</summary>
        Homing,
        /// <summary>Unguided: flies straight ahead, no steering, no
        /// lock needed (GoF2 rockets, EMP grenades, AMR nukes,
        /// Ion Lambda ionization missiles, Fireworks, Berger SGs).</summary>
        DumbFire,
        /// <summary>Dropped behind the ship, persists, detonates on
        /// proximity (GoF2 mines: AMR Saber, Neétha EMP, Ksann'k).</summary>
        Mine,
        /// <summary>Detonates in place as a shockwave centred on the
        /// player's ship — no projectile, no lock (GoF2 Shock Blast).</summary>
        ShockBlast,
        /// <summary>Deploys a stationary gun that auto-fires at nearby
        /// hostiles for a while — no projectile, no lock (GoF2 T'Suum
        /// sentry gun).</summary>
        Sentry,
        /// <summary>Build #416 (Jesse): user-guided missile — the
        /// camera follows it and the player flies it with the
        /// stick, DETONATE button blows it (GoF2 Liberator).
        /// No lock needed, never auto-detonates.</summary>
        Guided
    }

    /// <summary>
    /// One garage weapon. Id is "gof2_&lt;items_42 index&gt;" — stable
    /// across saves (the index is the item's position in items_42).
    /// "gof1_&lt;items.txt index&gt;" entries use the same fields with
    /// GoF1 values: the index field holds the GoF1 items.txt index,
    /// Gof2MinPrice holds the GoF1 buy/min price, Gof2Load holds the
    /// GoF1 loading speed in ms (see the GoF1 section below).
    /// "deep_&lt;equipment.txt id&gt;" entries do the same with Deep
    /// values: the index field holds the Deep equipment.txt id,
    /// Gof2MinPrice holds the Deep min price, Gof2Load holds the
    /// Deep charge ("Firing frequency") in ms (see the Deep section
    /// below). Deep's Eclipse is the first weapon with
    /// NotBuyable = true (quest reward, never a shop item).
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
        /// <summary>True when the weapon must never appear as a shop
        /// purchase (quest / story reward only). Deep's Eclipse is the
        /// first such weapon — price 0 in Deep's own data, not sold.
        /// GarageUI's shop list must skip NotBuyable entries.</summary>
        public bool NotBuyable;
        /// <summary>True when the weapon is a LASER primary, from
        /// the source games' own weapon classes — GoF2 items_42
        /// fid 2 = 0 (the laser group: Nirai / Berger Focus /
        /// V'skorr / Sh'koom / M6 Wolf-Cougar-Wolverine-Raccoon /
        /// Disruptor / Dark Matter; fid 2 = 1 blaster, 2 cannon /
        /// railgun, 3 thermo, 25 flak — name-consistent on all 40
        /// GoF2 primaries) and GoF1 items.txt Type 0 (Mercury /
        /// Onyx / Omega / Ngook; documented in the GoF1 section
        /// below). Deep has no lasers. Used by AudioManager for
        /// the laser fire sound (not by range any more — the 1500 m
        /// laser player cap was removed in build #127, Jesse
        /// 2026-12-05: the player fires at the weapon's original
        /// range).</summary>
        public bool IsLaser;

        /// <summary>How this secondary behaves when fired (see
        /// SecondaryBehaviour). Primaries/turrets ignore it.</summary>
        public SecondaryBehaviour Behaviour;
        /// <summary>Blast radius in metres for area-effect secondaries
        /// (mines, nukes, EMP bombs, Shock Blast, Liberator, Ion
        /// Lambdas, Fireworks) — GoF2 items_42 fid 14 (secondary
        /// magnitude) / 2, verified against the GoF2 wiki (Ksann'k
        /// 5000 → 2500 m; Fireworks 20000 → 10000 m; AMR Saber
        /// 1000 → 500 m, "1/5th of Ksann'k"). 0 = single-target:
        /// only the locked target takes damage.</summary>
        public float BlastRadius;
        /// <summary>Projectiles per shot: 2 for the GoF1 twin weapons
        /// (Mercury / Onyx / Omega / Xenon / Vulcan primaries; Orca /
        /// Styx / Thor / Ghe'msk missiles — GoF1 wiki pps = 2) and
        /// for the GoF2 cluster missiles (Shesha 3, Garuda-IV 4,
        /// Patala 5 — wiki-verified except Shesha, see the GoF2
        /// section). 1 everywhere else.</summary>
        public int ProjectilesPerShot;
        /// <summary>True when the primary is a CONTINUOUS BEAM
        /// weapon, not a pulsed bolt — in GoF2 only the M6 series
        /// (Wolf / Cougar / Wolverine / Raccoon): the wiki
        /// Category:Primary_Weapons page says "the M6 series of
        /// continuous beam lasers deal high, concentrated damage
        /// at the cost of slow loading speeds like a sniper", and
        /// its Speed column reads "(Beam)" for all four. A beam
        /// shot's tracer stays up for the weapon's loading time
        /// instead of fading in 0.08 s (VehicleWeapon). False for
        /// every other weapon.</summary>
        public bool IsBeam;

        /// <summary>Build #415 (Jesse): EMP / Ion weapon —
        /// disables the target for 30 s with electric sparks,
        /// damage drains shield/armour pools only.</summary>
        /// <summary>Build #416 (Jesse): Ion Lambda gas-mining
        /// missile — detonating one inside a plasma cloud
        /// ionizes the gas so a PE turret can mine it (GoF2).</summary>
        public bool IsIonLambda
        {
            get
            {
                return Name != null && Name.StartsWith("Ion Lambda",
                    System.StringComparison.OrdinalIgnoreCase);
            }
        }

        /// <summary>Build #416 (Jesse): the Liberator — GoF2's
        /// user-guided missile (camera follows, player flies
        /// it, DETONATE button).</summary>
        public bool IsLiberator
        {
            get { return Id == "gof2_179"; }
        }

        /// <summary>Build #452 (Jesse): GroundFire scatter gun —
        /// one trigger pull shoots up to 8 RANDOM enemies at
        /// once (VehicleWeapon.FireScatterShot), each taking
        /// this weapon's Damage. Four tiers; tier 4 is maximum
        /// damage. Ids gf_scatter_001-004, GroundFire origin.</summary>
        public bool IsScatterGun
        {
            get
            {
                return Id != null && Id.StartsWith("gf_scatter_",
                    System.StringComparison.Ordinal);
            }
        }

        public bool IsEmpIon
        {
            get
            {
                return Name != null
                    && (Name.IndexOf("EMP",
                            System.StringComparison.OrdinalIgnoreCase) >= 0
                        || Name.StartsWith("Ion Lambda",
                            System.StringComparison.OrdinalIgnoreCase));
            }
        }

        public WeaponDef(string id, int gof2Index, string name, WeaponRole role,
            float damage, float fireRate, int price, int gof2MinPrice, int gof2Load,
            float range, string notes = null,
            float projectileSpeedMs = 0f, float shotLifetimeSec = 0f,
            bool notBuyable = false, bool isLaser = false,
            SecondaryBehaviour behaviour = SecondaryBehaviour.Homing,
            float blastRadius = 0f, int projectilesPerShot = 1,
            bool isBeam = false)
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
            NotBuyable = notBuyable;
            IsLaser = isLaser;
            Behaviour = behaviour;
            BlastRadius = blastRadius;
            ProjectilesPerShot = projectilesPerShot > 0 ? projectilesPerShot : 1;
            IsBeam = isBeam;
        }
    }


    /// <summary>Build #455 (Jesse): how a weapon's shot LOOKS,
    /// per original game/class, instead of every weapon drawing
    /// the same solid amber line. GoF2: M6 continuous beam =
    /// purple beam (wiki Category:Weapons caption "The purple
    /// beams of a M6 A3"); blasters fire bright spheres (wiki
    /// Mimung Blaster: "blasters fire bright spheres", Mimung
    /// itself "shoots purple rings of energy"); thermo = a
    /// particle stream; EMP = electric arc; auto-cannons and
    /// railguns = tracer streaks; scatterguns (.50AS / FlaK /
    /// Icarus) = pellet spread; pulsed lasers = elongated
    /// bolts (Berger blue, Nirai cyan-green, Vossk green --
    /// shades are Jewel's calls). GoF1: the original shot
    /// meshes on disk are laser_blue/green/red,
    /// plasma_blue/green/red/alien, photon1/2/3,
    /// thermo_yellow/red/green and alien_laser, so GoF1 colours
    /// follow those mesh names (which tier gets which colour
    /// is Jewel's call). Deep and GroundFire scatter get their
    /// own class looks through the same table. There are NO
    /// GoF3 weapons in the catalogue yet, so no GoF3 shot
    /// exists to style; add its rows here when they import.
    /// Widths/shades are Jewel's calls approximating the
    /// originals -- Jesse's phone test decides.</summary>
    public enum ShotVisualKind
    {
        Bolt, Beam, Sphere, Ring, Thermo, EmpArc, Tracer, Flak
    }

    public struct ShotStyle
    {
        public ShotVisualKind Kind;
        public Color Core;
        public Color Glow;
        public float Width;
        public float GlowWidth;
        // Build #461 (Jesse): every weapon's OWN firing
        // graphic. Individualize() fills these from the
        // weapon id+name so no two weapons share a shot:
        // Pulse = sphere/ring/pellet/wave count along the
        // shot, Wave = sideways wave amplitude (m),
        // Phase = wave phase, Taper = profile exponent,
        // Flash = muzzle-flash / flame scale, Seed = the
        // weapon's signature hash (missile fins/bands too).
        public float Pulse;
        public float Wave;
        public float Phase;
        public float Taper;
        public float Flash;
        public int Seed;
        // Build #462 (Jesse): short consecutive bursts like
        // GoF2, not all long laser shots. BurstCount > 0 =
        // the shot is a train of that many short segments
        // (SegmentMetres long, GapMetres of nothing between)
        // travelling muzzle->target over TravelSec; Apply()
        // takes a phase 0..1 for the travel. BurstCount 0 =
        // continuous (Beam / Thermo stream / EmpArc), which
        // is those classes' original-game default. Counts,
        // lengths, gaps and travel times are Jewel's calls,
        // per-weapon from the signature hash.
        public int BurstCount;
        public float SegmentMetres;
        public float GapMetres;
        public float TravelSec;

        public ShotStyle(ShotVisualKind kind, Color core, Color glow,
            float width, float glowWidth)
        {
            Kind = kind;
            Core = core;
            Glow = glow;
            Width = width;
            GlowWidth = glowWidth;
            Pulse = 14f;
            Wave = 0.06f;
            Phase = 0f;
            Taper = 1f;
            Flash = 1f;
            Seed = 0;
            // Build #462 defaults by kind (Jewel's calls);
            // Individualize() varies them per weapon.
            switch (kind)
            {
                case ShotVisualKind.Bolt:
                    BurstCount = 4; SegmentMetres = 14f;
                    GapMetres = 10f; TravelSec = 0.24f; break;
                case ShotVisualKind.Tracer:
                    BurstCount = 6; SegmentMetres = 9f;
                    GapMetres = 8f; TravelSec = 0.22f; break;
                case ShotVisualKind.Sphere:
                    BurstCount = 4; SegmentMetres = 12f;
                    GapMetres = 10f; TravelSec = 0.26f; break;
                case ShotVisualKind.Ring:
                    BurstCount = 5; SegmentMetres = 8f;
                    GapMetres = 9f; TravelSec = 0.26f; break;
                case ShotVisualKind.Flak:
                    BurstCount = 6; SegmentMetres = 7f;
                    GapMetres = 7f; TravelSec = 0.20f; break;
                default: // Beam / Thermo / EmpArc: continuous
                    BurstCount = 0; SegmentMetres = 0f;
                    GapMetres = 0f; TravelSec = 0f; break;
            }
        }
    }

    public static class WeaponShotStyles
    {
        private static Color C(float r, float g, float b)
        {
            return new Color(r, g, b, 1f);
        }

        /// <summary>Stock gun = GoF2 starter Nirai Impulse EX 1:
        /// a cyan-green pulsed laser bolt.</summary>
        public static ShotStyle Stock
        {
            get
            {
                return new ShotStyle(ShotVisualKind.Bolt,
                    C(0.75f, 1f, 0.85f), C(0.15f, 0.95f, 0.55f),
                    0.09f, 0.30f);
            }
        }

        /// <summary>NPC/raider fire: red-orange bolt, the enemy
        /// shot colour, segmented with glow like the player's.</summary>
        public static ShotStyle Enemy
        {
            get
            {
                return new ShotStyle(ShotVisualKind.Bolt,
                    C(1f, 0.85f, 0.6f), C(1f, 0.30f, 0.08f),
                    0.09f, 0.30f);
            }
        }

        /// <summary>Build #461 (Jesse): every weapon unique
        /// individual firing graphics. The base style is the
        /// original game's look (GoF1 shot-mesh colours, GoF2
        /// wiki class looks, Deep, GroundFire env — there are
        /// NO GoF3 weapons in the catalogue yet, so no GoF3
        /// shot exists to style; add its base rows in BaseFor
        /// when they import and they individualize for free).
        /// Individualize then shifts hue/saturation/value
        /// inside that family and derives unique widths,
        /// pulse count, wave, phase, taper and flash scale
        /// from the weapon's id+name hash, so each of the
        /// 150 catalogue weapons fires its own graphic —
        /// primaries and turrets through Apply(), secondaries
        /// through Missile's body/flame/trail/fins.</summary>
        public static ShotStyle For(WeaponDef def)
        {
            if (def == null)
            {
                return Stock;
            }
            return Individualize(def, BaseFor(def));
        }

        private static int Signature(string id, string name)
        {
            // FNV-1a over id+name: stable across runs/saves.
            uint h = 2166136261u;
            string s = (id ?? "") + "|" + (name ?? "");
            for (int i = 0; i < s.Length; i++)
            {
                h ^= s[i];
                h *= 16777619u;
            }
            return (int)h;
        }

        private static float Frac(int seed, int salt)
        {
            uint x = (uint)(seed ^ (salt * unchecked((int)0x9E3779B9)));
            x ^= x >> 16; x *= 0x7FEB352Du;
            x ^= x >> 15; x *= 0x846CA68Bu;
            x ^= x >> 16;
            return (x & 0xFFFFFF) / 16777216f;
        }

        private static Color Shift(Color c, float dh, float ds,
            float dv)
        {
            float h, s, v;
            Color.RGBToHSV(c, out h, out s, out v);
            h = Mathf.Repeat(h + dh, 1f);
            s = Mathf.Clamp01(s * ds);
            v = Mathf.Clamp01(v * dv);
            Color o = Color.HSVToRGB(h, s, v);
            o.a = c.a;
            return o;
        }

        private static ShotStyle Individualize(WeaponDef def,
            ShotStyle st)
        {
            int seed = Signature(def.Id, def.Name);
            st.Seed = seed;
            float dh = (Frac(seed, 1) - 0.5f) * 0.10f;
            st.Core = Shift(st.Core, dh * 0.6f,
                0.82f + Frac(seed, 2) * 0.36f,
                0.88f + Frac(seed, 3) * 0.24f);
            st.Glow = Shift(st.Glow, dh,
                0.85f + Frac(seed, 4) * 0.30f,
                0.85f + Frac(seed, 5) * 0.30f);
            st.Width *= 0.80f + Frac(seed, 6) * 0.60f;
            st.GlowWidth *= 0.78f + Frac(seed, 7) * 0.72f;
            float basePulse;
            switch (st.Kind)
            {
                case ShotVisualKind.Beam: basePulse = 3f; break;
                case ShotVisualKind.Sphere: basePulse = 14f; break;
                case ShotVisualKind.Ring: basePulse = 18f; break;
                case ShotVisualKind.Thermo: basePulse = 22f; break;
                case ShotVisualKind.EmpArc: basePulse = 8f; break;
                case ShotVisualKind.Flak: basePulse = 24f; break;
                case ShotVisualKind.Tracer: basePulse = 5f; break;
                default: basePulse = 6f; break;
            }
            st.Pulse = Mathf.Max(2f, basePulse
                + (Frac(seed, 8) - 0.5f) * basePulse * 0.9f);
            st.Wave = 0.02f + Frac(seed, 9) * 0.20f;
            st.Phase = Frac(seed, 10) * 6.2832f;
            st.Taper = 0.45f + Frac(seed, 11) * 0.95f;
            st.Flash = 0.70f + Frac(seed, 12) * 0.95f;
            // Build #462 (Jesse): this weapon's own burst --
            // count/length/gap/travel from the signature, so
            // two same-class weapons burst differently too.
            // Heavy single-shot classes (railgun, mass driver,
            // howitzer, photon) burst fewer/longer; rotary/
            // gatling/machine-gun classes burst more/shorter.
            // All numbers Jewel's calls. Continuous kinds
            // (Beam/Thermo/EmpArc) keep BurstCount 0.
            if (st.BurstCount > 0)
            {
                string nm = def.Name ?? "";
                bool heavy = nm.Contains("Railgun")
                    || nm.StartsWith("Mass Driver")
                    || nm.Contains("Howitzer")
                    || nm.Contains("Photon")
                    || nm.Contains("Cannon");
                bool rotary = nm.Contains("Gatling")
                    || nm.Contains("Rotary")
                    || nm.Contains("Machine Gun")
                    || nm.Contains("Autocannon")
                    || nm.Contains("Micro Gun");
                int lo = heavy ? 2 : rotary ? 5 : 3;
                int hi = heavy ? 3 : rotary ? 8 : 5;
                if (st.Kind == ShotVisualKind.Flak)
                {
                    lo = 5; hi = 8;
                }
                st.BurstCount = lo + (int)(Frac(seed, 13)
                    * (hi - lo + 1));
                if (st.BurstCount > hi) st.BurstCount = hi;
                st.SegmentMetres *= (heavy ? 1.5f : rotary
                    ? 0.7f : 1f) * (0.75f + Frac(seed, 14) * 0.6f);
                st.GapMetres *= 0.7f + Frac(seed, 15) * 0.7f;
                st.TravelSec *= 0.85f + Frac(seed, 16) * 0.4f;
            }
            return st;
        }

        private static ShotStyle BaseFor(WeaponDef def)
        {
            string id = def.Id ?? "";
            string name = def.Name ?? "";

            // ---- GoF3 (build #462, Jesse: GoF3 follows its
            // game defaults) ---- FLAG: there are NO GoF3
            // weapons in the catalogue and no GoF3 shot data
            // on disk, so no real GoF3 default can be styled
            // yet. This branch is table-ready only: an
            // imported gof3_ weapon bursts as a bolt (the
            // common GoF default) until its real class rows
            // land here. Placeholder is Jewel's call, not
            // claimed GoF3 canon.
            if (id.StartsWith("gof3_"))
            {
                return Bolt(C(0.90f, 0.97f, 1f),
                    C(0.30f, 0.80f, 1f));
            }

            // Build #460: new GroundFire weapons — env colour,
            // kind by name (beam/lance, blaster spheres,
            // flak/scatter pellets, railgun tracer, else bolt).
            if (id.StartsWith("gf_weapon_"))
            {
                Color glow = id.StartsWith("gf_weapon_sky_")
                    ? C(0.35f, 0.75f, 1f)
                    : id.StartsWith("gf_weapon_ground_")
                        ? C(1f, 0.55f, 0.15f)
                        : id.StartsWith("gf_weapon_underwater_")
                            ? C(0.15f, 0.85f, 0.80f)
                            : C(0.65f, 0.35f, 1f);
                // Build #462: Tesla arc wins over IsBeam --
                // Stormcell is an electric arc, not a beam.
                if (name.Contains("Tesla"))
                    return new ShotStyle(ShotVisualKind.EmpArc,
                        C(0.92f, 0.98f, 1f), glow, 0.08f, 0.30f);
                if (def.IsBeam)
                    return new ShotStyle(ShotVisualKind.Beam,
                        C(1f, 0.95f, 1f), glow, 0.16f, 0.52f);
                if (name.Contains("Blaster")
                    || name.Contains("Pressure Wave"))
                    return Sphere(C(1f, 0.95f, 0.90f), glow);
                if (name.Contains("Flak")
                    || name.Contains("Scatter"))
                    return new ShotStyle(ShotVisualKind.Flak,
                        C(1f, 0.92f, 0.70f), glow, 0.07f, 0.20f);
                if (name.Contains("Railgun")
                    || name.Contains("Autocannon")
                    || name.Contains("Machine Gun")
                    || name.Contains("Turret"))
                    return Tracer(C(1f, 0.97f, 0.88f), glow);
                return Bolt(C(0.92f, 0.96f, 1f), glow);
            }
            if (def.IsScatterGun)
            {
                // GroundFire scatter gun: orange pellet fan.
                return new ShotStyle(ShotVisualKind.Flak,
                    C(1f, 0.9f, 0.6f), C(1f, 0.45f, 0.10f),
                    0.08f, 0.20f);
            }

            // ---- GoF1 (mesh-name colours, see class doc) ----
            switch (id)
            {
                case "gof1_000": // Mercury, laser_blue
                    return Bolt(C(0.80f, 0.92f, 1f), C(0.15f, 0.45f, 1f));
                case "gof1_001": // Onyx, laser_green
                    return Bolt(C(0.85f, 1f, 0.85f), C(0.15f, 0.95f, 0.30f));
                case "gof1_002": // Omega, laser_red
                    return Bolt(C(1f, 0.85f, 0.80f), C(1f, 0.15f, 0.12f));
                case "gof1_009": // Xenon, photon1
                    return Photon(C(0.85f, 1f, 1f), C(0.20f, 0.85f, 0.95f));
                case "gof1_010": // Argon, photon2
                    return Photon(C(0.90f, 0.95f, 1f), C(0.30f, 0.50f, 1f));
                case "gof1_011": // Iridium, photon3
                    return Photon(C(1f, 0.90f, 1f), C(0.65f, 0.30f, 1f));
                case "gof1_012": // Helios, thermo_yellow
                    return Thermo(C(1f, 0.95f, 0.70f), C(1f, 0.75f, 0.15f));
                case "gof1_013": // Nemesis, thermo_red
                    return Thermo(C(1f, 0.85f, 0.65f), C(1f, 0.30f, 0.10f));
                case "gof1_014": // Hydra, thermo_green
                    return Thermo(C(0.85f, 1f, 0.80f), C(0.30f, 0.95f, 0.35f));
                case "gof1_022": // Vulcan, plasma_blue
                    return Sphere(C(0.85f, 0.93f, 1f), C(0.20f, 0.50f, 1f));
                case "gof1_023": // Meteor, plasma_green
                    return Sphere(C(0.88f, 1f, 0.88f), C(0.25f, 0.95f, 0.40f));
                case "gof1_024": // Anubis, plasma_red
                    return Sphere(C(1f, 0.88f, 0.82f), C(1f, 0.25f, 0.15f));
                case "gof1_025": // Noum'ssk, plasma_alien
                    return Sphere(C(0.85f, 1f, 0.92f), C(0.10f, 0.90f, 0.55f));
                case "gof1_026": // Ngook, alien_laser
                    return new ShotStyle(ShotVisualKind.Bolt,
                        C(0.85f, 1f, 0.85f), C(0.20f, 1f, 0.35f),
                        0.13f, 0.40f);
            }

            // ---- Deep ----
            if (id.StartsWith("deep_"))
            {
                if (name.StartsWith("Coil Gun"))
                {
                    return new ShotStyle(ShotVisualKind.Bolt,
                        C(1f, 0.92f, 1f), C(0.70f, 0.35f, 1f),
                        0.14f, 0.44f);
                }
                if (name.StartsWith("Fusion Cannon"))
                {
                    return Sphere(C(0.88f, 1f, 0.90f), C(0.25f, 0.95f, 0.45f));
                }
                if (name == "Eclipse")
                {
                    return new ShotStyle(ShotVisualKind.Beam,
                        C(0.90f, 1f, 0.85f), C(0.45f, 1f, 0.30f),
                        0.16f, 0.52f);
                }
                // Railguns / Mass Drivers: pale tracer streaks.
                return Tracer(C(1f, 0.98f, 0.90f), C(0.65f, 0.85f, 1f));
            }

            // ---- GoF2 ----
            if (def.IsBeam)
            {
                // M6 series: continuous PURPLE beam, thicker and
                // deeper violet on the A4 Raccoon.
                bool raccoon = id == "gof2_228";
                return new ShotStyle(ShotVisualKind.Beam,
                    C(1f, 0.92f, 1f),
                    raccoon ? C(0.62f, 0.18f, 1f) : C(0.72f, 0.30f, 1f),
                    raccoon ? 0.20f : 0.16f,
                    raccoon ? 0.62f : 0.52f);
            }
            if (name == "Dark Matter Laser")
            {
                return new ShotStyle(ShotVisualKind.Bolt,
                    C(0.95f, 0.88f, 1f), C(0.45f, 0.15f, 0.85f),
                    0.15f, 0.48f);
            }
            if (name == "Disruptor Laser")
            {
                return Bolt(C(0.90f, 1f, 1f), C(0.25f, 0.90f, 0.95f));
            }
            if (name.StartsWith("Berger Focus")
                || name.StartsWith("Berger Retribution")
                || name.StartsWith("Berger Converge"))
            {
                // Berger pulsed lasers: blue bolts.
                return Bolt(C(0.82f, 0.92f, 1f), C(0.20f, 0.50f, 1f));
            }
            if (name.StartsWith("Nirai Impulse")
                || name.StartsWith("Nirai Charged"))
            {
                return Stock;
            }
            if (name == "V'skorr" || name == "Sh'koom")
            {
                // Vossk pulsed lasers: green bolts.
                return Bolt(C(0.85f, 1f, 0.85f), C(0.20f, 0.95f, 0.30f));
            }
            if (name == "Mimung Blaster")
            {
                // "It shoots purple rings of energy" (wiki).
                return new ShotStyle(ShotVisualKind.Ring,
                    C(1f, 0.90f, 1f), C(0.68f, 0.25f, 1f),
                    0.26f, 0.52f);
            }
            if (name.EndsWith("Blaster"))
            {
                // Gram / Ridil / Tyrfing: bright energy spheres.
                return Sphere(C(1f, 0.92f, 0.75f), C(1f, 0.55f, 0.15f));
            }
            if (name == "N'saan" || name == "K'booskk"
                || name == "Sh'gaal" || name == "H'nookk"
                || name == "L'ksaar")
            {
                // Vossk blasters (+ L'ksaar turret): green spheres.
                return Sphere(C(0.88f, 1f, 0.88f), C(0.25f, 0.95f, 0.35f));
            }
            if (name == "Shock Blast")
            {
                // Build #462: GoF2 Shock Blast = expanding
                // shockwave centred on the ship (no projectile).
                // Pale cyan-white shell/rings in Missile; exact
                // original tint uncertain from local sources --
                // Jewel's call, signature still individualizes.
                return Sphere(C(1f, 0.99f, 1f),
                    C(0.35f, 0.85f, 1f));
            }
            if (def.IsEmpIon)
            {
                return new ShotStyle(ShotVisualKind.EmpArc,
                    C(0.90f, 0.98f, 1f), C(0.25f, 0.65f, 1f),
                    0.07f, 0.26f);
            }
            if (name.StartsWith("Thermic") || name.StartsWith("ReHeat")
                || name.StartsWith("MaxHeat"))
            {
                return Thermo(C(1f, 0.88f, 0.65f), C(1f, 0.42f, 0.10f));
            }
            if (name.StartsWith("SunFire"))
            {
                return Thermo(C(1f, 0.98f, 0.85f), C(1f, 0.72f, 0.18f));
            }
            if (name == "Nirai .50AS" || name.StartsWith("Berger FlaK")
                || name.StartsWith("Icarus Heavy"))
            {
                // Scatterguns: pellet spread.
                return new ShotStyle(ShotVisualKind.Flak,
                    C(1f, 0.92f, 0.70f), C(1f, 0.60f, 0.20f),
                    0.07f, 0.18f);
            }
            if (name.StartsWith("PE "))
            {
                // Plasma collector turrets: green collection beam.
                return new ShotStyle(ShotVisualKind.Beam,
                    C(0.88f, 1f, 0.88f), C(0.30f, 0.95f, 0.45f),
                    0.12f, 0.40f);
            }
            if (name.Contains("Railgun"))
            {
                return Tracer(C(0.95f, 0.99f, 1f), C(0.45f, 0.80f, 1f));
            }
            if (name.StartsWith("Mass Driver"))
            {
                return Tracer(C(1f, 0.95f, 1f), C(0.75f, 0.55f, 1f));
            }
            // Auto-cannons and turret guns (Micro Gun, Scram
            // Cannon, Hammerhead, Berger AGT, Skuld, Archimedes,
            // Matador): pale tracer streaks.
            return Tracer(C(1f, 0.96f, 0.82f), C(1f, 0.72f, 0.28f));
        }

        private static ShotStyle Bolt(Color core, Color glow)
        {
            return new ShotStyle(ShotVisualKind.Bolt, core, glow,
                0.09f, 0.30f);
        }

        private static ShotStyle Photon(Color core, Color glow)
        {
            return new ShotStyle(ShotVisualKind.Bolt, core, glow,
                0.20f, 0.58f);
        }

        private static ShotStyle Sphere(Color core, Color glow)
        {
            return new ShotStyle(ShotVisualKind.Sphere, core, glow,
                0.24f, 0.52f);
        }

        private static ShotStyle Thermo(Color core, Color glow)
        {
            return new ShotStyle(ShotVisualKind.Thermo, core, glow,
                0.15f, 0.36f);
        }

        private static ShotStyle Tracer(Color core, Color glow)
        {
            return new ShotStyle(ShotVisualKind.Tracer, core, glow,
                0.045f, 0.13f);
        }

        private static Texture2D softTexture;

        /// <summary>Soft across-width falloff so a shot glows
        /// like the originals instead of a hard-edged solid
        /// line. Generated once, shared by every tracer
        /// material (LineRenderer UV v runs across the width).</summary>
        public static Texture2D SoftTexture()
        {
            if (softTexture != null)
            {
                return softTexture;
            }
            const int w = 16;
            const int h = 64;
            softTexture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                float a = Mathf.Sin(v * Mathf.PI);
                a = a * a;
                for (int x = 0; x < w; x++)
                {
                    softTexture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            softTexture.wrapMode = TextureWrapMode.Clamp;
            softTexture.Apply();
            return softTexture;
        }

        /// <summary>Shape one shot: segmented positions, width
        /// profile and alpha gradient for the style's kind, on
        /// the core line and (when given) its additive glow
        /// line. Material colours are the caller's (Core on the
        /// core material, Glow on the glow material).</summary>
        /// <summary>Build #462: phase 0..1 is the burst
        /// train's travel muzzle->target (callers re-Apply
        /// each frame while the shot is up). Continuous kinds
        /// ignore phase. Default phase puts the train
        /// mid-flight for one-shot callers.</summary>
        public static void Apply(LineRenderer core, LineRenderer glow,
            Vector3 from, Vector3 to, ShotStyle style,
            float phase = 0.45f)
        {
            Vector3 dir = to - from;
            float len = dir.magnitude;
            Vector3 fwd = len > 0.001f ? dir / len : Vector3.forward;
            Vector3 side = Vector3.Cross(fwd, Vector3.up);
            if (side.sqrMagnitude < 0.001f)
            {
                side = Vector3.Cross(fwd, Vector3.right);
            }
            side.Normalize();
            Vector3 up = Vector3.Cross(side, fwd);

            bool burst = style.BurstCount > 0 && len > 1f;
            int points;
            if (burst)
            {
                // Enough samples that short segments and the
                // gaps between them both resolve.
                points = 97;
            }
            else switch (style.Kind)
            {
                case ShotVisualKind.Beam: points = 9; break;
                case ShotVisualKind.Sphere: points = 33; break;
                case ShotVisualKind.Ring: points = 41; break;
                case ShotVisualKind.Thermo: points = 33; break;
                case ShotVisualKind.EmpArc: points = 21; break;
                case ShotVisualKind.Flak: points = 25; break;
                case ShotVisualKind.Tracer: points = 9; break;
                default: points = 13; break;
            }
            // Burst train geometry (metres along the shot):
            // segment+gap repeat BurstCount times; the whole
            // train slides from just behind the muzzle to
            // just past the target as phase goes 0->1. Short
            // shots shrink the train to fit.
            float seg = style.SegmentMetres;
            float gap = style.GapMetres;
            float train = burst
                ? style.BurstCount * seg
                    + (style.BurstCount - 1) * gap : 0f;
            if (burst && train > len * 0.9f)
            {
                float k = len * 0.9f / train;
                seg *= k; gap *= k; train *= k;
            }
            float trainStart = -train
                + Mathf.Clamp01(phase) * (len + train);
            Vector3[] pos = new Vector3[points];
            Keyframe[] coreKeys = new Keyframe[points];
            Keyframe[] glowKeys = new Keyframe[points];
            for (int i = 0; i < points; i++)
            {
                float t = i / (float)(points - 1);
                Vector3 p = from + dir * t;
                float profile;
                switch (style.Kind)
                {
                    case ShotVisualKind.Beam:
                        // Steady beam, muzzle swell + this
                        // weapon's own ripple (build #461).
                        p += side * (Mathf.Sin(t * style.Pulse
                            * 6.2832f + style.Phase)
                            * style.Wave * Mathf.Sin(t * Mathf.PI));
                        profile = 0.85f + 0.45f * Mathf.Exp(-t * 9f)
                            + 0.16f * Mathf.Sin(t * style.Pulse
                                * 12.566f + style.Phase);
                        break;
                    case ShotVisualKind.Sphere:
                        // Bright spheres strung along the shot.
                        profile = 0.25f + 0.75f * Mathf.Pow(
                            0.5f + 0.5f * Mathf.Sin(t * Mathf.PI
                                * style.Pulse + style.Phase),
                            1f + style.Taper);
                        break;
                    case ShotVisualKind.Ring:
                        // Sharp energy rings (Mimung).
                        profile = 0.12f + 0.88f * Mathf.Pow(
                            0.5f + 0.5f * Mathf.Sin(t * Mathf.PI
                                * style.Pulse + style.Phase),
                            2.5f + style.Taper * 2f);
                        break;
                    case ShotVisualKind.Thermo:
                        // Wavy particle stream.
                        p += side * (Mathf.Sin(t * style.Pulse
                                * 1.82f + style.Phase) * style.Wave)
                            + up * (Mathf.Cos(t * style.Pulse
                                * 1.55f + style.Phase) * style.Wave);
                        profile = 0.35f + 0.65f * Mathf.Pow(
                            0.5f + 0.5f * Mathf.Sin(t * Mathf.PI
                                * style.Pulse + style.Phase),
                            1f + style.Taper);
                        break;
                    case ShotVisualKind.EmpArc:
                        // Jagged electric arc.
                        float jag = (i % 2 == 0 ? 1f : -1f)
                            * (0.06f + style.Wave)
                            * Mathf.Sin(t * Mathf.PI)
                            * (0.7f + 0.6f * Mathf.Abs(Mathf.Sin(
                                t * style.Pulse + style.Phase)));
                        p += side * jag + up * jag * 0.6f;
                        profile = 0.7f + 0.5f * Mathf.Sin(t * Mathf.PI);
                        break;
                    case ShotVisualKind.Flak:
                        // Pellet dots with gaps between.
                        profile = Mathf.Pow(
                            0.5f + 0.5f * Mathf.Sin(t * Mathf.PI
                                * style.Pulse + style.Phase),
                            3f + style.Taper * 4f);
                        break;
                    case ShotVisualKind.Tracer:
                        // Thin streak, fat at the muzzle, gone by
                        // the far end.
                        p += side * (Mathf.Sin(t * style.Pulse
                            * 6.2832f + style.Phase)
                            * style.Wave * 0.4f
                            * Mathf.Sin(t * Mathf.PI));
                        profile = Mathf.Pow(1f - t, style.Taper);
                        break;
                    default:
                        // Pulsed bolt: tapered spindle.
                        p += side * (Mathf.Sin(t * style.Pulse
                            * 6.2832f + style.Phase)
                            * style.Wave * 0.5f
                            * Mathf.Sin(t * Mathf.PI));
                        profile = Mathf.Sin(Mathf.Clamp01(
                            0.08f + t * 0.92f) * Mathf.PI);
                        profile = 0.25f + 0.75f
                            * Mathf.Pow(profile, style.Taper);
                        break;
                }
                if (burst)
                {
                    // Build #462: carve the burst train --
                    // full profile inside a segment (spindle
                    // ends, kind texture from Pulse), nothing
                    // in the gaps or outside the train. This
                    // is what stops a pulsed shot reading as
                    // one long laser line.
                    float u = t * len - trainStart;
                    if (u < 0f || u > train)
                    {
                        profile = 0.001f;
                    }
                    else
                    {
                        float cell = seg + gap;
                        float inCell = u - Mathf.Floor(u / cell)
                            * cell;
                        if (inCell > seg)
                        {
                            profile = 0.001f;
                        }
                        else
                        {
                            float s = seg > 0.001f
                                ? inCell / seg : 0f;
                            float spindle = Mathf.Sin(
                                Mathf.Clamp01(s) * Mathf.PI);
                            spindle = 0.15f + 0.85f * Mathf.Pow(
                                spindle, style.Taper);
                            float texture = 1f;
                            if (style.Kind
                                    == ShotVisualKind.Sphere
                                || style.Kind
                                    == ShotVisualKind.Ring
                                || style.Kind
                                    == ShotVisualKind.Flak)
                            {
                                texture = 0.35f + 0.65f
                                    * Mathf.Pow(0.5f + 0.5f
                                        * Mathf.Sin(s
                                            * style.Pulse
                                            + style.Phase),
                                        1f + style.Taper);
                            }
                            profile = spindle * texture;
                        }
                    }
                }
                pos[i] = p;
                coreKeys[i] = new Keyframe(t, style.Width * profile);
                glowKeys[i] = new Keyframe(t, style.GlowWidth * profile);
            }
            ShapeLine(core, pos, coreKeys, 1f);
            if (glow != null)
            {
                ShapeLine(glow, pos, glowKeys, 0.55f);
            }
        }

        private static void ShapeLine(LineRenderer lr, Vector3[] pos,
            Keyframe[] widthKeys, float alphaScale)
        {
            lr.positionCount = pos.Length;
            lr.SetPositions(pos);
            lr.widthMultiplier = 1f;
            lr.widthCurve = new AnimationCurve(widthKeys);
            Gradient g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.95f * alphaScale, 0f),
                    new GradientAlphaKey(0.85f * alphaScale, 0.75f),
                    new GradientAlphaKey(0.25f * alphaScale, 1f)
                });
            lr.colorGradient = g;
            lr.textureMode = LineTextureMode.Stretch;
            lr.numCapVertices = 4;
            lr.numCornerVertices = 2;
            lr.enabled = true;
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
    ///     range, and turrets engage at the FITTED turret's GoF2
    ///     range (3000 m, the GoF2 lock-on range, only when nothing
    ///     is fitted or the fitted turret is a PE collector — see
    ///     VehicleTurretSystem.TurretRangeFor). Mines (AMR Saber,
    ///     Ksann'k, Neetha EMP) and Shock Blast have no GoF2 range
    ///     (mines are dropped, not fired; Shock Blast detonates in
    ///     place, wiki range 0 m) — they keep the Edo fallback
    ///     (3300 m) in the Range field, flagged in Notes; the
    ///     field is unused for them now (build #127: mines and
    ///     Shock Blast need no lock).
    ///   - Secondary BEHAVIOUR (build #127): fid 15 (secondary
    ///     steerable: 0 = not steerable, 1 = steerable, absent =
    ///     guided missile) + the GoF2 wiki Type per weapon:
    ///     Homing (guided missiles, GoF1 missiles, Deep
    ///     torpedoes); DumbFire (rockets G'liissk / Jet / Amour,
    ///     Berger SGs, EMP grenades, AMR nukes, Ion Lambda
    ///     ionization missiles, Fireworks — fly straight, no lock,
    ///     no steering); Mine (AMR Saber / Neétha EMP / Ksann'k —
    ///     dropped behind the ship, persist for the GoF2 lifetime
    ///     40/50/60 s from fid 12, detonate on proximity);
    ///     ShockBlast (Shock Blast — in-place shockwave centred on
    ///     the ship, no projectile, no lock); Sentry (T'Suum —
    ///     deploys a stationary gun that auto-fires at hostiles).
    ///     Cluster missiles fire a volley: Shesha 3, Garuda-IV 4
    ///     (wiki: "only splits into 4 upon firing"), Patala 5
    ///     (wiki: 90 x 5 = 450 total) — Shesha's 3 is inferred
    ///     from the Shesha → Garuda-IV → Patala chain, flagged.
    ///   - Blast radius: fid 14 (secondary magnitude) / 2, in
    ///     metres — verified against the wiki: Ksann'k 5000 →
    ///     2500 m, Fireworks 20000 → 10000 m, AMR Saber 1000 →
    ///     500 m ("1/5th of Ksann'k"). Applies to mines, nukes,
    ///     EMP bombs, Shock Blast (80000 → 40000 m — in
    ///     Groundfire's compressed world any radius past ~500 m
    ///     covers the whole local fight, so the GoF2 value is
    ///     used as-is), Liberator and the Ion Lambdas. 0 =
    ///     single-target: only the locked target takes damage.
    ///     The PE turrets are plasma collectors, not guns — their
    ///     range is the GoF2 collection range (4000/5000/6000 m),
    ///     also flagged.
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
    ///
    /// GALAXY ON FIRE 1 (2026-11-30, Jesse: "import all weapons
    /// from Galaxy on Fire 1") — the 18 GoF1 weapons below, appended
    /// after the 80 GoF2 entries (existing entries and ids untouched).
    ///   SOURCE (read, not invented): the game itself —
    ///   ~/workspace/user/files/Galaxy_On_Fire_3D_1.1.5_133_84jy.ipa
    ///   (18,122,445 B, MD5 b1129d5f8ae72bb0758a2c6d0fa8412e), extracted
    ///   to ~/workspace/gof1_weapons/; Info.plist verified
    ///   (www.fishlabs.net.GalaxyOnFire, CFBundleVersion 1.1.5).
    ///   Weapons data: data/txt/items.txt — 28 records, 11 fields:
    ///   id, type, f2, f3, f4, minPrice, maxPrice, damage,
    ///   loadingMs, lifetimeMs, speedFactor. Names + descriptions:
    ///   gb.lang (length-prefixed string table, 648 entries; item
    ///   names at entries 125–179, in items.txt order).
    ///   Cross-check (galaxyonfire.fandom.com): Mercury + Omega
    ///   infoboxes match items.txt EXACTLY (Mercury dmg 4 / 560 ms /
    ///   3700 cr; Omega dmg 22 / 500 ms / 25600 cr); weapon classes
    ///   confirmed (Laser / Plasma / Photon / Thermo / Missile); the
    ///   wiki's 18-name GOF1 Weapons list = these 18 records.
    ///   MAPPING (GoF1 → Groundfire, same rules as GoF2 above):
    ///   - Type: 0 Laser / 1 Plasma / 2 Photon / 3 Missile /
    ///     4 Thermo → Primary, except 3 Missile → Secondary.
    ///     (GoF1's own UI: missiles fire from a separate button;
    ///     GoF1 has no turrets.) Type 5 Shield (Proton / Titan /
    ///     Atlas) and type 6 Cargo (7 commodities) are NOT weapons
    ///     and are NOT in this file — they belong to the equipment /
    ///     commodity imports; their records are items.txt 6–8 and
    ///     15–21 (names + prices in gb.lang entries 137–141, 155–167).
    ///     CORRECTION (build #127): the type map used to read
    ///     1 Thermo / 4 Plasma — backwards. The audit proved it
    ///     from gb.lang's own name order (entries 122–176, in
    ///     items.txt order: Helios/Nemesis/Hydra sit at positions
    ///     12–14, Vulcan/Meteor/Anubis at 22–24) and from the
    ///     wiki's Helios trivia ("fastest rate of fire of all the
    ///     Thermo weapons" — only true for the 200 ms row, which
    ///     is items.txt 12): rows 12–14 are the Thermo trio
    ///     (Helios / Nemesis / Hydra) and rows 22–24 are the
    ///     Plasma trio (Vulcan / Meteor / Anubis). The six names
    ///     were swapped in this file and are now attached to the
    ///     right rows; the stats never moved (they belong to the
    ///     row). The GoF1 port mod (gof1_weapons_v15.zip, already
    ///     delivered) already had the right assignment — this fix
    ///     aligns Groundfire with it. Type 1 = Plasma also fits
    ///     Noum'ssk (row 25: "similar to Terran plasma
    ///     technology").
    ///   - Projectiles per shot: the GoF1 wiki lists pps = 2 for
    ///     Mercury / Onyx / Omega (lasers), Xenon (photon),
    ///     Vulcan (plasma) and the four missiles Orca / Styx /
    ///     Thor / Ghe'msk — those nine fire twin shots/volleys
    ///     (ProjectilesPerShot = 2, see VehicleWeapon /
    ///     VehicleMissileSystem). Every other GoF1 weapon fires 1.
    ///   - Damage: items.txt field 8 (wiki-confirmed on Mercury
    ///     and Omega). Fire rate: 1000 / field 9 (loading ms,
    ///     wiki-confirmed on Mercury and Omega); primaries clamped
    ///     to [1.5, 8]/s like the GoF2 slow guns (the three Photon
    ///     cannons load at 900/1300/1900 ms — slow-charging by
    ///     design, flagged in Notes); secondaries 1.50f nominal
    ///     like ALL GoF2 secondaries (raw GoF1 missile reload is
    ///     10000 ms; the 2 s missile cooldown governs).
    ///   - Price: clamp(round(minPrice / 50) to the nearest 10,
    ///     [100, 20000]) — the GoF2 rule above. Sell price is
    ///     buy / 2 in GoF1 (wiki: Mercury 1850, Omega 12800).
    ///   - Range / speed / lifetime: the GoF2 formula applied to
    ///     GoF1 fields — Range = speedFactor x lifetimeMs / 14.4,
    ///     ProjectileSpeedMs = speedFactor x 250 km/h, lifetime =
    ///     lifetimeMs / 1000. GoF1 has NO published ranges, so
    ///     this is the GoF2 formula on GoF1 fields, not a wiki
    ///     cross-check (flagged in the report, not per weapon).
    ///   - Unidentified fields (no Groundfire equivalent, kept
    ///     out of the entries): f2 (0/1 — set on the top Terran
    ///     weapon of each family: Omega, Thor, Atlas, Iridium,
    ///     Anubis, Hydra; likely a top-tier / availability flag),
    ///     f3 (10–100, falls as price rises within each family),
    ///     f4 (1 for every weapon; 0/1/2 on commodities).
    ///
    /// DEEP ODYSSEY (2026-11-30, Jesse: "import all weapons from
    /// Deep Odyssey") — the 16 Deep weapons below, appended after
    /// the 18 GoF1 entries (existing entries and ids untouched;
    /// catalogue is now 80 GoF2 + 18 GoF1 + 16 Deep = 114).
    ///   SOURCE (read, not invented): the game itself — Fishlabs
    ///   "Deep 3D Submarine Odyssey" J2ME JAR, extracted to
    ///   ~/workspace/deep_ref/extracted/; weapons data:
    ///   data/txt/equipment.txt rows 0–14 + 42 — 9 fields:
    ///   id, type, f3, minPrice, maxPrice, damage, chargeMs,
    ///   rangeRaw, speed. Names: data/lang/items.lang (index
    ///   id×2). Stat labels / units: item screen class j
    ///   (cls/j.txt). Every figure cross-checked against the
    ///   research report ~/workspace/deep_ref/DEEP_OCEAN_DESIGN.md
    ///   §0.3, which cites the same files.
    ///   MAPPING (Deep → Groundfire, same rules as GoF2 above):
    ///   - Type: 0 gun → Primary, 1 torpedo → Secondary.
    ///     (Deep has no turret weapons.) Harpoons (ids 15–17)
    ///     are fishing tools, NOT combat weapons — they are NOT
    ///     in this file; they belong to a future fishing import.
    ///   - Damage: equipment.txt field 6, as-is. Fire rate:
    ///     1000 / field 7 (charge ms) — and, DELIBERATELY, the
    ///     GoF2/GoF1 [1.5, 8]/s clamp is NOT applied to Deep
    ///     primaries: the Coil Guns charge for 2.5–5.6 s by
    ///     design (the sniper: highest damage per shot, longest
    ///     charge), so their real rates are 0.40 / 0.29 /
    ///     0.18 per second. NPC health is 8x gun DAMAGE
    ///     (hit-count model), so a slow heavy gun still kills in
    ///     8 hits — the unclamped rate only changes
    ///     time-to-kill, never hits-to-kill. Secondaries use
    ///     1.50f nominal like ALL GoF2/GoF1 secondaries (raw
    ///     Deep torpedo charge is 4000–6800 ms; the 2 s missile
    ///     cooldown governs).
    ///   - Price: the Deep MID price (dn.c = (min + max) / 2 from
    ///     equipment.txt fields 4–5), carried verbatim — the same
    ///     rule the equipment catalogue uses for Deep rows (the
    ///     GoF2 clamp would flatten the whole Deep ladder to
    ///     20000). Gof2MinPrice keeps the Deep min price for audit.
    ///     Eclipse is price 0–0 in Deep (not sold): Price 0,
    ///     NotBuyable = true. (2026-12-02: the 15 shop prices were
    ///     changed from the old clamped-min rule to Deep mids, e.g.
    ///     Serpent 1,250 → 66,838 — the mid is the report's
    ///     canonical single figure.)
    ///   - Range: the DISPLAYED metres from the report — Deep's
    ///     item screen shows raw range ÷ 3, rounded down to the
    ///     nearest 10, in metres (cls/j.txt). Raw values are in
    ///     the report's table; the displayed figure is what the
    ///     player saw in Deep, so it is what goes here.
    ///   - Speed / projectile flight: Deep's Speed (field 9) is
    ///     a bare relative number (5–35; torpedo descriptions
    ///     call Barracuda "slow" at 5 and Serpent "enormous
    ///     velocity" at 12) — it is NOT m/s, so it is kept in
    ///     Notes only. Deep stores no projectile speed and no
    ///     shot lifetime, so ProjectileSpeedMs / ShotLifetimeSec
    ///     are 0 and the missile system falls back to the Edo
    ///     values (see VehicleMissileSystem).
    ///   - HONEST CAVEAT (do not "fix" by buffing): Deep's
    ///     weapons are much shorter-ranged (500–2,260 m) and
    ///     much slower-firing (370–6,800 ms charge) than GoF2's
    ///     (1,100–5,000 m, 100–1,500 ms). They are imported
    ///     with their real Deep numbers anyway, exactly as Jesse
    ///     asked — they will feel weak next to GoF2 weapons.
    ///     That feel difference is for Jesse to judge in-game.
    ///   - Eclipse (id 42): the Gamma-class station gun, damage
    ///     40, charge 930 ms, range 500 m. In Deep it is NOT
    ///     sold in shops (price 0–0); in the story it is bought
    ///     on the black market from Fenko after killing the
    ///     bounty hunter Raoul (dialogue 34). In Groundfire it
    ///     is a mission/quest reward, NOT a shop item — it is in
    ///     the catalogue with real stats and NotBuyable = true.
    ///     GarageUI's shop list MUST skip NotBuyable entries
    ///     (otherwise AddWeaponCatalogueRow shows "BUY 0 cr"
    ///     and hands it out free — see the Weapons tab).
    /// </summary>
    public static class WeaponCatalogue
    {
        public static readonly WeaponDef[] All = new WeaponDef[]
        {
            new WeaponDef("gof2_000", 0, "Nirai Impulse EX 1", WeaponRole.Primary, 3, 2.50f, 100, 400, 400, 2700f, null, 1388.9f, 2f, isLaser: true),
            new WeaponDef("gof2_001", 1, "Nirai Impulse EX 2", WeaponRole.Primary, 5, 2.50f, 120, 6230, 400, 3000f, null, 1527.8f, 2f, isLaser: true),
            new WeaponDef("gof2_002", 2, "Nirai Charged Pulse", WeaponRole.Primary, 6, 2.63f, 190, 9510, 380, 2700f, null, 1388.9f, 2f, isLaser: true),
            new WeaponDef("gof2_003", 3, "V'skorr", WeaponRole.Primary, 7, 2.00f, 160, 8000, 500, 2700f, null, 1388.9f, 2f, isLaser: true),
            new WeaponDef("gof2_004", 4, "Sh'koom", WeaponRole.Primary, 10, 1.67f, 260, 13000, 600, 2700f, null, 1388.9f, 2f, isLaser: true),
            new WeaponDef("gof2_005", 5, "Berger Focus I", WeaponRole.Primary, 16, 1.50f, 380, 19100, 900, 3300f, null, 1527.8f, 2.2f, isLaser: true),
            new WeaponDef("gof2_006", 6, "Berger Focus II A1", WeaponRole.Primary, 17, 1.50f, 560, 28100, 850, 3600f, null, 1666.7f, 2.2f, isLaser: true),
            new WeaponDef("gof2_007", 7, "Berger Retribution", WeaponRole.Primary, 18, 1.50f, 700, 35100, 750, 3500f, null, 1597.2f, 2.2f, isLaser: true),
            new WeaponDef("gof2_008", 8, "Berger Converge IV", WeaponRole.Primary, 28, 1.50f, 1620, 81100, 850, 3000f, null, 1527.8f, 2f, isLaser: true),
            new WeaponDef("gof2_009", 9, "M6 A1 \"Wolf\"", WeaponRole.Primary, 27, 1.50f, 710, 35420, 1200, 3300f, null, 1388.9f, 2.4f, isLaser: true, isBeam: true),
            new WeaponDef("gof2_010", 10, "M6 A2 \"Cougar\"", WeaponRole.Primary, 34, 1.50f, 820, 41230, 1400, 3600f, null, 1388.9f, 2.6f, isLaser: true, isBeam: true),
            new WeaponDef("gof2_011", 11, "M6 A3 \"Wolverine\"", WeaponRole.Primary, 51, 1.50f, 2030, 101629, 1500, 3600f, null, 1388.9f, 2.6f, isLaser: true, isBeam: true),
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
            new WeaponDef("gof2_031", 31, "G'liissk", WeaponRole.Secondary, 60, 1.50f, 100, 20, 1200, 1000f, null, 833.3f, 1.2f, behaviour: SecondaryBehaviour.DumbFire),
            new WeaponDef("gof2_032", 32, "Jet Rocket", WeaponRole.Secondary, 70, 1.50f, 100, 30, 900, 1100f, null, 972.2f, 1.2f, behaviour: SecondaryBehaviour.DumbFire),
            new WeaponDef("gof2_033", 33, "Amour Rocket", WeaponRole.Secondary, 72, 1.50f, 100, 97, 2000, 1100f, null, 1111.1f, 1f, behaviour: SecondaryBehaviour.DumbFire),
            new WeaponDef("gof2_034", 34, "EMP Rocket Mk I", WeaponRole.Secondary, 10, 1.50f, 100, 50, 1000, 1300f, null, 1250f, 1f),
            new WeaponDef("gof2_035", 35, "EMP Rocket Mk II", WeaponRole.Secondary, 30, 1.50f, 100, 65, 1000, 1300f, null, 1388.9f, 1f),
            new WeaponDef("gof2_036", 36, "Edo", WeaponRole.Secondary, 70, 1.50f, 100, 90, 2000, 3300f, null, 555.6f, 6f),
            new WeaponDef("gof2_037", 37, "Intelli Jet", WeaponRole.Secondary, 100, 1.50f, 100, 259, 3000, 10000f, null, 1250f, 8f),
            new WeaponDef("gof2_038", 38, "S'koonn", WeaponRole.Secondary, 140, 1.50f, 100, 170, 3000, 5500f, null, 694.4f, 8f),
            new WeaponDef("gof2_039", 39, "Mamba EMP", WeaponRole.Secondary, 100, 1.50f, 100, 90, 3000, 10400f, "EMP damage mapped to hull damage (Groundfire has no EMP mechanic)", 1041.7f, 10f),
            new WeaponDef("gof2_040", 40, "Dephase EMP", WeaponRole.Secondary, 120, 1.50f, 100, 250, 3000, 11800f, null, 1180.6f, 10f),
            new WeaponDef("gof2_041", 41, "EMP GL I", WeaponRole.Secondary, 2, 1.50f, 100, 65, 6000, 2900f, null, 486.1f, 6f, behaviour: SecondaryBehaviour.DumbFire, blastRadius: 11000f),
            new WeaponDef("gof2_042", 42, "EMP GL II", WeaponRole.Secondary, 2, 1.50f, 100, 180, 6500, 3600f, null, 555.6f, 6.5f, behaviour: SecondaryBehaviour.DumbFire, blastRadius: 15000f),
            new WeaponDef("gof2_043", 43, "EMP GL DX", WeaponRole.Secondary, 4, 1.50f, 100, 330, 5200, 3600f, null, 694.4f, 5.2f, behaviour: SecondaryBehaviour.DumbFire, blastRadius: 18500f),
            new WeaponDef("gof2_044", 44, "AMR Tormentor", WeaponRole.Secondary, 150, 1.50f, 100, 800, 6000, 2500f, null, 416.7f, 6f, behaviour: SecondaryBehaviour.DumbFire, blastRadius: 10000f),
            new WeaponDef("gof2_045", 45, "AMR Oppressor", WeaponRole.Secondary, 400, 1.50f, 100, 1200, 6500, 3100f, null, 486.1f, 6.5f, behaviour: SecondaryBehaviour.DumbFire, blastRadius: 15000f),
            new WeaponDef("gof2_046", 46, "AMR Extinctor", WeaponRole.Secondary, 700, 1.50f, 100, 4719, 7000, 4300f, null, 625f, 7f, behaviour: SecondaryBehaviour.DumbFire, blastRadius: 20000f),
            new WeaponDef("gof2_047", 47, "Hammerhead D1", WeaponRole.Turret, 6, 3.33f, 400, 20000, 300, 3800f, null, 1944.4f, 2f),
            new WeaponDef("gof2_048", 48, "Hammerhead D2A2", WeaponRole.Turret, 10, 3.57f, 1360, 68000, 280, 5500f, null, 2222.2f, 2.5f),
            new WeaponDef("gof2_049", 49, "L'ksaar", WeaponRole.Turret, 12, 4.00f, 2800, 140000, 250, 6600f, null, 2222.2f, 3f),
            new WeaponDef("gof2_060", 60, "AMR Saber", WeaponRole.Secondary, 350, 1.50f, 100, 190, 1000, 3300f, "GoF2 mine — no weapon range; Groundfire uses the Edo fallback (3300 m)", 0f, 40f, behaviour: SecondaryBehaviour.Mine, blastRadius: 500f),
            new WeaponDef("gof2_061", 61, "Neétha EMP", WeaponRole.Secondary, 500, 1.50f, 100, 340, 3000, 3300f, "GoF2 mine — no weapon range; Groundfire uses the Edo fallback (3300 m)", 0f, 50f, behaviour: SecondaryBehaviour.Mine, blastRadius: 1100f),
            new WeaponDef("gof2_062", 62, "Ksann'k", WeaponRole.Secondary, 700, 1.50f, 100, 1400, 4000, 3300f, "GoF2 mine — no weapon range; Groundfire uses the Edo fallback (3300 m)", 0f, 60f, behaviour: SecondaryBehaviour.Mine, blastRadius: 2500f),
            new WeaponDef("gof2_176", 176, "Nirai .50AS", WeaponRole.Primary, 13, 1.50f, 740, 37000, 700, 3000f, null, 1527.8f, 2f),
            new WeaponDef("gof2_177", 177, "Berger FlaK 9-9", WeaponRole.Primary, 19, 1.50f, 2260, 113100, 750, 3600f, null, 1736.1f, 2.1f),
            new WeaponDef("gof2_178", 178, "Icarus Heavy AS", WeaponRole.Primary, 30, 1.50f, 8160, 407928, 900, 5000f, null, 1944.4f, 2.6f),
            new WeaponDef("gof2_179", 179, "Liberator", WeaponRole.Secondary, 850, 1.50f, 1600, 80232, 10000, 13800f, "GoF2 guided missile: launch it and you fly it — camera follows, stick steers, DETONATE button blows it. Your ship flies defensive maneuvers meanwhile.", 694.4f, 20f, behaviour: SecondaryBehaviour.Guided, blastRadius: 12500f),
            new WeaponDef("gof2_180", 180, "Berger AGT 20mm", WeaponRole.Turret, 4, 8.00f, 3870, 193500, 100, 4400f, null, 2222.2f, 2f),
            new WeaponDef("gof2_181", 181, "Skuld AT XR", WeaponRole.Turret, 9, 5.26f, 6760, 338100, 190, 5500f, null, 2222.2f, 2.5f),
            new WeaponDef("gof2_182", 182, "HH-AT \"Archimedes\"", WeaponRole.Turret, 8, 6.67f, 10000, 500144, 150, 6600f, null, 2222.2f, 3f),
            new WeaponDef("gof2_183", 183, "Disruptor Laser", WeaponRole.Primary, 18, 3.33f, 3480, 173833, 300, 3800f, null, 1944.4f, 2f, isLaser: true),
            new WeaponDef("gof2_193", 193, "SunFire o50", WeaponRole.Primary, 5, 8.00f, 3050, 152500, 120, 2500f, null, 1180.6f, 2.2f),
            new WeaponDef("gof2_197", 197, "Ion Lambda Mk1", WeaponRole.Secondary, 5, 1.50f, 100, 4250, 6000, 2500f, null, 416.7f, 6f, behaviour: SecondaryBehaviour.DumbFire, blastRadius: 5000f),
            new WeaponDef("gof2_198", 198, "PE Proton", WeaponRole.Turret, 6, 2.00f, 100, 4100, 0, 4000f, "GoF2 gas-mining turret: with a Spectral Filter fitted, detonate an Ion Lambda in a plasma cloud, then this turret mines the ionized gas (range = GoF2 collection range)"),
            new WeaponDef("gof2_199", 199, "PE Ambipolar-5", WeaponRole.Turret, 10, 2.00f, 11880, 593750, 0, 5000f, "GoF2 gas-mining turret: with a Spectral Filter fitted, detonate an Ion Lambda in a plasma cloud, then this turret mines the ionized gas (range = GoF2 collection range)"),
            new WeaponDef("gof2_200", 200, "PE Fusion H2", WeaponRole.Turret, 14, 2.00f, 20000, 1131000, 0, 6000f, "GoF2 gas-mining turret: with a Spectral Filter fitted, detonate an Ion Lambda in a plasma cloud, then this turret mines the ionized gas (range = GoF2 collection range)"),
            new WeaponDef("gof2_211", 211, "Berger SG-100", WeaponRole.Secondary, 9, 2.33f, 100, 640, 430, 1500f, null, 1527.8f, 1f, behaviour: SecondaryBehaviour.DumbFire),
            new WeaponDef("gof2_212", 212, "Berger SG-400", WeaponRole.Secondary, 11, 3.33f, 100, 1200, 300, 1700f, null, 1736.1f, 1f, behaviour: SecondaryBehaviour.DumbFire),
            new WeaponDef("gof2_213", 213, "T'Suum", WeaponRole.Secondary, 14, 4.00f, 100, 5100, 250, 1900f, null, 1944.4f, 1f, behaviour: SecondaryBehaviour.Sentry),
            new WeaponDef("gof2_214", 214, "Shesha", WeaponRole.Secondary, 60, 1.50f, 100, 310, 3000, 4400f, "GoF2 cluster missile — splits into 3 (inferred from the Shesha → Garuda-IV → Patala chain 3/4/5; wiki verifies 4 and 5)", 555.6f, 8f, projectilesPerShot: 3),
            new WeaponDef("gof2_215", 215, "Garuda-IV", WeaponRole.Secondary, 75, 1.50f, 100, 670, 3000, 6300f, "GoF2 cluster missile — splits into 4 (wiki: only splits into 4 upon firing)", 625f, 10f, projectilesPerShot: 4),
            new WeaponDef("gof2_216", 216, "Patala", WeaponRole.Secondary, 90, 1.50f, 100, 1300, 3000, 6900f, "GoF2 cluster missile — splits into 5 (wiki: 90 x 5 = 450 total damage)", 694.4f, 10f, projectilesPerShot: 5),
            new WeaponDef("gof2_221", 221, "Ion Lambda Mk2", WeaponRole.Secondary, 5, 1.50f, 160, 8128, 6000, 2500f, null, 416.7f, 6f, behaviour: SecondaryBehaviour.DumbFire, blastRadius: 7500f),
            new WeaponDef("gof2_224", 224, "Matador TS", WeaponRole.Turret, 18, 5.00f, 9410, 470500, 200, 6600f, null, 2222.2f, 3f),
            new WeaponDef("gof2_226", 226, "Shock Blast", WeaponRole.Secondary, 140, 1.50f, 150, 7404, 7000, 3300f, "GoF2 Shock Blast range is 0 m — detonates in place as a shockwave centred on the ship (build #127); no lock, no projectile; the 3300 m in the Range field is the Edo fallback, never used as a firing range", behaviour: SecondaryBehaviour.ShockBlast, blastRadius: 40000f),
            new WeaponDef("gof2_228", 228, "M6 A4 \"Raccoon\"", WeaponRole.Primary, 120, 1.50f, 10500, 525000, 1300, 3900f, null, 1527.8f, 2.6f, isLaser: true, isBeam: true),
            new WeaponDef("gof2_229", 229, "Dark Matter Laser", WeaponRole.Primary, 60, 1.50f, 10000, 500000, 680, 3300f, null, 1666.7f, 2f, isLaser: true),
            new WeaponDef("gof2_230", 230, "Mass Driver MD 12", WeaponRole.Primary, 7, 8.00f, 8100, 405000, 100, 3100f, null, 2083.3f, 1.5f),
            new WeaponDef("gof2_231", 231, "Mimung Blaster", WeaponRole.Primary, 16, 4.35f, 7000, 350000, 230, 1300f, null, 1388.9f, 1f),
            new WeaponDef("gof2_232", 232, "Fireworks", WeaponRole.Secondary, 1, 1.50f, 20000, 1550000, 8000, 6600f, null, 833.3f, 8f, behaviour: SecondaryBehaviour.DumbFire, blastRadius: 10000f),
            // --- Galaxy on Fire 1 (18 weapons, items.txt order) ---
            new WeaponDef("gof1_000", 0, "Mercury", WeaponRole.Primary, 4, 1.79f, 100, 3700, 560, 2917f, "GoF1 Laser — 2 projectiles/shot in GoF1; the first weapon in GoF1 (fitted on the Icarus)", 1944.4f, 1.5f, isLaser: true, projectilesPerShot: 2),
            new WeaponDef("gof1_001", 1, "Onyx", WeaponRole.Primary, 8, 2.08f, 250, 12600, 480, 2708f, "GoF1 Laser — 2 projectiles/shot in GoF1", 1805.6f, 1.5f, isLaser: true, projectilesPerShot: 2),
            new WeaponDef("gof1_002", 2, "Omega", WeaponRole.Primary, 22, 2.00f, 510, 25600, 500, 2917f, "GoF1 Laser — 2 projectiles/shot in GoF1", 1944.4f, 1.5f, isLaser: true, projectilesPerShot: 2),
            new WeaponDef("gof1_003", 3, "Orca", WeaponRole.Secondary, 46, 1.50f, 340, 17000, 10000, 6944f, "GoF1 Missile — raw GoF1 reload 10000 ms; 1.5/s is nominal like all GoF2 secondaries, the missile cooldown governs", 694.4f, 10f, projectilesPerShot: 2),
            new WeaponDef("gof1_004", 4, "Styx", WeaponRole.Secondary, 80, 1.50f, 570, 28500, 10000, 7639f, "GoF1 Missile — raw GoF1 reload 10000 ms; 1.5/s is nominal like all GoF2 secondaries, the missile cooldown governs", 763.9f, 10f, projectilesPerShot: 2),
            new WeaponDef("gof1_005", 5, "Thor", WeaponRole.Secondary, 124, 1.50f, 1100, 54800, 10000, 8333f, "GoF1 Missile — raw GoF1 reload 10000 ms; 1.5/s is nominal like all GoF2 secondaries, the missile cooldown governs", 833.3f, 10f, projectilesPerShot: 2),
            new WeaponDef("gof1_009", 9, "Xenon", WeaponRole.Primary, 28, 1.50f, 550, 27500, 900, 5000f, "GoF1 Photon — 2 projectiles/shot in GoF1; slow-charging by design (GoF1 loading 900 ms); clamped to the Groundfire 1.5/s floor like the GoF2 slow guns", 1666.7f, 3f, projectilesPerShot: 2),
            new WeaponDef("gof1_010", 10, "Argon", WeaponRole.Primary, 48, 1.50f, 720, 36200, 1300, 5417f, "GoF1 Photon — slow-charging by design (GoF1 loading 1300 ms); clamped to the Groundfire 1.5/s floor like the GoF2 slow guns", 1805.6f, 3f),
            new WeaponDef("gof1_011", 11, "Iridium", WeaponRole.Primary, 64, 1.50f, 840, 42000, 1900, 5000f, "GoF1 Photon — slow-charging by design (GoF1 loading 1900 ms); clamped to the Groundfire 1.5/s floor like the GoF2 slow guns", 1666.7f, 3f),
            new WeaponDef("gof1_012", 12, "Helios", WeaponRole.Primary, 8, 5.00f, 430, 21300, 200, 2083f, "GoF1 Thermo", 2083.3f, 1f),
            new WeaponDef("gof1_013", 13, "Nemesis", WeaponRole.Primary, 15, 3.85f, 560, 28000, 260, 2083f, "GoF1 Thermo", 2083.3f, 1f),
            new WeaponDef("gof1_014", 14, "Hydra", WeaponRole.Primary, 20, 4.76f, 950, 47500, 210, 2083f, "GoF1 Thermo", 2083.3f, 1f),
            new WeaponDef("gof1_022", 22, "Vulcan", WeaponRole.Primary, 4, 3.33f, 230, 11700, 300, 5111f, "GoF1 Plasma — 2 projectiles/shot in GoF1", 2222.2f, 2.3f, projectilesPerShot: 2),
            new WeaponDef("gof1_023", 23, "Meteor", WeaponRole.Primary, 8, 3.70f, 340, 16900, 270, 5111f, "GoF1 Plasma", 2222.2f, 2.3f),
            new WeaponDef("gof1_024", 24, "Anubis", WeaponRole.Primary, 14, 5.00f, 540, 27000, 200, 5111f, "GoF1 Plasma", 2222.2f, 2.3f),
            new WeaponDef("gof1_025", 25, "Noum'ssk", WeaponRole.Primary, 22, 4.76f, 880, 44000, 210, 4167f, "GoF1 Vossk weapon (plasma-class; GoF1 type 1 Thermo)", 2083.3f, 2f),
            new WeaponDef("gof1_026", 26, "Ngook", WeaponRole.Primary, 28, 3.13f, 1150, 57600, 320, 4667f, "GoF1 Vossk weapon (laser-class)", 1944.4f, 2.4f, isLaser: true),
            new WeaponDef("gof1_027", 27, "Ghe'msk", WeaponRole.Secondary, 198, 1.50f, 1540, 76800, 10000, 8333f, "GoF1 Vossk missile — raw GoF1 reload 10000 ms; 1.5/s is nominal like all GoF2 secondaries, the missile cooldown governs", 833.3f, 10f, projectilesPerShot: 2),
            // --- Deep Odyssey (16 weapons, equipment.txt order) ---
            new WeaponDef("deep_000", 0, "Railgun MK I", WeaponRole.Primary, 3, 1.79f, 5686, 5625, 560, 630f, "Deep Railgun — Deep speed 12 (relative, not m/s); no projectile speed/lifetime in Deep data"),
            new WeaponDef("deep_001", 1, "Railgun MK II", WeaponRole.Primary, 6, 2.08f, 12782, 11375, 480, 660f, "Deep Railgun — Deep speed 13"),
            new WeaponDef("deep_002", 2, "Railgun MKIII", WeaponRole.Primary, 9, 1.61f, 18065, 16000, 620, 760f, "Deep Railgun — Deep speed 14"),
            new WeaponDef("deep_003", 3, "Coil Gun MK I", WeaponRole.Primary, 15, 0.40f, 18624, 18000, 2500, 830f, "Deep Coil Gun — the sniper: highest damage per shot, longest charge (2.5 s); rate is Deep's real 1000/2500, NOT clamped to the 1.5/s floor; Deep speed 35"),
            new WeaponDef("deep_004", 4, "Coil Gun MK II", WeaponRole.Primary, 22, 0.29f, 27561, 26000, 3400, 1130f, "Deep Coil Gun — 3.4 s charge, rate unclamped; Deep speed 26"),
            new WeaponDef("deep_005", 5, "Coil Gun MK III", WeaponRole.Primary, 35, 0.18f, 40654, 40000, 5600, 1530f, "Deep Coil Gun — 5.6 s charge, rate unclamped; Deep speed 30"),
            new WeaponDef("deep_006", 6, "Fusion Cannon MK I", WeaponRole.Primary, 10, 1.96f, 26790, 23000, 510, 660f, "Deep Fusion Cannon — Deep speed 8"),
            new WeaponDef("deep_007", 7, "Fusion Cannon MK II", WeaponRole.Primary, 14, 2.70f, 30207, 27000, 370, 800f, "Deep Fusion Cannon — Deep speed 9"),
            new WeaponDef("deep_008", 8, "Fusion Cannon MK III", WeaponRole.Primary, 18, 2.50f, 34992, 34000, 400, 730f, "Deep Fusion Cannon — Deep speed 10"),
            new WeaponDef("deep_009", 9, "Mass Driver MK I", WeaponRole.Primary, 16, 1.67f, 38978, 38000, 600, 500f, "Deep Mass Driver — Deep speed 13"),
            new WeaponDef("deep_010", 10, "Mass Driver MK II", WeaponRole.Primary, 20, 2.50f, 46587, 42000, 400, 660f, "Deep Mass Driver — Deep speed 14"),
            new WeaponDef("deep_011", 11, "Mass Driver MK III", WeaponRole.Primary, 25, 1.96f, 56946, 54000, 510, 830f, "Deep Mass Driver — Deep speed 15"),
            new WeaponDef("deep_012", 12, "Barracuda", WeaponRole.Secondary, 20, 1.50f, 16176, 14375, 4300, 1430f, "Deep torpedo — guided, fire-and-forget; raw Deep charge 4300 ms, 1.5/s is nominal like all GoF2 secondaries, the missile cooldown governs; Deep speed 5 (slow); missile speed/lifetime fall back to Edo values (Deep stores none)"),
            new WeaponDef("deep_013", 13, "Piranha", WeaponRole.Secondary, 30, 1.50f, 37786, 36875, 4000, 1330f, "Deep torpedo — improved warhead, considerable speed; raw Deep charge 4000 ms; Deep speed 9"),
            new WeaponDef("deep_014", 14, "Serpent", WeaponRole.Secondary, 50, 1.50f, 66838, 62500, 6800, 2260f, "Deep torpedo — high-explosive warhead, enormous velocity; raw Deep charge 6800 ms; Deep speed 12"),
            // Build #485 (Jesse): every GroundFire addition repriced on
            // GoF2's tier structure — Price = clamp(round(minPrice/50),
            // [100,20000]) of the nearest equivalent GoF2 item (weapons
            // by role+DPS, secondaries by damage/blast, equipment by
            // family+effect, harvesters by mining-laser tier). Full
            // table: build485_fixes/pricing_table.csv.
            // --- GroundFire scatter guns (build #452, Jesse:
            // "new scatter gun for GroundFire category that will
            // shoot 8 random enemies at once, make 4 tier levels,
            // 4th tier is maximum damage"). Primary role, fits
            // any primary slot in any set. Each pull hits up to
            // 8 random hostile enemies in range, each taking the
            // tier's Damage. Names/prices/rates/ranges Jewel's
            // calls; tier 4 damage 120 = the catalogue's maximum
            // primary damage (M6 A4 Raccoon). ---
            new WeaponDef("gf_scatter_001", 1, "Scatter Gun Tier 1", WeaponRole.Primary, 15, 1.00f, 10000, 500000, 1000, 2500f, "GroundFire scatter gun Tier 1 — one shot hits up to 8 random enemies at once, 15 damage each", 1500f, 1.7f, projectilesPerShot: 8),
            new WeaponDef("gf_scatter_002", 2, "Scatter Gun Tier 2", WeaponRole.Primary, 30, 1.00f, 10500, 525000, 1000, 2800f, "GroundFire scatter gun Tier 2 — one shot hits up to 8 random enemies at once, 30 damage each", 1600f, 1.8f, projectilesPerShot: 8),
            new WeaponDef("gf_scatter_003", 3, "Scatter Gun Tier 3", WeaponRole.Primary, 60, 0.90f, 10500, 525000, 1100, 3100f, "GroundFire scatter gun Tier 3 — one shot hits up to 8 random enemies at once, 60 damage each", 1700f, 1.9f, projectilesPerShot: 8),
            new WeaponDef("gf_scatter_004", 4, "Scatter Gun Tier 4", WeaponRole.Primary, 120, 0.80f, 10500, 525000, 1250, 3500f, "GroundFire scatter gun Tier 4 — MAXIMUM damage: one shot hits up to 8 random enemies at once, 120 damage each", 1800f, 2f, projectilesPerShot: 8),
            // --- GroundFire environment weapons (build #460,
            // Jesse: new space/sky/ground/underwater weapons,
            // GroundFire category, purpose slots strict).
            // 8 per environment: 4 primary / 2 secondary /
            // 2 turret. Names/prices/stats Jewel's calls. ---
            new WeaponDef("gf_weapon_space_001", 1, "Starfire Pulse Cannon", WeaponRole.Primary, 18, 3.00f, 8100, 405000, 1000, 3200f, "GroundFire space weapon — fits in the Space set only. Rapid pulse cannon: 18 damage, 3.00/s, 3200 m range.", 1500f, 2f, isLaser: true),
            new WeaponDef("gf_weapon_space_002", 2, "Void Lance Beam", WeaponRole.Primary, 55, 1.20f, 7000, 350000, 1000, 3600f, "GroundFire space weapon — fits in the Space set only. Continuous violet lance beam: 55 damage, 1.20/s, 3600 m range.", 1500f, 2f, isLaser: true, isBeam: true),
            new WeaponDef("gf_weapon_space_003", 3, "Photon Repeater", WeaponRole.Primary, 28, 2.20f, 10000, 500000, 1000, 3400f, "GroundFire space weapon — fits in the Space set only. Twin photon bolts: 28 damage, 2.20/s, 3400 m range.", 1500f, 2f, projectilesPerShot: 2),
            new WeaponDef("gf_weapon_space_004", 4, "Graviton Cannon", WeaponRole.Primary, 80, 0.70f, 8100, 405000, 1000, 3000f, "GroundFire space weapon — fits in the Space set only. Heavy graviton slug: 80 damage, 0.70/s, 3000 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_space_005", 5, "Comet Missile", WeaponRole.Secondary, 90, 1.50f, 100, 1300, 1000, 6000f, "GroundFire space weapon — fits in the Space set only. Fast homing comet missile: 90 damage, 1.50/s, 6000 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_space_006", 6, "Solar Flare Missile", WeaponRole.Secondary, 160, 1.50f, 100, 800, 1000, 6500f, "GroundFire space weapon — fits in the Space set only. Area solar flare warhead: 160 damage, 1.50/s, 6500 m range.", 1500f, 2f, blastRadius: 120f),
            new WeaponDef("gf_weapon_space_007", 7, "Orbital Sentry Turret", WeaponRole.Turret, 22, 2.50f, 10000, 500144, 1000, 3200f, "GroundFire space weapon — fits in the Space set only. Auto orbital sentry: 22 damage, 2.50/s, 3200 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_space_008", 8, "Starshield Turret", WeaponRole.Turret, 40, 1.50f, 10000, 500144, 1000, 3400f, "GroundFire space weapon — fits in the Space set only. Heavy starshield turret: 40 damage, 1.50/s, 3400 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_sky_001", 1, "Falcon Autocannon", WeaponRole.Primary, 14, 4.00f, 8100, 405000, 1000, 2200f, "GroundFire sky weapon — fits in the Sky set only. Fast aerial autocannon: 14 damage, 4.00/s, 2200 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_sky_002", 2, "Stormwing Cannon", WeaponRole.Primary, 30, 2.00f, 3480, 173833, 1000, 2400f, "GroundFire sky weapon — fits in the Sky set only. Storm cannon: 30 damage, 2.00/s, 2400 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_sky_003", 3, "Sky Lance", WeaponRole.Primary, 48, 1.20f, 1780, 89000, 1000, 2600f, "GroundFire sky weapon — fits in the Sky set only. Continuous sky lance beam: 48 damage, 1.20/s, 2600 m range.", 1500f, 2f, isLaser: true, isBeam: true),
            new WeaponDef("gf_weapon_sky_004", 4, "Tempest Flak Cannon", WeaponRole.Primary, 20, 2.50f, 10500, 525000, 1000, 2000f, "GroundFire sky weapon — fits in the Sky set only. Four-pellet flak burst: 20 damage, 2.50/s, 2000 m range.", 1500f, 2f, projectilesPerShot: 4),
            new WeaponDef("gf_weapon_sky_005", 5, "Hawk Missile", WeaponRole.Secondary, 70, 1.50f, 100, 30, 1000, 4500f, "GroundFire sky weapon — fits in the Sky set only. Homing hawk missile: 70 damage, 1.50/s, 4500 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_sky_006", 6, "Thunderhead Rocket", WeaponRole.Secondary, 130, 1.50f, 100, 800, 1000, 4800f, "GroundFire sky weapon — fits in the Sky set only. Area thunderhead rocket: 130 damage, 1.50/s, 4800 m range.", 1500f, 2f, blastRadius: 80f),
            new WeaponDef("gf_weapon_sky_007", 7, "Aerial Sentry Turret", WeaponRole.Turret, 18, 3.00f, 10000, 500144, 1000, 2300f, "GroundFire sky weapon — fits in the Sky set only. Auto aerial sentry: 18 damage, 3.00/s, 2300 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_sky_008", 8, "Cloudguard Turret", WeaponRole.Turret, 34, 1.80f, 10000, 500144, 1000, 2500f, "GroundFire sky weapon — fits in the Sky set only. Heavy cloudguard turret: 34 damage, 1.80/s, 2500 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_ground_001", 1, "Trailblazer Machine Gun", WeaponRole.Primary, 12, 5.00f, 3480, 173833, 1000, 1800f, "GroundFire ground weapon — fits in the Ground set only. Rapid trail machine gun: 12 damage, 5.00/s, 1800 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_ground_002", 2, "Dust Devil Cannon", WeaponRole.Primary, 34, 1.60f, 8100, 405000, 1000, 2000f, "GroundFire ground weapon — fits in the Ground set only. Dust cannon: 34 damage, 1.60/s, 2000 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_ground_003", 3, "Ridge Railgun", WeaponRole.Primary, 65, 0.90f, 1780, 89000, 1000, 2400f, "GroundFire ground weapon — fits in the Ground set only. Long ridge railgun: 65 damage, 0.90/s, 2400 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_ground_004", 4, "Bramble Scatter Cannon", WeaponRole.Primary, 22, 2.20f, 10500, 525000, 1000, 1600f, "GroundFire ground weapon — fits in the Ground set only. Six-pellet scatter burst: 22 damage, 2.20/s, 1600 m range.", 1500f, 2f, projectilesPerShot: 6),
            new WeaponDef("gf_weapon_ground_005", 5, "Dusthawk Missile", WeaponRole.Secondary, 65, 1.50f, 100, 30, 1000, 4000f, "GroundFire ground weapon — fits in the Ground set only. Homing dusthawk missile: 65 damage, 1.50/s, 4000 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_ground_006", 6, "Quake Mortar", WeaponRole.Secondary, 140, 1.50f, 100, 800, 1000, 4200f, "GroundFire ground weapon — fits in the Ground set only. Area quake mortar shell: 140 damage, 1.50/s, 4200 m range.", 1500f, 2f, blastRadius: 100f),
            new WeaponDef("gf_weapon_ground_007", 7, "Roadguard Turret", WeaponRole.Turret, 16, 3.50f, 10000, 500144, 1000, 1900f, "GroundFire ground weapon — fits in the Ground set only. Auto roadguard turret: 16 damage, 3.50/s, 1900 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_ground_008", 8, "Bastion Turret", WeaponRole.Turret, 38, 1.60f, 10000, 500144, 1000, 2100f, "GroundFire ground weapon — fits in the Ground set only. Heavy bastion turret: 38 damage, 1.60/s, 2100 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_underwater_001", 1, "Hydro Pulse Cannon", WeaponRole.Primary, 16, 3.00f, 1240, 62000, 1000, 1700f, "GroundFire underwater weapon — fits in the Underwater set only. Hydro pulse cannon: 16 damage, 3.00/s, 1700 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_underwater_002", 2, "Abyss Lance", WeaponRole.Primary, 50, 1.10f, 8100, 405000, 1000, 1900f, "GroundFire underwater weapon — fits in the Underwater set only. Continuous abyss lance beam: 50 damage, 1.10/s, 1900 m range.", 1500f, 2f, isLaser: true, isBeam: true),
            new WeaponDef("gf_weapon_underwater_003", 3, "Bubble Blaster", WeaponRole.Primary, 24, 2.40f, 1780, 89000, 1000, 1600f, "GroundFire underwater weapon — fits in the Underwater set only. Bubble energy spheres: 24 damage, 2.40/s, 1600 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_underwater_004", 4, "Pressure Cannon", WeaponRole.Primary, 72, 0.80f, 1780, 89000, 1000, 1500f, "GroundFire underwater weapon — fits in the Underwater set only. Crushing pressure slug: 72 damage, 0.80/s, 1500 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_underwater_005", 5, "Reef Torpedo", WeaponRole.Secondary, 85, 1.50f, 100, 1300, 1000, 3800f, "GroundFire underwater weapon — fits in the Underwater set only. Homing reef torpedo: 85 damage, 1.50/s, 3800 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_underwater_006", 6, "Leviathan Torpedo", WeaponRole.Secondary, 170, 1.50f, 100, 800, 1000, 4200f, "GroundFire underwater weapon — fits in the Underwater set only. Area leviathan torpedo: 170 damage, 1.50/s, 4200 m range.", 1500f, 2f, blastRadius: 90f),
            new WeaponDef("gf_weapon_underwater_007", 7, "Sonar Sentry Turret", WeaponRole.Turret, 20, 2.50f, 2800, 140000, 1000, 1700f, "GroundFire underwater weapon — fits in the Underwater set only. Auto sonar sentry: 20 damage, 2.50/s, 1700 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_underwater_008", 8, "Deepguard Turret", WeaponRole.Turret, 42, 1.40f, 10000, 500144, 1000, 1800f, "GroundFire underwater weapon — fits in the Underwater set only. Heavy deepguard turret: 42 damage, 1.40/s, 1800 m range.", 1500f, 2f),
            // --- Build #461 (Jesse): 8 NEW GroundFire turrets,
            // 2 per environment, unique icons / firing graphics
            // / meshes / sounds. Names/prices/stats Jewel's
            // calls. Ids continue gf_weapon_<env>_009/010 so
            // purpose/stock/origin rules apply unchanged. ---
            new WeaponDef("gf_weapon_space_009", 9, "Nebula Lance Turret", WeaponRole.Turret, 58, 0.90f, 10000, 500144, 1000, 3600f, "GroundFire space turret — fits in the Space set only. Continuous nebula lance beam: 58 damage, 0.90/s, 3600 m range.", 1500f, 2f, isBeam: true),
            new WeaponDef("gf_weapon_space_010", 10, "Pulsar Gatling Turret", WeaponRole.Turret, 14, 6.00f, 9410, 470500, 1000, 3000f, "GroundFire space turret — fits in the Space set only. Six-barrel pulsar gatling: 14 damage, 6.00/s, 3000 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_sky_009", 9, "Zephyr Flak Turret", WeaponRole.Turret, 24, 3.20f, 9410, 470500, 1000, 2400f, "GroundFire sky turret — fits in the Sky set only. Zephyr flak burst turret: 24 damage, 3.20/s, 2400 m range.", 1500f, 2f, projectilesPerShot: 4),
            new WeaponDef("gf_weapon_sky_010", 10, "Stormcell Tesla Turret", WeaponRole.Turret, 46, 1.10f, 2800, 140000, 1000, 2600f, "GroundFire sky turret — fits in the Sky set only. Stormcell electric-arc turret: 46 damage, 1.10/s, 2600 m range.", 1500f, 2f, isBeam: true),
            new WeaponDef("gf_weapon_ground_009", 9, "Canyon Howitzer Turret", WeaponRole.Turret, 72, 0.70f, 2800, 140000, 1000, 2200f, "GroundFire ground turret — fits in the Ground set only. Heavy canyon howitzer: 72 damage, 0.70/s, 2200 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_ground_010", 10, "Duststorm Rotary Turret", WeaponRole.Turret, 13, 6.50f, 9410, 470500, 1000, 1900f, "GroundFire ground turret — fits in the Ground set only. Duststorm rotary cannon: 13 damage, 6.50/s, 1900 m range.", 1500f, 2f),
            new WeaponDef("gf_weapon_underwater_009", 9, "Abyssal Harpoon Turret", WeaponRole.Turret, 54, 1.00f, 10000, 500144, 1000, 2000f, "GroundFire underwater turret — fits in the Underwater set only. Abyssal harpoon lance: 54 damage, 1.00/s, 2000 m range.", 1500f, 2f, isBeam: true),
            new WeaponDef("gf_weapon_underwater_010", 10, "Pressure Wave Turret", WeaponRole.Turret, 30, 2.60f, 9410, 470500, 1000, 1700f, "GroundFire underwater turret — fits in the Underwater set only. Pressure-wave bubble turret: 30 damage, 2.60/s, 1700 m range.", 1500f, 2f),
            new WeaponDef("deep_042", 42, "Eclipse", WeaponRole.Primary, 40, 1.08f, 50000, 0, 930, 500f, "Deep station gun — STORY-ONLY, NOT SOLD in Deep (price 0–0 in equipment.txt); bought on the black market from Fenko after killing bounty hunter Raoul. In Groundfire it is a quest reward, NOT a shop item (NotBuyable) — GarageUI must skip it in the shop list", notBuyable: true),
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
