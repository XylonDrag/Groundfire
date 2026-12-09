// Jesse's own ships (2026-12-01): the 12 website/pCloud mod
// vehicles + the 3 Discord ships (Shadow, Necro, Command),
// added as BUILT-IN ships (enums 246..260). Same shape as
// Driveships2VehicleMaterials.cs (same classes, renamed so
// the files never collide). Each ship is one OBJ + one
// diffuse PNG (+ one normal PNG, tex1_n) in
// Assets/_Groundfire/Resources/<ResourcePath>/; Unity imports
// the OBJ as ONE mesh with one submesh (one material group)
// and this table's order MUST match that submesh order.
// Metallic 0.35 / smoothness 0.45 are the fix3 Batmobile
// values (proven phone-readable for very dark vehicles);
// the garagevehicles metallic cap (0.6) still applies.
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// One converted material (one OBJ group / one submesh). Colours are
    /// sRGB; emissive is a linear factor times emissiveStrength (HDR —
    /// NOT clamped, Unity takes it). MetallicGlossTexture is a
    /// pre-composed MetallicGlossMap (R = metallic, A = smoothness);
    /// it is a LINEAR (sRGB off) import.
    /// </summary>
    public class JesseShipMaterialSpec
    {
        public float R, G, B;
        public float Metallic;
        public float Smoothness;
        public float Alpha;
        public bool Transparent;
        public bool HasEmissive;
        public float ER, EG, EB;
        public float EmissiveStrength;
        public string BaseTexture;
        public string MetalGlossTexture;
        public string NormalTexture;
        public string EmissiveTexture;

        public JesseShipMaterialSpec(float r, float g, float b,
            float metallic, float smoothness, float alpha, bool transparent,
            bool hasEmissive, float er, float eg, float eb, float emissiveStrength,
            string baseTexture, string metalGlossTexture, string normalTexture,
            string emissiveTexture)
        {
            R = r; G = g; B = b;
            Metallic = metallic; Smoothness = smoothness;
            Alpha = alpha; Transparent = transparent;
            HasEmissive = hasEmissive; ER = er; EG = eg; EB = eb;
            EmissiveStrength = emissiveStrength;
            BaseTexture = baseTexture; MetalGlossTexture = metalGlossTexture;
            NormalTexture = normalTexture; EmissiveTexture = emissiveTexture;
        }
    }

    /// <summary>
    /// Import geometry for one converted vehicle. The OBJ is centred at the
    /// origin, nose +Z, up +Y, in metres; the Body child sits at
    /// GroundOffset + HoverLift so the lowest point is at y = HoverLift.
    /// FrontZ is half the length (muzzle sits at FrontZ + 0.3).
    /// </summary>
    public class JesseShipSpec
    {
        public string ResourcePath;
        public float Width, Height, Length;
        public float GroundOffset;
        public float HoverLift;
        public JesseShipMaterialSpec[] Materials;

        public float FrontZ { get { return Length * 0.5f; } }
    }

    public static class JesseShipSpecs
    {
        public static bool IsImported(VehicleId id)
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
                case VehicleId.InnerspaceXForm:
                case VehicleId.StarFury:
                case VehicleId.ShadowShip:
                case VehicleId.VoidNecro:
                case VehicleId.VoidCommandShip:
                case VehicleId.BlueStarScout:
                case VehicleId.NarnFrazi:
                case VehicleId.MinbariNial:
                case VehicleId.ShadowVessel:
                case VehicleId.MinbariSharlin:
                case VehicleId.VorlonTransport:
                case VehicleId.VorlonDreadnaught:
                case VehicleId.VorlonPlanetKiller:
                case VehicleId.NarnBinTak:
                case VehicleId.Zephyr109:
                case VehicleId.Liandra:
                case VehicleId.VorlonLightning:
                case VehicleId.Whitestar:
                case VehicleId.CentauriSentri:
                case VehicleId.Excalibur:
                case VehicleId.SoulHunter:
                case VehicleId.AuroraStarfury:
                case VehicleId.BadgerStarfury:
                case VehicleId.ThunderboltStarfury:
                case VehicleId.DraziSunHawk:
                case VehicleId.VreeXorr:
                case VehicleId.AuroraStarfuryV2:
                case VehicleId.TestStarFury:
                case VehicleId.DilgarCruiser:
                case VehicleId.StribeCruiser:
                case VehicleId.TechnomageShip:
                case VehicleId.Lintira:
                case VehicleId.MinbariGlider:
                case VehicleId.GQuan:
                case VehicleId.TLoth:
                case VehicleId.Spitfire:
                case VehicleId.ShadowScout:
                case VehicleId.Tinashi:
                    return true;
                default:
                    return false;
            }
        }

        public static JesseShipSpec Get(VehicleId id)
        {
            switch (id)
            {
                case VehicleId.BatwingFlash:
                    // The Flash Movie Batwing (GoF2 pack, Jesse's pCloud) — 8.0970 W x 1.3280 H x 6.0000 L m, 79786 tris,
                    // 1 material. All mounts in Hardpoints.cs, measured from the mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "BatwingFlash",
                        Width = 8.0970f, Height = 1.3280f, Length = 6.0000f,
                        GroundOffset = 0.6700f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // BatwingFlash_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "BatwingFlash_tex0", null, "BatwingFlash_tex1_n", null),
                        },
                    };
                case VehicleId.BatwingArkhamAsylum:
                    // ARKHAM ASYLUM BATWING (GoF2 pack, Jesse's pCloud) — 5.8801 W x 1.5358 H x 6.0000 L m, 73053 tris,
                    // 1 material. All mounts in Hardpoints.cs, measured from the mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "BatwingArkhamAsylum",
                        Width = 5.8801f, Height = 1.5358f, Length = 6.0000f,
                        GroundOffset = 0.7700f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // BatwingArkhamAsylum_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "BatwingArkhamAsylum_tex0", null, "BatwingArkhamAsylum_tex1_n", null),
                        },
                    };
                case VehicleId.BatwingBatplane1985:
                    // THE BATPLANE 1985 (GoF2 pack, Jesse's pCloud) — 5.1936 W x 1.2976 H x 6.0000 L m, 79816 tris,
                    // 1 material. All mounts in Hardpoints.cs, measured from the mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "BatwingBatplane1985",
                        Width = 5.1936f, Height = 1.2976f, Length = 6.0000f,
                        GroundOffset = 0.6500f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // BatwingBatplane1985_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "BatwingBatplane1985_tex0", null, "BatwingBatplane1985_tex1_n", null),
                        },
                    };
                case VehicleId.BatwingShadowbot:
                    // THE BATJET SHADOWBOT (GoF2 pack, Jesse's pCloud) — 8.2237 W x 2.4205 H x 6.0000 L m, 79934 tris,
                    // 1 material. All mounts in Hardpoints.cs, measured from the mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "BatwingShadowbot",
                        Width = 8.2237f, Height = 2.4205f, Length = 6.0000f,
                        GroundOffset = 1.2200f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // BatwingShadowbot_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "BatwingShadowbot_tex0", null, "BatwingShadowbot_tex1_n", null),
                        },
                    };
                case VehicleId.BatwingTAS:
                    // Batman TAS Batwing (GoF2 pack, Jesse's pCloud) — 4.0553 W x 0.8075 H x 6.0000 L m, 79773 tris,
                    // 1 material. All mounts in Hardpoints.cs, measured from the mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "BatwingTAS",
                        Width = 4.0553f, Height = 0.8075f, Length = 6.0000f,
                        GroundOffset = 0.4100f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // BatwingTAS_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "BatwingTAS_tex0", null, "BatwingTAS_tex1_n", null),
                        },
                    };
                case VehicleId.BatwingForever:
                    // Batman Forever Batwing (GoF2 pack, Jesse's pCloud) — 4.1736 W x 1.1844 H x 6.0000 L m, 79938 tris,
                    // 1 material. All mounts in Hardpoints.cs, measured from the mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "BatwingForever",
                        Width = 4.1736f, Height = 1.1844f, Length = 6.0000f,
                        GroundOffset = 0.6000f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // BatwingForever_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "BatwingForever_tex0", null, "BatwingForever_tex1_n", null),
                        },
                    };
                case VehicleId.BatwingJLCrisis:
                    // JL CRISIS Batwing (GoF2 pack, Jesse's pCloud) — 6.0073 W x 0.8731 H x 6.0000 L m, 79794 tris,
                    // 1 material. All mounts in Hardpoints.cs, measured from the mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "BatwingJLCrisis",
                        Width = 6.0073f, Height = 0.8731f, Length = 6.0000f,
                        GroundOffset = 0.4400f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // BatwingJLCrisis_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "BatwingJLCrisis_tex0", null, "BatwingJLCrisis_tex1_n", null),
                        },
                    };
                case VehicleId.BatwingTDKR:
                    // TDKR THE BAT (GoF2 pack, Jesse's pCloud) — 4.9826 W x 2.1703 H x 6.0000 L m, 97672 tris,
                    // 1 material. All mounts in Hardpoints.cs, measured from the mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "BatwingTDKR",
                        Width = 4.9826f, Height = 2.1703f, Length = 6.0000f,
                        GroundOffset = 1.0900f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // BatwingTDKR_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "BatwingTDKR_tex0", null, "BatwingTDKR_tex1_n", null),
                        },
                    };
                case VehicleId.BatwingArkhamKnight:
                    // ARKHAM KNIGHT BATWING (GoF2 pack, Jesse's pCloud) — 6.6874 W x 2.0675 H x 6.0000 L m, 64898 tris,
                    // 1 material. All mounts in Hardpoints.cs, measured from the mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "BatwingArkhamKnight",
                        Width = 6.6874f, Height = 2.0675f, Length = 6.0000f,
                        GroundOffset = 1.0357f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // BatwingArkhamKnight_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "BatwingArkhamKnight_tex0", null, "BatwingArkhamKnight_tex1_n", null),
                        },
                    };
                case VehicleId.Batwing1989:
                    // 1989 Batwing (GoF2 pack, Jesse's pCloud) — 6.8411 W x 1.8324 H x 6.0000 L m, 11166 tris,
                    // 1 material. All mounts in Hardpoints.cs, measured from the mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "Batwing1989",
                        Width = 6.8411f, Height = 1.8324f, Length = 6.0000f,
                        GroundOffset = 0.9200f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // Batwing1989_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "Batwing1989_tex0", null, "Batwing1989_tex1_n", null),
                        },
                    };
                case VehicleId.InnerspaceXForm:
                    // INNERSPACE X FORM (GoF2 pack, Jesse's pCloud) — 6.7536 W x 2.2627 H x 6.0000 L m, 79942 tris,
                    // 1 material. All mounts in Hardpoints.cs, measured from the mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "InnerspaceXForm",
                        Width = 6.7536f, Height = 2.2627f, Length = 6.0000f,
                        GroundOffset = 1.1400f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // InnerspaceXForm_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "InnerspaceXForm_tex0", null, "InnerspaceXForm_tex1_n", null),
                        },
                    };
                case VehicleId.StarFury:
                    // Star Fury (GoF2 Ward-slot .aem + .aei, Jesse's pCloud) — 9.8782 W x 4.7366 H x 6.0000 L m, 179235 tris,
                    // 1 material. All mounts in Hardpoints.cs, measured from the mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "StarFury",
                        Width = 9.8782f, Height = 4.7366f, Length = 6.0000f,
                        GroundOffset = 2.3683f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // StarFury_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "StarFury_tex0", null, "StarFury_tex1_n", null),
                        },
                    };
                case VehicleId.ShadowShip:
                    // Babylon 5 Shadow Ship (Discord #releases, sn_ship_045_most_wanted.aem) — 13.6905 W x 3.8916 H x 6.0000 L m, 79998 tris,
                    // 1 material. All mounts in Hardpoints.cs, measured from the mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "ShadowShip",
                        Width = 13.6905f, Height = 3.8916f, Length = 6.0000f,
                        GroundOffset = 1.9458f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // ShadowShip_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "ShadowShip_tex0", null, "ShadowShip_tex1_n", null),
                        },
                    };
                case VehicleId.VoidNecro:
                    // Void Necro (Discord #releases, Remake Void_Necro_3.zip, void_necro.glb) — 3.0798 W x 1.8405 H x 6.0000 L m, 79994 tris,
                    // 1 material. All mounts in Hardpoints.cs, measured from the mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "VoidNecro",
                        Width = 3.0798f, Height = 1.8405f, Length = 6.0000f,
                        GroundOffset = 0.9300f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // VoidNecro_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "VoidNecro_tex0", null, "VoidNecro_tex1_n", null),
                        },
                    };
                case VehicleId.VoidCommandShip:
                    // Void Command Ship (Discord #releases, ship_007_terran.aem) — 3.1179 W x 1.7068 H x 6.0000 L m, 13058 tris,
                    // 1 material. All mounts in Hardpoints.cs, measured from the mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "VoidCommandShip",
                        Width = 3.1179f, Height = 1.7068f, Length = 6.0000f,
                        GroundOffset = 0.8534f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // VoidCommandShip_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "VoidCommandShip_tex0", null, "VoidCommandShip_tex1_n", null),
                        },
                    };
                case VehicleId.BlueStarScout:
                    // Babylon 5 #1 (build #267): Blue Star Scout — 4.6834 W x 1.0815 H x 6.0000 L m, 79998 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "BlueStarScout",
                        Width = 4.6834f, Height = 1.0815f, Length = 6.0000f,
                        GroundOffset = 0.5407f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // BlueStarScout_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "BlueStarScout_tex0", null, "BlueStarScout_tex1_n", null),
                        },
                    };
                case VehicleId.NarnFrazi:
                    // Babylon 5 #2 (build #267): Narn Frazi — 3.3814 W x 0.8105 H x 6.0000 L m, 80000 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "NarnFrazi",
                        Width = 3.3814f, Height = 0.8105f, Length = 6.0000f,
                        GroundOffset = 0.4052f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // NarnFrazi_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "NarnFrazi_tex0", null, "NarnFrazi_tex1_n", null),
                        },
                    };
                case VehicleId.MinbariNial:
                    // Babylon 5 #3 (build #267): Minbari Nial — 11.2289 W x 5.7704 H x 6.0000 L m, 79998 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "MinbariNial",
                        Width = 11.2289f, Height = 5.7704f, Length = 6.0000f,
                        GroundOffset = 2.8852f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // MinbariNial_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "MinbariNial_tex0", null, "MinbariNial_tex1_n", null),
                        },
                    };
                case VehicleId.ShadowVessel:
                    // Babylon 5 #4 (build #267): Victory class Destroyer — 0.7892 W x 0.7841 H x 6.0000 L m, 10432 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "ShadowVessel",
                        Width = 0.7892f, Height = 0.7841f, Length = 6.0000f,
                        GroundOffset = 0.3921f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // ShadowVessel_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "ShadowVessel_tex0", null, "ShadowVessel_tex1_n", null),
                        },
                    };
                case VehicleId.MinbariSharlin:
                    // Babylon 5 #5 (build #267): Minbari Sharlin — 4.0287 W x 12.0730 H x 6.0000 L m, 80000 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "MinbariSharlin",
                        Width = 4.0287f, Height = 12.0730f, Length = 6.0000f,
                        GroundOffset = 6.0365f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // MinbariSharlin_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "MinbariSharlin_tex0", null, "MinbariSharlin_tex1_n", null),
                        },
                    };
                case VehicleId.VorlonTransport:
                    // Babylon 5 #6 (build #267): Vorlon Transport — 1.5536 W x 1.5624 H x 6.0000 L m, 80000 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "VorlonTransport",
                        Width = 1.5536f, Height = 1.5624f, Length = 6.0000f,
                        GroundOffset = 0.7812f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // VorlonTransport_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "VorlonTransport_tex0", null, "VorlonTransport_tex1_n", null),
                        },
                    };
                case VehicleId.VorlonDreadnaught:
                    // Babylon 5 #7 (build #267): Vorlon Dreadnaught — 3.1485 W x 1.1610 H x 6.0000 L m, 80000 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "VorlonDreadnaught",
                        Width = 3.1485f, Height = 1.1610f, Length = 6.0000f,
                        GroundOffset = 0.5805f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // VorlonDreadnaught_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "VorlonDreadnaught_tex0", null, "VorlonDreadnaught_tex1_n", null),
                        },
                    };
                case VehicleId.VorlonPlanetKiller:
                    // Babylon 5 #8 (build #267): Vorlon Planet Killer — 5.5741 W x 1.8528 H x 6.0000 L m, 80000 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "VorlonPlanetKiller",
                        Width = 5.5741f, Height = 1.8528f, Length = 6.0000f,
                        GroundOffset = 0.9264f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // VorlonPlanetKiller_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "VorlonPlanetKiller_tex0", null, "VorlonPlanetKiller_tex1_n", null),
                        },
                    };
                case VehicleId.NarnBinTak:
                    // Babylon 5 #9 (build #267): Narn Bin'Tak — 3.5433 W x 0.9431 H x 6.0000 L m, 79998 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "NarnBinTak",
                        Width = 3.5433f, Height = 0.9431f, Length = 6.0000f,
                        GroundOffset = 0.4715f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // NarnBinTak_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "NarnBinTak_tex0", null, "NarnBinTak_tex1_n", null),
                        },
                    };
                case VehicleId.Zephyr109:
                    // Babylon 5 #10 (build #267): Zephyr 109 — 2.6849 W x 0.5867 H x 6.0000 L m, 79998 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "Zephyr109",
                        Width = 2.6849f, Height = 0.5867f, Length = 6.0000f,
                        GroundOffset = 0.2934f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // Zephyr109_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "Zephyr109_tex0", null, "Zephyr109_tex1_n", null),
                        },
                    };
                case VehicleId.Liandra:
                    // Babylon 5 #11 (build #267): Liandra — 4.0736 W x 0.8218 H x 6.0000 L m, 79998 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "Liandra",
                        Width = 4.0736f, Height = 0.8218f, Length = 6.0000f,
                        GroundOffset = 0.4109f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // Liandra_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "Liandra_tex0", null, "Liandra_tex1_n", null),
                        },
                    };
                case VehicleId.VorlonLightning:
                    // Babylon 5 #12 (build #267): Vorlon Lightning — 1.9187 W x 2.4267 H x 6.0000 L m, 79998 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "VorlonLightning",
                        Width = 1.9187f, Height = 2.4267f, Length = 6.0000f,
                        GroundOffset = 1.2133f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // VorlonLightning_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "VorlonLightning_tex0", null, "VorlonLightning_tex1_n", null),
                        },
                    };
                case VehicleId.Whitestar:
                    // Babylon 5 #14 (build #267): Whitestar — 2.7131 W x 2.0095 H x 6.0000 L m, 79998 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "Whitestar",
                        Width = 2.7131f, Height = 2.0095f, Length = 6.0000f,
                        GroundOffset = 1.0048f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // Whitestar_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "Whitestar_tex0", null, "Whitestar_tex1_n", null),
                        },
                    };
                case VehicleId.CentauriSentri:
                    // Babylon 5 #15 (build #267): Centauri Sentri — 16.4709 W x 11.2884 H x 6.0000 L m, 80000 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "CentauriSentri",
                        Width = 16.4709f, Height = 11.2884f, Length = 6.0000f,
                        GroundOffset = 5.6442f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // CentauriSentri_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "CentauriSentri_tex0", null, "CentauriSentri_tex1_n", null),
                        },
                    };
                case VehicleId.Excalibur:
                    // Babylon 5 #16 (build #267): Excalibur — 1.3789 W x 1.0771 H x 6.0000 L m, 15369 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "Excalibur",
                        Width = 1.3789f, Height = 1.0771f, Length = 6.0000f,
                        GroundOffset = 0.5385f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // Excalibur_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "Excalibur_tex0", null, "Excalibur_tex1_n", null),
                        },
                    };
                case VehicleId.SoulHunter:
                    // Babylon 5 #18 (build #267): Soul Hunter — 4.4358 W x 5.9850 H x 6.0000 L m, 79998 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "SoulHunter",
                        Width = 4.4358f, Height = 5.9850f, Length = 6.0000f,
                        GroundOffset = 2.9925f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // SoulHunter_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "SoulHunter_tex0", null, "SoulHunter_tex1_n", null),
                        },
                    };
                case VehicleId.AuroraStarfury:
                    // Babylon 5 #19 (build #267): Aurora Starfury — 8.7688 W x 4.4965 H x 6.0000 L m, 79998 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "AuroraStarfury",
                        Width = 8.7688f, Height = 4.4965f, Length = 6.0000f,
                        GroundOffset = 2.2483f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // AuroraStarfury_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "AuroraStarfury_tex0", null, "AuroraStarfury_tex1_n", null),
                        },
                    };
                case VehicleId.BadgerStarfury:
                    // Babylon 5 #20 (build #267): Badger Starfury — 8.6499 W x 4.5961 H x 6.0000 L m, 68054 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "BadgerStarfury",
                        Width = 8.6499f, Height = 4.5961f, Length = 6.0000f,
                        GroundOffset = 2.2980f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // BadgerStarfury_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "BadgerStarfury_tex0", null, "BadgerStarfury_tex1_n", null),
                        },
                    };
                case VehicleId.ThunderboltStarfury:
                    // Babylon 5 #21 (build #267): Thunderbolt Starfury — 5.6693 W x 2.6329 H x 6.0000 L m, 80000 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "ThunderboltStarfury",
                        Width = 5.6693f, Height = 2.6329f, Length = 6.0000f,
                        GroundOffset = 1.3164f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // ThunderboltStarfury_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "ThunderboltStarfury_tex0", null, "ThunderboltStarfury_tex1_n", null),
                        },
                    };
                case VehicleId.DraziSunHawk:
                    // Babylon 5 #22 (build #267): Drazi Sun-Hawk — 4.1520 W x 0.9855 H x 6.0000 L m, 80000 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "DraziSunHawk",
                        Width = 4.1520f, Height = 0.9855f, Length = 6.0000f,
                        GroundOffset = 0.4928f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // DraziSunHawk_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "DraziSunHawk_tex0", null, "DraziSunHawk_tex1_n", null),
                        },
                    };
                case VehicleId.VreeXorr:
                    // Babylon 5 #23 (build #267): Vree Xorr — 6.0037 W x 1.6864 H x 6.0000 L m, 80000 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "VreeXorr",
                        Width = 6.0037f, Height = 1.6864f, Length = 6.0000f,
                        GroundOffset = 0.8432f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // VreeXorr_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "VreeXorr_tex0", null, "VreeXorr_tex1_n", null),
                        },
                    };
                case VehicleId.AuroraStarfuryV2:
                    // Babylon 5 #24 (build #267): Aurora Starfury V2 — 8.6363 W x 4.2768 H x 6.0000 L m, 79998 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "AuroraStarfuryV2",
                        Width = 8.6363f, Height = 4.2768f, Length = 6.0000f,
                        GroundOffset = 2.1384f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // AuroraStarfuryV2_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "AuroraStarfuryV2_tex0", null, "AuroraStarfuryV2_tex1_n", null),
                        },
                    };
                case VehicleId.TestStarFury:
                    // Babylon 5 #25 (build #267): Test Star Fury — 9.0447 W x 4.7402 H x 6.0000 L m, 80000 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "TestStarFury",
                        Width = 9.0447f, Height = 4.7402f, Length = 6.0000f,
                        GroundOffset = 2.3701f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // TestStarFury_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "TestStarFury_tex0", null, "TestStarFury_tex1_n", null),
                        },
                    };
                case VehicleId.DilgarCruiser:
                    // Babylon 5 #26 (build #267): Dilgar Cruiser — 8.5336 W x 2.3653 H x 6.0000 L m, 79998 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "DilgarCruiser",
                        Width = 8.5336f, Height = 2.3653f, Length = 6.0000f,
                        GroundOffset = 1.1827f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // DilgarCruiser_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "DilgarCruiser_tex0", null, "DilgarCruiser_tex1_n", null),
                        },
                    };
                case VehicleId.StribeCruiser:
                    // Babylon 5 #27 (build #267): Stribe Cruiser — 4.8823 W x 3.3902 H x 6.0000 L m, 80000 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "StribeCruiser",
                        Width = 4.8823f, Height = 3.3902f, Length = 6.0000f,
                        GroundOffset = 1.6951f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // StribeCruiser_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "StribeCruiser_tex0", null, "StribeCruiser_tex1_n", null),
                        },
                    };
                case VehicleId.TechnomageShip:
                    // Babylon 5 #28 (build #267): Technomage Ship — 6.1998 W x 2.0118 H x 6.0000 L m, 20861 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "TechnomageShip",
                        Width = 6.1998f, Height = 2.0118f, Length = 6.0000f,
                        GroundOffset = 1.0059f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // TechnomageShip_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "TechnomageShip_tex0", null, "TechnomageShip_tex1_n", null),
                        },
                    };
                case VehicleId.Lintira:
                    // Babylon 5 #29 (build #267): Lintira — 8.2107 W x 6.1067 H x 6.0000 L m, 79998 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "Lintira",
                        Width = 8.2107f, Height = 6.1067f, Length = 6.0000f,
                        GroundOffset = 3.0534f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // Lintira_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "Lintira_tex0", null, "Lintira_tex1_n", null),
                        },
                    };
                case VehicleId.MinbariGlider:
                    // Babylon 5 #30 (build #267): Minbari Glider — 1.1885 W x 7.4014 H x 6.0000 L m, 17422 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "MinbariGlider",
                        Width = 1.1885f, Height = 7.4014f, Length = 6.0000f,
                        GroundOffset = 3.7007f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // MinbariGlider_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "MinbariGlider_tex0", null, "MinbariGlider_tex1_n", null),
                        },
                    };
                case VehicleId.GQuan:
                    // Babylon 5 #31 (build #267): G'Quan — 2.9013 W x 0.8595 H x 6.0000 L m, 79998 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "GQuan",
                        Width = 2.9013f, Height = 0.8595f, Length = 6.0000f,
                        GroundOffset = 0.4298f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // GQuan_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "GQuan_tex0", null, "GQuan_tex1_n", null),
                        },
                    };
                case VehicleId.TLoth:
                    // Babylon 5 #32 (build #267): T'Loth — 3.6111 W x 2.3300 H x 6.0000 L m, 79998 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "TLoth",
                        Width = 3.6111f, Height = 2.3300f, Length = 6.0000f,
                        GroundOffset = 1.1650f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // TLoth_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "TLoth_tex0", null, "TLoth_tex1_n", null),
                        },
                    };
                case VehicleId.Spitfire:
                    // Babylon 5 #33 (build #267): Spitfire — 8.3416 W x 1.9908 H x 6.0000 L m, 80000 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "Spitfire",
                        Width = 8.3416f, Height = 1.9908f, Length = 6.0000f,
                        GroundOffset = 0.9954f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // Spitfire_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "Spitfire_tex0", null, "Spitfire_tex1_n", null),
                        },
                    };
                case VehicleId.ShadowScout:
                    // Babylon 5 #34 (build #267): Shadow Scout — 4.4995 W x 5.4876 H x 6.0000 L m, 79758 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "ShadowScout",
                        Width = 4.4995f, Height = 5.4876f, Length = 6.0000f,
                        GroundOffset = 2.7438f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // ShadowScout_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "ShadowScout_tex0", null, "ShadowScout_tex1_n", null),
                        },
                    };
                case VehicleId.Tinashi:
                    // Babylon 5 #35 (build #267): Tinashi — 1.0456 W x 1.7121 H x 6.0000 L m, 79998 tris,
                    // 1 material. All mounts in Hardpoints.cs, computed from the staged mesh.
                    return new JesseShipSpec
                    {
                        ResourcePath = "Tinashi",
                        Width = 1.0456f, Height = 1.7121f, Length = 6.0000f,
                        GroundOffset = 0.8561f, HoverLift = 0.0000f,
                        Materials = new JesseShipMaterialSpec[]
                        {
                            // Tinashi_hull
                            new JesseShipMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "Tinashi_tex0", null, "Tinashi_tex1_n", null),
                        },
                    };
                default:
                    return null;
            }
        }
    }
}
