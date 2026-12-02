using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Shared colour-wheel picker (2026-12-01, Jesse: "add
    /// colorwheel in both paint sections, hangar and model
    /// settings"). One picker, used by the hangar repaint tab
    /// (GarageUI) and the Model Settings paint section
    /// (ModelSettingsMenu) — the 16-colour palette stays exactly
    /// as-is in both places; the wheel is an addition for any
    /// colour the palette doesn't have.
    ///
    /// The wheel texture is generated procedurally at runtime
    /// (256x256: hue around the circle, saturation toward the
    /// centre, value 1) — no new texture asset is shipped. A
    /// separate brightness slider sets value, so dark colours are
    /// pickable too. Dragging on the wheel updates the preview
    /// swatch + hex live but never repaints the ship: the paint
    /// is committed once, on APPLY, through the caller's normal
    /// palette path (OnPaintPaletteColor), exactly as if the user
    /// had tapped that colour in the palette. CANCEL closes with
    /// no change. The popup is modal — its full-screen dim blocks
    /// touches to the menu behind it.
    ///
    /// Touch-first: the wheel takes pointer down + drag (finger),
    /// the brightness slider is a standard Unity Slider, and the
    /// panel is sized for a landscape phone (1280x720 reference).
    /// No "recent colours" list — out of scope for this pass.
    /// </summary>
    public static class ColorWheelPicker
    {
        // Panel 780x560 in the 1280x720 reference space, centred.
        private const float PanelWidth = 780f;
        private const float PanelHeight = 560f;
        private const int WheelTextureSize = 256;
        private const float WheelSize = 300f;
        private const float WheelRadius = WheelSize * 0.5f;

        // Same dark/gold/orange language as the two paint UIs.
        private static readonly Color PanelColor = new Color(0.07f, 0.08f, 0.10f, 0.97f);
        private static readonly Color TitleColor = new Color(1f, 0.72f, 0.15f, 1f);
        private static readonly Color TextColor = new Color(0.92f, 0.92f, 0.90f, 1f);
        private static readonly Color MutedColor = new Color(0.65f, 0.65f, 0.62f, 1f);
        private static readonly Color ApplyColor = new Color(0.85f, 0.55f, 0.10f, 1f);
        private static readonly Color ButtonHighlighted = new Color(1f, 0.68f, 0.20f, 1f);
        private static readonly Color ButtonPressed = new Color(0.65f, 0.42f, 0.08f, 1f);
        private static readonly Color CancelColor = new Color(0.16f, 0.16f, 0.19f, 1f);
        private static readonly Color DimColor = new Color(0f, 0f, 0f, 0.65f);

        private static GameObject pickerRoot;
        private static RectTransform wheelRect;
        private static RectTransform markerRect;
        private static Image previewImage;
        private static Text hexText;
        private static Slider brightnessSlider;
        private static Texture2D gradientTexture;
        private static Action<Color> onApply;
        private static float hue;
        private static float saturation;
        private static float value = 1f;

        // The wheel texture is built once and kept for the session
        // (it is a pure function of HSV — nothing per-open to redo).
        private static Texture2D wheelTexture;
        private static Sprite markerSprite;

        /// <summary>True while the picker popup is open.</summary>
        public static bool IsOpen
        {
            get { return pickerRoot != null; }
        }

        /// <summary>
        /// Shows the modal picker above the given canvas root
        /// (the caller's canvas transform — the picker is added as
        /// its last child, so it renders above the menu). The wheel
        /// starts on <paramref name="initial"/>. APPLY closes the
        /// popup and invokes <paramref name="onApply"/> once with
        /// the picked colour; CANCEL closes with no callback.
        /// Replaces any picker already open.
        /// </summary>
        public static void Show(Transform canvasRoot, Color initial, Action<Color> onApplyCallback)
        {
            if (canvasRoot == null)
            {
                return;
            }
            Hide();
            onApply = onApplyCallback;
            Color.RGBToHSV(initial, out hue, out saturation, out value);
            if (saturation < 0.01f)
            {
                // A grey/white start has no hue to show on the wheel
                // — park the marker on red so the first drag reads.
                hue = 0f;
            }

            pickerRoot = new GameObject("ColorWheelPicker", typeof(RectTransform));
            pickerRoot.transform.SetParent(canvasRoot, false);
            pickerRoot.transform.SetAsLastSibling();
            pickerRoot.AddComponent<PickerRoot>();
            RectTransform rootRect = pickerRoot.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;
            Image dim = pickerRoot.AddComponent<Image>();
            dim.color = DimColor;

            GameObject panelGO = new GameObject("ColorWheelPanel", typeof(RectTransform));
            panelGO.transform.SetParent(pickerRoot.transform, false);
            Image panelImage = panelGO.AddComponent<Image>();
            panelImage.color = PanelColor;
            RectTransform panelRect = panelGO.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(PanelWidth, PanelHeight);

            Text title = MakeText(panelGO.transform, "CUSTOM COLOUR", 28, TitleColor, TextAnchor.MiddleLeft);
            Place(title.rectTransform, 24f, 756f, 16f, 56f);

            // --- wheel (left) ---
            GameObject wheelGO = new GameObject("Wheel", typeof(RectTransform));
            wheelGO.transform.SetParent(panelGO.transform, false);
            RawImage wheelImage = wheelGO.AddComponent<RawImage>();
            wheelImage.texture = WheelTexture();
            // Taps near the corners land on the nearest rim hue
            // (OnWheelPointer clamps the radius to 1) — RawImage
            // has no alpha hit test, so the square takes the touch.
            wheelRect = wheelGO.GetComponent<RectTransform>();
            Place(wheelRect, 24f, 24f + WheelSize, 76f, 76f + WheelSize);

            GameObject markerGO = new GameObject("WheelMarker", typeof(RectTransform));
            markerGO.transform.SetParent(wheelGO.transform, false);
            Image markerImage = markerGO.AddComponent<Image>();
            markerImage.sprite = MarkerSprite();
            markerImage.raycastTarget = false;
            markerRect = markerGO.GetComponent<RectTransform>();
            markerRect.anchorMin = new Vector2(0.5f, 0.5f);
            markerRect.anchorMax = new Vector2(0.5f, 0.5f);
            markerRect.pivot = new Vector2(0.5f, 0.5f);
            markerRect.sizeDelta = new Vector2(28f, 28f);

            EventTrigger wheelTrigger = wheelGO.AddComponent<EventTrigger>();
            EventTrigger.Entry down = new EventTrigger.Entry();
            down.eventID = EventTriggerType.PointerDown;
            down.callback.AddListener(delegate (BaseEventData data) { OnWheelPointer((PointerEventData)data); });
            wheelTrigger.triggers.Add(down);
            EventTrigger.Entry drag = new EventTrigger.Entry();
            drag.eventID = EventTriggerType.Drag;
            drag.callback.AddListener(delegate (BaseEventData data) { OnWheelPointer((PointerEventData)data); });
            wheelTrigger.triggers.Add(drag);

            Text brightnessLabel = MakeText(panelGO.transform, "BRIGHTNESS", 18, MutedColor, TextAnchor.MiddleLeft);
            Place(brightnessLabel.rectTransform, 24f, 324f, 392f, 420f);

            brightnessSlider = BuildBrightnessSlider(panelGO.transform, 24f, 424f);
            brightnessSlider.SetValueWithoutNotify(value);
            brightnessSlider.onValueChanged.AddListener(delegate (float v)
            {
                value = Mathf.Clamp01(v);
                UpdatePreview();
            });

            // --- right column: preview + hex + APPLY / CANCEL ---
            Text previewLabel = MakeText(panelGO.transform, "PREVIEW", 18, MutedColor, TextAnchor.MiddleLeft);
            Place(previewLabel.rectTransform, 348f, 756f, 76f, 104f);

            GameObject swatchGO = new GameObject("PreviewSwatch", typeof(RectTransform));
            swatchGO.transform.SetParent(panelGO.transform, false);
            previewImage = swatchGO.AddComponent<Image>();
            previewImage.color = Color.white;
            previewImage.raycastTarget = false;
            Place(swatchGO.GetComponent<RectTransform>(), 348f, 548f, 108f, 218f);

            hexText = MakeText(panelGO.transform, "#FFFFFF", 24, TextColor, TextAnchor.MiddleLeft);
            Place(hexText.rectTransform, 348f, 756f, 226f, 262f);

            Button applyButton = MakeButton(panelGO.transform, "APPLY", 22, ApplyColor, OnApplyClicked);
            Place(applyButton.GetComponent<RectTransform>(), 348f, 756f, 300f, 372f);
            Button cancelButton = MakeButton(panelGO.transform, "CANCEL", 22, CancelColor, OnCancelClicked);
            Place(cancelButton.GetComponent<RectTransform>(), 348f, 756f, 388f, 460f);

            RebuildGradient();
            UpdatePreview();
        }

        /// <summary>Closes the picker with no callback.</summary>
        public static void Hide()
        {
            if (pickerRoot != null)
            {
                // OnDestroy on PickerRoot clears the static fields.
                UnityEngine.Object.Destroy(pickerRoot);
            }
            pickerRoot = null;
            wheelRect = null;
            markerRect = null;
            previewImage = null;
            hexText = null;
            brightnessSlider = null;
            onApply = null;
        }

        private static void OnRootDestroyed(GameObject root)
        {
            // Only clear when the destroyed root is the current
            // one: Show() destroys the old root and builds a new
            // one in the same frame, and the old root's deferred
            // OnDestroy must not wipe the new picker's fields.
            if (pickerRoot != root)
            {
                return;
            }
            pickerRoot = null;
            wheelRect = null;
            markerRect = null;
            previewImage = null;
            hexText = null;
            brightnessSlider = null;
            onApply = null;
        }

        private static void OnApplyClicked()
        {
            Color picked = Color.HSVToRGB(hue, saturation, value);
            Action<Color> callback = onApply;
            Hide();
            if (callback != null)
            {
                callback(picked);
            }
        }

        private static void OnCancelClicked()
        {
            Hide();
        }

        private static void OnWheelPointer(PointerEventData data)
        {
            if (wheelRect == null || data == null)
            {
                return;
            }
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                wheelRect, data.position, data.pressEventCamera, out local))
            {
                return;
            }
            float dx = local.x / WheelRadius;
            float dy = local.y / WheelRadius;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            if (r > 1f)
            {
                // Dragged past the rim: clamp to the rim's hue.
                dx /= r;
                dy /= r;
                r = 1f;
            }
            float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            if (angle < 0f)
            {
                angle += 360f;
            }
            hue = angle / 360f;
            saturation = Mathf.Clamp01(r);
            RebuildGradient();
            UpdatePreview();
        }

        private static void UpdatePreview()
        {
            Color picked = Color.HSVToRGB(hue, saturation, value);
            if (previewImage != null)
            {
                previewImage.color = picked;
            }
            if (hexText != null)
            {
                hexText.text = ColorHex(picked);
            }
            if (markerRect != null)
            {
                float angle = hue * 360f * Mathf.Deg2Rad;
                markerRect.anchoredPosition = new Vector2(
                    Mathf.Cos(angle) * saturation * WheelRadius,
                    Mathf.Sin(angle) * saturation * WheelRadius);
            }
        }

        private static string ColorHex(Color color)
        {
            int r = Mathf.Clamp(Mathf.RoundToInt(color.r * 255f), 0, 255);
            int g = Mathf.Clamp(Mathf.RoundToInt(color.g * 255f), 0, 255);
            int b = Mathf.Clamp(Mathf.RoundToInt(color.b * 255f), 0, 255);
            return "#" + r.ToString("X2") + g.ToString("X2") + b.ToString("X2");
        }

        // --- wheel / marker / gradient textures (procedural) ---

        private static Texture2D WheelTexture()
        {
            if (wheelTexture != null)
            {
                return wheelTexture;
            }
            int size = WheelTextureSize;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "ColorWheelPicker_Wheel";
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                // Texture row 0 is the bottom: dy is up.
                float dy = ((y + 0.5f) / size - 0.5f) * 2f;
                for (int x = 0; x < size; x++)
                {
                    float dx = ((x + 0.5f) / size - 0.5f) * 2f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 1f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }
                    float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    if (angle < 0f)
                    {
                        angle += 360f;
                    }
                    Color c = Color.HSVToRGB(angle / 360f, r, 1f);
                    pixels[y * size + x] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255),
                        255);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            wheelTexture = tex;
            return tex;
        }

        private static Sprite MarkerSprite()
        {
            if (markerSprite != null)
            {
                return markerSprite;
            }
            int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "ColorWheelPicker_Marker";
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float dy = ((y + 0.5f) / size - 0.5f) * 2f;
                for (int x = 0; x < size; x++)
                {
                    float dx = ((x + 0.5f) / size - 0.5f) * 2f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    // White ring: opaque between 0.72 and 1.0 of the
                    // half-size, transparent inside and outside.
                    byte a = (r >= 0.72f && r <= 1f) ? (byte)255 : (byte)0;
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            markerSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
            return markerSprite;
        }

        private static void RebuildGradient()
        {
            if (gradientTexture == null)
            {
                gradientTexture = new Texture2D(WheelTextureSize, 16, TextureFormat.RGBA32, false);
                gradientTexture.name = "ColorWheelPicker_Brightness";
            }
            Color32[] pixels = new Color32[WheelTextureSize * 16];
            for (int x = 0; x < WheelTextureSize; x++)
            {
                float t = (x + 0.5f) / WheelTextureSize;
                Color c = Color.HSVToRGB(hue, saturation, t);
                Color32 c32 = new Color32(
                    (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255),
                    255);
                for (int y = 0; y < 16; y++)
                {
                    pixels[y * WheelTextureSize + x] = c32;
                }
            }
            gradientTexture.SetPixels32(pixels);
            gradientTexture.Apply(false, false);
            if (brightnessSlider != null)
            {
                RawImage bg = brightnessSlider.GetComponent<RawImage>();
                if (bg != null)
                {
                    bg.texture = gradientTexture;
                }
            }
        }

        private static Slider BuildBrightnessSlider(Transform panel, float xMin, float yTop)
        {
            GameObject sliderGO = new GameObject("BrightnessSlider", typeof(RectTransform));
            sliderGO.transform.SetParent(panel, false);
            // The gradient RawImage is the slider's own raycast
            // target, so the whole track drags.
            RawImage bg = sliderGO.AddComponent<RawImage>();
            bg.texture = gradientTexture;
            bg.color = Color.white;
            RectTransform sliderRect = sliderGO.GetComponent<RectTransform>();
            Place(sliderRect, xMin, xMin + WheelSize, yTop, yTop + 44f);

            Slider slider = sliderGO.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            slider.transition = Selectable.Transition.None;

            GameObject handleAreaGO = new GameObject("HandleArea", typeof(RectTransform));
            handleAreaGO.transform.SetParent(sliderGO.transform, false);
            RectTransform handleAreaRect = handleAreaGO.GetComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(8f, 2f);
            handleAreaRect.offsetMax = new Vector2(-8f, -2f);

            GameObject handleGO = new GameObject("Handle", typeof(RectTransform));
            handleGO.transform.SetParent(handleAreaGO.transform, false);
            Image handleImage = handleGO.AddComponent<Image>();
            handleImage.color = TextColor;
            handleImage.raycastTarget = false;
            RectTransform handleRect = handleGO.GetComponent<RectTransform>();
            handleRect.anchorMin = new Vector2(0f, 0.5f);
            handleRect.anchorMax = new Vector2(0f, 0.5f);
            handleRect.pivot = new Vector2(0.5f, 0.5f);
            handleRect.sizeDelta = new Vector2(26f, 40f);
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImage;
            return slider;
        }

        // --- small construction helpers (same pattern as the two
        // paint UIs: Arial builtin font, Image + Button + Text) ---

        // Top-anchored placement inside a panel: x from the panel's
        // left edge, y down from the panel top.
        private static void Place(RectTransform rect, float xMin, float xMax, float yTop, float yBottom)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(xMin, -yTop);
            rect.sizeDelta = new Vector2(xMax - xMin, yBottom - yTop);
        }

        private static Text MakeText(Transform parent, string content, int fontSize, Color color, TextAnchor anchor)
        {
            GameObject go = new GameObject("Text", typeof(RectTransform));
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

        private static Button MakeButton(Transform parent, string label, int fontSize, Color color, UnityAction onClick)
        {
            GameObject go = new GameObject("Button", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = ButtonHighlighted;
            colors.pressedColor = ButtonPressed;
            button.colors = colors;
            button.onClick.AddListener(AudioManager.PlayClick);
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }
            Text labelText = MakeText(go.transform, label, fontSize, TextColor, TextAnchor.MiddleCenter);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return button;
        }

        // Clears the static references if the menu (and the picker
        // with it) is destroyed while the popup is open.
        private sealed class PickerRoot : MonoBehaviour
        {
            private void OnDestroy()
            {
                OnRootDestroyed(gameObject);
            }
        }
    }
}
