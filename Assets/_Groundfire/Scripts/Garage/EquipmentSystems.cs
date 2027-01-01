using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Build #415 / v407 (Jesse 2026-12-19): the GoF2 equipment
    /// systems that were buyable but inert — Ketar repair bots,
    /// cabins (passenger capacity), Rhoda Vortex time-slow,
    /// Emergency System bubble, faction Signatures (incl. the
    /// new Signature: Void), Nirai repair beams, Crimson Drain /
    /// Pandora Leech transfusion beams, Phoenix SIS shield
    /// recharge, scanner cargo reveal support and EMP/Ion
    /// disable sparks. One self-bootstrapping runtime component
    /// (the CrushDepth / WingmanManager pattern — no scene edit)
    /// ticks the player-only effects and owns the beam / bubble /
    /// spark visuals. Rates GoF2 never published are Groundfire
    /// choices, flagged in the catalogue notes.
    /// </summary>
    public class EquipmentSystems : MonoBehaviour
    {
        public const float RhodaDurationSeconds = 60f;   // Jesse
        public const float RhodaTimeScale = 0.5f;        // Jesse
        public const float RhodaRechargeSeconds = 30f;   // GoF2
        public const float EmpDisableSeconds = 30f;      // Jesse
        // Build #416 (Jesse): the Emergency System bubble
        // lasts 60 seconds only, GoF2-style (was until dock).
        public const float EmergencyBubbleSeconds = 60f; // Jesse
        // Build #417 (Jesse): three beams at a time — repair
        // and transfusion beams share this one budget (was
        // 3 + 3 = 6 together). No beams in the hangar: Update
        // returns on GarageOpen before any beam ticks.
        public const int MaxBeamsAtOnce = 3;

        private static EquipmentSystems instance;
        public static EquipmentSystems Instance
        {
            get { return instance; }
        }

        // Rhoda Vortex state (unscaled timers: 60 real seconds at
        // 50% game speed, then normal speed resumes).
        private float rhodaRemaining;
        private float rhodaRecharge;
        public static bool RhodaActive
        {
            get { return instance != null && instance.rhodaRemaining > 0f; }
        }
        public static float RhodaRemaining
        {
            get { return instance != null ? instance.rhodaRemaining : 0f; }
        }
        public static float RhodaRechargeRemaining
        {
            get { return instance != null ? instance.rhodaRecharge : 0f; }
        }

        // Emergency System bubble: active from the lethal hit
        // for 60 seconds (Jesse, build #416; was until dock).
        // Docking still discharges it early.
        private bool emergencyBubbleActive;
        private float emergencyBubbleRemaining;
        private GameObject bubbleObject;
        // Build #417 (Jesse): GoF2 bubble look — hex-energy
        // outer shell + faint inner shell, spawn flash,
        // expiry flicker. Age drives the spawn expansion.
        private Material bubbleOuterMaterial;
        private Material bubbleInnerMaterial;
        private Transform bubbleOuterShell;
        private Transform bubbleInnerShell;
        private float emergencyBubbleAge;
        public static bool EmergencyBubbleActive
        {
            get { return instance != null && instance.emergencyBubbleActive; }
        }
        public static float EmergencyBubbleRemaining
        {
            get
            {
                return instance != null
                    ? instance.emergencyBubbleRemaining : 0f;
            }
        }

        private float scanTimer;
        // Build #417 (Jesse): last active slot environment
        // (Space / Ground / Underwater), for the change tick.
        private SlotEnvironment lastSlotEnv = SlotEnvironment.Ground;
        private bool slotEnvInitialized;
        private readonly List<LineRenderer> beamPool =
            new List<LineRenderer>();
        private readonly Dictionary<Transform, GameObject> sparks =
            new Dictionary<Transform, GameObject>();
        private readonly List<Transform> sparkKeys =
            new List<Transform>();

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("EquipmentSystems");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<EquipmentSystems>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
            if (rhodaRemaining > 0f && Time.timeScale == RhodaTimeScale)
            {
                Time.timeScale = 1f;
            }
        }

        // ---------- Rhoda Vortex ----------

        /// <summary>VORTEX button tap (MobileControls): fitted
        /// Rhoda Vortex slows the game to 50% for 60 seconds,
        /// then normal speed resumes; 30 s recharge (GoF2).</summary>
        public static bool TryActivateRhoda()
        {
            if (instance == null)
            {
                Bootstrap();
            }
            if (instance == null || instance.rhodaRemaining > 0f
                || instance.rhodaRecharge > 0f
                || !EquipmentEffects.HasFittedCategory(
                    EquipmentCategory.TimeExtender))
            {
                return false;
            }
            instance.rhodaRemaining = RhodaDurationSeconds;
            if (Time.timeScale > 0f)
            {
                Time.timeScale = RhodaTimeScale;
            }
            Toast("RHODA VORTEX — time slowed to 50% for 60 s.");
            return true;
        }

        private void TickRhoda()
        {
            float dt = Time.unscaledDeltaTime;
            if (rhodaRemaining > 0f)
            {
                rhodaRemaining -= dt;
                if (rhodaRemaining <= 0f)
                {
                    rhodaRemaining = 0f;
                    rhodaRecharge = RhodaRechargeSeconds;
                    if (Time.timeScale == RhodaTimeScale)
                    {
                        Time.timeScale = 1f;
                    }
                    Toast("RHODA VORTEX ended — normal speed.");
                }
                else if (Time.timeScale == 1f)
                {
                    // Pause / photo mode set 0 and restore 1 on
                    // close; re-apply the slow while it runs.
                    Time.timeScale = RhodaTimeScale;
                }
            }
            else if (rhodaRecharge > 0f)
            {
                rhodaRecharge -= dt;
                if (rhodaRecharge < 0f)
                {
                    rhodaRecharge = 0f;
                }
            }
        }

        // ---------- Emergency System ----------

        /// <summary>Called by VehicleHealth when a hit would
        /// deplete the player's hull: a fitted Emergency System
        /// is consumed (single use, GoF2) and a blue bubble
        /// close around the ship protects the vehicle from all
        /// damage for 60 seconds (Jesse, build #416).
        /// True = death prevented, hull floored by the caller.</summary>
        public static bool TryTriggerEmergencyBubble()
        {
            if (instance == null)
            {
                Bootstrap();
            }
            if (instance == null || instance.emergencyBubbleActive)
            {
                return instance != null
                    && instance.emergencyBubbleActive;
            }
            string key = EquipmentLoadoutStore.KeyForCurrentVehicle();
            List<EquipmentDef> fitted =
                EquipmentLoadoutStore.FittedOfCategory(
                    key, EquipmentCategory.EmergencySystem);
            if (fitted.Count == 0)
            {
                return false;
            }
            EquipmentLoadoutStore.ConsumeFitted(key, fitted[0].Id);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.PersistEquipment();
            }
            instance.emergencyBubbleActive = true;
            instance.emergencyBubbleRemaining =
                EmergencyBubbleSeconds;
            instance.emergencyBubbleAge = 0f;
            instance.BuildBubble();
            Toast("EMERGENCY SYSTEM — shield bubble active "
                + "for 60 seconds. Dock somewhere to repair!");
            return true;
        }

        // Build #417 (Jesse): GoF2 emergency bubble look —
        // bright cyan hexagonal energy cells flowing over a
        // faint blue volume, close around the hull. Two
        // transparent shells (outer hex texture scrolling,
        // inner faint shell for depth); the old single flat
        // ellipsoid was not even set transparent.
        private void BuildBubble()
        {
            if (bubbleObject != null)
            {
                Destroy(bubbleObject);
            }
            bubbleObject = new GameObject("EmergencyBubble");
            bubbleOuterShell = BuildBubbleShell(
                "EmergencyBubbleOuter", 1f, out bubbleOuterMaterial);
            bubbleInnerShell = BuildBubbleShell(
                "EmergencyBubbleInner", 0.96f, out bubbleInnerMaterial);
            if (bubbleOuterMaterial != null)
            {
                bubbleOuterMaterial.SetTexture(
                    "_BaseMap", BubbleHexTexture());
                RaiderAI.SetFlatColor(bubbleOuterMaterial,
                    new Color(0.35f, 0.85f, 1f, 0.85f));
            }
            if (bubbleInnerMaterial != null)
            {
                RaiderAI.SetFlatColor(bubbleInnerMaterial,
                    new Color(0.10f, 0.45f, 1f, 0.16f));
            }
            bubbleObject.SetActive(false);
        }

        private Transform BuildBubbleShell(
            string name, float scale, out Material material)
        {
            GameObject shell = GameObject.CreatePrimitive(
                PrimitiveType.Sphere);
            shell.name = name;
            Object.Destroy(shell.GetComponent<Collider>());
            shell.transform.SetParent(bubbleObject.transform, false);
            shell.transform.localScale = Vector3.one * scale;
            material = JumpGateSystem.MakeTransparentUnlit(
                Color.white);
            MeshRenderer renderer =
                shell.GetComponent<MeshRenderer>();
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }
            renderer.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return shell.transform;
        }

        // Procedural hex-cell energy texture, seamless in U
        // (16 cells around), bright cell borders over a faint
        // fill with soft vertical energy bands. Generated
        // once and cached.
        private static Texture2D bubbleHexTexture;
        private static Texture2D BubbleHexTexture()
        {
            if (bubbleHexTexture != null)
            {
                return bubbleHexTexture;
            }
            const int w = 512;
            const int h = 256;
            Texture2D tex = new Texture2D(w, h,
                TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            float cellW = w / 16f;
            float cellH = cellW * 0.866f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // Hex grid distance (pointy-top axial).
                    float px = x / cellW;
                    float py = y / cellH;
                    float row = Mathf.Floor(py);
                    float offset = ((int)row % 2 == 0) ? 0f : 0.5f;
                    float cx = Mathf.Floor(px + offset) - offset + 0.5f;
                    float cy = row + 0.5f;
                    float dx = Mathf.Abs(px - cx) * cellW;
                    float dy = Mathf.Abs(py - cy) * cellH;
                    float edge = Mathf.Max(dx * 0.866f + dy * 0.5f, dy);
                    float border = Mathf.Clamp01(
                        (edge - cellH * 0.40f) / (cellH * 0.10f));
                    float band = 0.5f + 0.5f * Mathf.Sin(
                        (x * 2f + y) * 0.04296f);
                    float alpha = 0.10f + 0.55f * border
                        + 0.10f * band * border;
                    tex.SetPixel(x, y, new Color(
                        0.55f + 0.45f * border,
                        0.90f,
                        1f,
                        Mathf.Clamp01(alpha)));
                }
            }
            tex.Apply();
            bubbleHexTexture = tex;
            return tex;
        }

        private void TickBubble()
        {
            if (!emergencyBubbleActive)
            {
                return;
            }
            // Docked: the bubble drops early.
            if (GarageUI.GarageOpen)
            {
                emergencyBubbleActive = false;
                emergencyBubbleRemaining = 0f;
                if (bubbleObject != null)
                {
                    bubbleObject.SetActive(false);
                }
                Toast("Emergency bubble discharged — docked.");
                return;
            }
            // 60 seconds only (Jesse, build #416). Unscaled so
            // the Rhoda Vortex slow cannot stretch it, but
            // pause / photo mode (timeScale 0) does not burn it.
            if (Time.timeScale > 0f)
            {
                emergencyBubbleRemaining -=
                    Time.unscaledDeltaTime;
            }
            if (emergencyBubbleRemaining <= 0f)
            {
                emergencyBubbleActive = false;
                emergencyBubbleRemaining = 0f;
                if (bubbleObject != null)
                {
                    bubbleObject.SetActive(false);
                }
                Toast("Emergency bubble expired — "
                    + "no longer protected!");
                return;
            }
            GameManager gm = GameManager.Instance;
            Transform ship = gm != null && gm.PlayerVehicle != null
                ? gm.PlayerVehicle.transform : null;
            if (ship == null || bubbleObject == null)
            {
                return;
            }
            // Close around the ship, GoF2-style (Jesse): an
            // ellipsoid fitted per-axis to the hull box, not a
            // sphere sized off the longest dimension. Centred
            // on the box centre and aligned to the ship, so it
            // hugs the hull in every attitude.
            Vector3 diameter = new Vector3(7f, 5f, 9f);
            Vector3 centre = ship.position + Vector3.up * 1f;
            BoxCollider box = ship.GetComponent<BoxCollider>();
            if (box != null)
            {
                diameter = box.size * 1.18f
                    + Vector3.one * 0.7f;
                centre = ship.TransformPoint(box.center);
            }
            // GoF2 look (build #417): pop-up expansion with
            // an alpha flash, flowing hex cells, and a flicker
            // in the last 5 seconds before expiry.
            if (Time.timeScale > 0f)
            {
                emergencyBubbleAge += Time.unscaledDeltaTime;
            }
            float spawn = Mathf.Clamp01(emergencyBubbleAge / 0.35f);
            float spawnScale = 0.55f + 0.45f
                * (1f - (1f - spawn) * (1f - spawn));
            float flash = 1f + 1.6f * (1f - spawn);
            float flicker = 1f;
            if (emergencyBubbleRemaining < 5f)
            {
                flicker = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(
                    Time.unscaledTime * 14f));
            }
            float pulse = 1f + 0.03f * Mathf.Sin(
                Time.unscaledTime * 4f);
            bubbleObject.transform.position = centre;
            bubbleObject.transform.rotation = ship.rotation;
            bubbleObject.transform.localScale =
                diameter * pulse * spawnScale;
            if (bubbleOuterMaterial != null)
            {
                bubbleOuterMaterial.SetTextureOffset("_BaseMap",
                    new Vector2(
                        Time.unscaledTime * 0.03f,
                        Time.unscaledTime * 0.012f));
                RaiderAI.SetFlatColor(bubbleOuterMaterial,
                    new Color(0.35f, 0.85f, 1f,
                        Mathf.Clamp01(0.85f * flash * flicker)));
            }
            if (bubbleInnerMaterial != null)
            {
                RaiderAI.SetFlatColor(bubbleInnerMaterial,
                    new Color(0.10f, 0.45f, 1f,
                        Mathf.Clamp01(0.16f * flash * flicker)));
            }
            if (bubbleOuterShell != null)
            {
                bubbleOuterShell.localRotation =
                    Quaternion.Euler(0f,
                        Time.unscaledTime * 6f, 0f);
            }
            if (bubbleInnerShell != null)
            {
                bubbleInnerShell.localRotation =
                    Quaternion.Euler(0f,
                        -Time.unscaledTime * 4f, 0f);
            }
            bubbleObject.SetActive(true);
        }

        // ---------- per-frame systems ----------


        /// <summary>Build #417 (Jesse): when the ship crosses
        /// between Space, Ground and Underwater, the matching
        /// slot set becomes active — bump the loadout versions
        /// (turret visuals / missile cycle re-read), re-apply
        /// the live vehicle's equipped stats (hull pools,
        /// cargo capacity, turn, engine), and name the set.
        /// Cargo contents stay aboard even past a smaller
        /// capacity (grandfathered; nothing new fits until
        /// the hold is under the cap).</summary>
        private void TickSlotEnvironment()
        {
            SlotEnvironment env = SlotEnvironments.Current;
            if (!slotEnvInitialized)
            {
                slotEnvInitialized = true;
                lastSlotEnv = env;
                return;
            }
            if (env == lastSlotEnv)
            {
                return;
            }
            lastSlotEnv = env;
            WeaponLoadoutStore.NotifyEnvironmentChanged();
            EquipmentLoadoutStore.NotifyEnvironmentChanged();
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.PlayerVehicle != null)
            {
                gm.PlayerVehicle.SetData(gm.EffectiveVehicleData());
            }
            if (!GarageUI.GarageOpen)
            {
                Toast(SlotEnvironments.Label(env)
                    + " slots active.");
            }
        }

        private void Update()
        {
            TickSlotEnvironment();
            TickRhoda();
            TickBubble();
            GameManager gm = GameManager.Instance;
            VehicleController player = gm != null
                ? gm.PlayerVehicle : null;
            if (player == null || GarageUI.GarageOpen
                || Time.timeScale <= 0f)
            {
                // No relevant beams functional inside the
                // hangar (Jesse): repair/drain pool AND the PE
                // gas-mining beam all go dark while docked.
                HideBeams(0);
                HideMiningBeam();
                SetRadiationHud(null);
                return;
            }
            VehicleHealth health =
                player.GetComponent<VehicleHealth>();
            if (health == null || health.Destroyed)
            {
                HideBeams(0);
                HideMiningBeam();
                SetRadiationHud(null);
                return;
            }
            float dt = Time.deltaTime;
            // Build #417 (Jesse, Ginoya video): while supernova
            // radiation is damaging the ship, in-flight repair
            // pauses — Ketar 4-10 HP/s, Phoenix recharge and
            // hull regen each out-healed the 2 HP/s drain and
            // clamped at max every frame, so SHIELD/HULL never
            // visibly moved. The drain now actually sticks.
            if (!SupernovaRadiationDamagingNow())
            {
                TickRepairBot(health, dt);
                TickPhoenix(health, dt);
            }
            TickHazards(player, health, dt);
            int beams = 0;
            beams = TickNirai(player, beams, dt);
            beams = TickTransfusion(player, health, beams, dt);
            HideBeams(beams);

            scanTimer -= dt;
            if (scanTimer <= 0f)
            {
                scanTimer = 0.2f;
                RefreshSparks();
            }
            UpdateSparks();
        }

        /// <summary>Ketar Repair Bot / II: auto-repairs hull and
        /// armour in flight, as in GoF2. Rates are Groundfire
        /// choices (GoF2 publishes none): 4 / 10 HP/s.</summary>
        private void TickRepairBot(VehicleHealth health, float dt)
        {
            float rate = EquipmentEffects.RepairBotRatePerSec();
            if (rate <= 0f)
            {
                return;
            }
            health.Heal(rate * dt);
            health.AddArmour(rate * dt);
        }

        /// <summary>Phoenix SIS: slowly recharges the shield
        /// pool while fitted (Jesse; GoF2's Blue Plasma cost is
        /// not charged — flagged in the catalogue note).</summary>
        private void TickPhoenix(VehicleHealth health, float dt)
        {
            if (!EquipmentEffects.HasFittedCategory(
                    EquipmentCategory.ShieldInjector)
                || health.ShieldPoolMax <= 0f)
            {
                return;
            }
            // 2026-12-25: Space Commander energy routing.
            float rate = Mathf.Max(5f, health.ShieldPoolMax * 0.01f)
                * MobileControls.EnergyShieldRegenMultiplier;
            health.AddShield(rate * dt);
        }

        /// <summary>Nirai SPP repair beams: auto-repair damaged
        /// wingmen in range (GoF2 range / efficiency / target
        /// count from the catalogue). Beam visual per wingman.</summary>
        private int TickNirai(VehicleController player,
            int beams, float dt)
        {
            EquipmentDef def = EquipmentEffects.FittedOfCategory(
                EquipmentCategory.RepairBeam);
            if (def == null)
            {
                return beams;
            }
            float range = def.EffectValue > 0f
                ? def.EffectValue : 1500f;
            float efficiency = def.EffectValue2 > 0f
                ? def.EffectValue2 / 100f : 0.6f;
            // Build #417 (Jesse): repair beams repair at most
            // 3 wingmen/allies at a time (SPP-C1 was 1), inside
            // the shared MaxBeamsAtOnce budget.
            const int MaxRepairTargets = 3;
            int maxTargets = System.Math.Min(MaxRepairTargets,
                MaxBeamsAtOnce - beams);
            if (maxTargets <= 0)
            {
                return beams;
            }
            List<NpcAI> wingmen = WingmanManager.GetLiveWingmen();
            int healed = 0;
            for (int i = 0; i < wingmen.Count
                    && healed < maxTargets; i++)
            {
                NpcAI wingman = wingmen[i];
                if (wingman == null
                    || wingman.CurrentState == NpcState.Dead)
                {
                    continue;
                }
                VehicleHealth wh =
                    wingman.GetComponent<VehicleHealth>();
                if (wh == null || wh.Destroyed
                    || wh.Health >= wh.MaxHealth)
                {
                    continue;
                }
                if (Vector3.Distance(player.transform.position,
                        wingman.transform.position) > range)
                {
                    continue;
                }
                wh.Heal(20f * efficiency * dt);
                wh.AddArmour(20f * efficiency * dt);
                ShowBeam(beams++, player.transform.position
                    + Vector3.up * 1f,
                    wingman.transform.position + Vector3.up * 1f,
                    new Color(0.3f, 1f, 0.45f));
                healed++;
            }
            // Build #417 (Jesse): allies too — allied NPCs
            // (faction defends the player, not hostile/police)
            // fill any of the 3 slots wingmen did not use.
            if (healed < maxTargets)
            {
                List<NpcAI> npcs = NpcSpawner.GetAllLiveNpcs();
                for (int i = 0; i < npcs.Count
                        && healed < maxTargets; i++)
                {
                    NpcAI ally = npcs[i];
                    if (ally == null || ally.IsWingman
                        || ally.IsHostile || ally.IsPolice
                        || ally.CurrentState == NpcState.Dead
                        || !FactionData.DefendsPlayer(
                            FactionStanding.Get(ally.Faction)))
                    {
                        continue;
                    }
                    VehicleHealth ah =
                        ally.GetComponent<VehicleHealth>();
                    if (ah == null || ah.Destroyed
                        || ah.Health >= ah.MaxHealth)
                    {
                        continue;
                    }
                    if (Vector3.Distance(player.transform.position,
                            ally.transform.position) > range)
                    {
                        continue;
                    }
                    ah.Heal(20f * efficiency * dt);
                    ah.AddArmour(20f * efficiency * dt);
                    ShowBeam(beams++, player.transform.position
                        + Vector3.up * 1f,
                        ally.transform.position + Vector3.up * 1f,
                        new Color(0.3f, 1f, 0.45f));
                    healed++;
                }
            }
            return beams;
        }

        /// <summary>Crimson Drain / Pandora Leech: drain hostile
        /// enemies in range and repair the user's hull with what
        /// is drained (Jesse; GoF2 drains into the shield — the
        /// shield pool is topped up too when the hull is full).</summary>
        private int TickTransfusion(VehicleController player,
            VehicleHealth health, int beams, float dt)
        {
            EquipmentDef def = EquipmentEffects.FittedOfCategory(
                EquipmentCategory.TransfusionBeam);
            if (def == null)
            {
                return beams;
            }
            float range = def.EffectValue > 0f
                ? def.EffectValue : 2000f;
            float efficiency = def.EffectValue2 > 0f
                ? def.EffectValue2 / 100f : 0.5f;
            // Build #417 (Jesse): Crimson Drain and Pandora
            // Leech both drain at most 3 hostiles at a time
            // (Crimson was 1; NPCs + raiders combined), inside
            // the shared MaxBeamsAtOnce budget — repair beams
            // already up count against the same three.
            const int MaxTransfusionTargets = 3;
            int maxTargets = System.Math.Min(
                MaxTransfusionTargets, MaxBeamsAtOnce - beams);
            if (maxTargets <= 0)
            {
                return beams;
            }
            float drainRate = 16f * efficiency;
            int drained = 0;

            List<NpcAI> npcs = NpcSpawner.GetAllLiveNpcs();
            for (int i = 0; i < npcs.Count
                    && drained < maxTargets; i++)
            {
                NpcAI npc = npcs[i];
                if (npc == null || npc.IsWingman || !npc.IsHostile
                    || npc.CurrentState == NpcState.Dead)
                {
                    continue;
                }
                if (Vector3.Distance(player.transform.position,
                        npc.transform.position) > range)
                {
                    continue;
                }
                VehicleHealth nh =
                    npc.GetComponent<VehicleHealth>();
                if (nh == null || nh.Destroyed)
                {
                    continue;
                }
                DrainOne(nh, health, drainRate * dt);
                ShowBeam(beams++, player.transform.position
                    + Vector3.up * 1f,
                    npc.transform.position + Vector3.up * 1f,
                    new Color(1f, 0.15f, 0.25f));
                drained++;
            }
            if (drained < maxTargets
                && RaiderSpawner.Instance != null)
            {
                List<RaiderAI> raiders =
                    RaiderSpawner.Instance.GetLiveRaiders();
                for (int i = 0; i < raiders.Count
                        && drained < maxTargets; i++)
                {
                    RaiderAI raider = raiders[i];
                    if (raider == null
                        || raider.CurrentState == RaiderState.Dead)
                    {
                        continue;
                    }
                    if (Vector3.Distance(player.transform.position,
                            raider.transform.position) > range)
                    {
                        continue;
                    }
                    VehicleHealth rh =
                        raider.GetComponent<VehicleHealth>();
                    if (rh == null || rh.Destroyed)
                    {
                        continue;
                    }
                    DrainOne(rh, health, drainRate * dt);
                    ShowBeam(beams++, player.transform.position
                        + Vector3.up * 1f,
                        raider.transform.position + Vector3.up * 1f,
                        new Color(1f, 0.15f, 0.25f));
                    drained++;
                }
            }
            return beams;
        }

        private static void DrainOne(VehicleHealth enemy,
            VehicleHealth playerHealth, float amount)
        {
            enemy.ApplyDamageFromPlayer(amount);
            float before = playerHealth.Health;
            playerHealth.Heal(amount);
            float overflow = amount - (playerHealth.Health - before);
            if (overflow > 0f)
            {
                playerHealth.AddShield(overflow);
            }
        }


        // ---------- plasma clouds + gamma radiation ----------
        // Build #415 (Jesse 2026-12-19): plasma clouds in EVERY
        // space area, GoF2-style — invisible without a Spectral
        // Filter; any filter reveals them; an Ion Lambda
        // detonated in the gas ionizes it and a PE turret
        // mines it into cargo (build #416). The gamma radiation
        // zone exists only in the Ginoya system and is never
        // drawn (build #417, Jesse — it was a giant green sphere
        // in ~1/3 of space areas); Gamma Shield I/II block
        // 40%/60% (GoF2 values). Cloud count/yield/rate and
        // radiation DPS are Groundfire choices (flagged).

        private class PlasmaCloud
        {
            public GameObject Root;
            public Vector3 Pos;
            public float Yield;
            public float MaxYield;
            public float Respawn;
            public float Ionized; // s left mineable (Lambda)
            public Color Tint;
            public CommodityId Commodity;
            public string Name;
        }

        // Build #416 gas mining (Jesse): Lambda detonation
        // ionizes a cloud for this long; PE turret rates by
        // tier. Groundfire choices (GoF2 publishes neither).
        public const float PlasmaIonizedSeconds = 90f;
        public const float PlasmaCloudRadius = 170f;
        private LineRenderer miningBeam;
        private float miningHintTimer;

        private readonly List<PlasmaCloud> plasmaClouds =
            new List<PlasmaCloud>();
        private Vector3 gammaZonePos;
        private bool gammaZonePresent;
        private WorldId hazardWorld;
        private bool hazardsBuilt;
        private bool wasInSpace;
        private bool inGammaZone;
        private bool ginoyaWarned;
        private float collectAccum;
        private float cargoFullToastTimer;

        private static readonly List<Vector3> radarContacts =
            new List<Vector3>();

        /// <summary>Live plasma-cloud positions for the Omega
        /// radar plot (RadarScope.CollectSpace).</summary>
        public static List<Vector3> PlasmaRadarContacts()
        {
            radarContacts.Clear();
            if (instance != null)
            {
                for (int i = 0; i < instance.plasmaClouds.Count; i++)
                {
                    PlasmaCloud cloud = instance.plasmaClouds[i];
                    if (cloud.Yield > 0f)
                    {
                        radarContacts.Add(cloud.Pos);
                    }
                }
            }
            return radarContacts;
        }

        /// <summary>True when a live plasma cloud centre is
        /// within PlasmaCloudRadius + extra of pos — the Ion
        /// Lambda cloud fuse (Missile.Update).</summary>
        public static bool PlasmaCloudWithin(Vector3 pos,
            float extra)
        {
            if (instance == null)
            {
                return false;
            }
            float r = PlasmaCloudRadius + Mathf.Max(0f, extra);
            for (int i = 0; i < instance.plasmaClouds.Count; i++)
            {
                PlasmaCloud cloud = instance.plasmaClouds[i];
                if (cloud.Yield > 0f && Vector3.Distance(
                        pos, cloud.Pos) < r)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Segment-vs-cloud entry test for the Ion
        /// Lambda fuse (Missile.Update): true when the segment
        /// from->to enters a live plasma cloud, with entry set
        /// to the point where it crosses into the gas (from
        /// itself when already inside), so the missile
        /// auto-detonates IN the cloud, never short of it or
        /// past it.</summary>
        public static bool PlasmaCloudEntry(Vector3 from,
            Vector3 to, out Vector3 entry)
        {
            entry = from;
            if (instance == null)
            {
                return false;
            }
            Vector3 seg = to - from;
            float segLenSq = seg.sqrMagnitude;
            float bestT = float.MaxValue;
            for (int i = 0; i < instance.plasmaClouds.Count; i++)
            {
                PlasmaCloud cloud = instance.plasmaClouds[i];
                if (cloud.Yield <= 0f)
                {
                    continue;
                }
                Vector3 rel = from - cloud.Pos;
                float c = rel.sqrMagnitude
                    - PlasmaCloudRadius * PlasmaCloudRadius;
                if (c <= 0f)
                {
                    entry = from;
                    return true;
                }
                if (segLenSq <= 0.0001f)
                {
                    continue;
                }
                float b = 2f * Vector3.Dot(seg, rel);
                float disc = b * b - 4f * segLenSq * c;
                if (disc < 0f)
                {
                    continue;
                }
                float t = (-b - Mathf.Sqrt(disc)) / (2f * segLenSq);
                if (t >= 0f && t <= 1f && t < bestT)
                {
                    bestT = t;
                }
            }
            if (bestT == float.MaxValue)
            {
                return false;
            }
            entry = from + seg * bestT;
            return true;
        }

        /// <summary>An Ion Lambda detonated at pos: ionize
        /// the cloud it went off in (GoF2 gas mining) so a
        /// fitted PE turret can mine it. Returns true when a
        /// cloud was ionized.</summary>
        public static bool IonLambdaDetonatedAt(Vector3 pos)
        {
            if (instance == null)
            {
                return false;
            }
            PlasmaCloud best = null;
            // +1 m: a fuse detonation sits exactly ON the
            // 170 m entry boundary and must still count.
            float bestDist = PlasmaCloudRadius + 1f;
            for (int i = 0; i < instance.plasmaClouds.Count; i++)
            {
                PlasmaCloud cloud = instance.plasmaClouds[i];
                if (cloud.Yield <= 0f)
                {
                    continue;
                }
                float d = Vector3.Distance(pos, cloud.Pos);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = cloud;
                }
            }
            if (best == null)
            {
                return false;
            }
            best.Ionized = PlasmaIonizedSeconds;
            Toast(best.Name + " cloud ionized — "
                + "PE turret mining for "
                + Mathf.RoundToInt(PlasmaIonizedSeconds)
                + " s.");
            return true;
        }

        /// <summary>Fitted PE gas-mining turret (either slot)
        /// and its collection rate, or null / 0.</summary>
        private static WeaponDef FittedPeTurret(out float rate)
        {
            rate = 0f;
            string key = WeaponLoadoutStore.KeyForCurrentVehicle();
            WeaponDef best = null;
            int turretCap = System.Math.Max(
                VehicleSlots.ForKey(key).Turret,
                WeaponLoadoutStore.FittedTurretCount(key));
            for (int slot = 1; slot <= turretCap; slot++)
            {
                WeaponDef def =
                    WeaponLoadoutStore.FittedTurret(key, slot);
                if (def == null)
                {
                    continue;
                }
                float r = def.Id == "gof2_200" ? 3f
                    : def.Id == "gof2_199" ? 2f
                    : def.Id == "gof2_198" ? 1f : 0f;
                if (r > rate)
                {
                    rate = r;
                    best = def;
                }
            }
            return best;
        }

        /// <summary>Build #417 (Jesse): true while Ginoya
        /// supernova radiation is damaging the player — in
        /// Ginoya space with NO Gamma Shield I/II fitted (a
        /// fitted Gamma Shield fully protects from the
        /// supernova). VehicleHealth hull regen reads this
        /// too, so no repair source out-heals the drain.</summary>
        // v672 (Jesse 2027-01-01): radiation stops once
        // you leave the Supernova system - he still took
        // supernova damage at the Void Boss station.
        // CurrentWorld alone can lag a Khador/gate jump,
        // so also require the ship to physically be in a
        // Ginoya space zone (within 6,000 m of a Ginoya
        // station, render space; worlds sit 20,000 m
        // apart, so no other system can pass this).
        public static bool InSupernovaSystemNow()
        {
            if (!JumpGateSystem.IsInSpace
                || !Gof2Data.IsGinoyaWorld(GameManager.CurrentWorld))
            {
                return false;
            }
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null)
            {
                return false;
            }
            Vector3 shipPos = gm.PlayerVehicle.transform.position;
            WorldId[] ginoya = new WorldId[]
            {
                WorldId.Naneroh, WorldId.Valpatro, WorldId.Luur,
                WorldId.VarLupra, WorldId.Tadram,
            };
            for (int i = 0; i < ginoya.Length; i++)
            {
                if ((shipPos - JumpGateSystem.StationPositionFor(ginoya[i]))
                    .sqrMagnitude < 6000f * 6000f)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool SupernovaRadiationDamagingNow()
        {
            return InSupernovaSystemNow()
                && EquipmentEffects.GammaBlockPct() <= 0f;
        }

        private void TickHazards(VehicleController player,
            VehicleHealth health, float dt)
        {
            if (!JumpGateSystem.IsInSpace)
            {
                if (wasInSpace)
                {
                    HideHazards();
                }
                wasInSpace = false;
                inGammaZone = false;
                ginoyaWarned = false;
                ClearSupernovaNotice();
                return;
            }
            if (!hazardsBuilt || !wasInSpace
                || hazardWorld != GameManager.CurrentWorld)
            {
                BuildHazards(player.transform.position);
            }
            wasInSpace = true;
            int tier = EquipmentEffects.SpectralTier();
            Vector3 shipPos = player.transform.position;
            for (int i = 0; i < plasmaClouds.Count; i++)
            {
                PlasmaCloud cloud = plasmaClouds[i];
                if (cloud.Yield <= 0f)
                {
                    cloud.Respawn -= dt;
                    if (cloud.Respawn <= 0f)
                    {
                        cloud.Yield = cloud.MaxYield;
                    }
                }
                if (cloud.Ionized > 0f)
                {
                    cloud.Ionized -= dt;
                }
                bool visible = tier > 0 && cloud.Yield > 0f;
                if (cloud.Root != null)
                {
                    cloud.Root.SetActive(visible);
                    if (visible)
                    {
                        float frac = cloud.Yield / cloud.MaxYield;
                        float pulse = 1f + 0.08f * Mathf.Sin(
                            Time.time * 1.7f + i * 1.3f);
                        cloud.Root.transform.localScale =
                            Vector3.one * (0.45f + 0.55f * frac)
                            * pulse;
                    }
                }
            }
            TickGasMining(player, tier, shipPos, dt);
            // Gamma radiation zone (Ginoya only, never drawn —
            // build #417, Jesse). Toast + HUD warning below are
            // how the user knows they are in it.
            bool inside = gammaZonePresent
                && InSupernovaSystemNow()
                && Vector3.Distance(shipPos, gammaZonePos) < 350f;
            float gammaRate = 0f;
            float gammaBlock = EquipmentEffects.GammaBlockPct();
            if (inside)
            {
                if (!inGammaZone)
                {
                    Toast(gammaBlock > 0f
                        ? "GAMMA RADIATION — Gamma Shield blocking "
                            + Mathf.RoundToInt(gammaBlock) + "%."
                        : "GAMMA RADIATION — shield, armour and "
                            + "hull taking damage! A Gamma Shield "
                            + "would block part of it.");
                }
                gammaRate = 6f * (1f - gammaBlock / 100f);
                health.ApplyDamage(gammaRate * dt);
            }
            inGammaZone = inside;
            // Ginoya supernova sun (Jesse 2026-12-19, video):
            // in Ginoya space (Naneroh / Valpatro / Luur /
            // Var Lupra / Tadram) the supernova's radiation
            // takes hit points from the shield, then the
            // armour, then the hull — ApplyDamage, the one
            // combat order (it was ApplyDamageToHull, which
            // bypassed both pools). Only with NO Gamma Shield
            // I/II fitted: a fitted Gamma Shield fully
            // protects from the supernova. 2 HP/s is a
            // Groundfire rate (flagged).
            float supernovaRate = 0f;
            if (InSupernovaSystemNow())
            {
                if (!ginoyaWarned)
                {
                    ginoyaWarned = true;
                    Toast(gammaBlock > 0f
                        ? "SUPERNOVA RADIATION — your Gamma "
                            + "Shield is protecting you from "
                            + "the Ginoya sun."
                        : "SUPERNOVA RADIATION — the Ginoya sun "
                            + "is draining your shield, armour "
                            + "and hull! Fit a Gamma Shield "
                            + "for protection.");
                }
                if (gammaBlock <= 0f)
                {
                    supernovaRate = 2f;
                    health.ApplyDamage(supernovaRate * dt);
                }
            }
            else
            {
                ginoyaWarned = false;
                // Ginoya only (Jesse): a supernova toast raised
                // in Ginoya never lingers into another system.
                if (HUD.IsCreated && HUD.Instance != null)
                {
                    HUD.Instance.ClearToastContaining(
                        "SUPERNOVA RADIATION");
                }
            }
            // Build #416 (Jesse): persistent top text while
            // radiation damage is being taken — shown for
            // exactly as long as either source is hurting the
            // ship, with the rate after any Gamma Shield block.
            float radiationRate = gammaRate + supernovaRate;
            if (radiationRate > 0f)
            {
                string source = gammaRate > 0f && supernovaRate > 0f
                    ? "RADIATION DAMAGE (GAMMA + SUPERNOVA)"
                    : supernovaRate > 0f
                        ? "SUPERNOVA RADIATION DAMAGE"
                        : "RADIATION DAMAGE";
                SetRadiationHud(source + " — taking "
                    + radiationRate.ToString("0.0") + " HP/s"
                    + (gammaBlock > 0f
                        ? " (Gamma Shield blocking "
                            + Mathf.RoundToInt(gammaBlock) + "%)"
                        : ""));
            }
            else
            {
                SetRadiationHud(null);
            }
        }

        // Build #417 (Jesse): the supernova radiation notice
        // is Ginoya only — in Ginoya space, nowhere else.
        // One gate for the entry toast and the top HUD line.
        private static bool SupernovaNoticeAllowed()
        {
            return InSupernovaSystemNow();
        }

        private static void SetRadiationHud(string status)
        {
            if (status != null
                && status.IndexOf("SUPERNOVA",
                    System.StringComparison.Ordinal) >= 0
                && !SupernovaNoticeAllowed())
            {
                status = null;
            }
            if (HUD.IsCreated && HUD.Instance != null)
            {
                HUD.Instance.SetRadiationStatus(status);
            }
        }

        private static void ClearSupernovaNotice()
        {
            SetRadiationHud(null);
            if (HUD.IsCreated && HUD.Instance != null)
            {
                HUD.Instance.ClearToastContaining(
                    "SUPERNOVA RADIATION");
            }
        }

        /// <summary>GoF2 gas mining (Jesse 2026-12-19):
        /// Spectral Filter reveals the cloud, an Ion Lambda
        /// detonated in it ionizes the gas, and a fitted PE
        /// turret mines it at range with a beam. Guidance
        /// toasts name the missing piece near a cloud.</summary>
        private void TickGasMining(VehicleController player,
            int tier, Vector3 shipPos, float dt)
        {
            miningHintTimer -= dt;
            float rate;
            WeaponDef pe = FittedPeTurret(out rate);
            PlasmaCloud nearest = null;
            float nearestDist = float.MaxValue;
            PlasmaCloud mineable = null;
            float mineableDist = float.MaxValue;
            for (int i = 0; i < plasmaClouds.Count; i++)
            {
                PlasmaCloud cloud = plasmaClouds[i];
                if (cloud.Yield <= 0f)
                {
                    continue;
                }
                float d = Vector3.Distance(shipPos, cloud.Pos);
                if (d < nearestDist)
                {
                    nearestDist = d;
                    nearest = cloud;
                }
                if (cloud.Ionized > 0f && d < mineableDist)
                {
                    mineableDist = d;
                    mineable = cloud;
                }
            }
            bool mining = tier > 0 && pe != null
                && mineable != null
                && mineableDist <= pe.Range;
            if (mining)
            {
                ShowMiningBeam(shipPos, mineable.Pos,
                    mineable.Tint);
                CollectPlasma(mineable, dt, rate);
                return;
            }
            HideMiningBeam();
            if (nearest != null && nearestDist < 500f
                && miningHintTimer <= 0f)
            {
                miningHintTimer = 12f;
                if (tier <= 0)
                {
                    Toast("Plasma gas nearby — fit a Spectral "
                        + "Filter to see it, a PE turret to "
                        + "mine it.");
                }
                else if (pe == null)
                {
                    Toast(nearest.Name + " cloud — fit a PE "
                        + "gas-mining turret, then detonate an "
                        + "Ion Lambda in the gas.");
                }
                else if (nearest.Ionized <= 0f)
                {
                    Toast(nearest.Name + " cloud — launch an "
                        + "Ion Lambda into the gas and press "
                        + "DETONATE inside it to ionize it, "
                        + "then the PE turret mines it.");
                }
                else
                {
                    Toast(nearest.Name + " cloud ionized — "
                        + "close to PE turret range to mine.");
                }
            }
        }

        private void ShowMiningBeam(Vector3 from, Vector3 to,
            Color tint)
        {
            if (miningBeam == null)
            {
                GameObject go = new GameObject("GasMiningBeam");
                go.transform.SetParent(transform, false);
                miningBeam = go.AddComponent<LineRenderer>();
                miningBeam.positionCount = 2;
                miningBeam.useWorldSpace = true;
                miningBeam.startWidth = 0.35f;
                miningBeam.endWidth = 1.2f;
                Shader shader = RaiderAI.FindEffectShader();
                if (shader != null)
                {
                    miningBeam.material = new Material(shader);
                }
            }
            miningBeam.enabled = true;
            if (miningBeam.material != null)
            {
                Color c = tint;
                c.a = 1f;
                RaiderAI.SetFlatColor(miningBeam.material, c);
            }
            miningBeam.SetPosition(0, from);
            miningBeam.SetPosition(1, to);
        }

        private void HideMiningBeam()
        {
            if (miningBeam != null)
            {
                miningBeam.enabled = false;
            }
        }

        private void CollectPlasma(PlasmaCloud cloud, float dt,
            float rate)
        {
            collectAccum += dt * rate; // PE tier t/s
            cargoFullToastTimer -= dt;
            while (collectAccum >= 1f && cloud.Yield >= 1f)
            {
                EconomyManager economy = EconomyManager.Instance;
                int free = economy != null ? Mathf.Max(0,
                    economy.CargoCapacity - economy.CargoUsed) : 0;
                if (free <= 0 || economy == null)
                {
                    if (cargoFullToastTimer <= 0f)
                    {
                        cargoFullToastTimer = 6f;
                        // Build #469: truly full here (no
                        // free ton) — still give the numbers.
                        Toast("Cargo full (" + (economy != null
                                ? economy.CargoUsed : 0)
                            + "/" + (economy != null
                                ? economy.CargoCapacity : 0)
                            + " t, 0 t free) — " + cloud.Name
                            + " plasma left uncollected ("
                            + Mathf.RoundToInt(cloud.Yield)
                            + " t in cloud).");
                    }
                    collectAccum = 0f;
                    return;
                }
                // Build #470: only drain the cloud for a ton
                // that actually landed in cargo.
                if (economy.AddCargo(cloud.Commodity, 1) <= 0)
                {
                    collectAccum = 0f;
                    return;
                }
                cloud.Yield -= 1f;
                collectAccum -= 1f;
                Toast("Collecting " + cloud.Name + " +1 t ("
                    + Mathf.RoundToInt(cloud.Yield)
                    + " t left in cloud).");
                if (cloud.Yield < 1f)
                {
                    cloud.Yield = 0f;
                    cloud.Respawn = 180f;
                    cloud.Ionized = 0f;
                    Toast(cloud.Name + " cloud depleted.");
                }
            }
        }

        private void BuildHazards(Vector3 anchor)
        {
            for (int i = 0; i < plasmaClouds.Count; i++)
            {
                if (plasmaClouds[i].Root != null)
                {
                    Destroy(plasmaClouds[i].Root);
                }
            }
            plasmaClouds.Clear();
            hazardWorld = GameManager.CurrentWorld;
            hazardsBuilt = true;
            // Deterministic per world: same layout every visit
            // to this space area, anchored around the entry
            // point so clouds are always reachable.
            System.Random rng = new System.Random(
                (int)hazardWorld * 7919 + 415);
            CommodityId[] kinds = new CommodityId[]
            {
                CommodityId.BluePlasma, CommodityId.PurplePlasma,
                CommodityId.GreenPlasma, CommodityId.RedPlasma,
                CommodityId.ChromoPlasma,
            };
            string[] names = new string[]
            {
                "Blue Plasma", "Purple Plasma", "Green Plasma",
                "Red Plasma", "Chromo Plasma",
            };
            Color[] colors = new Color[]
            {
                new Color(0.25f, 0.55f, 1f, 0.18f),
                new Color(0.65f, 0.30f, 1f, 0.18f),
                new Color(0.25f, 1f, 0.45f, 0.18f),
                new Color(1f, 0.30f, 0.25f, 0.18f),
                new Color(0.45f, 0.95f, 0.95f, 0.18f),
            };
            int kindIndex = rng.Next(kinds.Length);
            // PlasmaCloudSpread416 (Jesse 2026-12-19): clouds
            // further spread apart — one per 60-degree sector
            // (jitter +-10 deg, neighbours always >=40 deg
            // apart), radius bands 1100/1900/2700 m + jitter,
            // so no two clouds are ever closer than ~750 m
            // and the field spans ~3100 m from entry.
            float sectorBase = (float)(rng.NextDouble()
                * System.Math.PI * 2.0);
            float[] radiusBands = new float[]
                { 1100f, 1900f, 2700f };
            for (int i = 0; i < 6; i++)
            {
                float angle = sectorBase
                    + i * (float)(System.Math.PI / 3.0)
                    + ((float)rng.NextDouble() - 0.5f)
                        * 0.35f; // +-10 deg
                float radius = radiusBands[i % 3]
                    + (float)rng.NextDouble() * 400f;
                Vector3 pos = anchor + new Vector3(
                    Mathf.Cos(angle) * radius,
                    (float)rng.NextDouble() * 480f - 160f,
                    Mathf.Sin(angle) * radius);
                GameObject root = new GameObject("PlasmaCloud");
                root.transform.SetParent(transform, false);
                root.transform.position = pos;
                for (int j = 0; j < 5; j++)
                {
                    GameObject puff = GameObject.CreatePrimitive(
                        PrimitiveType.Sphere);
                    puff.name = "PlasmaPuff";
                    Object.Destroy(puff.GetComponent<Collider>());
                    puff.transform.SetParent(root.transform, false);
                    puff.transform.localPosition = new Vector3(
                        (float)rng.NextDouble() * 140f - 70f,
                        (float)rng.NextDouble() * 72f - 36f,
                        (float)rng.NextDouble() * 140f - 70f);
                    float size = 70f
                        + (float)rng.NextDouble() * 70f;
                    puff.transform.localScale =
                        Vector3.one * size;
                    // Translucent gas (Jesse 2026-12-19): a
                    // plain URP Unlit material is opaque, so
                    // the old 0.40 alpha was ignored and puffs
                    // were solid spheres. Transparent-surface
                    // material, alpha ~0.10-0.22 per puff.
                    Color puffColor = colors[kindIndex];
                    puffColor.a *= 0.55f
                        + (float)rng.NextDouble() * 0.65f;
                    MeshRenderer puffRenderer =
                        puff.GetComponent<MeshRenderer>();
                    puffRenderer.sharedMaterial =
                        JumpGateSystem.MakeTransparentUnlit(
                            puffColor);
                    puffRenderer.shadowCastingMode =
                        UnityEngine.Rendering
                            .ShadowCastingMode.Off;
                    puffRenderer.receiveShadows = false;
                }
                root.SetActive(false);
                plasmaClouds.Add(new PlasmaCloud
                {
                    Root = root,
                    Pos = pos,
                    Yield = 30f,
                    MaxYield = 30f,
                    Tint = colors[kindIndex],
                    Commodity = kinds[kindIndex],
                    Name = names[kindIndex],
                });
            }
            // Gamma zone ONLY in the Ginoya system (build #417,
            // Jesse), well clear of the entry point, and never
            // drawn — no sphere object is created at all.
            gammaZonePresent =
                Gof2Data.IsGinoyaWorld(hazardWorld);
            if (gammaZonePresent)
            {
                float angle = (float)(rng.NextDouble()
                    * System.Math.PI * 2.0);
                gammaZonePos = anchor + new Vector3(
                    Mathf.Cos(angle) * 1000f, 40f,
                    Mathf.Sin(angle) * 1000f);
            }
        }

        private void HideHazards()
        {
            for (int i = 0; i < plasmaClouds.Count; i++)
            {
                if (plasmaClouds[i].Root != null)
                {
                    plasmaClouds[i].Root.SetActive(false);
                }
            }
        }

        // ---------- beams ----------

        private void ShowBeam(int index, Vector3 from, Vector3 to,
            Color color)
        {
            while (beamPool.Count <= index)
            {
                GameObject go = new GameObject("EquipmentBeam");
                go.transform.SetParent(transform, false);
                LineRenderer line = go.AddComponent<LineRenderer>();
                line.positionCount = 2;
                line.useWorldSpace = true;
                line.startWidth = 0.18f;
                line.endWidth = 0.18f;
                Shader shader = RaiderAI.FindEffectShader();
                if (shader != null)
                {
                    line.material = new Material(shader);
                }
                beamPool.Add(line);
            }
            LineRenderer beam = beamPool[index];
            beam.enabled = true;
            if (beam.material != null)
            {
                RaiderAI.SetFlatColor(beam.material, color);
            }
            beam.SetPosition(0, from);
            beam.SetPosition(1, to);
        }

        private void HideBeams(int fromIndex)
        {
            for (int i = fromIndex; i < beamPool.Count; i++)
            {
                if (beamPool[i] != null)
                {
                    beamPool[i].enabled = false;
                }
            }
        }

        // ---------- EMP / Ion sparks ----------

        private void RefreshSparks()
        {
            HashSet<Transform> disabled = new HashSet<Transform>();
            List<NpcAI> npcs = NpcSpawner.GetAllLiveNpcs();
            for (int i = 0; i < npcs.Count; i++)
            {
                if (npcs[i] != null && npcs[i].EmpDisabledRemaining > 0f
                    && npcs[i].CurrentState != NpcState.Dead)
                {
                    disabled.Add(npcs[i].transform);
                }
            }
            if (RaiderSpawner.Instance != null)
            {
                List<RaiderAI> raiders =
                    RaiderSpawner.Instance.GetLiveRaiders();
                for (int i = 0; i < raiders.Count; i++)
                {
                    if (raiders[i] != null
                        && raiders[i].EmpDisabledRemaining > 0f
                        && raiders[i].CurrentState != RaiderState.Dead)
                    {
                        disabled.Add(raiders[i].transform);
                    }
                }
            }
            sparkKeys.Clear();
            sparkKeys.AddRange(sparks.Keys);
            for (int i = 0; i < sparkKeys.Count; i++)
            {
                Transform key = sparkKeys[i];
                if (key == null || !disabled.Contains(key))
                {
                    if (sparks[key] != null)
                    {
                        Destroy(sparks[key]);
                    }
                    sparks.Remove(key);
                }
            }
            foreach (Transform target in disabled)
            {
                if (!sparks.ContainsKey(target))
                {
                    sparks[target] = BuildSparks(target);
                }
            }
        }

        private GameObject BuildSparks(Transform target)
        {
            GameObject root = new GameObject("EmpSparks");
            root.transform.SetParent(target, false);
            Shader shader = RaiderAI.FindEffectShader();
            for (int i = 0; i < 6; i++)
            {
                GameObject go = new GameObject("Spark");
                go.transform.SetParent(root.transform, false);
                LineRenderer line = go.AddComponent<LineRenderer>();
                line.positionCount = 3;
                line.useWorldSpace = false;
                line.startWidth = 0.09f;
                line.endWidth = 0.03f;
                if (shader != null)
                {
                    Material mat = new Material(shader);
                    RaiderAI.SetFlatColor(mat,
                        new Color(0.55f, 0.85f, 1f));
                    line.material = mat;
                }
            }
            return root;
        }

        private void UpdateSparks()
        {
            foreach (KeyValuePair<Transform, GameObject> pair in sparks)
            {
                if (pair.Value == null)
                {
                    continue;
                }
                LineRenderer[] lines =
                    pair.Value.GetComponentsInChildren<LineRenderer>();
                for (int i = 0; i < lines.Length; i++)
                {
                    Vector3 a = Random.insideUnitSphere * 2.2f
                        + Vector3.up * 1f;
                    Vector3 b = Random.insideUnitSphere * 2.2f
                        + Vector3.up * 1f;
                    lines[i].SetPosition(0, a);
                    lines[i].SetPosition(1, (a + b) * 0.5f
                        + Random.insideUnitSphere * 0.8f);
                    lines[i].SetPosition(2, b);
                }
            }
        }

        /// <summary>EMP/Ion hit: disable the vehicle for
        /// 30 s (Jesse) — frozen, sparks (RefreshSparks).</summary>
        public static void ApplyEmpDisable(GameObject vehicle)
        {
            if (vehicle == null)
            {
                return;
            }
            NpcAI npc = vehicle.GetComponentInParent<NpcAI>();
            if (npc != null)
            {
                npc.ApplyEmpParalyze(EmpDisableSeconds);
                return;
            }
            RaiderAI raider =
                vehicle.GetComponentInParent<RaiderAI>();
            if (raider != null)
            {
                raider.ApplyEmpDisable(EmpDisableSeconds);
            }
        }

        private static void Toast(string message)
        {
            // Ginoya only (Jesse): no supernova notice outside
            // Ginoya space, whoever raises it.
            if (message != null
                && message.IndexOf("SUPERNOVA",
                    System.StringComparison.Ordinal) >= 0
                && !SupernovaNoticeAllowed())
            {
                return;
            }
            if (HUD.IsCreated && HUD.Instance != null)
            {
                HUD.Instance.ShowMessage(message, 4f);
            }
        }
    }
}
