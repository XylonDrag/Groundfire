using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Per-model scale (2026-12-01, Jesse: Model Settings menu).
    /// Every model — built-in or mod-imported — gets its own size
    /// multiplier, 0.25x-4x in 0.05 steps — FREE, no credits cost,
    /// and stored per model in PlayerPrefs (the settings pattern,
    /// like the Options menu's movement/audio choices — NOT in the
    /// save file, so a model's size follows the player across
    /// saves, the way a setting should).
    ///
    /// DEFAULT is 1.0x for every model EXCEPT the 1989 Batmobile
    /// (1.725x), the 1989 Batwing (2.30x), the built-in THE BATJET
    /// SHADOWBOT (2.30x, follow-up to #69, Jesse 2026-12-03:
    /// "set the built-in Shadowbot to 2.30x too") — and Jesse's
    /// Batjet mods, which share the 1989 Batwing's 2.30x default
    /// (build #69, 2026-12-03, Jesse: "Make all my batjet mods
    /// the same scale as the 1989 Batwing"). On top of that,
    /// build #77 (2026-12-03, Jesse: "Make all vehicles a
    /// minimum scale of this ship" — the featured Atlas Gold)
    /// raises any model's default to the floor scale that makes
    /// it at least 6.85 m long in the world (MinEffectiveLengthM):
    /// the default is max(own default, floor scale for the
    /// staged base length). 219 of the 299 roster vehicles are
    /// raised; the Batmobile (9.82 m) and the 1989 Batwing
    /// (13.80 m) are already above the floor and unchanged. A
    /// user-uploaded mod with an explicit mod.json scale is
    /// exempt from the floor — its scale wins. The two used to
    /// share a 2.30x default (2026-12-01, Jesse: "make the
    /// batmobile default scale the one in this screenshot" — the
    /// Model Settings shot showing 2.30x; "The 1989 Batwing
    /// should be the same scale as the 1989 Batmobile"); on
    /// 2026-12-02 Jesse cut the Batmobile's default by 25%
    /// (2.30 x 0.75 = 1.725) while the Batwing stays at 2.30x.
    /// A model with no stored key builds at its default; RESET
    /// deletes the key, so it returns to the model's default,
    /// not to 1.0x. Stored values always win over the default —
    /// a Batmobile already stored at 2.30x is unaffected by the
    /// new default — so build #69 also ships a one-time
    /// migration (ModManager.MigrateBatjetScalesOnce) that deletes
    /// any stored Batjet scale that is not already 2.30x — mod
    /// keys and the built-in Shadowbot's key alike — so the
    /// new default actually applies to Batjets Jesse had already
    /// scaled. After the migration runs once, Jesse can re-scale
    /// any Batjet in Model Settings and it sticks.
    ///
    /// The multiplier applies ON TOP of the staged base size:
    /// SeaQuest at 1.0x is its current 27 m (OBJ vertices x3 in
    /// the tree, spec 27.00 m long); 2.0x makes it 54 m. It is
    /// applied at build time, at the very end, as the vehicle
    /// root's localScale — one place per builder, so it covers
    /// every model the same way: player vehicle, NPCs, hangar
    /// display/parked vehicles and the Model Settings preview all
    /// build through it (BuildVehicle for built-ins,
    /// BuildModVehicle for mods, on top of the mod's own
    /// def.Scale). Because it is the root scale, it scales
    /// consistently: the mesh (Body child), the BoxCollider (spec
    /// dims, local — world size follows), the hardpoint mounts
    /// (Muzzle / SecondaryMounts / turret heads are root children,
    /// so guns, missiles and turrets fire from the hull surface at
    /// any scale), the fly exhaust, dive lights and GroundOffset
    /// (Body localPosition scales with the root, so the lowest
    /// point stays on the ground). Stats, prices and crush depth
    /// are untouched — size only.
    ///
    /// Keys: built-ins "Groundfire.ModelScale.&lt;VehicleId&gt;";
    /// mods "Groundfire.ModelScale.mod:&lt;folder id&gt;" — the mod
    /// folder name is the stable identity (used in the save file),
    /// the same "mod:" key space as VehiclePaintStore.
    /// </summary>
    public static class VehicleScaleStore
    {
        public const float MinScale = 0.25f;
        public const float MaxScale = 4f;
        public const float Step = 0.05f;
        public const float DefaultScale = 1f;

        /// <summary>1989 Batmobile default scale (2026-12-02,
        /// Jesse: −25% from 2.30x = 1.725x). The 1989 Batwing
        /// keeps its own 2.30x default (below) — the two no
        /// longer share a constant.</summary>
        public const float BatmobileDefaultScale = 1.725f;

        /// <summary>1989 Batwing default scale (2026-12-01,
        /// Jesse): builds at 2.30x unless the player stored a
        /// different scale for it.</summary>
        public const float Batwing1989DefaultScale = 2.30f;

        /// <summary>Minimum-size rule (2026-12-03, build #77,
        /// Jesse: "Make all vehicles a minimum scale of this ship"
        /// — the featured Atlas Gold, GoF3: Manticore, in the
        /// Rustport hangar). The reference ship's effective size
        /// (staged base length x its default scale): Atlas Gold is
        /// 6.85 m long at 1.00x, so every vehicle must be at least
        /// 6.85 m long in the world. The floor is an effective
        /// LENGTH, not a scale: a vehicle's default scale is raised
        /// just enough that baseLength x default &gt;= this value
        /// (see FloorScaleForLength). Vehicles already at or above
        /// it keep their scale byte-identical — the Batmobile
        /// (5.69 m x 1.725 = 9.82 m) and the 1989 Batwing
        /// (6.00 m x 2.30 = 13.80 m) are both already above it, so
        /// neither is raised. The reference ship's own scale is
        /// unchanged (its floor scale is exactly 1.00x).</summary>
        public const float MinEffectiveLengthM = 6.85f;

        /// <summary>The reference ship for the minimum-size rule:
        /// Atlas Gold (GoF3: Manticore gunship, terran_003_gold) —
        /// the featured ship in Jesse's 2026-12-03 screenshot.
        /// Its staged base length (6.85 m, the OBJ z-extent, ==
        /// its spec Length) x its 1.00x default is the floor.</summary>
        public const VehicleId ReferenceVehicleId = VehicleId.Gof3Terran003Gold;

        /// <summary>Staged base length (metres) of a built-in
        /// vehicle: the mesh z-extent at 1.00x — which is also the
        /// spec Length and the collider z-size for every
        /// spec-table vehicle (verified: 254 of 289 spec Lengths
        /// equal the staged OBJ z-extent to 0.05 m; the 35 CD2
        /// "mismatches" are the Arwing-unit OBJs, whose Length is
        /// 1994.4448 x BodyScale). The 10 vehicles with no spec
        /// table carry their measured length below (mesh length
        /// for the 7 mesh vehicles, collider z for the 3
        /// primitive-built ones, which have no mesh). Cached —
        /// the spec Get() calls allocate, and GetScale is read on
        /// every menu refresh. Returns 0 when the vehicle has no
        /// known length (unknown id) — the floor then does not
        /// apply, and the plain default stands.</summary>
        private static readonly Dictionary<VehicleId, float> baseLengthCache =
            new Dictionary<VehicleId, float>();

        public static float BaseLengthFor(VehicleId id)
        {
            float cached;
            if (baseLengthCache.TryGetValue(id, out cached))
            {
                return cached;
            }
            float length = MeasureBaseLength(id);
            baseLengthCache[id] = length;
            return length;
        }

        private static float MeasureBaseLength(VehicleId id)
        {
            if (DieCastCatalog.IsDieCast(id)) return 6.85f;
            if (Gof2ShipSpecs.IsImported(id))
            {
                Gof2ShipSpec spec = Gof2ShipSpecs.Get(id);
                if (spec != null) return spec.Length;
            }
            if (Gof3ShipSpecs.IsImported(id))
            {
                Gof3ShipSpec spec = Gof3ShipSpecs.Get(id);
                if (spec != null) return spec.Length;
            }
            if (SubmarineSpecs.IsImported(id))
            {
                SubmarineSpec spec = SubmarineSpecs.Get(id);
                if (spec != null) return spec.Length;
            }
            if (JesseShipSpecs.IsImported(id))
            {
                JesseShipSpec spec = JesseShipSpecs.Get(id);
                if (spec != null) return spec.Length;
            }
            if (CrashDrive2VehicleSpecs.IsImported(id))
            {
                CrashDrive2VehicleSpec spec = CrashDrive2VehicleSpecs.Get(id);
                if (spec != null) return spec.Length;
            }
            if (GarageVehicleSpecs.IsImported(id))
            {
                GarageVehicleSpec spec = GarageVehicleSpecs.Get(id);
                if (spec != null) return spec.Length;
            }
            if (SpaceCommanderVehicleSpecs.IsImported(id))
            {
                SpaceCommanderVehicleSpec spec = SpaceCommanderVehicleSpecs.Get(id);
                if (spec != null) return spec.Length;
            }
            if (Driveships2VehicleSpecs.IsImported(id))
            {
                Driveships2VehicleSpec spec = Driveships2VehicleSpecs.Get(id);
                if (spec != null) return spec.Length;
            }
            // 10 vehicles with no spec table — measured lengths
            // (build #77): mesh vehicles use the OBJ z-extent x
            // the Body scale from their VehicleBuilder block
            // (all OBJs are 1994.4448 units nose-to-tail);
            // primitive-built vehicles have no mesh, so the
            // collider z-size is their length (the same measure
            // the spec tables use — Length == collider z).
            switch (id)
            {
                case VehicleId.Duster: return 4.3f;
                case VehicleId.Bulwark: return 5.9f;
                case VehicleId.Mammoth: return 7.5f;
                case VehicleId.DeLorean: return 4.2f;
                case VehicleId.Batmobile: return 5.69f;
                case VehicleId.Tumbler: return 4.62f;
                case VehicleId.RoboCopCar: return 4.80f;
                // 2026-12-11 build #364: Iron Man staged at the
                // 6.85 m minimum length exactly (builder scale
                // 0.00343454), so no floor raise applies.
                case VehicleId.IronMan: return 6.85f;
                // 2026-12-13 build #382 (v374): Ornithopter
                // staged at 12.00 m (builder scale 0.00601671),
                // above the 6.85 m floor.
                case VehicleId.Ornithopter: return 12.0f;
                // 2026-12-13 build #383 (v375): Ecto-1 staged at
                // the 6.85 m minimum length exactly (real car
                // ~6.4 m, below the Atlas Gold Manticore floor;
                // builder scale 0.00343454), so no floor raise.
                case VehicleId.Ecto1: return 6.85f;
                // 2026-12-14 build #384 (v376): Cybertruck staged
                // at the 6.85 m minimum length exactly (real truck
                // ~5.68 m, below the Atlas Gold Manticore floor;
                // builder scale 0.00343454), so no floor raise.
                case VehicleId.Cybertruck: return 6.85f;
                case VehicleId.MysteryMachine: return 6.85f;
                case VehicleId.JurassicJeep: return 6.85f;
                case VehicleId.JurassicExplorer: return 6.85f;
                case VehicleId.HummerH2Limo: return 10.0f;
                case VehicleId.HummerH2: return 6.85f;
                case VehicleId.CybertruckVariant: return 6.85f;
                case VehicleId.GadgetMobile1: return 6.85f;
                case VehicleId.GadgetMobile2: return 6.85f;
                case VehicleId.AlienFighterID4: return 15.00f;
                // Build #389 (381, Jesse: scale 10x): 300 m disc.
                // Build #390 (382, Jesse: 5x again): 1500 m disc.
                case VehicleId.CityDestroyerID4: return 7500.00f;
                case VehicleId.DuneHarvester: return 36.00f;
                case VehicleId.N8FlyingCar: return 6.85f;
                case VehicleId.MenInBlackFlyingCar: return 6.85f;
                case VehicleId.ArmageddonShuttle: return 30.00f;
                case VehicleId.EnterpriseNCC1701: return 150.00f;
                // Build #402 (Jesse, 2026-12-18: Turtle Van
                // scale -50%): staged base halved to 3.425 m,
                // below the 6.85 m floor — floor-exempt below,
                // Jesse's explicit size wins.
                case VehicleId.TmntTurtleVan: return 3.425f;
                case VehicleId.OptimusPrimeG1: return 16.00f;
                case VehicleId.OptimusPrimeMovie: return 17.50f;
                case VehicleId.BumblebeeClassicCamaro: return 6.85f;
                case VehicleId.BumblebeeModernCamaro: return 6.85f;
                case VehicleId.KnightRiderKitt: return 6.85f;
                case VehicleId.GreenHornetCar: return 6.85f;
                case VehicleId.MadMaxInterceptor: return 6.85f;
                case VehicleId.GeneralLee: return 6.85f;
                case VehicleId.MuttCuttsVan: return 6.85f;
                case VehicleId.LightningMcQueen: return 6.85f;
                case VehicleId.CloudCutter: return 6.85f;
                case VehicleId.OscarMayerWienermobile: return 8.23f;
                case VehicleId.JamesBondLotusEsprit: return 7.45f;
                case VehicleId.JamesBondLotusEspritOriginal: return 7.80f; // incl. added prop tubes
                case VehicleId.GreenRangerCar: return 6.85f;
                case VehicleId.RedRangerCar: return 6.85f;
                case VehicleId.JimHopperPoliceBlazer: return 6.85f;
                case VehicleId.SurferBoyPizzaVan: return 6.85f;
                case VehicleId.MurraysTruck: return 8.5f;
                case VehicleId.BillysBlueCamaro: return 6.85f;
                case VehicleId.BatmanForeverBatmobile: return 6.85f;
                case VehicleId.BatmanAndRobinBatmobile: return 6.85f;
                case VehicleId.ArkhamKnightBatmobile: return 6.85f;
                case VehicleId.BatmanAnimatedSeriesBatmobile: return 6.85f;
                case VehicleId.BatfleckBatmobile: return 6.85f;
                case VehicleId.TNABBatmobile: return 6.85f;
                // Build #445 (v437): X-Wing T-65B 12.50 m
                // (canonical length, Jewel's call) — above
                // the 6.85 m Atlas Gold floor, default 1.0x.
                case VehicleId.XWingT65B: return 12.50f;
                // Build #445 (v437): TIE Fighter 7.20 m long
                // (Jewel's call; 8.00 W x 8.35 H panels) —
                // above the 6.85 m floor, default 1.0x.
                case VehicleId.TieFighter: return 7.20f;
                case VehicleId.VoidDragonBossShip: return 450f; // build #417 Jesse: 5x
                case VehicleId.Batpod: return 2.4f;
                case VehicleId.TumblerRigged: return 6.21f;
                case VehicleId.TumblerTracks: return 4.62f;
                case VehicleId.TumblerCanon: return 4.62f;
                default: return 0f;
            }
        }

        /// <summary>Default scale that makes a vehicle of this
        /// staged base length reach the minimum effective size
        /// (MinEffectiveLengthM): the smallest 0.05 step whose
        /// length x scale is &gt;= the floor, clamped to the
        /// 0.25x–4x range. The 1e-4f epsilon keeps an exact
        /// step boundary (e.g. 6.85 m -&gt; 1.00x, 6.00 m -&gt;
        /// 1.15x) from rounding up a step on float noise. A
        /// base length of 0 (unknown vehicle) returns the plain
        /// 1.00x default — no floor. The smallest staged vehicle
        /// is the Batpod (2.40 m), whose floor scale is 2.90x,
        /// well inside the 4x cap.</summary>
        public static float FloorScaleForLength(float baseLengthMetres)
        {
            if (baseLengthMetres <= 0f)
            {
                return DefaultScale;
            }
            float needed = MinEffectiveLengthM / baseLengthMetres;
            float stepped = Mathf.Ceil(needed / Step - 1e-4f) * Step;
            return Mathf.Clamp(stepped, MinScale, MaxScale);
        }

        /// <summary>Build #402 (Jesse, 2026-12-18): vehicles
        /// Jesse explicitly sized below the 6.85 m minimum —
        /// the TMNT Turtle Van, halved to 3.425 m. Exempt
        /// from the floor in DefaultScaleFor and from the
        /// one-time minimum-scale migration, so neither
        /// raises it back. Model Settings can still rescale
        /// it by hand.</summary>
        public static bool IsMinimumScaleExempt(VehicleId id)
        {
            return id == VehicleId.TmntTurtleVan;
        }

        private const string KeyPrefix = "Groundfire.ModelScale.";

        /// <summary>Default scale for a model: 1.725x for the
        /// 1989 Batmobile, 2.30x for the 1989 Batwing and the
        /// built-in THE BATJET SHADOWBOT (follow-up to #69, Jesse
        /// 2026-12-03), 1.0x for everything else — and never below
        /// the minimum-size floor (build #77): the default is the
        /// larger of the model's own default and the floor scale
        /// for its staged base length, so any vehicle added later
        /// automatically gets at least the Atlas Gold size as soon
        /// as it has a spec Length (or a measured length above).
        /// Vehicles already at or above the floor keep their
        /// default byte-identical (Batmobile 1.725x, Batwing
        /// 2.30x); 219 of the 299 roster vehicles are raised.</summary>
        public static float DefaultScaleFor(VehicleId id)
        {
            float ownDefault;
            if (id == VehicleId.Batmobile) ownDefault = BatmobileDefaultScale;
            else if (id == VehicleId.Batwing1989) ownDefault = Batwing1989DefaultScale;
            else if (id == VehicleId.BatwingShadowbot) ownDefault = Batwing1989DefaultScale;
            else ownDefault = DefaultScale;
            // Build #402 (Jesse, 2026-12-18): the TMNT
            // Turtle Van at half size (3.425 m) is exempt
            // from the minimum-size floor — without this the
            // floor would raise its default to 2.00x and
            // undo Jesse's explicit halving.
            if (IsMinimumScaleExempt(id))
            {
                return ownDefault;
            }
            // 2026-12-03 build #77 (Jesse): minimum-size floor.
            return Mathf.Max(ownDefault, FloorScaleForLength(BaseLengthFor(id)));
        }

        /// <summary>Per-mod scale info for the minimum-size floor
        /// (build #77): a loaded mod's staged base length in
        /// metres (mesh z-extent x def.Scale, measured by
        /// ModManager.LoadModMesh when the mesh first loads) and
        /// whether mod.json specified its own scale. A mod with an
        /// explicit scale is EXEMPT from the floor — the mod's
        /// scale wins (Jesse 2026-12-03: "unless a mod uploaded
        /// by a user specifies otherwise"). Registered per load;
        /// Scan() clears the registry, and the next mesh load
        /// re-registers (the migration flag is per-mod in
        /// PlayerPrefs, so re-registration never re-migrates).</summary>
        private struct ModScaleInfo
        {
            public float BaseLengthMetres;
            public bool HasExplicitScale;
        }

        private static readonly Dictionary<string, ModScaleInfo> modScaleInfo =
            new Dictionary<string, ModScaleInfo>();

        public static void RegisterModBaseLength(string modId, float baseLengthMetres, bool hasExplicitScale)
        {
            if (string.IsNullOrEmpty(modId))
            {
                return;
            }
            ModScaleInfo info;
            info.BaseLengthMetres = baseLengthMetres;
            info.HasExplicitScale = hasExplicitScale;
            modScaleInfo[modId] = info;
        }

        public static void ClearModBaseLengths()
        {
            modScaleInfo.Clear();
        }

        /// <summary>Default scale for a scale key: parses the
        /// VehicleId out of a built-in key ("Groundfire.ModelScale.
        /// Batmobile"); Batjet mod keys ("...mod:&lt;folder&gt;" whose
        /// folder id carries "batjet") default to the 1989
        /// Batwing's 2.30x (build #69); every other mod key and
        /// anything unparseable defaults to 1.0x. The minimum-size
        /// floor (build #77) applies on top for built-ins (via
        /// DefaultScaleFor) and for mods WITHOUT an explicit
        /// mod.json scale (via the registered base length — the
        /// larger of the mod's own default and its floor scale);
        /// a mod WITH an explicit scale is exempt from the floor
        /// and keeps its own default. A mod whose mesh has not
        /// loaded yet has no registered length, so it reads its
        /// plain default until its first build registers it —
        /// the build itself always applies the floor, so a mod
        /// can never build below it.</summary>
        public static float DefaultScaleForKey(string key)
        {
            if (!string.IsNullOrEmpty(key) && key.StartsWith(KeyPrefix))
            {
                string suffix = key.Substring(KeyPrefix.Length);
                if (suffix.StartsWith("mod:"))
                {
                    // 2026-12-03 build #69 (Jesse): Batjet mods
                    // share the 1989 Batwing's 2.30x default.
                    string modId = suffix.Substring(4);
                    float ownDefault = IsBatjetMod(modId, null)
                        ? Batwing1989DefaultScale
                        : DefaultScale;
                    // 2026-12-03 build #77 (Jesse): minimum-size
                    // floor for mods without an explicit scale.
                    ModScaleInfo info;
                    if (modScaleInfo.TryGetValue(modId, out info)
                        && !info.HasExplicitScale
                        && info.BaseLengthMetres > 0f)
                    {
                        return Mathf.Max(ownDefault, FloorScaleForLength(info.BaseLengthMetres));
                    }
                    return ownDefault;
                }
                VehicleId id;
                if (System.Enum.TryParse<VehicleId>(suffix, out id))
                {
                    return DefaultScaleFor(id);
                }
            }
            return DefaultScale;
        }

        /// <summary>True when a mod is one of Jesse's Batjet mods:
        /// its folder id or display name contains "batjet"
        /// (underscores count as spaces, case-insensitive) — the
        /// same token idiom as VehicleExhaustStore's Batwing
        /// tokens. Covers batjet_shadowbot_gf and the Ship Mod
        /// Builder Batjets (batman_forever_batjet,
        /// batman_vs_superman_batjet,
        /// kenner_1990_batjet_dark_knight_collection,
        /// batmans_batjet_toy). Batjet mods default to the 1989
        /// Batwing's 2.30x (build #69, Jesse 2026-12-03).</summary>
        public static bool IsBatjetMod(string id, string name)
        {
            return MatchesBatjetToken(id) || MatchesBatjetToken(name);
        }

        private static bool MatchesBatjetToken(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }
            return text.ToLowerInvariant().Replace('_', ' ').Contains("batjet");
        }

        public static string KeyFor(VehicleId id)
        {
            return KeyPrefix + id.ToString();
        }

        public static string KeyForMod(string modId)
        {
            return KeyPrefix + "mod:" + modId;
        }

        /// <summary>Scale for a model: the stored value when set,
        /// else the model's default (1.725x Batmobile, 2.30x 1989
        /// Batwing and built-in THE BATJET SHADOWBOT, 1.0x
        /// everything else — each raised to the minimum-size
        /// floor scale where the model is below it, build #77).
        /// Always clamped to the 0.25x-4x range.
        /// Stored values always win over the default.</summary>
        public static float GetScale(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return DefaultScale;
            }
            return Mathf.Clamp(PlayerPrefs.GetFloat(key, DefaultScaleForKey(key)), MinScale, MaxScale);
        }

        /// <summary>Scale for a model: the stored value when set,
        /// else the model's default. Always clamped to the 0.25x-4x
        /// range.</summary>
        public static float GetScale(VehicleId id)
        {
            return GetScale(KeyFor(id));
        }

        /// <summary>True when a model has a scale different from
        /// its own default (1.725x Batmobile, 2.30x 1989 Batwing
        /// and built-in THE BATJET SHADOWBOT, 1.0x others).</summary>
        public static bool HasCustomScale(string key)
        {
            return !Mathf.Approximately(GetScale(key), DefaultScaleForKey(key));
        }

        /// <summary>True when a model has a non-default scale.</summary>
        public static bool HasCustomScale(VehicleId id)
        {
            return HasCustomScale(KeyFor(id));
        }

        public static void SetScale(string key, float scale)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }
            scale = Mathf.Clamp(scale, MinScale, MaxScale);
            // Snap to the 0.05 step so the slider and the steppers
            // can never disagree about the stored value.
            scale = Mathf.Round(scale / Step) * Step;
            scale = Mathf.Clamp(scale, MinScale, MaxScale);
            PlayerPrefs.SetFloat(key, scale);
            PlayerPrefs.Save();
        }

        public static void SetScale(VehicleId id, float scale)
        {
            SetScale(KeyFor(id), scale);
        }

        public static void ResetScale(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }

        public static void ResetScale(VehicleId id)
        {
            ResetScale(KeyFor(id));
        }
    }
}
