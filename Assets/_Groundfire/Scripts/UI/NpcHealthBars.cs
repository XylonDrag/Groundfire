using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Health bars under every NPC vehicle (2026-12-01, Jesse):
    /// three thin stacked bars — shield on top, armour middle, hull
    /// bottom, same order and colours as the player's SHIELD/HULL
    /// bars (HUD.ShieldColor / ArmourColor / HpColor) — floating
    /// just below the vehicle in world space, billboarding to face
    /// the camera (they are screen-space UI, positioned from a
    /// world-space anchor each frame, so they always face the
    /// camera by construction).
    ///
    /// ONE shared ScreenSpaceOverlay canvas for all NPCs (sorting
    /// order 9 — under the HUD at 10, so the bars never cover HUD
    /// text), one pooled bar group per live NPC. The spawners do
    /// NOT pool NPCs (they destroy + rebuild on despawn/respawn),
    /// so the bar groups are the pooled side: a group is assigned
    /// on Register and released on Unregister, and no bar objects
    /// are created per spawn after warm-up.
    ///
    /// Registration: NpcAI and RaiderAI call Register in Awake and
    /// Unregister in OnDestroy, so every NPC vehicle kind gets bars
    /// automatically — neutral + hostile ground/air NPCs, police,
    /// hostile-from-spawn raiders, moon rovers/haulers, and ground
    /// raiders (Vex). Creatures have no VehicleHealth and no NpcAI /
    /// RaiderAI, so they never register and never get bars. The
    /// player vehicle has no NpcAI / RaiderAI, so it never gets
    /// bars either (its bars are the HUD drive panel).
    ///
    /// Health source: VehicleHealth on the NPC itself — ShieldPool /
    /// ShieldPoolMax, ArmourPool / ArmourPoolMax, Health / MaxHealth.
    /// Every NPC kind sizes its pools at 25% of max hull
    /// (NpcAI.NpcShieldFraction / NpcAI.NpcArmourFraction, set in
    /// NpcAI.Setup / RaiderAI.Setup), so all three bars are always
    /// meaningful. A pool whose max is 0 (no such NPC kind exists
    /// today) shows as an empty bar, never hidden. Damage order
    /// shield -&gt; armour -&gt; hull is VehicleHealth's own order, so
    /// the bars drop in that order by construction. Hostile to the
    /// player (raiders, hostile-faction NPCs, police) show all
    /// three bars RED, allies (wingmen, defenders, Allied/Friendly
    /// factions) GREEN, and neutrals YELLOW (Jesse, 2026-12-30;
    /// paid-off pirates are neutral, so theirs turn yellow).
    ///
    /// Anchor: the bottom of the NPC's root BoxCollider (every
    /// VehicleBuilder branch and the police build add one), minus
    /// 0.6 m, projected to screen space each frame. The group hangs
    /// downward from the anchor (pivot top-centre), so the bars sit
    /// just below the vehicle's silhouette at any size — a 4.6 m
    /// police car and a moon hauler both get bars under their hull,
    /// not at a fixed offset from the root.
    ///
    /// Visibility: a bar renders whenever its NPC is on screen
    /// AND within MaxBarDistance (300 m) of the camera. The
    /// distance cap was added 2026-12-12 (build 372) after
    /// Jesse's v370 screenshots showed dozens of floating
    /// multicolour streak bars: this header originally assumed
    /// NPCs despawn beyond 300 m, but neutrals stopped doing
    /// that in build #112 (they roam the whole map) and the
    /// population grew to 200 (40 in Vossk space alone), so
    /// fixed-size 76 px bars for ships kilometres away — the
    /// ship itself a sub-pixel dot, or hidden behind terrain /
    /// a station, since overlay UI has no occlusion — painted
    /// streaks across the whole screen. 300 m matches the
    /// proximity bubble / original despawn assumption; inside
    /// it the ship is big enough that the bars read as its
    /// shield/armour/hull. Hidden when: the NPC
    /// is dead / destroyed (same frame — Die sets the Dead state
    /// before Destroy), the anchor is behind the camera, the anchor
    /// is off-screen, the garage is open (GarageUI.IsOpen — the
    /// spawners hide the NPC renderers then, and a bar floating in
    /// the hangar over a hidden NPC would be a bug), or photo mode
    /// is active (same rule as the HUD). Bars reappear the moment
    /// the garage closes.
    ///
    /// Cost: pool is 56 groups (40 NpcSpawner + 3 police + 6
    /// RaiderSpawner + 7 moon = the most NPC vehicles that can be
    /// alive at once), each 7 GameObjects (root + 3 bg + 3 fill) =
    /// 393 GameObjects / 336 Images total, all in ONE canvas batch
    /// (same default UI material). Live worst case is 56 groups =
    /// 336 images, 1–2 draw calls. Update() is one
    /// WorldToScreenPoint + 3 fillAmount sets per live NPC per
    /// frame; fillAmount is only written when it moved, so an
    /// undamaged NPC costs no geometry rebuild.
    ///
    /// Legacy UnityEngine.UI only, built in code (same pattern as
    /// HUD / MainMenuUI / GarageUI). No scene edits.
    /// </summary>
    public class NpcHealthBars : MonoBehaviour
    {
        private static NpcHealthBars instance;
        public static NpcHealthBars Instance { get { return instance; } }

        /// <summary>
        /// Most NPC vehicles alive at once: 40 NpcSpawner + 3 police
        /// + 6 RaiderSpawner (MaxActiveRaiders) + 7 moon
        /// (MoonNpcSpawner.MoonNpcCount). The pool grows on demand
        /// if a future spawner ever exceeds it.
        /// </summary>
        public const int InitialPoolSize = 56;

        private const float BarWidth = 76f;
        private const float BarHeight = 16f;
        private const float BarThickness = 4f;
        private const float BarGap = 1f;
        private const float BarSidePad = 2f;
        private const float AnchorDropBelowCollider = 0.6f;
        private const float OffScreenMarginX = 40f;
        private const float OffScreenMarginY = 10f;
        // 2026-12-12 (build 372): bars only within 300 m of the
        // camera — see the Visibility note in the header. Beyond
        // that the fixed-size bars detach from their (invisible
        // or occluded) ships and read as floating streaks.
        private const float MaxBarDistance = 300f;

        // 2026-12-06 (Jesse, #182): all three NPC health bars 50%
        // transparent — alpha 0.5 on every fill colour, hostile red
        // included (hostile NPCs show the same three fills in red,
        // and those were the solid red slabs in Jesse's screenshot).
        // RGB, sizes and positions unchanged. BarBgColor (the black
        // backing behind each fill) is untouched — it is not one of
        // the three bars.
        private static readonly Color ShieldColor = new Color(0.25f, 0.65f, 1f, 0.5f);
        private static readonly Color ArmourColor = new Color(0.85f, 0.55f, 0.25f, 0.5f);
        private static readonly Color HullColor = new Color(0.25f, 0.85f, 0.30f, 0.5f);
        private static readonly Color BarBgColor = new Color(0f, 0f, 0f, 0.6f);
        // 2026-12-02 (Jesse): hostile NPCs show RED bars — the
        // same red as the HUD hull flash (HUD.HullRedColor).
        private static readonly Color HostileColor = new Color(1f, 0.20f, 0.15f, 0.5f);
        // 2026-12-30 (Jesse): allies GREEN, neutrals YELLOW,
        // hostiles RED — all three bars, same 50% alpha.
        private static readonly Color AllyColor = new Color(0.25f, 0.85f, 0.30f, 0.5f);
        private static readonly Color NeutralColor = new Color(1f, 0.85f, 0.15f, 0.5f);

        private sealed class BarGroup
        {
            public GameObject Root;
            public RectTransform Rect;
            public Image ShieldFill;
            public Image ArmourFill;
            public Image HullFill;
            public float LastShield = -1f;
            public float LastArmour = -1f;
            public float LastHull = -1f;
            // 2026-12-30 (Jesse): -1 = unknown, 0 = neutral
            // (yellow), 1 = hostile (red), 2 = ally (green).
            public int LastRelation = -1;
        }

        private sealed class Entry
        {
            public Transform NpcTransform;
            public VehicleHealth Health;
            public NpcAI Npc;
            public RaiderAI Raider;
            // 2026-12-09 (build #308): Kaamo pirate outposts are
            // structures, not AI — they have neither Npc nor Raider.
            // ForceHostile makes their bars red like a hostile NPC.
            public bool ForceHostile;
            public float BottomOffsetY;
            public BarGroup Group;
        }

        private static Sprite s_fillSprite;
        private GameObject canvasObj;
        private Canvas canvas;
        private Camera mainCamera;
        private readonly List<BarGroup> pool = new List<BarGroup>();
        private readonly List<Entry> entries = new List<Entry>();
        private bool warnedPoolGrew;

        /// <summary>
        /// Creates the manager GameObject when none exists (the scene
        /// ships without one). Safe to call repeatedly; the Awake
        /// duplicate guard keeps a single instance.
        /// </summary>
        public static void Ensure()
        {
            if (instance != null)
            {
                return;
            }

            GameObject go = new GameObject("NpcHealthBars");
            go.AddComponent<NpcHealthBars>();
        }

        /// <summary>
        /// Live bar groups currently assigned to an NPC (debug /
        /// reporting — the pool size is the ceiling).
        /// </summary>
        public int ActiveBarCount
        {
            get { return entries.Count; }
        }

        public static void Register(NpcAI npc)
        {
            if (npc == null)
            {
                return;
            }
            Ensure();
            if (instance == null)
            {
                return;
            }
            instance.RegisterInternal(npc.transform,
                npc.GetComponent<VehicleHealth>(), npc, null);
        }

        public static void Register(RaiderAI raider)
        {
            if (raider == null)
            {
                return;
            }
            Ensure();
            if (instance == null)
            {
                return;
            }
            instance.RegisterInternal(raider.transform,
                raider.GetComponent<VehicleHealth>(), null, raider);
        }

        public static void Unregister(NpcAI npc)
        {
            if (npc == null || instance == null)
            {
                return;
            }
            instance.UnregisterInternal(npc, null);
        }

        public static void Unregister(RaiderAI raider)
        {
            if (raider == null || instance == null)
            {
                return;
            }
            instance.UnregisterInternal(null, raider);
        }

        /// <summary>
        /// 2026-12-09 (build #308): Kaamo pirate outpost health
        /// bar. An outpost is a structure, not an NPC — it has no
        /// NpcAI/RaiderAI, so its bars are forced red (hostile) and
        /// its life is its VehicleHealth.Destroyed flag alone.
        /// </summary>
        public static void RegisterOutpost(Transform outpostTransform, VehicleHealth health)
        {
            if (outpostTransform == null || health == null)
            {
                return;
            }
            Ensure();
            if (instance == null)
            {
                return;
            }
            instance.RegisterOutpostInternal(outpostTransform, health);
        }

        public static void UnregisterOutpost(Transform outpostTransform)
        {
            if (outpostTransform == null || instance == null)
            {
                return;
            }
            instance.UnregisterOutpostInternal(outpostTransform);
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            BuildUI();
            for (int i = 0; i < InitialPoolSize; i++)
            {
                pool.Add(BuildGroup(i));
            }
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        private void Update()
        {
            if (canvasObj == null)
            {
                return;
            }

            // Garage open: every NPC renderer is hidden by the
            // spawners, so the bars hide too — a bar floating in the
            // hangar over a hidden NPC is a bug. Photo mode hides
            // the bars like it hides the HUD. Deactivating the whole
            // canvas is cheaper than hiding each group, and the bars
            // come back the moment the garage closes / photo mode
            // exits (entries are untouched — only visibility).
            bool suppress = (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
                || PhotoMode.IsPhotoModeActive;
            if (suppress)
            {
                if (canvasObj.activeSelf)
                {
                    canvasObj.SetActive(false);
                }
                return;
            }
            if (!canvasObj.activeSelf)
            {
                canvasObj.SetActive(true);
            }

            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }
            if (mainCamera == null)
            {
                return;
            }

            float scale = canvas != null ? canvas.scaleFactor : 1f;
            if (scale <= 0f)
            {
                scale = 1f;
            }
            float halfW = Screen.width * 0.5f;
            float halfH = Screen.height * 0.5f;

            for (int i = entries.Count - 1; i >= 0; i--)
            {
                Entry entry = entries[i];
                if (entry == null || entry.Group == null)
                {
                    continue;
                }

                Transform t = entry.NpcTransform;
                VehicleHealth health = entry.Health;
                bool alive = t != null && health != null && !health.Destroyed
                    && !IsAiDead(entry);
                if (!alive)
                {
                    // Dead / destroyed: hide now (Die sets the Dead
                    // state before Destroy, so this lands the same
                    // frame). OnDestroy unregisters the entry; the
                    // group is released there.
                    SetGroupVisible(entry.Group, false);
                    continue;
                }

                Vector3 anchor = t.TransformPoint(0f, entry.BottomOffsetY, 0f);
                // 2026-12-12 (build 372): distance cap — bars for
                // NPCs beyond 300 m are the floating streaks in
                // Jesse's v370 screenshots (see header). Squared
                // compare, no sqrt per NPC per frame.
                if ((anchor - mainCamera.transform.position).sqrMagnitude
                    > MaxBarDistance * MaxBarDistance)
                {
                    SetGroupVisible(entry.Group, false);
                    continue;
                }
                Vector3 sp = mainCamera.WorldToScreenPoint(anchor);
                bool onScreen = sp.z >= 0f
                    && sp.x >= -OffScreenMarginX
                    && sp.x <= Screen.width + OffScreenMarginX
                    && sp.y >= -OffScreenMarginY
                    && sp.y <= Screen.height + OffScreenMarginY;
                if (!onScreen)
                {
                    SetGroupVisible(entry.Group, false);
                    continue;
                }

                SetGroupVisible(entry.Group, true);

                // 2026-12-30 (Jesse): hostile red, ally green,
                // neutral yellow — all three bars. Change-checked
                // like the fills, so a pirate turning neutral on
                // payment (or hostile on refusal) recolours live.
                int relationState = RelationToPlayer(entry);
                if (entry.Group.LastRelation != relationState)
                {
                    entry.Group.LastRelation = relationState;
                    Color relationColor = relationState == 1 ? HostileColor
                        : relationState == 2 ? AllyColor : NeutralColor;
                    entry.Group.ShieldFill.color = relationColor;
                    entry.Group.ArmourFill.color = relationColor;
                    entry.Group.HullFill.color = relationColor;
                }

                entry.Group.Rect.anchoredPosition = new Vector2(
                    (sp.x - halfW) / scale, (sp.y - halfH) / scale);
                SetFill(entry.Group.ShieldFill, ref entry.Group.LastShield,
                    Fraction(health.ShieldPool, health.ShieldPoolMax));
                SetFill(entry.Group.ArmourFill, ref entry.Group.LastArmour,
                    Fraction(health.ArmourPool, health.ArmourPoolMax));
                SetFill(entry.Group.HullFill, ref entry.Group.LastHull,
                    Fraction(health.Health, health.MaxHealth));
            }
        }

        /// <summary>
        /// 2026-12-02 (Jesse): true when this NPC is hostile to
        /// the player — raiders (incl. Vex) by definition, and
        /// NpcAI with IsHostile set (hostile-faction NPCs once
        /// they turn, provoked NPCs, and police, who only exist
        /// to hunt the player). Defending allies and moon NPCs
        /// are never hostile.
        /// </summary>
        private static bool IsHostileToPlayer(Entry entry)
        {
            // 2026-12-09 (build #308): Kaamo pirate outposts are
            // always hostile (forced red bars).
            if (entry.ForceHostile)
            {
                return true;
            }
            if (entry.Raider != null)
            {
                return true;
            }
            if (entry.Npc != null)
            {
                return entry.Npc.IsHostile;
            }
            return false;
        }

        /// <summary>
        /// 2026-12-30 (Jesse): 1 = hostile (red), 2 = ally
        /// (green), 0 = neutral (yellow). Ally = wingman,
        /// actively defending the player, or an Allied/Friendly
        /// faction (the same DefendsPlayer test that makes them
        /// defend). Paid-off pirates are explicitly neutral
        /// (yellow) even if standing would read ally; unpaid /
        /// pending pirates are neutral until they turn hostile.
        /// </summary>
        private static int RelationToPlayer(Entry entry)
        {
            if (IsHostileToPlayer(entry))
            {
                return 1;
            }
            if (entry.Npc != null)
            {
                NpcAI npc = entry.Npc;
                if (npc.OwningSpawner != null
                    && NpcSpawner.IsPirateTributeWorld(npc.OwningSpawner.World)
                    && npc.OwningSpawner.PirateBribePaid)
                {
                    return 0;
                }
                if (npc.IsWingman
                    || npc.CurrentState == NpcState.Defend
                    || FactionData.DefendsPlayer(
                        FactionStanding.Get(npc.Faction)))
                {
                    return 2;
                }
            }
            return 0;
        }

        private static bool IsAiDead(Entry entry)
        {
            if (entry.Npc != null)
            {
                return entry.Npc.CurrentState == NpcState.Dead;
            }
            if (entry.Raider != null)
            {
                return entry.Raider.CurrentState == RaiderState.Dead;
            }
            // 2026-12-09 (build #308): neither AI — a structure
            // (Kaamo pirate outpost). Its life is its
            // VehicleHealth.Destroyed flag, checked by the caller.
            return false;
        }

        private static float Fraction(float current, float max)
        {
            if (max <= 0.001f)
            {
                return 0f;
            }
            return Mathf.Clamp01(current / max);
        }

        private static void SetFill(Image fill, ref float last, float fraction)
        {
            if (fill == null)
            {
                return;
            }
            if (Mathf.Abs(fraction - last) < 0.0005f)
            {
                return;
            }
            last = fraction;
            fill.fillAmount = fraction;
        }

        private static void SetGroupVisible(BarGroup group, bool visible)
        {
            if (group == null || group.Root == null)
            {
                return;
            }
            if (group.Root.activeSelf != visible)
            {
                group.Root.SetActive(visible);
            }
        }

        private void RegisterInternal(Transform npcTransform, VehicleHealth health,
            NpcAI npc, RaiderAI raider)
        {
            if (npcTransform == null || health == null)
            {
                return;
            }
            for (int i = 0; i < entries.Count; i++)
            {
                if ((npc != null && entries[i].Npc == npc)
                    || (raider != null && entries[i].Raider == raider))
                {
                    return;
                }
            }

            BarGroup group = TakeFreeGroup();
            if (group == null)
            {
                return;
            }

            // Anchor: bottom of the root BoxCollider (every
            // VehicleBuilder branch and the police build add one),
            // dropped a little further so the bars clear the hull.
            // Fallback when a build has no collider: 1 m below the
            // root.
            float bottomOffsetY = -1f;
            BoxCollider box = npcTransform.GetComponent<BoxCollider>();
            if (box != null)
            {
                bottomOffsetY = box.center.y - box.size.y * 0.5f
                    - AnchorDropBelowCollider;
            }

            Entry entry = new Entry();
            entry.NpcTransform = npcTransform;
            entry.Health = health;
            entry.Npc = npc;
            entry.Raider = raider;
            entry.BottomOffsetY = bottomOffsetY;
            entry.Group = group;
            group.LastShield = -1f;
            group.LastArmour = -1f;
            group.LastHull = -1f;
            group.LastRelation = -1;
            entries.Add(entry);
        }

        /// <summary>
        /// 2026-12-09 (build #308): Kaamo pirate outpost entry —
        /// same bar group and collider-bottom anchor as an NPC,
        /// but no AI and forced hostile (red bars). Build #349:
        /// the outpost's 5,000 HP is split shield/armour/hull
        /// pools, so all three bars deplete in order.
        /// </summary>
        private void RegisterOutpostInternal(Transform outpostTransform, VehicleHealth health)
        {
            if (outpostTransform == null || health == null)
            {
                return;
            }
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].NpcTransform == outpostTransform)
                {
                    return;
                }
            }

            BarGroup group = TakeFreeGroup();
            if (group == null)
            {
                return;
            }

            float bottomOffsetY = -1f;
            BoxCollider box = outpostTransform.GetComponent<BoxCollider>();
            if (box != null)
            {
                bottomOffsetY = box.center.y - box.size.y * 0.5f
                    - AnchorDropBelowCollider;
            }

            Entry entry = new Entry();
            entry.NpcTransform = outpostTransform;
            entry.Health = health;
            entry.Npc = null;
            entry.Raider = null;
            entry.ForceHostile = true;
            entry.BottomOffsetY = bottomOffsetY;
            entry.Group = group;
            group.LastShield = -1f;
            group.LastArmour = -1f;
            group.LastHull = -1f;
            group.LastRelation = -1;
            entries.Add(entry);
        }

        private void UnregisterOutpostInternal(Transform outpostTransform)
        {
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                Entry entry = entries[i];
                if (entry == null)
                {
                    continue;
                }
                if (entry.NpcTransform == outpostTransform && entry.Npc == null && entry.Raider == null)
                {
                    // Same as UnregisterInternal: hide the group and
                    // drop the entry; the group returns to the pool
                    // because TakeFreeGroup only hands out unused
                    // groups.
                    SetGroupVisible(entry.Group, false);
                    entries.RemoveAt(i);
                }
            }
        }

        private void UnregisterInternal(NpcAI npc, RaiderAI raider)
        {
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                Entry entry = entries[i];
                if (entry == null)
                {
                    continue;
                }
                if ((npc != null && entry.Npc == npc)
                    || (raider != null && entry.Raider == raider))
                {
                    SetGroupVisible(entry.Group, false);
                    entries.RemoveAt(i);
                    return;
                }
            }
        }

        private BarGroup TakeFreeGroup()
        {
            for (int i = 0; i < pool.Count; i++)
            {
                bool used = false;
                for (int j = 0; j < entries.Count; j++)
                {
                    if (entries[j] != null && entries[j].Group == pool[i])
                    {
                        used = true;
                        break;
                    }
                }
                if (!used)
                {
                    return pool[i];
                }
            }

            // More NPCs alive than the pool: grow it rather than
            // dropping bars. The pool size in the header is the most
            // that can be alive today, so this should not happen.
            if (!warnedPoolGrew)
            {
                warnedPoolGrew = true;
                Debug.LogWarning("[NpcHealthBars] Pool exhausted ("
                    + pool.Count + " groups) — growing by one. "
                    + "A spawner cap must have grown past the pool.");
            }
            BarGroup grown = BuildGroup(pool.Count);
            pool.Add(grown);
            return grown;
        }

        private void BuildUI()
        {
            canvasObj = new GameObject("NpcHealthBarsCanvas");
            canvasObj.transform.SetParent(transform, false);
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 9;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        private BarGroup BuildGroup(int index)
        {
            GameObject root = new GameObject("NpcBarGroup" + index);
            root.transform.SetParent(canvasObj.transform, false);
            RectTransform rect = root.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(BarWidth, BarHeight);

            BarGroup group = new BarGroup();
            group.Root = root;
            group.Rect = rect;
            group.ShieldFill = BuildBar(root, "Shield", ShieldColor, 0);
            group.ArmourFill = BuildBar(root, "Armour", ArmourColor, 1);
            group.HullFill = BuildBar(root, "Hull", HullColor, 2);
            root.SetActive(false);
            return group;
        }

        /// <summary>
        /// One bar: black translucent background + a left-anchored
        /// horizontal fill, same shape as HUD.CreateBar. Row 0 is
        /// the top row (shield), row 2 the bottom (hull).
        /// </summary>
        private Image BuildBar(GameObject parent, string name, Color fillColor, int row)
        {
            float top = -(BarGap + row * (BarThickness + BarGap));
            float bottom = top - BarThickness;

            GameObject bgObj = new GameObject(name + "Bg");
            bgObj.transform.SetParent(parent.transform, false);
            Image bg = bgObj.AddComponent<Image>();
            bg.color = BarBgColor;
            bg.raycastTarget = false;
            RectTransform bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0f, 1f);
            bgRect.anchorMax = new Vector2(1f, 1f);
            bgRect.offsetMin = new Vector2(BarSidePad, bottom);
            bgRect.offsetMax = new Vector2(-BarSidePad, top);

            GameObject fillObj = new GameObject(name + "Fill");
            fillObj.transform.SetParent(bgObj.transform, false);
            Image fill = fillObj.AddComponent<Image>();
            // A real (1x1 white) sprite so Type.Filled/fillAmount
            // geometry is unambiguous on every Unity version —
            // the bar must visibly shrink as its pool drains
            // (build #349).
            if (s_fillSprite == null)
            {
                Texture2D tex = new Texture2D(1, 1);
                tex.SetPixel(0, 0, Color.white);
                tex.Apply();
                s_fillSprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f),
                    new Vector2(0.5f, 0.5f));
            }
            fill.sprite = s_fillSprite;
            fill.color = fillColor;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 1f;
            fill.raycastTarget = false;
            RectTransform fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            return fill;
        }
    }
}
