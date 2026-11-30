using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Static commodity table (DESIGN.md section 4).
    /// Base prices and per-town multipliers, copied verbatim from the design
    /// doc. CommodityId / TownId enums live in Enums.cs (W1) and are
    /// referenced here, never redefined.
    /// Row order = CommodityId order (Scrap, FuelCells, Rations, MedKits,
    /// MachineParts, Water, Electronics, Luxuries).
    /// Column order = TownId order (Dusthaven, IronFlats, Rustport,
    /// OilRig, SkyStation, WaterStation). Station multipliers are
    /// new (2026-11-29): remote stations pay more for what must be
    /// hauled in and less for what they produce — Water is cheap
    /// at the rig and the deep station (it is IN the ocean),
    /// dear at the sky station; Fuel Cells are cheap on the rig
    /// (energy platform); Luxuries are dear everywhere remote.
    /// </summary>
    public static class CommodityData
    {
        public const int CommodityCount = 8;

        private static readonly int[] basePrices = new int[]
        {
            12,   // Scrap Metal
            40,   // Fuel Cells
            25,   // Food Rations
            60,   // Med Kits
            55,   // Machine Parts
            8,    // Water
            90,   // Electronics
            150,  // Luxuries
        };

        private static readonly float[,] townMultipliers = new float[,]
        {
            // Dusthaven, IronFlats, Rustport, OilRig, SkyStation, WaterStation
            { 0.8f, 1.3f, 1.0f, 1.2f, 1.1f, 0.9f },  // Scrap Metal
            { 1.2f, 0.8f, 1.1f, 0.8f, 1.0f, 1.2f },  // Fuel Cells
            { 1.0f, 1.2f, 0.8f, 1.3f, 1.2f, 1.3f },  // Food Rations
            { 1.3f, 1.0f, 0.9f, 1.2f, 1.0f, 1.1f },  // Med Kits
            { 0.9f, 1.0f, 1.3f, 0.9f, 1.1f, 1.0f },  // Machine Parts
            { 1.1f, 0.9f, 0.8f, 0.7f, 1.4f, 0.6f },  // Water
            { 0.8f, 1.2f, 1.0f, 1.1f, 0.9f, 1.2f },  // Electronics
            { 1.0f, 0.9f, 1.2f, 1.4f, 1.3f, 1.5f },  // Luxuries
        };

        private static readonly string[] displayNames = new string[]
        {
            "Scrap Metal",
            "Fuel Cells",
            "Food Rations",
            "Med Kits",
            "Machine Parts",
            "Water",
            "Electronics",
            "Luxuries",
        };

        public static int BasePrice(CommodityId commodity)
        {
            int index = (int)commodity;
            if (index < 0 || index >= basePrices.Length)
            {
                Debug.LogWarning("[CommodityData] Unknown commodity id: " + index);
                return 10;
            }
            return basePrices[index];
        }

        public static float TownMultiplier(CommodityId commodity, TownId town)
        {
            int c = (int)commodity;
            int t = (int)town;
            if (c < 0 || c >= basePrices.Length || t < 0 || t > 5)
            {
                Debug.LogWarning("[CommodityData] Unknown commodity/town: " + c + "/" + t);
                return 1.0f;
            }
            return townMultipliers[c, t];
        }

        public static string DisplayName(CommodityId commodity)
        {
            int index = (int)commodity;
            if (index < 0 || index >= displayNames.Length)
            {
                return "Unknown";
            }
            return displayNames[index];
        }
    }
}
