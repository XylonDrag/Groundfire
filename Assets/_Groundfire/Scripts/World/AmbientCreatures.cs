// Groundfire — ambient creatures (2026-11-29, Jesse: ocean marine
// life + mainland flying creatures, "the animals will be NPCs and
// will remain neutral").
//
// The creatures are ambient NPC life, NOT combat NPCs: they have no
// colliders, no VehicleHealth and no NpcAI, and they never appear in
// NpcSpawner.GetLiveNpcs() — so guns cannot hit them (VehicleWeapon
// only damages through VehicleHealth), missiles cannot lock them
// (lock targets come from GetLiveNpcs), the 3-hit hostility rule and
// the police trigger can never touch them. Neutral is structural,
// not a flag — "for now" costs nothing to keep, and if Jesse ever
// wants them hostile it is a deliberate new system, not a flip.
//
// What lives where (all code-built from primitives, one combined mesh
// + one material per kind, shared across instances — 408 creatures
// in Terran and 408 in Vossk since #306 added the 153 Deep sea
// creatures to Vossk too, 333 sea creatures in each of the 12
// new ocean worlds (sea-only: fish 120 + sharks 25 + whales 20
// + Deep 153 + subs 15). #273 added the 153 Deep kinds (the
// old "175" was the pre-#201 count —
// #201 added 80 sea creatures so fish/sharks/whales live at all
// depths, see below), ~408 draw calls in Terran, no per-frame
// allocation; 2026-11-30, Jesse: 5x neutral population in the ocean
// — fish/sharks/whales/submersibles x5, sky kinds unchanged):
//   Fish (120, 6 schools of 20): shallow water by the bridge, over the
//     trench, open ocean east — and mid, deep and very-deep schools by
//     the east/west water stations and in the trench, so fish live at
//     every depth from -3 m to -1000 m (2026-12-06, build #201 —
//     Jesse: fish at all depths). Each school owns one depth zone;
//     the roamer school follows the player in depth too, so there
//     are fish at any depth he dives to, down to the seabed.
//   Sharks (25, 5 per patrol home): patrolling the bridge line
//     (-5..-45 m, build #75) plus mid (-45..-250 m) and deep
//     (-250..-600 m) homes by the north/east water stations (#201).
//   Whales (20, 5 per deep centre): deep water over the trench /
//     south-east (-50..-170 m, slow, build #75) plus deep
//     (-170..-600 m) and very-deep (-600..-1000 m) centres by the
//     west water station and in the trench (#201).
//   Deep sea creatures (2026-12-08, build #273 — Jesse: Deep sea
//     creatures as sea creatures): 153 per Terran world, all from
//     Deep's own files (data/3d/*.m3g, shared Creatures/fx.png
//     atlas). Bone shark REPLACES the Quaternius Terran shark
//     (5.45 m, not 4.00 m — faithful Deep size, flagged for Jesse);
//     tooth whale REPLACES the jeremy Terran whale (12.00 m);
//     Deep anglerfish REPLACES the Quaternius Vossk anglerfish and
//     is also a new Terran kind; fish swarm is a NEW kind (14-fish
//     cluster, not a Fish replace). 11 more new animals (devilfish,
//     marlin, jellyfish, nautilus, manta, gulper eel, colorsquid,
//     goliath shrimp, loricate-turtle, aquar) + 5 algae as static
//     zero-drift ambient kinds (mid-water, not seabed-anchored).
//     Every ocean world since build #306 (Jesse: same sea
//     animals everywhere) — Vossk keeps its green alien
//     animals AND gains the Deep kinds. Sea creatures:
//     165 -> 318 per ocean world.
//   Birds (10): flocks over the mainland towns + world centre, 30-80 m.
//   Pteranodons (4): soaring over the mainland, 60-150 m; one pair
//     orbits the sky station so the hangar view there has flying
//     animals outside the doors, as Jesse asked.
//   Sky flyers (4): ships/vehicles circling the sky station at
//     195-225 m — the sky-station hangar view's flying traffic.
//   Submersibles (15): underwater craft circling the underwater
//     station pad, dive band -955..-995 m (2026-11-30: was
//     -29961..-29985 m — moved up with the pad to -1000 m; same
//     11-39 m above the pad as before; 2026-12-03, build #75:
//     the band is now 5-45 m above the pad and the subs dive and
//     ascend through it instead of holding one depth) — the
//     water-station hangar view's underwater traffic, next to the
//     marine life. 2026-11-30, Jesse: 5x neutral population — 15
//     subs, all inside the original 11-39 m band above the pad
//     (radius 25-45 m, heights -987/-975/-963 m, cycled by modulo).
//   Land animals (2026-11-30, Jesse: land creatures, real 3D
//     models; 2026-12-04, build #118 — Jesse: bigger, more land
//     animals): Deer (18), Wolf (12), Fox (18) at 2x scale —
//     wandering beside the roads on circular paths, following
//     the terrain height (grounded). Models by Quaternius, CC0.
//   Sky birds (2026-11-30, Jesse: sky creatures, real 3D
//     models): FlyingEagle (3) and FlyingGull (6) — soaring over
//     the mainland + sky station like the pteranodons. Eagle by
//     Google Data Arts Team (CC-BY 3.0), gull by Poly by Google
//     (CC-BY 3.0). See CreatureModelSpec below for sources;
//     every model is credited in CreditsUI.cs.
//   Mine creatures (2026-11-30, Jesse: giant rats + moles
//     running around the tunnels): GiantRat (8) and GiantMole
//     (6) — they exist ONLY while the player is underground
//     (spawn on MineGateway.IsUnderground, despawn quietly when
//     it goes false), follow closed waypoint loops along the
//     tunnel-grid centrelines (never free wander — a circle
//     would cut through solid rock between tunnels), and ground
//     on MineGateway.UndergroundHeightAt every frame. Rat by
//     jeremy (CC-BY 3.0, Poly Pizza), mole by Gobkit (CC0 1.0);
//     both credited in CreditsUI.cs.
//
// Movement is cheap circular drift: each creature orbits a home
// centre at its own radius/speed with a vertical bob. Water kinds
// (fish, sharks, whales, submersibles) additionally run a slow
// depth cycle on top of the bob (2026-12-03, build #75 — Jesse:
// NPCs that dive and ascend in the water): each picks a target
// depth inside its band, swims to it, holds, picks again, pitching
// nose-down on a dive and nose-up on an ascend, never above
// WaterY - 2 m and never below the seabed + 3 m. No AI, no
// steering, no collision. They keep swimming/flying while the player
// is in a garage (Update runs regardless), so the hangar views stay
// alive: rig sees ocean + bridge (+ fish/sharks below the deck),
// sky sees flyers + pteranodons, water sees submersibles + fish.
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public class CreatureSpawner : MonoBehaviour
    {
        private static readonly Dictionary<WorldId, CreatureSpawner> s_instances =
            new Dictionary<WorldId, CreatureSpawner>();
        public static CreatureSpawner Instance
        {
            get { return InstanceFor(WorldId.Terran); }
        }

        public static CreatureSpawner InstanceFor(WorldId world)
        {
            CreatureSpawner found;
            return s_instances.TryGetValue(world, out found) ? found : null;
        }

        /// <summary>How many ambient creatures exist (verify scripts).</summary>
        public static int CreatureCount
        {
            get
            {
                CreatureSpawner terran = InstanceFor(WorldId.Terran);
                return terran != null ? terran.creatures.Count : 0;
            }
        }

        /// <summary>
        /// The submersibles circling the underwater station pad
        /// (2026-11-30, Jesse: bubbles like Deep Odyssey — they
        /// leave bubble trails, so OceanBubbles needs their
        /// transforms). Null before the spawner exists.
        /// </summary>
        public static IReadOnlyList<Transform> SubmersibleTransforms
        {
            get { return SubmersibleTransformsFor(WorldId.Terran); }
        }

        /// <summary>The submersibles of one world's ocean (OceanBubbles routes by the camera's world).</summary>
        public static IReadOnlyList<Transform> SubmersibleTransformsFor(WorldId world)
        {
            CreatureSpawner spawner = InstanceFor(world);
            return spawner != null ? spawner.submersibles : null;
        }

        /// <summary>
        /// 2026-12-05 (build #129 — Jesse: sonar while diving):
        /// one water creature as the sonar sees it — its kind
        /// label ("Fish" / "Shark" / "Whale" / "Submersible")
        /// and its live transform (the sonar reads the position
        /// every refresh, so the blip follows the animal). Only
        /// the four water kinds ever appear: land, sky and mine
        /// creatures are never water, and the mine creatures live
        /// in a separate list. Read-only: the sonar never moves
        /// or hides a creature through this.
        /// </summary>
        public struct WaterCreatureContact
        {
            public string Label;
            public Transform Transform;
        }

        /// <summary>
        /// 2026-12-05 (build #129 — Jesse: sonar while diving):
        /// fills the caller's list with this world's water
        /// creatures (cleared first — no allocation per call).
        /// A world whose spawner does not exist yet yields an
        /// empty list, never a null.
        /// </summary>
        public static void CollectWaterContacts(WorldId world, List<WaterCreatureContact> outContacts)
        {
            outContacts.Clear();
            CreatureSpawner spawner = InstanceFor(world);
            if (spawner == null)
            {
                return;
            }
            for (int i = 0; i < spawner.creatures.Count; i++)
            {
                Creature c = spawner.creatures[i];
                if (c.kind != Kind.Fish && c.kind != Kind.Shark
                    && c.kind != Kind.Whale && c.kind != Kind.Submersible
                    && c.kind != Kind.VosskFish && c.kind != Kind.VosskAngler
                    && c.kind != Kind.VosskWhale
                    // 2026-12-08 (build #273): Deep sea creatures.
                    && c.kind != Kind.DeepAnglerfish && c.kind != Kind.DeepDevilfish
                    && c.kind != Kind.DeepMarlin && c.kind != Kind.DeepJellyfish
                    && c.kind != Kind.DeepNautilus && c.kind != Kind.DeepManta
                    && c.kind != Kind.DeepGulperEel && c.kind != Kind.DeepColorsquid
                    && c.kind != Kind.DeepGoliathShrimp && c.kind != Kind.DeepLoricateTurtle
                    && c.kind != Kind.DeepAquar && c.kind != Kind.DeepFishSwarm
                    && c.kind != Kind.DeepGoldenAlgae && c.kind != Kind.DeepBlueAlgae
                    && c.kind != Kind.DeepBrownAlgae && c.kind != Kind.DeepRedAlgae
                    && c.kind != Kind.DeepGreenAlgae)
                {
                    continue;
                }
                if (c.transform == null)
                {
                    continue;
                }
                WaterCreatureContact contact = new WaterCreatureContact();
                contact.Label = PrettyKindName(c.kind);
                contact.Transform = c.transform;
                outContacts.Add(contact);
            }
        }

        // 2026-12-05 (build #130, Jesse — radar on land and in
        // space): a read-only snapshot of one world's live
        // creatures for the radar scope. Read-only by construction
        // — it copies name + position + flags into the caller's
        // list, never touches the spawn lists, never spawns,
        // despawns, hides or moves anything. InWater marks the
        // underwater kinds (the land radar skips them — the sonar
        // covers the water); IsMine marks the tunnel creatures
        // (they live in the separate mineCreatures list).
        public struct CreatureSnapshot
        {
            public string Name;
            public Vector3 Position;
            public bool InWater;
            public bool IsMine;
        }

        public static void CollectLiveCreatures(WorldId world,
            System.Collections.Generic.List<CreatureSnapshot> results)
        {
            if (results == null)
            {
                return;
            }
            CreatureSpawner spawner = InstanceFor(world);
            if (spawner == null)
            {
                return;
            }
            for (int i = 0; i < spawner.creatures.Count; i++)
            {
                Creature c = spawner.creatures[i];
                Vector3 pos = c.transform != null ? c.transform.position : c.centre;
                results.Add(new CreatureSnapshot
                {
                    Name = PrettyKindName(c.kind),
                    Position = pos,
                    InWater = IsWaterKind(c.kind),
                    IsMine = false,
                });
            }
            for (int i = 0; i < spawner.mineCreatures.Count; i++)
            {
                Creature c = spawner.mineCreatures[i];
                Vector3 pos = c.transform != null ? c.transform.position : c.centre;
                results.Add(new CreatureSnapshot
                {
                    Name = PrettyKindName(c.kind),
                    Position = pos,
                    InWater = false,
                    IsMine = true,
                });
            }
        }

        private static bool IsWaterKind(Kind kind)
        {
            return kind == Kind.Fish || kind == Kind.Shark
                || kind == Kind.Whale || kind == Kind.Submersible
                || kind == Kind.VosskFish || kind == Kind.VosskAngler
                || kind == Kind.VosskWhale
                // 2026-12-08 (build #273): Deep sea creatures.
                || kind == Kind.DeepAnglerfish || kind == Kind.DeepDevilfish
                || kind == Kind.DeepMarlin || kind == Kind.DeepJellyfish
                || kind == Kind.DeepNautilus || kind == Kind.DeepManta
                || kind == Kind.DeepGulperEel || kind == Kind.DeepColorsquid
                || kind == Kind.DeepGoliathShrimp || kind == Kind.DeepLoricateTurtle
                || kind == Kind.DeepAquar || kind == Kind.DeepFishSwarm
                || kind == Kind.DeepGoldenAlgae || kind == Kind.DeepBlueAlgae
                || kind == Kind.DeepBrownAlgae || kind == Kind.DeepRedAlgae
                || kind == Kind.DeepGreenAlgae;
        }

        /// <summary>True when (x, z) is over real water: outside the
        /// land rect AND the terrain below the surface. A height-only
        /// test is WRONG — 29.8% of the land rect sits below WaterY
        /// (measured, build #170) and OceanCarve never touches the
        /// land rect, so a dry hollow on land reads as "water" to
        /// SampleHeight alone. That is the bug that put sharks on
        /// land in v324/v325 (build #332): the X/Z clamp, the Y
        /// backstop and the roamer re-home all used the height test,
        /// so a shark over a hollow kept its dive depth and floated
        /// above dry sand. OceanBuilder.IsInOcean is the same rule
        /// for a 3D position (its doc warns about land hollows);
        /// this is its 2D form — the creature's own Y is what is
        /// being decided, so the test must not depend on it.</summary>
        private static bool IsWaterAt(float x, float z)
        {
            return OceanBuilder.IsOutsideLandRect(x, z)
                && TerrainGenerator.SampleHeight(x, z) < OceanBuilder.WaterY;
        }

        private static string PrettyKindName(Kind kind)
        {
            switch (kind)
            {
                case Kind.Fish: return "Fish";
                case Kind.Shark: return "Shark";
                case Kind.Whale: return "Whale";
                case Kind.Bird: return "Bird";
                case Kind.Pterodactyl: return "Pteranodon";
                case Kind.SkyFlyer: return "Sky Flyer";
                case Kind.Submersible: return "Submersible";
                case Kind.Deer: return "Deer";
                case Kind.Wolf: return "Wolf";
                case Kind.Fox: return "Fox";
                case Kind.FlyingEagle: return "Flying Eagle";
                case Kind.FlyingGull: return "Flying Gull";
                case Kind.GiantRat: return "Giant Rat";
                case Kind.GiantMole: return "Giant Mole";
                case Kind.VosskGrazer: return "Alien Grazer";
                case Kind.VosskPredator: return "Alien Raptor";
                case Kind.VosskScuttler: return "Alien Frog";
                case Kind.VosskFish: return "Alien Fish";
                case Kind.VosskAngler: return "Alien Angler";
                case Kind.VosskWhale: return "Alien Whale";
                // 2026-12-08 (build #273): Deep sea creatures.
                case Kind.DeepAnglerfish: return "Anglerfish";
                case Kind.DeepDevilfish: return "Devilfish";
                case Kind.DeepMarlin: return "Marlin";
                case Kind.DeepJellyfish: return "Jellyfish";
                case Kind.DeepNautilus: return "Nautilus";
                case Kind.DeepManta: return "Manta Ray";
                case Kind.DeepGulperEel: return "Gulper Eel";
                case Kind.DeepColorsquid: return "Colorsquid";
                case Kind.DeepGoliathShrimp: return "Goliath Shrimp";
                case Kind.DeepLoricateTurtle: return "Loricate-turtle";
                case Kind.DeepAquar: return "Aquar";
                case Kind.DeepFishSwarm: return "Fish Swarm";
                case Kind.DeepGoldenAlgae: return "Golden Algae";
                case Kind.DeepBlueAlgae: return "Blue Algae";
                case Kind.DeepBrownAlgae: return "Brown Algae";
                case Kind.DeepRedAlgae: return "Red Algae";
                case Kind.DeepGreenAlgae: return "Green Algae";
                default: return kind.ToString();
            }
        }

        // 2026-12-02 (galaxy map, build 18 — Vossk copy): one
        // ambient population per world — same counts, same homes,
        // offset +20,000 m X. Awake runs synchronously inside
        // AddComponent, so EnsureVossk stages the world in
        // s_createWorld first and Awake consumes it (same pattern as
        // NpcSpawner). The Terran instance is built by
        // TerrainGenerator.Awake with the default (Terran).
        private static WorldId s_createWorld = WorldId.Terran;

        /// <summary>Which world's ambient population this spawns.</summary>
        public WorldId World { get; private set; }

        public static void EnsureVossk()
        {
            if (InstanceFor(WorldId.Vossk) != null)
            {
                return;
            }
            s_createWorld = WorldId.Vossk;
            GameObject go = new GameObject("CreatureSpawnerVossk");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-08 (build #306 — Jesse: sea animals for
        // every ocean world): one ambient population per
        // world — same counts, same homes, offset +NivelianOffsetX X.
        // Awake runs synchronously inside AddComponent, so
        // EnsureNivelian stages the world in s_createWorld first
        // and Awake consumes it (same pattern as
        // NpcSpawner). Sea-only (see SpawnAll).
        public static void EnsureNivelian()
        {
            if (InstanceFor(WorldId.Nivelian) != null)
            {
                return;
            }
            s_createWorld = WorldId.Nivelian;
            GameObject go = new GameObject("CreatureSpawnerNivelian");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-08 (build #306 — Jesse: sea animals for
        // every ocean world): one ambient population per
        // world — same counts, same homes, offset +MidorianOffsetX X.
        // Awake runs synchronously inside AddComponent, so
        // EnsureMidorian stages the world in s_createWorld first
        // and Awake consumes it (same pattern as
        // NpcSpawner). Sea-only (see SpawnAll).
        public static void EnsureMidorian()
        {
            if (InstanceFor(WorldId.Midorian) != null)
            {
                return;
            }
            s_createWorld = WorldId.Midorian;
            GameObject go = new GameObject("CreatureSpawnerMidorian");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-08 (build #306 — Jesse: sea animals for
        // every ocean world): one ambient population per
        // world — same counts, same homes, offset +PirateOffsetX X.
        // Awake runs synchronously inside AddComponent, so
        // EnsurePirate stages the world in s_createWorld first
        // and Awake consumes it (same pattern as
        // NpcSpawner). Sea-only (see SpawnAll).
        public static void EnsurePirate()
        {
            if (InstanceFor(WorldId.Pirate) != null)
            {
                return;
            }
            s_createWorld = WorldId.Pirate;
            GameObject go = new GameObject("CreatureSpawnerPirate");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-08 (build #306 — Jesse: sea animals for
        // every ocean world): one ambient population per
        // world — same counts, same homes, offset +OctopodOffsetX X.
        // Awake runs synchronously inside AddComponent, so
        // EnsureOctopod stages the world in s_createWorld first
        // and Awake consumes it (same pattern as
        // NpcSpawner). Sea-only (see SpawnAll).
        public static void EnsureOctopod()
        {
            if (InstanceFor(WorldId.Octopod) != null)
            {
                return;
            }
            s_createWorld = WorldId.Octopod;
            GameObject go = new GameObject("CreatureSpawnerOctopod");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-08 (build #306 — Jesse: sea animals for
        // every ocean world): one ambient population per
        // world — same counts, same homes, offset +GreyOffsetX X.
        // Awake runs synchronously inside AddComponent, so
        // EnsureGrey stages the world in s_createWorld first
        // and Awake consumes it (same pattern as
        // NpcSpawner). Sea-only (see SpawnAll).
        public static void EnsureGrey()
        {
            if (InstanceFor(WorldId.Grey) != null)
            {
                return;
            }
            s_createWorld = WorldId.Grey;
            GameObject go = new GameObject("CreatureSpawnerGrey");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-08 (build #306 — Jesse: sea animals for
        // every ocean world): one ambient population per
        // world — same counts, same homes, offset +BobolianOffsetX X.
        // Awake runs synchronously inside AddComponent, so
        // EnsureBobolian stages the world in s_createWorld first
        // and Awake consumes it (same pattern as
        // NpcSpawner). Sea-only (see SpawnAll).
        public static void EnsureBobolian()
        {
            if (InstanceFor(WorldId.Bobolian) != null)
            {
                return;
            }
            s_createWorld = WorldId.Bobolian;
            GameObject go = new GameObject("CreatureSpawnerBobolian");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-08 (build #306 — Jesse: sea animals for
        // every ocean world): one ambient population per
        // world — same counts, same homes, offset +CetiOffsetX X.
        // Awake runs synchronously inside AddComponent, so
        // EnsureCeti stages the world in s_createWorld first
        // and Awake consumes it (same pattern as
        // NpcSpawner). Sea-only (see SpawnAll).
        public static void EnsureCeti()
        {
            if (InstanceFor(WorldId.Ceti) != null)
            {
                return;
            }
            s_createWorld = WorldId.Ceti;
            GameObject go = new GameObject("CreatureSpawnerCeti");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-08 (build #306 — Jesse: sea animals for
        // every ocean world): one ambient population per
        // world — same counts, same homes, offset +LeonidOffsetX X.
        // Awake runs synchronously inside AddComponent, so
        // EnsureLeonid stages the world in s_createWorld first
        // and Awake consumes it (same pattern as
        // NpcSpawner). Sea-only (see SpawnAll).
        public static void EnsureLeonid()
        {
            if (InstanceFor(WorldId.Leonid) != null)
            {
                return;
            }
            s_createWorld = WorldId.Leonid;
            GameObject go = new GameObject("CreatureSpawnerLeonid");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-08 (build #306 — Jesse: sea animals for
        // every ocean world): one ambient population per
        // world — same counts, same homes, offset +OccularOffsetX X.
        // Awake runs synchronously inside AddComponent, so
        // EnsureOccular stages the world in s_createWorld first
        // and Awake consumes it (same pattern as
        // NpcSpawner). Sea-only (see SpawnAll).
        public static void EnsureOccular()
        {
            if (InstanceFor(WorldId.Occular) != null)
            {
                return;
            }
            s_createWorld = WorldId.Occular;
            GameObject go = new GameObject("CreatureSpawnerOccular");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-08 (build #306 — Jesse: sea animals for
        // every ocean world): one ambient population per
        // world — same counts, same homes, offset +OldOnesOffsetX X.
        // Awake runs synchronously inside AddComponent, so
        // EnsureOldOnes stages the world in s_createWorld first
        // and Awake consumes it (same pattern as
        // NpcSpawner). Sea-only (see SpawnAll).
        public static void EnsureOldOnes()
        {
            if (InstanceFor(WorldId.OldOnes) != null)
            {
                return;
            }
            s_createWorld = WorldId.OldOnes;
            GameObject go = new GameObject("CreatureSpawnerOldOnes");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-08 (build #306 — Jesse: sea animals for
        // every ocean world): one ambient population per
        // world — same counts, same homes, offset +KaamoOffsetX X.
        // Awake runs synchronously inside AddComponent, so
        // EnsureKaamo stages the world in s_createWorld first
        // and Awake consumes it (same pattern as
        // NpcSpawner). Sea-only (see SpawnAll).
        public static void EnsureKaamo()
        {
            if (InstanceFor(WorldId.Kaamo) != null)
            {
                return;
            }
            s_createWorld = WorldId.Kaamo;
            GameObject go = new GameObject("CreatureSpawnerKaamo");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-08 (build #306 — Jesse: sea animals for
        // every ocean world): Water World's ambient population
        // — same sea counts, same homes, offset +WaterOffsetX.
        // Sea-only (see SpawnAll): Water has no land at all.
        public static void EnsureWater()
        {
            if (InstanceFor(WorldId.Water) != null)
            {
                return;
            }
            s_createWorld = WorldId.Water;
            GameObject go = new GameObject("CreatureSpawnerWater");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-09 (build #307 — Vossk System): the Vossk2
        // ambient population — same sea counts, same homes,
        // offset +Vossk2OffsetX. Sea-only (see SpawnAll).
        public static void EnsureVossk2()
        {
            if (InstanceFor(WorldId.Vossk2) != null)
            {
                return;
            }
            s_createWorld = WorldId.Vossk2;
            GameObject go = new GameObject("CreatureSpawnerVossk2");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-09 (build #307 — Nivelian System): the
        // Nivelian2 ambient population — same sea counts, same
        // homes, offset +Nivelian2OffsetX. Sea-only (see SpawnAll).
        public static void EnsureNivelian2()
        {
            if (InstanceFor(WorldId.Nivelian2) != null)
            {
                return;
            }
            s_createWorld = WorldId.Nivelian2;
            GameObject go = new GameObject("CreatureSpawnerNivelian2");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-09 (build #307 — Midorian System): the
        // Midorian2 ambient population — same sea counts, same
        // homes, offset +Midorian2OffsetX. Sea-only (see SpawnAll).
        public static void EnsureMidorian2()
        {
            if (InstanceFor(WorldId.Midorian2) != null)
            {
                return;
            }
            s_createWorld = WorldId.Midorian2;
            GameObject go = new GameObject("CreatureSpawnerMidorian2");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-09 (build #307 — Shima System): the Pirate2
        // ambient population — same sea counts, same homes,
        // offset +Pirate2OffsetX. Sea-only (see SpawnAll).
        public static void EnsurePirate2()
        {
            if (InstanceFor(WorldId.Pirate2) != null)
            {
                return;
            }
            s_createWorld = WorldId.Pirate2;
            GameObject go = new GameObject("CreatureSpawnerPirate2");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Mercury
        // ambient population — same sea counts, same homes, offset
        // +MercuryOffsetX. Sea-only (see SpawnAll: seaOnly is every
        // world but Terran/Vossk), like Kaamo.
        public static void EnsureMercury()
        {
            if (InstanceFor(WorldId.Mercury) != null)
            {
                return;
            }
            s_createWorld = WorldId.Mercury;
            GameObject go = new GameObject("CreatureSpawnerMercury");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Venus
        // ambient population — same sea counts, same homes, offset
        // +VenusOffsetX. Sea-only (see SpawnAll: seaOnly is every
        // world but Terran/Vossk), like Kaamo.
        public static void EnsureVenus()
        {
            if (InstanceFor(WorldId.Venus) != null)
            {
                return;
            }
            s_createWorld = WorldId.Venus;
            GameObject go = new GameObject("CreatureSpawnerVenus");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Jupiter
        // ambient population — same sea counts, same homes, offset
        // +JupiterOffsetX. Sea-only (see SpawnAll: seaOnly is every
        // world but Terran/Vossk), like Kaamo.
        public static void EnsureJupiter()
        {
            if (InstanceFor(WorldId.Jupiter) != null)
            {
                return;
            }
            s_createWorld = WorldId.Jupiter;
            GameObject go = new GameObject("CreatureSpawnerJupiter");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Saturn
        // ambient population — same sea counts, same homes, offset
        // +SaturnOffsetX. Sea-only (see SpawnAll: seaOnly is every
        // world but Terran/Vossk), like Kaamo.
        public static void EnsureSaturn()
        {
            if (InstanceFor(WorldId.Saturn) != null)
            {
                return;
            }
            s_createWorld = WorldId.Saturn;
            GameObject go = new GameObject("CreatureSpawnerSaturn");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Uranus
        // ambient population — same sea counts, same homes, offset
        // +UranusOffsetX. Sea-only (see SpawnAll: seaOnly is every
        // world but Terran/Vossk), like Kaamo.
        public static void EnsureUranus()
        {
            if (InstanceFor(WorldId.Uranus) != null)
            {
                return;
            }
            s_createWorld = WorldId.Uranus;
            GameObject go = new GameObject("CreatureSpawnerUranus");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Neptune
        // ambient population — same sea counts, same homes, offset
        // +NeptuneOffsetX. Sea-only (see SpawnAll: seaOnly is every
        // world but Terran/Vossk), like Kaamo.
        public static void EnsureNeptune()
        {
            if (InstanceFor(WorldId.Neptune) != null)
            {
                return;
            }
            s_createWorld = WorldId.Neptune;
            GameObject go = new GameObject("CreatureSpawnerNeptune");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Pluto
        // ambient population — same sea counts, same homes, offset
        // +PlutoOffsetX. Sea-only (see SpawnAll: seaOnly is every
        // world but Terran/Vossk), like Kaamo.
        public static void EnsurePluto()
        {
            if (InstanceFor(WorldId.Pluto) != null)
            {
                return;
            }
            s_createWorld = WorldId.Pluto;
            GameObject go = new GameObject("CreatureSpawnerPluto");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-13 (build #383 — Earth separate world): the Earth
        // ambient population — same counts, same homes, offset
        // +EarthOffsetX. Land + sea like Terran (see SpawnAll:
        // seaOnly excludes Earth), Terran kinds.
        public static void EnsureEarth()
        {
            if (InstanceFor(WorldId.Earth) != null)
            {
                return;
            }
            s_createWorld = WorldId.Earth;
            GameObject go = new GameObject("CreatureSpawnerEarth");
            go.AddComponent<CreatureSpawner>();
        }

        // 2026-12-15 (build #390 / v382 — Dune system): one
        // generic ambient population for all 24 Dune worlds —
        // same sea counts, same homes, offset by the world's
        // WorldOffsetFor (Spawn applies it generically).
        // Sea-only: SpawnAll's seaOnly test is every world but
        // Terran/Vossk/Earth, so Dune takes the Pluto model
        // with no branch needed.
        public static void EnsureDune(WorldId world)
        {
            // Build #392 / v384 (Jesse): Arrakis has no ocean —
            // no sea creature population there; its wildlife is
            // the sandworms in ArrakisDressing.
            if (world == WorldId.Arrakis)
            {
                return;
            }
            if (!WorldData.IsGenericPlanetWorld(world) || InstanceFor(world) != null)
            {
                return;
            }
            s_createWorld = world;
            GameObject go = new GameObject("CreatureSpawner" + world);
            go.AddComponent<CreatureSpawner>();
        }


        // 2026-12-05 (build #151 — Void homeworld): there is
        // deliberately NO EnsureVoid. The Void homeworld has NO
        // ambient population by spec (a lava-ringed cybernetic
        // city has no wildlife) — land, sea, sky and mine kinds
        // alike. No caller can create a Void instance either:
        // s_createWorld is only ever staged by Ensure() (Terran)
        // and EnsureVossk above, and VoidWorld has no creature
        // step. Every reader (CollectWaterContacts,
        // CollectLiveCreatures, SubmersibleTransformsFor, the
        // sonar / radar / fishing / bubbles callers) returns
        // empty for a world with no instance, so Void reads as
        // an empty world, never a Terran population at +40,000 m.

        /// <summary>Hides / restores every world's creatures (GarageUI).</summary>
        public static void SetGarageHiddenAll(bool hidden)
        {
            foreach (CreatureSpawner spawner in s_instances.Values)
            {
                if (spawner != null)
                {
                    spawner.SetGarageHidden(hidden);
                }
            }
        }

        /// <summary>
        /// Creates the spawner GameObject when the scene has none (same
        /// pattern as NpcSpawner.Ensure). Called from
        /// TerrainGenerator.Awake, after OceanBuilder.Ensure(). Idempotent.
        /// </summary>
        public static void Ensure()
        {
            if (InstanceFor(WorldId.Terran) != null)
            {
                return;
            }
            GameObject go = new GameObject("CreatureSpawner");
            go.AddComponent<CreatureSpawner>();
        }

        private enum Kind { Fish, Shark, Whale, Bird, Pterodactyl, SkyFlyer, Submersible,
            Deer, Wolf, Fox, FlyingEagle, FlyingGull, GiantRat, GiantMole,
            // 2026-12-05 (build #139 — Jesse: green alien animals in
            // the Vossk homeworld only): the Vossk kinds replace the
            // Terran kinds role for role — grazer/predator/scuttler
            // on land, fish/angler/whale in the sea. Terran spawns
            // exactly what it spawned before.
            VosskGrazer, VosskPredator, VosskScuttler,
            VosskFish, VosskAngler, VosskWhale,
            // 2026-12-08 (build #273 — Jesse: Deep sea creatures
            // as sea creatures): 17 new kinds — Terran-only
            // until build #306, which spawns them in EVERY
            // ocean world including Vossk (Jesse, 2026-12-08:
            // same sea animals everywhere — see SpawnAll).
            // All named Deep<Name> so fishing's Creature_Fish /
            // Creature_Shark / Creature_Whale prefix match never
            // misreads one as a generic fish/shark/whale.
            DeepAnglerfish, DeepDevilfish, DeepMarlin, DeepJellyfish,
            DeepNautilus, DeepManta, DeepGulperEel, DeepColorsquid,
            DeepGoliathShrimp, DeepLoricateTurtle, DeepAquar,
            DeepFishSwarm, DeepGoldenAlgae, DeepBlueAlgae,
            DeepBrownAlgae, DeepRedAlgae, DeepGreenAlgae }

        // 2026-12-04 (build #118 — Jesse: bigger, more land
        // animals; the 16 land animals were ~5 px from a driving
        // position): all three land kinds at 2x scale — deer 4.0 m
        // long, wolf 3.2 m, fox 2.0 m. Big-game size in real-world
        // terms (a 2x deer is moose-sized), but the proportions are
        // unchanged so they still read as deer/wolf/fox, and at game
        // scale — where the player drives 7 m+ vehicles — 2x is what
        // it takes to see them from the road. Counts tripled and
        // homed beside the roads (see SpawnAll). Water, flying and
        // mine creatures are untouched.
        private const float LandAnimalScale = 2f;

        // ------------------------------------------------------------------
        // Real-model creatures (2026-11-30, Jesse: land/sky/space creatures
        // from downloaded 3D models, credited in CreditsUI.cs). The spec
        // carries everything the spawners need; SpaceEnvironment's space
        // creatures (SpaceWhale, VoidJellyfish) use the same loader, so a
        // model is specified once here. Colours are the converter
        // manifest's per-material sRGB base colours, in submesh order
        // (== the OBJ group order Unity imports). Metallic is capped at
        // 0.35 (no reflection probes — high metallic reads black) and
        // smoothness is 0.5 by default, same rule as the vehicles —
        // EXCEPT fur/feather/skin (2026-12-07, build #217: the land
        // animals rendered as smooth silver/white capsules in Jesse's
        // screenshots — the 0.5 gloss put a broad white specular wash
        // over the flat colours in the desert sun; fur is rough, so
        // those kinds set Smoothness 0.15 and read in their true
        // colours instead).
        // YawOffset: degrees added to the travel yaw. Most models are
        // nose +Z (verified by eye in the three.js previews); the gull
        // is the exception — its head is at -X, tail +X, wings span Z
        // (proven by side + front + top previews), so +90 deg.
        // Height: bbox height in metres; grounded kinds stand on the
        // terrain with the mesh centre at ground + Height/2.
        // ------------------------------------------------------------------
        public struct CreatureModelSpec
        {
            public string Name;          // mesh file name, e.g. "Deer"
            public string Folder;        // Resources folder, e.g. "Creatures/Deer"
            public Color[] Colors;       // per-submesh base colours, manifest order
            public bool[] DoubleSided;   // per-submesh: disable backface culling
            public string TexturePath;   // "" or Resources path of the albedo PNG
            public int TextureIndex;     // submesh the texture belongs to (-1 = none)
            public Color Emissive;       // Color.clear = none, else _EmissionColor
            public float YawOffset;      // deg added to the travel yaw
            public float Height;         // bbox height in metres
            public float Smoothness;     // URP Lit _Smoothness (0.5 default; 0.15 fur)
            // 2026-12-08 (build #273): per-submesh material modes.
            // Additive — the submesh is a glow sprite (Deep anglerfish
            // lure, gulper sac): additive blending, no depth write,
            // GlowColor as base + emission (no _BaseMap — the loader
            // textures exactly one submesh). Cutout — the submesh is
            // a double-sided alpha-cutout quad (Deep algae): _AlphaClip
            // + _Cutoff, texture alpha decides the silhouette. Null
            // (or all-false) = plain opaque URP Lit, as before.
            public bool[] Additive;
            public bool[] Cutout;
            public Color GlowColor;      // Color.clear = none
        }

        public static CreatureModelSpec GetCreatureModelSpec(string name)
        {
            CreatureModelSpec s = new CreatureModelSpec();
            s.TexturePath = "";
            s.TextureIndex = -1;
            s.Emissive = Color.clear;
            s.GlowColor = Color.clear;
            s.YawOffset = 0f;
            s.Smoothness = 0.5f;
            switch (name)
            {
                case "Deer": // Quaternius, Ultimate Animated Animals, CC0 1.0
                    s.Name = "Deer"; s.Folder = "Creatures/Deer"; s.Height = 1.94f;
                    s.Colors = new Color[] {
                        new Color(0.5804f, 0.3882f, 0.2667f), // Main (brown)
                        new Color(0.3000f, 0.2550f, 0.2474f), // Hooves
                        new Color(0.7200f, 0.6645f, 0.5760f), // Main_Light
                        new Color(0.4533f, 0.3032f, 0.2083f), // Main_Dark (antlers)
                        new Color(0.6867f, 0.4593f, 0.3155f), // Eye_Lighter
                        new Color(0.0933f, 0.0933f, 0.0933f), // Eye_Black
                        new Color(0.8667f, 0.8667f, 0.8667f), // Eye_White
                    };
                    s.DoubleSided = new bool[] { true, true, true, true, true, true, true };
                    s.Smoothness = 0.15f; // fur — rough, not glossy (build #217)
                    break;
                case "Wolf": // Quaternius, Ultimate Animated Animals, CC0 1.0
                    s.Name = "Wolf"; s.Folder = "Creatures/Wolf"; s.Height = 0.77f;
                    s.Colors = new Color[] {
                        new Color(0.4664f, 0.4733f, 0.4473f), // Main (grey)
                        new Color(0.1800f, 0.1800f, 0.1800f), // Nose
                        new Color(0.6377f, 0.6467f, 0.6110f), // Main_Light
                        new Color(0.0933f, 0.0933f, 0.0933f), // Eyes_Black
                    };
                    s.DoubleSided = new bool[] { true, true, true, true };
                    s.Smoothness = 0.15f; // fur — rough, not glossy (build #217)
                    break;
                case "Fox": // Quaternius, Ultimate Animated Animals, CC0 1.0
                    s.Name = "Fox"; s.Folder = "Creatures/Fox"; s.Height = 0.46f;
                    s.Colors = new Color[] {
                        new Color(0.7133f, 0.4498f, 0.2623f), // Main (orange)
                        new Color(0.1800f, 0.1800f, 0.1800f), // Black (nose)
                        new Color(0.1800f, 0.1800f, 0.1800f), // Eyes
                        new Color(0.6377f, 0.6467f, 0.6110f), // Main_Light
                        new Color(0.3467f, 0.3467f, 0.3467f), // Grey
                    };
                    s.DoubleSided = new bool[] { true, true, true, true, true };
                    s.Smoothness = 0.15f; // fur — rough, not glossy (build #217)
                    break;
                // 2026-12-05 (build #139 — Jesse: green alien
                // animals in the Vossk homeworld only). The six
                // models are Poly Pizza downloads, converted with
                // the garagevehicles converter (see the MANIFEST.md
                // per model under build139/converted/). All six are
                // flat colours in the source — no texture — so the
                // colours below ARE the in-game colour, in OBJ
                // group order (== material index order). Vossk
                // greens: mid #26A643, bright #20F060, dark
                // #2E6F27. All six are nose +Z (verified from the
                // GLB geometry + the converted previews), so
                // YawOffset stays 0. Heights are the converted
                // bbox heights from the manifests.
                case "VosskGrazer": // Parasaurolophus by Quaternius, CC0 1.0
                    s.Name = "VosskGrazer"; s.Folder = "Creatures/VosskGrazer"; s.Height = 0.958f;
                    s.Colors = new Color[] {
                        new Color(0.1804f, 0.4353f, 0.1529f), // LightYellow (dorsal) -> dark green
                        new Color(0.1490f, 0.6510f, 0.2627f), // Green (body) -> mid green
                        new Color(0.1255f, 0.9412f, 0.3765f), // LightGreen (belly) -> bright green
                        new Color(0.1255f, 0.9412f, 0.3765f), // Red (crest) -> bright green
                    };
                    s.DoubleSided = new bool[] { true, true, true, true };
                    s.Smoothness = 0.15f; // skin — rough, not glossy (build #217)
                    break;
                case "VosskPredator": // Velociraptor by Quaternius, CC0 1.0
                    s.Name = "VosskPredator"; s.Folder = "Creatures/VosskPredator"; s.Height = 0.664f;
                    s.Colors = new Color[] {
                        new Color(0.1255f, 0.9412f, 0.3765f), // LightBrown (dorsal) -> bright green
                        new Color(0.1490f, 0.6510f, 0.2627f), // Brown (body) -> mid green
                        new Color(0.1804f, 0.4353f, 0.1529f), // Black (belly/claws) -> dark green
                    };
                    s.DoubleSided = new bool[] { true, true, true };
                    s.Smoothness = 0.15f; // skin — rough, not glossy (build #217)
                    break;
                case "VosskScuttler": // Frog by jeremy, CC-BY 3.0
                    s.Name = "VosskScuttler"; s.Folder = "Creatures/VosskScuttler"; s.Height = 1.078f;
                    // Already green in the source (body #4CAF50); the
                    // body is set to the exact Vossk mid green, the
                    // eye rings and mouth line keep their own colours.
                    s.Colors = new Color[] {
                        new Color(0.1490f, 0.6510f, 0.2627f), // 4CAF50 (body) -> mid green
                        new Color(0.1000f, 0.1000f, 0.1000f), // 1A1A1A (eyes) kept black
                        new Color(1.0000f, 0.6012f, 0.0000f), // FF9800 (eye rings) kept orange
                        new Color(0.9593f, 0.2478f, 0.1897f), // F44336 (mouth) kept red
                    };
                    s.DoubleSided = new bool[] { false, false, false, false };
                    s.Smoothness = 0.15f; // skin — rough, not glossy (build #217)
                    break;
                case "VosskFish": // Fish (tuna) by Quaternius, CC0 1.0
                    s.Name = "VosskFish"; s.Folder = "Creatures/VosskFish"; s.Height = 0.501f;
                    s.Colors = new Color[] {
                        new Color(0.1255f, 0.9412f, 0.3765f), // Bottom (belly) -> bright green
                        new Color(0.1490f, 0.6510f, 0.2627f), // Top (back) -> mid green
                        new Color(0.1804f, 0.4353f, 0.1529f), // Fins -> dark green
                    };
                    s.DoubleSided = new bool[] { true, true, true };
                    break;
                // 2026-12-08 (build #273 — Jesse: Deep sea
                // creatures as sea creatures): the Vossk patrol
                // predator is now Deep's anglerfish (data/3d/
                // anglerfish_01+02.m3g, combined 2.43 m, Height
                // 1.5278 m — smaller than the 4.0 m Quaternius
                // anglerfish it replaces; faithful Deep size kept).
                // Textured: the opaque body samples the shared
                // Creatures/fx.png atlas (TextureIndex 0, white
                // base); the lure is a crossed-quad glow sprite
                // (submesh 1, additive, cyan — see BuildCreatureMaterials).
                // The Quaternius VosskAngler.obj stays on disk,
                // superseded; its credits entry is removed in
                // CreditsUI.cs. Same case serves Kind.VosskAngler
                // (Vossk) and Kind.DeepAnglerfish (Terran).
                case "DeepAnglerfish": // Fishlabs, Deep 3D Submarine Odyssey (2007)
                    s.Name = "DeepAnglerfish"; s.Folder = "Creatures/DeepAnglerfish"; s.Height = 1.5278f;
                    s.Colors = new Color[] { Color.white, new Color(0f, 1f, 1f) };
                    s.DoubleSided = new bool[] { false, true };
                    s.Additive = new bool[] { false, true };
                    s.GlowColor = new Color(0f, 1f, 1f); // cyan lure
                    s.TexturePath = "Creatures/fx";
                    s.TextureIndex = 0;
                    break;
                case "VosskWhale": // Whale by jeremy, CC-BY 3.0
                    s.Name = "VosskWhale"; s.Folder = "Creatures/VosskWhale"; s.Height = 2.645f;
                    s.Colors = new Color[] {
                        new Color(0.1490f, 0.6510f, 0.2627f), // 039BE5 (body) -> mid green
                        new Color(0.1255f, 0.9412f, 0.3765f), // FFFFFF (belly) -> bright green
                        new Color(0.1000f, 0.1000f, 0.1000f), // 1A1A1A (eye) kept black
                    };
                    s.DoubleSided = new bool[] { false, false, false };
                    break;
                // 2026-12-07 (build #217 — Jesse: the Terran sea animals
                // render as cylinders — the Fish/Shark/Whale are stretched
                // spheres by design). The Terran kinds now load real models
                // through the same LoadModelKind path as the Vossk kinds.
                // TerranFish REUSES the already-staged Vossk mesh (same
                // tuna) with NATURAL colours — so Name/Folder stay the
                // Vossk file; only the spec colours change.
                // 2026-12-08 (build #273): the Terran shark and whale
                // now load Deep meshes instead (DeepBoneShark /
                // DeepToothWhale cases below) — the old TerranShark /
                // TerranWhale cases were deleted with the repoint.
                // The primitive Combine() blocks stay in BuildPrototypes
                // as fallback: LoadModelKind overwrites meshes[kind] only
                // when the mesh actually loads, so a missing mesh can never
                // silently delete the animals.
                case "TerranFish": // Fish (tuna) by Quaternius, CC0 1.0
                    s.Name = "VosskFish"; s.Folder = "Creatures/VosskFish"; s.Height = 0.501f;
                    s.Colors = new Color[] {
                        new Color(0.8500f, 0.8700f, 0.8800f), // Bottom (belly) silver-white
                        new Color(0.1600f, 0.2300f, 0.3300f), // Top (back) dark slate blue
                        new Color(0.2000f, 0.2200f, 0.2500f), // Fins dark grey
                    };
                    s.DoubleSided = new bool[] { true, true, true };
                    break;
                // 2026-12-08 (build #273): the Terran whale is now
                // Deep's tooth whale (data/3d/whale_01+02.m3g,
                // combined 12.00 m — the scale anchor, Height
                // 3.4826 m). Textured (shared Creatures/fx.png
                // atlas, TextureIndex 0, white base). The jeremy
                // whale OBJ stays in place — Kind.VosskWhale still
                // uses it — only this Terran spec repoints.
                case "DeepToothWhale": // Fishlabs, Deep 3D Submarine Odyssey (2007)
                    s.Name = "DeepToothWhale"; s.Folder = "Creatures/DeepToothWhale"; s.Height = 3.4826f;
                    s.Colors = new Color[] { Color.white };
                    s.DoubleSided = new bool[] { false };
                    s.TexturePath = "Creatures/fx";
                    s.TextureIndex = 0;
                    break;
                // 2026-12-08 (build #273): the Terran shark is now
                // Deep's bone shark (data/3d/shark_01+02.m3g,
                // combined 5.4455 m, Height 1.9912 m — 36% over the
                // old 4.00 m Quaternius shark; faithful Deep size
                // kept per the whale anchor, flagged for Jesse's
                // call in build273/wiring/WIRING_NOTES.md).
                // Textured (shared Creatures/fx.png atlas,
                // TextureIndex 0, white base). The Quaternius
                // TerranShark.obj stays on disk, superseded; its
                // credits entry is removed in CreditsUI.cs.
                case "DeepBoneShark": // Fishlabs, Deep 3D Submarine Odyssey (2007)
                    s.Name = "DeepBoneShark"; s.Folder = "Creatures/DeepBoneShark"; s.Height = 1.9912f;
                    s.Colors = new Color[] { Color.white };
                    s.DoubleSided = new bool[] { false };
                    s.TexturePath = "Creatures/fx";
                    s.TextureIndex = 0;
                    break;
                // 2026-12-08 (build #273 — Jesse: Deep sea
                // creatures as sea creatures). All 16 below are NEW
                // Deep kinds — every ocean world since build #306
                // (the old if (!vossk) Terran-only gate was
                // removed by Jesse's instruction). Every one is
                // textured from Deep's
                // own files (data/3d/*.m3g) with the shared
                // Creatures/fx.png atlas (TextureIndex 0, white
                // base — GiantMole precedent); Heights are the
                // staged OBJ bbox Y-extents from
                // build273/converted/manifest.json; nose +Z verified
                // by preview for every animal kind (YawOffset 0).
                case "DeepDevilfish": // Fishlabs, Deep 3D Submarine Odyssey (2007)
                    s.Name = "DeepDevilfish"; s.Folder = "Creatures/DeepDevilfish"; s.Height = 1.2162f;
                    s.Colors = new Color[] { Color.white };
                    s.DoubleSided = new bool[] { false };
                    s.TexturePath = "Creatures/fx";
                    s.TextureIndex = 0;
                    break;
                case "DeepMarlin": // Fishlabs, Deep 3D Submarine Odyssey (2007)
                    s.Name = "DeepMarlin"; s.Folder = "Creatures/DeepMarlin"; s.Height = 1.2202f;
                    s.Colors = new Color[] { Color.white };
                    s.DoubleSided = new bool[] { false };
                    s.TexturePath = "Creatures/fx";
                    s.TextureIndex = 0;
                    break;
                case "DeepJellyfish": // Fishlabs, Deep 3D Submarine Odyssey (2007)
                    // Opaque per the data (white specular, blend 0,
                    // single-sided) — NOT made translucent; a
                    // translucent jellyfish would be a deliberate
                    // deviation, Jesse's call if he wants it. Kept
                    // dome-up: Height 2.0661 m is dome-to-tentacle-tip,
                    // Z-length 0.80 m is the dome diameter.
                    s.Name = "DeepJellyfish"; s.Folder = "Creatures/DeepJellyfish"; s.Height = 2.0661f;
                    s.Colors = new Color[] { Color.white };
                    s.DoubleSided = new bool[] { false };
                    s.TexturePath = "Creatures/fx";
                    s.TextureIndex = 0;
                    break;
                case "DeepNautilus": // Fishlabs, Deep 3D Submarine Odyssey (2007)
                    // Head/eyes +Z, shell at -Z (rear) — already
                    // correct in the staged OBJ, no rotation needed.
                    s.Name = "DeepNautilus"; s.Folder = "Creatures/DeepNautilus"; s.Height = 1.028f;
                    s.Colors = new Color[] { Color.white };
                    s.DoubleSided = new bool[] { false };
                    s.TexturePath = "Creatures/fx";
                    s.TextureIndex = 0;
                    break;
                case "DeepManta": // Fishlabs, Deep 3D Submarine Odyssey (2007)
                    // 5.35 m long, 4.10 m wingspan (X).
                    s.Name = "DeepManta"; s.Folder = "Creatures/DeepManta"; s.Height = 1.8395f;
                    s.Colors = new Color[] { Color.white };
                    s.DoubleSided = new bool[] { false };
                    s.TexturePath = "Creatures/fx";
                    s.TextureIndex = 0;
                    break;
                case "DeepGulperEel": // Fishlabs, Deep 3D Submarine Odyssey (2007)
                    // Glow sac under the head: crossed-quad sprite
                    // (submesh 1, additive, red — see
                    // BuildCreatureMaterials). Body textured as usual.
                    s.Name = "DeepGulperEel"; s.Folder = "Creatures/DeepGulperEel"; s.Height = 0.771f;
                    s.Colors = new Color[] { Color.white, new Color(1f, 0.15f, 0.15f) };
                    s.DoubleSided = new bool[] { false, true };
                    s.Additive = new bool[] { false, true };
                    s.GlowColor = new Color(1f, 0.15f, 0.15f); // red sac
                    s.TexturePath = "Creatures/fx";
                    s.TextureIndex = 0;
                    break;
                case "DeepColorsquid": // Fishlabs, Deep 3D Submarine Odyssey (2007)
                    // Mantle point +Z (leads — squids jet
                    // mantle-first); arms trail to -Z.
                    s.Name = "DeepColorsquid"; s.Folder = "Creatures/DeepColorsquid"; s.Height = 0.9066f;
                    s.Colors = new Color[] { Color.white };
                    s.DoubleSided = new bool[] { false };
                    s.TexturePath = "Creatures/fx";
                    s.TextureIndex = 0;
                    break;
                case "DeepGoliathShrimp": // Fishlabs, Deep 3D Submarine Odyssey (2007)
                    s.Name = "DeepGoliathShrimp"; s.Folder = "Creatures/DeepGoliathShrimp"; s.Height = 1.0523f;
                    s.Colors = new Color[] { Color.white };
                    s.DoubleSided = new bool[] { false };
                    s.TexturePath = "Creatures/fx";
                    s.TextureIndex = 0;
                    break;
                case "DeepLoricateTurtle": // Fishlabs, Deep 3D Submarine Odyssey (2007)
                    // Flippers baked in the rest position under the
                    // shell (hinged in Deep; no rig here).
                    s.Name = "DeepLoricateTurtle"; s.Folder = "Creatures/DeepLoricateTurtle"; s.Height = 1.1616f;
                    s.Colors = new Color[] { Color.white };
                    s.DoubleSided = new bool[] { false };
                    s.TexturePath = "Creatures/fx";
                    s.TextureIndex = 0;
                    break;
                case "DeepAquar": // Fishlabs, Deep 3D Submarine Odyssey (2007)
                    // 5.17 m (NOT the design doc's 12.0 m — that was
                    // a hand target, never a measurement). Frame 0 of
                    // the 8-frame swim cycle baked as a static OBJ;
                    // the cycle is not carried. Trident/head +Z,
                    // tail -Z. A different thing from the drivable
                    // SubAquarius vehicle. No fishing mapping (the
                    // Aquar is not a Deep catch good).
                    s.Name = "DeepAquar"; s.Folder = "Creatures/DeepAquar"; s.Height = 0.9892f;
                    s.Colors = new Color[] { Color.white };
                    s.DoubleSided = new bool[] { true };
                    s.TexturePath = "Creatures/fx";
                    s.TextureIndex = 0;
                    break;
                case "DeepFishSwarm": // Fishlabs, Deep 3D Submarine Odyssey (2007)
                    // Multi-fish cluster (14 fish in 7 close pairs,
                    // 4.31 m across) — a NEW kind, NOT a Fish
                    // REPLACE; TerranFish keeps the Quaternius tuna.
                    s.Name = "DeepFishSwarm"; s.Folder = "Creatures/DeepFishSwarm"; s.Height = 2.6327f;
                    s.Colors = new Color[] { Color.white };
                    s.DoubleSided = new bool[] { false };
                    s.TexturePath = "Creatures/fx";
                    s.TextureIndex = 0;
                    break;
                // Deep algae (Fishlabs, Deep 3D Submarine Odyssey,
                // 2007): static plants, wired as ambient kinds with
                // a zero-radius orbit (no drift — see SpawnAll), NOT
                // as PropPlacer scenery. That scenery alternative is
                // recorded in build273/wiring/WIRING_NOTES.md for
                // Jesse to correct. Single `half`-blend submesh:
                // double-sided crossed cutout quads — Cutout renders
                // the silhouette from the fx.png alpha (_AlphaClip +
                // _Cutoff in BuildCreatureMaterials). Kept upright
                // (long axis stays Y, like kelp); no nose.
                case "DeepGoldenAlgae":
                    s.Name = "DeepGoldenAlgae"; s.Folder = "Creatures/DeepGoldenAlgae"; s.Height = 2.4405f;
                    s.Colors = new Color[] { Color.white };
                    s.DoubleSided = new bool[] { true };
                    s.Cutout = new bool[] { true };
                    s.TexturePath = "Creatures/fx";
                    s.TextureIndex = 0;
                    break;
                case "DeepBlueAlgae":
                    s.Name = "DeepBlueAlgae"; s.Folder = "Creatures/DeepBlueAlgae"; s.Height = 2.2624f;
                    s.Colors = new Color[] { Color.white };
                    s.DoubleSided = new bool[] { true };
                    s.Cutout = new bool[] { true };
                    s.TexturePath = "Creatures/fx";
                    s.TextureIndex = 0;
                    break;
                case "DeepBrownAlgae":
                    s.Name = "DeepBrownAlgae"; s.Folder = "Creatures/DeepBrownAlgae"; s.Height = 2.7683f;
                    s.Colors = new Color[] { Color.white };
                    s.DoubleSided = new bool[] { true };
                    s.Cutout = new bool[] { true };
                    s.TexturePath = "Creatures/fx";
                    s.TextureIndex = 0;
                    break;
                case "DeepRedAlgae":
                    s.Name = "DeepRedAlgae"; s.Folder = "Creatures/DeepRedAlgae"; s.Height = 2.8209f;
                    s.Colors = new Color[] { Color.white };
                    s.DoubleSided = new bool[] { true };
                    s.Cutout = new bool[] { true };
                    s.TexturePath = "Creatures/fx";
                    s.TextureIndex = 0;
                    break;
                case "DeepGreenAlgae":
                    s.Name = "DeepGreenAlgae"; s.Folder = "Creatures/DeepGreenAlgae"; s.Height = 4.5207f;
                    s.Colors = new Color[] { Color.white };
                    s.DoubleSided = new bool[] { true };
                    s.Cutout = new bool[] { true };
                    s.TexturePath = "Creatures/fx";
                    s.TextureIndex = 0;
                    break;
                case "FlyingEagle": // Google Data Arts Team, CC-BY 3.0
                    s.Name = "FlyingEagle"; s.Folder = "Creatures/FlyingEagle"; s.Height = 1.37f;
                    // The model carries its brown/white pattern in vertex
                    // colours (COLOR_0), which Unity's OBJ import ignores;
                    // the material factor is white, so the in-game colour
                    // is eagle brown sampled from those vertex colours.
                    s.Colors = new Color[] { new Color(0.48f, 0.24f, 0.05f) };
                    s.DoubleSided = new bool[] { false };
                    s.Smoothness = 0.15f; // feathers — rough, not glossy (build #217)
                    break;
                case "FlyingGull": // Poly by Google, CC-BY 3.0
                    s.Name = "FlyingGull"; s.Folder = "Creatures/FlyingGull"; s.Height = 0.80f;
                    s.Colors = new Color[] { Color.white };
                    s.DoubleSided = new bool[] { false };
                    s.Smoothness = 0.15f; // feathers — rough, not glossy (build #217)
                    s.TexturePath = "Creatures/FlyingGull/FlyingGull_tex0";
                    s.TextureIndex = 0;
                    s.YawOffset = 90f; // head at -X, tail +X (previews)
                    break;
                case "GiantRat": // jeremy, Poly Pizza, CC-BY 3.0
                    // Manifest (~/workspace/mine_work/GiantRat/MANIFEST.md):
                    // 610 tris, rearing pose, nose +Z (pre-rotated
                    // -90 deg about Y, preview-verified), base
                    // 0.445 x 0.783 x 1.000 m. Colours are the
                    // manifest's per-material sRGB base colours, in
                    // OBJ group order (verified in the .obj:
                    // 455A64, 1A1A1A, BA68C8, CFD8DC). No texture —
                    // flat colours only. YawOffset 0: nose is +Z,
                    // unlike the gull (head -X, +90 deg).
                    s.Name = "GiantRat"; s.Folder = "Creatures/GiantRat"; s.Height = 0.783f;
                    s.Colors = new Color[] {
                        new Color(0.2706f, 0.3529f, 0.3922f), // 455A64 grey body
                        new Color(0.1020f, 0.1020f, 0.1020f), // 1A1A1A black eyes
                        new Color(0.7294f, 0.4078f, 0.7843f), // BA68C8 pink ears/nose
                        new Color(0.8118f, 0.8471f, 0.8627f), // CFD8DC pale feet/tail
                    };
                    s.DoubleSided = new bool[] { false, false, false, false };
                    s.Smoothness = 0.15f; // fur — rough, not glossy (build #217)
                    break;
                case "GiantMole": // Gobkit, free animal pack Vol.5, CC0 1.0
                    // Manifest (~/workspace/mine_work/GiantMole/MANIFEST.md):
                    // 576 tris, one material (lambert1) with a baked
                    // atlas texture, nose +Z (authored facing +Z,
                    // preview-verified: pink nose + digging claw at
                    // +Z, tail at -Z), base 0.538 x 0.353 x 0.500 m.
                    // Converted in bind pose — the GLB's 4 animation
                    // clips were NOT carried into the OBJ, so the
                    // mole scurries as a static pose like the rest.
                    // YawOffset 0: nose is +Z.
                    s.Name = "GiantMole"; s.Folder = "Creatures/GiantMole"; s.Height = 0.353f;
                    s.Colors = new Color[] { Color.white }; // texture carries the colour
                    s.DoubleSided = new bool[] { false };
                    s.Smoothness = 0.15f; // fur — rough, not glossy (build #217)
                    s.TexturePath = "Creatures/GiantMole/GiantMole_tex0";
                    s.TextureIndex = 0;
                    break;
                case "SpaceWhale": // Quaternius, CC0 1.0
                    s.Name = "SpaceWhale"; s.Folder = "Creatures/SpaceWhale"; s.Height = 9.37f;
                    s.Colors = new Color[] {
                        new Color(0.4230f, 0.4270f, 0.5904f), // Top (blue-grey)
                        // 2026-12-07 (build #217): belly deepened 0.71 -> 0.58
                        // — the pale tan clipped to flat white in direct sun.
                        new Color(0.5800f, 0.4500f, 0.2200f), // Bottom (tan belly)
                    };
                    s.DoubleSided = new bool[] { false, false };
                    // 2026-12-07 (build #217 — Jesse: the space whales render
                    // as featureless white or black capsules): the mesh is a
                    // real whale (side/top renders prove it) — the harsh space
                    // light blows the lit side to white and crushes the shadow
                    // side to near-black. A dim blue-grey self-glow floors the
                    // shadow side so the shape keeps definition, same mechanism
                    // as the jellyfish below. Not glow-registered — space has
                    // no day/night cycle to rescale it.
                    s.Emissive = new Color(0.10f, 0.11f, 0.14f);
                    break;
                case "SkyFlyer": // Dragonfly by Poly by Google, CC-BY 3.0
                    s.Name = "SkyFlyer"; s.Folder = "Creatures/SkyFlyer"; s.Height = 0.96f;
                    // 2026-12-07 (build #217): the SkyFlyer was a cube dart
                    // (emissive cyan) — now a real dragonfly, keeping the old
                    // traffic identity: the model's own vivid colours plus a
                    // cyan emissive lift so it still reads against the sky
                    // and glows at night. Double-sided: the wings are thin
                    // membranes. Nose +Z verified (head/wings at glTF +Z).
                    s.Colors = new Color[] {
                        new Color(0.3750f, 0.3740f, 0.3760f), // Black (body)
                        new Color(0.0000f, 0.6620f, 0.9440f), // Blue (wings)
                        new Color(0.0000f, 1.0000f, 0.9390f), // Aqua (abdomen)
                        new Color(0.5210f, 0.0000f, 0.9440f), // Purple (wings)
                    };
                    s.DoubleSided = new bool[] { true, true, true, true };
                    s.Emissive = new Color(0.10f, 0.35f, 0.50f);
                    break;
                case "Pteranodon": // Pteranodon by polyfork.dev, CC BY 4.0
                    s.Name = "Pteranodon"; s.Folder = "Creatures/Pteranodon"; s.Height = 3.1817f;
                    // 2026-12-07 (build #218 — Jesse: use a different
                    // flying reptile): the Pterodactyl kind is now a real
                    // Pteranodon — no artist-made pterodactyl exists free,
                    // and Jesse chose a different flying reptile rather
                    // than the paid Voxel Dinosaurs Pack. Spread soaring
                    // pose baked from the model's own .mjs; 8 vertex-colour
                    // clusters split into 8 groups, OBJ group order, colours
                    // are the model's own (linear COLOR_0 -> sRGB).
                    // Double-sided throughout: the source material is
                    // double-sided and the wing membrane is thin.
                    s.Colors = new Color[] {
                        new Color(0.0000f, 0.0000f, 0.0000f), // 0 eye black
                        new Color(0.2773f, 0.0000f, 0.0000f), // 1 eye mask very dark red
                        new Color(0.6461f, 0.5948f, 0.4702f), // 2 claws brown
                        new Color(0.6926f, 0.3886f, 0.2773f), // 3 membrane dark rust
                        new Color(0.7354f, 0.3886f, 0.3886f), // 4 crest rust red
                        new Color(0.7751f, 0.4702f, 0.3886f), // 5 crest-base red-brown
                        new Color(0.9429f, 0.8475f, 0.7751f), // 6 body cream tan
                        new Color(0.9429f, 0.8808f, 0.8124f), // 7 bill light cream
                    };
                    s.DoubleSided = new bool[] { true, true, true, true, true, true, true, true };
                    s.Smoothness = 0.15f; // skin — rough, not glossy (build #218)
                    break;
                case "VoidJellyfish": // Poly by Google, CC-BY 3.0
                    s.Name = "VoidJellyfish"; s.Folder = "Creatures/VoidJellyfish"; s.Height = 11.03f;
                    s.Colors = new Color[] {
                        new Color(0.8735f, 0.0000f, 0.5788f), // Mat.1 (magenta dome)
                        new Color(0.9888f, 0.5721f, 0.7748f), // Mat (pink)
                        new Color(1.0000f, 0.9396f, 0.9644f), // Mat.2 (pale tentacles)
                    };
                    s.DoubleSided = new bool[] { false, false, false };
                    // Slight self-glow so it reads in dark space (not
                    // glow-registered — the day/night cycle must not
                    // rescale it; space has no day/night).
                    s.Emissive = new Color(0.30f, 0.00f, 0.20f);
                    break;
                default:
                    Debug.LogError("[CreatureSpawner] Unknown creature model: " + name);
                    break;
            }
            return s;
        }

        public static Mesh LoadCreatureMesh(CreatureModelSpec spec)
        {
            Mesh mesh = Resources.Load<Mesh>(spec.Folder + "/" + spec.Name);
            if (mesh == null)
            {
                Debug.LogError("[CreatureSpawner] Model mesh not found at Resources/"
                    + spec.Folder + "/" + spec.Name + " — creature skipped.");
            }
            return mesh;
        }

        /// <summary>
        /// Builds the Material[] for one real-model creature, in the
        /// manifest's material order (== submesh order). Fresh URP Lit
        /// materials (NOT the WorldMaterials cache — double-sided and
        /// emissive flags are per-kind, and cached materials must never
        /// be mutated). If the imported mesh has a different submesh
        /// count than the spec (import surprise), the array is sized to
        /// the mesh and colours repeat from the start.
        /// </summary>
        public static Material[] BuildCreatureMaterials(CreatureModelSpec spec, Mesh mesh)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            if (shader == null)
            {
                Debug.LogError("[CreatureSpawner] No usable shader found for " + spec.Name + ".");
                return new Material[0];
            }
            int count = mesh != null ? mesh.subMeshCount : spec.Colors.Length;
            if (count <= 0)
            {
                count = spec.Colors.Length;
            }
            Material[] mats = new Material[count];
            Texture2D albedo = null;
            if (!string.IsNullOrEmpty(spec.TexturePath))
            {
                albedo = Resources.Load<Texture2D>(spec.TexturePath);
                if (albedo == null)
                {
                    Debug.LogWarning("[CreatureSpawner] Albedo texture not found at Resources/"
                        + spec.TexturePath + " for " + spec.Name + " — flat colour used.");
                }
            }
            for (int i = 0; i < count; i++)
            {
                int ci = spec.Colors.Length > 0 ? i % spec.Colors.Length : 0;
                Material mat = new Material(shader);
                mat.SetColor("_BaseColor", spec.Colors[ci]);
                mat.SetFloat("_Metallic", 0f);
                // 2026-12-07 (build #217): per-spec smoothness — fur/
                // feather/skin kinds set 0.15 (rough), everything else
                // keeps the 0.5 default (wet/shiny sea + space animals).
                mat.SetFloat("_Smoothness", spec.Smoothness);
                if (albedo != null && i == spec.TextureIndex)
                {
                    mat.SetTexture("_BaseMap", albedo);
                }
                if (spec.DoubleSided != null && ci < spec.DoubleSided.Length && spec.DoubleSided[ci])
                {
                    // URP Lit "Render Face: Both" — the Quaternius
                    // animals are flagged double-sided in the manifest.
                    mat.SetFloat("_CullMode", 0f);
                }
                // 2026-12-08 (build #273): per-submesh material
                // modes. Additive (Deep anglerfish lure, gulper
                // sac): crossed-quad glow sprites — additive
                // blending (One/One, same shape as the harpoon
                // beam in OceanFishing.BuildBeam), no depth write,
                // transparent queue, GlowColor as base + emission.
                // The glow gets no _BaseMap (the loader textures
                // exactly one submesh and the body keeps it), so
                // the radial gradient is lost and the sprite reads
                // as a flat-coloured glow star — shape intact.
                if (spec.Additive != null && i < spec.Additive.Length && spec.Additive[i]
                    && spec.GlowColor != Color.clear)
                {
                    mat.SetColor("_BaseColor", spec.GlowColor);
                    mat.SetFloat("_Surface", 1f);
                    mat.SetFloat("_Blend", 2f);
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    mat.SetInt("_ZWrite", 0);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.DisableKeyword("_ALPHATEST_ON");
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", spec.GlowColor);
                }
                // Cutout (Deep algae): double-sided `half`-blend
                // quads — the silhouette comes from the fx.png
                // alpha, so _AlphaClip + _Cutoff 0.5 discards the
                // transparent texels and the clump reads as cutout
                // foliage instead of solid quads. Opaque queue and
                // depth write stay on (unlike Additive above).
                if (spec.Cutout != null && i < spec.Cutout.Length && spec.Cutout[i])
                {
                    mat.SetFloat("_AlphaClip", 1f);
                    mat.SetFloat("_Cutoff", 0.5f);
                    mat.EnableKeyword("_ALPHATEST_ON");
                }
                if (spec.Emissive != Color.clear)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", spec.Emissive);
                }
                mats[i] = mat;
            }
            return mats;
        }

        private struct Creature
        {
            public Transform transform;
            public Kind kind;        // what this creature is (roamers re-home by kind)
            public bool roamer;      // 2026-12-05 (build #123): re-homes near the player when far away
            public Vector3 centre;
            public float radius;
            public float angularSpeed;
            public float phase;
            public float baseY;
            public float bobAmp;
            public float bobFreq;
            public float yawOffset;
            public bool grounded;
            public float height;
            public float scale;      // model scale (1 = surface creatures)
            // Dive cycle (2026-12-03, build #75 — Jesse: NPCs that
            // dive and ascend in the water). Water kinds only:
            // diveTopY is the shallow end of the band (e.g. -3 m),
            // diveBottomY the deep end (e.g. -70 m); diveBottomY <
            // diveTopY means the creature has a dive band, otherwise
            // it holds baseY like before. The creature swims toward
            // diveTargetY at diveSpeed, holds there for a random
            // diveHoldMin..diveHoldMax seconds, then picks a new
            // target at least 20% of the band away — so it visibly
            // dives AND ascends instead of just bobbing. diveY is
            // the cycle depth (the bob rides on top of it);
            // diveVerticalRate is m/s this frame, for the pitch.
            public float diveTopY;
            public float diveBottomY;
            // 2026-12-06 (build #201): the band the creature
            // spawned with — a sea roamer's live band follows the
            // player's depth, and this is what it goes back to
            // when he flies over the ocean.
            public float diveTopY0;
            public float diveBottomY0;
            public float diveTargetY;
            public float diveY;
            public float diveSpeed;
            public float diveHoldMin;
            public float diveHoldMax;
            public float diveHoldTimer;
            public float diveVerticalRate;
            // Tunnel-loop mode (mine creatures only — path == null
            // means the circular-orbit mode above). The loop is a
            // closed polyline of tunnel-centreline waypoints; the
            // creature walks it at pathSpeed m/s, pathDist metres
            // along, wrapping at pathLength.
            public Vector3[] path;
            public float pathSpeed;
            public float pathDist;
            public float pathLength;
        }

        private readonly List<Creature> creatures = new List<Creature>();
        private readonly List<Transform> submersibles = new List<Transform>();
        // Mine creatures live in their own list: they are spawned
        // when the player goes underground and destroyed when he
        // leaves (never in the surface list, never counted in
        // CreatureCount while on the surface).
        private readonly List<Creature> mineCreatures = new List<Creature>();
        private bool mineCreaturesActive;
        private float elapsed;

        // 2026-12-05 (build #123 — Jesse: no animals on land or
        // sea): roamers — a share of the population that re-homes
        // near the player when far away, so driving around meets
        // animals instead of them sitting at fixed homes hundreds
        // of metres from any road the player is on. Checked every
        // RoamCheckInterval seconds; only the current world's
        // spawner re-homes (the #121 gate freezes the far world).
        private float roamCheckTimer;
        private const float RoamCheckInterval = 2f;
        // Land roamers re-home when their centre is further than
        // this from the player; the new centre lands 100-220 m
        // away, 26-34 m off a road centreline like the fixed homes.
        private const float LandRoamFarDistance = 300f;
        private const float LandRoamMinDistance = 100f;
        private const float LandRoamMaxDistance = 220f;
        // Sea roamers (one fish school, one shark patrol) re-home
        // when further than this from the player — horizontally
        // OR vertically (#201: diving straight down counts) — and
        // only while the player is over water; the new centre
        // lands 25-60 m away, still over water and deep enough
        // for his depth. 25-60 m, not 60-150 m: the underwater
        // fog ends at 55 m (OceanBuilder), so a school re-homed
        // 60-150 m away would be invisible — the sonar would show
        // it and the player would never see it (#201). At 60 m
        // worst case the nearest fish is still 36 m out (60 m
        // centre minus the 24 m orbit radius), inside the fog.
        // The dive band follows the player's depth too (see
        // SetSeaRoamerDepth), so the school swims where he is.
        private const float SeaRoamFarDistance = 250f;
        private const float SeaRoamMinDistance = 25f;
        private const float SeaRoamMaxDistance = 60f;
        // Never teleport an animal the player can see: within this
        // range and inside this half-angle of the camera forward.
        private const float RoamVisibleDistance = 500f;
        private const float RoamVisibleDot = 0.45f;

        // 2026-12-01 (Jesse): no outside creatures visible inside
        // the hangar — while the garage is open every ambient
        // creature (fish, sharks, whales, submersibles, birds,
        // land animals, mine rats/moles) has its renderers switched
        // off, and they are switched back on exactly when the garage
        // closes. Visibility only (same shape as NpcSpawner): the
        // creatures keep swimming/flying/walking their orbits,
        // nothing is despawned or respawned. Only renderers that
        // were on are recorded; creatures spawned during the visit
        // are hidden at once by Spawn / SpawnMineCreature below.
        private readonly List<Renderer> garageHiddenRenderers = new List<Renderer>();
        private bool garageHidden;

        /// <summary>
        /// 2026-12-01 (Jesse): hide / restore every ambient creature
        /// while the garage is open — the hangar sits in the live
        /// world, so creatures swimming/flying past would otherwise
        /// be visible inside it through the doors and window.
        /// Visibility only: the creatures keep moving, nothing is
        /// despawned or respawned. Idempotent: a second call with the
        /// same value is a no-op. Called by GarageUI.OpenGarage /
        /// CloseGarage.
        /// </summary>
        public void SetGarageHidden(bool hidden)
        {
            if (hidden == garageHidden)
            {
                return;
            }
            garageHidden = hidden;
            if (hidden)
            {
                for (int i = 0; i < creatures.Count; i++)
                {
                    HideCreatureRenderers(creatures[i].transform);
                }
                for (int i = 0; i < mineCreatures.Count; i++)
                {
                    HideCreatureRenderers(mineCreatures[i].transform);
                }
                return;
            }
            for (int i = 0; i < garageHiddenRenderers.Count; i++)
            {
                Renderer r = garageHiddenRenderers[i];
                if (r != null)
                {
                    r.enabled = true;
                }
            }
            garageHiddenRenderers.Clear();
        }

        /// <summary>
        /// Switches one creature's renderers off and records the
        /// ones that were on, so SetGarageHidden(false) restores
        /// exactly those. No-op for a null transform. Also called by
        /// the spawn methods below for creatures created while the
        /// garage is open — they must never flash visible inside the
        /// hangar on spawn.
        /// </summary>
        private void HideCreatureRenderers(Transform t)
        {
            if (t == null)
            {
                return;
            }
            Renderer[] renderers = t.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].enabled)
                {
                    garageHiddenRenderers.Add(renderers[i]);
                    renderers[i].enabled = false;
                }
            }
        }

        private void Awake()
        {
            World = s_createWorld;
            WorldData.OnOriginShifted += OnOriginShifted407;
            s_createWorld = WorldId.Terran;
            if (s_instances.ContainsKey(World) && s_instances[World] != this)
            {
                Destroy(gameObject);
                return;
            }
            s_instances[World] = this;
            BuildPrototypes();
            SpawnAll();
            LogSpawnCounts();
        }

        private static void ShiftCreatureList(List<Creature> list, float deltaX)
        {
            for (int i = 0; i < list.Count; i++)
            {
                Creature c = list[i];
                c.centre.x += deltaX;
                if (c.path != null)
                {
                    for (int j = 0; j < c.path.Length; j++)
                    {
                        c.path[j].x += deltaX;
                    }
                }
                list[i] = c;
            }
        }

        // Build #407 / v399 (Jesse: floating-origin relayout):
        // cached render positions ride the origin shift.
        private void OnOriginShifted407(float deltaX)
        {
            ShiftCreatureList(creatures, deltaX);
            ShiftCreatureList(mineCreatures, deltaX);
        }

        private void OnDestroy()
        {
            WorldData.OnOriginShifted -= OnOriginShifted407;
            CreatureSpawner current;
            if (s_instances.TryGetValue(World, out current) && current == this)
            {
                s_instances.Remove(World);
            }
        }

        /// <summary>
        /// 2026-12-05 (build #123 — Jesse: no animals on land or
        /// sea): spawn diagnostic. One log line per world at spawn
        /// with the real counts — if a build ever ships with a
        /// swallowed Awake/SpawnAll fault, this line reads 0 and
        /// names it in logcat instead of the player just seeing an
        /// empty world. Also corrects the old "~143" header count:
        /// the true total is 408 in Terran since #273 added 153 Deep
        /// sea creatures (408 in Vossk too since #306 — Deep kinds
        /// spawn there now; 333 sea creatures in each new ocean
        /// world, sea-only);
        /// mine creatures live in a separate list and are not
        /// counted here.
        /// </summary>
        private void LogSpawnCounts()
        {
            int land = 0, water = 0, sky = 0, roamers = 0;
            for (int i = 0; i < creatures.Count; i++)
            {
                Creature c = creatures[i];
                if (c.roamer)
                {
                    roamers++;
                }
                switch (c.kind)
                {
                    case Kind.Deer:
                    case Kind.Wolf:
                    case Kind.Fox:
                    case Kind.VosskGrazer:
                    case Kind.VosskPredator:
                    case Kind.VosskScuttler:
                        land++;
                        break;
                    case Kind.Fish:
                    case Kind.Shark:
                    case Kind.Whale:
                    case Kind.Submersible:
                    case Kind.VosskFish:
                    case Kind.VosskAngler:
                    case Kind.VosskWhale:
                    // 2026-12-08 (build #273): Deep sea creatures.
                    case Kind.DeepAnglerfish:
                    case Kind.DeepDevilfish:
                    case Kind.DeepMarlin:
                    case Kind.DeepJellyfish:
                    case Kind.DeepNautilus:
                    case Kind.DeepManta:
                    case Kind.DeepGulperEel:
                    case Kind.DeepColorsquid:
                    case Kind.DeepGoliathShrimp:
                    case Kind.DeepLoricateTurtle:
                    case Kind.DeepAquar:
                    case Kind.DeepFishSwarm:
                    case Kind.DeepGoldenAlgae:
                    case Kind.DeepBlueAlgae:
                    case Kind.DeepBrownAlgae:
                    case Kind.DeepRedAlgae:
                    case Kind.DeepGreenAlgae:
                        water++;
                        break;
                    default:
                        sky++;
                        break;
                }
            }
            Debug.Log("[CreatureSpawner] Spawned " + creatures.Count + " creatures in " + World
                + " (land " + land + ", water " + water + ", sky " + sky
                + ", roamers " + roamers + ", garageHidden " + garageHidden + ").");
        }

        // ------------------------------------------------------------------
        // Prototype meshes (one combined mesh + one material per kind).
        // Built nose +Z, so yaw = Atan2(dir.x, dir.z) faces travel.
        // ------------------------------------------------------------------
        private readonly Dictionary<Kind, Mesh> meshes = new Dictionary<Kind, Mesh>();
        private readonly Dictionary<Kind, Material> materials = new Dictionary<Kind, Material>();
        // Real-model kinds: one mesh + one material PER SUBMESH.
        private readonly Dictionary<Kind, Material[]> multiMaterials = new Dictionary<Kind, Material[]>();

        private void BuildPrototypes()
        {
            // Fish: stretched body + flat tail fin.
            meshes[Kind.Fish] = Combine(
                new Matrix4x4[] {
                    Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(1.5f, 0.5f, 0.5f)),
                    Matrix4x4.TRS(new Vector3(0f, 0f, -0.95f), Quaternion.identity, new Vector3(0.08f, 0.7f, 0.5f)),
                }, PropMeshUtil.Sphere);
            materials[Kind.Fish] = WorldMaterials.Get(new Color(0.65f, 0.75f, 0.85f), 0.25f, 0.6f); // 2026-11-29 graphics pass: metallic 0.6 -> 0.25 (no probes — fish read dark underwater)

            // Shark: long body + dorsal fin + tail.
            meshes[Kind.Shark] = Combine(
                new Matrix4x4[] {
                    Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(4f, 0.8f, 0.8f)),
                    Matrix4x4.TRS(new Vector3(0f, 0.6f, 0.2f), Quaternion.identity, new Vector3(0.15f, 1f, 1.2f)),
                    Matrix4x4.TRS(new Vector3(0f, 0f, -2.2f), Quaternion.identity, new Vector3(0.1f, 1.2f, 0.7f)),
                }, PropMeshUtil.Sphere);
            materials[Kind.Shark] = WorldMaterials.Get(new Color(0.45f, 0.48f, 0.52f), 0.25f, 0.5f); // 2026-11-29 graphics pass: metallic 0.4 -> 0.25 (no probes)

            // Whale: big body + tail fluke.
            meshes[Kind.Whale] = Combine(
                new Matrix4x4[] {
                    Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(12f, 2.5f, 2.5f)),
                    Matrix4x4.TRS(new Vector3(0f, 0f, -6.4f), Quaternion.identity, new Vector3(0.3f, 0.6f, 4f)),
                }, PropMeshUtil.Sphere);
            materials[Kind.Whale] = WorldMaterials.Get(new Color(0.25f, 0.32f, 0.42f), 0.2f, 0.5f); // 2026-11-29 graphics pass: metallic 0.3 -> 0.2 (no probes)

            // Bird: small body + two wings.
            meshes[Kind.Bird] = Combine(
                new Matrix4x4[] {
                    Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(0.8f, 0.3f, 0.3f)),
                    Matrix4x4.TRS(new Vector3(-0.8f, 0.05f, 0f), Quaternion.identity, new Vector3(1.2f, 0.08f, 0.5f)),
                    Matrix4x4.TRS(new Vector3(0.8f, 0.05f, 0f), Quaternion.identity, new Vector3(1.2f, 0.08f, 0.5f)),
                }, PropMeshUtil.Sphere);
            materials[Kind.Bird] = WorldMaterials.Get(new Color(0.9f, 0.9f, 0.88f), 0.1f, 0.6f);

            // Pterodactyl: body + broad wings + head + crest. All parts
            // are spheres (one mesh / one material by design): the head
            // is a sphere stretched along Z by its 90° X rotation, so
            // it reads as a beak at distance.
            meshes[Kind.Pterodactyl] = Combine(
                new Matrix4x4[] {
                    Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(2.5f, 0.6f, 0.6f)),
                    Matrix4x4.TRS(new Vector3(-2f, 0.1f, 0f), Quaternion.identity, new Vector3(3.5f, 0.1f, 1.2f)),
                    Matrix4x4.TRS(new Vector3(2f, 0.1f, 0f), Quaternion.identity, new Vector3(3.5f, 0.1f, 1.2f)),
                    Matrix4x4.TRS(new Vector3(0f, 0f, 1.6f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.5f, 1.2f, 0.5f)),
                    Matrix4x4.TRS(new Vector3(0f, 0.5f, -0.4f), Quaternion.identity, new Vector3(0.15f, 0.8f, 0.6f)),
                }, PropMeshUtil.Sphere);
            materials[Kind.Pterodactyl] = WorldMaterials.Get(new Color(0.45f, 0.38f, 0.30f), 0.2f, 0.5f);

            // Sky flyer: dart body + nose, emissive cyan so it reads as
            // traffic against the sky and glows at night (glow-registered).
            meshes[Kind.SkyFlyer] = Combine(
                new Matrix4x4[] {
                    Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(1.2f, 0.5f, 4f)),
                    Matrix4x4.TRS(new Vector3(0f, 0f, 2.4f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.9f, 1.2f, 0.9f)),
                    Matrix4x4.TRS(new Vector3(-0.9f, 0f, -0.5f), Quaternion.identity, new Vector3(1.2f, 0.15f, 1.6f)),
                    Matrix4x4.TRS(new Vector3(0.9f, 0f, -0.5f), Quaternion.identity, new Vector3(1.2f, 0.15f, 1.6f)),
                }, PropMeshUtil.Cube);
            materials[Kind.SkyFlyer] = WorldMaterials.GetEmissive(new Color(0.20f, 0.70f, 1.0f));

            // Submersible: hull (Unity cylinder is 2 m tall on Y, so
            // scale (2,3,2) + 90° X gives a 6 m hull, 2 m across, along
            // Z) + tower + prop disc.
            meshes[Kind.Submersible] = Combine(
                new Matrix4x4[] {
                    Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(90f, 0f, 0f), new Vector3(2f, 3f, 2f)),
                    Matrix4x4.TRS(new Vector3(0f, 1.2f, 0.5f), Quaternion.identity, new Vector3(1f, 1f, 2f)),
                    Matrix4x4.TRS(new Vector3(0f, 0f, -3.4f), Quaternion.Euler(90f, 0f, 0f), new Vector3(1.4f, 0.6f, 1.4f)),
                }, PropMeshUtil.Cylinder);
            materials[Kind.Submersible] = WorldMaterials.Get(new Color(0.85f, 0.65f, 0.15f), 0.3f, 0.6f); // 2026-11-29 graphics pass: metallic 0.5 -> 0.3 (no probes)

            // Real-model creatures (2026-11-30, Jesse): the mesh + the
            // material array come from CreatureModelSpec (see above).
            // A missing mesh logs once in LoadCreatureMesh and the kind
            // is skipped — the game never crashes on a bad model.
            LoadModelKind(Kind.Deer, "Deer");
            LoadModelKind(Kind.Wolf, "Wolf");
            LoadModelKind(Kind.Fox, "Fox");
            LoadModelKind(Kind.FlyingEagle, "FlyingEagle");
            LoadModelKind(Kind.FlyingGull, "FlyingGull");
            LoadModelKind(Kind.GiantRat, "GiantRat");
            LoadModelKind(Kind.GiantMole, "GiantMole");
            // 2026-12-07 (build #217 — Jesse: the sea animals render as
            // cylinders, the sky animals as capsules): the Terran sea
            // kinds + Bird + SkyFlyer load real models here. The primitive
            // Combine() blocks above STAY as fallback — LoadModelKind only
            // overwrites a kind's mesh when the model actually loads, so a
            // missing mesh can never silently delete the animals.
            // 2026-12-07 (build #218 — Jesse: use a different flying
            // reptile): the Pterodactyl kind loads the real Pteranodon
            // (polyfork.dev, CC BY 4.0) — see BUILD218_NOTES.md.
            LoadModelKind(Kind.Fish, "TerranFish");
            // 2026-12-08 (build #273): Terran shark/whale now load
            // Deep meshes (bone shark / tooth whale); the old
            // TerranShark/TerranWhale spec cases were deleted.
            LoadModelKind(Kind.Shark, "DeepBoneShark");
            LoadModelKind(Kind.Whale, "DeepToothWhale");
            LoadModelKind(Kind.Bird, "FlyingGull");
            LoadModelKind(Kind.SkyFlyer, "SkyFlyer");
            LoadModelKind(Kind.Pterodactyl, "Pteranodon");
            // 2026-12-05 (build #139 — Jesse: green alien animals
            // in the Vossk homeworld only): the Vossk kinds load in
            // both worlds like every other real-model kind — only
            // SpawnAll picks which kind spawns where.
            LoadModelKind(Kind.VosskGrazer, "VosskGrazer");
            LoadModelKind(Kind.VosskPredator, "VosskPredator");
            LoadModelKind(Kind.VosskScuttler, "VosskScuttler");
            LoadModelKind(Kind.VosskFish, "VosskFish");
            // 2026-12-08 (build #273): the Vossk patrol predator
            // now loads Deep's anglerfish (DeepAnglerfish spec);
            // the Quaternius VosskAngler case was deleted.
            LoadModelKind(Kind.VosskAngler, "DeepAnglerfish");
            LoadModelKind(Kind.VosskWhale, "VosskWhale");
            // 2026-12-08 (build #273 — Jesse: Deep sea creatures
            // as sea creatures): the 17 new kinds load here in both
            // worlds like every other real-model kind — only
            // SpawnAll picks which kind spawns where (every ocean
            // world since build #306).
            LoadModelKind(Kind.DeepAnglerfish, "DeepAnglerfish");
            LoadModelKind(Kind.DeepDevilfish, "DeepDevilfish");
            LoadModelKind(Kind.DeepMarlin, "DeepMarlin");
            LoadModelKind(Kind.DeepJellyfish, "DeepJellyfish");
            LoadModelKind(Kind.DeepNautilus, "DeepNautilus");
            LoadModelKind(Kind.DeepManta, "DeepManta");
            LoadModelKind(Kind.DeepGulperEel, "DeepGulperEel");
            LoadModelKind(Kind.DeepColorsquid, "DeepColorsquid");
            LoadModelKind(Kind.DeepGoliathShrimp, "DeepGoliathShrimp");
            LoadModelKind(Kind.DeepLoricateTurtle, "DeepLoricateTurtle");
            LoadModelKind(Kind.DeepAquar, "DeepAquar");
            LoadModelKind(Kind.DeepFishSwarm, "DeepFishSwarm");
            LoadModelKind(Kind.DeepGoldenAlgae, "DeepGoldenAlgae");
            LoadModelKind(Kind.DeepBlueAlgae, "DeepBlueAlgae");
            LoadModelKind(Kind.DeepBrownAlgae, "DeepBrownAlgae");
            LoadModelKind(Kind.DeepRedAlgae, "DeepRedAlgae");
            LoadModelKind(Kind.DeepGreenAlgae, "DeepGreenAlgae");
        }

        private void LoadModelKind(Kind kind, string modelName)
        {
            CreatureModelSpec spec = GetCreatureModelSpec(modelName);
            Mesh mesh = LoadCreatureMesh(spec);
            if (mesh == null)
            {
                return;
            }
            meshes[kind] = mesh;
            multiMaterials[kind] = BuildCreatureMaterials(spec, mesh);
        }

        private static Mesh Combine(Matrix4x4[] matrices, Mesh source)
        {
            return PropMeshUtil.Combine(new List<Matrix4x4>(matrices), source);
        }

        // ------------------------------------------------------------------
        // Spawning
        // ------------------------------------------------------------------
        private void SpawnAll()
        {
            System.Random rng = new System.Random(1337);
            // 2026-12-05 (build #139 — Jesse: green alien animals
            // in the Vossk homeworld only): the Vossk kinds replace
            // the Terran kinds role for role — same counts, same
            // homes, same roamers, same dive bands. Terran spawns
            // exactly what it spawned before. The land heights come
            // from the specs so the Spawn height and the spec Height
            // can never drift (Update grounds land animals at
            // ground + height/2 x scale).
            bool vossk = World == WorldId.Vossk;
            // 2026-12-08 (build #306 — Jesse: sea animals for
            // every ocean world): the 11 new ocean worlds +
            // Water are sea-only — no land animals, no birds,
            // no sky kinds (they have no land-animal population
            // today, Jesse asked for SEA animals, and Water
            // has no land at all). Terran/Vossk keep everything
            // they had; Vossk keeps its Vossk land/sea kinds
            // AND gains the Deep sea kinds above.
            bool seaOnly = World != WorldId.Terran && World != WorldId.Vossk && World != WorldId.Earth; // build #383: Earth keeps Terran land+sea kinds
            Kind fishKind = vossk ? Kind.VosskFish : Kind.Fish;
            Kind sharkKind = vossk ? Kind.VosskAngler : Kind.Shark;
            Kind whaleKind = vossk ? Kind.VosskWhale : Kind.Whale;
            Kind grazerKind = vossk ? Kind.VosskGrazer : Kind.Deer;
            Kind predatorKind = vossk ? Kind.VosskPredator : Kind.Wolf;
            Kind scuttlerKind = vossk ? Kind.VosskScuttler : Kind.Fox;
            float grazerHeight = GetCreatureModelSpec(vossk ? "VosskGrazer" : "Deer").Height;
            float predatorHeight = GetCreatureModelSpec(vossk ? "VosskPredator" : "Wolf").Height;
            float scuttlerHeight = GetCreatureModelSpec(vossk ? "VosskScuttler" : "Fox").Height;
            // Fish schools: by the bridge, over the trench, open ocean.
            // 2026-12-06 (build #201 — Jesse: fish at all depths):
            // three more schools, one per deeper zone — mid by the
            // east water station, deep by the west water station,
            // very-deep in the trench by the main water station —
            // so the six schools together cover -3..-1000 m with
            // no gap. Each school's band is its own zone (Vector2
            // x = shallow end, y = deep end); the roamer school
            // (school 1) additionally follows the player in depth,
            // so there are fish below -1000 m too, wherever he
            // dives. All six homes sit over the -30000 m floor
            // (900 m out from the land rect, or 150+ m down the
            // trench), so no band ever meets the seabed.
            Vector3[] schools = new Vector3[]
            {
                new Vector3(0f, -6f, -760f),
                new Vector3(-150f, -40f, -800f),
                new Vector3(300f, -8f, -900f),
                new Vector3(3900f, -150f, 900f),
                new Vector3(-3900f, -450f, 900f),
                new Vector3(-150f, -850f, -880f),
            };
            Vector2[] schoolBands = new Vector2[]
            {
                new Vector2(-3f, -70f),
                new Vector2(-3f, -70f),
                new Vector2(-3f, -70f),
                new Vector2(-70f, -300f),
                new Vector2(-300f, -700f),
                new Vector2(-700f, -1000f),
            };
            for (int s = 0; s < schools.Length; s++)
            {
                Vector3 school = schools[s];
                // 2026-11-30, Jesse: 5x neutral population — 20 per school.
                for (int i = 0; i < 20; i++)
                {
                    // 2026-12-03 (build #75 — Jesse: NPCs that dive
                    // and ascend in the water): the school's own
                    // depth zone (see schoolBands above).
                    // 2026-12-05 (build #123): school 1 is the roamer
                    // school — it follows the player over water.
                    Spawn(fishKind, school,
                        12f + (float)rng.NextDouble() * 12f,
                        0.10f + (float)rng.NextDouble() * 0.08f,
                        school.y - 4f + (float)rng.NextDouble() * 8f,
                        1.5f, 0.5f, rng,
                        diveTopY: schoolBands[s].x, diveBottomY: schoolBands[s].y,
                        diveSpeed: 0.5f + (float)rng.NextDouble() * 1.0f,
                        diveHoldMin: 2f, diveHoldMax: 6f, roamer: s == 1);
                }
            }
            // Sharks patrolling the bridge line — 5 per home
            // (2026-11-30, Jesse: 5x neutral population).
            // 2026-12-06 (build #201 — Jesse: fish at all depths):
            // two more homes, one per deeper zone — mid by the
            // north water station, deep by the east water station —
            // so the five homes together cover -5..-600 m with no
            // gap (the mid band starts at -45 m, touching the
            // shallow band). Same pattern as the fish schools:
            // one zone per home (Vector2 x = shallow end,
            // y = deep end).
            Vector3[] sharkHomes = new Vector3[]
            {
                new Vector3(0f, -12f, -780f),
                new Vector3(100f, -15f, -850f),
                new Vector3(-100f, -12f, -820f),
                new Vector3(100f, -120f, 3900f),
                new Vector3(4100f, -400f, 1100f),
            };
            Vector2[] sharkBands = new Vector2[]
            {
                new Vector2(-5f, -45f),
                new Vector2(-5f, -45f),
                new Vector2(-5f, -45f),
                new Vector2(-45f, -250f),
                new Vector2(-250f, -600f),
            };
            for (int h = 0; h < sharkHomes.Length; h++)
            {
                Vector3 home = sharkHomes[h];
                for (int s = 0; s < 5; s++)
                {
                    // 2026-12-03 (build #75): the home's own depth
                    // zone (see sharkBands above).
                    // 2026-12-05 (build #123): patrol 1 is the roamer
                    // patrol — it follows the player over water.
                    Spawn(sharkKind, home,
                        30f + (float)rng.NextDouble() * 20f,
                        0.06f + (float)rng.NextDouble() * 0.03f,
                        home.y - 3f + (float)rng.NextDouble() * 6f,
                        1f, 0.3f, rng,
                        diveTopY: sharkBands[h].x, diveBottomY: sharkBands[h].y,
                        diveSpeed: 0.8f + (float)rng.NextDouble() * 1.2f,
                        diveHoldMin: 2f, diveHoldMax: 6f, roamer: h == 1);
                }
            }
            // Whales, deep — 5 per centre (2026-11-30, Jesse:
            // 5x neutral population). Speed/bob jitter covers the
            // two original whales' values (0.03/4/0.15, 0.025/5/0.12).
            // 2026-12-06 (build #201 — Jesse: fish at all depths):
            // two more centres — deep by the west water station,
            // very-deep in the trench — so the four centres
            // together cover -50..-1000 m with no gap (the deep
            // band starts at -170 m, touching the shallow band).
            Vector3[] whaleHomes = new Vector3[]
            {
                new Vector3(-150f, -80f, -850f),
                new Vector3(200f, -100f, -900f),
                new Vector3(-4100f, -350f, 1100f),
                new Vector3(-250f, -800f, -870f),
            };
            Vector2[] whaleBands = new Vector2[]
            {
                new Vector2(-50f, -170f),
                new Vector2(-50f, -170f),
                new Vector2(-170f, -600f),
                new Vector2(-600f, -1000f),
            };
            for (int ci = 0; ci < whaleHomes.Length; ci++)
            {
                Vector3 home = whaleHomes[ci];
                for (int w = 0; w < 5; w++)
                {
                    // 2026-12-03 (build #75): the centre's own depth
                    // zone (see whaleBands above), slow — a whale
                    // does not dart up and down.
                    Spawn(whaleKind, home,
                        60f, 0.025f + (float)rng.NextDouble() * 0.005f,
                        home.y, 4f + (float)rng.NextDouble() * 1f,
                        0.12f + (float)rng.NextDouble() * 0.03f, rng,
                        diveTopY: whaleBands[ci].x, diveBottomY: whaleBands[ci].y,
                        diveSpeed: 0.5f + (float)rng.NextDouble() * 0.5f,
                        diveHoldMin: 4f, diveHoldMax: 10f);
                }
            }
            // 2026-12-08 (build #273 — Jesse: Deep sea creatures
            // as sea creatures): the 17 new Deep kinds. Build
            // #306 (Jesse, 2026-12-08: same sea animals for
            // every ocean world) REMOVES the #273 if (!vossk)
            // Terran-only gate: Deep kinds now spawn in ALL
            // ocean worlds INCLUDING Vossk — the #273 theme
            // note (Deep's natural-coloured Earth-ocean meshes
            // would break Vossk's green theme) is superseded by
            // Jesse's explicit instruction. This is what makes
            // Vossk fishing find targets (CollectWaterContacts
            // already includes Deep kinds; OceanFishing maps
            // them to Deep species; Vossk's own kinds don't map,
            // which is why Vossk fishing had zero targets).
            // Populations and depth bands
            // follow the wiring plan's §3.2 proposals for the 11
            // animals (counts are proposals, not Deep data — Deep
            // publishes no per-creature depth or population); the
            // fish swarm (12) and the 5 algae (6 each) follow the
            // same patterns. New total: 153 animals/world, Terran
            // 255 -> 408 creatures (sea 165 -> 318). No roamers
            // for any new kind (the fish school + shark patrol
            // roamers already guarantee encounters at any depth).
            // All homes reuse the established station/trench
            // geography (over the -30,000 m floor, 900 m out from
            // the land rect or 150+ m down the trench) so no band
            // ever meets the seabed. scale is the default 1f for
            // every sea kind — the .objs are in real metres.
                // Deep anglerfish: 15 (3 patrols x 5), shark bands.
                Vector3[] deepAnglerHomes = new Vector3[]
                {
                    new Vector3(150f, -20f, -800f),
                    new Vector3(-200f, -150f, 3900f),
                    new Vector3(4000f, -350f, 1000f),
                };
                Vector2[] deepAnglerBands = new Vector2[]
                {
                    new Vector2(-5f, -45f),
                    new Vector2(-45f, -250f),
                    new Vector2(-250f, -600f),
                };
                for (int h = 0; h < deepAnglerHomes.Length; h++)
                    for (int i = 0; i < 5; i++)
                        Spawn(Kind.DeepAnglerfish, deepAnglerHomes[h],
                            30f + (float)rng.NextDouble() * 20f,
                            0.06f + (float)rng.NextDouble() * 0.03f,
                            deepAnglerHomes[h].y - 3f + (float)rng.NextDouble() * 6f,
                            1f, 0.3f, rng,
                            diveTopY: deepAnglerBands[h].x, diveBottomY: deepAnglerBands[h].y,
                            diveSpeed: 0.8f + (float)rng.NextDouble() * 1.2f,
                            diveHoldMin: 2f, diveHoldMax: 6f);
                // Deep devilfish: 10 (2 patrols x 5), shallow/mid.
                Vector3[] deepDevilHomes = new Vector3[]
                {
                    new Vector3(0f, -12f, -780f),
                    new Vector3(100f, -120f, 3900f),
                };
                Vector2[] deepDevilBands = new Vector2[]
                {
                    new Vector2(-5f, -45f),
                    new Vector2(-45f, -250f),
                };
                for (int h = 0; h < deepDevilHomes.Length; h++)
                    for (int i = 0; i < 5; i++)
                        Spawn(Kind.DeepDevilfish, deepDevilHomes[h],
                            30f + (float)rng.NextDouble() * 20f,
                            0.06f + (float)rng.NextDouble() * 0.03f,
                            deepDevilHomes[h].y - 3f + (float)rng.NextDouble() * 6f,
                            1f, 0.3f, rng,
                            diveTopY: deepDevilBands[h].x, diveBottomY: deepDevilBands[h].y,
                            diveSpeed: 0.8f + (float)rng.NextDouble() * 1.2f,
                            diveHoldMin: 2f, diveHoldMax: 6f);
                // Deep marlin: 10 (2 patrols x 5), shallow/mid —
                // faster orbit than the sharks (0.15-0.20 rad/s).
                Vector3[] deepMarlinHomes = new Vector3[]
                {
                    new Vector3(300f, -8f, -900f),
                    new Vector3(3900f, -150f, 900f),
                };
                Vector2[] deepMarlinBands = new Vector2[]
                {
                    new Vector2(-3f, -70f),
                    new Vector2(-70f, -300f),
                };
                for (int h = 0; h < deepMarlinHomes.Length; h++)
                    for (int i = 0; i < 5; i++)
                        Spawn(Kind.DeepMarlin, deepMarlinHomes[h],
                            30f + (float)rng.NextDouble() * 20f,
                            0.15f + (float)rng.NextDouble() * 0.05f,
                            deepMarlinHomes[h].y - 3f + (float)rng.NextDouble() * 6f,
                            1f, 0.3f, rng,
                            diveTopY: deepMarlinBands[h].x, diveBottomY: deepMarlinBands[h].y,
                            diveSpeed: 0.8f + (float)rng.NextDouble() * 1.2f,
                            diveHoldMin: 2f, diveHoldMax: 6f);
                // Deep jellyfish: 12 (3 groups x 4), shallow to
                // deep — slow dive (0.3-0.6 m/s). Opaque per the data.
                Vector3[] deepJellyHomes = new Vector3[]
                {
                    new Vector3(0f, -6f, -760f),
                    new Vector3(-150f, -40f, -800f),
                    new Vector3(-3900f, -450f, 900f),
                };
                Vector2[] deepJellyBands = new Vector2[]
                {
                    new Vector2(-3f, -70f),
                    new Vector2(-70f, -300f),
                    new Vector2(-300f, -700f),
                };
                for (int h = 0; h < deepJellyHomes.Length; h++)
                    for (int i = 0; i < 4; i++)
                        Spawn(Kind.DeepJellyfish, deepJellyHomes[h],
                            12f + (float)rng.NextDouble() * 12f,
                            0.10f + (float)rng.NextDouble() * 0.08f,
                            deepJellyHomes[h].y - 4f + (float)rng.NextDouble() * 8f,
                            1.5f, 0.5f, rng,
                            diveTopY: deepJellyBands[h].x, diveBottomY: deepJellyBands[h].y,
                            diveSpeed: 0.3f + (float)rng.NextDouble() * 0.3f,
                            diveHoldMin: 2f, diveHoldMax: 6f);
                // Deep nautilus: 10 (2 centres x 5, whale pattern),
                // deep to very-deep — slow (0.4-0.8 m/s).
                Vector3[] deepNautilusHomes = new Vector3[]
                {
                    new Vector3(-4100f, -350f, 1100f),
                    new Vector3(-250f, -800f, -870f),
                };
                Vector2[] deepNautilusBands = new Vector2[]
                {
                    new Vector2(-170f, -600f),
                    new Vector2(-600f, -1000f),
                };
                for (int h = 0; h < deepNautilusHomes.Length; h++)
                    for (int i = 0; i < 5; i++)
                        Spawn(Kind.DeepNautilus, deepNautilusHomes[h],
                            60f, 0.025f + (float)rng.NextDouble() * 0.005f,
                            deepNautilusHomes[h].y, 4f + (float)rng.NextDouble() * 1f,
                            0.12f + (float)rng.NextDouble() * 0.03f, rng,
                            diveTopY: deepNautilusBands[h].x, diveBottomY: deepNautilusBands[h].y,
                            diveSpeed: 0.4f + (float)rng.NextDouble() * 0.4f,
                            diveHoldMin: 4f, diveHoldMax: 10f);
                // Deep manta ray: 10 (2 x 5), mid to deep.
                Vector3[] deepMantaHomes = new Vector3[]
                {
                    new Vector3(3900f, -150f, 900f),
                    new Vector3(-3900f, -450f, 900f),
                };
                Vector2[] deepMantaBands = new Vector2[]
                {
                    new Vector2(-70f, -300f),
                    new Vector2(-300f, -700f),
                };
                for (int h = 0; h < deepMantaHomes.Length; h++)
                    for (int i = 0; i < 5; i++)
                        Spawn(Kind.DeepManta, deepMantaHomes[h],
                            30f + (float)rng.NextDouble() * 20f,
                            0.06f + (float)rng.NextDouble() * 0.03f,
                            deepMantaHomes[h].y - 3f + (float)rng.NextDouble() * 6f,
                            1f, 0.3f, rng,
                            diveTopY: deepMantaBands[h].x, diveBottomY: deepMantaBands[h].y,
                            diveSpeed: 0.8f + (float)rng.NextDouble() * 1.2f,
                            diveHoldMin: 2f, diveHoldMax: 6f);
                // Deep gulper eel: 10 (2 x 5), deep to very-deep.
                Vector3[] deepGulperHomes = new Vector3[]
                {
                    new Vector3(-3900f, -450f, 900f),
                    new Vector3(-150f, -850f, -880f),
                };
                Vector2[] deepGulperBands = new Vector2[]
                {
                    new Vector2(-300f, -700f),
                    new Vector2(-700f, -1000f),
                };
                for (int h = 0; h < deepGulperHomes.Length; h++)
                    for (int i = 0; i < 5; i++)
                        Spawn(Kind.DeepGulperEel, deepGulperHomes[h],
                            30f + (float)rng.NextDouble() * 20f,
                            0.06f + (float)rng.NextDouble() * 0.03f,
                            deepGulperHomes[h].y - 3f + (float)rng.NextDouble() * 6f,
                            1f, 0.3f, rng,
                            diveTopY: deepGulperBands[h].x, diveBottomY: deepGulperBands[h].y,
                            diveSpeed: 0.8f + (float)rng.NextDouble() * 1.2f,
                            diveHoldMin: 2f, diveHoldMax: 6f);
                // Deep colorsquid: 12 (3 x 4), mid to deep.
                Vector3[] deepSquidHomes = new Vector3[]
                {
                    new Vector3(300f, -8f, -900f),
                    new Vector3(3900f, -150f, 900f),
                    new Vector3(-4100f, -350f, 1100f),
                };
                Vector2[] deepSquidBands = new Vector2[]
                {
                    new Vector2(-70f, -300f),
                    new Vector2(-300f, -700f),
                    new Vector2(-300f, -700f),
                };
                for (int h = 0; h < deepSquidHomes.Length; h++)
                    for (int i = 0; i < 4; i++)
                        Spawn(Kind.DeepColorsquid, deepSquidHomes[h],
                            12f + (float)rng.NextDouble() * 12f,
                            0.10f + (float)rng.NextDouble() * 0.08f,
                            deepSquidHomes[h].y - 4f + (float)rng.NextDouble() * 8f,
                            1.5f, 0.5f, rng,
                            diveTopY: deepSquidBands[h].x, diveBottomY: deepSquidBands[h].y,
                            diveSpeed: 0.5f + (float)rng.NextDouble() * 1.0f,
                            diveHoldMin: 2f, diveHoldMax: 6f);
                // Deep goliath shrimp: 12 (3 x 4), mid to very-deep.
                // Benthic in Deep; the dive-band system has no
                // seabed-hugging mode, so a deep band is the
                // closest available.
                Vector3[] deepShrimpHomes = new Vector3[]
                {
                    new Vector3(0f, -12f, -780f),
                    new Vector3(-3900f, -450f, 900f),
                    new Vector3(-150f, -850f, -880f),
                };
                Vector2[] deepShrimpBands = new Vector2[]
                {
                    new Vector2(-70f, -300f),
                    new Vector2(-300f, -700f),
                    new Vector2(-700f, -1000f),
                };
                for (int h = 0; h < deepShrimpHomes.Length; h++)
                    for (int i = 0; i < 4; i++)
                        Spawn(Kind.DeepGoliathShrimp, deepShrimpHomes[h],
                            12f + (float)rng.NextDouble() * 12f,
                            0.10f + (float)rng.NextDouble() * 0.08f,
                            deepShrimpHomes[h].y - 4f + (float)rng.NextDouble() * 8f,
                            1.5f, 0.5f, rng,
                            diveTopY: deepShrimpBands[h].x, diveBottomY: deepShrimpBands[h].y,
                            diveSpeed: 0.5f + (float)rng.NextDouble() * 1.0f,
                            diveHoldMin: 2f, diveHoldMax: 6f);
                // Deep loricate-turtle: 6 (2 centres x 3, slow
                // whale-style), mid to deep.
                Vector3[] deepTurtleHomes = new Vector3[]
                {
                    new Vector3(200f, -100f, -900f),
                    new Vector3(-4100f, -350f, 1100f),
                };
                Vector2[] deepTurtleBands = new Vector2[]
                {
                    new Vector2(-70f, -300f),
                    new Vector2(-300f, -700f),
                };
                for (int h = 0; h < deepTurtleHomes.Length; h++)
                    for (int i = 0; i < 3; i++)
                        Spawn(Kind.DeepLoricateTurtle, deepTurtleHomes[h],
                            60f, 0.025f + (float)rng.NextDouble() * 0.005f,
                            deepTurtleHomes[h].y, 4f + (float)rng.NextDouble() * 1f,
                            0.12f + (float)rng.NextDouble() * 0.03f, rng,
                            diveTopY: deepTurtleBands[h].x, diveBottomY: deepTurtleBands[h].y,
                            diveSpeed: 0.4f + (float)rng.NextDouble() * 0.4f,
                            diveHoldMin: 4f, diveHoldMax: 10f);
                // Deep aquar: 4 (1 centre x 4, whale-like),
                // very-deep only (-600..-1000 m).
                for (int i = 0; i < 4; i++)
                    Spawn(Kind.DeepAquar, new Vector3(-250f, -800f, -870f),
                        60f, 0.025f + (float)rng.NextDouble() * 0.005f,
                        -800f, 4f + (float)rng.NextDouble() * 1f,
                        0.12f + (float)rng.NextDouble() * 0.03f, rng,
                        diveTopY: -600f, diveBottomY: -1000f,
                        diveSpeed: 0.5f + (float)rng.NextDouble() * 0.5f,
                        diveHoldMin: 4f, diveHoldMax: 10f);
                // Deep fish swarm: 12 (3 schools x 4 clusters),
                // shallow to deep. Each cluster IS 14 fish, so 12
                // clusters read as ~168 fish on the water.
                Vector3[] deepSwarmHomes = new Vector3[]
                {
                    new Vector3(0f, -6f, -760f),
                    new Vector3(300f, -8f, -900f),
                    new Vector3(-150f, -40f, -800f),
                };
                Vector2[] deepSwarmBands = new Vector2[]
                {
                    new Vector2(-3f, -70f),
                    new Vector2(-70f, -300f),
                    new Vector2(-300f, -700f),
                };
                for (int h = 0; h < deepSwarmHomes.Length; h++)
                    for (int i = 0; i < 4; i++)
                        Spawn(Kind.DeepFishSwarm, deepSwarmHomes[h],
                            12f + (float)rng.NextDouble() * 12f,
                            0.10f + (float)rng.NextDouble() * 0.08f,
                            deepSwarmHomes[h].y - 4f + (float)rng.NextDouble() * 8f,
                            1.5f, 0.5f, rng,
                            diveTopY: deepSwarmBands[h].x, diveBottomY: deepSwarmBands[h].y,
                            diveSpeed: 0.5f + (float)rng.NextDouble() * 1.0f,
                            diveHoldMin: 2f, diveHoldMax: 6f);
                // Deep algae (5 kinds, 6 each = 30): static plants —
                // zero-radius orbit, no bob, no dive band, so each
                // clump holds its home depth exactly. Two homes per
                // kind: shallow shelf by the bridge (-20 m) and mid
                // water by the east water station (-150 m). They sit
                // mid-water, NOT on the seabed: the ambient system
                // has no seabed-hugging mode and the trench floor is
                // -30,000 m. The PropPlacer-scenery alternative
                // (seabed-anchored like coral/kelp) is recorded in
                // build273/wiring/WIRING_NOTES.md for Jesse.
                Vector3[] deepAlgaeHomes = new Vector3[]
                {
                    new Vector3(0f, -20f, -780f),
                    new Vector3(3900f, -150f, 900f),
                };
                for (int h = 0; h < deepAlgaeHomes.Length; h++)
                    for (int i = 0; i < 3; i++)
                    {
                        Spawn(Kind.DeepGoldenAlgae, deepAlgaeHomes[h],
                            0f, 0f, deepAlgaeHomes[h].y, 0f, 0f, rng);
                        Spawn(Kind.DeepBlueAlgae, deepAlgaeHomes[h],
                            0f, 0f, deepAlgaeHomes[h].y, 0f, 0f, rng);
                        Spawn(Kind.DeepBrownAlgae, deepAlgaeHomes[h],
                            0f, 0f, deepAlgaeHomes[h].y, 0f, 0f, rng);
                        Spawn(Kind.DeepRedAlgae, deepAlgaeHomes[h],
                            0f, 0f, deepAlgaeHomes[h].y, 0f, 0f, rng);
                        Spawn(Kind.DeepGreenAlgae, deepAlgaeHomes[h],
                            0f, 0f, deepAlgaeHomes[h].y, 0f, 0f, rng);
                    }
            if (!seaOnly)
            {
                // Birds over the mainland towns + world centre.
                Vector3[] birdHomes = new Vector3[]
                {
                    new Vector3(-600f, 40f, -600f),
                    new Vector3(600f, 50f, -500f),
                    new Vector3(0f, 45f, 600f),
                    new Vector3(0f, 60f, 0f),
                };
                for (int i = 0; i < 10; i++)
                {
                    Vector3 home = birdHomes[i % birdHomes.Length];
                    // 2026-12-07 (build #217): Bird now loads the FlyingGull
                    // mesh — the gull's head is at -X, so +90 deg yaw (same
                    // offset the FlyingGull spawns pass below).
                    Spawn(Kind.Bird, home,
                        60f + (float)rng.NextDouble() * 40f,
                        0.12f + (float)rng.NextDouble() * 0.08f,
                        home.y - 10f + (float)rng.NextDouble() * 20f,
                        3f, 0.6f, rng, 90f);
                }
                // Pteranodons: mainland + a pair orbiting the sky station.
                Spawn(Kind.Pterodactyl, new Vector3(0f, 120f, 0f),
                    100f, 0.05f, 120f, 6f, 0.25f, rng);
                Spawn(Kind.Pterodactyl, new Vector3(0f, 210f, 0f),
                    25f, 0.08f, 210f, 4f, 0.3f, rng);
                Spawn(Kind.Pterodactyl, new Vector3(-600f, 100f, -600f),
                    90f, 0.05f, 100f, 5f, 0.25f, rng);
                Spawn(Kind.Pterodactyl, new Vector3(600f, 110f, -500f),
                    90f, 0.05f, 110f, 5f, 0.25f, rng);
                // Sky flyers circling the sky station (hangar-view traffic).
                for (int i = 0; i < 4; i++)
                {
                    Spawn(Kind.SkyFlyer, new Vector3(0f, 200f, 0f),
                        30f + i * 5f,
                        0.14f + i * 0.02f,
                        195f + i * 10f,
                        2f, 0.4f, rng);
                }
            }
            // Submersibles circling the underwater station pad
            // (2026-11-30, Jesse: station at 1000 m — same 11-39 m
            // above the pad as before, now -963..-987 m).
            // 2026-11-30, Jesse: 5x neutral population — 15 subs.
            // Radius/speed/height cycle by modulo so every sub stays
            // inside the original band (radius 25-45 m, heights
            // -987/-975/-963 m, i.e. 13-37 m above the pad).
            for (int i = 0; i < 15; i++)
            {
                // 2026-12-03 (build #75): depth band -955..-995 m —
                // 5-45 m above the pad, so the subs keep circling the
                // water-station hangar view while they dive/ascend.
                Spawn(Kind.Submersible, new Vector3(-150f, -977f, -950f),
                    25f + (i % 5) * 5f,
                    0.10f + (i % 5) * 0.02f,
                    -987f + (i % 3) * 12f,
                    2f, 0.3f, rng,
                    diveTopY: -955f, diveBottomY: -995f,
                    diveSpeed: 0.5f + (i % 3) * 0.25f,
                    diveHoldMin: 3f, diveHoldMax: 8f);
            }
            if (!seaOnly)
            {
                // Land animals (2026-11-30, Jesse: real 3D models — deer,
                // wolf, fox by Quaternius, CC0; 2026-12-04, build #118 —
                // Jesse: bigger, more land animals). Wandering beside the
                // roads on circular paths; grounded, so Update samples
                // the terrain height under each animal every frame. Every
                // home sits 26-34 m off a road centreline (both verges,
                // all ten road legs) and 170+ m from any town centre, so
                // a driver passes them instead of them wandering empty
                // open ground — and the orbit radius (40-80 m) carries
                // them across the verge, sometimes over the road itself.
                // At 2x scale a deer is 4.0 m long, a wolf 3.2 m, a fox
                // 2.0 m. Counts: deer 18, wolf 12, fox 18.
                Vector3[] deerHomes = new Vector3[]
                {
                    new Vector3(-302.5f, 0f, -545.1f),
                    new Vector3(122.3f, 0f, -567.9f),
                    new Vector3(417.3f, 0f, -483.1f),
                    new Vector3(506.3f, 0f, -265.6f),
                    new Vector3(277.2f, 0f, 37.5f),
                    new Vector3(149.8f, 0f, 396.3f),
                    new Vector3(-155.0f, 0f, 227.5f),
                    new Vector3(-446.8f, 0f, -226.6f),
                    new Vector3(-810.0f, 0f, -30.0f),
                    new Vector3(-1490.0f, 0f, 28.0f),
                    new Vector3(979.1f, 0f, -2.0f),
                    new Vector3(1575.9f, 0f, 42.5f),
                    new Vector3(-28.0f, 0f, 1300.0f),
                    new Vector3(-1970.0f, 0f, 700.0f),
                    new Vector3(-2032.0f, 0f, 1400.0f),
                    new Vector3(1970.0f, 0f, 683.7f),
                    new Vector3(2028.0f, 0f, 1937.1f),
                    new Vector3(-1000.0f, 0f, 2030.0f),
                };
                for (int i = 0; i < deerHomes.Length; i++)
                {
                    Vector3 home = deerHomes[i];
                    Spawn(grazerKind, home,
                        40f + (float)rng.NextDouble() * 40f,
                        0.05f + (float)rng.NextDouble() * 0.03f,
                        TerrainGenerator.SampleHeight(home.x + WorldData.WorldOffsetFor(World), home.z) + grazerHeight * LandAnimalScale * 0.5f,
                        0f, 0f, rng, 0f, true, grazerHeight, scale: LandAnimalScale, roamer: i % 3 == 0);
                }
                Vector3[] wolfHomes = new Vector3[]
                {
                    new Vector3(-62.8f, 0f, -521.1f),
                    new Vector3(302.5f, 0f, -554.9f),
                    new Vector3(365.4f, 0f, -128.4f),
                    new Vector3(238.1f, 0f, 230.3f),
                    new Vector3(-273.2f, 0f, -13.4f),
                    new Vector3(-1235.0f, 0f, 30.0f),
                    new Vector3(1320.8f, 0f, 48.0f),
                    new Vector3(32.0f, 0f, 950.0f),
                    new Vector3(-2030.0f, 0f, 1100.0f),
                    new Vector3(2030.0f, 0f, 1253.4f),
                    new Vector3(-500.0f, 0f, 1972.0f),
                    new Vector3(1500.0f, 0f, 1970.0f),
                };
                for (int i = 0; i < wolfHomes.Length; i++)
                {
                    Vector3 home = wolfHomes[i];
                    Spawn(predatorKind, home,
                        50f + (float)rng.NextDouble() * 40f,
                        0.06f + (float)rng.NextDouble() * 0.03f,
                        TerrainGenerator.SampleHeight(home.x + WorldData.WorldOffsetFor(World), home.z) + predatorHeight * LandAnimalScale * 0.5f,
                        0f, 0f, rng, 0f, true, predatorHeight, scale: LandAnimalScale, roamer: i % 3 == 0);
                }
                Vector3[] foxHomes = new Vector3[]
                {
                    new Vector3(-417.8f, 0f, -610.9f),
                    new Vector3(237.5f, 0f, -500.1f),
                    new Vector3(485.4f, 0f, -348.4f),
                    new Vector3(116.3f, 0f, 449.4f),
                    new Vector3(-113.3f, 0f, 431.6f),
                    new Vector3(-485.0f, 0f, -432.5f),
                    new Vector3(-555.0f, 0f, -30.0f),
                    new Vector3(-1745.0f, 0f, 26.0f),
                    new Vector3(640.9f, 0f, 70.0f),
                    new Vector3(1829.2f, 0f, -23.0f),
                    new Vector3(30.0f, 0f, 1650.0f),
                    new Vector3(-2028.0f, 0f, 300.0f),
                    new Vector3(-1970.0f, 0f, 1700.0f),
                    new Vector3(1970.0f, 0f, 341.8f),
                    new Vector3(2028.0f, 0f, 1595.2f),
                    new Vector3(-1500.0f, 0f, 1974.0f),
                    new Vector3(500.0f, 0f, 2030.0f),
                    new Vector3(1800.0f, 0f, 1972.0f),
                };
                for (int i = 0; i < foxHomes.Length; i++)
                {
                    Vector3 home = foxHomes[i];
                    Spawn(scuttlerKind, home,
                        30f + (float)rng.NextDouble() * 30f,
                        0.07f + (float)rng.NextDouble() * 0.03f,
                        TerrainGenerator.SampleHeight(home.x + WorldData.WorldOffsetFor(World), home.z) + scuttlerHeight * LandAnimalScale * 0.5f,
                        0f, 0f, rng, 0f, true, scuttlerHeight, scale: LandAnimalScale, roamer: i % 3 == 0);
                }
            }
            if (!seaOnly)
            {
                // Sky birds (2026-11-30, Jesse: real 3D models — eagle by
                // Google Data Arts Team, gull by Poly by Google, both
                // CC-BY 3.0). Soaring over the mainland + sky station like
                // the pterodactyls. The gull's model is nose -X, so its
                // yaw offset (+90 deg, from the spec) turns it to face
                // its travel direction.
                Spawn(Kind.FlyingEagle, new Vector3(0f, 120f, 0f),
                    100f, 0.05f, 120f, 6f, 0.25f, rng);
                Spawn(Kind.FlyingEagle, new Vector3(0f, 210f, 0f),
                    25f, 0.08f, 210f, 4f, 0.3f, rng);
                Spawn(Kind.FlyingEagle, new Vector3(-600f, 100f, -600f),
                    90f, 0.05f, 100f, 5f, 0.25f, rng);
                Vector3[] gullHomes = new Vector3[]
                {
                    new Vector3(-600f, 40f, -600f),
                    new Vector3(600f, 50f, -500f),
                    new Vector3(0f, 45f, 600f),
                    new Vector3(0f, 60f, 0f),
                };
                for (int i = 0; i < 6; i++)
                {
                    Vector3 home = gullHomes[i % gullHomes.Length];
                    Spawn(Kind.FlyingGull, home,
                        60f + (float)rng.NextDouble() * 40f,
                        0.12f + (float)rng.NextDouble() * 0.08f,
                        home.y - 10f + (float)rng.NextDouble() * 20f,
                        3f, 0.6f, rng, 90f, false, 0.80f);
                }
            }
        }

        private void Spawn(Kind kind, Vector3 centre, float radius, float angularSpeed,
            float baseY, float bobAmp, float bobFreq, System.Random rng,
            float yawOffset = 0f, bool grounded = false, float height = 0f,
            float diveTopY = 0f, float diveBottomY = 0f, float diveSpeed = 0f,
            float diveHoldMin = 2f, float diveHoldMax = 6f, float scale = 1f,
            bool roamer = false)
        {
            if (!meshes.ContainsKey(kind))
            {
                // Real-model kind whose mesh failed to load — already
                // logged in LoadCreatureMesh; skip silently.
                return;
            }
            GameObject go = new GameObject("Creature_" + kind + "_" + creatures.Count);
            go.transform.SetParent(transform, false);
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = meshes[kind];
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            Material[] multi;
            if (multiMaterials.TryGetValue(kind, out multi))
            {
                renderer.sharedMaterials = multi;
            }
            else
            {
                renderer.sharedMaterial = materials[kind];
            }
            // 2026-12-04 (build #118): the land animals spawn at
            // LandAnimalScale — every other kind passes the default
            // 1f, so only deer/wolf/fox grow. Update grounds them
            // with height * scale, so the ride height follows.
            go.transform.localScale = Vector3.one * scale;
            // No collider, no health, no AI — ambient by construction.
            // 2026-12-02 (galaxy map, build 18 — Vossk copy): the
            // orbit centre is this world's home — every home in
            // SpawnAll is a Terran coordinate, offset here so the
            // whole population mirrors at +20,000 m X. Heights /
            // depths (baseY) are world-independent; the grounded
            // kinds' baseY is sampled at the offset home in
            // SpawnAll, and Update re-samples the terrain under each
            // animal every frame (position-routed, so it reads the
            // right world's terrain).
            Creature c = new Creature();
            c.kind = kind;
            // 2026-12-26 (Jesse): the Water world is full of
            // sea life under the water, everywhere -- not just
            // at the fixed template homes by the stations.
            // Every swimming kind there is a roamer: when it
            // falls 250 m behind the player it re-homes near
            // him (25-60 m, depth band bracketing his depth),
            // so wherever he dives on the planet the water
            // around him is alive. Submersibles keep circling
            // their station pad and algae stay planted.
            c.roamer = roamer || (World == WorldId.Water
                && IsWaterKind(kind)
                && kind != Kind.Submersible
                && kind != Kind.DeepGoldenAlgae
                && kind != Kind.DeepBlueAlgae
                && kind != Kind.DeepBrownAlgae
                && kind != Kind.DeepRedAlgae
                && kind != Kind.DeepGreenAlgae);
            c.transform = go.transform;
            c.centre = centre + new Vector3(WorldData.WorldOffsetFor(World), 0f, 0f);
            c.radius = radius;
            c.angularSpeed = angularSpeed;
            c.phase = (float)rng.NextDouble() * Mathf.PI * 2f;
            c.baseY = baseY;
            c.bobAmp = bobAmp;
            c.bobFreq = bobFreq;
            c.yawOffset = yawOffset;
            c.grounded = grounded;
            c.height = height;
            c.scale = scale;
            // 2026-12-03 (build #75 — Jesse: NPCs that dive and
            // ascend in the water): a dive band (deep < shallow in
            // y) arms the depth cycle; no band (the defaults, and
            // every non-water kind) holds baseY exactly as before.
            // The first target is a random depth in the band and
            // the first hold is short, so the creature starts moving
            // through the water column within seconds of spawning.
            c.diveTopY = diveTopY;
            c.diveBottomY = diveBottomY;
            c.diveTopY0 = diveTopY;
            c.diveBottomY0 = diveBottomY;
            c.diveSpeed = diveSpeed;
            c.diveHoldMin = diveHoldMin;
            c.diveHoldMax = diveHoldMax;
            c.diveY = baseY;
            c.diveTargetY = baseY;
            c.diveHoldTimer = 0f;
            c.diveVerticalRate = 0f;
            if (diveBottomY < diveTopY)
            {
                c.diveY = Mathf.Clamp(baseY, diveBottomY, diveTopY);
                c.diveTargetY = PickDiveTarget(c, c.diveY);
                c.diveHoldTimer = (float)rng.NextDouble() * 2f;
            }
            creatures.Add(c);
            if (kind == Kind.Submersible)
            {
                submersibles.Add(go.transform);
            }
            if (garageHidden)
            {
                HideCreatureRenderers(go.transform);
            }
        }

        /// <summary>
        /// 2026-12-03 (build #75 — Jesse: NPCs that dive and ascend
        /// in the water): picks a new target depth inside the
        /// creature's band, at least 20% of the band away from the
        /// depth it is leaving, so every leg is a visible dive or
        /// ascend rather than a hover. The target is clamped to 3 m
        /// above the seabed under the creature (position-routed, so
        /// the Vossk ocean reads its own seabed) — the bands are
        /// far above the trench floor, so the clamp is a safety net,
        /// not the normal limit. The shallow end is never above
        /// WaterY - 2 m: the bands already sit below the surface.
        /// </summary>
        private static float PickDiveTarget(Creature c, float fromY)
        {
            float span = c.diveTopY - c.diveBottomY;
            float target = c.diveBottomY;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                target = Random.Range(c.diveBottomY, c.diveTopY);
                if (Mathf.Abs(target - fromY) >= span * 0.2f)
                {
                    break;
                }
            }
            Vector3 pos = c.transform != null ? c.transform.position : c.centre;
            float seabedFloor = TerrainGenerator.SampleHeight(pos.x, pos.z) + 3f;
            if (seabedFloor < c.diveTopY)
            {
                target = Mathf.Clamp(target, seabedFloor, c.diveTopY);
            }
            else
            {
                target = c.diveTopY;
            }
            return target;
        }

        private void Update()
        {
            // 2026-12-05 (build #123 — Jesse: no animals on land or
            // sea): self-healing garage hide. Every CloseGarage path
            // unhides (CloseGarage calls SetOutsideVehiclesHidden(false)
            // unconditionally, even when it was already closed), and
            // no other code touches the hide — but if ANY exit path
            // ever skips the restore, the creatures would stay
            // invisible forever with no error. The hide is only
            // meaningful while the garage is open, so a hidden
            // spawner with a closed garage restores itself here.
            // Runs before the #121 far-world gate, so the far
            // world's spawner heals too. The warning names the
            // fault in logcat if it ever fires.
            if (garageHidden && (GarageUI.Instance == null || !GarageUI.Instance.IsOpen))
            {
                Debug.LogWarning("[CreatureSpawner] Garage hide was stuck ON with the garage closed — restoring renderers.");
                SetGarageHidden(false);
            }
            // 2026-12-05 (build #121, Jesse — Vossk is very laggy):
            // the far world's surface creatures don't animate — 175
            // creatures per world, every frame, 20,000 m away past
            // the 6,000 m far plane. Skipping the loop freezes them
            // in place (elapsed stalls, so positions resume from
            // where they left off, no jump) and the mine creatures
            // still run: UpdateMineCreatures gates itself on the
            // player's x-world, so it stays correct for both mines.
            // 2026-12-08 (bird fix, normal play — Jesse: the eagle
            // hung motionless in normal gameplay, not just PhotoMode):
            // the gate used to read the cached GameManager.CurrentWorld,
            // but that only updates on load / respawn / gate / galaxy
            // trip — it goes stale during manual corridor flight (the
            // known corridor defect: CurrentWorld does not update while
            // flying between worlds), and a stale CurrentWorld froze
            // the world the player was physically in: its elapsed
            // never advanced, so every creature hung motionless, while
            // the far world's spawner (which nobody could see) kept
            // animating. Gate on the player's ACTUAL position instead
            // — WorldForX is the ground truth, same pattern as
            // UpdateMineCreatures below. Falls back to CurrentWorld
            // when there is no player vehicle yet (scene load).
            WorldId playerWorld = GameManager.CurrentWorld;
            VehicleController playerVc = GameManager.Instance != null
                ? GameManager.Instance.PlayerVehicle : null;
            if (playerVc != null)
            {
                playerWorld = WorldData.WorldForX(playerVc.transform.position.x);
            }
            // Build #408 (Jesse: no sea life seen in DEEP):
            // WorldForX edge mapping can read a neighbouring
            // generic world at the far side of a Deep ocean,
            // freezing its whole population. CurrentWorld is
            // authoritative after travel/load — animate when
            // either agrees. Same sea roster/density as
            // Terran Outpost and Earth (SpawnAll sea kinds).
            if (World != playerWorld && World != GameManager.CurrentWorld)
            {
                UpdateMineCreatures();
                return;
            }
            // 2026-12-08 (bird fix — Jesse: "This bird should
            // actually fly, not sit there"): ambient creatures run
            // on UNSCALED time. PhotoMode sets Time.timeScale = 0,
            // which zeroes Time.deltaTime — every creature driven
            // by scaled time froze mid-air in photos (the eagle
            // sat motionless in the sky). The action freeze is for
            // vehicles / NPCs / missiles / mission timers, not for
            // wildlife: a soaring eagle must keep soaring while the
            // player frames a shot. The #121 far-world gate above
            // still freezes the far world (it returns before
            // elapsed advances), so the lag fix is untouched.
            elapsed += Time.unscaledDeltaTime;
            for (int i = 0; i < creatures.Count; i++)
            {
                Creature c = creatures[i];
                float angle = c.phase + elapsed * c.angularSpeed;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                float y = c.baseY;
                float pitch = 0f;
                if (c.diveBottomY < c.diveTopY)
                {
                    // 2026-12-03 (build #75 — Jesse: NPCs that dive
                    // and ascend in the water): the depth cycle. Hold
                    // at the target depth until the timer runs out,
                    // then pick a new target and swim to it at
                    // diveSpeed; on arrival hold again. diveVerticalRate
                    // is the signed vertical speed this frame — it
                    // pitches the model nose-down on a dive and
                    // nose-up on an ascend, clamped to 25 deg so a
                    // slow swimmer never stands on its tail.
                    // Struct: write back below (mine creatures
                    // already do; surface creatures never mutated
                    // before this).
                    c.diveHoldTimer -= Time.unscaledDeltaTime;
                    if (c.diveHoldTimer <= 0f
                        && Mathf.Abs(c.diveY - c.diveTargetY) < 0.05f)
                    {
                        c.diveTargetY = PickDiveTarget(c, c.diveY);
                    }
                    float prevY = c.diveY;
                    c.diveY = Mathf.MoveTowards(c.diveY, c.diveTargetY,
                        c.diveSpeed * Time.unscaledDeltaTime);
                    c.diveVerticalRate = Time.unscaledDeltaTime > 0.0001f
                        ? (c.diveY - prevY) / Time.unscaledDeltaTime : 0f;
                    if (Mathf.Abs(c.diveY - c.diveTargetY) < 0.05f
                        && c.diveHoldTimer <= 0f)
                    {
                        c.diveHoldTimer = Random.Range(c.diveHoldMin, c.diveHoldMax);
                    }
                    y = c.diveY;
                    float horizontalSpeed = c.angularSpeed * c.radius;
                    pitch = Mathf.Clamp(
                        -Mathf.Atan2(c.diveVerticalRate,
                            Mathf.Max(horizontalSpeed, 0.1f)) * Mathf.Rad2Deg,
                        -25f, 25f);
                    creatures[i] = c;
                }
                Vector3 pos = new Vector3(
                    c.centre.x + cos * c.radius,
                    y + Mathf.Sin(elapsed * c.bobFreq + c.phase) * c.bobAmp,
                    c.centre.z + sin * c.radius);
                if (c.diveBottomY < c.diveTopY)
                {
                    // Never above the surface: the bob rides on top
                    // of the cycle depth, so a shallow fish could
                    // otherwise poke through WaterY (same clamp as
                    // OceanFishing's fish).
                    pos.y = Mathf.Min(pos.y, OceanBuilder.WaterY - 2f);
                }
                if (c.grounded)
                {
                    // Land animals walk on the terrain (the orbit
                    // crosses slopes, so a fixed baseY would float or
                    // sink them); the mesh is bbox-centred, so the
                    // centre rides at ground + height/2 (scaled).
                    pos.y = TerrainGenerator.SampleHeight(pos.x, pos.z) + c.height * c.scale * 0.5f;
                }
                if (IsWaterKind(c.kind) && pos.y > -50f)
                {
                    // 2026-12-10 (build #330 — Jesse: ocean animals
                    // on land): a sea creature orbits a home centre
                    // at a fixed radius, and nothing kept that orbit
                    // over water — a centre near the shore let the
                    // orbit carry a shark onto the beach, where it
                    // read as beached on the sand next to the car.
                    // Pull the creature back toward its centre until
                    // it is over water deep enough to hold it (the
                    // seabed below the surface and at least 1 m below
                    // the creature), so it swims along the shore
                    // instead of beaching. The centre is in the ocean
                    // by construction (fixed homes are offshore; the
                    // roamer re-home only picks water), so shrinking
                    // the radius always finds water. Deep creatures
                    // (y <= -50 m) are skipped — they are far below
                    // any beach and cannot read as beached.
                    float groundH = TerrainGenerator.SampleHeight(pos.x, pos.z);
                    // 2026-12-10 (build #332 — Jesse: sharks STILL on
                    // land in v325): the old trigger read "water"
                    // from height alone, but a dry hollow on land can
                    // sit below WaterY — the land-rect check (same
                    // rule as IsWaterAt / OceanBuilder.IsInOcean) is
                    // what makes a low spot ocean. Without it a shark
                    // over a hollow was left floating at its dive
                    // depth above dry sand. groundH is reused here so
                    // the rect check adds no extra terrain sample.
                    if (!OceanBuilder.IsOutsideLandRect(pos.x, pos.z)
                        || groundH >= OceanBuilder.WaterY || groundH > pos.y - 1f)
                    {
                        float r = c.radius;
                        bool found = false;
                        for (int attempt = 0; attempt < 5 && !found; attempt++)
                        {
                            r *= 0.5f;
                            float tx = c.centre.x + cos * r;
                            float tz = c.centre.z + sin * r;
                            float th = TerrainGenerator.SampleHeight(tx, tz);
                            // 2026-12-10 (build #332): the candidate
                            // must be over real water, not a dry hollow
                            // — the land-rect check (th is reused, so
                            // no extra sample). See IsWaterAt.
                            if (OceanBuilder.IsOutsideLandRect(tx, tz)
                                && th < OceanBuilder.WaterY && th <= pos.y - 1f)
                            {
                                pos.x = tx;
                                pos.z = tz;
                                found = true;
                            }
                        }
                        if (!found)
                        {
                            // Even the centre is too shallow / on land
                            // — park the creature at its centre (the
                            // home is meant to be offshore; the roamer
                            // re-home will move it back into the water).
                            pos.x = c.centre.x;
                            pos.z = c.centre.z;
                        }
                    }
                }
                // 2026-12-10 (build #331 — Jesse: sharks STILL on
                // land in v324, flying in the air over the desert):
                // the v324 clamp above only moves the creature in
                // X/Z — a sea creature whose Y is above the surface
                // stays flying over land. The dive-band clamp above
                // caps the orbit Y, but it only runs for creatures
                // with a dive band, and it cannot fix a Y that was
                // set after Update (OceanFishing's LateUpdate flee /
                // returning offset — see that file). This is the
                // backstop: no water kind ever sits above the surface
                // after Update, whatever put it there. The seabed
                // floor keeps it from sinking under the terrain where
                // the water is shallow; over land (no water column)
                // it pins just under the surface so it never reads
                // as flying — the X/Z clamp already pulled it toward
                // water, and the roamer re-home moves it on.
                if (IsWaterKind(c.kind))
                {
                    // 2026-12-10 (build #332 — Jesse: sharks STILL on
                    // land in v325): the v325 backstop below assumed
                    // "terrain below WaterY = water", but a dry hollow
                    // on land can sit below the waterline — the old
                    // code clamped the shark into [hollow floor + 1,
                    // surface - 2], so it kept its dive depth and
                    // floated above dry sand. The land test is
                    // IsWaterAt inlined (one sample): outside the
                    // land rect AND terrain below the surface.
                    float groundH = TerrainGenerator.SampleHeight(pos.x, pos.z);
                    if (!OceanBuilder.IsOutsideLandRect(pos.x, pos.z)
                        || groundH >= OceanBuilder.WaterY)
                    {
                        // Over dry land — including a hollow below the
                        // waterline: hide just under the terrain so it
                        // never reads as flying or beached. The X/Z
                        // clamp above already pulled it toward real
                        // water; the roamer re-home moves it on.
                        pos.y = groundH - 1f;
                    }
                    else
                    {
                        float seabed = groundH + 1f;
                        float surface = OceanBuilder.WaterY - 2f;
                        if (seabed > surface)
                        {
                            pos.y = surface;
                        }
                        else
                        {
                            pos.y = Mathf.Clamp(pos.y, seabed, surface);
                        }
                    }
                }
                c.transform.position = pos;
                // Face the direction of travel: d/dAngle = (-sin, 0, cos).
                // yawOffset turns models whose nose is not +Z (the
                // gull's head is at -X: +90 deg). pitch is 0 for
                // every kind except diving water creatures.
                float yaw = Mathf.Atan2(-sin, cos) * Mathf.Rad2Deg + c.yawOffset;
                c.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            }
            // 2026-12-05 (build #123 — Jesse: no animals): roamer
            // re-homing — a share of the population follows the
            // player's area so driving around meets animals. Only
            // the current world's spawner runs this (the #121 gate
            // above already returned for the far world).
            roamCheckTimer -= Time.unscaledDeltaTime;
            if (roamCheckTimer <= 0f)
            {
                roamCheckTimer = RoamCheckInterval;
                RehomeRoamers();
            }
            UpdateMineCreatures();
        }

        // ------------------------------------------------------------------
        // Roamers (2026-12-05, build #123 — Jesse: no animals on
        // land or sea). A share of the population re-homes near the
        // player when far away, so driving around meets animals
        // instead of them sitting at fixed homes hundreds of metres
        // from any road the player is on. The fixed homes stay —
        // they are the wild population — and the roamers are the
        // encounter population. A re-home moves the animal's orbit
        // centre (never the animal itself mid-step); it only fires
        // when the animal is far away AND off-screen, so the player
        // never sees a pop. Land roamers keep the fixed homes' rule
        // (26-34 m off a road centreline); sea roamers keep their
        // depth band and only follow the player over water. Only
        // the current world's spawner re-homes (the #121 gate
        // freezes the far world), and the same code runs in both
        // worlds (position-routed), so Vossk roamers follow the
        // player in Vossk too.
        // ------------------------------------------------------------------
        private void RehomeRoamers()
        {
            VehicleController player = GameManager.Instance != null
                ? GameManager.Instance.PlayerVehicle : null;
            if (player == null)
            {
                return;
            }
            Vector3 playerPos = player.transform.position;
            Camera cam = Camera.main;
            for (int i = 0; i < creatures.Count; i++)
            {
                Creature c = creatures[i];
                if (!c.roamer)
                {
                    continue;
                }
                Vector3 cur = c.transform.position;
                float dxz = Vector2.Distance(
                    new Vector2(cur.x, cur.z), new Vector2(playerPos.x, playerPos.z));
                // 2026-12-26 (Jesse): every swimming kind
                // re-homes as a sea roamer (Water world's
                // full sea life), not just fish/sharks.
                bool isSea = IsWaterKind(c.kind);
                float far = isSea ? SeaRoamFarDistance : LandRoamFarDistance;
                // 2026-12-06 (build #201 — Jesse: fish at all
                // depths): a sea roamer also re-homes on vertical
                // separation — diving 600 m straight down leaves
                // dxz ~ 0, so a horizontal-only trigger would
                // strand the school in the shallows while the
                // player dives deep. Land roamers stay horizontal
                // (their world is flat).
                float separation = isSea
                    ? Mathf.Max(dxz, Mathf.Abs(cur.y - playerPos.y))
                    : dxz;
                if (separation < far)
                {
                    continue;
                }
                if (IsOnScreen(cur, cam))
                {
                    continue;
                }
                if (isSea)
                {
                    RehomeSeaRoamer(ref c, playerPos);
                }
                else if (c.grounded)
                {
                    RehomeLandRoamer(ref c, playerPos);
                }
                creatures[i] = c;
            }
        }

        /// <summary>True when the animal is close enough and central enough that the player could be looking at it — never teleport those.</summary>
        private static bool IsOnScreen(Vector3 pos, Camera cam)
        {
            if (cam == null)
            {
                return false;
            }
            Vector3 to = pos - cam.transform.position;
            float dist = to.magnitude;
            if (dist > RoamVisibleDistance || dist < 1f)
            {
                return false;
            }
            return Vector3.Dot(to / dist, cam.transform.forward) > RoamVisibleDot;
        }

        private void RehomeLandRoamer(ref Creature c, Vector3 playerPos)
        {
            Vector2[][] polys = RoadBuilder.AllRoadPolylinesFor(World);
            for (int attempt = 0; attempt < 10; attempt++)
            {
                Vector2[] poly = polys[Random.Range(0, polys.Length)];
                if (poly.Length < 2)
                {
                    continue;
                }
                int seg = Random.Range(0, poly.Length - 1);
                float t = Random.value;
                float px = Mathf.Lerp(poly[seg].x, poly[seg + 1].x, t);
                float pz = Mathf.Lerp(poly[seg].y, poly[seg + 1].y, t);
                float dx = poly[seg + 1].x - poly[seg].x;
                float dz = poly[seg + 1].y - poly[seg].y;
                float len = Mathf.Sqrt(dx * dx + dz * dz);
                if (len < 0.01f)
                {
                    continue;
                }
                // Same verge rule as the fixed homes: 26-34 m off the
                // centreline, random side.
                float side = Random.value < 0.5f ? 1f : -1f;
                float off = 26f + Random.value * 8f;
                float nx = px + (-dz / len) * side * off;
                float nz = pz + (dx / len) * side * off;
                float d = Vector2.Distance(new Vector2(nx, nz),
                    new Vector2(playerPos.x, playerPos.z));
                if (d < LandRoamMinDistance || d > LandRoamMaxDistance)
                {
                    continue;
                }
                if (TerrainGenerator.SampleHeight(nx, nz) <= OceanBuilder.WaterY + 1f)
                {
                    continue;
                }
                SetRoamerCentre(ref c, new Vector3(nx, 0f, nz));
                return;
            }
            // Fallback: open ground near the player (a deer in a
            // field is still an encounter — the roadside rule is a
            // preference, not a requirement).
            for (int attempt = 0; attempt < 6; attempt++)
            {
                float ang = Random.value * Mathf.PI * 2f;
                float dist = 120f + Random.value * 80f;
                float nx = playerPos.x + Mathf.Cos(ang) * dist;
                float nz = playerPos.z + Mathf.Sin(ang) * dist;
                if (TerrainGenerator.SampleHeight(nx, nz) <= OceanBuilder.WaterY + 1f)
                {
                    continue;
                }
                SetRoamerCentre(ref c, new Vector3(nx, 0f, nz));
                return;
            }
        }

        private void RehomeSeaRoamer(ref Creature c, Vector3 playerPos)
        {
            // Fish have no business on land: only follow the player
            // while they are over water (diving, or flying over the
            // ocean — the schools are visible from above through
            // the transparent surface when they cycle shallow).
            // 2026-12-10 (build #332): the old height-only test let
            // a roamer re-home into a dry hollow below the waterline
            // when the player drove over one — IsWaterAt adds the
            // land-rect check, so the centre is over real water.
            if (!IsWaterAt(playerPos.x, playerPos.z))
            {
                return;
            }
            for (int attempt = 0; attempt < 6; attempt++)
            {
                float ang = Random.value * Mathf.PI * 2f;
                float dist = SeaRoamMinDistance + Random.value * (SeaRoamMaxDistance - SeaRoamMinDistance);
                float nx = playerPos.x + Mathf.Cos(ang) * dist;
                float nz = playerPos.z + Mathf.Sin(ang) * dist;
                // 2026-12-10 (build #332): the new centre must be
                // over real water, not a dry hollow below the
                // waterline — see IsWaterAt.
                if (!IsWaterAt(nx, nz))
                {
                    continue;
                }
                // 2026-12-06 (build #201): the new home must be
                // deep enough for the player's depth — a centre
                // over the shelf while the player is 600 m down
                // would put the school inside the terrain. The
                // seabed at the new centre must sit at least 3 m
                // below the player (the dive band's own floor).
                if (playerPos.y < OceanBuilder.WaterY
                    && TerrainGenerator.SampleHeight(nx, nz) + 3f > playerPos.y)
                {
                    continue;
                }
                SetRoamerCentre(ref c, new Vector3(nx, 0f, nz));
                // 2026-12-06 (build #201): follow the player in
                // depth too — the band brackets his depth while
                // he dives, and goes back to the school's own
                // shallow band when he flies over the ocean.
                SetSeaRoamerDepth(ref c, playerPos, nx, nz);
                return;
            }
        }

        /// <summary>
        /// 2026-12-06 (build #201 — Jesse: fish at all depths):
        /// a sea roamer's dive band follows the player's depth.
        /// While he dives the band brackets his depth (+/- 40 m,
        /// clamped to WaterY - 2 m above and the seabed + 3 m
        /// below), so the school is always swimming where he is
        /// — at any depth, down to the seabed. While he flies
        /// over the ocean the band goes back to the school's own
        /// shallow band. The depth snaps at once (invisible: a
        /// re-home only fires far away and off-screen); the cycle
        /// then carries on inside the new band.
        /// </summary>
        private void SetSeaRoamerDepth(ref Creature c, Vector3 playerPos, float centreX, float centreZ)
        {
            if (c.diveBottomY0 >= c.diveTopY0)
            {
                return;
            }
            float seabedFloor = TerrainGenerator.SampleHeight(centreX, centreZ) + 3f;
            if (playerPos.y < OceanBuilder.WaterY)
            {
                c.diveTopY = Mathf.Min(playerPos.y + 40f, OceanBuilder.WaterY - 2f);
                c.diveBottomY = Mathf.Max(playerPos.y - 40f, seabedFloor);
                if (c.diveBottomY >= c.diveTopY)
                {
                    c.diveBottomY = c.diveTopY - 1f;
                }
            }
            else
            {
                c.diveTopY = c.diveTopY0;
                c.diveBottomY = c.diveBottomY0;
            }
            c.diveY = Mathf.Clamp(Random.Range(c.diveBottomY, c.diveTopY), seabedFloor, c.diveTopY);
            c.diveTargetY = c.diveY;
            c.diveHoldTimer = Random.value * 2f;
        }

        private void SetRoamerCentre(ref Creature c, Vector3 worldPos)
        {
            c.centre = new Vector3(worldPos.x, c.centre.y, worldPos.z);
            if (c.grounded)
            {
                c.baseY = TerrainGenerator.SampleHeight(worldPos.x, worldPos.z)
                    + c.height * c.scale * 0.5f;
            }
            // Fresh orbit phase, so the animal doesn't retrace the
            // exact arc it was walking at the old home.
            c.phase = Random.value * Mathf.PI * 2f;
        }

        // ------------------------------------------------------------------
        // Mine creatures (2026-11-30, Jesse: giant rats + moles
        // running around the tunnels). Ambient system, same reason
        // as the surface animals: they are neutral creatures, not
        // lockable/combat NPCs — no colliders, no VehicleHealth, no
        // NpcAI, never in GetLiveNpcs(), so guns cannot hit them and
        // missiles cannot lock them. Neutral is structural.
        //
        // LOOPS — closed rectangles on the tunnel-grid centrelines
        // (N-S x = -750/-375/0/375/750, E-W z = -750/-375/0/375/750;
        // each creature runs down one tunnel, turns at a junction,
        // and comes back along another). Quadrant loops are 3000 m
        // round, the inner loop 3000 m, the outer loop 6000 m.
        //   Rats x8 (scale 3x — 1.34 x 2.35 x 3.00 m): 2 per
        //     quadrant loop, 4.5 / 5.5 m/s, starting on opposite
        //     sides (0 / 1500 m along).
        //   Moles x6 (scale 4x — 2.15 x 1.41 x 2.00 m): 3 on the
        //     inner loop, 3 on the outer loop, 2.5 / 3.0 / 3.5 m/s.
        // Spawn/despawn follows the moon-NPC precedent: the whole
        // population is created when MineGateway.IsUnderground goes
        // true and destroyed quietly (no explosion, no queue) when
        // it goes false. A save loaded underground restores the
        // flag, so the next Update spawns them.
        // ------------------------------------------------------------------
        private void UpdateMineCreatures()
        {
            // 2026-12-02 (galaxy map, build 18 — Vossk copy): each
            // instance only runs its mine population while the player
            // is underground in ITS OWN world (read from the
            // player's x — Terran mine x -1000..1000, Vossk mine
            // x 19000..21000). Without the gate both instances
            // would spawn rats in both mines at once.
            VehicleController player = GameManager.Instance != null
                ? GameManager.Instance.PlayerVehicle : null;
            bool underground = MineGateway.IsUnderground
                && player != null
                && WorldData.WorldForX(player.transform.position.x) == World;
            if (underground && !mineCreaturesActive)
            {
                SpawnMineCreatures();
                mineCreaturesActive = true;
            }
            else if (!underground && mineCreaturesActive)
            {
                DespawnMineCreatures();
                mineCreaturesActive = false;
            }
            if (!mineCreaturesActive)
            {
                return;
            }
            for (int i = 0; i < mineCreatures.Count; i++)
            {
                Creature c = mineCreatures[i];
                c.pathDist += c.pathSpeed * Time.unscaledDeltaTime;
                if (c.pathDist >= c.pathLength)
                {
                    c.pathDist -= c.pathLength;
                }
                Vector3 pos;
                Vector3 dir;
                LoopPoint(c.path, c.pathDist, out pos, out dir);
                // Ground on the tunnel floor wherever the world
                // worker puts it (UndergroundHeightAt is the tunnel
                // -grid height); the mesh is bbox-centred, so the
                // centre rides at floor + height/2 (scaled).
                pos.y = MineGateway.UndergroundHeightAt(pos.x, pos.z)
                    + c.height * c.scale * 0.5f;
                c.transform.position = pos;
                // Face the direction of travel. Both mine models are
                // nose +Z (rat pre-rotated, preview-verified; mole
                // authored facing +Z, preview-verified), so no yaw
                // offset — unlike the gull, whose head is at -X and
                // needs +90 deg.
                float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg + c.yawOffset;
                c.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                mineCreatures[i] = c;
            }
        }

        private void SpawnMineCreatures()
        {
            // Quadrant loops: each runs down one tunnel, turns at a
            // junction, and comes back along another. Y is a dummy
            // here — UpdateMineCreatures grounds every step on
            // UndergroundHeightAt.
            Vector3[] loopNW = new Vector3[]
            {
                new Vector3(-750f, 0f, -750f), new Vector3(0f, 0f, -750f),
                new Vector3(0f, 0f, 0f), new Vector3(-750f, 0f, 0f),
            };
            Vector3[] loopNE = new Vector3[]
            {
                new Vector3(0f, 0f, -750f), new Vector3(750f, 0f, -750f),
                new Vector3(750f, 0f, 0f), new Vector3(0f, 0f, 0f),
            };
            Vector3[] loopSW = new Vector3[]
            {
                new Vector3(-750f, 0f, 0f), new Vector3(0f, 0f, 0f),
                new Vector3(0f, 0f, 750f), new Vector3(-750f, 0f, 750f),
            };
            Vector3[] loopSE = new Vector3[]
            {
                new Vector3(0f, 0f, 0f), new Vector3(750f, 0f, 0f),
                new Vector3(750f, 0f, 750f), new Vector3(0f, 0f, 750f),
            };
            Vector3[] loopInner = new Vector3[]
            {
                new Vector3(-375f, 0f, -375f), new Vector3(375f, 0f, -375f),
                new Vector3(375f, 0f, 375f), new Vector3(-375f, 0f, 375f),
            };
            Vector3[] loopOuter = new Vector3[]
            {
                new Vector3(-750f, 0f, -750f), new Vector3(750f, 0f, -750f),
                new Vector3(750f, 0f, 750f), new Vector3(-750f, 0f, 750f),
            };
            // Rats x8: 2 per quadrant loop, opposite sides.
            SpawnMineCreature(Kind.GiantRat, loopNW, 4.5f, 0f, 3f, 0.783f);
            SpawnMineCreature(Kind.GiantRat, loopNW, 5.5f, 1500f, 3f, 0.783f);
            SpawnMineCreature(Kind.GiantRat, loopNE, 4.5f, 0f, 3f, 0.783f);
            SpawnMineCreature(Kind.GiantRat, loopNE, 5.5f, 1500f, 3f, 0.783f);
            SpawnMineCreature(Kind.GiantRat, loopSW, 4.5f, 0f, 3f, 0.783f);
            SpawnMineCreature(Kind.GiantRat, loopSW, 5.5f, 1500f, 3f, 0.783f);
            SpawnMineCreature(Kind.GiantRat, loopSE, 4.5f, 0f, 3f, 0.783f);
            SpawnMineCreature(Kind.GiantRat, loopSE, 5.5f, 1500f, 3f, 0.783f);
            // Moles x6: 3 inner, 3 outer.
            SpawnMineCreature(Kind.GiantMole, loopInner, 2.5f, 0f, 4f, 0.353f);
            SpawnMineCreature(Kind.GiantMole, loopInner, 3.0f, 1000f, 4f, 0.353f);
            SpawnMineCreature(Kind.GiantMole, loopInner, 3.5f, 2000f, 4f, 0.353f);
            SpawnMineCreature(Kind.GiantMole, loopOuter, 2.5f, 0f, 4f, 0.353f);
            SpawnMineCreature(Kind.GiantMole, loopOuter, 3.0f, 2000f, 4f, 0.353f);
            SpawnMineCreature(Kind.GiantMole, loopOuter, 3.5f, 4000f, 4f, 0.353f);
        }

        private void SpawnMineCreature(Kind kind, Vector3[] loop, float speed,
            float startDist, float scale, float height)
        {
            if (!meshes.ContainsKey(kind))
            {
                // Real-model kind whose mesh failed to load — already
                // logged in LoadCreatureMesh; skip silently.
                return;
            }
            GameObject go = new GameObject("MineCreature_" + kind + "_" + mineCreatures.Count);
            go.transform.SetParent(transform, false);
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = meshes[kind];
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            Material[] multi;
            if (multiMaterials.TryGetValue(kind, out multi))
            {
                renderer.sharedMaterials = multi;
            }
            else
            {
                renderer.sharedMaterial = materials[kind];
            }
            // No collider, no health, no AI — ambient by construction.
            go.transform.localScale = Vector3.one * scale;
            // 2026-12-02 (galaxy map, build 18 — Vossk copy): the
            // loop vertices are Terran tunnel coords — offset them
            // into this world's mine, so Vossk rats run the Vossk
            // tunnels. LoopLength is computed on the offset loop
            // (same lengths, same speeds).
            Vector3[] worldLoop = new Vector3[loop.Length];
            float ox = WorldData.WorldOffsetFor(World);
            for (int i = 0; i < loop.Length; i++)
            {
                worldLoop[i] = loop[i] + new Vector3(ox, 0f, 0f);
            }
            Creature c = new Creature();
            c.kind = kind;
            c.transform = go.transform;
            c.path = worldLoop;
            c.pathSpeed = speed;
            c.pathDist = startDist;
            c.pathLength = LoopLength(worldLoop);
            c.scale = scale;
            c.height = height;
            c.yawOffset = 0f; // both mine models are nose +Z
            mineCreatures.Add(c);
            if (garageHidden)
            {
                HideCreatureRenderers(go.transform);
            }
        }

        private void DespawnMineCreatures()
        {
            for (int i = 0; i < mineCreatures.Count; i++)
            {
                if (mineCreatures[i].transform != null)
                {
                    Destroy(mineCreatures[i].transform.gameObject);
                }
            }
            mineCreatures.Clear();
        }

        private static float LoopLength(Vector3[] loop)
        {
            float total = 0f;
            for (int i = 0; i < loop.Length; i++)
            {
                total += Vector3.Distance(loop[i], loop[(i + 1) % loop.Length]);
            }
            return total;
        }

        private static void LoopPoint(Vector3[] loop, float dist, out Vector3 pos, out Vector3 dir)
        {
            float d = dist;
            for (int i = 0; i < loop.Length; i++)
            {
                Vector3 a = loop[i];
                Vector3 b = loop[(i + 1) % loop.Length];
                float seg = Vector3.Distance(a, b);
                if (d <= seg || i == loop.Length - 1)
                {
                    float t = seg > 0f ? Mathf.Clamp01(d / seg) : 0f;
                    pos = Vector3.Lerp(a, b, t);
                    dir = (b - a).normalized;
                    return;
                }
                d -= seg;
            }
            pos = loop[0];
            dir = Vector3.forward;
        }
    }
}
