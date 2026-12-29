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
            public Line[] lines;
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
            request.lines = new Line[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                request.lines[i] = new Line(speaker, lines[i]);
            }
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
                case "CARLA": return "VoicePortraits/Carla";
                case "SERAQUILL": return "VoicePortraits/Sera Quill";
                case "MAREN":
                case "MARENVALE":
                    return "VoicePortraits/Maren Vale";
                // Named GoF2 characters Jesse has not updated
                // show their ORIGINAL GoF2 profile picture
                // (Jesse v559). Gunant instead uses Jesse's
                // supplied Midorian picture (Jesse v560).
                // Keith, Carla and the supplied Vossk/Void/
                // Nivelian/Midorian/Octopod/Terran pictures
                // are untouched.
                case "GUNANT":
                case "GUNANTBREH":
                    return "Lounge/Portraits/Gof2_Midorian";
                case "TEDANOR":
                case "LONGWEIZHOU":
                    return "Lounge/Portraits/Gof2_TerranMale";
                case "NEMORKALANT":
                    return "Lounge/Portraits/Gof2_Vossk";
                case "JELKALITHGOW":
                    return "Lounge/Portraits/Gof2_Nivelian";
                case "JAKKZOBOON":
                case "UMNARZOBOON":
                    return "Lounge/Portraits/Gof2_Bobolan";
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
            bool castPortrait = false;
            if (texture == null)
            {
                // Every character gets a profile picture in the
                // same style as the portraits Jesse supplied
                // (Keith/Carla/Vex): cinematic photoreal bust,
                // dark station backdrop, blue/gold rim light
                // (Jesse 2026-12-25).
                texture = CastPortrait(speaker);
                castPortrait = texture != null;
            }
            if (texture == null)
            {
                texture = ProceduralPortrait(speaker);
            }
            bool show = texture != null && portraitImage != null;
            if (portraitImage != null)
            {
                portraitImage.texture = texture;
                if (castPortrait)
                {
                    // Deterministic crop and tint per character,
                    // so characters sharing a base portrait still
                    // each look like themselves.
                    int hash = SpeakerHash(speaker);
                    float zoom = 0.86f + (hash % 15) / 100f;
                    float maxOff = 1f - zoom;
                    float offX = maxOff
                        * ((hash / 17 % 10) / 9f);
                    float offY = maxOff
                        * (0.55f + (hash / 23 % 10) / 22f);
                    portraitImage.uvRect = new Rect(offX, offY,
                        zoom, zoom);
                    portraitImage.color = new Color(
                        0.94f + (hash / 31 % 7) / 100f,
                        0.94f + (hash / 37 % 6) / 100f,
                        0.94f + (hash / 41 % 7) / 100f);
                }
                else
                {
                    portraitImage.uvRect = new Rect(0f, 0f, 1f, 1f);
                    portraitImage.color = Color.white;
                }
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
            Line line = current.lines[index];
            fullLine = line.text;
            speakerText.text = (line.speaker ?? string.Empty)
                .ToUpperInvariant();
            ApplySpeakerPortrait(line.speaker);
            PlayLineVoice(line.speaker, fullLine);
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
                if (clip == null && speaker != null
                    && speaker.Trim().Contains(" "))
                {
                    // v607 (Jesse): character lines recorded per
                    // first name (each first name has its own
                    // announcer-quality voice, male spectrum
                    // low-to-high / female distinct) serve every
                    // surname sharing that first name.
                    string firstName = speaker.Trim().Split(' ')[0];
                    clip = Resources.Load<AudioClip>(
                        "Audio/Dialogue/"
                        + VoiceClipName(firstName, line));
                }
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
            else
            {
                // No recorded clip for this character/line: read
                // it aloud in the character's own voice.
                SpeakLine(speaker, line);
            }
        }

        private void StopLineVoice()
        {
            if (voiceSource != null && voiceSource.isPlaying)
            {
                voiceSource.Stop();
            }
            StopSpeech();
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

        // ---------- conversation, portraits and voices ----------
        // Jesse 2026-12-25: every character in every mission
        // speaks back-and-forth with the hero, with their own
        // profile picture shown while they speak and their lines
        // read aloud in an appropriate voice for that character.

        /// <summary>One line of a back-and-forth conversation.</summary>
        public struct Line
        {
            public string speaker;
            public string text;

            public Line(string speaker, string text)
            {
                this.speaker = speaker ?? string.Empty;
                this.text = text ?? string.Empty;
            }
        }

        /// <summary>
        /// Shows a back-and-forth conversation: each line shows
        /// that speaker's profile picture and plays that
        /// speaker's voice. Queued behind any dialogue already
        /// playing; onDone fires after the last line.
        /// </summary>
        public void ShowConversation(Line[] lines, Action onDone)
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
            request.lines = lines;
            request.onDone = onDone;
            queue.Enqueue(request);
            if (!hasCurrent)
            {
                StartNext();
            }
        }

        private static int SpeakerHash(string speaker)
        {
            unchecked
            {
                int hash = 17;
                string value = (speaker ?? string.Empty)
                    .Trim().ToUpperInvariant();
                for (int i = 0; i < value.Length; i++)
                {
                    hash = hash * 31 + value[i];
                }
                return hash & 0x7fffffff;
            }
        }

        private static bool IsFemaleSpeaker(string first)
        {
            return first == "ARIA" || first == "CORA"
                || first == "ELIN" || first == "GAIA"
                || first == "INES" || first == "KIRA"
                || first == "MIRA" || first == "ODETTE"
                || first == "QUILLA" || first == "SABLE"
                || first == "UMA" || first == "VERA"
                || first == "XENIA" || first == "MARA"
                || first == "CARLA" || first == "SERA"
                || first == "MAREN" || first == "PALOMA";
        }

        /// <summary>
        /// Profile picture for a speaker with no supplied
        /// portrait: one of 64 cast portraits remade in the
        /// same style as the Keith/Carla/Vex images Jesse
        /// supplied (cinematic photoreal bust, dark station
        /// backdrop, blue/gold rim light), in
        /// Resources/VoicePortraits/Cast/. Cast00-15 women,
        /// Cast16-31 men, Cast32-47 aliens, Cast48-63 mixed
        /// alternating woman/man. Deterministic per name and
        /// matched to the character: women get women, men get
        /// men, and about one character in seven is an alien.
        /// </summary>
        private Texture2D CastPortrait(string speaker)
        {
            int hash = SpeakerHash(speaker);
            string first = (speaker ?? string.Empty).Trim()
                .ToUpperInvariant().Split(' ')[0];
            int index;
            if (hash % 7 == 3)
            {
                index = 32 + (hash / 7) % 16;
            }
            else if (IsFemaleSpeaker(first))
            {
                int pick = (hash / 11) % 24;
                index = pick < 16 ? pick : 48 + (pick - 16) * 2;
            }
            else
            {
                int pick = (hash / 11) % 24;
                index = pick < 16 ? 16 + pick
                    : 49 + (pick - 16) * 2;
            }
            string resource = "VoicePortraits/Cast/Cast"
                + index.ToString("00");
            Texture2D texture;
            if (!portraitCache.TryGetValue(resource, out texture))
            {
                texture = Resources.Load<Texture2D>(resource);
                portraitCache[resource] = texture;
            }
            return texture;
        }

        /// <summary>
        /// A distinct generated profile picture for a speaker
        /// with no portrait resource: deterministic per name, so
        /// every character always looks like themselves — varied
        /// skin/species, hair, uniform and backdrop.
        /// </summary>
        private Texture2D ProceduralPortrait(string speaker)
        {
            string key = "procedural:" + (speaker ?? string.Empty)
                .Trim().ToUpperInvariant();
            Texture2D cached;
            if (portraitCache.TryGetValue(key, out cached)
                && cached != null)
            {
                return cached;
            }
            int hash = SpeakerHash(speaker);
            const int size = 160;
            Texture2D texture = new Texture2D(size, size,
                TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;

            Color[] skins = new Color[]
            {
                new Color(0.96f, 0.76f, 0.60f),
                new Color(0.85f, 0.60f, 0.42f),
                new Color(0.62f, 0.42f, 0.28f),
                new Color(0.45f, 0.30f, 0.20f),
                new Color(0.55f, 0.78f, 0.55f),
                new Color(0.55f, 0.68f, 0.90f),
                new Color(0.72f, 0.72f, 0.78f),
                new Color(0.90f, 0.62f, 0.72f),
            };
            Color[] hairs = new Color[]
            {
                new Color(0.12f, 0.09f, 0.07f),
                new Color(0.35f, 0.20f, 0.10f),
                new Color(0.75f, 0.55f, 0.25f),
                new Color(0.85f, 0.82f, 0.78f),
                new Color(0.65f, 0.25f, 0.12f),
                new Color(0.20f, 0.35f, 0.75f),
                new Color(0.55f, 0.20f, 0.65f),
                new Color(0.15f, 0.55f, 0.45f),
            };
            Color skin = skins[hash % skins.Length];
            Color hair = hairs[(hash / 7) % hairs.Length];
            float hue = (hash % 360) / 360f;
            Color backdropTop = Color.HSVToRGB(hue, 0.55f, 0.32f);
            Color backdropBottom = Color.HSVToRGB(
                (hue + 0.08f) % 1f, 0.65f, 0.14f);
            Color uniform = Color.HSVToRGB(
                (hue + 0.5f) % 1f, 0.55f, 0.45f);
            Color uniformDark = Color.HSVToRGB(
                (hue + 0.5f) % 1f, 0.60f, 0.30f);
            bool antennae = (hash / 13) % 5 == 0;
            bool longHair = (hash / 17) % 3 == 0;
            bool visor = (hash / 19) % 6 == 0;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float fx = x / (float)size;
                    float fy = y / (float)size;
                    Color color = Color.Lerp(backdropBottom,
                        backdropTop, fy);
                    // Backdrop stars.
                    int star = (x * 73856093) ^ (y * 19349663)
                        ^ hash;
                    if ((star & 0x3ff) < 3)
                    {
                        color = new Color(0.9f, 0.92f, 1f);
                    }
                    // Shoulders / uniform.
                    float shoulderHalf = 0.20f
                        + Mathf.Max(0f, 0.34f - fy) * 0.85f;
                    if (fy < 0.34f
                        && Mathf.Abs(fx - 0.5f) < shoulderHalf)
                    {
                        color = Mathf.Abs(fx - 0.5f) < 0.055f
                            ? uniformDark : uniform;
                        if (fy > 0.28f
                            && Mathf.Abs(fx - 0.5f) < 0.10f)
                        {
                            color = skin; // neck opening
                        }
                    }
                    // Long hair behind the head.
                    float headDx = (fx - 0.5f) / 0.205f;
                    float headDy = (fy - 0.62f) / 0.26f;
                    if (longHair && fy > 0.30f && fy < 0.92f
                        && Mathf.Abs(fx - 0.5f) < 0.27f)
                    {
                        color = hair;
                    }
                    // Head.
                    if (headDx * headDx + headDy * headDy < 1f)
                    {
                        color = skin;
                        // Hair cap.
                        if (fy > 0.76f
                            || (fy > 0.70f
                                && Mathf.Abs(fx - 0.5f) > 0.15f))
                        {
                            color = hair;
                        }
                        // Eyes.
                        float eyeY = 0.64f;
                        float eyeDx = Mathf.Min(
                            Mathf.Abs(fx - 0.43f),
                            Mathf.Abs(fx - 0.57f));
                        if (visor)
                        {
                            if (fy > 0.60f && fy < 0.68f
                                && Mathf.Abs(fx - 0.5f) < 0.16f)
                            {
                                color = new Color(0.10f, 0.16f,
                                    0.24f);
                            }
                        }
                        else if (eyeDx < 0.028f
                            && Mathf.Abs(fy - eyeY) < 0.020f)
                        {
                            color = new Color(0.08f, 0.08f, 0.10f);
                        }
                        // Brows.
                        if (!visor && eyeDx < 0.038f
                            && Mathf.Abs(fy - 0.695f) < 0.010f)
                        {
                            color = hair;
                        }
                        // Nose and mouth.
                        if (Mathf.Abs(fx - 0.5f) < 0.008f
                            && fy > 0.53f && fy < 0.60f)
                        {
                            color = skin * 0.82f;
                        }
                        if (Mathf.Abs(fx - 0.5f) < 0.055f
                            && Mathf.Abs(fy - 0.475f) < 0.010f)
                        {
                            color = new Color(0.45f, 0.20f, 0.20f);
                        }
                    }
                    // Antennae for alien speakers.
                    if (antennae && fy > 0.84f)
                    {
                        float stem = Mathf.Min(
                            Mathf.Abs(fx - (0.5f
                                - (fy - 0.84f) * 0.55f)),
                            Mathf.Abs(fx - (0.5f
                                + (fy - 0.84f) * 0.55f)));
                        if (stem < 0.012f)
                        {
                            color = skin * 0.85f;
                        }
                        float tipDx = Mathf.Min(
                            Mathf.Abs(fx - 0.415f),
                            Mathf.Abs(fx - 0.585f));
                        if (tipDx < 0.025f
                            && Mathf.Abs(fy - 0.975f) < 0.025f)
                        {
                            color = new Color(1f, 0.80f, 0.25f);
                        }
                    }
                    // Headset microphone.
                    if (Mathf.Abs(fx - 0.685f) < 0.012f
                        && fy > 0.47f && fy < 0.66f)
                    {
                        color = new Color(0.15f, 0.15f, 0.18f);
                    }
                    if (fx > 0.56f && fx < 0.685f
                        && Mathf.Abs(fy - 0.47f) < 0.010f)
                    {
                        color = new Color(0.15f, 0.15f, 0.18f);
                    }
                    texture.SetPixel(x, y, color);
                }
            }
            texture.Apply();
            portraitCache[key] = texture;
            return texture;
        }

        /// <summary>
        /// Voice profile for a speaker: pitch and pace varied
        /// per character, appropriate to who they are — the hero
        /// steady and low, Vex lower and slower, women higher,
        /// every named character distinct.
        /// </summary>
        // v607 (Jesse): voices left exactly as they were --
        // pirates/freebooters, Vex, and the imported Galaxy on
        // Fire 2 voices (Carla and the named GoF2 cast, Paloma,
        // announcer). The hangar repaired/refueled voice is a
        // separate recorded clip and is untouched.
        private static bool IsExcludedVoiceSpeaker(string speaker)
        {
            string who = (speaker ?? string.Empty).Trim()
                .ToUpperInvariant();
            return who == "VEX" || who.StartsWith("PIRATE")
                || who.StartsWith("FREEBOOTER")
                || who == "CARLA" || who.StartsWith("GUNANT")
                || who == "PALOMA" || who == "ANNOUNCER"
                || who.StartsWith("TEDANOR")
                || who.StartsWith("LONG WEI")
                || who.StartsWith("NEMORKALANT")
                || who.StartsWith("JELKALITHGOW")
                || who.StartsWith("JAKKZOBOON")
                || who.StartsWith("UMNARZOBOON");
        }

        private static void VoiceProfile(string speaker,
            out float pitch, out float rate)
        {
            string who = (speaker ?? string.Empty).Trim()
                .ToUpperInvariant();
            int hash = SpeakerHash(speaker);
            string first = who.Split(' ')[0];
            bool female = IsFemaleSpeaker(first);
            // Hero: one consistent, appropriate male voice on
            // every line (Jesse v559) -- steady, warm, low.
            if (who == "KEITH" || who.StartsWith("KEITH")
                || who == "DORIAN" || who.StartsWith("DORIAN"))
            {
                // v607: hero lines are pre-recorded at announcer
                // quality (Keith's voice matched to his Galaxy
                // on Fire 2 lines); this is only the fallback
                // for a line with no recording, kept natural
                // instead of the old generic deep pitch.
                pitch = 0.94f;
                rate = 0.97f;
                return;
            }
            if (who == "VEX")
            {
                pitch = 0.66f;
                rate = 0.90f;
                return;
            }
            // Known characters, matched to gender and species
            // (Jesse v559): Carla/Mara/Sera/Maren women, Gunant
            // an older Terran man, Kess a Grey (high, thin,
            // quick), Orrux an Octopod (deep, slow).
            if (who == "CARLA" || who.StartsWith("MAREN"))
            {
                pitch = 1.16f;
                rate = 0.98f;
                return;
            }
            if (who == "MARA" || who.StartsWith("SERA"))
            {
                pitch = 1.04f;
                rate = 0.98f;
                return;
            }
            if (who.StartsWith("GUNANT"))
            {
                pitch = 0.74f;
                rate = 0.92f;
                return;
            }
            if (who == "KESS")
            {
                pitch = 1.22f;
                rate = 1.03f;
                return;
            }
            if (who == "ORRUX")
            {
                pitch = 0.72f;
                rate = 0.88f;
                return;
            }
            if (who.StartsWith("PIRATE"))
            {
                pitch = 0.68f;
                rate = 0.94f;
                return;
            }
            // Alien cast members (the same one-in-seven whose
            // portrait is an alien) sound alien, not human:
            // half deep and slow (Vossk/Octopod-like), half
            // high and quick (Grey/Nivelian-like), seeded by
            // name so a character always sounds the same.
            if (hash % 7 == 3 && !IsExcludedVoiceSpeaker(speaker))
            {
                // Alien cast, still distinct but no longer the
                // extreme generic pitch shift (v607).
                if ((hash / 7) % 2 == 0)
                {
                    pitch = 0.74f + (hash % 11) / 100f;
                    rate = 0.90f + (hash / 13 % 7) / 100f;
                }
                else
                {
                    pitch = 1.16f + (hash % 13) / 100f;
                    rate = 1.00f + (hash / 17 % 7) / 100f;
                }
                return;
            }
            if (IsExcludedVoiceSpeaker(speaker))
            {
                if (female)
                {
                    pitch = 1.08f + (hash % 25) / 100f;
                }
                else
                {
                    pitch = 0.72f + (hash % 27) / 100f;
                }
                rate = 0.88f + (hash / 29 % 21) / 100f;
                return;
            }
            // v607 (Jesse): every character a different pitch
            // across the natural spectrum -- men spread
            // low-to-high through the male range, women through
            // theirs -- instead of one generic device voice
            // pitch-shifted until it sounded robotic.
            if (female)
            {
                pitch = 0.98f + (hash % 17) / 100f;
            }
            else
            {
                pitch = 0.82f + (hash % 27) / 100f;
            }
            rate = 0.94f + (hash / 29 % 11) / 100f;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject textToSpeech;
        private bool textToSpeechTried;
        private int speechToken;

        private AndroidJavaObject EnsureTextToSpeech()
        {
            if (textToSpeech != null || textToSpeechTried)
            {
                return textToSpeech;
            }
            textToSpeechTried = true;
            try
            {
                AndroidJavaClass unityPlayer = new AndroidJavaClass(
                    "com.unity3d.player.UnityPlayer");
                AndroidJavaObject activity = unityPlayer
                    .GetStatic<AndroidJavaObject>("currentActivity");
                if (activity == null)
                {
                    return null;
                }
                textToSpeech = new AndroidJavaObject(
                    "android.speech.tts.TextToSpeech",
                    activity, (object)null);
                AndroidJavaObject locale = new AndroidJavaObject(
                    "java.util.Locale", "en", "US");
                textToSpeech.Call<int>("setLanguage", locale);
            }
            catch (Exception)
            {
                textToSpeech = null;
            }
            return textToSpeech;
        }


        // Pick an actual female/male device voice to match the
        // speaker's gender where the engine offers one (Google
        // TTS voice names carry #female/#male); pitch/pace from
        // VoiceProfile still shape it per character. Best
        // effort: any failure keeps the engine default voice.
        private void ApplyGenderVoice(AndroidJavaObject tts,
            string speaker)
        {
            try
            {
                string first = (speaker ?? string.Empty).Trim()
                    .ToUpperInvariant().Split(' ')[0];
                bool female = IsFemaleSpeaker(first)
                    || first == "CARLA" || first == "MARA";
                string want = female ? "female" : "male";
                bool excluded = IsExcludedVoiceSpeaker(speaker);
                AndroidJavaObject voices = tts.Call<AndroidJavaObject>(
                    "getVoices");
                if (voices == null)
                {
                    return;
                }
                AndroidJavaObject iterator =
                    voices.Call<AndroidJavaObject>("iterator");
                AndroidJavaObject best = null;
                int bestScore = int.MinValue;
                while (iterator.Call<bool>("hasNext"))
                {
                    AndroidJavaObject voice =
                        iterator.Call<AndroidJavaObject>("next");
                    string name = voice.Call<string>("getName");
                    if (name == null)
                    {
                        continue;
                    }
                    string lower = name.ToLowerInvariant();
                    if (!lower.StartsWith("en"))
                    {
                        continue;
                    }
                    if (excluded)
                    {
                        // Left alone (Jesse): original first
                        // gender-matching English voice.
                        if (lower.Contains(want))
                        {
                            tts.Call<int>("setVoice", voice);
                            return;
                        }
                        continue;
                    }
                    // v607 (Jesse): pick the highest-quality
                    // English voice the device offers for this
                    // speaker's gender -- the announcer/hangar
                    // clips are studio-quality recordings, so a
                    // line with no recording should at least use
                    // the best neural voice on the phone, not
                    // the first generic one in the list.
                    int score = 0;
                    if (lower.Contains(want))
                    {
                        score += 1000;
                    }
                    else if (lower.Contains(female ? "male" : "female"))
                    {
                        score -= 1000;
                    }
                    if (lower.StartsWith("en-us")
                        || lower.StartsWith("en_us"))
                    {
                        score += 200;
                    }
                    if (lower.Contains("neural")
                        || lower.Contains("natural")
                        || lower.Contains("wavenet"))
                    {
                        score += 300;
                    }
                    try
                    {
                        // Voice.QUALITY_VERY_LOW..VERY_HIGH
                        // (100..500).
                        score += voice.Call<int>("getQuality");
                    }
                    catch (Exception)
                    {
                    }
                    try
                    {
                        if (voice.Call<bool>(
                                "isNetworkConnectionRequired"))
                        {
                            // Prefer a voice that still works
                            // offline in a hangar with no signal.
                            score -= 150;
                        }
                    }
                    catch (Exception)
                    {
                    }
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = voice;
                    }
                }
                if (best != null)
                {
                    tts.Call<int>("setVoice", best);
                }
            }
            catch (Exception)
            {
            }
        }

        private void SpeakLine(string speaker, string line)
        {
            AndroidJavaObject tts = EnsureTextToSpeech();
            if (tts == null || string.IsNullOrEmpty(line))
            {
                return;
            }
            speechToken += 1;
            int token = speechToken;
            AudioManager.SetNarrationMusicDuck(true);
            StartCoroutine(SpeakRoutine(tts, speaker, line, token));
        }

        private IEnumerator SpeakRoutine(AndroidJavaObject tts,
            string speaker, string line, int token)
        {
            float pitch;
            float rate;
            VoiceProfile(speaker, out pitch, out rate);
            string spoken = line.Replace("—", ", ")
                .Replace("–", ", ").Replace("…", "...")
                .Replace("▸", string.Empty);
            // The speech engine initialises asynchronously; retry
            // until it accepts the line or the player moves on.
            for (int attempt = 0; attempt < 24; attempt++)
            {
                if (token != speechToken)
                {
                    yield break;
                }
                int result = -1;
                try
                {
                    ApplyGenderVoice(tts, speaker);
                    tts.Call<int>("setPitch", pitch);
                    tts.Call<int>("setSpeechRate", rate);
                    result = tts.Call<int>("speak", spoken, 0,
                        (AndroidJavaObject)null,
                        "groundfire-dialogue-" + token);
                }
                catch (Exception)
                {
                    result = -1;
                }
                if (result == 0)
                {
                    yield break;
                }
                yield return new WaitForSecondsRealtime(0.4f);
            }
        }

        private void StopSpeech()
        {
            speechToken += 1;
            if (textToSpeech != null)
            {
                try
                {
                    textToSpeech.Call<int>("stop");
                }
                catch (Exception)
                {
                }
            }
        }
#else
        private void SpeakLine(string speaker, string line)
        {
            // Recorded clips carry the voice off Android; the
            // portrait and text still show everywhere.
        }

        private void StopSpeech()
        {
        }
#endif

        // ---------- code-built UI (legacy UnityEngine.UI only) ----------

        private void BuildUI()
        {
            canvasObj = new GameObject("DialogueCanvas");
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Above the garage (100) and touch controls (120):
            // mission conversations open from the board.
            canvas.sortingOrder = 135;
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
