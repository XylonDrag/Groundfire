using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Beveled menu-button style, Galaxy on Fire 2 style (Jesse,
    /// 2026-11-30, with screenshots): rounded corners, vertical
    /// gradient (lighter top, deeper bottom), bright thin top-edge
    /// highlight, darker bottom-edge shadow, thin light border.
    /// Groundfire keeps its orange palette — the bevel treatment
    /// is GoF2's, the colour is ours.
    ///
    /// The button face is generated procedurally at runtime into a
    /// Texture2D (no art assets) and used as a 9-sliced sprite, so
    /// it scales to any button size without stretching the corners
    /// or the edge highlights. One sprite is built per palette +
    /// state (normal / highlighted / pressed / disabled) and cached
    /// — the pixel work runs once, never per frame. The button runs
    /// in SpriteSwap transition, so each state shows its own sprite
    /// (the old flat ColorBlock tints are not used).
    ///
    /// Reusable: Apply(button) uses the Groundfire orange palette;
    /// Apply(button, palette) takes any palette, so the same
    /// treatment can be rolled out to other menus later by calling
    /// Apply from their own CreateButton — each UI file currently
    /// has its own private CreateButton (MainMenuUI, PauseMenu,
    /// MissionBoardUI, CreditsUI, SaveSlotUI), so there is no
    /// shared builder to flip in one place.
    ///
    /// Pixel math mirrors ~/workspace/menu_bevel/gen_bevel.py,
    /// which renders the same texture to PNG for visual checks.
    /// </summary>
    public static class BeveledButtonStyle
    {
        /// <summary>Face colours for one bevel palette.</summary>
        public struct BevelPalette
        {
            public Color Top;       // lightest end of the gradient
            public Color Mid;       // middle of the gradient
            public Color Bottom;    // deepest end of the gradient
            public Color Highlight; // bright top-edge highlight line
            public Color Shadow;    // dark bottom-edge shadow
            public Color Border;    // thin light rim around the edge

            public BevelPalette(Color top, Color mid, Color bottom,
                Color highlight, Color shadow, Color border)
            {
                Top = top;
                Mid = mid;
                Bottom = bottom;
                Highlight = highlight;
                Shadow = shadow;
                Border = border;
            }
        }

        /// <summary>Groundfire orange — the main menu palette.</summary>
        public static readonly BevelPalette Orange = new BevelPalette(
            new Color(1.00f, 0.74f, 0.28f),   // top
            new Color(0.90f, 0.57f, 0.11f),   // mid
            new Color(0.62f, 0.35f, 0.05f),   // bottom
            new Color(1.00f, 0.93f, 0.72f),   // highlight
            new Color(0.28f, 0.14f, 0.03f),   // shadow
            new Color(1.00f, 0.86f, 0.58f));  // border

        /// <summary>GoF2's own dark blue, kept for later reuse
        /// (not applied anywhere yet).</summary>
        public static readonly BevelPalette Blue = new BevelPalette(
            new Color(0.24f, 0.33f, 0.50f),
            new Color(0.13f, 0.19f, 0.33f),
            new Color(0.05f, 0.08f, 0.18f),
            new Color(0.78f, 0.86f, 1.00f),
            new Color(0.02f, 0.03f, 0.08f),
            new Color(0.55f, 0.68f, 0.85f));

        public enum BevelState
        {
            Normal,
            Highlighted,
            Pressed,
            Disabled
        }

        // Texture geometry. 512x96 is close to the menu buttons'
        // 340x56 aspect (~6:1), so the 9-slice scaling stays
        // near-uniform and the corners stay round. Border 24 px
        // covers the 16 px corner radius plus the edge bands.
        private const int TexWidth = 512;
        private const int TexHeight = 96;
        private const float CornerRadius = 16f;
        private const float SliceBorder = 24f;

        // Gloss + edge-band tuning (same values as gen_bevel.py).
        private const float GlossStrength = 0.22f;
        private const float SheenStrength = 0.10f;
        private const float ShadowDepth = 5f;
        private const float ShadowStrength = 0.5f;
        private const float BorderWidth = 2.5f;
        private const float BorderStrength = 0.85f;
        private const float HighlightWidth = 3.5f;
        private const float HighlightStrength = 0.85f;

        private static readonly Dictionary<string, Sprite> spriteCache =
            new Dictionary<string, Sprite>();

        /// <summary>Applies the Groundfire orange bevel to a button.</summary>
        public static void Apply(Button button)
        {
            Apply(button, Orange);
        }

        /// <summary>Applies a beveled face in the given palette to a
        /// button. Visual style only — text, layout, size and click
        /// behaviour are untouched.</summary>
        public static void Apply(Button button, BevelPalette palette)
        {
            if (button == null)
            {
                return;
            }
            Image image = button.GetComponent<Image>();
            if (image == null)
            {
                return;
            }
            image.sprite = GetSprite(palette, BevelState.Normal);
            image.type = Image.Type.Sliced;
            // The sprite carries the colour; the tint stays white
            // so states are driven by sprite swap, not by tint.
            image.color = Color.white;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = GetSprite(palette, BevelState.Highlighted),
                pressedSprite = GetSprite(palette, BevelState.Pressed),
                disabledSprite = GetSprite(palette, BevelState.Disabled),
                selectedSprite = GetSprite(palette, BevelState.Normal)
            };
        }

        /// <summary>Returns (building + caching) the 9-sliced bevel
        /// sprite for a palette + state.</summary>
        public static Sprite GetSprite(BevelPalette palette, BevelState state)
        {
            string key = palette.Top.ToString() + "|" + palette.Mid.ToString()
                + "|" + palette.Bottom.ToString() + "|" + state;
            Sprite cached;
            if (spriteCache.TryGetValue(key, out cached) && cached != null)
            {
                return cached;
            }
            Texture2D tex = BuildTexture(palette, state);
            Sprite sprite = Sprite.Create(tex,
                new Rect(0, 0, TexWidth, TexHeight),
                new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect,
                new Vector4(SliceBorder, SliceBorder, SliceBorder, SliceBorder));
            spriteCache[key] = sprite;
            return sprite;
        }

        private static Texture2D BuildTexture(BevelPalette p, BevelState state)
        {
            Texture2D tex = new Texture2D(TexWidth, TexHeight,
                TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.hideFlags = HideFlags.DontSave;
            Color[] px = new Color[TexWidth * TexHeight];
            float cx = TexWidth * 0.5f;
            float cy = TexHeight * 0.5f;
            float hx = TexWidth * 0.5f;
            float hy = TexHeight * 0.5f;
            Color white = Color.white;
            for (int y = 0; y < TexHeight; y++)
            {
                float py = y + 0.5f;
                for (int x = 0; x < TexWidth; x++)
                {
                    float pix = x + 0.5f;
                    // Signed distance to the rounded box (y = 0 is
                    // the bottom, same as Texture2D pixel order).
                    float qx = Mathf.Abs(pix - cx) - (hx - CornerRadius);
                    float qy = Mathf.Abs(py - cy) - (hy - CornerRadius);
                    float ox = Mathf.Max(qx, 0f);
                    float oy = Mathf.Max(qy, 0f);
                    float d = Mathf.Sqrt(ox * ox + oy * oy)
                        + Mathf.Min(Mathf.Max(qx, qy), 0f) - CornerRadius;
                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0f)
                    {
                        px[y * TexWidth + x] = new Color(0f, 0f, 0f, 0f);
                        continue;
                    }
                    float t = py / TexHeight;
                    // Two-stop vertical gradient: deep bottom ->
                    // mid -> light top.
                    Color col = t < 0.5f
                        ? Color.Lerp(p.Bottom, p.Mid, t * 2f)
                        : Color.Lerp(p.Mid, p.Top, (t - 0.5f) * 2f);
                    // Glossy sheen: brighter toward the top, plus a
                    // soft sheen line around 60% height.
                    col += white * (GlossStrength * SmoothStep(0.55f, 1f, t));
                    float band = (t - 0.60f) / 0.06f;
                    col += white * (SheenStrength * Mathf.Exp(-band * band));
                    // Bottom-edge shadow (straight band; only inside
                    // pixels exist, so the corners clip it for free).
                    float s = 1f - Mathf.Clamp01(py / ShadowDepth);
                    col = Color.Lerp(col, p.Shadow, ShadowStrength * s);
                    // Thin light border following the rounded edge.
                    if (d < 0f)
                    {
                        float bt = Mathf.Clamp01(1f - (-d) / BorderWidth);
                        col = Color.Lerp(col, p.Border, BorderStrength * bt);
                    }
                    // Bright top-edge highlight — applied last so it
                    // wins over the border along the top edge.
                    float h = 1f - Mathf.Clamp01((TexHeight - py) / HighlightWidth);
                    col = Color.Lerp(col, p.Highlight, HighlightStrength * h);
                    // Per-state adjustment.
                    if (state == BevelState.Highlighted)
                    {
                        col = new Color(
                            Mathf.Min(col.r * 1.15f, 1f),
                            Mathf.Min(col.g * 1.15f, 1f),
                            Mathf.Min(col.b * 1.15f, 1f), 1f);
                    }
                    else if (state == BevelState.Pressed)
                    {
                        col = new Color(col.r * 0.68f, col.g * 0.68f, col.b * 0.68f, 1f);
                    }
                    else if (state == BevelState.Disabled)
                    {
                        float g = (col.r * 0.299f + col.g * 0.587f + col.b * 0.114f) * 0.55f;
                        col = new Color(g, g, g, 1f);
                    }
                    col.r = Mathf.Clamp01(col.r);
                    col.g = Mathf.Clamp01(col.g);
                    col.b = Mathf.Clamp01(col.b);
                    col.a = alpha;
                    px[y * TexWidth + x] = col;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static float SmoothStep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }
    }
}
