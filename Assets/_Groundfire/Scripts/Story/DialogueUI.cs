using System;
using System.Collections;
using System.Security.Cryptography;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Dialogue UI (W4, DESIGN.md §6). Singleton, builds its panel IN CODE:
    /// speaker name + typewriter text (30 chars/s). Tap the panel, or press
    /// INTERACT (touch button / editor E via InputProvider), to advance or
    /// skip the current line.
    ///
    /// Input blocking: DialogueUI.IsShowing is the flag gameplay checks.
    /// While a dialogue is showing, driving input must be ignored — W1
    /// InputProvider / W2 VehicleController must zero their input while
    /// DialogueUI.IsShowing (or GarageUI.IsOpen) is true (see
    /// DEVIATIONS.md; W4 cannot edit those files). This class itself
    /// consumes InputProvider.InteractPressed while showing so a tap that
    /// advances dialogue does not also trigger a garage entry.
    /// ShowDialogue queues if a dialogue is already playing.
    ///
    /// Build #422 (Jesse): every mission dialogue line is VOICED —
    /// an appropriate AI voice per speaker (Mara, Vex, Kess, Orrux,
    /// pirates), pre-recorded per exact line into
    /// Resources/Audio/Dialogue/&lt;speaker&gt;_&lt;sha256-12&gt;.mp3.
    /// The line's voice plays as the line appears; tapping to
    /// advance stops it. Music ducks very low under the voice
    /// (AudioManager narration duck, build #419) and returns after.
    /// A line with no clip (future text) simply shows unvoiced.
    ///
    /// Build #463 (Jesse): speaker profile picture on the left of
    /// the dialogue panel (new AI-generated portraits in
    /// Resources/VoicePortraits/ for every AI voice); the speaker
    /// name and body text shift right beside it. An unknown
    /// speaker shows no picture and the text keeps the full panel
    /// width (Jewel's call).
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        public const float TypewriterCharsPerSecond = 30f;

        private static DialogueUI instance;
        public static DialogueUI Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("DialogueUI");
                    instance = go.AddComponent<DialogueUI>();
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }

        /// <summary>§10 API.</summary>
        public bool IsShowing { get; private set; }

        /// <summary>Static convenience for gameplay input gating.</summary>
        public static bool IsDialogueOpen
        {
            get { return instance != null && instance.IsShowing; }
        }

        private struct DialogueRequest
        {
            public string speaker;
            public string[] lines;
            public Action onDone;
        }

        private Queue<DialogueRequest> queue = new Queue<DialogueRequest>();
        private DialogueRequest current;
        private bool hasCurrent;
        private int lineIndex;
        private string fullLine = string.Empty;
        private int shownChars;
        private bool lineTyping;
        private Coroutine typewriterCoroutine;

        private AudioSource voiceSource;
        private readonly Dictionary<string, AudioClip> voiceCache =
            new Dictionary<string, AudioClip>();

        private GameObject canvasObj;
        private GameObject panelObj;
        private RawImage portraitImage;
        private readonly Dictionary<string, Texture2D> portraitCache =
            new Dictionary<string, Texture2D>();
        private Text speakerText;
        private Text bodyText;
        private Text hintText;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            voiceSource = gameObject.AddComponent<AudioSource>();
            voiceSource.playOnAwake = false;
            voiceSource.loop = false;
            voiceSource.volume = 0.95f;
            voiceSource.priority = 0;
            BuildUI();
            SetVisible(false);
        }

        private void Update()
        {
            if (!IsShowing)
            {
                return;
            }
            // INTERACT advances dialogue (touch INTERACT button, or editor E).
            // Consuming it here is what stops the garage from also opening.
            if (InputProvider.InteractPressed)
            {
                Advance();
            }
        }

        /// <summary>
        /// §10 API. Shows speaker + lines with typewriter effect. Queued
        /// behind any dialogue already playing. onDone fires after the
        /// last line is dismissed.
        /// </summary>
        public void ShowDialogue(string speaker, string[] lines, Action onDone)
        {
            if (lines == null || lines.Length == 0)
            {
                if (onDone != null)
                {
                    onDone();
                }
                return;
            }
            DialogueRequest request = new DialogueRequest();
            request.speaker = speaker ?? string.Empty;
            request.lines = lines;
            request.onDone = onDone;
            queue.Enqueue(request);
            if (!hasCurrent)
            {
                StartNext();
            }
        }

        /// <summary>Advance / skip: tap or INTERACT. Finishes the line if it is still typing.</summary>
        public void Advance()
        {
            if (!hasCurrent)
            {
                return;
            }
            if (lineTyping)
            {
                FinishLineInstantly();
                return;
            }
            StopLineVoice();
            lineIndex += 1;
            if (lineIndex >= current.lines.Length)
            {
                FinishDialogue();
                return;
            }
            ShowLine(lineIndex);
        }

        private void StartNext()
        {
            if (queue.Count == 0)
            {
                hasCurrent = false;
                IsShowing = false;
                SetVisible(false);
                return;
            }
            current = queue.Dequeue();
            hasCurrent = true;
            IsShowing = true;
            SetVisible(true);
            speakerText.text = current.speaker;
            ApplySpeakerPortrait(current.speaker);
            lineIndex = 0;
            ShowLine(0);
        }

        /// <summary>Build #463 (Jesse): the profile-picture
        /// resource for a dialogue speaker, or null for an unknown
        /// speaker (no picture, full-width text). Covers every AI
        /// voice: the mission speakers plus Keith, Paloma, the
        /// announcer, station control and the repair engineer, so
        /// any of them speaking here shows their picture.</summary>
        public static string SpeakerPortraitResource(string speaker)
        {
            string who = (speaker ?? string.Empty).Trim()
                .ToUpperInvariant().Replace(" ", string.Empty)
                .Replace("_", string.Empty);
            switch (who)
            {
                case "MARA": return "VoicePortraits/Mara";
                case "VEX": return "VoicePortraits/Vex";
                case "KESS": return "VoicePortraits/Kess";
                case "ORRUX": return "VoicePortraits/Orrux";
                case "PIRATES":
                case "PIRATECAPTAIN":
                    return "VoicePortraits/PirateCaptain";
                case "KEITH":
                case "KEITHMAXWELL":
                case "KEITHT.MAXWELL":
                    return "VoicePortraits/Keith";
                case "PALOMA": return "VoicePortraits/Paloma";
                case "ANNOUNCER": return "VoicePortraits/Announcer";
                case "STATIONCONTROL":
                case "FLIGHTCONTROL":
                    return "VoicePortraits/StationControl";
                case "REPAIRENGINEER":
                case "ENGINEER":
                    return "VoicePortraits/RepairEngineer";
            }
            return null;
        }

        // Build #463: show the speaker's picture (150x150, panel
        // left) and shift the name/body right of it; unknown
        // speaker hides the picture and restores full-width text.
        private void ApplySpeakerPortrait(string speaker)
        {
            string resource = SpeakerPortraitResource(speaker);
            Texture2D texture = null;
            if (resource != null
                && !portraitCache.TryGetValue(resource, out texture))
            {
                texture = Resources.Load<Texture2D>(resource);
                portraitCache[resource] = texture;
            }
            bool show = texture != null && portraitImage != null;
            if (portraitImage != null)
            {
                portraitImage.texture = texture;
                portraitImage.gameObject.SetActive(show);
            }
            float textLeft = show ? 182f : 20f;
            if (speakerText != null)
            {
                speakerText.rectTransform.offsetMin =
                    new Vector2(textLeft, -44f);
            }
            if (bodyText != null)
            {
                bodyText.rectTransform.offsetMin =
                    new Vector2(textLeft, 34f);
            }
        }

        private void ShowLine(int index)
        {
            fullLine = current.lines[index];
            PlayLineVoice(current.speaker, fullLine);
            shownChars = 0;
            lineTyping = true;
            bodyText.text = string.Empty;
            if (typewriterCoroutine != null)
            {
                StopCoroutine(typewriterCoroutine);
            }
            typewriterCoroutine = StartCoroutine(TypewriterRoutine());
        }

        private IEnumerator TypewriterRoutine()
        {
            float interval = 1f / TypewriterCharsPerSecond;
            while (shownChars < fullLine.Length)
            {
                yield return new WaitForSecondsRealtime(interval);
                shownChars += 1;
                bodyText.text = fullLine.Substring(0, shownChars);
            }
            lineTyping = false;
            typewriterCoroutine = null;
        }

        private void FinishLineInstantly()
        {
            if (typewriterCoroutine != null)
            {
                StopCoroutine(typewriterCoroutine);
                typewriterCoroutine = null;
            }
            shownChars = fullLine.Length;
            bodyText.text = fullLine;
            lineTyping = false;
        }

        // Build #422: per-line AI voice. Clip name is the speaker
        // plus the first 12 hex chars of the line's SHA-256, so the
        // generated clips and this lookup can never drift apart.
        public static string VoiceClipName(string speaker, string line)
        {
            string who = (speaker ?? string.Empty).Trim().ToLowerInvariant()
                .Replace(" ", "_");
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(
                    Encoding.UTF8.GetBytes(line ?? string.Empty));
                StringBuilder sb = new StringBuilder(who);
                sb.Append('_');
                for (int i = 0; i < 6; i++)
                {
                    sb.Append(hash[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }

        private void PlayLineVoice(string speaker, string line)
        {
            StopLineVoice();
            string name = VoiceClipName(speaker, line);
            AudioClip clip;
            if (!voiceCache.TryGetValue(name, out clip))
            {
                clip = Resources.Load<AudioClip>("Audio/Dialogue/" + name);
                if (clip == null
                    && (speaker ?? string.Empty).Trim()
                        .Equals("PIRATES", StringComparison.OrdinalIgnoreCase)
                    && line != null && line.Contains("tribute of 5%"))
                {
                    // The tribute amount is dynamic; the recorded
                    // line speaks the percentage, the panel shows
                    // the exact credits.
                    clip = Resources.Load<AudioClip>(
                        "Audio/Dialogue/pirates_tribute");
                }
                voiceCache[name] = clip;
            }
            if (clip != null && voiceSource != null)
            {
                AudioManager.SetNarrationMusicDuck(true);
                voiceSource.clip = clip;
                voiceSource.time = 0f;
                voiceSource.Play();
            }
        }

        private void StopLineVoice()
        {
            if (voiceSource != null && voiceSource.isPlaying)
            {
                voiceSource.Stop();
            }
        }

        private void FinishDialogue()
        {
            StopLineVoice();
            AudioManager.SetNarrationMusicDuck(false);
            if (typewriterCoroutine != null)
            {
                StopCoroutine(typewriterCoroutine);
                typewriterCoroutine = null;
            }
            Action done = current.onDone;
            hasCurrent = false;
            IsShowing = false;
            SetVisible(false);
            if (done != null)
            {
                done();
            }
            StartNext();
        }

        private void SetVisible(bool visible)
        {
            if (canvasObj != null)
            {
                canvasObj.SetActive(visible);
            }
        }

        // ---------- code-built UI (legacy UnityEngine.UI only) ----------

        private void BuildUI()
        {
            canvasObj = new GameObject("DialogueCanvas");
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            // Bottom-centre panel, sized to read on a phone in landscape.
            panelObj = new GameObject("DialoguePanel");
            panelObj.transform.SetParent(canvasObj.transform, false);
            Image panelImage = panelObj.AddComponent<Image>();
            panelImage.color = new Color(0.05f, 0.06f, 0.09f, 0.92f);
            RectTransform panelRect = panelObj.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0f);
            panelRect.anchorMax = new Vector2(0.5f, 0f);
            panelRect.pivot = new Vector2(0.5f, 0f);
            panelRect.anchoredPosition = new Vector2(0f, 24f);
            panelRect.sizeDelta = new Vector2(900f, 210f);

            // Whole panel is tappable to advance.
            Button panelButton = panelObj.AddComponent<Button>();
            ColorBlock colors = panelButton.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            panelButton.colors = colors;
            panelButton.onClick.AddListener(Advance);

            // Build #463 (Jesse): speaker profile picture, panel
            // left (150x150); display-only, the panel tap still
            // advances. Hidden until a known speaker speaks.
            GameObject portraitObj = new GameObject("SpeakerPortrait");
            portraitObj.transform.SetParent(panelObj.transform, false);
            portraitImage = portraitObj.AddComponent<RawImage>();
            portraitImage.raycastTarget = false;
            RectTransform portraitRect =
                portraitObj.GetComponent<RectTransform>();
            portraitRect.anchorMin = new Vector2(0f, 0f);
            portraitRect.anchorMax = new Vector2(0f, 0f);
            portraitRect.pivot = new Vector2(0f, 0f);
            portraitRect.anchoredPosition = new Vector2(16f, 30f);
            portraitRect.sizeDelta = new Vector2(150f, 150f);
            portraitObj.SetActive(false);

            speakerText = CreateText(panelObj.transform, "Speaker", string.Empty, 24,
                new Color(1f, 0.72f, 0.15f, 1f), TextAnchor.MiddleLeft);
            RectTransform speakerRect = speakerText.rectTransform;
            speakerRect.anchorMin = new Vector2(0f, 1f);
            speakerRect.anchorMax = new Vector2(1f, 1f);
            speakerRect.offsetMin = new Vector2(20f, -44f);
            speakerRect.offsetMax = new Vector2(-20f, -10f);

            bodyText = CreateText(panelObj.transform, "Body", string.Empty, 22,
                new Color(0.93f, 0.93f, 0.90f, 1f), TextAnchor.UpperLeft);
            RectTransform bodyRect = bodyText.rectTransform;
            bodyRect.anchorMin = new Vector2(0f, 0f);
            bodyRect.anchorMax = new Vector2(1f, 1f);
            bodyRect.offsetMin = new Vector2(20f, 34f);
            bodyRect.offsetMax = new Vector2(-20f, -48f);

            hintText = CreateText(panelObj.transform, "Hint", "Tap to continue  ▸", 16,
                new Color(0.65f, 0.65f, 0.62f, 1f), TextAnchor.LowerRight);
            RectTransform hintRect = hintText.rectTransform;
            hintRect.anchorMin = new Vector2(0f, 0f);
            hintRect.anchorMax = new Vector2(1f, 0f);
            hintRect.offsetMin = new Vector2(20f, 6f);
            hintRect.offsetMax = new Vector2(-16f, 30f);
        }

        private static Font UiFont()
        {
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private static Text CreateText(Transform parent, string name, string content,
            int fontSize, Color color, TextAnchor anchor)
        {
            GameObject go = new GameObject(name);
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
    }
}
