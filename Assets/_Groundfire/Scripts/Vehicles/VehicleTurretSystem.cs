using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Auto-turret system (2026-11-29, Jesse: "add a turret to the
    /// starting car. And make every vehicle able to use up to two
    /// turrets. Whatever the user decides"). Attached by
    /// VehicleBuilder only to the PLAYER vehicle
    /// (AttachCommonComponents, isPlayer = true); NPC/raider builds
    /// never get one.
    ///
    /// SLOTS: every vehicle has exactly 2 turret slots
    /// (HardpointSet.TurretMounts, always length 2); the user equips
    /// 0, 1 or 2 via the garage Weapons tab, bought from the GoF2
    /// catalogue (WeaponCatalogue, role Turret). Fitted/owned state
    /// lives in WeaponLoadoutStore and persists in the save. The
    /// Batmobile ships with slot 1 EQUIPPED (Hammerhead D1 on the
    /// canopy peak); slot 2 empty. Every other vehicle starts with
    /// both slots empty.
    ///
    /// BEHAVIOUR (numbers): each equipped turret auto-targets the
    /// NEAREST live hostile within its FITTED turret's GoF2 range
    /// (3800 m for the stock Hammerhead D1 — TurretRangeFor; 3000 m,
    /// the GoF2 lock-on range, only when nothing is fitted or the
    /// fitted turret is a PE collector) — NPCs (NpcSpawner) AND the
    /// (RaiderSpawner, RaiderAI: hostile from spawn, the
    /// population a driving player actually meets) — and fires
    /// automatically at its fitted weapon's rate
    /// (GoF2 loading speed → fire rate, see WeaponCatalogue). Damage
    /// is the fitted weapon's GoF2 damage, dealt through
    /// VehicleHealth.ApplyDamage — so the NPC rules see a turret
    /// hit exactly like a gun hit: it counts toward the 3-hit
    /// provoke rule and the police trigger. RaiderAI raiders take
    /// the same damage through VehicleHealth.ApplyDamage (their AI
    /// polls the health delta, exactly as for a gun hit).
    ///
    /// TARGETING RULE (deviation, recorded): turrets fire ONLY at
    /// HOSTILE or POLICE NPCs — never at neutrals. The brief says
    /// "auto-targets the nearest NPC", but an always-on turret
    /// shooting neutral traffic would provoke it (3-hit rule) and
    /// summon the police every time a neutral drove within range of
    /// the starter car — the default-equipped Batmobile turret
    /// would grief the player from the first drive. GoF2 turrets
    /// likewise only engage enemies. Flip the one flag below
    /// (TargetNeutrals) to change it; missiles/guns still hit any
    /// NPC on the player's explicit aim. Turrets NEVER follow the
    /// player's NPC lock (2026-11-30, Jesse: "don't have the
    /// turrets auto lock, keep them firing at nearby targets") —
    /// the lock is for the gun's aim assist and the missiles only.
    ///
    /// Build #206 (2026-12-07, Jesse: two separate auto-target
    /// toggles) supersedes the never-follow-the-lock rule, gated
    /// by the toggles (AutoTargetSettings, Options): with AUTO
    /// TARGET — DESTINATION on, the locked NPC joins the scan as
    /// a candidate and nearest wins across kinds, so a hostile
    /// on top of the ship still beats a distant lock
    /// (self-defence is never switched off by the toggle). With
    /// AUTO TARGET — MINING ASTEROIDS on, the nearest intact rock
    /// in the crosshairs (15° arc, same as the gun's aim assist)
    /// joins the scan the same way — nearest wins, so a rock dead
    /// ahead beats a hostile 3 km away and a hostile on top of
    /// the ship beats a rock 500 m out; rocks being drilled are
    /// skipped (#190). A gate / station lock is never followed
    /// (nothing to damage there). Both toggles OFF is exactly the
    /// behaviour above (hostile NPCs only, lock ignored). Build
    /// #299 (2026-12-08, Jesse: turret only fires at hostiles):
    /// the locked NPC joins ONLY when hostile or police (or any
    /// NPC when TargetNeutrals is on) — a locked neutral is
    /// never a turret target, because shooting it provoked it
    /// (3-hit rule) and started multi-ship firefights.
    /// Turrets already auto-fire at whatever they acquire — that
    /// is their design, not something #206 adds; the toggles only
    /// change WHAT they acquire.
    ///
    /// VISUALS (build #155, 2026-12-05, Jesse: "get rid of the coded
    /// turret meshes"): an equipped turret shows its own source-game
    /// mesh + texture (TurretModelCatalogue — GoF2 turret models
    /// converted from the v1.1.4 IPA; base mesh on the head, gun
    /// mesh on a yaw pivot at the base top, muzzle tip at the real
    /// barrel tip). The coded base + barrel cylinders survive ONLY
    /// as the fallback for a turret with no model, or a mesh that
    /// fails to load. Tracer + muzzle flash per shot (same URP
    /// Unlit pattern as VehicleWeapon). The turret rebuilds when
    /// WeaponLoadoutStore.Version changes (buy/fit/unequip, or a
    /// vehicle switch), so the garage and the live vehicle can
    /// never disagree about what is fitted.
    /// </summary>
    public class VehicleTurretSystem : MonoBehaviour
    {
        /// <summary>Engagement range when no fitted turret def is
        /// found, or the fitted turret is a PE plasma collector
        /// (its catalogue range is a collection range, not a gun
        /// range — see TurretRangeFor): the GoF2 lock-on range
        /// (3000 m). Each turret otherwise engages at its FITTED
        /// turret's own GoF2 range (2026-11-30, Jesse: all ranges
        /// to GoF2 defaults) — Hammerhead D1 3800, D2A2 5500,
        /// L'ksaar 6600, Berger AGT 20mm 4400, Skuld AT XR 5500,
        /// HH-AT Archimedes 6600, Matador TS 6600 (WeaponCatalogue,
        /// GoF2 wiki values cross-checked against items_42 by
        /// range = fid13 x 250 km/h x fid12 / 3600). Player turrets
        /// therefore reach LONGER than 3000 m — 3800 m for the
        /// stock Hammerhead D1 — because that is the weapon's real
        /// GoF2 range, not a buff. NPCs spawn 150 m away, so a
        /// turret engages as soon as a hostile exists.</summary>
        public const float TurretRange = 3000f;

        /// <summary>Build #417 (Jesse: "Turret fire max
        /// 100m"): hard cap on turret engagement range,
        /// whatever the fitted turret's GoF2 range says. Every
        /// target kind (locked NPC, hostiles, raiders, Kaamo
        /// outposts, mining asteroids) goes through
        /// TurretRangeFor, so this one cap covers all turret
        /// fire. Catalogue ranges stay as the GoF2 data.</summary>
        public const float TurretFireMaxRange = 100f;

        // 2026-12-02 (Jesse): turret fire is only audible near the
        // player. NPC turrets fight NPCs out to 6600 m, and the old
        // flat-volume shot sounded exactly as loud from 6 km away
        // as the player's own turrets — incoming fire from too far
        // away. Full volume inside the 100 m player-fire cap, fading
        // linearly to silent at 500 m (the range Jesse named).
        private const float TurretAudibleFullRange = 100f;
        private const float TurretAudibleMaxRange = 500f;

        /// <summary>
        /// This turret's engagement range: the fitted turret's GoF2
        /// range (WeaponLoadoutStore.FittedTurret, same lookup
        /// RebuildTurrets uses), falling back to TurretRange (3000 m,
        /// the GoF2 lock-on range) when nothing is fitted, the def
        /// carries no range, or the fitted turret is a PE plasma
        /// collector (PE Proton / Ambipolar-5 / Fusion H2 — their
        /// catalogue ranges 4000/5000/6000 m are plasma-collection
        /// ranges, not gun ranges).
        /// </summary>
        private float TurretRangeFor(Turret turret)
        {
            if (turret != null && vehicleKey != null)
            {
                WeaponDef def = WeaponLoadoutStore.FittedTurret(vehicleKey, turret.Slot, turret.Env);
                if (def != null && def.Range > 0f && !IsPlasmaCollector(def))
                {
                    // Build #417 (Jesse): turret fire max 100 m.
                    return Mathf.Min(def.Range, TurretFireMaxRange);
                }
            }
            return Mathf.Min(TurretRange, TurretFireMaxRange);
        }

        private static bool IsPlasmaCollector(WeaponDef def)
        {
            return def.Id == "gof2_198" || def.Id == "gof2_199" || def.Id == "gof2_200";
        }

        /// <summary>False: hostile + police only (see the class
        /// doc). True would let turrets provoke neutrals.</summary>
        public const bool TargetNeutrals = false;

        /// <summary>2026-12-01 (Jesse): TURRET on/off toggle — the
        /// player can silence the fitted turret(s) from the touch
        /// button (MobileControls) or the T key in the editor
        /// (InputProvider). Build #417 (Jesse): OFF on initial
        /// load — new game and loaded game both start with the
        /// auto turret off until the user taps TURRET
        /// (GameManager.StartNewGame / ApplySaveData reset it).
        /// Off: no acquire/track/fire at all (timers still
        /// tick so a tracer/flash never sticks, same as the hangar
        /// gate below). Session toggle, not persisted — same as
        /// AUTO FIRE. This system is attached only to the PLAYER
        /// vehicle (VehicleBuilder, isPlayer = true), so the toggle
        /// can never silence an NPC: NPCs never get one.</summary>
        public static bool TurretEnabled = false;

        private const float TracerLifetime = 0.08f;
        private const float FlashLifetime = 0.05f;
        // Build #417 (Jesse): three beams at a time — at most
        // this many turret tracers are active at once. Extra
        // ready turrets wait with cooldown untouched; the
        // update order rotates (turretCursor) so none starves.
        // No turret beams in the hangar: UpdateTurret already
        // gates acquire/track/fire on the garage being open.
        public const int MaxTurretBeamsAtOnce = 3;
        private int turretBeamBudget;
        private int turretCursor;

        /// <summary>Turret mounts (root-space hardpoints), set by
        /// VehicleBuilder. Always length 2.</summary>
        public Vector3[] TurretMounts { get; set; }

        private readonly List<Turret> turrets = new List<Turret>();
        private int seenLoadoutVersion = -1;
        private SlotEnvironment seenSlotEnv;
        private bool seenSlotEnvValid;
        private string vehicleKey;

        /// <summary>Build #467 (Jesse: all equipped turrets
        /// attached, set switch updates): the slot set whose
        /// fitted turrets are shown/fired — the set being
        /// edited while the hangar is open, else the active
        /// environment set. Rebuilds key off this changing,
        /// so flying sky->ground, diving, docking, or
        /// switching the hangar set chips swaps the attached
        /// turret heads to that set's fitted turrets.</summary>
        internal static SlotEnvironment EffectiveSlotEnv
        {
            get
            {
                GarageUI garage = GarageUI.Instance;
                if (garage != null && garage.IsOpen)
                {
                    return garage.SelectedSlotEnvironment;
                }
                return SlotEnvironments.Current;
            }
        }
        // Build #410 / v402 (Jesse: stealth should hide the
        // turrets too): the player controller, read for cloak
        // state. Heads are root children, so a cloak started
        // after they were built already fades/hides them via
        // its cached renderer list; this covers heads (re)built
        // while cloaked, which that cache never saw.
        private VehicleController cloakController;
        private bool turretsHiddenByCloak;

        private sealed class Turret
        {
            public int Slot;
            public SlotEnvironment Env;
            public Vector3 Mount;
            public string WeaponId;
            public GameObject Head;
            public Transform BarrelTip;
            public LineRenderer Tracer;
            public Material TracerMaterial;
            // Build #455 (Jesse): additive glow line behind the
            // turret tracer, styled per fitted turret weapon.
            public LineRenderer GlowTracer;
            public Material GlowMaterial;
            public Material FlashMaterial;
            public GameObject FlashQuad;
            public float CooldownTimer;
            public float TracerTimer;
            // Build #462: burst-train travel state.
            public Vector3 TracerFrom;
            public Vector3 TracerTo;
            public ShotStyle TracerStyle;
            public float TracerHold;
            public float FlashTimer;
            public Transform Target;
        }

        // Laser shots never linger (Jesse 2026-12-25):
        // disabling mid-shot would freeze a turret tracer
        // on screen in space (Update stops ticking it).
        private void OnDisable()
        {
            for (int i = 0; i < turrets.Count; i++)
            {
                turrets[i].TracerTimer = 0f;
                turrets[i].FlashTimer = 0f;
                if (turrets[i].Tracer != null)
                {
                    turrets[i].Tracer.enabled = false;
                }
                if (turrets[i].GlowTracer != null)
                {
                    turrets[i].GlowTracer.enabled = false;
                }
                if (turrets[i].FlashQuad != null)
                {
                    turrets[i].FlashQuad.SetActive(false);
                }
            }
        }

        private void Update()
        {
            string currentKey = WeaponLoadoutStore.KeyForCurrentVehicle();
            if (vehicleKey != currentKey)
            {
                vehicleKey = currentKey;
                seenLoadoutVersion = -1;
            }
            if (WeaponLoadoutStore.Version != seenLoadoutVersion
                || !seenSlotEnvValid
                || seenSlotEnv != EffectiveSlotEnv)
            {
                RebuildTurrets();
            }
            float dt = Time.deltaTime;
            UpdateCloakVisibility();
            // Build #417 (Jesse): three turret beams at a
            // time — tracers still up from earlier frames
            // count against this frame's budget.
            turretBeamBudget = MaxTurretBeamsAtOnce;
            for (int i = 0; i < turrets.Count; i++)
            {
                // Build #462: only continuous-beam turret
                // shots count against the beam budget; burst
                // trains travelling are not beams.
                if (turrets[i].TracerTimer > 0f
                    && turrets[i].TracerStyle.Kind
                        == ShotVisualKind.Beam)
                {
                    turretBeamBudget--;
                }
            }
            int start = turrets.Count > 0
                ? turretCursor % turrets.Count : 0;
            for (int n = 0; n < turrets.Count; n++)
            {
                UpdateTurret(turrets[(start + n) % turrets.Count],
                    dt);
            }
            turretCursor++;
        }

        /// <summary>Rebuilds the turret visuals from the live
        /// loadout (called when the store version changes, and once
        /// on first Update). Destroys the old turret children.</summary>
        private void RebuildTurrets()
        {
            seenLoadoutVersion = WeaponLoadoutStore.Version;
            seenSlotEnv = EffectiveSlotEnv;
            seenSlotEnvValid = true;
            for (int i = 0; i < turrets.Count; i++)
            {
                if (turrets[i].Head != null)
                {
                    Destroy(turrets[i].Head);
                }
                if (turrets[i].Tracer != null)
                {
                    Destroy(turrets[i].Tracer.gameObject);
                }
                if (turrets[i].FlashQuad != null)
                {
                    Destroy(turrets[i].FlashQuad);
                }
            }
            turrets.Clear();
            if (vehicleKey == null)
            {
                vehicleKey = WeaponLoadoutStore.KeyForCurrentVehicle();
            }
            // 2026-12-18 build #403 (Jesse: both turrets attached to
            // every ship when equipped): never give up on a short or
            // missing mount list — pad to exactly 2 from the hull
            // collider (roof front/rear), the same derivation mod
            // vehicles get. Every equipped slot then builds a head
            // parented to the vehicle root at its mount.
            {
                // Always normalise to the two proper mounts
                // (build #467): pads a short list, separates
                // duplicate spots, drops mounts past the
                // second — extras share mount 1/2 exactly.
                BoxCollider box = GetComponent<BoxCollider>();
                Vector3 centre = box != null ? box.center : new Vector3(0f, 1f, 0f);
                Vector3 size = box != null ? box.size : new Vector3(2f, 2f, 6f);
                TurretMounts = HardpointSet.PadTurretMounts(TurretMounts, centre, size);
            }
            // Build #416: per-vehicle turret count (boss: every
            // turret). Extra heads cycle the hull mounts with a
            // small offset so they do not stack invisibly.
            int turretCap = System.Math.Max(
                VehicleSlots.ForKey(vehicleKey, seenSlotEnv).Turret,
                WeaponLoadoutStore.FittedTurretCount(vehicleKey, seenSlotEnv));
            for (int slot = 0; slot < turretCap; slot++)
            {
                WeaponDef def = WeaponLoadoutStore.FittedTurret(vehicleKey, slot + 1, seenSlotEnv);
                if (def == null)
                {
                    continue; // Slot empty — nothing to build.
                }
                // Build #467 (Jesse): turret 3+ mounts in the
                // EXACT same spot as turret one or two
                // (alternating), meshes sharing the spot —
                // the old +0.12 m stacking offset is gone.
                Vector3 mount = HardpointSet.MountForTurretSlot(
                    TurretMounts, slot);
                Turret turret = BuildTurret(slot + 1, def, mount);
                if (turret != null)
                {
                    turret.Env = seenSlotEnv;
                }
                if (turret != null)
                {
                    turrets.Add(turret);
                }
            }
        }

        /// <summary>Build #410 / v402 (Jesse: stealth should
        /// hide the turrets too): both equipped heads follow
        /// the cloak. Fully cloaked -> head renderers off
        /// (covers heads rebuilt mid-cloak); cloak over ->
        /// restored. The fade phases are left to the cloak's
        /// own renderer fade, so turrets built before the tap
        /// dissolve and reform with the hull. Tracer/flash are
        /// untouched (transient, lifetime-gated as before).</summary>
        private void UpdateCloakVisibility()
        {
            if (cloakController == null)
            {
                cloakController = GetComponent<VehicleController>();
            }
            bool hide = cloakController != null
                && cloakController.CloakFullyHidden;
            bool restore = cloakController == null
                || (!cloakController.IsCloaked
                    && !cloakController.CloakFading);
            if (!hide && !restore)
            {
                return; // Fading: the cloak fade owns visibility.
            }
            if (hide == turretsHiddenByCloak)
            {
                return;
            }
            turretsHiddenByCloak = hide;
            for (int i = 0; i < turrets.Count; i++)
            {
                GameObject head = turrets[i].Head;
                if (head == null)
                {
                    continue;
                }
                Renderer[] renderers = head.GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < renderers.Length; r++)
                {
                    if (renderers[r] != null
                        && renderers[r].enabled == hide)
                    {
                        renderers[r].enabled = !hide;
                    }
                }
            }
        }

        private Turret BuildTurret(int slot, WeaponDef def, Vector3 mount)
        {
            GameObject head = BuildTurretHead(transform, slot, def, mount);
            // Build #410 / v402: a head (re)built while cloaked
            // starts hidden — the cloak's cached renderer list
            // predates it and would never hide it.
            if (cloakController == null)
            {
                cloakController = GetComponent<VehicleController>();
            }
            if (cloakController != null && cloakController.IsCloaked)
            {
                Renderer[] renderers = head.GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < renderers.Length; r++)
                {
                    if (renderers[r] != null)
                    {
                        renderers[r].enabled = false;
                    }
                }
                turretsHiddenByCloak = true;
            }
            Turret turret = new Turret();
            turret.Slot = slot;
            turret.Mount = mount;
            turret.WeaponId = def.Id;
            turret.Head = head;
            turret.BarrelTip = head.transform.Find("TurretMuzzle")
                ?? head.transform.Find("TurretGunPivot/TurretMuzzle");
            BuildTurretTracer(turret);
            BuildTurretFlash(turret);
            return turret;
        }

        /// <summary>2026-12-18 build #403: one turret head (base +
        /// gun) parented to the vehicle root at its hardpoint mount,
        /// shared by the live system and the hangar display visuals
        /// so preview/parked ships show the same attached turrets.
        /// Named "Turret" + slot — HangarView's spin-attach adopts
        /// exactly those names, so both turrets rotate with the
        /// vehicle in the hangar.</summary>
        public static GameObject BuildTurretHead(Transform parent, int slot,
            WeaponDef def, Vector3 mount)
        {
            GameObject head = new GameObject("Turret" + slot);
            head.transform.SetParent(parent, false);
            head.transform.localPosition = mount;
            head.transform.localRotation = Quaternion.identity;
            // 2026-12-08 (Jesse): turret 25% smaller — the whole
            // head (base + gun pivot + muzzle) scales 0.75x, so
            // every turret on every ship shrinks uniformly toward
            // its mount. No per-ship turret scale exists, so this
            // is global. Mount position, yaw tracking (a rotation)
            // and the tracer/flash (world-space, read from the
            // muzzle tip) are unaffected.
            head.transform.localScale = Vector3.one * 0.75f;

            // Build #155 (2026-12-05, Jesse): the equipped turret's
            // own source-game mesh + texture (TurretModelCatalogue)
            // when one exists; the coded mesh below is kept ONLY as
            // the fallback for a turret with no model, or a mesh
            // that fails to load.
            Transform muzzleTip;
            // Build #461 (Jesse): GroundFire turrets get their
            // own unique coded mesh each (dome/base/barrels/
            // antenna/shield-ring/colours from the weapon's
            // signature) instead of the one shared fallback.
            if (def != null && def.Id != null
                && def.Id.StartsWith("gf_weapon_",
                    System.StringComparison.Ordinal))
            {
                muzzleTip = BuildGroundFireTurret(head, def);
            }
            else if (!TryBuildMeshTurret(head, def, out muzzleTip))
            {
                muzzleTip = BuildCodedTurret(head);
            }
            return head;
        }

        /// <summary>Build #155: the equipped turret's source-game
        /// mesh + texture — the base mesh on the head (bottom sunk
        /// 0.02 m into the roof, like the coded base) and the gun
        /// mesh on a yaw pivot at the base top, so the head's yaw
        /// tracking turns the gun exactly like the coded barrel.
        /// Returns false when the catalogue has no model for this
        /// weapon, or either mesh fails to load (caller falls back
        /// to the coded mesh). The muzzle tip is a child of the gun
        /// pivot at the barrel tip, so the tracer + flash originate
        /// at the real muzzle and yaw with the gun.</summary>
        private static bool TryBuildMeshTurret(GameObject head, WeaponDef def, out Transform muzzleTip)
        {
            muzzleTip = null;
            TurretModelCatalogue.TurretModelSpec spec = TurretModelCatalogue.TryGetModel(def);
            if (spec == null)
            {
                return false;
            }
            Mesh baseMesh = Resources.Load<Mesh>(spec.BaseMeshPath);
            Mesh gunMesh = Resources.Load<Mesh>(spec.GunMeshPath);
            if (baseMesh == null || gunMesh == null)
            {
                return false;
            }
            Material mat = BuildTurretMaterial(spec);
            GameObject baseGo = new GameObject("TurretBase");
            baseGo.transform.SetParent(head.transform, false);
            baseGo.transform.localPosition = new Vector3(0f, -0.02f, 0f);
            baseGo.transform.localRotation = Quaternion.identity;
            MeshFilter baseFilter = baseGo.AddComponent<MeshFilter>();
            baseFilter.sharedMesh = baseMesh;
            MeshRenderer baseRenderer = baseGo.AddComponent<MeshRenderer>();
            baseRenderer.sharedMaterial = mat;
            GameObject pivot = new GameObject("TurretGunPivot");
            pivot.transform.SetParent(head.transform, false);
            pivot.transform.localPosition = new Vector3(0f, spec.PivotHeightM, 0f);
            pivot.transform.localRotation = Quaternion.identity;
            GameObject gunGo = new GameObject("TurretGun");
            gunGo.transform.SetParent(pivot.transform, false);
            gunGo.transform.localPosition = Vector3.zero;
            gunGo.transform.localRotation = Quaternion.identity;
            MeshFilter gunFilter = gunGo.AddComponent<MeshFilter>();
            gunFilter.sharedMesh = gunMesh;
            MeshRenderer gunRenderer = gunGo.AddComponent<MeshRenderer>();
            gunRenderer.sharedMaterial = mat;
            GameObject tip = new GameObject("TurretMuzzle");
            tip.transform.SetParent(pivot.transform, false);
            tip.transform.localPosition = spec.MuzzleLocal;
            muzzleTip = tip.transform;
            return true;
        }

        /// <summary>Build #155: material for a mesh turret — the
        /// model's own diffuse texture when the source game ships
        /// one, else the same gunmetal as the coded turret (the
        /// SnTurret004 + plasma-collector case: the v1.1.4 IPA ships
        /// no diffuse .aei for them, so the real mesh renders flat
        /// gunmetal rather than falling back to the coded shape).
        /// A texture that fails to load also falls back to gunmetal
        /// instead of rendering pink.</summary>
        private static Material BuildTurretMaterial(TurretModelCatalogue.TurretModelSpec spec)
        {
            Shader shader = VehicleBuilder.FindLitShader();
            if (shader == null)
            {
                return null;
            }
            Material mat = new Material(shader);
            if (!string.IsNullOrEmpty(spec.TexturePath))
            {
                Texture2D tex = Resources.Load<Texture2D>(spec.TexturePath);
                if (tex != null)
                {
                    mat.SetTexture("_BaseMap", tex);
                }
            }
            if (mat.GetTexture("_BaseMap") == null)
            {
                mat.SetColor("_BaseColor", new Color(0.08f, 0.08f, 0.09f));
            }
            mat.SetFloat("_Metallic", 0.9f);
            mat.SetFloat("_Smoothness", 0.5f);
            return mat;
        }

        /// <summary>The pre-#155 coded turret (base + barrel
        /// cylinders), kept VERBATIM as the fallback for a turret
        /// with no source-game model, or a mesh that fails to load.
        /// Returns the muzzle-tip transform (tracer + flash origin).
        /// </summary>
        private static Transform BuildCodedTurret(GameObject head)
        {
            Shader shader = VehicleBuilder.FindLitShader();
            Material gunmetal = null;
            if (shader != null)
            {
                gunmetal = new Material(shader);
                gunmetal.SetColor("_BaseColor", new Color(0.08f, 0.08f, 0.09f));
                gunmetal.SetFloat("_Metallic", 0.9f);
                gunmetal.SetFloat("_Smoothness", 0.5f);
            }
            // Base: short squat cylinder sunk into the roof.
            GameObject baseGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseGo.name = "TurretBase";
            baseGo.transform.SetParent(head.transform, false);
            baseGo.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            baseGo.transform.localScale = new Vector3(0.30f, 0.06f, 0.30f);
            if (gunmetal != null)
            {
                baseGo.GetComponent<Renderer>().sharedMaterial = gunmetal;
            }
            // Barrel: thin cylinder along Z (primitive axis is Y, so
            // euler (90, 0, 0)), 0.08 m dia x 0.5 m long, pivoting
            // with the head's yaw.
            GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            barrel.name = "TurretBarrel";
            barrel.transform.SetParent(head.transform, false);
            barrel.transform.localPosition = new Vector3(0f, 0.10f, 0.15f);
            barrel.transform.localScale = new Vector3(0.08f, 0.25f, 0.08f);
            barrel.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            if (gunmetal != null)
            {
                barrel.GetComponent<Renderer>().sharedMaterial = gunmetal;
            }
            // Barrel tip (muzzle): the tracer + flash origin.
            GameObject tip = new GameObject("TurretMuzzle");
            tip.transform.SetParent(head.transform, false);
            tip.transform.localPosition = new Vector3(0f, 0.10f, 0.42f);
            return tip.transform;
        }

        /// <summary>Build #461: one unique mesh per GroundFire
        /// turret. Geometry derives from the weapon's shot
        /// signature: base shape (cylinder/box/sphere/capsule),
        /// dome size, barrel count (1-4; gatling/rotary 6
        /// clustered), barrel length/thickness, antenna,
        /// shield ring on guard/shield turrets, env colours
        /// with the weapon's own glow/core accents. No two of
        /// the 16 GroundFire turrets share a mesh.</summary>
        private static Transform BuildGroundFireTurret(
            GameObject head, WeaponDef def)
        {
            ShotStyle style = WeaponShotStyles.For(def);
            int seed = style.Seed;
            Shader shader = VehicleBuilder.FindLitShader();
            System.Func<Color, Material> mat = delegate(Color c)
            {
                if (shader == null) return null;
                Material m = new Material(shader);
                m.SetColor("_BaseColor", c);
                m.SetFloat("_Metallic", 0.85f);
                m.SetFloat("_Smoothness", 0.55f);
                return m;
            };
            Color hull = Color.Lerp(new Color(0.10f, 0.11f, 0.13f),
                style.Glow, 0.30f);
            Material hullMat = mat(hull);
            Material accentMat = mat(style.Glow);
            Material coreMat = mat(style.Core);
            System.Action<GameObject, Material> apply =
                delegate(GameObject go, Material m)
                {
                    Collider col = go.GetComponent<Collider>();
                    if (col != null) Destroy(col);
                    if (m != null)
                        go.GetComponent<Renderer>().sharedMaterial = m;
                };
            // Base: shape by signature.
            PrimitiveType baseType = (Mathf.Abs(seed) % 4 == 0)
                ? PrimitiveType.Cube
                : (Mathf.Abs(seed) % 4 == 1)
                    ? PrimitiveType.Sphere
                    : (Mathf.Abs(seed) % 4 == 2)
                        ? PrimitiveType.Capsule
                        : PrimitiveType.Cylinder;
            GameObject baseGo = GameObject.CreatePrimitive(baseType);
            baseGo.name = "GfTurretBase";
            baseGo.transform.SetParent(head.transform, false);
            float baseR = 0.26f + (Mathf.Abs(seed >> 4) % 10) / 100f;
            baseGo.transform.localPosition =
                new Vector3(0f, baseR * 0.32f, 0f);
            baseGo.transform.localScale =
                new Vector3(baseR * 2f, baseR * 0.85f, baseR * 2f);
            apply(baseGo, hullMat);
            // Dome.
            GameObject dome = GameObject.CreatePrimitive(
                PrimitiveType.Sphere);
            dome.name = "GfTurretDome";
            dome.transform.SetParent(head.transform, false);
            float domeR = baseR * (0.72f
                + (Mathf.Abs(seed >> 8) % 30) / 100f);
            dome.transform.localPosition =
                new Vector3(0f, baseR * 0.72f, 0f);
            dome.transform.localScale = new Vector3(
                domeR * 2f, domeR * 1.45f, domeR * 2f);
            apply(dome, hullMat);
            // Sensor eye.
            GameObject eye = GameObject.CreatePrimitive(
                PrimitiveType.Sphere);
            eye.name = "GfTurretEye";
            eye.transform.SetParent(head.transform, false);
            eye.transform.localPosition =
                new Vector3(-domeR * 0.55f, baseR * 0.95f, domeR * 0.72f);
            eye.transform.localScale = Vector3.one * domeR * 0.42f;
            apply(eye, accentMat);
            // Barrels.
            string name = def.Name ?? "";
            bool rotary = name.Contains("Gatling")
                || name.Contains("Rotary");
            int barrels = rotary ? 6
                : 1 + Mathf.Abs(seed >> 13) % 4;
            float barrelLen = 0.42f
                + (Mathf.Abs(seed >> 18) % 36) / 100f;
            float barrelDia = rotary ? 0.035f
                : 0.055f + (Mathf.Abs(seed >> 22) % 6) / 100f;
            float muzzleZ = 0f;
            for (int i = 0; i < barrels; i++)
            {
                float ox, oy;
                if (rotary)
                {
                    float a = i * 6.2832f / barrels + style.Phase;
                    ox = Mathf.Cos(a) * 0.075f;
                    oy = Mathf.Sin(a) * 0.075f;
                }
                else
                {
                    ox = (i - (barrels - 1) / 2f) * 0.11f;
                    oy = 0f;
                }
                GameObject barrel = GameObject.CreatePrimitive(
                    PrimitiveType.Cylinder);
                barrel.name = "GfTurretBarrel" + i;
                barrel.transform.SetParent(head.transform, false);
                float by = baseR * 0.92f + oy;
                barrel.transform.localPosition = new Vector3(
                    ox, by, barrelLen * 0.42f);
                barrel.transform.localScale = new Vector3(
                    barrelDia, barrelLen * 0.5f, barrelDia);
                barrel.transform.localEulerAngles =
                    new Vector3(90f, 0f, 0f);
                apply(barrel, i % 2 == 0 ? hullMat : accentMat);
                // Muzzle ring.
                GameObject ring = GameObject.CreatePrimitive(
                    PrimitiveType.Cylinder);
                ring.name = "GfTurretMuzzleRing" + i;
                ring.transform.SetParent(head.transform, false);
                ring.transform.localPosition = new Vector3(
                    ox, by, barrelLen * 0.88f);
                ring.transform.localScale = new Vector3(
                    barrelDia * 1.7f, 0.035f, barrelDia * 1.7f);
                ring.transform.localEulerAngles =
                    new Vector3(90f, 0f, 0f);
                apply(ring, coreMat);
                muzzleZ = barrelLen * 0.95f;
            }
            // Antenna (most, length by signature).
            if (Mathf.Abs(seed >> 26) % 4 != 0)
            {
                GameObject ant = GameObject.CreatePrimitive(
                    PrimitiveType.Cylinder);
                ant.name = "GfTurretAntenna";
                ant.transform.SetParent(head.transform, false);
                float antLen = 0.22f
                    + (Mathf.Abs(seed >> 28) % 30) / 100f;
                ant.transform.localPosition = new Vector3(
                    -baseR * 0.8f, baseR + antLen * 0.5f, -baseR * 0.4f);
                ant.transform.localScale =
                    new Vector3(0.018f, antLen * 0.5f, 0.018f);
                ant.transform.localEulerAngles =
                    new Vector3(0f, 0f, 14f);
                apply(ant, accentMat);
                GameObject tipBall = GameObject.CreatePrimitive(
                    PrimitiveType.Sphere);
                tipBall.name = "GfTurretAntennaTip";
                tipBall.transform.SetParent(head.transform, false);
                tipBall.transform.localPosition = new Vector3(
                    -baseR * 0.8f - antLen * 0.24f,
                    baseR + antLen, -baseR * 0.4f);
                tipBall.transform.localScale = Vector3.one * 0.055f;
                apply(tipBall, coreMat);
            }
            // Shield ring on guard/shield turrets.
            if (name.Contains("Guard") || name.Contains("guard")
                || name.Contains("Shield") || name.Contains("shield"))
            {
                GameObject ringGo = GameObject.CreatePrimitive(
                    PrimitiveType.Cylinder);
                ringGo.name = "GfTurretShieldRing";
                ringGo.transform.SetParent(head.transform, false);
                ringGo.transform.localPosition =
                    new Vector3(0f, baseR * 0.55f, 0f);
                ringGo.transform.localScale = new Vector3(
                    baseR * 2.7f, 0.035f, baseR * 2.7f);
                apply(ringGo, accentMat);
            }
            GameObject tip = new GameObject("TurretMuzzle");
            tip.transform.SetParent(head.transform, false);
            tip.transform.localPosition =
                new Vector3(0f, baseR * 0.92f, muzzleZ);
            return tip.transform;
        }

        private void BuildTurretTracer(Turret turret)
        {
            GameObject tracerObj = new GameObject("TurretTracer" + turret.Slot);
            tracerObj.transform.SetParent(transform, false);
            LineRenderer lr = tracerObj.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = 0.05f;
            lr.endWidth = 0.05f;
            lr.useWorldSpace = true;
            lr.enabled = false;
            GameObject glowObj = new GameObject(
                "TurretTracerGlow" + turret.Slot);
            glowObj.transform.SetParent(transform, false);
            LineRenderer glow = glowObj.AddComponent<LineRenderer>();
            glow.positionCount = 2;
            glow.startWidth = 0.3f;
            glow.endWidth = 0.3f;
            glow.useWorldSpace = true;
            glow.enabled = false;
            turret.GlowTracer = glow;
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }
            if (shader != null)
            {
                Material mat = new Material(shader);
                mat.SetColor("_BaseColor", new Color(1f, 0.85f, 0.3f, 1f));
                mat.SetTexture("_BaseMap",
                    WeaponShotStyles.SoftTexture());
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                lr.material = mat;
                turret.TracerMaterial = mat;
                Material glowMat = new Material(shader);
                glowMat.SetColor("_BaseColor",
                    new Color(1f, 0.85f, 0.3f, 1f));
                glowMat.SetTexture("_BaseMap",
                    WeaponShotStyles.SoftTexture());
                glowMat.SetFloat("_Surface", 1f);
                glowMat.SetFloat("_Blend", 2f);
                glowMat.SetInt("_SrcBlend",
                    (int)UnityEngine.Rendering.BlendMode.One);
                glowMat.SetInt("_DstBlend",
                    (int)UnityEngine.Rendering.BlendMode.One);
                glowMat.SetInt("_ZWrite", 0);
                glowMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                glowMat.renderQueue =
                    (int)UnityEngine.Rendering.RenderQueue.Transparent;
                turret.GlowTracer.material = glowMat;
                turret.GlowMaterial = glowMat;
            }
            turret.Tracer = lr;
        }

        private void BuildTurretFlash(Turret turret)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "TurretFlash" + turret.Slot;
            quad.transform.SetParent(transform, false);
            quad.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
            MeshRenderer renderer = quad.GetComponent<MeshRenderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }
            if (shader != null && renderer != null)
            {
                Material mat = new Material(shader);
                mat.SetColor("_BaseColor", new Color(1f, 0.8f, 0.3f, 1f));
                mat.SetTexture("_BaseMap",
                    WeaponShotStyles.SoftTexture());
                turret.FlashMaterial = mat;
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 2f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                renderer.sharedMaterial = mat;
            }
            Collider flashCollider = quad.GetComponent<Collider>();
            if (flashCollider != null)
            {
                Destroy(flashCollider);
            }
            quad.SetActive(false);
            turret.FlashQuad = quad;
        }

        private void UpdateTurret(Turret turret, float dt)
        {
            if (turret.CooldownTimer > 0f)
            {
                turret.CooldownTimer -= dt;
            }
            if (turret.TracerTimer > 0f)
            {
                turret.TracerTimer -= dt;
                // Build #462: slide the burst train.
                if (turret.TracerStyle.BurstCount > 0
                    && turret.TracerHold > 0f
                    && turret.TracerTimer > 0f
                    && turret.Tracer != null)
                {
                    WeaponShotStyles.Apply(turret.Tracer,
                        turret.GlowTracer, turret.TracerFrom,
                        turret.TracerTo, turret.TracerStyle,
                        1f - turret.TracerTimer
                            / turret.TracerHold);
                }
                float tracerAlpha =
                    Mathf.Clamp01(turret.TracerTimer / TracerLifetime);
                if (turret.TracerMaterial != null)
                {
                    Color c = turret.TracerMaterial.GetColor("_BaseColor");
                    c.a = tracerAlpha;
                    turret.TracerMaterial.SetColor("_BaseColor", c);
                }
                if (turret.GlowMaterial != null)
                {
                    Color c = turret.GlowMaterial.GetColor("_BaseColor");
                    c.a = tracerAlpha;
                    turret.GlowMaterial.SetColor("_BaseColor", c);
                }
                if (turret.TracerTimer <= 0f)
                {
                    if (turret.Tracer != null)
                    {
                        turret.Tracer.enabled = false;
                    }
                    if (turret.GlowTracer != null)
                    {
                        turret.GlowTracer.enabled = false;
                    }
                }
            }
            if (turret.FlashTimer > 0f)
            {
                turret.FlashTimer -= dt;
                if (turret.FlashQuad != null && turret.FlashQuad.activeSelf
                    && Camera.main != null)
                {
                    turret.FlashQuad.transform.LookAt(Camera.main.transform.position);
                }
                if (turret.FlashTimer <= 0f && turret.FlashQuad != null)
                {
                    turret.FlashQuad.SetActive(false);
                }
            }

            // 2026-12-01 (Jesse): no shooting from inside the hangar.
            // The turrets auto-fire at hostiles and the live vehicle
            // keeps running while docked, so without this gate they
            // kept shooting enemies while the player browsed the
            // garage. Timers above still tick so a flash/tracer never
            // sticks; acquire/track/fire are all skipped here.
            // 2026-12-01 (Jesse): same gate on the main menu — the
            // world stays live behind the menu and the stock
            // Hammerhead would otherwise keep firing at raiders
            // while the menu is up (the "turret firing" on the menu).
            if ((GarageUI.Instance != null && GarageUI.Instance.IsOpen)
                || (MainMenuUI.IsCreated && MainMenuUI.Instance.IsShowing))
            {
                turret.Target = null;
                return;
            }

            // 2026-12-01 (Jesse): TURRET toggle off — same skip as
            // the hangar gate (no acquire/track/fire; timers above
            // still tick so a flash/tracer never sticks).
            if (!TurretEnabled)
            {
                turret.Target = null;
                return;
            }

            // Build #416 (Jesse): PE gas-mining turrets are
            // plasma collectors, not guns — no acquire/track/
            // fire at NPCs; EquipmentSystems runs the mining
            // beam on ionized clouds instead.
            WeaponDef fittedDef = WeaponCatalogue.Find(
                turret.WeaponId);
            if (fittedDef != null
                && IsPlasmaCollector(fittedDef))
            {
                turret.Target = null;
                return;
            }

            // 2026-12-18 build #403: attachment is re-asserted every
            // frame while the head is a direct root child (the
            // hangar spin-attach reparents it temporarily and hands
            // it back; that path is left alone).
            if (turret.Head != null && turret.Head.transform.parent == transform)
            {
                turret.Head.transform.localPosition = turret.Mount;
            }
            Transform target = AcquireTarget(turret);
            turret.Target = target;
            if (target == null || turret.Head == null)
            {
                return;
            }
            // Yaw the head to track IN HULL-LOCAL SPACE (build #403):
            // the old world-space yaw kept the turret level while the
            // hull pitched/rolled/banked under it, so the base
            // visibly detached from the deck. Local yaw keeps the
            // base flush with the hull at any attitude; the shot is
            // hitscan by tracer, so aim height is unaffected.
            Vector3 toTarget = target.position - turret.Head.transform.position;
            Vector3 localDir = transform.InverseTransformDirection(toTarget);
            localDir.y = 0f;
            if (localDir.sqrMagnitude > 0.001f)
            {
                Quaternion want = Quaternion.LookRotation(localDir.normalized, Vector3.up);
                turret.Head.transform.localRotation = Quaternion.Slerp(
                    turret.Head.transform.localRotation, want, Mathf.Min(1f, dt * 6f));
            }
            if (turret.CooldownTimer > 0f)
            {
                return;
            }
            // Build #417 (Jesse): three beams at a time — a
            // ready BEAM turret beyond the budget waits
            // (cooldown untouched); burst turrets always fire
            // (build #462).
            WeaponDef turretDef =
                WeaponCatalogue.Find(turret.WeaponId);
            bool beamTurret = turretDef != null
                && WeaponShotStyles.For(turretDef).Kind
                    == ShotVisualKind.Beam;
            if (beamTurret && turretBeamBudget <= 0)
            {
                return;
            }
            if (beamTurret)
            {
                turretBeamBudget--;
            }
            Fire(turret, target);
        }

        /// <summary>Nearest live target in range that this turret may
        /// engage (hostile/police, or any NPC when TargetNeutrals).
        /// Range is per-turret: the fitted turret's GoF2 range
        /// (TurretRangeFor — 3800 m for the stock Hammerhead D1).
        /// Two populations, one rule set: NpcSpawner's NPCs (incl.
        /// provoked neutrals, police and NpcAI raiders) AND
        /// RaiderSpawner's ground raiders (RaiderAI, hostile from
        /// spawn — the population a driving player meets; they are
        /// NOT NpcAI, so the old NPC-only scan never saw them and the
        /// turret sat silent while they attacked, 2026-11-30).
        /// Dead/destroyed targets are never returned. Build #206:
        /// the player's NPC lock joins the scan when AUTO TARGET —
        /// DESTINATION is on, and the nearest intact rock in the
        /// crosshairs joins it when AUTO TARGET — MINING ASTEROIDS
        /// is on; nearest wins across kinds, so self-defence is
        /// never switched off by either toggle. Build #299
        /// (2026-12-08, Jesse: turret only fires at hostiles):
        /// the locked NPC joins ONLY when hostile or police (or
        /// any NPC when TargetNeutrals is on) — a locked neutral
        /// is never a turret target. The lock used to be
        /// deliberately ignored here (2026-11-30, Jesse) — that
        /// is now the destination-toggle-OFF behaviour, not a
        /// hard rule. No environment gate anywhere in this scan:
        /// distance is 3D, so the same code engages hostiles on the
        /// ground, in the air, underwater and in space wherever a
        /// live hostile exists.</summary>
        private Transform AcquireTarget(Turret turret)
        {
            Transform best = null;
            float bestDist = float.MaxValue;
            float range = TurretRangeFor(turret);
            // Build #206 (Jesse): AUTO TARGET — DESTINATION. The
            // locked NPC joins the scan as a candidate and nearest
            // wins across kinds, so a hostile on top of the ship
            // still beats a distant lock. A gate or station lock
            // is not a candidate (nothing to damage there); the
            // guns aim at those instead. Build #299 (2026-12-08,
            // Jesse: turret only fires at hostiles): the locked
            // NPC joins ONLY when hostile or police (or any NPC
            // when TargetNeutrals is on) — the same rule as the
            // general scan below. A locked neutral is never a
            // turret target; shooting it provoked it (3-hit rule)
            // and started multi-ship firefights. The lock itself
            // is untouched — the gun's aim assist and the missiles
            // still use it.
            if (AutoTargetSettings.Destination)
            {
                TargetLockSystem targetLock = TargetLockSystem.Instance;
                if (targetLock != null && targetLock.HasNpcLock)
                {
                    NpcAI locked = targetLock.LockedNpc;
                    if (locked != null && locked.CurrentState != NpcState.Dead
                        && (TargetNeutrals || locked.IsHostile || locked.IsPolice))
                    {
                        VehicleHealth health = locked.GetComponent<VehicleHealth>();
                        if (health == null || !health.Destroyed)
                        {
                            float dist = Vector3.Distance(transform.position,
                                locked.transform.position);
                            if (dist <= range && dist < bestDist)
                            {
                                best = locked.transform;
                                bestDist = dist;
                            }
                        }
                    }
                }
            }
            // 2026-12-02 (galaxy map, build 18): both worlds' live
            // NPCs — turrets in Vossk must see Vossk NPCs.
            List<NpcAI> npcs = NpcSpawner.GetAllLiveNpcs();
            for (int i = 0; i < npcs.Count; i++)
            {
                NpcAI npc = npcs[i];
                if (npc == null || npc.CurrentState == NpcState.Dead)
                {
                    continue;
                }
                if (!TargetNeutrals && !npc.IsHostile && !npc.IsPolice)
                {
                    continue;
                }
                VehicleHealth health = npc.GetComponent<VehicleHealth>();
                if (health != null && health.Destroyed)
                {
                    continue;
                }
                float dist = Vector3.Distance(transform.position, npc.transform.position);
                if (dist > range || dist >= bestDist)
                {
                    continue;
                }
                best = npc.transform;
                bestDist = dist;
            }
            // Ground raiders (RaiderSpawner): hostile from spawn, the
            // only hostiles a driving player meets at game start
            // (NpcSpawner's road traffic is all neutral until
            // provoked). Same rules — nearest live hostile, fitted
            // turret's GoF2 range.
            RaiderSpawner raiderSpawner = RaiderSpawner.Instance;
            if (raiderSpawner != null)
            {
                List<RaiderAI> raiders = raiderSpawner.GetLiveRaiders();
                for (int i = 0; i < raiders.Count; i++)
                {
                    RaiderAI raider = raiders[i];
                    if (raider == null || raider.CurrentState == RaiderState.Dead)
                    {
                        continue;
                    }
                    VehicleHealth health = raider.GetComponent<VehicleHealth>();
                    if (health != null && health.Destroyed)
                    {
                        continue;
                    }
                    float dist = Vector3.Distance(transform.position, raider.transform.position);
                    if (dist > range || dist >= bestDist)
                    {
                        continue;
                    }
                    best = raider.transform;
                    bestDist = dist;
                }
            }
            // 2026-12-09 (build #308): Kaamo pirate outposts —
            // hostile structures, always turret targets under the
            // #299 hostile-only rule (an outpost is hostile by
            // definition, like a raider). The nearest live
            // outpost competes on distance with the nearest
            // hostile NPC/raider. Only live outposts are ever in
            // the list (Kaamo space only), so no world check is
            // needed. The outpost pirates need no branch of their
            // own: they are hostile NpcAI pirates, so the NPC
            // scan above already engages them. Fire() damages an
            // outpost through its root VehicleHealth, same as an
            // NPC — no change needed there.
            List<KaamoPirateOutpost> outposts = KaamoPirateOutposts.LiveOutposts;
            if (outposts != null)
            {
                for (int i = 0; i < outposts.Count; i++)
                {
                    KaamoPirateOutpost outpost = outposts[i];
                    if (outpost == null)
                    {
                        continue;
                    }
                    VehicleHealth health = outpost.GetComponent<VehicleHealth>();
                    if (health != null && health.Destroyed)
                    {
                        continue;
                    }
                    float dist = Vector3.Distance(transform.position, outpost.transform.position);
                    if (dist > range || dist >= bestDist)
                    {
                        continue;
                    }
                    best = outpost.transform;
                    bestDist = dist;
                }
            }
            // Build #206 (Jesse): AUTO TARGET — MINING ASTEROIDS.
            // The nearest intact rock in the crosshairs (15° arc,
            // the gun's aim-assist angle — one definition of "in
            // the crosshairs") competes on distance with the
            // nearest hostile: a rock dead ahead beats a hostile
            // 3 km away, a hostile on top of the ship beats a rock
            // 500 m out. Rocks being drilled are skipped (#190).
            if (AutoTargetSettings.Mining)
            {
                Vector3 forward = Camera.main != null
                    ? Camera.main.transform.forward : transform.forward;
                Asteroid rock = AutoTargetSettings.NearestAsteroidInArc(
                    transform.position, forward, range,
                    VehicleWeapon.AimAssistMaxAngle, bestDist);
                if (rock != null)
                {
                    best = rock.transform;
                }
            }
            return best;
        }

        private void Fire(Turret turret, Transform target)
        {
            WeaponDef def = WeaponCatalogue.Find(turret.WeaponId);
            if (def == null)
            {
                return;
            }
            turret.CooldownTimer = def.FireRate > 0f ? 1f / def.FireRate : 1f;
            // Same call the gun makes (VehicleWeapon): for an NpcAI
            // target it fires OnHit (3-hit provoke rule); for a
            // RaiderAI raider the AI polls the VehicleHealth delta in
            // SyncHealthFromController and dies at 0 — so a turret
            // hit damages a raider exactly like a gun hit.
            // Build #206 (Jesse): an asteroid target takes the hit
            // through Asteroid.ApplyDamage — one hit toward the
            // 3-hit shatter (build #188), byPlayer so a fitted
            // tractor beam collects the ore from the pieces. A rock
            // has no VehicleHealth, so the victim branch below
            // would no-op on it. The aim point is the rock centre
            // (no +1.2 m up — rocks are not vehicles); the tracer,
            // flash and sound below are shared with the NPC path.
            Vector3 aimPoint;
            Asteroid rock = target.GetComponent<Asteroid>();
            if (rock != null)
            {
                aimPoint = target.position;
                rock.ApplyDamage(def.Damage, true);
            }
            else
            {
                VehicleHealth victim = target.GetComponent<VehicleHealth>();
                if (victim == null)
                {
                    return;
                }
                aimPoint = target.position + Vector3.up * 1.2f;
                victim.ApplyDamageFromPlayer(def.Damage);
            }
            Vector3 muzzlePos = turret.BarrelTip != null
                ? turret.BarrelTip.position
                : turret.Head.transform.position;
            ShotStyle style = WeaponShotStyles.For(def);
            if (turret.Tracer != null)
            {
                // Build #455: turret shot in the fitted weapon's
                // original style (Hammerhead tracer streak,
                // L'ksaar green spheres, PE collection beam...).
                if (turret.TracerMaterial != null)
                {
                    turret.TracerMaterial.SetColor("_BaseColor",
                        style.Core);
                }
                if (turret.GlowMaterial != null)
                {
                    turret.GlowMaterial.SetColor("_BaseColor",
                        style.Glow);
                }
                if (turret.FlashMaterial != null)
                {
                    turret.FlashMaterial.SetColor("_BaseColor",
                        style.Glow);
                }
                // Build #462: burst train travels; a beam
                // turret holds for its loading time.
                turret.TracerFrom = muzzlePos;
                turret.TracerTo = aimPoint;
                turret.TracerStyle = style;
                turret.TracerHold = style.BurstCount > 0
                    ? Mathf.Max(TracerLifetime, style.TravelSec)
                    : style.Kind == ShotVisualKind.Beam
                        && def.FireRate > 0f
                        ? 1f / def.FireRate : TracerLifetime;
                WeaponShotStyles.Apply(turret.Tracer,
                    turret.GlowTracer, muzzlePos, aimPoint, style,
                    0f);
                turret.TracerTimer = turret.TracerHold;
            }
            if (turret.FlashQuad != null)
            {
                turret.FlashQuad.transform.position = muzzlePos;
                float tfs = 0.6f * Mathf.Max(0.3f, style.Flash);
                turret.FlashQuad.transform.localScale =
                    new Vector3(tfs, tfs, tfs);
                turret.FlashQuad.SetActive(true);
                turret.FlashTimer = FlashLifetime;
            }
            // 2026-11-30 (Jesse): the real clip for the fitted
            // turret (AudioManager.PlayTurretFire) — Hammerheads,
            // L'ksaar and the heavy turrets each play their own
            // GoF2 turret sound.
            // 2026-12-01 (Jesse): mix — the turret sat on top of the
            // music. 0.15 keeps it clearly audible but under the
            // 0.42 cruise music (was 0.35, nearly the music's own
            // level, and it repeats several times a second).
            // 2026-12-02 (Jesse): distance-attenuated turret fire
            // (see TurretAudibleFullRange above). The player's own
            // turrets sit metres from the camera, so they are always
            // full volume; an NPC turret fighting another NPC fades
            // out with distance and is silent past 500 m. The shot
            // itself still fires at full range — only what the
            // player hears changes.
            float turretVolume = 0.15f;
            Camera cam = Camera.main;
            if (cam != null)
            {
                float distToPlayer = Vector3.Distance(transform.position, cam.transform.position);
                if (distToPlayer >= TurretAudibleMaxRange)
                {
                    turretVolume = 0f;
                }
                else if (distToPlayer > TurretAudibleFullRange)
                {
                    turretVolume = 0.15f * (1f - (distToPlayer - TurretAudibleFullRange)
                        / (TurretAudibleMaxRange - TurretAudibleFullRange));
                }
            }
            if (turretVolume > 0f)
            {
                AudioManager.PlayTurretFire(def, turretVolume);
            }
        }
    }

    /// <summary>
    /// 2026-12-18 build #403 (Jesse: both turrets attached to every
    /// ship when equipped, hangar included): visual-only turret
    /// heads for hangar display builds (preview + parked ships),
    /// which skip AttachCommonComponents and therefore never got a
    /// VehicleTurretSystem — an equipped ship previewed/parked in
    /// the hangar showed NO turrets while the live ship carried
    /// both. Builds the same heads (BuildTurretHead, named
    /// Turret1/Turret2 at the hardpoint mounts, root children so
    /// the preview spin and HangarView spin-attach carry them) for
    /// whatever this vehicle has fitted, rebuilding when the
    /// loadout changes so fitting a turret in the garage shows it
    /// attached immediately. Never fires, never targets.
    /// </summary>
    public class DisplayTurretVisuals : MonoBehaviour
    {
        public string VehicleKey;
        public Vector3[] TurretMounts;

        private readonly List<GameObject> heads = new List<GameObject>();
        private int seenLoadoutVersion = -1;
        private SlotEnvironment seenSlotEnv;
        private bool seenSlotEnvValid;
        private string seenVehicleKey;

        private void Update()
        {
            // Build #467: rebuild on loadout change (fit /
            // unequip removes the head), on slot-set switch
            // (hangar chips / environment), and on vehicle
            // key change — equipped turrets always attached.
            if (WeaponLoadoutStore.Version != seenLoadoutVersion
                || !seenSlotEnvValid
                || seenSlotEnv != VehicleTurretSystem.EffectiveSlotEnv
                || seenVehicleKey != VehicleKey)
            {
                Rebuild();
            }
        }

        private void Rebuild()
        {
            seenLoadoutVersion = WeaponLoadoutStore.Version;
            seenSlotEnv = VehicleTurretSystem.EffectiveSlotEnv;
            seenSlotEnvValid = true;
            seenVehicleKey = VehicleKey;
            for (int i = 0; i < heads.Count; i++)
            {
                if (heads[i] != null)
                {
                    Destroy(heads[i]);
                }
            }
            heads.Clear();
            if (VehicleKey == null)
            {
                return;
            }
            Vector3[] mounts;
            {
                BoxCollider box = GetComponent<BoxCollider>();
                Vector3 centre = box != null ? box.center : new Vector3(0f, 1f, 0f);
                Vector3 size = box != null ? box.size : new Vector3(2f, 2f, 6f);
                mounts = HardpointSet.PadTurretMounts(TurretMounts, centre, size);
            }
            int turretCap = System.Math.Max(
                VehicleSlots.ForKey(VehicleKey, seenSlotEnv).Turret,
                WeaponLoadoutStore.FittedTurretCount(VehicleKey, seenSlotEnv));
            for (int slot = 0; slot < turretCap; slot++)
            {
                WeaponDef def = WeaponLoadoutStore.FittedTurret(VehicleKey, slot + 1, seenSlotEnv);
                if (def == null)
                {
                    continue; // Slot empty — nothing fitted, nothing shown.
                }
                // Exact shared mount 1/2 for turret 3+ (#467).
                Vector3 mount = HardpointSet.MountForTurretSlot(
                    mounts, slot);
                heads.Add(VehicleTurretSystem.BuildTurretHead(
                    transform, slot + 1, def, mount));
            }
        }
    }
}
