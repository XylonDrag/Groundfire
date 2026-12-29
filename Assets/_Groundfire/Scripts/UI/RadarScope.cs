using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Radar scope (2026-12-05, build #130, Jesse — "When on land,
    /// or in space, add a radar that does the same thing as the
    /// sonar"). The sonar (#129, running in parallel) is a live
    /// scope while diving; the radar is the same thing on land and
    /// in space: the player at the centre, live blips at their true
    /// relative bearing and distance, each labelled with what it is.
    ///
    /// Behaviour:
    /// - Shows on land (driving), in atmospheric flight, and in
    ///   space. Hides while diving (the sonar covers the water) and
    ///   with no player vehicle. The HUD is shared, so both worlds
    ///   get it with no world gating anywhere.
    /// - Heading-up: the player's forward is up on the scope; the
    ///   blip offset is the target's position rotated into the
    ///   player's frame, so bearing is relative, not absolute.
    ///   Altitude is ignored (2D radar) — an air NPC at 180 m
    ///   plots by its ground position, like a real radar.
    /// - Ranges: 2,500 m on land (covers every town's nearest
    ///   neighbour — the widest nearest-town gap is Stonepeak to
    ///   Canopy, 2,088 m) and 10,000 m in space (covers the
    ///   station, the traffic box, the asteroid belt and the
    ///   drifters from anywhere in the space area, and the station
    ///   is findable from afar).
    /// - Land targets: towns, mine stations, jump gates, the space
    ///   station and the moon station (range-filtered), NPCs
    ///   (ground + air + police + water + moon, current world),
    ///   land/sky animals and mine creatures. Water kinds are
    ///   skipped on land (the sonar covers them).
    /// - Space targets: the space station, traffic ships,
    ///   asteroids, space creatures, the world gate, the ground
    ///   gate and the moon station (all range-filtered), plus
    ///   towns (range-filtered — they are real objects in range).
    ///   NpcSpawner NPCs are NOT plotted in space: they are
    ///   atmosphere-bound (they never leave the 15–180 m band),
    ///   so in space they would be 8 km of ground noise — the
    ///   traffic ships are the NPC ships up here.
    /// - Labels: the nearest 12 blips carry their name on the
    ///   scope (de-overlapped vertically, like the station
    ///   markers); the nearest 6 also get a list row with name +
    ///   exact distance. Every in-range target gets a dot; the
    ///   header shows the in-range contact count. Dots are
    ///   colour-coded by category (town/station gold, gate cyan,
    ///   NPC white — hostile red, police blue — animal green,
    ///   traffic pale blue-grey, asteroid grey, space creature
    ///   purple, wingman bright green (build #262, Jesse — GoF2
    ///   friendly green dots, plotted in land AND space since
    ///   wingmen follow the player everywhere).
    /// - Refreshes every 0.2 s (the RefreshReadouts cadence), from
    ///   live game state only — no canned targets. Reuses pooled
    ///   blips/labels and caller-filled snapshot lists, so a
    ///   refresh allocates nothing but the NPC list GetLiveNpcs
    ///   already builds (the target lock builds it too).
    ///
    /// Unification point for the landing agent: build129/ has no
    /// notes yet (the sonar agent is still running), so this scope
    /// is standalone. The sonar and the radar share the same
    /// heading-up polar plot — a future pass can extract one shared
    /// ScopePlot component; landing order is #129 first, then #130.
    /// </summary>
    public class RadarScope : MonoBehaviour
    {
        private static RadarScope instance;

        public static void EnsureExists()
        {
            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("RadarScope");
            instance = go.AddComponent<RadarScope>();
        }

        // Panel rect at 1280x720 (bottom-left origin): x 256-460,
        // y 210-380 — the same free rect the sonar uses (its panel
        // is identical; the two are never visible together). It
        // clears every button by >= 10 px in ALL SIX control
        // schemes: GoF2 BRAKE / Space Commander TARGET right edge
        // 246 (panel starts 256), DIVE / ASCEND bottoms 390
        // (panel top 380), LOOK / USE / DOCK tops 200 (panel
        // bottom 210), TargetPanel left edge 470 (panel right
        // 460), garage prompt top 193 (17 px below the panel
        // bottom), joystick right edge 118. The first version sat
        // at x 130-460 and OVERLAPPED the GoF2 BRAKE / SC TARGET
        // button at (204,340) while driving/flying — the panel was
        // moved right at landing (2026-12-05) to the sonar's free
        // rect; the scope kept its 65 px radius and the list
        // column now shows the exact distance only (names live on
        // the scope labels). See hud_layout_check.py PANELS
        // ("Radar panel") and check 7, which enforces this.
        // The radial option grids (stunt mains) are modal — their
        // full-screen dim covers the HUD while open, so the panel
        // being under them is the same as every other HUD element.
        private const float PanelX = 256f;
        private const float PanelY = 210f;
        private const float PanelW = 204f;
        private const float PanelH = 170f;

        private const float LandRange = 2500f;
        private const float SpaceRange = 10000f;
        private const float RefreshInterval = 0.2f;

        // Scope square local (8, 12)-(138, 142); centre (73, 77);
        // radius 65 px = the range. List column local x 142-196
        // (exact distance only, 12pt — names live on the scope
        // labels; a "Name — dist" row cannot fit the 54 px column).
        private const float ScopeCentreX = 73f;
        private const float ScopeCentreY = 77f;
        private const float ScopeRadius = 65f;
        private const float ListX = 142f;
        private const float ListW = 54f;

        private const int MaxBlips = 48;
        private const int MaxLabels = 12;
        private const int MaxListRows = 6;
        private const float LabelMinGap = 11f;
        private const int LabelMaxChars = 8;
        private const float LabelW = 56f;
        private const float LabelH = 16f;

        private static readonly Color PanelColor = new Color(0.05f, 0.06f, 0.09f, 0.62f);
        private static readonly Color TextColor = new Color(0.93f, 0.93f, 0.90f, 1f);
        private static readonly Color AccentColor = new Color(1f, 0.72f, 0.15f, 1f);
        private static readonly Color TownColor = new Color(1f, 0.72f, 0.15f, 1f);
        private static readonly Color GateColor = new Color(0.15f, 0.85f, 1f, 1f);
        private static readonly Color NpcColor = new Color(0.93f, 0.93f, 0.90f, 1f);
        private static readonly Color HostileColor = new Color(1f, 0.25f, 0.15f, 1f);
        private static readonly Color PoliceColor = new Color(0.25f, 0.65f, 1f, 1f);
        private static readonly Color AnimalColor = new Color(0.25f, 0.85f, 0.30f, 1f);
        private static readonly Color TrafficColor = new Color(0.75f, 0.78f, 0.82f, 1f);
        private static readonly Color AsteroidColor = new Color(0.60f, 0.60f, 0.62f, 1f);
        private static readonly Color SpaceCreatureColor = new Color(0.70f, 0.45f, 1f, 1f);
        // 2026-12-08 (build #262, Jesse): wingmen plot as friendly
        // GREEN dots (GoF2 — "friendly green dots to any scanner"),
        // distinct from neutral NPC white, hostile red, police blue
        // and animal green. Brighter than the animal green above
        // (0.25, 0.85, 0.30) so a wingman never reads as an animal.
        private static readonly Color WingmanColor = new Color(0.15f, 1.00f, 0.35f, 1f);
        private static readonly Color ScopeLineColor = new Color(1f, 1f, 1f, 0.25f);
        private static readonly Color ScopeFrameColor = new Color(1f, 1f, 1f, 0.35f);

        private static readonly TownId[] TerranMineTowns = new TownId[]
        {
            TownId.MineCentral, TownId.MineWestDrift, TownId.MineEastDrift,
        };

        private struct Contact
        {
            public string Name;
            public Vector3 Position;
            public Color Color;
            public float DistXZ;
            // Build #527 (v519, Jesse): Vex is always visible
            // on radar — priority contacts sort first, are
            // never cut by the blip cap, and plot at the scope
            // edge even beyond radar range.
            public bool Priority;
        }

        private GameObject panel;
        private Text titleText;
        private Text[] listTexts = new Text[MaxListRows];
        private Image[] dotImages = new Image[MaxBlips];
        private RectTransform[] dotRects = new RectTransform[MaxBlips];
        private Text[] labelTexts = new Text[MaxBlips];
        private RectTransform[] labelRects = new RectTransform[MaxBlips];
        private float refreshTimer;

        private readonly List<Contact> contacts = new List<Contact>();
        private readonly List<CreatureSpawner.CreatureSnapshot> creatureSnapshots =
            new List<CreatureSpawner.CreatureSnapshot>();
        private readonly List<SpaceTraffic.TrafficShipSnapshot> trafficSnapshots =
            new List<SpaceTraffic.TrafficShipSnapshot>();
        private readonly List<SpaceAsteroids.AsteroidSnapshot> asteroidSnapshots =
            new List<SpaceAsteroids.AsteroidSnapshot>();
        private readonly List<SpaceCreatures.DrifterSnapshot> drifterSnapshots =
            new List<SpaceCreatures.DrifterSnapshot>();
        private readonly float[] labelYs = new float[MaxLabels];
        private readonly int[] labelOrder = new int[MaxLabels];
        private readonly float[] scopeXs = new float[MaxBlips];
        private readonly float[] scopeYs = new float[MaxBlips];

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            TryBuildPanel();
        }

        private void Update()
        {
            if (panel == null)
            {
                if (!TryBuildPanel())
                {
                    return;
                }
            }
            refreshTimer += Time.unscaledDeltaTime;
            if (refreshTimer >= RefreshInterval)
            {
                refreshTimer = 0f;
                Refresh();
            }
        }

        private bool TryBuildPanel()
        {
            if (!HUD.IsCreated)
            {
                return false;
            }
            Canvas canvas = HUD.Instance.HudCanvas;
            if (canvas == null)
            {
                return false;
            }
            BuildPanel(canvas.transform);
            return true;
        }

        private void BuildPanel(Transform canvasTransform)
        {
            panel = new GameObject("RadarPanel");
            panel.transform.SetParent(canvasTransform, false);
            Image panelImage = panel.AddComponent<Image>();
            panelImage.color = PanelColor;
            panelImage.raycastTarget = false;
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.zero;
            panelRect.pivot = Vector2.zero;
            panelRect.anchoredPosition = new Vector2(PanelX, PanelY);
            panelRect.sizeDelta = new Vector2(PanelW, PanelH);

            titleText = CreateText(panel.transform, "RadarTitle", "RADAR", 16,
                AccentColor, TextAnchor.MiddleLeft);
            RectTransform titleRect = titleText.rectTransform;
            titleRect.anchorMin = Vector2.zero;
            titleRect.anchorMax = Vector2.zero;
            titleRect.anchoredPosition = new Vector2(8f, 150f);
            titleRect.sizeDelta = new Vector2(188f, 18f);

            // Scope square frame + cross lines (2 px, faint white).
            AddLine(panel.transform, "ScopeFrameTop", 8f, 140f, 130f, 2f, ScopeFrameColor);
            AddLine(panel.transform, "ScopeFrameBottom", 8f, 12f, 130f, 2f, ScopeFrameColor);
            AddLine(panel.transform, "ScopeFrameLeft", 8f, 12f, 2f, 130f, ScopeFrameColor);
            AddLine(panel.transform, "ScopeFrameRight", 136f, 12f, 2f, 130f, ScopeFrameColor);
            AddLine(panel.transform, "ScopeCrossH", 8f, 76f, 130f, 2f, ScopeLineColor);
            AddLine(panel.transform, "ScopeCrossV", 72f, 12f, 2f, 130f, ScopeLineColor);

            // Player marker: a white diamond at the scope centre.
            GameObject diamond = new GameObject("PlayerMarker");
            diamond.transform.SetParent(panel.transform, false);
            Image diamondImage = diamond.AddComponent<Image>();
            diamondImage.color = Color.white;
            diamondImage.raycastTarget = false;
            RectTransform diamondRect = diamond.GetComponent<RectTransform>();
            diamondRect.anchorMin = Vector2.zero;
            diamondRect.anchorMax = Vector2.zero;
            diamondRect.anchoredPosition = new Vector2(ScopeCentreX - 5f, ScopeCentreY - 5f);
            diamondRect.sizeDelta = new Vector2(10f, 10f);
            diamondRect.rotation = Quaternion.Euler(0f, 0f, 45f);

            // Pooled blips + labels (built once, repositioned per
            // refresh — no per-frame allocations).
            for (int i = 0; i < MaxBlips; i++)
            {
                GameObject dot = new GameObject("RadarDot" + i);
                dot.transform.SetParent(panel.transform, false);
                Image dotImage = dot.AddComponent<Image>();
                dotImage.raycastTarget = false;
                dotImages[i] = dotImage;
                dotRects[i] = dot.GetComponent<RectTransform>();
                dotRects[i].anchorMin = Vector2.zero;
                dotRects[i].anchorMax = Vector2.zero;
                dotRects[i].sizeDelta = new Vector2(10f, 10f);
                dot.SetActive(false);

                Text label = CreateText(panel.transform, "RadarLabel" + i,
                    string.Empty, 12, TextColor, TextAnchor.MiddleLeft);
                labelTexts[i] = label;
                labelRects[i] = label.rectTransform;
                labelRects[i].anchorMin = Vector2.zero;
                labelRects[i].anchorMax = Vector2.zero;
                labelRects[i].sizeDelta = new Vector2(LabelW, LabelH);
                label.gameObject.SetActive(false);
            }

            // Nearest-target list rows (exact distance only —
            // names live on the scope labels; the 54 px column
            // cannot fit "Name — dist").
            for (int i = 0; i < MaxListRows; i++)
            {
                Text row = CreateText(panel.transform, "RadarRow" + i,
                    string.Empty, 12, TextColor, TextAnchor.MiddleLeft);
                RectTransform rowRect = row.rectTransform;
                rowRect.anchorMin = Vector2.zero;
                rowRect.anchorMax = Vector2.zero;
                rowRect.anchoredPosition = new Vector2(ListX, 14f + i * 22f);
                rowRect.sizeDelta = new Vector2(ListW, 20f);
                listTexts[i] = row;
            }

            panel.SetActive(false);
        }

        private static void AddLine(Transform parent, string name,
            float x, float y, float w, float h, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(w, h);
        }

        private static Text CreateText(Transform parent, string name, string content,
            int fontSize, Color color, TextAnchor anchor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = anchor;
            text.text = content;
            text.raycastTarget = false;
            return text;
        }

        private void Refresh()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                HidePanel();
                return;
            }
            VehicleController vehicle = gameManager.PlayerVehicle;
            if (vehicle == null)
            {
                HidePanel();
                return;
            }
            // Diving hides the radar — the sonar (#129) covers the
            // water. Everything else (driving, flying, space) shows
            // it; atmospheric flight is the land regime.
            if (vehicle.IsDiving)
            {
                HidePanel();
                return;
            }
            // 2026-12-05 (build #163, Jesse): RADAR toggle — the
            // radar box hides while MobileControls.RadarHidden is
            // set. The contacts are re-collected live on the next
            // refresh (every 0.2 s), so the scope is current the
            // moment it is shown again. Gated here, so the
            // restored state lands on the first refresh after the
            // HUD is created.
            if (MobileControls.RadarHidden)
            {
                HidePanel();
                return;
            }

            bool inSpace = JumpGateSystem.IsInSpace;
            float range = inSpace ? SpaceRange : LandRange;
            WorldId world = GameManager.CurrentWorld;
            Vector3 playerPos = vehicle.transform.position;
            float playerYaw = vehicle.transform.eulerAngles.y;

            contacts.Clear();
            if (inSpace)
            {
                CollectSpace(world);
            }
            else
            {
                CollectLand(world);
            }
            // 2026-12-08 (build #262, Jesse): wingmen plot in BOTH
            // regimes — they follow the player everywhere (air /
            // space / land / water surface), unlike NpcSpawner
            // NPCs, which are atmosphere-bound and are NOT plotted
            // in space (see CollectSpace).
            CollectWingmen(playerPos);

            // Nearest first; the range filter then just walks off
            // the end of the sorted list.
            contacts.Sort(CompareContact);
            int inRange = 0;
            while (inRange < contacts.Count
                && (contacts[inRange].Priority
                    || contacts[inRange].DistXZ <= range))
            {
                inRange++;
            }
            int shown = Mathf.Min(inRange, MaxBlips);
            int labelled = Mathf.Min(shown, MaxLabels);

            // Heading-up: rotate the world offset into the player's
            // frame (forward = up on the scope).
            Quaternion invRot = Quaternion.Inverse(Quaternion.Euler(0f, playerYaw, 0f));
            for (int i = 0; i < shown; i++)
            {
                Vector3 rel = contacts[i].Position - playerPos;
                Vector3 local = invRot * rel;
                float sx = local.x / range * ScopeRadius;
                float sy = local.z / range * ScopeRadius;
                float mag = Mathf.Sqrt(sx * sx + sy * sy);
                if (mag > ScopeRadius)
                {
                    sx *= ScopeRadius / mag;
                    sy *= ScopeRadius / mag;
                }
                scopeXs[i] = sx;
                scopeYs[i] = sy;

                dotRects[i].anchoredPosition = new Vector2(
                    ScopeCentreX + sx - 5f, ScopeCentreY + sy - 5f);
                dotImages[i].color = contacts[i].Color;
                dotImages[i].gameObject.SetActive(true);
            }
            for (int i = shown; i < MaxBlips; i++)
            {
                dotImages[i].gameObject.SetActive(false);
                labelTexts[i].gameObject.SetActive(false);
            }

            // Scope labels for the nearest few, de-overlapped
            // vertically (same shape as the station markers).
            for (int i = 0; i < labelled; i++)
            {
                labelOrder[i] = i;
                labelYs[i] = ScopeCentreY + scopeYs[i];
            }
            for (int a = 0; a < labelled; a++)
            {
                for (int b = a + 1; b < labelled; b++)
                {
                    if (labelYs[labelOrder[b]] < labelYs[labelOrder[a]])
                    {
                        int t = labelOrder[a];
                        labelOrder[a] = labelOrder[b];
                        labelOrder[b] = t;
                    }
                }
            }
            float prevY = -1000f;
            for (int k = 0; k < labelled; k++)
            {
                int i = labelOrder[k];
                float y = labelYs[i];
                if (y < prevY + LabelMinGap)
                {
                    y = prevY + LabelMinGap;
                }
                y = Mathf.Clamp(y, 20f, 134f);
                labelYs[i] = y;
                prevY = y;
            }
            for (int i = 0; i < labelled; i++)
            {
                Text label = labelTexts[i];
                label.text = TruncateName(contacts[i].Name);
                label.color = contacts[i].Color;
                if (scopeXs[i] > 0f)
                {
                    // Dot on the right half — label to its left so
                    // it never runs into the list column.
                    label.alignment = TextAnchor.MiddleRight;
                    labelRects[i].anchoredPosition = new Vector2(
                        ScopeCentreX + scopeXs[i] - 8f - LabelW, labelYs[i] - LabelH * 0.5f);
                }
                else
                {
                    label.alignment = TextAnchor.MiddleLeft;
                    labelRects[i].anchoredPosition = new Vector2(
                        ScopeCentreX + scopeXs[i] + 8f, labelYs[i] - LabelH * 0.5f);
                }
                label.gameObject.SetActive(true);
            }
            for (int i = labelled; i < MaxBlips; i++)
            {
                labelTexts[i].gameObject.SetActive(false);
            }

            // Nearest-target list (exact distance; names are on
            // the scope labels).
            int rows = Mathf.Min(shown, MaxListRows);
            for (int i = 0; i < rows; i++)
            {
                listTexts[i].text = FormatDistance(contacts[i].DistXZ);
                listTexts[i].color = contacts[i].Color;
            }
            for (int i = rows; i < MaxListRows; i++)
            {
                listTexts[i].text = string.Empty;
            }

            titleText.text = inSpace ? "RADAR · SPACE · 10 km" : "RADAR · LAND · 2.5 km";
            panel.SetActive(true);
        }

        private void HidePanel()
        {
            if (panel != null)
            {
                panel.SetActive(false);
            }
        }

        private static int CompareContact(Contact a, Contact b)
        {
            if (a.Priority != b.Priority)
            {
                return a.Priority ? -1 : 1;
            }
            return a.DistXZ.CompareTo(b.DistXZ);
        }

        private void AddContact(string name, Vector3 pos, Color color, Vector3 playerPos,
            bool priority = false)
        {
            Vector3 rel = pos - playerPos;
            float dist = Mathf.Sqrt(rel.x * rel.x + rel.z * rel.z);
            contacts.Add(new Contact
            {
                Name = name,
                Position = pos,
                Color = color,
                DistXZ = dist,
                Priority = priority,
            });
        }

        // 2026-12-06 (build #174): the space station's short
        // radar name per world — "Binon Station" (Terran),
        // N'arrki (Vossk), Zhar'vox (Void), matching the DEST /
        // KAHDOR long names and the garage headers. The Void
        // station reuses the Vossk mesh re-skinned pink.
        // 2026-12-07 (build #210): Mars reads "Lowell" — the
        // Mars station is the Binon mesh, but Binon is the
        // Terran station's name.
        // 2026-12-08 (build #257): the new worlds read their
        // station names — "Nivelian Station" / "Midorian
        // Station" / "Pirate Outpost", matching the DEST long
        // names (TargetLockSystem) and the garage headers
        // (GarageUI.DisplayTownName). The ground towns Nehébru
        // and Var Hastra share the stations' names, so the
        // stations take the distinct "<World> Station" form —
        // otherwise DEST would list "Nehébru" twice (Ground +
        // Space). "Pirate Outpost" is a proposal — the outpost
        // has no town of its own.
        private static string StationNameFor(WorldId world)
        {
            // build #390 (Dune system): "<Planet> Station",
            // never Binon.
            if (WorldData.IsGenericPlanetWorld(world))
            {
                return DuneData.NameFor(world) + " Station";
            }
            if (world == WorldId.Void)
            {
                return "Zhar'vox";
            }
            if (world == WorldId.Mars)
            {
                return "Lowell";
            }
            if (world == WorldId.Nivelian)
            {
                return "Nivelian Station";
            }
            if (world == WorldId.Midorian)
            {
                return "Midorian Station";
            }
            if (world == WorldId.Pirate)
            {
                return "Pirate Outpost";
            }
            if (world == WorldId.Kaamo)
            {
                // 2026-12-09 (build #308): the Kaamo Club station
                // is named after the club, not "Binon Station" —
                // the fall-through below was showing Binon's name
                // on a Kaamo radar contact. Once the player has
                // won the club (all five pirate outposts and their
                // wings destroyed), the radar marks it as theirs.
                return KaamoPirateOutposts.IsOwned ? "Kaamo Club (Yours)" : "Kaamo Club";
            }
            return world == WorldId.Vossk ? "N'arrki" : "Binon Station";
        }

        private void CollectLand(WorldId world)
        {
            GameManager gameManager = GameManager.Instance;
            Vector3 playerPos = gameManager.PlayerVehicle.transform.position;

            TownId[] towns = WorldData.GroundTownsFor(world);
            for (int i = 0; i < towns.Length; i++)
            {
                AddContact(MissionText.TownName(towns[i]),
                    WorldData.TownPos(towns[i]), TownColor, playerPos);
            }
            // 2026-12-07 (build #202 — Jesse: no mine in Vossk
            // or Void): mine contacts only in Terran — the other
            // worlds have no mine, so there is nothing to plot
            // (the old code plotted the Terran mine towns in
            // every non-Vossk world, including Void).
            if (world == WorldId.Terran)
            {
                for (int i = 0; i < TerranMineTowns.Length; i++)
                {
                    AddContact(MissionText.TownName(TerranMineTowns[i]),
                        WorldData.TownPos(TerranMineTowns[i]), TownColor, playerPos);
                }
            }
            AddContact("Space Gate",
                JumpGateSystem.GroundGatePositionFor(world), GateColor, playerPos);
            AddContact("Return Gate",
                JumpGateSystem.ReturnGatePositionFor(world), GateColor, playerPos);
            // 2026-12-05 (build #148 — Void homeworld): the Void
            // station is "Void Station" (Vossk mesh re-skinned
            // pink — no GoF2 Void station mesh exists in-tree);
            // the old two-way ternary labelled it "Binon
            // Station" for any non-Vossk world (build #145 flag).
            // No moon in Void, so no Moon Station contact there
            // either — PadPositionFor(Void) is arithmetic only,
            // no station object exists at it.
            // 2026-12-06 (build #186 — Martian Prime): no moon
            // in Mars either — same exclusion.
            // Build #359: radar plots the dock point — the
            // station mesh's bounds centre, not its crown/root.
            // v600 (Jesse): no space station in the Stranger
            // System — no phantom station contact there.
            if (world != WorldId.StrangerThings)
            {
                AddContact(StationNameFor(world),
                    StationMaterials.StationDockPositionFor(world), TownColor, playerPos);
            }
            if (world != WorldId.Void && world != WorldId.Mars && !WorldData.IsGenericPlanetWorld(world))
            {
                AddContact("Moon Station",
                    MoonStation.PadPositionFor(world), TownColor, playerPos);
            }

            NpcSpawner spawner = NpcSpawner.InstanceFor(world);
            if (spawner != null)
            {
                List<NpcAI> live = spawner.GetLiveNpcs();
                for (int i = 0; i < live.Count; i++)
                {
                    NpcAI npc = live[i];
                    if (npc == null || npc.transform == null
                        || npc.IsHiddenOutsideSpace)
                    {
                        continue;
                    }
                    VehicleData data = VehicleData.Get(npc.Vehicle);
                    string name = data != null && !string.IsNullOrEmpty(data.DisplayName)
                        ? data.DisplayName : npc.Vehicle.ToString();
                    Color color = npc.IsPolice ? PoliceColor
                        : (npc.IsHostile ? HostileColor : NpcColor);
                    // Build #527 (v519, Jesse): Vex always
                    // visible on radar — named VEX, purple like
                    // his Flying Car, priority blip.
                    if (npc.IsVex)
                    {
                        AddContact("VEX", npc.transform.position,
                            new Color(0.75f, 0.30f, 1f, 1f), playerPos, true);
                    }
                    else
                    {
                        AddContact(name, npc.transform.position, color, playerPos);
                    }
                }
            }

            creatureSnapshots.Clear();
            CreatureSpawner.CollectLiveCreatures(world, creatureSnapshots);
            for (int i = 0; i < creatureSnapshots.Count; i++)
            {
                CreatureSpawner.CreatureSnapshot s = creatureSnapshots[i];
                if (s.InWater)
                {
                    continue;
                }
                AddContact(s.Name, s.Position, AnimalColor, playerPos);
            }
        }

        private void CollectSpace(WorldId world)
        {
            // Build #415 (Jesse): Spectral Filter Omega plots
            // the space area's plasma clouds on the radar.
            if (EquipmentEffects.SpectralTier() >= 3)
            {
                List<Vector3> clouds =
                    EquipmentSystems.PlasmaRadarContacts();
                Vector3 pp = GameManager.Instance != null
                    && GameManager.Instance.PlayerVehicle != null
                    ? GameManager.Instance.PlayerVehicle
                        .transform.position : Vector3.zero;
                for (int i = 0; i < clouds.Count; i++)
                {
                    AddContact("Plasma Cloud", clouds[i],
                        new Color(0.45f, 0.85f, 1f), pp);
                }
            }
            GameManager gameManager = GameManager.Instance;
            Vector3 playerPos = gameManager.PlayerVehicle.transform.position;

            // 2026-12-05 (build #148 — Void homeworld): "Void
            // Station" — see the CollectLand note above. No moon
            // in Void, so no Moon Station contact here either.
            // 2026-12-06 (build #186 — Martian Prime): no moon
            // in Mars either.
            // Build #359: radar plots the dock point — the
            // station mesh's bounds centre, not its crown/root.
            // v600 (Jesse): no space station in the Stranger
            // System — no phantom station contact there.
            if (world != WorldId.StrangerThings)
            {
                AddContact(StationNameFor(world),
                    StationMaterials.StationDockPositionFor(world), TownColor, playerPos);
            }
            if (SpaceEnvironment.IsTerranCarrierArea(world))
            {
                // 2026-12-25 (Jesse): the dockable Terran Carrier.
                AddContact("Terran Carrier",
                    SpaceEnvironment.TerranCarrierCentreFor(world),
                    TownColor, playerPos);
            }
            if (SpaceEnvironment.IsVosskBattleshipArea(world))
            {
                // 2026-12-25 (Jesse): the dockable Vossk Battleship.
                AddContact("Vossk Battleship",
                    SpaceEnvironment.VosskBattleshipCentreFor(world),
                    TownColor, playerPos);
            }
            if (world != WorldId.Void && world != WorldId.Mars && !WorldData.IsGenericPlanetWorld(world))
            {
                AddContact("Moon Station",
                    MoonStation.PadPositionFor(world), TownColor, playerPos);
            }
            // 2026-12-06 (build #172 — Terran<->Void pair):
            // TWO inter-world rings per world now (pair-A + the
            // second link) — plot both, pair-A first, so the
            // radar never hides the direct Terran<->Void ring.
            Vector3[] worldGates = JumpGateSystem.InterWorldGatePositionsFor(world);
            for (int i = 0; i < worldGates.Length; i++)
            {
                AddContact("World Gate",
                    worldGates[i], GateColor, playerPos);
            }
            AddContact("Space Gate",
                JumpGateSystem.GroundGatePositionFor(world), GateColor, playerPos);

            TownId[] towns = WorldData.GroundTownsFor(world);
            for (int i = 0; i < towns.Length; i++)
            {
                AddContact(MissionText.TownName(towns[i]),
                    WorldData.TownPos(towns[i]), TownColor, playerPos);
            }

            trafficSnapshots.Clear();
            SpaceTraffic.CollectShips(world, trafficSnapshots);
            for (int i = 0; i < trafficSnapshots.Count; i++)
            {
                AddContact("Traffic Ship", trafficSnapshots[i].Position,
                    TrafficColor, playerPos);
            }

            asteroidSnapshots.Clear();
            SpaceAsteroids.CollectAsteroids(world, asteroidSnapshots);
            for (int i = 0; i < asteroidSnapshots.Count; i++)
            {
                AddContact("Asteroid " + asteroidSnapshots[i].Class,
                    asteroidSnapshots[i].Position, AsteroidColor, playerPos);
            }

            drifterSnapshots.Clear();
            SpaceCreatures.CollectDrifters(world, drifterSnapshots);
            for (int i = 0; i < drifterSnapshots.Count; i++)
            {
                AddContact(PrettyDrifterName(drifterSnapshots[i].Name),
                    drifterSnapshots[i].Position, SpaceCreatureColor, playerPos);
            }
        }

        // 2026-12-08 (build #262, Jesse): wingmen plot as friendly
        // GREEN dots (GoF2 — "friendly green dots to any scanner"),
        // distinct from neutral (white), hostile (red) and police
        // (blue) NPCs. Wingmen follow the player in every regime,
        // so this runs in both the land and the space pass (called
        // from Refresh, after CollectLand / CollectSpace). The live
        // list comes from WingmanManager (Worker C):
        // GetLiveWingmen() returns the live wingmen as NpcAI,
        // modelled on NpcSpawner.GetLiveNpcs(). INTEGRATION POINT:
        // if Worker C names the accessor differently, this is the
        // one call to reconcile — the rest of this file only needs
        // a Transform + position per live wingman.
        private void CollectWingmen(Vector3 playerPos)
        {
            List<NpcAI> live = WingmanManager.GetLiveWingmen();
            if (live == null)
            {
                return;
            }
            for (int i = 0; i < live.Count; i++)
            {
                NpcAI wingman = live[i];
                if (wingman == null || wingman.transform == null)
                {
                    continue;
                }
                AddContact("Wingman", wingman.transform.position, WingmanColor, playerPos);
            }
        }

        private static string PrettyDrifterName(string modelName)
        {
            if (modelName == "SpaceWhale")
            {
                return "Space Whale";
            }
            if (modelName == "VoidJellyfish")
            {
                return "Void Jellyfish";
            }
            return modelName;
        }

        private static string TruncateName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return string.Empty;
            }
            if (name.Length <= LabelMaxChars)
            {
                return name;
            }
            return name.Substring(0, LabelMaxChars - 1) + "…";
        }

        private static string FormatDistance(float metres)
        {
            if (metres < 1000f)
            {
                return Mathf.RoundToInt(metres) + " m";
            }
            return (metres / 1000f).ToString("0.0") + " km";
        }
    }
}
