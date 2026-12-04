// 2026-12-04 build #95 (Jesse): "Every vehicle that has wheels, it should
// appear that the wheels are spinning when the vehicle is driving."
//
// Measured wheel data for every vehicle whose wheels are separable from
// the body mesh. Axles and radii were measured from the source OBJs by
// connected-component analysis (build95/measure_wheels.py, v7: 35/53 pass).
// Axle is in Body-local MESH units (the OBJ's own coordinates, the same
// units the Body mesh's vertices are in); Radius and HalfWidth are in the
// same mesh units. VehicleBuilder multiplies Radius by the Body's
// localScale to get base metres for WheelInfo, and the spinner multiplies
// by the vehicle root's scale at runtime (so a Model Settings rescale
// stays correct). HalfWidth is the tyre's half-width along the axle -
// the runtime split uses the same X-test as the measurement (|dx| <=
// HalfWidth + 0.1 * Radius) so it selects the same components.
//
// Vehicles NOT in this table have no spinning wheels (their wheels are
// welded to the body mesh, shattered beyond separation, or the vehicle
// hovers / runs on tracks): TumblerRigged, TumblerTracks, the 6 CD2
// tanks, Corvette / PoliceCar / MercHovercar (hover), FlyingCar,
// Nemesis, SciFiCar, TronCitizenCar, RetroCar, CyberpunkCar2,
// MagicSchoolBus / MagicSchoolBusNormal, Whaler, MoonRover / MoonHauler
// (6-wheelers, middle wheels not found), CD2BlueIndustrialTruck /
// CD2RedIndustrialTruck (front-left radius contaminated by a body
// fragment - fails the L/R symmetry check), CD2Snowplow (the plow
// contaminates the front slots). They render exactly as before; the
// split is fail-safe (any slot failing validation aborts the split and
// leaves the body mesh untouched).
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>One wheel, measured from the vehicle's Body mesh.</summary>
    public sealed class VehicleWheel
    {
        public readonly string Name;
        /// <summary>Axle centre in Body-local mesh units.</summary>
        public readonly Vector3 Axle;
        /// <summary>Tyre radius in mesh units.</summary>
        public readonly float Radius;
        /// <summary>Tyre half-width along the axle, in mesh units.</summary>
        public readonly float HalfWidth;

        public VehicleWheel(string name, Vector3 axle, float radius, float halfWidth)
        {
            Name = name;
            Axle = axle;
            Radius = radius;
            HalfWidth = halfWidth;
        }
    }

    /// <summary>All wheels of one vehicle.</summary>
    public sealed class VehicleWheelSet
    {
        public readonly VehicleId Id;
        public readonly VehicleWheel[] Wheels;

        public VehicleWheelSet(VehicleId id, VehicleWheel[] wheels)
        {
            Id = id;
            Wheels = wheels;
        }
    }

    /// <summary>Measured wheel data (build #95). 35 vehicles.</summary>
    public static class VehicleWheelData
    {
        private static readonly Dictionary<VehicleId, VehicleWheelSet> Sets =
            new Dictionary<VehicleId, VehicleWheelSet>
        {
            { VehicleId.Batmobile, new VehicleWheelSet(VehicleId.Batmobile, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-279.95f, -109.58f, 613.55f), 125.09f, 60.03f),
                new VehicleWheel("WheelFR", new Vector3(279.95f, -109.58f, 613.55f), 125.09f, 60.03f),
                new VehicleWheel("WheelRL", new Vector3(-309.41f, -84.52f, -589.34f), 148.86f, 91.07f),
                new VehicleWheel("WheelRR", new Vector3(309.41f, -84.52f, -589.34f), 148.86f, 91.07f),
            }) },
            { VehicleId.Batpod, new VehicleWheelSet(VehicleId.Batpod, new[]
            {
                new VehicleWheel("WheelF", new Vector3(6.73f, -72.60f, 435.09f), 191.48f, 137.11f),
                new VehicleWheel("WheelR", new Vector3(6.73f, -73.68f, -805.93f), 190.40f, 135.55f),
            }) },
            { VehicleId.CD2Ambulance, new VehicleWheelSet(VehicleId.CD2Ambulance, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-328.90f, -513.25f, 656.73f), 159.46f, 84.33f),
                new VehicleWheel("WheelFR", new Vector3(310.93f, -513.25f, 656.73f), 159.46f, 84.33f),
                new VehicleWheel("WheelRL", new Vector3(-328.90f, -513.25f, -461.73f), 159.46f, 84.33f),
                new VehicleWheel("WheelRR", new Vector3(310.93f, -513.25f, -461.73f), 159.46f, 84.33f),
            }) },
            { VehicleId.CD2BlackLimousine, new VehicleWheelSet(VehicleId.CD2BlackLimousine, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-253.76f, -194.07f, 773.68f), 107.17f, 49.46f),
                new VehicleWheel("WheelFR", new Vector3(253.76f, -194.07f, 773.68f), 107.17f, 49.46f),
                new VehicleWheel("WheelRL", new Vector3(-253.76f, -194.07f, -642.93f), 107.17f, 49.46f),
                new VehicleWheel("WheelRR", new Vector3(253.76f, -194.07f, -642.93f), 107.17f, 49.46f),
            }) },
            { VehicleId.CD2Bus, new VehicleWheelSet(VehicleId.CD2Bus, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-209.03f, -213.95f, 537.08f), 84.85f, 44.87f),
                new VehicleWheel("WheelFR", new Vector3(209.03f, -213.95f, 537.08f), 84.85f, 44.87f),
                new VehicleWheel("WheelRL", new Vector3(-209.03f, -213.95f, -423.23f), 84.85f, 44.87f),
                new VehicleWheel("WheelRR", new Vector3(209.03f, -213.95f, -423.23f), 84.85f, 44.87f),
            }) },
            { VehicleId.CD2CargoTruck, new VehicleWheelSet(VehicleId.CD2CargoTruck, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-354.06f, -459.91f, 549.87f), 148.12f, 78.33f),
                new VehicleWheel("WheelFR", new Vector3(354.06f, -459.91f, 549.87f), 148.12f, 78.33f),
                new VehicleWheel("WheelRL", new Vector3(-354.06f, -459.91f, -713.32f), 148.12f, 78.33f),
                new VehicleWheel("WheelRR", new Vector3(354.06f, -459.91f, -713.32f), 148.12f, 78.33f),
            }) },
            { VehicleId.CD2Coolbus, new VehicleWheelSet(VehicleId.CD2Coolbus, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-553.93f, -261.30f, 689.39f), 296.85f, 168.05f),
                new VehicleWheel("WheelFR", new Vector3(553.93f, -261.30f, 689.39f), 296.85f, 168.05f),
                new VehicleWheel("WheelRL", new Vector3(-553.93f, -261.30f, -515.02f), 296.85f, 168.05f),
                new VehicleWheel("WheelRR", new Vector3(553.93f, -261.30f, -515.02f), 296.85f, 168.05f),
            }) },
            { VehicleId.CD2DiabloTruck, new VehicleWheelSet(VehicleId.CD2DiabloTruck, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-747.91f, -389.93f, 585.61f), 396.93f, 224.71f),
                new VehicleWheel("WheelFR", new Vector3(747.91f, -430.17f, 585.61f), 396.93f, 224.71f),
                new VehicleWheel("WheelRL", new Vector3(-747.91f, -389.93f, -509.80f), 396.93f, 224.71f),
                new VehicleWheel("WheelRR", new Vector3(747.91f, -389.93f, -509.80f), 396.93f, 224.71f),
            }) },
            { VehicleId.CD2EnergyCar, new VehicleWheelSet(VehicleId.CD2EnergyCar, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-351.07f, -360.80f, 600.48f), 139.59f, 63.45f),
                new VehicleWheel("WheelFR", new Vector3(351.07f, -360.80f, 600.48f), 139.59f, 63.45f),
                new VehicleWheel("WheelRL", new Vector3(-351.07f, -360.80f, -558.44f), 139.59f, 63.45f),
                new VehicleWheel("WheelRR", new Vector3(351.07f, -360.80f, -558.44f), 139.59f, 63.45f),
            }) },
            { VehicleId.CD2EuroTruck, new VehicleWheelSet(VehicleId.CD2EuroTruck, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-460.53f, -393.31f, 490.88f), 167.36f, 25.10f),
                new VehicleWheel("WheelFR", new Vector3(472.72f, -393.31f, 490.88f), 167.36f, 25.10f),
                new VehicleWheel("WheelRL", new Vector3(-460.53f, -393.31f, -620.96f), 167.36f, 25.10f),
                new VehicleWheel("WheelRR", new Vector3(472.72f, -393.31f, -620.96f), 167.36f, 25.10f),
            }) },
            { VehicleId.CD2FireTruck, new VehicleWheelSet(VehicleId.CD2FireTruck, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-220.63f, -291.99f, 469.73f), 122.77f, 64.93f),
                new VehicleWheel("WheelFR", new Vector3(220.63f, -291.99f, 469.73f), 122.77f, 64.93f),
                new VehicleWheel("WheelRL", new Vector3(-220.63f, -291.99f, -346.43f), 122.77f, 64.93f),
                new VehicleWheel("WheelRR", new Vector3(220.63f, -291.99f, -346.43f), 122.77f, 64.93f),
            }) },
            { VehicleId.CD2GreenBuggy, new VehicleWheelSet(VehicleId.CD2GreenBuggy, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-453.41f, -303.21f, 682.86f), 233.54f, 119.49f),
                new VehicleWheel("WheelFR", new Vector3(451.88f, -303.21f, 682.86f), 233.54f, 119.49f),
                new VehicleWheel("WheelRL", new Vector3(-486.70f, -283.70f, -705.92f), 255.10f, 179.23f),
                new VehicleWheel("WheelRR", new Vector3(486.70f, -283.70f, -705.92f), 255.10f, 179.23f),
            }) },
            { VehicleId.CD2Hotrod, new VehicleWheelSet(VehicleId.CD2Hotrod, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-357.50f, -222.71f, 778.60f), 208.83f, 61.77f),
                new VehicleWheel("WheelFR", new Vector3(357.50f, -222.71f, 778.60f), 208.83f, 61.77f),
                new VehicleWheel("WheelRL", new Vector3(-423.25f, -167.96f, -698.05f), 263.57f, 132.98f),
                new VehicleWheel("WheelRR", new Vector3(423.25f, -167.96f, -698.05f), 263.57f, 132.98f),
            }) },
            { VehicleId.CD2IcecreamVan, new VehicleWheelSet(VehicleId.CD2IcecreamVan, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-430.12f, -608.97f, 646.52f), 158.39f, 83.76f),
                new VehicleWheel("WheelFR", new Vector3(317.12f, -608.97f, 646.52f), 158.39f, 83.76f),
                new VehicleWheel("WheelRL", new Vector3(-430.12f, -608.97f, -464.43f), 158.39f, 83.76f),
                new VehicleWheel("WheelRR", new Vector3(317.12f, -608.97f, -464.43f), 158.39f, 83.76f),
            }) },
            { VehicleId.CD2Jeep, new VehicleWheelSet(VehicleId.CD2Jeep, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-369.39f, -311.52f, 690.74f), 219.54f, 77.35f),
                new VehicleWheel("WheelFR", new Vector3(420.14f, -311.52f, 690.74f), 219.54f, 77.35f),
                new VehicleWheel("WheelRL", new Vector3(-369.39f, -311.52f, -537.45f), 219.54f, 77.35f),
                new VehicleWheel("WheelRR", new Vector3(420.14f, -311.52f, -537.45f), 219.54f, 77.35f),
            }) },
            { VehicleId.CD2MonsterTruck, new VehicleWheelSet(VehicleId.CD2MonsterTruck, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-747.91f, -320.86f, 585.61f), 396.93f, 224.71f),
                new VehicleWheel("WheelFR", new Vector3(747.91f, -361.10f, 585.61f), 396.93f, 224.71f),
                new VehicleWheel("WheelRL", new Vector3(-747.91f, -320.86f, -509.80f), 396.93f, 224.71f),
                new VehicleWheel("WheelRR", new Vector3(747.91f, -320.86f, -509.80f), 396.93f, 224.71f),
            }) },
            { VehicleId.CD2MuscleHazard, new VehicleWheelSet(VehicleId.CD2MuscleHazard, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-340.22f, -166.65f, 566.81f), 147.41f, 67.01f),
                new VehicleWheel("WheelFR", new Vector3(340.22f, -166.65f, 566.81f), 147.41f, 67.01f),
                new VehicleWheel("WheelRL", new Vector3(-340.22f, -166.65f, -576.52f), 147.41f, 67.01f),
                new VehicleWheel("WheelRR", new Vector3(340.22f, -166.65f, -576.52f), 147.41f, 67.01f),
            }) },
            { VehicleId.CD2NewsVan, new VehicleWheelSet(VehicleId.CD2NewsVan, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-349.21f, -751.33f, 653.37f), 154.45f, 81.68f),
                new VehicleWheel("WheelFR", new Vector3(270.51f, -751.33f, 653.37f), 154.45f, 81.68f),
                new VehicleWheel("WheelRL", new Vector3(-349.21f, -751.33f, -429.94f), 154.45f, 81.68f),
                new VehicleWheel("WheelRR", new Vector3(270.51f, -751.33f, -429.94f), 154.45f, 81.68f),
            }) },
            { VehicleId.CD2Pimpmobile, new VehicleWheelSet(VehicleId.CD2Pimpmobile, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-339.69f, -168.92f, 565.94f), 147.18f, 66.91f),
                new VehicleWheel("WheelFR", new Vector3(339.69f, -168.92f, 565.94f), 147.18f, 66.91f),
                new VehicleWheel("WheelRL", new Vector3(-339.69f, -168.92f, -575.63f), 147.18f, 66.91f),
                new VehicleWheel("WheelRR", new Vector3(339.69f, -168.92f, -575.63f), 147.18f, 66.91f),
            }) },
            { VehicleId.CD2PoliceCar, new VehicleWheelSet(VehicleId.CD2PoliceCar, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-352.69f, -201.54f, 598.65f), 140.23f, 63.75f),
                new VehicleWheel("WheelFR", new Vector3(352.69f, -201.54f, 598.65f), 140.23f, 63.75f),
                new VehicleWheel("WheelRL", new Vector3(-352.69f, -201.54f, -565.60f), 140.23f, 63.75f),
                new VehicleWheel("WheelRR", new Vector3(352.69f, -201.54f, -565.60f), 140.23f, 63.75f),
            }) },
            { VehicleId.CD2RallyCar, new VehicleWheelSet(VehicleId.CD2RallyCar, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-352.69f, -183.57f, 598.65f), 140.23f, 63.75f),
                new VehicleWheel("WheelFR", new Vector3(352.69f, -183.57f, 598.65f), 140.23f, 63.75f),
                new VehicleWheel("WheelRL", new Vector3(-352.69f, -183.57f, -565.60f), 140.23f, 63.75f),
                new VehicleWheel("WheelRR", new Vector3(352.69f, -183.57f, -565.60f), 140.23f, 63.75f),
            }) },
            { VehicleId.CD2RedBuggy, new VehicleWheelSet(VehicleId.CD2RedBuggy, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-453.41f, -303.21f, 682.86f), 233.54f, 119.49f),
                new VehicleWheel("WheelFR", new Vector3(451.88f, -303.21f, 682.86f), 233.54f, 119.49f),
                new VehicleWheel("WheelRL", new Vector3(-486.70f, -283.70f, -705.92f), 255.10f, 179.23f),
                new VehicleWheel("WheelRR", new Vector3(486.70f, -283.70f, -705.92f), 255.10f, 179.23f),
            }) },
            { VehicleId.CD2RustyTruck, new VehicleWheelSet(VehicleId.CD2RustyTruck, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-747.91f, -320.86f, 585.61f), 396.93f, 224.71f),
                new VehicleWheel("WheelFR", new Vector3(747.91f, -361.10f, 585.61f), 396.93f, 224.71f),
                new VehicleWheel("WheelRL", new Vector3(-747.91f, -320.86f, -509.80f), 396.93f, 224.71f),
                new VehicleWheel("WheelRR", new Vector3(747.91f, -320.86f, -509.80f), 396.93f, 224.71f),
            }) },
            { VehicleId.CD2SWATVan, new VehicleWheelSet(VehicleId.CD2SWATVan, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-335.44f, -462.15f, 585.67f), 142.20f, 75.20f),
                new VehicleWheel("WheelFR", new Vector3(335.44f, -462.15f, 585.67f), 142.20f, 75.20f),
                new VehicleWheel("WheelRL", new Vector3(-335.44f, -462.15f, -411.76f), 142.20f, 75.20f),
                new VehicleWheel("WheelRR", new Vector3(335.44f, -462.15f, -411.76f), 142.20f, 75.20f),
            }) },
            { VehicleId.CD2Schoolbus, new VehicleWheelSet(VehicleId.CD2Schoolbus, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-244.12f, -200.73f, 767.15f), 129.86f, 68.68f),
                new VehicleWheel("WheelFR", new Vector3(291.29f, -200.73f, 767.15f), 129.86f, 68.68f),
                new VehicleWheel("WheelRL", new Vector3(-244.12f, -200.73f, -569.86f), 129.86f, 68.68f),
                new VehicleWheel("WheelRR", new Vector3(291.29f, -200.73f, -569.86f), 129.86f, 68.68f),
            }) },
            { VehicleId.CD2Taxi, new VehicleWheelSet(VehicleId.CD2Taxi, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-352.69f, -223.28f, 598.65f), 140.23f, 63.75f),
                new VehicleWheel("WheelFR", new Vector3(352.69f, -223.28f, 598.65f), 140.23f, 63.75f),
                new VehicleWheel("WheelRL", new Vector3(-352.69f, -223.28f, -565.60f), 140.23f, 63.75f),
                new VehicleWheel("WheelRR", new Vector3(352.69f, -223.28f, -565.60f), 140.23f, 63.75f),
            }) },
            { VehicleId.CD2VintageCar, new VehicleWheelSet(VehicleId.CD2VintageCar, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-348.30f, -204.23f, 727.54f), 152.51f, 44.54f),
                new VehicleWheel("WheelFR", new Vector3(348.30f, -204.23f, 727.54f), 152.51f, 44.54f),
                new VehicleWheel("WheelRL", new Vector3(-348.30f, -204.23f, -598.45f), 152.51f, 44.54f),
                new VehicleWheel("WheelRR", new Vector3(348.30f, -204.23f, -598.45f), 152.51f, 44.54f),
            }) },
            { VehicleId.CD2WhiteLimousine, new VehicleWheelSet(VehicleId.CD2WhiteLimousine, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-253.76f, -194.07f, 773.68f), 107.17f, 49.46f),
                new VehicleWheel("WheelFR", new Vector3(253.76f, -194.07f, 773.68f), 107.17f, 49.46f),
                new VehicleWheel("WheelRL", new Vector3(-253.76f, -194.07f, -642.93f), 107.17f, 49.46f),
                new VehicleWheel("WheelRR", new Vector3(253.76f, -194.07f, -642.93f), 107.17f, 49.46f),
            }) },
            { VehicleId.CyberpunkCar, new VehicleWheelSet(VehicleId.CyberpunkCar, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-0.87f, -0.68f, 1.20f), 0.21f, 0.18f),
                new VehicleWheel("WheelFR", new Vector3(0.84f, -0.68f, 1.20f), 0.21f, 0.18f),
                new VehicleWheel("WheelRL", new Vector3(-0.87f, -0.68f, -1.71f), 0.21f, 0.18f),
                new VehicleWheel("WheelRR", new Vector3(0.84f, -0.68f, -1.71f), 0.21f, 0.18f),
            }) },
            { VehicleId.DeLorean, new VehicleWheelSet(VehicleId.DeLorean, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-343.83f, -155.83f, 574.23f), 121.53f, 47.69f),
                new VehicleWheel("WheelFR", new Vector3(343.83f, -155.83f, 574.23f), 121.53f, 47.69f),
                new VehicleWheel("WheelRL", new Vector3(-340.30f, -139.58f, -523.98f), 136.69f, 56.56f),
                new VehicleWheel("WheelRR", new Vector3(340.30f, -139.58f, -523.98f), 136.69f, 56.56f),
            }) },
            { VehicleId.FutureCar, new VehicleWheelSet(VehicleId.FutureCar, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-1.09f, -0.22f, 1.82f), 0.57f, 0.22f),
                new VehicleWheel("WheelFR", new Vector3(1.09f, -0.22f, 1.82f), 0.57f, 0.22f),
                new VehicleWheel("WheelRL", new Vector3(-0.93f, -0.30f, -1.84f), 0.49f, 0.18f),
                new VehicleWheel("WheelRR", new Vector3(0.93f, -0.30f, -1.84f), 0.49f, 0.18f),
            }) },
            { VehicleId.MuscleCar, new VehicleWheelSet(VehicleId.MuscleCar, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-1.01f, -0.30f, 1.50f), 0.45f, 0.21f),
                new VehicleWheel("WheelFR", new Vector3(1.01f, -0.30f, 1.50f), 0.45f, 0.21f),
                new VehicleWheel("WheelRL", new Vector3(-1.10f, -0.26f, -1.23f), 0.45f, 0.21f),
                new VehicleWheel("WheelRR", new Vector3(1.10f, -0.26f, -1.23f), 0.45f, 0.21f),
            }) },
            { VehicleId.TerzoMillennio, new VehicleWheelSet(VehicleId.TerzoMillennio, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-0.85f, -0.17f, 1.32f), 0.30f, 0.18f),
                new VehicleWheel("WheelFR", new Vector3(0.87f, -0.17f, 1.32f), 0.30f, 0.18f),
                new VehicleWheel("WheelRL", new Vector3(-0.89f, -0.14f, -1.37f), 0.32f, 0.19f),
                new VehicleWheel("WheelRR", new Vector3(0.90f, -0.14f, -1.37f), 0.32f, 0.18f),
            }) },
            { VehicleId.Tumbler, new VehicleWheelSet(VehicleId.Tumbler, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-267.04f, -168.77f, 814.02f), 182.08f, 116.34f),
                new VehicleWheel("WheelFR", new Vector3(267.94f, -168.77f, 814.02f), 182.08f, 116.34f),
                new VehicleWheel("WheelRL", new Vector3(-357.06f, -112.00f, -754.05f), 243.17f, 213.74f),
                new VehicleWheel("WheelRR", new Vector3(358.61f, -112.00f, -754.05f), 243.17f, 213.74f),
            }) },
            { VehicleId.TumblerCanon, new VehicleWheelSet(VehicleId.TumblerCanon, new[]
            {
                new VehicleWheel("WheelFL", new Vector3(-338.27f, -190.05f, 700.41f), 161.96f, 136.87f),
                new VehicleWheel("WheelFR", new Vector3(332.62f, -190.08f, 700.30f), 162.23f, 126.69f),
                new VehicleWheel("WheelRL", new Vector3(-317.86f, -123.77f, -799.86f), 225.09f, 119.25f),
                new VehicleWheel("WheelRR", new Vector3(316.25f, -123.43f, -800.34f), 225.40f, 118.31f),
            }) },
        };

        public static bool TryGet(VehicleId id, out VehicleWheelSet set)
        {
            return Sets.TryGetValue(id, out set);
        }
    }
}
