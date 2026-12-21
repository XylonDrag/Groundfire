using System;
using System.Globalization;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Per-model engine-exhaust settings (2026-12-01, Jesse: Model
    /// Settings menu — exhaust section, and "the vehicle engines
    /// need to look like the gof2 engines"). Every model — built-in
    /// or mod-imported — gets its own exhaust COLOR / SHAPE / LENGTH
    /// / RADIUS, FREE, no credits cost, stored per model in
    /// PlayerPrefs (the settings pattern, like VehicleScaleStore and
    /// VehicleHardpointStore — NOT in the save file, so a model's
    /// exhaust follows the player across saves).
    ///
    /// Stored as one string per model: "C:RRGGBB|S:0|L:1.20|R:0.22"
    /// (InvariantCulture, 2 decimals). Only written when the user
    /// changes something; a model with no key gets its own default
    /// colour (yellow, elongated tapered plume — Batwings red,
    /// Batmobile blue, Enterprise electric blue, see
    /// DefaultColorFor) — or, for a mod, the exhaust the mod
    /// itself carries in mod.json, which the store overrides when
    /// present (see GetEffective).
    ///
    /// COLOR is the outer flame + nozzle-disc colour (free choice,
    /// any colour — the palette in Model Settings is the same 16
    /// VehiclePaint colours, but any hex parses). SHAPE is the plume
    /// taper: Tapered (0.15 tip, the GoF2 default), Straight (1.0),
    /// Needle (0.02) or Flared (1.4, wider than the nozzle).
    /// LENGTH is the outer flame's base length in metres (0.10–3.00,
    /// default 1.20); the white-hot core is 0.72x of it. RADIUS is
    /// the outer flame's radius in metres (0.05–1.00); 0 or missing
    /// means "derive from the nozzle" (flameDiameter / 2, the
    /// per-branch diameter clamped 0.30–0.50).
    ///
    /// Keys: built-ins "Groundfire.ModelExhaust.&lt;VehicleId&gt;";
    /// mods "Groundfire.ModelExhaust.mod:&lt;folder id&gt;" — the mod
    /// folder name is the stable identity (used in the save file),
    /// the same "mod:" key space as the other per-model stores.
    /// </summary>
    public static class VehicleExhaustStore
    {
        public enum ExhaustShape
        {
            Tapered = 0,
            Straight = 1,
            Needle = 2,
            Flared = 3,
        }

        public const int ShapeCount = 4;

        /// <summary>Default exhaust colour: palette "Yellow"
        /// (VehiclePaint.Palette[9], #F7E861), bright engine-flame
        /// yellow. Changed 2026-12-01 (Jesse: "change the fallback
        /// exhaust color to yellow") from the blue set the same day.
        /// Single source of truth for the generic default —
        /// DefaultSettings, FromModDef fallback, GetEffective
        /// fallback and TryParseHex fallback all flow from here,
        /// and VehicleController.FlameColor defaults to this.
        /// Per-model defaults build on it via DefaultColorFor:
        /// Batwings use BatwingDefaultColor, the Batmobile uses
        /// BatmobileDefaultColor.</summary>
        public static readonly Color DefaultColor = new Color(0.97f, 0.91f, 0.38f);

        /// <summary>Batwing default exhaust colour: palette "Red"
        /// (VehiclePaint.Palette[6], #E02121), a true red — not the
        /// old GoF2 pink #FF2A55. Set 2026-12-01 (Jesse: "The
        /// batwing exhaust should be red" — the photo-mode shot
        /// showed the old pink/magenta glow). Applies to the 10
        /// built-in Batwings (VehicleId 246-255) and to Batwing
        /// mods (see IsBatwingMod); everything else keeps the
        /// yellow DefaultColor (except the Batmobile — blue, see
        /// BatmobileDefaultColor).</summary>
        public static readonly Color BatwingDefaultColor = new Color(0.88f, 0.13f, 0.13f);

        /// <summary>Batmobile default exhaust colour: palette "Blue"
        /// (VehiclePaint.Palette[12], #1F59E0) — the blue Jesse
        /// picked for the global default on 2026-12-01 before
        /// switching the fallback to yellow later the same day.
        /// Set 2026-12-01 (Jesse: "Change the default exhaust
        /// for the 1989 Batmobile to blue"). Applies to the
        /// built-in Batmobile only; Batwings stay red, everything
        /// else keeps the yellow DefaultColor.</summary>
        public static readonly Color BatmobileDefaultColor = new Color(0.12f, 0.35f, 0.88f);

        /// <summary>Enterprise NCC-1701 default exhaust colour:
        /// electric blue #0080FF, a bright saturated cyan-blue.
        /// Set 2026-12-17 (Jesse, v387 phone test: "change the
        /// engine exhaust to electric blue"). Applies to the
        /// built-in Enterprise only; exhaust positions stay at
        /// the nacelle aft caps (Hardpoints). A Model Settings
        /// exhaust override still wins over this default.</summary>
        public static readonly Color EnterpriseDefaultColor = new Color(0f, 0.50f, 1f);

        /// <summary>X-Wing T-65B default exhaust colour:
        /// engine pink matching the model's four emissive
        /// rear engine quads (build #445, Jewel's call).
        /// Applies to the built-in X-Wing only; exhaust
        /// positions stay at the four engine quads
        /// (Hardpoints). A Model Settings exhaust override
        /// still wins over this default.</summary>
        public static readonly Color XWingT65BDefaultColor = new Color(1f, 0.25f, 0.65f);

        /// <summary>TIE Fighter default exhaust colour: ion
        /// blue for the twin rear ion engines (build #445,
        /// Jewel's call). Applies to the built-in TIE
        /// Fighter only. A Model Settings exhaust override
        /// still wins over this default.</summary>
        public static readonly Color TieFighterDefaultColor = new Color(0.35f, 0.65f, 1f);
        public const float DefaultLength = 1.20f;
        public const float MinLength = 0.10f;
        public const float MaxLength = 3.00f;
        public const float MinRadius = 0.05f;
        public const float MaxRadius = 1.00f;
        public const float CoreLengthRatio = 0.72f;
        public const float CoreRadiusRatio = 0.55f;

        private const string KeyPrefix = "Groundfire.ModelExhaust.";

        public static string KeyFor(VehicleId id)
        {
            return KeyPrefix + id.ToString();
        }

        public static string KeyForMod(string modId)
        {
            return KeyPrefix + "mod:" + modId;
        }

        /// <summary>True for the 10 built-in Batwings (VehicleId
        /// 246-255, Jesse's ships in build #9): Flash, Arkham
        /// Asylum, Batplane 1985, Shadowbot, TAS, Forever, JL
        /// Crisis, TDKR, Arkham Knight, 1989.</summary>
        public static bool IsBatwing(VehicleId id)
        {
            switch (id)
            {
                case VehicleId.BatwingFlash:
                case VehicleId.BatwingArkhamAsylum:
                case VehicleId.BatwingBatplane1985:
                case VehicleId.BatwingShadowbot:
                case VehicleId.BatwingTAS:
                case VehicleId.BatwingForever:
                case VehicleId.BatwingJLCrisis:
                case VehicleId.BatwingTDKR:
                case VehicleId.BatwingArkhamKnight:
                case VehicleId.Batwing1989:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Default exhaust colour for a model: electric
        /// blue for the Enterprise, engine pink for the
        /// X-Wing, blue for the Batmobile, red for Batwings,
        /// the yellow DefaultColor for everything else.</summary>
        public static Color DefaultColorFor(VehicleId id)
        {
            if (id == VehicleId.EnterpriseNCC1701)
            {
                return EnterpriseDefaultColor;
            }
            if (id == VehicleId.XWingT65B)
            {
                return XWingT65BDefaultColor;
            }
            if (id == VehicleId.TieFighter)
            {
                return TieFighterDefaultColor;
            }
            if (id == VehicleId.Batmobile)
            {
                return BatmobileDefaultColor;
            }
            return IsBatwing(id) ? BatwingDefaultColor : DefaultColor;
        }

        /// <summary>Default settings for a built-in model: the
        /// per-model default colour, GoF2 shape/length.</summary>
        public static VehicleExhaustSettings DefaultSettingsFor(VehicleId id)
        {
            VehicleExhaustSettings settings = new VehicleExhaustSettings();
            settings.Color = DefaultColorFor(id);
            return settings;
        }

        /// <summary>Name tokens identifying the 10 Batwing mods
        /// from Jesse's site (the same ships as the built-ins):
        /// "batwing" covers batwing_1989_gf, flash_batwing_gf,
        /// forever_batwing_gf, tas_batwing_gf, jl_crisis_batwing_gf,
        /// arkham_asylum_batwing_gf, arkham_knight_batwing_gf;
        /// "batjet" covers batjet_shadowbot_gf, "batplane" covers
        /// batplane_1985_gf, "the bat" covers tdkr_the_bat_gf.
        /// Matched against the mod folder id and display name
        /// (underscores treated as spaces, case-insensitive).</summary>
        private static readonly string[] BatwingModTokens =
            { "batwing", "batjet", "batplane", "the bat" };

        private static bool MatchesBatwingToken(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }
            string lowered = text.ToLowerInvariant().Replace('_', ' ');
            for (int i = 0; i < BatwingModTokens.Length; i++)
            {
                if (lowered.Contains(BatwingModTokens[i]))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>True when a mod is one of the Batwing mods:
        /// its folder id or its display name carries a Batwing
        /// token (see BatwingModTokens).</summary>
        public static bool IsBatwingMod(ModVehicleDef def)
        {
            if (def == null)
            {
                return false;
            }
            return MatchesBatwingToken(def.Id) || MatchesBatwingToken(def.Name);
        }

        /// <summary>Default exhaust colour for a mod: red for
        /// Batwing mods, the yellow DefaultColor otherwise.</summary>
        public static Color DefaultColorForMod(ModVehicleDef def)
        {
            return IsBatwingMod(def) ? BatwingDefaultColor : DefaultColor;
        }

        /// <summary>Default settings for a mod: the per-model
        /// default colour (red for Batwing mods), GoF2
        /// shape/length. A mod.json exhaust still wins over this
        /// — see FromModDef.</summary>
        public static VehicleExhaustSettings DefaultSettingsForMod(ModVehicleDef def)
        {
            VehicleExhaustSettings settings = new VehicleExhaustSettings();
            settings.Color = DefaultColorForMod(def);
            return settings;
        }

        /// <summary>Default exhaust colour for an exhaust key:
        /// parses the VehicleId out of a built-in key
        /// ("Groundfire.ModelExhaust.Batwing1989"); mod keys
        /// ("...mod:&lt;folder&gt;") match the folder id against
        /// the Batwing tokens; anything unparseable defaults to
        /// the yellow DefaultColor. Mirrors
        /// VehicleScaleStore.DefaultScaleForKey.</summary>
        public static Color DefaultColorForKey(string key)
        {
            if (!string.IsNullOrEmpty(key) && key.StartsWith(KeyPrefix))
            {
                string suffix = key.Substring(KeyPrefix.Length);
                if (suffix.StartsWith("mod:"))
                {
                    return MatchesBatwingToken(suffix.Substring(4)) ? BatwingDefaultColor : DefaultColor;
                }
                VehicleId id;
                if (System.Enum.TryParse<VehicleId>(suffix, out id))
                {
                    return DefaultColorFor(id);
                }
            }
            return DefaultColor;
        }

        /// <summary>Default settings for an exhaust key (see
        /// DefaultColorForKey).</summary>
        public static VehicleExhaustSettings DefaultSettingsForKey(string key)
        {
            VehicleExhaustSettings settings = new VehicleExhaustSettings();
            settings.Color = DefaultColorForKey(key);
            return settings;
        }

        public static string ShapeName(ExhaustShape shape)
        {
            switch (shape)
            {
                case ExhaustShape.Straight: return "STRAIGHT";
                case ExhaustShape.Needle: return "NEEDLE";
                case ExhaustShape.Flared: return "FLARED";
                default: return "TAPERED";
            }
        }

        /// <summary>Tip factor for the tapered flame mesh: the tip
        /// radius as a fraction of the nozzle radius.</summary>
        public static float TipFactor(ExhaustShape shape)
        {
            switch (shape)
            {
                case ExhaustShape.Straight: return 1.0f;
                case ExhaustShape.Needle: return 0.02f;
                case ExhaustShape.Flared: return 1.4f;
                default: return 0.15f;
            }
        }

        /// <summary>One model's exhaust settings. Radius &lt;= 0 means
        /// "derive from the nozzle diameter at build time".</summary>
        public sealed class VehicleExhaustSettings
        {
            public Color Color = DefaultColor;
            public ExhaustShape Shape = ExhaustShape.Tapered;
            public float Length = DefaultLength;
            public float Radius = 0f;

            public VehicleExhaustSettings Clone()
            {
                return new VehicleExhaustSettings
                {
                    Color = Color,
                    Shape = Shape,
                    Length = Length,
                    Radius = Radius,
                };
            }
        }

        public static VehicleExhaustSettings DefaultSettings()
        {
            return new VehicleExhaustSettings();
        }

        /// <summary>A mod's own exhaust (from mod.json) as settings,
        /// for use as the GetEffective fallback when building,
        /// previewing or editing that mod. A null def, or a mod with
        /// no exhaust in its mod.json, gives the model's defaults
        /// (red for Batwing mods, yellow otherwise).</summary>
        public static VehicleExhaustSettings FromModDef(ModVehicleDef def)
        {
            VehicleExhaustSettings settings = def != null ? DefaultSettingsForMod(def) : DefaultSettings();
            if (def == null || !def.HasExhaust)
            {
                return settings;
            }
            Color color;
            if (!string.IsNullOrEmpty(def.ExhaustColor) && TryParseHex(def.ExhaustColor, out color))
            {
                settings.Color = color;
            }
            if (def.ExhaustShape >= 0 && def.ExhaustShape < ShapeCount)
            {
                settings.Shape = (ExhaustShape)def.ExhaustShape;
            }
            if (def.ExhaustLength > 0f)
            {
                settings.Length = Mathf.Clamp(def.ExhaustLength, MinLength, MaxLength);
            }
            if (def.ExhaustRadius > 0f)
            {
                settings.Radius = Mathf.Clamp(def.ExhaustRadius, MinRadius, MaxRadius);
            }
            return settings;
        }

        /// <summary>Effective settings for a model: the stored
        /// overrides when present, else the fallback (the GoF2
        /// defaults, or a mod's own mod.json exhaust passed in by
        /// the caller). Never returns null.</summary>
        public static VehicleExhaustSettings GetEffective(string key, VehicleExhaustSettings fallback)
        {
            if (string.IsNullOrEmpty(key))
            {
                return fallback != null ? fallback.Clone() : DefaultSettingsForKey(key);
            }
            string stored = PlayerPrefs.GetString(key, string.Empty);
            if (string.IsNullOrEmpty(stored))
            {
                return fallback != null ? fallback.Clone() : DefaultSettingsForKey(key);
            }
            VehicleExhaustSettings settings = fallback != null ? fallback.Clone() : DefaultSettingsForKey(key);
            ParseInto(stored, settings);
            return settings;
        }

        public static bool HasOverrides(string key)
        {
            return !string.IsNullOrEmpty(key) && PlayerPrefs.HasKey(key);
        }

        /// <summary>Writes one field of a model's settings (the
        /// rest keep their effective values) and persists. Pass the
        /// model's fallback (defaults or mod.json exhaust) so the
        /// untouched fields are filled from it, not from zero.</summary>
        public static void SetColor(string key, VehicleExhaustSettings fallback, Color color)
        {
            VehicleExhaustSettings s = GetEffective(key, fallback);
            s.Color = color;
            Save(key, s);
        }

        public static void SetShape(string key, VehicleExhaustSettings fallback, ExhaustShape shape)
        {
            VehicleExhaustSettings s = GetEffective(key, fallback);
            s.Shape = shape;
            Save(key, s);
        }

        public static void SetLength(string key, VehicleExhaustSettings fallback, float length)
        {
            VehicleExhaustSettings s = GetEffective(key, fallback);
            s.Length = Mathf.Clamp(length, MinLength, MaxLength);
            Save(key, s);
        }

        public static void SetRadius(string key, VehicleExhaustSettings fallback, float radius)
        {
            VehicleExhaustSettings s = GetEffective(key, fallback);
            s.Radius = radius <= 0f ? 0f : Mathf.Clamp(radius, MinRadius, MaxRadius);
            Save(key, s);
        }

        /// <summary>Writes a whole settings object (used by the
        /// Model Settings menu when it applies a batch of edits).
        /// A Radius of 0 keeps "derive from the nozzle".</summary>
        public static void SetAll(string key, VehicleExhaustSettings settings)
        {
            if (string.IsNullOrEmpty(key) || settings == null)
            {
                return;
            }
            Save(key, settings);
        }

        public static void Reset(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }

        private static void Save(string key, VehicleExhaustSettings settings)
        {
            if (string.IsNullOrEmpty(key) || settings == null)
            {
                return;
            }
            string text = "C:" + ColorToHex(settings.Color)
                + "|S:" + ((int)settings.Shape).ToString(CultureInfo.InvariantCulture)
                + "|L:" + settings.Length.ToString("0.00", CultureInfo.InvariantCulture)
                + "|R:" + settings.Radius.ToString("0.00", CultureInfo.InvariantCulture);
            PlayerPrefs.SetString(key, text);
            PlayerPrefs.Save();
        }

        private static void ParseInto(string text, VehicleExhaustSettings settings)
        {
            if (string.IsNullOrEmpty(text) || settings == null)
            {
                return;
            }
            string[] parts = text.Split('|');
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i];
                if (part.Length < 3 || part[1] != ':')
                {
                    continue;
                }
                string value = part.Substring(2);
                switch (part[0])
                {
                    case 'C':
                        Color parsed;
                        if (TryParseHex(value, out parsed))
                        {
                            settings.Color = parsed;
                        }
                        break;
                    case 'S':
                        int shape;
                        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out shape)
                            && shape >= 0 && shape < ShapeCount)
                        {
                            settings.Shape = (ExhaustShape)shape;
                        }
                        break;
                    case 'L':
                        float length;
                        if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out length))
                        {
                            settings.Length = Mathf.Clamp(length, MinLength, MaxLength);
                        }
                        break;
                    case 'R':
                        float radius;
                        if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out radius))
                        {
                            settings.Radius = radius <= 0f ? 0f : Mathf.Clamp(radius, MinRadius, MaxRadius);
                        }
                        break;
                }
            }
        }

        public static string ColorToHex(Color color)
        {
            int r = Mathf.Clamp(Mathf.RoundToInt(color.r * 255f), 0, 255);
            int g = Mathf.Clamp(Mathf.RoundToInt(color.g * 255f), 0, 255);
            int b = Mathf.Clamp(Mathf.RoundToInt(color.b * 255f), 0, 255);
            return r.ToString("X2") + g.ToString("X2") + b.ToString("X2");
        }

        public static bool TryParseHex(string hex, out Color color)
        {
            color = DefaultColor;
            if (string.IsNullOrEmpty(hex))
            {
                return false;
            }
            hex = hex.Trim();
            if (hex.StartsWith("#"))
            {
                hex = hex.Substring(1);
            }
            if (hex.Length != 6)
            {
                return false;
            }
            try
            {
                int rgb = Convert.ToInt32(hex, 16);
                color = new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
