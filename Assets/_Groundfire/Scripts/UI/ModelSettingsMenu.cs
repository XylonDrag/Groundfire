using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Model Settings menu (2026-12-01, Jesse): paint + scale +
    /// hardpoints + exhaust + export-as-mod for EVERY model in the
    /// game, one by one — built-ins AND mod-imported models — from
    /// the main menu (MODEL SETTINGS, 7th button, below OPTIONS).
    /// Main menu ONLY, never pause.
    ///
    /// FREE: paint, scale, hardpoints, exhaust and export all cost
    /// nothing — no credits are read or written anywhere in this
    /// panel.
    ///
    /// PAINT is the Space Commander repaint — the same system as
    /// the hangar repaint (Garage/VehiclePaint.cs), never a second
    /// painter: the three-region masked repaint (shared material +
    /// mask, Hull / Accent / Panels) for the 7 unpainted SC hulls
    /// (SpaceCommanderVehicleSpecs.UsesMaskRepaint), the runtime
    /// texture (hue) repaint for everything else, and only the
    /// controls that actually work for the selected ship. Mod
    /// vehicles always take the runtime texture path. Paints live
    /// in the same VehiclePaintStore the hangar writes, so a paint
    /// done here shows in the hangar and vice versa, and it is
    /// applied to the live player vehicle on every spawn from the
    /// save (ApplySavedPaintToPlayerVehicle), exactly like a
    /// hangar paint.
    ///
    /// SCALE is a per-model multiplier (0.25x-4x, 0.05 steps,
    /// default 1.0x) in VehicleScaleStore (PlayerPrefs, one key
    /// per model), applied at build time as the vehicle root's
    /// localScale — on top of the staged base size (SeaQuest 1.0x
    /// is its current 27 m) and, for a mod, on top of the mod's
    /// own def.Scale. It scales mesh, collider, hardpoints,
    /// GroundOffset and hangar framing together, everywhere the
    /// model appears (hangar, world, NPCs for built-ins).
    ///
    /// HARDPOINTS are the Primary / Secondary / Turret / Engine /
    /// Exhaust mount positions (Vehicles/Hardpoints.cs), edited per
    /// mount per axis in metres and stored per model in
    /// VehicleHardpointStore (PlayerPrefs, base values — the scale
    /// multiplier scales them at build through the root scale).
    /// They apply at vehicle build time, next spawn; the preview
    /// shows the model at its current size. Moving an Engine mount
    /// moves the exhaust flame with it (one plume per engine
    /// mount — the 2026-12-01 GoF2 look).
    ///
    /// EXHAUST is the per-model engine exhaust (Vehicles/
    /// VehicleExhaustStore.cs): COLOR (any of the 16 paint colours),
    /// SHAPE (Tapered / Straight / Needle / Flared), LENGTH
    /// (0.10–3.00 m, default 1.20 m) and RADIUS (0.05–1.00 m, or
    /// derived from the nozzle), stored per model in PlayerPrefs.
    /// The flame rendering (VehicleBuilder.AddRearExhaustFlame)
    /// reads these at build time — defaults (yellow,
    /// elongated tapered plume) when a model has no custom exhaust,
    /// or the mod's own mod.json exhaust for a mod. The preview
    /// shows the flames. Applies next spawn.
    ///
    /// EXPORT AS MOD writes the selected model — paint, size,
    /// hardpoints and exhaust — as a zipped vehicle mod
    /// (UI/ModelExporter.cs) into the Mods folder, in the format
    /// the game's own mod import understands. Exporting a mod
    /// re-exports it as a new mod; the source model is untouched.
    ///
    /// The selection is a built-in (VehicleId) or a mod
    /// (ModVehicleDef); every per-model system keys off the same
    /// string — the VehicleId for a built-in, "mod:&lt;folder id&gt;"
    /// for a mod (the folder name is the stable mod identity, used
    /// in the save file). The list shows built-ins first, then
    /// mod vehicles, with an Imported mods filter chip.
    ///
    /// Preview: a display build of the selected model
    /// (BuildDisplayVehicle / BuildDisplayModVehicle — no gameplay
    /// components, colliders disabled) on an isolated layer, in
    /// front of a dedicated camera rendering to a RenderTexture in
    /// the panel. The rig sits far outside the play area (90000,
    /// 90000, 90000) and the camera only sees the preview layer,
    /// so the world behind the menu never shows it and it never
    /// shows in the world. The preview spins slowly, like the
    /// hangar's SPIN. The preview is rebuilt BEFORE the detail on
    /// every selection change: the detail reads the preview mesh
    /// for a mod's hardpoint defaults, and the paint section
    /// samples the preview's staged diffuse for the SC region
    /// colours.
    ///
    /// Preview view controls (2026-12-03, Jesse, build #57): a
    /// row under the preview with zoom − / zoom + and a PAUSE /
    /// RESUME button for the turntable spin, plus drag-to-rotate
    /// on the preview image itself (horizontal = yaw, vertical =
    /// pitch, clamped so the model can't flip). All three are
    /// session-only — zoom and pause reset whenever the preview
    /// is rebuilt (model change, scale change) or the panel
    /// closes; nothing is persisted. Model Settings preview
    /// only — the garage preview is untouched.
    ///
    /// Own canvas (sortingOrder 100, like OptionsMenu), singleton,
    /// code-built UI (legacy UnityEngine.UI only), no art assets.
    /// Every choice persists the moment it changes; CLOSE writes
    /// nothing.
    /// </summary>
    public class ModelSettingsMenu : MonoBehaviour
    {
        private static ModelSettingsMenu instance;
        public static ModelSettingsMenu Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("ModelSettingsMenu");
                    instance = go.AddComponent<ModelSettingsMenu>();
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }

        /// <summary>True while the panel is open.</summary>
        public bool IsShowing { get; private set; }

        private static readonly Color panelColor = new Color(0.07f, 0.08f, 0.10f, 0.97f);
        private static readonly Color buttonColor = new Color(0.85f, 0.55f, 0.10f, 1f);
        private static readonly Color buttonHighlighted = new Color(1f, 0.68f, 0.20f, 1f);
        private static readonly Color buttonPressed = new Color(0.65f, 0.42f, 0.08f, 1f);
        private static readonly Color unselectedColor = new Color(0.16f, 0.16f, 0.19f, 1f);
        private static readonly Color textColor = new Color(0.92f, 0.92f, 0.90f, 1f);
        private static readonly Color mutedColor = new Color(0.65f, 0.65f, 0.62f, 1f);
        private static readonly Color titleColor = new Color(1f, 0.72f, 0.15f, 1f);
        private static readonly Color sliderTrackColor = new Color(0.05f, 0.06f, 0.08f, 1f);
        private static readonly Color sliderFillColor = new Color(0.85f, 0.55f, 0.10f, 1f);
        private static readonly Color resetColor = new Color(0.75f, 0.25f, 0.15f, 1f);

        // Panel 1100x640 in the 1280x720 reference space: left is
        // the model list, right is the detail (preview + paint +
        // scale). 640 tall fits 16:9, 19.5:9 (~644) and 21:9 (~623)
        // with a small margin.
        private const float PanelWidth = 1100f;
        private const float PanelHeight = 640f;

        // Preview: an isolated layer (7 is an unnamed built-in
        // layer, unused anywhere in the project — HangarView's
        // preview cameras exclude layer 5 only), a rig far outside
        // the play area, a dedicated camera that sees only that
        // layer. The main camera's far plane can never reach the
        // rig, and the preview camera can never see the world.
        private const int PreviewLayer = 7;
        private static readonly Vector3 PreviewOrigin = new Vector3(90000f, 90000f, 90000f);
        private const float PreviewSpinDegPerSec = 15f;

        // 2026-12-03 (Jesse, build #57): preview view controls.
        // Zoom is a multiplier on the framed camera distance
        // (FramingDistance); 0.5x is the closest the clearance
        // floor in FramePreviewCamera allows on a short ship,
        // 2.5x the farthest. One tap steps x1.25. Drag rotates at
        // the hangar spin's 0.25 deg/px; pitch clamps at +/-60 so
        // the model can never flip upside-down.
        private const float PreviewZoomMin = 0.5f;
        private const float PreviewZoomMax = 2.5f;
        private const float PreviewZoomStep = 1.25f;
        private const float PreviewDragDegPerPixel = 0.25f;
        private const float PreviewPitchMaxDeg = 60f;

        private static List<VehicleId> roster;

        private GameObject menuObj;
        private Transform listContent;
        private Transform detailContent;
        private ScrollRect listScroll;
        private RawImage previewImage;
        private Camera previewCamera;
        private RenderTexture previewRT;
        private GameObject previewRoot;
        private Slider scaleSlider;
        private Text scaleValueText;

        // Preview view controls (build #57): session-only, reset
        // by ResetPreviewView on every preview rebuild and on
        // close. Nothing here is persisted.
        private Button previewPauseButton;
        private Text previewPauseLabel;
        private float previewZoomFactor = 1f;
        private bool previewSpinPaused;
        private bool previewDragging;
        private float previewYaw;
        private float previewPitch;
        private Vector2 previewDragLast;

        private VehicleId selectedId = VehicleId.Batmobile;
        private ModVehicleDef selectedMod;
        private VehicleOrigin.OriginCategory selectedCategory = VehicleOrigin.OriginCategory.All;

        // 2026-12-03 (Jesse, build #78): ownership filter — the same
        // dimension as the garage's Vehicles tab (All vehicles / Owned
        // / For Sale), composing with the origin filter. Persists
        // across opens like selectedCategory.
        private VehicleOrigin.OwnershipFilter selectedOwnershipFilter = VehicleOrigin.OwnershipFilter.All;
        private readonly Dictionary<VehicleOrigin.OwnershipFilter, Button> ownershipChipButtons =
            new Dictionary<VehicleOrigin.OwnershipFilter, Button>();
        private int paintSelectedSlot;
        private int paintSelectedSaveSlot;
        private int hpSelectedGroup;
        private int hpSelectedIndex;
        private string exportStatus;
        private readonly Dictionary<string, Button> rowButtons = new Dictionary<string, Button>();

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
            BuildUI();
            menuObj.SetActive(false);
            IsShowing = false;
        }

        private void Update()
        {
            if (IsShowing && previewRoot != null)
            {
                // Turntable spin, paused or held by a drag: the
                // rotation is set absolutely from yaw/pitch every
                // frame, so a drag, a pause and the auto-spin all
                // compose on the same angles (the old code rotated
                // incrementally — identical at rest, yaw from 0).
                if (!previewSpinPaused && !previewDragging)
                {
                    previewYaw += PreviewSpinDegPerSec * Time.unscaledDeltaTime;
                }
                previewRoot.transform.rotation = Quaternion.Euler(previewPitch, previewYaw, 0f);
            }
        }

        private void OnDestroy()
        {
            if (previewCamera != null)
            {
                previewCamera.targetTexture = null;
            }
            if (previewRT != null)
            {
                previewRT.Release();
                Destroy(previewRT);
                previewRT = null;
            }
        }

        /// <summary>Opens the panel. Defaults the selection to the
        /// vehicle the player is driving (built-in or mod), then
        /// refreshes list, preview and detail.</summary>
        public void Show()
        {
            // Fresh scan so mod vehicles (including a model just
            // exported from this menu) are in the list. Scan keeps
            // the current selection by id.
            ModManager.Scan();
            GameManager gm = GameManager.Instance;
            if (gm != null && ModManager.SelectedDef != null)
            {
                selectedMod = ModManager.SelectedDef;
            }
            else if (gm != null)
            {
                selectedId = gm.CurrentVehicle;
                selectedMod = null;
            }
            RebuildList();
            // Preview first: the detail reads the preview mesh for
            // a mod's hardpoint defaults, and the paint section
            // samples the preview's staged diffuse for the SC
            // region colours.
            RebuildPreview();
            RebuildDetail();
            if (previewCamera != null)
            {
                previewCamera.enabled = true;
            }
            if (menuObj != null)
            {
                menuObj.SetActive(true);
            }
            IsShowing = true;
        }

        /// <summary>Hides the panel. Nothing is written on close —
        /// every choice already persisted when it was tapped. The
        /// preview build is destroyed (its runtime paint assets go
        /// with the next apply), the preview camera stops, and the
        /// live player vehicle picks up the stored paint for its
        /// model, so a paint done here is already on the ship when
        /// play resumes.</summary>
        public void Hide()
        {
            if (previewCamera != null)
            {
                previewCamera.enabled = false;
            }
            DestroyPreview();
            // View controls are session-only: a reopened panel
            // starts at default zoom, spinning, level.
            ResetPreviewView();
            if (menuObj != null)
            {
                menuObj.SetActive(false);
            }
            IsShowing = false;
            VehiclePaint.ApplySavedPaintToPlayerVehicle();
        }

        private void OnCloseClicked()
        {
            Hide();
        }

        // ---------- selection (built-in or mod) ----------

        /// <summary>True when the selection is a mod vehicle.</summary>
        private bool SelectedIsMod { get { return selectedMod != null; } }

        /// <summary>Store key for the selection: the VehicleId
        /// string for a built-in, "mod:&lt;folder id&gt;" for a mod —
        /// the same key space VehiclePaintStore uses, so paint,
        /// scale and hardpoint keys all agree.</summary>
        private string SelectedKey
        {
            get
            {
                return SelectedIsMod
                    ? VehiclePaintStore.KeyForMod(selectedMod.Id)
                    : VehiclePaintStore.KeyFor(selectedId);
            }
        }

        private string SelectedScaleKey
        {
            get
            {
                return SelectedIsMod
                    ? VehicleScaleStore.KeyForMod(selectedMod.Id)
                    : VehicleScaleStore.KeyFor(selectedId);
            }
        }

        private string SelectedHardpointKey
        {
            get
            {
                return SelectedIsMod
                    ? VehicleHardpointStore.KeyForMod(selectedMod.Id)
                    : VehicleHardpointStore.KeyFor(selectedId);
            }
        }

        private string SelectedDisplayName()
        {
            if (SelectedIsMod)
            {
                return selectedMod.DisplayName;
            }
            VehicleData data = VehicleData.Get(selectedId);
            return data != null ? data.DisplayName : selectedId.ToString();
        }

        private string SelectedOriginLabel()
        {
            if (SelectedIsMod)
            {
                return VehicleOrigin.Label(VehicleOrigin.OriginCategory.ImportedMods);
            }
            return VehicleOrigin.Label(VehicleOrigin.CategoryFor(selectedId));
        }

        private bool SelectedIsSc()
        {
            return !SelectedIsMod && SpaceCommanderVehicleSpecs.UsesMaskRepaint(selectedId);
        }

        private VehicleData SelectedData()
        {
            if (SelectedIsMod)
            {
                return selectedMod.ToVehicleData();
            }
            return VehicleData.Get(selectedId);
        }

        /// <summary>Built-in hardpoint defaults for the selection:
        /// the measured per-vehicle set, or the mod derivation
        /// (mod.json mounts, else derivations from the preview
        /// mesh) for a mod.</summary>
        private HardpointSet SelectedHardpointDefaults()
        {
            if (SelectedIsMod)
            {
                return Hardpoints.ForMod(selectedMod, PreviewMesh());
            }
            return Hardpoints.ForVehicle(selectedId);
        }

        private HardpointSet SelectedEffectiveHardpoints()
        {
            return VehicleHardpointStore.GetEffective(SelectedHardpointKey, SelectedHardpointDefaults());
        }

        private string SelectedExhaustKey
        {
            get
            {
                return SelectedIsMod
                    ? VehicleExhaustStore.KeyForMod(selectedMod.Id)
                    : VehicleExhaustStore.KeyFor(selectedId);
            }
        }

        /// <summary>Exhaust fallback for the selection: the mod's
        /// own mod.json exhaust, or the model's defaults for a
        /// built-in (red for Batwings, yellow otherwise).</summary>
        private VehicleExhaustStore.VehicleExhaustSettings SelectedExhaustFallback()
        {
            return SelectedIsMod
                ? VehicleExhaustStore.FromModDef(selectedMod)
                : VehicleExhaustStore.DefaultSettingsFor(selectedId);
        }

        private VehicleExhaustStore.VehicleExhaustSettings SelectedEffectiveExhaust()
        {
            return VehicleExhaustStore.GetEffective(SelectedExhaustKey, SelectedExhaustFallback());
        }

        /// <summary>Effective exhaust radius in metres: the stored
        /// radius when set, else the radius the preview was built
        /// with (read off the first flame's scale — the builder
        /// derives it from the nozzle diameter), else 0.22 m.</summary>
        private float CurrentExhaustRadius()
        {
            VehicleExhaustStore.VehicleExhaustSettings effective = SelectedEffectiveExhaust();
            if (effective.Radius > 0f)
            {
                return effective.Radius;
            }
            if (previewRoot != null)
            {
                Transform[] all = previewRoot.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].name == "FlameBlue")
                    {
                        return Mathf.Max(0.05f, all[i].localScale.x * 0.5f);
                    }
                }
            }
            return 0.22f;
        }

        private float SelectedScale()
        {
            return VehicleScaleStore.GetScale(SelectedScaleKey);
        }

        private string SelectedMusicPath()
        {
            return SelectedIsMod ? selectedMod.MusicPath : null;
        }

        private string SelectedExportBaseId()
        {
            return SelectedIsMod ? selectedMod.Id : selectedId.ToString();
        }

        /// <summary>True when the selection is the vehicle the
        /// player is driving right now (built-in or mod).</summary>
        private bool IsCurrentSelection()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null)
            {
                return false;
            }
            if (SelectedIsMod)
            {
                return ModManager.SelectedModId == selectedMod.Id;
            }
            return ModManager.SelectedDef == null && gm.CurrentVehicle == selectedId;
        }

        /// <summary>The preview's largest mesh (by triangle count)
        /// — the mod hardpoint derivation reads the mesh's own
        /// underside for the exhaust ports. Null when there is no
        /// preview yet.</summary>
        private Mesh PreviewMesh()
        {
            if (previewRoot == null)
            {
                return null;
            }
            MeshFilter[] filters = previewRoot.GetComponentsInChildren<MeshFilter>(true);
            Mesh best = null;
            int bestTris = -1;
            for (int i = 0; i < filters.Length; i++)
            {
                Mesh mesh = filters[i] != null ? filters[i].sharedMesh : null;
                if (mesh == null)
                {
                    continue;
                }
                int tris = mesh.triangles != null ? mesh.triangles.Length / 3 : 0;
                if (tris > bestTris)
                {
                    bestTris = tris;
                    best = mesh;
                }
            }
            return best;
        }

        // ---------- roster ----------

        private static List<VehicleId> Roster()
        {
            if (roster != null)
            {
                return roster;
            }
            roster = new List<VehicleId>();
            foreach (VehicleId id in Enum.GetValues(typeof(VehicleId)))
            {
                roster.Add(id);
            }
            // The enum is the roster: 243 built-in models (Warthog
            // 20 / CyberpunkTruck 21 are reserved values, not
            // members, so no exclusion is needed).
            Debug.Log("[ModelSettingsMenu] Roster: " + roster.Count + " built-in models.");
            return roster;
        }

        private bool PassesFilter(VehicleId id)
        {
            // 2026-12-03 (Jesse, build #78): ownership filter —
            // same dimension as the garage's Vehicles tab, composing
            // with the origin filter below.
            if (!VehicleOrigin.PassesOwnership(IsOwned(id), selectedOwnershipFilter))
            {
                return false;
            }
            if (selectedCategory == VehicleOrigin.OriginCategory.All)
            {
                return true;
            }
            return VehicleOrigin.IsInCategory(id, selectedCategory);
        }

        private bool PassesFilterMod(ModVehicleDef def)
        {
            // 2026-12-03 (Jesse, build #78): ownership filter for
            // mod vehicles (ModManager.IsOwned is the live mod
            // ownership).
            if (!VehicleOrigin.PassesOwnership(ModManager.IsOwned(def.Id), selectedOwnershipFilter))
            {
                return false;
            }
            if (selectedCategory == VehicleOrigin.OriginCategory.All)
            {
                return true;
            }
            // 2026-12-04 (Jesse, build #94): Batman mods also list
            // under Batman vehicles, not only under Imported mods
            // (VehicleOrigin.IsInCategoryForMod).
            return VehicleOrigin.IsInCategoryForMod(def, selectedCategory);
        }

        // ---------- list ----------

        private void RebuildList()
        {
            ClearChildren(listContent);
            rowButtons.Clear();
            // 2026-12-03 (Jesse, build #78): refresh the ownership
            // chip counts here — RebuildList runs on every Show and
            // every filter change, so the counts are fresh whenever
            // the menu is visible.
            RefreshOwnershipChipLabels();
            foreach (VehicleId id in Roster())
            {
                if (!PassesFilter(id))
                {
                    continue;
                }
                VehicleId idCopy = id;
                VehicleData data = VehicleData.Get(id);
                string name = data != null ? data.DisplayName : id.ToString();
                string tag = RowTag(VehicleOrigin.Label(VehicleOrigin.CategoryFor(id)),
                    VehicleScaleStore.KeyFor(id), VehicleHardpointStore.KeyFor(id),
                    VehicleExhaustStore.KeyFor(id));
                Button row = CreateListRow(listContent, name, tag);
                row.onClick.AddListener(delegate { OnModelRow(idCopy); });
                SetToggleButton(row, !SelectedIsMod && id == selectedId);
                rowButtons[VehiclePaintStore.KeyFor(id)] = row;
            }
            // Mod vehicles, after the built-ins, under their own
            // category (All shows both).
            foreach (ModVehicleDef def in ModManager.Mods)
            {
                if (def == null || !PassesFilterMod(def))
                {
                    continue;
                }
                ModVehicleDef defCopy = def;
                string tag = RowTag(VehicleOrigin.Label(VehicleOrigin.OriginCategory.ImportedMods),
                    VehicleScaleStore.KeyForMod(def.Id), VehicleHardpointStore.KeyForMod(def.Id),
                    VehicleExhaustStore.KeyForMod(def.Id));
                Button row = CreateListRow(listContent, def.DisplayName, tag);
                row.onClick.AddListener(delegate { OnModelRowMod(defCopy); });
                SetToggleButton(row, SelectedIsMod && selectedMod.Id == def.Id);
                rowButtons[VehiclePaintStore.KeyForMod(def.Id)] = row;
            }
            if (listScroll != null)
            {
                listScroll.verticalNormalizedPosition = 1f;
            }
        }

        /// <summary>Row tag: origin, then the scale (when custom),
        /// an HP marker (when hardpoint overrides exist) and an EX
        /// marker (when exhaust overrides exist).</summary>
        private string RowTag(string origin, string scaleKey, string hardpointKey, string exhaustKey)
        {
            string tag = origin;
            if (VehicleScaleStore.HasCustomScale(scaleKey))
            {
                tag += "  •  " + VehicleScaleStore.GetScale(scaleKey).ToString("0.00") + "×";
            }
            if (VehicleHardpointStore.HasOverrides(hardpointKey))
            {
                tag += "  •  HP";
            }
            if (VehicleExhaustStore.HasOverrides(exhaustKey))
            {
                tag += "  •  EX";
            }
            return tag;
        }

        private void OnModelRow(VehicleId id)
        {
            if (!SelectedIsMod && id == selectedId)
            {
                return;
            }
            selectedId = id;
            selectedMod = null;
            OnSelectionChanged();
        }

        private void OnModelRowMod(ModVehicleDef def)
        {
            if (def == null)
            {
                return;
            }
            if (SelectedIsMod && selectedMod.Id == def.Id)
            {
                return;
            }
            selectedMod = def;
            OnSelectionChanged();
        }

        private void OnSelectionChanged()
        {
            paintSelectedSlot = 0;
            hpSelectedGroup = 0;
            hpSelectedIndex = 0;
            exportStatus = null;
            foreach (KeyValuePair<string, Button> pair in rowButtons)
            {
                SetToggleButton(pair.Value, pair.Key == SelectedKey);
            }
            // Preview first (the detail reads the preview mesh).
            RebuildPreview();
            RebuildDetail();
        }

        private void OnFilterChip(VehicleOrigin.OriginCategory category)
        {
            if (category == selectedCategory)
            {
                return;
            }
            selectedCategory = category;
            RebuildFilterChips();
            RebuildList();
        }

        // 2026-12-03 (Jesse, build #78): ownership chip — mirrors
        // OnFilterChip (same rebuild path, so the list, preview and
        // chip highlights all follow the tap).
        private void OnOwnershipChip(VehicleOrigin.OwnershipFilter filter)
        {
            if (filter == selectedOwnershipFilter)
            {
                return;
            }
            selectedOwnershipFilter = filter;
            RebuildFilterChips();
            RebuildList();
        }

        // ---------- preview ----------

        private void RebuildPreview()
        {
            DestroyPreview();
            // View controls reset on every rebuild — a new model
            // (or a scale change, which rebuilds the preview at
            // the new size) starts at default zoom, spinning.
            ResetPreviewView();
            GameObject root = SelectedIsMod
                ? VehicleBuilder.BuildDisplayModVehicle(selectedMod)
                : VehicleBuilder.BuildDisplayVehicle(selectedId);
            if (root == null)
            {
                return;
            }
            previewRoot = root;
            previewRoot.transform.position = PreviewOrigin;
            previewRoot.transform.rotation = Quaternion.identity;
            ApplyPreviewPaint();
            // Build #396/#397: the preview wears the model's saved
            // Christmas + Halloween texture sets (after paint;
            // bells/spooky sounds stay silent — no controller, and
            // the menu gate holds).
            SeasonalDecorations.ApplySaved(previewRoot, SelectedIsMod
                ? SeasonalKeys.SuffixForMod(selectedMod.Id)
                : SeasonalKeys.SuffixFor(selectedId));
            SetLayerRecursive(previewRoot, PreviewLayer);
            // 2026-12-01 GoF2 exhaust: the preview runs the engine,
            // so the plumes are visible while the user inspects the
            // model (the featured live vehicle stays flameless while
            // parked — its engine is off).
            VehicleBuilder.ShowDisplayExhaust(previewRoot);
            FramePreviewCamera();
        }

        private void DestroyPreview()
        {
            if (previewRoot != null)
            {
                Destroy(previewRoot);
                previewRoot = null;
            }
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            if (go == null)
            {
                return;
            }
            go.layer = layer;
            Transform t = go.transform;
            for (int i = 0; i < t.childCount; i++)
            {
                SetLayerRecursive(t.GetChild(i).gameObject, layer);
            }
        }

        private void FramePreviewCamera()
        {
            if (previewCamera == null || previewRoot == null)
            {
                return;
            }
            // Build #392: same bounds-fit-with-padding as the
            // hangar (width/height/spin diagonal, not just
            // length), fitted inside the preview panel with a
            // margin on every side at default zoom. The preview
            // render target is 800x300, camera FOV 60.
            float centerHeight;
            float radius = HangarView.MeasureBoundsRadius(
                previewRoot.transform, out centerHeight);
            float dist = HangarView.FitDistanceFor(radius,
                0.44f, 0.44f, 800f / 300f, 60f) * previewZoomFactor;
            // Zoom-in floor: never inside the bounding sphere.
            dist = Mathf.Max(dist, radius + 0.45f);
            previewCamera.farClipPlane = dist + radius + 100f;
            Vector3 fwd = Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 dir = (fwd * 0.82f + right * 0.45f
                + Vector3.up * 0.32f).normalized;
            Vector3 center = PreviewOrigin + Vector3.up * centerHeight;
            previewCamera.transform.position = center + dir * dist;
            previewCamera.transform.LookAt(center);
        }

        // ---------- preview view controls (zoom / pause / drag) ----------

        /// <summary>Preview view controls are session-only: a new
        /// model (or a reopened panel) starts at default zoom,
        /// spinning, level. Nothing here is persisted.</summary>
        private void ResetPreviewView()
        {
            previewZoomFactor = 1f;
            previewSpinPaused = false;
            previewDragging = false;
            previewYaw = 0f;
            previewPitch = 0f;
            UpdatePreviewPauseLabel();
        }

        private void OnPreviewZoomIn()
        {
            SetPreviewZoom(previewZoomFactor * PreviewZoomStep);
        }

        private void OnPreviewZoomOut()
        {
            SetPreviewZoom(previewZoomFactor / PreviewZoomStep);
        }

        private void SetPreviewZoom(float factor)
        {
            previewZoomFactor = Mathf.Clamp(factor, PreviewZoomMin, PreviewZoomMax);
            FramePreviewCamera();
        }

        private void OnPreviewPauseToggle()
        {
            previewSpinPaused = !previewSpinPaused;
            UpdatePreviewPauseLabel();
        }

        private void UpdatePreviewPauseLabel()
        {
            if (previewPauseLabel != null)
            {
                previewPauseLabel.text = previewSpinPaused ? "RESUME" : "PAUSE";
            }
        }

        private void OnPreviewDragBegin(PointerEventData eventData)
        {
            if (previewRoot == null)
            {
                return;
            }
            previewDragging = true;
            previewDragLast = eventData.position;
        }

        private void OnPreviewDrag(PointerEventData eventData)
        {
            if (!previewDragging || previewRoot == null)
            {
                return;
            }
            Vector2 delta = eventData.position - previewDragLast;
            previewDragLast = eventData.position;
            previewYaw += delta.x * PreviewDragDegPerPixel;
            // Drag up lifts the nose; pitch clamps so the model
            // can never flip upside-down.
            previewPitch = Mathf.Clamp(previewPitch - delta.y * PreviewDragDegPerPixel,
                -PreviewPitchMaxDeg, PreviewPitchMaxDeg);
        }

        private void OnPreviewDragEnd(PointerEventData eventData)
        {
            previewDragging = false;
        }

        private void ApplyPreviewPaint()
        {
            if (previewRoot == null)
            {
                return;
            }
            string key = SelectedKey;
            PaintSave paint = VehiclePaintStore.Get(key);
            if (paint == null)
            {
                return;
            }
            // The preview is a display build of the SELECTED model,
            // not the player vehicle — the SC-mask question is
            // answered for the selection, not the current vehicle.
            VehiclePaint.ApplyPaint(previewRoot, paint, SelectedIsSc());
        }

        // ---------- detail (preview + paint + scale) ----------

        private void RebuildDetail()
        {
            ClearChildren(detailContent);
            scaleSlider = null;
            scaleValueText = null;
            previewPauseButton = null;
            previewPauseLabel = null;
            // A rebuild destroys the preview image (and its drag
            // handler with it) — never leave a drag half-open.
            previewDragging = false;
            if (detailContent == null)
            {
                return;
            }
            string name = SelectedDisplayName();
            string origin = SelectedOriginLabel();

            GameObject previewRow = AddDetailRow(262f);
            previewImage = CreatePreviewImage(previewRow.transform);
            if (previewRT != null)
            {
                previewImage.texture = previewRT;
            }
            // Drag-to-rotate (build #57): the handler sits on the
            // preview image itself, so a drag starting on the model
            // rotates it instead of scrolling the detail panel —
            // the ScrollRect only sees drags that start outside the
            // preview. Same IPointerDown / IDrag / IPointerUp idiom
            // as MobileControls.JoystickHandler.
            PreviewDragHandler dragHandler = previewImage.gameObject.GetComponent<PreviewDragHandler>();
            if (dragHandler == null)
            {
                dragHandler = previewImage.gameObject.AddComponent<PreviewDragHandler>();
            }
            dragHandler.owner = this;

            // Preview view controls (build #57): zoom out / zoom in
            // / pause-resume, in a row of their own directly under
            // the preview. The row lives inside the detail scroll,
            // so it can never cover CLOSE or the filter chips; the
            // 10 px spacing matches the standing gap rule.
            GameObject previewControlsRow = AddDetailRow(48f);
            HorizontalLayoutGroup previewControlsLayout = previewControlsRow.AddComponent<HorizontalLayoutGroup>();
            previewControlsLayout.spacing = 10f;
            previewControlsLayout.childControlWidth = true;
            previewControlsLayout.childControlHeight = true;
            previewControlsLayout.childForceExpandWidth = true;
            previewControlsLayout.childForceExpandHeight = false;
            Button zoomOutButton = CreateButton(previewControlsRow.transform, "−", 20, buttonColor, OnPreviewZoomOut);
            FillRow(zoomOutButton.gameObject);
            Button zoomInButton = CreateButton(previewControlsRow.transform, "+", 20, buttonColor, OnPreviewZoomIn);
            FillRow(zoomInButton.gameObject);
            previewPauseButton = CreateButton(previewControlsRow.transform, "PAUSE", 20, buttonColor, OnPreviewPauseToggle);
            FillRow(previewPauseButton.gameObject);
            previewPauseLabel = previewPauseButton.GetComponentInChildren<Text>();
            // Set from state, not hardcoded: paint/scale taps
            // rebuild the detail without rebuilding the preview,
            // so a paused spin must still read RESUME here.
            UpdatePreviewPauseLabel();

            GameObject nameRow = AddDetailRow(40f);
            Text nameText = CreateText(nameRow.transform, name + "  •  " + origin, 24, titleColor, TextAnchor.MiddleLeft);
            nameText.rectTransform.anchorMin = new Vector2(0f, 0f);
            nameText.rectTransform.anchorMax = new Vector2(1f, 1f);
            nameText.rectTransform.offsetMin = Vector2.zero;
            nameText.rectTransform.offsetMax = Vector2.zero;

            GameObject infoRow = AddDetailRow(64f);
            Text infoText = CreateText(infoRow.transform,
                "FREE — paint, scale, hardpoints, exhaust and export cost nothing. Paint is the Space Commander repaint: three regions for the 7 unpainted SC ships, recolour for everything else (mods always recolour). Applies to this model only — other ships of the same type keep their paint.",
                16, mutedColor, TextAnchor.UpperLeft);
            infoText.rectTransform.anchorMin = new Vector2(0f, 0f);
            infoText.rectTransform.anchorMax = new Vector2(1f, 1f);
            infoText.rectTransform.offsetMin = Vector2.zero;
            infoText.rectTransform.offsetMax = Vector2.zero;

            BuildPaintSection(name);
            BuildScaleSection();
            BuildHardpointsSection(name);
            BuildExhaustSection(name);
            BuildExportSection();
        }

        private void BuildPaintSection(string vehicleName)
        {
            string key = SelectedKey;
            PaintSave saved = VehiclePaintStore.Get(key);
            bool isSc = SelectedIsSc();

            AddSectionLabel("PAINT — " + vehicleName);
            if (isSc)
            {
                AddDetailInfoRow("Three paint regions, like Space Commander: Hull is the main body, Accent the stripes, Panels the secondary plates. Tap a region, then tap a colour.");
                Color hull;
                Color accent;
                Color panels;
                if (saved != null && saved.mode == 0)
                {
                    hull = new Color(saved.r0, saved.g0, saved.b0);
                    accent = new Color(saved.r1, saved.g1, saved.b1);
                    panels = new Color(saved.r2, saved.g2, saved.b2);
                }
                else if (previewRoot == null
                    || !VehiclePaint.TryGetCurrentScColors(previewRoot, out hull, out accent, out panels))
                {
                    hull = VehiclePaint.DefaultHull;
                    accent = VehiclePaint.DefaultAccent;
                    panels = VehiclePaint.DefaultPanels;
                }
                AddPaintSlotRow("HULL", 0, hull);
                AddPaintSlotRow("ACCENT", 1, accent);
                AddPaintSlotRow("PANELS", 2, panels);
            }
            else
            {
                AddDetailInfoRow("Recolour — tap a colour to repaint the ship. The new colour moves the paint toward it while the shading and panel detail stay. Tap 25% / 50% / 75% for a subtler shift.");
                Color target = Color.white;
                float strength = 0f;
                if (saved != null && saved.mode == 1)
                {
                    target = new Color(saved.hueR, saved.hueG, saved.hueB);
                    strength = saved.strength;
                }
                else if (saved != null && saved.mode == 0)
                {
                    // A stale mode-0 paint applies at full strength
                    // (VehiclePaint.ApplyPaint fallback) — show that
                    // colour and strength, not a blank "no paint".
                    target = new Color(saved.r0, saved.g0, saved.b0);
                    strength = 1f;
                }
                GameObject currentRow = AddDetailRow(48f);
                AddRowLabel(currentRow, "COLOUR");
                Button swatch = CreateButton(currentRow.transform, "", 20, target, delegate { });
                AddFixedRight(swatch.gameObject, 120f);
                Text strengthText = CreateText(currentRow.transform,
                    strength <= 0f ? "STRENGTH —" : "STRENGTH " + Mathf.RoundToInt(strength * 100f) + "%",
                    20, textColor, TextAnchor.MiddleRight);
                strengthText.rectTransform.anchorMin = new Vector2(1f, 0f);
                strengthText.rectTransform.anchorMax = new Vector2(1f, 1f);
                strengthText.rectTransform.offsetMin = new Vector2(-260f, 0f);
                strengthText.rectTransform.offsetMax = new Vector2(-132f, 0f);

                GameObject strengthRow = AddDetailRow(48f);
                AddStrengthButtons(strengthRow, saved);
            }

            AddDetailInfoRow("Paint slots — tap a filled slot to load it:");
            GameObject slotRow = AddDetailRow(48f);
            AddSlotButtons(slotRow, key);

            GameObject saveSlotRow = AddDetailRow(48f);
            Button saveSlotButton = CreateButton(saveSlotRow.transform,
                "SAVE TO SLOT " + (paintSelectedSaveSlot + 1), 20, buttonColor, OnPaintSaveToSlot);
            FillRow(saveSlotButton.gameObject);

            AddDetailInfoRow("Colour — tap to paint" + (isSc ? " the selected region:" : ":"));
            // 2026-12-02 (Jesse): the wheel was missing in build #11
            // — the CUSTOM COLOUR row sat after the 4 palette rows,
            // ~1000 px down a detail panel whose viewport shows
            // 468 px, with no scrollbar to say there was more below.
            // It now sits first, before the palette, and the detail
            // scroll has a visible scrollbar (see
            // BuildDetailScrollbar). Opens the shared
            // ColorWheelPicker; APPLY paints exactly like a palette
            // tap on the currently selected region (SC) or the
            // recolour target, keeping the current strength.
            GameObject customRow = AddDetailRow(48f);
            Button customButton = CreateButton(customRow.transform, "CUSTOM COLOUR", 20, buttonColor, OpenColorWheel);
            FillRow(customButton.gameObject);

            for (int rowStart = 0; rowStart < VehiclePaint.Palette.Length; rowStart += 4)
            {
                GameObject paletteRow = AddDetailRow(48f);
                for (int i = rowStart; i < rowStart + 4 && i < VehiclePaint.Palette.Length; i++)
                {
                    Color paletteColor = VehiclePaint.Palette[i];
                    string paletteName = VehiclePaint.PaletteNames[i];
                    Button colorButton = CreateButton(paletteRow.transform, "", 16, paletteColor,
                        delegate { OnPaintPaletteColor(paletteColor, paletteName); });
                    FillRow(colorButton.gameObject);
                }
            }

            GameObject resetRow = AddDetailRow(48f);
            Button resetButton = CreateButton(resetRow.transform, "RESET TO DEFAULT", 20, resetColor, OnPaintReset);
            FillRow(resetButton.gameObject);
        }

        private void BuildScaleSection()
        {
            float scale = SelectedScale();
            AddSectionLabel("SCALE — " + SelectedKey);
            AddDetailInfoRow(SelectedIsMod
                ? "Size for this mod everywhere it appears — hangar, world. The model you are driving right now rescales immediately; others take effect next time they spawn. A mod's own scale from mod.json stays underneath — this multiplies on top of it."
                : "Size for this model everywhere it appears — hangar, world, NPCs. The model you are driving right now rescales immediately; others take effect next time they spawn. SeaQuest at 1.00× is its current 27 m.");

            GameObject sliderRow = AddDetailRow(52f);
            AddRowLabel(sliderRow, "SIZE");
            scaleSlider = CreateSlider(sliderRow.transform);
            scaleSlider.minValue = VehicleScaleStore.MinScale;
            scaleSlider.maxValue = VehicleScaleStore.MaxScale;
            scaleSlider.SetValueWithoutNotify(scale);
            scaleSlider.onValueChanged.AddListener(OnScaleSliderChanged);
            scaleValueText = CreateText(sliderRow.transform, scale.ToString("0.00") + "×", 22, textColor, TextAnchor.MiddleRight);
            scaleValueText.rectTransform.anchorMin = new Vector2(1f, 0f);
            scaleValueText.rectTransform.anchorMax = new Vector2(1f, 1f);
            scaleValueText.rectTransform.offsetMin = new Vector2(-76f, 0f);
            scaleValueText.rectTransform.offsetMax = Vector2.zero;

            GameObject stepperRow = AddDetailRow(48f);
            Button minusButton = CreateButton(stepperRow.transform, "− 0.05", 20, buttonColor, delegate { OnScaleStep(-VehicleScaleStore.Step); });
            FillRow(minusButton.gameObject);
            Button plusButton = CreateButton(stepperRow.transform, "+ 0.05", 20, buttonColor, delegate { OnScaleStep(VehicleScaleStore.Step); });
            FillRow(plusButton.gameObject);
            Button resetScaleButton = CreateButton(stepperRow.transform, "RESET " + VehicleScaleStore.DefaultScaleForKey(SelectedScaleKey).ToString("0.00") + "×", 20, resetColor, OnScaleReset);
            FillRow(resetScaleButton.gameObject);
        }

        // ---------- hardpoints ----------

        private void BuildHardpointsSection(string vehicleName)
        {
            string key = SelectedHardpointKey;
            HardpointSet defaults = SelectedHardpointDefaults();
            HardpointSet effective = VehicleHardpointStore.GetEffective(key, defaults);
            AddSectionLabel("HARDPOINTS — " + vehicleName);
            AddDetailInfoRow("Mount positions in metres, for this model only — base values, so the size multiplier scales them with the model. Guns, missiles and turrets fire from these points. Changes apply next time this model spawns. Engine mounts are recorded for the Shipbuilder and export; the rear flame is built in code. FREE.");
            if (VehicleHardpointStore.HasOverrides(key))
            {
                AddDetailInfoRow("Custom mounts saved for this model — RESET HARDPOINTS below restores the built-in mounts.");
            }

            GameObject groupRow = AddDetailRow(48f);
            HorizontalLayoutGroup groupLayout = groupRow.AddComponent<HorizontalLayoutGroup>();
            groupLayout.spacing = 8f;
            groupLayout.childControlWidth = true;
            groupLayout.childControlHeight = true;
            groupLayout.childForceExpandWidth = true;
            groupLayout.childForceExpandHeight = false;
            for (int group = 0; group < VehicleHardpointStore.GroupCount; group++)
            {
                int groupCopy = group;
                Button groupButton = CreateButton(groupRow.transform,
                    VehicleHardpointStore.GroupName(group), 18,
                    group == hpSelectedGroup ? buttonColor : unselectedColor,
                    delegate { OnHardpointGroup(groupCopy); });
                FillRow(groupButton.gameObject);
            }

            Vector3[] mounts = VehicleHardpointStore.GroupMounts(effective, hpSelectedGroup);
            if (mounts == null || mounts.Length == 0)
            {
                AddDetailInfoRow("No mounts in this group for this model.");
            }
            else
            {
                if (hpSelectedIndex < 0 || hpSelectedIndex >= mounts.Length)
                {
                    hpSelectedIndex = 0;
                }
                GameObject mountRow = AddDetailRow(48f);
                HorizontalLayoutGroup mountLayout = mountRow.AddComponent<HorizontalLayoutGroup>();
                mountLayout.spacing = 8f;
                mountLayout.childControlWidth = true;
                mountLayout.childControlHeight = true;
                mountLayout.childForceExpandWidth = true;
                mountLayout.childForceExpandHeight = false;
                for (int i = 0; i < mounts.Length; i++)
                {
                    int indexCopy = i;
                    Button mountButton = CreateButton(mountRow.transform,
                        (i + 1).ToString(), 20,
                        i == hpSelectedIndex ? buttonColor : unselectedColor,
                        delegate { OnHardpointMount(indexCopy); });
                    FillRow(mountButton.gameObject);
                }
                Vector3 mount = mounts[hpSelectedIndex];
                AddHardpointAxisRow(hpSelectedGroup, hpSelectedIndex, 0, mount);
                AddHardpointAxisRow(hpSelectedGroup, hpSelectedIndex, 1, mount);
                AddHardpointAxisRow(hpSelectedGroup, hpSelectedIndex, 2, mount);
            }

            GameObject resetRow = AddDetailRow(48f);
            Button resetButton = CreateButton(resetRow.transform, "RESET HARDPOINTS", 20, resetColor, OnHardpointReset);
            FillRow(resetButton.gameObject);
        }

        private void AddHardpointAxisRow(int group, int index, int axis, Vector3 mount)
        {
            GameObject row = AddDetailRow(48f);
            HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            string axisName = axis == 0 ? "X" : (axis == 1 ? "Y" : "Z");
            float value = axis == 0 ? mount.x : (axis == 1 ? mount.y : mount.z);
            Text label = CreateText(row.transform, axisName, 20, textColor, TextAnchor.MiddleCenter);
            LayoutElement labelSize = label.gameObject.AddComponent<LayoutElement>();
            labelSize.preferredWidth = 36f;
            Text valueText = CreateText(row.transform, value.ToString("0.00") + " m", 20, textColor, TextAnchor.MiddleCenter);
            LayoutElement valueSize = valueText.gameObject.AddComponent<LayoutElement>();
            valueSize.preferredWidth = 96f;
            float[] steps = new float[] { -0.5f, -0.05f, 0.05f, 0.5f };
            string[] stepLabels = new string[] { "−0.5", "−0.05", "+0.05", "+0.5" };
            for (int i = 0; i < steps.Length; i++)
            {
                float step = steps[i];
                int groupCopy = group;
                int indexCopy = index;
                int axisCopy = axis;
                Button stepButton = CreateButton(row.transform, stepLabels[i], 18, buttonColor,
                    delegate { OnHardpointStep(groupCopy, indexCopy, axisCopy, step); });
                FillRow(stepButton.gameObject);
            }
        }

        private void OnHardpointGroup(int group)
        {
            if (group == hpSelectedGroup)
            {
                return;
            }
            hpSelectedGroup = group;
            hpSelectedIndex = 0;
            RebuildDetail();
        }

        private void OnHardpointMount(int index)
        {
            if (index == hpSelectedIndex)
            {
                return;
            }
            hpSelectedIndex = index;
            RebuildDetail();
        }

        private void OnHardpointStep(int group, int index, int axis, float delta)
        {
            string key = SelectedHardpointKey;
            HardpointSet defaults = SelectedHardpointDefaults();
            HardpointSet effective = VehicleHardpointStore.GetEffective(key, defaults);
            Vector3[] mounts = VehicleHardpointStore.GroupMounts(effective, group);
            if (mounts == null || index < 0 || index >= mounts.Length)
            {
                return;
            }
            Vector3 mount = mounts[index];
            // Snap to the 0.05 m step so the steppers can never
            // disagree about the stored value; clamp to a sane
            // range for a vehicle mount.
            if (axis == 0)
            {
                mount.x = Mathf.Clamp(Mathf.Round((mount.x + delta) * 20f) / 20f, -50f, 50f);
            }
            else if (axis == 1)
            {
                mount.y = Mathf.Clamp(Mathf.Round((mount.y + delta) * 20f) / 20f, -50f, 50f);
            }
            else
            {
                mount.z = Mathf.Clamp(Mathf.Round((mount.z + delta) * 20f) / 20f, -50f, 50f);
            }
            VehicleHardpointStore.SetMount(key, defaults, group, index, mount);
            UpdateRowTag(SelectedKey);
            RebuildDetail();
        }

        private void OnHardpointReset()
        {
            string key = SelectedHardpointKey;
            if (!VehicleHardpointStore.HasOverrides(key))
            {
                return;
            }
            VehicleHardpointStore.Reset(key);
            hpSelectedIndex = 0;
            UpdateRowTag(SelectedKey);
            RebuildDetail();
        }

        // ---------- exhaust ----------

        private void BuildExhaustSection(string vehicleName)
        {
            string key = SelectedExhaustKey;
            VehicleExhaustStore.VehicleExhaustSettings effective = SelectedEffectiveExhaust();
            AddSectionLabel("EXHAUST — " + vehicleName);
            AddDetailInfoRow("Engine exhaust, GoF2 style — bright glowing plumes from the engine nozzles (one plume per engine mount). Colour, shape, length and radius for this model only; the preview shows the flames. Changes apply next time this model spawns. FREE.");
            if (VehicleExhaustStore.HasOverrides(key))
            {
                AddDetailInfoRow("Custom exhaust saved for this model — RESET EXHAUST below restores the defaults"
                    + (SelectedIsMod ? " (or the mod's own mod.json exhaust)." : "."));
            }

            GameObject currentRow = AddDetailRow(48f);
            AddRowLabel(currentRow, "COLOUR");
            Button swatch = CreateButton(currentRow.transform, "", 20, effective.Color, delegate { });
            AddFixedRight(swatch.gameObject, 120f);
            Text hexText = CreateText(currentRow.transform,
                "#" + VehicleExhaustStore.ColorToHex(effective.Color),
                20, textColor, TextAnchor.MiddleRight);
            hexText.rectTransform.anchorMin = new Vector2(1f, 0f);
            hexText.rectTransform.anchorMax = new Vector2(1f, 1f);
            hexText.rectTransform.offsetMin = new Vector2(-260f, 0f);
            hexText.rectTransform.offsetMax = new Vector2(-132f, 0f);

            AddDetailInfoRow("Colour — tap to set the exhaust colour:");
            for (int rowStart = 0; rowStart < VehiclePaint.Palette.Length; rowStart += 4)
            {
                GameObject paletteRow = AddDetailRow(48f);
                for (int i = rowStart; i < rowStart + 4 && i < VehiclePaint.Palette.Length; i++)
                {
                    Color paletteColor = VehiclePaint.Palette[i];
                    Button colorButton = CreateButton(paletteRow.transform, "", 16, paletteColor,
                        delegate { OnExhaustColor(paletteColor); });
                    FillRow(colorButton.gameObject);
                }
            }

            GameObject shapeRow = AddDetailRow(48f);
            HorizontalLayoutGroup shapeLayout = shapeRow.AddComponent<HorizontalLayoutGroup>();
            shapeLayout.spacing = 8f;
            shapeLayout.childControlWidth = true;
            shapeLayout.childControlHeight = true;
            shapeLayout.childForceExpandWidth = true;
            shapeLayout.childForceExpandHeight = false;
            for (int shape = 0; shape < VehicleExhaustStore.ShapeCount; shape++)
            {
                int shapeCopy = shape;
                Button shapeButton = CreateButton(shapeRow.transform,
                    VehicleExhaustStore.ShapeName((VehicleExhaustStore.ExhaustShape)shape), 18,
                    (int)effective.Shape == shape ? buttonColor : unselectedColor,
                    delegate { OnExhaustShape(shapeCopy); });
                FillRow(shapeButton.gameObject);
            }

            AddExhaustStepperRow("LENGTH", effective.Length.ToString("0.00") + " m",
                new float[] { -0.10f, -0.05f, 0.05f, 0.10f },
                new string[] { "\u22120.10", "\u22120.05", "+0.05", "+0.10" },
                delegate (float delta) { OnExhaustLength(delta); });

            AddExhaustStepperRow("RADIUS",
                effective.Radius > 0f
                    ? effective.Radius.ToString("0.00") + " m"
                    : "DERIVED " + CurrentExhaustRadius().ToString("0.00") + " m",
                new float[] { -0.05f, -0.02f, 0.02f, 0.05f },
                new string[] { "\u22120.05", "\u22120.02", "+0.02", "+0.05" },
                delegate (float delta) { OnExhaustRadius(delta); });
            GameObject deriveRow = AddDetailRow(48f);
            Button deriveButton = CreateButton(deriveRow.transform, "DERIVE RADIUS FROM NOZZLE", 20, buttonColor, OnExhaustRadiusDerive);
            FillRow(deriveButton.gameObject);

            GameObject resetRow = AddDetailRow(48f);
            Button resetButton = CreateButton(resetRow.transform, "RESET EXHAUST", 20, resetColor, OnExhaustReset);
            FillRow(resetButton.gameObject);
        }

        private void AddExhaustStepperRow(string label, string value, float[] steps, string[] stepLabels, System.Action<float> onStep)
        {
            GameObject row = AddDetailRow(48f);
            HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            Text labelText = CreateText(row.transform, label, 20, textColor, TextAnchor.MiddleCenter);
            LayoutElement labelSize = labelText.gameObject.AddComponent<LayoutElement>();
            labelSize.preferredWidth = 84f;
            Text valueText = CreateText(row.transform, value, 20, textColor, TextAnchor.MiddleCenter);
            LayoutElement valueSize = valueText.gameObject.AddComponent<LayoutElement>();
            valueSize.preferredWidth = 160f;
            for (int i = 0; i < steps.Length; i++)
            {
                float step = steps[i];
                Button stepButton = CreateButton(row.transform, stepLabels[i], 18, buttonColor,
                    delegate { onStep(step); });
                FillRow(stepButton.gameObject);
            }
        }

        private void OnExhaustColor(Color color)
        {
            VehicleExhaustStore.SetColor(SelectedExhaustKey, SelectedExhaustFallback(), color);
            ApplyExhaustChanged();
        }

        private void OnExhaustShape(int shape)
        {
            VehicleExhaustStore.SetShape(SelectedExhaustKey, SelectedExhaustFallback(),
                (VehicleExhaustStore.ExhaustShape)shape);
            ApplyExhaustChanged();
        }

        private void OnExhaustLength(float delta)
        {
            VehicleExhaustStore.VehicleExhaustSettings effective = SelectedEffectiveExhaust();
            VehicleExhaustStore.SetLength(SelectedExhaustKey, SelectedExhaustFallback(),
                effective.Length + delta);
            ApplyExhaustChanged();
        }

        private void OnExhaustRadius(float delta)
        {
            VehicleExhaustStore.SetRadius(SelectedExhaustKey, SelectedExhaustFallback(),
                CurrentExhaustRadius() + delta);
            ApplyExhaustChanged();
        }

        private void OnExhaustRadiusDerive()
        {
            VehicleExhaustStore.SetRadius(SelectedExhaustKey, SelectedExhaustFallback(), 0f);
            ApplyExhaustChanged();
        }

        private void OnExhaustReset()
        {
            string key = SelectedExhaustKey;
            if (!VehicleExhaustStore.HasOverrides(key))
            {
                return;
            }
            VehicleExhaustStore.Reset(key);
            ApplyExhaustChanged();
        }

        private void ApplyExhaustChanged()
        {
            // The preview rebuilds with the new exhaust (the builders
            // read the store), so the flames show at once. Applies to
            // the driven vehicle next time it spawns (the flame is
            // built at build time — a live rescale is not possible
            // without a rebuild, same as hardpoints).
            UpdateRowTag(SelectedKey);
            RebuildPreview();
            RebuildDetail();
        }

        // ---------- export as mod ----------

        private void BuildExportSection()
        {
            AddSectionLabel("EXPORT MODEL");
            AddDetailInfoRow("Saves this model — paint/seasonal, size, hardpoints and exhaust — as a zip ready to share. Exporting asks for an external folder (your chosen folder is reused; cancel and it falls back to Mods + Downloads/Groundfire). Choose the format: Groundfire mod, Galaxy on Fire 2 pack, or Galaxy on Fire 2 Remake pack. Separate copy; this model is untouched. FREE.");
            if (ExternalFolderIO.IsSupported)
            {
                AddDetailInfoRow(ExternalFolderIO.FolderReady
                    ? "External folder: " + ExternalFolderIO.FolderDisplayName
                        + " (exports go to Groundfire/Mods there)."
                    : "No external folder chosen yet — exporting will ask you to pick one.");
                GameObject folderRow = AddDetailRow(48f);
                Button folderButton = CreateButton(folderRow.transform,
                    "CHOOSE EXPORT FOLDER", 16, buttonColor,
                    delegate
                    {
                        ExternalFolderIO.PickFolder(delegate (bool ok, string msg)
                        {
                            exportStatus = ok
                                ? "External folder set to " + msg + "."
                                : msg;
                            if (this != null)
                            {
                                RebuildDetail();
                            }
                        });
                    });
                FillRow(folderButton.gameObject);
            }
            GameObject exportRow = AddDetailRow(48f);
            Button gfButton = CreateButton(exportRow.transform, "EXPORT GROUNDFIRE", 16, buttonColor,
                delegate { OnExportClicked(ModelExportFormat.Groundfire); });
            Button gof2Button = CreateButton(exportRow.transform, "EXPORT GoF2", 16, buttonColor,
                delegate { OnExportClicked(ModelExportFormat.GalaxyOnFire2); });
            Button remakeButton = CreateButton(exportRow.transform, "EXPORT GoF2 REMAKE", 16, buttonColor,
                delegate { OnExportClicked(ModelExportFormat.GalaxyOnFire2Remake); });
            FillRow(gfButton.gameObject); FillRow(gof2Button.gameObject); FillRow(remakeButton.gameObject);
            if (!string.IsNullOrEmpty(exportStatus))
            {
                AddDetailInfoRow(exportStatus);
            }
        }

        private void OnExportClicked(ModelExportFormat format)
        {
            // Build #481 (Jesse): every export format prompts for
            // an external folder — the already-chosen folder is
            // reused, otherwise the system picker opens first.
            // Cancelling (or a lost grant / write failure) falls
            // back to the existing Mods + Downloads/Groundfire
            // export, so an export is never lost. Selection values
            // are captured now, before the picker opens.
            string baseId = SelectedExportBaseId();
            string displayName = SelectedDisplayName();
            VehicleData data = SelectedData();
            PaintSave paint = VehiclePaintStore.Get(SelectedKey);
            string musicPath = SelectedMusicPath();
            float scale = SelectedScale();
            HardpointSet hardpoints = SelectedEffectiveHardpoints();
            VehicleExhaustStore.VehicleExhaustSettings exhaust =
                SelectedEffectiveExhaust();
            Action<string> run = delegate (string folderNote)
            {
                if (this == null || previewRoot == null)
                {
                    return;
                }
                DoExport(format, baseId, displayName, data, paint,
                    musicPath, scale, hardpoints, exhaust, folderNote);
            };
            if (!ExternalFolderIO.IsSupported)
            {
                run(null);
            }
            else if (ExternalFolderIO.FolderReady)
            {
                run("");
            }
            else
            {
                exportStatus = "Choose an external folder for the export...";
                RebuildDetail();
                ExternalFolderIO.PickFolder(delegate (bool ok, string msg)
                {
                    run(ok ? "" : msg + " Exported to Mods/Downloads instead.");
                });
            }
        }

        private void DoExport(ModelExportFormat format, string baseId,
            string displayName, VehicleData data, PaintSave paint,
            string musicPath, float scale, HardpointSet hardpoints,
            VehicleExhaustStore.VehicleExhaustSettings exhaust,
            string folderNote)
        {
            string message;
            string zipPath;
            bool ok = ModelExporter.Export(baseId, displayName,
                data, previewRoot, paint,
                musicPath, scale, hardpoints,
                exhaust, format, out message, out zipPath);
            if (ok && folderNote != null && folderNote.Length == 0
                && ExternalFolderIO.FolderReady
                && !string.IsNullOrEmpty(zipPath) && File.Exists(zipPath))
            {
                string written = null;
                try
                {
                    written = ExternalFolderIO.WriteExportZip(
                        Path.GetFileName(zipPath), File.ReadAllBytes(zipPath));
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[ModelSettings] External export copy failed: "
                        + e.Message);
                }
                message += written != null
                    ? " Also saved " + written + " to "
                        + ExternalFolderIO.FolderDisplayName + "/Groundfire/Mods."
                    : " External folder copy failed — the Mods/Downloads copy above still stands.";
            }
            else if (ok && !string.IsNullOrEmpty(folderNote))
            {
                message += " " + folderNote;
            }
            exportStatus = message;
            if (ok)
            {
                // The new mod is in the list now (Scan ran in the
                // exporter); rebuild the list, keeping the scroll
                // position where it was.
                float scroll = listScroll != null ? listScroll.verticalNormalizedPosition : 1f;
                RebuildList();
                if (listScroll != null)
                {
                    listScroll.verticalNormalizedPosition = scroll;
                }
            }
            RebuildDetail();
        }

        // ---------- paint handlers (same store, same system as the hangar) ----------

        // Colour the wheel starts on: the selected SC region's
        // current colour, else the recolour target (white when
        // unpainted) — so opening the wheel never jumps the paint.
        private Color CurrentPaintColor()
        {
            string key = SelectedKey;
            PaintSave saved = VehiclePaintStore.Get(key);
            bool isSc = SelectedIsSc();
            if (isSc)
            {
                if (saved != null && saved.mode == 0)
                {
                    return paintSelectedSlot == 0 ? new Color(saved.r0, saved.g0, saved.b0)
                        : paintSelectedSlot == 1 ? new Color(saved.r1, saved.g1, saved.b1)
                        : new Color(saved.r2, saved.g2, saved.b2);
                }
                Color hull;
                Color accent;
                Color panels;
                if (previewRoot != null
                    && VehiclePaint.TryGetCurrentScColors(previewRoot, out hull, out accent, out panels))
                {
                    return paintSelectedSlot == 0 ? hull : paintSelectedSlot == 1 ? accent : panels;
                }
                return paintSelectedSlot == 0 ? VehiclePaint.DefaultHull
                    : paintSelectedSlot == 1 ? VehiclePaint.DefaultAccent
                    : VehiclePaint.DefaultPanels;
            }
            if (saved != null && saved.mode == 1)
            {
                return new Color(saved.hueR, saved.hueG, saved.hueB);
            }
            if (saved != null && saved.mode == 0)
            {
                return new Color(saved.r0, saved.g0, saved.b0);
            }
            return Color.white;
        }

        private void OpenColorWheel()
        {
            if (menuObj == null)
            {
                return;
            }
            ColorWheelPicker.Show(menuObj.transform, CurrentPaintColor(), delegate (Color picked)
            {
                OnPaintPaletteColor(picked, "custom colour", true);
            });
        }

        private void OnPaintPaletteColor(Color color, string colorName, bool preserveStrength = false)
        {
            string key = SelectedKey;
            PaintSave paint = VehiclePaintStore.Get(key);
            bool isSc = SelectedIsSc();
            if (isSc)
            {
                if (paint == null || paint.mode != 0)
                {
                    Color hull;
                    Color accent;
                    Color panels;
                    if (previewRoot == null
                        || !VehiclePaint.TryGetCurrentScColors(previewRoot, out hull, out accent, out panels))
                    {
                        hull = VehiclePaint.DefaultHull;
                        accent = VehiclePaint.DefaultAccent;
                        panels = VehiclePaint.DefaultPanels;
                    }
                    paint = new PaintSave();
                    paint.mode = 0;
                    paint.r0 = hull.r;
                    paint.g0 = hull.g;
                    paint.b0 = hull.b;
                    paint.r1 = accent.r;
                    paint.g1 = accent.g;
                    paint.b1 = accent.b;
                    paint.r2 = panels.r;
                    paint.g2 = panels.g;
                    paint.b2 = panels.b;
                }
                if (paintSelectedSlot == 0)
                {
                    paint.r0 = color.r;
                    paint.g0 = color.g;
                    paint.b0 = color.b;
                }
                else if (paintSelectedSlot == 1)
                {
                    paint.r1 = color.r;
                    paint.g1 = color.g;
                    paint.b1 = color.b;
                }
                else
                {
                    paint.r2 = color.r;
                    paint.g2 = color.g;
                    paint.b2 = color.b;
                }
            }
            else
            {
                // A palette tap is a full-strength repaint; the
                // strength buttons dial it back afterwards. A wheel
                // APPLY keeps the strength already set — the wheel
                // is a colour picker, not a strength reset.
                float keepStrength = (preserveStrength && paint != null && paint.mode == 1)
                    ? paint.strength : 1f;
                if (paint == null || paint.mode != 1)
                {
                    paint = new PaintSave();
                    paint.mode = 1;
                }
                paint.hueR = color.r;
                paint.hueG = color.g;
                paint.hueB = color.b;
                paint.strength = keepStrength;
            }
            VehiclePaintStore.Set(key, paint);
            ApplyPreviewPaint();
            RebuildDetail();
        }

        private void OnPaintStrength(float strength)
        {
            string key = SelectedKey;
            PaintSave paint = VehiclePaintStore.Get(key);
            if (paint == null || paint.mode != 1)
            {
                return;
            }
            paint.strength = Mathf.Clamp01(strength);
            VehiclePaintStore.Set(key, paint);
            ApplyPreviewPaint();
            RebuildDetail();
        }

        private void OnPaintSlotTapped(int slot)
        {
            paintSelectedSaveSlot = Mathf.Clamp(slot, 0, VehiclePaintStore.SlotCount - 1);
            string key = SelectedKey;
            PaintSave slotPaint = VehiclePaintStore.GetSlot(key, paintSelectedSaveSlot);
            if (slotPaint == null)
            {
                RebuildDetail();
                return;
            }
            // Loading a slot makes it the active paint: store a copy,
            // so later tweaks never mutate the saved slot.
            PaintSave active = slotPaint.Clone();
            VehiclePaintStore.Set(key, active);
            ApplyPreviewPaint();
            RebuildDetail();
        }

        private void OnPaintSaveToSlot()
        {
            string key = SelectedKey;
            PaintSave active = VehiclePaintStore.Get(key);
            if (active == null)
            {
                return;
            }
            VehiclePaintStore.SetSlot(key, paintSelectedSaveSlot, active);
            RebuildDetail();
        }

        private void OnPaintReset()
        {
            string key = SelectedKey;
            if (!VehiclePaintStore.Clear(key))
            {
                return;
            }
            // Rebuilding the preview restores the staged default
            // materials — the runtime paint clones and textures go
            // with the old build. The saved slots are NOT touched,
            // so a saved paint can be reloaded afterwards.
            RebuildPreview();
            RebuildDetail();
        }

        // ---------- scale handlers ----------

        private void OnScaleSliderChanged(float value)
        {
            float snapped = Mathf.Round(value / VehicleScaleStore.Step) * VehicleScaleStore.Step;
            snapped = Mathf.Clamp(snapped, VehicleScaleStore.MinScale, VehicleScaleStore.MaxScale);
            if (Mathf.Approximately(snapped, SelectedScale()))
            {
                if (scaleValueText != null)
                {
                    scaleValueText.text = snapped.ToString("0.00") + "×";
                }
                return;
            }
            ApplyScale(snapped);
        }

        private void OnScaleStep(float delta)
        {
            ApplyScale(SelectedScale() + delta);
        }

        private void OnScaleReset()
        {
            VehicleScaleStore.ResetScale(SelectedScaleKey);
            ApplyScaleChanged();
        }

        private void ApplyScale(float scale)
        {
            VehicleScaleStore.SetScale(SelectedScaleKey, scale);
            ApplyScaleChanged();
        }

        private void ApplyScaleChanged()
        {
            // The preview rebuilds at the new size (the builders
            // apply the stored scale, and the camera reframes).
            RebuildPreview();
            // The model being driven right now rescales in place —
            // root scale only, no rebuild, so position, health and
            // loadout are untouched. Other copies take the new size
            // next time they spawn.
            if (IsCurrentSelection())
            {
                float scale = SelectedScale();
                GameManager.Instance.PlayerVehicle.transform.localScale = new Vector3(scale, scale, scale);
            }
            // The list row shows the scale tag; the detail shows the
            // new slider value. The list is NOT rebuilt, so the
            // scroll position stays put.
            UpdateRowTag(SelectedKey);
            RebuildDetail();
        }

        // ---------- UI construction ----------

        private readonly Dictionary<VehicleOrigin.OriginCategory, Button> chipButtons = new Dictionary<VehicleOrigin.OriginCategory, Button>();

        private void BuildUI()
        {
            GameObject canvasObj = new GameObject("ModelSettingsMenuCanvas");
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            menuObj = new GameObject("ModelSettings", typeof(RectTransform));
            menuObj.transform.SetParent(canvasObj.transform, false);
            RectTransform menuRect = menuObj.GetComponent<RectTransform>();
            menuRect.anchorMin = Vector2.zero;
            menuRect.anchorMax = Vector2.one;
            menuRect.offsetMin = Vector2.zero;
            menuRect.offsetMax = Vector2.zero;
            Image menuDim = menuObj.AddComponent<Image>();
            menuDim.color = new Color(0f, 0f, 0f, 0.70f);

            GameObject panelGO = new GameObject("ModelSettingsPanel", typeof(RectTransform));
            panelGO.transform.SetParent(menuObj.transform, false);
            Image panelImage = panelGO.AddComponent<Image>();
            panelImage.color = panelColor;
            RectTransform panelRect = panelGO.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(PanelWidth, PanelHeight);

            Text title = CreateText(panelGO.transform, "MODEL SETTINGS", 32, titleColor, TextAnchor.MiddleLeft);
            PlacePanel(title.rectTransform, 16f, 600f, 12f, 52f);

            BuildFilterChips(panelGO.transform);

            // 2026-12-03 (Jesse, build #78): the ownership chip row
            // takes the second row (y 100–136), so the list and detail
            // scroll areas start at y 148 instead of 104.
            ScrollRect listArea;
            listArea = BuildScrollArea(panelGO.transform, 16f, 372f, 148f, 628f, out listContent);
            listScroll = listArea;
            BuildListScrollbar(panelGO.transform, listArea);
            ScrollRect detailArea = BuildScrollArea(panelGO.transform, 440f, 1084f, 148f, 572f, out detailContent);
            BuildDetailScrollbar(panelGO.transform, detailArea);

            Button closeButton = CreateButton(panelGO.transform, "CLOSE", 22, buttonColor, OnCloseClicked);
            PlacePanel(closeButton.GetComponent<RectTransform>(), 884f, 1084f, 584f, 628f);

            BuildPreviewCamera();
        }

        private void BuildFilterChips(Transform panel)
        {
            // Every category, including Imported mods — the list
            // holds built-ins and mod vehicles together.
            float x = 16f;
            foreach (VehicleOrigin.OriginCategory category in VehicleOrigin.FilterCategories)
            {
                string label = VehicleOrigin.Label(category);
                float width = Mathf.Max(64f, label.Length * 8f + 20f);
                VehicleOrigin.OriginCategory categoryCopy = category;
                Button chip = CreateButton(panel, label, 18, unselectedColor,
                    delegate { OnFilterChip(categoryCopy); });
                PlacePanel(chip.GetComponent<RectTransform>(), x, x + width, 56f, 92f);
                chipButtons[category] = chip;
                x += width + 8f;
            }
            // 2026-12-03 (Jesse, build #78): second row — the
            // ownership filter (All vehicles / Owned / For Sale).
            // The origin row already ends 144 px past the panel's
            // right edge, so the ownership chips cannot join it.
            // Fixed widths sized for three-digit counts ("All
            // vehicles (299)"), so a count change never moves a
            // chip; labels are refreshed with live counts in
            // RebuildList (called on every Show and filter change).
            float ox = 16f;
            VehicleOrigin.OwnershipFilter[] ownershipFilters = new VehicleOrigin.OwnershipFilter[]
            {
                VehicleOrigin.OwnershipFilter.All,
                VehicleOrigin.OwnershipFilter.Owned,
                VehicleOrigin.OwnershipFilter.ForSale
            };
            float[] ownershipWidths = new float[] { 170f, 120f, 140f };
            CountOwnership(out int ownedCount, out int forSaleCount);
            for (int i = 0; i < ownershipFilters.Length; i++)
            {
                VehicleOrigin.OwnershipFilter filter = ownershipFilters[i];
                VehicleOrigin.OwnershipFilter filterCopy = filter;
                Button chip = CreateButton(panel, OwnershipChipLabel(filter, ownedCount, forSaleCount), 18, unselectedColor,
                    delegate { OnOwnershipChip(filterCopy); });
                PlacePanel(chip.GetComponent<RectTransform>(), ox, ox + ownershipWidths[i], 100f, 136f);
                ownershipChipButtons[filter] = chip;
                ox += ownershipWidths[i] + 8f;
            }
            RebuildFilterChips();
        }

        private void RebuildFilterChips()
        {
            foreach (KeyValuePair<VehicleOrigin.OriginCategory, Button> pair in chipButtons)
            {
                SetToggleButton(pair.Value, pair.Key == selectedCategory);
            }
            foreach (KeyValuePair<VehicleOrigin.OwnershipFilter, Button> pair in ownershipChipButtons)
            {
                SetToggleButton(pair.Value, pair.Key == selectedOwnershipFilter);
            }
        }

        // 2026-12-03 (Jesse, build #78): the ownership chip labels
        // with live counts. Called from RebuildList, which runs on
        // every Show and every filter change, so a vehicle bought or
        // sold in the garage is counted correctly the next time this
        // menu opens. The chips were created with fixed widths sized
        // for three-digit counts, so the text never overflows them.
        private void RefreshOwnershipChipLabels()
        {
            CountOwnership(out int ownedCount, out int forSaleCount);
            foreach (KeyValuePair<VehicleOrigin.OwnershipFilter, Button> pair in ownershipChipButtons)
            {
                Text labelText = pair.Value.GetComponentInChildren<Text>();
                if (labelText != null)
                {
                    labelText.text = OwnershipChipLabel(pair.Key, ownedCount, forSaleCount);
                }
            }
        }

        private static string OwnershipChipLabel(VehicleOrigin.OwnershipFilter filter, int ownedCount, int forSaleCount)
        {
            switch (filter)
            {
                case VehicleOrigin.OwnershipFilter.Owned: return "Owned (" + ownedCount + ")";
                case VehicleOrigin.OwnershipFilter.ForSale: return "For Sale (" + forSaleCount + ")";
                default: return "All vehicles (" + (ownedCount + forSaleCount) + ")";
            }
        }

        // 2026-12-03 (Jesse, build #78): live owned / for-sale totals
        // across the whole roster — all 299 built-ins plus installed
        // mods. Ownership is derived from the live owned lists, so
        // the counts follow buy/sell exactly.
        private void CountOwnership(out int ownedCount, out int forSaleCount)
        {
            ownedCount = 0;
            forSaleCount = 0;
            foreach (VehicleId id in Roster())
            {
                if (IsOwned(id))
                {
                    ownedCount++;
                }
                else
                {
                    forSaleCount++;
                }
            }
            for (int i = 0; i < ModManager.Mods.Count; i++)
            {
                ModVehicleDef def = ModManager.Mods[i];
                if (def == null)
                {
                    continue;
                }
                if (ModManager.IsOwned(def.Id))
                {
                    ownedCount++;
                }
                else
                {
                    forSaleCount++;
                }
            }
        }

        /// <summary>Live ownership for a built-in (same source as the
        /// garage's IsOwned): the save's owned-vehicles list.
        /// Null-safe before GameManager exists.</summary>
        private static bool IsOwned(VehicleId id)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.OwnedVehicles == null)
            {
                return false;
            }
            for (int i = 0; i < gm.OwnedVehicles.Count; i++)
            {
                if (gm.OwnedVehicles[i] != null && gm.OwnedVehicles[i].id == id)
                {
                    return true;
                }
            }
            return false;
        }

        private void BuildPreviewCamera()
        {
            previewRT = new RenderTexture(800, 300, 16, RenderTextureFormat.ARGB32);
            previewRT.Create();

            GameObject camGO = new GameObject("ModelSettingsPreviewCamera");
            camGO.transform.SetParent(transform, false);
            camGO.transform.position = PreviewOrigin;
            previewCamera = camGO.AddComponent<Camera>();
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = new Color(0.07f, 0.08f, 0.10f, 1f);
            previewCamera.cullingMask = 1 << PreviewLayer;
            previewCamera.targetTexture = previewRT;
            previewCamera.nearClipPlane = 0.3f;
            previewCamera.farClipPlane = 500f;
            previewCamera.enabled = false;

            // Key light riding with the camera (a child, so its angle
            // stays relative to the view while FramePreviewCamera aims
            // the camera itself). The scene sun also lights the
            // preview layer; this is the fill that keeps the shadow
            // side readable.
            GameObject lightGO = new GameObject("PreviewKeyLight");
            lightGO.transform.SetParent(camGO.transform, false);
            lightGO.transform.localRotation = Quaternion.Euler(50f, -30f, 0f);
            Light key = lightGO.AddComponent<Light>();
            key.type = LightType.Directional;
            key.cullingMask = 1 << PreviewLayer;
            key.intensity = 1.1f;
            key.color = new Color(1f, 0.96f, 0.88f, 1f);
        }

        // ---------- scroll areas + rows ----------

        // The garage's proven scroll pattern (GarageUI.BuildContentScroll):
        // RectMask2D, never a stencil Mask — the stencil path drew
        // nothing on Jesse's phone (fix3). Viewport Image stays (alpha
        // 0) as the drag / raycast target.
        private ScrollRect BuildScrollArea(Transform parent, float xMin, float xMax,
            float yTop, float yBottom, out Transform content)
        {
            GameObject scrollGO = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect));
            scrollGO.transform.SetParent(parent, false);
            PlacePanel(scrollGO.GetComponent<RectTransform>(), xMin, xMax, yTop, yBottom);
            ScrollRect scroll = scrollGO.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            GameObject viewportGO = new GameObject("Viewport", typeof(RectTransform));
            viewportGO.transform.SetParent(scrollGO.transform, false);
            RectTransform viewportRect = viewportGO.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            Image viewportImage = viewportGO.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0f);
            viewportGO.AddComponent<RectMask2D>();

            GameObject contentGO = new GameObject("Content", typeof(RectTransform));
            contentGO.transform.SetParent(viewportGO.transform, false);
            RectTransform contentRect = contentGO.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 0f);
            VerticalLayoutGroup contentLayout = contentGO.AddComponent<VerticalLayoutGroup>();
            contentLayout.spacing = 8f;
            contentLayout.padding = new RectOffset(4, 4, 4, 4);
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            ContentSizeFitter fitter = contentGO.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewportRect;
            scroll.content = contentRect;
            content = contentGO.transform;
            return scroll;
        }

        // Visible scrollbar for the model list (2026-12-01, Jesse):
        // the list holds ~260 rows but had no scrollbar, so users
        // didn't know it scrolled. The track lives in the gutter
        // between the list (ends 372) and the detail panel, which
        // shifts right to 440 to make room. The list itself is
        // untouched — narrowing it would have pushed the row name
        // text (fixed 12..220 box) into the right-aligned tag text.
        // "SCROLL" sits horizontally above the track: a rotated
        // label was considered, but there is no rotated-text
        // pattern in the UI code, and the horizontal word reads
        // clearly at phone size. Always visible (Permanent) —
        // auto-hide would defeat the point.
        private void BuildListScrollbar(Transform panel, ScrollRect listArea)
        {
            Text scrollLabel = CreateText(panel, "SCROLL", 13, titleColor, TextAnchor.MiddleCenter);
            PlacePanel(scrollLabel.rectTransform, 376f, 436f, 148f, 174f);

            GameObject barGO = new GameObject("ListScrollbar", typeof(RectTransform));
            barGO.transform.SetParent(panel, false);
            Image trackImage = barGO.AddComponent<Image>();
            trackImage.color = unselectedColor;
            PlacePanel(barGO.GetComponent<RectTransform>(), 392f, 424f, 178f, 628f);
            Scrollbar scrollbar = barGO.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.transition = Selectable.Transition.None;

            GameObject slidingGO = new GameObject("Sliding Area", typeof(RectTransform));
            slidingGO.transform.SetParent(barGO.transform, false);
            RectTransform slidingRect = slidingGO.GetComponent<RectTransform>();
            slidingRect.anchorMin = Vector2.zero;
            slidingRect.anchorMax = Vector2.one;
            slidingRect.offsetMin = Vector2.zero;
            slidingRect.offsetMax = Vector2.zero;

            GameObject handleGO = new GameObject("Handle", typeof(RectTransform));
            handleGO.transform.SetParent(slidingGO.transform, false);
            Image handleImage = handleGO.AddComponent<Image>();
            handleImage.color = buttonColor;
            RectTransform handleRect = handleGO.GetComponent<RectTransform>();
            handleRect.anchorMin = Vector2.zero;
            handleRect.anchorMax = Vector2.one;
            handleRect.offsetMin = Vector2.zero;
            handleRect.offsetMax = Vector2.zero;
            scrollbar.handleRect = handleRect;
            scrollbar.targetGraphic = handleImage;

            listArea.verticalScrollbar = scrollbar;
            listArea.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        }

        // Visible scrollbar for the detail panel (2026-12-02,
        // Jesse): same story as the list — the PAINT section's
        // CUSTOM COLOUR row sat ~1000 px down a 468 px viewport
        // with no scrollbar, so the wheel looked missing in
        // build #11. Same pattern as BuildListScrollbar: gold
        // SCROLL label above a dark track with an orange handle,
        // living in the 16 px gutter right of the detail panel
        // (440..1084, panel is 1100 wide). Always visible
        // (Permanent) — auto-hide would defeat the point.
        private void BuildDetailScrollbar(Transform panel, ScrollRect detailArea)
        {
            Text scrollLabel = CreateText(panel, "SCROLL", 13, titleColor, TextAnchor.MiddleCenter);
            PlacePanel(scrollLabel.rectTransform, 1044f, 1100f, 148f, 174f);

            GameObject barGO = new GameObject("DetailScrollbar", typeof(RectTransform));
            barGO.transform.SetParent(panel, false);
            Image trackImage = barGO.AddComponent<Image>();
            trackImage.color = unselectedColor;
            PlacePanel(barGO.GetComponent<RectTransform>(), 1088f, 1100f, 178f, 572f);
            Scrollbar scrollbar = barGO.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.transition = Selectable.Transition.None;

            GameObject slidingGO = new GameObject("Sliding Area", typeof(RectTransform));
            slidingGO.transform.SetParent(barGO.transform, false);
            RectTransform slidingRect = slidingGO.GetComponent<RectTransform>();
            slidingRect.anchorMin = Vector2.zero;
            slidingRect.anchorMax = Vector2.one;
            slidingRect.offsetMin = Vector2.zero;
            slidingRect.offsetMax = Vector2.zero;

            GameObject handleGO = new GameObject("Handle", typeof(RectTransform));
            handleGO.transform.SetParent(slidingGO.transform, false);
            Image handleImage = handleGO.AddComponent<Image>();
            handleImage.color = buttonColor;
            RectTransform handleRect = handleGO.GetComponent<RectTransform>();
            handleRect.anchorMin = Vector2.zero;
            handleRect.anchorMax = Vector2.one;
            handleRect.offsetMin = Vector2.zero;
            handleRect.offsetMax = Vector2.zero;
            scrollbar.handleRect = handleRect;
            scrollbar.targetGraphic = handleImage;

            detailArea.verticalScrollbar = scrollbar;
            detailArea.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        }

        private GameObject AddDetailRow(float height)
        {
            GameObject rowGO = new GameObject("DetailRow", typeof(RectTransform));
            rowGO.transform.SetParent(detailContent, false);
            LayoutElement size = rowGO.AddComponent<LayoutElement>();
            size.minHeight = height;
            size.flexibleWidth = 1f;
            return rowGO;
        }

        private void AddSectionLabel(string text)
        {
            GameObject row = AddDetailRow(30f);
            Text label = CreateText(row.transform, text, 20, mutedColor, TextAnchor.MiddleLeft);
            label.rectTransform.anchorMin = new Vector2(0f, 0f);
            label.rectTransform.anchorMax = new Vector2(1f, 1f);
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
        }

        private void AddDetailInfoRow(string text)
        {
            GameObject row = AddDetailRow(68f);
            Text info = CreateText(row.transform, text, 16, mutedColor, TextAnchor.UpperLeft);
            info.rectTransform.anchorMin = new Vector2(0f, 0f);
            info.rectTransform.anchorMax = new Vector2(1f, 1f);
            info.rectTransform.offsetMin = Vector2.zero;
            info.rectTransform.offsetMax = Vector2.zero;
        }

        private void AddPaintSlotRow(string label, int slot, Color color)
        {
            GameObject row = AddDetailRow(48f);
            string rowLabel = slot == paintSelectedSlot ? "▶ " + label : label;
            Text slotText = CreateText(row.transform, rowLabel, 20, textColor, TextAnchor.MiddleLeft);
            slotText.rectTransform.anchorMin = new Vector2(0f, 0f);
            slotText.rectTransform.anchorMax = new Vector2(0f, 1f);
            slotText.rectTransform.offsetMin = Vector2.zero;
            slotText.rectTransform.offsetMax = new Vector2(200f, 0f);
            int slotCopy = slot;
            Button swatch = CreateButton(row.transform, "", 20, color, delegate
            {
                paintSelectedSlot = slotCopy;
                RebuildDetail();
            });
            AddFixedRight(swatch.gameObject, 120f);
        }

        private void AddStrengthButtons(GameObject row, PaintSave saved)
        {
            HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            float[] steps = new float[] { 0.25f, 0.5f, 0.75f, 1f };
            for (int i = 0; i < steps.Length; i++)
            {
                float step = steps[i];
                bool active = saved != null
                    && ((saved.mode == 1 && Mathf.Approximately(saved.strength, step))
                        || (saved.mode == 0 && Mathf.Approximately(step, 1f)));
                Button stepButton = CreateButton(row.transform,
                    Mathf.RoundToInt(step * 100f) + "%", 20,
                    active ? buttonColor : unselectedColor,
                    delegate { OnPaintStrength(step); });
                FillRow(stepButton.gameObject);
            }
        }

        private void AddSlotButtons(GameObject row, string key)
        {
            HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            for (int s = 0; s < VehiclePaintStore.SlotCount; s++)
            {
                int slotCopy = s;
                bool filled = VehiclePaintStore.IsSlotFilled(key, s);
                bool selected = s == paintSelectedSaveSlot;
                Button slotButton = CreateButton(row.transform,
                    (s + 1).ToString() + (filled ? " ●" : ""), 20,
                    selected ? buttonColor : unselectedColor,
                    delegate { OnPaintSlotTapped(slotCopy); });
                FillRow(slotButton.gameObject);
            }
        }

        private Button CreateListRow(Transform parent, string name, string tag)
        {
            GameObject go = new GameObject("ModelRow", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = unselectedColor;
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = unselectedColor;
            colors.highlightedColor = new Color(0.25f, 0.25f, 0.28f, 1f);
            colors.pressedColor = buttonPressed;
            button.colors = colors;
            button.onClick.AddListener(AudioManager.PlayClick);
            LayoutElement size = go.AddComponent<LayoutElement>();
            size.minHeight = 44f;
            size.flexibleWidth = 1f;

            Text nameText = CreateText(go.transform, name, 18, textColor, TextAnchor.MiddleLeft);
            nameText.rectTransform.anchorMin = new Vector2(0f, 0f);
            nameText.rectTransform.anchorMax = new Vector2(0f, 1f);
            nameText.rectTransform.offsetMin = new Vector2(12f, 0f);
            nameText.rectTransform.offsetMax = new Vector2(220f, 0f);

            Text tagText = CreateText(go.transform, tag, 16, mutedColor, TextAnchor.MiddleRight);
            tagText.rectTransform.anchorMin = new Vector2(1f, 0f);
            tagText.rectTransform.anchorMax = new Vector2(1f, 1f);
            tagText.rectTransform.offsetMin = new Vector2(-140f, 0f);
            tagText.rectTransform.offsetMax = new Vector2(-12f, 0f);
            return button;
        }

        private void UpdateRowTag(string key)
        {
            // A scale / hardpoint change only touches this one row's
            // tag — the list is NOT rebuilt, so the scroll position
            // stays put. The row key is the selection key: the
            // VehicleId string for a built-in, "mod:<id>" for a mod.
            Button row;
            if (!rowButtons.TryGetValue(key, out row) || row == null)
            {
                return;
            }
            // The tag is the second Text child (name is first).
            Text[] texts = row.GetComponentsInChildren<Text>();
            if (texts.Length < 2)
            {
                return;
            }
            string origin;
            string scaleKey;
            string hardpointKey;
            string exhaustKey;
            if (key.StartsWith("mod:"))
            {
                string modId = key.Substring(4);
                origin = VehicleOrigin.Label(VehicleOrigin.OriginCategory.ImportedMods);
                scaleKey = VehicleScaleStore.KeyForMod(modId);
                hardpointKey = VehicleHardpointStore.KeyForMod(modId);
                exhaustKey = VehicleExhaustStore.KeyForMod(modId);
            }
            else
            {
                VehicleId id;
                if (!Enum.TryParse<VehicleId>(key, out id))
                {
                    return;
                }
                origin = VehicleOrigin.Label(VehicleOrigin.CategoryFor(id));
                scaleKey = VehicleScaleStore.KeyFor(id);
                hardpointKey = VehicleHardpointStore.KeyFor(id);
                exhaustKey = VehicleExhaustStore.KeyFor(id);
            }
            texts[1].text = RowTag(origin, scaleKey, hardpointKey, exhaustKey);
        }

        // ---------- small layout helpers ----------

        // Top-anchored placement inside the 1100x640 panel: x from
        // the panel's left edge, y down from the panel top.
        private static void PlacePanel(RectTransform rect, float xMin, float xMax, float yTop, float yBottom)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(xMin, -yTop);
            rect.sizeDelta = new Vector2(xMax - xMin, yBottom - yTop);
        }

        private void AddRowLabel(GameObject row, string text)
        {
            Text label = CreateText(row.transform, text, 20, textColor, TextAnchor.MiddleLeft);
            label.rectTransform.anchorMin = new Vector2(0f, 0f);
            label.rectTransform.anchorMax = new Vector2(0f, 1f);
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = new Vector2(100f, 0f);
        }

        // Fixed-width control pinned to a row's right edge (12 px margin).
        private static void AddFixedRight(GameObject go, float width)
        {
            RectTransform rect = go.GetComponent<RectTransform>();
            if (rect == null)
            {
                return;
            }
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = new Vector2(-width - 12f, 0f);
            rect.offsetMax = new Vector2(-12f, 0f);
        }

        // A child of a HorizontalLayoutGroup row: share the row width.
        private static void FillRow(GameObject go)
        {
            LayoutElement size = go.GetComponent<LayoutElement>();
            if (size == null)
            {
                size = go.AddComponent<LayoutElement>();
            }
            size.flexibleWidth = 1f;
        }

        private RawImage CreatePreviewImage(Transform parent)
        {
            GameObject go = new GameObject("PreviewImage", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RawImage image = go.AddComponent<RawImage>();
            image.color = Color.white;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return image;
        }

        private static void ClearChildren(Transform parent)
        {
            if (parent == null)
            {
                return;
            }
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Destroy(parent.GetChild(i).gameObject);
            }
        }

        // Selected toggle = bright orange, unselected = dark (same
        // toggle language as OptionsMenu).
        private void SetToggleButton(Button button, bool selected)
        {
            if (button == null)
            {
                return;
            }
            Color color = selected ? buttonColor : unselectedColor;
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = color;
            }
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = selected ? buttonHighlighted : new Color(0.25f, 0.25f, 0.28f, 1f);
            colors.pressedColor = buttonPressed;
            button.colors = colors;
        }

        // One slider: track / fill / handle, orange fill, no art
        // assets (OptionsMenu's slider, without its label row — the
        // caller places the label and the value readout).
        private Slider CreateSlider(Transform parent)
        {
            GameObject sliderGO = new GameObject("ScaleSlider", typeof(RectTransform));
            sliderGO.transform.SetParent(parent, false);
            RectTransform sliderRect = sliderGO.GetComponent<RectTransform>();
            sliderRect.anchorMin = new Vector2(0f, 0f);
            sliderRect.anchorMax = new Vector2(1f, 1f);
            sliderRect.offsetMin = new Vector2(108f, 6f);
            sliderRect.offsetMax = new Vector2(-84f, -6f);

            Slider slider = sliderGO.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            slider.transition = Selectable.Transition.None;

            GameObject bgGO = new GameObject("Background", typeof(RectTransform));
            bgGO.transform.SetParent(sliderGO.transform, false);
            Image bgImage = bgGO.AddComponent<Image>();
            bgImage.color = sliderTrackColor;
            RectTransform bgRect = bgGO.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            GameObject fillAreaGO = new GameObject("FillArea", typeof(RectTransform));
            fillAreaGO.transform.SetParent(sliderGO.transform, false);
            RectTransform fillAreaRect = fillAreaGO.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = Vector2.zero;
            fillAreaRect.anchorMax = Vector2.one;
            fillAreaRect.offsetMin = new Vector2(8f, 6f);
            fillAreaRect.offsetMax = new Vector2(-8f, -6f);

            GameObject fillGO = new GameObject("Fill", typeof(RectTransform));
            fillGO.transform.SetParent(fillAreaGO.transform, false);
            Image fillImage = fillGO.AddComponent<Image>();
            fillImage.color = sliderFillColor;
            RectTransform fillRect = fillGO.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            slider.fillRect = fillRect;

            GameObject handleAreaGO = new GameObject("HandleArea", typeof(RectTransform));
            handleAreaGO.transform.SetParent(sliderGO.transform, false);
            RectTransform handleAreaRect = handleAreaGO.GetComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(8f, 6f);
            handleAreaRect.offsetMax = new Vector2(-8f, -6f);

            GameObject handleGO = new GameObject("Handle", typeof(RectTransform));
            handleGO.transform.SetParent(handleAreaGO.transform, false);
            Image handleImage = handleGO.AddComponent<Image>();
            handleImage.color = textColor;
            RectTransform handleRect = handleGO.GetComponent<RectTransform>();
            handleRect.anchorMin = new Vector2(0f, 0.5f);
            handleRect.anchorMax = new Vector2(0f, 0.5f);
            handleRect.pivot = new Vector2(0.5f, 0.5f);
            handleRect.sizeDelta = new Vector2(30f, 44f);
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImage;

            return slider;
        }

        private static Font UiFont()
        {
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private static Text CreateText(Transform parent, string content, int fontSize, Color color, TextAnchor anchor)
        {
            GameObject go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Text text = go.AddComponent<Text>();
            text.font = UiFont();
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = anchor;
            text.text = content;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(Transform parent, string label, int fontSize, Color color, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject("Button", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = buttonHighlighted;
            colors.pressedColor = buttonPressed;
            button.colors = colors;
            button.onClick.AddListener(AudioManager.PlayClick);
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }

            Text labelText = CreateText(go.transform, label, fontSize, textColor, TextAnchor.MiddleCenter);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return button;
        }

        /// <summary>Drag-to-rotate for the Model Settings preview
        /// (2026-12-03, Jesse, build #57): sits on the preview
        /// image itself, so a drag starting on the model rotates
        /// it instead of scrolling the detail panel — the
        /// ScrollRect only sees drags that start outside the
        /// preview. Same IPointerDown / IDrag / IPointerUp idiom
        /// as MobileControls.JoystickHandler and
        /// HUD.TrackerRowTapHandler.</summary>
        private class PreviewDragHandler : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            public ModelSettingsMenu owner;

            public void OnPointerDown(PointerEventData eventData)
            {
                if (owner != null)
                {
                    owner.OnPreviewDragBegin(eventData);
                }
            }

            public void OnDrag(PointerEventData eventData)
            {
                if (owner != null)
                {
                    owner.OnPreviewDrag(eventData);
                }
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (owner != null)
                {
                    owner.OnPreviewDragEnd(eventData);
                }
            }
        }
    }
}
