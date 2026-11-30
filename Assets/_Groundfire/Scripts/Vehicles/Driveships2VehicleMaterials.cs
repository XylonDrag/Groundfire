// Driveships2 staged code — Void Carrier V2 (Drive folder 2, "0_GOF ALLIANCES").
// Same shape as garagevehicles' GarageVehicleMaterials.cs (same classes,
// renamed so the two files never collide); the apply step copies this file
// into Assets/_Groundfire/Scripts/Vehicles/ alongside it.
// 2026-11-29: 1 converted AEM vehicle (Void Carrier V2).
// The OBJ + PNG live in Assets/_Groundfire/Resources/VoidCarrierV2/;
// Unity imports the OBJ as ONE mesh with one submesh (one material group)
// and this table's order MUST match that submesh order — verify with the
// headless Editor import test (subMeshCount + per-submesh triangle counts
// vs the OBJ group counts) before trusting it on device.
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
    public class Driveships2VehicleMaterialSpec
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

        public Driveships2VehicleMaterialSpec(float r, float g, float b,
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
    public class Driveships2VehicleSpec
    {
        public string ResourcePath;
        public float Width, Height, Length;
        public float GroundOffset;
        public float HoverLift;
        public Driveships2VehicleMaterialSpec[] Materials;

        public float FrontZ { get { return Length * 0.5f; } }
    }

    public static class Driveships2VehicleSpecs
    {
        public static bool IsImported(VehicleId id)
        {
            switch (id)
            {
                case VehicleId.VoidCarrierV2:
                    return true;
                default:
                    return false;
            }
        }

        public static Driveships2VehicleSpec Get(VehicleId id)
        {
            switch (id)
            {
                case VehicleId.VoidCarrierV2:
                    // Converted from 0_VOID CARRIER V2/void_carrier_blender_v2.aem
                    // (V5 AEM, 1 section) — 4.82 W x 3.55 H x 6.50 L m, 8,896 tris,
                    // 1 material. Metallic 0.35 / smoothness 0.45 are the fix3
                    // Batmobile values (proven phone-readable for a very dark
                    // vehicle — the carrier texture averages RGB 21/13/30);
                    // the garagevehicles metallic cap (0.6) still applies.
                    return new Driveships2VehicleSpec
                    {
                        ResourcePath = "VoidCarrierV2",
                        Width = 4.8163f, Height = 3.5502f, Length = 6.5000f,
                        GroundOffset = 1.7751f, HoverLift = 0.0000f,
                        Materials = new Driveships2VehicleMaterialSpec[]
                        {
                            // VoidCarrierV2_hull
                            new Driveships2VehicleMaterialSpec(1.0000f, 1.0000f, 1.0000f, 0.3500f, 0.4500f, 1.0000f, false, false, 0.0000f, 0.0000f, 0.0000f, 1.0000f, "void_carrier_texture_v2_diffuse", null, null, null),
                        },
                    };
                default:
                    return null;
            }
        }
    }
}
