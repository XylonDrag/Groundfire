// Groundfire — galaxy map + cross-world travel (2026-12-02, Jesse:
// galaxy map step 3 of 6).
//
// The galaxy map's data (the homeworld list — data-driven, so the
// third, fourth, … homeworlds slot in by appending to Homeworlds)
// and the corridor transit flag.
//
// THE CORRIDOR (build 17's gap): Terran space ends at x 9000, Vossk
// space starts at x 27000 — 18,000 m of deep space with no world in
// it, and WorldData.WorldForX routes everything past the midpoint
// (x 10000) to Vossk. While a cross-world trip is active
// (InTransit), nothing may sample the wrong world's terrain for the
// player: the space clamp spans BOTH boxes (7000..29000) and the
// trip state machine (TargetLockSystem) owns CurrentWorld's flip.
// The clamp also reads the positional test (IsInCorridor), not the
// trip flag alone — a player who takes over mid-corridor is still
// physically in it, and the flag clearing must never snap them back
// to the origin box.
//
// Everything here is offline (local constants, no network anywhere).
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// The galaxy map's data + the corridor transit flag. No
    /// MonoBehaviour, no GameObject — pure data and static state,
    /// the same shape as WorldData.
    /// </summary>
    public static class GalaxyTravel
    {
        /// <summary>One row on the galaxy map.</summary>
        public struct HomeworldInfo
        {
            public WorldId Id;
            public string Name;
            public string Subtitle;
            // Row background. Vossk's is green-tinted (the theme
            // greens are build 5's job — this is only the map row).
            public Color RowColor;
            // Subtitle text color.
            public Color AccentColor;
        }

        /// <summary>The homeworlds, in map order. Data-driven:
        /// the third, fourth, … homeworlds slot in by appending
        /// here — the map rows, the travel and the trip state all
        /// read this list, never a hardcoded pair.</summary>
        private static readonly HomeworldInfo[] BaseHomeworlds = new HomeworldInfo[]
        {
            new HomeworldInfo
            {
                Id = WorldId.Terran,
                // 2026-12-08 (build #259 — Jesse): the Terran Home
                // World is renamed "Terran Outpost" — the display name
                // only; WorldId, faction and offsets are unchanged.
                Name = "Terran Outpost",
                Subtitle = "22 stations — land, sea, space, mine",
                RowColor = new Color(0.12f, 0.14f, 0.18f, 0.85f),
                AccentColor = new Color(0.85f, 0.82f, 0.75f, 1f),
            },
            new HomeworldInfo
            {
                Id = WorldId.Vossk,
                Name = "Vossk Homeworld",
                // 2026-12-07 (build #202 — Jesse: no mine in
                // Vossk): 19 stations, not 22 — the 3 mine
                // stations are gone.
                Subtitle = "19 stations — Vossk mirror",
                RowColor = new Color(0.06f, 0.28f, 0.12f, 0.85f),
                AccentColor = new Color(0.35f, 0.95f, 0.45f, 1f),
            },
            // 2026-12-05 (build #144 — Void homeworld): pink row.
            // The 9 built stations are the 8 ground towns +
            // SkyStation (no water/deep stations, no oil rig, no
            // mine). 2026-12-05 (build #147 — Void homeworld):
            // colours are the SAMPLED theme pinks, not the #144
            // provisional values — row is the dark Void base
            // #302030, accent is the bright carrier pink #C02080.
            new HomeworldInfo
            {
                Id = WorldId.Void,
                Name = "Void Homeworld",
                Subtitle = "9 stations — cybernetic city, lava seas",
                RowColor = new Color(0.19f, 0.13f, 0.19f, 0.85f),
                AccentColor = new Color(0.75f, 0.13f, 0.50f, 1f),
            },
            // 2026-12-06 (build #186 — Martian Prime): rust row.
            // The 9 built stations are the 8 ground towns +
            // SkyStation (no ocean, no water/deep stations, no oil
            // rig, no mine). Row is the dark rust #c1440e at 0.37
            // value, accent is the rust itself #c1440e.
            new HomeworldInfo
            {
                Id = WorldId.Mars,
                Name = "Martian Prime Homeworld",
                Subtitle = "9 stations — rust deserts, no seas",
                RowColor = new Color(0.28f, 0.10f, 0.03f, 0.85f),
                AccentColor = new Color(0.76f, 0.27f, 0.05f, 1f),
            },
            // 2026-12-08 (build #257 — Nivelian Home World):
            // blue row. The 19 built stations are the 8 ground
            // towns + OilRig + SkyStation + 9 water/deep
            // stations (no mine — the 3 mine slots stay dormant).
            // Sky and space are Nivelian blue (Jesse, 00:32 EST).
            new HomeworldInfo
            {
                Id = WorldId.Nivelian,
                Name = "Nivelian Home World",
                Subtitle = "19 stations — Nivelian ships, blue skies",
                RowColor = new Color(0.05f, 0.12f, 0.30f, 0.85f),
                AccentColor = new Color(0.30f, 0.60f, 1.00f, 1f),
            },
            // 2026-12-08 (build #257 — Midorian Planet):
            // yellow row. Same 19 built stations as Nivelian
            // (8 ground + OilRig + SkyStation + 9 water/deep,
            // no mine). Sky and space are Midorian yellow
            // (Jesse, 00:32 EST).
            new HomeworldInfo
            {
                Id = WorldId.Midorian,
                Name = "Midorian Planet",
                Subtitle = "19 stations — Midorian ships, yellow skies",
                RowColor = new Color(0.28f, 0.22f, 0.05f, 0.85f),
                AccentColor = new Color(1.00f, 0.85f, 0.20f, 1f),
            },
            // 2026-12-08 (build #257 — Pirate Home World):
            // red row. 27 built stations: SIXTEEN ground towns
            // (Jesse, 01:02 EST) + OilRig + SkyStation + 9
            // water/deep stations (no mine). Sky and space are
            // red (Jesse, 00:36 EST: "Pirate Home World color
            // is red sky and red space.").
            new HomeworldInfo
            {
                Id = WorldId.Pirate,
                Name = "Pirate Home World",
                Subtitle = "27 stations — 16 pirate towns, red skies",
                RowColor = new Color(0.30f, 0.05f, 0.05f, 0.85f),
                AccentColor = new Color(1.00f, 0.20f, 0.20f, 1f),
            },
            // 2026-12-08 (build #260 — seven new worlds): one
            // entry each, same shape as Nivelian / Midorian /
            // Pirate (19 built stations: 8 ground towns +
            // OilRig + SkyStation + 9 water/deep stations, no
            // mine). AccentColor is the world's canonical
            // colour (design §7 — Octopod teal / Grey grey /
            // Bobolian violet / Ceti orange / Leonid gold /
            // Occular lime / Old Ones magenta); RowColor is a
            // darker muted version of the accent, following the
            // Nivelian / Midorian / Pirate pattern.
            new HomeworldInfo
            {
                Id = WorldId.Octopod,
                Name = "Octopod Home World",
                Subtitle = "19 stations — mixed ships, teal skies",
                RowColor = new Color(0.03f, 0.20f, 0.22f, 0.85f),
                AccentColor = new Color(0.09f, 0.71f, 0.77f, 1f),
            },
            new HomeworldInfo
            {
                Id = WorldId.Grey,
                Name = "Grey Home World",
                Subtitle = "19 stations — Vol Noor ships, grey skies",
                RowColor = new Color(0.16f, 0.16f, 0.16f, 0.85f),
                AccentColor = new Color(0.50f, 0.50f, 0.50f, 1f),
            },
            new HomeworldInfo
            {
                Id = WorldId.Bobolian,
                Name = "Bobolian Home World",
                Subtitle = "19 stations — mixed ships, violet skies",
                RowColor = new Color(0.13f, 0.08f, 0.27f, 0.85f),
                AccentColor = new Color(0.44f, 0.28f, 0.91f, 1f),
            },
            new HomeworldInfo
            {
                Id = WorldId.Ceti,
                Name = "Ceti Home World",
                Subtitle = "19 stations — mixed ships, orange skies",
                RowColor = new Color(0.30f, 0.15f, 0.03f, 0.85f),
                AccentColor = new Color(1.00f, 0.55f, 0.10f, 1f),
            },
            new HomeworldInfo
            {
                Id = WorldId.Leonid,
                Name = "Leonid Home World",
                Subtitle = "19 stations — Draaken ships, gold skies",
                RowColor = new Color(0.28f, 0.22f, 0.02f, 0.85f),
                AccentColor = new Color(0.90f, 0.72f, 0.00f, 1f),
            },
            new HomeworldInfo
            {
                Id = WorldId.Occular,
                Name = "Occular Home World",
                Subtitle = "19 stations — mixed ships, lime skies",
                RowColor = new Color(0.17f, 0.25f, 0.02f, 0.85f),
                AccentColor = new Color(0.56f, 0.83f, 0.00f, 1f),
            },
            new HomeworldInfo
            {
                Id = WorldId.OldOnes,
                Name = "Old Ones Home World",
                Subtitle = "19 stations — mixed ships, magenta skies",
                RowColor = new Color(0.25f, 0.06f, 0.30f, 0.85f),
                AccentColor = new Color(0.84f, 0.20f, 1.00f, 1f),
            },
            // 2026-12-08 (build #264 — Kaamo World): dark red
            // row. Same 19 built stations as Old Ones (8 ground
            // towns + OilRig + SkyStation + 9 water/deep
            // stations, no mine). Sky and space are dark red
            // #7A0C14 (Jesse, 01:44 EST — confirmed by the #264
            // jumpgate image, design §7). RowColor is the dark
            // red at 0.37 value; accent is the canonical dark
            // red itself.
            new HomeworldInfo
            {
                Id = WorldId.Kaamo,
                Name = "Kaamo World",
                Subtitle = "19 stations — mixed ships, dark red skies",
                RowColor = new Color(0.22f, 0.03f, 0.05f, 0.85f),
                AccentColor = new Color(0.48f, 0.05f, 0.08f, 1f),
            },
            // 2026-12-08 (build #266 — Water World): water-blue
            // row. 19 built stations — ALL underwater stations
            // (8 shallow towns + OilRig / SkyStation slots
            // repurposed as underwater stations + 9 water/deep
            // stations, no mine, no land at all — design §5.3).
            // Sky and space are water blue ~201° (Jesse,
            // 01:51 EST: "water color" — confirmed by the #266
            // jumpgate image, design §7; canonical dark
            // #0E3042). RowColor is the dark water blue at
            // 0.37 value; accent is the bright water blue.
            new HomeworldInfo
            {
                Id = WorldId.Water,
                Name = "Water World",
                Subtitle = "19 stations — all underwater, water-blue skies",
                RowColor = new Color(0.03f, 0.12f, 0.18f, 0.85f),
                AccentColor = new Color(0.10f, 0.60f, 0.85f, 1f),
            },
            // 2026-12-09 (build #307 — Vossk / Nivelian /
            // Midorian Systems + Pirate copy in Shima): four
            // real duplicate worlds (full copies you can fly
            // to, own towns / stations / NPCs / gates), in
            // offset order. Names are Jesse's spelling
            // (2026-12-09): "Vossk Home World" (two words,
            // unlike the original's one-word "Vossk
            // Homeworld"), "Nivelian Home World", "Midorian
            // Home World", "Pirate Outpost". Subtitles /
            // RowColor / AccentColor copy the source world's
            // values verbatim (spec §3.2 — do NOT "fix" the
            // stale station counts).
            new HomeworldInfo
            {
                Id = WorldId.Vossk2,
                Name = "Vossk Home World",
                Subtitle = "19 stations — Vossk mirror",
                RowColor = new Color(0.06f, 0.28f, 0.12f, 0.85f),
                AccentColor = new Color(0.35f, 0.95f, 0.45f, 1f),
            },
            new HomeworldInfo
            {
                Id = WorldId.Nivelian2,
                Name = "Nivelian Home World",
                Subtitle = "19 stations — Nivelian ships, blue skies",
                RowColor = new Color(0.05f, 0.12f, 0.30f, 0.85f),
                AccentColor = new Color(0.30f, 0.60f, 1.00f, 1f),
            },
            new HomeworldInfo
            {
                Id = WorldId.Midorian2,
                Name = "Midorian Home World",
                Subtitle = "19 stations — Midorian ships, yellow skies",
                RowColor = new Color(0.28f, 0.22f, 0.05f, 0.85f),
                AccentColor = new Color(1.00f, 0.85f, 0.20f, 1f),
            },
            new HomeworldInfo
            {
                Id = WorldId.Pirate2,
                Name = "Pirate Outpost",
                Subtitle = "27 stations — 16 pirate towns, red skies",
                RowColor = new Color(0.30f, 0.05f, 0.05f, 0.85f),
                AccentColor = new Color(1.00f, 0.20f, 0.20f, 1f),
            },
            // 2026-12-12 (build #377 — Sol planet worlds):
            // seven real landable Sol planet worlds, in planet
            // order. 19 stations in the subtitle follows the
            // Kaamo precedent (8 ground towns + OilRig +
            // SkyStation + 9 water/deep stations, no mine);
            // the 6 far ocean stations are built too (25 built
            // in all) but precedent subtitles do not count
            // them. AccentColor is the planet's theme accent
            // (build #377 spec); RowColor is a darker muted
            // version of the accent, following the #260
            // pattern.
            new HomeworldInfo
            {
                Id = WorldId.Mercury,
                Name = "Mercury",
                Subtitle = "19 stations — mixed ships, grey skies",
                RowColor = new Color(0.22f, 0.19f, 0.17f, 0.85f),
                AccentColor = new Color(0.62f, 0.55f, 0.48f, 1f),
            },
            new HomeworldInfo
            {
                Id = WorldId.Venus,
                Name = "Venus",
                Subtitle = "19 stations — mixed ships, yellow skies",
                RowColor = new Color(0.32f, 0.27f, 0.18f, 0.85f),
                AccentColor = new Color(0.92f, 0.78f, 0.50f, 1f),
            },
            new HomeworldInfo
            {
                Id = WorldId.Jupiter,
                Name = "Jupiter",
                Subtitle = "19 stations — mixed ships, orange skies",
                RowColor = new Color(0.30f, 0.19f, 0.11f, 0.85f),
                AccentColor = new Color(0.85f, 0.55f, 0.30f, 1f),
            },
            new HomeworldInfo
            {
                Id = WorldId.Saturn,
                Name = "Saturn",
                Subtitle = "19 stations — mixed ships, pale gold skies",
                RowColor = new Color(0.31f, 0.27f, 0.19f, 0.85f),
                AccentColor = new Color(0.88f, 0.78f, 0.55f, 1f),
            },
            new HomeworldInfo
            {
                Id = WorldId.Uranus,
                Name = "Uranus",
                Subtitle = "19 stations — mixed ships, cyan skies",
                RowColor = new Color(0.16f, 0.30f, 0.31f, 0.85f),
                AccentColor = new Color(0.45f, 0.85f, 0.88f, 1f),
            },
            new HomeworldInfo
            {
                Id = WorldId.Neptune,
                Name = "Neptune",
                Subtitle = "19 stations — mixed ships, deep blue skies",
                RowColor = new Color(0.07f, 0.12f, 0.32f, 0.85f),
                AccentColor = new Color(0.20f, 0.35f, 0.90f, 1f),
            },
            new HomeworldInfo
            {
                Id = WorldId.Pluto,
                Name = "Pluto",
                Subtitle = "19 stations — mixed ships, icy skies",
                RowColor = new Color(0.26f, 0.28f, 0.30f, 0.85f),
                AccentColor = new Color(0.75f, 0.80f, 0.85f, 1f),
            },
            // 2026-12-13 (build #383 / v375 — Jesse: Earth is a
            // SEPARATE world from Eden Prime): Earth appended
            // last (Homeworlds order = WorldId order, so every
            // existing index/slot is unchanged). Terran colours
            // (Earth keeps the Terran theme); subtitle counts
            // the Terran station set Earth mirrors.
            new HomeworldInfo
            {
                Id = WorldId.Earth,
                Name = "Earth",
                Subtitle = "22 stations — land, sea, space, mine",
                RowColor = new Color(0.12f, 0.14f, 0.18f, 0.85f),
                AccentColor = new Color(0.25f, 0.55f, 0.90f, 1f),
            },
        };

        // 2026-12-15 (build #390 / v382 — Jesse: Dune system):
        // the 24 Dune planet worlds appended after Earth, in
        // WorldId order, names/subtitles/colours straight from
        // DuneData so the map can never drift from the worlds.
        // RowColor is the accent darkened, alpha 0.85, matching
        // the hand-written rows above.
        public static readonly HomeworldInfo[] Homeworlds = BuildHomeworlds();

        private static HomeworldInfo[] BuildHomeworlds()
        {
            HomeworldInfo[] all = new HomeworldInfo[BaseHomeworlds.Length + DuneData.Planets.Length + Gof2Data.Planets.Length + NeoxData.Planets.Length + ExtraData.Planets.Length + 5]; // build #416: + Void Boss; #516: + The Black Hole; v599: + Stranger Things; v608: + Tortuga + Eden Prime
            for (int i = 0; i < BaseHomeworlds.Length; i++)
            {
                all[i] = BaseHomeworlds[i];
            }
            for (int i = 0; i < DuneData.Planets.Length; i++)
            {
                DuneData.PlanetInfo planet = DuneData.Planets[i];
                Color accent = planet.AccentColor;
                all[BaseHomeworlds.Length + i] = new HomeworldInfo
                {
                    Id = planet.World,
                    Name = planet.Name,
                    Subtitle = planet.Subtitle,
                    RowColor = new Color(accent.r * 0.35f, accent.g * 0.35f, accent.b * 0.35f, 0.85f),
                    AccentColor = accent,
                };
            }
            // Build #402 (GoF2 systems): the 134 GoF2 planets
            // appended after Sikun, names/subtitles/accents
            // from Gof2Data.
            for (int i = 0; i < Gof2Data.Planets.Length; i++)
            {
                DuneData.PlanetInfo planet = Gof2Data.Planets[i];
                all[BaseHomeworlds.Length + DuneData.Planets.Length + i] =
                    new HomeworldInfo
                    {
                        Id = planet.World,
                        Name = planet.Name,
                        Subtitle = planet.Subtitle,
                        AccentColor = planet.AccentColor,
                    };
            }
            // Build #403 (Neox Sector): the 25 Neox worlds
            // appended after Bervegor, names/subtitles/accents
            // from NeoxData.
            for (int i = 0; i < NeoxData.Planets.Length; i++)
            {
                DuneData.PlanetInfo planet = NeoxData.Planets[i];
                Color accent = planet.AccentColor;
                all[BaseHomeworlds.Length + DuneData.Planets.Length
                    + Gof2Data.Planets.Length + i] =
                    new HomeworldInfo
                    {
                        Id = planet.World,
                        Name = planet.Name,
                        Subtitle = planet.Subtitle,
                        RowColor = new Color(accent.r * 0.35f, accent.g * 0.35f, accent.b * 0.35f, 0.85f),
                        AccentColor = accent,
                    };
            }
            for (int i = 0; i < ExtraData.Planets.Length; i++)
            {
                DuneData.PlanetInfo planet = ExtraData.Planets[i];
                Color accent = planet.AccentColor;
                all[BaseHomeworlds.Length + DuneData.Planets.Length
                    + Gof2Data.Planets.Length + NeoxData.Planets.Length + i] =
                    new HomeworldInfo { Id = planet.World, Name = planet.Name,
                        Subtitle = planet.Subtitle,
                        RowColor = new Color(accent.r*0.35f, accent.g*0.35f, accent.b*0.35f, 0.85f),
                        AccentColor = accent };
            }
            all[all.Length - 5] = new HomeworldInfo
            {
                Id = WorldId.VoidBoss,
                Name = "Void Boss Station",
                Subtitle = "1 station — defeat the Void Dragon Boss",
                RowColor = new Color(0.19f, 0.13f, 0.19f, 0.85f),
                AccentColor = new Color(1f, 0.25f, 0.85f, 1f),
            };
            // Build #516 (Jesse): The Black Hole — one space
            // area, no station, no planet.
            all[all.Length - 4] = new HomeworldInfo
            {
                Id = WorldId.BlackHole,
                Name = "The Black Hole",
                Subtitle = "Space area — no station, no planet",
                RowColor = new Color(0.05f, 0.03f, 0.02f, 0.85f),
                AccentColor = new Color(1f, 0.72f, 0.25f, 1f),
            };
            // v599 (Jesse): Stranger system, planet Stranger Things.
            all[all.Length - 3] = new HomeworldInfo
            {
                Id = WorldId.StrangerThings,
                Name = "Stranger Things",
                Subtitle = "19 stations — the Upside Down, red storm",
                RowColor = new Color(0.10f, 0.04f, 0.05f, 0.85f),
                AccentColor = new Color(0.85f, 0.16f, 0.14f, 1f),
            };
            // v608 (Jesse): Astere missing stations.
            all[all.Length - 2] = new HomeworldInfo
            {
                Id = WorldId.Gof1Tortuga,
                Name = "Tortuga",
                Subtitle = "19 stations — Astere system, Outlaw, tech 2",
                RowColor = new Color(0.32f, 0.16f, 0.07f, 0.85f),
                AccentColor = new Color(0.92f, 0.45f, 0.20f, 1f),
            };
            all[all.Length - 1] = new HomeworldInfo
            {
                Id = WorldId.Gof1EdenPrime,
                Name = "Eden Prime",
                Subtitle = "19 stations — Astere system, Terran, tech 7",
                RowColor = new Color(0.12f, 0.30f, 0.16f, 0.85f),
                AccentColor = new Color(0.35f, 0.85f, 0.45f, 1f),
            };
            return all;
        }

        public static string DisplayName(WorldId world)
        {
            // 2026-12-08 (build #257): data-driven — the
            // Homeworlds name. Same answers as the old if-chain
            // for the first four worlds (Terran "Terran Outpost",
            // Vossk / Void / Mars homeworld names).
            for (int i = 0; i < Homeworlds.Length; i++)
            {
                if (Homeworlds[i].Id == world)
                {
                    return Homeworlds[i].Name;
                }
            }
            return world.ToString();
        }

        // --- the fifteen systems (build #257, Jesse 2026-12-08;
        // build #260 adds seven more; build #264 adds Shima;
        // build #266 adds Aqua; build #307 adds three more) ---
        //
        // System membership, SETTLED by Jesse:
        //   Astere System (00:42 EST): Eden Prime, Vossk
        //     Homeworld, Nivelian Home World, Midorian Planet,
        //     Pirate Home World — 5 worlds. (Mars was PROPOSED
        //     in Astere in the 00:42 message; Jesse's 00:46
        //     message moved it OUT into its own system. The
        //     proposal is superseded, not open.)
        //   Void System (00:44 EST): the Void Home Planet — 1
        //     world. Across from the Astere System on the map.
        //   Sol System (00:46 EST): the Martian Home (Mars) —
        //     1 world. "Put Mars in it's own system called the
        //     Sol System" (Jesse's words).
        // The Galaxy Map UI (MobileControls.cs, owned by another
        // agent) builds system points from Systems and the
        // two-tap flow from SystemFor: tap a system, then tap
        // one of its worlds. Khador is NOT re-grouped by system
        // — it keeps listing worlds/gates/stations directly.
        // 2026-12-09 (build #307 — Jesse, 00:55 / 00:58 EST):
        // the Astere originals are renamed in MemberNames ONLY
        // (display strings — Homeworlds[].Name for the originals
        // is untouched): Vossk Homeworld → "Vossk Outpost",
        // Nivelian Home World → "Nivelian Outpost", Midorian
        // Planet → "Midorian Outpost", Pirate Home World →
        // "Pirate Outpost". Shima gains a second member (the
        // Pirate copy, WorldId.Pirate2 — no new system for it).
        // Three new single-world systems join after Aqua, in
        // offset order: Vossk System (12), Nivelian System (13),
        // Midorian System (14). Fifteen systems now.
        public struct SystemInfo
        {
            public string Name;
            public WorldId[] Members;
            // Display names of the member worlds, in Members
            // order. The Sol destination is "Martian Home"
            // (Jesse's words, 00:46 EST); the Void destination
            // is the "Void Home Planet" (Jesse, 00:44 EST).
            public string[] MemberNames;
            public Color AccentColor;
        }

        private static readonly SystemInfo[] BaseSystems = new SystemInfo[]
        {
            // 2026-12-12 (build #378 - v370 Galaxy Map reorder, Jesse):
            // Sol, Astere, Midorian, Shima, Nivelian, Vossk, Jinetali,
            // Tjeya, Bobolian, Hydra, Lynx, Occular, Old Ones, Aqua, Void.
            // Display/order only; WorldIds unchanged. Sol first means
            // Terran resolves to Sol System in SystemFor/GalaxySystemIndexFor.
            new SystemInfo
            {
                Name = "Sol System",
                Members = new WorldId[] { WorldId.Mercury, WorldId.Venus, WorldId.Earth, WorldId.Mars, WorldId.Jupiter, WorldId.Saturn, WorldId.Uranus, WorldId.Neptune, WorldId.Pluto }, // build #383: Sol Earth is WorldId.Earth; Terran is Eden Prime in Astere only
                MemberNames = new string[] { "Mercury", "Venus", "Earth", "Mars [Martian Home]", "Jupiter", "Saturn", "Uranus", "Neptune", "Pluto" },
                AccentColor = new Color(0.76f, 0.27f, 0.05f, 1f),
            },
            // 2026-12-08 (build #260 — seven new systems, design
            // §2.1): one single-world system each. Jinetali /
            // Tjeya / Hydra / Lynx are grounded system names
            // (Jinetali and Torus are Octopod / Grey planets,
            // Koiss is a Ceti planet in Hydra, Edzoe VIII is a
            // Leonid station in Lynx); Bobolian / Occular / Old
            // Ones are proposed placeholders — Jesse can rename
            // any of them. AccentColor is the member world's
            // canonical colour (design §7).
            new SystemInfo
            {
                Name = "Outpost System",
                Members = new WorldId[] { WorldId.Terran, WorldId.Vossk, WorldId.Nivelian, WorldId.Midorian, WorldId.Pirate },
                MemberNames = new string[] { "Terran Outpost", "Vossk Outpost", "Nivelian Outpost", "Midorian Outpost", "Pirate Outpost" },
                // Gold — the existing corridor-line gold
                // (0.85, 0.65, 0.15); the system holds five
                // worlds of different colours, so it needs one
                // neutral system colour (proposed, design §2.4).
                AccentColor = new Color(0.85f, 0.65f, 0.15f, 1f),
            },
            new SystemInfo
            {
                Name = "Midorian System",
                Members = new WorldId[] { WorldId.Midorian2 },
                MemberNames = new string[] { "Midorian Home World" },
                AccentColor = new Color(1.00f, 0.85f, 0.20f, 1f),
            },
            new SystemInfo
            {
                Name = "Shima System",
                Members = new WorldId[] { WorldId.Kaamo, WorldId.Pirate2 },
                MemberNames = new string[] { "Kaamo World", "Pirate Outpost" },
                AccentColor = new Color(0.48f, 0.05f, 0.08f, 1f),
            },
            // 2026-12-08 (build #266 — Aqua System, design
            // §2.1): one single-world system, its own separate
            // spot on the Galaxy Map (Jesse, 01:51 EST: "Water
            // World gets it's own Aqua System"). AccentColor is
            // the member world's water blue ~201° (design §7).
            new SystemInfo
            {
                Name = "Nivelian System",
                Members = new WorldId[] { WorldId.Nivelian2 },
                MemberNames = new string[] { "Nivelian Home World" },
                AccentColor = new Color(0.30f, 0.60f, 1.00f, 1f),
            },
            new SystemInfo
            {
                Name = "Vossk System",
                Members = new WorldId[] { WorldId.Vossk2 },
                MemberNames = new string[] { "Vossk Home World" },
                AccentColor = new Color(0.35f, 0.95f, 0.45f, 1f),
            },
            new SystemInfo
            {
                Name = "Jinetali System",
                Members = new WorldId[] { WorldId.Octopod },
                MemberNames = new string[] { "Octopod Home World" },
                AccentColor = new Color(0.09f, 0.71f, 0.77f, 1f),
            },
            new SystemInfo
            {
                Name = "Tjeya System",
                Members = new WorldId[] { WorldId.Grey },
                MemberNames = new string[] { "Grey Home World" },
                AccentColor = new Color(0.50f, 0.50f, 0.50f, 1f),
            },
            new SystemInfo
            {
                Name = "Bobolian System",
                Members = new WorldId[] { WorldId.Bobolian },
                MemberNames = new string[] { "Bobolian Home World" },
                AccentColor = new Color(0.44f, 0.28f, 0.91f, 1f),
            },
            new SystemInfo
            {
                Name = "Hydra System",
                Members = new WorldId[] { WorldId.Ceti },
                MemberNames = new string[] { "Ceti Home World" },
                AccentColor = new Color(1.00f, 0.55f, 0.10f, 1f),
            },
            new SystemInfo
            {
                Name = "Lynx System",
                Members = new WorldId[] { WorldId.Leonid },
                MemberNames = new string[] { "Leonid Home World" },
                AccentColor = new Color(0.90f, 0.72f, 0.00f, 1f),
            },
            new SystemInfo
            {
                Name = "Occular System",
                Members = new WorldId[] { WorldId.Occular },
                MemberNames = new string[] { "Occular Home World" },
                AccentColor = new Color(0.56f, 0.83f, 0.00f, 1f),
            },
            new SystemInfo
            {
                Name = "Old Ones System",
                Members = new WorldId[] { WorldId.OldOnes },
                MemberNames = new string[] { "Old Ones Home World" },
                AccentColor = new Color(0.84f, 0.20f, 1.00f, 1f),
            },
            // 2026-12-08 (build #264 — Shima System, design
            // §2.1): one single-world system. Shima is the
            // GROUNDED GoF2 system name (it holds the Kaamo
            // Club station, orbiting planet Kaamo); the world
            // name "Kaamo World" is Jesse's own wording.
            // AccentColor is the member world's canonical dark
            // red #7A0C14 (design §7).
            // 2026-12-09 (build #307 — Jesse, 00:58 EST): Shima
            // gains a second member — the Pirate copy
            // (WorldId.Pirate2), across from Kaamo Club. "Kaamo
            // World" stays EXACTLY as it is; the copy's member
            // name is "Pirate Outpost". No new system is created
            // for the Pirate copy.
            new SystemInfo
            {
                Name = "Aqua System",
                Members = new WorldId[] { WorldId.Water },
                MemberNames = new string[] { "Water World" },
                AccentColor = new Color(0.10f, 0.60f, 0.85f, 1f),
            },
            // 2026-12-09 (build #307 — Vossk / Nivelian /
            // Midorian Systems, design §3.2): three new
            // single-world systems, one per duplicate world, in
            // offset order after Aqua. MemberNames are the
            // copies' display names (Jesse's spelling —
            // "Vossk Home World", two words). AccentColor is
            // the source world's canonical colour, same as
            // every #260 single-world system.
            new SystemInfo
            {
                Name = "Void System",
                Members = new WorldId[] { WorldId.Void },
                MemberNames = new string[] { "Void Home Planet" },
                AccentColor = new Color(0.75f, 0.13f, 0.50f, 1f),
            },
            // 2026-12-12 (build #375 — Jesse): Sol System gains
            // Earth [Terran Home World] (WorldId.Terran — the
            // same world Astere lists as Eden Prime; Astere is
            // answers "Outpost System" and station headers are
            // unchanged) beside Mars.
            // 2026-12-12 (build #377 — Sol planet worlds): the
            // other seven planets are real worlds now, so Sol
            // lists all nine planets in planet order. Astere
            // still answers "Outpost System".
        };

        // 2026-12-15 (build #390 / v382 — Jesse: Dune system):
        // the Dune System appended after Void System — all 24
        // Dune planets in WorldId order, member names and the
        // system accent (Arrakis) from DuneData. Sixteen
        // systems now; SystemFor/SystemIndexFor loop Systems,
        // so Dune membership resolves with no other change.
        public static readonly SystemInfo[] Systems = BuildSystems();

        private static SystemInfo[] BuildSystems()
        {
            // Build #402 (Jesse, 2026-12-18): Galaxy Map order
            // Sol, Astere, the 34 Galaxy on Fire 2 systems
            // (wiki faction order, Shima mapping onto the
            // existing Kaamo/Pirate2 worlds — the old duplicate
            // Shima entry is gone), then Midorian, Nivelian,
            // Vossk, Jinetali, Tjeya, Bobolian, Hydra, Lynx,
            // Occular, Old Ones, Aqua, Void, Dune. 49 systems.
            SystemInfo[] all = new SystemInfo[
                2 + Gof2Data.Systems.Length + NeoxData.Systems.Length + ExtraData.Systems.Length
                + (BaseSystems.Length - 3) + 4]; // build #416: + Void Boss; #516: + The Black Hole; v599: + Stranger
            all[0] = BaseSystems[0]; // Sol
            all[1] = BaseSystems[1]; // Astere
            int at = 2;
            for (int i = 0; i < Gof2Data.Systems.Length; i++)
            {
                Gof2Data.SystemInfo sys = Gof2Data.Systems[i];
                all[at++] = new SystemInfo
                {
                    Name = sys.Name,
                    Members = sys.Members,
                    MemberNames = sys.MemberNames,
                    AccentColor = sys.AccentColor,
                };
            }
            Gof2Data.AuditCanonicalSystems(); // v665
            // Build #403 (Jesse, 2026-12-18): the 25 Galaxy
            // on Fire 3 Neox systems in map unlock order,
            // after the GoF2 block and before Midorian.
            // 74 systems in all.
            for (int i = 0; i < NeoxData.Systems.Length; i++)
            {
                NeoxData.SystemInfo sys = NeoxData.Systems[i];
                all[at++] = new SystemInfo
                {
                    Name = sys.Name,
                    Members = sys.Members,
                    MemberNames = sys.MemberNames,
                    AccentColor = sys.AccentColor,
                };
            }
            // Build #404: GoF1 + Alliances + Deep after Neox, before Midorian.
            for (int i = 0; i < ExtraData.Systems.Length; i++)
            {
                ExtraData.SystemInfo sys = ExtraData.Systems[i];
                all[at++] = new SystemInfo { Name = sys.Name, Members = sys.Members,
                    MemberNames = sys.MemberNames, AccentColor = sys.AccentColor };
            }
            for (int i = 2; i < BaseSystems.Length; i++)
            {
                if (BaseSystems[i].Name == "Shima System")
                {
                    continue; // now inside the GoF2 block
                }
                all[at++] = BaseSystems[i];
            }
            WorldId[] members = new WorldId[DuneData.Planets.Length];
            string[] memberNames = new string[DuneData.Planets.Length];
            for (int i = 0; i < DuneData.Planets.Length; i++)
            {
                members[i] = DuneData.Planets[i].World;
                memberNames[i] = DuneData.Planets[i].Name;
            }
            all[at++] = new SystemInfo
            {
                Name = "Dune System",
                Members = members,
                MemberNames = memberNames,
                AccentColor = DuneData.Planets[0].AccentColor,
            };
            all[at++] = new SystemInfo
            {
                Name = "Void Boss System",
                Members = new WorldId[] { WorldId.VoidBoss },
                MemberNames = new string[] { "Void Boss Station" },
                AccentColor = new Color(1f, 0.25f, 0.85f, 1f),
            };
            // Build #516 (Jesse): The Black Hole gets its own
            // system (and its own Galaxy Map category page —
            // standing rule for systems in no existing category).
            all[at++] = new SystemInfo
            {
                Name = "The Black Hole",
                Members = new WorldId[] { WorldId.BlackHole },
                MemberNames = new string[] { "The Black Hole" },
                AccentColor = new Color(1f, 0.72f, 0.25f, 1f),
            };
            // v599 (Jesse): Stranger system — own Galaxy Map
            // category (standing rule), sole planet Stranger Things.
            all[at] = new SystemInfo
            {
                Name = "Stranger System",
                Members = new WorldId[] { WorldId.StrangerThings },
                MemberNames = new string[] { "Stranger Things" },
                AccentColor = new Color(0.85f, 0.16f, 0.14f, 1f),
            };
            return all;
        }

        // --- the Sol System planets (build #375, Jesse
        // 2026-12-12) ---
        //
        // Jesse: "Add 'Earth [Terran Home World]' to the Sol
        // System, also add all the other planets from our
        // galaxy that are missing in the Sol System, including
        // Pluto." Sol previously listed Mars alone.
        //
        // Earth and Mars are the existing Terran / Mars worlds
        // (IsHomeWorld — travel is the normal world travel).
        // 2026-12-12 (build #377 — Sol planet worlds):
        // Mercury, Venus, Jupiter, Saturn, Uranus, Neptune
        // and Pluto are real landable worlds now (World =
        // their own WorldId, IsHomeWorld — travel is the
        // normal world travel, same as Earth / Mars). The
        // #375 Mars-space anchor spheres are gone:
        // AnchorLocal / Radius are zero for every entry, as
        // they already were for Earth / Mars, and
        // SpaceEnvironment.BuildSolPlanets skips homeworlds.
        // The nine entries stay in planet order so existing
        // index-based callers keep their indices.
        public struct SolPlanetInfo
        {
            public string Name;
            public WorldId World;
            public bool IsHomeWorld;
            public Vector3 AnchorLocal;
            public float Radius;
            public Color AccentColor;
        }

        public static readonly SolPlanetInfo[] SolPlanets = new SolPlanetInfo[]
        {
            new SolPlanetInfo { Name = "Mercury", World = WorldId.Mercury, IsHomeWorld = true, AnchorLocal = Vector3.zero, Radius = 0f, AccentColor = new Color(0.62f, 0.55f, 0.48f, 1f) },
            new SolPlanetInfo { Name = "Venus", World = WorldId.Venus, IsHomeWorld = true, AnchorLocal = Vector3.zero, Radius = 0f, AccentColor = new Color(0.92f, 0.78f, 0.50f, 1f) },
            new SolPlanetInfo { Name = "Earth", World = WorldId.Earth, IsHomeWorld = true, AnchorLocal = Vector3.zero, Radius = 0f, AccentColor = new Color(0.25f, 0.55f, 0.90f, 1f) },
            new SolPlanetInfo { Name = "Mars [Martian Home]", World = WorldId.Mars, IsHomeWorld = true, AnchorLocal = Vector3.zero, Radius = 0f, AccentColor = new Color(0.76f, 0.27f, 0.05f, 1f) },
            new SolPlanetInfo { Name = "Jupiter", World = WorldId.Jupiter, IsHomeWorld = true, AnchorLocal = Vector3.zero, Radius = 0f, AccentColor = new Color(0.85f, 0.55f, 0.30f, 1f) },
            new SolPlanetInfo { Name = "Saturn", World = WorldId.Saturn, IsHomeWorld = true, AnchorLocal = Vector3.zero, Radius = 0f, AccentColor = new Color(0.88f, 0.78f, 0.55f, 1f) },
            new SolPlanetInfo { Name = "Uranus", World = WorldId.Uranus, IsHomeWorld = true, AnchorLocal = Vector3.zero, Radius = 0f, AccentColor = new Color(0.45f, 0.85f, 0.88f, 1f) },
            new SolPlanetInfo { Name = "Neptune", World = WorldId.Neptune, IsHomeWorld = true, AnchorLocal = Vector3.zero, Radius = 0f, AccentColor = new Color(0.20f, 0.35f, 0.90f, 1f) },
            new SolPlanetInfo { Name = "Pluto", World = WorldId.Pluto, IsHomeWorld = true, AnchorLocal = Vector3.zero, Radius = 0f, AccentColor = new Color(0.75f, 0.80f, 0.85f, 1f) },
        };

        /// <summary>2026-12-12 (build #377 — Sol planet
        /// worlds): every Sol planet is a world now, so the
        /// planet's centre is its own world's space arrival
        /// point. Kept (not deleted) so existing index-based
        /// callers keep compiling; the #375 Mars-anchor sphere
        /// centre is gone.</summary>
        public static Vector3 SolPlanetCenter(int index)
        {
            return JumpGateSystem.SpaceArrivalPositionFor(SolPlanets[index].World);
        }

        /// <summary>2026-12-12 (build #377 — Sol planet
        /// worlds): arrival point for a Sol planet — its own
        /// world's space arrival point, same as every other
        /// homeworld. Kept for existing callers.</summary>
        public static Vector3 SolPlanetArrival(int index)
        {
            return JumpGateSystem.SpaceArrivalPositionFor(SolPlanets[index].World);
        }

        /// <summary>The system a world belongs to, by name.
        /// Every world is in exactly one system, so the
        /// fallback never fires. 2026-12-08 (build #260): ten
        /// systems now — SystemFor loops over Systems, so the
        /// seven new worlds are picked up automatically.
        /// 2026-12-08 (build #264): eleven systems now — the
        /// Shima System is picked up the same way.
        /// 2026-12-08 (build #266): twelve systems now — the
        /// Aqua System is picked up the same way.
        /// 2026-12-09 (build #307): fifteen systems now — the
        /// Vossk / Nivelian / Midorian Systems are picked up
        /// the same way, and Shima's second member (Pirate2)
        /// resolves to "Shima System" here.</summary>
        public static string SystemFor(WorldId world)
        {
            for (int i = 0; i < Systems.Length; i++)
            {
                for (int j = 0; j < Systems[i].Members.Length; j++)
                {
                    if (Systems[i].Members[j] == world)
                    {
                        return Systems[i].Name;
                    }
                }
            }
            return "Outpost System";
        }

        /// <summary>The system a world belongs to, as its
        /// Systems entry (index -1 when the world is in no
        /// system — never for the twenty worlds).</summary>
        public static int SystemIndexFor(WorldId world)
        {
            for (int i = 0; i < Systems.Length; i++)
            {
                for (int j = 0; j < Systems[i].Members.Length; j++)
                {
                    if (Systems[i].Members[j] == world)
                    {
                        return i;
                    }
                }
            }
            return -1;
        }

        // --- neighboring planets (build #379 / v371 piece 1,
        // Jesse 2026-12-12: "multi-planet systems — neighboring
        // planets visible from space area; lock onto distant
        // planet, choose travel directly, like GoF2") ---
        //
        // The neighbor set of a world is every OTHER member of
        // every multi-planet system the world belongs to.
        // Terran is the one world in two systems (Sol lists it
        // as "Earth [Terran Home World]", Astere as "Eden
        // Prime" — the same WorldId.Terran), so its sky carries
        // the union: the eight other Sol planets plus the four
        // other Astere worlds. That keeps the view reciprocal —
        // Vossk space shows Eden Prime, so Eden Prime's space
        // shows Vossk Outpost back. Single-planet systems
        // contribute nothing. No new static state: this is a
        // pure read of Systems at call time, so there is no
        // static-initializer ordering to get wrong, and no
        // WorldId / save data changes.
        public struct NeighborPlanetInfo
        {
            public WorldId World;
            // Short display name for the in-space label: the
            // system MemberNames entry with any bracketed
            // qualifier stripped ("Earth [Terran Home World]"
            // -> "Earth", "Mars [Martian Home]" -> "Mars";
            // "Vossk Outpost" / "Kaamo World" pass through).
            public string Name;
            public string SystemName;
        }

        /// <summary>The neighboring planets visible from a
        /// world's space area, in system order then member
        /// order, de-duplicated by world. Empty for a world in
        /// no multi-planet system.</summary>
        public static NeighborPlanetInfo[] NeighborPlanetsFor(WorldId host)
        {
            System.Collections.Generic.List<NeighborPlanetInfo> neighbors =
                new System.Collections.Generic.List<NeighborPlanetInfo>();
            for (int i = 0; i < Systems.Length; i++)
            {
                SystemInfo system = Systems[i];
                if (system.Members.Length < 2)
                {
                    continue;
                }
                bool hostIsMember = false;
                for (int j = 0; j < system.Members.Length; j++)
                {
                    if (system.Members[j] == host)
                    {
                        hostIsMember = true;
                        break;
                    }
                }
                if (!hostIsMember)
                {
                    continue;
                }
                for (int j = 0; j < system.Members.Length; j++)
                {
                    WorldId member = system.Members[j];
                    if (member == host)
                    {
                        continue;
                    }
                    bool alreadyListed = false;
                    for (int k = 0; k < neighbors.Count; k++)
                    {
                        if (neighbors[k].World == member)
                        {
                            alreadyListed = true;
                            break;
                        }
                    }
                    if (alreadyListed)
                    {
                        continue;
                    }
                    neighbors.Add(new NeighborPlanetInfo
                    {
                        World = member,
                        Name = ShortMemberName(system.MemberNames[j]),
                        SystemName = system.Name,
                    });
                }
            }
            return neighbors.ToArray();
        }

        private static string ShortMemberName(string memberName)
        {
            int bracket = memberName.IndexOf(" [");
            return bracket > 0 ? memberName.Substring(0, bracket) : memberName;
        }

        /// <summary>A world's canonical accent colour (its
        /// Homeworlds row), white for a world with no row.
        /// The neighbor-planet atmosphere tint reads this.</summary>
        public static Color AccentColorFor(WorldId world)
        {
            for (int i = 0; i < Homeworlds.Length; i++)
            {
                if (Homeworlds[i].Id == world)
                {
                    return Homeworlds[i].AccentColor;
                }
            }
            return Color.white;
        }

        // --- the corridor ---
        // 2026-12-07 (build #251): the whole space layer moved
        // rigidly by (-9550, +550), so every corridor edge moved
        // with the boxes — the gaps are still 18,000 m wide, the
        // worlds still 20,000 m apart, the boxes still 2000 m
        // wide. Terran space box ends x -550; Vossk space box
        // starts x 17450. Between them is 18,000 m of deep space.
        public static float CorridorMinX { get { return -550f - WorldData.OriginX; } }
        public static float CorridorMaxX { get { return 17450f - WorldData.OriginX; } }
        // The clamp while in transit spans BOTH space boxes
        // (Terran -2550..-550, Vossk 17450..19450).
        public static float TransitClampMinX { get { return -2550f - WorldData.OriginX; } }
        public static float TransitClampMaxX { get { return 19450f - WorldData.OriginX; } }
        // 2026-12-05 (build #144 — Void homeworld): the second
        // corridor. Vossk space box ends x 19450; Void space
        // box starts x 37450 (centre 38450 ± 1000). Same 18,000 m
        // of deep space; the clamp spans both boxes (17450..39450).
        public static float CorridorMinXVoid { get { return 19450f - WorldData.OriginX; } }
        public static float CorridorMaxXVoid { get { return 37450f - WorldData.OriginX; } }
        public static float TransitClampMinXVoid { get { return 17450f - WorldData.OriginX; } }
        public static float TransitClampMaxXVoid { get { return 39450f - WorldData.OriginX; } }
        // 2026-12-06 (build #186 — Martian Prime): the third
        // corridor. Void space box ends x 39450; Mars space box
        // starts x 57450 (centre 58450 ± 1000). Same 18,000 m
        // of deep space; the clamp spans both boxes (37450..59450).
        public static float CorridorMinXMars { get { return 39450f - WorldData.OriginX; } }
        public static float CorridorMaxXMars { get { return 57450f - WorldData.OriginX; } }
        public static float TransitClampMinXMars { get { return 37450f - WorldData.OriginX; } }
        public static float TransitClampMaxXMars { get { return 59450f - WorldData.OriginX; } }
        // 2026-12-08 (build #257): three more corridors, same
        // 18,000 m gaps. Mars↔Nivelian 59450..77450,
        // Nivelian↔Midorian 79450..97450, Midorian↔Pirate
        // 99450..117450. SpaceEnvironment.BuildCorridorStars
        // needs the same three gaps — it lives in
        // SpaceEnvironment.cs, owned by another agent (see the
        // #257 handoff note, not this file).
        public static float CorridorMinXNivelian { get { return 59450f - WorldData.OriginX; } }
        public static float CorridorMaxXNivelian { get { return 77450f - WorldData.OriginX; } }
        public static float TransitClampMinXNivelian { get { return 57450f - WorldData.OriginX; } }
        public static float TransitClampMaxXNivelian { get { return 79450f - WorldData.OriginX; } }
        public static float CorridorMinXMidorian { get { return 79450f - WorldData.OriginX; } }
        public static float CorridorMaxXMidorian { get { return 97450f - WorldData.OriginX; } }
        public static float TransitClampMinXMidorian { get { return 77450f - WorldData.OriginX; } }
        public static float TransitClampMaxXMidorian { get { return 99450f - WorldData.OriginX; } }
        public static float CorridorMinXPirate { get { return 99450f - WorldData.OriginX; } }
        public static float CorridorMaxXPirate { get { return 117450f - WorldData.OriginX; } }
        public static float TransitClampMinXPirate { get { return 97450f - WorldData.OriginX; } }
        public static float TransitClampMaxXPirate { get { return 119450f - WorldData.OriginX; } }
        // 2026-12-08 (build #260): seven more corridors, same
        // 18,000 m gaps. Pirate↔Octopod 119450..137450,
        // Octopod↔Grey 139450..157450, Grey↔Bobolian
        // 159450..177450, Bobolian↔Ceti 179450..197450,
        // Ceti↔Leonid 199450..217450, Leonid↔Occular
        // 219450..237450, Occular↔Old Ones 239450..257450.
        // SpaceEnvironment.BuildCorridorStars needs the same
        // seven gaps — it lives in SpaceEnvironment.cs, owned
        // by another agent. CorridorMin/MaxXFor and
        // TransitClampMin/MaxXFor are arithmetic (see below),
        // so they cover the new worlds with no new branches.
        public static float CorridorMinXOctopod { get { return 119450f - WorldData.OriginX; } }
        public static float CorridorMaxXOctopod { get { return 137450f - WorldData.OriginX; } }
        public static float TransitClampMinXOctopod { get { return 117450f - WorldData.OriginX; } }
        public static float TransitClampMaxXOctopod { get { return 139450f - WorldData.OriginX; } }
        public static float CorridorMinXGrey { get { return 139450f - WorldData.OriginX; } }
        public static float CorridorMaxXGrey { get { return 157450f - WorldData.OriginX; } }
        public static float TransitClampMinXGrey { get { return 137450f - WorldData.OriginX; } }
        public static float TransitClampMaxXGrey { get { return 159450f - WorldData.OriginX; } }
        public static float CorridorMinXBobolian { get { return 159450f - WorldData.OriginX; } }
        public static float CorridorMaxXBobolian { get { return 177450f - WorldData.OriginX; } }
        public static float TransitClampMinXBobolian { get { return 157450f - WorldData.OriginX; } }
        public static float TransitClampMaxXBobolian { get { return 179450f - WorldData.OriginX; } }
        public static float CorridorMinXCeti { get { return 179450f - WorldData.OriginX; } }
        public static float CorridorMaxXCeti { get { return 197450f - WorldData.OriginX; } }
        public static float TransitClampMinXCeti { get { return 177450f - WorldData.OriginX; } }
        public static float TransitClampMaxXCeti { get { return 199450f - WorldData.OriginX; } }
        public static float CorridorMinXLeonid { get { return 199450f - WorldData.OriginX; } }
        public static float CorridorMaxXLeonid { get { return 217450f - WorldData.OriginX; } }
        public static float TransitClampMinXLeonid { get { return 197450f - WorldData.OriginX; } }
        public static float TransitClampMaxXLeonid { get { return 219450f - WorldData.OriginX; } }
        public static float CorridorMinXOccular { get { return 219450f - WorldData.OriginX; } }
        public static float CorridorMaxXOccular { get { return 237450f - WorldData.OriginX; } }
        public static float TransitClampMinXOccular { get { return 217450f - WorldData.OriginX; } }
        public static float TransitClampMaxXOccular { get { return 239450f - WorldData.OriginX; } }
        public static float CorridorMinXOldOnes { get { return 239450f - WorldData.OriginX; } }
        public static float CorridorMaxXOldOnes { get { return 257450f - WorldData.OriginX; } }
        public static float TransitClampMinXOldOnes { get { return 237450f - WorldData.OriginX; } }
        public static float TransitClampMaxXOldOnes { get { return 259450f - WorldData.OriginX; } }
        // 2026-12-08 (build #264): one more corridor, same
        // 18,000 m gap. Old Ones↔Kaamo 259450..277450.
        // SpaceEnvironment.BuildCorridorStars needs the same
        // gap — it lives in SpaceEnvironment.cs, owned by
        // another agent. CorridorMin/MaxXFor and
        // TransitClampMin/MaxXFor are arithmetic (see below),
        // so they cover the new world with no new branches.
        public static float CorridorMinXKaamo { get { return 259450f - WorldData.OriginX; } }
        public static float CorridorMaxXKaamo { get { return 277450f - WorldData.OriginX; } }
        public static float TransitClampMinXKaamo { get { return 257450f - WorldData.OriginX; } }
        public static float TransitClampMaxXKaamo { get { return 279450f - WorldData.OriginX; } }
        // 2026-12-08 (build #266): one more corridor, same
        // 18,000 m gap. Kaamo↔Water 279450..297450 (pattern:
        // (offset_N − 550)..(offset_{N+1} − 2550)).
        // SpaceEnvironment.BuildCorridorStars needs the same
        // gap — it lives in SpaceEnvironment.cs, owned by
        // another agent. CorridorMin/MaxXFor and
        // TransitClampMin/MaxXFor are arithmetic (see below),
        // so they cover the new world with no new branches.
        public static float CorridorMinXWater { get { return 279450f - WorldData.OriginX; } }
        public static float CorridorMaxXWater { get { return 297450f - WorldData.OriginX; } }
        public static float TransitClampMinXWater { get { return 277450f - WorldData.OriginX; } }
        public static float TransitClampMaxXWater { get { return 299450f - WorldData.OriginX; } }
        // 2026-12-09 (build #307): four more corridors, same
        // 18,000 m gaps. Water↔Vossk2 299450..317450,
        // Vossk2↔Nivelian2 319450..337450,
        // Nivelian2↔Midorian2 339450..357450,
        // Midorian2↔Pirate2 359450..377450. Consts are named
        // after the UPPER world of each gap (same rule as the
        // existing consts). SpaceEnvironment.BuildCorridorStars
        // needs the same four gaps — it lives in
        // SpaceEnvironment.cs, owned by another agent.
        // CorridorMin/MaxXFor and TransitClampMin/MaxXFor are
        // arithmetic (see below), so they cover the new worlds
        // with no new branches.
        public static float CorridorMinXVossk2 { get { return 299450f - WorldData.OriginX; } }
        public static float CorridorMaxXVossk2 { get { return 317450f - WorldData.OriginX; } }
        public static float TransitClampMinXVossk2 { get { return 297450f - WorldData.OriginX; } }
        public static float TransitClampMaxXVossk2 { get { return 319450f - WorldData.OriginX; } }
        public static float CorridorMinXNivelian2 { get { return 319450f - WorldData.OriginX; } }
        public static float CorridorMaxXNivelian2 { get { return 337450f - WorldData.OriginX; } }
        public static float TransitClampMinXNivelian2 { get { return 317450f - WorldData.OriginX; } }
        public static float TransitClampMaxXNivelian2 { get { return 339450f - WorldData.OriginX; } }
        public static float CorridorMinXMidorian2 { get { return 339450f - WorldData.OriginX; } }
        public static float CorridorMaxXMidorian2 { get { return 357450f - WorldData.OriginX; } }
        public static float TransitClampMinXMidorian2 { get { return 337450f - WorldData.OriginX; } }
        public static float TransitClampMaxXMidorian2 { get { return 359450f - WorldData.OriginX; } }
        public static float CorridorMinXPirate2 { get { return 359450f - WorldData.OriginX; } }
        public static float CorridorMaxXPirate2 { get { return 377450f - WorldData.OriginX; } }
        public static float TransitClampMinXPirate2 { get { return 357450f - WorldData.OriginX; } }
        public static float TransitClampMaxXPirate2 { get { return 379450f - WorldData.OriginX; } }
        // 2026-12-12 (build #377 — Sol planet worlds): seven
        // more corridors, same 18,000 m gaps.
        // Pirate2↔Mercury 379450..397450, Mercury↔Venus
        // 399450..417450, Venus↔Jupiter 419450..437450,
        // Jupiter↔Saturn 439450..457450, Saturn↔Uranus
        // 459450..477450, Uranus↔Neptune 479450..497450,
        // Neptune↔Pluto 499450..517450. Consts are named
        // after the UPPER world of each gap (same rule as the
        // existing consts). SpaceEnvironment.BuildCorridorStars
        // needs the same seven gaps — it lives in
        // SpaceEnvironment.cs, owned by another agent.
        // CorridorMin/MaxXFor and TransitClampMin/MaxXFor are
        // arithmetic (see below), so they cover the new worlds
        // with no new branches.
        public static float CorridorMinXMercury { get { return 379450f - WorldData.OriginX; } }
        public static float CorridorMaxXMercury { get { return 397450f - WorldData.OriginX; } }
        public static float TransitClampMinXMercury { get { return 377450f - WorldData.OriginX; } }
        public static float TransitClampMaxXMercury { get { return 399450f - WorldData.OriginX; } }
        public static float CorridorMinXVenus { get { return 399450f - WorldData.OriginX; } }
        public static float CorridorMaxXVenus { get { return 417450f - WorldData.OriginX; } }
        public static float TransitClampMinXVenus { get { return 397450f - WorldData.OriginX; } }
        public static float TransitClampMaxXVenus { get { return 419450f - WorldData.OriginX; } }
        public static float CorridorMinXJupiter { get { return 419450f - WorldData.OriginX; } }
        public static float CorridorMaxXJupiter { get { return 437450f - WorldData.OriginX; } }
        public static float TransitClampMinXJupiter { get { return 417450f - WorldData.OriginX; } }
        public static float TransitClampMaxXJupiter { get { return 439450f - WorldData.OriginX; } }
        public static float CorridorMinXSaturn { get { return 439450f - WorldData.OriginX; } }
        public static float CorridorMaxXSaturn { get { return 457450f - WorldData.OriginX; } }
        public static float TransitClampMinXSaturn { get { return 437450f - WorldData.OriginX; } }
        public static float TransitClampMaxXSaturn { get { return 459450f - WorldData.OriginX; } }
        public static float CorridorMinXUranus { get { return 459450f - WorldData.OriginX; } }
        public static float CorridorMaxXUranus { get { return 477450f - WorldData.OriginX; } }
        public static float TransitClampMinXUranus { get { return 457450f - WorldData.OriginX; } }
        public static float TransitClampMaxXUranus { get { return 479450f - WorldData.OriginX; } }
        public static float CorridorMinXNeptune { get { return 479450f - WorldData.OriginX; } }
        public static float CorridorMaxXNeptune { get { return 497450f - WorldData.OriginX; } }
        public static float TransitClampMinXNeptune { get { return 477450f - WorldData.OriginX; } }
        public static float TransitClampMaxXNeptune { get { return 499450f - WorldData.OriginX; } }
        public static float CorridorMinXPluto { get { return 499450f - WorldData.OriginX; } }
        public static float CorridorMaxXPluto { get { return 517450f - WorldData.OriginX; } }
        public static float TransitClampMinXPluto { get { return 497450f - WorldData.OriginX; } }
        public static float TransitClampMaxXPluto { get { return 519450f - WorldData.OriginX; } }
        // 2026-12-13 (build #383 — Earth separate world):
        // Pluto<->Earth corridor, same 18,000 m gap recipe.
        public static float CorridorMinXEarth { get { return 519450f - WorldData.OriginX; } }
        public static float CorridorMaxXEarth { get { return 537450f - WorldData.OriginX; } }
        public static float TransitClampMinXEarth { get { return 517450f - WorldData.OriginX; } }
        public static float TransitClampMaxXEarth { get { return 539450f - WorldData.OriginX; } }
        // 2026-12-15 (build #390 / v382 — Dune system): the
        // widest transit clamp now ends at Sikun (offset
        // 1,020,000, clamp max = offset - 550, same recipe as
        // Earth). KahdorJump's portal-centre clamp reads this.
        public static float TransitClampMaxXDuneLast { get { return 1019450f - WorldData.OriginX; } }
        // Build #402: widest clamp ends at Bervegor
        // (offset 3,700,000, clamp max = offset - 550).
        public static float TransitClampMaxXGof2Last { get { return 3699450f - WorldData.OriginX; } }
        // Build #403: widest clamp ends at Rupture
        // (offset 4,200,000, clamp max = offset - 550).
        public static float TransitClampMaxXNeoxLast { get { return 4199450f - WorldData.OriginX; } }
        public static float TransitClampMaxXExtraLast { get { return 9299450f - WorldData.OriginX; } }

        /// <summary>Corridor (deep-space gap) between two worlds:
        /// Terran↔Vossk -550..17450, Vossk↔Void 19450..37450,
        /// Terran↔Void the whole span -550..37450 (a direct trip
        /// flies straight through Vossk space). The pair is
        /// unordered — (a, b) and (b, a) give the same gap.
        /// 2026-12-06 (build #186 — Martian Prime): Void↔Mars
        /// 39450..57450, Vossk↔Mars 19450..57450, Terran↔Mars the
        /// whole span -550..57450 (a direct trip flies straight
        /// through Vossk and Void space).
        /// 2026-12-07 (build #251): the whole space layer moved
        /// rigidly by (-9550, +550) — the old gaps were
        /// 9000..27000 / 29000..47000 / 49000..67000.</summary>
        public static float CorridorMinXFor(WorldId from, WorldId to)
        {
            // 2026-12-08 (build #257): arithmetic — the gap
            // starts at the lower world's space-box east edge
            // (centre + 1000). Same answers as the old if-chain
            // for every existing pair, and it covers adjacent
            // and non-adjacent spans alike (a direct trip flies
            // straight through the worlds in between).
            WorldId lo = WorldData.WorldOffsetFor(from) <= WorldData.WorldOffsetFor(to) ? from : to;
            return JumpGateSystem.SpaceCenterXFor(lo) + JumpGateSystem.SpaceHalfExtentFor(lo);
        }

        public static float CorridorMaxXFor(WorldId from, WorldId to)
        {
            // 2026-12-08 (build #257): arithmetic — the gap
            // ends at the higher world's space-box west edge
            // (centre - 1000). Same answers as the old if-chain
            // for every existing pair.
            WorldId hi = WorldData.WorldOffsetFor(from) >= WorldData.WorldOffsetFor(to) ? from : to;
            return JumpGateSystem.SpaceCenterXFor(hi) - JumpGateSystem.SpaceHalfExtentFor(hi);
        }

        /// <summary>Transit clamp (both space boxes) for a trip
        /// between two worlds: Terran↔Vossk -2550..19450,
        /// Vossk↔Void 17450..39450, Terran↔Void the whole span
        /// -2550..39450. 2026-12-06 (build #186 — Martian Prime):
        /// Void↔Mars 37450..59450, Vossk↔Mars 17450..59450,
        /// Terran↔Mars the whole span -2550..59450.
        /// 2026-12-07 (build #251): the whole space layer moved
        /// rigidly by (-9550, +550) — the old clamps were
        /// 7000..29000 / 27000..49000 / 47000..69000.</summary>
        public static float TransitClampMinXFor(WorldId from, WorldId to)
        {
            // 2026-12-08 (build #257): arithmetic — the clamp
            // starts at the lower world's space-box west edge
            // (centre - 1000). Same answers as the old if-chain
            // for every existing pair.
            WorldId lo = WorldData.WorldOffsetFor(from) <= WorldData.WorldOffsetFor(to) ? from : to;
            return JumpGateSystem.SpaceCenterXFor(lo) - JumpGateSystem.SpaceHalfExtentFor(lo);
        }

        public static float TransitClampMaxXFor(WorldId from, WorldId to)
        {
            // 2026-12-08 (build #257): arithmetic — the clamp
            // ends at the higher world's space-box east edge
            // (centre + 1000). Same answers as the old if-chain
            // for every existing pair.
            WorldId hi = WorldData.WorldOffsetFor(from) >= WorldData.WorldOffsetFor(to) ? from : to;
            return JumpGateSystem.SpaceCenterXFor(hi) + JumpGateSystem.SpaceHalfExtentFor(hi);
        }

        /// <summary>True while a cross-world trip is active. Set
        /// by TargetLockSystem on trip start, cleared on trip
        /// end / cancel. The trip owns the corridor while it is
        /// set (see the file doc above).</summary>
        public static bool InTransit { get; set; }

        // 2026-12-05 (build #145 — Void homeworld): the trip's
        // pair, while InTransit. The transit clamp is per-pair
        // (TransitClampMin/MaxXFor) — the trip start sets both,
        // the trip end / cancel clears them with InTransit, so
        // the clamp code never has to guess which corridor the
        // trip is flying. Defaults are the original pair
        // (Terran<->Vossk), so any stale read behaves exactly
        // like the old constants.
        public static WorldId TransitFrom { get; set; } = WorldId.Terran;
        public static WorldId TransitTo { get; set; } = WorldId.Vossk;

        /// <summary>2026-12-08 (build #262 — wingmen): the wingman
        /// re-spawn hook for a world change / Khador jump. Call this
        /// when CurrentWorld flips (trip end / gate arrival): the live
        /// squad despawns in the old world and re-spawns in Formation
        /// at the arrival point — wingmen do not fly the corridor
        /// themselves (design §4.2). WingmanManager also polls
        /// CurrentWorld every frame, so a caller that cannot reach
        /// this hook still gets the re-spawn; this is the explicit
        /// hook for the trip state machine to call directly.</summary>
        public static void NotifyWorldChanged()
        {
            WingmanManager.OnWorldChanged();
        }

        /// <summary>Is this position in the corridor — in space,
        /// between the two space boxes? True for a trip flyer AND
        /// for a player who took over mid-corridor: the space
        /// clamp reads this, not the trip flag, so taking over
        /// mid-corridor can never snap the player back to the
        /// origin box.</summary>
        public static bool IsInCorridor(Vector3 pos)
        {
            // 2026-12-05 (build #145 — Void homeworld): TWO gaps
            // now — Terran<->Vossk (-550..17450) and Vossk<->Void
            // (19450..37450). The Vossk space box (17450..19450)
            // sits BETWEEN the gaps, so a player in Vossk space
            // is not "in the corridor" — the two ranges are
            // checked separately, never as one -550..37450 span.
            // 2026-12-06 (build #186 — Martian Prime): THREE gaps
            // — Void<->Mars (39450..57450) joins them, the Void
            // space box (37450..39450) sitting between the second
            // and third gaps the same way.
            // 2026-12-08 (build #257): SIX gaps now —
            // Mars↔Nivelian (59450..77450), Nivelian↔Midorian
            // (79450..97450) and Midorian↔Pirate (99450..117450)
            // join the first three. Each world's space box sits
            // between its two gaps, so a player in a world's
            // space is not "in the corridor" — the ranges are
            // checked separately, never as one span.
            // 2026-12-08 (build #260): THIRTEEN gaps now —
            // Pirate↔Octopod (119450..137450), Octopod↔Grey
            // (139450..157450), Grey↔Bobolian (159450..177450),
            // Bobolian↔Ceti (179450..197450), Ceti↔Leonid
            // (199450..217450), Leonid↔Occular (219450..237450)
            // and Occular↔Old Ones (239450..257450) join the
            // first six, same shape.
            // 2026-12-08 (build #264): FOURTEEN gaps now —
            // Old Ones↔Kaamo (259450..277450) joins the
            // thirteen, same shape.
            // 2026-12-08 (build #266): FIFTEEN gaps now —
            // Kaamo↔Water (279450..297450) joins the
            // fourteen, same shape.
            // 2026-12-09 (build #307): NINETEEN gaps now —
            // Water↔Vossk2 (299450..317450),
            // Vossk2↔Nivelian2 (319450..337450),
            // Nivelian2↔Midorian2 (339450..357450) and
            // Midorian2↔Pirate2 (359450..377450) join the
            // fifteen, same shape.
            // 2026-12-12 (build #377 — Sol planet worlds):
            // TWENTY-SIX gaps now — Pirate2↔Mercury
            // (379450..397450), Mercury↔Venus
            // (399450..417450), Venus↔Jupiter
            // (419450..437450), Jupiter↔Saturn
            // (439450..457450), Saturn↔Uranus
            // (459450..477450), Uranus↔Neptune
            // (479450..497450) and Neptune↔Pluto
            // (499450..517450) join the nineteen, same shape.
            return JumpGateSystem.IsInSpace
                && ((pos.x > CorridorMinX && pos.x < CorridorMaxX)
                    || (pos.x > CorridorMinXVoid && pos.x < CorridorMaxXVoid)
                    || (pos.x > CorridorMinXMars && pos.x < CorridorMaxXMars)
                    || (pos.x > CorridorMinXNivelian && pos.x < CorridorMaxXNivelian)
                    || (pos.x > CorridorMinXMidorian && pos.x < CorridorMaxXMidorian)
                    || (pos.x > CorridorMinXPirate && pos.x < CorridorMaxXPirate)
                    || (pos.x > CorridorMinXOctopod && pos.x < CorridorMaxXOctopod)
                    || (pos.x > CorridorMinXGrey && pos.x < CorridorMaxXGrey)
                    || (pos.x > CorridorMinXBobolian && pos.x < CorridorMaxXBobolian)
                    || (pos.x > CorridorMinXCeti && pos.x < CorridorMaxXCeti)
                    || (pos.x > CorridorMinXLeonid && pos.x < CorridorMaxXLeonid)
                    || (pos.x > CorridorMinXOccular && pos.x < CorridorMaxXOccular)
                    || (pos.x > CorridorMinXOldOnes && pos.x < CorridorMaxXOldOnes)
                    || (pos.x > CorridorMinXKaamo && pos.x < CorridorMaxXKaamo)
                    || (pos.x > CorridorMinXWater && pos.x < CorridorMaxXWater)
                    || (pos.x > CorridorMinXVossk2 && pos.x < CorridorMaxXVossk2)
                    || (pos.x > CorridorMinXNivelian2 && pos.x < CorridorMaxXNivelian2)
                    || (pos.x > CorridorMinXMidorian2 && pos.x < CorridorMaxXMidorian2)
                    || (pos.x > CorridorMinXPirate2 && pos.x < CorridorMaxXPirate2)
                    || (pos.x > CorridorMinXMercury && pos.x < CorridorMaxXMercury)
                    || (pos.x > CorridorMinXVenus && pos.x < CorridorMaxXVenus)
                    || (pos.x > CorridorMinXJupiter && pos.x < CorridorMaxXJupiter)
                    || (pos.x > CorridorMinXSaturn && pos.x < CorridorMaxXSaturn)
                    || (pos.x > CorridorMinXUranus && pos.x < CorridorMaxXUranus)
                    || (pos.x > CorridorMinXNeptune && pos.x < CorridorMaxXNeptune)
                    || (pos.x > CorridorMinXPluto && pos.x < CorridorMaxXPluto)
                    || (pos.x > CorridorMinXEarth && pos.x < CorridorMaxXEarth) // build #383
                    || IsInDuneCorridor(pos.x)); // build #390
        }

        // 2026-12-15 (build #390 / v382 — Dune system): the 24
        // Dune gaps, arithmetic like the pair helpers — the gap
        // before Dune planet i runs offset-22550 .. offset-2550
        // (Earth<->Arrakis 537450..557450, then one per planet
        // pair). Each planet's space box sits between its gaps,
        // same shape as every enumerated gap above.
        private static bool IsInDuneCorridor(float x)
        {
            // Build #402: generic-planet gaps, Dune then GoF2.
            // v616: <= (not <) — the gap before Eden Prime
            // (470) is i = 442, one past GenericWorldCount,
            // because Void Boss / Black Hole occupy the two
            // offsets the generic count skips.
            for (int i = 0; i <= WorldData.GenericWorldCount; i++)
            {
                float offset = WorldData.DuneFirstOffsetX + i * 20000f;
                if (x > offset - 22550f && x < offset - 2550f)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Build #409 (Jesse: going to space from other
        /// planets kept switching to Mars space): the clamp span
        /// for a ship sitting in a corridor with no trip active —
        /// the two space boxes flanking THAT corridor, from the
        /// ship's logical X. Corridor k (between world k and
        /// k+1) runs k*20000-550 .. k*20000+17450 logical; the
        /// span covers both boxes, k*20000-2550 ..
        /// (k+1)*20000-550, in render space. The old fixed
        /// Terran..Mars widest span rendered far west of any
        /// post-Mars world after the #407 floating origin, so
        /// the clamp snapped the ship into Mars' box and the
        /// reconcile adopted Mars. Terran corridor: -2550..
        /// 19450 logical, byte-identical to the old span.</summary>
        public static void CorridorClampSpanForPosition(
            Vector3 pos, out float minX, out float maxX)
        {
            float logicalX = pos.x + WorldData.OriginX;
            int k = Mathf.FloorToInt((logicalX + 550f) / 20000f);
            if (k < 0) k = 0;
            // v616 (Jesse 2026-12-29 — Black Hole / Void Boss
            // travel landed at DEEP Kappa Aquarian): the cap
            // was still 464 from the 466-world galaxy, so any
            // corridor past DEEP Kappa Aquarian (465) — to
            // Void Boss (466), The Black Hole (467), Stranger
            // Things (468), Tortuga (469) or Eden Prime (470)
            // — clamped the ship back to x 9,299,450, the east
            // edge of DEEP Kappa Aquarian's space box, and the
            // reconcile adopted that world. 471 worlds now:
            // corridors run k = 0..469.
            if (k > 469) k = 469;
            minX = k * 20000f - 2550f - WorldData.OriginX;
            maxX = (k + 1) * 20000f - 550f - WorldData.OriginX;
        }

        /// <summary>Is this position in the corridor for one
        /// pair — the deep-space gap between `from` and `to`?
        /// The pair-aware form of IsInCorridor, for callers that
        /// know the trip (the trip state machine, the clamp):
        /// Terran<->Vossk -550..17450, Vossk<->Void 19450..37450,
        /// Terran<->Void the whole span -550..37450.</summary>
        public static bool IsInCorridorFor(Vector3 pos, WorldId from, WorldId to)
        {
            return JumpGateSystem.IsInSpace
                && pos.x > CorridorMinXFor(from, to) && pos.x < CorridorMaxXFor(from, to);
        }

        /// <summary>The destination world's spawn pad: Terran
        /// PlayerSpawn (-580, 12, -580), Vossk the same point
        /// +20,000 m X (19420, 12, -580). The trip's final leg
        /// lands here — Leg 2 engages the Dusthaven garage, whose
        /// zone centre is the pad.</summary>
        public static Vector3 SpawnPadFor(WorldId world)
        {
            return WorldData.PlayerSpawn
                + new Vector3(WorldData.WorldOffsetFor(world), 0f, 0f);
        }

        /// <summary>Is this position inside the given world's
        /// space box (the 2000x2000 m box around its station)?</summary>
        public static bool IsInWorldSpace(Vector3 pos, WorldId world)
        {
            if (!JumpGateSystem.IsInSpace)
            {
                return false;
            }
            float centreX = JumpGateSystem.SpaceCenterXFor(world);
            // 2026-12-07 (build #251): the box is centred on
            // SpaceCenterZ (550) now, not on z=0 — the whole
            // space layer moved rigidly by (-9550, +550).
            float half = JumpGateSystem.SpaceHalfExtentFor(world);
            return Mathf.Abs(pos.x - centreX) <= half
                && Mathf.Abs(pos.z - JumpGateSystem.SpaceCenterZ) <= half;
        }

        /// <summary>Is this position on the given world's ground
        /// (land or ocean — not underground, not in space, and
        /// inside that world's ocean rect)? The trip-completion
        /// test: a player who took over during Leg 2 and landed
        /// on the pad by hand is still in the new world.</summary>
        public static bool IsInWorldGround(Vector3 pos, WorldId world)
        {
            if (JumpGateSystem.IsInSpace || MineGateway.IsUnderground)
            {
                return false;
            }
            return WorldData.WorldForX(pos.x) == world
                && pos.x >= WorldData.OceanMinXFor(world)
                && pos.x <= WorldData.OceanMaxXFor(world)
                && pos.z >= WorldData.OceanMinZFor(world)
                && pos.z <= WorldData.OceanMaxZFor(world);
        }
    }
}
