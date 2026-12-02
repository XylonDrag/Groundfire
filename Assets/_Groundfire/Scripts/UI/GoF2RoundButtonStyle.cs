using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// GoF2-style round gameplay buttons (Jesse, 2026-12-01):
    /// "keep the colors of ground fire but give it the style of
    /// GOF2. For the buttons."
    ///
    /// Reference: a real Galaxy on Fire 2 HD screenshot from the
    /// workspace (Screenshot_2024-03-21-17-52-36-038_...png) and
    /// Jesse's shots 1003529502_187 / 1003529506_188 — which are
    /// GoF2 itself, not Groundfire: the joystick (concentric steel
    /// rings + four-arrow knob) and the FIRE disc are pixel-identical
    /// to the 2024 GoF2 shot, and Groundfire's code had no button
    /// sprite at all (plain tinted squares). So this is a from-scratch
    /// GoF2 treatment, not a tweak: thick metallic ring border, dark
    /// translucent centre with a radial glow, top gloss, and the
    /// GoF2 joystick (ringed base + arrow knob).
    ///
    /// Why two elements per button: a luminance-only sprite
    /// multiplied by the dark tap tint (0.12,0.14,0.18) makes the
    /// ring nearly invisible against space — GoF2's ring is bright
    /// steel whatever the centre colour. So each button is a
    /// tinted CENTRE (luminance sprite; the button's own colour and
    /// every existing state recolour keep working untouched) plus a
    /// baked-steel RING child (bright in every state, like GoF2's).
    /// The joystick base + knob are fully baked — their colours
    /// never change at runtime (only the knob's position moves).
    ///
    /// Same pattern as BeveledButtonStyle (procedural Texture2D,
    /// cached, no art assets). Pixel math mirrors
    /// ~/workspace/gof2_buttons/gen_round.py, which renders the
    /// same sprites to PNG for visual checks (mock_hud.png).
    ///
    /// Wiring: MobileControls.CreateHoldButton / CreateTapButton
    /// apply the round centre + ring; a button clearly wider than
    /// tall swaps to the rounded-rect strip pair via SetStrip
    /// (FitButtonToLabel decides by the final shape, 1.3x). Since
    /// 2026-12-02 every gameplay button is at least 84x80 (the
    /// BRAKE floor), no HUD button is a strip any more — the old
    /// wide strips (AUTO FIRE 90x36, TARGET 72x36, SELF-DESTRUCT
    /// / AUTODOCK / STEALTH / ROLL 80x64) are ~square and use the
    /// round pair again (SetRound). Any future button built with
    /// those two creators gets the treatment automatically. Sizes,
    /// positions, hit areas and all button colours are unchanged.
    /// </summary>
    public static class GoF2RoundButtonStyle
    {
        // --- shared tuning (same values as gen_round.py) ---
        private const float RingOuter = 0.500f;
        private const float RingInner = 0.440f;
        private const float CentreEdgeLum = 0.42f;
        private const float CentreMidLum = 0.80f;
        private const float CentreAlpha = 0.85f;
        private const float GlossStrength = 0.16f;
        private const float EdgeAa = 0.012f;

        // Baked steel ring: bright top, dimmer bottom (rim light).
        private static readonly Color SteelTop = new Color(0.88f, 0.93f, 1.00f);
        private static readonly Color SteelBot = new Color(0.42f, 0.52f, 0.66f);

        private const int RoundSize = 256;
        private const int StripWidth = 256;
        private const int StripHeight = 128;
        private const float StripRadius = 24f;
        private const float StripBorder = 12f;
        private const int KnobSize = 128;

        private static readonly Dictionary<string, Sprite> spriteCache =
            new Dictionary<string, Sprite>();

        /// <summary>Round button centre (luminance): radial glow + gloss.</summary>
        public static Sprite Centre { get { return Get("centre", BuildCentre); } }

        /// <summary>Round button ring (baked steel).</summary>
        public static Sprite Ring { get { return Get("ring", BuildRing); } }

        /// <summary>Rounded-rect button centre (luminance).</summary>
        public static Sprite StripCentre { get { return Get("stripCentre", BuildStripCentre); } }

        /// <summary>Rounded-rect button ring (baked steel).</summary>
        public static Sprite StripRing { get { return Get("stripRing", BuildStripRing); } }

        /// <summary>Joystick base (baked): dark disc, steel rings.</summary>
        public static Sprite JoystickRing { get { return Get("joyRing", BuildJoystickRing); } }

        /// <summary>Joystick knob (baked blue steel, 4 dark arrows).</summary>
        public static Sprite JoystickKnob { get { return Get("knob", BuildJoystickKnob); } }

        private static Sprite Get(string key, System.Func<Texture2D> build)
        {
            Sprite cached;
            if (spriteCache.TryGetValue(key, out cached) && cached != null)
            {
                return cached;
            }
            Texture2D tex = build();
            Sprite sprite = Sprite.Create(tex,
                new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect);
            spriteCache[key] = sprite;
            return sprite;
        }

        /// <summary>
        /// Adds the baked-steel ring as a child of a button root.
        /// raycastTarget is false so touches still hit the root
        /// Image (the ring never intercepts input). Returns the ring
        /// Image so callers can swap it (SetStrip).
        /// </summary>
        public static Image AddRing(GameObject buttonRoot)
        {
            GameObject ringObj = new GameObject("Ring");
            ringObj.transform.SetParent(buttonRoot.transform, false);
            Image ringImage = ringObj.AddComponent<Image>();
            ringImage.sprite = Ring;
            ringImage.color = Color.white;
            ringImage.raycastTarget = false;
            RectTransform rect = ringObj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return ringImage;
        }

        /// <summary>
        /// Swaps a rounded-rect strip button back to the round pair
        /// (the 2:1 strip sprite squashes at near-square sizes —
        /// elliptical corners, uneven ring — so a button that ends
        /// up about as tall as wide uses the round pair instead).
        /// Call after the sizeDelta override.
        /// </summary>
        public static void SetRound(GameObject buttonRoot)
        {
            if (buttonRoot == null)
            {
                return;
            }
            Image centreImage = buttonRoot.GetComponent<Image>();
            if (centreImage != null)
            {
                centreImage.sprite = Centre;
            }
            Transform ringTransform = buttonRoot.transform.Find("Ring");
            if (ringTransform != null)
            {
                Image ringImage = ringTransform.GetComponent<Image>();
                if (ringImage != null)
                {
                    ringImage.sprite = Ring;
                }
            }
        }

        /// <summary>
        /// Swaps a round button to the rounded-rect strip pair.
        /// Only for buttons clearly wider than tall (FitButtonToLabel
        /// calls this when width > 1.3x height); a near-square
        /// button keeps the round pair (SetRound). Call after the
        /// sizeDelta override.
        /// </summary>
        public static void SetStrip(GameObject buttonRoot)
        {
            if (buttonRoot == null)
            {
                return;
            }
            Image centreImage = buttonRoot.GetComponent<Image>();
            if (centreImage != null)
            {
                centreImage.sprite = StripCentre;
            }
            Transform ringTransform = buttonRoot.transform.Find("Ring");
            if (ringTransform != null)
            {
                Image ringImage = ringTransform.GetComponent<Image>();
                if (ringImage != null)
                {
                    ringImage.sprite = StripRing;
                }
            }
        }

        private static Texture2D NewTexture(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.hideFlags = HideFlags.DontSave;
            return tex;
        }

        private static Color Steel(float t)
        {
            return Color.Lerp(SteelBot, SteelTop, t);
        }

        private static Texture2D BuildCentre()
        {
            int s = RoundSize;
            Texture2D tex = NewTexture(s, s);
            Color[] px = new Color[s * s];
            float c = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                float py = y + 0.5f;
                float t = py / s; // 0 bottom, 1 top
                for (int x = 0; x < s; x++)
                {
                    float pix = x + 0.5f;
                    float dx = (pix - c) / c;
                    float dy = (py - c) / c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 0.44f)
                    {
                        px[y * s + x] = new Color(0f, 0f, 0f, 0f);
                        continue;
                    }
                    float aa = Mathf.Clamp01((0.44f - r) / EdgeAa);
                    float g = Mathf.Max(1f - (r / 0.44f) * (r / 0.44f), 0f);
                    float lum = Mathf.Lerp(CentreEdgeLum, CentreMidLum, g);
                    lum += GlossStrength * Mathf.SmoothStep(0.55f, 1f, t);
                    lum = Mathf.Clamp01(lum);
                    px[y * s + x] = new Color(lum, lum, lum, CentreAlpha * aa);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildRing()
        {
            int s = RoundSize;
            Texture2D tex = NewTexture(s, s);
            Color[] px = new Color[s * s];
            float c = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                float py = y + 0.5f;
                float t = py / s;
                for (int x = 0; x < s; x++)
                {
                    float pix = x + 0.5f;
                    float dx = (pix - c) / c;
                    float dy = (py - c) / c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > RingOuter || r < RingInner - 0.012f)
                    {
                        px[y * s + x] = new Color(0f, 0f, 0f, 0f);
                        continue;
                    }
                    float aa = Mathf.Clamp01((RingOuter - r) / EdgeAa);
                    float band = Mathf.SmoothStep(RingInner - 0.012f, RingInner + 0.004f, r)
                        * (1f - Mathf.SmoothStep(RingOuter - 0.008f, RingOuter, r));
                    Color col = Steel(t);
                    float edge = Mathf.SmoothStep(0.486f, 0.500f, r);
                    col = new Color(
                        Mathf.Min(col.r + 0.12f * edge, 1f),
                        Mathf.Min(col.g + 0.12f * edge, 1f),
                        Mathf.Min(col.b + 0.12f * edge, 1f), 1f);
                    float groove = Mathf.Exp(-Mathf.Pow((r - RingInner) / 0.006f, 2f));
                    col = new Color(
                        col.r * (1f - 0.45f * groove),
                        col.g * (1f - 0.45f * groove),
                        col.b * (1f - 0.45f * groove), 1f);
                    px[y * s + x] = new Color(col.r, col.g, col.b, band * aa);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildStripCentre()
        {
            int w = StripWidth;
            int h = StripHeight;
            Texture2D tex = NewTexture(w, h);
            Color[] px = new Color[w * h];
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float hx = w * 0.5f;
            float hy = h * 0.5f;
            for (int y = 0; y < h; y++)
            {
                float py = y + 0.5f;
                float t = py / h;
                for (int x = 0; x < w; x++)
                {
                    float pix = x + 0.5f;
                    float qx = Mathf.Abs(pix - cx) - (hx - StripRadius);
                    float qy = Mathf.Abs(py - cy) - (hy - StripRadius);
                    float ox = Mathf.Max(qx, 0f);
                    float oy = Mathf.Max(qy, 0f);
                    float d = Mathf.Sqrt(ox * ox + oy * oy)
                        + Mathf.Min(Mathf.Max(qx, qy), 0f) - StripRadius;
                    if (d > -10f)
                    {
                        px[y * w + x] = new Color(0f, 0f, 0f, 0f);
                        continue;
                    }
                    float aa = Mathf.Clamp01((-10f - d) / 1.5f);
                    float ex = (pix - cx) / hx;
                    float ey = (py - cy) / hy;
                    float e = Mathf.Min(Mathf.Sqrt(ex * ex + ey * ey), 1f);
                    float lum = Mathf.Lerp(CentreEdgeLum, CentreMidLum, 1f - e * e);
                    lum += GlossStrength * Mathf.SmoothStep(0.55f, 1f, t);
                    lum = Mathf.Clamp01(lum);
                    px[y * w + x] = new Color(lum, lum, lum, CentreAlpha * aa);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildStripRing()
        {
            int w = StripWidth;
            int h = StripHeight;
            Texture2D tex = NewTexture(w, h);
            Color[] px = new Color[w * h];
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float hx = w * 0.5f;
            float hy = h * 0.5f;
            for (int y = 0; y < h; y++)
            {
                float py = y + 0.5f;
                float t = py / h;
                for (int x = 0; x < w; x++)
                {
                    float pix = x + 0.5f;
                    float qx = Mathf.Abs(pix - cx) - (hx - StripRadius);
                    float qy = Mathf.Abs(py - cy) - (hy - StripRadius);
                    float ox = Mathf.Max(qx, 0f);
                    float oy = Mathf.Max(qy, 0f);
                    float d = Mathf.Sqrt(ox * ox + oy * oy)
                        + Mathf.Min(Mathf.Max(qx, qy), 0f) - StripRadius;
                    if (d > 0f || d < -StripBorder - 1.5f)
                    {
                        px[y * w + x] = new Color(0f, 0f, 0f, 0f);
                        continue;
                    }
                    float aa = Mathf.Clamp01(0.5f - d);
                    float depth = -d;
                    float band = 1f - Mathf.SmoothStep(StripBorder - 1.5f, StripBorder + 1.5f, depth);
                    Color col = Steel(t);
                    float edge = 1f - Mathf.SmoothStep(0f, 2.5f, depth);
                    col = new Color(
                        Mathf.Min(col.r + 0.12f * edge, 1f),
                        Mathf.Min(col.g + 0.12f * edge, 1f),
                        Mathf.Min(col.b + 0.12f * edge, 1f), 1f);
                    px[y * w + x] = new Color(col.r, col.g, col.b, band * aa);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildJoystickRing()
        {
            int s = RoundSize;
            Texture2D tex = NewTexture(s, s);
            Color[] px = new Color[s * s];
            float c = s * 0.5f;
            float[] rings = { 0.16f, 0.27f, 0.38f, 0.465f };
            Color steelLine = new Color(0.72f, 0.82f, 0.96f);
            Color rimCol = new Color(0.78f, 0.86f, 1.00f);
            for (int y = 0; y < s; y++)
            {
                float py = y + 0.5f;
                for (int x = 0; x < s; x++)
                {
                    float pix = x + 0.5f;
                    float dx = (pix - c) / c;
                    float dy = (py - c) / c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 0.5f)
                    {
                        px[y * s + x] = new Color(0f, 0f, 0f, 0f);
                        continue;
                    }
                    float aa = Mathf.Clamp01((0.5f - r) / EdgeAa);
                    Color col = new Color(0.05f, 0.06f, 0.09f);
                    float alpha = 0.80f;
                    for (int i = 0; i < rings.Length; i++)
                    {
                        float line = Mathf.Exp(-Mathf.Pow((r - rings[i]) / 0.008f, 2f));
                        if (line > 0.01f)
                        {
                            col = new Color(
                                Mathf.Max(col.r, steelLine.r * line + col.r * (1f - line)),
                                Mathf.Max(col.g, steelLine.g * line + col.g * (1f - line)),
                                Mathf.Max(col.b, steelLine.b * line + col.b * (1f - line)), 1f);
                            alpha = Mathf.Max(alpha, 0.92f * line);
                        }
                    }
                    float rim = Mathf.SmoothStep(0.482f, 0.500f, r);
                    if (rim > 0f)
                    {
                        col = new Color(
                            Mathf.Max(col.r, rimCol.r * rim),
                            Mathf.Max(col.g, rimCol.g * rim),
                            Mathf.Max(col.b, rimCol.b * rim), 1f);
                        alpha = Mathf.Max(alpha, 0.95f * rim);
                    }
                    px[y * s + x] = new Color(col.r, col.g, col.b, alpha * aa);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static bool InTriangle(float px, float py,
            Vector2 a, Vector2 b, Vector2 cc)
        {
            float d = (b.y - cc.y) * (a.x - cc.x) + (cc.x - b.x) * (a.y - cc.y);
            if (Mathf.Abs(d) < 1e-9f)
            {
                return false;
            }
            float u = ((b.y - cc.y) * (px - cc.x) + (cc.x - b.x) * (py - cc.y)) / d;
            float v = ((cc.y - a.y) * (px - cc.x) + (a.x - cc.x) * (py - cc.y)) / d;
            return u >= 0f && v >= 0f && (1f - u - v) >= 0f;
        }

        private static Texture2D BuildJoystickKnob()
        {
            int s = KnobSize;
            Texture2D tex = NewTexture(s, s);
            Color[] px = new Color[s * s];
            float c = s * 0.5f;
            // Four arrow triangles (tip out, base in), one per axis,
            // leaving a clear rounded-square centre like GoF2's knob.
            Vector2[,] arrows = new Vector2[4, 3];
            Vector2[] dirs = { Vector2.up, Vector2.down, Vector2.right, Vector2.left };
            for (int i = 0; i < 4; i++)
            {
                Vector2 dir = dirs[i];
                Vector2 perp = new Vector2(-dir.y, dir.x);
                Vector2 tip = dir * 0.44f;
                Vector2 baseC = dir * 0.14f;
                arrows[i, 0] = tip;
                arrows[i, 1] = baseC + perp * 0.13f;
                arrows[i, 2] = baseC - perp * 0.13f;
            }
            Color edgeCol = new Color(0.20f, 0.28f, 0.44f);
            Color midCol = new Color(0.42f, 0.55f, 0.72f);
            Color rimCol = new Color(0.92f, 0.96f, 1.00f);
            Color arrowCol = new Color(0.07f, 0.09f, 0.13f);
            for (int y = 0; y < s; y++)
            {
                float py = y + 0.5f;
                float t = py / s;
                for (int x = 0; x < s; x++)
                {
                    float pix = x + 0.5f;
                    float dx = (pix - c) / c;
                    float dy = (py - c) / c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 0.5f)
                    {
                        px[y * s + x] = new Color(0f, 0f, 0f, 0f);
                        continue;
                    }
                    float aa = Mathf.Clamp01((0.5f - r) / (EdgeAa * 2f));
                    float g = Mathf.Max(1f - (r / 0.5f) * (r / 0.5f), 0f);
                    Color col = Color.Lerp(edgeCol, midCol, g);
                    col = new Color(
                        Mathf.Min(col.r + 0.10f * Mathf.SmoothStep(0.6f, 1f, t), 1f),
                        Mathf.Min(col.g + 0.10f * Mathf.SmoothStep(0.6f, 1f, t), 1f),
                        Mathf.Min(col.b + 0.10f * Mathf.SmoothStep(0.6f, 1f, t), 1f), 1f);
                    float rim = Mathf.SmoothStep(0.44f, 0.50f, r);
                    col = Color.Lerp(col, rimCol, rim);
                    for (int i = 0; i < 4; i++)
                    {
                        if (InTriangle(dx, dy, arrows[i, 0], arrows[i, 1], arrows[i, 2]))
                        {
                            col = arrowCol;
                            break;
                        }
                    }
                    px[y * s + x] = new Color(col.r, col.g, col.b, aa);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }
    }
}
