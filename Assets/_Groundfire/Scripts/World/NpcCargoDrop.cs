using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// NPC cargo drops (build #409 / v401, Jesse 2026-12-18):
    /// "Every npc should carry 1 to 50 tons of a random item,
    /// weapon, equipment, or commodity. If the user destroys
    /// the npc the cargo the npc was carrying should float in
    /// the location where the npc was, if the user has a
    /// tractor beam installed then the tractor beam will pull
    /// the cargo to the user's ship and then it will be added
    /// to the user's cargo. If the user does not have a
    /// tractor beam equipped, then the cargo will just float
    /// there and will only float for 5 minutes before it
    /// disappears or if the user leaves the area beyond 1,000
    /// meters then the cargo will disappear."
    ///
    /// Rules as built:
    ///   - Contents rolled at death (the NPC "carried" it):
    ///     one random commodity (qty 1-50), weapon (1 copy)
    ///     or equipment (1 copy), equal thirds. v581
    ///     (Jesse): every cargo item is 1 t per 1 quantity,
    ///     so a commodity crate's tons are its unit count
    ///     and a weapon / equipment crate is always 1 t.
    ///     Mission-only goods are excluded
    ///     (price-0 commodities Secure Container / Secure Cabin,
    ///     NotBuyable weapons, price-0 equipment).
    ///   - The crate floats at the death position, labelled
    ///     with icon + "NN t Name", in every environment
    ///     (ground / sky / space / underwater — it is a plain
    ///     render-space object, no world gating).
    ///   - Tractor beam fitted: the fitted beam's own profile
    ///     applies (AsteroidMining lock time / arc / homing
    ///     speed / ray colour+width, builds #193/#194) and the
    ///     crate homes to the ship; on arrival the contents go
    ///     into cargo (commodity) or the owned store
    ///     (weapon / equipment copy).
    ///   - Capacity: a commodity drop adds what fits; the
    ///     remainder stays floating in the crate (label
    ///     updates, timer keeps running) and the beam retries
    ///     once space frees up. A weapon / equipment drop is
    ///     indivisible: if its tonnage does not fit the free
    ///     cargo space it stays floating whole. Toasts say so.
    ///   - Build #450 (Jesse 2026-12-21): if the cargo is
    ///     full the tractor beam REFUSES to draw the drop in
    ///     at all — no lock ray, no pull, no homing — and a
    ///     message near the top of the screen says "Your
    ///     cargo is full." (throttled, once per 5 s across
    ///     all drops). The crate keeps floating and the beam
    ///     draws it in once space frees up. The same refusal
    ///     covers an indivisible weapon / equipment drop
    ///     heavier than the free space.
    ///   - Build #469 (Jesse): the refusal toast is specific
    ///     — drop name + tonnage, free space, cargo used /
    ///     capacity, and how much to free up. It only says
    ///     "full" when there is truly no free ton (Jesse's
    ///     screenshot: cargo 18/45 t, a heavier indivisible
    ///     drop, message just said "Your cargo is full.").
    ///   - No tractor beam: no collection (Jesse's rule as
    ///     stated) — the crate just floats, labelled, for
    ///     5 minutes, and disappears early if the player moves
    ///     beyond 1,000 m from it. The 1,000 m rule applies
    ///     with a beam fitted too (leaving the area abandons
    ///     the drop), as does the 5-minute lifetime.
    ///   - Callers: NpcAI.Die and RaiderAI.Die (every NPC
    ///     kind — traffic, police, raiders, moon, water,
    ///     drive-only). Excluded: the player's wingmen and
    ///     practice-range dummies (not cargo carriers), and
    ///     despawns (only destruction drops cargo).
    ///   - Build #466 (Jesse): EMP/Ion DISABLE also drops
    ///     the carried cargo ("any item dropped by the npcs
    ///     after they're destroyed or disabled") — once per
    ///     NPC, whichever comes first; destroying an NPC
    ///     that already dropped on disable drops nothing
    ///     more. The beam lookup also searches every slot
    ///     set now (AsteroidMining.FittedTractorBeam), so an
    ///     AB-3/AB-4 fitted in the Space set still pulls
    ///     while flying the sky / driving / diving.
    /// </summary>
    public class NpcCargoDrop : MonoBehaviour
    {
        public const int MinTons = 1;
        public const int MaxTons = 50;
        public const float LifeSeconds = 300f;      // 5 minutes
        public const float AbandonRangeM = 1000f;   // beyond = gone
        private const float CollectRadiusM = 8f;
        private const float RetrySeconds = 3f;
        // v631 perf (Jesse video 2026-12-30): hundreds of
        // drops in a long Kaamo fight, each with crate +
        // icon + TextMesh label + ray and a per-frame
        // Update, drove FPS down and memory up until the
        // game crashed. Cap live drops; over the cap a new
        // drop merges into the nearest identical drop
        // (commodity tons add, weapon/equipment copies
        // stack) so no loot is lost, and only if nothing
        // identical exists does the oldest drop expire.
        public const int MaxActiveDrops = 72;

        public enum DropKind { Commodity, Weapon, Equipment }

        /// <summary>Build #415: one NPC's carried cargo, rolled
        /// once and kept — a fitted scanner reveals exactly
        /// this, and destroying the NPC drops exactly this.</summary>
        public struct CargoLoad
        {
            public DropKind Kind;
            public int Tons;
            public CommodityId Commodity;
            public string ItemId;
            public string Name;
            public string Describe()
            {
                return Tons + " t " + Name;
            }
        }

        public DropKind Kind { get; private set; }
        public int Tons { get; private set; }
        public string DisplayName { get; private set; }

        private CommodityId commodity;
        private string itemId;
        private float life = LifeSeconds;
        private float lockTimer;
        private float retryTimer;
        private Vector3 velocity;
        private bool resolved;
        private TextMesh label;
        private Transform billboard;
        private LineRenderer ray;
        private string beamId;
        private int copies = 1;
        private float tickAccum;
        private float lastDist = 9999f;
        private bool homingNow;
        private bool beamClaimed;
        private float fitCheckAt;
        private bool fitCached;
        private GameObject billboardObj;
        private static Camera cachedCam;
        private static float cachedCamUntil;
        private static readonly System.Collections.Generic.Dictionary<Color, Material> crateMats =
            new System.Collections.Generic.Dictionary<Color, Material>();
        private static readonly System.Collections.Generic.Dictionary<string, Material> rayMats =
            new System.Collections.Generic.Dictionary<string, Material>();

        private static readonly List<NpcCargoDrop> active =
            new List<NpcCargoDrop>();
        public static int ActiveCount { get { return active.Count; } }

        // Build #450 (Jesse): "Your cargo is full." refusal
        // toast throttle — shared by every floating drop so
        // several crates cannot spam it frame after frame.
        private static float nextCargoFullToastAt;

        /// <summary>Roll one NPC's carried cargo (commodity
        /// qty 1-50 at 1 t each; weapon / equipment 1 copy
        /// at 1 t — v581; equal thirds, mission-only
        /// goods excluded).</summary>
        public static CargoLoad RollCargo()
        {
            CargoLoad load = new CargoLoad();
            load.Tons = Random.Range(MinTons, MaxTons + 1);
            load.Kind = (DropKind)Random.Range(0, 3);
            load.Commodity = CommodityId.Scrap;
            if (load.Kind == DropKind.Commodity)
            {
                // Build #474 (Jesse): an NPC destroyed in the
                // sky usually carries sky commodities (ids
                // 145-159) — half of sky commodity rolls come
                // from the sky list, so any tractor beam can
                // pull sky goods in from sky kills too.
                int envLo = -1;
                if (Random.value < 0.5f)
                {
                    switch (SlotEnvironments.Current)
                    {
                        case SlotEnvironment.Sky: envLo = 145; break;
                        case SlotEnvironment.Underwater:
                            envLo = 160; break;
                        case SlotEnvironment.Ground:
                            envLo = 175; break;
                        case SlotEnvironment.Space:
                            envLo = 190; break;
                    }
                }
                for (int tries = 0; tries < 20; tries++)
                {
                    load.Commodity = envLo >= 0
                        ? (CommodityId)Random.Range(envLo, envLo + 15)
                        : (CommodityId)Random.Range(
                            0, CommodityData.CommodityCount);
                    if (CommodityData.BasePrice(load.Commodity) > 0)
                    {
                        break;
                    }
                }
                if (CommodityData.BasePrice(load.Commodity) <= 0)
                {
                    load.Commodity = CommodityId.Scrap;
                }
                load.Name = CommodityData.DisplayName(load.Commodity);
            }
            else if (load.Kind == DropKind.Weapon)
            {
                WeaponDef def = null;
                for (int tries = 0; tries < 20; tries++)
                {
                    def = WeaponCatalogue.All[
                        Random.Range(0, WeaponCatalogue.All.Length)];
                    if (def != null && !def.NotBuyable && def.Price > 0)
                    {
                        break;
                    }
                    def = null;
                }
                if (def == null)
                {
                    load.Kind = DropKind.Commodity;
                    load.Name = CommodityData.DisplayName(
                        CommodityId.Scrap);
                }
                else
                {
                    load.ItemId = def.Id;
                    load.Name = def.Name;
                }
            }
            else
            {
                EquipmentDef def = null;
                for (int tries = 0; tries < 20; tries++)
                {
                    def = EquipmentCatalogue.All[
                        Random.Range(0, EquipmentCatalogue.All.Length)];
                    if (def != null && def.Price > 0)
                    {
                        break;
                    }
                    def = null;
                }
                if (def == null)
                {
                    load.Kind = DropKind.Commodity;
                    load.Name = CommodityData.DisplayName(
                        CommodityId.Scrap);
                }
                else
                {
                    load.ItemId = def.Id;
                    load.Name = def.Name;
                }
            }
            // v581 (Jesse): 1 t per 1 quantity — a single
            // weapon / equipment copy is 1 t, never the
            // rolled 1-50. A commodity keeps its rolled
            // quantity (each unit 1 t), including the
            // scrap fallback above. Scanner text
            // (CargoLoad.Describe), the crate label, the
            // tractor fit/refusal checks and the cargo
            // ledger all read Tons, so they agree.
            if (load.Kind != DropKind.Commodity)
            {
                load.Tons = EconomyManager.CargoTonsPerItem;
            }
            return load;
        }

        /// <summary>Float a destroyed NPC's carried cargo at
        /// the death position. Called from NpcAI.Die /
        /// RaiderAI.Die only.</summary>
        public static NpcCargoDrop SpawnAt(Vector3 position,
            CargoLoad load)
        {
            Sprite icon = null;
            Color tint;
            if (load.Kind == DropKind.Weapon)
            {
                WeaponDef def = WeaponCatalogue.Find(load.ItemId);
                icon = def != null ? ItemIcons.ForWeapon(def) : null;
                tint = new Color(1.0f, 0.62f, 0.15f);
            }
            else if (load.Kind == DropKind.Equipment)
            {
                icon = ItemIcons.ForEquipment(load.ItemId);
                tint = new Color(0.65f, 0.55f, 1.0f);
            }
            else
            {
                icon = ItemIcons.ForCommodity(load.Commodity);
                tint = new Color(0.35f, 0.95f, 0.55f);
            }
            return Build(position, load.Kind, load.Tons,
                load.Commodity, load.ItemId, load.Name, icon, tint);
        }

        public static NpcCargoDrop SpawnAt(Vector3 position)
        {
            return SpawnAt(position, RollCargo());
        }

        private static NpcCargoDrop SpawnCommodityFallback(
            Vector3 position, int tons)
        {
            return Build(position, DropKind.Commodity, tons,
                CommodityId.Scrap, null,
                CommodityData.DisplayName(CommodityId.Scrap),
                ItemIcons.ForCommodity(CommodityId.Scrap),
                new Color(0.35f, 0.95f, 0.55f));
        }

        private static NpcCargoDrop Build(Vector3 position,
            DropKind kind, int tons, CommodityId commodityId,
            string id, string name, Sprite icon, Color tint)
        {
            if (active.Count >= MaxActiveDrops)
            {
                NpcCargoDrop merge = null;
                float best = float.MaxValue;
                for (int i = 0; i < active.Count; i++)
                {
                    NpcCargoDrop d = active[i];
                    if (d == null || d.resolved || d.Kind != kind)
                    {
                        continue;
                    }
                    bool same = kind == DropKind.Commodity
                        ? d.commodity == commodityId
                        : d.itemId == id;
                    if (!same) continue;
                    float dd = (d.transform.position - position)
                        .sqrMagnitude;
                    if (dd < best) { best = dd; merge = d; }
                }
                if (merge != null)
                {
                    if (kind == DropKind.Commodity)
                    {
                        merge.Tons += tons;
                    }
                    else
                    {
                        merge.copies++;
                        merge.Tons = merge.copies
                            * EconomyManager.CargoTonsPerItem;
                    }
                    merge.life = LifeSeconds;
                    merge.RefreshLabel();
                    return merge;
                }
                // Nothing identical to merge into: expire the
                // oldest drop so memory/FPS stay bounded.
                for (int i = 0; i < active.Count; i++)
                {
                    if (active[i] != null && !active[i].resolved
                        && !active[i].homingNow)
                    {
                        active[i].Expire(null);
                        break;
                    }
                }
            }
            GameObject root = new GameObject("NpcCargoDrop");
            root.transform.position = position;

            // Crate: tinted cube, no collider (visual only —
            // shots and the ship pass through; collection is
            // the tractor beam's job).
            GameObject crate = GameObject.CreatePrimitive(
                PrimitiveType.Cube);
            crate.name = "CargoCrate";
            crate.transform.SetParent(root.transform, false);
            crate.transform.localScale = Vector3.one * 2.2f;
            Object.Destroy(crate.GetComponent<Collider>());
            Material mat;
            if (!crateMats.TryGetValue(tint, out mat) || mat == null)
            {
                mat = AsteroidMining.CreateBeamMaterial(tint);
                crateMats[tint] = mat;
            }
            if (mat != null)
            {
                crate.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }

            NpcCargoDrop drop = root.AddComponent<NpcCargoDrop>();
            drop.Kind = kind;
            // v581: defence in depth — any weapon /
            // equipment crate built by any caller is 1 t
            // for its one copy; commodity tons are quantity.
            drop.Tons = kind == DropKind.Commodity
                ? tons : EconomyManager.CargoTonsPerItem;
            drop.commodity = commodityId;
            drop.itemId = id;
            drop.DisplayName = name;
            drop.velocity = Random.onUnitSphere * 1.5f;

            // Billboard group: item icon + label, upright to the
            // camera at any roll (same rule as neighbour labels).
            GameObject bb = new GameObject("CargoBillboard");
            bb.transform.SetParent(root.transform, false);
            bb.transform.localPosition = new Vector3(0f, 3.2f, 0f);
            drop.billboard = bb.transform;
            drop.billboardObj = bb;

            if (icon != null)
            {
                GameObject iconObj = new GameObject("CargoIcon");
                iconObj.transform.SetParent(bb.transform, false);
                iconObj.transform.localPosition =
                    new Vector3(0f, 1.6f, 0f);
                SpriteRenderer sr =
                    iconObj.AddComponent<SpriteRenderer>();
                sr.sprite = icon;
                float h = icon.bounds.size.y;
                float s = h > 0.001f ? 2.4f / h : 1f;
                iconObj.transform.localScale = Vector3.one * s;
            }

            GameObject labelObj = new GameObject("CargoLabel");
            labelObj.transform.SetParent(bb.transform, false);
            // TextMesh reads from its -Z side: +Z away from the
            // camera (the gate-sign / neighbour-label rule).
            labelObj.transform.localRotation =
                Quaternion.Euler(0f, 180f, 0f);
            drop.label = labelObj.AddComponent<TextMesh>();
            drop.label.font =
                Resources.GetBuiltinResource<Font>("Arial.ttf");
            drop.label.fontSize = 48;
            drop.label.characterSize = 0.22f;
            drop.label.anchor = TextAnchor.MiddleCenter;
            drop.label.alignment = TextAlignment.Center;
            drop.label.color = tint;
            drop.RefreshLabel();

            active.Add(drop);
            return drop;
        }

        private void RefreshLabel()
        {
            if (label != null)
            {
                label.text = copies > 1
                    ? DisplayName + " x" + copies
                        + " (" + Tons + " t)"
                    : Tons + " t " + DisplayName;
            }
        }

        private void OnDestroy()
        {
            active.Remove(this);
            AsteroidMining.ReleaseTractorPull(this);
        }

        private void Update()
        {
            if (resolved)
            {
                return;
            }
            // Build #417 (Jesse): no tractor beam functional
            // inside the hangar (CargoDropHangarGate) — while
            // docked the drop is not locked, pulled or rayed,
            // its pull slot is released and its life pauses;
            // it resumes when the player leaves.
            if (GarageUI.GarageOpen)
            {
                AsteroidMining.ReleaseTractorPull(this);
                if (ray != null)
                {
                    ray.enabled = false;
                }
                return;
            }
            float dt = Time.deltaTime;
            // Far, non-homing drops tick at ~8 Hz instead of
            // every frame (billboard/beam/fit checks are the
            // per-drop cost when hundreds float at once).
            if (lastDist > 300f && !homingNow)
            {
                tickAccum += dt;
                if (tickAccum < 0.125f)
                {
                    return;
                }
                dt = tickAccum;
                tickAccum = 0f;
            }
            life -= dt;
            if (life <= 0f)
            {
                Expire("Cargo drop lost — " + Tons + " t "
                    + DisplayName + " drifted away.");
                return;
            }

            GameManager gm = GameManager.Instance;
            Transform ship = gm != null && gm.PlayerVehicle != null
                ? gm.PlayerVehicle.transform : null;
            if (ship == null)
            {
                return;
            }
            float dist = Vector3.Distance(transform.position,
                ship.position);
            lastDist = dist;
            if (dist > AbandonRangeM)
            {
                Expire(null); // left the area: silently gone
                return;
            }

            // Billboard upright to camera; label grows a little
            // with distance so it stays readable, capped.
            // Label/icon culling: with many drops floating,
            // only nearer billboards render (the crate cube
            // stays visible); labels were the screen-filling
            // mirrored text in Jesse's video.
            bool showBillboard = dist < 450f
                && (active.Count <= 40 || dist < 220f);
            if (billboardObj != null
                && billboardObj.activeSelf != showBillboard)
            {
                billboardObj.SetActive(showBillboard);
            }
            if (cachedCam == null || Time.time >= cachedCamUntil)
            {
                cachedCam = Camera.main;
                cachedCamUntil = Time.time + 1f;
            }
            Camera cam = cachedCam;
            if (showBillboard && cam != null && billboard != null)
            {
                billboard.rotation = Quaternion.LookRotation(
                    billboard.position - cam.transform.position,
                    cam.transform.up);
                float s = Mathf.Clamp(dist / 120f, 1f, 4f);
                billboard.localScale = Vector3.one * s;
            }

            EquipmentDef beam = AsteroidMining.FittedTractorBeam();
            bool homing = false;
            if (beam != null)
            {
                if (beam.Id != beamId)
                {
                    // Beam (re)fitted while the drop floats:
                    // its lock starts from the fitting.
                    beamId = beam.Id;
                    lockTimer =
                        AsteroidMining.TractorBeamLockSeconds(beamId);
                }
                if (retryTimer > 0f)
                {
                    retryTimer -= dt;
                }
                // Build #450 (Jesse): cargo full — the beam
                // refuses to draw this drop in at all (no
                // pull slot, no homing, no ray) and says so
                // near the top of the screen. The crate keeps
                // floating; freeing space lets the beam take
                // it on a later frame.
                if (Time.time >= fitCheckAt)
                {
                    fitCached = CanFitInCargo();
                    fitCheckAt = Time.time + 0.2f
                        + (GetInstanceID() & 15) * 0.0125f;
                }
                bool cargoRefused = !fitCached;
                if (cargoRefused && retryTimer <= 0f
                    && InBeamArc(ship, beamId))
                {
                    ToastCargoRefused();
                }
                // Build #465 (Jesse): pause the drop's life
                // while the beam is engaged (locking,
                // queued or homing) — AB-1's 4.0 s manual
                // lock plus half-speed homing could outrun
                // the drop's life, so the lock never
                // completed into a collection.
                bool engaged = !cargoRefused
                    && retryTimer <= 0f
                    && InBeamArc(ship, beamId);
                // v637 (Jesse crash video): claim a beam slot
                // BEFORE locking so locking rays count against
                // the max-3 tractor beams — every drop in arc
                // used to draw a lock ray at once. Queued
                // drops wait dark until a slot frees.
                bool claimed = engaged
                    && AsteroidMining.TryClaimTractorPull(this,
                        beamId);
                if (!claimed)
                {
                    AsteroidMining.ReleaseTractorPull(this);
                }
                if (claimed && lockTimer > 0f)
                {
                    lockTimer -= dt;
                }
                homing = claimed && lockTimer <= 0f;
                beamClaimed = claimed;
                if (engaged)
                {
                    life += dt;
                }
            }
            else
            {
                beamId = null;
                beamClaimed = false;
                AsteroidMining.ReleaseTractorPull(this);
            }

            if (homing)
            {
                if (dist <= CollectRadiusM)
                {
                    Collect();
                    return;
                }
                float factor =
                    AsteroidMining.TractorBeamHomingSpeedFactor(beamId);
                // Build #466 (Jesse): auto beams must actually
                // catch the crate — homing capped at 120 m/s
                // trailed a moving ship and the drop hit the
                // 1,000 m abandon rule uncollected. Faster
                // reel-in for drops (Jewel's call: 220 m/s cap,
                // 40 + 0.9x distance, accel 90/s, beam factor
                // still applies).
                Vector3 desired = (ship.position - transform.position)
                    .normalized
                    * Mathf.Min(220f, 40f + dist * 0.9f) * factor;
                velocity = Vector3.MoveTowards(velocity, desired,
                    90f * factor * dt);
            }
            else
            {
                // Float: gentle drift, damped so it stays near
                // the death spot.
                velocity = Vector3.MoveTowards(velocity,
                    Vector3.zero, 1.5f * dt);
            }
            transform.position += velocity * dt;
            transform.Rotate(Vector3.up, 30f * dt, Space.Self);
            // Build #450: no ray either while the beam is
            // refusing a full cargo — nothing is drawn in.
            homingNow = homing;
            UpdateRay(homing || (beamClaimed && lockTimer > 0f
                && fitCached), ship);
        }

        private bool InBeamArc(Transform ship, string id)
        {
            float half = AsteroidMining.TractorBeamArcHalfAngleDeg(id);
            if (half >= 180f)
            {
                return true;
            }
            Vector3 toDrop = transform.position - ship.position;
            if (toDrop.sqrMagnitude < 0.01f)
            {
                return true;
            }
            return Vector3.Angle(ship.forward, toDrop) <= half;
        }

        private void UpdateRay(bool rayOn, Transform ship)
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
                GameObject rayObj = new GameObject("CargoTractorRay");
                rayObj.transform.SetParent(transform, false);
                ray = rayObj.AddComponent<LineRenderer>();
                ray.positionCount = 2;
                ray.useWorldSpace = true;
                string rayKey = beamId ?? "";
                Material rayMat;
                if (!rayMats.TryGetValue(rayKey, out rayMat)
                    || rayMat == null)
                {
                    rayMat = AsteroidMining.CreateBeamMaterial(
                        AsteroidMining.TractorBeamRayColor(beamId));
                    rayMats[rayKey] = rayMat;
                }
                ray.material = rayMat;
            }
            float width = AsteroidMining.TractorBeamRayWidth(beamId);
            ray.startWidth = width;
            ray.endWidth = width;
            ray.enabled = true;
            ray.SetPosition(0, ship.position);
            ray.SetPosition(1, transform.position);
        }

        private static int CargoUsedTons()
        {
            EconomyManager economy = EconomyManager.Instance;
            return economy != null ? economy.CargoUsed : 0;
        }

        private static int CargoCapacityTons()
        {
            EconomyManager economy = EconomyManager.Instance;
            return economy != null ? economy.CargoCapacity : 0;
        }

        private static int FreeCargoTons()
        {
            EconomyManager economy = EconomyManager.Instance;
            return economy != null
                ? Mathf.Max(0,
                    economy.CargoCapacity - economy.CargoUsed)
                : 0;
        }

        /// <summary>Build #450 (Jesse): can this drop be taken
        /// at all right now? A commodity needs any free ton
        /// (partial loads still draw in); a weapon / equipment
        /// copy is indivisible and needs its 1 t (v581).</summary>
        private bool CanFitInCargo()
        {
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null)
            {
                return false;
            }
            // Build #470 (Jesse): subtract tonnage other homing
            // tractor items have reserved — simultaneous drops
            // must not all read the same free space. Exact fit
            // (tons == available) fits; weights are whole tons.
            int available = economy.CargoFree
                - AsteroidMining.TractorReservedTons(this);
            return Kind == DropKind.Commodity
                ? available > 0
                : economy.CanFitIndivisible(Tons,
                    AsteroidMining.TractorReservedTons(this));
        }

        /// <summary>Build #469 (Jesse): why this drop cannot
        /// be pulled in, in numbers — drop tonnage + name,
        /// free space, cargo used / capacity, and how much
        /// to free up. "Full" is only said when there is
        /// truly no free ton; an indivisible weapon /
        /// equipment drop heavier than the free space says
        /// so instead (cargo 18/45 t is not full).</summary>
        private string CargoRefusalMessage()
        {
            EconomyManager economy = EconomyManager.Instance;
            int used = economy != null ? economy.CargoUsed : 0;
            int capacity = economy != null
                ? economy.CargoCapacity : 0;
            int free = FreeCargoTons();
            int reserved = AsteroidMining.TractorReservedTons(this);
            // Build #470: free-up amount counts overfull cargo
            // and other homing items' reservations.
            int freeUp = economy != null
                ? economy.TonsToFreeFor(Tons, reserved)
                : Tons;
            if (free <= 0)
            {
                return "Cargo full (" + used + "/" + capacity
                    + " t, 0 t free) — can't pull in " + Tons
                    + " t " + DisplayName + ". Free up " + freeUp
                    + " t.";
            }
            return "Can't pull in " + Tons + " t " + DisplayName
                + " — only " + free + " t free (cargo " + used
                + "/" + capacity + " t). Free up "
                + freeUp + " t.";
        }

        /// <summary>Build #450/#469 (Jesse): refusal toast
        /// near the top of the screen (the HUD toast is
        /// top-centre anchored), at most once per 5 s across
        /// all floating drops.</summary>
        private void ToastCargoRefused()
        {
            if (Time.time < nextCargoFullToastAt)
            {
                return;
            }
            nextCargoFullToastAt = Time.time + 5f;
            Toast(CargoRefusalMessage());
        }

        private void Collect()
        {
            EconomyManager economy = EconomyManager.Instance;
            int free = FreeCargoTons();

            if (Kind == DropKind.Commodity)
            {
                // Build #470: decrement by what AddCargo
                // actually added, never the pre-check amount.
                int added = economy != null
                    ? economy.AddCargo(commodity,
                        Mathf.Min(Tons, free))
                    : 0;
                Tons -= added;
                if (Tons <= 0)
                {
                    Toast("Tractor beam recovered +" + added + " t "
                        + DisplayName + ".");
                    resolved = true;
                    Destroy(gameObject);
                    return;
                }
                RefreshLabel();
                retryTimer = RetrySeconds;
                velocity = Vector3.zero;
                // Build #469: partial take filled the hold;
                // say the numbers, not just "full".
                Toast(added > 0
                    ? "+" + added + " t " + DisplayName
                        + " taken, " + Tons + " t still floating"
                        + " — cargo now full (" + CargoUsedTons()
                        + "/" + CargoCapacityTons() + " t, "
                        + FreeCargoTons() + " t free)."
                    : CargoRefusalMessage());
                return;
            }

            // Weapon / equipment: one indivisible copy whose
            // 1 t must fit the free cargo space (v581).
            // Build #471 (Jesse): the copy lives in the owned
            // store (garage) but its tonnage OCCUPIES the
            // hold until it is sold, stored or fitted.
            if (economy == null || !economy.CanFitIndivisible(Tons,
                    AsteroidMining.TractorReservedTons(this)))
            {
                retryTimer = RetrySeconds;
                velocity = Vector3.zero;
                Toast(CargoRefusalMessage());
                return;
            }
            bool owned = true;
            for (int i = 0; i < copies && owned; i++)
            {
                owned = Kind == DropKind.Weapon
                    ? WeaponLoadoutStore.Own(itemId)
                    : EquipmentLoadoutStore.Own(itemId);
            }
            if (!owned)
            {
                retryTimer = RetrySeconds;
                return;
            }
            // Build #471: the recovered copy rides in the
            // hold at 1 t (v581, EconomyManager ledger)
            // — CargoUsed, the HUD count and every capacity
            // check reflect it from this moment.
            for (int i = 0; i < copies; i++)
            {
                economy.AddLootedCargo(Kind == DropKind.Weapon,
                    itemId, EconomyManager.CargoTonsPerItem);
            }
            Toast("Tractor beam recovered " + DisplayName
                + " (" + Tons + " t) — in your cargo ("
                + CargoUsedTons() + "/" + CargoCapacityTons()
                + " t).");
            resolved = true;
            Destroy(gameObject);
        }

        private void Expire(string toast)
        {
            resolved = true;
            if (!string.IsNullOrEmpty(toast))
            {
                Toast(toast);
            }
            Destroy(gameObject);
        }

        private static void Toast(string message)
        {
            HUD hud = HUD.Instance;
            if (hud != null)
            {
                hud.ShowMessage(message, 4f);
            }
        }
    }
}
