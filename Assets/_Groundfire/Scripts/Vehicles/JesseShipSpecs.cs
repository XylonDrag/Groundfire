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
                default:
                    return null;
            }
        }
    }
}
