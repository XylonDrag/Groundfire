using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Static data for one drivable vehicle (DESIGN.md §2 table).
    /// Plain data class — never a MonoBehaviour. Use VehicleData.Get(id)
    /// for a fresh copy of the base table, then WithUpgrades(save) to bake
    /// in the owned vehicle's upgrade levels (DESIGN.md §3).
    /// </summary>
    public class VehicleData
    {
        public VehicleId Id { get; private set; }
        public string DisplayName { get; private set; }
        public int Price { get; private set; }
        public float TopSpeed { get; private set; }
        public float Accel { get; private set; }
        public float TurnRate { get; private set; }
        public float MaxHealth { get; private set; }
        public int CargoCapacity { get; internal set; }
        public string WeaponName { get; private set; }
        public float WeaponDamage { get; private set; }
        public float WeaponFireRate { get; private set; }

        /// <summary>
        /// Legacy uniform cargo (2026-12-01). Build #416 (Jesse,
        /// 2026-12-19): cargo is VARIED per vehicle — the
        /// constructor takes it from VehicleSlots (original game
        /// values for GoF1/GoF2/Deep/GoF3 ships, judgment for the
        /// rest, literal tons). Cargo upgrades (+4/level) and
        /// compressor equipment (+%) still add on top. This const
        /// is kept only so old references compile.
        /// </summary>
        public const int BaseCargoCapacity = 2000;

        /// <summary>
        /// 2026-11-30 (cluster C, item 4): minimum hull for the
        /// PLAYER's vehicles. Every player vehicle — stock, DLC,
        /// modded/imported — has at least this much max hull. Applied
        /// in WithEquipment (the end of the player-only chain), never
        /// to the base table, so NPCs (which never call WithEquipment)
        /// keep their own HP.
        /// </summary>
        public const float MinPlayerHull = 5000f;

        /// <summary>
        /// 2026-11-30 (cluster C, item 10): shield-pool capacity of
        /// the fitted shield (capacity x10), and armour-pool capacity
        /// of the fitted armour. Set by WithEquipment from the fitted
        /// items; 0 when nothing of that kind is fitted. These are
        /// POOLS, not hull — VehicleHealth drains them before hull.
        /// NPCs never call WithEquipment, so their pools are 0.
        /// </summary>
        public float ShieldPoolMax { get; private set; }
        public float ArmourPoolMax { get; private set; }

        public VehicleData(VehicleId id, string displayName, int price,
            float topSpeed, float accel, float turnRate, float maxHealth,
            int cargoCapacity, string weaponName, float weaponDamage,
            float weaponFireRate)
        {
            Id = id;
            DisplayName = displayName;
            Price = price;
            TopSpeed = topSpeed;
            Accel = accel;
            TurnRate = turnRate;
            MaxHealth = maxHealth;
            // Build #416 (Jesse): varied cargo per vehicle
            // (VehicleSlots). The table cargoCapacity argument is
            // superseded for built-ins; mod vehicles overwrite
            // CargoCapacity after construction (ToVehicleData).
            CargoCapacity = VehicleSlots.For(id).Cargo;
            WeaponName = weaponName;
            WeaponDamage = weaponDamage;
            WeaponFireRate = weaponFireRate;
        }

        /// <summary>
        /// Base table from DESIGN.md §2. Returns a fresh copy every call so
        /// callers can mutate the result (e.g. via WithUpgrades) without
        /// corrupting the shared table.
        /// </summary>
        public static VehicleData Get(VehicleId id)
        {
            if (DieCastCatalog.IsDieCast(id)) return DieCastCatalog.DataFor(id);
            switch (id)
            {
                case VehicleId.Duster:
                    // 2026-11-28: the Duster is no longer the starter —
                    // it is a garage-shop vehicle now (starter buggy price).
                    return new VehicleData(VehicleId.Duster, "Dune Buggy \"Duster\"",
                        2500, 38f, 22f, 1.6f, 100f, 6, "Light MG", 8f, 8f);
                case VehicleId.Bulwark:
                    return new VehicleData(VehicleId.Bulwark, "Armored Truck \"Bulwark\"",
                        4500, 28f, 16f, 1.2f, 220f, 14, "Heavy MG", 14f, 6f);
                case VehicleId.Mammoth:
                    return new VehicleData(VehicleId.Mammoth, "Heavy Hauler \"Mammoth\"",
                        12000, 22f, 11f, 0.9f, 350f, 30, "Cannon", 40f, 1.2f);
                case VehicleId.DeLorean:
                    // 2026-11-28: 1985 DeLorean DMC-12 Time Machine (BTTF 1).
                    // Fast, low cargo — a time machine, not a hauler.
                    // 2026-11-29: no longer the starter — the 1989
                    // Batmobile is. The DeLorean is a garage-shop
                    // vehicle again at its original price, 15,000 cr.
                    return new VehicleData(VehicleId.DeLorean, "Time Machine \"DeLorean\"",
                        15000, 45f, 26f, 1.7f, 150f, 8, "Light MG", 10f, 8f);
                case VehicleId.Batmobile:
                    // 2026-11-29: 1989 Batmobile — the starter vehicle
                    // (owned from the start) — price 0, not for sale.
                    // Hero starter: faster and tougher than the DeLorean
                    // (48 m/s, 10000 HP) but less cargo (6).
                    // 2026-11-29: armor raised 180 -> 10000 per Jesse —
                    // the Batmobile is meant to be near-indestructible.
                    return new VehicleData(VehicleId.Batmobile, "1989 Batmobile",
                        5000000, 48f, 28f, 1.8f, 10000f, 6, "Light MG", 10f, 8f);
                case VehicleId.Nemesis:
                    // 2026-11-29 garagevehicles: converted GLB vehicle. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.Nemesis, "VTOL Nemesis",
                        20000, 40f, 24f, 1.5f, 300f, 10, "Cannon", 40f, 1.2f);
                case VehicleId.TerzoMillennio:
                    // 2026-11-29 garagevehicles: converted GLB vehicle. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.TerzoMillennio, "Lamborghini Terzo Millennio",
                        18000, 52f, 30f, 1.9f, 140f, 4, "Light MG", 10f, 8.0f);
                case VehicleId.MercHovercar:
                    // 2026-11-29 garagevehicles: converted GLB vehicle. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.MercHovercar, "Merc Hovercar",
                        9000, 42f, 25f, 1.7f, 160f, 8, "Light MG", 10f, 8.0f);
                case VehicleId.CyberpunkHovercar:
                    // 2026-11-29 garagevehicles: converted GLB vehicle. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.CyberpunkHovercar, "Cyberpunk Hovercar",
                        11000, 44f, 26f, 1.7f, 180f, 8, "Heavy MG", 14f, 6.0f);
                case VehicleId.FlyingCar:
                    // 2026-11-29 garagevehicles: converted GLB vehicle. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.FlyingCar, "Flying Car",
                        13000, 46f, 27f, 1.8f, 170f, 6, "Light MG", 10f, 8.0f);
                case VehicleId.SciFiCar:
                    // 2026-11-29 garagevehicles: converted GLB vehicle. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SciFiCar, "Sci-Fi Car",
                        14000, 48f, 28f, 1.8f, 170f, 6, "Light MG", 10f, 8.0f);
                case VehicleId.TronCitizenCar:
                    // 2026-11-29 garagevehicles: converted GLB vehicle. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.TronCitizenCar, "TRON Citizen Car",
                        16000, 50f, 29f, 1.9f, 130f, 4, "Light MG", 10f, 8.0f);
                case VehicleId.RetroCar:
                    // 2026-11-29 garagevehicles: converted GLB vehicle. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.RetroCar, "Flying Retro Car",
                        17000, 44f, 26f, 1.7f, 200f, 8, "Heavy MG", 14f, 6.0f);
                case VehicleId.FutureCar:
                    // 2026-11-29 garagevehicles: converted GLB vehicle. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.FutureCar, "Future Car",
                        16500, 50f, 29f, 1.9f, 160f, 6, "Light MG", 10f, 8.0f);
                case VehicleId.Whaler:
                    // 2026-11-29 garagevehicles: converted GLB vehicle. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.Whaler, "Whaler Future Car",
                        15000, 46f, 27f, 1.7f, 190f, 10, "Heavy MG", 14f, 6.0f);
                case VehicleId.CyberpunkCar:
                    // 2026-11-29 garagevehicles: converted GLB vehicle. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.CyberpunkCar, "Cyberpunk Car (Neon)",
                        19000, 48f, 28f, 1.8f, 180f, 6, "Heavy MG", 14f, 6.0f);
                case VehicleId.Corvette:
                    // 2026-11-29 garagevehicles: converted GLB vehicle. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.Corvette, "Corvette Concept",
                        21000, 52f, 30f, 1.9f, 180f, 6, "Heavy MG", 14f, 6.0f);
                case VehicleId.MuscleCar:
                    // 2026-11-29 garagevehicles: converted GLB vehicle. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.MuscleCar, "Futuristic Muscle Car",
                        18500, 50f, 29f, 1.8f, 220f, 8, "Heavy MG", 14f, 6.0f);
                case VehicleId.PoliceCar:
                    // 2026-11-29 garagevehicles: converted GLB vehicle. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.PoliceCar, "DeLorean Police Car",
                        15500, 46f, 27f, 1.8f, 250f, 6, "Heavy MG", 14f, 6.0f);
                case VehicleId.CyberpunkCar2:
                    // 2026-11-29 garagevehicles: converted GLB vehicle. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.CyberpunkCar2, "Cyberpunk Car (Black/Red)",
                        14500, 47f, 27f, 1.8f, 170f, 6, "Light MG", 10f, 8.0f);
                case VehicleId.MagicSchoolBus:
                    // 2026-11-29 garagevehicles: converted GLB vehicle. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.MagicSchoolBus, "Magic School Bus",
                        12000, 36f, 20f, 1.4f, 320f, 12, "Light MG", 10f, 8.0f);
                case VehicleId.MagicSchoolBusNormal:
                    // 2026-11-29 garagevehicles: converted GLB vehicle. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.MagicSchoolBusNormal, "Magic School Bus (Normal)",
                        12000, 36f, 20f, 1.4f, 320f, 12, "Light MG", 10f, 8.0f);
                case VehicleId.Gof2Betty:
                    // 2026-11-29 gof2ships: GoF2 ship 0 Betty (midorian). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Betty, "Betty",
                        16200, 44.6f, 27.2f, 1.68f, 950f, 4, "Light MG", 10f, 8f);
                case VehicleId.Gof2Teneta:
                    // 2026-11-29 gof2ships: GoF2 ship 1 Teneta (terran). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Teneta, "Teneta",
                        100320, 43.5f, 26.4f, 1.62f, 1920f, 7, "Light MG", 10f, 8f);
                case VehicleId.Gof2Hiro:
                    // 2026-11-29 gof2ships: GoF2 ship 2 Hiro (pirates). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Hiro, "Hiro",
                        32600, 47f, 29f, 1.8f, 1600f, 5, "Light MG", 10f, 8f);
                case VehicleId.Gof2Badger:
                    // 2026-11-29 gof2ships: GoF2 ship 3 Badger (midorian). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Badger, "Badger",
                        39100, 44f, 26.7f, 1.65f, 1350f, 6, "Light MG", 10f, 8f);
                case VehicleId.Gof2Dace:
                    // 2026-11-29 gof2ships: GoF2 ship 4 Dace (nivelian). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Dace, "Dace",
                        188480, 48f, 29.7f, 1.85f, 1700f, 4, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2Inflict:
                    // 2026-11-29 gof2ships: GoF2 ship 5 Inflict (terran). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Inflict, "Inflict",
                        30900, 45f, 27.5f, 1.7f, 1500f, 5, "Light MG", 10f, 8f);
                case VehicleId.Gof2Hector:
                    // 2026-11-29 gof2ships: GoF2 ship 6 Hector (midorian). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Hector, "Hector",
                        38400, 46.8f, 28.9f, 1.79f, 1050f, 4, "Light MG", 10f, 8f);
                case VehicleId.Gof2Anaan:
                    // 2026-11-29 gof2ships: GoF2 ship 7 Anaan (terran). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Anaan, "Anaan",
                        141520, 40.2f, 23.9f, 1.46f, 2200f, 24, "Light MG", 10f, 8f);
                case VehicleId.Gof2VoidX:
                    // 2026-11-29 gof2ships: GoF2 ship 8 VoidX (void). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2VoidX, "VoidX",
                        4057950, 47.4f, 29.3f, 1.82f, 4500f, 4, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2HSoc:
                    // 2026-11-29 gof2ships: GoF2 ship 9 H'Soc (vossk). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2HSoc, "H'Soc",
                        120000, 46.2f, 28.4f, 1.76f, 2100f, 5, "Light MG", 10f, 8f);
                case VehicleId.Gof2Phantom:
                    // 2026-11-29 gof2ships: GoF2 ship 10 Phantom (terran). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Phantom, "Phantom",
                        966667, 47f, 29f, 1.8f, 2000f, 5, "Light MG", 10f, 8f);
                case VehicleId.Gof2Hernstein:
                    // 2026-11-29 gof2ships: GoF2 ship 11 Hernstein (pirates). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Hernstein, "Hernstein",
                        262240, 41f, 24.5f, 1.5f, 2100f, 18, "Light MG", 10f, 8f);
                case VehicleId.Gof2Type43:
                    // 2026-11-29 gof2ships: GoF2 ship 12 Type 43 (nivelian). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Type43, "Type 43",
                        58000, 45.6f, 27.9f, 1.73f, 1750f, 4, "Light MG", 10f, 8f);
                case VehicleId.Gof2Kinzer:
                    // 2026-11-29 gof2ships: GoF2 ship 16 Kinzer (nivelian). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Kinzer, "Kinzer",
                        1418733, 44.6f, 27.2f, 1.68f, 1800f, 5, "Light MG", 10f, 8f);
                case VehicleId.Gof2Ward:
                    // 2026-11-29 gof2ships: GoF2 ship 17 Ward (terran). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Ward, "Ward",
                        1103200, 42.6f, 25.7f, 1.58f, 1450f, 7, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2Hatsuyuki:
                    // 2026-11-29 gof2ships: GoF2 ship 18 Hatsuyuki (nivelian). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Hatsuyuki, "Hatsuyuki",
                        137520, 46.6f, 28.7f, 1.78f, 1150f, 4, "Light MG", 10f, 8f);
                case VehicleId.Gof2NuyangII:
                    // 2026-11-29 gof2ships: GoF2 ship 19 Nuyang II (midorian). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2NuyangII, "Nuyang II",
                        626467, 42.2f, 25.4f, 1.56f, 2250f, 11, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2Cicero:
                    // 2026-11-29 gof2ships: GoF2 ship 20 Cicero (midorian). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Cicero, "Cicero",
                        42000, 47.4f, 29.3f, 1.82f, 1250f, 4, "Light MG", 10f, 8f);
                case VehicleId.Gof2Aegir:
                    // 2026-11-29 gof2ships: GoF2 ship 21 Aegir (nivelian). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Aegir, "Aegir",
                        1808600, 43f, 26f, 1.6f, 1900f, 7, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2Groza:
                    // 2026-11-29 gof2ships: GoF2 ship 22 Groza (terran). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Groza, "Groza",
                        201280, 44.4f, 27.1f, 1.67f, 1600f, 13, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2Azov:
                    // 2026-11-29 gof2ships: GoF2 ship 23 Azov (pirates). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Azov, "Azov",
                        49520, 45.2f, 27.7f, 1.71f, 1500f, 6, "Light MG", 10f, 8f);
                case VehicleId.Gof2Velasco:
                    // 2026-11-29 gof2ships: GoF2 ship 24 Velasco (pirates). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Velasco, "Velasco",
                        456200, 45f, 27.5f, 1.7f, 1700f, 10, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2Tyrion:
                    // 2026-11-29 gof2ships: GoF2 ship 25 Tyrion (pirates). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Tyrion, "Tyrion",
                        253120, 46.6f, 28.7f, 1.78f, 1550f, 5, "Light MG", 10f, 8f);
                case VehicleId.Gof2Hera:
                    // 2026-11-29 gof2ships: GoF2 ship 26 Hera (terran). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Hera, "Hera",
                        85600, 43.6f, 26.5f, 1.63f, 1520f, 6, "Light MG", 10f, 8f);
                case VehicleId.Gof2Taipan:
                    // 2026-11-29 gof2ships: GoF2 ship 27 Taipan (terran). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Taipan, "Taipan",
                        80080, 44f, 26.8f, 1.65f, 1760f, 5, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2Veteran:
                    // 2026-11-29 gof2ships: GoF2 ship 28 Veteran (terran). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Veteran, "Veteran",
                        1658933, 42.4f, 25.5f, 1.57f, 2000f, 11, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2Mantis:
                    // 2026-11-29 gof2ships: GoF2 ship 29 Mantis (pirates). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Mantis, "Mantis",
                        2363886, 44.4f, 27.1f, 1.67f, 2400f, 8, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2BergerCrossXT:
                    // 2026-11-29 gof2ships: GoF2 ship 30 Berger CrossXT (midorian). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2BergerCrossXT, "Berger CrossXT",
                        70560, 45.2f, 27.7f, 1.71f, 1650f, 5, "Light MG", 10f, 8f);
                case VehicleId.Gof2Salvhn:
                    // 2026-11-29 gof2ships: GoF2 ship 31 Salvéhn (nivelian). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Salvhn, "Salvéhn",
                        75600, 43.2f, 26.1f, 1.61f, 1560f, 11, "Light MG", 10f, 8f);
                case VehicleId.Gof2Wasp:
                    // 2026-11-29 gof2ships: GoF2 ship 32 Wasp (pirates). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Wasp, "Wasp",
                        19500, 47.8f, 29.6f, 1.84f, 1000f, 4, "Light MG", 10f, 8f);
                case VehicleId.Gof2Furious:
                    // 2026-11-29 gof2ships: GoF2 ship 33 Furious (terran). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Furious, "Furious",
                        60640, 44f, 26.7f, 1.65f, 1760f, 11, "Light MG", 10f, 8f);
                case VehicleId.Gof2Razor6:
                    // 2026-11-29 gof2ships: GoF2 ship 34 Razor 6 (terran). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Razor6, "Razor 6",
                        235920, 45.4f, 27.8f, 1.72f, 1350f, 6, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2NightOwl:
                    // 2026-11-29 gof2ships: GoF2 ship 35 Night Owl (nivelian). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2NightOwl, "Night Owl",
                        26500, 47f, 29f, 1.8f, 1250f, 4, "Light MG", 10f, 8f);
                case VehicleId.Gof2Cormorant:
                    // 2026-11-29 gof2ships: GoF2 ship 36 Cormorant (terran). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Cormorant, "Cormorant",
                        135120, 38.6f, 22.7f, 1.38f, 2000f, 35, "Light MG", 10f, 8f);
                case VehicleId.Gof2Cronus:
                    // 2026-11-29 gof2ships: GoF2 ship 37 Cronus. PRICE IS 0 IN GOF2
                    // (the Cronus is a quest/gift ship, not sold) — Jesse to set a price.
                    return new VehicleData(VehicleId.Gof2Cronus, "Cronus",
                        1500000, 44.6f, 27.2f, 1.68f, 1900f, 10, "Light MG", 10f, 8f);
                case VehicleId.Gof2Typhon:
                    // 2026-11-29 gof2ships: GoF2 ship 38 Typhon (deep_science). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Typhon, "Typhon",
                        1666667, 46.6f, 28.7f, 1.78f, 1750f, 4, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2SKanarr:
                    // 2026-11-29 gof2ships: GoF2 ship 39 S'Kanarr (vossk). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2SKanarr, "S'Kanarr",
                        7250000, 40.6f, 24.2f, 1.48f, 3150f, 15, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2Nemesis:
                    // 2026-11-29 gof2ships: GoF2 ship 40 Nemesis (GoF2) (Deep Science). Display name
                    // carries "(GoF2)" because the garage already has a VTOL Nemesis.
                    return new VehicleData(VehicleId.Gof2Nemesis, "Nemesis (GoF2)",
                        3400000, 42.6f, 25.7f, 1.58f, 2350f, 11, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2KSuukk:
                    // 2026-11-29 gof2ships: GoF2 ship 41 K'Suukk (vossk). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2KSuukk, "K'Suukk",
                        1300000, 45f, 27.5f, 1.7f, 2550f, 6, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2VolNoor:
                    // 2026-11-29 gof2ships: GoF2 ship 42 Vol Noor (retro). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2VolNoor, "Vol Noor",
                        84000, 43.8f, 26.6f, 1.64f, 1650f, 8, "Light MG", 10f, 8f);
                case VehicleId.Gof2Wraith:
                    // 2026-11-29 gof2ships: GoF2 ship 43 Wraith (retro). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Wraith, "Wraith",
                        1166667, 46.2f, 28.4f, 1.76f, 1800f, 7, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2Specter:
                    // 2026-11-29 gof2ships: GoF2 ship 44 Specter (black_guard). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Specter, "Specter",
                        12000000, 46f, 28.3f, 1.75f, 8000f, 7, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2Bloodstar:
                    // 2026-11-29 gof2ships: GoF2 ship 45 Bloodstar (pirates). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Bloodstar, "Bloodstar",
                        5400000, 42f, 25.3f, 1.55f, 4600f, 18, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2BlueFyre:
                    // 2026-11-29 gof2ships: GoF2 ship 46 Blue Fyre (nivelian). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2BlueFyre, "Blue Fyre",
                        2571429, 44.3f, 27f, 1.66f, 2700f, 13, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2GatorCustom:
                    // 2026-11-29 gof2ships: GoF2 ship 47 Gator Custom (pirates). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2GatorCustom, "Gator Custom",
                        2971429, 42.6f, 25.7f, 1.58f, 3350f, 32, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2Amboss:
                    // 2026-11-29 gof2ships: GoF2 ship 48 Amboss (unknown). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Amboss, "Amboss",
                        3400000, 43.8f, 26.6f, 1.64f, 3050f, 8, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2Scimitar:
                    // 2026-11-29 gof2ships: GoF2 ship 49 Scimitar (black_guard). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Scimitar, "Scimitar",
                        3314286, 43.4f, 26.3f, 1.62f, 4000f, 4, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2Rhino:
                    // 2026-11-29 gof2ships: GoF2 ship 51 Rhino (terran). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Rhino, "Rhino",
                        466667, 37.4f, 21.8f, 1.32f, 12000f, 48, "Light MG", 10f, 8f);
                case VehicleId.Gof2Gryphon:
                    // 2026-11-29 gof2ships: GoF2 ship 52 Gryphon (terran). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Gryphon, "Gryphon",
                        1400000, 45.4f, 27.8f, 1.72f, 2200f, 9, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2Nasrrk:
                    // 2026-11-29 gof2ships: GoF2 ship 54 Na'srrk (vossk). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Nasrrk, "Na'srrk",
                        3085714, 46.6f, 28.7f, 1.78f, 2800f, 7, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2GrozaMkII:
                    // 2026-11-29 gof2ships: GoF2 ship 55 Groza Mk II (terran). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2GrozaMkII, "Groza Mk II",
                        3565000, 44.8f, 27.3f, 1.69f, 4500f, 9, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2BergerCrossSpecial:
                    // 2026-11-29 gof2ships: GoF2 ship 56 Berger Cross Special (midorian). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2BergerCrossSpecial, "Berger Cross Special",
                        3705000, 45.4f, 27.8f, 1.72f, 4100f, 6, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2KinzerRS:
                    // 2026-11-29 gof2ships: GoF2 ship 57 Kinzer RS (nivelian). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2KinzerRS, "Kinzer RS",
                        4465000, 45f, 27.5f, 1.7f, 4200f, 7, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2PhantomXT:
                    // 2026-11-29 gof2ships: GoF2 ship 58 Phantom XT (terran). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2PhantomXT, "Phantom XT",
                        3715000, 47f, 29f, 1.8f, 4250f, 6, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2TenetaRED:
                    // 2026-11-29 gof2ships: GoF2 ship 59 Teneta R.E.D. (terran). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2TenetaRED, "Teneta R.E.D.",
                        3805000, 44.4f, 27.1f, 1.67f, 5450f, 7, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2Darkzov:
                    // 2026-11-29 gof2ships: GoF2 ship 60 Darkzov (pirates). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Darkzov, "Darkzov",
                        3618000, 45.4f, 27.8f, 1.72f, 4200f, 7, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2Ghost:
                    // 2026-11-29 gof2ships: GoF2 ship 61 Ghost (elite_nivelian). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2Ghost, "Ghost",
                        3333333, 45.8f, 28.1f, 1.74f, 5300f, 5, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2DarkAngel:
                    // 2026-11-29 gof2ships: GoF2 ship 62 Dark Angel (prototype). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2DarkAngel, "Dark Angel",
                        3650000, 45f, 27.5f, 1.7f, 3500f, 9, "Heavy MG", 14f, 6f);
                case VehicleId.Gof2NTirrk:
                    // 2026-11-29 gof2ships: GoF2 ship 63 N'Tirrk (vossk_prototype). Stats mapped from
                    // ships.bin (armor x10 HP, handling -> speed/accel/turn, cargo/10).
                    return new VehicleData(VehicleId.Gof2NTirrk, "N'Tirrk",
                        200000, 45.2f, 27.7f, 1.71f, 2800f, 8, "Light MG", 10f, 8f);
                case VehicleId.Icarus:
                    // 2026-11-29 gof1ships: GoF1 ship 0 Icarus. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.Icarus, "Icarus",
                        8000, 49f, 29f, 1.8f, 120f, 4, "Light MG", 10.0f, 8.0f);
                case VehicleId.Centaur:
                    // 2026-11-29 gof1ships: GoF1 ship 1 Centaur. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.Centaur, "Centaur",
                        14600, 48f, 28f, 1.8f, 230f, 4, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Hiro:
                    // 2026-11-29 gof1ships: GoF1 ship 2 Hiro. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.Hiro, "Hiro",
                        10500, 52f, 30f, 1.9f, 192f, 4, "Light MG", 10.0f, 8.0f);
                case VehicleId.Hawk:
                    // 2026-11-29 gof1ships: GoF1 ship 5 Hawk. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.Hawk, "Hawk",
                        10300, 50f, 29f, 1.8f, 180f, 4, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.HSoc:
                    // 2026-11-29 gof1ships: GoF1 ship 9 H'Soc. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.HSoc, "H'Soc",
                        15200, 51f, 30f, 1.9f, 252f, 4, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Phantom:
                    // 2026-11-29 gof1ships: GoF1 ship 10 Phantom. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.Phantom, "Phantom",
                        22700, 52f, 30f, 1.9f, 240f, 4, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Ward:
                    // 2026-11-29 gof1ships: GoF1 ship 17 Ward. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.Ward, "Ward",
                        23200, 47f, 27f, 1.7f, 174f, 4, "Cannon", 40.0f, 1.2f);
                case VehicleId.Groza:
                    // 2026-11-29 gof1ships: GoF1 ship 22 Groza. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.Groza, "Groza",
                        17100, 49f, 28f, 1.8f, 192f, 5, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Hera:
                    // 2026-11-29 gof1ships: GoF1 ship 26 Hera (display: Vossk Carrier).
                    // Price is PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.Hera, "Vossk Carrier",
                        14000, 48f, 28f, 1.8f, 182f, 4, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Razor6:
                    // 2026-11-29 gof1ships: GoF1 ship 34 Razor 6. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.Razor6, "Razor 6",
                        17700, 50f, 29f, 1.8f, 162f, 4, "Cannon", 40.0f, 1.2f);
                case VehicleId.Fury:
                    // 2026-11-29 gof1ships: GoF1 ship 42 Fury. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.Fury, "Fury",
                        13900, 48f, 28f, 1.8f, 198f, 4, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Wraith:
                    // 2026-11-29 gof1ships: GoF1 ship 43 Wraith. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.Wraith, "Wraith",
                        23400, 51f, 30f, 1.9f, 216f, 4, "Cannon", 40.0f, 1.2f);
                case VehicleId.Draaken:
                    // 2026-11-29 gof1ships: GoF1 ship 45 Draaken. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.Draaken, "Draaken",
                        28900, 46f, 27f, 1.7f, 552f, 7, "Cannon", 40.0f, 1.2f);
                case VehicleId.Rhino:
                    // 2026-11-29 gof1ships: GoF1 ship 51 Rhino. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.Rhino, "Rhino",
                        20100, 40f, 24f, 1.5f, 900f, 12, "Light MG", 10.0f, 8.0f);
                case VehicleId.Gryphon:
                    // 2026-11-29 gof1ships: GoF1 ship 52 Gryphon. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.Gryphon, "Gryphon",
                        24100, 50f, 29f, 1.8f, 264f, 4, "Cannon", 40.0f, 1.2f);
                case VehicleId.Nasrrk:
                    // 2026-11-29 gof1ships: GoF1 ship 54 Na'srrk. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.Nasrrk, "Na'srrk",
                        26900, 52f, 30f, 1.9f, 336f, 4, "Cannon", 40.0f, 1.2f);
                case VehicleId.Skanarr:
                    // 2026-11-29 gof1ships: GoF1 ship 39 S'Kanarr. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.Skanarr, "S'Kanarr",
                        30000, 44f, 26f, 1.6f, 378f, 6, "Cannon", 40.0f, 1.2f);
                case VehicleId.Zephyr:
                    // 2026-11-30 missing-vehicles: GoF1 ship (ships.txt row 4)
                    // Zephyr, Terran gunship. Price is the REAL GoF1 price
                    // 220,000 Cr (ships.txt) — NOT the log-scale proposal the
                    // other 17 GoF1 ships carry. Handling 110 is PROPOSED
                    // (gb.lang: "moderate maneuverability"; no GoF2 handling
                    // exists for a GoF1-only ship). Model: the GoF1 IPA's
                    // vlad_01.aem — Vlad piloted a Zephyr (wiki); see
                    // gof1ships_work/convert_zephyr.py.
                    return new VehicleData(VehicleId.Zephyr, "Zephyr",
                        220000, 48f, 28f, 1.8f, 324f, 4, "Cannon", 40.0f, 1.2f);
                case VehicleId.VolNoor:
                    // 2026-11-30 missing-vehicles: GoF1 ship (ships.txt row 9)
                    // Vol Noor, Grey scout. Price is the REAL GoF1 price
                    // 190,000 Cr (ships.txt). Handling 130 is PROPOSED
                    // (gb.lang: "high maneuverability"; no GoF2 handling
                    // exists for a GoF1-only ship). Model: the GoF2 Vol Noor
                    // (ship_042_retro.aem) — the Vol Noor design; shared with
                    // Gof1Fury, which uses the same GoF2 model.
                    return new VehicleData(VehicleId.VolNoor, "Vol Noor",
                        190000, 50f, 29f, 1.8f, 456f, 4, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.MoonRover:
                    // 2026-11-30 moon-rovers: pressurised 6-wheel lunar
                    // rover (3DAssets "Moon Base Colony and Lunar Rovers"
                    // pack, CC0). Price + ALL stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — a slow,
                    // sturdy ground vehicle: lunar-traverse speed, high
                    // hull, small cargo. Light MG like the buses
                    // (ground-vehicle standard: 10 dmg @ 8.0/s).
                    return new VehicleData(VehicleId.MoonRover, "Moon Rover",
                        26000, 26f, 18f, 1.5f, 300f, 6, "Light MG", 10f, 8.0f);
                case VehicleId.MoonHauler:
                    // 2026-11-30 moon-rovers: six-wheel flatbed cargo
                    // hauler (same CC0 pack). Price + ALL stats are
                    // PROPOSED (agent-proposed, not Jesse's decision) —
                    // the workhorse: slightly slower than the rover,
                    // bigger flatbed cargo, same Light MG.
                    return new VehicleData(VehicleId.MoonHauler, "Moon Hauler",
                        22000, 24f, 16f, 1.4f, 280f, 10, "Light MG", 10f, 8.0f);
                case VehicleId.VoidCarrierV2:
                    // 2026-11-29 driveships2: Void Carrier V2 (Drive folder 2).
                    // Price + stats are PROPOSED (agent-proposed, not Jesse's
                    // decision) — a capital ship: slowest, toughest, most cargo.
                    return new VehicleData(VehicleId.VoidCarrierV2, "Void Carrier V2",
                        25000, 38f, 22f, 1.4f, 400f, 12, "Heavy Cannon", 40f, 1.2f);
                case VehicleId.SCVulture:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCVulture, "I-5 Vulture",
                        12000, 54f, 34f, 2.0f, 120f, 4, "Light MG", 10f, 8.0f);
                case VehicleId.SCEagle:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCEagle, "I-9 Eagle",
                        18000, 58f, 38f, 2.2f, 150f, 4, "Cannon", 12f, 6.0f);
                case VehicleId.SCCobra:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCCobra, "Cobra",
                        15000, 50f, 31f, 1.8f, 160f, 6, "Cannon", 12f, 6.0f);
                case VehicleId.SCManta:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCManta, "Manta",
                        16000, 51f, 32f, 1.9f, 170f, 6, "Light MG", 10f, 8.0f);
                case VehicleId.SCBlackSwan:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCBlackSwan, "Black Swan",
                        18000, 52f, 33f, 1.9f, 180f, 6, "Heavy MG", 14f, 6.0f);
                case VehicleId.SCViper:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCViper, "Viper",
                        17000, 53f, 34f, 2.0f, 190f, 6, "Cannon", 12f, 6.0f);
                case VehicleId.SCPretorian:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCPretorian, "MK-6 Pretorian",
                        30000, 47f, 29f, 1.7f, 260f, 8, "Heavy MG", 14f, 6.0f);
                case VehicleId.SCCaesar:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCCaesar, "MK-4 Caesar",
                        26000, 45f, 27f, 1.6f, 230f, 8, "Cannon", 12f, 6.0f);
                case VehicleId.SCTriad:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCTriad, "MK-8 Triad",
                        36000, 49f, 31f, 1.8f, 300f, 8, "Cannon", 12f, 6.0f);
                case VehicleId.SCQuad:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCQuad, "MK-10 Quad",
                        34000, 48f, 30f, 1.8f, 290f, 8, "Heavy MG", 14f, 6.0f);
                case VehicleId.SCApocalypse:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCApocalypse, "B-3 Apocalypse",
                        38000, 42f, 26f, 1.5f, 360f, 10, "Cannon", 24f, 3.0f);
                case VehicleId.SCGodzilla:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCGodzilla, "G-2 Godzilla",
                        30000, 42f, 25f, 1.5f, 300f, 8, "Heavy MG", 14f, 6.0f);
                case VehicleId.SCRodan:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCRodan, "G-3 Rodan",
                        32000, 43f, 26f, 1.6f, 320f, 8, "Cannon", 12f, 6.0f);
                case VehicleId.SCGidorah:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCGidorah, "G-4 Gidorah",
                        34000, 44f, 27f, 1.6f, 340f, 8, "Heavy MG", 14f, 6.0f);
                case VehicleId.SCRhino:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCRhino, "T6 Rhino",
                        24000, 37f, 21f, 1.3f, 400f, 24, "Light MG", 10f, 8.0f);
                case VehicleId.SCBronto:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCBronto, "T14 Bronto",
                        32000, 35f, 19f, 1.2f, 450f, 30, "Light MG", 10f, 8.0f);
                case VehicleId.SCMule:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCMule, "T12 Mule",
                        30000, 36f, 20f, 1.2f, 430f, 28, "Light MG", 10f, 8.0f);
                case VehicleId.SCHawk:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCHawk, "I-7 Hawk",
                        14000, 56f, 36f, 2.1f, 130f, 4, "Light MG", 10f, 8.0f);
                case VehicleId.SCHornet:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCHornet, "I-3 Hornet",
                        16000, 55f, 35f, 2.0f, 140f, 4, "Light MG", 10f, 8.0f);
                case VehicleId.SCMamba:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCMamba, "Mamba",
                        20000, 52f, 33f, 1.9f, 180f, 6, "Heavy MG", 14f, 6.0f);
                case VehicleId.SCBrutus:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCBrutus, "MK-2 Brutus",
                        28000, 46f, 28f, 1.7f, 250f, 8, "Heavy MG", 14f, 6.0f);
                case VehicleId.SCDoomRider:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCDoomRider, "B-1 Doom Rider",
                        28000, 40f, 24f, 1.4f, 320f, 10, "Cannon", 22f, 3.0f);
                case VehicleId.SCExecutor:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCExecutor, "B-2 Executor",
                        32000, 41f, 25f, 1.5f, 340f, 10, "Cannon", 23f, 3.0f);
                case VehicleId.SCGorilla:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCGorilla, "T4 Gorilla",
                        22000, 36f, 20f, 1.2f, 380f, 22, "Light MG", 10f, 8.0f);
                case VehicleId.SCHippo:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCHippo, "T8 Hippo",
                        26000, 38f, 22f, 1.3f, 420f, 26, "Light MG", 10f, 8.0f);
                case VehicleId.SCRex:
                    // 2026-11-29 spacecommander: Space Commander War and Trade. Price is
                    // PROPOSED (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCRex, "T16 Rex",
                        34000, 34f, 18f, 1.1f, 470f, 32, "Light MG", 10f, 8.0f);
                case VehicleId.Gof3Inouac600:
                    // 2026-11-29 driveships (GoF3): Nunam (scout, inouac_600,
                    // race 3. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Inouac600, "Nunam",
                        1000, 52.0f, 32.0f, 1.6f, 100.0f, 5, "Light MG", 10.0f, 8.0f);
                case VehicleId.Gof3Inouac601:
                    // 2026-11-29 driveships (GoF3): Kinac (fighter, inouac_601,
                    // race 3. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Inouac601, "Kinac",
                        1000, 48.0f, 28.0f, 1.1f, 100.0f, 8, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Nivelian201:
                    // 2026-11-29 driveships (GoF3): Atauno Rheep (fighter, nivelian_201,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian201, "Atauno Rheep",
                        11300, 48.0f, 28.0f, 1.1f, 355.0f, 8, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Nivelian201Blackred:
                    // 2026-11-29 driveships (GoF3): Atauno Rheep Black Red (blackred) (fighter, nivelian_201_blackred,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian201Blackred, "Atauno Rheep Black Red (blackred)",
                        2300, 48.0f, 28.0f, 1.1f, 187.0f, 8, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Nivelian201Gold:
                    // 2026-11-29 driveships (GoF3): Atauno Rheep Gold (fighter, nivelian_201_gold,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian201Gold, "Atauno Rheep Gold",
                        9600, 48.0f, 28.0f, 1.1f, 314.0f, 8, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Nivelian201Grgath:
                    // 2026-11-29 driveships (GoF3): Atauno Rheep Gr'Gath (grgath) (fighter, nivelian_201_grgath,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian201Grgath, "Atauno Rheep Gr'Gath (grgath)",
                        2300, 48.0f, 28.0f, 1.1f, 187.0f, 8, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Nivelian205:
                    // 2026-11-29 driveships (GoF3): Shotér Paah (fighter, nivelian_205,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian205, "Shotér Paah",
                        6950, 48.0f, 28.0f, 1.1f, 304.0f, 8, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Nivelian205Gold:
                    // 2026-11-29 driveships (GoF3): Shotér Paah Gold (fighter, nivelian_205_gold,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian205Gold, "Shotér Paah Gold",
                        19050, 48.0f, 28.0f, 1.1f, 386.0f, 8, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Nivelian206:
                    // 2026-11-29 driveships (GoF3): Moornta (scout, nivelian_206,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian206, "Moornta",
                        1900, 52.0f, 32.0f, 1.6f, 169.0f, 4, "Light MG", 10.0f, 8.0f);
                case VehicleId.Gof3Nivelian206Gold:
                    // 2026-11-29 driveships (GoF3): Moornta Gold (scout, nivelian_206_gold,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian206Gold, "Moornta Gold",
                        9600, 52.0f, 32.0f, 1.6f, 314.0f, 4, "Light MG", 10.0f, 8.0f);
                case VehicleId.Gof3Nivelian206Moornta2:
                    // 2026-11-29 driveships (GoF3): Moornta II (moornta2) (scout, nivelian_206_moornta2,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian206Moornta2, "Moornta II (moornta2)",
                        2300, 52.0f, 32.0f, 1.6f, 188.0f, 4, "Light MG", 10.0f, 8.0f);
                case VehicleId.Gof3Nivelian207:
                    // 2026-11-29 driveships (GoF3): Nestaar (gunship, nivelian_207,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian207, "Nestaar",
                        63350, 44.0f, 24.0f, 0.9f, 535.0f, 12, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Nivelian207Gold:
                    // 2026-11-29 driveships (GoF3): Nestaar Gold (gunship, nivelian_207_gold,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian207Gold, "Nestaar Gold",
                        53200, 44.0f, 24.0f, 0.9f, 493.0f, 12, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Nivelian208:
                    // 2026-11-29 driveships (GoF3): Sutoé-Shii (scout, nivelian_208,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian208, "Sutoé-Shii",
                        2300, 52.0f, 32.0f, 1.6f, 188.0f, 4, "Light MG", 10.0f, 8.0f);
                case VehicleId.Gof3Nivelian208Gold:
                    // 2026-11-29 driveships (GoF3): Sutoé-Shii Gold (scout, nivelian_208_gold,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian208Gold, "Sutoé-Shii Gold",
                        2150, 52.0f, 32.0f, 1.6f, 158.0f, 4, "Light MG", 10.0f, 8.0f);
                case VehicleId.Gof3Nivelian208Mkktbkkt:
                    // 2026-11-29 driveships (GoF3): Sutoé-Shii Mkkt Bkkt (mkktbkkt) (scout, nivelian_208_mkktbkkt,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian208Mkktbkkt, "Sutoé-Shii Mkkt Bkkt (mkktbkkt)",
                        2300, 52.0f, 32.0f, 1.6f, 188.0f, 4, "Light MG", 10.0f, 8.0f);
                case VehicleId.Gof3Nivelian208Sutoeshii:
                    // 2026-11-29 driveships (GoF3): Sutoé-Shii Event (sutoeshii) (scout, nivelian_208_sutoeshii,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian208Sutoeshii, "Sutoé-Shii Event (sutoeshii)",
                        1700, 52.0f, 32.0f, 1.6f, 158.0f, 4, "Light MG", 10.0f, 8.0f);
                case VehicleId.Gof3Nivelian209:
                    // 2026-11-29 driveships (GoF3): Soná-The (gunship, nivelian_209,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian209, "Soná-The",
                        2400, 44.0f, 24.0f, 0.9f, 192.0f, 12, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Nivelian209Gold:
                    // 2026-11-29 driveships (GoF3): Soná-The Gold (gunship, nivelian_209_gold,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian209Gold, "Soná-The Gold",
                        3000, 44.0f, 24.0f, 0.9f, 192.0f, 12, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Nivelian210:
                    // 2026-11-29 driveships (GoF3): Aegir (fighter, nivelian_210,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian210, "Aegir",
                        2300, 48.0f, 28.0f, 1.1f, 187.0f, 10, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Nivelian210Gold:
                    // 2026-11-29 driveships (GoF3): Aegir Gold (fighter, nivelian_210_gold,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian210Gold, "Aegir Gold",
                        11050, 48.0f, 28.0f, 1.1f, 329.0f, 10, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Nivelian220:
                    // 2026-11-29 driveships (GoF3): Khador Boss (gunship, nivelian_220,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian220, "Khador Boss",
                        12100, 44.0f, 24.0f, 0.8f, 362.0f, 19, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Nivelian221:
                    // 2026-11-29 driveships (GoF3): Krotac (gunship, nivelian_221,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian221, "Krotac",
                        3650, 44.0f, 24.0f, 0.8f, 237.0f, 21, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Nivelian222:
                    // 2026-11-29 driveships (GoF3): Khador (gunship, nivelian_222,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian222, "Khador",
                        2400, 44.0f, 24.0f, 0.9f, 192.0f, 14, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Nivelian222Gold:
                    // 2026-11-29 driveships (GoF3): Khador Gold (gunship, nivelian_222_gold,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian222Gold, "Khador Gold",
                        3000, 44.0f, 24.0f, 0.9f, 192.0f, 14, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Nivelian222KhadorE2017s03:
                    // 2026-11-29 driveships (GoF3): Khador Season 3 (khador_e2017s03) (gunship, nivelian_222_khador_e2017s03,
                    // race 2. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Nivelian222KhadorE2017s03, "Khador Season 3 (khador_e2017s03)",
                        1700, 44.0f, 24.0f, 0.9f, 158.0f, 14, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Retro000:
                    // 2026-11-29 driveships (GoF3): Groza Gr'Gath Retro (fighter, retro_000,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Retro000, "Groza Gr'Gath Retro",
                        15050, 48.0f, 28.0f, 1.1f, 384.0f, 6, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Retro002:
                    // 2026-11-29 driveships (GoF3): Veteran (gunship, retro_002,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Retro002, "Veteran",
                        2400, 44.0f, 24.0f, 0.9f, 192.0f, 16, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Terran000:
                    // 2026-11-29 driveships (GoF3): Groza (fighter, terran_000,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran000, "Groza",
                        2250, 48.0f, 28.0f, 1.1f, 186.0f, 8, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Terran000Gold:
                    // 2026-11-29 driveships (GoF3): Groza Gold (fighter, terran_000_gold,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran000Gold, "Groza Gold",
                        2800, 48.0f, 28.0f, 1.1f, 186.0f, 8, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Terran000Grgath:
                    // 2026-11-29 driveships (GoF3): Groza Gr'Gath (grgath) (fighter, terran_000_grgath,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran000Grgath, "Groza Gr'Gath (grgath)",
                        15050, 48.0f, 28.0f, 1.1f, 384.0f, 8, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Terran000Red:
                    // 2026-11-29 driveships (GoF3): Groza R.E.D. (red) (fighter, terran_000_red,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran000Red, "Groza R.E.D. (red)",
                        2250, 48.0f, 28.0f, 1.1f, 186.0f, 8, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Terran001:
                    // 2026-11-29 driveships (GoF3): Argus (fighter, terran_001,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran001, "Argus",
                        9250, 48.0f, 28.0f, 1.1f, 333.0f, 8, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Terran001Gold:
                    // 2026-11-29 driveships (GoF3): Argus Gold (fighter, terran_001_gold,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran001Gold, "Argus Gold",
                        15550, 48.0f, 28.0f, 1.1f, 365.0f, 8, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Terran001Grgath:
                    // 2026-11-29 driveships (GoF3): Argus Gr'Gath (grgath) (fighter, terran_001_grgath,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran001Grgath, "Argus Gr'Gath (grgath)",
                        7550, 48.0f, 28.0f, 1.1f, 312.0f, 8, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Terran003:
                    // 2026-11-29 driveships (GoF3): Atlas (gunship, terran_003,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran003, "Atlas",
                        2400, 44.0f, 24.0f, 0.9f, 192.0f, 16, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Terran003Atlas2:
                    // 2026-11-29 driveships (GoF3): Atlas II (atlas2) (gunship, terran_003_atlas2,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran003Atlas2, "Atlas II (atlas2)",
                        2400, 44.0f, 24.0f, 0.9f, 192.0f, 16, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Terran003Gold:
                    // 2026-11-29 driveships (GoF3): Atlas Gold (gunship, terran_003_gold,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran003Gold, "Atlas Gold",
                        21750, 44.0f, 24.0f, 0.9f, 400.0f, 16, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Terran004:
                    // 2026-11-29 driveships (GoF3): Acheron (fighter, terran_004,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran004, "Acheron",
                        17000, 48.0f, 28.0f, 1.1f, 397.0f, 8, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Terran004Acheron2:
                    // 2026-11-29 driveships (GoF3): Acheron II (acheron2) (fighter, terran_004_acheron2,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran004Acheron2, "Acheron II (acheron2)",
                        2250, 48.0f, 28.0f, 1.1f, 186.0f, 8, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Terran004Gold:
                    // 2026-11-29 driveships (GoF3): Acheron Gold (fighter, terran_004_gold,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran004Gold, "Acheron Gold",
                        34700, 48.0f, 28.0f, 1.1f, 449.0f, 8, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Terran005:
                    // 2026-11-29 driveships (GoF3): Nereus (scout, terran_005,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran005, "Nereus",
                        2250, 52.0f, 32.0f, 1.6f, 186.0f, 5, "Light MG", 10.0f, 8.0f);
                case VehicleId.Gof3Terran005Gold:
                    // 2026-11-29 driveships (GoF3): Nereus Gold (scout, terran_005_gold,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran005Gold, "Nereus Gold",
                        38500, 52.0f, 32.0f, 1.6f, 459.0f, 5, "Light MG", 10.0f, 8.0f);
                case VehicleId.Gof3Terran006:
                    // 2026-11-29 driveships (GoF3): Styx (scout, terran_006,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran006, "Styx",
                        18800, 52.0f, 32.0f, 1.6f, 408.0f, 4, "Light MG", 10.0f, 8.0f);
                case VehicleId.Gof3Terran006Gold:
                    // 2026-11-29 driveships (GoF3): Styx Gold (scout, terran_006_gold,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran006Gold, "Styx Gold",
                        44300, 52.0f, 32.0f, 1.6f, 474.0f, 4, "Light MG", 10.0f, 8.0f);
                case VehicleId.Gof3Terran008:
                    // 2026-11-29 driveships (GoF3): Gorgon (fighter, terran_008,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran008, "Gorgon",
                        25450, 48.0f, 28.0f, 1.1f, 439.0f, 6, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Terran008Goldgorgon:
                    // 2026-11-29 driveships (GoF3): Golden Gorgon (goldgorgon) (fighter, terran_008_goldgorgon,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran008Goldgorgon, "Golden Gorgon (goldgorgon)",
                        33850, 48.0f, 28.0f, 1.1f, 469.0f, 6, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Terran009:
                    // 2026-11-29 driveships (GoF3): Albatross (gunship, terran_009,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran009, "Albatross",
                        2400, 44.0f, 24.0f, 0.9f, 192.0f, 18, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Terran009Gold:
                    // 2026-11-29 driveships (GoF3): Albatross Gold (gunship, terran_009_gold,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran009Gold, "Albatross Gold",
                        3000, 44.0f, 24.0f, 0.9f, 192.0f, 18, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Terran020:
                    // 2026-11-29 driveships (GoF3): Cronus (gunship, terran_020,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran020, "Cronus",
                        5650, 44.0f, 24.0f, 0.9f, 282.0f, 22, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Terran020Dragon:
                    // 2026-11-29 driveships (GoF3): Cronus Dragon (gunship, terran_020_dragon,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran020Dragon, "Cronus Dragon",
                        5650, 44.0f, 24.0f, 0.9f, 282.0f, 22, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Terran021:
                    // 2026-11-29 driveships (GoF3): Snotch (gunship, terran_021,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran021, "Snotch",
                        6750, 44.0f, 24.0f, 0.8f, 300.0f, 24, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Terran022:
                    // 2026-11-29 driveships (GoF3): Ti-Nung (gunship, terran_022,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran022, "Ti-Nung",
                        54850, 44.0f, 24.0f, 0.9f, 520.0f, 15, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Terran022Gold:
                    // 2026-11-29 driveships (GoF3): Ti-Nung Gold (gunship, terran_022_gold,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran022Gold, "Ti-Nung Gold",
                        29550, 44.0f, 24.0f, 0.9f, 432.0f, 15, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Terran031:
                    // 2026-11-29 driveships (GoF3): Bloodstar (gunship, terran_031,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran031, "Bloodstar",
                        2400, 44.0f, 24.0f, 0.9f, 192.0f, 17, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Terran031Gold:
                    // 2026-11-29 driveships (GoF3): Bloodstar Gold (gunship, terran_031_gold,
                    // race 0. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Terran031Gold, "Bloodstar Gold",
                        13200, 44.0f, 24.0f, 0.9f, 347.0f, 17, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Vossk100:
                    // 2026-11-29 driveships (GoF3): H'Soc (scout, vossk_100,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk100, "H'Soc",
                        2200, 52.0f, 32.0f, 1.6f, 184.0f, 8, "Light MG", 10.0f, 8.0f);
                case VehicleId.Gof3Vossk100Gold:
                    // 2026-11-29 driveships (GoF3): H'Soc Gold (scout, vossk_100_gold,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk100Gold, "H'Soc Gold",
                        26900, 52.0f, 32.0f, 1.6f, 422.0f, 8, "Light MG", 10.0f, 8.0f);
                case VehicleId.Gof3Vossk101:
                    // 2026-11-29 driveships (GoF3): Gl'Ka Mesh (fighter, vossk_101,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk101, "Gl'Ka Mesh",
                        4500, 48.0f, 28.0f, 1.1f, 259.0f, 9, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Vossk101Gold:
                    // 2026-11-29 driveships (GoF3): Gl'Ka Mesh Gold (fighter, vossk_101_gold,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk101Gold, "Gl'Ka Mesh Gold",
                        12250, 48.0f, 28.0f, 1.1f, 340.0f, 9, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Vossk102:
                    // 2026-11-29 driveships (GoF3): Na'Takath (scout, vossk_102,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk102, "Na'Takath",
                        11450, 52.0f, 32.0f, 1.6f, 356.0f, 5, "Light MG", 10.0f, 8.0f);
                case VehicleId.Gof3Vossk102Greyshadow:
                    // 2026-11-29 driveships (GoF3): Na'Takath Grey Shadow (greyshadow) (scout, vossk_102_greyshadow,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk102Greyshadow, "Na'Takath Grey Shadow (greyshadow)",
                        21500, 52.0f, 32.0f, 1.6f, 422.0f, 5, "Light MG", 10.0f, 8.0f);
                case VehicleId.Gof3Vossk103:
                    // 2026-11-29 driveships (GoF3): Shaan'Ra-Grth (scout, vossk_103,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk103, "Shaan'Ra-Grth",
                        12700, 52.0f, 32.0f, 1.6f, 367.0f, 4, "Light MG", 10.0f, 8.0f);
                case VehicleId.Gof3Vossk103Gold:
                    // 2026-11-29 driveships (GoF3): Shaan'Ra-Grth Gold (scout, vossk_103_gold,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk103Gold, "Shaan'Ra-Grth Gold",
                        35900, 52.0f, 32.0f, 1.6f, 452.0f, 4, "Light MG", 10.0f, 8.0f);
                case VehicleId.Gof3Vossk103Greyshadow:
                    // 2026-11-29 driveships (GoF3): Shaan'Ra Grey Shadow (greyshadow) (scout, vossk_103_greyshadow,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk103Greyshadow, "Shaan'Ra Grey Shadow (greyshadow)",
                        25800, 52.0f, 32.0f, 1.6f, 441.0f, 4, "Light MG", 10.0f, 8.0f);
                case VehicleId.Gof3Vossk107:
                    // 2026-11-29 driveships (GoF3): Shamash (gunship, vossk_107,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk107, "Shamash",
                        10250, 44.0f, 24.0f, 0.9f, 344.0f, 16, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Vossk107Gold:
                    // 2026-11-29 driveships (GoF3): Shamash Gold (gunship, vossk_107_gold,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk107Gold, "Shamash Gold",
                        29200, 44.0f, 24.0f, 0.9f, 430.0f, 16, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Vossk108:
                    // 2026-11-29 driveships (GoF3): Mar'Dk (fighter, vossk_108,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk108, "Mar'Dk",
                        2250, 48.0f, 28.0f, 1.1f, 185.0f, 8, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Vossk108Gold:
                    // 2026-11-29 driveships (GoF3): Mar'Dk Gold (fighter, vossk_108_gold,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk108Gold, "Mar'Dk Gold",
                        34800, 48.0f, 28.0f, 1.1f, 449.0f, 8, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Vossk108Mardk2:
                    // 2026-11-29 driveships (GoF3): Mar'Dk II (mardk2) (fighter, vossk_108_mardk2,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk108Mardk2, "Mar'Dk II (mardk2)",
                        2250, 48.0f, 28.0f, 1.1f, 185.0f, 8, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Vossk109:
                    // 2026-11-29 driveships (GoF3): K'Ssshar Ka (gunship, vossk_109,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk109, "K'Ssshar Ka",
                        27950, 44.0f, 24.0f, 0.9f, 449.0f, 16, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Vossk109Gold:
                    // 2026-11-29 driveships (GoF3): K'Ssshar Ka Gold (gunship, vossk_109_gold,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk109Gold, "K'Ssshar Ka Gold",
                        41000, 44.0f, 24.0f, 0.9f, 466.0f, 16, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Vossk110:
                    // 2026-11-29 driveships (GoF3): Chu'Koth (fighter, vossk_110,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk110, "Chu'Koth",
                        2250, 48.0f, 28.0f, 1.1f, 185.0f, 8, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Vossk110Gold:
                    // 2026-11-29 driveships (GoF3): Chu'Koth Gold (fighter, vossk_110_gold,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk110Gold, "Chu'Koth Gold",
                        2800, 48.0f, 28.0f, 1.1f, 185.0f, 8, "Heavy MG", 14.0f, 6.0f);
                case VehicleId.Gof3Vossk120:
                    // 2026-11-29 driveships (GoF3): Sh'Gaal (gunship, vossk_120,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk120, "Sh'Gaal",
                        4300, 44.0f, 24.0f, 0.8f, 253.0f, 21, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Vossk121:
                    // 2026-11-29 driveships (GoF3): Bl'Arek (gunship, vossk_121,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk121, "Bl'Arek",
                        4050, 44.0f, 24.0f, 0.8f, 247.0f, 26, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Vossk122:
                    // 2026-11-29 driveships (GoF3): Shamash II (gunship, vossk_122,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk122, "Shamash II",
                        29600, 44.0f, 24.0f, 0.9f, 455.0f, 18, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Vossk122Gold:
                    // 2026-11-29 driveships (GoF3): Shamash II Gold (gunship, vossk_122_gold,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk122Gold, "Shamash II Gold",
                        35000, 44.0f, 24.0f, 0.9f, 449.0f, 18, "Cannon", 40.0f, 1.2f);
                case VehicleId.Gof3Vossk122Shamash2:
                    // 2026-11-29 driveships (GoF3): Shamash II Black Red (shamash2) (gunship, vossk_122_shamash2,
                    // race 1. Price + stats are PROPOSED
                    // (agent-proposed, not Jesse's decision) — mapped
                    // from the pack (price/100, handling/100 turn,
                    // armor HP, cargo/10, class speed/accel/weapon).
                    return new VehicleData(VehicleId.Gof3Vossk122Shamash2, "Shamash II Black Red (shamash2)",
                        29600, 44.0f, 24.0f, 0.9f, 455.0f, 18, "Cannon", 40.0f, 1.2f);
                case VehicleId.SubIno:
                    // 2026-11-29 submarine: Ino (Deep u0) — ORIGINAL
                    // stats from ships.txt: Armour 75, Cargo 25 t,
                    // Slots 6, Handling 110; price 45000 cr REAL.
                    return new VehicleData(VehicleId.SubIno, "Ino",
                        45000, 40f, 23f, 1.1f, 750f, 3, "Torpedo", 12f, 1.2f);
                case VehicleId.SubOkeanos:
                    // 2026-11-29 submarine: Okeanos (Deep u1) — ORIGINAL
                    // stats from ships.txt: Armour 115, Cargo 45 t,
                    // Slots 6, Handling 161; price 75000 cr REAL.
                    return new VehicleData(VehicleId.SubOkeanos, "Okeanos",
                        75000, 44f, 26f, 1.6f, 1150f, 5, "Torpedo", 12f, 1.2f);
                case VehicleId.SubTriops:
                    // 2026-11-29 submarine: Triops (Deep u2) — ORIGINAL
                    // stats from ships.txt: Armour 100, Cargo 40 t,
                    // Slots 7, Handling 140; price 100000 cr REAL.
                    return new VehicleData(VehicleId.SubTriops, "Triops",
                        100000, 43f, 25f, 1.4f, 1000f, 4, "Torpedo", 12f, 1.2f);
                case VehicleId.SubDagon:
                    // 2026-11-29 submarine: Dagon (Deep u3) — ORIGINAL
                    // stats from ships.txt: Armour 100, Cargo 46 t,
                    // Slots 7, Handling 157; price 105000 cr REAL.
                    return new VehicleData(VehicleId.SubDagon, "Dagon",
                        105000, 44f, 26f, 1.6f, 1000f, 5, "Torpedo", 12f, 1.2f);
                case VehicleId.SubDerketo:
                    // 2026-11-29 submarine: Derketo (Deep u4) — ORIGINAL
                    // stats from ships.txt: Armour 175, Cargo 70 t,
                    // Slots 8, Handling 91; price 130000 cr REAL.
                    return new VehicleData(VehicleId.SubDerketo, "Derketo",
                        130000, 38f, 22f, 0.9f, 1750f, 7, "Torpedo", 12f, 1.2f);
                case VehicleId.SubNymphe:
                    // 2026-11-29 submarine: Nymphe (Deep u5) — ORIGINAL
                    // stats from ships.txt: Armour 90, Cargo 40 t,
                    // Slots 8, Handling 182; price 150000 cr REAL.
                    return new VehicleData(VehicleId.SubNymphe, "Nymphe",
                        150000, 46f, 27f, 1.8f, 900f, 4, "Torpedo", 12f, 1.2f);
                case VehicleId.SubTitan:
                    // 2026-11-29 submarine: Titan (Deep u6) — ORIGINAL
                    // stats from ships.txt: Armour 220, Cargo 180 t,
                    // Slots 8, Handling 67; price 170000 cr REAL.
                    return new VehicleData(VehicleId.SubTitan, "Titan",
                        170000, 36f, 21f, 0.7f, 2200f, 18, "Torpedo", 12f, 1.2f);
                case VehicleId.SubHyperion:
                    // 2026-11-29 submarine: Hyperion (Deep u7) — ORIGINAL
                    // stats from ships.txt: Armour 135, Cargo 50 t,
                    // Slots 9, Handling 123; price 215000 cr REAL.
                    return new VehicleData(VehicleId.SubHyperion, "Hyperion",
                        215000, 41f, 24f, 1.2f, 1350f, 5, "Torpedo", 12f, 1.2f);
                case VehicleId.SubPontos:
                    // 2026-11-29 submarine: Pontos (Deep u8) — ORIGINAL
                    // stats from ships.txt: Armour 150, Cargo 66 t,
                    // Slots 10, Handling 110; price 300000 cr REAL.
                    return new VehicleData(VehicleId.SubPontos, "Pontos",
                        300000, 40f, 23f, 1.1f, 1500f, 7, "Torpedo", 12f, 1.2f);
                case VehicleId.SubLir:
                    // 2026-11-29 submarine: Lir (Deep u9) — ORIGINAL
                    // stats from ships.txt: Armour 165, Cargo 60 t,
                    // Slots 10, Handling 136; price 350000 cr REAL.
                    return new VehicleData(VehicleId.SubLir, "Lir",
                        350000, 42f, 24f, 1.4f, 1650f, 6, "Torpedo", 12f, 1.2f);
                case VehicleId.SubAquarius:
                    // 2026-11-29 submarine: Aquarius (Deep u10) — ORIGINAL
                    // stats from ships.txt: Armour 200, Cargo 100 t,
                    // Slots 10, Handling 150; price 5000000 cr REAL.
                    return new VehicleData(VehicleId.SubAquarius, "Aquarius",
                        5000000, 44f, 26f, 1.5f, 2000f, 10, "Torpedo", 12f, 1.2f);
                case VehicleId.SeaQuest:
                    // 2026-12-01 submarine: SeaQuest (seaQuest DSV) —
                    // stats templated on the Aquarius flagship (the
                    // closest Deep sub: 44 / 26 / 1.5 / 2000 / 10 /
                    // Torpedo 12 / 1.2). Price 7,500,000 cr is the
                    // agent's premium hero-ship choice above the
                    // 5,000,000 flagship, not source data.
                    return new VehicleData(VehicleId.SeaQuest, "SeaQuest",
                        7500000, 44f, 26f, 1.5f, 2000f, 10, "Torpedo", 12f, 1.2f);
                // 2026-12-08: 20 new submarines (10 realistic + 10
                // sci-fi, enums 334..353). Prices / stats are
                // PROPOSED (agent-proposed, not Jesse's decision) —
                // templated on the Deep subs (SubIno 45000 cr,
                // SubOkeanos 75000 cr; Torpedo 12 dmg / 1.2 rate;
                // cargo param ignored — every ship's hold is 2000).
                // Priced 45,000–150,000 cr: the big boats
                // (BallisticSub, Nautilus, Cyclops) at the top, the
                // small DSVs (LowPoly, Yellow Submersible) at the
                // bottom. All player-drivable, Torpedo-armed.
                case VehicleId.SubBenFranklin:
                    // Ben Franklin research submersible (NASA).
                    return new VehicleData(VehicleId.SubBenFranklin, "Ben Franklin",
                        60000, 42f, 24f, 1.3f, 900f, 4, "Torpedo", 12f, 1.2f);
                case VehicleId.SubLowPoly:
                    // Low-poly DSV (Rudy Phelippeau, CC0).
                    return new VehicleData(VehicleId.SubLowPoly, "Low Poly Submarine",
                        45000, 40f, 23f, 1.1f, 750f, 3, "Torpedo", 12f, 1.2f);
                case VehicleId.SubBallistic:
                    // Ballistic missile submarine (Sketlux, CC0).
                    return new VehicleData(VehicleId.SubBallistic, "Ballistic Missile Submarine",
                        150000, 36f, 21f, 0.7f, 2200f, 18, "Torpedo", 12f, 1.2f);
                case VehicleId.SubType214:
                    // Type 214 SonWonil attack submarine.
                    return new VehicleData(VehicleId.SubType214, "Type 214 SonWonil",
                        120000, 44f, 26f, 1.5f, 1300f, 5, "Torpedo", 12f, 1.2f);
                case VehicleId.SubKSSIII:
                    // KSS-III Dosan Ahn Chang-ho (VLS attack submarine).
                    return new VehicleData(VehicleId.SubKSSIII, "KSS-III Dosan Ahn Chang-ho",
                        140000, 43f, 25f, 1.4f, 1600f, 6, "Torpedo", 12f, 1.2f);
                case VehicleId.SubType209:
                    // Type 209 Jangbogo attack submarine.
                    return new VehicleData(VehicleId.SubType209, "Type 209 Jangbogo",
                        110000, 44f, 26f, 1.5f, 1200f, 5, "Torpedo", 12f, 1.2f);
                case VehicleId.SubPoly1:
                    // Poly Pizza submarine #1 (U-boat style).
                    return new VehicleData(VehicleId.SubPoly1, "Poly Submarine 1",
                        50000, 41f, 23f, 1.2f, 800f, 3, "Torpedo", 12f, 1.2f);
                case VehicleId.SubPoly2:
                    // Poly Pizza submarine #2.
                    return new VehicleData(VehicleId.SubPoly2, "Poly Submarine 2",
                        50000, 41f, 23f, 1.2f, 800f, 3, "Torpedo", 12f, 1.2f);
                case VehicleId.SubPoly3:
                    // Poly Pizza submarine #3.
                    return new VehicleData(VehicleId.SubPoly3, "Poly Submarine 3",
                        50000, 41f, 23f, 1.2f, 800f, 3, "Torpedo", 12f, 1.2f);
                case VehicleId.SubYellowSubmersible:
                    // Yellow Submersible mini research submersible.
                    return new VehicleData(VehicleId.SubYellowSubmersible, "Yellow Submersible",
                        45000, 40f, 23f, 1.1f, 750f, 3, "Torpedo", 12f, 1.2f);
                case VehicleId.SubAtlanticExplorer:
                    // Atlantic Explorer fictional research submarine.
                    return new VehicleData(VehicleId.SubAtlanticExplorer, "Atlantic Explorer",
                        100000, 43f, 25f, 1.4f, 1100f, 4, "Torpedo", 12f, 1.2f);
                case VehicleId.SubTitanSub:
                    // NASA NIAC Titan Sub (methane-sea explorer).
                    return new VehicleData(VehicleId.SubTitanSub, "Titan Sub",
                        90000, 42f, 24f, 1.3f, 1000f, 4, "Torpedo", 12f, 1.2f);
                case VehicleId.SubSciFi:
                    // Sci Fi Submarine (Avishka Induwara).
                    return new VehicleData(VehicleId.SubSciFi, "Sci-Fi Submarine",
                        85000, 44f, 26f, 1.6f, 950f, 4, "Torpedo", 12f, 1.2f);
                case VehicleId.SubConcept:
                    // Concept Submarine (vova12zx).
                    return new VehicleData(VehicleId.SubConcept, "Concept Submarine",
                        95000, 45f, 26f, 1.6f, 1050f, 4, "Torpedo", 12f, 1.2f);
                case VehicleId.SubSword:
                    // Sword submarine (Branislav Kubečka).
                    return new VehicleData(VehicleId.SubSword, "Sword Submarine",
                        110000, 46f, 27f, 1.8f, 1150f, 5, "Torpedo", 12f, 1.2f);
                case VehicleId.SubSpiritWalk:
                    // Spirit Walk steampunk space submarine (nosycat).
                    return new VehicleData(VehicleId.SubSpiritWalk, "Spirit Walk",
                        75000, 40f, 23f, 1.1f, 850f, 3, "Torpedo", 12f, 1.2f);
                case VehicleId.SubUlysses:
                    // Ulysses (Atlantis: The Lost Empire).
                    return new VehicleData(VehicleId.SubUlysses, "Ulysses",
                        130000, 42f, 24f, 1.2f, 1500f, 6, "Torpedo", 12f, 1.2f);
                case VehicleId.SubUlyssesMiller:
                    // Ulysses "miller" variant (Atlantis).
                    return new VehicleData(VehicleId.SubUlyssesMiller, "Ulysses (Miller)",
                        130000, 42f, 24f, 1.2f, 1500f, 6, "Torpedo", 12f, 1.2f);
                case VehicleId.SubNautilus:
                    // Nautilus — Jules Verne.
                    return new VehicleData(VehicleId.SubNautilus, "Nautilus",
                        150000, 41f, 24f, 1.1f, 2000f, 10, "Torpedo", 12f, 1.2f);
                case VehicleId.SubCyclops:
                    // Cyclops — Subnautica RC submarine hull.
                    return new VehicleData(VehicleId.SubCyclops, "Cyclops",
                        150000, 38f, 22f, 0.9f, 2100f, 12, "Torpedo", 12f, 1.2f);
                // 2026-12-01 spacecommander variants: 23 colour variants
                // (enums 222..244). Each copies its base hull's stats and
                // price EXACTLY, changing only the id and the suffixed
                // display name — same hull, same class, different paint.
                case VehicleId.SCVultureEmber:
                    return new VehicleData(VehicleId.SCVultureEmber, "I-5 Vulture (Ember)",
                        12000, 54f, 34f, 2.0f, 120f, 4, "Light MG", 10f, 8.0f);
                case VehicleId.SCVultureJade:
                    return new VehicleData(VehicleId.SCVultureJade, "I-5 Vulture (Jade)",
                        12000, 54f, 34f, 2.0f, 120f, 4, "Light MG", 10f, 8.0f);
                case VehicleId.SCVultureShadow:
                    return new VehicleData(VehicleId.SCVultureShadow, "I-5 Vulture (Shadow)",
                        12000, 54f, 34f, 2.0f, 120f, 4, "Light MG", 10f, 8.0f);
                case VehicleId.SCVultureGhost:
                    return new VehicleData(VehicleId.SCVultureGhost, "I-5 Vulture (Ghost)",
                        12000, 54f, 34f, 2.0f, 120f, 4, "Light MG", 10f, 8.0f);
                case VehicleId.SCTriadGold:
                    return new VehicleData(VehicleId.SCTriadGold, "MK-8 Triad (Gold)",
                        36000, 49f, 31f, 1.8f, 300f, 8, "Cannon", 12f, 6.0f);
                case VehicleId.SCQuadAzure:
                    return new VehicleData(VehicleId.SCQuadAzure, "MK-10 Quad (Azure)",
                        34000, 48f, 30f, 1.8f, 290f, 8, "Heavy MG", 14f, 6.0f);
                case VehicleId.SCQuadCrimson:
                    return new VehicleData(VehicleId.SCQuadCrimson, "MK-10 Quad (Crimson)",
                        34000, 48f, 30f, 1.8f, 290f, 8, "Heavy MG", 14f, 6.0f);
                case VehicleId.SCQuadGold:
                    return new VehicleData(VehicleId.SCQuadGold, "MK-10 Quad (Gold)",
                        34000, 48f, 30f, 1.8f, 290f, 8, "Heavy MG", 14f, 6.0f);
                case VehicleId.SCQuadJade:
                    return new VehicleData(VehicleId.SCQuadJade, "MK-10 Quad (Jade)",
                        34000, 48f, 30f, 1.8f, 290f, 8, "Heavy MG", 14f, 6.0f);
                case VehicleId.SCDoomRiderEmber:
                    return new VehicleData(VehicleId.SCDoomRiderEmber, "B-1 Doom Rider (Ember)",
                        28000, 40f, 24f, 1.4f, 320f, 10, "Cannon", 22f, 3.0f);
                case VehicleId.SCDoomRiderCrimson:
                    return new VehicleData(VehicleId.SCDoomRiderCrimson, "B-1 Doom Rider (Crimson)",
                        28000, 40f, 24f, 1.4f, 320f, 10, "Cannon", 22f, 3.0f);
                case VehicleId.SCExecutorSlate:
                    return new VehicleData(VehicleId.SCExecutorSlate, "B-2 Executor (Slate)",
                        32000, 41f, 25f, 1.5f, 340f, 10, "Cannon", 23f, 3.0f);
                case VehicleId.SCExecutorEmber:
                    return new VehicleData(VehicleId.SCExecutorEmber, "B-2 Executor (Ember)",
                        32000, 41f, 25f, 1.5f, 340f, 10, "Cannon", 23f, 3.0f);
                case VehicleId.SCGodzillaSolar:
                    return new VehicleData(VehicleId.SCGodzillaSolar, "G-2 Godzilla (Solar)",
                        30000, 42f, 25f, 1.5f, 300f, 8, "Heavy MG", 14f, 6.0f);
                case VehicleId.SCGodzillaVerdant:
                    return new VehicleData(VehicleId.SCGodzillaVerdant, "G-2 Godzilla (Verdant)",
                        30000, 42f, 25f, 1.5f, 300f, 8, "Heavy MG", 14f, 6.0f);
                case VehicleId.SCRodanSolar:
                    return new VehicleData(VehicleId.SCRodanSolar, "G-3 Rodan (Solar)",
                        32000, 43f, 26f, 1.6f, 320f, 8, "Cannon", 12f, 6.0f);
                case VehicleId.SCRodanCopper:
                    return new VehicleData(VehicleId.SCRodanCopper, "G-3 Rodan (Copper)",
                        32000, 43f, 26f, 1.6f, 320f, 8, "Cannon", 12f, 6.0f);
                case VehicleId.SCGorillaCrimson:
                    return new VehicleData(VehicleId.SCGorillaCrimson, "T4 Gorilla (Crimson)",
                        22000, 36f, 20f, 1.2f, 380f, 22, "Light MG", 10f, 8.0f);
                case VehicleId.SCGorillaJade:
                    return new VehicleData(VehicleId.SCGorillaJade, "T4 Gorilla (Jade)",
                        22000, 36f, 20f, 1.2f, 380f, 22, "Light MG", 10f, 8.0f);
                case VehicleId.SCRhinoCrimson:
                    return new VehicleData(VehicleId.SCRhinoCrimson, "T6 Rhino (Crimson)",
                        24000, 37f, 21f, 1.3f, 400f, 24, "Light MG", 10f, 8.0f);
                case VehicleId.SCRhinoJade:
                    return new VehicleData(VehicleId.SCRhinoJade, "T6 Rhino (Jade)",
                        24000, 37f, 21f, 1.3f, 400f, 24, "Light MG", 10f, 8.0f);
                case VehicleId.SCBrontoGold:
                    return new VehicleData(VehicleId.SCBrontoGold, "T14 Bronto (Gold)",
                        32000, 35f, 19f, 1.2f, 450f, 30, "Light MG", 10f, 8.0f);
                case VehicleId.SCMuleSlate:
                    return new VehicleData(VehicleId.SCMuleSlate, "T12 Mule (Slate)",
                        30000, 36f, 20f, 1.2f, 430f, 28, "Light MG", 10f, 8.0f);
                case VehicleId.SCMech:
                    // 2026-12-01 mech: Space Commander War and Trade
                    // (Mech_12, misc folder). Price is PROPOSED
                    // (agent-proposed, not Jesse's decision).
                    return new VehicleData(VehicleId.SCMech, "Mech",
                        42000, 33f, 18f, 1.1f, 500f, 32, "Cannon", 24f, 3.0f);
                case VehicleId.BatwingFlash:
                    // 2026-12-01 Jesse ships: The Flash Movie Batwing. Price 0 —
                    // Jesse's own ship, his mods are free. Stats from
                    // the mod.json / ships.json source (cargo is forced
                    // to 2000 by the constructor, like every vehicle).
                    return new VehicleData(VehicleId.BatwingFlash, "The Flash Movie Batwing",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.BatwingArkhamAsylum:
                    // 2026-12-01 Jesse ships: ARKHAM ASYLUM BATWING. Price 0 —
                    // Jesse's own ship, his mods are free. Stats from
                    // the mod.json / ships.json source (cargo is forced
                    // to 2000 by the constructor, like every vehicle).
                    return new VehicleData(VehicleId.BatwingArkhamAsylum, "ARKHAM ASYLUM BATWING",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.BatwingBatplane1985:
                    // 2026-12-01 Jesse ships: THE BATPLANE. Price 0 —
                    // Jesse's own ship, his mods are free. Stats from
                    // the mod.json / ships.json source (cargo is forced
                    // to 2000 by the constructor, like every vehicle).
                    return new VehicleData(VehicleId.BatwingBatplane1985, "THE BATPLANE",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.BatwingShadowbot:
                    // 2026-12-01 Jesse ships: THE BATJET SHADOWBOT. Price 0 —
                    // Jesse's own ship, his mods are free. Stats from
                    // the mod.json / ships.json source (cargo is forced
                    // to 2000 by the constructor, like every vehicle).
                    return new VehicleData(VehicleId.BatwingShadowbot, "THE BATJET SHADOWBOT",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.BatwingTAS:
                    // 2026-12-01 Jesse ships: Batman TAS Batwing. Price 0 —
                    // Jesse's own ship, his mods are free. Stats from
                    // the mod.json / ships.json source (cargo is forced
                    // to 2000 by the constructor, like every vehicle).
                    return new VehicleData(VehicleId.BatwingTAS, "Batman TAS Batwing",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.BatwingForever:
                    // 2026-12-01 Jesse ships: Batman Forever Batwing. Price 0 —
                    // Jesse's own ship, his mods are free. Stats from
                    // the mod.json / ships.json source (cargo is forced
                    // to 2000 by the constructor, like every vehicle).
                    return new VehicleData(VehicleId.BatwingForever, "Batman Forever Batwing",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.BatwingJLCrisis:
                    // 2026-12-01 Jesse ships: JL CRISIS ON INFINITE EARTHS BATWING. Price 0 —
                    // Jesse's own ship, his mods are free. Stats from
                    // the mod.json / ships.json source (cargo is forced
                    // to 2000 by the constructor, like every vehicle).
                    return new VehicleData(VehicleId.BatwingJLCrisis, "JL CRISIS ON INFINITE EARTHS BATWING",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.BatwingTDKR:
                    // 2026-12-01 Jesse ships: TDKR THE BAT. Price 0 —
                    // Jesse's own ship, his mods are free. Stats from
                    // the mod.json / ships.json source (cargo is forced
                    // to 2000 by the constructor, like every vehicle).
                    return new VehicleData(VehicleId.BatwingTDKR, "TDKR THE BAT",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.BatwingArkhamKnight:
                    // 2026-12-01 Jesse ships: ARKHAM KNIGHT BATWING. Price 0 —
                    // Jesse's own ship, his mods are free. Stats from
                    // the mod.json / ships.json source (cargo is forced
                    // to 2000 by the constructor, like every vehicle).
                    return new VehicleData(VehicleId.BatwingArkhamKnight, "ARKHAM KNIGHT BATWING",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.Batwing1989:
                    // 2026-12-01 Jesse ships: 1989 Batwing. Price 0 —
                    // Jesse's own ship, his mods are free. Stats from
                    // the mod.json / ships.json source (cargo is forced
                    // to 2000 by the constructor, like every vehicle).
                    return new VehicleData(VehicleId.Batwing1989, "1989 Batwing",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.InnerspaceXForm:
                    // 2026-12-01 Jesse ships: INNERSPACE X FORM. Price 0 —
                    // Jesse's own ship, his mods are free. Stats from
                    // the mod.json / ships.json source (cargo is forced
                    // to 2000 by the constructor, like every vehicle).
                    return new VehicleData(VehicleId.InnerspaceXForm, "INNERSPACE X FORM",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.StarFury:
                    // 2026-12-01 Jesse ships: Star Fury. Price 0 —
                    // Jesse's own ship, his mods are free. Stats from
                    // the mod.json / ships.json source (cargo is forced
                    // to 2000 by the constructor, like every vehicle).
                    return new VehicleData(VehicleId.StarFury, "Star Fury",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.ShadowShip:
                    // 2026-12-01 Jesse ships: Babylon 5 Shadow Ship. Price 0 —
                    // Jesse's own ship, his mods are free. Stats from
                    // the mod.json / ships.json source (cargo is forced
                    // to 2000 by the constructor, like every vehicle).
                    return new VehicleData(VehicleId.ShadowShip, "Babylon 5 Shadow Ship",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.VoidNecro:
                    // 2026-12-01 Jesse ships: Void Necro. Price 0 —
                    // Jesse's own ship, his mods are free. Stats from
                    // the mod.json / ships.json source (cargo is forced
                    // to 2000 by the constructor, like every vehicle).
                    return new VehicleData(VehicleId.VoidNecro, "Void Necro",
                        750000, 50.0000f, 30.0000f, 1.5500f, 1000.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.VoidCommandShip:
                    // 2026-12-01 Jesse ships: Void Command Ship. Price 0 —
                    // Jesse's own ship, his mods are free. Stats from
                    // the mod.json / ships.json source (cargo is forced
                    // to 2000 by the constructor, like every vehicle).
                    return new VehicleData(VehicleId.VoidCommandShip, "Void Command Ship",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.BlueStarScout:
                    // 2026-12-08 build #267: Babylon 5 #1 (Blue Star Scout), scout.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.BlueStarScout, "Blue Star Scout",
                        45000, 45.0000f, 28.0000f, 1.5000f, 300.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.NarnFrazi:
                    // 2026-12-08 build #267: Babylon 5 #2 (Narn Frazi), fighter.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.NarnFrazi, "Narn Frazi",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.MinbariNial:
                    // 2026-12-08 build #267: Babylon 5 #3 (Minbari Nial), fighter.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.MinbariNial, "Minbari Nial",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.ShadowVessel:
                    // 2026-12-08 build #267: Babylon 5 #4 (Victory class Destroyer), fighter.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.ShadowVessel, "Victory class Destroyer",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.MinbariSharlin:
                    // 2026-12-08 build #267: Babylon 5 #5 (Minbari Sharlin), dread.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.MinbariSharlin, "Minbari Sharlin",
                        750000, 35.0000f, 20.0000f, 1.0000f, 1200.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.VorlonTransport:
                    // 2026-12-08 build #267: Babylon 5 #6 (Vorlon Transport), transport.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.VorlonTransport, "Vorlon Transport",
                        90000, 40.0000f, 25.0000f, 1.3000f, 400.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.VorlonDreadnaught:
                    // 2026-12-08 build #267: Babylon 5 #7 (Vorlon Dreadnaught), dread.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.VorlonDreadnaught, "Vorlon Dreadnaught",
                        750000, 35.0000f, 20.0000f, 1.0000f, 1200.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.VorlonPlanetKiller:
                    // 2026-12-08 build #267: Babylon 5 #8 (Vorlon Planet Killer), dread.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.VorlonPlanetKiller, "Vorlon Planet Killer",
                        750000, 35.0000f, 20.0000f, 1.0000f, 1200.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.NarnBinTak:
                    // 2026-12-08 build #267: Babylon 5 #9 (Narn Bin'Tak), cruiser.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.NarnBinTak, "Narn Bin'Tak",
                        350000, 38.0000f, 22.0000f, 1.1000f, 800.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.Zephyr109:
                    // 2026-12-08 build #267: Babylon 5 #10 (Zephyr 109), fighter.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.Zephyr109, "Zephyr 109",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.Liandra:
                    // 2026-12-08 build #267: Babylon 5 #11 (Liandra), cutter.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.Liandra, "Liandra",
                        180000, 42.0000f, 25.0000f, 1.3000f, 600.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.VorlonLightning:
                    // 2026-12-08 build #267: Babylon 5 #12 (Vorlon Lightning), fighter.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.VorlonLightning, "Vorlon Lightning",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.Whitestar:
                    // 2026-12-08 build #267: Babylon 5 #14 (Whitestar), cutter.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.Whitestar, "Whitestar",
                        180000, 42.0000f, 25.0000f, 1.3000f, 600.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.CentauriSentri:
                    // 2026-12-08 build #267: Babylon 5 #15 (Centauri Sentri), fighter.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.CentauriSentri, "Centauri Sentri",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.Excalibur:
                    // 2026-12-08 build #267: Babylon 5 #16 (Excalibur), cruiser.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.Excalibur, "Excalibur",
                        350000, 38.0000f, 22.0000f, 1.1000f, 800.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.SoulHunter:
                    // 2026-12-08 build #267: Babylon 5 #18 (Soul Hunter), scout.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.SoulHunter, "Soul Hunter",
                        45000, 45.0000f, 28.0000f, 1.5000f, 300.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.AuroraStarfury:
                    // 2026-12-08 build #267: Babylon 5 #19 (Aurora Starfury), fighter.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.AuroraStarfury, "Aurora Starfury",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.BadgerStarfury:
                    // 2026-12-08 build #267: Babylon 5 #20 (Badger Starfury), fighter.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.BadgerStarfury, "Badger Starfury",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.ThunderboltStarfury:
                    // 2026-12-08 build #267: Babylon 5 #21 (Thunderbolt Starfury), fighter.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.ThunderboltStarfury, "Thunderbolt Starfury",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.DraziSunHawk:
                    // 2026-12-08 build #267: Babylon 5 #22 (Drazi Sun-Hawk), fighter.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.DraziSunHawk, "Drazi Sun-Hawk",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.VreeXorr:
                    // 2026-12-08 build #267: Babylon 5 #23 (Vree Xorr), scout.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.VreeXorr, "Vree Xorr",
                        45000, 45.0000f, 28.0000f, 1.5000f, 300.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.AuroraStarfuryV2:
                    // 2026-12-08 build #267: Babylon 5 #24 (Aurora Starfury V2), fighter.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.AuroraStarfuryV2, "Aurora Starfury V2",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.TestStarFury:
                    // 2026-12-08 build #267: Babylon 5 #25 (Test Star Fury), fighter.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.TestStarFury, "Test Star Fury",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.DilgarCruiser:
                    // 2026-12-08 build #267: Babylon 5 #26 (Dilgar Cruiser), cruiser.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.DilgarCruiser, "Dilgar Cruiser",
                        350000, 38.0000f, 22.0000f, 1.1000f, 800.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.StribeCruiser:
                    // 2026-12-08 build #267: Babylon 5 #27 (Stribe Cruiser), cruiser.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.StribeCruiser, "Stribe Cruiser",
                        350000, 38.0000f, 22.0000f, 1.1000f, 800.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.TechnomageShip:
                    // 2026-12-08 build #267: Babylon 5 #28 (Technomage Ship), transport.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.TechnomageShip, "Technomage Ship",
                        90000, 40.0000f, 25.0000f, 1.3000f, 400.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.Lintira:
                    // 2026-12-08 build #267: Babylon 5 #29 (Lintira), scout.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.Lintira, "Lintira",
                        45000, 45.0000f, 28.0000f, 1.5000f, 300.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.MinbariGlider:
                    // 2026-12-08 build #267: Babylon 5 #30 (Minbari Glider), transport.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.MinbariGlider, "Minbari Glider",
                        90000, 40.0000f, 25.0000f, 1.3000f, 400.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.GQuan:
                    // 2026-12-08 build #267: Babylon 5 #31 (G'Quan), cruiser.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.GQuan, "G'Quan",
                        350000, 38.0000f, 22.0000f, 1.1000f, 800.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.TLoth:
                    // 2026-12-08 build #267: Babylon 5 #32 (T'Loth), cruiser.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.TLoth, "T'Loth",
                        350000, 38.0000f, 22.0000f, 1.1000f, 800.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.Spitfire:
                    // 2026-12-08 build #267: Babylon 5 #33 (Spitfire), fighter.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.Spitfire, "Spitfire",
                        45000, 50.0000f, 30.0000f, 1.7000f, 250.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.ShadowScout:
                    // 2026-12-08 build #267: Babylon 5 #34 (Shadow Scout), scout.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.ShadowScout, "Shadow Scout",
                        45000, 45.0000f, 28.0000f, 1.5000f, 300.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
                case VehicleId.Tinashi:
                    // 2026-12-08 build #267: Babylon 5 #35 (Tinashi), cruiser.
                    // Price set build #416 (Jesse: not free; 750,000 cr is Jewel's call). Stats are
                    // agent-proposed by role (not Jesse's decision).
                    return new VehicleData(VehicleId.Tinashi, "Tinashi",
                        350000, 38.0000f, 22.0000f, 1.1000f, 800.0000f, 2000, "Heavy MG", 14.0000f, 6.0000f);
// 2026-12-02 crashdrive2: Groundfire-designed prices — the CD2 APK has
// NO price table, so these are PROPOSED (agent-proposed, not Jesse's
// decision): price = 2000 + 3000*S, S = round avg of the four CD2
// stats (top/acc/hdl/boost), .5 rounds up. Stats mapped from the CD2
// APK (stunt_mechanics.md §6 / vehicle_data.json): TopSpeed = 22 +
// 2.6*Top, Accel = 11 + 1.7*Acc, TurnRate = 0.9 + 0.09*Hdl,
// MaxHealth = 150 + 30*Mass. CD2 Boost has no Groundfire VehicleData
// counterpart (boost is universal) — it counts only toward S.
                case VehicleId.CD2RustyTruck:
                    // 2026-12-02 crashdrive2: Rusty Truck (CD2 vehicle_rusty_truck).
                    // CD2 stats: mass 3, top/acc/hdl/boost 0/0/0/0 (S=0).
                    return new VehicleData(VehicleId.CD2RustyTruck, "Rusty Truck",
                        2000, 22.0f, 11.0f, 0.90f, 240f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2Taxi:
                    // 2026-12-02 crashdrive2: Taxi (CD2 vehicle_taxi_car).
                    // CD2 stats: mass 0, top/acc/hdl/boost 0/0/0/0 (S=0).
                    return new VehicleData(VehicleId.CD2Taxi, "Taxi",
                        2000, 22.0f, 11.0f, 0.90f, 150f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2CargoTruck:
                    // 2026-12-02 crashdrive2: Cargo Truck (CD2 vehicle_cargo_truck).
                    // CD2 stats: mass 3, top/acc/hdl/boost 0/0/0/0 (S=0).
                    return new VehicleData(VehicleId.CD2CargoTruck, "Cargo Truck",
                        2000, 22.0f, 11.0f, 0.90f, 240f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2EnergyCar:
                    // 2026-12-02 crashdrive2: Energy Car (CD2 vehicle_energy_car).
                    // CD2 stats: mass 0, top/acc/hdl/boost 1/1/1/1 (S=1).
                    return new VehicleData(VehicleId.CD2EnergyCar, "Energy Car",
                        5000, 24.6f, 12.7f, 0.99f, 150f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2MuscleHazard:
                    // 2026-12-02 crashdrive2: Muscle Hazard (CD2 vehicle_muscle_hazard).
                    // CD2 stats: mass 0, top/acc/hdl/boost 1/1/1/1 (S=1).
                    return new VehicleData(VehicleId.CD2MuscleHazard, "Muscle Hazard",
                        5000, 24.6f, 12.7f, 0.99f, 150f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2RallyCar:
                    // 2026-12-02 crashdrive2: Rally Car (CD2 vehicle_rally_car).
                    // CD2 stats: mass 0, top/acc/hdl/boost 2/2/2/2 (S=2).
                    return new VehicleData(VehicleId.CD2RallyCar, "Rally Car",
                        8000, 27.2f, 14.4f, 1.08f, 150f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2GreenBuggy:
                    // 2026-12-02 crashdrive2: Green Buggy (CD2 vehicle_buggy_green).
                    // CD2 stats: mass 0, top/acc/hdl/boost 2/2/2/2 (S=2).
                    return new VehicleData(VehicleId.CD2GreenBuggy, "Green Buggy",
                        8000, 27.2f, 14.4f, 1.08f, 150f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2EuroTruck:
                    // 2026-12-02 crashdrive2: Euro Truck (CD2 vehicle_euro_truck).
                    // CD2 stats: mass 6, top/acc/hdl/boost 2/2/2/2 (S=2).
                    return new VehicleData(VehicleId.CD2EuroTruck, "Euro Truck",
                        8000, 27.2f, 14.4f, 1.08f, 330f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2Bus:
                    // 2026-12-02 crashdrive2: Bus (CD2 vehicle_bus).
                    // CD2 stats: mass 6, top/acc/hdl/boost 3/3/3/3 (S=3).
                    return new VehicleData(VehicleId.CD2Bus, "Bus",
                        11000, 29.8f, 16.1f, 1.17f, 330f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2MonsterTruck:
                    // 2026-12-02 crashdrive2: Monster Truck (CD2 vehicle_monster_truck).
                    // CD2 stats: mass 3, top/acc/hdl/boost 3/3/3/3 (S=3).
                    return new VehicleData(VehicleId.CD2MonsterTruck, "Monster Truck",
                        11000, 29.8f, 16.1f, 1.17f, 240f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2VintageCar:
                    // 2026-12-02 crashdrive2: Vintage Car (CD2 vehicle_vintage_car).
                    // CD2 stats: mass 0, top/acc/hdl/boost 4/4/4/4 (S=4).
                    return new VehicleData(VehicleId.CD2VintageCar, "Vintage Car",
                        14000, 32.4f, 17.8f, 1.26f, 150f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2BlueIndustrialTruck:
                    // 2026-12-02 crashdrive2: Blue Industrial Truck (CD2 vehicle_industrial_truck_blue).
                    // CD2 stats: mass 6, top/acc/hdl/boost 4/4/4/4 (S=4).
                    return new VehicleData(VehicleId.CD2BlueIndustrialTruck, "Blue Industrial Truck",
                        14000, 32.4f, 17.8f, 1.26f, 330f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2WhiteLimousine:
                    // 2026-12-02 crashdrive2: White Limousine (CD2 vehicle_limousine_white).
                    // CD2 stats: mass 0, top/acc/hdl/boost 5/5/5/5 (S=5).
                    return new VehicleData(VehicleId.CD2WhiteLimousine, "White Limousine",
                        17000, 35.0f, 19.5f, 1.35f, 150f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2IcecreamVan:
                    // 2026-12-02 crashdrive2: Icecream Van (CD2 vehicle_icecream_van).
                    // CD2 stats: mass 3, top/acc/hdl/boost 5/5/5/5 (S=5).
                    return new VehicleData(VehicleId.CD2IcecreamVan, "Icecream Van",
                        17000, 35.0f, 19.5f, 1.35f, 240f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2PoliceCar:
                    // 2026-12-02 crashdrive2: Police Car (CD2 vehicle_police_car).
                    // CD2 stats: mass 0, top/acc/hdl/boost 5/5/5/5 (S=5).
                    return new VehicleData(VehicleId.CD2PoliceCar, "Police Car",
                        17000, 35.0f, 19.5f, 1.35f, 150f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2Ambulance:
                    // 2026-12-02 crashdrive2: Ambulance (CD2 vehicle_ambulance).
                    // CD2 stats: mass 3, top/acc/hdl/boost 6/6/6/6 (S=6).
                    return new VehicleData(VehicleId.CD2Ambulance, "Ambulance",
                        20000, 37.6f, 21.2f, 1.44f, 240f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2Schoolbus:
                    // 2026-12-02 crashdrive2: Schoolbus (CD2 vehicle_schoolbus).
                    // CD2 stats: mass 6, top/acc/hdl/boost 6/6/6/6 (S=6).
                    return new VehicleData(VehicleId.CD2Schoolbus, "Schoolbus",
                        20000, 37.6f, 21.2f, 1.44f, 330f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2DiabloTruck:
                    // 2026-12-02 crashdrive2: Diablo Truck (CD2 vehicle_diablo_truck).
                    // CD2 stats: mass 3, top/acc/hdl/boost 7/7/7/7 (S=7).
                    return new VehicleData(VehicleId.CD2DiabloTruck, "Diablo Truck",
                        23000, 40.2f, 22.9f, 1.53f, 240f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2RedIndustrialTruck:
                    // 2026-12-02 crashdrive2: Red Industrial Truck (CD2 vehicle_industrial_truck_red).
                    // CD2 stats: mass 6, top/acc/hdl/boost 7/7/7/7 (S=7).
                    return new VehicleData(VehicleId.CD2RedIndustrialTruck, "Red Industrial Truck",
                        23000, 40.2f, 22.9f, 1.53f, 330f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2BlackLimousine:
                    // 2026-12-02 crashdrive2: Black Limousine (CD2 vehicle_limousine_black).
                    // CD2 stats: mass 0, top/acc/hdl/boost 8/8/8/8 (S=8).
                    return new VehicleData(VehicleId.CD2BlackLimousine, "Black Limousine",
                        26000, 42.8f, 24.6f, 1.62f, 150f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2RedBuggy:
                    // 2026-12-02 crashdrive2: Red Buggy (CD2 vehicle_buggy_red).
                    // CD2 stats: mass 0, top/acc/hdl/boost 8/8/8/8 (S=8).
                    return new VehicleData(VehicleId.CD2RedBuggy, "Red Buggy",
                        26000, 42.8f, 24.6f, 1.62f, 150f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2FireTruck:
                    // 2026-12-02 crashdrive2: Fire Truck (CD2 vehicle_fire_truck).
                    // CD2 stats: mass 6, top/acc/hdl/boost 9/9/9/9 (S=9).
                    return new VehicleData(VehicleId.CD2FireTruck, "Fire Truck",
                        29000, 45.4f, 26.3f, 1.71f, 330f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2SWATVan:
                    // 2026-12-02 crashdrive2: SWAT Van (CD2 vehicle_swat_van).
                    // CD2 stats: mass 3, top/acc/hdl/boost 9/9/9/9 (S=9).
                    return new VehicleData(VehicleId.CD2SWATVan, "SWAT Van",
                        29000, 45.4f, 26.3f, 1.71f, 240f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2Hotrod:
                    // 2026-12-02 crashdrive2: Hotrod (CD2 vehicle_vintage_hot).
                    // CD2 stats: mass 0, top/acc/hdl/boost 10/10/10/10 (S=10).
                    return new VehicleData(VehicleId.CD2Hotrod, "Hotrod",
                        32000, 48.0f, 28.0f, 1.80f, 150f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2Coolbus:
                    // 2026-12-02 crashdrive2: Coolbus (CD2 vehicle_monster_school).
                    // CD2 stats: mass 3, top/acc/hdl/boost 10/10/10/10 (S=10).
                    return new VehicleData(VehicleId.CD2Coolbus, "Coolbus",
                        32000, 48.0f, 28.0f, 1.80f, 240f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2Tank:
                    // 2026-12-02 crashdrive2: Tank (CD2 vehicle_tank).
                    // CD2 stats: mass 6, top/acc/hdl/boost 2/2/2/2 (S=2).
                    return new VehicleData(VehicleId.CD2Tank, "Tank",
                        8000, 27.2f, 14.4f, 1.08f, 330f, 6, "Cannon", 40f, 1.2f);
                case VehicleId.CD2Jeep:
                    // 2026-12-02 crashdrive2: Jeep (CD2 vehicle_jeep).
                    // CD2 stats: mass 3, top/acc/hdl/boost 5/5/5/5 (S=5).
                    return new VehicleData(VehicleId.CD2Jeep, "Jeep",
                        17000, 35.0f, 19.5f, 1.35f, 240f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2Pimpmobile:
                    // 2026-12-02 crashdrive2: Pimpmobile (CD2 vehicle_muscle_pimp).
                    // CD2 stats: mass 0, top/acc/hdl/boost 6/6/6/6 (S=6).
                    return new VehicleData(VehicleId.CD2Pimpmobile, "Pimpmobile",
                        20000, 37.6f, 21.2f, 1.44f, 150f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2Snowplow:
                    // 2026-12-02 crashdrive2: Snowplow (CD2 vehicle_snow_plow).
                    // CD2 stats: mass 6, top/acc/hdl/boost 9/9/9/9 (S=9).
                    return new VehicleData(VehicleId.CD2Snowplow, "Snowplow",
                        29000, 45.4f, 26.3f, 1.71f, 330f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2NewsVan:
                    // 2026-12-02 crashdrive2: News Van (CD2 vehicle_news_van).
                    // CD2 stats: mass 3, top/acc/hdl/boost 3/3/3/3 (S=3).
                    return new VehicleData(VehicleId.CD2NewsVan, "News Van",
                        11000, 29.8f, 16.1f, 1.17f, 240f, 6, "Light MG", 10f, 8f);
                case VehicleId.CD2TankFastfire:
                    // 2026-12-02 crashdrive2: Tank Fastfire (CD2 vehicle_tank_fastfire).
                    // CD2 stats: mass 6, top/acc/hdl/boost 5/5/5/5 (S=5).
                    return new VehicleData(VehicleId.CD2TankFastfire, "Tank Fastfire",
                        17000, 35.0f, 19.5f, 1.35f, 330f, 6, "Cannon", 40f, 1.2f);
                case VehicleId.CD2TankHeavy:
                    // 2026-12-02 crashdrive2: Tank Heavy (CD2 vehicle_tank_heavy).
                    // CD2 stats: mass 9, top/acc/hdl/boost 2/2/2/2 (S=2).
                    return new VehicleData(VehicleId.CD2TankHeavy, "Tank Heavy",
                        8000, 27.2f, 14.4f, 1.08f, 420f, 6, "Cannon", 40f, 1.2f);
                case VehicleId.CD2TankLight:
                    // 2026-12-02 crashdrive2: Tank Light (CD2 vehicle_tank_light).
                    // CD2 stats: mass 3, top/acc/hdl/boost 10/8/8/8 (S=9).
                    return new VehicleData(VehicleId.CD2TankLight, "Tank Light",
                        29000, 48.0f, 24.6f, 1.62f, 240f, 6, "Cannon", 40f, 1.2f);
                case VehicleId.CD2TankRegular:
                    // 2026-12-02 crashdrive2: Tank Regular (CD2 vehicle_tank_regular).
                    // CD2 stats: mass 6, top/acc/hdl/boost 5/5/5/5 (S=5).
                    return new VehicleData(VehicleId.CD2TankRegular, "Tank Regular",
                        17000, 35.0f, 19.5f, 1.35f, 330f, 6, "Cannon", 40f, 1.2f);
                case VehicleId.CD2TankSmasher:
                    // 2026-12-02 crashdrive2: Tank Smasher (CD2 vehicle_tank_smasher).
                    // CD2 stats: mass 6, top/acc/hdl/boost 10/10/10/10 (S=10).
                    return new VehicleData(VehicleId.CD2TankSmasher, "Tank Smasher",
                        32000, 48.0f, 28.0f, 1.80f, 330f, 6, "Cannon", 40f, 1.2f);
                case VehicleId.Tumbler:
                    // 2026-12-02 build #51: Dark Knight Tumbler Batmobile —
                    // Sketchfab "Batmobile-The Dark Knight Tumbler" by
                    // Gravity Jack (CC-BY-4.0). Stats are PROPOSED
                    // (agent-proposed, not Jesse's decision): a premium
                    // armoured Batmobile — faster than the DeLorean
                    // (45 m/s) but slower than the 1989 Batmobile
                    // (48 m/s), heavy and less agile (turn 1.4 vs the
                    // 1989's 1.8), and the toughest ground car after
                    // the hero 1989 Batmobile (600 HP vs its 10,000;
                    // Mammoth 350, Bulwark 220). Price 25,000 cr sits
                    // above the premium GLB cars (16,000–21,000) and
                    // below the top CD2 cars (29,000–32,000).
                    return new VehicleData(VehicleId.Tumbler, "Dark Knight Tumbler",
                        25000, 44f, 24f, 1.4f, 600f, 6, "Light MG", 10f, 8f);
                case VehicleId.RoboCopCar:
                    // 2026-12-10 build #323: RoboCop Car — the 1986
                    // Ford Taurus police cruiser from RoboCop (1987),
                    // black with a red/blue roof light bar, push bar
                    // and door shield. Model supplied by Jesse as a
                    // GLB (Robocop_car_0_pn0n.glb); the file carries
                    // no author or license (trimesh re-export stripped
                    // them) — see the credits entry, flagged for Jesse
                    // to confirm. Stats are PROPOSED (agent-proposed,
                    // not Jesse's decision): a premium armoured
                    // ground car — slightly slower than the Tumbler
                    // (42 m/s vs 44), a touch more agile (turn 1.5
                    // vs 1.4), and a little less tough (500 HP vs
                    // 600). Price 22,000 cr sits below the Tumbler
                    // (25,000) and above the premium GLB cars
                    // (16,000-21,000).
                    return new VehicleData(VehicleId.RoboCopCar, "RoboCop Car",
                        22000, 42f, 22f, 1.5f, 500f, 6, "Light MG", 10f, 8f);
                case VehicleId.IronMan:
                    // 2026-12-11 build #364: Iron Man — Jesse's
                    // red-arm repaint conversion (2026-11-11), prone
                    // flying pose. Source GLB supplied by Jesse;
                    // author/license unknown — see credits entry,
                    // flagged for Jesse to confirm. Stats are
                    // PROPOSED (agent-proposed, not Jesse's
                    // decision): a premium powered suit — fastest
                    // and most agile of Jesse's hero vehicles
                    // (52 m/s, accel 30, turn 1.8 vs Batpod 50/30/
                    // 1.9), armour-tough (500 HP, same as the
                    // RoboCop Car). Price 32,000 cr sits above the
                    // Batpod (28,000) as the premium hero suit.
                    return new VehicleData(VehicleId.IronMan, "Iron Man",
                        32000, 52f, 30f, 1.8f, 500f, 4, "Light MG", 10f, 8f);
                case VehicleId.Ornithopter:
                    // 2026-12-13 build #382 (v374): Atreides
                    // Ornithopter — Sketchfab "Atreides
                    // Ornithopter" by narchl (CC-BY-4.0, verified
                    // from the GLB asset.extras), supplied by
                    // Jesse. Stats are PROPOSED (agent-proposed,
                    // not Jesse's decision): a premium flyer —
                    // fastest hero vehicle (54 m/s vs Iron Man
                    // 52), strong accel (28), less agile for its
                    // 23.8 m wingspan (turn 1.6), tough hull
                    // (800 HP). Price 38,000 cr sits above Iron
                    // Man (32,000) as the premium flyer.
                    return new VehicleData(VehicleId.Ornithopter, "Atreides Ornithopter",
                        38000, 54f, 28f, 1.6f, 800f, 10, "Heavy MG", 14f, 6f);
                case VehicleId.Ecto1:
                    // 2026-12-13 build #383 (v375): Ghostbusters
                    // Ecto-1 — Sketchfab model by -X-ScornGames
                    // (CC-BY-4.0, verified from the GLB
                    // asset.extras), supplied by Jesse. Stats are
                    // PROPOSED (agent-proposed, not Jesse's
                    // decision): a big heavy wagon — Tumbler pace
                    // (44 m/s), slower accel (24) and turn (1.4)
                    // for its 6.85 m length, tough hull (650 HP,
                    // between the Tumbler's 600 and the
                    // Ornithopter's 800), cargo 10. Price 26,000
                    // cr sits just above the Tumbler (25,000) as
                    // a hero car. Heavy MG like the Ornithopter.
                    return new VehicleData(VehicleId.Ecto1, "Ghostbusters Ecto-1",
                        26000, 44f, 24f, 1.4f, 650f, 10, "Heavy MG", 14f, 6f);
                case VehicleId.Cybertruck:
                    // 2026-12-14 build #384 (v376): Cybertruck —
                    // Sketchfab model by sumitsvlv (CC-BY-4.0,
                    // verified from the GLB asset.extras),
                    // supplied by Jesse. Stats are PROPOSED
                    // (agent-proposed, not Jesse's decision): an
                    // electric pickup — quick for a truck (48 m/s,
                    // ties the 1989 Batmobile) with the roster's
                    // strongest launch (accel 32, above Iron Man's
                    // 30, electric torque), turn 1.5 for its
                    // 6.85 m length, stainless hull 600 HP (Tumbler
                    // level), cargo 12 for the bed (above the
                    // Ecto-1's 10). Price 24,000 cr sits just below
                    // the Tumbler (25,000) / Ecto-1 (26,000) as a
                    // production truck rather than a hero car.
                    // Heavy MG like the Ecto-1.
                    return new VehicleData(VehicleId.Cybertruck, "Cybertruck",
                        24000, 48f, 32f, 1.5f, 600f, 12, "Heavy MG", 14f, 6f);
                case VehicleId.MysteryMachine:
                    // 2026-12-14 build #385 (v377): stats PROPOSED.
                    return new VehicleData(VehicleId.MysteryMachine, "Mystery Machine",
                        18000, 42f, 22f, 1.3f, 550f, 14, "Heavy MG", 14f, 6f);
                case VehicleId.JurassicJeep:
                    // 2026-12-14 build #385 (v377): stats PROPOSED.
                    return new VehicleData(VehicleId.JurassicJeep, "Jurassic Park Jeep",
                        20000, 46f, 26f, 1.6f, 600f, 8, "Heavy MG", 14f, 6f);
                case VehicleId.JurassicExplorer:
                    // 2026-12-14 build #385 (v377): stats PROPOSED.
                    return new VehicleData(VehicleId.JurassicExplorer, "Jurassic Park Explorer",
                        22000, 44f, 24f, 1.4f, 650f, 12, "Heavy MG", 14f, 6f);
                case VehicleId.HummerH2Limo:
                    // 2026-12-14 build #385 (v377): stats PROPOSED.
                    return new VehicleData(VehicleId.HummerH2Limo, "GMC Hummer H2 Limo",
                        30000, 42f, 20f, 1.0f, 800f, 20, "Heavy MG", 14f, 6f);
                case VehicleId.HummerH2:
                    // 2026-12-14 build #385 (v377): stats PROPOSED.
                    return new VehicleData(VehicleId.HummerH2, "2002 Hummer H2",
                        24000, 44f, 24f, 1.3f, 750f, 14, "Heavy MG", 14f, 6f);
                case VehicleId.CybertruckVariant:
                    // 2026-12-14 build #385 (v377): stats PROPOSED.
                    return new VehicleData(VehicleId.CybertruckVariant, "Cybertruck Variant",
                        24000, 48f, 32f, 1.5f, 600f, 12, "Heavy MG", 14f, 6f);
                case VehicleId.GadgetMobile1:
                    // 2026-12-14 build #386 (v378): stats PROPOSED.
                    return new VehicleData(VehicleId.GadgetMobile1, "Inspector Gadget Mobile 1",
                        20000, 46f, 26f, 1.5f, 600f, 14, "Heavy MG", 14f, 6f);
                case VehicleId.GadgetMobile2:
                    // 2026-12-14 build #386 (v378): stats PROPOSED.
                    return new VehicleData(VehicleId.GadgetMobile2, "Inspector Gadget Mobile 2",
                        26000, 56f, 34f, 1.7f, 650f, 8, "Heavy MG", 14f, 6f);
                case VehicleId.AlienFighterID4:
                    // 2026-12-14 build #387 (v379): stats PROPOSED.
                    return new VehicleData(VehicleId.AlienFighterID4, "Independence Day Alien Fighter",
                        65000, 68f, 40f, 1.6f, 1100f, 10, "Heavy MG", 14f, 6f);
                case VehicleId.CityDestroyerID4:
                    // 2026-12-14 build #388 (v380): stats PROPOSED.
                    return new VehicleData(VehicleId.CityDestroyerID4, "Independence Day City Destroyer",
                        250000, 42f, 18f, 0.7f, 5000f, 100, "Heavy MG", 14f, 6f);
                case VehicleId.DuneHarvester:
                    // 2026-12-14 build #389 (v381): Dune harvester
                    // supplied by Jesse. Stats PROPOSED: slow heavy
                    // harvester — 36 m hull, crawl speed, huge hull.
                    return new VehicleData(VehicleId.DuneHarvester, "Dune Harvester",
                        175000, 22f, 8f, 0.45f, 9000f, 100, "Heavy MG", 14f, 6f);
                case VehicleId.N8FlyingCar:
                    // 2026-12-15 build #391 (v383): stats PROPOSED.
                    return new VehicleData(VehicleId.N8FlyingCar, "N8 Flying Car",
                        48000, 62f, 36f, 1.7f, 750f, 8, "Heavy MG", 14f, 6f);
                case VehicleId.MenInBlackFlyingCar:
                    // 2026-12-15 build #393 (v385): stats PROPOSED.
                    return new VehicleData(VehicleId.MenInBlackFlyingCar, "Men in Black Flying Car",
                        38000, 58f, 34f, 1.6f, 700f, 10, "Heavy MG", 14f, 6f);
                case VehicleId.ArmageddonShuttle:
                    // 2026-12-15 build #394 (v386): stats PROPOSED — 30 m shuttle, fast for its size, heavy hull.
                    return new VehicleData(VehicleId.ArmageddonShuttle, "Armageddon Shuttle",
                        120000, 60f, 26f, 1.0f, 1800f, 20, "Heavy MG", 14f, 6f);
                case VehicleId.EnterpriseNCC1701:
                    // 2026-12-17 build #395 (v387): stats PROPOSED — 150 m capital ship, heavy hull, ponderous turn.
                    return new VehicleData(VehicleId.EnterpriseNCC1701, "U.S.S. Enterprise NCC-1701",
                        450000, 55f, 18f, 0.7f, 4500f, 60, "Heavy MG", 14f, 6f);
                case VehicleId.TmntTurtleVan:
                    // 2026-12-17 build #400 (v392): stats PROPOSED (Jewel's calls) — armoured party van, heavy hull, big cargo. Build #402 (Jesse, 2026-12-18): scale halved to 3.425 m; stats unchanged.
                    return new VehicleData(VehicleId.TmntTurtleVan, "TMNT Turtle Van",
                        32000, 46f, 28f, 1.3f, 850f, 14, "Heavy MG", 14f, 6f);
                case VehicleId.OptimusPrimeG1:
                    // 2026-12-17 build #400 (v392): stats PROPOSED (Jewel's calls) — 16 m cab+trailer rig made by Jesse, heavy hull, ponderous turn, big cargo.
                    return new VehicleData(VehicleId.OptimusPrimeG1, "Optimus Prime G1 Truck and Trailer",
                        48000, 44f, 20f, 0.9f, 1400f, 60, "Heavy MG", 14f, 6f);
                case VehicleId.OptimusPrimeMovie:
                    // 2026-12-17 build #400 (v392): stats PROPOSED (Jewel's calls) — 17.5 m movie cab+trailer rig supplied by Jesse, heavier/faster than G1, ponderous turn, big cargo.
                    return new VehicleData(VehicleId.OptimusPrimeMovie, "Optimus Prime Movie Truck and Trailer",
                        55000, 48f, 22f, 0.9f, 1600f, 65, "Heavy MG", 14f, 6f);
                case VehicleId.BumblebeeClassicCamaro:
                    // 2026-12-17 build #400 (v392): stats PROPOSED (Jewel's calls) — classic second-gen Camaro, 6.85 m min-scale rule, muscle-car pace.
                    return new VehicleData(VehicleId.BumblebeeClassicCamaro, "Classic Bumblebee Camaro",
                        36000, 52f, 34f, 1.5f, 700f, 8, "Heavy MG", 14f, 6f);
                case VehicleId.BumblebeeModernCamaro:
                    // 2026-12-17 build #400 (v392): stats PROPOSED (Jewel's calls) — modern fifth-gen Camaro, 6.85 m min-scale rule, faster than the classic.
                    return new VehicleData(VehicleId.BumblebeeModernCamaro, "Modern Bumblebee Camaro",
                        42000, 58f, 38f, 1.6f, 750f, 8, "Heavy MG", 14f, 6f);
                case VehicleId.KnightRiderKitt:
                    // 2026-12-17 build #401 (v393): stats PROPOSED (Jewel's calls) — KITT, 6.85 m min-scale rule, fast car.
                    return new VehicleData(VehicleId.KnightRiderKitt, "Knight Rider KITT",
                        40000, 62f, 42f, 1.7f, 800f, 6, "Heavy MG", 14f, 6f);
                case VehicleId.GreenHornetCar:
                    // 2026-12-17 build #401 (v393): stats PROPOSED (Jewel's calls) — Green Hornet Car, 6.85 m min-scale rule, armoured sedan with hood guns.
                    return new VehicleData(VehicleId.GreenHornetCar, "Green Hornet Car",
                        45000, 54f, 36f, 1.35f, 950f, 10, "Heavy MG", 14f, 6f);
                case VehicleId.MadMaxInterceptor:
                    // 2026-12-17 build #401 (v393): stats PROPOSED (Jewel's calls) — Mad Max Interceptor, 6.85 m min-scale rule, blown V8 pursuit car.
                    return new VehicleData(VehicleId.MadMaxInterceptor, "Mad Max Interceptor",
                        38000, 60f, 40f, 1.55f, 850f, 6, "Heavy MG", 14f, 6f);
                case VehicleId.GeneralLee:
                    // 2026-12-17 build #401 (v393): stats PROPOSED (Jewel's calls) — 6.85 m min-scale rule, Hazzard County Charger. Build #402 (Jesse, 2026-12-18): renamed General Lee -> Dukes of Hazard (exact spelling his); internal id unchanged.
                    return new VehicleData(VehicleId.GeneralLee, "Dukes of Hazard",
                        36000, 58f, 38f, 1.5f, 750f, 6, "Heavy MG", 14f, 6f);
                case VehicleId.MuttCuttsVan:
                    // 2026-12-17 build #401 (v393): stats PROPOSED (Jewel's calls) — Mutt Cutts Van, 6.85 m min-scale rule, shaggy dog van.
                    return new VehicleData(VehicleId.MuttCuttsVan, "Mutt Cutts Van",
                        28000, 42f, 30f, 1.2f, 900f, 18, "Heavy MG", 12f, 6f);
                case VehicleId.LightningMcQueen:
                    // 2026-12-17 build #401 (v393): stats PROPOSED (Jewel's calls) — Lightning McQueen, 6.85 m min-scale rule, Piston Cup racer.
                    return new VehicleData(VehicleId.LightningMcQueen, "Lightning McQueen",
                        65000, 68f, 48f, 1.8f, 750f, 4, "Heavy MG", 16f, 6f);
                case VehicleId.CloudCutter:
                    // 2026-12-18 build #412: stats PROPOSED (Jewel's calls) — Cloud Cutter, Jesse's Spectre flying car, 6.85 m min-scale rule, fast starter.
                    return new VehicleData(VehicleId.CloudCutter, "Cloud Cutter",
                        45000, 58f, 40f, 1.8f, 900f, 8, "Heavy MG", 14f, 6f);
                case VehicleId.OscarMayerWienermobile:
                    // 2026-12-19 build #415: stats PROPOSED (Jewel's calls) — Oscar Mayer Wienermobile, 8.23 m (real ~27 ft), slow and sturdy.
                    return new VehicleData(VehicleId.OscarMayerWienermobile, "Oscar Mayer Wienermobile",
                        25000, 38f, 22f, 1.2f, 1100f, 20, "Heavy MG", 10f, 5f);
                case VehicleId.JamesBondLotusEsprit:
                    // 2026-12-23 build #497 (v489): stats PROPOSED (Jewel's calls) — James Bond Lotus Esprit submarine car, 7.45 m incl. prop tubes, fast wedge.
                    return new VehicleData(VehicleId.JamesBondLotusEsprit, "James Bond Lotus Esprit",
                        65000, 62f, 42f, 1.7f, 850f, 6, "Heavy MG", 14f, 6f);
                case VehicleId.JamesBondLotusEspritOriginal:
                    // 2026-12-23 build #498 (v490): stats PROPOSED (Jewel's calls) — Jesse's original James Bond Lotus Esprit mesh/texture credited to Jesse, plus propellers/wheel-well covers, same class as the rebuilt variant.
                    return new VehicleData(VehicleId.JamesBondLotusEspritOriginal, "James Bond Lotus Esprit (Original)",
                        65000, 62f, 42f, 1.7f, 850f, 6, "Heavy MG", 14f, 6f);
                case VehicleId.GreenRangerCar:
                    // v581 (Jesse, 2026-12-27): stats PROPOSED (Jewel's calls) — Green Ranger Car supplied by Jesse, original mesh/texture, 6.85 m min-scale rule, hero-car class.
                    return new VehicleData(VehicleId.GreenRangerCar, "Green Ranger Car",
                        55000, 58f, 38f, 1.7f, 800f, 6, "Heavy MG", 14f, 6f);
                case VehicleId.RedRangerCar:
                    // v581 (Jesse, 2026-12-27): stats PROPOSED (Jewel's calls) — Red Ranger Car supplied by Jesse, original mesh/texture, 6.85 m min-scale rule, hero-car class, a touch faster/lighter than Green.
                    return new VehicleData(VehicleId.RedRangerCar, "Red Ranger Car",
                        55000, 60f, 40f, 1.7f, 750f, 6, "Heavy MG", 14f, 6f);
                case VehicleId.MurraysTruck:
                    // v602 (Jesse, 2026-12-28): stats PROPOSED (Jewel's calls) — Murray's Truck supplied by Jesse, retextured to his reference, 8.5 m box-truck length, ground box truck. Idea by Sarah. Purchase only on the Stranger Things planet (GarageStock).
                    return new VehicleData(VehicleId.MurraysTruck, "Murray's Truck",
                        42000, 50f, 32f, 1.4f, 950f, 24, "Heavy MG", 14f, 6f);
                case VehicleId.BillysBlueCamaro:
                    // v603 (Jesse, 2026-12-28): stats PROPOSED (Jewel's calls) — Billy's Blue Camaro supplied by Jesse, windows/plate fixed to his reference, 6.85 m min-scale rule, ground muscle coupe. Idea by Sarah. Purchase only on the Stranger Things planet (GarageStock).
                    return new VehicleData(VehicleId.BillysBlueCamaro, "Billy's Blue Camaro",
                        48000, 62f, 38f, 1.6f, 800f, 6, "Heavy MG", 14f, 6f);
                case VehicleId.BatmanForeverBatmobile:
                    // v622: stats PROPOSED (Jewel's calls) — Batman Forever Batmobile, 6.85 m min-scale rule, hero coupe.
                    return new VehicleData(VehicleId.BatmanForeverBatmobile, "Batman Forever Batmobile",
                        75000, 68f, 44f, 1.8f, 900f, 6, "Heavy MG", 14f, 6f);
                case VehicleId.BatmanAndRobinBatmobile:
                    // v623: stats PROPOSED (Jewel's calls) — Batman and Robin Batmobile, 6.85 m, hero coupe.
                    return new VehicleData(VehicleId.BatmanAndRobinBatmobile, "Batman and Robin Batmobile",
                        75000, 68f, 44f, 1.8f, 900f, 6, "Heavy MG", 14f, 6f);
                case VehicleId.TNABBatmobile:
                    // v628: stats PROPOSED (Jewel's calls) — TNAB Batmobile, 6.85 m, sleek animated hero coupe.
                    return new VehicleData(VehicleId.TNABBatmobile, "TNAB Batmobile",
                        75000, 78f, 46f, 2.4f, 950f, 6, "Heavy MG", 14f, 6f);
                case VehicleId.BatfleckBatmobile:
                    // v627: stats PROPOSED (Jewel's calls) — Batfleck Batmobile, 6.85 m, armored hero coupe.
                    return new VehicleData(VehicleId.BatfleckBatmobile, "Batfleck Batmobile",
                        85000, 74f, 50f, 2.2f, 1100f, 6, "Heavy MG", 14f, 6f);
                case VehicleId.BatmanAnimatedSeriesBatmobile:
                    // v626: stats PROPOSED (Jewel's calls) — Batman Animated Series Batmobile, 6.85 m, long low animated hero coupe.
                    return new VehicleData(VehicleId.BatmanAnimatedSeriesBatmobile, "Batman Animated Series Batmobile",
                        75000, 72f, 48f, 2.0f, 950f, 6, "Heavy MG", 14f, 6f);
                case VehicleId.ArkhamKnightBatmobile:
                    // v625: stats PROPOSED (Jewel's calls) — Arkham Knight Batmobile, 6.85 m, armored hero coupe.
                    return new VehicleData(VehicleId.ArkhamKnightBatmobile, "Arkham Knight Batmobile",
                        85000, 70f, 46f, 1.9f, 1000f, 6, "Heavy MG", 14f, 6f);
                case VehicleId.SurferBoyPizzaVan:
                    // v601 (Jesse, 2026-12-28): stats PROPOSED (Jewel's calls) — Surfer Boy Pizza Van supplied by Jesse, retextured to his reference, 6.85 m min-scale rule, ground pizza van. Idea by Sarah. Purchase only on the Stranger Things planet (GarageStock).
                    return new VehicleData(VehicleId.SurferBoyPizzaVan, "Surfer Boy Pizza Van",
                        40000, 52f, 34f, 1.5f, 850f, 16, "Heavy MG", 14f, 6f);
                case VehicleId.JimHopperPoliceBlazer:
                    // v600 (Jesse, 2026-12-28): stats PROPOSED (Jewel's calls) — Jim Hopper Police Blazer supplied by Jesse, retextured to his reference, 6.85 m min-scale rule, ground SUV. Idea by Sarah. Purchase only on the Stranger Things planet (GarageStock).
                    return new VehicleData(VehicleId.JimHopperPoliceBlazer, "Jim Hopper Police Blazer",
                        45000, 55f, 36f, 1.6f, 900f, 12, "Heavy MG", 14f, 6f);
                case VehicleId.XWingT65B:
                    // 2026-12-20 build #445 (v437): stats PROPOSED (Jewel's calls) — X-Wing T-65B by Blue-Six6, 12.50 m fighter, fast and agile, light cargo.
                    return new VehicleData(VehicleId.XWingT65B, "X-Wing T-65B",
                        85000, 72f, 44f, 1.9f, 950f, 20, "Heavy MG", 14f, 6f);
                case VehicleId.TieFighter:
                    // 2026-12-20 build #445 (v437): stats PROPOSED (Jewel's calls) — TIE Fighter by Scheissgeist, 7.20 m, very fast and agile, fragile, tiny cargo.
                    return new VehicleData(VehicleId.TieFighter, "TIE Fighter",
                        65000, 76f, 48f, 2.0f, 750f, 10, "Heavy MG", 14f, 6f);
                case VehicleId.VoidDragonBossShip:
                    // Build #416: stats PROPOSED (Jewel's calls) — Void Dragon Boss Ship, Jesse's model, 450 m (build #417 Jesse: 5x), very fast and agile. Player hull 5000 (the boss NPC itself is 1,000,000 HP via NpcAI Setup).
                    return new VehicleData(VehicleId.VoidDragonBossShip, "Void Dragon Boss Ship",
                        2500000, 118f, 60f, 2.0f, 5000f, 200, "Void Laser", 60f, 5f);
                case VehicleId.Batpod:
                    // 2026-12-02 build #53: Batpod — Sketchfab
                    // "Batpod - Batman" by unleasharun (CC-BY-4.0).
                    // Stats are PROPOSED (agent-proposed, not
                    // Jesse's decision): a bike, so the fastest and
                    // most agile ground vehicle in the roster — top
                    // speed 50 m/s ties the Gryphon (50) and beats
                    // the 1989 Batmobile (48); accel 30 and turn 1.9
                    // are the best of any ground vehicle, but it is
                    // light and fragile (250 HP vs the Tumbler's 600;
                    // cargo 4 — a bike carries little). Price 28,000
                    // cr sits above the Tumbler (25,000) and below the
                    // top CD2 cars (29,000–32,000).
                    return new VehicleData(VehicleId.Batpod, "Batpod",
                        28000, 50f, 30f, 1.9f, 250f, 4, "Light MG", 10f, 8f);
                case VehicleId.TumblerRigged:
                    // 2026-12-02 build #54: second Tumbler — Sketchfab
                    // "The Tumbler - Textured and Rigged" by Light.k
                    // (CC-BY-4.0). Same vehicle as the first Tumbler,
                    // different model — so the first Tumbler's stats
                    // (TopSpeed 44, Accel 24, TurnRate 1.4, HP 600)
                    // carry over unchanged: no stat difference is
                    // justified by the model alone. Price 25,000 cr —
                    // the same band as the first Tumbler (25,000),
                    // not a premium: it is a second version of the
                    // same vehicle, and the two sit side by side in
                    // the garage at the same price. Cargo 6, Light MG
                    // primary 10 dmg / 8 per s, no missiles — same as
                    // the first Tumbler.
                    return new VehicleData(VehicleId.TumblerRigged, "Dark Knight Tumbler II",
                        25000, 44f, 24f, 1.4f, 600f, 6, "Light MG", 10f, 8f);
                case VehicleId.TumblerTracks:
                    // 2026-12-03 build #55: third Tumbler — Sketchfab
                    // "Tumbler + Tank Tracks" by S.York-Designs (CC
                    // Attribution). Stats are PROPOSED (agent-proposed,
                    // not Jesse's decision): the same armoured Tumbler
                    // as the first, but on tracks — TopSpeed 40 (down
                    // from 44: tracks trade speed for traction),
                    // Accel 24, TurnRate 1.4 (tracks pivot well),
                    // HP 700 (up from 600: the track assemblies are
                    // armoured), cargo 6, Light MG primary 10 dmg /
                    // 8 per s, no missiles. Price 25,750 cr sits
                    // between the Canon (25,500) and the MoonRover
                    // (26,000), same band, no tie.
                    return new VehicleData(VehicleId.TumblerTracks, "Tumbler + Tank Tracks",
                        25750, 40f, 24f, 1.4f, 700f, 6, "Light MG", 10f, 8f);
                case VehicleId.TumblerCanon:
                    // 2026-12-03 build #56: fourth Tumbler — Sketchfab
                    // "Tumbler + Canon" by S.York-Designs (CC
                    // Attribution). Stats are PROPOSED (agent-proposed,
                    // not Jesse's decision): the same armoured Tumbler
                    // as the first (TopSpeed 44, Accel 24, TurnRate
                    // 1.4, HP 600, cargo 6) — same vehicle, different
                    // model — except the primary: the roof cannon is
                    // a real Cannon (40 dmg / 1.2 s, the CD2 tanks'
                    // gun) instead of the Light MG (10 / 8 s), because
                    // the model visibly mounts a cannon on the roof
                    // with the muzzle at the nose tip. Price 25,500 cr
                    // sits between the first Tumbler (25,000) and the
                    // MoonRover (26,000), same band, no tie.
                    return new VehicleData(VehicleId.TumblerCanon, "Tumbler + Canon",
                        25500, 44f, 24f, 1.4f, 600f, 6, "Cannon", 40f, 1.2f);
                // Build #518: GoF2 capital ships (Jewel's
                // stats — slow, huge hull/cargo; GoF2 gives
                // NPC capitals no player stats).
                case VehicleId.Gof2TerranFreighter:
                    return new VehicleData(id, "Terran Freighter",
                        850000, 26f, 10f, 0.55f, 9000f, 900, "Heavy MG", 20f, 5f);
                case VehicleId.Gof2VosskFreighter:
                    return new VehicleData(id, "Vossk Freighter",
                        850000, 26f, 10f, 0.55f, 9500f, 900, "Heavy MG", 20f, 5f);
                case VehicleId.Gof2NivelianFreighter:
                    return new VehicleData(id, "Nivelian Freighter",
                        850000, 27f, 11f, 0.6f, 8500f, 850, "Heavy MG", 20f, 5f);
                case VehicleId.Gof2MidorianFreighter:
                    return new VehicleData(id, "Midorian Freighter",
                        800000, 26f, 10f, 0.55f, 8500f, 950, "Heavy MG", 20f, 5f);
                case VehicleId.Gof2TerranBattleship:
                    return new VehicleData(id, "Terran Battleship",
                        4500000, 24f, 9f, 0.45f, 30000f, 600, "Cannon", 90f, 2f);
                case VehicleId.Gof2VosskBattleship:
                    return new VehicleData(id, "Vossk Battleship",
                        4500000, 24f, 9f, 0.45f, 32000f, 600, "Cannon", 90f, 2f);
                case VehicleId.Gof2TerranCarrier:
                    // Build #519: giant carrier (Jewel's stats).
                    return new VehicleData(id, "Terran Carrier",
                        12000000, 22f, 8f, 0.35f, 60000f, 2000, "Cannon", 90f, 2f);
                default:
                    return new VehicleData(id, id.ToString(),
                        0, 30f, 16f, 1.2f, 100f, 6, "Light MG", 8f, 8f);
            }
        }

        /// <summary>
        /// 2026-11-29 submarine: per-garage stocking filter (Jesse: the
        /// Deep submarines were available ONLY at the underwater station).
        /// 2026-12-01 (Jesse: "allow all of the deep odyssey vehicles to
        /// also be at every other hangar"): the submarine restriction is
        /// lifted — the 11 Deep submarine ids stock at EVERY garage like
        /// the rest of the uniform roster. The method is kept (GarageUI
        /// calls it) and now returns true for every id/town; the
        /// underwater-only history is preserved here so nobody
        /// re-adds the gate by mistake.
        /// GarageUI.ShowVehiclesTab skips ids this returns false for.
        /// </summary>
        public static bool IsStockedAt(VehicleId id, TownId town)
        {
            return true;
        }

        /// <summary>
        /// Raider buggy config (DESIGN.md §7): top speed 30, HP 60,
        /// Light MG 6 dmg. Fire rate is not stated in the doc — 6/s is
        /// used (same family as the Bulwark Heavy MG rate); see DEVIATIONS.md.
        /// </summary>
        public static VehicleData RaiderData()
        {
            return new VehicleData(VehicleId.Duster, "Rustjackal Raider",
                5000, 30f, 18f, 1.5f, 60f, 0, "Light MG", 6f, 6f);
        }

        /// <summary>
        /// Returns a copy with upgrade effects baked in (DESIGN.md §3):
        /// Engine +12% top speed / level, Armor +25% max HP / level,
        /// Cargo +4 capacity / level. Levels are clamped to 0..3.
        /// A null save returns an unmodified copy of the base data.
        /// </summary>
        public VehicleData WithUpgrades(VehicleSaveData save)
        {
            VehicleData copy = new VehicleData(Id, DisplayName, Price,
                TopSpeed, Accel, TurnRate, MaxHealth, CargoCapacity,
                WeaponName, WeaponDamage, WeaponFireRate);
            // Pools carry through the chain (0 here — WithEquipment
            // sizes them from the fitted items); the hull floor is
            // applied there, not here.
            copy.ShieldPoolMax = ShieldPoolMax;
            copy.ArmourPoolMax = ArmourPoolMax;
            if (save == null)
            {
                return copy;
            }

            // Build #417 (Jesse): upgrade everything, max
            // level 10 stats, cargo +1,000 t/level to 100,000 t.
            int engineLv = Mathf.Clamp(save.engineLv, 0, 10);
            int armorLv = Mathf.Clamp(save.armorLv, 0, 10);
            int cargoLv = Mathf.Clamp(save.cargoLv, 0, 100);
            copy.TopSpeed = TopSpeed * (1f + 0.12f * engineLv);
            copy.MaxHealth = MaxHealth * (1f + 0.25f * armorLv);
            copy.Accel = Accel * (1f + 0.12f * Mathf.Clamp(save.accelLv, 0, 10));
            copy.TurnRate = TurnRate * (1f + 0.10f * Mathf.Clamp(save.turnLv, 0, 10));
            copy.WeaponDamage = WeaponDamage
                * (1f + 0.15f * Mathf.Clamp(save.damageLv, 0, 10));
            copy.WeaponFireRate = WeaponFireRate
                * (1f + 0.10f * Mathf.Clamp(save.fireRateLv, 0, 10));
            copy.CargoCapacity = Mathf.Min(100000,
                CargoCapacity + 1000 * cargoLv);
            return copy;
        }

        /// <summary>
        /// Returns a copy with the fitted GoF2 equipment baked in
        /// (2026-11-30, garage equipment). Chain AFTER WithUpgrades:
        ///   VehicleData.Get(id).WithUpgrades(save).WithEquipment(key)
        /// 2026-11-30 (cluster C, item 4): the player's hull floor —
        /// copy.MaxHealth is raised to at least MinPlayerHull (5,000)
        /// right after the copy is built, BEFORE the null/empty-key
        /// early return, so no player vehicle can slip under the
        /// floor. Equipment bonuses then add on top of the floored
        /// value. A null/empty key or nothing fitted returns a copy
        /// with the floor applied but no equipment bonuses.
        /// 2026-11-30 (cluster C, item 10): Shield and Armour NO
        /// LONGER add to max hull. A fitted shield sizes the shield
        /// pool (ShieldPoolMax = capacity x10) and a fitted armour
        /// sizes the armour pool (ArmourPoolMax = capacity x10);
        /// VehicleHealth drains shield, then armour, then hull.
        /// (EquipmentEffects still reports the old combined
        /// BonusMaxHealth — the shield/armour part of it is subtracted
        /// back out here, so only non-pool hull bonuses, if any ever
        /// exist, land in MaxHealth.) Compressor adds its % to the
        /// cargo capacity (including Cargo upgrades); Thruster adds
        /// its % to the turn rate; Deep engines add their % to top speed.
        /// Booster, Scanner and WeaponMod do NOT land here — they live in VehicleController (boost speed),
        /// TargetLockSystem (lock range) and VehicleWeapon (gun damage /
        /// fire rate), which read EquipmentEffects live. NPCs never call
        /// this — every call site is the player's vehicle (built-in or mod).
        /// </summary>
        /// <summary>Build #417 (Jesse): a mod vehicle's bought
        /// upgrade levels baked into its stats, same rates as
        /// built-ins (WithUpgrades).</summary>
        public VehicleData WithModUpgrades(string modId)
        {
            ModUpgradeSave save = VehicleUpgradeLevels.ForMod(modId);
            if (save == null)
            {
                return this;
            }
            VehicleData copy = new VehicleData(Id, DisplayName, Price,
                TopSpeed, Accel, TurnRate, MaxHealth, CargoCapacity,
                WeaponName, WeaponDamage, WeaponFireRate);
            copy.ShieldPoolMax = ShieldPoolMax;
            copy.ArmourPoolMax = ArmourPoolMax;
            copy.TopSpeed = TopSpeed
                * (1f + 0.12f * Mathf.Clamp(save.engineLv, 0, 10));
            copy.MaxHealth = MaxHealth
                * (1f + 0.25f * Mathf.Clamp(save.armorLv, 0, 10));
            copy.Accel = Accel
                * (1f + 0.12f * Mathf.Clamp(save.accelLv, 0, 10));
            copy.TurnRate = TurnRate
                * (1f + 0.10f * Mathf.Clamp(save.turnLv, 0, 10));
            copy.WeaponDamage = WeaponDamage
                * (1f + 0.15f * Mathf.Clamp(save.damageLv, 0, 10));
            copy.WeaponFireRate = WeaponFireRate
                * (1f + 0.10f * Mathf.Clamp(save.fireRateLv, 0, 10));
            copy.CargoCapacity = Mathf.Min(100000,
                CargoCapacity + 1000 * Mathf.Clamp(save.cargoLv, 0, 100));
            return copy;
        }

        public VehicleData WithEquipment(string vehicleKey)
        {
            VehicleData copy = new VehicleData(Id, DisplayName, Price,
                TopSpeed, Accel, TurnRate, MaxHealth, CargoCapacity,
                WeaponName, WeaponDamage, WeaponFireRate);
            copy.ShieldPoolMax = ShieldPoolMax;
            copy.ArmourPoolMax = ArmourPoolMax;
            // Hull floor (item 4): before the early return, so the
            // null/empty-key path cannot skip it.
            copy.MaxHealth = Mathf.Max(copy.MaxHealth, MinPlayerHull);
            if (string.IsNullOrEmpty(vehicleKey))
            {
                return copy;
            }
            EquipmentEffects.Effects e = EquipmentEffects.ForVehicle(vehicleKey);
            // Shield / armour split (item 10): the pool sizes are
            // summed from the fitted items by Kind — the same
            // criterion EquipmentEffects uses for BonusMaxHealth, so
            // subtracting them removes exactly the shield/armour part
            // of that bonus from the hull.
            float shieldBonus = 0f;
            float armourBonus = 0f;
            System.Collections.Generic.List<string> fitted =
                EquipmentLoadoutStore.FittedIds(vehicleKey);
            for (int i = 0; i < fitted.Count; i++)
            {
                EquipmentDef def = EquipmentCatalogue.Find(fitted[i]);
                if (def == null)
                {
                    continue;
                }
                if (def.Kind == EquipmentEffectKind.Shield)
                {
                    shieldBonus += def.EffectValue * 10f;
                }
                else if (def.Kind == EquipmentEffectKind.Armour)
                {
                    armourBonus += def.EffectValue * 10f;
                }
            }
            copy.ShieldPoolMax = shieldBonus;
            copy.ArmourPoolMax = armourBonus;
            copy.MaxHealth = copy.MaxHealth + e.BonusMaxHealth
                - shieldBonus - armourBonus;
            copy.CargoCapacity = CargoCapacity
                + Mathf.RoundToInt(CargoCapacity * e.CargoPct / 100f);
            copy.TurnRate = TurnRate * (1f + e.TurnRatePct / 100f);
            copy.TopSpeed = TopSpeed * (1f + e.EnginePct / 100f);
            return copy;
        }
    }
}
