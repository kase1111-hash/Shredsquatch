using System;
using System.Collections.Generic;

namespace Shredsquatch.Art
{
    /// <summary>
    /// What a rider rides over a vehicle (CarArt's shapes, and the plow): its outline from the side,
    /// uphill end to downhill end, as the parked cars' and the traffic's roofs are built from it. The
    /// bonnet and the boot, the cabin's two ends eased to MaxChamfer so that a board climbs them, and the
    /// roof under its snow. The origin and +Z are CarArt's. No engine.
    /// </summary>
    public static class CarDeck
    {
        /// <summary>The plow's shape number, after CarArt's three.</summary>
        public const int Plow = CarArt.Shapes;

        /// <summary>The deck's height over the painted roof (its snow) and over the bonnet (m).</summary>
        public const float RoofOver = 0.08f, WaistOver = 0.05f;
        /// <summary>The cabin's ends are no steeper than this to ride (degrees).</summary>
        public const float MaxChamfer = 40f;
        /// <summary>The solid body stops this far under the waist, the deck's sides reaching down to it (m).</summary>
        public const float BodyUnder = 0.15f;
        /// <summary>The deck's outline is this much inside the body's, so that a hit from the side is on the body (m).</summary>
        public const float Inset = 0.05f;

        private static readonly float ChamferRise = (float)Math.Tan(MaxChamfer * Math.PI / 180.0);

        private static float Rear(int shape) => shape == Plow ? CarArt.PlowRear : -CarArt.Length[shape] * 0.5f;
        private static float Front(int shape) => shape == Plow ? CarArt.PlowFront : CarArt.Length[shape] * 0.5f;

        /// <summary>The roof's height to ride (m).</summary>
        public static float Top(int shape) => (shape == Plow ? CarArt.PlowLoad : CarArt.Roof[shape]) + RoofOver;

        /// <summary>The bonnet's and the boot's height to ride (m); the plow has neither.</summary>
        public static float Low(int shape) => shape == Plow ? Top(Plow) : CarArt.Waist(shape) + WaistOver;

        /// <summary>The top of the solid body under the deck (m).</summary>
        public static float BodyTop(int shape) => (shape == Plow ? CarArt.PlowLoad : CarArt.Waist(shape)) - BodyUnder;

        /// <summary>Half the deck's width (m).</summary>
        public static float HalfWidth(int shape) => (shape == Plow ? CarArt.PlowWidth : CarArt.Width[shape]) * 0.5f - Inset;

        /// <summary>
        /// The deck's height (m) at z along the vehicle, whether it is over it or past an end. drift: a
        /// parked car with a snow drift up to its roof, whose boot is filled with snow to the roof's height.
        /// </summary>
        public static float HeightAt(int shape, float z, bool drift = false)
        {
            float top = Top(shape), low = Low(shape);
            if (shape == Plow) return top;
            float past = z - CarArt.CabinZ(shape), half = CarArt.CabinTopLength(shape) * 0.5f;
            if (drift && past < 0f) return top;
            return Math.Max(low, top - ChamferRise * Math.Max(0f, Math.Abs(past) - half));
        }

        /// <summary>The outline's corners, uphill end first: each a z and a height (m), appended.</summary>
        public static void Outline(int shape, bool drift, List<float> z, List<float> y)
        {
            float rear = Rear(shape) + Inset, front = Front(shape) - Inset;
            Corner(shape, drift, rear, z, y);
            if (shape != Plow)
            {
                float centre = CarArt.CabinZ(shape), half = CarArt.CabinTopLength(shape) * 0.5f;
                float run = (Top(shape) - Low(shape)) / ChamferRise;
                if (!drift)
                {
                    if (centre - half - run > rear) Corner(shape, false, centre - half - run, z, y);
                    if (centre - half > rear) Corner(shape, false, centre - half, z, y);
                }
                if (centre + half < front) Corner(shape, drift, centre + half, z, y);
                if (centre + half + run < front) Corner(shape, drift, centre + half + run, z, y);
            }
            Corner(shape, drift, front, z, y);
        }

        private static void Corner(int shape, bool drift, float at, List<float> z, List<float> y)
        {
            z.Add(at);
            y.Add(HeightAt(shape, at, drift));
        }
    }
}
