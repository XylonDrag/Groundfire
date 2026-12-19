using UnityEngine;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Story section (build #418, v410; chronology build #419,
    /// v411; Dune system build #420, v412 staged; Jesse
    /// 2026-12-19): opened from the main menu STORY
    /// button. Keith T. Maxwell's bio and the entire story in
    /// chronological order — Galaxy on Fire 1, the thirty-five
    /// year jump into Galaxy on Fire 2 and the supernova
    /// mission, Alliances in the Shroud Nebula, Galaxy on Fire 3
    /// Manticore in Neox, five years married to Carla, the
    /// recently discovered Dune system and Arrakis (revealed
    /// by the Ginoya supernova and the collapse of the Void
    /// wormholes; little is known about it), the Dustlands
    /// adventure, and the Void Boss dragon secretly
    /// constructed to destroy every system known to man — only
    /// Keith can defeat it and stop the apocalypse. Scrollable
    /// panel in the CreditsUI pattern
    /// (one Text per paragraph, well under the UI vertex limit).
    ///
    /// PLAY (Jesse follow-up): the British female voice Paloma
    /// reads the entire storyline aloud — a pre-recorded narration
    /// clip (Resources/Audio/StoryNarration, generated with the
    /// Paloma voice from exactly the text below) played on this
    /// panel's own AudioSource. The button reads STOP while it
    /// plays; closing the panel stops it. Menu music drops very low (not off)
    /// under the narration and returns after. If the clip is missing the
    /// button greys out and the text still reads fine.
    /// </summary>
    public class StoryMenuUI : MonoBehaviour
    {
        private static StoryMenuUI instance;
        public static StoryMenuUI Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("StoryMenuUI");
                    instance = go.AddComponent<StoryMenuUI>();
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }

        public bool IsShowing { get; private set; }

        public const string NarrationPath = "Audio/StoryNarration";

        private struct StoryChunk
        {
            public readonly bool Heading;
            public readonly string Text;
            public StoryChunk(bool heading, string text)
            {
                Heading = heading;
                Text = text;
            }
        }

        // The entire storyline, in reading order. The Paloma
        // narration clip was generated from this exact text.
        private static readonly StoryChunk[] Chunks = new StoryChunk[]
        {
                new StoryChunk(true, "KEITH T. MAXWELL"),
                new StoryChunk(false, "Keith T. Maxwell is a Terran pilot, mercenary and adventurer — the hero of Galaxy on Fire 1 and Galaxy on Fire 2, and a living legend by the time of Galaxy on Fire 3. Quick with a joke, quicker on the trigger, Keith has flown for federations, empires, republics and confederations, and somehow lived through all of it."),
                new StoryChunk(false, "He is married to Carla, the love of his life. They have been married for five years, ever since Keith came home from the supernova mission. Five quiet years — well, quiet for Keith. A pilot like him can only sit still for so long before the stars start calling again."),
                new StoryChunk(true, "GALAXY ON FIRE 1 — THE FIRST WAR"),
                new StoryChunk(false, "Keith's story began long before the Void. Fresh from an honourable discharge from the Terran Space Fleet, he arrived at Eden Prime, where Admiral Smith gave him a ship of his own and a second chance as a mercenary. Lieutenant Christine Hammond showed him the ropes — and somewhere between the patrols and the dogfights, the two of them fell in love."),
                new StoryChunk(false, "The galaxy Keith flew into was already at war. The Vossk, an aggressive insectoid empire, pressed hard against Terran space, and behind the fighting hid a conspiracy of pirates and traitors led by the criminal Vlad Borsikov. Keith flew the dangerous missions, uncovered the plot piece by piece, and paid for it dearly: Christine was killed by Borsikov. Keith hunted him down and avenged her, but some victories leave a mark that never quite fades."),
                new StoryChunk(true, "GALAXY ON FIRE 2 — THIRTY-FIVE YEARS LATER"),
                new StoryChunk(false, "Then fate took a hand. Hunting pirates for their bounty, Keith was caught in an ambush when his hyperdrive malfunctioned — and threw him thirty-five years into the future. He woke at Var Hastra in the Mido system, rescued by the scrap dealer Gunant Breh, in a galaxy where Admiral Smith was long dead, the Nivelian civil war had spawned the Midorian Confederation, and a new terror had arrived: the Void."),
                new StoryChunk(false, "Alien Void ships poured through wormholes, striking without warning, and no faction — Terran, Vossk, Nivelian or Midorian — could stand against them alone. Keith became the pilot everybody called. He ran cargo through war zones, escorted convoys, hunted pirates, survived the Valkyrie conspiracy, and fought the Void wherever they appeared. Along the way he earned the trust of every great faction, made friends in every hangar in the galaxy, and found Carla — the one person who could keep up with him."),
                new StoryChunk(false, "The war led at last to Ginoya, and to the supernova mission: a desperate flight into the fire of a dying star, the only way to break the Void's hold and give the galaxy its future back. Keith flew it. Against every odd, he came home."),
                new StoryChunk(true, "GALAXY ON FIRE — ALLIANCES"),
                new StoryChunk(false, "But a galaxy saved is not a galaxy at rest. Even as the Void threat faded, word spread of the Shroud Nebula, a remote and unexplored region rich in resources and ancient artefacts. The Terrans, the Vossk and the Nivelians each sent their best commanders to plant outposts there and claim dominion, and thousands of pilots formed alliances, built colonies, traded, schemed and fought over that new frontier. Keith watched the great factions race for the Shroud and shook his head: give the galaxy a treasure map, and everybody reaches for a gun."),
                new StoryChunk(true, "GALAXY ON FIRE 3 — MANTICORE"),
                new StoryChunk(false, "Further out still lay the Neox Sector, where the mercenary carrier Manticore hunted the galaxy's most wanted criminals under Commander Bryce Vantok. When a cataclysm called the Shattering tore through Neox and left thousands dead, a new generation of bounty hunters rose from the wreckage to break the pirate gangs and find who was responsible. Keith's name was spoken there like a legend — some said he had vanished in the Neox Sector, others swore he still turned up when a pilot was in trouble. The truth was simpler, and better: Keith had gone home to Carla."),
                new StoryChunk(true, "FIVE YEARS LATER"),
                new StoryChunk(false, "That was five years ago. Keith and Carla married soon after he returned from the supernova, and for five years they have built a life together in a galaxy at peace — or as close to peace as this galaxy ever gets. The factions still squabble over the Shroud. Pirates still prowl Neox and the trade lanes. And out on the frontier, in a hard land called the Dustlands, ordinary people still need somebody willing to fly the dangerous runs."),
                new StoryChunk(false, "So when the call came from Dusthaven — a Midorian frontier town whose lifeline, the Iron Convoy, was being bled dry by raiders calling themselves the Rustjackals — Keith did what Keith has always done. He kissed Carla goodbye, promised he'd be careful, and went. Carla, who knows him better than anyone, just smiled. Careful was never really his style."),
                new StoryChunk(true, "THE DUNE SYSTEM — A RECENT DISCOVERY"),
                new StoryChunk(false, "There is one more mystery Keith carries with him, and it began with the supernova. When Keith flew into the fire at Ginoya and the Void wormholes collapsed, the dying star sent a pulse of energy rolling across the galaxy — and far beyond every charted route, something answered. Survey stations picked up a whole system where the maps had always shown empty dark: world after world, more than twenty of them, hidden until that moment behind the distortion the Void had left in space. Nobody knows whether the Void were hiding it, guarding it, or simply had not found it themselves. The system was only recently discovered, and little is known about it."),
                new StoryChunk(false, "The first long-range transmissions gave the galaxy a name for it: the Dune system. Its best-known world is Arrakis, a desert planet of endless dunes with no ocean at all, where the sand itself seems to move — because beneath it swim colossal sandworms, creatures so large that pilots who have seen one up close go quiet when they try to describe it. Other names have come back from the first scouts — Caladan, Giedi Prime, Ix, Kaitain, Salusa Secundus — worlds ruled, so the messages claim, by great Houses who have never heard of the Terran Federation, the Vossk Empire, or Keith T. Maxwell. Whether those Houses are one people or many rivals, friends or enemies, nobody in the known galaxy can yet say."),
                new StoryChunk(false, "That is what makes the Dune system unlike anywhere Keith has ever flown. The Shroud Nebula was a frontier the factions raced to claim, and Neox was a sector the Manticore already patrolled, but Dune was not empty space waiting for a flag. It was a civilisation that had grown up entirely apart, with its own worlds, its own rulers and its own dangers, and the charts are still mostly blank. Every faction wants to be the first to make contact, and every faction is afraid of what the others might find there. A route in now exists, and pilots brave or foolish enough can reach Arrakis — but what waits beyond the first dunes, and why the Void distortion hid the system for so long, remains a question nobody can answer."),
                new StoryChunk(false, "Carla has a theory, of course. She thinks the Void knew exactly what was hidden out there, and that whatever they were building in secret, the Dune system was meant to be part of it — a prize, a fortress, or a first target. Keith hopes she is wrong. But when a whole system appears out of nowhere in the years after a supernova, a pilot does not ignore it. One day, when the Dustlands call is answered, Keith intends to see Arrakis with his own eyes."),
                new StoryChunk(true, "THE NEW ADVENTURE"),
                new StoryChunk(false, "In the Dustlands, Keith flies and drives for Mara, who runs the Dusthaven hangar. Food for Iron Flats. A road ambush by the Rustjackals and their leader, Vex. A buried relay, a Grey informant named Kess, and a frequency list that points to the raiders' camp. Machine parts for Rustport, arranged by an Octopod broker named Orrux. An attack on Iron Flats itself. And one last run — the Last Convoy, eight med kits from Dusthaven to Rustport, with Vex waiting on the road and the Void riding with him."),
                new StoryChunk(false, "But the Dustlands are only the beginning. Beyond them lies the whole galaxy Keith saved: Terran and Vossk homeworlds, the Nivelian Republic and the Midorian Confederation, the Shroud Nebula, the Neox Sector, the pirate systems, the Kaamo Club, the deep oceans, the desert world of Arrakis, and hundreds of systems besides — every one of them open to him, every hangar with work for a pilot of his reputation. Factions will remember what Keith does: help them, and they will stand with him; cross them, and their rivals will welcome him instead."),
                new StoryChunk(true, "THE DRAGON APOCALYPSE"),
                new StoryChunk(false, "What nobody in the galaxy knows — not the Terran Federation, not the Vossk Empire, not even Carla — is that the Void never accepted defeat. While the factions fought over the Shroud and the Manticore hunted pirates in Neox, the Void were building in secret, far beyond the charts, in a hidden system of their own: a single colossal dragon ship, the Void Boss, grown and forged for one purpose. Not a raid. Not a war. An apocalypse."),
                new StoryChunk(false, "When the dragon wakes, it will lead a galaxy-wide attack bigger than anything the Void ever unleashed — a campaign to destroy every single system known to man, one by one, until nothing is left but silence. No fleet can stop it. No faction can stand against it, not even all of them together. The dragon was built to be unstoppable."),
                new StoryChunk(false, "Almost. Because there is one pilot the Void have never been able to kill — the man who broke them at Ginoya, who has beaten every enemy the galaxy ever threw at him. Only Keith T. Maxwell can reach the Void Boss System, face the dragon in single combat, defeat it, and stop the apocalypse before it begins. The Void know it too. That is why the dragon is waiting for him."),
                new StoryChunk(false, "Five years after the supernova, Keith T. Maxwell is off on new adventures. Carla is waiting at home. The galaxy is wide open. And somewhere beyond the charts, in the dark, a dragon is opening its eyes. Trouble usually finds Keith first. This time, Keith is going to find it."),
                new StoryChunk(true, "— GROUNDFIRE —"),
        };

        private GameObject canvasObj;
        private AudioSource narrationSource;
        private AudioClip narrationClip;
        private Button playButton;
        private Text playLabel;
        private Font defaultFont;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            narrationSource = gameObject.AddComponent<AudioSource>();
            narrationSource.playOnAwake = false;
            narrationSource.loop = false;
            narrationClip = Resources.Load<AudioClip>(NarrationPath);
            BuildUI();
            SetVisible(false);
        }

        private void Update()
        {
            // Narration finished on its own: restore the button
            // and the menu music level.
            if (narrationSource != null && playLabel != null
                && playLabel.text == "STOP" && !narrationSource.isPlaying)
            {
                playLabel.text = "PLAY";
                AudioManager.SetNarrationMusicDuck(false);
            }
        }

        public void Show()
        {
            IsShowing = true;
            SetVisible(true);
        }

        public void Hide()
        {
            IsShowing = false;
            StopNarration();
            SetVisible(false);
        }

        private void SetVisible(bool visible)
        {
            if (canvasObj != null)
            {
                canvasObj.SetActive(visible);
            }
        }

        private void OnPlayClicked()
        {
            if (narrationClip == null || narrationSource == null)
            {
                return;
            }
            if (narrationSource.isPlaying)
            {
                StopNarration();
                return;
            }
            AudioManager.SetNarrationMusicDuck(true);
            narrationSource.clip = narrationClip;
            narrationSource.Play();
            if (playLabel != null)
            {
                playLabel.text = "STOP";
            }
        }

        private void StopNarration()
        {
            if (narrationSource != null && narrationSource.isPlaying)
            {
                narrationSource.Stop();
            }
            if (playLabel != null)
            {
                playLabel.text = "PLAY";
            }
            AudioManager.SetNarrationMusicDuck(false);
        }

        // ---------- code-built UI (legacy UnityEngine.UI only) ----------

        private void BuildUI()
        {
            defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            canvasObj = new GameObject("StoryCanvas");
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Above the main menu (60), below the garage (100),
            // same layer as CreditsUI.
            canvas.sortingOrder = 70;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            GameObject dimGO = CreatePanel(canvasObj.transform,
                new Color(0f, 0f, 0f, 0.72f), "Dim");
            RectTransform dimRect = dimGO.GetComponent<RectTransform>();
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dimRect.offsetMin = Vector2.zero;
            dimRect.offsetMax = Vector2.zero;

            GameObject mainGO = CreatePanel(dimGO.transform,
                new Color(0.07f, 0.08f, 0.10f, 0.98f), "MainPanel");
            RectTransform mainRect = mainGO.GetComponent<RectTransform>();
            mainRect.anchorMin = new Vector2(0.08f, 0.05f);
            mainRect.anchorMax = new Vector2(0.92f, 0.95f);
            mainRect.offsetMin = Vector2.zero;
            mainRect.offsetMax = Vector2.zero;
            VerticalLayoutGroup mainLayout =
                mainGO.AddComponent<VerticalLayoutGroup>();
            mainLayout.spacing = 6f;
            mainLayout.padding = new RectOffset(14, 14, 12, 12);
            mainLayout.childControlWidth = true;
            mainLayout.childControlHeight = true;
            mainLayout.childForceExpandWidth = true;
            mainLayout.childForceExpandHeight = false;

            // Header row: title + PLAY + CLOSE (disjoint, layout row).
            GameObject headerGO = new GameObject("Header", typeof(RectTransform));
            headerGO.transform.SetParent(mainGO.transform, false);
            HorizontalLayoutGroup headerLayout =
                headerGO.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 10f;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = false;
            headerLayout.childForceExpandHeight = false;
            LayoutElement headerSize = headerGO.AddComponent<LayoutElement>();
            headerSize.minHeight = 56f;
            headerSize.flexibleWidth = 1f;

            Text title = CreateText(headerGO.transform, "STORY", 30,
                new Color(1f, 0.72f, 0.15f, 1f), TextAnchor.MiddleLeft);
            LayoutElement titleSize = title.gameObject.AddComponent<LayoutElement>();
            titleSize.flexibleWidth = 1f;

            // PLAY: Paloma reads the entire storyline. Greyed out
            // only if the narration clip failed to load.
            playButton = CreateButton(headerGO.transform, "PLAY", 20,
                new Color(0.55f, 0.30f, 0.05f, 1f), OnPlayClicked);
            LayoutElement playSize = playButton.gameObject.AddComponent<LayoutElement>();
            playSize.minWidth = 140f;
            playSize.minHeight = 56f;
            playLabel = playButton.GetComponentInChildren<Text>();
            playButton.interactable = narrationClip != null;

            Button closeButton = CreateButton(headerGO.transform, "CLOSE", 20,
                new Color(0.35f, 0.12f, 0.10f, 1f), Hide);
            LayoutElement closeSize = closeButton.gameObject.AddComponent<LayoutElement>();
            closeSize.minWidth = 140f;
            closeSize.minHeight = 56f;

            BuildContentScroll(mainGO.transform);
        }

        private void BuildContentScroll(Transform parent)
        {
            GameObject scrollGO = new GameObject("ContentScroll",
                typeof(RectTransform), typeof(ScrollRect));
            scrollGO.transform.SetParent(parent, false);
            ScrollRect scroll = scrollGO.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            LayoutElement scrollSize = scrollGO.AddComponent<LayoutElement>();
            scrollSize.flexibleHeight = 1f;
            scrollSize.flexibleWidth = 1f;
            scrollSize.minHeight = 200f;

            GameObject viewportGO = new GameObject("Viewport", typeof(RectTransform));
            viewportGO.transform.SetParent(scrollGO.transform, false);
            RectTransform viewportRect = viewportGO.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            Image viewportImage = viewportGO.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0f);
            // RectMask2D, not stencil Mask (CreditsUI/GarageUI lesson:
            // the Mask hid all scroll content on the phone).
            viewportGO.AddComponent<RectMask2D>();

            GameObject contentGO = new GameObject("Content", typeof(RectTransform));
            contentGO.transform.SetParent(viewportGO.transform, false);
            RectTransform contentRect = contentGO.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 0f);
            VerticalLayoutGroup contentLayout =
                contentGO.AddComponent<VerticalLayoutGroup>();
            contentLayout.spacing = 10f;
            contentLayout.padding = new RectOffset(4, 4, 4, 4);
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            ContentSizeFitter fitter = contentGO.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewportRect;
            scroll.content = contentRect;

            foreach (StoryChunk chunk in Chunks)
            {
                Text body = CreateText(contentGO.transform, chunk.Text,
                    chunk.Heading ? 26 : 20,
                    chunk.Heading
                        ? new Color(1f, 0.72f, 0.15f, 1f)
                        : new Color(0.92f, 0.90f, 0.85f, 1f),
                    chunk.Heading ? TextAnchor.MiddleCenter : TextAnchor.UpperLeft);
                LayoutElement bodySize = body.gameObject.AddComponent<LayoutElement>();
                bodySize.flexibleWidth = 1f;
            }
        }

        private GameObject CreatePanel(Transform parent, Color color, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            return go;
        }

        private Text CreateText(Transform parent, string text, int fontSize,
            Color color, TextAnchor anchor)
        {
            GameObject textGO = new GameObject("Text", typeof(RectTransform));
            textGO.transform.SetParent(parent, false);
            Text uiText = textGO.AddComponent<Text>();
            uiText.font = defaultFont;
            uiText.fontSize = fontSize;
            uiText.color = color;
            uiText.alignment = anchor;
            uiText.horizontalOverflow = HorizontalWrapMode.Wrap;
            uiText.verticalOverflow = VerticalWrapMode.Truncate;
            uiText.text = text;
            uiText.resizeTextForBestFit = false;
            return uiText;
        }

        private Button CreateButton(Transform parent, string label, int fontSize,
            Color normalColor, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject("Button", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = normalColor;
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = normalColor;
            colors.highlightedColor = new Color(0.32f, 0.35f, 0.42f, 1.0f);
            colors.pressedColor = new Color(0.15f, 0.17f, 0.21f, 1.0f);
            colors.disabledColor = new Color(0.35f, 0.35f, 0.35f, 1.0f);
            button.colors = colors;
            button.onClick.AddListener(AudioManager.PlayClick);
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }
            Text labelText = CreateText(go.transform, label, fontSize,
                Color.white, TextAnchor.MiddleCenter);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return button;
        }
    }
}
