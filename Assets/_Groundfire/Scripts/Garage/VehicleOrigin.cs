namespace Groundfire
{
    /// <summary>
    /// Short origin tag shown next to each vehicle in the hangar list
    /// (Jesse, 2026-11-30): where the vehicle came from — the game it
    /// was extracted from, the site it was downloaded from, Jesse
    /// himself, or built in-game.
    ///
    /// Derived from data already in the tree, not hand-typed per
    /// vehicle: the VehicleId enum bands encode the game (GoF2 22-80,
    /// GoF1 81-97, Space Commander 99-124, GoF3 125-203, Deep subs
    /// 204-214, GoF1 Zephyr/VolNoor 217-218, SC colour variants
    /// 222-244, Crash Drive 2 261-295, the 20 new submarines
    /// 334-353), and the per-model
    /// authors for the garagevehicles band come from CreditsUI.cs
    /// (verified from each source GLB's own asset.extras). Only the
    /// 20 garagevehicles need explicit entries — everything else
    /// falls out of the bands — plus SeaQuest (221), which falls
    /// through every band and needs its own explicit entry.
    ///
    /// Workit / Orpha: no such vehicles exist — Jesse confirmed
    /// 2026-11-30 those were dictation garbles of the category
    /// wording ("whether it is created by me, or if it came with
    /// the game"), not vehicle names. Nothing is labelled with them.
    /// </summary>
    public static class VehicleOrigin
    {
        /// <summary>
        /// Filter categories for the Vehicles tab (Jesse, 2026-11-30):
        /// let the user view ships by origin instead of scrolling all
        /// 219. One category per origin — each game it came from,
        /// Downloaded (any site it was downloaded from), Made by Jesse,
        /// Built in-game — plus ImportedMods for mod vehicles, which
        /// carry no game origin of their own. Unknown is never a chip:
        /// a vehicle whose tag matches nothing only ever shows under All.
        ///
        /// 2026-12-04 (Jesse, build #94): BatmanVehicles is a
        /// cross-origin category — every Batman vehicle in the game,
        /// built-in or mod, whatever its primary origin is. It
        /// follows the build #64 dual-membership pattern: a Batman
        /// vehicle keeps its primary category AND shows here
        /// (IsInCategory / IsInCategoryForMod), so buying it in one
        /// category owns it in every category it appears in — the
        /// ownership record is per vehicle, not per category.</summary>
        public enum OriginCategory
        {
            All, GoF2, GoF1, SpaceCommander, GoF3Manticore, Deep,
            GoFAlliances, CrashDrive2, Downloaded, MadeByJesse, BuiltInGame,
            ImportedMods, BatmanVehicles, Babylon5, Submarine, Unknown,
            // Build #445 (v437, Jesse: "Star Wars hangar
            // section"): appended after Unknown so no existing
            // value moves; FilterCategories places its chip
            // after Submarine.
            StarWars,
            // Build #445 (v437, Jesse: "Make a Star Trek
            // category in the hangar and copy the Enterprise
            // to it"): appended after StarWars so no existing
            // value moves; FilterCategories places its chip
            // last, after Star Wars.
            StarTrek,
            // 2026-12-24 (Jesse): 250 die-cast cars.
            HotWheels
        }

        /// <summary>Categories shown as filter chips on the Vehicles
        /// tab, in display order. BatmanVehicles sits last (after
        /// ImportedMods) so no existing chip moves; Babylon5 and
        /// Submarine append after it, same rule — no existing chip
        /// ever moves when a cross-origin category is added.</summary>
        public static readonly OriginCategory[] FilterCategories = new OriginCategory[]
        {
            OriginCategory.All, OriginCategory.GoF2, OriginCategory.GoF1,
            OriginCategory.SpaceCommander, OriginCategory.GoF3Manticore,
            OriginCategory.Deep, OriginCategory.GoFAlliances,
            OriginCategory.CrashDrive2, OriginCategory.Downloaded,
            OriginCategory.MadeByJesse,
            OriginCategory.BuiltInGame, OriginCategory.ImportedMods,
            OriginCategory.BatmanVehicles, OriginCategory.Babylon5,
            OriginCategory.Submarine, OriginCategory.StarWars,
            OriginCategory.StarTrek, OriginCategory.HotWheels
        };

        /// <summary>Short chip label for a category. "Space Cmdr" is
        /// the tag's "Space Commander: War and Trade" shortened so the
        /// chip fits — the full title (29 chars) cannot fit a
        /// thumb-sized chip at font 16, so the chip keeps the short
        /// form while the row tag carries the full title.</summary>
        public static string Label(OriginCategory category)
        {
            switch (category)
            {
                case OriginCategory.All: return "All";
                case OriginCategory.GoF2: return "GoF2";
                case OriginCategory.GoF1: return "GoF1";
                case OriginCategory.SpaceCommander: return "Space Cmdr";
                case OriginCategory.GoF3Manticore: return "GoF3";
                case OriginCategory.Deep: return "Deep";
                case OriginCategory.GoFAlliances: return "GoF Alliances";
                case OriginCategory.CrashDrive2: return "Crash Drive 2";
                case OriginCategory.Downloaded: return "Downloaded";
                case OriginCategory.MadeByJesse: return "Made by Jesse";
                case OriginCategory.BuiltInGame: return "Built in-game";
                case OriginCategory.ImportedMods: return "Imported mods";
                case OriginCategory.BatmanVehicles: return "Batman vehicles";
                case OriginCategory.Babylon5: return "Babylon 5";
                case OriginCategory.Submarine: return "Submarine";
                case OriginCategory.StarWars: return "Star Wars";
                case OriginCategory.StarTrek: return "Star Trek";
                case OriginCategory.HotWheels: return "Hot Wheels";
                default: return "Unknown";
            }
        }

        /// <summary>Ownership filter for the Vehicles tab (2026-12-03,
        /// Jesse, build #78): All shows everything; Owned shows only
        /// purchased vehicles; ForSale shows only vehicles still for
        /// sale. A separate dimension from the origin chips — it
        /// composes with them (Owned + GoF2 = owned GoF2 only).
        /// Build #433 (Jesse): Docked — the Docked Vehicles
        /// category, vehicles left docked at this hangar. Appended
        /// last so no existing value moves. Vehicles tab only: the
        /// weapons/equip/commodities/wingmen rows never offer it.</summary>
        public enum OwnershipFilter
        {
            All, Owned, ForSale, Docked
        }

        /// <summary>Short chip label for an ownership filter. "All
        /// vehicles" (not "All") so the ownership row's reset chip
        /// cannot be confused with the origin row's "All" chip sitting
        /// directly above it.</summary>
        public static string OwnershipLabel(OwnershipFilter filter)
        {
            switch (filter)
            {
                case OwnershipFilter.Owned: return "Owned";
                case OwnershipFilter.ForSale: return "For Sale";
                case OwnershipFilter.Docked: return "Docked Vehicles";
                default: return "All vehicles";
            }
        }

        /// <summary>Whether a vehicle with this owned state shows
        /// under an ownership filter. The caller passes the LIVE
        /// ownership (GarageUI.IsOwned / ModManager.IsOwned), so a
        /// sold vehicle leaves Owned and a bought one joins it with
        /// no stored filter state anywhere.</summary>
        public static bool PassesOwnership(bool owned, OwnershipFilter filter)
        {
            switch (filter)
            {
                case OwnershipFilter.Owned: return owned;
                case OwnershipFilter.ForSale: return !owned;
                // Build #433: a docked vehicle is always owned;
                // GarageUI narrows this to docked at THIS hangar
                // (PassesVehicleOwnership), which this bool-only
                // check cannot see.
                case OwnershipFilter.Docked: return owned;
                default: return true;
            }
        }

        /// <summary>Filter category for a built-in vehicle, mapped from
        /// its own origin tag (ForVehicle) — one source of truth, not a
        /// second list. A tag this mapping does not know falls to
        /// Unknown, so the vehicle only ever shows under All rather
        /// than under a wrong category.</summary>
        public static OriginCategory CategoryFor(VehicleId id)
        {
            if (DieCastCatalog.IsDieCast(id)) return OriginCategory.HotWheels;
            string tag = ForVehicle(id);
            switch (tag)
            {
                case "GoF2": return OriginCategory.GoF2;
                case "GoF1": return OriginCategory.GoF1;
                case "Space Commander: War and Trade": return OriginCategory.SpaceCommander;
                case "GoF3: Manticore": return OriginCategory.GoF3Manticore;
                case "Deep": return OriginCategory.Deep;
                case "GoF Alliances": return OriginCategory.GoFAlliances;
                case "Crash Drive 2": return OriginCategory.CrashDrive2;
                case "Made by Jesse": return OriginCategory.MadeByJesse;
                case "Supplied by Jesse": return OriginCategory.Downloaded;
                case "Built in-game": return OriginCategory.BuiltInGame;
                default:
                    break;
            }
            // Downloaded online — any download site, not just Sketchfab.
            // "seaQuest DSV —" is the VAULT renders page tag (ForVehicle:
            // SeaQuest) — same shape as the site — author tags above.
            // 2026-12-08: the 20 new submarines add five more sites
            // (NASA 3D Resources, OpenGameArt, BlenderKit, Poly Pizza,
            // Thingiverse) — same "site — author" tag shape.
            if (tag.StartsWith("Downloaded —")
                || tag.StartsWith("Sketchfab —") || tag.StartsWith("3DAssets.dev —")
                || tag.StartsWith("seaQuest DSV —")
                || tag.StartsWith("NASA 3D Resources —")
                || tag.StartsWith("OpenGameArt —")
                || tag.StartsWith("BlenderKit —")
                || tag.StartsWith("Poly Pizza —")
                || tag.StartsWith("Thingiverse —"))
            {
                return OriginCategory.Downloaded;
            }
            return OriginCategory.Unknown;
        }

        /// <summary>Whether a built-in vehicle shows under a filter
        /// category. Normally this is just CategoryFor(id) ==
        /// category, but two vehicles belong to two categories
        /// (2026-12-03 build #64, Jesse): the Void Carrier V2
        /// (primary GoF Alliances, from the "0_GOF ALLIANCES"
        /// community archive) also shows under Made by Jesse, and
        /// the Void Command Ship (primary Made by Jesse, Jesse's
        /// own ship) also shows under GoF Alliances. Every other
        /// vehicle has exactly one category. "All" is handled by
        /// the callers, not here — this answers only "does this
        /// vehicle belong to this one chip". The row tag
        /// (ForVehicle) still shows each vehicle's primary origin
        /// only; the dual membership is a filter behaviour, not a
        /// second origin.
        ///
        /// 2026-12-04 (Jesse, build #94): BatmanVehicles is a
        /// cross-origin category on the same pattern — every
        /// Batman built-in (IsBatmanVehicle) shows here AND under
        /// its primary category (Downloaded for the Sketchfab
        /// Batmobile/Tumblers/Batpod, Made by Jesse for the
        /// Batwings).
        ///
        /// 2026-12-08 (Jesse): Submarine is a cross-origin category
        /// on the same pattern — all 32 submarines show here AND
        /// under their primary category (Deep for the 11 Deep subs
        /// + SeaQuest, Downloaded for the 20 new submarines,
        /// enums 334..353). IsSubmarine is the roster.</summary>
        public static bool IsInCategory(VehicleId id, OriginCategory category)
        {
            if (CategoryFor(id) == category) return true;
            if (category == OriginCategory.MadeByJesse && id == VehicleId.VoidCarrierV2) return true;
            if (category == OriginCategory.GoFAlliances && id == VehicleId.VoidCommandShip) return true;
            if (category == OriginCategory.BatmanVehicles && IsBatmanVehicle(id)) return true;
            if (category == OriginCategory.Babylon5 && IsBabylon5Vehicle(id)) return true;
            if (category == OriginCategory.Submarine && IsSubmarine(id)) return true;
            if (category == OriginCategory.StarWars && IsStarWarsVehicle(id)) return true;
            if (category == OriginCategory.StarTrek && IsStarTrekVehicle(id)) return true;
            if (category == OriginCategory.HotWheels && DieCastCatalog.IsDieCast(id)) return true;
            // 2026-12-24 (Jesse): die-cast cars also in Made by Jesse.
            if (category == OriginCategory.MadeByJesse && DieCastCatalog.IsDieCast(id)) return true;
            return false;
        }

        /// <summary>Whether a built-in vehicle is a Star Trek
        /// vehicle (2026-12-20, Jesse, build #445: "Make a Star
        /// Trek category in the hangar and copy the Enterprise
        /// to it"): the U.S.S. Enterprise NCC-1701. Explicit
        /// enum set, not name matching — the roster is
        /// authoritative and a display-name change must not
        /// move a vehicle in or out of the section.
        /// Cross-origin category on the Batman/Babylon 5/
        /// Star Wars dual-membership pattern: the Enterprise
        /// keeps its primary category (Made by Jesse) AND
        /// shows under Star Trek (IsInCategory) — copied to
        /// the section, not moved; credits, music and garage
        /// stock unchanged. Future Star Trek built-ins join
        /// by adding their id here.</summary>
        public static bool IsStarTrekVehicle(VehicleId id)
        {
            switch (id)
            {
                case VehicleId.EnterpriseNCC1701:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Whether a built-in vehicle is a Star Wars
        /// vehicle (2026-12-20, Jesse, build #445: "Star Wars
        /// hangar section"): the X-Wing T-65B. Explicit enum
        /// set, not name matching — the roster is authoritative
        /// and a display-name change must not move a vehicle in
        /// or out of the section. Cross-origin category on the
        /// Batman/Babylon 5 dual-membership pattern: the X-Wing
        /// keeps its primary category (Downloaded, Sketchfab —
        /// Blue-Six6) AND shows under Star Wars (IsInCategory).
        /// Future Star Wars built-ins join by adding their id
        /// here.</summary>
        public static bool IsStarWarsVehicle(VehicleId id)
        {
            switch (id)
            {
                case VehicleId.XWingT65B:
                case VehicleId.TieFighter:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Whether a built-in vehicle is a Batman vehicle
        /// (2026-12-04, Jesse, build #94): the 22 built-ins — the
        /// Sketchfab Batmobile, Batpod and four Tumblers, the ten
        /// Batwings Jesse built (246–255), and the six Batmobiles
        /// Jesse supplied 2026-12-29 (656–661: Forever, Batman
        /// and Robin, Arkham Knight, Animated Series, Batfleck,
        /// TNAB). Verified 2026-12-30 (v646): every Batmobile,
        /// Batwing, Batpod and Tumbler enum is a member, and the
        /// name catch below auto-joins future ones. Explicit enum set,
        /// not name matching: the roster is authoritative and a
        /// display-name change must not move a vehicle in or out
        /// of the category. The DeLorean is NOT here (not a Batman
        /// vehicle), nor are InnerspaceXForm, StarFury, ShadowShip
        /// or the Void ships (the other 246–260 built-ins).</summary>
        public static bool IsBatmanVehicle(VehicleId id)
        {
            // Standing rule (Jesse, 2026-12-29): ALL Batmobiles go
            // in the Batman hangar category. Name catch so a future
            // Batmobile/Batwing/Batpod/Tumbler joins automatically
            // even if this roster is not updated with it.
            string enumName = id.ToString();
            if (enumName.IndexOf("Batmobile", System.StringComparison.OrdinalIgnoreCase) >= 0
                || enumName.IndexOf("Batwing", System.StringComparison.OrdinalIgnoreCase) >= 0
                || enumName.IndexOf("Batpod", System.StringComparison.OrdinalIgnoreCase) >= 0
                || enumName.IndexOf("Batjet", System.StringComparison.OrdinalIgnoreCase) >= 0
                || enumName.IndexOf("Batplane", System.StringComparison.OrdinalIgnoreCase) >= 0
                || enumName.IndexOf("Tumbler", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            switch (id)
            {
                case VehicleId.Batmobile:
                case VehicleId.BatwingFlash:
                case VehicleId.BatwingArkhamAsylum:
                case VehicleId.BatwingBatplane1985:
                case VehicleId.BatwingShadowbot:
                case VehicleId.BatwingTAS:
                case VehicleId.BatwingForever:
                case VehicleId.BatwingJLCrisis:
                case VehicleId.BatwingTDKR:
                case VehicleId.BatwingArkhamKnight:
                case VehicleId.Batwing1989:
                case VehicleId.Tumbler:
                case VehicleId.Batpod:
                case VehicleId.TumblerRigged:
                case VehicleId.TumblerTracks:
                case VehicleId.TumblerCanon:
                case VehicleId.BatmanForeverBatmobile:
                case VehicleId.BatmanAndRobinBatmobile:
                case VehicleId.ArkhamKnightBatmobile:
                case VehicleId.BatmanAnimatedSeriesBatmobile:
                case VehicleId.BatfleckBatmobile:
                case VehicleId.TNABBatmobile:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Whether a built-in vehicle is a Babylon 5 ship
        /// (2026-12-08, Jesse, build #267): all 35 — the 33 new
        /// ships (enums 301..333) plus StarFury (257) and
        /// ShadowShip (258), already in the tree. Explicit enum
        /// set, not name matching: the roster is authoritative
        /// and a display-name change must not move a vehicle in
        /// or out of the category. Follows the build #64/#94
        /// dual-membership pattern: a B5 ship keeps its primary
        /// category ("Made by Jesse") AND shows under Babylon 5
        /// (IsInCategory).</summary>
        public static bool IsBabylon5Vehicle(VehicleId id)
        {
            switch (id)
            {
                case VehicleId.StarFury:
                case VehicleId.ShadowShip:
                case VehicleId.BlueStarScout:
                case VehicleId.NarnFrazi:
                case VehicleId.MinbariNial:
                case VehicleId.ShadowVessel:
                case VehicleId.MinbariSharlin:
                case VehicleId.VorlonTransport:
                case VehicleId.VorlonDreadnaught:
                case VehicleId.VorlonPlanetKiller:
                case VehicleId.NarnBinTak:
                case VehicleId.Zephyr109:
                case VehicleId.Liandra:
                case VehicleId.VorlonLightning:
                case VehicleId.Whitestar:
                case VehicleId.CentauriSentri:
                case VehicleId.Excalibur:
                case VehicleId.SoulHunter:
                case VehicleId.AuroraStarfury:
                case VehicleId.BadgerStarfury:
                case VehicleId.ThunderboltStarfury:
                case VehicleId.DraziSunHawk:
                case VehicleId.VreeXorr:
                case VehicleId.AuroraStarfuryV2:
                case VehicleId.TestStarFury:
                case VehicleId.DilgarCruiser:
                case VehicleId.StribeCruiser:
                case VehicleId.TechnomageShip:
                case VehicleId.Lintira:
                case VehicleId.MinbariGlider:
                case VehicleId.GQuan:
                case VehicleId.TLoth:
                case VehicleId.Spitfire:
                case VehicleId.ShadowScout:
                case VehicleId.Tinashi:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Whether a built-in vehicle is a submarine
        /// (2026-12-08, Jesse): all 32 — the 11 Deep subs (enums
        /// 204..214), SeaQuest (221), and the 20 new submarines
        /// (enums 334..353: 10 realistic + 10 sci-fi). Explicit
        /// enum set, not name matching: the roster is authoritative
        /// and a display-name change must not move a vehicle in or
        /// out of the category. Follows the build #64/#94
        /// dual-membership pattern: a submarine keeps its primary
        /// category (Deep for the 11 + SeaQuest, Downloaded for
        /// the 20 new ones) AND shows under Submarine
        /// (IsInCategory).</summary>
        public static bool IsSubmarine(VehicleId id)
        {
            switch (id)
            {
                case VehicleId.SubIno:
                case VehicleId.SubOkeanos:
                case VehicleId.SubTriops:
                case VehicleId.SubDagon:
                case VehicleId.SubDerketo:
                case VehicleId.SubNymphe:
                case VehicleId.SubTitan:
                case VehicleId.SubHyperion:
                case VehicleId.SubPontos:
                case VehicleId.SubLir:
                case VehicleId.SubAquarius:
                case VehicleId.SeaQuest:
                case VehicleId.SubBenFranklin:
                case VehicleId.SubLowPoly:
                case VehicleId.SubBallistic:
                case VehicleId.SubType214:
                case VehicleId.SubKSSIII:
                case VehicleId.SubType209:
                case VehicleId.SubPoly1:
                case VehicleId.SubPoly2:
                case VehicleId.SubPoly3:
                case VehicleId.SubYellowSubmersible:
                case VehicleId.SubAtlanticExplorer:
                case VehicleId.SubTitanSub:
                case VehicleId.SubSciFi:
                case VehicleId.SubConcept:
                case VehicleId.SubSword:
                case VehicleId.SubSpiritWalk:
                case VehicleId.SubUlysses:
                case VehicleId.SubUlyssesMiller:
                case VehicleId.SubNautilus:
                case VehicleId.SubCyclops:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Whether a mod vehicle shows under a filter
        /// category (2026-12-04, Jesse, build #94). Mods carry no
        /// game origin, so every mod shows under ImportedMods; a
        /// Batman mod (IsBatmanMod) ALSO shows under BatmanVehicles.
        /// "All" is handled by the callers, not here — same
        /// convention as IsInCategory.</summary>
        public static bool IsInCategoryForMod(ModVehicleDef def, OriginCategory category)
        {
            if (category == OriginCategory.ImportedMods) return true;
            if (category == OriginCategory.BatmanVehicles) return IsBatmanMod(def);
            if (category == OriginCategory.Babylon5) return IsBabylon5Mod(def);
            if (category == OriginCategory.StarWars) return IsStarWarsMod(def);
            if (category == OriginCategory.StarTrek) return IsStarTrekMod(def);
            return false;
        }

        /// <summary>Whole-word Babylon 5 tokens matched against
        /// a mod's id and name (build #445, Jesse: "Add a
        /// Babylon 5 section in the hangar and add all of my
        /// Babylon 5 ships to it"; same pattern as
        /// IsStarWarsMod): the built-in section/roster already
        /// exists (build #267, all 35 ships dual-listed with
        /// Made by Jesse), but a Babylon 5 mod never joined
        /// it — now it shows under Babylon 5 AND
        /// ImportedMods. Tokens are B5-specific whole words
        /// (no bare "shadow", so GoF3 greyshadow mods and
        /// the like never match).</summary>
        private static readonly string[] Babylon5ModTokens = new string[]
        {
            "babylon5", "babylon", "starfury", "whitestar",
            "vorlon", "minbari", "narn", "centauri", "drazi",
            "vree", "dilgar", "technomage", "gquan", "tloth",
            "bintak", "sharlin", "nial", "frazi", "sentri",
            "sunhawk", "xorr", "stribe", "lintira", "tinashi"
        };

        public static bool IsBabylon5Mod(ModVehicleDef def)
        {
            if (def == null) return false;
            string text = ((def.Id ?? "") + " " + (def.Name ?? "")).ToLowerInvariant();
            text = text.Replace('_', ' ').Replace('-', ' ').Replace('.', ' ')
                .Replace('/', ' ').Replace('\\', ' ');
            if (text.Contains("babylon 5") || text.Contains("white star")
                || text.Contains("star fury")
                || text.Contains("shadow ship")
                || text.Contains("shadow vessel")
                || text.Contains("shadow scout")) return true;
            string[] words = text.Split(new char[] { ' ' },
                System.StringSplitOptions.RemoveEmptyEntries);
            foreach (string word in words)
            {
                foreach (string token in Babylon5ModTokens)
                {
                    if (word == token) return true;
                }
            }
            return false;
        }

        /// <summary>Whole-word Star Trek tokens matched against
        /// a mod's id and name (build #445, Jesse's Star Trek
        /// hangar category; same pattern as IsStarWarsMod): a
        /// future Star Trek mod joins the section with no code
        /// change, and still shows under ImportedMods.</summary>
        private static readonly string[] StarTrekModTokens = new string[]
        {
            "startrek", "enterprise", "ncc1701", "starfleet",
            "klingon", "romulan"
        };

        public static bool IsStarTrekMod(ModVehicleDef def)
        {
            if (def == null) return false;
            string text = ((def.Id ?? "") + " " + (def.Name ?? "")).ToLowerInvariant();
            text = text.Replace('_', ' ').Replace('-', ' ').Replace('.', ' ')
                .Replace('/', ' ').Replace('\\', ' ');
            if (text.Contains("star trek")
                || text.Contains("uss enterprise")) return true;
            string[] words = text.Split(new char[] { ' ' },
                System.StringSplitOptions.RemoveEmptyEntries);
            foreach (string word in words)
            {
                foreach (string token in StarTrekModTokens)
                {
                    if (word == token) return true;
                }
            }
            return false;
        }

        /// <summary>Whole-word Star Wars tokens matched against
        /// a mod's id and name (build #445, Jesse's Star Wars
        /// hangar section; same pattern as IsBatmanMod): a
        /// future Star Wars mod joins the section with no code
        /// change, and still shows under ImportedMods.</summary>
        private static readonly string[] StarWarsModTokens = new string[]
        {
            "xwing", "tiefighter", "millenniumfalcon", "starwars"
        };

        public static bool IsStarWarsMod(ModVehicleDef def)
        {
            if (def == null) return false;
            string text = ((def.Id ?? "") + " " + (def.Name ?? "")).ToLowerInvariant();
            text = text.Replace('_', ' ').Replace('-', ' ').Replace('.', ' ')
                .Replace('/', ' ').Replace('\\', ' ');
            if (text.Contains("star wars") || text.Contains("x wing")
                || text.Contains("tie fighter")
                || text.Contains("millennium falcon")) return true;
            string[] words = text.Split(new char[] { ' ' },
                System.StringSplitOptions.RemoveEmptyEntries);
            foreach (string word in words)
            {
                foreach (string token in StarWarsModTokens)
                {
                    if (word == token) return true;
                }
            }
            return false;
        }

        /// <summary>Whole-word Batman tokens matched against a mod's
        /// id and name (2026-12-04, Jesse, build #94). Mods are
        /// scanned from the device Mods folder at runtime, so the
        /// membership has to be detected from the def, not from a
        /// hard-coded id list — a future Batman mod joins the
        /// category with no code change. Whole words only, so
        /// "combat" and "battle" never match; the "dark knight"
        /// phrase covers ids like kenner_1990_batjet_dark_knight_
        /// collection. Covers all 14 known Batman mods: the 10
        /// Remake-pack ids (arkham_asylum_batwing_gf, arkham_knight_
        /// batwing_gf, batjet_shadowbot_gf, batplane_1985_gf,
        /// batwing_1989_gf, flash_batwing_gf, forever_batwing_gf,
        /// jl_crisis_batwing_gf, tas_batwing_gf, tdkr_the_bat_gf)
        /// and the 4 Batjet mods (batman_forever_batjet, batman_vs_
        /// superman_batjet, kenner_1990_batjet_dark_knight_
        /// collection, batmans_batjet_toy).</summary>
        private static readonly string[] BatmanModTokens = new string[]
        {
            "batman", "batwing", "batjet", "batmobile", "batpod",
            "tumbler", "tdkr", "batplane"
        };

        public static bool IsBatmanMod(ModVehicleDef def)
        {
            if (def == null) return false;
            string text = ((def.Id ?? "") + " " + (def.Name ?? "")).ToLowerInvariant();
            // Normalise separators so "dark_knight" reads as the
            // phrase and every token is a whole word.
            text = text.Replace('_', ' ').Replace('-', ' ').Replace('.', ' ')
                .Replace('/', ' ').Replace('\\', ' ');
            if (text.Contains("dark knight")) return true;
            // v646 (Jesse, 2026-12-30): all Batmobiles show in
            // the Batman category — long tokens match as
            // substrings too, so a mod id/name like
            // "batmobile1989" or "1989batmobile" (no separator
            // for the whole-word check) still joins. Short
            // tokens (batman/tdkr) stay whole-word below.
            if (text.Contains("batmobile") || text.Contains("batwing")
                || text.Contains("batjet") || text.Contains("batpod")
                || text.Contains("batplane") || text.Contains("tumbler"))
                return true;
            string[] words = text.Split(new char[] { ' ' },
                System.StringSplitOptions.RemoveEmptyEntries);
            foreach (string word in words)
            {
                foreach (string token in BatmanModTokens)
                {
                    if (word == token) return true;
                }
            }
            return false;
        }

        /// <summary>Filter category for a mod vehicle: mods carry no
        /// game origin, so they are their own category (both the .aem
        /// GoF2-mesh imports and the plain imports).</summary>
        public static OriginCategory CategoryForMod(ModVehicleDef def)
        {
            return OriginCategory.ImportedMods;
        }

        /// <summary>Short origin tag for a built-in vehicle, e.g.
        /// "GoF2", "Space Commander: War and Trade", "Sketchfab — kulonee",
        /// "Made by Jesse", "Built in-game". Never null.</summary>
        public static string ForVehicle(VehicleId id)
        {
            switch (id)
            {
                // Built in-game (CreditsUI: "Duster / Bulwark /
                // Mammoth", "Built in-game", "No external asset").
                case VehicleId.Duster:
                case VehicleId.Bulwark:
                case VehicleId.Mammoth:
                    return "Built in-game";

                // Sketchfab downloads — author per CreditsUI.cs,
                // verified from each source GLB's own asset.extras.
                case VehicleId.DeLorean: return "Sketchfab — VTX";
                case VehicleId.Batmobile: return "Sketchfab — kulonee";
                // 2026-12-02 build #51: Dark Knight Tumbler — Sketchfab
                // "Batmobile-The Dark Knight Tumbler" by Gravity Jack
                // (CC-BY-4.0, CreditsUI). The "Sketchfab —" prefix is
                // what CategoryFor keys the Downloaded chip on.
                case VehicleId.Tumbler: return "Sketchfab — Gravity Jack";
                // 2026-12-13 build #382 (v374): Atreides
                // Ornithopter — Sketchfab by narchl (CC-BY-4.0,
                // CreditsUI). Downloaded category.
                case VehicleId.Ornithopter: return "Sketchfab — narchl";
                // 2026-12-13 build #383 (v375): Ghostbusters
                // Ecto-1 — Sketchfab by -X-ScornGames
                // (CC-BY-4.0, CreditsUI). Downloaded category.
                case VehicleId.Ecto1: return "Sketchfab — -X-ScornGames";
                // 2026-12-14 build #384 (v376): Cybertruck —
                // Sketchfab by sumitsvlv (CC-BY-4.0, CreditsUI).
                // Downloaded category.
                case VehicleId.Cybertruck: return "Sketchfab — sumitsvlv";
                case VehicleId.MysteryMachine: return "Sketchfab — zairiq-zairiq-123-pixar-cars-bfdi";
                case VehicleId.JurassicJeep: return "Sketchfab — Zorg_Sinister";
                case VehicleId.JurassicExplorer: return "Sketchfab — Zorg_Sinister";
                case VehicleId.HummerH2Limo: return "Sketchfab — maregajavier";
                case VehicleId.HummerH2: return "Sketchfab — zairiq-zairiq-123-pixar-cars-bfdi";
                case VehicleId.CybertruckVariant: return "Sketchfab — sumitsvlv";
                case VehicleId.GadgetMobile1: return "Sketchfab — Snowy1225";
                case VehicleId.GadgetMobile2: return "Sketchfab — Snowy1225";
                // 2026-12-15 (Jesse): alien fighter, City Destroyer
                // and Dune Harvester are made by him — Made by
                // Jesse category, not Downloaded.
                case VehicleId.AlienFighterID4: return "Made by Jesse";
                case VehicleId.CityDestroyerID4: return "Made by Jesse";
                case VehicleId.DuneHarvester: return "Made by Jesse";
                case VehicleId.N8FlyingCar: return "Sketchfab — NIXO";
                case VehicleId.MenInBlackFlyingCar: return "Made by Jesse";
                case VehicleId.ArmageddonShuttle: return "Made by Jesse";
                case VehicleId.EnterpriseNCC1701: return "Made by Jesse";
                case VehicleId.TmntTurtleVan: return "Sketchfab — Tigerar1";
                case VehicleId.OptimusPrimeG1: return "Made by Jesse";
                case VehicleId.OptimusPrimeMovie: return "Made by Jesse";
                case VehicleId.BumblebeeClassicCamaro: return "Made by Jesse";
                case VehicleId.BumblebeeModernCamaro: return "Made by Jesse";
                case VehicleId.KnightRiderKitt: return "Made by Jesse";
                case VehicleId.GreenHornetCar: return "Made by Jesse";
                case VehicleId.MadMaxInterceptor: return "Made by Jesse";
                case VehicleId.GeneralLee: return "Made by Jesse";
                case VehicleId.MuttCuttsVan: return "Made by Jesse";
                case VehicleId.LightningMcQueen: return "Made by Jesse";
                case VehicleId.CloudCutter: return "Made by Jesse";
                case VehicleId.OscarMayerWienermobile: return "Made by Jesse";
                case VehicleId.JamesBondLotusEsprit: return "Made by Jesse";
                case VehicleId.JamesBondLotusEspritOriginal: return "Made by Jesse";
                case VehicleId.GreenRangerCar: return "Made by Jesse";
                case VehicleId.RedRangerCar: return "Made by Jesse";
                case VehicleId.JimHopperPoliceBlazer: return "Made by Jesse";
                case VehicleId.SurferBoyPizzaVan: return "Made by Jesse";
                case VehicleId.MurraysTruck: return "Made by Jesse";
                case VehicleId.BillysBlueCamaro: return "Made by Jesse";
                case VehicleId.VoidDragonBossShip: return "Made by Jesse";
                // 2026-12-20 build #445 (v437): Low Poly
                // X-Wing (T-65B) by Blue-Six6 — Downloaded
                // primary category, plus the Star Wars
                // section (IsStarWarsVehicle).
                case VehicleId.XWingT65B: return "Sketchfab — Blue-Six6";
                // 2026-12-20 build #445 (v437): HD TIE
                // Fighter by Scheissgeist (as named by Jesse;
                // no source in the GLB) — Downloaded primary
                // category, plus the Star Wars section.
                case VehicleId.TieFighter: return "Downloaded — Scheissgeist";
                // 2026-12-02 build #53: Batpod — Sketchfab "Batpod -
                // Batman" by unleasharun (CC-BY-4.0, CreditsUI).
                case VehicleId.Batpod: return "Sketchfab — unleasharun";
                // 2026-12-15 audit: 1989 Batwing model by
                // perceval-66 (Sketchfab CC BY 4.0, CreditsUI);
                // Groundfire mod by Jesse. Downloaded category
                // (still under Batman vehicles).
                case VehicleId.Batwing1989: return "Sketchfab — perceval-66";
                // 2026-12-02 build #54: second Tumbler — Sketchfab
                // "The Tumbler - Textured and Rigged" by Light.k
                // (CC-BY-4.0, CreditsUI).
                case VehicleId.TumblerRigged: return "Sketchfab — Light.k";
                // 2026-12-03 build #55: third Tumbler — Sketchfab
                // "Tumbler + Tank Tracks" by S.York-Designs (CC
                // Attribution, CreditsUI).
                case VehicleId.TumblerTracks: return "Sketchfab — S.York-Designs";
                // 2026-12-03 build #56: fourth Tumbler — Sketchfab
                // "Tumbler + Canon" by S.York-Designs (CC
                // Attribution, CreditsUI).
                case VehicleId.TumblerCanon: return "Sketchfab — S.York-Designs";
                case VehicleId.Nemesis: return "Sketchfab — Swiss_Fox";
                case VehicleId.TerzoMillennio: return "Sketchfab — SDC Performance";
                case VehicleId.MercHovercar: return "Sketchfab — Karol Miklas";
                case VehicleId.CyberpunkHovercar: return "Sketchfab — Karol Miklas";
                case VehicleId.FlyingCar: return "Sketchfab — skartemka; updated by Jesse";
                case VehicleId.SciFiCar: return "Sketchfab — Scarecrow_original";
                case VehicleId.TronCitizenCar: return "Sketchfab — jimy-byerley";
                case VehicleId.RetroCar: return "Sketchfab — ErhensPrototype";
                case VehicleId.FutureCar: return "Sketchfab — Saqib.8031";
                case VehicleId.Whaler: return "Sketchfab — Smileyhisart";
                // The two Cyberpunk Cars: Mert Tetik's GLB
                // (cyberpunk_car_92_df7b.glb) is the neon one,
                // rustard's (cyberpunk_car__1__96_0on3.glb) carries
                // Black + red materials — the Black/Red one.
                case VehicleId.CyberpunkCar: return "Sketchfab — Mert Tetik";
                case VehicleId.Corvette: return "Sketchfab — kytyji";
                case VehicleId.MuscleCar: return "Sketchfab — Jungle Jim";
                case VehicleId.PoliceCar: return "Sketchfab — Sea Land Air";
                case VehicleId.CyberpunkCar2: return "Sketchfab — rustard";

                // SeaQuest (221) — the seaQuest DSV submarine, from
                // The seaQuest DSV VAULT renders page (CreditsUI:
                // authors Josh Hooker (basic shapes) and Chris Kuhn
                // (tail fins, EVA doors, missile hatches, windows,
                // detailing); the page publishes no license, so none
                // is claimed). It falls through every enum band (not
                // Deep 204–214, not Zephyr/VolNoor 217–218, not the
                // SC variants 222–244), so it needs an explicit entry
                // or it reads "Origin unknown" and only ever shows
                // under All. Tag keeps the short form that fits the
                // garage row (the full source + link live in
                // CreditsUI); the " — Hooker / Kuhn" suffix is what
                // CategoryFor's download-site prefix check keys on.
                case VehicleId.SeaQuest: return "seaQuest DSV — Hooker / Kuhn";

                // 2026-12-08: 20 new submarines (enums 334..353) —
                // downloaded models; the site + author tag is what
                // CategoryFor keys the Downloaded chip on (see the
                // prefix check there). Authors / licenses / source
                // links live in CreditsUI.cs.
                case VehicleId.SubBenFranklin: return "NASA 3D Resources — NASA / Christopher R. Meaney";
                case VehicleId.SubLowPoly: return "OpenGameArt — Rudy Phelippeau";
                case VehicleId.SubBallistic: return "OpenGameArt — Sketlux";
                case VehicleId.SubType214: return "BlenderKit — utopiachoi";
                case VehicleId.SubKSSIII: return "BlenderKit — utopiachoi";
                case VehicleId.SubType209: return "BlenderKit — utopiachoi";
                case VehicleId.SubPoly1: return "Poly Pizza — Poly by Google";
                case VehicleId.SubPoly2: return "Poly Pizza — Poly by Google";
                case VehicleId.SubPoly3: return "Poly Pizza — Poly by Google";
                case VehicleId.SubYellowSubmersible: return "OpenGameArt — weirdybeardyman";
                case VehicleId.SubAtlanticExplorer: return "Sketchfab — JosephWPugsley";
                case VehicleId.SubTitanSub: return "NASA 3D Resources — NASA";
                case VehicleId.SubSciFi: return "BlenderKit — Avishka Induwara";
                case VehicleId.SubConcept: return "BlenderKit — vova12zx";
                case VehicleId.SubSword: return "BlenderKit — Branislav Kubečka";
                case VehicleId.SubSpiritWalk: return "OpenGameArt — nosycat";
                case VehicleId.SubUlysses: return "Thingiverse — WEDimagineer";
                case VehicleId.SubUlyssesMiller: return "Thingiverse — WEDimagineer";
                case VehicleId.SubNautilus: return "Thingiverse — mactiti";
                case VehicleId.SubCyclops: return "Thingiverse — T_Zero_Systems";

                // Warthog (20) and CyberpunkTruck (21) are reserved
                // only as comments in Core/Enums.cs — they are NOT
                // enum members (their Sketchfab GLBs never landed),
                // so they cannot be referenced here. If they ever
                // land: Warthog → "Sketchfab — McCarthy3D",
                // CyberpunkTruck → "Sketchfab — Sweet".

                // Jesse's own models (CreditsUI: author Jesse).
                case VehicleId.MagicSchoolBus:
                case VehicleId.MagicSchoolBusNormal:
                    return "Made by Jesse";

                // Jesse's own ships (2026-12-01): the 12 website/pCloud
                // mod vehicles + the 3 Discord ships, now built-ins
                // (enums 246..260). CreditsUI: author Jesse.
                case VehicleId.BatwingFlash:
                case VehicleId.BatwingArkhamAsylum:
                case VehicleId.BatwingBatplane1985:
                case VehicleId.BatwingShadowbot:
                case VehicleId.BatwingTAS:
                case VehicleId.BatwingForever:
                case VehicleId.BatwingJLCrisis:
                case VehicleId.BatwingTDKR:
                case VehicleId.BatwingArkhamKnight:
                case VehicleId.InnerspaceXForm:
                case VehicleId.StarFury:
                case VehicleId.ShadowShip:
                case VehicleId.VoidNecro:
                case VehicleId.VoidCommandShip:
                // 2026-12-08 build #267: the 33 missing Babylon 5
                // ships (enums 301..333) — also Made by Jesse.
                case VehicleId.BlueStarScout:
                case VehicleId.NarnFrazi:
                case VehicleId.MinbariNial:
                case VehicleId.ShadowVessel:
                case VehicleId.MinbariSharlin:
                case VehicleId.VorlonTransport:
                case VehicleId.VorlonDreadnaught:
                case VehicleId.VorlonPlanetKiller:
                case VehicleId.NarnBinTak:
                case VehicleId.Zephyr109:
                case VehicleId.Liandra:
                case VehicleId.VorlonLightning:
                case VehicleId.Whitestar:
                case VehicleId.CentauriSentri:
                case VehicleId.Excalibur:
                case VehicleId.SoulHunter:
                case VehicleId.AuroraStarfury:
                case VehicleId.BadgerStarfury:
                case VehicleId.ThunderboltStarfury:
                case VehicleId.DraziSunHawk:
                case VehicleId.VreeXorr:
                case VehicleId.AuroraStarfuryV2:
                case VehicleId.TestStarFury:
                case VehicleId.DilgarCruiser:
                case VehicleId.StribeCruiser:
                case VehicleId.TechnomageShip:
                case VehicleId.Lintira:
                case VehicleId.MinbariGlider:
                case VehicleId.GQuan:
                case VehicleId.TLoth:
                case VehicleId.Spitfire:
                case VehicleId.ShadowScout:
                case VehicleId.Tinashi:
                // 2026-12-10 build #323: RoboCop Car — Jesse sent
                // the GLB + 1987 theme; his own addition, so it
                // shows under "Made by Jesse" in the hangar.
                case VehicleId.RoboCopCar:
                // 2026-12-11 build #364: Iron Man — Jesse's own
                // red-arm repaint conversion; "Made by Jesse".
                case VehicleId.IronMan:
                    return "Made by Jesse";

                // Drivable moon rovers — 3DAssets.dev "Moon Base
                // Colony and Lunar Rovers" pack, CC0 (CreditsUI).
                case VehicleId.MoonRover:
                case VehicleId.MoonHauler:
                    return "3DAssets.dev — 3D Assets";

                // Community archive: Google Drive folder
                // "0_GOF ALLIANCES" (driveships2_work).
                case VehicleId.VoidCarrierV2:
                    return "GoF Alliances";

                default:
                    break;
            }

            // Enum bands (Core/Enums.cs) — the game each roster
            // block was extracted from.
            int v = (int)id;
            if ((v >= 22 && v <= 80) || (v >= 392 && v <= 398)) return "GoF2"; // build #518 capitals
            if (v >= 81 && v <= 97) return "GoF1";
            if (v >= 99 && v <= 124) return "Space Commander: War and Trade";
            // 2026-12-01 spacecommander variants (222..244): same game
            // as their base hulls — colour variants, not a new origin.
            if (v >= 222 && v <= 244) return "Space Commander: War and Trade";
            // 2026-12-01 mech: SCMech = 245 — the Space Commander Mech
            // (Mech_12, misc folder); the bands above miss 245.
            if (v == 245) return "Space Commander: War and Trade";
            if (v >= 125 && v <= 203) return "GoF3: Manticore";
            if (v >= 204 && v <= 214) return "Deep";
            // 2026-12-02 crashdrive2: enums 261..295.
            if (v >= 261 && v <= 295) return "Crash Drive 2";
            if (v >= 217 && v <= 218) return "GoF1"; // Zephyr, VolNoor
            return "Origin unknown";
        }

        /// <summary>Short origin tag for a mod vehicle. mod.json
        /// carries no author/source field, so this is all the tree
        /// knows: an .aem mesh is GoF2's own format, hence a GoF2
        /// import; .obj/.glb mods are just imported mods.</summary>
        public static string ForMod(ModVehicleDef def)
        {
            if (def != null && def.MeshKind == "aem") return "Imported mod · GoF2 mesh";
            return "Imported mod";
        }

        /// <summary>Display faction for a built-in vehicle, e.g.
        /// "Terran Federation" — shown on the garage row next to the
        /// origin tag (Jesse, 2026-11-30). Only the GoF2 family
        /// carries a faction in its spec data (Gof2ShipSpecs.Faction,
        /// taken from GoF2's own ship data); every other family has
        /// no faction in its spec data, so it reads "Unaffiliated"
        /// — never invented. Never null.</summary>
        public static string FactionFor(VehicleId id)
        {
            int v = (int)id;
            if (((v >= 22 && v <= 80) || (v >= 392 && v <= 398)) && Gof2ShipSpecs.IsImported(id))
            {
                FactionId? faction = FromGof2Faction(Gof2ShipSpecs.Get(id).Faction);
                if (faction.HasValue)
                {
                    return FactionData.FactionName(faction.Value);
                }
            }
            return "Unaffiliated";
        }

        /// <summary>Display faction for a mod vehicle: mods carry no
        /// faction data (mod.json has no faction field), so every mod
        /// reads "Unaffiliated". Never null.</summary>
        public static string FactionForMod(ModVehicleDef def)
        {
            return "Unaffiliated";
        }

        /// <summary>GoF2's own faction strings (Gof2ShipSpecs.Faction)
        /// mapped onto Jesse's 9 canonical factions (FactionData).
        /// Returns null where the raw string names no faction — the
        /// row then falls back to "Unaffiliated" rather than guessing.
        ///
        /// Grounded per string: the eight direct names are GoF2's own
        /// faction values; "elite_nivelian" is the Ghost's source mesh
        /// (ship_061_elite_nivelian_prototype.aem) — a Nivelian elite
        /// prototype; "vossk_prototype" is the N'Tirrk's source mesh
        /// (ship_063_vossk_prototype.aem) — a Vossk prototype.
        /// Unmapped (no faction in the string or the data): "prototype"
        /// (DarkAngel, ship_062_prototype.aem), "retro" (VolNoor,
        /// ship_042_retro.aem; Wraith, ship_043_retro.aem), "unknown"
        /// (Amboss, sn_ship_048_most_wanted.aem — the data itself says
        /// unknown). Those four need GoF2's ship-table faction (or
        /// Jesse's call) to resolve — see the report.</summary>
        private static FactionId? FromGof2Faction(string raw)
        {
            switch (raw)
            {
                case "terran": return FactionId.TerranFederation;
                case "vossk": return FactionId.VosskEmpire;
                case "nivelian": return FactionId.NivelianRepublic;
                case "midorian": return FactionId.MidorianConfederation;
                case "pirates": return FactionId.Pirates;
                case "void": return FactionId.Voids;
                case "black_guard": return FactionId.BlackGuard;
                case "deep_science": return FactionId.DeepScience;
                case "elite_nivelian": return FactionId.NivelianRepublic;
                case "vossk_prototype": return FactionId.VosskEmpire;
                default: return null;
            }
        }
    }
}
