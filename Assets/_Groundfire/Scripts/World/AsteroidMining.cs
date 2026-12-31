using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// GoF2-style asteroids: shootable, destroyable, mineable with a
    /// drill (2026-12-02, Jesse: "Allow the users to shoot at
    /// asteroids and destroy them. And allow the users to mine the
    /// asteroids if they have a drill equipped. Like the ones on
    /// Galaxy on Fire 2. Set up the whole drilling system just like
    /// Galaxy on Fire 2.").
    ///
    /// GOF2 RESEARCH (read, not remembered):
    ///   - Wiki "Mining" (galaxyonfire.fandom.com/wiki/Mining):
    ///     mining needs a mining drill; drills carry Handling %
    ///     (drill control / slipping) and Yield % (how much ore can
    ///     be mined); the most that can be mined at a time is 62 t
    ///     plus 1 t core from a class-A asteroid, only with Gunant's
    ///     Drill (100% yield); a scanner tells the asteroid's class
    ///     and ore (only Hiroto Ultrascan names class-A without a
    ///     full scan); to mine, centre the reticule on the asteroid
    ///     and press fire to dock onto it (autopilot); the mining
    ///     GUI shows the drill as a small circle with a rotating
    ///     crosshair and the asteroid as concentric circles, with a
    ///     yellow stability bar underneath; keeping the drill centred
    ///     extracts ore, layers disappear and the extraction rate
    ///     rises toward the centre; when all the ore is out the
    ///     asteroid collapses and the ore is in the cargo bay; if
    ///     the drill drifts off the layers the stability bar drains
    ///     and enough damage collapses the asteroid with NO ore;
    ///     pressing fire aborts and keeps the ore mined so far (half
    ///     yield on Extreme); scanning without a drill shows "No
    ///     drill installed"; hostile ships can break asteroids with
    ///     their weapons just like the player; running into an
    ///     asteroid destroys it, sometimes leaving a piece for the
    ///     tractor beam.
    ///   - Wiki "Asteroids": asteroids hold one of the eleven or
    ///     twelve ores, ranked A-D; A yields the most ore plus a
    ///     core if skilled enough, D the least but easiest to mine;
    ///     ramming one deals 20 damage; colliding with A-class
    ///     occasionally drops small amounts of ore.
    ///   - Wiki "Core": every class-A asteroid contains a core;
    ///     cores are ~5x as valuable as the ore; if the hold fills
    ///     while mining a class-A asteroid and the core is mined,
    ///     the core takes precedence and replaces 1 t of the ore.
    ///   - Wiki drill pages + "Loma Prices - Android": the five
    ///     mining lasers are IMT Extract 1.3 (30% handling, 60%
    ///     yield), IMT Extract 2.7 (50/50), K'yuul (80/40),
    ///     IMT Extract 4.0X (60/80), Gunant's Drill (100/100,
    ///     tech level 10, blueprint in Mido / Var Hastra).
    ///   - GoF2 game data (items_42, fid 32 handling / fid 33
    ///     yield — ~/workspace/indestructible_overhaul_100_wingmen/
    ///     save_editor_v7_work/items42_recs.json): 1.3 = 30/60,
    ///     2.7 = 40/60, K'yuul = 50/75, 4.0X = 60/80, Gunant's =
    ///     100/100. The wiki/stock values are used for 2.7 and
    ///     K'yuul (the catalogue already documents that dispute);
    ///     the rest agree.
    ///   - GoF2 Full HD manual: "install a drill to your ship and
    ///     then hold an asteroid in the crosshairs until the 'dock'
    ///     button appears."
    ///
    /// GROUNDFIRE ADAPTATIONS (flagged, not GoF2 numbers):
    ///   - No mining-GUI minigame: this change may not touch the
    ///     HUD or the buttons (other build #12 work owns those
    ///     files), so the drill is steadied by keeping the crosshair
    ///     on the rock instead of a GUI circle, and Handling drives
    ///     the extraction rate plus random "slips" that cost
    ///     stability. USE engages the drill (GoF2 uses the fire
    ///     button to dock; here FIRE must keep shooting).
    ///   - Class ore maxima: A = 62 t is wiki-attested; B = 40,
    ///     C = 25, D = 12 is a Groundfire ladder (the wiki only
    ///     says ore decreases A to D).
    ///   - Extraction rate (1.5 t/s base, rising toward the centre)
    ///     is a Groundfire number (the wiki says only "slow, but
    ///     increases the closer it digs towards the center").
    ///   - Asteroid HP (~10 shots of the player's current primary,
    ///     scaled by rock size) adapts GoF1's "a few shots with any
    ///     weapon" — GoF2 publishes no asteroid HP.
    ///   - Destroyed rocks respawn after 120 s with a fresh class
    ///     and ore, so the belt stays at 24 (GoF2 respawns on
    ///     system re-entry; Groundfire has no re-entry).
    ///   - Missiles and turrets cannot target asteroids: Groundfire
    ///     missiles only chase a locked NPC and turrets only engage
    ///     hostile NPCs, so primaries are the weapon path (GoF1's
    ///     "any weapon or missile" line is noted, not followed).
    ///   - Tractor beam (build #188, Jesse): shooting a rock to
    ///     destruction shatters it into 5-6 pieces and a fitted
    ///     tractor beam pulls the pieces' ore into cargo (GoF2:
    ///     a destroyed rock "sometimes leav[es] a piece for the
    ///     tractor beam"). Without a beam the pieces drift away
    ///     and the ore is lost with them. The class-A core stays
    ///     drill-only: a shattered class-A rock yields ore, never
    ///     its core.
    ///   - Bumps (build #190, Jesse: "I want it shatter when
    ///     Bumped too"): a bump counts as a hit toward the 3-hit
    ///     shatter, one per distinct bump (2 s cooldown per
    ///     rock), never while the rock is being drilled — see
    ///     Asteroid.RegisterBump. Only the player's bumps count:
    ///     NPC controllers are disabled and never reach the
    ///     push-out that reports them.
    ///   - Tractor beam ray (build #193, Jesse: "Show the mining
    ///     tractor beam ray for each tractor beam from each game"):
    ///     while a fragment is homing to the ship it carries its
    ///     own ray (a LineRenderer from the ship's muzzle to the
    ///     fragment, same additive URP/Unlit recipe as the drill
    ///     beam). One treatment per beam item — colour + width by
    ///     fitted beam (see TractorBeamRayColor /
    ///     TractorBeamRayWidth); GoF2 publishes no beam colours,
    ///     so the four hues are Groundfire choices, none of them
    ///     the drill beam's gold. No beam fitted, or nothing
    ///     homing, means no ray. The catalogue has exactly four
    ///     tractor beams, all GoF2 (AB-1 Retractor, AB-2 Glue
    ///     Gun, AB-3 Kingfisher, AB-4 Octopus) — no Deep / Space
    ///     Commander tractor beam exists in the catalogue, so
    ///     there is no per-game distinction to make.
    ///   - Tractor beam collection speed (build #194, Jesse:
    ///     "Ok have them differ in speed for collecting the
    ///     ore"): the lock-time / automatic differences are now
    ///     modelled — manual beams take their GoF2 lock time
    ///     (items_42 fid 24: Retractor 4.0 s, Glue Gun 1.8 s)
    ///     before the pieces start homing, and the pieces home
    ///     at a per-beam speed (Retractor 0.5x, Glue Gun 0.75x,
    ///     Kingfisher 1.0x, Octopus 1.5x — Groundfire numbers,
    ///     GoF2 publishes no homing speed, so the ladder follows
    ///     the beams' tier/price order). Automatic beams lock
    ///     instantly. The arcs are enforced (items_42 fid 23:
    ///     Kingfisher front arc only, Octopus 360°; manual beams
    ///     have no arc in the GoF2 data — fid 23 = 0 is
    ///     "manual", not an arc — so their only limit is the
    ///     lock + speed). The ray follows each beam's own timing:
    ///     a manual beam's ray is up during its lock, an auto
    ///     beam's ray starts at once, and every ray stays up
    ///     while its fragment homes. Ordering: Retractor slowest,
    ///     Octopus fastest. Amounts and cargo rules unchanged.
    ///   - Build #488 (Jesse): ore enters cargo ton by ton as
    ///     it is collected while drilling (supersedes the old
    ///     bank-until-the-operation-ends rule; GoF2: ore reaches the hold only when you
    ///     stop or finish), so a stability collapse loses it all.
    /// </summary>
    public enum AsteroidClass { A, B, C, D }

    /// <summary>
    /// One belt rock: class, ore, HP and the collapse/respawn cycle.
    /// Attached by SpaceAsteroids at spawn; the belt count, positions
    /// and collision push-out are unchanged — a rock still pushes the
    /// vehicle out until it is destroyed, and a destroyed rock stops
    /// colliding (its collider is switched off at collapse).
    /// </summary>
    public class Asteroid : MonoBehaviour
    {
        /// <summary>Destroyed rocks come back after this long, with a
        /// fresh class and ore, so the belt stays at 24.</summary>
        public const float RespawnDelay = 120f;

        /// <summary>Build #188 (Jesse): a rock shatters after this
        /// many hits land on it — 3 shots, whatever the HP says. A
        /// "hit" is one weapon shot landing (VehicleWeapon.Shoot
        /// → ApplyDamage; player and NPC shots share the path;
        /// twin guns count per barrel). Build #190 (Jesse: "I
        /// want it shatter when Bumped too"): a bump counts as a
        /// hit too — 3 bumps, or any mix of shots + bumps,
        /// shatters the rock. See RegisterBump for the per-bump
        /// cooldown and the drilling suppression.</summary>
        public const int HitsToShatter = 3;

        /// <summary>Build #190: minimum seconds between two
        /// counted bumps on the same rock. The push-out fires
        /// every frame while the ship is in contact, so without
        /// this a ship pressed against a rock would rack up 3
        /// hits in one second; with it, one long press counts at
        /// most once per 2 s (3 hits in ~4 s of leaning), while
        /// three deliberate rams — approach, hit, back off,
        /// repeat — count at once. 2 s, a Groundfire number: a
        /// deliberate ram cycle takes longer than that at any
        /// speed, and a 4 s lean-to-shatter still feels like
        /// "bumped it three times".</summary>
        public const float BumpCooldown = 2f;

        private const float CollapseDuration = 0.55f;
        private const float ShotsToBreak = 10f;
        private const float MinShrinkScale = 0.55f;

        private static readonly List<Asteroid> all = new List<Asteroid>();
        public static List<Asteroid> All { get { return all; } }

        private static readonly CommodityId[] OreTypes = new CommodityId[]
        {
            CommodityId.Gold, CommodityId.Titanium, CommodityId.Iron,
            CommodityId.Orichalzine, CommodityId.Pyresium, CommodityId.Sodil,
            CommodityId.Doxtrite, CommodityId.Cesogen, CommodityId.Perrius,
            CommodityId.Hypanium, CommodityId.VoidCrystals, CommodityId.Novanium
        };

        /// <summary>Build #478 (v470, Jesse): the belt rocks are the
        /// Galaxy on Fire 2 asteroid meshes he supplied
        /// (asteroid_01, and asteroid_void with its magenta crystals
        /// for Void Crystals), tinted per ore so each type reads by
        /// colour like the GoF2 ore icons: gold orange, titanium
        /// blue-grey, iron grey, orichalzine green, pyresium
        /// yellow-olive, sodil purple, doxtrite teal, cesogen pink,
        /// perrius red, hypanium slate blue, void crystals magenta,
        /// novanium burnt orange. The diffuse texture is dark, so
        /// the material colour is the ore colour brightened
        /// (0.55 + 1.5x per channel) — the rock keeps its cratered
        /// texture and still reads as its ore. Mining yields are
        /// unchanged: the colour IS the ore the rock gives.</summary>
        public static Color OreTint(CommodityId ore)
        {
            switch (ore)
            {
                case CommodityId.Gold: return new Color(1.00f, 0.62f, 0.15f);
                case CommodityId.Titanium: return new Color(0.62f, 0.72f, 0.85f);
                case CommodityId.Iron: return new Color(0.55f, 0.60f, 0.58f);
                case CommodityId.Orichalzine: return new Color(0.25f, 0.85f, 0.35f);
                case CommodityId.Pyresium: return new Color(0.85f, 0.80f, 0.35f);
                case CommodityId.Sodil: return new Color(0.62f, 0.35f, 0.95f);
                case CommodityId.Doxtrite: return new Color(0.30f, 0.75f, 0.72f);
                case CommodityId.Cesogen: return new Color(0.95f, 0.55f, 0.75f);
                case CommodityId.Perrius: return new Color(0.95f, 0.30f, 0.25f);
                case CommodityId.Hypanium: return new Color(0.45f, 0.55f, 0.90f);
                case CommodityId.VoidCrystals: return new Color(1.00f, 0.35f, 1.00f);
                case CommodityId.Novanium: return new Color(1.00f, 0.45f, 0.20f);
                default: return Color.white;
            }
        }

        private static Mesh s_rockMesh;
        private static Mesh s_voidMesh;
        private static Mesh s_magmaMesh;
        private static Mesh s_iceMesh;
        private static Mesh s_junkMesh;
        private static Mesh s_voidJunkMesh;
        private static Mesh s_magmaJunkMesh;
        private static readonly System.Collections.Generic.Dictionary<CommodityId, Material>
            s_oreMaterials = new System.Collections.Generic.Dictionary<CommodityId, Material>();

        private static void EnsureAppearanceAssets()
        {
            if (s_rockMesh != null)
            {
                return;
            }
            s_rockMesh = Resources.Load<Mesh>("Asteroids/Asteroid/Asteroid");
            s_voidMesh = Resources.Load<Mesh>("Asteroids/Asteroid/AsteroidVoid");
            s_magmaMesh = Resources.Load<Mesh>("Asteroids/Asteroid/AsteroidMagma");
            s_iceMesh = Resources.Load<Mesh>("Asteroids/Asteroid/AsteroidIce");
            s_junkMesh = Resources.Load<Mesh>("Asteroids/Asteroid/AsteroidJunk");
            s_voidJunkMesh = Resources.Load<Mesh>("Asteroids/Asteroid/AsteroidVoidJunk");
            s_magmaJunkMesh = Resources.Load<Mesh>("Asteroids/Asteroid/AsteroidMagmaJunk");
        }

        /// <summary>Build #479 (v471, Jesse: use ALL the GoF2
        /// asteroids, one unique ore per asteroid): every asteroid
        /// type in the GoF2 game data is in the belt, and each
        /// special type carries exactly one ore — asteroid_void =
        /// Void Crystals, sn_asteroid_magma (Supernova) = Novanium,
        /// v_asteroid_ice (Valkyrie) = Hypanium. The standard
        /// asteroid_01 carries the other nine ores, each its own
        /// tint. One asteroid, one ore, readable by sight.</summary>
        public static Mesh MeshForOre(CommodityId ore)
        {
            EnsureAppearanceAssets();
            switch (ore)
            {
                case CommodityId.VoidCrystals:
                    return s_voidMesh != null ? s_voidMesh : s_rockMesh;
                case CommodityId.Novanium:
                    return s_magmaMesh != null ? s_magmaMesh : s_rockMesh;
                case CommodityId.Hypanium:
                    return s_iceMesh != null ? s_iceMesh : s_rockMesh;
                default:
                    return s_rockMesh;
            }
        }

        /// <summary>The GoF2 junk piece matching this rock's ore —
        /// what a collapse shatters into (build #478). The ice
        /// asteroid has no junk mesh in the game data, so its
        /// pieces are the standard junk under the ice material.</summary>
        public static Mesh JunkMeshFor(CommodityId ore)
        {
            EnsureAppearanceAssets();
            switch (ore)
            {
                case CommodityId.VoidCrystals:
                    return s_voidJunkMesh != null ? s_voidJunkMesh : s_junkMesh;
                case CommodityId.Novanium:
                    return s_magmaJunkMesh != null ? s_magmaJunkMesh : s_junkMesh;
                default:
                    return s_junkMesh;
            }
        }

        /// <summary>Build #479 (v471, Jesse: asteroid pieces
        /// small jagged random pieces, not small round copies):
        /// each fragment picks a junk-shard mesh at random — its
        /// own ore's junk half the time, another type's junk the
        /// rest, always under its ore material — and Spawn scales
        /// it unevenly per axis, so no two pieces match.</summary>
        public static Mesh FragmentMeshFor(CommodityId ore)
        {
            EnsureAppearanceAssets();
            Mesh own = JunkMeshFor(ore);
            if (own == null || Random.value < 0.5f)
            {
                return own;
            }
            Mesh[] shards = new Mesh[] { s_junkMesh, s_voidJunkMesh, s_magmaJunkMesh };
            Mesh pick = shards[Random.Range(0, shards.Length)];
            return pick != null ? pick : own;
        }

        /// <summary>Shared material for one ore: GoF2 diffuse
        /// (void diffuse for Void Crystals) under the ore tint.
        /// Cached — 12 materials total, however many belts.</summary>
        public static Material OreMaterial(CommodityId ore)
        {
            Material mat;
            if (s_oreMaterials.TryGetValue(ore, out mat) && mat != null)
            {
                return mat;
            }
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                return null;
            }
            mat = new Material(shader);
            // Magma/ice textures already carry their colour at full
            // strength — white base. The dark standard/void diffuse
            // gets the brightened ore tint.
            if (ore == CommodityId.Novanium || ore == CommodityId.Hypanium)
            {
                mat.SetColor("_BaseColor", Color.white);
            }
            else
            {
                Color tint = OreTint(ore);
                mat.SetColor("_BaseColor", new Color(
                    0.55f + 1.5f * tint.r, 0.55f + 1.5f * tint.g,
                    0.55f + 1.5f * tint.b, 1f));
            }
            Texture2D albedo = Resources.Load<Texture2D>(
                ore == CommodityId.VoidCrystals
                    ? "Asteroids/Asteroid/AsteroidVoid_tex0"
                    : ore == CommodityId.Novanium
                        ? "Asteroids/Asteroid/AsteroidMagma_tex0"
                        : ore == CommodityId.Hypanium
                            ? "Asteroids/Asteroid/AsteroidIce_tex0"
                            : "Asteroids/Asteroid/Asteroid_tex0");
            if (albedo != null)
            {
                mat.SetTexture("_BaseMap", albedo);
            }
            mat.SetFloat("_Metallic", 0.35f);
            mat.SetFloat("_Smoothness", 0.5f);
            s_oreMaterials[ore] = mat;
            return mat;
        }

        /// <summary>Build #478: put this rock's ore on it — void
        /// mesh for Void Crystals, asteroid_01 for everything else,
        /// ore-tinted material. Called at Init and on every respawn
        /// re-roll, so the colour always matches the ore inside.</summary>
        private void ApplyOreAppearance()
        {
            MeshFilter mf = GetComponent<MeshFilter>();
            Mesh wanted = MeshForOre(Ore);
            if (mf != null && wanted != null)
            {
                mf.sharedMesh = wanted;
            }
            if (meshRenderer != null)
            {
                Material mat = OreMaterial(Ore);
                if (mat != null)
                {
                    meshRenderer.sharedMaterial = mat;
                }
            }
        }

        private static readonly System.Random respawnRng = new System.Random(20261202);
        private static bool playerDestroyToastShown;

        public AsteroidClass Class { get; private set; }
        public CommodityId Ore { get; private set; }
        public float OreMax { get; private set; }
        public float OreRemaining { get; set; }

        /// <summary>Most ore this rock will ever give, set once at
        /// the first drilling start: OreMax x the drill's yield %.
        /// -1 until a drill has touched the rock.</summary>
        public float OreCap { get; set; }

        /// <summary>Ore mined from this rock across all sessions
        /// (the cap above is cumulative, so swapping drills cannot
        /// re-mine the same rock past the first drill's yield).</summary>
        public float OreMinedTotal { get; set; }

        public float MaxHp { get; private set; }
        public float Hp { get; private set; }

        /// <summary>Build #188: weapon hits landed on this rock
        /// since it spawned (or respawned). At HitsToShatter the
        /// rock shatters into 5-6 pieces.</summary>
        public int HitCount { get; private set; }
        public float Stability { get; set; }
        public bool IsIntact { get; private set; }
        public bool IsCollapsing { get; private set; }
        public bool DestroyedByDamage { get; private set; }

        private MeshRenderer meshRenderer;
        private SphereCollider sphereCollider;
        private Vector3 baseScale;
        private Vector3 collapseStartScale;
        private float lastShrink = -1f;
        private float collapseTimer;
        private float respawnTimer;

        /// <summary>Build #190: Time.time of the last bump that
        /// counted toward the shatter on this rock (-100 until
        /// the first one, so the first bump always counts).
        /// Reset on respawn with the hit count.</summary>
        private float lastBumpTime;

        /// <summary>Class ore maximum in tons. A = 62 is the wiki's
        /// number (Gunant's Drill, 100% yield); B/C/D are the
        /// Groundfire ladder — the wiki only says ore decreases
        /// from A to D.</summary>
        public static float OreMaxForClass(AsteroidClass c)
        {
            switch (c)
            {
                case AsteroidClass.A: return 62f;
                case AsteroidClass.B: return 40f;
                case AsteroidClass.C: return 25f;
                default: return 12f;
            }
        }

        private void Awake()
        {
            all.Add(this);
            meshRenderer = GetComponent<MeshRenderer>();
            sphereCollider = GetComponent<SphereCollider>();
        }

        private void OnDestroy()
        {
            all.Remove(this);
        }

        /// <summary>Rolls class + ore from the belt's seeded stream
        /// (the belt layout is unchanged) and arms the rock.</summary>
        public void Init(int index, float scale, System.Random rng)
        {
            baseScale = Vector3.one * scale;
            RollContents(rng);
            ApplyOreAppearance();
            ResetForSpawn();
        }

        /// <summary>Build #478 (v470, Jesse: a mixture of different
        /// ore asteroids in each space area): the belt deals ores
        /// from a shuffled deck — every one of the twelve ores
        /// twice in a 24-rock belt — instead of rolling each rock
        /// independently, so no area is missing a type or all one
        /// colour. Class still rolls per rock; respawns re-roll
        /// ore freely.</summary>
        public void Init(int index, float scale, System.Random rng,
            CommodityId dealtOre)
        {
            baseScale = Vector3.one * scale;
            RollContents(rng);
            Ore = dealtOre;
            ApplyOreAppearance();
            ResetForSpawn();
        }

        private void RollContents(System.Random rng)
        {
            double roll = rng.NextDouble();
            if (roll < 0.10)
            {
                Class = AsteroidClass.A;
            }
            else if (roll < 0.35)
            {
                Class = AsteroidClass.B;
            }
            else if (roll < 0.70)
            {
                Class = AsteroidClass.C;
            }
            else
            {
                Class = AsteroidClass.D;
            }
            Ore = OreTypes[rng.Next(OreTypes.Length)];
            OreMax = OreMaxForClass(Class);
        }

        private void ResetForSpawn()
        {
            OreRemaining = OreMax;
            OreCap = -1f;
            OreMinedTotal = 0f;
            // ~10 shots of the player's current primary, scaled by
            // rock size (GoF1: "a few shots with any weapon"). A
            // bigger fitted gun breaks it in fewer shots; NPC shots
            // use the same path, so NPCs break rocks too (GoF2).
            MaxHp = ShotsToBreak * PlayerGunDamage() * baseScale.x;
            Hp = MaxHp;
            HitCount = 0;
            lastBumpTime = -100f;
            Stability = 100f;
            IsIntact = true;
            IsCollapsing = false;
            DestroyedByDamage = false;
            respawnTimer = 0f;
            transform.localScale = baseScale;
            lastShrink = 1f;
            if (meshRenderer != null)
            {
                // Build #404 (Jesse v395 F'err: asteroids still in
                // the sky): a respawn must never re-show a rock
                // over land. Renderer on only in space; the
                // funnel/GroundVisibility restore it on entry.
                meshRenderer.enabled = JumpGateSystem.IsInSpace;
            }
            if (sphereCollider != null)
            {
                sphereCollider.enabled = true;
            }
        }

        private static float PlayerGunDamage()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.PlayerVehicle != null)
            {
                VehicleWeapon weapon = gm.PlayerVehicle.GetComponent<VehicleWeapon>();
                if (weapon != null)
                {
                    return Mathf.Max(1f, weapon.CurrentDamage);
                }
            }
            // Stock gun: Nirai Impulse EX 1, damage 3.
            return 3f;
        }

        /// <summary>Weapon hit (VehicleWeapon.Shoot — player and NPC
        /// shots share the path). One call is one hit: each shot
        /// that lands counts, twin guns per barrel. At 3 hits the
        /// rock shatters into 5-6 pieces (build #188, Jesse),
        /// whatever the HP says; emptying the HP first shatters it
        /// the same way. byPlayer gates the "no ore" toast: NPCs
        /// breaking a rock the player never saw say nothing.</summary>
        public void ApplyDamage(float amount, bool byPlayer)
        {
            if (!IsIntact || IsCollapsing || amount <= 0f)
            {
                return;
            }
            HitCount++;
            Hp -= amount;
            if (HitCount >= HitsToShatter || Hp <= 0f)
            {
                Collapse(true, byPlayer);
            }
        }

        /// <summary>Build #190 (Jesse: "I want it shatter when
        /// Bumped too"): register one bump — the player's ship
        /// touching this rock — as a hit toward the 3-hit
        /// shatter. Called from the player's VehicleController
        /// push-out, exactly when the push-out fires on this
        /// rock's collider; NPC controllers are disabled and
        /// never reach ResolveCollisions, so only the player's
        /// bumps count. One count per distinct bump: a bump only
        /// counts when BumpCooldown seconds have passed since the
        /// last counted bump on this rock, so a ship pressed
        /// against it (drilling, or just leaning on it) cannot
        /// rack up 3 hits in one second. Bumps never count while
        /// the rock is being drilled (AsteroidMining.IsDrilling),
        /// so the rock cannot shatter out from under the drill.
        /// A counted bump shatters the rock at 3 hits through
        /// the same Collapse path as a shot (byDamage = true, so
        /// a fitted tractor beam collects the ore from the
        /// pieces). Returns true when the bump counted.</summary>
        public bool RegisterBump(bool byPlayer)
        {
            if (!IsIntact || IsCollapsing)
            {
                return false;
            }
            if (AsteroidMining.IsDrilling(this))
            {
                return false;
            }
            if (Time.time - lastBumpTime < BumpCooldown)
            {
                return false;
            }
            lastBumpTime = Time.time;
            HitCount++;
            if (HitCount >= HitsToShatter)
            {
                Collapse(true, byPlayer);
            }
            return true;
        }

        /// <summary>Breaks the rock apart into 5-6 pieces (build
        /// #188, Jesse): the collider goes off at once (no more
        /// push-out, no more raycast hits), the mesh shrinks away
        /// over half a second, then the rock is gone until its
        /// respawn timer fires. The pieces fly out of the collapse
        /// on every path — shot apart, mined out, or stability
        /// collapsed — so a mined asteroid explodes into pieces
        /// just like a shot one. Only a damage-shatter with a
        /// tractor beam fitted puts ore in the pieces (see
        /// SpawnFragments): mining-finish pieces carry nothing
        /// (the ore is already in cargo) and stability-collapse
        /// pieces carry nothing (the banked ore is lost). byDamage
        /// + byPlayer shows the "no ore" lesson once, and only
        /// when no tractor beam is fitted — with a beam the ore
        /// IS recovered, so the lesson would be wrong.</summary>
        public void Collapse(bool byDamage, bool byPlayer)
        {
            Collapse(byDamage, byPlayer, false);
        }

        // Build #417 (Jesse): asteroids are not tractor
        // pulled unless destroyed or mined. minedOut is true
        // only from FinishDepleted (drilled to depletion);
        // a stability collapse is neither destroyed-by-damage
        // nor mined, so its pieces are never pulled.
        public void Collapse(bool byDamage, bool byPlayer,
            bool minedOut)
        {
            if (!IsIntact || IsCollapsing)
            {
                return;
            }
            IsIntact = false;
            IsCollapsing = true;
            DestroyedByDamage = byDamage;
            collapseTimer = CollapseDuration;
            collapseStartScale = transform.localScale;
            SpawnFragments(byDamage, minedOut);
            if (sphereCollider != null)
            {
                sphereCollider.enabled = false;
            }
            AudioManager.PlayExplosion();
            if (byDamage && byPlayer && !playerDestroyToastShown
                && !AsteroidMining.TractorBeamFitted())
            {
                playerDestroyToastShown = true;
                AsteroidMining.ShowToast(
                    "Asteroid destroyed — no ore recovered. Fit a mining drill to extract ore, or a tractor beam to collect the pieces.", 4f);
            }
        }

        /// <summary>Spawns the 5-6 fragments of a collapse (build
        /// #188). The count is rolled per collapse (5 or 6). A
        /// damage-shatter with a tractor beam fitted puts the
        /// rock's remaining ore in the pieces, split as evenly as
        /// possible (whole tons; the remainder goes one ton each
        /// to the first pieces), but only when the player's ship
        /// is close enough for the beam to reach (1500 m) — an NPC
        /// breaking a rock the player never saw leaves visual-only
        /// pieces, no cross-map collection. The drill's yield cap
        /// does NOT apply here: the pieces hold whatever ore is
        /// still in the rock, drilled or not. The class-A core is
        /// never in the pieces (drill-only).</summary>
        private void SpawnFragments(bool byDamage, bool minedOut)
        {
            // Build #478/#479: pieces are GoF2 junk shards (see
            // FragmentMeshFor), falling back to the whole-rock
            // mesh only if no junk mesh loaded.
            Mesh mesh = JunkMeshFor(Ore);
            if (mesh == null)
            {
                MeshFilter mf = GetComponent<MeshFilter>();
                mesh = mf != null ? mf.sharedMesh : null;
            }
            Material mat = meshRenderer != null
                ? meshRenderer.sharedMaterial : null;
            if (mesh == null || mat == null)
            {
                return;
            }
            int pieceCount = Random.Range(5, 7);
            // Build #417 (Jesse): tractor pull only when the
            // asteroid was destroyed (by damage) or mined out.
            // An intact rock is never pulled; stability-
            // collapse pieces drift with their ore lost.
            bool pullAllowed = byDamage || minedOut;
            bool beam = pullAllowed
                && AsteroidMining.TractorBeamFitted();
            EquipmentDef beamDef = beam
                ? AsteroidMining.FittedTractorBeam() : null;
            string beamId = beamDef != null ? beamDef.Id : null;
            // Mined-out ore already entered cargo at depletion,
            // so its pieces are pulled empty (no double count);
            // only a damage-shatter puts remaining ore in them.
            int collectable = byDamage && beam
                ? Mathf.FloorToInt(OreRemaining) : 0;
            GameManager gm = GameManager.Instance;
            bool playerNear = gm != null && gm.PlayerVehicle != null
                && Vector3.Distance(transform.position,
                    gm.PlayerVehicle.transform.position)
                    <= AsteroidFragment.CollectRange;
            ShatterBatch batch = (beam && playerNear
                    && (collectable > 0 || minedOut))
                ? new ShatterBatch(Ore, pieceCount) : null;
            int baseShare = batch != null ? collectable / pieceCount : 0;
            int remainder = batch != null ? collectable % pieceCount : 0;
            for (int i = 0; i < pieceCount; i++)
            {
                int share = batch != null
                    ? baseShare + (i < remainder ? 1 : 0) : 0;
                Mesh pieceMesh = FragmentMeshFor(Ore);
                AsteroidFragment.Spawn(pieceMesh != null ? pieceMesh : mesh, mat,
                    transform.position, baseScale, share, Ore, batch,
                    beamId, pullAllowed && batch != null);
            }
        }

        private void Update()
        {
            // Build #404: direct enforcement, every planet —
            // while the player is not in space this rock draws
            // nothing, whatever re-activated it (respawn, late
            // world build, missed collection, stale funnel).
            if (!JumpGateSystem.IsInSpace && meshRenderer != null
                && meshRenderer.enabled)
            {
                meshRenderer.enabled = false;
            }
            if (IsCollapsing)
            {
                collapseTimer -= Time.deltaTime;
                float f = Mathf.Clamp01(collapseTimer / CollapseDuration);
                transform.localScale = collapseStartScale * f;
                if (collapseTimer <= 0f)
                {
                    IsCollapsing = false;
                    transform.localScale = Vector3.zero;
                    if (meshRenderer != null)
                    {
                        meshRenderer.enabled = false;
                    }
                    respawnTimer = RespawnDelay;
                }
                return;
            }
            if (!IsIntact)
            {
                respawnTimer -= Time.deltaTime;
                if (respawnTimer <= 0f)
                {
                    RollContents(respawnRng);
                    ApplyOreAppearance();
                    ResetForSpawn();
                }
                return;
            }
            // Intact: the rock visibly shrinks as its ore is mined
            // out (GoF2's layers disappearing), down to 55%.
            // Build #482: only touch the transform when the
            // shrink actually moved (24 rocks/frame before).
            float shrink = MinShrinkScale + (1f - MinShrinkScale)
                * Mathf.Clamp01(OreRemaining / OreMax);
            if (Mathf.Abs(shrink - lastShrink) > 0.001f)
            {
                lastShrink = shrink;
                transform.localScale = baseScale * shrink;
            }
        }
    }

    /// <summary>
    /// One shattered-rock fragment (build #188, Jesse): 5-6 of
    /// these fly out whenever a rock collapses — shot apart (3
    /// hits), mined out, or stability-collapsed. Visual only: no
    /// collider, so the gun raycast and the ship push-out both pass
    /// straight through them, and flying into one collects
    /// nothing. A fragment carries a share of the rock's remaining
    /// ore, but only a damage-shatter with a tractor beam fitted
    /// collects it: the pieces home to the player's ship (the beam
    /// pulls them in) and each one banks its share into cargo on
    /// arrival, under the usual capacity rule (what fits goes in,
    /// the rest is left behind). Without a beam the pieces drift
    /// and fade with the ore still in them (GoF2: the piece is
    /// "for the tractor beam" — no beam, no pickup). Mining-finish
    /// and stability-collapse pieces carry no ore: the ore is
    /// already in cargo, or lost with the collapse (GoF2).
    /// </summary>
    public class AsteroidFragment : MonoBehaviour
    {
        /// <summary>Beam reach for collection: beyond this the
        /// pieces never home (an NPC breaking a rock far from the
        /// player leaves visual-only pieces).</summary>
        public const float CollectRange = 1500f;

        private const float LifeSeconds = 10f;
        private const float CollectRadius = 6f;
        private const float FadeSeconds = 1.5f;

        private Vector3 velocity;
        private Vector3 spinAxis;
        private float spinSpeed;
        private float life;
        private Vector3 startScale;
        private bool resolved;

        /// <summary>Build #194: this fragment's beam profile,
        /// snapshotted from the beam fitted when the rock
        /// shattered — changing the fitted beam mid-flight does
        /// not re-time pieces already in the air. lockTimer
        /// counts the beam's GoF2 lock time down (manual beams
        /// only; automatic beams start at 0); homingSpeedFactor
        /// scales the homing speed + acceleration; arcHalfAngleDeg
        /// is the collection cone around the ship's nose.</summary>
        private float lockTimer;
        private float homingSpeedFactor = 1f;
        private float arcHalfAngleDeg = 180f;

        /// <summary>Build #193: this fragment's tractor beam ray
        /// (created lazily on the first homing frame, destroyed
        /// with the fragment). Null until the fragment first
        /// homes — a fragment that never homes never gets one.</summary>
        private LineRenderer ray;

        public CommodityId Ore { get; private set; }
        public int OreTons { get; private set; }
        public ShatterBatch Batch { get; private set; }

        /// <summary>Build #417 (Jesse): true only for pieces
        /// of an asteroid that was destroyed or mined out.
        /// Homing, beam lock and the tractor ray all require
        /// it — nothing else is ever tractor pulled.</summary>
        public bool TractorPullAllowed { get; private set; }

        public static AsteroidFragment Spawn(Mesh mesh, Material material,
            Vector3 centre, Vector3 parentScale, int oreTons,
            CommodityId ore, ShatterBatch batch, string beamId,
            bool tractorPullAllowed)
        {
            GameObject go = new GameObject("AsteroidFragment");
            go.transform.position = centre
                + Random.insideUnitSphere * parentScale.x * 9f;
            go.transform.rotation = Random.rotation;
            // Build #479 (Jesse): small jagged random pieces, not
            // small round copies — smaller than before and scaled
            // unevenly on every axis (one axis often stretched
            // into a shard), so each piece is a different shape.
            float s = parentScale.x * Random.Range(0.10f, 0.28f);
            go.transform.localScale = new Vector3(
                s * Random.Range(0.45f, 1.6f),
                s * Random.Range(0.45f, 1.6f),
                s * Random.Range(0.45f, 1.6f));
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            AsteroidFragment frag = go.AddComponent<AsteroidFragment>();
            frag.startScale = go.transform.localScale;
            frag.velocity = Random.onUnitSphere * Random.Range(4f, 10f);
            frag.spinAxis = Random.onUnitSphere;
            frag.spinSpeed = Random.Range(20f, 90f);
            frag.life = LifeSeconds;
            frag.Ore = ore;
            frag.OreTons = oreTons;
            frag.Batch = batch;
            frag.TractorPullAllowed = tractorPullAllowed;
            // Build #194: the beam profile is snapshotted here,
            // from the beam fitted when the rock shattered.
            frag.lockTimer =
                AsteroidMining.TractorBeamLockSeconds(beamId);
            frag.homingSpeedFactor =
                AsteroidMining.TractorBeamHomingSpeedFactor(beamId);
            frag.arcHalfAngleDeg =
                AsteroidMining.TractorBeamArcHalfAngleDeg(beamId);
            return frag;
        }

        private void Update()
        {
            if (resolved)
            {
                return;
            }
            // Build #417 (Jesse): no tractor beam functional
            // inside the hangar (TractorBeamHangarGate) — while docked there is no
            // lock, no homing and no ray, the pull slot is
            // released, and the piece's life pauses so it
            // neither collects nor expires in the hangar.
            // It resumes when the player leaves.
            if (GarageUI.GarageOpen)
            {
                AsteroidMining.ReleaseTractorPull(this);
                UpdateRay(false);
                return;
            }
            life -= Time.deltaTime;
            GameManager gm = GameManager.Instance;
            Transform ship = gm != null && gm.PlayerVehicle != null
                ? gm.PlayerVehicle.transform : null;
            // Build #194: the beam locks first, then the fragment
            // homes — manual beams (Retractor 4.0 s, Glue Gun
            // 1.8 s) sit out their GoF2 lock time drifting before
            // they start homing; automatic beams start at once.
            // The lock ticks whenever a batch exists (a beam is
            // fitted and the player was in reach at the shatter),
            // even while the fragment is out of the beam's arc.
            // Build #465 (Jesse): AB-1 manual lock never
            // completed into a collection — the 4.0 s lock
            // plus half-speed homing (one item at a time)
            // outran the fragment's 10 s life, so pieces
            // expired mid-lock/mid-home and the ray just
            // died. The lock stays per-shatter (all pieces
            // lock together, GoF2 timing kept), but life
            // now pauses while a piece is in reach —
            // locking, queued for a pull slot, or homing —
            // so an engaged beam always finishes.
            bool inReach = TractorPullAllowed && Batch != null
                && ship != null
                && InBeamArc(ship)
                && Vector3.Distance(transform.position, ship.position)
                    <= CollectRange;
            // v637: claim a beam slot BEFORE locking, so the
            // locking ray counts against the max-3 budget —
            // uncapped lock rays filled the screen in Jesse's
            // crash video. Queued fragments wait dark.
            EquipmentDef beamDef = inReach
                ? AsteroidMining.FittedTractorBeam() : null;
            bool claimed = inReach
                && AsteroidMining.TryClaimTractorPull(this,
                    beamDef != null ? beamDef.Id : null);
            if (!claimed)
            {
                AsteroidMining.ReleaseTractorPull(this);
            }
            bool locking = claimed && lockTimer > 0f;
            if (locking)
            {
                lockTimer -= Time.deltaTime;
            }
            bool homing = claimed && lockTimer <= 0f;
            if (inReach)
            {
                life += Time.deltaTime;
            }
            if (homing)
            {
                Vector3 toShip = ship.position - transform.position;
                float dist = toShip.magnitude;
                if (dist <= CollectRadius)
                {
                    Collect();
                    return;
                }
                // Build #194: homing speed + acceleration scale
                // with the fitted beam (Retractor 0.5x, Glue Gun
                // 0.75x, Kingfisher 1.0x — the #188 speed —,
                // Octopus 1.5x), so the four beams collect at
                // visibly different speeds.
                Vector3 desired = toShip.normalized
                    * Mathf.Min(120f, 25f + dist * 0.6f)
                    * homingSpeedFactor;
                velocity = Vector3.MoveTowards(velocity, desired,
                    60f * homingSpeedFactor * Time.deltaTime);
            }
            transform.position += velocity * Time.deltaTime;
            transform.Rotate(spinAxis, spinSpeed * Time.deltaTime,
                Space.Self);
            if (life <= 0f)
            {
                Expire();
                return;
            }
            // Shrink away in the last stretch of life (drifters
            // fade; homing pieces are collected long before this).
            if (life < FadeSeconds)
            {
                float f = Mathf.Clamp01(life / FadeSeconds);
                transform.localScale = startScale * f;
            }
            // Build #193 + #194: the ray follows the fragment's
            // beam — up while the beam is locking onto it (manual
            // beams) and while it homes, dark the moment it
            // stops. Collect()/Expire() destroy the whole
            // GameObject, ray included, so there is nothing to
            // clean up here.
            UpdateRay(locking || homing);
        }

        /// <summary>Build #194: is this fragment inside the fitted
        /// beam's collection arc? The angle is measured from the
        /// ship's nose to the fragment; 180° (manual beams,
        /// Octopus) is every direction, so only Kingfisher's 60°
        /// front cone ever answers false. A fragment at the ship
        /// itself counts as in arc.</summary>
        private bool InBeamArc(Transform ship)
        {
            if (arcHalfAngleDeg >= 180f || ship == null)
            {
                return true;
            }
            Vector3 toFrag = transform.position - ship.position;
            if (toFrag.sqrMagnitude < 0.01f)
            {
                return true;
            }
            return Vector3.Angle(ship.forward, toFrag)
                <= arcHalfAngleDeg;
        }

        /// <summary>Build #193 + #194: keep this fragment's
        /// tractor beam ray on the ship-to-fragment line while
        /// the beam is locking onto it (manual beams) or homing
        /// it in, off otherwise. The ray is created lazily on
        /// the first frame it is needed, so a fragment that
        /// never locks or homes (no beam, out of reach, mining-
        /// finish / stability pieces, or out of Kingfisher's
        /// front arc) never builds one.</summary>
        private void UpdateRay(bool rayOn)
        {
            if (!rayOn)
            {
                if (ray != null)
                {
                    ray.enabled = false;
                }
                return;
            }
            if (ray == null)
            {
                BuildRay();
            }
            if (ray == null)
            {
                return;
            }
            ray.enabled = true;
            ray.SetPosition(0, AsteroidMining.BeamOrigin());
            ray.SetPosition(1, transform.position);
        }

        /// <summary>Build #193: build this fragment's ray — a
        /// 2-point additive LineRenderer in the fitted beam's
        /// colour and width (see AsteroidMining
        /// .TractorBeamRayColor / .TractorBeamRayWidth), same
        /// recipe as the drill beam. The ray is a child of the
        /// fragment with world-space positions, so the
        /// fragment's tumble never bends it.</summary>
        private void BuildRay()
        {
            EquipmentDef beam = AsteroidMining.FittedTractorBeam();
            string beamId = beam != null ? beam.Id : null;
            GameObject rayObj = new GameObject("TractorBeamRay");
            rayObj.transform.SetParent(transform, false);
            ray = rayObj.AddComponent<LineRenderer>();
            ray.positionCount = 2;
            float width = AsteroidMining.TractorBeamRayWidth(beamId);
            ray.startWidth = width;
            ray.endWidth = width;
            ray.useWorldSpace = true;
            ray.enabled = false;
            ray.material =
                AsteroidMining.CreateBeamMaterial(
                    AsteroidMining.TractorBeamRayColor(beamId));
        }

        // Build #466: never leak a pull slot — teardown can
        // destroy a homing fragment without Collect/Expire.
        private void OnDestroy()
        {
            AsteroidMining.ReleaseTractorPull(this);
        }

        private void Collect()
        {
            resolved = true;
            AsteroidMining.ReleaseTractorPull(this);
            int added = 0;
            int lost = 0;
            EconomyManager economy = EconomyManager.Instance;
            if (economy != null && OreTons > 0)
            {
                int free = economy.CargoCapacity - economy.CargoUsed;
                if (free < 0)
                {
                    free = 0;
                }
                // Build #470: trust AddCargo's actual-added
                // return, not the pre-check (capacity can
                // shrink between check and add).
                added = economy.AddCargo(Ore,
                    Mathf.Min(OreTons, free));
                lost = OreTons - added;
            }
            else
            {
                lost = OreTons;
            }
            if (Batch != null)
            {
                Batch.Resolve(added, lost, 0);
            }
            Destroy(gameObject);
        }

        private void Expire()
        {
            resolved = true;
            AsteroidMining.ReleaseTractorPull(this);
            if (Batch != null)
            {
                Batch.Resolve(0, 0, OreTons);
            }
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// One shatter's collection tally (build #188): the fragments
    /// of a single damage-shattered rock report back here, and the
    /// batch toasts once when the last fragment resolves — ore
    /// recovered, cargo-full leftovers, and pieces that drifted
    /// away. One batch per shatter; a rock shattered far from the
    /// player gets no batch at all (visual-only pieces).
    /// </summary>
    public class ShatterBatch
    {
        public CommodityId Ore { get; private set; }
        private int remaining;
        private int collected;
        private int lostFull;
        private int lostDrifted;
        private bool toasted;

        public ShatterBatch(CommodityId ore, int pieceCount)
        {
            Ore = ore;
            remaining = pieceCount;
        }

        public void Resolve(int added, int lostCapacity, int lostDrift)
        {
            if (toasted)
            {
                return;
            }
            collected += added;
            lostFull += lostCapacity;
            lostDrifted += lostDrift;
            remaining--;
            if (remaining > 0)
            {
                return;
            }
            toasted = true;
            if (collected <= 0 && lostFull <= 0 && lostDrifted <= 0)
            {
                return;
            }
            EconomyManager eco = EconomyManager.Instance;
            string msg = "Tractor beam recovered +" + collected + " t "
                + CommodityData.DisplayName(Ore) + " in cargo (cargo "
                + (eco != null ? eco.CargoUsed : 0) + "/"
                + (eco != null ? eco.CargoCapacity : 0) + " t).";
            if (lostFull > 0)
            {
                msg += AsteroidMining.CargoLeftBehindNote(
                    lostFull, CommodityData.DisplayName(Ore));
            }
            if (lostDrifted > 0)
            {
                msg += " " + lostDrifted + " t drifted away.";
            }
            AsteroidMining.ShowToast(msg, 5f);
        }
    }

    /// <summary>
    /// GoF2-style drilling, driven from the ship (no new HUD, no new
    /// buttons — this change may not touch MobileControls/HUD/
    /// GarageUI/TargetLockSystem, which other build #12 work owns).
    ///
    /// FLOW (GoF2: hold the asteroid in the crosshairs until the
    /// dock button appears, then drill):
    ///   - Fly within DrillRange of a rock and aim at it. With a
    ///     drill fitted the prompt says "Press USE to drill";
    ///     without one it says GoF2's own "No drill installed".
    ///   - USE engages the drill. Ore banks over time (the rate
    ///     rises as the drill digs toward the centre, GoF2) and
    ///     only enters cargo when the operation ends — aborting
    ///     (USE again, or flying out of range) keeps what was
    ///     banked; a stability collapse loses it all.
    ///   - Stability is the yellow bar: it holds while the crosshair
    ///     stays on the rock and drains while it wanders off; low
    ///     handling drills also "slip" at random, costing stability
    ///     and pausing extraction. At zero the rock collapses with
    ///     no ore. A class-A rock mined to depletion also yields
    ///     its 1 t core; if the hold is full the core takes
    ///     precedence and replaces 1 t of the mined ore (GoF2).
    ///   - Shooting the rock you are drilling damages it like any
    ///     other hit — collapse it and the banked ore is lost, the
    ///     same as a stability collapse.
    /// </summary>
    public class AsteroidMining : MonoBehaviour
    {
        /// <summary>Drilling distance from the rock's centre. The
        /// belt rocks are 0.6-1.4x scale on an 18 m collider, so
        /// this puts the ship roughly 20-35 m off the rock face.</summary>
        public const float DrillRange = 45f;
        // Build #484 (v476, Jesse): lock-on mining. Aim at a rock
        // within LockRange and press USE to lock it; fly within
        // DrillRange and press USE again to drill the locked rock.
        // Labels show class A-D, ore/core and tons remaining.
        public const float LockRange = 400f;
        public const float LockBreakRange = 1500f;
        public const float LabelRange = 1200f;

        private const float BaseExtractRate = 1.5f;
        private const float StabilityRegenPerSec = 1.5f;
        private const float StabilityDecayPerSec = 6f;
        private const float SlipStabilityDamage = 10f;
        private const float PromptRepeatSeconds = 5f;

        private Asteroid drillingTarget;
        private Asteroid lockedTarget;
        public Asteroid LockedAsteroid { get { return lockedTarget; } }
        private readonly System.Collections.Generic.Dictionary<Asteroid, TextMesh> labels =
            new System.Collections.Generic.Dictionary<Asteroid, TextMesh>();
        private float labelScanTimer;
        private EquipmentDef drillingDrill;
        private CommodityId drillingOre;
        private float bankedOre;
        // Build #488 (Jesse): whole tons already moved into
        // cargo during this drilling session — collected ore
        // counts toward cargo the moment it is mined, not
        // only when drilling ends.
        private int sessionOreInCargo;
        private float cargoFullToastTimer;
        private float slipTimer;
        private float slipPauseTimer;
        private float nextProgressMark = 25f;
        private string lastPrompt;
        private float lastPromptTime;
        private LineRenderer beam;

        private void Awake()
        {
            Instance = this;
            BuildBeam();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>Build #190: the single manager instance —
        /// SpaceEnvironment builds exactly one ("no AsteroidMining
        /// second instance"). The bump path asks it whether a rock
        /// is mid-drill.</summary>
        public static AsteroidMining Instance { get; private set; }

        /// <summary>Build #190: is a drill operation in progress
        /// on this rock right now? Bumps never count while
        /// drilling it, so the rock cannot shatter out from
        /// under the drill. Null-safe: with no manager instance
        /// (or no target) this is false and bumps count
        /// normally.</summary>
        public static bool IsDrilling(Asteroid rock)
        {
            return rock != null && Instance != null
                && Instance.drillingTarget == rock;
        }

        /// <summary>Toast helper (HUD.ShowMessage) for this system
        /// and for Asteroid's one-time "no ore" lesson.</summary>
        public static void ShowToast(string message, float seconds)
        {
            HUD hud = HUD.Instance;
            if (hud != null)
            {
                hud.ShowMessage(message, seconds);
            }
        }

        /// <summary>Build #469 (Jesse): ore left behind for
        /// lack of room, in numbers — tonnage + name, free
        /// space, cargo used / capacity. "Full" is only said
        /// when there is truly no free ton.</summary>
        public static string CargoLeftBehindNote(int tons,
            string name)
        {
            EconomyManager economy = EconomyManager.Instance;
            int used = economy != null ? economy.CargoUsed : 0;
            int capacity = economy != null
                ? economy.CargoCapacity : 0;
            int free = Mathf.Max(0, capacity - used);
            if (free <= 0)
            {
                return " Cargo full (" + used + "/" + capacity
                    + " t, 0 t free) — " + tons + " t " + name
                    + " left behind.";
            }
            return " Only " + free + " t free (cargo " + used
                + "/" + capacity + " t) — " + tons + " t "
                + name + " left behind.";
        }

        private void BuildBeam()
        {
            GameObject beamObj = new GameObject("DrillBeam");
            beamObj.transform.SetParent(transform, false);
            beam = beamObj.AddComponent<LineRenderer>();
            beam.positionCount = 2;
            beam.startWidth = 0.15f;
            beam.endWidth = 0.15f;
            beam.useWorldSpace = true;
            beam.enabled = false;
            beam.material =
                CreateBeamMaterial(new Color(1f, 0.85f, 0.3f, 1f));
        }

        private void Update()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null)
            {
                SetBeam(false);
                return;
            }
            // Rocks only exist in space; leaving space or docking
            // ends any operation with the banked ore kept.
            if (!JumpGateSystem.IsInSpace)
            {
                if (drillingTarget != null)
                {
                    StopDrilling(true, "Left the asteroid field");
                }
                lockedTarget = null;
                UpdateLabels(playerPosUnused: true);
                SetBeam(false);
                return;
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                if (drillingTarget != null)
                {
                    StopDrilling(true, "Docked");
                }
                lockedTarget = null;
                UpdateLabels(playerPosUnused: true);
                SetBeam(false);
                return;
            }
            Vector3 playerPos = gm.PlayerVehicle.transform.position;
            UpdateLabels(playerPos);
            if (lockedTarget != null && (!lockedTarget.IsIntact
                || Vector3.Distance(playerPos, lockedTarget.transform.position) > LockBreakRange))
            {
                lockedTarget = null;
            }
            Asteroid aimed = NearestAimedRock(playerPos, LockRange);
            bool interact = false;
            if (drillingTarget != null || aimed != null)
            {
                interact = InputProvider.InteractPressed;
            }
            if (drillingTarget != null)
            {
                if (interact)
                {
                    StopDrilling(true, "Drilling stopped");
                    return;
                }
                if (Vector3.Distance(playerPos,
                    drillingTarget.transform.position) > DrillRange)
                {
                    StopDrilling(true, "Moved out of range — drilling stopped");
                    return;
                }
                TickDrilling(Time.deltaTime);
                return;
            }
            EquipmentDef drill = FittedDrill();
            if (aimed != null && aimed != lockedTarget)
            {
                ShowPrompt("Press USE to lock — " + Describe(aimed), aimed);
                if (interact && !DialogueUI.IsDialogueOpen)
                {
                    lockedTarget = aimed;
                    ShowToast("Locked — " + Describe(aimed)
                        + ". Fly within " + (int)DrillRange
                        + " m and press USE to drill.", 4f);
                    RefreshLabel(aimed, true);
                }
                return;
            }
            if (lockedTarget == null)
            {
                return;
            }
            float lockDist = Vector3.Distance(playerPos,
                lockedTarget.transform.position);
            if (drill == null)
            {
                ShowPrompt("Locked — " + Describe(lockedTarget)
                    + ". No drill installed", lockedTarget);
                return;
            }
            if (lockDist > DrillRange)
            {
                ShowPrompt("Locked — " + Describe(lockedTarget)
                    + ". Fly closer (" + Mathf.CeilToInt(lockDist)
                    + " m) to drill", lockedTarget);
                return;
            }
            if (aimed != lockedTarget)
            {
                ShowPrompt("Locked — " + Describe(lockedTarget)
                    + ". Aim at it and press USE to drill", lockedTarget);
                return;
            }
            ShowPrompt("Press USE to drill — " + Describe(lockedTarget), lockedTarget);
            if (interact && !DialogueUI.IsDialogueOpen)
            {
                StartDrilling(lockedTarget, drill);
            }
        }

        public static string Describe(Asteroid rock)
        {
            if (rock == null) return "";
            float tons = rock.OreCap >= 0f
                ? Mathf.Max(0f, rock.OreCap - rock.OreMinedTotal)
                : Mathf.Max(0f, rock.OreRemaining);
            string text = "Class " + rock.Class + " "
                + CommodityData.DisplayName(rock.Ore)
                + " asteroid, " + Mathf.CeilToInt(tons) + " t";
            if (rock.Class == AsteroidClass.A)
            {
                text += " + 1 t " + CommodityData.DisplayName(CoreForOre(rock.Ore)) + " core";
            }
            return text;
        }

        private Asteroid NearestAimedRock(Vector3 playerPos, float range)
        {
            Asteroid best = null;
            float bestDist = float.MaxValue;
            List<Asteroid> all = Asteroid.All;
            for (int i = 0; i < all.Count; i++)
            {
                Asteroid a = all[i];
                if (a == null || !a.IsIntact) continue;
                float d = Vector3.Distance(playerPos, a.transform.position);
                if (d <= range && d < bestDist && AimHitsTarget(a, range + 100f))
                {
                    best = a; bestDist = d;
                }
            }
            return best;
        }

        private void UpdateLabels(Vector3 playerPos)
        {
            labelScanTimer -= Time.deltaTime;
            bool scan = labelScanTimer <= 0f;
            if (scan) labelScanTimer = 0.15f;
            Camera cam = Camera.main;
            List<Asteroid> all = Asteroid.All;
            for (int i = 0; i < all.Count; i++)
            {
                Asteroid a = all[i];
                if (a == null) continue;
                TextMesh label;
                labels.TryGetValue(a, out label);
                bool visible = a.IsIntact && JumpGateSystem.IsInSpace
                    && Vector3.Distance(playerPos, a.transform.position) <= LabelRange;
                if (!visible)
                {
                    if (label != null && label.gameObject.activeSelf)
                        label.gameObject.SetActive(false);
                    continue;
                }
                if (label == null)
                {
                    GameObject obj = new GameObject("AsteroidLabel");
                    label = obj.AddComponent<TextMesh>();
                    label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                    label.fontSize = 48;
                    label.characterSize = 0.55f;
                    label.anchor = TextAnchor.MiddleCenter;
                    label.alignment = TextAlignment.Center;
                    labels[a] = label;
                }
                if (!label.gameObject.activeSelf) label.gameObject.SetActive(true);
                label.transform.position = a.transform.position + Vector3.up * 30f;
                if (cam != null)
                {
                    label.transform.rotation = Quaternion.LookRotation(
                        label.transform.position - cam.transform.position);
                }
                if (scan) RefreshLabel(a, a == lockedTarget || a == drillingTarget);
            }
        }

        private void UpdateLabels(bool playerPosUnused)
        {
            foreach (System.Collections.Generic.KeyValuePair<Asteroid, TextMesh> kv in labels)
            {
                if (kv.Value != null) kv.Value.gameObject.SetActive(false);
            }
        }

        private void RefreshLabel(Asteroid rock, bool locked)
        {
            TextMesh label;
            if (rock == null || !labels.TryGetValue(rock, out label) || label == null)
                return;
            float tons = rock.OreCap >= 0f
                ? Mathf.Max(0f, rock.OreCap - rock.OreMinedTotal)
                : Mathf.Max(0f, rock.OreRemaining);
            string text = (locked ? "[ LOCKED ]\n" : "")
                + "CLASS " + rock.Class + " · "
                + CommodityData.DisplayName(rock.Ore).ToUpperInvariant()
                + "\n" + Mathf.CeilToInt(tons) + " t";
            if (rock.Class == AsteroidClass.A)
            {
                text += " + " + CommodityData.DisplayName(CoreForOre(rock.Ore)) + " core 1 t";
            }
            if (label.text != text) label.text = text;
            label.color = locked ? new Color(1f, 0.85f, 0.3f)
                : Asteroid.OreTint(rock.Ore);
        }

        private EquipmentDef FittedDrill()
        {
            List<EquipmentDef> fitted = EquipmentLoadoutStore.FittedOfCategory(
                EquipmentLoadoutStore.KeyForCurrentVehicle(),
                EquipmentCategory.MiningLaser);
            if (fitted == null || fitted.Count == 0)
            {
                return null;
            }
            return fitted[0];
        }

        /// <summary>Build #188: the tractor beam fitted on the
        /// current vehicle, or null (AB-1 Retractor / AB-2 Glue
        /// Gun / AB-3 Kingfisher / AB-4 Octopus —
        /// EquipmentCategory.TractorBeam). One item per category
        /// can be fitted, so the first (only) entry is the beam.
        /// Used by the shatter path (ore collection from the
        /// pieces), the "no ore" lesson toast, and the #193 ray
        /// (colour / width follow the fitted beam). The
        /// lock-time / automatic differences between the four
        /// beams are GoF2 data (items_42 fid 23 automatic, fid
        /// 24 lock time) and ARE modelled since build #194: see
        /// TractorBeamLockSeconds / TractorBeamHomingSpeedFactor
        /// / TractorBeamArcHalfAngleDeg.</summary>
        // Build #482: cached fitted-beam lookup. The full
        // search allocates a list per category per slot set
        // and was called per fragment/drop per frame; the
        // fitted beam only changes in the garage, so a
        // 0.25 s cache is invisible.
        private static EquipmentDef cachedBeam;
        private static float cachedBeamUntil = -1f;

        public static EquipmentDef FittedTractorBeam()
        {
            if (Time.time < cachedBeamUntil)
            {
                return cachedBeam;
            }
            cachedBeamUntil = Time.time + 0.25f;
            cachedBeam = FittedTractorBeamUncached();
            return cachedBeam;
        }

        private static EquipmentDef FittedTractorBeamUncached()
        {
            // Build #466 (Jesse): "The auto tractor beams are
            // not working, they should be able to pull in any
            // item dropped by the npcs." Root cause: a tractor
            // beam category lives in only ONE slot set (build
            // #428 unique-category rule) — fitted in the Space
            // set, it was invisible while the active set was
            // Sky / Ground / Underwater, because the lookup
            // read only SlotEnvironments.Current. The beam is
            // on the vehicle, so search every set: the active
            // set first (its own gear still wins — e.g. the
            // ground Winch on the ground), then the other
            // sets. Category order inside a set is unchanged:
            // AB beam, then Winch & Tow Rig (build #451, the
            // ground tractor), then Magnetic Salvage Array /
            // Salvage Winch Array (build #451 follow-up).
            string key =
                EquipmentLoadoutStore.KeyForCurrentVehicle();
            EquipmentCategory[] categories =
            {
                EquipmentCategory.TractorBeam,
                EquipmentCategory.GroundWinch,
                EquipmentCategory.SpaceTractor,
                EquipmentCategory.UnderTractor
            };
            SlotEnvironment current = SlotEnvironments.Current;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int e = 0;
                    e < SlotEnvironments.All.Length; e++)
                {
                    SlotEnvironment env =
                        SlotEnvironments.All[e];
                    if ((pass == 0) != (env == current))
                    {
                        continue;
                    }
                    for (int c = 0; c < categories.Length; c++)
                    {
                        List<EquipmentDef> fitted =
                            EquipmentLoadoutStore
                                .FittedOfCategory(key,
                                    categories[c], env);
                        if (fitted != null && fitted.Count > 0)
                        {
                            return fitted[0];
                        }
                    }
                }
            }
            return null;
        }

        /// <summary>Build #188: any tractor beam fitted on the
        /// current vehicle? See FittedTractorBeam.</summary>
        public static bool TractorBeamFitted()
        {
            return FittedTractorBeam() != null;
        }

        /// <summary>Build #417 (Jesse): how many items the
        /// equipped tractor beam type pulls at a time —
        /// AB-1 Retractor 1, AB-2 Glue Gun 2, AB-3 Kingfisher
        /// 3, AB-4 Octopus 3 (Jesse: three beams at a time;
        /// Octopus was 5). Unknown / null id is 1.</summary>
        // v637 (Jesse crash video 2026-12-30): hard cap —
        // never more than three tractor beams at once,
        // locking rays included, whatever beam is fitted.
        public const int MaxTractorBeamsAtOnce = 3;

        public static int TractorBeamMaxItems(string beamId)
        {
            int items;
            switch (beamId)
            {
                case "gof2_068": items = 1; break; // AB-1 Retractor
                case "gof2_069": items = 2; break; // AB-2 Glue Gun
                case "gof2_070": items = 3; break; // AB-3 Kingfisher
                case "gof2_194": items = 3; break; // AB-4 Octopus (max 3 beams)
                case "gf_ground_011": items = 2; break; // Winch & Tow Rig
                case "gf_space_011": items = 3; break; // Magnetic Salvage
                case "gf_underwater_011": items = 2; break; // Salvage Winch
                default: items = 1; break;
            }
            return System.Math.Min(items, MaxTractorBeamsAtOnce);
        }

        // Build #417 (Jesse): one shared pull pool — asteroid
        // fragments and NPC cargo drops together never exceed
        // the equipped beam's items-at-a-time capacity. An
        // item claims a slot before homing and releases it on
        // collect / expire / leaving arc or range; the rest
        // queue and start as slots free.
        private static readonly System.Collections.Generic.HashSet<object>
            tractorPullsInFlight =
                new System.Collections.Generic.HashSet<object>();

        public static bool TryClaimTractorPull(object item,
            string beamId)
        {
            if (item == null)
            {
                return false;
            }
            // Build #466: prune pull slots held by destroyed
            // fragments / drops (scene or area teardown can
            // destroy a homing piece without Collect/Expire
            // releasing its slot) — a leaked slot would
            // silently shrink the beam's capacity, and three
            // leaks would stop an auto beam pulling at all.
            if (tractorPullsInFlight.Count > 0)
            {
                List<object> stale = null;
                foreach (object held in tractorPullsInFlight)
                {
                    UnityEngine.Object unityHeld =
                        held as UnityEngine.Object;
                    if (held == null
                        || ((object)unityHeld != null
                            && unityHeld == null))
                    {
                        if (stale == null)
                        {
                            stale = new List<object>();
                        }
                        stale.Add(held);
                    }
                }
                if (stale != null)
                {
                    for (int i = 0; i < stale.Count; i++)
                    {
                        tractorPullsInFlight.Remove(stale[i]);
                    }
                }
            }
            if (tractorPullsInFlight.Contains(item))
            {
                return true;
            }
            if (tractorPullsInFlight.Count
                >= TractorBeamMaxItems(beamId))
            {
                return false;
            }
            tractorPullsInFlight.Add(item);
            return true;
        }

        public static void ReleaseTractorPull(object item)
        {
            if (item != null)
            {
                tractorPullsInFlight.Remove(item);
            }
        }

        /// <summary>Build #470 (Jesse): tonnage already spoken
        /// for by OTHER homing tractor items (asteroid fragments
        /// + NPC drops sharing the pull pool). A cargo check
        /// that ignores these reads the same free space for
        /// every simultaneous drop, so three 20 t crates could
        /// all pass a 27 t-free check. Callers subtract this
        /// from free space; the item asking excludes itself.</summary>
        public static int TractorReservedTons(object exclude)
        {
            int reserved = 0;
            foreach (object held in tractorPullsInFlight)
            {
                if (held == null || held == exclude)
                {
                    continue;
                }
                AsteroidFragment frag = held as AsteroidFragment;
                if (frag != null)
                {
                    reserved += frag.OreTons;
                    continue;
                }
                NpcCargoDrop drop = held as NpcCargoDrop;
                if (drop != null)
                {
                    reserved += drop.Tons;
                }
            }
            return reserved;
        }

        /// <summary>Build #193: the tractor beam ray's colour
        /// for a fitted beam id. GoF2 publishes no beam colours,
        /// so these are Groundfire choices: four distinct hues,
        /// none of them the drill beam's gold (1, 0.85, 0.3), so
        /// a tractor ray never reads as a drill beam. Unknown /
        /// null id falls back to the Retractor cyan.</summary>
        public static Color TractorBeamRayColor(string beamId)
        {
            switch (beamId)
            {
                case "gof2_068": // AB-1 Retractor — classic cyan
                    return new Color(0.30f, 0.85f, 1.00f, 1f);
                case "gof2_069": // AB-2 Glue Gun — green
                    return new Color(0.40f, 1.00f, 0.50f, 1f);
                case "gof2_070": // AB-3 Kingfisher — orange
                    return new Color(1.00f, 0.55f, 0.15f, 1f);
                case "gof2_194": // AB-4 Octopus — violet
                    return new Color(0.75f, 0.40f, 1.00f, 1f);
                case "gf_ground_011": // Winch cable — amber
                    return new Color(1.00f, 0.72f, 0.25f, 1f);
                case "gf_space_011": // Salvage field — cyan
                    return new Color(0.35f, 0.90f, 1.00f, 1f);
                case "gf_underwater_011": // Winch cable — teal
                    return new Color(0.30f, 0.95f, 0.80f, 1f);
                default:
                    return new Color(0.30f, 0.85f, 1.00f, 1f);
            }
        }

        /// <summary>Build #194: the tractor beam ray's width for
        /// a fitted beam id — it rises with the beam's tier
        /// (Retractor thinnest, Octopus widest), so the ray reads
        /// as that beam even at a glance. Unknown / null id falls
        /// back to the middle width.</summary>
        public static float TractorBeamRayWidth(string beamId)
        {
            switch (beamId)
            {
                case "gof2_068": // AB-1 Retractor
                    return 0.12f;
                case "gof2_069": // AB-2 Glue Gun
                    return 0.15f;
                case "gof2_070": // AB-3 Kingfisher
                    return 0.18f;
                case "gof2_194": // AB-4 Octopus
                    return 0.22f;
                case "gf_ground_011": // Winch cable
                    return 0.16f;
                case "gf_space_011": // Salvage field
                    return 0.20f;
                case "gf_underwater_011": // Winch cable
                    return 0.16f;
                default:
                    return 0.15f;
            }
        }

        /// <summary>Build #194 (Jesse: "Ok have them differ in
        /// speed for collecting the ore"): the lock time a fitted
        /// tractor beam takes before shattered pieces start
        /// homing to the ship, in seconds. GoF2 data, items_42
        /// fid 24 (milliseconds): Retractor 4000, Glue Gun
        /// 1800, Kingfisher 0, Octopus 0 — the two automatic
        /// beams lock instantly. The lock is per shatter: every
        /// fragment of one shattered rock starts homing together
        /// once the lock completes. Unknown / null id locks
        /// instantly (a fragment never homes without a fitted
        /// beam anyway, so the value is unreachable then).</summary>
        public static float TractorBeamLockSeconds(string beamId)
        {
            switch (beamId)
            {
                case "gof2_068": // AB-1 Retractor — manual, 4.0 s
                    return 4.0f;
                case "gof2_069": // AB-2 Glue Gun — manual, 1.8 s
                    return 1.8f;
                case "gf_ground_011": // Winch — 1.0 s to hook on
                    return 1.0f;
                case "gf_space_011": // Salvage — 0.8 s lock
                    return 0.8f;
                case "gf_underwater_011": // Winch — 1.0 s
                    return 1.0f;
                case "gof2_070": // AB-3 Kingfisher — automatic
                case "gof2_194": // AB-4 Octopus — automatic
                default:
                    return 0f;
            }
        }

        /// <summary>Build #194: the homing-speed factor for a
        /// fitted tractor beam — it multiplies the fragment's
        /// homing speed and acceleration (base: 120 m/s max,
        /// 60 /s accel, the #188 values). Groundfire numbers:
        /// GoF2 publishes no homing speed, so the ladder follows
        /// the beams' tier / price order — Retractor slowest,
        /// Octopus fastest — with Kingfisher at today's speed so
        /// the #188 behaviour is the middle of the ladder, not
        /// the top. Retractor 150,000 cr → 0.5x; Glue Gun
        /// 450,000 cr → 0.75x; Kingfisher 1,125,000 cr → 1.0x;
        /// Octopus 3,093,750 cr → 1.5x. Unknown / null id is
        /// 1.0x (unreachable without a fitted beam).</summary>
        public static float TractorBeamHomingSpeedFactor(string beamId)
        {
            switch (beamId)
            {
                case "gof2_068": // AB-1 Retractor
                    return 0.5f;
                case "gof2_069": // AB-2 Glue Gun
                    return 0.75f;
                case "gof2_070": // AB-3 Kingfisher
                    return 1.0f;
                case "gf_ground_011": // Winch reel — 0.85x
                    return 0.85f;
                case "gf_space_011": // Salvage reel — 0.95x
                    return 0.95f;
                case "gf_underwater_011": // Winch reel — 0.85x
                    return 0.85f;
                case "gof2_194": // AB-4 Octopus
                    return 1.5f;
                default:
                    return 1.0f;
            }
        }

        /// <summary>Build #194: the collection arc half-angle in
        /// degrees for a fitted tractor beam — a fragment only
        /// homes when it sits within this angle of the ship's
        /// nose. GoF2 data, items_42 fid 23: Kingfisher = 1
        /// (automatic, front arc) → 60° half-angle, a 120°
        /// forward cone (the cone width is a Groundfire number —
        /// GoF2 names the arc but publishes no angle); Octopus
        /// = 2 (automatic, 360°) → 180°, every direction. The
        /// manual beams are 180° too: fid 23 = 0 is "manual",
        /// not an arc — the GoF2 data gives them no arc limit,
        /// so their only limit is the lock + speed. A fragment
        /// outside the arc keeps drifting (and its lock keeps
        /// ticking); it starts homing the moment it drifts into
        /// the arc. Unknown / null id is 180°.</summary>
        public static float TractorBeamArcHalfAngleDeg(string beamId)
        {
            switch (beamId)
            {
                case "gof2_070": // AB-3 Kingfisher — front arc
                    return 60f;
                case "gof2_068": // AB-1 Retractor — manual
                case "gof2_069": // AB-2 Glue Gun — manual
                case "gof2_194": // AB-4 Octopus — 360°
                default:
                    return 180f;
            }
        }

        /// <summary>Build #193: the additive URP/Unlit beam
        /// material, shared by the drill beam and the tractor
        /// rays (extracted from BuildBeam unchanged — the drill
        /// beam keeps its gold). Null when no URP shader is
        /// found; a ray with a null material simply does not
        /// draw, the same as the weapon tracer's fallback.</summary>
        public static Material CreateBeamMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }
            if (shader == null)
            {
                Debug.LogWarning("[AsteroidMining] No URP shader found; beam disabled.");
                return null;
            }
            Material mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return mat;
        }

        private Asteroid NearestRockInRange(Vector3 playerPos)
        {
            Asteroid best = null;
            float bestDist = float.MaxValue;
            List<Asteroid> all = Asteroid.All;
            for (int i = 0; i < all.Count; i++)
            {
                Asteroid a = all[i];
                if (a == null || !a.IsIntact)
                {
                    continue;
                }
                float d = Vector3.Distance(playerPos, a.transform.position);
                if (d <= DrillRange && d < bestDist)
                {
                    best = a;
                    bestDist = d;
                }
            }
            return best;
        }

        /// <summary>Is the crosshair on this rock? Same ray the gun
        /// uses (screen centre, or the dragged crosshair while
        /// manual aim is on) — and the same own-vehicle skip the gun
        /// uses, because the chase camera sits behind the ship and
        /// the centre ray crosses the player's own hull first.</summary>
        private readonly RaycastHit[] aimBuffer = new RaycastHit[8];

        private bool AimHitsTarget(Asteroid target)
        {
            return AimHitsTarget(target, DrillRange + 100f);
        }

        private bool AimHitsTarget(Asteroid target, float range)
        {
            Camera cam = Camera.main;
            if (cam == null || target == null)
            {
                return false;
            }
            Vector2 vp = MobileControls.ManualAimOn
                ? MobileControls.ManualAimViewport
                : new Vector2(0.5f, 0.5f);
            Ray ray = cam.ViewportPointToRay(new Vector3(vp.x, vp.y, 0f));
            int count = Physics.RaycastNonAlloc(ray, aimBuffer, range);
            GameManager gm = GameManager.Instance;
            Transform playerTransform = gm != null && gm.PlayerVehicle != null
                ? gm.PlayerVehicle.transform : null;
            float nearest = float.MaxValue;
            Asteroid nearestAsteroid = null;
            bool foundAny = false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = aimBuffer[i];
                if (hit.collider == null)
                {
                    continue;
                }
                if (playerTransform != null
                    && hit.collider.transform.IsChildOf(playerTransform))
                {
                    continue;
                }
                if (hit.distance < nearest)
                {
                    nearest = hit.distance;
                    nearestAsteroid =
                        hit.collider.GetComponentInParent<Asteroid>();
                    foundAny = true;
                }
            }
            return foundAny && nearestAsteroid == target;
        }

        private void ShowPrompt(string text, Asteroid rock)
        {
            if (text == lastPrompt
                && Time.time - lastPromptTime < PromptRepeatSeconds)
            {
                return;
            }
            lastPrompt = text;
            lastPromptTime = Time.time;
            ShowToast(text, 4f);
        }

        private void StartDrilling(Asteroid target, EquipmentDef drill)
        {
            drillingTarget = target;
            drillingDrill = drill;
            drillingOre = target.Ore;
            bankedOre = 0f;
            sessionOreInCargo = 0;
            cargoFullToastTimer = 0f;
            slipTimer = 3f;
            slipPauseTimer = 0f;
            nextProgressMark = 25f;
            if (target.OreCap < 0f)
            {
                // Yield % = how much of the rock can be mined
                // (GoF2): the cap is set once, by the first drill.
                target.OreCap = target.OreMax * (drill.EffectValue2 / 100f);
            }
            ShowToast("Mining drill engaged — "
                + CommodityData.DisplayName(target.Ore)
                + " asteroid, class " + target.Class
                + ". Keep the rock centred.", 4f);
        }

        private void TickDrilling(float dt)
        {
            Asteroid target = drillingTarget;
            if (target == null || !target.IsIntact)
            {
                // Collapsed under us (shot, or stability hit zero)
                // — the banked ore is lost with the rock (GoF2: a
                // collapse without finishing yields nothing).
                float lost = bankedOre;
                bankedOre = 0f;
                drillingTarget = null;
                SetBeam(false);
                if (lost >= 1f)
                {
                    ShowToast("The asteroid collapsed — "
                        + Mathf.FloorToInt(lost) + " t of "
                        + CommodityData.DisplayName(drillingOre)
                        + " was lost. Ore already collected stays in cargo.", 4f);
                }
                return;
            }
            bool aimed = AimHitsTarget(target);
            if (slipPauseTimer > 0f)
            {
                slipPauseTimer -= dt;
            }
            if (aimed)
            {
                target.Stability = Mathf.Min(100f,
                    target.Stability + StabilityRegenPerSec * dt);
            }
            else
            {
                target.Stability = Mathf.Max(0f,
                    target.Stability - StabilityDecayPerSec * dt);
                if (target.Stability <= 0f)
                {
                    CollapseLosingOre(target);
                    return;
                }
            }
            // Handling = how steadily the drill holds: low-handling
            // drills slip at random, costing stability and pausing
            // extraction for a second. Gunant's (100%) never slips.
            slipTimer -= dt;
            if (slipTimer <= 0f)
            {
                slipTimer = 2.5f + Random.value * 2.5f;
                float handling = drillingDrill != null
                    ? drillingDrill.EffectValue : 0f;
                if (handling < 100f
                    && Random.value < (100f - handling) / 100f * 0.6f)
                {
                    target.Stability = Mathf.Max(0f,
                        target.Stability - SlipStabilityDamage);
                    slipPauseTimer = 1f;
                    ShowToast("Drill slipped — hold the rock centred!", 2.5f);
                    if (target.Stability <= 0f)
                    {
                        CollapseLosingOre(target);
                        return;
                    }
                }
            }
            // Build #488: move every whole mined ton into
            // cargo immediately. If the hold is full and a
            // whole ton is waiting, extraction pauses instead
            // of mining ore that would be lost at transfer.
            TransferBankedWholeTons(target);
            if (cargoFullToastTimer > 0f)
            {
                cargoFullToastTimer -= dt;
            }
            bool cargoBlocked = bankedOre >= 1f;
            if (cargoBlocked && cargoFullToastTimer <= 0f)
            {
                cargoFullToastTimer = 5f;
                EconomyManager eco = EconomyManager.Instance;
                ShowToast("Cargo full ("
                    + (eco != null ? eco.CargoUsed : 0) + "/"
                    + (eco != null ? eco.CargoCapacity : 0)
                    + " t) — drilling paused, mined ore is in cargo. Free up space or press USE to stop.", 4f);
            }
            if (aimed && slipPauseTimer <= 0f && !cargoBlocked)
            {
                float handling = drillingDrill != null
                    ? drillingDrill.EffectValue : 0f;
                float rateFactor = 0.4f + 0.6f * (handling / 100f);
                float minedFraction = target.OreCap > 0f
                    ? target.OreMinedTotal / target.OreCap : 0f;
                // GoF2: the rate rises as the drill digs toward the
                // centre of the asteroid.
                float depthFactor = 1f + minedFraction;
                float rate = BaseExtractRate * rateFactor * depthFactor;
                float remaining = target.OreCap - target.OreMinedTotal;
                float take = Mathf.Min(rate * dt, remaining);
                if (take > 0f)
                {
                    target.OreRemaining -= take;
                    target.OreMinedTotal += take;
                    bankedOre += take;
                    TransferBankedWholeTons(target);
                    float pct = target.OreCap > 0f
                        ? target.OreMinedTotal / target.OreCap * 100f : 0f;
                    if (pct >= nextProgressMark && nextProgressMark <= 75f)
                    {
                        EconomyManager eco2 = EconomyManager.Instance;
                        ShowToast("Drilling… +" + sessionOreInCargo
                            + " t of "
                            + CommodityData.DisplayName(target.Ore)
                            + " in cargo (" + (int)nextProgressMark
                            + "%, cargo "
                            + (eco2 != null ? eco2.CargoUsed : 0)
                            + "/" + (eco2 != null
                                ? eco2.CargoCapacity : 0) + " t)", 3f);
                        nextProgressMark += 25f;
                    }
                }
                if (target.OreMinedTotal >= target.OreCap - 0.001f)
                {
                    FinishDepleted(target);
                    return;
                }
            }
            UpdateBeam(target);
        }

        /// <summary>Build #488 (Jesse): collected ore counts
        /// toward cargo once collected — every whole ton the
        /// drill extracts is added to the hold immediately
        /// (HUD cargo, capacity gates and the Cargo tab all
        /// read EconomyManager.CargoUsed, so it shows at
        /// once). Only the fractional remainder stays banked;
        /// a full hold leaves whole tons banked and pauses
        /// extraction (see TickDrilling).</summary>
        private void TransferBankedWholeTons(Asteroid target)
        {
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null || target == null)
            {
                return;
            }
            while (bankedOre >= 1f)
            {
                int added = economy.AddCargo(target.Ore, 1);
                if (added <= 0)
                {
                    break;
                }
                bankedOre -= added;
                sessionOreInCargo += added;
            }
        }

        private void CollapseLosingOre(Asteroid target)
        {
            float lost = bankedOre;
            CommodityId ore = target.Ore;
            bankedOre = 0f;
            drillingTarget = null;
            SetBeam(false);
            target.Collapse(false, false);
            if (lost >= 1f)
            {
                ShowToast("The asteroid collapsed — "
                    + Mathf.FloorToInt(lost) + " t of "
                    + CommodityData.DisplayName(ore)
                    + " was lost. Ore already collected stays in cargo.", 4f);
            }
            else
            {
                ShowToast("The asteroid collapsed — stability lost.", 4f);
            }
        }

        /// <summary>Rock mined out: the banked ore plus the class-A
        /// core go to cargo, then the rock collapses.</summary>
        private void FinishDepleted(Asteroid target)
        {
            // Build #488: ore already entered cargo ton by ton
            // while drilling; only the fractional/full-hold
            // remainder and the class-A core remain to settle.
            TransferBankedWholeTons(target);
            int oreLost = Mathf.FloorToInt(bankedOre);
            int coreAdded = 0;
            bool coreSwapped = false;
            if (target.Class == AsteroidClass.A)
            {
                EconomyManager economy = EconomyManager.Instance;
                if (economy != null)
                {
                    coreAdded = economy.AddCargo(
                        CoreForOre(target.Ore), 1);
                    if (coreAdded <= 0 && sessionOreInCargo > 0
                        && economy.GetCargo(target.Ore) > 0)
                    {
                        // GoF2 core precedence: a full hold
                        // swaps 1 t of the mined ore for the core.
                        economy.AddCargo(target.Ore, -1);
                        coreAdded = economy.AddCargo(
                            CoreForOre(target.Ore), 1);
                        if (coreAdded > 0)
                        {
                            sessionOreInCargo--;
                            coreSwapped = true;
                        }
                        else
                        {
                            economy.AddCargo(target.Ore, 1);
                        }
                    }
                }
            }
            EconomyManager eco = EconomyManager.Instance;
            string msg = "Asteroid depleted — +" + sessionOreInCargo
                + " t " + CommodityData.DisplayName(target.Ore)
                + " in cargo";
            if (coreAdded > 0)
            {
                msg += " + 1 t "
                    + CommodityData.DisplayName(CoreForOre(target.Ore))
                    + (coreSwapped ? " (core replaced 1 t ore)" : "");
            }
            msg += " (cargo " + (eco != null ? eco.CargoUsed : 0)
                + "/" + (eco != null ? eco.CargoCapacity : 0)
                + " t).";
            if (oreLost > 0)
            {
                msg += CargoLeftBehindNote(oreLost,
                    CommodityData.DisplayName(target.Ore));
            }
            ShowToast(msg, 5f);
            bankedOre = 0f;
            sessionOreInCargo = 0;
            drillingTarget = null;
            lockedTarget = null;
            SetBeam(false);
            // Build #417 (Jesse): mined out — its pieces may
            // be tractor pulled (empty; ore is in cargo).
            target.Collapse(false, false, true);
        }

        /// <summary>Ends an operation with the banked ore kept
        /// (GoF2: aborting keeps the ore mined so far).</summary>
        private void StopDrilling(bool keepOre, string reason)
        {
            if (drillingTarget == null)
            {
                return;
            }
            Asteroid target = drillingTarget;
            if (keepOre)
            {
                TransferBankedWholeTons(target);
            }
            int oreLost = keepOre
                ? Mathf.FloorToInt(bankedOre) : 0;
            int collected = sessionOreInCargo;
            bankedOre = 0f;
            sessionOreInCargo = 0;
            drillingTarget = null;
            SetBeam(false);
            if (keepOre && (collected > 0 || oreLost > 0))
            {
                EconomyManager eco = EconomyManager.Instance;
                string msg = reason + " — +" + collected + " t "
                    + CommodityData.DisplayName(target.Ore)
                    + " in cargo (cargo "
                    + (eco != null ? eco.CargoUsed : 0) + "/"
                    + (eco != null ? eco.CargoCapacity : 0)
                    + " t).";
                if (oreLost > 0)
                {
                    msg += CargoLeftBehindNote(oreLost,
                        CommodityData.DisplayName(target.Ore));
                }
                ShowToast(msg, 4f);
            }
        }

        /// <summary>Core commodity for an ore (GoF2: every class-A
        /// asteroid holds the core of its own ore).</summary>
        private static CommodityId CoreForOre(CommodityId ore)
        {
            switch (ore)
            {
                case CommodityId.Gold: return CommodityId.GoldenCore;
                case CommodityId.Titanium: return CommodityId.TitaniumCore;
                case CommodityId.Iron: return CommodityId.IronCore;
                case CommodityId.Orichalzine: return CommodityId.OrichalzinCore;
                case CommodityId.Pyresium: return CommodityId.PyresiumCore;
                case CommodityId.Sodil: return CommodityId.SodilCore;
                case CommodityId.Doxtrite: return CommodityId.DoxtritCore;
                case CommodityId.Cesogen: return CommodityId.CesogenCore;
                case CommodityId.Perrius: return CommodityId.PerriusCore;
                case CommodityId.Hypanium: return CommodityId.HypaniumCore;
                case CommodityId.VoidCrystals: return CommodityId.VoidEssence;
                case CommodityId.Novanium: return CommodityId.NovaniumCore;
                default: return CommodityId.IronCore;
            }
        }

        private void SetBeam(bool on)
        {
            if (beam != null)
            {
                beam.enabled = on;
            }
        }

        private void UpdateBeam(Asteroid target)
        {
            if (beam == null || target == null)
            {
                return;
            }
            beam.enabled = true;
            beam.SetPosition(0, BeamOrigin());
            beam.SetPosition(1, target.transform.position);
        }

        /// <summary>Build #193: the beam origin for the drill
        /// beam AND the tractor rays — the ship's nose
        /// (VehicleWeapon.Muzzle, else 2 m ahead of the hull).
        /// No separate tractor mount exists in the game, so the
        /// muzzle is the mount point for both beams; the drill
        /// beam's gold and the tractor rays' four hues are what
        /// tell them apart. Static so a homing fragment can ask
        /// for it without a manager reference.</summary>
        public static Vector3 BeamOrigin()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.PlayerVehicle != null)
            {
                VehicleWeapon weapon =
                    gm.PlayerVehicle.GetComponent<VehicleWeapon>();
                if (weapon != null && weapon.Muzzle != null)
                {
                    return weapon.Muzzle.position;
                }
                return gm.PlayerVehicle.transform.position
                    + gm.PlayerVehicle.transform.forward * 2f;
            }
            return Vector3.zero;
        }
    }
}
